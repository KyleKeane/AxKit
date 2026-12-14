namespace AxKit.Core;

/// <summary>What a line is to code (<see cref="MarkdownBlocks"/>).</summary>
public enum LineCode
{
    /// <summary>No code: words, a heading, a blank line outside code, an item's words.</summary>
    None,

    /// <summary>A fence's opening or closing line, an item's own line among them when its words open the fence ("- ```make").</summary>
    Fence,

    /// <summary>A line between a fence's opening and closing lines.</summary>
    Fenced,

    /// <summary>A line of an indented code block, an item's own line among them when five blanks or more follow its marker.</summary>
    Indented,
}

/// <summary>
/// One line of a Markdown text as <see cref="MarkdownBlocks"/> reads it: its start in the text and its text without
/// the "\r"; <paramref name="Items"/>, the lines of the list items it is inside, the outermost first (an item's own line
/// ends with itself; a blank line is inside every item still open); <paramref name="Item"/>, the item the line opens;
/// <paramref name="Code"/> and <paramref name="CodeStart"/>, the column where its code starts (-1 for none);
/// <paramref name="Hidden"/>, a line of the front matter or of an HTML comment; <paramref name="Fenced"/>, the number of
/// the fenced block whose inner line it is (-1 for none); <paramref name="Block"/> and <paramref name="BlockName"/>, the
/// block whose inner lines it is among those a line move keeps together (a fenced block, the front matter, a comment).
/// </summary>
public sealed record BlockLine(
    int Start,
    string Text,
    IReadOnlyList<int> Items,
    ListItem? Item,
    LineCode Code,
    int CodeStart,
    bool Hidden,
    int Fenced,
    int Block,
    string BlockName)
{
    /// <summary>No Markdown structure in the line's words: code (an item's own line too, when its words are code), front matter or a comment.</summary>
    public bool Raw => Code != LineCode.None || Hidden;

    /// <summary>Empty or white space alone (<see cref="TextUnits.IsBlank"/>'s rule).</summary>
    public bool Blank => string.IsNullOrWhiteSpace(Text);

    /// <summary>The line of the item it is directly under: an item's parent, a line's own item; -1 for none.</summary>
    public int Parent => Items.Count == 0 ? -1 : Item is null ? Items[^1] : Items.Count > 1 ? Items[^2] : -1;

    /// <summary>On a setext heading's underline ("===" or "---" under a paragraph), the heading's level, 1 or 2; 0 on any other line.</summary>
    public int Setext { get; init; }

    /// <summary>On a setext heading's underline, the line of the heading's first line of words; -1 on any other line.</summary>
    public int SetextFrom { get; init; } = -1;

    /// <summary>A line of the front matter, its opening and closing lines among them (hidden, as a comment's are).</summary>
    public bool FrontMatter { get; init; }
}

/// <summary>
/// The one reading of a Markdown text's block structure by columns, which axDown's outline
/// (<see cref="MarkdownOutline"/>: its headings, items, lists and the code it skips) and its moves
/// (<see cref="MarkdownMove"/>: the code a depth change keeps, the levels, the lines that go along) both use, so that
/// a tab or a fence is read one way everywhere. CommonMark's rules, with columns counted as it counts them (a tab to the
/// next multiple of 4): a line is inside an open list item when it is indented to the item's content column or
/// further, or continues a paragraph lazily; an item's content column follows its marker and one to four blanks, or the
/// marker and one when five or more follow, its first block then indented code; an item with no words and a blank line
/// right after it holds nothing more; a fence opens up to three columns past
/// the content column of the item it is in, or on the item's own line, with three backticks or tildes (backticks with
/// no backtick in the info string), closes with a run as long of the same character, and an unclosed one ends with its
/// item, as a comment does; an indented code block is four columns or more past that content column, never inside a paragraph, its code
/// from four columns past it, the blank lines after its last line of code not of it. Front matter at the text's start and HTML comments that start a line hide their lines.
/// A thematic break ("* * *", "- - -") is no item; a block start continues a paragraph lazily when it is four columns
/// or more past the words of the last item it reaches; a paragraph's line followed in the same container by "===" or
/// "---" (no blanks between the marks) is a setext heading of level 1 or 2; and in a paragraph only a bullet or "1." /
/// "1)" with words after it interrupts it as an item, in a list's own place any marker does. Not read: block quotes
/// as containers and HTML blocks other than comments. Pure, tested in <c>MarkdownBlocksTests</c>.
/// </summary>
public static class MarkdownBlocks
{
    public const string CodeBlockName = "code block";
    public const string FrontMatterName = "front matter";
    public const string CommentName = "comment";

