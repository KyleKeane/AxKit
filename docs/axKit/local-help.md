# axHelp as a local assistant: the plan

The maintainer's decision of 2026-12-19: axHelp and every AI help of axKit leave Claude and run on this computer, on
llama.cpp with one model that is the same for everyone. This page is the plan of that work: what is decided, what
exists to build on, the design, the stages, what is measured, and the decisions that are still his. Nothing of it is
built yet, and nothing is built before he has gone through it. The item is "axHelp: a fully local assistant on
llama.cpp with one fixed model, in place of Claude"; the specification of today's AI help is `ai-help.md` and of
today's axHelp `docs/axHelp/SPEC.md`, which this work replaces when it is built.

## 1. What is decided (his words of 2026-12-19, sorted)

- LH-1.1 axHelp is "fully local", "a reference helper and agentic runner for managing axkit". It needs no network and
  no subscription.
- LH-1.2 It runs on llama.cpp with "a default local model", one model "for everyone so there is consistent performance
  across all users".
- LH-1.3 It answers questions about axKit from axKit's own documents ("uses rag").
- LH-1.4 What the user asks is sorted by "very cleanly defined linguistics", "old school nlp", into questions and
  actions, and the model gets "a lot of discrete tooling", built from the workflows of the tests, "so that even a small
  local model can be used".
- LH-1.5 It does things for the user through "a well defined set of tools that the user can rely on", also in the
  sensitive apps, through tools of axKit's own or "authenticated apis between our apps", "without allowing mcp access
  to other programs".
- LH-1.6 Past what it can do, it points the user to axChatLocal or axChatCloud "with a better model".
- LH-1.7 axChatLocal gets the same model as a default connection; other local models are the user's to add there.
- LH-1.8 Every AI help integration is "completely cleaned and refactored to use this new built in assistant".
- LH-1.9 A dedicated release, "maybe 6.3", with a mature plan first.

## 2. The idea in one paragraph

The model is the last step, not the first. A request goes through three layers, and each layer answers what it can
before the next is asked. First rules: the request is put into one of a closed list of kinds, and its words are matched
against the names axKit already has for its apps, commands, keys and tested goals. Then retrieval: the passages of
axKit's own documents that fit are found by a word index. Only then the model, and only for two small jobs: to put an
answer into a few sentences from the passages found, and to choose one of a handful of candidates when the rules found
several and could not tell. The model never invents a tool call: its output is held to a form axKit gives it, so the
worst a small model can do is choose the wrong one of five things that the user is then asked about. This is what
makes one small model enough, makes the answers the same for everyone, and keeps most answers instant.

A consequence worth deciding on purpose (section 8, D2): with this shape axHelp is useful with no model at all, as a
reference that finds the steps, the key and the command, and the model makes it better.

## 3. What exists to build on (read on 2026-12-19)

- LH-3.1 **The model and its server.** axChatLocal starts llama.cpp's server itself (`docs/axChatLocal/SPEC.md`
  CH-10): on 127.0.0.1 alone, on a free port, with a key made anew at each start and kept in memory, a fixed
  environment, never a tool or agent option, stopped when the port listens anywhere else or a request without the key
  is not refused (`AxChatLocal.Core`: `LlamaServer`, `ServerProcess`, `LlamaInstall`, `ModelDownload`, `OpenAiChat`).
  One model is pinned by its length and SHA-256 and downloaded only at the user's yes: Ministral 3 3B, about 2.1 GB,
  Apache 2.0 (CH-10.4a). llama.cpp itself is installed by winget at the user's yes (CH-10.1a) and watched by
  `tools/upstream.ps1`. The chat client sends no tools and no form for the output today.
- LH-3.2 **The documents.** Eighteen user guides (370 KB), the how-to pages of the tested workflows, the page of every
  window's commands, the key map, the sounds and the kinds of event, the cases, privacy and the changelog are embedded
  in the program already (`AxKit.Core.csproj`); today they are written into Claude's working folder for Claude to
  search (`AiDocumentation`, ai-help.md AH-7).
- LH-3.3 **The commands.** `docs/axKit/window-commands.json`: 2,181 commands of 18 apps, each with its label, menu,
  key and mark (read, open, change, act), and whether it is never run for a tool. A command is found by its name by
  one rule (`command-language.md` section 5, `CommandNames`).
- LH-3.4 **The goals.** The window scripts hold about 800 goals, each a user's aim in a sentence with the keys that
  reach it and what is heard (`user-workflows.md` WF-3; the pages `docs/axKit/workflows/<app>.md`). There is no one
  machine-readable list of the goals with their steps: `goal-counts.json` and `workflow-record.json` name them, and the
  steps are in the generated pages alone. Stage 0 makes that list.
