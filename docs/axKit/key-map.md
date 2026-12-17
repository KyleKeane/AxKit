# Key map

Written by `tools/key-map.ps1` from `docs/axKit/window-commands.json`, `src/AxKit.Forms/BundleKeys.cs` and
`docs/axKit/key-families.json`; never edit it by hand. Every key of every window and what it does in each app.

The inventory holds 1230 commands with a key in 19 apps, on 156 different keys, counting the
second keys some commands answer. 67 keys have one meaning wherever they are; 89 have several.
26 of them are bundle keys, the ones of `BundleKeys`, which are the same in every window; the others
are window keys, each in its window's own table.

A key has one meaning when every command on it carries the same name in every app. The inventory lists the
commands of each app's window; the keys of a text box or a list itself (the arrows, typing) are not in it.

## Keys with one meaning everywhere

In this order: plain keys, F-keys, Ctrl, Ctrl+Shift, Alt, others.

- L. Window key, in axPreview alone: Say the line.
- Down arrow. Window key, in axClip, axStart and axTemplate: Next match.
- Page Down. Bundle key, in axClip, axStart and axTemplate: Page down.
- Page Up. Bundle key, in axClip, axStart and axTemplate: Page up.
- Up arrow. Window key, in axClip, axStart and axTemplate: Previous match.
- F1. Bundle key, in every app: Command palette.
- Ctrl+F1. Window key, in every app: axStart.
- Ctrl+Shift+F1. Window key, in every app: axTerminal, access layer for your shell.
- Shift+F1. Bundle key, in every app: Ask about this window.
- F2. Window key, in axAutomate, axFile, axMCP, axPass, axTask and axTemplate: Rename.
- Ctrl+F2. Window key, in every app: axFile.
- Ctrl+Shift+F2. Window key, in every app: axGIT, access layer for Git.
- Ctrl+F3. Window key, in every app: axClip.
- Ctrl+Shift+F3. Window key, in every app: axPass, access layer for KeePassXC.
- F4. Bundle key, in every app: Send a report.
- Ctrl+F4. Window key, in every app: axTemplate.
- Ctrl+F5. Window key, in every app: axDown.
- Ctrl+Shift+F5. Window key, in every app: axChatCloud, access layer for Claude Code.
- Ctrl+F6. Window key, in every app: axJSON.
- Ctrl+Shift+F6. Window key, in every app: axChatLocal, access layer for language model servers.
- Ctrl+F7. Window key, in every app: axPreview.
- Ctrl+F8. Window key, in every app: axMedia.
- F9. Bundle key, in every app: Say the status.
- Ctrl+F9. Window key, in every app: axTask.
- Ctrl+Shift+F9. Window key, in every app: axHelp, access layer for Claude Code.
- Ctrl+F10. Window key, in every app: axCalc.
- Ctrl+Shift+F10. Window key, in every app: axMCP, access layer for MCP servers.
- F11. Window key, in axDown, axJSON and axPreview: Word wrap.
- Ctrl+F11. Window key, in every app: axProcess.
- Ctrl+F12. Window key, in every app: axAutomate.
- Ctrl+7. Window key, in axTask alone: Action key 7.
- Ctrl+8. Window key, in axTask alone: Action key 8.
- Ctrl+9. Window key, in axTask alone: Action key 9.
- Ctrl+V. Window key, in axFile alone: Paste.
- Ctrl+X. Window key, in axFile alone: Cut.
- Ctrl+Y. Window key, in axDown and axJSON: Redo.
- Ctrl+Z. Window key, in axAutomate, axDown, axFile, axJSON, axMCP, axPass, axTask and axTemplate: Undo.
- Ctrl+Down arrow. Bundle key, in axJSON alone: Next sibling.
- Ctrl+End. Window key, in axClip, axStart and axTemplate: Last match.
- Ctrl+Home. Window key, in axClip, axStart and axTemplate: First match.
- Ctrl+Left arrow. Window key, in axMedia alone: Back 15 seconds.
- Ctrl+Minus. Bundle key, in every app: Smaller text.
- Ctrl+Plus. Bundle key, in every app: Larger text.
- Ctrl+Right arrow. Window key, in axMedia alone: Forward 15 seconds.
- Ctrl+Slash. Bundle key, in every app: Ask about this window.
- Ctrl+Up arrow. Bundle key, in axJSON alone: Previous sibling.
- Ctrl+Shift+7. Window key, in axTask alone: Action key Shift+7.
- Ctrl+Shift+8. Window key, in axTask alone: Action key Shift+8.
- Ctrl+Shift+9. Window key, in axTask alone: Action key Shift+9.
- Ctrl+Shift+A. Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Deselect all.
- Ctrl+Shift+D. Window key, in axJSON alone: Previous value.
- Ctrl+Shift+E. Window key, in axJSON alone: Error.
- Ctrl+Shift+F. Window key, in axTask alone: Find in every list.
- Ctrl+Shift+H. Window key, in axDown and axPreview: Heading.
- Ctrl+Shift+J. Window key, in axJSON alone: Object.
- Ctrl+Shift+O. Window key, in axMedia alone: Add folder.
- Ctrl+Shift+P. Window key, in axDown and axPreview: Paragraph.
- Ctrl+Shift+Q. Window key, in axDown and axPreview: Block quote.
- Ctrl+Shift+V. Window key, in axPreview alone: Read the clipboard's picture.
- Ctrl+Shift+Z. Window key, in axDown and axJSON: Redo.
- Ctrl+Shift+Enter. Window key, in axStart alone: Start as administrator.
- Ctrl+Shift+Left arrow. Window key, in axMedia alone: Previous file.
- Ctrl+Shift+Right arrow. Window key, in axMedia alone: Next file.
- Alt+0. Window key, in axTask alone: All tasks.
- Alt+Enter. Bundle key, in axFile alone: Properties.
- Shift+Escape. Window key, in axTerminal alone: Send Escape.
- Shift+Space. Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Select to here.

