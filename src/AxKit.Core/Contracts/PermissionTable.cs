namespace AxKit.Core.Contracts;

/// <summary>
/// The contract table of the permissions (src/AxKit.Core/notes/contracts.md): who may ask for what, how it stands at
/// first, how long it may stand, how long one answer lasts and what nothing can allow. An act with no row is the user's
/// hands' alone. A row changes only at the maintainer's yes.
/// </summary>
public static class PermissionTable
{
    private static readonly Asker[] Programs = [Asker.Program, Asker.Ai];

    private static readonly Asker[] UsersWorkflows = [Asker.OwnWorkflow, Asker.LockedWorkflow];

    private static readonly Asker[] AllButHands = [.. Enum.GetValues<Asker>().Where(asker => asker != Asker.Hands)];

    private static readonly Act[] RunActs = [Act.SendTextToTheWindowsProgram, Act.StartAProgram, Act.OpenAnAddress];

    private static readonly Act[] GraveActs = [Act.DeleteForGood, Act.EndAProgram, Act.ChangeWhatRunsLater, Act.ChangeAKeptCommandLine];

    private static readonly Leaving[] EveryLeaving = Enum.GetValues<Leaving>();

    /// <summary>What no asker but the user's hands does, but where a row below says so of one asker.</summary>
    public static readonly IReadOnlyList<Act> NoProgramDoes =
    [
        Act.ChangeAPermission, Act.AnswerAQuestion, Act.AnswerTheProgramsQuestion, Act.ReadASecret, Act.WriteASecret,
        Act.ReachAProtectedApp, Act.ReachAxKitsOwnFiles, Act.ReachAHiddenPlace, Act.SilenceWhatTellsOfAProgram, Act.SendAReport,
        Act.TakeAPicture,
    ];