    /// <summary>What the lines read so far leave open for the next one: nothing, a paragraph, a fence, indented code or a comment.</summary>
    private enum Leaf
    {
        None,
        Paragraph,
        Fence,
        Indented,
        Comment,
    }

    /// <summary>Every logical line of the text, read (<see cref="BlockLine"/>).</summary>
    public static IReadOnlyList<BlockLine> Read(string text)
    {
        var split = Split(text);
        var lines = new List<BlockLine>(split.Count);
        var frontMatterEnd = FrontMatterEnd(split);
        // The items open, the outermost first; what is open in the innermost of them that it holds (leafDepth items).
        var open = new List<(int Line, ListItem Item)>();
        var leaf = Leaf.None;
        var leafDepth = 0;
        var fence = string.Empty;
        var fenceColumn = 0;
        var fenced = -1;
        var paragraphStart = -1;
        // The line of an item with no words that a blank line followed: the next line with text is not inside it.
        var emptyEnded = -1;
        var raw = frontMatterEnd > 0 ? 0 : -1;
        // The blank lines read as indented code since its last line of code: theirs only when more code follows; the
        // blank lines after an indented code block are not of it (CommonMark 4.4).
        var codeBlanks = new List<int>();
        void EndCodeBlanks()
        {
            foreach (var blank in codeBlanks)
            {
                lines[blank] = lines[blank] with { Code = LineCode.None, CodeStart = -1 };
            }

            codeBlanks.Clear();
        }

        for (var i = 0; i < split.Count; i++)
        {
            var (start, line) = split[i];
            if (i <= frontMatterEnd)
            {
                var inner = i > 0 && i < frontMatterEnd;
                lines.Add(new BlockLine(start, line, [], null, LineCode.None, -1, Hidden: true, -1, inner ? raw : -1, inner ? FrontMatterName : string.Empty) { FrontMatter = true });
                continue;
            }

            if (leaf == Leaf.Comment)
            {
                // A comment ends with the item it is in: a line with text indented less than the item's words leaves
                // both, and is read as any line is (no line continues a comment lazily).
                if (open.Count > 0 && !string.IsNullOrWhiteSpace(line) && Indentation(line) < open[^1].Item.Content)
                {
                    leaf = Leaf.None;
                }
                else
                {
                    var closes = line.Contains("-->", StringComparison.Ordinal);
                    leaf = closes ? Leaf.None : Leaf.Comment;
                    lines.Add(new BlockLine(start, line, Lines(open), null, LineCode.None, -1, Hidden: true, -1, closes ? -1 : raw, closes ? string.Empty : CommentName));
                    continue;
                }
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                // An item with no words, a blank line right after its own: it holds nothing more (CommonMark 5.2, an
                // item begins with at most one blank line); the blank lines are inside it still, as after any item.
                if (open.Count > 0 && open[^1].Line == i - 1 && open[^1].Item.Text.Length == 0)
                {
                    emptyEnded = open[^1].Line;
                }

                // A blank line closes no item; it ends a paragraph, and inside code it is a line of the code (of indented
                // code only when more of its code follows, EndCodeBlanks).
                var code = leaf switch
                {
                    Leaf.Fence => LineCode.Fenced,
                    Leaf.Indented => LineCode.Indented,
                    _ => LineCode.None,
                };
                leaf = leaf == Leaf.Paragraph ? Leaf.None : leaf;
                var codeStart = code == LineCode.Fenced ? fenceColumn : code == LineCode.Indented ? ContentOf(open, leafDepth) + 4 : -1;
                if (code == LineCode.Indented)
                {
                    codeBlanks.Add(i);
                }

                lines.Add(new BlockLine(start, line, Lines(open), null, code, codeStart, Hidden: false, code == LineCode.Fenced ? fenced : -1, code == LineCode.Fenced ? raw : -1, code == LineCode.Fenced ? CodeBlockName : string.Empty));
                continue;
            }

            var indent = Indentation(line);
            var trimmed = line.TrimStart(' ', '\t');
            var matched = 0;
            while (matched < open.Count && indent >= open[matched].Item.Content && open[matched].Line != emptyEnded)
            {
                matched++;
            }

            emptyEnded = -1;

            // A paragraph's line indented less than its item's words continues it, unless the line starts a block, which
            // it can only less than four columns past the words of the last item it reaches.
            if (matched < open.Count && leaf == Leaf.Paragraph && !(indent - ContentOf(open, matched) < 4 && StartsBlock(start, line, trimmed)))
            {
                lines.Add(Plain(start, line, open));
                continue;
            }

            open.RemoveRange(matched, open.Count - matched);
            if (leafDepth > matched)
            {
                leaf = Leaf.None;
            }

            var relative = indent - ContentOf(open, matched);
            if (relative >= 4 && leaf == Leaf.Indented)
            {
                codeBlanks.Clear();
            }
            else
            {
                EndCodeBlanks();
            }

            if (leaf == Leaf.Fence)
            {
                var closes = relative <= 3 && trimmed[0] == fence[0] && trimmed.TrimEnd(' ', '\t') is var run
                    && run.Length >= fence.Length && run.Trim(fence[0]).Length == 0;
                leaf = closes ? Leaf.None : Leaf.Fence;
                lines.Add(new BlockLine(start, line, Lines(open), null, closes ? LineCode.Fence : LineCode.Fenced, closes ? -1 : fenceColumn, Hidden: false, closes ? -1 : fenced, closes ? -1 : raw, closes ? string.Empty : CodeBlockName));
                continue;
            }

            if (relative >= 4)
            {
                if (leaf == Leaf.Paragraph)
                {
                    lines.Add(Plain(start, line, open));
                    continue;
                }

                if (leaf != Leaf.Indented)
                {
                    leaf = Leaf.Indented;
                    leafDepth = matched;
                }

                lines.Add(new BlockLine(start, line, Lines(open), null, LineCode.Indented, ContentOf(open, matched) + 4, Hidden: false, -1, -1, string.Empty));
                continue;
            }

            // "===" or "---" under a paragraph of the same container underlines it: a setext heading. A lazy
            // line reaches no paragraph here: a block start above closed it, and anything else continued it.
            if (leaf == Leaf.Paragraph && SetextLevel(trimmed) is > 0 and var setext)
            {
                leaf = Leaf.None;
                lines.Add(Plain(start, line, open) with { Setext = setext, SetextFrom = paragraphStart });
                continue;
            }

            if (FenceRun(trimmed) is { Length: > 0 } opening)
            {
                (leaf, leafDepth, fence, fenceColumn) = (Leaf.Fence, matched, opening, indent);
                fenced++;
                raw++;
                lines.Add(new BlockLine(start, line, Lines(open), null, LineCode.Fence, -1, Hidden: false, -1, -1, string.Empty));
                continue;
            }

            if (trimmed.StartsWith("<!--", StringComparison.Ordinal))
            {
                // "-->" from the third character: "<!-->" and "<!--->" open and close the comment on the same line.
                var stays = trimmed.IndexOf("-->", 2, StringComparison.Ordinal) < 0;
                leaf = stays ? Leaf.Comment : Leaf.None;
                raw += stays ? 1 : 0;
                lines.Add(new BlockLine(start, line, Lines(open), null, LineCode.None, -1, Hidden: true, -1, -1, string.Empty));
                continue;
            }

            if (IsBreak(trimmed))
            {
                leaf = Leaf.None;
                lines.Add(Plain(start, line, open));
                continue;
            }

            // Inside a paragraph of its own container only a bullet or "1." with words starts an item.
            if (ParseItem(start, line) is { } item && (leaf != Leaf.Paragraph || Interrupts(item)))
            {
                open.Add((i, item));
                leafDepth = open.Count;
                var words = WordsColumn(line);
                var code = LineCode.None;
                var codeStart = -1;
                if (item.Text.Length == 0)
                {
                    leaf = Leaf.None;
                }
                else if (words != item.Content)
                {
                    // Five blanks or more after the marker: the item's first block is indented code (CommonMark 5.2).
                    (leaf, code, codeStart) = (Leaf.Indented, LineCode.Indented, item.Content + 4);
                }
                else if (FenceRun(item.Text) is { Length: > 0 } own)
                {
                    (leaf, code, fence, fenceColumn) = (Leaf.Fence, LineCode.Fence, own, item.Content);
                    fenced++;
                    raw++;
                }
                else
                {
                    leaf = HeadingLevel(item.Text) > 0 ? Leaf.None : Leaf.Paragraph;
                    paragraphStart = i;
                }

                lines.Add(new BlockLine(start, line, Lines(open), item, code, codeStart, Hidden: false, -1, -1, string.Empty));
                continue;
            }

            if (HeadingLevel(trimmed) > 0)
            {
                leaf = Leaf.None;
            }
            else if (leaf != Leaf.Paragraph)
            {
                (leaf, leafDepth, paragraphStart) = (Leaf.Paragraph, matched, i);
            }

            lines.Add(Plain(start, line, open));
        }

        EndCodeBlanks();
        return lines;
    }

