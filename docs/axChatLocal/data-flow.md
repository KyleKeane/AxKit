# Where axChatLocal's data flows

Written by `tools/data-flow.ps1` from `docs/axChatLocal/data-flow.json`; never edit it by hand. The design is
`local-system.md` section 3. `tests/AxChatLocal.Tests/DataFlowTests` holds the code to the file: a network request, a
program started or a file written by axChatLocal that the file does not declare fails the test. The chain as built
today; the collections, the intake check and the custody record join with their build.

## The components

| Component | Reads | Writes | May reach | Never |
| --- | --- | --- | --- | --- |
| Your message and the conversation | what you type in the message field; the replies, as they come | a saved conversation; the kept conversations | Chat servers | kept on disk unless you save it as text (Ctrl+S) or turn on Options, Conversations, Keep conversations (off at first, CH-5.3); while that is off, nothing of a conversation is written anywhere; kept on disk in plain text by axChatLocal: a kept conversation is encrypted for your Windows account (D1); a report (F4), Copy diagnostics, the log or AI help; axKit Tools but while you have opened this window to them (CH-7.5) |
| axChatLocal's window (src/AxChatLocal) | your keys and commands; the settings; the replies as axChatLocal's own events (ChatEvent); Windows' table of listening ports and its firewall rules in the registry, for Session, Safety; the rules also at each start of the server, after Install llama.cpp now and before and after Add the rule now; the kept conversations, decrypted for Session, Open a conversation's list and for the one you open | the settings; the models' preset; a saved conversation; the kept conversations; the log; the log of events | Chat servers; llama-server; the bundle's installer of llama.cpp (winget's ggml.llamacpp, Installers in docs/axKit/outside-calls.md), run by the shared window code only at your Install llama.cpp now, after reading winget's own folder of packages on this computer; Hugging Face, through AxChatLocal.Core's download of the model, only at your Download the model and your yes to its question; Windows Firewall, through AxChatLocal.Core's FirewallRule: Windows PowerShell with administrator rights for the one command of the rule, only at your Add the rule now (Session, Block the server's traffic, or the question after Install llama.cpp now), Windows asking you first as its settings have it, for llama-server.exe there on a drive alone, never in a test run | records an announcement for a report, serves a pipe to axKit Tools but while you have opened its window to them, in it, until it closes, or answers AI help (a sensitive app, Dispatch.App.Holds, CH-7.5); writes a message, a reply, an address or a key into the log or the diagnostics (CH-7.4); writes a word of what it says into the log of events, which the bundle's shared code keeps for every window only when you turn it on (Options, Keep a log of events), with the time and the kind of each event alone; adds a firewall rule unasked or at installation, or removes or changes one: it adds the one rule it offers only at your Add the rule now, with administrator rights Windows asks you for as its settings have it; adds the rule for a program that is not llama-server.exe there on a drive, or in any window of a test run; writes the server program's path into the log when it adds the rule |
| AxChatLocal.Core's requests (ChatRun, RouterRun) | the conversation; the key of the connection | the connections' keys | Chat servers | follows a redirect; uses a proxy; connects to an address that is not this computer or the local network: each connection is made only to a host whose every address is local at that moment (CH-7.2); sends plain http to anything but this computer's loopback: a server on the network is reached over https alone; takes an https certificate Windows does not verify; asks the router for POST /models or DELETE /models (CH-10.3); logs |
| AxChatLocal.Core's download of the model (ModelDownload) | the pin written into axKit: the model's file of one commit of its maker's repository on Hugging Face, its length and its SHA-256; the model folder of the page, or none | the downloaded model | Hugging Face | starts by itself or through axKit Tools: only your Download the model on the page of llama.cpp and your yes to its question, asked every time; sends anything of yours but the request itself: no sign-in, no cookie, no key, no header of authorisation, no environment variable read; follows a redirect to a host that is not huggingface.co, hf.co or one under them, or over plain http, or more than five; writes more than the pinned length, or keeps a file that does not match the pinned SHA-256; gives the file the model's name before the check, or over a file that is there, or changes or deletes a file of yours; writes a path or an address into the log |
| The llama.cpp server axChatLocal starts (the router, llama-server.exe) | axChatLocal's requests, with the start's key; the model files of your model folder; the models' preset; its environment: the allowed names and the key alone | nothing | its model processes, on 127.0.0.1 | has what it prints read or kept by axChatLocal; downloads (--offline; axChatLocal never asks POST /models); serves the web UI (--no-ui); answers anything but its health without the key; is given the key before axChatLocal has checked, by Windows' own table, that its port listens on this computer alone; a server that does not is stopped (CH-10.1); loads a library from the model folder (its working folder is its own); outlives axChatLocal: it and its model processes are in a Windows job that ends with the window |
| The model processes the router starts (llama-server.exe, one per loaded model) | the router's requests, with the key, which they take from the environment the router hands them; their model file | nothing | the router, on 127.0.0.1 | takes a caller without the key (401, tried with b12810 on 2026-11-30); is sent a picture's address by axChatLocal (they may fetch an image_url of a request; axChatLocal sends none, and the Windows Firewall rule is what keeps the program itself from the network, CH-10.6) |
| The saved connections and the settings (axChatLocal.json) | axChatLocal's window, at its start | the settings | nothing | holds a key, a message or a reply (CH-7.3, CH-8.3); holds a system prompt in plain text (it is encrypted for your Windows account) |
| The keys of your connections (DPAPI key files) | AxChatLocal.Core, at a page's Connect and at the opening of a saved connection | the connections' keys | nothing | holds the key of the server axChatLocal starts, which is new at each start and kept in memory alone; opens for another Windows account or on another computer |
| The kept conversations (AxChatLocal.Core's KeptConversations) | the conversation after each reply, while Options, Conversations, Keep conversations is on; the kept files, decrypted for the list and the one you open | the kept conversations | nothing | writes anything while Options, Conversations, Keep conversations is off; writes a conversation in plain text, or a word of it into a file's name; holds a key or an address; opens for another Windows account or on another computer; makes again a kept file that was removed, or writes over a name another window took (CH-5.3); touches a file of the folder that is not named as a kept conversation, but a kept file's own leftover temporary file older than the retention |
| A saved conversation | the conversation as the window shows it, at your Ctrl+S | a saved conversation | nothing | is written without your Ctrl+S and your choice of the file |
| The log | axChatLocal's window: fixed words and numbers | the log | nothing | holds a message, a reply, an address's path or query, a key, or a path of yours (CH-7.4) |

## The places written

| Place | Where | Holds | Protection | Kept | Written by |
| --- | --- | --- | --- | --- | --- |
| the settings | %APPDATA%\AxKit\axChatLocal.json | the window's settings, the kept connections (name, kind of server, address, model, and the system prompt you write for each, encrypted), whether conversations are kept and for how long, the server program, the model folder, the context size, the chat model | the system prompts: DPAPI, for your Windows account alone, never plain text in the file; the rest none: no key, message or reply | until you change it | axChatLocal |
| the models' preset | %APPDATA%\AxKit\axChatLocal-models.ini | which file of your model folder is the chat model, for the router, with the connection's context size and one slot | none: it holds no secret | written again at each start | axChatLocal |
| the downloaded model | the model folder of the page of llama.cpp, or Documents\axKit\Models when the page names none (made after your yes): the model's file, Ministral-3-3B-Instruct-2512-Q4_K_M.gguf, and while it comes the same name with .partial after it | the model's file as its maker published it, nothing of yours | none: it holds no secret; the file keeps its name only when its length and SHA-256 are the ones written into axKit | as long as you keep it; the partial file until the download goes on and ends, or you delete it; a partial file that came longer than the model or does not match is deleted | axChatLocal |
| the connections' keys | %LOCALAPPDATA%\AxKit\axChatLocal-keys, one file per address, named by a hash | the key of each address whose server took it | DPAPI, for your Windows account alone | until the server refuses it or you forget it (Session, Forget the kept key) | axChatLocal |
| the kept conversations | Documents\axKit\axChatLocal\conversations, one file per conversation, named by the date and time it started and a number (2026-11-30 1612 1.axchatlocal) | the conversation's messages and replies, the exchanges left out of what is sent marked so, and the names of the connection, the kind of server and the model; never a key or an address | DPAPI, for your Windows account alone: the file is encrypted whole and holds no plain text | only while Options, Conversations, Keep conversations is on (off at first); removed at axChatLocal's start once older than Options, Conversations, Keep conversations for (a week, a month, a year or until removed; a month at first), or by you (Delete in Session, Open a conversation); a kept file removed is never written again | axChatLocal |
| a saved conversation | the file you choose in Windows' save dialog | the conversation as the window shows it, with the caution of what the model wrote | none of axChatLocal's: the file is yours | as long as you keep it | axChatLocal |
| the log | %LOCALAPPDATA%\AxKit\logs | fixed words and numbers: a status code, a duration, a count, why a server was stopped at its start | none: it holds nothing of a conversation | as axKit's log is kept | AxKit.Core's Log, for every app |
| the log of events | %LOCALAPPDATA%\AxKit\logs\events.log | the time and the kind of each event a window raised at the bundle's door (a sound's moment: Done, Failed, ProgramEnded), never a word of what was said or shown; nothing while it is off | none: it holds nothing of a conversation | off until you turn it on (Options, Keep a log of events); past a megabyte it replaces its older file | AxKit.Core's EventLogger, through AxKit.Forms' EventDoor, for every window |

## What axChatLocal's code reaches

Each is the target of the `Outside call` comments in `src/AxChatLocal` and `src/AxChatLocal.Core`; the bundle's page of every outside call is `docs/axKit/outside-calls.md`.

- Chat servers (network): the server of the connection you chose, at its address and no other, on this computer or the local network alone: the server axChatLocal starts on 127.0.0.1, over plain http, or the address you typed, over plain http when it is this computer and over https when it is a server on your network, its certificate verified by Windows; a name is asked of Windows' resolver, and is taken only while every address it resolves to is local.
- Hugging Face (network): the model's file at its maker's page on Hugging Face, https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF, asked at huggingface.co over HTTPS and followed by hand to the Hugging Face download host it sends on to (under hf.co); a GET without sign-in, cookie or anything of yours, with a range when it goes on from what came.
- llama-server (program): your llama-server.exe: its --help before each start, its output read, then the server itself, in a Windows job that ends it with axChatLocal, on 127.0.0.1.
- Windows Firewall (program): Windows PowerShell, Windows' own by its full path under the system folder, started in that folder with administrator rights (Windows asks you first as its settings have it; nothing where User Account Control is off or axKit already runs as administrator) to run one command, New-NetFirewallRule, found in Windows' own modules folder alone, that adds the outbound block of the server program to anything but this computer's loopback, for the whole computer, the program's whole path kept by Windows; only at your Add the rule now, for llama-server.exe there on a drive, never unasked, at installation or in a test run; it runs its one command and ends, and the rules are then read again from the registry to say whether the rule is there.

## Each piece of data, its path in words

### A message you type

1. the message field, in memory.
2. the conversation, in memory, sent whole with each message but for the exchanges you agreed to leave out when the model could not take it all (CH-5.2).
3. the request to the connection's server, on this computer, or on the local network over https.
4. the model, which writes the reply.
5. the conversation again.
6. kept on disk only when you save it as text, or, while Options, Conversations, Keep conversations is on, in the kept conversations, encrypted for your Windows account.

### A reply

1. the server's stream.
2. axChatLocal's events, in memory.
3. the conversation, shown and spoken.
4. while Options, Conversations, Keep conversations is on, the kept conversations, encrypted, after the reply ended.
5. never the log, a report or AI help, and axKit Tools only while you have opened this window to them.

### A connection's system prompt

1. the connection's page (Session, A new connection or Change a saved connection).
2. the settings, encrypted for your Windows account.
3. the start of every request on that connection, to its server alone.
4. never a kept conversation's file, the log, a report or AI help, and axKit Tools only while you have opened this window to them with the connection's page shown.

### The key of a connection you typed

1. the Key field.
2. the request's Authorization header, to that address alone.
3. once the server took it, the connections' keys, protected for your Windows account.
4. removed when the server refuses it or you forget it.

### The model's file

1. Hugging Face, at your Download the model and your yes.
2. the partial file in the model folder, as it comes.
3. the check of its length and SHA-256 against the ones written into axKit, over the whole file on the disk.
4. the model's file in the model folder, which llama-server lists; deleted instead when it does not match.

### The key of the server axChatLocal starts

1. made new at each start, 32 random bytes, in memory.
2. the server's environment (LLAMA_API_KEY), which the router hands to its model processes.
3. the Authorization header of each request to it, on this computer's loopback.
4. gone when the server stops; never on disk, never on a command line.
