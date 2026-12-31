namespace AxKit.Core.Events;

/// <summary>
/// The kinds of event of axKit (docs/axKit/events.md EV-3): everything that reaches the user is one of these. The list
/// is closed and is docs/axKit/families.json's, "events", in its order and its six classes; that file says for each
/// kind when it happens, what starts it and its words, and <c>EventKindTests</c> holds this list and the file to each
/// other both ways. A new kind is added in both on purpose, with its sound or none (<see cref="EventPresenter"/>),
/// never invented where it is raised. A kind's id in the file is its name here in small letters with hyphens
/// (<see cref="EventPresenter.Id"/>).
/// </summary>
public enum EventKind
{
    // ---- What came of your own command ----

    /// <summary>A character typed into a field.</summary>
    Typed,

    /// <summary>The key or command moved you, and there is something there.</summary>
    Landed,

    /// <summary>The move landed on a heading of a text or a section row of a list.</summary>
    LandedOnHeading,

    /// <summary>The move landed on a row that is one of your favorites (axFile's folder list).</summary>
    LandedOnFavorite,

    /// <summary>The move landed on a row that is selected (the lists where rows are selected, AX-8.16).</summary>
    LandedOnSelected,

    /// <summary>In a text's navigation mode, a letter was taken as a command that has somewhere to go.</summary>
    Taken,

    /// <summary>The command ran and there is nothing of that kind to go to.</summary>
    NothingFound,

    /// <summary>Nothing further that way: the first or last entry, the first or last row of a text, the top level, the end of the history.</summary>
    Edge,

    /// <summary>The key has no command where you are.</summary>
    NoCommand,

    /// <summary>The change asked for is not allowed here and nothing changed.</summary>
    Refused,

    /// <summary>The command needs a way of reaching the program underneath that this window is not on (axChatCloud: a slash command Claude Code has only in its interactive mode); nothing was sent.</summary>
    NotWithSource,

    /// <summary>A command that only tells something said it.</summary>
    Said,

    /// <summary>The question the program asks was read again: a character typed in its answers, or the read-again key.</summary>
    QuestionReadAgain,

    /// <summary>A setting or a state of the window changed.</summary>
    Changed,

    /// <summary>Your command made a favorite of something.</summary>
    FavoriteAdded,

    /// <summary>Your command took something out of the favorites.</summary>
    FavoriteRemoved,

    /// <summary>Your command selected a row, or several (AX-8.16).</summary>
    RowSelected,

    /// <summary>Your command deselected a row, or several (AX-8.16).</summary>
    RowDeselected,

    /// <summary>The command did its work at once.</summary>
    Done,

    /// <summary>The work of your own command succeeded where no window of axKit shows it (Replace at once in axTemplate: the text is in the program you are in); its sound, a swoop and a small bell, chosen by ear on 2026-12-21.</summary>
    Succeeded,

    /// <summary>Your message, command or answer went out to the program underneath.</summary>
    Sent,

    /// <summary>The first Enter in the list of a question that arrived by itself: the answer is charged, and nothing is answered yet; or the first Escape there: leaving is charged, and nothing is left yet (AX-6.4).</summary>
    AnswerCharged,

    /// <summary>The charged answer or leaving was lost: another key in the list, the focus gone from it, the question shown again or replaced.</summary>
    ChargeLost,

    /// <summary>The second Enter sent the charged answer.</summary>
    ChargedAnswerSent,

    /// <summary>The second Escape left the list of a question that arrived by itself, as one Escape did before (cancelled, declined, back); or Shift+Escape left it at once. Three struck notes down, the maintainer's pick by ear of 2026-12-24.</summary>
    ChargedLeave,

    /// <summary>An earlier command came back into the field from the history.</summary>
    Recalled,

    /// <summary>The command asks before it acts.</summary>
    Asked,

    /// <summary>Something opened at your command.</summary>
    Opened,

    /// <summary>A form opened in the window at your command: several things asked for one action (AX-7.11).</summary>
    FormEntered,

