# Key map

Written by `tools/key-map.ps1` from `docs/axKit/window-commands.json`, `src/AxKit.Forms/BundleKeys.cs` and
`docs/axKit/key-families.json`; never edit it by hand. Every key of every window and what it does in each app.

The inventory holds 1134 commands with a key in 18 apps, on 158 different keys, counting the
second keys some commands answer. 72 keys have one meaning wherever they are; 86 have several.
27 of them are bundle keys, the ones of `BundleKeys`, which are the same in every window; the others
are window keys, each in its window's own table.

A key has one meaning when every command on it carries the same name in every app. The inventory lists the
commands of each app's window; the keys of a text box or a list itself (the arrows, typing) are not in it.

## Keys with one meaning everywhere

In this order: plain keys, F-keys, Ctrl, Ctrl+Shift, Alt, others.

- L. Window key, in axRead alone: Say the line.
- Down arrow. Window key, in axClipboard, axOpen and axTemplate: Next match.
- Page Down. Bundle key, in axClipboard, axOpen and axTemplate: Page down.
- Page Up. Bundle key, in axClipboard, axOpen and axTemplate: Page up.
- Up arrow. Window key, in axClipboard, axOpen and axTemplate: Previous match.
- F1. Bundle key, in every app: Command palette.
- Ctrl+F1. Window key, in every app: axOpen.
- Ctrl+Shift+F1. Window key, in every app: axTerminal, access layer for your shell.
- Shift+F1. Bundle key, in every app: Ask about this window.
- F2. Window key, in axFile, axList, axMCP, axPass, axTemplate and axWorkflow: Rename.
- Ctrl+F2. Window key, in every app: axFile.
- F3. Bundle key, in axCalc, axChatCloud, axChatLocal, axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead, axTemplate, axTerminal and axWorkflow: Find next.
- Ctrl+F3. Window key, in every app: axClipboard.
- Ctrl+Shift+F3. Window key, in every app: axPass, access layer for KeePassXC.
- Shift+F3. Bundle key, in axCalc, axChatCloud, axChatLocal, axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead, axTemplate, axTerminal and axWorkflow: Find previous.
- F4. Bundle key, in every app: Send a report.
- Ctrl+F4. Window key, in every app: axTemplate.
- Ctrl+F5. Window key, in every app: axDown.
- Ctrl+Shift+F5. Window key, in every app: axChatCloud, access layer for Claude Code.
- Ctrl+F6. Window key, in every app: axJSON.
- Ctrl+Shift+F6. Window key, in every app: axChatLocal, access layer for language model servers.
- Ctrl+F7. Window key, in every app: axRead.
- Ctrl+F8. Window key, in every app: axMedia.
- F9. Bundle key, in every app: Say the status.
- Ctrl+F9. Window key, in every app: axList.
- Ctrl+Shift+F9. Window key, in every app: axHelp, access layer for Claude Code.
- Ctrl+F10. Window key, in every app: axCalc.
- Ctrl+Shift+F10. Window key, in every app: axMCP, access layer for MCP servers.
- F11. Window key, in axDown, axJSON and axRead: Word wrap.
- Ctrl+F11. Window key, in every app: axProcess.
- Ctrl+F12. Window key, in every app: axWorkflow.
- Shift+F12. Window key, in axDown, axJSON and axRead: Say the line number.
- Ctrl+7. Window key, in axList alone: Action key 7.
- Ctrl+8. Window key, in axList alone: Action key 8.
- Ctrl+9. Window key, in axList alone: Action key 9.
- Ctrl+V. Window key, in axFile alone: Paste.
- Ctrl+X. Window key, in axFile alone: Cut.
- Ctrl+Y. Window key, in axDown and axJSON: Redo.
- Ctrl+Z. Window key, in axDown, axFile, axJSON, axList, axMCP, axPass, axTemplate and axWorkflow: Undo.
- Ctrl+Down arrow. Bundle key, in axJSON alone: Next sibling.
- Ctrl+End. Window key, in axClipboard, axOpen and axTemplate: Last match.
- Ctrl+Home. Window key, in axClipboard, axOpen and axTemplate: First match.
- Ctrl+Left arrow. Window key, in axMedia alone: Back 15 seconds.
- Ctrl+Minus. Bundle key, in every app: Smaller text.
- Ctrl+Plus. Bundle key, in every app: Larger text.
- Ctrl+Right arrow. Window key, in axMedia alone: Forward 15 seconds.
- Ctrl+Slash. Bundle key, in every app: Ask about this window.
- Ctrl+Space. Bundle key, in axFile alone: Add to or remove from Bookmarks.
- Ctrl+Up arrow. Bundle key, in axJSON alone: Previous sibling.
- Ctrl+Shift+7. Window key, in axList alone: Action key Shift+7.
- Ctrl+Shift+8. Window key, in axList alone: Action key Shift+8.
- Ctrl+Shift+9. Window key, in axList alone: Action key Shift+9.
- Ctrl+Shift+A. Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Deselect all.
- Ctrl+Shift+D. Window key, in axJSON alone: Previous value.
- Ctrl+Shift+E. Window key, in axJSON alone: Error.
- Ctrl+Shift+F. Window key, in axList alone: Find in every list.
- Ctrl+Shift+H. Window key, in axDown and axRead: Heading.
- Ctrl+Shift+J. Window key, in axJSON alone: Object.
- Ctrl+Shift+O. Window key, in axMedia alone: Add folder.
- Ctrl+Shift+P. Window key, in axDown and axRead: Paragraph.
- Ctrl+Shift+Q. Window key, in axDown and axRead: Block quote.
- Ctrl+Shift+U. Window key, in axMedia alone: Slower.
- Ctrl+Shift+V. Window key, in axRead alone: Read the clipboard's picture.
- Ctrl+Shift+Z. Window key, in axDown and axJSON: Redo.
- Ctrl+Shift+Enter. Window key, in axOpen alone: Start as administrator.
- Ctrl+Shift+Left arrow. Window key, in axMedia alone: Previous file.
- Ctrl+Shift+Right arrow. Window key, in axMedia alone: Next file.
- Alt+0. Window key, in axList alone: All tasks.
- Alt+D. Window key, in axFile alone: Go to folder.
- Alt+Enter. Bundle key, in axFile alone: Properties.
- Shift+Escape. Window key, in axTerminal alone: Send Escape.
- Shift+Space. Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Select to here.

