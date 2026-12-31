# axWorkflow user guide

axWorkflow shows workflows: lists of steps that drive axKit's windows, such as "press F1, then expect
Command palette to be said". Its first workflows are the automated checks of every axKit app, so that you can read
what each check does, step by step. It is part of axKit, a bundle of apps for people who use a screen reader; it was
built for and with NVDA. This version views the workflows and runs them; changing them comes later.

## Install

axWorkflow is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry
`axKit axWorkflow` and a console command `axWorkflow`. Any axKit window starts one too: Alt+K, Apps,
axWorkflow.

## Start

- Console: `axWorkflow C:\path\to\a\folder`, or the Start menu entry and then Ctrl+O to choose the folder. axKit's
  own checks are the folder `tests\scripts` of its repository. axWorkflow opens the folder again at the next start.
- The window is two panes, as axList's: the navigator on the left, the detail pane on the right, and a status bar.
  The focus starts in the navigator.

## The folder

The navigator lists the folder's folders first, then its workflows: "axDown, folder, 7 workflows", "01-start,
workflow, 42 steps". Right or Enter goes into a folder or a workflow; Left or Backspace comes back up. Type the start
of a name to jump to it.

## A workflow's steps

Inside a workflow, each row is one step, numbered, in the order it runs, as a sentence:

- "3. Press F1"
- "4. Expect said: Command palette"
- "5. Expect said: trust, may not come, then 2 steps"
- "5.1 then: Wait 1.5 seconds"
- "Note: 2.2 The trust question may come." A note is a sentence for the reader, never run.

After the sentence come small marks:

- **may not come** (for an expectation) or **goes on if it fails**: a failure here does not stop the workflow.
- **reports**: the step has its own message for when it fails.
- **then 2 steps**: steps that run only when this one passed. They follow right after it, numbered under it, 5.1 and
  5.2, and start with "then".
- **otherwise 1 step**: steps that run only when this one failed, the same way.

Tab or Enter on a step goes to its details: its number, what it does, each of its values (the keys, the text), what
happens when it fails, what it reports, its blocks, its note, and the line of the file it comes from. Escape or Tab
goes back. F7 on a step or a workflow, in the list, reads it and every line of its details at once; in the
details it reads the line you are on.

## Running workflows

Ctrl+R inside a workflow runs it; Ctrl+R in a folder runs every workflow of that folder, one after another (not the folders
inside it). To run only some of them, select them first: Space selects the workflow you are on, Shift+Down and
Shift+Up select as you move (a folder is not selected, and says so), Ctrl+A selects all, and Ctrl+R then runs the selected ones, "Running 2 selected workflows".
The selection stays after the run; Escape gives it up. The axKit windows of a run open on a desktop of their own: they never come to the front, never take your
keyboard and play no sound, so you can go on working, in axWorkflow or anywhere else. Each workflow gets fresh
windows with settings of their own, never yours, and its steps that make files and folders make them in a folder of
the run's own: a workflow with such a step that writes anywhere else cannot run from the window. A step's row says
what the run will play: in a workflow file a step is played by the values its kind of step takes, and one that holds
any other value cannot run, "This workflow cannot run: step 3 has a value its step does not take: to".

A workflow's `run` steps are different: their command lines run through Windows' command prompt on your own
computer, with your files, as if you typed them. So before a run with one, a notice titled "Run this workflow?" names
them, each on a line of its own: "This workflow runs 1 command on your computer.", then "The command, in the
workflow's own text, on the next line, 8 characters long:", then the line "git init", then "Run it?". Cancel is the default, so Enter
and Escape both decline and you hear "Not run"; Alt+R, or Tab to Run and Enter, runs it, and only then is
"Running ..." said. The command lines are named as they will run, with the run's own folder called "the run's
folder".

The same notice comes for a workflow that writes the settings its windows start with. The windows of a run keep
their settings, and what they were told yes to, in a folder named home inside the run's own folder. A step that
makes a file there prepares a window before it opens: it can settle beforehand what the window would ask, or name a
program the window then starts. So the notice names each such file, by its place under that folder and never by what
is in it: "This workflow writes settings its windows start with, in 1 place.", "The place written, in the workflow's
own text, on the next line, 18 characters long:", the line "AxKit\consent.json", then "Such settings can settle beforehand what a window
would ask, or name a program the window starts. What a window of the run asks, it asks on the run's desktop, where
you do not hear it and the workflow's keys answer it." and "Run it?". Many of axKit's own checks prepare their
windows this way, so you will meet it when you run them; Cancel is the default here too.

