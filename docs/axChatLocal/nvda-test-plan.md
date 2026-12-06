# axChatLocal NVDA test plan

Run with NVDA before a release, after `scripts to run-individual-apps\run-axChatLocal.ps1` (or `.\run.ps1 -App chatlocal`), with llama.cpp's server running on this computer (`llama-server.exe --host 127.0.0.1 -m <a model file>`; its default port 9931), or the server axChatLocal starts (section 6). Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axChatLocal/SPEC.md` (CH-n.m). The window scripts `tests/scripts/axChatLocal` play the same steps against a stand-in and hold what the window says; this plan is for what only NVDA can tell: what is spoken, in which order, and whether it is cut.

## 1. Start and connect (CH-1, CH-2)

1. Start axChatLocal with nothing saved (a fresh settings file): NVDA reads "axChatLocal window", then the list "Choose the kind of connection" on "llama.cpp on this computer, started by axChatLocal", then "A new connection, form". Tab: "OK, button"; Tab: "Cancel, button"; Shift+Tab twice: the list again. (With a connection used last, the start opens it with no page: section 8.)
2. Down: "A server that is already running"; Enter: the page "Connect to a running server, form", on "Type a title for this connection, edit, selected, A running server". Tab: "Choose which server it is, list, llama.cpp server"; Tab: "Type the server's address, edit, http://127.0.0.1:9931"; Tab: the key field, read as protected, its one name an instruction; Tab: the system prompt, several lines, holding "You are a helpful assistant. Answer in plain text, briefly and exactly."; Tab: "Connect, button" (Fill from a saved connection, greyed out with nothing saved, is passed). Alt+L does nothing. The read in full key reads the page's text.
3. Enter: "Connecting", then "Connected to llama.cpp server, model <the model file's name>"; the focus in "Message, edit". The title reads "<model>, axChatLocal". Nothing is asked about a certificate.
4. F1: the command palette; Help, Keyboard shortcuts: the text starts axChatLocal's part with who writes the replies and that they can be wrong. In the palette, type the connection's title: "Session, Saved connections, 1. A running server" is an entry; Enter connects to it.
5. Session, Saved connections: "1. A running server", the number its letter. With the server stopped, Enter on it: "Opening A running server", then "Not connected, form. Not connected. The server at 127.0.0.1 could not be reached: ... Change what is needed and press Connect again." The page has no title field. Escape: "Not connected: Session, Saved connections or A new connection connects" (or "Still connected as before").
6. Session, A new connection, a kind, Escape: the kinds again; Escape: out. Session, Change a saved connection, Enter: "The connection A running server, form"; Escape: the list again; Escape: out. Nothing is saved on the way.

## 2. A reply heard (CH-4.1 to CH-4.4, CH-6)

1. Type "Name three colours of the rainbow." and Enter: the sent sound, the working music, then the reply's sound as the music stops, the sentence spoken, then "Done". The caret stays in the field.
2. A long reply (ask for a list of ten facts): each sentence spoken as it ends, none cut by the next, nothing spoken twice, Done after the last.
3. Alt+2: the conversation; Up reads "ai: ..." for the reply's first line; c and Shift+C go between replies, a and Shift+A the same; h to a heading of a reply.
4. While a long reply arrives, read the conversation with the arrows: the caret stays where you read, and the first arrow ends the reading of the reply (CH-4.4): nothing more of it is spoken over your reading, and at its end "Done" alone, with the done sound.
5. A long reply again; after its first sentence press Ctrl alone: NVDA stops, and no further sentence of the reply starts; "Done" at its end, no words before it (window script 13). The next message's reply is spoken from its first sentence.
6. F8: the model, the time and the tokens.
7. Messages while a reply is coming (CH-4.1a; window script 14): ask for a long text; while it arrives type a message and Enter: the sent sound, "Queued", the field empty; F9 says "Replying | 1 message waiting". A second message: "Queued", "2 messages waiting". At the reply's end: "Done. Message taken" in one piece, never cut, then the reply's sound and the second reply spoken; at its end "Done. Message taken" again and the third. Alt+2: the messages in the order you wrote them, each with its reply.
8. While a long reply arrives with one message waiting, Ctrl+I: "Stopped. Message taken", then the waiting message's reply. Ctrl+N while one waits: the refusal's sound and "A reply is still coming: Ctrl+I stops it first"; the message still goes after the reply.

