using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The format commands of a Markdown text (docs/axDown/SPEC.md AD-12): each case is a text with the caret as "|",
/// or the selection between "[" and "]", the command, and the text after it with the caret as "|". Every command
/// is a toggle, so most cases come in pairs.
/// </summary>
public sealed class MarkdownEditTests
{
    /// <summary>The command run on a marked text: the text after it with the caret marked, and what was said.</summary>
    private static (string Text, string Said, bool Edge) Run(string marked, Func<string, int, int, MarkdownChange> command)
    {
        int start;
        var length = 0;
        string text;
        if (marked.Contains('['))
        {
            start = marked.IndexOf('[');
            length = marked.IndexOf(']') - start - 1;
            text = marked.Replace("[", string.Empty).Replace("]", string.Empty);
        }
        else
        {
            start = marked.IndexOf('|');
            text = marked.Replace("|", string.Empty);
        }

        var change = command(text, start, length);
        var after = text[..change.Start] + change.Text + text[(change.Start + change.Length)..];
        Assert.InRange(change.Caret, 0, after.Length);
        return (after.Insert(change.Caret, "|"), change.Said, change.Edge);
    }

    private static Func<string, int, int, MarkdownChange> Heading(int level) => (text, caret, _) => MarkdownEdit.Heading(text, caret, level);

    private static readonly Func<string, int, int, MarkdownChange> Deeper = (text, caret, _) => MarkdownEdit.HeadingDeeper(text, caret);

    private static readonly Func<string, int, int, MarkdownChange> Shallower = (text, caret, _) => MarkdownEdit.HeadingShallower(text, caret);

    // ---- headings ----

    [Theory]
    [InlineData("one\r\nTi|tle\r\nthree", 2, "one\r\n## Ti|tle\r\nthree", "Heading 2")]
    [InlineData("one\r\n## Ti|tle\r\nthree", 2, "one\r\nTi|tle\r\nthree", "No heading")]
    [InlineData("## Ti|tle", 4, "#### Ti|tle", "Heading 4")]
    [InlineData("#|## Title", 1, "# |Title", "Heading 1")]
    [InlineData("|", 1, "# |", "Heading 1")]
    [InlineData("  indented| line", 3, "### indented| line", "Heading 3")]
    [InlineData("#tag| is no heading", 1, "# #tag| is no heading", "Heading 1")]
    [InlineData("a\nb|\nc", 1, "a\n# b|\nc", "Heading 1")]
    public void A_heading_level_is_set_changed_or_taken_away(string before, int level, string after, string said)
    {
        Assert.Equal((after, said, false), Run(before, Heading(level)));
    }

    /// <summary>
    /// L2 of the second look at 1efae85d: the heading commands leave a line of code (a fence's line, an item's own line
    /// that opens a fence), a task's line, and a list item or a fence inside a block quote as they are, and say why with
    /// the edge sound; before, each was made "Heading 2" and ended the code, the task or the item.
    /// </summary>
    [Theory]
    [InlineData("- ```\n  code\n  ```\n", 2, "Not on a line of code: nothing changed")]
    [InlineData("```\ncode\n```\n", 0, "Not on a line of code: nothing changed")]
    [InlineData("```\ncode\n```\n", 5, "Not on a line of code: nothing changed")]
    [InlineData("- [ ] task\n", 7, "Not on a task's line: nothing changed")]
    [InlineData("- [x] done\n", 7, "Not on a task's line: nothing changed")]
    [InlineData("> - item\n", 5, "Not on a list item in a quote: nothing changed")]
    [InlineData("> ```\n> code\n> ```\n", 3, "Not on a line of code in a quote: nothing changed")]
    // The second look at 3f36a19a, L1: a quote's lines read as one block, so a quoted fence's inner line is code.
    [InlineData("> ```\n> code line\n> ```\n", 8, "Not on a line of code in a quote: nothing changed")]
    [InlineData("> ```\r\n> code line\r\n> ```\r\n", 9, "Not on a line of code in a quote: nothing changed")]
    [InlineData("> Before\n>\n> ```\n> code line\n>\n> more code\n> ```\n", 33,"Not on a line of code in a quote: nothing changed")]
    // L2: front matter and a comment are named as what they are.
    [InlineData("<!-- a note -->\n", 0, "Not in a comment: nothing changed")]
    [InlineData("<!--\na note\n-->\nText\n", 6, "Not in a comment: nothing changed")]
    [InlineData("---\ntitle: x\n---\nText\n", 5, "Not in the front matter: nothing changed")]
    public void A_heading_command_leaves_code_a_task_and_a_quoted_item_alone(string text, int caret, string said)
    {
        foreach (var change in new[] { MarkdownEdit.Heading(text, caret, 2), MarkdownEdit.HeadingDeeper(text, caret) })
        {
            Assert.Equal(new MarkdownChange(caret, 0, string.Empty, caret, said, Edge: true), change);
        }
    }

