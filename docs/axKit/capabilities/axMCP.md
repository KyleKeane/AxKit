# axMCP: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axMCP has 126 commands in the inventory: the 62 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 2 commands

- A heading: nothing to act on, in the Context menu. Reach: in-window. CR-1.
- Nothing to move to here yet, in the Navigation menu. Reach: in-window. CR-1.

## Control: what it lets a program do, 9 commands

- Move the item down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the bottom of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the top of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section first, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section last, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- New list, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.

## Automate: what it lets a program do, 17 commands

- Clear the filter, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find in the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find next, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find previous, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- First item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Into the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Next section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Previous section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Switch between the navigator and the detail pane, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The Context menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The field's menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- To the detail pane, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- To the navigator, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Up a level, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Filter, in the Options menu. Reach: moves-him. CR-7.
- Refresh, in the Session menu. Reach: moves-him, another-program. CR-85.

## Agency: what it lets a program do, 22 commands

- Change the field, a key with no menu item. Reach: his-next-key, another-program. Asks each time: sent-text. Open question: U-5. X-7.
- Check the field, a key with no menu item. Reach: his-next-key, another-program. Asks each time: sent-text. Open question: U-5. X-7.
- Open, a key with no menu item. Reach: another-program. Asks each time: program-start. Open question: U-5, U-7. X-5.
- Read the resource, a key with no menu item. Reach: another-program. Asks each time: sent-text. Open question: U-5. CR-31.
- Select all, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select or deselect, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to here, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to the first server, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the last server, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the next server, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the previous server, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- The next value of the field, a key with no menu item. Reach: his-next-key, another-program. Asks each time: sent-text. Open question: U-5. X-7.
- The previous value of the field, a key with no menu item. Reach: his-next-key, another-program. Asks each time: sent-text. Open question: U-5. X-7.
- Deselect all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select all of your servers, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select or deselect, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select to here, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Start, or open, in the Context menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Stop, in the Context menu. Reach: another-program, no-undo. Open question: U-7. CR-69.
- MCP servers in Claude Code, in the Help, MCP resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- The Model Context Protocol, in the Help, MCP resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Exit, in the Session menu. Reach: no-undo. CR-70.

## Admin: what no program does, 11 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- Delete, a key with no menu item. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. Open question: U-5. X-6.
- New item, a key with no menu item. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. Open question: U-5. X-6.
- Rename, a key with no menu item. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-26, as CR-12.
- Add server, in the Actions menu. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-11.
- Undo, in the Actions menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Remove, in the Context menu. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-12.
- Rename, in the Context menu. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-12.
- Name, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- The list's own order, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.

## Undecided, 1 command

- Read in full, a key with no menu item. U-2.
