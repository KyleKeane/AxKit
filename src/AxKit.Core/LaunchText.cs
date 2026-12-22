using System.Globalization;

namespace AxKit.Core;

/// <summary>
/// The text an app starts with from the selection of the program in front, the same limits for every app of the launch
/// sequence (docs/axKit/framework.md FW-6.5; the maintainer's word of 2026-12-21, "just make your best guess about
/// essential pragmatism"): one line, the first that holds anything, each white space in it one space, every other control
/// and format character taken out but the two joiners (U+200C, U+200D), trimmed; every character still not seen written
/// as <see cref="DisplayText.Visible"/> writes it, so that the field holds nothing unseen and unheard; and cut at a
/// longest length that the written text never passes, at a text element's boundary and never inside a written code.
/// Empty for no selection or one of blanks. Pure, tested.
/// </summary>
public static class LaunchText
{
    /// <summary>
    /// The longest text put in an app's first field, in characters, the written codes counted: a name, a search or a
    /// title is a line, and a whole page selected by mistake should not land in a field nor be read out whole by NVDA.
    /// </summary>
    public const int Longest = 200;

    /// <summary>The non-joiner (U+200C) and the joiner (U+200D), the two format characters a line keeps: they spell words and hold an emoji together.</summary>
    private const char NonJoiner = (char)0x200C, Joiner = (char)0x200D;

    /// <summary>The marks around a code <see cref="DisplayText.Visible"/> writes out, U+2039 and U+203A, as in "‹U+200D›".</summary>
    private const char CodeOpen = (char)0x2039, CodeClose = (char)0x203A;

    /// <summary>
    /// The line an app's first field starts with from <paramref name="selection"/>, at most <paramref name="longest"/>
    /// characters with the unseen ones written out (an app whose field holds less passes its own, axTask's Title the
    /// length a Title gives a file name). The codes are written first and the line cut after, so that 200 unseen
    /// characters never become 1600 characters of codes for NVDA to read; a cut that leaves a character unseen at the
    /// end (a non-joiner that now joins nothing) has it written out, and the cut is made shorter until what is written
    /// fits. A second pass over the result changes nothing.
    /// </summary>
    public static string From(string? selection, int longest = Longest)
    {
        var line = (selection ?? string.Empty).ReplaceLineEndings("\n").Split('\n').Select(Clean).FirstOrDefault(part => part.Length > 0) ?? string.Empty;
        var written = DisplayText.Visible(line);
        var text = written;
        for (var limit = longest; text.Length > longest; limit--)
        {
            text = DisplayText.Visible(Cut(written, limit));
        }

        return text;
    }

    /// <summary>
    /// A line of a selection: a tab or any other white space one space, every other control and format character (a
    /// bidirectional override among them) taken out, trimmed. The two joiners stay: they spell words in Persian and Indian
    /// scripts and hold a joined emoji together; one that joins nothing is written out by <see cref="DisplayText.Visible"/>.
    /// </summary>
    private static string Clean(string part) =>
        new string([.. part.Select(c => char.IsWhiteSpace(c) ? ' ' : c).Where(c => !char.IsControl(c) && (c is NonJoiner or Joiner || char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format))]).Trim();

    /// <summary>
    /// <paramref name="line"/> at most <paramref name="longest"/> characters, cut at the last boundary of a text element
    /// (a surrogate pair, a letter with its combining marks, a joined emoji stay whole) and never inside a written code,
    /// trimmed at its end.
    /// </summary>
    private static string Cut(string line, int longest)
    {
        if (line.Length <= longest)
        {
            return line;
        }

        var cut = 0;
        for (var at = 0; at < line.Length;)
        {
            var next = at + (CodeLength(line, at) is var code and > 0 ? code : StringInfo.GetNextTextElementLength(line, at));
            if (next > longest)
            {
                break;
            }

            cut = at = next;
        }

        return line[..cut].TrimEnd();
    }

    /// <summary>
    /// The length of the code <see cref="DisplayText.Visible"/> writes out that starts at <paramref name="index"/>
    /// ("‹U+" four to six capital hexadecimal digits, "›"), or 0 when none does: a "‹" of the text itself is a
    /// character like any other.
    /// </summary>
    private static int CodeLength(string line, int index)
    {
        if (line[index] != CodeOpen || index + 3 >= line.Length || line[index + 1] != 'U' || line[index + 2] != '+')
        {
            return 0;
        }

        var digits = 0;
        while (index + 3 + digits < line.Length && digits < 6 && char.IsAsciiHexDigitUpper(line[index + 3 + digits]))
        {
            digits++;
        }

        return digits >= 4 && index + 3 + digits < line.Length && line[index + 3 + digits] == CodeClose ? digits + 4 : 0;
    }
}
