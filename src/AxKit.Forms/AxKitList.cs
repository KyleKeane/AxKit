using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// The bundle's list (docs/axKit/SPEC.md AX-8.6): a <see cref="ListBox"/> with what every list the user moves
/// through has, built in, so that a window gets it by making an <c>AxKitList</c> and nothing else (<c>ListTests</c> fails
/// on a plain list box in an app):
/// <list type="bullet">
/// <item>Type-to-find, File Explorer's way: letters typed within a second of each other build one prefix that
/// <see cref="TypeAhead"/> finds among the names; a run of one letter cycles through the names starting with it; Shift
/// with a letter searches backwards; a new prefix starts after a second's pause; the edge earcon when no name starts
/// with it. The list box's own one-letter jump gives way to it.</item>
/// <item>The edge earcon (the kind <see cref="EventKind.Edge"/>, raised at the door) for Up or Home on the first item and Down or End on the last,
/// where the key moves nothing and NVDA would say nothing, and after it the row the list stays on, said in axKit's
/// own words (<see cref="MeetEdge"/>).</item>
/// <item>The current row's look (AX-7.7a, <see cref="RowOutline"/>): filled while the keyboard is in the list, outlined
/// alone while it is elsewhere, so that the eye sees where the focus will land. The list draws its rows for it and
/// keeps its strings, so NVDA reads what it read before.</item>
/// </list>
/// The names are the items' texts unless the window gives others (<see cref="Names"/>: fewer when the list ends in a
/// line that is no item, such as axFile's "Not shown"). A window's own keys come first: what it handles in
/// ProcessCmdKey (Enter, Space, Delete, its letters with Ctrl) never reaches the list, and nothing is said here; NVDA
/// reads the selection.
/// </summary>
public class AxKitList : ListBox
{
    /// <summary>The pause after which typing starts a new prefix.</summary>
    public const int PauseMs = 1000;

    private string _typed = string.Empty;
    private long _typedAt;

    /// <summary>Set while type-to-find itself moves the selection, so that only another move starts a new search.</summary>
    private bool _jumping;

    public AxKitList()
    {
        IntegralHeight = false;
        // AX-7.7a: the list draws its rows, so that its current row is outlined alone while the keyboard is elsewhere.
        DrawMode = DrawMode.OwnerDrawFixed;
    }

    // ---- the current row's look (AX-7.7a, RowOutline) ----

    /// <summary>Whether the keyboard is in the list: the list has the focus, or the field it shows its matches under has it (<see cref="Field"/>).</summary>
    private bool KeyboardIn => Focused || _field?.Focused == true;

