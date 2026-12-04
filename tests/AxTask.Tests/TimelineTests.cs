using System.Text.Json.Nodes;
using AxKit.Core;
using AxTask.Core;

namespace AxTask.Tests;

/// <summary>The timeline of a list (SPEC.md TK-4.13): the order of work, the items laid end to end from today, the two settings and the words.</summary>
public class TimelineTests
{
    /// <summary>A Thursday.</summary>
    private static readonly DateOnly Today = new(2026, 12, 3);

    private static readonly DayOfWeek[] Weekdays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    private static DateOnly Day(int days) => Today.AddDays(days);

    private static TimelineItem Item(decimal? estimate, int? dueIn = null) => new(estimate, dueIn is { } days ? Day(days) : null);

    private static TimelineSettings Settings(decimal? hours, params DayOfWeek[] days) => new(hours, days.Length == 0 ? Timeline.Week : days, null);

    [Fact]
    public void Items_are_laid_end_to_end_from_today_a_day_holding_its_hours()
    {
        // Six hours a day, every day: 4 ends today, 4 more tomorrow (8 of 12), 6 more the day after (14 of 18).
        var places = Timeline.Lay([Item(4), Item(4), Item(6)], Today, Timeline.HoursOfDays(Settings(6), Today));
        Assert.Equal([0m, 4m, 8m], places.Select(place => place.Before));
        Assert.Equal([4m, 8m, 14m], places.Select(place => place.Through));
        Assert.Equal([Day(0), Day(1), Day(2)], places.Select(place => place.Expected));
    }

    [Fact]
    public void A_day_not_worked_holds_nothing()
    {
        // Thursday 6, Friday 6, the weekend nothing, Monday 6: 13 hours end on Monday.
        var places = Timeline.Lay([Item(12), Item(1)], Today, Timeline.HoursOfDays(Settings(6, Weekdays), Today));
        Assert.Equal([Day(1), Day(4)], places.Select(place => place.Expected));
        // Started on a Saturday, two hours of work are done on Monday.
        var saturday = Day(2);
        var fromSaturday = Timeline.Lay([Item(2)], saturday, Timeline.HoursOfDays(Settings(6, Weekdays), saturday));
        Assert.Equal(Day(4), fromSaturday[0].Expected);
    }

    [Fact]
    public void An_item_without_an_estimate_takes_no_time_and_is_counted_for_those_after_it()
    {
        var places = Timeline.Lay([Item(null), Item(3), Item(null), Item(5)], Today, Timeline.HoursOfDays(Settings(4), Today));
        Assert.Equal([0, 1, 1, 2], places.Select(place => place.WithoutEstimateBefore));
        Assert.Equal([0m, 3m, 3m, 8m], places.Select(place => place.Through));
        // The first takes nothing and is expected today; the last ends on the second day's fourth hour.
        Assert.Equal([Day(0), Day(0), Day(0), Day(1)], places.Select(place => place.Expected));
    }

    [Fact]
    public void Without_the_hours_a_day_there_are_sums_and_no_days_and_nothing_is_late()
    {
        var places = Timeline.Lay([Item(10, dueIn: -5), Item(2, dueIn: 0)], Today, Timeline.HoursOfDays(Settings(null), Today));
        Assert.Equal([10m, 12m], places.Select(place => place.Through));
        Assert.All(places, place => Assert.Null(place.Expected));
        Assert.All(places, place => Assert.False(place.Late));
        Assert.All(places, place => Assert.Null(place.DaysToSpare));
    }

    [Fact]
    public void A_dated_item_is_late_when_it_is_expected_after_its_date()
    {
        // Eight hours a day: 8 today, 16 tomorrow, 24 the day after.
        var places = Timeline.Lay([Item(8, dueIn: 0), Item(8, dueIn: 0), Item(8, dueIn: -3), Item(8, dueIn: 30), Item(8)], Today, Timeline.HoursOfDays(Settings(8), Today));
        // A date today, done today: no day to spare, not late.
        Assert.Equal(0, places[0].DaysToSpare);
        Assert.False(places[0].Late);
        // A date today, expected tomorrow: one day late.
        Assert.Equal(-1, places[1].DaysToSpare);
        Assert.True(places[1].Late);
        // A date past is late by the days from it to the day expected.
        Assert.Equal(-5, places[2].DaysToSpare);
        Assert.Equal(27, places[3].DaysToSpare);
        Assert.False(places[3].Late);
        // No date: never late.
        Assert.Null(places[4].DaysToSpare);
        Assert.False(places[4].Late);
    }

