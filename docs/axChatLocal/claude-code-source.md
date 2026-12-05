# Claude Code as a source of axChat, and the end of the screen source

axClaude is axChatCloud since 2026-12-05 (bundle AX-1.1a); the names and paths below are those of this document's date.

The design of road-to-6 stage A item 4 (`docs/axKit/road-to-6.md`), written on 2026-12-01 from a read-only inventory of
the code at 56ee865d, before any build. It is checked against `spin-out.md` section 8, the contract already written for
this move. Each step below is built as a batch with its second look (`docs/axKit/working-process.md`). Revised the same
day from a review and the maintainer's answers to its three questions (section 6).

## 1. The maintainer's decisions (2026-12-01)

- CC-D1 "Abandon the screen mode in favor of fully investing in the stream mode": the screen source of axClaude, its
  parser, tests, recordings and verification are deleted for 6.0.0.
- CC-D2 Sign-in goes through Claude Code's own documented command, run by axKit, which says only whether it succeeded.
- CC-D3 In 6.0.0 Claude Code becomes a source inside axChat, over its stream, and axClaude retires in the same release.
- CC-D4 "Being able to connect to and run Claude Code is a fundamental requirement of the system": the Microsoft Store
  copy runs Claude Code over the stream, as every other copy does. The measurement on a sideloaded package and its fix
  (inline JSON for `--settings` and `--mcp-config` with the native `claude.exe`, or the real redirected path under the
  package's LocalCache) come first, and 6.0.0 does not ship without it. There is no path that accepts the loss.
- CC-D5 A "yes, I trust this folder" is remembered for each folder in axKit's sealed settings, with a command to forget
  a folder.
- CC-D6 Claude Code conversations are resumed only through Claude Code's own session list. axChat's encrypted keeping
  stays for local connections. Nothing is ever sent across kinds: no "Send it" between a local connection and Claude
  Code.

## 2. Decisions taken with them (the assistant's, on the return page for the maintainer to turn back)

CC-2.9 to CC-2.11 and the changes to the others come from the review (section 6).

- CC-2.1 One source per conversation: a conversation is held with one connection, and the window names the source in
  its title and status. Nothing of one source's conversation reaches another (no context, no summary, no file). The
  same account: Claude Code and every command it runs act as the user's Windows account, so they can unprotect
  axChat's encrypted files and read the local server's key from the environment they inherit. Nothing of this is new;
  it is now said, in the guide and in the data-flow file's Claude Code component, in these words: "Claude Code can
  read what your Windows account can read; axChat's encryption keeps out other accounts, not Claude Code."
- CC-2.2 axChat stays a sensitive app, whatever the source: never read by AI help, and by axKit Tools only while the
  user has opened its window to them, in it, until it closes (docs/axKit/mcp.md MC-4.6; until 2026-12-03 never). The
  relay's pipe (the pipe Claude Code's permission questions come back through) is not the AI tools' pipe; the rule and
  its tests tell the two apart. The relay's pipe is open to this Windows account and to AxKit.exe, with a secret that
  every process Claude Code starts inherits (SM-7.3). The never-read words follow the source: a local connection keeps
  "what this window holds stays on this computer"; on a Claude Code connection, Shift+F1 says "AI help is not offered
  in axChat: this conversation is between you and Claude Code alone" (`McpTools`, `NoAiHelp`), and `WatchdogTests`'
  claims change with them.
