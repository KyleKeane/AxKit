using System.Globalization;
using System.Text.Json.Nodes;
using AxKit.Core;

namespace AxTask.Core;

/// <summary>One item as the timeline takes it: its estimate in hours of work (null when it has none) and its target date (null for none).</summary>
public sealed record TimelineItem(decimal? Estimate, DateOnly? Due);

/// <summary>
/// Where one item stands on the timeline: the hours of work of the items before it (<see cref="Before"/>) and with its
/// own (<see cref="Through"/>), how many of the items before it have no estimate and so take no time on it, the day it
/// is expected to be finished (null when the list gives no hours of work a day, or the days given run out first) and its
/// target date.
/// </summary>
public sealed record TimelinePlace(decimal Before, decimal Through, int WithoutEstimateBefore, DateOnly? Expected, DateOnly? Due)
{
    /// <summary>The days from the expected day to the date: above 0 to spare, 0 on the day, below 0 late; null without either.</summary>
    public int? DaysToSpare => Expected is { } expected && Due is { } due ? due.DayNumber - expected.DayNumber : null;

    /// <summary>Late on the timeline: expected after its date.</summary>
    public bool Late => DaysToSpare is < 0;
}

/// <summary>One open item of a list at its place in the order of work: its place among the items given, and where it stands.</summary>
public sealed record TimelineEntry(int Item, TimelinePlace Place);

/// <summary>
/// A list's two settings of the timeline, as its details in list.json hold them (SPEC.md TK-4.13): the hours of work a
/// day, null while none is written, and the days of the week that are worked, every day while none is written.
/// <see cref="Problem"/> says what of them does not read; a timeline with a problem has no days.
/// </summary>
public sealed record TimelineSettings(decimal? HoursADay, IReadOnlyList<DayOfWeek> DaysWorked, string? Problem);

/// <summary>
/// The timeline of a list (docs/axTask/SPEC.md TK-4.13; the maintainer, 2026-12-03: "start adding time estimates to the
/// items in the queue so we can have a sense of when things might push any deadlines past due", and "mapping this onto
/// a timeline should make it very easy computationally to know if there are any deadlines that are likely to be
/// missed"). The open items in the order of work (their Priority, then the list's own order) are laid end to end from
/// today, each taking its Estimate in hours, each day holding the hours of work it has. An item with a date is late on
/// the timeline when the day it is expected to be finished is after its date. Nothing else is compared: no margin, no
/// weight, no threshold. Nothing is estimated here: an estimate is a person's.
/// <para>
/// <see cref="Lay"/> takes the hours of work there are on each day as a plain sequence, from today on; the list's two
/// settings make that sequence (<see cref="HoursOfDays"/>), and a calendar's free time of each day may one day stand in
/// their place without a change here. tools\item.ps1 lays the priorities list's items by the same rules, in its own
/// words; ItemScriptTests holds the two to one result.
/// </para>
/// </summary>
public static class Timeline
{
    /// <summary>The field of an item's estimate, a number of hours of work.</summary>
    public const string EstimateField = "Estimate";

    /// <summary>The list's detail of the hours of work a day (list.json, "details").</summary>
    public const string HoursADayDetail = "hours a day";

    /// <summary>The list's detail of the days of the week that are worked.</summary>
    public const string DaysWorkedDetail = "days worked";

    /// <summary>The hours of work a day as the list's details show it: a field name that says what to type.</summary>
    public const string HoursADayTitle = "Hours of work a day, for the timeline";

    /// <summary>The days worked as the list's details show it.</summary>
    public const string DaysWorkedTitle = "Days worked";

    /// <summary>What a list without the hours of work a day says where it would say the expected day.</summary>
    public const string SetTheHours = "Set the hours of work a day in the list's details to see the expected day";

