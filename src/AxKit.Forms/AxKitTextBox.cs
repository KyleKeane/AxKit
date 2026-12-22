using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The edit control of every app (docs/axKit/SPEC.md AX-8.9): a <see cref="TextBox"/> with what every field of the
/// bundle has, so that a new field gets it by being made and nothing else.
/// No length cap (the control's own 32 767 characters would cut a long paste short, axChatCloud FR-2.1); and in a multi-line
/// control the bundle's page, line, paragraph and new line keys (<see cref="EditKeys"/>, AX-8.2, AX-8.19), after the
/// window's own handlers, so that a window's key on the same stroke comes first (axTerminal's Ctrl+Up is its history)
/// and the shared keys act where nothing else did. Word wrap stays the control's (on); the editors alone take it from
/// the theme file's display settings (docs/axKit/theme.md TH-6), and with it off the view moves one character at a
/// time as the caret passes an edge (<see cref="EditKeys.KeepView"/>, AX-8.9). A line break a key puts into an
/// editable field of several lines is said, "new line", through the window's one announcement, unless Options, Text,
/// Say new line is off (AX-7.8): the text and selection kept as Enter goes down, compared once the key is handled
/// (<see cref="TypedLineBreak"/>). In a multi-line control a plain Up on the first row and Down on the last play the
/// edge sound, as in a list, when nothing else took the key and the control moved nothing (<see cref="TextEdge"/>,
/// AX-8.6). With word wrap a caret the window puts on a wrapped row's first position is shown on that row
/// (<see cref="PlaceCaret"/>, AX-8.9). <c>TextBoxTests</c> fails on a plain <c>TextBox</c> made in an app
/// and on a second subscription of the keys.
/// </summary>
public class AxKitTextBox : TextBox
{
    private const int WM_CHAR = 0x0102;

    /// <summary>The text and the selection as Enter went down in an editable field of several lines; null otherwise (AX-7.8).</summary>
    private (string Text, int Start, int Length)? _beforeEnter;

    public AxKitTextBox()
    {
        MaxLength = 0;
    }