- CC-2.3 The AI tools (axKit's MCP server, that lets Claude read other windows) stay as today until the design sitting
  with Fable (CC-3.4): on for a Claude Code connection, as every axClaude window has them since 2026-11-26 (axClaude
  FR-9.7), and none for a local model, whose tool calls are shown and never carried out (CH-6.3).
- CC-2.4 The offered command (`axkit_offer_command`, a command Claude asks the user to run, sent as a `!` line on the
  screen) retires: over the stream it never ran, and inside axChat no AI may reach the window. Its event kind and
  scripts go with it.
- CC-2.5 Claude Code keeps every session in its own plain files under the user's profile (`.claude/projects`), whatever
  axChat's own keeping switch says. axChat cannot change that and does not copy them; the connection's form and the
  guide say it plainly, and axChat's "Keep conversations" names only axChat's own files. With CC-D6, axChat keeps no
  file of its own of a Claude Code conversation either.
- CC-2.6 The raw recording of the stream's lines stays a Developer item, written outside the repository and the synced
  folders, said as holding the whole conversation, chosen by the user each time, and offered only on a Claude Code
  connection (tested). axChat's data rules D1 to D6 govern local connections; a Claude Code connection has its own
  rules, here and in axChat's SPEC. The data-flow file's "conversation" component is split into "a local conversation"
  and "a Claude Code conversation".
- CC-2.7 Sign-in: `claude auth status` (documented: exit code 0 signed in, 1 not) before a Claude Code connection starts
  and after an error or an early end; when it says not signed in, a notice offers "Sign in to Claude Code", which runs
  `claude auth login` (it opens the browser), then says "Signed in" or "Not signed in" from a second `auth status`.
  Neither command's output is shown or logged (it holds an address and may hold the account). Both run on pipes that
  are read and dropped; only the exit code is read. Login has a time limit and a Stop, and the process and its children
  are killed when it ends or the window closes. A pasted login code (the documented fallback when the browser shows a
  code) is not taken in 6.0.0: the notice says to sign in from a terminal in that case. Source:
  code.claude.com/docs/en/cli-reference ("CLI commands"), read 2026-12-01.
- CC-2.8 The keys: axChat's table gains Next permission mode (Ctrl+P), Restart (Ctrl+Shift+R), the question key `q`
  and the music key, for a Claude Code connection; F7 stays Read in full (the question when one is asked, else Safety),
  F8 stays Details and also says the background work; `d` stays the reply's end. Send now, the Ctrl+O guard and `b`
  are dropped. On a local connection the four new keys raise `EventKind.NotWithSource` with "Only with a Claude Code
  connection". F7 with no question asked on a Claude Code connection reads the mode, the folder and the model (Safety
  is the llama server's watchdog, a local connection's). The F1 text gives the source-dependent keys a heading of their
  own, and `KeyTests` covers them. The refusal "Not with the stream source" goes; what only Claude Code's own screens
  do is pointed at axTerminal.
- CC-2.9 Sessions (CC-D6): a Claude Code connection continues the folder's newest session by its id, as axClaude does
  today (FR-9.1, FR-16.3). Ctrl+N on it offers New, Continue, Choose a conversation (SM-8.5), Plan mode and Accept
  edits, as one list in the control area (FR-8.6). Open a conversation on a Claude Code connection lists that folder's
  Claude Code sessions, never axChat's kept local ones. "Send it to <host>" (CH-2.4a) is never offered between source
  kinds; each kept file records its source kind, so the refusal never rests on an address mark, which a Claude Code
  connection has none of. Each refusal has a test and a never line in the data-flow file.
- CC-2.10 The folder belongs to the window, not to the kept connection: the window opens on the folder last used, or the
  one given on the command line, and Session, Choose folder changes it (axClaude FR-8.3). The trust answer is
  remembered for each folder (CC-D5) in `AxKit.ClaudeCode`, so axHelp's hidden window needs no case of its own; the
  forget command is a command of the window. A window-script goal, "start Claude Code in a new folder", is held to G7
  (four steps at most).
- CC-2.11 Every way into axClaude has its place in axChat (M3), each with a `DispatchTests` or app-keys test:
  - a bare `AxKit.exe`, `AxKit <folder>`, `--project` and any `--` option open axChat's Claude Code connection; the
    dispatch hands a folder to axChat as `--folder <path>`, so that it never collides with a connection name (axChat's
    single argument, axChat SPEC);
  - axChat becomes `Opens.Folders`, which axFile's Open in uses;
  - the console command `axclaude` and axTask's verb `claude` stay as aliases;
  - an `app-keys.json` entry for axClaude is read as axChat's Claude Code key, and the user hears it once in a notice
    (an entry naming no app is otherwise skipped with a log line alone, AX-8.18);
  - a consent given under axClaude's name counts for axChat's Claude Code connection, so axChat does not ask again and
    axHelp's hidden start still passes;
  - `ClaudePath` (sealed again), the model and the effort carry from `axClaude.json` into `axChat.json` once, and
    `StreamSessions` with them if CC-2.9 still reads it;
  - the executable's icon moves from `AxClaude.ico` to a file of its own before S-B;
  - the Store's first entry keeps the id `AxKit`, so pinned tiles survive;
  - `McpTools` and `OpenRefusal` name axChat's Claude Code connection, not AxClaude.

