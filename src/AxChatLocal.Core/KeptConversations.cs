using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>How long a kept conversation is kept after it was last written (SPEC.md CH-5.3; local-system.md D4): Options, Conversations, Keep conversations for.</summary>
public enum KeepFor
{
    Week,
    Month,
    Year,
    UntilRemoved,
}

/// <summary>
/// A kept conversation (SPEC.md CH-5.3): when it started, the name of the connection it was held on, the dialect's and
/// the model's names, and its turns, each marked when it was left out of what is sent (CH-5.2). All of it is inside
/// the encrypted file; never a key.
/// </summary>
public sealed record KeptConversation(DateTime Started, string Connection, string Dialect, string Model, IReadOnlyList<Turn> Turns);

/// <summary>A row of Session, Open a conversation: the file's name, when the conversation started, its first words, and whether this Windows account could read it.</summary>
public sealed record KeptEntry(string FileName, DateTime Started, string FirstWords, bool Readable);

/// <summary>
/// The kept conversations (SPEC.md CH-5.3; local-system.md D1, D4): off until Options, Conversations, Keep conversations turns them
/// on; while on, each conversation is one file in <c>Documents\axKit\axChatLocal\conversations</c> (the folder is handed in,
/// <see cref="AppPaths.ChatConversationsFolder"/> by the window, a test's own in the tests), its JSON encrypted whole
/// for the Windows account (DPAPI through <see cref="UserSecret"/>, for <see cref="Purpose"/>), never plain text on
/// disk. The file is named by the date and the time the conversation started and a number
/// (<c>2026-11-30 1612 1.axchatlocal</c>), never by a word of it, since a file's name is no secret. A new file takes its
/// name only where no file has it (<see cref="WriteNew"/>); a rewrite replaces a file that is there and never makes
/// one again, so that a conversation removed stays removed (<see cref="Rewrite"/>). Two windows may open one file:
/// the last save wins. A kept file has one temporary name (<see cref="TemporaryOf"/>), so of two saves of one
/// conversation at the same instant one can fail, and says so, and the other can put in place the text the first
/// had just written beside the file: the file then holds one window's conversation whole, never a mix of the two.
/// Only files named so are listed, opened, removed by
/// their age or removed at the user's word; nothing else in the folder is touched but a kept file's own temporary file. Every read and write is the
/// caller's to run off the window's thread (root rule 3), and none of them throws.
/// </summary>
public static class KeptConversations
{
    public const string Extension = ".axchatlocal";

    /// <summary>The version of the file's JSON.</summary>
    public const int Version = 1;

    /// <summary>The longest first words a row shows.</summary>
    public const int FirstWordsLength = 80;

    /// <summary>The purpose a kept file is protected for (DPAPI's extra entropy): a blob of another of axChatLocal's purposes is no conversation.</summary>
    public const string Purpose = "axChatLocal conversation";

    /// <summary>What a rewrite answers when the file is not there any more: removed in another window, outside axChatLocal, or for its age.</summary>
    public const string GoneWords = "its file is gone: it was removed outside this window, or for its age";

    /// <summary>The highest number a name takes in one minute.</summary>
    public const int MostNumbers = 999999;

    /// <summary>The name of a kept file: the date, the time to the minute, a number, the extension; ASCII digits alone.</summary>
    private static readonly Regex NamePattern = new(@"^([0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{4}) ([0-9]{1,6})\.axchatlocal$", RegexOptions.CultureInvariant);

    /// <summary>A kept file's one temporary file, which every write of it writes first and writes over: its path and ".tmp".</summary>
    public static string TemporaryOf(string path) => path + ".tmp";

    /// <summary>The kept name of a start and a number: "2026-11-30 1612 1.axchatlocal". Pure: no word of the conversation is in it.</summary>
    public static string NameOf(DateTime started, int number) =>
        $"{started.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture)} {number}{Extension}";

    /// <summary>Whether a file's name is one of a kept conversation's (<see cref="NameOf"/>); nothing else in the folder is ever touched.</summary>
    public static bool IsKeptName(string fileName) => NamePattern.IsMatch(fileName) && StartedOf(fileName) is not null;

