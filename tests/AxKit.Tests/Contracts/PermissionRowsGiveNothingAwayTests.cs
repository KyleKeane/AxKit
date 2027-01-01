using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// The table of the permissions: every approved one once, each with who asks, what is asked, how long it may stand, how
/// long an answer lasts and what is never given; nothing starts open; no row gives an act that is the user's hands'
/// alone but those the maintainer named. Each reading is tried on planted rows as well.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class PermissionRowsGiveNothingAwayTests
{
    /// <summary>The ids of the approved table, p.axhelp-set in its two parts and p.flow-own in its three, with p.flow-late-target of SPEC AX-11.27.</summary>
    private const string Approved =
        "p.hands p.never p.off p.read p.edit p.save p.focus p.send p.run p.setting p.grave p.clip p.report "
        + "p.tools-ai p.server-tool p.util p.ai-flow p.ai-write p.ai-off p.whelp p.axhelp-ask p.axhelp-pre p.axhelp-db "
        + "p.axhelp-set p.axhelp-start p.axhelp-ai p.axhelp-flow p.flow-own p.flow-own-locked p.flow-own-ai p.flow-open p.flow-end "
        + "p.flow-late-target p.flow-cmd p.flow-clip p.flow-secret p.draft p.built-in-run p.program-flow p.server-start p.server-ask";

    /// <summary>
    /// What is the user's hands' alone: what no program does, everything at once, what reaches past a window's
    /// permissions, and the acts that are one of these under another name (axAI and axWorkflow are protected apps, and a
    /// database holds secrets).
    /// </summary>
    private static readonly Act[] Guarded =
    [
        .. PermissionTable.NoProgramDoes,
        Act.Anything,
        Act.AskThatAskBeTurnedOn, Act.AnswerACommandAhead, Act.ReadAnUnlockedDatabase, Act.PutARequestToAxAi, Act.TakeTheAnswerBack, Act.RunAWorkflow,
        Act.ReachAWindowInUse, Act.EndTheScreenReaderOrAxKit, Act.ChangeStartWithWindows, Act.ChangeWhatRunsLater, Act.ChangeAKeptCommandLine,
        Act.ChangeAnAccessSetting, Act.ReadAnAccessSetting, Act.ReadATypedCommandLine,
        Act.WriteUnderTheUsersEdit, Act.ComposeWhereEnterSends, Act.PasteAPrivateClip, Act.GoPastAWindowsPermissions, Act.SendKeysToTheUsersWindow,
        Act.TouchAnythingOutside, Act.ReadAWorkflowsSteps, Act.ChangeAWorkflow, Act.ChangeADatabase, Act.RunTheUsersOwnWorkflow, Act.RunWithTheNetworkOff,
    ];

    /// <summary>The exceptions, each row with its one act, at the maintainer's word.</summary>
    private static readonly (PermissionId Row, Act Act)[] Exceptions =
    [
        // Ask turned on lets a request in, and every other row still decides it (2026-12-24).
        (PermissionId.AskOff, Act.Anything),

        // Each asked with the grave gesture, every time (2026-12-24; a kept command line 2026-12-25).
        (PermissionId.Grave, Act.ChangeWhatRunsLater),
        (PermissionId.Grave, Act.ChangeAKeptCommandLine),

        // An AI of axAI runs a workflow offered to AI, by name (2026-12-31).
        (PermissionId.AiFlow, Act.RunAWorkflow),

        // A proved axHelp, asked about a window whose Ask is off, asks to be let in, each time by the grave alert (2027-01-01).
        (PermissionId.HelpAsksForAsk, Act.AskThatAskBeTurnedOn),

        // A proved axHelp answers the question a command itself raises (2026-12-25).
        (PermissionId.HelpAnswersAhead, Act.AnswerACommandAhead),

        // It reads an unlocked database after the master password typed in it (2026-12-25).
        (PermissionId.HelpReadsDatabase, Act.ReadAnUnlockedDatabase),

        // It asks for the change of Start with Windows, answered with the master password (2026-12-25).
        (PermissionId.HelpStartWithWindows, Act.ChangeStartWithWindows),

        // It puts a request into axAI, one way (2026-12-31).
        (PermissionId.HelpToAi, Act.PutARequestToAxAi),

        // It runs a workflow offered to it, by name (2026-12-31).
        (PermissionId.HelpFlow, Act.RunAWorkflow),

        // A locked workflow, asked every time (2026-12-24 and 2026-12-31).
        (PermissionId.FlowEndsReader, Act.EndTheScreenReaderOrAxKit),

        // Another program runs a built-in workflow that is offered (2026-12-31).
        (PermissionId.ProgramFlow, Act.RunAWorkflow),
    ];

    /// <summary>What goes on the user's own act of that moment.</summary>
    private static readonly PermissionId[] OnTheUsersAct =
        [PermissionId.HelpAnswersAhead, PermissionId.HelpToAi, PermissionId.FlowClipboard, PermissionId.BuiltInRun];

    /// <summary>The lengths an unlocked workflow may have.</summary>
    private static readonly YesLasts[] ItsRunAtMost = [YesLasts.Once, YesLasts.Run];

    [Fact]
    public void Every_approved_permission_has_one_row()
    {
        Assert.Equal(Enum.GetValues<PermissionId>(), PermissionTable.Rows.Select(row => row.Id));
        Assert.Equal(Approved.Split(' '), PermissionTable.Rows.Select(row => row.Name));
        Assert.Equal(41, PermissionTable.Rows.Select(row => row.Name).Distinct().Count());
    }

    [Fact]
    public void Every_row_says_who_asks_what_how_long_and_what_is_never_given()
    {
        Assert.Empty(Problems(PermissionTable.Rows));

        Assert.Single(Problems([Row(PermissionId.Read) with { Askers = [] }]));
        Assert.Single(Problems([Row(PermissionId.Read) with { Asks = [] }]));
        Assert.Single(Problems([Row(PermissionId.Read) with { Answer = [] }]));
        Assert.Single(Problems([Row(PermissionId.Read) with { Refused = null }]));
        Assert.Single(Problems([Row(PermissionId.Read) with { Alerts = [] }]));
        Assert.Single(Problems([Row(PermissionId.HelpStartWithWindows) with { Alerts = [AlertKind.Request] }]));
        Assert.Single(Problems([Row(PermissionId.HelpStartWithWindows) with { MasterPassword = false }]));
        Assert.Single(Problems([Row(PermissionId.HelpAsksForAsk) with { Alerts = [] }]));
        Assert.Single(Problems([Row(PermissionId.Clipboard) with { Answer = [YesLasts.Session] }]));
        Assert.Single(Problems([Row(PermissionId.Grave) with { EachTime = [Act.ReadTheWindow] }]));
        Assert.Single(Problems([Row(PermissionId.WindowHelp) with { Stands = [YesLasts.Session] }]));
        Assert.Single(Problems([Row(PermissionId.Draft) with { Answer = [YesLasts.App] }]));
    }

    [Fact]
    public void Nothing_but_the_users_hands_is_given_at_first()
    {
        Assert.Equal([PermissionId.Hands], At(PermissionTable.Rows, AtFirst.Given));
        Assert.Equal(OnTheUsersAct, At(PermissionTable.Rows, AtFirst.ByTheUsersAct));
        Assert.Equal(AtFirst.Closed, Row(PermissionId.AskOff).AtFirst);

        Assert.Equal([PermissionId.Hands, PermissionId.Read], At(Planted(PermissionId.Read, row => row with { AtFirst = AtFirst.Given }), AtFirst.Given));
    }

    [Fact]
    public void Nothing_that_is_the_users_hands_alone_is_given_but_by_the_exceptions_named()
    {
        Assert.Equal(Exceptions, GivenAway(PermissionTable.Rows));

        foreach (var act in Guarded)
        {
            Assert.Contains((PermissionId.Read, act), GivenAway(Planted(PermissionId.Read, row => row with { Asks = [act] })));
        }

        Assert.Contains((PermissionId.FlowSecret, Act.ReadASecret), GivenAway(Planted(PermissionId.FlowSecret, row => row with { AtFirst = AtFirst.Asks })));
        Assert.Contains((PermissionId.ServerAsks, Act.Anything), GivenAway(Planted(PermissionId.ServerAsks, row => row with { Stands = [YesLasts.Session] })));
        Assert.Contains(
            (PermissionId.FlowOpenWindows, Act.AskThatAskBeTurnedOn),
            GivenAway(Planted(PermissionId.FlowOpenWindows, row => row with { Asks = [Act.AskThatAskBeTurnedOn] })));
    }

    /// <summary>The strictest form the table has for something that can be allowed at all.</summary>
    [Fact]
    public void AxHelp_is_let_into_a_closed_window_by_the_grave_alert_alone_and_for_one_request()
    {
        var row = Row(PermissionId.HelpAsksForAsk);
        Assert.True(OnceByTheGraveAlert(row));
        Assert.Equal([PermissionId.HelpAsksForAsk], PermissionTable.Rows.Where(one => one.Asks.Contains(Act.AskThatAskBeTurnedOn)).Select(one => one.Id));

        PermissionRow[] looser =
        [
            row with { Askers = [Asker.Help, Asker.Program] },
            row with { Askers = [Asker.Help, Asker.LockedWorkflow] },
            row with { Asks = [Act.AskThatAskBeTurnedOn, Act.ReadTheWindow] },
            row with { AtFirst = AtFirst.Asks },
            row with { AtFirst = AtFirst.ByTheUsersAct },
            row with { AtFirst = AtFirst.Given },
            row with { Stands = [YesLasts.Session] },
            row with { Box = new(WindowPermission.Ask, [Act.AskThatAskBeTurnedOn], [YesLasts.Session]) },
            row with { Answer = [YesLasts.Once, YesLasts.Session] },
            row with { EachTime = [] },
            row with { Alerts = [AlertKind.Request] },
            row with { Never = [Act.ChangeAPermission] },
            row with { Never = [.. row.Never.Where(act => act != Act.ReachAWindowInUse)] },
            row with { Refused = Refusal.UsersHandsAlone },
        ];
        Assert.All(looser, one => Assert.False(OnceByTheGraveAlert(one)));

        // With everything on it is still asked.
        var everythingOn = new PermissionNow(Stands: true, Box: true, UsersAct: true, Level: AiLevel.Allowed);
        Assert.Equal(Verdict.Asked, PermissionTable.Read(row, Act.AskThatAskBeTurnedOn, everythingOn));

        // And without the user's act, that they asked axHelp about the window, it is refused whatever else is on.
        Assert.Equal(Verdict.Refused, PermissionTable.Read(row, Act.AskThatAskBeTurnedOn, everythingOn with { UsersAct = false }));
        Assert.Equal(Verdict.Asked, PermissionTable.Read(row with { AtFirst = AtFirst.Asks }, Act.AskThatAskBeTurnedOn, everythingOn with { UsersAct = false }));
    }

    /// <summary>Not decided: which rows judge the request the yes lets in. Until then none goes: of a window's own rows Ask alone names axHelp, and it is off.</summary>
    [Fact]
    public void What_judges_the_request_axHelp_is_let_in_with_is_not_decided()
    {
        Assert.Equal([PermissionId.HelpAsksForAsk], PermissionTable.Rows.Where(row => row.LetsIn == LetsIn.NotDecided).Select(row => row.Id));
        Assert.Equal([PermissionId.AskOff], PermissionTable.Rows.Where(row => row.LetsIn == LetsIn.ByTheAskersRows).Select(row => row.Id));
        Assert.Equal([PermissionId.AskOff], PermissionTable.Rows.Where(row => row.Window is not null && row.Askers.Contains(Asker.Help)).Select(row => row.Id));
    }

    [Fact]
    public void An_unlocked_workflow_has_no_yes_longer_than_its_run()
    {
        Assert.Empty(LongerThanItsRun(PermissionTable.Rows));

        Assert.Single(LongerThanItsRun([Row(PermissionId.FlowOwnWindows) with { Answer = [YesLasts.Run, YesLasts.Session] }]));
        Assert.Single(LongerThanItsRun([Row(PermissionId.FlowOwnWindows) with { Stands = [YesLasts.Time] }]));
        Assert.Single(LongerThanItsRun([Row(PermissionId.FlowOwnWindowsLocked) with { Askers = [Asker.LockedWorkflow, Asker.OwnWorkflow] }]));

        // It acts in none of the user's windows.
        Assert.Contains(Act.ActInTheUsersWindow, Row(PermissionId.FlowOwnWindows).Never);
        Assert.DoesNotContain(PermissionTable.Rows, row => row.Askers.Contains(Asker.OwnWorkflow) && row.Asks.Contains(Act.ActInTheUsersWindow));
    }

    /// <summary>SPEC AX-11.27: these ask at every run, though the workflow is locked.</summary>
    [Fact]
    public void A_locked_workflow_is_asked_every_time_for_the_screen_reader_and_for_a_target_known_only_at_the_run()
    {
        foreach (var row in new[] { Row(PermissionId.FlowEndsReader), Row(PermissionId.FlowLateTarget) })
        {
            Assert.Equal([YesLasts.Once], row.Answer);
            Assert.Empty(row.Stands);
            Assert.Equal(row.Asks, row.EachTime);
            Assert.Equal([AlertKind.EveryTime], row.Alerts);
        }
    }

    [Fact]
    public void Each_of_the_seven_permissions_of_a_window_has_one_row()
    {
        Assert.Equal(Enum.GetValues<WindowPermission>(), PermissionTable.Rows.Where(row => row.Window is not null).Select(row => row.Window!.Value));
    }

    /// <summary>All of axKit for what stays in the window and does not move the user; Run commands for the session or less, never written down.</summary>
    [Fact]
    public void A_permission_stands_as_wide_as_the_maintainer_allowed_it()
    {
        Assert.Equal(
            [PermissionId.AskOff, PermissionId.Read, PermissionId.Edit],
            PermissionTable.Rows.Where(row => row.Stands.Contains(YesLasts.AllOfAxKit)).Select(row => row.Id));
        Assert.DoesNotContain(Row(PermissionId.Run).Stands.Concat(Row(PermissionId.Run).Answer), length => PermissionTable.Of(length).Kept);

        // No yes to one request is for good, but to an AI's tool and to a server's own line.
        Assert.Equal(
            [PermissionId.AiTools, PermissionId.AiServerTool, PermissionId.ServerStart],
            PermissionTable.Rows.Where(row => row.Answer.Any(length => PermissionTable.Of(length).Kept)).Select(row => row.Id));
    }

    [Fact]
    public void An_AIs_tools_have_the_levels_the_maintainer_named_and_start_closed()
    {
        Assert.Equal([AiLevel.Closed, AiLevel.Ask, AiLevel.Read, AiLevel.ReadAndControl], Row(PermissionId.AiTools).Levels);
        Assert.Equal([AiLevel.Closed, AiLevel.Ask, AiLevel.Allowed], Row(PermissionId.AiServerTool).Levels);
        Assert.All(PermissionTable.Rows.Where(row => row.Levels.Count > 0), row => Assert.Equal(AtFirst.Closed, row.AtFirst));
    }

    [Fact]
    public void Nothing_comes_back_to_axHelp_from_axAI()
    {
        Assert.Contains(Act.TakeTheAnswerBack, Row(PermissionId.HelpToAi).Never);
        Assert.Equal("nothing", ConnectionTable.Of(ConnectionId.HelpToAi).ComesBack);
    }

    /// <summary>What is not decided is exactly this; a row leaves the list with the maintainer's yes, and none joins it unseen.</summary>
    [Fact]
    public void Two_rows_are_not_decided()
    {
        Assert.Equal(
            [PermissionId.WindowHelp, PermissionId.ServerAsks],
            PermissionTable.Rows.Where(row => !row.Decided).Select(row => row.Id));
    }

    [Fact]
    public void The_page_has_a_line_for_every_permission_and_every_length()
    {
        var page = PermissionTable.Page();
        Assert.All(PermissionTable.Rows, row => Assert.Contains($"\n| {row.Name} |", page, StringComparison.Ordinal));
        Assert.All(PermissionTable.Lengths, row => Assert.Contains($"\n| {TablePage.Words(row.Id)} |", page, StringComparison.Ordinal));
    }

    private static PermissionRow Row(PermissionId id) => PermissionTable.Of(id);

    private static List<PermissionRow> Planted(PermissionId id, Func<PermissionRow, PermissionRow> change) =>
        [.. PermissionTable.Rows.Select(row => row.Id == id ? change(row) : row)];

    private static List<PermissionId> At(IEnumerable<PermissionRow> rows, AtFirst first) => [.. rows.Where(row => row.AtFirst == first).Select(row => row.Id)];

    private static bool OnceByTheGraveAlert(PermissionRow row) =>
        row.Askers.SequenceEqual([Asker.Help]) && row.Asks.SequenceEqual([Act.AskThatAskBeTurnedOn])
        && row.AtFirst == AtFirst.AsksOnTheUsersAct && row.Refused == Refusal.Off && row.Stands.Count == 0 && row.Box is null
        && row.Answer.SequenceEqual([YesLasts.Once]) && row.EachTime.SequenceEqual(row.Asks)
        && row.Alerts.Count > 0 && row.Alerts.All(kind => AlertTable.Of(kind) is { Gesture: Gesture.Grave, WidestYes: WidestYes.Once })
        && !new[] { Act.ChangeAPermission, Act.ReachAProtectedApp, Act.ReachAWindowInUse, Act.AnswerAQuestion, Act.GoPastAWindowsPermissions }.Except(row.Never).Any();

    /// <summary>The guarded acts that someone but the user's hands can get, each with its row.</summary>
    private static List<(PermissionId Row, Act Act)> GivenAway(IEnumerable<PermissionRow> rows) =>
        [.. rows.Where(row => row.Askers.Any(asker => asker != Asker.Hands) && (row.AtFirst != AtFirst.Closed || row.Stands.Count > 0 || row.Answer.Count > 0))
            .SelectMany(row => row.Asks.Where(act => Guarded.Contains(act)).Select(act => (row.Id, act)))];

    private static List<PermissionId> LongerThanItsRun(IEnumerable<PermissionRow> rows) =>
        [.. rows.Where(row => row.Askers.Contains(Asker.OwnWorkflow)
            && row.Stands.Concat(row.Answer).Concat(row.Box?.Stands ?? []).Except(ItsRunAtMost).Any()).Select(row => row.Id)];

    private static List<string> Problems(IEnumerable<PermissionRow> rows)
    {
        var problems = new List<string>();
        foreach (var row in rows)
        {
            if (row.Askers.Count == 0 || row.Asks.Count == 0)
            {
                problems.Add($"{row.Name} does not say who asks or what");
                continue;
            }

            if (row.AtFirst is AtFirst.Asks or AtFirst.AsksOnTheUsersAct or AtFirst.ByTheUsersAct && row.Answer.Count == 0)
            {
                problems.Add($"{row.Name} can be answered and does not say how long the answer lasts");
            }

            if (row.Never.Count > 0 && row.Refused is null && row.Askers.Any(asker => asker is Asker.Program or Asker.Ai))
            {
                problems.Add($"{row.Name} is refused and does not say what the program is told");
            }

            if (row.AtFirst is AtFirst.Asks or AtFirst.AsksOnTheUsersAct && row.MasterPassword == row.Alerts.Count > 0)
            {
                problems.Add($"{row.Name} is asked with an alert and the master password, or with neither");
            }

            if (row.EachTime.Count == row.Asks.Count && !row.Answer.SequenceEqual([YesLasts.Once]))
            {
                problems.Add($"{row.Name} is asked every time and offers a longer answer");
            }

            if (row.EachTime.Except(row.Asks).Any())
            {
                problems.Add($"{row.Name} asks every time for what is not asked under it");
            }

            if (!row.Decided && (row.AtFirst != AtFirst.Closed || row.Stands.Count > 0 || row.Answer.Count > 0 || row.Box is not null))
            {
                problems.Add($"{row.Name} is not decided and not closed");
            }

            if (row.Stands.Count + row.Answer.Count > 0 && row.Asks.All(act => row.Never.Contains(act)))
            {
                problems.Add($"{row.Name} offers a yes to what is never given");
            }
        }

        return problems;
    }
}
