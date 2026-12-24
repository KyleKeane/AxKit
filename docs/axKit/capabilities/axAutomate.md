# axAutomate: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axAutomate has 119 commands in the inventory: the 55 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 2 commands

- Nothing to move to here yet, in the Navigation menu. Reach: in-window. CR-1.
- Refresh, in the Session menu. Reach: in-window. CR-43.

## Control: what it lets a program do, 15 commands

- Change the field, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Check the field, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the bottom of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the top of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section first, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section last, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- New item, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- New list, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Rename, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- The next value of the field, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- The previous value of the field, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.

## Automate: what it lets a program do, 20 commands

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
- The last run's report, in the Actions menu. Reach: moves-him. CR-42.
- Open, in the Context menu. Reach: moves-him. CR-53.
- Read in full, in the Context menu. Reach: moves-him. CR-42.
- Filter, in the Options menu. Reach: moves-him. CR-7.
- Open a folder of workflows, in the Session menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-52.

## Agency: what it lets a program do, 13 commands

- Delete, a key with no menu item. Reach: no-undo. Open question: U-5, U-7, U-10. CR-30.
- Select to the first workflow, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the last workflow, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the next workflow, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the previous workflow, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Undo, a key with no menu item. Reach: no-undo. Open question: U-5, U-7, U-10. CR-30.
- Deselect all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select or deselect, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select to here, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- The workflow's file as text, in the Context menu. Reach: new-session. Open question: U-7. CR-49.
- The automated checks of axKit, in the Help, axAutomate resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Exit, in the Session menu. Reach: no-undo. CR-70.

## Admin: what no program does, 4 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Name, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- The list's own order, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.

## By his hands alone, 1 command

No program runs these, no alert names them and no step of a workflow does them, whatever is on. Each says the permission it is sorted under.

- Run, in the Actions menu. Under Agency. Reach: another-program. By his hands alone: no program and no step of a workflow. CR-80.
