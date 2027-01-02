# axWorkflow

What was decided for axWorkflow, the app of release 6 that does things step by step. Decided 2026-12-31 and 2027-01-01, not
built. A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules
are those of `docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench
before the build.

## What it is

- **Takes the place of** today's axWorkflow. It is the one home of commands, scripts and axList's actions that run a program:
  such an action names a workflow (the maintainer, 2026-12-31). axUtilities works something out, and axWorkflow does
  something. A workflow may call a utility, and gains no power by it.
- **Local or connected** (rules 1 and 2): local. Every command of a workflow runs in axTerminal, through the one function
  that hands it over, where it is flagged, asked and stopped by the switches (the maintainer, 2026-12-31). With the network
  switch off it is refused. The update and report requests are axNetwork's.
- **Protected or ordinary** (rules 4 and 11): protected. Whoever starts it, a run stays inside the permissions of the windows
  it acts in. The lock of a stored workflow saves only repeated questions about what they already allow.
- **Keeps** (rule 7): the workflows, in databases, each one encrypted file whose seal is the signature. There can be several.
  A program that can write files cannot change a sealed file without the key, so no signing key is kept (the maintainer,
  2026-12-25). axKit's own workflows are read-only, and a copy of one is the user's. A step that runs a script kept
  elsewhere asks at every run (the maintainer, 2026-12-31).
- **Leaves it**: a command, to axTerminal; a step, to the window it acts in; to axHelp and through the MCP, what is offered
  there (below); the built-in workflows, to axOpen's search, and never the user's own. A workflow is shared as one file.
  A plain file never runs, the user's own included: it comes in as a draft (below).
- **The hold** (rule 6): the file is held by its window while it is open, and no program ever changes a workflow in it.
- **A second start** goes to the window that is open, where the user was.

## The window

- **The whole of it**: the list has the user's own workflows, Drafts, those built into axKit, and Archived. Right shows the
  steps. Ctrl+N makes a workflow. Each step is a form, where the app and the command are chosen from lists. Ctrl+R runs it:
  the user first hears what it will do, and starts on Do not run. Escape stops it, and F8 tells how it went. The user's own
  are encrypted, so they unlock first; the built-in ones can be read without that.
- **Sections and filters** are the shared list's, as axList has them, so that the user groups and orders the workflows (the
  maintainer, 2026-12-31).
- **Deleting**: the mark "Ask for the master password before deleting" can be turned on for a workflow (`axVault.md`).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).

## A run

- **Where it runs**: in the user's real windows, behind them. Windows that a workflow opened stay open.
- **The kinds of step**, each a row of the table named below, and nothing else ever runs: Open an app. Wait. Check what
  was said. Note. Close a window it opened. Do a command. Ask for a word or a file. Call a utility. Put a text on the
  clipboard. Play a sound. Run a command line. Open a web address. Send an event to a receiver. Run a command line with a
  text filled in. Open a web address with a text filled in. Run a script kept elsewhere. Start the screen reader again.
  End the screen reader. End a process of axKit's. Delete for good.
- **The step Play a sound** plays a sound the user chose, for the user's own workflows.
- **Check what was said** reads the window's own record of what it said, never a capture of the screen reader, which hears
  every window (the assistant's).
- **The order**: a workflow goes straight on, or stops.
- **A command line** runs in axTerminal, and can be read there. Each run has a new terminal (the assistant's).
- **It can ask** for a word or a file as it runs.
- **The line of a command step** is a kept command line: only the user's own hands change it (the maintainer, 2026-12-25; bundle
  AX-11.21).
- **No workflow reads another encrypted database**, unlocked or not. A step that needs a secret stops, and the user puts it in
  with axVault's own key. No workflow answers a question for a secret beforehand (the maintainer, 2026-12-31).
- **The one exception to a window's permissions**: a workflow of the user's own may end or start again the screen reader, or end
  one of axKit's own processes. It is a grave alert at every run. No program, AI or draft may do it (the maintainer,
  2026-12-31). axWorkflow starts the screen reader again before the next step and at the end of the run, also of a run
  that failed or was stopped (the assistant's).
- **It never gets a password**, and never acts in a protected app, whichever the table of apps marks as one
  (`src/AxKit.Core/Contracts/AppTable.cs`). Where the user must do something there, it stops and says so.

## How a run starts, sounds and ends

- **Who starts one**: the user, axHelp for them, an AI, or a program a built-in workflow is offered to. Nothing else does: no
  trigger while the user is away, no command line or start argument, and no workflow starts another (the assistant's).
- **Before it starts** axKit reads the workflow. Where a step needs a permission that a window the user opened does not give,
  the run does not start, and axKit says which permission, in which window (the assistant's).
- **What is heard**: a start sound with an announcement, and an end sound with an announcement. A setting adds each step, as a
  sound or as an announcement. A failing step is said as it ends, and the end says that the run passed, or at which step
  it failed.
- **A step that fails ends the run**: the steps after it share its windows and would fail for the wrong reason. The run's
  report says which steps were done, which failed and which were not run (the assistant's).
- **Time**: a command has no limit, unless its step sets one. A check that waits has a limit of its own, 60 seconds for words
  and 10 for anything else, until the step says another (the assistant's).
- **Escape stops a run** after the step it is in, always; only a waiting step is cut short.
- **Closing axWorkflow while a workflow runs** asks: keep it running, or stop it and close. That ends only what the run
  started, and windows the user opened are never closed.

## What a step asks

Each kind of step stands on one of four levels (`src/AxKit.Core/Contracts/WorkflowStepTable.cs`, with the reason of each):

1. **Never asks**: opening an app of axKit, waiting, checking, a note, closing its own window, a command in a window of
   axKit, which stays inside that window's permissions, and playing a sound. Asking for a word or a file, which is a question
   itself, and calling a utility (the assistant's). Putting a text on the clipboard, in the user's own run (the maintainer,
   2026-12-31); in a run that an AI starts it asks every time.
2. **Asks once, then remembers it**: a command line or a web address that never changes. Changed, it asks again. "Always"
   takes the special gesture.
3. **Asks every time, in its final form**: a command line or a web address with a text filled in.
4. **Asks every time with the special gesture**, a grave alert: ending the screen reader, starting it again, ending a
   process of axKit's, and deleting for good.

- **The question stands at the step itself**, not at the start of the run. As the run reaches a command line or a web address,
  which is the only request to the network a workflow makes, the line is composed to its last form, shown whole with the
  text in it, and asked, starting on a deny. What was shown is what runs, letter for letter: nothing is filled in, worked
  out or read again after the yes. It is the same whether the text was selected, typed, or came out of an earlier step,
  and no switch of the database changes it. On No the run stops there and says which steps were done.
- **The question's text** has one thing a line: the command line once and whole, what was filled in, and how long the line is.
  So a line that is cut short or hidden in another is noticed by ear. It is made from the file as it was read for this
  run, never from an earlier reading (the assistant's).
- **Its answers** are those of every permission request (bundle AX-11.19); at levels 3 and 4 the denies and allow once alone.
- **In a run an AI starts** a remembered yes counts only while switch 5 of the database is on. Without it the question comes
  again, with the denies and the yes for that one run. A program's run never has a yes that is remembered (the
  assistant's).
- **A script kept outside the database** asks at every run, since its content can change while the workflow stays the same.
- **Events to a receiver**, the sound engine first, are a step of level 2 with its rule in release 6, and are not built: the
  sending comes after 6 with the connection to the engine. An event has a name from a fixed list, with numbers or choices
  and never free text, and goes to a receiver on this computer that was approved once; then without asking.

## What Windows does with a line and a path

Learned with today's axWorkflow, and binding for whatever judges a line or a path before it is used.

1. **A command line is cut as Windows cuts it.** A quote after a backslash, and one of two quotes side by side inside quotes,
   are characters and not ends. Where a line holds either, its words are not judged: the line is shown whole.
2. **A path judged by its text alone** is refused when it holds a colon after the drive's: Windows takes
   `home::$INDEX_ALLOCATION\x` for `home\x`.

## Accept the risks

The user may sign one workflow, and its steps then run without asking. Every step that asks does so until then.

- **The command "Accept the risks"** lists every step that would ask, with its command or its address and a plain sentence on
  what could go wrong. A part that is filled in later is named as a blank that could hold anything. The master password is
  typed at every signing.
- **The risk, said plainly**: a command line can do anything the user can do, and no question will be heard before it.
- **It holds** for that one workflow exactly as it was. Any change of its steps ends it, and the user can take it back at any
  time. It has no time limit. It is kept in the workflow's encrypted file.
- **It counts** only when the user starts the workflow, never when an AI or another program does.
- **Level 2** is covered. **Level 3** is covered only by an agreement of its own, with its own warning, given before the
  password; without it those steps alone keep asking. **Level 4** is never covered.
- **Beside the switches**: the five switches stay a whole database's, and the signature is the one thing that is one
  workflow's.
- **The assistant's readings**, the maintainer's to change: a script kept outside the database is not covered; on another
  computer, or in a file from a backup, a signature does not count; a run from axHelp is not covered.

## Databases of workflows

- **Discoverable or hidden**, set for each database, as in axVault. Discoverable: the names of its workflows are kept
  unencrypted and show in the search of Ctrl+Shift+Comma while it is locked. Hidden: only the database's own title shows
  until it is unlocked. In both the steps are encrypted, and running one asks for the master password first. A new database
  starts hidden, and making it discoverable says first that other programs can read the names on the disk (the
  assistant's). The user's own workflows stay out of axOpen either way.
- **Unlocking**: the master password is asked only after the user's own key, and typed in axWorkflow. It unlocks for this
  operation, for the session, or for one of a few times, and before it no workflow of an encrypted database runs (the
  maintainer, 2026-12-25).
- **Five switches** say what a database allows. They are set for the whole database, never for one workflow or one section;
  what one workflow alone can have is its signature, above. A switch changes nothing of what a step asks, but
  that an AI's run has the remembered yeses only with switch 5.
  All are off at first. They stand in two groups, and their words are the assistant's:

  When you run them yourself
  1. Show these workflows in axHelp's list
  2. Let axHelp suggest these workflows when they fit your question
  3. When you start one, from any search or axHelp, run it without asking

  When an AI runs them
  4. Let an AI see these workflows and ask you to run them
  5. Let an AI run these workflows without asking you

- **Who counts as the user**: a run from axHelp counts as the user's own. A run that an AI starts has the switch of its own;
  without it an AI's run always asks. Switch 3 never counts for an AI, and 5 never for the user.
- **How they hang together** (the assistant's): 5 can be turned on only while 4 is on, and goes off with it. Turning 5 on
  says the caution on AI first. 1 can be on only while the database is discoverable.
- **On another computer** the switches do not come along: they start off there.
- **To change what a workflow may do**, the user moves it to another database, and hears what that one allows as they move it
  (the assistant's). The user's own save is the consent to what they changed, so the switches stay as they are (the
  maintainer, 2026-12-31).
- **axKit's own workflows**: axHelp may run them from the start (the maintainer, 2026-12-31).

## Its MCP

One row a workflow: its name, what it does and what it takes (rule 9). A workflow is run by its name, one at a time. Its
steps are never read or changed that way (the maintainer, 2026-12-31). The rows are those of the databases with switch 4
on, and axAI then gives them to an AI.

## Drafts

An AI never changes a workflow: it hands in a draft. A shared workflow arrives as a draft too, and so does every workflow kept
as a plain file, which never runs as it is. A draft waits in a section of its own, an AI's marked as an AI's, covered by no
switch of any database and run by nothing, until the user has read what differs and every window and command it uses, and
accepts it into an encrypted database. Accepting counts as their own save (the maintainer, 2026-12-31). A utility that
somebody shares arrives as a draft in the same way (`axUtilities.md`).

## From any program

Ctrl+Shift+Comma opens a search over the user's own workflows, with the built-in ones in it too. Enter says what the workflow
does, then runs it; it asks first, as Ctrl+R does, unless switch 3 is on (the assistant's reading). While its database is
locked, the master password is asked first. Ctrl+C only copies. A key of its own for a workflow comes after release 6.

**The selected text is a variable of a workflow**, put where a step names it, and axWorkflow knows which workflows use it. It
goes along only by Shift+Enter, a press of its own. For a workflow that uses it:

1. Nothing is selected, Enter: it runs with an empty text.
2. Nothing is selected, Shift+Enter: it asks for the text in a field, then runs with it.
3. Something is selected, Enter: nothing runs, and axWorkflow says why and names Shift+Enter: "This workflow uses the
   selected text. Shift+Enter passes it on." (the words are the assistant's).
4. Something is selected, Shift+Enter: it runs with the selected text.

A workflow that does not use it runs on Enter, whatever is selected, and on Shift+Enter it says that it takes no text. The
cases are the same in axOpen's place of the workflows, and are rows of `src/AxKit.Core/Contracts/WorkflowTextTable.cs`. Text
selected in a window of a protected app is asked for first (bundle AX-8.11).

## What goes

- Workflow files in folders, which ran as plain files; old ones are not brought over.
- Open the folder, refresh, open in axJSON, and the script in axDown.
- axKit's own test scripts in the list.
- Steps that press keys, type text, choose in a menu, or branch.
- The report as a file: F8 has it until the window closes.

## Built-in workflows

All seven:

1. Find and use a workflow of axKit's.
2. Make your first workflow.
3. Put a command line into a workflow.
4. Take a workflow from somebody, and give one away.
5. Find out why a workflow stopped.
6. Let a workflow run without asking.
7. Let axHelp or an AI run a workflow by its name.

## After release 6

Workflows of the user's own that run at sign-in (the maintainer, 2026-12-25). Sending events to a receiver.
