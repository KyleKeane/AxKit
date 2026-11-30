# AxKit.Core notes: The AI tools (docs/axKit/mcp.md MC-6, 2026-10-24)

- `Mcp/McpAccess` with `McpSettings` and `McpClient`: the bundle's one setting in `%APPDATA%\AxKit\mcp.json` (off
  until the user turns it on, the paired clients by their program file), read again at every connection; the key in
  `%LOCALAPPDATA%\AxKit\mcp.key` through `UserSecret`, `NewChallenge`, `Proof` and `Proves` (HMAC-SHA256). The HMAC, the comparison and the key file's reading are `SettingsSeal`'s since 2026-11-16 (`notes/safety.md`); the file, the key and the seal's value are as they were. Since 2026-11-27: `Write` (what `SetEnabled`, `SetRunCommands`, `ForgetAll` and `Pair` save through) throws `IOException` with `NotWritten` when the save passed the file over, so that no window says a change that was not written, and gives the save the file's check and the re-seal as `AiSettings.Save` does; `PairingOf` with `PairingAnswer` reads a window's answer to the pairing request (only an answer that says `allowed` is the user's; none at all is `NoAnswer`, with `WindowDidNotAnswer` and no hold); `NoWindowToAllowIn` and `PairingAsks` are the words, the program's path through `DisplayText`.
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
  a refusal. Tested in `ClaudeCodeProgramTests`, `SystemProgramsTests` and `AiTests`. `NoBackgroundUpdateVariable`
  (2026-11-17) is Claude Code's variable against background updates: never set by an app, set by the two tools that
  start Claude Code for a check so that one run meets one version (`UpstreamTests`; docs/axKit/automation.md
  section 4).
- `Mcp/McpClaudeCode` (MC-6.8; the `--mcp-config` file's server has `alwaysLoad` since 2026-11-26, MC-6.9): the `claude mcp add` and `remove` command lines that register this AxKit.exe for every
  folder of the user; the window runs them on the Claude Code `ClaudeCodeProgram` finds (`AxKit.Forms/AiToolsSetup.cs`).
  Also MC-6.9's file for one start (`ConfigText`, `WriteConfig`, `SessionArguments`: while the tools are on and the user's own
  entry is not there), and since 2026-11-26 whether that entry is there: `UserFile` (Claude Code's `.claude.json`, in the
  home or `CLAUDE_CONFIG_DIR`) and `NamesServer` (the top-level `mcpServers` holds `axkit`; pure, never logs the text).
- `Mcp/McpTools`: the tools, `AppTools` (MC-8, 2026-11-11: the typed data tools of one app by its verb, and whether each changes something; axTask's three), `NeverRead` (axPass, axClip), `StartsAProgram` (axClaude, axTerminal) with `AsksFirst` and `OpenMeans` (MC-6.5a, 2026-11-24: those two and axTask on a folder open only after the user's yes, asked by a window, `AxKitForm.McpAskToOpen`),
  and `OpenArguments`, the check of `axkit_open`'s app and path (the path through `Path.GetFullPath` first, since
  2026-11-27, and `PassesLink` split at both separators: with forward slashes the link check saw one part and passed
  it; `OpenWhere` shows the path with its hidden characters visible), and `StartOutcomeOf` with `StartOutcome` and
  `OpenNotKnown` (2026-11-27: what a window's answer to the broker's request to start an app says, opened, not started
  or not known; the broker starts the app itself only on not started, since a window that had taken the request up
  started the app a moment after the broker had). `Mcp/McpAudit` (one line a call, the arguments
  hashed; `Result` and, for a run, `RunResult`, which reads the window's answer: "done: ran" with the label the window
  matched only when it ran, else "asked the user", "not run" or "not known"; an `axkit_open` is "asked the user" when the app is asked first, `McpTools.OpenWasAsked`, and "not known" when the window did not say how the start ended, 2026-11-27) and `McpRate` (ten calls a second). The pipes and the broker are `AxKit.Forms`' (`McpChannel`, `McpBroker`).
