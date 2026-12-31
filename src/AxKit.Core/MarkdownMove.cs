namespace AxKit.Core;

/// <summary>
/// axDown's moves (docs/axDown/SPEC.md AD-12.7, the maintainer's rules of 2026-11-30): Alt with an arrow acts
/// on the unit, the logical line, or for Right and Left the line's unit by what it is, a plain line, a list item or a
/// heading with its section (<see cref="Depth"/>); Alt+Shift with Up and Down on its parent, the heading section
/// (<see cref="MarkdownSections"/>); Alt with Page Up or Page Down moves the unit to the start or the end of its
/// parent, Alt+Shift with them the parent first or last among its own. Each is a pure function from the text and the
/// caret or the selection to one <see cref="MarkdownChange"/>: the characters that changed, where the caret stands
/// after, in what it was in, and the one sentence said ("Moved below line 12", "Moved below the heading Results",
/// "Level 3"). Where nothing can move, the change is of no characters, the sentence says why and the edge sound comes
/// with it. The line breaks stay where they were, so a last line without one keeps that, and a text's CRLF or LF is
/// never mixed by a move. Every result is read again by <see cref="MarkdownMoveCheck"/> before it is given, and a move
/// that would change what the text means is refused, with the reason said. Tested in <c>MarkdownMoveTests</c>.
/// </summary>
public static class MarkdownMove
{
    // ---- the line, Alt+Up and Alt+Down ----

    /// <summary>
    /// Alt+Up: the caret's logical line, or every line the selection touches, moved above the line before it; the
    /// caret moves with it, and a selection stays on what it held. "Moved above line 12", the passed line's number
    /// now; at the first line, or at the top of the fenced code block the lines are in, nothing. A setext heading's
    /// lines, its words and its underline, move and are passed as one.
    /// </summary>
    public static MarkdownChange LineUp(string text, int start, int length)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var read = MarkdownBlocks.Read(text);
        var headings = MarkdownSections.Headings(read);
        var touched = Touched(lines, text, start, length);
        var (first, last) = Whole(headings, touched);
        if (first == 0)
        {
            return Nothing(start, "The first line: nothing moved");
        }

        if (LeavesCode(read, first, last, first - 1))
        {
            return Nothing(start, "The top of the code block: nothing moved");
        }

        MarkdownChange Pass(int from, int named)
        {
            var order = Order(lines.Count);
            var passed = order.GetRange(from, first - from);
            order.RemoveRange(from, passed.Count);
            order.InsertRange(last - passed.Count + 1, passed);
            return MovedLines(text, lines, read, order, start, length, first, last, from, $"{Count(touched)}above line {last - passed.Count + 2 + named - from}");
        }

