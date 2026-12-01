namespace AxKit.Core;

/// <summary>The kinds of element the navigation keys move by (docs/axDown/SPEC.md §9).</summary>
public enum ElementKind
{
    Heading,
    Link,
    List,
    ListItem,
    BlockQuote,
    Table,

    /// <summary>A paragraph as every text field has it (<see cref="TextUnits"/>), with its own letter here (Ctrl+P, K2).</summary>
    Paragraph,
}

/// <summary>Something a navigation key stops at (docs/axDown/SPEC.md §9): where it starts and what is said on landing there.</summary>
public abstract record Element(int Start)
{
    public abstract string Spoken { get; }
}

/// <summary>A heading: its level (1 to 6), its text without the marks, and the line as written (a setext heading's first line).</summary>
public sealed record Heading(int Start, int Level, string Text, string Line) : Element(Start)
{
    public override string Spoken => $"{Text}, heading level {Level}";

    /// <summary>A setext heading's underline: where its line starts; -1 for a heading of number signs (K3e, L1).</summary>
    public int Underline { get; init; } = -1;
}

/// <summary>A link: where it ends, its text (the address itself for a bare or an angle-bracketed one) and its target.</summary>
public sealed record Link(int Start, int End, string Text, string Target) : Element(Start)
{
    public override string Spoken => $"{Text}, link";
}

/// <summary>A list item: its indentation in columns, its marker ("-", "*", "+", "1.", "1)") and its text.</summary>
public sealed record ListItem(int Start, int Indent, string Marker, string Text) : Element(Start)
{
    public override string Spoken => Text.Length == 0 ? "blank" : Text;

    /// <summary>
    /// The column where the item's words start, CommonMark's content column: after the marker and the blanks after it
    /// (a tab to the next multiple of 4); the marker's end and one more for an empty item or five blanks or more. A
    /// line indented this far or further is under the item; one indented less, up to three spaces, is beside it.
    /// </summary>
    public int Content { get; init; }
}

/// <summary>A list: the items at its own indentation and marker kind; nested items belong to it but are not counted.</summary>
public sealed record MarkdownList(int Start, IReadOnlyList<ListItem> Items) : Element(Start)
{
    public override string Spoken => $"List with {Items.Count} {(Items.Count == 1 ? "item" : "items")}, {Items[0].Spoken}";
}

/// <summary>A block quote: the first line's text without its marks.</summary>
public sealed record BlockQuote(int Start, string Text) : Element(Start)
{
    public override string Spoken => Text.Length == 0 ? "Block quote" : $"Block quote, {Text}";
}

/// <summary>A table: its rows (the header and the body rows) and its columns.</summary>
public sealed record Table(int Start, int Rows, int Columns) : Element(Start)
{
    public override string Spoken => $"Table with {Rows} {(Rows == 1 ? "row" : "rows")} and {Columns} {(Columns == 1 ? "column" : "columns")}";
}

/// <summary>
/// The structure of a Markdown text for the navigation keys (docs/axDown/SPEC.md §9), outside fenced code blocks (lines opening
/// and closing with <c>```</c> or <c>~~~</c>), a leading front matter block (<c>---</c> to <c>---</c> or <c>...</c>) and
/// HTML comments (<c>&lt;!--</c> to <c>--&gt;</c>), whose lines are no Markdown (the second look at K2, M5), all as
/// <see cref="MarkdownBlocks"/> reads them, so that a fence opened on an item's own line, a fence or indented code under
/// an item of any depth and a tab anywhere are read as the moves read them (batch K3d): headings,
/// links, lists and their items, block quotes and tables, each with a next and a previous from a caret position. The
/// block kinds are found by line: next means on a line after the caret's, previous on a line before it, so a jump from
/// inside one never lands on itself. Links are inline: next starts after the caret, previous ends at or before it.
/// Headings are of number signs (ATX) and, since batch K3e (L1), setext: a paragraph underlined with = (level 1) or -
/// (level 2), which starts at its paragraph's first line. Pure: the text in, positions and spoken texts out; the
/// window moves the caret.
/// </summary>
public static class MarkdownOutline
{
    /// <summary>
    /// The Markdown file kinds, by extension: a document of one of these is Markdown, where the heading is the parent
    /// of the lines (docs/axDown/SPEC.md AD-2.3b); every other file, a .txt among them, keeps the bundle's paragraph keys.
    /// </summary>
    public static readonly IReadOnlyList<string> Extensions = [".md", ".markdown"];

    /// <summary>Whether a path (or a bare extension's name, "x.md") is of a Markdown file kind (<see cref="Extensions"/>).</summary>
    public static bool IsMarkdownFile(string path) =>
        Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    // ---- headings ----

