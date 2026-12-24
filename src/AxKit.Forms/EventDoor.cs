using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The door (docs/axKit/events.md EV-5): the one place of axKit that plays a sound. A window or a control never plays
/// a sound for something that happened; it raises the kind of event here, and the kind's sound comes from the one
/// table, <see cref="EventPresenter"/>, so that the same kind sounds the same in every window. Whether the event is
/// raised at all (a switch of the user's, a window that is not in front) is decided where it happens. The door carries
/// the sounds (EV-5.1) and the words (events.md section 9 point 4): every announcement of a window, a notice or a
/// shared control is raised here with its kind (<see cref="Say(EventKind, AxKitForm, string, bool)"/>,
/// <see cref="SayOn"/>) and then said by the window's own speaking, so that the door changes nothing a user hears,
/// but for the one switch it asks: the words of a refusal are not spoken while Options, Say why a command is refused
/// is off in the window that says them (<see cref="AxKitForm.DropsWords"/>), the refused sound playing all the same and
/// the record of what was said keeping them, marked as not spoken. A hotkey window that is not in front, which NVDA
/// would not hear, gives the words of a failure as a Windows notification (<see cref="SayOrNotify"/>).
/// Every event that reaches the door, by its sound or by its words, is noted in the log of events while the user
/// keeps one (<see cref="EventLogger"/>: its time and its kind, never its words); a kind's sound and then its words
/// in the same turn are one event, noted once.
///
/// A kind with one sound is raised by its name alone. Three kinds still have two sounds (EV-3.3): each is raised
/// with its sound named, so that every place not yet decided reads <c>EventSound.</c> in the code and can be found;
/// when the maintainer has decided one by ear, its second sound leaves the table and the name leaves the calls.
/// <c>EventDoorTests</c> reads the sources: no other file plays a sound, every raise names its kind in so many words,
/// a sound is named only for those three kinds, and each sound here goes to the method of its own name.
///
/// The two sounds that last have calls of their own, since they are started, stopped or chosen by number:
/// <see cref="Working"/> and <see cref="BackgroundRunning"/>. UI thread only, as <see cref="Sounds"/> is.
/// </summary>
public static class EventDoor
{
    /// <summary>Raises a kind that has one sound: the sound plays.</summary>
    public static void Raise(EventKind kind)
    {
        var sounds = EventPresenter.SoundsOf(kind);
        if (sounds.Count != 1)
        {
            // A programming fault that EventDoorTests finds before a build is used; a window script fails on the line.
            Log.Error($"Events: {EventPresenter.Id(kind)} was raised by its name alone and has {sounds.Count} sounds");
        }

        Note(kind);
        if (sounds.Count > 0)
        {
            Play(sounds[0]);
        }
    }

    /// <summary>Raises one of the kinds that still have two sounds, with the sound this place plays.</summary>
    public static void Raise(EventKind kind, EventSound undecided)
    {
        if (EventPresenter.SoundsOf(kind).Count < 2 || !EventPresenter.Allows(kind, undecided) || EventPresenter.IsComposed(kind))
        {
            Log.Error($"Events: {EventPresenter.Id(kind)} was raised with the sound {undecided}, which the table does not give it as one of two");
        }

        Note(kind);
        Play(undecided);
    }

    // ---- the words of events (EV-5.3; events.md section 9 point 4) ----

    /// <summary>
    /// The words of an event, said by a window: the kind is noted, and the words go to the window's own speaking, which
    /// joins them, holds them until the window is in front and drops them while it is put away (AX-7.3).
    /// No sound: a kind's sound is raised by its own call, in its own place, so that the door changes neither the order
    /// nor the timing of what is heard. The window's <c>Announce</c> calls it; an announcement that names no kind
    /// is raised as <see cref="EventKind.Said"/>.
    /// </summary>
    public static bool Say(EventKind kind, AxKitForm window, string words, bool interrupt)
    {
        Note(kind);
        if (window.DropsWords(kind))
        {
            NotSpoken(words, interrupt);
            return false;
        }

        return window.Speak(words, interrupt);
    }

    /// <summary>Words of an event said ahead of what follows ("Claude ran Word wrap", MC-7.5): noted, and held by the window to be joined to the next words.</summary>
    public static void SayAhead(EventKind kind, AxKitForm window, string words)
    {
        Note(kind);
        if (window.DropsWords(kind))
        {
            NotSpoken(words, interrupt: false);
            return;
        }

        window.SpeakAhead(words);
    }

