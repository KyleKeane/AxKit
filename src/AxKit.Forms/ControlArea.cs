using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The control area (D33): the message field's place at the bottom of the window, which holds one control in the
/// field's stead while Claude waits on something: a list (a question's answers, with check boxes when it takes several;
/// /config's settings; a screen's lines and keys) or a one-line field for the user's own words. Every question gets a
/// new control, so the focus lands on a new control and NVDA reads its name, the question, before the item, as it
/// does whenever the focus comes back from the conversation. Enter chooses (in a question that arrived by itself the
/// second Enter, or Shift+Enter or Ctrl+Enter: the last part below) and Escape goes back (there the second Escape, or
/// Shift+Escape); Tab and Shift+Tab
/// move to the conversation, as from the message field (MainForm). A line over the control shows the name on screen.
/// In axChatCloud the name and that line are given only while the focus is in the control (<see cref="NamedWithFocus"/>).
///
/// The keys that answer (docs/axKit/SPEC.md AX-6.4; <see cref="AxKit.Core.KeyHold"/>, where the hold's rule is
/// written once). In a list these are Enter, Escape, Space and everything typed (a letter, a digit, a punctuation
/// mark, with Shift or without); in a field Enter and Escape, since what is typed there only stands in the field
/// until Enter. The keys that only move (the arrows, Page Up and Down, Home, End) are never held. Five things hold
/// for the keys that answer, whoever shows the control:
/// 1. One hold for each control, new with the control. For a moment after a control appears (a second) its
///    answering keys do nothing: they were meant for the message field or for the question before. After its own
///    answer goes, the window lengthens that same control's hold (<see cref="Hold"/>; three seconds in axChatCloud), so
///    that a second Enter does not send the answer twice. The control shown next starts with a hold of its own and
///    inherits nothing: what protects it is its own moment, and what is left of the answer's seconds would only keep
///    the user waiting at a list they have already heard. A hold is never shortened and nothing ends one early. Every
///    control holds so, whatever came before it; the one exception is a control the user opened with a command of
///    their own a moment ago (Go to line, the recent commands), whose caller says <c>hold: false</c> in those words,
///    and <c>ControlAreaHoldTests</c> lists the callers that may. A window that shows a question for a program
///    (axChatCloud) never passes anything but <c>hold: true</c>: that the user answered a moment ago does not make the
///    next question heard.
/// 2. The hold counts again from when the focus arrives (<see cref="FocusArrived"/>). A control shown with
///    <c>hold: true</c> starts its moment when it is shown and again each time it gets the focus, whoever moved it:
///    the window's own timer, a notice that closes over it, the window becoming the active one, a menu that closes,
///    the user's own focus key. NVDA says the question when the focus reaches it, and until then a key was meant for
///    the place the focus was in. A control shown with <c>hold: false</c> starts no hold then either.
/// 3. A repeat never answers. A key that answers and arrives as a key's repeat (the key was down already) does
///    nothing, held or not, and without a sound: a repeat is not a press, and a key held down longer than any hold
///    would otherwise answer the question that came meanwhile. In a list that is every key named above, a screen's
///    own letter and a digit among them; in a field Enter and Escape. The arrows repeat, and so does what is typed
///    into a field.
/// 4. A held key is heard. A fresh press of an answering key that the hold takes raises
///    <see cref="EventKind.Refused"/> at the door, each time, so that a key that did nothing is
///    never silence: whatever a held list takes, Shift with a letter and a punctuation mark included.
/// 5. The hold is asked where the answer is taken (<see cref="Takes"/>). Each callback of the caller's (the choice,
///    Escape, a letter of the list's own, a typed character, a field's Enter) passes that one gate after the key was
///    read: held, it is heard and nothing happens. The reading of the keys keeps rule 3; the gate makes a key path
///    that was missed there harmless.
///
/// In a list shown with <c>byItself: true</c>, a question that arrived by itself, Enter is two steps (AX-6.4, "Enter
/// charges, the next Enter answers"; the maintainer's decision of 2026-12-20, <see cref="AxKit.Core.AnswerCharge"/>):
/// the first Enter answers nothing and charges the answer, heard as <see cref="EventKind.AnswerCharged"/>
/// with the words "Enter again answers:" and the row in focus; the next Enter, the key let go between, answers with the
/// row in focus, however long after, heard as <see cref="EventKind.ChargedAnswerSent"/> once the caller has taken it,
/// never after a refusal (the caller keeps its own sound of an answer back while <see cref="ChargedSending"/>). Shift+Enter and Ctrl+Enter answer
/// at once, heard the same way as the second Enter. Escape is two steps the same way (the maintainer's decision of
/// 2026-12-24): the first Escape leaves nothing and charges leaving, heard as <see cref="EventKind.AnswerCharged"/>, the
/// same sound, with the words "Escape again leaves:" and what leaving does there (the list's <c>leaving</c>); the next
/// Escape, the key let go between, leaves as one Escape did before, heard as <see cref="EventKind.ChargedLeave"/> once the
/// caller has taken it; Shift+Escape leaves at once, heard the same way. The two charges exclude each other: an Escape on
/// a charged answer, or an Enter on a charged leaving, loses that charge and does nothing else. Any other key pressed in
/// the list (Shift, Ctrl or Alt alone aside), a menu item of the window picked
/// (<see cref="MenuPicked"/>), the focus leaving the list, and the list shown again or replaced lose the charge, heard once as <see cref="EventKind.ChargeLost"/>. Every
/// one of these keys passes rules 1 to 5 first: a key the hold took or a repeat charges nothing. A list shown with
/// <c>byItself: false</c> (one the user opened with a command of their own) answers at the first Enter and leaves at
/// the first Escape, as before, held or not, unless a command run through axKit Tools opened it
/// (<see cref="HoldAsArrived"/>). The one place that decides it is <see cref="Finish"/>, from that value; the hold is
/// never worked out from it, nor it from the hold.
/// </summary>
public sealed class ControlArea : Panel
{
    private readonly Label _name = new();