    /// <summary>The second look at 3f36a19a, L3: in a quote, "2." under a paragraph continues it (only "1." interrupts a paragraph as an item), so it is no list item there.</summary>
    [Fact]
    public void A_lazy_number_in_a_quote_is_no_item()
    {
        const string text = "> A paragraph\n> 2. continues it\n";
        var change = MarkdownEdit.Heading(text, text.IndexOf("2.", StringComparison.Ordinal), 2);
        Assert.DoesNotContain("list item", change.Said, StringComparison.Ordinal);
        Assert.Equal("Not on a list item in a quote: nothing changed", MarkdownEdit.Heading("> 1. one\n> 2. two\n", 13, 2).Said);
    }

    [Fact]
    public void A_heading_command_still_works_beside_those_lines()
    {
        Assert.Equal(("> > ## de|ep", "Heading 2", false), Run("> > de|ep", Heading(2)));
        Assert.Equal(("1. ## o|ne\n   ```\n   x\n   ```", "Heading 2", false), Run("1. o|ne\n   ```\n   x\n   ```", Heading(2)));
    }

    [Fact]
    public void Deeper_adds_a_number_sign_and_shallower_takes_one()
    {
        Assert.Equal(("# Ti|tle", "Heading 1", false), Run("Ti|tle", Deeper));
        Assert.Equal(("## Ti|tle", "Heading 2", false), Run("# Ti|tle", Deeper));
        Assert.Equal(("# Ti|tle", "Heading 1", false), Run("## Ti|tle", Shallower));
        Assert.Equal(("Ti|tle", "No heading", false), Run("# Ti|tle", Shallower));
    }

    /// <summary>
    /// K3f, L4: on an underlined (setext) heading, its words or its underline, the commands know its level; a level
    /// writes it with number signs, its underline gone, and no level takes the underline away, in one change.
    /// </summary>
    [Fact]
    public void An_underlined_heading_is_known_and_written_with_number_signs()
    {
        Assert.Equal(("Ti|tle\ntext", "No heading", false), Run("Ti|tle\n=====\ntext", Shallower));
        Assert.Equal(("## Ti|tle\ntext", "Heading 2", false), Run("Ti|tle\n=====\ntext", Deeper));
        Assert.Equal(("# Ti|tle\r\ntext", "Heading 1", false), Run("Ti|tle\r\n-----\r\ntext", Shallower));
        Assert.Equal(("### Ti|tle\r\ntext", "Heading 3", false), Run("Ti|tle\r\n---\r\ntext", Deeper));
        // From the underline, the caret at the words' start; two lines of words joined by a space.
        Assert.Equal(("intro\n\n## |One two\nbody", "Heading 2", false), Run("intro\n\nOne\n  two  \n==|=\nbody", Heading(2)));
        Assert.Equal(("# One t|wo", "Heading 1", false), Run("One\n  t|wo\n---", Heading(1)));
        // The same level takes it away; from the underline the caret goes to the end of the words.
        Assert.Equal(("One\ntwo|", "No heading", false), Run("One\ntwo\n--|-", Heading(2)));
    }

    /// <summary>K3g, L3: an underlined heading inside a list item is known, and written with number signs inside the item, its marker kept.</summary>
    [Fact]
    public void An_underlined_heading_in_a_list_item_keeps_the_item()
    {
        Assert.Equal(("- ### Ti|tle\n- next", "Heading 3", false), Run("- Ti|tle\n  ---\n- next", Heading(3)));
        Assert.Equal(("- Ti|tle\n- next", "No heading", false), Run("- Ti|tle\n  ---\n- next", Heading(2)));
        Assert.Equal(("- a\n\n  ## |One two\n- b", "Heading 2", false), Run("- a\n\n  One\n  two\n  ==|=\n- b", Heading(2)));
    }

