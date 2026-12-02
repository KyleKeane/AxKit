namespace AxKit.Core;

/// <summary>A place a structure key goes to that is no element of a kind (the start or the end of a heading section): where, and what is said there.</summary>
public sealed record TextPlace(int Start, string Text) : Element(Start)
{
    public override string Spoken => Text;
}

/// <summary>
/// The heading sections of a Markdown text (docs/axDown/SPEC.md AD-2.3b and AD-12.7, the maintainer's rules of
/// 2026-11-30, batch K2): a heading's section is the heading and everything under it, deeper headings with their
/// content, up to the next heading of the same or a higher level (a smaller number of signs), or the end of the text;
/// the lines before the first heading are a section of no heading. Headings are <see cref="MarkdownOutline"/>'s, so a
/// line starting with # inside a fenced code block, a front matter block or an HTML comment, or one indented under a
/// list item, is no heading (the second look at K2, M5); a setext heading is one since batch K3e (L1), from its first
/// line of words to its underline. The text's lines are its logical lines
/// (<see cref="TextUnits"/>), each with the line break after it, which stays where it is when lines move. Pure and
/// tested (<c>MarkdownSectionsTests</c>); <see cref="MarkdownMove"/> moves by these, and the editor shell's
/// Ctrl+Page Up and Ctrl+Page Down go to <see cref="SectionStart"/> and <see cref="SectionEnd"/>.
/// </summary>
public static class MarkdownSections
{
    /// <summary>The text cut into its logical lines: each line's start, its content and the line break after it ("\r\n", "\n", or "" for the last).</summary>
    internal sealed class Lines
    {
        public List<int> Starts { get; } = [];

        public List<string> Contents { get; } = [];

        public List<string> Breaks { get; } = [];

        public int Count => Contents.Count;

        public static Lines Of(string text)
        {
            var lines = new Lines();
            var start = 0;
            while (true)
            {
                var found = text.IndexOf('\n', start);
                lines.Starts.Add(start);
                if (found < 0)
                {
                    lines.Contents.Add(text[start..]);
                    lines.Breaks.Add(string.Empty);
                    return lines;
                }

                var end = found > start && text[found - 1] == '\r' ? found - 1 : found;
                lines.Contents.Add(text[start..end]);
                lines.Breaks.Add(text[end..(found + 1)]);
                start = found + 1;
            }
        }

        /// <summary>The line a place is on.</summary>
        public int IndexOf(int at)
        {
            var index = Starts.BinarySearch(Math.Max(0, at));
            return index >= 0 ? index : ~index - 1;
        }

        /// <summary>Whether a line is blank: empty or white space alone (<see cref="TextUnits.IsBlank"/>'s rule).</summary>
        public bool IsBlank(int line) => string.IsNullOrWhiteSpace(Contents[line]);

        /// <summary>The text again from contents in a new order; the line breaks stay where they were, so a last line without one stays without one.</summary>
        public string Join(IReadOnlyList<string> contents)
        {
            var text = new System.Text.StringBuilder();
            for (var i = 0; i < contents.Count; i++)
            {
                text.Append(contents[i]).Append(Breaks[i]);
            }

            return text.ToString();
        }

        /// <summary>Where a line starts in a text joined from <paramref name="contents"/>.</summary>
        public int StartIn(IReadOnlyList<string> contents, int line)
        {
            var at = 0;
            for (var i = 0; i < line; i++)
            {
                at += contents[i].Length + Breaks[i].Length;
            }

            return at;
        }
    }

    /// <summary>A heading on its lines: its first line's index, its level, its text, and its last line's index (a setext heading's underline; the first line for one of number signs).</summary>
    internal sealed record HeadingLine(int Line, int Level, string Text, string Spoken, int Last)
    {
        /// <summary>Whether the heading's lines include <paramref name="line"/>.</summary>
        public bool Holds(int line) => line >= Line && line <= Last;
    }

    /// <summary>The headings by line of a text read by <see cref="MarkdownBlocks.Read"/>, outside fenced code blocks; a move reads its text once and finds them in that reading (K3g, M1).</summary>
    internal static List<HeadingLine> Headings(IReadOnlyList<BlockLine> read) =>
        [.. MarkdownOutline.Headings(read).Select(heading =>
        {
            var line = LineOf(read, heading.Start);
            return new HeadingLine(line, heading.Level, heading.Text, heading.Spoken, heading.Underline < 0 ? line : LineOf(read, heading.Underline));
        })];

    /// <summary>The index of the read line that starts at <paramref name="start"/>.</summary>
    private static int LineOf(IReadOnlyList<BlockLine> read, int start)
    {
        var (low, high) = (0, read.Count - 1);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            (low, high) = read[middle].Start <= start ? (middle, high) : (low, middle - 1);
        }

        return low;
    }

    /// <summary>
    /// The section a line is in: the nearest heading at or above it (null before the first heading), the section's
    /// first line and the line after its last (the next heading of the same or a higher level, or the end).
    /// </summary>
    internal static (HeadingLine? Heading, int Start, int End) SectionOf(List<HeadingLine> headings, int count, int line)
    {
        var at = headings.FindLastIndex(heading => heading.Line <= line);
        if (at < 0)
        {
            return (null, 0, headings.Count > 0 ? headings[0].Line : count);
        }

        var heading = headings[at];
        var next = headings.FindIndex(at + 1, other => other.Level <= heading.Level);
        return (heading, heading.Line, next < 0 ? count : headings[next].Line);
    }

    /// <summary>The line after the last line with text in [<paramref name="start"/>, <paramref name="end"/>), or <paramref name="start"/> when all are blank.</summary>
    internal static int CoreEnd(Lines lines, int start, int end)
    {
        var last = end;
        while (last > start && lines.IsBlank(last - 1))
        {
            last--;
        }

        return last;
    }

    /// <summary>
    /// Ctrl+Page Up in axDown and axPreview: the start of the first line of the heading section the caret is in, its
    /// heading; before the first heading, the text's start. Null when the caret is there already (the edge sound).
    /// </summary>
    public static Element? SectionStart(string text, int caret)
    {
        var lines = Lines.Of(text);
        var (heading, start, _) = SectionOf(Headings(MarkdownBlocks.Read(text)), lines.Count, lines.IndexOf(caret));
        var to = lines.Starts[start];
        return to == Math.Clamp(caret, 0, text.Length) ? null : new TextPlace(to, heading?.Spoken ?? TextUnits.LineWords(text, to));
    }

    /// <summary>
    /// Ctrl+Page Down: the end of the last line with text of the heading section the caret is in, deeper headings'
    /// content included; before the first heading, of the last line with text before it. Null when the caret is there
    /// already or past it (on a blank line after the section's text: the key never goes back), or the section has no
    /// line with text (the edge sound).
    /// </summary>
    public static Element? SectionEnd(string text, int caret)
    {
        var lines = Lines.Of(text);
        var headings = Headings(MarkdownBlocks.Read(text));
        var (_, start, end) = SectionOf(headings, lines.Count, lines.IndexOf(caret));
        var last = CoreEnd(lines, start, end) - 1;
        if (last < start)
        {
            return null;
        }

        var to = lines.Starts[last] + lines.Contents[last].Length;
        if (to <= Math.Clamp(caret, 0, text.Length))
        {
            return null;
        }

        var said = headings.FirstOrDefault(heading => heading.Holds(last))?.Spoken ?? TextUnits.LineWords(text, lines.Starts[last]);
        return new TextPlace(to, said);
    }
}
