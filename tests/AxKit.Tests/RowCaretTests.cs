using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// docs/axKit/SPEC.md AX-8.9 and axChatCloud SPEC.md FR-3.3: the end of a wrapped row is the user's own place only when
/// his key left the caret there; a caret a selection message put on a wrapped row's first position goes from its row's
/// start at the next Up, Down, Home or End.
/// </summary>
public class RowCaretTests
{
    private const int Up = 0x26, Down = 0x28, Left = 0x25, Right = 0x27, Home = 0x24, End = 0x23, PageDown = 0x22;

    /// <summary>End, or Up or Down onto a shorter row, leaves the caret at the end of a wrapped row: the update keeps it there.</summary>
    [Fact]
    public void A_key_that_left_the_caret_at_a_rows_end_is_kept_there()
    {
        var put = RowCaret.AfterOwnMove(CaretPut.Key, moved: true, shownAtRowEnd: true);
        Assert.Equal(CaretPut.KeyAtRowEnd, put);
        Assert.True(RowCaret.KeepsRowEnd(put));
        Assert.False(RowCaret.SettlesBefore(put, Down, ctrl: false, alt: false, selected: false, startsWrappedRow: true));
    }

    /// <summary>The screen reader's Say all, or a window's own put-back: shown at the end of the row above as well, never kept there, and settled before the next Down.</summary>
    [Fact]
    public void A_selection_message_is_never_the_users_place()
    {
        Assert.False(RowCaret.KeepsRowEnd(CaretPut.Selection));
        Assert.True(RowCaret.SettlesBefore(CaretPut.Selection, Down, ctrl: false, alt: false, selected: false, startsWrappedRow: true));
        Assert.True(RowCaret.SettlesBefore(CaretPut.Selection, Up, ctrl: false, alt: false, selected: false, startsWrappedRow: true));
    }

    /// <summary>A key that moved the caret to a row's start, or nowhere near a row's end, is the control's own: nothing to keep, nothing to settle.</summary>
    [Fact]
    public void A_key_that_left_the_caret_on_its_row_is_the_controls_own()
    {
        var put = RowCaret.AfterOwnMove(CaretPut.Selection, moved: true, shownAtRowEnd: false);
        Assert.Equal(CaretPut.Key, put);
        Assert.False(RowCaret.KeepsRowEnd(put));
        Assert.False(RowCaret.SettlesBefore(put, Down, ctrl: false, alt: false, selected: false, startsWrappedRow: true));
    }

    /// <summary>A key that moved nothing (Ctrl alone, to stop the speech) leaves the value as it was: the selection message's caret is still settled at the next Down.</summary>
    [Theory]
    [InlineData(CaretPut.Selection)]
    [InlineData(CaretPut.KeyAtRowEnd)]
    [InlineData(CaretPut.Key)]
    public void A_key_that_moved_nothing_changes_nothing(CaretPut before)
    {
        Assert.Equal(before, RowCaret.AfterOwnMove(before, moved: false, shownAtRowEnd: false));
        Assert.Equal(before, RowCaret.AfterOwnMove(before, moved: false, shownAtRowEnd: true));
    }

    /// <summary>Up, Down, Home and End go from the row the caret is shown on; Shift with them selects from there and is settled too.</summary>
    [Theory]
    [InlineData(Up)]
    [InlineData(Down)]
    [InlineData(Home)]
    [InlineData(End)]
    public void The_keys_that_go_from_the_shown_row_settle_first(int code)
    {
        Assert.True(RowCaret.SettlesBefore(CaretPut.Selection, code, ctrl: false, alt: false, selected: false, startsWrappedRow: true));
    }

    /// <summary>Left and Right go by the character index, which is the same at both places; Page Down is the bundle's own, through PlaceCaret.</summary>
    [Theory]
    [InlineData(Left)]
    [InlineData(Right)]
    [InlineData(PageDown)]
    public void Other_keys_settle_nothing(int code)
    {
        Assert.False(RowCaret.SettlesBefore(CaretPut.Selection, code, ctrl: false, alt: false, selected: false, startsWrappedRow: true));
    }

    /// <summary>With Ctrl or Alt the key is another (by line, a window's own), and a selection or a place that starts no wrapped row has nothing to settle.</summary>
    [Fact]
    public void Nothing_settles_with_ctrl_alt_a_selection_or_off_a_wrapped_rows_start()
    {
        Assert.False(RowCaret.SettlesBefore(CaretPut.Selection, Down, ctrl: true, alt: false, selected: false, startsWrappedRow: true));
        Assert.False(RowCaret.SettlesBefore(CaretPut.Selection, Down, ctrl: false, alt: true, selected: false, startsWrappedRow: true));
        Assert.False(RowCaret.SettlesBefore(CaretPut.Selection, Down, ctrl: false, alt: false, selected: true, startsWrappedRow: true));
        Assert.False(RowCaret.SettlesBefore(CaretPut.Selection, Down, ctrl: false, alt: false, selected: false, startsWrappedRow: false));
    }

    /// <summary>The window's placing: kept at the end of the row above, shown on its row once the control's Left brought it there, or still the selection message's when that failed.</summary>
    [Fact]
    public void A_placing_ends_as_what_it_did()
    {
        Assert.Equal(CaretPut.KeyAtRowEnd, RowCaret.Placed(keptAtRowEnd: true, settled: true));
        Assert.Equal(CaretPut.Key, RowCaret.Placed(keptAtRowEnd: false, settled: true));
        Assert.Equal(CaretPut.Selection, RowCaret.Placed(keptAtRowEnd: false, settled: false));
    }
}
