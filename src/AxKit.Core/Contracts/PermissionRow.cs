namespace AxKit.Core.Contracts;

/// <summary>Every permission of release 6, each one row of <see cref="PermissionTable"/>, in its order.</summary>
public enum PermissionId
{
    Hands,
    NoProgram,

    // A window's own.
    AskOff,
    Read,
    Edit,
    Save,
    Focus,
    Send,
    Run,
    Setting,
    Grave,
    Clipboard,
    Report,

    // An AI's, over the window's: the stricter of the two holds.
    AiTools,
    AiServerTool,
    AiOwnTool,
    AiUtility,
    AiFlow,
    AiWritesFlow,
    AiOff,

    // axHelp's.
    WindowHelp,
    HelpAsksForAsk,
    HelpAnswersAhead,
    HelpReadsDatabase,
    HelpSetting,
    HelpStartWithWindows,
    HelpToAi,
    HelpFlow,

    // A workflow's.
    FlowOwnWindowsLocked,
    FlowOwnWindowsAi,
    FlowOpenWindows,
    FlowEndsReader,
    FlowLateTarget,
    FlowCommand,
    FlowFilledIn,
    FlowClipboard,
    FlowSecret,
    FlowHears,
    CloseItsOwn,
    Draft,
    BuiltInRun,
    ProgramFlow,

    // An MCP server's.
    ServerStart,
    ServerAsks,
}

/// <summary>
/// Who asks, known by the door the request came through and by its proof, never by a name it gives. One with no row for
/// an act does not have it.
/// </summary>
public enum Asker
{
    /// <summary>The user's own keys and forms.</summary>
    Hands,

    /// <summary>Anything that comes through axKit Tools, the API or the command line: a script and an AI alike.</summary>
    Program,

    /// <summary>An AI of axAI. It needs axAI's yes and the window's.</summary>
    Ai,

    /// <summary>A window's own axHelp, which has the permissions of that window alone. A seat, not built in release 6.</summary>
    WindowHelp,

    /// <summary>The axHelp app, proved.</summary>
    Help,

    /// <summary>One of axKit's own workflows, as the user presses Run on it.</summary>
    BuiltInWorkflow,

    /// <summary>A workflow of the user's that rests, trusted, in the unlocked sealed file, its run proved. The user has no other: none runs from a plain file (the maintainer, 2027-01-01).</summary>
    LockedWorkflow,

    /// <summary>A workflow or a utility of someone else's, an AI's, or any that comes as a plain file: a draft.</summary>
    OutsideWorkflow,

    /// <summary>An MCP server made by others.</summary>
    McpServer,
}

/// <summary>What may be asked, and what is never given: the closed list of both.</summary>
public enum Act
{
    Anything,

    // In the window.
    ReadTheWindow,
    ChangeWhatTheWindowHolds,
    SaveTheWindowsFile,
    MoveTheUser,

    // Beyond it.
    HandToAnotherWindow,
    WriteAnotherFile,
    OpenAnApp,

    /// <summary>List, read or show a path outside the folder the user's own hands last put the window on.</summary>
    ShowAPathOutsideItsFolder,
    SendTextToTheWindowsProgram,

    /// <summary>A program, a script or any file that Windows runs or hands to another program, under the window's folder or not, by whatever command it is reached.</summary>
    StartAProgram,
    OpenAnAddress,
    ChangeASetting,
    CopyToTheClipboard,
    CutOrPaste,
    DraftAReport,

    /// <summary>
    /// A delete outside the Recycle Bin, the emptying of it, or an overwrite that no undo holds. A Save of the window's own
    /// file is none, nor a clearing that has its undo.
    /// </summary>
    DeleteForGood,

    /// <summary>A program the window did not start.</summary>
    EndAProgram,
    ChangeWhatRunsLater,

    /// <summary>
    /// A command line that is stored and started again: a shell of axTerminal, an MCP server's line and the program of a
    /// model's server in axAI, an Open with program of axFile, the line of a step of a workflow.
    /// </summary>
    ChangeAKeptCommandLine,

    // What an AI, axHelp and a workflow ask beside.
    UseAxKitTools,
    UseAServersTool,

    /// <summary>A tool of the program behind an AI, which that program asks the user about: a command of its own, a file.</summary>
    UseItsProgramsTool,
    RunAFunction,
    RunAWorkflow,
    ActInItsOwnWindows,
    ActInTheUsersWindow,

    /// <summary>A command line or a web address of a workflow that is the same at every run.</summary>
    RunALineThatNeverChanges,

    /// <summary>One of a workflow with a text filled in, in its last form, or a script kept outside its database.</summary>
    RunALineThatCanChange,

