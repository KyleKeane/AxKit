# axKit Tools: workflows

Written by `tools/workflows.ps1`; never edit it by hand. Every goal below is played by axKit's automated checks as it
is written here: the steps are what the check presses and types, and the lines under a step are what axKit says. A
line "You hear" gives what axKit says there; "something with" and words in quotes give a part of it. After "Type"
the text to type stands in quotes: the quotes and the full stop after them are not typed. The file names and the
words typed are the check's examples: use your own. Where a step names a command after its key, the key is that
command's in this version of axKit.

## Let an AI assistant read axKit, once you allow it

Starts with: Open axDown with the file notes.md.

### Turn on axKit Tools

1. Choose axKit Tools can read this app in the axKit menu, axKit Tools.
2. Press Enter.
    You hear: axDown, axKit Tools: read.

### Let an AI assistant read a window's text, state and commands

1. Ask Claude to read the window's text.
    The tool answers: First line of the notes.
2. Ask Claude to read the window's state.
    The tool answers: notes.md.
3. Ask Claude to list the window's commands.
    The tool answers with label: Save as.
4. Ask Claude to list the window's commands.
    The tool answers with menu: Session, Open recent file.
5. Ask Claude to list the window's commands.
    The tool answers with label: Select all.
6. Ask Claude to list the window's commands.
7. Ask Claude to list the window's commands.
8. Ask Claude to list the window's commands.
9. Ask Claude to list the window's commands.
10. Ask Claude to list the window's commands.
11. Ask Claude to list the window's commands.
12. Ask Claude to list axKit's apps.
    The tool answers with verb: pass.

### Let axKit Tools read every app

1. Choose Read on for all apps in the axKit menu, axKit Tools.
2. Press Enter.
    You hear: Every app but axClipboard, axPass and axChatLocal, axKit Tools: read.
3. Ask Claude to list the open windows.

### Turn off axKit Tools

1. Choose Off for all apps in the axKit menu, axKit Tools.
    You hear: Every app but axClipboard, axPass and axChatLocal, axKit Tools: none.
2. Ask Claude to list the open windows.
3. Ask Claude to read the window's text.
    The tool answers: error: axKit Tools are closed for axDown: axKit menu, axKit Tools, axKit Tools can read this app.

## Let an AI assistant run a window's commands

Starts with: Open axDown with the file notes.md.

### Let axKit Tools control an app

1. Choose axKit Tools can control this app in the axKit menu, axKit Tools.
    You hear: axKit Tools: read and control.

### Let an AI assistant run a window's command

1. Ask Claude to run the command Select all.
    The tool answers: axWorkflow ran Select all.
    You hear: axWorkflow ran Select all.

### Let an AI assistant change a setting

1. Ask Claude to run the command Say new line.
    The tool answers: error: The window has no command Say new line.

### Let an AI assistant run a command with its text

1. Ask Claude to run the command Find first with the text "second".
    The tool answers with ran: Find first.
    You hear: axWorkflow ran Find first with the text second.

### Stop axKit Tools from controlling an app

1. Choose axKit Tools can control this app in the axKit menu, axKit Tools.
    You hear: axDown, axKit Tools: read.
2. Ask Claude to run the command Select all.
    The tool answers: error: axKit Tools cannot control axDown.
3. Ask Claude to read the window's state.
    The tool answers: notes.md.

## Approve or deny an AI assistant before it acts

Starts with: Open axFile with the folder files.

### Read the explanation of a command an AI assistant asks to run

1. Press Ctrl+Enter (Preview; Context menu).
2. Press Enter.

### Allow a command an AI assistant asks to run

1. Press Down.
2. Press Ctrl+Enter (Preview; Context menu).
    You hear: axWorkflow ran New folder.

### Deny a command an AI assistant asks to run

1. Ask Claude to run the command Open.
    The tool answers: The window asks the user whether to run Open.
2. Press Escape.
    You hear: Escape again leaves: answers No.
3. Press Escape.
    You hear: Open not run.

## Let an AI assistant read and add tasks

Starts with: Open axList with the folder tasks.

### Let an AI assistant read the task lists

1. Ask Claude to list the task lists.
    The tool answers with name: alpha / Home.
2. Ask Claude to list the task lists.
    The tool answers with place: alpha.

### Let an AI assistant read a list's items

