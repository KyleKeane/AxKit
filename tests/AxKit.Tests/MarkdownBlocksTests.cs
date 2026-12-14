using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The one reading of a Markdown text's block structure by columns (<see cref="MarkdownBlocks"/>), which the outline and the moves share.</summary>
public sealed class MarkdownBlocksTests
{
    [Fact]
    public void An_items_content_column_counts_a_tab_after_its_marker_to_the_next_multiple_of_4()
    {
        var read = MarkdownBlocks.Read("-\ta\n- b\n1.\tc\n  -\td");
        Assert.Equal([4, 2, 4, 4], read.Select(line => line.Item!.Content));
        Assert.Equal([0, 0, 0, 2], read.Select(line => line.Item!.Indent));
        // d, two columns in, does not reach c's words at 4: it is beside c, at the first level.
        Assert.Equal([3], read[3].Items);
    }

    [Fact]
    public void A_line_is_inside_the_items_whose_words_it_reaches()
    {
        var read = MarkdownBlocks.Read("- a\n  - b\n    more of b\n\n  more of a\n - c\n\n   under c");
        Assert.Equal([0], read[0].Items);
        Assert.Equal([0, 1], read[1].Items);
        Assert.Equal([0, 1], read[2].Items);
        Assert.Equal([0, 1], read[3].Items);   // a blank line closes no item
        Assert.Equal([0], read[4].Items);
        // One space in front is beside a, as CommonMark reads it: a sibling.
        Assert.Equal([5], read[5].Items);
        Assert.Equal(-1, read[5].Parent);
        Assert.Equal([5], read[7].Items);
        Assert.Equal(1, read[2].Parent);
        Assert.Equal(0, read[1].Parent);
    }

    [Fact]
    public void A_paragraph_continues_lazily_and_a_block_start_ends_the_item()
    {
        var read = MarkdownBlocks.Read("- a\nlazy\n# heading\n- b\n> quote");
        Assert.Equal([0], read[1].Items);
        Assert.Empty(read[2].Items);
        Assert.Empty(read[4].Items);
        // Indented far past an item's words inside its paragraph: the paragraph's text, no item and no code.
        var far = MarkdownBlocks.Read("- a\n        - b");
        Assert.Null(far[1].Item);
        Assert.Equal(LineCode.None, far[1].Code);
        Assert.Equal([0], far[1].Items);
    }

    [Fact]
    public void A_fence_opens_three_columns_past_its_items_words_at_most_and_closes_with_as_long_a_run()
    {
        var read = MarkdownBlocks.Read("- a\n  - b\n\n     ```js\n     - x\n    ~~~\n     ````\n- c");
        Assert.Equal(LineCode.Fence, read[3].Code);
        Assert.Equal([LineCode.Fenced, LineCode.Fenced], [read[4].Code, read[5].Code]);
        Assert.Equal(5, read[4].CodeStart);
        Assert.Null(read[4].Item);
        Assert.Equal(LineCode.Fence, read[6].Code);
        Assert.NotNull(read[7].Item);
        Assert.Equal(0, read[4].Fenced);
        Assert.Equal(MarkdownBlocks.CodeBlockName, read[4].BlockName);
        // Four columns past b's words it is indented code, not a fence.
        var indented = MarkdownBlocks.Read("- a\n  - b\n\n        ```\n- c");
        Assert.Equal(LineCode.Indented, indented[3].Code);
        Assert.Equal(8, indented[3].CodeStart);
    }

    [Fact]
    public void A_fence_on_an_items_own_line_holds_the_lines_under_it_and_ends_with_the_item()
    {
        var read = MarkdownBlocks.Read("- ```make\n  all:\n  \tcc x.c\n- b\n  ```");
        Assert.NotNull(read[0].Item);
        Assert.Equal(LineCode.Fence, read[0].Code);
        Assert.Equal([2, 2], [read[1].CodeStart, read[2].CodeStart]);
        // Unclosed, it ends with its item: b is an item and the line under it opens a fence of its own.
        Assert.NotNull(read[3].Item);
        Assert.Equal(LineCode.Fence, read[4].Code);
        // Backticks with another backtick after them are inline code: the item's words.
        Assert.Equal(LineCode.None, MarkdownBlocks.Read("- ```x``` y")[0].Code);
    }

