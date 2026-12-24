# axStart: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axStart has 87 commands in the inventory: the 23 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 3 commands

- No actions here yet, in the Actions menu. Reach: in-window. CR-1.
- Nothing to move to here yet, in the Navigation menu. Reach: in-window. CR-1.
- Refresh programs, in the Session menu. Reach: in-window. CR-43.

## Control: what it lets a program do, 0 commands

None.

## Automate: what it lets a program do, 7 commands

- First match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Next match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Page down, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Page up, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Previous match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Hide, in the Session menu. Reach: moves-him. CR-46.

## Agency: what it lets a program do, 4 commands

- Open file location, in the Context menu. Reach: new-session. Open question: U-7. CR-49.
- Start, in the Context menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Keyboard shortcuts in Windows, in the Help, Windows resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Quit axStart, in the Session menu. Reach: no-undo. CR-70.

## Admin: what no program does, 7 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Say the first match while typing, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Start with Windows, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Add a task, in the Options, Hotkeys menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Run an automation, in the Options, Hotkeys menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Search programs, in the Options, Hotkeys menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.

## By his hands alone, 1 command

No program runs these, no alert names them and no step of a workflow does them, whatever is on. Each says the permission it is sorted under.

- Start as administrator, in the Context menu. Under Agency. Reach: another-program. By his hands alone: no program and no step of a workflow. CR-90.

## Undecided, 1 command

- Information, in the Context menu. U-2.
