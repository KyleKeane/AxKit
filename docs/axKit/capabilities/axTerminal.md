# axTerminal: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axTerminal has 115 commands in the inventory: the 51 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 0 commands

None.

## Control: what it lets a program do, 1 command

- Bookmark this line, in the Context menu. Reach: in-window. CR-47.

## Automate: what it lets a program do, 10 commands

- Switch between the view and the field, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Recent commands, in the Actions menu. Reach: moves-him. CR-53.
- Command field, in the Navigation menu. Reach: moves-him. CR-53.
- Find, in the Navigation menu. Reach: moves-him. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. CR-40.
- Latest output, in the Navigation menu. Reach: moves-him. CR-53.
- Next bookmark, in the Navigation menu. Reach: moves-him. CR-53.
- Previous bookmark, in the Navigation menu. Reach: moves-him. CR-53.
- Terminal, in the Navigation menu. Reach: moves-him. CR-53.

## Agency: what it lets a program do, 20 commands

- Send the command, a key with no menu item. Reach: another-program. Asks each time: sent-text. Open question: U-5. CR-31.
- Interrupt, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Send Escape, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Send without recording, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Ctrl+D (end of input), in the Actions, Send key menu. Reach: another-program. Asks each time: sent-text. CR-55.
- Down, in the Actions, Send key menu. Reach: another-program. Asks each time: sent-text. CR-55.
- Up, in the Actions, Send key menu. Reach: another-program. Asks each time: sent-text. CR-55.
- Copy the selection, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Copy this line into the command field, in the Context menu. Reach: his-next-key, another-program. Asks each time: sent-text. CR-56.
- Bash manual, in the Help, Shell resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- PowerShell documentation, in the Help, Shell resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Windows Terminal shell integration (the marks), in the Help, Shell resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Clear transcript, in the Session menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- Export transcript, in the Session menu. Reach: outside-files. Asks each time: path. Open question: U-4, U-7. CR-64.
- New session, in the Session menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Restart shell, in the Session menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- axChatCloud, access layer for Claude Code, in the Session, Show current folder in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axFile, in the Session, Show current folder in menu. Reach: new-session. Open question: U-7. CR-49.
- File Explorer, in the Session, Show current folder in menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-50.

## Admin: what no program does, 18 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- Background music on or off, a key with no menu item. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. Open question: U-5. CR-36.
- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Record raw stream, in the Options, Developer menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Go to a question as it arrives while I read the terminal, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Background music while a command runs, in the Options, Sounds menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Chimes: ready, sent, done, question, in the Options, Sounds menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Ticks for new lines, in the Options, Sounds menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Say when a program asks, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Speak output: all lines, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Speak output: none, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Markers in the text, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Time stamps on Input and Output lines, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Announce "Done", in the Options, When a command is done menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Flash the taskbar button, in the Options, When a command is done menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Louder alert when the window is in the background, in the Options, When a command is done menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Add a shell, in the Session menu. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-11.
- Custom shell, in the Session menu. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-11.

## Undecided, 2 commands

- What is running, in the Actions menu. U-2.
- Say current folder, in the Session menu. U-2.
