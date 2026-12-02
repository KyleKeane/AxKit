# axChat — Specification

axChat is a planned app of the axKit bundle (`docs/axKit/SPEC.md`): a conversation with a language model over a chat
API, a local server such as llama.cpp's or a service on the internet, shown and heard the way axClaude shows Claude
Code, for a blind developer who uses the NVDA screen reader. Asked by the maintainer on 2026-11-25 as a high
priority, its name and its shape (a chat app, not a general REST tool) his decision the same day; specified the same
day; its first stage built 2026-11-30 (section 8). Requirements are numbered `CH-n.m` and decisions `CH-Dn`; the bundle's
rules, AX-7 (accessibility), AX-8 (keys), AX-9 (the menus), AX-11.11 (the network) and AX-11.12 (what an AI wrote),
are cited by number and not repeated. In axChat's code and documents, "SPEC.md" means this file.

## 1. Summary

The user picks a kind of chat API by name, gives its address and, when it needs one, a key, and presses Go: one step,
since the user has already signed in to the service to get the address and the key. Then it is a conversation: the
user's message in a field, the model's reply arriving into the conversation as it is written and spoken a sentence at
a time, Escape-like keys to stop it, the conversation kept on the user's computer. Every kind of API is a named
dialect: axKit knows a few protocols (the OpenAI-compatible chat API, which llama.cpp's server, LM Studio, vLLM,
Ollama, OpenRouter and Groq all speak; Anthropic's Messages API; Ollama's own chat API) and ships presets over them,
and the user can name presets of their own. The window is the bundle's conversation window, the one axClaude and
axCalc stand on, so what the user hears and presses is what they know.

## 2. Goals and non-goals

Goals:

- G1 A conversation with any language model that a chat API serves, a local one first (llama.cpp's server on this
  computer or the local network), with the same reading, keys and sounds as axClaude's conversation.
- G2 One step to connect: a dialect by name, an address, a key when needed, Go (CH-2).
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

1. llama.cpp's server runs on this computer. The user opens axChat (Start menu, `axKit axChat`, or the Window
   menu's Apps). The connection form: Dialect "llama.cpp server" is selected, its Address field already holds
   `http://127.0.0.1:9931` (the default port of llama-server b12810, the build tested), the Key field is empty. Go: "Connected to llama.cpp server, model Qwen3 8B". The
   message field has the focus. The user types a question, Enter; the reply's sound, then its first sentence is
   spoken while the rest arrives; Done when it ends.
2. A service on the internet that speaks the OpenAI-compatible API: Dialect "OpenAI-compatible", the address the
   service's page gave, the key pasted into the hidden Key field, Go; the models the service lists are offered, the
   first selected, Enter. The connection is kept by its name for next time.
3. Anthropic's API: Dialect "Anthropic", its address filled in by the preset, the key, Go.
4. A reply runs long: Ctrl+I stops it; what came is kept, marked "stopped".
5. The user makes a preset of their own: Session, Connections, New, a name, a protocol, an address and a model, Save;
   it is in the Dialect list from then on.

## 4. Functional requirements

### CH-1 Launch and the window

- CH-1.1 axChat is an app of the bundle (`AxKit.exe chat`, the Start menu entry `axKit axChat`), added as
  `docs/axKit/adding-an-app.md` says; one window per conversation; a second start opens a new window.
- CH-1.2 The window is the bundle's conversation window, `ConversationForm` (docs/axKit/components.md): the
  conversation above (`TranscriptView`, with its reading keys, find and quick keys) and the message field under it,
  with the control area in the field's place for what the window waits on (a choice of model, a question). No second
  window (AX-7.2): the connection form, errors and questions are the window's own notices and forms.
- CH-1.3 `AxKit.exe chat <connection name>` opens straight on a saved connection; with none, the last connection
  used; with no saved connection, the connection form (CH-2). Built (2026-11-30, batch C2): one argument at most, the
  name in any case (in quotes when it has spaces); a name no connection has brings the form, titled "Not connected",
  saying "No connection is kept by the name ..."; a kept connection opens with "Opening <name>" and no form, and a
  failure brings the form with its address; the connection to the server axChat starts (CH-10) opens by starting it.
  Since batch C3 (2026-11-30; the second look at C2, M2): starting a program is an act, so a plain start (no name)
  whose connection used last is the server axChat starts asks first, "Start llama.cpp's server?", on its confirming
  answer ("Start it"; No brings the connection form); a start by name starts it as before, and an AI tool's open of
  axChat is asked first (axChat is a row of `McpTools.StartsAProgram`, docs/axKit/mcp.md MC-6.5a).

### CH-2 Connecting, in one step

