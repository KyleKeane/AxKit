# axChat NVDA test plan

Run with NVDA before a release, after `scripts to run-individual-apps\run-axChat.ps1` (or `.\run.ps1 -App chat`), with llama.cpp's server running on this computer with a certificate of its own (`llama-server.exe --host 127.0.0.1 -m <a model file> --ssl-key-file <key.pem> --ssl-cert-file <certificate.pem>`; its default port 9931; axChat speaks https alone since batch C5), or the server axChat starts (section 6). Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axChat/SPEC.md` (CH-n.m). The window scripts `tests/scripts/axChat` play the same steps against a stand-in and hold what the window says; this plan is for what only NVDA can tell: what is spoken, in which order, and whether it is cut.

## 1. Start and connect (CH-1, CH-2)

1. Start axChat with no connection kept (a fresh settings file): NVDA reads "axChat window", then the connection form's first field, "Choose the kind of server, list, llama.cpp server", then "Connect, form". Nothing else. (With a connection kept, the start opens it with no form: section 8.)
2. Tab: "Type the server's address, edit, https://127.0.0.1:9931". Tab: the key field, read as protected, its name an instruction.
3. Enter: "Connecting", then the notice "Trust this certificate for 127.0.0.1?, form", its text read whole (why Windows could not verify it, the fingerprint in groups of four, the name, the dates, that the list starts on Do not trust), the focus on its words. Tab: "Do not trust, button"; Tab: "Trust this certificate, button"; Shift+Tab: "Do not trust, button" (the second look at 3923521d, M1). Alt+T: "Trusted for 127.0.0.1: connecting", then "Connected to llama.cpp server, model <the model file's name>"; the focus in "Message, edit". The title reads "<model>, axChat".
4. F1: the command palette; Help, Keyboard shortcuts: the text starts axChat's part with who writes the replies and that they can be wrong.
5. Session, Connect to, End, Enter ("A new connection: the form"), with the server stopped: Go: "Not connected, form. Not connected. The server at 127.0.0.1 could not be reached: ...". Escape: "Still connected as before".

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
2. Type `http://example.com:9931` and Go, then `http://127.0.0.1:9931`: each time "axChat speaks only https, so that nothing of a conversation crosses any network in the clear, this computer's included: ..." said whole, the focus in the address field.
3. Stop the server while a reply arrives: "Failed: The server closed the reply before its end".
4. Send a message, type a few words in the field at once, and stop the reply with Ctrl+I before its first words: "Stopped. The field held other text: the message is written out at the end of the conversation"; the words typed stay in the field; Alt+2, Control+End: the message under the line that says why (CH-4.6).
5. With a key kept, restart the server with another key and send a message: "Failed: The key was not accepted ..."; Session, Connect to: the key field no longer says a key is kept (CH-2.3).

## 4b. Certificates (CH-7.2, batch C5; window scripts 01 and 12)

1. At the trust question of section 1, Enter on Do not trust: "Not connected, form. Not connected. The certificate of 127.0.0.1 was not trusted, so axChat did not connect to it. ..." said whole.
2. Restart the server with another certificate; send a message: "Failed: The server at 127.0.0.1 could not be reached: its certificate is not trusted, so the connection was stopped before the request went out", no question. Session, Connect to, Enter: "Not connected", with both fingerprints in groups, read whole and not cut.
3. Session, Connections, Enter on the connection: its text names the trusted fingerprint; Alt+T: "The trusted certificate of ... is forgotten: the next connection asks again". Connect: the question again.
3a. After Do not trust in step 1, stop the server and connect again: "The server at 127.0.0.1 could not be reached: ..." with the socket's words, not the certificate's (M2).
4. Session, Block the server's traffic: the notice read whole, the command last; Enter (Copy the command): "Copied: run it in PowerShell opened as administrator"; the notice stays; Escape closes it. Paste the clipboard into axDown: the command, the program's path in single quotes.

## 4a. Nothing leaves the window (CH-2.4a, CH-7.5)

