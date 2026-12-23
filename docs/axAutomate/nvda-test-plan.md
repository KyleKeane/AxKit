# axAutomate NVDA test plan

Run with NVDA before a release, after `.\run.ps1 -App automate`, on the repository's
`tests\scripts` folder. Every step says what NVDA should read; a step that reads differently is a defect. The
specification is `docs/axAutomate/SPEC.md` (AU-n.m). `tests/scripts/axAutomate/01-start.txt` runs sections 1 to 3 on
a small folder of its own.

## 1. The folder (AU-4.1, AU-4.2, AU-6a.1)

1. `axAutomate <repository>\tests\scripts`: the title "scripts, axAutomate, <repository>\tests\scripts (axKit Tools: none) window", then "scripts, 0 workflows, 18
   folders" and the first row, "axAutomate, folder, 1 workflow". Nothing else is spoken.
2. Down and Up move through the folders; type "axd": "axDown, folder, ...".
3. Help, Keyboard shortcuts: the keyboard shortcuts as a notice; Escape closes it and the navigator has the focus
   again. F1: the command palette, Down reads the rules of the keys line by line; Escape.

## 2. A workflow (AU-4.2, AU-D5)

1. Right on axHelp: "axHelp, 1 workflow, 0 folders, 01-start, workflow, N steps".
2. Enter: "01-start, N steps, 1. Make the file home\AxKit\axHelp.json".
3. Down through the rows: notes read "Note: ...", steps "N. Press Enter", the trust step "Expect said: trust, may not
   come, then 2 steps", then "N.1 then: Wait 1.5 seconds" and "N.2 then: Press Enter".
4. Left: back in axHelp's folder, 01-start selected. Left again: the top folder, axHelp selected.

## 3. A step's details and the refusals (AU-4.3, AU-6a.2)

1. On a step, Tab: "Step N" and its lines: Does, its values, On failure, Report, the line of the file. Right and Left on a line: the edge sound, the focus still in the pane.
2. F7 there reads the line you are on. Escape: back to the navigator, the step selected; F7 there reads the step and every line of its details, one after another.
3. Delete, Ctrl+N, F2: the refused sound, then "This version views and runs the workflows; changing them comes later".
4. Ctrl+J on a workflow: axDown opens the script.

## 4. Another folder (AU-6a.1)

1. Ctrl+O: Windows' folder picker; choose another folder: its name and first row are read.
2. Alt+F4, start axAutomate with no folder: the folder chosen last opens.

## 5. Running (AU-4.4, AU-4.5, AU-5.3)

`tests/scripts/axAutomate/02-run.txt` runs steps 1 to 4 and 6 to 7b on small folders of its own, inside the runner's own
desktop; the window's run starts a further desktop of its own there, which works (checked 2026-11-11).

1. In a folder of workflows, Ctrl+R: "Running N workflows; Escape stops the run". Nothing is said while steps pass; a
   failing step as it ends, "Step 2 failed: Expect the focus: ... Not within 10 s; seen: ..."; one line at each
   workflow's end, "01-passes passed, 4 steps", "02-fails failed at step 2", "Later cannot run: ..."; then "Run
   finished: 3 of 6 workflows passed, 1 failed, 2 could not run". The keyboard stays in axAutomate: no window comes
   to the front, and arrows move through the rows during the run.
2. The rows read "..., passed", "..., failed at step 2", "..., cannot run"; Tab on the failed one: "Last run: failed
   at step 2. ..." with what the runner saw.
3. Right into the failed workflow: its step reads "2. Expect the focus: ..., failed"; Tab, Down: "Last run: failed.
   ...".
4. Inside a workflow, Ctrl+R: "Running 03-waits; Escape stops it"; Escape at once: "Stopping after the current step",
   then "03-waits stopped". On a workflow that cannot run, Ctrl+R: "This workflow cannot run: ...". The Actions menu:
   Run unavailable on it; Stop the run unavailable when nothing runs.