## 3. Open points for the maintainer

- CC-3.1 The Microsoft Store copy: settled by CC-D4. The facts, for S-A0 and S-A2: Claude Code runs outside the package
  and cannot see the files axKit writes under its AppData (virtualised), so the stream's relay, the AI tools' file and
  AI help's settings file are not found. The way out that needs no file is inline JSON (`--mcp-config` and `--settings`
  take a JSON string), which works with the native `claude.exe` and not npm's `claude.cmd` (axKit refuses a double
  quote through cmd.exe); the other way is the real redirected path under the package's LocalCache. Today the screen is
  the only source that runs there.
- CC-3.2 No way back: once the screen is deleted, a Claude Code version that breaks the stream has no fallback in axKit.
  No app of axKit sets `DISABLE_AUTOUPDATER`, so Claude Code updates itself and the user meets a new version before
  `tools/upstream.ps1 -Verify claude` does: that guard, with the stream probe, runs after a new version arrives, not
  before. The window's own guard: the stream reader's count of unknown line kinds (SM-9.4) raises a notice naming the
  version, with F4 to report it. The early-end notice (SM-9.3) offers "Open Claude Code in axTerminal in this folder"
  in place of the screen.
- CC-3.3 Owed before the release: the maintainer's own use of the stream for real work, while it is axClaude's default
  and the screen is still the way back (gate G0, SM-10.5); and the stream's NVDA section heard on
  `docs/axChat/nvda-test-plan.md` (gate G1), since axClaude's test plan, section 26, goes with S-B.
