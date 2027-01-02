namespace AxKit.Core.Contracts;

/// <summary>
/// The contract table of the permissions (src/AxKit.Core/notes/contracts.md): who may ask for what, how it stands at
/// first, how long it may stand, how long one answer lasts and what nothing can allow. An act with no row is the user's
/// hands' alone. A row changes only at the maintainer's yes.
/// </summary>
public static class PermissionTable
{
    private static readonly Asker[] Programs = [Asker.Program, Asker.Ai];

    private static readonly Asker[] AllButHands = [.. Enum.GetValues<Asker>().Where(asker => asker != Asker.Hands)];

    private static readonly Act[] RunActs = [Act.SendTextToTheWindowsProgram, Act.StartAProgram];

    /// <summary>The lengths a yes to one request has, unless the act is asked every time: what AnswersTo makes the answers of.</summary>
    private static readonly YesLasts[] Usual = [YesLasts.Once, YesLasts.Session, YesLasts.Time];

    private static readonly Act[] GraveActs = [Act.DeleteForGood, Act.EndAProgram, Act.ChangeWhatRunsLater, Act.ChangeAKeptCommandLine];

    private static readonly Leaving[] EveryLeaving = Enum.GetValues<Leaving>();

    /// <summary>What no asker but the user's hands does, but where a row below says so of one asker.</summary>
    public static readonly IReadOnlyList<Act> NoProgramDoes =
    [
        Act.ChangeAPermission, Act.AnswerAQuestion, Act.AnswerTheProgramsQuestion, Act.ReadASecret, Act.WriteASecret,
        Act.ReachAProtectedApp, Act.ReachAxKitsOwnFiles, Act.ReachAHiddenPlace, Act.SilenceWhatTellsOfAProgram, Act.SendAReport,
        Act.TakeAPicture, Act.UndoAChange, Act.ReadTheWordOfAQuestion,
    ];

