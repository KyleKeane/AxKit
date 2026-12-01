namespace AxKit.Core;

/// <summary>
/// The two units of a text field, written once (docs/axKit/SPEC.md AX-8.19, the maintainer's rules of 2026-11-30):
/// the logical line, everything between two line breaks however many rows word wrap shows it on, and the
/// paragraph, a run of lines with text up to a blank line, where a blank line is empty or holds only spaces;
/// in a field with no blank line between two lines with text, each line is a paragraph of its own. A line break is
/// <c>\r\n</c>, as the edit control holds it, or a lone <c>\n</c>; a last line without one is a line. The control
/// itself breaks only at <c>\r\n</c> and shows a lone <c>\n</c> on the same row (probed 2026-11-30, the second look at
/// K1, L5): the bundle's texts reach a field with <c>\r\n</c>, and a lone <c>\n</c> pasted in is the one place where two
/// lines here are one row there. A lone <c>\r</c> is no break for either. Offsets are
/// character indexes, the caret's included; the text's length is the place after its last character. Pure and
/// tested (<c>TextUnitsTests</c>); <c>AxKit.Forms/EditKeys</c> puts the caret where these say.
/// </summary>
public static class TextUnits
{
    /// <summary>The start of the line the place is in: the place after the last line break before it, or 0.</summary>
    public static int LineStart(string text, int at)
    {
        at = Math.Clamp(at, 0, text.Length);
        return at == 0 ? 0 : text.LastIndexOf('\n', at - 1) + 1;
    }

    /// <summary>The end of the line the place is in, before its line break: where End puts the caret.</summary>
    public static int LineEnd(string text, int at)
    {
        var found = text.IndexOf('\n', Math.Clamp(at, 0, text.Length));
        if (found < 0)
        {
            return text.Length;
        }

        return found > 0 && text[found - 1] == '\r' ? found - 1 : found;
    }

    /// <summary>Ctrl+Down: the start of the next logical line, or the end of the text on its last line.</summary>
    public static int NextLine(string text, int caret)
    {
        var next = NextLineStart(text, LineStart(text, caret));
        return next < 0 ? text.Length : next;
    }

    /// <summary>Ctrl+Up: the start of the caret's own line when the caret is past it, else the start of the line before; 0 on the first.</summary>
    public static int PreviousLine(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var start = LineStart(text, caret);
        return start < caret || start == 0 ? start : LineStart(text, start - 1);
    }

