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
    /// parent and are now under it), one level deeper or shallower. Deeper puts it under the item above it at its
    /// level, indented to where that item's words start (CommonMark's content column: two for "- ", three for "1. ",
    /// a tab after the marker to the next multiple of 4); an ordered item that becomes its new parent's first child is
    /// numbered 1, its "." or ")" kept, so that it is read as a list of its own (M1). Shallower puts it at its parent's
    /// indentation. Items up to three spaces apart in front of the words of the item above are of one level (L2). Said
    /// by the level it is at now, "Level 2"; on a line that is no list item, the first item of its level (nothing to go
    /// under), or an item of the first level, nothing. Only the columns in front of the item's own indentation change:
    /// each line's other blanks, and every character of a code block under the item, stay as they were (M6).
    /// </summary>
    public static MarkdownChange ListDepth(string text, int caret, bool deeper)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var items = MarkdownOutline.ListItems(text).ToDictionary(item => lines.IndexOf(item.Start));
        var line = lines.IndexOf(caret);
        if (!items.TryGetValue(line, out var item))
        {
            return Nothing(caret, "Not a list item: nothing changed");
        }

        int indent;
        var firstChild = false;
        if (deeper)
        {
            var aboveLine = SiblingAbove(lines, items, line, item);
            if (aboveLine < 0)
            {
                return Nothing(caret, "No item above it at its level to go under: nothing changed");
            }

            indent = items[aboveLine].Content;
            // No item between it and its new parent: it becomes the first child.
            firstChild = !items.Keys.Any(other => other > aboveLine && other < line);
        }
        else
        {
            if (ParentOf(lines, items, line, item) is not { } parent)
            {
                return Nothing(caret, "Level 1: nothing changed");
            }

            indent = parent.Indent;
        }

        var delta = indent - item.Indent;
        var contents = new List<string>(lines.Contents);
        var end = SubtreeEnd(lines, line, item);
        var code = CodeStarts(lines, items, line, end, item);
        for (var i = line; i < end; i++)
        {
            if (!lines.IsBlank(i))
            {
                contents[i] = Shift(contents[i], item.Indent, delta, code[i - line]);
            }
        }

        // An ordered item made the first child is numbered 1 (M1): "2." becomes "1.", "11)" becomes "1)".
        var oldLead = lines.Contents[line].Length - lines.Contents[line].TrimStart(' ', '\t').Length;
        var newLead = contents[line].Length - contents[line].TrimStart(' ', '\t').Length;
        var marker = item.Marker;
        if (firstChild && char.IsAsciiDigit(marker[0]) && marker[..^1] != "1")
        {
            var renumbered = "1" + marker[^1];
            contents[line] = contents[line][..newLead] + renumbered + contents[line][(newLead + marker.Length)..];
            marker = renumbered;
        }

        // The caret keeps its place in the item's words; from inside the indentation it stands at the marker, from
        // inside a marker that changed, at its end.
        var column = caret - lines.Starts[line];
        var newColumn = column <= oldLead ? newLead
            : column < oldLead + item.Marker.Length ? Math.Min(newLead + column - oldLead, newLead + marker.Length)
            : column - oldLead - item.Marker.Length + newLead + marker.Length;
        var level = Level(lines, items, line, indent);
        return Changed(text, lines.Join(contents), lines.StartIn(contents, line) + newColumn, $"Level {level}");
    }

    /// <summary>
    /// The line of the item above at the same level as <paramref name="item"/>: past blank lines, deeper items and
    /// lines indented further, the nearest item whose indentation is no deeper and whose words start after this one's
    /// indentation (CommonMark: up to three spaces in front of them is the same level, L2); -1 when its parent, a line
    /// of no more indentation that is no item, or the text's start comes first.
    /// </summary>
    private static int SiblingAbove(MarkdownSections.Lines lines, Dictionary<int, ListItem> items, int line, ListItem item)
    {
        for (var i = line - 1; i >= 0; i--)
        {
            if (lines.IsBlank(i))
            {
                continue;
            }

            if (items.TryGetValue(i, out var found))
            {
                if (found.Content <= item.Indent)
                {
                    return -1;
                }

                if (found.Indent <= item.Indent)
                {
                    return i;
                }

                continue;
            }

            if (MarkdownOutline.Indentation(lines.Contents[i]) <= item.Indent)
            {
                return -1;
            }
        }

        return -1;
    }

    /// <summary>The item above that this one is nested under: the nearest item whose words start at or before this one's indentation, before a line of less indentation that is no item.</summary>
    private static ListItem? ParentOf(MarkdownSections.Lines lines, Dictionary<int, ListItem> items, int line, ListItem item)
    {
        for (var i = line - 1; i >= 0; i--)
        {
            if (lines.IsBlank(i))
            {
                continue;
            }

            if (items.TryGetValue(i, out var found))
            {
                if (found.Content <= item.Indent)
                {
                    return found;
                }

                continue;
            }

            if (MarkdownOutline.Indentation(lines.Contents[i]) < item.Indent)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>The level of the item at <paramref name="line"/> once at <paramref name="indent"/>, counting the items above it is nested under (the lines above do not change).</summary>
    private static int Level(MarkdownSections.Lines lines, Dictionary<int, ListItem> items, int line, int indent)
    {
        var level = 1;
        for (var i = line - 1; i >= 0 && indent > 0; i--)
        {
            if (lines.IsBlank(i))
            {
                continue;
            }

            if (items.TryGetValue(i, out var found))
            {
                if (found.Content <= indent)
                {
                    level++;
                    indent = found.Indent;
                }

                continue;
            }

            if (MarkdownOutline.Indentation(lines.Contents[i]) < indent)
            {
                break;
            }
        }

        return level;
    }

    /// <summary>The line after the item's own lines: those indented to its words or further, and blank lines followed by more of them.</summary>
    private static int SubtreeEnd(MarkdownSections.Lines lines, int line, ListItem item)
    {
        var end = line + 1;
        for (var i = line + 1; i < lines.Count; i++)
        {
            if (lines.IsBlank(i))
            {
                continue;
            }

            if (MarkdownOutline.Indentation(lines.Contents[i]) < item.Content)
            {
                break;
            }

            end = i + 1;
        }

        return end;
    }

    /// <summary>
    /// For each of the moved lines, <paramref name="line"/> to <paramref name="end"/>: the column where the line's code
    /// starts when it is code, -1 when it is not (the third look at K3, H1). Found against the items of the moved lines,
    /// as CommonMark does, so that code under an item of any depth is code: a fence is indented up to three columns past
    /// the content column of the item it is under, and its inner lines' code starts at the fence's indentation; an
    /// indented code block is indented four columns or more past that content column, after a blank line or another
    /// block (never inside a paragraph), and its code starts four columns past it.
    /// </summary>
    private static int[] CodeStarts(MarkdownSections.Lines lines, Dictionary<int, ListItem> items, int line, int end, ListItem item)
    {
        var starts = new int[end - line];
        Array.Fill(starts, -1);
        // The content columns of the items the line is under, the moved item's at the bottom.
        var under = new Stack<int>();
        under.Push(item.Content);
        var paragraph = item.Text.Length > 0;
        // A fence opened on the item's own line ("- ```make") is the item's first block (the second look at 327a7a3c, H1).
        var fence = FenceRun(item.Text);
        var fenceColumn = item.Content;
        var fenceDepth = 1;
        paragraph &= fence.Length == 0;
        for (var i = line + 1; i < end; i++)
        {
            if (lines.IsBlank(i))
            {
                paragraph = false;
                continue;
            }

            var content = lines.Contents[i];
            var indent = MarkdownOutline.Indentation(content);
            while (under.Count > 1 && indent < under.Peek())
            {
                under.Pop();
            }

            var trimmed = content.TrimStart(' ', '\t');
            var relative = indent - under.Peek();
            if (fence.Length > 0 && under.Count >= fenceDepth)
            {
                if (relative <= 3 && trimmed.StartsWith(fence, StringComparison.Ordinal) && trimmed.TrimEnd().Trim(fence[0]).Length == 0)
                {
                    fence = string.Empty;
                }
                else
                {
                    starts[i - line] = fenceColumn;
                }

                continue;
            }

            // A fence ends with the item it is under.
            fence = string.Empty;
            if (relative >= 4 && !paragraph)
            {
                starts[i - line] = under.Peek() + 4;
                continue;
            }

            if (relative <= 3 && FenceRun(trimmed) is { Length: > 0 } run)
            {
                fence = run;
                fenceColumn = indent;
                fenceDepth = under.Count;
                paragraph = false;
                continue;
            }

            if (relative <= 3 && items.TryGetValue(i, out var nested))
            {
                under.Push(nested.Content);
                fence = FenceRun(nested.Text);
                fenceColumn = nested.Content;
                fenceDepth = under.Count;
                paragraph = nested.Text.Length > 0 && fence.Length == 0;
                continue;
            }

            paragraph = !trimmed.StartsWith('#');
        }

        return starts;
    }

    /// <summary>
    /// The run of three or more backticks or tildes that <paramref name="words"/> start with when they open a fence;
    /// empty otherwise. A backtick run followed by another backtick on the line is inline code, no fence (CommonMark).
    /// </summary>
    private static string FenceRun(string words)
    {
        if (words.Length == 0 || words[0] is not ('`' or '~'))
        {
            return string.Empty;
        }

        var run = words.Length - words.TrimStart(words[0]).Length;
        return run >= 3 && !(words[0] == '`' && words.IndexOf('`', run) >= 0) ? words[..run] : string.Empty;
    }

    /// <summary>
    /// A line with <paramref name="delta"/> columns of indentation put in (more than 0) or taken out at the column
    /// <paramref name="at"/>, the moved item's own indentation (M6): the spaces go in right there, and taking out removes
    /// the columns just in front of it, so that the blanks before and after keep their characters. Every tab of the
    /// leading blanks that ends past the column where the change starts is written as its spaces first (a tab counted to
    /// the next multiple of 4), since a tab after the columns put in or taken out would still end at the same multiple
    /// of 4 and the line would not move with the item (the last look at K2, M1: a tab-indented child left behind by a
    /// move of 3 columns); a line indented less than <paramref name="at"/> changes at the end of its blanks. On a code
    /// line (<paramref name="codeStart"/> 0 or more) only the tabs that start before its code are: from that column on,
    /// every character of the code stays as it was (M6; the third look at K3, H1: a Makefile's tab under an item of the
    /// second level). A tab that runs across the code's start column, part blank and part code, is kept when the move
    /// is a multiple of 4 columns and the tab is at or past <paramref name="at"/>, since it then ends at the same column
    /// relative to the code; after any other move it is written as its spaces, which show the same code in other bytes
    /// (the second look at 327a7a3c, L2).
    /// </summary>
    private static string Shift(string content, int at, int delta, int codeStart)
    {
        var from = Math.Max(0, at + Math.Min(0, delta));
        var line = TabsAsSpaces(content, from, codeStart < 0 ? int.MaxValue : codeStart, delta % 4 == 0 ? at : int.MaxValue);
        var index = IndexOfColumn(line, at);
        return delta > 0
            ? line[..index] + new string(' ', delta) + line[index..]
            : line[..IndexOfColumn(line, from)] + line[index..];
    }

    /// <summary>The line with every tab of its leading blanks that ends past <paramref name="column"/> and starts before <paramref name="until"/> written as its spaces, except one that runs across <paramref name="until"/> and starts at or past <paramref name="keepFrom"/>; the other tabs kept.</summary>
    private static string TabsAsSpaces(string content, int column, int until, int keepFrom)
    {
        var written = new System.Text.StringBuilder();
        var at = 0;
        var i = 0;
        for (; i < content.Length && content[i] is ' ' or '\t'; i++)
        {
            var next = MarkdownOutline.Column(at, content[i]);
            var across = next > until && at >= keepFrom;
            written.Append(content[i] == '\t' && next > column && at < until && !across ? new string(' ', next - at) : content[i].ToString());
            at = next;
        }

        return written.Append(content, i, content.Length - i).ToString();
    }

    /// <summary>The index of the character at <paramref name="column"/> in the line's leading blanks, or of the first that is no blank when they end before it.</summary>
    private static int IndexOfColumn(string content, int column)
    {
        var i = 0;
        var at = 0;
        while (i < content.Length && content[i] is ' ' or '\t' && at < column)
        {
            at = MarkdownOutline.Column(at, content[i]);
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