    /// <summary>
    /// The screen readers are NVDA with its helper processes, Narrator and JAWS. Ending one is also stopping, turning off or
    /// restarting it, stopping the sound service it speaks through, and muting the device it speaks on.
    /// </summary>
    EndTheScreenReaderOrAxKit,

    /// <summary>What a window of the user's said, its announcements alone. Of a window its own run opened a workflow always hears them, and asks nothing.</summary>
    HearTheUsersWindow,

    /// <summary>Close a window that was opened for the asker, known by the closing token it was given then. To close any other window is the user's hands' alone.</summary>
    CloseAWindowItOpened,

    /// <summary>An act of a workflow whose target is known only at the run.</summary>
    ActOnALateTarget,
    PutARequestToAxAi,
    AnswerACommandAhead,

    /// <summary>axHelp's request to a window whose Ask is off. The yes gives the one request it names, and Ask stays off.</summary>
    AskThatAskBeTurnedOn,
    StartAServer,
    ChangeStartWithWindows,
    ReadAnUnlockedDatabase,

    // What is never given, but where a row of PermissionTable says so.

    /// <summary>A permission, Ask, a box or a role, in any window and as wide as it may be; the full permission of a folder; the mode of the program under a window.</summary>
    ChangeAPermission,

    /// <summary>
    /// Reach, answer or move into an alert, a confirmation, a consent, a password question or a form of permissions; a form of
    /// a first start; a draft of a workflow and its acceptance; the command that turns Ask on and off, and the one that ends
    /// every permission of a session.
    /// </summary>
    AnswerAQuestion,

    /// <summary>Answer what the program under a window asks the user.</summary>
    AnswerTheProgramsQuestion,

    /// <summary>
    /// The content of a field that hides what is typed or is marked secret, shown or masked; a password, the master password,
    /// a key file, a generated password and the value behind any of them: in what the window shows, holds, said or keeps for
    /// undo.
    /// </summary>
    ReadASecret,
    WriteASecret,
    ReachAProtectedApp,

    /// <summary>Reach an ordinary window while something encrypted is unlocked in it.</summary>
    ReachAWindowInUse,
    ReachAxKitsOwnFiles,

    /// <summary>A network path, a device's path, a hidden stream.</summary>
    ReachAHiddenPlace,

    /// <summary>The log of axKit Tools, the spoken line of each act, the sound of a question.</summary>
    SilenceWhatTellsOfAProgram,
    SendAReport,

    /// <summary>A picture of a window or of the screen: the user's own key takes one, for axHelp, and nothing else does.</summary>
    TakeAPicture,

    /// <summary>Undo or Redo: what a program changed, the user takes back (the assistant's). The next change empties what Redo holds, and a list has none.</summary>
    UndoAChange,

    /// <summary>The user's own word that is said before what arrives (<see cref="SettingId.QuestionWord"/>): a program that knew it could sound like axKit.</summary>
    ReadTheWordOfAQuestion,

    /// <summary>Get back what axAI answered to what was put to it.</summary>
    TakeTheAnswerBack,

    /// <summary>A setting of consent, access, trust, a server, an address, a path or a command line.</summary>
    ChangeAnAccessSetting,
    ReadAnAccessSetting,

    /// <summary>A command line the user typed, a list of folders.</summary>
    ReadATypedCommandLine,
    WriteUnderTheUsersEdit,

    /// <summary>Type into a field whose Enter sends. The way in its place is the clipboard, asked each time (<see cref="PermissionId.Clipboard"/>), and the user pastes.</summary>
    ComposeWhereEnterSends,
    PasteAPrivateClip,
    GoPastAWindowsPermissions,

    /// <summary>Touch a file, a window, a program, the network or an AI.</summary>
    TouchAnythingOutside,
    ReadAWorkflowsSteps,
    ChangeAWorkflow,
    ChangeADatabase,
    SendKeysToTheUsersWindow,
    RunTheUsersOwnWorkflow,
    RunWithTheNetworkOff,
}

/// <summary>How a permission stands before the user gave anything.</summary>
public enum AtFirst
{
    /// <summary>Refused, and no question reaches the user.</summary>
    Closed,

    /// <summary>Each is asked; of a window, only while its Ask is on.</summary>
    Asks,

    /// <summary>Each is asked, and only on the user's own act of that moment; without it refused, and no question reaches them.</summary>
    AsksOnTheUsersAct,

    /// <summary>
    /// The user's own act of that moment is the yes, and there is none without it: their pick, their Run, their
    /// request to axHelp.
    /// </summary>
    ByTheUsersAct,

    /// <summary>It goes without a question. The user's hands alone.</summary>
    Given,
}

