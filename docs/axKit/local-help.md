# axHelp as a local assistant: the plan

The maintainer's decision of 2026-12-19: axHelp leaves Claude and runs on this computer. His
second word the same day turned the plan further: axHelp may be a self-contained engine of rules and tables with no
neural network at all. AI help, Claude's answers inside the other windows (Shift+F1), is retired and not replaced by
this engine (decided 2026-12-31, rule 5 of `apps-of-7.md`). axHelp makes no request of any kind, and it hands a
request to axAI one way, with nothing back (rule 4). This page is the plan of that work:
what is decided, what is still being weighed, what exists to build on, the design, the stages, what is measured, and
his decisions, the last of them answered on 2026-12-31 (section 8). Nothing of it is built yet. In this page axAI is
the one app that axChatLocal and axChatCloud become (`apps-of-7.md`). The item
is "axHelp: a fully local assistant on llama.cpp with one fixed model, in place of Claude"; the specification of
today's AI help is `ai-help.md` and of today's axHelp `docs/axHelp/SPEC.md`, which this work replaces when it is
built.

## 1. What he said (2026-12-19), sorted

His first message:

- LH-1.1 axHelp is "fully local", "a reference helper and agentic runner for managing axkit". It needs no network and
  no subscription.
- LH-1.2 A default local model on llama.cpp, one model "for everyone so there is consistent performance across all
  users".
- LH-1.3 Answers about axKit from axKit's own documents ("uses rag").
- LH-1.4 What the user asks is sorted by "very cleanly defined linguistics", "old school nlp", into questions and
  actions, with "a lot of discrete tooling" built from the workflows of the tests.
- LH-1.5 It does things for the user through "a well defined set of tools that the user can rely on", also in the
  sensitive apps, through tools of axKit's own or "authenticated apis between our apps", "without allowing mcp access
  to other programs".
- LH-1.6 Past what it can do, it points the user to axChatLocal or axChatCloud.
- LH-1.7 axChatLocal gets the same model as a default connection; other local models are the user's to add there.
- LH-1.8 Every AI help integration is "completely cleaned and refactored to use this new built in assistant".
  Taken back on 2026-12-31: AI help is retired.
- LH-1.9 A dedicated release, "maybe 6.3", with a mature plan first.

His second message, which weighs LH-1.2 again:

- LH-1.10 What uses llama.cpp and a model "should stay optional and clear that it is an access layer".
- LH-1.11 "we might be able to get some level of functionality as a strictly local old school engine that uses
  linguistics to match user intent to the workflows and commands", since menus, commands and keys are built in one
  framework; "i am not sure what the local model adds".
- LH-1.12 "i am not sure whether we should just make the whole thing self contained for axhelp and then only rely on
  axchatlocal as an optional add on functionality for users who wish to use a neural network"; he worked at Wolfram
  Alpha, where "many traditional techniques" gave "simple reliable functionality".
- LH-1.13 The aim above all: "the axkit suite works in a simple and reliable way without internet and avoiding
  external dependencies if we can".

His word of 2026-12-20, directions to scope with him when this release is reached ("i would like to scope that when
we get there"); nothing of it is built before. What LH-1.14 and LH-1.16 say of reaching out to a service over the
network, and LH-1.15 of building an MCP call, was taken back on 2026-12-31 (rules 1 and 4 of `apps-of-7.md`):

- LH-1.14 What it is: "a local first answer engine with an escalation protocol to request user permission to reach
  out to various services to get additional info when needed", with "a very specific decision tree about what
  questions and commands axhelp can handle and when and how it will reach out to the network".
- LH-1.15 The wrapper: axHelp is "the wrapper around all axkit apps so that it can perform and accomplish goals on my
  behalf using the known workflows and building the mcp calls or axworkflow flows"; he wants it "at any given moment
  when i get stuck to request info or to tell it to do something for me within axkit". The list of goals of release
  6.2 (`inventory.md`) is then the list of what axHelp can be told to do.
- LH-1.16 How a request is read: "simple nlp handlers". He is content to be explicit: the name of a service as the one
  first word of the message when he wants it over the network (his example: wolframalpha), then all the information
  the task needs. So the network side is a closed table of services, and nothing is guessed.
- LH-1.17 Later: "known templates for requests" that axHelp fills with him in a discussion until it has what it needs,
  and then carries out (his models: Wolfram's factual question answering; Siri asking for the missing details of a
  calendar event). The forms of release 6.3 are what such a template is filled with.
- LH-1.18 The principle: "our own version of these tools with zero trust and zero dependency"; "handle as much as we
  can on our own and then hook into other services only when absolutely useful and not worth building ourselves".
- LH-1.19 Windows itself (settings, Wi-Fi, system information) is to be reached "in an app and through axhelp"
  (axSettings, `plan.md`), after release 6 and before any messaging app.
- LH-1.20 Decided, 2026-12-20: one axHelp, opened by its one key from anywhere, with a separate conversation for each
  app beside a general one ("i like the one axhelp with separate conversation threads"). It knows the window he came
  from, acts in that window and opens on that app's conversation; nothing is built into the apps in this work (a
  window's own axHelp, a request form that acts in that window alone under its permissions, is specified after the
  axHelp app is built: decided 2026-12-31, rule 4 of `apps-of-7.md`). It works in a
  window by that window's permissions, as any program does, with the exceptions of bundle SPEC.md AX-11.17 (the
  permissions decided 2026-12-23 and reshaped 2026-12-24, AX-11.16 onward, not built; `mcp.md` section 11 is
  replaced). The exceptions are the local axHelp's alone and work only once a window knows it by the handshake
  of AX-11.17 (LH-6.5); until axHelp is local, its conversation's Claude Code is an outside program like any
  other.

