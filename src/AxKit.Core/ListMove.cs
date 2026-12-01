namespace AxKit.Core;

/// <summary>A row of a list as the moves see it: its key, the name the words give it, whether it is a section's heading, and whether it takes part in the moves (axTask's file that does not read as an item does not).</summary>
public sealed record MoveRow(string Key, string Name, bool IsSection = false, bool CanMove = true);

/// <summary>
/// The eight moves of a list (docs/axKit/SPEC.md AX-8.18, "The unit and its parent"): Alt with Up or Down moves the
/// item one place, Alt with Page Up or Page Down to the top or the bottom of its section; Alt+Shift with them moves the
/// section past the one before or after it, or first or last.
/// </summary>
public enum ListMoveKind
{
    Up,
    Down,
    ToTop,
    ToBottom,
    SectionUp,
    SectionDown,
    SectionFirst,
    SectionLast,
}

/// <summary>
/// A move done: the keys of every row in their new order, where the row that was selected is now, the keys that
/// moved (one item, or a section's heading with its rows) in their order, and the one announcement.
/// </summary>
public sealed record ListMoved(IReadOnlyList<string> Keys, int At, IReadOnlyList<string> Moved, string Said);

/// <summary>
/// The moves of a list of the item window (docs/axKit/SPEC.md AX-8.18, the maintainer's rules of 2026-11-30; the
/// window's side is <c>AxKit.Forms/ItemForm.Order.cs</c>): the unit is the item and its parent the section, the rows
/// under a heading of the list up to the next heading. An item moves among the items of its own section and never
/// past a heading; a section moves among the sections, its heading with its rows; the rows before the first heading
/// belong to no section and stay first. Pure, tested in <c>ListMoveTests</c>.
/// </summary>
public static class ListMove
{
    /// <summary>Whether the move moves a section rather than an item.</summary>
    public static bool IsSectionMove(ListMoveKind kind) => kind >= ListMoveKind.SectionUp;

    /// <summary>
    /// Why the move cannot be asked here at all, said with the refused sound; null when it can (it may still find
    /// nothing to move past, <see cref="Of"/>). On a heading an item move is refused; in a list without headings, or
    /// on a row before the first, a section move is.
    /// </summary>
    public static string? Refused(IReadOnlyList<MoveRow> rows, int at, ListMoveKind kind)
    {
        if (at < 0 || at >= rows.Count)
        {
            return "Nothing selected";
        }

        if (!IsSectionMove(kind))
        {
            return rows[at].IsSection ? "A heading: with Shift added the keys move its section" : null;
        }

        if (!rows.Any(row => row.IsSection))
        {
            return "This list has no sections";
        }

        return HeadingOf(rows, at) < 0 ? "Not in a section: the rows before the first heading stay first" : null;
    }

    /// <summary>
    /// The list after the move of the row at <paramref name="at"/> (or of its section); null when there is nothing to
    /// move past (the first or the last already), and for a move <see cref="Refused"/> refuses.
    /// </summary>
    public static ListMoved? Of(IReadOnlyList<MoveRow> rows, int at, ListMoveKind kind)
    {
        if (Refused(rows, at, kind) is not null)
        {
            return null;
        }

        return IsSectionMove(kind) ? SectionMoved(rows, at, kind) : ItemMoved(rows, at, kind);
    }

    private static ListMoved? ItemMoved(IReadOnlyList<MoveRow> rows, int at, ListMoveKind kind)
    {
        var heading = HeadingOf(rows, at);
        var first = heading + 1;
        var end = NextHeading(rows, at);
        var to = kind switch
        {
            ListMoveKind.Up => at - 1,
            ListMoveKind.Down => at + 1,
            ListMoveKind.ToTop => first,
            _ => end - 1,
        };
        if (to < first || to >= end || to == at)
        {
            return null;
        }

        var keys = rows.Select(row => row.Key).ToList();
        var key = keys[at];
        keys.RemoveAt(at);
        keys.Insert(to, key);
        var verb = kind switch
        {
            ListMoveKind.Up => "Moved up",
            ListMoveKind.Down => "Moved down",
            ListMoveKind.ToTop => "Moved to the top",
            _ => "Moved to the bottom",
        };
        var place = $"{to - first + 1} of {end - first}";
        var within = heading >= 0 ? $" in {rows[heading].Name}" : string.Empty;
        return new ListMoved(keys, to, [key], $"{verb}: {rows[at].Name}, {place}{within}");
    }

    private static ListMoved? SectionMoved(IReadOnlyList<MoveRow> rows, int at, ListMoveKind kind)
    {
        // The blocks: the rows before the first heading (perhaps none), then each heading with its rows.
        var starts = Enumerable.Range(0, rows.Count).Where(i => rows[i].IsSection).ToList();
        var lead = starts[0];
        var sections = starts.Select((start, n) => (Start: start, End: n + 1 < starts.Count ? starts[n + 1] : rows.Count)).ToList();
        var from = sections.FindIndex(section => at >= section.Start && at < section.End);
        var to = kind switch
        {
            ListMoveKind.SectionUp => from - 1,
            ListMoveKind.SectionDown => from + 1,
            ListMoveKind.SectionFirst => 0,
            _ => sections.Count - 1,
        };
        if (to < 0 || to >= sections.Count || to == from)
        {
            return null;
        }

        var order = sections.ToList();
        var moving = order[from];
        order.RemoveAt(from);
        order.Insert(to, moving);
        var keys = rows.Take(lead).Select(row => row.Key).ToList();
        var newAt = at;
        foreach (var section in order)
        {
            if (section == moving)
            {
                newAt = keys.Count + (at - moving.Start);
            }

            keys.AddRange(Enumerable.Range(section.Start, section.End - section.Start).Select(i => rows[i].Key));
        }

        var verb = kind switch
        {
            ListMoveKind.SectionUp => "Section moved up",
            ListMoveKind.SectionDown => "Section moved down",
            ListMoveKind.SectionFirst => "Section moved to the top",
            _ => "Section moved to the bottom",
        };
        var moved = Enumerable.Range(moving.Start, moving.End - moving.Start).Select(i => rows[i].Key).ToList();
        return new ListMoved(keys, newAt, moved, $"{verb}: {rows[moving.Start].Name}, {to + 1} of {sections.Count}");
    }