## 3. Stop (CH-4.5)

1. Ask for a long text; after its first sentence press Ctrl+I: "Stopped" at once, nothing more of the reply. The conversation ends with the line "stopped".
2. Ctrl+I with no reply running: the refusal's sound and "No reply to stop".
3. Escape in the field: "Enter sends the message; Ctrl+I stops a reply".

## 4. Failures (CH-2.3, CH-4.6, CH-7.2)

1. Start the server with `--api-key <a test key>`; connect without the key: "The key was not accepted. The server said: Invalid API Key", on the page "Not connected". Type the key, Connect: connected. Close and start axChatLocal: connected with the kept key, no page.
2. An address beyond the local network (CH-7.2; window script 04): on that page type `https://93.184.216.34:9931` and Connect: "axChatLocal reaches this computer and your local network alone: 93.184.216.34 is not on it" said whole, the focus in the address field. Type `http://192.168.1.20:9931` and Connect: "axChatLocal speaks plain http to this computer alone: 192.168.1.20 is on your network, so it needs https" said whole, the focus in the address field. Type `http://example.com` and Connect: "Connecting", then the page again with "Not connected. axChatLocal reaches this computer and your local network alone: example.com is not on it. ..." (the name was looked up; nothing was sent to it).
3. Stop the server while a reply arrives: the notice sound and "Failed: The server closed the reply before its end" (CH-4.6). With a message waiting then: "... Message taken", and the next failure, or with the server axChatLocal started stopped, "Messages not sent are back in the field", the messages one under the other in the field.
4. Send a message, type a few words in the field at once, and stop the reply with Ctrl+I before its first words: "Stopped. The field held other text: the message is written out at the end of the conversation"; the words typed stay in the field; Alt+2, Control+End: the message under the line that says why (CH-4.6).
5. With a key kept, restart the server with another key and send a message: "Failed: The key was not accepted ..."; Session, Saved connections, the connection: "The key was not accepted", the kept key forgotten (CH-2.3).

## 4b. An https server (CH-7.2)

1. With a server on this computer or the local network that speaks https with a certificate Windows does not accept (one it made itself), connect to its `https://` address: "Not connected. The server at <host> could not be reached: ..." with Windows' words about the certificate; nothing is asked. (With a certificate Windows accepts, it connects without a word.)
2. With a server on another computer of the network, its name typed with `http://`: "Connecting", then "Not connected. axChatLocal speaks plain http to this computer alone: <name> is on your network, so it needs https. ..."; the same name typed without `http://` or `https://` in front: "Type the address with http:// or https:// in front, such as http://127.0.0.1:9931", the focus in the address.

## 4a. Nothing leaves the window (CH-2.4a, CH-7.5)

1. With a conversation, Session, Saved connections, a connection of another address (the same server under `http://localhost:9931`): "Start a new conversation?, form" with its text, the list on New conversation. Escape: "Still connected as before", the conversation as it was. Again with Enter: "Connected to ...", the conversation empty but for the connection's line and the caution.
2. Shift+F1: the refusal's sound and "AI help is not offered in axChatLocal: what this window holds stays on this computer". Nothing else opens.
3. F4: the report form's text said as it opens, with "Nothing of the conversation is in this report: axChatLocal adds its commands and the titles of its notices alone." Tab to the check box, check it, Tab: what is sent holds no line of the reply. Escape.
4. Ctrl+N and Enter: "New conversation"; Alt+2: the caution stands in the new conversation.
5. No connection while a reply is coming (window script 03 plays it with a model list answered five seconds late): Session, Saved connections, a connection whose server answers slowly ("Connecting"); at once a message, Enter, the reply heard. When the model list answers: the refusal's sound and "A reply is still coming: Ctrl+I stops it first; still connected as before", no question; the reply goes on. Ctrl+I: "Stopped".

