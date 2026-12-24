# axMedia: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axMedia has 127 commands in the inventory: the 63 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 1 command

- Queue is empty, in the Context menu. Reach: in-window. CR-1.

## Control: what it lets a program do, 8 commands

- Move the item down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the bottom of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the top of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section first, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section last, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.

## Automate: what it lets a program do, 15 commands

- Back to the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Clear the filter, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find in the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find next, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find previous, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- First item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Into the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Next section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Previous section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The Context menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Up a level, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Filter, in the Options menu. Reach: moves-him. CR-7.
- Add files, in the Session menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-52.
- Add folder, in the Session menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-52.

## Agency: what it lets a program do, 21 commands

- Delete, a key with no menu item. Reach: no-undo. Open question: U-5, U-7, U-10. CR-30.
- Select or deselect, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to here, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to the first file, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the last file, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the next file, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the previous file, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Deselect all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Remove, in the Context menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Select or deselect, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select to here, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Formats Windows plays, at Microsoft, in the Help, Media resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Free codecs in the Microsoft Store, in the Help, Media resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Clear queue, in the Session menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- New window, in the Session menu. Reach: new-session. Open question: U-7. CR-49.
- axChatCloud, access layer for Claude Code, in the Session, Show current file in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axFile, in the Session, Show current file in menu. Reach: new-session. Open question: U-7. CR-49.
- axTerminal, access layer for your shell, in the Session, Show current file in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- File Explorer, in the Session, Show current file in menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-50.

## Admin: what no program does, 8 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- Faster, in the Actions menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Normal speed, in the Actions menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Slower, in the Actions menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Say each file as it starts, in the Options menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Name, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- The order added, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.

## Undecided, 10 commands

- Open, a key with no menu item. U-2.
- Back 15 seconds, in the Actions menu. U-2.
- Forward 15 seconds, in the Actions menu. U-2.
- Play, pause or resume, in the Actions menu. U-2.
- What is playing, in the Actions menu. U-2.
- Information, in the Context menu. U-2.
- Play, in the Context menu. U-2.
- Go to time, in the Navigation menu. U-2.
- Next file, in the Navigation menu. U-2.
- Previous file, in the Navigation menu. U-2.