- LH-3.5 **The door for tools.** axKit Tools (`mcp.md`): fourteen tools, every command judged by its mark, read and
  change run at once and open and act ask the user first, settings never changed, a program's question never answered,
  paths judged, the sensitive apps closed unless the user opens the door in the window. The pipe is this account's
  alone, and any program of this account can ask a window's pipe directly (MC-6.3): the doors, not the pipe, are what
  hold.
- LH-3.6 **Words.** `TextMatch` (words, folding, a rank), `Palette`, `Accents`, `TypeAhead`. No index exists.
- LH-3.7 **What depends on Claude today.** Shift+F1 in every window runs Claude Code once per question
  (`AiRequest`, `AiHelpFlow`, `AxKitForm.Ai.cs`); axHelp's conversation is an axChatCloud window on Claude Code with
  the model Haiku, its working folder holding the guides, rule files and an agent (`HelpSettings`,
  `WorkingFolderFiles`, `AiDocumentation`, `AxKitToolsRule`, `AiFolderCheck`); the screenshot key puts a picture into
  that conversation. No app has AI code of its own: everything is in `AxKit.Core/Ai`, `AxKitForm.Ai.cs`,
  `AiHelpFlow` and axHelp's two projects.

## 4. The design

### LH-4 The request: a closed list of kinds

- LH-4.1 Every request is one of these kinds, decided by rules alone (tables of words in `AxKit.Core`, tested): **how**
  ("how do I rename a file") answers with the steps of a goal; **key** ("what does F8 do here", "which key copies the
  path") answers from the key map and the command inventory; **what** ("what is the Favorites list", "what was that
  sound") answers with a passage, or from the kinds of event and the window's recent actions; **here** ("where am I",
  "what can I do here") answers from the window's own state and commands; **do** ("add milk to my shopping list",
  "open the downloads folder", "turn word wrap off") runs a tool; **beyond** (anything that is not about axKit or a
  thing axKit does) is answered with one sentence that says so and names axChatLocal and axChatCloud.
- LH-4.2 The rules: the text is folded (`TextMatch.Fold`), cut into words, the words of no weight left out, and what
  is left is matched against four tables that are generated, never written by hand: the apps' names, the commands'
  labels, the goals' titles, the keys. A small table written by hand holds the words people use for axKit's words
  (bookmark for favorite, shortcut for key, folder for directory), each entry with the request that showed the need.
