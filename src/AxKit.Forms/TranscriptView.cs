using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Core.Transcript;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The read-only transcript view (axChatCloud's conversation, axTerminal's terminal). Mirrors the visible transcript
/// lines into a native multi-line edit control with minimal edits, keeps the user's caret on the content it was on,
/// and adds NVDA-style single-key navigation with the keys the window hands in (<see cref="TranscriptKeys"/>;
/// docs/axTerminal/SPEC.md §5). The requirement numbers below are axChatCloud's.
/// </summary>
public sealed class TranscriptView : AxKitTextBox
{
    private const int WM_SETREDRAW = 0x000B;
    private const int EM_LINEINDEX = 0x00BB;
    private const int EM_LINELENGTH = 0x00C1;
    private const int EM_GETLINE = 0x00C4;
    private const int EM_LINEFROMCHAR = 0x00C9;
    private const int EM_POSFROMCHAR = 0x00D6;

    /// <summary>The x at or below which the EDIT control parks its caret while the caret is out of the view (-20000 and thereabouts).</summary>
    private const int HiddenCaret = -10000;

    /// <summary>
    /// How long output is held back after a key press while the view has focus. The screen reader reads the caret
    /// line in several steps after a key (find the caret, find its line, fetch the text); text that shifts between
    /// those steps makes it read the wrong line. NVDA waits up to 100 ms for the caret to move before it reads.
    /// </summary>
    private const int NavigationHoldMs = 250;

    /// <summary>
    /// How long output is held back after the caret was moved by something other than a key or the view itself: NVDA's
    /// continuous reading (Say all) moves the caret from sentence to sentence as it reads, a second or more apart, and
    /// output applied between two of its moves would change the text under the range it was reading and cut the
    /// reading off (docs/axKit/development-environment.md section 5; axChatCloud FR-3.3). Output waits while the
    /// reading goes on and comes this long after it stops; a key press ends the wait.
    /// </summary>
    private const int ReaderHoldMs = 4000;

    private const int EM_SETSEL = 0x00B1;

    /// <summary>The window's keys for the view: the quick keys and the rest (AX-8.3), given once at construction.</summary>
    private readonly TranscriptKeys _keys;

    /// <summary>The lines the caret left through a jump, oldest first, for Backspace (FR-3.12); the cap keeps a long session from holding every jump.</summary>
    private readonly List<Line> _jumpHistory = [];
    private const int JumpHistoryLimit = 100;

    private readonly TranscriptMirror _mirror = new();
    private readonly System.Windows.Forms.Timer _hold = new();
    private IReadOnlyList<Line>? _pending;
    private IReadOnlyList<Line>? _lines;
    private long _lastKeyTick = long.MinValue / 2;

    /// <summary>When the caret was last moved from outside the view (<see cref="WndProc"/>): the screen reader's own move.</summary>
    private long _lastReaderTick = long.MinValue / 2;

    /// <summary>Set while the view moves the selection itself (<see cref="OwnSelect"/>), so that its own selection message is never taken for the reader's.</summary>
    private bool _applying;

    /// <summary>How often the self-check found the control's text apart from the mirror's in this run (<see cref="PutWholeText"/>).</summary>
    private int _faults;

    /// <summary>When the last update that changed the text ended (<see cref="Apply"/>), a <see cref="Stopwatch"/> timestamp; null before the first.</summary>
    private long? _lastApplyEnded;

    /// <summary>How long that last update took, in milliseconds.</summary>
    private int _lastApplyTook;

    /// <summary>How long the longest update that changed the text took since the last log line of an arrow key (<see cref="MeasureArrowKey"/>).</summary>
    private int _longestApplyTook;

    /// <summary>How many updates changed the text in this run, so that one while a key is handled is seen (<see cref="MeasureArrowKey"/>).</summary>
    private int _applies;

    /// <summary>Set by the view's own move of the caret to a line (<see cref="MoveTo"/>), cleared at each Up or Down measured (<see cref="MeasureArrowKey"/>).</summary>
    private bool _jumped;

    /// <summary>The Up and Down keys measured since the last log line of one (<see cref="MeasureArrowKey"/>), so that the line can say "1 of 400".</summary>
    private int _arrowKeys;

    /// <param name="keys">The window's keys for the view, from its key table.</param>
    /// <param name="accessibleName">What NVDA calls the view: "Conversation" in axChatCloud, "Terminal" in axTerminal.</param>
    public TranscriptView(TranscriptKeys keys, string accessibleName)
    {
        _keys = keys;
        Multiline = true;
        ReadOnly = true;
        WordWrap = true;
        ScrollBars = ScrollBars.Vertical;
        AcceptsTab = false;
        HideSelection = false;
        MaxLength = 0;
        BackColor = SystemColors.Window;
        ForeColor = SystemColors.WindowText;
        AccessibleName = accessibleName;
        _hold.Tick += (_, _) =>
        {
            _hold.Stop();
            if (_pending is { } lines)
            {
                _pending = null;
                Sync(lines);
            }
        };
    }

    /// <summary>Escape was pressed: the window moves focus to the message field.</summary>
    public event Action? EscapePressed;

    /// <summary>Enter was pressed on a line: its display number (from 1), the display line count and its full text (FR-2.9).</summary>
    public event Action<int, int, string>? LineChosen;

