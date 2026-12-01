namespace AxKit.Core;

/// <summary>
/// axDown's moves (docs/axDown/SPEC.md AD-12.7, the maintainer's rules of 2026-11-30, batch K2): Alt with an arrow acts
/// on the unit, the logical line or the list item; Alt+Shift with an arrow on its parent, the heading section
/// (<see cref="MarkdownSections"/>); Alt with Page Up or Page Down moves the unit to the start or the end of its
/// parent, Alt+Shift with them the parent first or last among its own. Each is a pure function from the text and the
/// caret or the selection to one <see cref="MarkdownChange"/>: the characters that changed, where the caret stands
/// after, in what it was in, and the one sentence said ("Moved below line 12", "Moved below the heading Results",
/// "Level 3"). Where nothing can move, the change is of no characters, the sentence says why and the edge sound comes
/// with it. The line breaks stay where they were, so a last line without one keeps that, and a text's CRLF or LF is
/// never mixed by a move. Tested in <c>MarkdownMoveTests</c>.
/// </summary>
public static class MarkdownMove
{
    // ---- the line, Alt+Up and Alt+Down ----

    /// <summary>
    /// Alt+Up: the caret's logical line, or every line the selection touches, moved above the line before it; the
    /// caret moves with it, and a selection stays on what it held. "Moved above line 12", the passed line's number
    /// now; at the first line, or at the top of the fenced code block the lines are in, nothing.
    /// </summary>
    public static MarkdownChange LineUp(string text, int start, int length)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var (first, last) = Touched(lines, text, start, length);
        if (first == 0)
        {
            return Nothing(start, "The first line: nothing moved");
        }

        if (LeavesCode(MarkdownOutline.CodeBlocks(text), first, last, first - 1))
        {
            return Nothing(start, "The top of the code block: nothing moved");
        }