    /// <summary>
    /// The line of the item above <paramref name="line"/>'s item at its level, under the same parent: the item of the
    /// nearest line above with text that is inside such an item; -1 when that line is the parent's own or outside it.
    /// Items of either marker kind are of one level here, as the moves treat them.
    /// </summary>
    public static int SiblingAbove(IReadOnlyList<BlockLine> lines, int line)
    {
        var items = lines[line].Items;
        var level = items.Count;
        for (var i = line - 1; i >= 0; i--)
        {
            if (lines[i].Blank)
            {
                continue;
            }

            var above = lines[i].Items;
            var sameParent = above.Count >= level && (level == 1 || above[level - 2] == items[level - 2]);
            return sameParent ? above[level - 1] : -1;
        }

        return -1;
    }

    /// <summary>The column after a blank at <paramref name="column"/>: one more for a space, the next multiple of 4 for a tab.</summary>
    public static int Column(int column, char blank) => blank == '\t' ? ((column / 4) + 1) * 4 : column + 1;

    /// <summary>A line's indentation in columns, a tab to the next multiple of 4.</summary>
    public static int Indentation(string s)
    {
        var indent = 0;
        foreach (var c in s)
        {
            if (c is not (' ' or '\t'))
            {
                break;
            }

            indent = Column(indent, c);
        }

        return indent;
    }

