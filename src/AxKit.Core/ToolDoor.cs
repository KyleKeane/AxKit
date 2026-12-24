using System.ComponentModel;

namespace AxKit.Core;

/// <summary>The kinds of thing a run through axKit Tools the user was not asked about never does (docs/axKit/mcp.md MC-7, <see cref="ToolDoor"/>).</summary>
public enum Door
{
    WriteFile,
    StartProgram,
    Network,
    ReadClipboard,
    WriteClipboard,
    SendToProgram,
}

/// <summary>
/// The doors of a run through axKit Tools (docs/axKit/mcp.md MC-7, its first paragraph): a program that comes
/// through axKit Tools does without a question only what views the window and what Ctrl+Z undoes inside it. Each
/// shared piece that writes a file, starts a program, reaches the network, reads or changes the clipboard, or sends
/// text to a program under an access layer asks its door here first; inside a run the user was not asked about
/// (<see cref="ToolRunState.Unasked"/>) the door refuses with one sentence (<see cref="Refusal"/>), logged and said
/// once in the window (<see cref="ToolRun.Refused"/>). A run the user allowed with Yes and the user's own work pass
/// unchanged. Settings are the user's alone: <see cref="SettingsRefused"/> refuses in every run through the tools,
/// allowed or not. The few writes that pass every door are <see cref="Exceptions"/>, each with its reason.
/// </summary>
public static class ToolDoor
{
    /// <summary>What a door's refusal says: one sentence a door, the same in every window.</summary>
    public static string Refusal(Door door) => $"Not done: a run through axKit Tools that the user was not asked about never {Never(door)}.";

    /// <summary>What a settings door's refusal says, in a run the user allowed as in one he was not asked about.</summary>
    public const string SettingsRefusal = "Not done: settings are changed by the user, never through axKit Tools.";

    /// <summary>
    /// The writes no door holds, each with its reason, and nothing else: the member that writes, and why.
    /// <c>ToolDoorTests</c> holds every write site of the sources to a door or to this list.
    /// </summary>
    public static readonly IReadOnlyList<(string Member, string Why)> Exceptions =
    [
        // Security rule SR-16: No file is written in a run through axKit Tools the user was not asked about.
        ("Changes", "an item's edit in an item window (axTask, axTemplate's browser), which Ctrl+Z undoes; axkit_task_add, which the user turns on with control; never at a place the tools never reach (ItemEdit)"),
        ("Log", "the log, where every refusal and every call of a tool is written"),
        ("EventLogger", "the log of events, times and kinds alone"),
        ("McpAudit", "the log of axKit Tools, a line for every call"),
        ("SettingsFile.Change, the window's place", "where a window was and its size, which the window keeps whoever moved it"),
    ];

    /// <summary>The door's refusal when the flow is a run the user was not asked about, null when it passes. A refusal is logged and said once in the window.</summary>
    public static string? Check(Door door) =>
        ToolScope.State == ToolRunState.Unasked ? Refused(Refusal(door)) : null;

    /// <summary>
    /// Whether the door is closed for a write that only keeps a read going (a list's configuration made or brought up
    /// to date as the list is opened), every path it would write named: such a write is left out quietly where
    /// <see cref="WriteCheck"/> would refuse it (in a run the user was not asked about, or at a place
    /// <see cref="ToolPaths.Judge"/> refuses in any run through the tools), the read goes on, and the write is made the
    /// next time the user opens the list himself. Nothing is said or logged.
    /// </summary>
    public static bool Skips(string path, params IEnumerable<string> more) =>
        ToolScope.State == ToolRunState.Unasked
        || (ToolScope.State != ToolRunState.Outside && more.Prepend(path).Any(each => ToolPaths.Judge(each) is not null));

    /// <summary>
    /// <see cref="Skips"/> for a file axKit writes for itself at a place it chose in its own local folder, with content
    /// of its own (axPreview's reading script, the recordings' folder; <see cref="WriteOwnFile"/>): left out quietly in
    /// a run the user was not asked about, made in one he allowed. A path outside axKit's folders is any write's.
    /// </summary>
    public static bool SkipsOwnFile(string path) =>
        ToolScope.State != ToolRunState.Outside && (IsAxKitPlace(path) ? ToolScope.State == ToolRunState.Unasked : Skips(path));

    /// <summary>Whether the settings door is closed now: in every run through axKit Tools, allowed or not. A change of settings is refused (<see cref="SettingsCheck"/>), and a remembered path (a recent list) is left out without a word.</summary>
    public static bool SettingsClosed => ToolScope.State != ToolRunState.Outside;