1. With a conversation, Session, Connect to, another address (the same server under `https://localhost:9931`), Go: "Start a new conversation?, form" with its text, the list on New conversation. Escape: "Still connected as before", the conversation as it was. Again with Enter: "Connected to ...", the conversation empty but for the connection's line and the caution.
2. Shift+F1: the refusal's sound and "AI help is not offered in axChat: what this window holds stays on this computer". Nothing else opens.
3. F4: the report form's text said as it opens, with "Nothing of the conversation is in this report: axChat adds its commands and the titles of its notices alone." Tab to the check box, check it, Tab: what is sent holds no line of the reply. Escape.
4. Ctrl+N and Enter: "New conversation"; Alt+2: the caution stands in the new conversation.
5. No connection while a reply is coming (the second look at C4c, M1; window script 03 plays it with a model list answered five seconds late): Session, Connect to, the form, an address whose server answers slowly, Go ("Connecting"); at once a message, Enter, the reply heard. When the model list answers: the refusal's sound and "A reply is still coming: Ctrl+I stops it first; still connected as before", no question; the reply goes on. Ctrl+I: "Stopped".

## 5. Options

1. Options, Speak replies off: a reply arrives silent but for its sound and Done. On again: "Replies spoken".
2. Options, Show the model's thinking, with a model that thinks (Qwen3, DeepSeek R1): the thinking stands under `thinking:` before the reply.

## 6. The server axChat starts (CH-10.1, CH-10.2, CH-10.5)

1. With no server program chosen, Session, Start the server: the Windows file picker titled "Choose llama.cpp's server, llama-server.exe", then the folder picker; choose llama-server.exe of b12810 and a folder with one or more GGUF files. "The server program is llama-server.exe, approved; its SHA-256 begins ...", then "Starting llama.cpp's server", then the list "Choose the model" (or, with one model, "Connected" at once): Enter. "Connected to llama.cpp server, model ...", the focus in the message field; Alt+2: the line "The server program llama-server.exe is approved: SHA-256 ..." with the hash in full. Send a message: the reply as in section 2.
2. Task Manager or `Get-Process llama-server`: the server runs; `netstat -ano` shows it and its model process listening on 127.0.0.1 alone; its command line holds no key and no `--api-key-file`. A request to the model process's port without the key (`curl -k https://127.0.0.1:<its port>/v1/models`, or `http://` where the router starts its model processes without the certificate) is refused, 401. The folder `%LOCALAPPDATA%\AxKit\axChat-server-start` holds no folder once the server answered.
3. Session, Stop the server: "llama.cpp's server is stopped"; the status bar says Not connected; no llama-server process is left.
4. Session, Start the server again: no picker; "Connected ..." with the model chosen before, no list. End the server's process from Task Manager: "llama.cpp's server ended by itself, code ...".
5. Close axChat while the server runs: no llama-server process is left. Start axChat: the question "Start llama.cpp's server?", read with its text, on "Start it"; Enter: "Opening llama.cpp server, started by axChat", the server started again and connected. Again, and No: the connection form.
6. Choose a program that is not llama-server (any other .exe): Start the server says in a notice "Not started" why (its help lacks the options).

## 7. Models (CH-10.3)

1. Connected to the server axChat started, Session, Models: the list "Models on the server", each row "name, state", the model of the conversation selected. Arrow keys say each row and nothing more.
2. Enter on a model not loaded: "What to do with ...", "Load it" first. Enter: "Loading ..." at once, then "... is loaded" when it is ready; meanwhile the field takes a message.
3. Session, Models, Enter on the loaded model: "Unload it". Enter: "... is unloaded".
4. Put a file that is no model into the folder under a name ending .gguf, start the server again and load it: "... could not be loaded: the server's process for it ended with an error"; Session, Models says "failed to load" for it.
5. Connected to a server started with `-m <file>` by hand, Session, Models: "Failed: This server has no model management ...".

## 8. Kept connections (CH-1.3, CH-2.4)