    /// <summary>m was pressed on a line (or Navigate → Bookmark this line): the window has the model bookmark it, or take the bookmark away (FR-3.9).</summary>
    public event Action<Line>? BookmarkToggled;

    /// <summary>
    /// True while a notice hides the view that the user was reading (D23): the caret then stays on its line as if
    /// the view still had the focus, instead of following the newest output, so that closing the notice returns to
    /// the same place.
    /// </summary>
    [System.ComponentModel.DefaultValue(false)]
    public bool KeepCaret { get; set; }

    /// <summary>The # markers of the heading lines in the text (axChatCloud FR-4.6a); the window re-syncs after a change.</summary>
    [System.ComponentModel.DefaultValue(true)]
    public bool ShowMarkers { get => _mirror.ShowMarkers; set => _mirror.ShowMarkers = value; }

    /// <summary>Speaks text through a UI Automation notification without moving focus (FR-7.1). Returns false when unsupported.</summary>
    public bool Announce(EventKind kind, string text, bool interrupt) => EventDoor.SayOn(kind, this, text, interrupt);

    /// <summary>Alt+3, or Navigate → Latest response (FR-5): focuses the view and puts the caret on the newest output marker; `No response yet` when there is none.</summary>
    public void JumpToLatestResponse()
    {
        Focus();
        for (var i = _mirror.LineCount - 1; i >= 0; i--)
        {
            if (Stops(_keys.Response, i))
            {
                MoveTo(i);
                return;
            }
        }

        Announce(EventKind.NothingFound, $"No {_keys.Response.Name} yet", true);
    }

    /// <summary>m, or Navigate → Bookmark this line: focuses the view and bookmarks the caret's line, or takes its bookmark away (FR-3.9).</summary>
    public void ToggleBookmark()
    {
        Focus();
        if (_mirror.LineCount == 0)
        {
            Announce(EventKind.NothingFound, "Empty", true);
            return;
        }

        BookmarkToggled?.Invoke(_mirror.LineAt(_mirror.LineIndexAt(SelectionStart)));
    }

    /// <summary>Navigate → Next or Previous bookmark: focuses the view and jumps as k or Shift+K would.</summary>
    public void JumpToBookmark(bool backward)
    {
        Focus();
        Jump(_keys.Bookmark, backward);
    }

    /// <summary>
    /// Focuses the view and moves the caret to the next (or previous) line containing the text, wrapping around at
    /// the ends (FR-3.7). The line is announced, prefixed when the search wrapped; "Not found" when nothing matches.
    /// </summary>
    public void Find(string text, bool backward)
    {
        Focus();
        var current = _mirror.LineCount == 0 ? 0 : _mirror.LineIndexAt(SelectionStart);
        var index = _mirror.Find(text, current, backward, out var column, out var wrapped);
        if (index < 0)
        {
            Announce(EventKind.NothingFound, $"Not found: {text}", true);
            return;
        }

        MoveTo(index, column, wrapped ? (backward ? "From the end, " : "From the top, ") : string.Empty);
    }

    /// <summary>
    /// Brings the control in line with the model's visible lines using as few edits as possible. Right after a key
    /// press in the focused view the update waits until the keys stop, so that the screen reader reads a line that
    /// holds still (see <see cref="NavigationHoldMs"/>), and while text is selected it waits until the selection is
    /// gone, so that what is read or copied never changes underneath (FR-3.11); the lines are the model's live list,
    /// so nothing is lost.
    /// </summary>
    public void Sync(IReadOnlyList<Line> lines)
    {
        _lines = lines;
        var now = Environment.TickCount64;
        var sinceKey = now - _lastKeyTick;
        var sinceReader = now - _lastReaderTick;
        var keyHold = sinceKey < NavigationHoldMs;
        var readerHold = sinceReader < ReaderHoldMs && !keyHold;
        if (Focused && (keyHold || readerHold || SelectionLength > 0))
        {
            _pending = lines;
            _hold.Stop();
            // The rest of the hold after a key, or after the reader's last move; a whole hold while a selection holds the
            // output, since only a key, which restarts the hold, changes that (a remainder of 1 ms would spin the UI
            // thread).
            _hold.Interval = keyHold ? (int)Math.Max(1, NavigationHoldMs - sinceKey)
                : readerHold ? (int)Math.Max(1, ReaderHoldMs - sinceReader)
                : NavigationHoldMs;
            _hold.Start();
            return;
        }

        Apply(lines);
    }

