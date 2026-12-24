# axChatCloud: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axChatCloud has 141 commands in the inventory: the 77 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 0 commands

None.

## Control: what it lets a program do, 1 command

- Bookmark this line, in the Context menu. Reach: in-window. CR-47.

## Automate: what it lets a program do, 10 commands

- Switch between the view and the field, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Conversation, in the Navigation menu. Reach: moves-him. CR-53.
- Find, in the Navigation menu. Reach: moves-him. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. CR-40.
- Latest response, in the Navigation menu. Reach: moves-him. CR-53.
- Message field, in the Navigation menu. Reach: moves-him. CR-53.
- Next bookmark, in the Navigation menu. Reach: moves-him. CR-53.
- Previous bookmark, in the Navigation menu. Reach: moves-him. CR-53.
- Hide this window, in the Session menu. Reach: moves-him. CR-46.

## Agency: what it lets a program do, 24 commands

- Send the message, a key with no menu item. Reach: another-program. Asks each time: sent-text. Open question: U-5. CR-31.
- Choose the model, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Clear the conversation, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Interrupt, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Send message, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Choose the effort, in the Claude Code menu. Reach: another-program. Asks each time: sent-text. CR-54.
- Force Claude to restart, in the Claude Code menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Copy the selection, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Quote this line in the message, in the Context menu. Reach: his-next-key, another-program. Asks each time: sent-text. CR-56.
- Command line, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Documentation, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Install or update Claude Code, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Keys, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Slash commands, in the Help, Claude Code resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Claude's question again, in the Navigation menu. Reach: moves-him, his-next-key, permissions. X-4.
- End Claude and close this window, in the Session menu. Reach: another-program, no-undo. Open question: U-7. CR-69.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- Export conversation, in the Session menu. Reach: outside-files. Asks each time: path. Open question: U-4, U-7. CR-64.
- New session, in the Session menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Open folder, in the Session menu. Reach: another-program, outside-files. Asks each time: program-start, path. Open question: U-7. CR-91.
- Open folder in new window, in the Session menu. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. Open question: U-7. CR-59.
- axFile, in the Session, Show current folder in menu. Reach: new-session. Open question: U-7. CR-49.
- axTerminal, access layer for your shell, in the Session, Show current folder in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- File Explorer, in the Session, Show current folder in menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-50.

## Admin: what no program does, 41 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- Background music on or off, a key with no menu item. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. Open question: U-5. CR-36.
- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Forget this folder's trust, in the Claude Code menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Forget this session's remembered answers, in the Claude Code menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Full permission in this folder, in the Claude Code menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Next permission mode, in the Claude Code menu. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-6.
- "Allowed without asking" when the window answers a permission question yes by itself, in the Claude Code, Announcements menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- "Claude goes on by itself" when a turn starts that you did not send, in the Claude Code, Announcements menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- "Question closed" when Claude closes one, in the Claude Code, Announcements menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Claude's own notices, such as "accept edits on", in the Claude Code, Announcements menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- A pause of 10 seconds between chords, in the Claude Code, Background work menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- A pause of 2 seconds between chords, in the Claude Code, Background work menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- A pause of 20 seconds between chords, in the Claude Code, Background work menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- A pause of 5 seconds between chords, in the Claude Code, Background work menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Play a sound when background work starts and ends, in the Claude Code, Background work menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Play a sound while background work runs, in the Claude Code, Background work menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Say background work as it starts and ends, in the Claude Code, Background work menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Go to them at once, interrupting speech, in the Claude Code, Questions menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Questions wait while I type, in the Claude Code, Questions menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Announce "Done", in the Claude Code, When Claude is done menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Flash the taskbar button, in the Claude Code, When Claude is done menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Louder alert when the window is in the background, in the Claude Code, When Claude is done menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- "Ready" when Claude starts, in the Options, Announcements menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- "Responding" and "Responding to background work" when a reply starts, in the Options, Announcements menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- "Sent" and "Queued" after a message, in the Options, Announcements menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Record raw stream, in the Options, Developer menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Say the event sources, in the Options, Developer menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Go to a question as it arrives while I read the conversation, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Keep recordings and exported conversations out of git, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Background music while Claude works, in the Options, Sounds menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Chimes: ready, sent, replying, done, question, in the Options, Sounds menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Ticks for new lines and tool calls, in the Options, Sounds menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Speak each tool call, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Speak replies: all lines, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Speak replies: first lines, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Speak replies: none, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Speak reply lines while I read the conversation, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Words that keep a reply line silent, in the Options, Speech menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Markers in the text, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Time stamps on Input and Output lines, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.

## Undecided, 1 command

- What runs in the background, in the Claude Code menu. U-2.