    /// <summary>
    /// Whether this process is a window a run through axKit Tools started (<see cref="ToolStartVariable"/>, read by
    /// <see cref="JudgedAgainAtStart"/> as the process starts), kept for the life of the process.
    /// </summary>
    public static bool StartedForTool { get; private set; }

    // Security rule SR-21: No setting is changed through axKit Tools.
    /// <summary>
    /// Whether a remembered path (a recent list, the last folder or file, Recently closed) is written: never in a run through axKit
    /// Tools (<see cref="SettingsClosed"/>), and never for a place the user's own hands did not name
    /// (<paramref name="namedForTool"/>): the place a window a run started was started on (<see cref="StartedForTool"/>),
    /// the place such a start handed over to a window already open (the hand-over's mark, <c>HandOver.ForTool</c>), a
    /// folder set inside a run. What the user opens himself afterwards is remembered as always.
    /// </summary>
    public static bool KeepsRecent(bool namedForTool) => !SettingsClosed && !namedForTool;

    /// <summary>The settings door: its refusal in every run through axKit Tools, allowed or not; null for the user's own change.</summary>
    public static string? SettingsCheck() =>
        // Security rule SR-21: No setting is changed through axKit Tools.
        SettingsClosed ? Refused(SettingsRefusal) : null;

    /// <summary>
    /// The door of a write of files, every path it changes named, sources and destinations alike (a move, a rename, a
    /// delete, a copy): in every run through the tools, allowed or not, each path is judged as a read is
    /// (<see cref="ToolPaths.Judge"/>, all its rules, links and the place Windows names followed), and the first
    /// refused is refused with its words; any other path in a run the user was not asked about by
    /// <see cref="Door.WriteFile"/>. The refusal, or null when the write may go on.
    /// </summary>
    public static string? WriteCheck(string path, params IEnumerable<string> more)
    {
        if (ToolScope.State != ToolRunState.Outside)
        {
            foreach (var each in more.Prepend(path))
            {
                if (ToolPaths.Judge(each) is { } refused)
                {
                    return Refused(refused);
                }
            }
        }

        // Security rule SR-16: No file is written in a run through axKit Tools the user was not asked about.
        return Check(Door.WriteFile);
    }

    /// <summary><see cref="WriteCheck"/>, thrown as <see cref="UnauthorizedAccessException"/> with the refusal, which every file write already expects.</summary>
    public static void WriteFile(string path, params IEnumerable<string> more)
    {
        if (WriteCheck(path, more) is { } refused)
        {
            throw new UnauthorizedAccessException(refused);
        }
    }

    /// <summary>
    /// The door of an item's edit (<see cref="Changes"/>, the first of <see cref="Exceptions"/>): it passes
    /// <see cref="Door.WriteFile"/>, since Ctrl+Z takes it back, but in every run through the tools, allowed or not,
    /// each path it writes, removes or moves is judged as every write's is (<see cref="ToolPaths.Judge"/>), and the
    /// first refused is thrown with its words as <see cref="UnauthorizedAccessException"/>, which every caller of
    /// <see cref="Changes"/> expects. So the exception never reaches axKit's own folders (the saved reports, the
    /// settings) or another place the tools never reach, whatever window serves (MC-7.0a).
    /// </summary>
    public static void ItemEdit(IEnumerable<string> paths)
    {
        if (ToolScope.State == ToolRunState.Outside)
        {
            return;
        }

        foreach (var path in paths)
        {
            if (ToolPaths.Judge(path) is { } refused)
            {
                throw new UnauthorizedAccessException(Refused(refused));
            }
        }
    }

    /// <summary>
    /// The door of a file axKit writes for itself at a place it chose in its own local folder, never one a tool named
    /// (the clipboard's picture of the viewer, which a run the user allowed reads): <see cref="Door.WriteFile"/> alone,
    /// thrown as <see cref="WriteFile"/> throws, so that the user's yes is not refused as a change of settings.
    /// </summary>
    public static void WriteOwnFile(string path)
    {
        if (ToolScope.State == ToolRunState.Outside)
        {
            return;
        }

        if (!IsAxKitPlace(path))
        {
            WriteFile(path);
            return;
        }

        if (Check(Door.WriteFile) is { } refused)
        {
            throw new UnauthorizedAccessException(refused);
        }
    }

