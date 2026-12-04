using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;
using AxTask.Core;

namespace AxTask;

/// <summary>
/// The target dates (SPEC.md TK-4.12; the maintainer, 2026-12-02: "a field into axtask next to priority that will help
/// flag up things that are time sensitive and request an update about whether it is meant to increase in importance
/// as a priority or whether the deadline should be shifted back"). A list says as it opens how many of its items are
/// due, today or before; Actions, Review due items asks of each, one at a time, whether to raise its priority, move
/// its date or leave it; Sort by, Due date puts the dated items first. The rules are <see cref="DueItems"/>; every
/// change goes through <see cref="Commit"/>, one step of Ctrl+Z each.
/// </summary>
public sealed partial class TaskForm
{
    /// <summary>The place of Due date among <see cref="SortNames"/>.</summary>
    private const int DueDateOrder = 2;

    protected override IReadOnlyList<string> SortNames => ["the list's own order", "name", "due date"];

    /// <summary>The order by date is axTask's own: <see cref="ReadLevel"/> gives the rows in it (<see cref="OrderByDue"/>).</summary>
    protected override bool OrdersRowsItself => SortChoice == DueDateOrder;

    /// <summary>Due date is offered in a smart list and in a list whose items have a Due; elsewhere it is greyed.</summary>
    protected override bool SortOffered(int choice) =>
        choice != DueDateOrder || (_search is null && _smart is not null) || (InAList() && ListHasDue(_folder));

    /// <summary>A list of the user's is shown: not the top, a smart list, the search or the Archive.</summary>
    private bool InAList() => !AtTop && _smart is null && !Gathered && !IsArchiveFolder(_folder);

    /// <summary>Whether the list's items have a Due field (its configuration's, or the one a list without a file gets).</summary>
    private static bool ListHasDue(string folder) =>
        (ItemFolder.ReadConfig(folder).Config ?? ItemFolder.StarterConfig(folder)).ItemFields
            .Any(field => field.Title.Equals(TaskRules.DueField, StringComparison.OrdinalIgnoreCase) && field.Type is FieldTypes.Date or FieldTypes.DateTime);

    /// <summary>The item rows put in the order of their Due dates while Sort by is Due date (the rows read are the level's items alone).</summary>
    private void OrderByDue(List<ItemRow> rows)
    {
        if (SortChoice != DueDateOrder)
        {
            return;
        }

        var sorted = DueItems.ByDue([.. rows.Select(row => row.Tag is ItemFile item ? TaskRules.Due(item.Document) : null)]).Select(place => rows[place]).ToList();
        rows.Clear();
        rows.AddRange(sorted);
    }

    /// <summary>The list's items that are due, today or before, the earliest date first.</summary>
    private static List<ItemFile> DueIn(string folder, DateOnly today)
    {
        var due = ItemFolder.Read(folder).Items.Where(item => DueItems.IsDue(item.Document, today)).ToList();
        return [.. DueItems.ByDue([.. due.Select(item => TaskRules.Due(item.Document))]).Select(place => due[place])];
    }

    /// <summary>What a list says as it is gone into, and as it opens at the start: "2 items are due"; null in any other level, or with none due.</summary>
    protected override string? OpenedNote() =>
        InAList() && !ItemFolder.IsEarlier(_folder) && DueIn(_folder, Today).Count is > 0 and var count ? DueItems.Said(count) : null;

    /// <summary>
    /// Actions, Review due items (TK-4.12): the list's due items, one question each, in the order of their dates. The
    /// edge sound and the words where there is no list or nothing is due.
    /// </summary>
    private void ReviewDueItems()
    {
        if (!InAList())
        {
            Refuse("Open a list first: the review goes through the due items of the list you are in");
            return;
        }

        var due = DueIn(_folder, Today);
        if (due.Count == 0)
        {
            EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);
            Announce("No item of this list is due", true);
            return;
        }

        AskDue([.. due.Select(item => item.Path)], 0);
    }

    /// <summary>
    /// The question for the item at <paramref name="at"/>, read again from its file: one done, dated later or gone
    /// meanwhile is passed over. A plain list of answers that starts on the first: Raise its priority (where there is a
    /// step up), Move its date, Leave it; Escape ends the review. After the last, "Review done" and the count.
    /// </summary>
    private void AskDue(IReadOnlyList<string> paths, int at)
    {
        var today = Today;
        ItemFile? found = null;
        for (; at < paths.Count; at++)
        {
            if (ItemFolder.ReadItem(paths[at]) is { ConfigProblem: null } read && DueItems.IsDue(read.Document, today))
            {
                found = read;
                break;
            }
        }

        if (found is null)
        {
            // After the last answer's own words, which it does not cut off.
            Announce($"Review done: {Count(paths.Count, "due item")}", false);
            return;
        }

        var name = ItemFolder.NameOf(found);
        var answers = DueItems.Answers(found.Document);
        void Next() => AskDue(paths, at + 1);
        ChooseFromList($"Due item {at + 1} of {paths.Count}", DueItems.Question(name, found.Document, today), "Choose what to do", answers, 0, chosen =>
        {
            var answer = answers[chosen];
            if (answer == DueItems.MoveAnswer)
            {
                AskNewDate(found, name, Next);
            }
            else if (answer == DueItems.LeaveAnswer)
            {
                Next();
            }
            else if (DueItems.RaisedPriority(found.Document) is { } to && ChangeDue(found, TitleWords.PriorityField, JsonValue.Create(to), $"{name}, Priority: {to}"))
            {
                Next();
            }
        });
    }

    /// <summary>Move its date: one field, the date as it is, typed as every date is (today, +7, a weekday, 2027-01-31); an empty or wrong date refused in the field.</summary>
    private void AskNewDate(ItemFile item, string name, Action next)
    {
        var index = item.Document.IndexOf(TaskRules.DueField);
        var field = item.Document.Fields[index];
        string? Refused(string typed) =>
            typed.Trim().Length == 0 ? "Type the new date: an empty one would take the item's date away" : FieldTypes.Parse(field.Type, typed, [], Today).Refused;
        AskText($"Move the date of {name}", "Type the new date: 2027-01-31, tomorrow, +7 or a weekday. Escape ends the review.", "New date:", "Type the new date", FieldTypes.TextOf(field.Value), "&Move",
            typed =>
            {
                var value = FieldTypes.Parse(field.Type, typed, [], Today).Value;
                var said = $"{name}, {field.Title}: {FieldTypes.Spoken(field with { Value = value })}";
                if (ChangeDue(item, field.Title, value, said))
                {
                    next();
                }
            },
            refused: Refused);
    }

    /// <summary>One field of a due item changed through the one way an item is changed (<see cref="ItemChange"/>), as one step; false when it was refused or the file changed meanwhile, which ends the review.</summary>
    private bool ChangeDue(ItemFile item, string title, JsonNode? value, string said)
    {
        if (!Changeable(item) || !CheckFresh(item.Path, item.Text))
        {
            return false;
        }

        var changed = ItemChange.Set(item.Document, ItemChange.Key(title), value);
        if (changed.Item is null)
        {
            Refuse(changed.Refused!);
            return false;
        }

        return Commit(new Step([FileChange.Write(item.Path, item.Text, item.TextWith(changed.Item))], said), item.Path);
    }
}
