using System.Runtime.InteropServices;
using AxKit.Core;
using AxKit.Core.Events;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// The bundle's keys of a text field (AX-8.2, AX-8.19), the same in every field of every window: Page Up and Page Down
/// one screen at a time and to the ends (Page); Ctrl+Up and Ctrl+Down by logical line, Ctrl+Shift+Up and
/// Ctrl+Shift+Down by paragraph, Ctrl+Page Up and Ctrl+Page Down to the paragraph's start and end (Move); Alt+Enter a
/// new line after the paragraph and Alt+Shift+Enter one at the end of the field (NewLine); and with word wrap off the
/// view kept one character at a time (KeepView). The control's own keys do none of it: Page scrolls a row and
/// leaves the caret, Ctrl+Up scrolls and leaves the caret, and the view jumps by a large part of its width. The
/// definitions are <see cref="TextUnits"/> and <see cref="NoWrapView"/> in Core, where they are tested.
/// <see cref="AxKitTextBox"/> calls Handle from its own KeyDown and KeepView from its WndProc, and nothing else does
/// (<c>TextBoxTests</c>).
/// </summary>
public static class EditKeys
{
    /// <summary>
    /// The F1 texts' line of these keys, from the table, written once (AX-8.19): <paramref name="editable"/> adds the
    /// new line keys, which a text that cannot be edited does not have.
    /// </summary>
    public static string KeysLine(bool editable) =>
        $"{BundleKeys.Text(BundleKeys.LineUp)} and {BundleKeys.Text(BundleKeys.LineDown)} go to the start of the previous or the next line, the whole line however word wrap shows it; "
        + $"{BundleKeys.Text(BundleKeys.ParagraphUp)} and {BundleKeys.Text(BundleKeys.ParagraphDown)} to the previous or the next paragraph, the lines up to a blank line; "
        + $"{BundleKeys.Text(BundleKeys.ParagraphStart)} and {BundleKeys.Text(BundleKeys.ParagraphEnd)} to the start or the end of the paragraph you are in."
        + (editable ? " " + NewLineKeysLine : string.Empty);

    /// <summary>The F1 texts' words of the line keys alone, for a text whose parent is not the paragraph (axDown's and axPreview's headings, <see cref="MarkdownKeys.KeysLine"/>).</summary>
    public static string LineKeysLine =>
        $"{BundleKeys.Text(BundleKeys.LineUp)} and {BundleKeys.Text(BundleKeys.LineDown)} go to the start of the previous or the next line, the whole line however word wrap shows it.";

    /// <summary>The F1 texts' words of the new line keys (AX-8.19), for a text that can be edited.</summary>
    public static string NewLineKeysLine =>
        $"{BundleKeys.Text(BundleKeys.NewLineAfterParagraph)} adds a new line after the paragraph and {BundleKeys.Text(BundleKeys.NewLineAtEnd)} one at the end, the cursor on it.";

    public static void Handle(object? sender, KeyEventArgs e)
    {
        if (sender is not TextBoxBase box)
        {
            return;
        }

        if (e.KeyData is BundleKeys.PageUp or BundleKeys.PageDown)
        {
            if (!Page(box, e.KeyCode == Keys.PageDown ? 1 : -1))
            {
                // At the start or the end already: nothing further that way (AX-8.6's edge sound, as in a list).
                EventDoor.Raise(EventKind.Edge);
            }
        }
        else if (e.KeyData is BundleKeys.NewLineAfterParagraph or BundleKeys.NewLineAtEnd)
        {
            NewLine(box, e.KeyData == BundleKeys.NewLineAtEnd);
        }
        else if (!Move(box, e.KeyData))
        {
            // A field of one line has no lines and paragraphs: its other keys are the control's.
            return;
        }

        e.Handled = e.SuppressKeyPress = true;
    }

    // ---- Page Up and Page Down ----
    // Page Up and Page Down for the conversation and the message field (FR-2.1, FR-5). The caret moves by one
    // screen of wrapped rows, counted from the caret rather than from whatever is scrolled into view, and lands on the
    // first or last row when less than a screen is left; it goes to the start of its new row, and the view scrolls with
    // it so that the row keeps its place on screen. The edit control's own keys scroll the view by a page and keep the
    // caret on the same screen row instead, which strands the caret when its row is off screen, never reaches the first
    // or last row, and does nothing at all while the text fits the control. The screen reader reads the new row itself;
    // nothing is announced here.