## Keys whose meaning differs

The most spread first: the number of meanings, then the number of apps.

### Enter

Window key, in axAutomate, axCalc, axChatLocal, axClip, axFile, axGIT, axHelp, axMCP, axMedia, axPass, axPreview, axProcess, axStart, axTask and axTemplate. 21 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Open.
- axAutomate, axMCP, axPass, axTask and axTemplate: Change the field.
- axTask and axTemplate: Open its form.
- axCalc: Answer.
- axTask: Change.
- axProcess: Details.
- axTask: Open it where it lives.
- axPass: Open its fields.
- axHelp: Open the conversation.
- axPreview: Open the detail.
- axFile: Open the favorite.
- axTask: Open the file in axJSON.
- axClip: Paste.
- axMedia: Play.
- axTemplate: Put in.
- axMCP: Read the resource.
- axChatLocal: Send: Enter in the message field.
- axGIT: Show diff.
- axStart: Start.
- axMCP: Start, or open.
- axPass: Unlock.

### Ctrl+Enter

Bundle key, in axAutomate, axChatCloud, axChatLocal, axDown, axFile, axGIT, axHelp, axJSON, axMedia, axPass, axProcess, axTask, axTemplate and axTerminal. 13 meanings.

- axDown and axJSON: Save.
- axChatCloud and axChatLocal: Send the message.
- axGIT: Commit.
- axTemplate: Copy its text.
- axPass: Copy password.
- axTask: Done or not done.
- axProcess: End process.
- axHelp: Open the conversation.
- axMedia: Play, pause or resume.
- axFile: Preview.
- axTemplate: Put in, with that program's selection.
- axAutomate: Run.
- axTerminal: Send the command.

### Ctrl+N

Window key, in axAutomate, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axTask, axTemplate and axTerminal. 9 meanings.

- axAutomate, axMCP, axPass, axTask and axTemplate: New item.
- axFile, axMedia and axPreview: New window.
- axDown and axJSON: New.
- axChatCloud and axTerminal: New session.
- axMCP: Add server.
- axGIT: New branch.
- axChatLocal: New conversation.
- axPass: New entry.
- axTemplate: New template.

### Delete

Window key, in axAutomate, axChatLocal, axClip, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 8 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Delete.
- axClip, axMCP and axMedia: Remove.
- axTask and axTemplate: Archive.
- axGIT: Discard changes.
- axProcess: End process.
- axFile: Remove from Favorites.
- axChatLocal: Remove the kept conversation: Delete in Open a conversation's list.
- axPass: To the Recycle Bin.

### Ctrl+O

Window key, in axAutomate, axDown, axFile, axGIT, axHelp, axJSON, axMedia, axPass, axPreview and axStart. 8 meanings.

- axDown, axJSON and axPreview: Open.
- axMedia: Add files.
- axAutomate: Open a folder of workflows.
- axPass: Open database.
- axStart: Open file location.
- axFile: Open folder.
- axGIT: Open repository.
- axHelp: Open the last screenshot in axPreview.

