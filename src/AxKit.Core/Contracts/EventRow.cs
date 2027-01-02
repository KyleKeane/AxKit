namespace AxKit.Core.Contracts;

/// <summary>
/// One kind of event, in full. <paramref name="Moves"/>: the event is that the user's place moved, by their own key.
/// <paramref name="ByItself"/>: it may come with no key of the user's just before it; such a kind never moves them.
/// <paramref name="List"/>: whether it is kept in the window's list of notifications.
/// <paramref name="SilencedBy"/>: the setting that turns its sound off, null where it always plays; the event is raised and
/// logged all the same. Which setting it is, is the assistant's, from what each switch of today does.
/// Its sound plays at every one, in a window behind another too (the maintainer, 2027-01-01).
/// </summary>
public sealed record EventRow(
    EventId Id,
    EventGroup Group,
    Sound Sound,
    Spoken Spoken,
    InQueue Queue,
    ProgramHears Program,
    bool Moves = false,
    bool ByItself = false,
    InList List = InList.No,
    SettingId? SilencedBy = null)
{
    /// <summary>
    /// What axKit's own words do to what is being said: those of the user's own key cut it off, those of what may come by
    /// itself wait for it. A start value, which the bench has not proven yet (the assistant's).
    /// </summary>
    public Speech Speech => Spoken is Spoken.No or Spoken.ByScreenReader ? Speech.NoWords : ByItself ? Speech.Waits : Speech.CutsOff;

    /// <summary>The key its announcement ends with as it waits for the user, read from <see cref="KeyTable"/>; null where it never waits.</summary>
    public KeyId? EndsWith => ByItself && Queue is InQueue.Waits or InQueue.WaitsIfItArrived ? KeyId.GoWaiting : null;
}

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

/// <summary>What the words of a kind do to what is being said (docs/axKit/pieces.md, "The event door").</summary>
public enum Speech
{
    /// <summary>axKit says nothing.</summary>
    NoWords,

    /// <summary>They cut it off.</summary>
    CutsOff,

    /// <summary>They come after it.</summary>
    Waits,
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
/// Whether a kind is kept in the window's list of notifications (docs/axKit/pieces.md, "The queue"). A kind that a
/// setting keeps from being told is not kept either.
/// </summary>
public enum InList
{
    /// <summary>It answers the user's own key, or the window shows it in its own place.</summary>
    No,

    /// <summary>Always.</summary>
    Kept,

    /// <summary>When it came by itself, and not as the answer to the user's own key.</summary>
    KeptIfItArrived,

    /// <summary>Always, and never with the words that were announced: it comes as something encrypted locks.</summary>
    KeptInFixedWords,
}

/// <summary>What a row of the list of notifications has for its words.</summary>
public enum ListedAs
{
    /// <summary>There is no row.</summary>
    Nothing,

    /// <summary>The words that were announced.</summary>
    ItsWords,

    /// <summary>A fixed sentence of the kind, with nothing of an item.</summary>
    FixedWords,
}

/// <summary>
/// A row of the list of notifications as it is kept. What it has for words is settled as the notification arrives
/// (<see cref="EventTable.Listed"/>) and never again: announced words that may not be shown are not in it, so that
/// nothing after it, the lock neither, can show them.
/// </summary>
public sealed record ListedRow
{
    internal ListedRow(EventId id, ListedAs shows, string announced)
    {
        Id = id;
        Shows = shows;
        Announced = shows == ListedAs.ItsWords ? announced : null;
    }

    public EventId Id { get; }

    public ListedAs Shows { get; }

    /// <summary>The words that were announced; null where the row has the fixed sentence of its kind.</summary>
    public string? Announced { get; }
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
    Bookmark,
    OnSelected,

    /// <summary>A high glassy tick.</summary>
    NavKey,
    Edge,

    /// <summary>The wooden bonk.</summary>
    Unassigned,
    BookmarkAdded,
    BookmarkRemoved,
    Selected,
    Deselected,
    Success,
    Sent,

    /// <summary>A swoop up and a held note, chosen by ear on 2026-12-20. Every sound of a charge is one of today's (AxKit.Forms/Sounds.cs).</summary>
    Charged,

    /// <summary>One swoop down.</summary>
    ChargeLost,

    /// <summary>A low note, then a swoop away.</summary>
    ChargedSent,

    /// <summary>Three short struck notes going down, G5, D5, G4, chosen by ear on 2026-12-24.</summary>
    ChargedClose,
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

    /// <summary>Composed: the mark of a window, then the app's own figure (<see cref="AppRow.Figure"/>) or the voice of the window's type.</summary>
    WindowMarkAndFigure,
}
