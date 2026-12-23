using AxKit.Core;

namespace AxJSON.Core;

/// <summary>
/// axJSON's moves and jumps by the bundle's key rules (SPEC.md AJ-6; bundle AX-8.18): the unit is the value
/// the caret is in (a member with its name, or an element of an array), or where the caret is in none the value on
/// the caret's line (in its indentation, after its comma), its parent the object or array that holds it.
/// Alt with an arrow moves the unit (Up and Down one place among its siblings, Page Up and Page Down to the first or
/// the last place, Right into the value before it, Left out of its parent, after it); Alt+Shift does the same to the
/// parent. Ctrl with Up and Down goes to the previous or the next sibling, Ctrl+Shift to the parent's, Ctrl with Page
/// Up and Page Down to the first and the last sibling.
/// <para>
/// A move is one <see cref="JsonEdit"/>: the characters that changed, the caret where it was in the moved value, and
/// one sentence, "model moved after permissions, 2 of 3". The values are moved as they are written: a swap exchanges
/// the values' own text and leaves every comma, space, line break and comment between them where it stands; a move
/// into or out of a container takes the value out with one comma, writes it in after the last value or after the
/// parent with the comma it needs, on a line of its own indented as its new neighbours (the container's one line
/// when the container is written on one), its own later lines indented by the same step. Where the target cannot
/// hold it, or a comment stands beside a value that would leave its place, nothing changes: the edit is of no
/// characters, with the edge and the sentence why. Pure; tested in <c>JsonMoveTests</c>.
/// </para>
/// </summary>
public static class JsonMove
{
    // ---- jumps (Ctrl with an arrow, Ctrl+Shift with Up and Down, Ctrl with Page Up and Page Down) ----

    /// <summary>Ctrl+Down: the next value among the unit's siblings, at its key or, in an array, at the value; null past the last.</summary>
    public static Element? NextSibling(string text, int caret) => Sibling(text, caret, parent: false, Go.Next);

    /// <summary>Ctrl+Up: the previous value among the unit's siblings; null before the first.</summary>
    public static Element? PreviousSibling(string text, int caret) => Sibling(text, caret, parent: false, Go.Previous);

    /// <summary>Ctrl+Shift+Down: the next value among the parent's siblings; null where there is none or no parent.</summary>
    public static Element? NextParentSibling(string text, int caret) => Sibling(text, caret, parent: true, Go.Next);

    /// <summary>Ctrl+Shift+Up: the previous value among the parent's siblings.</summary>
    public static Element? PreviousParentSibling(string text, int caret) => Sibling(text, caret, parent: true, Go.Previous);

    /// <summary>Ctrl+Page Up: the first of the unit's siblings, itself when the caret is elsewhere in it; null where the caret is there already.</summary>
    public static Element? FirstSibling(string text, int caret) => Sibling(text, caret, parent: false, Go.First);

    /// <summary>Ctrl+Page Down: the last of the unit's siblings.</summary>
    public static Element? LastSibling(string text, int caret) => Sibling(text, caret, parent: false, Go.Last);

    private enum Go
    {
        Next,
        Previous,
        First,
        Last,
    }

    private static Element? Sibling(string text, int caret, bool parent, Go go)
    {
        // Forgiving, as the outline: the values before a problem are there to go to.
        if (JsonParser.Parse(text).Root is not { } root)
        {
            return null;
        }

        // The unit and its parent are the moves' (Locate): the innermost value at the caret and the one around it.
        var chain = Chain(text, root, caret);
        var innermost = chain[^1];
        if (parent)
        {
            return chain.Count < 3 ? null : Sibling(chain[^2], chain[^3], go, caret);
        }

        if (chain.Count > 1 && !Between(text, innermost, caret))
        {
            return Sibling(innermost, chain[^2], go, caret);
        }

        // The caret in a container and on none of its values (anywhere on the document's own value outside its
        // members, as on its first brace after Ctrl+Home; on a blank line between two members): its values are the
        // ones to go to, the next after the caret, the last before it, the first and the last.
        var children = innermost.Children;
        if (!innermost.IsContainer || children.Count == 0)
        {
            return null;
        }

        var target = go switch
        {
            Go.Next => children.FindIndex(child => child.KeyStart > caret),
            Go.Previous => children.FindLastIndex(child => child.End < caret),
            Go.First => 0,
            _ => children.Count - 1,
        };
        return target < 0 ? null : Spoken(innermost, target);
    }