### F8

Window key, in axAutomate, axCalc, axChatCloud, axChatLocal, axFile, axMedia, axStart, axTask and axTerminal. 8 meanings.

- axFile, axMedia and axStart: Information.
- axCalc: Answer in other bases.
- axTask: Read with details.
- axTerminal: Say current folder.
- axChatLocal: Say the details.
- axFile: The favorite's folder.
- axAutomate: The last run's report.
- axChatCloud: What runs in the background.

### F6

Bundle key, in axAutomate, axCalc, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal. 7 meanings.

- axAutomate, axMCP, axPass, axTask and axTemplate: Switch between the navigator and the detail pane.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axMedia and axProcess: Back to the list.
- axDown and axJSON: Between the text and the field under it.
- axPreview: Between the text and the details.
- axFile: Switch between the list and the Favorites list.
- axGIT: Switch between the list and the text.

### Ctrl+Tab

Bundle key, in axAutomate, axCalc, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal. 7 meanings.

- axAutomate, axMCP, axPass, axTask and axTemplate: Switch between the navigator and the detail pane.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axMedia and axProcess: Back to the list.
- axDown and axJSON: Between the text and the field under it.
- axPreview: Between the text and the details.
- axFile: Switch between the list and the Favorites list.
- axGIT: Switch between the list and the text.

### Ctrl+Shift+Tab

Bundle key, in axAutomate, axCalc, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal. 7 meanings.

- axAutomate, axMCP, axPass, axTask and axTemplate: Switch between the navigator and the detail pane.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axMedia and axProcess: Back to the list.
- axDown and axJSON: Between the text and the field under it.
- axPreview: Between the text and the details.
- axFile: Switch between the list and the Favorites list.
- axGIT: Switch between the list and the text.

### Escape

Window key, in axAutomate, axCalc, axChatLocal, axClip, axFile, axGIT, axHelp, axMCP, axMedia, axPass, axProcess, axStart, axTask and axTemplate. 7 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Deselect all.
- axAutomate, axMCP, axPass, axTask and axTemplate: To the navigator.
- axClip, axHelp, axStart and axTemplate: Hide.
- axFile and axGIT: To the list.
- axTask: Back from the search.
- axCalc: Back: in the field, nothing to go back to.
- axChatLocal: The guard: Escape sends nothing.

### F7

Bundle key, in axAutomate, axCalc, axChatCloud, axChatLocal, axClip, axMCP, axMedia, axPass, axProcess, axTask, axTemplate and axTerminal. 7 meanings.

- axAutomate, axClip, axMCP, axPass, axTask and axTemplate: Read in full.
- axChatCloud: Claude's question again.
- axChatLocal: Safety.
- axCalc: Say the last answer.
- axProcess: Summary.
- axMedia: What is playing.
- axTerminal: What is running.

### Tab

Window key, in axAutomate, axCalc, axChatCloud, axChatLocal, axFile, axGIT, axMCP, axPass, axTask, axTemplate and axTerminal. 6 meanings.

- axAutomate, axMCP, axPass, axTask and axTemplate: To the detail pane.
- axAutomate, axMCP, axPass, axTask and axTemplate: To the navigator.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axFile and axGIT: To the list.
- axFile: To the Favorites list.
- axGIT: To the text.

### Shift+Tab

Window key, in axAutomate, axCalc, axChatCloud, axChatLocal, axFile, axGIT, axMCP, axPass, axTask, axTemplate and axTerminal. 6 meanings.

- axAutomate, axMCP, axPass, axTask and axTemplate: To the detail pane.
- axAutomate, axMCP, axPass, axTask and axTemplate: To the navigator.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axFile and axGIT: To the list.
- axFile: To the Favorites list.
- axGIT: To the text.

### Shift+Down arrow

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 6 meanings.

- axFile and axPass: Select to the next entry.
- axGIT and axMedia: Select to the next file.
- axProcess and axTask: Select to the next item.
- axMCP: Select to the next server.
- axTemplate: Select to the next template.
- axAutomate: Select to the next workflow.

### Shift+End

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 6 meanings.

- axFile and axPass: Select to the last entry.
- axGIT and axMedia: Select to the last file.
- axProcess and axTask: Select to the last item.
- axMCP: Select to the last server.
- axTemplate: Select to the last template.
- axAutomate: Select to the last workflow.

