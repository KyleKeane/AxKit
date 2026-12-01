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
/// A kept conversation (SPEC.md CH-5.3): when it started, the mark of the server it was held with (<see cref="HeldServer.Mark"/>,
/// a keyed hash, empty for none: the second look at C4, H1 and M2), the dialect's and the model's names, and its turns,
/// each marked when it was left out of what is sent (CH-5.2). Never the key, the address, the host or the connection's name.
/// </summary>
public sealed record KeptConversation(DateTime Started, string Server, string Dialect, string Model, IReadOnlyList<Turn> Turns);

/// <summary>A row of Session, Open a conversation: the file's name, when the conversation started, its first words, and whether this Windows account could read it.</summary>
public sealed record KeptEntry(string FileName, DateTime Started, string FirstWords, bool Readable);

/// <summary>
/// A kept file held by one window (the second look at C4, M1): a named semaphore of the file's full path (its name
/// from the bundle's <see cref="FileMutex.Name"/>), taken without waiting, so that a kept conversation is open in one
/// axChat window at a time, a second window is told so, and neither the retention nor another window's Delete removes
/// it while it is held. A semaphore, not a mutex: the window's writes run on the pool's threads, and a semaphore is
/// given back from any thread. Windows frees it with the last handle, so a window that ended holds nothing.
/// </summary>
public sealed class KeptHold : IDisposable
{
    private Semaphore? _semaphore;

    private KeptHold(Semaphore semaphore, string fileName)
    {
        _semaphore = semaphore;
        FileName = fileName;
    }

    /// <summary>The kept file's name this hold is for.</summary>
    public string FileName { get; }

    /// <summary>The hold of a kept file, or null when another window holds it (or Windows refused the semaphore).</summary>
    public static KeptHold? Take(string folder, string fileName)
    {
        Semaphore? semaphore = null;
        try
        {
            semaphore = new Semaphore(1, 1, FileMutex.Name("AxChat.Kept.", Path.Combine(folder, fileName)));
            if (semaphore.WaitOne(0))
            {
                return new KeptHold(semaphore, fileName);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException or ArgumentException)
        {
            // No hold: the file is treated as another window's.
        }

        // A hold not taken lets go of its handle at once, so that a window that ended frees the name.
        semaphore?.Dispose();
        return null;
    }

    /// <summary>The hold given back; again does nothing.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _semaphore, null) is not { } semaphore)
        {
            return;
        }

        try
        {
            semaphore.Release();
        }
        catch (SemaphoreFullException)
        {
            // Given back already.
        }

        semaphore.Dispose();
    }
}

/// <summary>
/// The kept conversations (SPEC.md CH-5.3; local-system.md D1, D4): off until Options, Keep conversations turns them
/// on; while on, each conversation is one file in <c>Documents\axKit\axChat\conversations</c> (the folder is handed in,
/// <see cref="AppPaths.ChatConversationsFolder"/> by the window, a test's own in the tests), its JSON encrypted for the
/// Windows account (DPAPI through <see cref="UserSecret"/>, for <see cref="Purpose"/>), never plain text on disk. The
/// file is named by the date and the time the conversation started and a number (<c>2026-11-30 1612 1.axchat</c>),
/// never by a word of it, since a file's name is no secret. A new file takes its name only when no file has it, in one
/// step (<see cref="WriteNew"/>, M1); a rewrite replaces a file that is there and never makes one again
/// (<see cref="Rewrite"/>). Only files named so are listed, opened, removed by their age or removed at the user's word;
/// nothing else in the folder is touched but a kept file's own leftover temporary file. A removal is the file's
/// deletion. Every read and write is the caller's to run off the window's thread (root rule 3).
/// </summary>
public static class KeptConversations
{
    public const string Extension = ".axchat";

    /// <summary>The version of the file's JSON.</summary>
    public const int Version = 1;

    /// <summary>The longest first words a row shows.</summary>
    public const int FirstWordsLength = 80;

    /// <summary>The purpose a kept file is protected for (DPAPI's extra entropy; the second look at C4, L5). A file kept before 2026-11-30 has none and is read as before, and written with it at its next write.</summary>
    public const string Purpose = "axChat conversation";

    /// <summary>What a rewrite answers when the file is not there any more: removed outside this window or for its age (M1).</summary>
    public const string GoneWords = "its file is gone: it was removed outside this window, or for its age";

    /// <summary>What a removal answers when another window holds the file (M1).</summary>
    public const string HeldElsewhereWords = "it is open in another axChat window";

    /// <summary>The highest number a name takes in one minute.</summary>
    public const int MostNumbers = 999999;

    /// <summary>The name of a kept file: the date, the time to the minute, a number, the extension; ASCII digits alone (L6).</summary>
    private static readonly Regex NamePattern = new(@"^([0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{4}) ([0-9]{1,6})\.axchat$", RegexOptions.CultureInvariant);

