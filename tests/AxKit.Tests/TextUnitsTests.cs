using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The logical line and the paragraph of a text field (docs/axKit/SPEC.md AX-8.19), and where each key of them goes.</summary>
public class TextUnitsTests
{
    // Lines: "one" at 0, "" at 5, "two" at 7, "three" at 12, "" at 19, "  " at 21 (spaces only), "four" at 25; the
    // text ends at 29. Paragraphs: "one" (0 to 3), "two" and "three" (7 to 17), "four" (25 to 29).
    private const string Text = "one\r\n\r\ntwo\r\nthree\r\n\r\n  \r\nfour";

    [Fact]
    public void Ctrl_Down_goes_to_the_next_logical_line_then_to_the_end()
    {
        Assert.Equal(5, TextUnits.NextLine(Text, 0));
        Assert.Equal(5, TextUnits.NextLine(Text, 2));
        Assert.Equal(7, TextUnits.NextLine(Text, 5));
        Assert.Equal(25, TextUnits.NextLine(Text, 22));
        Assert.Equal(29, TextUnits.NextLine(Text, 25));
        Assert.Equal(29, TextUnits.NextLine(Text, 29));
    }

    [Fact]
    public void Ctrl_Up_goes_to_the_lines_start_then_to_the_line_before_then_stays_at_the_top()
    {
        Assert.Equal(12, TextUnits.PreviousLine(Text, 15));
        Assert.Equal(7, TextUnits.PreviousLine(Text, 12));
        Assert.Equal(5, TextUnits.PreviousLine(Text, 7));
        Assert.Equal(0, TextUnits.PreviousLine(Text, 2));
        Assert.Equal(0, TextUnits.PreviousLine(Text, 0));
    }

    [Fact]
    public void A_line_of_spaces_is_blank_and_parts_paragraphs()
    {
        Assert.True(TextUnits.IsBlank(Text, 5));
        Assert.True(TextUnits.IsBlank(Text, 21));
        Assert.False(TextUnits.IsBlank(Text, 7));
        Assert.True(TextUnits.HasBlankLineBetween(Text));
        Assert.Equal((7, 17), TextUnits.Paragraph(Text, 14));
        Assert.Equal((25, 29), TextUnits.Paragraph(Text, 29));
        Assert.Null(TextUnits.Paragraph(Text, 22));
    }

    [Fact]
    public void Ctrl_Shift_Down_goes_to_the_next_paragraph_then_to_the_end()
    {
        Assert.Equal(7, TextUnits.NextParagraph(Text, 0));
        Assert.Equal(7, TextUnits.NextParagraph(Text, 5));
        Assert.Equal(25, TextUnits.NextParagraph(Text, 7));
        Assert.Equal(25, TextUnits.NextParagraph(Text, 14));
        Assert.Equal(25, TextUnits.NextParagraph(Text, 22));
        Assert.Equal(29, TextUnits.NextParagraph(Text, 25));
        Assert.Equal(29, TextUnits.NextParagraph(Text, 29));
    }

    [Fact]
    public void Ctrl_Shift_Up_goes_to_the_paragraphs_start_then_to_the_one_before()
    {
        Assert.Equal(25, TextUnits.PreviousParagraph(Text, 29));
        Assert.Equal(7, TextUnits.PreviousParagraph(Text, 25));
        Assert.Equal(7, TextUnits.PreviousParagraph(Text, 22));
        Assert.Equal(7, TextUnits.PreviousParagraph(Text, 14));
        Assert.Equal(0, TextUnits.PreviousParagraph(Text, 7));
        Assert.Equal(0, TextUnits.PreviousParagraph(Text, 0));
    }

    [Fact]
    public void Ctrl_Page_Up_and_Down_go_to_the_paragraphs_start_and_end()
    {
        Assert.Equal(7, TextUnits.ParagraphStart(Text, 14));
        Assert.Equal(17, TextUnits.ParagraphEnd(Text, 9));
        // From a blank line: the paragraph above for its start, the one below for its end.
        Assert.Equal(7, TextUnits.ParagraphStart(Text, 22));
        Assert.Equal(29, TextUnits.ParagraphEnd(Text, 22));
        const string leading = "\r\nfirst";
        Assert.Null(TextUnits.ParagraphStart(leading, 0));
        Assert.Equal(7, TextUnits.ParagraphEnd(leading, 0));
        Assert.Null(TextUnits.ParagraphEnd("text\r\n", 6));
    }

    [Fact]
    public void Without_a_blank_line_between_lines_with_text_each_line_is_a_paragraph()
    {
        const string plain = "a\r\nb\r\nc\r\n";
        Assert.False(TextUnits.HasBlankLineBetween(plain));
        Assert.Equal(3, TextUnits.NextParagraph(plain, 0));
        Assert.Equal(6, TextUnits.NextParagraph(plain, 3));
        Assert.Equal(3, TextUnits.PreviousParagraph(plain, 6));
        Assert.Equal((3, 4), TextUnits.Paragraph(plain, 3));
        // Blank lines before the first text and after the last part nothing.
        Assert.False(TextUnits.HasBlankLineBetween("\r\n\r\na\r\nb\r\n\r\n"));
    }

