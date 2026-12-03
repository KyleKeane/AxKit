# axChatLocal user guide

axChatLocal is a conversation with a language model, made for screen reader users: llama.cpp's server running on your own computer, or any server of the OpenAI-compatible chat API on your computer or your local network. axChatLocal reaches nothing beyond them. You type a message, press Enter, and hear the reply a sentence at a time as the model writes it. The window is the one axClaude has, so its keys and its reading are the same.

**What the model writes is the model's.** Every reply stands under the label `ai:`. It is written by a language model, an AI: it can be wrong, and axKit has checked none of it. axChatLocal runs nothing a reply holds: a command or code in a reply is text, and running it, or acting on what a reply says, is your own choice. Check what matters before you rely on it.

## Install

axChatLocal is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry `axKit axChatLocal` and a console command `axChatLocal`. Any axKit window starts one too: Alt+K, Access layers, axChatLocal, or its key, which F1 lists.

axChatLocal needs a chat server to talk to. For a model on your own computer, install llama.cpp (from the ggml-org project; axChatLocal was tested with build b12810) and put one or more model files in the GGUF form into a folder of your own. axChatLocal starts the server itself (see "llama.cpp's server, started by axChatLocal" below); you can also start it yourself, for example `llama-server.exe --host 127.0.0.1 -m <your model file>`, and connect to its address, `http://127.0.0.1:9931` by default (see "Which servers axChatLocal reaches" below).

## Start

The window's title is "axChatLocal". At the start axChatLocal opens the connection you used last, with no form: "Opening" and its name, then "Connected". `axChatLocal "<name>"` (or `AxKit chatlocal "<name>"`) opens the kept connection of that name instead. With no connection kept yet, the connection form opens over the window:

- **Choose the kind of server**: llama.cpp server, or OpenAI-compatible server for any other server of that API on your computer or your local network.
- **Type the server's address**: llama.cpp's address is filled in; the last server that answered is filled in at the next start.
- **Type the server's key**, or leave it empty for a server without one. The field hides what you type. Once the server has accepted a key, axChatLocal keeps it for your Windows account, and the field says so: leave it empty to use it.
- **Go** (Enter): axChatLocal asks the server for its models. With one, it is taken; with several, a list of them stands in the message field's place: choose one with Enter. Then "Connected to llama.cpp server, model ..." and the focus is in the message field.

If the server does not answer, the form comes back titled "Not connected", saying why in the server's own words where it gave some: "The key was not accepted", "No chat API answered at this address", "The server did not answer within 10 seconds". Change what is needed and press Go again. Escape leaves the form; Session, Connect to opens it again.

## Kept connections

Every connection that answered is kept by a name, the kind of server and the address's host at first ("llama.cpp server, 127.0.0.1"), with its address and its model; never its key, which is kept apart for your Windows account.

- **Session, Connect to** lists the kept connections in the message field's place, the one used last selected, and "A new connection: the form" last. Enter opens the one you choose with no form.
- **Session, Connections** lists them with their models. Enter on one opens its form, its name selected: type a new name and press Enter (Save), or press Alt+R, the button "Remove this connection", to remove it. Tab reaches the connection's **system prompt**, empty at first: text sent first with every message on this connection (an instruction such as "Answer in one sentence"), several lines, Ctrl+Enter saves. It is used from your next message. It is kept with the connection in axChatLocal's settings file, encrypted for your Windows account: the file holds no readable text of it, and another account or another computer cannot read it.
- **Session, Choose the model** asks the server for its models again and lists them, the model in use selected. The model you choose is used from your next message; the conversation says so, with the caution about that model's replies, and the connection keeps it for next time.

## llama.cpp's server, started by axChatLocal

axChatLocal can start llama.cpp's server for you, so that it runs only while you need it and only on your computer.

1. **Session, Start the server.** The first time, axChatLocal asks for the program, `llama-server.exe` (the Windows file picker), and for your model folder (the folder picker); Session, Choose the server program and Choose the model folder change them later. Nothing is asked about the program's files, at the first start or after a new build: the program you chose is the one started.
2. "Starting llama.cpp's server", then the list of the models in your folder: choose one with Enter. "Connected to llama.cpp server, model ..." and you can write.

The connection is kept as "llama.cpp server, started by axChatLocal": the next time axChatLocal opens on it with no name given, it asks "Start llama.cpp's server?" first, since starting a program is an act, and on Enter starts the server again with the model you chose last already loaded.