    /// <summary>The words of an event said at once on a control, as one notification: a check box's new state, a notice's own words, the transcript's.</summary>
    public static bool SayOn(EventKind kind, Control control, string words, bool interrupt)
    {
        Note(kind);
        if (control.FindForm() is AxKitForm window && window.DropsWords(kind))
        {
            NotSpoken(words, interrupt);
            return false;
        }

        return Give(control, words, interrupt);
    }

    /// <summary>
    /// The words of an event of a hotkey window, which the user may be anywhere to hear (docs/axKit/SPEC.md AX-7.3e; the
    /// maintainer's decisions of 2026-12-21): a window in front, shown with the focus in it, says them as
    /// <see cref="Say(EventKind, AxKitForm, string, bool)"/> does, interrupting; a window that is not in front, which
    /// NVDA would not hear (it drops a notification of a program not in front), gives them as a Windows notification
    /// (<see cref="BackgroundNotice"/>), which NVDA reads, recorded in what the window said after
    /// <see cref="Announcer.NotifiedMark"/>. The kind's sound is raised by its own call before this one, as for every
    /// word path. For a failure in words alone, the decision's second form: a success is its sound alone. Only a fixed
    /// sentence of the window's, never a text the user had in hand or anything of a sensitive window: the notification
    /// stays in Windows' notification centre. Used by axTemplate's Replace at once, axHelp's screenshot that could not
    /// be taken and its refusal of a sensitive window, a conversation of axHelp's or axStart's Add a task that did not
    /// start, and AI help's working folder that could not be made (the maintainer's decision of 2026-12-21, "Yes, all
    /// four the same way"). <c>NotifiedWordsTests</c> holds every caller to its fixed sentences.
    /// </summary>
    public static void SayOrNotify(EventKind kind, HotkeyForm window, string words) => SayOrNotify(kind, window, words, words);

    /// <summary>
    /// As <see cref="SayOrNotify(EventKind, HotkeyForm, string)"/>, with words for a window in front that a notification
    /// must not hold: <paramref name="words"/> said by the window in front, <paramref name="notified"/> in the
    /// notification and in the record from behind (axHelp's refusal names the sensitive app in its window, and its
    /// notification, which Windows keeps with its time, names none).
    /// </summary>
    public static void SayOrNotify(EventKind kind, HotkeyForm window, string words, string notified)
    {
        if (window.Visible && window.ContainsFocus)
        {
            Say(kind, window, words, interrupt: true);
            return;
        }

        Note(kind);
        if (window.DropsWords(kind))
        {
            NotSpoken(notified, interrupt: true);
            return;
        }

        Announcer.Notified(notified);
        BackgroundNotice.Show(window, notified);
    }

    /// <summary>
    /// The words of a refusal while the user turned off Options, Say why a command is refused, in the window that says
    /// them (<see cref="AxKitForm.DropsWords"/>; docs/axKit/SPEC.md AX-7.3c, the maintainer's rule of 2026-12-21): not
    /// spoken, the refused sound, raised by its own call, playing alone. The switch is about what is spoken: the record
    /// of what the window said (the automation channel's, axKit Tools' answer of a run and <c>axkit_window_said</c>)
    /// still gets them, marked as not spoken (<see cref="Announcer.NotSpoken"/>), so that a command run for a tool or a
    /// script still has its reason. The one place that asks the switch: no window's own code asks it.
    /// </summary>
    private static void NotSpoken(string words, bool interrupt) => Announcer.NotSpoken(words, interrupt);

    /// <summary>
    /// Words already raised at the door by <see cref="Say(EventKind, AxKitForm, string, bool)"/>, said now: the window's
    /// joined sentence, what waited for its activation. The window base and the notice alone call it (<c>EventDoorTests</c>).
    /// </summary>
    internal static bool Speak(Control control, string words, bool interrupt) => Give(control, words, interrupt);

    /// <summary>
    /// The one place words reach the screen reader (<see cref="Announcer"/>): the window that holds
    /// <paramref name="control"/> notes them with the moment they went (<see cref="AxKitForm.NoteSaid"/>), so that what
    /// an Enter held in a text cut off can be said again once the key is let go (<see cref="AnswerKeys.RepeatTaken"/>).
    /// </summary>
    private static bool Give(Control control, string words, bool interrupt)
    {
        var given = Announcer.Raise(control, words, interrupt);
        if (control.IsHandleCreated)
        {
            (control.FindForm() as AxKitForm)?.NoteSaid(words);
        }

        return given;
    }

    /// <summary>
    /// Each kind raised at the door, as it is raised: the automation channel alone listens, in a test run, so that the
    /// inventory run's crawl knows the kind of event an action led to (docs/axKit/workflow-graph.md WG-2.1).
    /// </summary>
    internal static event Action<EventKind>? Noted;