    /// <summary>The hold of the control shown: its own moment from when it was shown and from when the focus came to it, and what <see cref="Hold"/> started since. New with every control, so that nothing is inherited.</summary>
    private AxKit.Core.KeyHold _hold = new();

    /// <summary>Whether the control shown arrived by itself: shown with <c>hold: true</c>, or opened by a command run through axKit Tools (<see cref="HoldAsArrived"/>). Its moment then starts again each time the focus comes to it.</summary>
    private bool _arrived;

    /// <summary>The clock of the hold, in milliseconds: the system's, or a test's own.</summary>
    private readonly Func<long> _clock;

    /// <summary>What makes a held key heard: the refusal raised at the door, or a test's own count of it.</summary>
    private readonly Action _heldKeyHeard;

    /// <summary>Whether the key message the shown control was handed last is a repeat (<see cref="NoteKey"/>); taken once by the key's own event.</summary>
    private bool _repeat;

    /// <summary>The charge of the first Enter in the list shown (the class's summary, the last part); new with every control.</summary>
    private AxKit.Core.AnswerCharge _charge = new();

    /// <summary>Whether Enter in the control shown is two steps: a list shown with <c>byItself: true</c>, or one a command run through axKit Tools opened.</summary>
    private bool _charges;

    /// <summary>What makes a step of the charge heard: the kind raised at the door, or a test's own list of them.</summary>
    private readonly Action<EventKind> _chargeHeard;

    /// <summary>The words said at the first Enter, before the row in focus: a first draft for the maintainer's ear.</summary>
    public const string EnterAgainAnswers = "Enter again answers: ";

    /// <summary>The words said at the first Escape, before what leaving does in that list (<see cref="AxKit.Core.AnswerCharge.Words"/>): a first draft for the maintainer's ear.</summary>
    public const string EscapeAgainLeaves = "Escape again leaves: ";

    /// <summary>What Escape does in the list shown, said at its first Escape when the list charges (<see cref="ShowList"/>'s <c>leaving</c>).</summary>
    private AxKit.Core.Leaving _leaving = AxKit.Core.Leaving.GoesBack;

    /// <summary>How many refusals were raised so far: the door's count, or a test's own; read around the choice of a charged answer.</summary>
    private readonly Func<long> _refusals;

    public ControlArea()
        : this(() => Environment.TickCount64, AnswerKeys.HeldBack, RaiseCharge)
    {
    }

    /// <summary>
    /// An area whose hold runs by <paramref name="clock"/> (milliseconds) and whose held keys call
    /// <paramref name="heldKeyHeard"/>, for a test of the rules with a clock and a count of its own, and no sound.
    /// </summary>
    public ControlArea(Func<long> clock, Action heldKeyHeard)
        : this(clock, heldKeyHeard, _ => { })
    {
    }

    /// <summary>
    /// As the area above, and the steps of the charge (the class's summary, the last part) handed to
    /// <paramref name="chargeHeard"/> in place of the door; <paramref name="refusals"/> counts the refusals raised, the
    /// door's count when not given.
    /// </summary>
    public ControlArea(Func<long> clock, Action heldKeyHeard, Action<EventKind> chargeHeard, Func<long>? refusals = null)
    {
        _clock = clock;
        _heldKeyHeard = heldKeyHeard;
        _chargeHeard = chargeHeard;
        _refusals = refusals ?? (() => EventDoor.Refusals);
        Visible = false;
        Dock = DockStyle.Bottom;
        TabStop = false;
        _name.Dock = DockStyle.Top;
        _name.AutoEllipsis = true;
        _name.UseMnemonic = false;
        Controls.Add(_name);
    }

    /// <summary>The control shown, which takes the focus; null while the message field is in its place.</summary>
    public Control? Current { get; private set; }

    /// <summary>What the focus lands on: the list's selected item, or nothing for the field.</summary>
    public string CurrentItem => Current is ListBox { SelectedItem: string item } ? item : string.Empty;

    /// <summary>
    /// Whether the control shown arrived by itself (the class's summary, 2): false for one the user opened with a
    /// command of their own, and while the area shows none. The window asks it as the control closes: the field that
    /// gets the focus back from a question that arrived by itself holds its Enter for a moment
    /// (<see cref="ConversationForm.CloseArea"/>), and from a list the user opened it does not.
    /// </summary>
    public bool Arrived => Current is not null && _arrived;

    /// <summary>The height of the message field, which the area never goes below.</summary>
    [System.ComponentModel.DefaultValue(60)]
    public int MinimumHeight { get; set; } = 60;

