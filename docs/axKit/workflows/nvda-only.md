# NVDA only: workflows

Written by `tools/workflows.ps1`; never edit it by hand. Every goal below is played by axKit's automated checks as it
is written here: the steps are what the check presses and types, and the lines under a step are what axKit says. A
line "You hear" gives what axKit says there; "something with" and words in quotes give a part of it. After "Type"
the text to type stands in quotes: the quotes and the full stop after them are not typed. The file names and the
words typed are the check's examples: use your own. Where a step names a command after its key, the key is that
command's in this version of axKit.

## Press Enter twice quickly on Clear history in the Actions menu, with NVDA listening

Starts with: Open axCalc.

### Hear that a doubled Enter on Clear history clears nothing

1. Press Alt+A.
2. Press End.
3. Press Up.
    NVDA says: Clear history.
4. Press Enter twice.
    NVDA says: Clear the history?

### Clear the history with Enter once the question was heard

1. Press Enter.
    You hear: History cleared.

## Use the window's keys from an open menu

Starts with: Open axCalc.

### Open another app with its key from an open menu

1. Press Alt+S.
    NVDA says: Save history.
2. Press Ctrl+F5 (axDown; axKit menu, Apps).
3. Go to the window that opened.
4. Close the window.
5. Go back to the first window.

## Hear the Claude Code menu open with its letter, with NVDA listening

Starts with: Open axChatCloud with the folder st.

### Open the Claude Code menu with Alt+L and hear its first item

1. Press Alt+L.
    NVDA says: Force Claude to restart.

## Hear a question arrive while reading the conversation, and go to it with Tab, with NVDA listening

Starts with: Open axChatCloud with the folder st.

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.
3. Type "Run the ping".
4. Press Alt+2 (Conversation; Navigation menu).
5. Choose Send message in the Actions menu (key: Enter in the message field).
    You hear: Sent.
    NVDA says: Attention. Permission request. Tab goes to it.
6. Press Tab.
    NVDA says: Claude asks to use Bash: ping -n 2 127.0.0.1. Asked by Claude, an AI: read the explanation before you allow it.
    NVDA says: No.
7. Press Down twice.
    NVDA says: Yes, once.
8. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear: Done. claude: pinged.

## Read a long reply with Say all while Claude writes

Starts with: Open axChatCloud with the folder read.

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.
3. Type "Write a numbered list of 40 lines, each naming a different vegetable with one full sentence about it, numbered 1 to 40, nothing else.".
4. Press Enter.
    You hear: Done.
5. Type "Now a numbered list of 120 lines, each naming a different fruit with one full sentence about it, numbered 1 to 120, nothing else.".
6. Press Enter.
7. Press Alt+2 (Conversation; Navigation menu).
8. Press Ctrl+Home.
9. Press NVDA+A.
    NVDA says: Input 1.
10. Press Ctrl+End.

## Interrupt Claude and hear it, with NVDA listening

Starts with: Open axChatCloud with the folder st.

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.
3. Type "Run the long ping".
4. Press Enter.
    You hear: Sent.
    NVDA says: Claude asks to use Bash.
5. Press Ctrl+I (Interrupt; Actions menu).
    You hear: Cancelled.
6. Press Ctrl+I (Interrupt; Actions menu).
    You hear: Interrupting.
    You hear: Interrupted.
7. Type "Still there?".
8. Press Enter.
    You hear: Sent.
    You hear: Done. claude: still here.

## Jump in the conversation with a letter key and hear the line, not the letter, with NVDA listening

Starts with: Open axChatCloud with the folder st.

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.
3. Type "Say ok".
4. Press Enter.
    You hear: Done. claude: ok.
5. Press Alt+2 (Conversation; Navigation menu).
6. Press Ctrl+Home.
7. Press O.
    You hear: Output 1 Reply from Claude heading level 1.
8. Press Shift+I.
    You hear: Input 1 heading level 1.
9. Press L.
    You hear: Line 1 of 6.
10. Press Escape.

## Hear a message queued while Claude works and taken, with NVDA listening

Starts with: Open axChatCloud with the folder st.

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.
3. Type "Run the ping".
4. Press Enter.
    You hear: Sent.
    NVDA says: Claude asks to use Bash.
