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

    /// <summary>The check on a text before, read here as a move reads it.</summary>
    private static string? Refusal(string before, string after, IReadOnlyList<int> order, int first, int last, MovedItem? item = null) =>
        MarkdownMoveCheck.Refusal(MarkdownBlocks.Read(before), after, order, first, last, item);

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
        Assert.Null(Refusal(before, after, [0, 1], 0, -1, new MovedItem(1, 2, 0, 2)));
        // Two plain lines swapped, the moved one its own.
        Assert.Null(Refusal("one\ntwo", "two\none", [1, 0], 0, 0));
    }

    [Fact]
    public void Each_change_of_a_lines_reading_is_named()
    {
        // An item that would read as the words above it, a line that would underline a heading, a line that would
        // read as code, one hidden in a comment: each with its line's number in the text as it is.
        Assert.Equal("Line 3 would read as the words above it", Refusal("para\n\n2. two", "\npara\n2. two", [1, 0, 2], 1, 1));
        Assert.Equal("Line 1 would underline the words above it as a heading", Refusal("---\n\npara", "para\n---\n", [2, 0, 1], 2, 2));
        Assert.Equal("Line 4 would read as code", Refusal("```\ncode\n```\nx", "```\ncode\nx\n```", [0, 1, 3, 2], 2, 2));
        Assert.Equal("Line 1 would be hidden in a comment", Refusal("a\n<!--\nb\n-->", "<!--\na\nb\n-->", [1, 0, 2, 3], 1, 1));
    }

    [Fact]
    public void A_heading_that_would_change_or_appear_is_named()
    {
        // L3: "more" joined to the underlined Title.
        Assert.Equal($"The heading Title would change{Remedy}", Refusal("Title\n=====\ntext\n# B\nmore", "# B\nmore\nTitle\n=====\ntext", [3, 4, 0, 1, 2], 0, -1));
        // A heading of number signs moved as the line's own stays the line's own: no refusal for it.
        Assert.Null(Refusal("# A\ntext", "text\n# A", [1, 0], 0, 0));
    }

    [Fact]
    public void The_moved_item_is_an_item_at_its_level_under_its_parent_with_its_lines()
    {
        Assert.Equal("It would read as the words above it", Refusal("1. A\n2.", "1. A\n   2.", [0, 1], 0, -1, new MovedItem(1, 2, 0, 2)));
        Assert.Equal("It would read at level 2", Refusal("- a\n- b", "- a\n  - b", [0, 1], 0, -1, new MovedItem(1, 2, 0, 3)));
        Assert.Equal("It would go under another item", Refusal("- a\n- b", "- a\n  - b", [0, 1], 0, -1, new MovedItem(1, 2, -1, 2)));
        // A line under the item that would leave it: c, b's child, would be b's sibling if b moved alone.
        Assert.Equal("Line 3 would no longer be under it", Refusal("- a\n- b\n  - c", "- a\n  - b\n  - c", [0, 1, 2], 0, -1, new MovedItem(1, 3, 0, 2)));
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
        Refused(MarkdownMove.Section(sections, sections.IndexOf("# B", StringComparison.Ordinal), -1), $"The heading Title would change{Remedy}: nothing moved");
        var edge = "# A\npara\n\n    code\nTitle\n=====";
        Refused(MarkdownMove.LineToEdge(edge, edge.IndexOf("para", StringComparison.Ordinal), 0, toEnd: true), $"The heading Title would change{Remedy}: nothing moved");
        // Alt+Up on the underline of a heading after a paragraph's line would join that line to it.
        var line = "intro\n\nTitle\n=====\nbody";
        Refused(MarkdownMove.LineUp(line, line.IndexOf("====", StringComparison.Ordinal), 0), "Line 1 would read as a heading: nothing moved");
        // Alt+Down on the blank line before it, the same.
        Refused(MarkdownMove.LineDown(line, "intro\n".Length, 0), $"The heading Title would change{Remedy}: nothing moved");
    }

    // ---- the second look at ec4195b7 (K3g) ----

    private const string Remedy = "; written with number signs it would not";

    [Fact]
    public void M1_A_move_on_a_long_text_reads_it_once()
    {
        // A generated text of 3,000 lines as long as a specification's: sections, items, code. The moves read the text
        // before once and the text after once (about three readings' time in all here, measured on 2026-12-01); the six
        // readings before K3g took nine and a half; a return to them shows as a move over five readings' time.
        const string Words = "words that run on for a while, as the lines of a specification do, with more words after them";
        var text = new System.Text.StringBuilder();
        for (var i = 0; i < 334; i++)
        {
            text.Append($"## Section {i}\n\nWords of section {i}, {Words}.\n- an item, {Words}\n  - a child, {Words}\n\n    code {i}, {Words}\n\nMore words, {Words}.\n");
        }

        var big = text.ToString();
        var caret = big.IndexOf("More words,", big.IndexOf("code 150,", StringComparison.Ordinal), StringComparison.Ordinal);
        MarkdownMove.LineUp(big, caret, 0);
        MarkdownBlocks.Read(big);
        var moves = new List<double>();
        var reads = new List<double>();
        for (var run = 0; run < 9; run++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Assert.False(MarkdownMove.LineUp(big, caret, 0).Edge);
            moves.Add(watch.Elapsed.TotalMilliseconds);
            watch.Restart();
            MarkdownBlocks.Read(big);
            reads.Add(watch.Elapsed.TotalMilliseconds);
        }

        moves.Sort();
        reads.Sort();
        Assert.True(moves[4] < 200, $"A move on 3,000 lines took {moves[4]:F1} ms");
        Assert.True(moves[4] < 5 * reads[4],$"A move took {moves[4]:F1} ms, one reading {reads[4]:F1} ms");
    }

    [Fact]
    public void M2_Blank_lines_after_indented_code_are_not_code()
    {
        var read = MarkdownBlocks.Read("    one\n\n    two\n\n\nwords");
        Assert.Equal(LineCode.Indented, read[1].Code);
        Assert.Equal(LineCode.None, read[3].Code);
        Assert.Equal(-1, read[3].CodeStart);
        Assert.Equal(LineCode.None, read[4].Code);
        // At the text's end, and in an item, the same.
        Assert.Equal(LineCode.None, MarkdownBlocks.Read("    code\n")[1].Code);
        Assert.Equal(LineCode.None, MarkdownBlocks.Read("- a\n\n      code\n\n- b")[3].Code);
    }

    /// <summary>The shape of docs/axDown/tutorial.md, section 7: a fence, a tilde fence and indented code at the end.</summary>
    private const string Tutorial = "# Tutorial\n\n## 6. Tables\n\n| a | b |\n\n## 7. Code\n\nInline `x`.\n\n```csharp\n# not a heading\n```\n\n~~~\nTildes.\n~~~\n\n    Indented code.\n\n## 8. Rules\n\n---\n\n## 9. End\n\nLast.\n";

    [Fact]
    public void M2_Section_seven_of_the_tutorial_moves_every_way()
    {
        var caret = Tutorial.IndexOf("## 7.", StringComparison.Ordinal);
        foreach (var change in new[] { MarkdownMove.Section(Tutorial, caret, -1), MarkdownMove.Section(Tutorial, caret, 1), MarkdownMove.SectionToEdge(Tutorial, caret, toEnd: false), MarkdownMove.SectionToEdge(Tutorial, caret, toEnd: true) })
        {
            Assert.False(change.Edge, change.Said);
        }

        // Section 8 moved above it: its blank lines after the indented code stay blank lines.
        var eight = Tutorial.IndexOf("## 8.", StringComparison.Ordinal);
        Assert.False(MarkdownMove.Section(Tutorial, eight, -1).Edge);
    }

    [Fact]
    public void M2_A_continuation_line_moved_below_a_rule_names_no_blank_line()
    {
        // docs/axChat/local-system-sources.md line 358: a continuation line of a nested item moved to its section's
        // bottom, below a thematic break, reads as code there (a line move's own line may), and the blank line after it
        // is no code.
        var text = "## 4. Agents\n\n- **Telemetry**:\n  - No telemetry\n    `OTEL` is set.\n  - Sharing\n    `OPENCODE_DISABLE_CLAUDE_CODE`.\n- **Verdict**: later.\n\n---\n\n## 5. Tools\n";
        var change = MarkdownMove.LineToEdge(text, text.IndexOf("    `OPENCODE", StringComparison.Ordinal), 0, toEnd: true);
        Assert.False(change.Edge, change.Said);
        Assert.Equal("Moved to the bottom of the section 4. Agents", change.Said);
    }

    [Fact]
    public void M2_A_blank_line_is_named_only_when_it_enters_or_leaves_a_fence()
    {
        // A blank line that was code of an indented block and is none after: no refusal.
        Assert.Null(Refusal("    a\n\n    b\nwords", "    a\nwords\n\n    b", [0, 3, 1, 2], 3, 3));
        // A blank line that goes into a fence: named.
        Assert.Equal("Line 1 would read as code", Refusal("\n```\nx\n```", "```\n\nx\n```", [1, 0, 2, 3], 1, 1));
    }

    [Fact]
    public void L1_A_front_matter_line_is_named_as_the_front_matter()
    {
        var text = "---\nname: x\n---\n\nwords";
        Refused(MarkdownMove.LineDown(text, 0, 0), "Line 2 would no longer be in the front matter: nothing moved");
        // "a" moved to the end makes the text start with "---": the lines that follow are the front matter.
        Assert.Equal("Line 2 would be hidden in the front matter", Refusal("a\n---\nb\n---", "---\nb\n---\na", [1, 2, 3, 0], 0, 0));
    }

    [Fact]
    public void L2_The_lines_after_a_moved_item_keep_their_items()
    {
        // Ten's words below a blank line would go into item nine when ten goes under it.
        var ten = "9. a\n10. b\n\n   text under ten";
        Refused(MarkdownMove.ListDepth(ten, LineStart(ten, 1), deeper: true), "Line 4 would go under another item: nothing changed");
        // The rule after "1) paren" would go into item c.
        var rule = "* c\n1) paren\n  ---";
        Refused(MarkdownMove.ListDepth(rule, LineStart(rule, 1), deeper: true), "Line 3 would go under another item: nothing changed");
        // Shallower, a's paragraph after b comes under b, moved to b's words, which are a column further from b's marker
        // than a's from a's (K3h, M; until K3h it would have left the list and the move was refused).
        var para = "- a\n  1. b\n\n  para of a";
        Assert.Equal("- a\n1. b\n\n   para of a", Apply(para, MarkdownMove.ListDepth(para, LineStart(para, 1), deeper: false)));
        // The siblings after it come under it, as the move says.
        var siblings = "- a\n  - b\n  - c";
        Assert.Equal("- a\n- b\n  - c", Apply(siblings, MarkdownMove.ListDepth(siblings, LineStart(siblings, 1), deeper: false)));
    }

    [Fact]
    public void L5_A_line_passes_an_underlined_heading_with_the_blank_line_above_it()
    {
        // The look's README case: Alt+Up on "More." and Alt+Down on "Run it." pass the heading Usage with its blank line.
        var text = "About it.\n\nInstall\n-------\nRun it.\n\nUsage\n-----\nMore.";
        var up = MarkdownMove.LineUp(text, text.IndexOf("More.", StringComparison.Ordinal), 0);
        Assert.Equal("About it.\n\nInstall\n-------\nRun it.\nMore.\n\nUsage\n-----", Apply(text, up));
        Assert.Equal("Moved above line 8", up.Said);
        var down = MarkdownMove.LineDown(text, text.IndexOf("Run it.", StringComparison.Ordinal), 0);
        Assert.Equal("About it.\n\nInstall\n-------\n\nUsage\n-----\nRun it.\nMore.", Apply(text, down));
        Assert.Equal("Moved below line 7", down.Said);
        // With no blank line above it, the reason names the remedy.
        var tight = "# A\nTitle\n=====\nmore";
        Refused(MarkdownMove.LineUp(tight, tight.IndexOf("more", StringComparison.Ordinal), 0), $"The heading Title would change{Remedy}: nothing moved");
    }

    [Fact]
    public void L7_A_heading_with_no_words_is_named_an_empty_heading()
    {
        Assert.Equal("an empty heading", MarkdownMoveCheck.HeadingName(string.Empty));
        Assert.Equal("the heading Results", MarkdownMoveCheck.HeadingName("Results"));
        var text = "## A\na\n##\nb";
        Assert.Equal("Moved below an empty heading", MarkdownMove.Section(text, 0, 1).Said);
    }
}
