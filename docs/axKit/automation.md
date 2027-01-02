# Automated checks of the apps

The user's direction, 2026-10-23: the assistant drives every axKit app itself, with the keyboard events a user
presses, and reads back what the app and NVDA say, so that the NVDA test plans run as scripts, before releases, at
major moments and as spot checks during development. The user's own passes become sanity checks and experience
design. A workflow may change by choice; a script that fails says what else changed with it.

Three tiers, each usable alone.

## 1. Claude sessions without windows: `tools/ClaudeProbe stream`

Claude Code's non-interactive stream, which axChatCloud reads, is measured without windows by `tools/ClaudeProbe stream`
(`commands.md`; its `README.md`): a set of cases played against the installed Claude Code, each a process of its own.
The model is chosen on Claude's command line (`--model haiku`), never with `/model`, which saves the choice as the
user's default for every session.

## 2. The windows driven from inside: the automation channel

The channel is `AxKit.Forms/AutomationChannel` (started by the window base when it first shows), with `AXKIT_HOME`
in `AppPaths`; `tools/AxAutomate` (axWorkflow) drives it on the test desktop, and the scripts are in `tests/scripts`.

Run one:

```
dotnet run --project tools\AxAutomate -c Release -- tests\scripts --build --report report.md
```

The run names the program it drives: `--build` builds the sources as they are into the run's own folder, `--exe
<AxKit.exe>` names a built one (to run several folders against one build, build once with `dotnet build
src\AxKit\AxKit.csproj -c Test -o <folder>` and give `--exe <folder>\AxKit.exe`). What a run plays is the Test build
(`docs/axKit/test-build.json`, `docs/axKit/SPEC.md` AX-11.17): Release's settings plus one compile symbol, under which
alone a window takes the scripts' switches (axOpen's `--task-key`, `--automation-key` and `--search-key`, axClipboard's
`--search-key`, axHelp's `--selection`, axList's `--quick-add --selection`, axTemplate's `--search`, `--replace` and
`--new`); the shipped Release has none of their code and refuses each, as an unknown argument in axOpen, axClipboard,
axHelp and axTemplate, and in axList as a command line of more than one path, "axList opens one folder or item." `--build`, `test.ps1` and every script that builds
for the tests or the scripts take the configuration from `tools/build-kind.ps1`, never typed in; the pass with NVDA
plays the program `publish.ps1` makes, the Release that ships, and `publish.ps1` refuses to pack an assembly that
holds the Test build's marker (`NoTestDoorTests`). There is no default, not even
whatever lies in `src\AxKit\bin\Test`: a pass or a failure against a stale build would read like a real one. The
console and the report's first lines say the program's version and when it was
built. Exit code 0 when every script passed and nothing is stale, 1 when one failed, 2 when the run could not start,
3 when every script passed and the command inventory is stale, 4 when every script passed and a write dropped rows
of it, each named (below, "The command inventory"). One window run
plays at a time on a computer: a second run waits for the first, for an hour at most, and says once that it waits,
since the clipboard and the system hotkeys are shared (`tools/AxAutomate/RunLock.cs`, `user-workflows.md` WF-D-29);
the builds before the scripts run side by side, and so do the test runs of `test.ps1`, two at most, while a pass with
NVDA (tier 3) waits for them and plays with none beside it. A window that does
not answer a step within 30 seconds fails the step, and the run goes on to its end. The run's folder is deleted at
the end unless `--keep` is given; the windows' logs of a script that failed are copied first to
`%TEMP%\axkit-automate-failed\<run>\<script>`, and the summary's last lines say where, so that a failure seen once
leaves its exception to read (the newest ten runs stay; `AxWorkflow.Core/FailedLogs.cs`).

**A failed script played again alone.** In a run of more than one script, each script that failed is played once
more after the run's last script, alone, with nothing else of the run going (`tools/AxAutomate/PlayedAgain.cs`, in the
runner's loop, so `tools\run-scripts.ps1`, `tools\window-passes.ps1 -Run` and a run of the runner by hand all have it).
On 2026-12-21 four scripts failed twice each at one step while ten agents worked on the computer, a shared window was
suspected for an hour, and all four passed in the evening's run: the computer's load. The verdict does not change: the
script counts as failed, the exit code is the same, and the command inventory, the workflow graph and the record
(`--record`) take the first playing alone. What changes is what the run says: under the verdict one line for each
failed script, then one with the two counts:

```
Again alone, failed again: 06-entries.txt at line 121, expect said Saved: a fault of the script or the program, to find before the push.
Again alone, failed again: 03-x.txt at line 80, keys enter (in the run at line 73, expect focus Name): a fault of the script or the program, to find before the push.
Again alone, passed: 33-x.txt: failed under the run or the computer's load; play it again by its file, tests\scripts\axList\33-x.txt.
Again alone: 2 failed again, 1 passed alone.
```

A script that fails again alone is a fault to find before the push; one that passed alone is played again by its
file before anything is suspected. Once, never more, with no count or time to tune. `--no-replay` (`run-scripts.ps1
-NoReplay`) turns it off; a run of one script never plays twice (there is nothing to tell apart), and each script or
folder named on `run-scripts.ps1`'s line is a run of its own, so a script named by its file is such a run. A pass with
NVDA (`--nvda`, `nvda-pass.ps1`) never plays twice either: `PlayedAgain.Plays` is asked with the tier. The report
(`--report`) holds the second playing as a section of its own, and a second failure's logs are kept beside the
first's, under the script's name and `-again-alone`.

**Where these checks run.** On the developer's computer, by hand or by the assistant: `tools/AxAutomate` for one
script or folder, `nvda-pass.ps1` for all of them with NVDA listening. Never in CI: `build.yml` builds the solution,
runs the unit tests and checks the generated pages, and that is all it proves. A workflow of
`docs/axKit/workflows.md` is kept working by the runs recorded in `docs/axKit/workflow-record.json`, so a change to a
window is followed by the scripts of the apps that use what changed, and a release by a full pass of every app
(`process.json`, which `tools\process.ps1` prints).

**The workflow record.** A run given `--record` enters every goal and check it played into
`docs/axKit/workflow-record.json` after its last script (user-workflows.md WF-6): for the run's tier (`desktop`,
`nvda` under `--nvda`) the last result with the version, the commit (a `+` after it when `src` or `tests` held a
change not committed) and the date, and the last pass. `nvda-pass.ps1` always records. On the desktop of their own,
the pass of every app's folder before a release is given `--record`; a run during work is not. A
recorded run changes that one file and no page, and the file is committed with the change the run checked, or alone
with the line `Item: none, the workflow record of the <tier> run of <date>`. An entry whose label or title no script
has any more is dropped by the next recorded run. What a pass found stays in `docs/axKit/nvda-test-record.md`.

The steps, the run on its own desktop and the report are the engine in `src/AxWorkflow.Core` (`ScriptRunner`, `Run`,
`Window`; docs/axWorkflow/SPEC.md AU-5.1), which axWorkflow's window plays workflows
through as well; `tools/AxAutomate` is the command line over it, with the same arguments and output. It runs a
`.workflow.json` file as well as a `.txt` script.

**A check run and a workflow.** Both play on a desktop of their own, with their own settings folder and secret; what
tells them apart is one parameter inside the process, `hosted` (`Run`, `ScriptRunner.Play`): axWorkflow's window
passes it for every run it starts, the command line never does, and no workflow, setting or environment variable sets
it. A check run of the command line may do what a workflow may not: it plays the sensitive apps' own scripts
(axClipboard, axPass, axChatLocal, the doors of axKit Tools in `tests/scripts/mcp`), which open each door as a user does,
by its question. No step of a hosted run reaches a sensitive app's window (docs/axWorkflow/SPEC.md AU-6b.10,
`SensitiveSteps`): a workflow whose `start`, `launch` or `run` steps open one is refused before anything of it runs,
and at run time the one place that makes a window the run's (`Run.Bind`) refuses a window whose channel names a
sensitive app in its first answer, ends it, and fails the run there. Neither hold covers what a program started by
the workflow opens, by a `run` step's command line (on the user's own desktop) or by a command typed into the run's
axTerminal: such a window is outside the run and takes no step of it. `tests/scripts/axWorkflow/07-sensitive-apps.txt`
plays axWorkflow's window inside a check run, and the runs that window starts are hosted: the refusal is heard there.

For the windows' own behaviour: keys, focus, announcements, notices, menus, the control area. Runs any time,
including while the user works, because nothing takes the foreground.

A program on a hidden desktop can make a further hidden desktop and run windows there, so a check of a check works.

- **On only for a run, and only for the runner** (security rule SR-35). A run is a check run or a workflow's run
  from axWorkflow's window: the channel ships, for axWorkflow's runs, and is no part of a test run alone. Decided on
  2026-12-25 (`docs/axKit/SPEC.md` AX-11.17; `docs/axKit/plan.md`, "The designs owed before layer
  a", the first design): a test run that is counted as the user's hands exists only in a Test build, decided when
  the program is compiled. Built (2026-12-26): the Test configuration, Release's settings with the symbol
  `AXKIT_TEST_BUILD`, alone compiles the window scripts' switches (`docs/axKit/test-build.json`), and the tests
  and the window scripts play it. Not yet built: the shipped build judges a run's step as a program's, or a locked
  workflow's by its proof (AX-11.27), and the shipped window refuses the
  channel in a protected window and in a run whose settings folder is not a run's own. The runner makes a secret of
  256 random bits for each run and gives it to the windows it starts as `AXKIT_AUTOMATION`; a window opens its channel
  only with a secret of 32 characters or more, and the client's first line must be that secret (compared in constant
  time), or the client is let go; the window answers it with its app's name, `{"ok":true,"app":"axDown"}`, which a run
  in axWorkflow's window holds to the rule of the sensitive apps before any step reaches the window. `AxKit.Core/AutomationEnvironment` reads the variables once, as the process starts,
  and takes them out of its environment: a shell in axTerminal, Claude, git or the user's own programs never inherit
  them; only a new axKit window of the same run gets them (`WindowMenu.StartWith`). Without a secret, no pipe exists and
  nothing is recorded. A window in a run is shown without activation, so it never takes the keyboard from the
  user, and focus moves inside it with the thread's own active window.
- **Its own files.** The runner sets `AXKIT_HOME` to a folder of the run's, under which the windows keep their
  settings, their logs and the recently closed list (`AppPaths`), so that a run neither reads nor writes the user's;
  the folder counts only together with the run's secret. The background apps' one-at-a-time mutex carries a mark of
  that folder (`AppPaths.OneAtATime`), so that a run's axOpen, axClipboard or axHelp never takes the user's
  own, running from sign-in, for a second start and ends at once.
- **Only the run's own windows.** A window of a run lists, messages and closes only windows of the same
  run: the Window menu's Open windows, Close all windows, the hand-over to an app's open window (axMedia, axRead)
  or to a background app's hidden one (axOpen, axClipboard, axHelp and its conversation), and the order of windows
  that axKit Tools give. Every process of a run holds a named mutex of Windows for as long as it lives,
  `Local\AxKit.Run.<the run's mark>.<process id>` (`AxKit.Core/RunMembership`, taken in `Program.Main` before any
  window exists), and the one place that finds other processes' windows (`AxKit.Forms/BundleWindows`) leaves out, in
  a run, every process whose name it cannot open. A named object because it is the plainest mark that holds for
  every window: no right beyond the user's own (reading another process's environment needs more), no file of
  process ids to keep current, nothing for each window to set (a window property would miss hidden and message-only
  windows), and Windows removes it when the process ends. It fails safe: in a run, a window without the mark is never
  listed, messaged or closed, and a hand-over from a process without it is refused by the window it reaches. Outside a
  run nothing is asked and nothing changes. On the run's own desktop the windows are the run's anyway; the rule is
  for the NVDA tier, on the user's desktop, where a script's Close all windows would otherwise post the close command
  to the user's own windows (an idle one would close). `WindowReachTests` fails when another file of `src` finds windows or processes by name
  itself. Not covered, by choice: axProcess lists every process of the computer, as it is for (its scripts end only
  what they started), and a window that hides gives the foreground back to the window that had it.