1. Ask Claude to read the items of the list personal.
    The tool answers with done left out: 1.
2. Ask Claude to read the items of the list Personal, the done ones too.
    The tool answers with title: Old chore.

### Let axKit Tools control axList, so that an AI assistant can add tasks

1. Choose axKit Tools can control this app in the axKit menu, axKit Tools.
    You hear: axList, axKit Tools: read and control.

### Let an AI assistant add a task

1. Ask Claude to add "Call the dentist" to the list Personal, with Due 2026-11-18 and Priority High.
    The tool answers with added: Call the dentist.
    You hear: axWorkflow added Call the dentist to Personal.

### Undo a task an AI assistant added

1. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: axWorkflow added Call the dentist to Personal.

### Let an AI assistant add a task to another list

1. Press Home.
2. Ask Claude to add "Post the parcel" to the list Errands.
    The tool answers with added: Post the parcel.
    You hear: axWorkflow added Post the parcel to Errands.

### Let an AI assistant add a task to a project's list

1. Ask Claude to add "Buy a washer" to the list home.
    You hear: axWorkflow added Buy a washer to alpha / Home.

### Stop axKit Tools from adding tasks

1. Choose axKit Tools can control this app in the axKit menu, axKit Tools.
    You hear: axList, axKit Tools: read.
2. Ask Claude to add "Call the dentist" to the list Personal.
    The tool answers: error: axKit Tools cannot control axList.

## Answer an AI assistant's request in a list, with the text still there

Starts with: Open axDown with the file notes.md.

### Read the caution of a command an AI assistant asks to run, from the list under the text

1. Press Ctrl+Enter (New section or list item; Actions menu).
2. Press Enter.

### Deny a command an AI assistant asks to run after reading its caution, and go back to the text

1. Press Escape.
    You hear: Escape again leaves: answers No.
2. Press Escape.
    You hear: Copy diagnostics not run.

## Let an AI assistant read a console window's conversation while you type

Starts with: Open axTerminal with the folder myproject.

### Let an AI assistant read the terminal while you type

1. Ask Claude to read the window's text.
    The tool answers: marker-for-axkit-tools.
2. Ask Claude to read the window's text.
    The tool answers with name: Command.
3. Ask Claude to read the window's state.
    The tool answers with message waits: nothing waits.

### Close axTerminal to axKit Tools again

1. Choose axKit Tools can read this app in the axKit menu, axKit Tools.
    You hear: axTerminal, axKit Tools: none.

## Let an AI assistant read a form's fields and move to one

Starts with: Open axTemplate.

### Let an AI assistant read the fields of a form

1. Press Ctrl+N.
2. Type "Thanks".
3. Ask Claude to read the window's state.
    The tool answers with value: Thanks.
4. Ask Claude to read the window's state.
    The tool answers with kind: text of several lines.

### Let an AI assistant move to a field of a form

1. Ask Claude to put the focus on the field Text.
    The tool answers with focused: Text.
    You hear: axWorkflow moved to Text.

## Answer the question a command an AI assistant ran asks you

Starts with: Open axCalc.

### Keep the history when a command an AI assistant ran asks to clear it

1. Press Escape.

## Open a sensitive window to axKit Tools until it closes

Starts with: Open axChatLocal.

### Open this window to axKit Tools

1. Choose Open this window to axKit Tools in the Session menu.
2. Press Enter.
    You hear: axChatLocal, axKit Tools: read.

### Close this window to axKit Tools

1. Choose the menu item Close this window to axKit Tools.
    You hear: axChatLocal, axKit Tools: none.
2. Ask Claude to list the open windows.
3. Ask Claude to read the window's state.
    The tool answers: error: No such window.

## A sensitive window that hides closes to axKit Tools

Starts with: Open axClipboard.

### Open axClipboard's window to axKit Tools

1. Choose Open this window to axKit Tools in the Session menu.
2. Press Enter.
    You hear: axClipboard, axKit Tools: read.
3. Ask Claude to list the open windows.
    The tool answers with app: axClipboard.

## Be asked before an AI assistant opens a file, starts a program or saves

Starts with: Open axDown with the file notes.md.

### Allow an AI assistant to save the file

1. Ask Claude to run the command Save.
    The tool answers: The window asks the user whether to run Save.
2. Press Down.
3. Press Ctrl+Enter (New section or list item; Actions menu).
    You hear: axWorkflow ran Save.

