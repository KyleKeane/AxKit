# Workflows

Written by `tools/workflows.ps1` from the scripts of `tests/scripts` and `tests/nvda-scripts` and the command
inventory (`docs/axKit/window-commands.json`); never edit it by hand. What a user can do in axKit, by app: each
workflow is one script of the automated checks, found by its label, a task in the user's words, and under it are its
goals. The steps of every goal, with the keys as they are now, are in the app's page. The checks run on the
developer's computer (`tools/AxAutomate`, `nvda-pass.ps1`), never in CI (`docs/axKit/automation.md`,
`docs/axKit/user-workflows.md`).

## axCalc

Steps and keys: `docs/axKit/workflows/axCalc.md` (in Claude's working folder: `workflows-axCalc.md`).

1. **Calculate and reuse earlier answers**
    - Calculate an expression
    - Empty the field
    - Go on from the last answer
    - Put an earlier expression back in the field
    - Go back from the history to the field
    - Read the keyboard shortcuts
    - Read the keys in the command palette
    - Get to the end and the start of the field with the page keys
    - Get to the start of the field
    - Open another app with its key
2. **Use variables, earlier answers and the history in axCalc**
    - Use the last answer by its name
    - Set a variable and use it
    - Switch angles between degrees and radians
    - Change an entry of the history and answer it again
    - Find an entry in the history
    - See the variables and clear them
    - Clear the variables
    - Clear the history
    - Stop keeping the history between runs
3. **Move through axCalc's history and find in it**
    - Hear the last answer in other bases
    - Move through the history one line at a time
    - Hear the answer of an entry in other bases
    - Move from answer to answer with a letter
    - Find the next and the previous match in the history
    - Go back to the previous match
4. **Put a template into axCalc's field from the command palette**
    - Put a template into the field and type at its caret
    - Put a template in around the selected text
    - Type a template into the field with a workflow step
5. **Hear that Left and Right move through no items of a list**
    - Hear that Left and Right move through no items of a list

## axChatCloud

Steps and keys: `docs/axKit/workflows/axChatCloud.md` (in Claude's working folder: `workflows-axChatCloud.md`).

1. **Keep typing while Claude asks, and open the question when you choose, over Claude Code's stream**
    - Keep typing while Claude asks for permission
    - Press Enter to open the permission request that waited, and answer it
    - Open a waiting question with Claude's question again, and find your words kept
    - Empty the field, and press Enter to open the permission request that waited
    - Hear that Claude took back a question that waited
    - Close the window while a question waits, and keep working
    - Open the permission request that waited, and find its keys held for a moment
    - Press Enter on a slash command while a question waits, and run nothing
    - Cancel the question that Enter opened, and find your message kept
2. **Answer nothing with one Enter when Claude Code takes a question back and asks another while you type, over Claude Code's stream**
    - The question asked in place of one taken back answers nothing at the first Enter
3. **With questions shown at once while you type, answer only with a second Enter, over Claude Code's stream**
    - Keep typing while Claude asks for permission, and answer nothing by mistake
    - Press Enter again to answer, and find your words where you left them
    - Hear the question again with Claude's question again, its instruction and your answer last
    - Answer a question that arrives while the field is empty, starting on No
4. **Clear the conversation at a clear point, run for the assistant after your yes**
    - Clear the conversation at a clear point, after your yes and after Claude's turn
5. **Keep the conversation when the assistant asks to clear it, and clear it yourself**
    - Keep the conversation when the assistant asks to clear it
    - Clear the conversation yourself from the Actions menu
6. **Finish typing a message to Claude while an AI assistant's request waits**
    - Let an AI assistant clear the conversation asked while the message field is empty
    - Finish typing a message while an AI assistant's request waits
    - Show the waiting request with Enter, and send nothing
    - Send the message with your own Enter after the answer
7. **Hear that Claude's reply arrived while you type a message, over Claude Code's stream**
    - Send a message and hear its reply without bells
    - Keep typing while Claude replies, and hear two bells for each piece of the reply
8. **Give Claude Code back its own lasting yes, as recorded, over Claude Code's stream**
    - Allow a command with the rule Claude Code suggests for this folder
    - Allow a Write with the mode Claude Code suggests for this session
9. **A clear that waits for Claude is dropped, and the window says so**
    - A message sent while the clear waits drops it
    - An interrupt while the clear waits drops it
    - Claude stopping while the clear waits drops it
10. **Hear the reply's lines only when the cursor is not in the conversation**
    - Keep the reply's lines silent while reading the conversation
11. **Hear the edge sound at the first and the last row of the conversation and the message field**
    - Hear the edge sound at the end of the conversation
12. **Read the conversation while a question arrives, and go to it with Tab**
    - Read the conversation while a permission request arrives, the focus staying there
    - Go to the question with Tab and answer it
    - Let a question take the keyboard from the conversation as it arrives
    - Answer the question the window went to
    - Let a question take the keyboard at once as it arrives
    - Answer the question that took the keyboard at once
13. **Read a wrapped paragraph row by row with Down while output arrives, over Claude Code's stream**
    - Down from the start of a wrapped row goes to the next row after output arrives
14. **Go back to the conversation at the start of a wrapped row and read on with Down while output arrives, over Claude Code's stream**
    - Down from the start of a wrapped row goes to the next row after the focus came back and output arrived
15. **Hear the ends of a question's answers, where Left and Right move nothing**
    - Hear the ends of a question's answers
16. **Change the word said before a question, and hear it at the next question, over Claude Code's stream**
    - Save a word of your own to be said before a question
    - Save a word of more than 100 characters, and hear that it was cut
17. **Follow a turn of Claude Code's stream**
    - Send a message and hear the reply and Done
    - Start a new session and send a message
18. **Change Claude Code's mode and use the window's commands over the stream**
    - Go to Claude Code's next permission mode
    - Send a message in the new mode
    - Restart Claude Code
19. **Hear that Claude Code's stream ended**
    - Learn that Claude Code ended and stay in the window
20. **Answer what Claude asks to do, over Claude Code's stream**
    - Say yes to Claude Code in this folder
    - Hear what Claude asks to do, with no first
    - Read everything Claude asks to do before answering
    - Allow it once
21. **Say no to Claude Code in a folder, and to what Claude asks to do**
    - Be asked again and say yes
    - Refuse what Claude asks to do
22. **Answer Claude's own questions over Claude Code's stream**
    - Answer the first question in your own words
    - Choose Other and type your own answer
    - Tick several answers of the second question
23. **Interrupt Claude over Claude Code's stream**
    - Refuse a waiting question with the interrupt key
    - Interrupt the turn that runs
    - Go on after the interrupt
24. **Be asked again when Claude asks the same thing twice, over Claude Code's stream**
    - Allow the first of two calls that read the same
    - Hear the second call asked anew, with no first
25. **Allow a call with the lasting yes Claude Code suggests, over Claude Code's stream**
    - Allow it with the lasting yes Claude Code suggests
26. **Hear that a hook asks before Claude's call, and why, over Claude Code's stream**
    - Hear that a hook asks, and the hook's reason
    - Find Explain as the last answer, and refuse the call
27. **Hear the next question start on No after Claude Code took one back, over Claude Code's stream**
    - Hear the next question start on No after Claude Code took the first back
28. **Let Claude run a command over its stream, with Claude Code itself**
    - Start Claude Code over its stream in a folder
    - Answer Claude Code's own question for a command
29. **Refuse a command, stop a reply and answer Claude's own question over the stream, with Claude Code itself**
    - Refuse a command Claude asks to run
    - Stop a reply Claude is writing
    - Answer a question Claude asks you
30. **Choose the model and the effort over Claude Code's stream**
    - Choose the model from the list Claude Code gave
    - Choose the effort
    - Send a message after the choices
31. **See the earlier conversation when Claude Code's stream takes it up**
    - Read the earlier conversation in a new window
    - Go on with the conversation
32. **Take a conversation of Claude Code's stream up again, with Claude Code itself**
    - Take the conversation up over the stream again and read its earlier part
33. **Allow a tool for the rest of the session, over Claude Code's stream**
    - Hear that the question is extra sensitive, and that answer 4 is a yes for the session
    - Read what the yes for the session remembers before giving it
    - Allow every use of Write for the rest of the session
    - Hear a call of another tool asked as ever
    - Forget the session's remembered answers
34. **Give Claude full permission in a folder, and take it back, over Claude Code's stream**
    - Hear the question of full permission, and give nothing with Enter
    - Hear a tool call allowed without asking while full permission is on
    - Switch full permission off, without a question
    - Hear the next call asked as ever, and refuse it
35. **Refuse what Claude asks to do and tell Claude why, over Claude Code's stream**
    - Hear both refusals before any yes
    - Choose to tell Claude why, then go back to the list
    - Refuse with your own words
36. **Type a slash command or a ! line over Claude Code's stream**
    - Send a name that is no command as a message
37. **Read what a tool printed, over Claude Code's stream**
    - Hear the reply, and not what the tools printed
    - Read the first lines of what each command printed under its call
    - Quote a line of the reply in your next message
38. **Choose an earlier conversation to resume, over Claude Code's stream**
    - Hear the folder's conversations, newest first
    - Start nothing when no conversation is chosen
    - Choose the conversation and go on with it
39. **Approve Claude's plan, over Claude Code's stream**
    - Go to plan mode
    - Hear the plan with its caution, the no that keeps planning first
    - Read the whole plan before answering
    - Approve the plan and approve each edit yourself
40. **Have an answer go only to the question it was given to, over Claude Code's stream**
    - Refuse a first call
41. **Clear a conversation taken up from before and go on**
    - Clear a conversation taken up from before
    - Go on after the clear, which is not said again
42. **Hear the answer a fast run of arrows lands on**
    - Run quickly down a question's answers and land on the last
43. **Come back to a text field where you left it**
    - Leave a field with Tab and come back, and type on where the caret was
    - Do the same after the window set the field's text
44. **Clear or compact the conversation over Claude Code's stream and go on**
    - Clear the conversation and go on
    - Compact the conversation and go on
45. **Turn the background music off and on during a reply over Claude Code's stream**
    - Turn the background music off and on during a reply
46. **Hear what runs in the background over Claude Code's stream**
    - Hear what runs in the background
    - Run a command the stream lists that prints its words, and go on
47. **The core set of axChatCloud over the stream, with Claude Code itself**
    - Start Claude Code in a folder with a slow start hook and hear Ready
    - Send a message and hear Done
    - Allow a command Claude asks to run, once
    - Interrupt a reply and go on
    - Clear the conversation, Tab out and back, and go on
    - Run a command that only prints, and go on
48. **A conversation window that starts hidden and hides on closing, over Claude Code's stream**
    - Bring up the hidden conversation
    - Hide the conversation again
    - End Claude and close the window for good
49. **Hear a message taken while Claude works, over Claude Code's stream**
    - Send a message while Claude works and hear it taken
50. **Hear two messages taken together while Claude works, over Claude Code's stream**
    - Send two messages while Claude works and hear them taken once
51. **Interrupt Claude while a message waits, over Claude Code's stream**
    - Send a message while Claude works, then interrupt the turn
52. **Hear a command in the background end while Claude works, over Claude Code's stream**
    - Send a message whose turn runs a command in the background
    - Allow the second command and hear the turn end with no message taken
53. **Hear as much of a reply as Speak replies says, over Claude Code's stream**
    - Hear only the first line of each message of a reply
54. **Hear Claude go on by itself when work in the background ends, over Claude Code's stream**
    - Run a command in the background and hear Claude go on by itself when it ends
55. **Hear that a hook blocked a message, over Claude Code's stream**
    - Send a message a hook blocks and hear why
    - Send the next message and hear it answered

## axChatLocal

Steps and keys: `docs/axKit/workflows/axChatLocal.md` (in Claude's working folder: `workflows-axChatLocal.md`).

1. **Connect to a model on a local server**
    - Connect to a server that is already running
    - Hear the model and the tokens
    - Connect again from the menu
2. **Ask the model and hear its reply**
    - Send a message and hear the reply
    - Go to the reply with its letter
    - Quote a line of the reply into the message
    - Hear how many tokens the reply took
    - Start a new conversation
3. **Stop a reply while it is written**
    - Stop the reply
    - Send the next message after a stop
4. **Hear why the server did not answer**
    - Hear that the key was not accepted
    - Hear a request the server refused
    - Hear that the model is still loading
5. **Start llama.cpp's server from axChatLocal and stop it**
    - Start llama.cpp's server from the menu
    - Start the server
    - Hear where the server listens and whether a firewall rule holds it
    - Stop the server
    - Start it again with the chat model loaded at its start
    - Start the server at the next start after its question
6. **List the server's models and load one**
    - List the models and load one
    - Unload a model
7. **Open a saved connection by its title**
    - Open a saved connection by its title
    - Connect to another saved connection from the menu
    - Connect to a saved connection from the command palette
    - Save a system prompt on a saved connection
    - Fill a new connection from a saved one
    - Replace a saved connection by a new one of its title
    - Open the connection used last at the next start
    - Delete a saved connection
8. **Choose the model of the conversation**
    - Choose another model
    - Ask the model chosen
9. **Keep a conversation and open it again**
    - Turn on Keep conversations
    - Send a message whose conversation is kept
    - Start a new conversation while the one before is kept
    - Open the kept conversation
    - Go on in the kept conversation
    - Open a kept conversation on another connection
    - Go on with it on the connection in use
    - Remove a kept conversation
10. **Send a conversation too long for the model without its oldest exchanges**
    - Send it again without the oldest exchange
    - Decline, and the message is back in the field
11. **Start llama.cpp's server from a new connection**
    - Start llama.cpp's server from a new connection
12. **Stop hearing a long reply with any key**
    - Stop hearing a long reply
13. **Send messages while a reply is written**
    - Send a message while a reply is written
    - Stop the reply, and the message that waits goes
14. **Find the options where axChatCloud has them, and turn the chimes off**
    - Turn the chimes off
15. **Hear every sound of a reply while a message waits, and stop hearing a long one**
    - Send a message while a reply is written and hear it taken
    - Stop hearing a long reply with a key, and hear its end
16. **Hear the music key, the Queued announcement off, the first lines alone and the thinking switched**
    - Turn the background music off with its key
    - Turn the background music on again with its key
    - Turn the Queued announcement off
    - Hear only the first line of each reply
    - Show the model's thinking
17. **Finish typing a message while an AI assistant's request waits**
    - Finish typing a message while an AI assistant's request waits
    - Show the waiting request with Enter, and send nothing
    - Send the message with your own Enter after the answer

## axClipboard

Steps and keys: `docs/axKit/workflows/axClipboard.md` (in Claude's working folder: `workflows-axClipboard.md`).

1. **Find and paste something you copied earlier**
    - Move through the copied items
    - Jump to the newest or oldest item, or by a page
    - Jump to the newest item, then by a page
    - Read an item's whole text
    - Pause the recording and start it again
    - Remove an item
    - Clear the clipboard history
    - Hide the window and show it again
2. **Copy again, read a long copy, and the history ends with axClipboard**
    - Read a copy of several lines in full
3. **Narrow the clipboard history with several words**
    - Type a second word to narrow the list
4. **Bring up axClipboard after it started with Windows**
    - Bring up axClipboard for the first time after it started with Windows
    - Hide axClipboard and bring it up again
5. **Search the clipboard history for the text selected in another program**
    - Bring up axClipboard with the selected text
6. **Bring up axClipboard with nothing selected in the program in front**
    - Bring up axClipboard with nothing taken

## axDown

Steps and keys: `docs/axKit/workflows/axDown.md` (in Claude's working folder: `workflows-axDown.md`).

1. **Open a text file in axDown**
    - Open axDown with an empty document
    - Open a file in axDown
    - Open a text file without naming an app
    - Start a new file by its name
2. **Read and write text in axDown**
    - Read the text line by line and word by word
    - Move by paragraph
    - Hear the line and column
    - Move by line however word wrap shows it
    - Turn word wrap off and on
    - Move by page
    - Hear the edge sound at the first and the last line
    - Type text, then undo and redo it
3. **Hear why a file that is not text will not open**
4. **Open, save and switch files in axDown**
    - Save a change to a file
    - Open a new empty window
    - Start a new document when the text has changes
    - Reload a file that another program changed
    - Save over the changes of another program
    - Create a file by saving it
    - Close a window without saving its changes
5. **Find text and go to a line**
    - Find a word in the text
    - Go to the next and the previous match
    - Go to a line by its number
6. **Change the text size and the font**
    - Change the text size
7. **Find a command in the menus, the palette and the help**
    - Open the keyboard shortcuts
    - Move through the keyboard shortcuts by heading
    - Find a word in the keyboard shortcuts
    - Close the keyboard shortcuts and go back to the text
    - Read the user guide
    - Hear the version of axKit with its apps and folders
    - Read the licence, the attribution and the axKit guide
    - Read the attribution
    - Read the axKit guide
    - Turn the update check at start on or off
    - Move through the commands of the palette
    - Run a command found by its name
8. **Check for updates and remove axKit**
    - Hear the version of axKit
    - Check for updates
9. **Move through a Markdown file by headings, lists and links**
    - Move to the next heading
    - Move back to the previous heading
    - Move to a heading of one level
    - Move by heading from the menu
    - Move to the next link
    - Move back to the previous link
    - Move by list and by list item
    - Move to a block quote or a table
    - Move to a table
10. **Show the current file in another app**
11. **Change the colours with the theme file**
    - Make a theme file and open it
    - Reload the theme
    - Turn the theme off and on
12. **Ask Claude about the window you are in**
    - Turn Claude on by agreeing to the reminder
    - Turn Claude off and on
    - Ask Claude about this window
    - Ask more about an answer
    - See the folders Claude may read
13. **Hear a line break as you type it**
    - Start a new line and hear it said
    - Split a line in two
    - Turn the spoken new line off and on
14. **Hear the heading sound as you move**
    - Hear the sound when the caret reaches a heading
    - Turn the heading sound off and on
15. **Open a recent file or window from the command palette**
    - Open a recent file from the palette
    - Find another open window from the palette
    - Reopen a window that was closed
16. **Find out whether a key arrives and what it does**
    - Start the key test
    - Hear what a key does without doing it
    - End the key test
17. **Move through a file with single letters without changing it, then type again**
    - Turn on navigation mode
    - Move by single letters
    - Go back to edit mode and type
18. **Give a line, a word and several lines their Markdown format, and take it away again**
    - Make a line a heading and change its level
    - Set a heading's level from the menu
    - Make the word at the caret bold and take it off again
    - Make the selected words italic
    - Make several lines list items and undo it in one step
19. **Put a template in at the caret: a link around the selected words, a table, and a template of your own**
    - Make the selected word a link and type its address
    - Put in a table and type into its first cell
    - Put in a template of your own from the command palette, with the selected words carried into it
20. **Add a line after a paragraph, and read a long line with word wrap off**
    - Add a new line after the paragraph
    - Add a new line at the end of the text
    - Read a long line with word wrap off, one character at a time
    - Read a long line with word wrap off in a proportional font
21. **Move lines, heading sections and list items, and jump by heading, section and paragraph**
    - Move a line down and back up
    - Move a heading's section past the next one of its level
    - Move a section first among its level
    - Move a line to the top of its section
    - Make a list item deeper and shallower
    - Go to the end and the start of a heading section
22. **The heading keys in a Markdown file alone, and what a move leaves as it was**
    - Move by paragraph in a text file
    - Make a numbered item the first under the one above
23. **Headings underlined with = or - in a README**
    - Go to a heading underlined with dashes
    - Move a heading up with its underline
    - Make an underlined heading one level deeper
24. **Hear what a copy or a cut took**
    - Copy a selection and hear how it begins
    - Cut a selection, hear it, and the text is gone
25. **Go on with Down from the start of a wrapped row Page Down put the cursor on**
    - Down after Page Down to the start of a wrapped row goes from that row
26. **Go on with Down from the start of a wrapped row after the focus comes back to the text**
    - Down after the focus comes back to the start of a wrapped row goes from that row
27. **Add a list item or a section with Ctrl+Enter**
    - Add an item to a bulleted list
    - Add an item to a numbered list
    - Add a section after the one you are in
28. **Hear the line's number**
    - Hear the line number on a key
    - Hear the line number after each move
    - Turn the spoken line numbers off

## axFile

Steps and keys: `docs/axKit/workflows/axFile.md` (in Claude's working folder: `workflows-axFile.md`).

1. **Browse folders and files**
    - Open a folder in axFile
    - Move through the list of files
    - Find a file by typing its name
    - Move between the list and the address field
    - Hear the status bar
    - Open a folder in the list
    - Go back to the folder above
    - Go to a folder by its path
    - Go to the drives of This PC
    - Open a drive
    - Move down and up the folder tree
    - Hear the details of a folder or a file
    - Go to a folder named by an environment variable
    - Go to a file by its path
    - Complete a path from its first letters
    - Open a completed path
    - Add a folder to the bookmarks and remove it
    - Remove the folder from the bookmarks
    - Keep a bookmark from the address field
    - Refresh the folder after a change from outside
    - Show hidden files and names that start with a period
    - Find a file by part of its name
    - Go to the next and the previous match
    - Go back to the previous match
    - Show only the entries whose names contain a word
    - Clear the filter
    - Sort the list by date, size or name
    - Select several entries
    - Select all the entries
    - Clear the selection
    - Select a run of entries in a row
    - Select every entry from here to the last
2. **Open a folder in axFile from another app**
    - Show the file of an axDown window in axFile
3. **Copy, move, rename and delete files**
    - Make a new folder
    - Make a new text file
    - Move selected files into a new folder
    - Rename a folder
    - Delete a folder to the Recycle Bin
    - Compress a folder to a zip file
    - Compress selected files into one zip file
    - Extract a zip file here
    - Undo a rename
    - Undo a new folder
    - Undo a move to a folder
    - Undo a compress
    - Undo a delete
    - Undo the delete of several entries
4. **Play or read a file from axFile**
    - Read a file in axRead
    - Read another file in the same axRead window
    - Open a folder in a new axFile window
5. **Read axFile's notices, and open it on the last folder**
    - Read the user guide
    - Read what each sound means
    - Open axFile on the last folder
6. **Keep favorite folders and go back to recent operations**
    - Add a folder to the bookmarks
    - Open the bookmarks and move through them
    - Filter the bookmarks by typing
    - Go to a bookmark from the list
    - Remove a bookmark from the list
    - See the last operation in the status bar
    - Read the recent operations again
    - Go to the folder of an operation from Recent operations
    - Undo the newest operation by its key
    - Go to an operation done in another folder
    - Undo the newest operation from the folder list
    - Select entries without an operation
    - Select every entry from the marked one to here
7. **Move files to a folder you type**
    - Move a file into a folder by typing its name
    - Undo the move
    - Complete the folder with Alt and Down
8. **Open a recent folder in axFile from the command palette**
    - Open a recent folder from the command palette
9. **Find out whether a key arrives and what it does, in a list**
    - Hear what a key does without doing it
10. **Change settings in two windows of one app**
    - Change one setting in each of two windows
11. **Take back a new text file**
    - Undo a new text file
    - Make a new Markdown file and a new JSON file
    - Make a new JSON file
12. **Hear why a folder a program runs in cannot be renamed**
    - Rename the folder once the program has ended
13. **Hear the file a fast run of arrows lands on**
    - Run quickly down a folder and land on the file you counted to
14. **Hear a folder change while you are in it**
    - See a file another program writes into the folder shown
    - Make a folder and hear only your own words
15. **Make bookmarks of the entries in focus**
    - Add the folder in focus to the bookmarks
    - Add a file to the bookmarks
    - Show a bookmarked file from the bookmarks
    - Hear the bell when the selection comes onto a bookmark
    - Add the selected entries to the bookmarks
    - Remove the selected entries from the bookmarks
    - Hear the bell and the word bookmark on a match in the address field
16. **Move on from your row after a folder changed around it**
    - Go up to the file another program wrote right above yours
    - Go down to the file another program wrote right below yours
    - Go up past the place of a file another program removed
    - Make the entry right above yours a bookmark
    - Go up to the entry right above yours after its words changed
17. **Start axFile in the folder list**
    - Start axFile on a folder in the list
    - Start axFile on a file in the list with the file selected
    - Start axFile with no path in the list
    - Reach the address field from the list after the start
18. **Start axFile in the address field**
    - Choose to start axFile in the address field
    - Start axFile in the address field with the folder's path selected
    - Start axFile on a file in the address field with the file selected in the list
    - Open a new window that starts in the address field
    - Choose to start axFile in the list again
19. **Start axFile on a bookmark's row without the bell**
    - Make the first entry of a folder a bookmark
    - Start axFile on a bookmark's row and hear no bell

## axHelp

Steps and keys: `docs/axKit/workflows/axHelp.md` (in Claude's working folder: `workflows-axHelp.md`).

1. **Ask Claude for help from anywhere, with a picture of the screen**
    - Turn on axKit Tools
    - Open a conversation with Claude
    - Hand a picture to a new conversation
    - Quit axHelp
2. **Close axHelp's conversation and bring the same one back**
    - Hide the conversation
    - Bring the same conversation back
    - Hand a picture to the hidden conversation
3. **Bring up axHelp's conversation with the text selected in another program**
    - Bring up the conversation with the selected text
    - Close the conversation and quit axHelp
4. **Bring up axHelp's conversation with nothing selected in the program in front**
    - Bring up the conversation with nothing selected
    - Close the conversation and quit axHelp

## axJSON

Steps and keys: `docs/axKit/workflows/axJSON.md` (in Claude's working folder: `workflows-axJSON.md`).

1. **Open a JSON file in axJSON**
    - Open axJSON with an empty document
    - Open a JSON file
    - Reload a file that another program changed
2. **Move through a JSON file by its structure**
    - Move from key to key
    - Move back from key to key
    - Move to the next object and back to the whole file
    - Move through arrays and their items
    - Move from item to item of an array
    - Move by the structure from the Navigation menu
    - Go to the next and the previous error
3. **Format a JSON file**
    - Format a file written on one line
    - Format and repair a broken file
    - Repair a single-quoted value
    - Undo and redo a format
4. **Use axJSON's Context menu**
    - Select all the text
    - Select all the text from the command palette
5. **Write a list's configuration by choosing**
    - Choose a value from the values a member can take
    - Change a value in line to the next and the previous
    - Add a member an object can have
    - Add a key to an action and choose it
    - Choose the new key's value
    - Choose an item's value through its link to the list's configuration
6. **Move values and go from value to value**
    - Go from value to value
    - Move a member one place down
    - Move an element of an array last
    - Move a member into the object before it and out again
7. **Hear the line's number in a JSON file**
    - Hear the line number on a key
    - Hear the line number after each move
    - Turn the spoken line numbers off

## axList

Steps and keys: `docs/axKit/workflows/axList.md` (in Claude's working folder: `workflows-axList.md`).

1. **Move through tasks and change an item's fields**
    - Move among the lists by their headings
    - Open a list
    - Hear the status bar
    - Open an item's fields
    - Move between the list and the fields
    - Mark a task done or not done
    - Set a due date by typing a weekday
    - Give a field its first value
    - Change a choice to its previous or next value
    - Set a check field on or off
    - Rename an item
    - Add an item
    - Archive an item and undo it
    - Hear every field of an item
    - Show all tasks, the soonest due first
2. **Make lists, link items and use smart lists**
    - Read a list's details
    - Write notes of several lines
    - Link one item to another
    - Make a checklist a plain list and back
    - Make a plain list a checklist again
    - Make a new list
    - Hide and show done tasks
3. **Group lists into sections**
    - Move a list into a new section
    - Move among the sections by their headings
    - Make a new list in a section
    - Put a list in a section from its details
    - Move a list back to Your lists
    - Archive a list and undo it
4. **Act on items with action keys**
    - Run an action key on an item
    - Move an item to another list with an action key
    - Give a list another action
5. **Add project folders and search every list**
    - Find the project folders by their headings
    - Mark a project's task done from All tasks
    - Open a project and mark a task done in it
    - Add a project folder by its path
    - Search every list
    - Remove a project folder
6. **Group smart lists and find items by tag**
    - Move among the tags by their symbols
    - Gather a tag's items from every list
    - Find the smart lists that share a first word
7. **Close axList and come back to the list you had**
    - Come back to the list you had
8. **Find out whether a key arrives and what it does, in an item window**
    - Test what a key does
    - End the key test
9. **Find and mend a task whose file is damaged**
    - Hear a damaged item in its list
    - Open a damaged item's file in axJSON
    - Hear how many items a gathering list could not read
10. **Rename a list, and change the fields of its items**
    - Rename a list
    - Read which fields a list's items have
    - Take a field out of a list and keep its values
    - Put a field back and find its values again
11. **Set a date in words, and add an item with its list's fields**
    - Give a task a date and time in words
    - Add an item with its list's fields
12. **Make a smart list of your own**
    - Make a smart list and see its file open in axJSON
13. **Approve or decline a report from outside with the approval passphrase**
    - A wrong passphrase approves nothing
    - Approve an entry with the passphrase
14. **Convert a list written in axList's earlier format**
    - Convert a list of the earlier format
    - Take a conversion back
    - Convert every list of the earlier format at once
15. **Give a list its configuration**
    - Give a list its configuration
    - Add an item to a list that has no configuration yet
16. **Change an item in its form**
    - Open an item's form and move through its fields
    - Change several fields of an item and save them as one step
    - Rename an item in its form
    - Open the form on a field from the detail pane
17. **Run the actions of a list**
    - Set fields with an action's key
    - Read what a program would do before its first run, and cancel it
    - Run a program on an item, and hear how it ends
    - Fill in an action's form
    - Stop a running action
    - Put a command into axTerminal's command field
18. **Select several items and act on all of them**
    - Select a range as you move, with Shift and an arrow
    - Give the selection up with Escape, and select every item with Ctrl+A
    - Mark several tasks done at once
    - Set a field of every selected item with an action of the list
    - Move every selected item to another list with an action of the list
    - Archive several items at once
    - Move the selected items to a list chosen in a form
    - Move an item to a new list
19. **Hear what kind of thing opened**
    - Hear that a text to read opened
    - Hear that a field to type in opened
    - Hear that a form opened, and its explanation only on demand
    - Turn the entry sounds off and on
20. **Filter and sort a list of axList**
    - Narrow the lists to those whose name contains a text
    - Put a list's items in the order of their names
    - Find an item by a text in its name
21. **Hear the end of a list that holds one item or none**
    - Hear that a list with no item has nowhere to go
22. **Add an item to a list without going into it**
    - Add an item to a list from the top level
23. **Open a folder of lists used lately**
    - Open a folder of lists used lately
24. **Keep the day each item was made**
    - Add an item, and its Created field holds the day
    - Give a new item its due date and priority in its title
25. **Put a list in your own order**
    - Move an item down in its list
    - Move an item to the bottom of its list
    - Put new items at the top of a list
26. **Set or clear fields of several items at once**
    - Set fields of the selected items
    - Clear fields of the selected items
27. **Keep a history of a list's changes and read an item's**
    - Turn on the history of a list
    - Read what changed in an item
28. **Review the items whose date has come**
    - Hear how many items are due as a list opens
    - Review the due items one at a time
    - Put a list's items in the order of their dates
29. **See what stands before a date on the timeline**
    - Hear which items are late on the timeline as a list opens
    - Hear where an item stands with F8
    - Put a list's items in the order of work
    - Review the due items and those late on the timeline
    - Change the hours of work a day in the list's details
    - Set the days worked in the list's details
30. **Make a list of responsibilities with dates and see its timeline**
    - Make a simple list
    - Give the list a template in its details
    - Set the hours of work a day in the list's details
    - Add an item with a date to the list
    - Give the item its estimate
    - Hear the day an item is expected with F8
    - Make a list of a kind that ships with axKit
31. **Add a task from anywhere**
    - Add a task with the key from any program
    - Add a task and fill in its details
32. **Add a task with the text selected in another program**
    - Add the selected text as a task
33. **Clear a list's history of changes**
    - Clear the history of a list
34. **Query a list of axList**
    - Query this list is refused where no list is shown
    - Query a list by a field's value
    - Count the items a query finds
    - Open an item a query found where it lives

## axMCP

Steps and keys: `docs/axKit/workflows/axMCP.md` (in Claude's working folder: `workflows-axMCP.md`).

1. **Start an MCP server and use its tools**
    - Find a server by its name
    - Read a server's details
    - Start a server and open its tools
    - Read a tool's description and its arguments
    - Fill in an argument and call the tool
    - Open a tool's answer in axJSON
    - Read a resource
    - Stop a server
2. **Add, rename and remove a server of your own in axMCP**
    - Add a server of your own
    - Rename a server and undo the rename
    - Undo the rename
    - Remove a server
    - Undo the removal of a server
    - Remove several of your servers at once and bring them back
    - Bring the removed servers back
    - Start a server
    - Tick a yes-or-no argument and call the tool
    - Read a resource from a template
    - Read a prompt's arguments
    - Fill in a prompt and fetch it
3. **Fill in a number and a choice, and start a server again**
    - Read the names of a server's environment variables
    - Start a server with Enter
    - Stop the server selected at the top level
    - Fill in a number
    - Step through a choice with Right and Left
    - Choose from a choice's list
    - Call the tool and move by the headings of its result
    - Find a word in a result
    - Start a server again after it stopped
4. **Find, filter and sort the servers in axMCP**
    - Find a server and go to the next and the previous match
    - Go back to the previous match
    - Show only the servers whose name contains a text
    - Put the servers in the order of their names

## axMedia

Steps and keys: `docs/axKit/workflows/axMedia.md` (in Claude's working folder: `workflows-axMedia.md`).

1. **Build and move through a play queue**
    - Open axMedia with an empty queue
    - Play a folder of sound files
    - Move through the queue
    - Find a file by part of its name
    - Play another file of the queue
    - Hear the information of a file
    - Remove files and clear the queue
    - Clear the queue
2. **Add files to the queue from another app**
    - Add a folder to the queue with no window open
    - Start playing with the main action key
    - Play a file with its folder around it
    - Play a file in the open window
    - Add a folder to the open window's queue
    - Open a second window on a file
3. **Play, pause and seek**
    - Play, pause and resume
    - Move forward, back and to a time
    - Go to a time in the file
    - Change the playing speed
    - Go back to the normal speed
    - Hear what is playing and go to the next or the previous file
    - Stop saying each file as it starts
4. **Hear why a file cannot be played**
    - Hear that a file cannot be played, and the next one plays
5. **Use axMedia's notices and status bar**
    - Read the keyboard shortcuts
6. **Use axMedia's Context menu**
    - Play the selected file from the Context menu
    - Remove a file found in the command palette
7. **Add a recent folder to the queue from the command palette**
    - Add a recent folder to the queue from the palette
8. **Select files in the queue and take several out**
    - Select files with Space and with Shift and an arrow
    - Take the selected files out of the queue
9. **Filter and sort axMedia's queue**
    - Narrow the queue to the files whose name contains a text
    - Clear the filter
    - Put the queue in the order of the files' names
    - Move a file in the queue

## axOpen

Steps and keys: `docs/axKit/workflows/axOpen.md` (in Claude's working folder: `workflows-axOpen.md`).

1. **Find and start a program**
    - Refresh the list of programs
    - Move through the matches
    - Jump to the first or last match, or by a page
    - Jump to the first match, then by a page
    - Hear the selected match's kind and path
    - Hide the window and show it again
2. **Search programs as you type and change axOpen's hotkey**
    - Hear the first match as you type
    - Hear the new first match after deleting a letter
    - Search by several words
    - Change the hotkey
3. **Hear that nothing matches and turn the spoken match off**
    - Turn the spoken first match off and on
4. **Find an app of axKit**
    - Find an app of axKit by its name
    - Hear that the match is an app of axKit
5. **Bring up axOpen after it started with Windows**
    - Bring up axOpen for the first time after it started with Windows
    - Hide axOpen and bring it up again
6. **Hear what axOpen's key of running an automation will soon do**
    - Hear that the key of running an automation will soon run one
7. **Press a key of axOpen while it is still starting**
    - Add a task with its key pressed before axOpen's window was made
8. **The window that starts an app plays the mark at once**
    - Start an app from axOpen and hear the mark here and the figure in the app
9. **Search programs for the text selected in another program**
    - Bring up axOpen for the first time with the selected text
    - Search programs for the selected text

## axPass

Steps and keys: `docs/axKit/workflows/axPass.md` (in Claude's working folder: `workflows-axPass.md`).

1. **Unlock a password database and change an entry**
    - Unlock a password database
    - Refresh the database
    - Open a group and go back up
    - Read an entry's fields
    - Move between the entries and the fields
    - Change a user name
    - Undo a change
    - Rename an entry
    - Add an entry
    - Move an entry to the Recycle Bin and undo it
    - Move several entries to the Recycle Bin at once and undo it
    - Bring the entries back from the Recycle Bin
    - Set a generated password
    - Move an entry to another group
2. **Agree to the reminder before the first unlock**
    - Agree to the reminder and unlock the database
3. **Read an entry in full and come back to the same database**
    - Hear one field of an entry
    - Hear every field of an entry at once
    - Choose when axPass locks by itself
    - Open the last database again without naming it
4. **Change an entry's fields, keep a backup and delete for good**
    - Make a backup now
    - Show the backups in axFile
    - Write an entry's notes over two lines
    - Change an entry's URL
    - Set a password typed twice
    - Change an entry's title in its fields
    - Move an entry to the Recycle Bin
    - Make a new group
    - Move a group to the Recycle Bin
    - Delete an entry for good from the Recycle Bin
5. **Find, filter, sort and select entries of a password database**
    - Show only the entries whose name contains a text
    - Put the entries in the order of their names
    - Select entries as you move and deselect them all
6. **Delete entries where the Recycle Bin is not yet known, and undo only what can be told apart**
    - Delete an entry and hear where it went
    - Bring a deleted entry back

## axProcess

Steps and keys: `docs/axKit/workflows/axProcess.md` (in Claude's working folder: `workflows-axProcess.md`).

1. **Find and end a process**
    - Hear how much memory is in use
    - Refresh the list
    - Sort the processes by name, processor or memory
    - Find a process and read its details
    - End a process
2. **Manage services and startup programs**
    - Show the services
    - Read a service's details
    - Go back from the services to the processes
    - Read the keyboard shortcuts
    - Go up to This computer and into another list
    - Find a service by typing its name
3. **Find a process by typing its name and read a startup program's details**
    - Find a process by typing its name
    - Read a startup program's details
4. **Turn a startup program off, on again, or remove it**
    - Show the startup programs
    - Turn a startup program off
    - Turn a startup program on again
    - Remove a startup program
    - Turn a Startup folder shortcut off and on again from its details
    - Turn the shortcut on again from its details
    - Remove a shortcut from the Startup folder
5. **End a process with the processes it started**
    - End a process with the processes it started
6. **Select several processes or startup programs and end or remove them together**
    - Select two processes with Space and Shift+Down
    - End the selected processes together
    - Select two startup programs and remove them together
7. **Turn a Store app's startup entry off and on again**
    - Show the startup entries of Store apps
    - Turn a Store app's startup entry off
    - Turn a Store app's startup entry on again

## axRead

Steps and keys: `docs/axKit/workflows/axRead.md` (in Claude's working folder: `workflows-axRead.md`).

1. **Preview a text file**
    - Open a text file in axRead
    - Read the text line by line
    - Go to a line by its number
    - Find a word in the text
    - Turn word wrap off and on
    - Reload the file after a change
2. **Preview a file from another app**
    - Show a file in the open window
    - Open a second window
3. **Change axRead's text size, read its guide and close it**
    - Change the text size
    - Read the user guide
    - Close the window
4. **Read a file's details**
    - Read a file's details
    - Find a line of the details by typing its first letters
    - Move between the text and the details
    - Read a Word document
    - Read the contents of a zip
    - Read the text in a picture
    - Read the text of a picture on the clipboard
    - Preview a sound file
    - Read the text inside any other file
5. **Use axRead's Context menu**
    - Select all the text
    - Select all the text from the command palette
6. **Open a recent file in axRead from the command palette**
    - Open a recent file from the palette
7. **Read a PowerPoint presentation and an OpenDocument text**
    - Read a PowerPoint presentation slide by slide
    - Read an OpenDocument text by its headings
8. **Hear the line's number while reading**
    - Hear the line number on a key
    - Hear the line number after each move
    - Turn the spoken line numbers off

## axTemplate

Steps and keys: `docs/axKit/workflows/axTemplate.md` (in Claude's working folder: `workflows-axTemplate.md`).

1. **Make, write, rename and delete a template in axTemplate's browser**
    - Make a template
    - Write the text of a template in its form
    - Rename a template
    - Archive a template and bring it back
    - Rename a template from its Title field
2. **Delete several templates, and meet a file that is no template, in axTemplate's browser**
    - Archive several templates at once
    - Bring the archived templates back
3. **Find a template in the launcher and use it**
    - Move through the templates
    - Find a template by a word of its name or its text
    - Read a template before using it
    - Copy a template without putting it in
    - Search for templates with the selected text
    - Hear that no template matches the word to replace
    - Open the browser from the launcher
4. **Make a template from the selected text**
    - Make a template from the text and go back
    - Make a template from the text and stay in Templates
5. **Bring up axTemplate's launcher after it started with Windows**
    - Bring up the launcher for the first time after it started with Windows
    - Hide the launcher and bring it up again
6. **Search templates for the text selected in another program**
    - Bring up the launcher with the selected text
7. **Bring up the launcher with nothing selected in the program in front**
    - Bring up the launcher with nothing taken

## axTerminal

Steps and keys: `docs/axKit/workflows/axTerminal.md` (in Claude's working folder: `workflows-axTerminal.md`).

1. **Start a terminal**
    - Move between the command field and the terminal
    - Go back to the command field
    - Hear the state, the shell and the prompt
2. **Run commands and read their output**
    - Run a command and read its output by headings
    - Turn the heading marks in the text off and on
    - Turn the heading marks back on
    - Answer a program that asks
    - Send a command of several lines
    - Send a command without recording it
    - Put a recent command back in the field
    - Copy a command line of the terminal into the field
    - Interrupt a long command
    - Play music while a command runs
3. **Hear a command's output as it arrives**
    - Hear Done before a command's output
    - Turn the word Done off
4. **Switch shells and folders**
    - Start a new session in another shell
    - Switch to another shell
    - Hear the current folder's full path
    - Restart the shell
    - Restart the shell while a command runs
    - Start the shell again after it ended
5. **Use axTerminal's text, notices and axKit menu**
    - Clear the window
    - Set a bookmark and go back to it
    - Find text in the terminal
    - Close the window while a command runs
6. **Repeat an earlier command**
    - Go back through earlier commands
    - Come forward again to what was typed
    - Read the field in navigation mode
    - Go back to edit mode in the field
7. **Agree to the reminder before a shell first starts**
    - Agree to the reminder and start the shell
8. **Add a shell of your own**
    - Add a shell of your own
    - Switch to a shell of your own
    - Remove a shell of your own
9. **Use axTerminal's Context menu**
    - Bookmark a line and remove the bookmark
    - Copy a line into the command field
    - Run a Context command from the palette
10. **Start a shell in a recent folder from the command palette**
    - Start a session in a recent folder from the command palette
11. **Take a command another window hands over**
    - Read a handed command in the field before sending it
    - Send the handed command yourself
12. **Use a full-screen program**
    - Open a full-screen program and type into it
    - Read the screen and go back to the program
    - Find text on the screen
    - Hear a menu's selected entry
    - Leave the program and come back to the field
    - Get the terminal back from a program that ends on the whole screen
13. **Switch the shell with a handed command still in the field**
    - Switch the shell and find the handed command written for it
14. **Answer an AI assistant's request while a full-screen program holds the screen**
    - Answer an AI assistant's request that came while a program held the screen
    - Answer a held request after the key test
    - Hear that an AI assistant's question went behind a program that took the screen
15. **Finish typing a command while an AI assistant's request waits**
    - Answer an AI assistant's request asked while the command field is empty
    - Finish typing a command while an AI assistant's request waits
    - Show the waiting request with Enter, and run nothing
    - Run the typed command with your own Enter after the answer
16. **Read the terminal while an AI assistant's request arrives, and answer it with Tab**
    - Read the terminal while an AI assistant's request arrives, the focus staying there
    - Go to the request with Tab and answer it

## axWorkflow

Steps and keys: `docs/axKit/workflows/axWorkflow.md` (in Claude's working folder: `workflows-axWorkflow.md`).

1. **Browse a folder of workflows and read their steps**
    - Open a folder of workflows
    - Open a workflow and read its steps
    - Read a step's details
2. **Run a workflow and hear how it went**
    - Run every workflow of a folder
    - Read how a workflow's last run went
    - Read why a step of the run failed
    - Read the report of a workflow's last run
    - Run one workflow and stop it partway
    - Run a workflow that runs commands
3. **Close axWorkflow and come back to the folder you had**
    - Come back to the folder used last
4. **Read a workflow's marks and open its file as text**
    - Read what a workflow covers and whether it can run
    - Read the marks after a step's sentence
    - Read what a step does when it fails and what it reports
    - Read the folder again after a workflow was added
    - Read every key of the window
    - Open a workflow file as text in axJSON
    - Open a script as text in axDown
5. **Stop the run of a folder and see which checks need NVDA**
    - Stop the run of a folder partway
    - Read on the rows how far a stopped run came
    - Run only the workflows you selected
6. **Sort the workflows of a folder**
    - Put the workflows in the order of their names
7. **Hear that a workflow cannot use a sensitive app**
    - Hear why a workflow that opens a sensitive app cannot run
    - Run a folder whose workflows open sensitive apps

## axKit Tools

Steps and keys: `docs/axKit/workflows/axkit-tools.md` (in Claude's working folder: `workflows-ai-tools.md`).

1. **Let an AI assistant read axKit, once you allow it**
    - Turn on axKit Tools
    - Let an AI assistant read a window's text, state and commands
    - Let axKit Tools read every app
    - Turn off axKit Tools
2. **Let an AI assistant run a window's commands**
    - Let axKit Tools control an app
    - Let an AI assistant run a window's command
    - Let an AI assistant change a setting
    - Let an AI assistant run a command with its text
    - Stop axKit Tools from controlling an app
3. **Approve or deny an AI assistant before it acts**
    - Read the explanation of a command an AI assistant asks to run
    - Allow a command an AI assistant asks to run
    - Deny a command an AI assistant asks to run
4. **Let an AI assistant read and add tasks**
    - Let an AI assistant read the task lists
    - Let an AI assistant read a list's items
    - Let axKit Tools control axList, so that an AI assistant can add tasks
    - Let an AI assistant add a task
    - Undo a task an AI assistant added
    - Let an AI assistant add a task to another list
    - Let an AI assistant add a task to a project's list
    - Stop axKit Tools from adding tasks
5. **Answer an AI assistant's request in a list, with the text still there**
    - Read the caution of a command an AI assistant asks to run, from the list under the text
    - Deny a command an AI assistant asks to run after reading its caution, and go back to the text
6. **Let an AI assistant read a console window's conversation while you type**
    - Let an AI assistant read the terminal while you type
    - Close axTerminal to axKit Tools again
7. **Let an AI assistant read a form's fields and move to one**
    - Let an AI assistant read the fields of a form
    - Let an AI assistant move to a field of a form
8. **Answer the question a command an AI assistant ran asks you**
    - Keep the history when a command an AI assistant ran asks to clear it
9. **Open a sensitive window to axKit Tools until it closes**
    - Open this window to axKit Tools
    - Close this window to axKit Tools
10. **A sensitive window that hides closes to axKit Tools**
    - Open axClipboard's window to axKit Tools
11. **Be asked before an AI assistant opens a file, starts a program or saves**
    - Allow an AI assistant to save the file
12. **Keep your settings and your files from a run through axKit Tools unless you say yes**
    - Decline an AI assistant's request to save the file
13. **Hear a command an AI assistant runs in a window behind the one you are in**
    - Hear a change an AI assistant runs in a window behind the one you are in
14. **Choose whether axClipboard's history stays when you open it to axKit Tools**
    - Keep the clipboard history when you open axClipboard to axKit Tools
    - Clear the clipboard history as you open axClipboard to axKit Tools
15. **Be asked before an AI assistant takes away what Ctrl+Z cannot bring back**
    - Keep the transcript when an AI assistant asks to clear it
    - Hear which step an AI assistant's Undo would take back, and keep it
    - Let an AI assistant's Undo take back the step it named
    - Hear the field as an AI assistant's template would leave it, and keep the field
    - Keep your typing when an AI assistant asks to undo it
16. **Keep an AI assistant from opening your password database**
    - Say yes to an AI assistant's Open on a password database and hear that it was not done

## NVDA only

Steps and keys: `docs/axKit/workflows/nvda-only.md` (in Claude's working folder: `workflows-nvda-only.md`).

1. **Press Enter twice quickly on Clear history in the Actions menu, with NVDA listening**
    - Hear that a doubled Enter on Clear history clears nothing
    - Clear the history with Enter once the question was heard
2. **Use the window's keys from an open menu**
    - Open another app with its key from an open menu
3. **Hear the Claude Code menu open with its letter, with NVDA listening**
    - Open the Claude Code menu with Alt+L and hear its first item
4. **Hear a question arrive while reading the conversation, and go to it with Tab, with NVDA listening**
5. **Read a long reply with Say all while Claude writes**
6. **Interrupt Claude and hear it, with NVDA listening**
7. **Jump in the conversation with a letter key and hear the line, not the letter, with NVDA listening**
8. **Hear a message queued while Claude works and taken, with NVDA listening**
9. **Hear a permission question read by the focus and answer it, with NVDA listening**
10. **Hear the stream's new answers and refusals**
11. **Hear a message sent, the reply and Done, with NVDA listening**
12. **Hear a message queued while the model writes and taken, with NVDA listening**
13. **Hear axChatLocal connect, a reply and Done, with NVDA listening**
14. **Hear a reply stopped and a long reply's reading ended by a key, with NVDA listening**
15. **Hear axClipboard come up with the selected text as its search, with NVDA**
    - Hear axClipboard come up with the selected text in its field
    - Quit axClipboard
16. **Come back to the right place after a Windows dialog**
17. **Hear axDown's notices and palette with NVDA**
18. **Hear the path once at each arrival in the address field**
    - Arrive in the address field by Alt+D from the list
19. **Find a name backwards with Shift and a letter**
    - Go back to the name before with Shift and its letter
20. **Move through a typed path by level with Alt and the arrows**
    - Complete a path with Alt and Down, Alt let go
21. **Hear why axHelp took no screenshot, from another program, with NVDA**
    - Hear that the screenshot could not be taken
22. **Hear why axHelp took no screenshot of a sensitive app's window, with NVDA**
    - Hear that axHelp takes no picture of a sensitive app's window
23. **Hear axHelp's conversation come up with the selected text in its message field, with NVDA**
    - Hear the conversation come up with the selected text in its message field
    - Close the conversation and quit axHelp
24. **Hear that Claude's working folder could not be made, from another program, with NVDA**
    - Hear that the working folder could not be made, from the screenshot key
    - Hear that the working folder could not be made, from the conversation's key
25. **Add a task from another program with axOpen's key, with NVDA**
    - Add a task from another program and go back to it
    - Add a task, fill in its details, and leave them with Escape
26. **Hear Add a task come up with the selected text as its title, with NVDA**
    - Hear Add a task come up with the selected text as its title
27. **Hear what another program changed in a list as you come back to axList**
    - Hear the items another program added
28. **Put a template into a field of a form**
    - Choose a template from a form field's menu
29. **Hear axOpen come up after it started with Windows, with NVDA**
    - Hear axOpen come up the first time after it started with Windows
    - Hide axOpen and hear it come up again
30. **Hear axOpen come up with the selected text as its words searched, with NVDA**
    - Hear axOpen come up with the selected text in its field
31. **Hear why Replace at once put nothing in, from another program, with NVDA**
    - Hear that no text was taken
    - Hear that no template matches the word
32. **Put a template into another window from axTemplate's launcher, with NVDA**
    - Put a template in where the caret was
    - Put a template in around what is selected
    - Search for templates with the selected text
    - Replace a word at once
    - Make a new template of the selected text
33. **Hear axTemplate's launcher come up with the selected text as its search, with NVDA**
    - Hear the launcher come up with the selected text in its field
    - Quit the launcher
34. **Hear the caution of a command another program put into the command field**
    - Hear that another program put the command there, before the command, and again on coming back to the field
