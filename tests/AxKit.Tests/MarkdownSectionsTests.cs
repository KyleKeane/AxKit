using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The heading sections of a Markdown text and the places Ctrl+Page Up and Ctrl+Page Down go to (docs/axDown/SPEC.md AD-2.3b, batch K2), and Ctrl+P's paragraphs.</summary>
public sealed class MarkdownSectionsTests
{
    private const string Text = "intro\r\n\r\n# Doc\r\n\r\n## Alpha\r\nalpha\r\n### Deeper\r\ndeep\r\n\r\n## Beta\r\nbeta";

    [Fact]
    public void Ctrl_Page_Up_goes_to_the_sections_heading_and_says_it()
    {
        var place = MarkdownSections.SectionStart(Text, Text.IndexOf("alpha", StringComparison.Ordinal) + 2);
        Assert.NotNull(place);
        Assert.Equal(Text.IndexOf("## Alpha", StringComparison.Ordinal), place.Start);
        Assert.Equal("Alpha, heading level 2", place.Spoken);
        // On the heading's start already: nothing (the edge sound).
        Assert.Null(MarkdownSections.SectionStart(Text, place.Start));
    }

    [Fact]
    public void Ctrl_Page_Down_goes_to_the_end_of_the_sections_last_line_with_text_deeper_headings_included()
    {
        var place = MarkdownSections.SectionEnd(Text, Text.IndexOf("## Alpha", StringComparison.Ordinal));
        Assert.NotNull(place);
        Assert.Equal(Text.IndexOf("deep\r\n", StringComparison.Ordinal) + 4, place.Start);
        Assert.Equal("deep", place.Spoken);
        Assert.Null(MarkdownSections.SectionEnd(Text, place.Start));
        // The last section, without a line break at the end: the text's end.
        Assert.Equal(Text.Length, MarkdownSections.SectionEnd(Text, Text.IndexOf("## Beta", StringComparison.Ordinal))!.Start);
    }

    [Fact]
    public void Before_the_first_heading_the_section_is_the_text_before_it()
    {
        Assert.Equal(5, MarkdownSections.SectionEnd(Text, 0)!.Start);
        Assert.Equal(0, MarkdownSections.SectionStart(Text, 3)!.Start);
    }

    [Fact]
    public void A_number_sign_in_a_fenced_block_starts_no_section()
    {
        var text = "## One\n```\n# not\n```\nend";
        Assert.Equal(text.Length, MarkdownSections.SectionEnd(text, 0)!.Start);
        Assert.Equal(0, MarkdownSections.SectionStart(text, text.IndexOf("# not", StringComparison.Ordinal))!.Start);
    }

    [Fact]
    public void Ctrl_P_goes_by_paragraph_and_says_the_first_line()
    {
        var text = "one\r\nstill one\r\n\r\ntwo\r\n\r\nthree";
        var next = MarkdownOutline.NextParagraph(text, 0);
        Assert.Equal(text.IndexOf("two", StringComparison.Ordinal), next!.Start);
        Assert.Equal("two", next.Spoken);
        Assert.Null(MarkdownOutline.NextParagraph(text, text.IndexOf("three", StringComparison.Ordinal)));
        Assert.Equal(text.IndexOf("two", StringComparison.Ordinal), MarkdownOutline.PreviousParagraph(text, text.IndexOf("three", StringComparison.Ordinal))!.Start);
        Assert.Null(MarkdownOutline.PreviousParagraph(text, 0));
        Assert.Equal("paragraph", MarkdownOutline.Name(ElementKind.Paragraph));
    }

    // ---- the second look at K2 (2026-12-01): only real headings are section edges (M5) ----

    private static string Apply(string text, MarkdownChange change) =>
        text[..change.Start] + change.Text + text[(change.Start + change.Length)..];

    [Fact]
    public void A_number_sign_in_the_front_matter_is_no_heading()
    {
        // The reviewer's probe: "# yaml comment" was taken as a heading, and Real moved above it, into the front matter.
        var text = "---\n# yaml comment\ntitle: x\n---\n\n# Real\ntext";
        Assert.Equal(["Real"], MarkdownOutline.Headings(text).Select(heading => heading.Text));
        var change = MarkdownMove.Section(text, text.IndexOf("text", StringComparison.Ordinal), -1);
        Assert.True(change.Edge);
        Assert.Equal("The first of its level here: nothing moved", change.Said);
        // A text that only starts with a thematic break and never closes it has no front matter.
        Assert.Single(MarkdownOutline.Headings("---\n# Heading"));
    }

    [Fact]
    public void A_comment_opened_by_its_own_closing_marks_ends_on_its_line()
    {
        // The last look at K2, L2: "<!-->" and "<!--->" are a whole comment; the heading after them is a heading.
        Assert.Equal(["B"], MarkdownOutline.Headings("<!-->\n# B").Select(heading => heading.Text));
        Assert.Equal(["B"], MarkdownOutline.Headings("<!--->\n# B").Select(heading => heading.Text));
    }