5. Press Down twice.
    NVDA says: Yes, once.
6. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
7. Type "Second".
8. Press Enter.
    You hear: Queued.
    You hear: Message taken.
    You hear: Responding.
    You hear: claude: second answer.

## Hear a permission question read by the focus and answer it, with NVDA listening

Starts with: Open axChatCloud with the folder st.

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.
3. Type "Run the ping".
4. Press Enter.
    You hear: Sent.
    NVDA says: Attention.
    NVDA says: Claude asks to use Bash: ping -n 2 127.0.0.1. Asked by Claude, an AI: read the explanation before you allow it.
    NVDA says: No.
5. Press Down twice.
    NVDA says: Yes, once.
6. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear: Done. claude: pinged.

## Hear the stream's new answers and refusals

Starts with: Open axChatCloud with the folder st.

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.
3. Type "/hooks".
4. Press Enter.
    You hear: /hooks is not yet supported in axKit.
5. Press Ctrl+A, Delete.
6. Type "Write the file".
7. Press Enter.
    NVDA says: Claude asks to use Write.
    NVDA says: No.
8. Press Down.
    NVDA says: No, and tell Claude why.
9. Press Ctrl+Enter (Send the message).
    You hear: Sent: 2, No, and tell Claude why. Your words next.
    NVDA says: No, and tell Claude why chosen. Type your answer.
10. Type "Use notes.txt instead".
11. Press Enter.
    You hear: Sent: Use notes.txt instead.

## Hear a message sent, the reply and Done, with NVDA listening

Starts with: Open axChatCloud with the folder st.

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.
3. Type "Say ok".
4. Press Enter.
    You hear: Sent.
    You hear: Responding.
    You hear: Done. claude: ok.

## Hear a message queued while the model writes and taken, with NVDA listening

Starts with: Open axChatLocal.

You hear: Connected to llama.cpp server.
1. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
2. Press Enter.
    You hear: Lighthouses are towers or structures.
3. Type "Name three colours of the rainbow in one short sentence.".
4. Press Enter.
    You hear: Queued.
    You hear: Done. Message taken.
    You hear: Red, orange, and yellow are the primary colours of the rainbow. Done.

## Hear axChatLocal connect, a reply and Done, with NVDA listening

Starts with: Open axChatLocal.

You hear: Connected to llama.cpp server.
1. Type "Name three colours of the rainbow in one short sentence.".
2. Press Enter.
    You hear the sound Sent.
    You hear the sound Responding.
    You hear: Red, orange, and yellow are the primary colours of the rainbow. Done.

## Hear a reply stopped and a long reply's reading ended by a key, with NVDA listening

Starts with: Open axChatLocal.

You hear: Connected to llama.cpp server.
1. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
2. Press Enter.
    You hear: Lighthouses are towers or structures.
3. Press Ctrl+I (Stop the reply; Actions menu).
    You hear: Stopped.
4. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
5. Press Enter.
    You hear: Lighthouses are towers or structures.
6. Press End.
    You hear: Done.

## Hear axClip come up with the selected text as its search, with NVDA

Starts with: Open axDown with the file notes.md. Open axClip again, hidden.

### Hear axClip come up with the selected text in its field

1. Open axClip again with --search-key "axkitsel green".
2. Go to the window that opened.
    NVDA says: Search the clipboard edit selected axkitsel green.
    NVDA says: axkitsel green pear, 1 of 1.

### Quit axClip

1. Choose the menu item Quit axClip.

## Come back to the right place after a Windows dialog

Starts with: Open axDown with the file notes.md.

NVDA says: notes.md.
1. Press Ctrl+O (Open; Session menu).
2. Press Escape.

## Hear axDown's notices and palette with NVDA

Starts with: Open axDown with the file notes.md.

NVDA says: notes.md.
1. Press Ctrl+Comma.
    NVDA says: Search commands.
2. Press Escape.
    NVDA says: notes.md.
3. Press F1 (Command palette; Help menu).
    NVDA says: Search commands.
4. Type "save as".
    NVDA says: Save as, Session.
5. Press Escape.
    NVDA says: notes.md.

## Hear the path once at each arrival in the address field

Starts with: Open axFile with the folder p.

### Arrive in the address field by Alt+D from the list

