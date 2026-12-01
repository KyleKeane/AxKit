using AxKit.Core;

namespace AxKit.Tests;

/// <summary>axDown's moves (docs/axDown/SPEC.md AD-12.7, batch K2): the line, the heading section and the list item's depth, each one change and one sentence.</summary>
public sealed class MarkdownMoveTests
{
    /// <summary>The text after a change.</summary>
    private static string Apply(string text, MarkdownChange change) =>
        text[..change.Start] + change.Text + text[(change.Start + change.Length)..];

    // ---- the line ----

    [Fact]
    public void Alt_Down_moves_the_line_below_the_next_and_the_caret_with_it()
    {
        var text = "one\ntwo\nthree";
        var change = MarkdownMove.LineDown(text, 1, 0);
        Assert.Equal("two\none\nthree", Apply(text, change));
        Assert.Equal("Moved below line 1", change.Said);
        // The caret stays at its column in the line it was in, now the second.
        Assert.Equal(4 + 1, change.Caret);
        Assert.False(change.Edge);
    }

    [Fact]
    public void Alt_Up_moves_the_line_above_the_one_before()
    {
        var text = "one\r\ntwo\r\nthree";
        var change = MarkdownMove.LineUp(text, "one\r\ntwo\r\n".Length + 2, 0);
        Assert.Equal("one\r\nthree\r\ntwo", Apply(text, change));
        Assert.Equal("Moved above line 3", change.Said);
        Assert.Equal("one\r\n".Length + 2, change.Caret);
    }

    [Fact]
    public void A_last_line_without_a_line_break_keeps_the_text_without_one()
    {
        var text = "a\r\nb";
        var change = MarkdownMove.LineDown(text, 0, 0);
        Assert.Equal("b\r\na", Apply(text, change));
        Assert.Equal("b\r\na", Apply(text, MarkdownMove.LineUp(text, 3, 0)));
    }

    [Fact]
    public void At_the_edges_nothing_moves_and_it_is_said()
    {
        var first = MarkdownMove.LineUp("a\nb", 0, 0);
        Assert.True(first.Edge);
        Assert.Equal(0, first.Length);
        Assert.Equal(string.Empty, first.Text);
        Assert.Equal("The first line: nothing moved", first.Said);
        Assert.Equal("The last line: nothing moved", MarkdownMove.LineDown("a\nb", 2, 0).Said);
    }

    [Fact]
    public void A_selection_moves_every_line_it_touches()
    {
        var text = "a\nb\nc\nd";
        // b and c selected, the selection ending at the start of d, which it does not touch.
        var change = MarkdownMove.LineDown(text, 2, 4);
        Assert.Equal("a\nd\nb\nc", Apply(text, change));
        Assert.Equal("2 lines moved below line 2", change.Said);
    }

    // ---- the line to its section's edge ----

    [Fact]
    public void Alt_Page_moves_the_line_to_the_top_or_the_bottom_under_its_heading()
    {
        var text = "# Notes\n\none\ntwo\nthree\n\n## Next\nnot this";
        var atThree = text.IndexOf("three", StringComparison.Ordinal);
        var up = MarkdownMove.LineToEdge(text, atThree, 0, toEnd: false);
        Assert.Equal("# Notes\n\nthree\none\ntwo\n\n## Next\nnot this", Apply(text, up));
        Assert.Equal("Moved to the top of the section Notes", up.Said);
        var down = MarkdownMove.LineToEdge(text, text.IndexOf("one", StringComparison.Ordinal), 0, toEnd: true);
        // Below the last line with text, above the blank line and the next heading: it stays under its heading.
        Assert.Equal("# Notes\n\ntwo\nthree\none\n\n## Next\nnot this", Apply(text, down));
        Assert.Equal("At the top of the section Notes: nothing moved", MarkdownMove.LineToEdge(text, text.IndexOf("one", StringComparison.Ordinal), 0, toEnd: false).Said);
        Assert.Equal("On a heading: nothing moved", MarkdownMove.LineToEdge(text, 0, 0, toEnd: true).Said);
    }

    // ---- the heading section ----

    private const string Nested =
        "# Doc\n\n## Alpha\n\nalpha text\n\n### Alpha one\n\nmore\n\n## Beta\n\nbeta text\n\n## Gamma\n\ngamma text";

    [Fact]
    public void Alt_Shift_Down_moves_a_section_with_its_deeper_headings_past_the_next_of_its_level()
    {
        var change = MarkdownMove.Section(Nested, Nested.IndexOf("alpha text", StringComparison.Ordinal), 1);
        Assert.Equal(
            "# Doc\n\n## Beta\n\nbeta text\n\n## Alpha\n\nalpha text\n\n### Alpha one\n\nmore\n\n## Gamma\n\ngamma text",
            Apply(Nested, change));
        Assert.Equal("Moved below the heading Beta", change.Said);
        // The caret is still on "alpha text".
        var after = Apply(Nested, change);
        Assert.Equal(after.IndexOf("alpha text", StringComparison.Ordinal), change.Caret);
    }

