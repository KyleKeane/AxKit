namespace AxKit.Core.Mcp;

/// <summary>
/// One app's door of axKit Tools as a word: closed, open to reading, or open to reading and control (docs/axKit/mcp.md
/// MC-6.4). Control implies read, so there is no fourth state.
/// </summary>
public enum ToolsAccess
{
    /// <summary>Closed: no program reads or does anything in the app's windows through axKit.</summary>
    None,

    /// <summary>Programs may read what the app's windows show, and open the app.</summary>
    Read,

    /// <summary>Programs may read, and also run the windows' commands, put the focus on a form's field, and add to axTask's lists.</summary>
    ReadAndControl,
}

/// <summary>One standard app's two switches in <see cref="AppPaths.McpFile"/>: <c>{"read": true, "control": false}</c>.</summary>
public sealed class McpAppSwitches
{
    public bool Read { get; set; }

    public bool Control { get; set; }
}

/// <summary>
/// The shape of <see cref="AppPaths.McpFile"/>: each standard app's two switches by its verb, every door closed until
/// the user opens it (<c>{"apps": {"calc": {"read": true, "control": false}}}</c>). A file of before the doors per app
/// holds the bundle's two switches, <c>enabled</c> and <c>runCommands</c>, and an earlier file a <c>clients</c> list:
/// all are passed over on read and never written again, so with such a file every door is closed. An entry for a
/// sensitive app is passed over too and never written: no file opens a sensitive app's door.
/// </summary>
public sealed class McpSettings
{
    /// <summary>Each entry read alone (<see cref="EachDoorAlone"/>): one that does not read is null and closed, and the others stand.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(EachDoorAlone))]
    public Dictionary<string, McpAppSwitches?> Apps { get; set; } = [];
}

/// <summary>
/// The doors read one app at a time, with the file's own reading options (as <c>Consent</c>'s agreements): an entry
/// that does not read (<c>"calc": true</c>, a switch that is a word) is null in its place, so it is closed and costs
/// itself alone, and the next change keeps every other app's entry. Otherwise one such entry would drop the whole
/// member, every door would read closed, and the next change would write the file with one app. Written as a plain
/// object, the nulls left out. A value that is no object does not read.
/// </summary>
internal sealed class EachDoorAlone : System.Text.Json.Serialization.JsonConverter<Dictionary<string, McpAppSwitches?>>
{
    public override Dictionary<string, McpAppSwitches?> Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
    {
        using var apps = System.Text.Json.JsonDocument.ParseValue(ref reader);
        if (apps.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
        {
            throw new System.Text.Json.JsonException("The apps are not an object.");
        }

        var doors = new Dictionary<string, McpAppSwitches?>();
        foreach (var entry in apps.RootElement.EnumerateObject())
        {
            try
            {
                doors[entry.Name] = System.Text.Json.JsonSerializer.Deserialize<McpAppSwitches>(entry.Value.GetRawText(), options);
            }
            catch (System.Text.Json.JsonException)
            {
                doors[entry.Name] = null;
            }
        }

        return doors;
    }

    public override void Write(System.Text.Json.Utf8JsonWriter writer, Dictionary<string, McpAppSwitches?> value, System.Text.Json.JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        foreach (var (verb, switches) in value)
        {
            if (switches is not null)
            {
                writer.WritePropertyName(verb);
                System.Text.Json.JsonSerializer.Serialize(writer, switches, options);
            }
        }

        writer.WriteEndObject();
    }
}

/// <summary>
/// Which programs may use axKit's windows through axKit Tools (docs/axKit/mcp.md MC-6.1, MC-6.4; the maintainer's
/// decision of 2026-12-02, docs/axKit/road-to-6.md decision 8 as revised): a door per app with two switches, read and
/// control, control implying read. A standard app's switches are in the one file, read again at every call so that
/// turning a door off in one window ends every program's access there at its next call; a sensitive app's door is in
/// its window's memory alone (<c>AxKitForm</c>), and nothing here ever opens one. The switches are the permission:
/// while an app's read is on, any program of this Windows account can read its windows, and with control run their
/// commands; no program is allowed one by one, and none is remembered. The file is changed through
/// <see cref="SettingsFile.Change{T}"/> and is plain data (bundle AX-5.6): what it says is used, whoever wrote it. The
/// pure parts are tested in <c>tests/AxKit.Tests</c>.
/// </summary>
public static class McpAccess
{
    /// <summary>When the file last changed (a switch turned on or off): what a standard app's window heard before it is never handed to a program (security rule SR-34).</summary>
    public static DateTime ChangedAtUtc => File.Exists(AppPaths.McpFile) ? File.GetLastWriteTimeUtc(AppPaths.McpFile) : DateTime.MaxValue;