    /// <summary>
    /// K3h, H1: on a list item's own line the number signs are read and written after the item's marker, and on a
    /// block quote's line after its sign, so that the item stays an item and the quote a quote; until K3h they were put
    /// before the marker ("### - ### Title").
    /// </summary>
    [Fact]
    public void On_a_list_item_or_a_quote_the_heading_goes_after_the_marker()
    {
        Assert.Equal(("- Ti|tle", "No heading", false), Run("- ### Ti|tle", Heading(3)));
        Assert.Equal(("- #### Ti|tle", "Heading 4", false), Run("- ### Ti|tle", Deeper));
        Assert.Equal(("- ## Ti|tle", "Heading 2", false), Run("- ### Ti|tle", Shallower));
        Assert.Equal(("- Ti|tle", "No heading", false), Run("- # Ti|tle", Shallower));
        Assert.Equal(("- ## Ti|tle", "Heading 2", false), Run("- Ti|tle", Heading(2)));
        Assert.Equal(("  1. ## Ti|tle\n  2. b", "Heading 2", false), Run("  1. Ti|tle\n  2. b", Heading(2)));
        Assert.Equal(("> ## Ti|tle", "Heading 2", false), Run("> Ti|tle", Heading(2)));
        Assert.Equal(("> Ti|tle", "No heading", false), Run("> ## Ti|tle", Heading(2)));
        // The look's sequence (seq-1.txt): an underlined heading in an item, then each command on what it became.
        var text = "- Title\n  ---\n- next\n";
        foreach (var (command, said, after) in new[]
        {
            (Heading(3), "Heading 3", "- ### Title\n- next\n"),
            (Heading(3), "No heading", "- Title\n- next\n"),
            (Deeper, "Heading 1", "- # Title\n- next\n"),
            (Shallower, "No heading", "- Title\n- next\n"),
            (Heading(2), "Heading 2", "- ## Title\n- next\n"),
        })
        {
            var (result, heard, edge) = Run(text.Insert(4, "|"), command);
            Assert.Equal((after, said, false), (result.Replace("|", string.Empty), heard, edge));
            text = after;
        }
    }

    /// <summary>K3g, L4: the result is read again; where the heading would not come out as said, nothing changes and the edge sound says why.</summary>
    [Fact]
    public void A_heading_command_that_would_not_come_out_as_said_changes_nothing()
    {
        // Without its underline, A would be underlined by the rule after it.
        Assert.Equal(("|A\n---\n---", "It would still read as a heading: nothing changed", true), Run("|A\n---\n---", Heading(2)));
        // Without its underline, A would join B's heading.
        Assert.Equal(("|A\n===\nB\n===", "It would still read as a heading: nothing changed", true), Run("|A\n===\nB\n===", Heading(1)));
        // A number sign at the end of the words is escaped, so that it stays a word and not the closing marks.
        Assert.Equal(("## |Title \\#", "Heading 2", false), Run("Title #\n==|=", Heading(2)));
        Assert.Equal(("# Issue \\#|", "Heading 1", false), Run("Issue #|", Deeper));
        // A heading of number signs keeps its closing marks when its level changes.
        Assert.Equal(("### Ti|tle ##", "Heading 3", false), Run("## Ti|tle ##", Deeper));
    }

    [Fact]
    public void At_an_end_of_the_levels_nothing_changes_and_the_edge_is_said()
    {
        Assert.Equal(("###### Ti|tle", "Heading 6", true), Run("###### Ti|tle", Deeper));
        Assert.Equal(("Ti|tle", "No heading", true), Run("Ti|tle", Shallower));
    }

    // ---- bold, italic, code ----

    [Theory]
    [InlineData("a wo|rd here", "a **wo|rd** here", "Bold on")]
    [InlineData("a **wo|rd** here", "a wo|rd here", "Bold off")]
    [InlineData("a [two words] here", "a **two words|** here", "Bold on")]
    [InlineData("a **[two words]** here", "a two words| here", "Bold off")]
    [InlineData("a [**two words**] here", "a two words| here", "Bold off")]
    [InlineData("a[ word ]here", "a **word|** here", "Bold on")]
    [InlineData("a | b", "a **|** b", "Bold on")]
    [InlineData("a **|** b", "a | b", "Bold off")]
    [InlineData("a *wo|rd* here", "a ***wo|rd*** here", "Bold on")]
    [InlineData("a ***wo|rd*** here", "a *wo|rd* here", "Bold off")]
    [InlineData("it's| here", "**it's|** here", "Bold on")]
    public void Bold_goes_around_the_selection_or_the_word_and_comes_off_again(string before, string after, string said)
    {
        Assert.Equal((after, said, false), Run(before, MarkdownEdit.Bold));
    }