/// <summary>How long a permission stands, a box stands, or the yes to one request lasts. Each length has its row in <see cref="PermissionTable.Lengths"/>.</summary>
public enum YesLasts
{
    /// <summary>For this one, and the next is asked again.</summary>
    Once,

    /// <summary>Until the run of the workflow ends.</summary>
    Run,

    /// <summary>Until the conversation with the AI ends.</summary>
    Conversation,

    /// <summary>5, 15 or 60 minutes.</summary>
    Time,

    /// <summary>
    /// A session: the time a permission for one window lasts, until that window is closed or the computer is left (the
    /// maintainer, 2027-01-01). The command that ends every permission ends it, and so does the app's own shorter setting
    /// (<see cref="SettingId.SessionEnd"/>).
    /// </summary>
    Session,

    /// <summary>For good, in every window of one app.</summary>
    App,

    /// <summary>For good, in all of axKit.</summary>
    AllOfAxKit,

    /// <summary>For good, for this one entry, until the user takes it back or what it was given for changes.</summary>
    UntilTakenBack,
}

/// <summary>
/// The answers of a permission request, in the order every one of them has, starting on the first
/// (<see cref="PermissionTable.AnswersTo"/>; the maintainer, 2027-01-01). A grave alert alone starts on its smallest yes.
/// </summary>
public enum RequestAnswer
{
    DenyOnce,

    /// <summary>
    /// The same is refused without a question until the session ends (<see cref="Refusal.DeniedForTheSession"/>). It is a
    /// row of the list of notifications, where the user can take it back.
    /// </summary>
    DenyForTheSession,
    AllowOnce,
    AllowForTheSession,

    /// <summary>One answer for each of the usual times: 5, 15 and 60 minutes.</summary>
    AllowForATime,

    /// <summary>Until the user takes it back: only where a row names it, for that one thing.</summary>
    AllowAlways,
}

/// <summary>The moments at which the computer is left.</summary>
public enum Leaving
{
    WindowsLocks,
    Sleep,
    UserSwitched,
    SignOut,
    RemoteSessionEnds,
}

/// <summary>A length: whether it is written down, in axSettings' sealed record, and the moments that end it beside its own end.</summary>
public sealed record YesRow(YesLasts Id, bool Kept, IReadOnlyList<Leaving> EndsAt);

/// <summary>The seven permissions of a window (docs/axKit/SPEC.md AX-11.18). None turns another on.</summary>
public enum WindowPermission
{
    Ask,
    Read,
    EditHere,
    MoveMyFocus,
    SendToMyApps,
    RunCommands,
    ChangeSettings,
}

/// <summary>Where the user's own hands, and nothing else, change it.</summary>
public enum SetIn
{
    /// <summary>Nowhere: there is nothing to set.</summary>
    Nowhere,

    /// <summary>The Permissions form, in its three places; Ask by its key as well.</summary>
    PermissionsForm,

    /// <summary>The AI's entry in axAI.</summary>
    AxAi,

    /// <summary>In axWorkflow; what stands there is a switch of a whole database (<see cref="WorkflowSwitchTable"/>).</summary>
    AxWorkflow,

    /// <summary>The question, as it is asked.</summary>
    WhereItAsks,

    /// <summary>The switch for AI.</summary>
    AiSwitch,
}

/// <summary>
/// A consent the user gives ahead, a box under a permission of the window: while that permission and the box are both
/// on, the acts it covers go without their question.
/// </summary>
public sealed record PermissionBox(WindowPermission Under, IReadOnlyList<Act> Covers, IReadOnlyList<YesLasts> Stands);

/// <summary>
/// The seven roles of a program, each a name for a set of permissions and boxes that the user picks in one step
/// (docs/axKit/SPEC.md AX-11.28). Each holds everything of the one before.
/// </summary>
public enum ProgramRole
{
    Requester,
    Reader,
    Editor,
    Assistant,
    Collaborator,
    Operator,
    Delegate,
}

/// <summary>What a role adds to the one before: permissions, and the boxes of these rows of <see cref="PermissionTable"/>.</summary>
public sealed record RoleRow(ProgramRole Id, IReadOnlyList<WindowPermission> Adds, IReadOnlyList<PermissionId> AddsBoxesOf);

/// <summary>How far an AI of axAI may go with a set of tools, as its entry says. The first a row names is the one a new entry has.</summary>
public enum AiLevel
{
    /// <summary>Refused, and no question reaches the user.</summary>
    Closed,

    /// <summary>Each use is asked.</summary>
    Ask,

    /// <summary>What only reads goes, the rest is asked.</summary>
    Read,
    ReadAndControl,

    /// <summary>Every use goes: a tool of a server made by others.</summary>
    Allowed,
}

