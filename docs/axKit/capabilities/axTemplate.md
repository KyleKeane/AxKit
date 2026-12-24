# axTemplate: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axTemplate has 149 commands in the inventory: the 85 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 4 commands

- No actions here yet, in the Actions menu. Reach: in-window. CR-1.
- No templates yet: Ctrl+N makes one, in the Context menu. Reach: in-window. CR-1.
- Nothing to move to here yet, in the Navigation menu. Reach: in-window. CR-1.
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

## Automate: what it lets a program do, 25 commands

- Clear the filter, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find in the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find next, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find previous, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- First item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- First match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Into the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Next match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Open, a key with no menu item. Reach: moves-him. Open question: U-5. CR-38.
- Page down, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Page up, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Previous match, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Read in full, a key with no menu item. Reach: moves-him. CR-26, as CR-42.
- Switch between the navigator and the detail pane, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The Context menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The field's menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- To the detail pane, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- To the navigator, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Up a level, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Open its form, in the Context menu. Reach: moves-him. CR-53.
- Read in full, in the Context menu. Reach: moves-him. CR-42.
- Filter, in the Options menu. Reach: moves-him. CR-7.
- Hide, in the Session menu. Reach: moves-him. CR-46.

## Agency: what it lets a program do, 25 commands

- Delete, a key with no menu item. Reach: no-undo. Open question: U-5, U-7, U-10. CR-30.
- Select or deselect, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to here, a key with no menu item. Reach: his-next-key. Open question: U-7. CR-26, as CR-44.
- Select to the first template, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the last template, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the next template, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the previous template, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Deselect all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Archive, in the Context menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Copy its text, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Copy without putting in, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Open its file in axJSON, in the Context menu. Reach: new-session. Open question: U-7. CR-49.
- Put in, in the Context menu. Reach: another-program. Asks each time: sent-text. CR-20.
- Put in, with that program's selection, in the Context menu. Reach: another-program. Asks each time: sent-text. CR-20.
- Select or deselect, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select to here, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- The marks of a template, in the Help, axTemplate resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- Open the browser, in the Session menu. Reach: new-session. Open question: U-7. CR-49.
- Quit axTemplate, in the Session menu. Reach: no-undo. CR-70.
- axChatCloud, access layer for Claude Code, in the Session, Show the templates' folder in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axFile, in the Session, Show the templates' folder in menu. Reach: new-session. Open question: U-7. CR-49.
- axTerminal, access layer for your shell, in the Session, Show the templates' folder in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- File Explorer, in the Session, Show the templates' folder in menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-50.

## Admin: what no program does, 23 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- Change the field, a key with no menu item. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. Open question: U-5. X-8.
- Check the field, a key with no menu item. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. Open question: U-5. X-8.
- New item, a key with no menu item. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. Open question: U-5. X-8.
- Rename, a key with no menu item. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. CR-26, as CR-21.
- The next value of the field, a key with no menu item. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. Open question: U-5. X-8.
- The previous value of the field, a key with no menu item. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. Open question: U-5. X-8.
- New template, in the Actions menu. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. CR-21.
- Undo, in the Actions menu. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. CR-21.
- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Rename, in the Context menu. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands. CR-21.
- Say the first match while typing, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Start with Windows, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- New template from the selected text or word, in the Options, Hotkeys menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Replace at once, in the Options, Hotkeys menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Search, in the Options, Hotkeys menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-8.
- Name, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- The list's own order, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- 0.3 seconds, in the Options, Wait before the clipboard comes back menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- 0.6 seconds, the default, in the Options, Wait before the clipboard comes back menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- 1 second, in the Options, Wait before the clipboard comes back menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- 2 seconds, in the Options, Wait before the clipboard comes back menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- 4 seconds, in the Options, Wait before the clipboard comes back menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
