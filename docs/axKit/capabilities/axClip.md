# axClip: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axClip has 85 commands in the inventory: the 21 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). A sensitive app: it starts every session refusing requests from outside and is opened to a program only by his own hands, for the session, through its own form, which has no Admin row; no program and no step of a workflow lifts the refusal (D8, D10, D17, D21). So nothing below is reached by a program until he has opened the window to requests himself.

## Read: what it lets a program do, 2 commands

- This app is sensitive: its door to axKit Tools is in the Session menu, in the axKit, axKit Tools menu. Reach: in-window. CR-3.
- Nothing to move to here yet, in the Navigation menu. Reach: in-window. CR-1.

## Control: what it lets a program do, 0 commands

None.

## Automate: what it lets a program do, 8 commands

- First match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Next match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Page down, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Page up, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Previous match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Read in full, in the Context menu. Reach: moves-him. CR-42.
- Hide, in the Session menu. Reach: moves-him. CR-46.

## Agency: what it lets a program do, 6 commands

- Clear history, in the Actions menu. Reach: no-undo. Open question: U-7, U-10. CR-24.
- Copy without pasting, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Paste, in the Context menu. Reach: another-program. Asks each time: sent-text. CR-67.
- Remove, in the Context menu. Reach: no-undo. Open question: U-7, U-10. CR-24.
- Clipboard in Windows, in the Help, Windows resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Quit axClip, in the Session menu. Reach: no-undo. CR-70.

## Admin: what no program does, 4 commands

A sensitive app's form has no Admin row: no program and no step of a workflow does any of these, and none of the commands of Admin exists there. Each is his own hands', where the command or the setting stands (D8, D10, D21).

- Hotkey, in the Options menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Pause recording, in the Options menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Say the first match while typing, in the Options, General menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.
- Start with Windows, in the Options, General menu. Reach: permissions. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). CR-9.

## By his hands alone, 1 command

No program runs these, no alert names them and no step of a workflow does them, whatever is on. Each says the permission it is sorted under.

- Open this window to axKit Tools, in the Session menu. Under Admin. Reach: permissions. By his hands alone: no program and no step of a workflow. CR-74.
