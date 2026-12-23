# axChatCloud: workflows

Written by `tools/workflows.ps1`; never edit it by hand. Every goal below is played by axKit's automated checks as it
is written here: the steps are what the check presses and types, and the lines under a step are what axKit says. A
line "You hear" gives what axKit says there; "something with" and words in quotes give a part of it. After "Type"
the text to type stands in quotes: the quotes and the full stop after them are not typed. The file names and the
words typed are the check's examples: use your own. Where a step names a command after its key, the key is that
command's in this version of axKit.

## Keep typing while Claude asks, and open the question when you choose, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Keep typing while Claude asks for permission

1. Type "Typed words".
2. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear the sound Notice.
    You hear: Permission request waiting.
3. Type ", and more".

### Press Enter to open the permission request that waited, and answer it

1. Press Enter.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.

### Open a waiting question with Claude's question again, and find your words kept

1. Type "Kept words".
2. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear: Permission request waiting.
3. Press F7 (Claude's question again; Navigation menu).

### Empty the field, and press Enter to open the permission request that waited

1. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear: Permission request waiting.
2. Press Ctrl+A, Delete.
3. Press Enter.

### Hear that Claude took back a question that waited

1. Type "Third words".
2. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear: Permission request waiting.
    You hear: Question closed.

### Close the window while a question waits, and keep working

1. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear: Permission request waiting.
2. Press Alt+F4.
    You hear: Claude is waiting for your answer.
3. Press Escape.

### Open the permission request that waited, and find its keys held for a moment

1. Press F7 (Claude's question again; Navigation menu).
2. Press Enter.
    You hear the sound Edge.

### Press Enter on a slash command while a question waits, and run nothing

1. Type "/compact".
2. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear: Permission request waiting.
3. Press Enter.

### Cancel the question that Enter opened, and find your message kept

1. Type "Fourth words".
2. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear: Permission request waiting.
3. Press Enter.

## Answer nothing with one Enter when Claude Code takes a question back and asks another while you type, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### The question asked in place of one taken back answers nothing at the first Enter

1. Press Enter.
    You hear the sound Charged.
    You hear: Enter again answers: 1. No, Bash del b.txt.

## With questions shown at once while you type, answer only with a second Enter, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Keep typing while Claude asks for permission, and answer nothing by mistake

1. Type "Typed words".
2. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear the sound Notice.
3. Type "x".
    You hear the sound Edge.
4. Type "y".
    You hear the sound Unassigned.
    You hear: Arrows select, Enter twice submits. 1. No, Bash del a.txt.
5. Press Enter.
    You hear the sound Charged.
    You hear: Enter again answers: 1. No, Bash del a.txt.

### Press Enter again to answer, and find your words where you left them

1. Press Enter.
    You hear the sound ChargedSent.
    You hear: Sent: 1, No.
2. Type ", and more".

### Hear the question again with Claude's question again, its instruction and your answer last

1. Type "Kept words".
2. Press Ctrl+P (Next permission mode; Claude Code menu).
3. Press Ctrl+Q (Claude's question again; Navigation menu).
    You hear: Arrows select, Enter twice submits. 1. No, Bash del b.txt.

### Answer a question that arrives while the field is empty, starting on No

1. Press Ctrl+P (Next permission mode; Claude Code menu).
2. Press Shift+Enter.
    You hear the sound ChargedSent.
    You hear: Sent: 1, No.
    You hear: c kept.

## Clear the conversation at a clear point, run for the assistant after your yes

Starts with: Open axChatCloud with the folder st.

### Clear the conversation at a clear point, after your yes and after Claude's turn

1. Press Alt+1 (Message field; Navigation menu).
2. Type "Tell me when we reach a clear point".
3. Press Enter.
    You hear: Sent.
    You hear: We are at a clear point.
4. Ask Claude to read the window's state.
    The tool answers with message waits: nothing waits.
5. Ask Claude to run the command Clear the conversation.
    The tool answers: The window asks the user whether to run Clear the conversation.
    You hear the sound Offer.
    You hear: Attention.
6. Press Down.
7. Press Ctrl+Enter (Send the message).
    You hear: axAutomate ran Clear the conversation. The conversation is cleared when Claude is done.

## Keep the conversation when the assistant asks to clear it, and clear it yourself

Starts with: Open axChatCloud with the folder cl.

### Keep the conversation when the assistant asks to clear it

1. Ask Claude to run the command Clear the conversation.
    The tool answers: The window asks the user whether to run Clear the conversation.
2. Press Escape.
    You hear: Clear the conversation not run.
3. Press Alt+2 (Conversation; Navigation menu).

### Clear the conversation yourself from the Actions menu

1. Press Alt+1 (Message field; Navigation menu).
2. Choose Clear the conversation in the Actions menu.
    You hear: Sent.
    You hear: Conversation cleared.
3. Press Alt+2 (Conversation; Navigation menu).

## Finish typing a message to Claude while an AI assistant's request waits

Starts with: Open axChatCloud with the folder cl.

### Let an AI assistant clear the conversation asked while the message field is empty

1. Ask Claude to run the command Clear the conversation.
    The tool answers: The window asks the user whether to run Clear the conversation.
    You hear the sound Offer.
    You hear: Attention.
2. Press Down.
3. Press Ctrl+Enter (Send the message).
    You hear: axAutomate ran Clear the conversation.
    You hear: Conversation cleared.

### Finish typing a message while an AI assistant's request waits

1. Type "Say after".
2. Ask Claude to run the command Clear the conversation.
    The tool answers: The window asks the user whether to run Clear the conversation.
    You hear the sound Offer.
    You hear: Automation request waiting.

### Show the waiting request with Enter, and send nothing

1. Press Enter.
2. Press Escape.
    You hear: Clear the conversation not run.

### Send the message with your own Enter after the answer

1. Press Enter.
    You hear: Sent.
    You hear: Done. claude: after.

## Hear that Claude's reply arrived while you type a message, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Send a message and hear its reply without bells

1. Type "Hello".
2. Press Enter.
    You hear: Sent.
    You hear: Done. claude: hello.
    You hear the sound Done.

### Keep typing while Claude replies, and hear two bells for each piece of the reply

1. Type "Typed words".
2. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear the sound ReplyBells.
    You hear the sound ReplyBells.

## Give Claude Code back its own lasting yes, as recorded, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Allow a command with the rule Claude Code suggests for this folder

1. Press End.
2. Press Up.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 4, Yes, and from now on in this folder.
    You hear: Done. claude: done.

### Allow a Write with the mode Claude Code suggests for this session

1. Press End.
2. Press Up.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 4, Yes, and for this session, turn accept edits on.
    You hear: Done. claude: written.

## A clear that waits for Claude is dropped, and the window says so

Starts with: Open axChatCloud with the folder m.

### A message sent while the clear waits drops it

1. Press Alt+1 (Message field; Navigation menu).
2. Type "A different message".
3. Press Enter.
    You hear: Queued.
4. Press Alt+2 (Conversation; Navigation menu).

### An interrupt while the clear waits drops it

1. Press Ctrl+I (Interrupt; Actions menu).
    You hear: Interrupted.
2. Press Alt+2 (Conversation; Navigation menu).

### Claude stopping while the clear waits drops it

1. Press Ctrl+P (Next permission mode; Claude Code menu).
2. Press Alt+2 (Conversation; Navigation menu).

## Hear the reply's lines only when the cursor is not in the conversation

Starts with: Open axChatCloud with the folder st.

### Keep the reply's lines silent while reading the conversation

1. Choose Speak reply lines while I read the conversation in the Options menu, Speech.
    You hear: Speak reply lines while I read the conversation.
2. Type "Write about blue".
3. Press Enter.
    You hear: Sent.
4. Press Alt+2 (Conversation; Navigation menu).
    You hear: Done.

## Hear the edge sound at the first and the last row of the conversation and the message field

Starts with: Open axChatCloud with the folder st.

### Hear the edge sound at the end of the conversation

1. Press Alt+2 (Conversation; Navigation menu).
2. Press Ctrl+End.
3. Press Down.
    You hear the sound Edge.

## Read the conversation while a question arrives, and go to it with Tab

Starts with: Open axChatCloud with the folder st. Close the window. Open axChatCloud with the folder st.

### Read the conversation while a permission request arrives, the focus staying there

1. Type "Run the ping".
2. Press Alt+2 (Conversation; Navigation menu).
3. Press Ctrl+Home.
4. Press Down three times.
5. Choose Send message in the Actions menu (key: Enter in the message field).
    You hear: Sent.
    You hear the sound Notice.
    You hear: Attention. Permission request. Tab goes to it.

### Go to the question with Tab and answer it

1. Press Tab.
    The focus moves to Permission request: Extra sensitive: Claude asks to use Bash: ping -n 2 127.0.0.1. Asked by Claude, an AI: read the explanation before you allow it. This is an extra sensitive operation: take extra care before you allow it.
2. Press Down twice.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear: Done. claude: pinged.

### Let a question take the keyboard from the conversation as it arrives

1. Type "Run the ping".
2. Press Alt+2 (Conversation; Navigation menu).
3. Press Ctrl+Home.
4. Press Down three times.
5. Choose Send message in the Actions menu (key: Enter in the message field).
    You hear: Sent.
    You hear the sound Notice.
    You hear: Attention.
    The focus moves to Permission request: Extra sensitive: Claude asks to use Bash: ping -n 2 127.0.0.1. Asked by Claude, an AI: read the explanation before you allow it. This is an extra sensitive operation: take extra care before you allow it.

### Answer the question the window went to

1. Press Down twice.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear: Done. claude: pinged.

### Let a question take the keyboard at once as it arrives

1. Type "Run the ping".
2. Press Alt+2 (Conversation; Navigation menu).
3. Press Ctrl+Home.
4. Press Down three times.
5. Choose Send message in the Actions menu (key: Enter in the message field).
    You hear: Sent.
    You hear: Attention.

### Answer the question that took the keyboard at once

1. Press Down twice.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear: Done. claude: pinged.

## Read a wrapped paragraph row by row with Down while output arrives, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Down from the start of a wrapped row goes to the next row after output arrives

1. Press Alt+2 (Conversation; Navigation menu).
2. Press Ctrl+Home.
3. Press Down nine times.

## Go back to the conversation at the start of a wrapped row and read on with Down while output arrives, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Down from the start of a wrapped row goes to the next row after the focus came back and output arrived

1. Choose Keyboard shortcuts in the Help menu.
2. Press Escape.
3. Press Down.

## Hear the ends of a question's answers, where Left and Right move nothing

Starts with: Open axChatCloud with the folder st.

### Hear the ends of a question's answers

1. Press Up.
    You hear the sound Edge.
    You hear: 1. No, Bash ping -n 2, and more.

## Change the word said before a question, and hear it at the next question, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Save a word of your own to be said before a question

1. Choose Word said before a question in the Options menu.
2. Press Ctrl+A.
3. Type "Listen".
4. Press Enter.
    You hear: Saved.

### Save a word of more than 100 characters, and hear that it was cut

1. Choose Word said before a question in the Options menu.
2. Press Ctrl+A.
3. Type "Listen to the question that has just arrived, read every word of it, and answer it only once you know what it asks of you here".
4. Press Enter.
    You hear: Saved, cut to 100 characters.

## Follow a turn of Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Send a message and hear the reply and Done

You hear the Ready sound and Ready.
1. Type "Say ok".
2. Press Enter.
    You hear the Sent sound and Sent.
    You hear the Responding sound and Responding.
    You hear: Done. claude: ok.
    You hear the sound Done.
3. Press Alt+2 (Conversation; Navigation menu).

### Start a new session and send a message

1. Press Alt+1 (Message field; Navigation menu).
2. Press Ctrl+N (New session; Session menu).
3. Press Enter.
    You hear: New session in st.
    You hear: Ready.
4. Type "Say ok".
5. Press Enter.
    You hear: Sent.
    You hear: Done. claude: ok.

## Change Claude Code's mode and use the window's commands over the stream

Starts with: Open axChatCloud with the folder st.

### Go to Claude Code's next permission mode

You hear: Ready.
1. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear: accept edits on.

### Send a message in the new mode

1. Type "Write the file".
2. Press Enter.
    You hear: Sent.
    You hear: Done. claude: written.
3. Press Alt+2 (Conversation; Navigation menu).

### Restart Claude Code

1. Press Ctrl+Shift+R (Force Claude to restart; Claude Code menu).
2. Press Enter.
    You hear: Restarting.
    You hear: Ready.
3. Press Alt+2 (Conversation; Navigation menu).

## Hear that Claude Code's stream ended

Starts with: Open axChatCloud with the folder st.

### Learn that Claude Code ended and stay in the window

You hear: Ready.
1. Type "Say ok".
2. Press Enter.
    You hear the Sent sound and Sent.
    You hear: Claude stopped.
    You hear: error: There's an issue with the selected model.
3. Press Escape.
4. Press Alt+2 (Conversation; Navigation menu).

## Answer what Claude asks to do, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Say yes to Claude Code in this folder

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.

### Hear what Claude asks to do, with no first

1. Type "Run the ping".
2. Press Enter.
    You hear: Sent.
    You hear the sound Tool.
    You hear the sound Notice.
    You hear: Attention.
    The focus moves to Permission request: Extra sensitive: Claude asks to use Bash: ping -n 2 127.0.0.1. Asked by Claude, an AI: read the explanation before you allow it. This is an extra sensitive operation: take extra care before you allow it.

### Read everything Claude asks to do before answering

1. Press End.
2. Press Ctrl+Enter (Send the message).
3. Press Enter.

### Allow it once

1. Press Up twice.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear the sound Sent.
    You hear: Done. claude: pinged.
    You hear the sound Done.
3. Press Alt+2 (Conversation; Navigation menu).

## Say no to Claude Code in a folder, and to what Claude asks to do

Starts with: Open axChatCloud with the folder st.

### Be asked again and say yes

1. Press Ctrl+Shift+R (Force Claude to restart; Claude Code menu).
    You hear: Start Claude Code in this folder?
2. Press Tab.
3. Press Enter.
    You hear: Ready.

### Refuse what Claude asks to do

1. Press Enter.
    You hear: Sent.
    You hear the sound Notice.
    The focus moves to Permission request: Extra sensitive: Claude asks to use Write: C:\work\probe-denied.txt. Asked by Claude, an AI: read the explanation before you allow it. This is an extra sensitive operation: take extra care before you allow it.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.
    You hear the sound Sent.
    You hear the sound Click.
    You hear: Done. claude: No, it was not created.
    You hear the sound Done.
3. Press Alt+2 (Conversation; Navigation menu).

## Answer Claude's own questions over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Answer the first question in your own words

1. Type "Ask me two things".
2. Press Enter.
    You hear: Sent.
    You hear the sound Notice.
    The focus moves to Question 1 of 2: What is your favourite colour?

### Choose Other and type your own answer

1. Press End.
2. Press Enter.
    You hear: Enter again answers: 4. Other.
3. Press Enter.
    You hear the sound ChargedSent.
    You hear: Sent: 4, Other. Your words next.
    You hear: Other chosen. Type your answer.
4. Press Escape.
    The focus moves to Question 1 of 2: What is your favourite colour?

### Tick several answers of the second question

1. Press Space.
2. Press Down twice.
3. Press Space.
4. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, Apple, 3, Cherry.
    You hear: Done. claude: thanks.

## Interrupt Claude over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Refuse a waiting question with the interrupt key

1. Type "Run the long ping".
2. Press Enter.
    You hear: Sent.
    You hear: Permission request: Extra sensitive: Claude asks to use Bash: ping -n 20 127.0.0.1.
3. Press Ctrl+I (Interrupt; Actions menu).
    You hear: Cancelled.

### Interrupt the turn that runs

1. Press Ctrl+I (Interrupt; Actions menu).
    You hear: Interrupting.
    You hear: Interrupted.

### Go on after the interrupt

1. Press Alt+1 (Message field; Navigation menu).
2. Type "Still there?".
3. Press Enter.
    You hear: Sent.
    You hear: Done. claude: still here.
4. Press Alt+2 (Conversation; Navigation menu).

## Be asked again when Claude asks the same thing twice, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Allow the first of two calls that read the same

1. Type "Change the notes".
2. Press Enter.
    You hear: Sent.
    You hear: Attention.
    The focus moves to Permission request: Extra sensitive: Claude asks to use Edit: notes.txt. Asked by Claude, an AI: read the explanation before you allow it. This is an extra sensitive operation: take extra care before you allow it.
3. Press Down twice.
4. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.

### Hear the second call asked anew, with no first

You hear: Attention.
The focus moves to Permission request: Extra sensitive: Claude asks to use Edit: notes.txt. Asked by Claude, an AI: read the explanation before you allow it. This is an extra sensitive operation: take extra care before you allow it.
1. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.
    You hear: Done. claude: one of two.

## Allow a call with the lasting yes Claude Code suggests, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Allow it with the lasting yes Claude Code suggests

1. Press End.
2. Press Up.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 4, Yes, and for this session, turn accept edits on.
    You hear: Done. claude: written.

## Hear that a hook asks before Claude's call, and why, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Hear that a hook asks, and the hook's reason

1. Type "Write the file".
2. Press Enter.
    You hear: Sent.

### Find Explain as the last answer, and refuse the call

1. Press End.
2. Press Home.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.
    You hear: Done. claude: left as it was.

## Hear the next question start on No after Claude Code took one back, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Hear the next question start on No after Claude Code took the first back

1. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.

## Let Claude run a command over its stream, with Claude Code itself

Starts with: Open axChatCloud with the folder st.

### Start Claude Code over its stream in a folder

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.

### Answer Claude Code's own question for a command

1. Type "Use your shell tool to run exactly this command, then tell me in one short sentence what happened: ping -n 2 127.0.0.1".
2. Press Enter.
    You hear: Sent.
    You hear: Claude asks to use.
3. Press Down twice.
4. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear: Done.
5. Press Alt+2 (Conversation; Navigation menu).

## Refuse a command, stop a reply and answer Claude's own question over the stream, with Claude Code itself

Starts with: Open axChatCloud with the folder st.

### Refuse a command Claude asks to run

1. Type "Use your shell tool to run exactly this command, then tell me in one short sentence what happened, and if I refuse it do not try it in any other way: ping -n 2 127.0.0.1".
2. Press Enter.
    You hear: Sent.
    You hear: Claude asks to use.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.
    You hear: Done.

### Stop a reply Claude is writing

1. Type "Write a numbered list of eighty different kinds of fruit, one on each line, with a short sentence about each.".
2. Press Enter.
    You hear: Sent.
3. Press Ctrl+I (Interrupt; Actions menu).
    You hear: Interrupted.

### Answer a question Claude asks you

1. Type "Use your AskUserQuestion tool to ask me one question: which colour I prefer, with the two options Red and Blue. Then reply with only the colour I chose.".
2. Press Enter.
    You hear: Sent.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1.
    You hear: Done.
4. Press Alt+2 (Conversation; Navigation menu).

## Choose the model and the effort over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Choose the model from the list Claude Code gave

1. Choose Choose the model in the Actions menu.
    The focus moves to Choose the model.
2. Press Down four times.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 5, Haiku 5.5.

### Choose the effort

1. Press Alt+1 (Message field; Navigation menu).
2. Choose Choose the effort in the Claude Code menu.
    The focus moves to Choose the effort.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, low.

### Send a message after the choices

1. Press Alt+1 (Message field; Navigation menu).
2. Type "Say ok".
3. Press Enter.
    You hear: Done. claude: ok.

## See the earlier conversation when Claude Code's stream takes it up

Starts with: Open axChatCloud with the folder st. Close the window.

### Read the earlier conversation in a new window

1. Open axChatCloud with the folder st.
    You hear: Ready.
2. Press Alt+2 (Conversation; Navigation menu).

### Go on with the conversation

1. Press Alt+1 (Message field; Navigation menu).
2. Type "Say ok".
3. Press Enter.
    You hear: Sent.
    You hear: Done.
4. Press Alt+2 (Conversation; Navigation menu).

## Take a conversation of Claude Code's stream up again, with Claude Code itself

Starts with: Open axChatCloud with the folder hand, taking up the last conversation. Close the window.

### Take the conversation up over the stream again and read its earlier part

1. Open axChatCloud with the folder hand, taking up the last conversation.
    You hear: Ready.
2. Press Alt+2 (Conversation; Navigation menu).

## Allow a tool for the rest of the session, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Hear that the question is extra sensitive, and that answer 4 is a yes for the session

1. Type "Write the files".
2. Press Enter.
    You hear: Sent.

### Read what the yes for the session remembers before giving it

1. Press End.
2. Press Ctrl+Enter (Send the message).
3. Press Enter.

### Allow every use of Write for the rest of the session

1. Press Up.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 4, Yes, and do not ask again in this session for any use of Write.

### Hear a call of another tool asked as ever

1. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.
    You hear: Done. claude: two of three.

### Forget the session's remembered answers

1. Choose Forget this session's remembered answers in the Claude Code menu.
    You hear: 1 remembered answer forgotten: its questions are asked again.
2. Choose Forget this session's remembered answers in the Claude Code menu.
    You hear: No answers are remembered for this session.

## Give Claude full permission in a folder, and take it back, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Hear the question of full permission, and give nothing with Enter

1. Choose Full permission in this folder in the Claude Code menu.
2. Press Enter.
    You hear: Full permission not given.

### Hear a tool call allowed without asking while full permission is on

1. Type "List the folder".
2. Press Enter.
    You hear: Sent.
    You hear: Allowed without asking, full permission is on: Bash dir.
    You hear: Done. claude: listed.

### Switch full permission off, without a question

1. Choose Full permission in this folder in the Claude Code menu.
    You hear: Full permission off: Claude Code's permission questions are asked again.

### Hear the next call asked as ever, and refuse it

1. Type "Write the file".
2. Press Enter.
    You hear: Sent.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.
    You hear: Done. claude: left as it was.

## Refuse what Claude asks to do and tell Claude why, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Hear both refusals before any yes

1. Type "Write the file".
2. Press Enter.
    You hear: Sent.
    You hear the sound Notice.

### Choose to tell Claude why, then go back to the list

1. Press Down.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 2, No, and tell Claude why. Your words next.
3. Press Escape.

### Refuse with your own words

1. Press Down.
2. Press Ctrl+Enter (Send the message).
3. Type "Use notes.txt instead".
4. Press Enter.
    You hear: Sent: Use notes.txt instead.
    You hear: Done. claude: No, it was not created.
5. Press Alt+2 (Conversation; Navigation menu).

## Type a slash command or a ! line over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Send a name that is no command as a message

1. Type "/probe-no-such-command".
2. Press Enter.
    You hear: Not sent: Claude Code takes no command /probe-no-such-command. It would go to Claude as a message. Enter again sends it so.
3. Press Enter.
    You hear: Sent.
    You hear: Done. claude: ok.
4. Press Alt+2 (Conversation; Navigation menu).

## Read what a tool printed, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Hear the reply, and not what the tools printed

1. Type "Run the two commands".
2. Press Enter.
    You hear: Sent.
    You hear: Done. claude: listed.

### Read the first lines of what each command printed under its call

1. Press Alt+2 (Conversation; Navigation menu).

### Quote a line of the reply in your next message

1. Press Alt+2 (Conversation; Navigation menu).
2. Press Ctrl+Home.
3. Press C.
    You hear: claude: listed.
4. Press Enter.
    You hear: copied.

## Choose an earlier conversation to resume, over Claude Code's stream

Starts with: Open axChatCloud with the folder st. Close the window.

### Hear the folder's conversations, newest first

1. Open axChatCloud with the folder st.

### Start nothing when no conversation is chosen

1. Press Escape.
    You hear: Cancelled.
2. Press Alt+2 (Conversation; Navigation menu).

### Choose the conversation and go on with it

1. Press Ctrl+Shift+R (Force Claude to restart; Claude Code menu).
2. Press Ctrl+Enter (Send the message).
    You hear something with "Sent: 1" in it.
    You hear: Ready.
3. Press Alt+2 (Conversation; Navigation menu).

## Approve Claude's plan, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Go to plan mode

1. Press Ctrl+P (Next permission mode; Claude Code menu).
    You hear: plan mode on.

### Hear the plan with its caution, the no that keeps planning first

1. Type "Plan the file".
2. Press Enter.
    You hear: Sent.
    You hear the sound Notice.
    You hear: Attention.
    The focus moves to Approval: Claude has a plan and asks to carry it out. Written by Claude, an AI: read the whole plan before you approve it. Approving lets Claude carry it out.

### Read the whole plan before answering

1. Press End.
2. Press Ctrl+Enter (Send the message).
3. Press Enter.

### Approve the plan and approve each edit yourself

1. Press Up twice.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 2, Yes, and manually approve edits.
    You hear: manual mode on.
3. Press Down twice.
4. Press Ctrl+Enter (Send the message).
    You hear: Done. claude: carried out.
5. Press Alt+2 (Conversation; Navigation menu).

## Have an answer go only to the question it was given to, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Refuse a first call

1. Type "Change the notes".
2. Press Enter.
    You hear: Sent.
    You hear the sound Notice.
3. Press Ctrl+Enter (Send the message).
    You hear: Sent: 1, No.
    You hear: Done. claude: left as it was.

## Clear a conversation taken up from before and go on

Starts with: Open axChatCloud with the folder st. Close the window. Open axChatCloud with the folder st.

### Clear a conversation taken up from before

1. Type "/clear".
2. Press Enter.
    You hear: Conversation cleared.
3. Press Alt+2 (Conversation; Navigation menu).

### Go on after the clear, which is not said again

1. Press Alt+1 (Message field; Navigation menu).
2. Type "Say after".
3. Press Enter.
    You hear: Sent.
    You hear: Done. claude: after.
4. Press Alt+2 (Conversation; Navigation menu).

## Hear the answer a fast run of arrows lands on

Starts with: Open axChatCloud with the folder st.

### Run quickly down a question's answers and land on the last

1. Choose Choose the model in the Actions menu.
    The focus moves to Choose the model.
2. Press quickly, one after another, Down, Down, Down, Down.

## Come back to a text field where you left it

Starts with: Open axChatCloud with the folder st.

### Leave a field with Tab and come back, and type on where the caret was

1. Press Tab.
2. Press Shift+Tab.
3. Type "X".

### Do the same after the window set the field's text

1. Press Tab.
2. Press Shift+Tab.
3. Type "X".

## Clear or compact the conversation over Claude Code's stream and go on

Starts with: Open axChatCloud with the folder cl.

### Clear the conversation and go on

1. Type "Say before".
2. Press Enter.
    You hear: Sent.
    You hear: Done. claude: before.
3. Type "/clear".
4. Press Enter.
    You hear: Conversation cleared.
5. Type "Say after".
6. Press Enter.
    You hear: Sent.
    You hear: Done. claude: after.
7. Press Alt+2 (Conversation; Navigation menu).

### Compact the conversation and go on

1. Type "Remember mango".
2. Press Enter.
    You hear: Sent.
    You hear: Done. claude: noted.
3. Type "/compact".
4. Press Enter.
    You hear: Conversation compacted.
5. Type "Which word".
6. Press Enter.
    You hear: Sent.
    You hear: Done. claude: mango.

## Turn the background music off and on during a reply over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Turn the background music off and on during a reply

1. Type "Write a long story".
2. Press Enter.
    You hear the sound StartMusic.
3. Press Ctrl+M (Background music on or off).
    You hear the sound StopMusic.
    You hear: Background music off.
4. Press Ctrl+M (Background music on or off).
    You hear the sound StartMusic.
    You hear: Background music on.
5. Type "Second".
6. Press Enter.
    You hear: Queued.
    You hear the sound StopMusic.
    You hear: claude: second.

## Hear what runs in the background over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Hear what runs in the background

1. Type "Start a background task".
2. Press Enter.
    You hear: claude: started.
    You hear the sound BackgroundStart.
    You hear: In the background: 1 shell started.
3. Press F8 (What runs in the background; Claude Code menu).
    You hear: 1 shell in the background.
    You hear the sound BackgroundChord.

### Run a command the stream lists that prints its words, and go on

1. Type "/goal".
2. Press Enter.
    You hear: Sent.
    You hear: Done. No goal set.
3. Press Alt+2 (Conversation; Navigation menu).
4. Press Alt+1 (Message field; Navigation menu).
5. Type "Third".
6. Press Enter.
    You hear: claude: third.

## The core set of axChatCloud over the stream, with Claude Code itself

Starts with: Open axChatCloud with the folder st.

### Start Claude Code in a folder with a slow start hook and hear Ready

You hear: Start Claude Code in this folder?
1. Press Tab.
2. Press Enter.
    You hear: Ready.

### Send a message and hear Done

1. Type "Reply with exactly the single word ok.".
2. Press Enter.
    You hear: Sent.
    You hear: Done.

### Allow a command Claude asks to run, once

1. Type "Use your shell tool to run exactly this command, then reply with the single word pinged: ping -n 2 127.0.0.1".
2. Press Enter.
    You hear: Sent.
    You hear: Claude asks to use.
3. Press Down twice.
4. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear: Done.

### Interrupt a reply and go on

1. Type "Write a numbered list of eighty different kinds of fruit, one on each line, with a short sentence about each.".
2. Press Enter.
    You hear: Sent.
3. Press Ctrl+I (Interrupt; Actions menu).
    You hear: Interrupted.
4. Type "Reply with exactly the single word back.".
5. Press Enter.
    You hear: Sent.
    You hear: Done.

### Clear the conversation, Tab out and back, and go on

1. Type "/clear".
2. Press Enter.
    You hear: Conversation cleared.
3. Press Tab twice.
4. Press H, N.
5. Press Ctrl+A, Delete.
6. Type "Reply with exactly the single word after.".
7. Press Enter.
    You hear: Sent.
    You hear: Done.

### Run a command that only prints, and go on

1. Type "/goal".
2. Press Enter.
    You hear: Sent.
    You hear: Done.
3. Type "Reply with exactly the single word third.".
4. Press Enter.
    You hear: Sent.
    You hear: Done.
5. Press Alt+2 (Conversation; Navigation menu).

## A conversation window that starts hidden and hides on closing, over Claude Code's stream

Starts with: Open axChatCloud with the folder home\Documents\axKit\Claude, titled axHelp, hiding when it is closed, hidden.

### Bring up the hidden conversation

1. Open axHelp.
2. Choose Open the conversation in the Actions menu (key: Enter).
3. Go back to the first window.
4. Press Tab.
5. Press Enter.
    You hear: Ready.

### Hide the conversation again

1. Close the window.
2. Go to the axHelp window.
3. Choose Open the conversation in the Actions menu (key: Enter).
4. Go back to the first window.

### End Claude and close the window for good

1. Choose End Claude and close this window in the Session menu.

## Hear a message taken while Claude works, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Send a message while Claude works and hear it taken

1. Type "Second".
2. Press Enter.
    You hear: Queued.
    You hear: Message taken.
    You hear: Responding.
    You hear: claude: second answer.
3. Press Alt+2 (Conversation; Navigation menu).

## Hear two messages taken together while Claude works, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Send two messages while Claude works and hear them taken once

1. Type "Third".
2. Press Enter.
    You hear: Queued.
    You hear the sound Sent.
3. Type "Second".
4. Press Enter.
    You hear: Queued.
    You hear the sound Sent.
    You hear: 2 messages taken.
    You hear the Responding sound and Responding.
    You hear: Done. claude: second answer.
    You hear the sound Done.

## Interrupt Claude while a message waits, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Send a message while Claude works, then interrupt the turn

1. Type "Waiting one".
2. Press Enter.
    You hear: Queued.
    You hear the sound Sent.
3. Press Ctrl+I (Interrupt; Actions menu).
    You hear: Interrupting.
    You hear: Interrupted.
    You hear: Message taken.
    You hear the Responding sound and Responding.
    You hear: Done. claude: waiting one.
    You hear the sound Done.

## Hear a command in the background end while Claude works, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Send a message whose turn runs a command in the background

1. Type "Ping twice".
2. Press Enter.
    You hear the Sent sound and Sent.
    You hear the Responding sound and Responding.
    You hear the sound Notice.
    The focus moves to Permission request: Extra sensitive: Claude asks to use Bash: ping -n 4.
3. Press Down twice.
4. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear the sound BackgroundStart.

### Allow the second command and hear the turn end with no message taken

The focus moves to Permission request: Extra sensitive: Claude asks to use Bash: ping -n 14.
1. Press Down twice.
2. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear the sound BackgroundFinish.
    You hear: Done. claude: both ran.
    You hear the sound Done.

## Hear as much of a reply as Speak replies says, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Hear only the first line of each message of a reply

1. Type "Write about blue".
2. Press Enter.
    You hear: Sent.
    You hear: Done. claude: About the colour blue.

## Hear Claude go on by itself when work in the background ends, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Run a command in the background and hear Claude go on by itself when it ends

1. Type "Run the ping in the background".
2. Press Enter.
    You hear: Sent.
    You hear: Responding.
    You hear the sound Tool.
    You hear the sound Notice.
    The focus moves to Permission request: Extra sensitive: Claude asks to use Bash: ping -n 6 127.0.0.1.
3. Press Down twice.
4. Press Ctrl+Enter (Send the message).
    You hear: Sent: 3, Yes, once.
    You hear: Done. claude: started.
    You hear: Claude goes on by itself.
    You hear: Responding to background work.
    You hear: Done with background work. claude: The background ping finished with exit code 0.
    You hear the sound Done.
5. Press Alt+2 (Conversation; Navigation menu).

## Hear that a hook blocked a message, over Claude Code's stream

Starts with: Open axChatCloud with the folder st.

### Send a message a hook blocks and hear why

1. Type "Reply with exactly: probe-blocked-word".
2. Press Enter.
    You hear: Sent.
    You hear: Message blocked by a hook.
3. Press Alt+2 (Conversation; Navigation menu).

### Send the next message and hear it answered

1. Press Alt+1 (Message field; Navigation menu).
2. Type "Reply with exactly: after".
3. Press Enter.
    You hear: Sent.
    You hear: Done. claude: after.
    You hear the sound Done.
