using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxTask.Core;

/// <summary>
/// The history of a list's items (SPEC.md TK-4.11; the maintainer's ask, "keep a record of all edits with a time and the
/// field that was edited and what it went from and what it changed to"): kept only for a list whose
/// configuration says so (<see cref="Key"/>, off by default: a record of what the user does stays on the computer and
/// is off until he turns it on), in one file beside list.json (<see cref="FileName"/>), one JSON object a line, added to
/// and never rewritten. A line is a change of one field of one item, an item made, removed or moved, with its local
/// time; an undo is recorded as the change it makes. The item is named by its title at the time, and a change of the
/// title is a line of its own, so that an item's history is followed back through its renames
/// (<see cref="Of"/>). The shape is plain on purpose: the long-term item of ids and history can read it as it is.
/// Pure, tested in <c>tests/AxTask.Tests/ItemHistoryTests</c>.
/// </summary>
public static class ItemHistory
{
    /// <summary>The configuration's member: <c>true</c> keeps the history; absent or anything else keeps none.</summary>
    public const string Key = "keep history";

    /// <summary>The file beside list.json; its extension keeps it out of the list's items.</summary>
    public const string FileName = "history.jsonl";

    public const string Made = "made";
    public const string Removed = "removed";
    public const string MovedTo = "moved to";
    public const string MovedFrom = "moved from";

    /// <summary>One line of the history: when, which item by its title then, and either a field with its two values or what happened to the item.</summary>
    public sealed record Entry(string Time, string Item, string? Field, JsonNode? From, JsonNode? To, string? Happened, string? Where);

    public static bool On(ListConfig? config) => config?.Extra(Key) is JsonValue value && value.TryGetValue<bool>(out var on) && on;

    /// <summary>The configuration with the history kept or not; not kept takes the member away.</summary>
    public static ListConfig With(ListConfig config, bool on) => config.WithExtra(Key, on ? JsonValue.Create(true) : null);

    /// <summary>The refusal of Clear the history of changes in this list outside a list or the Archive (the top, a smart list, the search).</summary>
    public const string ClearOutsideList = "Open a list of yours first: the history of changes is the list's own";

    /// <summary>
    /// The step of Options, Clear the history of changes in this list (TK-4.11, bundle AX-5.12): the list's history file
    /// removed, which Ctrl+Z puts back as it was; null when the list has no history file. The history's switch is left
    /// as it is: a list that keeps one starts a new file at its next change, and a list whose history was turned off
    /// clears what it kept. Reads the file through <see cref="Changes.ReadOrNull"/>, so it throws what that read throws:
    /// <see cref="IOException"/>, <see cref="UnauthorizedAccessException"/>, and <see cref="InvalidOperationException"/>
    /// for a file that is no text or too large; and <see cref="IOException"/> for a folder of the file's name, which the
    /// read would take for an empty text. The window catches the three and offers <see cref="RemoveUnread"/> instead.
    /// </summary>
    public static Step? ClearStep(string folder)
    {
        var path = Path.Combine(folder, FileName);
        if (Directory.Exists(path))
        {
            throw new IOException($"{FileName} is a folder, not a file.");
        }

        return Changes.ReadOrNull(path) is { } text ? new Step([new FileChange(path, text, null)], Cleared(Path.GetFileName(folder))) : null;
    }

    /// <summary>
    /// The clear of a history file that could not be read (too large, no text, held or refused): removed after the
    /// question, with no step and so no undo, since what it held is not known (TK-4.11). Throws what
    /// <see cref="File.Delete"/> throws (<see cref="IOException"/>, <see cref="UnauthorizedAccessException"/>, a folder of
    /// the file's name among them), which the window says as a failure. The Options menu, where the clear is, is never
    /// run through axKit Tools.
    /// </summary>
    public static void RemoveUnread(string folder)
    {
        var path = Path.Combine(folder, FileName);
        ToolDoor.WriteFile(path);
        File.Delete(path); // Data written, list-history: a history file that could not be read, removed at the user's Clear.
    }

    /// <summary>The question's title: "Clear the history of changes of Home?".</summary>
    public static string ClearQuestion(string list) => $"Clear the history of changes of {list}?";

    /// <summary>The question's text when the file was read: what goes and the way back.</summary>
    public const string ClearText = "Every change kept in the list's history file is removed. Undo puts it back until the window closes.";

