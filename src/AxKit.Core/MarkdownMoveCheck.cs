namespace AxKit.Core;

/// <summary>
/// What a list depth move promises of its item (<see cref="MarkdownMoveCheck"/>): the item's line, the line after its
/// own lines (the lines under it that move with it), the line of the item it is under after the move (-1 for none) and
/// the level said.
/// </summary>
public sealed record MovedItem(int Line, int End, int Parent, int Level);

/// <summary>
/// The one check of axDown's moves (batch K3f, the second look at 848cdd57): a move's result is read once more with
/// <see cref="MarkdownBlocks.Read"/> and compared with what the move promises, and a move that would change what the
/// text means is refused, with the words that say why ("It would read as the words above it"). Every line the move
/// does not move as its own keeps its reading, in its new place (<paramref name="order"/>): whether it is a list item,
/// its kind of code, whether it underlines a heading, whether it is hidden in a comment or the front matter; every
/// heading keeps its level and its words, and no new one appears. A line move's own lines may change (a line moved into
/// a code block becomes code); a section's lines may not. A list depth move (<see cref="MovedItem"/>) promises more:
/// its line is an item at the level said, under the item said, and every line under it keeps its items below the moved
/// one. Pure; <see cref="MarkdownMove"/> asks it before every change, and <c>MarkdownMoveCheckTests</c> tests it.
/// </summary>
public static class MarkdownMoveCheck
{
    /// <summary>
    /// Why the text <paramref name="after"/> would mean something other than the text before, <paramref name="old"/>
    /// (the move's own reading of it, so that a move reads each text once: K3g, M1), moved as promised, in words to be
    /// said before "nothing moved" or "nothing changed"; null when it reads as promised.
    /// <paramref name="order"/>: for each line after, the index of the line before that it is (the same number of
    /// lines); <paramref name="first"/> to <paramref name="last"/>, the lines before that a line move moves as its own
    /// (first above last for none); <paramref name="item"/>, a list depth move's promise.
    /// </summary>
    public static string? Refusal(IReadOnlyList<BlockLine> old, string after, IReadOnlyList<int> order, int first, int last, MovedItem? item = null)
    {
        var now = MarkdownBlocks.Read(after);
        if (now.Count != old.Count || order.Count != old.Count)
        {
            return "The lines would not be the same";
        }

        var place = new int[order.Count];
        for (var i = 0; i < order.Count; i++)
        {
            place[order[i]] = i;
        }

        if (item is not null && ItemRefusal(old, now, item) is { } refused)
        {
            return refused;
        }

        for (var i = 0; i < old.Count; i++)
        {
            if ((i < first || i > last) && Change(old[i], now[place[i]]) is { } change)
            {
                return item is not null && i == item.Line ? $"It would {change}" : $"Line {i + 1} would {change}";
            }
        }

        if (item is not null && AfterItemRefusal(old, now, item) is { } outside)
        {
            return outside;
        }

        return HeadingRefusal(old, now, order, place, first, last);
    }

    /// <summary>A heading named in a sentence: "the heading Results", or "an empty heading" for one with no words (K3g, L7).</summary>
    public static string HeadingName(string text) => text.Length == 0 ? "an empty heading" : $"the heading {text}";

    /// <summary>The moved item read as promised: an item, at its level, under its parent, with the lines under it still under it.</summary>
    private static string? ItemRefusal(IReadOnlyList<BlockLine> old, IReadOnlyList<BlockLine> now, MovedItem item)
    {
        var moved = now[item.Line];
        if (moved.Item is null)
        {
            return $"It would {Change(old[item.Line], moved) ?? "no longer be a list item"}";
        }

        if (moved.Items.Count != item.Level)
        {
            return $"It would read at level {moved.Items.Count}";
        }

        if (moved.Parent != item.Parent)
        {
            return "It would go under another item";
        }

        for (var i = item.Line + 1; i < item.End; i++)
        {
            if (old[i].Blank && old[i].Code == LineCode.None)
            {
                continue;
            }

            // Its items from the moved one inward stay; the ones above are the moved item's own.
            var at = IndexOf(old[i].Items, item.Line);
            var promised = moved.Items.Concat(old[i].Items.Skip(at + 1));
            if (at < 0 || !now[i].Items.SequenceEqual(promised))
            {
                return $"Line {i + 1} would no longer be under it";
            }
        }

        return null;
    }