## 5. Options

1. Options, Speak replies off: a reply arrives silent but for its sound and Done. On again: "Replies spoken".
2. Options, Show the model's thinking, with a model that thinks (Qwen3, DeepSeek R1): the thinking stands under `thinking:` before the reply.

## 6. The server axChatLocal starts (CH-10.1, CH-10.2, CH-10.5)

1. With nothing saved, start axChatLocal; Enter on "llama.cpp on this computer, started by axChatLocal": the page "Start llama.cpp's server, form", on its title. Tab: the program's field; Tab: "Choose the server program, button"; Space: the Windows file picker titled "Choose llama.cpp's server, llama-server.exe"; choose llama-server.exe of b12810: "Chosen: llama-server.exe", the path in the field. The same with Choose the model folder (Alt+F) and a folder with one or more GGUF files. Enter in a field of one line: "Starting llama.cpp's server", then the list "Choose the model" (or, with one model, "Connected" at once): Enter. "Connected to llama.cpp server, model ...", the focus in the message field. Nothing is asked about the program's files. Send a message: the reply as in section 2.
2. Task Manager or `Get-Process llama-server`: the server runs; `netstat -ano` shows it and its model process listening on 127.0.0.1 alone; its command line holds no key and no `--api-key-file`. A request to the model process's port without the key (`curl http://127.0.0.1:<its port>/v1/models`) is refused, 401.
3. Session, Stop the server: "llama.cpp's server is stopped"; the status bar says Not connected; no llama-server process is left.
4. Session, Start the server again: no picker; "Connected ..." with the model chosen before, no list. End the server's process from Task Manager: "llama.cpp's server ended by itself, code ...".
5. Close axChatLocal while the server runs: no llama-server process is left. Start axChatLocal: the question "Start llama.cpp's server?", read with its text, on "Start it"; Enter: "Opening llama.cpp on this computer", the server started again and connected. Again, and No: the kinds of a new connection.
6. Session, Change a saved connection, the llama.cpp connection: "The connection llama.cpp on this computer, form", no title field; set its program to one that is not llama-server (any other .exe), Enter: "Saved llama.cpp on this computer", the page closed, nothing started. Session, Saved connections, that connection: the page "Not started" with why (its help lacks the options). Escape: "Not connected: Session, Saved connections or A new connection connects".
7. A second llama.cpp connection (window script 12): Session, A new connection, Enter on llama.cpp: "Fill from a saved connection" is enabled; Alt+L: the list of the llama.cpp connections; Enter: "Filled from ...", the page again, its title kept. Enter: the server starts as in step 1. With the title of a saved one typed: "A connection named ... is saved already. Replace it?" read with its text, on "Replace it"; Escape: the page again with everything typed.
8. The page's Install llama.cpp now and context size (CH-10.1a, CH-10.4; window script 12): on a new llama.cpp page, Tab from "Choose the server program, button": "Install llama.cpp now, button"; Tab past the model folder's button: "Type the context size in tokens, the most text the model keeps in mind at once; 8192 when empty", holding 8192. Type `8k`, Enter: "Type the context size as a number from 1024 to 262144, or leave it empty for 8192", the focus in that field. With llama.cpp installed by winget, Alt+I: "llama.cpp is already on this computer. The server program's field holds its path.", the focus where it was (Alt+I presses the button without moving it), the path in the field. Without it (a computer where installing is wanted): Alt+I, "Before axChatLocal installs llama.cpp" with Install, then the progress notice "Installing llama.cpp", then "llama.cpp is installed", the page back on the button, "The server program's field holds the path of llama.cpp's server."; Not now instead brings the page back as typed.

## 7. Models (CH-10.3)