- LH-4.3 No threshold decides (the maintainer's rule): a request that names exactly one command, goal or app is
  taken as that one; one that fits several shows them as a list to choose from, the best first; one that fits none
  goes to retrieval and, with the model there, to the model. A number ranks; it never decides.
- LH-4.4 Each request stands alone. The one thing carried from the request before is its subject, so that "and how
  do I undo that" is understood; "do it" and "yes" typed into the field never run anything: running is chosen in a
  list (LH-6.4).

### LH-5 Retrieval: axKit's own documents, a word index, nothing else

- LH-5.1 The corpus is closed: the documents embedded in the program (LH-3.2) and the generated lists of commands and
  goals. Never a file of the user's, never a web page, never the content of a window. So nothing a stranger wrote can
  reach the model's instructions, and the same question finds the same passages on every computer.
- LH-5.2 The index is a word index of axKit's own (BM25 over passages cut at the documents' headings, with the
  heading's path kept as the source), built in memory at the first request from the embedded documents, about 1.5 MB
  of text. No package, no database, no file written.
- LH-5.3 An answer always names its source ("axFile's guide, The Favorites list"), and Enter on it opens that guide at
  that heading in axPreview.
- LH-5.4 Embeddings (a second, small model that finds passages by meaning) are not part of the first build. They are
  added only if the exam (LH-8) shows questions that the word index and the table of LH-4.2 cannot find; they would
  mean a second pinned file and its download.

### LH-6 The tools: a closed set, in code

- LH-6.1 The tools are few and typed, each a method with its tests: tell the steps of a goal; say what a key does
  here; open an app, on a path or without; run a command of a window by its name; read a window's state, list and
  commands; add an item to a list of axTask; draft a report. They are today's axKit Tools seen from inside, with the
  two reference tools added.
- LH-6.2 Every action goes through the same judging as a tool's call today (LH-3.5): the command's mark decides
  whether it runs at once or asks, and what is never run for a tool is never run for axHelp either, unless decision D5
  widens one of them on purpose.
- LH-6.3 The model never holds the channel. Code calls the tools; the model's part is a choice among candidates that
  the rules and the index found, written in a form the server holds it to (a grammar or a JSON schema given with the
  request; to be confirmed on the llama.cpp build in use in stage 0, from its own help and a recording). A choice
  outside the candidates cannot be written.
- LH-6.4 Rule 11 holds as it is: what the model wrote says so, with the caution's words from `AiCaution`; an action
  the model chose is asked as a list whose first answer is No, the caution heard with it every time. An action the
  rules found from the user's own exact words (the one command of that name) is the user's own command, and runs by
  its mark as a palette command does.
- LH-6.5 **The sensitive apps** (axPass, axClip, axChatLocal): the proposal is "axHelp steers, it never reads". It can
  open the app and run a command there by name, the result is said by that window itself, and nothing the window
  holds or says comes back to axHelp, into the model's context or into a log. Decision D6.
- LH-6.6 **The channel.** A channel of axHelp's own beside the pipe of axKit Tools: the window answers only a caller
  that is this same AxKit.exe (asked of Windows by the pipe's client process), started as axHelp. What this holds and
  what it does not, said plainly: it keeps every other program's ordinary use out, an agent or an MCP client that
  talks to the documented pipe; it does not hold against code that already runs as the user, which can drive any
  program of his, axKit's threat model since 2026-12-02. Decision D7.

### LH-7 The model: one, pinned, small, optional to the reference

- LH-7.1 One model file, pinned by length and SHA-256, the same for every user of a version of axKit. The first
  candidate is the one axChatLocal already pins (LH-3.1), so that one download serves both apps. Which model it is in
  the end is decided by the exam on a computer without a graphics card, not by a name: stage 0 measures the
  candidates' answers, their speed and their memory.
- LH-7.2 The launcher, the install, the download and the chat client move from `AxChatLocal.Core` to the shared code
  on this second use, unchanged, one piece a commit (rule 4), and the client gains the two things it lacks: a form for
  the output and a limit on its length.
- LH-7.3 The server is started at the first request that needs the model and runs under axHelp's process, as
  axChatLocal's runs under its window. Whether it stays loaded is decision D8: it holds about 3 GB of memory while it
  does.
- LH-7.4 The model's two jobs (section 2) have short outputs by design: a choice, or an answer of a few sentences
  from passages given to it. Its instructions say that it answers from the passages alone and says "I do not find
  that in axKit's documents" otherwise.
- LH-7.5 axChatLocal: a preset "axKit's model" that starts the same file, offered first on a new connection; its
  other connections stay as they are (LH-1.7).
- LH-7.6 The network: axHelp's own requests go to 127.0.0.1 alone. The one request that leaves the computer is the
  download of the model, which exists (rule 8, CH-10.4a); it gains axHelp as a second place that offers it. Rule 8,
  `PRIVACY.md`, `README.md`, `SECURITY.md` and the outside calls change in the same commit.

### LH-8 The exam: how "good enough" is known

- LH-8.1 A file of requests with what each must lead to (the goal, the command, the passage's source, or "beyond"),
  `tests/fixtures/help-exam.json`. It starts from the goals' titles, said the way people say them, and grows from the
  maintainer's own questions: every request of his that axHelp got wrong joins it.
- LH-8.2 The rules and the index are run against it in the tests, at every push, with no model: the count that pass
  may only rise (a number kept in the file, as the goal counts are).
- LH-8.3 The model's part is run against it on the development computer as the window checks are, never in CI, and
  its result is recorded once before a release; the client's reading of the server's stream is tested from recordings,
  as axChatLocal's is (rule 12).
- LH-8.4 The same exam chooses the model (LH-7.1) and says whether embeddings are needed (LH-5.4).

## 5. What goes (the clean-up, LH-1.8)

- LH-9.1 Out of the shared code: the run of Claude Code for a question (`AiRequest`, `AiAnswer`), its settings
  (`claudePath`, `model`, `folders`, the working folder), the consent "AI help" for Claude Code, the menu axKit,
  Claude with its six items, the guides written into a working folder with their rule files and the check of that
  folder (`AiDocumentation`'s writing, `AxKitToolsRule` for it, `AiFolderCheck`), and the security rules that held
  them (SR-59, SR-60, SR-61 and those beside them), retired with their reasons.
- LH-9.2 Shift+F1, "Ask about this window", stays in every window on the new engine, with the window's context as
  today (its title, the control in focus, its commands, never a document's text), and no switch before it: nothing
  leaves the computer and no outside program is asked while the model is not in use.
- LH-9.3 axHelp becomes a window of its own on the conversation window (`ConversationForm`), in place of an
  axChatCloud window with another title. The hotkey stays.
- LH-9.4 What stays Claude's: axChatCloud, and "Add axKit to Claude Code" for axKit Tools. They do not change.
- LH-9.5 **What is lost unless decided otherwise** (decision D1): today's axHelp is also the key that opens a
  conversation with Claude from anywhere, about anything, and the screenshot key that lets Claude describe the screen.
  A small local text model does neither.

## 6. The stages

Each stage ends at a point the maintainer can use and hear. The order puts the measure and the data first, the part
that needs no model second, and the removal last, so that Shift+F1 never stands without an answer.

- **Stage 0, the ground.** His decisions of section 7. The one list of goals with their steps, generated and checked
  (LH-3.4). The exam's first hundred requests. The measurement of the candidate models on the development computer
  (speed, memory, answers), and of what the llama.cpp build in use offers for a held output (LH-6.3).
- **Stage 1, the reference without a model.** The kinds, the tables, the index and the answers with their sources,
  pure code in `AxKit.Core` with the exam in the tests; Shift+F1 and axHelp's window on it. Useful from here on with
  no download.
- **Stage 2, the actions.** The closed tools through the judging of today, the channel of LH-6.6, the sensitive apps
  as decided, the lists to choose from, the words of rule 11.
- **Stage 3, the model.** The shared launcher and client, the held output, the answers from passages, the download
  offered from axHelp, the preset in axChatLocal, the exam's recorded pass.
- **Stage 4, the removal and the documents.** Section 5; `ai-help.md` and axHelp's specification rewritten as the
  specification of what was built, and this page deleted; rule 8 and rule 11's list; privacy, security, the threat
  model's section on a model on this computer, the data map, the outside calls, the Store's texts.
- **Stage 5, the hearing.** His ear on every new sentence, the pass with NVDA, the exam's result recorded, the
  release.

## 7. The risks, each with what answers it

- A small model on a processor alone is slow, a few words a second. Answered by the shape: most requests end before
  the model, and the model's outputs are short. Stage 0 measures it before anything is built on it.
- A small model says wrong things with confidence. Answered by passages only, the source named, the caution, and the
  exam.
- A model on the computer is a possibly dangerous actor (the threat model of 2026-12-03). Answered by LH-5.1 (a
  closed corpus), LH-6.3 (it chooses, it never calls), LH-6.2 (the judging of today), LH-6.5 (nothing sensitive
  reaches it).
- llama.cpp changes when its makers choose. Answered by rule 12: one launcher, one client, recordings, and
  `tools/upstream.ps1`.
- Memory: the model beside NVDA on a computer of 8 GB. Answered by D2 and D8, and said in the guide.
- The work grows into a general chat. Answered by the kind "beyond" (LH-4.1) and LH-1.6.
- The tables are English. They are tables, so the localization that follows the refactor translates them as it does
  every other table.

## 8. His decisions, in the order they are needed

Asked one at a time through the question form, the recommended answer first.

- **D1 Claude from anywhere, and the screen's picture.** Recommended: they stay, as axChatCloud's own, a hotkey that
  opens a Claude conversation and the screenshot key that puts the picture into it; axHelp's key opens the local
  assistant. Or: they go.
- **D2 Whether axHelp needs the model.** Recommended: no. It works as a reference and runs commands with no model,
  and says once that the model makes its answers better, with the download offered. Or: the model is required.
- **D3 The model.** Recommended: the one axChatLocal pins, unless stage 0's measurement says another; his word on the
  result then.
- **D4 llama.cpp.** Recommended: installed by winget at the user's yes, as today, watched by the upstream check. Or:
  one pinned build that axKit downloads, for the same server on every computer, which is one more download of axKit's
  own to state.
- **D5 What axHelp may do without asking.** Recommended: exactly what a tool may today (read and change run, open
  and act ask, settings never). Or: settings too, each asked.
- **D6 The sensitive apps.** Recommended: it steers and never reads (LH-6.5).
- **D7 The channel.** Recommended: its own, answered only to AxKit.exe started as axHelp, with the plain statement of
  LH-6.6.
- **D8 The model in memory.** Recommended: a plain switch, "Keep the model loaded", off at first: loaded at the first
  need and let go when axHelp's window closes.
- **D9 What is kept of a conversation.** Recommended: nothing past the window. The log of questions asked for on
  2026-11-17 would be a switch of its own, off at first.
- **D10 The release.** Its number, and whether stage 1 may go out in an earlier release than the rest, since it needs
  no model and removes nothing.

## 9. What this replaces in the other plans

`plan.md`: "axHelp: a search index or grammar rules, and a log of questions", "axHelp and AI help for another AI
service", "Natural-language operations through Shift+F1" and "axHelp on the item in focus" are parts of this plan or
follow it. `road-to-6.1.md`: "AI help offline", under 7.0 or later, is this work with a release of its own.
`docs/axChatLocal/local-system.md` (questions over the user's own records) is another thing and stays where it is:
axHelp's corpus is axKit's documents alone.