## Keys whose meaning differs

The most spread first: the number of meanings, then the number of apps.

### Enter

Window key, in axCalc, axChatLocal, axClipboard, axFile, axHelp, axList, axMCP, axMedia, axOpen, axPass, axProcess, axRead, axTemplate and axWorkflow. 20 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Open.
- axList, axMCP, axPass, axTemplate and axWorkflow: Change the field.
- axList and axTemplate: Open its form.
- axCalc: Answer.
- axList: Change.
- axProcess: Details.
- axFile: Go to the folder typed.
- axList: Open it where it lives.
- axPass: Open its fields.
- axHelp: Open the conversation.
- axRead: Open the detail.
- axList: Open the file in axJSON.
- axClipboard: Paste.
- axMedia: Play.
- axTemplate: Put in.
- axMCP: Read the resource.
- axChatLocal: Send: Enter in the message field.
- axOpen: Start.
- axMCP: Start, or open.
- axPass: Unlock.

### Ctrl+Enter

Bundle key, in axChatCloud, axChatLocal, axDown, axFile, axHelp, axJSON, axList, axMedia, axPass, axProcess, axTemplate, axTerminal and axWorkflow. 13 meanings.

- axChatCloud and axChatLocal: Send the message.
- axTemplate: Copy its text.
- axPass: Copy password.
- axList: Done or not done.
- axProcess: End process.
- axDown: New section or list item.
- axHelp: Open the conversation.
- axMedia: Play, pause or resume.
- axFile: Preview.
- axTemplate: Put in, with that program's selection.
- axWorkflow: Run.
- axJSON: Save.
- axTerminal: Send the command.