    /// <summary>The question's text when the file could not be read: the reason, and no way back.</summary>
    public static string ClearUnreadText(string reason) => $"The history file could not be read: {reason} Clear removes it, and nothing brings it back: Undo cannot.";

    /// <summary>What the clear says: "The history of changes of Home is cleared".</summary>
    public static string Cleared(string list) => $"The history of changes of {list} is cleared";

    /// <summary>What the clear of a file that could not be read says: "The history of changes of Home is cleared for good".</summary>
    public static string ClearedForGood(string list) => $"The history of changes of {list} is cleared for good";

    /// <summary>The failure of the clear of a file that could not be read, before the system's words.</summary>
    public const string NotCleared = "The list's history could not be cleared: ";

    /// <summary>The refusal of the clear for a list with no history file: "Home has no history of changes to clear".</summary>
    public static string NothingToClear(string list) => $"{list} has no history of changes to clear";

    /// <summary>
    /// The lines a step's parts add, each with the folder of the list it belongs to, for the lists <paramref name="keeps"/>
    /// says keep a history (it is asked with a list's folder). Only items count: a file of a list's folder that ends in
    /// ".json" and is not list.json. A write gives a line for each field whose value changed, or "made" when the file
    /// was made and "removed" when it went; a move between two lists gives "moved to" in the one and "moved from" in
    /// the other, a move inside one list nothing (a rename's line is its Title's). Every line names the item by its
    /// Title, which is what <see cref="Of"/> finds an item's lines by: for a move, the Title a write of the same step
    /// gives the file, or the one <paramref name="titleAt"/> reads at the path the file has now, and the file's name
    /// only when neither knows: by the file's name alone, the moves of an item titled "a/b: c?" or kept as
    /// "Report - 2.json" would never be found again. The other list of a move is named by <paramref name="listName"/>
    /// (<see cref="ListNamed"/> in the window), by its folder's name without it.
    /// </summary>
    public static List<(string Folder, string Line)> Lines(IReadOnlyList<FileChange> parts, DateTime now, Func<string, bool> keeps, Func<string, string?>? titleAt = null, Func<string, string?>? listName = null)
    {
        var named = listName ?? (folder => Path.GetFileName(folder));
        var time = now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        var lines = new List<(string, string)>();
        foreach (var part in parts)
        {
            if (part.IsMove)
            {
                if (!IsItem(part.Path) || !IsItem(part.To!))
                {
                    continue;
                }

                var from = Path.GetDirectoryName(part.Path)!;
                var to = Path.GetDirectoryName(part.To!)!;
                if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var written = parts.LastOrDefault(other => !other.IsMove && other.After is not null
                    && (other.Path.Equals(part.Path, StringComparison.OrdinalIgnoreCase) || other.Path.Equals(part.To, StringComparison.OrdinalIgnoreCase)));
                var title = TitleOf(Fields(written?.After)) ?? titleAt?.Invoke(part.To!) ?? string.Empty;
                if (title.Trim().Length == 0)
                {
                    title = Path.GetFileNameWithoutExtension(part.To!);
                }

                if (keeps(from))
                {
                    lines.Add((from, Line(time, title, null, null, null, MovedTo, named(to))));
                }

                if (keeps(to))
                {
                    lines.Add((to, Line(time, title, null, null, null, MovedFrom, named(from))));
                }

                continue;
            }

            var folder = Path.GetDirectoryName(part.Path);
            if (folder is null || !IsItem(part.Path) || !keeps(folder))
            {
                continue;
            }

            var before = Fields(part.Before);
            var after = Fields(part.After);
            var name = TitleOf(after) ?? TitleOf(before) ?? Path.GetFileNameWithoutExtension(part.Path);
            if (before is null && after is not null)
            {
                lines.Add((folder, Line(time, name, null, null, null, Made, null)));
                continue;
            }

            if (after is null || before is null)
            {
                lines.Add((folder, Line(time, TitleOf(before) ?? name, null, null, null, Removed, null)));
                continue;
            }

            // The fields in the order the item has them now, then those it no longer has.
            foreach (var field in after.Select(pair => pair.Key).Concat(before.Select(pair => pair.Key).Where(key => !after.ContainsKey(key))))
            {
                if (field == FlatItem.SchemaKey)
                {
                    continue;
                }

                var old = before.TryGetPropertyValue(field, out var o) ? o : null;
                var current = after.TryGetPropertyValue(field, out var n) ? n : null;
                if (!JsonNode.DeepEquals(old, current))
                {
                    // A changed title is recorded under the old one, which is the name the lines before it use.
                    lines.Add((folder, Line(time, field == ItemDocument.TitleField ? TitleOf(before) ?? name : name, field, old, current, null, null)));
                }
            }
        }

        return lines;
    }