    public static IReadOnlyList<Heading> Headings(string text)
    {
        var headings = new List<Heading>();
        var lines = Lines(text);
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            // A line inside a list item is the item's own, no heading of the text's sections (M5).
            if (line.Raw || line.Items.Count > 0)
            {
                continue;
            }

            // A setext heading (K3e, L1): its paragraph's lines, joined by a space, at its first line.
            if (line.Setext > 0)
            {
                var first = lines[line.SetextFrom];
                var words = string.Join(' ', lines.Skip(line.SetextFrom).Take(i - line.SetextFrom).Select(other => other.Text.Trim()));
                headings.Add(new Heading(first.Start, line.Setext, words, first.Text) { Underline = line.Start });
                continue;
            }

            var trimmed = line.Text.TrimStart(' ');
            var indent = line.Text.Length - trimmed.Length;
            if (indent > 3)
            {
                continue;
            }

            var level = MarkdownBlocks.HeadingLevel(trimmed);
            if (level > 0)
            {
                headings.Add(new Heading(line.Start, level, HeadingText(trimmed, level), line.Text));
            }
        }

        return headings;
    }

    /// <summary>For each logical line, the number of the fenced code block whose content it is, or -1: a line move never takes a line out of its code block (docs/axDown/SPEC.md AD-12.7).</summary>
    internal static int[] CodeBlocks(string text) => [.. Lines(text).Select(line => line.Fenced)];

    /// <summary>
    /// For each logical line, the block whose inner lines it is and the block's name: a fenced code block's lines
    /// between its fences, a front matter block's between its "---" lines, an HTML comment's between its opening and
    /// its closing line; (-1, "") for any other line. Alt+Page Up and Alt+Page Down keep a line inside its block (the
    /// last look at K2, L1).
    /// </summary>
    internal static (int Block, string Name)[] RawBlocks(string text) => [.. Lines(text).Select(line => (line.Block, line.BlockName))];

    /// <summary>The first heading on a line after the caret's line, of the level given (1 to 6) or of any level for 0; null when there is none.</summary>
    public static Element? NextHeading(string text, int caret, int level = 0) =>
        After(Headings(text).Where(h => level == 0 || h.Level == level), LineStart(text, caret));

    /// <summary>The last heading on a line before the caret's line, of the level given (1 to 6) or of any level for 0; null when there is none.</summary>
    public static Element? PreviousHeading(string text, int caret, int level = 0) =>
        Before(Headings(text).Where(h => level == 0 || h.Level == level), LineStart(text, caret));

    /// <summary>
    /// The start of the caret's line when that line is a heading, outside a fenced code block; -1 otherwise (AX-7.9,
    /// the heading sound). A setext heading's is its first line of words (K3e, L1). The line itself, and for a setext
    /// heading the lines of words after it, are looked at first, so that a line that cannot be one costs no read of
    /// the whole text.
    /// </summary>
    public static int HeadingLineAt(string text, int caret)
    {
        var start = LineStart(text, caret);
        var line = LineAt(text, start, out var next);
        var trimmed = line.TrimStart(' ');
        if (line.Length - trimmed.Length > 3 || trimmed.IsWhiteSpace())
        {
            return -1;
        }

        var maybe = MarkdownBlocks.HeadingLevel(trimmed) > 0;
        while (!maybe && next >= 0)
        {
            // The lines after it up to a blank one: one of them may underline it.
            var after = LineAt(text, next, out next);
            if (after.IsWhiteSpace())
            {
                break;
            }

            maybe = MarkdownBlocks.SetextLevel(after.TrimStart(" \t").ToString()) > 0;
        }

        return maybe && Headings(text).Any(heading => heading.Start == start) ? start : -1;
    }

    /// <summary>The line starting at <paramref name="start"/> without its "\r", and where the next one starts (-1 at the text's end).</summary>
    private static ReadOnlySpan<char> LineAt(string text, int start, out int next)
    {
        var end = text.IndexOf('\n', start);
        next = end < 0 ? -1 : end + 1;
        return text.AsSpan(start, (end < 0 ? text.Length : end) - start).TrimEnd('\r');
    }

    /// <summary>The heading without its opening marks, trailing closing hashes and surrounding spaces.</summary>
    private static string HeadingText(ReadOnlySpan<char> line, int level)
    {
        var text = line[level..].Trim();
        var closing = text.Length;
        while (closing > 0 && text[closing - 1] == '#')
        {
            closing--;
        }

        if (closing < text.Length && (closing == 0 || text[closing - 1] is ' ' or '\t'))
        {
            text = text[..closing].TrimEnd();
        }

        return text.ToString();
    }

    // ---- links ----

    /// <summary>
    /// Inline links <c>[text](target)</c>, reference links <c>[text][ref]</c>, angle-bracketed addresses
    /// <c>&lt;https://…&gt;</c> and bare addresses starting with http:// or https://, in order; not images
    /// (<c>![alt](src)</c>) and nothing inside a code span.
    /// </summary>
    public static IReadOnlyList<Link> Links(string text)
    {
        var links = new List<Link>();
        foreach (var line in Lines(text))
        {
            if (line.Raw)
            {
                continue;
            }

            var s = line.Text;
            var inCode = false;
            var i = 0;
            while (i < s.Length)
            {
                var c = s[i];
                if (c == '`')
                {
                    inCode = !inCode;
                    i++;
                    continue;
                }

                if (inCode)
                {
                    i++;
                    continue;
                }

                if (c == '[' && (i == 0 || s[i - 1] != '!'))
                {
                    var close = Matching(s, i, '[', ']');
                    if (close > 0 && close + 1 < s.Length && s[close + 1] is '(' or '[')
                    {
                        var open = s[close + 1];
                        var end = Matching(s, close + 1, open, open == '(' ? ')' : ']');
                        if (end > 0)
                        {
                            links.Add(new Link(line.Start + i, line.Start + end + 1, s[(i + 1)..close].Trim(), s[(close + 2)..end].Trim()));
                            i = end + 1;
                            continue;
                        }
                    }
                }
                else if (c == '<')
                {
                    var end = s.IndexOf('>', i + 1);
                    if (end > 0 && IsAddress(s.AsSpan(i + 1, end - i - 1)))
                    {
                        var address = s[(i + 1)..end];
                        links.Add(new Link(line.Start + i, line.Start + end + 1, address, address));
                        i = end + 1;
                        continue;
                    }
                }
                else if ((i == 0 || char.IsWhiteSpace(s[i - 1]) || s[i - 1] is '(' or '"' or '\'') && StartsAddress(s.AsSpan(i)))
                {
                    var end = i;
                    while (end < s.Length && !char.IsWhiteSpace(s[end]) && s[end] is not ('<' or '>'))
                    {
                        end++;
                    }

                    while (end > i && s[end - 1] is '.' or ',' or ';' or ':' or '!' or '?' or ')' or '"' or '\'')
                    {
                        end--;
                    }

                    var address = s[i..end];
                    links.Add(new Link(line.Start + i, line.Start + end, address, address));
                    i = end;
                    continue;
                }

                i++;
            }
        }

        return links;
    }

    /// <summary>The first link starting after the caret; null when there is none.</summary>
    public static Element? NextLink(string text, int caret) => After(Links(text), Math.Clamp(caret, 0, text.Length));

    /// <summary>The last link ending at or before the caret, so that from inside a link it is the one before; null when there is none.</summary>
    public static Element? PreviousLink(string text, int caret)
    {
        var position = Math.Clamp(caret, 0, text.Length);
        Link? found = null;
        foreach (var link in Links(text))
        {
            if (link.End <= position)
            {
                found = link;
            }
        }

        return found;
    }

    private static bool StartsAddress(ReadOnlySpan<char> s) =>
        s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || s.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    private static bool IsAddress(ReadOnlySpan<char> s) =>
        (StartsAddress(s) || s.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)) && s.IndexOf(' ') < 0;

    /// <summary>The index of the bracket that closes the one at <paramref name="openIndex"/>, nesting counted; -1 when there is none.</summary>
    private static int Matching(string s, int openIndex, char open, char close)
    {
        var depth = 0;
        for (var i = openIndex; i < s.Length; i++)
        {
            if (s[i] == open)
            {
                depth++;
            }
            else if (s[i] == close && --depth == 0)
            {
                return i;
            }
        }

        return -1;
    }

    // ---- lists ----

    /// <summary>Every list item, at any depth, as <see cref="MarkdownBlocks"/> reads them: a bullet (<c>-</c>, <c>*</c>, <c>+</c>) or a number with <c>.</c> or <c>)</c>, then a blank or the end of the line, outside code.</summary>
    public static IReadOnlyList<ListItem> ListItems(string text) =>
        [.. Lines(text).Where(line => line.Item is not null).Select(line => line.Item!)];

    /// <summary>
    /// The lists of the text's first level: a list starts at an item outside every other item and goes on through the
    /// items after it at its level with the same kind of marker, with nothing of the text's own between them but blank
    /// lines (<see cref="MarkdownBlocks.SiblingAbove"/>); nested items and the items' other lines belong to it and are
    /// not counted. An item of another kind of marker, or one after a line of the text's own, starts the next list.
    /// </summary>
    public static IReadOnlyList<MarkdownList> Lists(string text)
    {
        var lines = Lines(text);
        var lists = new List<(int Line, List<ListItem> Items)>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Item is not { } item || lines[i].Items.Count != 1)
            {
                continue;
            }

            var above = MarkdownBlocks.SiblingAbove(lines, i);
            if (lists.Count > 0 && above >= 0 && lists[^1].Items[^1] == lines[above].Item && SameKind(lines[above].Item!, item))
            {
                lists[^1].Items.Add(item);
            }
            else
            {
                lists.Add((i, [item]));
            }
        }

        return [.. lists.Select(list => new MarkdownList(list.Items[0].Start, list.Items))];
    }

    /// <summary>The first list starting on a line after the caret's line; null when there is none.</summary>
    public static Element? NextList(string text, int caret) => After(Lists(text), LineStart(text, caret));

    /// <summary>The last list starting on a line before the caret's line; null when there is none.</summary>
    public static Element? PreviousList(string text, int caret) => Before(Lists(text), LineStart(text, caret));

    /// <summary>The first list item on a line after the caret's line; null when there is none.</summary>
    public static Element? NextListItem(string text, int caret) => After(ListItems(text), LineStart(text, caret));

    /// <summary>The last list item on a line before the caret's line; null when there is none.</summary>
    public static Element? PreviousListItem(string text, int caret) => Before(ListItems(text), LineStart(text, caret));

    /// <summary>Two bullets with the same character, or two numbers with the same delimiter.</summary>
    private static bool SameKind(ListItem a, ListItem b) =>
        char.IsAsciiDigit(a.Marker[0]) ? char.IsAsciiDigit(b.Marker[0]) && a.Marker[^1] == b.Marker[^1] : a.Marker == b.Marker;

    // ---- block quotes ----

    /// <summary>The block quotes: each run of lines starting with <c>&gt;</c> after at most three spaces.</summary>
    public static IReadOnlyList<BlockQuote> BlockQuotes(string text)
    {
        var quotes = new List<BlockQuote>();
        var lines = Lines(text);
        var index = 0;
        while (index < lines.Count)
        {
            if (QuoteText(lines[index]) is { } firstText)
            {
                quotes.Add(new BlockQuote(lines[index].Start, firstText));
                while (index < lines.Count && QuoteText(lines[index]) is not null)
                {
                    index++;
                }
            }
            else
            {
                index++;
            }
        }

        return quotes;
    }

    /// <summary>The first block quote starting on a line after the caret's line; null when there is none.</summary>
    public static Element? NextBlockQuote(string text, int caret) => After(BlockQuotes(text), LineStart(text, caret));

    /// <summary>The last block quote starting on a line before the caret's line; null when there is none.</summary>
    public static Element? PreviousBlockQuote(string text, int caret) => Before(BlockQuotes(text), LineStart(text, caret));

    /// <summary>The line's text without its quote marks when it is a quote line; null otherwise.</summary>
    private static string? QuoteText(BlockLine line)
    {
        if (line.Raw)
        {
            return null;
        }

        var trimmed = line.Text.TrimStart(' ');
        if (line.Text.Length - trimmed.Length > 3 || !trimmed.StartsWith('>'))
        {
            return null;
        }

        var content = trimmed.AsSpan(1);
        while (content.Length > 0 && content[0] is '>' or ' ')
        {
            content = content[1..];
        }

        return content.Trim().ToString();
    }

    // ---- tables ----

    /// <summary>The tables: a header line with cells between pipes, a delimiter row of dashes under it, then the body rows that have a pipe.</summary>
    public static IReadOnlyList<Table> Tables(string text)
    {
        var tables = new List<Table>();
        var lines = Lines(text);
        var index = 0;
        while (index + 1 < lines.Count)
        {
            var header = lines[index];
            var delimiter = lines[index + 1];
            var columns = header.Raw ? 0 : Cells(header.Text).Count;
            if (columns > 0 && !delimiter.Raw && IsDelimiterRow(delimiter.Text))
            {
                var rows = 1;
                var next = index + 2;
                while (next < lines.Count && !lines[next].Raw && lines[next].Text.Contains('|'))
                {
                    rows++;
                    next++;
                }

                tables.Add(new Table(header.Start, rows, columns));
                index = next;
            }
            else
            {
                index++;
            }
        }

        return tables;
    }

    /// <summary>The first table starting on a line after the caret's line; null when there is none.</summary>
    public static Element? NextTable(string text, int caret) => After(Tables(text), LineStart(text, caret));

    /// <summary>The last table starting on a line before the caret's line; null when there is none.</summary>
    public static Element? PreviousTable(string text, int caret) => Before(Tables(text), LineStart(text, caret));

    /// <summary>The cells of a table row, trimmed, an outer pipe on either side allowed; empty when the line has no pipe.</summary>
    private static List<string> Cells(string s)
    {
        if (!s.Contains('|'))
        {
            return [];
        }

        var row = s.Trim();
        if (row.StartsWith('|'))
        {
            row = row[1..];
        }

        if (row.EndsWith('|') && !row.EndsWith("\\|"))
        {
            row = row[..^1];
        }

        return row.Split('|').Select(c => c.Trim()).ToList();
    }

    private static bool IsDelimiterRow(string s)
    {
        var cells = Cells(s);
        return cells.Count > 0 && cells.All(c => c.Trim(':').Length > 0 && c.Trim(':').All(ch => ch == '-'));
    }

    // ---- paragraphs (Ctrl+P and Ctrl+Shift+P, batch K2, 2026-11-30) ----

    /// <summary>
    /// The start of the next paragraph after the caret's line, a paragraph as every text field has it (a run of lines
    /// up to a blank line, <see cref="TextUnits"/>, AX-8.19), said by its first line; null when there is none.
    /// </summary>
    public static Element? NextParagraph(string text, int caret)
    {
        var at = TextUnits.NextParagraph(text, caret);
        return at < text.Length && !TextUnits.IsBlank(text, at) ? new TextPlace(at, TextUnits.LineWords(text, at)) : null;
    }

    /// <summary>The start of the paragraph the caret is in when it is past it, else of the one before, as Ctrl+Shift+Up in a text field; null when there is none.</summary>
    public static Element? PreviousParagraph(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var at = TextUnits.PreviousParagraph(text, caret);
        return at < caret && !TextUnits.IsBlank(text, at) ? new TextPlace(at, TextUnits.LineWords(text, at)) : null;
    }

    // ---- by kind ----

    /// <summary>The next element of a kind from the caret, as the functions above; the level narrows headings, 0 for any.</summary>
    public static Element? Next(ElementKind kind, string text, int caret, int level = 0) => kind switch
    {
        ElementKind.Heading => NextHeading(text, caret, level),
        ElementKind.Link => NextLink(text, caret),
        ElementKind.List => NextList(text, caret),
        ElementKind.ListItem => NextListItem(text, caret),
        ElementKind.BlockQuote => NextBlockQuote(text, caret),
        ElementKind.Paragraph => NextParagraph(text, caret),
        _ => NextTable(text, caret),
    };

    /// <summary>The previous element of a kind from the caret, as the functions above.</summary>
    public static Element? Previous(ElementKind kind, string text, int caret, int level = 0) => kind switch
    {
        ElementKind.Heading => PreviousHeading(text, caret, level),
        ElementKind.Link => PreviousLink(text, caret),
        ElementKind.List => PreviousList(text, caret),
        ElementKind.ListItem => PreviousListItem(text, caret),
        ElementKind.BlockQuote => PreviousBlockQuote(text, caret),
        ElementKind.Paragraph => PreviousParagraph(text, caret),
        _ => PreviousTable(text, caret),
    };

    /// <summary>The kind as it is spoken when there is none: "No next heading level 2", "No previous list item".</summary>
    public static string Name(ElementKind kind, int level = 0) => kind switch
    {
        ElementKind.Heading => level > 0 ? $"heading level {level}" : "heading",
        ElementKind.Link => "link",
        ElementKind.List => "list",
        ElementKind.ListItem => "list item",
        ElementKind.BlockQuote => "block quote",
        ElementKind.Paragraph => "paragraph",
        _ => "table",
    };

    // ---- shared ----

    /// <summary>The lines as <see cref="MarkdownBlocks"/> reads them: code, front matter and comments marked, and the list items each line is inside.</summary>
    private static IReadOnlyList<BlockLine> Lines(string text) => MarkdownBlocks.Read(text);

    private static Element? After(IEnumerable<Element> elements, int position)
    {
        foreach (var element in elements)
        {
            if (element.Start > position)
            {
                return element;
            }
        }

        return null;
    }

    private static Element? Before(IEnumerable<Element> elements, int position)
    {
        Element? found = null;
        foreach (var element in elements)
        {
            if (element.Start < position)
            {
                found = element;
            }
        }

        return found;
    }

    private static int LineStart(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var newline = caret > 0 ? text.LastIndexOf('\n', caret - 1) : -1;
        return newline + 1;
    }
}
