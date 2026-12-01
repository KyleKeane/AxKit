using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The view of a text with word wrap off moves one character at a time (docs/axKit/SPEC.md AX-8.9).</summary>
public class NoWrapViewTests
{
    // A view 400 pixels wide, a step of 8 (the font's average character width).
    private const int Width = 400, Unit = 8;

    [Fact]
    public void Typing_past_the_right_edge_moves_one_character_not_the_controls_jump()
    {
        // The caret was at 395 of a view from 0; a character of 8 took it to 403, and the control jumped by 100.
        var steps = NoWrapView.Scroll(leftBefore: 0, leftAfter: 100, caret: 403, Width, Unit);
        var left = 100 + (steps * Unit);
        Assert.Equal(4, left);
        Assert.Equal(0, NoWrapView.Room(left, 403, Width, Unit));
    }

    [Fact]
    public void The_caret_stands_within_a_step_of_the_edge_whatever_the_control_did()
    {
        foreach (var after in new[] { 0, 37, 100, 250 })
        {
            foreach (var caret in new[] { 401, 455, 1000 })
            {
                var left = after + (NoWrapView.Scroll(0, after, caret, Width, Unit) * Unit);
                Assert.InRange(caret - left, Width - 1 - Unit + 1, Width - 1);
                Assert.Equal(0, NoWrapView.Room(left, caret, Width, Unit));
            }
        }
    }

    [Fact]
    public void Past_the_left_edge_the_caret_stands_just_inside_it()
    {
        // The view from 200; Left took the caret to 196; the control jumped back to 100.
        var left = 100 + (NoWrapView.Scroll(leftBefore: 200, leftAfter: 100, caret: 196, Width, Unit) * Unit);
        Assert.InRange(196 - left, 0, Unit - 1);
        // Home: the caret at 0, the view to its start.
        Assert.True(300 + (NoWrapView.Scroll(300, 300, 0, Width, Unit) * Unit) <= 0);
    }

    [Fact]
    public void A_caret_in_the_view_leaves_it_where_it_was()
    {
        Assert.Equal(0, NoWrapView.Scroll(40, 40, 200, Width, Unit));
        // The control moved it though the caret was in view: back.
        Assert.Equal(-5, NoWrapView.Scroll(40, 80, 200, Width, Unit));
    }

    [Fact]
    public void No_step_or_a_view_narrower_than_one_scrolls_nothing()
    {
        Assert.Equal(0, NoWrapView.Scroll(0, 100, 1000, Width, 0));
        Assert.Equal(0, NoWrapView.Scroll(0, 100, 1000, 5, Unit));
    }
}