    /// <summary>The sibling of a value in its container that <paramref name="go"/> names, spoken; null where there is none or the caret is on it already.</summary>
    private static Element? Sibling(JsonNode unit, JsonNode container, Go go, int caret)
    {
        var index = container.Children.IndexOf(unit);
        var target = go switch
        {
            Go.Next => index + 1,
            Go.Previous => index - 1,
            Go.First => 0,
            _ => container.Children.Count - 1,
        };
        if (target < 0 || target >= container.Children.Count || (target == index && caret == unit.KeyStart))
        {
            return null;
        }

        return Spoken(container, target);
    }

    /// <summary>A value as the navigation keys say it (AJ-2.2): a member as a key, "model: opus"; an element with its place, "Item 2 of 5, Read".</summary>
    private static Element Spoken(JsonNode container, int index)
    {
        var node = container.Children[index];
        return container.Kind == TokenKind.OpenObject
            ? new JsonKey(node.KeyStart, node.Key ?? string.Empty, JsonOutline.Preview(node), node.IsContainer)
            : new JsonItem(node.Start, index + 1, container.Children.Count, JsonOutline.Preview(node));
    }

    /// <summary>
    /// Whether the caret is on a line inside a container's brackets that holds neither bracket (a blank line or a
    /// comment line, the innermost value of <see cref="Chain"/> being the container): on its bracket lines the
    /// container is the unit, as for the moves.
    /// </summary>
    private static bool Between(string text, JsonNode node, int caret)
    {
        if (!node.IsContainer || caret <= node.Start || caret >= node.End)
        {
            return false;
        }

        var lineStart = caret == 0 ? 0 : text.LastIndexOf('\n', caret - 1) + 1;
        var lineEnd = text.IndexOf('\n', caret);
        return lineStart > node.Start && lineEnd >= 0 && lineEnd < node.End - 1;
    }

    // ---- moves (Alt with an arrow on the unit, Alt+Shift on its parent) ----

    /// <summary>
    /// Alt+Up and Alt+Down (<paramref name="direction"/> -1 or 1), with <paramref name="parent"/> Alt+Shift: the value
    /// one place before or after among its siblings, its text exchanged with the passed one's. "model moved after
    /// permissions, 2 of 3"; at the edge nothing, "model is the first in its object: nothing moved".
    /// </summary>
    public static JsonEdit Step(string text, int caret, int direction, bool parent)
    {
        if (Locate(text, caret, parent, out var refused) is not { } at)
        {
            return refused;
        }

        var to = at.Index + direction;
        if (to < 0 || to >= at.Container.Children.Count)
        {
            return Nothing(caret, JsonWords.AtEdge(Who(at), last: direction > 0, InObject(at.Container)));
        }

        var passed = at.Container.Children[to];
        var said = JsonWords.MovedPast(Who(at), before: direction < 0, Label(passed, at.Container), to + 1, at.Container.Children.Count);
        return Reorder(text, caret, at, to, said);
    }

    /// <summary>
    /// Alt+Page Up and Alt+Page Down (<paramref name="toEnd"/>), with <paramref name="parent"/> Alt+Shift: the value
    /// first or last among its siblings, the others keeping their order. "model moved first, 1 of 3".
    /// </summary>
    public static JsonEdit ToEdge(string text, int caret, bool toEnd, bool parent)
    {
        if (Locate(text, caret, parent, out var refused) is not { } at)
        {
            return refused;
        }

        var count = at.Container.Children.Count;
        var to = toEnd ? count - 1 : 0;
        if (to == at.Index)
        {
            return Nothing(caret, JsonWords.AtEdge(Who(at), last: toEnd, InObject(at.Container)));
        }

        return Reorder(text, caret, at, to, JsonWords.MovedToEdge(Who(at), last: toEnd, to + 1, count));
    }