### Shift+Home

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 6 meanings.

- axFile and axPass: Select to the first entry.
- axGIT and axMedia: Select to the first file.
- axProcess and axTask: Select to the first item.
- axMCP: Select to the first server.
- axTemplate: Select to the first template.
- axAutomate: Select to the first workflow.

### Shift+Up arrow

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 6 meanings.

- axFile and axPass: Select to the previous entry.
- axGIT and axMedia: Select to the previous file.
- axProcess and axTask: Select to the previous item.
- axMCP: Select to the previous server.
- axTemplate: Select to the previous template.
- axAutomate: Select to the previous workflow.

### Alt+Down arrow

Window key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axProcess, axTask, axTemplate and axTerminal. 5 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Move the item down.
- axDown: Line down.
- axTask: Move down in the list.
- axTerminal: Recent commands.
- axJSON: Value down.

### Ctrl+M

Window key, in axChatCloud, axChatLocal, axJSON, axPass, axTask and axTerminal. 5 meanings.

- axChatCloud, axChatLocal and axTerminal: Background music on or off.
- axJSON: Add a member.
- axPass: Move to a group.
- axTask: Move to a list.
- axTask: Move to section.

### Ctrl+P

Window key, in axChatCloud, axClip, axDown, axGIT, axJSON and axPreview. 5 meanings.

- axDown and axPreview: Paragraph.
- axJSON: Choose a value.
- axChatCloud: Next permission mode.
- axClip: Pause recording.
- axGIT: Push.

### Ctrl+E

Window key, in axGIT, axJSON, axPreview, axProcess and axTask. 5 meanings.

- axPreview: Edit in axDown.
- axJSON: Error.
- axGIT: Open file in editor.
- axTask: Show in axFile.
- axProcess: Show program in axFile.

### Ctrl+D

Window key, in axFile, axHelp, axJSON and axTask. 5 meanings.

- axFile: Add or remove this folder.
- axFile: Add to or remove from Favorites.
- axJSON: Next value.
- axHelp: Put a picture file into the conversation.
- axTask: Review due items.

### Ctrl+J

Window key, in axAutomate, axJSON, axTask and axTemplate. 5 meanings.

- axTask: Edit the list's configuration.
- axJSON: Object.
- axTask: Open in axJSON.
- axTemplate: Open its file in axJSON.
- axAutomate: The workflow's file as text.

### Alt+Page Down

Window key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 4 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Move the item to the bottom of its section.
- axDown: Line to the bottom of the section.
- axTask: Move to the bottom of the list.
- axJSON: Value last.

### Alt+Page Up

Window key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 4 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Move the item to the top of its section.
- axDown: Line to the top of the section.
- axTask: Move to the top of the list.
- axJSON: Value first.

### Alt+Up arrow

Window key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 4 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Move the item up.
- axDown: Line up.
- axTask: Move up in the list.
- axJSON: Value up.

### Left arrow

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 4 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Up a level.
- axAutomate, axMCP, axPass, axTask and axTemplate: The previous value of the field.
- axProcess: Up to This computer.
- axGIT: Up to the repository.

### Ctrl+A

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 4 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Select all.
- axPass: Select all entries.
- axGIT: Select all files.
- axMCP: Select all of your servers.

### Ctrl+K

Window key, in axCalc, axChatCloud, axChatLocal, axDown, axGIT, axJSON, axPreview and axTerminal. 4 meanings.

- axCalc, axChatCloud, axChatLocal and axTerminal: Bookmark this line.
- axDown and axPreview: Link.
- axJSON: Key.
- axGIT: Repository hooks.

### Ctrl+I

Window key, in axChatCloud, axChatLocal, axDown, axJSON, axPreview and axTerminal. 4 meanings.

- axChatCloud and axTerminal: Interrupt.
- axDown and axPreview: List item.
- axJSON: Item.
- axChatLocal: Stop the reply.

### Ctrl+L

Window key, in axDown, axGIT, axJSON, axPass and axPreview. 4 meanings.

- axDown and axPreview: List.
- axJSON: Array.
- axPass: Lock.
- axGIT: Pull.

### Alt+1

Window key, in axChatCloud, axChatLocal, axGIT, axProcess and axTerminal. 4 meanings.

- axChatCloud and axChatLocal: Message field.
- axGIT: Changes.
- axTerminal: Command field.
- axProcess: Processes.

### Alt+2

Window key, in axChatCloud, axChatLocal, axGIT, axProcess and axTerminal. 4 meanings.

