using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AxKit.Core;

/// <summary>How a condition compares a field's value with the query's (docs/axKit/item-query.md IQ-6).</summary>
public enum QueryComparison
{
    Is,
    IsNot,
    Has,
    HasNo,
    Before,
    After,
    Below,
    Above,
    IsEmpty,
    IsNotEmpty,
}

/// <summary>Which items a query looks at (IQ-9): both halves, the open ones, or the closed ones.</summary>
public enum QueryScope
{
    Both,
    Open,
    Closed,
}

/// <summary>
/// One condition of a query (IQ-5): the field, the levels below it (none for the field itself), the comparison and
/// the value as the query wrote it, with the value read as the field's type reads it: <paramref name="Number"/> for a
/// number, <paramref name="Moment"/> for a date or a date and time (<paramref name="DayOnly"/> when a date and time
/// field is compared by its day), the option's own spelling for a choice, "true" or "false" for a check.
/// </summary>
public sealed record QueryCondition(string Key, ItemField Field, IReadOnlyList<string> Levels, QueryComparison Comparison, string Value, double? Number, DateTime? Moment, bool DayOnly);

/// <summary>One field the items are ordered by (IQ-10).</summary>
public sealed record QueryOrderKey(ItemField Field, bool Descending);

/// <summary>A query read (IQ-3): its conditions, joined by and (all) or by or (<paramref name="Any"/>), the half it looks at, its order and whether it gives the count alone.</summary>
public sealed record Query(IReadOnlyList<QueryCondition> Conditions, bool Any, QueryScope Only, IReadOnlyList<QueryOrderKey> Order, bool CountOnly);

/// <summary>A query read, or the one sentence that says what is wrong with it (IQ-12).</summary>
public sealed record QueryParsed(Query? Query, string? Refused);

/// <summary>An item a query looks at: its file, its values and whether it is closed (IQ-9).</summary>
public sealed record QueryItem(string Path, FlatItem Item, bool Closed);

/// <summary>The items of one folder, and how many of its files do not read as items (IQ-2).</summary>
public sealed record QueryFolder(IReadOnlyList<QueryItem> Items, int NotRead);

/// <summary>What a query found (IQ-11): the items that match, in the query's order, and the files passed over.</summary>
public sealed record QueryResult(Query Query, IReadOnlyList<QueryItem> Matched, int NotRead);

/// <summary>A query run over a list, or the one sentence that says why it was not run (IQ-12).</summary>
public sealed record QueryAnswer(QueryResult? Result, string? Refused);

/// <summary>
/// The query over a list of items in flat JSON files (docs/axKit/item-query.md; the maintainer's words of
/// 2026-12-21, "a simple json in flat files query language"): one line of text, read against the list's
/// configuration (<see cref="Parse"/>), run over the list's folder, its own folder under Archive and the Archive's
/// items that name the list (<see cref="Answer"/>), and said one line an item with a last line of the count (<see cref="Lines"/>). Pure but
/// for the reading of the files; nothing is written. <c>tools\item.ps1 query</c> runs the same rules in its own words,
/// held to these by <c>ItemScriptTests</c>.
/// </summary>
public static class ItemQuery
{
    /// <summary>The folder of the closed items beside a list (IQ-2): the list's own folder under it has the list's name.</summary>
    public const string ArchiveName = "Archive";

    private static readonly CultureInfo English = CultureInfo.InvariantCulture;

    /// <summary>The words that start a comparison (IQ-6): a key ends before one of them.</summary>
    private static readonly string[] ComparisonWords = ["is", "has", "before", "after", "below", "above"];

