# axCalc: its commands under the seven permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (Ask, the askers, the class never, the rules of the security record),
the decisions, what each word here means, the rules by their ids and the undecided questions.

axCalc has 96 commands in the inventory: the 31 of its own below, and 65 that every app has alike, which stand once in [the commands every app has](every-app.md). Its windows start with Ask off where he has set nothing: while Ask is off a program's request is refused with no alert (D11).

## Read: what "Programs may read" lets a program do, 0 commands

None.

## Edit here: what "Programs may edit here" lets a program do, 10 commands

- Clear the field, a key with no menu item. Reach: in-window. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here. Open question: U-5. CR-39.
- Answer, in the Actions menu. Reach: in-window. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here. X-1.
- Clear history, in the Actions menu. Reach: in-window. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here. CR-68.
- Clear variables, in the Actions menu. Reach: in-window. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here. CR-68.
- Copy answer, in the Actions menu. Reach: another-program. Asks each time: clipboard. Needs as well: Read. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here and Read. CR-65.
- Binary, in the Actions, Copy answer in menu. Reach: another-program. Asks each time: clipboard. Needs as well: Read. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here and Read. CR-66.
- Hexadecimal, in the Actions, Copy answer in menu. Reach: another-program. Asks each time: clipboard. Needs as well: Read. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here and Read. CR-66.
- Octal, in the Actions, Copy answer in menu. Reach: another-program. Asks each time: clipboard. Needs as well: Read. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here and Read. CR-66.
- Bookmark this line, in the Context menu. Reach: in-window. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here. CR-47.
- Copy the selection, in the Context menu. Reach: another-program. Asks each time: clipboard. Needs as well: Read. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here and Read. CR-65.

## Move my focus: what "Programs may move my focus" lets a program do, 8 commands

- Switch between the view and the field, a key with no menu item. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. Open question: U-5. CR-28.
- Variables, in the Actions menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Take this line's expression into the field, in the Context menu. Reach: moves-him, his-next-key. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. X-2.
- Find, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Next bookmark, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Previous bookmark, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.

## Send to my apps: what "Programs may send to my apps" lets a program do, 1 command

- Save history, in the Session menu. Reach: outside-files. Asks each time: file-write, path. In place of its own: the confirmation C-3 where it overwrites a file no undo brings back; where it cannot be told, the higher. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. Open question: U-4. CR-64.

## Run commands: what "Programs may run commands" lets a program do, 1 command

- Floating point explained, in the Help, Calculator resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.

## Change settings: what "Programs may change settings" lets a program do, 3 commands

- Keep history between runs, in the Options menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.
- Degrees, in the Options, Angles menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.
- Radians, in the Options, Angles menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.

## What no program does, 5 commands

No program runs these and no alert names them, whatever is on; each names its entry of the class never, and where a proved asker's exception covers that entry, its line says so.

- axKit Tools can control this app, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-5.
- Clear recent files and folders, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Keep recent files and folders, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Exit, in the Session menu. No program: N-10. Reach: no-undo. Askers: no program; a locked workflow's run with the privileges it needs, a grave alert at every run (AE-5). CR-70.

## Undecided, 3 commands

- Back: in the field, nothing to go back to, a key with no menu item. U-2.
- Answer in other bases, in the Actions menu. U-2.
- Say the last answer, in the Actions menu. U-2.