- axChatCloud and axChatLocal: Conversation.
- axGIT: Log.
- axProcess: Services.
- axTerminal: Terminal.

### Alt+3

Window key, in axChatCloud, axChatLocal, axGIT, axProcess and axTerminal. 4 meanings.

- axChatCloud and axChatLocal: Latest response.
- axGIT: Branches.
- axTerminal: Latest output.
- axProcess: Startup.

### Ctrl+C

Window key, in axFile, axPass, axPreview and axProcess. 4 meanings.

- axFile: Copy.
- axProcess: Copy line.
- axPass: Copy password.
- axPreview: Copy the detail's value.

### Ctrl+F

Bundle key, in axAutomate, axCalc, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal. 3 meanings.

- axCalc, axChatCloud, axChatLocal, axDown, axFile, axJSON, axPreview and axTerminal: Find.
- axAutomate, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Find in the list.
- axGIT: Find in the text.

### Ctrl+Page Down

Bundle key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Last item of the section.
- axDown and axPreview: End of the heading section.
- axJSON: Last sibling.

### Ctrl+Page Up

Bundle key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: First item of the section.
- axDown and axPreview: Start of the heading section.
- axJSON: First sibling.

### Shift+Alt+Down arrow

Window key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Move the section down.
- axJSON: Parent down.
- axDown: Section down.

### Shift+Alt+Page Down

Window key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Move the section last.
- axJSON: Parent last.
- axDown: Section last among its level.

### Shift+Alt+Page Up

Window key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Move the section first.
- axJSON: Parent first.
- axDown: Section first among its level.

### Shift+Alt+Up arrow

Window key, in axAutomate, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Move the section up.
- axJSON: Parent up.
- axDown: Section up.

### F5

Window key, in axAutomate, axFile, axGIT, axMCP, axPass, axPreview, axProcess, axStart, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axPass, axProcess, axTask and axTemplate: Refresh.
- axStart: Refresh programs.
- axPreview: Reload.

### Ctrl+Shift+Down arrow

Bundle key, in axAutomate, axDown, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess and axTask. 3 meanings.

- axAutomate, axGIT, axMCP, axMedia, axPass, axProcess and axTask: Next section.
- axDown and axPreview: Heading.
- axJSON: Next sibling of the parent.

### Ctrl+Shift+Up arrow

Bundle key, in axAutomate, axDown, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess and axTask. 3 meanings.

- axAutomate, axGIT, axMCP, axMedia, axPass, axProcess and axTask: Previous section.
- axDown and axPreview: Heading.
- axJSON: Previous sibling of the parent.

### Applications key

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: The Context menu.
- axAutomate, axMCP, axPass, axTask and axTemplate: The field's menu.
- axFile: The line's menu.

### Right arrow

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Into the list.
- axAutomate, axMCP, axPass, axTask and axTemplate: The next value of the field.
- axTask: Open it where it lives.

### Space

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Select or deselect.
- axAutomate, axMCP, axPass, axTask and axTemplate: Check the field.
- axFile: Select or deselect this entry.

### Shift+F10

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: The Context menu.
- axAutomate, axMCP, axPass, axTask and axTemplate: The field's menu.
- axFile: The line's menu.

### Ctrl+Period

Bundle key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 3 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: The Context menu.
- axAutomate, axMCP, axPass, axTask and axTemplate: The field's menu.
- axFile: The line's menu.

### F12

Window key, in axDown, axFile, axJSON, axMedia and axPreview. 3 meanings.

- axDown, axJSON and axPreview: Go to line.
- axFile: Go to folder.
- axMedia: Go to time.

### Ctrl+Shift+N

Window key, in axAutomate, axFile, axMCP, axPass and axTask. 3 meanings.

- axAutomate, axMCP, axPass and axTask: New list.
- axFile: New folder.
- axPass: New group.

### Ctrl+S

Bundle key, in axCalc, axChatLocal, axDown and axJSON. 3 meanings.

- axDown and axJSON: Save.
- axChatLocal: Save conversation as text.
- axCalc: Save history.

### Ctrl+T

Window key, in axDown, axFile, axGIT and axPreview. 3 meanings.

- axDown and axPreview: Table.
- axFile: New text file.
- axGIT: Open in axTerminal.

### Ctrl+Shift+S

Window key, in axDown, axGIT, axJSON and axMCP. 3 meanings.

