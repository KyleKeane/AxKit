using System.Text;

namespace AxKit.Core.Events;

/// <summary>
/// The table behind the door (docs/axKit/events.md EV-5.2): for each kind of event its sound, or none. One kind, one
/// sound, so that the same thing sounds the same in every window; a sound is given to a kind or changed here and
/// nowhere else, and only when the maintainer has chosen it by ear. Three kinds still have two sounds, as the windows
/// played them before the door: a place that raises one of them names which of the two it plays, until
/// the maintainer has decided for each whether it becomes one sound or two kinds (EV-3.3). A window opening is
/// composed: its sounds are the parts of one sound, which the window's type and app choose (<see cref="PartsOf"/>,
/// <see cref="IsComposed"/>). <c>EventKindTests</c>
/// holds the table to docs/axKit/families.json, where each kind's sounds are written for people, in its order.
/// </summary>
public static class EventPresenter
{
    // Before the table below, which is filled from it: static fields are made in the order they are written.
    private static readonly IReadOnlyList<EventSound> None = [];

    /// <summary>The sounds of each kind, by the kind's number: made once, so that asking allocates nothing (the tick of an arriving line asks for every line).</summary>
    private static readonly IReadOnlyList<EventSound>[] Table = MakeTable();

    /// <summary>The sounds of a kind: none, one, two for the three kinds not yet decided, or every part a composed kind can have.</summary>
    public static IReadOnlyList<EventSound> SoundsOf(EventKind kind) =>
        (int)kind >= 0 && (int)kind < Table.Length ? Table[(int)kind] : None;