- CC-3.4 For the design sitting with Fable (the maintainer, 2026-12-01: "very tempted to just have them enabled by
  default for all connections, but that is a big decision with important implications"): the AI tools on by default for
  every connection, or switched per connection, or one switch for all; what a local model may do with them; how the
  user hears which connection has them.
- CC-3.5 Pinning Claude Code's version: setting `DISABLE_AUTOUPDATER` for axChat's child would hold a version until
  `-Verify` passed, and would stop the user's updates. The reviewer's recommendation: do not pin; CC-3.2's guards
  answer a breaking version.
- CC-3.6 For the same sitting, from the same-account boundary (CC-2.1): may a Claude Code connection run while the local
  server runs, whose key it can read? And a `permissions.deny` for Read and Edit on axChat's places, passed in
  `--settings`, is optional; if it is added, the design says it does not bind the shell. The reviewer's recommendation:
  CC-2.1's sentence for 6.0.0, the rest at the sitting.

## 4. The order of the batches

Every commit builds and passes its checks. `main` is releasable at two points: after M1 (with S-A1 and S-A2, which land
on `main` after it, each complete with its checks and used by axClaude's stream), and after the branch of M2, M3 and S-B
merges. 6.0.0 is released only after that merge, with the Store copy running Claude Code (CC-D4). No check goes silent:
axClaude's window scripts keep running until S-B, and S-B deletes one only when its goal has an axChat script recorded
as passing (section 4.1).

- G0 A gate before the build: the stream becomes axClaude's default, with the screen still there as the way back; the
  maintainer's use of SM-10.5 happens then. An item of the priorities list. Built on 2026-12-01; the screen went on
  2026-12-04 (S-B, below), and the maintainer's use is what is left of it.
- S-A0 The Store measurement (CC-D4), first, with no code: on a sideloaded package, whether the native `claude.exe`
  takes inline JSON for `--settings` and `--mcp-config`, and whether the redirected path under the package's LocalCache
  is found from outside the package. Its result chooses S-A2's fix. Measured 2026-12-01 outside a package (one live run, Haiku, an empty temporary folder,
  the native `claude.exe` started directly, not through cmd.exe): `--mcp-config` and `--settings` given as inline JSON
  are taken (the inline server was listed by its name in the start line, the run ended in success), so the relay's and
  the AI tools' configuration need no file. Left to measure: the relay's pipe from Claude Code (outside the package)
  back to the window (inside it). This computer has Developer Mode on and the account is not an administrator, so a
  loose layout can be registered for this account alone (`Add-AppxPackage -Register`), under a probe identity of its
  own, and removed after the measurement.
- S-0 axChat's SPEC section for the Claude Code connection, before the build (spin-out.md section 5): which FR and SM
  requirements of axClaude it takes as they are, with CC-2.x and CC-D4 to CC-D6 written as requirements. Written
  2026-12-01 as axChat's SPEC.md CH-11, not built, with its open points CH-11.O1 to CH-11.O9 for the maintainer.
- M1a The four changes of spin-out.md section 8, in axClaude, one commit each, with no change a user meets: a question
  is an object its answer goes back through, never a key "1" to "5" handed to whatever asks (`StreamAsking`); "asks for
  words" is a field of the request, not the screen's prompt row parsed back; the shared plumbing leaves the
  screen-named places (`HookFrame`, the timed pipe read, the launcher's environment, the session file's reader);
  `AskChannel` gets its tests (a wrong secret, the time limit, a stop during a wait) and moves first.
- M1b `ConversationModel` in AxKit.Core, with these members: the lines, Working, the pending request as a neutral
  object, the background count, Send, Announcement and ResponseStarted. `ClaudeModel` derives from it for what only
  Claude Code has (Question, the background agents and workflows, Mode, ResetScreen, Send even while prompting).
- M1c The project `AxKit.ClaudeCode` and its tests, `AxKit.ClaudeCode.Tests`, created empty first, then the moves into
  them, one per commit, unchanged: `HookFrame` with the timed pipe read; `RecordTail`, `RecordEntry` and
  `ClaudeCodeTranscript`; the stream's rows of `ClaudeCodeTexts`, split into a table of their own; the stream's part of
  `SlashCommands`; `Question`, `QuestionOption` and `PermissionCore` under a neutral name; `ClaudeCodeMarkdown`,
  `ToolOutput`, `StreamChoice`, `ConversationChoice`, `SessionHandover`, `StreamHost`, `StreamAsking`, `StreamModel`,
  `AskRelay` and `AskChannel`; the launcher's environment; `ClaudeCodeSettings` if the model and the effort keep it. The
  18 test files move with their code, and the rule-12 guards `ClaudeCodeTextsTests` and `ClaudeCodePlacesTests` with
  them. The graph: `AxKit.ClaudeCode` references AxKit.Core alone; `ClaudeCodeProgram`, `McpClaudeCode` and AI help's
  Claude Code arguments (`AiRequest`) move into it out of AxKit.Core, and AxKit.Forms references it; a `LayoutTests`
  case holds that `AxKit.ClaudeCode` references AxKit.Core and nothing else. `DataFlowTests` and data-flow.json's
  "about" widen to `AxKit.ClaudeCode` in the commit that moves the code.
- M1d The conversation flow (the questions in the control area, the reply's speech, Done, the status) as a plain
  component in AxKit.Forms, not a Form: held by both windows, given the `ControlArea`, a `ConversationModel` and the
  event door, listed in components.json as a component. A Form between `ConversationForm` and `ConsoleForm` would give
  axTerminal Claude's question flow and fail `ComponentsTests` (FW-6.1). spin-out.md section 7, answer 4, is corrected
  to match in this commit, and `DataFlowTests` widens to the component.
- S-A1 Sign-in (CC-2.7) in `AxKit.ClaudeCode`: the `auth` commands, the notice, tests with a stand-in `claude` that
  answers both, a window script (on axClaude's stream until M2 ports it).
- S-A2 The Store copy's fix (CC-D4), as S-A0 chose it: inline JSON or the real path for the relay, the AI tools and AI
  help's settings, in `AxKit.ClaudeCode`, checked on a sideloaded package. The start's log line names options without
  values (`--settings <inline>`) and no path, tested.
- (S-A3 is dropped: the trust rule, CC-D5, lives in `AxKit.ClaudeCode` and is built in M2; axHelp moves once, in M3.)

Then one branch, as the stream was built (stream-mode.md): M2 does not start until M1a is merged, and the branch merges
only after `tools/window-passes.ps1 -Run` and axHelp's live scripts pass, with G1 closed and S-A2 done.

- M2 axChat takes a Claude Code connection: the connection kind (program, model, effort); the folder of the window
  (CC-2.10) with its trust remembered and the forget command (CC-D5); the questions and permissions in the control area
  with their cautions; the modes; the restart; the sessions (CC-2.9); the source-dependent keys (CC-2.8); the hidden
  window and put-away for axHelp. axChat takes `AppMessage` verbs only in a hide-on-close window with a Claude Code
  connection; a local or empty window refuses every verb (tested); R-07's announcement stays. The line written when a
  Claude Code connection opens, and F8 Details, say "axKit's AI tools: on" or "off" from the one global setting; a local
  connection says "none" (no switch per connection, CC-2.3). `ChatTranscript` derives from `ConversationModel`. The
  never-read rule is told from the relay (CC-2.2), with the test: an axChat window serves only `AxKit-ask-*`, only while
  a Claude Code connection runs, never the MCP pipe, and a local connection serves no pipe; the never-read words and
  CH-6.3's wording follow the source. The data-flow file gains every place and destination: Claude Code (with CC-2.1's
  sentence), the relay process, the AI tools' server process, `claude-ask.json` and `claude-mcp.json`, the two `auth`
  commands, the raw recording, Claude Code's session files, axHelp's hand-over as an input; each component is marked
  with its connection kind, and `DataFlowTests` fails when code reached on a local connection names a Claude Code
  destination or place. The window scripts of section 4.1, (a) and (b), and the three NVDA scripts are ported to
  `tests/scripts/axChat` and `tests/nvda-scripts` on the Claude Code connection with the stream stand-in, with the new
  goal "start Claude Code in a new folder". In the same commits: axChat's SPEC, guide and test plan (with the stream's
  NVDA section), PRIVACY.md, SECURITY.md, the READMEs, AX-11.12's list, data-flow.json and the outside-calls script's
  tables.
- G1 A gate before S-B: the stream's NVDA section is heard on `docs/axChat/nvda-test-plan.md`. An item of the
  priorities list.
- M3 axHelp opens an axChat window with its Claude Code connection; every way in of CC-2.11, each with its test;
  axHelp's SPEC and `commands.md` in the same commits.
- S-B The screen source and axClaude removed. Not committed while G0 or G1 is open, nor before `AxKit.ClaudeCode` and
  axChat build with no reference to AxClaude.Core, nor before every script of section 4.1 (a) and (b) has its goal
  recorded as passing in axChat in `workflow-record.json`. Removed: the screen's source code (`SessionModel`, the
  parser, `Flow`, `Hooks`, `Record`, the screen's message path, about 8,000 lines), its tests (about 11,000 lines), the
  screen's fixtures and timelines (move `timelines/long-reply/entries.jsonl` first: a stream test reads it), the
  scripts of section 4.1 (c) with their reasons, `QaRun`, ClaudeProbe's screen modes, the screen stand-in, the
  record-fixture skill's screen part, `claude-screens.md`, `events-and-grounding.md` (its section on where session
  files are moves into the stream's spec first), the settings that only the screen used, the offered command (CC-2.4),
  then axClaude's window project and its documents. `ClaudeModel` folds into `StreamModel`, and its screen-only
  members are deleted. Shared pieces stay: the console and terminal screen code, `PtyHost`, `PtyCapture` and
  `ConsoleForm`, which axTerminal uses.
  In the same commits: `upstream.json` re-pointed to axChat's tests and scripts (`UpstreamTests`), components.json, the
  bundle's SPEC (AX-11.6, AX-13.5), `mcp.md`, `automation.md`, `longevity.md`, `access-layers.md`, `events.md`, the root
  notes and every regenerated page. `test.ps1` passes on the S-B commit itself.
  Done on 2026-12-04, ahead of axChat and with axClaude kept on the stream alone: the screen's code, tests, fixtures
  and timelines, every script that ran on the screen's stand-in (sections (a) and (c) below), `QaRun`, ClaudeProbe's screen modes, the screen
  stand-in, the skill's screen part, `claude-screens.md`, `events-and-grounding.md` (its section on the session file
  is `docs/axClaude/stream-mode.md` section 14), the settings only the screen used and the offered command;
  `ClaudeModel` became `StreamModel` on the shared `LineStore`. What is left of S-B is axClaude's window project and
  its documents, once axChat holds them.
