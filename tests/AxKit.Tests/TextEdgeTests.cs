using AxKit.Core;

namespace AxKit.Tests;

/// <summary>docs/axKit/SPEC.md AX-8.6: a plain Down on a text's last row and a plain Up on its first meet the edge, as in a list.</summary>
public class TextEdgeTests
{
    private const int Up = 0x26, Down = 0x28, Left = 0x25, Right = 0x27, Home = 0x24, End = 0x23, PageDown = 0x22;

    [Theory]
    [InlineData(Down, 4, 5, true)]
    [InlineData(Down, 3, 5, false)]
    [InlineData(Down, 0, 5, false)]
    [InlineData(Up, 0, 5, true)]
    [InlineData(Up, 1, 5, false)]
    [InlineData(Up, 4, 5, false)]
    public void Down_meets_the_last_row_and_Up_the_first(int code, int caretRow, int rowCount, bool meets)
    {
        Assert.Equal(meets, TextEdge.Meets(code, ctrl: false, shift: false, alt: false, selected: false, caretRow, rowCount));
    }

    /// <summary>A text of one row, an empty one included, is at both its ends, as a list that holds one row.</summary>
    [Theory]
    [InlineData(Up)]
    [InlineData(Down)]
    public void A_text_of_one_row_is_at_both_ends(int code)
    {
        Assert.True(TextEdge.Meets(code, ctrl: false, shift: false, alt: false, selected: false, caretRow: 0, rowCount: 1));
    }

    /// <summary>With a modifier the arrow is another key (Ctrl+Down by line, Shift+Down selects, Alt+Down a window's own), so no edge of this rule.</summary>
    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void An_arrow_with_a_modifier_meets_nothing(bool ctrl, bool shift, bool alt)
    {
        Assert.False(TextEdge.Meets(Down, ctrl, shift, alt, selected: false, caretRow: 4, rowCount: 5));
        Assert.False(TextEdge.Meets(Up, ctrl, shift, alt, selected: false, caretRow: 0, rowCount: 5));
    }

    /// <summary>A selection: the plain arrow clears it, so the key does something and the edge is not met.</summary>
    [Fact]
    public void An_arrow_over_a_selection_meets_nothing()
    {
        Assert.False(TextEdge.Meets(Down, ctrl: false, shift: false, alt: false, selected: true, caretRow: 4, rowCount: 5));
        Assert.False(TextEdge.Meets(Up, ctrl: false, shift: false, alt: false, selected: true, caretRow: 0, rowCount: 5));
    }

    /// <summary>Only Up and Down: the keys across and to the line's ends are the control's, and Page Down has its own edge (EditKeys.Page).</summary>
    [Theory]
    [InlineData(Left)]
    [InlineData(Right)]
    [InlineData(Home)]
    [InlineData(End)]
    [InlineData(PageDown)]
    public void Other_keys_meet_nothing(int code)
    {
        Assert.False(TextEdge.Meets(code, ctrl: false, shift: false, alt: false, selected: false, caretRow: 0, rowCount: 1));
    }

    [Fact]
    public void A_control_without_rows_meets_nothing()
    {
        Assert.False(TextEdge.Meets(Down, ctrl: false, shift: false, alt: false, selected: false, caretRow: 0, rowCount: 0));
    }
}