    /// <summary>Whether the kind has this sound.</summary>
    public static bool Allows(EventKind kind, EventSound sound)
    {
        var sounds = SoundsOf(kind);
        for (var i = 0; i < sounds.Count; i++)
        {
            if (sounds[i] == sound)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The kinds are numbered from 0 in the order they are written (<c>EventKindTests</c> holds it), so a kind's number is its place in the table.</summary>
    private static IReadOnlyList<EventSound>[] MakeTable()
    {
        var kinds = Enum.GetValues<EventKind>();
        var table = new IReadOnlyList<EventSound>[kinds.Length];
        foreach (var kind in kinds)
        {
            table[(int)kind] = Given(kind);
        }

        return table;
    }

    /// <summary>The table as it is written: read here, changed here.</summary>
    private static IReadOnlyList<EventSound> Given(EventKind kind) => kind switch
    {
        // What came of your own command.
        EventKind.LandedOnHeading => [EventSound.Heading],
        EventKind.LandedOnFavorite => [EventSound.Favorite],
        EventKind.FavoriteAdded => [EventSound.FavoriteAdded],
        EventKind.FavoriteRemoved => [EventSound.FavoriteRemoved],
        EventKind.LandedOnSelected => [EventSound.OnSelected],
        EventKind.RowSelected => [EventSound.Selected],
        EventKind.RowDeselected => [EventSound.Deselected],
        EventKind.Taken => [EventSound.NavKey],
        EventKind.NothingFound => [EventSound.Nothing, EventSound.Edge],
        EventKind.Edge => [EventSound.Edge],
        EventKind.NoCommand => [EventSound.Unassigned, EventSound.Edge],
        EventKind.Refused => [EventSound.Edge],
        // The wooden bonk of a key with no command in navigation mode, the maintainer's choice of 2026-12-19, heard beside
        // the edge sound ("bonk noises to interrupt me from thinking i am typing").
        EventKind.QuestionReadAgain => [EventSound.Unassigned],
        // The work of the user's own command succeeded where no window shows it (Replace at once): the maintainer's pick
        // by ear of 2026-12-21 from five candidates played with their names, "swoop and bell".
        EventKind.Succeeded => [EventSound.Success],
        EventKind.Sent => [EventSound.Sent],
        // The charged answer of a question that arrived by itself (AX-6.4), each sound the maintainer's pick by ear of
        // 2026-12-20.
        EventKind.AnswerCharged => [EventSound.Charged],
        EventKind.ChargeLost => [EventSound.ChargeLost],
        EventKind.ChargedAnswerSent => [EventSound.ChargedSent],
        // ChargedLeave, the second Escape (the maintainer's ask of 2026-12-24, "a different closing noise since it is not a
        // send"): three struck notes down, his pick by ear of the same day.
        EventKind.ChargedLeave => [EventSound.ChargedClose],
        EventKind.Recalled => [EventSound.Recall],
        EventKind.FormEntered => [EventSound.FormOpen],
        EventKind.ListEntered => [EventSound.ListOpen],
        EventKind.FieldEntered => [EventSound.FieldOpen],
        EventKind.TextEntered => [EventSound.TextOpen],
        EventKind.Failed => [EventSound.Notice],
        // The key whose work is not built yet (axStart AS-4.4): a recorded voice that says what it will do, the
        // maintainer's ask of 2026-12-20 ("can you just play a synthesized speech wav file on those keypresses?").
        EventKind.AutomationSoon => [EventSound.AutomationSoon],

        // Something arrived.
        EventKind.Line => [EventSound.Click],
        EventKind.ToolCall => [EventSound.Tool],
        // A piece of Claude's reply while a message is typed (axChatCloud FR-7.3c), the maintainer's pick by ear of
        // 2026-12-21 from six candidates played with their names: "i liked the first one you played".
        EventKind.ReplyWhileTyping => [EventSound.ReplyBells],

        // Where the program stands.
        EventKind.Ready => [EventSound.Ready],
        EventKind.Responding => [EventSound.Responding],
        EventKind.Working => [EventSound.Music],
        EventKind.TurnDone => [EventSound.Done],

        // Something asks you.
        EventKind.ProgramAsks => [EventSound.Notice, EventSound.Question],
        EventKind.AiAsksToRun => [EventSound.Offer],
        EventKind.NoticeByItself => [EventSound.Notice],
        EventKind.CalledFromBehind => [EventSound.Alert],

        // Work that goes on behind.
        EventKind.BackgroundStarted => [EventSound.BackgroundStart],
        EventKind.BackgroundRunning => [EventSound.BackgroundChord],
        EventKind.BackgroundFinished => [EventSound.BackgroundFinish],
        EventKind.AiRan => [EventSound.Notice],

        // The window itself. A window opening has one sound made of parts, the mark and then the app's own figure or the
        // voice of the window's type, which the type it carries chooses (PartsOf): every part it can have, in the order
        // of the table below, the app's figure last.
        EventKind.WindowOpened => [WindowMark, .. Enum.GetValues<WindowType>().Select(Voice), EventSound.AppFigure],
        EventKind.BroughtUp => [EventSound.Recall],

        // Every other kind is silent: words alone, or nothing at all.
        _ => None,
    };

    // ---- the sound of a window opening (docs/axKit/SPEC.md AX-7.11a), chosen by the maintainer's ear on 2026-12-20 ----

    /// <summary>The mark: the first part of every window's opening, whatever its type, which says that a window opens.</summary>
    private const EventSound WindowMark = EventSound.WindowMark;

    /// <summary>
    /// The second part, one line per type of window: the voice that says which type opened, for a window whose app has
    /// no figure of its own (<see cref="EventSound.AppFigure"/>, which takes its place). Its samples are
    /// <c>AxKit.Core/Audio/WindowSounds</c>'.
    /// </summary>
    private static EventSound Voice(WindowType type) => type switch
    {
        WindowType.Editor => EventSound.EditorVoice,
        WindowType.Conversation => EventSound.ConversationVoice,
        WindowType.Navigator => EventSound.NavigatorVoice,
        WindowType.Hotkey => EventSound.HotkeyVoice,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "a window type without its voice"),
    };

    /// <summary>The parts of each type's sound, by the type's number, and the mark alone last: made once.</summary>
    private static readonly IReadOnlyList<EventSound>[] Parts =
        [.. Enum.GetValues<WindowType>().Select(type => (IReadOnlyList<EventSound>)[WindowMark, Voice(type)]), [WindowMark]];

    /// <summary>The parts of a window of a type whose app has its own figure: the mark, then the figure.</summary>
    private static readonly IReadOnlyList<EventSound> WithFigure = [WindowMark, EventSound.AppFigure];

    /// <summary>
    /// The parts of the one sound of <see cref="EventKind.WindowOpened"/> for a window of <paramref name="type"/>, in
    /// the order they are heard: the mark, then the app's own figure when <paramref name="appFigure"/> says its app has
    /// one (<c>AxKit.Core/Audio/WindowSounds.FigureOf</c>), else the type's voice; the mark alone for a window of none
    /// of the types. The door plays them joined (<c>EventDoor.WindowOpened</c>).
    /// </summary>
    public static IReadOnlyList<EventSound> PartsOf(WindowType? type, bool appFigure = false) =>
        type is { } known && (int)known >= 0 && (int)known < Parts.Length - 1
            ? appFigure ? WithFigure : Parts[(int)known]
            : Parts[^1];

    /// <summary>
    /// The kinds whose sounds are the parts of one sound, chosen by the value the kind carries, never two sounds left
    /// open (EV-3.3): <see cref="EventKind.WindowOpened"/> alone.
    /// </summary>
    public static bool IsComposed(EventKind kind) => kind == EventKind.WindowOpened;

    /// <summary>
    /// The kind's id as docs/axKit/families.json writes it: its name in small letters, a hyphen before each capital
    /// after the first ("landed-on-heading").
    /// </summary>
    public static string Id(EventKind kind)
    {
        var name = kind.ToString();
        var id = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]))
            {
                id.Append('-');
            }

            id.Append(char.ToLowerInvariant(name[i]));
        }

        return id.ToString();
    }

    /// <summary>The kind an id of the file names; null for a word that is no kind.</summary>
    public static EventKind? Of(string id)
    {
        foreach (var kind in Enum.GetValues<EventKind>())
        {
            if (Id(kind) == id)
            {
                return kind;
            }
        }

        return null;
    }
}
