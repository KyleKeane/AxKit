# axChatCloud: its commands under the seven permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (Ask, the askers, the class never, the rules of the security record),
the decisions, what each word here means, the rules by their ids and the undecided questions.

axChatCloud has 141 commands in the inventory: the 77 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Its windows start with Ask off where he has set nothing: while Ask is off a program's request is refused with no alert (D11).

## Read: what "Programs may read" lets a program do, 0 commands

None.

## Edit here: what "Programs may edit here" lets a program do, 2 commands

- Bookmark this line, in the Context menu. Reach: in-window. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here. CR-47.
- Copy the selection, in the Context menu. Reach: another-program. Asks each time: clipboard. Needs as well: Read. Askers: a program, a proved axHelp and a locked workflow's run, under Edit here and Read. CR-65.

## Move my focus: what "Programs may move my focus" lets a program do, 10 commands

- Switch between the view and the field, a key with no menu item. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. Open question: U-5. CR-28.
- Conversation, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Find, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-40.
- Latest response, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Message field, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Next bookmark, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Previous bookmark, in the Navigation menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-53.
- Hide this window, in the Session menu. Reach: moves-him. Askers: a program, a proved axHelp and a locked workflow's run, under Move my focus. CR-46.

## Send to my apps: what "Programs may send to my apps" lets a program do, 4 commands

- Export conversation, in the Session menu. Reach: outside-files. Asks each time: file-write, path. In place of its own: the confirmation C-3 where it overwrites a file no undo brings back; where it cannot be told, the higher. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. Open question: U-4. CR-64.
- Open folder in new window, in the Session menu. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. Needs as well: Run commands. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps and Run commands. CR-59.
- axFile, in the Session, Show current folder in menu. Reach: new-session. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps. CR-49.
- axTerminal, access layer for your shell, in the Session, Show current folder in menu. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands. In place of its own: no program, N-11 where the access layer is a protected app; where it cannot be told, the higher. Askers: a program, a proved axHelp and a locked workflow's run, under Send to my apps and Run commands. CR-58.

## Run commands: what "Programs may run commands" lets a program do, 15 commands

- Send the message, a key with no menu item. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. Open question: U-5. CR-31.
- Choose the model, in the Actions menu. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-54.
- Clear the conversation, in the Actions menu. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-54.
- Interrupt, in the Actions menu. Reach: another-program. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-104.
- Send message, in the Actions menu. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-54.
- Choose the effort, in the Claude Code menu. Reach: another-program. Asks each time: sent-text. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-54.
- Force Claude to restart, in the Claude Code menu. Reach: another-program. Asks each time: program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-57.
- Command line, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.
- Documentation, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.
- Install or update Claude Code, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.
- Keys, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.
- Slash commands, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: address, program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-61.
- New session, in the Session menu. Reach: another-program. Asks each time: program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-57.
- Open folder, in the Session menu. Reach: another-program, outside-files. Asks each time: program-start, path. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-91.
- File Explorer, in the Session, Show current folder in menu. Reach: another-program. Asks each time: program-start. Askers: a program, a proved axHelp and a locked workflow's run, under Run commands. CR-50.

## Change settings: what "Programs may change settings" lets a program do, 3 commands

- Flash the taskbar button, in the Claude Code, When Claude is done menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.
- Markers in the text, in the Options, Text menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.
- Time stamps on Input and Output lines, in the Options, Text menu. Reach: in-window. Asks each time: setting-change. Askers: a program, a proved axHelp and a locked workflow's run, under Change settings. CR-10.

## What no program does, 42 commands

No program runs these and no alert names them, whatever is on; each names its entry of the class never, and where a proved asker's exception covers that entry, its line says so.

- Background music on or off, a key with no menu item. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). Open question: U-5. CR-36.
- axKit Tools can control this app, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-5.
- Forget this folder's trust, in the Claude Code menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Forget this session's remembered answers, in the Claude Code menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-5.
- Full permission in this folder, in the Claude Code menu. No program: N-6. Reach: permissions. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-5.
- Next permission mode, in the Claude Code menu. No program: N-6. Reach: permissions, another-program. Askers: no program; a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2); a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). CR-6.
- "Allowed without asking" when the window answers a permission question yes by itself, in the Claude Code, Announcements menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- "Claude goes on by itself" when a turn starts that you did not send, in the Claude Code, Announcements menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- "Question closed" when Claude closes one, in the Claude Code, Announcements menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Claude's own notices, such as "accept edits on", in the Claude Code, Announcements menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- A pause of 10 seconds between chords, in the Claude Code, Background work menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- A pause of 2 seconds between chords, in the Claude Code, Background work menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- A pause of 20 seconds between chords, in the Claude Code, Background work menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- A pause of 5 seconds between chords, in the Claude Code, Background work menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Play a sound when background work starts and ends, in the Claude Code, Background work menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Play a sound while background work runs, in the Claude Code, Background work menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Say background work as it starts and ends, in the Claude Code, Background work menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Go to them at once, interrupting speech, in the Claude Code, Questions menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Questions wait while I type, in the Claude Code, Questions menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Announce "Done", in the Claude Code, When Claude is done menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Louder alert when the window is in the background, in the Claude Code, When Claude is done menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Quote this line in the message, in the Context menu. No program: N-14. Reach: his-next-key, another-program. Askers: his hands alone (N-14). CR-56.
- Claude's question again, in the Navigation menu. No program: N-7. Reach: moves-him, his-next-key, permissions. Askers: his hands alone (N-7). X-4.
- "Ready" when Claude starts, in the Options, Announcements menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- "Responding" and "Responding to background work" when a reply starts, in the Options, Announcements menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- "Sent" and "Queued" after a message, in the Options, Announcements menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Record raw stream, in the Options, Developer menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Say the event sources, in the Options, Developer menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Go to a question as it arrives while I read the conversation, in the Options, General menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Keep recordings and exported conversations out of git, in the Options, General menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-9.
- Background music while Claude works, in the Options, Sounds menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Chimes: ready, sent, replying, done, question, in the Options, Sounds menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Ticks for new lines and tool calls, in the Options, Sounds menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Speak each tool call, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Speak replies: all lines, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Speak replies: first lines, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Speak replies: none, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Speak reply lines while I read the conversation, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- Words that keep a reply line silent, in the Options, Speech menu. No program: N-16. Reach: permissions. Askers: his hands alone (N-16). CR-8.
- End Claude and close this window, in the Session menu. No program: N-10. Reach: no-undo. Askers: no program; a locked workflow's run with the privileges it needs, a grave alert at every run (AE-5). CR-70.
- Exit, in the Session menu. No program: N-10. Reach: no-undo. Askers: no program; a locked workflow's run with the privileges it needs, a grave alert at every run (AE-5). CR-70.

## Undecided, 1 command

- What runs in the background, in the Claude Code menu. U-2.