### Ctrl+N

Window key, in axChatCloud, axChatLocal, axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axRead, axTemplate, axTerminal and axWorkflow. 8 meanings.

- axList, axMCP, axPass, axTemplate and axWorkflow: New item.
- axFile, axMedia and axRead: New window.
- axDown and axJSON: New.
- axChatCloud and axTerminal: New session.
- axMCP: Add server.
- axChatLocal: New conversation.
- axPass: New entry.
- axTemplate: New template.

### Escape

Window key, in axCalc, axChatLocal, axClipboard, axFile, axHelp, axList, axMCP, axMedia, axOpen, axPass, axProcess, axTemplate and axWorkflow. 7 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Deselect all.
- axList, axMCP, axPass, axTemplate and axWorkflow: To the navigator.
- axClipboard, axHelp, axOpen and axTemplate: Hide.
- axList: Back from the search.
- axCalc: Back: in the field, nothing to go back to.
- axFile: Put the folder's path back.
- axChatLocal: The guard: Escape sends nothing.

### F7

Bundle key, in axCalc, axChatCloud, axChatLocal, axClipboard, axList, axMCP, axMedia, axPass, axProcess, axTemplate, axTerminal and axWorkflow. 7 meanings.

- axClipboard, axList, axMCP, axPass, axTemplate and axWorkflow: Read in full.
- axChatCloud: Claude's question again.
- axChatLocal: Safety.
- axCalc: Say the last answer.
- axProcess: Summary.
- axMedia: What is playing.
- axTerminal: What is running.

### F8

Window key, in axCalc, axChatCloud, axChatLocal, axFile, axList, axMedia, axOpen, axTerminal and axWorkflow. 7 meanings.

- axFile, axMedia and axOpen: Information.
- axCalc: Answer in other bases.
- axList: Read with details.
- axTerminal: Say current folder.
- axChatLocal: Say the details.
- axWorkflow: The last run's report.
- axChatCloud: What runs in the background.

### Ctrl+O

Window key, in axDown, axFile, axHelp, axJSON, axMedia, axOpen, axPass, axRead and axWorkflow. 7 meanings.

- axDown, axJSON and axRead: Open.
- axMedia: Add files.
- axWorkflow: Open a folder of workflows.
- axPass: Open database.
- axOpen: Open file location.
- axFile: Open folder.
- axHelp: Open the last screenshot in axRead.

### F6

Bundle key, in axCalc, axChatCloud, axChatLocal, axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead, axTemplate, axTerminal and axWorkflow. 6 meanings.

- axList, axMCP, axPass, axTemplate and axWorkflow: Switch between the navigator and the detail pane.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axMedia and axProcess: Back to the list.
- axDown and axJSON: Between the text and the field under it.
- axRead: Between the text and the details.
- axFile: Switch between the list and the address field.

### Ctrl+Tab

Bundle key, in axCalc, axChatCloud, axChatLocal, axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead, axTemplate, axTerminal and axWorkflow. 6 meanings.

- axList, axMCP, axPass, axTemplate and axWorkflow: Switch between the navigator and the detail pane.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axMedia and axProcess: Back to the list.
- axDown and axJSON: Between the text and the field under it.
- axRead: Between the text and the details.
- axFile: Switch between the list and the address field.

### Ctrl+Shift+Tab

Bundle key, in axCalc, axChatCloud, axChatLocal, axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead, axTemplate, axTerminal and axWorkflow. 6 meanings.

- axList, axMCP, axPass, axTemplate and axWorkflow: Switch between the navigator and the detail pane.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axMedia and axProcess: Back to the list.
- axDown and axJSON: Between the text and the field under it.
- axRead: Between the text and the details.
- axFile: Switch between the list and the address field.

### Alt+Down arrow

Window key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axTemplate, axTerminal and axWorkflow. 6 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Move the item down.
- axDown: Line down.
- axList: Move down in the list.
- axTerminal: Recent commands.
- axFile: The next completion.
- axJSON: Value down.

