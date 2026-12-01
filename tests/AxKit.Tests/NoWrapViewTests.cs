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
        // The view from 1200; Left took the caret to 1196; the control jumped back to 1100.
        var left = 1100 + (NoWrapView.Scroll(leftBefore: 1200, leftAfter: 1100, caret: 1196, Width, Unit) * Unit);
        Assert.InRange(1196 - left, 0, Unit - 1);
        // Home: the caret at 0, the view to its start.
        Assert.True(300 + (NoWrapView.Scroll(300, 300, 0, Width, Unit) * Unit) <= 0);
    }

    [Fact]
    public void Past_the_left_edge_near_the_line_start_the_view_goes_to_the_start()
    {
        // The second look at K1, L1: the view from 200, Left took the caret to 196, less than a view from the start:
        // the whole start of the line shown, as Home shows it, never a view from 196 with the start just out of sight.
        foreach (var after in new[] { 100, 196, 203 })
        {
            Assert.True(after + (NoWrapView.Scroll(leftBefore: 200, leftAfter: after, caret: 196, Width, Unit) * Unit) <= 0);
        }

        // Down from a long line scrolled far to a short one: the short line's start in view.
        Assert.True(1413 + (NoWrapView.Scroll(1413, 1413, 35, Width, Unit) * Unit) <= 0);
        // Places measured from a right-to-left first line, below 0: the step of one character, as before.
        var left = -500 + (NoWrapView.Scroll(-400, -500, -404, Width, Unit) * Unit);
        Assert.InRange(-404 - left, 0, Unit - 1);
    }

    [Fact]
    public void The_unit_is_the_controls_not_the_fonts_average_width()
    {
        // The second look at K1, M1: Segoe UI 9 has an average width of 6, and the EDIT control scrolls by 7, worked out
        // as Windows does from the width of a to z and A to Z (here 350 pixels: (350/26 + 1)/2 = 7).
        Assert.Equal(7, NoWrapView.Unit(proportional: true, averageWidth: 6, lettersWidth: 350));
        // A fixed-pitch font: its average width.
        Assert.Equal(7, NoWrapView.Unit(proportional: false, averageWidth: 7, lettersWidth: 364));
        // Nothing measured: the average width.
        Assert.Equal(6, NoWrapView.Unit(proportional: true, averageWidth: 6, lettersWidth: 0));
    }

    [Fact]
    public void With_the_wrong_unit_the_caret_ends_outside_and_room_says_so()
    {
        // Why the unit matters: the caret typed to 1500, the control's jump to 1400; 49 steps worked out in 6 and taken
        // in 7 put the view at 1057 to 1456, and the caret ends past its right edge, out of sight.
        var left = 1400 + (NoWrapView.Scroll(0, 1400, 1500, Width, 6) * 7);
        Assert.Equal(1, NoWrapView.Outside(left, 1500, Width));
        Assert.Equal(-1, NoWrapView.Room(left, 1500, Width, 7));
        // With the control's own unit it stands inside, within a step of the edge.
        var right = 1400 + (NoWrapView.Scroll(0, 1400, 1500, Width, 7) * 7);
        Assert.Equal(0, NoWrapView.Outside(right, 1500, Width));
        Assert.Equal(0, NoWrapView.Room(right, 1500, Width, 7));
    }

    [Fact]
    public void Room_is_minus_one_for_a_caret_outside_the_view_on_either_side()
    {
        Assert.Equal(-1, NoWrapView.Room(100, 99, Width, Unit));
        Assert.Equal(-1, NoWrapView.Room(100, 100 + Width, Width, Unit));
        Assert.Equal(0, NoWrapView.Room(100, 100 + Width - 1, Width, Unit));
        Assert.Equal((Width - 1) / Unit, NoWrapView.Room(100, 100, Width, Unit));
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
