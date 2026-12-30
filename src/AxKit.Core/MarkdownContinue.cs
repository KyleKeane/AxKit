namespace AxKit.Core;

/// <summary>
/// axDown's main action, Ctrl+Enter (docs/axDown/SPEC.md AD-12.8; the maintainer's ask of 2026-12-30, "a new unit of the
/// same type as the one the caret is in"): one more of what the caret is in, as one <see cref="MarkdownChange"/>.
/// On a list item (any line of it, its continuation lines and the lines of the items under it included), a new item of
/// the same list right after the item and everything under it, at its indentation, with its marker (a task's box
/// unchecked, a number one more, the numbers after it in the same list made to read in order again); elsewhere, in a
/// heading's section (its heading, its text, a code block in it), a new heading of the section's level after the
/// section; before the first heading and on no list item, nothing, the edge sound alone. The text is read once by
/// <see cref="MarkdownBlocks.Read"/>, so that code, the front matter and a comment are never taken for an item, and the
/// sections are <see cref="MarkdownSections"/>'. Pure; <c>MarkdownContinueTests</c>.
/// </summary>
public static class MarkdownContinue
{
    /// <summary>Said after a new list item.</summary>
    public const string ListItemAdded = "List item added";

    /// <summary>Said after a new section, with its heading's level: "Section added, heading 2".</summary>
    public static string SectionAdded(int level) => $"Section added, heading {level}";

    /// <summary>
    /// One more of what the caret is in: a list item, else the heading section; before the first heading and on no list
    /// item the edge, with no words (the bundle's main action where there is none: the edge sound and nothing more).
    /// </summary>
    public static MarkdownChange Add(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var read = MarkdownBlocks.Read(text);
        var lines = MarkdownSections.Lines.Of(text);
        var at = lines.IndexOf(caret);
        var line = read[at];
        // Code, the front matter and a comment hold no item; a blank line is between blocks, not on an item.
        if (!line.Raw && !line.Blank && line.Items.Count > 0)
        {
            return AddItem(text, read, lines, line.Items[^1]);
        }

        return AddSection(text, read, lines, at) ?? new MarkdownChange(caret, 0, string.Empty, caret, string.Empty, Edge: true);
    }

    // ---- a list item ----