It comes as well for a workflow that starts a window with a program of its own choosing, or on those settings. A
step can start axChatCloud's window with `--claude` and a program, and the window runs that program; in a run the
program may be one the workflow itself wrote into the run's folder a step earlier. And a window opened on a file
under the home folder can change it with its own keys. The notice names each such step as it will play: "It starts a
window with a program the workflow chooses, or on the settings its windows start with, in 1 start line.", "The start
line, in the workflow's own text, on the next line, 52 characters long:", the step's line, then "Such a window runs that program on your
computer, or can change those settings.". axKit's own checks of axChatCloud start it with a stand-in this way, so you
will meet it there.

And it comes for a workflow that starts a window told to write a file outside the run's folder. axChatCloud's
window, started with `--record` and a path, makes that file new as it opens, over what is there, with no key pressed
and no question. The notice names each such path: "It starts a window told to write 1 file outside the run's
folder.", "The file a started window writes, in the workflow's own text, on the next line, 16 characters long:", the
path, then "A
window told so makes the file, and an index beside it, new as it opens, over what is there.". A recording kept in
the run's own folder is not asked about.

A workflow whose `# Needs:` line makes it a live run (below) is asked about too: "It is a live run.", and before
"Run it?", "A live run is asked for by a Needs line: its windows may start the real Claude Code, not only the
stand-in, and may install a program or an update.".

The notice's first line is axKit's own and says everything the notice is about, with how many of each: for
example "This workflow runs 2 commands on your computer. It writes settings its windows start with, in 1 place. It
is a live run.". Only then come the lists, so a very long command never stands before what you need to know.

What the notice names in its lists is the workflow's own text, not axKit's. Each name is on one line, and the line
before says how many such lines follow, so a name written to sound like part of the question is still counted as the
workflow's. That line also says how many characters each of them has, so that you know where the workflow's text
ends even when a long line wraps: "The command, in the workflow's own text, on the next line, 412 characters long:",
or for several, "The 3 commands, in the workflow's own text, on the next 3 lines, of 412, 8 and 35 characters:". A
character that would not be seen or
heard, a line break among them, is written as its code, such as ‹U+000A›, and a very long name of a file is cut,
with its length said.

No notice does not mean that no program runs: a workflow presses keys in windows, and a window can start a program
with no step that says so. And a window of a run asks its own questions on the run's desktop, where the workflow's
keys answer them and you never hear them: axMCP opened on a folder with its `.mcp.json`, an axList list's action, a
workflow run inside the run.

A workflow cannot use a sensitive app: axClipboard, axPass or axChatLocal, the apps whose windows hold your clipboard's
history, your passwords or a private conversation. A workflow whose steps start one, or whose commands name one,
cannot run from the window, and nothing of it runs, not even the steps before: Ctrl+R says "This workflow cannot run:
it opens axPass, a sensitive app. Workflows cannot use sensitive apps yet.", and its details say the same after
"Cannot run". When a step opens one in a way that cannot be read before the run, such as a key that opens axPass, no
step of the workflow reaches that window. The run stops at a step that would take the window, saying "This workflow
stops here: this step uses axPass, a sensitive app. Workflows cannot use sensitive apps yet.", and the window closes;
otherwise it closes when the run ends. A program that a workflow starts, by a `run` step or by a command typed into
axTerminal, is not part of the run, and what it opens takes no step of the workflow.

Unless a workflow's `# Needs:` line names Claude Code signed in, the network or GitHub, its windows start only a
stand-in of Claude Code, never the real one, and refuse Install it now, Check for updates and the update, and the
workflow fails at the step that asked; a command it runs or types into axTerminal is not stopped by this.

These guards catch slips; they do not make a workflow safe. A workflow drives axKit's windows, and those
reach what you can: it can open one of your files in axDown and save it changed, use axFile's operations, or type a
command into axTerminal, without a question. A workflow is a program: run only workflows you wrote or trust.

While steps pass, nothing is said. A step that fails is said as it ends, with what was expected and what the run saw:
"Step 2 failed: Expect the focus: Nothing like this. Not within 10 s; seen: ...". When a workflow ends you hear one
line, "01-passes passed, 4 steps" or "02-fails failed at step 2", and after a folder's run, "Run finished: 3 of 5
workflows passed, 1 failed, 1 could not run". A folder's run you stop says where it stopped and how many it did not
reach: "Run stopped at 03-waits: 1 passed, 1 failed, 3 not run".

Afterwards the rows say how the last run went: "02-fails, workflow, 3 steps, failed at step 2", and inside it the step
that failed ends with "failed". Tab on either gives "Last run:" with what the run saw. Escape during a run stops it
after the step going on ("03-waits stopped"; a wait step ends at once), from either pane; closing the window stops it the same way, and its run's
windows are gone within half a minute.

