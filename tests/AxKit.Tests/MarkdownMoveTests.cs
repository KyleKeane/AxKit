using AxKit.Core;

namespace AxKit.Tests;

/// <summary>axDown's moves (docs/axDown/SPEC.md AD-12.7): the line, the heading section and the list item's depth, each one change and one sentence.</summary>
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
        Assert.Equal("1. one\n   1. two", Apply(numbered, MarkdownMove.ListDepth(numbered, 9, deeper: true)));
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

    // ---- numbers, blanks, tabs and code under a moved item ----

    [Fact]
    public void An_ordered_item_made_the_first_child_is_numbered_1_and_keeps_its_delimiter()
    {
        // CommonMark lets an ordered list interrupt a paragraph only from 1, so "2." under "a" would be read as a's text.
        var text = "1. a\n2. b\n3. c";
        var change = MarkdownMove.ListDepth(text, text.IndexOf('b'), deeper: true);
        Assert.Equal("1. a\n   1. b\n3. c", Apply(text, change));
        Assert.Equal(Apply(text, change).IndexOf('b'), change.Caret);
        var parens = "1) a\n2) b";
        Assert.Equal("1) a\n   1) b", Apply(parens, MarkdownMove.ListDepth(parens, 7, deeper: true)));
        // Two digits: the marker shrinks and a space after it moves the words by the move's four columns; the caret
        // stays on them.
        var two = "10. a\n11. b";
        var shrunk = MarkdownMove.ListDepth(two, two.IndexOf('b'), deeper: true);
        Assert.Equal("10. a\n    1.  b", Apply(two, shrunk));
        Assert.Equal(Apply(two, shrunk).IndexOf('b'), shrunk.Caret);
        // Under a parent that has a child already it is the second: its number stays.
        var second = "1. a\n   1. x\n2. b";
        Assert.Equal("1. a\n   1. x\n   2. b", Apply(second, MarkdownMove.ListDepth(second, second.IndexOf('b'), deeper: true)));
    }

    [Fact]
    public void A_depth_change_keeps_each_lines_own_blanks_and_a_code_blocks_characters()
    {
        // The tab in the code under the item stays a tab; only spaces go in front.
        var text = "- a\n- b\n  ```\n  \tcode\n  ```";
        var change = MarkdownMove.ListDepth(text, text.IndexOf('b'), deeper: true);
        Assert.Equal("- a\n  - b\n    ```\n    \tcode\n    ```", Apply(text, change));
        // Items indented with a tab (under p: at the first level a tab's four columns would make them indented code):
        // the spaces go in at the item's own column, after the tab, so that it goes deeper.
        var tabbed = "- p\n\t- a\n\t- b";
        var deeper = Apply(tabbed, MarkdownMove.ListDepth(tabbed, tabbed.IndexOf('b'), deeper: true));
        Assert.Equal("- p\n\t- a\n\t  - b", deeper);
        // And back: the columns just in front of the item come out, the tab stays.
        Assert.Equal(tabbed, Apply(deeper, MarkdownMove.ListDepth(deeper, deeper.IndexOf('b'), deeper: false)));
    }

    [Fact]
    public void The_words_column_counts_a_tab_after_the_marker_and_one_space_in_front_is_the_same_level()
    {
        // "-\ta" has its words at column 4 (the tab to the next multiple of 4); the moved item's tab after its marker is
        // written as its three spaces.
        var tab = "-\ta\n-\tb";
        Assert.Equal("-\ta\n    -   b", Apply(tab, MarkdownMove.ListDepth(tab, tab.IndexOf('b'), deeper: true)));
        // " * b" is beside "- a" (up to three spaces in front of a's words), so it can go under it, and it has no parent.
        var oneSpace = "- a\n * b";
        var under = MarkdownMove.ListDepth(oneSpace, oneSpace.IndexOf('b'), deeper: true);
        Assert.Equal("- a\n  * b", Apply(oneSpace, under));
        Assert.Equal("Level 2", under.Said);
        Assert.Equal("Level 1: nothing changed", MarkdownMove.ListDepth(oneSpace, oneSpace.IndexOf('b'), deeper: false).Said);
    }

    [Fact]
    public void Alt_Left_takes_the_items_following_siblings_under_it()
    {
        // As the spec says it: d, beside b under a, goes under b, as c is.
        var text = "- a\n  - b\n    - c\n  - d";
        var change = MarkdownMove.ListDepth(text, text.IndexOf('b'), deeper: false);
        Assert.Equal("- a\n- b\n  - c\n  - d", Apply(text, change));
        Assert.Equal("Level 1", change.Said);
    }

    /// <summary>
    /// The siblings after it that come under it move to its words, when its marker is of another width than its
    /// parent's; left at a's words, short of b's, c would make the move refused ("Line 3 would go under another item"),
    /// a case met 111 times in the repository's own files. The sibling after it is numbered 1.
    /// </summary>
    [Fact]
    public void Alt_Left_moves_the_following_siblings_to_the_items_words()
    {
        var text = "- a\n  1. b\n  2. c";
        var change = MarkdownMove.ListDepth(text, text.IndexOf('b'), deeper: false);
        Assert.Equal("- a\n1. b\n   1. c", Apply(text, change));
        Assert.Equal("Level 1", change.Said);
        // A parent's marker wider than the item's: the siblings move back by the difference, their code as it was.
        var wide = "10. a\n    - b\n    - c\n\n          code";
        Assert.Equal("10. a\n- b\n  - c\n\n        code", Apply(wide, MarkdownMove.ListDepth(wide, wide.IndexOf('b'), deeper: false)));
    }

    [Fact]
    public void A_line_move_never_takes_a_line_out_of_its_code_block()
    {
        // At the block's edge the move is refused with words; Alt+Page goes to the block's own top.
        var text = "# H\nintro\n```\ncode1\ncode2\n```\nafter";
        var first = text.IndexOf("code1", StringComparison.Ordinal);
        var up = MarkdownMove.LineUp(text, first, 0);
        Assert.True(up.Edge);
        Assert.Equal("The top of the code block: nothing moved", up.Said);
        var last = text.IndexOf("code2", StringComparison.Ordinal);
        Assert.Equal("The bottom of the code block: nothing moved", MarkdownMove.LineDown(text, last, 0).Said);
        var top = MarkdownMove.LineToEdge(text, last, 0, toEnd: false);
        Assert.Equal("# H\nintro\n```\ncode2\ncode1\n```\nafter", Apply(text, top));
        Assert.Equal("Moved to the top of the code block", top.Said);
        Assert.Equal("At the bottom of the code block: nothing moved", MarkdownMove.LineToEdge(text, last, 0, toEnd: true).Said);
        // Inside the block a line still moves past another.
        Assert.Equal("# H\nintro\n```\ncode2\ncode1\n```\nafter", Apply(text, MarkdownMove.LineDown(text, first, 0)));
    }

    [Fact]
    public void A_tab_indented_child_moves_with_its_item_by_three_columns()
    {
        // Item c, indented by a tab, stays b's child when b goes under a's words (3 columns).
        var numbered = "1. a\n2. b\n\t1. c";
        Assert.Equal("1. a\n   1. b\n       1. c", Apply(numbered, MarkdownMove.ListDepth(numbered, numbered.IndexOf('b'), deeper: true)));
        // An item going under a numbered one, its tab-indented child with it.
        var under = "1. x\n- a\n\t- b";
        Assert.Equal("1. x\n   - a\n       - b", Apply(under, MarkdownMove.ListDepth(under, under.IndexOf('a'), deeper: true)));
    }

    [Fact]
    public void A_code_line_under_an_item_of_any_depth_keeps_its_characters()
    {
        // A Makefile under an item of the second level (its fence at 4 columns, past the 3 a fence of the first level
        // has); the tab before gcc stays a tab, deeper and shallower.
        var make = "- a\n  - x\n  - b\n\n    ```make\n    all:\n    \tgcc main.c\n    ```";
        var b = make.IndexOf("- b", StringComparison.Ordinal) + 2;
        Assert.Equal(
            "- a\n  - x\n    - b\n\n      ```make\n      all:\n      \tgcc main.c\n      ```",
            Apply(make, MarkdownMove.ListDepth(make, b, deeper: true)));
        Assert.Equal(
            "- a\n  - x\n- b\n\n  ```make\n  all:\n  \tgcc main.c\n  ```",
            Apply(make, MarkdownMove.ListDepth(make, b, deeper: false)));

        // An indented code block of tabs: the code starts four columns past b's words (6); the tabs before it become
        // spaces (the one across column 6 is read as spaces by CommonMark too), the tab after it stays.
        var indented = "- a\n- b\n\n\t\t\tcode";
        Assert.Equal(
            "- a\n  - b\n\n" + new string(' ', 10) + "\tcode",
            Apply(indented, MarkdownMove.ListDepth(indented, indented.IndexOf('b'), deeper: true)));
        var back = "- a\n  - b\n\n\t\t\tcode";
        Assert.Equal(
            "- a\n- b\n\n" + new string(' ', 6) + "\tcode",
            Apply(back, MarkdownMove.ListDepth(back, back.IndexOf('b'), deeper: false)));

        // A line indented as far inside a paragraph is no code: its tabs go to spaces and it moves with the item.
        var lazy = "- a\n- b\n\t\tmore";
        Assert.Equal("- a\n  - b\n" + new string(' ', 10) + "more", Apply(lazy, MarkdownMove.ListDepth(lazy, lazy.IndexOf('b'), deeper: true)));
    }

    [Fact]
    public void A_fence_opened_on_an_items_own_line_is_code()
    {
        // "- ```make" opens a fence in the item (CommonMark), so the tab before cc stays.
        var make = "- a\n- ```make\n  all:\n  \tcc x.c\n  ```";
        var item = make.IndexOf("- ```", StringComparison.Ordinal);
        var deeper = "- a\n  - ```make\n    all:\n    \tcc x.c\n    ```";
        Assert.Equal(deeper, Apply(make, MarkdownMove.ListDepth(make, item, deeper: true)));
        Assert.Equal(make, Apply(deeper, MarkdownMove.ListDepth(deeper, deeper.IndexOf("- ```", StringComparison.Ordinal), deeper: false)));

        // A nested item whose own line opens the fence, moved with its parent, deeper and shallower.
        var nested = "- p\n- a\n  - ```\n    \tcc x.c\n    ```";
        Assert.Equal("- p\n  - a\n    - ```\n      \tcc x.c\n      ```", Apply(nested, MarkdownMove.ListDepth(nested, nested.IndexOf('a'), deeper: true)));
        var back = "- p\n  - a\n    - ```\n      \tcc x.c\n      ```";
        Assert.Equal("- p\n- a\n  - ```\n    \tcc x.c\n    ```", Apply(back, MarkdownMove.ListDepth(back, back.IndexOf('a'), deeper: false)));

        // Three backticks with another backtick after them are inline code, no fence: the next line is the item's words.
        var inline = "- a\n- ```x``` y\n  \tz";
        Assert.Equal("- a\n  - ```x``` y\n      z", Apply(inline, MarkdownMove.ListDepth(inline, inline.IndexOf('x'), deeper: true)));
    }

    [Fact]
    public void A_tab_across_the_codes_start_stays_a_tab_after_a_move_of_four_columns()
    {
        // The fence at 6, so the second tab (4 to 8) is part blank, part code; a move of 4 columns keeps it a tab,
        // ending at the same column relative to the code. A move of 2 writes it as spaces.
        var text = "-   p\n-   a\n\n      ```\n\t\tx\n      ```";
        Assert.Equal(
            "-   p\n    -   a\n\n          ```\n        \tx\n          ```",
            Apply(text, MarkdownMove.ListDepth(text, text.IndexOf('a'), deeper: true)));
        var back = "-   p\n    -   a\n\n          ```\n\t\t\tx\n          ```";
        Assert.Equal(
            "-   p\n-   a\n\n      ```\n    \tx\n      ```",
            Apply(back, MarkdownMove.ListDepth(back, back.IndexOf('a'), deeper: false)));
        var two = "- p\n- a\n\n     ```\n\t\tx\n     ```";
        Assert.Equal(
            "- p\n  - a\n\n       ```\n" + new string(' ', 10) + "x\n       ```",
            Apply(two, MarkdownMove.ListDepth(two, two.IndexOf('a'), deeper: true)));
    }

    // ---- one reading of CommonMark's columns ----

    [Fact]
    public void A_tab_after_the_marker_moves_the_items_words_with_the_lines_under_it()
    {
        // The tab after "-" is written as its spaces before the shift, so the item's words move by the move's columns
        // and the fence's code with them.
        var make = "- p\n-\t```make\n    all:\n    \tcc x.c\n    ```";
        Assert.Equal(
            "- p\n  -   ```make\n      all:\n      \tcc x.c\n      ```",
            Apply(make, MarkdownMove.ListDepth(make, make.IndexOf("make", StringComparison.Ordinal), deeper: true)));

        // a deeper: b (a tab after its marker) and c, b's child, move as one; c stays b's child.
        var deeper = "- p\n- a\n  -\tb\n    - c";
        Assert.Equal("- p\n  - a\n    - b\n      - c", Apply(deeper, MarkdownMove.ListDepth(deeper, deeper.IndexOf('a'), deeper: true)));

        // b shallower: its words come out to 2, and c with them.
        var shallower = "- a\n  -\tb\n    - c";
        Assert.Equal("- a\n- b\n  - c", Apply(shallower, MarkdownMove.ListDepth(shallower, shallower.IndexOf('b'), deeper: false)));

        // b deeper: its words go from 4 to 6, and c from 6 to 8, two columns past them as before.
        var b = "- a\n-\tb\n      - c";
        Assert.Equal("- a\n  -   b\n        - c", Apply(b, MarkdownMove.ListDepth(b, b.IndexOf('b'), deeper: true)));
    }

    [Fact]
    public void Five_or_more_blanks_after_a_marker_start_indented_code_not_a_fence()
    {
        // "-\t\t```" is an item whose first block is indented code, its code from column 6 ("  ```"); the move keeps that
        // code, and the line under it, at 6, is code as well.
        var text = "- p\n-\t\t```\n      x";
        Assert.Equal("- p\n  -       ```\n        x", Apply(text, MarkdownMove.ListDepth(text, text.IndexOf("```", StringComparison.Ordinal), deeper: true)));
        // The fence it is not: "  ```" under it opens one, which "- q" ends with its item; "- r" is an item.
        var notFence = "-     ```\n  ```\n  - x\n- q\n- r";
        Assert.Equal(["```", "q", "r"], MarkdownOutline.ListItems(notFence).Select(item => item.Text));
    }

    [Fact]
    public void A_whitespace_only_line_in_a_fence_shifts_with_the_code()
    {
        // The line of three spaces under a fence at 2 holds one space of code; it moves with the fence.
        var text = "- a\n- b\n  ```\n  x\n   \n  ```";
        Assert.Equal("- a\n  - b\n    ```\n    x\n     \n    ```", Apply(text, MarkdownMove.ListDepth(text, text.IndexOf('b'), deeper: true)));
    }

    /// <summary>
    /// Over generated nested lists (bullets and numbers, three levels) with a tab in every place one can take (before
    /// the marker, after it, after a space after it, five blanks or more after it, inside fences and indented code, in
    /// whitespace-only lines of code), fences on items' own lines closed anywhere up to three columns in, and fenced and
    /// indented code at every level: the reading of every text is the generator's; and every move of every item, deeper
    /// and shallower, keeps every code line's code (the characters from the column where the code starts, now the move's
    /// columns further), moves every content column of the moved items by the move's columns, keeps every child the
    /// child of its item by the outline's own reading, and keeps every line outside the moved lines byte for byte.
    /// </summary>
    [Fact]
    public void Every_depth_change_keeps_every_code_lines_code()
    {
        var random = new Random(31);
        for (var round = 0; round < 300; round++)
        {
            var (text, lines) = GeneratedList(random);
            var rows = text.Split('\n');
            var read = MarkdownBlocks.Read(text);
            for (var j = 0; j < rows.Length; j++)
            {
                var message = $"The reading of line {j} in:\n{text}";
                if (lines[j].Kind == "item")
                {
                    Assert.True(read[j].Item is not null, message);
                    Assert.True(read[j].Items.SequenceEqual([.. lines[j].Ancestors, j]), message);
                }

                if (lines[j].CodeStart >= 0)
                {
                    Assert.True(read[j].Code is LineCode.Fenced or LineCode.Indented, message);
                    Assert.True(read[j].CodeStart == lines[j].CodeStart, message);
                }
            }

            var starts = new List<int>();
            for (int i = 0, at = 0; i < rows.Length; at += rows[i].Length + 1, i++)
            {
                starts.Add(at);
            }

            for (var i = 0; i < lines.Count; i++)
            {
                if (lines[i].Kind != "item")
                {
                    continue;
                }

                foreach (var deeper in new[] { true, false })
                {
                    var change = MarkdownMove.ListDepth(text, starts[i] + rows[i].Length, deeper);
                    var afterText = Apply(text, change);
                    var after = afterText.Split('\n');
                    var reread = MarkdownBlocks.Read(afterText);
                    Assert.Equal(rows.Length, after.Length);
                    var moved = change.Length > 0 || change.Text.Length > 0;

                    // The item's words move by the move's columns; a number that got shorter takes as many spaces
                    // after it, unless that makes five blanks (indented code): then by as many columns less.
                    var item = read[i].Item!;
                    Assert.True(reread[i].Item is not null, $"Line {i} is no item after its move in:\n{afterText}");
                    var shorter = item.Marker.Length - reread[i].Item!.Marker.Length;
                    var spaced = read[i].Code != LineCode.Indented && item.Content - item.Indent - item.Marker.Length + shorter <= 4;
                    var delta = reread[i].Item!.Content - item.Content;
                    var indentDelta = Columns(after[i]) - Columns(rows[i]);
                    Assert.True(delta == (spaced ? indentDelta : indentDelta - shorter), $"The words of line {i} after its move in:\n{text}\nafter:\n{afterText}");
                    // Alt+Left: the lines after it under its old parent come under it, each moved by the columns that
                    // keep it where it stood to the parent's words, now the item's.
                    var oldParent = deeper || !moved ? -1 : read[i].Parent;
                    var follow = oldParent < 0 ? 0 : reread[i].Item!.Content - read[oldParent].Item!.Content;
                    for (var j = 0; j < rows.Length; j++)
                    {
                        var said = $"Line {j} after a move of line {i} (deeper {deeper}) in:\n{text}\nafter:\n{afterText}";
                        var inMove = moved && (j == i || lines[j].Ancestors.Contains(i));
                        if (oldParent >= 0 && j > i && !inMove && read[j].Items.Contains(oldParent) && !(read[j].Blank && read[j].Code == LineCode.None))
                        {
                            Assert.True(reread[j].Items.SequenceEqual(read[j].Items.Select(item => item == oldParent ? i : item)), said);
                            Assert.True(reread[j].Code == read[j].Code, said);
                            if (!read[j].Blank && lines[j].CodeStart < 0)
                            {
                                Assert.True(Columns(after[j]) - Columns(rows[j]) == follow, said);
                                // Only blanks change (the blanks after a marker written as spaces), and a number made 1.
                                var words = read[j].Item is { } own ? own.Text : rows[j].TrimStart();
                                Assert.True(read[j].Item is null ? after[j].TrimStart() == words : reread[j].Item!.Text == words, said);
                                Assert.True(read[j].Item is not { } renumbered || reread[j].Item!.Marker == renumbered.Marker || reread[j].Item!.Marker == "1" + renumbered.Marker[^1], said);
                            }

                            if (lines[j].CodeStart >= 0)
                            {
                                Assert.True(after[j].EndsWith(lines[j].Code, StringComparison.Ordinal) && reread[j].CodeStart == lines[j].CodeStart + follow, said);
                            }

                            continue;
                        }

                        if (!inMove)
                        {
                            // The one line outside the move that may change: the ordered sibling after it that Alt+Left
                            // takes under it as its first item, numbered 1, its words where they were.
                            Assert.True(
                                rows[j] == after[j]
                                || (!deeper && read[j].Item is { } next && read[j].Parent == read[i].Parent
                                    && reread[j].Item is { } one && one.Marker == "1" + next.Marker[^1] && one.Content == next.Content),
                                said);
                            if (read[j].Item is not null && moved)
                            {
                                // Alt+Left takes the siblings after it under it, at their own columns, which may reach the
                                // words of one of its children, or they stay beside it.
                                var sibling = !deeper && j > i && read[j].Parent == read[i].Parent;
                                Assert.True(reread[j].Parent == read[j].Parent || (sibling && (reread[j].Items.Contains(i) || reread[j].Parent == reread[i].Parent)), said);
                            }

                            continue;
                        }

                        if (lines[j].CodeStart >= 0)
                        {
                            var code = lines[j].Code;
                            Assert.True(after[j].EndsWith(code, StringComparison.Ordinal), said);
                            Assert.True(ColumnAt(after[j], after[j].Length - code.Length) == lines[j].CodeStart + delta, said);
                            Assert.True(reread[j].Code == read[j].Code && reread[j].CodeStart == lines[j].CodeStart + delta, said);
                        }

                        if (read[j].Item is { } under)
                        {
                            Assert.True(reread[j].Item is { } now && now.Content == under.Content + delta, said);
                            var parent = j != i ? read[j].Parent
                                : deeper ? MarkdownBlocks.SiblingAbove(read, i)
                                : read[read[i].Parent].Parent;
                            Assert.True(reread[j].Parent == parent, said);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// A generated line: what it is ("item", "fence", "code", "space" for a whitespace-only line of code, "blank"), the
    /// item lines it is under, and for code (an item's own line too, when five blanks or more follow its marker) the
    /// column where its code starts and the code.
    /// </summary>
    private sealed record GeneratedLine(string Kind, List<int> Ancestors, int CodeStart = -1, string Code = "");

    private static readonly string[] Codes = ["all:", "\tgcc main.c", "x = 1", "  two in", "\t\tdeep", "}"];

    private static readonly string[] Spaces = ["", " ", "  ", "\t", " \t"];

    private static readonly int[] Starts = [1, 9, 99];

    /// <summary>A line's leading blanks in columns, a tab to the next multiple of 4.</summary>
    private static int Columns(string line) => ColumnAt(line, line.Length - line.TrimStart(' ', '\t').Length);

    /// <summary>The column of the character at <paramref name="index"/>, a tab to the next multiple of 4 and any other character one.</summary>
    private static int ColumnAt(string line, int index)
    {
        var column = 0;
        for (var i = 0; i < index; i++)
        {
            column = line[i] == '\t' ? ((column / 4) + 1) * 4 : column + 1;
        }

        return column;
    }

    /// <summary>A nested list of up to three levels, its items of every form, each maybe with a fenced or an indented code block under it.</summary>
    private static (string Text, List<GeneratedLine> Lines) GeneratedList(Random random)
    {
        var rows = new List<string>();
        var lines = new List<GeneratedLine>();

        // Blanks from the column given to the width, a tab now and then where it ends at or before the width.
        string Blanks(int from, int width)
        {
            var blanks = new System.Text.StringBuilder();
            var column = from;
            while (column < width)
            {
                var stop = ((column / 4) + 1) * 4;
                if (stop <= width && random.Next(2) == 0)
                {
                    blanks.Append('\t');
                    column = stop;
                }
                else
                {
                    blanks.Append(' ');
                    column++;
                }
            }

            return blanks.ToString();
        }

        void Code(int codeStart, List<int> ancestors, bool spaceAllowed)
        {
            // Now and then a whitespace-only line of code: its blanks past the code's start are its code.
            var space = spaceAllowed && random.Next(4) == 0;
            var code = space ? Spaces[random.Next(Spaces.Length)] : Codes[random.Next(Codes.Length)];
            rows.Add(Blanks(0, codeStart) + code);
            lines.Add(new GeneratedLine(space ? "space" : "code", ancestors, codeStart, code));
        }

        void Items(int indent, int level, List<int> ancestors)
        {
            var numbered = random.Next(2) == 0;
            var count = random.Next(1, 4);
            // Numbers of one, two and three digits ("9." to "11.", "99." to "101.", made first children by Alt+Right); a
            // list right under an item's words, which are a paragraph, starts at 1, as only 1 interrupts one.
            var underWords = lines.Count > 0 && lines[^1].Kind == "item" && lines[^1].CodeStart < 0;
            var number = underWords ? 1 : Starts[random.Next(Starts.Length)];
            for (var n = 1; n <= count; n++)
            {
                var marker = numbered ? $"{number + n - 1}." : "-";
                var self = rows.Count;
                var mine = new List<int>(ancestors) { self };
                var markerEnd = indent + marker.Length;
                var lead = Blanks(0, indent) + marker;
                // The blanks after the marker: a space, a tab, a space and a tab, or five columns or more (indented code).
                var form = random.Next(4);
                var gap = form switch
                {
                    0 => " ",
                    1 => "\t",
                    2 => " \t",
                    _ => " " + Blanks(markerEnd + 1, markerEnd + 5),
                };
                var words = ColumnAt(lead + gap, (lead + gap).Length);
                if (form == 2 && words - markerEnd > 4)
                {
                    gap = " ";
                    words = markerEnd + 1;
                }

                var codeFirst = form == 3;
                var content = codeFirst ? markerEnd + 1 : words;
                var onItsLine = !codeFirst && random.Next(4) == 0;
                var text = (onItsLine ? "```item" : "item") + self;
                rows.Add(lead + gap + text);
                lines.Add(codeFirst ? new GeneratedLine("item", ancestors, content + 4, text) : new GeneratedLine("item", ancestors));
                if (codeFirst)
                {
                    for (var c = random.Next(3); c > 0; c--)
                    {
                        Code(content + 4, mine, spaceAllowed: true);
                    }
                }

                if (onItsLine)
                {
                    // Its code starts at the item's words; the closing fence anywhere up to three columns past them.
                    for (var c = random.Next(1, 4); c > 0; c--)
                    {
                        Code(content, mine, spaceAllowed: true);
                    }

                    rows.Add(Blanks(0, content + random.Next(4)) + "```");
                    lines.Add(new GeneratedLine("fence", mine));
                    rows.Add(string.Empty);
                    lines.Add(new GeneratedLine("blank", mine));
                }

                switch (random.Next(3))
                {
                    case 0:
                        rows.Add(string.Empty);
                        lines.Add(new GeneratedLine("blank", mine));
                        var fence = content + random.Next(4);
                        rows.Add(Blanks(0, fence) + "```");
                        lines.Add(new GeneratedLine("fence", mine));
                        for (var c = random.Next(1, 4); c > 0; c--)
                        {
                            Code(fence, mine, spaceAllowed: true);
                        }

                        rows.Add(Blanks(0, fence) + "```");
                        lines.Add(new GeneratedLine("fence", mine));
                        rows.Add(string.Empty);
                        lines.Add(new GeneratedLine("blank", mine));
                        break;
                    case 1:
                        rows.Add(string.Empty);
                        lines.Add(new GeneratedLine("blank", mine));
                        Code(content + 4, mine, spaceAllowed: false);
                        for (var c = random.Next(3); c > 0; c--)
                        {
                            Code(content + 4, mine, spaceAllowed: true);
                        }

                        rows.Add(string.Empty);
                        lines.Add(new GeneratedLine("blank", mine));
                        break;
                }

                if (level < 3 && random.Next(2) == 0)
                {
                    Items(content, level + 1, mine);
                }
            }
        }

        Items(0, 1, []);

        // A whitespace-only line is code inside a fence and between lines of indented code; after an indented block's
        // last line of code, before a blank line and the next block or at the text's end, it is none.
        for (var j = 0; j < lines.Count; j++)
        {
            if (lines[j].Kind != "space")
            {
                continue;
            }

            var next = j + 1;
            var blank = false;
            while (next < lines.Count && lines[next].Kind is "space" or "blank")
            {
                blank |= lines[next].Kind == "blank";
                next++;
            }

            if (!(next < lines.Count && (lines[next].Kind == "code" || (lines[next].Kind == "fence" && !blank))))
            {
                lines[j] = lines[j] with { CodeStart = -1 };
            }
        }

        return (string.Join('\n', rows), lines);
    }

    [Fact]
    public void Alt_Page_keeps_a_line_inside_its_front_matter_or_comment()
    {
        // Front matter and a comment hold their lines as a code block does.
        var front = "---\ntitle: x\nauthor: y\n---\n# H\ntext";
        var down = MarkdownMove.LineToEdge(front, front.IndexOf("title", StringComparison.Ordinal), 0, toEnd: true);
        Assert.Equal("---\nauthor: y\ntitle: x\n---\n# H\ntext", Apply(front, down));
        Assert.Equal("Moved to the bottom of the front matter", down.Said);
        var comment = "# H\na\n<!--\nc1\nc2\n-->\nb";
        var up = MarkdownMove.LineToEdge(comment, comment.IndexOf("c2", StringComparison.Ordinal), 0, toEnd: false);
        Assert.Equal("# H\na\n<!--\nc2\nc1\n-->\nb", Apply(comment, up));
        Assert.Equal("Moved to the top of the comment", up.Said);
    }

    [Fact]
    public void A_line_move_keeps_the_selection_on_what_it_held()
    {
        // Lines 3 and 4 selected and moved up; the same characters are selected after, from the new start.
        var text = "1\n2\n3\n4\n5";
        var change = MarkdownMove.LineUp(text, 4, 3);
        Assert.Equal("1\n3\n4\n2\n5", Apply(text, change));
        Assert.Equal(2, change.Caret);
        Assert.Equal(3, change.Selected);
        // A selection to the start of the next line keeps ending after the moved lines' last break.
        var whole = MarkdownMove.LineDown(text, 2, 4);
        Assert.Equal("1\n4\n2\n3\n5", Apply(text, whole));
        Assert.Equal("1\n4\n".Length, whole.Caret);
        Assert.Equal("2\n3\n".Length, whole.Selected);
        // A caret alone stays a caret.
        Assert.Equal(0, MarkdownMove.LineDown(text, 0, 0).Selected);
    }

    // ---- renumbered items, breaks and underlined headings ----

    [Fact]
    public void A_renumbered_item_keeps_its_words_with_the_lines_under_it()
    {
        // "10." made the first child becomes "1.", one character shorter; a space after it keeps the words at the
        // column the move gives them, so the code under b keeps every byte from its start and stays code.
        var code = "9. a\n10. b\n\n        code under b";
        var deeper = Apply(code, MarkdownMove.ListDepth(code, code.IndexOf('b'), deeper: true));
        Assert.Equal("9. a\n   1.  b\n\n           code under b", deeper);
        var read = MarkdownBlocks.Read(deeper);
        Assert.Equal(7, read[1].Item!.Content);
        Assert.Equal((LineCode.Indented, 11), (read[3].Code, read[3].CodeStart));
        // The nested item three columns past b's words stays b's child.
        var nested = "9. a\n10. b\n       - nested";
        var moved = Apply(nested, MarkdownMove.ListDepth(nested, nested.IndexOf('b'), deeper: true));
        Assert.Equal("9. a\n   1.  b\n          - nested", moved);
        Assert.Equal([0, 1, 2], MarkdownBlocks.Read(moved)[2].Items);
        // "100." becomes "1." with two spaces more after it.
        var hundred = "99. a\n100. b\n      - c";
        Assert.Equal("99. a\n    1.   b\n          - c", Apply(hundred, MarkdownMove.ListDepth(hundred, hundred.IndexOf('b'), deeper: true)));
        // Where the spaces would make five blanks after the marker (indented code), the blanks stay and the lines
        // under the item move with its words, one column less.
        var wide = "9. a\n10.    b\n        - c";
        var wideMoved = Apply(wide, MarkdownMove.ListDepth(wide, wide.IndexOf('b'), deeper: true));
        Assert.Equal("9. a\n   1.    b\n          - c", wideMoved);
        Assert.Equal([0, 1, 2], MarkdownBlocks.Read(wideMoved)[2].Items);
        // An item whose first block is indented code: its code keeps its bytes and its column past the words.
        var first = "9. a\n10.     code\n        more";
        var firstMoved = Apply(first, MarkdownMove.ListDepth(first, first.IndexOf("code", StringComparison.Ordinal), deeper: true));
        Assert.Equal("9. a\n   1.     code\n          more", firstMoved);
        Assert.Equal((LineCode.Indented, 10), (MarkdownBlocks.Read(firstMoved)[2].Code, MarkdownBlocks.Read(firstMoved)[2].CodeStart));
    }

    [Fact]
    public void Alt_Left_numbers_the_ordered_sibling_it_takes_under_it_1()
    {
        // Item c comes under b as its first item, right under b's words, where only 1 starts an item.
        var text = "1. a\n   1. b\n   2. c";
        var moved = Apply(text, MarkdownMove.ListDepth(text, text.IndexOf('b'), deeper: false));
        Assert.Equal("1. a\n1. b\n   1. c", moved);
        Assert.Equal([1, 2], MarkdownBlocks.Read(moved)[2].Items);
        // A longer number takes spaces after "1.", so its words stay at their column.
        var longer = "- a\n  - b\n  12. c";
        var longerMoved = Apply(longer, MarkdownMove.ListDepth(longer, longer.IndexOf('b'), deeper: false));
        Assert.Equal("- a\n- b\n  1.  c", longerMoved);
        Assert.Equal([1, 2], MarkdownBlocks.Read(longerMoved)[2].Items);
        // When b has an item under it already, c is its second and keeps its number.
        var second = "1. a\n   1. b\n      - x\n   2. c";
        Assert.Equal("1. a\n1. b\n   - x\n   2. c", Apply(second, MarkdownMove.ListDepth(second, second.IndexOf('b'), deeper: false)));
    }

    [Fact]
    public void Alt_Right_after_a_thematic_break_has_nothing_to_go_under()
    {
        // "* * *" is no item "* *" for "- a" to go under.
        var text = "* * *\n- a\n- b";
        Assert.Equal("No item above it at its level to go under: nothing changed", MarkdownMove.ListDepth(text, text.IndexOf('a'), deeper: true).Said);
    }

    [Fact]
    public void A_setext_heading_moves_with_its_underline()
    {
        // The heading's line and its underline are one unit for Alt+Up and Alt+Down, moved and passed.
        // Beside headings of number signs, so that no paragraph's line is joined to it (that is refused).
        var text = "# intro\nTitle\n=====\n# body";
        var up = MarkdownMove.LineUp(text, text.IndexOf("====", StringComparison.Ordinal), 0);
        Assert.Equal("Title\n=====\n# intro\n# body", Apply(text, up));
        Assert.Equal("Moved above line 3", up.Said);
        Assert.Equal("Title\n".Length, up.Caret);
        var passedUp = MarkdownMove.LineUp(text, text.IndexOf("# body", StringComparison.Ordinal), 0);
        Assert.Equal("# intro\n# body\nTitle\n=====", Apply(text, passedUp));
        Assert.Equal("Moved above line 3", passedUp.Said);
        var passedDown = MarkdownMove.LineDown(text, 0, 0);
        Assert.Equal("Title\n=====\n# intro\n# body", Apply(text, passedDown));
        Assert.Equal("Moved below line 2", passedDown.Said);
        // Alt+Page: on the underline it is on a heading, and a line under the heading stays under its underline.
        Assert.Equal("On a heading: nothing moved", MarkdownMove.LineToEdge(text, text.IndexOf("====", StringComparison.Ordinal), 0, toEnd: false).Said);
        var under = "Title\n---\na\nb";
        Assert.Equal("Title\n---\nb\na", Apply(under, MarkdownMove.LineToEdge(under, under.IndexOf('b'), 0, toEnd: false)));
        // Alt+Shift+Down: a setext section passes the next of its level, its underline with it.
        var sections = "One\n---\none\n\nTwo\n---\ntwo";
        var section = MarkdownMove.Section(sections, 0, 1);
        Assert.Equal("Moved below the heading Two", section.Said);
        Assert.Equal("Two\n---\ntwo\n\nOne\n---\none", Apply(sections, section));
    }

    // ---- the unit's depth, Alt+Right and Alt+Left (2026-12-30) ----

    [Fact]
    public void Alt_Right_on_a_heading_takes_its_whole_section_one_level_deeper()
    {
        var text = "# A\n\n## B\n\ntext\n\n### C\n\n## D";
        var caret = text.IndexOf('B');
        var change = MarkdownMove.Depth(text, caret, deeper: true);
        Assert.Equal("# A\n\n### B\n\ntext\n\n#### C\n\n## D", Apply(text, change));
        Assert.Equal(MarkdownMove.SectionAt(3), change.Said);
        Assert.False(change.Edge);
        // The caret stays on the B, one number sign further on.
        Assert.Equal(caret + 1, change.Caret);
        var back = MarkdownMove.Depth(Apply(text, change), change.Caret, deeper: false);
        Assert.Equal(text, Apply(Apply(text, change), back));
        Assert.Equal(MarkdownMove.SectionAt(2), back.Said);
    }

    [Fact]
    public void Alt_Left_on_a_heading_takes_its_section_shallower_and_the_ends_play_the_edge()
    {
        var text = "# A\n## B\n### C\n#### D";
        Assert.Equal("# A\n# B\n## C\n### D", Apply(text, MarkdownMove.Depth(text, text.IndexOf('B'), deeper: false)));
        var top = MarkdownMove.Depth(text, 0, deeper: false);
        Assert.True(top.Edge);
        Assert.Equal(MarkdownMove.HeadingOneEdge, top.Said);
        Assert.Equal(string.Empty, top.Text);
        // A heading of level 6 anywhere in the section: no heading goes deeper.
        var deep = "## A\n###### Z\n## B";
        var refused = MarkdownMove.Depth(deep, 0, deeper: true);
        Assert.True(refused.Edge);
        Assert.Equal(MarkdownMove.DeepestHeadingEdge, refused.Said);
        // Beside it, B's own section goes deeper.
        Assert.Equal("## A\n###### Z\n### B", Apply(deep, MarkdownMove.Depth(deep, deep.IndexOf('B'), deeper: true)));
    }

    [Fact]
    public void An_underlined_heading_changes_its_underline_and_level_3_is_written_with_number_signs()
    {
        var text = "Title\n=====\n\nSub #\n---\n\ntext";
        var change = MarkdownMove.Depth(text, text.IndexOf("====", StringComparison.Ordinal), deeper: true);
        Assert.Equal("Title\n-----\n\n### Sub \\#\n\ntext", Apply(text, change));
        Assert.Equal(MarkdownMove.SectionAt(2), change.Said);
        var back = "Title\n-----\n\ntext";
        Assert.Equal("Title\n=====\n\ntext", Apply(back, MarkdownMove.Depth(back, 0, deeper: false)));
        // On the heading of level 2 itself, the caret stays in its words.
        var sub = "Sub\n---\nx";
        var made = MarkdownMove.Depth(sub, 1, deeper: true);
        Assert.Equal("### Sub\nx", Apply(sub, made));
        Assert.Equal("### S".Length, made.Caret);
    }

    [Fact]
    public void Alt_Left_on_an_item_of_the_first_level_makes_it_a_plain_line()
    {
        var text = "- a\n  - b\n    - c";
        var change = MarkdownMove.Depth(text, text.IndexOf('a'), deeper: false);
        Assert.Equal("a\n- b\n  - c", Apply(text, change));
        Assert.Equal(MarkdownMove.PlainLineMade, change.Said);
        Assert.Equal(0, change.Caret);
        // Its ordered items come out with it, a list of their own after its words; a wider marker's lines by its width.
        var ordered = "1. a\n   1. b\n   2. c\n      more";
        Assert.Equal("a\n1. b\n2. c\n   more", Apply(ordered, MarkdownMove.Depth(ordered, 3, deeper: false)));
        // Between two items it would be the words of the one above.
        var middle = "- a\n- b\n- c";
        Assert.Equal(MarkdownMove.JoinsItemAboveEdge, MarkdownMove.Depth(middle, middle.IndexOf('b'), deeper: false).Said);
        // "2." right after a paragraph's line is no item: refused.
        var numbered = "1. a\n2. b";
        var refused = MarkdownMove.Depth(numbered, 3, deeper: false);
        Assert.True(refused.Edge);
        Assert.Equal("Line 2 would read as the words above it: nothing changed", refused.Said);
        // A deeper item goes one level out as before.
        var nested = "- a\n  - b";
        Assert.Equal("Level 1", MarkdownMove.Depth(nested, nested.IndexOf('b'), deeper: false).Said);
    }

    [Fact]
    public void Alt_Right_on_a_plain_or_blank_line_makes_a_list_item_of_the_list_above()
    {
        var plain = MarkdownMove.Depth("text", 0, deeper: true);
        Assert.Equal("- text", Apply("text", plain));
        Assert.Equal(MarkdownMove.ListItemMade, plain.Said);
        Assert.Equal(2, plain.Caret);
        var blank = MarkdownMove.Depth("# H\n\n", 5, deeper: true);
        Assert.Equal("# H\n\n- ", Apply("# H\n\n", blank));
        Assert.Equal(7, blank.Caret);
        Assert.Equal("1. a\n\n2. b", Apply("1. a\n\nb", MarkdownMove.Depth("1. a\n\nb", 6, deeper: true)));
        Assert.Equal("1. a\n2. ", Apply("1. a\n", MarkdownMove.Depth("1. a\n", 5, deeper: true)));
        Assert.Equal("* [x] a\n\n* [ ] b", Apply("* [x] a\n\nb", MarkdownMove.Depth("* [x] a\n\nb", 9, deeper: true)));
        // The rest of its paragraph comes into the item as its words.
        Assert.Equal("- one\ntwo", Apply("one\ntwo", MarkdownMove.Depth("one\ntwo", 0, deeper: true)));
        // Alt+Left on a plain line: nothing to leave.
        var left = MarkdownMove.Depth("text", 0, deeper: false);
        Assert.True(left.Edge);
        Assert.Equal(MarkdownMove.PlainLineEdge, left.Said);
    }

    [Fact]
    public void Code_the_front_matter_a_table_and_a_quote_stay_as_they_are()
    {
        var code = "```\n# code\n```";
        Assert.Equal(MarkdownMove.CodeEdge, MarkdownMove.Depth(code, 5, deeper: true).Said);
        var front = "---\ntitle: x\n---\n\ntext";
        Assert.Equal(MarkdownMove.FrontMatterEdge, MarkdownMove.Depth(front, 5, deeper: true).Said);
        var table = "| a | b |\n| --- | --- |\n| 1 | 2 |";
        var row = MarkdownMove.Depth(table, table.IndexOf('1'), deeper: true);
        Assert.True(row.Edge);
        Assert.Equal(MarkdownMove.TableEdge, row.Said);
        Assert.Equal(MarkdownMove.QuoteEdge, MarkdownMove.Depth("> words", 3, deeper: true).Said);
        Assert.Equal(MarkdownMove.CommentEdge, MarkdownMove.Depth("<!--\nnote\n-->", 6, deeper: true).Said);
    }

    [Fact]
    public void Every_line_of_a_mixed_text_takes_either_key_and_a_change_reads_back()
    {
        // Every line, both ways: an edge changes nothing; a change of a heading's section goes back with the other key.
        var text = "---\ntitle: x\n---\n\nIntro\n=====\n\nwords\nmore words\n\n- a\n  - [ ] b\n    text\n\n1. one\n\n## Two\n\n> quote\n\n```\ncode\n```\n\n| a |\n| - |\n| 1 |\n\n### Three ###\n\nSub\n---\n\n<!-- c -->\n";
        var starts = MarkdownMoveLineStarts(text);
        foreach (var start in starts)
        {
            foreach (var deeper in new[] { true, false })
            {
                var change = MarkdownMove.Depth(text, start, deeper);
                if (change.Edge)
                {
                    Assert.Equal((0, string.Empty), (change.Length, change.Text));
                    continue;
                }

                Assert.InRange(change.Caret, 0, Apply(text, change).Length);
                // A deeper section ends where it ended, so the other key takes it back; an underlined heading written with
                // number signs stays so, and a shallower one takes the sections after it of its new level under it, as a
                // list item does its siblings.
                var after = Apply(text, change);
                if (deeper && change.Said.StartsWith("Section at", StringComparison.Ordinal) && after.Count(c => c == '\n') == text.Count(c => c == '\n'))
                {
                    Assert.Equal(text, Apply(after, MarkdownMove.Depth(after, change.Caret, deeper: false)));
                }
            }
        }
    }

    private static List<int> MarkdownMoveLineStarts(string text)
    {
        var starts = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                starts.Add(i + 1);
            }
        }

        return starts;
    }
}