    [Fact]
    public void A_blank_line_after_the_opening_rule_is_no_front_matter()
    {
        // The last look at K2, L3, Pandoc's rule: "---" and a blank line start the text with a rule, and "# A" is a heading.
        Assert.Equal(["A"], MarkdownOutline.Headings("---\n\n# A\n---\ntext").Select(heading => heading.Text));
    }

    [Fact]
    public void A_number_sign_inside_an_HTML_comment_is_no_heading()
    {
        var text = "# A\na\n<!--\n# Hidden\nh\n-->\n# C\nc";
        Assert.Equal(["A", "C"], MarkdownOutline.Headings(text).Select(heading => heading.Text));
        var change = MarkdownMove.Section(text, text.IndexOf("\nc", StringComparison.Ordinal) + 1, -1);
        Assert.Equal("Moved above the heading A", change.Said);
        Assert.Equal("# C\nc\n# A\na\n<!--\n# Hidden\nh\n-->", Apply(text, change));
        // A comment on one line hides that line alone.
        Assert.Equal(["B"], MarkdownOutline.Headings("<!-- # x -->\n# B").Select(heading => heading.Text));
    }

    [Fact]
    public void An_indented_number_sign_line_under_a_list_item_is_no_heading()
    {
        var text = "# A\n- item\n  # Sub\n  more\n\n# B\nb";
        Assert.Equal(["A", "B"], MarkdownOutline.Headings(text).Select(heading => heading.Text));
        var change = MarkdownMove.Section(text, text.Length - 1, -1);
        Assert.Equal("Moved above the heading A", change.Said);
        Assert.Equal("# B\nb\n\n# A\n- item\n  # Sub\n  more", Apply(text, change));
        // Outside a list an indented one is a heading still, and so is one indented less than the item's words.
        Assert.Equal(2, MarkdownOutline.Headings("para\n\n  # Two\n- item\n # Three").Count);
    }

    [Fact]
    public void A_setext_heading_is_a_section_edge_and_has_the_heading_sound()
    {
        // K3e, L1 (until then L4 of the second look at K2 left them out): a line underlined with = is a heading of level
        // 1, with - of level 2, for the sections, Ctrl+Page and the heading sound, which its words' line plays.
        var text = "# H\n\nTitle\n=====\nbody\n\nSub\n---";
        Assert.Equal([(1, "H"), (1, "Title"), (2, "Sub")], MarkdownOutline.Headings(text).Select(heading => (heading.Level, heading.Text)));
        var title = text.IndexOf("Title", StringComparison.Ordinal);
        Assert.Equal(title, MarkdownSections.SectionStart(text, text.IndexOf("body", StringComparison.Ordinal))!.Start);
        Assert.Equal("Title, heading level 1", MarkdownSections.SectionStart(text, text.IndexOf("body", StringComparison.Ordinal))!.Spoken);
        Assert.Equal(title, MarkdownOutline.HeadingLineAt(text, title + 2));
        Assert.Equal(-1, MarkdownOutline.HeadingLineAt(text, text.IndexOf("====", StringComparison.Ordinal)));
        // A heading of two lines plays it on its first line, which its jump lands on.
        var two = "Two\nlines\n---\n";
        Assert.Equal(0, MarkdownOutline.HeadingLineAt(two, 1));
        Assert.Equal(-1, MarkdownOutline.HeadingLineAt(two, 5));
        // Ctrl+Page Down in a section of the heading alone ends at its underline, said by the heading.
        var alone = "Sub\n---\n\n# Next";
        Assert.Equal("Sub, heading level 2", MarkdownSections.SectionEnd(alone, 0)!.Spoken);
    }

    [Fact]
    public void Ctrl_Page_Down_from_a_blank_line_after_the_sections_text_never_goes_back()
    {
        // L5: the caret in the gap after A's text; the end of A is behind it, so the edge sound alone.
        var text = "## A\na\n\n\n## B\nb\n";
        Assert.Null(MarkdownSections.SectionEnd(text, 8));
    }

    [Fact]
    public void A_Markdown_document_is_known_by_its_file_kind()
    {
        // M3: the heading keys mean the heading in these files alone; a .txt keeps the paragraph keys.
        Assert.True(MarkdownOutline.IsMarkdownFile(@"C:\notes\README.md"));
        Assert.True(MarkdownOutline.IsMarkdownFile("x.MARKDOWN"));
        Assert.False(MarkdownOutline.IsMarkdownFile("notes.txt"));
        Assert.False(MarkdownOutline.IsMarkdownFile("app.log"));
        Assert.Contains(".md", Dispatch.Apps.Single(app => app.Verb == Dispatch.AxDown).OpenWith);
    }
}