    [Theory]
    [InlineData("a wo|rd here", "a *wo|rd* here", "Italic on")]
    [InlineData("a *wo|rd* here", "a wo|rd here", "Italic off")]
    [InlineData("a **wo|rd** here", "a ***wo|rd*** here", "Italic on")]
    [InlineData("a ***wo|rd*** here", "a **wo|rd** here", "Italic off")]
    public void Italic_is_one_asterisk_beside_bolds_two(string before, string after, string said)
    {
        Assert.Equal((after, said, false), Run(before, MarkdownEdit.Italic));
    }

    [Theory]
    [InlineData("run dot|net now", "run `dot|net` now", "Code on")]
    [InlineData("run `dot|net` now", "run dot|net now", "Code off")]
    [InlineData("run [dotnet build] now", "run `dotnet build|` now", "Code on")]
    [InlineData("say [the ` sign] here", "say ``the ` sign|`` here", "Code on")]
    public void Code_is_backticks(string before, string after, string said)
    {
        Assert.Equal((after, said, false), Run(before, MarkdownEdit.Code));
    }

    /// <summary>
    /// The caret inside the marks that open or close a word acts on that word. Until 2026-11-27 the marks on both
    /// sides of the caret were taken for a pair around nothing and deleted: "**word**" with the caret after the
    /// first asterisk became "word**".
    /// </summary>
    [Theory]
    [InlineData("*|*word**", "***|word***", "Italic on")]
    [InlineData("**word*|*", "***word|***", "Italic on")]
    [InlineData("a *|**word*** b", "a **|word** b", "Italic off")]
    [InlineData("a *|* b", "a | b", "Italic off")]
    public void Italic_with_the_caret_inside_a_words_marks_acts_on_the_word(string before, string after, string said)
    {
        Assert.Equal((after, said, false), Run(before, MarkdownEdit.Italic));
    }

    [Theory]
    [InlineData("`|`dotnet``", "|dotnet", "Code off")]
    [InlineData("run `dotnet|` now", "run dotnet| now", "Code off")]
    [InlineData("run `|` now", "run | now", "Code off")]
    public void Code_with_the_caret_inside_a_words_marks_acts_on_the_word(string before, string after, string said)
    {
        Assert.Equal((after, said, false), Run(before, MarkdownEdit.Code));
    }

    // ---- list items and block quotes ----

    [Theory]
    [InlineData("mi|lk", "- mi|lk", "List item on")]
    [InlineData("- mi|lk", "mi|lk", "List item off")]
    [InlineData("|", "- |", "List item on")]
    [InlineData("  * mi|lk", "  mi|lk", "List item off")]
    [InlineData("  mi|lk", "  - mi|lk", "List item on")]
    [InlineData("-| milk", "|milk", "List item off")]
    public void A_line_becomes_a_list_item_and_back(string before, string after, string said)
    {
        Assert.Equal((after, said, false), Run(before, MarkdownEdit.ListItem));
    }

    [Fact]
    public void Every_line_of_a_selection_becomes_an_item_but_the_empty_ones()
    {
        Assert.Equal(("- milk\r\n\r\n- eggs\r\n- tea|\r\nlast", "List item on, 3 lines", false),
            Run("mi[lk\r\n\r\n- eggs\r\nte]a\r\nlast", MarkdownEdit.ListItem));
        Assert.Equal(("milk\r\n\r\neggs|\r\nlast", "List item off, 2 lines", false),
            Run("[- milk\r\n\r\n- eggs\r\n]last", MarkdownEdit.ListItem));
    }

    [Theory]
    [InlineData("he sa|id", "> he sa|id", "Block quote on")]
    [InlineData("> he sa|id", "he sa|id", "Block quote off")]
    [InlineData(">he sa|id", "he sa|id", "Block quote off")]
    [InlineData("|", "> |", "Block quote on")]
    public void A_line_becomes_a_block_quote_and_back(string before, string after, string said)
    {
        Assert.Equal((after, said, false), Run(before, MarkdownEdit.BlockQuote));
    }

    [Fact]
    public void A_quote_of_several_lines_stays_one_quote()
    {
        Assert.Equal(("> one\n>\n> two|\nlast", "Block quote on, 2 lines", false), Run("[one\n\ntwo]\nlast", MarkdownEdit.BlockQuote));
        Assert.Equal(("one\n\ntwo|\nlast", "Block quote off, 2 lines", false), Run("[> one\n>\n> two]\nlast", MarkdownEdit.BlockQuote));
    }
}
