# axJSON: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axJSON has 125 commands in the inventory: the 61 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 0 commands

None.

## Control: what it lets a program do, 19 commands

- Add a member, in the Actions menu. Reach: in-window, moves-him. Needs as well: Automate. CR-87.
- Choose a value, in the Actions menu. Reach: in-window, moves-him. Needs as well: Automate. CR-87.
- Format, in the Actions menu. Reach: in-window. CR-47.
- Next value, in the Actions menu. Reach: in-window. CR-47.
- Previous value, in the Actions menu. Reach: in-window. CR-47.
- Redo, in the Actions menu. Reach: in-window. CR-47.
- Undo, in the Actions menu. Reach: in-window. CR-88.
- Parent down, in the Actions, Move menu. Reach: in-window. CR-47.
- Parent first, in the Actions, Move menu. Reach: in-window. CR-47.
- Parent into the one before, in the Actions, Move menu. Reach: in-window. CR-47.
- Parent last, in the Actions, Move menu. Reach: in-window. CR-47.
- Parent out of its own parent, in the Actions, Move menu. Reach: in-window. CR-47.
- Parent up, in the Actions, Move menu. Reach: in-window. CR-47.
- Value down, in the Actions, Move menu. Reach: in-window. CR-47.
- Value first, in the Actions, Move menu. Reach: in-window. CR-47.
- Value into the one before, in the Actions, Move menu. Reach: in-window. CR-47.
- Value last, in the Actions, Move menu. Reach: in-window. CR-47.
- Value out of its parent, in the Actions, Move menu. Reach: in-window. CR-47.
- Value up, in the Actions, Move menu. Reach: in-window. CR-47.

## Automate: what it lets a program do, 24 commands

- Between the text and the field under it, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Select all, in the Context menu. Reach: moves-him, his-next-key. CR-45.
- Find, in the Navigation menu. Reach: moves-him. CR-40.
- Find first, in the Navigation menu. Reach: moves-him. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. CR-40.
- First sibling, in the Navigation menu. Reach: moves-him. CR-40.
- Go to line, in the Navigation menu. Reach: moves-him. CR-40.
- Last sibling, in the Navigation menu. Reach: moves-him. CR-40.
- Next sibling, in the Navigation menu. Reach: moves-him. CR-40.
- Next sibling of the parent, in the Navigation menu. Reach: moves-him. CR-40.
- Previous sibling, in the Navigation menu. Reach: moves-him. CR-40.
- Previous sibling of the parent, in the Navigation menu. Reach: moves-him. CR-40.
- Array, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Error, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Item, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Key, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Object, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Array, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Error, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Item, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Key, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Object, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Open, in the Session menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-52.

## Agency: what it lets a program do, 14 commands

- Copy, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Cut, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Paste, in the Context menu. Reach: another-program. Asks each time: sent-text. CR-20.
- Claude Code settings, in the Help, JSON resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- JSON syntax, in the Help, JSON resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- New, in the Session menu. Reach: no-undo. CR-70.
- New window, in the Session menu. Reach: new-session. Open question: U-7. CR-49.
- Save, in the Session menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- Save as, in the Session menu. Reach: outside-files. Asks each time: path. Open question: U-4, U-7. CR-64.
- axChatCloud, access layer for Claude Code, in the Session, Show current file in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axFile, in the Session, Show current file in menu. Reach: new-session. Open question: U-7. CR-49.
- axTerminal, access layer for your shell, in the Session, Show current file in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- File Explorer, in the Session, Show current file in menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-50.

## Admin: what no program does, 4 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Templates in axTemplate, in the Options, General menu. Reach: permissions, new-session. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-77.
- Word wrap, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
