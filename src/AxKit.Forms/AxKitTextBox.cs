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
/// AX-8.6). <c>TextBoxTests</c> fails on a plain <c>TextBox</c> made in an app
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
    /// a notice's field) keeps it.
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
