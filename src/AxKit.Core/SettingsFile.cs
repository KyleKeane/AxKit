using System.Text.Json;
using System.Text.Json.Serialization;

namespace AxKit.Core;

/// <summary>
/// How every app's settings file is read and written (docs/axKit/SPEC.md AX-5.3): JSON with camel-case keys and enum
/// names, comments and trailing commas tolerated. A missing or unreadable file gives the defaults and, when it was
/// unreadable, an error text for the app to report once. Each app's settings class is a plain class of properties
/// with defaults; it calls these two methods and does its own sanity checks after loading.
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

    /// <summary>Loads the file, or returns defaults. <paramref name="error"/> describes an unreadable file.</summary>
    public static T Load<T>(string path, out string? error) where T : class, new()
    {
        var settings = Read<T>(path, out error, out var opened);
        if (opened)
        {
            // R-62: what this window holds as loaded, against which its next save tells what it changed itself.
            TakeView(path, settings);
        }
        else
        {
            PassOver(path);
        }

        return settings;
    }

    /// <summary>
    /// The file was there and could not be opened at the window's own load (R-51): no save writes it in this run, until
    /// a later load of the window's own reads it (<see cref="TakeView{T}"/>). Called by a load alone, never by a read
    /// that only looks: a read held for a moment in a window's mid-life (a scanner, a backup) stopped every later save
    /// of the run without a word (the second look at 3f36a19a, H1).
    /// </summary>
    public static void PassOver(string path)
    {
        lock (NotRead)
        {
            NotRead.Add(Path.GetFullPath(path));
        }
    }

    /// <summary>
    /// The settings as <paramref name="settings"/> holds them taken as what this window holds as loaded (R-62): by
    /// <see cref="Load{T}"/>, or by an app's own load after it has put the values it reads in order, so that a value it
    /// changed on reading (a migration) is not taken at the next save for a change of the user's that overrides another
    /// window's later one (the second look at 07535342, L3). <paramref name="asRead"/>, the settings as they were read
    /// before the app put them in order: a member it took out (a retired setting) is in the view as read, so that the
    /// next save drops it from the file as one this window writes no longer.
    /// </summary>
    public static void TakeView<T>(string path, T settings, string? asRead = null) where T : class
    {
        // The window's own load read the file: what it holds is the file's, and its saves may write it again (R-51).
        lock (NotRead)
        {
            NotRead.Remove(Path.GetFullPath(path));
        }

        var text = JsonSerializer.Serialize(settings, JsonOptions);
        if (asRead is not null
            && System.Text.Json.Nodes.JsonNode.Parse(text) is System.Text.Json.Nodes.JsonObject now
            && System.Text.Json.Nodes.JsonNode.Parse(asRead) is System.Text.Json.Nodes.JsonObject read)
        {
            foreach (var (name, value) in read)
            {
                if (!now.ContainsKey(name))
                {
                    now[name] = value?.DeepClone();
                }
            }

            text = now.ToJsonString(JsonOptions);
        }

        View(path, text);
    }

    /// <summary>
    /// The file read, as <see cref="Load{T}"/> reads it, without being taken as what this window holds (R-62): for a
    /// window that only looks at what another window saved (the second look at 07535342, M1: a read with Load made
    /// the next save write this window's old values over another's), or for an app's load that takes the view itself
    /// (<see cref="TakeView{T}"/>). <paramref name="opened"/> is false when the file was there and could not be opened (R-51).
    /// A read neither marks a file as one no save writes nor lifts that mark: only the window's own load does
    /// (<see cref="PassOver"/>, <see cref="TakeView{T}"/>; the second looks at 1efae85d, H1, and at 3f36a19a, H1).
    /// A read after the window's settings object was first made goes through here, never <see cref="Load{T}"/>
    /// (<c>SettingsLoadPlacesTests</c>).
    /// </summary>
    public static T Read<T>(string path, out string? error, out bool opened) where T : class, new()
    {
        error = null;
        opened = true;
        // A file an earlier version left in another case takes the path's spelling (AX-5.1, 5.6.0).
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
            // R-51: the file is there and could not be opened (a sync client, a backup or a virus scanner held it).
            // The defaults serve this run; a load of the window's own has Save pass the path over (PassOver).
            opened = false;
            error = $"{path}: {ex.Message} {NotSaved}";
            Log.Error("Settings not readable, using defaults and saving none: " + error);
            return new T();
        }

        // A read lifts no guard of R-51 by itself: only the window's own load does (TakeView), since a read in the
        // background that lifted it let the next save write the window's defaults over the whole file (the second
        // look at 1efae85d, H1). Nor does a read that fails set one (above).
        try
        {
            return JsonSerializer.Deserialize<T>(text, JsonOptions) ?? new T();
        }
        catch (JsonException ex)
        {
            // R-52: one value that does not read costs that value alone, when the text is an object at all.
            var (settings, dropped) = WithoutWhatDoesNotRead<T>(text);
            error = settings is null
                ? $"{path}: {ex.Message}"
                : $"{path}: {NotUnderstood}: {string.Join(", ", dropped)}.";
            if (KeepBadCopy(path))
            {
                error += $" A copy is kept as {path}.bad.";
                // Logged here once per file, for every app, when the copy is made; the window says it too, as a notice.
                Log.Error("Settings not readable, using defaults: " + error);
            }

            return settings ?? new T();
        }
    }

    /// <summary>What the error text says before the names of the values that did not read (R-52); axHelp's guide quotes it, so that Claude can explain it.</summary>
    public const string NotUnderstood = "these settings were not understood and are at their defaults";

    /// <summary>What a window says before a load's error text when the file could not be read at all: not opened (R-51), or no JSON a setting could be taken from.</summary>
    public const string NotReadHeading = "The settings file could not be read, so the defaults are used.";

    /// <summary>What a window says before the error text of <see cref="NotUnderstood"/> (R-52): the file was read and is in use, so <see cref="NotReadHeading"/> would be untrue of it.</summary>
    public const string PartlyReadHeading = "The settings file was read, except for the settings named here.";

    /// <summary>The sentence a window puts before a load's error text: which of the two cases the text is of.</summary>
    public static string Heading(string error) =>
        error.Contains(NotUnderstood, StringComparison.Ordinal) ? PartlyReadHeading : NotReadHeading;

    /// <summary>What the error text of a file that could not be opened ends with (R-51).</summary>
    public const string NotSaved = "Settings are not saved in this run, so that the file is not replaced. Close the window and start it again.";

    /// <summary>
    /// What a window says when its settings file could not be written (AX-5.9; repairs.md R-63): why, in the system's
    /// words, and what that means for the user.
    /// </summary>
    public static string NotWritten(string reason) =>
        $"Settings could not be saved: {reason.Trim().TrimEnd('.')}. What you change lasts until this window closes.";

    /// <summary><see cref="NotWritten"/> the first time in this process, null after that: it is said once in a run, and the log holds every failure.</summary>
    public static string? NotWrittenOnce(string reason)
    {
        lock (NotRead)
        {
            if (_notWrittenSaid)
            {
                return null;
            }

            _notWrittenSaid = true;
        }

        return NotWritten(reason);
    }

    private static bool _notWrittenSaid;

    /// <summary>What a window says when a save of its settings is passed over because the file could not be read at its load (R-51; the second look at 3f36a19a, H1).</summary>
    public const string PassedOverSaid = "Settings are not saved: the settings file could not be read when this window opened, so it is not replaced. What you change lasts until this window closes. Close the window and start it again.";

    /// <summary>
    /// <see cref="PassedOverSaid"/> the first time a save of the file is passed over in this process (<see cref="PassedOver"/>),
    /// null otherwise: a save that writes nothing says so once, never silence, and the log holds the rest.
    /// </summary>
    public static string? PassedOverOnce(string path)
    {
        lock (NotRead)
        {
            var full = Path.GetFullPath(path);
            if (!NotRead.Contains(full) || !PassedOverSaidFor.Add(full))
            {
                return null;
            }
        }

        return PassedOverSaid;
    }

    /// <summary>The files whose passed-over save was said in this process, by full path.</summary>
    private static readonly HashSet<string> PassedOverSaidFor = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Whether the file was there and could not be opened at this window's load (R-51), so that no save writes it in
    /// this run: only the window's own load marks it (<see cref="PassOver"/>) and lifts it (<see cref="TakeView{T}"/>);
    /// a read that only looks (<see cref="Read{T}"/>) does neither (the second looks at 1efae85d and 3f36a19a, H1).
    /// </summary>
    public static bool PassedOver(string path)
    {
        lock (NotRead)
        {
            return NotRead.Contains(Path.GetFullPath(path));
        }
    }

    /// <summary>The files that were there and could not be opened in this process, by full path: <see cref="Save{T}"/> writes none of them.</summary>
    private static readonly HashSet<string> NotRead = new(StringComparer.OrdinalIgnoreCase);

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
    /// The settings of a text one or more of whose values do not read (R-52): each top-level property is tried by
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
    /// The unreadable file copied next to itself as .bad for mending, since the app saves its settings soon after
    /// loading, which would write the defaults over the one typo. Once: not again while the copy is as new as the
    /// file (the Window menu reads the recently closed list at every opening; until 2026-10-23 it copied and logged
    /// each time). False when the copy is there already or cannot be made.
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

    /// <summary>
    /// What each window of this process holds of a settings file, by full path, as JSON text: the settings as
    /// <see cref="Load{T}"/> gave them, then as each <see cref="Save{T}"/> was given them (R-62). A member that
    /// differs from it at a save is one this window changed.
    /// </summary>
    private static readonly Dictionary<string, string> Views = new(StringComparer.OrdinalIgnoreCase);

    private static void View(string path, string text)
    {
        lock (Views)
        {
            Views[Path.GetFullPath(path)] = text;
        }
    }

    /// <summary>
    /// What a save writes when the file may hold what another window saved meanwhile (AX-5.7; repairs.md R-62), as a
    /// JSON object: for each top-level member the file's value, unless this window changed the member, which is when
    /// <paramref name="mine"/> differs from <paramref name="view"/>, what this window held as loaded or last saved.
    /// A member the file does not have keeps this window's value; a member the file gained that this window never
    /// held is kept, and one this window held and writes no longer is dropped. A list both
    /// windows changed is this window's, whole: lists are not merged. A member named in <paramref name="alwaysMine"/> is
    /// this window's whatever the view says (one the window made over the file's own value inside the save's mutex,
    /// axClaude's trusted folders: the second look at 3f36a19a, H2). Null when the file's text is no JSON object,
    /// or when nothing of it differs from <paramref name="mine"/>.
    /// </summary>
    public static System.Text.Json.Nodes.JsonObject? Merged(string view, string mine, string file, IReadOnlyCollection<string>? alwaysMine = null)
    {
        var options = new System.Text.Json.Nodes.JsonNodeOptions { PropertyNameCaseInsensitive = true };
        var reading = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        System.Text.Json.Nodes.JsonObject? held, own, there;
        try
        {
            held = System.Text.Json.Nodes.JsonNode.Parse(view, options, reading) as System.Text.Json.Nodes.JsonObject;
            own = System.Text.Json.Nodes.JsonNode.Parse(mine, options, reading) as System.Text.Json.Nodes.JsonObject;
            there = System.Text.Json.Nodes.JsonNode.Parse(file, options, reading) as System.Text.Json.Nodes.JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }

        if (held is null || own is null || there is null)
        {
            return null;
        }

        var merged = new System.Text.Json.Nodes.JsonObject();
        var differs = false;
        foreach (var (name, value) in own)
        {
            var changedHere = !held.ContainsKey(name) || !System.Text.Json.Nodes.JsonNode.DeepEquals(value, held[name])
                || (alwaysMine?.Contains(name, StringComparer.OrdinalIgnoreCase) ?? false);
            if (changedHere || !there.ContainsKey(name))
            {
                merged[name] = value?.DeepClone();
            }
            else
            {
                merged[name] = there[name]?.DeepClone();
                differs |= !System.Text.Json.Nodes.JsonNode.DeepEquals(value, there[name]);
            }
        }

        foreach (var (name, value) in there)
        {
            // A member this window does not write: kept when the file gained it since this window loaded it (another
            // window's, a newer version's), dropped when this window held it and writes it no longer (axGIT's old
            // list of trusted paths, read once and then gone).
            if (!own.ContainsKey(name) && !held.ContainsKey(name))
            {
                merged[name] = value?.DeepClone();
                differs = true;
            }
        }

        return differs ? merged : null;
    }

    /// <summary>
    /// The settings a save writes (R-62): <paramref name="settings"/> themselves, or, when this process loaded the
    /// file and the file now holds something else that reads, those with what the file gained (<see cref="Merged"/>).
    /// A file <paramref name="fileChecks"/> refuses (its seal does not check, AX-5.6) gives nothing.
    /// </summary>
    private static T WithWhatTheFileGained<T>(string path, T settings, string mine, Func<T, bool>? fileChecks, IReadOnlyCollection<string>? alwaysMine) where T : class
    {
        string? view;
        lock (Views)
        {
            Views.TryGetValue(Path.GetFullPath(path), out view);
        }

        if (view is null || !File.Exists(path))
        {
            return settings;
        }

        try
        {
            var file = ReadText(path);
            if (file == mine || Merged(view, mine, file, alwaysMine) is not { } merged)
            {
                return settings;
            }

            if (fileChecks is not null && (JsonSerializer.Deserialize<T>(file, JsonOptions) is not { } there || !fileChecks(there)))
            {
                return settings;
            }

            return JsonSerializer.Deserialize<T>(merged.ToJsonString(), JsonOptions) ?? settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            // The file cannot be opened, a value of it does not read, or it names a member twice: this window's settings are written as they are.
            return settings;
        }
    }

    /// <summary>
    /// Writes the file whole or not at all (<see cref="SafeFile"/>): a temporary file of its own name next to it is
    /// put in its place. False when the file was passed over (R-51), so that a sealed file joins the list of sealed
    /// files only once it is written (<see cref="SettingsSeal"/>). What another window of the app saved since this
    /// one loaded the file is kept (R-62, <see cref="Merged"/>). A sealed class gives <paramref name="fileChecks"/>,
    /// whether the file's sealed fields check, so that nothing is taken from a file whose seal does not, and
    /// <paramref name="seal"/>, which writes the seal into the settings: it is called on what is written when that
    /// is not <paramref name="settings"/> themselves.
    /// </summary>
    /// <param name="first">
    /// A step run on <paramref name="settings"/> themselves inside the save's mutex, before they are taken and merged:
    /// for a member the window keeps as the file holds it now with its own change made over it (axClaude's trusted
    /// folders, the second look at 1efae85d, L1), so that no other window's save comes between the read and the write.
    /// What it changes is written and is the window's view after the save.
    /// </param>
    /// <param name="alwaysMine">
    /// The JSON names of the members written as <paramref name="settings"/> hold them, never merged by the view
    /// (<see cref="Merged"/>): the members <paramref name="first"/> makes over the file's own value, so that a change of
    /// this window's that brings the member back to what the window held at its load is not taken for no change (the
    /// second look at 3f36a19a, H2: a folder forgotten after another window trusted it was trusted again).
    /// </param>
    public static bool Save<T>(string path, T settings, Func<T, bool>? fileChecks = null, Action<T>? seal = null, Action<T>? first = null, IReadOnlyCollection<string>? alwaysMine = null) where T : class
    {
        // R-51: a file that was there and could not be opened is not replaced by the defaults that stood in for it.
        lock (NotRead)
        {
            if (NotRead.Contains(Path.GetFullPath(path)))
            {
                Log.Info("A settings file not read at its window's load is not saved: " + Path.GetFileName(path));
                return false;
            }
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string mine;
        // R-62, the second part (2026-11-22): the read of what the file gained, the merge and the write happen
        // under a mutex named after the file. Without it two windows closed in the same instant both read, and the
        // second could find the file being put in place by the first, give up the merge and write its own settings
        // alone (seen twice in a day in the two-windows check). A window that does not get the mutex in time, or
        // cannot make it, saves as before: a save is never lost for the window itself, and it never hangs.
        Mutex? mutex = null;
        var held = false;
        try
        {
            mutex = new Mutex(false, FileMutex.Name("AxKit.Settings.", path));
            held = FileMutex.Held(mutex, MutexWaitMilliseconds);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            Log.Info("A settings file is saved without its mutex: " + ex.Message);
        }

        try
        {
            first?.Invoke(settings);
            mine = JsonSerializer.Serialize(settings, JsonOptions);
            var written = WithWhatTheFileGained(path, settings, mine, fileChecks, alwaysMine);
            if (ReferenceEquals(written, settings))
            {
                SafeFile.WriteAllText(path, mine);
            }
            else
            {
                seal?.Invoke(written);
                SafeFile.WriteAllText(path, JsonSerializer.Serialize(written, JsonOptions));
            }
        }
        finally
        {
            if (held)
            {
                mutex!.ReleaseMutex();
            }

            mutex?.Dispose();
        }

        // This window's own settings, not what was written: a member another window changed stays one this window did not.
        View(path, mine);
        return true;
    }

    /// <summary>How long a save waits for another window's save of the same file to end, before it saves anyway.</summary>
    public const int MutexWaitMilliseconds = 2000;
}