    /// <summary>The switches as the file holds them; every door closed when there is no file.</summary>
    public static McpSettings Load() => Load(AppPaths.McpFile);

    /// <summary>The switches in <paramref name="file"/>; every door closed when there is none.</summary>
    public static McpSettings Load(string file) => SettingsFile.Load<McpSettings>(file, out _);

    /// <summary>The apps whose doors the file holds and "for all" changes: every app that is not sensitive, in the list's order.</summary>
    public static IEnumerable<App> StandardApps => Dispatch.Apps.Where(app => !app.Sensitive);

    /// <summary>
    /// A standard app's door as <paramref name="settings"/> hold it, by its verb in any case. Closed for a sensitive app
    /// whatever the file says, for a word no app has, for an app with no entry, and for an entry whose read is off
    /// (control without read counts for nothing). The entry is the one under the app's present verb, whatever word
    /// <paramref name="appVerb"/> is: an entry under a former verb
    /// (<c>claude</c>, AX-1.1a) is never read, so a door opened before a rename reads closed after it.
    /// </summary>
    public static ToolsAccess AccessIn(McpSettings settings, string appVerb)
    {
        // Security rule SR-3: A sensitive app (axPass, axClip, axChatLocal) is opened to axKit Tools only by the user's answer in its own window.
        if (Dispatch.OfVerb(appVerb) is not { Sensitive: false } app)
        {
            return ToolsAccess.None;
        }

        var entry = KeyOf(settings, app) is { } key ? settings.Apps[key] : null;
        // Security rule SR-1: Every app's door to axKit Tools is closed until the user opens it.
        return entry is not { Read: true } ? ToolsAccess.None : entry.Control ? ToolsAccess.ReadAndControl : ToolsAccess.Read;
    }

    /// <summary>
    /// The name of the one entry an app's door is read from: the first under its present verb, in any case, whether
    /// it reads or not; null without one. No file brings an app in two spellings this far: a file that names an app
    /// twice, the case of the names aside, reads as a file that cannot be read (<see cref="SettingsFile"/>, bundle
    /// AX-5.3), so every door is closed and nothing is written. A table built in memory can still hold two spellings
    /// (<see cref="McpSettings.Apps"/> is public and tells its keys apart by case), and for it this is the second
    /// holder: <see cref="AccessIn"/> reads this entry and <see cref="OnlyStandard"/> keeps it alone, so that the one
    /// read and the one written are never two.
    /// </summary>
    private static string? KeyOf(McpSettings settings, App app) =>
        (settings.Apps ?? []).Keys.FirstOrDefault(key => string.Equals(key, app.Verb, StringComparison.OrdinalIgnoreCase));

    /// <summary>A standard app's door, read from the file now; closed for a sensitive app (its window keeps its own).</summary>
    public static ToolsAccess Of(string appVerb) => AccessIn(Load(), appVerb);

    /// <summary>Whether any standard app's read is on in the file: axChatCloud then gives Claude Code the tools (MC-6.9).</summary>
    public static bool AnyReadIn(McpSettings settings) => StandardApps.Any(app => AccessIn(settings, app.Verb) != ToolsAccess.None);