    public static readonly IReadOnlyList<PermissionRow> Rows =
    [
        new(PermissionId.Hands, "p.hands", [Asker.Hands], [Act.Anything], AtFirst.Given, [], [], [], SetIn.Nowhere),
        new(PermissionId.NoProgram, "p.never", AllButHands, NoProgramDoes, AtFirst.Closed, [], [], NoProgramDoes, SetIn.Nowhere, Refusal.UsersHandsAlone),

        // ---- A window's own ----
        // On, it lets a request in, and the rows below say what of it. Each window protects itself by these rows whoever
        // asks, and what an AI's program was given outside axKit changes none of them (the maintainer, 2027-01-01). A program
        // finds only the windows it may read: one whose Ask or Read is off is in no list it is given, and a refusal names no
        // title. A tool that names no window is judged by what is set for all of axKit; the list of the apps has the public
        // facts of AppTable alone, never a state, a window or a title.
        new(PermissionId.AskOff, "p.off", [Asker.Program, Asker.Ai, Asker.WindowHelp, Asker.Help, Asker.LockedWorkflow],
            [Act.Anything], AtFirst.Closed, [YesLasts.Time, YesLasts.Session, YesLasts.App, YesLasts.AllOfAxKit], [], [Act.ReachAProtectedApp],
            SetIn.PermissionsForm, Refusal.Off, Window: WindowPermission.Ask, LetsIn: LetsIn.ByTheAskersRows),
        // What a program has read it may send on, and no question guards that: it is safe because a protected app reaches no
        // program and a secret is never read. What would bring into the window what Read did not reach, from the clipboard, a
        // file or another window, is asked as its own act.
        new(PermissionId.Read, "p.read", Programs, [Act.ReadTheWindow], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App, YesLasts.AllOfAxKit], Usual,
            [Act.ReadASecret, Act.ReadAnAccessSetting, Act.ReadATypedCommandLine],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.Read),
        new(PermissionId.Edit, "p.edit", Programs, [Act.ChangeWhatTheWindowHolds], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App, YesLasts.AllOfAxKit], Usual, [Act.WriteUnderTheUsersEdit],
            SetIn.PermissionsForm, Refusal.HeldByEdit, [AlertKind.Request], WindowPermission.EditHere),
        new(PermissionId.Save, "p.save", Programs, [Act.SaveTheWindowsFile], AtFirst.Asks, [], Usual, [Act.WriteUnderTheUsersEdit],
            SetIn.PermissionsForm, Refusal.HeldByEdit, [AlertKind.Request], StillAsks: [Act.SaveTheWindowsFile],
            Box: new(WindowPermission.EditHere, [Act.SaveTheWindowsFile], [YesLasts.Session, YesLasts.App])),
        // A change of the selection is a move too, since it says what the user's next command acts on (the assistant's).
        new(PermissionId.Focus, "p.focus", Programs, [Act.MoveTheUser, Act.ShowAPathOutsideItsFolder], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App], Usual, [Act.AnswerAQuestion],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.MoveMyFocus,
            EachTime: [Act.ShowAPathOutsideItsFolder]),
        // What it hands to another window is judged there by that window's own permissions. To open an app is asked each time,
        // since Send to my apps is never set for all of axKit.
        new(PermissionId.Send, "p.send", Programs, [Act.HandToAnotherWindow, Act.WriteAnotherFile, Act.OpenAnApp], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session, YesLasts.App], Usual, [Act.ReachAProtectedApp, Act.ReachAxKitsOwnFiles],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.SendToMyApps,
            StillAsks: [Act.WriteAnotherFile], Box: new(WindowPermission.SendToMyApps, [Act.WriteAnotherFile], [YesLasts.Session]),
            EachTime: [Act.OpenAnApp]),
        // The question shows the whole text. Every yes to a text that outlasts that one text takes the grave gesture
        // (AlertTable.IsGrave; the maintainer, 2027-01-01). The box is full trust: a shell reaches everything the user reaches. A web address is asked each
        // time, whole, and the box does not cover it (the maintainer, 2027-01-01). No start and no address is exempt: not an
        // access layer on the user's own folder, not one of the user's own list, not axKit's own fixed addresses. Unasked are
        // the interrupt and Escape to the window's own program, and a path under the window's folder that is only listed, read
        // or shown in axKit. That folder is the one the user's own hands last put the window on: a program's move of it widens
        // nothing, and a tool that names no window has none.
        new(PermissionId.Run, "p.run", Programs, [.. RunActs, Act.OpenAnAddress], AtFirst.Asks,
            [YesLasts.Time, YesLasts.Session], Usual, [Act.ComposeWhereEnterSends, Act.ReachAProtectedApp],
            SetIn.PermissionsForm, Refusal.UsersHandsAlone, [AlertKind.Request], WindowPermission.RunCommands,
            StillAsks: RunActs, Box: new(WindowPermission.RunCommands, RunActs, [YesLasts.Session]), EachTime: [Act.OpenAnAddress]),
        // The question shows the setting's name, its value now and the value asked.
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

        // ---- An AI's, in axAI, over the window's own. Closed is about what axAI itself hands over, and nothing else: what
        // the user gave the AI's program elsewhere is their choice. An AI's session is its conversation. ----
        new(PermissionId.AiTools, "p.tools-ai", [Asker.Ai], [Act.UseAxKitTools], AtFirst.Closed,
            [YesLasts.UntilTakenBack], [YesLasts.Once, YesLasts.Conversation, YesLasts.Time, YesLasts.UntilTakenBack], [Act.GoPastAWindowsPermissions],
            SetIn.AxAi, Refusal.AskerClosed, [AlertKind.AiTool], Levels: [AiLevel.Closed, AiLevel.Ask, AiLevel.Read, AiLevel.ReadAndControl]),
        // No level of reading: only the server says what a tool of its own does.
        new(PermissionId.AiServerTool, "p.server-tool", [Asker.Ai], [Act.UseAServersTool], AtFirst.Closed,
            [YesLasts.UntilTakenBack], [YesLasts.Once, YesLasts.Conversation, YesLasts.Time, YesLasts.UntilTakenBack], [],
            SetIn.AxAi, Refusal.AskerClosed, [AlertKind.AiTool], Levels: [AiLevel.Closed, AiLevel.Ask, AiLevel.Allowed]),
        // The lasting yes axAI keeps itself, in the AI's entry (FileId.AiStore), beside the one its program keeps where that
        // offers one (the maintainer, 2027-01-01; security rule SR-42). It is for exactly what was asked, the same tool and
        // the same command or file, and never for something like it; each answer it gives is a line in the text; taken back
        // there, the program's own list stays as it is, and axAI says so. An act that any row asks every time is never
        // under it: what the tool does is read beside the row (AnswersTo). The "always" takes the grave gesture. How two requests are compared is not designed, and waits for a second reader.
        new(PermissionId.AiOwnTool, "p.ai-own", [Asker.Ai], [Act.UseItsProgramsTool], AtFirst.Asks,
            [], [YesLasts.Once, YesLasts.Conversation, YesLasts.Time, YesLasts.UntilTakenBack], [Act.GoPastAWindowsPermissions],
            SetIn.AxAi, Refusal.AskerClosed, [AlertKind.OwnQuestion]),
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
        // window, and without it a yes that still lasts lets nothing in. It is a request like any other, with the usual answers,
        // and starts on a deny (the maintainer, 2027-01-01):
        // the yes lets axHelp into that one window for as long as it says, and Ask stays off for everybody else. A window in
        // use is refused at once, where one that is off raises the alert, so axHelp can tell the two apart. That is accepted:
        // it is axKit's own, local and protected, and learns only that the window is not to be asked now.
        new(PermissionId.HelpAsksForAsk, "p.axhelp-ask", [Asker.Help], [Act.AskThatAskBeTurnedOn], AtFirst.AsksOnTheUsersAct, [], Usual,
            [Act.ChangeAPermission, Act.ReachAProtectedApp, Act.ReachAWindowInUse, Act.AnswerAQuestion, Act.GoPastAWindowsPermissions], SetIn.WhereItAsks, Refusal.Off,
            [AlertKind.TurnOnAsk], LetsIn: LetsIn.NotDecided),
        // Where the window allows the command.
        new(PermissionId.HelpAnswersAhead, "p.axhelp-pre", [Asker.Help], [Act.AnswerACommandAhead], AtFirst.ByTheUsersAct, [], [YesLasts.Once],
            [Act.ReadASecret, Act.AnswerAQuestion, Act.GoPastAWindowsPermissions], SetIn.Nowhere, Refusal.UsersHandsAlone),
        // Typed in axHelp itself, which opens the sealed file itself, to read alone, and never reads it through a window. The
        // log names this consent for the password, as a kind of its own beside a yes for a session. Nothing in release 6 uses it.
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
        // Each of them rests in an encrypted database: a plain file never runs, and comes in as a draft (Draft). What a step
        // asks is its level (WorkflowStepTable), and a signature of the workflow is read there too.
        // The runs the user starts, axHelp's for them among these. A yes lasts as long as the unlock of its database; with
        // the switch of the database (WorkflowSwitchId.UsersRunsUnasked) it stands, and counts while that is unlocked.
        new(PermissionId.FlowOwnWindowsLocked, "p.flow-own-locked", [Asker.LockedWorkflow], [Act.ActInItsOwnWindows], AtFirst.Asks, [YesLasts.UntilTakenBack],
            [YesLasts.Run, YesLasts.Session, YesLasts.Time], [Act.ReachAProtectedApp], SetIn.AxWorkflow, Refusal.UsersHandsAlone, [AlertKind.Run],
            RunsOf: RunStartedBy.TheUser),
        // The runs an AI starts, by a switch of their own (WorkflowSwitchId.AisRunsUnasked). A yes is for the one run.
        new(PermissionId.FlowOwnWindowsAi, "p.flow-own-ai", [Asker.LockedWorkflow], [Act.ActInItsOwnWindows], AtFirst.Asks, [YesLasts.UntilTakenBack],
            [YesLasts.Run], [Act.ReachAProtectedApp], SetIn.AxWorkflow, Refusal.UsersHandsAlone, [AlertKind.Run],
            RunsOf: RunStartedBy.AnAi),
        // For the workflow as it stood; a changed one asks again.
        new(PermissionId.FlowOpenWindows, "p.flow-open", [Asker.LockedWorkflow], [Act.ActInTheUsersWindow], AtFirst.Asks, [], [YesLasts.Run, YesLasts.Session, YesLasts.Time],
            [Act.GoPastAWindowsPermissions, Act.SendKeysToTheUsersWindow, Act.AskThatAskBeTurnedOn, Act.ReachAProtectedApp],
            SetIn.WhereItAsks, Refusal.UsersHandsAlone, [AlertKind.Run]),
        // The fourth level of a workflow's steps.
        new(PermissionId.FlowEndsReader, "p.flow-end", [Asker.LockedWorkflow], [Act.EndTheScreenReaderOrAxKit, Act.DeleteForGood], AtFirst.Asks, [], [YesLasts.Once], [],
            SetIn.WhereItAsks, Alerts: [AlertKind.EveryTime], EachTime: [Act.EndTheScreenReaderOrAxKit, Act.DeleteForGood]),
        new(PermissionId.FlowLateTarget, "p.flow-late-target", [Asker.LockedWorkflow], [Act.ActOnALateTarget], AtFirst.Asks, [], [YesLasts.Once],
            [Act.GoPastAWindowsPermissions, Act.ReachAProtectedApp], SetIn.WhereItAsks, Refusal.UsersHandsAlone, [AlertKind.EveryTime],
            EachTime: [Act.ActOnALateTarget]),
        // Both are asked at the step itself, whole. The first is the same line or address at every run: the yes that is
        // remembered is for that exact one, given by the grave gesture (the maintainer, 2027-01-01), and a changed one asks
        // again; in whose runs it counts is WorkflowStepTable's. The second has a text filled in, or is a script
        // kept elsewhere: asked every time, in its last form, whatever switch of its database is on.
        new(PermissionId.FlowCommand, "p.flow-cmd", [Asker.LockedWorkflow], [Act.RunALineThatNeverChanges], AtFirst.Asks, [],
            [YesLasts.Run, YesLasts.Session, YesLasts.Time, YesLasts.UntilTakenBack], [Act.RunWithTheNetworkOff],
            SetIn.WhereItAsks, Refusal.NetworkOff, [AlertKind.Run]),
        new(PermissionId.FlowFilledIn, "p.flow-filled", [Asker.LockedWorkflow], [Act.RunALineThatCanChange], AtFirst.Asks, [], [YesLasts.Once],
            [Act.RunWithTheNetworkOff], SetIn.WhereItAsks, Refusal.NetworkOff, [AlertKind.Run], EachTime: [Act.RunALineThatCanChange]),
        // The act is the start of the run.
        new(PermissionId.FlowClipboard, "p.flow-clip", [Asker.LockedWorkflow], [Act.CopyToTheClipboard], AtFirst.ByTheUsersAct, [], [YesLasts.Run], [], SetIn.Nowhere),
        // The step stops, and the user puts the value in.
        new(PermissionId.FlowSecret, "p.flow-secret", [Asker.BuiltInWorkflow, Asker.LockedWorkflow, Asker.OutsideWorkflow],
            [Act.ReadASecret], AtFirst.Closed, [], [], [Act.ReadASecret], SetIn.Nowhere, Refusal.UsersHandsAlone),
        // What a window of the user's said, and only that window. It stands exactly while that window has the whole role
        // Delegate: its seven permissions, Ask, Read, Edit here, Move my focus, Send to my apps, Run commands and Change
        // settings, and the boxes of p.save, p.send and p.run. It is never asked for by itself.
        new(PermissionId.FlowHears, "p.flow-hears", [Asker.LockedWorkflow], [Act.HearTheUsersWindow], AtFirst.Closed, [YesLasts.Session], [],
            [Act.ReachAProtectedApp, Act.GoPastAWindowsPermissions], SetIn.PermissionsForm, Refusal.UsersHandsAlone, StandsWhile: ProgramRole.Delegate),
        // The user's act is the one the window was opened by, and the proof the closing token given then (the token is the
        // assistant's). An outside program is a new connection at every call and cannot be told from another, so it gets none,
        // and its window is as one the user opened. No program ends axKit by it.
        new(PermissionId.CloseItsOwn, "p.close-own", [Asker.Help, Asker.LockedWorkflow], [Act.CloseAWindowItOpened], AtFirst.ByTheUsersAct, [], [YesLasts.Once],
            [Act.EndTheScreenReaderOrAxKit], SetIn.Nowhere, Refusal.UsersHandsAlone),
        // Every plain file of a workflow is one, the user's own too. Accepted by the user's hands into an encrypted
        // database in axWorkflow it is their own, another asker.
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
        // For that exact line and one AI; a change asks again. Always takes the grave gesture (AlertKind.ServerStart), the other
        // answers the two Enters.
        new(PermissionId.ServerStart, "p.server-start", [Asker.McpServer], [Act.StartAServer], AtFirst.Asks, [], [.. Usual, YesLasts.UntilTakenBack], [],
            SetIn.AxAi, Alerts: [AlertKind.ServerStart]),
        // No door of its own: what its process asks is judged as a program's.
        new(PermissionId.ServerAsks, "p.server-ask", [Asker.McpServer], [Act.Anything], AtFirst.Closed, [], [], [Act.Anything],
            SetIn.Nowhere, Refusal.UsersHandsAlone, Decided: false),
    ];

    /// <summary>The roles, in the order they grow. In every one of them what is confirmed is still asked, and what no program does stays so.</summary>
    public static readonly IReadOnlyList<RoleRow> Roles =
    [
        new(ProgramRole.Requester, [WindowPermission.Ask], []),
        new(ProgramRole.Reader, [WindowPermission.Read], []),
        new(ProgramRole.Editor, [WindowPermission.EditHere], []),
        new(ProgramRole.Assistant, [WindowPermission.MoveMyFocus], [PermissionId.Save]),
        new(ProgramRole.Collaborator, [WindowPermission.SendToMyApps], []),
        new(ProgramRole.Operator, [WindowPermission.RunCommands], [PermissionId.Send]),
        new(ProgramRole.Delegate, [WindowPermission.ChangeSettings], [PermissionId.Run]),
    ];

    /// <summary>The lengths. What was given for a session or a time is one window's: a window opened from it starts with none, and nothing of it outlives the window. It is held in memory alone and ends as the computer is left; what was given for good stays, on the computer where it was given and on no other (<see cref="FileId.Permissions"/>).</summary>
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
    /// How long a role may be given: what everything it holds allows, read from the rows and never written a second time. The
    /// usual times are left out, as no place a role is set for (the assistant's).
    /// </summary>
    public static IReadOnlyList<YesLasts> StandsFor(ProgramRole role)
    {
        var held = Roles.Where(row => row.Id <= role).ToList();
        var allowed = held.SelectMany(row => row.Adds).Select(one => Rows.Single(row => row.Window == one).Stands)
            .Concat(held.SelectMany(row => row.AddsBoxesOf).Select(id => Of(id).Box!.Stands)).ToList();
        return [.. Enum.GetValues<YesLasts>().Where(length => length != YesLasts.Time && allowed.All(stands => stands.Contains(length)))];
    }

    /// <summary>
    /// The answers of the question an act is asked with, in order, and the one place they are made (the maintainer,
    /// 2027-01-01): deny once, deny for this session, allow once, allow for this session, allow for each of the usual times.
    /// It starts on the first; a grave alert alone on its yes. An act asked every time has the denies and allow once;
    /// "always" is there only where the row names it. Empty where no alert asks. Where the act is a tool,
    /// <paramref name="does"/> is what this use of it does, as far as that is known: if any of it is asked every time, the
    /// tool is too, and no yes given before answers it, axAI's own lasting one among them.
    /// </summary>
    public static IReadOnlyList<RequestAnswer> AnswersTo(PermissionRow row, Act act, params IReadOnlyList<Act> does)
    {
        if (row.Alerts.Count == 0 || row.Answer.Count == 0 || !row.Asks.Contains(act))
        {
            return [];
        }

        var eachTime = row.EachTime.Contains(act) || does.Any(AskedEveryTime);
        return
        [
            .. Enum.GetValues<RequestAnswer>().Where(answer => answer switch
            {
                RequestAnswer.DenyOnce or RequestAnswer.DenyForTheSession or RequestAnswer.AllowOnce => true,
                RequestAnswer.AllowForTheSession => !eachTime && (row.Answer.Contains(YesLasts.Session) || row.Answer.Contains(YesLasts.Conversation)),
                RequestAnswer.AllowForATime => !eachTime && row.Answer.Contains(YesLasts.Time),
                RequestAnswer.AllowAlways => !eachTime && row.Answer.Contains(YesLasts.UntilTakenBack),
                _ => false,
            }),
        ];
    }

    /// <summary>Whether some row asks this act every time, whoever asks.</summary>
    public static bool AskedEveryTime(Act act) => Rows.Any(row => row.EachTime.Contains(act));

    /// <summary>
    /// What a row says of an act. It reads this row alone: who asks, the window's Ask and every other row the act needs
    /// are read beside it, and a yes given before is not counted; a no for the session is. A row that asks for anything is
    /// read with <see cref="Act.Anything"/>.
    /// </summary>
    public static Verdict Read(PermissionRow row, Act act, PermissionNow now)
    {
        var said = ReadRow(row, act, now);
        return said == Verdict.Asked && now.DeniedForTheSession ? Verdict.Refused : said;
    }

    private static Verdict ReadRow(PermissionRow row, Act act, PermissionNow now)
    {
        if (!row.Decided || !row.Asks.Contains(act) || row.Never.Contains(act) || (row.RunsOf is { } by && now.Run != by))
        {
            return Verdict.Refused;
        }

        if (row.Levels.Count > 0)
        {
            return ReadLevel(row, now);
        }

        if (row.StandsWhile is { } role)
        {
            return CanStand(row) && now.Role == role ? ReadStanding(row, act, now) : Verdict.Refused;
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

    /// <summary>
    /// At Read reading goes and the rest is asked; until the tools are rows that say which of them only read, this row cannot
    /// tell one from another, so every use is asked. A level above Ask counts only while it stands.
    /// </summary>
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
            "The box may stand", "Asked every time", "Never given", "Levels", "Set in", "A program is told", "Answered with", "What it lets in is judged", "The runs of", "Stands while the window has the role", "Decided",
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
            row.StandsWhile is { } role ? TablePage.Words(role) : "-",
            row.Decided ? "yes" : "not decided",
        ])) + "\n" + TablePage.Of(
        "How long each length is",
        ["Length", "Written down", "Ends as well at"],
        Lengths.Select(row => (IReadOnlyList<string>)[TablePage.Words(row.Id), row.Kept ? "yes" : "no", List(row.EndsAt)]));

    /// <summary>The roles as a page of Markdown.</summary>
    public static string RolesPage() => TablePage.Of(
        "The roles of a program",
        ["Role", "Adds", "With the box of", "It may stand"],
        Roles.Select(row => (IReadOnlyList<string>)
            [TablePage.Words(row.Id), List(row.Adds), row.AddsBoxesOf.Count == 0 ? "-" : string.Join(", ", row.AddsBoxesOf.Select(id => Of(id).Name)), List(StandsFor(row.Id))]));

    private static string List<T>(IReadOnlyList<T> values)
        where T : struct, Enum => values.Count == 0 ? "-" : string.Join(", ", values.Select(value => TablePage.Words(value)));
}