    /// <summary>Whether the line that starts at <paramref name="lineStart"/> is blank: empty, or only white space as <c>char.IsWhiteSpace</c> counts it (spaces, tabs, a no-break space; L9).</summary>
    public static bool IsBlank(string text, int lineStart)
    {
        var end = LineEnd(text, lineStart);
        for (var i = lineStart; i < end; i++)
        {
            if (!char.IsWhiteSpace(text[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Whether the text's paragraphs are runs of lines: a blank line stands between two lines with text somewhere.
    /// Blank lines before the first text or after the last part nothing, so that a field ended with Enter keeps its
    /// lines as paragraphs.
    /// </summary>
    public static bool HasBlankLineBetween(string text)
    {
        var seenText = false;
        var blankAfterText = false;
        for (var start = 0; start >= 0; start = NextLineStart(text, start))
        {
            if (IsBlank(text, start))
            {
                blankAfterText |= seenText;
            }
            else if (blankAfterText)
            {
                return true;
            }
            else
            {
                seenText = true;
            }
        }

        return false;
    }

    /// <summary>Ctrl+Shift+Down: the start of the next paragraph after the caret's line, or the end of the text when there is none.</summary>
    public static int NextParagraph(string text, int caret)
    {
        var runs = HasBlankLineBetween(text);
        for (var start = NextLineStart(text, LineStart(text, caret)); start >= 0; start = NextLineStart(text, start))
        {
            if (StartsParagraph(text, start, runs))
            {
                return start;
            }
        }

        return text.Length;
    }

    /// <summary>
    /// Ctrl+Shift+Up: the start of the paragraph the caret is in when the caret is past it, else the start of the one
    /// before (from a blank line, the paragraph above it); 0 when there is none.
    /// </summary>
    public static int PreviousParagraph(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var runs = HasBlankLineBetween(text);
        for (var start = LineStart(text, caret); ; start = LineStart(text, start - 1))
        {
            if (start < caret && StartsParagraph(text, start, runs))
            {
                return start;
            }

            if (start == 0)
            {
                return 0;
            }
        }
    }

    /// <summary>
    /// The paragraph the caret is in: the start of its first line and the end of its last, before the line break;
    /// null on a blank line, which is in no paragraph.
    /// </summary>
    public static (int Start, int End)? Paragraph(string text, int caret)
    {
        var line = LineStart(text, caret);
        if (IsBlank(text, line))
        {
            return null;
        }

        var runs = HasBlankLineBetween(text);
        var start = line;
        while (runs && start > 0 && !IsBlank(text, LineStart(text, start - 1)))
        {
            start = LineStart(text, start - 1);
        }

        var last = line;
        while (runs && NextLineStart(text, last) is var next && next >= 0 && !IsBlank(text, next))
        {
            last = next;
        }

        return (start, LineEnd(text, last));
    }

    /// <summary>
    /// Ctrl+Page Up: the start of the paragraph the caret is in; on a blank line, the start of the paragraph before
    /// it. Null when there is none (a blank line with no text above it).
    /// </summary>
    public static int? ParagraphStart(string text, int caret)
    {
        if (Paragraph(text, caret) is { } paragraph)
        {
            return paragraph.Start;
        }

        var line = LineStart(text, caret);
        return line > 0 && Above(text, line) is { } above ? Paragraph(text, above)!.Value.Start : null;
    }

    /// <summary>
    /// Ctrl+Page Down: the end of the paragraph the caret is in, at the end of its last line; on a blank line, the end
    /// of the paragraph after it. Null when there is none (a blank line with no text below it).
    /// </summary>
    public static int? ParagraphEnd(string text, int caret)
    {
        if (Paragraph(text, caret) is { } paragraph)
        {
            return paragraph.End;
        }

        return Below(text, LineStart(text, caret)) is { } below ? Paragraph(text, below)!.Value.End : null;
    }

    /// <summary>Where Alt+Enter or Alt+Shift+Enter puts the caret, and whether a line break goes in there first.</summary>
    public readonly record struct NewLinePlace(int Caret, bool Insert);

    /// <summary>
    /// Alt+Enter (<paramref name="atEnd"/> false): a new line after the paragraph the caret is in, the caret at the end
    /// of its last line and a line break put in there. Nothing is put in where an empty line is ready to type on: on a
    /// blank line the caret goes to its end; after the paragraph, a blank line that is the field's last line or is
    /// followed by another blank line takes the caret (a line added there would only leave one more blank line).
    /// Alt+Shift+Enter (<paramref name="atEnd"/> true): the same at the end of the field: a line break after the last
    /// line, or the caret to the end when the last line is blank already.
    /// </summary>
    public static NewLinePlace NewLine(string text, int caret, bool atEnd)
    {
        if (atEnd)
        {
            return new(text.Length, !IsBlank(text, LineStart(text, text.Length)));
        }

        var line = LineStart(text, caret);
        if (Paragraph(text, caret) is not { } paragraph)
        {
            return new(LineEnd(text, line), false);
        }

        var after = NextLineStart(text, paragraph.End);
        if (after >= 0 && IsBlank(text, after))
        {
            var following = NextLineStart(text, after);
            if (following < 0 || IsBlank(text, following))
            {
                return new(LineEnd(text, after), false);
            }
        }

        return new(paragraph.End, true);
    }

    /// <summary>
    /// What Alt+Enter and Alt+Shift+Enter say, one announcement: "New line 8", or "Empty line 8" where nothing was
    /// added; "at the end" after either for Alt+Shift+Enter. <paramref name="line"/> is 1-based.
    /// </summary>
    public static string NewLineWords(bool inserted, int line, bool atEnd) =>
        $"{(inserted ? "New" : "Empty")} line {line}{(atEnd ? " at the end" : string.Empty)}";

    /// <summary>What Alt+Enter and Alt+Shift+Enter say in a field of one line, where nothing changes.</summary>
    public const string OneLineField = "A field of one line: no new line here";

    /// <summary>What Alt+Enter and Alt+Shift+Enter say in a text that cannot be edited, where nothing changes.</summary>
    public const string ReadOnlyText = "Read only: no new line here";

    /// <summary>What the paragraph and line keys say of the line the caret reached: its text, or "Blank" for a blank line.</summary>
    public static string LineWords(string text, int caret)
    {
        var start = LineStart(text, caret);
        var line = text[start..LineEnd(text, start)].Trim();
        return line.Length == 0 ? "Blank" : line;
    }

    /// <summary>A line that starts a paragraph: a line with text that is the first, follows a blank line, or is any line when the text has no runs.</summary>
    private static bool StartsParagraph(string text, int start, bool runs) =>
        !IsBlank(text, start) && (!runs || start == 0 || IsBlank(text, LineStart(text, start - 1)));

    /// <summary>The start of the line after the one the place is in; -1 on the last line.</summary>
    private static int NextLineStart(string text, int at)
    {
        var found = text.IndexOf('\n', Math.Clamp(at, 0, text.Length));
        return found < 0 ? -1 : found + 1;
    }

    /// <summary>The start of the nearest line with text above the line at <paramref name="line"/>; null for none.</summary>
    private static int? Above(string text, int line)
    {
        for (var start = LineStart(text, line - 1); ; start = LineStart(text, start - 1))
        {
            if (!IsBlank(text, start))
            {
                return start;
            }

            if (start == 0)
            {
                return null;
            }
        }
    }

    /// <summary>The start of the nearest line with text below the line at <paramref name="line"/>; null for none.</summary>
    private static int? Below(string text, int line)
    {
        for (var start = NextLineStart(text, line); start >= 0; start = NextLineStart(text, start))
        {
            if (!IsBlank(text, start))
            {
                return start;
            }
        }

        return null;
    }
}
