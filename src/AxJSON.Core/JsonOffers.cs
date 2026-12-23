using AxKit.Core;

namespace AxJSON.Core;

/// <summary>
/// Where the caret is in a document: the innermost value it stands in or on whose key it stands, the way there from
/// the root (each step a member's name, or null for an entry of a list), and the object or list that holds the value.
/// </summary>
public sealed record JsonPlace(JsonNode Node, IReadOnlyList<string?> Path, JsonNode? Parent);

/// <summary>One change to the text: what replaces which characters, where the caret stands after, and what is said; a change of no characters with <paramref name="Edge"/> is a refusal, said after the edge sound (<see cref="JsonMove"/>).</summary>
public sealed record JsonEdit(int Start, int Length, string Text, int Caret, string Said, bool Edge = false);

/// <summary>
/// A list to choose from in place of typing: its name, its lines, the line it starts on, and the change each line
/// makes to the text.
/// </summary>
public sealed record JsonOffer(string Name, IReadOnlyList<string> Lines, int Selected, Func<int, JsonEdit> Choose);

/// <summary>
/// What axJSON offers for a file it has an options table for (SPEC.md AJ-5; docs/axTask/forms-framework.md section
/// 12): at a value that is one of a few, the values; in an object, the members it can have and does not have yet.
/// The table is the bundle's (<see cref="ListOptions"/>): a list's configuration by its <c>"format"</c>, an item of
/// a list by its <c>"schema"</c> link to that configuration. Nothing here validates: a file is never refused, and a
/// place the table does not know simply has nothing to offer. Pure; the window shows the list and applies the edit.
/// </summary>
public static class JsonOffers
{
    /// <summary>
    /// The table for a document, from the document itself: the list configuration's own for a root whose
    /// <c>"format"</c> is that format; for a root with a <c>"schema"</c> link, the table of an item, made from the
    /// configuration the link names (<paramref name="readLinked"/> gives that file's text, or null when it is not
    /// there; only a plain file name is followed, never a path). Null for any other document.
    /// </summary>
    public static OptionsTable? TableOf(JsonNode? root, Func<string, string?> readLinked)
    {
        if (root is not { Kind: TokenKind.OpenObject })
        {
            return null;
        }

        if (Member(root, ListConfig.FormatKey) is { Kind: TokenKind.String } format)
        {
            return format.Value == ListConfig.Format ? ListOptions.Table : null;
        }

        if (Member(root, FlatItem.SchemaKey) is { Kind: TokenKind.String } link
            && link.Value.Length > 0 && link.Value == Path.GetFileName(link.Value) && link.Value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
            && readLinked(link.Value) is { } text && ListConfig.FormatOf(text) == ListConfig.Format)
        {
            try
            {
                return ListOptions.ForItem(ListConfig.Parse(text));
            }
            catch (Exception ex) when (ex is InvalidDataException or System.Text.Json.JsonException or InvalidOperationException)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>The longest file a link is followed to (AJ-5.4): a list's configuration is a few thousand characters.</summary>
    public const long MaxLinkedFile = 1024 * 1024;

    /// <summary>
    /// The text of the file a document links to (AJ-5.4), the <c>readLinked</c> of <see cref="TableOf"/>: a file of
    /// that name beside the document at <paramref name="path"/>, read only where <paramref name="isLocal"/> says the
    /// folder is on a drive of this computer (so that the window never waits on a network), only when it is at most
    /// <see cref="MaxLinkedFile"/>, and never anywhere else: the name is a plain file name by the time it comes here.
    /// Null for a document not saved yet, a folder elsewhere, a file too large or missing, or one that cannot be read.
    /// </summary>
    public static string? ReadLinked(string? path, string name, Func<string, bool> isLocal)
    {
        if (path is null || Path.GetDirectoryName(path) is not { Length: > 0 } folder || !isLocal(folder))
        {
            return null;
        }

        try
        {
            var linked = new FileInfo(Path.Combine(folder, name));
            return linked.Exists && linked.Length <= MaxLinkedFile ? File.ReadAllText(linked.FullName) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>The innermost value at the caret, counting a member's key as the member's; null for an empty document.</summary>
    public static JsonPlace? At(JsonNode? root, int caret)
    {
        if (root is null)
        {
            return null;
        }

        var path = new List<string?>();
        var node = root;
        JsonNode? parent = null;
        while (node.IsContainer)
        {
            // The last child that holds the caret: after a value's last character still counts as that value.
            if (JsonText.ChildAt(node, caret) is not { } inside)
            {
                break;
            }

            path.Add(node.Kind == TokenKind.OpenObject ? inside.Key : null);
            parent = node;
            node = inside;
        }

        return new JsonPlace(node, path, parent);
    }

    /// <summary>
    /// The values the member at the caret can take, to choose one in place of what stands there; or the one
    /// sentence that says why there is no such list here.
    /// </summary>
    public static (JsonOffer? Offer, string? Said) Values(string text, int caret, Func<string, string?> readLinked)
    {
        var (node, member, said) = MemberWithValues(text, caret, readLinked);
        if (node is null || member is null)
        {
            return (null, said);
        }

        var now = member.Values.ToList().FindIndex(value => value == node.Value);
        var key = node.Key ?? string.Empty;
        return (new JsonOffer(JsonWords.KeyAndValue(key, member.What), member.Values, Math.Max(0, now), chosen => Written(node, member, chosen, JsonWords.KeyAndValue(key, member.Values[chosen]))), null);
    }

    /// <summary>
    /// The value of the member at the caret changed in line to the next of its values (<paramref name="direction"/>
    /// 1) or the one before (-1), said with its place among them ("type: date, 4 of 8"); a value that is none of
    /// them goes to the first, or from the other side to the last. At an end nothing changes: no edit, the value
    /// and that it is the last or the first, and <c>Edge</c> for the window's sound. Where there are no values, the
    /// sentence of <see cref="Values"/> and no edge.
    /// </summary>
    public static (JsonEdit? Edit, string Said, bool Edge) Step(string text, int caret, int direction, Func<string, string?> readLinked)
    {
        var (node, member, said) = MemberWithValues(text, caret, readLinked);
        if (node is null || member is null)
        {
            return (null, said ?? string.Empty, false);
        }

        var values = member.Values;
        var now = values.ToList().FindIndex(value => value == node.Value);
        var next = now < 0 ? (direction > 0 ? 0 : values.Count - 1) : now + direction;
        var key = node.Key ?? string.Empty;
        if (next < 0 || next >= values.Count)
        {
            return (null, JsonWords.SteppedToEnd(key, values[now], last: direction > 0, values.Count), true);
        }

        return (Written(node, member, next, JsonWords.Stepped(key, values[next], next + 1, values.Count)), string.Empty, false);
    }

    /// <summary>One of a member's values written in place of the value that stands there, quoted as it needs, the caret on it.</summary>
    private static JsonEdit Written(JsonNode node, OptionMember member, int chosen, string said)
    {
        var value = member.Values[chosen];
        return new JsonEdit(node.Start, node.End - node.Start, member.Quoted ? JsonScanner.Quote(value) : value, node.Start, said);
    }

    /// <summary>The member at the caret and its values, or the one sentence that says why there are none here.</summary>
    private static (JsonNode? Node, OptionMember? Member, string? Said) MemberWithValues(string text, int caret, Func<string, string?> readLinked)
    {
        var (tree, table, said) = Read(text, readLinked);
        if (table is null || tree.Root is null)
        {
            return (null, null, said);
        }

        var place = At(tree.Root, caret)!;
        var node = place.Node;
        if (node.IsContainer || node.Key is null || place.Parent is not { Kind: TokenKind.OpenObject })
        {
            return (null, null, JsonWords.NoValuesHere);
        }

        if (table.KindAt(place.Path.Take(place.Path.Count - 1).ToList())?.Member(node.Key) is not { } member)
        {
            return (null, null, JsonWords.NotAnOptionsMember(node.Key));
        }

        if (member.Values.Count == 0)
        {
            return (null, null, JsonWords.AnyValue(node.Key, member.What));
        }

        return (node, member, null);
    }

    /// <summary>
    /// The members the object at the caret can have and does not have yet, each with what it is, to add one with its
    /// first value at the object's end; or the one sentence that says why there is no such list here.
    /// </summary>
    public static (JsonOffer? Offer, string? Said) Members(string text, int caret, Func<string, string?> readLinked)
    {
        var (tree, table, said) = Read(text, readLinked);
        if (table is null || tree.Root is null)
        {
            return (null, said);
        }

        // The object the caret is in: the value itself when it is one, the object that holds it otherwise.
        var place = At(tree.Root, caret)!;
        var holder = place.Node;
        IReadOnlyList<string?> path = place.Path;
        if (holder.Kind != TokenKind.OpenObject)
        {
            if (place.Parent is not { Kind: TokenKind.OpenObject } parent)
            {
                return (null, JsonWords.NoMembersHere);
            }

            holder = parent;
            path = place.Path.Take(place.Path.Count - 1).ToList();
        }

        if (table.KindAt(path) is not { } kind)
        {
            return (null, JsonWords.NoMembersForObject);
        }

        var lacking = kind.Members.Where(member => Member(holder, member.Name) is null).ToList();
        if (lacking.Count == 0)
        {
            return (null, JsonWords.EveryMember(kind.What));
        }

        return (new JsonOffer(JsonWords.AddMemberTo(kind.What), lacking.Select(member => JsonWords.KeyAndValue(member.Name, member.What)).ToList(), 0,
            chosen => Added(text, holder, lacking[chosen])), null);
    }

    /// <summary>
    /// The member written as the object's last, on a line of its own, indented as the member before it (two spaces
    /// deeper than the object's line when it is the first), with the comma the member before it then needs; the
    /// caret goes to the new value.
    /// </summary>
    private static JsonEdit Added(string text, JsonNode holder, OptionMember member)
    {
        var newline = JsonText.NewLine(text);
        var close = holder.End - 1;
        var name = JsonScanner.Quote(member.Name);
        var written = $"{name}: {member.First}";

        // The edit, with the caret on the new member's value.
        JsonEdit Edit(int from, int length, string inserted) =>
            new(from, length, inserted, from + inserted.IndexOf(written, StringComparison.Ordinal) + name.Length + 2, JsonWords.Added(member.Name, member.What));

        // Where a comment stands before the closing brace nothing is guessed about it, and nothing is written.
        JsonEdit Refused(int at) => new(at, 0, string.Empty, at, JsonWords.NotAdded(member.Name));

        if (holder.Children.Count == 0)
        {
            if (text[(holder.Start + 1)..close].Trim().Length > 0)
            {
                // An empty object that holds a comment: written afresh, it would lose the comment.
                return Refused(holder.Start + 1);
            }

            var indent = JsonText.IndentOf(text, holder.Start);
            return Edit(holder.Start, holder.End - holder.Start, "{" + newline + indent + "  " + written + newline + indent + "}");
        }

        // From the last member's end to the closing brace: white space, and a trailing comma if the text has one.
        var last = holder.Children[^1];
        var between = text[last.End..close];
        if (!JsonText.Plain(between))
        {
            return Refused(last.End);
        }

        if (!text[holder.Start..holder.End].Contains('\n'))
        {
            // An object on one line stays on one line.
            return Edit(last.End, close - last.End, ", " + written + (between.EndsWith(' ') ? " " : string.Empty));
        }

        var lineIndent = between.Contains('\n') ? between[(between.LastIndexOf('\n') + 1)..] : string.Empty;
        return Edit(last.End, close - last.End, "," + newline + JsonText.IndentOf(text, last.KeyStart) + written + newline + lineIndent);
    }

    private static (JsonTree Tree, OptionsTable? Table, string? Said) Read(string text, Func<string, string?> readLinked)
    {
        var tree = JsonParser.Parse(text);
        if (tree.Problem is { } problem)
        {
            return (tree, null, JsonText.NotValid(text, problem));
        }

        var table = TableOf(tree.Root, readLinked);
        return (tree, table, table is null ? JsonWords.NoOptionsForFile : null);
    }

    private static JsonNode? Member(JsonNode holder, string name) => holder.Children.FirstOrDefault(child => child.Key == name);
}