1. After a connection, close and start axChat: "Opening <name>", "Connected ...", no form.
2. Session, Connect to: the list "Connect to", the connection used last selected, "A new connection: the form" last. Enter on the last: the connection form.
3. Session, Connections, Enter on one: the form "Connection" with its text said; change the name, Enter: "Renamed ...". Again with another connection's name: the refusal said, the focus in the name field.
4. Run `axChat "<a kept name>"` from a console: that connection opens with no form. `axChat "no such name"`: the form titled "Not connected", "No connection is kept by the name no such name".
5. Session, Connections, a connection's form: the name read selected; Tab: "Type the system prompt, sent first with every message on this connection; empty sends none", a field of several lines; Tab: "Remove this connection, button, Alt+R"; Space (or Alt+R from the name): "Removed ...", the form closed.
6. The connection in use, its form: its text says the system prompt is kept "encrypted for your Windows account"; type a system prompt ("Answer in one sentence, in French."), Ctrl+Enter: "System prompt saved, sent from the next message". Send a message: the reply follows it. The form again: the prompt read in its field. `%APPDATA%\AxKit\axChat.json` opened in axJSON holds `sealedSystemPrompt`, letters and digits, and no word of the prompt.

## 9. Choose the model (CH-2.5)

1. Connected to a server of several models, Session, Choose the model: the list with the model in use selected; Escape: "The model stays ...".
2. Choose another: "The model is now ..., from the next message"; the title and F8 say it; Alt+2: the line and the caution for that model in the conversation. Send a message: the reply is that model's (F8 after it).
3. Close and start axChat: connected to the model chosen, no list.

## 10. The approved program and the watchdog (CH-10.6)

1. While the server axChat started runs, F7 (Session, Safety): "The watchdog is watching llama.cpp's server: ... checks, the last ... seconds ago, ... processes; at its checks, every 2 seconds, it saw no listener but 127.0.0.1 or ::1 and no connection outside this computer. A connection that opens and closes between two checks, ... is not seen, and code already running inside the server can hide from any check: the firewall rule or a sandbox, your decision, covers those", then "The approved server program is llama-server.exe with 29 libraries, their fingerprint begins ...". Nothing is said between two presses while the server runs quietly. With no server: "The watchdog is off: no server started by axChat is running" and the approved program.
2. Copy another build of llama.cpp over the chosen folder (or copy any file named `ggml-cpu-test.dll` into it), Session, Start the server: the notice "The server program has changed", read with what changed by name ("ggml-cpu-test.dll added"), both fingerprints in short and the new one in full, on "Approve and start"; Down arrow past the question reads the files, one a line with its SHA-256; Enter starts it; again with No: "Not started: the server program is not approved". Remove the file afterwards (and approve again).
3. The window script 09 trips the watchdog with the stand-in; by hand, with the real server: start it, then from a console start a program that connects to the model process's port and holds the connection (for example `powershell -c "$c = New-Object Net.Sockets.TcpClient('127.0.0.1', <port>); Start-Sleep 10"`): within two seconds "llama.cpp's server was stopped: a program outside axChat, process ..., connected to one of its model processes, ...", the line in the conversation, the status Not connected, no llama-server process left, and F7 says what stopped it ("At ... the watchdog stopped llama.cpp's server: ...").
4. The start is the approved file (C3b, C3c): while axChat holds the approved llama-server.exe and its libraries (the server running), try to rename it, or `llama.dll`, in File Explorer or a console: Windows refuses (the file is in use). After Session, Stop the server the rename works. The refusal "Not started: The program Windows started was not the file you approved, so it was ended before it ran" is held by `ApprovedStartTests` (a junction turned to another folder); by ear, check only that the notice reads whole when it comes.

## 11. Kept conversations (CH-5.3)