    /// <summary>The days of the week in the order they are written, Monday first.</summary>
    public static readonly IReadOnlyList<DayOfWeek> Week =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    /// <summary>
    /// The items laid end to end from <paramref name="today"/>, in the order given (the order of work): each takes its
    /// estimate, one without takes none and is counted for those after it. With <paramref name="hoursOfDays"/>, the
    /// hours of work of each day from today on, an item is expected on the first day by whose end the hours through it
    /// are worked (today when they are none); without, there are the sums and no days. A finite sequence that ends
    /// before an item's hours are worked leaves its day and every later one null, and so does the calendar's last day;
    /// the sequence is read once, as far as the last item needs, so an endless one with hours in it ends.
    /// </summary>
    public static IReadOnlyList<TimelinePlace> Lay(IReadOnlyList<TimelineItem> items, DateOnly today, IEnumerable<decimal>? hoursOfDays)
    {
        var places = new List<TimelinePlace>(items.Count);
        using var days = hoursOfDays?.GetEnumerator();
        var total = 0m;
        var without = 0;
        var worked = 0m;
        var day = today.AddDays(-1);
        var started = false;
        var ended = false;
        foreach (var item in items)
        {
            var before = total;
            var withoutBefore = without;
            if (item.Estimate is { } estimate)
            {
                total += estimate;
            }
            else
            {
                without++;
            }

            DateOnly? expected = null;
            if (days is not null)
            {
                while (!ended && (!started || worked < total))
                {
                    // The calendar's last day ends the days as a sequence that ends does: an estimate of more hours than
                    // fit before it has no day, and never throws.
                    if (day == DateOnly.MaxValue || !days.MoveNext())
                    {
                        ended = true;
                        break;
                    }

                    day = day.AddDays(1);
                    worked += days.Current;
                    started = true;
                }

                expected = started && worked >= total ? day : null;
            }

            places.Add(new TimelinePlace(before, total, withoutBefore, expected, item.Due));
        }

        return places;
    }

    /// <summary>
    /// The hours of work of each day from today on, made from the list's two settings: the hours a day on a day worked,
    /// none on another, without end. Null when the hours a day are not written, or the settings do not read: then
    /// there are no days.
    /// </summary>
    public static IEnumerable<decimal>? HoursOfDays(TimelineSettings settings, DateOnly today) =>
        settings is { HoursADay: { } hours, Problem: null } && hours > 0 && settings.DaysWorked.Count > 0 ? Endless(hours, settings.DaysWorked, today) : null;

    private static IEnumerable<decimal> Endless(decimal hours, IReadOnlyList<DayOfWeek> worked, DateOnly today)
    {
        for (var day = today; ; day = day.AddDays(1))
        {
            yield return worked.Contains(day.DayOfWeek) ? hours : 0m;
        }
    }

    /// <summary>
    /// The places of items in the order of work: by their Priority, the first option first (<paramref name="ranks"/>,
    /// each item's place among its choice's options), those without one after, each group in the order given (the
    /// list's own order).
    /// </summary>
    public static IReadOnlyList<int> OrderOfWork(IReadOnlyList<int?> ranks) =>
        [.. Enumerable.Range(0, ranks.Count).OrderBy(place => ranks[place] ?? int.MaxValue)];

    /// <summary>An item's place among the options of its Priority choice, case aside; null without the choice or a value among its options.</summary>
    public static int? PriorityRank(ItemDocument item)
    {
        var index = item.IndexOf(TitleWords.PriorityField);
        if (index < 0 || item.Fields[index] is not { Type: FieldTypes.Choice } field)
        {
            return null;
        }

        var now = FieldTypes.TextOf(field.Value);
        var at = field.Options.ToList().FindIndex(option => option.Equals(now, StringComparison.OrdinalIgnoreCase));
        return at < 0 ? null : at;
    }

    /// <summary>An item's Estimate: a number of hours, 0 or more, written as a number or as a text; null for none and for anything else, which counts as no estimate.</summary>
    public static decimal? EstimateOf(ItemDocument item)
    {
        var index = item.IndexOf(EstimateField);
        return index < 0 ? null : ReadHours(item.Fields[index].Value) is { } hours && hours >= 0 ? hours : null;
    }

    /// <summary>Whether a list's items have an Estimate, a number field: such a list has a timeline.</summary>
    public static bool HasEstimate(IReadOnlyList<ItemField> fields) =>
        fields.Any(field => field.Title.Equals(EstimateField, StringComparison.OrdinalIgnoreCase) && field.Type == FieldTypes.Number);

