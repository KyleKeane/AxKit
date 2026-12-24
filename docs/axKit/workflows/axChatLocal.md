# axChatLocal: workflows

Written by `tools/workflows.ps1`; never edit it by hand. Every goal below is played by axKit's automated checks as it
is written here: the steps are what the check presses and types, and the lines under a step are what axKit says. A
line "You hear" gives what axKit says there; "something with" and words in quotes give a part of it. After "Type"
the text to type stands in quotes: the quotes and the full stop after them are not typed. The file names and the
words typed are the check's examples: use your own. Where a step names a command after its key, the key is that
command's in this version of axKit.

## Connect to a model on a local server

Starts with: Open axChatLocal.

### Connect to a server that is already running

1. Press Enter.
    You hear the sound Ready.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Hear the model and the tokens

1. Press F8 (Say the details; Actions menu).
    You hear: llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Connect again from the menu

1. Choose the menu item 1. A running server.
    You hear: Opening A running server.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

## Ask the model and hear its reply

Starts with: Open axChatLocal.

### Send a message and hear the reply

1. Type "Name three colours of the rainbow in one short sentence.".
2. Press Enter.
    You hear the sound Sent.
    You hear the sound StartMusic.
    You hear the sound StopMusic.
    You hear the sound Responding.
    You hear the sound Done.
    You hear: Red, orange, and yellow are the primary colours of the rainbow. Done.

### Go to the reply with its letter

1. Press Ctrl+Home.
2. Press C.
    You hear: ai: Red, orange.

### Quote a line of the reply into the message

1. Press Enter.
    You hear: Line.
2. Press Ctrl+A.
3. Press Delete.

### Hear how many tokens the reply took

1. Press F8 (Say the details; Actions menu).
    You hear: 15 tokens; the conversation 45 tokens.

### Start a new conversation

1. Press Ctrl+N (New conversation; Session menu).
2. Press Enter.
    You hear: New conversation.
3. Press Alt+2 (Conversation; Navigation menu).

## Stop a reply while it is written

Starts with: Open axChatLocal.

### Stop the reply

1. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
2. Press Enter.
    You hear the sound Sent.
    You hear the sound StartMusic.
    You hear the sound StopMusic.
    You hear the sound Responding.
    You hear: Lighthouses are towers or structures.
3. Press Ctrl+I (Stop the reply; Actions menu).
    You hear: Stopped.

### Send the next message after a stop

1. Press Alt+1 (Message field; Navigation menu).
2. Type "And one more fact?".
3. Press Enter.
    You hear the sound Responding.

## Hear why the server did not answer

### Hear that the key was not accepted

1. Open axChatLocal.
    You hear the sound Notice.
    You hear: Opening No key.
    You hear: The key was not accepted. The server said: Invalid API Key.

### Hear a request the server refused

1. Press Ctrl+A.
2. Type "http://127.0.0.1:39934/models/bad-request".
3. Press Enter.
    You hear: Connected to llama.cpp server.