    /// <summary>Whether any standard app's read is on, read from the file now.</summary>
    public static bool AnyRead => AnyReadIn(Load());

    /// <summary>Whether every standard app's door is at least <paramref name="access"/>.</summary>
    public static bool AllAtLeast(McpSettings settings, ToolsAccess access) => StandardApps.All(app => AccessIn(settings, app.Verb) >= access);

    /// <summary>The door after its read switch is turned: off from any open state (control goes with it), else on to read.</summary>
    public static ToolsAccess ReadTurned(ToolsAccess access) => access == ToolsAccess.None ? ToolsAccess.Read : ToolsAccess.None;

    /// <summary>The door after its control switch is turned: off to read alone, else on to read and control (read comes with it).</summary>
    public static ToolsAccess ControlTurned(ToolsAccess access) => access == ToolsAccess.ReadAndControl ? ToolsAccess.Read : ToolsAccess.ReadAndControl;

    /// <summary>
    /// The settings with one standard app's door set to <paramref name="access"/>, and every entry that is not a
    /// standard app's taken out (<see cref="OnlyStandard"/>), so that a change never writes one back. Refuses a
    /// sensitive app's door: no file holds it.
    /// </summary>
    public static McpSettings With(McpSettings settings, string appVerb, ToolsAccess access)
    {
        var app = Dispatch.OfVerb(appVerb) ?? throw new ArgumentException($"No app has the verb {appVerb}.", nameof(appVerb));
        // Security rule SR-3: A sensitive app (axPass, axClip, axChatLocal) is opened to axKit Tools only by the user's answer in its own window.
        if (app.Sensitive)
        {
            throw new ArgumentException($"{app.Name} is a sensitive app: its door is opened in its window alone, never in a file.", nameof(appVerb));
        }

        OnlyStandard(settings);
        foreach (var key in settings.Apps.Keys.Where(key => string.Equals(key, app.Verb, StringComparison.OrdinalIgnoreCase)).ToList())
        {
            settings.Apps.Remove(key);
        }

        settings.Apps[app.Verb] = new McpAppSwitches { Read = access != ToolsAccess.None, Control = access == ToolsAccess.ReadAndControl };
        return settings;
    }

    /// <summary>The settings with every standard app's door set to <paramref name="access"/> (the axKit menu's actions for all apps); a sensitive app's never.</summary>
    public static McpSettings WithAll(McpSettings settings, ToolsAccess access)
    {
        foreach (var app in StandardApps)
        {
            With(settings, app.Verb, access);
        }

        return OnlyStandard(settings);
    }

    /// <summary>
    /// The settings with every entry taken out that is not a standard app's of <see cref="Dispatch.Apps"/>: a sensitive
    /// app's, which no file opens, and one of a verb no app has. Such an entry is dropped at every write, and by the
    /// first start that meets one (<see cref="OnlyStandardAtStart(string)"/>), so that none waits in the file for an
    /// app added later with that verb.
    /// An entry under a verb an app had before (<see cref="Dispatch.Former"/>, AX-1.1a: <c>claude</c>) is no standard
    /// app's either: a door is kept under the app's present verb alone, so such an entry is never read
    /// (<see cref="AccessIn"/> reads <see cref="App.Verb"/>) and goes at the next write or start as any other (the
    /// door of a renamed app reads closed until the user opens it again).
    /// Of a standard app named twice in two spellings (<c>CALC</c> and <c>calc</c>), which only a table built in memory
    /// can hold (a file that does is not read, bundle AX-5.3), the one entry its door is read from stays
    /// (<see cref="KeyOf"/>) and every other goes, also when that one does not read and so is left out of what is
    /// written: the app then has no entry and its door is closed, as it was read. So no write of this file opens a
    /// door: what is written reads as what was read, or more closed.
    /// </summary>
    private static McpSettings OnlyStandard(McpSettings settings)
    {
        // "apps": null in a hand-written file is an empty list.
        settings.Apps ??= [];
        var read = StandardApps.Select(app => KeyOf(settings, app)).OfType<string>().ToHashSet(StringComparer.Ordinal);
        // Security rule SR-3: A sensitive app (axPass, axClip, axChatLocal) is opened to axKit Tools only by the user's answer in its own window.
        foreach (var key in settings.Apps.Keys.Where(key => !read.Contains(key)).ToList())
        {
            settings.Apps.Remove(key);
        }

        return settings;
    }