    /// <summary>
    /// Alt+Right, with <paramref name="parent"/> Alt+Shift+Right: the value into the value before it, an object or an
    /// array, as its last member or element. A member goes only into an object that has no member of its name, an
    /// element only into an array. "model moved into settings, 3 of 3".
    /// </summary>
    public static JsonEdit Into(string text, int caret, bool parent)
    {
        if (Locate(text, caret, parent, out var refused) is not { } at)
        {
            return refused;
        }

        var unit = at.Unit;
        var container = at.Container;
        var who = Who(at);
        if (at.Index == 0)
        {
            return Nothing(caret, JsonWords.NothingBefore(who));
        }

        var target = container.Children[at.Index - 1];
        if (!target.IsContainer)
        {
            return Nothing(caret, JsonWords.BeforeIsNoContainer(who));
        }

        if (target.Kind != container.Kind)
        {
            return Nothing(caret, InObject(container) ? JsonWords.BeforeIsArray(who) : JsonWords.BeforeIsObject(who));
        }

        if (unit.Key is { } key && target.Children.Any(child => child.Key == key))
        {
            return Nothing(caret, JsonWords.HasMemberAlready(Label(target, container), key));
        }

        if (Removal(text, container, at.Index) is not { } removal || Comment(text, target) is not null)
        {
            return Nothing(caret, JsonWords.CommentBeside(who));
        }

        // The value written as the target's last: on a line of its own indented as the target's last value, or two
        // spaces (the file's own step) deeper than the target's line when it is empty, or on the target's one line.
        var newline = JsonText.NewLine(text);
        var oldIndent = JsonText.IndentOf(text, unit.KeyStart);
        var step = IndentStep(oldIndent, JsonText.IndentOf(text, container.Start));
        var close = target.End - 1;
        int start;
        int length;
        string before;
        string newIndent;
        string after;
        if (target.Children.Count == 0)
        {
            (start, length) = (target.Start, target.End - target.Start);
            var open = target.Kind == TokenKind.OpenObject ? "{" : "[";
            var shut = target.Kind == TokenKind.OpenObject ? "}" : "]";
            if (OneLine(text, container))
            {
                (before, newIndent, after) = (open, oldIndent, shut);
            }
            else
            {
                var targetIndent = JsonText.IndentOf(text, target.KeyStart);
                (before, newIndent, after) = (open + newline + targetIndent + step, targetIndent + step, newline + targetIndent + shut);
            }
        }
        else
        {
            var last = target.Children[^1];
            var between = text[last.End..close];
            (start, length) = (last.End, close - last.End);
            if (OneLine(text, target))
            {
                (before, newIndent, after) = (", ", oldIndent, between.EndsWith(' ') ? " " : string.Empty);
            }
            else
            {
                // The closing bracket where it stood: on a line of its own, or on the last value's line.
                newIndent = JsonText.IndentOf(text, last.KeyStart);
                var closing = between.Contains('\n') ? newline + between[(between.LastIndexOf('\n') + 1)..] : string.Empty;
                (before, after) = ("," + newline + newIndent, closing);
            }
        }

        var (written, offset) = Reindent(text[unit.KeyStart..unit.End], oldIndent, newIndent, caret - unit.KeyStart);
        var inserted = before + written + after;

        // The removal is after the target, so the insertion's place does not move.
        var result = Apply(text, [(start, length, inserted), removal]);
        var moved = start + before.Length;
        var count = target.Children.Count + 1;
        return Diff(text, result, moved + offset, JsonWords.MovedInto(who, IntoWords(target, container), count));
    }

