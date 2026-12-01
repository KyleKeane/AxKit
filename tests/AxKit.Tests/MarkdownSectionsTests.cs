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
}
