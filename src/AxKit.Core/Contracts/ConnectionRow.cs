namespace AxKit.Core.Contracts;

/// <summary>Every way axKit reaches outside one of its windows, each one row of <see cref="ConnectionTable"/>, in its order.</summary>
public enum ConnectionId
{
    // Network.
    UpdateCheck,
    UpdateGet,
    Blocklist,
    Report,
    ModelGet,
    Chat,

    // Programs started.
    Claude,
    ClaudeAuth,
    ClaudeAdd,
    McpServer,
    Llama,
    Firewall,
    Installer,
    UpdateRun,
    Shell,
    WindowsOpens,
    ProgramToAddress,
    FlowToAddress,
    UsersProgram,
    TextReader,
    Service,
    AxKit,
    AxKitAsAdministrator,

    // Between axKit's own processes, and to them from a program.
    Tools,
    Api,
    Automation,
    FlowBroker,
    HelpToWindow,
    OwnPicture,
    HelpToAi,
    KeyToAi,
    FlowToWindow,
    FlowToTerminal,
    HelpToFlow,
    HelpRowToFlow,
    AiToFlow,
    AiToUtility,
    AiDraft,
    Inbox,
    ApprovedLine,
    NetworkState,
    ReportHand,
    Background,
    SharedRunner,
    ToolsToFlow,
    SearchRound,
    SearchToFlow,
    PickToList,
    PickToHelp,
    PictureToReader,

    // Window messages.
    HandOver,
    SaidInFront,
    ReadAgain,

    // The clipboard.
    ClipboardHistory,
    ClipboardCopy,
    ClipboardSecret,
    ClipboardProgram,

    // Other programs' windows, and Windows.
    Paste,
    PasswordSet,
    Selection,
    Screenshot,
    OpenWindows,
    GlobalKeys,
    SignIn,

    // The screen reader, and what is kept from being read.
    ScreenReaderSay,
    ScreenReaderRead,
    ScreenReaderEnd,
    HiddenInPictures,
    CrashMemory,
}

/// <summary>What a connection is made of.</summary>
public enum ConnectionKind
{
    /// <summary>A request over the network, made by axKit's own code.</summary>
    Network,

    /// <summary>A start of a program.</summary>
    Program,

    /// <summary>A pipe or a call between axKit's own processes, or from a program to one.</summary>
    Pipe,

    /// <summary>A window message from one axKit window to another.</summary>
    Message,
    Clipboard,

    /// <summary>A program's window, or something of Windows itself.</summary>
    Windows,
    ScreenReader,
}

/// <summary>What stands at one end of a connection.</summary>
public enum EndKind
{
    /// <summary>The windows named.</summary>
    Named,
    EveryWindow,

    /// <summary>axKit's one process without a window.</summary>
    BackgroundProcess,

    /// <summary>A run of a workflow.</summary>
    WorkflowRun,

    /// <summary>A program, a script or an AI that asks axKit for something.</summary>
    AskingProgram,

    /// <summary>What is not axKit's, in words.</summary>
    Outside,
}

/// <summary>One end of a connection: windows by their rows, another part of axKit, or something outside it in words.</summary>
public sealed record ConnectionEnd
{
    public static readonly ConnectionEnd EveryWindow = new(EndKind.EveryWindow, [], null);

    public static readonly ConnectionEnd Background = new(EndKind.BackgroundProcess, [], null);

    public static readonly ConnectionEnd Run = new(EndKind.WorkflowRun, [], null);

    public static readonly ConnectionEnd AskingProgram = new(EndKind.AskingProgram, [], null);

    private ConnectionEnd(EndKind kind, IReadOnlyList<WindowId> windows, string? what)
    {
        Kind = kind;
        Windows = windows;
        What = what;
    }

    public EndKind Kind { get; }

    public IReadOnlyList<WindowId> Windows { get; }

    /// <summary>Whether the process without a window stands there beside the windows named.</summary>
    public bool BackgroundToo { get; private init; }

    public string? What { get; }

    /// <summary>The apps of the windows named, each once.</summary>
    public IReadOnlyList<AppId> Apps => [.. Windows.Select(window => WindowTable.Of(window).App).Distinct()];

    /// <summary>The end in words, for the page.</summary>
    public string Words => Kind switch
    {
        EndKind.Named => string.Join(", ", Windows.Select(window => WindowTable.Of(window).Name)) + (BackgroundToo ? ", " + Background.Words : ""),
        EndKind.Outside => What!,
        _ => TablePage.Words(Kind),
    };

    public static ConnectionEnd In(params WindowId[] windows) => new(EndKind.Named, windows, null);

    public static ConnectionEnd InAndBackground(params WindowId[] windows) => new(EndKind.Named, windows, null) { BackgroundToo = true };