F8 on a workflow, or inside one, shows the report of its last run: how it ended, then every step played with what
the runner saw ("ok  3: ..." or "FAIL 4: ...  -> ...", numbered by the line of the script's file, not by step), and the timeline of what the run's windows said and where the
focus went. It is a text: the arrows read it, Ctrl+F finds in it and Escape closes it. The reports are kept until the
window closes.

A workflow this version cannot run says why when you press Ctrl+R, for example one with "otherwise" steps; its details
say "Cannot run". So does one with a step whose number is not one, such as "wait 2s", and one that opens a sensitive app. The checks that need NVDA listening run only in the NVDA pass, not from the window.

## Keys

- Ctrl+O: open a folder of workflows.
- Ctrl+J: the workflow's file as text, a script in axDown, a workflow file in axJSON.
- Ctrl+R or Ctrl+Enter: run the workflow, or every workflow of the folder, or the selected ones. Escape during a run: stop it.
- Space: select a workflow of a folder, or deselect it. Ctrl+A: select all. Ctrl+Shift+A, or Escape while nothing runs: deselect all.
- F8: the report of the last run.
- F7: read in full the workflow or step you are on.
- F5, or Session, Refresh: read the folder or the workflow again, after the file changed.
- F1, or Ctrl+Comma: the command palette. With nothing typed it lists a short section, "How the keys go", on the
  rules of the keys, then every key and command of the window; type part of a command's name to find it, and Enter
  runs it. Help, Keyboard shortcuts shows the same keys as a text.
- Ctrl+N, F2, Delete and the other keys that change items in axList say "This version views and runs the workflows;
  changing them comes later".

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Exit (Alt+F4); Open a folder of workflows (Ctrl+O); Refresh (F5).
- **Actions**: Deselect all (Ctrl+Shift+A); Run (Ctrl+R); Select all (Ctrl+A); The last run's report (F8).
- **Navigation**: Nothing to move to here yet.
- **Context**: Open (Enter); Read in full (F7); Select or deselect (Space); Select to here (Shift+Space); The workflow's file as text (Ctrl+J).
- **Options**: Check for updates at start; Clear recent files and folders; Edit app keys file; Filter; Keep a log of events; Keep recent files and folders; Open the sounds folder; Say why a command is refused; Word said before a question; Developer (Detailed log, Open settings file); Sort by (Name, The list's own order); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Sound on opening a window, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Enter (Change the field); Space (Check the field); Ctrl+Delete (Clear the filter); Delete (Delete); Ctrl+F (Find in the list); F3 (Find next); Shift+F3 (Find previous); Ctrl+Page Up (First item of the section); Right (Into the list); Ctrl+Page Down (Last item of the section); Alt+Down (Move the item down); Alt+Page Down (Move the item to the bottom of its section); Alt+Page Up (Move the item to the top of its section); Alt+Up (Move the item up); Shift+Alt+Down (Move the section down); Shift+Alt+Page Up (Move the section first); Shift+Alt+Page Down (Move the section last); Shift+Alt+Up (Move the section up); Ctrl+N (New item); Ctrl+Shift+N (New list); Ctrl+Shift+Down (Next section); Ctrl+Shift+Up (Previous section); F2 (Rename); Shift+Home (Select to the first workflow); Shift+End (Select to the last workflow); Shift+Down (Select to the next workflow); Shift+Up (Select to the previous workflow); Ctrl+Tab (Switch between the navigator and the detail pane); Shift+F10 (The Context menu); Shift+F10 (The field's menu); Right (The next value of the field); Left (The previous value of the field); Tab (To the detail pane); Tab (To the navigator); Ctrl+Z (Undo); Left (Up a level).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## The files

A workflow is a `.workflow.json` file, or one of the scripts the checks use today (a `.txt` file, one step per line),
read as a workflow. The format is in `docs/axWorkflow/SPEC.md` section 3.

## Settings

Options, Text sets the font and its size; Options, Check for updates at start, the update check.

## Updates

One update brings every app of axKit up to date. axWorkflow asks for a newer axKit when it starts, unless Options, Check for updates at start is off (one switch for every app; the Microsoft Store's copy has none, since the Store updates it), and offers it in a notice where Enter and Escape keep the version you have; Help, Check for updates asks at any time.

## If something goes wrong

Help, Diagnostics, Copy diagnostics copies what helps a bug report; F4 sends a report.

## Filter and sort

Options, Filter (Alt+O, then F) shows only what has a text in its name: type part of a name, Enter, and the list holds only those rows and says so in its name, "Home, 4 items, filter tap, 1 shown". An empty text clears the filter, and so does Ctrl+Delete in the list; going into another list drops it. Options, Sort by puts the list in the order of its names, or back in its own order. Both are the same in every list of axKit's navigators, and neither changes anything that is stored.

## About axWorkflow

axWorkflow is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`).

## Disclaimer

axWorkflow comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence).
