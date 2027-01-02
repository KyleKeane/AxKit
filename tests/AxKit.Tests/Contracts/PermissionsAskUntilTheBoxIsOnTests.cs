using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// What a row of the permissions answers for an act: refused, asked, or that it goes without a question. The rule is
/// written out here, and every row is read with every act in every state against it; what the rule does not name is
/// refused. A row is planted for each way in which the reading could let through too much.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class PermissionsAskUntilTheBoxIsOnTests
{
    /// <summary>Asked while the permission is off, and gone without a question while it is on.</summary>
    private static readonly (PermissionId Row, Act Act)[] GoesWhileItStands =
    [
        (PermissionId.Read, Act.ReadTheWindow),
        (PermissionId.Edit, Act.ChangeWhatTheWindowHolds),
        (PermissionId.Focus, Act.MoveTheUser),
        (PermissionId.Send, Act.HandToAnotherWindow),
        (PermissionId.FlowOwnWindowsLocked, Act.ActInItsOwnWindows),
        (PermissionId.FlowOwnWindowsAi, Act.ActInItsOwnWindows),
    ];

    /// <summary>The rows about the runs one of the two starts: for a run of the other, or one of which that is not said, refused.</summary>
    private static readonly Dictionary<PermissionId, RunStartedBy> RunsOf = new()
    {
        [PermissionId.FlowOwnWindowsLocked] = RunStartedBy.TheUser,
        [PermissionId.FlowOwnWindowsAi] = RunStartedBy.AnAi,
    };

    /// <summary>Asked, unless the permission and the box that names the act are both on.</summary>
    private static readonly (PermissionId Row, Act Act)[] UnlessItsBox =
    [
        (PermissionId.Save, Act.SaveTheWindowsFile),
        (PermissionId.Send, Act.WriteAnotherFile),
        (PermissionId.Run, Act.SendTextToTheWindowsProgram),
        (PermissionId.Run, Act.StartAProgram),
    ];

    /// <summary>Asked, whatever is on.</summary>
    private static readonly (PermissionId Row, Act Act)[] AlwaysAsked =
    [
        (PermissionId.Focus, Act.ShowAPathOutsideItsFolder),
        (PermissionId.Send, Act.OpenAnApp),
        (PermissionId.Run, Act.OpenAnAddress),
        (PermissionId.AiOwnTool, Act.UseItsProgramsTool),
        (PermissionId.Setting, Act.ChangeASetting),
        (PermissionId.Grave, Act.DeleteForGood),
        (PermissionId.Grave, Act.EndAProgram),
        (PermissionId.Grave, Act.ChangeWhatRunsLater),
        (PermissionId.Grave, Act.ChangeAKeptCommandLine),
        (PermissionId.Clipboard, Act.CopyToTheClipboard),
        (PermissionId.Clipboard, Act.CutOrPaste),
        (PermissionId.Report, Act.DraftAReport),
        (PermissionId.HelpReadsDatabase, Act.ReadAnUnlockedDatabase),
        (PermissionId.HelpSetting, Act.ChangeASetting),
        (PermissionId.HelpStartWithWindows, Act.ChangeStartWithWindows),
        (PermissionId.FlowOpenWindows, Act.ActInTheUsersWindow),
        (PermissionId.FlowEndsReader, Act.EndTheScreenReaderOrAxKit),
        (PermissionId.FlowEndsReader, Act.DeleteForGood),
        (PermissionId.FlowLateTarget, Act.ActOnALateTarget),
        (PermissionId.FlowCommand, Act.RunALineThatNeverChanges),
        (PermissionId.FlowFilledIn, Act.RunALineThatCanChange),
        (PermissionId.ServerStart, Act.StartAServer),
    ];

    /// <summary>Refused until the user turned it on, and then gone without a question.</summary>
    private static readonly (PermissionId Row, Act Act)[] OnceTurnedOn =
    [
        (PermissionId.AiUtility, Act.RunAFunction),
        (PermissionId.AiFlow, Act.RunAWorkflow),
        (PermissionId.HelpFlow, Act.RunAWorkflow),
        (PermissionId.ProgramFlow, Act.RunAWorkflow),
    ];

    /// <summary>Refused without the user's own act of that moment.</summary>
    private static readonly (PermissionId Row, Act Act)[] OnTheUsersAct =
    [
        (PermissionId.HelpAnswersAhead, Act.AnswerACommandAhead),
        (PermissionId.HelpToAi, Act.PutARequestToAxAi),
        (PermissionId.FlowClipboard, Act.CopyToTheClipboard),
        (PermissionId.BuiltInRun, Act.ActInTheUsersWindow),
        (PermissionId.CloseItsOwn, Act.CloseAWindowItOpened),
    ];

    /// <summary>Asked on the user's own act of that moment, and refused without it.</summary>
    private static readonly (PermissionId Row, Act Act)[] AskedOnTheUsersAct = [(PermissionId.HelpAsksForAsk, Act.AskThatAskBeTurnedOn)];

    [Fact]
    public void Each_row_answers_each_act_in_each_state_as_the_rule_says()
    {
        foreach (var row in PermissionTable.Rows)
        {
            foreach (var act in Enum.GetValues<Act>())
            {
                foreach (var now in EveryState())
                {
                    var said = PermissionTable.Read(row, act, now);
                    Assert.True(Expected(row.Id, act, now) == said, $"{row.Name}, {act}, {now}: {said}");
                }
            }
        }
    }

    [Fact]
    public void What_is_not_plainly_asked_or_given_is_refused()
    {
        var everythingOn = new PermissionNow(Stands: true, Box: true, UsersAct: true, Level: AiLevel.Allowed);
        var read = PermissionTable.Of(PermissionId.Read);
        var flow = PermissionTable.Of(PermissionId.HelpFlow);
        var server = PermissionTable.Of(PermissionId.AiServerTool);

        Assert.Equal(Verdict.Goes, PermissionTable.Read(read, Act.ReadTheWindow, everythingOn));
        Assert.Equal(Verdict.Goes, PermissionTable.Read(flow, Act.RunAWorkflow, everythingOn));
        Assert.Equal(Verdict.Goes, PermissionTable.Read(server, Act.UseAServersTool, everythingOn));

        // The act is not in the row, is never given, or the row is not decided.
        Refused(read with { Asks = [Act.MoveTheUser] }, Act.ReadTheWindow, everythingOn);
        Refused(read with { Never = [Act.ReadTheWindow] }, Act.ReadTheWindow, everythingOn);
        Refused(read with { Decided = false }, Act.ReadTheWindow, everythingOn);
        Refused(read with { AtFirst = (AtFirst)99 }, Act.ReadTheWindow, everythingOn);

        // It is closed and nothing stands, or nothing can stand.
        Refused(flow, Act.RunAWorkflow, everythingOn with { Stands = false });
        Refused(flow with { Stands = [] }, Act.RunAWorkflow, everythingOn);

        // It is asked and has no answer to give, or the user's act was not made.
        Refused(read with { Answer = [] }, Act.ReadTheWindow, new PermissionNow());
        Refused(PermissionTable.Of(PermissionId.HelpToAi), Act.PutARequestToAxAi, everythingOn with { UsersAct = false });

        // No level, one that is not the row's, or one that is said and does not stand.
        Refused(server, Act.UseAServersTool, everythingOn with { Level = null });
        Refused(server, Act.UseAServersTool, everythingOn with { Level = AiLevel.Closed });
        Refused(server, Act.UseAServersTool, everythingOn with { Level = AiLevel.ReadAndControl });
        Refused(server with { Levels = [AiLevel.Closed, AiLevel.Ask] }, Act.UseAServersTool, everythingOn);
        Refused(server, Act.UseAServersTool, everythingOn with { Stands = false });
    }

    [Fact]
    public void What_is_asked_goes_only_by_the_permission_and_the_box_that_name_it()
    {
        var on = new PermissionNow(Stands: true, Box: true);
        var send = PermissionTable.Of(PermissionId.Send);
        Assert.Equal(Verdict.Goes, PermissionTable.Read(send, Act.WriteAnotherFile, on));

        // The box covers another act, is not there, or names what is asked every time.
        Asked(send with { Box = send.Box! with { Covers = [Act.OpenAnApp] } }, Act.WriteAnotherFile, on);
        Asked(send with { Box = null }, Act.WriteAnotherFile, on);
        Asked(send with { Box = send.Box! with { Covers = [Act.OpenAnApp] } }, Act.OpenAnApp, on);

        // The box without its permission, and a permission that cannot stand.
        Asked(send, Act.WriteAnotherFile, on with { Stands = false });
        Asked(PermissionTable.Of(PermissionId.Read) with { Stands = [] }, Act.ReadTheWindow, on);

        // An AI's tool at Ask, and at Read, where the row cannot tell what only reads.
        Asked(PermissionTable.Of(PermissionId.AiServerTool), Act.UseAServersTool, on with { Level = AiLevel.Ask });
        Asked(PermissionTable.Of(PermissionId.AiTools), Act.UseAxKitTools, on with { Level = AiLevel.Read });

        // Ask turned on lets nothing go by itself.
        Asked(PermissionTable.Of(PermissionId.AskOff), Act.Anything, on);
    }

    [Fact]
    public void A_box_covers_only_what_is_asked_while_the_permission_stands()
    {
        Assert.Empty(BoxProblems(PermissionTable.Rows));
        Assert.Equal(
            [(PermissionId.Save, WindowPermission.EditHere), (PermissionId.Send, WindowPermission.SendToMyApps), (PermissionId.Run, WindowPermission.RunCommands)],
            PermissionTable.Rows.Where(row => row.Box is not null).Select(row => (row.Id, row.Box!.Under)));

        // Save for the session or one app; the two others for the session, never written down.
        Assert.Equal([YesLasts.Session, YesLasts.App], PermissionTable.Of(PermissionId.Save).Box!.Stands);
        Assert.Equal([YesLasts.Session], PermissionTable.Of(PermissionId.Send).Box!.Stands);
        Assert.Equal([YesLasts.Session], PermissionTable.Of(PermissionId.Run).Box!.Stands);

        var send = PermissionTable.Of(PermissionId.Send);
        Assert.Single(BoxProblems([send with { Box = send.Box! with { Covers = [Act.OpenAnApp] } }]));
        Assert.Single(BoxProblems([send with { Box = send.Box! with { Covers = [] } }]));
        Assert.Single(BoxProblems([send with { Box = send.Box! with { Stands = [] } }]));
        Assert.Single(BoxProblems([send with { StillAsks = [Act.WriteAnotherFile, Act.OpenAnApp] }]));
        Assert.Single(BoxProblems([send with { Box = null }]));
    }

    /// <summary>The rule. What it does not name is refused.</summary>
    private static Verdict Expected(PermissionId row, Act act, PermissionNow now)
    {
        if (RunsOf.TryGetValue(row, out var by) && now.Run != by)
        {
            return Verdict.Refused;
        }

        if (GoesWhileItStands.Contains((row, act)))
        {
            return now.Stands ? Verdict.Goes : Verdict.Asked;
        }

        if (UnlessItsBox.Contains((row, act)))
        {
            return now.Stands && now.Box ? Verdict.Goes : Verdict.Asked;
        }

        if (AlwaysAsked.Contains((row, act)))
        {
            return Verdict.Asked;
        }

        if (OnceTurnedOn.Contains((row, act)))
        {
            return now.Stands ? Verdict.Goes : Verdict.Refused;
        }

        if (OnTheUsersAct.Contains((row, act)))
        {
            return now.UsersAct ? Verdict.Goes : Verdict.Refused;
        }

        if (AskedOnTheUsersAct.Contains((row, act)))
        {
            return now.UsersAct ? Verdict.Asked : Verdict.Refused;
        }

        return (row, act) switch
        {
            (PermissionId.Hands, Act.Anything) => Verdict.Goes,
            (PermissionId.AskOff, Act.Anything) => now.Stands ? Verdict.Asked : Verdict.Refused,
            (PermissionId.FlowHears, Act.HearTheUsersWindow) => now.Role == ProgramRole.Delegate ? Verdict.Goes : Verdict.Refused,
            (PermissionId.AiTools, Act.UseAxKitTools) => now switch
            {
                { Level: AiLevel.Ask } or { Level: AiLevel.Read, Stands: true } => Verdict.Asked,
                { Level: AiLevel.ReadAndControl, Stands: true } => Verdict.Goes,
                _ => Verdict.Refused,
            },
            (PermissionId.AiServerTool, Act.UseAServersTool) => now switch
            {
                { Level: AiLevel.Ask } => Verdict.Asked,
                { Level: AiLevel.Allowed, Stands: true } => Verdict.Goes,
                _ => Verdict.Refused,
            },
            _ => Verdict.Refused,
        };
    }

    private static List<PermissionNow> EveryState()
    {
        bool[] either = [false, true];
        AiLevel?[] levels = [null, .. Enum.GetValues<AiLevel>()];
        RunStartedBy?[] runs = [null, .. Enum.GetValues<RunStartedBy>()];
        ProgramRole?[] roles = [null, ProgramRole.Operator, ProgramRole.Delegate];
        return
        [
            .. from stands in either
               from box in either
               from act in either
               from level in levels
               from run in runs
               from role in roles
               select new PermissionNow(stands, box, act, level, run, Role: role),
        ];
    }

    private static void Refused(PermissionRow row, Act act, PermissionNow now) => Assert.Equal(Verdict.Refused, PermissionTable.Read(row, act, now));

    private static void Asked(PermissionRow row, Act act, PermissionNow now) => Assert.Equal(Verdict.Asked, PermissionTable.Read(row, act, now));

    private static List<PermissionId> BoxProblems(IEnumerable<PermissionRow> rows) =>
        [.. rows.Where(row => row.StillAsks.Except(row.Asks).Any()
            || row.StillAsks.Intersect(row.EachTime).Any()
            || (row.Box is null
                ? row.StillAsks.Count > 0
                : row.Box.Covers.Count == 0 || row.Box.Stands.Count == 0 || row.Box.Covers.Except(row.StillAsks).Any())).Select(row => row.Id)];
}