    [Fact]
    public void A_list_with_no_dates_has_a_timeline_without_lateness()
    {
        var places = Timeline.Lay([Item(3), Item(3)], Today, Timeline.HoursOfDays(Settings(2), Today));
        Assert.Equal([Day(1), Day(2)], places.Select(place => place.Expected));
        Assert.DoesNotContain(places, place => place.Late);
    }

    [Fact]
    public void The_days_are_a_plain_sequence_and_one_that_ends_leaves_the_rest_without_a_day()
    {
        // The hours of each day as a calendar might one day give them, in place of the two settings.
        var places = Timeline.Lay([Item(2), Item(3), Item(10)], Today, [1m, 0m, 4m]);
        Assert.Equal([Day(2), Day(2), null], places.Select(place => place.Expected));
        Assert.Empty(Timeline.Lay([], Today, [1m]));
    }

    [Fact]
    public void More_hours_than_fit_before_the_calendars_last_day_have_no_day_and_throw_nothing()
    {
        var places = Timeline.Lay([Item(1e12m), Item(1)], Today, Timeline.HoursOfDays(Settings(24), Today));
        Assert.All(places, place => Assert.Null(place.Expected));
        Assert.Equal(1e12m + 1, places[1].Through);
    }

    [Fact]
    public void The_order_of_work_is_the_priority_then_the_lists_order_and_those_without_one_last() =>
        Assert.Equal([1, 4, 0, 3, 2], Timeline.OrderOfWork([1, 0, null, 2, 0]));

    private static ItemDocument Task(string title, string priority = "", string estimate = "", string due = "", bool done = false) =>
        ItemDocument.NewItem(title,
        [
            new(TaskRules.DoneField, FieldTypes.Check, JsonValue.Create(done), []),
            new(TitleWords.PriorityField, FieldTypes.Choice, JsonValue.Create(priority), ["High", "Normal", "Low"]),
            new(TaskRules.DueField, FieldTypes.Date, JsonValue.Create(due), []),
            new(Timeline.EstimateField, FieldTypes.Number, estimate.Length == 0 ? JsonValue.Create(string.Empty) : JsonValue.Create(decimal.Parse(estimate, System.Globalization.CultureInfo.InvariantCulture)), []),
        ]);

    [Fact]
    public void A_lists_open_items_are_laid_in_the_order_of_work_and_a_done_one_is_not_on_it()
    {
        ItemDocument[] items =
        [
            Task("Sweep", "Low", "1"),
            Task("Pay the bill", "High", "2", done: true),
            Task("Fix the tap", "Normal", "3", "2026-12-03"),
            Task("Oil the hinge", "High", "2.5"),
            // A plain item, without Done, is open; an estimate that is no number counts as none.
            ItemDocument.NewItem("Read", [new(Timeline.EstimateField, FieldTypes.Number, JsonValue.Create("not a number"), [])]),
        ];
        var entries = Timeline.Of(items, Settings(3), Today);
        Assert.Equal([3, 2, 0, 4], entries.Select(entry => entry.Item));
        Assert.Equal([0m, 2.5m, 5.5m, 6.5m], entries.Select(entry => entry.Place.Before));
        Assert.Equal(6.5m, entries[3].Place.Through);
        // Fix the tap ends on the second day, after its date of today.
        Assert.True(entries[1].Place.Late);
        Assert.Equal(Day(1), entries[1].Place.Expected);
    }

    [Theory]
    [InlineData("3", 3)]
    [InlineData("0", 0)]
    [InlineData("-2", null)]
    [InlineData("", null)]
    public void An_estimate_is_a_number_of_hours_zero_or_more(string written, int? hours)
    {
        Assert.Equal(hours, (int?)Timeline.EstimateOf(Task("Fix the tap", estimate: written)));
        var asText = ItemDocument.NewItem("Read", [new(Timeline.EstimateField, FieldTypes.Number, JsonValue.Create(written), [])]);
        Assert.Equal(hours, (int?)Timeline.EstimateOf(asText));
    }

    [Fact]
    public void A_list_has_a_timeline_where_its_items_have_an_estimate_that_is_a_number()
    {
        Assert.True(Timeline.HasEstimate(TaskRules.DefaultTemplate));
        Assert.False(Timeline.HasEstimate([new(Timeline.EstimateField, FieldTypes.Text, JsonValue.Create(string.Empty), [])]));
        Assert.False(Timeline.HasEstimate([]));
    }