    /// <summary>
    /// The open items of a list, given in the list's own order, at their places in the order of work and laid on the
    /// timeline of its settings. A done task is not on it; a plain item, without Done, is open.
    /// </summary>
    public static IReadOnlyList<TimelineEntry> Of(IReadOnlyList<ItemDocument> items, TimelineSettings settings, DateOnly today)
    {
        var open = Enumerable.Range(0, items.Count).Where(place => !TaskRules.IsDone(items[place])).ToList();
        var order = OrderOfWork([.. open.Select(place => PriorityRank(items[place]))]).Select(at => open[at]).ToList();
        var places = Lay([.. order.Select(place => new TimelineItem(EstimateOf(items[place]), TaskRules.Due(items[place])))], today, HoursOfDays(settings, today));
        return [.. order.Select((place, at) => new TimelineEntry(place, places[at]))];
    }

    // ---- the list's two settings ----

    /// <summary>The settings as a list's configuration holds them; a list without them has no hours a day and works every day.</summary>
    public static TimelineSettings SettingsOf(ListConfig? config)
    {
        var hoursValue = DetailValue(config, HoursADayDetail);
        var daysText = FieldTypes.PlainText(DetailValue(config, DaysWorkedDetail));
        var hoursRefused = HoursRefusal(hoursValue);
        var (days, daysRefused) = ParseDays(daysText);
        var problem = hoursRefused ?? daysRefused;
        return new TimelineSettings(hoursRefused is null ? ReadHours(hoursValue) : null, days, problem);
    }

    /// <summary>Why a value is no number of hours of work a day, above 0 and at most the 24 a day has; null when it is one, or empty.</summary>
    public static string? HoursRefusal(JsonNode? value)
    {
        var text = FieldTypes.PlainText(value).Trim();
        if (text.Length == 0)
        {
            return null;
        }

        return ReadHours(value) is { } hours && hours > 0 && hours <= 24
            ? null
            : $"{HoursADayTitle}: {text} is not a number of hours above 0 and at most 24. Type the hours, such as 6 or 2.5, or empty for none";
    }

    /// <summary>
    /// The days a text names, with commas between them, case aside, in the week's order; every day for an empty text.
    /// The refusal names the first word that is no day of the week.
    /// </summary>
    public static (IReadOnlyList<DayOfWeek> Days, string? Refused) ParseDays(string text)
    {
        if (text.Trim().Length == 0)
        {
            return (Week, null);
        }

        var named = new HashSet<DayOfWeek>();
        foreach (var part in text.Split(','))
        {
            var word = part.Trim();
            var day = Week.Where(one => one.ToString().Equals(word, StringComparison.OrdinalIgnoreCase)).Select(one => (DayOfWeek?)one).FirstOrDefault();
            if (day is null)
            {
                return (Week, $"{DaysWorkedTitle}: {(word.Length == 0 ? "an empty name" : word)} is not a day of the week. Write the days with commas between them, such as Monday, Tuesday, Wednesday, or empty for every day");
            }

            named.Add(day.Value);
        }

        return ([.. Week.Where(named.Contains)], null);
    }

    /// <summary>Whether a detail of the list is one of the timeline's two settings, by its name in the file, case aside.</summary>
    public static bool IsSetting(string detail) =>
        detail.Equals(HoursADayDetail, StringComparison.OrdinalIgnoreCase) || detail.Equals(DaysWorkedDetail, StringComparison.OrdinalIgnoreCase);

    /// <summary>The name in the file of a setting shown under <paramref name="title"/> in the list's details; null for any other title.</summary>
    public static string? DetailOfTitle(string title) =>
        title.Equals(HoursADayTitle, StringComparison.OrdinalIgnoreCase) ? HoursADayDetail
        : title.Equals(DaysWorkedTitle, StringComparison.OrdinalIgnoreCase) ? DaysWorkedDetail
        : null;

    /// <summary>
    /// A setting's value as it is written into the list's details from what was typed under its title: the hours as
    /// typed, the days in the week's order (every day for none); or the refusal's sentence.
    /// </summary>
    public static (JsonNode? Value, string? Refused) SettingValue(string detail, JsonNode? typed)
    {
        if (detail.Equals(HoursADayDetail, StringComparison.OrdinalIgnoreCase))
        {
            return HoursRefusal(typed) is { } refused ? (null, refused) : (typed?.DeepClone(), null);
        }

        var (days, why) = ParseDays(FieldTypes.PlainText(typed));
        return why is null ? (JsonValue.Create(DaysText(days)), null) : (null, why);
    }