- **Its own start-up places** (docs/axProcess/SPEC.md PR-5.8). axProcess's Startup view turns entries off
  and removes them, so in a run it reads and changes a stand-in and never what starts with Windows on the
  computer: the registry key `HKEY_CURRENT_USER\Software\AxKit\Runs\<the run's mark>\Startup` (`AppPaths.RunMark`) and
  the folders `AxKit\startup\yours` and `everyone` under the run's folder (`AxProcess.Core/StartupPlaces`). A script
  seeds it (a `file` step for a folder entry, a PowerShell `run` step for the registry, which first deletes any key of
  the run's mark) and deletes the key at its end; the runner deletes the run's own key when the script's run ends,
  passed or failed (`AxWorkflow.Core/RunRegistryKey.cs`), so a step that fails before the last leaves none. A view of a run therefore lists the stand-in's entries and no other.
- **One named pipe per window**, `\\.\pipe\axkit-auto-<process id>`, for the current user alone and refused to
  clients over the network (its access list); the runner connects through `AxKit.Core/UserPipe.Connect`, as every
  client of an axKit pipe does, so a pipe another account or a program below Medium integrity made under the name is
  refused. A pipe already taken ends the channel, never the window. The window serves one instance of its pipe for
  its life, disconnected after each client, as axKit Tools' pipes do (mcp.md
  MC-6.3), so that the name is never free between two clients; only a fault of the pipe itself makes it again, after
  a pause. A client that has not sent its first line, the secret, within two seconds of connecting is let go before
  anything is read, so that a client that connects and sends nothing cannot hold the window's one instance: the
  window looks into the pipe without taking anything (`PeekNamedPipe`) until a line's end is there, and the pipe
  stays synchronous, so that the steps' exchanges wait on the channel's own thread and never on the thread pool. The
  runner, once it has proved the secret, keeps the pipe for as long as its script drives the window. One command per
  line, one answer per line (JSON).
- **Secrets never leave**: a password field reads "protected" in `focus`, `text` and the timeline, as NVDA says it
  (security rule SR-81).
