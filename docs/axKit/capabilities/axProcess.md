# axProcess: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axProcess has 118 commands in the inventory: the 54 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 2 commands

- Nothing selected, in the Context menu. Reach: in-window. CR-1.
- Refresh, in the Session menu. Reach: in-window. CR-43.

## Control: what it lets a program do, 8 commands

- Move the item down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the bottom of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item to the top of its section, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the item up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section down, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section first, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section last, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Move the section up, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.

## Automate: what it lets a program do, 19 commands

- Back to the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Clear the filter, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find in the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find next, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find previous, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- First item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Into the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Next section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Open, a key with no menu item. Reach: moves-him. Open question: U-5. CR-38.
- Previous section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The Context menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Up a level, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Details, in the Context menu. Reach: moves-him. CR-93.
- Processes, in the Navigation menu. Reach: moves-him. CR-53.
- Services, in the Navigation menu. Reach: moves-him. CR-53.
- Startup, in the Navigation menu. Reach: moves-him. CR-53.
- Up to This computer, in the Navigation menu. Reach: moves-him. CR-53.
- Filter, in the Options menu. Reach: moves-him. CR-7.

## Agency: what it lets a program do, 19 commands

- Delete, a key with no menu item. Reach: no-undo. Open question: U-5, U-7, U-10. CR-30.
- End process, a key with no menu item. Reach: another-program, no-undo. Open question: U-7. CR-26, as CR-69.
- Select or deselect, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to here, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to the first item, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the last item, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the next item, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the previous item, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Deselect all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Copy line, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- End process, in the Context menu. Reach: another-program, no-undo. Open question: U-7. CR-69.
- End process tree, in the Context menu. Reach: another-program, no-undo. Open question: U-7. CR-69.
- Select or deselect, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select to here, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Show program in axFile, in the Context menu. Reach: new-session. Open question: U-7. CR-49.
- Services, in the Help, Windows resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Task Manager, in the Help, Windows resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Exit, in the Session menu. Reach: no-undo. CR-70.

## Admin: what no program does, 5 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Memory, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Name, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Processor, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.

## Undecided, 1 command

- Summary, in the Actions menu. U-2.
