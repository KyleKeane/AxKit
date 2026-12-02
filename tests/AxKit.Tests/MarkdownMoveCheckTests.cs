using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The one check of axDown's moves (batch K3f, the second look at 848cdd57): a move whose result would read as
/// something other than what it promises is refused, nothing changed, with the words that say why. The texts are built
/// with explicit line breaks, so that no test depends on the line endings of this file.
/// </summary>
public sealed class MarkdownMoveCheckTests
{
    private static string Apply(string text, MarkdownChange change) =>
        text[..change.Start] + change.Text + text[(change.Start + change.Length)..];

    private static int LineStart(string text, int line)
    {
        var at = 0;
        for (var i = 0; i < line; i++)
        {
            at = text.IndexOf('\n', at) + 1;
        }

        return at;
    }

    private static void Refused(MarkdownChange change, string said)
    {
        Assert.True(change.Edge);
        Assert.Equal(0, change.Length);
        Assert.Equal(string.Empty, change.Text);
        Assert.Equal(said, change.Said);
    }

    // ---- the check itself ----

    [Fact]
    public void A_result_that_reads_as_promised_passes()
    {
        var before = "- a\n- b";
        var after = "- a\n  - b";
        Assert.Null(MarkdownMoveCheck.Refusal(before, after, [0, 1], 0, -1, new MovedItem(1, 2, 0, 2)));
        // Two plain lines swapped, the moved one its own.
        Assert.Null(MarkdownMoveCheck.Refusal("one\ntwo", "two\none", [1, 0], 0, 0));
    }

    [Fact]
    public void Each_change_of_a_lines_reading_is_named()
    {
        // An item that would read as the words above it, a line that would underline a heading, a line that would
        // read as code, one hidden in a comment: each with its line's number in the text as it is.
        Assert.Equal("Line 3 would read as the words above it", MarkdownMoveCheck.Refusal("para\n\n2. two", "\npara\n2. two", [1, 0, 2], 1, 1));
        Assert.Equal("Line 1 would underline the words above it as a heading", MarkdownMoveCheck.Refusal("---\n\npara", "para\n---\n", [2, 0, 1], 2, 2));
        Assert.Equal("Line 4 would read as code", MarkdownMoveCheck.Refusal("```\ncode\n```\nx", "```\ncode\nx\n```", [0, 1, 3, 2], 2, 2));
        Assert.Equal("Line 1 would be hidden in a comment", MarkdownMoveCheck.Refusal("a\n<!--\nb\n-->", "<!--\na\nb\n-->", [1, 0, 2, 3], 1, 1));
    }

    [Fact]
    public void A_heading_that_would_change_or_appear_is_named()
    {
        // L3: "more" joined to the underlined Title.
        Assert.Equal("The heading Title would change", MarkdownMoveCheck.Refusal("Title\n=====\ntext\n# B\nmore", "# B\nmore\nTitle\n=====\ntext", [3, 4, 0, 1, 2], 0, -1));
        // A heading of number signs moved as the line's own stays the line's own: no refusal for it.
        Assert.Null(MarkdownMoveCheck.Refusal("# A\ntext", "text\n# A", [1, 0], 0, 0));
    }

    [Fact]
    public void The_moved_item_is_an_item_at_its_level_under_its_parent_with_its_lines()
    {
        Assert.Equal("It would read as the words above it", MarkdownMoveCheck.Refusal("1. A\n2.", "1. A\n   2.", [0, 1], 0, -1, new MovedItem(1, 2, 0, 2)));
        Assert.Equal("It would read at level 2", MarkdownMoveCheck.Refusal("- a\n- b", "- a\n  - b", [0, 1], 0, -1, new MovedItem(1, 2, 0, 3)));
        Assert.Equal("It would go under another item", MarkdownMoveCheck.Refusal("- a\n- b", "- a\n  - b", [0, 1], 0, -1, new MovedItem(1, 2, -1, 2)));
        // A line under the item that would leave it: c, b's child, would be b's sibling if b moved alone.
        Assert.Equal("Line 3 would no longer be under it", MarkdownMoveCheck.Refusal("- a\n- b\n  - c", "- a\n  - b\n  - c", [0, 1, 2], 0, -1, new MovedItem(1, 3, 0, 2)));
    }