    private const int EM_LINESCROLL = 0x00B6;
    private const int EM_GETFIRSTVISIBLELINE = 0x00CE;
    private const int EM_CHARFROMPOS = 0x00D7;

    /// <summary>
    /// Moves the caret one screen of rows down (<paramref name="direction"/> 1) or up (-1); on the last (first) row,
    /// to the end (start) of the text, so that repeated presses always get there; in a field of one line, there at
    /// once (the maintainer's ask of 2026-11-23). False when it was at the end (start) already and stays.
    /// </summary>
    public static bool Page(TextBoxBase box, int direction)
    {
        if (!box.Multiline)
        {
            return ToEnd(box, direction);
        }

        var handle = box.Handle;
        var lineCount = (int)SendMessage(handle, EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero);
        var first = (int)SendMessage(handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
        // The row at the bottom edge of the control, or the last row of the text when that ends higher up. The row
        // is the high word of the reply, 16 bits, so it is the row modulo 65 536: its distance from the first visible
        // row is right as long as a screen is shorter than that, where the row itself is wrong past 65 536 rows. The
        // low word's character index is only good below 64K characters.
        var bottomPoint = (IntPtr)((Math.Max(0, box.ClientSize.Height - 1) << 16) | 1);
        var atBottom = (int)SendMessage(handle, EM_CHARFROMPOS, IntPtr.Zero, bottomPoint);
        var rows = atBottom == -1 ? 0 : (((atBottom >> 16) & 0xFFFF) - (first & 0xFFFF)) & 0xFFFF;
        var last = first + rows;
        var page = Math.Max(1, rows);
        var caretRow = box.GetLineFromCharIndex(box.SelectionStart);
        var target = Math.Clamp(caretRow + direction * page, 0, Math.Max(0, lineCount - 1));
        if (target == caretRow)
        {
            // On the first or last row already: the start or the end of the text, once more.
            return ToEnd(box, direction);
        }

        // The row's start shown on that row, not at the end of the row above (AxKitTextBox.PlaceCaret, AX-8.9).
        AxKitTextBox.PlaceCaretIn(box, box.GetFirstCharIndexFromLine(target));
        // Scroll so that the row keeps its place on screen, or to the top when it was scrolled out of view. The scroll
        // is explicit because the control's own scroll-to-caret is ignored while it does not have the focus.
        var offset = caretRow >= first && caretRow <= last ? caretRow - first : 0;
        var now = (int)SendMessage(handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
        SendMessage(handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)(Math.Max(0, target - offset) - now));
        SendMessage(handle, EM_SCROLLCARET, IntPtr.Zero, IntPtr.Zero);
        return true;
    }

    /// <summary>The caret to the end (<paramref name="direction"/> 1) or the start (-1) of the text; false when it is there already, nothing selected.</summary>
    private static bool ToEnd(TextBoxBase box, int direction)
    {
        var target = direction > 0 ? box.TextLength : 0;
        if (box.SelectionStart == target && box.SelectionLength == 0)
        {
            return false;
        }

        AxKitTextBox.PlaceCaretIn(box, target);
        if (box.IsHandleCreated)
        {
            SendMessage(box.Handle, EM_SCROLLCARET, IntPtr.Zero, IntPtr.Zero);
        }

        return true;
    }

    // ---- lines and paragraphs (AX-8.19) ----
    // Ctrl+Up and Ctrl+Down go to the start of the previous or next logical line, everything between two line breaks:
    // with word wrap on, Up and Down go by the row shown. Ctrl+Shift+Up and Ctrl+Shift+Down go to the start of the
    // previous or next paragraph, Ctrl+Page Up and Ctrl+Page Down to the start and the end of the one the caret is in.
    // The EDIT control's own Ctrl+Up and Ctrl+Down scroll the view one row and leave the caret where it is, as
    // Notepad's do, which a screen reader, reading at the caret after the key, reports as the same text again. NVDA
    // reads the line itself after Ctrl+Up and Ctrl+Down, its own keys for a move by paragraph; the other four are no
    // move keys of NVDA's, so the line reached is said here, one announcement. Where nothing moves, the edge sound.

    private const int EM_SETSEL = 0x00B1;

    /// <summary>
    /// The caret to where a line, paragraph or paragraph edge key goes in a field of several lines; false for any other
    /// key or a field of one line, which the key is left to. Also from navigation mode (<c>AxKitForm.TakeNavigationKey</c>).
    /// </summary>
    public static bool Move(TextBoxBase box, Keys key)
    {
        if (!box.Multiline || key is not (BundleKeys.LineUp or BundleKeys.LineDown or BundleKeys.ParagraphUp
            or BundleKeys.ParagraphDown or BundleKeys.ParagraphStart or BundleKeys.ParagraphEnd))
        {
            return false;
        }

        // One copy of the text, on a key press (never per frame: it is about a millisecond at 20 000 lines).
        var text = box.Text;
        var caret = SelectionEnds(box).Caret;
        var target = key switch
        {
            BundleKeys.LineUp => TextUnits.PreviousLine(text, caret),
            BundleKeys.LineDown => TextUnits.NextLine(text, caret),
            BundleKeys.ParagraphUp => TextUnits.PreviousParagraph(text, caret),
            BundleKeys.ParagraphDown => TextUnits.NextParagraph(text, caret),
            BundleKeys.ParagraphStart => TextUnits.ParagraphStart(text, caret),
            _ => TextUnits.ParagraphEnd(text, caret),
        };
        if (target is not int to || (to == caret && box.SelectionLength == 0))
        {
            EventDoor.Raise(EventKind.Edge);
            return true;
        }

        // A logical line's start and a paragraph's end are never a wrapped row's first position, but the caret goes
        // through the one place all the same (AxKitTextBox.PlaceCaret, AX-8.9).
        AxKitTextBox.PlaceCaretIn(box, to);
        SendMessage(box.Handle, EM_SCROLLCARET, IntPtr.Zero, IntPtr.Zero);
        if (key is not (BundleKeys.LineUp or BundleKeys.LineDown))
        {
            (box.FindForm() as AxKitForm)?.Announce(TextUnits.LineWords(text, to), true);
        }

        return true;
    }

    /// <summary>
    /// Alt+Enter (<paramref name="atEnd"/> false) or Alt+Shift+Enter: the caret after the paragraph, or at the end of
    /// the field, and a line break put in there where <see cref="TextUnits.NewLine"/> says, through the control's own
    /// replace, so that one Ctrl+Z takes it out; then one announcement, "New line 8" or "Empty line 8". A field of one
    /// line and a text that cannot be edited say so and change nothing; navigation mode refuses the key before this.
    /// </summary>
    public static void NewLine(TextBoxBase box, bool atEnd)
    {
        var window = box.FindForm() as AxKitForm;
        if (!box.Multiline || box.ReadOnly)
        {
            window?.Refuse(box.Multiline ? TextUnits.ReadOnlyText : TextUnits.OneLineField);
            return;
        }

        var place = TextUnits.NewLine(box.Text, SelectionEnds(box).Caret, atEnd);
        AxKitTextBox.PlaceCaretIn(box, place.Caret);
        if (place.Insert && box is TextBox field)
        {
            // TextBox's Paste of a text replaces the selection and keeps the control's undo (SelectedText's setter clears it).
            field.Paste("\r\n");
        }

        SendMessage(box.Handle, EM_SCROLLCARET, IntPtr.Zero, IntPtr.Zero);
        var line = TextLines.Position(box.Text, box.SelectionStart).Line;
        window?.Announce(TextUnits.NewLineWords(place.Insert, line, atEnd), true);
    }

    /// <summary>
    /// The selection's two ends as the user made them: where it began (the anchor) and where the caret is; the same
    /// place twice when nothing is selected. For a window that changes a text under a selection and puts it back
    /// (axTerminal's screen view at each frame, with <see cref="Select"/>).
    /// </summary>
    public static (int Anchor, int Caret) SelectionEnds(TextBoxBase box)
    {
        var start = box.SelectionStart;
        var end = start + box.SelectionLength;
        return start == end || CaretAtEnd(box, start) ? (start, end) : (end, start);
    }

    /// <summary>
    /// Selects from the anchor to the caret, the caret at the second place whichever of the two is lower, so that Shift
    /// with an arrow goes on from where the user was; the same place twice is a caret with nothing selected, put through
    /// <see cref="AxKitTextBox.PlaceCaret"/> (AX-8.9).
    /// </summary>
    public static void Select(TextBoxBase box, int anchor, int caret)
    {
        if (anchor == caret)
        {
            AxKitTextBox.PlaceCaretIn(box, caret);
            return;
        }

        SendMessage(box.Handle, EM_SETSEL, (IntPtr)anchor, (IntPtr)caret);
    }

    /// <summary>
    /// Whether the caret is at the end of the selection rather than at its start. The control keeps the anchor to
    /// itself, but it draws the caret at the active end: a caret that is not where the selection's first character
    /// is drawn is at the end.
    /// </summary>
    private static bool CaretAtEnd(TextBoxBase box, int start)
    {
        if (!GetCaretPos(out var caret))
        {
            return true;
        }

        var first = box.GetPositionFromCharIndex(start);
        return Math.Abs(caret.X - first.X) > 2 || Math.Abs(caret.Y - first.Y) > 2;
    }

    // ---- the view with word wrap off, one character at a time (AX-8.9, the maintainer's ask of 2026-11-30) ----
    // The EDIT control with word wrap off (ES_AUTOHSCROLL) scrolls by a large part of its width when the caret passes
    // an edge, and has no setting for its step. So the view's left edge is measured before a message that can move the
    // caret or the text (a key, a character, a paste, an undo, a scroll to the caret) and, once the control has done its
    // work, the view is scrolled back from wherever the control put it to where NoWrapView says, in whole steps of the
    // control's own unit (EM_LINESCROLL; ScrollUnit, as Windows measures the font, not its average character width),
    // then measured again and stepped once more while the caret is outside it. The caret never moves (root rule 1).

    private const int EM_GETRECT = 0x00B2;
    private const int EM_POSFROMCHAR = 0x00D6;
    private const int WM_GETFONT = 0x0031;

    /// <summary>How far the view is scrolled from the lines' start, in pixels: 0 with nothing scrolled or no text.</summary>
    internal static int ViewLeft(TextBoxBase box) => box.TextLength == 0 ? 0 : FormatRect(box).Left - CharacterX(box, 0);

    /// <summary>After a message that may have moved the view (<see cref="AxKitTextBox"/>'s WndProc): the view kept where <see cref="NoWrapView.Scroll"/> says, measured from <paramref name="leftBefore"/>.</summary>
    internal static void KeepView(TextBoxBase box, int leftBefore)
    {
        if (!box.Focused || box.TextLength == 0 || !GetCaretPos(out var caret))
        {
            return;
        }

        var rect = FormatRect(box);
        var leftAfter = rect.Left - CharacterX(box, 0);
        if (leftAfter == leftBefore && caret.X >= rect.Left && caret.X < rect.Right)
        {
            // The common case, a key or a replaced row that left the view alone with the caret in it: nothing to read
            // or scroll (axTerminal's screen view replaces rows many times a frame).
            return;
        }

        if (caret.X <= HiddenCaret)
        {
            // The control left the caret out of sight (it parks it far off): nothing to measure it by.
            return;
        }

        var width = rect.Right - rect.Left;
        var at = caret.X - rect.Left + leftAfter;
        var steps = NoWrapView.Scroll(leftBefore, leftAfter, at, width, ScrollUnit(box));
        if (steps != 0)
        {
            SendMessage(box.Handle, EM_LINESCROLL, (IntPtr)steps, IntPtr.Zero);
        }

        // The view measured again: should the control's step differ from the unit worked out (a font Windows measures
        // another way), one more step at a time until the caret is in the view, never left outside it.
        for (var i = 0; i < 4; i++)
        {
            var left = ViewLeft(box);
            var outside = NoWrapView.Outside(left, at, width);
            if (outside == 0)
            {
                return;
            }

            SendMessage(box.Handle, EM_LINESCROLL, (IntPtr)outside, IntPtr.Zero);
            if (ViewLeft(box) == left)
            {
                // At the end of the scroll range already: nothing further that way.
                return;
            }
        }
    }

    /// <summary>The x the EDIT control parks its caret at while the caret is out of the view (-20000 and thereabouts).</summary>
    private const int HiddenCaret = -10000;

    /// <summary>
    /// The view of a focused field without word wrap, for the window checks (the automation channel's state): its first
    /// column, counted from 1 in the control's own scroll steps (<see cref="ScrollUnit"/>, not the font's average
    /// character width), and the whole characters between the caret and its right edge
    /// (<see cref="NoWrapView.Room"/>, -1 for a caret outside the view); null for a field that wraps or has no focus.
    /// </summary>
    internal static (int First, int Room)? View(TextBoxBase box)
    {
        if (!box.Multiline || box.WordWrap || !box.Focused || !GetCaretPos(out var caret))
        {
            return null;
        }

        var unit = Math.Max(1, ScrollUnit(box));
        var rect = FormatRect(box);
        var left = ViewLeft(box);
        return ((left / unit) + 1, NoWrapView.Room(left, caret.X - rect.Left + left, rect.Right - rect.Left, unit));
    }

    /// <summary>The client x of a character, from EM_POSFROMCHAR's low word, a signed number.</summary>
    private static int CharacterX(TextBoxBase box, int index) =>
        (short)((long)SendMessage(box.Handle, EM_POSFROMCHAR, (IntPtr)index, IntPtr.Zero) & 0xFFFF);

    private static RECT FormatRect(TextBoxBase box)
    {
        SendRect(box.Handle, EM_GETRECT, IntPtr.Zero, out var rect);
        return rect;
    }

    /// <summary>
    /// The control's own step of EM_LINESCROLL across (<see cref="NoWrapView.Unit"/>), read from its font as Windows
    /// reads it: not the font's average character width for a proportional font; 0 when it cannot be read.
    /// </summary>
    internal static int ScrollUnit(TextBoxBase box)
    {
        var dc = GetDC(box.Handle);
        if (dc == IntPtr.Zero)
        {
            return 0;
        }

        try
        {
            var font = SendMessage(box.Handle, WM_GETFONT, IntPtr.Zero, IntPtr.Zero);
            var old = font == IntPtr.Zero ? IntPtr.Zero : SelectObject(dc, font);
            var unit = 0;
            if (GetTextMetricsW(dc, out var metrics))
            {
                // TMPF_FIXED_PITCH set means a proportional font (the bit's name says the opposite).
                var proportional = (metrics.tmPitchAndFamily & TMPF_FIXED_PITCH) != 0;
                var letters = proportional && GetTextExtentPoint32W(dc, NoWrapView.Letters, NoWrapView.Letters.Length, out var size) ? size.X : 0;
                unit = NoWrapView.Unit(proportional, metrics.tmAveCharWidth, letters);
            }

            if (old != IntPtr.Zero)
            {
                SelectObject(dc, old);
            }

            return unit;
        }
        finally
        {
            ReleaseDC(box.Handle, dc);
        }
    }

    private const byte TMPF_FIXED_PITCH = 0x01;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct TEXTMETRICW
    {
        public int tmHeight;
        public int tmAscent;
        public int tmDescent;
        public int tmInternalLeading;
        public int tmExternalLeading;
        public int tmAveCharWidth;
        public int tmMaxCharWidth;
        public int tmWeight;
        public int tmOverhang;
        public int tmDigitizedAspectX;
        public int tmDigitizedAspectY;
        public char tmFirstChar;
        public char tmLastChar;
        public char tmDefaultChar;
        public char tmBreakChar;
        public byte tmItalic;
        public byte tmUnderlined;
        public byte tmStruckOut;
        public byte tmPitchAndFamily;
        public byte tmCharSet;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCaretPos(out POINT point);

    /// <summary>SendMessage with a rectangle to fill: EM_GETRECT, the control's formatting rectangle.</summary>
    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendRect(IntPtr hWnd, int msg, IntPtr wParam, out RECT lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr gdiObject);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetTextMetricsW(IntPtr hdc, out TEXTMETRICW metrics);

    /// <summary>The size of a string in the selected font; its X is the width (a POINT stands in for SIZE, the same two ints).</summary>
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetTextExtentPoint32W(IntPtr hdc, string text, int length, out POINT size);
}