- The sweep: a short last pass for words that still name axClaude or the screen in documents and comments.

### 4.1 S-A4: the window scripts, sorted

`tests/scripts/axClaude` holds 82 scripts (numbers 45 and 46 are unused), `tests/scripts/axChat` 11. A first sort, read
from each script's goal and the source it runs on; each is confirmed when it is ported in M2.

- (a) The window's own, ported to axChat on the Claude Code connection (40): 01 startup, 02 conversation, 03 reading,
  04 headings, 05 modes, 06 queue, 07 folder, 08 lifecycle, 09 options, 10 missing, 11 updates, 12 questions (its
  questions; Claude Code's screens go), 13 axKit menu, 15 consent, 16 report, 17 what is spoken, 20 hide on close, 21
  put away waits, 22 background work, 23 key test, 24 view keeps order, 25 edit modes, 26 Claude Code settings, 27
  workflow progress, 33 settings changed outside, 34 state from events, 35 Done after the reply, 36 a turn Claude
  began, 47 new install defaults, 54 own words, 60 AI tools at start, 63 AI request waits, 64 interrupted message
  stays, 65 typed answer waits for the question, 66 question while reading and 67 question under a notice (the AX-6.4
  question hold, on the screen stand-in alone until now), 68 message kept when Claude asks, 72 question left inside its
  hold, `message.txt`, `two-questions.txt`.
- (b) The stream's, ported to axChat (19): 37 to 44, 48 to 51, 55 to 59, 62, 82. Script 39's notice offers axTerminal
  in place of the screen (CC-3.2).
- (c) The screen's, deleted in S-B (23), with their reasons: 14 side answer (Claude Code's `/btw` screen, section 5);
  18, 19 and 75 (the offered command, CC-2.4); 28 event sources, 30 and 31 (the screen's hooks); 29 stand-in turn (the
  screen stand-in's turn; 37 holds the goal); 32 session file (the screen's following of the session file; 51 and 58
  hold resuming); 52 hand-over to the screen and back; 53 permissions search (Claude Code's `/permissions` screen); 61
  screen same question and 69 command changed under a question (44 and 62 hold the goal on the stream); 70, 71, 73,
  74, 76 to 81 (the screen's prompt row: the stream takes a message whole and has no row; 06 holds the queue's goal).
- NVDA scripts in `tests/nvda-scripts`: `axClaude-own-words`, `axClaude-say-all` and `axClaude-stream-refused-why` are
  ported; `axClaude-offered-command` goes with CC-2.4.

## 5. What the user loses, said in the guide and in axChat's F1 text

Claude Code's own screens (`/permissions`, `/rewind`, `/mcp`, `/tasks`, `/status`, `/btw`, `/goal`, `/config` beyond
the model and the effort); the keys sent to Claude Code; live progress rows, the spinner's word and the session's name;
thinking and turn-summary rows; reply speech as it is drawn (a reply arrives whole); the offered command; Send now, `b`
and the `/btw` records; custom arguments after `--` and typed in New session, beyond CC-2.9's list; Shift+F1 and the AI
tools no longer reach the Claude Code conversation window (CC-2.2).

## 6. The review of 2026-12-01

The design as first written that day was reviewed read-only through four lenses, each finding checked by a skeptic
against the code; 31 confirmed findings were merged into 22, with three questions that the maintainer answered the same
day (CC-D4 to CC-D6). The synthesis is `C:\Temp\axkit-tools\review-ccs-synthesis.txt`, outside the repository.
