using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxTask.Core;

/// <summary>
/// What makes an item a task (docs/axTask/SPEC.md TK-4): a check field titled Done (TK-D2), with a Due date; the
/// default fields of a new item and the row's summary; All tasks' order is its smart list's (`SmartList.AllTasks`, TK-5.1).
/// </summary>
public static class TaskRules
{
    public const string DoneField = "Done";
    public const string StartField = "Start";
    public const string DueField = "Due";

    /// <summary>The field a list may name for the day an item was made (SPEC.md TK-4.1a): filled as the item is added, and never after.</summary>
    public const string CreatedField = "Created";

    /// <summary>
    /// A new item with its Created filled (TK-4.1a): when the list's configuration names a field Created of type date, or
    /// date and time, and the item holds no value for it, today's date, or the moment, in the file's form; any other item
    /// as it is. Only a new item gets it: a list that names Created after its items were made leaves theirs empty.
    /// </summary>
    public static FlatItem WithCreated(FlatItem item, ListConfig config, DateTime now)
    {
        var field = config.ItemFields.FirstOrDefault(field => field.Title.Equals(CreatedField, StringComparison.OrdinalIgnoreCase));
        if (field is null || item.Text(field.Title).Length > 0)
        {
            return item;
        }

        var value = field.Type switch
        {
            FieldTypes.Date => FieldTypes.DateText(DateOnly.FromDateTime(now)),
            FieldTypes.DateTime => FieldTypes.DateTimeText(now),
            _ => null,
        };
        return value is null ? item : ItemChange.SetFile(item, config, ItemChange.Titled([new(field.Title, JsonValue.Create(value))])).File ?? item;
    }

    /// <summary>
    /// A new item of a list as axTask makes every one (TK-4.3b, TK-10.3): the Title alone with the list's fields at their
    /// first values, and its Created filled (<see cref="WithCreated"/>). Ctrl+N's item and Add a task's start here, each
    /// then setting what was typed through <see cref="ItemChange.SetFile"/>.
    /// </summary>
    public static FlatItem NewItem(string title, ListConfig config, DateTime now) => WithCreated(FlatItem.New(title, config), config, now);

    /// <summary>The task with its Done check set (TK-4.2), through the one way an item is changed (<see cref="ItemChange"/>); a plain item, without a Done check, as it is.</summary>
    public static ItemDocument WithDone(ItemDocument item, bool done) =>
        DoneIndex(item) is var index and >= 0
            ? ItemChange.Set(item, ItemChange.Key(item.Fields[index].Title), JsonValue.Create(done)).Item ?? item
            : item;

    /// <summary>TK-4.1: what a list without a template gives a new item; the Estimate, hours of work, next to Due (TK-4.13).</summary>
    public static readonly IReadOnlyList<ItemField> DefaultTemplate =
    [
        new(DoneField, FieldTypes.Check, JsonValue.Create(false), []),
        new(StartField, FieldTypes.Date, JsonValue.Create(string.Empty), []),
        new(DueField, FieldTypes.Date, JsonValue.Create(string.Empty), []),
        new(Timeline.EstimateField, FieldTypes.Number, JsonValue.Create(string.Empty), []),
    ];

    /// <summary>Whether a list's items have a Due, a date or a date and time: such a list offers Sort by, Due date (TK-4.12).</summary>
    public static bool HasDue(IReadOnlyList<ItemField> fields) =>
        fields.Any(field => field.Title.Equals(DueField, StringComparison.OrdinalIgnoreCase) && field.Type is FieldTypes.Date or FieldTypes.DateTime);

    /// <summary>The fields a list gives its items: its configuration's, or the default for a list that has no configuration yet.</summary>
    public static IReadOnlyList<ItemField> TemplateOf(ListConfig? list) => list?.ItemFields ?? DefaultTemplate;

    /// <summary>The index of the Done check; -1 for a plain item (TK-4.2).</summary>
    public static int DoneIndex(ItemDocument item)
    {
        var fields = item.Fields;
        for (var i = 0; i < fields.Count; i++)
        {
            if (fields[i].Type == FieldTypes.Check && fields[i].Title.Equals(DoneField, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    public static bool IsTask(ItemDocument item) => DoneIndex(item) >= 0;

    public static bool IsDone(ItemDocument item) => DoneIndex(item) is var i && i >= 0 && FieldTypes.IsTrue(item.Fields[i].Value);

    /// <summary>
    /// The fields of a list's items with a Done check first, or without one (TK-4.2's switch of a whole list). The
    /// switch is made in the list's configuration alone (AF-13.3): no item's file is touched, a Done an item holds is
    /// kept while the list is plain and shown again when it is a checklist again.
    /// </summary>
    public static IReadOnlyList<ItemField> TemplateWithDone(IReadOnlyList<ItemField> template, bool done)
    {
        var without = template.Where(field => !(field.Type == FieldTypes.Check && field.Title.Equals(DoneField, StringComparison.OrdinalIgnoreCase))).ToList();
        return done ? [new ItemField(DoneField, FieldTypes.Check, JsonValue.Create(false), []), .. without] : without;
    }

    /// <summary>
    /// What a change of a list's fields (a checklist made plain or back, a template applied, a conversion, AF-13.6)
    /// says when the configuration's "item fields" is no list (AF-11.7), which the change would write over: "The
    /// list's item fields are not a list: Ctrl+J opens its configuration in axJSON to mend"; null when the change can
    /// be written. The first words are <see cref="ListConfig.ItemFieldsNotAListWords"/>.
    /// </summary>
    public static string? FieldsChangeRefused(ListConfig config, string openKey) =>
        config.ItemFieldsNotAList ? $"{ListConfig.ItemFieldsNotAListWords}: {openKey} opens its configuration in axJSON to mend" : null;

    /// <summary>The Due date, a date field or a date and time; null for none.</summary>
    public static DateOnly? Due(ItemDocument item)
    {
        var index = item.IndexOf(DueField);
        if (index < 0)
        {
            return null;
        }

        var field = item.Fields[index];
        return field.Type == FieldTypes.DateTime && FieldTypes.ReadDateTime(field.Value) is { } moment
            ? DateOnly.FromDateTime(moment)
            : FieldTypes.ReadDate(field.Value);
    }

    /// <summary>TK-4.3: ", done", ", due 30 October", ", overdue since 30 October"; empty for a plain item without a due date.</summary>
    public static string Summary(ItemDocument item, DateOnly today)
    {
        var done = IsDone(item);
        var parts = new List<string>();
        if (done)
        {
            parts.Add("done");
        }

        if (Due(item) is { } due)
        {
            parts.Add(!done && due < today ? "overdue since " + FieldTypes.ShortDate(due, today) : due == today ? "due today" : "due " + FieldTypes.ShortDate(due, today));
        }

        return parts.Count == 0 ? string.Empty : ", " + string.Join(", ", parts);
    }

}
