# axDown: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axDown has 146 commands in the inventory: the 82 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 0 commands

None.

## Control: what it lets a program do, 28 commands

- Redo, in the Actions menu. Reach: in-window. CR-47.
- Undo, in the Actions menu. Reach: in-window. CR-88.
- Block quote, in the Actions, Format menu. Reach: in-window. CR-47.
- Bold, in the Actions, Format menu. Reach: in-window. CR-47.
- Code, in the Actions, Format menu. Reach: in-window. CR-47.
- Heading 1, in the Actions, Format menu. Reach: in-window. CR-47.
- Heading 2, in the Actions, Format menu. Reach: in-window. CR-47.
- Heading 3, in the Actions, Format menu. Reach: in-window. CR-47.
- Heading 4, in the Actions, Format menu. Reach: in-window. CR-47.
- Heading 5, in the Actions, Format menu. Reach: in-window. CR-47.
- Heading 6, in the Actions, Format menu. Reach: in-window. CR-47.
- Heading deeper, in the Actions, Format menu. Reach: in-window. CR-47.
- Heading shallower, in the Actions, Format menu. Reach: in-window. CR-47.
- Italic, in the Actions, Format menu. Reach: in-window. CR-47.
- List item, in the Actions, Format menu. Reach: in-window. CR-47.
- Code block, in the Actions, Insert template menu. Reach: in-window. CR-47.
- Link, in the Actions, Insert template menu. Reach: in-window. CR-47.
- Table, in the Actions, Insert template menu. Reach: in-window. CR-47.
- Line down, in the Actions, Move menu. Reach: in-window. CR-47.
- Line to the bottom of the section, in the Actions, Move menu. Reach: in-window. CR-47.
- Line to the top of the section, in the Actions, Move menu. Reach: in-window. CR-47.
- Line up, in the Actions, Move menu. Reach: in-window. CR-47.
- List item deeper, in the Actions, Move menu. Reach: in-window. CR-47.
- List item shallower, in the Actions, Move menu. Reach: in-window. CR-47.
- Section down, in the Actions, Move menu. Reach: in-window. CR-47.
- Section first among its level, in the Actions, Move menu. Reach: in-window. CR-47.
- Section last among its level, in the Actions, Move menu. Reach: in-window. CR-47.
- Section up, in the Actions, Move menu. Reach: in-window. CR-47.

## Automate: what it lets a program do, 36 commands

- Between the text and the field under it, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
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

## Agency: what it lets a program do, 14 commands

- Copy, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Cut, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Paste, in the Context menu. Reach: another-program. Asks each time: sent-text. CR-20.
- GitHub Flavored Markdown, in the Help, Markdown resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Markdown basics, in the Help, Markdown resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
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