    [Fact]
    public void Five_blanks_or_more_after_a_marker_make_the_items_first_block_indented_code()
    {
        foreach (var text in new[] { "-     ```\n      x\n  - y", "-\t\t```\n      x\n  - y" })
        {
            var read = MarkdownBlocks.Read(text);
            Assert.Equal(2, read[0].Item!.Content);
            Assert.Equal(LineCode.Indented, read[0].Code);
            Assert.Equal(6, read[0].CodeStart);
            Assert.Equal(LineCode.Indented, read[1].Code);
            Assert.Equal([0, 2], read[2].Items);
        }
    }

    [Fact]
    public void Indented_code_needs_a_line_that_is_no_paragraph_before_it()
    {
        var read = MarkdownBlocks.Read("para\n    not code\n\n    code\n\n    more\nafter");
        Assert.Equal(LineCode.None, read[1].Code);
        Assert.Equal([LineCode.Indented, LineCode.Indented, LineCode.Indented], [read[3].Code, read[4].Code, read[5].Code]);
        Assert.Equal(4, read[3].CodeStart);
        Assert.Equal(LineCode.None, read[6].Code);
        // At the first level a tab is four columns: a tab-indented dash after a blank line is code, no item.
        Assert.Null(MarkdownBlocks.Read("\t- a")[0].Item);
    }

    [Fact]
    public void Front_matter_and_comments_hide_their_lines_and_name_their_blocks()
    {
        var read = MarkdownBlocks.Read("---\ntitle: x\n---\n<!--\n- hidden\n-->\n- item");
        Assert.True(read[1].Hidden);
        Assert.Equal(MarkdownBlocks.FrontMatterName, read[1].BlockName);
        Assert.True(read[4].Hidden);
        Assert.Null(read[4].Item);
        Assert.Equal(MarkdownBlocks.CommentName, read[4].BlockName);
        Assert.NotNull(read[6].Item);
    }

    [Fact]
    public void An_item_with_no_words_and_a_blank_line_after_it_holds_nothing_more()
    {
        // CommonMark 5.2: an item begins with at most one blank line. The blank line is inside it, as after any item;
        // the indented line after it is not.
        var read = MarkdownBlocks.Read("-\n\n  foo");
        Assert.Equal([0], read[1].Items);
        Assert.Empty(read[2].Items);
        // Nested, the empty item ends and its parent holds the line.
        var nested = MarkdownBlocks.Read("- a\n\n  -\n\n    foo");
        Assert.Equal([0, 2], nested[3].Items);
        Assert.Equal([0], nested[4].Items);
        // Without the blank line, the line under it is its own; with words, the item holds lines after a blank line.
        Assert.Equal([0], MarkdownBlocks.Read("-\n  foo")[1].Items);
        Assert.Equal([0], MarkdownBlocks.Read("- a\n\n  foo")[2].Items);
    }

    [Fact]
    public void A_comment_ends_with_its_item()
    {
        // The comment opened in a's words ends where a ends: b is an item, its line not hidden.
        var read = MarkdownBlocks.Read("- a\n  <!-- note\n  more\n- b\n-->");
        Assert.True(read[2].Hidden);
        Assert.Equal([0], read[2].Items);
        Assert.False(read[3].Hidden);
        Assert.NotNull(read[3].Item);
        Assert.False(read[4].Hidden);
        // A blank line inside it keeps it open, and a line in the item's words stays in it.
        var blank = MarkdownBlocks.Read("- a\n  <!--\n\n  - not an item\n  -->\n- b");
        Assert.True(blank[3].Hidden);
        Assert.Null(blank[3].Item);
        Assert.NotNull(blank[5].Item);
    }

    [Fact]
    public void The_sibling_above_is_the_item_of_the_nearest_line_at_its_level_under_the_same_parent()
    {
        var read = MarkdownBlocks.Read("- a\n  - x\n\n    more\n- b\n\ntext\n- c\n  - y\n  - z");
        Assert.Equal(0, MarkdownBlocks.SiblingAbove(read, 4));
        Assert.Equal(-1, MarkdownBlocks.SiblingAbove(read, 7));   // text of the first level between
        Assert.Equal(8, MarkdownBlocks.SiblingAbove(read, 9));
        Assert.Equal(-1, MarkdownBlocks.SiblingAbove(read, 8));   // its parent's own line
    }

    // ---- thematic breaks, setext headings and what interrupts a paragraph ----