### Delete

Window key, in axChatLocal, axClipboard, axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 6 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Delete.
- axClipboard, axMCP and axMedia: Remove.
- axList and axTemplate: Archive.
- axProcess: End process.
- axChatLocal: Remove the kept conversation: Delete in Open a conversation's list.
- axPass: To the Recycle Bin.

### Shift+Down arrow

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 6 meanings.

- axFile and axPass: Select to the next entry.
- axList and axProcess: Select to the next item.
- axMedia: Select to the next file.
- axMCP: Select to the next server.
- axTemplate: Select to the next template.
- axWorkflow: Select to the next workflow.

### Shift+End

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 6 meanings.

- axFile and axPass: Select to the last entry.
- axList and axProcess: Select to the last item.
- axMedia: Select to the last file.
- axMCP: Select to the last server.
- axTemplate: Select to the last template.
- axWorkflow: Select to the last workflow.

### Shift+Home

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 6 meanings.

- axFile and axPass: Select to the first entry.
- axList and axProcess: Select to the first item.
- axMedia: Select to the first file.
- axMCP: Select to the first server.
- axTemplate: Select to the first template.
- axWorkflow: Select to the first workflow.

### Shift+Up arrow

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 6 meanings.

- axFile and axPass: Select to the previous entry.
- axList and axProcess: Select to the previous item.
- axMedia: Select to the previous file.
- axMCP: Select to the previous server.
- axTemplate: Select to the previous template.
- axWorkflow: Select to the previous workflow.

### Tab

Window key, in axCalc, axChatCloud, axChatLocal, axFile, axList, axMCP, axPass, axTemplate, axTerminal and axWorkflow. 5 meanings.

- axList, axMCP, axPass, axTemplate and axWorkflow: To the detail pane.
- axList, axMCP, axPass, axTemplate and axWorkflow: To the navigator.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axFile: To the address field.
- axFile: To the list.

### Alt+Up arrow

Window key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 5 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Move the item up.
- axDown: Line up.
- axList: Move up in the list.
- axFile: The previous completion.
- axJSON: Value up.

### Shift+Tab

Window key, in axCalc, axChatCloud, axChatLocal, axFile, axList, axMCP, axPass, axTemplate, axTerminal and axWorkflow. 5 meanings.

- axList, axMCP, axPass, axTemplate and axWorkflow: To the detail pane.
- axList, axMCP, axPass, axTemplate and axWorkflow: To the navigator.
- axCalc, axChatCloud, axChatLocal and axTerminal: Switch between the view and the field.
- axFile: To the address field.
- axFile: To the list.

### Ctrl+M

Window key, in axChatCloud, axChatLocal, axJSON, axList, axPass and axTerminal. 5 meanings.

- axChatCloud, axChatLocal and axTerminal: Background music on or off.
- axJSON: Add a member.
- axPass: Move to a group.
- axList: Move to a list.
- axList: Move to section.

### Ctrl+J

Window key, in axJSON, axList, axTemplate and axWorkflow. 5 meanings.

- axList: Edit the list's configuration.
- axJSON: Object.
- axList: Open in axJSON.
- axTemplate: Open its file in axJSON.
- axWorkflow: The workflow's file as text.

### Alt+Page Down

Window key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 4 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Move the item to the bottom of its section.
- axDown: Line to the bottom of the section.
- axList: Move to the bottom of the list.
- axJSON: Value last.

### Alt+Page Up

Window key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 4 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Move the item to the top of its section.
- axDown: Line to the top of the section.
- axList: Move to the top of the list.
- axJSON: Value first.

### Ctrl+I

Window key, in axChatCloud, axChatLocal, axDown, axJSON, axRead and axTerminal. 4 meanings.

- axChatCloud and axTerminal: Interrupt.
- axDown and axRead: List item.
- axJSON: Item.
- axChatLocal: Stop the reply.

### Ctrl+P

Window key, in axChatCloud, axClipboard, axDown, axJSON and axRead. 4 meanings.

