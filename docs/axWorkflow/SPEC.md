# axWorkflow — Specification

axWorkflow, workflows of steps that drive axKit's windows: a window where the user opens a workflow, hears its steps
one per line, changes them as fields, runs it and hears each step passed or failed. Its first workflows are the
automated checks of every app, the scripts of `tests/scripts` that the runner `tools/AxAutomate` plays today
(`docs/axKit/automation.md`), so that the user can open, review and change the tests themselves, each step a main
operation with branching and reporting (the user's ask, 2026-11-10). The window views the workflows (section 6a) and
runs them (section 6b); changing them is not built (section 7). Requirements are numbered AU-n.m and decisions AU-Dn.
In axWorkflow's code and documents, "SPEC.md" means this file.

## 1. Summary

A workflow is one JSON file, `<name>.workflow.json`, in a folder of workflows, or a script of `tests/scripts` read
as one (AU-5.2). The window is the item apps' (`docs/axKit/item-apps.md`):
the navigator lists the folder's workflows, Right goes into one, and its steps are rows read as a sentence: "3. Press
F1", "4. Expect said: Command palette", "5. Choose the menu item Close all windows". Tab goes to the detail
pane, where a step's parts are fields: what it does, its text, what happens when it fails, the message it reports.
Ctrl+R runs the workflow on a desktop of its own, so the run never takes the user's keyboard; each row then ends with
"passed", "failed: <what happened>" or "skipped", and the report opens as a notice text. Ctrl+J opens the file in
axJSON, as in axList.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: itself, axWorkflow, and the one home of commands, scripts and axList's actions that run a program: such an
  action names a workflow. axUtilities works something out, and axWorkflow does something. A workflow may call a
  utility, and gains no power by it.
- **Local or connected** (rules 1 and 2): local. From release 6 on, every command of a workflow runs in axTerminal,
  through the one function that hands it over, where it is flagged, asked and stopped by the switches. With the network
  switch off it is refused. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rules 4 and 11): protected. Whoever starts it, a run stays inside the permissions of the
  windows it acts in. The lock of a stored workflow saves only repeated questions about what they already allow.
- **Keeps** (rule 7): the workflows, in databases, each one encrypted file whose seal is the signature. There can be
  several (the maintainer, 2027-01-01). axKit's own workflows are
  read-only, and a copy of one is the user's. A step that runs a script kept elsewhere asks at every run.
- **Leaves it**: a command, to axTerminal; a step, to the window it acts in; to axHelp and through the MCP, what is
  offered there (below); the built-in workflows, to axOpen's search, and never the user's own (the maintainer,
  2027-01-01). A workflow is shared as one file.
- **The hold** (rule 6): the file is held by its window while it is open, and no program ever changes a workflow in it.

**Its MCP.** One row a workflow: its name, what it does and what it takes (rule 9). A workflow is run by its name, one at
a time. Its steps are never read or changed that way.

**Its sections.** Sections and filters are the shared list's, as axList has them, so that the user groups and orders the
workflows.

