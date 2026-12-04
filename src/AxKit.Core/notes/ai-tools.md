# AxKit.Core notes: The AI tools (docs/axKit/mcp.md MC-6, 2026-10-24)

- The lock-down of 2026-12-03 (mcp.md MC-7.0: a program that comes through axKit Tools does without a question only
  what views the window and what Ctrl+Z undoes in it). `ToolScope` with `ToolRun` and `ToolRunState`: the run over the
  flow of the code (`AsyncLocal`), Outside, Unasked, Allowed; `Run` is called in one place, the window base's
  `InToolRun`, and puts the earlier run back in a `finally`; a `ToolRun` says each refusal once (`Refused`) and keeps
  them (`Refusals`). It flows into `Task.Run`, an await and `BeginInvoke`, never into `Thread.UnsafeStart`, which the
  readers of a session use so that a reader started in a run is no part of it. `ToolDoor` with `Door`: `Check` (the
  refusal inside Unasked, null otherwise), `Skips` (a write that only keeps a read going, left out quietly, every
  path it would write named: in Unasked, or where `ToolPaths.Judge` refuses one in any run; the look at 6da8155d, L1)
  with `SkipsOwnFile` (the same for a file axKit makes for itself in its own folders: made in a run the user allowed),
  `SettingsCheck` and `SettingsClosed` (refuses in both runs through the tools), `QuestionCheck` (an answer to what a
  program asks the user, refused in both runs too: axClaude's stream, L1 of the second look at c48220bd, and every
  send to Claude Code while it waits on a question, L6 of the look at 6da8155d), the throwing doors `WriteFile`,
  `StartProgram`, `Network` and `SettingsRefused`, each as the exception its callers already catch, `WriteCheck` (the
  write's door as a refusal: every path a write changes, sources and destinations, is named, and each is judged by
  `ToolPaths.Judge`, all the rules, in both runs, the first refused with its rule's words; there is no write's door
  without its paths), `WriteOwnFile` (a file axKit writes for itself at a place it chose there: the file door alone, a
  closed list in `ToolDoorTests`; `SafeFile.WriteOwnText` with it; `IsAxKitPlace` is the judgement's rule 0),
  `PathCheck` (a path opened, listed or read, asked where it opens in both runs), `AppStart` (each path an app is
  started on judged first, the arguments before the first option, in both runs; a new window in Unasked only as
  `axkit_open` starts one without a question; such a start carries `ToolStartVariable`, and the new process judges
  its paths once more with `JudgedAgainAtStart` before anything opens, round 2) and `Exceptions`, the closed table of what passes, each with its
  reason. `ToolPaths`: the paths no tool reaches over the closed `Rules` (fourteen since the lock-down's round 2: the
  spellings, a stream, a device or any shape but a drive's and a share's, a network path, `.claude.json`,
  `.gitconfig`, `.gitmodules`, a `.config\git` folder, a `CLAUDE.md` or `CLAUDE.local.md` in any folder (Claude Code
  reads one in its folder and the folders below and above it; the capped recent list of Claude's folders went, the
  simplest hold), a place whose true path Windows does not give (`Unjudged`: fail closed), and a file with a second
  name, a hard link (`HardLink`)). `Judge` (the words) and `Judgement` (the rule and the words) are the one judgement
  every check calls: `RuleIn` on the path as given (pure; `RefusalIn` its words), a mapped network drive, then the
  path its links lead to (`Followed`, which reads each link's own target without following it and judges it by
  `LinkLeadsTo` before anything it names is opened, so a link to a share is refused without contacting the share)
  and the place Windows names for the opened handle (`FinalPath`: `CreateFileW` with backup semantics and the read of
  attributes alone, `GetFinalPathNameByHandleW` with a buffer grown to the length asked, `GetFileInformationByHandle`
  for the count of names; only "not found" walks up to the nearest existing parent, any other failure refuses), each
  by `RuleIn` (`JudgeIn` and `JudgementIn` take the folders, for the tests). `Folders` is a `Places` record (the
  settings folder, the local folder, the folder of the files Claude Code reads at its start, `AppPaths.ClaudeCodeFilesFolder`,
  which name the programs it starts; set to a test's own by `tests/Shared/TestToolPaths.cs`, so that no test reads the
  user's, and removed as the test process ends), `Resolve` (the one way a tool's
  text becomes the path a command opens: variables, `~`, a drive alone, made full against the window's folder) and
  `RefusalOfText` for the text of a command that takes a path, at the gate. Tests: `ToolDoorTests` (the doors in
  each state, every write and clipboard call of the sources at its write's door naming what it writes or judged,
  every program started with a path at the judgement or listed, the shared places of an open, one runtime check of
  each write helper in Unasked, a write through a junction, Claude Code's files by name, the run through a window's
  `BeginInvoke`, the one setter), `ToolPathsTests` (the rules over a table of spellings, the resolution, the test
  folders and their cache, junctions, a short name), `SettingsChangeTests` (M3: no window changes its settings
  outside the change's action), and `tools/outside-calls.ps1 -Check` for every program start and network request.

- `Mcp/McpAccess` with `McpSettings`, `McpAppSwitches` and `ToolsAccess` (mcp.md MC-6.1, the door per app of axKit
  Tools, 2026-12-03): each standard app's two switches, read and control, in `%APPDATA%\AxKit\mcp.json` as
  `{"apps": {verb: {read, control}}}`, every door closed without an entry. `AccessIn` gives an app's `ToolsAccess`
  (None, Read, ReadAndControl; control without read counts for nothing, a sensitive app or an unknown verb is None
  whatever the file says), `Of` the same read fresh, `AnyRead`/`AnyReadIn` and `AllAtLeast`; `ReadTurned` and
  `ControlTurned` are the two menu items' rule (control implies read: control on turns read on, read off turns control
  off); `With` and `WithAll` change the settings (a sensitive verb throws) and keep only standard apps' verbs, `Set`
  and `SetAll` write them through `Change`, which takes every entry of a sensitive app or of a verb no app has out at
  every write (`OnlyStandard`), one `SettingsFile.Change` each (AX-5.7). `McpSettings.Apps` is read entry by entry
  (`EachDoorAlone`, on the model of `Consent`'s `EachAgreementAlone`; the second look at 15d63a62, L5): an entry that
  does not read is null, costs itself alone and is left out at the next write; a value of `apps` that is no object
  fails the file's load as before; `StandardApps`; `Said` and `SaidForAll` the announcements; `Explanation` the one sentence of the
  explanation. The old file's `enabled` and `runCommands` have no member, so they are passed over and gone at the
  first write: no migration, every door closed after the update. A sensitive app's door is not here: it lives in its
  window's memory (`AxKit.Forms/AxKitForm.Mcp.cs`). The file is plain data (bundle AX-5.6, 2026-12-02): no seal, no
  key, no challenge. The switches are the permission (mcp.md MC-6.4, the maintainer's decision of 2026-12-02): pairing
  went, with the clients list (an old file's `clients` member is passed over), the hosts never paired, the pairing's
  answer and its words, Forget and the minute after a Deny; do not bring a per-client permission back here, since a
  program of this account can write to a window's pipe without the broker. Since 2026-11-27: `Change` throws
  `IOException` with `NotWritten` when nothing was written, so that no window says a change that was not written,
  or with `NoObject` when the file is empty or holds no JSON object (`HoldsNoObject`, read after `SettingsFile.Change`
  refused it; a file held by another program or unreadable stays `NotWritten`).
- `Mcp/McpPipeName` (MC-6.2, 2026-11-12): a window's pipe name after the user's prefix, the random digits, after
  "run", the run's mark and a dash in a test run (`AppPaths.RunMark`, which `OneAtATime` uses too); `SameKind`, the
  broker's filter, so that a run's broker never knocks on the user's windows. Tested in `McpPipeNameTests`.
- `Mcp/McpProtocol`: MCP's JSON-RPC as the broker speaks it, one line in, one line out, the tools from two functions;
  `Text` reads a string a client sent without trusting its type. `McpTool` and `McpResult`.
- `ClaudeCodeProgram` (axClaude FR-1.2, MC-6.8; from `AxClaude.Core/ClaudeLauncher` on its second use, 2026-11-09):
  where Claude Code is, `Candidates` (an explicit path alone, else `claude.exe` and `claude.cmd` in every full PATH
  folder, the installer's `.local\bin`, npm's folder; a PATH text can stand in for the process's in tests) and `Find`
  (the first that exists); `LineFor` (R-24, 2026-11-14), how it is started with a list of arguments, by every caller
  (axClaude's session and version, `AiRequest`, the registration): `SystemPrograms.LineFor` with `BatchAdvice` after
  a refusal. The run's guard (the second look at 3f36a19a, H3): while `AutomationEnvironment.NoRealClaudeVariable`
  names a run's folder, which a window run that is not live gives every process it starts, `LineFor` refuses any
  program outside that folder with `NotInRun`, logged as an error (the runner fails the step, `Run.ClaudeRefused`);
  `IsStandIn` is the rule. Every start of Claude Code goes through `LineFor`, so this is its one launcher's guard.
  Tested in `ClaudeCodeProgramTests`, `ClaudeCodeGuardTests`, `SystemProgramsTests` and `AiTests`. `NoBackgroundUpdateVariable`
  (2026-11-17) is Claude Code's variable against background updates: never set by an app, set by the two tools that
  start Claude Code for a check so that one run meets one version (`UpstreamTests`; docs/axKit/automation.md
  section 4).
- `Mcp/McpClaudeCode` (MC-6.8; the `--mcp-config` file's server has `alwaysLoad` since 2026-11-26, MC-6.9): the `claude mcp add` and `remove` command lines that register this AxKit.exe for every
  folder of the user; the window runs them on the Claude Code `ClaudeCodeProgram` finds (`AxKit.Forms/AiToolsSetup.cs`).
  Also MC-6.9's file for one start (`ConfigText`, `WriteConfig`, `SessionArguments`: while the tools are on and the user's own
  entry is not there), and since 2026-11-26 whether that entry is there: `UserFile` (Claude Code's `.claude.json`, in the
  home or `CLAUDE_CONFIG_DIR`) and `NamesServer` (the top-level `mcpServers` holds `axkit`; pure, never logs the text).
- `Mcp/McpTools`: the tools, `AppTools` (MC-8, 2026-11-11: the typed data tools of one app by its verb, and whether each changes something; axTask's three; never a sensitive app's), `AsksFirst` and `OpenMeans` (MC-6.5a, 2026-11-24: an app that runs a program, `Dispatch`'s `RunsAProgram`, every access layer, and since the lock-down of 2026-12-03 any app on a path, open only after the user's yes, asked by a window, `AxKitForm.McpAskToOpen`; a sensitive app is never opened by a tool: `OpenArguments` refuses it with `McpRun.Closed`; the list of three apps that stood here was replaced by `RunsAProgram` that day, point 7),
  and `OpenArguments`, the check of `axkit_open`'s app and path (the path through `Path.GetFullPath` first, since
  2026-11-27, and `PassesLink` split at both separators: with forward slashes the link check saw one part and passed
  it; `OpenWhere` shows the path with its hidden characters visible), and `StartOutcomeOf` with `StartOutcome` and
  `OpenNotKnown` (2026-11-27: what a window's answer to the broker's request to start an app says, opened, not started
  or not known; the broker starts the app itself only on not started, since a window that had taken the request up
  started the app a moment after the broker had). `Mcp/McpAudit` (one line a call, the arguments
  hashed; `Result` and, for a run, `RunResult`, which reads the window's answer: "done: ran" with the label the window
  matched only when it ran, else "asked the user", "not run" or "not known"; an `axkit_open` is "asked the user" when the app is asked first, `McpTools.OpenWasAsked`, and "not known" when the window did not say how the start ended, 2026-11-27). Since 2026-12-02 the window that answers a request writes its line (mcp.md MC-6.6): `OfRequest` gives the line's client, tool and result from the request and the window's own answer, and `Asker` the program at the pipe's other end as Windows names it (the program that started the broker when that end is axKit's own broker), a record and never a gate; the broker writes only what no window answered. `Requests` lists the requests a window answers and `LogName` names one for the app's log, any other first word "an unknown request", since it is whatever the connected program wrote (the look at 1d49fd6f, L2). The limit of ten calls a second went that day: it stood in the broker alone. The pipes and the broker are `AxKit.Forms`' (`McpChannel`, `McpBroker`); the pipe's access list, its owner check and its capped line are `UserPipe` (`notes/safety.md`).
- `Mcp/McpOffer` (MC-9, 2026-11-13): the pure rules of `axkit_offer_command`, a command an AI tool offers the user to run themselves in axClaude: `Refusal` (none, a control character or line break, too long), `Answers` (Explain first, then Yes, No and Copy), `AskName`, `AskText`, `ExplainText` with `Details`, `Line` (the `!` line), `MaxWaiting`, and `Shown` (2026-11-27: the command as the question and the explanation show it, every character that is neither seen nor heard, and every space that is not the plain one, written out by `DisplayText.VisibleCommand`; the reason and the breakdown likewise; the line sent and the copy are the command as offered). Since 2026-11-28 (the seventh review, K4) `Refusal` refuses a command that holds any character `DisplayText.HidesInCommand` finds: Claude Code takes such characters out of its prompt, so the line it would run is not the one the user heard; nothing of the offer runs. Since 2026-11-29 (the ninth review, L2) `Reason`, which makes the reason and a concern's words for the question and the /feedback line, writes out what `DisplayText.HidesInCommand` judges, as `VisibleCommand` does, after a control character became a blank, cut at 300 never inside a pair: the /feedback line holds nothing Claude Code takes out of its prompt. Since the tenth review of that day (L4) the cut comes after the codes are written, in front of a code it would split, and `ConcernLine`'s cut at 1500 keeps the same rule (`Cut`): until then 300 zero-width spaces made a reason of 2400 characters. Tested in `McpOfferTests`.
- `CommandNames` with `CommandName`, `CommandMatch` and `CommandResolution` (docs/axKit/user-workflows.md WF-1,
  2026-11-15): the one resolver of a command's canonical name, its label plain and, where two share it, the label with
  its menus as the palette lists it without its key ("Heading, Navigation, Next"). `Resolve` compares whole plain
  texts without regard to case, never searches (the palette's search is `Palette.Find`): a menu given, the label in
  those menus; else the label, and only when no label is the name, the whole line, so a label always wins; it gives
  the candidates as indexes (the commands that share an ambiguous name, at most five near an unknown one). `Line`,
  `CanonicalOf`, and `Refusal`, the checks' words; `McpRun.Find` keeps its own. Tested in `CommandNamesTests`.
- `CommandGate` with `CommandOrigin`, `CommandMark`, `CommandState`, `CommandVerdict`, `CommandAnswer` and `CommandRefusal` (docs/axKit/command-language.md section 3, CL-3.2, CL-4.9; 2026-11-16): the table of who may run a command as one pure function. `Decide(origin, mark, state)` answers a cell (runs, runs and is said, asks first, never with a reason code); `Window(origin, state)` is its first part, the conditions that need no command, for a caller that refuses before it reads the menus. `CommandState` holds the facts, each one something in a command's way, so a state with nothing set is a window at rest. The order inside `Window` and `Decide` for the AI tool is the order `AxKitForm.McpRunCommand` asked in before it called the gate, and decides which sentence a client gets when two conditions hold: change it only with the tests of the pairs. The gate holds no words: `McpRun.Refusal(why, appVerb, noticeTitle)` gives the AI tool's sentence for a code (`DialogShown`, `DeniedLately`, `NoticeShown` came from the window base unchanged), and throws for a code that path cannot get. Only the AI tool's path asks the gate; for the key, the menu, the palette, `do` and `choose` it is the description the tests hold (CL-4.9). `CommandMark` came from `AxKit.Forms/Command.cs`, unchanged, since the gate decides by it. `CommandGateTests`: one test per cell and condition, named after it, and two that read the document's section 3; a new origin or condition in the document needs its test, and a new origin in the enum its lines in the document.
- `Mcp/McpRun` with `McpCommandName` (MC-7, 2026-11-11): the pure rules of `axkit_window_run`, `Closed` (an app's door
  closed; a sensitive app's in its own words, which name its Session menu's items, `SessionOpen` and `SessionClose`)
  and `ControlOff` (an app's control off), `SecondCommand` (a command chosen inside a tool's run that the gate would
  not run for the tool without a question) with `SecondCommandRefusal(runner, mark, forAiTools)`, the gate's answer for
  such a click, which `AxKitForm.ClickFor` asks (null with no runner; the closing look at 54fc94be, L1), and
  `PaletteNotForTools` (the palette opened inside one; the second look at 15d63a62, H1), `AskRecorded` and
  `AskTitleIn` (what a sensitive window's recent actions keep of a tool's question: neither target nor text, the
  closing look at 54fc94be, L4, nor the name the tool gave itself, `SensitiveSpeaker` in its place, the closing look
  at 322f76d5, L3), `RunAnswer` and `GoneAnswer` (the run's answer as the pipe writes it, MC-7.1; a door closed while
  it listened keeps what ran with the refusal in `closed` and gives nothing of the window, and a sensitive window
  that closed gives nothing it said, the closing look at 322f76d5, L1; `WindowClosed`), `ControlTurnedOff` (a run asked
  of the user whose app's control went off before the yes), `Find` (since 2026-11-15 a call of `CommandNames.Resolve` and a switch over
  its match, in the tool's own four refusals word for word; the whole line too, MC-7.1), `Plain` (`CommandNames.Plain`),
  `Speaker` (Claude Code's own names matched whole, `ClaudeCodeNames`), `Said` ("Claude ran Word wrap"), `AskTitle`, `AskText` with `Names`, `ShownTarget` and `TargetRefusal` (MC-7.3: the question names what the command would act on, and a Run after the selection changed is refused, by `RunTarget`'s identity, never its shown words), `Chimes` (MC-7.5: one chime for a burst),
  and `IsUserBusy` with `UserBusy` (MC-7.8: no run in a window in front within 3 s of the user's last input) and
  `UserWasBusy` (the reason in `notRun` when the second check, as the run is taken up, stops it; 2026-11-16); the
  switch itself is the app's control in `McpAccess` (MC-7.2; Forget went with pairing, 2026-12-02). A run's text (MC-7.9, 2026-11-23): `TextRefusal` (one line, at most `TextLimit`
  characters), `Named` (the label with "with the text ..." for `Said`, `AskTitle`, `AskName`, `AskText`,
  `ExplainText`), and the answer's words `TextNotAsked` and `TextHidden`. Since 2026-11-27 the text is shown whole
  where the user decides (`WholeText` in `ExplainText`, and in `AskText` when it is longer than a name shows), and
  `ShownText` cuts it for a name, a title and `Said` with `MoreFollows` (", and more"), never with dots alone;
  `RequestWaits` is the refusal while the list of an AI's request waits for its answer (MC-7.3).
  The lock-down, round 2 (2026-12-03): what a command sends, as the question shows it (MC-7.3a), a `RunPayload` (the
  words heard and the raw text that goes, which the yes compares, never the words; the closing look at d24044ba,
  L1): `SentText` (the field's text whole, its count of lines first every time, "1 line: ...", an empty line of
  several "line 2 empty", a line's own "; line " spelled so that it never reads as a break; "an empty line"),
  `SentKey`, `SentCall`, `PutInField` (`NothingIntoField` without a line), `SentPaste` with `WindowNamed` (axClip's
  Paste: the window first, then the clip; the window's handle in the raw; M2), with `PayloadChanged` and
  `PayloadRefusal` for a payload that changed before the yes; `QuestionRecorded`, what the recent actions keep of a
  question, without its payload in every window (M3); `ProgramAsks` (the program's own question counts as the window
  asking); `HeardInFront` ("axTerminal, work: Clear transcript, run by Claude"), `NotHeard`, `NotTaken` and
  `NoLongerHeard` (the window in front did not take the words, before a typed tool's change and inside a run; L2),
  `ToolHeardLabel` and `FieldHeardLabel` (the words for a typed tool and a field's focus), `SaidMark` and
  `SaidInFront`, which the receiving window puts first ("axKit Tools: ..."; L6) (MC-7.5a); `SessionSwitchCloses`
  (the reason a session switch closes a sensitive door, by the name of Windows' reason, null for one that does not).
  `McpAccess.HeldAtDoor`, `McpAccess.DoorAnswers` (rows of a list, no letters), `McpAccess.DoorTitle`,
  `McpAccess.DoorDetails`, `McpAccess.DoorCancel`, `McpAccess.DoorName` and `McpAccess.HeldChanged` (with the count
  as it was, too: L7) are the words of a door's question, for a window that holds what a program could read (MC-4.6,
  axClip's history). All tested in `CommandPayloadTests`.
- `ClaudeCodeProgram`, the options of a run that obeys nothing of its folder (ai-help.md AH-2.6, 2026-11-16): `StrictMcpConfigOption`, `SettingsOption` (axClaude's `ClaudeCodeHooks.SettingsOption` is this one), `NoHooksSettings` (`{"disableAllHooks":true}`) and `WriteNoHooksSettings`, which writes the file when it holds anything else (through `SafeFile`, as `McpClaudeCode.WriteConfig` does, since 2026-11-27: whole or not at all). Always a file, never the JSON on the command line: `claude.cmd` is refused an argument with a double quote. A new option of Claude Code's that AxKit.Core passes goes here.
