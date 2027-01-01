using AxKit.Core.Contracts;

namespace AxKit.Tests;

/// <summary>
/// The kinds of alert of release 6 (<see cref="AlertTable"/>; docs/axKit/SPEC.md AX-11.19, AX-11.20): every kind once;
/// every question starts on a no but the grave alert, which its own gesture alone answers; a lasting yes to an AI's
/// tool takes that gesture too. Each rule is seen to fail on a planted row.
/// </summary>
[Trait("Holds", "answers")]
public sealed class AlertTableTests
{
    private static readonly AlertKind[] GraveKinds = [AlertKind.Confirm, AlertKind.Grave, AlertKind.EveryTime, AlertKind.TurnOnAsk];

    private static List<string> Problems(IReadOnlyList<AlertRow> rows)
    {
        var problems = new List<string>();
        if (!rows.Select(row => row.Id).SequenceEqual(Enum.GetValues<AlertKind>()))
        {
            problems.Add("the rows are not every kind once, in the order of AlertKind");
        }

        foreach (var row in rows)
        {
            if ((row.StartsOn == FirstAnswer.Allow) != (row.Gesture == Gesture.Grave))
            {
                problems.Add($"{row.Id} starts on a yes without the grave gesture, or takes it and starts on a no");
            }

            if ((row.Gesture == Gesture.Grave) != GraveKinds.Contains(row.Id))
            {
                problems.Add($"{row.Id} is grave and not of the closed list, or of the list and not grave");
            }

            if (row.Gesture == Gesture.Grave && row.WidestYes is WidestYes.Always or WidestYes.AsTheProgramOffers)
            {
                problems.Add($"{row.Id} is grave and offers a lasting yes");
            }

            if (row.Id is AlertKind.EveryTime or AlertKind.TurnOnAsk && row.WidestYes != WidestYes.Once)
            {
                problems.Add($"{row.Id} is asked every time and offers a yes that lasts");
            }

            if (row.Raises is { } raised && EventTable.Of(raised).Queue is not (InQueue.Waits or InQueue.WaitsIfItArrived))
            {
                problems.Add($"{row.Id} raises {raised}, which does not wait in the queue");
            }
        }

        return problems;
    }

    private static List<AlertRow> Planted(AlertKind id, Func<AlertRow, AlertRow> change) =>
        [.. AlertTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    [Fact]
    public void Every_row_holds_the_rules_of_the_table()
    {
        Assert.Equal(11, AlertTable.Rows.Count);
        Assert.Empty(Problems(AlertTable.Rows));
        Assert.All(Enum.GetValues<AlertKind>(), id => Assert.Equal(id, AlertTable.Of(id).Id));
    }

    [Fact]
    public void A_planted_row_breaks_each_rule()
    {
        Assert.NotEmpty(Problems([.. AlertTable.Rows, AlertTable.Of(AlertKind.Run)]));
        Assert.NotEmpty(Problems(Planted(AlertKind.Request, row => row with { StartsOn = FirstAnswer.Allow })));
        Assert.NotEmpty(Problems(Planted(AlertKind.Confirm, row => row with { Gesture = Gesture.TwoEnters, StartsOn = FirstAnswer.Refusal })));
        Assert.NotEmpty(Problems(Planted(AlertKind.EveryTime, row => row with { WidestYes = WidestYes.Always })));
        Assert.NotEmpty(Problems(Planted(AlertKind.TurnOnAsk, row => row with { WidestYes = WidestYes.Session })));
        Assert.NotEmpty(Problems(Planted(AlertKind.Command, row => row with { Raises = EventId.Done })));
    }

    [Fact]
    public void The_two_widest_yeses_take_the_grave_gesture()
    {
        Assert.Equal(GraveAnswer.Always, AlertTable.Of(AlertKind.AiTool).GraveAnswer);
        Assert.Equal(GraveAnswer.EveryLaterSend, AlertTable.Of(AlertKind.Request).GraveAnswer);
        Assert.Equal(2, AlertTable.Rows.Count(row => row.GraveAnswer != GraveAnswer.None));
    }

    /// <summary>What is not decided is exactly this; a cell leaves the list with the maintainer's yes, and none joins it unseen.</summary>
    [Fact]
    public void The_event_is_not_decided_for_these_kinds_alone()
    {
        Assert.Equal(
            [AlertKind.AiTool, AlertKind.ServerStart, AlertKind.Clipboard, AlertKind.Run, .. GraveKinds],
            AlertTable.Rows.Where(row => row.Raises is null).Select(row => row.Id));
    }
}
