namespace AxKit.Core.Contracts;

/// <summary>How far a command reaches, its mark, as a program reads it in the list of a window's commands.</summary>
public enum Reach
{
    /// <summary>Says something, or moves where the user is.</summary>
    Read,

    /// <summary>Opens a part of the window, or a dialog in it, and has changed nothing yet.</summary>
    Open,

    /// <summary>Changes what the window holds or how it shows it, and nothing outside it.</summary>
    Change,

    /// <summary>Acts outside the window, takes away what no Undo brings back, or opens a question whose answers do.</summary>
    Act,
}

/// <summary>Why a program may run a command with no question for the command itself, once the row is confirmed.</summary>
public enum Unasked
{
    /// <summary>It may not: the command asks.</summary>
    Asks,

    /// <summary>It moves through the window or reads out of it, and changes nothing.</summary>
    View,

    /// <summary>It changes what the window holds, as one step that Undo takes back.</summary>
    Undo,

    /// <summary>It hides or locks, and takes nothing away.</summary>
    Harmless,

    /// <summary>It stops or leaves something in the window's own program: let through by name, whatever its reach (the maintainer, 2026-12-25).</summary>
    OwnProgram,
}

/// <summary>The kind of text a command takes with it: a path is judged, and a free text is shown whole.</summary>
public enum TextKind
{
    Nothing,

    /// <summary>The name of something: a folder, a list, an item, an entry.</summary>
    Name,
    Path,
    Free,
}

/// <summary>How far back Undo takes what a command did.</summary>
public enum TakenBack
{
    /// <summary>Not by Undo: the command changes nothing, or what it did stays.</summary>
    Never,

    /// <summary>As a step of a text, as many as <see cref="NumberId.UndoCharacters"/> holds.</summary>
    InTheText,

    /// <summary>Every step since the window opened (the maintainer, 2027-01-01).</summary>
    UntilTheWindowCloses,

    /// <summary>Every step until the window hides: axClipboard's alone.</summary>
    UntilTheWindowHides,
}

/// <summary>Why no program runs a command, even after a question, where its act alone does not say so.</summary>
public enum HandsAlone
{
    /// <summary>A key of any program runs it, and no window has it; a program opens an app by its own tool.</summary>
    OfNoWindow,

    /// <summary>The list runs anything as the user's own, so no one permission covers it.</summary>
    ListOfCommands,

    /// <summary>A report leaves the computer at the user's own word alone.</summary>
    SendsAReport,

    /// <summary>It gives or ends what programs may do.</summary>
    Permission,
    AxKitMenu,

    /// <summary>Exit and Quit.</summary>
    ClosesWindows,

    /// <summary>No door opens a menu, types into the list of commands or sends a key.</summary>
    OpensAMenu,

    /// <summary>No permission describes an administrator's rights.</summary>
    Administrator,

    /// <summary>It goes to another window, or acts on all of them.</summary>
    AcrossWindows,
    Licence,

    /// <summary>The Options menu and what it sets, by whatever key too, until what views is told from what sets (the maintainer, 2026-12-25).</summary>
    OptionsMenu,
}

/// <summary>The windows in which a command reaches further than elsewhere. Its mark is <see cref="Reach.Act"/> there, and it asks.</summary>
public sealed record FurtherIn(IReadOnlyList<WindowId> Windows, Act Reaches);

/// <summary>
/// One command. <paramref name="Name"/> is the name <see cref="KeyRow.Command"/> gives it; <paramref name="Windows"/> are
/// the windows that have it, and for a key of any program the one it opens; <paramref name="Mark"/> and
/// <paramref name="Reaches"/> say how far it goes, and the permission of that act is judged besides.
/// <paramref name="Unasked"/> counts only once <paramref name="Confirmed"/> is true, which is the maintainer's word at the
/// command's step; <paramref name="Why"/> is its reason, or what there is to know where the act does not say it.
/// <paramref name="NoSelection"/>: what it acts on is the window's own state and not what is selected, so the question
/// names no target and a selection that moved refuses no yes. <paramref name="NotSaidIn"/>: the windows for which no page
/// says what the command does there, so that it asks there whatever the row lets through elsewhere.
/// </summary>
public sealed record CommandRow(
    CommandId Id,
    string Name,
    IReadOnlyList<WindowId> Windows,
    Reach Mark,
    Act Reaches,
    Unasked Unasked = Unasked.Asks,
    TextKind Takes = TextKind.Nothing,
    bool NoSelection = false,
    TakenBack TakenBack = TakenBack.Never,
    HandsAlone? HandsAlone = null,
    string? Why = null,
    FurtherIn? Further = null,
    IReadOnlyList<WindowId>? NotSaidIn = null,
    bool Confirmed = false);

/// <summary>A tool a program or an AI can call, axKit's own, in the order the connector names them.</summary>
public enum ToolId
{
    Apps,
    Windows,
    WindowState,
    WindowList,
    WindowText,
    WindowCommands,
    WindowSaid,
    Open,
    WindowRun,
    TaskLists,
    TaskItems,
    TaskAdd,
    WindowField,
    DraftReport,
}

/// <summary>
/// One tool: what it does, the values it needs and those it may be given, and the act whose permission it takes. Null is
/// the one tool that takes the permission of what it is asked to run.
/// </summary>
public sealed record ToolRow(
    ToolId Id,
    string Name,
    string Does,
    IReadOnlyList<string> Needs,
    IReadOnlyList<string> MayHave,
    Act? Reaches,
    bool Confirmed = false);