        var order = Order(lines.Count);
        var passed = order[first - 1];
        order.RemoveAt(first - 1);
        order.Insert(last, passed);
        return MovedLines(text, lines, order, start, length, first, last, first - 1, $"{Count(first, last)}above line {last + 1}");
    }

    /// <summary>Alt+Down: the line or the lines moved below the line after them. "Moved below line 12"; at the last line, or at the bottom of their code block, nothing.</summary>
    public static MarkdownChange LineDown(string text, int start, int length)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var (first, last) = Touched(lines, text, start, length);
        if (last == lines.Count - 1)
        {
            return Nothing(start, "The last line: nothing moved");
        }

        if (LeavesCode(MarkdownOutline.CodeBlocks(text), first, last, last + 1))
        {
            return Nothing(start, "The bottom of the code block: nothing moved");
        }

        var order = Order(lines.Count);
        var passed = order[last + 1];
        order.RemoveAt(last + 1);
        order.Insert(first, passed);
        return MovedLines(text, lines, order, start, length, first, last, first + 1, $"{Count(first, last)}below line {first + 1}");
    }

    /// <summary>Whether the lines from <paramref name="first"/> to <paramref name="last"/> are inside one fenced code block and the line they would pass is not: a line is never taken out of its code block (L4).</summary>
    private static bool LeavesCode(int[] code, int first, int last, int passed) =>
        code[first] >= 0 && code[first] == code[last] && code[passed] != code[first];

    // ---- the line to the edge of its section, Alt+Page Up and Alt+Page Down ----

    /// <summary>
    /// Alt+Page Up (<paramref name="toEnd"/> false) or Alt+Page Down: the line or the lines moved to the top or the
    /// bottom of the part of the heading section they are in, the lines under its heading up to the next heading of
    /// any level, so that they stay under the same heading: above its first line with text, or below its last. Lines
    /// inside a fenced code block go to the top or the bottom of the block's own lines, never out of it (L4). On a
    /// heading line, nothing (Alt+Shift with Page Up or Page Down moves the section).
    /// </summary>
    public static MarkdownChange LineToEdge(string text, int start, int length, bool toEnd)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var headings = MarkdownSections.Headings(text, lines);
        var (first, last) = Touched(lines, text, start, length);
        if (headings.Any(heading => heading.Line >= first && heading.Line <= last))
        {
            return Nothing(start, "On a heading: nothing moved");
        }

        // The part: from the line after the nearest heading above to the next heading below, of any level; inside a
        // code block, the block's own lines between its fences; inside front matter or a comment, its own lines between
        // its opening and closing lines (the last look at K2, L1).
        int partStart, partEnd;
        string where;
        var raw = MarkdownOutline.RawBlocks(text);
        if (raw[first].Block >= 0 && raw[first].Block == raw[last].Block)
        {
            partStart = first;
            while (partStart > 0 && raw[partStart - 1].Block == raw[first].Block)
            {
                partStart--;
            }

            partEnd = last + 1;
            while (partEnd < lines.Count && raw[partEnd].Block == raw[first].Block)
            {
                partEnd++;
            }

            where = $"of the {raw[first].Name}";
        }
        else
        {
            var above = headings.FindLast(heading => heading.Line < first);
            var below = headings.Find(heading => heading.Line > last);
            partStart = above is null ? 0 : above.Line + 1;
            partEnd = below?.Line ?? lines.Count;
            where = above is null ? "of the text before the first heading" : $"of the section {above.Text}";
        }

        // The edge: the part's first or last line with text outside the lines that move.
        var order = Order(lines.Count);
        var block = order.GetRange(first, last - first + 1);
        int to;
        if (!toEnd)
        {
            var edge = partStart;
            while (edge < first && lines.IsBlank(edge))
            {
                edge++;
            }

            if (edge >= first)
            {
                return Nothing(start, $"At the top {where}: nothing moved");
            }

            to = edge;
        }
        else
        {
            var edge = partEnd;
            while (edge > last + 1 && lines.IsBlank(edge - 1))
            {
                edge--;
            }

            if (edge <= last + 1)
            {
                return Nothing(start, $"At the bottom {where}: nothing moved");
            }

            // After the removal of the block the place moves up by its size.
            to = edge - block.Count;
        }

        order.RemoveRange(first, block.Count);
        order.InsertRange(to, block);
        return MovedLines(text, lines, order, start, length, first, last, to, $"Moved to the {(toEnd ? "bottom" : "top")} {where}");
    }

    // ---- the heading section, Alt+Shift+Up and Down, Alt+Shift+Page Up and Down ----

    /// <summary>
    /// Alt+Shift+Up (<paramref name="direction"/> -1) or Alt+Shift+Down (1): the heading section the caret is in, with
    /// everything it holds, moved past the previous or the next section of the same level under the same parent,
    /// never into a deeper level and never out of its parent. "Moved below the heading Results"; with no such section
    /// that way, or before the first heading, nothing.
    /// </summary>
    public static MarkdownChange Section(string text, int caret, int direction) =>
        MoveSection(text, caret, (index, count) => index + direction, toEdge: false, direction > 0);

    /// <summary>
    /// Alt+Shift+Page Up (<paramref name="toEnd"/> false) or Alt+Shift+Page Down: the heading section moved first or
    /// last among the sections of its level under the same parent. "Moved first, above the heading Install".
    /// </summary>
    public static MarkdownChange SectionToEdge(string text, int caret, bool toEnd) =>
        MoveSection(text, caret, (_, count) => toEnd ? count - 1 : 0, toEdge: true, toEnd);

    /// <summary>
    /// A section moved among its siblings to the place <paramref name="target"/> gives from its own place and their
    /// number. Each sibling's blank lines after its last line with text stay where they are, between the sections, so
    /// that the spacing of the text does not move with them.
    /// </summary>
    private static MarkdownChange MoveSection(string text, int caret, Func<int, int, int> target, bool toEdge, bool down)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var headings = MarkdownSections.Headings(text, lines);
        var line = lines.IndexOf(caret);
        var (heading, _, _) = MarkdownSections.SectionOf(headings, lines.Count, line);
        if (heading is null)
        {
            return Nothing(caret, "Not under a heading: nothing moved");
        }

        // The parent's range: from the heading of a higher level above to the next one below (the whole text for none).
        var at = headings.IndexOf(heading);
        var parent = headings.FindLastIndex(at, other => other.Level < heading.Level);
        var parentEnd = headings.FindIndex(at, other => other.Level < heading.Level);
        var rangeEnd = parentEnd < 0 ? lines.Count : headings[parentEnd].Line;
        var siblings = headings
            .Where(other => other.Level == heading.Level && other.Line > (parent < 0 ? -1 : headings[parent].Line) && other.Line < rangeEnd)
            .ToList();
        var index = siblings.IndexOf(heading);
        var to = target(index, siblings.Count);
        if (to < 0 || to >= siblings.Count || to == index)
        {
            return Nothing(caret, $"The {(down ? "last" : "first")} of its level here: nothing moved");
        }

        // Each sibling: its lines with text (the core) and the blank lines after them (the gap).
        var cores = new List<(int Start, int End)>();
        var gaps = new List<(int Start, int End)>();
        for (var i = 0; i < siblings.Count; i++)
        {
            var start = siblings[i].Line;
            var end = i + 1 < siblings.Count ? siblings[i + 1].Line : rangeEnd;
            var core = MarkdownSections.CoreEnd(lines, start, end);
            cores.Add((start, core));
            gaps.Add((core, end));
        }

        var places = Enumerable.Range(0, siblings.Count).ToList();
        places.RemoveAt(index);
        places.Insert(to, index);
        var order = Order(lines.Count);
        var rebuilt = new List<int>();
        var newStart = 0;
        for (var i = 0; i < places.Count; i++)
        {
            if (places[i] == index)
            {
                newStart = siblings[0].Line + rebuilt.Count;
            }

            rebuilt.AddRange(order.GetRange(cores[places[i]].Start, cores[places[i]].End - cores[places[i]].Start));
            rebuilt.AddRange(order.GetRange(gaps[i].Start, gaps[i].End - gaps[i].Start));
        }

        order.RemoveRange(siblings[0].Line, rebuilt.Count);
        order.InsertRange(siblings[0].Line, rebuilt);
        // The heading passed last is the one at the place the section took: above it going up, below it going down.
        var passed = siblings[to].Text;
        var said = (toEdge, down) switch
        {
            (true, false) => $"Moved first, above the heading {passed}",
            (true, true) => $"Moved last, below the heading {passed}",
            (false, false) => $"Moved above the heading {passed}",
            _ => $"Moved below the heading {passed}",
        };

        // The caret in the line it was in; from a blank line after the section's words, at the end of its last line.
        var own = cores[index];
        var (caretLine, column) = line < own.End
            ? (line, caret - lines.Starts[line])
            : (own.End - 1, lines.Contents[own.End - 1].Length);
        return Moved(text, lines, order, caretLine, column, heading.Line, newStart, said);
    }

    // ---- the list item's depth, Alt+Right and Alt+Left ----

    /// <summary>
    /// Alt+Right (<paramref name="deeper"/> true) or Alt+Left: the list item the caret is on, with the lines under it
    /// (its own nested items, its continuation lines and, going shallower, the siblings after it, which were under its
    /// parent and are now under it), one level deeper or shallower. The items, their levels and the code under them are
    /// <see cref="MarkdownBlocks"/>' reading, the outline's own (batch K3d). Deeper puts it under the item above it at
    /// its level, indented to where that item's words start (CommonMark's content column: two for "- ", three for "1. ",
    /// a tab after the marker to the next multiple of 4); an ordered item that becomes its new parent's first child is
    /// numbered 1, its "." or ")" kept, so that it is read as a list of its own (M1). Shallower puts it at its parent's
    /// indentation. Items up to three spaces apart in front of the words of the item above are of one level (L2). Said
    /// by the level it is at now, "Level 2"; on a line that is no list item, the first item of its level (nothing to go
    /// under), or an item of the first level, nothing. Only the structural blanks change (<see cref="Shift"/>): every
    /// content column moves by the move's columns, and every character of a code block under the item from where its
    /// code starts stays as it was (M6).
    /// </summary>
    public static MarkdownChange ListDepth(string text, int caret, bool deeper)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var read = MarkdownBlocks.Read(text);
        var line = lines.IndexOf(caret);
        if (read[line].Item is not { } item)
        {
            return Nothing(caret, "Not a list item: nothing changed");
        }

        int indent;
        int level;
        var firstChild = false;
        if (deeper)
        {
            var aboveLine = MarkdownBlocks.SiblingAbove(read, line);
            if (aboveLine < 0)
            {
                return Nothing(caret, "No item above it at its level to go under: nothing changed");
            }

            indent = read[aboveLine].Item!.Content;
            // No item between it and its new parent: it becomes the first child.
            firstChild = !read.Skip(aboveLine + 1).Take(line - aboveLine - 1).Any(other => other.Item is not null);
            level = read[line].Items.Count + 1;
        }
        else
        {
            if (read[line].Parent < 0)
            {
                return Nothing(caret, "Level 1: nothing changed");
            }

            indent = read[read[line].Parent].Item!.Indent;
            level = read[line].Items.Count - 1;
        }

        var delta = indent - item.Indent;
        var contents = new List<string>(lines.Contents);
        var end = SubtreeEnd(read, line);
        for (var i = line; i < end; i++)
        {
            // An empty line, and a blank one outside code, keep their characters; a blank line of code moves with the
            // code, its blanks past the code's start being code (the look at 277fd6ba, L2).
            if (contents[i].Length > 0 && (!read[i].Blank || read[i].Code != LineCode.None))
            {
                contents[i] = Shift(contents[i], read[i], item.Indent, delta);
            }
        }

        // An ordered item made the first child is numbered 1 (M1): "2." becomes "1.", "11)" becomes "1)".
        var oldLead = LeadEnd(lines.Contents[line]);
        var newLead = LeadEnd(contents[line]);
        var marker = item.Marker;
        if (firstChild && char.IsAsciiDigit(marker[0]) && marker[..^1] != "1")
        {
            var renumbered = "1" + marker[^1];
            contents[line] = contents[line][..newLead] + renumbered + contents[line][(newLead + marker.Length)..];
            marker = renumbered;
        }

        // The caret keeps its place in the item's words; from inside the indentation it stands at the marker, from
        // inside a marker that changed, at its end, from the blanks after the marker as far in, up to the words.
        var oldWords = WordsIndex(lines.Contents[line], oldLead + item.Marker.Length);
        var newWords = WordsIndex(contents[line], newLead + marker.Length);
        var column = caret - lines.Starts[line];
        var newColumn = column <= oldLead ? newLead
            : column < oldLead + item.Marker.Length ? Math.Min(newLead + column - oldLead, newLead + marker.Length)
            : column >= oldWords ? column - oldWords + newWords
            : Math.Min(newLead + marker.Length + column - oldLead - item.Marker.Length, newWords);
        return Changed(text, lines.Join(contents), lines.StartIn(contents, line) + newColumn, $"Level {level}");
    }

    /// <summary>The line after the item's own lines: the last line with text, or of code, that the reading puts inside the item, and one.</summary>
    private static int SubtreeEnd(IReadOnlyList<BlockLine> read, int line)
    {
        var end = line + 1;
        for (var i = line + 1; i < read.Count; i++)
        {
            if (read[i].Blank && read[i].Code == LineCode.None)
            {
                continue;
            }

            if (!read[i].Items.Contains(line))
            {
                break;
            }

            end = i + 1;
        }

        return end;
    }

    /// <summary>
    /// A line with <paramref name="delta"/> columns of indentation put in (more than 0) or taken out at the column
    /// <paramref name="at"/>, the moved item's own indentation (M6): the spaces go in right there, and taking out removes
    /// the columns just in front of it. Its structural blanks are written as spaces of their present width first (a
    /// tab counted to the next multiple of 4) wherever they end past the column where the change starts: the leading
    /// blanks of every line and, on an item's own line, the blanks between its marker and its words, so that every
    /// content column moves by exactly <paramref name="delta"/> (a tab after the columns put in would still end at the
    /// same multiple of 4: the last look at K2, M1, a tab-indented child; the look at 277fd6ba, H1, a tab after the
    /// marker). On a line of code (<see cref="BlockLine.CodeStart"/> 0 or more) only the blanks in front of where its
    /// code starts are: from that column on, every character of the code stays as it was (M6; the third look at K3,
    /// H1). A tab that runs across the code's start column, part blank and part code, is kept when the move is a
    /// multiple of 4 columns and the tab is at or past <paramref name="at"/>, since it then ends at the same column
    /// relative to the code; after any other move it is written as its spaces, which show the same code in other bytes
    /// (the second look at 327a7a3c, L2). A line indented less than <paramref name="at"/> changes at the end of its
    /// leading blanks.
    /// </summary>
    private static string Shift(string content, BlockLine read, int at, int delta)
    {
        var from = Math.Max(0, at + Math.Min(0, delta));
        var stop = LeadEnd(content);
        if (read.Item is { } item)
        {
            stop = WordsIndex(content, stop + item.Marker.Length);
        }

        var line = TabsAsSpaces(content, stop, from, read.CodeStart < 0 ? int.MaxValue : read.CodeStart, delta % 4 == 0 ? at : int.MaxValue);
        var index = IndexOfColumn(line, at);
        return delta > 0
            ? line[..index] + new string(' ', delta) + line[index..]
            : line[..IndexOfColumn(line, from)] + line[index..];
    }

    /// <summary>
    /// The line with every tab among its first <paramref name="stop"/> characters that ends past
    /// <paramref name="column"/> and starts before <paramref name="until"/> written as its spaces, except one that runs
    /// across <paramref name="until"/> and starts at or past <paramref name="keepFrom"/>; the other characters kept (a
    /// marker's character counts one column).
    /// </summary>
    private static string TabsAsSpaces(string content, int stop, int column, int until, int keepFrom)
    {
        var written = new System.Text.StringBuilder();
        var at = 0;
        for (var i = 0; i < stop; i++)
        {
            var next = content[i] is ' ' or '\t' ? MarkdownBlocks.Column(at, content[i]) : at + 1;
            var across = next > until && at >= keepFrom;
            written.Append(content[i] == '\t' && next > column && at < until && !across ? new string(' ', next - at) : content[i].ToString());
            at = next;
        }

        return written.Append(content, stop, content.Length - stop).ToString();
    }

    /// <summary>The index of the character at <paramref name="column"/> in the line's leading blanks, or of the first that is no blank when they end before it.</summary>
    private static int IndexOfColumn(string content, int column)
    {
        var i = 0;
        var at = 0;
        while (i < content.Length && content[i] is ' ' or '\t' && at < column)
        {
            at = MarkdownBlocks.Column(at, content[i]);
            i++;
        }

        return i;
    }

    /// <summary>The index of a line's first character that is no blank (its length when it has none).</summary>
    private static int LeadEnd(string content) => content.Length - content.TrimStart(' ', '\t').Length;

    /// <summary>The index of the first character that is no blank from <paramref name="from"/> on: an item's words, past its marker.</summary>
    private static int WordsIndex(string content, int from)
    {
        var i = Math.Min(from, content.Length);
        while (i < content.Length && content[i] is ' ' or '\t')
        {
            i++;
        }

        return i;
    }

    // ---- shared ----

    /// <summary>The lines a caret or a selection touches; a selection that ends at the start of a line does not touch that line.</summary>
    private static (int First, int Last) Touched(MarkdownSections.Lines lines, string text, int start, int length)
    {
        start = Math.Clamp(start, 0, text.Length);
        var end = Math.Clamp(start + Math.Max(0, length), start, text.Length);
        var first = lines.IndexOf(start);
        var last = lines.IndexOf(end);
        if (end > start && last > first && lines.Starts[last] == end)
        {
            last--;
        }

        return (first, last);
    }

    private static List<int> Order(int count) => [.. Enumerable.Range(0, count)];

    private static string Count(int first, int last) => last > first ? $"{last - first + 1} lines moved " : "Moved ";

    /// <summary>
    /// The text with its lines in <paramref name="order"/> (indexes of the old lines); the caret at its column in the
    /// line it was in, <paramref name="line"/>, of a block that started at line <paramref name="from"/> and starts at
    /// <paramref name="to"/> now.
    /// </summary>
    private static MarkdownChange Moved(string text, MarkdownSections.Lines lines, List<int> order, int line, int column, int from, int to, string said)
    {
        var contents = order.Select(index => lines.Contents[index]).ToList();
        var newLine = to + (line - from);
        return Changed(text, lines.Join(contents), lines.StartIn(contents, newLine) + Math.Min(column, contents[newLine].Length), said);
    }

    /// <summary>
    /// The text with the lines <paramref name="first"/> to <paramref name="last"/> moved to start at line
    /// <paramref name="to"/> (<paramref name="order"/>, indexes of the old lines); the caret, or the selection from
    /// <paramref name="start"/> of <paramref name="length"/> characters, on the same characters of the moved lines (L1):
    /// a selection that ended at the start of the line after them ends after their last line's break in its new place.
    /// </summary>
    private static MarkdownChange MovedLines(string text, MarkdownSections.Lines lines, List<int> order, int start, int length, int first, int last, int to, string said)
    {
        start = Math.Clamp(start, 0, text.Length);
        var contents = order.Select(index => lines.Contents[index]).ToList();
        var newStart = lines.StartIn(contents, to) + Math.Min(start - lines.Starts[first], contents[to].Length);
        var change = Changed(text, lines.Join(contents), newStart, said);
        var end = Math.Clamp(start + Math.Max(0, length), start, text.Length);
        if (end == start)
        {
            return change;
        }

        var newLast = to + (last - first);
        var lastEnd = lines.Starts[last] + lines.Contents[last].Length;
        var newEnd = end > lastEnd
            ? lines.StartIn(contents, newLast) + contents[newLast].Length + lines.Breaks[newLast].Length
            : lines.StartIn(contents, newLast) + (end - lines.Starts[last]);
        return change with { Selected = newEnd - newStart };
    }

    /// <summary>The change from <paramref name="before"/> to <paramref name="after"/>: the characters between their common start and their common end.</summary>
    private static MarkdownChange Changed(string before, string after, int caret, string said)
    {
        var prefix = 0;
        var most = Math.Min(before.Length, after.Length);
        while (prefix < most && before[prefix] == after[prefix])
        {
            prefix++;
        }

        var suffix = 0;
        while (suffix < most - prefix && before[before.Length - 1 - suffix] == after[after.Length - 1 - suffix])
        {
            suffix++;
        }

        return new MarkdownChange(prefix, before.Length - prefix - suffix, after[prefix..(after.Length - suffix)], caret, said);
    }

    private static MarkdownChange Nothing(int caret, string said) => new(caret, 0, string.Empty, caret, said, Edge: true);
}
