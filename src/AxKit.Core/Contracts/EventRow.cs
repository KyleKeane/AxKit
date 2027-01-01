namespace AxKit.Core.Contracts;

/// <summary>
/// One kind of event, in full. <paramref name="Moves"/>: the event is that the user's place moved, by their own key.
/// <paramref name="ByItself"/>: it may come with no key of the user's just before it; such a kind never moves them.
/// </summary>
public sealed record EventRow(
    EventId Id,
    EventGroup Group,
    Sound Sound,
    Spoken Spoken,
    InQueue Queue,
    ProgramHears Program,
    bool Moves = false,
    bool ByItself = false);

/// <summary>The four groups of the approved table.</summary>
public enum EventGroup
{
    /// <summary>What came of the user's own command.</summary>
    OwnCommand,

    /// <summary>Something arrived, and where the program stands.</summary>
    Arrived,

    /// <summary>Something asks the user.</summary>
    Asks,

    /// <summary>Work behind, and the window itself.</summary>
    BehindAndWindow,
}

/// <summary>Whether a kind is said, and by whom.</summary>
public enum Spoken
{
    /// <summary>No words.</summary>
    No,

    /// <summary>The screen reader says what the user landed on; axKit adds nothing.</summary>
    ByScreenReader,

    /// <summary>The line, the row or the dialog's text is heard, from the screen reader or from axKit, as the piece has it.</summary>
    ByEither,

    /// <summary>axKit says it.</summary>
    Yes,

    /// <summary>axKit says it unless the user's setting turns the words off.</summary>
    BySetting,

    /// <summary>axKit says it where there is something to say: a reason at an edge, a question taken back while the user is in it.</summary>
    WhereNeeded,
}

/// <summary>What a kind has to do with the queue of what arrived (docs/axKit/pieces.md, "The queue").</summary>
public enum InQueue
{
    /// <summary>Nothing.</summary>
    No,

    /// <summary>It waits there until the user goes to it.</summary>
    Waits,

    /// <summary>It waits there when it arrived by itself, and not when the user's own command brought it.</summary>
    WaitsIfItArrived,

    /// <summary>It is a step of answering one that waits.</summary>
    AnswersOne,

    /// <summary>It takes one out.</summary>
    TakesOneOut,
}

/// <summary>
/// The most an outside program may ever hear of a kind. In release 6 nothing leaves; the places are kept for after it.
/// For a protected app it is <see cref="Nothing"/> whatever the row says (<see cref="EventTable.HeardByProgram"/>).
/// </summary>
public enum ProgramHears
{
    /// <summary>Nothing, ever.</summary>
    Nothing,

    /// <summary>That it happened, and its sound; never the words.</summary>
    KindAlone,

    /// <summary>What the user's rules name, and the kind alone where the words are kept back.</summary>
    KindAloneIfPrivate,

    /// <summary>What the user's rules name.</summary>
    WhatRulesName,

    /// <summary>What the user's rules name, always with the mark that an AI or a program may have written it.</summary>
    WhatRulesNameMarked,
}

/// <summary>
/// The sounds by name. What each sounds like is made elsewhere; a sound is given to a kind by the maintainer's ear alone.
/// The nine of the pieces are written out in docs/axKit/pieces.md, "The sounds".
/// </summary>
public enum Sound
{
    /// <summary>The kind is silent, by decision.</summary>
    None,

    /// <summary>The kind is to have a sound, and the maintainer's ear has not chosen it yet.</summary>
    NotChosen,

    Heading,
    Favorite,
    OnSelected,
    NavKey,
    Edge,

    /// <summary>The wooden bonk.</summary>
    Unassigned,
    FavoriteAdded,
    FavoriteRemoved,
    Selected,
    Deselected,
    Success,
    Sent,
    ChargeLost,
    ChargedSent,
    Recall,
    Form,
    List,
    ListWithSettings,
    OneLineField,
    LongText,
    ReadOnlyText,
    Button,
    Information,
    Question,

    /// <summary>The trill.</summary>
    Notice,
    Click,
    Tool,
    ReplyBells,

    /// <summary>The double tick: out of date, and F5 reads anew.</summary>
    DoubleTick,
    Ready,
    Responding,

    /// <summary>The music, which lasts.</summary>
    Music,
    Done,
    Offer,
    Alert,
    BackgroundStart,
    BackgroundChord,
    BackgroundFinish,

    /// <summary>Composed: the mark of a window, then the app's own figure or the voice of the window's type. The figures of the apps new in 6, and axHelp's, are not chosen yet.</summary>
    WindowMarkAndFigure,
}