    /// <summary>One standard app's door set and written.</summary>
    public static void Set(string appVerb, ToolsAccess access) => Change(AppPaths.McpFile, settings => With(settings, appVerb, access));

    /// <summary>Every standard app's door set and written in one write.</summary>
    public static void SetAll(ToolsAccess access) => Change(AppPaths.McpFile, settings => WithAll(settings, access));

    /// <summary><see cref="OnlyStandardAtStart(string)"/> for the user's file: called once as a process starts (<c>Program.Start</c>), before anything reads a door.</summary>
    public static bool OnlyStandardAtStart() => OnlyStandardAtStart(AppPaths.McpFile);

    /// <summary>
    /// The entries of <paramref name="file"/> that no door is read from taken out when a start first meets one
    /// (<see cref="OnlyStandard"/>: a verb no app has, a verb an app had before, a sensitive app's), so that none
    /// waits in the file for an app that gets the verb later. One write under the file's own lock
    /// (<see cref="Change"/>) that turns no switch: none of these entries was ever read, so every door is after it what
    /// it was before. A file with no such entry is not written at all, nor one that is missing or does not read; a
    /// file that names a member twice (an app in two spellings among them) is one that does not read
    /// (<see cref="SettingsFile"/>, bundle AX-5.3): every door closed, nothing taken out of it and nothing written,
    /// the reading's own line of the log, written once as its <c>.bad</c> copy is kept, saying which name is there
    /// twice. True when the file was written. Nothing is thrown, since this runs before any app's own
    /// handling of a failure: a write that fails is a line of the log (the reason is in the line
    /// <see cref="SettingsFile.Change{T}"/> wrote before it) and leaves the file and every door as they were, and the
    /// next start tries again; a file whose content the reader cannot take is a line with the failure's type, and
    /// the start goes on. No line of its own names an entry, which is a word of the file, or counts them, since the
    /// file is read here before the lock is had.
    /// </summary>
    public static bool OnlyStandardAtStart(string file)
    {
        try
        {
            var read = Load(file);
            var entries = read.Apps?.Count ?? 0;
            if (OnlyStandard(read).Apps.Count == entries)
            {
                return false;
            }

            // Read again under the lock and written with nothing but OnlyStandard's taking out, which every change runs.
            Change(file, _ => { });
            Log.Info(TakenOutAtStart);
            return true;
        }
        catch (IOException)
        {
            // Change's own: nothing was written. The line of SettingsFile.Change before this one says why.
            Log.Error(NotTakenOutAtStart);
            return false;
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or ArgumentException or InvalidOperationException or NotSupportedException or UnauthorizedAccessException)
        {
            // What a file's content could still raise in the reader; a file that names a member twice reads as one that
            // cannot be read (SettingsFile.FromText), so nothing is taken from it and nothing written.
            Log.Error($"axKit Tools: mcp.json could not be read at this start ({ex.GetType().Name}), so nothing was taken out of it or written; the start goes on.");
            return false;
        }
    }

    /// <summary>The log's line of a start that wrote the file without the entries no door is read from.</summary>
    public const string TakenOutAtStart = "axKit Tools: mcp.json held one entry or more that no door is read from; this start wrote the file without them, and no door changed.";

