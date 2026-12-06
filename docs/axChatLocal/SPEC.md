# axChatLocal — Specification

axChatLocal is an app of the axKit bundle (`docs/axKit/SPEC.md`): a conversation with a language model over the chat API
of a server on this computer or the local network, such as llama.cpp's, and of no other (CH-7.2), shown and heard the
way axChatCloud shows Claude Code, for a blind developer who uses the NVDA screen reader. Asked by the maintainer on 2026-11-25 as a high
priority, its name and its shape (a chat app, not a general REST tool) his decision the same day; specified the same
day; its first stage built 2026-11-30 (section 8). Requirements are numbered `CH-n.m` and decisions `CH-Dn`; the bundle's
rules, AX-7 (accessibility), AX-8 (keys), AX-9 (the menus), AX-11.11 (the network) and AX-11.12 (what an AI wrote),
are cited by number and not repeated. In axChatLocal's code and documents, "SPEC.md" means this file.

## 1. Summary

The user picks a kind of connection, gives its address and, when it needs one, a key, and presses Connect; the
connection is saved by its title, and from then on the Session menu connects to it at once. Then it is a conversation: the
user's message in a field, the model's reply arriving into the conversation as it is written and spoken a sentence at
a time, Escape-like keys to stop it, the conversation kept on the user's computer. Every kind of API is a named
dialect: axKit knows a few protocols (the OpenAI-compatible chat API, which llama.cpp's server, LM Studio, vLLM,
Ollama, OpenRouter and Groq all speak; Anthropic's Messages API; Ollama's own chat API) and ships presets over them,
and the user can name presets of their own. The window is the bundle's conversation window, the one axChatCloud and
axCalc stand on, so what the user hears and presses is what they know.

## 2. Goals and non-goals

Goals:

- G1 A conversation with any language model that a chat API serves, a local one first (llama.cpp's server on this
  computer or the local network), with the same reading, keys and sounds as axChatCloud's conversation.
- G2 Few steps to connect: a saved connection from the Session menu at once; a new one by its kind and its page, an
  address, a key when needed, Connect (CH-2).
- G3 The reply heard as it is written: streamed, a sentence at a time, stoppable at once (CH-4).
- G4 Dialects as data over a few protocols in code (CH-3), so that a new server of a known kind is a preset, never a
  code change, and a new kind of API is one class of axKit's own (root rule 12).
- G5 Everything an AI wrote says so (AX-11.12): the reply is labelled as the model's, and nothing a model writes is
  ever run (CH-6).
- G6 The conversation and the key stay on the user's computer; the requests go to the address the user gave and
  nowhere else (CH-7).

Non-goals:

- A general REST client for any API and any method (a tool of its own if ever wanted, "axREST"; CH-D1).
- Messages between people (axMessage and axMail are other plans, docs/axKit/plan.md).
- A model's tool use: a tool call the model asks for is shown and never carried out (CH-6.3, CH-D6).
- Pictures, sound and files sent to the model, in the first version (section 7).
- Any sync or account of axKit's own; any telemetry.

## 3. Scenarios

1. llama.cpp's server runs on this computer. The user opens axChatLocal (Start menu, `axKit axChatLocal`, or the Window
   menu's Apps). Nothing is saved yet: a new connection's two steps, the kinds of connection; "A server that is already
   running", Enter; its page: the title "A running server", the kind of server "llama.cpp server", the address
   `http://127.0.0.1:9931` (the default port of llama-server b12810, the build tested), the key empty. Enter presses
   Connect: the connection is saved, then "Connected to llama.cpp server, model Qwen3 8B". The message field has the
   focus. The user types a question, Enter; the reply's sound, then its first sentence is spoken while the rest
   arrives; Done when it ends.
2. axChatLocal starts llama.cpp's server itself: Session, A new connection, the kind "llama.cpp on this computer,
   started by axChatLocal", its page: the path of llama-server.exe and the model folder, typed or chosen with their
   buttons; Enter presses Start the server and connect: the connection is saved, the server started, its models
   offered.
3. A server on the local network that speaks the OpenAI-compatible API: a new connection of a running server, the
   kind of server "OpenAI-compatible server", its `https://` address, the key pasted into the hidden key field,
   Connect; the models the server lists are offered, the first selected, Enter. The next start opens the connection
   used last with no page; Session, Saved connections connects to any other at once.
4. A reply runs long: Ctrl+I stops it; what came is kept, marked "stopped".

## 4. Functional requirements

### CH-1 Launch and the window

- CH-1.1 axChatLocal is an app of the bundle (`AxKit.exe chatlocal`, the Start menu entry `axKit axChatLocal`), added as
  `docs/axKit/adding-an-app.md` says; one window per conversation; a second start opens a new window.
- CH-1.2 The window is the bundle's conversation window, `ConversationForm` (docs/axKit/components.md): the
  conversation above (`TranscriptView`, with its reading keys, find and quick keys) and the message field under it,
  with the control area in the field's place for what the window waits on (a choice of model, a question). No second
  window (AX-7.2): the lists and pages where a connection is chosen (CH-2.1), errors and questions are the window's
  own control area, notices and forms.