    /// <summary>
    /// The query in a line of text, read against the list's configuration (IQ-3 to IQ-8): its parts between
    /// semicolons, each condition's field found by its title, each value checked against the field's type. Relative
    /// dates (today, +3) are read from <paramref name="today"/>.
    /// </summary>
    public static QueryParsed Parse(string text, ListConfig config, DateOnly today)
    {
        var fields = FieldsOf(config);
        if (text.Trim().Length == 0)
        {
            return Refusal(EmptyQuery);
        }

        if (SplitOutsideQuotes(text, ';') is not { } parts)
        {
            return Refusal("A double quote is not closed: a value in double quotes stands alone, with a double quote inside it written twice.");
        }

        List<QueryCondition> conditions = [];
        var any = false;
        var conditionsSaid = false;
        var only = QueryScope.Both;
        var scopeSaid = false;
        List<QueryOrderKey> order = [];
        var orderSaid = false;
        var countOnly = false;
        foreach (var raw in parts)
        {
            var part = raw.Trim();
            if (part.Length == 0)
            {
                return Refusal("A part between semicolons is empty: write a part there, or take the semicolon away.");
            }

            var words = Words(part);
            var first = words[0];
            if (words.Count == 1 && (Same(first, "open") || Same(first, "closed")))
            {
                if (scopeSaid)
                {
                    return Refusal("The query says open or closed once.");
                }

                (scopeSaid, only) = (true, Same(first, "open") ? QueryScope.Open : QueryScope.Closed);
                continue;
            }

            if (words.Count == 1 && Same(first, "count"))
            {
                if (countOnly)
                {
                    return Refusal("The query says count once.");
                }

                countOnly = true;
                continue;
            }

            if (Same(first, "by"))
            {
                if (orderSaid)
                {
                    return Refusal("The query says by once: name every field to order by in it, with commas between them.");
                }

                orderSaid = true;
                var keys = OrderOf(part[first.Length..], fields);
                if (keys.Refused is not null)
                {
                    return Refusal(keys.Refused);
                }

                order = keys.Keys;
                continue;
            }

            if (conditionsSaid)
            {
                return Refusal("The query has one part of conditions: join them with and, or with or, in that one part.");
            }

            conditionsSaid = true;
            var read = ConditionsOf(words, fields, today);
            if (read.Refused is not null)
            {
                return Refusal(read.Refused);
            }

            (conditions, any) = (read.Conditions, read.Any);
        }

        return new QueryParsed(new Query(conditions, any, only, order, countOnly), null);
    }

    /// <summary>
    /// The query run over a list (IQ-2): the folder's <c>list.json</c> gives the fields; the folder's items, the list's
    /// own folder under Archive beside it where it is there (<see cref="ArchiveOf"/>), and the items of the Archive
    /// itself that name this list's <c>list.json</c> as their configuration (<see cref="NamesConfiguration"/>) are read,
    /// each file once, and nothing else. Nothing is written.
    /// </summary>
    public static QueryAnswer Answer(string text, string folder, DateOnly today)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var (config, refused) = ListOf(full);
        if (config is null)
        {
            return new QueryAnswer(null, refused);
        }

        var parsed = Parse(text, config, today);
        if (parsed.Query is not { } query)
        {
            return new QueryAnswer(null, parsed.Refused);
        }

        try
        {
            var own = Read(full, IsArchive(full));
            var items = new List<QueryItem>(own.Items);
            var notRead = own.NotRead;
            if (ArchiveOf(full) is { } archive && Directory.Exists(archive))
            {
                var closed = Read(archive, closed: true);
                items.AddRange(closed.Items);
                notRead += closed.NotRead;
            }

            if (TopArchiveOf(full) is { } top && Directory.Exists(top))
            {
                items.AddRange(ReadNaming(top, Path.Combine(full, ListConfig.FileName)));
            }

            return new QueryAnswer(Run(query, items, notRead), null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new QueryAnswer(null, "The list's folder does not read.");
        }
    }

    /// <summary>
    /// The configuration a query of the folder is read against (IQ-2): its <c>list.json</c>, or none with the one
    /// sentence of why (<see cref="NoFolder"/>, <see cref="NoListFile"/>, <see cref="NoConfiguration"/>).
    /// </summary>
    public static (ListConfig? Config, string? Refused) ListOf(string folder)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (!Directory.Exists(full))
        {
            return (null, NoFolder);
        }

        var configFile = Path.Combine(full, ListConfig.FileName);
        if (!File.Exists(configFile))
        {
            return (null, NoListFile);
        }