    /// <summary>A new item after the item that opens on <paramref name="itemLine"/> and every line under it.</summary>
    private static MarkdownChange AddItem(string text, IReadOnlyList<BlockLine> read, MarkdownSections.Lines lines, int itemLine)
    {
        var item = read[itemLine].Item!;
        var parent = read[itemLine].Parent;
        var last = LastLineOf(read, itemLine);
        var siblings = Siblings(read, itemLine, parent, item.Marker);
        var previous = PreviousSibling(read, itemLine, parent, item.Marker);
        // A loose list (a blank line between its items) gets the blank line before the new item too.
        var loose = (siblings.Count > 0 && HasBlankBetween(read, last, siblings[0]))
            || (previous >= 0 && HasBlankBetween(read, LastLineOf(read, previous), itemLine));

        var own = read[itemLine].Text;
        var markerAt = own.Length - own.TrimStart(' ', '\t').Length;
        var indent = own[..markerAt];
        var afterMarker = markerAt + item.Marker.Length;
        var blanks = Blanks(own, afterMarker);
        var task = IsTask(own, afterMarker + blanks.Length);
        var number = OrderedNumber(item.Marker);
        var marker = number < 0 ? item.Marker : (number + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + item.Marker[^1];
        var newLine = indent + marker + blanks + (task ? "[ ] " : string.Empty);

        var contents = new List<string>(lines.Contents);
        var breaks = new List<string>(lines.Breaks);
        var lineBreak = LineBreak(lines);
        if (number >= 0)
        {
            Renumber(read, contents, siblings, number + 1);
        }

        // The new line goes in after the item's last line with text: that line's own break (none at the text's end)
        // moves to the new line's end.
        List<string> inserted = loose ? [string.Empty, newLine] : [newLine];
        List<string> insertedBreaks = loose ? [lineBreak, breaks[last]] : [breaks[last]];
        breaks[last] = lineBreak;
        contents.InsertRange(last + 1, inserted);
        breaks.InsertRange(last + 1, insertedBreaks);
        var newLineIndex = last + inserted.Count;
        var made = Join(contents, breaks);
        var caret = StartOf(contents, breaks, newLineIndex) + newLine.Length;
        return Change(text, made, caret, ListItemAdded);
    }

    /// <summary>The last line with text that is the item's own or under it; the item's own line when it holds nothing more.</summary>
    private static int LastLineOf(IReadOnlyList<BlockLine> read, int itemLine)
    {
        var last = itemLine;
        for (var i = itemLine + 1; i < read.Count && read[i].Items.Contains(itemLine); i++)
        {
            if (!read[i].Blank)
            {
                last = i;
            }
        }

        return last;
    }

    /// <summary>
    /// The items after <paramref name="itemLine"/> in its own list: under the same parent, with a marker of the same kind
    /// (a bullet's character, an ordered marker's delimiter); the list ends at a line with text outside the parent, or
    /// at an item of another kind beside it.
    /// </summary>
    private static List<int> Siblings(IReadOnlyList<BlockLine> read, int itemLine, int parent, string marker)
    {
        var found = new List<int>();
        for (var i = itemLine + 1; i < read.Count; i++)
        {
            var line = read[i];
            if (line.Blank)
            {
                continue;
            }

            if (parent < 0 ? line.Items.Count == 0 : !line.Items.Contains(parent))
            {
                break;
            }

            if (line.Item is { } other && line.Parent == parent && line.Items[^1] == i)
            {
                if (!SameKind(marker, other.Marker))
                {
                    break;
                }

                found.Add(i);
            }
        }

        return found;
    }

    /// <summary>The item before <paramref name="itemLine"/> in its own list; -1 for none.</summary>
    private static int PreviousSibling(IReadOnlyList<BlockLine> read, int itemLine, int parent, string marker)
    {
        for (var i = itemLine - 1; i >= 0 && i > parent; i--)
        {
            var line = read[i];
            if (line.Blank)
            {
                continue;
            }

            if (parent < 0 ? line.Items.Count == 0 : !line.Items.Contains(parent))
            {
                return -1;
            }

            if (line.Item is { } other && line.Parent == parent && line.Items[^1] == i)
            {
                return SameKind(marker, other.Marker) ? i : -1;
            }
        }

        return -1;
    }

    /// <summary>Whether a blank line stands between two lines.</summary>
    private static bool HasBlankBetween(IReadOnlyList<BlockLine> read, int from, int to)
    {
        for (var i = from + 1; i < to; i++)
        {
            if (read[i].Blank)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Two markers of one list: the same bullet character, or numbers with the same delimiter.</summary>
    private static bool SameKind(string a, string b) =>
        (OrderedNumber(a) >= 0) == (OrderedNumber(b) >= 0) && a[^1] == b[^1];

    /// <summary>An ordered marker's number ("12." is 12); -1 for a bullet.</summary>
    private static int OrderedNumber(string marker) =>
        marker.Length > 1 && int.TryParse(marker.AsSpan(0, marker.Length - 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : -1;

    /// <summary>The blanks after the marker, which the new item copies so that its words start at the same column; one space where there are none or five columns or more (code in the item).</summary>
    private static string Blanks(string line, int from)
    {
        var to = from;
        while (to < line.Length && line[to] is ' ' or '\t')
        {
            to++;
        }

        var blanks = line[from..to];
        return blanks.Length == 0 || to == line.Length || blanks.Contains('\t') || blanks.Length > 4 ? " " : blanks;
    }

    /// <summary>Whether the item's words start with a task's box, "[ ]", "[x]" or "[X]", and a blank or the line's end.</summary>
    private static bool IsTask(string line, int words) =>
        words + 3 <= line.Length && line[words] == '[' && line[words + 1] is ' ' or 'x' or 'X' && line[words + 2] == ']'
        && (words + 3 == line.Length || line[words + 3] is ' ' or '\t');

    /// <summary>
    /// The items after the new one numbered on from <paramref name="first"/>, each one more than the one before, until
    /// one already reads in order (a number larger than the one before it). A number that gets longer takes a space
    /// after it away where there are two or more, so that its words stay where they were; otherwise the lines under it
    /// get one space more in front for each digit more, so that they stay under it.
    /// </summary>
    private static void Renumber(IReadOnlyList<BlockLine> read, List<string> contents, List<int> siblings, int first)
    {
        var before = first;
        foreach (var sibling in siblings)
        {
            var marker = read[sibling].Item!.Marker;
            var number = OrderedNumber(marker);
            if (number > before)
            {
                return;
            }

            var now = before + 1;
            var written = now.ToString(System.Globalization.CultureInfo.InvariantCulture) + marker[^1];
            var line = contents[sibling];
            var markerAt = line.Length - line.TrimStart(' ', '\t').Length;
            var after = markerAt + marker.Length;
            var longer = written.Length - marker.Length;
            var rest = line[after..];
            var spaces = rest.Length - rest.TrimStart(' ').Length;
            if (longer > 0 && spaces > longer && spaces < rest.Length)
            {
                rest = rest[longer..];
                longer = 0;
            }

            contents[sibling] = line[..markerAt] + written + rest;
            if (longer > 0)
            {
                for (var i = sibling + 1; i < read.Count && read[i].Items.Contains(sibling); i++)
                {
                    if (!read[i].Blank)
                    {
                        contents[i] = new string(' ', longer) + contents[i];
                    }
                }
            }

            before = now;
        }
    }

    // ---- a heading section ----

    /// <summary>
    /// A new heading of the section's level after the section the line is in (the innermost: its heading and everything
    /// under it up to the next heading of the same or a higher level), after its last line with text; with a blank line
    /// before and after it where the file sets its headings apart so (a blank line after the section's heading or before
    /// the next heading). Null before the first heading.
    /// </summary>
    private static MarkdownChange? AddSection(string text, IReadOnlyList<BlockLine> read, MarkdownSections.Lines lines, int at)
    {
        var headings = MarkdownSections.Headings(read);
        var (heading, start, end) = MarkdownSections.SectionOf(headings, lines.Count, at);
        if (heading is null)
        {
            return null;
        }

        var last = MarkdownSections.CoreEnd(lines, start, end) - 1;
        var spaced = (heading.Last + 1 < lines.Count && lines.IsBlank(heading.Last + 1)) || last + 1 < end;
        var marks = new string('#', heading.Level) + " ";
        var lineBreak = LineBreak(lines);
        var contents = new List<string>(lines.Contents);
        var breaks = new List<string>(lines.Breaks);
        var inserted = new List<string>();
        var insertedBreaks = new List<string>();
        if (spaced)
        {
            inserted.Add(string.Empty);
            insertedBreaks.Add(lineBreak);
        }

        inserted.Add(marks);
        // The next heading right after the section's text: a blank line between the new heading and it as well.
        var nextRightAfter = end < lines.Count && last + 1 == end;
        if (spaced && nextRightAfter)
        {
            insertedBreaks.Add(lineBreak);
            inserted.Add(string.Empty);
        }

        // The last line's own break (none at the text's end) goes to the end of what is put in.
        insertedBreaks.Add(breaks[last]);
        breaks[last] = lineBreak;
        contents.InsertRange(last + 1, inserted);
        breaks.InsertRange(last + 1, insertedBreaks);
        var headingLine = last + 1 + (spaced ? 1 : 0);
        var made = Join(contents, breaks);
        var caret = StartOf(contents, breaks, headingLine) + marks.Length;
        return Change(text, made, caret, SectionAdded(heading.Level));
    }

    // ---- the text ----

    /// <summary>The text's own line break, its first; CR LF, the edit control's, in a text of one line.</summary>
    private static string LineBreak(MarkdownSections.Lines lines) => lines.Breaks.FirstOrDefault(found => found.Length > 0) ?? "\r\n";

    private static string Join(List<string> contents, List<string> breaks)
    {
        var text = new System.Text.StringBuilder();
        for (var i = 0; i < contents.Count; i++)
        {
            text.Append(contents[i]).Append(breaks[i]);
        }

        return text.ToString();
    }

    private static int StartOf(List<string> contents, List<string> breaks, int line)
    {
        var at = 0;
        for (var i = 0; i < line; i++)
        {
            at += contents[i].Length + breaks[i].Length;
        }

        return at;
    }

    /// <summary>The text made, as one change of the old: what lies between their common start and their common end.</summary>
    private static MarkdownChange Change(string before, string after, int caret, string said)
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
}
