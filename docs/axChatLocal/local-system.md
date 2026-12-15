# axChatLocal's local system: design record

The maintainer's private AI system for work: axChatLocal on a local llama.cpp server, models chosen and managed from axKit,
questions answered from folders of his records, every document checked before it reaches a model, and every finding
reviewed by him. This file is the design record: the requirements in his words, the decisions, the chain and what it
touches, what axKit builds and what the user adds, and what is still open. Built: axChatLocal on the llama.cpp
server, its launcher and model management, its kept conversations and the data-flow file (section 8, `SPEC.md`
section 8); the collections, the intake check, the review lists, the custody record and the converters are designed
here and not built.

## 1. The requirements (the maintainer, 2026-11-30)

- "Stabilize axChatLocal so I can start working on my local model at work with complete privacy, using axKit to do other
  things." axChatLocal reaches his work computer in 6.0.0, published at his word.
- "Select models from llama.cpp and have an interface for managing that system" (built: `SPEC.md` CH-10.3).
- "A RAG system that can be pointed at a local directory so I can ask questions about things in my records."
- "Very concerned about ensuring absolute privacy and protecting secure data." "We should prepare an analysis of
  whatever tools we decide to include in the chain and think carefully about which things we build into axKit
  directly and which things we leave to the user to add onto the system."
- A converter the user adds (pandoc named, its maker and trust to be checked), run locally through axKit's own tools
  (axAutomate, axTerminal or axTask), then a safety scanner, then the text into axChatLocal. "We want to keep things simple
  for the user, but we should ensure we are not skipping any corners."
- "A system that surfaces any potentially malicious content for review": student submissions and external documents;
  "a report and record of any issues that can then be reported"; "anything that could be executed should be flagged
  into a list and anything that could be malicious should be in another list"; reviewed in axTask "so I can review
  each and provide feedback that can be used to build a better classifier"; he can train custom models, "so the more
  local data I collect the better".
- "The strictest policies regarding protection of this data; assume everything is absolutely kept secret and
  protected." "An absolutely bulletproof system that I can use in any context with an absolutely clear chain of
  custody and very clear boundaries about where data is flowing and which components touch any data." "A network
  flow diagram", "full transparency about what we are doing with data, so that we have the responsibility to identify
  and handle any issues so others will not discover them and exploit them." "Safety monitoring for all components to
  stop execution if anything is violated."

No system is bulletproof in the absolute. What this design promises is narrower and testable: every boundary is
written down (section 3) and tested in code, and what axKit leaves to Windows is said (section 6). Each claim about
data is one the tests can show to hold.

## 2. The rules for data (binding on every part)

- **D1 Secret by default.** Every document, every passage cut from one, every vector, every conversation, every
  finding and every training record is secret. It stays on this computer, in the user's own folders (AX-5.11), and is
  encrypted for his Windows account (DPAPI, `AxKit.Core/UserSecret`) where axKit writes it. No part of it enters a
  log, a report (F4), Copy diagnostics, a crash dump axKit writes, or the repository.
- **D2 Nothing leaves the computer.** axKit's own code makes no network request in the chain except to the llama.cpp
  server it started on 127.0.0.1, over plain http, a path with no wire (axChatLocal reaches this computer and the local
  network alone, SPEC.md CH-7.2), a kind of contact of root rule 8, stated in PRIVACY.md, SECURITY.md, README.md,
  docs/axKit/README.md and AX-11.11. The one request outside it brings data in and sends none
  out: Download the model (SPEC.md CH-10.4a), one pinned model file from Hugging Face, only at the user's press and
  yes, before the chain holds anything; nothing of a record, a passage, a conversation or a finding is in it. No
  program of the chain is started with an option that
  downloads, tunnels, shares or fetches (section 5).
- **D3 Read in place.** A collection's files are read where they lie and never copied; what axKit keeps of them is the
  index (passages and vectors, encrypted) and their fingerprints.
