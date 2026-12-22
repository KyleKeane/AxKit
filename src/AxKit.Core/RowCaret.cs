namespace AxKit.Core;

/// <summary>
/// What last put the caret of a text with word wrap where it is, and what that means for a wrapped row's first position
/// (docs/axKit/SPEC.md AX-8.9; axChatCloud SPEC.md FR-3.3). That position is the same character index as the end of the
/// row above, and the EDIT control of Windows' common controls 6 shows a caret a selection message puts there at the
/// end of the row above (measured 2026-12-22), from which its next Down goes along the row the user is on. The
/// control's own keys show the caret where the key left it: End at the end of the row, Home and the arrows at a row's
/// start, Up or Down onto a shorter row at its end. So the end of the row above is the user's own place only when a key
/// of his left it there; a selection message (the screen reader's Say all, a window's own put-back) never makes it his.
/// Pure and tested (<c>RowCaretTests</c>); <c>AxKit.Forms/AxKitTextBox</c> keeps the value and asks these.
/// </summary>
public static class RowCaret
{
    /// <summary>The virtual key codes of End, Home, Up and Down.</summary>
    private const int VK_END = 0x23, VK_HOME = 0x24, VK_UP = 0x26, VK_DOWN = 0x28;

    /// <summary>
    /// After the control's own handling of a key, a typed character or a click: the value as it was when the caret did
    /// not move (<paramref name="moved"/> false: Ctrl alone, a key a handler took and placed itself); otherwise the
    /// key's, at the end of a wrapped row when the control shows it there (<paramref name="shownAtRowEnd"/>).
    /// </summary>
    public static CaretPut AfterOwnMove(CaretPut before, bool moved, bool shownAtRowEnd) =>
        !moved ? before : shownAtRowEnd ? CaretPut.KeyAtRowEnd : CaretPut.Key;

    /// <summary>
    /// Whether the caret is put at its row's start before the control handles the key <paramref name="code"/> (a virtual
    /// key code): a selection message put it, nothing is selected, it stands on a wrapped row's first position
    /// (<paramref name="startsWrappedRow"/>), and the key is Up, Down, Home or End without Ctrl or Alt, which the control
    /// moves from the row it shows the caret on (Shift with them selects from there). No other key and no time.
    /// </summary>
    public static bool SettlesBefore(CaretPut put, int code, bool ctrl, bool alt, bool selected, bool startsWrappedRow) =>
        put == CaretPut.Selection && !ctrl && !alt && !selected && startsWrappedRow
        && code is VK_UP or VK_DOWN or VK_HOME or VK_END;

    /// <summary>Whether a window that puts the caret back after it changed the text keeps it at the end of the row above: only where the user's own key left it there.</summary>
    public static bool KeepsRowEnd(CaretPut put) => put == CaretPut.KeyAtRowEnd;

    /// <summary>
    /// After the window put the caret on a position, nothing selected (<c>AxKitTextBox.PlaceCaret</c>): kept at the end of
    /// the row above where the user's key had left it (<paramref name="keptAtRowEnd"/>); shown at its row as a key shows
    /// it when the control's own Left brought it there (<paramref name="settled"/>, or no wrapped row's first position);
    /// otherwise still the selection message's.
    /// </summary>
    public static CaretPut Placed(bool keptAtRowEnd, bool settled) =>
        keptAtRowEnd ? CaretPut.KeyAtRowEnd : settled ? CaretPut.Key : CaretPut.Selection;
}

/// <summary>What last put the caret of a text where it is (<see cref="RowCaret"/>).</summary>
public enum CaretPut
{
    /// <summary>The control's own key, or the window's placing that ended as a key does: shown on the position's row.</summary>
    Key,

    /// <summary>The control's own key at the end of a wrapped row (End, or Up or Down onto a shorter row): the user's own place.</summary>
    KeyAtRowEnd,

    /// <summary>A selection message that nothing settled: on a wrapped row's first position it is shown at the end of the row above.</summary>
    Selection,
}