4a. The selected workflows (AU-4.4a): in a folder, Space on a workflow: "Selected", the row reads ", selected"; End,
   Space on another: "Selected, 2 selected". Ctrl+R: "Running 2 selected workflows; Escape stops the run", and only those
   two run. Escape after the run: "None selected". Space on a folder: the refused sound and "Workflows are selected, not folders: Right goes into this one"; on a step: the refused sound and "Nothing to select here". In a folder that holds two folders, Shift+Down on the first: the refused sound and those words, the focus staying on the first folder.
5. By ear (the script cannot): during a folder run of `tests\scripts\axDown`, work in another program: no axKit
   window of the run appears, takes the focus or plays a sound (a workflow's `run` step is a command on your own
   desktop, step 6); Alt+F4 on axAutomate during a run closes the window, and Task
   Manager shows the run's AxKit.exe processes gone within half a minute (checked by a scratch script 2026-11-11); no
   window of a run takes the focus from you, even one that opens a page or Explorer (none is handed the foreground).
6. In a folder whose workflow has a `run` step (`run echo one`), go into it, Ctrl+R: the notice titled "Run this
   workflow?" ("Run these workflows?" at a folder's level), its text "This workflow runs 1 command on your computer.",
   then "The command, in the workflow's own text, on the next line, 8 characters long:", then the line "echo one", then "Run it?", each
   on a line of its own, and nothing about running before it; Cancel the default: Enter says
   "Not run" alone and the row has no outcome. Ctrl+R again, Alt+R: "Running 07-commands; Escape stops it", and the run
   ends "... passed". A step `run echo a \u003e {temp}\b.txt` is named "echo a > the run's folder\b.txt".
7. A workflow whose `file` step names `..\x.md` or a full path: its details say "Cannot run: step N writes outside the
   run's folder: ..."; Ctrl+R says "This workflow cannot run: ..." and nothing is written.
7a. A workflow with no `run` step whose `file` step writes under `home\` (`file home\AxKit\axDown.json {}`), go into
   it, Ctrl+R: the notice "Run this workflow?", its lines "This workflow writes settings its windows start with, in 1
   place.", "The place written, in the workflow's own text, on the next line, 17 characters long:", "AxKit\axDown.json", "Such settings
   can settle beforehand what a window would ask, or name a program the window starts. What a window of the run
   asks, it asks on the run's desktop, where you do not hear it and the workflow's keys answer it.", "Run it?", the
   file named by its
   place and nothing of its text; Cancel the default: Enter says "Not run" alone. Ctrl+R again, Tab to Run, Space:
   "Running 09-settings; Escape stops it", and the run ends "... passed".
7b. A workflow with no `run` step whose start line names a program (`file claude.cmd @echo off`, then `start chatcloud
   --claude {temp}\claude.cmd`), go into it, Ctrl+R: the notice "Run this workflow?", its lines "This workflow starts
   a window with a program the workflow chooses, or on the settings its windows start with, in 1 start line.", "The
   start line, in the workflow's own text, on the next line, 52 characters long:", "start chatcloud --claude the run's
   folder\claude.cmd", "Such a window runs that
   program on your computer, or can change those settings.", "Run it?"; Enter says "Not run" alone. A workflow whose
   `# Needs:` line names Claude Code signed in says "It is a live run." in the first line and adds, before "Run
   it?", "A live run is asked for by a Needs line: its windows may start the real Claude Code, not only the
   stand-in, and may install a program or an update." (by ear, with a workflow of your own: the script cannot run
   live). By ear as well, with a workflow of your own that holds a `run` step with a very long command, a `file`
   step under `home\` and a start line with `--record` and a path outside the run's folder: the first line names
   all three kinds with their counts before any of the workflow's text, the line before each list says how many
   characters its line has ("... on the next line, N characters long:"), and the record's path is named after
   "The file a started window writes, in the workflow's own text, on the next line, N characters long:".
8. After a run, on the failed workflow's row, F8: the notice "Report of 02-fails", its text first "02-fails failed at step 2.", then the lines played ("ok  1: ...", "FAIL 2: ...  -> ...") and the timeline; Down reads line by line, Ctrl+F finds a word in it, Escape closes it and the focus is back on the row. Inside a passed workflow, F8: its report, ending with the timeline. On a workflow not run yet: "No report yet: Ctrl+R runs the workflow". The Actions menu holds "The last run's report" with F8, and Run with Ctrl+R.
