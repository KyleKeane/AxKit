# Where axChat's data flows

Written by `tools/data-flow.ps1` from `docs/axChat/data-flow.json`; never edit it by hand. The design is
`local-system.md` section 3. `tests/AxChat.Tests/DataFlowTests` holds the code to the file: a network request, a
program started or a file written by axChat that the file does not declare fails the test. The chain as built
today; the collections, the intake check and the custody record join with their build.

## The components

| Component | Reads | Writes | May reach | Never |
| --- | --- | --- | --- | --- |
| Your message and the conversation | what you type in the message field; the replies, as they come | a saved conversation; the kept conversations | Chat servers | kept on disk unless you save it as text (Ctrl+S) or turn on Options, Keep conversations (off at first, CH-5.3); while that is off, nothing of a conversation is written anywhere; kept on disk in plain text by axChat: a kept conversation is encrypted for your Windows account (D1); a report (F4), Copy diagnostics, the log, AI help or the AI tools (CH-7.5) |
| axChat's window (src/AxChat) | your keys and commands; the settings; the replies as axChat's own events (ChatEvent); the watchdog's state; the kept conversations, decrypted for Session, Open a conversation's list and for the one you open | the settings; the models' preset; the server's certificate; the server's key files; a saved conversation; the kept conversations; the log; the log of events | Chat servers; llama-server | records an announcement for a report, serves a pipe to the AI tools, or answers AI help (McpTools.NeverReadApps, CH-7.5); writes a message, a reply, an address or a key into the log or the diagnostics (CH-7.4); writes a word of what it says into the log of events, which the bundle's shared code keeps for every window only when you turn it on (Options, Keep a log of events), with the time and the kind of each event alone |
| AxChat.Core's requests (ChatRun, RouterRun) | the conversation; the key of the connection | the connections' keys | Chat servers | follows a redirect; uses a proxy for this computer or the local network; sends plain http to any address, this computer's included (CH-7.2, batch C5); sends a request to a server whose certificate Windows did not verify and you did not trust, or that is not the one you trusted for it; asks the router for POST /models or DELETE /models (CH-10.3); logs |
| The llama.cpp server axChat starts (the router, llama-server.exe) | axChat's requests, with the start's key; the model files of your model folder; the models' preset; its environment: the allowed names and the key alone | nothing | its model processes, on 127.0.0.1 | has what it prints read or kept by axChat; downloads (--offline; axChat never asks POST /models); serves the web UI (--no-ui); answers anything but its health without the key; listens outside 127.0.0.1 or ::1, or connects outside this computer, at the watchdog's checks every 2 seconds without being stopped (a connection that opens and closes between checks, a name looked up through Windows, a process started outside its job or a library added and loaded between checks is not seen, and code already running inside the server can hide from any check; the firewall rule or a sandbox, the maintainer's decision, would cover those, CH-10.6); loads a library from the model folder (its working folder is its own); starts from code other than the program and libraries you approved: it is created suspended in its job from the held program's native path, checked by the name Windows recorded for its image before it runs, and the program and every library of its folder are held unchanged while it runs (CH-10.6) |
| The model processes the router starts (llama-server.exe, one per loaded model) | the router's requests, with the key, which they take from the environment the router hands them; their model file | nothing | the router, on 127.0.0.1 | takes a caller without the key (401, tried with b12810 on 2026-11-30); fetches a picture of a request's image_url from the network: a connection outside this computer stops the server (the watchdog); axChat sends no pictures; keeps a connection from another program of this computer: the watchdog stops the server when it sees one (CH-10.6) |
| The watchdog (AxChat.Core's Watchdog, ServerWatch, SocketTable) | Windows' tables of sockets; the processes of the server's job and the native name each was created from; the names of the libraries in the server program's folder; the SHA-256 of the server program and of every library in its folder, before each start | the log | nothing | makes a request; reads the conversation; speaks on a quiet check |
| The kept connections and the settings (axChat.json) | axChat's window, at its start | the settings | nothing | holds a key, a message or a reply (CH-7.3, CH-8.3); holds a system prompt in plain text (it is encrypted for your Windows account) |
| The keys of your connections (DPAPI key files) | AxChat.Core, at Go and at the opening of a kept connection | the connections' keys | nothing | holds the key of the server axChat starts, which is new at each start and kept in memory alone; opens for another Windows account or on another computer |
| The kept conversations (AxChat.Core's KeptConversations) | the conversation after each reply, while Options, Keep conversations is on; the kept files, decrypted for the list and the one you open | the kept conversations; the server marks' key | nothing | writes anything while Options, Keep conversations is off; writes a conversation in plain text, or a word of it into a file's name; holds a key, an address, a host or the connection's name: the server a conversation was held with is a keyed mark (CH-2.4a); sends an opened conversation to a server other than the one it was held with before you say so (CH-2.4a); opens for another Windows account or on another computer; makes again a kept file that was removed, or writes over a name another window took (CH-5.3); touches a file of the folder that is not named as a kept conversation, but a kept file's own leftover temporary file older than the retention |
| A saved conversation | the conversation as the window shows it, at your Ctrl+S | a saved conversation | nothing | is written without your Ctrl+S and your choice of the file |
| The log | axChat's window and the watchdog: fixed words and numbers | the log | nothing | holds a message, a reply, an address's path or query, a key, or a path of yours (CH-7.4) |

## The places written

| Place | Where | Holds | Protection | Kept | Written by |
| --- | --- | --- | --- | --- | --- |
| the settings | %APPDATA%\AxKit\axChat.json | the window's settings, the kept connections (name, kind of server, address, model, the fingerprint of the certificate you trusted for its server, and the system prompt you write for each, encrypted), whether conversations are kept and for how long, the server program, the names and SHA-256 of it and its libraries as you approved them, the model folder, the chat model | the system prompts: DPAPI, for your Windows account alone, never plain text in the file or in a .bad copy of it; the trusted certificates' fingerprints: sealed (AX-5.6), so that one written in by another program is not used; the rest none: no key, message or reply | until you change it | axChat |
| the models' preset | %APPDATA%\AxKit\axChat-models.ini | which file of your model folder is the chat model, for the router | none: it holds no secret | written again at each start | axChat |
| the connections' keys | %LOCALAPPDATA%\AxKit\axChat-keys, one file per address, named by a hash | the key of each address whose server took it | DPAPI, for your Windows account alone | until the server refuses it or you forget it (Session, Forget the kept key) | axChat |
| the kept conversations | Documents\axKit\axChat\conversations, one file per conversation, named by the date and time it started and a number (2026-11-30 1612 1.axchat) | the conversation's messages and replies, the exchanges left out of what is sent marked so, the kind of server's and the model's names, and the server it was held with as a keyed mark (a hash of its address made with the server marks' key); never a key, an address, a host or the connection's name | DPAPI, for your Windows account alone: the file holds no plain text | only while Options, Keep conversations is on (off at first); removed at axChat's start once older than Options, Keep conversations for (a week, a month, a year or until removed; a month at first), unless another axChat window has it open, or by you (Delete in Session, Open a conversation); a kept file removed is never written again | axChat |
| the server marks' key | %LOCALAPPDATA%\AxKit\axChat-server-mark.key | 32 random bytes, the key with which a kept conversation holds the server it was held with as a mark, so that an opened conversation is never sent to another server without your word | DPAPI, for your Windows account alone | made the first time a conversation is kept or opened; until you remove it (the marks made with it then match no server, and an opened conversation asks before it is sent) | axChat |
| the server's certificate | %LOCALAPPDATA%\AxKit\axChat-server-certificate.key | the certificate axChat makes for the llama.cpp server it starts (self-signed, for 127.0.0.1 and ::1, an ECDSA P-256 key) and its private key | DPAPI, for your Windows account alone | made at the first start of the server; made again a month before its year ends, or when it cannot be read | axChat |
| the server's key files | %LOCALAPPDATA%\AxKit\axChat-server-start, a folder of its own for each start of the server, holding server-key.pem and server-certificate.pem | the certificate of the server axChat starts and its private key, as PEM, which the server reads at its start (--ssl-key-file, --ssl-cert-file) | the folder's access list lets in your Windows account alone; the files are not encrypted, since the server reads them | from the server's start until it answered its health, then removed, and removed at every other end of the start (a refusal, a server that ended or did not answer, the window closed meanwhile); a folder an earlier start left behind (axKit ended first) is removed at the next start | axChat |
| a saved conversation | the file you choose in Windows' save dialog | the conversation as the window shows it, with the caution of what the model wrote | none of axChat's: the file is yours | as long as you keep it | axChat |
| the log | %LOCALAPPDATA%\AxKit\logs | fixed words and numbers: a status code, a duration, a count, the kind of a violation with a process id and a port | none: it holds nothing of a conversation | as axKit's log is kept | AxKit.Core's Log, for every app |
| the log of events | %LOCALAPPDATA%\AxKit\logs\events.log | the time and the kind of each event a window raised at the bundle's door (a sound's moment: Done, Failed, ProgramEnded), never a word of what was said or shown; nothing while it is off | none: it holds nothing of a conversation | off until you turn it on (Options, Keep a log of events); past a megabyte it replaces its older file | AxKit.Core's EventLogger, through AxKit.Forms' EventDoor, for every window |

## What axChat's code reaches

Each is the target of the `Outside call` comments in `src/AxChat` and `src/AxChat.Core`; the bundle's page of every outside call is `docs/axKit/outside-calls.md`.

- Chat servers (network): the server of the connection you chose, at its address and no other, over https alone: the server axChat starts on 127.0.0.1, with axChat's own certificate, or the address you typed, its certificate verified by Windows or the one you trusted for it.
- llama-server (program): your llama-server.exe, the build you approved with every library of its folder by their SHA-256: its --help before each start, its output through a pipe, then the server itself, in a job from its creation, on 127.0.0.1.

## Each piece of data, its path in words

### A message you type

1. the message field, in memory.
2. the conversation, in memory, sent whole with each message but for the exchanges you agreed to leave out when the model could not take it all (CH-5.2).
3. the request to the connection's server, on this computer when it is the server axChat starts.
4. the model, which writes the reply.
5. the conversation again.
6. kept on disk only when you save it as text, or, while Options, Keep conversations is on, in the kept conversations, encrypted for your Windows account.

### A reply

1. the server's stream.
2. axChat's events, in memory.
3. the conversation, shown and spoken.
4. while Options, Keep conversations is on, the kept conversations, encrypted, after the reply ended.
5. never the log, a report, AI help or the AI tools.

### A connection's system prompt

1. the connection's form (Session, Connections).
2. the settings, encrypted for your Windows account.
3. the start of every request on that connection, to its server alone.
4. never a kept conversation's file, the log, a report, AI help or the AI tools.

### The server a conversation was held with

1. in memory, the address of the connection each message went to.
2. in the kept file, only as a mark made with the server marks' key, never the address or the host.
3. compared, when the conversation is opened and at the first connection after, with the server in use: when they differ, nothing is sent until you answer Send it in the question.

### The key of a connection you typed

1. the Key field.
2. the request's Authorization header, to that address alone.
3. once the server took it, the connections' keys, protected for your Windows account.
4. removed when the server refuses it or you forget it.

### The key of the server axChat starts

1. made new at each start, 32 random bytes, in memory.
2. the server's environment (LLAMA_API_KEY), which the router hands to its model processes.
3. the Authorization header of each request to it, inside https.
4. gone when the server stops; never on disk, never on a command line.

### The certificate of the server axChat starts and its private key

1. made by axChat at the first start, kept in the server's certificate, encrypted for your Windows account.
2. at each start, written as two PEM files into a folder of that start alone that only your account may open, named to the server with --ssl-key-file and --ssl-cert-file.
3. read by the server at its start; the files removed as soon as it answered its health, and at every other end of the start.
4. trusted by axChat for its own server alone, by its fingerprint, with no question.

### The certificate of a server you connect to

1. verified by Windows when it chains to an authority this computer trusts and names the server.
2. otherwise the connection stops before the request goes out, and axChat asks once, with its SHA-256 fingerprint, its subject and its dates.
3. trusted, its fingerprint is kept with the connection in the settings, sealed; a different certificate for that server later is refused with both fingerprints said, until you forget the trusted one in the connection's form.

### The SHA-256 of the server program and of every library in its folder

1. taken when you choose the program.
2. said in short as one fingerprint, the fingerprint written into the conversation in full, the names and hashes kept in the settings.
3. compared before each start, every one of those files held unchanged from then until the server has ended; the program Windows starts checked to be that file, and the folder to hold no library added, before it runs; a file changed, added or removed is asked about again, with the files listed in the question.

### What the watchdog finds

1. Windows' tables of sockets, the server's processes and the file each runs, read every two seconds.
2. its decision, in memory; what it could not read is a violation too.
3. on a violation: the server and its job stopped, a line of axChat's own in the conversation, the words said, the log in fixed words with numbers.