    /// <summary>
    /// The door of a path opened, listed or read in a run through axKit Tools: the refusal of
    /// <see cref="ToolPaths.Judge"/> for the path, asked where it opens (an app started on it, a folder shown, a file
    /// read or handed to Windows), said once in the window and logged; null outside a run, and for a path no rule refuses.
    /// </summary>
    public static string? PathCheck(string path) =>
        // Security rule SR-23: A path a program gives is judged where it opens.
        ToolScope.State != ToolRunState.Outside && ToolPaths.Judge(path) is { } refused ? Refused(refused) : null;

    /// <summary>The door of a program's start: <see cref="Door.StartProgram"/>, thrown as the <see cref="Win32Exception"/> of a start Windows refused (access denied), which every start already expects.</summary>
    public static void StartProgram()
    {
        // Security rule SR-17: No program is started in a run through axKit Tools the user was not asked about.
        if (Check(Door.StartProgram) is { } refused)
        {
            throw new Win32Exception(5, refused);
        }
    }

    /// <summary>The door of a request over the network: <see cref="Door.Network"/>, thrown as <see cref="HttpRequestException"/>, which every request already expects.</summary>
    public static void Network()
    {
        // Security rule SR-18: Nothing reaches the network in a run through axKit Tools the user was not asked about.
        if (Check(Door.Network) is { } refused)
        {
            throw new HttpRequestException(refused);
        }
    }

    /// <summary>
    /// The door of an app's start: a new window is a process of its own, past
    /// every door of the run that opened it, so in a run the user was not asked about an app starts only as
    /// <c>axkit_open</c> starts one without a question: an app whose door of axKit Tools is open (never a sensitive
    /// one, <see cref="Mcp.McpRun.Closed"/>), that runs no program and is given no path or other argument
    /// (<see cref="Mcp.McpTools.AsksFirst"/>, which is a <see cref="Door.StartProgram"/> refusal here). The refusal, or
    /// null when the app may start. In every run through the tools, allowed or not, a sensitive app is refused
    /// (only the user opens one), and each path the app is started on is
    /// judged first (<see cref="PathCheck"/>): the arguments before the first option, which
    /// is where every start of the bundle puts its paths (a folder, a file, axMedia's files before <c>--add</c>,
    /// axTerminal's folder before <c>--command</c>).
    /// </summary>
    public static string? AppStart(string verb, IReadOnlyList<string> arguments)
    {
        foreach (var argument in arguments.TakeWhile(argument => !argument.StartsWith('-')))
        {
            if (PathCheck(argument) is { } refused)
            {
                return refused;
            }
        }

        // Security rule SR-5: axkit_open never opens a sensitive app.
        // Nor does any other start in a run through the tools, the user's yes to the command or not: only the user
        // opens a sensitive app.
        if (ToolScope.State != ToolRunState.Outside && Dispatch.OfVerb(verb) is { Sensitive: true })
        {
            return Refused(Mcp.McpRun.Closed(verb));
        }

        if (ToolScope.State != ToolRunState.Unasked)
        {
            return null;
        }

        // Security rule SR-105: axkit_open opens only an app whose door to axKit Tools is open.
        if (Mcp.McpAccess.Of(verb) == Mcp.ToolsAccess.None)
        {
            return Refused(Mcp.McpRun.Closed(verb));
        }

        // Security rule SR-6: A program that comes through axKit Tools opens an app that runs a program.
        return Mcp.McpTools.AsksFirst(verb, arguments.Count > 0 ? string.Join(" ", arguments) : null) ? Refused(Refusal(Door.StartProgram)) : null;
    }

    /// <summary>What <see cref="SensitiveFileCheck"/>'s refusal says, in a run the user allowed as in one he was not asked about.</summary>
    public static string SensitiveFileRefusal(App app) => $"Not done: a file of {app.Name} is opened by the user, never through axKit Tools.";

    /// <summary>
    /// The door of a file handed to the program Windows has for it (axFile's Enter and Open with Windows default,
    /// axPreview's Open with Windows default, a link that is a file): Windows may have axKit for it, and the app
    /// would then start on the file past <see cref="AppStart"/> and the menus. So in every run through axKit Tools,
    /// allowed or not, a file of a type a sensitive app opens (<see cref="App.Types"/>: a .kdbx is axPass's) is
    /// refused, whatever program Windows has for it; the user opens such a file himself. The refusal, logged and said
    /// once in the window, or null: outside a run, and for every other file.
    /// </summary>
    public static string? SensitiveFileCheck(string path)
    {
        if (ToolScope.State == ToolRunState.Outside)
        {
            return null;
        }

        var extension = Path.GetExtension(path);
        // Security rule SR-5: axkit_open never opens a sensitive app.
        return Dispatch.Apps.FirstOrDefault(app => app.Sensitive && app.Types.Contains(extension, StringComparer.OrdinalIgnoreCase)) is { } app
            ? Refused(SensitiveFileRefusal(app))
            : null;
    }