    /// <summary>1 to 6 for <c># </c> to <c>###### </c> (or hashes alone); 0 for anything else, including <c>#tag</c>.</summary>
    internal static int HeadingLevel(ReadOnlySpan<char> line)
    {
        var level = 0;
        while (level < line.Length && line[level] == '#')
        {
            level++;
        }

        if (level is 0 or > 6)
        {
            return 0;
        }

        return level == line.Length || line[level] is ' ' or '\t' ? level : 0;
    }

    /// <summary>
    /// The list item a line opens, at any indentation: a bullet (<c>-</c>, <c>*</c>, <c>+</c>) or up to nine digits with
    /// <c>.</c> or <c>)</c>, then a blank or the line's end; null otherwise. Its content column (CommonMark 5.2): after
    /// the blanks that follow the marker, counted by tab stops; none (an empty item) or five and more (code inside the
    /// item) give the marker's end and one. A thematic break ("* * *", "- - -") is none.
    /// </summary>
    internal static ListItem? ParseItem(int start, string s)
    {
        var indent = 0;
        var i = 0;
        while (i < s.Length && s[i] is ' ' or '\t')
        {
            indent = Column(indent, s[i]);
            i++;
        }

        if (i >= s.Length || IsBreak(s[i..]))
        {
            return null;
        }

        int markerEnd;
        if (s[i] is '-' or '*' or '+')
        {
            markerEnd = i + 1;
        }
        else
        {
            var digits = 0;
            while (i + digits < s.Length && char.IsAsciiDigit(s[i + digits]))
            {
                digits++;
            }

            if (digits is 0 or > 9 || i + digits >= s.Length || s[i + digits] is not ('.' or ')'))
            {
                return null;
            }

            markerEnd = i + digits + 1;
        }

        if (markerEnd < s.Length && s[markerEnd] is not (' ' or '\t'))
        {
            return null;
        }

        var afterMarker = indent + markerEnd - i;
        var column = afterMarker;
        var at = markerEnd;
        while (at < s.Length && s[at] is ' ' or '\t')
        {
            column = Column(column, s[at]);
            at++;
        }

        var content = at == s.Length || column - afterMarker > 4 ? afterMarker + 1 : column;
        return new ListItem(start, indent, s[i..markerEnd], s[markerEnd..].Trim()) { Content = content };
    }

    /// <summary>
    /// The run of three or more backticks or tildes that <paramref name="words"/> start with when they open a fence;
    /// empty otherwise. A backtick run followed by another backtick on the line is inline code, no fence (CommonMark).
    /// </summary>
    internal static string FenceRun(string words)
    {
        if (words.Length == 0 || words[0] is not ('`' or '~'))
        {
            return string.Empty;
        }

        var run = words.Length - words.TrimStart(words[0]).Length;
        return run >= 3 && !(words[0] == '`' && words.IndexOf('`', run) >= 0) ? words[..run] : string.Empty;
    }

