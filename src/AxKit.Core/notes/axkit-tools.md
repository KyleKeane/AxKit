# AxKit.Core notes: axKit Tools (docs/axKit/mcp.md MC-6)

- The lock-down (mcp.md MC-7.0: a program that comes through axKit Tools does without a question only
  what views the window and what Ctrl+Z undoes in it). `ToolScope` with `ToolRun` and `ToolRunState`: the run over the
  flow of the code (`AsyncLocal`), Outside, Unasked, Allowed; `Run` is called in one place, the window base's
  `InToolRun`, and puts the earlier run back in a `finally`; a `ToolRun` says each refusal once (`Refused`) and keeps
  them (`Refusals`). It flows into `Task.Run`, an await and `BeginInvoke`, never into `Thread.UnsafeStart`, which the
  readers of a session use so that a reader started in a run is no part of it. `ToolDoor` with `Door`: `Check` (the
  refusal inside Unasked, null otherwise), `Skips` (a write that only keeps a read going, left out quietly, every
  path it would write named: in Unasked, or where `ToolPaths.Judge` refuses one in any run)
  with `SkipsOwnFile` (the same for a file axKit makes for itself in its own folders: made in a run the user allowed),
  `SettingsCheck` and `SettingsClosed` (refuses in both runs through the tools), `QuestionCheck` (an answer to what a
  program asks the user, refused in both runs too: axChatCloud's stream, and every
  send to Claude Code while it waits on a question), the throwing doors `WriteFile`,
  `StartProgram`, `Network` and `SettingsRefused`, each as the exception its callers already catch, `WriteCheck` (the
  write's door as a refusal: every path a write changes, sources and destinations, is named, and each is judged by
  `ToolPaths.Judge`, all the rules, in both runs, the first refused with its rule's words; there is no write's door
  without its paths), `WriteOwnFile` (a file axKit writes for itself at a place it chose there: the file door alone, a
  closed list in `ToolDoorTests`; `SafeFile.WriteOwnText` with it; `IsAxKitPlace` is the judgement's rule 0, links
  followed, which the pipe asks off the window's thread, and `IsAxKitPlaceAsWritten` the same rule on the path as
  written (`ToolPaths.RuleIn`, no disk), which the window's thread and its title ask; a window holding such a place
  answers no verb, `McpRun.PlaceRefusal`, MC-7.0a), `ItemEdit` (`Changes.Apply` and `Undo` write past the file
  door, but in a run through the tools every path they change is judged first by all the rules, the first refused
  thrown with its rule's words),
  `PathCheck` (a path opened, listed or read, asked where it opens in both runs), `SensitiveFileCheck` (a file of a type a sensitive app opens is never handed to the program Windows has
  for it, in both runs: Windows may have axKit for it), `AppStart` (a sensitive app refused in both runs; each path an app is
  started on judged first, the arguments before the first option, in both runs; a new window in Unasked only as
  `axkit_open` starts one without a question; such a start carries `ToolStartVariable`, and the new process judges
  its paths once more with `JudgedAgainAtStart` before anything opens and keeps the mark as `StartedForTool`; a
  place the user's own hands did not name, the start's own place among them, is written by no recent list and no Recently closed, `KeepsRecent(namedForTool)`) and `Exceptions`, the closed table of what passes, each with its
  reason. `ToolPaths`: the paths no tool reaches over the closed `Rules` (fourteen: axKit's own
  folders, a `.claude` folder, a `.git` folder, `.mcp.json`, and beside them the spellings, a stream, a device or any shape but a drive's and a share's, a network path, `.claude.json`,
  `.gitconfig`, `.gitmodules`, a `.config\git` folder, a `CLAUDE.md` or `CLAUDE.local.md` in any folder (Claude Code
  reads one in its folder and the folders below and above it; refused in any folder, since a list of Claude's
  folders would be a capped recent list: the simplest hold), a place whose true path Windows does not give (`Unjudged`: fail closed), and a file with a second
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
  folders and their cache, junctions, a short name), `SettingsChangeTests` (no window changes its settings
  outside the change's action), and `tools/outside-calls.ps1 -Check` for every program start and network request.

- `Mcp/McpAccess` with `McpSettings`, `McpAppSwitches` and `ToolsAccess` (mcp.md MC-6.1, the door per app of axKit
  Tools): each standard app's two switches, read and control, in `%APPDATA%\AxKit\mcp.json` as
  `{"apps": {verb: {read, control}}}`, every door closed without an entry. `AccessIn` gives an app's `ToolsAccess`
  (None, Read, ReadAndControl; control without read counts for nothing, a sensitive app or an unknown verb is None
  whatever the file says), `Of` the same read fresh, `AnyRead`/`AnyReadIn` and `AllAtLeast`; `ReadTurned` and
  `ControlTurned` are the two menu items' rule (control implies read: control on turns read on, read off turns control
  off); `With` and `WithAll` change the settings (a sensitive verb throws) and keep only standard apps' verbs, `Set`
  and `SetAll` write them through `Change`, which takes every entry of a sensitive app or of a verb no app has out at
  every write (`OnlyStandard`), one `SettingsFile.Change` each (AX-5.7). A file that names an app twice in two
  spellings, or any setting twice, case aside, never reaches this class: `SettingsFile` reads it as unreadable
  (AX-5.3), every door closed, and `Change` refuses it with `NoObject`. A table built in memory can still hold two
  spellings, and `KeyOf` is its second holder: the door is the first entry's, read or not (`AccessIn`), and
  `OnlyStandard` keeps that entry alone, the other spellings taken out, so the entry written is the entry read
  (`McpTests`, the table in memory). `OnlyStandardAtStart`, called once by
  `Program.Start` before anything reads a door, takes out what no door is read from when a start first meets it: the
  file is read, and only when it holds an entry `OnlyStandard` takes out is it written, once, through `Change` with a
  change that does nothing more, so no door changes and a file without such an entry is never written. It throws
  nothing, since it runs before any app's handling of a failure: a failed write is the line `NotTakenOutAtStart`
  after `SettingsFile.Change`'s own line with the reason, a file whose content the reader throws on a line with the failure's type,
  a write made the line `TakenOutAtStart`; no line of its own names an entry or counts them (the file is read before
  the lock). A file that names a member twice is read with nothing in it, so nothing is taken out and nothing written,
  with no line of the start's own (the reading's line, once, names the member, `SettingsFile`; `McpAccessStartTests`).
  `McpSettings.Apps` is read entry by entry
  (`EachDoorAlone`, on the model of `Consent`'s `EachAgreementAlone`): an entry that
  does not read is null, costs itself alone and is left out at the next write; a value of `apps` that is no object
  fails the file's load; `StandardApps`; `Said` and `SaidForAll` the announcements; `Words` the three words of a
  door's state (its one caller outside the class is `McpBroker`'s `tools` member of `axkit_apps`); `TitleWithDoor` and
  `TitleWithoutDoor` the end of every window's title (bundle AX-9.6), one space and "(axKit Tools: <words>)", the one
  place that writes it: the first adds it and takes nothing off (it is given the app's own title), the second takes it
  off once and leaves any other end, a path's own parentheses among them, so that the one gives back what the other
  was given (`WindowTitleTests`); `Higher` the more open of two doors; `Explanation` the one sentence of the
  explanation. The old file's `enabled` and `runCommands` have no member, so they are passed over and gone at the
  first write: no migration, every door closed after the update. A sensitive app's door is not here: it lives in its
  window's memory (`AxKit.Forms/AxKitForm.Mcp.cs`). The file is plain data (bundle AX-5.6): no seal, no
  key, no challenge. The switches are the permission (mcp.md MC-6.4, the maintainer's decision of 2026-12-02): pairing
  went, with the clients list (an old file's `clients` member is passed over), the hosts never paired, the pairing's
  answer and its words, Forget and the minute after a Deny; do not bring a per-client permission back here, since a
  program of this account can write to a window's pipe without the broker. `Change` throws
  `IOException` with `NotWritten` when nothing was written, so that no window says a change that was not written,
  or with `NoObject` when the file is empty, holds no JSON object or names a setting twice (`SettingsFile.HoldsNoObject`, asked after
  `SettingsFile.Change` refused it, under the file's mutex; a file held by another program or unreadable, or a mutex
  not had, stays `NotWritten`; `McpAccessChangeTests`).
- `Mcp/McpPipeName` (MC-6.2): a window's pipe name after the user's prefix, the random digits, after
  "run", the run's mark and a dash in a test run (`AppPaths.RunMark`, which `OneAtATime` uses too); `SameKind`, the
  broker's filter, so that a run's broker never knocks on the user's windows. Tested in `McpPipeNameTests`.
- `Mcp/McpProtocol`: MCP's JSON-RPC as the broker speaks it, one line in, one line out, the tools from two functions;
  `Text` reads a string a client sent without trusting its type. `McpTool` and `McpResult`.
- `ClaudeCodeProgram` (axChatCloud FR-1.2, MC-6.8):
  where Claude Code is, `Candidates` (an explicit path alone, else `claude.exe` and `claude.cmd` in every full PATH
  folder, the installer's `.local\bin`, npm's folder; a PATH text can stand in for the process's in tests) and `Find`
  (the first that exists); `LineFor`, how it is started with a list of arguments, by every caller
  (axChatCloud's session and version, `AiRequest`, the registration): `SystemPrograms.LineFor` with `BatchAdvice` after
  a refusal. The run's guard: while `AutomationEnvironment.NoRealClaudeVariable`
  names a run's folder, which a window run that is not live gives every process it starts, `LineFor` refuses any
  program outside that folder with `NotInRun`, logged as an error (the runner fails the step, `Run.GuardRefused`, by `AutomationEnvironment.GuardRefusals`);
  `IsStandIn` is the rule. Every start of Claude Code goes through `LineFor`, so this is its one launcher's guard.
  `ChildEnvironment` and `SetEnvironment` are the environment of every such start: this process's without the
  `CLAUDE*` variables but `CLAUDE_CONFIG_DIR` (axChatCloud FR-1.3, AH-2.7, MC-6.8). `ClaudeCodeStartTests` holds the
  rule and reads the sources of `src` and `tools` (the probe and the recorder start the real Claude Code too): a file
  that makes a command line for Claude Code must give its start the environment.
  Tested in `ClaudeCodeProgramTests`, `ClaudeCodeGuardTests`, `SystemProgramsTests` and `AiTests`. `NoBackgroundUpdateVariable`
  is Claude Code's variable against background updates: never set by an app, set by the two tools that
  start Claude Code for a check so that one run meets one version (`UpstreamTests`; docs/axKit/automation.md
  section 4).
- `Mcp/McpClaudeCode` (MC-6.8; the `--mcp-config` file's server has `alwaysLoad`, MC-6.9): the `claude mcp add` and `remove` command lines that register this AxKit.exe for every
  folder of the user; the window runs them on the Claude Code `ClaudeCodeProgram` finds (`AxKit.Forms/AxKitToolsSetup.cs`).
  Also MC-6.9's file for one start (`ConfigText`, `WriteConfig`, `SessionArguments`: while the tools are on and the user's own
  entry is not there), and whether that entry is there: `UserFile` (Claude Code's `.claude.json`, in the
  home or `CLAUDE_CONFIG_DIR`) and `NamesServer` (the top-level `mcpServers` holds `axkit`; pure, never logs the text).
- `Mcp/McpTools`: the tools, `AppTools` (MC-8: the typed data tools of one app by its verb, and whether each changes something; axList's three; never a sensitive app's), `AsksFirst` and `OpenMeans` (MC-6.5a: an app that runs a program, `Dispatch`'s `RunsAProgram`, every access layer, and, under the lock-down (MC-7.0), any app on a path, open only after the user's yes, asked by a window, `AxKitForm.McpAskToOpen`; a sensitive app is never opened by a tool: `OpenArguments` refuses it with `McpRun.Closed`),
  and `OpenArguments`, the check of `axkit_open`'s app and path (the path through `Path.GetFullPath` first,
  and `PassesLink` split at both separators: split at one, with forward slashes the link check would see one part and pass
  it; `OpenWhere` shows the path with its hidden characters visible), `StartRefusal` with `StartWaitsForUser` (MC-6.5:
  no app is started within 3 s of the user's last key or mouse move, whichever window is in front, since the new
  window comes to the front; asked by the window that starts it and by the broker before a start of its own), `DroppedInMinute` (MC-7.3: the line
  axChatCloud writes when it drops the requests in its own line inside the minute after the user's No, ending with `McpRun.DeniedLately`), and `StartOutcomeOf` with `StartOutcome` and
  `OpenNotKnown` (what a window's answer to the broker's request to start an app says, opened, not started,
  not known, or not started because the user is working, `UserWorking`, a final answer the broker hands back and
  follows with no start of its own; the broker starts the app itself only on not started, since a window that has taken the request up
  may be starting the app, and a start of the broker's too would open it twice), and `RequestNotKnown`, the same
  answer for any other request the window took up and did not finish in time, a typed data tool's included, and for
  one the broker wrote and got no answer to in its time (`NoAnswer`, with `NotAnswered` for a request that never
  went; MC-6.3), which `McpAudit.Result`
  writes "not known" as it writes an open's. `Mcp/McpAudit` (one line a call, the arguments
  hashed; `Append` rolls and appends under the file's mutex, `MutexName`, waiting `MutexWaitMilliseconds` at most and
  then writing the line to the app's own log instead, MC-6.6, so two windows at once lose no line and never both roll; `Result` and, for a run, `RunResult`, which reads the window's answer: "done: ran" with the label the window
  matched only when it ran, else "asked the user", "not run" or "not known"; an `axkit_open` is "asked the user" when the app is asked first, `McpTools.OpenWasAsked`, and "not known" when the window did not say how the start ended); a sensitive window's line holds none of its words: a refusal by the gate's name for it, `McpRun.RefusalKind`, "refused or failed (Notice)", and an entry of a list of the user's things by its number, `RecentActions.LabelOrEntryNumber`, MC-4.6; the `sensitive` argument of `Result`, `RunResult` and `OfRequest` has no default, so that every caller says which window it is). The window that answers a request writes its line (mcp.md MC-6.6): `OfRequest` gives the line's client, tool and result from the request and the window's own answer, and `Asker` the program at the pipe's other end as Windows names it (the program that started the broker when that end is axKit's own broker), a record and never a gate; the broker writes only what no window answered. `Requests` lists the requests a window answers and `LogName` names one for the app's log, any other first word "an unknown request", since it is whatever the connected program wrote. There is no limit of calls a second: a limit would stand in the broker alone. The pipes and the broker are `AxKit.Forms`' (`McpChannel`, `McpBroker`); the pipe's access list, its owner check and its capped line are `UserPipe` (`notes/safety.md`).
- The request path's words and limits (MC-7.3) are `McpRun`'s: `Label`, `ReachWindow`, `Start` and `MaxWaiting`.
- `Mcp/RequestWait` with `RequestArrival`, `RequestShowing` and `RequestWaitEnd` (MC-7.3b, the maintainer's word of
  2026-12-20): whether an AI assistant's request waits behind the message being typed, one at a time. `Typing(inFront,
  fieldActive, field)` is the one meaning of a message being typed (the window in front, the field showing and active,
  more than blanks in it), which axChatCloud's bells of a reply arriving while typing read too (its SPEC.md FR-7.3c);
  `Arrives(typing)` answers Show (the window behind, another control active, a field empty or of blanks), Waits
  (and holds it) or Behind (one waits already: the second is not shown, the gate refuses it before); `Show` and `End`
  let it go, true only when one waited. Its words are fixed and name the kind alone, from `QuestionOpening.Kind`:
  `WaitingWords` ("Automation request waiting", never "Attention"), `ShownRecord` and `EndedRecord` for the log under
  `LogStart` and the recent actions, never the request's text. No setting and no time. Used by `AxKit.Forms`'
  `ConversationForm.Requests.cs`; tested in `RequestWaitTests`.
- `Mcp/MessageWaits` (MC-6.5, the maintainer's decision of 2026-12-21): whether a message of the user's waits in a
  conversation window, the state's `messageWaits`, which the assistant reads before a rebuild or a clear. Three facts
  (`InField`, `Queued`, `OwedSend`), made by `Of(field, queued, owedSend)`, which asks the field's text only whether it
  holds more than blanks and keeps nothing of it (an owed message is the field's text, so it is not said twice); `Words`
  gives the fixed words in one order, joined by `Joiner`: `OwedSendWords`, `InFieldWords`, `QueuedWords(count)`, or
  `NothingWords` when nothing waits. Read by `AxKit.Forms`' `ConversationForm.WaitingMessages`; tested in
  `MessageWaitsTests`, a marker typed into the field nowhere in the words.
- `CommandNames` with `CommandName`, `CommandMatch` and `CommandResolution` (docs/axKit/user-workflows.md WF-1):
  the one resolver of a command's canonical name, its label plain and, where two share it, the label with
  its menus as the palette lists it without its key ("Heading, Navigation, Next"). `Resolve` compares whole plain
  texts without regard to case, never searches (the palette's search is `Palette.Find`): a menu given, the label in
  those menus; else the label, and only when no label is the name, the whole line, so a label always wins; it gives
  the candidates as indexes (the commands that share an ambiguous name, at most five near an unknown one). `Line`,
  `CanonicalOf`, and `Refusal`, the checks' words; `McpRun.Find` keeps its own. Tested in `CommandNamesTests`.
- `CommandGate` with `CommandOrigin`, `CommandMark`, `CommandState`, `CommandVerdict`, `CommandAnswer` and `CommandRefusal` (docs/axKit/command-language.md section 3, CL-3.2, CL-4.9): the table of who may run a command as one pure function. `Decide(origin, mark, state)` answers a cell (runs, runs and is said, asks first, never with a reason code); `Window(origin, state)` is its first part, the conditions that need no command, for a caller that refuses before it reads the menus; `Question(state)` is that part for axKit Tools with the minute after a No, for what a program puts before the user that is no command's question (`axkit_open`'s question, a drafted report). `CommandState` holds the facts, each one something in a command's way, so a state with nothing set is a window at rest. The order inside `Window` and `Decide` for axKit Tools (`CommandOrigin.ToolCaller`) decides which sentence a client gets when two conditions hold: change it only with the tests of the pairs. The gate holds no words: `McpRun.Refusal(why, appVerb, noticeTitle)` gives the sentence of axKit Tools for a code (`DialogShown`, `DeniedLately`, `NoticeShown` among them), and throws for a code that path cannot get. Only the path of axKit Tools asks the gate; for the key, the menu, the palette, `do` and `choose` it is the description the tests hold (CL-4.9). `CommandMark` is here and not in `AxKit.Forms/Command.cs`, since the gate decides by it. `CommandGateTests`: one test per cell and condition, named after it, and two that read the document's section 3; a new origin or condition in the document needs its test, and a new origin in the enum its lines in the document.
- `Mcp/McpRun` with `McpCommandName` (MC-7): the pure rules of `axkit_window_run`, `Closed` (an app's door
  closed; a sensitive app's in its own words, which name its Session menu's items, `SessionOpen` and `SessionClose`)
  and `ControlOff` (an app's control off), `SecondCommand` (a command chosen inside a tool's run that the gate would
  not run for the tool without a question) with `SecondCommandRefusal(runner, mark, forAxKitTools)`, the gate's answer for
  such a click, which `AxKitForm.ClickFor` asks (null with no runner), and
  `PaletteNotForTools` (the palette opened inside one), `AskRecorded` and
  `AskTitleIn` (what a sensitive window's recent actions keep of a tool's question: neither target nor text,
  nor the name the tool gave itself, `SensitiveSpeaker` in its place, and a command that is an entry of a list of
  the user's things by its number under its menus, `RecentActions.LabelOrEntryNumber`), `RunAnswer` and `GoneAnswer` (the run's answer as the pipe writes it, MC-7.1; a door closed while
  it listened keeps what ran with the refusal in `closed` and gives nothing of the window, and a sensitive window
  that closed gives nothing it said; `WindowClosed`), `ControlTurnedOff` (a run asked
  of the user whose app's control went off before the yes), `Find` (a call of `CommandNames.Resolve` and a switch over
  its match, in the tool's own four refusals word for word; the whole line too, MC-7.1), `Plain` (`CommandNames.Plain`),
  `Label` (what every request's name, title and explanation starts with: "Automation request", the kind's word of
  the one table, `QuestionOpening.AutomationKind`; "Command offer" before 2026-12-20),
  `Speaker` (Claude Code's own names matched whole, `ClaudeCodeNames`), `Said` ("Claude ran Word wrap"), `AskTitle`, `AskText` with `Names`, `ShownTarget`, `TargetWhole` and `TargetRefusal` (MC-7.3: the question names what the command would act on, cut at 200 characters in the list's name and the notice with how many more there are for a target of several things, `RunTarget.Names`, and whole in the explanation, one name a line; a Run after the selection changed is refused, by `RunTarget`'s identity, never its shown words), `Chimes` (MC-7.5: one chime for a burst),
  and `IsUserBusy` with `UserBusy` (MC-7.8: no run in a window in front within 3 s of the user's last input) and
  `UserWasBusy` (the reason in `notRun` when the second check, as the run is taken up, stops it); the
  switch itself is the app's control in `McpAccess` (MC-7.2). A run's text (MC-7.9): `TextRefusal` (one line, at most `TextLimit`
  characters), `Named` (the label with "with the text ..." for `Said`, `AskTitle`, `AskName`, `AskText`,
  `ExplainText`), and the answer's words `TextNotAsked` and `TextHidden`. The text is shown whole
  where the user decides (`WholeText` in `ExplainText`, and in `AskText` when it is longer than a name shows), and
  `ShownText` cuts it for a name, a title and `Said` with `MoreFollows` (", and more"), never with dots alone;
  `OnItsOwnLine` is what every text not axKit's own goes through where it starts a line of `ExplainText`, `AskText`
  or `TargetWhole` (who asks, the command's name, the run's text, what it sends, the target and each selected
  thing), and the call's input in axChatCloud's explanation of Claude Code's permission question (`StreamAsking.ExplainText`, one text): a line that `MarkdownBlocks` would read as a heading or as the start of a code block or of a comment gets
  its first character written as its code ("‹U+0023› Notes"), and a line of only = or only - gets it only under a
  line with words in the text given (the selected things go in as one text, so the second and later are judged
  under the one above; a first line is put under a blank line by every caller and underlines nothing, so "---"
  alone stays "---"). So the headings the notice's heading keys find in the explanation are axKit's own, the seven
  of `ExplainText` at most (two of them only with a text and with something sent), and after them "When it was
  asked", which axTerminal adds to a request held behind its screen view (`AxTerminal.Core`'s
  `ScreenView.AskedWhileExplanation`); the notice's text has none. A new line of either text that starts with such
  a text goes through it too (`McpTests`, the test of the explanation's headings); never in `WholeText`, which also
  gives a text inside a sentence;
  `RequestWaits` is the refusal while the list of an AI's request waits for its answer (MC-7.3).
  Under the lock-down, what a command sends, as the question shows it (MC-7.3a), is a `RunPayload` (the
  words heard and the raw text that goes, which the yes compares, never the words): `SentText` (the field's text whole, its count of lines first every time, "1 line: ...", an empty line of
  several "line 2 empty", a line's own "; line " spelled so that it never reads as a break; for an empty field
  `EmptyLine`, "an empty line, Enter alone, which runs or answers whatever the program's line holds now", axTerminal's
  alone, whose send and question both judge the field by `ShellTexts.FieldSends`), `SentOrNothing` (a send that takes
  nothing from a field of blanks alone, axChatCloud's, axChatLocal's and axCalc's: `NothingFromField`, the field's text
  the raw), `SentKey`, `SentCall`, `PutInField` (`NothingIntoField` without a line), `PutTemplateInField` (a conversation
  window's template, the field as it would be; `NoFieldForTemplate`, `TemplateClipboardLeftEmpty`, said before the
  field's text, and after `EmptyLine` where the field stays empty, so that the name's cut at 200 characters leaves
  the empty line's words whole; the field's text with the template in the place of its selection is `TextTemplate.Into`), `TakesBack`
  (an item window's Undo: the newest step's own words, `NothingToTakeBack` without one), `SentPaste` with `WindowNamed` (axClipboard's
  Paste: the window first, then the clip; the window's handle in the raw; `NothingFromClip` for an empty clip, which axClipboard never keeps), with `PayloadChanged` and
  `PayloadRefusal` for a payload that changed before the yes; `QuestionRecorded`, what the recent actions keep of a
  question, without its payload in every window; `ProgramAsks` (the program's own question counts as the window
  asking); `HeardInFront` ("axTerminal, work: Bookmark this line, run by Claude"; a sensitive window by its app's
  name alone, an entry by its menus and number, and who ran it as `SensitiveSpeaker` inside a sentence (`AiCaution.InLine`), "axChatLocal: Session,
  Saved connections, entry 1, run by an AI assistant"), `NotHeard`, `NotTaken` and
  `NoLongerHeard` (the window in front did not take the words, before a typed tool's change and inside a run),
  `ToolHeardLabel` and `FieldHeardLabel` (the words for a typed tool and a field's focus), `SaidMark` and
  `SaidInFront`, which the receiving window puts first ("axKit Tools: ...") (MC-7.5a); `SessionSwitchCloses`
  (the reason a session switch closes a sensitive door, by the name of Windows' reason, null for one that does not)
  and `PowerModeCloses` (the same for a change of the computer's power: the sleep alone), which axPass's locks read too;
  `SaidBound` and `SaidAfter` (what a window's `said` hands over: only what was said after a sensitive window's door
  opened or a standard one's switches last changed, never at that moment, security rule SR-34; `McpChannel.Said`
  asks them).
  `McpAccess.HeldAtDoor`, `McpAccess.DoorAnswers` (rows of a list, no letters), `McpAccess.DoorTitle`,
  `McpAccess.DoorDetails`, `McpAccess.DoorCancel`, `McpAccess.DoorName` and `McpAccess.HeldChanged` (with the count
  as it was, too) are the words of a door's question, for a window that holds what a program could read (MC-4.6,
  axClipboard's history). All tested in `CommandPayloadTests`.
- `ClaudeCodeProgram`, the options of a run that obeys nothing of its folder (ai-help.md AH-2.6): `StrictMcpConfigOption`, `SettingsOption`, `NoHooksSettings` (`{"disableAllHooks":true}`) and `WriteNoHooksSettings`, which writes the file when it holds anything else (through `SafeFile`, as `McpClaudeCode.WriteConfig` does: whole or not at all). Always a file, never the JSON on the command line: `claude.cmd` is refused an argument with a double quote. A new option of Claude Code's that AxKit.Core passes goes here.
