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
    /// Why the text <paramref name="after"/> would mean something other than <paramref name="before"/> moved as
    /// promised, in words to be said before "nothing moved" or "nothing changed"; null when it reads as promised.
    /// <paramref name="order"/>: for each line after, the index of the line before that it is (the same number of
    /// lines); <paramref name="first"/> to <paramref name="last"/>, the lines before that a line move moves as its own
    /// (first above last for none); <paramref name="item"/>, a list depth move's promise.
    /// </summary>
    public static string? Refusal(string before, string after, IReadOnlyList<int> order, int first, int last, MovedItem? item = null)
    {
        var old = MarkdownBlocks.Read(before);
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

        return HeadingRefusal(before, after, order, place, first, last);
    }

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

    /// <summary>What a line would become, in words after "would"; null when it reads as it did.</summary>
    private static string? Change(BlockLine was, BlockLine now)
    {
        if (was.Hidden != now.Hidden)
        {
            return now.Hidden ? "be hidden in a comment" : "no longer be hidden in a comment";
        }

        if (was.Setext != now.Setext)
        {
            return now.Setext > 0 ? "underline the words above it as a heading" : "no longer underline a heading";
        }

        if (was.Code != now.Code)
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
    private static string? HeadingRefusal(string before, string after, IReadOnlyList<int> order, int[] place, int first, int last)
    {
        var oldHeadings = MarkdownSections.Headings(before, MarkdownSections.Lines.Of(before));
        var newHeadings = MarkdownSections.Headings(after, MarkdownSections.Lines.Of(after));
        bool Own(int line) => line >= first && line <= last;
        foreach (var heading in oldHeadings.Where(heading => !Own(heading.Line)))
        {
            var line = place[heading.Line];
            var now = newHeadings.Find(other => other.Line == line);
            if (now is null || now.Level != heading.Level || now.Text != heading.Text || now.Last - now.Line != heading.Last - heading.Line)
            {
                return $"The heading {heading.Text} would change";
            }
        }

        foreach (var heading in newHeadings.Where(heading => !Own(order[heading.Line])))
        {
            if (!oldHeadings.Any(other => place[other.Line] == heading.Line))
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
