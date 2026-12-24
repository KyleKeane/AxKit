# axCalc: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axCalc has 93 commands in the inventory: the 29 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 0 commands

None.

## Control: what it lets a program do, 3 commands

- Clear the field, a key with no menu item. Reach: in-window. Open question: U-5. CR-39.
- Answer, in the Actions menu. Reach: in-window. X-1.
- Bookmark this line, in the Context menu. Reach: in-window. CR-47.

## Automate: what it lets a program do, 8 commands

- Switch between the view and the field, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Variables, in the Actions menu. Reach: moves-him. CR-53.
- Take this line's expression into the field, in the Context menu. Reach: moves-him, his-next-key. X-2.
- Find, in the Navigation menu. Reach: moves-him. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. CR-40.
- Next bookmark, in the Navigation menu. Reach: moves-him. CR-53.
- Previous bookmark, in the Navigation menu. Reach: moves-him. CR-53.

## Agency: what it lets a program do, 10 commands

- Clear history, in the Actions menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Clear variables, in the Actions menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Copy answer, in the Actions menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Binary, in the Actions, Copy answer in menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-66.
- Hexadecimal, in the Actions, Copy answer in menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-66.
- Octal, in the Actions, Copy answer in menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-66.
- Copy the selection, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Floating point explained, in the Help, Calculator resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- Save history, in the Session menu. Reach: outside-files. Asks each time: path. Open question: U-4, U-7. CR-64.

## Admin: what no program does, 5 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Keep history between runs, in the Options menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Degrees, in the Options, Angles menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Radians, in the Options, Angles menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.

## Undecided, 3 commands

- Back: in the field, nothing to go back to, a key with no menu item. U-2.
- Answer in other bases, in the Actions menu. U-2.
- Say the last answer, in the Actions menu. U-2.
