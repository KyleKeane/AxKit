using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AxKit.Core;

/// <summary>
/// How every app's settings file is read and written (docs/axKit/SPEC.md AX-5.3, AX-5.7): JSON with camel-case keys and
/// enum names, comments and trailing commas tolerated. <see cref="Load{T}"/> reads; <see cref="Change{T}"/> is the one
/// way a settings file is written: the file read fresh, one change made on it, and written whole. A missing or
/// unreadable file gives the defaults and, when it was unreadable, an error text for the app to report once; a value
/// that does not read gives its default and stays in the file as it is until the user sets that setting. Each app's
/// settings class is a plain class of properties with defaults and does its own sanity checks after reading.
/// </summary>
public static class SettingsFile
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>
    /// The file read, or the defaults: a missing file gives them without an error, a file that could not be opened
    /// or holds no object gives them with <paramref name="error"/>, and one value that does not read costs that
    /// value alone (AX-5.3): the default stands in for it, and the file keeps it as it is (<see cref="Change{T}"/>).
    /// Reading writes nothing, so a window may read as often as it needs to.
    /// </summary>
    public static T Load<T>(string path, out string? error) where T : class, new() => ReadObject<T>(path, out error, out _) ?? new T();

    /// <summary>
    /// The settings a text already read holds, by the same reading as <see cref="Load{T}"/> (one value that does not
    /// read costs that value alone; no object gives the defaults), for a reader that took the text itself, once and
    /// without the retries of a held file (<c>Events.RefusalWords</c>, on a window's thread). Reads and writes no file.
    /// </summary>
    public static T Parse<T>(string text) where T : class, new() => FromText<T>(text, out _, out _) ?? new T();

    /// <summary>What the error text says before the names of the values that did not read; axHelp's guide quotes it, so that Claude can explain it.</summary>
    public const string NotUnderstood = "these settings were not understood and are at their defaults";

    /// <summary>
    /// What a window whose load could not read the file says once, at the end of <see cref="NotReadHeading"/> (AX-5.3):
    /// such a window writes nothing for as long as it is open, and a new start reads the file again. The not-written
    /// sentence of its first change does not repeat it (<see cref="NotWritten"/>, AX-5.9).
    /// </summary>
    public const string NothingSavedUntilStarted = "Nothing is saved until the app is started again.";

    /// <summary>What a window says before a load's error text when the file could not be read at all: not opened, or no JSON a setting could be taken from; it ends with <see cref="NothingSavedUntilStarted"/> (one literal, which the table of cases reads off the source; SettingsFileTests holds the two together).</summary>
    public const string NotReadHeading = "The settings file could not be read, so the defaults are used. Nothing is saved until the app is started again.";

    /// <summary>What a window says before the error text of <see cref="NotUnderstood"/>: the file was read and is in use, so <see cref="NotReadHeading"/> would be untrue of it.</summary>
    public const string PartlyReadHeading = "The settings file was read, except for the settings named here.";

    /// <summary>The sentence a window puts before a load's error text: which of the two cases the text is of.</summary>
    public static string Heading(string error) =>
        error.Contains(NotUnderstood, StringComparison.Ordinal) ? PartlyReadHeading : NotReadHeading;

    /// <summary>
    /// Whether a load's error says the file could not be read at all (<see cref="NotReadHeading"/>): what was loaded is
    /// the defaults, and nothing of it may be written over the file, a list least of all (AX-5.3: a held file freed
    /// after the load would otherwise have its history written over by the window's empty one).
    /// </summary>
    public static bool NotRead(string? error) => error is not null && Heading(error) == NotReadHeading;

    /// <summary>
    /// Whether a load with <paramref name="error"/> read the value of <paramref name="member"/> (its name in the file,
    /// any case), so that the value may act on anything outside the settings file (AX-5.3): kept files removed by their
    /// age, the Run key of Start with Windows, the update check at start. True after a load with no error, and after one
    /// that read the file but not some other values: a value that read is the user's own, whatever else did not read.
    /// False after a load that could not read the file at all (<see cref="NotRead"/>), whose every value is the default,
    /// and when the error names the member among the values not understood (<see cref="NotUnderstood"/>), whose value
    /// is then its default. A setting the user changes in the window acts as always.
    /// </summary>
    public static bool ValueRead(string? error, string member)
    {
        if (error is null)
        {
            return true;
        }

        if (NotRead(error))
        {
            return false;
        }

        // "<path>: these settings were not understood and are at their defaults: a, b." and perhaps a sentence after it.
        var marker = NotUnderstood + ": ";
        var at = error.IndexOf(marker, StringComparison.Ordinal);
        if (at < 0)
        {
            return false;
        }

        var names = error[(at + marker.Length)..];
        var end = names.IndexOf(". ", StringComparison.Ordinal);
        names = end >= 0 ? names[..end] : names.TrimEnd('.');
        return !names.Split(", ").Any(name => string.Equals(name, member, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// What a window says, once in its run, when a change of its settings could not be written (AX-5.9), after a load
    /// that could not read the file as after a write that failed on a file that was read: the first has said
    /// <see cref="NothingSavedUntilStarted"/> at the start already. The log holds every failure with its reason.
    /// </summary>
    public const string NotWritten = "Settings could not be saved: the settings file could not be read or written. What you change lasts until this window closes.";

    /// <summary>The file's text; a file another program holds is tried again three times, a tenth of a second apart, before the failure counts.</summary>
    private static string ReadText(string path)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException) when (attempt < 3)
            {
                Thread.Sleep(100);
            }
        }
    }

    /// <summary>
    /// The settings of a text one or more of whose values do not read: each top-level property is tried by
    /// itself, those that do not read are left out, and the rest is loaded. <c>NotRead</c> holds each member left out,
    /// by its name in the file, with its value as the file holds it, for the error to name and for
    /// <see cref="Change{T}"/> to write back (<see cref="WithNotRead"/>). Null settings when the text is no JSON object
    /// or still does not read without them.
    /// </summary>
    private static (T? Settings, JsonObject NotRead) WithoutWhatDoesNotRead<T>(string text) where T : class, new()
    {
        var notRead = new JsonObject();
        try
        {
            var options = new JsonNodeOptions { PropertyNameCaseInsensitive = true };
            var reading = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            if (JsonNode.Parse(text, options, reading) is not JsonObject whole)
            {
                return (null, notRead);
            }

            var kept = new JsonObject();
            foreach (var (name, value) in whole)
            {
                var one = new JsonObject { [name] = value?.DeepClone() };
                try
                {
                    JsonSerializer.Deserialize<T>(one.ToJsonString(), JsonOptions);
                    kept[name] = value?.DeepClone();
                }
                catch (JsonException)
                {
                    notRead[name] = value?.DeepClone();
                }
            }

            return notRead.Count == 0 ? (null, notRead) : (JsonSerializer.Deserialize<T>(kept.ToJsonString(), JsonOptions) ?? new T(), notRead);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            // InvalidOperationException: a value that is no text (a lone surrogate escape) throws it as it is written
            // out again, so such a file is one that cannot be read, never one a change writes back.
            return (null, notRead);
        }
    }

    /// <summary>
    /// The text a change writes when the file it read held values that did not read (AX-5.3; the maintainer's answer
    /// of 2026-12-14, "Keep my value"): <paramref name="after"/>, the settings as the change left them, with each member
    /// of <paramref name="notRead"/> put back as the file held it, so that it rides along through every write as a
    /// member this version does not know does (AX-5.8), the saving of the window's place included. A member the change
    /// set is the one exception: its new value replaces the file's. The change set it when its value in
    /// <paramref name="after"/> differs from its value in <paramref name="before"/>, the default it was read as; a
    /// change that sets it to that very default leaves the file's value in place. Pure.
    /// </summary>
    private static string WithNotRead(string before, string after, JsonObject notRead)
    {
        var was = JsonNode.Parse(before)!.AsObject();
        var now = JsonNode.Parse(after)!.AsObject();
        foreach (var (name, value) in notRead)
        {
            // The serializer's spelling of the member when it writes one (the file may spell it in another case).
            var key = now.Select(member => member.Key).FirstOrDefault(written => string.Equals(written, name, StringComparison.OrdinalIgnoreCase)) ?? name;
            if (JsonNode.DeepEquals(MemberOf(was, key), MemberOf(now, key)))
            {
                now[key] = value?.DeepClone();
            }
        }

        return now.ToJsonString(JsonOptions);
    }

    /// <summary>A member's value, null when the object has none.</summary>
    private static JsonNode? MemberOf(JsonObject json, string key) => json.TryGetPropertyValue(key, out var value) ? value : null;

    /// <summary>
    /// Every copy of an unreadable file kept beside it (<see cref="KeepBadCopy"/>): <c>.bad</c> and each second name
    /// <c>.bad-…</c>, each written as <paramref name="path"/> with its ending, in the order of their names. What makes
    /// or removes such copies asks here, so that a second name is never overlooked (axClipboard deletes a copy that holds
    /// what an earlier version kept). It throws what listing the folder throws.
    /// </summary>
    public static IReadOnlyList<string> BadCopies(string path)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var name = Path.GetFileName(path);
        var copies = new List<string>();
        foreach (var copy in Directory.GetFiles(folder, name + ".bad*"))
        {
            var ending = Path.GetFileName(copy).Substring(name.Length);
            if (ending == ".bad" || ending.StartsWith(".bad-", StringComparison.Ordinal))
            {
                copies.Add(path + ending);
            }
        }

        copies.Sort(StringComparer.Ordinal);
        return copies;
    }

    /// <summary>
    /// The unreadable file copied next to itself as .bad for mending. Once: not again while the copy is as new as the
    /// file (the Window menu reads the recently closed list at every opening, and would otherwise copy and log each
    /// time). A copy never replaces an older one: when <c>.bad</c> is there, the new copy is named
    /// <c>.bad-yyyyMMddTHHmmssZ</c> (UTC, sortable), and <c>-2</c>, <c>-3</c> and so on after it while that name is taken.
    /// False when a copy as new as the file is there already or none can be made; <paramref name="kept"/> is then null.
    /// </summary>
    private static bool KeepBadCopy(string path, out string? kept)
    {
        // BadCopies throws what the listing throws, into the catch below: with the folder unreadable no copy is made.
        kept = null;
        try
        {
            var fileTime = File.GetLastWriteTimeUtc(path);
            foreach (var copy in BadCopies(path))
            {
                if (File.GetLastWriteTimeUtc(copy) >= fileTime)
                {
                    return false;
                }
            }

            var bad = path + ".bad";
            if (File.Exists(bad))
            {
                var stem = bad + "-" + DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", System.Globalization.CultureInfo.InvariantCulture);
                bad = stem;
                for (var n = 2; File.Exists(bad); n++)
                {
                    bad = stem + "-" + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
            }

            File.Copy(path, bad, overwrite: false); // Data written, unreadable-settings-copy: a copy of the file that did not read.
            kept = bad;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>How long a change waits for another window's change of the same file to end, before it gives up.</summary>
    public const int MutexWaitMilliseconds = 2000;

    /// <summary>
    /// One change of a settings file (AX-5.7): under the file's mutex, the file read fresh (as <see cref="Load{T}"/> reads
    /// it, with its bad-file copy and its per-value recovery), <paramref name="change"/> run on what was read, and that
    /// written whole or not at all (<see cref="SafeFile"/>). So the file gains exactly what the change touched and keeps
    /// what another window or program wrote, the members this version does not know among them, and each value that
    /// did not read as the file holds it unless the change set that setting (<see cref="WithNotRead"/>). A missing file is an
    /// empty object. False, nothing written and the reason logged, when the mutex was not had in time (a bounded wait,
    /// never a hang), when the file is there and could not be opened or read as an object, or when the write failed.
    /// <paramref name="sanitize"/>, the app's own sanitizing as its load runs it, is run on what was read before
    /// <paramref name="change"/>, and a run through axKit Tools compares the change with what it made: so a file that
    /// still holds what the sanitizing takes out (a retired name) does not refuse the window's place.
    /// </summary>
    public static bool Change<T>(string path, Action<T> change, Action<T>? sanitize = null) where T : class, new()
    {
        try
        {
            using var mutex = new Mutex(false, MutexName(path));
            if (!FileMutex.Held(mutex, MutexWaitMilliseconds))
            {
                Log.Error("Settings could not be saved: another window was writing " + Path.GetFileName(path));
                return false;
            }

            try
            {
                if (ReadObject<T>(path, out _, out var notRead) is not { } settings)
                {
                    Log.Error("Settings could not be saved: the file could not be read, so it is not replaced: " + Path.GetFileName(path));
                    return false;
                }

                sanitize?.Invoke(settings);
                var before = JsonSerializer.Serialize(settings, JsonOptions);
                change(settings);
                var after = JsonSerializer.Serialize(settings, JsonOptions);
                // Settings are the user's (docs/axKit/mcp.md MC-7): in a run through axKit
                // Tools, allowed or not, nothing is written but the window's place, which a window keeps whoever moved
                // it (ToolDoor.Exceptions).
                var inRun = ToolScope.State != ToolRunState.Outside;
                var placeOnly = inRun && OnlyPlaceDiffers(before, after);
                if (inRun && !placeOnly && ToolDoor.SettingsCheck() is not null)
                {
                    return false;
                }

                // A value of the file that did not read stays as the file holds it, unless this change set it (AX-5.3).
                var text = notRead is null ? after : WithNotRead(before, after, notRead);

                if (Path.GetDirectoryName(path) is { Length: > 0 } directory)
                {
                    Directory.CreateDirectory(directory);
                }

                if (placeOnly)
                {
                    SafeFile.WritePastDoor(path, text);
                }
                else
                {
                    SafeFile.WriteAllText(path, text);
                }

                return true;
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            Log.Error("Settings could not be saved: " + Path.GetFileName(path), ex);
            return false;
        }
    }

    /// <summary>
    /// The settings file an app kept under its name before a rename, taken over once (docs/axKit/SPEC.md AX-5.2a):
    /// when <paramref name="path"/> is missing and <paramref name="oldPath"/> is there, the old file's bytes are written
    /// to <paramref name="path"/> whole, under the new file's mutex (<see cref="MutexName"/>, the one
    /// <see cref="Change{T}"/> takes, so that no change of the new file runs beside it) and through
    /// <see cref="SafeFile"/> (the tool door and the atomic write; never File.Copy, which passes the door), after the
    /// settings door (<see cref="ToolDoor.SettingsRefused"/>), as every write of settings is. A copy: the old file is
    /// never deleted, moved or changed, so an older axKit started again still finds its own. Nothing is done when the
    /// new file is there, so it happens once, nor when the old one is not; the new file is looked for before the mutex
    /// is taken and again under it, so that a start after the take-over takes no lock and cannot fail here. Null when
    /// nothing is owed: the copy made, or nothing to copy. The reason, logged, when
    /// the old file was there and could not be copied (the mutex not had in time, the old file held by another program,
    /// the write refused): the caller then loads as from a file not read (<see cref="NotRead"/>), so that this run
    /// writes nothing over the new file and the next start tries again; without that, the first change would write a
    /// file of defaults and the old values would never be taken. A write that fails after it made the new file (another
    /// program taking the room between SafeFile's check and its write in place, or another fault half way through it)
    /// has what it made deleted, under the lock, since the file was absent there: a
    /// cut file left would be found by every later start and the old values never taken.
    /// </summary>
    public static string? TakeOver(string oldPath, string path)
    {
        if (File.Exists(path))
        {
            return null;
        }

        try
        {
            using var mutex = new Mutex(false, MutexName(path));
            if (!FileMutex.Held(mutex, MutexWaitMilliseconds))
            {
                const string held = "another window was writing the settings file";
                return TakeOverFailed(oldPath, path, held, held);
            }

            var writing = false;
            try
            {
                if (File.Exists(path) || !File.Exists(oldPath))
                {
                    return null;
                }

                // Settings are the user's (docs/axKit/mcp.md MC-7): in a run through axKit Tools nothing is taken over,
                // and the refusal is a copy that failed, tried again at the next start.
                ToolDoor.SettingsRefused();
                var bytes = File.ReadAllBytes(oldPath);
                if (Path.GetDirectoryName(path) is { Length: > 0 } directory)
                {
                    Directory.CreateDirectory(directory); // Data written, earlier-folders: an earlier settings file taken over.
                }

                // From here a failure may have left a file at path, which was absent under this lock: only this call made it.
                writing = true;
                SafeFile.WriteAllBytes(path, bytes); // Data written, earlier-folders: an earlier settings file taken over.
                Log.Info($"Settings taken over: {Path.GetFileName(oldPath)} copied to {Path.GetFileName(path)}; the old file is kept as it was");
                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (writing)
                {
                    // Not tested: a write in place that fails after it made its file (the room taken by another program
                    // after SafeFile's check, another fault half way) cannot be brought about in a test without a
                    // stand-in for the file system, which the plain code has none of (B-10).
                    try
                    {
                        File.Delete(path); // Data written, earlier-folders: an earlier settings file taken over.
                    }
                    catch (Exception deleting) when (deleting is IOException or UnauthorizedAccessException)
                    {
                        Log.Error($"Settings not taken over, and what was written of {Path.GetFileName(path)} could not be deleted ({deleting.GetType().Name}); delete it, and the next start takes {Path.GetFileName(oldPath)} over");
                    }
                }

                return TakeOverFailed(oldPath, path, ex.Message, ex.GetType().Name);
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            return TakeOverFailed(oldPath, path, ex.Message, ex.GetType().Name);
        }
    }

    /// <summary>
    /// The error of a take-over that could not be made (<see cref="TakeOver"/>), logged; a text <see cref="NotRead"/>
    /// takes for a file not read. The window's notice is the error with both paths and <paramref name="reason"/>; the log
    /// line names the two files without their folders and gives <paramref name="logged"/>, which names no folder either
    /// (an exception's type, whose message may hold the path).
    /// </summary>
    private static string TakeOverFailed(string oldPath, string path, string reason, string logged)
    {
        Log.Error($"Settings not taken over, using defaults until the next start: {Path.GetFileName(oldPath)} could not be copied to {Path.GetFileName(path)} ({logged}).");
        return $"{path}: the settings of {oldPath} could not be taken over ({reason}).";
    }

    /// <summary>
    /// Whether two texts of the same settings differ in the window's place alone (<c>window</c>, <see cref="WindowSettings.Window"/>),
    /// or not at all: the one change a run through axKit Tools may write (<see cref="ToolDoor.Exceptions"/>). Pure.
    /// </summary>
    public static bool OnlyPlaceDiffers(string before, string after)
    {
        if (JsonNode.Parse(before) is not JsonObject was || JsonNode.Parse(after) is not JsonObject now)
        {
            return false;
        }

        var names = was.Select(member => member.Key).Union(now.Select(member => member.Key), StringComparer.Ordinal);
        return names.All(name => string.Equals(name, "window", StringComparison.OrdinalIgnoreCase)
            || JsonNode.DeepEquals(was[name], now[name]));
    }

    /// <summary>
    /// Whether the file is there, was opened and holds no object a setting could be taken from ("{ not json", "[]"),
    /// or names a member twice (<see cref="NamesAMemberTwice"/>):
    /// the one case in which <see cref="Change{T}"/> refuses a file it could read. It answers and writes nothing, not
    /// even the copy beside the file; it reads under the file's mutex (a thread that holds it already takes it again).
    /// False when the file is missing, could not be opened, or the mutex was not had. Two callers: AI help's snapshot
    /// (<c>AiFolderCheck.Remember</c>), whose file decides nothing and is moved aside by its own code, and the doors of
    /// axKit Tools (<c>McpAccess.Change</c>), which ask after a refused change which words to say: those of no object, or
    /// those that say to try again; every settings file is still written by <see cref="Change{T}"/> alone.
    /// </summary>
    internal static bool HoldsNoObject<T>(string path) where T : class, new()
    {
        try
        {
            using var mutex = new Mutex(false, MutexName(path));
            if (!FileMutex.Held(mutex, MutexWaitMilliseconds))
            {
                return false;
            }

            try
            {
                return File.Exists(path) && FromText<T>(ReadText(path), out _, out _) is null;
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            return false;
        }
    }

    /// <summary>The name of a settings file's mutex: the same for every process that changes that file, whatever the case of its path.</summary>
    public static string MutexName(string path) => FileMutex.Name("AxKit.Settings.", path);

    /// <summary>
    /// The file read: a missing file is an empty object; null when the file is there and could not be opened or
    /// holds no object a setting could be taken from. One value that does not read costs that value alone. An
    /// unreadable file is copied beside itself as .bad once; a file read in part is copied only while no .bad is there.
    /// <paramref name="error"/> says what did not read;
    /// <paramref name="notRead"/> holds the values that did not read as the file holds them, null when there are none.
    /// </summary>
    private static T? ReadObject<T>(string path, out string? error, out JsonObject? notRead) where T : class, new()
    {
        error = null;
        notRead = null;
        // A file an earlier version left in another case takes the path's spelling (AX-5.1).
        FileCase.Match(path);
        if (!File.Exists(path))
        {
            return new T();
        }

        string text;
        try
        {
            text = ReadText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The file is there and could not be opened (a sync client, a backup or a virus scanner held it).
            error = $"{path}: {ex.Message}";
            Log.Error("Settings not readable, using defaults: " + error);
            return null;
        }

        var settings = FromText<T>(text, out var problem, out notRead);
        if (problem is not null)
        {
            error = $"{path}: {problem}";
            // A file read in part keeps its values that did not read (WithNotRead), so it reads in part again after
            // every write: the first copy is the one of the file as the user left it, and is never copied over.
            var partly = notRead is not null;
            if (!(partly && File.Exists(path + ".bad")) && KeepBadCopy(path, out var kept))
            {
                error += $" A copy is kept as {kept}.";
                // Logged here once per file, for every app, when the copy is made; the window says it too, as a notice.
                Log.Error((partly ? "Settings read in part: " : "Settings not readable, using defaults: ") + error);
            }
        }

        return settings;
    }

    /// <summary>
    /// The settings a file's text holds: null when it holds no object a setting could be taken from ("null" among
    /// them, and a text that names a member twice, <see cref="NamesAMemberTwice"/>). One value that does not read
    /// costs that value alone. <paramref name="problem"/> says what did not
    /// read, null when everything did; <paramref name="notRead"/> holds those values as the text holds them, null when
    /// there are none or the text gave no settings. Reads nothing and writes nothing.
    /// </summary>
    private static T? FromText<T>(string text, out string? problem, out JsonObject? notRead) where T : class, new()
    {
        problem = null;
        notRead = null;
        string? twice;
        try
        {
            twice = NamesAMemberTwice(text);
        }
        catch (InvalidOperationException ex)
        {
            // A name that is no text (a lone surrogate escape, "\uD800"): .NET throws this at its first read, not a
            // JsonException, so the file is one that cannot be read like any other.
            problem = ex.Message;
            return null;
        }

        // Which of two values of one name was meant is not guessed (AX-5.3): nothing is taken from such a file.
        // Security rule SR-1: Every app's door to axKit Tools is closed until the user opens it.
        if (twice is not null)
        {
            problem = $"it names \"{twice}\" twice.";
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(text, JsonOptions);
        }
        catch (JsonException ex)
        {
            // One value that does not read costs that value alone, when the text is an object at all.
            var (settings, members) = WithoutWhatDoesNotRead<T>(text);
            problem = settings is null ? ex.Message : $"{NotUnderstood}: {string.Join(", ", members.Select(member => member.Key))}.";
            notRead = settings is null ? null : members;
            return settings;
        }
    }

    /// <summary>
    /// The first name the text uses twice in one object, anywhere in it, as the file spells it (escapes read), the case of
    /// the names aside as the reading takes them (<c>PropertyNameCaseInsensitive</c>; every dictionary of a settings class
    /// is matched without case too); null when there is none.
    /// .NET reads such a text without a word, the serializer keeping the last value and <c>JsonNode</c> throwing an
    /// <c>ArgumentException</c> at the first walk of its members. Null for a text that is no JSON: the reading says so.
    /// A name that is no text (a lone surrogate escape) throws <c>InvalidOperationException</c>, which
    /// <see cref="FromText{T}"/> takes as a file that cannot be read.
    /// </summary>
    private static string? NamesAMemberTwice(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return Twice(document.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }

        static string? Twice(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Array)
            {
                return element.EnumerateArray().Select(Twice).FirstOrDefault(name => name is not null);
            }

            if (element.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var member in element.EnumerateObject())
            {
                if (!names.Add(member.Name))
                {
                    return member.Name;
                }

                if (Twice(member.Value) is { } inside)
                {
                    return inside;
                }
            }

            return null;
        }
    }
}