    [Fact]
    public void A_section_at_the_end_without_a_line_break_moves_up_and_the_spacing_stays()
    {
        var change = MarkdownMove.Section(Nested, Nested.IndexOf("gamma", StringComparison.Ordinal), -1);
        Assert.Equal(
            "# Doc\n\n## Alpha\n\nalpha text\n\n### Alpha one\n\nmore\n\n## Gamma\n\ngamma text\n\n## Beta\n\nbeta text",
            Apply(Nested, change));
        Assert.Equal("Moved above the heading Beta", change.Said);
    }

    [Fact]
    public void A_section_never_goes_into_a_deeper_level_or_out_of_its_parent()
    {
        // Alpha one is the only level 3 under Alpha: nothing of its level to pass either way.
        var at = Nested.IndexOf("more", StringComparison.Ordinal);
        Assert.Equal("The last of its level here: nothing moved", MarkdownMove.Section(Nested, at, 1).Said);
        Assert.Equal("The first of its level here: nothing moved", MarkdownMove.Section(Nested, at, -1).Said);
        Assert.True(MarkdownMove.Section(Nested, at, 1).Edge);
        Assert.Equal("Not under a heading: nothing moved", MarkdownMove.Section("intro\n# A", 0, 1).Said);
    }

    [Fact]
    public void Alt_Shift_Page_moves_a_section_first_or_last_among_its_level()
    {
        var at = Nested.IndexOf("gamma", StringComparison.Ordinal);
        var first = MarkdownMove.SectionToEdge(Nested, at, toEnd: false);
        Assert.Equal(
            "# Doc\n\n## Gamma\n\ngamma text\n\n## Alpha\n\nalpha text\n\n### Alpha one\n\nmore\n\n## Beta\n\nbeta text",
            Apply(Nested, first));
        Assert.Equal("Moved first, above the heading Alpha", first.Said);
        Assert.Equal("The last of its level here: nothing moved", MarkdownMove.SectionToEdge(Nested, at, toEnd: true).Said);
        var last = MarkdownMove.SectionToEdge(Nested, Nested.IndexOf("## Alpha", StringComparison.Ordinal), toEnd: true);
        Assert.Equal("Moved last, below the heading Gamma", last.Said);
    }

    [Fact]
    public void Lines_starting_with_a_number_sign_in_a_fenced_block_are_no_headings()
    {
        var text = "## One\r\n```\r\n# not a heading\r\n```\r\n## Two\r\ntwo";
        var change = MarkdownMove.Section(text, 0, 1);
        Assert.Equal("## Two\r\ntwo\r\n## One\r\n```\r\n# not a heading\r\n```", Apply(text, change));
        Assert.Equal("Moved below the heading Two", change.Said);
    }

    // ---- the list item's depth ----

    [Fact]
    public void Alt_Right_puts_the_item_under_the_one_above_at_its_words()
    {
        var text = "- one\n- two\n  more of two\n- three";
        var change = MarkdownMove.ListDepth(text, text.IndexOf("two", StringComparison.Ordinal), deeper: true);
        // Two spaces, the width of "- ", and the line under it goes along.
        Assert.Equal("- one\n  - two\n    more of two\n- three", Apply(text, change));
        Assert.Equal("Level 2", change.Said);
        Assert.Equal("- one\n  - ".Length, change.Caret);
    }

    [Fact]
    public void A_numbered_list_deepens_by_its_own_marker_and_mixed_markers_by_the_item_above()
    {
        var numbered = "1. one\n2. two";
        Assert.Equal("1. one\n   2. two", Apply(numbered, MarkdownMove.ListDepth(numbered, 9, deeper: true)));
        var mixed = "* one\n- two";
        Assert.Equal("* one\n  - two", Apply(mixed, MarkdownMove.ListDepth(mixed, 8, deeper: true)));
    }

    [Fact]
    public void Alt_Left_takes_the_item_to_its_parents_level()
    {
        var text = "- one\r\n  - two\r\n    - three";
        var at = text.IndexOf("three", StringComparison.Ordinal);
        var change = MarkdownMove.ListDepth(text, at, deeper: false);
        Assert.Equal("- one\r\n  - two\r\n  - three", Apply(text, change));
        Assert.Equal("Level 2", change.Said);
    }

    [Fact]
    public void An_item_that_cannot_change_says_why()
    {
        Assert.Equal("Not a list item: nothing changed", MarkdownMove.ListDepth("plain", 0, deeper: true).Said);
        Assert.Equal("Level 1: nothing changed", MarkdownMove.ListDepth("- one", 0, deeper: false).Said);
        Assert.Equal("No item above it at its level to go under: nothing changed", MarkdownMove.ListDepth("- one\n- two", 0, deeper: true).Said);
        Assert.True(MarkdownMove.ListDepth("plain", 0, deeper: true).Edge);
        // In a fenced block a dash is no item.
        Assert.Equal("Not a list item: nothing changed", MarkdownMove.ListDepth("```\n- one\n- two\n```", 10, deeper: true).Said);
    }
}