    public static ConnectionEnd Outside(string what) => new(EndKind.Outside, [], what);
}

/// <summary>How far a connection can go.</summary>
public enum Reaches
{
    ThisComputer,
    Internet,

    /// <summary>This computer, the local network or the internet: where the user named it, or where the program goes on its own terms.</summary>
    Anywhere,
}

/// <summary>How a connection stands until the user does something about it.</summary>
public enum AtStart
{
    /// <summary>It reaches nothing off this computer, so axNetwork holds no entry for it.</summary>
    NoEntry,

    /// <summary>Its entry in axNetwork is shut, and stays open once the user opened it.</summary>
    Shut,

    /// <summary>It is shut and never stays open: each time is asked.</summary>
    ShutEachTime,
}

/// <summary>Who or what starts it.</summary>
public enum StartedBy
{
    /// <summary>The user's own key or command, and nothing else.</summary>
    User,

    /// <summary>It is a part of another connection the user started.</summary>
    PartOfAnother,

    /// <summary>The user's key from any program, or the sign-in.</summary>
    UserOrSignIn,

    /// <summary>A program or an AI that asks.</summary>
    AskingProgram,

    /// <summary>A run of a workflow.</summary>
    WorkflowRun,

    /// <summary>axKit itself, with nothing asked.</summary>
    Itself,
}

/// <summary>Which of the two switches of all of axKit stops it (<see cref="SettingId.AiSwitch"/>, <see cref="SettingId.NetworkSwitch"/>).</summary>
public enum StoppedBy
{
    Neither,
    Ai,
    Network,

    /// <summary>Either of the two.</summary>
    Either,

    /// <summary>AI off always, network off for everything but a model on this computer.</summary>
    AiAndNetworkBeyondThisComputer,

    /// <summary>AI off, where an AI started it.</summary>
    AiWhereAnAiStartedIt,

    /// <summary>Network off always, AI off where an AI started the run.</summary>
    NetworkAndAiWhereAnAiStartedIt,
}

/// <summary>How axKit's own request goes over the network.</summary>
public enum Over
{
    /// <summary>axKit makes no request: the row is no network row, and what a program sends is the program's.</summary>
    NoRequest,
    Https,

    /// <summary>https alone beyond this computer; on it, plain http too.</summary>
    HttpsBeyondThisComputer,
}

/// <summary>Whether the user is asked as it happens, beside the switch and the entry in axNetwork.</summary>
public enum ConnectionAsks
{
    No,

    /// <summary>Once for the program or the folder; the yes lasts.</summary>
    Once,

    /// <summary>Once for that exact command line; a changed line asks again.</summary>
    OnceForEachLine,

    /// <summary>At every occurrence. The user's own choice of this one thing counts as the answer.</summary>
    EachTime,

    /// <summary>As <see cref="PermissionTable"/> has it.</summary>
    ByPermission,

    /// <summary>
    /// Only where the program in front is a window of a protected app: the app that receives asks first, in a question that
    /// says the risk and starts on No, and nothing is read before the yes. Anywhere else the key itself is the answer.
    /// </summary>
    FirstInAProtectedApp,
}

/// <summary>The three things whose every way is a row of its own, so that no other row can have one.</summary>
public enum Carried
{
    NoneOfThese,

    /// <summary>The text selected in the program in front, as a key of axKit's took it.</summary>
    Selection,

    /// <summary>A picture of a window or of the screen.</summary>
    Picture,

    Password,
}

/// <summary>
/// One connection. <paramref name="Name"/> is its id as text, for a page, a log and axNetwork's list;
/// <paramref name="Sent"/> and <paramref name="ComesBack"/> what crosses, in words for a reader and never for the ear,
/// "nothing" where nothing does; <paramref name="Carries"/> whether it is a way of one of the three. A file read or written is no connection: it is a row of <see cref="FileTable"/>.
/// </summary>
public sealed record ConnectionRow(
    ConnectionId Id,
    string Name,
    ConnectionKind Kind,
    ConnectionEnd From,
    ConnectionEnd To,
    Reaches Reaches,
    AtStart AtStart,
    StartedBy StartedBy,
    StoppedBy StoppedBy,
    ConnectionAsks Asks,
    string Sent,
    string ComesBack,
    Over Over = Over.NoRequest,
    Carried Carries = Carried.NoneOfThese);

/// <summary>The connections that are decided for an app that is planned.</summary>
public enum PlannedConnectionId
{
    BrowsePages,
    MailAndMessages,
}

/// <summary>A connection of a planned app, as far as it is decided: what it reaches and how it stands until the user opens it.</summary>
public sealed record PlannedConnectionRow(PlannedConnectionId Id, PlannedAppId App, string To, AtStart AtStart, string Decision);