    /// <summary>
    /// A list named <paramref name="name"/>, starting on item <paramref name="start"/>. With <paramref name="ticked"/>
    /// it has check boxes, those items ticked. Enter calls <paramref name="choose"/> with the focused item and the
    /// ticked ones, Escape calls <paramref name="escape"/>. The list takes the focus when <paramref name="focus"/>.
    /// <paramref name="hold"/> is true for everything but a list the user opened with a command of their own a moment
    /// ago (the class's summary): the list then ignores the answering keys for a moment after it is shown and after
    /// the focus comes to it. A plain letter goes to <paramref name="letter"/> first, when given: true takes the key
    /// (a screen's own key such as d to discard, from anywhere in the list), false leaves it to the list's jump to the
    /// item that starts with it. With <paramref name="typed"/> (axChatCloud's question, D33) every typed
    /// character but Space (a letter, a digit, a punctuation mark) calls it in place of the list's jump: nothing
    /// jumps to an item by typing then, not even an answer's own key (a number, <c>y</c>, <c>n</c>; the maintainer's
    /// word of 2026-11-26, "every key reads the question"), and the digits of <see cref="ListKeys"/> are off; Page Up,
    /// Page Down, Home, End and the arrows stay. Space stays the list's own: it ticks an answer of a list that takes
    /// several (AX-8.16). Every item is an answer, so that an answer's place in the list is its number.
    /// <paramref name="byItself"/>, a value of its own beside <paramref name="hold"/>, says that the list arrived by
    /// itself: a program's or an AI's question, a request through axKit Tools, anything a program can make appear;
    /// false only for a list the user opened with a command of their own. With it Enter is two steps and Shift+Enter
    /// and Ctrl+Enter answer at once, and Escape is two steps and Shift+Escape leaves at once (the class's summary, the
    /// last part); without, Enter answers and Escape leaves at once. <paramref name="leaving"/> names what
    /// <paramref name="escape"/> does, said at the first Escape of a list that charges ("Escape again leaves: cancels"):
    /// a list that arrived by itself names it in the call (<c>ControlAreaHoldTests</c>); a list the user opened goes back.
    /// </summary>
    public void ShowList(string name, IReadOnlyList<string> items, int start, IReadOnlyList<int>? ticked, bool focus, bool hold,
        bool byItself, Action<int, IReadOnlyList<int>> choose, Action escape, Func<char, bool>? letter = null, Action? typed = null,
        AxKit.Core.Leaving leaving = AxKit.Core.Leaving.GoesBack)
    {
        _leaving = leaving;
        // What a program asks is shown with every character that is neither seen nor heard written out as its code
        // (DisplayText, the one table): the name and the answers are what the user decides on. Here, so that it
        // holds for every window's question.
        name = AxKit.Core.DisplayText.VisibleLine(name);
        items = [.. items.Select(AxKit.Core.DisplayText.VisibleLine)];
        // A plain list box, a checked one for several answers: NVDA reads either as a list, the answer and its place.
        // The area's own classes of them, which only note whether a key is a repeat (NoteKey).
        ListBox list = ticked is null ? new AreaList(this) : new AreaCheckedList(this);
        list.IntegralHeight = false;
        // Its name, the question, is given by Place (NamedWithFocus).
        list.Dock = DockStyle.Fill;
        // AX-7.11, framework FW-3.8: the focus arrived in the answers: a list entered. Its field is the text box,
        // which says so itself. A question a program asks has its own sound first, and this one then stays silent.
        list.Enter += (_, _) => (FindForm() as AxKitForm)?.SoundOnEntry(list, EventKind.ListEntered);
        list.Items.AddRange([.. items]);
        if (list is CheckedListBox boxes)
        {
            // A check list raises KeyPress only with FormattingEnabled (CheckedListBox.OnKeyPress): without it no
            // typed character reaches the handler below, so the list jumps to an answer by its first character,
            // typed is never called and a character typed inside the hold is not heard as held.
            boxes.FormattingEnabled = true;
            foreach (var i in ticked!)
            {
                boxes.SetItemChecked(i, true);
            }

            // A tick is an answer too: inside the hold a click or UI Automation's Toggle, which pass no key, change
            // nothing and are heard, as Space is. The boxes ticked above were set before the list was the control
            // shown, and are the program's, not the user's.
            boxes.ItemCheck += (_, e) =>
            {
                if (ReferenceEquals(Current, boxes) && Holding)
                {
                    e.NewValue = e.CurrentValue;
                    _heldKeyHeard();
                }
                else if (_charges && ReferenceEquals(Current, boxes))
                {
                    // A tick changed without a key (a click, UI Automation's Toggle) loses the charge as Space does.
                    LoseCharge();
                }
            };
        }

        if (items.Count > 0)
        {
            list.SelectedIndex = Math.Clamp(start, 0, items.Count - 1);
        }

        // The selection moved without a key (a click, a select through UI Automation, NVDA's object navigation) loses
        // the charge as an arrow does: the row the first Enter was heard on is no longer the one the next would send.
        // After an arrow that lost it already, this finds nothing to lose and is silent.
        list.SelectedIndexChanged += (_, _) =>
        {
            if (_charges && ReferenceEquals(Current, list))
            {
                LoseCharge();
            }
        };

        // A list that arrived by itself takes Shift+Enter and Ctrl+Enter as its own answering keys (the class's summary,
        // the last part), before the window's commands see them; every other key but Enter and a modifier alone loses
        // the charge as it comes, before the window or the list acts on it (a key of the window, F7, Tab included).
        list.PreviewKeyDown += (_, e) =>
        {
            if (!_charges || !ReferenceEquals(Current, list))
            {
                return;
            }

            e.IsInputKey |= e.KeyData is (Keys.Shift | Keys.Enter) or (Keys.Control | Keys.Enter) or (Keys.Shift | Keys.Escape);
            if (!KeepsCharge(e.KeyData))
            {
                LoseCharge();
            }
        };
        list.KeyUp += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && ReferenceEquals(Current, list))
            {
                _charge.LetGo();
            }
            else if (e.KeyCode == Keys.Escape && ReferenceEquals(Current, list))
            {
                _charge.LetGoOfEscape();
            }
        };
        list.LostFocus += (_, _) =>
        {
            if (ReferenceEquals(Current, list))
            {
                LoseCharge();
            }
        };

        list.KeyDown += (_, e) =>
        {
            // Asked once: it marks the key handled and decides whether it may act.
            var answering = Answering(e);
            if (answering && e.KeyCode == Keys.Enter)
            {
                if (list.SelectedIndex >= 0 && Takes(list) && EnterAnswers(list, plain: e.Modifiers == Keys.None))
                {
                    try
                    {
                        // The charged answer's sound only once the caller took it: a choice it refused (what was
                        // asked no longer waits, nothing ticked) is heard as its refusal alone.
                        var refusals = _refusals();
                        choose(list.SelectedIndex, list is CheckedListBox checkedList ? checkedList.CheckedIndices.Cast<int>().ToList() : []);
                        if (ChargedSending && _refusals() == refusals)
                        {
                            _chargeHeard(EventKind.ChargedAnswerSent);
                        }
                    }
                    finally
                    {
                        ChargedSending = false;
                    }
                }
            }
            else if (answering && e.KeyCode == Keys.Escape)
            {
                if (Takes(list) && EscapeLeaves(plain: e.Modifiers == Keys.None))
                {
                    // In a list that charges, the leaving's sound once the caller took it: an Escape it refused (what
                    // was asked no longer waits) is heard as its refusal alone. Read before the call, which may clear
                    // the area.
                    var charged = _charges;
                    var refusals = _refusals();
                    escape();
                    if (charged && _refusals() == refusals)
                    {
                        _chargeHeard(EventKind.ChargedLeave);
                    }
                }
            }
            else if (!e.Handled && letter is not null && e.Modifiers == Keys.None && e.KeyCode is >= Keys.A and <= Keys.Z
                && (!Takes(list) || letter((char)('a' + (e.KeyCode - Keys.A)))))
            {
                // The screen's own letter, or one the gate held back: either way it is not the list's to jump with.
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (!e.Handled && (typed is null || e.KeyCode is not (>= Keys.D0 and <= Keys.D9)))
            {
                // Not while the area holds typed keys (Answering): they were meant for the message field. With typed,
                // a digit is a typed character like any other (below), so its jump of ListKeys is off.
                ListKeys.Handle(list, e);
            }
        };
        list.KeyPress += (_, e) =>
        {
            // The note of the character's own message, taken once.
            var repeat = _repeat;
            _repeat = false;
            if (e.Handled || char.IsControl(e.KeyChar) || char.IsWhiteSpace(e.KeyChar))
            {
                return;
            }

            // A character that came with no key down of its own (one sent as a character alone) loses the charge as
            // its key would have; after a key down that lost it already, this finds nothing to lose and is silent.
            if (_charges && ReferenceEquals(Current, list))
            {
                LoseCharge();
            }

            if (Holding)
            {
                // A character whose key the key's own event did not take (a punctuation mark): held like every typed
                // key, and heard like them. It was meant for the message field, and never reaches the list's jump.
                e.Handled = true;
                if (!repeat)
                {
                    _heldKeyHeard();
                }

                return;
            }

            if (typed is null)
            {
                // The list box's own jump to the item that starts with it.
                return;
            }

            // Handled, the character never reaches the list box's own jump. A repeat reads nothing again.
            e.Handled = true;
            if (!repeat && Takes(list))
            {
                typed();
            }
        };

        var old = Place(list, name);
        Finish(list, old, focus, hold, byItself);
    }

    /// <summary>
    /// A one-line field named <paramref name="name"/>: Enter calls <paramref name="enter"/> with its text, Escape
    /// <paramref name="escape"/>. <paramref name="hold"/> as for a list (the class's summary): true for everything but
    /// a field the user opened with a command of their own a moment ago; Enter and Escape then do nothing for the
    /// field's moment, and what is typed goes into the field all the same.
    /// </summary>
    public void ShowField(string name, bool focus, bool hold, Action<string> enter, Action escape)
    {
        // As a list's name: nothing unseen in what the user is asked (DisplayText).
        name = AxKit.Core.DisplayText.VisibleLine(name);
        // Its name is given by Place (NamedWithFocus).
        var field = new AreaField(this) { Dock = DockStyle.Top };
        field.KeyDown += (_, e) =>
        {
            var answering = Answering(e);
            if (answering && e.KeyCode == Keys.Enter)
            {
                if (Takes(field))
                {
                    enter(field.Text);
                }
            }
            else if (answering && e.KeyCode == Keys.Escape)
            {
                if (Takes(field))
                {
                    escape();
                }
            }
        };
        Finish(field, Place(field, name), focus, hold, byItself: false);
        _fieldEnter = enter;
    }

    /// <summary>What Enter in the field shown does; null while the area shows no field.</summary>
    private Action<string>? _fieldEnter;

    /// <summary>
    /// The field shown, typed into and entered as the user's Enter would (docs/axKit/mcp.md MC-7.9: the text a run of a
    /// command through axKit Tools carries, for the field that command opened, never one that was there before); false when the
    /// area shows no field. No key of the user's and no answer of theirs: it passes no hold (the run holds the field
    /// it opened against the user's keys, <see cref="HoldAsArrived"/>, and fills it in the same breath).
    /// </summary>
    public bool Fill(string text)
    {
        if (Current is not TextBoxBase field || _fieldEnter is not { } enter)
        {
            return false;
        }

        field.Text = text;
        enter(text);
        return true;
    }

    /// <summary>The area empties and hides; the window has put the message field back.</summary>
    public void Clear()
    {
        // A charge held as the question goes is lost, and heard so.
        LoseCharge();
        _charges = false;
        Current?.Dispose();
        Current = null;
        _fieldEnter = null;
        _arrived = false;
        Visible = false;
        Cleared?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Raised as the area empties (<see cref="Clear"/>): what it showed is gone from it. The conversation window ends
    /// its keep of the view's line there (Core's <c>CaretKeep.QuestionGone</c>, axChatCloud FR-3.3), never on a key
    /// that leaves the question in the area (Explain, Other, a field's Escape back to its list, the next question of a set).
    /// </summary>
    public event EventHandler? Cleared;

    /// <summary>
    /// The answering keys of the control shown do nothing for this long: its answer is on its way, and a second Enter
    /// would send it twice. Only ever longer, and only this control's: the one shown next has a hold of its own.
    /// </summary>
    public void Hold(int milliseconds) => _hold.Start(_clock(), milliseconds);

    /// <summary>
    /// The control shown counts as one that arrived by itself, though its caller showed it with <c>hold: false</c>:
    /// a command run through axKit Tools opened it, not a key of the user's (<see cref="AxKitForm"/>'s run for
    /// axKit Tools). Its answering keys do nothing for a moment from now, and again from when the focus comes to it.
    /// A list so opened is also one an AI made appear: its Enter is two steps (the class's summary, the last part).
    /// </summary>
    public void HoldAsArrived()
    {
        _arrived = true;
        _hold.Start(_clock());
        _charges = Current is ListBox;
    }

    /// <summary>Whether the answering keys of the control shown are held now.</summary>
    public bool Holding => _hold.Holding(_clock());

    /// <summary>
    /// The focus came to <paramref name="control"/>: when it is the control shown and it arrived by itself, its
    /// moment starts again (the class's summary, 2). The control's own GotFocus, which Windows raises for every way
    /// the focus arrives: a move inside the window, and the window becoming the active one with the control in it.
    /// </summary>
    private void FocusArrived(Control control)
    {
        if (!ReferenceEquals(Current, control))
        {
            return;
        }

        // The name before the screen reader asks for it: its question about the focus is answered on this thread,
        // after this message (NamedWithFocus).
        if (NamedWithFocus)
        {
            GiveName(control, given: true);
            // The measurement of 2026-12-24 (axChatCloud alone, a question spoken over and over): each arrival of the
            // focus is where the screen reader reads the control's name, the question; by kind alone, never the name.
            AxKit.Core.Log.Info($"Control area: the focus arrived in the {KindOf(control)}, the screen reader reads its name"
                + (_returning ? " (back from a notice)" : string.Empty));
        }

        if (_arrived && !_returning)
        {
            _hold.Start(_clock());
        }
    }

    /// <summary>
    /// The focus left <paramref name="control"/>: when it is the control shown and <see cref="NamedWithFocus"/>, its
    /// name and the line over it are taken back, so that nothing is left there for the screen reader to read again.
    /// </summary>
    private void FocusLeft(Control control)
    {
        if (NamedWithFocus && ReferenceEquals(Current, control))
        {
            GiveName(control, given: false);
        }
    }

    /// <summary>
    /// Whether the control shown has its name, and the line over it its text, only while the focus is in it
    /// (axChatCloud SPEC.md D33, Arrival; the maintainer's decision of 2026-12-23: a question that arrives while he reads
    /// the conversation makes its sound alone and is read once, when the focus reaches it). A list beside the reader
    /// holds nothing then that the screen reader could read again by itself, by the list's name or the line's text (its
    /// tooltip, the mouse); the name is given as the focus arrives (<see cref="FocusArrived"/>), before the screen
    /// reader asks for it, and taken back as the focus leaves (<see cref="FocusLeft"/>). Off in every other window,
    /// where both are given as the control is shown, as before; the window sets it once, before any control shows.
    /// </summary>
    [System.ComponentModel.DefaultValue(false)]
    public bool NamedWithFocus { get; set; }

    /// <summary>The name of the control shown, the question: given to it and to the line over it (<see cref="GiveName"/>).</summary>
    private string _shownName = string.Empty;

    /// <summary><paramref name="control"/>'s name and the line over it: the name of the control shown, or nothing.</summary>
    private void GiveName(Control control, bool given)
    {
        var name = given ? _shownName : string.Empty;
        control.AccessibleName = name;
        _name.Text = name;
    }

    /// <summary>What the log calls a control of the area: a list or a field.</summary>
    private static string KindOf(Control control) => control is ListBox ? "list" : "field";

    /// <summary>Inside <see cref="FocusReturned"/>: the focus that arrives now is the user's own way back to a control they heard.</summary>
    private bool _returning;

    /// <summary>
    /// The focus put back on the control shown, by <paramref name="moveFocus"/> (the window base selects it), after
    /// a notice the user opened from it with a command of their own (an explanation, a help text) has closed: the
    /// user heard the control before they left it, so its moment is not started again (the hold that already runs
    /// runs on). Any other arrival starts it (<see cref="FocusArrived"/>).
    /// Only the focus that arrives inside this call counts: a window that is not the active one gets it later, on
    /// its activation, which is an arrival like any other.
    /// </summary>
    public void FocusReturned(Action moveFocus)
    {
        _returning = true;
        try
        {
            moveFocus();
        }
        finally
        {
            _returning = false;
        }
    }

    /// <summary>
    /// The one gate every answer of the area passes, after its key was read (the class's summary, 5): whether
    /// <paramref name="control"/> may hand its answer on. Not while its hold runs, which is heard; and never once it
    /// is no longer the control shown.
    /// </summary>
    private bool Takes(Control control)
    {
        if (!ReferenceEquals(Current, control))
        {
            return false;
        }

        if (!Holding)
        {
            return true;
        }

        _heldKeyHeard();
        return false;
    }

    /// <summary>
    /// True while the choice is handed the answer of the second Enter, or of Shift+Enter or Ctrl+Enter in a list that
    /// charges (the class's summary, the last part): its sound,
    /// <see cref="EventKind.ChargedAnswerSent"/>, plays once the choice returns without a refusal raised meanwhile
    /// (<see cref="EventDoor.Refusals"/>), and a caller that sounds an answer sent (axChatCloud's <c>SendAnswer</c>)
    /// leaves its own sound out, so that the charged one is heard in its place.
    /// </summary>
    public bool ChargedSending { get; private set; }

    /// <summary>
    /// The caller of a choice taken by the second Enter, or by Shift+Enter or Ctrl+Enter in a list that charges, says
    /// that nothing was sent and no refusal was raised (an answer while the program is not running): the charged
    /// answer's sound is left out, and the choice is as silent as one in a list the user opened. A call outside such a
    /// choice does nothing.
    /// </summary>
    public void NothingSent() => ChargedSending = false;

    /// <summary>
    /// An Enter that passed the hold and the repeat rule in <paramref name="list"/>, the list shown: whether it answers
    /// now. In a list the user opened, at once, with no charged sound. For Shift+Enter and Ctrl+Enter (not
    /// <paramref name="plain"/>) in a list that charges, at once too: the charge is spent and the answer is heard as the
    /// charged answer sent, like the second Enter. Otherwise the charge decides (<see cref="AxKit.Core.AnswerCharge.Enter"/>): the first
    /// Enter is heard as charged, with the row in focus said, and answers nothing; the next, the key let go between, is
    /// the answer, with <see cref="ChargedSending"/> set for the choice, and heard as the charged answer sent once the
    /// choice took it.
    /// </summary>
    private bool EnterAnswers(ListBox list, bool plain)
    {
        if (!_charges)
        {
            _charge.Spend();
            return true;
        }

        if (!plain)
        {
            _charge.Spend();
            ChargedSending = ReferenceEquals(Current, list);
            return true;
        }

        switch (_charge.Enter(repeat: false))
        {
            case AxKit.Core.EnterStep.Charges:
                _chargeHeard(EventKind.AnswerCharged);
                (FindForm() as AxKitForm)?.Announce(EventKind.AnswerCharged, EnterAgainAnswers + CurrentItem, true);
                return false;
            case AxKit.Core.EnterStep.Answers:
                // Its sound once the choice has taken the answer (the list's Enter, above).
                ChargedSending = ReferenceEquals(Current, list);
                return true;
            case AxKit.Core.EnterStep.LosesCharge:
                // Leaving was charged: the Enter loses that charge, and that is all it does.
                _chargeHeard(EventKind.ChargeLost);
                return false;
            default:
                return false;
        }
    }

    /// <summary>
    /// An Escape that passed the hold and the repeat rule in the list shown: whether it leaves now. In a list the user
    /// opened, at once, as before. For Shift+Escape (not <paramref name="plain"/>) in a list that charges, at once too:
    /// any charge is spent and the leaving is heard as the second Escape's. Otherwise the charge decides
    /// (<see cref="AxKit.Core.AnswerCharge.Escape"/>): the first Escape is heard as charged, with what leaving does there
    /// said, and leaves nothing; the next, the key let go between, leaves; an Escape on a charged answer loses that charge
    /// and does nothing else.
    /// </summary>
    private bool EscapeLeaves(bool plain)
    {
        if (!_charges || !plain)
        {
            _charge.Spend();
            return true;
        }

        switch (_charge.Escape(repeat: false))
        {
            case AxKit.Core.EscapeStep.Charges:
                _chargeHeard(EventKind.AnswerCharged);
                (FindForm() as AxKitForm)?.Announce(EventKind.AnswerCharged, EscapeAgainLeaves + AxKit.Core.AnswerCharge.Words(_leaving), true);
                return false;
            case AxKit.Core.EscapeStep.Leaves:
                return true;
            case AxKit.Core.EscapeStep.LosesCharge:
                // The answer was charged: the Escape loses that charge, and that is all it does.
                _chargeHeard(EventKind.ChargeLost);
                return false;
            default:
                return false;
        }
    }

    /// <summary>
    /// The keys that keep a charge as they go down in the list: Enter and Escape, alone or with Shift (and Enter with
    /// Ctrl), which answer, leave or charge themselves, the plain one of them losing the other key's charge as its whole
    /// step (<see cref="AxKit.Core.AnswerCharge"/>); and Shift, Ctrl, Alt or a Windows key pressed alone, which do
    /// nothing by themselves (Ctrl stops the screen reader's speech). Every other key loses it.
    /// </summary>
    private static bool KeepsCharge(Keys keyData) =>
        keyData is Keys.Enter or (Keys.Shift | Keys.Enter) or (Keys.Control | Keys.Enter) or Keys.Escape or (Keys.Shift | Keys.Escape)
        || (keyData & Keys.KeyCode) is Keys.ShiftKey or Keys.ControlKey or Keys.Menu or Keys.LWin or Keys.RWin;

    /// <summary>
    /// A menu item of the window was picked (with the menu's own keys, a click, the palette, a script or axKit Tools):
    /// the charge of the list shown is lost, heard once when one was held, before the item's command runs. A pick
    /// leaves the focus in the list, and the keys that made it went to the menu, which the list never sees: without
    /// this, the one Enter after the menu closed answered what the Enter before it charged (AX-6.4). The window
    /// base's one place of every pick tells it (<see cref="AxKitForm"/>'s <c>WritePick</c>).
    /// </summary>
    public void MenuPicked() => LoseCharge();

    /// <summary>The charge of the list shown is lost: heard once when one was held, and nothing when none was.</summary>
    private void LoseCharge()
    {
        if (_charge.Lose())
        {
            _chargeHeard(EventKind.ChargeLost);
        }
    }

    /// <summary>A step of the charge raised at the door, each kind with its one sound.</summary>
    private static void RaiseCharge(EventKind kind)
    {
        switch (kind)
        {
            case EventKind.AnswerCharged:
                EventDoor.Raise(EventKind.AnswerCharged);
                break;
            case EventKind.ChargeLost:
                EventDoor.Raise(EventKind.ChargeLost);
                break;
            case EventKind.ChargedAnswerSent:
                EventDoor.Raise(EventKind.ChargedAnswerSent);
                break;
            // The second Escape, or Shift+Escape: its sound alone, the caller's Escape saying what leaving did.
            case EventKind.ChargedLeave:
                EventDoor.Raise(EventKind.ChargedLeave);
                break;
        }
    }

    /// <summary>
    /// The shown control's own class hands every key message here before the key's event is raised: whether it is a
    /// repeat of a key that was down already (<see cref="AnswerKeys.IsRepeat"/>). The event takes the note once
    /// (<see cref="Answering"/>, a list's typed character), so that a key event raised any other way counts as a press.
    /// </summary>
    private void NoteKey(in Message message)
    {
        _repeat = AnswerKeys.IsRepeat(message);
        _repeatMessage = message;
    }

    /// <summary>The key message noted last (<see cref="NoteKey"/>): told to <see cref="AnswerKeys.RepeatTaken"/> when its repeat is taken.</summary>
    private Message _repeatMessage;

    /// <summary>
    /// The area's list: a plain list box that tells the area whether the key it is handed is a repeat, and says the row
    /// it rests on once more after a burst of arrows (AX-7.14, <see cref="RestingRow"/>; the maintainer's report of
    /// 2026-11-30 came from a question's answers). Not the bundle's <see cref="AxKitList"/>: its letters are keys here
    /// (<c>ListTests</c>), so it takes the resting row, the current row's look (<see cref="RowOutline"/>, AX-7.7a) and
    /// the edge (<see cref="ListEdge"/>, AX-8.6: the sound and the row at an end, and Left and Right, which go through no
    /// answers, heard as the edge) alone, in the same few lines as the checked list below.
    /// </summary>
    private sealed class AreaList : ListBox
    {
        private readonly ControlArea _area;

        public AreaList(ControlArea area)
        {
            _area = area;
            // AX-7.7a: the list draws its rows, its current row outlined alone while the keyboard is elsewhere (RowOutline).
            DrawMode = DrawMode.OwnerDrawFixed;
        }

        private RestingRow? _resting;

        private RestingRow Resting => _resting ??= new RestingRow(this, index => AccessibilityNotifyClients(AccessibleEvents.Focus, index));

        private ListEdge? _edge;

        /// <summary>The list's edge (AX-8.6, AX-8.18, <see cref="ListEdge"/>), as the bundle's list has it.</summary>
        private ListEdge Edge => _edge ??= new ListEdge(this, Resting);

        /// <summary>After the area's own handler (the answers, the hold, <see cref="ListKeys"/>): the edge, for a key it left.</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Edge.KeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            Edge.KeyUp();
        }

        protected override void OnDrawItem(DrawItemEventArgs e) => RowOutline.Draw(this, e, Focused);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RowOutline.FitRows(this);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            RowOutline.FitRows(this);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            RowOutline.Redraw(this);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            RowOutline.Redraw(this);
        }

        protected override bool ProcessKeyMessage(ref Message m)
        {
            _area.NoteKey(m);
            return base.ProcessKeyMessage(ref m);
        }

        protected override void WndProc(ref Message m)
        {
            if (!RestingRow.IsKey(m.Msg))
            {
                base.WndProc(ref m);
                return;
            }

            Edge.KeyMessage(m);
            Resting.KeyBegins(m.Msg, m.WParam);
            try
            {
                base.WndProc(ref m);
            }
            finally
            {
                Resting.KeyEnds();
            }
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Resting.SelectionChanged();
        }
    }

    /// <summary>
    /// The area's list with check boxes, as <see cref="AreaList"/>, the resting row too. A check list draws its rows
    /// itself (its boxes); its current row's outline goes over that drawing (<see cref="RowOutline.DrawOwn"/>, AX-7.7a).
    /// </summary>
    private sealed class AreaCheckedList(ControlArea area) : CheckedListBox
    {
        private RestingRow? _resting;

        private RestingRow Resting => _resting ??= new RestingRow(this, index => AccessibilityNotifyClients(AccessibleEvents.Focus, index));

        private ListEdge? _edge;

        /// <summary>The list's edge (AX-8.6, AX-8.18, <see cref="ListEdge"/>), as the bundle's list has it.</summary>
        private ListEdge Edge => _edge ??= new ListEdge(this, Resting);

        /// <summary>After the area's own handler (the answers, the hold, <see cref="ListKeys"/>): the edge, for a key it left.</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Edge.KeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            Edge.KeyUp();
        }

        protected override void OnDrawItem(DrawItemEventArgs e) => RowOutline.DrawOwn(this, e, Focused, base.OnDrawItem);

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            RowOutline.Redraw(this);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            RowOutline.Redraw(this);
        }

        protected override bool ProcessKeyMessage(ref Message m)
        {
            area.NoteKey(m);
            return base.ProcessKeyMessage(ref m);
        }

        protected override void WndProc(ref Message m)
        {
            if (!RestingRow.IsKey(m.Msg))
            {
                base.WndProc(ref m);
                return;
            }

            Edge.KeyMessage(m);
            Resting.KeyBegins(m.Msg, m.WParam);
            try
            {
                base.WndProc(ref m);
            }
            finally
            {
                Resting.KeyEnds();
            }
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Resting.SelectionChanged();
        }
    }

    /// <summary>The area's field: the bundle's text box, which tells the area whether the key it is handed is a repeat.</summary>
    private sealed class AreaField(ControlArea area) : AxKitTextBox
    {
        protected override bool ProcessKeyMessage(ref Message m)
        {
            area.NoteKey(m);
            return base.ProcessKeyMessage(ref m);
        }
    }

    /// <summary>The height for the rows the control shows, from the message field's height up to half the window.</summary>
    public void FitHeight()
    {
        if (Current is null || Parent is null)
        {
            return;
        }

        var row = TextRenderer.MeasureText("Wg", Font).Height + 6;
        var rows = Current is ListBox list ? list.Items.Count : 1;
        _name.Height = row;
        Height = Math.Clamp(row * (rows + 1) + 8, MinimumHeight, Math.Max(MinimumHeight, Parent.ClientSize.Height / 2));
    }

    /// <summary>
    /// Enter and Escape are the control's own (and are kept from the edit control or the list) unless the control's
    /// hold takes them: then they do nothing, and in a list neither do Space and the typed letters and digits, with
    /// Shift or without, which tick an answer, jump to one or are a screen's own key. In a field what is typed goes
    /// into the field, held or not: it answers nothing before Enter, and the words typed right after "Your words
    /// next" must not lose their start. A repeat of any of these keys never acts, held or not, and says nothing (but
    /// in a field, where a repeated character is text); a fresh press the hold takes is heard (the class's summary, 3
    /// and 4). True when the key is Enter or Escape and may act.
    /// </summary>
    private bool Answering(KeyEventArgs e)
    {
        // The note of the key message this event came from, taken once.
        var repeat = _repeat;
        _repeat = false;
        var inList = Current is ListBox;
        // In a list that arrived by itself Shift+Enter and Ctrl+Enter answer too, behind the same hold and repeat rule.
        var answering = e.KeyCode is Keys.Enter or Keys.Escape && e.Modifiers == Keys.None
            || _charges && inList && e.KeyData is (Keys.Shift | Keys.Enter) or (Keys.Control | Keys.Enter) or (Keys.Shift | Keys.Escape);
        var typed = inList && (e.KeyCode == Keys.Space
            || ((e.Modifiers & (Keys.Control | Keys.Alt)) == Keys.None && e.KeyCode is >= Keys.A and <= Keys.Z or >= Keys.D0 and <= Keys.D9 or >= Keys.NumPad0 and <= Keys.NumPad9));
        if (repeat && (answering || typed))
        {
            // A repeat is not a press: a key held down never answers, however long, and makes no sound. An Enter of
            // the field taken by its time alone has what it cut off said once the key is let go.
            e.Handled = e.SuppressKeyPress = true;
            AnswerKeys.RepeatTaken(_repeatMessage);
            return false;
        }

        if (Holding && (answering || typed))
        {
            e.Handled = e.SuppressKeyPress = true;
            _heldKeyHeard();
            return false;
        }

        if (answering)
        {
            e.Handled = e.SuppressKeyPress = true;
        }

        return answering;
    }

    /// <summary>Puts the new control over the old one; returns the old one.</summary>
    private Control? Place(Control control, string name)
    {
        // Enter and Escape reach the control's KeyDown rather than the window's default and cancel buttons. Only the
        // plain keys (KeyData, not KeyCode): with a modifier they belong to the window, which skips ProcessCmdKey for
        // an input key (a window's key with Escape or Enter in it, such as axChatCloud's Ctrl+Shift+Enter, must stay a command from anywhere).
        control.PreviewKeyDown += (_, e) => e.IsInputKey |= e.KeyData is Keys.Enter or Keys.Escape;
        control.GotFocus += (_, _) => FocusArrived(control);
        control.LostFocus += (_, _) => FocusLeft(control);
        var old = Current;
        _shownName = name;
        // With NamedWithFocus nothing until the focus arrives (FocusArrived); else the name now, as always.
        GiveName(control, given: !NamedWithFocus);
        Visible = true;
        Controls.Add(control);
        control.BringToFront();
        Current = control;
        FitHeight();
        return old;
    }

    /// <summary>
    /// The new control takes the focus before the old one goes, so the focus never passes through the conversation on
    /// the way. The control gets a hold of its own: with <paramref name="hold"/> its answering keys do nothing for
    /// the hold's moment from now, and again from when the focus comes to it (<see cref="FocusArrived"/>); without,
    /// it starts with none and the focus starts none. (One hold for the whole area would be cleared by a control shown
    /// without one: a question shown so after an answer would be answered unheard by a doubled Enter: the class's
    /// summary.) With <paramref name="byItself"/> a list's Enter is two steps (the class's summary, the last part).
    /// </summary>
    private void Finish(Control control, Control? old, bool focus, bool hold, bool byItself)
    {
        _hold = new AxKit.Core.KeyHold();
        _repeat = false;
        _arrived = hold;
        // The one place that decides whether Enter is two steps (the class's summary, the last part): a list its caller
        // says arrived by itself, a value of its own beside the hold, which it never changes. A charge the list before
        // held is lost with it, and heard once.
        LoseCharge();
        _charge = new AxKit.Core.AnswerCharge();
        _charges = byItself && control is ListBox;
        if (hold)
        {
            _hold.Start(_clock());
        }

        // The measurement of 2026-12-24 (axChatCloud alone): each control shown, by kind, whether it took the focus and
        // whether it took the place of one shown (a re-fill: the screen reader reads the new control's name when the
        // focus moves to it).
        if (NamedWithFocus)
        {
            AxKit.Core.Log.Info($"Control area: a {KindOf(control)} shown, {(focus ? "with the focus" : "without the focus")}"
                + (old is null ? string.Empty : ", in place of the one shown") + ", named when the focus arrives");
        }

        if (focus)
        {
            control.Focus();
        }

        old?.Dispose();
    }
}
