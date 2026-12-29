# axTerminal: its commands under the seven permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (Ask, the askers, the class never, the rules of the security record),
the decisions, what each word here means, the rules by their ids and the undecided questions.

axTerminal has 118 commands in the inventory: the 53 of its own below, and 65 that every app has alike, which stand once in [the commands every app has](every-app.md). Its windows start with Ask off where he has set nothing: while Ask is off a program's request is refused with no alert (D11).

## Read: what "Programs may read" lets a program do, 0 commands

None.

## Edit here: what "Programs may edit here" lets a program do, 3 commands

- Bookmark this line, in the Context menu. Reach: in-window. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here. CR-47.
- Copy the selection, in the Context menu. Reach: another-program. Asks each time: clipboard. Needs as well: Read. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here and Read. CR-65.
- Clear transcript, in the Session menu. Reach: in-window. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here. CR-68.

## Move my focus: what "Programs may move my focus" lets a program do, 10 commands

- Switch between the view and the field, a key with no menu item. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. Open question: U-5. CR-28.
- Recent commands, in the Actions menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Command field, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Find, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Latest output, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Next bookmark, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Previous bookmark, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Terminal, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.

## Send to my apps: what "Programs may send to my apps" lets a program do, 3 commands

- Export transcript, in the Session menu. Reach: outside-files. Asks each time: file-write, path. In place of its own: the confirmation C-3 where it overwrites a file no undo brings back; where it cannot be told, the higher. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. Open question: U-4. CR-64.
- axChatCloud, access layer for Claude Code, in the Session, Show current folder in menu. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands. In place of its own: no program, N-11 where the access layer is a protected app; where it cannot be told, the higher. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps and Run commands. CR-58.
- axFile, in the Session, Show current folder in menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. CR-49.

## Run commands: what "Programs may run commands" lets a program do, 13 commands

- Send the command, a key with no menu item. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. Open question: U-5. CR-31.
- Interrupt, in the Actions menu. Reach: another-program. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-104.
- Send Escape, in the Actions menu. Reach: another-program. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-104.
- Send without recording, in the Actions menu. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-54.
- Ctrl+D (end of input), in the Actions, Send key menu. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-55.
- Down, in the Actions, Send key menu. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-55.
- Up, in the Actions, Send key menu. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-55.
- Bash manual, in the Help, Shell resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.
- PowerShell documentation, in the Help, Shell resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.
- Windows Terminal shell integration (the marks), in the Help, Shell resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.
- New session, in the Session menu. Reach: another-program. Asks each time: program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-57.
- Restart shell, in the Session menu. Reach: another-program. Asks each time: program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-57.
- File Explorer, in the Session, Show current folder in menu. Reach: another-program. Asks each time: program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-50.

## Change settings: what "Programs may change settings" lets a program do, 3 commands

- Markers in the text, in the Options, Text menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.
- Time stamps on Input and Output lines, in the Options, Text menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.
- Flash the taskbar button, in the Options, When a command is done menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.

## What no program does, 19 commands

No program runs these and no alert names them, whatever is on; each names its entry of the class never, and where a proved asker's exception covers that entry, its line says so.

- Background music on or off, a key with no menu item. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). Open question: U-5. CR-36.
- axKit Tools can control this app, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-5.
- Copy this line into the command field, in the Context menu. No program: N-14. Reach: his-next-key, another-program. Askers: his hands alone (N-14). CR-56.
- Clear recent files and folders, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Keep recent files and folders, in the Options menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Record raw stream, in the Options, Developer menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Go to a question as it arrives while I read the terminal, in the Options, General menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Background music while a command runs, in the Options, Sounds menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Chimes: ready, sent, done, question, in the Options, Sounds menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Ticks for new lines, in the Options, Sounds menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Say when a program asks, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Speak output: all lines, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Speak output: none, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Announce "Done", in the Options, When a command is done menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Louder alert when the window is in the background, in the Options, When a command is done menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Add a shell, in the Session menu. No program: N-16. Reach: permissions, another-program. Askers: his hands alone (N-16). CR-11.
- Custom shell, in the Session menu. No program: N-16. Reach: permissions, another-program. Askers: his hands alone (N-16). CR-11.
- Exit, in the Session menu. No program: N-10. Reach: no-undo. Askers: no program; a locked workflow's run with the privileges it needs, a grave alert at every run (AE-5). CR-70.

## Undecided, 2 commands

- What is running, in the Actions menu. U-2.
- Say current folder, in the Session menu. U-2.