    /// <summary>
    /// The lines after a moved item's own keep their items (K3g, L2): deeper, all of them; shallower, the lines that were
    /// under its old parent after it come under it in that parent's place, as the move says, and no other line changes.
    /// </summary>
    private static string? AfterItemRefusal(IReadOnlyList<BlockLine> old, IReadOnlyList<BlockLine> now, MovedItem item)
    {
        var deeper = item.Level > old[item.Line].Items.Count;
        var parentAt = old[item.Line].Items.Count - 2;
        var oldParent = old[item.Line].Parent;
        for (var i = item.End; i < old.Count; i++)
        {
            if (old[i].Blank && old[i].Code == LineCode.None)
            {
                continue;
            }

            var promised = old[i].Items.ToArray();
            if (!deeper && parentAt >= 0 && promised.Length > parentAt && promised[parentAt] == oldParent)
            {
                promised[parentAt] = item.Line;
            }

            if (!now[i].Items.SequenceEqual(promised))
            {
                return now[i].Items.Count == 0 ? $"Line {i + 1} would leave its list" : $"Line {i + 1} would go under another item";
            }
        }

        return null;
    }

    /// <summary>What a line would become, in words after "would"; null when it reads as it did.</summary>
    private static string? Change(BlockLine was, BlockLine now)
    {
        if (was.FrontMatter != now.FrontMatter)
        {
            return now.FrontMatter ? "be hidden in the front matter" : "no longer be in the front matter";
        }

        if (was.Hidden != now.Hidden)
        {
            return now.Hidden ? "be hidden in a comment" : "no longer be hidden in a comment";
        }

        if (was.Setext != now.Setext)
        {
            return now.Setext > 0 ? "underline the words above it as a heading" : "no longer underline a heading";
        }

        // A line blank in both readings means the same as code or not, unless it enters or leaves a fence, whose blank
        // lines are kept as they are (K3g, M2).
        var blank = was.Blank && now.Blank && was.Code != LineCode.Fenced && now.Code != LineCode.Fenced;
        if (was.Code != now.Code && !blank)
        {
            return now.Code == LineCode.Fence ? "open or close a code block"
                : was.Code == LineCode.Fence ? "no longer open or close a code block"
                : was.Code == LineCode.None ? "read as code"
                : now.Code == LineCode.None ? "no longer read as code"
                : "read as another kind of code";
        }

        if ((was.Item is null) != (now.Item is null))
        {
            return now.Item is not null ? "read as a list item" : "read as the words above it";
        }

        return null;
    }

    /// <summary>Every heading of the text before in its new place with its level and its words, and no other; the headings a line move moves as its own aside.</summary>
    private static string? HeadingRefusal(IReadOnlyList<BlockLine> old, IReadOnlyList<BlockLine> read, IReadOnlyList<int> order, int[] place, int first, int last)
    {
        var oldHeadings = MarkdownSections.Headings(old);
        var newHeadings = MarkdownSections.Headings(read);
        var byLine = newHeadings.ToDictionary(heading => heading.Line);
        var moved = oldHeadings.Select(heading => place[heading.Line]).ToHashSet();
        bool Own(int line) => line >= first && line <= last;
        foreach (var heading in oldHeadings.Where(heading => !Own(heading.Line)))
        {
            var now = byLine.GetValueOrDefault(place[heading.Line]);
            if (now is null || now.Level != heading.Level || now.Text != heading.Text || now.Last - now.Line != heading.Last - heading.Line)
            {
                // An underlined heading takes a line next to it into its words; one of number signs would not (K3g, L5).
                var name = HeadingName(heading.Text);
                var remedy = heading.Last > heading.Line ? "; written with number signs it would not" : string.Empty;
                return $"{char.ToUpperInvariant(name[0])}{name[1..]} would change{remedy}";
            }
        }

        foreach (var heading in newHeadings.Where(heading => !Own(order[heading.Line])))
        {
            if (!moved.Contains(heading.Line))
            {
                return $"Line {order[heading.Line] + 1} would read as a heading";
            }
        }

        return null;
    }

    private static int IndexOf(IReadOnlyList<int> items, int line)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] == line)
            {
                return i;
            }
        }

        return -1;
    }
}