- CH-2.1 The connection form (`FormControls`, AX-8.10): Dialect (a list of the presets and the user's own, CH-3),
  Address (filled with the dialect's default address when it has one, and kept when the user changes the dialect
  after typing), Key (a hidden field; empty allowed, since a local server needs none), and the button Go, which Enter
  presses. Nothing else is asked; a model and a name come after.
- CH-2.2 Go asks the server for its models (the dialect's model list) within ten seconds. On an answer: one model is
  taken as it is, several are offered as a list in the control area with the dialect's default or the first
  selected; on a server without a model list (some llama.cpp builds serve one model and list none) the model is
  the dialect's default or none. Then "Connected to <dialect>, model <model>" and the focus in the message field.
  One Go at a time: a Go while the model list of the one before is on its way is refused, "Already connecting"
  (2026-11-30, the second look at C1, L8).
- CH-2.3 A failure says what happened in the server's own words where it gave some, in one notice: the address
  unreachable, the key refused (401 or 403: "The key was not accepted"), not a chat API at that address (404), a
  timeout. The form comes back with what was typed, the key emptied. Built (2026-11-30): the form itself is the
  notice, titled "Not connected", its text the failure, said with it; a kept key the server refused is forgotten, at
  Go and, since the second look at C1 (L3), at a reply refused with 401 or 403 as well (`ChatKeys.Refused`). The
  model list's own failures: no answer in ten seconds, the server unreachable, its answer broken off ("The server
  closed its answer before its end"), and the window closing before the answer ("Cancelled before the server
  answered"); none throws out of the request (L5).
- CH-2.4 The connection is kept by a name, the dialect's and the address's host at first ("llama.cpp server,
  localhost"), changeable in Session, Connections. A kept connection opens with no form. Session, Connect to... lists
  them; Session, Connections edits and removes them. Built (2026-11-30, batch C2, `AxChat.Core/Connections`): every
  connection that answered is kept in the settings by its name with its dialect, address and model, never its key;
  the same dialect and address again keeps its name and takes the new model, another of the same host gets a number
  after the name ("llama.cpp server, 127.0.0.1 2"); the one used last is the settings' `lastConnection`. Session,
  Connect to lists the kept connections in the field's place, the one used last selected, and "A new connection: the
  form" last; with none kept it is the form. Session, Connections lists them with their models; Enter on one opens
  its form, the name to change ("Type the connection's name", selected so that what is typed replaces it; an empty name or one another connection has is
  refused with why) with Save, and the button "Remove this connection" (its letter, Alt+R, from anywhere in the form), which removes it at once and closes the form. The address is changed by a new
  connection, not here. The connection to the server axChat starts is one of them, "llama.cpp server, started by
  axChat", kept without an address, since its port is new at every start (CH-10).
- CH-2.4a **Another address never receives the conversation silently** (2026-11-30, the second look at C1, M2):
  Go to an address other than the one the conversation was held with (`AddressRule.Same`: scheme, host, port and
  path, a last slash aside), while the conversation holds a turn, asks "Start a new conversation?" as Ctrl+N does,
  the list on its confirming answer, New conversation: the conversation gone, then connected to the new address with
  the caution written again. No keeps the connection and the conversation as they were, "Still connected as before".
  A connection to the same address, or with no conversation yet, is taken at once. Since the second look at C4 (H1,
  2026-11-30) the conversation is compared by the server it was held with (`HeldServer`: the address's canonical form
  in memory, the server axChat starts one server whatever its port; in a kept file a keyed mark, HMAC-SHA256 of that
  form with a key of the Windows account's, `AppPaths.ChatServerMarkKeyFile`, DPAPI, so that the file never holds the
  address or the host). A conversation **opened** (CH-5.3) never reaches another server silently: at its opening while
  connected elsewhere, at the first connection after an opening, and at each message while unanswered, the question
  "This conversation was held with another server: send it to <host>?" is asked before anything is sent, its text
  naming the kept connection it was held with (or "a server that is not among your kept connections", or "a server its
  file does not name" for a file without a mark), its list starting on the safe answer, **Keep it here unsent**
  ("Kept here and not sent to <host>": the conversation stays shown, nothing is sent; its text says "Nothing of it is
  sent to <host> unless you say so", the second look at C4b, L-f), and **Send it to <host>**,
  which takes that server as the conversation's, writes the line "It goes on with ..., at your word" and its caution,
  and sends the message waiting when the question came from Enter. A connection while the conversation's server is no
  longer connected (stopped) is taken at once and asks the same, since connecting sends nothing of it. **No
  connection while a reply is coming** (the second look at C4c, M1): a Go or a server start that answers off the
  window's thread while a reply is coming is not taken and asks nothing, "A reply is still coming: Ctrl+I stops it
  first; still connected as before" (or "...; not connected"), and so is New conversation answered after a reply began;
  the message waiting for its reply stays in its conversation.
- CH-2.5 The model is changed in a conversation with Session, Choose the model (the list of CH-2.2); the change holds
  from the next message. Built (2026-11-30, batch C2): the server's model list is asked again, off the window's
  thread, and offered in the field's place with the model in use selected; Escape says "The model stays <model>".
  The choice is said and written into the conversation, "The model is now <model>, from the next message", with the
  caution for that model when the conversation has none for it (CH-6.1); the title, the status bar and F8 follow;
  the kept connection takes the model, so that the next opening uses it when the server lists it. Session, Models
  offers the same as "Use it in this conversation" (CH-10.3).

### CH-3 Dialects: protocols in code, presets as data

- CH-3.1 A **protocol** is one class of `AxChat.Core` for one kind of chat API (root rule 12: everything read from
  or sent to it goes through that one place): how a request is made from the conversation, how the stream is read,
  how its events become axChat's own (CH-3.4), how the model list is asked and read, how errors are read. The first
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
  in `Documents\axKit\axChat\dialects` (AX-5.11), made and changed in Session, Connections, New dialect, or in axJSON.
- CH-3.3 A dialect that does not read, or names a protocol axChat does not have, is listed with why and cannot be
  chosen; nothing in a dialect is ever run, and a dialect names no program.
- CH-3.1a The stream's lines as the standard ends them (2026-11-30, the second look at C1, L2): a CRLF, a line feed
  or a carriage return alone, a CRLF split across two reads one end; a byte order mark at the start dropped; nothing
  after `data: [DONE]` read, also in the same read (`StreamLines`).
- CH-3.4 **axChat's own events**: every protocol's stream becomes the same few: `TextDelta`, `ThinkingDelta`,
  `ToolCallAsked` (the tool's name and its input as text), `Finished` (why: the model ended, the length limit, the
  user stopped it, a refusal), `Usage` (tokens in and out), `Failed` (the error's words). The window knows these and
  nothing of any API. What reaches the user is raised as kinds of event at the door (root rule 13, `EventKind`):
  a reply arriving, Done, Failed; a new moment gets its kind first.

### CH-4 The conversation

- CH-4.1 The message field as axClaude's: Enter sends, Shift+Enter a new line; the field empties when the message is
  sent; Ctrl+Up and Ctrl+Down bring back the messages sent before (not built in stage 2: they are the bundle's
  line keys in a field of several lines (bundle AX-8.19; the paragraph keys until 2026-11-30), as in axClaude, where the messages sent come back from menu items; to
  settle with stage 3). Ctrl+Enter sends as Enter does (AX-8.10 rule 3). A message is refused, and said why, while
  a reply is still coming or before a connection.
- CH-4.2 The conversation's lines as axClaude's, with the same jump keys: the user's message under `you:`, the
  model's reply under the label of CH-4.3, the exchange markers between turns, a heading of the reply a heading
  (FR-3 of axClaude, its Markdown made plain by the same rules as `ClaudeCodeMarkdown`'s, which move to the shared
  pieces on this second use, root rule 4). Built: the rules are `AxKit.Core/MarkdownPlain` since 2026-11-30, moved
  unchanged; a heading of the reply is a heading one level deeper than its marks, the markers the only level 1; Enter
  on a line of the conversation quotes it into the message field as `> ` and the line.
- CH-4.3 The reply's label says whose words they are (AX-11.12): `ai:` (section 7: the word is the maintainer's to
  hear). The thinking, where a model gives it, is under `thinking:`, hidden until Options, Show the model's thinking.
- CH-4.4 Arriving: the reply's sound as its first words arrive; the text goes into the conversation as it comes, a
  line at a time, never moving the caret (AX-7, rule 1); it is spoken a sentence at a time, joined as axClaude joins
  a reply's lines (`Arrivals` and `Utterance`), and not at all while the user reads elsewhere and has turned
  Options, Speak replies off. Done when it ends, after its last words. Built: the events are taken in batches of
  100 ms on the window's thread; a sentence is said once its end has come (a full stop, a question or exclamation
  mark, an ellipsis, followed by a space, or the end of a line), and the rest at the reply's end; a line that ends
  with a pause of its own (a heading with a colon) joins the next, as `Utterance` joins. The working music plays
  from the message's going until the first words. Options, Speak replies (on at first) turns the speech off.
- CH-4.5 Stopping: Ctrl+I, axClaude's interrupt key since 2026-11-26 (AX-8.18 rule 2; Shift+Escape until then),
  cancels the request at once; what came stays, followed by the line "stopped"; "Stopped" is said, and nothing more of
  the reply. Escape in the field is the guard axClaude has (it only speaks). A reply stopped before its first words
  takes the message back out of the conversation and into the empty field.
- CH-4.6 The end said when it is not the model's own: "Cut off at the length limit", "The model refused", "Failed:
  <the server's words>". A limit of requests (429) says how long the server asks to wait, and nothing is sent
  again by itself. A reply that brought no words, whatever its end, takes its message back out of the conversation,
  and the words of the end say where it went (2026-11-30, the second look at C1, L6): "The message is back in the
  field" when the field was empty, and when it held other text, which stays, "The field held other text: the
  message is written out at the end of the conversation", under the line `ChatTranscript.TakenBackLine`. Every reply
  ends, said once (M1): a chunk of another shape gives nothing and never stops the reading; an answer that cannot be
  read at all is "Failed: The server's answer could not be read" (`ChatErrors.Unreadable`, the request's last
  guard, and the window's own when a request ends without an end); a reply whose finish came is finished when the
  connection drops before `[DONE]` (M3).
- CH-4.7 On demand, never spoken by itself: the model, the tokens of the last reply and of the conversation (the
  status key, F8 as in axClaude), how long the reply took.
- CH-4.8 A new conversation (Ctrl+N in Session) starts empty on the same connection; Save conversation as text
  writes the conversation as the view shows it. Ctrl+N asks first while the conversation is kept nowhere, and not
  while it is kept (CH-5.3).

### CH-5 The history and the context

- CH-5.1 The APIs remember nothing between requests: every message is sent with the whole conversation before it,
  as the protocol shapes it, after the connection's system prompt (Session, Connections; empty at first). Built
  (2026-11-30, batch C4): the system prompt is a field of a kept connection's form ("Type the system prompt, sent
  first with every message on this connection; empty sends none", several lines, Ctrl+Enter saves), kept with the
  connection in the settings (`KeptConnection.SystemPrompt`, 32768 characters at most), encrypted for the Windows
  account (the second look at C4, H2, decided under the maintainer's strictest-policy words): the file holds it only as
  `sealedSystemPrompt`, a DPAPI blob for its own purpose (`UserSecret` with a purpose, L5), never in plain text, so
  never in a `.bad` copy either; a plain `systemPrompt` of a settings file of batch C4 (never released) is not read,
  and the next save writes the connection without it (the second look at C4b, L-b); the `.bad` copy the bundle keeps
  of a file that did not read whole is kept for mending with every `systemPrompt` member taken out, and one that is no
  JSON and still names one is removed, which the load's error then says; one this account cannot read is none. It goes first in every request from the next
  message, of the connection in use too ("System prompt saved, sent from the next message").
- CH-5.2 When the server says the conversation is longer than the model takes, axChat says so in one notice and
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
  model takes: ... The system prompt is always sent: Session, Connections changes it" (`ContextShortening.NothingFits`).
  The server's words are taken only in the forms named (L7): a type or a code that says so, or a message that begins
  as llama.cpp's or the services' do, ASCII digits, a number past an int none. Accepted,
  the exchanges are marked (`Turn.LeftOut`), never sent again, stay in the conversation with " (not sent)" at the end
  of their two markers and a line of axChat's own ("Exchange 1 is left out of what is sent from now on, so that the
  conversation fits the model; it stays here, marked not sent"), are kept so in the kept file, and the message goes
  again in an exchange block of its own; the failed one stays with its Failed line. Sent to a server the
  conversation was not held with (an opened one), it asks CH-2.4a's question first, whose Keep it here unsent puts the
  message back (the second look at C4b, L-a), as does its Send it refused because the connection changed meanwhile
  ("The connection changed meanwhile: the conversation stays here, not sent. The message is back in the field"); its
  text says that Send it sends "the conversation without the oldest exchange" (or "the 3 oldest exchanges"), not the
  whole conversation (the second look at C4c, L3).
- CH-5.3 Conversations are kept in `Documents\axKit\axChat\conversations`, one JSON file each, named by its first
  message and the date, and are opened again from Session, Open a conversation, where they go on. Options, Keep
  conversations turns the keeping off (section 7: on or off at first is the maintainer's choice). A kept
  conversation holds the dialect's and the model's names, never the key or the address's query. Built (2026-11-30,
  batch C4; `KeptConversations`), with three decisions against these words: **off until turned on** (section 7,
  decided 2026-11-25; local-system.md D4): while Options, Keep conversations is off nothing of a conversation is
  written anywhere (Save conversation as text stays the user's own act); **encrypted** (D1): the file's JSON is
  encrypted for the Windows account (DPAPI through `UserSecret`), never plain JSON on disk; **named by its date and
  time and a number** (`2026-11-30 1612 1.axchat`, the minute the first message went), never by its first message,
  since a file's name is no secret (ASCII digits alone, L6). The file holds the turns (the exchanges left out marked),
  the names of the dialect and the model, and the server it was held with as a keyed mark (CH-2.4a; the second look
  at C4, M2: the connection's name, which holds the host at first, is no longer kept; a file of batch C4 that holds it
  is read without it), never a key, an address, a host or the connection's name. Its JSON is protected for its own
  purpose (`KeptConversations.Purpose`, L5; a file of batch C4, protected without one, is read as before, and written
  again with it as its window opens it, `KeptConversations.ReadHeld`, the second look at C4b, L-c, keeping the time the
  file was last written, so that opening it never renews its retention, the second look at C4c, L2; a key kept without
  its purpose likewise as it is read). An opened conversation's file keeps its own dialect's and model's names until
  the conversation is held again with a server (L-e). While keeping is on the conversation is written after each reply and when exchanges are
  left out, off the window's thread, one step after another (`KeepingSteps`; a step never throws: whatever fails
  becomes its words, L4); the window's close waits for the last step two seconds at most, and a write still unfinished
  then is said in the log in fixed words (the second look at C4b, M-c). *One window per file* (M1): a new file takes its name in one step, written whole beside its place and moved
  there only where no file has that name (a move that never replaces), the next number otherwise, so that two windows
  never take one name; the window holds the file (a named semaphore of its path, `KeptHold`, so one axChat window at
  a time in this Windows session) while it is shown, and
  another window that opens it is told "This conversation is open in another axChat window" and does not open it;
  each later write replaces the file only while it is there (Windows' replace), and when it is gone, removed outside
  the window, the conversation is no longer kept, "The conversation is no longer kept, since its file is gone: ...",
  and the file is never made again; a write that fails after Ctrl+N is said with the conversation's date (L1); a
  removal waits for the writes before it. Turning it on
  keeps the conversation shown at once ("Conversations kept, encrypted for your Windows account, for a month: Session,
  Open a conversation brings one back"); turning it off writes nothing more and leaves what is kept ("Conversations
  not kept from now on; those kept stay until you remove them or they are older than a month"). A write that fails is
  said once and written as a line of axChat's own, never logged with its words. *Session, Open a conversation*: an
  `AxKitList` in the field's place, "Open a conversation, Delete removes one", the kept ones newest first, each by its
  date and its first words ("30 November 2026, 16:12: Name three colours"), decrypted only for the list, off the
  window's thread; one this account cannot read says so and cannot be opened. Enter opens it where it ended, in
  place of the conversation shown (after the question "Open it in place of this conversation?" when that one is kept
  nowhere): a line naming it and the kept connection it was held with, the caution for the model that wrote its
  replies (CH-6.1), its exchanges; then, connected to the server it was held with, that connection with its caution and
  "Opened the conversation of ..., it goes on with <host>, model ..."; connected to another, CH-2.4a's question
  before anything is sent; not connected, that the first connection asks. The kept connection is never opened by
  itself (a conversation opened goes on in the same file). *A reply and an opening never overlap* (the second look at
  C4b, M-a): Open a conversation, Enter on one, and the opening's last step are each refused while a reply is coming
  ("A reply is still coming: Ctrl+I stops it first"); while an opening is read a message is refused ("A kept
  conversation is being opened: the message stays in the field"), and so are a second opening ("A kept conversation
  is being opened already", the second look at C4c, L6) and Ctrl+N ("A kept conversation is being opened: a new
  conversation waits until it is shown", L5); a reply is added only to the conversation it was
  asked in (`Conversation.Identity`): a conversation cleared under a reply stops it, and its end adds and keeps
  nothing ("The reply to the conversation before ended; it is not part of this one"). Turning keeping on while the conversation shown was removed
  says that it is not kept again, from the next conversation on (L3). Delete asks "Remove this
  kept conversation?" on Keep it (a removal cannot be undone); Remove it deletes the file, the list stays without it
  or closes when none is left, and the conversation shown, when it was that one, is no longer kept. Ctrl+N starts a
  new conversation without its question while the one shown is kept ("New conversation; the one before is kept"), and
  CH-2.4a's question says it stays kept. *Retention* (D4): Options, Keep conversations for (a week, a month, a year,
  until removed; a month at first), a list in the field's place; at axChat's start the kept files last written longer
  ago are removed, but for one another window holds, said once and written as a line ("2 kept conversations older than
  a month were removed"), and a kept file's own leftover temporary file (its name, a dot, 32 hexadecimal digits,
  `.tmp`) older than the retention with them (L2). Only files named as kept conversations, and their own leftover
  temporary files, are ever listed, opened or removed.

### CH-6 What the model wrote says so (AX-11.12, root rule 11)

- CH-6.1 The first time a connection is used, and in the F1 text, the caution of `AxKit.Core/AiCaution.Written`: the
  replies are a model's, can be wrong, and axKit checked nothing of them. Built as `AiCaution.Replies`, written by
  `ChatTranscript.AddCaution` at every connection to a model the conversation has no caution for, and again after
  Ctrl+N's new conversation and CH-2.4a's, so that the conversation and its saved text always carry it (2026-11-30,
  the second look at C1, L1; until then it was written once a window).
- CH-6.2 A reply's code is text: nothing in a reply is run, opened or sent anywhere by axChat; copying it is the
  user's act.
- CH-6.3 A tool call the model asks for (`ToolCallAsked`) is shown as a line, "The model asked to use <tool>; axChat
  runs no tools", and the turn ends there (CH-D6). Tools are a later version, designed with their caution from the
  start, never a default.

### CH-7 The network and the key (root rule 8, AX-11.11)

- CH-7.1 axChat is the third place where axKit's own code makes network requests (after the updater and the report
  sender): to the address of the connection the user chose, and nowhere else; no request is made before Go, and none
  while the window is idle. Since batch C2 (2026-11-30) "Go" includes the opening of a kept connection (at the start,
  the one used last, CH-1.3) and the Session commands that ask the server (Choose the model, Models, a load or an
  unload, whose end is watched once a second until it comes); the server axChat starts is asked for its health every
  half second until it answers, then once for its models without the key, which it must refuse (CH-10.1, CH-10.6). Every request is the one HTTP client's (`AxKit.Core/AxKitHttp`) and carries its
  `Outside call` comment (B-17). `PRIVACY.md`, `README.md`, `docs/axKit/README.md`, `SECURITY.md`, AX-11.11 and
  `tools/outside-calls.ps1`'s tables change in the build's first commit that makes a request.
- CH-7.2 **https to every server, this computer included** (batch C5, the maintainer's answer of 2026-12-01;
  `AddressRule`, `ServerTrust`): plain `http://` is refused for every address, the loopback and the local network
  included, before anything is sent, with why and what to do: "axChat speaks only https, so that nothing of a
  conversation crosses any network in the clear, this computer's included: type the server's https:// address, or
  use the server axChat starts, which speaks https (Session, Start the server)". An address typed without a scheme
  is taken as `https://`; an address with a name and password, a query or a fragment is refused; one with a path is
  kept (a service's `/api`). A kept connection of an earlier version with a plain `http://` address stays with its
  name and system prompt, and its opening brings the connection form with those words and its address to change.
  *The server's certificate*: one Windows verifies (it chains to an authority this computer trusts and names the
  server: a Tailscale `*.ts.net` name with `tailscale cert`, an internal authority the computer trusts) is taken.
  Otherwise (self-signed, an authority Windows does not know, a name that does not match) the connection is stopped
  before the request goes out, and a notice asks once, "Trust this certificate for <host>?", with why Windows could
  not verify it, its SHA-256 fingerprint read in groups of four, its subject and its dates; its list starts on **Do
  not trust** and says why (trusting is the choice that needs care: a refusal-first question): its buttons stand in
  that order, Do not trust first (Enter and Escape, and the first button Tab reaches from the words), then
  **Trust this certificate** (Alt+T), which connects again (the second look at 3923521d, M1). A refused certificate is
  the reason said only when the request failed for it: each Go forgets what an earlier request refused, so a server
  down after a refusal is "could not be reached" (M2). A secure connection that fails before any certificate is seen
  (a server that speaks plain http at an https address) is said so, "The server at <host> did not answer over https.
  axChat speaks only https; a server without it is not used.", never as a certificate not trusted: the trust check
  marks each request it saw (`ServerTrust.Checked`; the second look at 28cff993, C5c, M1). The certificate is named
  only when the check refused it for that request (`ServerTrust.RefusedFor`): a handshake that failed after the
  certificate was taken (the server asked for a client certificate, or ended it with an alert) is "The server at
  <host> could not be reached: the secure connection failed after its certificate was accepted, before the request
  went out" (the second look at 1efae85d, L3). A handshake that gave the check no certificate at all is "The server
  at <host> could not be reached: the server gave no certificate, so the connection was stopped before the request
  went out", never a certificate not trusted, and no trust is asked (`ServerTrust.GaveNoCertificate`; the second look
  at 3f36a19a, L6). The client's last guard
  refuses a request whose address is not https in both of its ways of sending, `SendAsync` and `Send` (C5b, L3; C5c,
  L3). A trusted fingerprint is kept with the connection
  (`KeptConnection.Certificate`, sealed in the settings, AX-5.6: a pin written in by another program is not used, and
  each connection asks again, "...changed outside axKit and are not used"; a file with pins and no seal at all is
  such a file, L4); a later different certificate for that host and port is refused
  with both fingerprints said ("The certificate of <host> is not the one you trusted for it, ... The trusted one's
  fingerprint is ...; this one's is ..."), never asked about again, until the user removes the trusted one in
  Session, Connections, the connection's form, **Forget the trusted certificate** (Alt+T). The pin is one per host
  and port (M3): every kept connection to that server keeps the same fingerprint, Forget the trusted certificate
  forgets it for all of them, removing a connection keeps the pin while another kept connection to that server
  trusts it, and connections to one server that trust different fingerprints (a file of an earlier build or written
  by hand) keep none, said at the start ("Two connections to one server trusted different certificates, ..."), and
  the next connection asks. axChat never takes every certificate, and its client refuses any request whose address
  is not https at the moment it is sent, whatever was checked before (`AxKitHttp.ForChat`, L3: "its address is not
  https, and axChat sends nothing but over https"). The server axChat starts is trusted by its own certificate's
  fingerprint alone, with no question, while it runs: its pin goes when it ends, and a connection typed to its
  address never keeps it (CH-10.1; L6). The 2026-11-30 rule (plain `http://` for this computer and the local
  network) and C1b's L7 questions of `.local` names and internal https are settled by this one. A server on this
  computer or the local network (`AddressRule.IsLocal`) is reached with no proxy, one on the internet through the
  system's proxy (`AxKitHttp.ForChat`, one client of each kind a window, each asking the window's `ServerTrust`);
  neither follows a redirect, so that no request goes to an address the user did not give.
- CH-7.3 The key is kept for the Windows account alone (`AxKit.Core/UserSecret`, DPAPI), in a file of its own per
  connection, never in a settings file, never written to the log, never shown again (the form shows "a key is kept;
  type a new one to change it"), and never in a report (F4) or Copy diagnostics. The kept keys are read once, as the
  form opens, off the window's thread (`ChatKeys.KeptNames`, the files this account can read), and the Key field's
  name follows the address typed from them without a read at each key press; Go reads the key, keeps a new one and
  forgets a refused one off the window's thread, as Forget the kept key does (root rule 3; the second look at C1, L4).
- CH-7.4 The log holds numbers and fixed words only (a status code, a duration, a count of tokens), never a message,
  a reply, an address's path or query, or a key.
- CH-7.5 **Nothing of the conversation leaves the window by axKit's own means** (`local-system.md` D1, D2; 2026-11-30,
  the second look at C1, H1, which found its replies in the recent actions and so in a report's fuller form and in
  AI help's context): axChat is a row of `McpTools.NeverReadApps`, as axPass and axClip are. Its window records no
  announcement in its recent actions, only its commands and the titles of its notices (RP-4.2); serves no pipe to
  the AI tools, which never list, read or run anything in it (docs/axKit/mcp.md MC-4.6); refuses AI help, Shift+F1
  and every other ask, with "AI help is not offered in axChat: what this window holds stays on this computer"
  (ai-help.md AH-1.5); and its report form says "Nothing of the conversation is in this report: axChat adds its
  commands and the titles of its notices alone." as it opens. `PrivateWindowsTests` keeps the next app of the kind
  from being missed.

### CH-8 Menus, keys, texts, settings

- CH-8.1 The bundle's menus (AX-9.1): Session (New conversation, Open a conversation, Connect to..., Connections,
  Choose the model, Save conversation as text, Close), Context, Options (Speak replies, Show the model's thinking,
  Keep conversations, the sounds), Window, axKit, Help. Built (2026-11-30, batch C2), Session: Connect to,
  Connections, Choose the model, New conversation, Save conversation as text, Forget the kept key; then the server
  axChat starts (CH-10): Start the server, Stop the server, Models, Choose the server program, Choose the model
  folder, and (batch C3) Safety, on F7, the bundle's read in full (CH-10.6), and (batch C5) Block the server's
  traffic (CH-10.7); then Exit. Batch C4 (CH-5.3): Open a conversation after New conversation, and in Options, Keep conversations (a check item) and Keep conversations for after Show the model's thinking; Delete in Open a conversation's list is `AxChatKeys.RemoveKept`.
- CH-8.2 Every key in `AxChatKeys`, one table (AX-8); the conversation's keys are the conversation window's own and
  the same as axClaude's wherever they do the same thing.
- CH-8.3 Settings in `%APPDATA%\AxKit\axChat.json` (the connections by name, dialect, address, model and system prompt; the
  options, Keep conversations and Keep conversations for among them); the keys and the conversations elsewhere, as above.

### CH-9 Tests

- CH-9.1 Each protocol is tested from recordings of the real stream of a real server (llama.cpp's first), kept under
  `tests/fixtures/chat/<protocol>`, recorded with a key never written into them and read for personal data before
  they are committed (rule 6): the requests it makes for a conversation, each stream read into axChat's events,
  the errors.
- CH-9.2 Window scripts on the hidden desktop against a stand-in server of the runner's own on this computer, which
  plays a recorded stream: connect, a reply heard, stop, a failure, a kept connection; the live check against a real
  llama.cpp server joins `tools/upstream.ps1` as llama.cpp's entry. Built (2026-11-30): the recordings are
  `tests/fixtures/chat/openai-chat` (llama-server b12810, recorded with `tools/ChatRecord`, its README); the stand-in
  is the runner's (`tools/AxAutomate/ChatStandIn.cs`), asked for by a script's header line `# Chat stand-in: <port>`,
  a listener on 127.0.0.1 for the script's time alone that answers with the recordings byte for byte in their
  timing, chosen by the address the script types (`https://127.0.0.1:<port>/<models recording>/<reply recording>`;
  since batch C5 over TLS with a certificate it makes at its start, which each window trusts once at the question of
  CH-7.2, and a models recording written `renew-<recording>` makes it take a second certificate once answered, the
  changed one; the stand-in of llama-server reads its key files at its start and answers over TLS with them, writes
  whether they were gone by its first request with the key, and ends at its start with code 4 for a file
  `stand-in-exit` in the model folder; script 12 the changed certificate and a kept plain http connection);
  the scripts are `tests/scripts/axChat` 01 to 04. The entry in `tools/upstream.ps1` waits for stage 3 (the launcher).
  Batch C2 (2026-11-30): the router's recordings are `tests/fixtures/chat/llama-router` (b12810 started as axChat
  starts it, its `--help` among them); the chat stand-in answers an address under `/router` as the router does, with
  the state a load and an unload change (`tools/LlamaStandIn/RouterState.cs`); the stand-in of llama-server itself is
  `tools/LlamaStandIn`, built beside the runner, whose path a script with the header line `# Llama stand-in` writes
  into axChat's settings: started by axChat, it writes the arguments, the environment's `HF_` and `LLAMA_` names, the
  key file's fate and the preset to a file the script compares, and answers with the recordings, so that no script
  starts the real server; while such a script plays the runner plants an `HF_TOKEN` and a `LLAMA_ARG_HOST` of no
  worth in the windows' environment, which the launcher must leave out. Scripts 05 (start and stop the server), 06
  (list and load a model), 07 (a kept connection opened by name) and 08 (choose the model). Batch C3 (2026-11-30): the
  stand-in reads its key from `LLAMA_API_KEY` and writes whether its environment held any other name of llama.cpp's,
  Hugging Face's or ggml's or a proxy's (the runner plants `GGML_BACKEND_PATH` too) and whether its working folder is
  its own; it finds the recordings through a file the runner writes beside it, since the server gets no name outside
  the launcher's list; a file `stand-in-connect` in the model folder makes it try a closed port of this computer's own
  network address (192.0.2.1 on a computer with none), which nothing outside the computer receives. Script 09 (the
  watchdog stops the server and says why; a changed program asked about); Windows' socket tables captured for the
  watchdog's tests are `tests/fixtures/chat/sockets` (their README). Batch C4 (2026-11-30): a reply of several
  recordings joined by `+` in the address (`/models/reply-short+too-long+reply-short`) answers the address's chat
  requests in turn, the last for every one after it; scripts 10 (Keep conversations turned on, a reply kept in a file
  that holds no word of it, Open a conversation lists it and goes on, Delete with its question) and 11 (the
  shortening offered from the recording `too-long`, accepted, declined, and with nothing to leave out); script 07
  gives a connection its system prompt. The kept files of a script are in its own home's `Documents\axKit`.

### CH-10 The llama.cpp server axChat starts (batch C2, 2026-11-30; `local-system.md` section 4)

- CH-10.1 **The launcher.** llama.cpp is an outside program the user installs; its program (`llama-server.exe`) and
  the folder of model files are the user's choices, Session, Choose the server program (the Windows file picker; a
  program that is not an `.exe` is refused, since a script's arguments would be read again by a command interpreter)
  and Session, Choose the model folder (the folder picker), asked for by Session, Start the server when none is
  chosen. Start the server starts it as a child with exactly `--host 127.0.0.1 --port <a free port> --cors-origins
  localhost --no-ui --offline --models-dir <the model folder> --models-preset <axChat's preset> --models-max <n>
  --ssl-key-file <the start's key file> --ssl-cert-file <the start's certificate file>` (batch C5: https on this
  computer too; `ServerCertificate`: a self-signed certificate axChat makes for 127.0.0.1 and ::1, an ECDSA P-256
  key, valid for a year, kept with its private key in `%LOCALAPPDATA%\AxKit\axChat-server-certificate.key`, DPAPI for
  the account and its own purpose, made again a month before its end or when it cannot be read; at each start its key
  and certificate are written as PEM into a folder of that start alone under
  `%LOCALAPPDATA%\AxKit\axChat-server-start`, whose access list lets in this Windows account alone, and removed as
  soon as `/health` answered and at every other end of the start: a refusal, a server that ended or did not answer,
  the window closed meanwhile, an exception; the folder's name is set before anything is written, and a folder an
  earlier start left behind is removed at a later start, `ServerKeyFiles` (each start's folder is named by its
  process's id, and a sweep removes only folders whose process has ended or that are older than ten minutes, each on
  its own, so that two windows starting a server at once never sweep each other's: the second look at 3923521d, L5);
  axChat trusts that certificate alone for
  its server, by its fingerprint, with no question; "Not started: axChat's certificate for its server could not be
  made or kept" where it cannot be; `LlamaServer.Arguments`; `n` is the settings' `modelsMax`, from 1 to 16, 1 at first on a computer of 7 GB: the
  router unloads the model used least long ago to load another; never 0, which the router reads as no limit) and never
  `-hf`, `-mu`, `-dr` and their kin, a `--*-default` preset, `--connect`, `--tools`, `--agent`, `--ui`, any MCP option,
  `--api-key` or `--api-key-file` (`LlamaServer.Forbidden`). Its working folder is the program's own folder, for its
  help and its start alike: ggml loads its backend libraries from the working folder, and a library put into the model
  folder was loaded into the server and its model processes when that folder was the working folder (the second look
  at C2, H1). Its environment is a fixed list of the window's names alone, `NUMBER_OF_PROCESSORS`, `SystemDrive`, `SystemRoot`, `TEMP`, `TMP`, `USERPROFILE` (b12810's
  router does not start without it: "Failed to determine HF cache directory", tried by hand on 2026-11-30), `windir`
  and `PROCESSOR_*`, so that no token, download address, library path (`GGML_BACKEND_PATH`), proxy, certificate,
  profile folder of settings (`APPDATA` and `LOCALAPPDATA`, dropped in the second look at C3, L8) or option of
  llama.cpp's comes in by it (M1), a `PATH` of Windows' own folders alone, `%SystemRoot%\System32;%SystemRoot%`, never
  the user's (the last look at C3c, M1: a GPU build's libraries belong in the program's folder, where they join the
  approval), and the key (`LlamaServer.Environment`); its `--help` gets the same names without
  the key, and runs in a Windows job of its own under its time limit (`LlamaServer.CleanEnvironment`, C3b L1). The
  key in the environment is never on disk; a program of the same Windows account can read a process's environment as
  it can its command line, so the key keeps out other accounts and what cannot read the server's process, not a
  program of this account (C3b L4). The port is free in Windows' tables, of
  the dynamic range 49152 to 65535. The key is a new random one for each start, kept in the window's memory alone and
  handed to the server in its environment as `LLAMA_API_KEY` (in b12810's help, `--api-key`'s variable), never on its
  command line and never in a file (H2, H3): the router hands its environment to the model processes it starts, which
  then refuse a caller without the key too (tried with b12810: 401 without it), where with the key in a file they took
  any caller of this computer and their prompt cache let a conversation be guessed back. A build whose help does not
  name `LLAMA_API_KEY` is refused with why. The server runs in a Windows job (`AxKit.Core/ChildJob`; where Windows gives
  none, or the server cannot be put into it, it is stopped and the start refused with why, L1) with no window and its
  output unread: it and every model process end with the window, at Session, Stop the server ("llama.cpp's server is
  stopped"), and when axKit ends however it ends. A server that ends by itself is said, "llama.cpp's server
  ended by itself, code <n>. Session, Start the server starts it again", and a connection to it is gone. Once it
  answers (`GET /health`, within 120 seconds, else it is stopped and that is said) and the checks of CH-10.6 before the
  key passed, axChat connects to it as Go connects, with its key, and keeps the connection "llama.cpp server, started by axChat" (CH-2.4). The start is an
  `Outside call, program, llama-server` (`outside-calls.md`).
- CH-10.2 **The option check.** Before each start the program's `--help` is read once (15 seconds at most) and the
  start refused, with the reason in a notice "Not started", when an option axChat passes is not in it: "This
  llama-server does not know the option --x, which axChat starts it with to keep it on this computer. axChat was
  tested with build b12810; a build of that age or newer is needed" (`LlamaServer.Missing`, tested against the help
  of b12810). The other refusals say what to choose again: no program, a program or a folder no longer there, a key
  that cannot be kept, no free port.
- CH-10.3 **Model management** (Session, Models), at any connection to llama.cpp's router: the models of
  `GET /models` in the field's place, each with its state ("not loaded", "loading", "loaded", "idle" (the router's `sleeping`), "failed to
  load"), the model of the conversation selected; Enter on one offers "Load it" (or "Unload it" for one loaded,
  loading or idle) and "Use it in this conversation" (CH-2.5). Load and Unload are `POST /models/load` and
  `POST /models/unload` with `{"model": ...}`; "Loading <model>" is said at once, then the list is asked once a second
  until "<model> is loaded" (ten minutes at most) or "<model> could not be loaded: the server's process for it ended
  with an error" (the router's `failed: true`); the router's refusals in its words ("model is already running", "The
  server has no model of that name"). A server without model management says "This server has no model management:
  only llama.cpp's server started without a model, as axChat starts it, has one". axKit's code never calls the
  router's `POST /models` (it downloads, and by b12810's source does not honour `--offline`, `local-system.md` 9.1)
  or `DELETE /models`: `RouterTests` reads every source of `src` for a DELETE and for any path of `/models` outside
  `RouterModels` and `OpenAiChat`, and holds every request of `RouterRun` to the four it may make.
- CH-10.4 **The preset** (`--models-preset`) is written by axChat at each start from the user's choices, never by
  hand (`ModelPreset`, `%APPDATA%\AxKit\axChat-models.ini`): `version = 1` and a section for the chat model, named as
  the router names its file so that the router lists it once, with `model = <its file>` and `load-on-startup = true`.
  The chat model is the model last chosen on the server axChat started (at its connection or Choose the model). The
  writer takes an embedding model (`embedding = true`, `pooling = mean`) and a reranker (`rerank = true`) as data
  for the collections stage; no other key is ever written, and a name or a file with a line end, a bracket, an equals
  sign or a semicolon is refused.
- CH-10.5 **What is heard**, through the window's announcements with the bundle's kinds of event (root rule 13; no new
  kind, no new sound): "Starting llama.cpp's server" (Busy), then the connection as Go's (Ready); "llama.cpp's server is
  stopped" (Done); "... ended by itself" (ProgramEnded); "Loading <model>" (Busy), "<model> is loaded" and "is
  unloaded" (Done); a refusal or a failure (Failed, the notice's sound where a notice shows); since C3 "llama.cpp's
  server was stopped: ..." (ProgramEnded) and Session, Safety (Said).
- CH-10.6 **The approved program and the watchdog** (batch C3, 2026-11-30; `local-system.md` section 6; the code
  `ProgramApproval`, `HeldProgram`, `ProgramFile`, `SocketTable`, `ServerWatch`, `Watchdog`). *The approval* covers
  the server's code, not the program alone (the third look at C3, H-d: b12810's `llama-server.exe` is a launcher of
  10 KB that loads `llama-server-impl.dll`, and through it `llama.dll`, `ggml*.dll` and the rest of its folder): the
  program and every library in its folder (each file whose name ends in `.dll`), each by its name and SHA-256, the
  program first, said as one fingerprint (the SHA-256 of a line per file: its kind, its name, its SHA-256). Session,
  Choose the server program reads them off the window's thread, keeps them in the settings (`serverFiles`; the
  `serverProgramSha256` of earlier versions approves nothing, so the first start asks again), writes the approval into
  the conversation as a line of axChat's own ("The server program llama-server.exe is approved with the 29 libraries
  in its folder: their fingerprint is ...") and says it in short ("approved with 29 libraries; their fingerprint
  begins 1a2b 3c4d"). Before each start every one of those files is opened for reading alone, others allowed to read
  it alone, its SHA-256 taken through that handle, and held so until the server ends (`HeldProgram`), so that none can
  be written, renamed, replaced or removed, nor the folder renamed, from the check to the server's end (the second look
  at C3, H2); a library is opened by the program's own native folder and must be a file of it by its own native path
  (a link to a file elsewhere is refused: "A library in the server program's folder is a link to a file elsewhere,
  ..."), and a native library built for another processor than the program's is refused too ("A library in the
  server program's folder is built for another kind of processor than the program, ..."; the last look at C3c, L3; a
  .NET assembly, which the loader never loads as a native library, is taken). A set never approved, or one with a file added, removed or changed since, is asked about before anything of
  it runs, "Approve the server program?" or "The server program has changed", with what changed by name ("llama.dll
  changed; ggml-cuda.dll added", five names of a kind at most and how many more), both fingerprints in short and the
  new one in full, and then the files, one a line with its SHA-256, to be read on request; on "Approve and start"
  (which keeps the new set and starts) or "No" ("Not started: the server program is not approved"). *The start is the
  approved code* (C3b, H1; the third look, H-b, M-a, M-b): the program is created suspended (`CreateProcess` with
  `CREATE_SUSPENDED`) and in its job from its creation (`PROC_THREAD_ATTRIBUTE_JOB_LIST`, so that it is a member
  before its first instruction), from the held program's native path (`GetFinalPathNameByHandle` with
  `VOLUME_NAME_NT`) under Windows' global root (`\\.\GLOBALROOT\Device\...`; `\\?\GLOBALROOT` is refused by
  `CreateProcess`), its working folder the same folder, so that no drive letter of this session leads the start
  elsewhere; with the loader's mitigation `PROCESS_CREATION_MITIGATION_POLICY_IMAGE_LOAD_PREFER_SYSTEM32_ALWAYS_ON`
  (`PROC_THREAD_ATTRIBUTE_MITIGATION_POLICY`, the last look at C3c, M2), so that a library found by its name is taken
  from System32 before the program's folder and one added there named as one of Windows' own is not the one loaded
  (tried with b12810's `--help`, 2026-11-30); with an environment whose `PATH` is Windows' own folders alone,
  `%SystemRoot%\System32;%SystemRoot%` (M1: a folder of the user's `PATH` handed the loader a library outside the
  approved set), so that a GPU build's libraries belong in the program's own folder, where they join the approval;
  and with critical errors failed (`SEM_FAILCRITICALERRORS`, inherited, L2), so that a library it does not find shows
  no window of Windows' own and ends it with `0xC0000135`, said as "A library the server program needs was not found:
  ..." at the help and at an end by itself. Before it runs: the native name Windows recorded for its image (`QueryFullProcessImageName` with
  `PROCESS_NAME_NATIVE`) must be the held program's native path, compared whole, ignoring case, a name with a colon (an
  alternate stream of a file) being another program; the file of that name must have the held file's identity
  (`FILE_ID_INFO`), a second condition at the start alone; it must be in its job; and the folder's libraries must be
  the ones held. Else it is ended, and waited for, before it ran, and the start refused in the notice "Not started"
  with the words of the case: "The program Windows started was not the file you approved, so it was ended before it
  ran", "Windows did not say which file the server program is, ..." (also when Windows will not name the image),
  "Windows did not put the server program into its job, so it was ended before it ran", "A library was added to the
  server program's folder after its check, ...", "Windows did not let axChat read the server program's folder after
  its check, ..." (L1, its own words since the last look at C3c), "The server program was ended by something outside axChat before it
  ran, ...". The `--help` run is the same start without the key, in a job of its own, its output and errors through
  a pipe it alone inherits (`STARTF_USESTDHANDLES`, `PROC_THREAD_ATTRIBUTE_HANDLE_LIST`), under its time limit, its
  refusals in the same words, which are true of it too ("Windows gave no job to hold the server program's --help,
  ..." and "Windows did not start the server program for its --help, ..." its own). *The watchdog*, from the start to
  the end of the server, every two seconds (`Watchdog.Interval`) on a timer's thread: the processes of the server's
  job (`ChildJob.ProcessIds`: the router, its model processes, the console host Windows gives it), Windows' socket
  tables (`GetExtendedTcpTable` and `GetExtendedUdpTable`, IPv4 and IPv6, by process), the libraries of the program's
  folder and the native name each process of the job was created from, never by opening a path again (the third look
  at C3, H-a, H-b); a violation is a process of the job that waits (a TCP listener, a UDP socket) on an address other
  than 127.0.0.1 or ::1, a process of the job with a connection to an address outside the loopback (also while it is
  being made), a program outside the job connected to a port a model process listens on, a program outside the job
  listening on the server's port, a library added to the program's folder (or gone from it), a process of the job
  created from neither the approved program nor Windows' console host (a stream of the approved file and a link to it
  at another path among them), and whatever it cannot read: a live process of the job whose name Windows will not say,
  at once (an id Windows knows no process of, error 87, or a signalled handle is an ended process and passed over;
  H-c), no full list of the job's processes or an empty one while the server runs (M4), tables Windows did not give, or
  any error in a check (L5). Once the server answered its health and before its key is sent: the same checks and that a
  process of its job listens on its port (the second look at C2, M3), then one request without the key, which it must
  refuse (401 or 403); a stop found there is the start's: "llama.cpp's server was stopped before its key was sent:
  ..." (L6), and a check there that could not be made stops it too ("... its check at the start could not be made").
  On a violation the server and every process of its job are stopped at once, from the watchdog's thread; the reason
  is said, "llama.cpp's server was stopped: one of its processes held a connection to 192.0.2.10, port 9, an address
  outside this computer's loopback" (ProgramEnded), written into the conversation as a line of axChat's own, and
  logged in fixed words with numbers ("axChat: the watchdog stopped the server: ConnectsOutside, process 1064, port
  9", or "the check at its start stopped the server: ..., at the start"); a connection to it is gone. The words say
  exactly what was seen (M2, M3): a listener on another loopback address "an address other than 127.0.0.1 or ::1",
  one on another address "where other computers could reach it", a UDP socket as a socket and never as connections
  taken, and "its key was not sent to it" only where that is so (at the start), never a claim that nothing at all
  reached the program; a test holds every word of axChat's to that (`WatchdogTests`). A quiet check says nothing. *Session, Safety* (F7, the bundle's read in full,
  a key of `AxChatKeys`) says on demand: "The watchdog is watching llama.cpp's server: 12 checks, the last 1 seconds
  ago, 2 processes; at its checks, every 2 seconds, it saw no listener but 127.0.0.1 or ::1 and no connection outside
  this computer. A connection that opens and closes between two checks, a name looked up through Windows, a process
  started outside its job, a library added and loaded between two checks, or a library added in the moment between
  the check before the start and its load is not seen, and code already running
  inside the server can hide from any check: the firewall rule or a sandbox, your decision, covers those", or what
  stopped it last, by whom (the watchdog, or the check at its start) and when, or that no server runs; then the
  approved program with how many libraries and their fingerprint in short, or that it is not approved yet. *The threat
  model* (the coordinating session, 2026-11-30; `local-system.md` section 6): the approval and the start guard against
  the server's code being swapped, replaced or added to before and while it runs; the watchdog watches the sockets and
  the processes the job holds at its checks. Code already running inside the server with the user's own rights can
  defeat any check the same account makes (a stream, a rename, a chain of hidden processes, a connection between
  checks): that is the operating system's boundary, a firewall rule or a sandbox, the maintainer's decision. *Its
  limits*, for the maintainer: a watchdog that looks from outside every two seconds cannot see a connection that opens
  and closes between two checks, a name looked up through Windows' DNS service (the lookup is made by Windows' own
  service, not by the server's process), a process started through Windows outside the job (a WMI call, a service),
  or a library added to the folder and loaded by a model process before the next check sees it, or one added in the
  moment between the check before the start and the loader's load of it (a `ggml-*.dll` that ggml loads by its own
  path, which the System32 mitigation does not cover); a library the loader finds in Windows' own folders is not part
  of the approval (since the last look at C3c the server's `PATH` holds those alone); the approval is kept in the settings file, which another program of the same Windows account could
  change together with the program (the settings seal, AX-5.6, is not on these fields yet; since batch C5 it seals the
  trusted certificates of CH-7.2 alone).
- CH-10.7 **The firewall rule, offered, not required** (batch C5, the maintainer's answer of 2026-12-01). Session,
  Block the server's traffic shows, in a notice, the exact command of an outbound Windows Firewall block for the
  server program chosen, which covers its model processes too (the same file): `New-NetFirewallRule -DisplayName
  "axKit: axChat's server" -Direction Outbound -Action Block -Program '<the program's path>' -RemoteAddress
  0.0.0.0-127.0.0.0,127.0.0.2-255.255.255.255,::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff` (`FirewallRule`; the path in
  single quotes, every quote PowerShell ends such a string at doubled: the apostrophe and the typographic single
  quotes U+2018 to U+201B, the second look at 3923521d, L1), which the user runs in a PowerShell opened as administrator himself; **Copy
  the command** puts it on the clipboard ("Copied: run it in PowerShell opened as administrator"). axChat runs nothing
  and does not check whether the rule is there (that would need a program start or COM); the notice, F7 and the guide
  say what it covers (a connection between two of the watchdog's checks, code running inside the server) and that
  Windows Firewall must be on, and that a program at another path needs the rule again. The rule leaves 127.0.0.1 and
  ::1 out of the block, so that the router reaches its model processes and answers axChat whether or not Windows
  applies an outbound rule to loopback traffic: that could not be measured from the builder's account, which has no
  administrator rights (local-system.md section 6). With no program chosen it says "No server program is chosen yet:
  Session, Choose the server program first". F7, Safety, ends with "A Windows Firewall rule that blocks the server's
  program from anything but the loopback is offered in Session, Block the server's traffic; axChat does not check
  whether it is there", after the words of the certificate's key files.

### CH-11 The Claude Code connection (written 2026-12-01, not built)

Written before any build, as `spin-out.md` section 5 asks: S-0 of `claude-code-source.md` section 4. In 6.0.0 Claude
Code becomes a source of axChat over its stream, and axClaude retires (CC-D3); Claude Code's screen source is deleted
(CC-D1). Two words: a **Claude Code connection** runs Claude Code as a child program over pipes, as an access layer
does (root rule 8); a **local connection** is every connection of CH-2 to CH-10, a chat API at an address, whatever
the address (the word of `claude-code-source.md`). Where this section and CH-1 to CH-10 differ, this section holds for
a Claude Code connection, and CH-1 to CH-10 stay the local connection's. axClaude's requirements are cited by number:
`FR-n.m` of `docs/axClaude/SPEC.md`, `SM-n.m` of `docs/axClaude/stream-mode.md`. A requirement taken holds in axChat as
written there, read with axChat for axClaude, the window for `MainForm`, and the stream as the one source. The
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
    question is taken, naming axChat, with the background work counted from the stream (SM-4.8).
  - FR-1.8: Restart is taken, with the arguments of CC-2.9's list alone (custom arguments are lost,
    `claude-code-source.md` section 5).
  - FR-2.1: the message field is CH-4.1's, with FR-2.1's Enter, Shift+Enter, Page keys and the refusal while Claude
    Code is stopped; everything of Claude Code's prompt row (a bare Enter to a question, the Enter sent again, the
    draft) goes with the screen (CC-D1).
  - FR-2.8: "Queued" while a turn runs is taken (SM-5.1, SM-4.4); Send queued messages now goes (CC-2.8).
  - FR-2.9, FR-3.8, FR-7.4, FR-7.9 and FR-8.4: where axClaude's built rule and axChat's differ, open point CH-11.O3;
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
  - FR-8.7: axChat is the bundle's `Opens.Folders`, which axFile's Open in uses (CC-2.11).
  - FR-8.8: `/clear` empties the window at the stream's own line (SM-8.4).
  - FR-9.1: Continue is by the session's id (SM-8.1, CC-2.9); arguments after `--` are no longer passed (section 5),
    and a start with `--` opens the Claude Code connection (CC-2.11).
  - FR-9.2: `--record` is taken (CC-2.6, CH-11.39); `--message`, `--title` and `--model` are taken for axHelp's window
    (M3); `--no-ax`, `--cols` and `--rows` go (CC-D1).
  - FR-9.4: in development, `AxKit.exe chat` and `run-axChat.ps1`.
  - FR-10: axChat's menus (CH-8.1) gain the items of this section; Send key, Send queued messages now, the Ctrl+O guard
    and Feed axClaude from the screen go (CC-2.8, CC-D1); the status bar says what SM-6.3 says, and names the source
    (CC-2.1).
  - FR-12: the settings are `axChat.json` (CH-8.3), carried once from `axClaude.json` (CC-2.11); Open settings file is
    taken; the hooks' and the session file's switches and Say the event sources go with FR-15 (CC-D1).
  - FR-13.1 and FR-13.2: taken without the pseudo console's failures and the hooks' version gate (CC-D1); the log is
    axChat's, with its line of Claude Code's version.
  - FR-14: Choose the model and Choose the effort are taken in SM-5.5's way; the check items are open point
    CH-11.O4; a mode that asks nothing is never offered (FR-14.4, SM-5.4).
  - FR-16.1 to FR-16.5: this section is their place. "Not with the stream source" goes (CC-2.8); the Store's screen
    is replaced by CC-D4 (CH-11.9); a lapsed sign-in by CC-2.7; the NVDA section moves to
    `docs/axChat/nvda-test-plan.md` (G1).
  - SM-3.1, SM-3.3 and SM-3.4: the window reads `ConversationModel` in AxKit.Core (M1b); `ClaudeModel` derives from it for what
    only Claude Code has, and folds into `StreamModel` in S-B, its screen-only members deleted (CC-D1).
  - SM-3.5: axChat's window is `ConversationForm` with the conversation flow as a component (M1d); `ConsoleForm` stays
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
  and effort, and no address or key (M2). In the connection form, Claude Code is a choice of the Dialect list; chosen,
  the form says where Claude Code was found, and Go starts it (G2). The form says that Claude Code keeps its sessions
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
  axChat's kept local conversations. Claude Code's conversations are resumed only through Claude Code's own session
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
  never ran, and inside axChat no AI may reach the window (CC-2.4).

*The AI tools and the never-read rule.*

- CH-11.29 The AI tools stay as today until the design sitting with Fable (CC-2.3, CC-3.4): on for a Claude Code
  connection while the one global setting is on (FR-9.7), none for a local connection (CH-6.3). The line written when a
  Claude Code connection opens, and F8, say "axKit's AI tools: on" or "off"; a local connection says "none". There is
  no switch per connection.
- CH-11.30 axChat stays a row of `McpTools.NeverReadApps` whatever the source (CC-2.2, CH-7.5). On a Claude Code
  connection, Shift+F1 says "AI help is not offered in axChat: this conversation is between you and Claude Code alone"
  (`NoAiHelp`); a local connection keeps "what this window holds stays on this computer". `WatchdogTests`' claims change
  with them.
- CH-11.31 The relay's pipe, through which Claude Code's questions come back, is not the AI tools' pipe (CC-2.2). An
  axChat window serves only `AxKit-ask-*`, only while a Claude Code connection runs, never the AI tools' pipe; a local
  connection serves no pipe (tested, M2). The relay's pipe is open to this Windows account and to AxKit.exe, with a
  secret that every process Claude Code starts inherits (SM-7.3).

*The keys* (CC-2.8; bundle AX-8.18), in `AxChatKeys`, the one table.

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

- CH-11.40 A bare `AxKit.exe`, `AxKit <folder>`, `--project` and any `--` option open axChat's Claude Code connection.
  The dispatch hands a folder to axChat as `--folder <path>`, so that it never collides with a connection name
  (CH-1.3).
- CH-11.41 The console command `axclaude` and axTask's verb `claude` stay as aliases. An `app-keys.json` entry for
  axClaude is read as axChat's Claude Code key, and the user hears it once in a notice. A consent given under
  axClaude's name counts for the Claude Code connection. `ClaudePath`, the model and the effort carry from
  `axClaude.json` into `axChat.json` once. The Store's first entry keeps the id `AxKit`. `McpTools` and `OpenRefusal`
  name axChat's Claude Code connection. axChat takes `AppMessage` verbs only in a window that hides on closing with a
  Claude Code connection; a local or empty window refuses every verb (tested), and R-07's announcement stays (M2).

*What the user hears and presses* (bundle G7: three steps, four at most).

- CH-11.42 **The day's start, in the folder used last**: (1) the app's key or the Start menu entry `axKit axChat`: the
  window opens with its sound, NVDA reads its title, which names the folder, axChat and Claude Code, and the message
  field; the conversation shows the session's earlier part and the caution (CH-11.27), not spoken; "Ready" with its
  ping when Claude Code answers its first request (SM-4.10). (2) The message typed. (3) Enter: "Sent", the music,
  "Responding", the reply's sentences, "Done" (FR-7.2). Three steps.
- CH-11.43 **A new folder**: (1) Ctrl+O (CH-11.38): Windows' folder picker. (2) The folder's path typed. (3) Enter: the
  notice "Start Claude Code in this folder?" with its chime, its text read, Do not start where Enter is. (4) Alt+S,
  Start Claude Code: the yes remembered, "Ready". Four steps; the window script "start Claude Code in a new folder"
  holds it (CC-2.10). From axFile it is three: Open in on the folder, axChat, Alt+S.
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

*The data rules of a Claude Code connection* (CC-2.1, CC-2.5, CC-2.6, CC-D6). axChat's rules D1 to D6
(`local-system.md` section 2) govern local connections; a Claude Code connection has these.

- CH-11.49 **What leaves the computer**: what Claude Code sends to Anthropic, by Claude Code's own means: the
  messages, the conversation, what Claude reads of the folder and of the computer, what its tools print, and the
  sign-in through `claude auth login` and the browser. axChat's own code makes no network request for a Claude Code
  connection (CH-7.1 is the local connection's; root rule 8: an access layer reaches the network only through its
  program).
- CH-11.50 **What axChat keeps**, in its settings: the folder last used and the recent folders, the trusted folders
  (sealed, CH-11.12), `ClaudePath` (sealed), the model and the effort, and the folder's session id where CC-2.9 still
  needs it. No file of a Claude Code conversation of its own (CC-D6, CC-2.5), whatever Keep conversations says.
- CH-11.51 **Claude Code keeps every session** in its own plain files under the user's profile (`.claude/projects`),
  whatever axChat's keeping switch says. axChat does not change or copy them. The connection's form and the guide say it
  plainly, and Options, Keep conversations names only axChat's own files (CC-2.5).
- CH-11.52 **Never kept or logged**: a message, a reply, a question or its answer, the account the first request's
  answer names (never read, SM-4.10), the `auth` commands' output (CH-11.16). The log holds numbers and fixed words
  (CH-7.4). Nothing of the conversation goes into a report (F4), Copy diagnostics or the recent actions (CH-7.5). The
  raw recording is the user's own act (CH-11.39).
- CH-11.53 **The same account** (CC-2.1): Claude Code and every command it runs act as the user's Windows account, so
  they can unprotect axChat's encrypted files and read the local server's key from the environment they inherit. The
  guide and the data-flow file's Claude Code component say it in these words: "Claude Code can read what your Windows
  account can read; axChat's encryption keeps out other accounts, not Claude Code."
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
- CH-11.O3 Where axClaude's built rule and axChat's differ in one window: the reply's label (`claude:`, SM-4.4, or
  `ai:`, CH-4.3, decided 2026-11-25 as the same for every model and server); Speak replies (FR-7.4's three choices or
  CH-4.4's switch); the quote of a line (FR-2.9's form or CH-4.2's `> `); the working music (the whole turn, FR-7.9, or
  until the first words, CH-4.4); Export conversation with Ctrl+S (FR-3.8) or Save conversation as text (CH-4.8); the
  title's words (FR-8.4 with the source). Proposed: one rule for every connection, chosen by ear at M2; until then a
  Claude Code connection keeps axClaude's, so that what the user hears does not change (root rule 12).