    [Fact]
    public void A_thematic_break_is_no_item_and_ends_a_paragraph()
    {
        // "* * *" and "- - -" are breaks (CommonMark 4.1 wins over 5.2), no items "* *" and "- -".
        var read = MarkdownBlocks.Read("* * *\n- a\n- b");
        Assert.Null(read[0].Item);
        Assert.Equal(["a", "b"], MarkdownOutline.ListItems("* * *\n- a\n- b").Select(item => item.Text));
        // Under a paragraph line "- - -" (blanks between its marks, so no setext underline) is a break too.
        Assert.Empty(MarkdownOutline.ListItems("Some text\n- - -\nMore"));
        Assert.Empty(MarkdownOutline.Headings("Some text\n- - -\nMore"));
        // A break is no paragraph: the line after it, four columns in, is indented code.
        Assert.Equal(LineCode.Indented, MarkdownBlocks.Read("text\n***\n    code")[2].Code);
    }

    [Fact]
    public void A_block_start_four_columns_past_the_items_words_continues_the_paragraph()
    {
        // Line 2 reaches no item's words (7) and is four columns in at the first level, where it can start no item and
        // no indented code inside a paragraph: it continues item 10's words lazily.
        var read = MarkdownBlocks.Read("   10. text of ten\n    - not an item in CommonMark\n- b");
        Assert.Equal("text of ten", read[0].Item!.Text);
        Assert.Equal([0], read[0].Items);
        Assert.Null(read[1].Item);
        Assert.Equal(LineCode.None, read[1].Code);
        Assert.Equal([0], read[1].Items);
        Assert.Equal("b", read[2].Item!.Text);
        Assert.Equal([2], read[2].Items);
    }

    [Fact]
    public void A_paragraph_underlined_with_equals_or_dashes_is_a_setext_heading()
    {
        // Level 1 for "=", level 2 for "-"; the dashes are no break and no item; a heading of two lines is one.
        var read = MarkdownBlocks.Read("Title\n=====\n\nSub\n---\n- a");
        Assert.Equal([1, 2], new[] { read[1].Setext, read[4].Setext });
        Assert.Equal([0, 3], new[] { read[1].SetextFrom, read[4].SetextFrom });
        Assert.Null(read[4].Item);
        Assert.NotNull(read[5].Item);
        Assert.Equal(
            [(1, "Title"), (2, "Sub"), (2, "Two lines")],
            MarkdownOutline.Headings("Title\n=====\n\nSub\n---\n\nTwo\nlines\n  -\n").Select(heading => (heading.Level, heading.Text)));
        // Not one: blanks between the marks, four columns in, after a blank line, or a lazy line of an item's paragraph.
        Assert.Empty(MarkdownOutline.Headings("a\n= =\n\nb\n    ---\n\n---\nc\n\n- d\n==="));
        // Under an item's words, in the item: the item's own, no heading of the text's sections, and no item either.
        var inItem = MarkdownBlocks.Read("- a\n  ---\n- b");
        Assert.Equal(2, inItem[1].Setext);
        Assert.Empty(MarkdownOutline.Headings("- a\n  ---\n- b"));
        Assert.Equal(["a", "b"], MarkdownOutline.ListItems("- a\n  ---\n- b").Select(item => item.Text));
    }

    [Fact]
    public void Only_a_bullet_or_1_with_words_interrupts_a_paragraph()
    {
        // "1986." in a hard-wrapped paragraph stays its text, and so does "2." three columns in under a's words.
        Assert.Empty(MarkdownOutline.ListItems("The year was\n1986. A great year"));
        var nested = MarkdownBlocks.Read("1. a\n   2. b");
        Assert.Null(nested[1].Item);
        Assert.Equal([0], nested[1].Items);
        // A bullet, "1." and "1)" with words do; an empty bullet does not (here the underline of a setext heading).
        Assert.Equal(["x", "y", "z"], MarkdownOutline.ListItems("t\n- x\n\nt\n1. y\n\nt\n1) z").Select(item => item.Text));
        Assert.Empty(MarkdownOutline.ListItems("t\n-\n\nt\n1."));
        // In a list's own place, past an item whose words a line does not reach, any marker starts one.
        Assert.Equal(["Foo", "bar"], MarkdownOutline.ListItems("- Foo\n1986. bar").Select(item => item.Text));
        // An ordered item made the first child is numbered 1 by Alt+Right, so it is read as one.
        var text = "1. a\n2. b";
        var change = MarkdownMove.ListDepth(text, text.IndexOf('b'), deeper: true);
        var after = MarkdownBlocks.Read(text[..change.Start] + change.Text + text[(change.Start + change.Length)..]);
        Assert.Equal([0, 1], after[1].Items);
        Assert.NotNull(after[1].Item);
    }
}