    // ---- the moves, the second look at 848cdd57 ----

    [Fact]
    public void M1_Alt_Right_never_turns_an_item_into_words_or_an_underline()
    {
        // An empty bullet under a paragraph would be its setext underline.
        var dash = "- A\n- ";
        Refused(MarkdownMove.ListDepth(dash, LineStart(dash, 1), deeper: true), "It would underline the words above it as a heading: nothing changed");
        // An empty "2." cannot interrupt A's words.
        var empty = "1. A\n2.";
        Refused(MarkdownMove.ListDepth(empty, LineStart(empty, 1), deeper: true), "It would read as the words above it: nothing changed");
        // "3." under A, which ends in a paragraph, would be that paragraph's words.
        var under = "1. A\n   1. c\n\n   para of A\n3. X";
        Refused(MarkdownMove.ListDepth(under, LineStart(under, 4), deeper: true), "It would read as the words above it: nothing changed");
    }

    [Fact]
    public void L1_Alt_Left_never_turns_a_lazy_line_under_the_item_into_a_block()
    {
        // The fence and the heading are words of "3. three", lazily; moved two columns back, the fence would open.
        var text = "   * b\n\n     3. three\n\t```\n    ## Sub";
        var change = MarkdownMove.ListDepth(text, LineStart(text, 2), deeper: false);
        Assert.True(change.Edge);
        Assert.Equal(string.Empty, change.Text);
        Assert.EndsWith(": nothing changed", change.Said);
        Assert.Equal(text, Apply(text, change));
    }

    [Fact]
    public void L2_Alt_Left_numbers_the_sibling_only_where_it_reads_as_its_item()
    {
        // The sibling would be inside b's unclosed fence after the move: not renumbered, and the move refused.
        var text = "1. a\n   1. ```\n   2. c";
        var change = MarkdownMove.ListDepth(text, LineStart(text, 1), deeper: false);
        Refused(change, "Line 3 would read as code: nothing changed");
        // Where it reads as b's first item, numbered 1 as before.
        var plain = "1. a\n   1. b\n   2. c";
        Assert.Equal("1. a\n1. b\n   1. c", Apply(plain, MarkdownMove.ListDepth(plain, LineStart(plain, 1), deeper: false)));
    }

    [Fact]
    public void L3_A_section_or_line_move_never_joins_words_to_an_underlined_heading()
    {
        var sections = "Title\n=====\ntext\n# B\nmore";
        Refused(MarkdownMove.Section(sections, sections.IndexOf("# B", StringComparison.Ordinal), -1), "The heading Title would change: nothing moved");
        var edge = "# A\npara\n\n    code\nTitle\n=====";
        Refused(MarkdownMove.LineToEdge(edge, edge.IndexOf("para", StringComparison.Ordinal), 0, toEnd: true), "The heading Title would change: nothing moved");
        // Alt+Up on the underline of a heading after a paragraph's line would join that line to it.
        var line = "intro\n\nTitle\n=====\nbody";
        Refused(MarkdownMove.LineUp(line, line.IndexOf("====", StringComparison.Ordinal), 0), "Line 1 would read as a heading: nothing moved");
        // Alt+Down on the blank line before it, the same; Alt+Up on the line after it, that line joined to it.
        Refused(MarkdownMove.LineDown(line, "intro\n".Length, 0), "The heading Title would change: nothing moved");
        Refused(MarkdownMove.LineUp(line, line.IndexOf("body", StringComparison.Ordinal), 0), "The heading Title would change: nothing moved");
    }
}
