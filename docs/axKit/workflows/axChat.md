# axChat: workflows

Written by `tools/workflows.ps1`; never edit it by hand. Every goal below is played by axKit's automated checks as it
is written here: the steps are what the check presses and types, and the lines under a step are what axKit says. A
line "You hear" gives what axKit says there; "something with" and words in quotes give a part of it. After "Type"
the text to type stands in quotes: the quotes and the full stop after them are not typed. The file names and the
words typed are the check's examples: use your own. Where a step names a command after its key, the key is that
command's in this version of axKit.

## Connect to a model on a local server

Starts with: Open axChat.

### Connect to llama.cpp's server

1. Press Tab.
2. Press Ctrl+A.
3. Type "http://127.0.0.1:39931/models/reply-short".
4. Press Enter.
    You hear the sound Ready.
    You hear: Connected to llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Hear the model and the tokens

1. Press F8 (Say the details; Actions menu).
    You hear: llama.cpp server, model qwen2.5-0.5b-instruct-q4_k_m.

### Connect again from the menu

1. Choose Connect to in the Session menu.
2. Press Tab.
3. Press Escape.
    You hear: Still connected as before.

## Ask the model and hear its reply

Starts with: Open axChat.

### Send a message and hear the reply

1. Type "Name three colours of the rainbow in one short sentence.".
2. Press Enter.
    You hear the sound Sent.
    You hear the sound Responding.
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

Starts with: Open axChat.

### Stop the reply

1. Type "Write a heading, a list of three facts about lighthouses and a closing sentence.".
2. Press Enter.
    You hear the sound Responding.
    You hear: Lighthouses are towers or structures.
3. Press Ctrl+I (Stop the reply; Actions menu).
    You hear: Stopped.

### Send the next message after a stop

1. Press Alt+1 (Message field; Navigation menu).
2. Type "And one more fact?".
3. Press Enter.
    You hear the sound Responding.
4. Press Ctrl+I (Stop the reply; Actions menu).
    You hear: Stopped.

## Hear why the server did not answer

Starts with: Open axChat.

### Hear that the key was not accepted

1. Press Tab.
2. Press Ctrl+A.
3. Type "http://127.0.0.1:39934/models-no-key/reply-short".
4. Press Enter.
    You hear the sound Notice.
    You hear: The key was not accepted. The server said: Invalid API Key.

### Hear a request the server refused

1. Press Ctrl+A.
2. Type "http://127.0.0.1:39934/models/bad-request".
3. Press Enter.
    You hear: Connected to llama.cpp server.
4. Type "Hello there.".
5. Press Enter.
    You hear: Failed: Expected 'messages' to be an array (the server's answer, code 400). The message is back in the field.
6. Press Alt+2 (Conversation; Navigation menu).

### Hear that the model is still loading

1. Press Enter.
    You hear: Failed: Loading model (the server's answer, code 503).
