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
    /// caret moves with it. "Moved above line 12", the passed line's number now; at the first line, nothing.
    /// </summary>
    public static MarkdownChange LineUp(string text, int start, int length)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var (first, last) = Touched(lines, text, start, length);
        if (first == 0)
        {
            return Nothing(start, "The first line: nothing moved");
        }

        var order = Order(lines.Count);
        var passed = order[first - 1];
        order.RemoveAt(first - 1);
        order.Insert(last, passed);
        var (line, column) = Caret(lines, text, start);
        return Moved(text, lines, order, line, column, first, first - 1, $"{Count(first, last)}above line {last + 1}");
    }

    /// <summary>Alt+Down: the line or the lines moved below the line after them. "Moved below line 12"; at the last line, nothing.</summary>
    public static MarkdownChange LineDown(string text, int start, int length)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var (first, last) = Touched(lines, text, start, length);
        if (last == lines.Count - 1)
        {
            return Nothing(start, "The last line: nothing moved");
        }

        var order = Order(lines.Count);
        var passed = order[last + 1];
        order.RemoveAt(last + 1);
        order.Insert(first, passed);
        var (line, column) = Caret(lines, text, start);
        return Moved(text, lines, order, line, column, first, first + 1, $"{Count(first, last)}below line {first + 1}");
    }

    // ---- the line to the edge of its section, Alt+Page Up and Alt+Page Down ----

    /// <summary>
    /// Alt+Page Up (<paramref name="toEnd"/> false) or Alt+Page Down: the line or the lines moved to the top or the
    /// bottom of the part of the heading section they are in, the lines under its heading up to the next heading of
    /// any level, so that they stay under the same heading: above its first line with text, or below its last. On a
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

        // The part: from the line after the nearest heading above to the next heading below, of any level.
        var above = headings.FindLast(heading => heading.Line < first);
        var below = headings.Find(heading => heading.Line > last);
        var partStart = above is null ? 0 : above.Line + 1;
        var partEnd = below?.Line ?? lines.Count;
        var where = above is null ? "of the text before the first heading" : $"of the section {above.Text}";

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
        var (line, column) = Caret(lines, text, start);
        return Moved(text, lines, order, line, column, first, to, $"Moved to the {(toEnd ? "bottom" : "top")} {where}");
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
    /// (its own nested items and continuation lines), one level deeper or shallower. Deeper puts it under the item
    /// above it at its level, indented to where that item's words start, the list's own indent unit (two for "- ",
    /// three for "1. "); shallower puts it at its parent's indentation. Said by the level it is at now, "Level 2";
    /// on a line that is no list item, the first item of its level (nothing to go under), or an item at the left
    /// edge, nothing. Indentation the move rewrites is written in spaces.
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
        if (deeper)
        {
            var above = Above(lines, items, line, item.Indent);
            if (above is null || above.Indent != item.Indent)
            {
                return Nothing(caret, "No item above it at its level to go under: nothing changed");
            }

            indent = WordsColumn(lines.Contents[lines.IndexOf(above.Start)], above);
        }
        else
        {
            if (item.Indent == 0)
            {
                return Nothing(caret, "Level 1: nothing changed");
            }

            indent = ParentOf(lines, items, line, item.Indent)?.Indent ?? 0;
        }

        var delta = indent - item.Indent;
        var contents = new List<string>(lines.Contents);
        var end = SubtreeEnd(lines, line, item.Indent);
        for (var i = line; i < end; i++)
        {
            if (!lines.IsBlank(i))
            {
                var old = contents[i];
                var words = old.TrimStart(' ', '\t');
                contents[i] = new string(' ', Math.Max(0, Indentation(old) + delta)) + words;
            }
        }

        // The caret keeps its place in the item's words; from inside the indentation it stands at the marker.
        var oldLead = lines.Contents[line].Length - lines.Contents[line].TrimStart(' ', '\t').Length;
        var newLead = contents[line].Length - contents[line].TrimStart(' ', '\t').Length;
        var column = caret - lines.Starts[line];
        var newColumn = column <= oldLead ? newLead : column - oldLead + newLead;
        var level = Level(lines, contents, items, line, indent);
        return Changed(text, lines.Join(contents), lines.StartIn(contents, line) + newColumn, $"Level {level}");
    }

    /// <summary>The nearest list item above at an indentation no deeper than <paramref name="indent"/>, past blank and deeper lines; null when a line of less indentation that is no item, or the text's start, comes first.</summary>
    private static ListItem? Above(MarkdownSections.Lines lines, Dictionary<int, ListItem> items, int line, int indent)
    {
        for (var i = line - 1; i >= 0; i--)
        {
            if (lines.IsBlank(i))
            {
                continue;
            }

            if (items.TryGetValue(i, out var found) && found.Indent <= indent)
            {
                return found;
            }

            if (Indentation(lines.Contents[i]) <= indent)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>The item above that this one is nested under: the nearest item of less indentation, before a line of less indentation that is no item.</summary>
    private static ListItem? ParentOf(MarkdownSections.Lines lines, Dictionary<int, ListItem> items, int line, int indent)
    {
        for (var i = line - 1; i >= 0; i--)
        {
            if (lines.IsBlank(i))
            {
                continue;
            }

            var at = Indentation(lines.Contents[i]);
            if (at < indent)
            {
                return items.TryGetValue(i, out var found) ? found : null;
            }
        }

        return null;
    }

    /// <summary>The level of the item at <paramref name="line"/> with <paramref name="indent"/>, counting the items it is nested under in the changed lines.</summary>
    private static int Level(MarkdownSections.Lines lines, List<string> contents, Dictionary<int, ListItem> items, int line, int indent)
    {
        var level = 1;
        for (var i = line - 1; i >= 0 && indent > 0; i--)
        {
            if (string.IsNullOrWhiteSpace(contents[i]))
            {
                continue;
            }

            var at = Indentation(contents[i]);
            if (at < indent)
            {
                if (!items.ContainsKey(i))
                {
                    break;
                }

                level++;
                indent = at;
            }
        }

        return level;
    }

    /// <summary>The line after the item's own lines: those indented deeper than it, and blank lines followed by more of them.</summary>
    private static int SubtreeEnd(MarkdownSections.Lines lines, int line, int indent)
    {
        var end = line + 1;
        for (var i = line + 1; i < lines.Count; i++)
        {
            if (lines.IsBlank(i))
            {
                continue;
            }

            if (Indentation(lines.Contents[i]) <= indent)
            {
                break;
            }

            end = i + 1;
        }

        return end;
    }

    /// <summary>The column where an item's words start: its indentation, its marker and the blanks after it (at least one).</summary>
    private static int WordsColumn(string content, ListItem item)
    {
        var lead = content.Length - content.TrimStart(' ', '\t').Length;
        var at = lead + item.Marker.Length;
        var blanks = 0;
        while (at + blanks < content.Length && content[at + blanks] == ' ')
        {
            blanks++;
        }

        return item.Indent + item.Marker.Length + Math.Max(1, blanks);
    }

    /// <summary>A line's indentation in columns, a tab four, as <see cref="MarkdownOutline"/> counts it.</summary>
    private static int Indentation(string content)
    {
        var columns = 0;
        foreach (var c in content)
        {
            if (c == ' ')
            {
                columns++;
            }
            else if (c == '\t')
            {
                columns += 4;
            }
            else
            {
                break;
            }
        }

        return columns;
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

    /// <summary>The caret's line and its column in it.</summary>
    private static (int Line, int Column) Caret(MarkdownSections.Lines lines, string text, int caret)
    {
        var line = lines.IndexOf(Math.Clamp(caret, 0, text.Length));
        return (line, Math.Clamp(caret, 0, text.Length) - lines.Starts[line]);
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