- CH-11.O4 FR-14's check items (Claude Code's feedback requests and drafts, tips, the turn duration, the session
  recap, replies after `!` commands) change only what Claude Code's screen shows, which a Claude Code connection never
  shows. Proposed: dropped with the screen, Choose the model and Choose the effort kept (CC-2.11 carries them).
- CH-11.O5 Two windows on one folder (`spin-out.md` section 5, the first risk): each continues the folder's newest
  session and both would write to it. Proposed: the window holds its session as `KeptHold` holds a kept file (CH-5.3),
  and a second window on it is told and offered New.
- CH-11.O6 FR-8.1's current directory (a bare start from a console in a folder) is not in CC-2.10's order. Proposed:
  kept, after a folder given and before the folder used last, for the `axclaude` alias.
- CH-11.O7 For the sitting with Fable, not restated here: CC-3.4 (the AI tools for every connection) and CC-3.6 (a
  Claude Code connection while the local server runs, whose key it can read; a `permissions.deny` on axChat's places);
  and CC-3.5 (no pinning of Claude Code's version, the reviewer's recommendation).
- CH-11.O8 "Claude goes on by itself" (FR-7.3b) needs the screen's event core and is not said over the stream. Whether
  the stream's task notification should say it is a later item, not part of 6.0.0.
- CH-11.O9 When S-B removes axClaude's documents, the FR and SM requirements this section takes by number lose their
  text. Proposed: S-B's first commit writes them into this file in their own words, and the sweep checks that no
  `FR-` or `SM-` number is left without its text.

## 5. Architecture

Written on 2026-11-25 for a chat app over HTTP alone. Since 2026-11-26 the direction is wider: axChat is the
conversation window for every source, Claude Code over its stream first (`spin-out.md`, with the answers of
2026-11-27 in its section 7 and the one contract in its section 8). What follows holds for the HTTP endpoint; where
it says `ChatForm` on `ConversationForm` and events posted to the window, read it with that contract: a protocol
hands its `ChatEvent`s to a model of the shared kind, and the window reads the model.

- `src/AxChat.Core` (pure, unit tested): `ChatDialect` and `Dialects` (the presets and the user's files read,
  CH-3.2, CH-3.3), the protocols (`OpenAiChat`, `AnthropicMessages`, `OllamaChat`: a request from a `Conversation`,
  a stream line read into `ChatEvent`s, a model list, an error), `StreamLines` (Server-Sent Events and one object a
  line, read from bytes as they come), `ChatEvent` (CH-3.4), `Conversation` (the turns, the shortening of CH-5.2,
  the file of CH-5.3), `Connections` (the settings' side), `AddressRule` (CH-7.2).
- `src/AxChat` (the window): `ChatForm` on `ConversationForm`, the connection form, the request run off the UI
  thread through `AxKitHttp` with its cancellation, the events posted to the window and batched as axClaude's
  frames are (AX-7, rule 3).
- Shared pieces that move on this second use, one per commit (root rule 4): the Markdown made plain
  (`ClaudeCodeMarkdown`'s rules, to `AxKit.Core` as a neutral piece, axClaude's keeping its name for Claude Code's
  quirks if any) and whatever of axClaude's reply speech the window needs.
- `tests/AxChat.Tests`, `tests/fixtures/chat`, `tests/scripts/axChat`, `docs/axChat` (this file, `user-guide.md`,
  `nvda-test-plan.md`), as `docs/axKit/adding-an-app.md` lists.

As built in stages 1 and 2 (2026-11-30; the notes are `src/AxChat.Core/CLAUDE.md` and `src/AxChat/CLAUDE.md`):
`OpenAiChat` is the one protocol; `ChatRun` makes the two requests through an `HttpClient` handed in
(`ModelsAsync`, `ReplyAsync`) and ends every reply with exactly one `Finished` or `Failed`; `ChatTranscript`, a
`LineStore` without a console as axCalc's, is the model the window reads (the contract of `spin-out.md` section 8,
where it cost nothing: the protocol fills the model, the window reads it and raises the kinds at the door);
`ReplySpeech` says it; `ChatKeys` keeps the key; `ChatErrors` and `ModelChoice` hold the words and the choice;
the presets are `Dialects`, records in the code, the user's dialect files waiting for stage 5. The Markdown moved to
`AxKit.Core/MarkdownPlain`; axClaude's reply speech (`Arrivals`) was not needed: axChat's own `ReplySpeech` joins by
the shared `Utterance`. Batch C2 (2026-11-30) added the one place of llama.cpp's server (root rule 12): `LlamaServer`
(the arguments, the option check, the clean environment, the port and the key), `ServerProcess` (the child in its
job, its help, its key file), `ModelPreset` (the preset), `RouterModels` and `RouterRun` (the router's words and its
four requests), and `Connections` (the kept connections); the window's parts are `ChatForm.Server.cs` and
`ChatForm.Connections.cs`.

## 6. Design decisions

- **CH-D1 A chat app, not a general REST client** (the maintainer, 2026-11-25, after the analysis). A chat API's
  stream, the conversation the client keeps and resends, a reply's parts (thinking, tool calls, why it stopped,
  tokens) and the model list need a window that knows them; a client for any request would show JSON and wait for
  the whole answer. A general REST tool stays possible as an app of its own.