- **The timeline** (2026-10-23, the user's ask for full diagnostics): every window records, with the milliseconds
  since it opened, each announcement (with whether it interrupts), each sound by name (`Sounds.Played`; in a test
  run the sounds are recorded and not played, so a run is silent on the user's speakers), each move of the focus to
  another control with its name, role and value, and each change of the focused control's value (the caret's line,
  the selected item), which is what NVDA reads by itself. The runner's report lists it whole, and an expectation can
  wait for any of it.
- **The run's own checks**: after the last step a run fails when a window's process ended by itself or a log of the
  run holds an ERROR line, so a crash or a logged exception never passes unseen.
- **Nothing of the run left running**: after its windows close, the runner ends every other process of
  the run's own `AxKit.exe` that it made, such as a window that a window of the run started and the script never
  adopted (or whose adopt failed), with its process tree, and says so in the report ("after the steps: ended process
  ..."), without failing the script. A process is the run's only when its program file is the run's exe by its full
  path, it started at or after the runner, and it descends from the runner (read before every step, before the windows
  close and again after) or has a window on the run's own desktop; each number is checked against the start time read
  when it was found, so a number reused meanwhile is never ended, and nothing is chosen by its name alone, so the
  user's own axKit is never touched. The read before every step keeps a process whose starter a later step closed,
  such as the hidden launcher an axTemplate browser starts (`mcp/14-said-in-front` closes the browser): at the end it
  descends from nothing of the run. Under `--nvda` there is no desktop of the run's own and only the descent counts: a
  stray started through the shell, whose parent can be another process than its starter, is not found there, nor one
  started and left by its starter within a single step. A window left behind would stay in front in the NVDA tier and
  fail the scripts after it at their first key.
- **The user's clipboard kept**: the run's desktop shares the clipboard with the user's session, and a
  few scripts write it. The command line (`tools/AxAutomate`, with `ClipboardText` of `src/AxWorkflow.Core`) reads the
  clipboard's text before its first script and puts it back after its last, also when a script fails or the run stops
  on an error. A clipboard that held no text before the run has a script's text taken off it again, so that a test text is
  not what the user pastes next; a picture or files it held before cannot be kept, since a script's text replaced
  them. A private copy, one that carries a password manager's marks (`AxKit.Core/ClipboardFormats`, the rule axClipboard
  and axTemplate read), is never read and never put back, whether it is on the clipboard before the run or at its end;
  a clipboard that could not be opened is taken as such a copy, as axTemplate takes one. When nothing changed the
  clipboard during the run it is left as it is; otherwise, when it held a private copy before the run or holds one at
  the end, what is on it at the end is taken off without being read, nothing is put back in its place, and one line of
  the run's report says so. Not covered: a runner that is killed; what the user copies during the run, which the text
  of before the run replaces, and which is emptied at the end when a private copy was there before the run or the
  user's copy is itself private; a private copy of before the run, which is not put back once anything changed the
  clipboard, so that the user copies it again; Windows' own clipboard history and the user's running axClipboard, which
  both record the test texts as they pass; and a workflow played in axWorkflow's window, which goes through the
  engine and not this command line.
- **Commands**:
  - `keys <keys>`: key presses as a user makes them, `ctrl+shift+p`, `escape`, `down`, posted to the focused
    control through the window's own message queue with the modifiers set for the window's thread, so that
    `ProcessCmdKey`, the menus' shortcuts and the controls see them as typed. A key's name is one of the chord
    vocabulary's (`AxKit.Core/KeyChord`, `user-workflows.md` WF-2.2): a letter or a digit, `enter`, `escape` or
    `esc`, `tab`, `space`, `backspace`, `delete`, `insert`, `up`, `down`, `left`, `right`, `home`, `end`, `pageup`,
    `pagedown`, `plus`, `minus`, `period`, `comma`, `apps`, `f1` to `f12`, `slash`, `semicolon`, and `add` and
    `subtract` for the numeric keypad's plus and minus; any other name is an error of the step.
  - `type <text>`: characters into the focused control, as typed.
  - `template <name> [| <selection> [| <clipboard>]]`: an axTemplate template of the run's home
    (`home\Documents\axKit\Templates`, written by `file` steps) found by its name, its marks filled with the
    texts given, typed into the focused control as `type` steps with Enter between its lines, then the Left keys
    that put the caret at `{caret}` (docs/axTemplate/SPEC.md TP-6). A name no template has fails the step.
  - `focus`: the focused control's accessible name and role, its text or the selected item, the caret's line.
  - `said`: what the window announced since the last `said`, each notification with its kind (interrupting or not),
    in order; the announcements are recorded where they are raised (`AxKitForm.Announce`).
  - `state`: the title (`title`, as the app gives it, and `windowTitle`, as Windows shows it, with the state of the
    window's door of axKit Tools after it, "axCalc (axKit Tools: read)", `SPEC.md` AX-9.6, which a script holds with
    `expect state "windowTitle":"..."`), the status bar's texts, whether a notice shows and its title, the control area's name, and
    `visible`, false for a window hidden by its own close (axChatCloud FR-9.6), which `activate` leaves hidden;
    `leftOutOfPictures`, whether Windows leaves the window out of pictures of the screen, as Windows itself says
    (`GetWindowDisplayAffinity`, `SPEC.md` AX-11.14: true for axPass and axClipboard, false for every other window); and
    (`workflow-graph.md` WG-1.2, WG-1.3) `place`, the id of the place the focus is in (`axCalc.field`,
    from the window's places table; the place it was last in while something is over it), and `over`, what stands
    over it: `none`, `menu`, `dialog` (a Windows dialog), `palette`, `form`, `error`, `question` and `notice` (a
    notice by its kind), or `choice` (the focus in the choice that stands in a place, `ControlArea`). Every focus move
    of the timeline carries the same as `at`, `axCalc.field|none`.
  - `places`, `goto <place>`, `events`, `press <keys>` and `dismiss` (for the workflow graph's crawl,
    `workflow-graph.md` WG-2.2): the window's places with their words, whether each is a waypoint and on view, the
    controls on view that take the focus and have no place, and the bundle's keys a crawl tries; the focus put on a
    place by its id; the ids of the kinds of event (`EventKind`) raised since the last ask; keys posted as `keys`
    posts them, the answer not waiting for what they open (a Windows dialog holds the thread in a loop of its own,
    which still answers the channel); a Windows dialog closed as its Cancel closes it. No script uses them.
  - `down <key>` and `up <key>` (a script's `held`, below): one key-down of a key with no modifier posted to the
    focused control, the first as a press and every later one, until its `up`, with the repeat's mark (bit 30 of the
    message's second parameter, what `AnswerKeys.IsRepeat` reads), and the key-up. From its first key-down to its
    key-up the key is down in the window's thread's own reading of the keyboard, as a real key is, so that a notice
    the user opens while it is down waits for it to be let go (`OverlayPanel`); a plain `keys` press never is. At
    every key the channel posts (a message it noted as it posted it, by its window, key and parameter, never a key
    known by its scan code alone, which a real key with NVDA could share), that reading is written anew with the run's keys alone down (the press's modifiers
    and the keys held), every other key up: the thread's state can hold keys the run never pressed, and a notice
    opened by a held Enter once waited for three keys and took an Escape pressed after Enter's release as held
    (axList's script 35 on 2026-12-21). Windows keeps only some keys so set (`SetKeyboardState`): Enter and Escape
    stayed down, F1, Space, a letter and the arrows read up again at once (measured on the run's desktop on
    2026-12-21), so a script that needs the key down there holds Enter or Escape. A client that leaves the channel,
    at the end of its requests or killed in the middle of one, lets every key it held go. Not handled before the answer, as `press`: the runner paces them.
  - `keydowns`: how many key-downs the window's own message loop has taken (`MessageCount.KeyDowns`, counted by the
    thread's first message filter; a modifier's and a typed character's left out), `{"taken": 17}`, never which keys,
    in the answer or in a log. The NVDA tier asks it around a key step (section 3, "A key that did not arrive").
  - `menu <name>`: runs a menu command by the name the command palette knows it by.
  - `commands`: the menus' commands as the command palette lists them, each a line with its menus, its key and
    "checked" (what `expect commands` reads).
  - `commands data` (`user-workflows.md` WF-2.3 to WF-2.5 and section 5.2): the window's commands as
    data, one JSON object on one line: the app's name, the title of the notice the window shows or null, and a row
    per menu item the palette would list, then a row per label of the keys with no menu item. A row holds `label`,
    `menu` (the menus from the bar down; empty for a key alone), `key` (the command's key as a chord in the words
    `keys` takes, lower case, the modifiers in the order ctrl, shift, alt; empty for none), `also` (further chords of
    the same command: axDown's Redo is `ctrl+y`, also `ctrl+shift+z`), `keyText` (the key as the menu shows it),
    `mark` (read, open, change, act), `checked` (null for an item that is no check item), `keyOnly`, `ai` (whether
    axKit Tools may see and run it: never a key alone, never a row of axPass, axClipboard or axChatLocal) and `now`, the chord that
    would run the command if pressed at this moment, empty when none would (the focus is elsewhere, a notice
    shows). The key is the one its menu item was given where it was made (`CommandPalette.Keyed`), never read out of
    the text the menu shows: an item whose text describes a place ("Alt+F4", "Enter in the message field"), and the
    editor shell's Cut, Copy, Paste and Select all, whose keys are the edit control's own, have a `keyText` and no
    `key`. A window built before this request answers `commands data` with the palette's lines, which is no listing.
  - `choose <json>`: runs one menu item, found by exactly its label and its menus as the bar stands
    now, `choose {"label": "Word wrap", "menu": "Options, Text"}`, where `menu` takes the first palette line that
    starts with a text. The item is clicked as the palette clicks it: a command says what it says (axDown's "Word
    wrap off"), and a setting that is a check item has its new state said as the palette says it ("Check for updates
    at start, checked"). The answer is `{"ok":true}`, or the error "no menu item <label> in <menus> now" (no such
    item, a disabled one, or a notice that holds the window).
  - `close`: closes the window as Alt+F4 does.
  - `leave` (a script's `away`, below): the window left, as when another window comes in front of it: another window,
    the channel's own (one pixel, titled "axKit test run, another window"), is made on the window's thread and
    activated, so Windows sends the window its deactivation and takes the focus from its control, as Alt+Tab away
    does; the next `activate` brings the window back as a return to it does, and only then destroys the other window,
    inactive by then, so that its end activates nothing. The other window is the thread's own because on the run's
    own desktop no other process's window takes the activation from a window: that desktop has no window in front,
    and each window keeps its own focus. `{"ok":false}` for a window put away (axChatCloud FR-9.6) or hidden.
  - `problems`: what is wrong with the window's command list (app-kit AK-2.4): a key of its own the F1 text does not
    name, a command an earlier one shadows. Every app's first script runs it as `check commands`, after its start.
- **axKit Tools**: the runner can be the MCP client itself (`mcp start`, `mcp call`, `expect mcp`, `refuse mcp`):
  `AxKit.exe mcp` as its child with the run's secret and folder, so that it reads the run's settings and key and never
  the user's. `tests/scripts/mcp` turns the access on and reads the window
  (`docs/axKit/mcp.md` MC-6). It never opens an app through `axkit_open`, which would start it on the user's desktop.
- **Scripts**: `tools/AxAutomate` starts an app with the channel on and runs a script of steps (`mkdir`, `start`,
  `use`, `keys`, `type`, `menu`, `said`, `expect said|focus|state <text>`, `try said <text>` with `iffound <step>` for
  what may not come, such as Claude's trust question, `wait <ms>`, `close`; `file <path> <text>` writes a file, its
  path in quotes when it holds a space; the header of its `Program.cs` lists them),
  each step's result in a report; what a window said stays queued until an expectation takes it; a failing step prints what was said and focused instead. The NVDA test plans become scripts in
  `tests/scripts/<app>/`, one per section, with Claude always on `--model haiku`.
  - `expect commands <text>` and `refuse commands <text>`: the text is matched whole against the palette's lines,
    each a label with its menus, its key and "checked" ("Due date, Options, Sort by"), so its commas are the line's
    own. Several quoted lines joined (`"Open, Context, Enter","Rename, Context, F2"`) match only side by side in
    that order: an expectation may hold a menu's order so, and a refusal so joined would pass whenever the
    commands are not side by side, offered or not, so the reader refuses it before a run
    (`ScriptLines.JoinedRefusal`): one `refuse commands` line a command.
  - A refused text the program can say: a `refuse` line passes when its text is not found, so a misspelt text, or a
    sentence the program no longer says, would pass for ever. So every refused text of `tests/scripts` and
    `tests/nvda-scripts`, a `said` line's mark taken away, is cut at the joints where a window puts its words together
    (". ", ", ", ": ", a number, a quote, a brace, a bracket, a bar, a backslash, a JSON member's name; a sound's name at
    its spaces), and each piece of two letters or more must be found, case ignored, in a string of the code under
    `src` or of the stand-ins of `tools/AxAutomate` (a menu's `&` taken away, and across the holes of an interpolated
    string, the text in each hole found the same way), in a recording under `tests/fixtures` (a streamed reply's pieces
    joined), or in the script's own lines that are not comments and not refusals. A refusal with no such piece (a
    number, a mark, one typed character) is one the rule cannot judge: `RefusalsTests` lists it apart with its kind,
    never as passed, and its list of exceptions (a true refusal of an outside program's words, with the reason) may
    only shrink (`AxWorkflow.Core/Refusals`). A refusal found only across the holes of a string, with no text of two
    words or more found whole (a piece, or the text in a hole), is judged weaker: a sentence the program no longer says
    can still fit a live template that way (`asks to use axKit` fits `{Who} asks to use {tool}`). `RefusalsTests` lists
    it apart in a list that may only shrink; it is mended by expecting, in a check, what the window does show there.
  - An expectation cut short ends where the words change (`docs/axKit/plan.md`, phase 2, lock 2): an expectation of
    speech (`expect said` but a sound's, `try said`, `expect spoken`) that the workflow pages read as cut short
    (`user-workflows.md` WF-7.4) is written whole, unless what follows changes with the computer, the day or the run
    (a path, a date, a count, a name the script made). Checked by reading the same strings as the refusals: its words,
    the mark taken away and case ignored, are looked for whole where a sentence of a string of the code starts (`src`
    and the stand-ins; the string's start, a line break, after ". ", "? ", "! "), else as the longest end of them,
    from the edge of a word, with which a string begins (a hole, a value or another string came before it: "Calculator,
    1 of" ends with the " of " of a list's "{name}, {n} of {count}"), and only then whole inside a sentence of a
    string (a help text that quotes an example). What follows them in that string, to its end or a line break, must
    hold no letter and no digit in one string at least: a hole of an interpolation, a value joined to it or the
    string's end comes next. When every string it matches goes on with fixed words, the script writes them, taken from
    the code's string. An expectation that names the run's folder or a path in it (a backslash first) passes; one no
    string matches is listed apart in `CutExpectationsTests` with why, never as passed, and its list of exceptions may
    only shrink (`tools/AxAutomate/CutExpectations.cs`).
  - `away` (bundle `SPEC.md` AX-7.15, a window left and come back to keeps its focus): the current window left through
    the channel's `leave`, then 300 ms later (`Run.AwayMs`, the step's own moment) activated again by the very
    activation of a `start`, `use` or `adopt` (`Run.BringToFront`). An input step, written alone on its line, with no
    value. A script moves a row or the caret first, so that the place is not the default, then `away`, then `expect
    focus` (and `expect state` for a caret's line and column) where it was. The step fails when the window could not
    be left (a window put away). A hotkey window hides as it is left (docs/axOpen/SPEC.md AS-3.5) and stays hidden:
    its script expects `"visible":false` and shows it again by a second start, a fresh showing by that window's own
    rule. With NVDA the channel's `leave` is not sent: the runner takes the foreground straight from the window, with the
    right it holds for its own process only, for a small window of its own (`RunnerWindow`, titled "axKit test run,
    another window"), so that the window sees another program come in front, as at Alt+Tab to another program (a hotkey window
    hides only for another program); the runner's window ends with the step. The window is brought back as a `use` brings it (section 3),
    only while it still shows a window: one that hid as it was left is not brought back on either desktop, so that
    taking the front does not show it again (the step's detail says "it hid as it was left").
    The scripts named `90-focus-comes-back` use it, one in each app's folder (axChatCloud's are `126-focus-comes-back`
    and `127-focus-comes-back-in-a-question`, the choice in the field's place); axDown's also reads in the window's log
    that the window was activated a second time, so that the step is known to leave the window and not only to ask.
  - `launch <verb> --hidden` (`Window.LaunchesHidden`): a background app started hidden, as the sign-in, the installer
    and the build start it (axOpen, axClipboard, axHelp, axTemplate's launcher). A plain `launch` waits for its process to
    end, which a hidden start never does, and a `start` waits for a pipe that a hidden window opens only at its first
    showing; this form waits for nothing, on either tier. A `wait` after it gives the app the time to take its mutex
    and its hotkey; then a second start (`launch start`) or, with NVDA, the hotkey itself (`keys`) shows the window,
    and `adopt` makes it the run's. `tests/scripts/axOpen/06-first-showing-after-sign-in.txt` (and axClipboard's and
    axTemplate's of the same name) check the first showing after such a start; `tests/nvda-scripts/axOpen-first-showing.txt`
    hears it after one press of the hotkey.
  - `burst <key> ...` and `expect last` (`SPEC.md` AX-7.14): `burst` posts all its presses at once
    through the channel's `press`, none handled before the next arrives, as a fast run of arrows; with NVDA too, the
    one input of that tier that is not `SendInput` (a key sent that way is handled, and its row said, before the next
    reaches the window, which is no burst), so NVDA hears what the window says after the burst and no key of it.
    `expect last` asks the channel's `last` (the window's last word: a list's resting row sent
    again, or its last announcement, whichever came later; when it came; when the last key was posted; the row its list
    rests on) and passes, within 5 s, when the word came after the last key and names that row whole: the row itself,
    or the row with a hotkey window's place after a comma, never a part of it (`AxWorkflow.Core/LastWord`). On the
    run's own desktop that is all it checks: axKit's own resend, the word the window gave. With NVDA it checks NVDA's
    own last word as well (section 3, "Fast keys and NVDA's last word"); until a pass with NVDA has run it, that
    hearing stays owed (`tools/owed.ps1`). The
    resting row is kept off the timeline, so the other expectations do not see it. With NVDA the capture add-on also
    logs every focus NVDA takes as a "focus" line, which the runner never takes for speech (`Speech.Heard`).
  - `quick <ms> <key> ...`: the keys pressed one after another at a fixed pace, `<ms>` from one press to the next, as
    a person's fingers press them, never waiting for NVDA or for the window: `quick 120 down down down` is quick taps,
    `quick 30 down down down` a held arrow's repeat. With NVDA each is a real key (`SendInput`, the press and release
    of `keys`, held 8 ms, without the wait for NVDA's speech that `keys` makes); on the run's own desktop each is
    posted through the channel's `press`, one message at a time at the same pace, so a script plays on both tiers. The
    runner keeps the moment of every press (Unix time, the clock of NVDA's capture log), for `expect last`; the
    step's detail gives each press's milliseconds after the first, which say how well the pace was kept. A pace that
    is missing, not a whole number or 0, or no keys after it, refuses the script before it runs
    (`ScriptLines.BadNumber`).
  - `walk <ms> <presses> <key> ... [| <text>]`: the keys pressed in turn, one press every `<ms>`, `<presses>` times,
    in the focused text control, with a check of every press (the maintainer's report of 2026-12-20: in the
    conversation, Down now and then read the same line again while output arrived). The control is read through the
    channel's `text` (and its `focus` for the caret's line when that is not among the last 60 lines) right before each
    press, right after it and every 20 ms between, until one pace after the last press. Up and Down must move the
    caret by exactly one line onto the line that was next to it, known by its text (from the read before the press, or
    from the neighbours the walk saw in its reads; a text seen with two neighbours is not trusted) or, where none is
    known and the text did not change between the two reads, by its number; Page Up and Page Down by the lines of the
    key's first press, to the very start or end at most; a letter (a quick key) onto the first line in its direction
    that starts with `<text>`; and between two presses the caret must stay on its line, whatever the window puts in.
    The keys it takes are those, Up, Down, Page Up, Page Down and a letter with or without Shift, and at most 1000
    presses (`ScriptLines.BadNumber` refuses the rest before a run). The step fails on a press that did not move as it
    should and on a move of the caret no key made; its detail is the numbers (presses, how each was judged, the
    changes of the text seen and how near each press came to one, what the window said: its announcements, those that
    held a line a press had landed on before them, the presses that landed on a line said before them, the lines said
    twice, the records of the caret's line), then each failure by its press, its lines' numbers and how long before
    the press the text last changed (`AxWorkflow.Core/CaretWalk`). On the run's own desktop each press goes through the
    channel's `keys`; with NVDA it is a real key, and the read after it waits until the window has taken the key: the
    runner asks the window's `keydowns` (section 3, "A key that did not arrive") before the press and before each read
    after it, and judges the first read after the count changed, since the channel answers on the window's thread only
    after the key's message is handled; a window that gives no count is read until the caret moved. A change of the
    text alone never ends the wait: with NVDA a key passes NVDA's hook first, and a reply line that arrived before the
    window had the key made a late move look like none (axChatCloud's script 103, 2026-12-22). The wait ends after
    300 ms at most, and the press is judged as it stands then: a key that never arrived, or that moved no line or two,
    still fails, and the pace of the presses is kept. What the window said before the step is taken and dropped. `tests/scripts/axChatCloud` 103 to 106, the
    scripts "-while-output-arrives", walk the conversation while the stand-in writes at a fixed rhythm.
  - `held <ms> <repeats> <key> [<press> ...]`: one key held down, as a person holds it: its key-downs `<ms>` apart
    with no key-up between, the first the press and `<repeats>` more its repeats, then each press written after the
    key, a tap while it is still down, and one pace later the key let go. `held 50 4 down` is Down held for five
    key-downs; `held 100 2 enter escape` is Enter held, Escape pressed while it is down, then Enter let go. The word and the
    order follow `quick` and `walk`: the pace first, then the count, then the keys. The key is one key with no
    modifier (a held key repeats alone; a press while it is down may have its own, each a key the scripts know); a
    pace of 1 to 1000 ms, 0 to 100 repeats, and the key down 5000 ms at most from its first key-down to its key-up (the
    pace times the key-downs and presses), or the script is refused before it runs (`ScriptLines.BadNumber`,
    `AxWorkflow.Core/HeldPlan`). On the
    run's own desktop the channel posts each key-down (`down`, the repeat's mark from the second on) and the key-up
    (`up`), and a press while it is down through `press`; with NVDA the key-downs are real (`SendInput`, Windows marks
    a key-down of a key already down as a repeat itself), each only while a window of the run is in front, which is
    looked at and never taken while the key is down (taking it is an Alt key press, which would join the held key);
    another program in front stops the step there. Every path out of the step lets the key go: the step's `finally`,
    and again the run's end (`Run.Finish`), as `hold` resumes its thread, since a key left down on the keyboard is the
    worst this step could do; a runner stopped by Ctrl+C during the step, or ending normally, lets a real key go from
    its handlers of those (`Run.LetGoHeldKey`, after which no real key goes down), and on the run's own desktop the
    window lets go every key of a runner that left its channel. Any other end of the runner's process (its console
    closed, Task Manager, `Stop-Process`) is not promised a handler: a real key it held may stay down until that key
    is pressed and let go. An input step; `hold` before it holds the window's thread during it. The detail gives
    the moments after the first key-down: `5 key-downs, the last at +200 ms, let go at +250 ms`. The scripts
    `tests/scripts/axList/34-held-down-at-the-last-row.txt` (a list's edge), `35-held-enter-opens-a-form.txt` (a
    notice the user opens waits for the key), `tests/scripts/axCalc/08-held-keys-on-a-notice.txt` (a notice's answers)
    and `tests/scripts/axChatCloud/115-held-keys-on-a-question.txt` (a question's answers) use it.
  - `held resent <ms> <repeats> <key> [<press> ...]`: the same key held as NVDA passes it on in a text, so that the run's
    own desktop meets what a window gets under NVDA. NVDA takes each key-down of a held Enter, Backspace or Delete in a
    text and sends it on as a fresh press and release (measured 2026-12-22, `src/AxKit.Forms/notes/gotchas.md`: every
    key-down without the repeat's mark, each followed by its key-up 2 to 17 ms later, before the next key-down; a key
    pressed while the key was held came 0.7 ms after such a key-up). So on the run's own desktop the channel posts the
    key-up 8 ms after each key-down, the first's and the last's included (`HeldPlan.ResentUpMs`, the middle of the
    measurement), and every key-down goes unmarked, since its key was up before it; the presses while it is down and
    the let-go come at their moments, as in `held` (the let-go then finds the key up already and sends nothing). With
    NVDA the real NVDA does it, and the word changes nothing. A pace of 8 ms or less is refused before the run (the
    key-up comes before the next key-down). The step is NVDA's in a text, never a list's or a button's: there NVDA
    sends a held key's repeats on marked, as `held` does. `held resent 100 2 enter escape` in
    `tests/scripts/axList/35-held-enter-opens-a-form.txt` is the symptom the pass with NVDA heard on 2026-12-22, on
    the run's own desktop: the form opened by Enter on an item, Escape pressed just after a key-up, and the form still
    open; and `tests/scripts/axCalc/08-held-keys-on-a-notice.txt` holds a question's text to it. The key-up after the
    first key-down, which went to the item's list, is the step's and was not measured: NVDA has no script of its own
    in a list, so its first key-up most likely follows its first key-down sent on in the form's text, which may carry
    the mark; the step reproduces the symptom by the one order, and `HeldEnterTests` holds the likelier one.
  - `hold <after-ms> <for-ms>`: the window's own thread held still for a moment during the next step that presses
    keys (`keys`, `burst`, `quick`, `held`, and `do` by its key), as a busy window's thread is held up; section 3, "A window
    held still". No key, and no input step: a person does not do it.
  - `do <name>` (`user-workflows.md` WF-4): runs a command of the current window by its name, the way a
    user runs it. The runner asks the window for its commands (`commands data`), finds the one command the name gives
    and presses the chord the window says would run it at this moment (the row's `now`), through the same key path as
    `keys`: `ProcessCmdKey`, the key's own condition and, with NVDA, NVDA's handling of the key are what is checked.
    The step's detail says what was pressed: `do Find  -> key ctrl+f`. The name is the command's label ("Find"), or,
    where two commands of the window share a label, the label with its menus as the palette lists them ("Heading,
    Navigation, Next"); it is compared whole, without regard to case, by the one resolver (`AxKit.Core/CommandNames`),
    never as the start of a name. The key is the window's own, read at the moment of the step, so a key changed in a
    key table changes no script. A command with no key as data (none at all, or one its menu item only shows as a
    text) runs by its menu item through `choose`, and the detail says `menu item`. The step fails, with nothing
    pressed: when the command has keys and none acts where the focus is ("the key of Find next (F3) does not act
    where the focus is: " and the focused control's name); when the window shows a notice ("the window shows the
    notice Find: its commands wait"; a notice's own keys are `keys` steps); when the name is unknown or ambiguous,
    with the nearest commands or what to write named; and against an AxKit.exe from before `commands data`. It is not
    for a command that ends the window (`close` and `keys alt+f4` tell the run that the end is meant), nor for a
    control's own keys (`keys`, `type`) or a system-wide hotkey. `menu <name>` takes the first palette line that
    starts with the text.
  - Goals and checks (`user-workflows.md` WF-3): a comment line `# Goal: <title>` starts a goal, what a
    user gets done by the steps under it, and `# Check: <title>` a check, steps that only test (a refusal, a wrong
    input, a state). Each runs to the next such line or to the script's end; the lines before the first are the
    setup. A failing step still stops its script, and the run says for each section whether it passed, failed (with
    the line) or was not run: `-- Goal: <title>` or `-- Check: <title>` before a section's first step, and after the
    last step `Goals: 2 passed, 1 failed, 4 not run` with one line per section; the run's last lines add the counts
    over all scripts. A script without such a line is one goal, titled by its `# Workflow:` label.
    `tests/scripts/axDown/04-find-and-go-to-line.txt` is an example, its commands run by `do`.
  - What a run keeps of the windows' commands (WF-2.7): the current window's whole listing at every
    `check commands` step, and the one row its name came to at every `do` step (`ScriptResult.Commands`), held
    against the command inventory (below).

### The command inventory

`docs/axKit/window-commands.json` holds, by app, every command the windows list as data (`commands data`): its label,
its menus, its key and further keys, the key as the menu shows it, its mark, whether it is a key with no menu item,
and whether axKit Tools may run it; never what is state (checked, which key acts now). It is written from live
windows by the runner and never by hand (`user-workflows.md` WF-2.6 to WF-2.11, format in section 5.3), and the
reference pages, axHelp and the cheap check read it. The rows come from the snapshots a run takes at every
`check commands` and `do` step (every app's first script has a `check commands` after its start; a script places a
further one where a window offers commands its start does not). Never in it (WF-2.8, `CommandInventory.Kept`): a
numbered entry of a list (recent files, open windows), a row that names the run's folder or the profile folder, a
row whose label holds axKit's version ("Check for updates (axKit 5.9.1)", stale with every release), and a row whose
label is the name of something of the computer the run was made on (a program, a device, a folder, a shell): each
such row found gets a rule of its own there, and whoever writes the file reads it whole first. Two such rows are
axTerminal's Session, Switch shell (the shells this computer has, and the user's own) and its Session, Install
PowerShell 7 and Install Git, for Git Bash (shown only where that shell is missing).

The option `--inventory` of the runner says what a run does with it:

- `check`, the default whenever the runner finds the repository (the folder above the program that holds
  `AxKit.sln`, or `--repository <folder>`): every snapshot is held against the file. A row a window lists that the
  file does not hold as it is (a label, menus, key, further keys, key text, mark, key alone or AI flag that differs)
  is named after the run's summary, each once, under "The command inventory is stale (docs/axKit/window-commands.json):
  ...", and the exit code is 3 when every script passed; a failed script's 1 stands. An app the file holds no row
  for is not checked, and the run says so once ("The command inventory has no rows for axClaude yet: its commands
  were not checked"): that is how an app joins later. Every app of the bundle has its rows.
- `write`: every snapshot merged in (a row of the same label and menus replaced, other rows kept), the file written at
  the end when it changed, and one line saying how many rows were added, replaced and removed. Every script plays, as in
  every run.
- `rewrite`: as `write`, and an app is written with only the rows this run saw when it is whole: every script that
  gave a snapshot of it passed, and one of those snapshots was taken with no notice showing. It is how a command that
  left a window leaves the file; run it over a whole folder of `tests/scripts` or over all of it. It also drops a
  command still in its window that no script of the run reached, so every row it drops is named after the summary,
  one line a row under "The command inventory dropped these rows ...", and the exit code is 4 when every script
  passed (`user-workflows.md` WF-2.9b); a write of the whole suite, which writes as a rewrite does, names them the
  same way. Read each before the file is committed.
- `off`: nothing. For a run against a build that is not the repository's, and for `tools\upstream.ps1 -Verify`.

Under `write` and `rewrite` the run also writes the workflow graph, `docs/axKit/workflow-graph.json`
(`workflow-graph.md` WG-2, `tools/AxAutomate/GraphRun.cs`, `tools/AxAutomate/GraphCrawl.cs`): after the
first script of an app that passed and has a `check commands` after the app's `start`, the window is started afresh
on the hidden desktop as that script starts it, in a folder of its own, and crawled: each place on view is reached,
and at each every key a command of the window would run there now is pressed, and every key of the bundle's no
command lists, each landing read from `state` with the first kind of event and the words said; Escape is pressed once
where an action landed on something over a place. Never pressed: a command marked act or a key one holds, an app's
own key, New window, the Context menu's keys (Windows' own popup menu holds the thread on the hidden desktop). A
status bar that changed since the place was first reached (a mode left on, a line moved to) brings a fresh start
before the next key. The crawled apps replace theirs in the file, the others are kept; `tools\map.ps1` prints the map
from it, and `tools\graph-check.ps1` checks the bounds over it (`-Page` prints them, WG-3.4). By
rule (`tools/AxAutomate/CrawlRule.cs`, `MayCrawl`) a window that reads the computer or the user's session is never crawled:
no script of `tests/scripts/axClipboard` (the test desktop shares the clipboard with the user's session), `axOpen` (the
programs installed), `axProcess` (the programs running), `axTerminal` (a shell's output) or
`axMedia` (the sound devices), none of `tests/nvda-scripts`, and none with a `# Needs:` line; nor axFile and
axTemplate, whose keys reach outside the window. The run says so once for each.
  A runner built outside the repository (`nvda-pass.ps1` builds it into `%TEMP%`) finds none and checks nothing.

When a run says the inventory is stale: if you changed a menu, a key or a label, run the same scripts with
`--inventory write`, then `tools\workflows.ps1`, and commit the file with the change that made it differ; if you did
not, the window changed by itself, which is the finding. The cheap check, in `test.ps1` and CI without a window
(`tests/AxWorkflow.Tests/RepositoryWorkflowTests.cs`): the file is well formed and written as the writer writes it,
holds no row the inventory never keeps and no account path, and every `do` step of every script names a command of
it under the app of the window the step reaches (a step whose app has no rows yet is passed over). That the file is
current is the window runs' check, not this one.

### The lint, before a script is played

`tools\lint-scripts.ps1` reads window scripts for the faults that were found late, in a run of the windows or in a
four-hour pass with NVDA, and plays nothing: `AxAutomate --lint` (`AxWorkflow.Core` `ScriptLint`, run by
`tools/AxAutomate/LintRun.cs`) needs no window, takes no lock and writes nothing. One line a fault, `<script>, line
<n>: <kind>: <what to do>`: a step the runner does not know or would refuse before a run (step); a number another
script of the folder has (number); a goal with no step of its own before a check, or a goal of `goal-counts.json`
the script now counts at no action or has no more (check in a goal); a goal that only looks (goal without a step); a
goal or check title twice (title); a `do` step naming no command of its app in `window-commands.json` (do); a start
of axChatCloud without the stand-in's `--claude` in a script that is not live (live); and in a live script or one of
`tests/nvda-scripts`, the first key that answers a notice that arrived by itself with less than 1100 ms of wait since
it was seen (notice wait). Each rule is one the tests or the runner already hold (`ScriptReader`, `GoalCounts`, the
bring's numbers), called and never written twice. With no path it reads the scripts this checkout changed; `-All`
every script of both folders; the last line is `lint: clean, <n> scripts` or the counts, exit 0, 1 for a fault, 2
when a path names no script or the runner does not build. `tools\hand-back.ps1` runs it on a builder's changed
scripts before it plays them; `ScriptLintTests` holds it.

### What the scripts cover, and what stays manual

The NVDA test plans of axDown, axJSON, axRead, axFile, axTerminal, axMedia and axProcess (the
services only read, never started or stopped, since a run with administrator rights would do it for real) are scripts
in `tests/scripts/<app>`, one per section of the plan. Every app of the bundle has its folder there
(`docs/axKit/apps.md` gives each one's count), axChatCloud among them, whose scripts with a live Claude Code run on
Haiku. Every step a script cannot drive is a `#` line naming the plan step and why. What stays manual:

- The menu bar and context menus opened with Alt, F10 or Shift+F10: menu mode needs the foreground; `menu` runs the
  same command by its name. Submenus that fill as they open (Open recent, Recently closed, Open windows) are not in
  the palette's list either.
- The Windows pickers (Open, Save as, Font, the folder picker) and the shell's own windows (Open with, Properties,
  File Explorer, a default program).
- The clipboard: the test desktop shares it with the user's session, so copy and paste steps are not run. Three scripts
  write it on purpose, since the clipboard is what they check: axClipboard's `01-basics` (three test texts), axRead's
  `04-details-and-kinds` (one test picture, for Ctrl+Shift+V) and axDown's `23-copy-and-cut` (a test sentence, for
  the line a copy and a cut say, SPEC.md AX-7.3d). The runner puts the user's text back after its last
  script ("The user's clipboard kept" above); a picture or files the user had there are not kept and stay replaced.
- Alt+Tab itself, Windows' own switcher: the step `away` leaves a window and comes back to it through its channel,
  which is what the window meets (its deactivation, then its activation), but not the switcher; F5 is used instead
  where an app reads its files again (the files changed on disk).
- What only NVDA shows, and sound and video quality: tier 3 and the user's ear.

### The stand-in of Claude Code

For axChatCloud's scripts: a mode of the runner itself, `tools/AxAutomate/StreamStandIn.cs`, whose header is its manual,
which plays a recording of Claude Code's stream to the window (below, "The stand-in of the stream"). It needs no
Claude Code, no network and no model.

- **`AXKIT_STANDIN`.** The runner puts its own program's path into this variable as it starts (`Program.Main`), so
  every window of the run, and the cmd.exe and the stand-in under them, inherit it. A script's `claude.cmd` is one
  line: `@"%AXKIT_STANDIN%" standin --stream <case> %*`, started as the batch stand-ins are, `start claude
  {temp}\<folder> --claude {temp}\claude.cmd`. Only the command line sets the variable: a stand-in script says in
  its `# Needs:` line that it needs `tools/AxAutomate`, and does not run in axWorkflow's window.
- **The guard: no real Claude Code in a run that is not live.** A run whose script's
  `# Needs:` line names nothing live (`ScriptReader.IsLive`; `PlayOptions.Live`, `Run.RealClaude`) puts its own folder
  into `AXKIT_NO_REAL_CLAUDE` for every process it starts: its windows, the cmd.exe of a `run` step, the broker of axKit
  Tools. Unlike the run's secret the variable stays in the environment, so whatever those start inherits it. While
  it is set, Claude Code's one launcher (`ClaudeCodeProgram.LineFor`, which axChatCloud's session and version, the
  stream, AI help and the registration of axKit Tools all go through) starts no program outside that folder: the window
  says "Claude Code was not started: this window is part of a test run that is not live, which starts only the
  stand-in of Claude Code in the run's folder, never the real program.", the log holds it as an error, and the run
  fails at the step during which it came (`Run.GuardRefused` reads what each log gained after every step; no
  `allow` excuses it). Under the same guard Install it now runs no installer, and a window neither checks for
  updates nor installs one (bundle SPEC AX-2.9, AX-3.1; `ProgramInstall.RefusedInRun`): the window says "Nothing was
  installed: the variable AXKIT_NO_REAL_CLAUDE is set for this window, as in a test run that is not live, and such a
  window runs no installer." (or the update's sentences of its own, "No update was installed: ..." and "No update
  check was made: ..."), logs it as an error, and the step fails as for Claude Code: the sentences are one list,
  `AutomationEnvironment.GuardRefusals`, which the windows say and the runner looks for. A command that a `run`
  step or axTerminal runs is not held by this guard. A bare `start` or `launch`, `AxKit.exe` with no arguments, is axChatCloud over the real program:
  stopped by the same guard. A guard the runner inherited is never lifted or moved, so a live workflow played in a
  run's axWorkflow window stays under it. axWorkflow's window plays a workflow live only when its `# Needs:` line
  says so. Beside the guard, `StandInStartTests` reads every script that is not live: a start of axChatCloud without
  `--claude`, and a `run` step that names Claude Code or axKit as a program (the words split as cmd.exe runs them,
  quoted commands, carets, a path's file name without its extension, npm's package, and the text of a file the
  script wrote), fail the build before a run.
- **The stand-in of the stream** (`docs/axChatCloud/stream-mode.md` SM-10.2; `tools/AxAutomate/StreamStandIn.cs`,
  whose header is its manual): the stand-in is a process of lines, as Claude Code is with its stream options. A
  script's `claude.cmd` is `@"%AXKIT_STANDIN%" standin --stream <case> %*`. With `--session <record>` after the case, the stand-in first writes
  `tests/fixtures/records/<record>.jsonl` as its conversation's session file where Claude Code keeps it, under a
  `CLAUDE_CONFIG_DIR` inside the run's folder that the `claude.cmd` sets, so that a window started there after it takes
  that conversation up (script 51); `--session a,b` writes several, each a session of its own, the last
  named the newest (script 58). It answers Claude Code's sign-in, `auth status` signed in and `auth login`
  at once; with `--signed-out` after them, `auth status` says not signed in until `auth login` has run in the folder
  it runs in, the run's home (script 56). It writes no scenario: `<case>` names a recording of the real stream under
  `tests/fixtures/streams` of the run's repository (a path to a `.jsonl` file is taken as it is), so a
  script follows what Claude Code 2.1.327 really wrote. The repository is the runner's own (`--repository`, or the
  folder above it that holds `AxKit.sln`), which the runner hands on in `AXKIT_STANDIN_REPOSITORY` as it hands its
  program on in `AXKIT_STANDIN`: the runner of an NVDA pass is built into `%TEMP%` and has no repository above itself
  (without it, each stream script of an NVDA pass would end with "Claude Code ended right after it was started").
  The lines Claude Code wrote go to standard output in their
  order, 150 ms apart at most. Where the recording has something the host wrote (a message, a request, the end of
  the input), the stand-in waits until the window has written that kind of thing, so the window's own writing
  moves the play on: the script types a message, and the turn follows. The window's own text is put where Claude
  Code's line sends the message back, and the name the window gave a request where the recording answers it. A
  request the recording does not have, the first request of every start among them, is answered as Claude Code
  answers it; the first request's answer lists some of the slash commands Claude Code 2.1.332 listed
  (docs/axChatCloud/stream-mode.md SM-5.8), `/help` not among them. Where the recording's Claude Code asked, the stand-in asks the window as Claude Code does on its stream
  (docs/axChatCloud/stream-mode.md SM-7.3): a control request `can_use_tool` with the recording's call and, when the
  record has them, Claude Code's suggestions, reason and who asks, answered by the window's control response with its
  id; an interrupt meanwhile takes the question back. The script answers it in the control area. The
  lines that follow in the recording are those of the recorded answer, so a script answers as the recording did
  (`tool` was allowed, `denied` refused). A recording that ends with a code that is not 0 ends the stand-in there,
  as Claude Code ended. A hand-written record `repeat` (never in a recording) writes its `lines` `times` times, a
  round every `every` ms, `gap` ms between two lines of a round, with `{n}` in them the round's number and `{n-K}` that
  number less K: output at a fixed rhythm, for the scripts that walk the conversation while it arrives (103 to 106).
  `stream-standin.log` in the working folder says what it did, kinds and numbers only, and
  what the window answered (`run findstr /c:"the window's answer was allow" <folder>\stream-standin.log`): the
  answer's kind, how many permission updates came back and, in fixed words, whether they are the suggestions the
  question carried, unchanged, and whether the call's input came back as asked (`tools/AxAutomate/GivenBack.cs`; script
  111 holds the lasting yes so). Every
  such script first answers the folder's question (`expect said Start Claude Code in this folder?`, `wait 1500`,
  `keys tab`, `keys enter`), and waits 1500 ms before it answers a question the user did not cause, as a notice's
  keys are held that long. `tests/scripts/axChatCloud/37` to `43` are the scripts. The same second
  runs each time the focus reaches such a question or notice (bundle AX-6.4, rule 4): a script waits a second
  before a key that answers after the focus came to a question's list from the conversation, after a notice over
  it closed, and in the message field after a question closed and gave the focus back.

### The stand-in of a chat server

axChatLocal's scripts (`tests/scripts/axChatLocal`) talk to a chat server over HTTP, and no script reaches a real one
(docs/axChatLocal/SPEC.md CH-9.2). A script with the header line `# Chat stand-in: <port>` gets, for as long as it plays,
a listener of the runner's own on `127.0.0.1:<port>` (`tools/AxAutomate/ChatStandIn.cs`), which answers each request
with a recording of `tests/fixtures/chat/openai-chat` (their README), byte for byte as llama.cpp's server sent it and
in its recorded timing, then closes the connection. The script chooses the recordings by the address it types on
a connection's page or writes into a saved connection, `http://127.0.0.1:<port>/<models recording>/<reply recording>`: the model list is answered with
the first, a message with the second (`models/reply-lines` for a reply of eight seconds to stop, `models-no-key/...`
for a key refused at Go, `models/bad-request` for a refused message). A reply of several recordings joined by `+`
answers the address's messages in turn, the last for every one after it (`models/reply-short+too-long+reply-short`,
axChatLocal's script 11). A models recording written `late-<recording>` is answered with that recording five seconds
late (`late-models/reply-short`, axChatLocal's script 03): a Go that takes a while, so that a message can be sent
meanwhile. Any other request gets a 404 of the stand-in's own. Nothing leaves the computer, so the script's `# Needs:` line names no network and the script is not live; the
listener is in the runner's process and goes with the script, so nothing outlives it.

An address under `/router` (`http://127.0.0.1:<port>/router`) is llama.cpp's router (docs/axChatLocal/SPEC.md CH-10.3):
answered with `tests/fixtures/chat/llama-router`, with the little state a load and an unload change
(`tools/LlamaStandIn/RouterState.cs`): the model list, a load that is "loading" and then "loaded", a load of the model
"broken" that fails, an unload, the chat list and a reply.

### The stand-in of llama-server

axChatLocal starts the user's llama-server itself (CH-10), and no script starts the real one. `tools/LlamaStandIn` is a
small program built beside the runner (a project reference), whose path the runner puts into `AXKIT_LLAMA_STANDIN`
for its windows and run steps; a script writes it into axChatLocal's settings as the server program, beside a model folder
of its own run folder:

    mkdir models
    mkdir home\AxKit
    run echo {"serverProgram": "%AXKIT_LLAMA_STANDIN:\=\\%", "modelsFolder": "%CD:\=\\%\\models"}> home\AxKit\axChatLocal.json

Started with `--help` it prints the help of b12810; started as axChatLocal starts the server, it writes
`<model folder>\llama-stand-in.txt` (the arguments, the port, key file, folder and preset as `<port>`, `<key file>`,
`<models folder>` and `<preset>`; the `HF_` and `LLAMA_` names of its environment; whether the key file held one key
and was removed after the server answered; the preset's lines), which the script compares with `run fc`, and answers
as the router does from the same recordings, with the key of the key file. A file `stand-in-end` in the model folder
ends it with code 3, a server that ended by itself. A script with the header line `# Llama stand-in` also gets, while
it plays, an `HF_TOKEN` and a `LLAMA_ARG_HOST` of no worth in the runner's environment, which the windows inherit and
the launcher must leave out (`tools/AxAutomate/LlamaStandInRun.cs`).

### The core set

An app's core set is the few goals that must work every day, each held by a `# Goal:` of a window script that ends at
rest: the program ready, the focus in the field where the user types, and a message that goes and is answered. The
file is `docs/axKit/core-set.json`: for each app that has a set, each goal's words, its script, the title of the goal
that holds it, and whether the script is live (needs the real program). Only apps that have a set are named; axChatCloud
has one, over the stream: its goals over the stand-in, and the same goals against Claude Code itself in one live
script; axChatLocal has one over the chat stand-in, whose goals assert each sound the user hears as a
sound (Ready, Sent, the working music, the reply's sound, the done chime, the failure's sound). `CoreSetTests` fails when a goal or a script the file names is missing, or a script's `# Needs:` line says
otherwise than its `live`. `tools\upstream.ps1 -Verify` runs an app's core set, after the program's unit tests, in
place of the app's whole folder of scripts (section 4).

## 3. NVDA in the loop

For what only NVDA can show: what it reads on a focus change, whether a notification cut it off, the order of
speech. NVDA follows the foreground window and the real keyboard, so this tier takes the machine: it runs when the
user says so and steps away, never on its own.

NVDA refuses to be started from the assistant's process ("Access is denied"), so the user installs it: the folder
`tools/nvda-capture` copied to `%APPDATA%\nvda\addons\axkitCapture`, then NVDA restarted.

- **An NVDA add-on of the bundle's**, `tools/nvda-capture`, which records every speech sequence NVDA speaks to
  `%TEMP%\axkit-nvda-speech.log`, only while the file `%TEMP%\axkit-nvda-capture.on` exists, so that nothing the user
  hears in daily use is recorded. Installed once with the user's consent through NVDA's add-on store dialog. The
  runner makes that file, and takes away one an earlier run left, only while it holds the run lock, so a run started
  on the hidden desktop during a pass waits for the pass and never switches its capture off (`FrontTests`).
- **The same scripts**, run with `--nvda`: the window is activated, the keys go through `SendInput` as a keyboard's
  do, and `expect spoken <text>` reads the capture file. A `do` step presses its command's key the same way, and a
  command with no key runs through the channel's `choose`, as `menu` does; the key's name is read from the same
  vocabulary as the channel's (`AxKit.Core/KeyChord`), so a chord a window lists is one this tier
  can press. NVDA's own modifier (`nvda+1`) is this tier's alone.

The tier is `--nvda` in `tools/AxAutomate` (the windows on the user's desktop, brought to the front through the
channel's `activate`, keys and characters through `SendInput`, `expect spoken`, `refuse spoken` and `spoken` over the
capture log (a refused text of one character is a typed character NVDA said by itself, never a letter inside a
sentence, and is looked for also in what NVDA said before the last sentence an expectation matched, since the letter
comes before the sentence its key brings; `Speech.Holds`), the capture switched on for the run and its log deleted
after it). The NVDA scripts live apart, in
`tests/nvda-scripts`, so that a run of `tests/scripts` never takes the machine:

```
dotnet run --project tools\AxAutomate -c Release -- tests\nvda-scripts --build --nvda --report nvda-report.md
```

Typed so, the runner takes the keyboard at once: it speaks its warning as it starts, with no countdown before it and
no look at whether someone is at the computer. So a pass is started through `nvda-pass.ps1` (below), which has both;
the line above is the runner's own form, for knowing what that script runs.

Who warns before taking the user's desktop: the spoken sentence, the countdown from ten and the stop at
a key or a mouse move are one script, `tools/spoken-countdown.ps1`, which the two scripts that take the foreground
or the keyboard dot-source: `nvda-pass.ps1`, and `tools/store-screenshots.ps1`, whose windows open in front for the
Store's screenshots. A new script of that kind takes the same countdown.

### From a Claude session

The assistant runs this tier itself to hear a change as NVDA speaks it, in the same session as the change:

1. The add-on is installed and current: `%APPDATA%\nvda\addons\axkitCapture\globalPlugins\axkitCapture.py` the
   same lines as `tools/nvda-capture`'s (a changed add-on is copied by the user and NVDA restarted); `nvda-pass.ps1`
   compares them and stops when they differ. Nothing else of
   NVDA's is needed: not the Speech Viewer, not the user's own plugins in `%APPDATA%\nvda\globalPlugins` or the
   scratchpad.
2. Build `AxKit.exe` and the runner into scratch folders (never the running app's `bin`; `nvda-pass.ps1` does both),
   and write the steps into the app's script in `tests/scripts/<app>`, or into a script of `tests/nvda-scripts` for
   what only NVDA shows; a first run without `--nvda` on the test desktop finds the focus order and the texts without
   taking the machine.
3. Ask the user through the question tool to step away, saying how long. The answer is the go: the run is started at
   once. `nvda-pass.ps1` itself holds the rule, and speaks before it takes anything (the user's ask of 2026-11-21,
   after he touched the keyboard not knowing a pass was about to start): Windows' voice says at the script's start
   "NVDA test pass being prepared", and right before the runner takes the keyboard "NVDA test pass. Press any key
   to stop it", then counts from ten to one, a number a second (his words on hearing a longer form: "shorter
   sentence and just count down from ten"). A key or a mouse move after that sentence began stops the pass for
   good: "Stopped. No test pass." `.\nvda-pass.ps1 -WarningOnly` plays
   the warning and the countdown alone, for hearing them, and starts nothing.
4. The run records "Running NVDA tests. Please do not touch the keyboard or mouse." in Windows' own voice (SAPI, not
   NVDA, so the capture holds only what the windows made NVDA say, and no window takes the focus) into a wave file and
   plays it in a loop (the user's ask), then takes the foreground and the keys. From the first script on the warning
   says where the pass is (the user's ask of 2026-11-18, who came back into a pass and could not tell how long it would
   keep the keyboard): "Running NVDA test 3 of 172. Please do not touch the keyboard or mouse. 169 tests remaining.
   About 1 hour 10 minutes left.", recorded anew for every script and looped until the next one's; the last script
   says "This is the last test." The time is what the scripts still to come took the last time they passed with NVDA
   listening, kept in `%TEMP%\axkit-nvda-times.json`; a script without a kept time counts as the average of the run
   so far, and the first script of the first pass on a computer says no time. The words and the estimate are
   `PassProgress` of `AxWorkflow.Core`, with their tests; the run prints each as "NVDA tier: ...". When it is over the
   loop stops and Windows' voice says "NVDA tests finished. The keyboard is yours." Each line waits until NVDA has
   started nothing new for a few seconds (3 before, 4 after, at most 30): NVDA's audio ducking lowers Windows' voice
   when they overlap, and without the wait NVDA reads the closing windows after "finished" (seen 2026-10-31).
5. Read the result lines, filtered of account paths: each `expect spoken` prints what NVDA said up to the match,
   `[cancel]` where NVDA cut its speech (a key press does). The capture is on only during the run and its log is
   deleted after it.

### The NVDA pass of every app: `nvda-pass.ps1`

The NVDA test plans are run by the assistant: `.\nvda-pass.ps1 [<app>] [-NoBuild] [-Part <n> -Of <m>]` builds
into `%TEMP%\axkit-nvda`, gathers `tests/scripts/<app>` (every app without a name) and the scripts of
`tests/nvda-scripts` whose names start with the app's, and runs them with `--nvda`. Under `--nvda` every
`expect said` is an NVDA check as well: what the window announced must also be spoken by NVDA within 5 s, a focus
move by the control's name (NVDA says the role and the value in its own words), while a value and a sound are not
speech of the window's and pass as they are; the step's line ends with "|| NVDA: " and what NVDA said, and the run's
last lines name the scripts where NVDA did not speak what the window said, apart from the window's own failures.
"Spoken" means NVDA started the text: a key press cuts speech, and `[cancel]` in what NVDA said marks where. So the app scripts, written from the plans, are the plans as heard; a step only NVDA can show (a cancellation,
the order of speech, a state NVDA reads from the control) goes into `tests/nvda-scripts` as `<app>-<what>.txt` with
`expect spoken` and `refuse spoken`. The report is `%TEMP%\axkit-nvda\report.md`; the console shows the result lines.

A part of the pass again: `-Only <pattern>, ...` plays only the scripts whose name, or folder and name,
match (`.\nvda-pass.ps1 -Only '*-stream-*', 'axMedia\03-playing.txt'`), so that what a whole pass failed is heard
again after its repair in minutes, and each run enters its goals in the workflow record as the whole pass does. And
`-Inventory check` or `off` hands the runner's `--inventory` mode on. `-Inventory write` and `rewrite` are refused
with words: under them the runner also writes the workflow graph, crawling every place of each app's
window, and with NVDA listening that crawl would run on the user's own desktop with the keyboard taken. The rows of
an app whose scripts are all live (axHelp's) are written on the hidden desktop, where `tools\run-scripts.ps1 -Live`
plays the live scripts (`.\tools\run-scripts.ps1 tests\scripts\axHelp -Live -Inventory write`, then
`tools\workflows.ps1`), whenever a pass names one of them as stale; the pass prints the rows it names.

A window script that needs a switch of the Test build cannot pass on the published program. It is left out of the pass
with NVDA, and there is no second suite for it. A list of such scripts is kept, to run once before a full release, or
they are dropped if they stay few (the maintainer, 2026-12-26).

The whole pass in parts: `-Part <n> -Of <m>`. The whole pass takes more than three hours and a background task of the
assistant is stopped after two, so the pass is played in parts (three for the whole pass, the night of 2026-12-21).
The scripts the pass would play with the other options (an app, `-Skip`, `-Class`) are taken in the order it plays
them and cut into m parts of about the same number of scripts, the largest as small as it can be: each app's folder
stays whole while that leaves no part empty and no two parts further apart than the largest folder's count, else the
cuts go between scripts; the NVDA-only scripts (`tests/nvda-scripts`) are always in one part, so that each plays
once. The same options give the same parts. `.\nvda-pass.ps1 -List -Of 3` prints the three parts with their counts
and folders, to be read before the user steps away, and `-List -Part 2 -Of 3` the scripts of one; neither starts
anything. Part 1 builds; a later part plays that build (`-Build` builds again) and refuses when there is none, so that
the parts of one pass hear one build. `-Part` beside `-Only` is refused: `-Only` picks scripts by hand.

At the end of every pass, with parts or without, the report is kept: copied through `tools/redact.ps1` into the work
folder `%TEMP%\axkit-work` as `nvda-report-<yyyyMMdd-HHmm>.md` (with a part, `-part2of3` before `.md`), the line that
names the copy printed (`tools/keep-report.ps1`), so that the next part does not write over what this one heard. The
last line the pass prints is `exit <code>`, the one line a coordinator reads of a run in the background.

Two rules of the tier: a key is sent only while a window of the run is in front (the
runner brings the current one back, and fails the step rather than type into the user's own window, which the
foreground reached between scripts); and the navigation keys go with the extended flag and their scan codes, since
without it Home, End, the arrows and the page keys are the numeric keypad's, which NVDA keeps for its review cursor.
A `start`, `use` or `adopt` brings its window to the front and waits until NVDA has finished reading it: NVDA reads a
window that comes up whole, and ignores what a window behind another program's announces, so a script's second
window must be `use`d before its steps. `-Skip axChatCloud` leaves out the slowest app, whose replies need the network.

What a step that the window passed and NVDA failed ("|| NVDA did not speak it") has meant so far, in this order of
likelihood: two notifications raised back to back, of which NVDA drops the second (axTerminal's "Done" after the
command's last line, its "Ready" after a shell's banner; the fix is one notification, AX-7.3); an announcement made
before the window was activated, which NVDA ignores (axMedia's "No sound or video files" as it opened;
`AxKitForm.Announce` keeps such an announcement for the activation); a window behind another program's (the script's second
window, not `use`d). "NVDA spoke it only after N s" means NVDA was slow, not silent: the step fails, and the cause is
worth a look at what NVDA was reading. A failure with the keys at fault reads "no window of the run is in front" (another program came up and stayed, although the runner took the foreground twice). A
key the window never answered, with NVDA naming it in its input help (`keys nvda+1` before and after it) and no command
of its own, is taken by another program's hook or hotkey: Windows Magnifier keeps Ctrl+Alt+H, K, L and M while it
runs (2026-11-01); `Get-Process Magnify` tells, and a `RegisterHotKey` probe tells for registered hotkeys. A failed
`expect said` prints what NVDA said meanwhile, which is where such a program shows first.

How the keys and the matching are paced to NVDA: a key goes as fingers press it, the modifiers a moment
before it and let go a moment after, and the next key waits until NVDA has started to say something for this one (at
most 400 ms), since NVDA takes the keys it has scripts for off the hook (Ctrl with an arrow, Home, End) and sends them
on itself, and one of two sent in the same instant is lost now and then. An `expect said` matches the sounds and the
speech as two streams, since a sound plays at once while its text may wait to be joined to another (AX-7.3); a text
later in the announcement the last expectation matched counts ("Sent. hello. Done" answers Sent, then Done); two
neighbours may come in either order, on the window's side (a Fetch and a Pull pressed at once say "Working…" and
"Fetched" in the order the keys' pace decides) and on NVDA's (a notice closing says "Not found" and then gives the
focus back; NVDA says the focus first), since what the last expectation took is looked at again. A bare
`expect said` (no mark) never takes a part of a line read before the last input step (a focus move or a value recorded
then): such a line answers it only whole and as written (`Window.ReadEarlier`), so that "expect said Stopped" never
takes the conversation's line "stopped" that a read three steps earlier said while the reply still ran. `BareSaidTests` lists every bare expectation a line read earlier in its script holds in another case, each with why.

What the tier guarantees on the user's desktop, so that a pass never reaches the user's own window:

- **No window outside the run is listed, messaged or closed** by a window of the run ("Only the run's own windows" in
  section 2), whatever a script asks: Close all windows closes the run's windows, a hand-over finds the run's window
  or none.
- **No key goes to a window outside the run**, with one exception. Before every key the runner looks at the
  foreground (`Run.InFront`, the rules in `AxWorkflow.Core/Front`): with a window of the run in front the key is
  sent. Otherwise the current window is asked to activate itself, with the runner's leave, which is enough whenever
  Windows grants the runner the foreground. It does not when the desktop is in front as the pass starts, or the
  runner's terminal is behind another program: half a second later, and once more a second after that, the runner
  takes the foreground itself (`Native.TakeForeground`): Alt goes down, the runner sets the run's window in front,
  Alt goes up. That Alt going down is the one key that reaches a window outside the run (the desktop, or the user's
  window that came up between scripts); a window that only sees Alt go down opens no menu and loses the foreground at
  once. The Alt going up reaches the run's window, which saw none go down and so opens no menu; the runner asks it
  all the same (the channel's `activate` answers `menu`), and where its menu bar is active presses Escape, only
  while that window is in front, until it is not. After three seconds without a window of the run in front the step
  fails with "no window of the run is in front; the key was not sent".
- **A step's window is the one in front.** Right after a `start`, a `use` or an `adopt` the window made current
  must itself be in front, when it shows (`Front.Is`): with another window of the run left in front, the keys of the
  steps that follow would be typed into that one. The runner brings it forward by the same moves, and when the
  other window still has the foreground after three seconds the step fails with "another window of the run stayed
  in front ...". A current window that shows nothing (a background app started hidden) is left as it is.
- **The run gives up at once when it cannot start.** When the first window of the whole run that shows cannot be
  brought to the front, the run stops there: one line, "The NVDA tier could not bring its window to the front: ..."
  with the program whose window stayed in front (never a title), then "STOPPED", no further script, exit code 2 (the
  run could not start), and Windows' voice says the keyboard is free. A locked session is the likely cause. Once a
  window of the run has been in front, a later failure of the kind is one step's and the pass goes on. A background
  app started hidden shows no window and stops nothing.

None of the foreground part can be run while the user is at the keyboard, so it is checked by its unit tests
(`FrontTests`) and by reading; a pass confirms it by its first script.

Side effects of the tier on the user's own session: axClipboard's script puts three test texts on the real clipboard (the
runner puts the user's text back after the last script), and axPass's leaves the copies to the pass by ear for the same reason; the windows of the run come
to the front of the user's desktop and go again.

When to run it: after a change to focus, keys, announcements or an edit control (the app's alone, at a time the user is away), and the whole pass
once, before a release, in place of asking the user for a pass by ear. A pass writes when each goal
last passed into `docs/axKit/workflow-record.json` by itself, and what it found is written into
`docs/axKit/nvda-test-record.md` as "run by the assistant through nvda-pass.ps1" with the commit. What stays the
user's: sound and video quality, the Start menu and Explorer (outside the windows), and how a change feels to use.

### One utterance, one expectation

NVDA says a control's name, its role and its first line in one utterance ("Settings edit read only multi line The
settings file was read, ..."), and a list's whole name in one. `expect spoken` takes the first utterance that holds
its text, with everything before it (`Speech.Take`), so a second `expect spoken` for other words of the same utterance
waits 15 s for what already passed: six of the nine NVDA scripts that failed at their first hearing on 2026-12-21.
The words of one utterance go into one line, NVDA's own words between them as a pass heard them.

`OneUtteranceTests` holds it by reading `tests/nvda-scripts`: two `expect spoken` lines one after the other with no
input step between them (`ScriptReader.IsInput`: a key, a `type`, a `use`, a `start` ...; other lines between do not
part them) fail when the script's twin, a window script of `tests/scripts` it names in its comments
(`tests/scripts/<app>/<name>.txt`), read both texts at one moment of the window: in one `expect said` value, or in the
`expect focus` lines of one stretch without an input step, which read one focus and so what NVDA says as one
utterance. A pair that NVDA says apart all the same (the word "Attention", then the question; a list's name, then its
row) says why on the line right above its second line:

```
# Two utterances: NVDA says the list's name, then its row on its own.
expect spoken Explain this command
```

The rule looks only where the twin can tell: a pair of a script that names no twin, or whose twin split the words
over two moments, is not caught, and a twin named that is not there fails the test.

### A refusal and the run's own folder

The run's folder is named after its script (`%TEMP%\axkit-automate\<id>\axList-your-reports-window-42`, `{temp}`), and
the run's home folder is under it (`home\AxKit\reports`); a window's title that holds such a path is said, listed and
answered whenever the window is. So a refused word that stands only in that path failed scripts that were right:
`refuse mcp reports` met the folder's name in a title, `refuse spoken Home` the home folder (2026-12-21). Before a
refusal of any kind (`refuse said`, `spoken`, `mcp`, `focus`, `state`, `list`, `text`, `commands`) judges a text,
every path of the run's folder is taken out of it (`AxWorkflow.Core/RunPaths`): the folder as the run was given it,
with back slashes, with forward slashes and with doubled back slashes as JSON writes it, case ignored, where a
separator, the path's end or the text's end follows it, and the rest of the path up to its end: a white space, a
control character, a comma, a semicolon or a character no file name holds (`< > : " | ? *`). A name with a space in it
is cut at its space, and a path written shorter than the run's folder (its name alone) is not cut. A refused text that
names a path itself (a back slash or a slash in it: `refuse said ! \p`, `refuse mcp AxKit\\reports`) sees the text
whole, so a refusal of a path in the run's folder is written with its separator. The failure line says what the
refusal met, whole, as before; an expectation is never changed.

### Two classes

The scripts heard with NVDA are of two classes (the maintainer, 2026-12-15: "workflow stabilization and these ux
refinements like hitting enter twice"):

- **`workflow`**: a script that walks a task a user does, from its start to its result, and proves that NVDA says
  each step of it. Every script of `tests/scripts/<app>` is a workflow by its folder, and says no class.
- **`refinement`**: a script that pins how one key or one sentence sounds: a pause, an order of words, something
  that must NOT be said, an edge. It is often a workflow's step heard closer, with what only NVDA shows.

A script of `tests/nvda-scripts` says its class on the line after its label, `# Class: workflow` or
`# Class: refinement`, a header line like `# Needs:` that the pages leave out (`NvdaClassTests` holds every script to
it). `.\nvda-pass.ps1 -Class refinement` plays one class (with an app's name, that app's scripts of the class),
alone or with `-Only`; `-List` prints what a pass would play, each script with its class, and starts nothing.

### Fast keys and NVDA's last word

The maintainer's report, confirmed by a sighted friend: arrowing quickly through a question's answers in axChatCloud,
NVDA's last word was a row other than the one the list rests on, so he trusted no list until he had gone up and
down again. No check had pressed real keys quicker than NVDA speaks and then read what NVDA said last: `keys` waits
for NVDA's speech after every key, `burst` sends no real key, and `expect last` read only the window's own record.
So, with NVDA listening:

- `quick <ms> <key> ...` (section 2) presses real keys at a person's pace and never waits for NVDA.
- `expect last`, after a `quick`, a `burst` or any step that pressed keys, checks the window's record as on the
  run's own desktop, then waits until NVDA's capture log has gained no line for 1.5 s (10 s at most), takes the last
  `speak` line written after the step's last key, and passes only when that word names the row the list rests on and
  no other row of the list (`AxWorkflow.Core/HeardLast`, the rows from the channel's `list`): the row whole, without
  regard to case, NVDA's "2 of 5" at the end aside, and no other row in it unless that row is a part of the resting
  row, since an answer "Yes" is inside "Yes, and do not ask again" and a word that says the longer answer names that
  one. A last word that NVDA cut off after starting it, and did not say again, fails too (`HeardLast.Cut`: a `cancel`
  line later in the log than the last word). Passed or failed, the step prints its judgement and the timeline from
  the step's first key: every key, and every line of the capture log (speak, cancel, focus), each with its
  milliseconds after the first key, then the row the list rests on and NVDA's last word. That is the measurement a
  repair is chosen from, and on a pass the proof of how close it was; it goes to the run's output and its report
  (`%TEMP%\axkit-nvda\report.md` for a pass), never to a log of the apps. The scripts that measure it play stand-in
  fixtures, so their rows hold no private text.
- The capture log holds when NVDA queued each utterance and when it cut its speech, not how much of an utterance
  the synthesizer had spoken before a cut: a row cut by the next key was heard in part or not at all, which the
  timeline shows as its `speak` line with a `cancel` after it. With real keys the window's own `last` has no key time (the channel posted none), so
  the window's half of the check then holds only that its last word names the resting row.
- The timeline's line before NVDA's last word measures the wrong row after the last key, as data that judges
  nothing yet (`HeardLast.WrongRow`): how long NVDA was saying a row other than the resting one, from the first
  `speak` line after the last key that does not name the resting row (by the matching of the check) to the next one
  that does, and how many `speak` lines after the last key named another row: `wrong row after the last key: 212 ms,
  2 rows`, `... to the end, 1 row` when a wrong row was the last word, `... none`.
- An inventory names every check with NVDA that presses real keys, so that each list and each dialog is seen to have
  one. A check that holds Enter down proves that a held Enter is no second press and answers nothing (the maintainer,
  2026-12-20).

### A window held still

The maintainer's report that the list "is not keeping pace with my arrow keys" came from a window whose thread is
often busy for a moment (a very long conversation, builds beside it). On a quiet window the keys are handled as they
come; `hold` makes the busy moment on purpose, so that its effect on NVDA's last word can be measured.

- `hold <after-ms> <for-ms>` arms a hold for the next step that presses keys (`keys`, `burst`, `quick`, `held`, and so
  `do` by its key). When that step presses its first key a clock starts; `<after-ms>` later the current window's own thread
  (the thread of its shown window, `GetWindowThreadProcessId`) is suspended, and `<for-ms>` after that it is resumed.
  With `<after-ms>` 0 it is suspended before the first key, so every key of the step waits, as real keys wait in a busy
  window's queue. Only that thread is held: never the whole process, never another process. A number missing or not
  one, a moment over 2000 ms, a length of 0 or over 2000 ms (`ScriptLines.MaxHoldMs`; Windows calls a window "not
  responding" after about 5 s) refuses the script before it runs.
- The key step returns only after the resume, which its `finally` makes sure of, and the run's end resumes once more
  a thread still held (`Run.Finish`), so no path leaves a window frozen. The timing runs on a thread of the runner's
  own (`ThreadHold`): on the run's own desktop a key goes through the channel, which the window's thread answers, so a
  key sent while the thread is held waits in the runner's own send until the resume.
- The key step's detail gives the hold's real times after its first key: `hold: suspended at +45 ms, resumed at
  +347 ms after the first key`.
- What each tier holds: with NVDA the keys are real and wait in the window's own queue while NVDA hears them at once
  (its keyboard hook is in its own process), and NVDA's questions to the window wait until the resume, which is the
  report's case. On the run's own desktop the first key sent while the thread is held waits in the runner (the
  channel's answer), and the keys after it go one by one as soon as each is answered, at no pace: the window's
  resend is checked, NVDA's hearing is not.

### A key that did not arrive

With NVDA, a Tab key the runner sent after a server's stop never reached axMCP's window: Windows took it and the
window's message loop never saw it, and the script failed ten seconds later in an expectation, with nothing that said
the key had not arrived (`nvda-test-record.md`, "Owed: a Tab key that never reached axMCP's window"). So, with NVDA:

- Before the first press of a step that presses real keys (`keys`, `quick`, `do` by its key, `held`) the runner asks
  the window's channel for `keydowns`, the count of key-downs its own message loop has taken (the thread's first
  message filter, `MessageCount`; a modifier's and a typed character's left out), and keeps it with how many keys the
  step sent and the step's line. A `burst` or a `walk` clears what was kept; a `walk` asks the count around each of
  its own presses, to read the caret only after the window has taken the key (section 2, "walk").
- When a later step fails, and when the script fails after its steps, the runner asks again, and the failure's detail
  gains one sentence when the window took fewer: "The window took none of the 1 key sent by line 132.", "The window
  took 2 of the 3 keys sent by line 40." (`AxWorkflow.Core/KeysTaken`). When every key arrived nothing is added. It
  is a fact added to a failure, never a failure of its own and never a second press: a key may rightly pass the
  window's loop by (a Windows dialog, the shell's menu, a key NVDA keeps for itself), and a key sent again would hide
  the fault a user can meet.
- Windows' own answer is held too: when `SendInput` takes fewer inputs than it was given, the key step fails there,
  "Windows did not take the key ctrl+f", with every key that went down let go first (`Native.NotTaken`; a `type` step
  likewise, "Windows did not take the character").
- On the run's own desktop the keys are posted through the channel, which answers for each: nothing of this runs
  there, and no step asks `keydowns`.

**How each step travels with NVDA.** What each step sends to the window and what it reads, with NVDA listening
(`ScriptLines.WithNvda`; `NvdaPathTests` holds this table to it, so a new step comes with its row). On the run's own
desktop every key and character is posted through the window's channel and nothing reads NVDA.

| Step | Sends, with NVDA | Reads, with NVDA |
| --- | --- | --- |
| `keys` | a real key (SendInput); the next waits until NVDA starts to speak, 400 ms at most | nothing |
| `quick` | real keys (SendInput) at the step's own pace, never waiting for NVDA | nothing |
| `walk` | real keys (SendInput) at the step's own pace, never waiting for NVDA | the window's own record or answer |
| `held` | a real key (SendInput) held down: its key-downs at the step's own pace with no key-up between, its presses while it is down, then one key-up | nothing |
| `type` | real characters (SendInput) 20 ms apart, then a wait until NVDA starts to speak | nothing |
| `template` | real characters and keys, as type and keys send them | nothing |
| `do` | the command's real key, as keys sends it; a command with no key through the channel's choose | the window's own record or answer |
| `burst` | keys posted through the channel all at once, no real key | nothing |
| `menu` | a channel command no key carries | nothing |
| `close` | a channel command no key carries | nothing |
| `start` | a window started or made current, brought to the front, then a wait for NVDA's reading | nothing |
| `launch` | a window started or made current, brought to the front, then a wait for NVDA's reading | nothing |
| `adopt` | a window started or made current, brought to the front, then a wait for NVDA's reading | nothing |
| `use` | a window started or made current, brought to the front, then a wait for NVDA's reading | nothing |
| `away` | the window left through the channel, no key, then brought to the front again as a window made current is, and a wait for NVDA's reading | nothing |
| `mcp start` | a request of axKit Tools, the runner its client | nothing |
| `mcp call` | a request of axKit Tools, the runner its client | nothing |
| `run` | nothing to a window | the command's exit code and output |
| `mkdir` | nothing to a window | nothing |
| `file` | nothing to a window | nothing |
| `silence` | nothing to a window | nothing |
| `wait` | nothing to a window | nothing |
| `hold` | no key; the window's own thread suspended for a moment during the next step that presses keys | nothing |
| `allow error` | nothing to a window | nothing |
| `said` | nothing to a window | the window's own record or answer |
| `text` | nothing to a window | the window's own record or answer |
| `list` | nothing to a window | the window's own record or answer |
| `commands` | nothing to a window | the window's own record or answer |
| `state` | nothing to a window | the window's own record or answer |
| `focus` | nothing to a window | the window's own record or answer |
| `check commands` | nothing to a window | the window's own record or answer |
| `expect said` | nothing to a window | the window's own record, then NVDA's capture log |
| `expect last` | nothing to a window | the window's own record, then NVDA's capture log |
| `expect focus` | nothing to a window | the window's own record or answer |
| `expect state` | nothing to a window | the window's own record or answer |
| `expect list` | nothing to a window | the window's own record or answer |
| `expect text` | nothing to a window | the window's own record or answer |
| `expect commands` | nothing to a window | the window's own record or answer |
| `expect quiet` | nothing to a window | the window's own record or answer |
| `expect closed` | nothing to a window | whether the window's process ended |
| `expect mcp` | nothing to a window | axKit Tools' answers |
| `refuse said` | nothing to a window | the window's own record or answer |
| `refuse focus` | nothing to a window | the window's own record or answer |
| `refuse state` | nothing to a window | the window's own record or answer |
| `refuse list` | nothing to a window | the window's own record or answer |
| `refuse text` | nothing to a window | the window's own record or answer |
| `refuse commands` | nothing to a window | the window's own record or answer |
| `refuse mcp` | nothing to a window | axKit Tools' answers |
| `spoken` | nothing to a window | NVDA's capture log |
| `expect spoken` | nothing to a window | NVDA's capture log |
| `refuse spoken` | nothing to a window | NVDA's capture log |

Where the tier does what a person's hands do not, and whether it matters for "what NVDA says is what the focus is
on":

- `keys`, `do` by its key, `template`'s keys: a real key, but the next waits for NVDA to start speaking. Matters:
  no key ever arrives while NVDA is still on the one before, so the race of the report cannot happen there; `quick`
  is the check for it.
- `held`: a real key held, its repeats at the step's pace where a keyboard's come at its own rate (about 30 ms
  apart after a first wait of about half a second). Matters little: what is checked is what the window does with a
  repeat and with the release, not the keyboard's rate.
- `burst`: no real key; the window's queue gets every press at once and NVDA hears no key, so NVDA's own handling of
  a key (its cut of speech at each press) never runs. Matters: it checks the window's resend, not a person's run of
  arrows; `quick 30` is the held arrow.
- `type`: real characters a fixed 20 ms apart, faster than most typing, then one wait. Matters little for a list's
  last word: type-to-find in a list is already a fast run of real keys.
- `menu`, `close`, `do` of a command with no key: a channel command, where a person presses the menu's keys or
  Alt+F4, which NVDA hears and reads. Matters for what NVDA says of menus, not for a list's row.
- `start`, `launch`, `adopt`, `use`: the runner brings the window forward and waits for NVDA's reading, where a
  person switches with keys and may press on while NVDA reads. Matters little: a list's last word is measured later.
- `away`: the window gives up the front through its channel, where a person presses Alt+Tab and NVDA reads the
  window that comes up; nothing of the run comes up meanwhile, so NVDA reads whatever has the front for those 300 ms.
  Matters little: what is checked is where the focus is when the window is back, which the return reads as a `use`.
- `expect said` with NVDA: NVDA must have said the text within 5 s, not last. Matters: a row said and then passed
  by still passes; `expect last` is the check of the last word.
- `refuse said` with NVDA: the window's record alone, never NVDA's speech. Matters where what NVDA must not say is
  the point (a row passed over in a fast run); `refuse spoken` is that check.
- `expect focus`, `expect list`, `expect state`: the window's own answer. Right as they are: they are the focus side.

## 4. When an outside program changes: `tools/upstream.ps1`

The programs under the access layers update themselves, Claude Code sometimes daily. When one changes what it prints,
the place of axKit that reads it can break (the root `CLAUDE.md`, rule 12), and the user would be the first to notice,
in daily work. The upstream watch lets the assistant notice first. It has no side the user sees.

- **The record**, `upstream.json`: one entry per outside program; `tools\upstream.ps1` prints one line each, with `places` (where it is looked for, in the app's own
  order; a bare file name is searched in the PATH's full folders), `arguments` (its version question; the version is
  the first line of the standard output, or, with `versionLine`, the first line of either output that starts with its
  words, as llama-server prints `version: ...` on standard error), `verified` and `date` (the version
  the checks last passed with, and when; "not installed" for a program this computer lacks), `tests` (test projects)
  and `scripts` (folders or scripts of `tests/scripts`). Claude Code's entry also has `needs`, `signedIn` (the
  arguments that end with 0 when it is signed in) and `host`. A new access layer's program gets its entry;
  `UpstreamTests` holds its own typed list of ids (`UpstreamTests.cs`) and fails while the record lacks a program that list names; a new program joins the record and that list.
- **At the start of every session**: `.\tools\upstream.ps1`. One line per program, the installed version and the
  verified one, "changed" where they differ; no build, a few seconds. Exit code 0 when none changed, 1 when one did.
- **When one changed**: `.\tools\upstream.ps1 -Verify` before other work (or `-Verify <id>` for one program, changed
  or not). Each check of the changed programs runs once: the test projects through `test.ps1 <App>`, the scripts
  through `tools\AxAutomate ... --build --inventory off` on the desktop of their own (the windows' menus are not the
  question here, the outside program is: the runner's exit codes stay 0, 1 and 2). Where all pass, the new version and the date are
  written into the record: commit it. Where one fails, the record keeps the program as it was, the last lines name the
  script and the failing step, and the exit code is 1: fix it in that program's one place (its launcher, its parser,
  its table of texts), with a new recording where the parser reads one (the `record-fixture` skill for Claude Code),
  and verify again. What the user hears and presses stays as it was.
- **When the checks cannot run** (the program is not installed, Claude Code is signed out, its host does not answer,
  the build failed), the output says so, nothing is written, and the exit code is 2. That is not a failure of a
  parser. Claude Code's scripts need the network, a signed-in Claude Code and a live model, and take about a quarter
  of an hour; a step that waits for the model's words can fail on the wording, so a failure there is read at its step
  before the parser is blamed.
- **One run, one version**: Claude Code checks for updates as it starts and while it runs, and can install a new
  version in the middle of a run of its checks (2.1.327 did, two minutes into a run, on 2026-11-17); the scripts after
  it then run another program than the one whose version the run asked, and a step that fails cannot be told apart
  from a change made the same hour. So the two tools that start Claude Code for a check, `tools\AxAutomate` and `tools\ClaudeProbe`, set Claude Code's own
  variable against background updates for what they start (`ClaudeCodeProgram.NoBackgroundUpdateVariable`; no app
  sets it, and the user's own sessions update as ever), and the watch asks the version again when a program's checks
  are over: where it still changed, a pass is not written (exit code 2: run it again), and a failure says that the
  failing step may be the new version's. To tell a new version's change from one's own: the first rows of a script's
  conversation name the version it ran; the older program files stay in the versions folder beside Claude Code's
  data, and the same recording script played with the old one and the new one shows what the new one draws.
- **`-Check`** (run through `tools/pages.ps1 -Check`): only that the record is well
  formed (every field, every named check exists). It never asks an installed version: CI's computer has other
  versions.
- **Where `-Verify` writes**: with changes not committed in the working tree the checks run in a clean
  copy of the last commit, removed afterwards; the record and the probe's shape file,
  `docs/axChatCloud/stream-shape.json`, are written into this checkout, never into the copy, which is removed with
  whatever was written into it.

Windows' own programs change with Windows' monthly updates, so Command Prompt and Windows PowerShell are "changed"
about once a month; their check is axTerminal's, run once for all the shells.

## Rules

- Claude sessions in tests use Haiku through `--model haiku` and leave the user's settings alone.
- A test never activates a window or sends keys to the system outside tier 3, and tier 3 runs only at the user's word.
- Test folders are fresh under `%TEMP%`; recordings and reports follow the privacy rule (Redaction, never `--raw`).
- The files of the automated window checks that the built program never runs move to the runner's side; anything a
  workflow of an app needs stays in the program (the maintainer, 2026-12-30).
- A window that changed is checked by its scripts, run with `--record`, before it is released: `release.ps1` and its
  rehearsal refuse while an app's window code (`src/<App>`, `src/<App>.Core`, `src/AxKit.Forms`, `src/AxKit.Core`) has
  a commit newer than the app's last recorded pass on the desktop tier or with NVDA listening, and name the apps
  (`tools/window-passes.ps1 -Check`, whose header says how it decides; run it without `-Check` at any time to see
  what a release would say). An app whose newest pass is current is named all the same while a goal of its scripts
  is behind: its last result on either tier is not "passed", or it has no pass since the window's newest change;
  each such goal is said, a live script's apart ("Live, run with -Live"), since `-Run` never plays those.
  A folder of `tests/scripts` that is no app's (those of axKit Tools, `tests/scripts/mcp`) is held the same way, found
  by reading the folder: its window code is `src/AxKit`, `src/AxKit.Forms`, `src/AxKit.Core` and each app its scripts
  open (`start`, `launch`, `mcp start`, `axkit_open`), or all of `src` where they name none that can be read;
  `-Check`, `-Check -Nvda` and `-Run` include it, `-Only` takes its name, and the last line counts it apart from the
  apps.
  The scaffold's check (`tools/check-new-app.ps1`) is a step of each release too, never of a push: `release.ps1`
  refuses while `tools/release-steps.ps1` has not recorded it.
  `test.ps1` does not run it: during ordinary work the windows are ahead of their record. The recorded runs
  (`tools/window-passes.ps1 -Run`, `tools/run-scripts.ps1 -Record`) play a snapshot of the commit, never the working
  tree: its tree copied by `git archive` into `%TEMP%\axkit-scratch\snapshot-<short id>`, the program and the runner
  built there, the scripts played from there, so that the record names the commit whose code was played and the
  checkout is free meanwhile; the run's record is brought into the checkout's goal by goal as each app or script ends,
  a result recorded there at a newer commit kept, and a pass at a commit that is not HEAD or one before it is never
  brought and never counted (`user-workflows.md` WF-6.3, WF-6.8).
- A release waits on the pass with NVDA listening as well: `release.ps1` and its rehearsal refuse while an app's
  window code has a commit newer than the app's last pass with NVDA, or a goal of its scripts, the live ones
  included, has no current pass with NVDA (`tools/window-passes.ps1 -Check -Nvda`; the desktop tier does not count
  there). The pass is made by `.\nvda-pass.ps1`, with nobody at the keyboard, and its record is committed.
- `nvda-pass.ps1` does not start when a key or the mouse is used during its spoken countdown from ten, nor with
  a capture add-on that differs from `tools/nvda-capture`, nor with `-Inventory write` or `rewrite`. Every script that
  takes the foreground or the keyboard of the user's desktop speaks that countdown first
  (`tools/spoken-countdown.ps1`): `nvda-pass.ps1` and `tools/store-screenshots.ps1`.