    /// <summary>The lines put into the control now, whatever holds them back: <see cref="Sync"/>'s second half.</summary>
    private void Apply(IReadOnlyList<Line> lines)
    {
        var began = Stopwatch.GetTimestamp();
        _pending = null;
        var selectionStart = SelectionStart;
        var selectionEnd = selectionStart + SelectionLength;
        var focused = Focused || KeepCaret;
        if (focused)
        {
            PlaceReadingBreak(selectionStart);
        }
        else
        {
            _mirror.ClearBreaks();
        }

        var length = _mirror.Length;
        var update = _mirror.Update(lines);
        if (!update.Changed)
        {
            return;
        }

        // Where the user's caret is shown, before the edits move it: at the end of the row above when End left it there
        // on a wrapped row (the same index as the next row's start), which the caret's restore below keeps.
        var atRowAbove = Focused && selectionEnd == selectionStart && CaretShownOnRow(selectionStart) == false;
        SendMessage(Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
        try
        {
            // The self-check (FR-3.3a): every edit is placed by an offset into the text the edits before it made, so
            // one that lands elsewhere, or not whole, would put every later one in a wrong place for the rest of the
            // session. The control's length is asked before the first edit and after each, and after each the caret,
            // which the control leaves behind what it put in; all are single messages that copy nothing.
            var actual = TextLength;
            var fault = actual == length ? null : $"before the edits it was {actual} characters long, not {length}";
            for (var i = 0; i < update.Edits.Count && fault is null; i++)
            {
                var edit = update.Edits[i];
                OwnSelect(edit.Start, edit.OldLength);
                SelectedText = edit.Text;
                length += edit.Text.Length - edit.OldLength;
                var caret = SelectionStart;
                actual = TextLength;
                if (actual != length || caret != edit.Start + edit.Text.Length || SelectionLength != 0)
                {
                    fault = $"edit {i + 1} of {update.Edits.Count}, {edit.OldLength} characters at {edit.Start} to become {edit.Text.Length}, " +
                        $"left it {actual} characters long, not {length}, with the caret at {caret}, not {edit.Start + edit.Text.Length}";
                }
            }

            if (fault is not null)
            {
                PutWholeText(fault);
            }

            if (focused)
            {
                // The caret stays on the transcript line and column it was on (FR-3.3), wherever that line moved, and on
                // its row (PlaceCaret).
                var start = update.MapPosition(selectionStart);
                var end = update.MapPosition(selectionEnd);
                if (end > start)
                {
                    OwnSelect(start, end - start);
                }
                else
                {
                    PlaceCaret(start, atRowAbove);
                }
            }
            else if (_mirror.LineCount > 0)
            {
                PlaceCaret(_mirror.StartAt(_mirror.LineCount - 1));
            }
        }
        finally
        {
            SendMessage(Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
            Invalidate();
        }

        // Without the focus the caret now sits on the newest line: keep the window showing it, as a terminal would.
        // With it, an edit above the caret (the oldest lines let go at the cap) leaves the view at the edit, at the
        // top, and the control's next Up or Down then went from the view and not from the caret, so the key landed
        // near the top whatever line it left (window script 106 of axChatCloud, 2026-12-20). The caret is brought
        // back into view, which moves nothing while it is in view.
        ScrollCaretIntoView();

        // For the measure of an arrow key (MeasureArrowKey): when this update of the text ended and how long it took.
        _lastApplyEnded = Stopwatch.GetTimestamp();
        _lastApplyTook = (int)Stopwatch.GetElapsedTime(began, _lastApplyEnded.Value).TotalMilliseconds;
        _longestApplyTook = Math.Max(_longestApplyTook, _lastApplyTook);
        _applies++;
    }

    /// <summary>
    /// Reading breaks (FR-3.10). When the caret sits on the last screen row of the text, the reader has heard
    /// everything there is, so the end is marked: what Claude appends next is rendered on a line of its own, and
    /// Down Arrow reads only that. Once the caret has left the display line that holds the breaks, the line is
    /// joined up again.
    /// </summary>
    private void PlaceReadingBreak(int caret)
    {
        if (_mirror.LineCount == 0)
        {
            return;
        }

        var index = _mirror.LineIndexAt(caret);
        if (_mirror.HasBreaks && _mirror.BreakDisplayLine != _mirror.DisplayLineOf(index))
        {
            _mirror.ClearBreaks();
        }

        var lastRow = (int)SendMessage(Handle, EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero) - 1;
        if (index == _mirror.LineCount - 1 && GetLineFromCharIndex(caret) >= lastRow)
        {
            _mirror.BreakAtEnd(caret - _mirror.StartAt(index));
        }
    }

    /// <summary>Whether the caret is on the control's last row, where Down has nowhere to go.</summary>
    private bool OnLastRow() =>
        GetLineFromCharIndex(SelectionStart) >= (int)SendMessage(Handle, EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero) - 1;

    /// <summary>A key press moved the caret: give the view a chance to join up a line the reader has left.</summary>
    private void SyncAfterKey()
    {
        if (_mirror.HasBreaks && _pending is null && _lines is not null)
        {
            _pending = _lines;
            _hold.Stop();
            _hold.Interval = NavigationHoldMs;
            _hold.Start();
        }
    }

    /// <summary>
    /// The way out when the control's text is not what the edits should have made of it (the self-check in
    /// <see cref="Sync"/> and on taking the focus, FR-3.3a): one log line that says how it differed, numbers only and
    /// never the conversation's words, and the whole mirrored text put in the control in one message, which depends
    /// on no selection. The caller puts the caret back. Never the way a frame is shown: on a long conversation it
    /// wraps every row again.
    /// </summary>
    private void PutWholeText(string fault)
    {
        // Twenty lines a run tell what there is to tell; a fault at every frame must not fill the log.
        if (++_faults <= 20)
        {
            Log.Error($"{AccessibleName}: the view's text was not the transcript's: {fault}. The whole text was put in again");
        }

        _applying = true;
        try
        {
            Text = _mirror.Rendering();
        }
        finally
        {
            _applying = false;
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        // The text box puts the caret back as the focus arrives (AxKitTextBox), with a selection message: the view's
        // own, never the reader's Say all, which would hold the output four seconds after every move into the
        // conversation (the NVDA pass of 2026-12-02: k did not find a bookmark just announced).
        _applying = true;
        try
        {
            base.OnGotFocus(e);
        }
        finally
        {
            _applying = false;
        }

        // The whole text checked against the mirror's as the reader comes to it (FR-3.3a): text that stands in a wrong
        // place with the right length passes the lengths of the self-check in Sync. One copy of the text, about a
        // millisecond at 20 000 lines, at a moment that is no frame; the caret stays at its position.
        if (_mirror.FirstDifference(Text) is var at && at >= 0)
        {
            var start = SelectionStart;
            var selected = SelectionLength;
            var was = TextLength;
            PutWholeText($"on taking the focus it differed from character {at} on, {was} characters long, not {_mirror.Length}");
            var kept = Math.Min(start, _mirror.Length);
            if (selected > 0)
            {
                OwnSelect(kept, Math.Min(selected, _mirror.Length - kept));
            }
            else
            {
                PlaceCaret(kept);
            }
        }

        // Output that arrived while the view was unfocused moved the caret without the view following (Sync).
        ScrollCaretIntoView();
    }

    /// <summary>The view's own move of the selection, told apart from the screen reader's in <see cref="WndProc"/>.</summary>
    private void OwnSelect(int start, int length)
    {
        _applying = true;
        try
        {
            Select(start, length);
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>
    /// The view's own move of the caret to <paramref name="position"/>, nothing selected, with the caret shown on the
    /// position's row. A wrapped row's first position is the same character index as the end of the row above, and the
    /// EDIT control of Windows' common controls 6 shows a caret set there by <c>EM_SETSEL</c> at the end of the row
    /// above, wherever it came from (measured 2026-12-22, on a desktop of its own and in window script 122 of
    /// axChatCloud); its next Down then went along the row the user had just heard, to its end (the maintainer's report
    /// of 2026-12-22). So the caret is set one position further and the control's own Left brings it back, as a key
    /// does, which shows it at the row's start; Shift, Ctrl and Alt are let go in the thread's keyboard state for that
    /// one message, so that a key held as the output arrives neither selects nor moves by a word.
    /// <paramref name="atRowAbove"/> keeps the end of the row above, where End left the caret, when the user left it
    /// there (axChatCloud FR-3.3).
    /// </summary>
    private void PlaceCaret(int position, bool atRowAbove = false)
    {
        OwnSelect(position, 0);
        if (atRowAbove || !StartsWrappedRow(position))
        {
            return;
        }

        OwnSelect(position + 1, 0);
        var held = new byte[256];
        if (!GetKeyboardState(held))
        {
            OwnSelect(position, 0);
            return;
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
            OwnSelect(position, 0);
        }
    }

    /// <summary>Shift, Ctrl and Alt, either side, as virtual key codes: let go for the control's own Left in <see cref="PlaceCaret"/>.</summary>
    private static readonly int[] ModifierKeyCodes = [0x10, 0x11, 0x12, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5];

    /// <summary>Whether <paramref name="position"/> is the first position of a row that continues the row above it (word wrap's break, no line break between), short of the text's end.</summary>
    private bool StartsWrappedRow(int position)
    {
        if (position <= 0 || position >= TextLength)
        {
            return false;
        }

        var row = RowOfPosition(position);
        if (row == 0 || (int)SendMessage(Handle, EM_LINEINDEX, row, IntPtr.Zero) != position)
        {
            return false;
        }

        // The row above ends right at the position when no line break stands between them (EM_LINELENGTH leaves a
        // line break out of a row's length).
        var above = (int)SendMessage(Handle, EM_LINEINDEX, row - 1, IntPtr.Zero);
        return above + (int)SendMessage(Handle, EM_LINELENGTH, above, IntPtr.Zero) == position;
    }

    /// <summary>
    /// A selection set from outside the view, outside a key's hold, is the screen reader's: NVDA's Say all moves the
    /// caret as it reads. Output then waits for the reading (<see cref="ReaderHoldMs"/>). The view's own moves go through
    /// <see cref="OwnSelect"/>; a key's go within its hold.
    /// </summary>
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == EM_SETSEL && !_applying && Focused && Environment.TickCount64 - _lastKeyTick >= NavigationHoldMs)
        {
            _lastReaderTick = Environment.TickCount64;
        }

        if (m.Msg == WM_KEYDOWN && (Keys)(int)m.WParam is Keys.Up or Keys.Down && ModifierKeys == Keys.None && Focused)
        {
            MeasureArrowKey(ref m);
            return;
        }

        base.WndProc(ref m);
    }

    /// <summary>
    /// Up or Down with no modifier, handled by the control as ever (<c>base.WndProc</c>: <see cref="OnKeyDown"/>, then
    /// the control's own caret move) with what the key met measured around it, in numbers alone, and one log line for a
    /// key worth reading afterwards (<see cref="ArrowKeyNote"/>; axChatCloud FR-13.2), so that the minute the maintainer
    /// heard the same line twice can be read and not guessed. Nothing of the key changes: every message sent here only
    /// asks the control (the caret's position, its rows, a row's start and length, the text's length), and the line is
    /// written off the UI thread, so that the screen reader's read after the key never waits for the file.
    /// </summary>
    private void MeasureArrowKey(ref Message m)
    {
        var waited = ArrowKeyNote.Waited(GetMessageTime(), Environment.TickCount);
        var started = Stopwatch.GetTimestamp();
        var positionBefore = SelectionStart;
        var rowBefore = RowOfPosition(positionBefore);
        var caretRowBefore = CaretRow();
        var shownBefore = CaretShownOnRow(positionBefore);
        var rowsBefore = RowCount();
        var lengthBefore = RowLength(rowBefore);
        var aboveLength = rowBefore > 0 ? RowLength(rowBefore - 1) : 0;
        var held = _pending is not null;
        var breaks = _mirror.HasBreaks;
        var linesBelow = _mirror.LineCount == 0 ? 0 : _mirror.LineCount - 1 - _mirror.LineIndexAt(positionBefore);
        int? sinceUpdate = _lastApplyEnded is { } ended ? (int)Stopwatch.GetElapsedTime(ended, started).TotalMilliseconds : null;
        var applies = _applies;

        base.WndProc(ref m);

        var handled = (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        var positionAfter = SelectionStart;
        var rowAfter = RowOfPosition(positionAfter);

        // The caret's row within its transcript line, by the control's rows of the line's first and last position.
        var (lineRow, lineRows) = (1, 1);
        if (_mirror.LineCount > 0)
        {
            var index = _mirror.LineIndexAt(positionAfter);
            var firstRow = RowOfPosition(_mirror.StartAt(index));
            var lastRow = RowOfPosition(_mirror.StartAt(index) + _mirror.RenderedColumn(index, _mirror.TextAt(index).Length));
            (lineRow, lineRows) = (rowAfter - firstRow + 1, lastRow - firstRow + 1);
        }

        var jumped = _jumped;
        _jumped = false;
        var note = new ArrowKeyNote(
            Down: (Keys)(int)m.WParam == Keys.Down,
            WaitedMs: waited,
            HandledMs: handled,
            PositionBefore: positionBefore,
            PositionAfter: positionAfter,
            RowBefore: rowBefore,
            RowAfter: rowAfter,
            CaretRowBefore: caretRowBefore,
            CaretRowAfter: CaretRow(),
            ShownOnRowBefore: shownBefore,
            ShownOnRowAfter: CaretShownOnRow(positionAfter),
            RowAboveLength: aboveLength,
            RowsBefore: rowsBefore,
            RowsAfter: RowCount(),
            AtRowStartAfter: positionAfter == (int)SendMessage(Handle, EM_LINEINDEX, rowAfter, IntPtr.Zero),
            RowLengthBefore: lengthBefore,
            RowLengthAfter: RowLength(rowAfter),
            OutputHeld: held,
            SinceUpdateMs: sinceUpdate,
            UpdateTookMs: _lastApplyTook,
            UpdateDuring: _applies != applies,
            TextLength: TextLength,
            Breaks: breaks,
            LinesBelow: linesBelow,
            Jumped: jumped,
            LineRow: lineRow,
            LineRows: lineRows,
            LongestUpdateMs: _longestApplyTook);
        _arrowKeys++;
        if (note.Reasons().Count == 0)
        {
            return;
        }

        var line = $"{AccessibleName}: {note.Line(_arrowKeys)}";
        _arrowKeys = 0;
        _longestApplyTook = 0;
        _ = Task.Run(() => Log.Info(line));
    }

    /// <summary>The control's row of a character position, from 0 (<c>EM_LINEFROMCHAR</c>): at a wrapped row's end, the row the position starts.</summary>
    private int RowOfPosition(int position) => (int)SendMessage(Handle, EM_LINEFROMCHAR, position, IntPtr.Zero);

    /// <summary>The row the control itself says the caret is on (<c>EM_LINEFROMCHAR</c> of -1, the caret's line).</summary>
    private int CaretRow() => (int)SendMessage(Handle, EM_LINEFROMCHAR, -1, IntPtr.Zero);

    /// <summary>
    /// Whether the control shows the caret on the row of <paramref name="position"/> (true), or at the end of the row
    /// above (false), the other place of the same index when the position starts a wrapped row: the caret's own point
    /// (<c>GetCaretPos</c>, the thread's caret, there while the view has the focus) against the position's point
    /// (<c>EM_POSFROMCHAR</c>, a row's start for that index) and the point of the character before it. Null when it is
    /// neither: the caret out of view, no point, or a point the control has not drawn again yet (with the redraw off
    /// during an update the caret is drawn anew at the next paint).
    /// </summary>
    private bool? CaretShownOnRow(int position)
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
        var point = (long)SendMessage(Handle, EM_POSFROMCHAR, position, IntPtr.Zero);
        return point == -1 ? null : ((short)(point & 0xFFFF), (short)((point >> 16) & 0xFFFF));
    }

    /// <summary>The control's row count (<c>EM_GETLINECOUNT</c>).</summary>
    private int RowCount() => (int)SendMessage(Handle, EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero);

    /// <summary>The length of a row of the control, without its line break (<c>EM_LINELENGTH</c> of the row's first position).</summary>
    private int RowLength(int row) => (int)SendMessage(Handle, EM_LINELENGTH, SendMessage(Handle, EM_LINEINDEX, row, IntPtr.Zero), IntPtr.Zero);

    /// <summary>
    /// The edit control's own scroll-to-caret. WinForms' <c>ScrollToCaret</c> first fetches the whole text to see
    /// whether it is empty, a copy of the entire conversation on every call.
    /// </summary>
    private void ScrollCaretIntoView() => SendMessage(Handle, EM_SCROLLCARET, IntPtr.Zero, IntPtr.Zero);

    /// <summary>
    /// The view's letter keys (the bookmark key, the line number key and the quick keys) are taken here, once the
    /// window's own commands have passed the key by, and handled as <see cref="OnKeyDown"/> handles them. A key taken
    /// at this stage never becomes a typed character: taken only in <see cref="OnKeyDown"/>, the character would be
    /// made and thrown away, and NVDA, saying typed characters, would say the letter before the line of every jump
    /// (the maintainer's report; heard in the pass of 2026-12-06). <see cref="OnKeyDown"/> keeps them for a key that
    /// reaches the control without passing here (a key message sent to it).
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (base.ProcessCmdKey(ref msg, keyData))
        {
            return true;
        }

        if (!IsLetterCommand(keyData))
        {
            return false;
        }

        OnKeyDown(new KeyEventArgs(keyData));
        return true;
    }

    /// <summary>Whether <see cref="OnKeyDown"/> takes this key as the bookmark key, the line number key or a quick key: the same conditions as there.</summary>
    private bool IsLetterCommand(Keys keyData)
    {
        var code = keyData & Keys.KeyCode;
        var modifiers = keyData & Keys.Modifiers;
        if (code == _keys.BookmarkToggle && modifiers == Keys.None)
        {
            return true;
        }

        return (modifiers & (Keys.Control | Keys.Alt)) == 0
            && (code == _keys.LineNumber || _keys.QuickKeys.Any(key => key.Key == code));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == _keys.BookmarkToggle && e.Modifiers == Keys.None)
        {
            // Before the hold stamp: the caret stays on its line, so the bookmark line may appear at once.
            e.Handled = e.SuppressKeyPress = true;
            ToggleBookmark();
            return;
        }

        // Down on the last row while output waits (the hold after a key, or the wait for the reader): the caret would
        // have nowhere to go, NVDA would read the same line again, and a second Down would be needed once the held line
        // came in (the maintainer's report of 2026-11-25). What waits is put in first, before the key moves the caret,
        // so that the text changes before NVDA reads and not while it does.
        if (e.KeyCode == Keys.Down && e.Modifiers == Keys.None && _pending is { } held && OnLastRow())
        {
            _hold.Stop();
            Apply(held);
            Log.Info($"{AccessibleName}: Down at the end with output held: the held output was put in first");
        }

        _lastKeyTick = Environment.TickCount64;
        SyncAfterKey();
        if (e.KeyCode == _keys.Escape)
        {
            e.Handled = e.SuppressKeyPress = true;
            if (SelectionLength > 0)
            {
                // A selection is cleared first (FR-3.11); the caret goes back to where the selection began, on its row.
                PlaceCaret(SelectionStart);
                Announce(EventKind.Changed, "Selection cleared", true);
                return;
            }

            EscapePressed?.Invoke();
            return;
        }

        if (e.KeyData == _keys.CopySelection && SelectionLength > 0)
        {
            e.Handled = e.SuppressKeyPress = true;
            CopySelection();
            return;
        }

        if (!e.Control && !e.Alt)
        {
            if (e.KeyCode == _keys.Enter && !e.Shift)
            {
                e.Handled = e.SuppressKeyPress = true;
                ChooseLine();
                return;
            }

            if (e.KeyCode is BundleKeys.PageUp or BundleKeys.PageDown && !e.Shift)
            {
                e.Handled = e.SuppressKeyPress = true;
                Page(e.KeyCode == Keys.PageDown ? 1 : -1);
                return;
            }

            if (e.KeyCode == _keys.JumpBack && !e.Shift)
            {
                e.Handled = e.SuppressKeyPress = true;
                JumpBack();
                return;
            }

            if (e.KeyCode == _keys.LineNumber)
            {
                e.Handled = e.SuppressKeyPress = true;
                AnnounceLineNumber();
                return;
            }

            foreach (var key in _keys.QuickKeys)
            {
                if (key.Key == e.KeyCode)
                {
                    e.Handled = e.SuppressKeyPress = true;
                    Jump(key, e.Shift);
                    return;
                }
            }
        }

        base.OnKeyDown(e);
    }

    /// <summary>
    /// Ctrl+C with a selection (FR-3.11): the selected text goes to the clipboard and the result is spoken, the word
    /// and how the text begins (docs/axKit/SPEC.md AX-7.3d, <see cref="CopySaid"/>), the word alone in a sensitive app;
    /// said on the view, never among the recent actions.
    /// </summary>
    private void CopySelection()
    {
        try
        {
            var selected = SelectedText;
            AxClipboard.SetText(selected);
            Announce(EventKind.Done, CopySaid.Line(CopySaid.Copied, selected, FindForm() is not AxKitForm { Sensitive: false }), true);
        }
        catch (ExternalException)
        {
            Announce(EventKind.Failed, "Could not copy. Try again", true);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hold.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Jump(QuickKey key, bool backward)
    {
        var step = backward ? -1 : 1;
        if (_mirror.LineCount > 0)
        {
            var current = _mirror.LineIndexAt(SelectionStart);
            for (var i = current + step; i >= 0 && i < _mirror.LineCount; i += step)
            {
                if (Stops(key, i))
                {
                    MoveTo(i);
                    return;
                }
            }
        }

        Announce(EventKind.NothingFound, $"No {(backward ? "previous" : "next")} {key.Name}", true);
    }

    /// <summary>Whether a quick key stops at a line: the line matches, and the rule about the line before it holds.</summary>
    private bool Stops(QuickKey key, int index) =>
        key.Matches(_mirror.LineAt(index)) && (key.Previous is null || index == 0 || key.Previous(_mirror.LineAt(index), _mirror.LineAt(index - 1)));

    /// <summary>
    /// Ctrl+Alt with a quick key letter (FR-5, D36): every line that key would stop at, from the caret's line to the
    /// end of the conversation, spoken as one notification with the text each jump would say, wrapped rows joined;
    /// a paragraph is read whole, its lines down to the next blank line, so that a list is heard entire. The caret
    /// stays. False for a letter that is no quick key.
    /// </summary>
    public bool ReadToEnd(Keys letter)
    {
        var key = _keys.QuickKeys.FirstOrDefault(k => k.Key == letter);
        if (key is null)
        {
            return false;
        }

        var text = new StringBuilder();
        if (_mirror.LineCount > 0)
        {
            for (var i = _mirror.LineIndexAt(SelectionStart); i < _mirror.LineCount; i++)
            {
                if (!Stops(key, i))
                {
                    continue;
                }

                Utterance.Append(text, SpokenText(i, whole: true), joinedToPrevious: false);
                for (var j = i + 1; key.ReadsWhole && j < _mirror.LineCount && key.Matches(_mirror.LineAt(j)) && !Stops(key, j); j++)
                {
                    // The rest of the paragraph. A row wrapped under the one before is in that one's display text already.
                    if (!_mirror.LineAt(j).JoinedToPrevious)
                    {
                        Utterance.Append(text, _mirror.DisplayTextAt(j), joinedToPrevious: false);
                    }
                }
            }
        }

        Announce(text.Length == 0 ? EventKind.NothingFound : EventKind.Landed, text.Length == 0 ? $"No next {key.Name}" : text.ToString(), true);
        return true;
    }

    /// <summary>
    /// Page Up and Page Down move the caret by one screen of wrapped rows, then to the very start or end, the edge sound there
    /// (<see cref="EditKeys.Page"/>, shared with the message field). The line left is remembered for Backspace (FR-3.12)
    /// when the caret moved. The screen reader reads the new row itself, so nothing is announced here.
    /// </summary>
    private void Page(int direction)
    {
        var from = _mirror.LineCount == 0 ? null : _mirror.LineAt(_mirror.LineIndexAt(SelectionStart));
        if (!EditKeys.Page(this, direction))
        {
            // At the start or the end of the conversation already (the last press goes to the very end).
            EventDoor.Raise(EventKind.Edge);
            return;
        }

        // The page lands on a row's start by the control's selection message, which shows a wrapped row's start at the
        // end of the row above (PlaceCaret).
        PlaceCaret(SelectionStart);
        if (from is not null)
        {
            RememberJump(from);
        }
    }

    /// <summary>The l key: the transcript line the caret is on, spoken only on request. Joined wrapped rows count once.</summary>
    private void AnnounceLineNumber()
    {
        if (_mirror.LineCount == 0)
        {
            Announce(EventKind.NothingFound, "Empty", true);
            return;
        }

        var index = _mirror.LineIndexAt(SelectionStart);
        Announce(EventKind.Said, $"Line {_mirror.DisplayLineOf(index) + 1} of {_mirror.DisplayLineCount}", true);
    }

    /// <summary>Enter, and the bar's Context item for it: hands the caret's line, as the reader sees it (joined rows as one), to the window to quote in the message.</summary>
    public void ChooseLine()
    {
        if (ChosenLine() is not { } line)
        {
            Announce(EventKind.NothingFound, "Empty", true);
            return;
        }

        LineChosen?.Invoke(line.Number, line.Count, line.Text);
    }

    /// <summary>
    /// The line <see cref="ChooseLine"/> hands on, as the reader sees it (joined rows as one, a line a reading break
    /// split whole), with its number and the count; null in an empty view. The one place the chosen line is read: the
    /// question a run through axKit Tools asks names what this gives, so that the question and the field never part.
    /// </summary>
    public (int Number, int Count, string Text)? ChosenLine()
    {
        if (_mirror.LineCount == 0)
        {
            return null;
        }

        var index = _mirror.LineIndexAt(SelectionStart);
        return (_mirror.DisplayLineOf(index) + 1, _mirror.DisplayLineCount, _mirror.DisplayTextAt(index));
    }

    /// <summary>
    /// The caret's line as the reader sees it (joined rows as one), or null in an empty view: for a window whose
    /// command acts on the line you are on without taking it anywhere (axCalc's answer of that line in other bases).
    /// </summary>
    public string? CaretLineText() => ChosenLine()?.Text;

    /// <summary>
    /// Backspace: the caret goes back to the line it left at the last jump, one jump per press (FR-3.12). A line that
    /// is no longer shown is skipped.
    /// </summary>
    private void JumpBack()
    {
        while (_jumpHistory.Count > 0)
        {
            var line = _jumpHistory[^1];
            _jumpHistory.RemoveAt(_jumpHistory.Count - 1);
            var index = _mirror.IndexOf(line);
            if (index >= 0)
            {
                MoveTo(index, prefix: "Back to ", remember: false);
                return;
            }
        }

        Announce(EventKind.Edge, "Nothing to go back to", true);
    }

    /// <summary>Records the caret's line before a jump moves it away (FR-3.12).</summary>
    private void RememberJump()
    {
        if (_mirror.LineCount > 0)
        {
            RememberJump(_mirror.LineAt(_mirror.LineIndexAt(SelectionStart)));
        }
    }

    /// <summary>Records <paramref name="line"/> as the one a jump left (FR-3.12); the newest entry is not repeated.</summary>
    private void RememberJump(Line line)
    {
        if (_jumpHistory.Count > 0 && ReferenceEquals(_jumpHistory[^1], line))
        {
            return;
        }

        _jumpHistory.Add(line);
        if (_jumpHistory.Count > JumpHistoryLimit)
        {
            _jumpHistory.RemoveAt(0);
        }
    }

    /// <summary>Puts the caret on a visible line (at the start, or at a column), scrolls to it and announces its text. Every jump is remembered for Backspace unless it is the way back itself.</summary>
    private void MoveTo(int index, int column = 0, string prefix = "", bool remember = true)
    {
        if (remember)
        {
            RememberJump();
        }

        _jumped = true;
        PlaceCaret(_mirror.StartAt(index) + _mirror.RenderedColumn(index, column));
        ScrollCaretIntoView();
        if (!Announce(EventKind.Landed, prefix + SpokenText(index, whole: false), true))
        {
            // No UI Automation notifications: select the line so the screen reader reports the selection.
            OwnSelect(_mirror.StartAt(index), _mirror.RenderedColumn(index, _mirror.TextAt(index).Length));
        }
    }

    /// <summary>
    /// What a jump to a line says: its text (`blank` when empty), a heading with its level, a bookmark with the line
    /// it marks. <paramref name="whole"/> takes the rows wrapped under the line as well, as the reader sees them;
    /// otherwise only the row the caret is on, as the edit control wraps it, which is what Up and Down read, so that
    /// Down after a jump goes on with the next row instead of repeating it (asked 2026-10-23).
    /// </summary>
    private string SpokenText(int index, bool whole)
    {
        var line = _mirror.LineAt(index);
        var text = whole ? _mirror.DisplayTextAt(index) : RowAt(SelectionStart);
        if (line.HeadingLevel > 0)
        {
            // The # marker is for the eye and the export; the ear gets the level instead.
            text = text.TrimStart('#').TrimStart(' ');
        }

        if (text.Length == 0)
        {
            text = "blank";
        }

        if (line.HeadingLevel > 0)
        {
            text += $" heading level {line.HeadingLevel}";
        }

        if (line.Kind == LineKind.Bookmark && index + 1 < _mirror.LineCount)
        {
            // The bookmark stands in front of the line it marks: say that line too, so one k press tells where it is.
            var marked = whole ? _mirror.DisplayTextAt(index + 1) : RowAt(_mirror.StartAt(index + 1));
            text += ", " + (marked.Length == 0 ? "blank" : marked);
        }

        return text;
    }

    /// <summary>The text of the edit control's row that holds <paramref name="position"/>, without its line break.</summary>
    private string RowAt(int position)
    {
        var row = SendMessage(Handle, EM_LINEFROMCHAR, position, IntPtr.Zero);
        var start = SendMessage(Handle, EM_LINEINDEX, row, IntPtr.Zero);
        var length = (int)SendMessage(Handle, EM_LINELENGTH, start, IntPtr.Zero);
        if (length <= 0)
        {
            return "";
        }

        // EM_GETLINE takes the buffer's size in its first character and does not end the text with a null.
        var buffer = new char[Math.Max(length, 1)];
        buffer[0] = (char)length;
        var copied = (int)SendLineMessage(Handle, EM_GETLINE, row, buffer);
        return new string(buffer, 0, Math.Clamp(copied, 0, length)).TrimEnd('\r', '\n');
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")]
    private static extern IntPtr SendLineMessage(IntPtr hWnd, int msg, IntPtr wParam, [In, Out] char[] buffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct CaretPoint
    {
        public int X;
        public int Y;
    }

    /// <summary>The thread's caret's point in the client area of the window that owns it.</summary>
    [DllImport("user32.dll")]
    private static extern bool GetCaretPos(out CaretPoint point);

    /// <summary>The thread's keyboard state set, as the control's key handling reads it: put back at once after the control's own Left in <see cref="PlaceCaret"/>.</summary>
    [DllImport("user32.dll")]
    private static extern bool SetKeyboardState(byte[] state);
}
