# axPass: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axPass has 146 commands in the inventory: the 82 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). A sensitive app: it starts every session refusing requests from outside and is opened to a program only by his own hands, for the session, through its own form, which has no Admin row; no program and no step of a workflow lifts the refusal (D8, D10, D17, D21). So nothing below is reached by a program until he has opened the window to requests himself.

## Read: what it lets a program do, 2 commands

- This app is sensitive: its door to axKit Tools is in the Session menu, in the axKit, axKit Tools menu. Reach: in-window. CR-3.
- Nothing to move to here yet, in the Navigation menu. Reach: in-window. CR-1.

## Control: what it lets a program do, 8 commands

- Move the item down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the bottom of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the top of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section first, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section last, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.

## Automate: what it lets a program do, 23 commands

- Clear the filter, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find in the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find next, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find previous, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- First item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Into the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Next section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Open, a key with no menu item. Reach: moves-him. CR-26, as CR-53.
- Previous section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Read in full, a key with no menu item. Reach: moves-him. CR-26, as CR-42.
- Switch between the navigator and the detail pane, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The Context menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The field's menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- To the detail pane, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- To the navigator, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Up a level, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Lock, in the Actions menu. Reach: moves-him. CR-46.
- Open, in the Context menu. Reach: moves-him. CR-53.
- Open its fields, in the Context menu. Reach: moves-him. CR-53.
- Read in full, in the Context menu. Reach: moves-him. CR-42.
- Filter, in the Options menu. Reach: moves-him. CR-7.
- Open database, in the Session menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-52.

## Agency: what it lets a program do, 36 commands

- Ask about this window, a key with no menu item. Reach: new-session, another-program, network. Asks each time: program-start. Its alert says as well: What this window shows leaves this computer: it is handed to Claude Code, which sends it on. Open question: U-7. CR-26, as CR-16.
- Change the field, a key with no menu item. Reach: another-program, outside-files. Open question: U-5, U-7, U-10. X-9.
- Check the field, a key with no menu item. Reach: another-program, outside-files. Open question: U-5, U-7, U-10. X-9.
- Delete, a key with no menu item. Reach: no-undo. Open question: U-5, U-7, U-10. CR-30.
- Deselect all, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- New item, a key with no menu item. Reach: another-program, outside-files. Open question: U-5, U-7, U-10. X-9.
- New list, a key with no menu item. Reach: another-program, outside-files. Open question: U-5, U-7, U-10. X-9.
- Rename, a key with no menu item. Reach: another-program, outside-files. Open question: U-7, U-10. CR-26, as CR-72.
- Select all, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select or deselect, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to here, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to the first entry, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the last entry, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the next entry, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the previous entry, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- The next value of the field, a key with no menu item. Reach: another-program, outside-files. Open question: U-5, U-7, U-10. X-9.
- The previous value of the field, a key with no menu item. Reach: another-program, outside-files. Open question: U-5, U-7, U-10. X-9.
- Undo, a key with no menu item. Reach: no-undo. Open question: U-7, U-10. CR-26, as CR-68.
- Deselect all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- New entry, in the Actions menu. Reach: another-program, outside-files. Open question: U-7, U-10. CR-72.
- New group, in the Actions menu. Reach: another-program, outside-files. Open question: U-7, U-10. CR-72.
- Select all entries, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Undo, in the Actions menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Move to a group, in the Context menu. Reach: another-program, outside-files. Open question: U-7, U-10. CR-72.
- Open URL, in the Context menu. Reach: another-program, network. Asks each time: program-start. Open question: U-3, U-7. CR-23.
- Rename, in the Context menu. Reach: another-program, outside-files. Open question: U-7, U-10. CR-72.
- Select or deselect, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select to here, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- To the Recycle Bin, in the Context menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- KeePassXC, in the Help, KeePass resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- The KDBX format, in the Help, KeePass resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Back up now, in the Session menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- New database, in the Session menu. Reach: outside-files. Asks each time: path. Open question: U-4, U-7. CR-64.
- Refresh, in the Session menu. Reach: another-program, outside-files. Open question: U-7, U-10. CR-72.
- Show backups in axFile, in the Session menu. Reach: new-session. Open question: U-7. CR-49.

## Admin: what no program does, 8 commands

A sensitive app's form has no Admin row: no program and no step of a workflow does any of these, and none of the commands of Admin exists there. Each is his own hands', where the command or the setting stands (D8, D10, D21).

- KeePassXC's tool, in the Options menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- 10 minutes, in the Options, Lock after menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- 30 minutes, in the Options, Lock after menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- 5 minutes, in the Options, Lock after menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- 60 minutes, in the Options, Lock after menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Never, in the Options, Lock after menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-8.
- Name, in the Options, Sort by menu. Reach: in-window. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.
- The list's own order, in the Options, Sort by menu. Reach: in-window. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-10.

## By his hands alone, 5 commands

No program runs these, no alert names them and no step of a workflow does them, whatever is on. Each says the permission it is sorted under.

- Copy password, a key with no menu item. Under Agency. Reach: another-program. By his hands alone: no program and no step of a workflow. CR-26, as CR-79.
- Unlock, a key with no menu item. Under Agency. Reach: another-program. By his hands alone: no program and no step of a workflow. Open question: U-5. CR-81.
- Copy password, in the Context menu. Under Agency. Reach: another-program. By his hands alone: no program and no step of a workflow. CR-79.
- Copy user name, in the Context menu. Under Agency. Reach: another-program. By his hands alone: no program and no step of a workflow. CR-79.
- Open this window to axKit Tools, in the Session menu. Under Admin. Reach: permissions. By his hands alone: no program and no step of a workflow. CR-74.