    // ---- the two settings ----

    private static ListConfig Config(string details) =>
        ListConfig.Parse($$"""{ "format": "axkit-list 2", "details": {{{details}}}, "item fields": [{ "title": "Estimate", "type": "number" }] }""");

    [Fact]
    public void A_list_without_the_settings_has_no_hours_and_works_every_day()
    {
        var settings = Timeline.SettingsOf(Config("\"Notes\": \"\""));
        Assert.Null(settings.HoursADay);
        Assert.Equal(Timeline.Week, settings.DaysWorked);
        Assert.Null(settings.Problem);
        Assert.Null(Timeline.HoursOfDays(settings, Today));
    }

    [Fact]
    public void The_settings_are_read_from_the_lists_details_case_aside()
    {
        var settings = Timeline.SettingsOf(Config("\"Hours a day\": 6.5, \"Days Worked\": \"friday, Monday\""));
        Assert.Equal(6.5m, settings.HoursADay);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Friday], settings.DaysWorked);
        Assert.Equal(6m, Timeline.SettingsOf(Config("\"hours a day\": \"6\"")).HoursADay);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("25")]
    [InlineData("many")]
    public void Hours_a_day_that_are_no_hours_of_a_day_are_a_problem_said_and_give_no_days(string hours)
    {
        var settings = Timeline.SettingsOf(Config($"\"hours a day\": \"{hours}\""));
        Assert.Null(settings.HoursADay);
        Assert.Equal($"Hours of work a day, for the timeline: {hours} is not a number of hours above 0 and at most 24. Type the hours, such as 6 or 2.5, or empty for none", settings.Problem);
        Assert.Null(Timeline.HoursOfDays(settings, Today));
    }

    [Fact]
    public void Days_worked_name_days_of_the_week_with_commas_and_a_word_that_is_none_is_refused()
    {
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Wednesday], Timeline.ParseDays(" wednesday ,MONDAY, Monday").Days);
        Assert.Equal(Timeline.Week, Timeline.ParseDays("  ").Days);
        Assert.Equal("Days worked: Mon is not a day of the week. Write the days with commas between them, such as Monday, Tuesday, Wednesday, or empty for every day", Timeline.ParseDays("Monday, Mon").Refused);
        Assert.Equal("Days worked: an empty name is not a day of the week. Write the days with commas between them, such as Monday, Tuesday, Wednesday, or empty for every day", Timeline.ParseDays("Monday,,Friday").Refused);
        Assert.NotNull(Timeline.SettingsOf(Config("\"hours a day\": 6, \"days worked\": \"weekdays\"")).Problem);
    }

    [Fact]
    public void A_setting_typed_under_its_title_is_written_under_its_own_name_checked_and_in_the_weeks_order()
    {
        Assert.Equal(Timeline.HoursADayDetail, Timeline.DetailOfTitle("Hours of work a day, for the timeline"));
        Assert.Equal(Timeline.DaysWorkedDetail, Timeline.DetailOfTitle("days worked"));
        Assert.Null(Timeline.DetailOfTitle("Notes"));
        Assert.True(Timeline.IsSetting("Hours a day"));
        Assert.False(Timeline.IsSetting(Timeline.HoursADayTitle));

        Assert.Equal("Friday, Sunday", FieldTypes.TextOf(Timeline.SettingValue(Timeline.DaysWorkedDetail, JsonValue.Create("sunday, friday")).Value));
        Assert.Equal("Monday, Tuesday, Wednesday, Thursday, Friday, Saturday, Sunday", FieldTypes.TextOf(Timeline.SettingValue(Timeline.DaysWorkedDetail, JsonValue.Create(string.Empty)).Value));
        Assert.NotNull(Timeline.SettingValue(Timeline.DaysWorkedDetail, JsonValue.Create("Funday")).Refused);
        Assert.Equal("6", Timeline.SettingValue(Timeline.HoursADayDetail, JsonValue.Create(6L)).Value!.ToJsonString());
        Assert.NotNull(Timeline.SettingValue(Timeline.HoursADayDetail, JsonValue.Create(30L)).Refused);
        Assert.Null(Timeline.SettingValue(Timeline.HoursADayDetail, JsonValue.Create(string.Empty)).Refused);
    }

    // ---- the words ----

    [Theory]
    [InlineData("1", "1 hour")]
    [InlineData("3", "3 hours")]
    [InlineData("2.5", "2.5 hours")]
    [InlineData("2.50", "2.5 hours")]
    [InlineData("0", "0 hours")]
    public void Hours_are_said_as_written(string hours, string said) =>
        Assert.Equal(said, Timeline.HoursSaid(decimal.Parse(hours, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData(17, "17 days to spare")]
    [InlineData(1, "1 day to spare")]
    [InlineData(0, "no day to spare")]
    [InlineData(-1, "1 day late")]
    [InlineData(-9, "9 days late")]
    public void The_days_to_spare_or_late(int days, string said) => Assert.Equal(said, Timeline.SpareSaid(days));

    [Fact]
    public void The_sentence_of_a_dated_item_names_both_dates_and_what_lies_between()
    {
        string Iso(DateOnly date) => FieldTypes.DateText(date);
        Assert.Equal("due 2027-01-31, expected 2027-01-14: 17 days to spare", Timeline.DueSentence(new(2027, 1, 31), new(2027, 1, 14), Iso));
        Assert.Equal("due 2027-01-31, expected 2027-02-09: 9 days late", Timeline.DueSentence(new(2027, 1, 31), new(2027, 2, 9), Iso));
    }

    [Fact]
    public void A_line_ends_with_the_day_expected_in_the_order_of_work_and_with_late_on_the_timeline_in_any_order()
    {
        var late = new TimelinePlace(0, 8, 0, Day(1), Day(0));
        var calm = new TimelinePlace(0, 8, 0, Day(40), null);
        Assert.Equal(", expected 4 December, late on the timeline", Timeline.LineEnd(late, true, Today));
        Assert.Equal(", late on the timeline", Timeline.LineEnd(late, false, Today));
        Assert.Equal(", expected 12 January 2027", Timeline.LineEnd(calm, true, Today));
        Assert.Equal(string.Empty, Timeline.LineEnd(calm, false, Today));
        Assert.Equal(string.Empty, Timeline.LineEnd(null, true, Today));
        Assert.Equal(string.Empty, Timeline.LineEnd(new TimelinePlace(0, 8, 0, null, Day(-3)), true, Today));
    }

    [Fact]
    public void Read_with_details_says_the_estimate_the_work_before_and_the_day_or_what_to_set()
    {
        Assert.Equal(
            "Fix the tap, due 31 January 2027: estimate 3 hours, 12 hours of work before it. 2 items before it have no estimate and take no time on the timeline. Due 31 January 2027, expected 14 January 2027: 17 days to spare.",
            Timeline.Detail("Fix the tap, due 31 January 2027", 3, new TimelinePlace(12, 15, 2, new(2027, 1, 14), new(2027, 1, 31)), Today));
        Assert.Equal(
            "Sweep: estimate none, no work before it. Expected 3 December.",
            Timeline.Detail("Sweep", null, new TimelinePlace(0, 0, 0, Today, null), Today));
        Assert.Equal(
            "Sweep: estimate 1 hour, 2.5 hours of work before it. 1 item before it has no estimate and takes no time on the timeline. Set the hours of work a day in the list's details to see the expected day.",
            Timeline.Detail("Sweep", 1, new TimelinePlace(2.5m, 3.5m, 1, null, null), Today));
        Assert.EndsWith(" Days worked: Mon is not a day of the week.", Timeline.Detail("Sweep", 1, new TimelinePlace(0, 1, 0, null, null), Today, "Days worked: Mon is not a day of the week"), StringComparison.Ordinal);
        Assert.Equal("Late on the timeline: due 3 December, expected 5 December: 2 days late.", Timeline.LateSaid(new TimelinePlace(0, 9, 0, Day(2), Today), Today));
    }

    [Fact]
    public void A_list_says_its_due_items_and_those_late_on_the_timeline_as_it_opens()
    {
        Assert.Equal("2 items are due", DueItems.Said(2));
        Assert.Equal("1 item is late on the timeline", DueItems.Said(0, 1));
        Assert.Equal("3 items are late on the timeline", DueItems.Said(0, 3));
        Assert.Equal("2 items are due, 1 more is late on the timeline", DueItems.Said(2, 1));
        Assert.Equal("1 item is due, 2 more are late on the timeline", DueItems.Said(1, 2));
    }
}