    /// <summary>When the conversation of a kept file's name started, from the name alone; null for another name.</summary>
    public static DateTime? StartedOf(string fileName)
    {
        var match = NamePattern.Match(fileName);
        return match.Success && DateTime.TryParseExact(match.Groups[1].Value, "yyyy-MM-dd HHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var started) ? started : null;
    }

    /// <summary>The conversation as the JSON the file holds before it is encrypted. Pure.</summary>
    public static string ToJson(KeptConversation conversation)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber("version", Version);
            json.WriteString("started", conversation.Started.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture));
            json.WriteString("connection", conversation.Connection);
            json.WriteString("dialect", conversation.Dialect);
            json.WriteString("model", conversation.Model);
            json.WriteStartArray("turns");
            foreach (var turn in conversation.Turns.Where(turn => turn.Role != Role.System))
            {
                json.WriteStartObject();
                json.WriteString("role", turn.Role == Role.User ? "user" : "assistant");
                json.WriteString("text", turn.Text);
                if (turn.LeftOut)
                {
                    json.WriteBoolean("leftOut", true);
                }

                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>The conversation read back from its JSON; null when it is no kept conversation of a version this build reads. Pure.</summary>
    public static KeptConversation? FromJson(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out var number) || number != Version || !root.TryGetProperty("turns", out var turns) || turns.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var started = DateTime.TryParseExact(Text(root, "started"), "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at) ? at : DateTime.MinValue;
            var read = new List<Turn>();
            foreach (var turn in turns.EnumerateArray())
            {
                var role = Text(turn, "role") switch { "user" => Role.User, "assistant" => Role.Assistant, _ => (Role?)null };
                if (role is null || Text(turn, "text") is not { } words)
                {
                    continue;
                }

                var leftOut = turn.TryGetProperty("leftOut", out var flag) && flag.ValueKind == JsonValueKind.True;
                read.Add(new Turn(role.Value, words, LeftOut: leftOut));
            }

            return new KeptConversation(started, Text(root, "connection") ?? string.Empty, Text(root, "dialect") ?? string.Empty, Text(root, "model") ?? string.Empty, read);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>The file's text: the JSON encrypted for this Windows account and <see cref="Purpose"/> (DPAPI), as base64.</summary>
    public static string Encrypted(KeptConversation conversation) =>
        // Security rule SR-88: What axChatLocal keeps on disk of a secret (a server's key, a kept conversation, a system prompt) is encrypted for the Windows account with a purpose of its own.
        // Data written, the kept conversations: the conversation encrypted for this Windows account before it is written (CH-5.3, D1).
        UserSecret.Protect(ToJson(conversation), Purpose);

    /// <summary>The conversation from a file's text; null when this Windows account cannot decrypt it or it is no kept conversation.</summary>
    public static KeptConversation? Decrypted(string text) =>
        UserSecret.Unprotect(text.Trim(), Purpose) is { } json ? FromJson(json) : null;

    /// <summary>
    /// A new kept file for a conversation that started at <paramref name="started"/>: the first number whose name no
    /// file has, the file put in its place by a move that never replaces, so that two windows never take one name and
    /// the file is whole from its first moment. Returns the name, or why not in the system's words.
    /// </summary>
    public static (string? Name, string? Problem) WriteNew(string folder, DateTime started, KeptConversation conversation)
    {
        try
        {
            var taken = NamesIn(folder).ToHashSet(StringComparer.OrdinalIgnoreCase);
            for (var number = 1; number <= MostNumbers; number++)
            {
                var name = NameOf(started, number);
                if (taken.Contains(name))
                {
                    continue;
                }

                var problem = Create(folder, name, conversation);
                if (problem is null)
                {
                    return (name, null);
                }

                if (problem != TakenWords)
                {
                    return (null, problem);
                }
            }

            return (null, "every number of that minute is taken");
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    /// <summary>What <see cref="Create"/> answers when a file of that name is there already.</summary>
    public const string TakenWords = "a file of that name is there already";

    /// <summary>
    /// The conversation written as a new file of exactly that name, never over a file that is there (<see cref="TakenWords"/>):
    /// written whole beside its place first, then moved in one step that never replaces. Null when written, else why
    /// not in the system's words.
    /// </summary>
    public static string? Create(string folder, string fileName, KeptConversation conversation)
    {
        if (!IsKeptName(fileName))
        {
            return "The name is no kept conversation's";
        }

        var path = Path.Combine(folder, fileName);
        var temporary = TemporaryOf(path);
        try
        {
            var bytes = Encoding.UTF8.GetBytes(Encrypted(conversation));
            ToolDoor.WriteFile(folder, path, temporary);
            // Data written, the kept conversations: their folder, made if it is not there yet.
            Directory.CreateDirectory(folder);
            WriteTemporary(temporary, bytes);
            try
            {
                // Data written, the kept conversations: a new one put in place, only where no file has its name.
                File.Move(temporary, path, overwrite: false);
                return null;
            }
            catch (IOException) when (File.Exists(path))
            {
                Discard(temporary);
                return TakenWords;
            }
        }
        catch (Exception ex)
        {
            Discard(temporary);
            return ex.Message;
        }
    }

    /// <summary>
    /// The conversation written over its file, whole or not at all, only while the file is there: written beside it
    /// first, then put in its place by Windows' replace, which needs the file; when it is gone (removed in another
    /// window, outside axChatLocal or for its age) nothing is made again and the answer is <see cref="GoneWords"/>. Null
    /// when written, else why not in the system's words.
    /// </summary>
    public static string? Rewrite(string folder, string fileName, KeptConversation conversation)
    {
        if (!IsKeptName(fileName))
        {
            return "The name is no kept conversation's";
        }

        var path = Path.Combine(folder, fileName);
        if (!File.Exists(path))
        {
            return GoneWords;
        }

        var temporary = TemporaryOf(path);
        try
        {
            WriteTemporary(temporary, Encoding.UTF8.GetBytes(Encrypted(conversation)));
            try
            {
                ToolDoor.WriteFile(path, temporary);
                // Data written, the kept conversations: the conversation, encrypted, over its file while Options, Conversations, Keep conversations is on (CH-5.3).
                File.Replace(temporary, path, destinationBackupFileName: null, ignoreMetadataErrors: true);
                return null;
            }
            catch (IOException) when (!File.Exists(path))
            {
                Discard(temporary);
                return GoneWords;
            }
        }
        catch (Exception ex)
        {
            Discard(temporary);
            return ex.Message;
        }
    }

    private static void WriteTemporary(string temporary, byte[] bytes)
    {
        ToolDoor.WriteFile(temporary);
        // Data written, the kept conversations: the encrypted text beside its file, before it takes the file's place.
        using var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static void Discard(string temporary)
    {
        try
        {
            ToolDoor.WriteFile(temporary);
            // Data written, the kept conversations: a write's own temporary file, removed when the write did not finish.
            File.Delete(temporary);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The write's own failure is the one to say; the file's next write writes over what is left.
        }
    }

    /// <summary>A kept conversation read and decrypted; null when it is not there, not this account's, or damaged.</summary>
    public static KeptConversation? Read(string folder, string fileName)
    {
        if (!IsKeptName(fileName))
        {
            return null;
        }

        try
        {
            var path = Path.Combine(folder, fileName);
            if (!File.Exists(path))
            {
                return null;
            }

            // Another window may write the file while this reads.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return Decrypted(reader.ReadToEnd());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The kept conversations, newest first, each with its first words, decrypted for the list alone; one this account cannot read is listed as not readable.</summary>
    public static IReadOnlyList<KeptEntry> List(string folder)
    {
        var entries = new List<KeptEntry>();
        foreach (var name in NamesIn(folder))
        {
            var conversation = Read(folder, name);
            entries.Add(new KeptEntry(name, StartedOf(name)!.Value, conversation is null ? string.Empty : FirstWords(conversation), conversation is not null));
        }

        return [.. entries.OrderByDescending(entry => entry.Started).ThenByDescending(entry => NumberOf(entry.FileName))];
    }

    /// <summary>The first words of a conversation: its first message's first line, shortened.</summary>
    public static string FirstWords(KeptConversation conversation)
    {
        var first = conversation.Turns.FirstOrDefault(turn => turn.Role == Role.User)?.Text ?? string.Empty;
        var line = first.Replace("\r\n", "\n").Split('\n').Select(text => text.Trim()).FirstOrDefault(text => text.Length > 0) ?? string.Empty;
        return line.Length <= FirstWordsLength ? line : line[..FirstWordsLength].TrimEnd() + "...";
    }

    /// <summary>A row of the list: "30 November 2026, 16:12: Name three colours", or that it cannot be read.</summary>
    public static string Row(KeptEntry entry) =>
        entry.Readable
            ? $"{When(entry.Started)}: {(entry.FirstWords.Length > 0 ? entry.FirstWords : "no message")}"
            : $"{When(entry.Started)}: cannot be read; it was kept for another Windows account, or is damaged";

    /// <summary>A conversation's start in words, "30 November 2026, 16:12".</summary>
    public static string When(DateTime started) => started.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The words of a retention: "a week", "a month", "a year", "until removed".</summary>
    public static string Words(KeepFor keep) => keep switch
    {
        KeepFor.Week => "a week",
        KeepFor.Year => "a year",
        KeepFor.UntilRemoved => "until removed",
        _ => "a month",
    };

    /// <summary>The time before which a file last written is removed (UTC); null for until removed.</summary>
    public static DateTime? Cutoff(DateTime nowUtc, KeepFor keep) => keep switch
    {
        KeepFor.Week => nowUtc.AddDays(-7),
        KeepFor.Month => nowUtc.AddMonths(-1),
        KeepFor.Year => nowUtc.AddYears(-1),
        _ => null,
    };

    /// <summary>
    /// The kept files to remove (D4): those last written before the retention's cutoff; none for until removed. None
    /// either when the window's load did not read the retention itself (<paramref name="loadError"/>,
    /// <see cref="RetentionRead"/>): the file not read at all, or the retention among the values not understood; it is
    /// then the default, a month, and would delete what the user's own year or until removed keeps. Another value that
    /// did not read does not hold it: a retention that read is the user's own. A retention the load did not understand
    /// is until removed (<see cref="ChatSettings.KeepConversationsFor"/>), so what a later change writes back removes
    /// nothing either. Pure.
    /// </summary>
    public static IReadOnlyList<string> Expired(IEnumerable<(string Name, DateTime WrittenUtc)> files, DateTime nowUtc, KeepFor keep, string? loadError) =>
        RetentionRead(loadError) && Cutoff(nowUtc, keep) is { } cutoff
            ? [.. files.Where(file => IsKeptName(file.Name) && file.WrittenUtc < cutoff).Select(file => file.Name)]
            : [];

    /// <summary>Whether a load with <paramref name="loadError"/> read the retention itself, <c>keepConversationsFor</c> (<see cref="SettingsFile.ValueRead"/>): the one value whose reading decides a removal by age.</summary>
    public static bool RetentionRead(string? loadError) => SettingsFile.ValueRead(loadError, "keepConversationsFor");

    /// <summary>Removes the kept files older than the retention (at axChatLocal's start), each with its temporary file, as <see cref="Expired"/> names them, so nothing after a load that did not read the retention; the number of kept files removed.</summary>
    public static int RemoveExpired(string folder, KeepFor keep, string? loadError, DateTime nowUtc)
    {
        if (!RetentionRead(loadError) || Cutoff(nowUtc, keep) is null || !Directory.Exists(folder))
        {
            return 0;
        }

        try
        {
            var files = NamesIn(folder).Select(name => (name, File.GetLastWriteTimeUtc(Path.Combine(folder, name)))).ToList();
            return Expired(files, nowUtc, keep, loadError).Count(name => Remove(folder, name) is null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    /// <summary>The words said once when files were removed for their age: "2 kept conversations older than a month were removed".</summary>
    public static string RemovedWords(int count, KeepFor keep) =>
        count == 1 ? $"1 kept conversation older than {Words(keep)} was removed" : $"{count} kept conversations older than {Words(keep)} were removed";

    /// <summary>
    /// Removes one kept conversation, its file deleted (CH-5.3, D4), and with it the temporary file a write of that
    /// file left when it ended in the middle, which holds the conversation too. Null when it was there and is gone;
    /// else why not: that it is gone already, or the system's words.
    /// </summary>
    public static string? Remove(string folder, string fileName)
    {
        if (!IsKeptName(fileName))
        {
            return "The name is no kept conversation's";
        }

        try
        {
            var path = Path.Combine(folder, fileName);
            ToolDoor.WriteFile(path, TemporaryOf(path));
            var there = File.Exists(path);
            if (there)
            {
                // Data written, the kept conversations: one removed, at the user's word or for its age (CH-5.3, D4).
                File.Delete(path);
            }

            Discard(TemporaryOf(path));
            return there ? null : "it is gone already";
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    /// <summary>The names of the kept files of the folder; none when it is not there or cannot be read.</summary>
    public static IReadOnlyList<string> NamesIn(string folder)
    {
        try
        {
            return Directory.Exists(folder)
                ? [.. Directory.GetFiles(folder, "*" + Extension).Select(Path.GetFileName).OfType<string>().Where(IsKeptName)]
                : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static int NumberOf(string fileName) => NamePattern.Match(fileName) is { Success: true } match && int.TryParse(match.Groups[2].Value, CultureInfo.InvariantCulture, out var number) ? number : 0;

    private static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
