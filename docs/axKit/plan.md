# The plan: what is still to come

The order of the work of release 6, and what has been asked for or suggested and is not built. **A builder reads "The
fresh start", "The seven steps", the loop its work goes through, and the part its brief names under "What each step
builds".** What was built is described by the specifications (`docs/axKit/SPEC.md`, `docs/ax<Name>/SPEC.md`) and held in
`CHANGELOG.md` and the commit history. Work in hand has its items in the priorities list (root `CLAUDE.md`, rule 9); an
idea on this page comes back by a new item that points here. An open question of the maintainer's never stands as prose in
a document: it is an ask of the asks list, and is found there once it is answered. `tools/open-work.ps1` prints every place
where open work or an idea can stand (`working-process.md` section 9.5).

## The fresh start

There are two parts (the maintainer, 2026-12-31), and everything below follows from this.

- **axKit itself is rebuilt and rewritten from scratch**: what is shipped, with its specifications and its tests.
- **The development ecosystem stays and goes on working**: the procedure, the tools, the checks and hooks, the briefs and
  agents, the lists, the release and the way to the Store, the runners of the tests and the window scripts. The
  maintainer: "we are not necessarily rebuilding or refactoring too much of the development ecosystem unless it needs to
  adjust to the new axkit codebase". A part of it changes only where the new code or tables need it to, in the step that
  needs it ("Where the ecosystem changes", below).

1. **A clean start inside this repository**, not a new, empty one, and not updates of what is there. Git holds the old.
2. **New code and new specifications are written fresh from the approved tables**, never patched from an old file or an
   old page.
3. **The test for what comes over from the old project.** A thing comes over only with a yes to all three: it is truly
   essential; it is valuable; it cannot be done in a cleaner way. The reason is written on its line in the list of files
   (step 3). Without that reason it goes.
4. **The question before anything is built**: is there a better or simpler way that matches the principles? It is the
   first step of the loop of a piece and of the loop of an app, and its answer is written down. A better way that changes
   something approved goes to the maintainer before it is built. It is asked of axKit's pieces and apps, not of a tool
   that works.
