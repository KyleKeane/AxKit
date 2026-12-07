using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AxKit.Core;

/// <summary>One value a change set: the key, with the field's title as the list spells it, and the value before and after.</summary>
public sealed record ValueChange(string Key, JsonNode? Old, JsonNode? New);

/// <summary>What a change made: the changed item and the values that changed, or, with no item, the refusal's sentence.</summary>
public sealed record ItemChanged(ItemDocument? Item, IReadOnlyList<ValueChange> Changes, string? Refused);

/// <summary>
/// The one way an item's property is changed by name (docs/axTask/forms-framework.md AF-15; the maintainer's ask of
/// 2026-12-03, "updateItem(key->newValue)"): by the item window's field commands and its form, by a list's set action
/// and Set fields, by a rename, by the new item of axKit Tools, and by the items' own tool, tools\item.ps1 set, which keeps
/// the same rules in its own words. A key is a field's title, found without regard to case; a level below a field is
/// written after a full stop ("Details.Link"), and a full stop in a title is written twice ("v1..2"). A value is
/// checked against the field's type as the list's configuration gives it. Pure: nothing is written here; the changed
/// item goes to the one writer of item files (axTask's <c>ItemFile.TextWith</c>, <see cref="ItemView.Changed"/>).
/// </summary>
public static class ItemChange
{
    /// <summary>The character between the levels of a key.</summary>
    public const char Level = '.';

    /// <summary>What a key is, said when one cannot be read.</summary>
    public const string KeyRule = "A key is a field's title, with a full stop before each level below it; a full stop in a title is written twice";

    /// <summary>A field's title as a key: each full stop written twice, so that it is never read as a level.</summary>
    public static string Key(string title) => title.Replace(".", "..", StringComparison.Ordinal);

    /// <summary>Values by the fields' titles as values by keys: what a caller that holds titles hands to <see cref="Set(ItemDocument, IReadOnlyDictionary{string, JsonNode?}, bool)"/>.</summary>
    public static IReadOnlyDictionary<string, JsonNode?> Titled(IEnumerable<KeyValuePair<string, JsonNode?>> byTitle)
    {
        var keyed = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
        foreach (var (title, value) in byTitle)
        {
            keyed[Key(title)] = value;
        }

        return keyed;
    }

    /// <summary>
    /// The levels a key names, the field's title first: "Details.Link" gives Details and Link, "v1..2" gives v1.2;
    /// null for a key with an empty level ("Details." or ".Link"). An empty key is the one level of a field without a title.
    /// </summary>
    public static IReadOnlyList<string>? Levels(string key)
    {
        var levels = new List<string>();
        var level = new StringBuilder();
        for (var i = 0; i < key.Length; i++)
        {
            if (key[i] != Level)
            {
                level.Append(key[i]);
                continue;
            }

            if (i + 1 < key.Length && key[i + 1] == Level)
            {
                level.Append(Level);
                i++;
                continue;
            }

            levels.Add(level.ToString());
            level.Clear();
        }

        levels.Add(level.ToString());
        return levels.Count > 1 && levels.Any(one => one.Length == 0) ? null : levels;
    }

    /// <summary>One value set by its key; <see cref="Set(ItemDocument, IReadOnlyDictionary{string, JsonNode?}, bool)"/>.</summary>
    public static ItemChanged Set(ItemDocument item, string key, JsonNode? value, bool mayAdd = false) =>
        Set(item, new Dictionary<string, JsonNode?>(StringComparer.Ordinal) { [key] = value }, mayAdd);

