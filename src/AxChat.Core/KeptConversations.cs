using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>How long a kept conversation is kept after it was last written (SPEC.md CH-5.3; local-system.md D4): Options, Keep conversations for.</summary>
public enum KeepFor
{
    Week,
    Month,
    Year,
    UntilRemoved,
}

/// <summary>
/// A kept conversation (SPEC.md CH-5.3): when it started, the name of the connection, the dialect's and the model's
/// names, and its turns, each marked when it was left out of what is sent (CH-5.2). Never the key, never the address.
/// </summary>
public sealed record KeptConversation(DateTime Started, string Connection, string Dialect, string Model, IReadOnlyList<Turn> Turns);

/// <summary>A row of Session, Open a conversation: the file's name, when the conversation started, its first words, and whether this Windows account could read it.</summary>
public sealed record KeptEntry(string FileName, DateTime Started, string FirstWords, bool Readable);

/// <summary>
/// The kept conversations (SPEC.md CH-5.3; local-system.md D1, D4): off until Options, Keep conversations turns them
/// on; while on, each conversation is one file in <c>Documents\axKit\axChat\conversations</c> (the folder is handed in,
/// <see cref="AppPaths.ChatConversationsFolder"/> by the window, a test's own in the tests), its JSON encrypted for the
/// Windows account (DPAPI through <see cref="UserSecret"/>), never plain text on disk. The file is named by the date and
/// the time the conversation started and a number (<c>2026-11-30 1612 1.axchat</c>), never by a word of it, since a
/// file's name is no secret. Only files named so are listed, opened, removed by their age or removed at the user's word;
/// nothing else in the folder is touched. A removal is the file's deletion. Every read and write is the caller's to run
/// off the window's thread (root rule 3).
/// </summary>
public static class KeptConversations
{
    public const string Extension = ".axchat";

    /// <summary>The version of the file's JSON.</summary>
    public const int Version = 1;

    /// <summary>The longest first words a row shows.</summary>
    public const int FirstWordsLength = 80;

    /// <summary>The name of a kept file: the date, the time to the minute, a number, the extension.</summary>
    private static readonly Regex NamePattern = new(@"^(\d{4}-\d{2}-\d{2} \d{4}) (\d{1,6})\.axchat$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The name of a new kept file for a conversation started at <paramref name="started"/> (local time): its date and
    /// its time to the minute and the first number no file of <paramref name="taken"/> has, "2026-11-30 1612 1.axchat".
    /// Pure: no word of the conversation is in it.
    /// </summary>
    public static string NameFor(DateTime started, IEnumerable<string> taken)
    {
        var stamp = started.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture);
        var names = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var number = 1;
        while (names.Contains($"{stamp} {number}{Extension}"))
        {
            number++;
        }

        return $"{stamp} {number}{Extension}";
    }

    /// <summary>Whether a file's name is one of a kept conversation's (<see cref="NameFor"/>); nothing else in the folder is ever touched.</summary>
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
                || version.GetInt32() != Version || !root.TryGetProperty("turns", out var turns) || turns.ValueKind != JsonValueKind.Array)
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

    /// <summary>The file's text: the JSON encrypted for this Windows account (DPAPI), as base64.</summary>
    public static string Encrypted(KeptConversation conversation) =>
        // Data written, the kept conversations: the conversation encrypted for this Windows account before it is written (CH-5.3, D1).
        UserSecret.Protect(ToJson(conversation));

    /// <summary>The conversation from a file's text; null when this Windows account cannot decrypt it or it is no kept conversation.</summary>
    public static KeptConversation? Decrypted(string text) =>
        UserSecret.Unprotect(text.Trim()) is { } json ? FromJson(json) : null;

    /// <summary>Writes the conversation into its file of the folder, whole or not at all; null when written, else why not in the system's words.</summary>
    public static string? Write(string folder, string fileName, KeptConversation conversation)
    {
        if (!IsKeptName(fileName))
        {
            return "The name is no kept conversation's";
        }

        try
        {
            var text = Encrypted(conversation);
            // Data written, the kept conversations: their folder, made if it is not there yet.
            Directory.CreateDirectory(folder);
            // Data written, the kept conversations: the conversation, encrypted, while Options, Keep conversations is on (CH-5.3).
            SafeFile.WriteAllText(Path.Combine(folder, fileName), text);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return ex.Message;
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
            return File.Exists(path) ? Decrypted(File.ReadAllText(path)) : null;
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

    /// <summary>The kept files to remove (D4): those last written before the retention's cutoff; none for until removed. Pure.</summary>
    public static IReadOnlyList<string> Expired(IEnumerable<(string Name, DateTime WrittenUtc)> files, DateTime nowUtc, KeepFor keep) =>
        Cutoff(nowUtc, keep) is { } cutoff
            ? [.. files.Where(file => IsKeptName(file.Name) && file.WrittenUtc < cutoff).Select(file => file.Name)]
            : [];

    /// <summary>Removes the kept files older than the retention (at axChat's start); the number removed.</summary>
    public static int RemoveExpired(string folder, KeepFor keep, DateTime nowUtc)
    {
        try
        {
            var files = NamesIn(folder).Select(name => (name, File.GetLastWriteTimeUtc(Path.Combine(folder, name)))).ToList();
            return Expired(files, nowUtc, keep).Count(name => Remove(folder, name));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    /// <summary>The words said once when files were removed for their age: "2 kept conversations older than a month were removed".</summary>
    public static string RemovedWords(int count, KeepFor keep) =>
        count == 1 ? $"1 kept conversation older than {Words(keep)} was removed" : $"{count} kept conversations older than {Words(keep)} were removed";

    /// <summary>Removes one kept conversation, its file deleted; true when it was there and is gone.</summary>
    public static bool Remove(string folder, string fileName)
    {
        if (!IsKeptName(fileName))
        {
            return false;
        }

        var path = Path.Combine(folder, fileName);
        try
        {
            if (!File.Exists(path))
            {
                return false;
            }

            // Data written, the kept conversations: one removed, at the user's word or for its age (CH-5.3, D4).
            File.Delete(path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The names of the kept files of the folder (for a new name, <see cref="NameFor"/>); none when it is not there or cannot be read.</summary>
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

    private static int NumberOf(string fileName) => NamePattern.Match(fileName) is { Success: true } match && int.TryParse(match.Groups[2].Value, out var number) ? number : 0;

    private static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