    /// <summary>The kind last noted, and in which turn: the same kind again in the same turn (its sound and its words, a burst of lines in one batch) is the same event.</summary>
    private static EventKind _notedKind;

    private static long _notedTurn = -1;

    /// <summary>
    /// How many refusals (<see cref="EventKind.Refused"/>, by sound or by words) this thread has raised: the control
    /// area reads it around the choice of a charged answer, whose sound plays only when the choice refused nothing
    /// (<see cref="ControlArea.ChargedSending"/>).
    /// </summary>
    internal static long Refusals { get; private set; }

    /// <summary>Notes the event in the log of events (<see cref="EventLogger"/>, which writes nothing while it is off), once for a kind in a turn.</summary>
    private static void Note(EventKind kind)
    {
        if (kind == EventKind.Refused)
        {
            Refusals++;
        }

        // Every kind raised, before the log's own once-a-turn rule: the automation channel's events, for the graph's edges.
        Noted?.Invoke(kind);
        if (_counting && _notedTurn == _turn && _notedKind == kind)
        {
            return;
        }

        _notedKind = kind;
        _notedTurn = _turn;
        EventLogger.Note(kind);
    }

    /// <summary>The program began or stopped working (<see cref="EventKind.Working"/>): the working music starts or stops.</summary>
    public static void Working(bool on)
    {
        if (on)
        {
            Note(EventKind.Working);
            Sounds.StartMusic();
        }
        else
        {
            Sounds.StopMusic();
        }
    }

    /// <summary>Work still runs in the background (<see cref="EventKind.BackgroundRunning"/>): one chord of the recurring sound, by chord and by the number of things running.</summary>
    public static void BackgroundRunning(int chord, int things)
    {
        Note(EventKind.BackgroundRunning);
        Sounds.BackgroundChord(chord, things);
    }

    /// <summary>The turn is over (<see cref="EventKind.TurnDone"/>) in a window that is put away and whose one switch says its end is still heard: the sound through the mute.</summary>
    public static void TurnDoneThroughMute()
    {
        Note(EventKind.TurnDone);
        Sounds.DoneWhileMuted();
    }

    /// <summary>
    /// A window of <paramref name="app"/> opened (<see cref="EventKind.WindowOpened"/>, docs/axKit/SPEC.md AX-7.11a):
    /// the one sound of the parts <see cref="EventPresenter.PartsOf"/> gives for <paramref name="type"/>, the mark and
    /// the app's own figure (<c>AxKit.Core/Audio/WindowSounds.FigureOf</c>), or the voice of the window's type for an
    /// app without one, the mark alone for a window of none of the types. Raised as early as the opening is known (at
    /// a start, before the window is made: <see cref="AppHost"/>; at a hotkey or a hand-over, before anything else of
    /// the showing), and only where the switch is on, which the caller reads. Not a sound of a moment: an entry sound
    /// of the same turn still plays, after it. Nothing while the sounds are muted (<see cref="Muted"/>), unless
    /// <paramref name="throughMute"/>: a window put away that a second start's hand-over brings up again. With
    /// <paramref name="markPlayed"/> the mark is left out: the window that started this process played it at once
    /// (<c>WindowOpening.MarkPlayedVariable</c>), and the figure or the voice is heard alone.
    /// </summary>
    public static void WindowOpened(string? app, WindowType? type, bool throughMute = false, bool markPlayed = false)
    {
        Note(EventKind.WindowOpened);
        Sounds.WindowOpened(app, type, throughMute, markPlayed);
    }

    /// <summary>
    /// Whether this process played the sound of its window opening at its start (<see cref="AppHost"/>), before its
    /// window existed, and no showing has taken it since: the first showing of a hotkey window takes it
    /// (<see cref="TakeOpeningAtStart"/>), so that the opening is heard once.
    /// </summary>
    private static bool _openingAtStart;

    /// <summary>The sound of a window opening at a process's start: <see cref="WindowOpened"/>, kept for the first showing to take.</summary>
    internal static void WindowOpenedAtStart(string app, WindowType? type, bool markPlayed = false)
    {
        _openingAtStart = true;
        WindowOpened(app, type, markPlayed: markPlayed);
    }

    /// <summary>True once, at the first showing after the start played the window's opening: that showing plays nothing more.</summary>
    internal static bool TakeOpeningAtStart()
    {
        var taken = _openingAtStart;
        _openingAtStart = false;
        return taken;
    }

