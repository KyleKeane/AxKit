namespace AxKit.Core.Contracts;

/// <summary>The eleven kinds of question that hold something up until the user answers. What only informs is none of them.</summary>
public enum AlertKind
{
    /// <summary>A program's or an AI's ordinary request.</summary>
    Request,

    /// <summary>An AI of axAI uses a tool of axKit's or of a server; its session is the conversation, and "always" stands last.</summary>
    AiTool,

    /// <summary>An MCP server's first start, for that exact line and one AI.</summary>
    ServerStart,

    /// <summary>
    /// The program under a window asks. An app with no adapter for it only offers to go to its window. In axAI a lasting yes
    /// of axAI's own stands beside what the program offers (<see cref="PermissionId.AiOwnTool"/>).
    /// </summary>
    OwnQuestion,

    /// <summary>
    /// A program copies, cuts or pastes. After the yes to a copy it is said that the text took the place of what the
    /// clipboard held, with its first words; in a protected app without them.
    /// </summary>
    Clipboard,

    /// <summary>The user's own command asks first, only where nothing brings back what it does.</summary>
    Command,

    /// <summary>A workflow asks: as it starts, and at a step that is a command line or a web address (<see cref="WorkflowStepTable"/>).</summary>
    Run,

    /// <summary>Grave: the four confirmations of SPEC AX-11.20.</summary>
    Confirm,

    /// <summary>Grave, and not a confirmation.</summary>
    Grave,

    /// <summary>
    /// Grave, and asked every time: a kept command line, a locked workflow that ends the screen reader, and the user's own
    /// start of an app of axKit as administrator (<see cref="ConnectionId.AxKitAsAdministrator"/>).
    /// </summary>
    EveryTime,

    /// <summary>
    /// axHelp asks to be let into a window whose Ask is off. No grave alert: it has the answers of every request for a
    /// permission and starts on a deny (the maintainer, 2027-01-01), and Ask stays off for everybody else. How the request
    /// travels is not designed yet.
    /// </summary>
    TurnOnAsk,
}

/// <summary>The answer a question starts on.</summary>
public enum FirstAnswer
{
    /// <summary>A no: the smallest the question has.</summary>
    Refusal,

    /// <summary>The smallest yes. The grave alert alone.</summary>
    Allow,
}

/// <summary>What gives an answer, once the user went to the question.</summary>
public enum Gesture
{
    /// <summary>
    /// Every list of answers, the ones the user opened too: the first Enter charges the answer, the second, a new press,
    /// gives it. Shift+Enter and Control+Enter give it in one press. One Escape leaves and answers nothing.
    /// </summary>
    TwoEnters,

    /// <summary>
    /// Shift held and Enter twice, or Enter four times. Escape twice denies; Shift+Escape denies once. Control+Enter gives
    /// neither a yes nor a no (<see cref="KeyId.QueueGraveNothing"/>), and Shift let go loses the charge. The presses are
    /// <see cref="KeyId.QueueGraveAnswer"/>'s and <see cref="KeyId.QueueGraveDeny"/>'s. No quiet minute follows a deny here. Six Enters in a row from a message field, two that
    /// open what waits and four here, can so allow it: left so knowingly (the maintainer, 2027-01-01).
    /// </summary>
    Grave,
}

/// <summary>The answers of an ordinary question that take the grave gesture, whatever the others take (<see cref="AlertTable.IsGrave"/>).</summary>
public enum GraveAnswer
{
    None,

    /// <summary>"Always": a lasting yes to a tool, to one exact command line or address of a workflow, or to the exact line that starts an MCP server.</summary>
    Always,

    /// <summary>
    /// Where the request is a text sent to the program under the window: every yes that outlasts that one text, for the
    /// session and for each of the usual times (the maintainer, 2027-01-01).
    /// </summary>
    EveryLaterSend,
}

/// <summary>
/// The widest yes a question of a kind offers at all. Which answers one question has, the usual times among them, is made
/// in one place from the permission asked for (<see cref="PermissionTable.AnswersTo"/>), and is never wider than this.
/// </summary>
public enum WidestYes
{
    Once,