- axDown and axRead: Paragraph.
- axJSON: Choose a value.
- axChatCloud: Next permission mode.
- axClipboard: Pause recording.

### Ctrl+B

Window key, in axDown, axFile, axPass and axTemplate. 4 meanings.

- axDown: Bold.
- axFile: Bookmarks.
- axPass: Copy user name.
- axTemplate: Open the browser.

### Ctrl+C

Window key, in axFile, axPass, axProcess and axRead. 4 meanings.

- axFile: Copy.
- axProcess: Copy line.
- axPass: Copy password.
- axRead: Copy the detail's value.

### Ctrl+E

Window key, in axJSON, axList, axProcess and axRead. 4 meanings.

- axRead: Edit in axDown.
- axJSON: Error.
- axList: Show in axFile.
- axProcess: Show program in axFile.

### Ctrl+Page Down

Bundle key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Last item of the section.
- axDown and axRead: End of the heading section.
- axJSON: Last sibling.

### Ctrl+Page Up

Bundle key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: First item of the section.
- axDown and axRead: Start of the heading section.
- axJSON: First sibling.

### Shift+Alt+Down arrow

Window key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Move the section down.
- axJSON: Parent down.
- axDown: Section down.

### Shift+Alt+Page Down

Window key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Move the section last.
- axJSON: Parent last.
- axDown: Section last among its level.

### Shift+Alt+Page Up

Window key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Move the section first.
- axJSON: Parent first.
- axDown: Section first among its level.

### Shift+Alt+Up arrow

Window key, in axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Move the section up.
- axJSON: Parent up.
- axDown: Section up.

### F5

Window key, in axFile, axList, axMCP, axOpen, axPass, axProcess, axRead, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axPass, axProcess, axTemplate and axWorkflow: Refresh.
- axOpen: Refresh programs.
- axRead: Reload.

### Ctrl+Shift+Down arrow

Bundle key, in axDown, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead and axWorkflow. 3 meanings.

- axList, axMCP, axMedia, axPass, axProcess and axWorkflow: Next section.
- axDown and axRead: Heading.
- axJSON: Next sibling of the parent.

### Ctrl+Shift+Up arrow

Bundle key, in axDown, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead and axWorkflow. 3 meanings.

- axList, axMCP, axMedia, axPass, axProcess and axWorkflow: Previous section.
- axDown and axRead: Heading.
- axJSON: Previous sibling of the parent.

### Left arrow

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Up a level.
- axList, axMCP, axPass, axTemplate and axWorkflow: The previous value of the field.
- axProcess: Up to This computer.

### Right arrow

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Into the list.
- axList, axMCP, axPass, axTemplate and axWorkflow: The next value of the field.
- axList: Open it where it lives.

### Space

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Select or deselect.
- axList, axMCP, axPass, axTemplate and axWorkflow: Check the field.
- axFile: Select or deselect this entry.

### Ctrl+A

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 3 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Select all.
- axPass: Select all entries.
- axMCP: Select all of your servers.

### Ctrl+K

Window key, in axCalc, axChatCloud, axChatLocal, axDown, axJSON, axRead and axTerminal. 3 meanings.

- axCalc, axChatCloud, axChatLocal and axTerminal: Bookmark this line.
- axDown and axRead: Link.
- axJSON: Key.

### F12

Window key, in axDown, axFile, axJSON, axMedia and axRead. 3 meanings.

- axDown, axJSON and axRead: Go to line.
- axFile: Go to folder.
- axMedia: Go to time.

### Ctrl+Shift+N

Window key, in axFile, axList, axMCP, axPass and axWorkflow. 3 meanings.

- axList, axMCP, axPass and axWorkflow: New list.
- axFile: New folder.
- axPass: New group.

### Ctrl+L

Window key, in axDown, axJSON, axPass and axRead. 3 meanings.

- axDown and axRead: List.
- axJSON: Array.
- axPass: Lock.

### Ctrl+Q