    /// <summary>No sound at all while set: the process's one window is put away (<see cref="Sounds.Muted"/>).</summary>
    public static bool Muted
    {
        get => Sounds.Muted;
        set => Sounds.Muted = value;
    }

    // ---- turns (AX-7.11): which sounds came of one and the same key press or arrival ----

    /// <summary>The turn of the window's thread now: one for each message it takes off its queue (a key, a timer's tick, a posted call).</summary>
    private static long _turn;

    /// <summary>The turn in which a sound of a moment last played; the ticks of arriving lines and the entry sounds themselves do not count.</summary>
    private static long _momentTurn = -1;

    private static bool _counting;

    private sealed class TurnCounter : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            _turn++;
            return false;
        }
    }

    /// <summary>Starts counting the turns of this thread, once; every window calls it as it is made.</summary>
    public static void CountTurns()
    {
        if (!_counting)
        {
            _counting = true;
            Application.AddMessageFilter(new TurnCounter());
        }
    }

    /// <summary>The turn now, for a caller that asks <see cref="SoundedIn"/> about it later.</summary>
    public static long Turn => _turn;

    /// <summary>
    /// Whether a sound of something that happened played in that turn: an entry sound asked for in the same turn
    /// then stays silent (<see cref="AxKitForm.SoundOnEntry"/>, AX-7.11), so that a refusal, a notice that opened by
    /// itself or a program's question is heard alone, and never cut off by the sound of the focus arriving where
    /// that same key or arrival sent it. Exact, and no matter of time: two keys pressed one right after the other
    /// are two turns (a rule of "within 150 ms" would silence the second key's entry).
    /// </summary>
    public static bool SoundedIn(long turn) => _momentTurn == turn;

    /// <summary>The sound by its name: each goes to the method of <see cref="Sounds"/> of the same name.</summary>
    private static void Play(EventSound sound)
    {
        if (sound is not (EventSound.Click or EventSound.Tool or EventSound.FormOpen or EventSound.ListOpen or EventSound.FieldOpen or EventSound.TextOpen))
        {
            _momentTurn = _turn;
        }

        switch (sound)
        {
            case EventSound.Click: Sounds.Click(); break;
            case EventSound.Tool: Sounds.Tool(); break;
            case EventSound.Edge: Sounds.Edge(); break;
            case EventSound.Heading: Sounds.Heading(); break;
            case EventSound.Favorite: Sounds.Favorite(); break;
            case EventSound.FavoriteAdded: Sounds.FavoriteAdded(); break;
            case EventSound.FavoriteRemoved: Sounds.FavoriteRemoved(); break;
            case EventSound.Selected: Sounds.Selected(); break;
            case EventSound.Deselected: Sounds.Deselected(); break;
            case EventSound.OnSelected: Sounds.OnSelected(); break;
            case EventSound.NavKey: Sounds.NavKey(); break;
            case EventSound.Nothing: Sounds.Nothing(); break;
            case EventSound.Unassigned: Sounds.Unassigned(); break;
            case EventSound.Recall: Sounds.Recall(); break;
            case EventSound.FormOpen: Sounds.FormOpen(); break;
            case EventSound.ListOpen: Sounds.ListOpen(); break;
            case EventSound.FieldOpen: Sounds.FieldOpen(); break;
            case EventSound.TextOpen: Sounds.TextOpen(); break;
            case EventSound.Ready: Sounds.Ready(); break;
            case EventSound.Sent: Sounds.Sent(); break;
            case EventSound.Charged: Sounds.Charged(); break;
            case EventSound.ChargeLost: Sounds.ChargeLost(); break;
            case EventSound.ChargedSent: Sounds.ChargedSent(); break;
            case EventSound.ChargedClose: Sounds.ChargedClose(); break;
            case EventSound.Responding: Sounds.Responding(); break;
            case EventSound.ReplyBells: Sounds.ReplyBells(); break;
            case EventSound.Done: Sounds.Done(); break;
            case EventSound.Success: Sounds.Success(); break;
            case EventSound.Question: Sounds.Question(); break;
            case EventSound.Notice: Sounds.Notice(); break;
            case EventSound.Offer: Sounds.Offer(); break;
            case EventSound.Alert: Sounds.Alert(); break;
            case EventSound.BackgroundStart: Sounds.BackgroundStart(); break;
            case EventSound.BackgroundFinish: Sounds.BackgroundFinish(); break;
            case EventSound.AutomationSoon: Sounds.AutomationSoon(); break;
            default:
                // The music and the chords last or take a number: Working and BackgroundRunning are their calls.
                Log.Error($"Events: the sound {sound} is not played by a raise; it has a call of its own");
                break;
        }
    }
}