    /// <summary>
    /// Alt+Left, with <paramref name="parent"/> Alt+Shift+Left: the value out of its parent, after the parent among the
    /// parent's siblings. A member goes out only into an object that has no member of its name, an element only into
    /// an array; a value of the document's top level stays. "model moved out of settings, 2 of 3".
    /// </summary>
    public static JsonEdit Out(string text, int caret, bool parent)
    {
        if (Locate(text, caret, parent, out var refused) is not { } at)
        {
            return refused;
        }

        var unit = at.Unit;
        var container = at.Container;
        var who = Who(at);
        if (at.Grand is not { } grand)
        {
            return Nothing(caret, JsonWords.AtTopLevel(who));
        }

        if (grand.Kind != container.Kind)
        {
            return Nothing(caret, InObject(grand) ? JsonWords.NoNameForObject(who) : JsonWords.NameForArray(who));
        }

        if (unit.Key is { } key && grand.Children.Any(child => child.Key == key))
        {
            return Nothing(caret, JsonWords.AroundHasMemberAlready(Label(container, grand), key));
        }

        var place = grand.Children.IndexOf(container);
        var afterParent = text[container.End..(place == grand.Children.Count - 1 ? grand.End - 1 : grand.Children[place + 1].KeyStart)];
        if (Removal(text, container, at.Index) is not { } removal || !JsonText.Plain(afterParent))
        {
            return Nothing(caret, JsonWords.CommentBeside(who));
        }

        // Written just after the parent with the comma it needs, on a line of its own indented as the parent, or on
        // the parent's container's one line.
        var oldIndent = JsonText.IndentOf(text, unit.KeyStart);
        var oneLine = OneLine(text, grand);
        var newIndent = oneLine ? oldIndent : JsonText.IndentOf(text, container.KeyStart);
        var before = oneLine ? ", " : "," + JsonText.NewLine(text) + newIndent;
        var (written, offset) = Reindent(text[unit.KeyStart..unit.End], oldIndent, newIndent, caret - unit.KeyStart);

        // The removal is inside the parent, before the insertion: the moved value's place shifts by what it took out.
        var result = Apply(text, [removal, (container.End, 0, before + written)]);
        var moved = container.End - removal.Length + removal.Text.Length + before.Length;
        return Diff(text, result, moved + offset, JsonWords.MovedOut(who, OutOfWords(container, grand), place + 2, grand.Children.Count + 1));
    }

    // ---- what the moves share ----

    /// <summary>The value a move acts on, the container that holds it, its place there, and the container around that (null at the top level).</summary>
    private sealed record Located(JsonNode Unit, JsonNode Container, int Index, JsonNode? Grand);

    /// <summary>
    /// The unit at the caret, or its parent, from one reading of the text; null where the document is not JSON, is
    /// empty, or the value has no container, with <paramref name="refused"/> the edit that says why (<see cref="Refusal"/>).
    /// </summary>
    private static Located? Locate(string text, int caret, bool parent, out JsonEdit refused)
    {
        var tree = JsonParser.Parse(text);
        refused = Refusal(text, tree, caret, parent);
        if (tree.Problem is not null || tree.Root is not { } root)
        {
            return null;
        }

        var chain = Chain(text, root, caret);
        var level = chain.Count - 1 - (parent ? 1 : 0);
        if (level < 1)
        {
            return null;
        }

        var unit = chain[level];
        var container = chain[level - 1];
        return new Located(unit, container, container.Children.IndexOf(unit), level >= 2 ? chain[level - 2] : null);
    }

    /// <summary>The sentence of a move <see cref="Locate"/> finds nothing for, from the tree it read.</summary>
    private static JsonEdit Refusal(string text, JsonTree tree, int caret, bool parent)
    {
        if (tree.Problem is { } problem)
        {
            return Nothing(caret, JsonWords.NotValidNothingMoved(JsonOutline.Line(text, problem.Start), problem.Message));
        }

        if (tree.Root is null)
        {
            return Nothing(caret, JsonWords.DocumentEmpty);
        }

        return Nothing(caret, parent ? JsonWords.NoParent : JsonWords.WholeDocument);
    }

    /// <summary>
    /// The values from the root to the innermost one at the caret: a member's key counting as the member and the place
    /// just after a value as the value (<see cref="JsonOffers.At"/>'s rule), and, where the caret is on none of a
    /// container's values, the value on the caret's line (<see cref="OnLine"/>).
    /// </summary>
    private static List<JsonNode> Chain(string text, JsonNode root, int caret)
    {
        var chain = new List<JsonNode> { root };
        var node = root;
        while (node.IsContainer
            && (JsonText.ChildAt(node, caret) ?? OnLine(text, node, caret)) is { } inside)
        {
            chain.Add(inside);
            node = inside;
        }

        return chain;
    }