        var (unit, _) = Whole(headings, (first - 1, first - 1));
        var moved = Pass(unit, unit);
        // An underlined heading with a blank line above it takes the blank line along when alone it would take the
        // moved line into its words, so that the line joins the paragraph above it, as past a heading of number signs
        // in two steps.
        return moved.Edge && unit > 0 && unit < first - 1 && lines.IsBlank(unit - 1) ? Pass(unit - 1, unit) : moved;
    }

    /// <summary>Alt+Down: the line or the lines moved below the line after them. "Moved below line 12"; at the last line, or at the bottom of their code block, nothing.</summary>
    public static MarkdownChange LineDown(string text, int start, int length)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var read = MarkdownBlocks.Read(text);
        var headings = MarkdownSections.Headings(read);
        var touched = Touched(lines, text, start, length);
        var (first, last) = Whole(headings, touched);
        if (last == lines.Count - 1)
        {
            return Nothing(start, "The last line: nothing moved");
        }

        if (LeavesCode(read, first, last, last + 1))
        {
            return Nothing(start, "The bottom of the code block: nothing moved");
        }

        MarkdownChange Pass(int to)
        {
            var order = Order(lines.Count);
            var passed = order.GetRange(last + 1, to - last);
            order.RemoveRange(last + 1, passed.Count);
            order.InsertRange(first, passed);
            return MovedLines(text, lines, read, order, start, length, first, last, first + passed.Count, $"{Count(touched)}below line {first + passed.Count}");
        }

        var (_, unit) = Whole(headings, (last + 1, last + 1));
        var moved = Pass(unit);
        // A blank line with an underlined heading after it is passed with the heading when alone it would put the
        // moved line into the heading's words.
        return moved.Edge && unit == last + 1 && lines.IsBlank(unit) && headings.Find(heading => heading.Line == unit + 1 && heading.Last > heading.Line) is { } setext
            ? Pass(setext.Last)
            : moved;
    }

    /// <summary>The lines from <paramref name="lines"/>' first to its last, widened to hold every setext heading they touch whole: its words and its underline.</summary>
    private static (int First, int Last) Whole(List<MarkdownSections.HeadingLine> headings, (int First, int Last) lines)
    {
        var (first, last) = lines;
        foreach (var heading in headings)
        {
            if (heading.Line <= last && heading.Last >= first)
            {
                (first, last) = (Math.Min(first, heading.Line), Math.Max(last, heading.Last));
            }
        }

        return (first, last);
    }

    /// <summary>Whether the lines from <paramref name="first"/> to <paramref name="last"/> are inside one fenced code block and the line they would pass is not: a line is never taken out of its code block.</summary>
    private static bool LeavesCode(IReadOnlyList<BlockLine> read, int first, int last, int passed) =>
        read[first].Fenced >= 0 && read[first].Fenced == read[last].Fenced && read[passed].Fenced != read[first].Fenced;

    // ---- the line to the edge of its section, Alt+Page Up and Alt+Page Down ----

    /// <summary>
    /// Alt+Page Up (<paramref name="toEnd"/> false) or Alt+Page Down: the line or the lines moved to the top or the
    /// bottom of the part of the heading section they are in, the lines under its heading up to the next heading of
    /// any level, so that they stay under the same heading: above its first line with text, or below its last. Lines
    /// inside a fenced code block go to the top or the bottom of the block's own lines, never out of it. On a
    /// heading line, nothing (Alt+Shift with Page Up or Page Down moves the section).
    /// </summary>
    public static MarkdownChange LineToEdge(string text, int start, int length, bool toEnd)
    {
        var lines = MarkdownSections.Lines.Of(text);
        var raw = MarkdownBlocks.Read(text);
        var headings = MarkdownSections.Headings(raw);
        var (first, last) = Touched(lines, text, start, length);
        if (headings.Any(heading => heading.Line <= last && heading.Last >= first))
        {
            return Nothing(start, "On a heading: nothing moved");
        }

        // The part: from the line after the nearest heading above to the next heading below, of any level; inside a
        // code block, the block's own lines between its fences; inside front matter or a comment, its own lines between
        // its opening and closing lines.
        int partStart, partEnd;
        string where;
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

            where = $"of the {raw[first].BlockName}";
        }
        else
        {
            var above = headings.FindLast(heading => heading.Line < first);
            var below = headings.Find(heading => heading.Line > last);
            partStart = above is null ? 0 : above.Last + 1;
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
        return MovedLines(text, lines, raw, order, start, length, first, last, to, $"Moved to the {(toEnd ? "bottom" : "top")} {where}");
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
        var read = MarkdownBlocks.Read(text);
        var headings = MarkdownSections.Headings(read);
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
        // A section's lines all keep their reading: none of them is a line moved on its own (first above last).
        if (MarkdownMoveCheck.Refusal(read, lines.Join([.. order.Select(index => lines.Contents[index])]), order, 0, -1) is { } refused)
        {
            return Nothing(caret, $"{refused}: nothing moved");
        }

        // The heading passed last is the one at the place the section took: above it going up, below it going down.
        var passed = MarkdownMoveCheck.HeadingName(siblings[to].Text);
        var said = (toEdge, down) switch
        {
            (true, false) => $"Moved first, above {passed}",
            (true, true) => $"Moved last, below {passed}",
            (false, false) => $"Moved above {passed}",
            _ => $"Moved below {passed}",
        };

        // The caret in the line it was in; from a blank line after the section's words, at the end of its last line.
        var own = cores[index];
        var (caretLine, column) = line < own.End
            ? (line, caret - lines.Starts[line])
            : (own.End - 1, lines.Contents[own.End - 1].Length);
        return Moved(text, lines, order, caretLine, column, heading.Line, newStart, said);
    }

    // ---- the unit's depth, Alt+Right and Alt+Left ----

    /// <summary>Said after a plain line was made a list item.</summary>
    public const string ListItemMade = "List item";

    /// <summary>Said after a list item of the first level was made a plain line.</summary>
    public const string PlainLineMade = "Plain line";

    /// <summary>Said on Alt+Left on a plain line: it has no level to leave.</summary>
    public const string PlainLineEdge = "Plain line: nothing changed";

    /// <summary>Said on Alt+Left on a heading of level 1: a section goes no shallower.</summary>
    public const string HeadingOneEdge = "Heading 1: nothing changed";

    /// <summary>Said on Alt+Right on a heading whose section holds a heading of level 6, the deepest there is.</summary>
    public const string DeepestHeadingEdge = "A heading of level 6 in the section: nothing changed";

    /// <summary>Said on a line of code: its characters are code, no unit.</summary>
    public const string CodeEdge = "On a line of code: nothing changed";

    /// <summary>Said on a line of the front matter.</summary>
    public const string FrontMatterEdge = "In the front matter: nothing changed";

    /// <summary>Said on a line of an HTML comment.</summary>
    public const string CommentEdge = "In a comment: nothing changed";

    /// <summary>Said on a line of a table.</summary>
    public const string TableEdge = "In a table: nothing changed";

    /// <summary>Said on a line of a block quote, whose nesting no move changes.</summary>
    public const string QuoteEdge = "In a block quote: nothing changed";

    /// <summary>Said on Alt+Left on an item of the first level right under another item: its words would be that item's, with no blank line between.</summary>
    public const string JoinsItemAboveEdge = "It would read as the words of the item above it: nothing changed";

    /// <summary>Said after a heading section was made deeper or shallower: the new level of its heading, "Section at heading 3".</summary>
    public static string SectionAt(int level) => $"Section at heading {level}";

    /// <summary>
    /// Alt+Right (<paramref name="deeper"/> true) or Alt+Left: the unit of the caret's line one level in or out, by
    /// what the line is (docs/axDown/SPEC.md AD-12.7; the maintainer, 2026-12-30: "Alt plus left and right arrow
    /// should also work on headings and any other hierarchy", and on a blank line "turn the line into or out of a list
    /// item"). On a line of a heading (a setext heading's underline among them), the heading and every heading of its
    /// section one level deeper or shallower, said "Section at heading 3"; nothing where one would pass 6 or the
    /// heading pass 1. On a list item, <see cref="ListDepth(string, int, bool)"/>, but for Alt+Left on an item of the
    /// first level, which becomes a plain line, the lines under it coming out with it (<see cref="ItemToPlain"/>, "Plain
    /// line"). On a plain line or a blank one, Alt+Right makes it a list item of the first level, of the list just above
    /// it (<see cref="PlainToItem"/>, "List item"); Alt+Left there has nothing to leave. Code, the front matter, a
    /// comment, a table and a block quote are left as they are, the edge sound and where with it; a line inside a list
    /// item that opens none is <see cref="ListDepth(string, int, bool)"/>'s, as before.
    /// </summary>
    public static MarkdownChange Depth(string text, int caret, bool deeper)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var lines = MarkdownSections.Lines.Of(text);
        var read = MarkdownBlocks.Read(text);
        var line = lines.IndexOf(caret);
        var headings = MarkdownSections.Headings(read);
        if (headings.Find(heading => heading.Holds(line)) is { } found)
        {
            return SectionDepth(text, caret, lines, read, headings, found, deeper);
        }

        var at = read[line];
        if (at.Item is not null)
        {
            return !deeper && at.Parent < 0 ? ItemToPlain(text, caret, lines, read, line) : ListDepth(text, caret, deeper, lines, read);
        }

        var blank = at.Blank && at.Code == LineCode.None && !at.Hidden;
        if (at.Items.Count > 0 && !blank)
        {
            return ListDepth(text, caret, deeper, lines, read);
        }

        if (at.FrontMatter)
        {
            return Nothing(caret, FrontMatterEdge);
        }

        if (at.Hidden)
        {
            return Nothing(caret, CommentEdge);
        }

        if (at.Code != LineCode.None)
        {
            return Nothing(caret, CodeEdge);
        }

        var content = lines.Contents[line];
        var lead = LeadEnd(content);
        if (lead <= 3 && lead < content.Length && content[lead] == '>')
        {
            return Nothing(caret, QuoteEdge);
        }

        if (!blank && MarkdownOutline.Tables(text).Any(table => lines.IndexOf(table.Start) is var header && line >= header && line <= header + table.Rows))
        {
            return Nothing(caret, TableEdge);
        }

        return deeper ? PlainToItem(text, caret, lines, read, line) : Nothing(caret, PlainLineEdge);
    }

    /// <summary>
    /// A heading's section one level deeper or shallower: every heading from it up to the next of its level or a higher
    /// one. A heading of number signs gets one more or one fewer; an underlined one of level 1 or 2 changes its
    /// underline's character, "=" for 1 and "-" for 2, and one of level 2 made deeper is written with number signs, its
    /// lines of words joined and its underline gone, as Alt+Shift+Right writes it. The result is read again: every
    /// heading at its new level with its words, and every other line as it read.
    /// </summary>
    private static MarkdownChange SectionDepth(string text, int caret, MarkdownSections.Lines lines, IReadOnlyList<BlockLine> read, List<MarkdownSections.HeadingLine> headings, MarkdownSections.HeadingLine top, bool deeper)
    {
        var (_, start, end) = MarkdownSections.SectionOf(headings, lines.Count, top.Line);
        var section = headings.Where(heading => heading.Line >= start && heading.Line < end).ToList();
        if (deeper && section.Any(heading => heading.Level >= MarkdownEdit.DeepestHeading))
        {
            return Nothing(caret, DeepestHeadingEdge);
        }

        if (!deeper && top.Level <= 1)
        {
            return Nothing(caret, HeadingOneEdge);
        }

        var step = deeper ? 1 : -1;
        var contents = new List<string>(lines.Contents);
        var breaks = new List<string>(lines.Breaks);
        var origin = Order(lines.Count);
        var collapsed = new HashSet<int>();
        // From the last heading up, so that the lines a collapsed heading takes away leave the indexes above it as they were.
        for (var i = section.Count - 1; i >= 0; i--)
        {
            var heading = section[i];
            var level = heading.Level + step;
            if (heading.Last == heading.Line)
            {
                var own = contents[heading.Line];
                var lead = own.Length - own.TrimStart(' ').Length;
                var signs = own.Length - lead - own[lead..].TrimStart('#').Length;
                contents[heading.Line] = own[..lead] + new string('#', level) + own[(lead + signs)..];
            }
            else if (level <= 2)
            {
                contents[heading.Last] = contents[heading.Last].Replace(level == 1 ? '-' : '=', level == 1 ? '=' : '-');
            }
            else
            {
                // Written with number signs: its words on its first line, the underline's line break kept at its end.
                contents[heading.Line] = new string('#', level) + " " + Escaped(heading.Text);
                breaks[heading.Line] = breaks[heading.Last];
                var count = heading.Last - heading.Line;
                contents.RemoveRange(heading.Line + 1, count);
                breaks.RemoveRange(heading.Line + 1, count);
                origin.RemoveRange(heading.Line + 1, count);
                collapsed.Add(heading.Line);
            }
        }

        var after = Joined(contents, breaks);
        if (SectionRefusal(read, headings, section, MarkdownBlocks.Read(after), origin, step, collapsed) is { } refused)
        {
            return Nothing(caret, $"{refused}: nothing changed");
        }

        // The caret in the heading's words where it was; past the number signs on a line of them, at the words' start
        // from a line of an underlined heading written with number signs.
        var line = lines.IndexOf(caret);
        var column = caret - lines.Starts[line];
        var newLine = origin.IndexOf(top.Line) + (collapsed.Contains(top.Line) ? 0 : line - top.Line);
        int newColumn;
        if (collapsed.Contains(top.Line))
        {
            var prefix = top.Level + 2;
            var lead = LeadEnd(lines.Contents[top.Line]);
            newColumn = line == top.Line ? Math.Min(prefix + Math.Max(0, column - lead), contents[newLine].Length) : prefix;
        }
        else if (top.Last == top.Line)
        {
            var lead = lines.Contents[top.Line].Length - lines.Contents[top.Line].TrimStart(' ').Length;
            newColumn = column <= lead ? column : Math.Max(lead, column + step);
        }
        else
        {
            newColumn = column;
        }

        var place = 0;
        for (var i = 0; i < newLine; i++)
        {
            place += contents[i].Length + breaks[i].Length;
        }

        return Changed(text, after, place + Math.Min(newColumn, contents[newLine].Length), SectionAt(top.Level + step));
    }

    /// <summary>
    /// Why a section's new levels would mean something else, in words before "nothing changed"; null when the text
    /// <paramref name="now"/> reads as promised: the same headings in order, each of the section at its level moved by
    /// <paramref name="step"/> with its words (an underlined heading written with number signs may have its last number
    /// signs escaped), and every other line, <paramref name="origin"/> giving the old line of each, as it read.
    /// </summary>
    private static string? SectionRefusal(IReadOnlyList<BlockLine> old, List<MarkdownSections.HeadingLine> oldHeadings, List<MarkdownSections.HeadingLine> section, IReadOnlyList<BlockLine> now, List<int> origin, int step, HashSet<int> collapsed)
    {
        var newHeadings = MarkdownSections.Headings(now);
        if (now.Count != origin.Count || newHeadings.Count != oldHeadings.Count)
        {
            return "The headings would not be the same";
        }

        var headingLines = new HashSet<int>();
        for (var i = 0; i < oldHeadings.Count; i++)
        {
            var was = oldHeadings[i];
            var made = newHeadings[i];
            var level = section.Contains(was) ? was.Level + step : was.Level;
            var words = made.Text == was.Text || (collapsed.Contains(was.Line) && made.Text == Escaped(was.Text));
            if (origin[made.Line] != was.Line || made.Level != level || !words)
            {
                var name = MarkdownMoveCheck.HeadingName(was.Text);
                return $"{char.ToUpperInvariant(name[0])}{name[1..]} would change";
            }

            for (var line = made.Line; line <= made.Last; line++)
            {
                headingLines.Add(line);
            }
        }

        for (var i = 0; i < now.Count; i++)
        {
            var was = old[origin[i]];
            if (headingLines.Contains(i))
            {
                continue;
            }

            if (was.Code != now[i].Code || was.Hidden != now[i].Hidden || was.Setext != now[i].Setext
                || (was.Item is null) != (now[i].Item is null) || !now[i].Items.Select(item => origin[item]).SequenceEqual(was.Items))
            {
                return $"Line {origin[i] + 1} would read otherwise";
            }
        }

        return null;
    }

    /// <summary>
    /// Alt+Left on a list item of the first level: its marker and the blanks after it taken away, so that its words are
    /// a plain line where the marker stood, and every line under it (its continuation lines, its own items with theirs)
    /// out by as many columns, its items one level shallower, as Alt+Left takes the lines under an item (an ordered item
    /// right under its words is numbered 1 already: only 1 starts a list there). The items after it at its level stay as they are, a list of their own after it. Read again: refused when any line would read
    /// otherwise ("Line 2 would read as the words above it": "2." right after a paragraph). Said "Plain line".
    /// </summary>
    private static MarkdownChange ItemToPlain(string text, int caret, MarkdownSections.Lines lines, IReadOnlyList<BlockLine> read, int line)
    {
        var item = read[line].Item!;
        var contents = new List<string>(lines.Contents);
        var own = contents[line];
        var lead = LeadEnd(own);
        var words = WordsIndex(own, lead + item.Marker.Length);
        contents[line] = own[..lead] + own[words..];
        var end = SubtreeEnd(read, line);
        var delta = item.Indent - item.Content;
        for (var i = line + 1; i < end; i++)
        {
            if (contents[i].Length > 0 && (!read[i].Blank || read[i].Code != LineCode.None))
            {
                contents[i] = Shift(contents[i], read[i], item.Content, delta);
            }
        }

        var after = lines.Join(contents);
        if (MarkdownMoveCheck.Refusal(read, after, Order(lines.Count), line, line) is { } refused)
        {
            return Nothing(caret, $"{refused}: nothing changed");
        }

        var now = MarkdownBlocks.Read(after);
        if (now[line].Item is null && now[line].Items.Count > 0)
        {
            return Nothing(caret, JoinsItemAboveEdge);
        }

        if (now[line].Item is not null || now[line].Code != read[line].Code || now[line].Setext > 0
            || MarkdownSections.Headings(now).Any(heading => heading.Line == line))
        {
            return Nothing(caret, "It would not read as a plain line: nothing changed");
        }

        for (var i = 0; i < now.Count; i++)
        {
            if (i == line || (read[i].Blank && read[i].Code == LineCode.None))
            {
                continue;
            }

            var promised = i > line && i < end && read[i].Items.Count > 0 && read[i].Items[0] == line ? read[i].Items.Skip(1) : read[i].Items;
            if (!now[i].Items.SequenceEqual(promised))
            {
                return Nothing(caret, $"Line {i + 1} would go under another item: nothing changed");
            }
        }

        // The caret keeps its place in the words; from the marker or the blanks after it, at the words' start.
        var column = caret - lines.Starts[line];
        var newColumn = column <= lead ? column : column < words ? lead : column - (words - lead);
        return Changed(text, after, lines.StartIn(contents, line) + newColumn, PlainLineMade);
    }

    /// <summary>
    /// Alt+Right on a plain line or a blank one: a list item of the first level. Its marker is that of the item of the
    /// first level the nearest line with text above it is in, when it is in one: the same bullet, an ordered list's
    /// next number, an unchecked box after it for a task; else "- ". The line's own blanks in front give way to the
    /// marker, at that item's indentation. The caret keeps its place in the words, or stands after the marker on a blank
    /// line. Read again: refused when it would not read as an item ("2." after a paragraph's line, an empty item there)
    /// or any other line would read otherwise; the lines of its paragraph after it come into it as its words. Said
    /// "List item".
    /// </summary>
    private static MarkdownChange PlainToItem(string text, int caret, MarkdownSections.Lines lines, IReadOnlyList<BlockLine> read, int line)
    {
        var indent = string.Empty;
        var marker = "-";
        var box = string.Empty;
        var above = line - 1;
        while (above >= 0 && read[above].Blank)
        {
            above--;
        }

        if (above >= 0 && read[above].Items.Count > 0)
        {
            var first = read[read[above].Items[0]];
            var item = first.Item!;
            var itemLead = LeadEnd(first.Text);
            indent = first.Text[..itemLead];
            var number = item.Marker.Length > 1 && int.TryParse(item.Marker.AsSpan(0, item.Marker.Length - 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var found) ? found : -1;
            marker = number < 0 ? item.Marker : (number + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + item.Marker[^1];
            var words = first.Text[WordsIndex(first.Text, itemLead + item.Marker.Length)..];
            if (words.Length >= 3 && words[0] == '[' && words[1] is ' ' or 'x' or 'X' && words[2] == ']' && (words.Length == 3 || words[3] is ' ' or '\t'))
            {
                box = "[ ] ";
            }
        }

        var contents = new List<string>(lines.Contents);
        var content = contents[line];
        var lead = LeadEnd(content);
        var prefix = indent + marker + " " + box;
        contents[line] = prefix + content[lead..];
        var after = lines.Join(contents);
        if (MarkdownMoveCheck.Refusal(read, after, Order(lines.Count), line, line) is { } refused)
        {
            return Nothing(caret, $"{refused}: nothing changed");
        }

        var now = MarkdownBlocks.Read(after);
        if (now[line].Item is null || now[line].Items.Count != 1)
        {
            return Nothing(caret, "It would not read as a list item: nothing changed");
        }

        // Every other line keeps its items; the lines of the paragraph right after it, which it now opens, are its words.
        var paragraph = lead < content.Length;
        for (var i = 0; i < now.Count; i++)
        {
            if (i == line || (read[i].Blank && read[i].Code == LineCode.None))
            {
                paragraph &= i <= line;
                continue;
            }

            if (i > line && paragraph && read[i].Items.Count == 0 && !read[i].Raw && now[i].Items.Count == 1 && now[i].Items[0] == line)
            {
                continue;
            }

            paragraph &= i < line;
            if (!now[i].Items.SequenceEqual(read[i].Items))
            {
                return Nothing(caret, $"Line {i + 1} would go under another item: nothing changed");
            }
        }

        var column = caret - lines.Starts[line];
        return Changed(text, after, lines.StartIn(contents, line) + prefix.Length + Math.Max(0, column - lead), ListItemMade);
    }

    /// <summary>The text from its lines and their line breaks.</summary>
    private static string Joined(List<string> contents, List<string> breaks)
    {
        var text = new System.Text.StringBuilder();
        for (var i = 0; i < contents.Count; i++)
        {
            text.Append(contents[i]).Append(breaks[i]);
        }

        return text.ToString();
    }

    /// <summary>
    /// Words to be written after number signs with their last run of number signs escaped ("Title \#"), where that run
    /// would read as the heading's closing marks and be dropped (CommonMark 4.2); <c>MarkdownEdit</c>'s rule.
    /// </summary>
    private static string Escaped(string words)
    {
        var trimmed = words.TrimEnd(' ', '\t');
        var at = trimmed.TrimEnd('#').Length;
        return at < trimmed.Length && (at == 0 || trimmed[at - 1] is ' ' or '\t') ? words[..at] + "\\" + words[at..] : words;
    }

    // ---- the list item's depth, Alt+Right and Alt+Left ----

    /// <summary>
    /// Alt+Right (<paramref name="deeper"/> true) or Alt+Left: the list item the caret is on, with the lines under it
    /// (its own nested items, its continuation lines and, going shallower, the siblings after it, which were under its
    /// parent and are now under it), one level deeper or shallower. The items, their levels and the code under them are
    /// <see cref="MarkdownBlocks"/>' reading, the outline's own. Deeper puts it under the item above it at
    /// its level, indented to where that item's words start (CommonMark's content column: two for "- ", three for "1. ",
    /// a tab after the marker to the next multiple of 4); an ordered item that becomes its new parent's first child is
    /// numbered 1, its "." or ")" kept, so that it is read as a list of its own, with a space more after it for each
    /// character the number loses, so that its words stay with the lines under it. Shallower puts it at its parent's
    /// indentation, and the ordered sibling after it that comes under it as its first item is numbered 1 the same way;
    /// the lines after it under its old parent move by as many columns as its words stand further from its
    /// marker than the parent's, so that they read under it as they read under the parent. Items up to three
    /// spaces apart in front of the words of the item above are of one level. Said
    /// by the level it is at now, "Level 2"; on a line that is no list item, the first item of its level (nothing to go
    /// under), or an item of the first level, nothing. Only the structural blanks change (<see cref="Shift"/>): every
    /// content column moves by the move's columns, and every character of a code block under the item from where its
    /// code starts stays as it was.
    /// </summary>
    public static MarkdownChange ListDepth(string text, int caret, bool deeper) =>
        ListDepth(text, caret, deeper, MarkdownSections.Lines.Of(text), MarkdownBlocks.Read(text));

    /// <summary><see cref="ListDepth(string, int, bool)"/> on a text already cut into lines and read, so that <see cref="Depth"/> reads it once.</summary>
    private static MarkdownChange ListDepth(string text, int caret, bool deeper, MarkdownSections.Lines lines, IReadOnlyList<BlockLine> read)
    {
        var line = lines.IndexOf(caret);
        if (read[line].Item is not { } item)
        {
            return Nothing(caret, "Not a list item: nothing changed");
        }

        int indent;
        int level;
        int parent;
        var firstChild = false;
        if (deeper)
        {
            var aboveLine = MarkdownBlocks.SiblingAbove(read, line);
            if (aboveLine < 0)
            {
                return Nothing(caret, "No item above it at its level to go under: nothing changed");
            }

            indent = read[aboveLine].Item!.Content;
            parent = aboveLine;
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
            parent = read[read[line].Parent].Parent;
            level = read[line].Items.Count - 1;
        }

        var delta = indent - item.Indent;
        var contents = new List<string>(lines.Contents);

        // An ordered item made the first child is numbered 1: "2." becomes "1.", "11)" becomes "1)". A marker
        // shorter by some characters gets as many spaces after it, so that its words move by the move's columns with
        // the lines under them; where that would make five blanks after it (indented code), or the item has
        // no words, its blanks stay as they are, and its words and the lines under it move by fewer columns.
        var marker = firstChild && char.IsAsciiDigit(item.Marker[0]) && item.Marker[..^1] != "1" ? "1" + item.Marker[^1] : item.Marker;
        var shorter = item.Marker.Length - marker.Length;
        var blanks = item.Content - item.Indent - item.Marker.Length;
        var spaced = shorter > 0 && item.Text.Length > 0 && read[line].Code != LineCode.Indented && blanks + shorter <= 4;
        var rest = spaced ? delta : delta - shorter;
        var oldLead = LeadEnd(lines.Contents[line]);
        contents[line] = Shift(contents[line], read[line], item.Indent, delta, rest);
        var newLead = LeadEnd(contents[line]);
        contents[line] = contents[line][..newLead] + marker + (spaced ? new string(' ', shorter) : string.Empty) + contents[line][(newLead + item.Marker.Length)..];

        var end = SubtreeEnd(read, line);
        for (var i = line + 1; i < end; i++)
        {
            // An empty line, and a blank one outside code, keep their characters; a blank line of code moves with the
            // code, its blanks past the code's start being code. When they move back (a long
            // number in front of an item indented past the one above), the columns come out in front of the item's
            // old words, where every line under it has blanks.
            if (contents[i].Length > 0 && (!read[i].Blank || read[i].Code != LineCode.None))
            {
                contents[i] = Shift(contents[i], read[i], deeper && rest < 0 ? item.Content : item.Indent, rest);
            }
        }

        // Shallower, the lines after it under its old parent come under it in that parent's place (AD-12.7): they move by
        // the columns its words are from its marker less the parent's, so that each stands to its words as it stood to the
        // parent's and reads as it did, one level under the moved item (otherwise a parent's marker of another width
        // than the item's would leave them beside it, or reading as its code or its words, and the move be refused).
        var siblings = 0;
        if (!deeper)
        {
            var oldParent = read[read[line].Parent].Item!;
            siblings = item.Content + rest - oldParent.Content;
            var parentEnd = SubtreeEnd(read, read[line].Parent);
            for (var i = end; i < parentEnd && siblings != 0; i++)
            {
                if (contents[i].Length > 0 && (!read[i].Blank || read[i].Code != LineCode.None))
                {
                    contents[i] = Shift(contents[i], read[i], oldParent.Content, siblings);
                }
            }
        }

        // Shallower, the sibling after it that comes under it as its first item is numbered 1 the same way, so that it
        // is read as an item and not as the moved item's words (CommonMark lets only 1 interrupt a paragraph);
        // its words stay where the lines' move put them. Where that cannot be done in the blanks after its marker, it
        // stays as it is.
        var next = end;
        while (next < read.Count && read[next].Blank && read[next].Code == LineCode.None)
        {
            next++;
        }

        if (!deeper && next < read.Count && read[next].Item is { } sibling && read[next].Parent == read[line].Parent
            && sibling.Indent + siblings >= item.Content + rest && sibling.Indent + siblings - item.Content - rest < 4
            && !read.Skip(line + 1).Take(end - line - 1).Any(other => other.Item is not null)
            && char.IsAsciiDigit(sibling.Marker[0]) && sibling.Marker[..^1] != "1" && sibling.Text.Length > 0
            && read[next].Code != LineCode.Indented && sibling.Content - sibling.Indent - 2 <= 4)
        {
            var lead = LeadEnd(contents[next]);
            var unnumbered = contents[next];
            contents[next] = contents[next][..lead] + "1" + sibling.Marker[^1] + new string(' ', sibling.Marker.Length - 2) + contents[next][(lead + sibling.Marker.Length)..];
            // Only where the result reads it as an item right under the moved one (not inside its unclosed fence).
            var renumbered = MarkdownBlocks.Read(lines.Join(contents))[next];
            if (renumbered.Item is null || renumbered.Parent != line)
            {
                contents[next] = unnumbered;
            }
        }

        // The result read again: a move that would change what the text means is refused.
        if (MarkdownMoveCheck.Refusal(read, lines.Join(contents), Order(lines.Count), 0, -1, new MovedItem(line, end, parent, level)) is { } refused)
        {
            return Nothing(caret, $"{refused}: nothing changed");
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
    /// <paramref name="at"/>, the moved item's own indentation: the spaces go in right there, and taking out removes
    /// the columns just in front of it. Its structural blanks are written as spaces of their present width first (a
    /// tab counted to the next multiple of 4) wherever they end past the column where the change starts: the leading
    /// blanks of every line and, on an item's own line, the blanks between its marker and its words, so that every
    /// content column moves by exactly <paramref name="delta"/> (a tab after the columns put in would still end at the
    /// same multiple of 4: a tab-indented child, a tab after the marker). On a line of code
    /// (<see cref="BlockLine.CodeStart"/> 0 or more) only the blanks in front of where its code starts are: from that
    /// column on, every character of the code stays as it was. A tab that runs across the code's start column, part
    /// blank and part code, is kept when the move is a multiple of 4 columns and the tab is at or past
    /// <paramref name="at"/>, since it then ends at the same column relative to the code; after any other move it is
    /// written as its spaces, which show the same code in other bytes. A line indented less than <paramref name="at"/>
    /// changes at the end of its leading blanks. <paramref name="codeDelta"/>, when given, is the columns the line's
    /// code moves by in the end, on a renumbered item's own line, whose marker gets shorter after the shift.
    /// </summary>
    private static string Shift(string content, BlockLine read, int at, int delta, int? codeDelta = null)
    {
        var from = Math.Max(0, at + Math.Min(0, delta));
        var stop = LeadEnd(content);
        if (read.Item is { } item)
        {
            stop = WordsIndex(content, stop + item.Marker.Length);
        }

        var line = TabsAsSpaces(content, stop, from, read.CodeStart < 0 ? int.MaxValue : read.CodeStart, (codeDelta ?? delta) % 4 == 0 ? at : int.MaxValue);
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

    /// <summary>The sentence's start by the lines the caret or the selection touched (a setext heading's underline that went along is not counted).</summary>
    private static string Count((int First, int Last) touched) => touched.Last > touched.First ? $"{touched.Last - touched.First + 1} lines moved " : "Moved ";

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
    /// <paramref name="start"/> of <paramref name="length"/> characters, on the same characters of the moved lines:
    /// a selection that ended at the start of the line after them ends after their last line's break in its new place.
    /// </summary>
    private static MarkdownChange MovedLines(string text, MarkdownSections.Lines lines, IReadOnlyList<BlockLine> read, List<int> order, int start, int length, int first, int last, int to, string said)
    {
        start = Math.Clamp(start, 0, text.Length);
        var contents = order.Select(index => lines.Contents[index]).ToList();
        var joined = lines.Join(contents);
        if (MarkdownMoveCheck.Refusal(read, joined, order, first, last) is { } refused)
        {
            return Nothing(start, $"{refused}: nothing moved");
        }

        // A place on one of the moved lines, on the same character after (the lines may be more than the caret's or
        // the selection's own: a setext heading's moves whole).
        int Place(int at)
        {
            var line = Math.Clamp(lines.IndexOf(at), first, last);
            return lines.StartIn(contents, to + (line - first)) + Math.Min(at - lines.Starts[line], lines.Contents[line].Length);
        }

        var newStart = Place(start);
        var change = Changed(text, joined, newStart, said);
        var end = Math.Clamp(start + Math.Max(0, length), start, text.Length);
        if (end == start)
        {
            return change;
        }

        var newLast = to + (last - first);
        var lastEnd = lines.Starts[last] + lines.Contents[last].Length;
        var newEnd = end > lastEnd
            ? lines.StartIn(contents, newLast) + contents[newLast].Length + lines.Breaks[newLast].Length
            : Place(end);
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
