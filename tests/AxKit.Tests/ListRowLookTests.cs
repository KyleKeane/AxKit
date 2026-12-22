using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The look of a list's rows (<see cref="ListRowLook"/>, docs/axKit/SPEC.md AX-7.7a): the current row filled while the
/// keyboard is in the list, outlined alone while it is elsewhere, every other row plain; the outline a part of the
/// row's height.
/// </summary>
public sealed class ListRowLookTests
{
    [Fact]
    public void The_current_row_is_filled_with_the_keyboard_in_the_list_and_outlined_without_it()
    {
        Assert.Equal(RowLook.Filled, ListRowLook.Of(current: true, keyboardIn: true));
        Assert.Equal(RowLook.Outlined, ListRowLook.Of(current: true, keyboardIn: false));
    }

    [Fact]
    public void Every_other_row_is_plain_with_or_without_the_keyboard()
    {
        Assert.Equal(RowLook.Plain, ListRowLook.Of(current: false, keyboardIn: true));
        Assert.Equal(RowLook.Plain, ListRowLook.Of(current: false, keyboardIn: false));
    }

    /// <summary>
    /// Several rows selected with Space (AX-8.16): the marks are words in the rows, never the list box's selection, so
    /// among them only the current row takes the fill or the outline, and a selected row is never taken for the row the
    /// focus is on or will land on.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Among_several_selected_rows_only_the_current_one_takes_the_look(bool keyboardIn)
    {
        var marks = new Marks();
        var rows = new[] { new MarkRow("a", "a", true), new MarkRow("b", "b", true), new MarkRow("c", "c", true), new MarkRow("d", "d", true) };
        marks.Toggle(rows, 0);
        marks.Toggle(rows, 2);
        const int current = 1;

        var looks = rows.Select((_, i) => ListRowLook.Of(i == current, keyboardIn)).ToList();

        Assert.Equal(keyboardIn ? RowLook.Filled : RowLook.Outlined, looks[current]);
        Assert.Equal(RowLook.Plain, looks[0]);
        Assert.Equal(RowLook.Plain, looks[2]);
        Assert.Equal(2, marks.Count);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(13, 1)]
    [InlineData(16, 2)]
    [InlineData(24, 3)]
    [InlineData(48, 6)]
    [InlineData(255, 31)]
    public void The_outline_is_an_eighth_of_the_row_and_one_pixel_at_the_least(int rowHeight, int width)
    {
        Assert.Equal(width, ListRowLook.OutlineWidth(rowHeight));
    }
}
