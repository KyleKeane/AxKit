using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxTask.Core;

/// <summary>
/// Add a task from anywhere (SPEC.md TK-10; the maintainer, 2026-12-20: "it opens a simple window with title and list
/// selector and then if i hit one key it just saves and if i hit another it opens a second form with the fields for
/// that list"), pure: the first form's document (the Title, the List, the dates every task of axTask knows by name),
/// the list it starts on, and the item it makes in the list chosen, as Ctrl+N makes one
/// (<see cref="TaskRules.NewItem"/>). The window's side is <c>AxTask/TaskForm.QuickAdd.cs</c>.
/// </summary>
public static class QuickTask
{
    /// <summary>The form's title, which it says with the word "form" as it opens (TK-10.2).</summary>
    public const string FormTitle = "Add a task";

    /// <summary>The window's title while it is the form alone: what it is for Alt+Tab, without the form's own words.</summary>
    public const string WindowTitle = "Quick add";

    /// <summary>How long the window stays, behind the program given the front, once a task was added and its words were said ("Added to Home", "Saved"), so that they go out before it ends.</summary>
    public const int SaidMs = 500;

    /// <summary>The field of the form that chooses the list, a choice of the lists by name.</summary>
    public const string ListField = "List";

    /// <summary>What the form says of a title left empty, the focus in its box (TK-10.2).</summary>
    public const string NoTitle = "Type the task's title";

    /// <summary>
    /// The fields of the first form after the Title and the List (TK-10.2): the dates axTask knows by name in every list
    /// (<see cref="TaskRules.StartField"/>, <see cref="TaskRules.DueField"/>), each a date typed as every date is. A field
    /// only some lists have is the second form's.
    /// </summary>
    public static IReadOnlyList<string> DateFields { get; } = [TaskRules.StartField, TaskRules.DueField];

    /// <summary>The place in <paramref name="lists"/> the List starts on: <paramref name="last"/>, the list the last task of the key went to, by name (case not minded), else the first.</summary>
    public static int StartList(IReadOnlyList<string> lists, string? last)
    {
        var at = last is null ? -1 : lists.ToList().FindIndex(list => list.Equals(last, StringComparison.OrdinalIgnoreCase));
        return Math.Max(0, at);
    }

    /// <summary>
    /// The first form's document: the Title empty, the List as a choice of <paramref name="lists"/> (at least one) holding
    /// the one <see cref="StartList"/> gives, then each of <see cref="DateFields"/> empty. The same whatever list is chosen
    /// (TK-10.5).
    /// </summary>
    public static ItemDocument Document(IReadOnlyList<string> lists, string? last, string title = "") =>
        ItemDocument.Of(
        [
            new ItemField(ItemDocument.TitleField, FieldTypes.Text, JsonValue.Create(title), []),
            new ItemField(ListField, FieldTypes.Choice, JsonValue.Create(lists[StartList(lists, last)]), [.. lists]),
            .. DateFields.Select(title => new ItemField(title, FieldTypes.Date, JsonValue.Create(string.Empty), [])),
        ]);

    /// <summary>
    /// The Title the form starts with from the text selected in the program in front (TK-10.1, the maintainer,
    /// 2026-12-21): a title is one line, so the first line that holds anything, trimmed, and cut at
    /// <see cref="ItemFiles.MaxStem"/> characters (the longest a Title gives a file name), never inside a surrogate pair.
    /// Empty for no selection or one of blanks.
    /// </summary>
    public static string TitleFrom(string? selection)
    {
        var line = (selection ?? string.Empty).ReplaceLineEndings("\n").Split('\n').Select(Clean).FirstOrDefault(part => part.Length > 0) ?? string.Empty;
        if (line.Length <= ItemFiles.MaxStem)
        {
            return line;
        }

        var cut = char.IsHighSurrogate(line[ItemFiles.MaxStem - 1]) ? ItemFiles.MaxStem - 1 : ItemFiles.MaxStem;
        return line[..cut].TrimEnd();
    }

    /// <summary>
    /// A line of a selection as a Title: a tab or any other white space one space, every other control and format
    /// character (a bidirectional override among them) taken out, trimmed. The two joiners (U+200C, U+200D) stay: they
    /// spell words in Persian and Indian scripts and hold a joined emoji together.
    /// </summary>
    private static string Clean(string part) =>
        new string([.. part.Select(c => char.IsWhiteSpace(c) ? ' ' : c).Where(c => !char.IsControl(c) && (c is '‌' or '‍' || char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format))]).Trim();

    /// <summary>The list chosen in the form, by name.</summary>
    public static string ListOf(ItemDocument form) =>
        form.IndexOf(ListField) is var at and >= 0 ? FieldTypes.TextOf(form.Fields[at].Value) : string.Empty;

    /// <summary>
    /// The item the form makes in a list of <paramref name="config"/> named <paramref name="list"/>, as Ctrl+N makes one
    /// (<see cref="TaskRules.NewItem"/>), then each date typed set through the one way an item is changed
    /// (<see cref="ItemChange.SetFile"/>; a date into a field of a date and time as that day's midnight, as the title's
    /// words do, TK-4.3c). Or the field to go back to and why: the title empty; a date typed for a field the list does not
    /// have, whose value would be kept and shown to no one (as axKit Tools' add refuses it, TK-8.3); a value the field
    /// does not take.
    /// </summary>
    public static (FlatItem? Item, string Field, string? Refused) Item(ItemDocument form, string list, ListConfig config, DateTime now)
    {
        var title = form.Title.Trim();
        if (title.Length == 0)
        {
            return (null, ItemDocument.TitleField, NoTitle);
        }

        var values = new List<KeyValuePair<string, JsonNode?>>();
        foreach (var name in DateFields)
        {
            var at = form.IndexOf(name);
            if (at < 0 || FieldTypes.ReadDate(form.Fields[at].Value) is not { } date)
            {
                continue;
            }

            var field = config.ItemFields.FirstOrDefault(field => field.Title.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (field is null)
            {
                return (null, name, NoField(list, name));
            }

            var value = field.Type == FieldTypes.DateTime ? FieldTypes.DateTimeText(date.ToDateTime(TimeOnly.MinValue)) : FieldTypes.DateText(date);
            values.Add(new(field.Title, JsonValue.Create(value)));
        }

        var item = TaskRules.NewItem(title, config, now);
        foreach (var value in values)
        {
            var (file, changed) = ItemChange.SetFile(item, config, ItemChange.Titled([value]));
            if (file is null)
            {
                return (null, value.Key, changed.Refused);
            }

            item = file;
        }

        return (item, string.Empty, null);
    }

    /// <summary>"Home has no Due field: empty Due, or choose another list".</summary>
    public static string NoField(string list, string field) => $"{list} has no {field} field: empty {field}, or choose another list";

    /// <summary>What is said as the task is added, and again when the second form is left with Escape (TK-10.3): "Added to Home".</summary>
    public static string Said(string list) => "Added to " + list;

    /// <summary>What the form's place says when the top folder holds no list to add to (TK-10.6).</summary>
    public static string NoLists(string newListKey) => $"You have no lists yet to add a task to. Open axTask and make one with New list, {newListKey}; then this key adds to it. Escape goes back.";

    /// <summary>What the form's place says when the lists could not be read (TK-10.6), with the reason Windows gave.</summary>
    public static string ReadFailed(string reason) => "Your lists could not be read: " + reason;
}