    /// <summary>
    /// The value of a container on the caret's line, with the caret inside the container's brackets and on none of
    /// its values (AJ-6.1): the first one starting on that line at or after the caret (the caret in its indentation),
    /// else the last one ending on that line before the caret (after its comma, at the line's end). Null on the
    /// container's own bracket lines, on blank lines and on comment lines: there the container is the unit.
    /// </summary>
    private static JsonNode? OnLine(string text, JsonNode container, int caret)
    {
        if (caret <= container.Start || caret >= container.End)
        {
            return null;
        }

        var lineStart = caret == 0 ? 0 : text.LastIndexOf('\n', caret - 1) + 1;
        var lineEnd = text.IndexOf('\n', caret);
        lineEnd = lineEnd < 0 ? text.Length : lineEnd;
        return container.Children.FirstOrDefault(child => child.KeyStart >= caret && child.KeyStart < lineEnd)
            ?? container.Children.LastOrDefault(child => child.End <= caret && child.End >= lineStart);
    }

    /// <summary>The value moved to place <paramref name="to"/> among its siblings, every value's own text moved and every separator left where it is; the caret where it was in the value.</summary>
    private static JsonEdit Reorder(string text, int caret, Located at, int to, string said)
    {
        var children = at.Container.Children;
        var (low, high) = (Math.Min(at.Index, to), Math.Max(at.Index, to));
        var order = Enumerable.Range(low, high - low + 1).ToList();
        order.Remove(at.Index);
        order.Insert(to - low, at.Index);
        var built = new System.Text.StringBuilder();
        var moved = 0;
        for (var i = 0; i < order.Count; i++)
        {
            if (i > 0)
            {
                // The separator that stood at this place: its comma, its spacing, any comment in it.
                built.Append(text, children[low + i - 1].End, children[low + i].KeyStart - children[low + i - 1].End);
            }

            var child = children[order[i]];
            if (order[i] == at.Index)
            {
                moved = children[low].KeyStart + built.Length;
            }

            built.Append(text, child.KeyStart, child.End - child.KeyStart);
        }

        var start = children[low].KeyStart;
        var result = text[..start] + built + text[children[high].End..];
        return Diff(text, result, moved + Math.Clamp(caret - at.Unit.KeyStart, 0, at.Unit.End - at.Unit.KeyStart), said);
    }

    /// <summary>
    /// Taking value <paramref name="index"/> out of its container: with the comma after it, or the one before it for
    /// the last; the container written empty, "{}" or "[]", when it was the only one. Null where a comment stands
    /// before or after it (it would be lost or left beside another value).
    /// </summary>
    private static (int Start, int Length, string Text)? Removal(string text, JsonNode container, int index)
    {
        var children = container.Children;
        var unit = children[index];
        var last = index == children.Count - 1;
        var gapBefore = text[(index == 0 ? container.Start + 1 : children[index - 1].End)..unit.KeyStart];
        var gapAfter = text[unit.End..(last ? container.End - 1 : children[index + 1].KeyStart)];
        if (!JsonText.Plain(gapBefore) || !JsonText.Plain(gapAfter))
        {
            return null;
        }

        if (children.Count == 1)
        {
            return (container.Start + 1, container.End - 1 - (container.Start + 1), string.Empty);
        }

        return last
            ? (children[index - 1].End, unit.End - children[index - 1].End, string.Empty)
            : (unit.KeyStart, children[index + 1].KeyStart - unit.KeyStart, string.Empty);
    }

    /// <summary>Where a comment stands inside a container between its values or by its brackets; null for none (its values' own insides are not looked at).</summary>
    private static string? Comment(string text, JsonNode container)
    {
        var children = container.Children;
        if (children.Count == 0)
        {
            var inside = text[(container.Start + 1)..(container.End - 1)];
            return inside.Trim().Length == 0 ? null : inside;
        }

        var after = text[children[^1].End..(container.End - 1)];
        return JsonText.Plain(after) ? null : after;
    }