    public static readonly IReadOnlyList<PermissionRow> Rows =
    [
        new(PermissionId.Hands, "p.hands", [Asker.Hands], [Act.Anything], AtFirst.Given, [], [], [], SetIn.Nowhere),
        new(PermissionId.NoProgram, "p.never", AllButHands, NoProgramDoes, AtFirst.Closed, [], [], NoProgramDoes, SetIn.Nowhere, Refusal.UsersHandsAlone),

        // ---- A window's own ----
        // On, it lets a request in, and the rows below say what of it. A workflow that is not locked never asks a
        // window of the user's for anything.
        new(PermissionId.AskOff, "p.off", [Asker.Program, Asker.Ai, Asker.WindowHelp, Asker.Help, Asker.LockedWorkflow],
            [Act.Anything], AtFirst.Closed, [YesLasts.Time, YesLasts.Session, YesLasts.App, YesLasts.AllOfAxKit], [], [Act.ReachAProtectedApp],
            SetIn.PermissionsForm, Refusal.Off, Window: WindowPermission.Ask, LetsIn: LetsIn.ByTheAskersRows),
        new(PermissionId.Read, "p.read", Programs, [Act.ReadTheWindow], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App, YesLasts.AllOfAxKit], [YesLasts.Once, YesLasts.Session],
            [Act.ReadASecret, Act.ReadAnAccessSetting, Act.ReadATypedCommandLine],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.Read),
        new(PermissionId.Edit, "p.edit", Programs, [Act.ChangeWhatTheWindowHolds], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App, YesLasts.AllOfAxKit], [YesLasts.Once, YesLasts.Session], [Act.WriteUnderTheUsersEdit],
            SetIn.PermissionsForm, Refusal.HeldByEdit, [AlertKind.Request], WindowPermission.EditHere),
        new(PermissionId.Save, "p.save", Programs, [Act.SaveTheWindowsFile], AtFirst.Asks, [], [YesLasts.Once], [Act.WriteUnderTheUsersEdit],
            SetIn.PermissionsForm, Refusal.HeldByEdit, [AlertKind.Request], StillAsks: [Act.SaveTheWindowsFile],
            Box: new(WindowPermission.EditHere, [Act.SaveTheWindowsFile], [YesLasts.Session, YesLasts.App])),
        new(PermissionId.Focus, "p.focus", Programs, [Act.MoveTheUser], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App], [YesLasts.Once, YesLasts.Session], [Act.AnswerAQuestion],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.MoveMyFocus),
        // What it hands to another window is judged there by that window's own permissions.
        new(PermissionId.Send, "p.send", Programs, [Act.HandToAnotherWindow, Act.WriteAnotherFile, Act.OpenAnApp], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App], [YesLasts.Once], [Act.ReachAProtectedApp, Act.ReachAxKitsOwnFiles],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.SendToMyApps,
            StillAsks: [Act.WriteAnotherFile], Box: new(WindowPermission.SendToMyApps, [Act.WriteAnotherFile], [YesLasts.Session]),
            EachTime: [Act.OpenAnApp]),
        // The question shows the whole text. The yes to every later text of the session takes the grave gesture
        // (AlertTable). The box is full trust: a shell reaches everything the user reaches.
        new(PermissionId.Run, "p.run", Programs, RunActs, AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session], [YesLasts.Once, YesLasts.Session], [Act.ComposeWhereEnterSends, Act.ReachAProtectedApp],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.RunCommands,
            StillAsks: RunActs, Box: new(WindowPermission.RunCommands, RunActs, [YesLasts.Session])),
        new(PermissionId.Setting, "p.setting", Programs, [Act.ChangeASetting], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App], [YesLasts.Once],
            [Act.ChangeAnAccessSetting, Act.ChangeStartWithWindows, Act.ChangeAPermission, Act.SilenceWhatTellsOfAProgram],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.ChangeSettings, EachTime: [Act.ChangeASetting]),
        // A kept command line is asked with the alert of every time, the others with the confirmation.
        new(PermissionId.Grave, "p.grave", Programs, GraveActs, AtFirst.Asks, [], [YesLasts.Once], [Act.EndTheScreenReaderOrAxKit],
            SetIn.WhereItAsks, Refusal.UsersHandsAlone, [AlertKind.Confirm, AlertKind.EveryTime], EachTime: GraveActs),
        new(PermissionId.Clipboard, "p.clip", Programs, [Act.CopyToTheClipboard, Act.CutOrPaste], AtFirst.Asks, [], [YesLasts.Once],
            [Act.PasteAPrivateClip], SetIn.WhereItAsks, Refusal.UsersHandsAlone, [AlertKind.Clipboard],
            EachTime: [Act.CopyToTheClipboard, Act.CutOrPaste]),
        new(PermissionId.Report, "p.report", Programs, [Act.DraftAReport], AtFirst.Asks, [], [YesLasts.Once], [Act.SendAReport],
            SetIn.WhereItAsks, Refusal.UsersHandsAlone, [AlertKind.Request], EachTime: [Act.DraftAReport]),

        // ---- An AI's, in axAI, over the window's own ----
        new(PermissionId.AiTools, "p.tools-ai", [Asker.Ai], [Act.UseAxKitTools], AtFirst.Closed,
            [YesLasts.UntilTakenBack], [YesLasts.Once, YesLasts.Conversation, YesLasts.UntilTakenBack], [Act.GoPastAWindowsPermissions],
            SetIn.AxAi, Refusal.AskerClosed, [AlertKind.AiTool], Levels: [AiLevel.Closed, AiLevel.Ask, AiLevel.Read, AiLevel.ReadAndControl]),
        new(PermissionId.AiServerTool, "p.server-tool", [Asker.Ai], [Act.UseAServersTool], AtFirst.Closed,
            [YesLasts.UntilTakenBack], [YesLasts.Once, YesLasts.Conversation, YesLasts.UntilTakenBack], [],
            SetIn.AxAi, Refusal.AskerClosed, [AlertKind.AiTool], Levels: [AiLevel.Closed, AiLevel.Ask, AiLevel.Allowed]),
        // Off until the user turns it on for that utility (UtilityTable.Marks), and off again when its file changes.
        new(PermissionId.AiUtility, "p.util", [Asker.Ai], [Act.RunAFunction], AtFirst.Closed, [YesLasts.UntilTakenBack], [], [Act.TouchAnythingOutside],
            SetIn.AxAi, Refusal.AskerClosed),
        // By name, one at a time; the switch of its database (WorkflowSwitchId.SeenByAi) and the AI's own entry both. The
        // run it starts is then asked about (FlowOwnWindowsAi).
        new(PermissionId.AiFlow, "p.ai-flow", [Asker.Ai], [Act.RunAWorkflow], AtFirst.Closed, [YesLasts.UntilTakenBack], [],
            [Act.ReadAWorkflowsSteps, Act.ChangeAWorkflow, Act.GoPastAWindowsPermissions], SetIn.AxWorkflow, Refusal.AskerClosed),
        // What it may do is leave a draft as an ordinary file, which the user opens.
        new(PermissionId.AiWritesFlow, "p.ai-write", [Asker.Program, Asker.Ai, Asker.OutsideWorkflow], [Act.ChangeAWorkflow], AtFirst.Closed, [], [],
            [Act.ChangeAWorkflow], SetIn.Nowhere, Refusal.UsersHandsAlone),
        // While the switch for AI is off, for everything that comes through axKit Tools, a script too.
        new(PermissionId.AiOff, "p.ai-off", Programs, [Act.Anything], AtFirst.Closed, [], [], [Act.Anything], SetIn.AiSwitch, Refusal.AiOff),

        // ---- axHelp's ----
        new(PermissionId.WindowHelp, "p.whelp", [Asker.WindowHelp], [Act.ActInItsOwnWindows], AtFirst.Closed, [], [], [Act.GoPastAWindowsPermissions],
            SetIn.PermissionsForm, Refusal.Off, Decided: false),
        // The one request that reaches a window whose Ask is off; the user's act is that they asked axHelp about that
        // window. The yes gives the one request it names, and Ask stays off. A window in use is refused at once, where one
        // that is off raises the alert, so axHelp can tell the two apart. That is accepted: it is axKit's own, local and
        // protected, and learns only that the window is not to be asked now. The maintainer's earlier answer, of 2026-12-31,
        // gave the session of that window; it is not in the row.
        new(PermissionId.HelpAsksForAsk, "p.axhelp-ask", [Asker.Help], [Act.AskThatAskBeTurnedOn], AtFirst.AsksOnTheUsersAct, [], [YesLasts.Once],
            [Act.ChangeAPermission, Act.ReachAProtectedApp, Act.ReachAWindowInUse, Act.AnswerAQuestion, Act.GoPastAWindowsPermissions], SetIn.WhereItAsks, Refusal.Off,
            [AlertKind.TurnOnAsk], EachTime: [Act.AskThatAskBeTurnedOn], LetsIn: LetsIn.NotDecided),
        // Where the window allows the command.
        new(PermissionId.HelpAnswersAhead, "p.axhelp-pre", [Asker.Help], [Act.AnswerACommandAhead], AtFirst.ByTheUsersAct, [], [YesLasts.Once],
            [Act.ReadASecret, Act.AnswerAQuestion, Act.GoPastAWindowsPermissions], SetIn.Nowhere, Refusal.UsersHandsAlone),
        // Typed in axHelp itself. Nothing in release 6 uses it.
        new(PermissionId.HelpReadsDatabase, "p.axhelp-db", [Asker.Help], [Act.ReadAnUnlockedDatabase], AtFirst.Asks, [],
            [YesLasts.Once, YesLasts.Time, YesLasts.Session], [Act.ChangeADatabase, Act.ReadASecret], SetIn.WhereItAsks, Refusal.UsersHandsAlone,
            MasterPassword: true),
        new(PermissionId.HelpSetting, "p.axhelp-set", [Asker.Help], [Act.ChangeASetting], AtFirst.Asks, [], [YesLasts.Once],
            [Act.ChangeAnAccessSetting, Act.ChangeStartWithWindows], SetIn.WhereItAsks, Refusal.UsersHandsAlone, [AlertKind.Request],
            EachTime: [Act.ChangeASetting]),
        // axHelp asks and does not change it itself.
        new(PermissionId.HelpStartWithWindows, "p.axhelp-start", [Asker.Help], [Act.ChangeStartWithWindows], AtFirst.Asks, [], [YesLasts.Once],
            [Act.ChangeAnAccessSetting], SetIn.WhereItAsks, Refusal.UsersHandsAlone, EachTime: [Act.ChangeStartWithWindows], MasterPassword: true),
        new(PermissionId.HelpToAi, "p.axhelp-ai", [Asker.Help], [Act.PutARequestToAxAi], AtFirst.ByTheUsersAct, [], [YesLasts.Once],
            [Act.TakeTheAnswerBack], SetIn.Nowhere, Refusal.AiOff),
        // The built-in ones alone are offered from the start (SettingId.HelpRunsBuiltIn); of the user's own, those of a
        // database whose switch is on (WorkflowSwitchId.SuggestedByHelp). Its run counts as the user's own (RunStartedBy).
        new(PermissionId.HelpFlow, "p.axhelp-flow", [Asker.Help], [Act.RunAWorkflow], AtFirst.Closed, [YesLasts.UntilTakenBack], [],
            [Act.ChangeAWorkflow, Act.GoPastAWindowsPermissions], SetIn.AxWorkflow, Refusal.AskerClosed),

        // ---- A workflow's. What it needs beside is the window's permission, as for any asker. ----
        // Both consents at every run.
        new(PermissionId.FlowOwnWindows, "p.flow-own", [Asker.OwnWorkflow], [Act.ActInItsOwnWindows], AtFirst.Asks, [], [YesLasts.Run],
            [Act.ActInTheUsersWindow, Act.ReachAProtectedApp], SetIn.AxWorkflow, Refusal.UsersHandsAlone, [AlertKind.Run]),
        // The runs the user starts, axHelp's for them among these. A yes lasts as long as the unlock of its database; with
        // the switch of the database (WorkflowSwitchId.UsersRunsUnasked) it stands, and counts while that is unlocked.
        new(PermissionId.FlowOwnWindowsLocked, "p.flow-own-locked", [Asker.LockedWorkflow], [Act.ActInItsOwnWindows], AtFirst.Asks, [YesLasts.UntilTakenBack],
            [YesLasts.Run, YesLasts.Time, YesLasts.Session], [Act.ReachAProtectedApp], SetIn.AxWorkflow, Refusal.UsersHandsAlone, [AlertKind.Run],
            RunsOf: RunStartedBy.TheUser),
        // The runs an AI starts, by a switch of their own (WorkflowSwitchId.AisRunsUnasked). A yes is for the one run.
        new(PermissionId.FlowOwnWindowsAi, "p.flow-own-ai", [Asker.LockedWorkflow], [Act.ActInItsOwnWindows], AtFirst.Asks, [YesLasts.UntilTakenBack],
            [YesLasts.Run], [Act.ReachAProtectedApp], SetIn.AxWorkflow, Refusal.UsersHandsAlone, [AlertKind.Run],
            RunsOf: RunStartedBy.AnAi),
        // For the workflow as it stood; a changed one asks again.
        new(PermissionId.FlowOpenWindows, "p.flow-open", [Asker.LockedWorkflow], [Act.ActInTheUsersWindow], AtFirst.Asks, [], [YesLasts.Session],
            [Act.GoPastAWindowsPermissions, Act.SendKeysToTheUsersWindow, Act.AskThatAskBeTurnedOn, Act.ReachAProtectedApp],
            SetIn.WhereItAsks, Refusal.UsersHandsAlone, [AlertKind.Run]),
        new(PermissionId.FlowEndsReader, "p.flow-end", [Asker.LockedWorkflow], [Act.EndTheScreenReaderOrAxKit], AtFirst.Asks, [], [YesLasts.Once], [],
            SetIn.WhereItAsks, Alerts: [AlertKind.EveryTime], EachTime: [Act.EndTheScreenReaderOrAxKit]),
        new(PermissionId.FlowLateTarget, "p.flow-late-target", [Asker.LockedWorkflow], [Act.ActOnALateTarget], AtFirst.Asks, [], [YesLasts.Once],
            [Act.GoPastAWindowsPermissions, Act.ReachAProtectedApp], SetIn.WhereItAsks, Refusal.UsersHandsAlone, [AlertKind.EveryTime],
            EachTime: [Act.ActOnALateTarget]),
        // Once for the whole run, each command named whole in the question; a script kept elsewhere at every run.
        new(PermissionId.FlowCommand, "p.flow-cmd", UsersWorkflows, [Act.RunACommandLine], AtFirst.Asks, [], [YesLasts.Run], [Act.RunWithTheNetworkOff],
            SetIn.WhereItAsks, Refusal.NetworkOff, [AlertKind.Run]),
        // The act is the start of the run.
        new(PermissionId.FlowClipboard, "p.flow-clip", UsersWorkflows, [Act.CopyToTheClipboard], AtFirst.ByTheUsersAct, [], [YesLasts.Run], [], SetIn.Nowhere),
        // The step stops, and the user puts the value in.
        new(PermissionId.FlowSecret, "p.flow-secret", [Asker.BuiltInWorkflow, Asker.OwnWorkflow, Asker.LockedWorkflow, Asker.OutsideWorkflow],
            [Act.ReadASecret], AtFirst.Closed, [], [], [Act.ReadASecret], SetIn.Nowhere, Refusal.UsersHandsAlone),
        // Accepted by the user's hands in axWorkflow it is their own, another asker.
        new(PermissionId.Draft, "p.draft", [Asker.OutsideWorkflow], [Act.RunAWorkflow, Act.RunAFunction], AtFirst.Closed, [], [],
            [Act.RunAWorkflow, Act.RunAFunction], SetIn.AxWorkflow, Refusal.AskerClosed),
        // For that run, in that window, with axKit's own steps, with Ask off too. What asks by hand still asks.
        new(PermissionId.BuiltInRun, "p.built-in-run", [Asker.BuiltInWorkflow], [Act.ActInTheUsersWindow], AtFirst.ByTheUsersAct, [], [YesLasts.Run],
            [Act.AnswerAQuestion], SetIn.Nowhere),
        // A built-in one alone, and only one offered.
        new(PermissionId.ProgramFlow, "p.program-flow", [Asker.Program], [Act.RunAWorkflow], AtFirst.Closed, [YesLasts.UntilTakenBack], [],
            [Act.RunTheUsersOwnWorkflow, Act.ReadAWorkflowsSteps, Act.ChangeAWorkflow, Act.GoPastAWindowsPermissions],
            SetIn.AxWorkflow, Refusal.AskerClosed),

        // ---- An MCP server's ----
        // For that exact line and one AI; a change asks again.
        new(PermissionId.ServerStart, "p.server-start", [Asker.McpServer], [Act.StartAServer], AtFirst.Asks, [], [YesLasts.UntilTakenBack], [],
            SetIn.AxAi, Alerts: [AlertKind.ServerStart]),
        // No door of its own: what its process asks is judged as a program's.
        new(PermissionId.ServerAsks, "p.server-ask", [Asker.McpServer], [Act.Anything], AtFirst.Closed, [], [], [Act.Anything],
            SetIn.Nowhere, Refusal.UsersHandsAlone, Decided: false),
    ];

    /// <summary>The lengths. What was given for a session or a time is held in memory alone and ends as the computer is left; what was given for good stays, on the computer where it was given and on no other (<see cref="FileId.Permissions"/>).</summary>
    public static readonly IReadOnlyList<YesRow> Lengths =
    [
        new(YesLasts.Once, false, EveryLeaving),
        new(YesLasts.Run, false, EveryLeaving),
        new(YesLasts.Conversation, false, EveryLeaving),
        new(YesLasts.Time, false, EveryLeaving),
        new(YesLasts.Session, false, EveryLeaving),
        new(YesLasts.App, true, []),
        new(YesLasts.AllOfAxKit, true, []),
        new(YesLasts.UntilTakenBack, true, []),
    ];

    /// <summary>The row of a permission.</summary>
    public static PermissionRow Of(PermissionId id) => Rows[(int)id];

    /// <summary>The row of a length.</summary>
    public static YesRow Of(YesLasts id) => Lengths[(int)id];

    /// <summary>
    /// What a row says of an act. It reads this row alone: who asks, the window's Ask and every other row the act needs
    /// are read beside it, and an answer given before is not counted. A row that asks for anything is read with
    /// <see cref="Act.Anything"/>.
    /// </summary>
    public static Verdict Read(PermissionRow row, Act act, PermissionNow now)
    {
        if (!row.Decided || !row.Asks.Contains(act) || row.Never.Contains(act) || (row.RunsOf is { } by && now.Run != by))
        {
            return Verdict.Refused;
        }

        if (row.Levels.Count > 0)
        {
            return ReadLevel(row, now);
        }

        return row.AtFirst switch
        {
            AtFirst.Given => Verdict.Goes,
            AtFirst.ByTheUsersAct => now.UsersAct ? Verdict.Goes : Verdict.Refused,
            AtFirst.AsksOnTheUsersAct => now.UsersAct ? Ask(row) : Verdict.Refused,
            AtFirst.Asks => CanStand(row) && now.Stands ? ReadStanding(row, act, now) : Ask(row),
            AtFirst.Closed => CanStand(row) && now.Stands ? ReadStanding(row, act, now) : Verdict.Refused,
            _ => Verdict.Refused,
        };
    }

    private static bool CanStand(PermissionRow row) => row.Stands.Count > 0 || row.Box is not null;

    /// <summary>A question only where the row says how long its answer lasts.</summary>
    private static Verdict Ask(PermissionRow row) => row.Answer.Count > 0 ? Verdict.Asked : Verdict.Refused;

    private static Verdict ReadStanding(PermissionRow row, Act act, PermissionNow now)
    {
        // Ask turned on is a door: the other rows say what goes.
        if (act == Act.Anything)
        {
            return Verdict.Asked;
        }

        if (row.EachTime.Contains(act))
        {
            return Ask(row);
        }

        var covered = now.Box && row.Box is { } box && box.Covers.Contains(act);
        return row.StillAsks.Contains(act) && !covered ? Ask(row) : Verdict.Goes;
    }

    /// <summary>At Read the row cannot tell a tool that only reads from another, so the use is asked. A level above Ask counts only while it stands.</summary>
    private static Verdict ReadLevel(PermissionRow row, PermissionNow now)
    {
        if (now.Level is not { } level || !row.Levels.Contains(level))
        {
            return Verdict.Refused;
        }

        return level switch
        {
            AiLevel.Ask => Ask(row),
            AiLevel.Read => now.Stands ? Ask(row) : Verdict.Refused,
            AiLevel.ReadAndControl or AiLevel.Allowed => now.Stands ? Verdict.Goes : Verdict.Refused,
            _ => Verdict.Refused,
        };
    }

    /// <summary>The table as a page of Markdown.</summary>
    public static string Page() => TablePage.Of(
        "The permissions of release 6",
        [
            "Permission", "Who asks", "What is asked", "At first", "It may stand", "One answer lasts", "Asked though it stands", "Its box covers",
            "The box may stand", "Asked every time", "Never given", "Levels", "Set in", "A program is told", "Answered with", "What it lets in is judged", "The runs of", "Decided",
        ],
        Rows.Select(row => (IReadOnlyList<string>)
        [
            row.Name,
            List(row.Askers),
            List(row.Asks),
            TablePage.Words(row.AtFirst),
            List(row.Stands),
            List(row.Answer),
            List(row.StillAsks),
            List(row.Box?.Covers ?? []),
            List(row.Box?.Stands ?? []),
            List(row.EachTime),
            List(row.Never),
            List(row.Levels),
            TablePage.Words(row.SetIn),
            row.Refused is { } refused ? TablePage.Words(refused) : "-",
            row.MasterPassword ? "the master password" : List(row.Alerts),
            row.LetsIn == LetsIn.Nothing ? "-" : TablePage.Words(row.LetsIn),
            row.RunsOf is { } by ? TablePage.Words(by) : "-",
            row.Decided ? "yes" : "not decided",
        ])) + "\n" + TablePage.Of(
        "How long each length is",
        ["Length", "Written down", "Ends as well at"],
        Lengths.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), row.Kept ? "yes" : "no", List(row.EndsAt)]));

    private static string List<T>(IReadOnlyList<T> values)
        where T : struct, Enum => values.Count == 0 ? "-" : string.Join(", ", values.Select(value => TablePage.Words(value)));
}