## Keep your settings and your files from a run through axKit Tools unless you say yes

Starts with: Open axJSON with the file data.json.

### Decline an AI assistant's request to save the file

1. Ask Claude to run the command Save.
    The tool answers: The window asks the user whether to run Save.
2. Press Escape.
    You hear: Escape again leaves: answers No.
3. Press Escape.
    You hear: Save not run.
4. Close the window.

## Hear a command an AI assistant runs in a window behind the one you are in

Starts with: Open axTerminal with the folder myproject.

### Hear a change an AI assistant runs in a window behind the one you are in

1. Open axTemplate.
2. Ask Claude to run the command Bookmark this line.
    The tool answers with ran: Bookmark this line.
    You hear: Bookmark this line, run by axWorkflow.

## Choose whether axClipboard's history stays when you open it to axKit Tools

Starts with: Open axClipboard.

### Keep the clipboard history when you open axClipboard to axKit Tools

1. Choose Open this window to axKit Tools in the Session menu.
2. Press Down.
3. Press Enter.
    You hear: axClipboard, axKit Tools: read.

### Clear the clipboard history as you open axClipboard to axKit Tools

1. Choose Open this window to axKit Tools in the Session menu.
2. Press Enter.
    You hear: Clipboard history cleared.
    You hear: axClipboard, axKit Tools: read.

## Be asked before an AI assistant takes away what Ctrl+Z cannot bring back

Starts with: Open axTerminal with the folder myproject.

### Keep the transcript when an AI assistant asks to clear it

1. Ask Claude to run the command Clear transcript.
    The tool answers: The window asks the user whether to run Clear transcript.
2. Press Escape.
    You hear: Escape again leaves: answers No.
3. Press Escape.
    You hear: Clear transcript not run.
4. Ask Claude to read the window's text.
    The tool answers: marker-kept-in-transcript.
5. Close the window.
6. Open axList with the folder tasks.
7. Type "pe".
8. Press Right.
9. Ask Claude to list the open windows.
    The tool answers with app: axList.
10. Ask Claude to add "Call the dentist" to the list Personal.
    The tool answers with added: Call the dentist.
    You hear: axWorkflow added Call the dentist to Personal.

### Hear which step an AI assistant's Undo would take back, and keep it

1. Ask Claude to run the command Undo.
    The tool answers: The window asks the user whether to run Undo.
2. Press Escape.
    You hear: Escape again leaves: answers No.
3. Press Escape.
    You hear: Undo not run.
4. Ask Claude to read the items of the list Personal.
    The tool answers with title: Call the dentist.

### Let an AI assistant's Undo take back the step it named

1. Ask Claude to run the command Undo.
    The tool answers: The window asks the user whether to run Undo.
2. Press Down.
3. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Undone: axWorkflow added Call the dentist to Personal.
4. Ask Claude to read the items of the list Personal.
5. Close the window.
6. Open axCalc.
7. Type "21".
8. Ask Claude to list the open windows.
    The tool answers with app: axCalc.

### Hear the field as an AI assistant's template would leave it, and keep the field

1. Ask Claude to run the command 1. Double it in the Actions menu, Insert template.
    The tool answers: The window asks the user whether to run 1. Double it.
2. Press Escape.
    You hear: Escape again leaves: answers No.
3. Press Escape.
    You hear: 1. Double it not run.
4. Close the window.
5. Open axDown with the file notes.md.
6. Type "Typed by the user.".
7. Ask Claude to list the open windows.
    The tool answers with app: axDown.

### Keep your typing when an AI assistant asks to undo it

1. Ask Claude to run the command Undo.
    The tool answers: The window asks the user whether to run Undo.
2. Press Escape.
    You hear: Escape again leaves: answers No.
3. Press Escape.
    You hear: Undo not run.
4. Ask Claude to read the window's text.
    The tool answers: Typed by the user.

## Keep an AI assistant from opening your password database

Starts with: Open axFile with the folder files.

### Say yes to an AI assistant's Open on a password database and hear that it was not done

1. Ask Claude to run the command Open.
    The tool answers: The window asks the user whether to run Open.
2. Press Down.
3. Press Ctrl+Enter (Preview; Context menu).
    You hear: Not done: a file of axPass is opened by the user, never through axKit Tools.
