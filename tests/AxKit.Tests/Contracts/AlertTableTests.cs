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
    private static readonly AlertKind[] GraveKinds = [AlertKind.Confirm, AlertKind.Grave, AlertKind.EveryTime];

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

            if (row.Id is AlertKind.EveryTime or AlertKind.Confirm && row.WidestYes != WidestYes.Once)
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
        Assert.NotEmpty(Problems(Planted(AlertKind.Confirm, row => row with { WidestYes = WidestYes.Session })));
        Assert.NotEmpty(Problems(Planted(AlertKind.Grave, row => row with { WidestYes = WidestYes.Always })));
        Assert.NotEmpty(Problems(Planted(AlertKind.TurnOnAsk, row => row with { StartsOn = FirstAnswer.Allow, Gesture = Gesture.Grave })));
        Assert.NotEmpty(Problems(Planted(AlertKind.Command, row => row with { Raises = EventId.Done })));
    }

    [Fact]
    public void These_five_ordinary_questions_have_answers_that_take_the_grave_gesture()
    {
        Assert.Equal(GraveAnswer.EveryLaterSend, AlertTable.Of(AlertKind.Request).GraveAnswer);
        Assert.Equal(
            [AlertKind.AiTool, AlertKind.ServerStart, AlertKind.OwnQuestion, AlertKind.Run],
            AlertTable.Rows.Where(row => row.GraveAnswer == GraveAnswer.Always).Select(row => row.Id));
        Assert.Equal(5, AlertTable.Rows.Count(row => row.GraveAnswer != GraveAnswer.None));
    }

    /// <summary>The maintainer, 2027-01-01: every yes to a text sent into the user's axAI or axTerminal that outlasts that one text.</summary>
    [Fact]
    public void A_text_sent_to_a_windows_program_is_let_through_longer_than_once_by_the_grave_gesture_alone()
    {
        RequestAnswer[] wider = [RequestAnswer.AllowForTheSession, RequestAnswer.AllowForATime];
        Assert.Equal([PermissionId.Run], PermissionTable.Rows.Where(row => row.Asks.Contains(Act.SendTextToTheWindowsProgram)).Select(row => row.Id));
        Assert.Equal(wider, GraveOnes(AlertTable.Rows, PermissionId.Run, Act.SendTextToTheWindowsProgram));

        // The start of a program, asked under the same row, stays ordinary.
        Assert.Empty(GraveOnes(AlertTable.Rows, PermissionId.Run, Act.StartAProgram));
        Assert.Empty(GraveOnes(Planted(AlertKind.Request, row => row with { GraveAnswer = GraveAnswer.None }), PermissionId.Run, Act.SendTextToTheWindowsProgram));
    }

    /// <summary>
    /// "Always" takes the grave gesture wherever a request offers it (the maintainer, 2026-12-31 and 2027-01-01): for a tool of an AI,
    /// axAI's own yes among them, for one exact command line of a workflow, and for the exact line that starts an MCP
    /// server. No ordinary press gives a lasting yes at all.
    /// </summary>
    [Fact]
    public void No_ordinary_press_gives_a_lasting_yes_at_all()
    {
        Assert.Empty(OrdinaryAlways(AlertTable.Rows));
        Assert.Equal([RequestAnswer.AllowAlways], GraveOnes(AlertTable.Rows, PermissionId.ServerStart, Act.StartAServer));
        Assert.Equal([RequestAnswer.AllowAlways], GraveOnes(AlertTable.Rows, PermissionId.AiOwnTool, Act.UseItsProgramsTool));
        Assert.Equal([RequestAnswer.AllowAlways], GraveOnes(AlertTable.Rows, PermissionId.FlowCommand, Act.RunALineThatNeverChanges));

        Assert.Equal([PermissionId.ServerStart], OrdinaryAlways(Planted(AlertKind.ServerStart, row => row with { GraveAnswer = GraveAnswer.None })));
        Assert.Contains(PermissionId.AiOwnTool, OrdinaryAlways(Planted(AlertKind.OwnQuestion, row => row with { GraveAnswer = GraveAnswer.None })));
        Assert.Contains(PermissionId.FlowCommand, OrdinaryAlways(Planted(AlertKind.Run, row => row with { GraveAnswer = GraveAnswer.None })));
    }

    /// <summary>The answers of a permission's question that the grave gesture alone gives, under the alerts it is asked with.</summary>
    private static List<RequestAnswer> GraveOnes(IReadOnlyList<AlertRow> alerts, PermissionId id, Act act) =>
        [.. PermissionTable.AnswersTo(PermissionTable.Of(id), act).Where(answer =>
            PermissionTable.Of(id).Alerts.All(kind => AlertTable.IsGrave(alerts.Single(alert => alert.Id == kind), act, answer)))];

    private static List<PermissionId> OrdinaryAlways(IReadOnlyList<AlertRow> alerts) =>
        [.. PermissionTable.Rows.Where(row => row.Asks.Any(act => PermissionTable.AnswersTo(row, act).Contains(RequestAnswer.AllowAlways)
            && !GraveOnes(alerts, row.Id, act).Contains(RequestAnswer.AllowAlways))).Select(row => row.Id)];

    /// <summary>The answers of a question are made from its permission (<see cref="PermissionTable.AnswersTo"/>), and never wider than its kind.</summary>
    [Fact]
    public void No_permission_is_asked_with_a_wider_yes_than_its_alert_has()
    {
        Assert.Empty(Wider(PermissionTable.Rows));

        Assert.Equal([PermissionId.Read], Wider([PermissionTable.Of(PermissionId.Read) with { Answer = [YesLasts.Once, YesLasts.UntilTakenBack] }]));
        Assert.Equal([PermissionId.Report], Wider([PermissionTable.Of(PermissionId.Report) with { Alerts = [AlertKind.Clipboard], EachTime = [], Answer = [YesLasts.Once, YesLasts.Time] }]));
    }

    /// <summary>
    /// The maintainer, 2027-01-01: where a grave alert gives a yes for the session it gives the usual times too, read on
    /// every row that is asked with such a kind; every other grave alert gives allow once alone.
    /// </summary>
    [Fact]
    public void A_grave_alert_with_a_yes_for_the_session_has_the_usual_times_too()
    {
        Assert.Equal([AlertKind.Grave], AlertTable.Rows.Where(row => row.Gesture == Gesture.Grave && row.WidestYes == WidestYes.Session).Select(row => row.Id));
        Assert.Empty(NotTheGraveAnswers(PermissionTable.Rows));

        // No permission is asked with it for the session today: axHelp's, were it grave again, has to have all five answers.
        Assert.Empty(GraveForTheSession(PermissionTable.Rows));
        var help = PermissionTable.Of(PermissionId.HelpAsksForAsk) with { Alerts = [AlertKind.Grave] };
        Assert.Empty(NotTheGraveAnswers([help]));
        Assert.Single(NotTheGraveAnswers([help with { Answer = [YesLasts.Once, YesLasts.Session] }]));
        Assert.Single(NotTheGraveAnswers([help with { EachTime = help.Asks }]));
        Assert.Single(NotTheGraveAnswers([PermissionTable.Of(PermissionId.FlowEndsReader) with { EachTime = [], Answer = help.Answer }]));
    }

    private static IEnumerable<PermissionRow> GraveForTheSession(IEnumerable<PermissionRow> rows) =>
        rows.Where(row => row.Alerts.Any(kind => AlertTable.Of(kind) is { Gesture: Gesture.Grave, WidestYes: WidestYes.Session }));

    /// <summary>The rows asked with a grave alert whose answers are not those its kind gives.</summary>
    private static List<PermissionId> NotTheGraveAnswers(IReadOnlyList<PermissionRow> rows)
    {
        RequestAnswer[] once = [RequestAnswer.DenyOnce, RequestAnswer.DenyForTheSession, RequestAnswer.AllowOnce];
        var forTheSession = GraveForTheSession(rows).ToList();
        return
        [
            .. rows.Where(row => row.Alerts.Any(kind => AlertTable.Of(kind).Gesture == Gesture.Grave) && row.Asks.Any(act =>
                !PermissionTable.AnswersTo(row, act).SequenceEqual(
                    forTheSession.Contains(row) ? [.. once, RequestAnswer.AllowForTheSession, RequestAnswer.AllowForATime] : once)))
                .Select(row => row.Id),
        ];
    }

    private static List<PermissionId> Wider(IEnumerable<PermissionRow> rows) =>
        [.. rows.Where(row => row.Alerts.Any(kind => AlertTable.Of(kind).WidestYes is var widest && row.Asks.Any(act =>
            PermissionTable.AnswersTo(row, act).Any(answer => answer switch
            {
                RequestAnswer.AllowForTheSession or RequestAnswer.AllowForATime => widest == WidestYes.Once,
                RequestAnswer.AllowAlways => widest is WidestYes.Once or WidestYes.Session,
                _ => false,
            })))).Select(row => row.Id)];

    /// <summary>What is not decided is exactly this; a cell leaves the list with the maintainer's yes, and none joins it unseen.</summary>
    [Fact]
    public void The_event_is_not_decided_for_these_kinds_alone()
    {
        Assert.Equal(
            [AlertKind.AiTool, AlertKind.ServerStart, AlertKind.Clipboard, AlertKind.Run, .. GraveKinds, AlertKind.TurnOnAsk],
            AlertTable.Rows.Where(row => row.Raises is null).Select(row => row.Id));
    }
}