    /// <summary>The days as the list's details write them: "Monday, Tuesday, Wednesday".</summary>
    public static string DaysText(IReadOnlyList<DayOfWeek> days) => string.Join(", ", days);

    /// <summary>A detail's value by its name, case aside; null when the list has none.</summary>
    private static JsonNode? DetailValue(ListConfig? config, string name) =>
        config?.Details.FirstOrDefault(pair => pair.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    /// <summary>A number of hours as a value holds it, a number or a text; null for anything else.</summary>
    private static decimal? ReadHours(JsonNode? value) =>
        decimal.TryParse(FieldTypes.PlainText(value).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var hours) ? hours : null;

    // ---- the words ----

    /// <summary>"3 hours", "1 hour", "2.5 hours".</summary>
    public static string HoursSaid(decimal hours) =>
        hours == 1 ? "1 hour" : hours.ToString("0.############################", CultureInfo.InvariantCulture) + " hours";

    /// <summary>"17 days to spare", "1 day to spare", "no day to spare", "1 day late", "9 days late".</summary>
    public static string SpareSaid(int days) => days switch
    {
        0 => "no day to spare",
        1 => "1 day to spare",
        -1 => "1 day late",
        > 0 => $"{days} days to spare",
        _ => $"{-days} days late",
    };

    /// <summary>The sentence of a dated item on the timeline, its dates in the given words: "due 31 January 2027, expected 14 January 2027: 17 days to spare".</summary>
    public static string DueSentence(DateOnly due, DateOnly expected, Func<DateOnly, string> said) =>
        $"due {said(due)}, expected {said(expected)}: {SpareSaid(due.DayNumber - expected.DayNumber)}";

    /// <summary>
    /// The end of an item's line in the navigator: in the order of work, the day it is expected, ", expected 14 January";
    /// in any order, ", late on the timeline" when it is; empty for an item that is not on the timeline.
    /// </summary>
    public static string LineEnd(TimelinePlace? place, bool inOrderOfWork, DateOnly today)
    {
        if (place is null)
        {
            return string.Empty;
        }

        var end = inOrderOfWork && place.Expected is { } expected ? ", expected " + FieldTypes.ShortDate(expected, today) : string.Empty;
        return place.Late ? end + ", late on the timeline" : end;
    }

    /// <summary>
    /// What F8, read with details, says of an item on the timeline: its estimate, the work before it, the items before
    /// it without an estimate when there are any, and the day it is expected with its date's sentence, or, without a
    /// day, <paramref name="withoutDays"/> (what to set to see it, or why the settings do not read): "Fix the tap:
    /// estimate 3 hours, 12 hours of work before it. Due 31 January 2027, expected 14 January 2027: 17 days to spare."
    /// </summary>
    public static string Detail(string name, decimal? estimate, TimelinePlace place, DateOnly today, string withoutDays = SetTheHours)
    {
        string Said(DateOnly date) => FieldTypes.ShortDate(date, today);
        var before = place.Before == 0 ? "no work before it" : $"{HoursSaid(place.Before)} of work before it";
        var text = $"{name}: estimate {(estimate is { } hours ? HoursSaid(hours) : "none")}, {before}.";
        if (place.WithoutEstimateBefore > 0)
        {
            text += place.WithoutEstimateBefore == 1
                ? " 1 item before it has no estimate and takes no time on the timeline."
                : $" {place.WithoutEstimateBefore} items before it have no estimate and take no time on the timeline.";
        }

        if (place.Expected is not { } expected)
        {
            return text + " " + withoutDays + ".";
        }

        return text + " " + (place.Due is { } due ? Capitalized(DueSentence(due, expected, Said)) : "Expected " + Said(expected)) + ".";
    }

    /// <summary>What a review question says first of an item late on the timeline: "Late on the timeline: due 31 January 2027, expected 9 February 2027: 9 days late."</summary>
    public static string LateSaid(TimelinePlace place, DateOnly today) =>
        place is { Due: { } due, Expected: { } expected } ? $"Late on the timeline: {DueSentence(due, expected, date => FieldTypes.ShortDate(date, today))}." : string.Empty;

    private static string Capitalized(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