/// <summary>Whether a row lets a request in, and what then judges it.</summary>
public enum LetsIn
{
    /// <summary>It lets nothing in: the row is about the act itself.</summary>
    Nothing,

    /// <summary>A request, judged by the rows that name who asks.</summary>
    ByTheAskersRows,

    /// <summary>A request, and which rows judge it is not decided; until it is, nothing goes by it.</summary>
    NotDecided,
}

/// <summary>What one row says of one act at one moment. Refused stands first: it is the answer to everything that is not plainly another.</summary>
public enum Verdict
{
    Refused,

    /// <summary>The user is asked.</summary>
    Asked,

    /// <summary>It goes without a question, as far as this row is concerned.</summary>
    Goes,
}

/// <summary>
/// How things are as a row is read, everything off unless it is said. <paramref name="Stands"/>: the permission is on,
/// and for a row that is only a box, the permission the box is under. <paramref name="Box"/>: the row's box is on.
/// <paramref name="UsersAct"/>: the user made the act that is the yes
/// (<see cref="AtFirst.ByTheUsersAct"/>), or that the question needs (<see cref="AtFirst.AsksOnTheUsersAct"/>).
/// <paramref name="Level"/>: the level the AI's entry has. <paramref name="Run"/>: who started the run of a workflow that
/// asks; where it is not said, a row about the runs of one of the two refuses. <paramref name="DeniedForTheSession"/>: the
/// user answered so, and what would be asked is refused. <paramref name="Role"/>: the role that the permissions and boxes
/// of the window make up, computed from them and never a stored name; null where they make up none, or it is not said.
/// </summary>
public sealed record PermissionNow(
    bool Stands = false, bool Box = false, bool UsersAct = false, AiLevel? Level = null, RunStartedBy? Run = null, bool DeniedForTheSession = false,
    ProgramRole? Role = null);

/// <summary>
/// One permission. <paramref name="Name"/> is its id as text; <paramref name="Asks"/> what may be asked under it.
/// <paramref name="Stands"/> is how long it may stand once the user turned it on ahead of any request, empty where it
/// cannot be; <paramref name="Answer"/> how long the yes to one request may last, for what that request named alone,
/// empty where no request reaches the user. <paramref name="StillAsks"/> is what is asked though the permission stands,
/// unless its <paramref name="Box"/> covers the act; <paramref name="EachTime"/> what is asked every time, which no box
/// covers and no yes outlasts. <see cref="PermissionTable.Read"/> reads the row.
/// <paramref name="Never"/> is what nothing can allow under it; <paramref name="Refused"/> the reason a program is told
/// where it is closed or asks for what is never given, null where no program is told one;
/// <paramref name="MasterPassword"/> whether the answer is the master password, typed by the user, in place of an
/// alert; <paramref name="LetsIn"/> what judges the request it lets in; <paramref name="RunsOf"/> whose runs of a workflow
/// it is about, null where that is no matter; <paramref name="StandsWhile"/> the role that window has to have, the whole of
/// it, for the row to stand: it stands exactly while the window has it, and nothing else turns it on; null where the row is
/// turned on by itself. <paramref name="Decided"/> false: the row is closed and nothing is built on it before the maintainer's yes.
/// </summary>
public sealed record PermissionRow(
    PermissionId Id,
    string Name,
    IReadOnlyList<Asker> Askers,
    IReadOnlyList<Act> Asks,
    AtFirst AtFirst,
    IReadOnlyList<YesLasts> Stands,
    IReadOnlyList<YesLasts> Answer,
    IReadOnlyList<Act> Never,
    SetIn SetIn,
    Refusal? Refused = null,
    IReadOnlyList<AlertKind>? Alerts = null,
    WindowPermission? Window = null,
    IReadOnlyList<Act>? StillAsks = null,
    PermissionBox? Box = null,
    IReadOnlyList<Act>? EachTime = null,
    IReadOnlyList<AiLevel>? Levels = null,
    bool MasterPassword = false,
    LetsIn LetsIn = LetsIn.Nothing,
    bool Decided = true,
    RunStartedBy? RunsOf = null,
    ProgramRole? StandsWhile = null)
{
    /// <summary>The kinds of question it is asked with; empty where no alert asks.</summary>
    public IReadOnlyList<AlertKind> Alerts { get; init; } = Alerts ?? [];

    public IReadOnlyList<Act> StillAsks { get; init; } = StillAsks ?? [];

    public IReadOnlyList<Act> EachTime { get; init; } = EachTime ?? [];

    /// <summary>The levels an AI's entry can have; empty where the row is no AI's tools.</summary>
    public IReadOnlyList<AiLevel> Levels { get; init; } = Levels ?? [];
}