- axDown and axJSON: Save as.
- axGIT: Stage.
- axMCP: Stop.

### Ctrl+1

Window key, in axDown, axPreview and axTask. 3 meanings.

- axDown and axPreview: Heading level 1.
- axTask: Action key 1.
- axTask: Next heading level 1.

### Ctrl+2

Window key, in axDown, axPreview and axTask. 3 meanings.

- axDown and axPreview: Heading level 2.
- axTask: Action key 2.
- axTask: Next heading level 2.

### Ctrl+3

Window key, in axDown, axPreview and axTask. 3 meanings.

- axDown and axPreview: Heading level 3.
- axTask: Action key 3.
- axTask: Next heading level 3.

### Ctrl+B

Window key, in axDown, axPass and axTemplate. 3 meanings.

- axDown: Bold.
- axPass: Copy user name.
- axTemplate: Open the browser.

### Ctrl+R

Window key, in axAutomate, axGIT and axJSON. 3 meanings.

- axGIT: Fetch.
- axJSON: Format.
- axAutomate: Run.

### Ctrl+Shift+1

Window key, in axDown, axPreview and axTask. 3 meanings.

- axDown and axPreview: Heading level 1.
- axTask: Action key Shift+1.
- axTask: Previous heading level 1.

### Ctrl+Shift+2

Window key, in axDown, axPreview and axTask. 3 meanings.

- axDown and axPreview: Heading level 2.
- axTask: Action key Shift+2.
- axTask: Previous heading level 2.

### Ctrl+Shift+3

Window key, in axDown, axPreview and axTask. 3 meanings.

- axDown and axPreview: Heading level 3.
- axTask: Action key Shift+3.
- axTask: Previous heading level 3.

### Shift+Enter

Window key, in axClip, axFile and axTemplate. 3 meanings.

- axClip: Copy without pasting.
- axTemplate: Copy without putting in.
- axFile: Preview.

### Ctrl+Shift+C

Window key, in axCalc and axFile. 3 meanings.

- axCalc: Copy answer.
- axFile: Copy path.
- axFile: Copy paths.

### F3

Bundle key, in axAutomate, axCalc, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal. 2 meanings.

- axAutomate, axCalc, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal: Find next.
- axGIT: Find next in the text.

### Shift+F3

Bundle key, in axAutomate, axCalc, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal. 2 meanings.

- axAutomate, axCalc, axChatCloud, axChatLocal, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal: Find previous.
- axGIT: Find previous in the text.

### Ctrl+Delete

Window key, in axAutomate, axCalc, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 2 meanings.

- axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Clear the filter.
- axCalc: Clear the field.

### Backspace

Window key, in axAutomate, axFile, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate. 2 meanings.

- axAutomate, axGIT, axMCP, axMedia, axPass, axProcess, axTask and axTemplate: Up a level.
- axFile: Up one level.

### Ctrl+4

Window key, in axDown, axPreview and axTask. 2 meanings.

- axDown and axPreview: Heading level 4.
- axTask: Action key 4.

### Ctrl+5

Window key, in axDown, axPreview and axTask. 2 meanings.

- axDown and axPreview: Heading level 5.
- axTask: Action key 5.

### Ctrl+6

Window key, in axDown, axPreview and axTask. 2 meanings.

- axDown and axPreview: Heading level 6.
- axTask: Action key 6.

### Ctrl+H

Window key, in axDown, axPreview and axTask. 2 meanings.

- axDown and axPreview: Heading.
- axTask: Hide done tasks.

### Ctrl+Q

Window key, in axDown, axFile and axPreview. 2 meanings.

- axDown and axPreview: Block quote.
- axFile: Add to axMedia's queue.

### Ctrl+Shift+4

Window key, in axDown, axPreview and axTask. 2 meanings.

- axDown and axPreview: Heading level 4.
- axTask: Action key Shift+4.

### Ctrl+Shift+5

Window key, in axDown, axPreview and axTask. 2 meanings.

- axDown and axPreview: Heading level 5.
- axTask: Action key Shift+5.

### Ctrl+Shift+6

Window key, in axDown, axPreview and axTask. 2 meanings.

- axDown and axPreview: Heading level 6.
- axTask: Action key Shift+6.

### Ctrl+Shift+I

Window key, in axDown, axJSON and axPreview. 2 meanings.

- axDown and axPreview: List item.
- axJSON: Item.

### Ctrl+Shift+K

Window key, in axDown, axJSON and axPreview. 2 meanings.