        try
        {
            return (ListConfig.Parse(File.ReadAllText(configFile)), null);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return (null, NoConfiguration);
        }
    }

    /// <summary>What an empty query says (IQ-3.3).</summary>
    public const string EmptyQuery = "The query is empty: write a condition, such as Release is 6.1, or open for every open item.";

    /// <summary>What is said when the list's folder is not there (IQ-2.6).</summary>
    public const string NoFolder = "The list's folder is not there.";

    /// <summary>What is said when the folder has no list.json (IQ-2.6).</summary>
    public const string NoListFile = "The folder has no list.json, so the fields of its items are not known.";

    /// <summary>What is said when a list's configuration does not read (IQ-2).</summary>
    public const string NoConfiguration = "The list's list.json does not read as a list's configuration (format axkit-list 2), so the fields of its items are not known.";

    /// <summary>
    /// The Archive itself beside a list (IQ-2.1), <c>..\Archive</c>, where axTask put an archived item before
    /// 2026-12-22 and where such items stay: its items that name the list's <c>list.json</c> are the list's. Null for a
    /// folder that is an archive or has no parent.
    /// </summary>
    public static string? TopArchiveOf(string folder)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var parent = Path.GetDirectoryName(full);
        return parent is null || IsArchive(full) ? null : Path.Combine(parent, ArchiveName);
    }

    /// <summary>
    /// Whether an item's <c>"schema"</c>, a path from the item's own folder, names this configuration file: the one
    /// thing an item holds that says which list it is of (IQ-2.1). A path that is rooted or holds a colon names none.
    /// </summary>
    public static bool NamesConfiguration(string itemPath, string schema, string configFile)
    {
        var relative = schema.Trim().Replace('/', Path.DirectorySeparatorChar);
        if (relative.Length == 0 || Path.IsPathRooted(relative) || relative.Contains(':'))
        {
            return false;
        }

        var named = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(itemPath)!, relative));
        return named.Equals(Path.GetFullPath(configFile), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The items of the Archive itself that are of one list (IQ-2.1): each read as <see cref="Read"/> reads, all
    /// closed, kept when its <c>"schema"</c> names the list's configuration. A file that does not read, or names another,
    /// is no item of this list and is neither read as one nor counted.
    /// </summary>
    private static List<QueryItem> ReadNaming(string folder, string configFile)
    {
        var items = new List<QueryItem>();
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*.json"))
        {
            if (Same(file.Name, ListConfig.FileName) || file.Name.StartsWith('.') || (file.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)
            {
                continue;
            }

            try
            {
                var item = FlatItem.Parse(File.ReadAllText(file.FullName));
                if (NamesConfiguration(file.FullName, item.Schema, configFile))
                {
                    items.Add(new QueryItem(file.FullName, item, Closed: true));
                }
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                // Not an item: of no list.
            }
        }

        return items;
    }

    /// <summary>Whether a folder is an archive, or a list inside one (IQ-2): its name or its parent's is Archive. Its items are all closed.</summary>
    public static bool IsArchive(string folder)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var parent = Path.GetDirectoryName(full);
        return Same(Path.GetFileName(full), ArchiveName) || (parent is not null && Same(Path.GetFileName(parent), ArchiveName));
    }

    /// <summary>The list's own folder under Archive beside it (IQ-2), <c>..\Archive\&lt;name&gt;</c>; null for a folder that is an archive or has no parent.</summary>
    public static string? ArchiveOf(string folder)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var parent = Path.GetDirectoryName(full);
        return parent is null || IsArchive(full) ? null : Path.Combine(parent, ArchiveName, Path.GetFileName(full));
    }

    /// <summary>
    /// The items of one folder (IQ-2): every <c>.json</c> file directly in it but <c>list.json</c>, a name that
    /// starts with a full stop and a hidden or system file; one that does not read as an item (not JSON, not an
    /// object, no <c>"schema"</c>) is counted and passed over. An item is closed when <paramref name="closed"/> or its
    /// Done is true.
    /// </summary>
    public static QueryFolder Read(string folder, bool closed)
    {
        var items = new List<QueryItem>();
        var notRead = 0;
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*.json"))
        {
            if (Same(file.Name, ListConfig.FileName) || file.Name.StartsWith('.') || (file.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)
            {
                continue;
            }

            try
            {
                var item = FlatItem.Parse(File.ReadAllText(file.FullName));
                items.Add(new QueryItem(file.FullName, item, closed || FieldTypes.IsTrue(item.Value("Done"))));
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                notRead++;
            }
        }

        return new QueryFolder(items, notRead);
    }

    /// <summary>The items of the query's half its conditions hold for, in its order (IQ-4, IQ-9, IQ-10).</summary>
    public static QueryResult Run(Query query, IEnumerable<QueryItem> items, int notRead = 0)
    {
        var matched = items.Where(item => InScope(query.Only, item) && Matches(query, item.Item)).ToList();
        matched.Sort((first, second) => Compare(query, first, second));
        return new QueryResult(query, matched, notRead);
    }

    /// <summary>Whether the item's values meet the query's conditions: every one (and), or one at least (or); no condition is every item.</summary>
    public static bool Matches(Query query, FlatItem item) =>
        query.Conditions.Count == 0 || (query.Any ? query.Conditions.Any(condition => Holds(condition, item)) : query.Conditions.All(condition => Holds(condition, item)));

    /// <summary>
    /// What is said (IQ-11): one line an item, "open, Release 6.1, Order 15: &lt;title&gt;", then the count; the count
    /// alone for a query that says count.
    /// </summary>
    public static IReadOnlyList<string> Lines(QueryResult result)
    {
        var lines = new List<string>();
        if (!result.Query.CountOnly)
        {
            lines.AddRange(result.Matched.Select(item => Line(result.Query, item)));
        }

        lines.Add(CountLine(result));
        return lines;
    }

    /// <summary>
    /// An item's line (IQ-11): open or closed, each field the query names (its conditions, then its order) once with
    /// the item's value, the Title and a long text left out, then the title.
    /// </summary>
    public static string Line(Query query, QueryItem item) => $"{string.Join(", ", Parts(query, item))}: {TitleOf(item)}";

    /// <summary>
    /// What an item's line says before its title (IQ-11.1): "open", then each field the query names with the item's
    /// value, "Release 6.1"; axTask's window says them after the title in the query's rows.
    /// </summary>
    public static IReadOnlyList<string> Parts(Query query, QueryItem item)
    {
        var parts = new List<string> { item.Closed ? "closed" : "open" };
        var said = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var shown = query.Conditions.Select(condition => (condition.Key, condition.Field, condition.Levels))
            .Concat(query.Order.Select(key => (Key: ItemChange.Key(key.Field.Title), key.Field, Levels: (IReadOnlyList<string>)[])));
        foreach (var (key, field, levels) in shown)
        {
            if (IsTitle(field) || (levels.Count == 0 && field.Type == FieldTypes.LongText) || !said.Add(key))
            {
                continue;
            }

            var text = FieldTypes.PlainText(ValueOf(field, levels, item.Item)).Replace("\r\n", " ", StringComparison.Ordinal).Replace('\r', ' ').Replace('\n', ' ').Trim();
            parts.Add($"{key} {(text.Length == 0 ? "empty" : text)}");
        }

        return parts;
    }

    /// <summary>"3 items match: 2 open and 1 closed.", "No item matches.", with the files passed over (IQ-11).</summary>
    public static string CountLine(QueryResult result)
    {
        var count = result.Matched.Count;
        var open = result.Matched.Count(item => !item.Closed);
        var line = count == 0 ? "No item matches"
            : $"{count} {(count == 1 ? "item matches" : "items match")}: {open} open and {count - open} closed";
        if (result.NotRead > 0)
        {
            line += result.NotRead == 1 ? "; 1 file does not read as an item and is passed over" : $"; {result.NotRead} files do not read as items and are passed over";
        }

        return line + ".";
    }

    /// <summary>The title an item's line ends with: its Title, or its file's name when the Title is empty.</summary>
    public static string TitleOf(QueryItem item) =>
        item.Item.Title.Trim().Length > 0 ? item.Item.Title : Path.GetFileNameWithoutExtension(item.Path);

    // ---- Reading the line ----

    private static QueryParsed Refusal(string sentence) => new(null, sentence);

    private static bool Same(string first, string second) => first.Equals(second, StringComparison.OrdinalIgnoreCase);

    private static bool IsTitle(ItemField field) => Same(field.Title, ItemDocument.TitleField);

    private static bool IsJoiner(string word) => Same(word, "and") || Same(word, "or");

    /// <summary>The fields a query names (IQ-5): the Title, then the configuration's item fields in its order.</summary>
    private static List<ItemField> FieldsOf(ListConfig config) =>
        [new ItemField(ItemDocument.TitleField, FieldTypes.Text, null, []), .. config.ItemFields];

    /// <summary>"Urgency is not a field of this list; its fields: Title, Done, Priority." (IQ-12).</summary>
    private static string NoField(string named, IReadOnlyList<ItemField> fields) =>
        $"{named} is not a field of this list; its fields: {string.Join(", ", fields.Select(field => field.Title))}.";

    /// <summary>The text split at a character that stands outside double quotes; null when a double quote is not closed.</summary>
    private static List<string>? SplitOutsideQuotes(string text, char separator)
    {
        var parts = new List<string>();
        var quoted = false;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '"')
            {
                quoted = !quoted;
            }
            else if (text[i] == separator && !quoted)
            {
                parts.Add(text[start..i]);
                start = i + 1;
            }
        }

        if (quoted)
        {
            return null;
        }

        parts.Add(text[start..]);
        return parts;
    }

    /// <summary>The words of a part: the runs between blanks outside double quotes, each quote kept in its word.</summary>
    private static List<string> Words(string part)
    {
        var words = new List<string>();
        var word = new System.Text.StringBuilder();
        var quoted = false;
        foreach (var character in part)
        {
            if (character == '"')
            {
                quoted = !quoted;
            }

            if (!quoted && char.IsWhiteSpace(character))
            {
                if (word.Length > 0)
                {
                    words.Add(word.ToString());
                    word.Clear();
                }

                continue;
            }

            word.Append(character);
        }

        if (word.Length > 0)
        {
            words.Add(word.ToString());
        }

        return words;
    }

    /// <summary>The fields after by, with commas between them, each with descending after it or not (IQ-10).</summary>
    private static (List<QueryOrderKey> Keys, string? Refused) OrderOf(string text, IReadOnlyList<ItemField> fields)
    {
        var keys = new List<QueryOrderKey>();
        foreach (var raw in text.Split(','))
        {
            var words = Words(raw);
            if (words.Count == 0)
            {
                return ([], "by: name the fields to order by, with commas between them, such as by Order, Title.");
            }

            var descending = words.Count > 1 && Same(words[^1], "descending");
            var key = string.Join(' ', descending ? words.Take(words.Count - 1) : words);
            var field = fields.FirstOrDefault(one => Same(TitleWords(one), key));
            if (field is null)
            {
                return ([], NoField(key, fields));
            }

            if (field.Type == FieldTypes.Password)
            {
                return ([], $"{ItemChange.Key(field.Title)} is a password: it is never compared or ordered by.");
            }

            keys.Add(new QueryOrderKey(field, descending));
        }

        return (keys, null);
    }

    /// <summary>A field's title as a query writes it: a key (a full stop written twice), its words with one blank between them.</summary>
    private static string TitleWords(ItemField field) => string.Join(' ', Words(ItemChange.Key(field.Title)));

    /// <summary>The conditions of the part, joined all by and or all by or (IQ-4, IQ-5).</summary>
    private static (List<QueryCondition> Conditions, bool Any, string? Refused) ConditionsOf(List<string> words, IReadOnlyList<ItemField> fields, DateOnly today)
    {
        var conditions = new List<QueryCondition>();
        string? joiner = null;
        var at = 0;
        while (true)
        {
            if (IsJoiner(words[at]))
            {
                return ([], false, $"A condition is missing before {words[at]}.");
            }

            var read = ConditionAt(words, at, fields, today);
            if (read.Refused is not null)
            {
                return ([], false, read.Refused);
            }

            conditions.Add(read.Condition!);
            at = read.Next;
            if (at >= words.Count)
            {
                break;
            }

            if (joiner is not null && !Same(joiner, words[at]))
            {
                return ([], false, "A query joins its conditions all with and or all with or, never both.");
            }

            joiner = words[at].ToLowerInvariant();
            at++;
            if (at >= words.Count)
            {
                return ([], false, $"The query ends with {joiner}: a condition is missing after it.");
            }
        }

        return (conditions, joiner == "or", null);
    }

    /// <summary>
    /// The condition that starts at a word (IQ-5): its key is the words before the first comparison word after which
    /// they name a field (a field's title, levels after a full stop); then the comparison, then the value up to the
    /// next and or or. Next is the place of that joiner, or the end.
    /// </summary>
    private static (QueryCondition? Condition, int Next, string? Refused) ConditionAt(List<string> words, int start, IReadOnlyList<ItemField> fields, DateOnly today)
    {
        var end = start;
        while (end < words.Count && !(end > start && IsJoiner(words[end])))
        {
            end++;
        }

        int? firstComparison = null;
        for (var at = start + 1; at < words.Count; at++)
        {
            if (!ComparisonWords.Any(word => Same(word, words[at])))
            {
                continue;
            }

            firstComparison ??= at;
            var key = string.Join(' ', words.Skip(start).Take(at - start));
            if (ItemChange.Levels(key) is not { } levels || fields.FirstOrDefault(one => Same(string.Join(' ', Words(one.Title)), levels[0])) is not { } field)
            {
                continue;
            }

            return Compared(words, at, field, levels, today);
        }

        if (firstComparison is { } first)
        {
            var key = string.Join(' ', words.Skip(start).Take(first - start));
            return (null, 0, ItemChange.Levels(key) is { } levels ? NoField(levels[0], fields) : $"{key}: {ItemChange.KeyRule}.");
        }

        return (null, 0, $"{string.Join(' ', words.Skip(start).Take(end - start))}: no comparison in it; a condition is a field, a comparison and a value, such as Release is 6.1.");
    }

    /// <summary>The comparison at a word and the value after it, checked against the field's type (IQ-6, IQ-7).</summary>
    private static (QueryCondition? Condition, int Next, string? Refused) Compared(List<string> words, int at, ItemField field, IReadOnlyList<string> levels, DateOnly today)
    {
        var below = levels.Skip(1).ToList();
        var key = ItemChange.Key(field.Title) + string.Concat(below.Select(level => ItemChange.Level + ItemChange.Key(level)));
        string Word(int place) => place < words.Count ? words[place] : string.Empty;
        bool Ends(int place) => place >= words.Count || IsJoiner(words[place]);

        QueryComparison comparison;
        int valueAt;
        if (Same(words[at], "is"))
        {
            if (Same(Word(at + 1), "not") && Same(Word(at + 2), "empty") && Ends(at + 3))
            {
                (comparison, valueAt) = (QueryComparison.IsNotEmpty, at + 3);
            }
            else if (Same(Word(at + 1), "not"))
            {
                (comparison, valueAt) = (QueryComparison.IsNot, at + 2);
            }
            else if (Same(Word(at + 1), "empty") && Ends(at + 2))
            {
                (comparison, valueAt) = (QueryComparison.IsEmpty, at + 2);
            }
            else
            {
                (comparison, valueAt) = (QueryComparison.Is, at + 1);
            }
        }
        else if (Same(words[at], "has"))
        {
            (comparison, valueAt) = Same(Word(at + 1), "no") ? (QueryComparison.HasNo, at + 2) : (QueryComparison.Has, at + 1);
        }
        else
        {
            comparison = words[at].ToLowerInvariant() switch
            {
                "before" => QueryComparison.Before,
                "after" => QueryComparison.After,
                "below" => QueryComparison.Below,
                _ => QueryComparison.Above,
            };
            valueAt = at + 1;
        }

        var next = valueAt;
        while (next < words.Count && !IsJoiner(words[next]))
        {
            next++;
        }

        var valueWords = words.Skip(valueAt).Take(next - valueAt).ToList();

        // A choice's option that starts with Not ("Outcome is Not a fault") is read whole first.
        if (below.Count == 0 && field.Type == FieldTypes.Choice && comparison == QueryComparison.IsNot
            && field.Options.FirstOrDefault(option => Same(option, string.Join(' ', words.Skip(at + 1).Take(next - at - 1)))) is not null)
        {
            (comparison, valueWords) = (QueryComparison.Is, [.. words.Skip(at + 1).Take(next - at - 1)]);
        }

        var type = below.Count > 0 ? null : field.Type;
        if (!Takes(type, comparison))
        {
            return (null, 0, $"{key} is {TypeSaid(type)}: it takes {TakesSaid(type)}.");
        }

        if (comparison is QueryComparison.IsEmpty or QueryComparison.IsNotEmpty)
        {
            return (new QueryCondition(key, field, below, comparison, string.Empty, null, null, false), next, null);
        }

        string value;
        if (valueWords.Count == 0)
        {
            return (null, 0, $"{key} {Said(comparison)}: the value is missing.");
        }

        if (valueWords.Count == 1 && valueWords[0].Length >= 2 && valueWords[0][0] == '"' && valueWords[0][^1] == '"')
        {
            value = valueWords[0][1..^1].Replace("\"\"", "\"", StringComparison.Ordinal);
            if (value.Length == 0)
            {
                return (null, 0, $"{key}: the value is empty; for a field with no value write {key} is empty.");
            }
        }
        else if (valueWords.Any(word => word.Contains('"')))
        {
            return (null, 0, $"{key}: a value in double quotes stands alone, with a double quote inside it written twice.");
        }
        else
        {
            value = string.Join(' ', valueWords);
        }

        double? number = null;
        DateTime? moment = null;
        var dayOnly = false;
        switch (type)
        {
            case FieldTypes.Check:
                if (!Same(value, "true") && !Same(value, "false"))
                {
                    return (null, 0, $"{key}: Not true or false: {value}.");
                }

                value = value.ToLowerInvariant();
                break;
            case FieldTypes.Choice:
                if (field.Options.FirstOrDefault(option => Same(option, value.Trim())) is { } option)
                {
                    value = option;
                    break;
                }

                return (null, 0, field.Options.Count == 0 ? $"{key}: This choice has no options: add them in axJSON." : $"{key}: {value} is not one of its options: {string.Join(", ", field.Options)}.");
            case FieldTypes.Number:
                if (!double.TryParse(value, NumberStyles.Float, English, out var read) || !double.IsFinite(read))
                {
                    return (null, 0, $"{key}: Not a number: {value}.");
                }

                number = read;
                break;
            case FieldTypes.Date:
                if (DateOf(value, today) is not { } day)
                {
                    return (null, 0, $"{key}: Not a date: {value}. {DateRule}");
                }

                (moment, dayOnly) = (day.ToDateTime(TimeOnly.MinValue), true);
                break;
            case FieldTypes.DateTime:
                if (DateOf(value, today) is { } date)
                {
                    (moment, dayOnly) = (date.ToDateTime(TimeOnly.MinValue), true);
                }
                else if (DateTime.TryParseExact(value, "yyyy-MM-dd'T'HH:mm", English, DateTimeStyles.None, out var exact))
                {
                    moment = exact;
                }
                else
                {
                    return (null, 0, $"{key}: Not a date and time: {value}. A date and time in a query is 2027-01-31T14:00, or a date. {DateRule}");
                }

                break;
        }

        return (new QueryCondition(key, field, below, comparison, value, number, moment, dayOnly), next, null);
    }

    /// <summary>What a date in a query is (IQ-7).</summary>
    private const string DateRule = "A date in a query is 2027-01-31, today, or +3 or -3 for days from today.";

    /// <summary>A date as a query writes it (IQ-7): 2027-01-31, today, or +3 and -3, days from today; null for anything else.</summary>
    private static DateOnly? DateOf(string value, DateOnly today)
    {
        if (Same(value, "today"))
        {
            return today;
        }

        if (value.Length > 1 && value[0] is '+' or '-' && int.TryParse(value[1..], NumberStyles.None, English, out var days) && days <= 36500)
        {
            return today.AddDays(value[0] == '+' ? days : -days);
        }

        return DateOnly.TryParseExact(value, "yyyy-MM-dd", English, DateTimeStyles.None, out var date) ? date : null;
    }

    /// <summary>The comparisons a type takes (IQ-6); a null type is a level below a field, compared as text.</summary>
    private static IReadOnlyList<QueryComparison> Comparisons(string? type) => type switch
    {
        FieldTypes.Check => [QueryComparison.Is],
        FieldTypes.Choice => [QueryComparison.Is, QueryComparison.IsNot, QueryComparison.IsEmpty, QueryComparison.IsNotEmpty],
        FieldTypes.Number => [QueryComparison.Is, QueryComparison.Below, QueryComparison.Above, QueryComparison.IsEmpty, QueryComparison.IsNotEmpty],
        FieldTypes.Date or FieldTypes.DateTime => [QueryComparison.Is, QueryComparison.Before, QueryComparison.After, QueryComparison.IsEmpty, QueryComparison.IsNotEmpty],
        FieldTypes.LongText or FieldTypes.Link => [QueryComparison.Has, QueryComparison.HasNo, QueryComparison.IsEmpty, QueryComparison.IsNotEmpty],
        FieldTypes.Password => [],
        _ => [QueryComparison.Is, QueryComparison.IsNot, QueryComparison.Has, QueryComparison.HasNo, QueryComparison.IsEmpty, QueryComparison.IsNotEmpty],
    };

    private static bool Takes(string? type, QueryComparison comparison) => Comparisons(type).Contains(comparison);

    /// <summary>"a choice", "a level below a field": what the refusal says the field is.</summary>
    private static string TypeSaid(string? type) => type switch
    {
        null => "a level below a field",
        FieldTypes.Password => "a password",
        _ when !FieldTypes.Known(type) => "a text",
        _ => "a " + FieldTypes.Spoken(type),
    };

    /// <summary>"is, is not, is empty and is not empty"; "is true and is false" for a check; "nothing: it is never compared" for a password.</summary>
    private static string TakesSaid(string? type)
    {
        if (type == FieldTypes.Check)
        {
            return "is true and is false";
        }

        var said = Comparisons(type).Select(Said).ToList();
        return said.Count == 0 ? "nothing: it is never compared" : said.Count == 1 ? said[0] : string.Join(", ", said.Take(said.Count - 1)) + " and " + said[^1];
    }

    /// <summary>A comparison in the query's words.</summary>
    private static string Said(QueryComparison comparison) => comparison switch
    {
        QueryComparison.Is => "is",
        QueryComparison.IsNot => "is not",
        QueryComparison.Has => "has",
        QueryComparison.HasNo => "has no",
        QueryComparison.Before => "before",
        QueryComparison.After => "after",
        QueryComparison.Below => "below",
        QueryComparison.Above => "above",
        QueryComparison.IsEmpty => "is empty",
        _ => "is not empty",
    };

    // ---- Running it ----

    private static bool InScope(QueryScope only, QueryItem item) => only switch
    {
        QueryScope.Open => !item.Closed,
        QueryScope.Closed => item.Closed,
        _ => true,
    };

    /// <summary>
    /// The value a condition reads (IQ-5): the item's value of the field, or the type's empty value where the file
    /// holds none (as the list shows it, AF-11.3); below it, each level by its name, case aside, or nothing.
    /// </summary>
    private static JsonNode? ValueOf(ItemField field, IReadOnlyList<string> levels, FlatItem item)
    {
        var node = item.Has(field.Title) ? item.Value(field.Title) : FieldTypes.Empty(field.Type);
        foreach (var level in levels)
        {
            node = node is JsonObject inner && inner.Select(pair => pair.Key).FirstOrDefault(name => Same(name, level)) is { } member ? inner[member] : null;
        }

        return node;
    }

    /// <summary>Whether a condition holds for an item's values (IQ-6, IQ-8).</summary>
    public static bool Holds(QueryCondition condition, FlatItem item)
    {
        var node = ValueOf(condition.Field, condition.Levels, item);
        var text = FieldTypes.PlainText(node);
        var type = condition.Levels.Count > 0 ? FieldTypes.Text : condition.Field.Type;
        switch (condition.Comparison)
        {
            case QueryComparison.IsEmpty:
                return text.Trim().Length == 0;
            case QueryComparison.IsNotEmpty:
                return text.Trim().Length > 0;
        }

        switch (type)
        {
            case FieldTypes.Check:
                return FieldTypes.IsTrue(node) == (condition.Value == "true");
            case FieldTypes.Number:
                if (NumberOf(node) is not { } number)
                {
                    return false;
                }

                return condition.Comparison switch
                {
                    QueryComparison.Below => number < condition.Number,
                    QueryComparison.Above => number > condition.Number,
                    _ => number == condition.Number,
                };
            case FieldTypes.Date or FieldTypes.DateTime:
                if (MomentOf(type, node) is not { } moment || condition.Moment is not { } given)
                {
                    return false;
                }

                var compared = condition.DayOnly ? moment.Date.CompareTo(given.Date) : moment.CompareTo(given);
                return condition.Comparison switch
                {
                    // The day or the moment itself included, as the smart lists do (IQ-6.2, the maintainer's answer of 2026-12-21).
                    QueryComparison.Before => compared <= 0,
                    QueryComparison.After => compared >= 0,
                    _ => compared == 0,
                };
        }

        var holds = condition.Comparison is QueryComparison.Has or QueryComparison.HasNo
            ? text.Contains(condition.Value, StringComparison.OrdinalIgnoreCase)
            : Same(text.Trim(), condition.Value.Trim());
        return condition.Comparison is QueryComparison.IsNot or QueryComparison.HasNo ? !holds : holds;
    }

    /// <summary>A number as a value holds it: a JSON number, or a text that is one; null for anything else.</summary>
    private static double? NumberOf(JsonNode? node)
    {
        if (node is not JsonValue value)
        {
            return null;
        }

        if (value.GetValueKind() == JsonValueKind.Number)
        {
            return value.GetValue<double>();
        }

        return value.GetValueKind() == JsonValueKind.String && double.TryParse(FieldTypes.TextOf(value).Trim(), NumberStyles.Float, English, out var read) && double.IsFinite(read) ? read : null;
    }

    /// <summary>A date's day, or a date and time's moment (a date alone is its midnight); null when the value is neither.</summary>
    private static DateTime? MomentOf(string type, JsonNode? node)
    {
        if (type == FieldTypes.DateTime && FieldTypes.ReadDateTime(node) is { } moment)
        {
            return moment;
        }

        return FieldTypes.ReadDate(node) is { } day ? day.ToDateTime(TimeOnly.MinValue) : null;
    }

    /// <summary>
    /// The order (IQ-10): by the query's fields in turn, an empty value or one not of the field's type after the rest
    /// in either direction, then by title in Windows' order of names, then by the file's path; without by, the open
    /// items first, then by title and path.
    /// </summary>
    private static int Compare(Query query, QueryItem first, QueryItem second)
    {
        if (query.Order.Count == 0 && first.Closed != second.Closed)
        {
            return first.Closed ? 1 : -1;
        }

        foreach (var key in query.Order)
        {
            var (firstMissing, firstNumber, firstText) = SortKey(key.Field, first.Item);
            var (secondMissing, secondNumber, secondText) = SortKey(key.Field, second.Item);
            if (firstMissing != secondMissing)
            {
                return firstMissing ? 1 : -1;
            }

            if (firstMissing)
            {
                continue;
            }

            var compared = firstText is null ? firstNumber.CompareTo(secondNumber) : NaturalOrder.Instance.Compare(firstText, secondText);
            if (compared != 0)
            {
                return key.Descending ? -compared : compared;
            }
        }

        var byTitle = NaturalOrder.Instance.Compare(TitleOf(first), TitleOf(second));
        return byTitle != 0 ? byTitle : string.Compare(first.Path, second.Path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// What an item is ordered by for a field: a check false then true; a choice by its options' order, a value not
    /// among them after them; a number, a date, a date and time by their value; anything else by its text. Missing
    /// for an empty value or one not of the type.
    /// </summary>
    private static (bool Missing, double Number, string? Text) SortKey(ItemField field, FlatItem item)
    {
        var node = ValueOf(field, [], item);
        var text = FieldTypes.PlainText(node).Trim();
        switch (field.Type)
        {
            case FieldTypes.Check:
                return (false, FieldTypes.IsTrue(node) ? 1 : 0, null);
            case FieldTypes.Choice:
                if (text.Length == 0)
                {
                    return (true, 0, null);
                }

                var place = field.Options.ToList().FindIndex(option => Same(option, text));
                return (false, place < 0 ? field.Options.Count : place, null);
            case FieldTypes.Number:
                return NumberOf(node) is { } number ? (false, number, null) : (true, 0, null);
            case FieldTypes.Date or FieldTypes.DateTime:
                return MomentOf(field.Type, node) is { } moment ? (false, moment.Ticks, null) : (true, 0, null);
            default:
                return text.Length == 0 ? (true, 0, null) : (false, 0, text);
        }
    }
}
