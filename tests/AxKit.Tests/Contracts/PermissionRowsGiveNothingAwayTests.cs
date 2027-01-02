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
    /// <summary>
    /// The ids of the approved table, p.axhelp-set and p.flow-own each in two parts, with p.flow-late-target of SPEC AX-11.27,
    /// of 2027-01-01 p.ai-own and p.flow-filled, and two decided on 2026-12-25 that had no row: p.flow-hears and p.close-own.
    /// </summary>
    private const string Approved =
        "p.hands p.never p.off p.read p.edit p.save p.focus p.send p.run p.setting p.grave p.clip p.report "
        + "p.tools-ai p.server-tool p.ai-own p.util p.ai-flow p.ai-write p.ai-off p.whelp p.axhelp-ask p.axhelp-pre p.axhelp-db "
        + "p.axhelp-set p.axhelp-start p.axhelp-ai p.axhelp-flow p.flow-own-locked p.flow-own-ai p.flow-open p.flow-end "
        + "p.flow-late-target p.flow-cmd p.flow-filled p.flow-clip p.flow-secret p.flow-hears p.close-own p.draft p.built-in-run p.program-flow p.server-start p.server-ask";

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

        // A proved axHelp, asked about a window whose Ask is off, asks to be let in (2027-01-01).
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
        [PermissionId.HelpAnswersAhead, PermissionId.HelpToAi, PermissionId.FlowClipboard, PermissionId.CloseItsOwn, PermissionId.BuiltInRun];

    /// <summary>The answers of a request, in the maintainer's order (2027-01-01), and those of an act that is asked every time.</summary>
    private static readonly RequestAnswer[] TheUsual =
        [RequestAnswer.DenyOnce, RequestAnswer.DenyForTheSession, RequestAnswer.AllowOnce, RequestAnswer.AllowForTheSession, RequestAnswer.AllowForATime];

    private static readonly RequestAnswer[] OnceAlone = [RequestAnswer.DenyOnce, RequestAnswer.DenyForTheSession, RequestAnswer.AllowOnce];

    /// <summary>What is asked with fewer though not every time: the run an AI starts, which has a yes for that run alone unless its switch is on.</summary>
    private static readonly PermissionId[] OfOneRun = [PermissionId.FlowOwnWindowsAi];

    /// <summary>Where "always" may be an answer: for one exact thing, in an entry or a record where it can be taken back.</summary>
    private static readonly PermissionId[] MayLast =
        [PermissionId.AiTools, PermissionId.AiServerTool, PermissionId.AiOwnTool, PermissionId.FlowCommand, PermissionId.ServerStart];

    [Fact]
    public void Every_approved_permission_has_one_row()
    {
        Assert.Equal(Enum.GetValues<PermissionId>(), PermissionTable.Rows.Select(row => row.Id));
        Assert.Equal(Approved.Split(' '), PermissionTable.Rows.Select(row => row.Name));
        Assert.Equal(44, PermissionTable.Rows.Select(row => row.Name).Distinct().Count());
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

    /// <summary>The usual answers, starting on a deny (the maintainer, 2027-01-01), and nothing looser: no yes for good, no standing permission, no box, nobody but axHelp.</summary>
    [Fact]
    public void AxHelp_is_let_into_a_closed_window_by_an_ordinary_request_and_never_for_good()
    {
        var row = Row(PermissionId.HelpAsksForAsk);
        Assert.True(ByItsOwnRequest(row));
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
            row with { Answer = [.. row.Answer, YesLasts.UntilTakenBack] },
            row with { Alerts = [AlertKind.Grave] },
            row with { Alerts = [AlertKind.AiTool] },
            row with { Never = [Act.ChangeAPermission] },
            row with { Never = [.. row.Never.Where(act => act != Act.ReachAWindowInUse)] },
            row with { Refused = Refusal.UsersHandsAlone },
        ];
        Assert.All(looser, one => Assert.False(ByItsOwnRequest(one)));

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

    /// <summary>The maintainer, 2027-01-01: a workflow in a plain file is a draft, and runs only once it was accepted into an encrypted database.</summary>
    [Fact]
    public void A_workflow_in_a_plain_file_never_runs()
    {
        Assert.Empty(OpenToADraft(PermissionTable.Rows));
        Assert.Equal(
            [Asker.BuiltInWorkflow, Asker.LockedWorkflow, Asker.OutsideWorkflow],
            Enum.GetValues<Asker>().Where(asker => asker.ToString().EndsWith("Workflow", StringComparison.Ordinal)));
        Assert.Contains(Act.RunAWorkflow, Row(PermissionId.Draft).Never);

        Assert.Single(OpenToADraft([Row(PermissionId.FlowOwnWindowsLocked) with { Askers = [Asker.LockedWorkflow, Asker.OutsideWorkflow] }]));
        Assert.Single(OpenToADraft([Row(PermissionId.Draft) with { Stands = [YesLasts.Session] }]));
    }

    /// <summary>
    /// The maintainer, 2027-01-01: one list of answers, in one order, for every request; what is asked every time has the
    /// denies and allow once, and "always" is there only for one exact thing.
    /// </summary>
    [Fact]
    public void Every_request_offers_the_same_answers_in_the_same_order()
    {
        Assert.Empty(AnswerProblems(PermissionTable.Rows));
        Assert.Equal(TheUsual, PermissionTable.AnswersTo(Row(PermissionId.Read), Act.ReadTheWindow));
        Assert.Equal(TheUsual, PermissionTable.AnswersTo(Row(PermissionId.FlowOwnWindowsLocked), Act.ActInItsOwnWindows));
        Assert.Equal(TheUsual, PermissionTable.AnswersTo(Row(PermissionId.HelpAsksForAsk), Act.AskThatAskBeTurnedOn));
        Assert.Equal(OnceAlone, PermissionTable.AnswersTo(Row(PermissionId.Run), Act.OpenAnAddress));
        Assert.Equal([.. TheUsual, RequestAnswer.AllowAlways], PermissionTable.AnswersTo(Row(PermissionId.AiOwnTool), Act.UseItsProgramsTool));
        Assert.Empty(PermissionTable.AnswersTo(Row(PermissionId.HelpReadsDatabase), Act.ReadAnUnlockedDatabase));
        Assert.Empty(PermissionTable.AnswersTo(Row(PermissionId.Read), Act.MoveTheUser));

        // A length too few, one too many, and a yes for good where none is approved.
        Assert.Single(AnswerProblems([Row(PermissionId.Read) with { Answer = [YesLasts.Once, YesLasts.Session] }]));
        Assert.Single(AnswerProblems([Row(PermissionId.FlowOwnWindowsAi) with { Answer = [YesLasts.Run, YesLasts.Session] }]));
        Assert.Single(AnswerProblems([Row(PermissionId.Read) with { Answer = [.. Row(PermissionId.Read).Answer, YesLasts.UntilTakenBack] }]));
        Assert.Single(AnswerProblems([Row(PermissionId.FlowFilledIn) with { EachTime = [], Answer = Row(PermissionId.FlowCommand).Answer }]));
    }

    /// <summary>Denied for the session, what would be asked is refused; what the user turned on goes, and nothing that was refused is opened by it.</summary>
    [Fact]
    public void A_no_for_the_session_refuses_without_asking_again()
    {
        var read = Row(PermissionId.Read);
        Assert.Equal(Verdict.Asked, PermissionTable.Read(read, Act.ReadTheWindow, new PermissionNow()));
        Assert.Equal(Verdict.Refused, PermissionTable.Read(read, Act.ReadTheWindow, new PermissionNow(DeniedForTheSession: true)));
        Assert.Equal(Verdict.Goes, PermissionTable.Read(read, Act.ReadTheWindow, new PermissionNow(Stands: true, DeniedForTheSession: true)));
        Assert.Equal(
            Verdict.Refused,
            PermissionTable.Read(Row(PermissionId.HelpAsksForAsk), Act.AskThatAskBeTurnedOn, new PermissionNow(UsersAct: true, DeniedForTheSession: true)));
        Assert.Equal(TryAgain.No, RefusalTable.Of(Refusal.DeniedForTheSession).TryAgain);
    }

    /// <summary>The lasting yes axAI keeps itself (security rule SR-42) and every other one: never for what a row asks every time.</summary>
    [Fact]
    public void A_yes_that_is_kept_answers_nothing_that_is_asked_every_time()
    {
        Assert.Empty(KeptOverEachTime(PermissionTable.Rows));

        var own = Row(PermissionId.AiOwnTool);
        Assert.Equal([Asker.Ai], own.Askers);
        Assert.Equal(SetIn.AxAi, own.SetIn);
        Assert.Contains("every lasting yes axAI itself keeps", FileTable.Of(FileId.AiStore).Holds, StringComparison.Ordinal);
        Assert.Contains(PermissionId.AiOwnTool, KeptOverEachTime(Planted(PermissionId.AiOwnTool, row => row with { Asks = [.. row.Asks, Act.DeleteForGood] })));
        Assert.Contains(PermissionId.FlowCommand, KeptOverEachTime(Planted(PermissionId.FlowCommand, row => row with { Asks = [Act.RunALineThatCanChange] })));
    }

    /// <summary>A tool is asked about as a tool, whatever it does: where that is an act some rule asks every time, its question has no yes that lasts.</summary>
    [Fact]
    public void A_tool_that_does_what_is_asked_every_time_is_asked_every_time()
    {
        (PermissionId Row, Act Act)[] tools =
            [(PermissionId.AiOwnTool, Act.UseItsProgramsTool), (PermissionId.AiTools, Act.UseAxKitTools), (PermissionId.AiServerTool, Act.UseAServersTool)];
        var each = Enum.GetValues<Act>().Where(PermissionTable.AskedEveryTime).ToList();
        Act[] among = [Act.DeleteForGood, Act.EndAProgram, Act.ChangeAKeptCommandLine, Act.OpenAnAddress, Act.CopyToTheClipboard, Act.ChangeASetting];
        Assert.All(among, act => Assert.Contains(act, each));

        foreach (var (id, act) in tools)
        {
            Assert.All(each, does => Assert.Equal(OnceAlone, PermissionTable.AnswersTo(Row(id), act, does)));
            Assert.All(each, does => Assert.Equal(OnceAlone, PermissionTable.AnswersTo(Row(id), act, Act.ReadTheWindow, does)));
            Assert.Contains(RequestAnswer.AllowAlways, PermissionTable.AnswersTo(Row(id), act, Act.ReadTheWindow));
        }
    }

    /// <summary>The maintainer, 2027-01-01: a program may ask to open a web address, each time.</summary>
    [Fact]
    public void A_web_address_is_asked_each_time_whatever_is_on()
    {
        var run = Row(PermissionId.Run);
        var on = new PermissionNow(Stands: true, Box: true);
        Assert.Equal(Verdict.Asked, PermissionTable.Read(run, Act.OpenAnAddress, on));
        Assert.Equal(Verdict.Goes, PermissionTable.Read(run, Act.StartAProgram, on));
        Assert.Equal(Verdict.Goes, PermissionTable.Read(run with { EachTime = [] }, Act.OpenAnAddress, on));
        Assert.All(run.Alerts, kind => Assert.Equal(FirstAnswer.Refusal, AlertTable.Of(kind).StartsOn));

        var row = ConnectionTable.Of(ConnectionId.ProgramToAddress);
        Assert.Equal((ConnectionAsks.ByPermission, StoppedBy.Either), (row.Asks, row.StoppedBy));
        Assert.Contains("shown whole in the question", row.Sent, StringComparison.Ordinal);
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

    /// <summary>The maintainer, 2026-12-24 and 2026-12-31: seven roles, each with everything of the one before, and no box but in the role it was given to.</summary>
    [Fact]
    public void The_seven_roles_grow_by_what_the_maintainer_named_and_stand_as_wide_as_all_they_hold()
    {
        Assert.Equal(Enum.GetValues<ProgramRole>(), PermissionTable.Roles.Select(row => row.Id));
        Assert.Equal(Enum.GetValues<WindowPermission>(), PermissionTable.Roles.SelectMany(row => row.Adds));
        Assert.Equal(
            [(ProgramRole.Assistant, PermissionId.Save), (ProgramRole.Operator, PermissionId.Send), (ProgramRole.Delegate, PermissionId.Run)],
            PermissionTable.Roles.SelectMany(row => row.AddsBoxesOf.Select(id => (row.Id, id))));

        YesLasts[] anywhere = [YesLasts.Session, YesLasts.App, YesLasts.AllOfAxKit];
        YesLasts[] oneApp = [YesLasts.Session, YesLasts.App];
        Assert.All(new[] { ProgramRole.Requester, ProgramRole.Reader, ProgramRole.Editor }, role => Assert.Equal(anywhere, PermissionTable.StandsFor(role)));
        Assert.All(new[] { ProgramRole.Assistant, ProgramRole.Collaborator }, role => Assert.Equal(oneApp, PermissionTable.StandsFor(role)));
        Assert.All(new[] { ProgramRole.Operator, ProgramRole.Delegate }, role => Assert.Equal([YesLasts.Session], PermissionTable.StandsFor(role)));
    }

    /// <summary>
    /// The maintainer, 2026-12-25: a workflow hears a window of the user's exactly while that window has the whole role
    /// Delegate, its seven permissions and the boxes of p.save, p.send and p.run.
    /// </summary>
    [Fact]
    public void A_workflow_hears_a_window_of_the_users_exactly_while_it_has_the_whole_role_Delegate()
    {
        var row = Row(PermissionId.FlowHears);
        Assert.Equal([PermissionId.FlowHears], PermissionTable.Rows.Where(one => one.StandsWhile is not null).Select(one => one.Id));
        Assert.Equal(ProgramRole.Delegate, row.StandsWhile);
        Assert.Equal(PermissionTable.StandsFor(ProgramRole.Delegate), row.Stands);

        var held = PermissionTable.Roles.Where(role => role.Id <= row.StandsWhile).ToList();
        Assert.Equal(Enum.GetValues<WindowPermission>(), held.SelectMany(role => role.Adds));
        Assert.Equal(PermissionTable.Rows.Where(one => one.Box is not null).Select(one => one.Id).Order(), held.SelectMany(role => role.AddsBoxesOf).Order());

        foreach (ProgramRole? role in (ProgramRole?[])[null, .. Enum.GetValues<ProgramRole>()])
        {
            // A yes that is said to stand, and a box, count for nothing beside it.
            var now = new PermissionNow(Stands: true, Box: true, UsersAct: true, Role: role);
            Assert.Equal(role == ProgramRole.Delegate ? Verdict.Goes : Verdict.Refused, PermissionTable.Read(row, Act.HearTheUsersWindow, now));
        }

        Assert.Equal(Verdict.Refused, PermissionTable.Read(row with { Stands = [] }, Act.HearTheUsersWindow, new PermissionNow(Role: ProgramRole.Delegate)));
    }

    /// <summary>The maintainer, 2026-12-25: a workflow hears a window of the user's only for a session and never a protected app; and only a proved opener closes a window, its own.</summary>
    [Fact]
    public void What_a_workflow_hears_and_who_closes_a_window_is_held_close()
    {
        Assert.Empty(TooOpen(PermissionTable.Rows));
        Assert.Equal([PermissionId.FlowHears], TooOpen([Row(PermissionId.FlowHears) with { Stands = [YesLasts.App] }]));
        Assert.Equal([PermissionId.FlowHears], TooOpen([Row(PermissionId.FlowHears) with { Never = [] }]));
        Assert.Equal([PermissionId.FlowHears], TooOpen([Row(PermissionId.FlowHears) with { StandsWhile = null }]));
        Assert.Equal([PermissionId.FlowHears], TooOpen([Row(PermissionId.FlowHears) with { StandsWhile = ProgramRole.Operator }]));
        Assert.Equal([PermissionId.CloseItsOwn], TooOpen([Row(PermissionId.CloseItsOwn) with { Askers = [Asker.Help, Asker.Program] }]));

        static List<PermissionId> TooOpen(IEnumerable<PermissionRow> rows) =>
        [
            .. rows.Where(row =>
                (row.Asks.Contains(Act.HearTheUsersWindow) && (!row.Askers.SequenceEqual([Asker.LockedWorkflow]) || row.StandsWhile != ProgramRole.Delegate || !row.Stands.SequenceEqual([YesLasts.Session]) || !row.Never.Contains(Act.ReachAProtectedApp)))
                || (row.Asks.Contains(Act.CloseAWindowItOpened) && row.Askers.Except([Asker.Help, Asker.LockedWorkflow]).Any())).Select(row => row.Id),
        ];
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

        // No yes to one request is for good, but to an AI's tool, to a server's own line and to a workflow's that never changes.
        Assert.Equal(
            MayLast,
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

    private static bool ByItsOwnRequest(PermissionRow row) =>
        row.Askers.SequenceEqual([Asker.Help]) && row.Asks.SequenceEqual([Act.AskThatAskBeTurnedOn])
        && row.AtFirst == AtFirst.AsksOnTheUsersAct && row.Refused == Refusal.Off && row.Stands.Count == 0 && row.Box is null
        && PermissionTable.AnswersTo(row, Act.AskThatAskBeTurnedOn).SequenceEqual(TheUsual)
        && row.Alerts.Count > 0
        && row.Alerts.All(kind => AlertTable.Of(kind) is { StartsOn: FirstAnswer.Refusal, Gesture: Gesture.TwoEnters, GraveAnswer: GraveAnswer.None, WidestYes: WidestYes.Session })
        && !new[] { Act.ChangeAPermission, Act.ReachAProtectedApp, Act.ReachAWindowInUse, Act.AnswerAQuestion, Act.GoPastAWindowsPermissions }.Except(row.Never).Any();

    /// <summary>The guarded acts that someone but the user's hands can get, each with its row.</summary>
    private static List<(PermissionId Row, Act Act)> GivenAway(IEnumerable<PermissionRow> rows) =>
        [.. rows.Where(row => row.Askers.Any(asker => asker != Asker.Hands) && (row.AtFirst != AtFirst.Closed || row.Stands.Count > 0 || row.Answer.Count > 0))
            .SelectMany(row => row.Asks.Where(act => Guarded.Contains(act)).Select(act => (row.Id, act)))];

    /// <summary>What a draft could get: every row that names one is closed, and no answer or turning on opens it.</summary>
    private static List<PermissionId> OpenToADraft(IEnumerable<PermissionRow> rows) =>
        [.. rows.Where(row => row.Askers.Contains(Asker.OutsideWorkflow)
            && (row.AtFirst != AtFirst.Closed || row.Stands.Count > 0 || row.Answer.Count > 0 || row.Box is not null)).Select(row => row.Id)];

    /// <summary>The rows with an act whose question does not have the answers it must.</summary>
    private static List<PermissionId> AnswerProblems(IEnumerable<PermissionRow> rows) =>
        [.. rows.Where(row => row.Alerts.Count > 0 && row.Asks.Any(act =>
        {
            RequestAnswer[] wanted = row.EachTime.Contains(act) || OfOneRun.Contains(row.Id) ? OnceAlone
                : MayLast.Contains(row.Id) ? [.. TheUsual, RequestAnswer.AllowAlways]
                : TheUsual;
            return !PermissionTable.AnswersTo(row, act).SequenceEqual(wanted);
        })).Select(row => row.Id)];

    private static List<PermissionId> KeptOverEachTime(IReadOnlyList<PermissionRow> rows) =>
        [.. rows.Where(row => row.Answer.Any(length => PermissionTable.Of(length).Kept)
            && row.Asks.Any(act => rows.Any(other => other.EachTime.Contains(act)))).Select(row => row.Id)];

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