    /// <summary>
    /// The item with every value set, in the map's order, as one change (one write, one step of Ctrl+Z); or the first
    /// refusal, and nothing changed. A value is taken as its field's type holds it: a choice one of its options (in
    /// the options' own spelling) or empty; a date 2027-01-31 or empty; a date and time 2027-01-31T14:00 or empty; a
    /// check true or false; a number a number or empty; a text one line; a long text, a link, and a field of a type
    /// this version does not know, any text; the Title one line that is not empty. Null is the field's empty value. A
    /// level below a field is not typed: the value is kept as it is given. A field the item lacks is refused by name,
    /// with the fields it has, unless <paramref name="mayAdd"/>: then it is added at the end (a Title first), typed by
    /// the value's own kind (<see cref="FieldTypes.OfKind"/>).
    /// </summary>
    public static ItemChanged Set(ItemDocument item, IReadOnlyDictionary<string, JsonNode?> values, bool mayAdd = false)
    {
        var changes = new List<ValueChange>();
        foreach (var (key, given) in values)
        {
            if (Levels(key) is not { } levels)
            {
                return Refusal($"{key}: {KeyRule}");
            }

            var index = item.IndexOf(levels[0]);
            if (index < 0)
            {
                if (!mayAdd)
                {
                    return Refusal(NoField(item, levels));
                }

                item = levels[0].Equals(ItemDocument.TitleField, StringComparison.OrdinalIgnoreCase)
                    ? item.WithTitle(string.Empty)
                    : item.WithField(-1, levels[0], levels.Count > 1 ? FieldTypes.Text : FieldTypes.OfKind(given), []);
                index = item.IndexOf(levels[0]);
            }

            var field = item.Fields[index];
            var spelled = Key(field.Title) + string.Concat(levels.Skip(1).Select(level => Level + Key(level)));
            JsonNode? value;
            JsonNode? oldValue;
            JsonNode? newValue;
            if (levels.Count == 1)
            {
                var (accepted, refused) = Accepted(field, given);
                if (refused is not null)
                {
                    return Refusal($"{spelled}: {refused}");
                }

                (value, oldValue, newValue) = (accepted, field.Value, accepted);
            }
            else
            {
                var (whole, old, refused) = Nested(field, levels, given);
                if (refused is not null)
                {
                    return Refusal($"{spelled}: {refused}");
                }

                (value, oldValue, newValue) = (whole, old, given);
            }

            if (!JsonNode.DeepEquals(field.Value, value))
            {
                changes.Add(new ValueChange(spelled, oldValue?.DeepClone(), newValue?.DeepClone()));
                item = item.WithValue(index, value);
            }
        }

        return new ItemChanged(item, changes, null);
    }

    /// <summary>
    /// The same change made to an item's file (<see cref="FlatItem"/>): the item read through its list's configuration
    /// (<see cref="ItemView.Of"/>; every value as text, <see cref="ItemView.Plain"/>, without one), changed by
    /// <see cref="Set(ItemDocument, IReadOnlyDictionary{string, JsonNode?}, bool)"/>, and the file as the one writer
    /// gives it (<see cref="ItemView.Changed"/>: only what changed is written); no file on a refusal.
    /// </summary>
    public static (FlatItem? File, ItemChanged Changed) SetFile(FlatItem item, ListConfig? config, IReadOnlyDictionary<string, JsonNode?> values, bool mayAdd = false)
    {
        var shown = ItemView.Document(config is null ? ItemView.Plain(item) : ItemView.Of(item, config));
        var changed = Set(shown, values, mayAdd);
        return (changed.Item is { } done ? ItemView.Changed(item, shown, done, config) : null, changed);
    }

    private static ItemChanged Refusal(string sentence) => new(null, [], sentence);

    /// <summary>"Urgency is not a field of this item. Its fields: Title, Done, Priority".</summary>
    private static string NoField(ItemDocument item, IReadOnlyList<string> levels)
    {
        var named = levels[0].Length == 0 ? "A field without a title" : levels[0];
        var sentence = $"{named} is not a field of this item. Its fields: {string.Join(", ", item.Fields.Select(field => field.Title))}";
        return levels.Count > 1 ? sentence + ". A full stop in a field's title is written twice" : sentence;
    }