**What a database of workflows allows.** Four switches, set for the whole database and never for one workflow or one
section (the maintainer, 2027-01-01), all off at first, but that axHelp may run axKit's own workflows from the start (the
maintainer, 2026-12-31). *Shown in axHelp's list*: its workflows are rows there, and nobody else can run them by that.
*Offered to axHelp*: axHelp runs a workflow by its name. *Offered to AI*: its workflows are rows of the MCP, which axAI
can then give to an AI. *Run without asking*. To change what a workflow may do, the user moves it to another database,
and hears what that one allows as they move it (the assistant's). A database can be shown in axHelp's list only while it is
discoverable (the assistant's). The user's own save is the consent to what they changed, so the switches
stay as they are.

**Discoverable or hidden**, set for each database, as in axVault (the maintainer, 2027-01-01). Discoverable: the names of its
workflows are kept unencrypted and show in the search of Ctrl+Shift+Comma while it is locked. Hidden: only the database's
own title shows until it is unlocked. In both the steps are encrypted, and running one asks for the master password first.
A new database starts hidden, and making it discoverable says first that other programs can read the names on the disk
(the assistant's). The user's own workflows stay out of axOpen either way.

**Drafts.** An AI never changes a workflow: it hands in a draft. A shared workflow arrives as a draft too. A draft waits in
a section of its own, an AI's marked as an AI's, covered by no switch of any database and run by nothing, until the user has read what
differs and accepts it. Accepting counts as their own save.

**The window of release 6.** The maintainer's walk through axWorkflow of 2027-01-01, approved and not built; it is heard
once more on the bench before the build. The sections below tell what is built today; where they say otherwise, this list
is what is built next.

- **The whole of it** (the maintainer, 2027-01-01): the list has the user's own workflows, Drafts, those built into axKit,
  and Archived. Right shows the steps. Ctrl+N makes a workflow. Each step is a form, where the app and the command are
  chosen from lists. Ctrl+R runs it: the user first hears what it will do, and starts on Do not run. Escape stops it, and
  F8 tells how it went. The user's own are encrypted, so they unlock first; the built-in ones can be read without that.
- **Ctrl+Shift+Comma**, from any program, opens a search over the user's own workflows, with the built-in ones in it too
  (the maintainer, 2027-01-01). Enter says what the workflow does, then runs it; it asks first, as Ctrl+R does,
  unless Run without asking is on (the assistant's reading). While axWorkflow is locked, the master
  password is asked first. Shift+Enter gives the workflow the selected text, where it asks for a word.
- **Where it runs** (the maintainer, 2027-01-01): in the user's real windows, behind them. Windows that a workflow opened
  stay open.
- **Eight kinds of step** (the maintainer, 2027-01-01): Open an app. Do a command. Check what was said. Wait. Run a command
  line. Close a window. Start the screen reader again. Note. A workflow goes straight on, or stops.
- **A command line** runs in axTerminal, and can be read there (the maintainer, 2027-01-01). Each run has a new terminal (the
  assistant's).
- **It can ask** for a word or a file as it runs (the maintainer, 2027-01-01).
- **Run without asking** is a switch of a database of workflows, off at first (the maintainer, 2027-01-01). A key of its own
  for a workflow comes after release 6.
- **It never gets a password**, and never acts in axAI, axVault, axSettings, axNetwork or axInbox. Where the user must do
  something there, it stops and says so (the maintainer, 2027-01-01).
- **Deleting**: the mark "Ask for the master password before deleting" can be turned on for a workflow (the maintainer,
  2027-01-01; `docs/axPass/SPEC.md`, "In 7").
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **What goes** (the maintainer, 2027-01-01): workflow files in folders, and old ones are not brought over. Open the folder,
  refresh, open in axJSON, and the script in axDown. axKit's own test scripts in the list. Steps that press keys, type
  text, choose in a menu, or branch. The report as a file: F8 has it until the window closes.
- **Built-in workflows**, all seven (the maintainer, 2027-01-01):
  1. Find and use a workflow of axKit's.
  2. Make your first workflow.
  3. Put a command line into a workflow.
  4. Take a workflow from somebody, and give one away.
  5. Find out why a workflow stopped.
  6. Let a workflow run without asking.
  7. Let axHelp or an AI run a workflow by its name.

## 2. Goals and non-goals

- G1. A workflow is read and changed by ear: one row per step, a sentence each, the parts of a step as the item apps'
  typed fields; no syntax to type.
- G2. The window shows exactly what the file holds, clean and simple and matching the data format (the user's ask):
  one row per step in the file, one field per key of the step, the same names in both.
- G3. Branching and reporting without a programming language: a step can be allowed to fail, can hold the steps that
  run only when it passed, or only when it failed, and can say what to report when it fails (AU-D2).
- G4. One engine: the window and the command line run a workflow through the same code, so that the checks the
  assistant runs before a commit are the ones the user hears in the window.
- G5. Local first (bundle G6): no network; the windows a workflow drives are axKit's own, on the run's own desktop,
  with their own settings folder, as the runner's are today.
- Non-goals of the first version: driving programs other than axKit's windows, or axKit's windows on the user's own
  desktop (AU-D4); recording a workflow from what the user does; variables and values from the system beyond the
  placeholders of AU-3.4 (a recorded feature request, Low); loops and jumps to a named step (AU-D2).

## 3. The format

### 3.1 A workflow

```json
{
  "format": "axkit-workflow 1",
  "title": "axDown: the command palette",
  "covers": "docs/axDown/nvda-test-plan.md section 2",
  "steps": [
    { "do": "file", "path": "notes.md", "text": "# Notes\nOne line" },
    { "do": "start", "app": "down", "path": "{temp}\\notes.md" },
    { "do": "keys", "keys": "ctrl+shift+p" },
    { "do": "expect said", "text": "Command palette" },
    { "do": "expect said", "text": "trust", "on failure": "continue",
      "then": [ { "do": "wait", "ms": 1500 }, { "do": "keys", "keys": "enter" } ] },
    { "do": "menu", "name": "Close all windows",
      "on failure": "stop", "report": "The palette did not run Close all windows" }
  ]
}
```

- AU-3.1.1 `format` is `axkit-workflow 1`; a file of another format opens read-only with what was not understood
  said, as a smart list does (TK-5.2).
- AU-3.1.2 `title` is what the navigator reads; `covers` (optional) names the plan or the document section the
  workflow checks, read in the detail pane.
- AU-3.1.3 `steps` is the steps in order.

### 3.2 A step

Every step has `do`, the operation, and the keys that operation takes. Three keys any step may have:

- AU-3.2.1 `on failure`: `stop` (the default: the workflow fails here, the steps after it are skipped) or `continue`
  (the failure is reported, and the run goes on; with `then`, the failure is expected and nothing is reported: the
  script's `try` and `iffound` of today).
- AU-3.2.2 `report`: the sentence the report gives when the step fails, before what the runner saw ("The palette did
  not run Close all windows. Said: ..."). Without it, the runner's own words.
- AU-3.2.3 `then` and `otherwise`: steps that run only when this step passed, and only when it failed. They nest: a
  step inside `then` can have its own. In the window, Right on a step with them goes into them, as into a list.
- AU-3.2.4 `note`: a sentence for the reader, the plan step the step checks or why a step is missing (the script's
  `#` lines of today). A note alone, without `do`, is a row of its own that is never run.

### 3.3 The operations

The operations are the runner's commands of today (the header of `tools/AxAutomate/Program.cs`), each with named
keys in place of its words on a line:

| `do` | Keys | The row reads |
| --- | --- | --- |
| `start` | `app`, `path` (optional), `arguments` (optional) | Start axDown on notes.md |
| `launch`, `adopt`, `use` | `app`, `path`; none; `window` | Launch ..., Adopt the new window, Use window 2 |
| `away` | none | Go to another window and come back to this one |
| `keys` | `keys` | Press F1 |
| `type` | `text` | Type hello |
| `menu` | `name` | Choose the menu item Close all windows |
| `do` | `command` | Do the command Find |
| `expect said`, `expect focus`, `expect state`, `expect list`, `expect text` | `text` | Expect said: Command palette |
| `refuse said` and the other refusals | `text` | Must not say: Error |
| `expect closed`, `expect quiet` | none; `ms` | Expect the window closed |
| `file`, `mkdir`, `silence` | `path`, `text`; `path`; `path`, `ms` | Make the file notes.md |
| `run` | `command` | Run git init |
| `wait` | `ms` | Wait 1.5 seconds |
| `close` | none | Close the window |
| `check commands`, `allow error` | none; `text` | Check the commands |
| the `mcp` steps | `tool`, `arguments` (JSON), `text` | Call the tool axkit_windows |

- AU-3.3.1 `try said` and `iffound` are not operations of their own: they are `expect said` with
  `"on failure": "continue"` and `then` (AU-3.2.1).
- AU-3.3.2 An operation the engine does not know makes the workflow read-only and unrunnable, with the step said.
- AU-3.3.3 The operation `do` (`docs/axKit/user-workflows.md` WF-4, which holds the whole of it) runs a
  command of the current window by its name: its label, or the label with its menus where two commands share one.
  The window is asked for its commands at that moment and the key that runs the command there is pressed, so the
  step names no key; a command with no key runs by its menu item. It fails when no key of the command acts where
  the focus is, when a notice shows, and for a name that finds no one command. In a workflow file it is
  `{"do": "do", "command": "Find"}`; it runs from the window as from the command line.
- AU-3.3.4 A step is played by the keys its operation takes and by no other (`ScriptLines.Takes`, one entry an
  operation, the keys in the order the engine reads them on a line): the values are written into the step's line in
  that order, whatever their order in the file, and a step that holds any other key makes the workflow unrunnable
  with the step and the key said, "step 3 has a value its step does not take: to", from the window and from the
  command line alike. The row's sentence (AU-4.2) is made of that line, its `\uXXXX` escapes filled as the engine
  fills them, so a row never says one value while the run plays another; `{temp}` stays as written, since only the
  run knows its folder. (Before 2026-12-23 every key of a step was joined into its line in the file's order, while
  the row and the check of AU-6b.8 read one value by its name.)

### 3.4 Placeholders

- AU-3.4.1 `{temp}`, the run's own folder, as today; `{window}`, the id the last MCP answer named. A value from the
  system such as `{clipboard}` is a later feature (its priorities item), never a variable that steps assign.

## 4. The window

- AU-4.1 `AxKit.exe workflow [<folder or workflow>]`, Start entry `axKit axWorkflow`, command `axWorkflow`. Without a
  path, the folder used last, or `tests\workflows` of the repository the user names once in Options. A folder used
  last that is not on a drive of this computer is not looked at during the start (bundle AX-9.5a): the window opens
  without a folder and says "<path> is on the network and was not opened at start; Open a folder of workflows opens
  it."
- AU-4.2 The item apps' window (`AxKit.Forms/ItemForm`; the user's choice of 2026-11-11, a full window with all the
  features, since the list's name gives a simple overview): the navigator lists the folder's folders, then its
  workflows by title, with "N steps" and, after a run, "passed" or "failed at step 7"; Right or Enter goes into a
  folder or a workflow; a workflow's rows are its steps in the order they run, each a sentence (AU-3.3) with its
  marks after it ("may not come" or "goes on if it fails", "reports", "then 2 steps", "otherwise 1 step"), a note a
  row of its own, "Note: ..."; the steps of a block follow their step, numbered under it and named by their block,
  "5.1 then: Wait 1.5 seconds" (AU-D5); Tab or Enter on a step goes to its details.
- AU-4.3 A step's fields: Do (a choice of the operations), one field per key of the operation (text, a number for
  `ms`, a long text for `text`), On failure (a choice: stop, continue), Report (text), Note (long text). Changing Do
  keeps the keys the new operation shares and drops the others, with Ctrl+Z to bring them back (IA-5.4).
- AU-4.4 Keys of the window: Ctrl+R runs the workflow in hand (in the navigator's top level: every workflow of the
  folder, one after another), and so does Ctrl+Enter, the bundle's main action (AX-8.10); Escape during a run stops it after the current step; F8 the last
  run's report; Ctrl+N a new step after the one
  selected (a new workflow at the top level); Delete removes a step, Ctrl+Z brings it back; Alt+Up and Alt+Down are the moves of
  every list (bundle AX-8.18), which a workflow's steps do not take yet: they say "This list keeps the
  order it is given; its order cannot be changed" (moving a step is a capability axWorkflow may give later; Ctrl+Shift
  with the arrows goes by section in every navigator); Ctrl+J the file in axJSON. The rest are the item apps' (IA-3), F5 Refresh among them.
- AU-4.4a **Running the selected workflows** (bundle AX-8.16). Space selects a workflow of a folder's
  level, with the bundle's other selection keys; a folder and a step are not selected: Space on a folder is
  refused, the refused sound and "Workflows are selected, not folders: Right goes into this one"; a Shift key
  pressed on a folder whose range reaches no workflow (from one folder to the next) is refused the same way and
  nothing moves, and one that moves from a selection onto a folder says those words after the move (AX-8.16); on a
  step, Space and the Shift keys are refused with the item window's own "Nothing to select here". With
  workflows selected, Ctrl+R in that folder runs the selected ones and no other, in the list's order: "Running 2
  selected workflows; Escape stops the run". With none selected Ctrl+R runs every workflow of the folder.
  The selection stays after the run, so that Ctrl+R runs the same ones again; Escape gives it up once no run is going
  on (during a run Escape stops the run). Inside a workflow Ctrl+R runs that workflow, whatever is selected outside.
- AU-4.5 During a run, each step's row is said as it ends only when it fails ("Step 7 failed: expected said Command
  palette"), and once at the end: "axDown: the command palette passed, 42 steps" or "failed at step 7". The report,
  every step with what was said and focused, opens with F8 as a notice text with the bundle's reading keys.
- AU-4.6 The window's menus follow AX-9.1 (Session, Actions, Navigation, Context, Options, Window, axKit, Help): Actions holds Run and Stop the run, Context Open, Read in full and the workflow's file as text for what the focus is on.
- AU-4.7 **Filter and sort** (the navigator's, bundle AX-8.17): Options → Filter… shows only the folders, workflows or steps of the level whose name contains a text; Options → Sort by ▸ puts them by name or back in their own order; Ctrl+Delete clears the filter. Ctrl+R runs the selected workflows, or with none selected every workflow of the folder, filter or not (AU-4.4a).

## 5. The engine and the move of the tests

- AU-5.1 The runner's code is in `src/AxWorkflow.Core` (the steps, the reading of a workflow, the run on the test
  desktop, the report) and `src/AxWorkflow` (the window). `tools/AxAutomate` is the command line over the same core,
  for `nvda-pass.ps1`, the release checks and the assistant. `Run` (the steps), `Window` (a window of the run and its
  timeline), `Speech` (NVDA's capture), `Broker` (the run as an MCP client) and `ScriptRunner` (one workflow played to
  its end, the lines of the report) are in the core, the same for both but for three things a run inside a window
  needs: the run's secret and folder go to its windows in their
  own environment and are never set on the process that runs it (SR-35: the window's own Ctrl+J must not hand them to
  the user's axDown); the secret is the run's, not the process's; and a run inside the window ends at its end only the
  processes it started and their descendants, never the window's other children. The command line keeps its
  arguments, its output and its report; it runs a `.workflow.json` file too (AU-5.2). Windows' voice for the NVDA
  tier stays in the command line, which alone has that tier.
- AU-5.2 Both formats are read: a `.txt` script and a `.workflow.json` workflow run through the
  same steps. There is no converter: the traces and the converter were removed (the maintainer, 2026-12-04, `docs/axKit/road-to-6.md`), and the scripts stay as they are.
- AU-5.2a Every workflow has a label, a task in the user's own words (the user's ask of 2026-11-13: the workflows to
  stabilize, each with a high-level label that can become a tutorial for a user who asks for help). A script gives it
  as its first line, `# Workflow: Answer Claude's questions and screens`; the window lists the workflow by it in place
  of the file's name, and it is not among what the workflow covers. A test fails on a script without one or on two
  with the same label. `tools/workflows.ps1` writes the workflow pages (`docs/axKit/user-workflows.md`
  WF-7) through the command line's `--reference`, from the scripts and the command inventory:
  `docs/axKit/workflows.md`, every workflow by app with its label and under it its goals, and
  `docs/axKit/workflows/<app>.md`, each goal's steps with their keys and what is heard; `tools/pages.ps1 -Check`
  checks the pages are current (who runs it is `docs/axKit/process.json`'s). A new workflow worth keeping working is a new script with its label.
- AU-5.2b Goals and checks inside a script (`docs/axKit/user-workflows.md` WF-3, which holds the whole
  of it). A comment line `# Goal: <title>` starts a goal, what a user gets done by the steps under it; `# Check:
  <title>` starts a check, steps that only test; either runs to the next such line or to the script's end, both in
  any case, and the lines before the first are the setup. A goal or check line ends the header and is never among
  what the workflow covers; the header's `# Needs:` line
  is read as `Needs` and stays among what the workflow covers. A script with neither line is one goal, titled by its
  label, so every script is valid as it is. A failing step still stops its script (AU-D2): the command line says
  each section as it begins and, after the last step, which passed, failed and were not run (`ScriptReader.Goals`,
  `GoalResults`). A test fails on two sections of one title in a script and on a goal without an input step (a
  section that only looks is a check). The window reads a goal or check line as the note it is and says nothing new
  (WF-D-21).
- AU-5.3 The automation channel is as security rule SR-35 holds it: on only in a run, only for the runner's
  own windows, with the run's secret. The window starts the runs; it never opens the channel of the user's own
  windows. The run's windows are this very program file (`Environment.ProcessPath`), started
  on a desktop of the run's own with the run's secret and folder in their own environment block, never set on the
  window's process, so that the window's other children (Ctrl+J's axDown, axKit, Apps) never get them; the
  run's end ends only the processes the run started and their descendants (`Run`, `hosted`). `hosted` is the one
  thing that tells a run of the window from a check run of the command line: a parameter inside the process, which
  no workflow, setting or environment variable sets; no step of a hosted run reaches a sensitive app's window
  (AU-6b.10).

## 6b. Running from the window

- AU-6b.1 Ctrl+R runs the workflow in hand, read again from its file first; at a folder's level, every workflow of that
  folder, one after another, each with fresh windows and a fresh `{temp}` under `%TEMP%\axkit-automate`. The folders
  inside it are not run (AU-D9). Session, Refresh is on F5, as in the other item apps (AU-D8). "Running 03-waits;
  Escape stops it" (a folder: "Running 6 workflows; Escape stops the run") is said once the run starts: after the
  files are read, and, for a workflow the notice of AU-D11 asks about (a `run` step, settings written or opened, a
  program a start line names, a file a started window is told to write outside the run's folder, a live run),
  after that notice is answered with Run; a Cancel
  says "Not run" alone (taken by the assistant on 2026-11-11, for the user to confirm: a line said before the
  notice would tell of a run that might never start).
- AU-6b.2 The run is on a thread of its own: the window stays usable, the arrows move and nothing is said while
  steps pass. A failing step is said as it ends, "Step 2 failed: Expect the focus: Nothing like this. Not within
  10 s; seen: ...", its own `report` in place of its sentence when it has one, what the runner saw cut at 240
  characters; each workflow's end is one line, "01-passes passed, 4 steps", "02-fails failed at step 2", "... failed
  after its steps: ..." (a window that ended by itself, an ERROR in a run's log), "... stopped", "... cannot run:
  ..."; a folder's run ends with "Run finished: 3 of 5 workflows passed, 1 failed, 1 could not run", or, stopped,
  with the workflow it stopped in and the count it never reached, "Run stopped at 02-x: 1 passed, 3 not run". None of
  them interrupts.
- AU-6b.3 After a run the workflow's row ends with "passed", "failed at step N", "stopped" or "cannot run", and the
  failed step's row with "failed"; the detail pane gives "Last run: ..." with what the runner saw, on the workflow
  and on the failed step. The outcomes are the window's, kept until it closes.
- AU-6b.4 Escape during a run stops it after the step going on ("Stopping after the current step"); outside a run,
  Escape keeps its item-app meaning. A wait step sleeps in pieces of 100 ms and asks the stop between them, so a stop
  ends it at once; the run then ends before the next line. Closing the window during a run stops it the same way: the process waits up to
  15 s for the run to close its windows, then ends the processes the run started (a step that waits up to 60 s, a
  window that hangs), and ends; it never stays on without a window (checked 2026-11-11: gone within 35 s of closing
  during a 40 s wait). The run's thread never ends the process: anything a step throws fails that workflow.
- AU-6b.5 A workflow that cannot run (AU-3.3.2, AU-D7) says why on Ctrl+R, "This workflow cannot run: ...", and its
  details say "Cannot run: ..."; Actions, Run is unavailable on it (in the command palette too), and Stop the run
  when nothing runs. A step whose number is not one (`wait 2s`, `use first`, a `silence` without its length, a
  `wait` of a workflow file without its milliseconds) makes the workflow unrunnable with the step said, as an unknown
  operation does, and so does a step that holds a value its operation does not take (AU-3.3.4), "step 3 has a value
  its step does not take: to": in the window, a step of a workflow file with a key that is not its operation's, and
  also a script's line with words after an operation that takes none (`close the window`), since the window reads
  a script into steps (`ScriptLines.Untaken`, which `CannotRun` asks with and without `confined`); the command line
  refuses the workflow file the same way (`ScriptLines.Prepare`) and plays a script's lines as they are, unread; so
  do a `refuse commands` step that joins several quoted lines of the
  palette, which could never fail (docs/axKit/automation.md, "Scripts"), and a workflow that opens a sensitive app
  (AU-6b.10); whether a workflow can run is read
  from what the window holds, and every file a run reads is read on the run's thread.
- AU-6b.7 The run's windows never get the right to take the foreground: the window that runs is the user's
  foreground app, and what a run's window hands to the shell (Explorer, a browser, Open with) lands on the user's own
  desktop. The command line's NVDA tier, on the user's desktop, keeps giving it.
- AU-6b.6 The report of AU-4.5: F8, or Actions, The last run's report, on a workflow or
  inside one, shows its last run in this window as a notice titled "Report of 03-waits": how it ended, as said, then
  the runner's log as the command line writes it (each line played, numbered by its line in a script's file and in
  run order for a workflow file, "ok  3: ..." or "FAIL 4: ...  -> what the runner saw", what failed after the steps) and the timeline of what was said and focused, with the bundle's reading keys and
  Ctrl+F (`RunSentences.Report`). A workflow that could not run reports why. Without a run: "No report yet: Ctrl+R runs
  the workflow" ("... the run is going on" during one). Kept with the outcomes until the window closes (AU-D10).
- AU-6b.8 What a run from the window reaches: its axKit windows are on the run's own desktop
  with settings of their own, and its `file`, `mkdir` and `silence` steps write in the run's `{temp}` folder alone: a
  path that resolves outside it (a full path elsewhere, one from the drive's root, `..` out of it, after `{temp}` and
  `\uXXXX` are filled in) makes the workflow unrunnable before anything runs, "step 3 writes outside the run's folder:
  ..\x.md" (`ScriptLines.CannotRun` with `confined`). So does a path that holds a colon after the drive's
  (`ScriptLines.Inside`): such a colon names a stream of a file or the type of one, and Windows reads a folder's
  name that ends so as the folder itself (`home::$INDEX_ALLOCATION\AxKit\consent.json` is the file under `home`,
  tried on 2026-12-23), so the path would be in a folder that its text is not under, and the judgements here
  compare text. The path judged is the one the run plays: it is read from the
  step's line as the engine reads it once the line is filled (`ScriptLines.Written`, which the engine's own steps
  read too: an escape that makes a space ends a `file` step's path there), never from a value by its name; a
  workflow file's step is played by the values its operation takes and no other, in the operation's order (AU-3.3),
  and the row's sentence is made of that same line (AU-4.2). A leading `{temp}\` on such a step's path is read as
  nothing before the line is filled (`ScriptLines.Played`, the check's and the run's alike, the command line's
  too): the path is joined to the run's folder anyway, and filled in, a run's folder with a space in its name (a
  user's name with one) would end a `file` or `silence` step's path at that space, so that the check passed and the
  run failed naming a cut path. Every separator written after that `{temp}` goes with it (`{temp}\\b.md` is
  `b.md`): a second one left behind would begin a path at the drive's root, which the window's run refuses and the
  command line's run would write. A backslash that begins a `\uXXXX` escape is the escape's and stays
  (`{temp}\\u0041b.md` is `Ab.md`): taken for a separator, it would leave the escape's letters and digits as the
  file's name while the row's sentence says the character (AU-3.3.4); and where such an escape stands right
  after `{temp}`, with no separator between (`{temp}Ab.md`), nothing is taken away: the line is filled as it
  stands, the folder's name joined to the character, as the row says it, and the window refuses it. Where what is left is rooted all the same
  once filled (a drive's letter, `{temp}\D:\b.md`, or a separator that such an escape makes, `{temp}\\u005cb.md`),
  the line is filled as it stands, so that taking `{temp}` away never turns a path under the run's folder into one
  elsewhere. The engine holds the same at the write itself, with the
  folder the run was really given: in a run from the window a step whose path leaves that folder fails, "this step
  writes outside the run's folder: ...", and writes nothing, so that a silent sound file is never made over a file
  outside it (`Run.StepOf`). No check here sees a junction or a link made inside the run's folder by a `run` step's
  command or by a window of the run: a path through one is in the run's folder as text and somewhere else on the
  disk, and a step writes through it. The settings of the run's windows are in the run's folder as well, in its `home` folder,
  and a window of the run reads its settings and its agreements there as it starts: a step that writes under that
  home is not refused, since the repository's own scripts prepare their windows so, and is asked for first
  (AU-D11); so is a `start` or `launch` line that opens a window on that home, or that names the program its
  window starts (AU-D11, AU-6b.9). One write of a run is no step's: a window started with axChatCloud's
  `--record <path>` makes that file new as it opens, over what is there, with no key pressed and no question
  asked, so the hold on the steps never sees it. It is not refused (the repository's script 37 of axChatCloud
  records into its run's folder); a record path outside the run's folder is asked for first, by its path
  (AU-D11). A `run` step's command line is not confined: it runs through
  Windows' `cmd.exe` by its full path (SR-45), in the run's folder but on the user's own desktop, with the user's files
  and rights, so it is asked for first (AU-D11). These are guards against slips, not a sandbox: a workflow
  still drives axKit's own windows, and those windows reach what the user can (`start down` on one of the user's
  files followed by keys that change and save it, axFile's operations, a command typed into axTerminal's field), none
  of which is confined or asked about. A workflow is a program: run only workflows you wrote or trust, as the guide
  and the F1 text say. The command line (`tools/AxAutomate`) runs its
  scripts as they are, without the confinement and without the question. Since a workflow is a program, the
  window's Run is never run through axKit Tools (`CommandPalette.NeverForAxKitTools`; bundle `mcp.md` MC-7.3a): a question could name the workflow, not every step it plays; Ctrl+Enter, its second key, is
  a key alone, which no tool presses.
- AU-6b.9 Claude Code in a run: a workflow whose `# Needs:` line names nothing live
  (Claude Code signed in, the network, GitHub; `ScriptReader.IsLive`) starts only a stand-in of Claude Code in the
  run's folder, never the real program. Every process the run starts, the command line's and the window's alike,
  gets the run's folder as `AXKIT_NO_REAL_CLAUDE`, and Claude Code's launcher refuses anything else with "Claude Code
  was not started: this window is part of a test run that is not live, which starts only the stand-in of Claude
  Code in the run's folder, never the real program."; the run fails at that step. Under the same guard a window of
  the run refuses Install it now and the update, its check included (bundle AX-2.9, AX-3.1,
  `ProgramInstall.RefusedInRun`), and the run fails at that step too. A command that a `run` step or axTerminal runs
  is not held by the guard. The guard takes any program in the run's folder for the stand-in
  (`ClaudeCodeProgram.IsStandIn`), and a workflow's own `file` step writes there: a window started with `--claude`
  runs what the workflow wrote, as the repository's scripts make their stand-ins, so from the window such a start
  line is asked for first (AU-D11). A workflow that needs Claude Code signed in says so in its `# Needs:` line and starts it
  as a user would (docs/axKit/automation.md, "The guard"); from the window the `# Needs:` line of a workflow lifts
  the guard for its run (`AutomateForm.Run.cs`, `PlayOptions.Live`), and such a run is asked for first as well
  (AU-D11). The user guide and the F1 text say it in one sentence: a
  workflow whose `# Needs:` line names none of the three is played under the guard.
- AU-6b.10 **No step of a workflow reaches a sensitive app's window** (the maintainer's rule: "Until the launcher is
  built, no workflow opens a sensitive app's door"; road-to-6.md section 4, "Workflows and the sensitive apps"). A run
  from the window (a hosted run, `Run`'s `hosted`) never makes a window of a sensitive app (bundle `mcp.md` MC-4.6:
  axClipboard, axPass, axChatLocal, the apps `Dispatch.Apps` marks with what they hold) one of its own, and the rule is
  held twice (`AxWorkflow.Core/SensitiveSteps`, the apps from `Dispatch` passed in):
  - The first hold is the reading, before anything runs. It reads the `file`, `start`, `launch` and `run` lines and
    catches the plain spellings and those its tests hold: a `start` or `launch` whose first word is a sensitive app's
    verb (in any case) or a file of a sensitive app's kind (a `.kdbx`), the words
    split as Windows splits them (a space or a tab); a `run` step whose command line names a sensitive app's console
    command (`axpass`, `axClipboard.exe`) or this program (`AxKit.exe`, `axkit`) followed by such a verb or file, the
    carets taken away and the words read twice, with the quotes as separators and with them taken away (`p"a"ss`);
    and the text of each file a `file` step wrote whose name the command line or such a text holds, each once. Such a
    workflow cannot run from the window: "This workflow cannot run: it opens axPass, a sensitive app. Workflows cannot
    use sensitive apps yet." (one sentence per app named, "It also opens axClipboard, a sensitive app.", then the last),
    its details say it after "Cannot run: ", and a folder's run says "01-pass cannot run: it opens ..." for it and
    runs the rest (`ScriptLines.CannotRun` with `confined`). Nothing of it runs, not the steps before the sensitive
    one: the engine reads the lines again as they will play and fails a hosted run at the first such line before
    anything of the run is made (`ScriptRunner.Play`). The AU-D11 notice never names the commands of such a
    workflow.
  - The reading does not catch every way: a `run` step hands its text to cmd.exe (a variable, an encoded command,
    another program's name), a key or a command in a standard window opens an app no line names, and in the Store's
    copy a bare `start` can follow the window's own entry. Then the steps before the sensitive one run, and the
    second hold is what holds the rule: no step reaches such a window, and the step that would take it ends it.
  - The second hold is at run time: the one place that makes a window the run's (`Run.Bind`; `start`, `adopt` and
    `use` come through it; `SensitiveStepsTests` holds that the current window is set and a window added there alone,
    and that `Window.Start` and `Window.Attach`, the two that make a window, are each called once, in `Run.cs`, their
    result going straight into it) asks `SensitiveSteps.OfWindow` of the window's app, as its automation channel
    names it in its first answer (`{"ok":true,"app":"axPass"}`, never the title); `adopt` gives the run's secret only
    to a process of the run's own program file, and a `start` or `launch` asks its arguments before a process starts
    (`OfStart`). A sensitive app stops the run there, the step's failure saying "This workflow stops here: this step
    uses axPass, a sensitive app. Workflows cannot use sensitive apps yet." ("Step 3 failed: Take the window the app
    opened. This workflow stops here: ..."); a window that names no app of the bundle, "This workflow stops here:
    this step reaches a window that does not say which app it is.". The window is ended without being made the
    run's, and no `menu`, `do`, `keys` or any other step reaches it. A workflow that opens axPass by its key and
    adopts the window is stopped at the adopt; one that never takes it goes on, and the window closes at the run's
    end, untouched.
  - What a program the workflow starts opens is outside both holds: a `run` step's command line (on the user's own
    desktop, without the run's secret), a command typed into the run's axTerminal, an axWorkflow inside the run.
    Such a window takes no step of the run.
  - The command line's check runs hold neither: they play the sensitive apps' own window scripts (`tests/scripts/axClipboard`,
    `axPass`, `axChatLocal`, `mcp` 09 and 10 among them), which open each door as a user does, by its question
    (`SensitiveDoorTests`). axWorkflow's own script 07 plays the window inside such a check run, and the runs that
    window starts are hosted: the refusal is heard there.

## 6a. The first version: a viewer

- AU-6a.1 `AxKit.exe workflow [<folder>]` opens a folder of workflows; Ctrl+O opens another with Windows' folder
  picker, and the folder used last, named at a start or chosen with Ctrl+O, is opened again at the next start
  without one (AU-4.1); the folder of a window that a run through axKit Tools started is not kept so, nor named by
  Recently closed as the window closes, and a folder chosen there with Ctrl+O is (bundle docs/axKit/mcp.md MC-7.0,
  `KeepRecent`'s and `KeepClosed`'s `namedForTool`). The repository's `tests\scripts` is the folder of the
  existing checks: its scripts are read as workflows as they are (AU-5.2), with no second copy to drift from them.
- AU-6a.2 Every change is refused with one sentence, the refused sound and "This version views and runs the
  workflows; changing them comes later" (bundle AX-7.3c). Ctrl+J opens the file as text: a script in
  axDown, a workflow file in axJSON.
- AU-6a.3 A file not understood still shows what was read, with "not all understood" in its row and what in the
  detail pane.

## 6. Design decisions

- AU-D1 JSON, one file per workflow (the user's decision of 2026-11-10: JSON for anything structured that may need
  links or conditions). One file per step, as axList's items are, would make a script of forty steps forty files;
  the window gives the per-step view the item apps give.
- AU-D2 Branching as nested `then` and `otherwise` blocks, failure as `on failure`, reporting as `report`; no jump to
  a named step and no loops. Blocks read in order and always end; a jump can make a workflow that never ends, and
  nothing the tests do today needs one. Revisited if a real workflow does.
- AU-D3 The operations keep today's names, so that the scripts, the documents and the reports keep speaking of
  `expect said` and `keys`; the window reads them as sentences.
- AU-D4 Only axKit's windows, on the run's own desktop, in the first version: the channel is the only way in that is
  safe and leaves the user's keyboard alone. Driving other programs, or the user's own windows, is a new kind of
  access, to be specified with its own safeguards if it is asked for. Asked for on 2026-11-24 (the launcher that
  runs a workflow as a macro in the window the user was in; its item on the priorities list holds his words and the
  map of the wiring). What its specification builds on, settled on 2026-11-27: inside axKit's windows a macro runs
  commands through the command gate as an origin of its own (`docs/axKit/command-language.md` section 8 (f)), its
  steps are edges of the workflow graph, which checks them before a run (`docs/axKit/workflow-graph.md`); in another
  program's window it has only what Windows gives of any program, and each step states the check that tells it went
  wrong.

- AU-D5 A block's steps are rows right after the step that holds them, numbered under it (5.1, 5.2) and named by
  their block, not a level to go into: the arrows go through a workflow in the order it can run, and the marks on
  the holding step say what follows. Managing blocks when steps can be changed (adding a step into a block, moving one
  out) is to be specified with the editing (the user, 2026-11-11: it needs thought to be simple to manage).
- AU-D6 Struck: the converted workflows were to live in `tests/workflows/<app>`; with the converter gone (AU-5.2) the
  viewer reads the scripts themselves.
- AU-D7 The script interpreter is the engine (taken by the assistant on 2026-11-11, the user away, at the word "use
  your best judgement"): a `.txt` script plays its own lines exactly as the runner always read them, each tied to the
  step the reader made of it, and a `.workflow.json` file is written as the same lines (`ScriptLines`): an `expect
  said` that goes on when it fails is `try said`, its `then` steps `iffound` lines; a stopping step's `then` steps
  follow it. Playing the parsed steps directly would have needed a second interpreter of the scripts' quoting and
  escapes, which every check of the bundle depends on. What the lines cannot say yet (an `otherwise` block, any other
  step that goes on when it fails, a block in a block) makes a workflow file unrunnable with the step said, as an
  unknown operation does (AU-3.3.2); the NVDA tier's steps (`expect spoken`, `refuse spoken`, `spoken`) run only from
  the command line's `--nvda`. To reverse: a walker over `Workflow.Steps` that calls `Run.Step` per step. A
  workflow file's values go into the lines as they are, so the line's own conventions apply to them: `{temp}` is the
  run's folder and `\uXXXX` a character in any value, and in a `file` step's text a backslash followed by n is a new
  line, so a text that holds one literally (`C:\notes`) cannot be written by a workflow file in this version; the
  two formats are not yet equivalent there.
- AU-D8 Ctrl+R runs (AU-4.4), and F5 is the item apps' Refresh here as everywhere (the maintainer's decision,
  2026-11-26, bundle AX-8.18); a run reads its workflow's file again by itself. Escape also stops a run, before its
  detail pane meaning, only while one goes on.
  The item window leaves one of its own keys out where the app has given that key to a command, and the window's list
  names its command without a key, so that a script's `do`, or a program through axKit Tools asking for the item window's command, never
  presses the key of another (a run of every workflow, where the key is Run's); `check commands` fails on any such
  row (bundle `app-kit.md` AK-2.4).
- AU-D9 Ctrl+R at a folder's level runs that folder's own workflows, not those of the folders inside it (the assistant,
  2026-11-11): at `tests\scripts`, whose workflows are all in folders, a stray Ctrl+R would otherwise start an hour of
  checks. The command line keeps running a folder whole. To reverse: `WorkflowFolder` read recursively in
  `RunCommand`.
- AU-D10 The outcome of a run lives in the window until it closes, not in a file: the files are the user's workflows,
  and a run's record beside them would be a second thing to keep (the assistant, 2026-11-11). The command line's
  record of the repository's own scripts, `docs/axKit/workflow-record.json` (`tools/AxAutomate --record`,
  `docs/axKit/user-workflows.md` WF-6), is not the window's.
- AU-D11 From the window, a workflow with a `run` step, with a step that writes the settings its windows start
  with, with a `start` or `launch` line that names the program its window starts or opens a window on those
  settings, with a start line that tells its window to write a file outside the run's folder, or whose `# Needs:`
  line makes its run live, plays only after a notice has named them. The notice is
  titled "Run this workflow?" (for a folder, "Run these workflows?"; `RunSentences.QuestionTitle`; until 2026-12-23
  "Run commands", which was not true of a question about settings alone), and its text holds one thing a line,
  axKit's own summary first ("The order", below). For
  a `run` step it names its command lines: "This workflow runs 1 command on your computer.", "The command, in the
  workflow's own text, on the next line, 8 characters long:", the line "git init", then "Run it?" (for a folder,
  "These workflows run 2 commands on your computer.", "The 2 commands, in the workflows' own text, on the next 2
  lines, of 8 and 10 characters:", the two lines, "Run them?"),
  with Run and Cancel, Cancel the default, so that Enter and Escape both decline; Cancel says "Not run" and nothing of
  the run starts (taken by the assistant at review, 2026-11-11, for the user to confirm). The commands act on the
  user's own desktop and files, which the run's own desktop does not cover; the notice is a guard against a slip,
  not a check of a workflow from someone else, which can still act through axKit's windows (AU-6b.8);
  the question is asked once per run, on the run's thread after the files are read, so it names what will really run:
  each command line once, its `\uXXXX` escapes filled in as the engine fills them ("echo one > out.txt") and `{temp}`
  named as "the run's folder", which only the run knows (the assistant, 2026-11-11, for the user to confirm).
  The same notice is asked for a step that writes the settings the run's windows start with (the maintainer's
  decision of 2026-12-23: "a workflow can do anything, but it must be detected and the user must be informed before
  they run it"): a `file`, `mkdir` or `silence` step whose path is under the home of the run's windows, the `home`
  folder of the run's folder, in any spelling (another case, `{temp}\home`, `x\..\home`, an escape; the path is read
  and resolved as the engine reads it, `ScriptLines.SettingsWritten`). A window of the run reads its settings and
  its agreements there as it starts, so such a step could settle beforehand what a window would ask (an agreement
  written as already given), or name a program the window starts, with no `run` step in the workflow. The notice
  names each thing written once, by its path under that home and never by its text: "This workflow writes settings
  its windows start with, in 1 place.", "The place written, in the workflow's own text, on the next line, 18
  characters long:", the line "AxKit\consent.json", then why: "Such settings can settle beforehand what a window would ask, or name a
  program the window starts. What a window of the run asks, it asks on the run's desktop, where you do not hear it
  and the workflow's keys answer it.", and "Run it?". The why does not say that a window would otherwise ask the
  user: no window of a run asks him anything (a third reading, 2026-12-23; until then "Such settings can answer a
  window's question in your place", which read as if it would). With `run` steps as well, the first line goes on
  "It writes settings its windows start with, in 1 place." and the commands' list stands before the places'; for
  a folder, "These workflows write settings their windows start with, in ...", "Run them?". A line under an
  `iffound` is named whether or not what it waits for ever comes: naming more is the safe side.
  - **A window started with a program, or on the settings** (a second reading, 2026-12-23). A window of the run
    starts the program its own start line names (`--claude <program>`, axChatCloud's option), and the run's guard
    over Claude Code takes any program in the run's folder for the stand-in (AU-6b.9), where a `file` step writes
    unasked: a workflow could write a batch file and have a window run it, with no `run` step. And a window opened
    on the home of the run's windows writes there with its own keys. So the notice also names each `start` or
    `launch` line, as it will play and after any `iffound`, that holds `--claude` (any spelling of case, in quotes
    or not, whatever program it names: in a live run any program starts), or one of whose words names that home or
    a path under it (a word that holds the run's folder and whose place cannot be read, since it leaves the run's
    folder, where the next workflow's home may be, or holds a colon after the drive's, is taken for one;
    `ScriptLines.Started`): "It starts a window with a program the workflow chooses, or on the settings its windows
    start with, in 1 start line.", "The start line, in the workflow's own text, on the next line, 74 characters
    long:", the line "start chatcloud the run's folder\proj --claude the run's folder\claude.cmd", then "Such a window runs that program on
    your computer, or can change those settings.". A window on a file of the run's folder beside the home is not
    named: on 2026-12-23, 237 of the 305 scripts of `tests/scripts` started one (`start down {temp}\a.md`), and a question asked of
    nearly every workflow is answered unheard. The options that name a program are `ScriptLines.ProgramOptions`.
    The words of a line are read as Windows splits them, with two exceptions that the code does not follow, both
    of a quote that Windows keeps as a character of the word (`ScriptLines.SplitUncertain`). After a backslash,
    every word after it may then be cut elsewhere (a path with a space, read here as its first part). And of two
    quotes side by side inside a quoted word Windows keeps one, while the code drops both, so that a segment
    reads as two dots here and as a name for the window (a fourth reading, 2026-12-23:
    `"{temp}\home\AxKit\."".\..\consent.json"` is a file beside the home here and the file under it for the
    window). Any other quote reads the same both ways. A start line with a backslash before a quote, or with two
    quotes together, is therefore not judged by its words: when it names the run's folder at all, it is named.
    The one such line of `tests/scripts`, axTemplate's `start template --new ""`, names neither the run's folder
    nor an option and raises no question (the test holds every such line of the scripts to that).
  - **A file a started window is told to write** (a third reading, 2026-12-23). A window of axChatCloud started
    with `--record <path>` makes that file new as it opens, over what is there, and an index beside it
    (`<path>.chunks.txt`), with no key and no question (bundle `AxKit.Core/Pty/StreamRecorder`): a workflow
    could empty a file of the user's with a start line, which the hold on the steps never sees. So the notice names
    each such path that is not a full path in the run's folder (`ScriptLines.StartWrites`): a full path elsewhere,
    one that leaves the run's folder or holds a colon after the drive's, and a path that is not full, which the
    window reads from the folder it was started in, never the run's. "It starts a window told to write 1 file
    outside the run's folder.", "The file a started window writes, in the workflow's own text, on the next line,
    16 characters long:", the line "C:\work\notes.md", then "A window told so makes the file, and an index beside it, new as it opens,
    over what is there.". A record path in the run's folder needs no line; one under the home of the run's
    windows is a start line on the settings, above. A start line with a backslash before a quote, or with two
    quotes together, that holds the option is named by all its arguments. The options that name a written file are
    `ScriptLines.WrittenFileOptions`. axChatCloud is not changed.
  - **Every option of the apps is judged.** `WorkflowSettingsQuestionTests` reads every text written like an
    option (`"--name"`) in the C# sources of `src` and holds a table that says of each whether it names a program
    the window starts by itself, a file the window writes by itself, neither, or is another program's; the first
    two kinds must be the two lists above. A new option of any app fails the test until it is judged.
  - **A live run.** A workflow whose `# Needs:` line names Claude Code signed in, the network or GitHub is played
    without the run's guard (AU-6b.9): its windows start the real Claude Code, or any program a start line names,
    and do not refuse Install it now, the update or its check. The notice says so, whatever else the workflow
    holds: in its first line "It is a live run." ("This workflow is a live run." when nothing stands before it; for
    a folder, "They include 2 live runs."), and after the lists "A live run is asked for by a Needs line: its
    windows may start the real Claude Code, not only the stand-in, and may install a program or an update.".
  - **The order** (the same third reading). The first line is axKit's own and holds one sentence for every kind
    present, with its count, and the live run: "This workflow runs 1 command on your computer. It writes settings
    its windows start with, in 1 place. It starts a window with a program the workflow chooses, or on the settings
    its windows start with, in 1 start line. It starts a window told to write 1 file outside the run's folder. It
    is a live run.". No text of a workflow's stands before it: until then each kind's sentence stood before its
    own list, and one very long command pushed the later kinds and the live line far down. Then the lists, in
    that order, each after its own line, each of the last three followed by why it matters; then what a live run
    is; then "Run it?".
  - **A name is the workflow's own text, and is shown as such** (the second reading). Each name stands on a line of
    its own, and the line before a list says how many lines of it follow, so that a name written like a sentence
    of axKit's ("x. Run it? Press Tab") is counted among the workflow's; nothing in a name is unseen or unheard, a
    line break made by an escape included, which is written as its code (bundle
    `AxKit.Core/DisplayText.VisibleCommand`, security rule SR-114); a written place's name longer than 120
    characters is cut there, "... (cut here; 311 characters in all)" (`RunSentences.NameLength`). A command, a
    start line and a written file's path are never cut: they are what would run or be written. The line before a
    list also says how many characters each line has as it is shown, a cut name's own "cut here" words included,
    so that the next line is not counted through a text that wraps: "The command, in the workflow's own text, on
    the next line, 8 characters long:", and for several, "The 3 commands, in the workflows' own text, on the next
    3 lines, of 5005, 8 and 205 characters:". Every line's length is said, the short ones too: the notice wraps at
    the window's width, which no number in the code knows, and behaviour holds no threshold (the maintainer's
    standing rule; a fourth reading, 2026-12-23: until then the length was said only above 120 characters).
  - **No question does not mean no program, and a window's own question is not the user's.** The notice is asked
    when the workflows that will run hold one of the five, and never otherwise; its words are
    `RunSentences.Question`. It reads the lines for what they say plainly. A workflow drives axKit's windows, and
    a window can start a program with no line that says so: a command typed into axTerminal's field (or handed to
    it with `--command`) and sent with Enter, a file opened from axFile, a path typed into a window's own field
    (AU-6b.8). A window of a run asks its own questions on the run's desktop, where the workflow's keys answer
    them and the user never hears them: axMCP opened on a folder with its `.mcp.json`, an axList list's action, a
    workflow run inside the run. The start lines of such windows are not named. The guide and the F1 text say
    both in these words.
  - **What is tested, and where.** `WorkflowSettingsQuestionTests` holds the words and their order, what raises
    the question and what does not, that every `ScriptRunner.Play` of the window's own code stands behind the
    question's answer, that the one notice has Cancel as its default, and the wait on the answer without a window
    (`QuestionWait.Answered`: only an answer of Run is true; a stop asked or a window closed while the notice
    waits is a Cancel). Held by the window script `tests/scripts/axWorkflow/02-run.txt` alone: that Enter and
    Escape reach Cancel in the notice itself, that "Not run" is then said and nothing of the run starts, and that
    Run starts it.
  The command line asks nothing: its scripts prepare the home of their windows, and their stand-ins, this way.
  To reverse: drop the question in `AutomateForm.Run.cs` (`RunSentences.Question`, `CommandsAllowed`).

## 7. Later

- The user's own workflows beyond the tests, and what they may drive (AU-D4), are for later (the user, 2026-11-11).
- Changing steps (AU-4.3), with the blocks' editing (AU-D5).
- Playing `otherwise` blocks and steps other than `expect said` that go on when they fail (AU-D7).

**Decided and not built** (the maintainer, 2026-12-24 to 2026-12-31; bundle SPEC.md AX-11.25 and AX-11.27;
`docs/axKit/trust.json`; the answers of 2026-12-31 are "In 7" above). Nothing above changes until it is built.

1. axWorkflow becomes a protected app: its window answers no program. Until its workflows are sealed (point 2)
   its window's sentence says so (his yes of the night of 2026-12-25; `docs/axKit/plan.md`, "The designs owed
   before layer a", design 5): "axWorkflow is protected: closed to programs. Its workflows are not encrypted
   yet."
2. The stored workflows rest in one encrypted file of axWorkflow's own, on the protected store of layer d.
   The master password is asked only after his own key, typed in axWorkflow; after that one
   unlock the stored workflows run unasked for as long as the unlock's type says (his words of the night of
   2026-12-25: for this operation, for the session, or one of a few timed choices), and before it none runs. A
   locked workflow is one that rests there (his words: "treat these as workflows locked in protected private
   workflow store"). The user's own save is the consent to what they changed (2026-12-31), so a change no longer
   clears a trusted field, as the answer of the night of 2026-12-25 had it. Everything a stored workflow runs or reads
   as instructions rests inside the file, and a step that points at a file outside it asks at each run. Only the
   user's hands change a stored workflow, in this window.
3. A plain JSON workflow file still runs as today: unlocked, acting only in the windows its own run started, so
   the window scripts of the repository keep running as they do. In axWorkflow's window of release 6 such files in folders
   go (the maintainer, 2027-01-01; "In 7").
4. No workflow reads another encrypted database, unlocked or not (the maintainer, 2026-12-31, "No, stop and ask me",
   in place of the answer of 2026-12-25). A step that needs a secret value stops, and the user puts it in with axVault's
   own key; no stored workflow answers a secret question beforehand. AU-6b.10 stands: no step reaches a protected app's
   window. A workflow stays inside the permissions of the windows it acts in (rule 4), with one named exception: a stored
   workflow of the user's own may end or restart the screen reader, or end one of axKit's own processes, a grave alert at
   every run, the screen reader started again (`docs/axKit/trust.json`, RA-6). No program, AI or draft may.
5. A workflow's run step is a kept command line (AX-11.21), and runs in axTerminal in place of `cmd.exe` (AU-6b.8).
6. Moved out of 6 on 2026-12-25 (`docs/axKit/plan.md`): private workflows that run at sign-in, and the analysis
   of a workflow under each role beyond the mapping of every step kind to its permissions.
