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
/// its date or leave it; Sort by, Due date puts the dated items first. The timeline (TK-4.13; the maintainer, 2026-12-03:
/// "time estimates ... so we can have a sense of when things might push any deadlines past due"): in a list whose items
/// have an Estimate, the open items laid end to end in the order of work; one expected after its date is late on the
/// timeline, said in its line, as the list opens and in the review; Sort by, Order of work; F8 reads where an item
/// stands. The rules are <see cref="DueItems"/> and <see cref="Timeline"/>; every change goes through
/// <see cref="Commit"/>, one step of Ctrl+Z each.
/// </summary>
public sealed partial class TaskForm
{
    /// <summary>The place of Due date among <see cref="SortNames"/>.</summary>
    private const int DueDateOrder = 2;

    /// <summary>The place of Order of work among <see cref="SortNames"/> (TK-4.13).</summary>
    private const int WorkOrder = 3;

    protected override IReadOnlyList<string> SortNames => ["the list's own order", "name", "due date", "order of work"];

    /// <summary>The orders by date and of work are axTask's own: <see cref="ReadLevel"/> gives the rows in them (<see cref="OrderByDue"/>, <see cref="OrderByWork"/>).</summary>
    protected override bool OrdersRowsItself => SortChoice is DueDateOrder or WorkOrder;

    /// <summary>Due date is offered in a smart list and in a list whose items have a Due, Order of work in a list whose items have an Estimate; elsewhere each is greyed.</summary>
    protected override bool SortOffered(int choice) => choice switch
    {
        DueDateOrder => (_search is null && _smart is not null) || (InAList() && ListHasDue(_folder)),
        WorkOrder => InAList() && Timeline.HasEstimate(ConfigOfList(_folder)?.ItemFields ?? []),
        _ => true,
    };

    /// <summary>A list of the user's is shown: not the top, a smart list, the search or the Archive.</summary>
    private bool InAList() => !AtTop && _smart is null && !Gathered && !IsArchiveFolder(_folder);

    /// <summary>A list's own setting (Options, New items at the top, Keep a history of changes) refused outside <see cref="InAList"/>.</summary>
    private const string ListSettingRefusal = "Open a list of yours first: the setting is the list's own";

    /// <summary>Whether the list's items have a Due field (its configuration's, or the one a list without a file gets).</summary>
    private static bool ListHasDue(string folder) =>
        TaskRules.HasDue((ItemFolder.ReadConfig(folder).Config ?? ItemFolder.StarterConfig(folder)).ItemFields);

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

    /// <summary>The configuration a list's items are read through: its own, the one a list without a file gets, or null when its file does not read.</summary>
    private static ListConfig? ConfigOfList(string folder) => ItemFolder.ReadConfig(folder) switch
    {
        { Config: { } config } => config,
        { Text: null } => ItemFolder.StarterConfig(folder),
        _ => null,
    };

    /// <summary>
    /// The timeline of a list (TK-4.13): its open items in the order of work, each with where it stands; null for a list
    /// whose items have no Estimate. The items are given in the list's own order, as <see cref="ItemFolder.Read"/> gives them.
    /// </summary>
    private static List<(ItemFile Item, TimelinePlace Place)>? WorkOf(IReadOnlyList<ItemFile> items, ListConfig? config, DateOnly today) =>
        config is not null && Timeline.HasEstimate(config.ItemFields)
            ? [.. Timeline.Of([.. items.Select(item => item.Document)], Timeline.SettingsOf(config), today).Select(entry => (items[entry.Item], entry.Place))]
            : null;

    /// <summary>The item rows put in the order of work while Sort by is Order of work: the open items in it, then the done ones in the list's order.</summary>
    private void OrderByWork(List<ItemRow> rows, List<(ItemFile Item, TimelinePlace Place)>? work)
    {
        if (SortChoice != WorkOrder || work is null)
        {
            return;
        }

        var place = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (item, _) in work)
        {
            place.TryAdd(item.Path, place.Count);
        }