    /// <summary>The log's line of a start that met such entries and could not write the file.</summary>
    public const string NotTakenOutAtStart = "axKit Tools: mcp.json holds one entry or more that no door is read from, and this start could not write the file without them (the line on mcp.json before this one says why); the file and every door are as they were, and the next start tries again.";

    /// <summary>A door's state in the three words the window's title uses: "none", "read", "read and control".</summary>
    public static string Words(ToolsAccess access) => access switch
    {
        ToolsAccess.Read => "read",
        ToolsAccess.ReadAndControl => "read and control",
        _ => "none",
    };

    /// <summary>The end of every window's title, one space and the door's state: " (axKit Tools: read)".</summary>
    private static string DoorSuffix(ToolsAccess access) => $" (axKit Tools: {Words(access)})";

    /// <summary>
    /// A window's title as Windows shows it (docs/axKit/SPEC.md AX-9.6; the maintainer's decision, 2026-12-02: "the
    /// title always says its state"): the title, then one space and the door's state, "axCalc (axKit Tools: none)",
    /// "notes.md, axDown, C:\work\notes.md (axKit Tools: read and control)". The words are added and nothing is taken
    /// off: the title given is the app's own (<c>AxKitForm.Title</c>), so a name that itself ends in such words keeps
    /// them, and <see cref="TitleWithoutDoor"/> gives it back whole. The one place that writes these words.
    /// </summary>
    public static string TitleWithDoor(string title, ToolsAccess access) => title + DoorSuffix(access);

    /// <summary>
    /// A title with the door's words taken off its end, once (<see cref="TitleWithDoor"/>): what every reader of a
    /// window's title outside its process compares and lists. Any other ending stays, a path that ends in parentheses
    /// of its own ("C:\work\draft (old)") included; a title without the words is given back as it is (another
    /// program's title that happens to end in them loses them).
    /// </summary>
    public static string TitleWithoutDoor(string title)
    {
        foreach (var access in Enum.GetValues<ToolsAccess>())
        {
            var suffix = DoorSuffix(access);
            if (title.EndsWith(suffix, StringComparison.Ordinal))
            {
                return title[..^suffix.Length];
            }
        }

        return title;
    }

    /// <summary>The more open of two doors: read and control over read, read over none.</summary>
    public static ToolsAccess Higher(ToolsAccess first, ToolsAccess second) => first >= second ? first : second;

    /// <summary>What a window says after one app's door changed: "axCalc, axKit Tools: read".</summary>
    public static string Said(string appName, ToolsAccess access) => $"{appName}, axKit Tools: {Words(access)}";

    /// <summary>What a window says after every standard app's door changed: "Every app but axClip, axPass and axChatLocal, axKit Tools: read".</summary>
    public static string SaidForAll(ToolsAccess access) => $"Every app but {Dispatch.SensitiveNames("and")}, axKit Tools: {Words(access)}";

    /// <summary>
    /// The explanation, said wherever a switch is turned on (the maintainer's words of 2026-12-02): what axKit Tools
    /// are, and what axKit cannot speak for.
    /// </summary>
    public const string Explanation = "axKit Tools let programs running as you read or control this window through axKit; axKit cannot speak for other ways a program might watch your screen.";

    /// <summary>
    /// What a sensitive window's door notice says of what the window holds that a program could read (the maintainer,
    /// 2026-12-03, for axClip's history): "The history holds 14 items; a program can read every one."; null when it
    /// holds none, and the notice is the other sensitive apps'.
    /// </summary>
    public static string? HeldAtDoor(string noun, int count) => count switch
    {
        <= 0 => null,
        1 => $"The {noun} holds 1 item; a program can read it.",
        _ => $"The {noun} holds {count} items; a program can read every one.",
    };