## 2. The recommendation: axHelp self-contained, no neural network in it

The plan below takes LH-1.12 as its direction, which he decided the same day (decision D2). The reasons, weighed:

- LH-2.1 **What axHelp's work is.** Nearly every request to axHelp is one of: find the tested steps of a goal, find
  the key or the command, find the passage of a guide, say what the window in front can do, or run a command by its
  name. Each of these is a lookup in data axKit already has in closed lists: about 800 goals, 2,185 commands, the key
  map, the guides. Matching a sentence to a closed list is what rules and tables do best: the right answer is one of
  a known few thousand things, and the engine can say exactly why it chose it.
- LH-2.2 **What a model would add.** Three things, said honestly. It understands a request worded far from axKit's own
  words, where no table entry fits. It can put two passages into one fluent answer. It can carry a conversation. The
  first is met for the most part by a table of other words for axKit's words and by forgiving spelling (LH-4.2), both
  of which grow from real misses; the second is not wanted here, since the tested steps read as written are more
  reliable than a rewording of them; the third is axAI's work.
- LH-2.3 **What a model would cost.** A download of about 2 GB and about 3 GB of memory while loaded; an outside
  program, llama.cpp, that changes when its makers choose; answers of a few words a second on a computer without a
  graphics card; answers that differ from one asking to the next; and a second actor on the computer whose output must
  be distrusted, with all the caution and the limits that follow (rule 11, the threat model of 2026-12-03).
- LH-2.4 **What falls away without it.** No consent before help, no switch, no download, nothing to install, no
  server to start, no caution on an answer (the words are axKit's own documents, and an action is the user's own
  command found by his own words), the same answer for the same question on every computer, and every part of it
  tested in the ordinary tests at every push. axHelp becomes a standalone app that keeps its whole use with the
  network off (rule 8), in place of an access layer.
- LH-2.5 **Acting needs no model.** The tools and the channel of section LH-6 are code. Whether a request to act is
  understood is the rules' work either way; a model was only ever going to choose among candidates the rules found,
  and the user can choose from that short list himself.
- LH-2.6 **Where a neural network then lives.** In axAI alone (axChatLocal is its part over llama.cpp), which
  stays optional and named as an access layer (LH-1.10). axHelp offers one hand-over: a request it cannot answer goes,
  at the user's word, to a chat of axAI, with the passages axHelp
  found, and nothing comes back (LH-7).
- LH-2.7 **How this is checked and not believed.** The exam of LH-8. If, when the engine is built, the exam and his
  own use show a kind of request that rules cannot serve and that matters, a model's part is planned then, on
  evidence, behind the same engine. The design leaves that door: the engine's last step is "none of the candidates
  fits", and what follows that step can change without the rest changing.

## 3. What exists to build on (read on 2026-12-19)

- LH-3.1 **The documents.** Eighteen user guides (370 KB), the how-to pages of the tested workflows, the page of every
  window's commands, the key map, the sounds and the kinds of event, the cases, privacy and the changelog are embedded
  in the program already (`AxKit.Core.csproj`); today they are written into Claude's working folder for Claude to
  search (`AiDocumentation`, ai-help.md AH-7).