What axChatLocal does to keep the server private: it listens on your computer alone (127.0.0.1); it and the processes it starts for each model answer nothing but their health without a key, which axChatLocal makes new at each start, keeps in its memory alone and hands over in the server's environment, never in a file (a program of your own Windows account could still read it there); web pages in a browser cannot call it; its own web page is off; it never downloads (`--offline`, and no download option); it gets nothing of the environment but a short list of Windows' own settings, so no setting of llama.cpp's, ggml's or Hugging Face's, and no proxy; its search path for libraries is its own folder and Windows' own folders alone, never a folder of your `PATH` (a GPU build's libraries belong in the program's folder); a library it does not find ends it with the words "A library the server program needs was not found", and no window of Windows' own; and it runs in its own program's folder, never in your model folder, so that no library put there is loaded. Before each start axChatLocal asks the program for its options, and if it lacks one of these it does not start it and says which, so that an older build never runs with less protection. Once the server answers, and before its key goes to it, axChatLocal checks two things and stops the server with words if one fails: that its port listens on this computer alone, by Windows' own table (a table Windows does not let it read stops the server too), and that it refuses a request without the key. The server and its model processes end when you close the window, at Session, Stop the server, and if axKit ends by itself. If the server ends by itself, axChatLocal says so.

**What axChatLocal does not do.** axChatLocal does not defend against a program already running on your computer as you: such a program reads what you read, and no check axChatLocal could make with your own rights would stop it. Windows holds that line: its firewall, BitLocker, and the boundary of your account. So axChatLocal does not check the server program's files against a fingerprint and does not watch the server while it runs.

**The firewall rule holds the server.** What keeps the server's program itself from the network is Windows Firewall. **Session, Block the server's traffic** shows the exact command of a rule that blocks every connection of the server program you chose, and of the model processes it starts from the same file, to anything but your computer's loopback (127.0.0.1 and ::1): `New-NetFirewallRule -DisplayName "axKit: axChatLocal's server" -Direction Outbound -Action Block -Program '<the program>' -RemoteAddress ...`. **Copy the command** puts it on the clipboard; open PowerShell as administrator and run it yourself. axChatLocal runs nothing of it. Windows Firewall must be on, and a program at another path (a new build) needs the rule again. The loopback is left out of the block, so that the server still answers axChatLocal and reaches its model processes.

**Session, Safety**, or F7, says on demand, each fact looked up as you ask: whether the server axChatLocal started is running and listens on this computer alone ("is not known" when Windows does not let axChatLocal read where it listens); and whether Windows Firewall has an active rule that blocks the server program's outgoing traffic, "has an active rule ...; it holds while Windows Firewall is on", "has no active rule", or "is not known" when Windows does not let axChatLocal read its rules, with where to add one. Only a rule that blocks all of the program's outgoing traffic counts, as the command above makes it: one for a single protocol, some ports, one network profile or other addresses is "no active rule". axChatLocal reads the rules and changes none.

**Session, Models** lists the models of the server with their states: not loaded, loading, loaded, failed to load. Enter on one offers **Load it** (or **Unload it**) and **Use it in this conversation**. A load says "Loading" at once and "is loaded" when the model is ready, which can take a while for a large model; you can go on meanwhile. axChatLocal writes the server's settings of models itself (`axChatLocal-models.ini` beside its settings); do not edit it by hand. At first one model is loaded at a time: loading another unloads the one before.

## Which servers axChatLocal reaches