    [Fact]
    public void A_lone_line_feed_ends_a_line_as_CRLF_does()
    {
        const string lf = "one\n\ntwo\nthree";
        Assert.Equal(4, TextUnits.NextLine(lf, 0));
        Assert.Equal(3, TextUnits.LineEnd(lf, 0));
        Assert.Equal(5, TextUnits.NextParagraph(lf, 0));
        Assert.Equal((5, 14), TextUnits.Paragraph(lf, 10));
    }

    [Fact]
    public void A_field_of_one_line_and_an_empty_field()
    {
        Assert.Equal(5, TextUnits.NextLine("hello", 0));
        Assert.Equal(0, TextUnits.PreviousLine("hello", 5));
        Assert.Equal(5, TextUnits.NextParagraph("hello", 2));
        Assert.Equal(0, TextUnits.PreviousParagraph("hello", 2));
        Assert.Equal((0, 5), TextUnits.Paragraph("hello", 3));
        Assert.Equal(0, TextUnits.NextLine(string.Empty, 0));
        Assert.Equal(0, TextUnits.NextParagraph(string.Empty, 0));
        Assert.Equal(0, TextUnits.PreviousParagraph(string.Empty, 0));
        Assert.Null(TextUnits.Paragraph(string.Empty, 0));
    }

    [Fact]
    public void Places_outside_the_text_are_clamped()
    {
        Assert.Equal(5, TextUnits.NextLine(Text, -5));
        Assert.Equal(29, TextUnits.NextParagraph(Text, 99));
        Assert.Equal(25, TextUnits.PreviousParagraph(Text, 99));
        Assert.Equal(0, TextUnits.PreviousLine(Text, -5));
    }

    [Fact]
    public void Alt_Enter_puts_a_line_break_after_the_paragraph()
    {
        // From the first line of a paragraph of two: after its second line, before the blank line.
        Assert.Equal(new TextUnits.NewLinePlace(4, true), TextUnits.NewLine("a\r\nb\r\n\r\nc", 0, atEnd: false));
        // The last paragraph: after its last line.
        Assert.Equal(new TextUnits.NewLinePlace(29, true), TextUnits.NewLine(Text, 26, atEnd: false));
        // A blank line after the paragraph with text after it stays between them: a line is added.
        Assert.Equal(new TextUnits.NewLinePlace(3, true), TextUnits.NewLine("one\r\n\r\ntwo", 1, atEnd: false));
    }

    [Fact]
    public void Alt_Enter_goes_to_an_empty_line_that_is_ready_and_adds_none()
    {
        // On a blank line: to its end.
        Assert.Equal(new TextUnits.NewLinePlace(23, false), TextUnits.NewLine(Text, 21, atEnd: false));
        // The blank line after the paragraph is the field's last.
        Assert.Equal(new TextUnits.NewLinePlace(6, false), TextUnits.NewLine("text\r\n", 2, atEnd: false));
        // The blank line after the paragraph is followed by another blank line ("two" and "three" in the text).
        Assert.Equal(new TextUnits.NewLinePlace(6, false), TextUnits.NewLine("text\r\n\r\n\r\nnext", 2, atEnd: false));
        Assert.Equal(new TextUnits.NewLinePlace(19, false), TextUnits.NewLine(Text, 8, atEnd: false));
        // An empty field.
        Assert.Equal(new TextUnits.NewLinePlace(0, false), TextUnits.NewLine(string.Empty, 0, atEnd: false));
    }

    [Fact]
    public void Alt_Shift_Enter_adds_a_line_at_the_end_unless_the_last_is_blank()
    {
        Assert.Equal(new TextUnits.NewLinePlace(29, true), TextUnits.NewLine(Text, 0, atEnd: true));
        Assert.Equal(new TextUnits.NewLinePlace(6, false), TextUnits.NewLine("text\r\n", 0, atEnd: true));
        Assert.Equal(new TextUnits.NewLinePlace(8, false), TextUnits.NewLine("text\r\n  ", 0, atEnd: true));
        Assert.Equal(new TextUnits.NewLinePlace(0, false), TextUnits.NewLine(string.Empty, 0, atEnd: true));
    }

    [Fact]
    public void The_words_said()
    {
        Assert.Equal("New line 8", TextUnits.NewLineWords(inserted: true, 8, atEnd: false));
        Assert.Equal("Empty line 3 at the end", TextUnits.NewLineWords(inserted: false, 3, atEnd: true));
        Assert.Equal("two", TextUnits.LineWords(Text, 9));
        Assert.Equal("Blank", TextUnits.LineWords(Text, 22));
    }
}
