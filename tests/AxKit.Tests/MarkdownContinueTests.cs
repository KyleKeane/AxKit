using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// axDown's main action, Ctrl+Enter (docs/axDown/SPEC.md AD-12.8): one more of what the caret is in. Each case is a text
/// with the caret as "|" and the text after it with the caret as "|"; what is said is compared with its constant.
/// </summary>
public sealed class MarkdownContinueTests
{
    /// <summary>The main action run on a marked text: the text after it with the caret marked, what was said and the edge.</summary>
    private static (string Text, string Said, bool Edge) Run(string marked)
    {
        var start = marked.IndexOf('|');
        var text = marked.Replace("|", string.Empty);
        var change = MarkdownContinue.Add(text, start);
        var after = text[..change.Start] + change.Text + text[(change.Start + change.Length)..];
        Assert.InRange(change.Caret, 0, after.Length);
        return (after.Insert(change.Caret, "|"), change.Said, change.Edge);
    }

    // ---- a list item ----

    [Theory]
    // A bullet continues its list with its own character, after the caret's item, wherever the caret is on it.
    [InlineData("- a|\n- b\n", "- a\n- |\n- b\n")]
    [InlineData("- |a\n- b\n", "- a\n- |\n- b\n")]
    [InlineData("* one\n* tw|o", "* one\n* two\n* |")]
    [InlineData("+ x|\r\n", "+ x\r\n+ |\r\n")]
    // A continuation line is the item's: the new item comes after it.
    [InlineData("- first\n  go|es on\n- next\n", "- first\n  goes on\n- |\n- next\n")]
    // The items under it go along: the new item comes after them, at the caret's item's level.
    [InlineData("- a|\n  - a1\n  - a2\n- b\n", "- a\n  - a1\n  - a2\n- |\n- b\n")]
    // A nested item continues its own list, at its indentation.
    [InlineData("- a\n  - a|1\n- b\n", "- a\n  - a1\n  - |\n- b\n")]
    // A task's box comes unchecked.
    [InlineData("- [x] done|\n", "- [x] done\n- [ ] |\n")]
    // A text of one line has no break to copy: the edit control's own, "\r\n".
    [InlineData("- [ ] to do|", "- [ ] to do\r\n- [ ] |")]
    // The blanks after the marker are kept, so the words start at the same column.
    [InlineData("-   wide|\n", "-   wide\n-   |\n")]
    // A loose list (a blank line between its items) gets the blank line too.
    [InlineData("- a|\n\n- b\n", "- a\n\n- |\n\n- b\n")]
    [InlineData("- a\n\n- b|\n\nAfter.\n", "- a\n\n- b\n\n- |\n\nAfter.\n")]
    public void A_list_item_continues_its_list(string before, string after)
    {
        Assert.Equal((after, MarkdownContinue.ListItemAdded, false), Run(before));
    }

    [Theory]
    // The next number, and the items after it numbered on so that the list reads in order.
    [InlineData("1. a|\n2. b\n3. c\n", "1. a\n2. |\n3. b\n4. c\n")]
    [InlineData("1) a|\n2) b\n", "1) a\n2) |\n3) b\n")]
    // Numbers that already read in order after it stay as they are.
    [InlineData("1. a|\n5. b\n", "1. a\n2. |\n5. b\n")]
    // A list of another delimiter after it is another list and keeps its numbers.
    [InlineData("1. a|\n2) b\n", "1. a\n2. |\n2) b\n")]
    // Nine becoming ten takes a space after it where there are two, so the words stay at their column.
    [InlineData("8. a|\n9.  b\n", "8. a\n9. |\n10. b\n")]
    // With one space, the lines under it go one column further so that they stay under it.
    [InlineData("8. a|\n9. b\n   more\n", "8. a\n9. |\n10. b\n    more\n")]
    public void An_ordered_item_takes_the_next_number(string before, string after)
    {
        Assert.Equal((after, MarkdownContinue.ListItemAdded, false), Run(before));
    }

    // ---- a heading section ----

    [Theory]
    // On a heading or in its text: a new heading of its level after the section, before the next of its level.
    [InlineData("# A|\n\ntext a\n\n# B\n", "# A\n\ntext a\n\n# |\n\n# B\n", 1)]
    [InlineData("# A\n\ntext| a\n\n# B\n", "# A\n\ntext a\n\n# |\n\n# B\n", 1)]
    // The section holds its deeper sections: the new heading comes after them.
    [InlineData("## A|\n\n### A1\n\nx\n\n## B\n", "## A\n\n### A1\n\nx\n\n## |\n\n## B\n", 2)]
    // In a deeper section, a heading of its level, before the next heading of the same or a higher level.
    [InlineData("## A\n\n### A|1\n\nx\n\n## B\n", "## A\n\n### A1\n\nx\n\n### |\n\n## B\n", 3)]
    // At the end of the text.
    [InlineData("# A\n\ntext|", "# A\n\ntext\n\n# |", 1)]
    [InlineData("# A\r\n\r\ntext|\r\n", "# A\r\n\r\ntext\r\n\r\n# |\r\n", 1)]
    // A file without blank lines around its headings gets none.
    [InlineData("# A|\ntext\n# B\n", "# A\ntext\n# |\n# B\n", 1)]
    // An underlined heading's section gets a heading of number signs of its level.
    [InlineData("Title|\n=====\n\ntext\n", "Title\n=====\n\ntext\n\n# |\n", 1)]
    // In a code block: the section the block is in, never an item of the dashes inside it.
    [InlineData("# A\n\n```\n- co|de\n```\n", "# A\n\n```\n- code\n```\n\n# |\n", 1)]
    // On a blank line after a list: the section.
    [InlineData("# A\n\n- a\n|\nmore\n", "# A\n\n- a\n\nmore\n\n# |\n", 1)]
    public void A_section_gets_a_new_heading_of_its_level_after_it(string before, string after, int level)
    {
        Assert.Equal((after, MarkdownContinue.SectionAdded(level), false), Run(before));
    }

    [Theory]
    // Before the first heading and on no list item: nothing, the edge sound and no words.
    [InlineData("just te|xt\n\n# A\n")]
    [InlineData("|")]
    [InlineData("---\ntitle: |x\n---\n\n# A\n")]
    public void Before_the_first_heading_nothing_changes(string before)
    {
        var text = before.Replace("|", string.Empty);
        Assert.Equal((before, string.Empty, true), Run(before));
        Assert.Equal(0, MarkdownContinue.Add(text, before.IndexOf('|')).Length);
    }

    /// <summary>Front matter holds no item: a dash in it is not continued.</summary>
    [Fact]
    public void A_dash_in_the_front_matter_is_no_item()
    {
        var (_, said, edge) = Run("---\ntags:\n- o|ne\n---\n\ntext\n");
        Assert.True(edge);
        Assert.Equal(string.Empty, said);
    }
}