1. Press Alt+D (Go to folder; Navigation menu).
    NVDA says: Address.

## Find a name backwards with Shift and a letter

Starts with: Open axFile with the folder f.

### Go back to the name before with Shift and its letter

1. Press End.
2. Press Shift+C twice.

## Move through a typed path by level with Alt and the arrows

Starts with: Open axFile with the folder p.

### Complete a path with Alt and Down, Alt let go

1. Press F12 (Go to folder; Navigation menu).
2. Type "p\in".
3. Press Alt+Down.
    You hear: inner-folder, folder, 1 of 1.

## Hear why axHelp took no screenshot, from another program, with NVDA

Starts with: Open axDown with the file notes.md. Open axHelp again, hidden. Go back to the first window.

### Hear that the screenshot could not be taken

1. Press Ctrl+Alt+Shift+F9.
    NVDA says: The screenshot could not be taken.
2. Press End.
3. Type "here".

## Hear why axHelp took no screenshot of a sensitive app's window, with NVDA

Starts with: Open axChatLocal. Open axHelp again, hidden. Go back to the first window.

### Hear that axHelp takes no picture of a sensitive app's window

1. Press Ctrl+Alt+Shift+F9.
    NVDA says: No screenshot: a sensitive app's window is in the picture.

## Hear axHelp's conversation come up with the selected text in its message field, with NVDA

Starts with: Open axChatCloud with the folder home\Documents\axKit\Claude, titled axHelp, hiding when it is closed, hidden. Open axHelp. Go back to the first window. Close the window.

### Hear the conversation come up with the selected text in its message field

1. Go to the axHelp window.
2. Open axHelp again with --selection "what does this error mean".
3. Go back to the first window.
    NVDA says: Message to Claude edit multi line selected what does this error mean.
    NVDA says: Text added to your message from another window, not sent.

### Close the conversation and quit axHelp

1. Choose End Claude and close this window in the Session menu.
2. Go to the axHelp window.
3. Choose Quit axHelp in the Session menu.

## Hear that Claude's working folder could not be made, from another program, with NVDA

Starts with: Open axDown with the file notes.md. Open axHelp again, hidden. Go back to the first window.

### Hear that the working folder could not be made, from the screenshot key

1. Press Ctrl+Alt+Shift+F9.
    NVDA says: Claude's working folder could not be made.
2. Press End.
3. Type "here".

### Hear that the working folder could not be made, from the conversation's key

1. Press Ctrl+Alt+Shift+F8.
    NVDA says: Claude's working folder could not be made.
2. Type "!".

## Hear axStart come up after it started with Windows, with NVDA

Starts with: Open axDown with the file notes.md. Open axStart again, hidden.

### Hear axStart come up the first time after it started with Windows

1. Press Ctrl+Alt+Shift+F6.
    NVDA says: Search programs.
2. Go to the window that opened.

### Hide axStart and hear it come up again

1. Press Escape.
2. Press Ctrl+Alt+Shift+F6.
    NVDA says: Search programs.

## Hear axStart come up with the selected text as its words searched, with NVDA

Starts with: Open axDown with the file notes.md. Open axStart again, hidden.

### Hear axStart come up with the selected text in its field

1. Open axStart again with --search-key calculator.
2. Go to the window that opened.
    NVDA says: Search programs edit selected calculator.
    NVDA says something with "Calculator, 1" in it.

## Add a task from another program with axStart's key, with NVDA

Starts with: Open axDown with the file notes.md. Open axStart again, hidden.

### Add a task from another program and go back to it

1. Press Ctrl+Alt+Shift+F6.
    NVDA says: Add a task.
2. Go to the window that opened.
3. Type "Buy stamps".
4. Press Enter.
    NVDA says: Added to Home.
    NVDA says: notes.md.
5. Go back to the first window.
6. Type "!".

### Add a task, fill in its details, and leave them with Escape

1. Press Ctrl+Alt+Shift+F6.
    NVDA says: Add a task.
2. Go to the window that opened.
3. Type "Send the report".
4. Press Tab.
    NVDA says: Home.
5. Press Down.
    NVDA says: Work.
6. Press Alt+D.
    NVDA says: Added to Work.
    NVDA says: Fields of Send the report.
7. Press Escape.
    NVDA says: Added to Work.
    NVDA says: notes.md.