    /// <summary>The value as the field's type holds it, or why the type refuses it.</summary>
    private static (JsonNode? Value, string? Refused) Accepted(ItemField field, JsonNode? given)
    {
        if (given is null)
        {
            return (FieldTypes.Empty(field.Type), null);
        }

        var known = FieldTypes.Known(field.Type);
        if (given is not JsonValue value)
        {
            return known ? (null, $"A list or an object is no value of a {FieldTypes.Spoken(field.Type)} field") : (given.DeepClone(), null);
        }

        var kind = value.GetValueKind();
        var text = FieldTypes.PlainText(value);
        var trimmed = text.Trim();
        if (field.Title.Equals(ItemDocument.TitleField, StringComparison.OrdinalIgnoreCase))
        {
            return trimmed.Length == 0 ? (null, "A title is never empty")
                : text.Contains('\n') || text.Contains('\r') ? (null, "A title is one line")
                : (JsonValue.Create(text), null);
        }

        switch (field.Type)
        {
            case FieldTypes.Check:
                if (kind is JsonValueKind.True or JsonValueKind.False)
                {
                    return (value.DeepClone(), null);
                }

                return trimmed.ToLowerInvariant() switch
                {
                    "true" => (JsonValue.Create(true), null),
                    "false" => (JsonValue.Create(false), null),
                    _ => (null, $"Not true or false: {trimmed}"),
                };
            case FieldTypes.Number:
                if (kind == JsonValueKind.Number)
                {
                    return (value.DeepClone(), null);
                }

                var number = FieldTypes.Parse(FieldTypes.Number, trimmed, [], default);
                return (number.Value, number.Refused);
            case FieldTypes.Date:
                return trimmed.Length == 0 || FieldTypes.ReadDate(JsonValue.Create(trimmed)) is not null
                    ? (JsonValue.Create(trimmed), null)
                    : (null, $"Not a date: {trimmed}. A date is written 2027-01-31, or empty for none");
            case FieldTypes.DateTime:
                return trimmed.Length == 0 || FieldTypes.ReadDateTime(JsonValue.Create(trimmed)) is not null
                    ? (JsonValue.Create(trimmed), null)
                    : (null, $"Not a date and time: {trimmed}. A date and time is written 2027-01-31T14:00, or empty for none");
            case FieldTypes.Choice:
                if (trimmed.Length == 0)
                {
                    return (JsonValue.Create(string.Empty), null);
                }

                var option = field.Options.FirstOrDefault(one => one.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
                return option is not null ? (JsonValue.Create(option), null)
                    : field.Options.Count == 0 ? (null, "This choice has no options: add them in axJSON")
                    : (null, $"{trimmed} is not one of its options: {string.Join(", ", field.Options)}");
            case FieldTypes.Text or FieldTypes.UserName or FieldTypes.Password:
                return text.Contains('\n') || text.Contains('\r') ? (null, "A text field holds one line") : (JsonValue.Create(text), null);
            case FieldTypes.LongText or FieldTypes.Link:
                return (JsonValue.Create(text), null);
            default:
                // A type this version does not know takes the value as it is given.
                return (value.DeepClone(), null);
        }
    }

    /// <summary>
    /// The field's whole value with a level below it set (<paramref name="levels"/> past the first), and the value
    /// that level held; or why not: a field or a level that holds a value of its own has no levels below it. An empty
    /// field becomes an object; a missing level is made.
    /// </summary>
    private static (JsonNode? Whole, JsonNode? Old, string? Refused) Nested(ItemField field, IReadOnlyList<string> levels, JsonNode? given)
    {
        JsonObject? root = field.Value switch
        {
            JsonObject held => (JsonObject)held.DeepClone(),
            null => new JsonObject(),
            JsonValue empty when empty.TryGetValue<string>(out var text) && text.Length == 0 => new JsonObject(),
            _ => null,
        };
        if (root is null)
        {
            return (null, null, $"{field.Title} holds a value, not fields of its own");
        }

        var at = root;
        for (var i = 1; i < levels.Count - 1; i++)
        {
            var name = MemberOf(at, levels[i]);
            switch (at[name])
            {
                case JsonObject inner:
                    at = inner;
                    break;
                case null:
                    var made = new JsonObject();
                    at[name] = made;
                    at = made;
                    break;
                default:
                    return (null, null, $"{levels[i]} holds a value, not fields of its own");
            }
        }

        var last = MemberOf(at, levels[^1]);
        var old = at[last]?.DeepClone();
        at[last] = given?.DeepClone();
        return (root, old, null);
    }

    /// <summary>The member of that name, as the object spells it, found without regard to case; the name itself when it has none.</summary>
    private static string MemberOf(JsonObject node, string name) =>
        node.Select(pair => pair.Key).FirstOrDefault(key => key.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? name;
}