1. With Options, Keep conversations off (as at first), Session, Open a conversation: "No conversation is kept: Options, Keep conversations turns the keeping on". After a reply, `Documents\axKit\axChat\conversations` holds nothing.
2. Options, Keep conversations: "Conversations kept, encrypted for your Windows account, for a month: Session, Open a conversation brings one back". Send a message: after Done, the folder holds one file named like `2026-11-30 1612 1.axchat`; opened in axDown or Notepad it is one line of letters and digits, no word of the conversation.
3. Ctrl+N: "New conversation; the one before is kept", no question. Session, Open a conversation: the list "Open a conversation, Delete removes one", each row "30 November 2026, 16:12: " and the first words; arrows say each row and nothing more. Enter: "Opened the conversation of ..., 1 exchange; it goes on with 127.0.0.1:..., model ...", the focus in the field; Alt+2: the line naming it and the kept connection it was held with, the caution, the exchange, the line of the connection in use. Send a message: the reply comes, and the folder still holds one file.
4. The list again, Delete: the notice "Remove this kept conversation?" read with its text, on "Keep it"; Enter: "Kept; nothing removed", the focus back on the row. Delete, then Alt+R: "Removed; the conversation shown is no longer kept", and "no kept conversation is left" when it was the last; the file is gone.
5. Options, Keep conversations for: the list "Keep conversations for", "A month" selected; choose "A week": "Kept conversations are kept for a week: older ones are removed when axChat starts". With a kept file last written more than a week ago (change its date with `(Get-Item <file>).LastWriteTime = (Get-Date).AddDays(-8)`), start axChat: "1 kept conversation older than a week was removed", once, and the line in the conversation.
6. Options, Keep conversations off: "Conversations not kept from now on; those kept stay until you remove them or they are older than a week"; a reply writes nothing.
7. Another server (CH-2.4a, the second look at C4): Ctrl+N, Session, Connect to another address, then Session, Open a conversation, Enter on the one kept: the notice "This conversation was held with another server: send it to <host>?" read with its text ("Opened the conversation of ...", then whom it was held with), on "Keep it here unsent"; Enter: "Kept here and not sent to <host>". Type a message, Enter: the same question, the message still in the field; Alt+S: the message sent, the reply heard, and Alt+2 shows "It goes on with ..., at your word" and the caution. Opened while not connected: "... Session, Connect to connects, and asks before it is sent to another server"; the first connection to another server asks the question after "Connected to ...".
8. One window per kept file (M1): with a kept conversation shown in one axChat window, open a second axChat window (Window menu), Session, Open a conversation, Enter on the same one: "This conversation is open in another axChat window: ..."; Delete there, Alt+R: "The kept conversation could not be removed: it is open in another axChat window". Remove the file in File Explorer while the first window shows it, then send a message there: after Done, "The conversation is no longer kept, since its file is gone: ...", and the file is not made again.
9. A reply and an opening (the second look at C4b, M-a): while a long reply is coming, Session, Open a conversation: "A reply is still coming: Ctrl+I stops it first" (script 03 plays this). Close axChat right after a reply's Done with keeping on: the window goes within two seconds, and the file opened again holds the last exchange.

## 12. The context's shortening (CH-5.2)

1. With a model whose context is small, hold a conversation until the server refuses it: the notice "Too long for the model: send it without the oldest exchange?" (or "the 3 oldest exchanges"), its text with the server's numbers and how many exchanges would be sent, on "Send without ...". The window script 11 plays this from the recording; by ear, check that the title and the text read whole.
2. Enter: the message sent again, the reply heard; Alt+2: the exchange left out's markers end with "(not sent)" (i reads "# Input 1 (not sent)"), the line "Exchange 1 is left out of what is sent from now on ...", the Failed line of the refused request.
3. Again, Escape: "Not sent. The message is back in the field", the message in the field.
4. A new conversation with one message too long alone: "Failed: ... The message alone is longer than the model takes: nothing earlier is left to leave out. The message is back in the field".
5. With a system prompt on the connection (the second look at C4, M3): the offer's text says "..., after the connection's system prompt, which is always sent"; a system prompt too long by itself: no offer, "Failed: ... The system prompt and the message are longer than the model takes: ... The system prompt is always sent: Session, Connections changes it".
6. Little room (the second look at C4b, M-b): a message that fits the model's context only without every earlier exchange, and then with less than a quarter left for the reply: the offer leaves out every exchange and its text ends "... Even so, the model will have little room to reply: its reply may be cut off at the length limit. What is left out ...".