- LH-3.2 **The commands.** `docs/axKit/window-commands.json`: every command of every app (2,185 of 18 apps on
  2026-12-19), each with its label, menu, key and mark (read, open, change, act), and whether it is never run for a
  tool. A command is found by its name by
  one rule (`command-language.md` section 5, `CommandNames`).
- LH-3.3 **The goals.** The window scripts hold about 800 goals, each a user's aim in a sentence with the keys that
  reach it and what is heard (`user-workflows.md` WF-3; the pages `docs/axKit/workflows/<app>.md`). There is no one
  machine-readable list of the goals with their steps: `goal-counts.json` and `workflow-record.json` name them, and the
  steps are in the generated pages alone. Stage 0 makes that list. Its first piece is built (2026-12-19):
  `tools\coverage.ps1` prints by app which commands the goals' steps reach, and the list it walks
  (`AxWorkflow.Core`'s `Coverage.Walk`: app, script, goal, steps, each step's command) is the list this clause asks
  for, written to no file yet.
- LH-3.4 **The door for tools.** axKit Tools (`mcp.md`): fourteen tools, every command judged by its mark, read and
  change run at once and open and act ask the user first, settings never changed, a program's question never answered,
  paths judged, the sensitive apps closed unless the user opens the door in the window. The pipe is this account's
  alone, and any program of this account can ask a window's pipe directly (MC-6.3): the doors, not the pipe, are what
  hold.
- LH-3.5 **Words.** `TextMatch` (words, folding, a rank), `Palette`, `Accents`, `TypeAhead`. No index exists.
- LH-3.6 **What depends on Claude today.** Shift+F1 in every window runs Claude Code once per question
  (`AiRequest`, `AiHelpFlow`, `AxKitForm.Ai.cs`); axHelp's conversation is an axChatCloud window on Claude Code with
  the model Haiku, its working folder holding the guides, rule files and an agent (`HelpSettings`,
  `WorkingFolderFiles`, `AiDocumentation`, `AxKitToolsRule`, `AiFolderCheck`); the screenshot key puts a picture into
  that conversation. No app has AI code of its own: everything is in `AxKit.Core/Ai`, `AxKitForm.Ai.cs`,
  `AiHelpFlow` and axHelp's two projects.
- LH-3.7 **The model and its server, axChatLocal's.** axChatLocal starts llama.cpp's server itself, on 127.0.0.1
  alone, and pins one model by its length and SHA-256, downloaded only at the user's yes (`docs/axChatLocal/SPEC.md`
  CH-10, CH-10.4a). None of it is axHelp's: the server goes with axChatLocal into axAI, and the model's download goes
  to axNetwork (decided 2026-12-31, not built).

## 4. The design

### LH-4 The request: a closed list of kinds

- LH-4.1 Every request is one of these kinds, decided by rules alone (tables of words in `AxKit.Core`, tested): **how**
  ("how do I rename a file") answers with the steps of a goal; **key** ("what does F8 do here", "which key copies the
  path") answers from the key map and the command inventory; **what** ("what is the Favorites list", "what was that
  sound") answers with a passage, or from the kinds of event and the window's recent actions; **here** ("where am I",
  "what can I do here") answers from the window's own state and commands; **do** ("add milk to my shopping list",
  "open the downloads folder", "turn word wrap off") runs a tool; **beyond** (anything that is not about axKit or a
  thing axKit does) is answered with one sentence that says so and offers the list of handlers of LH-7.1.
- LH-4.2 The rules, in the order they run: the text is folded (`TextMatch.Fold`) and cut into words; each word that
  is no word of the vocabulary is mended against it (the vocabulary is closed, a few thousand words, so a slip of the
  keys such as "faborite" has one nearest word or none; what was mended is said, "favorite, for faborite"); the words
  of no weight are left out; endings are stripped by a short list (renaming, renamed, renames); what is left is
  matched against four tables that are generated, never written by hand: the apps' names, the commands' labels, the
  goals' titles, the keys. One table written by hand holds the words people use for axKit's words (bookmark for
  favorite, shortcut for key), each entry with the request that showed the need.
