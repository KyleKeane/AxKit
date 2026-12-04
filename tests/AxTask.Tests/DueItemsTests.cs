using System.Text.Json.Nodes;
using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

/// <summary>The items whose date has come, their order by date and the review's question and answers (SPEC.md TK-4.12).</summary>
public class DueItemsTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    private static readonly string[] Priorities = ["High", "Normal", "Low"];

    /// <summary>A task of the default kind with a Priority choice: Done, Due, Priority, as the list's configuration would give them.</summary>
    private static ItemDocument Task(string due, bool done = false, string priority = "", bool withPriority = true, string dueType = FieldTypes.Date) =>
        ItemDocument.NewItem("Fix the tap",
        [
            new(TaskRules.DoneField, FieldTypes.Check, JsonValue.Create(done), []),
            new(TaskRules.DueField, dueType, JsonValue.Create(due), []),
            .. withPriority ? [new ItemField(TitleWords.PriorityField, FieldTypes.Choice, JsonValue.Create(priority), Priorities)] : Array.Empty<ItemField>(),
        ]);

    [Theory]
    [InlineData("2026-12-03", false, true)]
    [InlineData("2026-11-30", false, true)]
    [InlineData("2026-12-04", false, false)]
    [InlineData("2026-11-30", true, false)]
    [InlineData("", false, false)]
    [InlineData("next week", false, false)]
    public void An_item_is_due_when_it_is_not_done_and_its_date_is_today_or_before(string due, bool done, bool expected) =>
        Assert.Equal(expected, DueItems.IsDue(Task(due, done), Today));

    [Fact]
    public void A_date_and_time_is_due_on_its_day_and_a_plain_item_without_done_counts_as_open()
    {
        Assert.True(DueItems.IsDue(Task("2026-12-03T18:00", dueType: FieldTypes.DateTime), Today));
        var plain = ItemDocument.NewItem("Read", [new(TaskRules.DueField, FieldTypes.Date, JsonValue.Create("2026-12-01"), [])]);
        Assert.True(DueItems.IsDue(plain, Today));
        var withoutDue = ItemDocument.NewItem("Read", [new(TaskRules.DoneField, FieldTypes.Check, JsonValue.Create(false), [])]);
        Assert.False(DueItems.IsDue(withoutDue, Today));
    }

    [Fact]
    public void What_a_list_says_as_it_opens()
    {
        Assert.Equal("1 item is due", DueItems.Said(1));
        Assert.Equal("3 items are due", DueItems.Said(3));
    }

    [Fact]
    public void Dated_items_come_first_the_earliest_first_and_the_rest_keep_their_order()
    {
        DateOnly? Day(int day) => new DateOnly(2026, 12, day);
        Assert.Equal([3, 1, 4, 0, 2], DueItems.ByDue([null, Day(9), null, Day(2), Day(9)]));
        Assert.Equal([0, 1], DueItems.ByDue([null, null]));
        Assert.Empty(DueItems.ByDue([]));
    }

    [Theory]
    [InlineData("Low", "Normal")]
    [InlineData("normal", "High")]
    [InlineData("", "Low")]
    [InlineData("Urgent", "Low")]
    public void The_priority_goes_one_option_up_and_an_empty_one_to_the_last(string now, string raised)
    {
        Assert.Equal(raised, DueItems.RaisedPriority(Task("2026-11-30", priority: now)));
        Assert.Equal(["Raise its priority to " + raised, "Move its date", "Leave it"], DueItems.Answers(Task("2026-11-30", priority: now)));
    }

    [Fact]
    public void An_item_at_the_first_priority_or_without_a_priority_choice_is_not_offered_the_raise()
    {
        Assert.Null(DueItems.RaisedPriority(Task("2026-11-30", priority: "High")));
        Assert.Null(DueItems.RaisedPriority(Task("2026-11-30", withPriority: false)));
        var noOptions = ItemDocument.NewItem("Read", [new(TitleWords.PriorityField, FieldTypes.Choice, JsonValue.Create(string.Empty), [])]);
        Assert.Null(DueItems.RaisedPriority(noOptions));
        var asText = ItemDocument.NewItem("Read", [new(TitleWords.PriorityField, FieldTypes.Text, JsonValue.Create("High"), [])]);
        Assert.Null(DueItems.RaisedPriority(asText));
        Assert.Equal(["Move its date", "Leave it"], DueItems.Answers(Task("2026-11-30", priority: "High")));
    }

    [Theory]
    [InlineData("2026-12-03", "today")]
    [InlineData("2026-12-02", "1 day ago")]
    [InlineData("2026-11-30", "3 days ago")]
    [InlineData("2026-12-05", "in 2 days")]
    [InlineData("2026-12-04", "in 1 day")]
    public void How_far_a_date_is_from_today(string date, string said) =>
        Assert.Equal(said, DueItems.DaysSaid(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture), Today));

    [Fact]
    public void The_question_reads_the_date_how_far_it_is_and_the_priority()
    {
        Assert.Equal("Fix the tap: due 30 November 2026, Monday, 3 days ago. Priority Normal.", DueItems.Question("Fix the tap", Task("2026-11-30", priority: "Normal"), Today));
        Assert.Equal("Fix the tap: due 3 December 2026, Thursday, today. No priority.", DueItems.Question("Fix the tap", Task("2026-12-03"), Today));
        Assert.Equal("Fix the tap: due 30 November 2026, Monday, 3 days ago.", DueItems.Question("Fix the tap", Task("2026-11-30", withPriority: false), Today));
        Assert.Equal("Fix the tap: due 3 December 2026, Thursday, 09:30, today. No priority.", DueItems.Question("Fix the tap", Task("2026-12-03T09:30", dueType: FieldTypes.DateTime), Today));
    }
}
