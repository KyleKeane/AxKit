using AxKit.Core;

namespace AxTask.Core;

/// <summary>
/// The items whose date has come (docs/axTask/SPEC.md TK-4.12; the maintainer, 2026-12-02: "help flag up things that
/// are time sensitive and request an update about whether it is meant to increase in importance as a priority or
/// whether the deadline should be shifted back"): which items are due, the words said as a list opens, the order by
/// date, and what the review of them asks. Nothing is compared but an item's Due and today's date: no margin, no
/// threshold.
/// </summary>
public static class DueItems
{
    /// <summary>The answer that opens a box for the item's new date.</summary>
    public const string MoveAnswer = "Move its date";

    /// <summary>The answer that goes on to the next item, nothing changed.</summary>
    public const string LeaveAnswer = "Leave it";

    /// <summary>An item not done whose Due date (<see cref="TaskRules.Due"/>) is today or before.</summary>
    public static bool IsDue(ItemDocument item, DateOnly today) =>
        !TaskRules.IsDone(item) && TaskRules.Due(item) is { } due && due <= today;

    /// <summary>
    /// What a list says as it opens with due items, and with items late on the timeline that are not due yet (TK-4.13):
    /// "1 item is due", "3 items are due", "1 item is late on the timeline", "2 items are due, 1 more is late on the
    /// timeline".
    /// </summary>
    public static string Said(int count, int late = 0)
    {
        var due = count == 1 ? "1 item is due" : $"{count} items are due";
        if (late == 0)
        {
            return due;
        }

        var verb = late == 1 ? "is" : "are";
        return count == 0
            ? $"{(late == 1 ? "1 item" : $"{late} items")} {verb} late on the timeline"
            : $"{due}, {late} more {verb} late on the timeline";
    }

    /// <summary>
    /// The places of items in the order of their dates (Sort by, Due date): those with a date first, the earliest
    /// first, then those without; items of one date, and those without, keep the order they were given in.
    /// </summary>
    public static IReadOnlyList<int> ByDue(IReadOnlyList<DateOnly?> dates) =>
        [.. Enumerable.Range(0, dates.Count).OrderBy(place => dates[place] is null ? 1 : 0).ThenBy(place => dates[place] ?? DateOnly.MinValue)];

    /// <summary>
    /// The item's priority one step up: the option before its own in its Priority choice (the options in their
    /// list's order, the most important first, as High, Normal, Low); the last option for an item that has none.
    /// Null when the item has no Priority choice, the choice no options, or the item the first option already.
    /// </summary>
    public static string? RaisedPriority(ItemDocument item)
    {
        var index = item.IndexOf(TitleWords.PriorityField);
        if (index < 0 || item.Fields[index] is not { Type: FieldTypes.Choice, Options.Count: > 0 } field)
        {
            return null;
        }

        var now = FieldTypes.TextOf(field.Value);
        var at = field.Options.ToList().FindIndex(option => option.Equals(now, StringComparison.OrdinalIgnoreCase));
        return at switch
        {
            0 => null,
            < 0 => field.Options[^1],
            _ => field.Options[at - 1],
        };
    }

    /// <summary>The answer that raises the priority, naming what it becomes: "Raise its priority to High".</summary>
    public static string RaiseAnswer(string to) => $"Raise its priority to {to}";

    /// <summary>The review's answers for an item, in their order: the raise when there is one, then the move, then leave.</summary>
    public static IReadOnlyList<string> Answers(ItemDocument item) =>
        RaisedPriority(item) is { } to ? [RaiseAnswer(to), MoveAnswer, LeaveAnswer] : [MoveAnswer, LeaveAnswer];

    /// <summary>How far a date is from today: "today", "1 day ago", "3 days ago", "in 2 days".</summary>
    public static string DaysSaid(DateOnly date, DateOnly today)
    {
        var days = date.DayNumber - today.DayNumber;
        var count = Math.Abs(days);
        var words = count == 1 ? "1 day" : $"{count} days";
        return days == 0 ? "today" : days < 0 ? words + " ago" : "in " + words;
    }

    /// <summary>
    /// The review's question for one item: its name, its date read out and how far it is, then its priority where
    /// the item has a Priority choice: "Fix the tap: due 30 November 2026, Monday, 3 days ago. Priority Normal."
    /// </summary>
    public static string Question(string name, ItemDocument item, DateOnly today)
    {
        var index = item.IndexOf(TaskRules.DueField);
        var due = TaskRules.Due(item);
        var dated = index >= 0 && due is { } day ? $"due {FieldTypes.Spoken(item.Fields[index])}, {DaysSaid(day, today)}" : "no date";
        var priority = item.IndexOf(TitleWords.PriorityField) is var at and >= 0 && item.Fields[at].Type == FieldTypes.Choice
            ? FieldTypes.TextOf(item.Fields[at].Value) is { Length: > 0 } now ? $" Priority {now}." : " No priority."
            : string.Empty;
        return $"{name}: {dated}.{priority}";
    }
}
