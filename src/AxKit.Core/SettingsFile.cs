using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AxKit.Core;

/// <summary>
/// How every app's settings file is read and written (docs/axKit/SPEC.md AX-5.3, AX-5.7): JSON with camel-case keys and
/// enum names, comments and trailing commas tolerated. <see cref="Load{T}"/> reads; <see cref="Change{T}"/> is the one
/// way a settings file is written: the file read fresh, one change made on it, and written whole. A missing or
/// unreadable file gives the defaults and, when it was unreadable, an error text for the app to report once. Each app's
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
    /// value alone (AX-5.3). Reading writes nothing, so a window may read as often as it needs to.
    /// </summary>
    public static T Load<T>(string path, out string? error) where T : class, new() => ReadObject<T>(path, out error) ?? new T();

    /// <summary>What the error text says before the names of the values that did not read; axHelp's guide quotes it, so that Claude can explain it.</summary>
    public const string NotUnderstood = "these settings were not understood and are at their defaults";

    /// <summary>
    /// What a window whose load could not read the file adds to what it says (AX-5.3):
    /// such a window writes nothing for as long as it is open, and a new start reads the file again.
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
    /// Whether what a load gave may act on anything outside the settings file (AX-5.3):
    /// kept files removed by their age, the Run key of Start with Windows. Only after a load with no error at all.
    /// After a load that could not read, every value is the default; after one that read the file but not some of its
    /// values, each of those is at its default, and the load names them in the words of its error alone, so no value
    /// of it is trusted to delete or overwrite. A setting the user changes in the window acts as always.
    /// </summary>
    public static bool ReadWhole(string? error) => error is null;

    /// <summary>
    /// What a window says, once in its run, when a change of its settings could not be written (AX-5.9); the log
    /// holds every failure with its reason.
    /// </summary>
    public const string NotWritten = "Settings could not be saved: the settings file could not be read or written. What you change lasts until this window closes.";

    /// <summary>
    /// The not-written sentence a window says at its first change not written (AX-5.9): <see cref="NotWritten"/>, and
    /// after a load that could not read the file (<see cref="NotRead"/>), which keeps every change from being written
    /// for as long as the window is open, <see cref="NothingSavedUntilStarted"/> after it. A write that failed on a
    /// file that was read says <see cref="NotWritten"/> alone.
    /// </summary>
    public static string NotWrittenWords(string? loadError) =>
        NotRead(loadError) ? NotWritten + " " + NothingSavedUntilStarted : NotWritten;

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
    /// itself, those that do not read are left out and named, and the rest is loaded. Null when the text is no JSON
    /// object or still does not read without them.
    /// </summary>
    private static (T? Settings, IReadOnlyList<string> Dropped) WithoutWhatDoesNotRead<T>(string text) where T : class, new()
    {
        var dropped = new List<string>();
        try
        {
            var options = new System.Text.Json.Nodes.JsonNodeOptions { PropertyNameCaseInsensitive = true };
            var reading = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            if (System.Text.Json.Nodes.JsonNode.Parse(text, options, reading) is not System.Text.Json.Nodes.JsonObject whole)
            {
                return (null, dropped);
            }

            var kept = new System.Text.Json.Nodes.JsonObject();
            foreach (var (name, value) in whole)
            {
                var one = new System.Text.Json.Nodes.JsonObject { [name] = value?.DeepClone() };
                try
                {
                    JsonSerializer.Deserialize<T>(one.ToJsonString(), JsonOptions);
                    kept[name] = value?.DeepClone();
                }
                catch (JsonException)
                {
                    dropped.Add(name);
                }
            }

            return dropped.Count == 0 ? (null, dropped) : (JsonSerializer.Deserialize<T>(kept.ToJsonString(), JsonOptions) ?? new T(), dropped);
        }
        catch (JsonException)
        {
            return (null, dropped);
        }
    }

    /// <summary>
    /// The unreadable file copied next to itself as .bad for mending. Once: not again while the copy is as new as the
    /// file (the Window menu reads the recently closed list at every opening, and would otherwise copy and log each
    /// time). False when the copy is there already or cannot be made.
    /// </summary>
    private static bool KeepBadCopy(string path)
    {
        var bad = path + ".bad";
        try
        {
            if (File.Exists(bad) && File.GetLastWriteTimeUtc(bad) >= File.GetLastWriteTimeUtc(path))
            {
                return false;
            }

            File.Copy(path, bad, overwrite: true);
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
    /// what another window or program wrote, the members this version does not know among them. A missing file is an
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
                if (ReadObject<T>(path, out _) is not { } settings)
                {
                    Log.Error("Settings could not be saved: the file could not be read, so it is not replaced: " + Path.GetFileName(path));
                    return false;
                }

                sanitize?.Invoke(settings);
                var before = ToolScope.State == ToolRunState.Outside ? null : JsonSerializer.Serialize(settings, JsonOptions);
                change(settings);
                var text = JsonSerializer.Serialize(settings, JsonOptions);
                // Settings are the user's (docs/axKit/mcp.md MC-7): in a run through axKit
                // Tools, allowed or not, nothing is written but the window's place, which a window keeps whoever moved
                // it (ToolDoor.Exceptions).
                var placeOnly = before is not null && OnlyPlaceDiffers(before, text);
                if (before is not null && !placeOnly && ToolDoor.SettingsCheck() is not null)
                {
                    return false;
                }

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
                    Directory.CreateDirectory(directory);
                }

                // From here a failure may have left a file at path, which was absent under this lock: only this call made it.
                writing = true;
                SafeFile.WriteAllBytes(path, bytes);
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
                        File.Delete(path);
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
    /// Whether the file is there, was opened and holds no object a setting could be taken from ("{ not json", "[]"):
    /// the one case in which <see cref="Change{T}"/> refuses a file it could read. It answers and writes nothing, not
    /// even the copy beside the file; it reads under the file's mutex (a thread that holds it already takes it again).
    /// False when the file is missing, could not be opened, or the mutex was not had. For AI help's snapshot alone
    /// (<c>AiFolderCheck.Remember</c>), whose file decides nothing and is moved aside by
    /// its own code; every settings file is still written by <see cref="Change{T}"/> alone.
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
                return File.Exists(path) && FromText<T>(ReadText(path), out _) is null;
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
    /// unreadable file is copied beside itself as .bad once. <paramref name="error"/> says what did not read.
    /// </summary>
    private static T? ReadObject<T>(string path, out string? error) where T : class, new()
    {
        error = null;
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

        var settings = FromText<T>(text, out var problem);
        if (problem is not null)
        {
            error = $"{path}: {problem}";
            if (KeepBadCopy(path))
            {
                error += $" A copy is kept as {path}.bad.";
                // Logged here once per file, for every app, when the copy is made; the window says it too, as a notice.
                Log.Error("Settings not readable, using defaults: " + error);
            }
        }

        return settings;
    }

    /// <summary>
    /// The settings a file's text holds: null when it holds no object a setting could be taken from ("null" among
    /// them). One value that does not read costs that value alone. <paramref name="problem"/> says what did not
    /// read, null when everything did. Reads nothing and writes nothing.
    /// </summary>
    private static T? FromText<T>(string text, out string? problem) where T : class, new()
    {
        problem = null;
        try
        {
            return JsonSerializer.Deserialize<T>(text, JsonOptions);
        }
        catch (JsonException ex)
        {
            // One value that does not read costs that value alone, when the text is an object at all.
            var (settings, dropped) = WithoutWhatDoesNotRead<T>(text);
            problem = settings is null ? ex.Message : $"{NotUnderstood}: {string.Join(", ", dropped)}.";
            return settings;
        }
    }
}