4. Type "Hello there.".
5. Press Enter.
    You hear the sound Notice.
    You hear: Failed: Expected 'messages' to be an array (the server's answer, code 400). The message is back in the field.
6. Press Alt+2 (Conversation; Navigation menu).

### Hear that the model is still loading

1. Press Enter.
    You hear the sound Notice.
    You hear: Failed: Loading model (the server's answer, code 503).

## Start llama.cpp's server from axChatLocal and stop it

Starts with: Open axChatLocal.

### Start llama.cpp's server from the menu

1. Choose Start the server in the Session menu.
    You hear: Starting llama.cpp's server.

### Start the server

1. Press End.
2. Press Ctrl+Enter (Send the message; Actions menu).
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m. axChatLocal's Windows Firewall rule for LlamaStandIn.exe is not there: Session, Block the server's traffic adds it.

### Hear where the server listens and whether a firewall rule holds it

1. Press F7 (Safety; Session menu).
    You hear: llama.cpp's server is running and listens on this computer alone, 127.0.0.1.
    You hear: outgoing traffic of LlamaStandIn.exe.

### Stop the server

1. Choose Stop the server in the Session menu.
    You hear: llama.cpp's server is stopped.

### Start it again with the chat model loaded at its start

1. Choose Start the server in the Session menu.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Start the server at the next start after its question

1. Close the window.
2. Open axChatLocal.
3. Press Enter.
    You hear: Opening Local llama.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

## List the server's models and load one

Starts with: Open axChatLocal.

### List the models and load one

1. Choose Models in the Session menu.
2. Press Enter twice.
    You hear: Loading qwen2.5-0.5b-instruct-q4_k_m.
    You hear: qwen2.5-0.5b-instruct-q4_k_m is loaded.

### Unload a model

1. Choose Models in the Session menu.
2. Press Enter twice.
    You hear: qwen2.5-0.5b-instruct-q4_k_m is unloaded.

## Open a saved connection by its title

### Open a saved connection by its title

1. Open axChatLocal with "Work model".
    You hear: Opening Work model.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Connect to another saved connection from the menu

1. Choose the menu item 2. Second server.
    You hear: Opening Second server.
    You hear the sound Ready.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Connect to a saved connection from the command palette

1. Press F1 (Command palette; Help menu).
2. Type "Work model".
3. Press Enter.
    You hear: Opening Work model.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Save a system prompt on a saved connection

1. Press Tab.
2. Type "Answer in one sentence.".
3. Press Ctrl+Enter (Send the message; Actions menu).
    You hear: Saved Work model; its system prompt goes from the next message.

### Fill a new connection from a saved one

1. Press Alt+L.
2. Press Down.
3. Press Enter.
    You hear: Filled from Second server.
4. Press Tab twice.

### Replace a saved connection by a new one of its title

1. Press Enter twice.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Open the connection used last at the next start

1. Close the window.
2. Open axChatLocal.
    You hear: Opening second server.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Delete a saved connection

1. Choose Change a saved connection in the Session menu.
2. Press Enter.
3. Press Alt+D.
    You hear: Removed second server.

## Choose the model of the conversation

Starts with: Open axChatLocal.

### Choose another model

1. Choose Choose the model in the Session menu.
2. Press Up.
3. Press Enter.
    You hear: The model is now qwen-copy, from the next message.
4. Press F8 (Say the details; Actions menu).
    You hear: llama.cpp server, model qwen-copy.

### Ask the model chosen

1. Type "Name one colour of the rainbow in one short sentence.".
2. Press Enter.
    You hear: The color of the rainbow is red. Done.

## Keep a conversation and open it again

Starts with: Open axChatLocal.

### Turn on Keep conversations

1. Choose Keep conversations in the Options menu, Conversations.
    You hear: Conversations kept, encrypted for your Windows account, for a month.

### Send a message whose conversation is kept

1. Type "Name three colours of the rainbow in one short sentence.".
2. Press Enter.
    You hear: Done.

### Start a new conversation while the one before is kept

1. Press Ctrl+N (New conversation; Session menu).
    You hear: New conversation; the one before is kept.
2. Press Alt+2 (Conversation; Navigation menu).
3. Press Alt+1 (Message field; Navigation menu).

### Open the kept conversation

1. Choose Open a conversation in the Session menu.
2. Press Enter.
    You hear: exchange; it goes on with 127.0.0.1:39940, model qwen2.5-0.5b-instruct-q4_k_m.

### Go on in the kept conversation

1. Type "Name one colour.".
2. Press Enter.
    You hear: Done.

### Open a kept conversation on another connection

1. Choose Open a conversation in the Session menu.
2. Press Enter.
    You hear: exchanges; it goes on with 127.0.0.1:39940, model qwen2.5-0.5b-instruct-q4_k_m.

### Go on with it on the connection in use

1. Type "Name one more colour.".
2. Press Enter.
    You hear: Done.
3. Press Alt+2 (Conversation; Navigation menu).
4. Press Alt+1 (Message field; Navigation menu).

### Remove a kept conversation

1. Choose Open a conversation in the Session menu.
2. Press Delete.
3. Press Alt+R.
    You hear: Removed; the conversation shown is no longer kept; no kept conversation is left.

## Send a conversation too long for the model without its oldest exchanges

Starts with: Open axChatLocal.

### Send it again without the oldest exchange

1. Type "Name one colour.".
2. Press Enter twice.
    You hear: Done.

### Decline, and the message is back in the field

1. Type "Name another colour.".
2. Press Enter.
3. Press Escape.
    You hear: Not sent. The message is back in the field.

## Start llama.cpp's server from a new connection

Starts with: Open axChatLocal.

### Start llama.cpp's server from a new connection

1. Press Enter.
2. Press Alt+L.
3. Press Enter.
    You hear: Filled from Stand-in llama.
4. Press Enter.
    You hear: Starting llama.cpp's server.

## Stop hearing a long reply with any key

Starts with: Open axChatLocal.

### Stop hearing a long reply

1. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
2. Press Enter.
    You hear the sound Responding.
    You hear: Lighthouses are towers or structures.
3. Press End.

## Send messages while a reply is written

Starts with: Open axChatLocal.

### Send a message while a reply is written

1. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
2. Press Enter.
    You hear the sound Responding.
3. Type "Name three colours of the rainbow in one short sentence.".
4. Press Enter.
    You hear the sound Sent.
    You hear: Queued.

### Stop the reply, and the message that waits goes

1. Type "Name three colours of the rainbow in one short sentence.".
2. Press Enter.
    You hear: Queued.
3. Press Ctrl+I (Stop the reply; Actions menu).
    You hear: Stopped. Message taken.
    You hear the sound Responding.
    You hear: Red, orange, and yellow are the primary colours of the rainbow. Done.

## Find the options where axChatCloud has them, and turn the chimes off

Starts with: Open axChatLocal.

### Turn the chimes off

1. Choose Chimes: ready, sent, replying, done in the Options menu, Sounds.

## Hear every sound of a reply while a message waits, and stop hearing a long one

Starts with: Open axChatLocal.

### Send a message while a reply is written and hear it taken

1. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
2. Press Enter.
    You hear the sound Sent.
    You hear the sound StartMusic.
    You hear the sound StopMusic.
    You hear the sound Responding.
    You hear: Lighthouses are towers or structures.
3. Type "Name three colours of the rainbow in one short sentence.".
4. Press Enter.
    You hear the sound Sent.
    You hear: Queued.
    You hear the sound Done.
    You hear: Done. Message taken.
    You hear the sound StartMusic.
    You hear the sound StopMusic.
    You hear the sound Responding.
    You hear the sound Done.
    You hear: Red, orange, and yellow are the primary colours of the rainbow. Done.

### Stop hearing a long reply with a key, and hear its end

1. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
2. Press Enter.
    You hear the sound Responding.
    You hear: Lighthouses are towers or structures.
3. Press End.
    You hear the Done sound and Done.

## Hear the music key, the Queued announcement off, the first lines alone and the thinking switched

Starts with: Open axChatLocal.

### Turn the background music off with its key

1. Press Ctrl+M (Background music on or off).
    You hear: Background music off.

### Turn the background music on again with its key

1. Press Ctrl+M (Background music on or off).
    You hear: Background music on, nothing is running.

### Turn the Queued announcement off

1. Choose "Queued" after a message that waits its turn in the Options menu, Announcements.
    You hear: "Queued" after a message that waits its turn, not checked.

### Hear only the first line of each reply

1. Choose Speak replies: first lines in the Options menu, Speech.
    You hear: Speak replies: first lines.

### Show the model's thinking

1. Choose Show the model's thinking in the Options menu, Conversations.
    You hear: Thinking shown.

## Finish typing a message while an AI assistant's request waits

Starts with: Open axChatLocal.

### Finish typing a message while an AI assistant's request waits

1. Type "Name three colours of the rainbow in one short sentence.".
2. Ask Claude to run the command A new connection.
    The tool answers: The window asks the user whether to run A new connection.
    You hear the sound Offer.
    You hear: Automation request waiting.

### Show the waiting request with Enter, and send nothing

1. Press Enter.
2. Press Escape.
    You hear: Escape again leaves: answers No.
3. Press Escape.
    You hear: A new connection not run.

### Send the message with your own Enter after the answer

1. Press Enter.
    You hear the sound Sent.
    You hear the sound Done.