    /// <summary>A list to choose one of opened in the window at your command (AX-7.11).</summary>
    ListEntered,

    /// <summary>One field to type in opened at your command: a name, a search, a rename in place (AX-7.11).</summary>
    FieldEntered,

    /// <summary>A text to read opened in the window at your command: a help text, a question's words, an error (AX-7.11).</summary>
    TextEntered,

    /// <summary>The command started work that takes time.</summary>
    Busy,

    /// <summary>The command could not do it.</summary>
    Failed,

    /// <summary>You said no, pressed Escape, or the thing was called off.</summary>
    Cancelled,

    /// <summary>Ctrl+Shift+Slash, the key of running an automation from anywhere, whose work is not built yet: a recorded voice says so (axOpen AS-4.4).</summary>
    AutomationSoon,

    // ---- Something arrived ----

    /// <summary>A line of output arrived from the program.</summary>
    Line,

    /// <summary>Claude called a tool.</summary>
    ToolCall,

    /// <summary>Lines of a reply or of a command's output became final and are spoken.</summary>
    ReplySpoken,

    /// <summary>A piece of Claude's reply arrived while a message was being typed, when every key cuts the speech: two bells, so that it is heard to wait (axChatCloud FR-7.3c).</summary>
    ReplyWhileTyping,

    /// <summary>The program announced something of its own.</summary>
    ProgramSaid,

    /// <summary>The status bar or the title followed the program.</summary>
    StatusChanged,

    /// <summary>Something was copied in any program while axClipboard keeps the history.</summary>
    ClipboardEntry,

    /// <summary>Another program changed the file or the folder the window shows.</summary>
    ChangedOnDisk,

    /// <summary>Another axKit window handed something to this one.</summary>
    HandedOver,

    // ---- Where the program stands ----

    /// <summary>The program is ready for your first message or command of this run.</summary>
    Ready,

    /// <summary>Claude began its reply.</summary>
    Responding,

    /// <summary>The program is working; its sound lasts while it does (<c>EventDoor.Working</c>).</summary>
    Working,

    /// <summary>The program began a turn by itself.</summary>
    TurnSelfStarted,

    /// <summary>The turn is over.</summary>
    TurnDone,

    /// <summary>The next file of the queue started playing.</summary>
    NextTrack,

    /// <summary>The program underneath ended or crashed.</summary>
    ProgramEnded,

    // ---- Something asks you ----

    /// <summary>The program asks a question or a permission.</summary>
    ProgramAsks,

    /// <summary>The program took its question back by itself.</summary>
    QuestionClosed,

    /// <summary>An AI assistant asks to run a command of this window that acts outside the window.</summary>
    AiAsksToRun,

    /// <summary>A notice opened that no command of yours asked for.</summary>
    NoticeByItself,

    /// <summary>A notice that comes some time after your command, when its work is finished.</summary>
    LateNotice,

    /// <summary>The program is done or asks while its window is not in front.</summary>
    CalledFromBehind,

    // ---- Work that goes on behind ----

    /// <summary>Claude started work in the background.</summary>
    BackgroundStarted,

    /// <summary>Work is still running in the background; its sound is a chord by number (<c>EventDoor.BackgroundRunning</c>).</summary>
    BackgroundRunning,

    /// <summary>Work in the background finished.</summary>
    BackgroundFinished,

    /// <summary>Work of axKit's own that you started a while ago ended.</summary>
    JobFinished,

    /// <summary>An AI assistant ran a command of this window or added a task.</summary>
    AiRan,

    /// <summary>axPass locked the database by itself.</summary>
    LockedItself,

    /// <summary>axKit did something small without a word; named so that its silence is a decision, and never raised (EV-5.6).</summary>
    Upkeep,

    // ---- The window itself ----

    /// <summary>A window opened, or a hotkey or another start brought one up from out of sight; it carries the window's type (<see cref="WindowType"/>).</summary>
    WindowOpened,

