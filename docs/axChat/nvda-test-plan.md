# axChat NVDA test plan

Run with NVDA before a release, after `scripts to run-individual-apps\run-axChat.ps1` (or `.\run.ps1 -App chat`), with llama.cpp's server running on this computer (`llama-server.exe --host 127.0.0.1 -m <a model file>`; its default port 9931). Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axChat/SPEC.md` (CH-n.m). The window scripts `tests/scripts/axChat` play the same steps against a stand-in and hold what the window says; this plan is for what only NVDA can tell: what is spoken, in which order, and whether it is cut.

## 1. Start and connect (CH-1, CH-2)

1. Start axChat: NVDA reads "axChat window", then the connection form's first field, "Choose the kind of server, list, llama.cpp server", then "Connect, form". Nothing else.
2. Tab: "Type the server's address, edit, http://127.0.0.1:9931". Tab: the key field, read as protected, its name an instruction.
3. Enter: "Connecting", then "Connected to llama.cpp server, model <the model file's name>"; the focus in "Message, edit". The title reads "<model>, axChat".
4. F1: the command palette; Help, Keyboard shortcuts: the text starts axChat's part with who writes the replies and that they can be wrong.
5. Session, Connect to, with the server stopped: Go: "Not connected, form. Not connected. The server at 127.0.0.1 could not be reached: ...". Escape: "Still connected as before".

## 2. A reply heard (CH-4.1 to CH-4.4, CH-6)

1. Type "Name three colours of the rainbow." and Enter: the sent sound, the working music, then the reply's sound as the music stops, the sentence spoken, then "Done". The caret stays in the field.
2. A long reply (ask for a list of ten facts): each sentence spoken as it ends, none cut by the next, nothing spoken twice, Done after the last.
3. Alt+2: the conversation; Up reads "ai: ..." for the reply's first line; c and Shift+C go between replies; h to a heading of a reply.
4. While a long reply arrives, read the conversation with the arrows: the caret stays where you read, and new lines do not interrupt the line you are on beyond the reply's own speech.
5. F8: the model, the time and the tokens.

## 3. Stop (CH-4.5)

1. Ask for a long text; after its first sentence press Ctrl+I: "Stopped" at once, nothing more of the reply. The conversation ends with the line "stopped".
2. Ctrl+I with no reply running: the refusal's sound and "No reply to stop".
3. Escape in the field: "Enter sends the message; Ctrl+I stops a reply".

## 4. Failures (CH-2.3, CH-4.6, CH-7.2)

1. Start the server with `--api-key <a test key>`; connect without the key: "The key was not accepted. The server said: Invalid API Key". Type the key, Go: connected. Close and start axChat: the key field says a key is kept.
2. Type `http://example.com:9931` and Go: the refusal said, the focus in the address field.
3. Stop the server while a reply arrives: "Failed: The server closed the reply before its end".
4. Send a message, type a few words in the field at once, and stop the reply with Ctrl+I before its first words: "Stopped. The field held other text: the message is written out at the end of the conversation"; the words typed stay in the field; Alt+2, Control+End: the message under the line that says why (CH-4.6).
5. With a key kept, restart the server with another key and send a message: "Failed: The key was not accepted ..."; Session, Connect to: the key field no longer says a key is kept (CH-2.3).

## 4a. Nothing leaves the window (CH-2.4a, CH-7.5)

1. With a conversation, Session, Connect to, another address (the same server under `http://localhost:9931`), Go: "Start a new conversation?, form" with its text, the list on New conversation. Escape: "Still connected as before", the conversation as it was. Again with Enter: "Connected to ...", the conversation empty but for the connection's line and the caution.
2. Shift+F1: the refusal's sound and "AI help is not offered in axChat: what this window holds stays on this computer". Nothing else opens.
3. F4: the report form's text said as it opens, with "Nothing of the conversation is in this report: axChat adds its commands and the titles of its notices alone." Tab to the check box, check it, Tab: what is sent holds no line of the reply. Escape.
4. Ctrl+N and Enter: "New conversation"; Alt+2: the caution stands in the new conversation.

## 5. Options

1. Options, Speak replies off: a reply arrives silent but for its sound and Done. On again: "Replies spoken".
2. Options, Show the model's thinking, with a model that thinks (Qwen3, DeepSeek R1): the thinking stands under `thinking:` before the reply.