    /// <summary>
    /// Ctrl+Page Up and Ctrl+Page Down in a list (AX-8.18: Page goes to the edge of the parent): the first or the last
    /// item of the section the row at <paramref name="at"/> is in (on a heading, of the section it heads; before the
    /// first heading, of those rows; in a list without headings, of the list); -1 when the section has no item. A row
    /// that cannot move (<see cref="MoveRow.CanMove"/>) is no edge, wherever a sort put it: the edge is the last row of
    /// the section that can, or the first; from a row that cannot move past that edge, -1 rather than a step the other
    /// way (the second look at 327a7a3c, M1: sorted by name, a file that does not read stood between the items). From
    /// a line of the list after the rows (axFile's "Not shown"), Ctrl+Page Up goes as from the last row and Ctrl+Page
    /// Down is the edge (the look at 277fd6ba, L3).
    /// </summary>
    public static int SectionEdge(IReadOnlyList<MoveRow> rows, int at, bool end)
    {
        if (!end && at >= rows.Count)
        {
            at = rows.Count - 1;
        }

        if (at < 0 || at >= rows.Count)
        {
            return -1;
        }

        var first = HeadingOf(rows, at) + 1;
        var after = NextHeading(rows, at);
        var to = end ? after - 1 : first;
        while (to >= first && to < after && !rows[to].CanMove)
        {
            to += end ? -1 : 1;
        }

        if (to < first || to >= after)
        {
            return -1;
        }

        // Ctrl+Page Down never goes up, nor Ctrl+Page Up down from a row of the section (from its heading it goes in).
        return (end && to < at) || (!end && to > at && at >= first) ? -1 : to;
    }

    /// <summary>
    /// The whole order after a move among the rows shown, when the app keeps rows the list does not show (axTask's
    /// done tasks hidden, a filter): <paramref name="moved"/> leave their places in <paramref name="all"/> and go, in
    /// their order, right after the shown row now before them, or right before the one now after them when they are
    /// first. Names are matched without case; a row of <paramref name="all"/> the list did not show keeps its place
    /// among the others, except in a section move: when the first row moved is one of <paramref name="headings"/>, every
    /// row of <paramref name="all"/> from it up to the next heading goes with it, the hidden ones too, so that none is
    /// left under the section before (the third look at K3, L1), and the section goes in front of the next heading after
    /// the shown row before it, or last, so that it never lands between a section and that section's hidden rows (the
    /// second look at 327a7a3c, L1). No caller passes headings yet: axTask's and axMedia's orders have none today.
    /// </summary>
    public static List<string> Among(IReadOnlyList<string> all, IReadOnlyList<string> shownAfter, IReadOnlyList<string> moved, IReadOnlyCollection<string>? headings = null)
    {
        var headingSet = new HashSet<string>(headings ?? [], StringComparer.OrdinalIgnoreCase);
        var section = moved.Count > 0 && headingSet.Contains(moved[0]);
        if (section)
        {
            var start = all.ToList().FindIndex(name => name.Equals(moved[0], StringComparison.OrdinalIgnoreCase));
            if (start >= 0)
            {
                var end = start + 1;
                while (end < all.Count && !headingSet.Contains(all[end]))
                {
                    end++;
                }

                moved = [.. all.Skip(start).Take(end - start)];
            }
        }

        var movedSet = new HashSet<string>(moved, StringComparer.OrdinalIgnoreCase);
        var rest = all.Where(name => !movedSet.Contains(name)).ToList();
        int IndexOf(string wanted) => rest.FindIndex(other => other.Equals(wanted, StringComparison.OrdinalIgnoreCase));
        var firstMoved = shownAfter.ToList().FindIndex(movedSet.Contains);
        var before = firstMoved > 0 ? shownAfter.Take(firstMoved).LastOrDefault(name => !movedSet.Contains(name)) : null;
        var after = firstMoved >= 0 ? shownAfter.Skip(firstMoved).FirstOrDefault(name => !movedSet.Contains(name)) : null;
        var at = before is not null && IndexOf(before) is >= 0 and var b ? (section ? NextHeadingFrom(b + 1) : b + 1)
            : after is not null && IndexOf(after) is >= 0 and var a ? a
            : rest.Count;
        int NextHeadingFrom(int from)
        {
            var next = rest.FindIndex(from, headingSet.Contains);
            return next < 0 ? rest.Count : next;
        }

        rest.InsertRange(at, moved);
        return rest;
    }

    /// <summary>The index of the heading over the row (the row itself when it is one); -1 before the first heading.</summary>
    private static int HeadingOf(IReadOnlyList<MoveRow> rows, int at)
    {
        for (var i = at; i >= 0; i--)
        {
            if (rows[i].IsSection)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The index of the first heading after the row, or the count of rows.</summary>
    private static int NextHeading(IReadOnlyList<MoveRow> rows, int at)
    {
        for (var i = at + 1; i < rows.Count; i++)
        {
            if (rows[i].IsSection)
            {
                return i;
            }
        }

        return rows.Count;
    }
}
