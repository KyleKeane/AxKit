# axPreview: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axPreview has 119 commands in the inventory: the 55 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 1 command

- No actions here yet, in the Actions menu. Reach: in-window. CR-1.

## Control: what it lets a program do, 0 commands

None.

## Automate: what it lets a program do, 37 commands

- Between the text and the details, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Open the detail, a key with no menu item. Reach: moves-him. Open question: U-5. CR-38.
- Select all, in the Context menu. Reach: moves-him, his-next-key. CR-45.
- End of the heading section, in the Navigation menu. Reach: moves-him. CR-40.
- Find, in the Navigation menu. Reach: moves-him. CR-40.
- Find first, in the Navigation menu. Reach: moves-him. CR-40.
- Find next, in the Navigation menu. Reach: moves-him. CR-40.
- Find previous, in the Navigation menu. Reach: moves-him. CR-40.
- Go to line, in the Navigation menu. Reach: moves-him. CR-40.
- Start of the heading section, in the Navigation menu. Reach: moves-him. CR-40.
- Block quote, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Heading, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Heading level 1, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Heading level 2, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Heading level 3, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Heading level 4, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Heading level 5, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Heading level 6, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Link, in the Navigation, Next menu. Reach: moves-him. CR-40.
- List, in the Navigation, Next menu. Reach: moves-him. CR-40.
- List item, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Paragraph, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Table, in the Navigation, Next menu. Reach: moves-him. CR-40.
- Block quote, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Heading, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Heading level 1, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Heading level 2, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Heading level 3, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Heading level 4, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Heading level 5, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Heading level 6, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Link, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- List, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- List item, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Paragraph, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Table, in the Navigation, Previous menu. Reach: moves-him. CR-40.
- Open, in the Session menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-52.

## Agency: what it lets a program do, 13 commands

- Copy the detail's value, a key with no menu item. Reach: another-program. Needs as well: Read. Open question: U-5, U-7, U-11. CR-37.
- Copy, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- GitHub Flavored Markdown, in the Help, Markdown resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Markdown basics, in the Help, Markdown resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Edit in axDown, in the Session menu. Reach: new-session. Open question: U-7. CR-49.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- New window, in the Session menu. Reach: new-session. Open question: U-7. CR-49.
- Read the clipboard's picture, in the Session menu. Reach: another-program. Open question: U-11. CR-92.
- Reload, in the Session menu. Reach: no-undo. CR-70.
- axChatCloud, access layer for Claude Code, in the Session, Show current file in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axFile, in the Session, Show current file in menu. Reach: new-session. Open question: U-7. CR-49.
- axTerminal, access layer for your shell, in the Session, Show current file in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- File Explorer, in the Session, Show current file in menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-50.

## Admin: what no program does, 3 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Word wrap, in the Options, Text menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.

## Undecided, 1 command

- Say the line, a key with no menu item. U-2.