- axDown and axPreview: Link.
- axJSON: Key.

### Ctrl+Shift+L

Window key, in axDown, axJSON and axPreview. 2 meanings.

- axDown and axPreview: List.
- axJSON: Array.

### Ctrl+Shift+T

Window key, in axDown, axPreview and axTask. 2 meanings.

- axDown and axPreview: Table.
- axTask: New list from a template.

### Ctrl+Shift+Delete

Window key, in axCalc, axClip and axTerminal. 2 meanings.

- axCalc and axClip: Clear history.
- axTerminal: Clear transcript.

### Ctrl+U

Window key, in axMedia and axPass. 2 meanings.

- axMedia: Faster.
- axPass: Open URL.

### Ctrl+Shift+R

Window key, in axChatCloud and axTerminal. 2 meanings.

- axChatCloud: Force Claude to restart.
- axTerminal: Restart shell.

### Ctrl+Shift+U

Window key, in axGIT and axMedia. 2 meanings.

- axMedia: Slower.
- axGIT: Unstage.

### Alt+Left arrow

Window key, in axDown and axJSON. 2 meanings.

- axDown: List item shallower.
- axJSON: Value out of its parent.

### Shift+Alt+Left arrow

Window key, in axDown and axJSON. 2 meanings.

- axDown: Heading shallower.
- axJSON: Parent out of its own parent.

### Alt+Right arrow

Window key, in axDown and axJSON. 2 meanings.

- axDown: List item deeper.
- axJSON: Value into the one before.

### Shift+Alt+Right arrow

Window key, in axDown and axJSON. 2 meanings.

- axDown: Heading deeper.
- axJSON: Parent into the one before.

## Bundle keys with no command in the inventory

These are keys of `BundleKeys` that work inside a text or a control and are no command of a window's list.

- Ctrl+Comma: `BundleKeys.CommandPaletteAlso`.
- Ctrl+Space: `BundleKeys.ToggleMode`.
- Shift+Alt+Enter: `BundleKeys.NewLineAtEnd`.

## Key families, settled

From `docs/axKit/key-families.json`. A family is a pattern of keys and the one kind of thing such a key would do;
a misfit is a command on a key of the pattern that does another kind of thing today. The families are a draft
for the maintainer to settle: the first keys moved for them on 2026-11-16 (the places and views, to Alt+1, 2 and 3), and no test holds a key to its family.

### Ctrl+Shift+Space and Ctrl+Shift+punctuation: bring up axKit from anywhere in Windows

0 keys of the inventory. No misfits.

### Ctrl+punctuation: the in-window partner of the same key with Ctrl+Shift

2 keys of the inventory. No misfits.

### Space and Ctrl+Space: select, or toggle

1 key of the inventory. No misfits.

### Ctrl+letter: act on what is selected

24 keys of the inventory. 14 misfits.

Windows' own keys, not counted: Ctrl+A, Ctrl+C, Ctrl+F, Ctrl+N, Ctrl+O, Ctrl+S, Ctrl+V, Ctrl+X, Ctrl+Y and Ctrl+Z.

- Ctrl+E, axJSON: Error. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+H, axDown and axPreview: Heading. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+I, axDown and axPreview: List item. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+I, axJSON: Item. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+J, axJSON: Object. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+K, axDown and axPreview: Link. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+K, axJSON: Key. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+L, axDown and axPreview: List. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+L, axJSON: Array. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+M, axChatCloud and axTerminal: Background music on or off. Its kind: toggle or play; a switch of the window, taken as an act on it, M for music.
- Ctrl+P, axClip: Pause recording. Its kind: toggle or play; a switch of the window, taken as an act on it, P for pause.
- Ctrl+P, axDown and axPreview: Paragraph. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+Q, axDown and axPreview: Block quote. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+T, axDown and axPreview: Table. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.

### Ctrl+digit: the window's own numbered action

9 keys of the inventory. No misfits.

### Ctrl+Shift+digit: go to the previous heading of that level

9 keys of the inventory. No misfits.

### Alt+digit: go to a place or view of the window

4 keys of the inventory. No misfits.

### Ctrl+Shift+letter: the reverse or the wider form of the same letter with Ctrl

20 keys of the inventory. 3 misfits.