    /// <summary>
    /// The door question's answers while the window holds <paramref name="count"/> items, one list that starts on the
    /// first, the clearing first (the maintainer's words, 2026-12-03): clear then open for Read, keep and open for Read,
    /// clear then open for Read and control, keep and open for Read and control. With none, the two plain answers of
    /// every sensitive app, Read and Read and control. The rows of a list, without letters, since a question is a list
    /// (the maintainer's rule), answered with the arrows and Enter; after them come
    /// <see cref="DoorDetails"/> and <see cref="DoorCancel"/>, which Escape takes too: nothing opened, nothing cleared.
    /// </summary>
    public static IReadOnlyList<string> DoorAnswers(string noun, int count)
    {
        if (count <= 0)
        {
            return ["Read", "Read and control"];
        }

        var kept = count == 1 ? "Keep the 1 item" : $"Keep the {count} items";
        return
        [
            $"Clear the {noun}, then open for Read",
            $"{kept} and open for Read",
            $"Clear the {noun}, then open for Read and control",
            $"{kept} and open for Read and control",
        ];
    }

    /// <summary>The door question's title, the first words of its list's name and of its details.</summary>
    public const string DoorTitle = "Open this window to axKit Tools?";

    /// <summary>The door question's row that shows its whole text, before the cancel row.</summary>
    public const string DoorDetails = "Read the details";

    /// <summary>The door question's last row, which Escape takes too: nothing opened, nothing cleared.</summary>
    public const string DoorCancel = "Cancel (Escape)";

    /// <summary>
    /// The door question's list name, what must be heard to answer: the title, why it asks again when it does
    /// (<paramref name="changed"/>), and what the window holds: the count (<see cref="HeldAtDoor"/>) or the app's own
    /// sentence. The rest of the text is behind <see cref="DoorDetails"/>.
    /// </summary>
    public static string DoorName(string? changed, string? held, string holds) =>
        $"{DoorTitle} {(changed is null ? string.Empty : changed + " ")}{held ?? holds}";

    /// <summary>
    /// What the door question says when what the window holds changed between its opening and the answer (a copy at
    /// the history's cap leaves the count as it was): nothing was opened or cleared, and it asks again with the count
    /// as it is now.
    /// </summary>
    public static string HeldChanged(string noun, int before, int now) => before == now
        ? $"The {noun} changed while you were asked: it still holds {now} {(now == 1 ? "item" : "items")}, not the same. Nothing was opened or cleared; you are asked again."
        : $"The {noun} changed while you were asked: it held {before} {(before == 1 ? "item" : "items")} and holds {now} now. Nothing was opened or cleared; you are asked again.";

    /// <summary>What <see cref="Change"/> throws with when nothing was written: the callers put "was not changed" before it.</summary>
    public const string NotWritten = "the setting's file could not be opened a moment ago, so it is left as it was. Try again.";

    /// <summary>
    /// What <see cref="Change"/> throws with when the file was read and is empty, holds no JSON object or names a setting twice: trying again
    /// changes nothing, so the words say what to do, and that every standard app's door is closed meanwhile, which is
    /// how such a file is read (a sensitive window's door is in its window, not the file).
    /// </summary>
    public const string NoObject = "its file, mcp.json in axKit's settings folder, is empty, holds no JSON object or names a setting twice, so it is left as it was and every standard app's door is closed. Delete the file, or put it right in axJSON, and turn the switch again.";

    /// <summary>
    /// One change of the file (<see cref="SettingsFile.Change{T}"/>). Throws <see cref="IOException"/> when nothing was
    /// written (the file held, unreadable or read-only; or empty, no JSON object, or one that names a setting twice): a door is never
    /// said closed or open while the file still says otherwise.
    /// </summary>
    public static void Change(string file, Action<McpSettings> change)
    {
        if (!SettingsFile.Change<McpSettings>(file, settings => change(OnlyStandard(settings)))) // Data written, tools-settings: axKit Tools' switches.
        {
            // Held, not readable or its mutex not had: the plain words, which say to try again.
            throw new IOException(SettingsFile.HoldsNoObject<McpSettings>(file) ? NoObject : NotWritten);
        }
    }
}