Window key, in axChatCloud, axDown, axFile and axRead. 3 meanings.

- axDown and axRead: Block quote.
- axFile: Add to axMedia's queue.
- axChatCloud: Claude's question again.

### Ctrl+S

Bundle key, in axCalc, axChatLocal, axDown and axJSON. 3 meanings.

- axDown and axJSON: Save.
- axChatLocal: Save conversation as text.
- axCalc: Save history.

### Alt+1

Window key, in axChatCloud, axChatLocal, axProcess and axTerminal. 3 meanings.

- axChatCloud and axChatLocal: Message field.
- axTerminal: Command field.
- axProcess: Processes.

### Alt+2

Window key, in axChatCloud, axChatLocal, axProcess and axTerminal. 3 meanings.

- axChatCloud and axChatLocal: Conversation.
- axProcess: Services.
- axTerminal: Terminal.

### Alt+3

Window key, in axChatCloud, axChatLocal, axProcess and axTerminal. 3 meanings.

- axChatCloud and axChatLocal: Latest response.
- axTerminal: Latest output.
- axProcess: Startup.

### Ctrl+1

Window key, in axDown, axList and axRead. 3 meanings.

- axDown and axRead: Heading level 1.
- axList: Action key 1.
- axList: Next heading level 1.

### Ctrl+2

Window key, in axDown, axList and axRead. 3 meanings.

- axDown and axRead: Heading level 2.
- axList: Action key 2.
- axList: Next heading level 2.

### Ctrl+3

Window key, in axDown, axList and axRead. 3 meanings.

- axDown and axRead: Heading level 3.
- axList: Action key 3.
- axList: Next heading level 3.

### Ctrl+D

Window key, in axHelp, axJSON and axList. 3 meanings.

- axJSON: Next value.
- axHelp: Put a picture file into the conversation.
- axList: Review due items.

### Ctrl+Shift+1

Window key, in axDown, axList and axRead. 3 meanings.

- axDown and axRead: Heading level 1.
- axList: Action key Shift+1.
- axList: Previous heading level 1.

### Ctrl+Shift+2

Window key, in axDown, axList and axRead. 3 meanings.

- axDown and axRead: Heading level 2.
- axList: Action key Shift+2.
- axList: Previous heading level 2.

### Ctrl+Shift+3

Window key, in axDown, axList and axRead. 3 meanings.

- axDown and axRead: Heading level 3.
- axList: Action key Shift+3.
- axList: Previous heading level 3.

### Alt+Left arrow

Window key, in axDown, axFile and axJSON. 3 meanings.

- axFile: Back a level.
- axDown: List item shallower.
- axJSON: Value out of its parent.

### Alt+Right arrow

Window key, in axDown, axFile and axJSON. 3 meanings.

- axFile: Into the completed folder.
- axDown: List item deeper.
- axJSON: Value into the one before.

### Shift+Enter

Window key, in axClipboard, axFile and axTemplate. 3 meanings.

- axClipboard: Copy without pasting.
- axTemplate: Copy without putting in.
- axFile: Preview.

### Ctrl+Shift+C

Window key, in axCalc and axFile. 3 meanings.

- axCalc: Copy answer.
- axFile: Copy path.
- axFile: Copy paths.

### Ctrl+F

Bundle key, in axCalc, axChatCloud, axChatLocal, axDown, axFile, axJSON, axList, axMCP, axMedia, axPass, axProcess, axRead, axTemplate, axTerminal and axWorkflow. 2 meanings.

- axCalc, axChatCloud, axChatLocal, axDown, axFile, axJSON, axRead and axTerminal: Find.
- axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Find in the list.

### Ctrl+Delete

Window key, in axCalc, axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 2 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Clear the filter.
- axCalc: Clear the field.

### Applications key

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 2 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: The Context menu.
- axList, axMCP, axPass, axTemplate and axWorkflow: The field's menu.

### Backspace

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 2 meanings.

- axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: Up a level.
- axFile: Up one level.

### Shift+F10