    /// <summary>The column where an item line's words start: past its indentation, its marker and the blanks after it.</summary>
    private static int WordsColumn(string line)
    {
        var column = 0;
        var i = 0;
        for (; i < line.Length && line[i] is ' ' or '\t'; i++)
        {
            column = Column(column, line[i]);
        }

        for (; i < line.Length && line[i] is not (' ' or '\t'); i++)
        {
            column++;
        }

        for (; i < line.Length && line[i] is ' ' or '\t'; i++)
        {
            column = Column(column, line[i]);
        }

        return column;
    }

    /// <summary>Whether a line indented less than the paragraph's item starts a block of its own instead of continuing the paragraph lazily.</summary>
    private static bool StartsBlock(int start, string line, string trimmed) =>
        ParseItem(start, line) is not null || FenceRun(trimmed).Length > 0 || HeadingLevel(trimmed) > 0
        || trimmed.StartsWith('>') || trimmed.StartsWith("<!--", StringComparison.Ordinal) || IsBreak(trimmed);

    /// <summary>A thematic break: three or more of one of <c>-</c>, <c>*</c>, <c>_</c>, blanks between them allowed.</summary>
    private static bool IsBreak(string trimmed)
    {
        var marks = trimmed.Where(c => c is not (' ' or '\t')).ToList();
        return marks.Count >= 3 && marks[0] is ('-' or '*' or '_') && marks.All(c => c == marks[0]);
    }

    /// <summary>
    /// 1 for a setext underline of <c>=</c>, 2 for one of <c>-</c> (one or more of the same mark, blanks after them
    /// allowed and none between them, CommonMark 4.3); 0 for anything else. The caller holds it to under four columns.
    /// </summary>
    internal static int SetextLevel(string trimmed)
    {
        var marks = trimmed.TrimEnd(' ', '\t');
        return marks.Length == 0 || marks.Trim(marks[0]).Length > 0 ? 0 : marks[0] switch
        {
            '=' => 1,
            '-' => 2,
            _ => 0,
        };
    }

    /// <summary>Whether an item may interrupt a paragraph (CommonMark 5.2): a bullet, or a number that is 1, with words after it.</summary>
    private static bool Interrupts(ListItem item) =>
        item.Text.Length > 0 && (!char.IsAsciiDigit(item.Marker[0]) || item.Marker[..^1].TrimStart('0') == "1");

    /// <summary>The content column of the innermost of the first <paramref name="depth"/> open items; 0 for none.</summary>
    private static int ContentOf(List<(int Line, ListItem Item)> open, int depth) => depth > 0 ? open[depth - 1].Item.Content : 0;

    private static int[] Lines(List<(int Line, ListItem Item)> open) => [.. open.Select(item => item.Line)];

    private static BlockLine Plain(int start, string line, List<(int Line, ListItem Item)> open) =>
        new(start, line, Lines(open), null, LineCode.None, -1, Hidden: false, -1, -1, string.Empty);

    /// <summary>The text cut at its line feeds, each line's start with its text, a "\r" before the feed dropped.</summary>
    private static List<(int Start, string Text)> Split(string text)
    {
        var split = new List<(int Start, string Text)>();
        var start = 0;
        while (start <= text.Length)
        {
            var end = text.IndexOf('\n', start);
            var lineEnd = end < 0 ? text.Length : end;
            split.Add((start, text.AsSpan(start, lineEnd - start).TrimEnd('\r').ToString()));
            if (end < 0)
            {
                break;
            }

            start = end + 1;
        }

        return split;
    }

    /// <summary>
    /// The line that closes a front matter block opened by the text's first line, "---", with "---" or "..."; -1 when
    /// the text has none. The line right after the opening one must not be blank (Pandoc's rule): "---" and a
    /// blank line start a text with a rule.
    /// </summary>
    private static int FrontMatterEnd(List<(int Start, string Text)> lines)
    {
        if (lines.Count < 2 || lines[0].Text.TrimEnd() != "---" || lines[1].Text.Trim().Length == 0)
        {
            return -1;
        }

        for (var i = 1; i < lines.Count; i++)
        {
            if (lines[i].Text.TrimEnd() is "---" or "...")
            {
                return i;
            }
        }

        return -1;
    }
}