5. **The prototype is read when its turn comes, and left alone until then.** The whole of it stands at commit 3a44e053;
   step 3 names a later one here if the code changed before the first removal (the assistant's). The rows of a piece or
   an app name the prototype's files and scripts they were drawn from. The first step of each loop reads those, from
   git, as a source of what worked, never as code to carry over. Nothing of a later app is looked at, mended or updated
   before its turn.
6. **The general types and infrastructure that hold the apps stable are kept stable** (the maintainer), each with its
   reason on its line, as point 3 says.
7. **The principles are nine**, approved by the maintainer on 2026-12-31: accessibility, user control, stability,
   privacy, local first, security, honesty about AI, modularity, longevity.

### Where the ecosystem changes

A tool or a check that reads something old is turned to the new tables in the step where the old thing goes. It is taken
out only when something else, named, does what it did. The places known now:

- *Step 2*: the approved words of the principles in `rules.json`; the check of the rows; the guard's row for what is
  locked.
- *Step 3*: the list of files with its check at every push; every tool, check and generated page that reads what goes.
- *Step 4*: the bench; the check that holds each step of a window script to the piece it acts on.
- *Step 5*: the scripts that write the lists, which then write through the new library; `adding-an-app.md`, with the
  script that makes a new app.

## The direction

- **Decisions become contracts** (the maintainer, 2026-12-31): "we need to get this all locked down to the core of the
  codebase so that things are determinsitically built from all these decisions as immutable contracts".
- **Held in code, for decades** (the maintainer, 2026-11-27): what is finished is locked in by a test, a check or a
  generated page, never by a practice.
- **No goal over four actions, three where it can be** (bundle SPEC G7; `tools/graph-check.ps1 -Page` lists the goals that
  are over, and the list never grows).

## The seven steps

Decided by the maintainer on 2026-12-31. They take the place of the phases 3 to 5 and the layers a to e of 2026-12-21,
whose text is in git (this file at commit 505bb657). What is marked as the assistant's is the maintainer's to change. No
release is made between the steps, and a release is made at the maintainer's word alone.

| Step | What it is | It ends when |
| --- | --- | --- |
| 1 | Freeze: the canon and the pages agree | every decision has an id in one list |
| 2 | Contracts: the principles and nine tables as rows, the commands and screens of every app | the maintainer has approved them, and no row holds a guess |
| 3 | The clean start: the canon consolidated, the principles held, the tools ported, and what is going goes | every decision is linked, no file is unclaimed, and nothing that goes is left |
| 4 | The bench, then every piece, each through the loop of a piece | every piece is locked |
| 5 | Two proving apps, axRead and then axList, each through the loop of an app | both are locked, and the tables are put right by what they taught |
| 6 | The other apps, each through the same loop, axAI last | every app of 6 is locked, and the copy of axChatCloud is gone |
| 7 | Finish: the proofs, the passes, the release | the maintainer says the word |

A step may begin while the one before it ends, where it needs nothing that is still open there.

### The rules of all seven

1. **Each thing is built once.** Nothing of today is mended, moved or polished. A known fault of today's piece becomes a
   line of its specification, which the new piece must pass (the maintainer, 2026-12-31: "we do not need to fix broken
   things now, we just need to extract their ideal spec").
2. **No bridge, no old and new side by side.** Nothing is kept alive for its own sake. The one exception is
   axChatCloud, which the maintainer uses every day (step 3).
3. **A contract is a table, written as rows in C#** (rule 10 of `apps-of-7.md`). Code names a row, so that the compiler
   holds it.
4. **The list of pieces is closed.** A piece outside it does not pass the checks.
5. **A higher layer is simpler than the one below it.** A component, a window and an app say only which pieces of the
   layer below they hold, in what order, where the focus starts and returns, and what Enter and Escape do. They add no
   key handling, sound or speech of their own inside a piece, and mend no fault of a piece: the piece is mended. A check
   holds it (the assistant's reading of the maintainer's "increasingly simple as things get higher level").
6. **The maintainer's ear once for each thing.** What a script can hear, a script hears. What the maintainer approves on
   the bench is approved in every app.
7. **Settings, secrets, trust, the network and a program start are read a second time in full**, in whichever step they
   are built, and no build lets a program do what the build before it refused or asked, but where a decision says so by
   name (SPEC AX-11.29).
8. **Each step starts from the values and the rules that govern it** (the maintainer, 2026-12-25), read from
   `tools\rules.ps1` (`-Value <id>`, `-Gaps`); a rule's missing table, check or tool is made before the code.

### The loop of a piece

Every primitive, component and window goes through it, in step 4.

1. **The prototype and the question** (the assistant): what its row names of the prototype is read, and the question of
   the fresh start is asked. The answer stands with the piece's specification in `pieces.md`.
2. **Its tests, then the piece** (the assistant). The tests are written from the specification: every state, every key in
   each, the way in and out by Tab, a held key, a fast run of keys, an empty and a long case. Then the piece is written
   new. What Windows and NVDA were found to do (`pieces-measured.md`) binds it.
3. **The scripts, then NVDA** (the assistant). Scripts try every key on the bench. Then comes the pass with NVDA, while
   the maintainer is away.
4. **The maintainer tries it on the bench**, a few related pieces in one sitting, and says yes or what is wrong. What is
   wrong is put right in the specification first, and the piece goes back to 2.
5. **It is locked**, after that yes ("What locks a thing", below).

### The loop of an app

Every app goes through it, in steps 5 and 6, once its rows are whole (step 2).

1. **The prototype and the question** (the assistant): what the app's rows name of the prototype is read, and the question
   of the fresh start is asked of the app as a whole and of each of its goals. The answer stands with the app's rows.
2. **The commands and the menus.** The menus are made from the command rows, in the order already decided: which menus
   there are and in what order (SPEC AX-9.1), and the order of the groups in one ("The command rows, the menus and the
   keys", below). The order inside each menu is **the strict order of the groups, with Exit always the last item
   of its menu**, in every app (the maintainer, 2027-01-01). It is written into the rows and judged by ear on the bench.
   Which command belongs to which permission is decided in the same step: first what each permission should let a
   program do in this app in the ideal, then the app is shaped to it where a way is found (the maintainer,
   2026-12-24).
3. **The keys, in three layers**, each settled in its own table: the keys of every window, settled once for the bundle;
   the keys of the window type, settled with that type; the app's own, **settled here, with the maintainer**. A test
   refuses two keys that collide where both are heard. An app adds a key only to the third layer.
4. **The walk** (the maintainer). The bench shows each screen from its row, with made-up data, before anything works
   behind it. What the walk changes, it changes in the row. Each goal of the app that takes more than four actions is
   decided there by the maintainer, the consent forms first. The key that opens the app is not counted, and a consent
   form counts as one action.
5. **What it does is filled in** (the assistant): the app's specification written fresh from its rows, a test for each
   goal, then the code that connects the rows to the work; then the window scripts and the pass with NVDA.
6. **Its built-in workflows are written** (the assistant), as rows, once its goals pass ("The built-in workflows", below).
7. **The maintainer uses it for real**, and says yes or what is wrong. What is wrong in a row is put right there first.
8. **It is locked**, as a piece is.

### What is tested where

Two kinds of test (the maintainer, 2026-12-31), and neither repeats the other.

- **A piece's tests** prove what every app gets from the piece: once, on the bench, and locked.
- **An app's tests** prove its connecting code alone: one for each goal that an action of the app must reach. An action
  that reaches no goal of its own gets none.
- **A key is proved once, in the piece's tests**, on the path a person's press takes: the window's own handling of the
  key, whether the command acts there, and what the screen reader does with it. A command called by its name proves
  the command, not its key.
- **An app's scripts check only what that app alone does.** One short script of each app proves that it is connected:
  its window opens, the focus lands, its main goal works. What a piece does is never checked again there.
- **A built-in workflow is no test.** It holds only the steps a user takes to get the thing done. What tests a
  refusal, a wrong input, a repeat or a fault that came back is a test of the piece or the app.
- **A change of the map fails the run.** Each window names its places in a table with ids that never change. A place
  added or gone, or an action whose key, landing, words or kind of event changed, fails the run, and each difference
  is said in words a person reads ("Ctrl+R used to land on Find and now lands on Replace").
- **What is owed a hearing is known action by action**: when a script last played it, and when a pass with NVDA last
  heard it. One never heard is owed.

The goals of today's window scripts are kept as the list of what the new apps must still reach (the assistant's). Each is
sorted, with the rows of its app, as a piece's, the app's or a built-in workflow's.

### The built-in workflows

Workflows for a person, the tutorials of axKit, shipped in release 6 (the maintainer, 2026-12-31: "a listing of workflows
that are just like commands").

- **One table of rows, held by axWorkflow.** Each step names a command, so that the key it tells comes from the table of
  keys.
- **A title says what the user gets done**, verb first, in the user's words and in one voice, with no key in it. The
  titles are the maintainer's to change.
- **A page is heard, not seen.** Every sentence is short and says one thing a person does or hears. A key has one
  spelling, typed text stands in quotes, equal steps are said once with their count, and a part of a sentence never
  reads as a whole one. No word of the tooling, no file path, date, version or commit stands there: a screen reader
  would read it after every workflow.
- **The list finds a workflow by its words and says the way to it from where the user is**, key by key (the
  assistant's).
- **Every window lists them**, as it lists its commands and its keys: a page to read, and a list to search. That page and
  that list are built once, with the bench. An app's own rows come in its loop. That list is not the list of commands on
  F1, which holds its window's commands alone; those of every app are searched in the round of axOpen (the maintainer,
  2027-01-01). Which there are is in each app's entry of `apps-of-7.md`.
- **They are not tested again as workflows.** Each step is already proven by a piece's or an app's test. One check holds
  that every step names a command that exists and is proven.
- **They keep the promises about permissions, AI and the network.** A check refuses a row with a step no program may take:
  a permission changed, a question answered, a secret, a connection opened, anything handed to an AI.
- **axHelp, the app and a window's own, reaches them through axWorkflow**, and so do axAI and other programs, through
  axWorkflow's MCP. That way comes with axWorkflow (step 6).
- **Who runs them** (the maintainer, 2026-12-31). The user, by pressing Run: that is enough for that run in that window,
  the one exception to the rule that a workflow stays inside a window's permissions; what would ask by hand still asks.
  axHelp from the start, inside each window's permissions. An AI or another program only when the user turns it on.

### What locks a thing, and what may change it

- **What is locked**: a row, a principle or a specification at the maintainer's approval; a piece at their yes on the
  bench; an app at their yes after real use.
- **What the lock is**: the tests run at every push, and the guard refuses a change to a locked row, specification or
  test. The guard's row for this is a change of the guard, so the maintainer's yes puts it in (step 2).
- **What may change it**: the maintainer's yes, and nothing else. The specification or the row changes first, then its
  test, then the code. A test that fails is answered in the code. Code may change without a yes while every locked test
  passes and nothing the user hears or presses changes (the assistant's).
- **After a change of a locked piece** it goes through its loop again, and the check of every app that holds it runs
  ("The component library", below).

### Step 1, freeze

- *Done*: the pages say what the canon says (`apps-of-7.md`; units u109 to u112).
- *Left*: the one list of decisions, each with its id, its words and where it is written. The maintainer answers what two
  pages say differently.
- *From now on*: a new idea goes to "Still to come" or "Later apps" below, not into the work.

### Step 2, contracts

*Done* (2026-12-31):

- Approved by the maintainer, not yet rows: the nine principles, and seven of the nine tables: apps and windows, keys,
  events, connections, permissions, settings, files.
- The pieces, the eighth table, have their specification: `pieces.md`.
- The commands, the ninth, and the screens are approved in words for axRead and axList: `docs/axKit/apps-of-6/axRead.md`
  and `docs/axKit/apps-of-6/axList.md`.

*Left*, in this order:

1. *Done*: **the principles in their table**, `rules.json`, in the approved words, each rule with its table, its check and
   what enforces it, or the word "unheld".
2. **The approved tables as rows in C#**, which code must use ("The contract tables", below), apps and windows first,
   since every other table names one. With them what was found missing (the assistant's): columns of apps, files and
   keys; the reasons of a refusal and the kinds of alert; the kinds of value. What else is found becomes
   a column of a table or a table of its own; the list of the tables is the folder itself, and the judge counts it.
3. **The pieces as rows**, a closed list in three layers: primitives, components, windows; and with them the words of the
   pieces and the words every app shares.
4. **The commands and the screens as rows**, those of axRead and axList first. Those of the other thirteen apps of 6 are
   drafted, and being made whole: axAI, axClipboard, axEdit, axFile, axHelp, axInbox, axNetwork, axOpen, axSettings, axTerminal,
   axUtilities, axVault, axWorkflow. A screen's row is one window, form, notice or alert: its window type, its pieces in
   Tab order, what each holds, what opens it, where Escape goes. A screen the closed list cannot make is a named gap, with
   the simplest way to make it from what exists put first.
5. **The check of the rows.** Every command has its screen or its effect. Every screen is made of pieces of the closed
   list. Every goal of an app is reached by its rows. **No app is begun while its rows hold a guess, a hole or an open
   question.** Each decision's id points to its row or its test, and one with neither is a named gap.
6. **The guard's row** that keeps the contracts.

*The maintainer*: approves the commands and screens of each app once, as a short plain summary; answers the gaps, or puts
one after 6; says yes or no to a new component; says yes to the guard's row.

*Closes it*: all six are there, the rows of the thirteen among them.

### Step 3, the clean start

No code of an app or a piece is built, and no pass with NVDA is made, before this step is closed (the maintainer,
2027-01-01). The order of the work, the same day:

1. **The reaping is finished.** Every decision is a row of the register, `spec/decisions.json`, found with
   `tools/decisions.ps1`. What is open is asked, and what two rows say against each other is settled.
2. **The canon is consolidated.** Every decision has its home in a table and a link to it. The answer stands in the table
   alone, never in the register. The page of an app or a piece becomes numbered rows, one statement a row. The old
   documents are dissected until no statement of theirs is without a place.
3. **Accountability is built in.** Four kinds of row in one chain: a decision (who, when, why), a principle or rule (what
   always holds), a practice (what is done, with what sets it off: an event, a condition or an interval), and a check (what
   fails when it was not done). Each names the one before it. A script lists every principle without a practice or a check,
   and every practice and check without a principle.
4. **The tools are ported.** Each tool of the development is read, kept or dropped, and moved into the one place of the
   tooling. Each names the practice it serves. Specification, program and tooling refer to each other in one direction
   alone: tooling to program to specification.
5. **The last point of the old program is tagged** `before-clean-point`, by the coordinator: the commit before the
   removal, the last that holds the old program whole and the whole locked canon together. `spec/when-no-answer.md` sends
   there whoever finds no answer in the register. Nothing is deleted before the tag is made and pushed.
6. **What is going is deleted**, as the list below says, once all that is worth keeping has moved. Nothing goes before
   its line in the ledger of the dissection says where each of its statements went, or why it was dropped. Git is the
   archive.
7. **The clean commit**, with the tag `clean-point`: the canon, the principles with their checks and the tools that work,
   with the contract tables in `spec`, and no app yet. It is where the building starts, and what the boilerplate is made from.

A file of agreements is written by its tool alone, never by a direct edit: the guard refuses one (row G18, the register
first, each of the others once its tool is ready).

For the files, in this order:

1. **The list of files.** Every file of the repository is on it as new, as kept with its reason (the test of the fresh
   start), or as going. A check at every push fails on a file that no line claims.
2. **A built copy of axChatCloud is set aside**, in a folder of its own outside the repository. Nobody touches it until
   axAI takes its place. It gets its own folders and its own program name, so that a new build cannot change its settings,
   and closing every window in a new build does not close it (approved by the maintainer with the table of files,
   2026-12-31). The names are the assistant's: the folders `AxKit-kept` under AppData and Temp, the pipe prefix
   `AxKit-kept-mcp-`, the program `AxKitKept.exe`. They are changed in the copy's source alone, and its update check is
   off.
3. **The maintainer works in the copy**, which one script starts, for the chat over Claude Code and for axList. They
   said on 2027-01-01 that it works, so the removal may go ahead.
4. **What is going is deleted at once**: the code, the pages and the tests. The apps of today go with it, and Claude's
   help inside every window with them (rule 5 of the canon). They need not keep working meanwhile. The functions of
   axCalc that axUtilities needs are put to the same test as everything else.

*Closes it*: no file is unclaimed, a search for each thing that went finds nothing, every approved decision has its
link, every principle has its practice and its check or is named as only written, and GitHub's build passes. The
search leaves out the records whose job is to name what went: the list of files, the register, the changelog and the
ledger of the dissection (the assistant's).

From here an app of 7 is absent until its loop has built it. Where an older entry below says what an app of today does
until it joins another, it speaks of code that this step removes. Until axHelp stands no window answers a question about
itself; the maintainer accepted that on 2026-12-31.

### Step 4, the bench and the pieces

In this order, by what rests on what, each layer locked before the next:

1. **The event bus** inside the process, with its router and axKit's own handler (below), since every piece raises
   through it.
2. **The bench**: one window that shows one piece at a time on made-up data, with no app and no workflow. For every key it
   records side by side what the piece did, which event it raised and what NVDA said, so that a fault is axKit's or the
   screen reader's by the record and not by a guess. The record is what axKit's own handler gave out, as one timeline,
   each entry with its kind. In a test run it also holds what an outside program would be given, so that a check can
   say what would leave a window. With the bench come the page and the list of the built-in workflows.
3. **The trial of the dialog's reading order**, before any piece: that its text and the first thing after it are both
   heard whole, in that order. Held in the trial with NVDA of 2026-12-31: one way said both in every run
   (`pieces-measured.md`, D15 to D18). The dialog is built so, and the bench proves it again in the piece.
4. **The primitives**: the read-only text, the row and the two lists, the fields with the full editor; then the button,
   the menu and the status bar; then the terminal's screen (placed here by the assistant). There is no surface for a
   video: axFile plays its sound and shows no picture (the maintainer, 2026-12-31).
5. **The components**: the dialog, first of information, then of a question, then of a form; then the queue, and the
   field with a list under it. Each moment in which what arrives seems unable to wait without moving the user is
   brought to the maintainer, one by one.
6. **The windows**: the hotkey window, the navigator, the editor, the conversation window.

What lies under the pieces (`pieces.md`, "Under the pieces") is built with the first piece that needs it (the
assistant's). Every piece goes through the loop of a piece.

*Closes it*: every piece on the closed list is locked.

### Step 5, two proving apps

In this order, each app through the loop of an app:

1. **The settings store**, with inheritance and the two switches, and **the gate** with the handshake and the doors.
2. **axRead**, first since it only reads.
3. **The one library for the one-file database**, with the hold and the table of places.
4. **axList**, which writes. Everything starts fresh (SPEC AX-5.14): the maintainer's development list alone moves, and
   the scripts of `tools` that write the lists write through the same library.
5. **What the two taught is put right in the tables**, with the maintainer's yes, before any other app. Then
   `adding-an-app.md` is written anew from how they were made.

*Closes it*: both apps are locked, and no contract is known to be wrong.

### Step 6, the other apps

Built several at once where they do not share files, and brought to the maintainer one at a time, each through the loop of
an app. The groups, in this order:

1. **What the others rest on**: the background process with the run key; the protected store with its unlock; then
   **axSettings**, with the list of running programs that axProcess has today.
2. **axEdit, axFile with the player, axOpen, axClipboard, axTerminal.** axList's sealed lists are added here.
3. **axVault, axNetwork, axInbox.**
4. **axWorkflow, axUtilities, then axHelp**, local (`local-help.md`), which reaches the workflows through axWorkflow.
5. **axAI, last**, and with it what waits for it: axWorkflow's MCP, and the way by which axHelp and the user's key hand a
   request to axAI. The maintainer, 2026-12-31: "you can get axhelp working before axai", "there is norush to get axai
   working"; they work in the copy of axChatCloud until then.

*Closes it*: every app of the five groups is locked, nothing in a window is built by hand, and the copy of axChatCloud is
removed at the maintainer's word, once axAI stands.

### Step 7, finish

- *What is done*: the specification of a window's own axHelp; the security proofs; every document read once; the window scripts of every app and the pass with NVDA.
- *Closes it*: the checks of a release (`process.json`, the moment "release") and the maintainer's word.

### What each step rests on

The order of the steps was checked against what each shared piece needs (the assistant, 2026-12-31). This is where each is
built, and before what.

| Piece | Built in | Before | Why there |
| --- | --- | --- | --- |
| Event bus, router, handler | step 4, first | every piece | a piece raises through it, and the bench records what it raised |
| One table that runs a command | step 4 | the menus and the list of commands | both are made from its rows |
| Settings store, the two switches | step 5, first | axRead | every app reads its settings, the text size first |
| Gate, handshake, doors | step 5 | axRead | a window binds its commands through it; the alert it raises is locked in step 4 |
| One-file library, hold, places | step 5 | axList | axList is the first app that writes a database |
| Background process, run key | step 6, first | axOpen, axClipboard, axVault, axInbox, axAI | each has a key that works in any program |
| Protected store, unlock | step 6, first | axSettings, axVault, axAI, axWorkflow, axHelp | what a protected app keeps rests in it |
| axSettings, the grants | step 6, first | axFile, axTerminal | each asks it whether a kept command line is approved |
| axNetwork, the door | step 6, third group | axAI | axAI's requests and the model's download go through it |
| axWorkflow | step 6, fourth group | axHelp | axHelp finds and runs the workflows through it |
| The one function that hands a command to axTerminal | with axTerminal | axWorkflow | every command of a workflow goes through it |

### Where each stage of the priorities list falls

An item's Stage and Release fields still carry the names of 2026-12-21 until the coordinator moves the items. **The
Release numbers 6.1 to 6.5 name no release.** Where another page, a script or an item says a phase or a layer, this table
says the step.

| Stage | Old name | What it held | Step |
| --- | --- | --- | --- |
| 3.0 | before layer a | tables, designs, sittings | 2 |
| 3.0 | | the shared code's folders | 3 |
| 3.a | layer a | the rows of commands, menus, keys, permissions | 2 |
| 3.a | | menus, Context, list of commands, status bar | 4 |
| 3.a | | the gate, the handshake, the doors | 5 |
| 3.b | layer b | kinds of alert, the rows of the forms | 2 |
| 3.b | | event bus, read-only text, fields, choice, form, notice, alert | 4 |
| 3.b | | the gate's side of the inbox | 5 |
| 3.c | layer c | background process, global keys, run key, axInbox | 6 |
| 3.d | layer d | settings store, the switches, the one-file library | 5 |
| 3.d | | protected store, axSettings, the Permissions form, axNetwork | 6 |
| 3.e | layer e | list, Markdown view, item pane, windows, steps typed by piece | 4 |
| 3.e | | words of the apps, axList's change | 5 and 6, each with its app |
| 3.e | | the joins, sealed lists, the function to axTerminal, axUtilities | 6 |
| 3.z | the close of phase 3 | `adding-an-app.md` | 5 |
| 3.z | | the rest of the clarity work, the prune of tests | 3 |
| 4 | phase 4 | the page that sets up a local model in axAI | 6 |
| 4 | | the local axHelp | 6 |
| 4 | | the specification of a window's own axHelp | 7 |
| 4.z | the close of phase 4 | its passes and its sweep | 7 |
| 5 | phase 5 | proofs, documents, the release | 7 |

What is still open of phases 1 and 2 (stages 1 and 2) is not in the table: by rule 1 a fault of a piece or a window that is
written anew becomes a line of its specification, and the rest goes on as items. The numbered points of phase 2 that code
and pages cite are below ("The locks of phase 2").

### What was moved after 6 or dropped

- **After 6, with their places held in the contracts**: axKit's own voice and axKit without NVDA; events to an outside
  program; the other apps of 7; and the list "Moved out of 6 on 2026-12-25", below.
- **Dropped, since everything is written new**: the apps of today moved one at a time onto each layer; the record of
  their scripts as a baseline; today's files moved into folders; today's places that raise an event sorted; rows for
  today's apps and windows; a component kept because it exists.

## What each step builds

The second part: each piece in full, under its step. What a specification says in full stands here as its number.

### The contract tables, column by column (step 2)

  **The columns of the contract tables** (the assistant's plan of 2026-12-31, the maintainer's to change; decided
  that a table is rows in C#, rule 10 of `apps-of-7.md`). What each table has in its first version. A *seat* is a
  value that is there and marked not built. Words the user hears are named by their id. Where the content of a table was
  approved on 2026-12-31 (step 2), what was approved stands over a column here.

  - *Apps of 7* (25 rows and the retired ids): id; letter; name; what it is; state (built, planned, retired); local or connected; the outside programs it is an access layer over, or none; the programs it starts
    (none, opens what the user picks, on their own terms); ordinary or protected, from its data class; what it keeps
    (one file of its own, a shared format, nothing) and its extension; its command table.
  - *Windows*: id; app of 7; project; window type; command table; edits (holds its file) or only reads
    (holds nothing); left out of pictures or not; a seat for its own axHelp.
  - *Tools*: one shape for the rows of axKit Tools, of axUtilities and of axWorkflow's MCP (rule 9): name; what it
    says it does; guidance for the AI; its values, each with name, type and whether it is needed; permission; what it
    runs; whether it changes something; whether it names a window; its app; its source; locked or not; on by
    default, no; its name in the log. The row of a utility has values in and one value out, and no permission to act.
  - *Keys*: id; chord; scope (the bundle, one window, any program); family; the idea it keeps, and the unit for each
    kind of file (Markdown, text, JSON); the command it runs; moves, reads or acts; the process that holds it, for a
    key from any program; kept free, and why.
  - *Who asks*: id; the door it comes through; how it is proved; built or a seat; bound to one window or not; what it
    may do past a window's permissions; whether it may answer a command's own question beforehand; whether it may
    read an unlocked database. Its rows: the user's hands; a program; a window's own axHelp (a seat, nothing past
    the window); the axHelp app, proved, the one that holds more than a window does (rule 4); a locked workflow's
    run, nothing past the windows it acts in; axInbox; an axKit window; the runner, in the test build only.
  - *What is answered*: id; ends or waits; the reason, from a closed list; what the program is told; what the user
    hears; whether a program may try again; built, or a seat (waits as a secure request). The reasons from the start:
    Ask is off; no permission; held by the user's edit; the AI switch; the network switch; connection shut;
    protected app; database unlocked; no such command; the user said no.
  - *Commands*: id; words; menu, group and place in the group; key; moves, reads or acts; mark; what it takes; what
    it gives back; the setting it changes; withheld from programs, and why; the kind of its own question;
    permission; class of alert; what it reaches (this window, this app, a file, a program, a connection by its id);
    whether it stays inside its window; what it acts on (what the user is on, other items, the whole file); whether
    it moves the user; the screen it opens, or its effect; how a delete is taken back, or that nothing brings it back;
    the kind of event it raises; window; app of 7; built or not. In more words:
    - *The name* a program or a script calls it by is its words, without the mark of its letter and without the three
      dots. Where two commands of one window share the words, the words, a comma and the menus. The whole name is
      compared with the whole name, case not mattering: one command is found, none is unknown, several are ambiguous.
      Nothing is searched and nothing is guessed.
    - *The key* is a value of the row and is never read back from a text that is shown. A command whose key is a place
      in words ("Enter in the field"), or the focused control's own (Cut, Copy, Paste, Select all), shows that text
      and has no key of the window.
    - *Where the key acts*: anywhere, or only while the list or the field has the focus. The menu item always runs.
    - *The mark*: read, open, change or act. A row that a menu fills as it opens has the mark of its kind: a setting,
      change; a recent file, an open window and a recently closed one, open.
    - *What it takes*: nothing, a path, a name, free text, or a choice (on or off, or one value of a named group).
    - *What it gives back*, beside its words: words alone, place (where the window stands after it), state (the
      window's state after the change) or setting (the new value). A choice gives setting, and what moves the caret or
      the row gives place, by its menu item and by its key alike. Otherwise the mark says it: read gives words, open
      gives place, change gives state, act gives words. Each exception is named with its reason.
  - *Settings*: id in plain words; words; type; values; default; the bundle's only, or inherited; whether an app has
    its own value ready; the switch over it (AI, network, none); gives access or not; whether it names a server, an
    address, a program or a command line; what a program may do with it (read, ask to change, never); app of 7; the
    place it is kept. What an app only remembers is not in it, and the permissions have a table of their own, by
    window, with how long each lasts.
  - *Places*: id; what is kept; app of 7; path; form (one plain file, one sealed file, a shared format,
    a setting, a log, remembered); extension; held while open or not; who writes; data class; whether a program may
    reach it. No older form is read (SPEC AX-5.14).
  - *Steps of a workflow*: id; the level of its question (never; once, then remembered; every time; every time with the
    special gesture); whether the user's signature covers it; built or a seat; why. With it, what Enter and Shift+Enter do
    on a workflow in the search, by whether it uses the selected text and whether something is selected.
  - *Connections*: id; kind (request, program start, pipe); what it reaches (this computer, the local network, the
    internet) and the address or the program; the app of 7 that owns it; the process that makes it; the
    switch that stops it (network, AI, both); shut by default; who opens it; what crosses, and when; whether the
    program acts on its own terms.

Which of the nine tables of step 2 holds which of these: *apps and windows* holds Apps of 7 and Windows;
*commands* holds Commands and Tools; *permissions* holds Who asks and What is answered, beside the seven permissions,
their boxes and the roles (SPEC AX-11.18, AX-11.28); *files* holds Places; *events* is `families.json` and the four
tables of `events.md`, as rows; *keys*, *settings* and *connections* are as named. The words the user hears are in tables
of their own, rows in C# like every table, one for each app and one shared; a file is for a translation alone (SPEC
AX-6.7). The shared words and the words of the pieces come with the contracts, an app's words with its app.

### The command rows, the menus and the keys (steps 2 and 4)

**Commands first, and the menus inherit** (the maintainer, 2026-12-25: "refactor to have commands sorted and designed
first and then menu inherit rather than the menu first way"). A command's row is pure data in a `.Core` project,
and the window binds each row to what runs. The menus, the keys, the list of commands, axKit Tools and the command line
are made from the rows, and nothing reads a command back from a built menu.

**The doors** (the maintainer's decision of 2026-12-22; built in step 5). A menu item, a key, the list of commands, a tool
of axKit Tools and a command line of `AxKit.exe` are each a thin caller of the same call, with no code of their own beside
it. The lock is the window's, under the API, the same for every door. A check of parity fails when a command can be
reached through one door and not another without a reason from the closed list. **A program reaches a window only through
the API** (his answer of 2026-12-25, D32): a command by name, through the gate. No door opens a menu, types into the list
of commands or sends a key for a program, and a check holds it. A program running as the user that sends keys at the
operating system level is the threat model's line (AX-11.13).

- **The reasons a door does not reach a command are a closed list**: it has no key; it is withheld from programs, with
  why; it is not built. The command line is an outside caller, as axKit Tools are: what is withheld from the one is
  withheld from the other, for the same reason.
- **The connector of axKit Tools** is `AxKit.exe mcp`, started by the asking program as its child, speaking MCP over
  its standard input and output. It is no window and holds no state of the apps.
- **The user's own keys and menus under the one call** are where a mistake costs the user their keys. This part is
  built and heard with NVDA by itself, before an app stands on it (the assistant's).

**The menus, settled at the sitting of 2026-12-24** and written as rows in step 2. No app has an order of its own inside
a menu ("The loop of an app", 2). The items of each app, and what is marked as the assistant's below, are approved by the
maintainer with the rows of the menus.

#### What each menu holds

The eight menus are the same in every window, each with its letter: Session, Actions, Navigation, Context, Options,
Window, axKit, Help. A window over an outside program has one more, named for that program, between Context and
Options.

- **Session is the window and its access**: the status (F9), Programs may ask this window (Alt+F1, a checked item),
  Permissions for this session, and Exit last. The bar gains no menu. A File menu and a Data menu were drafted and
  dropped, and Alt+D stays axFile's Go to (the maintainer, 2026-12-25).
- **Actions**: what the app does to the whole thing, the same wherever the focus is, and the commands about what the
  window holds (new, open, save, export, refresh, the commands of a database, the clears), in a few submenus where an
  app needs them.
- **Navigation**: what moves the focus or the selection, or finds. The keys that only move or select are gathered in a
  submenu "Move and select" at its end, so the selection pair leaves Context. Find and Up one level join the
  navigators' menus.
- **Context**: what can be done with the thing the focus is on. In a hotkey window Enter's command stands here. A mark
  on a row, such as a bookmark, is no setting and stays here.
- **Options**: every setting, but for those a program's own menu holds. Three or more settings on one subject form a
  submenu. The settings of all of axKit are one submenu, "All of axKit", at its end, and one item that opens
  axSettings once that app stands (step 6).
- **The program's menu**: what the window has only because that program is behind it, a setting that program alone
  provides among it. The test: would a window over another program of the same kind have this entry in the same words?
  If yes, it belongs in one of the eight. Programs never reach its settings, as they never reach Options.
- **Window**: Recently closed, only while that history is on, and Close all windows (the assistant's). Open windows is
  axOpen's.
- **axKit**: what is for all of axKit and is no setting, and so never stands in an app's own menus. The two switches,
  for AI and for the network, are turned off here and come on again in axSettings alone. After 6 the command of
  axKit's own voice joins them.
- **Help**: the list of commands, the window's built-in workflows, the submenu Resources with its letter R, Send a
  report, Test a key, About (but for Resources, the assistant's). Updates and Your reports are axNetwork's.
- F7 and F8 stand in Context when they read the row and in Actions when they read the window.
- axTerminal gains a Shell menu. axFile's Context keeps its two axKit submenus and gains Send to. axList's Context on
  an item gathers Read, Edit and Move into submenus, one level deep.
- **Insert template** stands in axVault's own windows alone. A template is put in through its launcher and its keys
  (the maintainer's yes of 2026-12-25; for the fields and forms of axKit's own windows too: "The key is enough",
  2027-01-01).

#### How a menu is made

- No fixed length: each long menu is decided by ear. Every command has a menu item.
- The order within a menu is the strict order of the groups: open, read, change in place, clipboard, move and order,
  remove, hand to another app or to Windows, select. There is no exception for Find or for one app, and Exit is always
  the last item of its menu (the maintainer, 2027-01-01). Enter's command is first because open is the first group. A
  Context menu may put its main act second.
- Names are a verb and its object in everyday words, Windows' words where it has them, without articles ("Choose
  model"), and no word of axKit's invention. A name ends in three dots when the command asks before it acts. Every
  window of release 6 keeps to it (the maintainer, 2027-01-01).
- A submenu holds one kind, commands or checked items. A mix is kept only where the two are one subject.
- The window type makes the menu items its apps share, and an app supplies only its own: the hotkey window the bar,
  the status pair and Context, the navigator its shared commands, the conversation window the field's Send and guard.
  No type has keys for its places: Tab and Shift+Tab alone go between the parts (the maintainer, 2027-01-01).
- A command that several apps of a window type share has one name and one letter, set by the type. An app uses a word
  of its own only where its page gives one. The key and the menu item are made from the same command row.

**The keys.** One table (rule 5 of the root notes). The list of `HandKeyTests` ends empty, since no source types a key by
hand. Alt+F1 turns Ask on and off (SPEC AX-11.18), Alt+Shift+F1 ends every permission given for a session, F12 goes to
what waits and Shift+F12 opens the list of notifications (the maintainer, 2027-01-01), Ctrl+F1 opens the short list of the apps (`apps-of-7.md`, "The apps"), and Alt+F2 to Alt+F12, but for
Alt+F4, stay without a use (SPEC AX-11.29). Alt with a number or a symbol is kept free for the maintainer, Ctrl+Tab has no
use, Ctrl+M is Move in every window, and the looping sounds are on Ctrl+U (the maintainer, 2027-01-01). The keys of the read-only text are in `pieces.md`. The table is the default:
the user may change a key in a file of their own (`pieces.md`, "The keys can be changed by the user").

### The forms of a first start (step 2)

They are screens like any other, each a row, walked with their app. The words of the first question, whether Ask is on
for all of axKit, are settled (SPEC AX-11.18, Ask). No row of forms meets the user at the first start: that question
is the one form there, asked once, and it starts on No. Every other consent is asked as its window is first opened.
The limits for merging two consent forms stand (phase 2, 11, below).

### The shared code's folders (step 2 on)

The names are the maintainer's answers of 2026-12-25. In both shared projects a folder is a namespace. A file is written
into its folder from the start, and one that is kept goes there in step 3.

- **`AxKit.Core`**: Apps, Files, Settings, Commands, KeyPresses, Lists, Items, Markdown, Text, Programs, Trust and
  Starting, beside the folders it has today.
- **`AxKit.Forms`**: Window, Services, Commands, Notices, Events, Controls, Conversation, Editor, Navigator,
  HotkeyWindows, Doors, Win32. The types `HotkeyForm` and, in Core, `Hotkey` keep their names.
- The tree is written first as a table in `components.json`, with its page and its check (root rule 14).

### The component library (steps 2 and 4)

**The closed list** (the maintainer, 2026-12-31: "i do not think we should add anything new beyond the things we have now
until something in the far future requres it. we have a simple set of components now and we just need to refine and harden
them"). It holds what exists today and nothing new. The one way to add a component: a screen that cannot be made from the
list, shown to the maintainer, and their yes. Naming a piece of today more finely adds nothing.

**The list and what each piece does are `pieces.md`**, worked out with the maintainer on 2026-12-31: primitives, components
and windows, their keys, their sounds, and what each changes in SPEC.md. This page keeps no list of its own. The
terminal's screen is a primitive too (the assistant's). `components.json` describes the pieces of today, and is written anew from the rows.

**What `pieces.md` does not say, decided already.**

- *List*: selecting many, moving a row, sorting and filtering, marks seen on a row and levels are switches of one list,
  never kinds of list. A row may be moved in every list whose order is the user's (SPEC AX-8.18), and never in a list of
  fixed order.
- *Form*: one page, nothing hidden below it; what more it holds is a last row that says its values and opens a second form
  (2026-12-31). A New of a thing with properties opens one. A new item of axList is typed in place, in the small box.
- *Alert*: a question of the queue. Its answers are deny once, deny for this session, allow once, allow for this
  session and allow for each of the usual times (5, 15 and 60 minutes), and it starts on a deny (SPEC AX-11.19). Its record is data: the kinds of alert are a table (the answer it
  starts on, its gesture, its kind of sound, where it may be answered), so that a new kind is a row. A program's own question fills the same record through
  that program's adapter (root rule 12); an app without an adapter lists the question and offers only to go to its window
  (the assistant's).
- *Grave alert*: a kind of the alert. It starts on allow and is answered only by its own gesture (SPEC AX-11.20). Its
  charging sound (2026-12-20) and the sound of leaving it (2026-12-24) are chosen by the maintainer's ear.
- *Form or alert*: a question whose whole answer is one choice out of a fixed set is an alert; a form is for what holds
  more.
- *A refusal is never silent*: where the window in front is a password field, a console or a protected window, a key that
  takes the selection shows a notice that warns, explains the danger and lets the user decide. It changes security rule
  SR-104, so it is specified first and read a second time.
- *Place picker*: the field with a list under it ("The sittings before layer a, held 2026-12-25", below).

**Known faults that are lines of `pieces.md`**: the row shown and the row spoken part company, a question that arrives is
spoken over and over, and the window goes blank for a moment.

**Security rule SR-38 keeps its aim and loses its hold**: no question is held shut for a first second. In every dialog with
a list of answers Enter twice answers, or Shift+Enter once, and the next question opens with nothing charged, so that no
press meant for the one before answers it (the maintainer, 2027-01-01; `pieces.md`, "The two Enters").

**Checked by composition** (from step 4 on). Every step of a window script is typed by the piece it acts on, and a check
without a window holds the step to that piece's contract: the key is one the piece takes in that state, and what is
expected to be heard is a sentence of a table. A change to a piece runs its bench and that check of every workflow
through it. The windows are played whole in an app's loop, at a release, and for an app whose own code changed. The
library of goals (`workflows.md`, the graph) stays whole, for help and for automation too.

**What must not happen**: a second framework beside the window types; a piece with so many switches that every app
differs again (a switch is plain, named in the table, and there is no threshold); a bench that grows into a product.

**Measured** before and after (`measurements.json`, FW-7.6): how far two apps of one type differ, what a new app must
write itself, and how fast a change is checked.

### The event bus, inside the process (step 4, first)

The bus, the router and the handler are of release 6. In short: each place that raises an event says what produced it;
the bus stamps the record and takes out what no client may have; a router gives it to a closed list of clients; the
one client of 6 is axKit's own handler, which plays the sounds, holds the speech queue and writes the record of what
was said and the log. Built first: the tables, the speech queue as a plain class with a clock, the record made at the
door, and the sanitizing with its cases. The inventory of what a screen reader says that axKit does not raise joins
them; raising those is after 6. Nothing is sent to any program. The design in full is `events.md`, sections 11 to 14
and 17.

#### What the bus, the router and the handler each do

- **The bus and the router are two because they are two jobs with two kinds of fault.** The bus answers for what the
  one packet holds. The router answers for who is given what of it, and that no client holds another back.
- One bus a process, on the window's thread, and none between processes (the maintainer, 2026-12-24). The events of
  one process are ordered by their id, those of two by their time (the assistant's).
- The bus gives to the router alone and knows no client. It never plays or speaks, never decides whether an event is
  heard, never changes or keeps a record, and carries nothing back to the place that raised it (the assistant's).
- What may leave is judged once, in the bus, as marks. Every filter, reader and route reads the marks, and none judges
  an event again.
- The router filters the packet for each client before it gives it: axKit's own handler is given more than an outside
  program, and no outside client is ever given what the handler alone may have (the maintainer, 2026-12-25).
- What a receiver takes out further is its own and no part of axKit's guarantee: every bound holds before anything is
  given.
- axKit's own handler is given everything, and through it the user hears everything. What is kept from programs is
  never kept from the user.
- The whole packet never leaves its process. What the handler keeps of it leaves by three bounded doors alone: the log
  of events (a kind and a time), what a window said (to a program, under its mark), and the recent actions of a
  report.
- While no route sends in a window, and outside a test run, nothing that could be given to an outside program is made
  there at all.
- A window's record of what was said holds that window's own words alone, also where one process has two windows (the
  maintainer, 2026-12-24). axKit Tools' record and the automation channel read it from the handler.
- What NVDA reads by itself (the focus, a name, a value, a menu, a typed character, a title) is not raised in 6 and is
  never recorded as said. The one exception is a list's resting row, said again after quick keys (`EventTable`,
  Landed).

#### How it is held

- **Every new place says what produced its event, and with what consent, as it is written.** A place that does not say
  so fails the check. No old place is sorted, since the old code goes.
- The one way in: the door alone gives to the bus, the bus alone to the sanitizing and the router, the router alone to
  a filter and a client. A check reads the sources for it.
- The layers stay apart, by the same check: the bus names no client, filter, sound or socket; the router names no
  field of words and reads marks alone; the filter reads the user's rules last; the handler is pure code that names no
  bus, router, door or route; one file alone of what it gives out names the sounds and the speaking.
- The word before a question, a dialog about a secret, a typed command line, a folder list and an agreement are marked
  as never leaving, and every place that speaks text an AI wrote names a model's step. A check holds both.
- What an outside client is given is a type of its own with only the fields that may leave, so that the compiler
  refuses the whole packet wherever a route's code is (the assistant's).
- A test holds each filter, cell by cell.
- Proposed, and settled at the sitting of this layer before it is built: the event as one record with its fields; the
  marks the bus sets; two paths, the plain one, and the protected one, on which a protected app's event reaches the
  handler and nothing else.

### The gate, the handshake and the doors (step 5, first)

- The gate judges a program's call by the seven permissions and their boxes (SPEC AX-11.16 to AX-11.18), as one function,
  and is read a second time in full. A call past a boundary raises the alert locked in step 4.
- The handshake (SPEC AX-11.17) is built and tested with it, by the tests' own console programs, with its list of
  exceptions empty. The run key joins it with the background process in step 6. Until then every asker but the user's
  hands is a program.
- The gate's side of the inbox is tested the same way: the alert's record with its id, and the inbox's role with the
  closed list of what it may ask.
- In the handshake the window makes the key and puts it into the process that Windows names at the other end of the
  pipe. The request is sealed under it. A proof that fails is an ordinary program's request, and the window says
  nothing of the failure, so that a program does not learn that it was tested.
- The automation channel proves its caller by the same challenge and answer. That is a piece of work of its own, once
  the handshake's code exists (the maintainer, 2026-12-25).
- Two gaps of today's connector are settled when the doors are built. While no axKit window is shown, an app that a
  program opens is started by the connector and ends with the asking program's processes. And after the answer "not
  known", an asker that asks again at once can start the app a second time.
- The command that ends every permission given for a session ships with it.
- Until axSettings' forms stand, a window's permissions come from today's two switches and from nothing else (SPEC
  AX-11.29, statement 90).

### The settings store (step 5, first)

Its contract begins with a sitting in step 2, which draws the line between a plain setting and a grant. Every setting is
inherited, with the two switches above every value (SPEC AX-5.13), and any setting can be changed by its name. No older
file is read, and none is deleted. A program's change of a setting comes no
earlier than this store, and the Options menu stays closed to programs until then. It is read a second time in full.

- **A settings file that cannot be read is kept as a copy.** An older such copy is never overwritten, and the new one
  has its date in its name (the maintainer, 2026-12-21).
- **A saved value that axKit cannot read stays in the file untouched.** axKit uses the default meanwhile and says once
  that the value was not read, and a save never writes the default over it (the maintainer, 2026-12-14).
- An agreement to a program whose record cannot be written counts until the window closes, and the user is asked again
  the next time (the assistant's).
- For its sitting: whether an open window takes over a change of a setting that another window made, or only at its
  next start, as today. The two switches above every value reach every open window at once.

### The one-file library (step 5, before axList)

Rules 6 and 7 of `apps-of-7.md`; SPEC AX-11.24, AX-11.25. The file, plain at first, the hold inside the library, so that no
app writes a hold of its own, and the table of places. The extension of each app is in SPEC AX-11.25 (the assistant's). One
design is owed in step 2: how an item links to another inside one file (`item-apps.md` IA-D3).
The sealed form is added to the same library in step 6, so that axList opens a plain and a sealed file the same way. axList's actions that run a program are not built into it:
they become workflows (step 6).

### What the others rest on (step 6, first)

- **The background process**: small, with no window, the one Startup entry. It holds every key that works in any program
  and opens the app's window; one app's key is silenced by a switch in axSettings (SPEC AX-8.11). Its contract is the
  launch sequence (`framework.md` FW-6.5, FW-6.5a). With it comes the run key of the handshake (SPEC AX-11.17), so that
  every start of axKit goes through it. axList's quick add joins it then. The time of every start is measured. It is read
  a second time in full, since it runs at sign-in. The assistant's recommendation: a bare `AxKit.exe` and the Store's
  first entry then open axOpen (SPEC B-8).
- **The protected store and its unlock** (statements 76a and 79, below). Its design comes first, for the maintainer's
  review, and it is read a second time in full. What grants anything rests in it; a plain setting does not. While it is
  locked, a kept command line asks for that one start, and a lasting grant counts as not given.
- **One older version beside each encrypted file**, also encrypted; a change of the master password deletes it. The
  record of the permissions has none. Workflows, and tools given to an AI, that come back from an older version are not trusted until
  the user says so (the maintainer, 2027-01-01).
- **axSettings' first form**: a protected app with the forms of Settings and Permissions, each one page, and the encrypted
  record of the grants. With it the Permissions form in its three places, the question of the first start, each app's
  setting for what ends a session (SPEC AX-11.16, AX-11.18), and the title's words (AX-9.6).

### The apps (steps 5 and 6)

What each keeps and drops is its entry in `apps-of-7.md`. What the plan adds:

- **axList**: its sealed lists, with the window that is in use while one is unlocked in it (statement 75), when the sealed
  form is there. Its databases are a list, each by its place. Of two axKit windows on the same thing the second is
  read-only ("The sittings before layer a", below).
- **axFile, axTerminal**: each asks axSettings, over the proved connection, whether a kept command line is approved
  (statement 48a). axTerminal brings the one function that a workflow's commands go through; with the network off it
  refuses.
- **axVault**: built once, on the protected store, without the KeePass format: it holds databases and nothing beside them,
  one the default, and no KeePass file is opened or read in (the maintainer, 2027-01-01). Its rules are in "The decisions of
  2026-12-25", below, and SPEC AX-5.13 and AX-11.25. The sounds that read a typed password come first (`pieces.md`, "Field
  of one line").
- **axNetwork's first form**: the updates, the installers, the sending of reports, the model's download and the list of
  connections ("What moves by rule 1" of `apps-of-7.md`, and its entry there). After an update it is the one window that
  opens by itself (the maintainer, 2027-01-01). F4 stays in every window and writes the sealed report,
  which its writer cannot read again. The
  documents of root rule 8 change with it.
- **axInbox's first form**: one list of the requests of programs that wait for the user, the oldest first (the maintainer,
  2027-01-01), opened from any program by Ctrl+Shift+Left bracket (SPEC AX-8.11). Every answer it may carry ships at once, the grave ones included (statement 74a).
- **axAI**: axChatCloud, axChatLocal and axMCP in one window, with Add axKit to Claude Code, its one global key
  (Ctrl+Shift+Apostrophe, its conversations; the maintainer, 2027-01-01, SPEC AX-8.11) and the one page that sets up a local model (`docs/axKit/apps-of-6/axAI.md`, "The AIs, and what each may use"; the
  download and the installer of llama.cpp are axNetwork's, and the page points there). The notice that /clear gives while
  background work runs comes for /compact and New session too, with Cancel first.
- **axWorkflow**: its encrypted databases of workflows, built once, on the protected store, each hidden or discoverable, with
  the five switches set for a whole database, those for the user's runs apart from those for an AI's (the maintainer, 2027-01-01; SPEC AX-11.25, AX-11.27); every command through
  axTerminal; the actions axList had; its sections; its MCP, and what the switches for axHelp and AI open, after axAI stands. Every kind of step is mapped to its
  permission.
- **axUtilities' first form**: helper functions, a value in and a value out. Release 6 has one, Calculate:
  plus, minus, times, divided, brackets and percent, and nothing more of axCalc's (the maintainer, 2027-01-01).

### axHelp (step 6) and the proofs (step 7)

- axHelp is built in this order and no further; its engine, which is pure code, may be written earlier. First the list
  of goals with their steps, and the exam's first hundred requests. Then the reference: what is asked about, the
  mending of words, the index, and the answers with their sources, pure code with the exam in its tests, and the
  window on it. Then the actions: the closed tools, and the lists to choose from. Then the ways to try again. Last the
  maintainer's ear on every new sentence. Its design is `local-help.md`.
- What it rests on is there by then: the list of goals, commands run by name, the form, and a setting changed by its
  name. Handing a request to axAI comes with axAI, after it.
- As it is built these change in the same step: its page, the lists of the apps in rules 8 and 11 of the root notes,
  `PRIVACY.md`, `SECURITY.md`, the rows of `ConnectionTable` and `FileTable`, and the Store's texts.
- Whether a model gets a part in axHelp is opened again only if the exam and the maintainer's use show a kind of
  request that matters and that rules cannot serve. It would stand behind the engine's last step, "none of the
  candidates fits", and change nothing before it.
- When the specification of a window's own axHelp is built is not decided (rule 4 of `apps-of-7.md`). Its key is Shift+F1
  (the maintainer, 2027-01-01).
- The security record finished: every rule tied to the code and the tests both ways. The rules a step touches are written
  into the record in that step; this is the rest. Then the Store's text and every document, read once.

### Moved out of 6 on 2026-12-25

His answers of 2026-12-25, on the pass he asked for over the scope of 6 ("do a pass at the planned activities to
figure out what things are not essential for 6 and push anything we can out of the 6 plan"). The join of axTemplate
and axPass, which stood here, is made in step 6; it does not need the KeePass format. Each point is of 7 now (Release 7.0 in the priorities list), and nothing of 6 waits on
any.

1. axKit's own handling of the KeePass format in place of KeePassXC's program, with its sizing (his words: "push
   keepass into the after 6 category of things to consider then").
2. The query language by which a proved axHelp alone would ask axVault for a password's value. The
   join does not need it: the user puts a password in with axVault's own key, never by the clipboard (the maintainer,
   2027-01-01). Not in release 6: no part for templates, workflows or help asks the vault for a password's value at
   the moment of use. For a workflow and for help the wish stands for after 6, each request an alert stronger than a
   grave one. A template never holds a secret of another entry, in release 6 or later (the maintainer, 2027-01-01).
3. A secret named in an MCP server's starting line, filled from the store: the same mechanism. A token in an
   environment variable serves until then.
4. The keys of Markdown editing as the keys of structure in every app. The table of keys leaves those keys
   unassigned.
5. axHelp parsing a plain question about a list. The window command is built.
6. axRead's extraction, the first work of 7 by his answer of that day.
7. The secure request (statement 74a), its design with it: a program's change of a kept command line in an ordinary
   app, which waits for his answer. In 6 such a change raises a grave alert that he answers on the spot; the secure
   request takes that seat in 7.0 (statement 48a). No program asks anything of a protected app, in 6 or after.
   (An inbox for a program's changes to a list stood here too. It is dropped,
   2026-12-31: such a change goes in at once, statement 73.)
8. axHelp's extras beyond the stages 0 to 5 of `local-help.md`: the request templates filled in a discussion, a rule
   tree he edits himself, and the recent
   activity of the apps as context.
9. Private workflows that run at sign-in: an administrator mode that trusts a script while it is unchanged (his
   words: "add axautomate on start for private workflows to the add or drop list later to revisit"). Without it,
   no stored workflow runs before the session's first unlock (statement 12).
10. An undo held in memory for every clearing inside a window (statement 71). Until it is built, each clearing
    keeps the permission it has today (statement 91).
11. The view of the answers that stand for a session, in axInbox, sorted for a screen reader. One
    command still ends every permission given for a session, and the Permissions form shows the grants that last.
12. Every app's setting of where its window starts, with axFile's Start in as the model. axFile keeps its own.
13. axWorkflow's analysis of a workflow under each role, its parts 2 to 4: the analysis for each role, the
    report of the consent dialogs and manual steps it would meet, and the live play. Part 1, every step kind
    mapped to its rows of the table of capabilities, stays in 6.
14. The timeline of how the guiding principles were sequenced and put into practice.
15. Cryptomator's vault as a shape of an encrypted database, sized beside the KeePass format (his answer of the
    night of 2026-12-25, after he asked for it to be weighed). In 6 an encrypted database is one sealed file of
    axKit's own (step 6).
16. The route of events to a program on this computer that he names (moved after 6 on 2026-12-25, settled anew on
    2026-12-31): "A route of events to another program, after 6", below.
17. Raising the events a screen reader says by itself today, for which the event bus of step 4 makes the places.
18. axKit's own voice: "axKit's own voice, after 6", below.

A major release is named for a mythical creature, and 6 is the Phoenix. The names given to its minor releases on
2026-12-19 are not kept, since 6 has no release between its steps. **7** gets a creature of its own, named when it is
planned; it starts with new apps, and localization follows when a language is asked for. Its apps, one a letter, are
`apps-of-7.md`.

### A route of events to another program, after 6

A route gives axKit's events to one program on this computer that the user named, called the engine here: the one
receiver outside axKit. It is either a copy beside the screen reader, which is given everything as with no route, or
the whole output, speech included. What is marked decided is the maintainer's, of 2026-12-24 to 2026-12-31. The rest
is the assistant's proposal, settled at the route's own sitting. No part of it is built in release 6.

#### What goes through it

- **Three places, one job each** (decided). axSettings holds the rules of which apps, kinds of event and fields leave,
  off at first; what is not named stays in. Each window applies them to its own events, in its own process. axNetwork
  alone opens the connection and filters nothing.
- **The engine is given the events themselves** (decided), as packets cleaned inside axKit, never what axKit's own
  speech queue joined, held, dropped or said. The handler is not told what the engine did, and neither waits for the
  other.
- A packet is JSON with a format number. It says what happened, never what to play or to say (decided). It carries the
  name of a sound as a fact, never its wave.
- A message is written by a JSON writer from the packet's fields, never by joining text, so that no value can forge a
  field or take one away.
- Nothing of a protected app leaves (decided). It is held three times: the bus marks its packets, no rule can name a
  protected app, and its windows hand nothing to axNetwork.
- An engine is never told the user's settings, what was given to the screen reader or why not, or anything of another
  route.
- A route never makes a sound or speaks in axKit and never silences a screen reader. From a test run it sends to the
  run's own stand-in alone.

#### The rules of what leaves

- An app is named in the rules by the user's hands alone, and apart from the permissions (decided): an app that is not
  named sends nothing, whatever its permissions. Its windows hand nothing to axNetwork, not even that they are open.
- A rule holds names alone, of apps, kinds, fields and steps of a path: no text, no condition, no loop, and nothing
  read from a file or a program. A name the schema does not have is refused.
- The user's rules come last and can only narrow. The bounds run first, so that no rule brings back what they keep in.
- Rules that cannot be read send nothing: the route is not turned on and says why, and a window that cannot read them
  hands nothing over.
- No past: nothing raised before the route was sending is ever sent, and what waits unsent is dropped the moment the
  route goes off or the rules stop naming the app.
- The form offers two starts and shows what each names: a copy beside the screen reader (kinds and sounds, no words),
  and the whole output.

#### The connection

- The engine listens, and axNetwork connects out to it over a WebSocket at 127.0.0.1, on the port the user names (decided). axKit opens
  no port, so that no web page and no program can reach axKit through it.
- axNetwork builds the address from the port alone: the host is always the literal 127.0.0.1; no name is looked up, no
  proxy used, no redirect followed, no cookie sent.
- The engine is known by a key the user carries to it once, by the program Windows reports at the other end, agreed to
  once, and by sealing every message (decided). At the first true proof axNetwork names that program and asks once,
  starting on No.
- The proof does not hold against a program that runs as the user, and the form of the routes says so in plain words.
- A window hands what leaves to axNetwork over the proved channel, sealed, so that no other program reads it or adds
  to it. axNetwork takes it from no window that has not proved itself.
- The engine may send its hello and nothing else (decided). Any other message ends the route, and nothing it sends is
  shown, said or acted on. A route carries no command, no answer, no setting and no request.
- axNetwork holds a message only until it is sent, and never keeps, shows or logs a word of one: its window and its
  log say that the route is open, and the kinds and their counts. It starts no route by itself.
- In every queue of a route words and the message that stops them go first, and words that interrupt drop the older
  words that still wait. A full queue drops its oldest message without words first, counts, and tells the engine how
  many. No key press ever waits for a queue.
- A dropped connection is tried again at the next event after a fixed wait. A route that the engine's own message
  ended is never tried again. These lengths and waits are fixed when the route is built, as rows of `NumberTable`, and
  are no settings.

#### Who turns it on and off

- Making, changing and removing a route, and turning it on or off, are the user's hands' alone, withheld from every
  outside door, a workflow too, and never done by anything the engine sends. When the route is built they join the
  acts of `PermissionTable` that no other asker reaches.
- A route that is off is turned on by the user's hands and by nothing else: not by an install, an update, a restart,
  or a file copied or restored.
- One command in every window turns every route off at once and says what it did. It has no key until the maintainer
  asks for one, and a window's title says that it sends (decided).
- A route is also turned off by its own switch in axSettings, by its entry in axNetwork's list of connections, and by
  the switch for the network. Off is at once: what waits unsent is dropped and the connection closes.
- How long a route stays on is a setting, whose default ends it as a session ends, when the computer is left
  (decided).
- Every change of a route is said in the window where it was made and written, with its time, in that app's own log.

#### How it is built and checked

- The order: the pure pieces with no socket; the hop through axNetwork to a stand-in engine, measured before anything
  is built on it; the connection and its proof, the rules and the form, and the command that turns every route off;
  then the maintainer's hearing with an engine as a copy beside the screen reader.
- The pure pieces (rules, message, queues, sealing) are tested from kept files: a rule that names anything unknown is
  refused; no rule brings back what the filter took out; no value forges a message; a sealed message opens only under
  its own connection's key, and a changed one does not open.
- With a route on as a copy, every window's script hears and records what it does with none: checked against the
  runner's own stand-in engine, and once with NVDA.
- The page for the builder of an engine is written by a script from the tables of the event bus, never by hand.
- When the route is built it joins the page of the outside calls, as axNetwork's, and `PRIVACY.md` says it in the same
  commit.

#### For its own sitting

- The bound on words, proposed, whatever a rule names. These never leave: the word said before a question; a secret or
  anything read from one; the words of a withheld notice, and words raised while one is open or while the window is on
  a place of axKit's own folders; the shorter words kept for the recent actions; and what Read never gives a program.
  Words that may be an AI's leave only with their mark.
- How the user hears those withheld words when the engine is the whole output.
- Whether a route that is the user's whole speech ends as the others do, when the computer is left. The sharper case:
  what gives a window the rules while what is encrypted is locked, since a restart would else be silent until the
  master password is typed.
- Where the on-state of a route is kept.
- When a changed rule holds: at once in every open window, proposed. What was handed over already is not called back.
- The detail of the proof: the key is never sent, and the engine says nothing before axKit has proved itself; the
  program at the other end is the file the user agreed to, running under their account; each connection has a key of
  its own, made from the route's key and a fresh number of each side, and a message that does not open ends the
  connection. It gets a second reader, as every matter of trust.
- A route that ends without the user's hands is a kind of event of its own, proposed: its sound plays once, not for
  each window or each try, and where something still speaks the window in front says why. The sound is the
  maintainer's by ear.
- What turning the voice off goes back to, and the command's name.

#### Asked of the engine's builder before it is built

- Which fields the engine needs, and what is missing to place or to shape a sound.
- Whether it plays its own sounds by kind or by name, or wants axKit's waves as files.
- The longest message it takes, since a whole reply of an AI can be several kilobytes of words in one message.
- How soon a message must arrive to be of use. The hop through axNetwork is measured against that.
- That it listens on 127.0.0.1 alone and shares the port with no program; says and plays nothing before the proof;
  refuses a connection that carries a browser's Origin; keeps the route's key under Windows' protection for the user's
  account; presents marked words as an AI's; passes over a field it does not know; and stops speaking at once when
  words that interrupt arrive.

### axKit's own voice, after 6

Decided by the maintainer on 2026-12-31: for the protected apps first and in time for every window. What is marked as
the assistant's is settled when it is designed.

- One command in the axKit menu of every window turns it on or off for all of axKit, and the choice is kept over
  restarts. axKit never looks whether a screen reader runs, and nothing switches by itself: not when the outside
  program stops, and not back to a screen reader.
- While the voice is on, a protected app is spoken by that voice alone, and NVDA is quiet in axKit's windows.
- A setting of its own, off at first, lets the protected apps give their text to no other program while the voice is
  on. With the voice off they are read by a screen reader as before, whatever that setting says. Where it is offered
  its limit is said in plain words: it stops AI assistants, automation tools and simple programs that read windows,
  not a program that runs as the user and records keys or reads memory; and a braille display gets nothing from those
  apps while it holds.
- The voice speaks axKit's own windows alone: Windows, every other program, and the pickers and dialogs of Windows
  that an axKit window opens still need a screen reader.
- It says what the arrows reach, which a window never does beside a screen reader.
- The switch for the network ends every route, and the voice goes on.
- It is an output of axKit's own handler, with the same queue, record and rules, and no third client. It comes from
  Windows, in axKit's own processes, with no package, no network and no language model. Two windows never speak at
  once (the assistant's). Which voice, and its speed, are the maintainer's by ear.
- One choice in axSettings says how axKit speaks: a screen reader; the user's speech program, with axKit's voice for
  the protected apps; or axKit's voice for all (the assistant's).
- Other screen readers are measured after NVDA. The ordinary apps keep the information of their controls always, so
  that braille, a magnifier and a screen reader still work when the voice is off or fails.
- The order of the work, the assistant's: the measurement of NVDA made quiet by its sleep mode, with a braille
  display, and back at once when the voice goes off; the voice with its choice and its command; the setting of the
  protected apps' text; the events a screen reader reads by itself, one group at a time, heard by the voice first;
  then the hearing with NVDA out.

### How a step closes, and how a release closes

**A step.** No release is made. The tests of what the step changed have passed on GitHub; the apps and pieces it changed
have had their pass with NVDA; every place open work can stand is swept into the list (`tools\open-work.ps1`); a step that
changed settings, secrets, trust or the network has had one reading for security and privacy of all it changed; and the
maintainer is told in a few lines what the step cost, what the procedure should change and where each item truly stands,
with one question: whether anything important should be done before the next step. Work of the next step that needs no
decision of the maintainer's does not wait for the answer.

**A release**, whenever the maintainer asks for one (`docs/axKit/process.json`, the moment of a release): one reading for
security and privacy of everything changed since the last release; the window scripts of every app and the pass with NVDA;
every place open work can stand swept into the list; and the same reflection with its one question. Each step done by hand
is recorded when it is done with `tools\release-steps.ps1 -Done`, and `release.ps1` refuses while one owed before it is not
recorded.

### The locks of phase 2, by the numbers that code and pages cite

Phase 2 is the old plan's name for "lock what exists". Its text is in git (commit 505bb657). A page, a script or a test that
says "phase 2, lock 3" or "phase 2, 11" means:

1. Every command is in the catalogue and can be run by its name, and the API is a contract, its lock in the window (`api.json`).
   1a. The security record's rules as data.
2. The window scripts say whole sentences: an expectation is cut short only before a part that changes with the computer,
   the day or the run.
3. Every check has been seen to fail: a planted fault for each, the whole run a step before each release.
   3a. The window checks are played from a snapshot of the commit.
4. The checks heard with NVDA in two named classes, workflows and refinements.
5. The host checks and the repairs of the window scripts.
6. The measurements, taken again after the work that changes them (`measurements.json`).
7. Every item names its component, one of 24 names.
8. The inventory of goals, tasks and controls (`inventory.md`).
9. One launch sequence for every app (`framework.md` FW-6.5).
10. The global hotkey that was gone after an update from the Microsoft Store. Its lasting answer is the background process
    (step 6).
11. The forms of a first start. The limits for merging them: no two forms merge where a yes allows different things, no form
    starts on yes, no agreement already given is asked again or taken as given for more, and the update notice starts on its
    other answer, so that one Enter never installs.

### The permissions, decided 2026-12-23 and reshaped 2026-12-24

What a program may do in a window, and through which door. The maintainer decided it in statements of his own: 31
on 2026-12-23, after the first draft had been read for security; more on 2026-12-24, in sittings that took the
five permissions of the first decision apart into independent permissions and seven roles; nineteen answers in
the security sitting of the same afternoon, after the whole design had been reviewed for security a second time;
and eight answers later that day, in the readings sitting, on the readings the editor of those nineteen had made
beyond his words. A number in brackets below is the number of his statement (S1 to S83), of his answer in the
security sitting (Q1 to Q19) or of his answer in the readings sitting (R1 to R8). Where a later one differs from an
earlier one, the later one stands: the answers Q1 to Q19 over the statements, and the answers R1 to R8 over both.
His decisions of 2026-12-25 stand over all of them. Each is written into the statement it changes, with its date,
and four statements are of that day whole: 48a (the kept command lines), 74a (the secure requests and the inbox's
window), 75 (the two kinds of app) and 79 (the protected store). His answers of that evening, on the analysis of
axPass's model, stand over the day's earlier ones: the database is the one unit of stored data, encrypted or
not, locked or unlocked, and nothing is signed. They are written into statements 12, 48a, 75, 76a and 79; 76a,
which was the consent between the protected apps, is now who reads an unlocked database. Since that evening
"a locked workflow" in every statement below means a workflow that rests in axWorkflow's encrypted database
(statement 12), and "locked" of a database means that nobody gets in. The maintainer's decisions of 2026-12-31, the
rules of `apps-of-7.md`, stand over every statement below. By rule 4 a workflow, locked or not, stays inside the
permissions of the windows it acts in, whoever started it; its lock saves only repeated questions about what they
already allow, and the axHelp app alone holds more than a window does. By rule 8 an AI needs both axAI's grant and
the window's permission, and the stricter wins.
Five of the nineteen he gave against the reviewer's recommendation, each with its implication heard; each says so
where it stands (statements 13, 17, 41, 68 and 75, or the section of the specification the statement points at).
The names below are the names he hears (S60, S77); the names in
code and documents follow them when the model is written. The table of capabilities is not yet sorted again and
still uses the working names of the first decision; for its reader: its Read is Read, its Control is Edit here, its
Automate is Move my focus, its fourth permission is split into Send to my apps and Run commands, its Admin is Change
settings, which no longer reaches a permission, and its switch for requests from outside is Ask. Nothing of it is
built ("What waits", at the end).
The bundle's specification, SPEC AX-11.16 to AX-11.29, is the one source of these decisions (2026-12-29). A
statement it carries in full stands here as its number, one line and the section that holds it, with the numbers
of his statements and answers it rests on; a statement it does not carry in full stays whole here (48a, 74a, 75,
76a, 78, 79 and 89). The numbers stay, since the table of trust and `TrustTests` cite them.

#### Who asks

1. What the permissions judge, and that his own keys and forms are never judged: SPEC AX-11.16 (S3, S35).
2. One actor at every outside door, a program, and no answer given beforehand: SPEC AX-11.16 (S1, Q4).
3. Against whom the design holds, and the pipe as the one way in: SPEC AX-11.16 (S2, S44).
4. Every request names its window, a window is a session, and what ends it: SPEC AX-11.16 (his answers of
   2026-12-23; Q3, which turns back S6; R7: "Yes, in the default").
5. The two askers, and the proved askers the handshake adds: SPEC AX-11.17 (S52, S65, S66, Q1; R4: "Unlocked
   acts in none").
6. An exception is named data, a proved asker's alone: SPEC AX-11.17 (S81; Q1: "proof earns them").
7. His hands are never limited by a permission: SPEC AX-11.17 (S35).
8. axHelp is a program, and its rows with the proof: SPEC AX-11.17 (S52, S65, S72, S81; Q4, Q14, Q19; R1; his
   decisions of 2026-12-25).
9. A workflow's run, and its rows with the proof and the lock: SPEC AX-11.27 and AX-11.17 (S19, S52, S65, S66;
   Q18, Q19; R4: "Unlocked acts in none", which turns back the editor's reading that a run he consented to, not
   locked, still acts there; R5: "Keep as written").
10. A program is judged by the permissions, and an asker is known by its door and its proof: SPEC AX-11.17 (S1,
    S4, S7).

    10a. The handshake: SPEC AX-11.17, "The handshake" (Q1; his answers of 2026-12-25 on its design).
11. A workflow's second consent: SPEC AX-11.27 (S19, S26, S82; "Yes, two confirmations", his answer of
    2026-12-23; Q4; R1; R4; his decision of 2026-12-25).
12. The lock: SPEC AX-11.27, "The lock" (Q4, Q18; S19, S20, S28; R4, which answers the editor's reading of Q18;
    his answers of 2026-12-25).
13. Only a locked workflow acts in a window he already has open: SPEC AX-11.27 (S21; Q17: "As decided,
    corrected", his choice against the recommendation; R4: "Unlocked acts in none").
14. Who starts a run, and no step reaches a protected app: his hands (in axWorkflow's window, in the search of workflows
    or at a row of axHelp's list; 2027-01-01), axHelp by name for a workflow offered to it, which counts as his own, and
    an AI through axWorkflow's MCP, one at a time, for one offered to AI; nothing else (the last two decided
    2026-12-31, not built): SPEC AX-11.27 and AX-11.25 (S28, S31, Q14).
15. The statement of a workflow takes the place of axWorkflow's rule of consent: SPEC AX-11.27 (S22).

#### The permissions

16. Seven permissions and no ladder among them: SPEC AX-11.18 (S67, S74, S75).
17. The boxes, and a box's named exclusion: SPEC AX-11.18 (S53, S75; Q6, his choice against the recommendation;
    R3: "Yes, as read", on the editor's reading of Q6 and Q7 together).
18. The Permissions form in three places, and the store that fails closed: SPEC AX-11.18 (S3, S25, S60).
19. Where a permission may be set follows its reach: SPEC AX-11.18 (Q7: "By reach"; S70, S78 and S79 turned back
    where they differ; R3).
20. A program never asks for a whole permission: SPEC AX-11.18 and AX-11.21 (S4, S11; his decision of
    2026-12-25).
21. Every command, tool, step and setting has its permission in the table of capabilities: SPEC AX-11.18 (S14).

*Ask.*

22. Ask, "Programs may ask", the door for every asker but his hands: SPEC AX-11.18, Ask (S25, S34, S35, R4).
23. While Ask is off every request is refused, but a proved asker's request that he turn it on: SPEC AX-11.18, Ask
    (S25, S27, S28; R1).
24. With Ask alone on, each request raises the alert: SPEC AX-11.18, Ask (S7, S25).
25. Every window starts with Ask off: SPEC AX-11.18, Ask (Q2: "Off at first", which turns back S30).
26. One bundle key turns Ask on and off: SPEC AX-11.18, Ask (S29; his answer of 2026-12-24).
27. No program and no proved asker turns Ask on or off: SPEC AX-11.18, Ask, and AX-11.25 (S31, Q4, Q14; R1).

*Read.*

28. Read, "Programs may read", and what is never read: SPEC AX-11.18, Read (S15, S65; his answer of 2026-12-25 on
    a setting's value).
29. With Read off, the window is on no list and a read raises the alert: SPEC AX-11.18, Read (S7, S40).
30. Read takes no confirmation: SPEC AX-11.18, Read (S73).

*Edit here.*

31. Edit here, "Programs may edit here": what it changes and what it covers: SPEC AX-11.18, Edit here (S44, S51,
    S60).
32. Its two ways out of the window, and its one box, Save without asking: SPEC AX-11.18, Edit here (S38, S39,
    S44, S47, S53). The box Copy without asking is gone: a program's text on the clipboard asks every time (the
    maintainer, 2026-12-31).
33. In an item window of an ordinary app a program's change goes in at once under Edit here, but for what he is on:
    statement 73 (the maintainer, 2026-12-31, which turns back S48, S49 and S69; SPEC AX-11.18, Edit here).
34. Edit here needs Read, and where it and its boxes may be set: SPEC AX-11.18, Edit here (Q6, Q7, R3).

*Move my focus.*

35. Move my focus, "Programs may move my focus": SPEC AX-11.18 (S9, S55; Q7).

*Send to my apps.*

36. Send to my apps, judged by the receiving window: SPEC AX-11.18 (S42; Q13: "Receiver's permissions", which turns
    back S57).
37. Box Write without asking: SPEC AX-11.18, Send to my apps (S79, Q6).
38. No program starts a protected app or hands it a file: SPEC AX-11.18, Send to my apps (SR-5; Q15: "Never, as
    today", which turns back S65's confirmation).
39. Where Send to my apps and its box may be set: SPEC AX-11.18 (Q6, Q7, R3).

*Run commands.*

40. Run commands, "Programs may run commands": SPEC AX-11.18 (S47, S71).
41. What Run commands asks, and the yes for every later send, a grave answer: SPEC AX-11.18, Run commands (S8,
    S32, S71; Q9: "Every later send", his choice against the recommendation; his decision of 2026-12-25).
42. Every start and every address asks, and the two things that do not: SPEC AX-11.18, Run commands (S9; Q8:
    "Every start asks", which turns back S71 for three of its unasked kinds).
43. Box Run without asking, full trust: SPEC AX-11.18, Run commands (S9, S47, S75, Q6).
44. Where Run commands and its box may be set: SPEC AX-11.18 (Q7, which turns back S70 and S78; R3 for the box).

*Change settings.*

45. Change settings, "Programs may change settings": SPEC AX-11.18 (S80; R8: the name heard by him and kept).

    45a. No program changes what programs may do, and a proved axHelp alone requests it of him: SPEC AX-11.21 (Q4,
    which turns back S36 and S65's confirmation; R1; R6: "Yes, closed list"; his decision of 2026-12-25).
46. No question offers a program a change of a permission: SPEC AX-11.18, Change settings (S11).
47. Not used: it said when a program's change of a permission was a lasting widening, which fell away with Q4
    (statement 45a).
48. What a change of a setting is, and Start with Windows: SPEC AX-11.18, Change settings (S65, S80; his answer
    of 2026-12-25, which refused the reading that it be the second confirmation; table of capabilities N-20,
    AE-8).

    48a. *The kept command lines* (his decision of 2026-12-25, decided and not built; asked: is every kept command
    line changed only by his hands or a secure request, nobody writing past, with axTerminal and axMCP both
    ordinary and a standing answer to every text a grave answer; answered: yes, one rule). A kept command line is
    anything stored that axKit will start again: a shell of axTerminal, a server of axAI (axMCP's today), an Open
    with program of axFile, the server program of a chat connection, a command of a workflow (an axList action that
    runs a program becomes one, the maintainer, 2026-12-31), and
    Start with Windows. It is one rule about an act, the same in a protected app and an ordinary one, and no
    third kind of app: axTerminal stays an ordinary app, and so does axMCP until it joins axAI, which is protected
    (his question of that day, whether either should
    be protected for its blast radius, answered by the analysis he asked for: protected answers secrecy, and
    their danger is what runs). A workflow's command has a narrower rule since 2026-12-31: no program changes a
    workflow that is there, an AI only hands in a draft (`apps-of-7.md`, axWorkflow). The rule has four parts.
    First, a kept command line is changed only by his hands
    or by a secure request that he answers (statement 74a), and nobody writes
    past his answer: not a proved axHelp and not a locked workflow. Second, its first start is his hands' alone, agreed for that exact line by its mark, as
    axTerminal's shells and axMCP's servers are agreed today (`docs/axTerminal/SPEC.md` AT-1.6b, SR-80). Third,
    that yes is kept in the protected store (statement 79) and no longer in a plain file, so that a program that
    writes a plain settings file gains a line that asks him, never one that runs. Where it rests and how a
    window learns of it, his answer of the evening of 2026-12-25 (the analysis of axPass's model, question 3):
    the yeses rest in one encrypted database, axSettings' since 2026-12-31. An ordinary window (axTerminal, axFile)
    never takes the master password: it asks axSettings, over the proved connection,
    whether this exact line is approved, and gets yes or no; that question is the one thing on the list of the
    handshake's fourth role, an axKit window (his answer of the night of 2026-12-25; statement 10a). While that
    database is unlocked, an approved line
    starts with no question. While it is locked, the window asks him for that one start, and never starts the
    line silently. Given up: silent starts of his own shells and servers before the session's first unlock.
    *In 6, a program's change of a kept command line raises a grave alert* (his answer of the night of
    2026-12-25 on the outcomes of a call, "Ask me each time", against the recommendation that it be refused as
    his hands' alone; decided, not built): he answers it on the spot, in the window, by the grave alert's
    gesture (statement 56a), and nothing is changed without that answer; the secure request (statement 74a)
    takes that seat in 7.0. Until step 4 brings the grave alert, the change stays his
    hands' alone (the assistant's reading of statement 90, his to change).
    Fourth, a line that a program proposed says so in its row for good (the analysis's proposal; his yes of
    the night of 2026-12-25). How a program's change of a kept command line is answered, by his yes of the same
    night to all four parts: it is read whole, with the asking program's full path; one at a time, never as a
    selection; by the grave alert's gesture; and the line says for good that a program proposed it. In 6 that
    is the grave alert above, and in 7.0 the secure request. What runs
    once (a text sent to a shell or an agent, a start, a tool's call) stays the alert of Run commands, the whole
    text shown, and its standing answer is a grave answer (statement 41). For the MCP servers this answers his words
    "it should be in an inbox": a program's add, change or removal of a server is a secure request,
    and the table of capabilities' question U-13 is closed by it. Start with Windows is in the class
    as the analysis lists it. A proved axHelp alone may request a change of it, a secure request that he answers
    himself, with the master password; axHelp does not change it alone (his yes of 2026-12-25). A locked workflow
    stood here beside it until 2026-12-31: a workflow requests no permission and no change of Start with Windows
    (rule 4 of `apps-of-7.md`). Two additions of the same analysis, decided by his yes of the night of 2026-12-25 and not built: the question before a
    server's start says where its definition came from, a folder's own file among them; and an agreement to
    start a server counts for one client alone, so that a model given that server asks again. A chat connection to a local model
    is not trusted (his words: "we are not treating that with any level of trust since it is running a model
    that cannot be trusted"): it runs no tools today (`docs/axChatLocal/SPEC.md` CH-6.3), and a server given to a
    model would be given by his hands, with its own agreement.
49. Change settings has no boxes, and where it may be set: SPEC AX-11.18 (S79, Q7).

*A program's question is his.*

50. No program answers what the program under a window asks him: SPEC AX-11.21 (SR-22, SR-103; Q5: "Never",
    which turns back S65: the permission Answer the program's questions is gone, and the permissions are seven).
51. Not used: it belonged to the permission Q5 took away.
52. Not used: it belonged to the permission Q5 took away.

#### Across every permission

*The alert.*

53. The alert, its answers and its start on a deny: SPEC AX-11.19 (S4, S5; R2).
54. What "Allow for this session" and "Deny for this session" cover: SPEC AX-11.19 (S7, SR-13).
55. An alert waits and never takes his first key. Enter twice, or Shift+Enter once, answers an ordinary one (the
    maintainer, 2027-01-01, in place of the one Enter of 2026-12-31), and a grave alert has its own gesture: SPEC AX-11.19
    (S7; his decision of 2026-12-24).
56. The command that ends every permission given for a session (its permissions, boxes and roles, those given for a
    limited time, and the answers of alerts), the alert's guards, and the outcomes of a call: SPEC
    AX-11.19 and AX-11.24 (S7; his answers of the night of 2026-12-25).

    56a. The grave alert: SPEC AX-11.20, "The grave alert" (Q10; R2; R6: "Yes, closed list"; his words of
    2026-12-25).

*The four confirmations.*

57. Four kinds of act confirm whatever is on, each a grave alert: SPEC AX-11.20 (S65, S68, S73, S75, Q10).
58. The first, a lasting widening of what programs may do: SPEC AX-11.20 (S65, Q4, Q18).
59. The second, a change of what will run later without him: SPEC AX-11.20 (S65).
60. The third, a delete that nothing brings back: SPEC AX-11.20 (S65, S73).
61. The fourth, ending a program the window did not start: SPEC AX-11.20 (S65).
62. Sending a report is no confirmation and no program's act: SPEC AX-11.20 and AX-11.21 (Q11: "No, your Send",
    which turns back S73's fifth confirmation).
63. A change of a setting asks each time: SPEC AX-11.20 (a change of a permission and the start of a protected
    app, which this statement named before, are no program's: statements 45a and 38).
64. Who is asked the confirmations, and when: SPEC AX-11.20 (S81, S82, Q18; R4, R5; his decision of 2026-12-25).

*What no program does.*

65. What no asker but his hands does, and his hands answer in two places: SPEC AX-11.21 (S65; SR-24, SR-27,
    SR-28; Q6; his answers of 2026-12-25 on the inbox's design).
66. No program reads a secret: SPEC AX-11.21 (S65).
67. No program ends one of axKit's own processes or the screen reader, and who closes a window opened at a
    request: SPEC AX-11.21 (S65; R4; R5: "Keep as written"; his answers of 2026-12-25).

*Only axKit's own files are guarded.*

68. Only axKit's own program files are guarded; the hooks and settings of git and of Claude Code are ordinary
    files: SPEC AX-11.22 (S65; Q12: "Ordinary files", asked again after the security review and kept, his choice
    against the recommendation).

*No side door.*

69. No side door to a permission, a setting of axKit's or what Windows starts: SPEC AX-11.22 (S47, S73).

*Program state, clearing, composing.*

70. Program state that a program's call causes is not written: SPEC AX-11.23 (S50).
71. Clearing is Edit here, with its undo: SPEC AX-11.23 (S51, S73).
72. No program composes where his Enter has a large consequence: SPEC AX-11.23 (S10, S54).

*The inboxes.*

73. A program's change to a list goes in at once under the window's permission, said, logged and taken back by
    Ctrl+Z; what he is on changes only by the window's own commands (the maintainer, 2026-12-31, "At once";
    `apps-of-7.md` rule 6; SPEC AX-11.24, "What is open is held"). The inbox that would have held such changes is
    dropped (it turns back S48 and S49).
74. Who writes past that inbox fell away with it (S52, S69, S72, Q19, R4). Every asker's change comes through the
    window that holds the thing, a proved axHelp's and a locked workflow's too.

    74a. *The secure requests, and the inbox's window* (his words and answers of 2026-12-25, as the canon left them on
    2026-12-31; decided and not
    built). A secure request is a program's change of a kept command line in an ordinary app (statement 48a), which waits
    until he reads it and accepts or refuses. No program asks anything of a protected app, so none waits there (rule 11
    of `apps-of-7.md`); only his hands change a database, in its own app's window (statement 76a).
    Nobody writes past a kept command line, not a proved axHelp and not a locked workflow's run. Its name is his to give:
    it was "the proposals" in his answers on the inbox's design, and it is written "secure request" here.
    The inbox's window is axInbox's (the maintainer, 2026-12-31). Its first form
    lists every request of a program that waits
    for him in any axKit window. His answers on its design: a program's own question is listed and answered
    there; a grave alert is answered there, to allow and to deny, by the same special gesture as in its window;
    the inbox carries his answer as a third proved role of the handshake, all at once (statements 10a and 65);
    it lists the answers that stand for a session, each of which he can end (that view moved out of 6 on the
    evening of that day, "Moved out of 6 on 2026-12-25", above; one command still ends every permission
    given for a session); and of a secure request it says only
    that one waits, from whom and in which app, never its content, and Enter there opens that app's window.
    axInbox is a protected app (statement 75): closed to every program and left out of pictures of the
    screen. The gate's side is built in step 5, the window
    in step 6 after the run key (his answer to the review of the architecture). A command that fits no app is in the
    table `bundle`. Each request still shows in its own window as statements 53 to 56a say, and
    a window never depends on the inbox. The secure request moved
    out of 6, its design with it ("Moved out of 6 on 2026-12-25", above), so in 6 axInbox has none to list.

*The protected apps.*

75. *Two kinds of app* (his ask of 2026-12-25: "so that i can just know there are two types of apps and what the
    differences are"; decided by his answers of that day on the analysis he asked for, and not built). One fact
    sorts an app: whether what it holds is a secret. A protected app holds secrets, and its window is always
    closed to programs; an ordinary app does not, though he may encrypt a database of it (below).
    The one list of the protected apps, each with its state, is the table of trust (`docs/axKit/trust.json`, its
    page `trust.md`), which `TrustTests` holds this statement, SPEC AX-11.25 and the code to; no other document
    keeps a list of its own. The protected apps (rule 11 of `apps-of-7.md`, the maintainer, 2026-12-31): axAI,
    axClipboard, axHelp, axInbox, axNetwork (2027-01-01), axSettings, axVault (axPass today, and the templates of axTemplate once it joins)
    and axWorkflow. axPass and axClipboard are built as the sensitive apps of
    today. (axHome, protected by an answer of 2026-12-25, is gone: axInbox and axSettings hold what it held.) An app
    is protected exactly when its
    data class is secret, one fact (his answer of the night of 2026-12-25 on the table of trust's columns), and a
    test holds the two as one set, with one exception: axChatLocal, whose class is secret, stays closed as a sensitive
    app until it joins axAI (the assistant's, 2026-12-31, his to change). Every other app is ordinary, and these are named here because a decision made them so.
    axTemplate is ordinary until it joins axVault in step 6, and its templates stay plain files until then
    (his answer, "Ordinary until the merge", given twice on 2026-12-25 against the recommendation). axTerminal is
    ordinary, and axMCP until it joins axAI: what is dangerous in them is what runs, which the kept command line rule
    answers for both
    kinds of app alike (statement 48a). axList is ordinary. axChatCloud is ordinary until it joins axAI. axChatLocal
    stays closed to programs, as the code has it today, until it joins: the step that was to open it (his
    answer of 2026-12-24, "Like axChatCloud", S59, S61, Q16) is dropped, since the maintainer's answer of 2026-12-31,
    "Closed for good", would close it again at the join. What Claude Code keeps in files of its own is not
    axKit's to seal, and axAI says so.
    "Protected" names the kind of app and nothing else: no item, no folder and no database is called protected,
    private or secret, and the three states of an item that stood in the day's earlier writing (plain, locked,
    private) are dropped (his answers of the evening of 2026-12-25; statement 79).
    What is true of a protected app, each a fact of the kind and no setting: its window is always closed to
    programs (statement 76); what it keeps rests in encrypted databases of the protected store, axClipboard alone
    keeping nothing on the drive (statement 79); it starts and works without the password, which is asked only
    after his own key, in the app he is in (statement 76a); an unlocked database is read by his
    hands in its own window, and by axHelp after his password typed in axHelp
    (statement 76a); it is
    changed by his hands in its own window and by nothing else, and a file changed from outside fails its seal
    and is refused; no program's request reaches it, but by the few ways rule 11 of `apps-of-7.md` names; axKit Tools never
    see it (statement 76); and
    its logs name the command and the kind of target, never a text, a title or a value, and no report is drafted
    in it (statement 77). Its window is left out of pictures of the screen: one rule for the kind, every
    protected app's window, axHelp's and axWorkflow's included (his yes of 2026-12-25).
    What is true of an ordinary app: its content is one file, a zip that any zip program opens, or a shared format,
    Markdown and JSON among them, that stays the file it is, but for a database
    he encrypts; a plain file is read by his hands and by a program he gave Read in that window, and changed by
    his hands, any editor,
    and a program under the permissions, while no window holds it; while one does, through that window alone (rule 6
    of `apps-of-7.md`); a program's change to a list goes in at once
    (statement 73); its window shows in pictures; axKit Tools see it under the seven permissions, Ask off
    until he turns it on; and its logs name files and programs by kind and length, the full names under the
    detailed log. An ordinary app may keep encrypted databases too (his answer of the evening of 2026-12-25 to
    the analysis of axPass's model, question 4, after his words on axList of that day: "can we have a split of
    encrypted lists and decrypted lists ... the full api and just the data access is locked for encrypted
    lists"): axList's sealed lists first. Programs have the full API on the plain ones. An encrypted
    one is invisible to programs: no name, no count, not that one exists. While one is unlocked and open in a
    window, that window is closed to programs whole, never filtered, and it opens again when the database is
    closed or locked. His word for that state, of the night of 2026-12-25: the window is in use, not
    "protected", which names the kind of app, and not "open" or "closed", which were recommended. He hears it
    at the unlock: "Bank unlocked. Window in use: programs are refused until you lock it." Programs are not
    told: a window in use gives a program exactly the refusal of Ask off, with no reason, and the record of
    spoken lines that programs can read keeps none of it. The code holds one status value, and the words come
    from a table, localized later. It is built in step 6. That makes no third kind: a protected app's window is always
    closed to programs, and an ordinary app's is open under the permissions and closed whole while an
    encrypted database is unlocked in it.
    Of his three answers of that morning on axTemplate's analysis, one stands by his own yes, given again after
    "Ordinary until the merge": Insert template leaves the other apps' menus (decided, not built; the
    command stays in axTemplate's own windows). The other two were given for a protected axTemplate, and by
    his yes of 2026-12-25 they take effect only when it joins axVault: its windows left out of pictures, and the reading
    D30 retired. Until then a program's change of a template needs what D30 names (Edit here and Run commands). Proposed, never decided, and moved
    after 6 by his answer of the evening of 2026-12-25 on the scope of 6: a query language of axVault by which
    a proved axHelp alone asks for a password's value only at the moment needed, each request an alert stronger than a grave one, Shift
    and three Enters with its own sound; it is a design to analyse, which he may take back (his words: "it needs
    to be handled with extreme care"), nothing is built on it, and the join of axTemplate and axPass does not
    need it. The proved askers, the secure channel and the
    acts kept for proved askers stand in the same table of trust.
76. A protected app's window answers no program: SPEC AX-11.25 (S73; Q14: "never is what i am thinking", which
    turns back S16, S31 and S72; his yes of the night of 2026-12-25).

    76a. *Who reads an unlocked database, and when the password is asked* (his answers of the evening of
    2026-12-25 to the analysis of axPass's model, question 2: "yes as written"; decided and not built). It takes
    the place of the consent between the protected apps that stood here (Q14 of 2026-12-24), whose aim it keeps
    in his words of that day: "i do want axhelp to be able to access this info with sufficient proof and
    verification to know that it is the program it says it is". While an encrypted database is unlocked, one
    program of axKit may read it and no other: axHelp, only after his master password is
    typed in axHelp itself, and for as long as the unlock's type says (below; "for that session" stood
    here). axWorkflow was the second reader until 2026-12-31, when the maintainer answered "No, stop and ask me": a
    step that needs a secret value stops, and the user puts it in with axVault's own key. What this statement says
    of axWorkflow below is its unlock of its own file of workflows, and nothing else. The password typed there is the consent: no consent is
    kept for a pair of apps, and the consent per pair, with its design that was owed, is dropped. In the record
    of a call that consent is a kind of its own, named for the password, and not the consent of a session, so
    that the log tells the two apart (his answer of the night of 2026-12-25 on the origin of a call, against
    the recommendation). axHelp opens the sealed file itself, read-only, with the password typed in
    axHelp, and needs no other window for it (his answer of the same night). It reads and
    does not change: only his own hands change a database, in its own app's window, while it is unlocked. Nothing
    else reaches it, ever: no tool of axKit Tools, no other app of axKit and no outside program. A field of the
    type password stays hidden from axHelp's text; that is the field's type inside the database, built already
    (`docs/axKit/apps-of-6/axVault.md`, "Passwords"), and no mark he sets.
    The password is asked on demand: only after his own key, in the app he is in, at the moment he opens
    something encrypted, and never at an app's start, so every app starts and works without it. No program's
    request brings the question up: a password question that arrives by itself is not axKit's. *Every unlock has a type* (his words of the night of 2026-12-25, decided and not built: "these should be
    asked of the user or decided by axhelp or axworkflow. if the user does it they should choose the type of
    unlock and then enter their password", and then: "add the timed option as well. i guess just give a few
    discrete options"). The types are three: for this operation, which serves axWorkflow, axHelp and the
    insert and replace keys; for the session, which lasts until that app closes, his Lock command, or the
    moment Windows locks or sleeps, the user is switched or a remote session ends (the maintainer, 2026-12-31); and one of a few timed choices. One form asks: the password first, then the type (`pieces.md`,
    "Unlocking"). A request of
    axHelp's or axWorkflow's names the type it asks for, and his password grants it (the assistant's reading,
    his to change: such a request is raised in that program's own window, after his own key there, so that no
    password question arrives by itself). The timed choices are a setting of axKit and of each app; defaults
    for each level of asker are his idea for later. There is no hidden idle clock: a timed unlock is a choice
    he makes (a KeePass database, after 6, keeps its ten minutes). The key stays in that program's memory for as long
    as the unlock's type says. It takes the place of what the analysis proposed, an unlock for the session
    alone with no "allow once"; his thought of that morning named both answers.
    What this is, in the threat model's terms: "only axHelp reads" is a rule of axKit's code and
    the handshake (statement 10a), not cryptography. It holds against an agent that works through file tools and
    axKit Tools, and not against code running as him. Until axHelp is local it is Claude Code, a program, and
    reads nothing encrypted. It reads no KeePass database until axKit handles that format itself,
    after 6. axClipboard keeps no database, so nothing of it is read (the assistant's reading of "equal
    boundaries" in his words of 2026-12-24, his to refuse).
77. What MC-4.6 holds for a sensitive app holds for a protected app: SPEC AX-11.25 (Q16; S56, S72, S73).
78. His thought on a form that carries a warning and a checkbox (a workflow's consent, the box Run without asking,
    the role Delegate), to be weighed when the inventory of forms says which questions are of this kind: a
    startling sound at its arrival, and its button says what is missing ("you must check the box above to
    proceed"); he does not like the added steps and sees no other way yet.
79. *The protected store* (S18, S62; his words and answers of 2026-12-25, decided and not built; his words: "these
    should be stored in a protected store like keepassxc does and only decrypt them when they are approved. unify
    the protected apps into a single framework that keeps their data protected so that nothing else can edit
    them ... i do not want a program to try to edit my workflows"). What a protected app keeps rests in one
    protected store, the same framework for every protected app that keeps something; axClipboard keeps no history on
    the drive, sealed or not (axClipboard CP-D5 stands). His answers on it. It is built at the start of step 6, with its unlock,
    before every app that rests on it. Its format is axKit's own sealed format, not the KeePass
    format (which takes back his earlier wish that the stores be in the KeePass format; the export keeps him from
    being locked in): one sealed file for each database, so that a locked store tells no names and no count, but for
    the titles of a database he made discoverable (2027-01-01; SPEC AX-11.25); inside,
    the items are today's JSON item format; and an export to plain JSON, by his hands alone, into a folder he
    picks. There is one master password for all of axKit, axPass's own, which the store itself checks; a KeePass
    database, after 6, keeps its own password.
    *Its shape, place and list* (his answers of the night of 2026-12-25, at the sitting on the store; decided,
    not built; in full under "The sittings before layer a, held 2026-12-25", below). A database is one
    file, plain or sealed (his yes of 2026-12-31; SPEC AX-11.25). Cryptomator's vault, which he asked to have
    weighed, is sized after 6 beside KeePass. One of axVault is plain only while it holds templates alone (his answer of
    2027-01-01). A New database opens a form that asks its place every time; a
    database anywhere is in the app's list by its place, and one that is not found is said as missing and
    never removed by itself. A window with an unlocked encrypted database is in use (statement 75).
    *The database is the one unit* (his answers of the evening of 2026-12-25 to the analysis of axPass's model,
    which he asked for after refusing three states: "a database can be encrypted or not ... my simple mind is
    thinking we just lock or unlock the database"; question 1, yes). A database is one file of items. It is
    encrypted or it is not, and an encrypted one is locked or unlocked. Nothing else has a state: no
    item, and no third state between; finer control is another database, and moving an item into one is one
    command. A database that is not encrypted is a plain file, which any program with file tools reads, and
    changes while no window holds it: "only his hands" is true of an encrypted database alone. Locked, nothing reads it, no program and
    no app of axKit. Unlocked, it is read by his hands, and by axHelp as statement 76a says, and
    changed by his hands alone. This is so in axPass and in every app that keeps a database, an ordinary app
    among them (statement 75). The words plain, locked and private as three states of an item, and "public",
    "secret" and a mark on an item or an operation, name nothing; a field of the type password inside a
    database stays (`docs/axKit/apps-of-6/axVault.md`, "Passwords"). What the model gives up, said by the analysis and accepted
    with it: a thing every program may read and none may change (for Claude Code to read a stored workflow he
    exports a copy), anything checked while locked, and a key held only briefly.
    A workflow kept as a plain file never runs, his own included: it comes into axWorkflow as a draft (the maintainer,
    2027-01-01; the plain file that ran unlocked stood here). Only a workflow that rests in axWorkflow's encrypted
    database runs, and no lock is signed (statement 12); what he signs is the risk of one workflow's steps (SPEC
    AX-11.27). The yes of a kept
    command line is kept in an encrypted database of axSettings, which an ordinary window asks over the
    proved connection (statement 48a), and by his answer of the same day so is every agreement and
    every permission grant, a plain setting staying in the settings store, so that
    the Permissions form is built after the store (while that database is locked a kept command line asks
    him for that one start, and a lasting
    grant counts as not given, so the window asks or refuses); and so are his workflows and their consents, and by his
    answer to the data audit of the days before a chat's kept conversations and what axHelp keeps, each when its
    own step reaches it. In step 6: the join of axTemplate and
    axPass into axVault, whose templates stay plain files until then. After 6: axKit's own handling of the KeePass format, which
    takes the place of KeePassXC's program and is aimed at compatibility with KeePassium Pro on a phone (his word
    of 2026-12-24), in stages (his answer of 2026-12-25: "push keepass into the after 6 category of things to
    consider then"). Designed before it is built, for his review, and read a
    second time in full: the key never crosses a pipe, a window message or the hand-over and is never written
    unwrapped; what seals a file, from what .NET gives with no package; which process holds the key; what a file
    deleted or put back from an older copy is said as; and what the store defends against, said in the threat
    model's terms: the drive, a backup, a sync and any program that reads or writes files while the store is
    locked, not code running as him that reads axKit's memory while it is unlocked. Answered on the evening of
    2026-12-25, where "under analysis" stood here: the moment the master password is asked is his own key, in
    the app he is in, and never an app's start (statement 76a; his thought of that morning, "like windows run as
    administrator", kept); how fine the control is, is the database and nothing finer (above); and each program
    that opens an encrypted database asks for itself, since the key crosses no pipe, so that on a day he uses
    nothing encrypted he is asked nothing. What locks a database again is the type of its unlock, which he chooses
    (statement 76a; "A store locks when axPass locks" stood here before). The names of a database's commands
    and the word for a window in use he gave at the store's sitting ("The sittings before layer a, held
    2026-12-25", below); the words of a database's row and of its password prompt stay for his ear. This statement takes back the rule of 2026-12-02 that axKit does not encrypt its own data
    (`road-to-6.md`, section 4, decision 8).

*The caution of rule 11.*

80. The caution of root rule 11, and every act said as a program's: SPEC AX-11.26 (S65, S68).

*The tools that name no window.*

81. The tools of axKit Tools that name no window: SPEC AX-11.28 (S28, S64, Q7, Q8, Q11).

*Spoken steps.*

82. A workflow's spoken steps, and the speech of a window of his: SPEC AX-11.27 (S63, S83, Q17; R4).

#### The roles

83. A role, a named set of permissions and boxes given in one step: SPEC AX-11.28 (S67, S74, S76).
84. The seven roles, from Requester to Delegate: SPEC AX-11.28 (S76, S77; Q6, which moved Write without asking up
    to Operator and Run without asking up to Delegate; Q5 and Q4, which took away what Delegate held beyond these).
85. What he hears names the role: SPEC AX-11.28 (S77).
86. Where a role may be given, and what still holds in every role: SPEC AX-11.28 (S75; Q7, which turns back S78).
87. How the form shows the roles, a proposal to be heard at the walk of that form: SPEC AX-11.28 (S67, S68).
88. A protected app has no Permissions form and no role: SPEC AX-11.25 (Q14, which turns back S72).

#### What waits

89. Nothing of it is built. It is written into the bundle's specification, the security record and the table of
    capabilities first, and read a second time in full, since it is trust.
90. The order of the build, and nothing weaker than today between the layers: SPEC AX-11.29 (R4; his answers of
    2026-12-25).
91. What is built before the gate ships, the conditions on rows, and the layer in which each rule enters the
    security record: SPEC AX-11.29 (S73).

Still open, and what each waits for from him:

- On the alerts, nothing: the maintainer answered it on 2026-12-31 (SPEC AX-11.18 to AX-11.20, AX-11.27), and on
  2027-01-01 the two Enters that take the place of security rule SR-38's hold ("The component library", above). Alt+Shift+F1 ends every permission given for a
  session, in every axKit window at once, and F12 goes to a request that waits. The assistant settled the last point, theirs to change: a grave alert that offers two allows starts on allow
  once, the smaller, and an act that a rule asks each time offers no allow for this session.
- His hand, on the bench (step 4): whether the grave alert's gesture (Shift held and two
  Enters, or four Enters) is right in the hand. The mark of the charge for the eye waits for later.
- His answer, before the Permissions form is built (step 6): what his answer of 2026-12-31 on a session's end leaves open, listed in SPEC
  AX-11.29. What an app only remembers is no setting (SPEC AX-5.13; the assistant's, theirs to change). The title, the values that end a session, the limited time, the start with everything closed and
  the words of the first start's question he answered that day (SPEC AX-9.6, AX-11.16, AX-11.18).
- His ear, at the walk of the Permissions form: the words under each box that say its implications.
- His review of two designs that are the assistant's to write first, none built before it (the handshake's
  protocol he reviewed and decided on 2026-12-25: statement 10a): how a proved axHelp, and no other asker, asks for a
  change of a permission and requests that he turn Ask on (statements 23 and 45a; that it may make the second request he
  answered on 2027-01-01, and its row stands: SPEC AX-11.18); and the
  protected store and its unlock (statements 76a and 79), before step 6 builds it. Two designs left what is
  owed on the evening of 2026-12-25: the signed lock of a workflow, since nothing is signed (statement 12), and
  the consent between axPass, axClipboard and axHelp, since the password typed in axHelp is that consent (statement
  76a). A workflow may go into axWorkflow's database before its first run (his yes of 2026-12-30). A point for the
  request's design: it says whether a lasting widening a proved axHelp
  requests is one grave alert, the first confirmation (the proposal), or that confirmation and a request's alert
  beside it. Two more points, from his answers of 2026-12-25, both answered later that day: the password that
  guards a proved axHelp's request to change Start with Windows (N-20, AE-8) is the one
  master password of all of axKit, axPass's own (statement 79), and the change is a secure request he answers
  himself with it (statement 48a), so what is left to design is the secure request;
  and a window opened at a request is closed by the closing token its proved opener was given, no identity
  claimed for any other program (statement 67, D31).
- His ear, with the design of the protected store: the words of a database's row and of its password prompt
  (statement 76a). The timed choices an unlock offers he has answered: 5, 15 and 60 minutes. What ends an unlock's session and whether "allow once"
  stands beside "for the session" stood here: he answered both on the night of 2026-12-25, every unlock has a
  type, and at the store's sitting of that night he gave the word for a window with an unlocked database, in
  use, and the names of the database commands ("The sittings before layer a, held 2026-12-25").
- His word on each named exclusion of a box (statement 17), as the table of capabilities is sorted again and names
  them.
- The route by which a program fills a secret field where nothing is lost, and any further row of exceptions for
  axHelp or a workflow, each at his word.
- The design of the secure request, a program's change of a kept command line (statement 74a), which moved out of 6 on
  2026-12-25 and waits for 7.
- The route's own sitting, after 6: "A route of events to another program, after 6", above, lists what it settles.
- Owed with the encrypted file of workflows, for his review first: what of a workflow's scripts, data files and lists
  rests in its database, since the seal proves only what is inside; and what stands for a step that names a folder or
  a list read at the run.

### The API's reach, his answers of 2026-12-25

The proposal of one API of commands under every door ("The locks of phase 2", 1, and "The doors", above;
the item "one API of commands under every door") put eight decisions to him on 2026-12-23. The first, whether a
program may move his caret, his row or his focus, he answered that day, and it became the permission Move my focus
(the permissions, statements 31 and 35). The others he answered on 2026-12-25, with a word on the Options menu.
None is built; each is built with the step that holds its part, and the API's contract keeps them in
`app-kit.md` AK-2.7.

- **How far down it goes** (his word of 2026-12-23): to the smallest thing a key does, a text into the field, the next
  region, reading a unit. Data can be asked directly, such as how many items a list has.
- **Question 2, an answer given beforehand to a command's own question** (the confirmation a Delete asks, a name
  a command asks for). Only the axHelp app, proved, and a workflow he signed, a locked workflow of axWorkflow, may give
  one (a window's own axHelp may not, since it follows that window's permissions, and a workflow only for a command
  the window allows it: rule 4 of `apps-of-7.md`), and only over the trusted path: the handshake of statement 10a, and for a workflow its lock as well
  (statement 12). No plain script does, and no AI (his words: "axhelp and axautomate with signed workflow only.
  and this is that same trusted path policy that needs to get hardened and then we start enforcing this path for
  anything like this"). The trusted path is the one policy for every exception of this kind: it is hardened
  first, and then every such exception goes by it and by no second way. It turns back the proposal, by which a
  script of his own would have answered beforehand. Since his answers of that evening nothing is signed: the
  workflow he meant is a locked one, which rests in axWorkflow's encrypted database (statement 12). The assistant's reading, his to refuse: this concerns the
  question a command itself raises, and what arrives by itself (an alert, a grave alert and so each
  confirmation, a consent, a program's question) stays as statements 50, 57 to 65 say. A question of the kind secret is
  answered beforehand by nobody (his answer of 2026-12-31, which takes back that of the night of 2026-12-25 for a
  stored workflow): a step that needs a secret stops, and he puts it in with axVault's own key.
- **Question 3, a workflow acting in the windows he has open.** Settled by his answers of the security and the
  readings sittings of 2026-12-24 (statement 13; R4: "Unlocked acts in none"): a locked workflow acts in his
  windows, a workflow that is not locked in none.
- **Question 4, reading a setting.** A program may read a setting's value by the setting's name, the settings of
  consent and of access excepted, which no program reads; changing a setting stays withheld from every program
  (statement 28; until the settings store, statement 45). Which settings are of consent and of access is to be
  named row by row in the table of capabilities, when it is sorted again.
- **Question 5, three commands closed only by the menu they stand in.** Say the status opens to programs under Read.
  Filter and Clear the filter count as Move my focus (statement 35), by his later word of the same day. With the same
  answer he gave the commands their governing principle, commands first and the menus inherit (above).
- **Question 6, a count and a sum.** No functions now ("functions eventually, not until things are mature enough
  ... not a priority"): the count and the sum he had asked for are not built either, and the query language
  stays without functions. What he asked for in their place is a line under "Far future, not to build yet",
  "Functions bundled from what is built".
- **Question 7, whose command a sentence typed to local help is.** Finer than the two kinds proposed (his own
  when fixed rules resolved it, an AI's when a model chose it): every command local help produces is tagged with
  what produced it, the path, and with the consent it carries (his words: "go even more granular with the tagging
  and consent indication of what happened to produce the command and we will handle them with a router for each
  path"); his event answers of the same day made each path a row of the one router's table (`events.md` EV-12.18),
  with the steps and consents of EV-11.11 (`local-help.md` LH-6.3).
- **Question 8, an app's stored data read with no window of that app open.** Settled by his answer to the data
  audit's eighth question, of the same day: only through a window, which is the unit at which a boundary is
  enforced.
- **The Options menu** stays closed to programs, whole, until the settings store (step 5).

### The decisions of 2026-12-25

What the maintainer decided that day beside the permissions' statements above, each decided and not built. Where
an older line of this page or of a specification says otherwise, these stand. What is marked as the assistant's
plan or reading is his to change.

- **Two kinds of app, one protected store, one rule for the kept command lines, the secure requests.** The permissions,
  statements 75, 79, 48a and 74a; the one list of the protected apps is the table of trust
  (`docs/axKit/trust.json`). One thing of the store from his later answers of the day: agreements and
  permission grants rest in it, so the Permissions form is built after it (decided,
  not built; step 6, above).
- **The database is the one unit of stored data** (his answers of the evening, on the analysis of axPass's model
  that he asked for; they stand over the day's earlier writing; statements 12, 48a, 75, 76a and 79; the table
  of trust, "Stored data"). In short:
  1. A database is encrypted or not; an encrypted one is locked or unlocked. No folder, no item and no third
     state: finer control is another database. The three states of an item (plain, locked, private) are
     dropped, and "protected" names the kind of app only. A password field type inside a database stays.
  2. While an encrypted database is unlocked, axHelp and axWorkflow may read it, each only after his password
     typed in that program, for that session (since that night: for as long as the unlock's type says, the
     bullet below; since 2026-12-31 axHelp alone, statement 76a). Only his hands change it, in its own app's window. Nothing else
     reaches it, ever. A password field stays hidden from axHelp's text. The password is asked only after his
     own key in the app he is in, never at an app's start.
  3. Stored workflows rest in axWorkflow's encrypted database and run unasked after one unlock a session (since
     that night: for as long as the unlock's type says, statement 12). The
     signed lock and its public key are dropped. A workflow kept as a plain file never runs, and comes in as a draft (the
     maintainer, 2027-01-01). The yes of each
     kept command line rests in an encrypted database of axSettings, which an ordinary window asks
     over the proved connection: unlocked, the line starts with no question; locked, the window asks him for
     that one start.
  4. An ordinary app may keep encrypted databases too, axList's sealed lists first.
     Programs have the full API on the plain ones; an encrypted one is invisible to them; a window with one
     unlocked in it is closed to programs whole. Built in step 6. Two kinds of app stay.
  5. Dropped: the consent per pair of protected apps, per-item marks, the middle state. Moved after 6: the query
     language of axVault.
  Kept by the analysis and not asked as questions, so the assistant's reading until his ear settles them: axVault
  is an app of its own on the item window, and no part of axFile, where an encrypted database is one file
  and Enter on it opens axVault; and the words he hears.
- **The scope of 6** (his answers of the evening on the pass he asked for): one list of what left 6 for 7, "Moved
  out of 6 on 2026-12-25", above.
- **Four questions that stood under "Still open", each answered yes**: every protected app's window is left out
  of pictures of the screen, axHelp's and axWorkflow's included (statement 75); axTemplate's windows out of
  pictures and the retiring of the reading D30 take effect only when it joins axVault (statement 75); a
  change of Start with Windows by a proved axHelp is a secure request he answers himself
  with the master password (a locked workflow stood beside it until 2026-12-31; statement 48a); and the root notes: rule 11 and SPEC AX-11.12 carry the caution's
  sentence and the grave alert's start on allow since that day (statements 80 and 56a).
- **Insert template leaves the other apps' menus** (his yes, though axTemplate stays ordinary until
  the merge; "The command rows, the menus and the keys", above).
- **One chat app, axAI** (his words: "having a unified chat framework would be much better than trying to manage two
  similar apps"; merged in step 6; its name and its MCP forms since 2026-12-30 and 2026-12-31, `apps-of-7.md`).
  axChatLocal and axChatCloud become one app. Claude Code is one kind of connection beside a local server. axAI is
  connected as a whole: it promises of no conversation that it stays on this computer, and each says which AI gets
  the words (rule 3). A conversation
  never moves from one AI to another: going to another starts an empty
  conversation. The two backends are two pure
  projects that never reference each other, held by the layout's test, so that the compiler keeps what the two
  apps keep apart today; the local backend alone holds an HTTP client, and root rule 8 keeps its count and its
  terms until the join. Each table is written once, for axAI (step 2), with no
  former verb kept, and its window is built once (step 6). No merge by patch before that. It takes back "Two apps, two pathways" (`road-to-6.md`, section 4, decision 2 of
  the afternoon). Neither kind of connection is trusted (statement
  48a). The code of today is two apps, and their specifications say so.
- **axRead becomes a text extraction tool** (his decision; the rename from axPreview is done since 2026-12-30):
  what a file holds, given as
  structured Markdown. Pulling text from a PDF is part of it, which changes "Not planned: a PDF reader" under
  "Later apps". The extraction is not of 6: it is the first work of 7, drawn once on the finished read-only
  text, and its specification is written during 6; how text is pulled from a PDF with no package (the stack's rule) is its design's first
  question.
- **axTemplate and axPass become axVault** (decided 2026-12-25 as a fold into axPass; its name of 2026-12-30, and
  its place in step 6, 2026-12-31). One app of
  databases: a database for each schema, as axList has lists; a KeePass database one kind among them, after 6; every
  database found by axVault's search from any program, a hidden one by its title alone until it is unlocked. It is
  built once, on the protected store, before the KeePass format and without it (KeePass handling with its sizing is
  after 6), and its design comes first. Until
  then axTemplate is an ordinary app of its own and its templates are plain files (statement 75). After the
  join, by the model of the same evening (statement 79): a database of templates that is not encrypted works
  from sign-in with no password, his everyday texts; as soon as it holds a password or a user name it is encrypted (the
  maintainer, 2027-01-01). One correction
  to the analysis the design starts from: that paper took KeePassXC's tool as the lasting engine of a KeePass
  database, and by statement 79 axKit's own handling of the format takes that program's place, after 6; until
  then axVault opens no KeePass file, and the user types the passwords in again (the maintainer, 2027-01-01), and
  its rule that nothing of axKit's goes into a `.kdbx` file stays, as a rule of the format. Its other questions he
  answered on the night of 2026-12-25, yes to all three: Replace at once never pastes a field of the type
  password; a password goes in only by a key of its own, and only into a field that says it is a password
  field; and each database has two opt-ins, one for the search key and one for Replace at once, both off at
  first. Both opt-ins are gone since 2027-01-01. The one for the search key he dropped, since a database is now hidden or
  discoverable (SPEC AX-11.25), and that says what of it shows before it is unlocked. The one for Replace at once goes
  with Replace at once itself, which has no key from any program any more (SPEC AX-8.11). Where his earlier answer said that a secret named in a template is filled in at his own Enter: the
  password goes in by its own key only, and Enter pastes the rest.
- **The route to an outside engine moves after 6** (his answer to the review of the architecture). The bus, the
  router and axKit's own handler stay in 6, the first piece of step 4, above. Every new place says what produced its
  event as it is written, and no old place is sorted, since everything is written new. The route's shape since
  2026-12-31 is "A route of events to another program, after 6", above.
- **Who closes a window opened at a request**: the permissions, statement 67.
- **The log of axKit Tools**: `mcp-audit.log` takes the same rule as the other logs and stays a plain file (his
  answer as it was noted that day: "the same log rule, plain"): it names a caller, a file, a folder or a program
  by kind and length, the full names under the detailed log (AX-5). Not built. Every file that several windows append
  to is written under one lock for the file, which covers the roll to the old file and the append together: two
  windows that roll it at once would replace the old file with a short one.
- **The shared code**: the folder of the hotkey window is HotkeyWindows (his last answer of the day, which takes
  back Launcher; the type `HotkeyForm` keeps its name), and both shared projects take their folders
  as namespaces ("The shared code's folders", above).
- **The night's sittings and the six designs** (his answers of the night of 2026-12-25): one editor at a time, a
  change under his unsaved edit refused as "held by his edit"; a window with an unlocked database is in use; a New database opens a form that asks its place, and an
  encrypted database is one sealed file; Session is the window and its access, the contents commands go into
  Actions, and no menu is added; the place picker takes the place of Windows' pickers; the six designs
  are answered; every unlock has a type; and what stood as proposed in the table of trust (the unlock, the
  three rules of axVault's join, how a secure request is answered, axMCP's two additions, where the grants rest, how a
  workflow is trusted) is decided. In full below, "The designs owed before layer a" and "The sittings
  before layer a, held 2026-12-25".

### The designs owed before layer a

They are part of the contracts of step 2. "Layer a" in this heading and the next is the old plan's name for the commands,
the menus and the keys; other pages cite the headings, so they stay. Six designs, from the review of the architecture of
2026-12-25. The assistant wrote a
draft of each for his review, a private working paper, and on the night of 2026-12-25 he went through its
questions one by one. Each design is decided below with his answers, and not built: each becomes a table of
step 2, and none is code. The one question he left open that night, the
test run as an asker, he answered on the analysis he asked for. What a draft proposed and he was not asked stays the assistant's plan, his to change. A seat, below,
is a row and a member of a closed list that exist from step 2, marked not built, which no code serves; a test
reads the sources and fails if one does.

1. **The origin of a call.** One record in Core with one table, made once where a call enters and never
   changed: the door the call came through, the role its proof gave, the path that produced it and the consent
   it carries. The asker is no field of it: it is worked out from the door and the role, so that nothing a
   request carries can state it. Who asks is written today in five places (the gate's askers, the handshake's
   roles, the events' path and consent, the askers of the table of capabilities, the proved askers of the
   table of trust); each takes its list from this record, and the doors of the API's contract with them.
   - *His answer: a consent of its own kind for the password.* A read by axHelp after his
     password typed in axHelp (axWorkflow stood here too until 2026-12-31) carries a consent named for the password, and not the consent of a
     session, so that the log tells the two apart (against the recommendation, which added no value to the
     list; statement 76a).
   - *His answer: the test door.* The draft asked whether a test run is an asker of its own, which exists
     only in a window the runner started; today the gate treats a script's step as his hands. He asked for an
     analysis first (his words: "is this only during the development workflow? ... we can keep tests working
     exactly as we want them to work during development which is to be able to be completely like the real
     thing, but we do not want this mechanism to be exploited after deployment. can we do something to only
     allow these workflows to run on the development machine without somehow allowing the same thing in
     deployed versions?") and answered it the same night, yes to all three of its points. The test run that
     is counted as his hands exists only in a Test build, decided when the program is compiled. The tests and
     the window scripts move to that build, and three checks prove that the shipped Release has none of it.
     And the shipped window itself refuses the automation channel in a protected window, and in a run whose
     settings folder is not a run's own. The channel itself ships, for axWorkflow's runs. It is an item of its
     own (the Test build, `test-build.json`).
2. **The outcomes of a call.** A closed list, with the request's id: it ran; it was refused, with one of a
   closed list of reasons; it asks him and waits; it is held by his edit; it ended, with why; and one seat
   that 7.0 fills, it waits as a secure request. Every door's answer is
   written from it once, so that the alert, the inbox and the one-editor rule each add no new answer later.
   The request's id is the window's id and a count; it stands in the log of axKit Tools, in the alert's record
   and in the answer, and is no secret and no permission.
   - *His answer: no timer.* A request that waits ends by his answer, by his command that ends every permission given for a session,
     by the session's end or by the asker leaving (statement 56).
   - *His answer: in 6, a grave alert for a kept command line.* A program's change of a kept command line
     raises a grave alert that he answers on the spot ("Ask me each time"), against the recommendation that it
     be refused as his hands' alone; the seat of the secure request fills in 7.0 (statement 48a).
   - *His answer: the id is not spoken, and every request has a details page.* The id is not said in the
     quick review. The details page is a full-page form with all of a request's details, the id among them,
     in a Markdown pane, and a button for every action, reporting included (step 4).
   - "Queued behind his own edit", as this entry read before, is "held by his edit" since the sitting on one
     editor: refused at once and tried again after his save, never queued (below).
3. **The command row's fields**, beside those the refactor plan names: an id, `<table>.<name>`, whose first
   part names the row's table from a closed list and is never promised to be the app's name, and which is
   never used again once released; for a row that is a choice, the setting's name as the settings store will
   know it; the question a command itself raises, by its kind (confirm, name, path, choice, secret); and a
   seat for the origin, the window binding each id to one function that takes the call's context.
   - *His answer: the tables are named for what the apps become*, since 2026-12-30 the apps of 7. The commands of no
     app are in the table `bundle`.
   - *His answer: a setting's name is plain words* in the form of a command's id (bundle.font-size), what he
     says and types to axHelp, and not the code's name.
   - *His answer: a secret question may be answered beforehand by a stored workflow*, from the encrypted
     store it reads (against the recommendation that nobody answer one beforehand). Taken back on 2026-12-31: no
     workflow reads a secret (statement 76a). The assistant's note of then,
     his to change: in 6 only from what axWorkflow may read under his answer of that evening, an unlocked
     database after his password typed in axWorkflow (statement 76a); the query language by which it would
     ask axVault for a value moved out of 6 (above); how the two meet is a point of the protected store's design.
4. **The protected door, with the four roles.** A protected app's window keeps its pipe and serves it for a
   proved role alone, each role with a closed list of what it may ask. Every other connection is answered
   nothing: the window reads at most one line, sends no byte, closes, and writes one log line by kind, the
   same in every state, so that nothing tells locked from unlocked or empty from full. Decided as rows of the
   table of trust and of the handshake's table, so that the door is not built as "no pipe at all" first
   and built again later. In step 5 every list is empty in code, the door is tested with the
   tests' own console programs, and its tests are born with the seat for the second key. The way a program
   hands in a secure request is a seat, not built until 7.0.
   - *His answer: a fourth proved role, an axKit window*, with one question on its list: is this exact kept
     command line approved, yes or no, asked of axSettings, whose encrypted database holds the approvals
     (statements 10a and 48a; the table of trust, RA-11).
   - *His answer: the readers open the sealed file themselves.* axHelp opens a sealed
     database read-only, with the password typed in axHelp; no other window is needed, and the door
     carries no content (statement 76a; axWorkflow stood here too until 2026-12-31).
   - *The inbox of alerts stays in 6*, as axInbox's first form (step 6).
5. **The table of trust's columns**: for each app its kind in one field, where its content rests, from which
   layer it is sealed, from which layer its window is closed to programs, whether it takes secure requests (none of
   the protected does, since 2026-12-31),
   and whether its window is left out of pictures. The columns are written into `trust.json` with step 2's
   tables (the assistant's plan); his two answers are there now.
   - *His answer: protected exactly when the data class is secret*, one fact, and a test holds the two as one set
     (statements 75 and 91; axChatLocal the one exception until it joins axAI).
   - *His answer: the sentence says what is not sealed yet.* Until its content is sealed a protected
     window's sentence says so: "axWorkflow is protected: closed to programs. Its workflows are not encrypted
     yet." (statement 76).
6. **The main app's id.** Fell away: there is no main app (2026-12-30; below).

Measured beside them, not designed (the same review): the three paths by which an app starts, timed and with
their foreground checked, in the Store's copy too, and one small table of the kinds of axKit's processes with
whether each holds the run key. The sizing of what .NET gives for the KeePass format stood here, to place the
work: that work is after 6 (his answers of 2026-12-25), and the
sizing moved after 6 with it.

### The sittings before layer a, held 2026-12-25

Beside the six designs, five sittings were held with him: the main app, data that changes under his
fingers (one editor at a time), the protected store and its unlock, the one chat app, and Insert template. Two were settled during the day: Insert template leaves the other
apps' menus (his yes), and the two chats become one app, merged in step 6 ("The
decisions of 2026-12-25", above). The other three he held on the night of 2026-12-25, each question a form with
the recommendation first; what he decided is below, each decided and not built. Where an older line of this
page or of a specification says otherwise, these stand. What is marked as the assistant's reading is his to
change.

**There is no main app** (2026-12-30; his word, "axhome is gone indeed"). The inbox is axInbox, the list of the apps
axOpen, axKit's settings, permissions and background apps axSettings (`apps-of-7.md`). The global key of axInbox is
Ctrl+Shift+Left bracket (the maintainer, 2027-01-01; SPEC AX-8.11).

**One editor at a time**, for data that changes under his fingers. His direction stood: one actor changes a
thing at a time, through the window that holds it.

1. *The window holds the whole file*, a list whole, from its opening to its closing, and is its one writer (the
   maintainer, 2026-12-31; SPEC AX-11.24, "What is open is held").
2. *The unit says what is refused as "held by his edit"*: what one Save writes (one item of a list, one open file,
   one setting), from his first change until he saves or discards, with no timer.
3. *A proved axHelp and a stored workflow are refused too*: neither writes under an unsaved edit of his.
4. *Refused, with a retry* (his plan: "we simply refuse and keep a record of failed attempts for
   the user to review after"). A change to a
   thing he holds with unsaved edits is refused at once with the outcome "held by his edit", so that the
   program may try again after his save, and the refusal is logged. Nothing is queued, and no merge in git's
   manner is planned.
5. *A list gone out of date stays still and says so* with one short sound; F5 updates it and keeps his row. That
   happens only in a window that reads (a folder's list, axRead's copy): a list that is held cannot go out of date.
   The sound is chosen: the double tick (the maintainer, 2026-12-30), on the kind `changed-on-disk`
   (the table of events approved on 2026-12-31; not built).
6. *Two axKit windows on the same thing: the second is read-only.* It says that the thing is open in another
   window and offers to go there (against the recommendation that Save ask, as today; step 6). It shows the copy it
   read and says that copy's time.

**The databases: their words, commands, place and shape.** The sitting on the protected store, which started
from his answers of the evening (statements 76a and 79).

1. *The word is "in use".* A window with an unlocked encrypted database is in use, until he locks it: not
   "protected", which names a kind of app, and not "open" or "closed to programs", which were recommended. He
   hears: "Bank unlocked. Window in use: programs are refused until you lock it." Programs are not told: a
   window in use gives exactly the refusal of Ask off, with no reason, and the record of spoken lines that
   programs can read keeps none of it. The code holds one status value; the words come from a table,
   localized later (statement 75).
2. *The database commands* have the same names in every app, each app saying its own noun: New, Add from
   elsewhere, Remove from the list, Encrypt, Remove encryption, Lock, Export a copy. They stand in Actions,
   in a submenu where an app needs one (the menus, below). Their rows are written in step 2, marked not
   built.
3. *A New database asks its place every time*, in a form like a new chat's (his words: "ask every time and we
   can use a form like we do for new chats. so every app that creates a new thing that has any properties
   that can be set should open a form"). The general rule is his: every New of a thing with properties opens
   a form. A new item of a list is typed in place since 2026-12-31 (`docs/axKit/apps-of-6/axList.md`). A database
   anywhere is in the app's list by its place; one that is not found is said as missing and is never removed by itself. The assistant's reading, his to change: the form offers the app's own
   folder under Documents\axKit first.
4. *The shape*: a database is one file, a zip of JSON files, and an encrypted one is that zip sealed whole (the
   maintainer, 2026-12-31; SPEC AX-11.25). Cryptomator's vault is sized after 6, beside KeePass ("Moved out of 6
   on 2026-12-25", above).

5. *Every unlock has a type*, his words later that night: for this operation, for the session, or one of a few
   timed choices, in one form with the password (statement 76a).
6. *A new list of axList starts plain or encrypted by a setting of axList*, and the New list form shows the
   choice. It starts plain (the maintainer, 2026-12-31, "Plain").

What stays for his ear: the words of a database's row and of its password prompt, with the design of the protected store.

**The menus**, which the sitting on the databases opened (his words: "every app window needs a session that
controls the window and access. then things that are about the contents of the app in that session should have
their own menu added to all apps"). A proposal was drafted for a menu of its own, named Data and then File. His
final word: no new menu.

His three answers, Session is the window and its access, the contents commands go into Actions, and no File
menu and no Data menu, are written in SPEC AX-9.1, "Decided and not built: Session is the window and its access,
and the bar gains no menu".

**The place picker** (his idea and his yes, at the same sitting). One shared component of `AxKit.Forms` does what
axFile's address field and folder list do. In every New form it is a field with axFile's address keys and a button
that expands it, in the same window, into the address and the item list, filtered by kind; and it stands in
every Open and Save as. As a piece it is the field with a list under it (`pieces.md`). It takes the place of Windows' folder and file pickers in every window, so the
exception of root rule 2 narrows to the font picker and the shell's own dialogs, at his word when it is built.
Step 4.

### The procedure held by code

The maintainer, 2026-12-19: "tightened the enforcement through actual code rather than just hoping that you
continue to remember the practices". `tools\rules.ps1` names each rule and what holds it, and `tools\process.ps1`
each step still done by hand; a practice found resting on care gets its check or its tool in the step in hand,
and the ones found so far are the item "the practices still held by care get their checks". At the close of every
step the reflection names what was done by hand more than once (`inventory.md`, questions 59
and 62).

## Still to come

**Which release a thing belongs to** (the maintainer's decision of 2026-12-02): every item of the priorities list has
a Release (6.0.0, 6.1 to 6.5, 7.0 or Later; 6.1 to 6.5 name no release: "Where each stage of the priorities list falls", above), set with `tools\item.ps1 release` or in axList, where a smart list per
release shows them; `tools\item.ps1 list -Field Release -Value 6.1` prints one. A thing is essential for a release
only when without it something the maintainer uses daily is broken or unsafe, or it deletes code or infrastructure
(deletions go first), or he named it for that release; everything else moves to the next one.

- **The site that says why axKit was built** (the maintainer's ask of 2026-12-21): its pages are written,
  `docs/index.md` and `docs/why` (the rationale as numbered plain statements, the reasoning under it, the sources),
  with the measure as data: the goals a person has at a computer as a hierarchy of tasks (`docs/axKit/taxonomy.json`,
  its page `docs/why/goals.md`; the list of tasks with their descriptions and estimates left the public repository
  on 2026-12-24 at his word) and the benchmark over them (`docs/axKit/benchmark.json`, its page `docs/why/benchmark.md`).
  GitHub Pages is on since 2026-12-22 at his word (https://kylekeane.github.io/AxKit/), its first page says how to
  install, the Store first, and he confirmed the three numbers of the benchmark's estimate. Still to come: his own
  reading of the site; each "what axKit does about it" links to the component of the code that holds it, after the
  plan is done and axHelp works (step 7). Item: "axKit: a site on GitHub Pages that says why axKit was built".
- **One table of the facts that documents repeat, and templates** (the maintainer's idea of 2026-12-22, "a big
  templating push", after README was found naming an old version of the Store's copy): the version, the Store's
  ID, the keys, the counts and the names each read from one source and never typed, documents written as templates
  that name a fact where they say one, and one script that writes every document from them, held by a check as the
  generated pages are today. Not before step 2 has settled the names of commands, menus and keys. Until then no
  document says a fact that changes by itself unless a check holds it. Item: "axKit: one table of the facts that
  documents repeat".
- **The developer tools as one documented set with an API and MCP tools** (the maintainer's idea of 2026-12-22, "a
  big developer experience push"): each standing tool of `tools` declares its inputs and its result as data, a
  result can be had as one JSON object, and one MCP server for developers, apart from axKit Tools, offers them to
  the assistant, its builders and other agents, with a builder's limits as the server's own and never a way
  around the guard. After step 5, so that it follows the shape axKit Tools settles on. Item: "For
  developers: the developer tools as one documented set with an API and MCP tools".
- **A sound design release** (the maintainer's word of 2026-12-21, a minor release of 7): the sounds developed as
  one design, and a second sound pack to choose in place of the first. Until then the rules already decided are kept
  where they are written, in `docs/axKit/families.json` and its page `docs/axKit/sounds.md` (what comes to the user
  rises and what goes away falls; a refusal is its sound and then words; the same kind sounds the same everywhere; an
  opening is a sound, not words; each class of events with its design), and the sounds of today stay as his ear chose
  them: no sound is changed before that release but by his own ask. A rule of his for that release: where it fits,
  a sound is shaped like a short syllable of the word spoken after it, so that it primes the ear for the word, and
  still says its meaning when no word follows. Five older sounds break the rule of rising and falling and stay, kept
  by his ear on 2026-12-21; a sound that strays from its design without that mark waits for the ear. A tool then
  composes each sound from its parts into finished files ahead of time; nothing is composed as it plays, and the user
  can change all of it (2026-12-20). The items "axKit: a sound design release in 7" and "axKit: a grammar of sound"
  hold it.
- **Sound that says something waits, and a soundscape** (the maintainer's wish of 2026-12-23). Nearer: while a
  question or an alert waits for him, the background sound changes, as it does for a reply coming in and for
  builders at work, so that he hears that something waits with no word spoken; it goes with the mend of the
  attention alert, and the sound is chosen by his ear. Far: a sound pack as a place (his example: a forest, with
  alerts as wolves), and every event of the closed list (`docs/axKit/events.md`) sent out of axKit as OSC or JSON
  to a spatial sound engine another developer builds. It waits for the one way by which events leave
  axKit, axNetwork, with the rules in axSettings (SPEC AX-7.17); a sending off the computer is a network contact of root rule 8, off until he turns it on. Farther
  still, and only once the sound is mature: the same events drive what is seen (the screen flashed in a colour for
  very low vision, a visual world made in a game engine). So an event sent out says what happened, never which
  sound to play, and each receiver makes of it what it will. What a step of a workflow sends to such an engine has its rule
  and its row in 6, marked not built: a name from a fixed list with numbers or choices, never free text, to a receiver on
  this computer that was approved once (the maintainer, 2027-01-01; SPEC AX-11.27). Nothing more is designed yet. Item: "axKit: background music that changes while something waits for him".
- **Parameter-generated soundscapes** (the maintainer's idea of 2026-12-29, for the sound design of 7): parameters of
  the interface generate a naturalistic soundscape the user stands inside (his example: each window a tree, its
  processes and updates the birds singing in it, a closed window the flock flying off), and the command palette's
  choices become choices made in that place, with real results on axKit and the desktop; adapted to each person's
  sensory needs and preferred environment; before or after the spatial audio engine above. The public page,
  [Framing computational workflows as mindful, participatory, interactive, immersive storytelling](../why/soundscapes.md),
  was published at once at his word; the design and implementation notes are `docs/axKit/soundscapes.md`, taken up
  when the sound design begins. Nothing is built before then; every sound is a kind of the closed event list and is
  chosen by his ear. What the assistant's notes propose for it:
  - It is off at first. One switch turns it on, and the first start never turns it on by itself. Every default is
    quiet and sparse, and among its settings is a quiet hour.
  - The screen reader's voice comes first: the soundscape ducks, pauses or stays out of the speech band, and a
    measurement of masking, with his ear, decides which.
  - Its density has a ceiling: more work makes it busier, never louder.
  - A choice made in the place runs the same command as its key and its menu item, through the same gate and with the
    same question first: the place is never a way around a question.
  - Each environment is a pack of the same table, the same rows with other sounds, so that another environment keeps
    the same information. Its samples are recorded natural sounds under a licence that allows their use, each kept
    with its source and its licence.
  - Parameters it could carry, a first inventory: an open window, work in a window, a window closed, the window in
    front, a question or an alert waiting, a refusal or an error, a reply coming in, builders or tests at work, the
    time since the last input.
  - It is measured by one workflow done with the soundscape and without it: the steps, the time, and what was noticed
    without asking (`docs/why/measure.md`). How long it can be heard before it tires is measured too; one that tires
    is made quieter by design, never by a threshold.
  - Open when the sound design begins: which parameters matter most in a working day; whether the forest is the first
    environment, and which is the second; whether the list of commands becomes a place in the first stage or after the
    soundscape is heard; whether other people's sensory needs are met by settings alone or by a form at the first
    start.
  - Item: "axKit: parameter-generated soundscapes, the interface as a natural place to stand in".
- **An access layer over a workflow discovery program** (asked 2026-12-20, aiming at 7.0): a program in which an
  agent finds out how a task is done on the computer and writes it down as a workflow; the first such program is
  being built by the maintainer's student. axKit runs it as it runs every outside program (root rule 12: its launcher,
  its parser and its protocol in one place, a second program of the kind filling the same places), started with a key
  that works in any program, beside the keys that record a workflow and stop the recording. Nothing is designed yet:
  the item "axKit: an access layer over a program that discovers workflows" holds his words.
- **An app for timed interval practice** (asked 2026-12-20, for 7.0, when new apps come): practice of
  any content the user adds, each item asked again after an interval that grows when it was answered right and
  shrinks when it was not. On the item window, as axList: collections of items with their details, each collection a
  practice category with settings of its own in its detail pane (on or off, how often); each item keeps the record of
  its answers, which sets its next time. Local only, the content and the record in the user's own files. Its name is
  axQuiz, and axKit's keys are one set in it, as a curriculum. Nothing is designed yet: the item "an app for timed
  interval practice" holds his words.
- **An app for the rules by which axHelp reads a request** (pondered 2026-12-20, for the scoping of the local axHelp; working
  names axParse or axDispatch): the decision tree as data the user can change, shown as a nested list with details per
  item on the item window, as axList shows lists; the user's own entries, each a phrase and what it runs: a window
  command, a template or a workflow (a script of the user's own is a workflow's command, 2026-12-31). Nothing is
  decided: the item "axHelp: a fully local assistant" holds his words.
- **A key curriculum** (asked 2026-12-02, for after 6.0.0, aiming at 7.0): the key rules taught in tiers, arrows, Tab
  and Enter first, then Alt and Shift, then the rest; every goal sorted by the smallest set of keys that reaches it,
  so that it is known what a user can do at each tier and what the next tier unlocks, and the basic goals need the
  fewest rules. The tiers are computed, not kept by hand: every window script names its goal and the keys it presses,
  and the key rules are families (`key-families.json`); a goal that needs a higher tier than it should is then a
  finding. With it: guided learning and the how-to pages read aloud (below). Item: "A key curriculum".

- **axSettings, the settings of Windows** (asked 2026-12-02, high priority; the same app that in 6 gets axKit's own
  settings and permissions, and axProcess with them, in step 6; Windows' settings in release 7.0, before
  any messaging app, and reachable through axHelp as well as in its own window, by his word of 2026-12-20, where his
  answer of 2026-12-08 had said 6.1; it takes in system information, the Wi-Fi and
  Bluetooth app asked the same day, "doing that on windows is difficult with a screenreader"; the name axNet is kept
  free for something else): the categories as a nested list in one pane and the chosen category's settings in the
  other, on the shared item window as axList is. It grows one category at a time: a category is built only where
  Windows has a stable interface for it, and every other category is a row that opens the right page of Windows' own
  Settings (an `ms-settings:` address), so that the app is a whole map from its first day. The first two categories,
  Wi-Fi and Bluetooth: the networks in reach and the devices paired or near, each a list; connect, disconnect, forget
  and pair by the bundle's keys; the radios switched on and off; what is connected said on demand. It reaches them
  through Windows' own interfaces by P/Invoke (the WLAN API of wlanapi.dll; the Bluetooth API of bthprops.cpl, or the
  WinRT device classes), no outside program. To settle in its specification: a Wi-Fi password field that is never
  logged, kept or shown to axKit Tools (never read under any permission, as axVault's secret fields are); pairing with a PIN to compare or type; what
  Windows allows without an administrator. Item: "axSettings, the Windows settings app".
- **There is no main app** (2026-12-30; "axhome is gone indeed"). What was asked of one on 2026-12-02 is in three
  apps: the inbox in axInbox (step 6), the list of the apps in axOpen, and axKit's own settings and
  permissions in axSettings (step 6). What stands of it, for axSettings: how a change reaches the
  windows that are open (the audit of the settings model, `road-to-6.md` section 4), and one list of the background
  apps, asked on 2026-12-03 ("a simple way for users to choose which apps start automatically so a
  user can change our default decisions"): each with its switch, over the one background process of step 6.
- **A GitHub app over the gh tool** (the user's decision of 2026-11-14, when axList's GitHub lists were removed and
  axList became local only): a later project, an access layer over GitHub's own command-line tool.
- **axGIT, access layer for Git, back** (the maintainer's word of 2026-12-17): an access layer over the user's own
  Git on the item window, the navigator (`framework.md`), with a repository's Changes, Log and Branches as three
  levels and a text as its second pane. It shipped in 6.0.0 and left the bundle in 6.1 at the maintainer's word of
  2026-12-17; it returns with the new apps once the core is stable, written new. Its old code, tests, specification, guide, test plan
  and window scripts are whole at commit 89dd6d88 (`src/AxGit`, `src/AxGit.Core`, `tests/AxGit.Tests`,
  `docs/axGIT`, `tests/scripts/axGIT`, `manual_tests/axGIT`, `tests/fixtures/git`). What must come back with it:
  one question before a repository's hooks could run (axGIT runs none of them, and runs no git at all in a
  repository until the user has said it may, every repository asked about once); the allow-list of git settings, so
  that no git command runs while the repository's own settings hold one axGIT does not know to be harmless (the old
  list of 58 settings refused a repository that sets its own `user.name` or `user.email`, which is ordinary: the list
  that comes back lets those two through); and
  every git call through its one launcher and parser (root rule 12), never a window reading git's text. Its key,
  Ctrl+Shift+F2, is kept free meanwhile (`AppLaunchKeys.KeptFree`, bundle SPEC AX-8.18 rule 6), so that the access
  layers after it keep theirs; on its return the key is taken out of that list, and its row out of `install.ps1`'s
  `$leftApps`, which removes an older install's Start menu entry and console command of it meanwhile. It has no
  letter in `apps-of-7.md` yet: whether it is an app of its own again is open, and its design says so.
- **axChatLocal, a chat app over REST chat APIs** (asked 2026-11-25, high priority; its window over llama.cpp's
  server is built; specified in `docs/axChatLocal/SPEC.md`, what is left in its section 8): a conversation like
  axChatCloud's over an HTTP chat API (llama.cpp's server, any OpenAI-compatible server, and as asked Anthropic's
  and Ollama's protocols), the user picking a named API dialect, giving its address and key, and pressing Go,
  one step; dialects as data files mapping each API's requests and streamed events onto axKit's own events, with
  presets and the user's own. It reaches this computer and the local network alone (its CH-7; `road-to-6.md`
  section 4, decision 2 of the afternoon): a cloud API is axChatCloud's, and so is Claude Code. Not built: the
  Anthropic and Ollama protocols, Ollama's preset, and the user's own dialects (its section 8); no preset names a
  cloud address (its CH-3.2). The
  window is the conversation window axChatCloud has, on one shared class. **Decided, not built**:
  axChatLocal and axChatCloud become one app, axAI, in step 6, which connects to any endpoint, a cloud one too
  (the maintainer, 2026-12-31), promises of no conversation that it stays on this computer, and moves none from one
  AI to another ("The decisions of 2026-12-25").

- **The rewrite key: an instruction over the selection, run by a command-line program of his choosing** (the
  maintainer's design of 2026-12-30, from his phone; the name is his to give). **Notes for a scoping discussion
  with him, to be held before anything is done; nothing scheduled, nothing built.** By rules 1 and 5 of
  `apps-of-7.md`, later than this design, its program is chosen, started and seen in axAI, and no local app starts
  an AI. It is not axHelp and not a template, and nothing of a protected app is sent anywhere by it. A dedicated
  path, not a chat: routing it through a conversation
  and taking the chat's last output into the window was his first thought, and he found it clumsy.
  - The two refinements of the same day: an optional **context line** under the instruction in the same field,
    kept between uses (he clears it himself); and a **fixed wrapper** around the instruction, the context and the
    selection that asks for the replacement text alone (no preamble, no Markdown, no explanation), its words in one
    table so that they can be tuned and translated; the result is taken as that text alone, and a reply that still
    starts with a preamble or a code fence is never cut silently: it comes back as a suggestion, even on Ctrl+Enter.
  - The program choices, recommended: any command line; the server the user named in axAI, in one request; Claude
    Code's print mode, started through its launcher, its one place (root rule 12). Each choice says which AI gets
    the words, and none is promised to stay on this computer (rule 3); the caution is said when it is chosen and
    with every result. A key in axAI that sends its last output into the
    window: recommended dropped, a second and clumsier path to the same insert.
  - Open questions for the discussion: the scope (in axKit's fields only first, or global from the start; what
    "cycle through alternatives" needs beyond undo and the key again); the keys (one tenth system-wide key with the
    two modes in the field, or two system-wide keys; Backquote and Minus as below; which mode Enter gives); which
    programs are offered ready and what the setting looks like; what is said at each step, and how short the
    caution of the put-in-place mode may be after its first use; the name.
  - The recommendations as they stand, each open in the discussion:
  - What it does: text is selected anywhere, in an axKit field or in another program; a system-wide key opens a
    small field, "Instruction", over it; he types "please rewrite this in the first person"; the instruction and the
    selection go to the program he named, and what the program prints comes back. Enter: the result as a suggestion,
    the caution first, then the text, Enter inserts it in place of the selection and Escape declines. Ctrl+Enter
    (AX-8.10's main action): the result put in place at once. The field keeps the last instruction, selected, so
    that undo and the key again give another alternative.
  - The key: one system-wide key, Ctrl+Shift+Backquote (the key left of 1, VK_OEM_3), the two modes being the
    field's two keys, so that a tenth key and no more is taken. AX-8.11 holds nine and every punctuation key of
    `Hotkey.Names` is in use; Backquote joins the list, used by no table and by few programs (a terminal in Visual
    Studio Code). Ctrl+Shift with a letter or a digit is not offered: programs use most of them, and in axKit's
    windows Ctrl+Shift with a digit is a reverse action (AX-8.18 rule 3). If he wants the two modes as two
    system-wide keys, the second is Ctrl+Shift+Minus, used by no table; Word's non-breaking hyphen is lost.
  - The program, by rule 12: one setting, the command line of the program and its arguments, empty at first, so
    nothing runs until he names one; one launcher in its one place (a `.Core` class of axAI), which starts it
    with the instruction, a blank line and the selection on its standard input, reads its standard output as the
    result, its exit code and its first line of errors, with a time limit and a cancel on Escape. Never through a
    shell; the line carries `Outside call, program start, the command-line program the user named:` (rule 8, B-17),
    and `PRIVACY.md`, `README.md`, `docs/axKit/README.md` and `SECURITY.md` say it when it is built: axKit makes no
    request, the program reaches what it reaches, as axTerminal's shell does.
  - Held apart: the selection is taken only by AX-8.11a's take (UI Automation, no key sent, the clipboard
    untouched) and refused, with the reason said, from a password field, a console, a protected window
    of axKit's, and any app the table of trust (`trust.json`) marks private; no protected app's text has a path to
    it, and nothing of the selection, the instruction or the result is in a log, a title or a notification.
  - Rule 11: the result may be an AI's, so every result is said with `AiCaution`'s words for text an AI may have
    written (the program named, can be wrong, axKit checked nothing, inserting is his choice): the suggestion first
    of all, which is the mode Enter gives; Ctrl+Enter's put in place says the caution once each session, at its first
    use, and its words after each use. A command in a result is text, never run.
  - Put back: in an axKit field, through the one shared multiline field (`AxKit.Forms/AxKitTextBox`, which every
    app's field and editor inherits): the hotkey's process hands the window the result by `AppMessage`, and the
    field replaces the selection as one undo step whose undo gives the original back, selected; no app writes code
    of its own. In another program: by the clipboard and its paste key, the clipboard given back after, as
    axTemplate's launcher does (TP-D3), then the result selected with Shift and the arrows where the field is a plain
    one; undo there is the program's own Ctrl+Z, which most programs take as one step, the original then not
    always selected; said so in the guide.
  - Heard: the key says "Instruction, 12 words selected" (or why nothing can be taken); Enter or Ctrl+Enter, the
    sound of work and "Asking <program>"; a suggestion: the caution, then the text, then "Enter inserts, Escape
    declines"; in place: "Replaced"; a failure: "<program> ended with an error: <its first line>", or "No program
    named: Options, Program".
  - Its place: the hotkey window (HotkeyForm), a background process like axTemplate's launcher. When: after the background process,
    whose launch sequence and take it rides (FW-6.5); by the rule that new apps wait for 7 it is in 7, unless he
    moves it to the close of step 6. Item: "the rewrite key".
- **The recently opened files and workspaces, a list of axOpen** (the maintainer's idea of 2026-12-18 as an app of its
  own, axRecent; since 2026-12-30 a list of axOpen that a key of its own opens, `apps-of-7.md`; for 7.0): what was
  opened lately in
  axKit's windows, files and workspaces, found by typing and opened again with Enter. axOpen's search stays a simple
  list of apps (`docs/axKit/apps-of-6/axOpen.md`). To settle in its specification: its
  key; what a workspace is (a folder of axAI, axTerminal or axFile); whether the list is what was opened
  or what was closed, and how long; that nothing of a protected app is in it. Item: "axRecent: a hotkey window of the recently opened files and workspaces".

- **Guided learning, step by step** (the user's direction, 2026-11-16; recorded as a direction, not to be built
  yet). It is not the built-in workflows of release 6 (above): those are steps to read, search and run, shipped in every
  window; guided learning would lead a person through such steps one at a time, and it stays here. New users are coming, and
  on some days a person wants a thing done for them, on others they have the capacity to learn it. Three ways to one goal, all from the same source, the goals of `docs/axKit/workflows.md`
  (`user-workflows.md`): read the steps (built: the how-to pages, axHelp); have the local axHelp do it
  (`local-help.md`, step 7); and be talked
  through it, one step at a time, each step marked done as the user does it, the next one said only then. The
  third is this entry. What it would rest on, all of which exists or is being built: a goal's steps as data (the
  scripts' goal lines and `do` steps), the windows' own events to tell that a step happened (the automation
  channel's timeline shows what a window said and where the focus went), and the workflow record's shape
  for "done" per step. What it needs first: the foundations stable (axChatCloud and axHelp in the command inventory), the goal titles heard and settled by the user, and a specification
  of its own with its cautions. Its heuristics for learners are the bundle's rules already: a key has one meaning in
  every window (rule 5, AX-8), every action says a short message, nothing happens that the user did not ask for.
- **The tasks a person does on a computer, each with every way to do it, as data** (the user's direction,
  2026-12-20; to start once the foundations are stable): disability is a limit on
  performing an activity, and an accessibility conformance report (a VPAT) answers it by naming another way to
  reach the same goal. So axKit holds the how of every goal in the open: a hierarchy of the tasks a person does on a
  computer, each leaf a goal of `docs/axKit/workflows.md`, and for each goal the five ways to it written down and
  checked: asking axHelp in plain words, the command palette, the menus, a keyboard shortcut, and keyboard
  navigation alone; axKit Tools show any of them being done. The measure from outside is the maintainer's own list
  of the tasks that take him time on a computer, a document of his that is not in this repository: it is gone
  through with him, each task placed in the hierarchy as a goal axKit reaches, a goal it reaches in part, or one
  it does not reach yet, and the last two become the plan's next work. What it rests on is built or planned: the
  goals and their scripts (the workflow graph), the command catalogue held to parity with axKit Tools (step 5), the
  key tiers (above), the local axHelp (step 7). What it adds: the hierarchy above the goals, the five ways as fields of
  a goal with a check that says which way a goal lacks, and a page a person outside can read as the evidence. Item:
  "axKit: the tasks a person does on a computer as a hierarchy of goals, each with every way to reach it, held as
  data".
- **What is left of things that are built.** axChatCloud's open items are in the priorities list and on the owed
  page, as every app's are. axJSON: structured mode, a form of real input fields from templates (AJ-3), and the caret's
  path in the status bar (AJ-2.4); by the user's direction (2026-10-24) structured mode follows the item apps'
  field editing (`item-apps.md`) and gets a focused pass of its own, not started before it. Path completion
  (2026-10-23), asked as a shared resource for every path field of the bundle, is the place picker's. A parser that segments the picture of the
  screen into objects and actions on
  them (move the mouse to an object, click it) is an idea for axXray, the look inside a window NVDA cannot read
  (`apps-of-7.md`).
- **A gutter for the transcript views** (the user's idea, 2026-10-19, agreed as a later bundle feature): two narrow
  columns to the left of a transcript, the line number and the jump letter of the line's kind (`i`, `o`, `h2`), for
  sighted helpers, drawn next to the view and never spoken, since in an edit control what is in the text is what NVDA
  reads; and, as two options off by default, the same two as text in front of each line, which NVDA then reads on
  every arrow. What is spoken stays on demand: `l` for the line number, the jump keys with their announcements, and
  Options → Text → Markers in the text (axChatCloud FR-4.6a) for the `#` markers. The spoken-but-
  invisible variant would need a rich edit control and is not planned.
- **Custom keys to scripts** (the user's thought, 2026-10-21, kept for later rather than built): a key the user binds
  to one of their own programs or scripts, so that one shortcut runs it on the entry or the folder in hand, with the
  key table and the collision test knowing the binding. A user's program or script is a command of axWorkflow
  (2026-12-31), so such a key would start a workflow; what is open is where a user's bindings live and how they show in F1.

- **The years ahead.** `longevity.md` is the plan for keeping the repository a stable resource for decades: what
  keeps axKit stable, what is done and how it is held, the proposals with their cost, what breaks when, and the
  calendar (every release, every month, every October, every LTS of .NET). Open there for the maintainer:
  `longevity.md` 3.2 the organization and 3.14 the yearly pass.

- **axKit's own folder and file picker** (asked 2026-10-23; kept for later with the later apps, its priority to be chosen; spec first): in place of the Windows Open, Save as and folder pickers, an owned modal window in front of the window it serves (as the Windows picker stays), with a menu bar for the extras (favourites, sort, hidden files, "Use the Windows picker instead"). The view is axFile's folder list with its keys (arrows, Enter, Backspace, Left and Right, type-ahead; Home and End stay the first and last entry); Ctrl+Left goes to This PC, in axFile too; Ctrl+G opens the Go to field with the path completion, which also completes favourites and the known folders by name (places by name without crowding the list). The Save version adds a name field; every version has buttons for its action and Cancel. The user weighed the Windows dialogs' familiarity against axKit's consistency; the choice was axKit's own picker with a way back to Windows'. **Asked again on 2026-11-22**, as a longer-term goal he thinks is small enough to do fairly quickly inside axKit, in two stages: first axKit's own Open and Save as in place of the Windows ones inside axKit's windows; later, as something the user turns on, the same for the Open and Save as dialogs of other programs, which have no hook he knows of, "so we mught need to do something like monitor for those system dialogs and swap them for ours by capturing user input and passing it onto the system dialog". To settle in its spec: the picker as a place inside the window, since a window has no second window of its own (AX-7.2), or as the one exception the Windows pickers are today; and for the second stage, what watching other programs' dialogs and typing into them needs (no global keyboard hook is installed today, and such a watcher reads what other programs show), which is a setting off at first and a line in `PRIVACY.md` and `SECURITY.md` if it is ever built. **To consider when the new apps are taken up** (his word of 2026-12-19, "i am really not sure how to handle this"), two roads for the second stage: a passive tracker of windows that finds a system dialog such as Save as or the folder selector, over which axKit's own picker comes up, fills the dialog's field and submits it; or one system-wide hotkey that opens axKit's own path selector anywhere and puts the chosen path in place of the selected text of the field in focus, "so they can just fill any text field with a path", as axTemplate's keys put a template in. The hard part he names: to respect the limits of the built-in dialog, a filter by file type or folders only, which the second road cannot see and the first must read from the dialog. To weigh then: the tracker listens to window events alone, never the keyboard, and reads of another program's dialog its kind and its filter and nothing else; nothing over a dialog of a sensitive app or of a program running as administrator; the second road needs nothing of the dialog and is the smaller first step.

## Asked for, not built

Ideas that are not work in hand, kept out of the priorities list at the user's word. Each idea is kept here in a
line, with the day it was asked; its full notes (the scope, the open questions, the proposal made) stay in its closed
item of the priorities list, found there by its title. An idea comes back by a new item that points here. None of
these is started, and each needs its spec first.

Features of the apps that exist:

- **axWorkflow: workflows as JSON** (asked 2026-11-10; since 2026-12-31 the workflows rest together in one file, and
  one that is shared is a file of its own): each step a small fixed record with its operation, what to do when it fails and the message to report. **Values from the system in a workflow**, such as
  the clipboard's contents (asked the same day), waits on that format.
- **One shared shape for axList, axTask and axAutomate's workflows** (asked 2026-11-10): templates with actions,
  conditions and links, separate windows over as much shared code as possible; the automated tests as workflows the
  user can open and change.
- **axKit's lists: a filter field, symbol jumps and nesting** (asked 2026-11-12): any list filtered by typed text or a
  pattern, "filtered" said before the list's name, a symbol jumping to the next item that holds it, nested lists.
- **axGitHub: an access layer over the `gh` CLI for issues** (asked 2026-11-14, not built), on the shared item window:
  a repository's issues as items, read and changed through `gh`, which signs in and reaches GitHub in its one place
  (rule 12). It takes the place of axList's GitHub lists, removed the same day when axList became local only
  (`docs/axKit/reports.md` RP-7), and may reuse their components; spec first.
- **axList: @ as assignment to people** (asked 2026-11-11), with notification of their items and a sort by assignee;
  the smart tags already gather one list per @name.
- **axList: lists across projects gathered, notified and searched** (asked 2026-11-10): the axList folders found under
  folders the user names, one gathered view, notifications.
- **Every operation of axKit through axKit Tools** (asked 2026-11-10). Much of it exists: the tools run a
  window's commands by name and add an axList item (`mcp.md` MC-7, MC-8); what is left is the typed data tools of the
  other apps.
- **A remind-me skill** (asked 2026-11-10, not to build yet): "remind me next week ..." in a conversation makes an
  axList item with its Due date, through axKit Tools.
- **axClaude: a backlog of questions** (asked 2026-11-12) that Claude keeps and asks when the time is right, proposed
  as an axList list Claude adds to instead of asking at once.
- **axClaude: say when text was not spoken** before a question took the focus (asked 2026-11-12); knowing what NVDA
  spoke needs an add-on installed for the user.
- **axChatCloud: Claude Code's own screens**, which are not shown over the stream (`docs/axChatCloud/stream-mode.md`
  section 6); what is missed is found in the maintainer's use (SM-10.5).
- **axAI: a conversation continued from another device** by Claude Code's Remote Control (asked 2026-12-14): a command
  of the Session menu that starts it beside the conversation and says the name to look for. It cannot be turned on for
  the window's own conversation.
- **axAI: a concern about what an AI asked to run** (asked 2026-11-13): one more answer that opens a follow-up for
  details, which could become a report to the AI's maker.
- **axAI: a second interrupt that stops the queued messages too**, and a list of the messages with their states, in
  process, completed, interrupted and queued (asked 2026-12-15).
- **axAI: a step that the program refused, offered to the user** (asked 2026-12-15): a step that the program behind a
  conversation refused is said as refused and offered to the user to run, once its consent wording is written. How
  long such a yes lasts is designed with that wording.
- **Content from other people, looked through before a model sees it** (asked 2026-11-30): what could be executed on
  one list and what could be malicious on another, in axList, where the user reviews each one. A converter of
  documents is the user's own addition.
- **The report form: a label for a security problem** (asked 2026-12-26, for some later point).
- **axFile: an audiobook that goes on where it stopped** (2027-01-01: not in release 6, and on the list for later).
- **Start menu entries for the apps that have none** (2026-12-21, for 7): whether to write them at the first start,
  and how they are removed at uninstall.
- **axOpen: the key of a thing to come says what it will soon do** (asked 2026-12-20), in Windows' voice. It needs its
  row among the keys and its sound by ear first (the assistant's).
- **Saving tested against a real power cut** (2027-01-01): once, when saving is built, on a second virtual computer
  set up together with the maintainer, the steps brought one at a time.
- **A query given by a program that reads a list**, answered with the count alone or the titles in place of every item
  whole. It waits for axList's table of words.
- **The theme: a class for the selected row of lists**, and a second theme file that a helper switches to. Only when
  asked for in use.
- **The site: canonical addresses and a sitemap** (put off on 2026-12-29).
- **A binary under the GPL on request** (2026-12-26), for an organization that will not take the AGPL.
- **axJSON: structured mode and the caret path**, after the item apps' field editing (the user's direction,
  2026-10-24).
- **axKit's own folder and file picker** (asked 2026-10-23), in place of the Windows pickers, with axFile's list and
  keys. Asked again on 2026-11-22 and back in the priorities list: its entry under "Still to come" says how.
- **A gutter for the transcript views** and **custom keys to scripts**: described under "Still to come".

New apps are those of `apps-of-7.md`, with what was asked of each under "Later apps". What was asked under another
name has its place there: a SQLite browser in axData, a REST client and a reader of the web in axBrowse, a calendar in
axPlan, mail in axMail. Of axTemplate, the placeholders and a form behind a template are left, paused at his
word (below, under "Far future, not to build yet").

## Far future, not to build yet

Each of these the user called far future or not to be built yet; at his word (2026-11-25: "Move them to plan.md")
each was moved here from the priorities list, so that the list holds only work to be finished. Each is a line here, and its
full notes (his words, the scope, the first thoughts) stay in its closed item of the priorities list, found by the
title in the line. An idea comes back by a new item that points here.

- **A window for things and their links** (2026-11-22, "much later"; `framework.md` FW-4.13): a viewer and editor
  of a graph of items, a window type of its own. Not designed and not started; no item.
- **Files the user guards for himself** (2026-12-24, "we can use something like gitignore in the future to let users
  do that for themselves"): a list the user keeps, in the shape of a `.gitignore`, of files no program may write
  through axKit; axKit itself guards only its own program files (the permissions, statement 68). Not designed; no
  item.
- **The method as templates for others, after 6** (2026-12-25, "when we finish and get to the stable mature point"):
  a reflection on how the project could have reached its contracts sooner, by filling in every contract and table
  first (the key table, the sound table, the workflow contracts), and each of those components made a template
  someone else fills in for a project of their own, with the narrative of how they were found pointing to each. The
  timeline it starts from is an item: "a timeline of how the guiding principles were sequenced".
- **An audit trail, after 6** (2026-12-25, "at some point after 6 we should do a big push on adding logging that
  will serve as an audit trail"): a log of the decisions made and the actions taken, kept so they can be studied
  later, balancing the person's privacy and security against a record that shows who did what. An option; turning it
  off tells the user that, with no audit trail, they might be held responsible for actions taken by a malicious actor.
  Not designed; no item.
- **Functions bundled from what is built** (2026-12-25, "functions eventually, not until things are mature enough
  ... add a reflection to the far future to occasionally look through what we have built and decide if anything
  should be bundled into a function ... not a priority"): from time to time, a look through what is built, to
  decide whether anything should be bundled into a function for other things to use. Until then the query language
  has no functions, and the count and the sum of a read are not built ("The API's reach, his answers of
  2026-12-25", question 6). Not designed; no item of its own.
- **A mark of an answer's charge for the eye** (2026-12-24, "we will also want to add a pie next to each item or
  something visual down the road to help sighted people or others who are not able to hear the sound; but this
  will be figured out later since we are going with audio first"): beside an answer of an alert, a mark that shows
  the charge filling, the grave alert's above all (the permissions, statement 56a). Not designed; no item.
- **axChatLocal: questions over the user's own records** (asked 2026-11-30): collections of documents in a folder
  that the local model answers from, an intake check of what comes in, a record of where each document came from,
  and a family of converters to plain text; designed in `docs/axChatLocal/local-system.md` and not built. No item.
- **Installing the programs under an access layer** (2026-11-22): whether axKit installs KeePassXC or Claude Code
  itself or separate helper scripts do, with the boundary of what axKit vouches for. Item: "Access layers: whether
  axKit installs the program underneath".
- **axClaude: a self-voicing option for replies** (2026-11-14, a reflection): replies spoken by axKit's own voice so
  that their order is axKit's. axKit's voice for every window, decided on 2026-12-31 for after 6, is what it waits for
  ("Moved out of 6 on 2026-12-25", point 18). Item: "axClaude: a self-voicing option for replies".
- **axDown: a comment on a line** (2026-11-14). Item: "axDown: a comment on a line".
- **Comments on a selection of a document, for an AI or a human editor to take up** (2026-12-19): how a blind
  writer works on a document with other people who are not there at the same time; a spec first. A wish, not decided:
  how it fits axKit's simplicity is not known. The key that had an AI rewrite a line is retired. Item: "axDown:
  comments on a selection of a document".
- **An audit of the Windows interfaces axKit stands on, by theme** (2026-11-30): what can be moved is moved onto the
  lowest and longest-lived ones. The list of them is in `longevity.md`, 3.6. Not scheduled; no item.
- **What was done lately, in each app** (2026-12-25): a log of recent activity opened by the same key everywhere, one
  timeline of events, readable by axHelp. As a history it is off at first. Not designed; no item.
- **One list of notifications, Windows' and axKit's, to go through** (2026-12-19): axInbox, after its first form in 6
  (`apps-of-7.md`). With it his aim for axHelp: any action by a simple typed or spoken command, matched loosely, with every
  door (axKit Tools, the automation channel, the command inventory, templates, automations) holding the same list of
  what can be done; that part is in `local-help.md`'s item.
- **Settings that cascade** (2026-12-19): one value for the whole bundle as the default, the font size first, and an
  app's own value as a tweak over it. Decided on 2026-12-31 and in 6, step 5 (SPEC AX-5.13). Item: "axKit: settings that cascade".
- **A star beside a favorite and a check box beside a selected row, seen in the list** (2026-12-19, a
  consideration). Item: "axKit: a star beside a favorite and a check box beside a selected row".
- **The consent forms of a fresh install made fewer without weakening the consent** (2026-12-19, for the last
  release of 6). Item: "axKit: a fresh install asks many consent forms on the first starts".
- **axGitHub over gh** (asked again 2026-11-14, above under "Asked for, not built"): issues synchronized and acted
  on from axList. Item: "axGitHub: an app of its own for GitHub issues".
- **axGithubCopilot** (2026-11-13): an access layer over the GitHub Copilot CLI sharing axChatCloud's code and window.
  Item: "axGithubCopilot: an access layer".
- **axHelp as a local assistant, in step 7** (the maintainer's decisions of 2026-12-19):
  axHelp leaves Claude and runs on this computer, with answers from axKit's own documents, requests
  sorted by rules, and a closed set of tools; no neural network has a part in axHelp, and it makes no request of a
  model or of the network (rule 1 of `apps-of-7.md`). AI help is retired (rule 5). The plan is `local-help.md`; the
  entries on axHelp below are parts of it or follow it. Item: "axHelp: a fully local assistant on llama.cpp with
  one fixed model, in place of Claude".
- **axHelp on the item in focus** (2026-11-15): "move this to my documents" said to axHelp about the focused item,
  done for the user, with how to do it oneself as a follow-up. Item: "axHelp: a request about the item I am on".
- **axHelp: a search index or grammar rules, and a log of questions and whether the answer served** (2026-11-17).
  Item: "axHelp: a stronger way to find answers".
- **axChatCloud: a second program behind it, and how openly its menus show that programs differ** (2026-12-14): the
  user's thought is an interface options menu and a backend options menu; how transparent to be about different
  backends having different options is planned when a second backend is hooked in. What is done before that, for
  6.1: every Claude Code thing gathered into one home apart from the interface options. Item: "axChatCloud: a home
  in the menus for what belongs to the program behind it".
- **A request in plain words inside a window** (2026-11-24, asked for Shift+F1): the window's own axHelp, whose
  specification is written after the axHelp app is built (step 7; rule 4 of `apps-of-7.md`). Item:
  "axHelp and Shift+F1: natural-language operations".
- **A class and an id for every element, recent items and actions, analytics** (2026-11-24): the scaffolding for
  localization and unambiguous automation. Item: "axKit: a unique id for every item".
- **An action history with undo across the open apps** (2026-11-23). Item: "axKit: an action history with undo".
- **axKit's own Open and Save as**: its entry under "Still to come" says how. Item: "axKit: axKit's own Open and Save
  as".
- **Guided learning**: its entry under "Still to come". Item: "axKit: guided learning".
- **Localization into other languages**, after the rebuild, with no date. First every label and every spoken word
  stands in a table with an id, in English; then one file a language, where a missing line falls back to English. One
  language for all of axKit. The first asked for were Spanish, German and Hindi, each heard with NVDA in that
  language. Item: "axKit: localization into other languages".
- **Sound as events over OSC to a separate audio engine** (2026-11-14), by axNetwork like every event that leaves. Item: "axKit: sound as events sent over OSC".
- **The keyboard actions of the focused item as a list on one key** (2026-11-21): answered without a key of its own.
  The Context menu lists what can be done with the thing in focus, each with its key (the assistant's). Item: "axKit:
  the keyboard actions of the item in focus".
- **axList: a portable copy of a list or of all lists, and bringing one in** (2026-11-22). Item: "axList: save a
  copy of a list".
- **axList: the approval of outside reports made simpler** (2026-11-24), to discuss what felt slow first. Item:
  "axList: the approval of outside reports made simpler".
- **axList's lists on a phone**, synced by any service, with an open format anyone could write a viewer for
  (2026-11-22). Item: "axList: the lists on a phone".
- **Placeholders in a template and a form behind it** (paused 2026-11-23). Item: "Editors: placeholders to fill in a
  template".
- **The item window's file field** (proposed 2026-11-14 for earcon lists that axKit does not have; parked at
  his word): a field holding a file beside the item, opened in the axKit app for its kind or
  played in place with Enter. Item: "Item window: a file field".

## Later apps

Each would be one more app of the bundle, a window per thing worked on, added the way `adding-an-app.md` says, with
no library dependency (B-10), local first (B-15). Its data is one file of its own or a shared format (rule 6 of
`apps-of-7.md`), which a program reads as easily as the app does, and changes through the window while one is open.
The order the user set for any of them: the specification, then the
infrastructure, then the build.

- **The names of 7, one first letter each** (the maintainer's sitting of 2026-12-30, confirmed the same day as
  architectural canon; `apps-of-7.md` has each app's core features, the code it comes from and the network app by
  app; the plain renames made since 2026-12-30, the joins in step 6): axAI (every AI conversation, cloud or local,
  with the MCP tools), axBrowse, axClipboard, axData (spreadsheets, databases; local only, his word of 2026-12-31), axEdit (axDown and
  axJSON), axFile (with the media player), axGraph (mind maps, things and their links), axHelp, axInbox
  (every notification), axJournal, axKeep, axList, axMail, axNetwork, axOpen (with
  the recent files), axPlan (the calendar), axQuiz (interval practice), axRead, axSettings
  (axKit's and Windows', the programs running), axTerminal, axUtilities (helper functions alone, a value in and a
  value out; step 6),
  axVault (axPass and axTemplate), axWorkflow (with the user's own scripts and commands); X and Z with ideas (axXray, a look inside a window
  NVDA cannot read; axZip, archives), Y free; axCalc retires in step 6, once axUtilities has Calculate.
- **What is known of the apps of 7 that have no design yet:**
  - axBrowse reads a page with the reading keys of axRead.
  - axData reads a sheet, CSV and the common sheet formats, row by row and cell by cell, and changes it. A web request
    is axBrowse's, and its answer is saved as a file that axData opens. Its features are thought through with the
    maintainer before anything of it is built.
  - axGraph: the things and their links are moved through by keys, each thing with its details; later, graphs of
    numbers.
  - axUtilities, after 6, grows into a collection of single-page utilities, each started on its own from the list or a
    key of the user's: converters, number bases, simple math. Each can be offered to an AI.
  - axXray shows a window's objects and what UI Automation sees of each; later, a parser of the screen finds the
    objects of a window that is not accessible and acts on them.
  - axZip zips a folder, takes a zip apart, and reads what is inside before anything is taken out.
  - Git has no app: its GitHub side is typed in axTerminal until the return of an app for Git is designed.
- **axNetwork, the gate for every network connection** (his idea of 2026-12-30; its first form in 6, step 6,
  the gate for 7, designed with him before
  anything is built): every connection axKit makes goes through it. Only a connected app has one (rule 1 of
  `apps-of-7.md`): an AI, the web reader with its requests, mail, the update check, the report sender, the model's
  download; each one an
  entry of its list, what it reaches, which app asked, whether it is open, what has crossed; opened by the user's own
  act and shut at once by closing it; an app whose connection is shut says so. His picture: a gate in a wall, "a real world thing to help people think about their vulnerabilities". The
  Outside call comments (B-17) are the places it would hold at run time; rule 8's statement and its four documents
  change in the commit that builds it. Windows' own network settings stay in axSettings. Item: "axGate: one gate for
  every network connection of axKit" (its name axNetwork since).
- **axKeep, quick capture** (his idea of 2026-12-30, for 7): "something that acts like a simple quick capture app that
  just becomes a place to stash things like post-it notes". One key from anywhere, type or paste, Enter, and it is
  kept; the notes in one plain list, newest first, each opened, changed, moved to a list or the journal, or thrown
  away; local only, in one file of its own. Item: "axKeep: quick capture".
- **axJournal, a dated journal** (his idea of 2026-12-30, for 7): entries written and read back by date, local only,
  in one file of its own; nothing designed beyond the name. Item: "axJournal: a dated journal".
- **One window for messaging services, later work of axMail** (asked 2026-12-20 as axMessage, far future): "i am being
  locked out of my phone through complex interfaces and i would love a unified messaging app interface here"; he
  asked whether WhatsApp can run from a client of axKit's own. To verify when it is scoped: WhatsApp gives a personal
  account no interface of its own (the unofficial clients pose as a linked device, against its terms, and are a large
  cryptographic build), while mail (axMail, below), Signal through its command-line program, Telegram and Matrix
  allow a client of one's own. Each service is a network contact of his decision (rule 8), behind its one place (rule
  12). Item: "axMessage: one window for messaging services".

- **AxCryptomator** (asked 2026-10-18; no spec yet; Cryptomator is a product name too, and axVault is the name of the
  joined axPass and axTemplate, whose matter an encrypted folder is, `apps-of-7.md`): a window to unlock and lock Cryptomator vaults, since the desktop app's JavaFX window reads poorly with NVDA: a list
  of known vaults, unlock with the password asked in a notice, the unlocked vault as a drive or folder with "Open in
  axFile" on it, lock. The engine: the project's own `cryptomator-cli` as a process per vault, kept running while the
  vault is unlocked and ended to lock it; it takes the password on standard input or from a file and mounts the vault
  (WinFsp, which the desktop installer brings) or serves it on a local address. The vault format (scrypt, AES-SIV, the
  rest) is never reimplemented. To verify before the spec: the current release's Windows support and mount options,
  and how it lives beside a running desktop app. Local first (B-15): the vault's cloud copy is the user's sync client's
  business. **Asked again on 2026-12-02, as axEncrypt** ("adding axCryptomator would be a nice addition to axPass.
  maybe we call it axEncrypt"; the name is his first thought, not settled), for 7.0 or later, and with a second use:
  "an optional encryption layer for nested directory flat file data bases", so that a folder of the user's plain
  files (any folder of `Documents\axKit`) can lie inside a vault, encrypted file by file, and
  the apps read it as the plain folder it is while the vault is unlocked. axKit's own databases need no vault: each is
  one file, which may be sealed (the permissions, statement 79). To settle in its specification: whether
  the vault's password may be an entry of a database of axVault, taken at the user's word; what an app
  says when its folder is in a locked vault; and what axKit keeps outside the vault of a file inside it (recent lists,
  logs: nothing of its content). The other shape, a folder sealed as one file, was asked for too. Item: "Files: a
  password on a single file, to consider".
- **A budget, a sheet in axData** (asked 2026-12-22 as axBudget, an app of its own; since 2026-12-30 a sheet of
  axData, `apps-of-7.md`; no spec yet, he helps to write it): budgets of several accounts. His words: "i have multiple accounts and i need to track the grant and start
  amount and current amount and committed for things and then i need to know which are recurring and which are in
  which status", and "i would also want a personal budget system, but that would likely be the same in some
  configurable way just like axtask so that different budgets can have different types of metadata". A
  budget is one file, as every sheet is, with its own columns (a grant's
  budget and a personal one differ only there), and its sums are formulas of the sheet, none of axKit's own. To settle
  with him: what an account and a line are called in his work; how a
  recurring line is entered once and counted each period; whether amounts come in from a bank's or a grant office's
  file, and in which format; one currency or several. Local only, no network. Item: "axBudget: budgets of several
  accounts".
- **A REST client, in axBrowse** (asked as axHTTP): requests with a history, the reply as a transcript, a JSON body
  opened in axEdit.
  Postman and the like are web views. .NET's own HTTP client; network use only on the user's command.
- **A SQLite browser, in axData** (asked as axSQL): the tables, a query field, the result as a list read row by row with a key for the
  whole row. Windows ships SQLite (`winsqlite3.dll`), so no library.
- **axMail**, a mail reader and writer: the largest daily need and the largest build (IMAP, SMTP, OAuth sign-in for
  Gmail and Outlook), so it waits until the small apps have proved their patterns.
- **On record** (2026-10-23): **axBrowse** (asked as AxWeb), a simple browser for reading the web as a transcript of
  headings,
  links and text (the hard part is the engine: WebView2 is a web view, which B-10 rules out, so a reader over
  fetched HTML is the likely shape); **axPlan** (asked as AxCalendar), dates and reminders (shared with axList's due
  dates).
- **axPlan's first job, asked on 2026-12-03**: the time there is, beside axList's work there is. The user asks
  how many hours he can put into a project before a date and how it fits the plan, and hears the free time in
  whole blocks: seven windows of four minutes across a busy day count for nothing, a continuous morning does. The
  shape (the assistant's, not yet his decision): axList keeps the work (items, dates, estimates, the order) and the
  timeline; axPlan keeps the busy times and gives the free blocks of each day; the same timeline function then
  takes its hours from those blocks in place of the list's plain "hours a day". The smallest block that counts is
  a setting the user states and every answer repeats, never a hidden number. The busy times are typed in axPlan or
  come from a calendar file the user brings in: axPlan is local and fetches nothing (`apps-of-7.md`).
- **A plan of the day that keeps itself true, asked on 2026-12-20**: from axList's work, the practice app's items
  and whatever else has a time, a schedule and an agenda he is led through with estimated times; when something
  slips, grows or is put off, the plan is worked out again and he is asked how to order what no longer fits. All of
  it plain, deterministic code: the long-term goals he set, the time there is (axPlan's free blocks), the
  estimates, and a flag whenever the work does not fit the time, with the goals that are squeezed named, down to the
  question of which goal to drop so that the others succeed. It is what the development plan of this project does by
  hand (Order, Next step, Waits on, the releases), made a tool for any part of a life. The plan asks no AI: the user
  may send it to axAI, as any text, and
  nothing of the planning depends on it. Nothing is designed yet: the axCalendar item holds his words.
- **Not planned**: axAudio, an audio workshop, considered with the names of 7 and left out; and a full browser (a web
  view, B-10; axBrowse is a reader). A PDF reader stood here until
  2026-12-25 (Windows has no built-in way to pull text from a PDF; axRead's picture renderer reads scanned
  pages through Windows' own OCR): by his decision of that day, pulling the text of a PDF into structured
  Markdown is part of axRead ("The decisions of 2026-12-25"), decided and not
  built, its extraction the first work of 7, on the finished read-only text.
