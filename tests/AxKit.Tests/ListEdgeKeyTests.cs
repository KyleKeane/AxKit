using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The keys at the edge of a list (<see cref="ListEdgeKey"/>, docs/axKit/SPEC.md AX-8.6, AX-8.18 rule 1): the ends of
/// a list heard, and Left and Right, which go through no items (the maintainer's word of 2026-12-22), taken and heard
/// as the edge wherever no window took them first.
/// </summary>
public sealed class ListEdgeKeyTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void Left_and_Right_go_through_no_items_on_any_row(int selected)
    {
        Assert.Equal(ListEdgeStep.Across, ListEdgeKey.Of(ListEdgeKey.Left, modifiers: false, count: 5, selected));
        Assert.Equal(ListEdgeStep.Across, ListEdgeKey.Of(ListEdgeKey.Right, modifiers: false, count: 5, selected));
    }

    [Fact]
    public void Left_and_Right_are_heard_in_an_empty_list_and_with_nothing_selected()
    {
        Assert.Equal(ListEdgeStep.Across, ListEdgeKey.Of(ListEdgeKey.Left, modifiers: false, count: 0, selected: -1));
        Assert.Equal(ListEdgeStep.Across, ListEdgeKey.Of(ListEdgeKey.Right, modifiers: false, count: 3, selected: -1));
    }

    [Theory]
    [InlineData(ListEdgeKey.Left)]
    [InlineData(ListEdgeKey.Right)]
    [InlineData(ListEdgeKey.Up)]
    [InlineData(ListEdgeKey.Down)]
    [InlineData(ListEdgeKey.Home)]
    [InlineData(ListEdgeKey.End)]
    public void A_key_with_a_modifier_is_never_the_edges(int key)
    {
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(key, modifiers: true, count: 5, selected: 0));
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(key, modifiers: true, count: 5, selected: 4));
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(key, modifiers: true, count: 0, selected: -1));
    }

    [Fact]
    public void Up_and_Home_on_the_first_row_and_Down_and_End_on_the_last_meet_the_edge_and_say_the_row()
    {
        Assert.Equal(ListEdgeStep.EdgeAndRow, ListEdgeKey.Of(ListEdgeKey.Up, false, 5, 0));
        Assert.Equal(ListEdgeStep.EdgeAndRow, ListEdgeKey.Of(ListEdgeKey.Home, false, 5, 0));
        Assert.Equal(ListEdgeStep.EdgeAndRow, ListEdgeKey.Of(ListEdgeKey.Down, false, 5, 4));
        Assert.Equal(ListEdgeStep.EdgeAndRow, ListEdgeKey.Of(ListEdgeKey.End, false, 5, 4));
        // A list of one row is at both its ends.
        Assert.Equal(ListEdgeStep.EdgeAndRow, ListEdgeKey.Of(ListEdgeKey.Down, false, 1, 0));
        Assert.Equal(ListEdgeStep.EdgeAndRow, ListEdgeKey.Of(ListEdgeKey.Up, false, 1, 0));
    }

    [Fact]
    public void Up_Down_Home_and_End_that_move_are_the_lists_own()
    {
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(ListEdgeKey.Down, false, 5, 0));
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(ListEdgeKey.End, false, 5, 0));
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(ListEdgeKey.Up, false, 5, 4));
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(ListEdgeKey.Home, false, 5, 2));
    }

    [Fact]
    public void The_four_in_an_empty_list_play_the_sound_alone()
    {
        foreach (var key in new[] { ListEdgeKey.Up, ListEdgeKey.Down, ListEdgeKey.Home, ListEdgeKey.End })
        {
            Assert.Equal(ListEdgeStep.Edge, ListEdgeKey.Of(key, false, 0, -1));
        }
    }

    [Fact]
    public void Up_and_Down_with_nothing_selected_and_every_other_key_are_left_alone()
    {
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(ListEdgeKey.Up, false, 3, -1));
        Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(ListEdgeKey.Down, false, 3, -1));
        // Page Down (VK_NEXT), Enter (VK_RETURN), Space, a letter.
        foreach (var key in new[] { 0x22, 0x0D, 0x20, 0x41 })
        {
            Assert.Equal(ListEdgeStep.None, ListEdgeKey.Of(key, false, 3, 2));
        }
    }

    /// <summary>The key codes are Windows' own, the values of <c>System.Windows.Forms.Keys</c>.</summary>
    [Fact]
    public void The_key_codes_are_the_virtual_keys_of_windows()
    {
        Assert.Equal((int)System.Windows.Forms.Keys.Left, ListEdgeKey.Left);
        Assert.Equal((int)System.Windows.Forms.Keys.Right, ListEdgeKey.Right);
        Assert.Equal((int)System.Windows.Forms.Keys.Up, ListEdgeKey.Up);
        Assert.Equal((int)System.Windows.Forms.Keys.Down, ListEdgeKey.Down);
        Assert.Equal((int)System.Windows.Forms.Keys.Home, ListEdgeKey.Home);
        Assert.Equal((int)System.Windows.Forms.Keys.End, ListEdgeKey.End);
    }
}