- **D4 Each kind of data has a retention.** The index lives until the collection is removed; conversations are off
  until turned on (the maintainer's decision of 2026-11-25, SPEC.md CH-5.3: kept for a week, a month, a year or until
  removed, a month at first, the older files removed at axChatLocal's start); findings and training records are kept for a period the maintainer sets
  (open point 9.4), then removed with a line in the custody record.
- **D5 The least excerpt.** A finding holds the smallest excerpt that shows it, with names replaced by keyed pseudonyms
  (section 7); the training export holds only an id, the text and the label.
- **D6 Documents are data, never instructions.** Text from a record reaches the model only inside clear delimiters
  with its source, under a system prompt that it is to be quoted and never followed; the model has no tools (CH-D6);
  its answers carry the AI caution (root rule 11) and the list of sources.

## 3. Where data flows: the components and what each touches

The data-flow page is generated from data, as `outside-calls.md` is: each component declares in one file
(`docs/axChatLocal/data-flow.json`, with its build) what data it reads, what it writes, where, and what it may reach; a
script writes `docs/axChatLocal/data-flow.md` from it as tables and a path in words (never an image alone, so that NVDA
reads it); and a test fails when the code does something the file does not declare (a new `Outside call`, a new
place written). Built, with the rows of what is built: `data-flow.json`, its page
`data-flow.md` (`tools/data-flow.ps1`) and `DataFlowTests`. The table below is the whole chain as designed, from
which the file takes each row as it is built.

| Component | Reads | Writes | May reach | Never |
| --- | --- | --- | --- | --- |
| The user's records (a collection's folder) | (the source) | nothing (read in place) | | copied, moved, uploaded |
| axKit's text reader (plain text, Markdown, CSV, HTML, .docx as ZIP and XML) | the record | passages in memory | | runs scripts, fetches links, renders images |
| Windows' text readers (IFilters: .pdf, old Office), in a child process with a time limit | the record | text to axKit through a pipe | | the network (a firewall rule, section 6) |
| A converter the user added (pandoc), in a child process | the record | text to axKit through a pipe | | the network (pandoc `--sandbox`; a firewall rule, section 6) |
| The intake check (axKit's own, section 7) | the record and its text | findings (encrypted) | AMSI (in-process, Windows) | sends a sample anywhere |
| Microsoft Defender's scan (optional, the user's choice) | the record | its verdict | Microsoft's cloud, by Defender's own settings (stated, section 5) | |
| The index (AxChatLocal.Core, SQLite from Windows) | passages | the collection's file (encrypted) | the llama.cpp server, for vectors | |
| The llama.cpp server (started by axKit, section 4) | requests from axKit | replies to axKit | 127.0.0.1 only | downloads, the web UI, the tunnel, tools |
| axChatLocal's window | the user's question, the replies | the conversation (off until turned on) | the llama.cpp server | |
| axTask (the review lists) | findings | his labels and notes (encrypted) | | |
| The custody record (section 6) | every step's facts | its own file (encrypted, chained) | | |
| The training export | labelled findings | one JSON Lines file he asks for | | names, whole documents |

## 4. The model server and choosing models

- **llama.cpp is an outside program** (like Git or Claude Code): the user installs a build; axKit checks at each start
  that the options it passes still exist in `--help`. Tested with b12810. `tools/upstream.ps1` watches the installed
  build's version (`SPEC.md` CH-9.2).