    protected override void OnDrawItem(DrawItemEventArgs e) => RowOutline.Draw(this, e, KeyboardIn);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RowOutline.FitRows(this);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        RowOutline.Redraw(this);
    }

    /// <summary>The field the list shows its matches under took the focus or lost it: the current row is drawn again.</summary>
    private void FieldFocusChanged(object? sender, EventArgs e) => RowOutline.Redraw(this);

    /// <summary>The names type-to-find searches, in the list's order; null for the items' texts. An empty list of names turns it off.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<IReadOnlyList<string>>? Names { get; set; }

    /// <summary>
    /// The list's lines made again: while the count is the same each changed line is rewritten in place, so that the
    /// selection stays and nothing but the changed line moves under NVDA, a line <paramref name="leave"/> names being
    /// left as it is; otherwise the whole list is filled again, and the caller puts the selection back. True when the
    /// lines were changed in place.
    /// </summary>
    public bool SetLines(IReadOnlyList<string> lines, Func<int, bool>? leave = null)
    {
        _filling = true;
        try
        {
            return SetLinesNow(lines, leave);
        }
        finally
        {
            _filling = false;
        }
    }

    private bool SetLinesNow(IReadOnlyList<string> lines, Func<int, bool>? leave)
    {
        if (lines.Count == Items.Count)
        {
            for (var i = 0; i < lines.Count; i++)
            {
                if (leave?.Invoke(i) != true && !string.Equals(Items[i].ToString(), lines[i], StringComparison.Ordinal))
                {
                    Items[i] = lines[i];
                }
            }

            return true;
        }

        BeginUpdate();
        Items.Clear();
        Items.AddRange(lines.Cast<object>().ToArray());
        EndUpdate();
        return false;
    }

    /// <summary>
    /// The list changed in place by <paramref name="plan"/> (<see cref="ListPatch.Plan"/>) into <paramref name="lines"/>,
    /// the new lines: its removals, then its inserts, and each line that stayed rewritten only where its text differs, as
    /// <see cref="SetLines"/> rewrites one. The selection is never set and the items never cleared, so the row selected
    /// stays the same item wherever the lines around it come and go (the item window's <c>Refill</c>); the type-ahead is
    /// left as it is. No BeginUpdate around it: the in-place path NVDA was heard silent on uses none, and a few lines
    /// need no hold on drawing.
    /// </summary>
    public void Patch(ListPatchPlan plan, IReadOnlyList<string> lines)
    {
        _filling = true;
        try
        {
            foreach (var index in plan.Removals)
            {
                Items.RemoveAt(index);
            }

            for (var i = 0; i < lines.Count; i++)
            {
                if (plan.Inserted[i])
                {
                    Items.Insert(i, lines[i]);
                }
                else if (!string.Equals(Items[i].ToString(), lines[i], StringComparison.Ordinal))
                {
                    Items[i] = lines[i];
                }
            }

            CaretToSelection();
        }
        finally
        {
            _filling = false;
        }
    }

    private const int LB_SETCARETINDEX = 0x019E;
    private const int LB_GETCARETINDEX = 0x019F;
    private const int LB_SETCURSEL = 0x0186;

    /// <summary>
    /// The list box's own caret, the line its arrow keys move from, put on the selected line where the two parted: a
    /// line inserted or removed beside the selected one moves the selection with its line and can leave the caret
    /// behind, so that Up then went from the wrong line and skipped a row or stayed (the pass with NVDA of 2026-12-18,
    /// axTask's list changed by another program; axFile's script 17 fails without this). The caret alone is asked for
    /// first; a list box of one selection that refuses that is given its own selection again, which sets both. Heard
    /// with NVDA on that day: nothing is read for it.
    /// </summary>
    private void CaretToSelection()
    {
        var selected = SelectedIndex;
        if (!IsHandleCreated || selected < 0 || CaretIndex() == selected)
        {
            return;
        }

        User32.SendMessage(Handle, LB_SETCARETINDEX, selected, IntPtr.Zero);
        if (CaretIndex() != selected)
        {
            User32.SendMessage(Handle, LB_SETCURSEL, selected, IntPtr.Zero);
        }
    }

    /// <summary>The index of the line the list box's own caret is on (LB_GETCARETINDEX).</summary>
    private int CaretIndex() => (int)User32.SendMessage(Handle, LB_GETCARETINDEX, IntPtr.Zero, IntPtr.Zero);

    /// <summary>
    /// The list filled anew: the items from <paramref name="labels"/>, each with its hidden characters made visible
    /// (text from outside is shown, never trusted), the name when one is given, the type-ahead started afresh,
    /// and the selection on <paramref name="select"/> clamped into the list, nothing selected when it is empty. The
    /// one way a list is filled (axFile's folder, the item apps' navigator, the viewer's details, the hotkey windows'
    /// matches and the views of axProcess); SetLines rewrites one in place.
    /// </summary>
    public void Fill(IEnumerable<string> labels, string? name, int select)
    {
        _filling = true;
        try
        {
            FillNow(labels, name, select);
        }
        finally
        {
            _filling = false;
        }
    }

    private void FillNow(IEnumerable<string> labels, string? name, int select)
    {
        BeginUpdate();
        Items.Clear();
        Items.AddRange(labels.Select(label => (object)DisplayText.Visible(label)).ToArray());
        EndUpdate();
        if (name is not null)
        {
            AccessibleName = name;
        }

        ResetTypeAhead();
        if (Items.Count > 0)
        {
            SelectedIndex = Math.Clamp(select, 0, Items.Count - 1);
        }
    }

    /// <summary>The next letter starts a new prefix: a window calls it when it fills the list anew (axFile's next folder).</summary>
    public void ResetTypeAhead()
    {
        _typed = string.Empty;
        _typedAt = 0;
    }

    /// <summary>A right click selects the item under the mouse and, as the button comes up, opens the window's menu for it (axFile AF-4.6, axProcess, the item apps); the keyboard's way is the window's Shift+F10.</summary>
    public void OpenMenuOnRightClick(Action open)
    {
        MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && IndexFromPoint(e.Location) is var index && index >= 0)
            {
                SelectedIndex = index;
            }
        };
        MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                open();
            }
        };
    }

    /// <summary>
    /// The focus arrived in the list from outside it (AX-7.11, framework FW-3.8): the list says so itself, through
    /// the window it is in, which holds the user's switch and plays the sound once. Every list of every window is
    /// this class, so no window has to remember it.
    /// </summary>
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        if (_field is null)
        {
            (FindForm() as AxKitForm)?.SoundOnEntry(this, EventKind.ListEntered);
        }
    }

    // ---- the list under a field that keeps the caret (framework FW-4.12) ----

    private Control? _field;

    /// <summary>
    /// The field that keeps the caret while this list shows its matches under it (the hotkey window's list and the
    /// one under a notice's field, the command palette's; docs/axStart/SPEC.md AS-D2, bundle AX-10): the list is no
    /// tab stop, a focus it is given (a click) goes back to the field, and that is no entry, so no sound of one. The
    /// field's keys move the selection through <see cref="MoveFromField"/>. Nothing typed reaches the list, so
    /// type-to-find rests; and since Space types into the field, such a list has no selection of several (the one
    /// exception to "Space selects", framework decision 7). Null, as at first, for a list the user moves in.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Control? Field
    {
        get => _field;
        set
        {
            if (_field is not null)
            {
                _field.GotFocus -= FieldFocusChanged;
                _field.LostFocus -= FieldFocusChanged;
            }

            _field = value;
            TabStop = value is null;
            if (value is not null)
            {
                value.GotFocus += FieldFocusChanged;
                value.LostFocus += FieldFocusChanged;
            }
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        RowOutline.Redraw(this);
        _field?.Focus();
    }

    /// <summary>
    /// The list under a field filled anew: the matches, or the one line <paramref name="nothing"/> when there are
    /// none, named <paramref name="name"/> ("Programs, 3"), the selection on <paramref name="select"/>.
    /// </summary>
    public void FillMatches(IReadOnlyList<string> labels, string nothing, string name, int select) =>
        Fill(labels.Count > 0 ? labels : [nothing], name, select);

    /// <summary>How many rows the list shows at once: the step of Page Down and Page Up from the field.</summary>
    [System.ComponentModel.Browsable(false)]
    public int PageRows => Math.Max(1, ClientSize.Height / Math.Max(1, ItemHeight));

    /// <summary>
    /// The selection moved from the field to <paramref name="target"/>, kept within the <paramref name="count"/>
    /// matches, and the row it is on returned for the window to say. At an end nothing moves and the edge sound
    /// comes first, the row said all the same, so that the last thing heard is the position and not the typed text
    /// (AS-3.3, AX-10.4). With no match (the list holds the one line that says so) the sound of nothing found, and -1.
    /// </summary>
    public int MoveFromField(int target, int count)
    {
        if (count <= 0)
        {
            EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);
            return -1;
        }

        target = Math.Clamp(target, 0, count - 1);
        if (target == SelectedIndex)
        {
            EventDoor.Raise(EventKind.Edge);
        }
        else
        {
            SelectForCommand(target);
        }

        return target;
    }

    /// <summary>Any move of the selection but the search's own (an arrow, a command, the list filled anew) starts a new search, as in File Explorer: a letter typed just after it never continues the letters before (else "s", then keys, then "b" within the second would search "sb").</summary>
    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        if (!_jumping)
        {
            ResetTypeAhead();
        }

        base.OnSelectedIndexChanged(e);
        if (_userKey > 0 && !_filling)
        {
            UserMovedSelection?.Invoke(this, EventArgs.Empty);
            // AX-7.14: once the burst of keys is handled, the row the list rests on is sent to NVDA again.
            Resting.SelectionChanged(keyed: true);
        }
    }

    private RestingRow? _resting;

    /// <summary>The list's last word after a burst of keys (AX-7.14, <see cref="RestingRow"/>).</summary>
    private RestingRow Resting => _resting ??= new RestingRow(this, index => AccessibilityNotifyClients(AccessibleEvents.Focus, index));

    /// <summary>
    /// <paramref name="say"/> done once the keys of a burst are handled, once per burst (AX-7.14): the hotkey windows'
    /// list under the field and the command palette say the row they rest on then, in place of once per key.
    /// </summary>
    public void AtRest(Action say) => Resting.AtRest(say);

    // ---- a move by the user's own key (AX-7.9) ----

    /// <summary>How deep this list is in handling a key: the window's commands (through <see cref="PreProcessMessage"/>, where the form's ProcessCmdKey runs) and the list box's own move (<see cref="WndProc"/>).</summary>
    private int _userKey;

    /// <summary>Set while <see cref="Fill"/>, <see cref="SetLines"/> or <see cref="Patch"/> fills the list, whose own selection is never the user's move.</summary>
    private bool _filling;

    /// <summary>
    /// The selection moved on the user's key in this list: an arrow, a page key, Home or End, type-to-find, or a
    /// window's command that selected another row (a section jump); never a fill, a refill or a move the window makes
    /// off a key (AX-7: the window moves nothing on its own). The item apps play the heading sound from it (AX-7.9).
    /// </summary>
    public event EventHandler? UserMovedSelection;

    private const int WM_KEYDOWN = 0x0100;
    private const int WM_CHAR = 0x0102;
    private const int WM_SYSKEYDOWN = 0x0104;

    private static bool IsKey(int msg) => msg is WM_KEYDOWN or WM_CHAR or WM_SYSKEYDOWN;

    /// <summary>
    /// Selects a row for a window's command the user asked for (a section jump), as its key would: the move is the
    /// user's (<see cref="UserMovedSelection"/>) also when the command came from the menu, the command palette or a
    /// run through axKit Tools, where no key passes through this list. Otherwise axTask's Previous section, run so,
    /// would land on a heading without the heading sound its key plays.
    /// </summary>
    public void SelectForCommand(int index)
    {
        _userKey++;
        try
        {
            SelectedIndex = index;
        }
        finally
        {
            _userKey--;
        }
    }

    public override bool PreProcessMessage(ref Message msg)
    {
        if (!IsKey(msg.Msg))
        {
            return base.PreProcessMessage(ref msg);
        }

        // AX-7.14: here the key is the message the thread took last, so its wait for the window is read here.
        Resting.KeyTaken(msg.Msg, msg.WParam);
        _userKey++;
        try
        {
            return base.PreProcessMessage(ref msg);
        }
        finally
        {
            _userKey--;
        }
    }

    private const int WM_DESTROY = 0x0002;

    /// <summary>
    /// The list's handle destroyed, again when Windows Forms' own release of its items' accessible objects meets a
    /// change: as it disconnects each item from UI Automation, a screen reader reading the list can make a new item
    /// object, and the walk over them throws "Collection was modified" before anything else of the close was done
    /// (met in axTerminal's recent commands with NVDA listening, 2026-11-24; ListBox.ReleaseUiaProvider in
    /// Control.WmDestroy). The close is simply run again; a third failure is thrown.
    /// </summary>
    private void Destroy(ref Message m)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                base.WndProc(ref m);
                return;
            }
            catch (InvalidOperationException ex) when (attempt < 3 && ex.StackTrace?.Contains("ReleaseUiaProvider", StringComparison.Ordinal) == true)
            {
                Log.Info($"A list's accessible items changed as it closed, closed again ({attempt}): {ex.Message}");
            }
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_DESTROY)
        {
            Destroy(ref m);
            return;
        }

        if (!IsKey(m.Msg))
        {
            base.WndProc(ref m);
            return;
        }

        _repeat = AnswerKeys.IsRepeat(m);
        _userKey++;
        try
        {
            base.WndProc(ref m);
        }
        finally
        {
            _userKey--;
        }
    }

    /// <summary>Whether the key message the list handles is the repeat of a key held down (<see cref="AnswerKeys.IsRepeat"/>).</summary>
    private bool _repeat;

    /// <summary>Whether a repeat of a held key met an end of the list: the row is said once, when the key is let go.</summary>
    private bool _heldAtEdge;

    /// <summary>
    /// A key met an end of the list and moved nothing: the edge sound, and the row the list stays on said in axKit's
    /// own words at rest (AX-8.6; <see cref="RestingRow.EdgeMet"/>), so that the user hears where they are and not
    /// the sound alone. A press says the row; the repeats of a held key play the sound and say nothing, each would
    /// cut the one before, and the row is said once when the key is let go (<see cref="OnKeyUp"/>).
    /// </summary>
    private void MeetEdge()
    {
        EventDoor.Raise(EventKind.Edge);
        if (_repeat)
        {
            _heldAtEdge = true;
        }
        else
        {
            Resting.EdgeMet();
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (_heldAtEdge)
        {
            _heldAtEdge = false;
            Resting.EdgeMet();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Modifiers != Keys.None)
        {
            return;
        }

        if (Items.Count == 0)
        {
            // A list that holds nothing is at both its ends: the same earcon, never silence (the maintainer's
            // report of 2026-11-22: Up and Down in an empty list of axTask made no sound, and NVDA has nothing to read).
            if (e.KeyCode is Keys.Up or Keys.Down or Keys.Home or Keys.End)
            {
                EventDoor.Raise(EventKind.Edge);
            }

            return;
        }

        if (SelectedIndex < 0)
        {
            return;
        }

        // The key moves nothing at an end: the earcon instead of silence (axFile's AF-3.6, every list), and the row.
        if ((e.KeyCode is Keys.Up or Keys.Home && SelectedIndex == 0) || (e.KeyCode is Keys.Down or Keys.End && SelectedIndex == Items.Count - 1))
        {
            MeetEdge();
        }
    }

    // ---- the rename in place (AX-8.7) ----

    private AxKitTextBox? _renameBox;
    private Action<string>? _renameCommit;
    private Action? _renameEnded;

    /// <summary>Whether a rename box shows over the selected item.</summary>
    public bool Renaming => _renameBox is { Visible: true };

    /// <summary>
    /// F2 in every list whose items can be renamed: a box named "New name" over the selected item with
    /// <paramref name="text"/>, its first <paramref name="selectLength"/> characters selected (a file's name before
    /// its extension). Enter calls <paramref name="commit"/> with the text, which checks it and calls
    /// <see cref="EndRename"/> when it is taken (it stays open on a refusal the window says); Escape, or the focus
    /// leaving the box, ends it with the name kept. <paramref name="ended"/> is called whenever the box closes.
    /// </summary>
    public void BeginRename(string text, int selectLength, Action<string> commit, Action? ended = null, string name = "New name")
    {
        if (SelectedIndex < 0 || Renaming)
        {
            return;
        }

        if (_renameBox is null)
        {
            _renameBox = new AxKitTextBox { Visible = false, AccessibleName = "New name", BorderStyle = BorderStyle.FixedSingle, Font = Font };
            _renameBox.KeyDown += OnRenameKey;
            _renameBox.Leave += (_, _) => EndRename();
            Controls.Add(_renameBox);
        }

        // AX-7.11: the rename box is a field, and says so itself as the focus enters it (AxKitTextBox.OnEnter).
        _renameCommit = commit;
        _renameEnded = ended;
        // "New name" for a rename; a new item's title typed in place has a name of its own (axTask's Ctrl+N).
        _renameBox.AccessibleName = name;
        _renameBox.Bounds = GetItemRectangle(SelectedIndex);
        _renameBox.Text = text;
        // The selection goes before the focus: a text box that gets the focus selects everything unless one was set.
        _renameBox.Select(0, Math.Clamp(selectLength, 0, text.Length));
        _renameBox.Visible = true;
        _renameBox.BringToFront();
        _renameBox.Select();
    }

    /// <summary>The rename box closed, the focus back on the list first, so that hiding the box does not send it somewhere of WinForms' choosing.</summary>
    public void EndRename()
    {
        if (_renameBox is not { Visible: true } box)
        {
            return;
        }

        _renameCommit = null;
        var ended = _renameEnded;
        _renameEnded = null;
        if (!IsDisposed && Visible && !Focused)
        {
            Select();
        }

        box.Visible = false;
        ended?.Invoke();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        RowOutline.FitRows(this);
        if (_renameBox is not null)
        {
            _renameBox.Font = Font;
        }
    }

    /// <summary>Enter and Escape in the box are the box's own, as a notice's field's.</summary>
    private void OnRenameKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyData == Keys.Return)
        {
            e.SuppressKeyPress = true;
            _renameCommit?.Invoke(_renameBox!.Text.Trim());
        }
        else if (e.KeyData == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            EndRename();
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e.Handled || char.IsControl(e.KeyChar))
        {
            return;
        }

        var names = Names?.Invoke() ?? Items.Cast<object>().Select(item => item.ToString() ?? string.Empty).ToList();
        if (names.Count == 0)
        {
            return;
        }

        var now = Environment.TickCount64;
        var fresh = now - _typedAt > PauseMs || _typed.Length == 0;
        if (fresh && e.KeyChar == ' ')
        {
            // A space continues a name ("windows event") but never starts a search: it is a window's key (a list's
            // mark) that may still arrive as a character.
            return;
        }

        e.Handled = true;
        _typed = fresh ? e.KeyChar.ToString() : _typed + e.KeyChar;
        _typedAt = now;
        // Shift with a letter searches backwards; with a digit or a sign it only makes another character.
        var backward = char.IsLetter(e.KeyChar) && (ModifierKeys & Keys.Shift) != 0;
        var index = TypeAhead.Find(names, _typed, SelectedIndex, backward);
        if (index >= 0)
        {
            _jumping = true;
            SelectedIndex = index;
            _jumping = false;
        }
        else
        {
            EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);
        }
    }
}