- Ctrl+Shift+N, axFile: New folder. Its kind: makes a new thing; File Explorer's own key for it, and Ctrl+N there is New window.
- Ctrl+Shift+R, axTerminal: Restart shell. Its kind: acts on the program; as in a web browser, Ctrl+Shift+R is the heavier reload.
- Ctrl+Shift+R, axChatCloud: Force Claude to restart. Its kind: acts on the program; as in a web browser, Ctrl+Shift+R is the heavier reload, the same key as axTerminal's.

### Ctrl+F-key: open a standalone app

12 keys of the inventory. No misfits.

### Ctrl+Shift+F-key: open an access layer

7 keys of the inventory. No misfits.

### F-keys (F1 to F12 alone): say or show

11 keys of the inventory. 14 misfits.

- F2, axAutomate, axFile, axMCP, axPass, axTask and axTemplate: Rename. Its kind: act on what is selected; Windows' own key for it.
- F3, axAutomate, axCalc, axChatCloud, axDown, axFile, axGIT, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axTask, axTemplate and axTerminal: Find next. Its kind: go to a place; a bundle key, Windows' own key for find next, as in Notepad.
- F3, axGIT: Find next in the text. Its kind: go to a place; the same key, in the text pane.
- F4, every app: Send a report. Its kind: open or confirm; a bundle key, which shows the report's form.
- F5, axAutomate, axFile, axGIT, axMCP, axPass, axProcess, axTask and axTemplate: Refresh. Its kind: reads again; Windows' own key for it.
- F5, axStart: Refresh programs. Its kind: reads again; Windows' own key for refresh.
- F5, axPreview: Reload. Its kind: reads again; Windows' own key for refresh, as in a web browser.
- F6, axAutomate, axMCP, axPass, axTask and axTemplate: Switch between the navigator and the detail pane. Its kind: move between panes; a bundle key, Windows' own key for the next pane.
- F6, axPreview: Between the text and the details. Its kind: move between panes; Windows' own key for the next pane.
- F6, axDown and axJSON: Between the text and the field under it. Its kind: move between panes; Windows' own key for the next pane.
- F6, axCalc, axChatCloud and axTerminal: Switch between the view and the field. Its kind: move between panes; Windows' own key for the next pane.
- F6, axGIT: Switch between the list and the text. Its kind: move between panes; Windows' own key for the next pane.
- F6, axMedia and axProcess: Back to the list. Its kind: move between panes; Windows' own key for the next pane.
- F6, axFile: Switch between the list and the Favorites list. Its kind: move between panes; Windows' own key for the next pane.

### Shift+F-key, and the Applications key: the reverse or the other form of the same F-key

4 keys of the inventory. No misfits.

Windows' own keys, not counted: Shift+F10 and Applications key.

### Enter: open or confirm

1 key of the inventory. No misfits.

### Enter with Ctrl, Shift or Alt: another form of open or confirm

4 keys of the inventory. No misfits.

Windows' own keys, not counted: Alt+Enter and Ctrl+Shift+Enter.

### Escape and Shift+Escape: go back or close; with Shift, Escape sent to the program under the window

2 keys of the inventory. No misfits.

### Delete, Ctrl+Delete and Ctrl+Shift+Delete: remove

3 keys of the inventory. No misfits.

### Ctrl+Tab and Ctrl+Shift+Tab: move between panes

2 keys of the inventory. No misfits.

### The arrows, Page Up, Page Down, Tab, Shift+Tab and Backspace: move through what you are on

9 keys of the inventory. No misfits.

Windows' own keys, not counted: Up arrow, Down arrow, Left arrow, Right arrow, Page Up, Page Down, Tab, Shift+Tab and Backspace.

### Shift with an arrow, Home, End or Space: select

5 keys of the inventory. No misfits.

Windows' own keys, not counted: Shift+Up arrow, Shift+Down arrow, Shift+Home and Shift+End.

### Ctrl or Ctrl+Shift with an arrow, Ctrl with Home, End, Page Up or Page Down: move by the unit, or with Shift by its parent; Page to the parent's edge

12 keys of the inventory. No misfits.

### Alt or Alt+Shift with an arrow, Page Up or Page Down: act on what you are on: moving it, or its choices

12 keys of the inventory. No misfits.

### Ctrl+Plus and Ctrl+Minus: make the text larger or smaller

2 keys of the inventory. No misfits.

Windows' own keys, not counted: Ctrl+Plus and Ctrl+Minus.

### A letter alone, or with Shift: in a view you read, a quick command: go to the next thing of a kind, or say something

1 key of the inventory. No misfits.

### Alt+letter: open a menu

0 keys of the inventory. No misfits.