1. Connected to the server axChatLocal started, Session, Models: the list "Models on the server", each row "name, state", the model of the conversation selected. Arrow keys say each row and nothing more.
2. Enter on a model not loaded: "What to do with ...", "Load it" first. Enter: "Loading ..." at once, then "... is loaded" when it is ready; meanwhile the field takes a message.
3. Session, Models, Enter on the loaded model: "Unload it". Enter: "... is unloaded".
4. Put a file that is no model into the folder under a name ending .gguf, start the server again and load it: "... could not be loaded: the server's process for it ended with an error"; Session, Models says "failed to load" for it.
5. Connected to a server started with `-m <file>` by hand, Session, Models: "Failed: This server has no model management ...".

## 8. Saved connections (CH-1.3, CH-2.1, CH-2.4)

1. After a connection, close and start axChatLocal: "Opening <title>", "Connected ...", no page.
2. Session, Saved connections: one item per saved connection, "1. <title>", the number its letter; Enter on one: "Opening <title>", "Connected ...". With none saved: "No saved connections".
3. Session, Change a saved connection: the list "Change a saved connection", the one used last selected; arrows say each title and nothing more. Enter: "The connection <title>, form", its title in the heading and the text, never a field; a running server's page has no key field. Tab through: the kind of server, the address, "Type the system prompt, sent first with every message on this connection; empty sends none", a field of several lines, "Restore the saved values, button", "Delete this connection, button", "Save, button", "Cancel, button".
4. Change the address, Alt+R: "The saved values are back", the address as saved. In the system prompt, Ctrl+A and type "Answer in one sentence, in French.", Ctrl+Enter: "Saved <title>; its system prompt goes from the next message", the page closed, nothing connected. Send a message: the reply follows it. The page again: the prompt read in its field. `%APPDATA%\AxKit\axChatLocal.json` opened in axJSON holds `sealedSystemPrompt`, letters and digits, and no word of the prompt.
5. The page again, Alt+D: "Removed <title>", the page closed; Session, Saved connections no longer lists it. With a key kept for its address and no other connection at that address: "Removed <title>, its key forgotten". Escape on a saved connection's page brings the list back on the connection left, not the one used last.
6. A saved connection whose server needs a key, none kept, chosen from Session, Saved connections: the page "Not connected" with the reason; Tab twice reaches the key field, by its one name; a key typed and Enter connects, and the next choice from the menu connects with no page.
7. Run `axChatLocal "<a saved title>"` from a console: that connection opens with no page. `axChatLocal "no such name"`: the list "No connection is titled no such name. Choose the kind of connection".

## 9. Choose the model (CH-2.5)

1. Connected to a server of several models, Session, Choose the model: the list with the model in use selected; Escape: "The model stays ...".
2. Choose another: "The model is now ..., from the next message"; the title and F8 say it; Alt+2: the line and the caution for that model in the conversation. Send a message: the reply is that model's (F8 after it).
3. Close and start axChatLocal: connected to the model chosen, no list.

## 10. Safety and the firewall rule (CH-10.6; window script 05)

1. While the server axChatLocal started runs, F7 (Session, Safety): "llama.cpp's server is running and listens on this computer alone, 127.0.0.1. Windows Firewall has no active rule that blocks outgoing traffic of llama-server.exe: Session, Block the server's traffic shows how to add one", said whole, once. Nothing is said by itself while the server runs. With no server: "No server started by axChatLocal is running", then the rule's sentence. With no program chosen: "... No server program is chosen yet, so there is no Windows Firewall rule to look for".
2. Session, Block the server's traffic: the notice read whole, the command last; Enter (Copy the command): "Copied: run it in PowerShell opened as administrator"; the notice stays; Escape closes it. Paste the clipboard into axDown: the command, the program's path in single quotes.
3. By the maintainer, as administrator: run the command, then F7: "... Windows Firewall has an active rule that blocks outgoing traffic of llama-server.exe; it holds while Windows Firewall is on". Start the server and send a message: the reply comes (the rule leaves the loopback out). Remove the rule again (`Remove-NetFirewallRule -DisplayName "axKit: axChatLocal's server"`), F7: "has no active rule".

## 11. Kept conversations (CH-5.3)