        var sorted = rows.OrderBy(row => place.TryGetValue(row.Key, out var at) ? at : int.MaxValue).ToList();
        rows.Clear();
        rows.AddRange(sorted);
    }

    /// <summary>
    /// The list's items to review, the earliest date first: those due, today or before, and those late on the timeline
    /// (TK-4.13); with how many of them are late and not due.
    /// </summary>
    private static (List<ItemFile> Items, int LateOnly) ToReview(string folder, DateOnly today)
    {
        var items = ItemFolder.Read(folder).Items;
        var late = (WorkOf(items, ConfigOfList(folder), today) ?? []).Where(entry => entry.Place.Late).Select(entry => entry.Item.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var picked = items.Where(item => DueItems.IsDue(item.Document, today) || late.Contains(item.Path)).ToList();
        var lateOnly = picked.Count(item => !DueItems.IsDue(item.Document, today));
        return ([.. DueItems.ByDue([.. picked.Select(item => TaskRules.Due(item.Document))]).Select(place => picked[place])], lateOnly);
    }

    /// <summary>What a list says as it is gone into, and as it opens at the start: "2 items are due", "1 item is late on the timeline"; null in any other level, or with none.</summary>
    protected override string? OpenedNote()
    {
        if (!InAList() || ItemFolder.IsEarlier(_folder))
        {
            return null;
        }

        var (items, lateOnly) = ToReview(_folder, Today);
        return items.Count > 0 ? DueItems.Said(items.Count - lateOnly, lateOnly) : null;
    }

    /// <summary>
    /// Actions, Review due items (TK-4.12, TK-4.13): the list's due items and those late on the timeline, one question
    /// each, in the order of their dates. The edge sound and the words where there is no list or nothing to review.
    /// </summary>
    private void ReviewDueItems()
    {
        if (!InAList())
        {
            Refuse("Open a list first: the review goes through the due items of the list you are in");
            return;
        }

        var (items, lateOnly) = ToReview(_folder, Today);
        if (items.Count == 0)
        {
            EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);
            var config = ConfigOfList(_folder);
            var withDays = config is not null && Timeline.HasEstimate(config.ItemFields) && Timeline.HoursOfDays(Timeline.SettingsOf(config), Today) is not null;
            Announce(withDays ? "No item of this list is due or late on the timeline" : "No item of this list is due", true);
            return;
        }

        AskDue([.. items.Select(item => item.Path)], 0, lateOnly == 0 ? "due item" : "item");
    }

    /// <summary>
    /// The question for the item at <paramref name="at"/>, read again from its list: one done, dated later, no longer
    /// late on the timeline or gone meanwhile is passed over. An item late on the timeline is said so first. A plain
    /// list of answers that starts on the first: Raise its priority (where there is a step up), Move its date, Leave
    /// it; Escape ends the review. After the last, "Review done" and the count, in <paramref name="noun"/>.
    /// </summary>
    private void AskDue(IReadOnlyList<string> paths, int at, string noun)
    {
        var today = Today;
        ItemFile? found = null;
        TimelinePlace? place = null;
        for (; at < paths.Count; at++)
        {
            var folder = Path.GetDirectoryName(paths[at]) ?? string.Empty;
            var items = ItemFolder.Read(folder).Items;
            if (items.FirstOrDefault(item => item.Path.Equals(paths[at], StringComparison.OrdinalIgnoreCase)) is not { ConfigProblem: null } read)
            {
                continue;
            }

            place = (WorkOf(items, ConfigOfList(folder), today) ?? []).Where(entry => entry.Item.Path.Equals(read.Path, StringComparison.OrdinalIgnoreCase)).Select(entry => entry.Place).FirstOrDefault();
            if (DueItems.IsDue(read.Document, today) || place is { Late: true })
            {
                found = read;
                break;
            }
        }

        if (found is null)
        {
            // After the last answer's own words, which it does not cut off.
            Announce($"Review done: {Count(paths.Count, noun)}", false);
            return;
        }

        var name = ItemFolder.NameOf(found);
        var answers = DueItems.Answers(found.Document);
        var question = (place is { Late: true } ? Timeline.LateSaid(place, today) + " " : string.Empty) + DueItems.Question(name, found.Document, today);
        var title = $"{(DueItems.IsDue(found.Document, today) ? "Due item" : "Late item")} {at + 1} of {paths.Count}";
        void Next() => AskDue(paths, at + 1, noun);
        ChooseFromList(title, question, "Choose what to do", answers, 0, chosen =>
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

    /// <summary>
    /// F8, read with details (TK-4.13, bundle AX-8.18 rule 5): the item you are on, its line's words, then where it stands
    /// on its list's timeline: its estimate, the work before it, the day it is expected and, with a date, the days to
    /// spare or late. A done task is not on the timeline; a list whose items have no Estimate has none.
    /// </summary>
    private void ReadWithDetails()
    {
        if (SelectedRow() is not { Tag: ItemFile item })
        {
            Refuse("Read with details reads an item: go to one first");
            return;
        }

        var today = Today;
        var name = ItemFolder.NameOf(item) + TaskRules.Summary(item.Document, today);
        var folder = Path.GetDirectoryName(item.Path) ?? string.Empty;
        var config = ConfigOfList(folder);
        if (config is null || !Timeline.HasEstimate(config.ItemFields))
        {
            Announce(name + ". No timeline: the items of this list have no Estimate field", true);
            return;
        }

        var items = ItemFolder.Read(folder).Items;
        var settings = Timeline.SettingsOf(config);
        var at = items.ToList().FindIndex(one => one.Path.Equals(item.Path, StringComparison.OrdinalIgnoreCase));
        if (Timeline.Of([.. items.Select(one => one.Document)], settings, today).FirstOrDefault(entry => entry.Item == at) is not { } entry)
        {
            Announce(name + ". Done: not on the timeline", true);
            return;
        }

        Announce(Timeline.Detail(name, Timeline.EstimateOf(items[at].Document), entry.Place, today, settings.Problem ?? Timeline.SetTheHours), true);
    }
}