- **axKit's own launcher** (one place, root rule 12) starts `llama-server.exe` as a child with exactly: `--host
  127.0.0.1 --port <free port>`, `--cors-origins localhost` (the default allows every web origin, so any page in a
  browser could call the server), `--no-ui` (the built-in web UI carries sign-in and sharing), `--offline`,
  `--models-dir <the user's model folder>`, `--models-preset <axKit's INI>`, `--models-max` as memory allows (1 to 16,
  never 0, which is no limit), its working folder the program's own (ggml loads its backends from the working folder,
  so never the model folder), and an environment of a fixed list of Windows' names alone with the key: a new random one
  for each start, kept in axKit's memory alone, in `LLAMA_API_KEY`, which the router hands to its model processes, so
  that they too refuse a caller without it (with the key in `--api-key-file` the model processes took any caller of
  this computer). The start is a plain one, in a Windows job that ends the server with the window; the `--help` run
  is the same start, its output read; once the server answers, axChatLocal checks that its port listens on this computer
  alone (section 6). The key in the environment is never on disk, but a program of the same Windows account can read
  a process's environment, so it keeps out other accounts, not this one; the help runs without it; the profile's
  folders of settings stay out of the environment, `USERPROFILE` stays (b12810's router needs it). It never passes `-hf`, `-mu`, `-dr`, a `--*-default` preset, `--connect`, `--tools`, `--agent`, any MCP option,
  `--api-key` or `--api-key-file`, and axKit never calls the router's `POST /models` or `DELETE /models` (by a reading
  of b12810's source, `POST /models` starts a download that does not honour `--offline`; open point 9.1). The model
  processes take an `image_url` of a request and may fetch a public picture: axChatLocal sends none, and the Windows
  Firewall rule (section 6) is what keeps the program itself from the network.
- **Choosing and managing models** in axChatLocal (Session, Models): the router's `GET /models` (name, state), Load and
  Unload (`POST /models/load`, `POST /models/unload`), the model of a conversation by the request's `model` field; the
  INI preset written by axKit from the user's choices (which file is the chat model; an embedding model and a
  reranker join it with the collections stage, section 8), never edited by hand.
- **Model files are the user's:** he fetches GGUF files once into his model folder, by hand or, for the one chat
  model axKit offers, with the page's Download the model (SPEC.md CH-10.4a): Ministral 3 3B, by Mistral AI, one file
  pinned by commit, length and SHA-256, from its maker's page on Hugging Face, kept only when it matches; axKit
  downloads no other model and llama.cpp's server none. Planned and not built: axKit shows each file's size and
  SHA-256 and checks it against a hash he pastes. Candidates:
  for this 7 GB computer nomic-embed-text-v1.5 Q8_0 (146 MB, Apache-2.0) or bge-small-en-v1.5 (37 MB, MIT); for
  records in several languages Qwen3-Embedding-0.6B (639 MB, Apache-2.0); a chat model by his choice.

## 5. The tools of the chain, and who adds them

| Tool | Who makes it | Built in, or the user's | Trust and limits | How it runs |
| --- | --- | --- | --- | --- |
| llama.cpp server | the ggml-org project (MIT) | the user's (installed), axKit's launcher | the router is "not recommended in untrusted environments" by its own policy; CORS and the web UI need the options above; private vulnerability reporting closed | section 4 |
| SQLite (`winsqlite3.dll`) | ships with Windows (3.53.4 here, with FTS5) | built in (P/Invoke) | Microsoft says apps may use it; its exports are not documented for P/Invoke, so a test pins what axKit calls | in axKit's process |
| Windows' text readers (IFilters) | Microsoft | built in (Windows) | a filter runs in the process that calls it, so axKit calls it in a short-lived child; the PDF reader is `Windows.Data.Pdf.dll` here (since which Windows: open point 9.3); no .docx filter without Office | child process, time limit |
| AMSI (`AmsiScanBuffer`) | Microsoft, with the installed antivirus | built in (Windows) | finds malicious script and macro text, not prompt injection | in axKit's process |
| Microsoft Defender's command line | Microsoft | the user's choice, off until turned on | cloud protection is on by Windows' default and sends file metadata; the default sample setting sends "safe" samples by itself; may need an elevated prompt (open point 9.3) | child process |
| pandoc | John MacFarlane and contributors (GPL-2.0-or-later); Windows builds signed through SignPath since 3.9, no checksum files | the user's (added) | the safest of the converters for formats axKit does not read; always `--sandbox -t plain`; no PDF; CVE-2023-35936 and 2023-38745 (file writes), CVE-2025-51591 (iframe fetch) | child process, time limit, the watchdog |
| LibreOffice headless | The Document Foundation | not adopted for untrusted files | 50 security advisories in 2026 | |
| MarkItDown | Microsoft | not adopted | fetches URLs in `convert()`, sends audio to Google | |
| opencode | anomalyco (MIT) | not adopted as the RAG system | no index or embeddings (the model greps); several network contacts each with its switch; open NVDA issues in its terminal UI; perhaps later as a second agent under an access layer | |
| AnythingLLM, Open WebUI, PrivateGPT, LM Studio, GPT4All, Khoj, Jan | various | not adopted | telemetry on by default (AnythingLLM, Khoj), update checks (Open WebUI), no encryption of the index (all), not usable with NVDA (GPT4All, LM Studio) | |

The user runs an added converter through axKit's own tools, never a second interface: a step of a collection's
intake that names the converter (axAutomate or axTask runs it; axTerminal shows the exact command for one file), with
the safe options fixed by axKit's one place for that program.

**Converters are one modular family, never one tool locked in** (the maintainer, 2026-11-30: text from images and
OCR "should be a clear modular add on that can have other tools as options, since we do not want to lock in on a
particular functionality; there will be many options for this operation and we just want a seamless tool with options
for methods that a user can use"; where it lives beside the document conversion is still to be decided). So axKit knows a few
**operations** (text from a document, text from an image, later others), and each operation has **methods** the user
chooses among: for text from an image, Windows' own reader (`Windows.Media.Ocr`, which axPreview uses), a local
OCR program the user adds, or a local vision model through the llama.cpp server; for text from a document, axKit's own
readers, Windows' text readers, pandoc. Each method is one place of axKit's own (root rule 12: its program, its safe
options, its run in a child process with a time limit and in a job), and every method of an operation gives the same result shape (text, with where each part came from), so the
intake, axPreview and axChatLocal use any of them alike. The user picks a method per operation in one setting, axKit-wide;
a method missing on the computer is said, never a silent fallback to another. The design of this family is part of
the collections stage's specification (section 8); axPreview's OCR moves onto it when it is built.

## 6. What is defended, and by whom

- **The threat model** (the maintainer's decision of 2026-12-02; bundle SPEC AX-11.13): axKit does not defend against
  code already running as the user: such code reads what the user reads. axKit keeps secrets from other accounts
  (DPAPI), from the network, and from its own logs, reports and axKit Tools. Windows holds the rest: the firewall,
  BitLocker, the account's boundary.
- **What axChatLocal does for the server it starts** (`SPEC.md` CH-10): the exact options of section 4 and no other, a clean
  environment, a new random key for each start, 127.0.0.1 alone, a Windows job that ends the server and its model
  processes with the window, and one check once the server answers: its port listens on this computer alone, else it
  is stopped with words. There is no approval of the program's files by hash, no start from held files and no
  watchdog: each guarded against code already running as the user, which the sentence above leaves to Windows.
- **The firewall is the control.** An outbound block rule for `llama-server.exe` needs administrator rights. axChatLocal
  offers it (Session, Block the server's traffic, CH-10.6): at the user's Add the rule now it starts Windows PowerShell
  with administrator rights for that one command, Windows asking the user first as its own settings have it (nothing is
  asked where User Account Control is off or axKit already runs as administrator; the maintainer's decision of
  2026-12-15), or the user copies the exact command and runs it himself; the same offer comes once after Install
  llama.cpp now, and a start of the server while axChatLocal's rule is not there says so. Add the rule now refuses
  in any window of a test run and for any path that is not `llama-server.exe` there on a drive, and the elevated
  PowerShell finds its command in Windows' own modules folder alone. The rule is the whole computer's: Windows keeps
  it with the program's whole path, readable by every account. No rule is added unasked or at
  installation, and none is removed or changed. F7 says whether such a
  rule is there, read from the registry, or "not known" when it cannot be read; the rule is found by its name and the program's
  path, active, outbound and a block, and nothing else of it is judged: a rule of that name narrowed afterwards to a
  part of the program's traffic (one protocol, some ports, a profile, other addresses) still counts as there. The
  rule holds while Windows Firewall is on.
- **Open: who else can listen on the server's port.** Plain http on the loopback carries no identity of the server,
  so another Windows account that could listen on the same port would receive the key and the conversation; whether
  llama-server's socket is exclusive is still to be tried with a second account (owed, `docs/axKit/nvda-test-record.md`).
- **Disk encryption** (BitLocker or device encryption) is Windows': it keeps what is on the disk from someone who has
  the disk and not the sign-in.
- **Not built, for the later stages**: a custody record per collection (one append-only file, each entry sealed to the
  one before it by a hash) and a time limit for each converter's child process.

## 7. The intake check and the review lists

- **Before any text reaches the index or a model**, each file is checked by axKit's own code, per format:
  OOXML parts and relationships (`vbaProject.bin`, external templates, OLE objects, DDE fields),
  RTF control words (`\object`, `\objdata`), PDF keywords (`/JavaScript`, `/JS`, `/Launch`, `/OpenAction`,
  `/EmbeddedFile`, `/AA`), HTML scripts and event attributes, links to programs; then the text: invisible characters
  and hidden text (white on white, zero size), and instruction-like phrases aimed at a model; then AMSI on the
  extracted text. A local prompt-injection classifier joins later (a model that runs in llama.cpp, such as Granite
  Guardian, Apache-2.0, or one he trains); Prompt Guard 2 does not run in llama.cpp. Every verdict is a signal for
  review, never a decision.
- **Two lists in axTask**, filled by the check: "Could be executed" and "Could be malicious". One item per finding:
  the file's pseudonymous id, the format, the place, the least excerpt (invisible characters shown by name), the check
  and its words, the date. A file with a "could be executed" finding is not read further until he has reviewed it.
- **His review is the training data.** Each item has his verdict (real, harmless, unsure) and a note; the labelled
  findings are kept as records (JSON Lines, with SARIF 2.1.0 counterparts for reporting) and exported on his command
  with only an id, the text and the label. Public sets to start a classifier from: BIPIA and LLMail-Inject (MIT).
- **A report per intake**: the files read, the findings by list, what was skipped and why; kept with the custody
  record, and the source of anything he reports onward.
- **Student work (FERPA; not legal advice).** A student's submission is very likely an education record: the least
  excerpt, keyed pseudonyms for names, encryption at rest, a written retention, and no sharing of a finding's excerpt
  outside his own review without the rules allowing it.

## 8. What axKit builds, in order

1. Built: axChatLocal on the llama.cpp server (`SPEC.md` CH-1 to CH-8): the openai-chat protocol from recordings,
   the window, a reply heard and stopped, the rule-8 documents.
2. Built: the launcher and model management (section 4, `SPEC.md` CH-10), the data-flow file and its page and test
   (section 3).
3. Collections: the readers, the index on SQLite with FTS5 and vectors, answers with sources (D6).
4. The intake check, the two lists in axTask and the custody record (sections 6 and 7).
5. The converters the user adds (pandoc first), each with its one place.
6. Kept conversations and the context's shortening, built (`SPEC.md` CH-5.2, CH-5.3); the other protocols, not
   built (`SPEC.md` CH-3.1).

Each stage has its tests, its window checks, a second look, and its NVDA hearing owed; each stage not built gets a
specification section before it is built.

## 9. Open points

1. Whether b12810's router with `--offline` still downloads on `POST /models`, which axKit never calls (section 4):
   to try against a closed firewall (and to report upstream as a public pull request if it does, since the project's
   private reporting is closed).
2. Memory on the 7 GB computer of a chat model and an embedding model together under the router, and seconds per
   answer (the chat model alone: `SPEC.md` CH-10.4).
3. Whether `MpCmdRun -Scan -ScanType 3 -File` works without elevation, and from which Windows version the PDF text
   reader ships.
4. For the maintainer: the excerpt length and the retention period of findings and training records.
5. For the maintainer: the chat model and the embedding model for work (the candidates' sizes and licences in section 4).