    /// <summary>For the session of that one window, and with it each of the usual times, in a grave alert too (the maintainer, 2027-01-01).</summary>
    Session,

    Always,

    /// <summary>What the program that asks offers, and no more; in axAI what <see cref="PermissionId.AiOwnTool"/> offers beside it.</summary>
    AsTheProgramOffers,
}

/// <summary>
/// One kind of alert. <paramref name="Raises"/> is the event heard as it arrives or opens; null is not decided yet.
/// Both gestures raise the charge events beside it.
/// </summary>
public sealed record AlertRow(
    AlertKind Id,
    FirstAnswer StartsOn,
    Gesture Gesture,
    GraveAnswer GraveAnswer,
    WidestYes WidestYes,
    EventId? Raises);

/// <summary>
/// The kinds of alert of release 6. What holds over all of them: the action that asked stands still until the answer and
/// nothing runs out of time; what arrives moves nobody; the next of a queue opens with nothing charged, and the press that
/// answered the one before never counts in it.
/// </summary>
public static class AlertTable
{
    /// <summary>At most this many requests wait in one window; a further one is refused (<see cref="Refusal.Full"/>).</summary>
    public const int MostWaiting = 3;

    /// <summary>Every kind once, in the order of <see cref="AlertKind"/>.</summary>
    public static IReadOnlyList<AlertRow> Rows { get; } =
    [
        new(AlertKind.Request, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.EveryLaterSend, WidestYes.Session, EventId.AiAsksToRun),
        new(AlertKind.AiTool, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.Always, WidestYes.Always, null),
        // Always is for that exact line; a changed one asks again (the maintainer, 2027-01-01).
        new(AlertKind.ServerStart, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.Always, WidestYes.Always, null),
        new(AlertKind.OwnQuestion, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.Always, WidestYes.AsTheProgramOffers, EventId.ProgramAsks),
        new(AlertKind.Clipboard, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.None, WidestYes.Once, null),
        new(AlertKind.Command, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.None, WidestYes.Once, EventId.QuestionOpened),
        // Always is for a line or an address that never changes, and for that exact one.
        new(AlertKind.Run, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.Always, WidestYes.Always, null),
        new(AlertKind.Confirm, FirstAnswer.Allow, Gesture.Grave, GraveAnswer.None, WidestYes.Once, null),
        new(AlertKind.Grave, FirstAnswer.Allow, Gesture.Grave, GraveAnswer.None, WidestYes.Session, null),
        new(AlertKind.EveryTime, FirstAnswer.Allow, Gesture.Grave, GraveAnswer.None, WidestYes.Once, null),
        new(AlertKind.TurnOnAsk, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.None, WidestYes.Session, null),
    ];

    /// <summary>The row of a kind.</summary>
    public static AlertRow Of(AlertKind id) => Rows[(int)id];

    /// <summary>Whether one answer of a question of this kind, asked about this act, is given by the grave gesture alone.</summary>
    public static bool IsGrave(AlertRow row, Act act, RequestAnswer answer) => row.Gesture == Gesture.Grave || row.GraveAnswer switch
    {
        GraveAnswer.None => false,
        GraveAnswer.Always => answer == RequestAnswer.AllowAlways,
        GraveAnswer.EveryLaterSend => act == Act.SendTextToTheWindowsProgram && answer > RequestAnswer.AllowOnce,
        _ => true,
    };

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The kinds of alert of release 6",
        ["Alert", "Starts on", "Gesture", "The answer with the grave gesture", "The widest yes", "Raises"],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            TablePage.Words(row.Id),
            TablePage.Words(row.StartsOn),
            TablePage.Words(row.Gesture),
            TablePage.Words(row.GraveAnswer),
            TablePage.Words(row.WidestYes),
            row.Raises is { } raised ? TablePage.Words(raised) : "not decided",
        ]));
}