- **CH-D2 The name axChat** (the maintainer, 2026-11-25): it says what one does in it; a chat between people would be
  axMessage.
- **CH-D3 Protocols in code, dialects as data.** A general mapping language from a schema to requests and events
  would be clever code a smaller model cannot change safely (B-10); the chat APIs are few and share most of their
  shape, so a protocol is a plain class tested from recordings, and everything that differs between servers of one
  protocol (address, headers, fixed members, model) is data the user can write.
- **CH-D4 The conversation window** (docs/axKit/framework.md: new work on a window type, never a window of its own),
  so that the reading, the jump keys and the sounds are axClaude's.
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
3. Whether AI help (Shift+F1, axHelp) may later use axChat's connections as its service, beside Claude Code (the
   parked idea "axHelp and AI help for another AI service", plan.md). **Decided on 2026-11-25: yes, later**, a
   choice in AI help's settings once axChat works, Claude Code the default.
4. Pictures and files sent to a model that takes them; a model's tools (CH-D6), each a design of its own.
5. Whether a reply is spoken a sentence at a time (proposed) or as each line ends, by ear.
6. The sounds: a reply arriving and Done as axClaude's, or sounds of their own, by the maintainer's ear (rule 13).

## 8. Status

Specified 2026-11-25. Stages 1 and 2 built on 2026-11-30 (batch C1 of `build-plan.md`): `AxKit.exe chat`, the
openai-chat protocol tested from recordings of llama-server b12810, the window with the connection form, Go and the
model list, a reply heard and stopped, the failures in the server's words, the `ai:` label and the caution, and the
rule-8 documents; window scripts 01 to 04 against the runner's stand-in. Batch C2 (2026-11-30): the kept connections
by name and the start on one (CH-1.3, CH-2.4), Session, Choose the model (CH-2.5), and the llama.cpp server axChat
starts with its model management (CH-10), with scripts 05 to 08. Batch C3 (2026-11-30): the data-flow file and its
page (`data-flow.json`, `data-flow.md`, `DataFlowTests`), the approved program and the watchdog (CH-10.6) with script
09, and the second look at C2's findings (the key in the environment, the allow-list, the working folder, the
question at a plain start, the job required, `--models-max` never 0). Batch C3b (2026-11-30), the second look at
C3: the start is the approved file (suspended, checked by its identity, in its job before it runs), the file held for
the server's life, whatever the watchdog cannot read a violation, every word saying exactly what is checked, the help
without the key in a job of its own, `APPDATA` and `LOCALAPPDATA` out of the environment, the data-flow test's wider
patterns (`ApprovedStartTests`, `WatchdogTests`, `DataFlowTests`). Batch C3c (2026-11-30), the third look at C3: the
approval of the program and every library of its folder, held for the server's life (`HeldProgram`); the process's
image compared by the native name Windows recorded at its creation; whatever Windows will not name a violation at
once; both starts in their job from their creation, from the held program's native path under Windows' global root;
the threat model written down. Batch C4 (2026-11-30): kept conversations, off
until turned on, encrypted for the Windows account, named by their date, opened again and removed, with their
retention (CH-5.3); the context's shortening at the user's word (CH-5.2); the connection's system prompt (CH-5.1);
scripts 10 and 11 (`KeptConversationsTests`, `ContextShorteningTests`). Batch C5 (2026-12-01): https to every
server, this computer included, plain http refused for every address (CH-7.2); a certificate Windows cannot verify
asked about once and pinned with the connection, sealed, a changed one refused with both fingerprints; the server
axChat starts given a certificate of axChat's own through key files that live from its start until it answered
(CH-10.1); the firewall rule offered (CH-10.7); every script over https, script 12 the changed certificate
(`CertificateTests`). CH-11, the Claude Code connection, is written (2026-12-01, S-0 of `claude-code-source.md`
section 4) and not built; its open points CH-11.O1 to CH-11.O9 wait for the maintainer. Left: Ctrl+Up and Ctrl+Down for the messages sent
(CH-4.1), the user's own dialects (CH-3.2), the entry of llama.cpp in `tools/upstream.ps1`. The NVDA hearings owed are in `docs/axKit/nvda-test-record.md`. The local system around it (model management, collections of records, the intake check, the custody record, the watchdog), as the maintainer set it on 2026-11-30, is designed in `local-system.md`, with its sources in `local-system-sources.md`; the order of the build, batch by batch, is `build-plan.md`. The build, in stages, each with its tests and checks: (1) `AxChat.Core` with the
openai-chat protocol and its recordings from a real llama.cpp server; (2) the window with one connection made in the
form, a reply heard and stopped, the rule-8 documents changed in the same commit; (3) the kept connections, the
model list and the presets; (4) the kept conversations and the context's shortening; (5) the Anthropic and Ollama
protocols, the user's own dialects; then the NVDA pass. The priorities list's item "axChat (name to settle)" holds
the analysis this specification came from.
