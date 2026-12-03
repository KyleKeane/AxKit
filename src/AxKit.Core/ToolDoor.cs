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
/// The doors of the lock-down of 2026-12-03 (docs/axKit/mcp.md MC-7, its first paragraph): a program that comes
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
    /// The writes no door holds, each with its reason, and nothing else (the lock-down of 2026-12-03, point 3):
    /// the member that writes, and why. <c>ToolDoorTests</c> holds every write site of the sources to a door or to
    /// this list.
    /// </summary>
    public static readonly IReadOnlyList<(string Member, string Why)> Exceptions =
    [
        ("Changes", "an item's edit in an item window (axTask, axTemplate's browser), which Ctrl+Z undoes; axkit_task_add, which the user turns on with control"),
        ("Log", "the log, where every refusal and every call of a tool is written"),
        ("EventLogger", "the log of events, times and kinds alone"),
        ("McpAudit", "the AI tools' own log of every call"),
        ("SettingsFile.Change, the window's place", "where a window was and its size, which the window keeps whoever moved it"),
    ];

    /// <summary>The door's refusal when the flow is a run the user was not asked about, null when it passes. A refusal is logged and said once in the window.</summary>
    public static string? Check(Door door) =>
        ToolScope.State == ToolRunState.Unasked ? Refused(Refusal(door)) : null;

    /// <summary>
    /// Whether the door is closed for a write that only keeps a read going (a list's configuration made or brought up
    /// to date as the list is opened): such a write is left out quietly in a run the user was not asked about, the read
    /// goes on, and the write is made the next time the user opens the list himself. Nothing is said or logged.
    /// </summary>
    public static bool Skips(Door door) => ToolScope.State == ToolRunState.Unasked;

    /// <summary>The settings door: its refusal in every run through axKit Tools, allowed or not; null for the user's own change.</summary>
    public static string? SettingsCheck() =>
        ToolScope.State == ToolRunState.Outside ? null : Refused(SettingsRefusal);

    /// <summary>
    /// The door of a file write: in a run through the tools a file of the settings folder itself (a settings file,
    /// mcp.json, consent.json, the app keys, the theme) is refused as settings are, allowed or not; any other file in
    /// a run the user was not asked about by <see cref="Door.WriteFile"/>. Throws
    /// <see cref="UnauthorizedAccessException"/> with the refusal, which every file write already expects.
    /// </summary>
    public static void WriteFile(string path)
    {
        if (IsSettingsFile(path) && SettingsCheck() is { } settings)
        {
            throw new UnauthorizedAccessException(settings);
        }

        if (Check(Door.WriteFile) is { } refused)
        {
            throw new UnauthorizedAccessException(refused);
        }
    }

    /// <summary>The door of a file write where the path is not at hand (a folder made, a file moved or deleted by the shell): <see cref="Door.WriteFile"/>, thrown as <see cref="UnauthorizedAccessException"/>.</summary>
    public static void WriteFile()
    {
        if (Check(Door.WriteFile) is { } refused)
        {
            throw new UnauthorizedAccessException(refused);
        }
    }

    /// <summary>The door of a program's start: <see cref="Door.StartProgram"/>, thrown as the <see cref="Win32Exception"/> of a start Windows refused (access denied), which every start already expects.</summary>
    public static void StartProgram()
    {
        if (Check(Door.StartProgram) is { } refused)
        {
            throw new Win32Exception(5, refused);
        }
    }

    /// <summary>The door of a request over the network: <see cref="Door.Network"/>, thrown as <see cref="HttpRequestException"/>, which every request already expects.</summary>
    public static void Network()
    {
        if (Check(Door.Network) is { } refused)
        {
            throw new HttpRequestException(refused);
        }
    }

    /// <summary>
    /// The door of an app's start (the lock-down of 2026-12-03, point 7): a new window is a process of its own, past
    /// every door of the run that opened it, so in a run the user was not asked about an app starts only as
    /// <c>axkit_open</c> starts one without a question: an app whose door of axKit Tools is open (never a sensitive
    /// one, <see cref="Mcp.McpRun.Closed"/>), that runs no program and is given no path or other argument
    /// (<see cref="Mcp.McpTools.AsksFirst"/>, which is a <see cref="Door.StartProgram"/> refusal here). The refusal, or
    /// null when the app may start.
    /// </summary>
    public static string? AppStart(string verb, IReadOnlyList<string> arguments)
    {
        if (ToolScope.State != ToolRunState.Unasked)
        {
            return null;
        }

        if (Mcp.McpAccess.Of(verb) == Mcp.ToolsAccess.None)
        {
            return Refused(Mcp.McpRun.Closed(verb));
        }

        return Mcp.McpTools.AsksFirst(verb, arguments.Count > 0 ? string.Join(" ", arguments) : null) ? Refused(Refusal(Door.StartProgram)) : null;
    }

    /// <summary>The settings door, thrown as <see cref="UnauthorizedAccessException"/> for a writer whose callers expect a failed write.</summary>
    public static void SettingsRefused()
    {
        if (SettingsCheck() is { } refused)
        {
            throw new UnauthorizedAccessException(refused);
        }
    }

    /// <summary>Whether the path is a file of the settings folder itself (not of a folder in it, as the reports' list or the sounds).</summary>
    public static bool IsSettingsFile(string path)
    {
        try
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(path));
            return folder is not null && string.Equals(Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(AppPaths.SettingsFolder), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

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