Window key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 2 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: The Context menu.
- axList, axMCP, axPass, axTemplate and axWorkflow: The field's menu.

### Ctrl+Period

Bundle key, in axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow. 2 meanings.

- axFile, axList, axMCP, axMedia, axPass, axProcess, axTemplate and axWorkflow: The Context menu.
- axList, axMCP, axPass, axTemplate and axWorkflow: The field's menu.

### Ctrl+4

Window key, in axDown, axList and axRead. 2 meanings.

- axDown and axRead: Heading level 4.
- axList: Action key 4.

### Ctrl+5

Window key, in axDown, axList and axRead. 2 meanings.

- axDown and axRead: Heading level 5.
- axList: Action key 5.

### Ctrl+6

Window key, in axDown, axList and axRead. 2 meanings.

- axDown and axRead: Heading level 6.
- axList: Action key 6.

### Ctrl+H

Window key, in axDown, axList and axRead. 2 meanings.

- axDown and axRead: Heading.
- axList: Hide done tasks.

### Ctrl+T

Window key, in axDown, axFile and axRead. 2 meanings.

- axDown and axRead: Table.
- axFile: New text file.

### Ctrl+Shift+4

Window key, in axDown, axList and axRead. 2 meanings.

- axDown and axRead: Heading level 4.
- axList: Action key Shift+4.

### Ctrl+Shift+5

Window key, in axDown, axList and axRead. 2 meanings.

- axDown and axRead: Heading level 5.
- axList: Action key Shift+5.

### Ctrl+Shift+6

Window key, in axDown, axList and axRead. 2 meanings.

- axDown and axRead: Heading level 6.
- axList: Action key Shift+6.

### Ctrl+Shift+I

Window key, in axDown, axJSON and axRead. 2 meanings.

- axDown and axRead: List item.
- axJSON: Item.

### Ctrl+Shift+K

Window key, in axDown, axJSON and axRead. 2 meanings.

- axDown and axRead: Link.
- axJSON: Key.

### Ctrl+Shift+L

Window key, in axDown, axJSON and axRead. 2 meanings.

- axDown and axRead: List.
- axJSON: Array.

### Ctrl+Shift+S

Window key, in axDown, axJSON and axMCP. 2 meanings.

- axDown and axJSON: Save as.
- axMCP: Stop.

### Ctrl+Shift+T

Window key, in axDown, axList and axRead. 2 meanings.

- axDown and axRead: Table.
- axList: New list from a template.

### Ctrl+Shift+Delete

Window key, in axCalc, axClipboard and axTerminal. 2 meanings.

- axCalc and axClipboard: Clear history.
- axTerminal: Clear transcript.

### Ctrl+R

Window key, in axJSON and axWorkflow. 2 meanings.

- axJSON: Format.
- axWorkflow: Run.

### Ctrl+U

Window key, in axMedia and axPass. 2 meanings.

- axMedia: Faster.
- axPass: Open URL.

### Ctrl+Shift+R

Window key, in axChatCloud and axTerminal. 2 meanings.

- axChatCloud: Force Claude to restart.
- axTerminal: Restart shell.

### Shift+Alt+Left arrow

Window key, in axDown and axJSON. 2 meanings.

- axDown: Heading shallower.
- axJSON: Parent out of its own parent.

### Shift+Alt+Right arrow

Window key, in axDown and axJSON. 2 meanings.

- axDown: Heading deeper.
- axJSON: Parent into the one before.

## Bundle keys with no command in the inventory

These are keys of `BundleKeys` that work inside a text or a control and are no command of a window's list.

- Ctrl+Comma: `BundleKeys.CommandPaletteAlso`.
- Shift+Alt+Enter: `BundleKeys.NewLineAtEnd`.

## Key families, settled

From `docs/axKit/key-families.json`. A family is a pattern of keys and the one kind of thing such a key would do;
a misfit is a command on a key of the pattern that does another kind of thing today.
The families are settled: each misfit left is an exception kept on purpose, its reason in its kind, and no test holds a key to its family.