- `Mcp/McpOffer` (MC-9, 2026-11-13): the pure rules of `axkit_offer_command`, a command an AI tool offers the user to run themselves in axClaude: `Refusal` (none, a control character or line break, too long), `Answers` (Explain first, then Yes, No and Copy), `AskName`, `AskText`, `ExplainText` with `Details`, `Line` (the `!` line), `MaxWaiting`, and `Shown` (2026-11-27: the command as the question and the explanation show it, every character that is neither seen nor heard, and every space that is not the plain one, written out by `DisplayText.VisibleCommand`; the reason and the breakdown likewise; the line sent and the copy are the command as offered). Since 2026-11-28 (the seventh review, K4) `Refusal` refuses a command that holds any character `DisplayText.HidesInCommand` finds: Claude Code takes such characters out of its prompt, so the line it would run is not the one the user heard; nothing of the offer runs. Since 2026-11-29 (the ninth review, L2) `Reason`, which makes the reason and a concern's words for the question and the /feedback line, writes out what `DisplayText.HidesInCommand` judges, as `VisibleCommand` does, after a control character became a blank, cut at 300 never inside a pair: the /feedback line holds nothing Claude Code takes out of its prompt. Since the tenth review of that day (L4) the cut comes after the codes are written, in front of a code it would split, and `ConcernLine`'s cut at 1500 keeps the same rule (`Cut`): until then 300 zero-width spaces made a reason of 2400 characters. Tested in `McpOfferTests`.
- `CommandNames` with `CommandName`, `CommandMatch` and `CommandResolution` (docs/axKit/user-workflows.md WF-1,
  2026-11-15): the one resolver of a command's canonical name, its label plain and, where two share it, the label with
  its menus as the palette lists it without its key ("Heading, Navigation, Next"). `Resolve` compares whole plain
  texts without regard to case, never searches (the palette's search is `Palette.Find`): a menu given, the label in
  those menus; else the label, and only when no label is the name, the whole line, so a label always wins; it gives
  the candidates as indexes (the commands that share an ambiguous name, at most five near an unknown one). `Line`,
  `CanonicalOf`, and `Refusal`, the checks' words; `McpRun.Find` keeps its own. Tested in `CommandNamesTests`.
- `CommandGate` with `CommandOrigin`, `CommandMark`, `CommandState`, `CommandVerdict`, `CommandAnswer` and `CommandRefusal` (docs/axKit/command-language.md section 3, CL-3.2, CL-4.9; 2026-11-16): the table of who may run a command as one pure function. `Decide(origin, mark, state)` answers a cell (runs, runs and is said, asks first, never with a reason code); `Window(origin, state)` is its first part, the conditions that need no command, for a caller that refuses before it reads the menus. `CommandState` holds the facts, each one something in a command's way, so a state with nothing set is a window at rest. The order inside `Window` and `Decide` for the AI tool is the order `AxKitForm.McpRunCommand` asked in before it called the gate, and decides which sentence a client gets when two conditions hold: change it only with the tests of the pairs. The gate holds no words: `McpRun.Refusal(why, appVerb, noticeTitle)` gives the AI tool's sentence for a code (`DialogShown`, `DeniedLately`, `NoticeShown` came from the window base unchanged), and throws for a code that path cannot get. Only the AI tool's path asks the gate; for the key, the menu, the palette, `do` and `choose` it is the description the tests hold (CL-4.9). `CommandMark` came from `AxKit.Forms/Command.cs`, unchanged, since the gate decides by it. `CommandGateTests`: one test per cell and condition, named after it, and two that read the document's section 3; a new origin or condition in the document needs its test, and a new origin in the enum its lines in the document.
- `Mcp/McpRun` with `McpCommandName` (MC-7, 2026-11-11): the pure rules of `axkit_window_run`, `NeverRun` (axPass,
  axClip) with `AppRefusal`, `SwitchOff`, `Find` (since 2026-11-15 a call of `CommandNames.Resolve` and a switch over
  its match, in the tool's own four refusals word for word; the whole line too, MC-7.1), `Plain` (`CommandNames.Plain`),
  `Speaker` (Claude Code's own names matched whole, `ClaudeCodeNames`), `Said` ("Claude ran Word wrap"), `AskTitle`, `AskText` with `Names`, `ShownTarget` and `TargetRefusal` (MC-7.3: the question names what the command would act on, and a Run after the selection changed is refused, by `RunTarget`'s identity, never its shown words), `Chimes` (MC-7.5: one chime for a burst),
  and `IsUserBusy` with `UserBusy` (MC-7.8: no run in a window in front within 3 s of the user's last input) and
  `UserWasBusy` (the reason in `notRun` when the second check, as the run is taken up, stops it; 2026-11-16); the
  switch itself is `McpSettings.RunCommands`, sealed (its " run" in the seal only while on, so older files still
  check), `McpAccess.RunsCommands` over the pure `RunsCommandsIn`, and `SetRunCommands`; `Switched` (the access off
  takes the switch with it) and `Forgotten` (Forget: the clients and the switch) are the pure halves of `SetEnabled`
  and `ForgetAll` (MC-D9). A run's text (MC-7.9, 2026-11-23): `TextRefusal` (one line, at most `TextLimit`
  characters), `Named` (the label with "with the text ..." for `Said`, `AskTitle`, `AskName`, `AskText`,
  `ExplainText`), and the answer's words `TextNotAsked` and `TextHidden`. Since 2026-11-27 the text is shown whole
  where the user decides (`WholeText` in `ExplainText`, and in `AskText` when it is longer than a name shows), and
  `ShownText` cuts it for a name, a title and `Said` with `MoreFollows` (", and more"), never with dots alone;
  `RequestWaits` is the refusal while the list of an AI's request waits for its answer (MC-7.3).
- `ClaudeCodeProgram`, the options of a run that obeys nothing of its folder (ai-help.md AH-2.6, 2026-11-16): `StrictMcpConfigOption`, `SettingsOption` (axClaude's `ClaudeCodeHooks.SettingsOption` is this one), `NoHooksSettings` (`{"disableAllHooks":true}`) and `WriteNoHooksSettings`, which writes the file when it holds anything else (through `SafeFile`, as `McpClaudeCode.WriteConfig` does, since 2026-11-27: whole or not at all). Always a file, never the JSON on the command line: `claude.cmd` is refused an argument with a double quote. A new option of Claude Code's that AxKit.Core passes goes here.