    /// <summary>
    /// The other list of a move as a line names it: its folder's name, or "Archive" for the Archive and every folder
    /// in it, so that an item archived into its list's own folder there (IA-D4, <c>Archive\Home</c>) reads "moved to
    /// Archive" in its list's history, not "moved to Home".
    /// </summary>
    public static string ListNamed(string top, string folder) =>
        ItemFolder.IsArchive(top, folder) ? ItemFolder.ArchiveName : Path.GetFileName(folder);

    /// <summary>The parts of an undo, as the change the undo makes: each part taken back, in the reverse order.</summary>
    public static List<FileChange> Undone(IReadOnlyList<FileChange> parts) =>
        [.. parts.Reverse().Select(part => part.IsMove ? FileChange.Move(part.To!, part.Path) : new FileChange(part.Path, part.After, part.Before))];

    /// <summary>
    /// The lines of one item, newest first, from the history file's text: those under its title, and, through each
    /// change of the title, those under the title it had before. A line that does not read is passed over.
    /// </summary>
    public static List<Entry> Of(string text, string title)
    {
        var entries = text.Split('\n').Select(Parse).OfType<Entry>().ToList();
        var found = new List<Entry>();
        var name = title;
        for (var i = entries.Count - 1; i >= 0; i--)
        {
            var entry = entries[i];
            if (!entry.Item.Equals(name, StringComparison.OrdinalIgnoreCase)
                && !(entry.Field == ItemDocument.TitleField && TextOf(entry.To).Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            found.Add(entry);
            if (entry.Field == ItemDocument.TitleField && TextOf(entry.To).Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                name = TextOf(entry.From);
            }
        }

        return found;
    }

    /// <summary>One line said: "2026-11-24 18:30, Done: from not done to done"; "2026-11-24 18:31, moved to Home".</summary>
    public static string Said(Entry entry)
    {
        var when = entry.Time.Replace('T', ' ');
        when = when.Length > 16 ? when[..16] : when;
        return entry.Field is { } field
            ? $"{when}, {field}: from {Spoken(entry.From)} to {Spoken(entry.To)}"
            : $"{when}, {entry.Happened}{(entry.Where is { } where ? " " + where : string.Empty)}";
    }

    private static bool IsItem(string path) =>
        path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
        && !Path.GetFileName(path).Equals(ItemDocument.ListFile, StringComparison.OrdinalIgnoreCase);

    private static JsonObject? Fields(string? text)
    {
        if (text is null)
        {
            return null;
        }

        try
        {
            return JsonText.Parse(text) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? TitleOf(JsonObject? fields) =>
        fields is not null && fields.TryGetPropertyValue(ItemDocument.TitleField, out var title) && title is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static string Line(string time, string item, string? field, JsonNode? from, JsonNode? to, string? happened, string? where)
    {
        var line = new JsonObject { ["time"] = time, ["item"] = item };
        if (field is not null)
        {
            line["field"] = field;
            line["from"] = from?.DeepClone();
            line["to"] = to?.DeepClone();
        }
        else
        {
            line["happened"] = happened;
            if (where is not null)
            {
                line["where"] = where;
            }
        }

        return line.ToJsonString();
    }

    private static Entry? Parse(string line)
    {
        try
        {
            if (JsonText.Parse(line.Trim()) is not JsonObject o || o["time"] is not JsonValue time || o["item"] is not JsonValue item)
            {
                return null;
            }

            return new Entry(time.ToString(), item.ToString(), (o["field"] as JsonValue)?.ToString(), o["from"], o["to"], (o["happened"] as JsonValue)?.ToString(), (o["where"] as JsonValue)?.ToString());
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string TextOf(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : string.Empty;

    private static string Spoken(JsonNode? value) => value switch
    {
        null => "empty",
        JsonValue v when v.TryGetValue<bool>(out var flag) => flag ? "checked" : "not checked",
        JsonValue v when v.TryGetValue<string>(out var text) => text.Length == 0 ? "empty" : text.Replace("\n", " "),
        _ => value.ToJsonString(),
    };
}