### Ctrl+Shift+Space and Ctrl+Shift+punctuation: bring up axKit from anywhere in Windows

0 keys of the inventory. No misfits.

### Ctrl+punctuation: the in-window partner of the same key with Ctrl+Shift

2 keys of the inventory. No misfits.

### Space and Ctrl+Space: select, or toggle

2 keys of the inventory. No misfits.

### Ctrl+letter: act on what is selected

24 keys of the inventory. 14 misfits.

Windows' own keys, not counted: Ctrl+A, Ctrl+C, Ctrl+F, Ctrl+N, Ctrl+O, Ctrl+S, Ctrl+V, Ctrl+X, Ctrl+Y and Ctrl+Z.

- Ctrl+E, axJSON: Error. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+H, axDown and axRead: Heading. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+I, axDown and axRead: List item. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+I, axJSON: Item. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+J, axJSON: Object. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+K, axDown and axRead: Link. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+K, axJSON: Key. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+L, axDown and axRead: List. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+L, axJSON: Array. Its kind: go to a place; rule 2's line for a text: a jump key that works while you type.
- Ctrl+M, axChatCloud and axTerminal: Background music on or off. Its kind: toggle or play; a switch of the window, taken as an act on it, M for music.
- Ctrl+P, axClipboard: Pause recording. Its kind: toggle or play; a switch of the window, taken as an act on it, P for pause.
- Ctrl+P, axDown and axRead: Paragraph. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+Q, axDown and axRead: Block quote. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.
- Ctrl+T, axDown and axRead: Table. Its kind: go to a place; rule 2's line for a text: NVDA's browse-mode letter, a jump while you type.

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

6 keys of the inventory. No misfits.

### F-keys (F1 to F12 alone): say or show

11 keys of the inventory. 12 misfits.

- F2, axWorkflow, axFile, axMCP, axPass, axList and axTemplate: Rename. Its kind: act on what is selected; Windows' own key for it.
- F3, axWorkflow, axCalc, axChatCloud, axDown, axFile, axJSON, axMCP, axMedia, axPass, axRead, axProcess, axList, axTemplate and axTerminal: Find next. Its kind: go to a place; a bundle key, Windows' own key for find next, as in Notepad.
- F4, every app: Send a report. Its kind: open or confirm; a bundle key, which shows the report's form.
- F5, axWorkflow, axFile, axMCP, axPass, axProcess, axList and axTemplate: Refresh. Its kind: reads again; Windows' own key for it.
- F5, axOpen: Refresh programs. Its kind: reads again; Windows' own key for refresh.
- F5, axRead: Reload. Its kind: reads again; Windows' own key for refresh, as in a web browser.
- F6, axWorkflow, axMCP, axPass, axList and axTemplate: Switch between the navigator and the detail pane. Its kind: move between panes; a bundle key, Windows' own key for the next pane.
- F6, axRead: Between the text and the details. Its kind: move between panes; Windows' own key for the next pane.
- F6, axDown and axJSON: Between the text and the field under it. Its kind: move between panes; Windows' own key for the next pane.
- F6, axCalc, axChatCloud and axTerminal: Switch between the view and the field. Its kind: move between panes; Windows' own key for the next pane.
- F6, axMedia and axProcess: Back to the list. Its kind: move between panes; Windows' own key for the next pane.
- F6, axFile: Switch between the list and the address field. Its kind: move between panes; Windows' own key for the next pane.

### Shift+F-key, and the Applications key: the reverse or the other form of the same F-key

5 keys of the inventory. No misfits.

Windows' own keys, not counted: Shift+F10 and Applications key.

### Enter: open or confirm

1 key of the inventory. No misfits.

### Enter with Ctrl, Shift or Alt: another form of open or confirm

4 keys of the inventory. No misfits.

Windows' own keys, not counted: Alt+Enter and Ctrl+Shift+Enter.

### Escape and Shift+Escape: go back or close; with Shift, Escape sent to the program under the window, or in a question that came by itself leaving at once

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

1 key of the inventory. No misfits.
