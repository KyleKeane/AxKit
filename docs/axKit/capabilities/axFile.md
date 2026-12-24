# axFile: its commands under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),
which holds what stands before every row (the switch of requests, the class never, the rules of the security
record), the decisions, what each word here means, the rules by their ids and the undecided questions.

axFile has 158 commands in the inventory: the 94 of its own below, and 64 that every app has alike, which stand once in [the commands every app has](every-app.md). Where he has set nothing, its windows start allowing requests from outside: a program's request raises the alert (D20).

## Read: what it lets a program do, 1 command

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

## Automate: what it lets a program do, 24 commands

- Back a level, a key with no menu item. Reach: moves-him, outside-files. Asks each time: path. Open question: U-5, U-7. CR-82.
- Clear the filter, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find next, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- Find previous, a key with no menu item. Reach: moves-him. Open question: U-5. CR-33.
- First item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Go to the folder typed, a key with no menu item. Reach: moves-him, outside-files. Asks each time: path. Open question: U-5, U-7. CR-34.
- Into the completed folder, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Into the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Last item of the section, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Put the folder's path back, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Switch between the list and the address field, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The Context menu, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The next completion, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- The previous completion, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- To the address field, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- To the list, a key with no menu item. Reach: moves-him. Open question: U-5. CR-28.
- Up a level, a key with no menu item. Reach: moves-him, outside-files. Asks each time: path. Open question: U-5, U-7. CR-82.
- Recent operations, in the Actions menu. Reach: moves-him. CR-42.
- Go to folder, in the Navigation menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-51.
- Up one level, in the Navigation menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-89.
- Bookmarks, in the Navigation, Bookmarks menu. Reach: moves-him. CR-53.
- Filter, in the Options menu. Reach: moves-him. CR-7.
- Open folder, in the Session menu. Reach: moves-him, outside-files. Asks each time: path. Open question: U-7. CR-52.

## Agency: what it lets a program do, 48 commands

- Preview, a key with no menu item. Reach: new-session. Open question: U-7. CR-26, as CR-49.
- Select or deselect, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the first entry, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the last entry, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the next entry, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Select to the previous entry, a key with no menu item. Reach: his-next-key. Open question: U-5, U-7. CR-27.
- Deselect all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- New folder, in the Actions menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- New JSON file, in the Actions menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- New Markdown file, in the Actions menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- New text file, in the Actions menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- Paste, in the Actions menu. Reach: another-program. Asks each time: sent-text. CR-20.
- Select all, in the Actions menu. Reach: his-next-key. Open question: U-7. CR-44.
- Undo, in the Actions menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Add to axMedia's queue, in the Context menu. Reach: new-session. Open question: U-7. CR-73.
- Compress to zip, in the Context menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- Copy, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Copy path, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Copy paths, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Cut, in the Context menu. Reach: another-program. Needs as well: Read. Open question: U-7, U-11. CR-65.
- Delete, in the Context menu. Reach: no-undo. Open question: U-7, U-10. CR-68.
- Extract here, in the Context menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- Move to folder, in the Context menu. Reach: outside-files. Asks each time: path. Open question: U-7. CR-63.
- Open, in the Context menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Play folder in axMedia, in the Context menu. Reach: new-session. Open question: U-7. CR-49.
- Preview, in the Context menu. Reach: new-session. Open question: U-7. CR-49.
- Properties, in the Context menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- Rename, in the Context menu. Reach: outside-files. Open question: U-7, U-10. CR-71.
- Select or deselect this entry, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Select to here, in the Context menu. Reach: his-next-key. Open question: U-7. CR-44.
- Show in File Explorer, in the Context menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-50.
- Windows menu, in the Context menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-57.
- axChatCloud, access layer for Claude Code, in the Context, Open with axKit access layers menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axMCP, access layer for MCP servers, in the Context, Open with axKit access layers menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axTerminal, access layer for your shell, in the Context, Open with axKit access layers menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axAutomate, in the Context, Open with axKit apps menu. Reach: new-session. Open question: U-7. CR-48.
- axDown, in the Context, Open with axKit apps menu. Reach: new-session. Open question: U-7. CR-48.
- axFile, in the Context, Open with axKit apps menu. Reach: new-session. Open question: U-7. CR-48.
- axJSON, in the Context, Open with axKit apps menu. Reach: new-session. Open question: U-7. CR-48.
- axMedia, in the Context, Open with axKit apps menu. Reach: new-session. Open question: U-7. CR-48.
- axPreview, in the Context, Open with axKit apps menu. Reach: new-session. Open question: U-7. CR-48.
- axTask, in the Context, Open with axKit apps menu. Reach: new-session. Open question: U-7. CR-48.
- Keyboard shortcuts in Windows, in the Help, File resources menu. Reach: another-program, network. Asks each time: program-start. Open question: U-7. CR-61.
- Exit, in the Session menu. Reach: no-undo. CR-70.
- New window, in the Session menu. Reach: new-session. Open question: U-7. CR-49.
- axChatCloud, access layer for Claude Code, in the Session, Show current folder in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- axTerminal, access layer for your shell, in the Session, Show current folder in menu. Reach: new-session, another-program. Asks each time: program-start. Open question: U-7. CR-58.
- File Explorer, in the Session, Show current folder in menu. Reach: another-program. Asks each time: program-start. Open question: U-7. CR-50.

## Admin: what no program does, 11 commands

A program that uses Admin runs the five commands of Admin and none of these: each is his own hands', where the command stands.

- axKit Tools can control this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- axKit Tools can read this app, in the axKit, axKit Tools menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-5.
- Add to or remove from Bookmarks, in the Context menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Add a program to Open with, in the Options menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Show files and folders starting with a period, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Show hidden files and folders, in the Options, General menu. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission. CR-9.
- Date, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Name, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- Size, in the Options, Sort by menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- The address field, in the Options, Start in menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.
- The list, in the Options, Start in menu. Reach: in-window. No alert, and no program runs it: by his own hands. CR-10.

## By his hands alone, 1 command

No program runs these, no alert names them and no step of a workflow does them, whatever is on. Each says the permission it is sorted under.

- axPass, access layer for KeePassXC, in the Context, Open with axKit access layers menu. Under Agency. Reach: new-session, another-program. By his hands alone: no program and no step of a workflow. CR-2.

## Undecided, 1 command

- Information, in the Context menu. U-2.