axChatLocal reaches your own computer and your local network alone. An address is taken when it is `localhost`, an address of this computer (127.0.0.1, ::1), or an address of a private network: those beginning 10., 172.16. to 172.31., 192.168. or 169.254., the IPv6 addresses beginning fc or fd, and 100.64. to 100.127., which Tailscale gives the computers of your tailnet. A name (one ending in `.local`, a Tailscale name, a computer's name) is taken only when every address Windows finds for it is one of those, looked up again each time axChatLocal connects; an IPv6 address beginning fe80 among them is left out and never connected to, and typed in numbers it is refused, since such an address is not reached reliably. Any other address is refused before anything is sent: "axChatLocal reaches this computer and your local network alone: <host> is not on it."

axChatLocal speaks plain `http://` to this computer alone: `localhost`, 127.0.0.1 and its kin, ::1, and a name only when every address Windows finds for it is one of those. That path never leaves your computer, and it is how the server axChatLocal starts is reached. A server on your network needs `https://`, so that nothing of a conversation crosses the network unencrypted; plain http to it is refused before anything is sent: "axChatLocal speaks plain http to this computer alone: <host> is on your network, so it needs https." For an `https://` address Windows itself checks the server's certificate, and one Windows does not trust fails the connection with Windows' words: axChatLocal asks nothing and keeps no certificate. For that check Windows fetches nothing from an address the certificate names (no missing issuer's certificate, no revocation list), so a server must send its whole chain of certificates; a root certificate this computer does not have yet is not fetched either. (A Tailscale name gets a certificate Windows trusts with `tailscale cert`.) An address is always typed with `http://` or `https://` in front; without one axChatLocal says "Type the address with http:// or https:// in front, such as http://127.0.0.1:9931" and guesses nothing.

## The conversation

- Type a message in the **message field** and press **Enter** (or Ctrl+Enter); Shift+Enter makes a new line. The message is sent with the whole conversation before it, since the servers remember nothing between requests, and the field empties.
- While the model reads your message the working music plays; the reply's sound comes with its first words. The reply arrives into the conversation as it is written, under `ai:`, and is spoken a sentence at a time; **Done** is said when it ends.
- **Ctrl+I** stops the reply at once: what came stays, with the line `stopped` under it, and "Stopped" is said.
- When the end is not the model's own, a line says so: "Cut off at the length limit", "The model refused", or "Failed:" and the server's words. A message that got no reply goes back into the empty field, to send again; when you have typed something else in the field meanwhile, that stays, and the message is written out at the end of the conversation instead. Either is said.
- **F8** says the model, how long the last reply took and its tokens, and the tokens of the conversation.
- **Escape** in the field sends nothing; it says which keys do.
- **Ctrl+N** starts a new conversation with the same server, after a question when the old one is kept nowhere; while conversations are kept (below), at once, since the old one can be opened again. The new conversation starts with the caution about the model's replies, as the first one did.
- When the server says the conversation is **longer than the model takes**, a notice says so with the server's numbers and offers to send it again without the oldest exchanges, saying how many would be left out and how many sent: Enter sends it so; Escape (No) puts your message back in the field. Nothing is left out without your word. What is left out stays in the conversation, its markers ending with "(not sent)", and is not sent again. The connection's system prompt is always sent, and the offer says so. When leaving out every earlier exchange fits but leaves the model little room for its reply, every one is offered and the offer says the reply may be cut off at the length limit. When nothing earlier is left to leave out, or the server's numbers show that even leaving out every earlier exchange would not fit at all, nothing is offered: the failure says your message alone is too long, or the system prompt and the message together, and that Session, Connections changes the system prompt.
- Session, Connect to another server's address while a conversation is going asks the same question first, so that your conversation is never sent to another server without your word: New conversation (Enter) connects there with an empty conversation; No (Escape) leaves the conversation and the connection as they are. The server axChatLocal starts counts as one server, whatever port it gets at each start. A connection that answers while a reply is coming (a Go, or the server starting, that took a while) is not taken and asks nothing: "A reply is still coming: Ctrl+I stops it first; still connected as before". Connect again once the reply has ended.
- **Ctrl+S** (Session, Save conversation as text) saves the conversation as the window shows it.

## Kept conversations

axChatLocal keeps no conversation until you turn on **Options, Keep conversations** (off at first): until then a conversation lives in the window until you close it, and nothing of it is written anywhere.

- While it is on, each conversation is one file in your Documents folder, `axKit\axChatLocal\conversations`, written after each reply. The file is **encrypted for your Windows account**: it holds no readable text, and another account or another computer cannot open it. Its name is the date and time the conversation started and a number, such as `2026-11-30 1612 1.axchatlocal`, never a word of the conversation. Inside the encrypted file are the messages and replies and the names of the connection, the kind of server and the model; never a key or an address.
- **Session, Open a conversation** lists the kept ones, newest first, each by its date and its first words. Enter opens one where it ended, in place of the conversation shown (after a question when that one is kept nowhere), with a line saying which connection it was held on. It goes on with the connection you are using, with no question, and "Opened" names that server's host; opened while not connected, it goes on with the connection you make next. **Delete** removes the one selected after a question that starts on Keep it, since a removal cannot be undone: its file is deleted.
- A kept conversation opened in two axChatLocal windows is simply open in both, and the last one to save it wins: keep one conversation to one window. While a reply is coming, a conversation is not opened (Ctrl+I stops the reply first), and while one is being opened, a message waits in the field, and Ctrl+N and a second opening wait too. When axChatLocal closes, it waits up to two seconds for the last write of the conversation to finish. If its file is removed in another window or outside axChatLocal while it is shown, axChatLocal says so at the next reply and does not write it again.
- **Options, Keep conversations for**: a week, a month, a year, or until removed; a month at first. When axChatLocal starts, the kept conversations not written for longer are removed, and that is said once ("2 kept conversations older than a month were removed"). When axChatLocal could not read its settings file at the start, or some of its settings, nothing is removed then: your own time counts again at the next start that reads the file. A time this version of axChatLocal does not understand (written by hand, or by a newer version) counts as until removed, and is said as a setting not understood; when you change any setting after that, "until removed" is what is written, so nothing is ever removed sooner than you chose.
- Turning Keep conversations off writes nothing more; what is kept stays until you remove it or it is older than that time.

In the conversation (Alt+2, or Tab), the letters are axClaude's: **i** and **o** go to the next message and reply, **c** to the next reply's first line, **h** to the next heading (a reply's headings are headings), **p** to the next paragraph, **e** to the next error, **d** to the next line that ends a reply the model did not end, **s** to the next line of axChatLocal's own; Shift with the letter goes back. **l** says the line number, **m** bookmarks the line, **Enter** quotes the line into the message field, **Escape** goes back to the field. Alt+1 is the message field and Alt+3 the latest reply.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Block the server's traffic; Choose the model; Choose the model folder; Choose the server program; Connect to; Connections; Exit (Alt+F4); Forget the kept key; Models; New conversation (Ctrl+N); Open a conversation; Safety (F7); Save conversation as text (Ctrl+S); Start the server; Stop the server.
- **Actions**: Say the details (F8); Send the message (Ctrl+Enter); Stop the reply (Ctrl+I).
- **Navigation**: Conversation (Alt+2); Find (Ctrl+F); Find next (F3); Find previous (Shift+F3); Latest response (Alt+3); Message field (Alt+1); Next bookmark (K in the conversation); Previous bookmark (Shift+K in the conversation).
- **Context**: Bookmark this line (Ctrl+K, or M in the conversation); Copy the selection (Ctrl+C in the conversation); Quote this line into the message (Enter in the conversation).
- **Options**: Check for updates at start; Edit app keys file; Keep a log of events; Keep conversations; Keep conversations for; Open the sounds folder; Show the model's thinking; Speak replies; Developer (Open settings file); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Delete (Remove the kept conversation: Delete in Open a conversation's list); Enter (Send: Enter in the message field); Tab (Switch between the view and the field); Escape (The guard: Escape sends nothing).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## Settings

Options, Speak replies turns the spoken replies off and on (on at first). Options, Show the model's thinking shows the thinking of a model that gives it apart, under `thinking:` (off at first). Options, Keep conversations and Keep conversations for are above (off, and a month, at first). Options, Text sets the font and its size. axChatLocal's settings file, `%APPDATA%\AxKit\axChatLocal.json`, holds the kept connections (each a name, a kind of server, an address, a model and its system prompt, which is encrypted for your Windows account), the one used last, the server program and the model folder of the server axChatLocal starts, its chat model and how many models it may load at once (`modelsMax`, 1 at first, 16 at most), and these options; never a key and never a word of the conversation. Session, Forget the kept key removes the key kept for the server.

## Privacy

axChatLocal sends nothing before you press Go or open a kept connection, and nothing while the window is idle, except the once-a-second look at a model you asked it to load. It talks only to the address you typed, which must be on your computer or your local network, or to the server it started on your computer: the server's list of models; for each message, the conversation so far; on Session, Models, the list of models, a load and an unload; and of the server it started, its health until it answers and once its list of models without the key, which it must refuse. The page `docs/axChatLocal/data-flow.md` of axKit's repository lists every part of axChatLocal, what each reads and writes and where, and what each may reach. The server is reached directly, never through a proxy, and an address beyond your computer and your local network is refused before anything is sent; what a server on your network does with your words is that server's own. Your key goes only to that server and is kept for your Windows account alone, never in a settings file; a key the server refuses is forgotten. Conversations are kept only while Options, Keep conversations is on, in `Documents\axKit\axChatLocal\conversations`, encrypted for your Windows account, for a month at first (Options, Keep conversations for). A connection's system prompt is kept encrypted for your Windows account too. axChatLocal's log holds numbers only, never a message, a reply, an address or a key.

Nothing of the conversation leaves the window by axKit's own means. AI tools such as Claude Code cannot see an axChatLocal window or run its commands, and none can open axChatLocal, unless you open that window to them yourself: axKit menu, axKit Tools, Open this window to axKit Tools, which asks first and lasts until you choose Close this window to axKit Tools or close the window (every start begins closed, and Read on for all apps leaves it closed); AI help (Shift+F1) is not offered in it and says so; and a report (F4) from it carries its commands and the titles of its notices alone, never a message or a reply, as its form says when it opens. Help, About, Privacy says all of axKit's.

## Updates

Help, Check for updates.

## If something goes wrong

Options, Developer, Copy diagnostics copies what helps a bug report; it holds no address, key, message or reply.

## About

Help, About.

## Disclaimer

axChatLocal comes with no warranty; see the licence in Help, About. The replies are a language model's and can be wrong.
