namespace AxKit.Core.Contracts;

/// <summary>The eleven kinds of question that hold something up until the user answers. What only informs is none of them.</summary>
public enum AlertKind
{
    /// <summary>A program's or an AI's ordinary request.</summary>
    Request,

    /// <summary>An AI of axAI uses a tool: No, once, this conversation, always.</summary>
    AiTool,

    /// <summary>An MCP server's first start, for that exact line and one AI.</summary>
    ServerStart,

    /// <summary>The program under a window asks. An app with no adapter for it only offers to go to its window.</summary>
    OwnQuestion,

    /// <summary>A program copies, cuts or pastes.</summary>
    Clipboard,

    /// <summary>The user's own command asks first, only where nothing brings back what it does.</summary>
    Command,

    /// <summary>A workflow asks for its consent, then for its second. A locked one does not ask while it is unlocked.</summary>
    Run,

    /// <summary>Grave: the four confirmations of SPEC AX-11.20.</summary>
    Confirm,

    /// <summary>Grave, and not a confirmation.</summary>
    Grave,

    /// <summary>Grave, and asked every time: a kept command line, a locked workflow that ends the screen reader.</summary>
    EveryTime,

    /// <summary>Grave, and asked every time: axHelp asks to be let into a window whose Ask is off. The yes gives the one request it names, and Ask stays off. How the request travels is not designed yet.</summary>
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
    /// neither a yes nor a no (<see cref="KeyId.QueueGraveNothing"/>).
    /// </summary>
    Grave,
}

/// <summary>The one answer of an ordinary question that takes the grave gesture, whatever the others take.</summary>
public enum GraveAnswer
{
    None,

    /// <summary>"Always", a lasting yes to a tool.</summary>
    Always,

    /// <summary>Where the request is a text sent to the program under the window: the yes to every later one of the session.</summary>
    EveryLaterSend,
}

/// <summary>The widest yes a question offers. None offers a length of time: that is given in the Permissions forms alone.</summary>
public enum WidestYes
{
    Once,

    /// <summary>Until the window's session ends.</summary>
    Session,

    Always,

    /// <summary>What the program that asks offers, and no more.</summary>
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
        new(AlertKind.ServerStart, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.None, WidestYes.Always, null),
        new(AlertKind.OwnQuestion, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.None, WidestYes.AsTheProgramOffers, EventId.ProgramAsks),
        new(AlertKind.Clipboard, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.None, WidestYes.Once, null),
        new(AlertKind.Command, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.None, WidestYes.Once, EventId.QuestionOpened),
        new(AlertKind.Run, FirstAnswer.Refusal, Gesture.TwoEnters, GraveAnswer.None, WidestYes.Once, null),
        new(AlertKind.Confirm, FirstAnswer.Allow, Gesture.Grave, GraveAnswer.None, WidestYes.Once, null),
        new(AlertKind.Grave, FirstAnswer.Allow, Gesture.Grave, GraveAnswer.None, WidestYes.Session, null),
        new(AlertKind.EveryTime, FirstAnswer.Allow, Gesture.Grave, GraveAnswer.None, WidestYes.Once, null),
        new(AlertKind.TurnOnAsk, FirstAnswer.Allow, Gesture.Grave, GraveAnswer.None, WidestYes.Once, null),
    ];

    /// <summary>The row of a kind.</summary>
    public static AlertRow Of(AlertKind id) => Rows[(int)id];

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