    /// <summary>
    /// The variable a window gives an app it starts in a run through axKit Tools, or for axkit_open's Open: the new
    /// process judges the paths it is started on again (<see cref="JudgedAgainAtStart"/>), so
    /// that a place swapped for a link between the run's judgement and the start is refused where it opens.
    /// </summary>
    public const string ToolStartVariable = "AXKIT_TOOL_START";

    /// <summary>
    /// In a process at its start: when <see cref="ToolStartVariable"/> says a run through axKit Tools started it, the
    /// refusal of the first path of its command line (the arguments before the first option, where
    /// <see cref="AppStart"/> looks) that <see cref="ToolPaths.Judge"/> refuses now, logged; null otherwise. The
    /// variable is taken out of the environment first, so that nothing this process starts later inherits it, and the
    /// process keeps the mark as <see cref="StartedForTool"/>.
    /// </summary>
    public static string? JudgedAgainAtStart(IReadOnlyList<string> arguments)
    {
        var fromTool = Environment.GetEnvironmentVariable(ToolStartVariable) == "1";
        Environment.SetEnvironmentVariable(ToolStartVariable, null);
        StartedForTool = fromTool;
        if (!fromTool)
        {
            return null;
        }

        foreach (var argument in arguments.TakeWhile(argument => !argument.StartsWith('-')))
        {
            // Security rule SR-29: A window started by a run through axKit Tools judges the paths it was started on again before it opens anything.
            if (ToolPaths.Judge(argument) is { } refused)
            {
                Log.Info("axKit Tools: at the start of a window a run through them opened: " + refused);
                return refused;
            }
        }

        return null;
    }

    /// <summary>What the door of a program's question says: a question a program under an access layer asks the user (a permission, a plan) is his alone.</summary>
    public const string QuestionRefusal = "Not done: what a program asks the user is answered by the user, never through axKit Tools.";

    /// <summary>
    /// The door of an answer to a program's question (Claude Code's permission request, a plan, a question of
    /// Claude's): refused in every run through axKit Tools, allowed or not, as settings are,
    /// since a yes there is the user's consent; a door of <see cref="Door.SendToProgram"/> that a Yes does not open.
    /// The refusal, said once in the window and logged, or null for the user's own answer.
    /// </summary>
    public static string? QuestionCheck() =>
        // Security rule SR-22: What Claude Code asks the user in axChatCloud (a permission request, a plan, a question) is never answered through axKit Tools.
        ToolScope.State != ToolRunState.Outside ? Refused(QuestionRefusal) : null;

    /// <summary>The settings door, thrown as <see cref="UnauthorizedAccessException"/> for a writer whose callers expect a failed write.</summary>
    public static void SettingsRefused()
    {
        if (SettingsCheck() is { } refused)
        {
            throw new UnauthorizedAccessException(refused);
        }
    }

    /// <summary>
    /// Whether the judgement of the path (<see cref="ToolPaths.Judgement"/>) finds it in axKit's settings folder or its
    /// local folder, at any depth, however it is spelt or linked: the one place <see cref="WriteOwnFile"/> lets an
    /// allowed run write.
    /// </summary>
    public static bool IsAxKitPlace(string path) => ToolPaths.Judgement(path) is { Rule: 0 };

    /// <summary>
    /// Whether the path as written is in axKit's own folders (<see cref="ToolPaths.RuleIn"/>'s rule 0): nothing on the
    /// disk is asked, so a window's thread may ask it (bundle rule 3). A link or a second name that leads there is not
    /// seen; the full judgement (<see cref="IsAxKitPlace"/>) is made where the disk may be asked (MC-7.0a).
    /// </summary>
    public static bool IsAxKitPlaceAsWritten(string path) => ToolPaths.RuleIn(path, ToolPaths.AxKitFolders) == 0;

    private static string Never(Door door) => door switch
    {
        Door.WriteFile => "writes a file",
        Door.StartProgram => "starts a program",
        Door.Network => "reaches the network",
        Door.ReadClipboard => "reads the clipboard",
        Door.WriteClipboard => "changes the clipboard",
        _ => "sends text to a program",
    };

    private static string Refused(string words)
    {
        Log.Info("axKit Tools: " + words);
        ToolScope.Current?.Refused(words);
        return words;
    }
}