    /// <summary>A kept file's own temporary file, left by a write that ended in the middle: its name, a dot, 32 hexadecimal digits, ".tmp" (L2).</summary>
    private static readonly Regex TemporaryPattern = new(@"^(.+\.axchat)\.[0-9a-f]{32}\.tmp$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The name of a new kept file for a conversation started at <paramref name="started"/> (local time): its date and
    /// its time to the minute and the first number no file of <paramref name="taken"/> has, "2026-11-30 1612 1.axchat".
    /// Pure: no word of the conversation is in it. Two windows may both be given one name: only <see cref="WriteNew"/>
    /// takes it, in one step.
    /// </summary>
    public static string NameFor(DateTime started, IEnumerable<string> taken)
    {
        var names = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var number = 1;
        while (names.Contains(NameOf(started, number)))
        {
            number++;
        }

        return NameOf(started, number);
    }

    /// <summary>The kept name of a start and a number.</summary>
    public static string NameOf(DateTime started, int number) =>
        $"{started.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture)} {number}{Extension}";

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
            // H1, M2: the server as its keyed mark alone, never the address, the host or the connection's name.
            json.WriteString("server", conversation.Server);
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

    /// <summary>The conversation read back from its JSON; null when it is no kept conversation of a version this build reads. Pure. A file of batch C4 holds the connection's name and no mark: its server is none, and the name is not read.</summary>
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

            return new KeptConversation(started, Text(root, "server") ?? string.Empty, Text(root, "dialect") ?? string.Empty, Text(root, "model") ?? string.Empty, read);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>The file's text: the JSON encrypted for this Windows account and <see cref="Purpose"/> (DPAPI), as base64.</summary>
    public static string Encrypted(KeptConversation conversation) =>
        // Data written, the kept conversations: the conversation encrypted for this Windows account before it is written (CH-5.3, D1).
        UserSecret.Protect(ToJson(conversation), Purpose);

    /// <summary>The conversation from a file's text; null when this Windows account cannot decrypt it or it is no kept conversation. A file of batch C4, protected without a purpose, is read as before (L5).</summary>
    public static KeptConversation? Decrypted(string text) =>
        (UserSecret.Unprotect(text.Trim(), Purpose) ?? UserSecret.Unprotect(text.Trim())) is { } json ? FromJson(json) : null;

    /// <summary>
    /// A new kept file for a conversation that started at <paramref name="started"/> (M1): for each number in turn,
    /// the name's hold taken, then the file put in its place only when no file has that name, in one step (a move that
    /// never replaces), so that two windows never take one name and the file is whole from its first moment. Returns
    /// the name and its hold (the caller's to give back), or why not in the system's words; never throws (L4).
    /// </summary>
    public static (string? Name, KeptHold? Hold, string? Problem) WriteNew(string folder, DateTime started, KeptConversation conversation)
    {
        try
        {
            var taken = NamesIn(folder).ToHashSet(StringComparer.OrdinalIgnoreCase);
            for (var number = 1; number <= MostNumbers; number++)
            {
                var name = NameOf(started, number);
                if (taken.Contains(name) || KeptHold.Take(folder, name) is not { } hold)
                {
                    continue;
                }

                var problem = Create(folder, name, conversation);
                if (problem is null)
                {
                    return (name, hold, null);
                }

                hold.Dispose();
                if (problem != TakenWords)
                {
                    return (null, null, problem);
                }
            }

            return (null, null, "every number of that minute is taken");
        }
        catch (Exception ex)
        {
            return (null, null, ex.Message);
        }
    }

    /// <summary>What <see cref="Create"/> answers when a file of that name is there already.</summary>
    public const string TakenWords = "a file of that name is there already";

    /// <summary>
    /// The conversation written as a new file of exactly that name, never over a file that is there (<see cref="TakenWords"/>):
    /// written whole beside its place first, then moved in one step that never replaces. Null when written, else why
    /// not in the system's words; never throws (L4).
    /// </summary>
    public static string? Create(string folder, string fileName, KeptConversation conversation)
    {
        if (!IsKeptName(fileName))
        {
            return "The name is no kept conversation's";
        }

        var path = Path.Combine(folder, fileName);
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            var bytes = Encoding.UTF8.GetBytes(Encrypted(conversation));
            // Data written, the kept conversations: their folder, made if it is not there yet.
            Directory.CreateDirectory(folder);
            WriteTemporary(temporary, bytes);
            try
            {
                // Data written, the kept conversations: a new one put in place, only where no file has its name (M1).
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
    /// The conversation written over its file, whole or not at all, only while the file is there (M1): written beside
    /// it first, then put in its place by Windows' replace, which needs the file; when it is gone (removed outside
    /// this window or for its age) nothing is made again and the answer is <see cref="GoneWords"/>. Null when written,
    /// else why not in the system's words; never throws (L4).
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

        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            WriteTemporary(temporary, Encoding.UTF8.GetBytes(Encrypted(conversation)));
            try
            {
                // Data written, the kept conversations: the conversation, encrypted, over its file while Options, Keep conversations is on (CH-5.3).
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
        // Data written, the kept conversations: the encrypted text beside its file, before it takes the file's place.
        using var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static void Discard(string temporary)
    {
        try
        {
            // Data written, the kept conversations: a write's own temporary file, removed when the write did not finish.
            File.Delete(temporary);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The write's own failure is the one to say; the retention removes what is left (L2).
        }
    }

    /// <summary>A kept conversation read and decrypted; null when it is not there, not this account's, or damaged.</summary>
    public static KeptConversation? Read(string folder, string fileName) =>
        TextOf(folder, fileName) is { } text ? Decrypted(text) : null;

    /// <summary>
    /// A kept conversation read by the window that holds it (<see cref="KeptHold"/>): as <see cref="Read"/>, and a file
    /// protected without its purpose (kept before 2026-11-30) written again with it at once (the second look at C4b,
    /// L-c), so that it is read for its purpose alone from then on. A rewrite that fails leaves the file as it was.
    /// </summary>
    public static KeptConversation? ReadHeld(string folder, string fileName)
    {
        if (TextOf(folder, fileName) is not { } text || Decrypted(text) is not { } conversation)
        {
            return null;
        }

        if (UserSecret.Unprotect(text.Trim(), Purpose) is null)
        {
            KeepLastWritten(Path.Combine(folder, fileName), () => Rewrite(folder, fileName, conversation));
        }

        return conversation;
    }

    /// <summary>
    /// A rewrite that changes nothing of the conversation (its purpose added, L-c) keeps the file's last-write time,
    /// so that Keep conversations for counts from the conversation's own last write and opening a file never renews it
    /// (the second look at C4c, L2). A time that cannot be read or set leaves the file as the rewrite left it.
    /// </summary>
    private static void KeepLastWritten(string path, Func<string?> rewrite)
    {
        DateTime written;
        try
        {
            written = File.GetLastWriteTimeUtc(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            rewrite();
            return;
        }

        if (rewrite() is not null)
        {
            return;
        }

        try
        {
            // Data written, the kept conversations: the file's last-write time put back after its purpose was added.
            File.SetLastWriteTimeUtc(path, written);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The rewrite stands; the file only counts as written now for its retention.
        }
    }

    /// <summary>A kept file's text, read beside a window's hold and a write in progress alike; null when it is not there or cannot be read.</summary>
    private static string? TextOf(string folder, string fileName)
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

            // Others may read and write while this reads.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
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

    /// <summary>
    /// Removes the kept files older than the retention (at axChat's start), each only when no window holds it (M1), and
    /// a kept file's leftover temporary file older than the retention (L2); the number of kept files removed.
    /// </summary>
    public static int RemoveExpired(string folder, KeepFor keep, DateTime nowUtc)
    {
        if (Cutoff(nowUtc, keep) is not { } cutoff || !Directory.Exists(folder))
        {
            return 0;
        }

        try
        {
            var files = NamesIn(folder).Select(name => (name, File.GetLastWriteTimeUtc(Path.Combine(folder, name)))).ToList();
            var removed = Expired(files, nowUtc, keep).Count(name => Remove(folder, name) is null);
            foreach (var temporary in Directory.GetFiles(folder, "*.tmp").Select(Path.GetFileName).OfType<string>())
            {
                if (TemporaryPattern.Match(temporary) is { Success: true } match && IsKeptName(match.Groups[1].Value)
                    && File.GetLastWriteTimeUtc(Path.Combine(folder, temporary)) < cutoff)
                {
                    Discard(Path.Combine(folder, temporary));
                }
            }

            return removed;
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
    /// Removes one kept conversation, its file deleted (CH-5.3, D4), only while no other window holds it (M1): with
    /// <paramref name="held"/>, the caller's own hold of that file, else a hold taken for the removal and given back.
    /// Null when it was there and is gone; else why not: <see cref="HeldElsewhereWords"/>, that it is gone already, or
    /// the system's words. Never throws.
    /// </summary>
    public static string? Remove(string folder, string fileName, KeptHold? held = null)
    {
        if (!IsKeptName(fileName))
        {
            return "The name is no kept conversation's";
        }

        var own = held is not null && string.Equals(held.FileName, fileName, StringComparison.OrdinalIgnoreCase) ? null : KeptHold.Take(folder, fileName);
        if (own is null && (held is null || !string.Equals(held.FileName, fileName, StringComparison.OrdinalIgnoreCase)))
        {
            return HeldElsewhereWords;
        }

        try
        {
            var path = Path.Combine(folder, fileName);
            if (!File.Exists(path))
            {
                return "it is gone already";
            }

            // Data written, the kept conversations: one removed, at the user's word or for its age (CH-5.3, D4).
            File.Delete(path);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
        finally
        {
            own?.Dispose();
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