1. With Options, Keep conversations off (as at first), Session, Open a conversation: "No conversation is kept: Options, Keep conversations turns the keeping on". After a reply, `Documents\axKit\axChatLocal\conversations` holds nothing.
2. Options, Keep conversations: "Conversations kept, encrypted for your Windows account, for a month: Session, Open a conversation brings one back". Send a message: after Done, the folder holds one file named like `2026-11-30 1612 1.axchatlocal`; opened in axDown or Notepad it is one line of letters and digits, no word of the conversation.
3. Ctrl+N: "New conversation; the one before is kept", no question. Session, Open a conversation: the list "Open a conversation, Delete removes one", each row "30 November 2026, 16:12: " and the first words; arrows say each row and nothing more. Enter: "Opened the conversation of ..., 1 exchange; it goes on with 127.0.0.1:..., model ...", the focus in the field; Alt+2: the line naming it and the connection it was held on ("The conversation of ..., held on llama.cpp server, 127.0.0.1, model ..."), the caution, the exchange, the line of the connection in use ("It goes on with ..."). Send a message: the reply comes, and the folder still holds one file.
4. The list again, Delete: the notice "Remove this kept conversation?" read with its text, on "Keep it"; Enter: "Kept; nothing removed", the focus back on the row. Delete, then Alt+R: "Removed; the conversation shown is no longer kept", and "no kept conversation is left" when it was the last; the file is gone.
5. Options, Keep conversations for: the list "Keep conversations for", "A month" selected; choose "A week": "Kept conversations are kept for a week: older ones are removed when axChatLocal starts". With a kept file last written more than a week ago (change its date with `(Get-Item <file>).LastWriteTime = (Get-Date).AddDays(-8)`), start axChatLocal: "1 kept conversation older than a week was removed", once, and the line in the conversation.
6. Options, Keep conversations off: "Conversations not kept from now on; those kept stay until you remove them or they are older than a week"; a reply writes nothing.
7. Another connection (CH-2.4a, CH-5.3; window script 10): Ctrl+N, Session, Saved connections, a connection of another address, then Session, Open a conversation, Enter on the one kept: "Opened the conversation of ..., N exchanges; it goes on with <host>, model ...", with no question. Send a message: the reply is heard. Opened while not connected: "...; Session, Saved connections connects"; the next connection takes it without a question.
8. Two windows (CH-5.3): with a kept conversation shown in one axChatLocal window, open a second axChatLocal window (Window menu), Session, Open a conversation, Enter on the same one: it opens there too. Delete it in the second window (Delete, Alt+R), then send a message in the first: after Done, "The conversation is no longer kept, since its file is gone: ...", and the file is not made again.
9. A reply and an opening: while a long reply is coming, Session, Open a conversation: "A reply is still coming: Ctrl+I stops it first" (script 03 plays this). Close axChatLocal right after a reply's Done with keeping on: the window goes within two seconds, and the file opened again holds the last exchange.

## 12. The context's shortening (CH-5.2)

1. With a model whose context is small, hold a conversation until the server refuses it: the notice "Too long for the model: send it without the oldest exchange?" (or "the 3 oldest exchanges"), its text with the server's numbers and how many exchanges would be sent, on "Send without ...". The window script 11 plays this from the recording; by ear, check that the title and the text read whole.
2. Enter: the message sent again, the reply heard; Alt+2: the exchange left out's markers end with "(not sent)" (i reads "# Input 1 (not sent)"), the line "Exchange 1 is left out of what is sent from now on ...", the Failed line of the refused request.
3. Again, Escape: "Not sent. The message is back in the field", the message in the field.
4. A new conversation with one message too long alone: "Failed: ... The message alone is longer than the model takes: nothing earlier is left to leave out. The message is back in the field".
5. With a system prompt on the connection: the offer's text says "..., after the connection's system prompt, which is always sent"; a system prompt too long by itself: no offer, "Failed: ... The system prompt and the message are longer than the model takes: ... The system prompt is always sent: Session, Change a saved connection changes it".
6. Little room: a message that fits the model's context only without every earlier exchange, and then with less than a quarter left for the reply: the offer leaves out every exchange and its text ends "... Even so, the model will have little room to reply: its reply may be cut off at the length limit. What is left out ...".