8. Go back to the first window.
9. Type "?".

## Hear Add a task come up with the selected text as its title, with NVDA

Starts with: Open axDown with the file notes.md.

### Hear Add a task come up with the selected text as its title

1. Open axTask with --quick-add --selection "Buy stamps".
    NVDA says: Buy stamps.
    NVDA says: Add a task, form.

## Hear what another program changed in a list as you come back to axTask

Starts with: Open axTask with the folder tasks. Open axCalc.

### Hear the items another program added

1. Go back to the first window.
    You hear: List changed, 2 new.
2. Press Up.

## Put a template into a field of a form

Starts with: Open axTask with the folder tasks.

### Choose a template from a form field's menu

1. Press Enter.
2. Press Tab.
3. Press Shift+F10.
    NVDA says: Thanks.
4. Press Enter.
    You hear: Thanks inserted.
5. Press Escape.

## Hear why Replace at once put nothing in, from another program, with NVDA

Starts with: Open axDown with the file notes.md. Open axTemplate again, hidden. Go back to the first window.

### Hear that no text was taken

1. Press End.
2. Press Enter.
3. Press Ctrl+Alt+Shift+F3.
    NVDA says: No text taken.
4. Type "here".

### Hear that no template matches the word

1. Press End.
2. Press Enter.
3. Type "zzz".
4. Press Ctrl+Alt+Shift+F3.
    NVDA says: No matching template.
5. Type "!".

## Put a template into another window from axTemplate's launcher, with NVDA

Starts with: Open axDown with the file notes.md.

### Put a template in where the caret was

1. Press Shift+End.
2. Press Ctrl+C.
3. Press End.
4. Press Enter.
5. Open axTemplate's launcher.
    NVDA says: Search templates.
6. Type "thanks".
7. Press Down.
    NVDA says: Thanks, 1 of 1.
8. Press Enter.
9. Go back to the first window.
10. Type "friend".

### Put a template in around what is selected

1. Press Enter.
2. Type "word".
3. Press Shift+Home.
4. Open axTemplate's launcher again.
5. Go to the axTemplate window.
    NVDA says: Search templates.
6. Type "link".
7. Press Down.
    NVDA says: Link, 1 of 1.
8. Press Ctrl+Enter.
9. Go back to the first window.
10. Type "address".

### Search for templates with the selected text

1. Press End.
2. Press Enter.
3. Type "thanks".
4. Press Ctrl+Shift+Left.
5. Press Ctrl+Alt+Shift+F7.
    NVDA says: thanks.
6. Press Down.
    NVDA says: Thanks, 1 of 1.
7. Press Enter.
8. Go back to the first window.
9. Type "colleague".

### Replace a word at once

1. Press End.
2. Press Enter.
3. Type "link".
4. Press Ctrl+Alt+Shift+F3.
5. Type "site".

### Make a new template of the selected text

1. Press End.
2. Press Enter.
3. Type "Kind regards".
4. Press Shift+Home.
5. Press Ctrl+Alt+Shift+F5.
    NVDA says: New template.
6. Type "Regards".
7. Press Enter.
8. Go back to the first window.
9. Press End.
10. Press Enter.
11. Type "regards".
12. Press Ctrl+Alt+Shift+F3.
13. Type "!".

## Hear axTemplate's launcher come up with the selected text as its search, with NVDA

Starts with: Open axDown with the file notes.md. Open axTemplate again, hidden.

### Hear the launcher come up with the selected text in its field

1. Open axTemplate's launcher again with --search thanks.
2. Go to the window that opened.
    NVDA says: Search templates edit selected thanks.
    NVDA says: Thanks, 1 of 1.

### Quit the launcher

1. Choose the menu item Quit axTemplate.

## Hear the caution of a command another program put into the command field

Starts with: Open axTerminal with the folder myproject, handed the command Write-Output "two words".

### Hear that another program put the command there, before the command, and again on coming back to the field

NVDA says: Command, put here by another program and not sent. axKit checked nothing of it: read it, and press Enter only if you want to run it.
You hear the sound Ready.
1. Press Alt+2 (Terminal; Navigation menu).
2. Press Alt+1 (Command field; Navigation menu).
    NVDA says: Command, put here by another program and not sent.