    /// <summary>
    /// The focus arrived in the text from outside it (AX-7.11, framework FW-3.8): it says so itself, through the
    /// window it is in: a text to read when it is read-only (a conversation, a notice's text, a file shown), a
    /// field to type in otherwise. Every text box of every window is this class.
    /// </summary>
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        if (ReadOnly)
        {
            (FindForm() as AxKitForm)?.SoundOnEntry(this, AxKit.Core.Events.EventKind.TextEntered);
        }
        else
        {
            (FindForm() as AxKitForm)?.SoundOnEntry(this, AxKit.Core.Events.EventKind.FieldEntered);
        }
    }

    /// <summary>
    /// The field keeps its caret when the focus leaves and comes back (AX-7, rule 1: the caret moves only on the
    /// user's own command; the maintainer's report of 2026-12-02). WinForms' own text box selects everything when the
    /// focus arrives by the keyboard with nothing selected, once after each time code set its <see cref="TextBox.Text"/>
    /// (it keeps a private mark that the selection was set, cleared by the text's setter, and a caret the user moved
    /// with the keys does not set it): so a message field emptied after a send, or a field filled by the window, would
    /// have all its text selected at the next Tab into it, and the next key typed would replace it. Setting the selection to
    /// what it already is sets that mark, so the base leaves the caret where the user left it; the EDIT control keeps
    /// it while it has no focus. A selection is never touched: the base selects only when there is none, and a form
    /// that selects a field's value on purpose (<c>FormControls.FocusFirst</c>, a Tab into a form's field of one line,
    /// a notice's field) keeps it. That selection message, and the control's own taking of the focus after it, show a
    /// caret on a wrapped row's first position at the end of the row above: the next Up, Down, Home or End goes from
    /// the row's start (<see cref="SettleBeforeKey"/>; <see cref="HandleMessage"/> marks it at the focus, AX-8.9).
    /// </summary>
    protected override void OnGotFocus(EventArgs e)
    {
        if (SelectionLength == 0)
        {
            Select(SelectionStart, 0);
        }

        base.OnGotFocus(e);
    }

    // ---- edit mode and navigation mode (AX-8.13) ----

    /// <summary>
    /// Whether the text is in navigation mode: the plain letters jump (<see cref="NavigationJumps"/>), and no key, no
    /// character and no paste, cut or undo message changes the text. Off at every start: each text starts in edit mode.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool NavigationMode { get; private set; }

    /// <summary>The rule of AX-8.13: an editable text of several lines has the two modes; a one-line field, a read-only text and a message field (<see cref="IsMessageField"/>) have none.</summary>
    public bool HasModes => Multiline && !ReadOnly && !IsMessageField;

    /// <summary>A field the user writes a message in and sends (the conversation window's, AX-8.13): it always types, and the mode key plays the sound of a place without modes.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IsMessageField { get; set; }

    /// <summary>The letters of navigation mode: Markdown's (h, 1 to 6, k, l, i, q, t), unless the window gives its own (an editor its outline's, <see cref="TextJump.Letters"/>).</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<TextJump> NavigationJumps { get; set; } = MarkdownLetters;

    private static readonly IReadOnlyList<TextJump> MarkdownLetters = TextJump.Letters(MarkdownKeys.Jumps);

    /// <summary>
    /// The bundle's text keys (AX-8.19) the window gives another meaning in this text, which the text leaves to the
    /// window's commands, in navigation mode too: axDown's and axPreview's Ctrl+Shift+Up and Down by heading and
    /// Ctrl+Page Up and Down by heading section, the parent of a Markdown text's lines. Empty elsewhere.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyCollection<Keys> WindowTextKeys { get; set; } = [];

    /// <summary>The mode changed: the window's status bar follows.</summary>
    public event EventHandler? ModeChanged;

    /// <summary>The mode key in this text (<see cref="BundleKeys.ToggleMode"/>): the other mode, and the words to say. Only where <see cref="HasModes"/>.</summary>
    public string ToggleMode()
    {
        NavigationMode = !NavigationMode;
        ModeChanged?.Invoke(this, EventArgs.Empty);
        return TextModes.Toggled(NavigationMode);
    }

    /// <summary>
    /// In navigation mode every key down goes first to the window base's <c>TakeNavigationKey</c> (AX-8.13): the jump
    /// letters, the paragraph keys and the refusal of a key that would change the text, ahead of the text box's own
    /// shortcuts and the window's commands.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (NavigationMode && FindForm() is AxKitForm window && window.TakeNavigationKey(this, keyData, AnswerKeys.IsRepeat(msg)))
        {
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>A message that would change the text in navigation mode: a character, or a paste, cut, clear or undo sent to the control (a menu's Paste included).</summary>
    private const int WM_CUT = 0x0300, WM_PASTE = 0x0302, WM_CLEAR = 0x0303, WM_UNDO = 0x0304, EM_UNDO = 0x00C7;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Alt+Enter and Alt+Shift+Enter put their line in themselves and say it (EditKeys.NewLine, AX-8.19).
        _beforeEnter = e.KeyCode == Keys.Enter && !e.Alt && Multiline && !ReadOnly ? (Text, SelectionStart, SelectionLength) : null;
        base.OnKeyDown(e);
        if (_beforeEnter is not null && e.SuppressKeyPress)
        {
            // The window's own handler put the line break in itself (the report's Shift+Enter) or used Enter for
            // something else (axChatCloud's send): no character follows, so the check is now.
            SayIfLineBreakTyped();
        }

        // The page keys in every field, the line, paragraph and new line keys in one of several lines (EditKeys), after
        // the window's own; Alt+Enter in a field of one line says that it has one line.
        if (!e.Handled)
        {
            EditKeys.Handle(this, e);
        }

        // A plain Up on the first row or Down on the last, which no handler took (AX-8.6): the edge sound once the
        // control has handled the key and left the caret and the text as they were (MeetEdgeIfStayed).
        _edgeArrow = !e.Handled && Multiline && IsHandleCreated
            && TextEdge.Meets((int)e.KeyCode, e.Control, e.Shift, e.Alt, SelectionLength > 0, GetLineFromCharIndex(SelectionStart), (int)User32.SendMessage(Handle, User32.EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero))
            ? (SelectionStart, _textChanges)
            : null;
    }

    // ---- the edge of a text (AX-8.6) ----

    /// <summary>
    /// A plain Up on the first row or Down on the last that the window's handlers passed by, as the key was handed on
    /// to the control: the caret and the count of text changes then. Null otherwise; set in <see cref="OnKeyDown"/>,
    /// read once the control has handled the key (<see cref="MeetEdgeIfStayed"/>).
    /// </summary>
    private (int Caret, int Changes)? _edgeArrow;

    /// <summary>
    /// The edge sound, as in a list (AX-8.6), when the arrow met an end of the text and the control moved nothing: the
    /// caret where it was, nothing selected, the text unchanged and the focus still here. A window's own meaning of the
    /// key (a command, a handler that took it) never reaches this; a caret that moved after all (word wrap's caret at
    /// the end of a row, the conversation's held output put in first) gives no sound. Each key-down that meets the
    /// edge sounds, a held key's repeats too, as a list's do; the key itself is the control's, and NVDA reads what it
    /// reads.
    /// </summary>
    private void MeetEdgeIfStayed()
    {
        if (_edgeArrow is not { } arrow)
        {
            return;
        }

        _edgeArrow = null;
        if (!IsDisposed && Focused && SelectionLength == 0 && SelectionStart == arrow.Caret && _textChanges == arrow.Changes)
        {
            EventDoor.Raise(EventKind.Edge);
        }
    }

    // ---- the caret on its row (AX-8.9) ----

    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_SETFOCUS = 0x0007;
    private const int EM_SETSEL = 0x00B1;
    private const int EM_LINEINDEX = 0x00BB;
    private const int EM_LINELENGTH = 0x00C1;
    private const int EM_LINEFROMCHAR = 0x00C9;
    private const int EM_POSFROMCHAR = 0x00D6;

    /// <summary>The x at or below which the EDIT control parks its caret while the caret is out of the view (-20000 and thereabouts).</summary>
    private const int HiddenCaret = -10000;

    /// <summary>What last put the caret where it is (<see cref="RowCaret"/>): a key of the control's own, at a wrapped row's end or not, or a selection message.</summary>
    private CaretPut _caretPut;

    /// <summary>The selection as the last selection message or <see cref="PlaceCaret"/> left it, or as a key, a character or a click found it: what the control's own move is told by (<see cref="NoteOwnMove"/>).</summary>
    private (int Start, int Length) _placed;

    /// <summary>True while <see cref="PlaceCaret"/> runs, so that a window that tells its own selection messages from the screen reader's (<c>TranscriptView</c>) takes these for its own.</summary>
    protected bool PlacingCaret { get; private set; }

    /// <summary>
    /// Whether the caret stands at the end of a wrapped row where the user's own key left it: a window that puts the
    /// user's caret back (after it changed the text, after a notice or a search that moved it) reads this before the
    /// caret moves and hands it to <see cref="PlaceCaret"/> as <c>atRowAbove</c> (<see cref="RowCaret.KeepsRowEnd"/>).
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool CaretLeftAtRowEnd => RowCaret.KeepsRowEnd(_caretPut);

    /// <summary>
    /// The window's own move of the caret to <paramref name="position"/>, nothing selected, with the caret shown on the
    /// position's row (AX-8.9). A wrapped row's first position is the same character index as the end of the row above,
    /// and the EDIT control of Windows' common controls 6 shows a caret set there by <c>EM_SETSEL</c> at the end of the
    /// row above, wherever it came from (measured 2026-12-22, on a desktop of its own and in window script 122 of
    /// axChatCloud); its next Down then went along the row the user had just heard, to its end (the maintainer's report
    /// of 2026-12-22). So the caret is set one position further and the control's own Left brings it back, as a key
    /// does, which shows it at the row's start; Shift, Ctrl and Alt are let go in the thread's keyboard state for that
    /// one message, so that a key held as the output arrives neither selects nor moves by a word.
    /// <paramref name="atRowAbove"/> keeps the end of the row above, where the user's key left the caret, when the user
    /// left it there (<see cref="CaretLeftAtRowEnd"/>; axChatCloud FR-3.3). Every place that puts a caret in a text with
    /// nothing selected goes through here (<see cref="PlaceCaretIn"/> for one that holds a <see cref="TextBoxBase"/>).
    /// </summary>
    public void PlaceCaret(int position, bool atRowAbove = false)
    {
        if (!IsHandleCreated)
        {
            // No rows yet: the control keeps the position for its handle, and shows it as a key would there.
            Select(position, 0);
            return;
        }

        PlacingCaret = true;
        try
        {
            _caretPut = PutOnRow(position, atRowAbove);
            _placed = (SelectionStart, SelectionLength);
        }
        finally
        {
            PlacingCaret = false;
        }
    }

    /// <summary><see cref="PlaceCaret"/> for a text held as a <see cref="TextBoxBase"/> (<see cref="EditKeys"/>, <see cref="TextJump"/>, a notice's text): every text box of the bundle is this class; any other is given the position alone.</summary>
    public static void PlaceCaretIn(TextBoxBase box, int position, bool atRowAbove = false)
    {
        if (box is AxKitTextBox text)
        {
            text.PlaceCaret(position, atRowAbove);
        }
        else
        {
            box.Select(position, 0);
        }
    }

    /// <summary><see cref="PlaceCaret"/>'s move, as the conversation's view made it: what the caret was put by afterwards (<see cref="RowCaret.Placed"/>).</summary>
    private CaretPut PutOnRow(int position, bool atRowAbove)
    {
        Select(position, 0);
        if (atRowAbove || !StartsWrappedRow(position))
        {
            return RowCaret.Placed(keptAtRowEnd: atRowAbove && StartsWrappedRow(position), settled: true);
        }

        Select(position + 1, 0);
        var held = new byte[256];
        if (!User32.GetKeyboardState(held))
        {
            Select(position, 0);
            return RowCaret.Placed(keptAtRowEnd: false, settled: false);
        }

        var none = (byte[])held.Clone();
        foreach (var key in ModifierKeyCodes)
        {
            none[key] = 0;
        }

        SetKeyboardState(none);
        try
        {
            // Straight to the control's own procedure: never a key of the user's to the window's handlers or the
            // measurement of Up and Down (WndProc).
            var left = Message.Create(Handle, WM_KEYDOWN, (IntPtr)(int)Keys.Left, (IntPtr)1);
            DefWndProc(ref left);
        }
        finally
        {
            SetKeyboardState(held);
        }

        if (SelectionStart != position || SelectionLength != 0)
        {
            // Not where the key should have left it: the position at least, as before.
            Select(position, 0);
            return RowCaret.Placed(keptAtRowEnd: false, settled: false);
        }

        return RowCaret.Placed(keptAtRowEnd: false, settled: true);
    }

    /// <summary>
    /// Before the control handles a key down (AX-8.9): Up, Down, Home or End from a caret a selection message left on a
    /// wrapped row's first position, shown at the end of the row above, go from its row's start
    /// (<see cref="RowCaret.SettlesBefore"/>): the screen reader's Say all, a window's own put-back that nothing settled.
    /// A window that measures the key around the control's handling (<c>TranscriptView</c>) calls it first itself.
    /// </summary>
    protected void SettleBeforeKey(Keys key)
    {
        if (IsHandleCreated && RowCaret.SettlesBefore(_caretPut, (int)(key & Keys.KeyCode), (ModifierKeys & Keys.Control) != 0, (ModifierKeys & Keys.Alt) != 0,
            SelectionLength > 0, StartsWrappedRow(SelectionStart)))
        {
            PlaceCaret(SelectionStart);
        }
    }

    /// <summary>
    /// After the control's own key, character or click (AX-8.9): what put the caret where it is now, by where the control
    /// shows it; only while the box has the focus, since the thread's caret (<c>GetCaretPos</c>) is the focused
    /// control's, and a character sent to a box without it would be measured against another control's caret.
    /// </summary>
    private void NoteOwnMove()
    {
        var now = (Start: SelectionStart, Length: SelectionLength);
        var moved = now != _placed;
        _caretPut = RowCaret.AfterOwnMove(_caretPut, moved, moved && Focused && now.Length == 0 && StartsWrappedRow(now.Start) && CaretShownOnRow(now.Start) == false);
        _placed = now;
    }

    /// <summary>Shift, Ctrl and Alt, either side, as virtual key codes: let go for the control's own Left in <see cref="PlaceCaret"/>.</summary>
    private static readonly int[] ModifierKeyCodes = [0x10, 0x11, 0x12, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5];

    /// <summary>Whether <paramref name="position"/> is the first position of a row that continues the row above it (word wrap's break, no line break between), short of the text's end.</summary>
    protected bool StartsWrappedRow(int position)
    {
        if (position <= 0 || position >= TextLength)
        {
            return false;
        }

        var row = RowOfPosition(position);
        if (row == 0 || (int)User32.SendMessage(Handle, EM_LINEINDEX, row, IntPtr.Zero) != position)
        {
            return false;
        }

        // The row above ends right at the position when no line break stands between them (EM_LINELENGTH leaves a
        // line break out of a row's length).
        var above = (int)User32.SendMessage(Handle, EM_LINEINDEX, row - 1, IntPtr.Zero);
        return above + (int)User32.SendMessage(Handle, EM_LINELENGTH, above, IntPtr.Zero) == position;
    }

    /// <summary>The control's row of a character position, from 0 (<c>EM_LINEFROMCHAR</c>): at a wrapped row's end, the row the position starts.</summary>
    protected int RowOfPosition(int position) => (int)User32.SendMessage(Handle, EM_LINEFROMCHAR, position, IntPtr.Zero);

    /// <summary>
    /// Whether the control shows the caret on the row of <paramref name="position"/> (true), or at the end of the row
    /// above (false), the other place of the same index when the position starts a wrapped row: the caret's own point
    /// (<c>GetCaretPos</c>, the thread's caret, there while the text has the focus) against the position's point
    /// (<c>EM_POSFROMCHAR</c>, a row's start for that index) and the point of the character before it. Null when it is
    /// neither: the caret out of view, no point, or a point the control has not drawn again yet (with the redraw off
    /// during an update the caret is drawn anew at the next paint).
    /// </summary>
    protected bool? CaretShownOnRow(int position)
    {
        if (!GetCaretPos(out var caret) || caret.X <= HiddenCaret || PointOf(position) is not { } at)
        {
            return null;
        }

        if (caret.Y == at.Y)
        {
            return true;
        }

        return position > 0 && PointOf(position - 1) is { } before && caret.Y == before.Y && caret.X > before.X ? false : null;
    }

    /// <summary>The client point of a character (<c>EM_POSFROMCHAR</c>, two signed words); null when the control gives none.</summary>
    private (int X, int Y)? PointOf(int position)
    {
        var point = (long)User32.SendMessage(Handle, EM_POSFROMCHAR, position, IntPtr.Zero);
        return point == -1 ? null : ((short)(point & 0xFFFF), (short)((point >> 16) & 0xFFFF));
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct CaretPoint
    {
        public int X;
        public int Y;
    }

    /// <summary>The thread's caret's point in the client area of the window that owns it.</summary>
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCaretPos(out CaretPoint point);

    /// <summary>The thread's keyboard state set, as the control's key handling reads it: put back at once after the control's own Left in <see cref="PlaceCaret"/>.</summary>
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetKeyboardState(byte[] state);

    // ---- a move to another line by the user's own key (AX-7.9) ----

    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    /// <summary>
    /// The caret went to another line on the user's key, the text unchanged and nothing selected: an arrow, a page
    /// key, Ctrl+Home or Ctrl+End, a paragraph key, or a window's command on the key (a heading jump). Never a move the
    /// window makes off a key (AX-7). The editors play the heading sound from it when the line is a heading (AX-7.9).
    /// </summary>
    public event EventHandler? UserMovedLine;

    /// <summary>Set while a key is being handled here, so that the window's commands (PreProcessMessage) and the control's own move (WndProc) are measured once each.</summary>
    private bool _measuring;

    /// <summary>
    /// The changes of the text so far: a key that changed it moved no caret of its own, even when the length stayed
    /// (axDown's moves, which reorder lines and take the caret along: no heading sound, the move's sentence alone).
    /// </summary>
    private int _textChanges;

    protected override void OnTextChanged(EventArgs e)
    {
        _textChanges++;
        base.OnTextChanged(e);
    }

    private (int Line, int Changes) Place() => (GetLineFromCharIndex(SelectionStart), _textChanges);

    private bool Measures(int msg) => msg is WM_KEYDOWN or WM_SYSKEYDOWN && UserMovedLine is not null && !_measuring && IsHandleCreated;

    private void RaiseIfMoved((int Line, int Changes) before)
    {
        if (IsDisposed || SelectionLength != 0)
        {
            return;
        }

        var after = Place();
        if (after.Line != before.Line && after.Changes == before.Changes)
        {
            UserMovedLine?.Invoke(this, EventArgs.Empty);
        }
    }

    public override bool PreProcessMessage(ref Message msg)
    {
        if (!Measures(msg.Msg))
        {
            return base.PreProcessMessage(ref msg);
        }

        var before = Place();
        _measuring = true;
        try
        {
            return base.PreProcessMessage(ref msg);
        }
        finally
        {
            _measuring = false;
            RaiseIfMoved(before);
        }
    }

    // ---- the view with word wrap off, one character at a time (AX-8.9) ----

    private const int EM_REPLACESEL = 0x00C2, EM_SCROLLCARET = 0x00B7;

    /// <summary>Set while a message is measured for the view, so that the messages it sends itself (a key's scroll to the caret) are measured once, with it.</summary>
    private bool _keepingView;

    /// <summary>A message after which the view of a field without word wrap is kept (<see cref="EditKeys.KeepView"/>): one that can move the caret or change the text.</summary>
    private bool KeepsView(int msg) =>
        !WordWrap && Multiline && !_keepingView && IsHandleCreated
        && msg is WM_KEYDOWN or WM_SYSKEYDOWN or WM_CHAR or WM_CUT or WM_PASTE or WM_CLEAR or WM_UNDO or EM_UNDO or EM_REPLACESEL or EM_SCROLLCARET;

    /// <summary>
    /// Every message, through the view's keeping when word wrap is off (AX-8.9): the view's left edge before, the
    /// message handled, then the view scrolled from wherever the control put it, one character at a time.
    /// </summary>
    protected override void WndProc(ref Message m)
    {
        if (!KeepsView(m.Msg))
        {
            HandleMessage(ref m);
            return;
        }

        var before = EditKeys.ViewLeft(this);
        _keepingView = true;
        try
        {
            HandleMessage(ref m);
        }
        finally
        {
            _keepingView = false;
        }

        if (!IsDisposed && IsHandleCreated)
        {
            EditKeys.KeepView(this, before);
        }
    }

    /// <summary>
    /// The field changed its size (the window resized, a pane opened): with word wrap off the view is kept as after a
    /// key, the caret brought back into it one character inside the edge it went past, never left out of sight. The
    /// control's own scroll to the caret, through <see cref="WndProc"/>.
    /// </summary>
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (!WordWrap && Multiline && Focused && IsHandleCreated)
        {
            User32.SendMessage(Handle, EM_SCROLLCARET, IntPtr.Zero, IntPtr.Zero);
        }
    }

    /// <summary>AX-7.8: Enter's character, or Ctrl+Enter's, handled by the control; then "new line" when it put a line break in. AX-7.9: a key's own move to another line measured.</summary>
    private void HandleMessage(ref Message m)
    {
        if (NavigationMode && (m.Msg is WM_CUT or WM_PASTE or WM_CLEAR or WM_UNDO or EM_UNDO
            || (m.Msg == WM_CHAR && !TextModes.CharacterAllowed((char)(m.WParam.ToInt64() & 0xFFFF)))))
        {
            // AX-8.13: nothing changes the text in navigation mode. The keys are refused before they get here (the window
            // base's ProcessCmdKey); this stops what comes another way: Tab in an editor, a character a program sends,
            // one that Ctrl+Alt makes on some keyboards, the menus' Cut and Paste. The window says why with the refused
            // sound (AX-7.3c), the sound alone for a held key's repeat; a text in no window of axKit's has nowhere to
            // say it, and gives the sound alone.
            if (FindForm() is AxKitForm window)
            {
                window.RefuseInNavigationMode(AnswerKeys.IsRepeat(m));
            }
            else
            {
                EventDoor.Raise(EventKind.Refused);
            }

            return;
        }

        if (m.Msg is WM_COPY or WM_CUT)
        {
            HandleCopyOrCut(ref m);
            return;
        }

        // AX-8.6: OnKeyDown, inside the base's handling of the key-down, says whether the arrow met an edge; the control
        // has moved the caret or not once the base returns.
        var keyDown = m.Msg == WM_KEYDOWN;
        if (keyDown)
        {
            _edgeArrow = null;
        }

        // AX-8.9: a caret a selection message left on a wrapped row's first position goes to its row's start before the
        // control moves from it (SettleBeforeKey); what the control's own key, character or click did is noted after
        // (NoteOwnMove), and a selection message marks the caret as its own.
        var ownMove = m.Msg is WM_KEYDOWN or WM_CHAR or WM_LBUTTONDOWN && IsHandleCreated;
        var keptAtRowEnd = m.Msg == WM_SETFOCUS && CaretLeftAtRowEnd;
        if (ownMove)
        {
            if (keyDown)
            {
                SettleBeforeKey((Keys)(int)m.WParam);
            }

            _placed = (SelectionStart, SelectionLength);
        }

        if (Measures(m.Msg))
        {
            var before = Place();
            _measuring = true;
            try
            {
                base.WndProc(ref m);
            }
            finally
            {
                _measuring = false;
            }

            RaiseIfMoved(before);
        }
        else
        {
            base.WndProc(ref m);
            if (m.Msg == WM_CHAR && (int)m.WParam is 13 or 10 && _beforeEnter is not null)
            {
                SayIfLineBreakTyped();
            }
        }

        if (ownMove && !IsDisposed && IsHandleCreated)
        {
            NoteOwnMove();
        }
        else if (m.Msg == EM_SETSEL && IsHandleCreated)
        {
            _caretPut = CaretPut.Selection;
            _placed = (SelectionStart, SelectionLength);
        }
        else if (m.Msg == WM_SETFOCUS && IsHandleCreated)
        {
            // The focus has arrived (OnGotFocus's selection message, then the control's own taking of the focus): a
            // caret on a wrapped row's first position is shown at the end of the row above, and the control's next Down
            // goes from there. Put back at once, here, it was shown on its row and the next Down still went from the row
            // above (axDown's window script 26, 2026-12-22); so it stays the selection message's, which the next Up,
            // Down, Home or End settles (SettleBeforeKey), unless the user's own key had left it at the row's end.
            _caretPut = keptAtRowEnd ? CaretPut.KeyAtRowEnd : CaretPut.Selection;
        }

        if (keyDown)
        {
            MeetEdgeIfStayed();
        }
    }

    // ---- a copy or a cut said (AX-7.3d) ----

    private const int WM_COPY = 0x0301;

    /// <summary>Set while the control handles a cut, so that the copy it sends itself on the way is not said as a copy of its own.</summary>
    private bool _cutting;

    /// <summary>
    /// The control's own Copy or Cut, by the key, the context menu or a menu item (they all send the message), said
    /// once it is done (AX-7.3d): the word and how the text begins, "Copied: The quick brown fox, and 40 more words."
    /// (<see cref="CopySaid"/>), through the window's one announcement, with the word alone in the recent actions; the
    /// word alone in a sensitive app. Nothing is said without a selection, in a password field (Windows copies nothing
    /// there), for a message a program sent while the box is not where the user is (<see cref="UsersOwn"/>), for a
    /// copy that put nothing on the clipboard (it was held by another program) and for a cut that took nothing out
    /// (a read-only text). The caret and the selection are the control's: nothing here moves them.
    /// </summary>
    private void HandleCopyOrCut(ref Message m)
    {
        var cut = m.Msg == WM_CUT;
        if (_cutting)
        {
            // The EDIT control's cut sends the control its own copy (heard in axDown's script 23): the cut says it.
            base.WndProc(ref m);
            return;
        }

        var selected = SelectionLength > 0 && !UseSystemPasswordChar && PasswordChar == '\0' && UsersOwn ? SelectedText : null;
        var length = TextLength;
        var clipboard = PrivateClipboard.Sequence;
        _cutting = cut;
        try
        {
            base.WndProc(ref m);
        }
        finally
        {
            _cutting = false;
        }

        if (selected is null || IsDisposed)
        {
            return;
        }

        if (cut ? TextLength == length : PrivateClipboard.Sequence == clipboard)
        {
            return;
        }

        var word = cut ? CopySaid.Cut : CopySaid.Copied;
        if (FindForm() is AxKitForm window)
        {
            window.Announce(EventKind.Done, CopySaid.Line(word, selected, window.Sensitive), word, true);
        }
        else
        {
            // No window of axKit's to say whether its app is sensitive: the word alone, on the box itself.
            EventDoor.SayOn(EventKind.Done, this, CopySaid.Line(word, selected, sensitive: true), true);
        }
    }

    /// <summary>
    /// Whether a copy or cut message is the user's own: the box has the focus, or it is the window's focused control
    /// while the window's menu bar holds the keyboard (a menu item's Copy). A message sent while the user is elsewhere
    /// is not.
    /// </summary>
    private bool UsersOwn => Focused || (FindForm() is { ContainsFocus: true } form && form.ActiveControl == this);

    private void SayIfLineBreakTyped()
    {
        if (_beforeEnter is not { } before)
        {
            return;
        }

        _beforeEnter = null;
        // A handler's Enter may have closed the notice that held the field (a one-field notice's Enter answers it).
        if (IsDisposed)
        {
            return;
        }

        if (TypedLineBreak.Inserted(before.Text, before.Start, before.Length, Text, SelectionStart) && FindForm() is AxKitForm window)
        {
            window.SayTypedLineBreak();
        }
    }
}