- LH-4.3 A request to act that takes a value has its patterns written with the tool ("add <text> to <list>", "open
  <app> on <path>", "turn <option> on|off"), a handful for each tool, tested with the exam.
- LH-4.4 No threshold decides (the maintainer's rule): a request that names exactly one command, goal or app is
  taken as that one; one that fits several shows them as a list to choose from, the best first; one that fits none
  goes to the passages of LH-5, and with none there to the kind "beyond". A number ranks; it never decides.
- LH-4.5 Every answer can say why: which words matched which entry ("rename, file: axFile, Rename a file or folder").
  The engine is the same function on every computer, and its whole behaviour is its tables.
- LH-4.6 Each request stands alone. The one thing carried from the request before is its subject, so that "and how
  do I undo that" is understood.

### LH-5 Retrieval: axKit's own documents, a word index, nothing else

- LH-5.1 The corpus is closed: the documents embedded in the program (LH-3.1) and the generated lists of commands and
  goals. Never a file of the user's, never a web page, never the content of a window. The same question finds the
  same passages on every computer.
- LH-5.2 The index is a word index of axKit's own (BM25 over passages cut at the documents' headings, with the
  heading's path kept as the source), built in memory at the first request from the embedded documents, about 1.5 MB
  of text. No package, no database, no file written.
- LH-5.3 An answer is the document's own words: the steps of the goal as tested, or the passage as written, with its
  source named ("axFile's guide, The Favorites list"); Enter on it opens that guide at that heading in axRead.
  Nothing is reworded, so nothing can be made up.

### LH-6 The tools: a closed set, in code

- LH-6.1 The tools are few and typed, each a method with its tests: tell the steps of a goal; say what a key does
  here; open an app, on a path or without; run a command of a window by its name; read a window's state, list and
  commands; add an item to a list of axList; draft a report. They reach a window through its own commands, the API of
  its app, and never through axKit Tools or MCP, which axHelp neither uses nor answers (rule 4 of `apps-of-7.md`).
- LH-6.2 Every action goes through the same judging as a program's call (LH-3.4): the command's mark decides
  whether it runs at once or asks, and what is never run for a tool is never run for axHelp either, with one
  exception (decision D4, 2026-12-31): axHelp may change a setting, each only after a question of its own.
  Ask off refuses axHelp as it refuses every program (bundle SPEC.md AX-11.18).
  Decided on 2026-12-24 and not built: the local axHelp, once a window knows it by the handshake of LH-6.5, may
  request that the user turn Ask on in that window, and may ask him for a change of another permission there. It
  turns nothing on itself: each such request is a grave alert in that window, which names who asks, starts on allow
  and is answered, to allow or to deny, only by the grave alert's own gesture (AX-11.18, AX-11.20, AX-11.21). It
  reaches no protected app. How axHelp asks is still to design and is reviewed by him first.
  Decided on 2026-12-25 and not built (`plan.md`, "The API's reach, his answers of 2026-12-25", question 2): the
  question a command itself raises, such as the confirmation a Delete asks, may be answered beforehand only by the
  axHelp app, proved, and by a locked workflow of axWorkflow, each over the trusted path, the handshake of
  LH-6.5; never by a plain script, by an AI or by a window's own axHelp. A question of the kind secret nobody answers
  beforehand (the maintainer, 2026-12-31). A workflow does it only for a command the
  window's permissions allow it (rule 4). That path is the one policy for every exception of this
  kind, hardened first and then enforced for anything like it.
- LH-6.3 An action is the user's own command, found from his own words: one exact match runs by its mark, as a
  command chosen in the palette does; several are a list he chooses from; a sentence that was mended (LH-4.2) or
  matched through the table of other words never runs at once, it is shown first, "Rename, in axFile: Enter runs it".
  Decided on 2026-12-25 and not built (the same place, question 7; his words: "go even more granular with the
  tagging and consent indication of what happened to produce the command and we will handle them with a router for
  each path"): every command local help produces is tagged with what produced it, the path, and with the consent
  it carries, and each path is a row of the one router's table (`events.md` EV-12.18). This is finer than the two
  kinds proposed, the user's own command where fixed rules resolved it and an AI's where a model chose it. The
  steps and consents are `events.md` EV-11.11, decided on 2026-12-25.
- LH-6.4 **The protected apps** (the one list of them, each with its state, is the table of trust,
  `docs/axKit/trust.json`; axHelp itself is one since 2026-12-24, and axChatLocal, closed to programs today,
  becomes part of axAI, a protected one, at layer e): the proposal of 2026-12-19, "axHelp steers, it never reads", is taken back by the
  maintainer's answers of 2026-12-24 (bundle SPEC.md AX-11.17, AX-11.25). A protected app answers no program: axHelp
  starts none, reads nothing there and runs no command there, and tells the user how he opens the app himself.
  Beside that, decided on the evening of 2026-12-25 and not built, in place of the consent for each pair of
  protected apps that stood here: while an encrypted database is unlocked, the local axHelp may read it, only
  after the user's master password is typed in axHelp itself, for as long as the unlock's type says (his words of
  the night of 2026-12-25: for this operation, for the session, or one of a few timed choices; bundle SPEC.md
  AX-11.25; "for that session" stood here). It reads and never changes, it
  reads the database and never a protected app's window, and a field of the type password stays hidden from
  its text. The password is asked only after the user's own key in axHelp, never at its start, so questions
  about documents, keys and the window need none. axHelp reads no KeePass database until axKit handles that
  format itself, after 6. Decision D5.
  Decided on 2026-12-25 and not built (bundle SPEC.md AX-11.21, AX-11.24, AX-11.25; `plan.md`, statements 8, 48a
  and 74a). What axHelp itself keeps rests in the protected
  store of layer d when its own phase reaches it; of a conversation it keeps nothing past the window, and a log of
  questions only where the user turned it on (decision D7, 2026-12-31). No program asks anything of a protected app,
  and only the user's hands change a database, in its own app's window (the maintainer's answers of the evening of
  2026-12-25 and of 2026-12-31). A secure request is a program's change of a kept command line in an ordinary app, and
  a proved axHelp writes past none:
  axHelp, proved or not, changes no kept command line (a shell, an MCP server, an Open with program, the server
  program of a chat connection, a workflow's command, Start with Windows) past the user's own answer. And no program
  asks anything of axHelp itself: nothing reaches it (rule 4). And axHelp adds no MCP
  server and no other outside thing for now (the maintainer's words: "i think axhelp should not allow mcps or any
  other things to be added for now. we can give a single path for parsers and external things to be added at a
  later point"). His thought of the same moment, no decision: since axHelp will run things in axTerminal, that
  may become the mechanism by which a command reaches an outside handler.
- LH-6.5 **The channel.** Decided on 2026-12-24 as the handshake of bundle SPEC.md AX-11.17, and its protocol by
  his answers of 2026-12-25; not built: a window knows axHelp from every other program by a proof, never by a
  name. The window makes a fresh key for each connection and asks Windows which process is at the other end of the
  pipe, which must run the same program file as the window's own (the check this clause proposed on 2026-12-19,
  now one half of the proof); it puts the key into that process and nowhere else; axHelp proves that it holds the
  key by challenge and answer, the key never sent, the window proves the same key back, and the request travels
  sealed under it. From layer c the background process's run key is a second key in the proof, so that every
  start goes through that process, and an axHelp or a window it did not start knows no one (his choice, against
  the recommendation). When a proof fails the window says nothing and judges axHelp's request as any program's,
  and axHelp tells the user in one sentence. What this holds and what it does not, said plainly: it keeps
  every other program's ordinary use out, an agent or an MCP client that talks to the documented pipe; it does not
  hold against code that already runs as the user and reads axKit's memory, axKit's threat model since 2026-12-02.
  It is built with the gate of the framework's layer a, tested there with the tests' own console programs and the
  window scripts of the refusal, since no true axHelp exists before phase 4; until it is built and tested, and a
  row of exceptions is added at his word, axHelp is judged as every program and has no exception. Decision D6.

### LH-7 Another handler, and the hand-over to a model, optional

- LH-7.1 axHelp tries all of its methods. When none fits, or when the one it chose was wrong, it says that the parse
  did not work and offers a list of handlers to try again with (decision D3, 2026-12-31): a request it took for a new
  calendar event and that meant opening a folder is tried again with the handler he names. One of the handlers is
  "send to axAI". It opens the list of axAI's chats that the request can go to, with the passages axHelp found. One
  chat may be made the default: it is a row at the list's end, taken by Enter on an empty field. There is no fuller
  pinning for now. axAI is an access layer the user chose and agreed to; axHelp starts it only at his word and does
  not depend on it. The hand-over goes one way: the answer is read in axAI, and nothing of it comes back to axHelp
  (rule 4 of `apps-of-7.md`).
- LH-7.2 axChatLocal keeps its pinned model as the connection offered first (LH-1.7), and takes it into axAI. The
  model's download becomes axNetwork's (decided 2026-12-31, not built).
- LH-7.3 The network: axHelp makes no request at all, to this computer or any other. Rule 8's list of the places
  where axKit's own code makes network requests does not grow, and the place that was Claude's for AI help goes.

### LH-8 The exam: how "good enough" is known

- LH-8.1 A file of requests with what each must lead to (the goal, the command, the passage's source, or "beyond"),
  `tests/fixtures/help-exam.json`. It starts from the goals' titles, said the way people say them, slips of the keys
  among them, and grows from the maintainer's own questions: every request of his that axHelp got wrong joins it,
  with the table entry or the rule that mends it.
- LH-8.2 The whole engine is run against it in the tests, at every push: the count that pass may only rise (a number
  kept in the file, as the goal counts are).
- LH-8.3 The exam is also the evidence of LH-2.7: the requests that stay wrong after the tables are mended show
  whether a model would have a part, and which.

## 5. What goes (the clean-up, LH-1.8)

It goes in two parts since 2026-12-31. AI help in every window goes first, now, before the stages below (`plan.md`,
"The order of building", step 1); what today's axHelp stands on goes at stage 4.

- LH-9.1 Out of the shared code: the run of Claude Code for a question (`AiRequest`, `AiAnswer`), its settings
  (`claudePath`, `model`, `folders`, the working folder), the consent "AI help" for Claude Code, the menu axKit,
  Claude with its six items, the guides written into a working folder with their rule files and the check of that
  folder (`AiDocumentation`'s writing, `AxKitToolsRule` for it, `AiFolderCheck`), and the security rules that held
  them (SR-59, SR-60, SR-61 and those beside them), retired with their reasons.
- LH-9.2 Shift+F1, "Ask about this window", leaves every window now, with AI help (decided 2026-12-31). A window's
  own axHelp is a later work with a specification of its own (LH-1.20).
- LH-9.3 axHelp becomes a window of its own in place of an axChatCloud window with another title. The hotkey stays.
- LH-9.4 What stays Claude's: axChatCloud, and "Add axKit to Claude Code" for axKit Tools. Both go into axAI at
  layer e (decided 2026-12-31, not built).
- LH-9.5 **Two pathways, so that nothing is lost** (decision D1, 2026-12-31). Today's axHelp is also the key that
  opens a conversation with Claude from anywhere, and the screenshot key that lets Claude describe the screen. axHelp
  keeps taking the current selection and a screenshot, handled on this computer. axAI has one key from anywhere,
  Ctrl+Shift+Apostrophe, which opens a list of its conversations, like axOpen's, where typing a chat's name resumes it:
  there Shift+Enter quotes the selected text in that conversation and Ctrl+N in a new one, and the user sends it (the
  maintainer, 2027-01-01). No key sends anything to axAI from another program, and no picture reaches it. What the engine
  does with a screenshot is still to design.
- LH-9.6 Fell away on 2026-12-31: the Claude question service, whose name it kept, goes with AI help.

## 6. The stages

Each stage ends at a point the maintainer can use and hear. AI help has gone before them (section 5). In the stages
the measure and the data come first, and the Claude part of axHelp goes last, so that axHelp never stands without an
answer.

- **Stage 0, the ground.** His decisions of section 8, all answered. The one list of goals with their steps, generated and checked
  (LH-3.3). The exam's first hundred requests.
- **Stage 1, the reference.** The kinds, the tables, the mending of words, the index and the answers with their
  sources, pure code in `AxKit.Core` with the exam in the tests; axHelp's window on it.
- **Stage 2, the actions.** The closed tools through the judging of today, the patterns of LH-4.3, the channel of
  LH-6.5, the protected apps as decided, the lists to choose from.
- **Stage 3, the other handlers and the hand-over.** LH-7: the list of handlers to try again with, and the request
  and its passages given to a chat of axAI at the user's word.
- **Stage 4, the removal and the documents.** What is left of section 5, axHelp's own Claude part; axHelp's
  specification rewritten as the
  specification of what was built, and this page deleted; rule 8, rule 11's list, the lists of standalone apps and
  access layers; privacy, security, the data map, the outside calls, the Store's texts.
- **Stage 5, the hearing.** His ear on every new sentence, the pass with NVDA, the exam's result, the release.

In 6, axHelp is these stages and no more (the maintainer's word of 2026-12-25 on the scope of 6). Moved out of 6,
to 7 (`plan.md`, "Moved out of 6 on 2026-12-25"): the request templates filled in a discussion, a rule tree he edits
himself, the recent activity of the apps
as context, and parsing a plain question about a list. The escalation to a network service, which was among them, is
dropped (LH-7.3).

## 7. The risks, each with what answers it

- A request worded in a way no table knows finds nothing. Answered by the table of other words and the mending of
  LH-4.2, by the exam growing from every miss, by the passages as the fallback, and by the hand-over; and measured
  (LH-8.3) before anything heavier is considered.
- The tables are work to keep. Three of the four are generated from what the tests and the windows already hold, so
  they cannot go stale; the fourth grows one entry at a time, each with its reason.
- The answers read like a manual and not like a person. Accepted: they are the tested words, short, and the same
  every time.
- The work grows into a general chat. Answered by the kind "beyond" and LH-1.6.
- The tables are English. They are tables, so the localization that follows the refactor translates them as it does
  every other table; a model would have brought other languages with it, and this is the one thing given up.

## 8. His decisions

All are answered; none is built.

- **D1 Claude from anywhere, and the screen's picture.** Decided, 2026-12-31, in place of the two options asked: two
  pathways (LH-9.5). His words: "i flightly consused and think that these are still axhelp and we allow pathways for
  screenshot handling and other things"; "axhelp should be able to take the current selection and a screenshot so we
  can handle those locally. and then we will want a way to let a user use a different key to send to axchat"; and of
  the key to a conversation: "that should just pop a list like axopen and the user can type the name of the chat to
  resume it". Of these the key that sends to a chat fell away on 2027-01-01 (LH-9.5).
- **D2 No neural network in axHelp.** Decided, 2026-12-19: yes ("the local axhelp that is self contained"). A model
  is reached through axAI by the hand-over alone, and the question is opened again only on
  the exam's evidence.
- **D3 The hand-over.** Decided, 2026-12-31 (LH-7.1). His words: "axhelp should try all of its methods and then tell
  the user the parse did not work and offer to let the user have a different handler try again"; "one of those should
  be to sned it to axai and should pop the list of chats it can send it to"; "i do not know if we want to add a full
  pinning mechanism, but at least a single default".
- **D4 What axHelp may do without asking.** Decided, 2026-12-31: "Settings too, each asked", against the
  recommendation that settings stay never. What a tool may do today (read and change run, open and act ask), and a
  setting changed only after a question of its own each time (LH-6.2).
- **D5 The protected apps.** Settled by his answers of 2026-12-24 and of the evening of 2026-12-25: a protected
  app's window answers no program, and the local axHelp reads an unlocked encrypted database only after his
  master password typed in axHelp itself, for as long as the unlock's type says (LH-6.4). The consent for each pair of apps, and the
  review of its design that was open here, are dropped.
- **D6 The channel.** Decided, 2026-12-24: the handshake of bundle SPEC.md AX-11.17, and the plain statement of
  LH-6.5. Its protocol decided, 2026-12-25, after his review: a fresh key for each connection, put into the process
  Windows names at the other end and proved by challenge and answer both ways, and from layer c the background
  process's run key as a second key.
- **D7 What is kept of a conversation.** Decided, 2026-12-31: nothing past the window. The log of questions asked for
  on 2026-11-17 is a switch of its own, off at first; it is also what would feed the exam from other users.
- **D8 The release.** Decided, 2026-12-19: a release of its own in 6 ("i think the local axhelp that is self
  contained could be 6.3"). It is 6.4 since the same day, when he left the split of the releases to the assistant
  and the inventory and the menus got a release of their own before it (`plan.md`, "The releases of 6"): 6.2, the
  inventory of every app's workflows and goals and the menus put in order, since the commands' words are its
  vocabulary, and 6.3, the questions and forms. One piece of 6.1 prepares it too: the closed list of what a tool
  runs unasked, since its tools are that list.

## 9. What this replaces in the other plans

`plan.md`: "axHelp: a search index or grammar rules, and a log of questions" and "axHelp on the item in focus" are
parts of this plan or follow it; "A request in plain words inside a window" is the window's own axHelp, after it.
`docs/axChatLocal/local-system.md` (questions over the user's own records) is another thing and stays where it is:
axHelp's corpus is axKit's documents alone.
