using System.Text.RegularExpressions;

namespace AxKit.Core;

/// <summary>
/// A model's Markdown made plain to read and to hear (axClaude's docs/axClaude/stream-mode.md SM-4.5; axChatLocal's
/// docs/axChatLocal/SPEC.md CH-4.2): bold, italics and code spans lose their marks; a fence line goes and the code under it
/// stays as written; a table's header and rule go and each row is one line, "Lighthouse: Fastnet Rock. Location:
/// Ireland."; a link whose text is its address is the address; a quote loses its mark; lists stay as written. A heading
/// keeps its marks here, since the model makes it a heading by them and the view hides them when its option says so;
/// only the marks inside its text go. The rules were read off Claude Code's screen in screen reader mode (the timeline
/// fixture <c>long-reply</c>, Claude Code 2.1.31x), so that a reply over Claude Code's stream sounds as it does over
/// its screen; written as axClaude's <c>ClaudeCodeMarkdown</c> on 2026-11-25 and moved here unchanged on 2026-11-30, on
/// its second use, axChatLocal's (root CLAUDE.md rule 4). axClaude keeps its own name for Claude Code's rendering, which
/// calls this. Pure, tested in <c>MarkdownPlainTests</c> (AxKit.Tests) and, against the fixture, in
/// <c>ClaudeCodeMarkdownTests</c> (AxClaude.Tests).
/// </summary>
public static partial class MarkdownPlain
{
    /// <summary>
    /// The longest one match of a pattern here may take, in milliseconds. The patterns run on the window's thread on
    /// whatever a reply holds, and the one for bold takes time that grows with the square of a line's length on a
    /// long line of marks that never close (found by the review of 2026-11-27: seconds for a line of some hundred
    /// thousand characters, the window standing still meanwhile). A line that takes longer is left as it came.
    /// </summary>
    private const int MatchLimitMs = 200;

    // A code span: the text between single backticks, never touched by the other marks.
    [GeneratedRegex(@"`([^`\n]+)`", RegexOptions.None, MatchLimitMs)]
    private static partial Regex CodeSpan();

    [GeneratedRegex(@"\*\*(?=\S)(.+?)(?<=\S)\*\*|__(?=\S)(.+?)(?<=\S)__", RegexOptions.None, MatchLimitMs)]
    private static partial Regex Bold();

    // Italics by one star or one underscore, not inside a word, so that snake_case and 2*3*4 stay.
    [GeneratedRegex(@"(?<![\w*])\*(?=\S)([^*\n]+?)(?<=\S)\*(?![\w*])|(?<![\w_])_(?=\S)([^_\n]+?)(?<=\S)_(?![\w_])", RegexOptions.None, MatchLimitMs)]
    private static partial Regex Italic();

    // A link or an image: [text](address), ![text](address).
    [GeneratedRegex(@"!?\[([^\]\n]*)\]\(([^)\s]+)\)", RegexOptions.None, MatchLimitMs)]
    private static partial Regex Link();

    [GeneratedRegex(@"^\s*(```|~~~)", RegexOptions.None, MatchLimitMs)]
    private static partial Regex Fence();

    [GeneratedRegex(@"^\s*\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)*\|?\s*$", RegexOptions.None, MatchLimitMs)]
    private static partial Regex TableRule();

    /// <summary>The source's lines as the screen reads them.</summary>
    public static string[] Plain(IReadOnlyList<string> source)
    {
        var lines = new List<string>(source.Count);
        var inCode = false;
        string[]? header = null;
        for (var i = 0; i < source.Count; i++)
        {
            var line = source[i];
            try
            {
                if (Fence().IsMatch(line))
                {
                    inCode = !inCode;
                    continue;
                }

                if (inCode)
                {
                    lines.Add(line);
                    continue;
                }

                // A table: its header row, known by the rule under it, names the cells of every row after it.
                if (header is null && IsTableRow(line) && i + 1 < source.Count && TableRule().IsMatch(source[i + 1]))
                {
                    header = Cells(line);
                    i++;
                    continue;
                }

                if (header is not null)
                {
                    if (IsTableRow(line))
                    {
                        lines.Add(TableRow(header, Cells(line)));
                        continue;
                    }

                    header = null;
                }

                var text = line.TrimStart().StartsWith('>') ? line.TrimStart()[1..].TrimStart() : line;
                lines.Add(Inline(text));
            }
            catch (RegexMatchTimeoutException)
            {
                // A line a pattern could not get through in its time (MatchLimitMs): as it came.
                lines.Add(line);
            }
        }

        return [.. lines];
    }

    /// <summary>
    /// The marks inside a line taken away: code spans, bold, italics and links; the text of a code span is left as
    /// written. A line a pattern cannot get through in its time (<see cref="MatchLimitMs"/>) is given back as it came.
    /// </summary>
    public static string Inline(string text)
    {
        try
        {
            return WithoutMarks(text);
        }
        catch (RegexMatchTimeoutException)
        {
            return text;
        }
    }

    private static string WithoutMarks(string text)
    {
        var parts = CodeSpan().Split(text);
        // Split with a group gives the text between spans at even places and each span's text at odd ones.
        for (var i = 0; i < parts.Length; i += 2)
        {
            var part = Link().Replace(parts[i], match => match.Groups[1].Value.Length == 0 || match.Groups[1].Value == match.Groups[2].Value
                ? match.Groups[2].Value
                : $"{match.Groups[1].Value} ({match.Groups[2].Value})");
            part = Bold().Replace(part, match => match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
            parts[i] = Italic().Replace(part, match => match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
        }

        return string.Concat(parts);
    }

    private static bool IsTableRow(string line)
    {
        var trimmed = line.Trim();
        return trimmed.Length > 1 && trimmed.StartsWith('|') && trimmed.EndsWith('|');
    }

    private static string[] Cells(string line) =>
        [.. line.Trim().Trim('|').Split('|').Select(cell => Inline(cell.Trim()))];

    /// <summary>"Lighthouse: Pharos of Alexandria. Location: Egypt.": each cell after its column's name, each ended by a full stop.</summary>
    private static string TableRow(string[] header, string[] cells)
    {
        var said = new List<string>();
        for (var i = 0; i < cells.Length; i++)
        {
            var cell = cells[i];
            var name = i < header.Length ? header[i] : string.Empty;
            var ended = cell.Length > 0 && cell[^1] is '.' or '!' or '?' ? cell : cell + ".";
            said.Add(name.Length > 0 ? $"{name}: {ended}" : ended);
        }

        return string.Join(" ", said);
    }
}