    /// <summary>The value's own later lines indented from <paramref name="from"/> to <paramref name="to"/>, and the caret's offset in it carried along.</summary>
    private static (string Text, int Offset) Reindent(string value, string from, string to, int offset)
    {
        if (from == to || !value.Contains('\n'))
        {
            return (value, Math.Clamp(offset, 0, value.Length));
        }

        var built = new System.Text.StringBuilder();
        var newOffset = -1;
        var at = 0;
        while (at <= value.Length)
        {
            var end = value.IndexOf('\n', at);
            var line = end < 0 ? value[at..] : value[at..(end + 1)];
            var take = 0;
            var put = string.Empty;
            if (at > 0 && line.StartsWith(from, StringComparison.Ordinal))
            {
                (take, put) = (from.Length, to);
            }

            if (newOffset < 0 && offset < at + line.Length + (end < 0 ? 1 : 0))
            {
                newOffset = built.Length + put.Length + Math.Max(0, offset - at - take);
            }

            built.Append(put).Append(line, take, line.Length - take);
            if (end < 0)
            {
                break;
            }

            at = end + 1;
        }

        return (built.ToString(), newOffset < 0 ? built.Length : newOffset);
    }

    /// <summary>Changes of the text at places that do not overlap, applied from the last to the first.</summary>
    private static string Apply(string text, IEnumerable<(int Start, int Length, string Text)> changes)
    {
        var result = text;
        foreach (var (start, length, inserted) in changes.OrderByDescending(change => change.Start))
        {
            result = result[..start] + inserted + result[(start + length)..];
        }

        return result;
    }

    /// <summary>The one edit from the text to the result: the characters between their common start and their common end.</summary>
    private static JsonEdit Diff(string text, string result, int caret, string said)
    {
        var prefix = 0;
        var most = Math.Min(text.Length, result.Length);
        while (prefix < most && text[prefix] == result[prefix])
        {
            prefix++;
        }

        var suffix = 0;
        while (suffix < most - prefix && text[^(suffix + 1)] == result[^(suffix + 1)])
        {
            suffix++;
        }

        return new JsonEdit(prefix, text.Length - prefix - suffix, result[prefix..(result.Length - suffix)], Math.Clamp(caret, 0, result.Length), said);
    }

    private static JsonEdit Nothing(int caret, string said) => new(caret, 0, string.Empty, caret, said, Edge: true);

    /// <summary>The unit as it is said: a member by its name, an element by its value, "Read" or "object with 2 keys".</summary>
    private static string Who(Located at) => Label(at.Unit, at.Container);

    private static string Label(JsonNode node, JsonNode container) =>
        container.Kind == TokenKind.OpenObject ? node.Key ?? string.Empty : JsonOutline.Preview(node);

    private static bool InObject(JsonNode container) => container.Kind == TokenKind.OpenObject;

    /// <summary>The container a value went into: a member by its name, an element as "the array before it".</summary>
    private static string IntoWords(JsonNode target, JsonNode container) =>
        InObject(container) ? target.Key ?? string.Empty : JsonWords.ContainerBefore(InObject(target));

    /// <summary>The parent a value came out of: a member by its name, an element as "the array it was in".</summary>
    private static string OutOfWords(JsonNode container, JsonNode grand) =>
        InObject(grand) ? container.Key ?? string.Empty : JsonWords.ContainerWasIn(InObject(container));

    private static bool OneLine(string text, JsonNode node) => !text.AsSpan(node.Start, node.End - node.Start).Contains('\n');

    /// <summary>One step of indentation: what the value's line has beyond its container's line, or two spaces where that is nothing.</summary>
    private static string IndentStep(string valueIndent, string containerIndent) =>
        valueIndent.Length > containerIndent.Length && valueIndent.StartsWith(containerIndent, StringComparison.Ordinal)
            ? valueIndent[containerIndent.Length..]
            : "  ";
}