- CH-1.3 `AxKit.exe chatlocal <connection title>` opens straight on a saved connection (CH-2.4); with none, the
  connection used last; with none used last, a new connection's kinds (CH-2.1), whose page can be filled from a saved
  one. One argument at most, the title in any case (in quotes when it has spaces); a title no
  connection has brings a new connection's kinds, the list named "No connection is titled <title>. Choose the kind of
  connection"; a saved connection opens with "Opening <title>" and no page, and a failure brings its page with the
  reason (CH-2.3); a connection of llama.cpp (CH-10) opens by starting the server. Starting a program is an act, so a
  plain start (no title) whose connection used last is llama.cpp's asks first, "Start llama.cpp's server?", on its
  confirming answer ("Start it"; No brings a new connection's kinds); a start by title starts it,
  and an AI tool's open of axChatLocal is asked first (axChatLocal is an access layer, which runs a program:
  `Dispatch`'s `RunsAProgram`, docs/axKit/mcp.md MC-6.5a).

### CH-2 Connecting: saved connections and a new one

- CH-2.1 **Three commands of the Session menu**, and a page of each kind of connection:
  - **Saved connections**, a submenu filled each time it opens (`RecentMenu.FillNames` under
    `CommandPalette.RefreshedOnOpening`, the bundle's way for such submenus, so that each saved connection is an entry
    of the command palette too), one item per saved connection by its title, numbered ("1. Home model"); choosing one
    connects at once, with no page, as at the start (CH-1.3, CH-2.4). With none saved its one item says "No saved
    connections". Connecting a saved connection is this submenu's alone.
  - **A new connection...**, two steps, always the same: (1) the kinds of connection, from one
    table (`AxChatLocal.Core/ConnectionKinds`): "llama.cpp on this computer, started by axChatLocal" and "A server
    that is already running", on the first, the list named "Choose the kind of connection", with the buttons OK and
    Cancel (the maintainer's decision of 2026-12-05; until then a list alone in the field's place): a form titled "A
    new connection" (AX-8.10) holding the list alone, where Enter on the list presses OK and Escape Cancel; (2) the kind's page, a
    form (`FormControls`, AX-8.10), blank but for the kind's defaults and the system prompt's first value (CH-5.1).
    The same two steps open at a start with no connection used last, on No to "Start llama.cpp's server?" and for a title no connection has (CH-1.3).
  - **Change a saved connection...**, the saved connections by their titles in the field's place, the one used last
    selected, the list named "Change a saved connection"; Enter opens its page, filled from it. With none saved it
    says "No connection is saved yet: Session, A new connection makes one" and opens nothing.
  - **The flow is locked**: Enter goes forward (on a page it presses the page's own button, from any field with
    Ctrl+Enter in the system prompt); Escape goes back exactly one step and saves nothing: a new connection's page to
    the kinds (out, when Session, Start the server opened it with no llama.cpp connection saved, since no list came
    before it), a saved connection's page to the list of saved connections on the one left, the page a failure brought
    out, each list out with "Not connected: Session, Saved connections or A new connection connects" or "Still connected as before".
    Nothing on a page changes under the user: no field, name, row or button changes because of another, and whether a
    button is enabled is decided once as the page opens; only the user's own press of a button changes a field, said
    in one short message.
  - **A title is a connection's identity**: given when the connection is made, never changed after (a renamed one is a
    new connection filled from the old one, and the old one deleted).
  - **A new connection's page** starts with the title ("Type a title for this connection", selected, the kind's,
    "llama.cpp on this computer" or "A running server", with a number after it when taken), then the kind's fields and
    the system prompt, holding axKit's plain instruction (CH-5.1), then "Fill from a saved connection" (Alt+L): the
    saved connections of the page's kind by their titles in the field's place, the list named "Fill from a saved connection"; Enter fills every field of
    the page but the title from one ("Filled from <title>") and opens the page again; Escape opens it again as it was.
    The button is disabled when no connection of the kind is saved, decided as the page opens. Then the page's own
    button and Cancel. The own button checks the fields, then the title: a title a saved connection has is asked
    about, "A connection named <title> is saved already. Replace it?", on its confirming answer "Replace it", which
    saves the page in its place and connects; "Continue editing", and Escape, open the page again with everything
    typed, the key with it. Then it saves the connection, whether or not the server then answers, and connects or
    starts.
  - **A saved connection's page** (Change a saved connection) shows its title in its heading, "The connection
    <title>", and its text, never as a field; then the kind's fields (a running server's without the key: this page
    connects to nothing) and the system prompt, then "Restore the saved values" (Alt+R; what it holds back, "The saved
    values are back"), "Delete this connection" (Alt+D; removed at once, the page closed, "Removed <title>"), the
    page's own button "Save" (Alt+S) and Cancel. Save checks the fields, saves, says "Saved <title>" and closes the
    page; it does not connect. For the connection in use the system prompt goes from the next message ("...; its
    system prompt goes from the next message"); what a connection or a server started for it was made with stays
    until the next one, and that is said when the kind of server, the address, the program or the folder changed
    ("...; the server runs as it was started until its next start", "...; the connection in use stays as it was until
    you connect again"). A key kept for an address the connection no longer has, and no other saved connection has,
    is forgotten ("...; the key of its old address is forgotten", CH-7.3); Delete this connection forgets it the same
    way ("Removed <title>, its key forgotten").
  - **The page a failure brings** (CH-2.3, CH-10.1) is the saved connection's, titled "Not connected" or "Not
    started", its text the reason, its title not a field, the key empty; its own button saves and connects or starts
    again. A replace, by a new page or by this page at another address, forgets the key of the address left as Save
    does, said after the connection's words ("The key of the replaced connection's address is forgotten"). In the
    window's recent actions, which a report's fuller form carries, a saved connection's page and the question before a
    replace are written in fixed words ("A saved connection's page", "Replace a saved connection?"), never by the
    title, and an item of Session, Saved connections by its number ("entry 36" past the 35th too).
  - The kind's fields of a running server, page "Connect to a running server": the kind of server ("Choose which server
    it is", the presets of CH-3.2; it names the server in the words and the status, and changes no other field), the
    address ("Type the server's address", the kind's default for a new connection), the key (a hidden field of one
    fixed name, "Type the server's key, or leave it empty for a key kept for this address or a server without one";
    never saved with the connection, CH-7.3). Its button, "Connect" (Alt+O), saves the connection, then connects
    (CH-2.2).
  - The kind's fields of llama.cpp, page "Start llama.cpp's server": the server program ("Type the path of
    llama-server.exe, or press Choose the server program") with the button "Choose the server program" (Alt+P, the
    Windows file picker) and the button "Install llama.cpp now" (Alt+I, CH-10.1a), the model folder ("Type the path of
    your model folder, or press Choose the model folder") with the button "Choose the model folder" (Alt+F, the folder
    picker) and the button "Download the model Ministral 3 3B" (Alt+M, CH-10.4a); a choice puts its path into the
    field, "Chosen: <name>"; then the context size ("Type the context size in
    tokens, the most text the model keeps in mind at once; 8192 when empty", digits alone, 1024 to 262144, the
    connection's own, CH-10.4; anything else is refused at the field, "Type the context size as a number from 1024 to
    262144, or leave it empty for 8192"). Its button, "Start the server and connect" (Alt+S), saves the connection,
    then starts the server (CH-10.1). The chat model is chosen once the server answers, from the models it lists
    (CH-2.2; reading the model folder before a start would be a disk read on the window's thread), and kept with the
    connection; how many models stay loaded is the settings' `modelsMax`, which no command sets.
  - Before a page's button acts, what can be judged without the disk is said at its field and the page stays: a new
    connection's title empty, too long or of a character a title cannot have; a system prompt too long; an address the
    rule refuses (CH-7.2); a program or folder not typed, not a whole path with its drive, not on a drive of this
    computer (a shared folder of the network, `\\host\share`, or a device path: "Type a path on a drive of this
    computer, such as C:\llama: a shared folder of the network is not taken"; root rule 8: axChatLocal's own code
    reaches no host but the server the user names and, on Download the model, Hugging Face, and the start's own check refuses such a path from the settings file
    too, before the disk is asked), or a program that is no `.exe`. A path is saved whole in one spelling
    (`LlamaServer.SavedPath`, `Path.GetFullPath`, no disk read): forward slashes and ".." are made plain.
- CH-2.2 Connecting ("Go" in the code) asks the server for its models (the dialect's model list) within ten seconds. On
  an answer: one model is taken as it is, several are offered as a list in the control area with the connection's
  model, else the dialect's
  default or the first selected; on a server without a model list (some llama.cpp builds serve one model and list
  none) the model is the dialect's default or none. Then "Connected to <dialect>, model <model>" and the focus in the
  message field. One Go at a time: a Go while the model list of the one before is on its way is refused, "Already
  connecting".
- CH-2.3 A failure says what happened in the server's own words where it gave some, in one notice: the address
  unreachable, the key refused (401 or 403: "The key was not accepted"), not a chat API at that address (404), a
  timeout. The connection's page comes back as saved, the key emptied: titled "Not connected" (or "Not started" for
  llama.cpp, CH-10.1), its text the failure, said with it, then "Change what is needed and press Connect again". A
  kept key the server refused is forgotten, at Go and at a reply refused with 401 or 403 as well (`ChatKeys.Refused`).
  So a saved connection opened with no page (Session, Saved connections, or the start) sends its kept key, if any,
  without a question; when the server refuses it, or none is kept and the server needs one, its page comes back with
  the reason and the key field, and the key typed there is sent with the page's button and kept once the server takes
  it: the server's own refusal is what tells that a key is needed.
  The model list's own failures: no answer in ten seconds, the server unreachable, its answer broken off ("The server
  closed its answer before its end"), and the window closing before the answer ("Cancelled before the server
  answered"); none throws out of the request.
- CH-2.4 **A saved connection** (`AxChatLocal.Core/Connections`, `KeptConnection`) is kept in the settings by its
  title with what its page shows: its kind (`started`), the kind of server, the address (a running server's), the
  server program, the model folder and the context size (llama.cpp's), the system prompt (sealed, CH-5.1) and the model used last;
  never its key. It is saved by its page's button alone, before the button connects or starts, whether or not the
  server then answers (a new one added, or one of the same title replaced after the user's word, in its place; a
  saved one's Save); there is no second store. A saved connection opened with no page (CH-1.3, Session, Saved
  connections) is asked for its models with its kept key, and its kept model is taken at once when the server lists
  it. The one used last is the settings' `lastConnection`, emptied when it is deleted. A connection that answered keeps its model with its saved connection and makes it the one used last; in a run through axKit Tools that is left out without a word,
  as a recent list leaves out what such a run opens (`KeepRecent`; docs/axKit/mcp.md MC-7.0), and a page's button
  there is refused by the settings door.
- CH-2.4a **Another server never receives the conversation silently**:
  a connection to a server other than the one the conversation's messages went to from this window (`AddressRule.Same`:
  scheme, host, port and path, a last slash aside; the server axChatLocal starts is one server whatever its port), while
  the conversation holds a turn, asks "Start a new conversation?" as Ctrl+N does, the list on its confirming answer,
  New conversation: the conversation gone, then connected to the new server with the caution written again. No leaves
  the conversation and the connection as they are, "Still connected as before" (or "Not connected: ..." when the
  server it was held with was stopped). A connection to the same server, or with no conversation yet, is taken at
  once. A kept conversation **opened** (CH-5.3) goes on with the connection in use, with no question, and until a
  message of it went from this window any connection takes it: every connection is on this computer or the local
  network (CH-7.2; the maintainer's decision of 2026-12-02, which took out the question "send it to <host>?" and the
  keyed mark of the server in a kept file). **No connection while a reply is coming**: a Go or a server start that
  answers off the window's thread while a reply is coming is not taken and asks nothing, "A reply is still coming:
  Ctrl+I stops it first; still connected as before" (or "...; not connected"), and so is New conversation answered
  after a reply began; the message waiting for its reply stays in its conversation.
- CH-2.5 The model is changed in a conversation with Session, Choose the model (the list of CH-2.2); the change holds
  from the next message. Built (2026-11-30, batch C2): the server's model list is asked again, off the window's
  thread, and offered in the field's place with the model in use selected; Escape says "The model stays <model>".
  The choice is said and written into the conversation, "The model is now <model>, from the next message", with the
  caution for that model when the conversation has none for it (CH-6.1); the title, the status bar and F8 follow;
  the saved connection takes the model, so that the next opening uses it when the server lists it. Session, Models
  offers the same as "Use it in this conversation" (CH-10.3).

### CH-3 Dialects: protocols in code, presets as data

- CH-3.1 A **protocol** is one class of `AxChatLocal.Core` for one kind of chat API (root rule 12: everything read from
  or sent to it goes through that one place): how a request is made from the conversation, how the stream is read,
  how its events become axChatLocal's own (CH-3.4), how the model list is asked and read, how errors are read. The first
  three: `openai-chat` (POST `/v1/chat/completions`, `messages` with the roles `system`, `user` and `assistant`,
  `stream: true`, Server-Sent Events of `data:` lines ending with `data: [DONE]`, the text in
  `choices[0].delta.content`, the thinking in `delta.reasoning_content` where a server gives it, `finish_reason`,
  `usage`; models at GET `/v1/models`); `anthropic-messages` (POST `/v1/messages`, `system` apart from `messages`,
  `max_tokens` required, the headers `x-api-key` and `anthropic-version`, Server-Sent Events by event type:
  `content_block_delta` with `text_delta` or `thinking_delta`, `message_delta` with `stop_reason` and `usage`,
  `message_stop`, `error`; models at GET `/v1/models`); `ollama-chat` (POST `/api/chat`, one JSON object a line,
  `message.content`, `done`; models at GET `/api/tags`). Each is checked against recordings of the real stream
  (CH-9), never against the documentation alone.
- CH-3.2 A **dialect** is a named preset over a protocol, a small JSON file: its name, its protocol, a default address,
  the key's header and form where the protocol allows a choice (`Authorization: Bearer <key>` for openai-chat), any
  fixed headers and body members (a `max_tokens`, a `temperature`), a default model, and words for the user (what
  it is for, where its key is found). The presets ship in the program: "llama.cpp server" (openai-chat,
  `http://127.0.0.1:9931`), "OpenAI-compatible" (openai-chat, no address), "Ollama" (ollama-chat,
  `http://localhost:11434`), "Anthropic" (anthropic-messages, `https://api.anthropic.com`). The user's own are files
  in `Documents\axKit\axChatLocal\dialects` (AX-5.11), made and changed in axJSON; the page of a running server lists
  them with the presets (CH-2.1).
- CH-3.3 A dialect that does not read, or names a protocol axChatLocal does not have, is listed with why and cannot be
  chosen; nothing in a dialect is ever run, and a dialect names no program.
- CH-3.1a The stream's lines as the standard ends them (2026-11-30, the second look at C1, L2): a CRLF, a line feed
  or a carriage return alone, a CRLF split across two reads one end; a byte order mark at the start dropped; nothing
  after `data: [DONE]` read, also in the same read (`StreamLines`).
- CH-3.4 **axChatLocal's own events**: every protocol's stream becomes the same few: `TextDelta`, `ThinkingDelta`,
  `ToolCallAsked` (the tool's name and its input as text), `Finished` (why: the model ended, the length limit, the
  user stopped it, a refusal), `Usage` (tokens in and out), `Failed` (the error's words). The window knows these and
  nothing of any API. What reaches the user is raised as kinds of event at the door (root rule 13, `EventKind`):
  a reply arriving, Done, Failed; a new moment gets its kind first.

### CH-4 The conversation

- CH-4.1 The message field as axChatCloud's: Enter sends, Shift+Enter a new line; the field empties when the message is
  sent; Ctrl+Up and Ctrl+Down bring back the messages sent before (not built in stage 2: they are the bundle's
  line keys in a field of several lines (bundle AX-8.19; the paragraph keys until 2026-11-30), as in axChatCloud, where the messages sent come back from menu items; to
  settle with stage 3). Ctrl+Enter sends as Enter does (AX-8.10 rule 3). A message is refused, and said why, before
  a connection, and while a kept conversation is being opened; while a reply is still coming it waits its turn
  (CH-4.1a; until 2026-12-05 it was refused there too, "A reply is still coming: Ctrl+I stops it"). A message that
  goes at once has the sent sound and no word.
- CH-4.1a **A message sent while a reply runs waits its turn** (the maintainer's word of 2026-12-05: "i think we
  should just write our own that will hold queued messages with a bit of date stamp"). axChatLocal keeps a queue of its
  own (`MessageQueue`, plain data in the Core): each waiting message is a record with an id (a GUID), its text, the
  time it was written and a state (waiting, sent, answered). The time is kept in the record alone and shown nowhere
  (scaffolding: a turn of the conversation and its kept file have no time field). The words are axChatCloud's (its
  FR-7.7):
  - Enter while a reply runs, or while messages wait already: the message joins the queue, the field empties, the
    sent sound and "Queued" (not interrupting; Options, Announcements, "Queued" after a message that waits its turn,
    and Options, Sounds, Chimes, CH-8.1). The status bar says "1 message waiting" or "N messages waiting"
    beside Replying ("Replying | 2 messages waiting").
  - When the reply that runs ends, whatever its end (Done, the length limit, a refusal, a tool call, Stopped, a
    failure), the oldest waiting message is sent at once: its exchange block goes into the conversation then, and the
    window says the end of the reply first and then "Message taken", in the one notification of the end ("Done.
    Message taken", "Stopped. Message taken", "Failed: ... The message is back in the field. Message taken"): what
    came first is heard first, and NVDA cuts a burst of two short. No sent sound then (it was heard at the queueing);
    the working music starts, and the reply's sound comes with its first words, as for any message. Its reply is
    read from its start (CH-4.4).
  - The stop key (CH-4.5) ends the running reply alone; the waiting messages then go, in order. Cancelling the
    waiting ones is a later decision of the maintainer's; `MessageQueue.RemoveWaiting` takes them all in one call.
  - A reply whose end is the question of CH-5.2 ("send again without the oldest exchanges?"): the waiting messages
    wait for the answer. Its confirming answer sends the message again, and they go after that reply; No sends
    nothing, and they come back into the field under the message put back.
  - Nothing is lost: when the conversation they were written in is replaced (Ctrl+N, a kept conversation opened,
    another server at "Start a new conversation?"; each refused while a reply is coming, so in practice only after
    the question of CH-5.2), or nothing can send them at a reply's end (no connection any more: the server
    axChatLocal started was stopped or ended; a kept conversation being opened), every waiting message goes back
    into the message field, one under the other after what it holds, and "Messages not sent are back in the field"
    is said after the words of that moment. Closing the window drops them, as it drops the field's text.
- CH-4.2 The conversation's lines as axChatCloud's, with the same jump keys: the user's message under `you:`, the
  model's reply under the label of CH-4.3, the exchange markers between turns, a heading of the reply a heading
  (FR-3 of axChatCloud, its Markdown made plain by the same rules as `ClaudeCodeMarkdown`'s, which move to the shared
  pieces on this second use, root rule 4). Built: the rules are `AxKit.Core/MarkdownPlain` since 2026-11-30, moved
  unchanged; a heading of the reply is a heading one level deeper than its marks, the markers the only level 1; Enter
  on a line of the conversation quotes it into the message field as `> ` and the line.
- CH-4.3 The reply's label says whose words they are (AX-11.12): `ai:` (section 7: the word is the maintainer's to
  hear). The thinking, where a model gives it, is under `thinking:`, hidden until Options, Conversations, Show the model's thinking.
- CH-4.4 Arriving: the reply's sound as its first words arrive; the text goes into the conversation as it comes, a
  line at a time, never moving the caret (AX-7, rule 1); it is spoken a sentence at a time, joined as axChatCloud joins
  a reply's lines (`Arrivals` and `Utterance`), as much of it as Options, Speech, Speak replies says. Done when it
  ends, after its last words. Built: the events are taken in batches of
  100 ms on the window's thread; a sentence is said once its end has come (a full stop, a question or exclamation
  mark, an ellipsis, followed by a space, or the end of a line), and the rest at the reply's end; a line that ends
  with a pause of its own (a heading with a colon) joins the next, as `Utterance` joins. The working music plays
  from the message's going until the first words, while Options, Sounds, Background music is on (on at first).
  Speak replies is axChatCloud's three choices since 2026-12-05 (CH-8.1; a switch, on at first, until then): all
  lines (at first); first lines, which axChatCloud reads as the labelled row of each message and axChatLocal as the
  reply's first line with text, its one message being under `ai:`, said whole once a line follows it or the reply
  ends, and nothing after it (a heading alone, when the reply starts with one); or none. A choice holds from the next
  words the window says (`ReplySpeech.Next`). The reply's sound, the Sent sound and the done chime are Options,
  Sounds, Chimes; the word "Done" is Options, When the reply is done, Announce "Done": without it the reply's last
  words are said alone, and with Speak replies none as well, nothing is said at the end but what follows ("Message
  taken").
  **A key ends the reading** (the maintainer's word of 2026-12-05: "axchatlocal continues reading long answers even i
  have taken an action"): the reply is read until the user presses any key in the window, Ctrl alone included (NVDA's
  key to stop speech), a move, typing, a menu or a command; from that key on nothing more of this reply is said, its
  last words at the end included, and its end is still said ("Done", "Stopped", a failure's words) with nothing in
  front. The text goes on arriving into the conversation. The next reply is read from its start: the key that sends
  a message silences nothing of the reply it starts. A plain flag of the reply that runs (`ReplySpeech.Silence`,
  reset by `ReplySpeech.Reset` as each request starts), no timer and no threshold; the window sets it in one place,
  a filter of its thread's key messages that sees every key down for the window, a control in it or a menu of it
  before anything handles it; a held key's repeats are no new press. Words of the reply that the window still holds
  to join (within a third of a second, AX-7.3) are taken back at the key (`AxKitForm.TakeBackWaiting`); what the
  screen reader was already given is the screen reader's to drop, which it does at a key.
- CH-4.5 Stopping: Ctrl+I, axChatCloud's interrupt key since 2026-11-26 (AX-8.18 rule 2; Shift+Escape until then),
  cancels the request at once; what came stays, followed by the line "stopped"; "Stopped" is said, and nothing more of
  the reply. It stops the reply that runs alone: a message that waits goes next (CH-4.1a). Escape in the field is the guard axChatCloud has (it only speaks). A reply stopped before its first words
  takes the message back out of the conversation and into the empty field.
- CH-4.6 The end said when it is not the model's own: "Cut off at the length limit", "The model refused", "Failed:
  <the server's words>"; a failure with the kind's sound (`EventKind.Failed`, the notice's), once, with its words,
  since it comes some time after the message was sent (2026-12-05; until then its words alone). The reply's last
  words close with a mark before the end's words, their own or a full stop: "a vast, deep body. Cut off at the
  length limit" (`ReplySpeech.Closed`, 2026-12-06; a reply cut off mid-sentence ran into them). A limit of requests (429) says how long the server asks to wait, and nothing is sent
  again by itself. A reply that brought no words, whatever its end, takes its message back out of the conversation,
  and the words of the end say where it went (2026-11-30, the second look at C1, L6): "The message is back in the
  field" when the field was empty, and when it held other text, which stays, "The field held other text: the
  message is written out at the end of the conversation", under the line `ChatTranscript.TakenBackLine`. Every reply
  ends, said once (M1): a chunk of another shape gives nothing and never stops the reading; an answer that cannot be
  read at all is "Failed: The server's answer could not be read" (`ChatErrors.Unreadable`, the request's last
  guard, and the window's own when a request ends without an end); a reply whose finish came is finished when the
  connection drops before `[DONE]` (M3).
- CH-4.7 On demand, never spoken by itself: the model, the tokens of the last reply and of the conversation (the
  status key, F8 as in axChatCloud), how long the reply took.
- CH-4.8 A new conversation (Ctrl+N in Session) starts empty on the same connection; Save conversation as text
  writes the conversation as the view shows it. Ctrl+N asks first while the conversation is kept nowhere, and not
  while it is kept (CH-5.3).
- CH-4.9 **Closing with a message not sent asks first** (the maintainer's word of 2026-12-06, for axChatCloud's
  FR-1.7: closing with unsent text "should notify the user ... that there is an unsent message that will not be saved
  between sessions"; and of 2026-12-05, "axchatlocal should have all the same things stabilized"). Alt+F4 (Session,
  Exit) while the message field holds text, also while a page or a question hides it, or while messages wait in the
  queue (CH-4.1a), shows the notice "Close axChatLocal?" in the window, with the buttons of axChatCloud's: Close
  anyway (Enter) and Keep working (Escape), which leaves everything as it was. Its text, a line each
  (`MessageQueue.ClosingText`): the messages that wait ("A message you sent is still waiting for the model. It is not
  saved between sessions: if you close now, it is lost.", or "N messages you sent are still waiting for the model.
  They are not saved between sessions: if you close now, they are lost."); the field's text, in the bundle's words
  (`AxKit.Core/ClosingWords`: "The message field holds a message you have not sent. It is not saved between sessions:
  if you close now, it is lost."); then, when a reply is being written, "The reply that is being written stops."; and
  after an update that waits for a restart, "The updated axChatLocal starts again." Nothing is asked with an empty
  field and no message waiting: a reply alone ends with the window, as the stop key ends it (CH-4.5), and so do a
  download (CH-10.4a, what came kept) and the server axChatLocal started (CH-10.1). Windows' own close and Close all
  windows ask nothing. The question's asking and its buttons are the conversation window's
  (`ConversationForm.AskedBeforeClosing`, shared with the console window since 2026-12-06).

### CH-5 The history and the context

- CH-5.1 The APIs remember nothing between requests: every message is sent with the whole conversation before it,
  as the protocol shapes it, after the connection's system prompt. The system prompt is a field of
  every connection's page (CH-2.1: "Type the system prompt, sent first with every message on this connection; empty
  sends none", several lines, where Enter makes a new line and Ctrl+Enter presses the page's button), saved with the
  connection by that button. A new connection's page, of every kind, starts the field with one plain instruction of
  axKit's own, "You are a helpful assistant. Answer in plain text, briefly and exactly."
  (`Connections.DefaultSystemPrompt`, set by `Connections.Blank`), with no date, no product and no model's name: a
  model sent no system prompt at all may add its maker's long one from its template. It is only the field's first
  value: what the button saves is kept, an emptied field none, and nothing puts it back; a saved connection's page
  and Fill from a saved connection show what is kept; nothing is sent that the field does not show. The prompt is
  kept (`KeptConnection.SystemPrompt`, 32768 characters at most), encrypted for the Windows account: the file
  holds it only as `sealedSystemPrompt`, a DPAPI blob for its own purpose (`UserSecret` with a purpose), never in
  plain text, so never in a `.bad` copy either; one this account cannot read is none. It goes first in every request
  on the connection from the connection the button makes.
- CH-5.2 When the server says the conversation is longer than the model takes, axChatLocal says so in one notice and
  offers to send it again without the oldest exchanges, saying how many would be left out; it never shortens a
  conversation without the user's word. Built (2026-11-30, batch C4): the protocol reads the server's words
  (`OpenAiChat.Overflow`): llama.cpp b12810's `exceed_context_size_error` with `n_prompt_tokens` and `n_ctx`
  (`too-long.http`), its stream's "Context size has been exceeded.", and the OpenAI-compatible services' documented
  forms (the code `context_length_exceeded`, "maximum context length is N tokens", "resulted in M tokens", vLLM's
  "(P in the messages"), which a failure's `ChatEvent` carries as a `ContextOverflow`. A failure of the kind that
  brought no words keeps the message and shows the notice "Too long for the model: send it without the oldest
  exchange?" (or "the 3 oldest exchanges"), its text the server's numbers and how many exchanges would be sent with
  the message, on its confirming answer "Send without the oldest exchange"; No (Escape) puts the message back as any
  reply without words does ("Not sent. The message is back in the field"). How many (`ContextShortening.Count`): an
  exchange is a message and its reply, the message waiting and the system prompt never left out; with the server's
  numbers, the tokens taken as spread over the text sent by its characters, as few of the oldest exchanges still
  sent as leave a quarter of the model's context for the reply; when no number of them leaves that quarter but
  leaving out every one fits the whole context, every one, and the offer says "Even so, the model will have little
  room to reply: its reply may be cut off at the length limit" (the second look at C4b, M-b,
  `ContextShortening.LittleRoom`); none when even leaving out every one would not fit the whole context, a prompt
  that reaches the context size counting as not fitting, since llama.cpp refuses it (the second look at C4, M3: only
  what can fit is offered; the bound exclusive since the second look at C4c, L1); without numbers, the oldest one, and the offer comes
  again if the server still refuses. With a system prompt the offer says it is sent always ("..., after the
  connection's system prompt, which is always sent"). With nothing to leave out, or nothing that can fit, the
  failure says "The message alone is longer than the model takes: nothing earlier is left to leave out" (or "...:
  even without every earlier exchange"), with a system prompt "The system prompt and the message are longer than the
  model takes: ... The system prompt is always sent: Session, Change a saved connection changes it"
  (`ContextShortening.NothingFits`).
  The server's words are taken only in the forms named (L7): a type or a code that says so, or a message that begins
  as llama.cpp's or the services' do, ASCII digits, a number past an int none. Accepted,
  the exchanges are marked (`Turn.LeftOut`), never sent again, stay in the conversation with " (not sent)" at the end
  of their two markers and a line of axChatLocal's own ("Exchange 1 is left out of what is sent from now on, so that the
  conversation fits the model; it stays here, marked not sent"), are kept so in the kept file, and the message goes
  again in an exchange block of its own; the failed one stays with its Failed line.
- CH-5.3 **Kept conversations** (`KeptConversations`; local-system.md D1, D4). **Off until turned on** (decided
  2026-11-25): while Options, Conversations, Keep conversations is off nothing of a conversation is written anywhere (Save
  conversation as text stays the user's own act). While it is on, each conversation is one file in
  `Documents\axKit\axChatLocal\conversations`, **encrypted whole** for the Windows account (DPAPI through `UserSecret`, for
  the purpose `KeptConversations.Purpose`), never plain JSON on disk, **named by its date and time and a number**
  (`2026-11-30 1612 1.axchatlocal`, the minute the first message went; ASCII digits alone), never by a word of it, since a
  file's name is no secret. Inside the encrypted file: the turns (the exchanges left out marked) and the names of the
  connection, the dialect and the model; never a key or an address. axChatLocal was never released with another form of
  this file, and reads no other (no migration; the maintainer's decision of 2026-12-02). The conversation is written
  after each reply and when exchanges are left out, off the window's thread, one write after another; the window's
  close waits for the last write two seconds at most, and one still unfinished then is said in the log in fixed
  words. A new file takes its name in one step, written whole beside its place and moved there only where no file has
  that name (a move that never replaces), the next number otherwise, so that two windows never take one name. *A file
  opened in two windows is simply opened in both: the last save wins. A kept file has one temporary name, its own
  with `.tmp` after it, which every write of it writes over; of two windows saving one conversation at the same
  instant one save can fail, and says so.* Each later write replaces the file only while
  it is there (Windows' replace), and when it is gone, removed in another window, outside axChatLocal or for its age, the
  conversation is no longer kept, "The conversation is no longer kept, since its file is gone: ...", and the file is
  never made again; a write that fails after Ctrl+N is said with the conversation's date; a removal waits for the
  writes before it. Turning it on
  keeps the conversation shown at once ("Conversations kept, encrypted for your Windows account, for a month: Session,
  Open a conversation brings one back"); turning it off writes nothing more and leaves what is kept ("Conversations
  not kept from now on; those kept stay until you remove them or they are older than a month"). A write that fails is
  said once, with the failure's sound as a failed reply has it (CH-4.6; since 2026-12-06, until then its words
  alone), and written as a line of axChatLocal's own, never logged with its words. *Session, Open a conversation*: an
  `AxKitList` in the field's place, "Open a conversation, Delete removes one", the kept ones newest first, each by its
  date and its first words ("30 November 2026, 16:12: Name three colours"), decrypted only for the list, off the
  window's thread; one this account cannot read says so and cannot be opened. Enter opens it where it ended, in
  place of the conversation shown (after the question "Open it in place of this conversation?" when that one is kept
  nowhere): a line naming it and the connection it was held on ("The conversation of ..., held on <connection's
  name>, model ..."), the caution for the model that wrote its replies (CH-6.1), its exchanges; then, connected, the
  line "It goes on with <dialect> at <host>, model ..." with that connection's caution and "Opened the conversation
  of ..., N exchanges; it goes on with <host>, model ...", with no question (CH-2.4a); not connected, "...; Session,
  Saved connections connects". A connection is never opened by itself (a conversation opened goes on in the same file). *A
  reply and an opening never overlap*: Open a conversation, Enter on one, and the opening's last step are each
  refused while a reply is coming ("A reply is still coming: Ctrl+I stops it first"); while an opening is read a
  message is refused ("A kept conversation is being opened: the message stays in the field"), and so are a second
  opening ("A kept conversation is being opened already") and Ctrl+N ("A kept conversation is being opened: a new
  conversation waits until it is shown"); a reply is added only to the conversation it was asked in
  (`Conversation.Identity`): a conversation cleared under a reply stops it, and its end adds and keeps nothing ("The
  reply to the conversation before ended; it is not part of this one"). Turning keeping on while the conversation
  shown was removed says that it is not kept again, from the next conversation on. Delete asks "Remove this kept
  conversation?" on Keep it (a removal cannot be undone); Remove it deletes the file, the list stays without it or
  closes when none is left, and the conversation shown, when it was that one, is no longer kept. Ctrl+N starts a new
  conversation without its question while the one shown is kept ("New conversation; the one before is kept"), and
  CH-2.4a's question says it stays kept. *Retention* (D4): one setting, Options, Conversations, Keep conversations for (a week, a
  month, a year, until removed; a month at first), a list in the field's place; at axChatLocal's start the kept files last
  written longer ago are removed, said once and written as a line ("2 kept conversations older than a month were
  removed"), each with its own temporary file. Nothing is removed by age at a start whose settings could not be read,
  or were read but for some values, a retention that is no kind among them (`KeptConversations.Expired`, bundle
  AX-5.3; the closing look at 95773473: the default, a month, would delete what a year or until removed keeps); the
  next start that reads them removes by their value. A `keepConversationsFor` not understood (a number, or a name this
  version does not have) is read as until removed, and reported as not understood like any value (`ChatSettings.KeepForReader`),
  so that a change of another setting written to the file afterwards writes "until removed", never the shorter month
  (the second look, LOW, 2026-12-02). Only files named as kept conversations, and each one's own
  temporary file, are ever listed, opened or removed.

### CH-6 What the model wrote says so (AX-11.12, root rule 11)

- CH-6.1 The first time a connection is used, and in the F1 text, the caution of `AxKit.Core/AiCaution.Written`: the
  replies are a model's, can be wrong, and axKit checked nothing of them. Built as `AiCaution.Replies`, written by
  `ChatTranscript.AddCaution` at every connection to a model the conversation has no caution for, and again after
  Ctrl+N's new conversation and CH-2.4a's, so that the conversation and its saved text always carry it (2026-11-30,
  the second look at C1, L1; until then it was written once a window).
- CH-6.2 A reply's code is text: nothing in a reply is run, opened or sent anywhere by axChatLocal; copying it is the
  user's act.
- CH-6.3 A tool call the model asks for (`ToolCallAsked`) is shown as a line, "The model asked to use <tool>; axChatLocal
  runs no tools", and the turn ends there (CH-D6). Tools are a later version, designed with their caution from the
  start, never a default.

### CH-7 The network and the key (root rule 8, AX-11.11)

- CH-7.1 axChatLocal is the third and the fourth of the four places where axKit's own code makes network requests
  (after the updater and the report sender). The third: to the address of the connection the user chose, and nowhere
  else. The fourth: Download the model (CH-10.4a), one pinned file over HTTPS from Hugging Face, only when the user
  presses it and says yes; this section and CH-7.2 are the chat's, CH-10.4a holds the download's own rules. No request
  of the chat is made before Go, and none
  while the window is idle. Since batch C2 (2026-11-30) "Go" includes the opening of a saved connection (at the
  start, the one used last, CH-1.3, or from Session, Saved connections) and the Session commands that ask the server (Choose the model, Models, a load or an
  unload, whose end is watched once a second until it comes); the server axChatLocal starts is asked for its health every
  half second until it answers, then once for its models without the key, which it must refuse (CH-10.1, CH-10.6). Every request is the one HTTP client's (`AxKit.Core/AxKitHttp`) and carries its
  `Outside call` comment (B-17). `PRIVACY.md`, `README.md`, `docs/axKit/README.md`, `SECURITY.md`, AX-11.11 and
  `tools/outside-calls.ps1`'s tables change in the build's first commit that makes a request.
- CH-7.2 **This computer and the local network alone, and plain http to this computer alone** (the maintainer's
  decisions of 2026-12-02; `AddressRule`). *Where*: an address is taken only when it is this computer or the local
  network: 127.0.0.0/8, ::1, `localhost`, 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, 169.254.0.0/16, fc00::/7
  and 100.64.0.0/10 (the carrier range, which Tailscale gives the computers of a tailnet); not the IPv6 link-local
  range fe80::/10, whose addresses lose their zone on the way and are then not reached reliably: typed in numbers
  such an address is refused with words of its own ("A link-local address is not taken: use the server's other
  address"), among the addresses of a name it is left out, never connected to and no reason to refuse the name (a
  `.local` name often has one beside its others), and a name left with such addresses alone is refused with the same
  words. A name (a
  `.local` name, a Tailscale name, a host name) is taken only when **every** other address it resolves to is in those
  ranges. Every other address is refused before anything is sent, with: "axChatLocal reaches this computer and your local
  network alone: <host> is not on it." *How*: plain `http://` is taken only when every address of the host is this
  computer's loopback (127.0.0.0/8, ::1, `localhost`), a path with no wire. Every other server, the local network's
  ranges and a name that resolves into them (Tailscale's among them), needs `https://` with a certificate Windows
  itself trusts, and plain http to it is refused before anything is sent, with: "axChatLocal speaks plain http to this
  computer alone: <host> is on your network, so it needs https." An https server's certificate is Windows' own to
  verify (the default handler): one Windows does not verify fails the connection with Windows' words, with no
  question and no pin; axChatLocal has no certificate of its own. For that verdict Windows fetches nothing from an address
  the certificate names: a missing issuer's certificate is not downloaded and revocation is not asked
  (`AxKitHttp.ForChat`; `AxKitHttpTests`), since those addresses are the server's to choose and not the rule's;
  a root certificate this computer does not have yet is not fetched either. *When*: an address written in numbers is judged as it is
  typed (the page says the refusal, the focus in the address); a name is asked of Windows' resolver as each
  connection is made, and there alone, and a name the rule refuses comes back from the connection in the rule's own
  words (`AddressRule.AddressesFor`, which the window's client asks in its connect step with
  the request's scheme, so that no request connects to an address the rule did not take for that scheme at that
  moment: a plain http request never connects to an address that is not the loopback). An address is always typed
  with its scheme (the maintainer's decision of 2026-12-02): a text without `http://` or `https://` in front, a
  scheme mistyped among them (`http:/name`, `https:name`), is refused with "Type the address with http:// or https://
  in front, such as http://127.0.0.1:9931", and no scheme is guessed and nothing looked up; an address
  with a name and password, a query or a fragment is refused; one with a path is kept (a server's `/api`). The server
  axChatLocal starts is reached over plain http on 127.0.0.1 (CH-10.1). No proxy is ever used (every address is local),
  no redirect is followed, so that no request goes to an address the user did not give, and no cookie a server sets
  is kept or sent back (`AxKitHttp.ForChat`, one client a window).
- CH-7.3 The key is kept for the Windows account alone (`AxKit.Core/UserSecret`, DPAPI), in a file of its own per
  address, never in a settings file or a saved connection, never written to the log, never shown again, and never in a report
  (F4) or Copy diagnostics. The key field of a running server's page has one fixed name, whatever the address ("Type
  the server's key, or leave it empty for a key kept for this address or a server without one"), so that nothing on
  the page changes under the user (CH-2.1); an empty field uses the key kept for the address, if any. Go reads the
  key, keeps a new one once the server took it and forgets a refused one off the window's thread, as Forget the kept
  key does (root rule 3). A key is forgotten with its connection: when a saved connection is deleted, replaced or
  saved at another address, and no saved connection has its old address any more, that address's key is forgotten,
  off the window's thread, and the words say so (CH-2.1; `Connections.KeyLeftBehind`), so that no key stays on disk
  with no command that reaches it.
- CH-7.4 The log holds numbers and fixed words only (a status code, a duration, a count of tokens), never a message,
  a reply, an address's path or query, or a key.
- CH-7.5 **Nothing of the conversation leaves the window by axKit's own means** (`local-system.md` D1, D2; 2026-11-30,
  the second look at C1, H1, which found its replies in the recent actions and so in a report's fuller form and in
  AI help's context): axChatLocal is a sensitive app, as axPass and axClip are (`Holds` in `Dispatch.Apps`,
  docs/axKit/mcp.md MC-4.6; until 2026-12-03 a row of the apps that were never read). Its window records no
  announcement in its recent actions, only its commands and the titles of its notices (RP-4.2); serves no pipe to
  axKit Tools, which never list, read or run anything in it, but while the user has opened it to them, in it, with
  Session, Open this window to axKit Tools (W, since Start the server has the T), until the user chooses Session,
  Close this window to axKit Tools (W) or the window closes (no tool opens axChatLocal, no file or action for all apps
  opens its door, and no AI tool drafts a report in it; the two items were in the axKit menu's axKit Tools until the
  second look at 15d63a62, which holds one item in their place now, This app is sensitive: its door to axKit Tools
  is in the Session menu, saying that and nothing else); refuses AI help, Shift+F1
  and every other ask, with "AI help is not offered in axChatLocal: what this window holds stays on this computer"
  (ai-help.md AH-1.5); and its report form says "Nothing of the conversation is in this report: axChatLocal adds its
  commands and the titles of its notices alone." as it opens. `PrivateWindowsTests` keeps the next app of the kind
  from being missed.

### CH-8 Menus, keys, texts, settings

- CH-8.1 The bundle's menus (AX-9.1): Session, Context, Options, Window, axKit, Help. Session: Saved connections (a
  submenu that connects to one at once), A new connection, Change a saved connection (CH-2.1: where every connection is
  made, changed and deleted), Choose the model, New conversation, Open a
  conversation, Save conversation as text, Forget the kept key; then the server axChatLocal starts (CH-10): Start the
  server, Stop the server, Models, Safety, on F7, the bundle's read in full, and Block the server's traffic (both
  CH-10.6); then Exit. Options (the maintainer's word of 2026-12-05: "the axchatlocal options menu needs to be made
  simple to match axchatcloud"): axChatCloud's submenus in its order and under its names, each item the conversation
  window's own where axChatCloud's is (`ConversationForm.Signals.cs`, over the shared `SignalSettings`), then
  axChatLocal's own, then the bundle's:
  - Sounds: Chimes: ready, sent, replying, done (the switch of the four chimes, asked before each is raised, as
    axChatCloud asks; on at first); Background music while a reply is on its way (on at first, as it played before it
    had a switch; Ctrl+M anywhere, axChatCloud's music key). No ticks: axChatLocal plays none for a line.
  - Speech: Speak replies: none, first lines, all lines (CH-4.4; all lines at first).
  - Announcements: "Queued" after a message that waits its turn (CH-4.1a; on at first). axChatCloud's other words
    have no counterpart here: a message that goes at once has its sound and no word, no "Responding" is said, and the
    connection's words ("Connected to ...", in place of axChatCloud's "Ready") are the answer to the user's own
    command, never silenced.
  - When the reply is done: Announce "Done" (on at first), Flash the taskbar button (on at first), Louder alert when
    the window is in the background (off at first): the conversation window's one signal of a turn's end, which plays
    the done chime, or the louder alert in its place while the window is in the background, and flashes the button.
    The words of an end that is not "Done" (the length limit, a refusal, a tool call, no reply, Stopped, a failure) are
    always said.
  - Conversations, axChatLocal's own: Show the model's thinking (CH-4.3), Keep conversations (a check item) and Keep
    conversations for (CH-5.3).
  - Text, General (hidden while it holds nothing), Developer, the bundle's.
  Delete in Open a conversation's list is `AxChatLocalKeys.RemoveKept`. The
  server program, the model folder and the context size are fields of a llama.cpp connection's page, with their
  pickers and Install llama.cpp now there, and no command of their own.
- CH-8.2 Every key in `AxChatLocalKeys`, one table (AX-8); the conversation's keys are the conversation window's own and
  the same as axChatCloud's wherever they do the same thing.
- CH-8.3 Settings in `%APPDATA%\AxKit\axChatLocal.json`: the saved connections (`connections`, CH-2.4: by title, with
  the kind, the kind of server, the address, the server program, the model folder and the context size
  (`contextSize`), the model and the sealed system
  prompt), the connection used last (`lastConnection`), how many models the router keeps loaded (`modelsMax`, CH-10),
  and the options of CH-8.1: the sounds and the signals under axChatCloud's names (`soundOnBell`, `workingMusic`,
  `flashTaskbar`, `backgroundAlert`), Speak replies (`replySpeech`: `none`, `firstLines`, `all`), "Queued"
  (`announceQueued`), "Done" (`announceDone`), and `showThinking`, `keepConversations` and `keepConversationsFor` as
  before. Until 2026-12-05 Speak replies was a switch, `speakReplies`: a file that holds it is read with its off as
  `none` and its on as the choice it holds, and the next change writes it no more (`ChatSettings`, `ChatTests`); every
  other value of an existing file keeps its name. The keys and the conversations
  elsewhere, as above. Nothing else of a connection is a setting of its own: a connection's page is the one place it
  is changed.

### CH-9 Tests

- CH-9.1 Each protocol is tested from recordings of the real stream of a real server (llama.cpp's first), kept under
  `tests/fixtures/chat/<protocol>`, recorded with a key never written into them and read for personal data before
  they are committed (rule 6): the requests it makes for a conversation, each stream read into axChatLocal's events,
  the errors.
- CH-9.2 Window scripts on the hidden desktop against a stand-in server of the runner's own on this computer, which
  plays a recorded stream: connect, a reply heard, stop, a failure, a kept connection; the live check against a real
  llama.cpp server joins `tools/upstream.ps1` as llama.cpp's entry. Built (2026-11-30): the recordings are
  `tests/fixtures/chat/openai-chat` (llama-server b12810, recorded with `tools/ChatRecord`, its README); the stand-in
  is the runner's (`tools/AxAutomate/ChatStandIn.cs`), asked for by a script's header line `# Chat stand-in: <port>`,
  a listener on 127.0.0.1 for the script's time alone that answers with the recordings byte for byte in their
  timing, chosen by the address the script types (`http://127.0.0.1:<port>/<models recording>/<reply recording>`,
  plain http; the stand-in of llama-server answers over plain http too, and ends at its start with code 4 for a file
  `stand-in-exit` in the model folder);
  the scripts are `tests/scripts/axChatLocal` 01 to 04. The entry in `tools/upstream.ps1` waits for stage 3 (the launcher).
  Batch C2 (2026-11-30): the router's recordings are `tests/fixtures/chat/llama-router` (b12810 started as axChatLocal
  starts it, its `--help` among them); the chat stand-in answers an address under `/router` as the router does, with
  the state a load and an unload change (`tools/LlamaStandIn/RouterState.cs`); the stand-in of llama-server itself is
  `tools/LlamaStandIn`, built beside the runner, whose path a script with the header line `# Llama stand-in` writes
  into axChatLocal's settings: started by axChatLocal, it writes the arguments, the environment's `HF_` and `LLAMA_` names
  and the preset to a file the script compares, and answers with the recordings, so that no script
  starts the real server; while such a script plays the runner plants an `HF_TOKEN` and a `LLAMA_ARG_HOST` of no
  worth in the windows' environment, which the launcher must leave out. Scripts 05 (start and stop the server), 06
  (list and load a model), 07 (a kept connection opened by name) and 08 (choose the model). Batch C3 (2026-11-30): the
  stand-in reads its key from `LLAMA_API_KEY` and writes whether its environment held any other name of llama.cpp's,
  Hugging Face's or ggml's or a proxy's (the runner plants `GGML_BACKEND_PATH` too) and whether its working folder is
  its own; it finds the recordings through a file the runner writes beside it, since the server gets no name outside
  the launcher's list. Batch C4 (2026-11-30): a reply of several
  recordings joined by `+` in the address (`/models/reply-short+too-long+reply-short`) answers the address's chat
  requests in turn, the last for every one after it; scripts 10 (Keep conversations turned on, a reply kept in a file
  that holds no word of it, Open a conversation lists it and goes on, Delete with its question) and 11 (the
  shortening offered from the recording `too-long`, accepted, declined, and with nothing to leave out). The kept files
  of a script are in its own home's `Documents\axKit`. The commands of CH-2.1: script 01 takes a new
  connection's two steps at a first start to a running server, Fill from a saved connection disabled, connects again
  from Session, Saved connections, and goes back with Escape one step at a time; 07 opens a saved connection by its
  title, from the menu and from the command palette, opens one's page filled from it with its title in the heading,
  restores an edit, saves a system prompt with Save without connecting, fills a new connection from a saved one, asks
  before it replaces one of its title (Continue editing, then Replace it), and deletes one; 12 fills a new llama.cpp
  connection from a saved one, starts the server with its button and ends connected, the message field taking typing,
  then hears a start refused from the menu and a page come back with the reason. A script gives its saved connections
  in the settings it writes, a llama.cpp one with the stand-in's path. 2026-12-05: script 13 presses a key during a
  long reply and refuses the words that come after it, the end still said and the next reply heard (CH-4.4); 14 sends
  two messages during one long reply ("Queued" twice, the status bar's count), each then taken and answered in order,
  stops a reply with one waiting, is refused Ctrl+N with one waiting, and declines the offer of CH-5.2 with one
  waiting behind the message, both back in the field (CH-4.1a). The unit tests of the rule and the queue are
  `ReplySpeechTests` and `MessageQueueTests`. The checks test what the user hears (2026-12-05): axChatLocal's core set
  in `docs/axKit/core-set.json` (connect, a reply and Done, stop, a message queued and taken, a key that ends the
  reading, a failed reply, another saved connection, a page saved), its scripts asserting each sound as a sound;
  script 16 plays the queue and the key to their rest with every sound, a reply that fails while messages wait (the
  failure's sound), the length limit's end and a close while a reply comes; 17 the music key, "Queued" off, Speak
  replies first lines, the thinking's switch and a conversation that cannot be kept. The NVDA scripts
  `tests/nvda-scripts/axChatLocal-*.txt` play the core flows with NVDA listening.

### CH-10 The llama.cpp server axChatLocal starts (batch C2, 2026-11-30; `local-system.md` section 4)

- CH-10.1 **The launcher.** llama.cpp is an outside program the user installs, by hand or with the page's Install
  llama.cpp now (CH-10.1a); its program (`llama-server.exe`) and
  the folder of model files are fields of a llama.cpp connection's page (CH-2.1), typed or chosen with its buttons
  Choose the server program (the Windows file picker) and Choose the model folder (the folder picker); the model in
  that folder is the user's own or the one the page's Download the model brings (CH-10.4a). A program that
  is not an `.exe` is refused, since a script's arguments would be read again by a command interpreter. The page's
  button Start the server and connect saves the connection through the settings door, so that nothing of it is ever
  saved for axKit Tools (docs/axKit/mcp.md MC-7.0), then starts the server of that connection. Session, Start the
  server starts the connection used last when it is llama.cpp's, else the first llama.cpp connection, else opens a new
  llama.cpp connection's page. One server runs at a time: a start for another connection while one runs is refused,
  "llama.cpp's server runs for the connection <title>: Session, Stop the server first", on the page that asked (from
  the menu, a refusal alone); a page that saved another program or model folder under the running server's title
  (a replace) brings its page back too, "llama.cpp's server runs as it was started: Session, Stop the server first",
  since the server running is not the one it asked for (another program, model folder or context size). A start that comes to nothing (the program or the folder not there, "No program is at
  the server program's path. Install llama.cpp now, on this page, installs it", the same sentence after "No server
  program is given", "No folder is at the model folder's path"; a refusal of the program's options; a server
  stopped at a check; its model list failed) brings the connection's page back, titled "Not started", its text the
  reason. A server that ends by itself is said, "llama.cpp's server ended by itself, <code>. Session, Start the server
  starts it again", with "Not connected: Session, Saved connections or A new connection connects" after it when no
  connection is left. Stop the server ends a program and its model processes; since round 2 of the lock-down (2026-12-03) it
  is never run by an AI tool at all (MC-4.6), and neither is Forget the kept key: only the user stops the server or
  forgets a key. A tool's run of Send asks first and names the message it would send (MC-7.3a), and Quote this line
  into the message is asked as an act, since it puts text in the field that the next Enter sends.
  Start the server starts it as a child with exactly `--host 127.0.0.1 --port <a free port> --cors-origins
  localhost --no-ui --offline --models-dir <the model folder> --models-preset <axChatLocal's preset> --models-max <n>`
  (`LlamaServer.Arguments`; `n` is the settings' `modelsMax`, from 1 to 16, 1 at first on a computer of 7 GB: the
  router unloads the model used least long ago to load another; never 0, which the router reads as no limit) and never
  `-hf`, `-mu`, `-dr` and their kin, a `--*-default` preset, `--connect`, `--tools`, `--agent`, `--ui`, any MCP option,
  `--api-key` or `--api-key-file`: the eight options of `LlamaServer.Arguments` are the list, held exactly by
  `LauncherTests`. **The start is plain** (the maintainer's decision of
  2026-12-02; `ServerProcess`): an ordinary process start with the arguments handed over one by one, never one
  command line; nothing asks about the program's files, and nothing asks again because a file changed. Its working
  folder is the program's own folder, for its help and its start alike: ggml loads its backend libraries from the
  working folder, so never the model folder. Its environment is a fixed list of the window's names alone,
  `NUMBER_OF_PROCESSORS`, `SystemDrive`, `SystemRoot`, `TEMP`, `TMP`, `USERPROFILE` (b12810's router does not start
  without it: "Failed to determine HF cache directory", tried by hand on 2026-11-30), `windir` and `PROCESSOR_*`, so
  that no token, download address, library path (`GGML_BACKEND_PATH`), proxy, certificate, profile folder of settings
  (`APPDATA`, `LOCALAPPDATA`) or option of llama.cpp's comes in by it, a `PATH` of Windows' own folders alone,
  `%SystemRoot%\System32;%SystemRoot%`, never the user's (a GPU build's libraries belong in the program's folder), and
  the key (`LlamaServer.Environment`); its `--help` gets the same names without the key, and runs in a Windows job of
  its own under its time limit (`LlamaServer.CleanEnvironment`). The key in the environment is never on disk; a
  program of the same Windows account can read a process's environment as it can its command line, so the key keeps
  out other accounts and what cannot read the server's process, not a program of this account (AX-11.13). The port is
  free in Windows' tables, of the dynamic range 49152 to 65535. The key is a new random one for each start, kept in
  the window's memory alone and handed to the server in its environment as `LLAMA_API_KEY` (in b12810's help,
  `--api-key`'s variable), never on its command line and never in a file: the router hands its environment to the
  model processes it starts, which then refuse a caller without the key too (tried with b12810: 401 without it). A
  build whose help does not name `LLAMA_API_KEY` is refused with why. The server runs in a Windows job
  (`AxKit.Core/ChildJob`; where Windows gives none, or the server cannot be put into it, it is stopped and the start
  refused with why) with no window and its output unread: it and every model process end with the window, at
  Session, Stop the server ("llama.cpp's server is stopped"), and when axKit ends however it ends. A server that ends
  by itself is said, "llama.cpp's server ended by itself, code <n>. Session, Start the server starts it again" (a
  library it did not find as that, with no window of Windows' own), and a connection to it is gone. Once it answers
  (`GET /health`, within 120 seconds, else it is stopped and that is said), **two checks before its key goes to it**,
  each stopping the server with words, written into the conversation, when it fails: its port listens on this
  computer alone, by Windows' own table of listening ports (every listener on the port is 127.0.0.1 or ::1, and there
  is one; "llama.cpp's server was stopped: its port does not listen on this computer alone (127.0.0.1)"; when
  Windows does not give its table, the server is stopped as well, "llama.cpp's server was stopped: Windows did not
  let axChatLocal read whether its port listens on this computer alone"), and a
  request without the key is refused ("llama.cpp's server was stopped before its key was sent: it did not refuse a
  request without the key"). Then axChatLocal connects to it as Go connects, with its key, over plain http on 127.0.0.1,
  and keeps the chat model with the saved connection it started for (CH-2.4). The start is an `Outside call, program,
  llama-server` (`outside-calls.md`).
- CH-10.1a **Install llama.cpp now** (the maintainer's ask of 2026-12-04: "when a user starts axchatlocal without
  llamacpp installed they should be prompted with the installation"; the bundle's one way for a missing program,
  AX-2.9). The page of llama.cpp has the button "Install llama.cpp now" (Alt+I) after Choose the server program, in
  every mode (New, Change, and the page "Not started", whose reason, when the program is missing, ends "Install
  llama.cpp now, on this page, installs it"). It is always enabled, never the page's own button, and acts only when
  pressed: nothing is looked for or installed at the window's start or as the page opens. Pressed, winget's folder of
  portable packages is read, off the window's thread (`LlamaInstall.ServerIn`): `llama-server.exe` directly inside
  the one folder of `%LOCALAPPDATA%\Microsoft\WinGet\Packages` whose name starts `ggml.llamacpp_` (winget's id and the
  underscore that ends it, so `ggml.llamacpp2_...` is another package) and holds it; no search of the PATH or of another
  folder, no folder below, a package folder or a program that is a link (reparse point) passed over, and two such
  folders that both hold the program are none, since none is better than a guess. Found: nothing is installed, the
  server program's field takes the path, "llama.cpp is already on this computer. The server program's field holds its
  path." Not found: the page closes for the bundle's install of `ggml.llamacpp` (`ProgramInstall.LlamaCpp`, its
  consent "Before axChatLocal installs llama.cpp", its progress notice, which says "It installs for your account only.
  Windows asks for an administrator's yes only when Microsoft's Visual C++ runtime, which llama.cpp needs, is not yet
  on this computer: then choose Yes.", its failure notice), with what was typed kept. When the install ends well the
  page comes back on the button, where a picker's button leaves the focus, with the path in the field, "The server
  program's field holds the path of llama.cpp's server."; when winget left its package folder but no server
  axChatLocal can take there (the layout is winget's documented one, not yet seen on a real install), with the field
  as it was, "axChatLocal did not find llama-server.exe where winget put llama.cpp: press Choose the server program to
  choose it.", and the log a line in fixed words. Not now, the download page opened for want of winget, and the
  failure notice's Close bring the page back as it was typed, on the button. While the user is in another notice
  when the install ends, the page is not put over it: the words are said alone. winget gives its newest build, which
  the option check of CH-10.2 still holds to the options axChatLocal passes. A tool of axKit Tools never presses the
  button: a page is a form in a notice, where no tool's command runs (MC-D3) and a tool only moves the focus to a field
  (MC-7.10), and axChatLocal is a sensitive app (MC-4.6).
- CH-10.2 **The option check.** Before each start the program's `--help` is read once (15 seconds at most) and the
  start refused, with the reason in a notice "Not started", when an option axChatLocal passes is not in it: "This
  llama-server does not know the option --x, which axChatLocal starts it with to keep it on this computer. axChatLocal was
  tested with build b12810; a build of that age or newer is needed" (`LlamaServer.Missing`, tested against the help
  of b12810). The other refusals, each on the connection's page "Not started": no program, a program or a folder not at
  its path, no free port, the ports in use not read from Windows.
- CH-10.3 **Model management** (Session, Models), at any connection to llama.cpp's router: the models of
  `GET /models` in the field's place, each with its state ("not loaded", "loading", "loaded", "idle" (the router's `sleeping`), "failed to
  load"), the model of the conversation selected; Enter on one offers "Load it" (or "Unload it" for one loaded,
  loading or idle) and "Use it in this conversation" (CH-2.5). Load and Unload are `POST /models/load` and
  `POST /models/unload` with `{"model": ...}`; "Loading <model>" is said at once, then the list is asked once a second
  until "<model> is loaded" (ten minutes at most) or "<model> could not be loaded: the server's process for it ended
  with an error" (the router's `failed: true`); the router's refusals in its words ("model is already running", "The
  server has no model of that name"). A server without model management says "This server has no model management:
  only llama.cpp's server started without a model, as axChatLocal starts it, has one". axKit's code never calls the
  router's `POST /models` (it downloads, and by b12810's source does not honour `--offline`, `local-system.md` 9.1)
  or `DELETE /models`: `RouterTests` reads every source of `src` for a DELETE and for any path of `/models` outside
  `RouterModels` and `OpenAiChat`, and holds every request of `RouterRun` to the four it may make.
- CH-10.4 **The preset** (`--models-preset`) is written by axChatLocal at each start from the user's choices, never by
  hand (`ModelPreset`, `%APPDATA%\AxKit\axChatLocal-models.ini`): `version = 1` and a section for the chat model, named as
  the router names its file so that the router lists it once, with `model = <its file>`, `load-on-startup = true`,
  `ctx-size = <the connection's context size>` and `parallel = 1` (one user, one conversation). With no context size
  named, llama-server fitted one to the memory with four slots and the model process took 6.4 GB of a computer of
  7 GB; with 8192 and one slot, 2.5 GB (measured 2026-12-05). The context size is the connection's own (CH-2.1,
  `KeptConnection.ContextSize`, 1024 to 262144; a connection saved before it was kept, and a value of the file out of
  those bounds, is 8192); a changed one counts from the server's next start, as a changed program or folder does.
  The chat model is the model last chosen on the connection's server (at its connection or Choose the model), kept
  with the saved connection. No
  other key is ever written, the two numbers are written by the code as numbers alone, and a name or a file with a
  line end, a bracket, an equals sign or a semicolon is refused.
- CH-10.4a **Download the model** (`ModelDownload`, the window's `ChatForm.Download.cs`): the fourth place where
  axKit's own code makes network requests (root rule 8, AX-11.11), and the one way axKit gets a model; a model put into
  the folder by hand is taken as before.
  - *The model* is one file, pinned in the code (`ModelDownload.Ministral`): Ministral 3 3B, by Mistral AI, the file
    `Ministral-3-3B-Instruct-2512-Q4_K_M.gguf` of the repository `mistralai/Ministral-3-3B-Instruct-2512-GGUF` at the
    commit `eb599d408350ea2bb60452cb86be7c7b2fc28227`, 2,147,023,008 bytes, SHA-256
    `9ed150d4367e68df0ac8e1540f6ddc65b42d0ee26378329d1ecbca60f93fc5f8`, its licence Apache 2.0, its maker's page
    `https://huggingface.co/mistralai/Ministral-3-3B-Instruct-2512-GGUF`, which adds that the model must not be used to
    violate a third party's rights. Its address is
    `https://huggingface.co/<repository>/resolve/<commit>/<file>`. Another model is a change of the pin, its
    length and checksum read from the maker's repository, with this section.
  - *The button*: "Download the model Ministral 3 3B" (Alt+M) on the page of llama.cpp, after Choose the model folder,
    in every mode; never the page's own button; nothing is looked at or asked of any host before it is pressed. Pressed,
    the model folder's field is judged as the start judges it (`LlamaServer.FolderTypedProblem`: a whole path on a
    drive of this computer, never a share) and then found on the disk off the window's thread, in the start's words
    ("No folder is at the model folder's path"), the page staying; an empty field means the folder `Models` in
    `Documents\axKit` (AX-5.11, `ModelDownload.DefaultFolder`), made only after the yes. While a download runs, a
    second press is refused, "The model is being downloaded already".
  - *The question*, every time, in the page's place (the page's typing kept), titled "Download the model Ministral 3
    3B?": "axChatLocal downloads one file: the model Ministral 3 3B, by Mistral AI, 2.1 GB. It comes from its maker's
    page on Hugging Face, <page>: from huggingface.co and the Hugging Face download host it sends on to, under hf.co.
    It comes over HTTPS, with no sign-in. Nothing of yours is sent but the request itself. It goes into the folder
    <folder>[, which axChatLocal makes for it]. Its licence is Apache 2.0. Mistral AI's page adds that the model must
    not be used to violate a third party's rights. axKit keeps the file only when it matches the checksum written into
    axKit; a file that does not is deleted. It can take long. Cancel stops it and keeps what came; Download the model
    goes on from there." Its answers: "Not now" first, Enter's and Escape's, which brings the page back on the button
    as it was typed, "Not downloaded" (Cancelled); then "Download".
  - *The progress*: a notice "Downloading Ministral 3 3B" with a progress bar, as the updater's: "Ministral 3 3B,
    2.1 GB, is coming from Hugging Face into <folder>; the progress bar shows how far it is. Cancel stops it and keeps
    what came; Download the model goes on from there.", and one button, Cancel (Enter and Escape), which stops it at
    once. Once all of it came, the text changes once, "All of Ministral 3 3B came. axChatLocal is checking the file
    against the checksum written into axKit; this takes some seconds. Cancel stops the check and keeps the file;
    Download the model checks it again.", and "All of it came. Checking the file" is said (Busy).
  - *The end*, one message each (`ModelDownload.Words`): downloaded and checked, already there, or stopped, the page
    back on the button with the folder in the model folder's field and the words said ("Ministral 3 3B is downloaded and
    checked, in <folder>. The model folder's field holds that folder: Start the server and connect is the next step."
    (Done); "... is already in <folder>, and it matches the checksum written into axKit: nothing was downloaded."
    (Done); "The download is stopped. What came is kept: Download the model goes on from there." (Cancelled)); any
    other end in a notice "Ministral 3 3B not downloaded" (Failed) whose words say what happened and what to do, and,
    where Hugging Face's answer was refused or the file did not match the checksum, the page for a download by hand
    ("Or download the file <file> by hand from its page, <page>, into the model folder."), its Close bringing the
    page back as it was typed. While the
    user is in another notice when it ends, the words are said alone.
  - *The rules*, each held by a test of `ModelDownloadTests` (the client's by `AxKitHttpTests`; none contacts a host):
    1. One client, `AxKitHttp.ForModelDownload`, through the network door: no redirect followed by itself, no cookie,
       no credentials, no proxy, no activity headers, no time limit of its own (the quiet time below is its limit); no
       environment variable is read (no `HF_TOKEN`). A request carries `Host`, `User-Agent: AxKit/<version>` and, when
       going on, `Range: bytes=<n>-` alone.
    2. HTTPS on the default port alone. The first request goes to `huggingface.co` exactly; a redirect (301, 302, 303,
       307, 308) is followed by hand, five at most, and only to `huggingface.co`, `hf.co` or a name under either, by
       its IDN host in lower case, with no user information; any other ends the download, naming the host alone.
    3. The file comes as `<file>.partial` in the same folder (llama-server lists `*.gguf` alone) and takes the model's
       name only when the whole file on disk has the pinned length and SHA-256, never over an existing file; a file
       that does not match is deleted.
    4. Never more than the length is written: an answer whose `Content-Length` or range total is not the pinned one,
       or that states none, is refused before a byte is written; bytes past the length delete the partial file.
    5. A file of the model's name already in the folder is hashed first, nothing requested: the same is "already
       there"; another is left as it is, "A file named <file> is in <folder> already, and it is not the one axKit
       offers: nothing was downloaded or changed. Move or rename that file, or choose another model folder."
    6. A partial file shorter than the model goes on with `Range: bytes=<its length>-`, taking only a 206 whose
       `Content-Range` is exactly `bytes <its length>-<length - 1>/<length>`; a 200 starts the file again from
       nothing; any other answer fails with its status, the partial file kept. A partial file as long as the model or
       longer is checked without a request.
    7. The folder must be there (or be the default, made after the yes) and be on a drive of this computer, and the
       drive must have room for what is still to come, else "The drive of <folder> lacks <size> of the room the model
       needs. ...".
    8. Cancel keeps the partial file; 60 seconds without a byte end it as a failure, "No byte came for 60 seconds, so
       the download stopped. What came is kept: ..."; the window's close stops it the same way and waits for it a
       moment, so no write goes on after the window.
    9. The loop runs off the window's thread; its progress comes to the window's thread (`Progress<T>`).
    10. The log gets fixed words alone (CH-7.4): "axChatLocal: the download of the model started", "... ended:
        <end>", and for a refused redirect its host alone; never a path or an address.
    11. Every request carries its `Outside call, network, Hugging Face` comment and every write its `Data written`
        comment (B-17, `data-flow.json`); `LocalFirstTests` names the four places.
  - A tool of axKit Tools never presses the button nor answers the question: a page is a form in a notice and the
    question a notice, where no tool's command runs (MC-D3) and a tool only moves the focus to a field (MC-7.10), and
    axChatLocal is a sensitive app (MC-4.6).
- CH-10.5 **What is heard**, through the window's announcements with the bundle's kinds of event (root rule 13; no new
  kind, no new sound): "Starting llama.cpp's server for <title>" (Busy), then the connection as Go's (Ready); "llama.cpp's server is
  stopped" (Done); "... ended by itself" (ProgramEnded); "Loading <model>" (Busy), "<model> is loaded" and "is
  unloaded" (Done); a refusal or a failure (Failed, the notice's sound where a notice shows); a server stopped at a
  check of its start, "llama.cpp's server was stopped ..." (Failed), and Session, Safety (Said).
- CH-10.6 **What holds the server: Windows Firewall, its state said** (the maintainer's decisions of 2026-12-02;
  `local-system.md` section 6; `FirewallRule`). axKit does not defend against code already running as the user (bundle
  SPEC AX-11.13): axChatLocal starts the server with its exact options, a clean environment, a random key and 127.0.0.1
  (CH-10.1), and what keeps the server's program itself from the network is Windows Firewall. There is no approval
  of the program's files by hash, no start from held files, and no watchdog (each was built in the days before and
  taken out; git has them). *Session, Block the server's traffic* shows, in a notice, the exact command of an
  outbound Windows Firewall block for the server program (the program the running server was started with, kept in
  the window's memory, whatever has become of its connection since, changed, replaced or deleted; with none running,
  the program of the connection used last when it is llama.cpp's, else of the first llama.cpp connection;
  `Connections.ProgramNamed`; Session, Safety names the same program), which covers its model processes too (the same
  file): `New-NetFirewallRule -DisplayName "axKit: axChatLocal's server" -Direction Outbound -Action Block -Program '<the
  program's path>' -RemoteAddress 0.0.0.0-127.0.0.0,127.0.0.2-255.255.255.255,::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff`
  (the path in single quotes, every quote PowerShell ends such a string at doubled: the apostrophe and the
  typographic single quotes U+2018 to U+201B), which the user runs in a PowerShell opened as administrator himself;
  **Copy the command** puts it on the clipboard ("Copied: run it in PowerShell opened as administrator"). axChatLocal runs
  nothing of it; the notice says that Windows Firewall must be on, that Session, Safety says whether a rule is there,
  and that a program at another path needs the rule again. The rule leaves 127.0.0.1 and ::1 out of the block, so
  that the router reaches its model processes and answers axChatLocal whether or not Windows applies an outbound rule to
  loopback traffic. With no program given it says "No server program is chosen yet: Session, A new connection
  makes a llama.cpp connection with it, then the rule is shown for it". *Session, Safety* (F7, the bundle's read in full, a key of `AxChatLocalKeys`) says on demand, each fact
  read as it is asked, off the window's thread, and true when said: (1) "llama.cpp's server is running and listens on
  this computer alone, 127.0.0.1" (Windows' table of listening ports, as at the start), or "No server started by
  axChatLocal is running" (or, should the table say otherwise, that its port does not listen on this computer alone and
  that Stop the server stops it; or, when Windows does not give the table, "llama.cpp's server is running; whether
  its port listens on this computer alone is not known: Windows did not let axChatLocal read its table of listeners");
  (2) whether Windows Firewall has an active rule that blocks the server program's
  outgoing traffic, read from the registry, read only
  (`HKLM\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules`: the rule
  axChatLocal offers, found by its name and the program's path: a rule named as the command above names it, "axKit:
  axChatLocal's server", with `Active=TRUE`,
  `Dir=Out`, `Action=Block` and `App=` the program's path; no other rule of the user's is judged): "Windows Firewall has an active rule that
  blocks outgoing traffic of llama-server.exe; it holds while Windows Firewall is on", "Windows Firewall has no active rule that blocks outgoing traffic of
  llama-server.exe: ...", or, when the rules cannot be read, "Whether a Windows Firewall rule blocks outgoing traffic
  of llama-server.exe is not known: ..."; (3) with the last two, how to add one: "Session, Block the server's traffic
  shows how to add one". Nothing is said by itself.

### CH-11 The Claude Code connection (written 2026-12-01, not built)

The rename overtook this plan: axClaude was renamed axChatCloud on 2026-12-05 (bundle AX-1.1a) and stays an app of its
own on Claude Code's stream. What follows is the plan as it was written that day.

Written before any build, as `spin-out.md` section 5 asks: S-0 of `claude-code-source.md` section 4. In 6.0.0 Claude
Code becomes a source of axChatLocal over its stream, and axClaude retires (CC-D3); Claude Code's screen source is deleted
(CC-D1). Two words: a **Claude Code connection** runs Claude Code as a child program over pipes, as an access layer
does (root rule 8); a **local connection** is every connection of CH-2 to CH-10, a chat API at an address, whatever
the address (the word of `claude-code-source.md`). Where this section and CH-1 to CH-10 differ, this section holds for
a Claude Code connection, and CH-1 to CH-10 stay the local connection's. axClaude's requirements are cited by number:
`FR-n.m` of `docs/axChatCloud/SPEC.md`, `SM-n.m` of `docs/axChatCloud/stream-mode.md`. A requirement taken holds in axChatLocal as
written there, read with axChatLocal for axClaude, the window for `MainForm`, and the stream as the one source. The
decisions cited, CC-Dn and CC-2.n, are `claude-code-source.md`'s; M1 to M3, S-A0 to S-A2, S-B, G0 and G1 are its
batches and gates.

*What is taken from axClaude, changed or dropped.*

- CH-11.1 **Taken as they are** (the stream already does them, or the window does them for every source): FR-1.2,
  FR-1.5, FR-1.6, FR-1.9, FR-1.10, FR-2.3, FR-2.6, FR-2.7, FR-3.1, FR-3.3, FR-3.3a, FR-3.6, FR-3.7, FR-3.9 to FR-3.13,
  FR-4.1, FR-4.5, FR-4.6, FR-4.6a, FR-6, FR-7.1, FR-7.3, FR-7.4a, FR-7.4c, FR-7.5 to FR-7.8, FR-8.2,
  FR-8.5, FR-9.3, FR-9.5, FR-9.6, FR-9.7, FR-13.3, FR-13.4, FR-16.6; SM-4.1, SM-4.3, SM-4.5 to SM-4.11, SM-5.1 to
  SM-5.5, SM-5.9, SM-6.3, SM-6.4, SM-6.7, SM-7.2, SM-7.4 to SM-7.7, SM-8.1, SM-8.2, SM-8.4, SM-8.5, SM-10.1, SM-10.2,
  SM-10.4. FR-5's keys are taken with the changes of CH-11.2 (CC-2.8).
- CH-11.2 **Changed**, each for the reason given:
  - FR-1.3: the rule for `CLAUDE*` variables is taken, `CLAUDE_CONFIG_DIR` kept; `TERM` and the `CLAUDE_AX_*`
    variables go, since they are the screen's (CC-D1); the launcher's environment moves to `AxKit.ClaudeCode` (M1c).
  - FR-1.7: Claude Code is ended at once as the window closes, since there is no console to close (CC-D1); the close
    question is taken, naming axChatLocal, with the background work counted from the stream (SM-4.8).
  - FR-1.8: Restart is taken, with the arguments of CC-2.9's list alone (custom arguments are lost,
    `claude-code-source.md` section 5).
  - FR-2.1: the message field is CH-4.1's, with FR-2.1's Enter, Shift+Enter, Page keys and the refusal while Claude
    Code is stopped; everything of Claude Code's prompt row (a bare Enter to a question, the Enter sent again, the
    draft) goes with the screen (CC-D1).
  - FR-2.8: "Queued" while a turn runs is taken (SM-5.1, SM-4.4); Send queued messages now goes (CC-2.8).
  - FR-2.9, FR-3.8, FR-7.4, FR-7.9 and FR-8.4: where axClaude's built rule and axChatLocal's differ, open point CH-11.O3;
    the music key is taken (CC-2.8).
  - FR-2.10: the field is not there while a question shows, and an answer reaches only the request it was shown for
    (SM-7.4; `spin-out.md` section 8, item 1); the screen's typed answers (`y`, `n` or a number sent from the field) go
    (CC-D1).
  - FR-4.4 and FR-4.7: no block for a slash command (SM-5.5), and a queued message's block placed when the stream
    sends the message back (SM-4.4); the screen's echo rules go (CC-D1).
  - FR-4.8: the older conversation comes from Claude Code's session file (SM-8.2), not from a replay on a screen.
  - FR-7.2: Done is said at the stream's turn end (SM-4.6), heard before the reply as FR-7.2a says; the bell's settle
    and the event core go (CC-D1).
  - FR-7.3a: the switches for words the stream has are taken; the sign-in reminder goes, CH-11.14 to CH-11.18 in its
    place (CC-2.7).
  - FR-7.4b: the answer's record is never spoken and a question cuts leftover reply speech, as taken; the record is
    the one the window writes (SM-7.5), not the screen's rows.
  - FR-7.10: background work is counted from the stream's task notes (SM-4.8), with its sounds, chords and words, and
    said by F8 (CC-2.8); the live progress rows and their option go (section 5 of `claude-code-source.md`).
  - FR-8.1 and FR-8.3: the folder belongs to the window (CC-2.10, CH-11.11).
  - FR-8.6: New session is Ctrl+N's list (CC-2.9, CH-11.20); Custom goes.
  - FR-8.7: axChatLocal is the bundle's `Opens.Folders`, which axFile's Open in uses (CC-2.11).
  - FR-8.8: `/clear` empties the window at the stream's own line (SM-8.4).
  - FR-9.1: Continue is by the session's id (SM-8.1, CC-2.9); arguments after `--` are no longer passed (section 5),
    and a start with `--` opens the Claude Code connection (CC-2.11).
  - FR-9.2: `--record` is taken (CC-2.6, CH-11.39); `--message`, `--title` and `--model` are taken for axHelp's window
    (M3); `--no-ax`, `--cols` and `--rows` go (CC-D1).
  - FR-9.4: in development, `AxKit.exe chatlocal` and `run-axChatLocal.ps1`.
  - FR-10: axChatLocal's menus (CH-8.1) gain the items of this section; Send key, Send queued messages now, the Ctrl+O guard
    and Feed axClaude from the screen go (CC-2.8, CC-D1); the status bar says what SM-6.3 says, and names the source
    (CC-2.1).
  - FR-12: the settings are `axChatLocal.json` (CH-8.3), carried once from `axClaude.json` (CC-2.11); Open settings file is
    taken; the hooks' and the session file's switches and Say the event sources go with FR-15 (CC-D1).
  - FR-13.1 and FR-13.2: taken without the pseudo console's failures and the hooks' version gate (CC-D1); the log is
    axChatLocal's, with its line of Claude Code's version.
  - FR-14: Choose the model and Choose the effort are taken in SM-5.5's way; the check items are open point
    CH-11.O4; a mode that asks nothing is never offered (FR-14.4, SM-5.4).
  - FR-16.1 to FR-16.5: this section is their place. "Not with the stream source" goes (CC-2.8); the Store's screen
    is replaced by CC-D4 (CH-11.9); a lapsed sign-in by CC-2.7; the NVDA section moves to
    `docs/axChatLocal/nvda-test-plan.md` (G1).
  - SM-3.1, SM-3.3 and SM-3.4: the window reads `ConversationModel` in AxKit.Core (M1b); `ClaudeModel` derives from it for what
    only Claude Code has, and folds into `StreamModel` in S-B, its screen-only members deleted (CC-D1).
  - SM-3.5: axChatLocal's window is `ConversationForm` with the conversation flow as a component (M1d); `ConsoleForm` stays
    axTerminal's.
  - SM-4.2: the relay's and the AI tools' configuration go on the line as S-A2 chooses (CC-D4, CH-11.9).
  - SM-4.4: the lines are taken; the reply's label is open point CH-11.O3.
  - SM-5.7, SM-5.8 and SM-6.1: what only the screen took is not in the menus (CC-2.8); a typed command of Claude
    Code's screen alone is not sent, and its words point at axTerminal in the folder (CC-2.8, CC-3.2); a typed
    `/login` opens the sign-in notice (CC-2.7).
  - SM-6.2: signing in is CH-11.14 to CH-11.18 (CC-2.7). SM-6.5: the raw recording is CH-11.39 (CC-2.6).
  - SM-7.1: the yes is remembered in `AxKit.ClaudeCode` (CC-D5, CC-2.10). SM-7.3: the relay's pipe is told from the AI
    tools' (CC-2.2, CH-11.31).
  - SM-9.2: one conversation, one connection (CC-2.1, CH-11.6).
  - SM-9.3: an early end offers Claude Code in axTerminal in the folder, not the screen (CC-3.2).
  - SM-9.4: Copy diagnostics names the source with the stream's numbers; Say the event sources goes (CC-D1); the
    count of line kinds not known raises a notice (CC-3.2, CH-11.10).
  - SM-9.6: the Store's copy runs the stream (CC-D4, CH-11.9).
  - SM-10.5: the gates G0 and G1 (CC-3.3).
- CH-11.3 **Dropped**, with the screen (CC-D1) unless said: FR-1.0, FR-1.1, FR-1.4, FR-2.2, FR-2.3a, FR-2.4, FR-2.5,
  FR-2.11, FR-2.12 (CC-2.4), FR-3.2, FR-3.2a, FR-3.4, FR-3.5, FR-4.2, FR-4.3, FR-7.3b (it needs the screen's event
  core; open point CH-11.O8), FR-11, FR-14.5, FR-15; SM-3.2, SM-3.6, SM-3.7, SM-5.6 (CC-2.4), SM-6.6, SM-8.3 (no
  second source to hand to), SM-9.1 (no switch), SM-9.5 (axHelp moves in M3), SM-10.3.

*The connection and the program.*

- CH-11.4 **The connection kind.** Claude Code is a kind of connection beside the dialects, with its program, model
  and effort, and no address or key (M2). Claude Code is a kind of the list "Choose the kind of connection"
  (`ConnectionKinds`, CH-2.1); its page says where Claude Code was found, and its button starts it (G2). The page says that Claude Code keeps its sessions
  in its own files (CC-2.5, CH-11.51). It is kept as a connection by the name "Claude Code", and CH-1.3 opens it as any
  kept connection (CH-2.4).
- CH-11.5 The model and the effort are chosen in Session, Choose the model, and Choose the effort, in SM-5.5's way.
- CH-11.6 **One source per conversation** (CC-2.1): a conversation is held with one connection. The title and the
  status bar name the source. Nothing of one source's conversation reaches another: no context, no summary, no file.
- CH-11.7 A connection of the other kind in a window that holds a conversation asks "Start a new conversation?" as
  CH-2.4a asks; its yes ends the connection in use and empties the window; No keeps both (CC-2.1).
- CH-11.8 The program is found as FR-1.2 finds it (`ClaudeCodeProgram`). `ClaudePath` is kept sealed (CC-2.11).
- CH-11.9 **The Microsoft Store copy** runs Claude Code over the stream, as every other copy does (CC-D4). The
  relay's and the AI tools' configuration reach Claude Code as inline JSON with the native `claude.exe`, or at the
  real redirected path under the package's LocalCache, as S-A2 chooses from S-A0. 6.0.0 does not ship without it.
  There is no path that accepts the loss (CC-D4; open point CH-11.O1).
- CH-11.10 The start's log line names options without their values (`--settings <inline>`) and no path (S-A2). A count
  of the stream's line kinds not known raises a notice that names Claude Code's version, with F4 to report it
  (CC-3.2).

*The folder and its trust.*

- CH-11.11 **The folder belongs to the window**, not to the kept connection (CC-2.10). The window opens on the folder
  given on the command line, else the folder last used. Session, Choose folder changes it, empties the conversation
  and starts Claude Code there (FR-8.3). A folder not on a drive of this computer is not opened at the start (FR-8.1,
  bundle AX-9.5a).
- CH-11.12 **The trust** (CC-D5, SM-7.1): before Claude Code first starts in a folder not yet trusted, the notice
  "Start Claude Code in this folder?" asks, Enter and Escape on Do not start, Alt+S on Start Claude Code. A yes is
  remembered for that folder in axKit's sealed settings, in `AxKit.ClaudeCode`, so that axHelp's hidden window needs no
  case of its own (CC-2.10). A list changed outside axKit trusts no folder and says so (SM-7.1).
- CH-11.13 Session, Forget this folder's trust, takes the yes back for the window's folder (CC-D5).

*Sign-in* (CC-2.7; code.claude.com/docs/en/cli-reference, "CLI commands", read 2026-12-01).

- CH-11.14 `claude auth status` runs before a Claude Code connection starts, and after an error or an early end. Exit
  code 0 is signed in; 1 is not.
- CH-11.15 Not signed in: a notice offers "Sign in to Claude Code", which runs `claude auth login`. That opens the
  browser. A second `auth status` then says "Signed in" or "Not signed in".
- CH-11.16 Neither command's output is shown or logged: it holds an address and may hold the account. Both run on
  pipes that are read and dropped; only the exit code is read.
- CH-11.17 The login has a time limit and a Stop. The process and its children are killed when it ends or the window
  closes.
- CH-11.18 A pasted login code is not taken in 6.0.0: the notice says to sign in from a terminal when the browser
  shows a code. A typed `/login` opens the same notice (SM-5.8).

*Sessions* (CC-D6, CC-2.9).

- CH-11.19 A Claude Code connection continues the folder's newest session by its id (FR-9.1, FR-16.3, SM-8.1), and
  shows its earlier part from Claude Code's session file (SM-8.2).
- CH-11.20 Ctrl+N on a Claude Code connection offers New, Continue, Choose a conversation (SM-8.5), Plan mode and Accept
  edits, as one list in the control area (FR-8.6).
- CH-11.21 Session, Open a conversation, on a Claude Code connection lists that folder's Claude Code sessions, never
  axChatLocal's kept local conversations. Claude Code's conversations are resumed only through Claude Code's own session
  list (CC-D6).
- CH-11.22 "Send it to <host>" (CH-2.4a) is never offered between kinds of source. Each kept file records its source
  kind, so the refusal never rests on an address mark, which a Claude Code connection has none of. Each refusal has a
  test and a never line in the data-flow file (CC-2.9).

*What Claude asks, and its cautions* (root rule 11, bundle AX-11.12).

- CH-11.23 A tool call that needs the user's word is asked in the control area (SM-7.4): the question's chime and the
  word "Question" where it cuts speech (FR-7.4b), the list named with the tool and its target and "Asked by Claude, an
  AI: read the explanation before you allow it" (`AiCaution.Asked`), starting on No. Explain what Claude asks to do
  answers nothing and opens the explanation, which begins with `AiCaution.ToolCall` (SM-7.6).
- CH-11.24 Claude's own questions are asked one after another in the control area, Escape is No to the whole, and the
  answer's record stays in the conversation, never spoken (SM-7.5).
- CH-11.25 Plan approval is asked with `AiCaution.PlanAsked` heard every time, No, keep planning first, and Read the
  whole plan opening the plan with `AiCaution.Plan` first (SM-7.7).
- CH-11.26 An answer reaches only the request it was shown for: a request is an object the list is shown for and
  answered through, never a key handed to whatever asks (SM-7.4; `spin-out.md` section 8, item 1; M1a).
- CH-11.27 The first time a Claude Code connection is used, and again after Ctrl+N, the conversation carries
  `AiCaution.Replies` naming Claude (CH-6.1).
- CH-11.28 The offered command (`axkit_offer_command`) is retired, with its event kind and scripts: over the stream it
  never ran, and inside axChatLocal no AI may reach the window (CC-2.4).

*The AI tools and the never-read rule.*

- CH-11.29 The AI tools stay as today until the design sitting with Fable (CC-2.3, CC-3.4): on for a Claude Code
  connection while the one global setting is on (FR-9.7), none for a local connection (CH-6.3). The line written when a
  Claude Code connection opens, and F8, say "axKit's AI tools: on" or "off"; a local connection says "none". There is
  no switch per connection.
- CH-11.30 axChatLocal stays a sensitive app whatever the source (CC-2.2, CH-7.5). On a Claude Code
  connection, Shift+F1 says "AI help is not offered in axChatLocal: this conversation is between you and Claude Code alone"
  (`NoAiHelp`); a local connection keeps "what this window holds stays on this computer".
- CH-11.31 The relay's pipe, through which Claude Code's questions come back, is not the AI tools' pipe (CC-2.2). An
  axChatLocal window serves only `AxKit-ask-*`, only while a Claude Code connection runs, and the AI tools' pipe only
  while the user has opened the window to axKit Tools (CH-7.5); a local connection serves no other pipe (tested, M2). The relay's pipe is open to this Windows account and to AxKit.exe, with a
  secret that every process Claude Code starts inherits (SM-7.3).

*The keys* (CC-2.8; bundle AX-8.18), in `AxChatLocalKeys`, the one table.

- CH-11.32 For a Claude Code connection the table gains Next permission mode (Ctrl+P, SM-5.4), Restart (Ctrl+Shift+R,
  FR-1.8), the question record key `q` and Shift+Q, and the music key (Ctrl+M, FR-7.9).
- CH-11.33 On a local connection those four raise `EventKind.NotWithSource` with "Only with a Claude Code connection".
- CH-11.34 F7 reads the question in full when one is asked. With none asked, on a Claude Code connection it reads the
  mode, the folder and the model; on a local connection it stays Safety (CH-10.6).
- CH-11.35 F8 stays Details, and on a Claude Code connection also says the background work (FR-7.10). `d` stays the
  reply's end. Ctrl+I interrupts (SM-5.3, CH-4.5).
- CH-11.36 Send now, the Ctrl+O guard and `b` are dropped. The refusal "Not with the stream source" goes; what only
  Claude Code's own screens do is pointed at axTerminal.
- CH-11.37 The F1 text gives the keys that depend on the source a heading of their own, and `KeyTests` covers them.
- CH-11.38 Session, Choose folder has a key, so that a new folder fits G7 (CH-11.42); proposed Ctrl+O, the Open folder
  of axFile and axGIT (open point CH-11.O2). On a local connection it raises `NotWithSource` as CH-11.33.

*The raw recording* (CC-2.6).

- CH-11.39 The raw recording of the stream's lines stays an item of Options, Developer, offered only on a Claude Code
  connection (tested). It is chosen by the user each time, said as holding the whole conversation, and written outside
  the repository and the synced folders (`%LOCALAPPDATA%\AxKit\recordings`, SM-6.5). `--record` does the same from the
  start.

*The ways in* (CC-2.11), each with a `DispatchTests` or app-keys test.

- CH-11.40 A bare `AxKit.exe`, `AxKit <folder>`, `--project` and any `--` option open axChatLocal's Claude Code connection.
  The dispatch hands a folder to axChatLocal as `--folder <path>`, so that it never collides with a connection name
  (CH-1.3).
- CH-11.41 The console command `axclaude` and axTask's verb `claude` stay as aliases. An `app-keys.json` entry for
  axClaude is read as axChatLocal's Claude Code key, and the user hears it once in a notice. A consent given under
  axClaude's name counts for the Claude Code connection. `ClaudePath`, the model and the effort carry from
  `axClaude.json` into `axChatLocal.json` once. The Store's first entry keeps the id `AxKit`. `McpTools` and `OpenRefusal`
  name axChatLocal's Claude Code connection. axChatLocal takes `AppMessage` verbs only in a window that hides on closing with a
  Claude Code connection; a local or empty window refuses every verb (tested), and R-07's announcement stays (M2).

*What the user hears and presses* (bundle G7: three steps, four at most).

- CH-11.42 **The day's start, in the folder used last**: (1) the app's key or the Start menu entry `axKit axChatLocal`: the
  window opens with its sound, NVDA reads its title, which names the folder, axChatLocal and Claude Code, and the message
  field; the conversation shows the session's earlier part and the caution (CH-11.27), not spoken; "Ready" with its
  ping when Claude Code answers its first request (SM-4.10). (2) The message typed. (3) Enter: "Sent", the music,
  "Responding", the reply's sentences, "Done" (FR-7.2). Three steps.
- CH-11.43 **A new folder**: (1) Ctrl+O (CH-11.38): Windows' folder picker. (2) The folder's path typed. (3) Enter: the
  notice "Start Claude Code in this folder?" with its chime, its text read, Do not start where Enter is. (4) Alt+S,
  Start Claude Code: the yes remembered, "Ready". Four steps; the window script "start Claude Code in a new folder"
  holds it (CC-2.10). From axFile it is three: Open in on the folder, axChatLocal, Alt+S.
- CH-11.44 **Not signed in** (a goal of its own, once): the start says it in a notice, "Sign in to Claude Code"
  where Enter is; (1) Enter: "Signing in: finish in your browser", Escape stops; the browser's steps are Anthropic's;
  then "Signed in" and Claude Code starts, or "Not signed in" with the notice again (CH-11.15).
- CH-11.45 **When Claude asks**: the question's chime, then the list named as CH-11.23 says, the caution heard every
  time; Escape refuses (one step), two Downs and Enter allow once (three), and Explain reads the caution first.
- CH-11.46 Every word of this part that is new (the title's naming of the source, the sign-in notice, "Only with a
  Claude Code connection", the pointer to axTerminal) is the maintainer's to hear, as `stream-mode.md` section 12 has
  it.

*What is lost from axClaude, and where the window says so* (`claude-code-source.md` section 5).

- CH-11.47 Lost: Claude Code's own screens (`/permissions`, `/rewind`, `/mcp`, `/tasks`, `/status`, `/btw`, `/goal`,
  `/config` beyond the model and the effort); the keys sent to Claude Code; live progress rows, the spinner's word and
  the session's name; thinking and turn-summary rows; reply speech as it is drawn (a reply arrives whole); the offered
  command; Send now, `b` and the `/btw` records; custom arguments after `--` and typed in New session, beyond
  CH-11.20's list; Shift+F1 and the AI tools in the Claude Code conversation window (CC-2.2); "Claude goes on by itself"
  (FR-7.3b, absent over the stream already).
- CH-11.48 The window says so in three places: the F1 text, under the heading of CH-11.37; the user guide; and where
  the user meets it, a typed command of the screen alone ("Claude Code's own screen has /rewind: open Claude Code in
  axTerminal in this folder", words to hear) and the early-end notice, which offers axTerminal in the folder
  (CC-3.2).

*The data rules of a Claude Code connection* (CC-2.1, CC-2.5, CC-2.6, CC-D6). axChatLocal's rules D1 to D6
(`local-system.md` section 2) govern local connections; a Claude Code connection has these.

- CH-11.49 **What leaves the computer**: what Claude Code sends to Anthropic, by Claude Code's own means: the
  messages, the conversation, what Claude reads of the folder and of the computer, what its tools print, and the
  sign-in through `claude auth login` and the browser. axChatLocal's own code makes no network request for a Claude Code
  connection (CH-7.1 is the local connection's; root rule 8: an access layer reaches the network only through its
  program).
- CH-11.50 **What axChatLocal keeps**, in its settings: the folder last used and the recent folders, the trusted folders
  (sealed, CH-11.12), `ClaudePath` (sealed), the model and the effort, and the folder's session id where CC-2.9 still
  needs it. No file of a Claude Code conversation of its own (CC-D6, CC-2.5), whatever Keep conversations says.
- CH-11.51 **Claude Code keeps every session** in its own plain files under the user's profile (`.claude/projects`),
  whatever axChatLocal's keeping switch says. axChatLocal does not change or copy them. The connection's form and the guide say it
  plainly, and Options, Conversations, Keep conversations names only axChatLocal's own files (CC-2.5).
- CH-11.52 **Never kept or logged**: a message, a reply, a question or its answer, the account the first request's
  answer names (never read, SM-4.10), the `auth` commands' output (CH-11.16). The log holds numbers and fixed words
  (CH-7.4). Nothing of the conversation goes into a report (F4), Copy diagnostics or the recent actions (CH-7.5). The
  raw recording is the user's own act (CH-11.39).
- CH-11.53 **The same account** (CC-2.1): Claude Code and every command it runs act as the user's Windows account, so
  they can unprotect axChatLocal's encrypted files and read the local server's key from the environment they inherit. The
  guide and the data-flow file's Claude Code component say it in these words: "Claude Code can read what your Windows
  account can read; axChatLocal's encryption keeps out other accounts, not Claude Code."
- CH-11.54 The data-flow file's "conversation" component is split into "a local conversation" and "a Claude Code
  conversation" (CC-2.6). It gains Claude Code, the relay, the AI tools' server, `claude-ask.json` and
  `claude-mcp.json`, the two `auth` commands, the raw recording, Claude Code's session files and axHelp's hand-over, each
  marked with its connection kind. `DataFlowTests` fails when code reached on a local connection names a Claude Code
  destination or place (M2).
- CH-11.55 `PRIVACY.md`, `SECURITY.md`, `README.md`, `docs/axKit/README.md`, AX-11.11, AX-11.12's list and the
  outside-calls script's tables change in the commits of M2 that build this section (root rule 8).

*Open for the maintainer.*

- CH-11.O1 The Store copy (CC-D4): S-A0 has measured inline JSON with the native `claude.exe` outside a package; the
  relay's pipe from Claude Code (outside the package) back to the window (inside it) is still to measure, and S-A2's
  choice follows. Not settled: a Store copy that finds only npm's `claude.cmd`, through which axKit refuses inline JSON
  (FR-1.2). Proposed: the redirected path for that case, or a notice that offers Claude Code's own installer
  (FR-1.9).
- CH-11.O2 The key for Choose folder (CH-11.38): not among CC-2.8's keys. Without a key a new folder takes five steps
  (the Session menu, its item, the path, Enter, Start Claude Code). Proposed: Ctrl+O, as axFile and axGIT open a
  folder.
- CH-11.O3 Where axClaude's built rule and axChatLocal's differ in one window: the reply's label (`claude:`, SM-4.4, or
  `ai:`, CH-4.3, decided 2026-11-25 as the same for every model and server); Speak replies (FR-7.4's three choices or
  CH-4.4's switch); the quote of a line (FR-2.9's form or CH-4.2's `> `); the working music (the whole turn, FR-7.9, or
  until the first words, CH-4.4); Export conversation with Ctrl+S (FR-3.8) or Save conversation as text (CH-4.8); the
  title's words (FR-8.4 with the source). Proposed: one rule for every connection, chosen by ear at M2; until then a
  Claude Code connection keeps axClaude's, so that what the user hears does not change (root rule 12).
- CH-11.O4 FR-14's check items (Claude Code's feedback requests and drafts, tips, the turn duration, the session
  recap, replies after `!` commands) change only what Claude Code's screen shows, which a Claude Code connection never
  shows. Proposed: dropped with the screen, Choose the model and Choose the effort kept (CC-2.11 carries them).
- CH-11.O5 Two windows on one folder (`spin-out.md` section 5, the first risk): each continues the folder's newest
  session and both would write to it. Proposed: the window holds its session while it is open, and a second window
  on it is told and offered New.
- CH-11.O6 FR-8.1's current directory (a bare start from a console in a folder) is not in CC-2.10's order. Proposed:
  kept, after a folder given and before the folder used last, for the `axclaude` alias.
- CH-11.O7 For the sitting with Fable, not restated here: CC-3.4 (the AI tools for every connection) and CC-3.6 (a
  Claude Code connection while the local server runs, whose key it can read; a `permissions.deny` on axChatLocal's places);
  and CC-3.5 (no pinning of Claude Code's version, the reviewer's recommendation).
- CH-11.O8 "Claude goes on by itself" (FR-7.3b) is said over the stream: a turn that begins with no message of the
  window's waiting and no command running is one Claude Code began (`StreamModel.TurnSelfStarted`, stream-mode.md
  SM-4.6), said once by its switch.
- CH-11.O9 When S-B removes axClaude's documents, the FR and SM requirements this section takes by number lose their
  text. Proposed: S-B's first commit writes them into this file in their own words, and the sweep checks that no
  `FR-` or `SM-` number is left without its text.

## 5. Architecture

Written on 2026-11-25 for a chat app over HTTP alone. Since 2026-11-26 the direction is wider: axChatLocal is the
conversation window for every source, Claude Code over its stream first (`spin-out.md`, with the answers of
2026-11-27 in its section 7 and the one contract in its section 8). What follows holds for the HTTP endpoint; where
it says `ChatForm` on `ConversationForm` and events posted to the window, read it with that contract: a protocol
hands its `ChatEvent`s to a model of the shared kind, and the window reads the model.

- `src/AxChatLocal.Core` (pure, unit tested): `ChatDialect` and `Dialects` (the presets and the user's files read,
  CH-3.2, CH-3.3), the protocols (`OpenAiChat`, `AnthropicMessages`, `OllamaChat`: a request from a `Conversation`,
  a stream line read into `ChatEvent`s, a model list, an error), `StreamLines` (Server-Sent Events and one object a
  line, read from bytes as they come), `ChatEvent` (CH-3.4), `Conversation` (the turns, the shortening of CH-5.2,
  the file of CH-5.3), `Connections` (the saved connections, the settings' side), `ConnectionKinds` (the kinds of
  connection of CH-2.1, one table), `AddressRule` (CH-7.2).
- `src/AxChatLocal` (the window): `ChatForm` on `ConversationForm`, the Session commands of the saved connections and
  the connections' pages, the request run off the UI
  thread through `AxKitHttp` with its cancellation, the events posted to the window and batched as axChatCloud's
  frames are (AX-7, rule 3).
- Shared pieces that move on this second use, one per commit (root rule 4): the Markdown made plain
  (`ClaudeCodeMarkdown`'s rules, to `AxKit.Core` as a neutral piece, axChatCloud's keeping its name for Claude Code's
  quirks if any) and whatever of axChatCloud's reply speech the window needs.
- `tests/AxChatLocal.Tests`, `tests/fixtures/chat`, `tests/scripts/axChatLocal`, `docs/axChatLocal` (this file, `user-guide.md`,
  `nvda-test-plan.md`), as `docs/axKit/adding-an-app.md` lists.

As built in stages 1 and 2 (2026-11-30; the notes are `src/AxChatLocal.Core/CLAUDE.md` and `src/AxChatLocal/CLAUDE.md`):
`OpenAiChat` is the one protocol; `ChatRun` makes the two requests through an `HttpClient` handed in
(`ModelsAsync`, `ReplyAsync`) and ends every reply with exactly one `Finished` or `Failed`; `ChatTranscript`, a
`LineStore` without a console as axCalc's, is the model the window reads (the contract of `spin-out.md` section 8,
where it cost nothing: the protocol fills the model, the window reads it and raises the kinds at the door);
`ReplySpeech` says it; `ChatKeys` keeps the key; `ChatErrors` and `ModelChoice` hold the words and the choice;
the presets are `Dialects`, records in the code, the user's dialect files waiting for stage 5. The Markdown moved to
`AxKit.Core/MarkdownPlain`; axClaude's reply speech (`Arrivals`) was not needed: axChatLocal's own `ReplySpeech` joins by
the shared `Utterance`. Batch C2 (2026-11-30) added the one place of llama.cpp's server (root rule 12): `LlamaServer`
(the arguments, the option check, the clean environment, the port and the key), `ServerProcess` (the child in its
job, its help, its key file), `ModelPreset` (the preset), `RouterModels` and `RouterRun` (the router's words and its
four requests), and `Connections` (the saved connections, with `ConnectionKinds`); the window's parts are `ChatForm.Server.cs` and
`ChatForm.Connections.cs`.

## 6. Design decisions

- **CH-D1 A chat app, not a general REST client** (the maintainer, 2026-11-25, after the analysis). A chat API's
  stream, the conversation the client keeps and resends, a reply's parts (thinking, tool calls, why it stopped,
  tokens) and the model list need a window that knows them; a client for any request would show JSON and wait for
  the whole answer. A general REST tool stays possible as an app of its own.
- **CH-D2 The name axChatLocal** (the maintainer, 2026-11-25): it says what one does in it; a chat between people would be
  axMessage.
- **CH-D3 Protocols in code, dialects as data.** A general mapping language from a schema to requests and events
  would be clever code a smaller model cannot change safely (B-10); the chat APIs are few and share most of their
  shape, so a protocol is a plain class tested from recordings, and everything that differs between servers of one
  protocol (address, headers, fixed members, model) is data the user can write.
- **CH-D4 The conversation window** (docs/axKit/framework.md: new work on a window type, never a window of its own),
  so that the reading, the jump keys and the sounds are axChatCloud's.
- **CH-D5 A third network contact of axKit's own**, made only to the address the user chose, after Go; the rule-8
  documents change with the first build that makes one (CH-7.1).
- **CH-D6 No tool use in the first version.** A model's tool call asks to act on the user's computer or elsewhere;
  that needs its own design with its caution (rule 11), and a local model's tool calls are its weakest part.
- **CH-D7 The key for this Windows account alone** (DPAPI through `UserSecret`, as the AI tools' key is kept).

## 7. Open questions (for the maintainer, and for the design sitting with Fable)

1. The reply's label: `ai:` (proposed), the dialect's or the model's name, or `model:`. **Decided on 2026-11-25:
   `ai:`**, the same for every model and server; Information says which model answered.
2. Conversations kept at first, or off until turned on (the bundle's rule of private defaults would say off).
   **Decided on 2026-11-25: off until turned on.**
3. Whether AI help (Shift+F1, axHelp) may later use axChatLocal's connections as its service, beside Claude Code (the
   parked idea "axHelp and AI help for another AI service", plan.md). **Decided on 2026-11-25: yes, later**, a
   choice in AI help's settings once axChatLocal works, Claude Code the default.
4. Pictures and files sent to a model that takes them; a model's tools (CH-D6), each a design of its own.
5. Whether a reply is spoken a sentence at a time (proposed) or as each line ends, by ear.
6. The sounds: a reply arriving and Done as axChatCloud's, or sounds of their own, by the maintainer's ear (rule 13).

## 8. Status

Specified 2026-11-25. Stages 1 and 2 built on 2026-11-30 (batch C1): `AxKit.exe chatlocal`, the
openai-chat protocol tested from recordings of llama-server b12810, the window with the connection form, Go and the
model list, a reply heard and stopped, the failures in the server's words, the `ai:` label and the caution, and the
rule-8 documents; window scripts 01 to 04 against the runner's stand-in. Batch C2 (2026-11-30): the kept connections
by name and the start on one (CH-1.3, CH-2.4), Session, Choose the model (CH-2.5), and the llama.cpp server axChatLocal
starts with its model management (CH-10), with scripts 05 to 08. Batch C3 (2026-11-30): the data-flow file and its
page (`data-flow.json`, `data-flow.md`, `DataFlowTests`), the key in the environment, the allow-list of its names, the
working folder, the question at a plain start, the job required, `--models-max` never 0. Batch C4 (2026-11-30): kept
conversations, off until turned on, encrypted for the Windows account, named by their date, opened again and removed,
with their retention (CH-5.3); the context's shortening at the user's word (CH-5.2); the connection's system prompt
(CH-5.1); scripts 10 and 11 (`KeptConversationsTests`, `ContextShorteningTests`). **The prune of 2026-12-02** (batch
P1, the maintainer's decisions in `docs/axKit/road-to-6.md` section 4; bundle SPEC AX-11.13): the server started
plainly, with no approval of its files by hash, no start from held files and no watchdog, one check that its port
listens on this computer alone, and F7 saying that and the state of the Windows Firewall rule (CH-10.1, CH-10.6);
this computer and the local network alone, plain http to this computer alone and https by Windows' own verdict to
the network, with no certificate, question or pin of axChatLocal's own (CH-7.2); kept conversations as one encrypted file each, opened on the connection in use, with no
keyed mark, no hold between windows and no migration (CH-2.4a, CH-5.3); scripts 09 and 12 gone with what they
played. **Saved connections**: Session, Saved connections connects to one at once, A new connection takes the kind
and then its page (filled from a saved one at the user's press, a title saved already asked about), Change a saved
connection opens one's page, whose Save connects to nothing, and a title never changes (CH-2.1, CH-2.4), in place of
the connection form,
Session, Connect to, Session, Connections and the Session commands Choose the server program and Choose the model
folder; a llama.cpp connection starts the server from its page, and the settings hold no connection outside the
saved ones; script 12 is the llama.cpp connection's. CH-11, the Claude Code connection, is written (2026-12-01, S-0 of `claude-code-source.md`
section 4) and not built; its open points CH-11.O1 to CH-11.O9 wait for the maintainer. Left: Ctrl+Up and Ctrl+Down for the messages sent
(CH-4.1), the user's own dialects (CH-3.2), the entry of llama.cpp in `tools/upstream.ps1`. The NVDA hearings owed are in `docs/axKit/nvda-test-record.md`. The local system around it (model management, collections of records, the intake check, the custody record), as the maintainer set it on 2026-11-30, is designed in `local-system.md`, with its sources in `local-system-sources.md`; the order of the work is `docs/axKit/road-to-6.md`. The build, in stages, each with its tests and checks: (1) `AxChatLocal.Core` with the
openai-chat protocol and its recordings from a real llama.cpp server; (2) the window with one connection made in the
form, a reply heard and stopped, the rule-8 documents changed in the same commit; (3) the kept connections, the
model list and the presets; (4) the kept conversations and the context's shortening; (5) the Anthropic and Ollama
protocols, the user's own dialects; then the NVDA pass. The priorities list's item "axChatLocal (name to settle)" holds
the analysis this specification came from.
