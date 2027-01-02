namespace AxKit.Core.Contracts;

/// <summary>
/// The 61 kinds of event of release 6: the closed list of 56 the maintainer approved on 2026-12-31;
/// <see cref="ChargedLeave"/> and <see cref="QuestionLeft"/>, whose sound they had chosen by ear on 2026-12-24; and the
/// three of a workflow's run: its start and its end, which they decided on 2027-01-01, and its step, a kind of its own by the
/// assistant's reading of the setting that adds each step. Each has its one row in <see cref="EventTable"/>, in this order. A kind's words are found by the kind itself in the tables of words; no
/// sentence stands here. Today's windows raise <c>AxKit.Core.Events</c>' own list until they go.
/// </summary>
public enum EventId
{
    // ---- What came of the user's own command ----

    /// <summary>
    /// A character typed into a field. Its place is held; it is not raised, so that no record of events ever has the key that
    /// was typed, nor of a hidden field that one was.
    /// </summary>
    Typed,

    /// <summary>The user's key moved them and something is there.</summary>
    Landed,

    /// <summary>The move reached a heading, in a list or a text.</summary>
    LandedOnHeading,

    /// <summary>The move reached a bookmarked row.</summary>
    LandedOnBookmark,

    /// <summary>The move reached a selected row.</summary>
    LandedOnSelected,

    /// <summary>In navigation mode a letter was taken as a jump.</summary>
    Taken,

    /// <summary>Nothing further that way, nothing of that kind to go to, or a key with no use here.</summary>
    Edge,

    /// <summary>A typed character, or Enter, that does nothing in a text that is only read: the bonk.</summary>
    NoCommand,

    /// <summary>A change that is not allowed here, a command that cannot be used now, an action that is held up, or a confirming answer whose box is not checked.</summary>
    Refused,

    /// <summary>A command that only tells something told it.</summary>
    Said,

    /// <summary>The user's command made a bookmark.</summary>
    BookmarkAdded,

    /// <summary>The user's command removed a bookmark.</summary>
    BookmarkRemoved,

    /// <summary>The user's command selected rows.</summary>
    RowSelected,

    /// <summary>The user's command deselected rows.</summary>
    RowDeselected,

    /// <summary>The command did it, at once or as work that ended later.</summary>
    Done,

    /// <summary>The user's work succeeded where no window shows it.</summary>
    Succeeded,

    /// <summary>The user's message or answer went to the program. A message that was queued is never told with this kind.</summary>
    Sent,

    /// <summary>In every list of answers a first Enter charged the answer; in a grave alert its gesture was begun, or its leaving.</summary>
    AnswerCharged,

    /// <summary>The charge was lost to another key, as the focus left the list, or in a grave alert as Shift was let go.</summary>
    ChargeLost,

    /// <summary>
    /// The answer was given: by the second Enter, in one press, or by the grave alert's gesture. Raised once it is taken, never
    /// where it was refused, as when what was asked no longer waits.
    /// </summary>
    ChargedAnswerSent,

    /// <summary>The grave alert alone: it was left, by Escape twice or Shift+Escape once, which denies.</summary>
    ChargedLeave,

    /// <summary>
    /// The answers of a question were left with one Escape, which answers nothing: one that arrived still waits, and of one
    /// the user's own command asked nothing is done.
    /// </summary>
    QuestionLeft,

    /// <summary>An earlier text came back into a field, or a window came back with its unsent text.</summary>
    Recalled,

    /// <summary>A form opened.</summary>
    FormEntered,

    /// <summary>The focus landed on a list.</summary>
    ListEntered,

    /// <summary>The focus landed on a list whose rows are on or off.</summary>
    ListWithSettingsEntered,

    /// <summary>The focus landed on a field of one line, the small box too.</summary>
    FieldEntered,

    /// <summary>The focus landed on a text of several lines.</summary>
    LongTextEntered,

    /// <summary>The focus landed on a read-only text.</summary>
    TextEntered,

    /// <summary>The focus landed on a button.</summary>
    ButtonEntered,

    /// <summary>A dialog of information opened.</summary>
    InformationOpened,

    /// <summary>A question opened: the user's command asks first, or they went to one that waits.</summary>
    QuestionOpened,

    /// <summary>The user's command started long work.</summary>
    Busy,

    /// <summary>The command could not do it.</summary>
    Failed,

    /// <summary>The user said no, left a form with Escape, or it was called off. The answers of a question left with Escape are <see cref="QuestionLeft"/>.</summary>
    Cancelled,

    // ---- Something arrived, and where the program stands ----

    /// <summary>A line arrived from the program.</summary>
    Line,

    /// <summary>The agent used a tool.</summary>
    ToolCall,

    /// <summary>
    /// A reply is spoken, whichever AI gave it: once it is finished, after the word of <see cref="TurnDone"/>, and never piece
    /// by piece (the maintainer, 2027-01-01). Of a program in the terminal, the lines of its output.
    /// </summary>
    ReplySpoken,

    /// <summary>A piece of a reply arrived while the user types: two bells and no words, which wait for the finished reply.</summary>
    ReplyWhileTyping,

    /// <summary>What a window that only reads shows went out of date; it stays still.</summary>
    ChangedOnDisk,

    /// <summary>Another axKit window handed something here.</summary>
    HandedOver,

    /// <summary>The program is ready.</summary>
    Ready,

    /// <summary>A reply began.</summary>
    Responding,

    /// <summary>The program works; the sound lasts as long.</summary>
    Working,

    /// <summary>The turn or the command is over.</summary>
    TurnDone,

    /// <summary>A workflow's run started.</summary>
    RunStarted,

    /// <summary>A step of a run is done: told only where <see cref="SettingId.WorkflowStepSays"/> says so (the kind is the assistant's).</summary>
    RunStep,

    /// <summary>A workflow's run came to its end. One that failed is <see cref="Failed"/>.</summary>
    RunEnded,

    /// <summary>The program ended or crashed.</summary>
    ProgramEnded,

    // ---- Something asks the user ----

    /// <summary>A program asks a question, a permission or an approval: its arrival, once.</summary>
    ProgramAsks,

    /// <summary>A question was taken back.</summary>
    QuestionClosed,

    /// <summary>A program or an AI asks to act outside the window.</summary>
    AiAsksToRun,

    /// <summary>Information, or a request to open an app, arrived unasked.</summary>
    NoticeByItself,

    /// <summary>Something is done or asks while the window is behind: the louder call, heard in place of the other sound and never with it.</summary>
    CalledFromBehind,

    // ---- Work behind, and the window itself ----

    /// <summary>The agent started work behind.</summary>
    BackgroundStarted,

    /// <summary>Work behind still runs.</summary>
    BackgroundRunning,

    /// <summary>Work behind finished.</summary>
    BackgroundFinished,

    /// <summary>A program or an AI did something in this window.</summary>
    AiRan,

    /// <summary>An access ended by itself: a vault locked, a permission for a time ran out.</summary>
    LockedItself,

    /// <summary>Something small done without a word; named so that its silence is a decision, and never raised.</summary>
    Upkeep,

    /// <summary>A window opened or was brought up.</summary>
    WindowOpened,
}