    /// <summary>A hotkey brought the window back while its field still held unsent text.</summary>
    BroughtUp,

    /// <summary>The window had something to tell at its start.</summary>
    StartNote,
}

/// <summary>
/// The sounds of axKit by name: the ids of docs/axKit/families.json, "sounds", each one sound of
/// <c>AxKit.Forms/Sounds</c>. A sound is made or changed there, by the maintainer's ear; which kind of event has
/// which is <see cref="EventPresenter"/>'s.
/// </summary>
public enum EventSound
{
    Click,
    Tool,
    Edge,
    Heading,

    /// <summary>The three sounds of the favorites, chosen by ear on 2026-12-19: one bright bell on a favorite's row, two going up for one added, the same two going down for one taken out.</summary>
    Favorite,
    FavoriteAdded,
    FavoriteRemoved,

    /// <summary>The three sounds of the selection, chosen by ear on 2026-12-19: two small clicks going up for a row selected, the same going down for one deselected, one small click on a selected row.</summary>
    Selected,
    Deselected,
    OnSelected,
    NavKey,
    Nothing,
    Unassigned,
    Recall,

    /// <summary>The four sounds of a way of working starting (AX-7.11): bell pings, a run of beeps up and then the kind going down.</summary>
    FormOpen,
    ListOpen,
    FieldOpen,
    TextOpen,
    Ready,
    Sent,

    /// <summary>The three sounds of a charged answer (AX-6.4), chosen by ear on 2026-12-20: a swoop up and a held note for the first Enter, a swoop down for the charge lost, the sent note and a swoop away for the second Enter.</summary>
    Charged,
    ChargeLost,
    ChargedSent,

    /// <summary>Three short struck notes falling, G5, D5, G4, chosen by ear on 2026-12-24 from three candidates ("close, three struck notes down"): the second Escape, or Shift+Escape, left the list of a question that arrived by itself (EventKind.ChargedLeave).</summary>
    ChargedClose,
    Responding,

    /// <summary>Two small bells rising, chosen by ear on 2026-12-21: a piece of Claude's reply arrived while a message is being typed (axChatCloud FR-7.3c).</summary>
    ReplyBells,
    Done,

    /// <summary>A short swoop down and a small bell, chosen by ear on 2026-12-21 from five candidates: "swoop and bell" (EventKind.Succeeded).</summary>
    Success,
    Question,
    Notice,
    Offer,
    Alert,

    /// <summary>The working music, which lasts: started and stopped, never played once.</summary>
    Music,
    BackgroundStart,
    BackgroundFinish,

    /// <summary>A chord of the recurring sound of background work, by chord and number of things.</summary>
    BackgroundChord,

    /// <summary>
    /// The parts of the one sound of a window opening (<see cref="EventKind.WindowOpened"/>), chosen by ear on
    /// 2026-12-20: the mark, the same for every window, then the app's own figure, or the voice of the window's type
    /// for a window whose app has none. Never played alone: the door plays them joined (<c>EventDoor.WindowOpened</c>),
    /// as <see cref="EventPresenter.PartsOf"/> gives them for a type, and the samples are
    /// <c>AxKit.Core/Audio/WindowSounds</c>'.
    /// </summary>
    WindowMark,
    EditorVoice,
    ConversationVoice,
    NavigatorVoice,
    HotkeyVoice,

    /// <summary>The app's own figure in place of its type's voice: one per app, <c>AxKit.Core/Audio/WindowSounds.Figures</c>.</summary>
    AppFigure,

    /// <summary>
    /// The recorded voice of the key whose work is not built yet (axOpen AS-4.4), asked for by the maintainer on
    /// 2026-12-20: Windows' own speech saying "This will soon run an automation", made once by tools\spoken-sound.ps1 and
    /// carried in the program (<c>AxKit.Core/Audio/SpokenSounds</c>). Its pair of adding a task went when that key's work
    /// was built (axList TK-10).
    /// </summary>
    AutomationSoon,
}
