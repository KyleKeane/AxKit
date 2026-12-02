# axChat's local system: design record

The maintainer's private AI system for work: axChat on a local llama.cpp server, models chosen and managed from axKit,
questions answered from folders of his records, every document checked before it reaches a model, and every finding
reviewed by him. This file is the design record: the requirements in his words, the decisions, the chain and what it
touches, what axKit builds and what the user adds, and what is still open. The facts behind it, each with its source
and date, are in `local-system-sources.md` beside this file (research of 2026-11-30). Nothing here is built yet; the
first build is axChat's own (`SPEC.md` section 8, stages 1 and 2).

## 1. The requirements (the maintainer, 2026-11-30)

- "Stabilize axChat so I can start working on my local model at work with complete privacy, using axKit to do other
  things." The local server first; Claude Code's stream joins later. axChat reaches his work computer in 6.0.0,
  published at his word.
- "Select models from llama.cpp and have an interface for managing that system."
- "A RAG system that can be pointed at a local directory so I can ask questions about things in my records."
- "Very concerned about ensuring absolute privacy and protecting secure data." "We should prepare an analysis of
  whatever tools we decide to include in the chain and think carefully about which things we build into axKit
  directly and which things we leave to the user to add onto the system."
- A converter the user adds (pandoc named, its maker and trust to be checked), run locally through axKit's own tools
  (axAutomate, axTerminal or axTask), then a safety scanner, then the text into axChat. "We want to keep things simple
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
written down (section 3), tested in code, watched while the chain runs (section 6), and stopped and reported when it
is crossed. Each claim about data is one the tests or the watchdog can show to hold.

## 2. The rules for data (binding on every part)

- **D1 Secret by default.** Every document, every passage cut from one, every vector, every conversation, every
  finding and every training record is secret. It stays on this computer, in the user's own folders (AX-5.11), and is
  encrypted for his Windows account (DPAPI, `AxKit.Core/UserSecret`) where axKit writes it. No part of it enters a
  log, a report (F4), Copy diagnostics, a crash dump axKit writes, or the repository.
- **D2 Nothing leaves the computer.** axKit's own code makes no network request in the chain except to the llama.cpp
  server it started on 127.0.0.1, over https with axChat's own certificate since batch C5 (2026-12-01: nothing of a
  conversation crosses any network in the clear, the loopback included; SPEC.md CH-7.2) (a new kind of contact for root rule 8, stated in PRIVACY.md, SECURITY.md, README.md,
  docs/axKit/README.md and AX-11.11 with its first build). No program of the chain is started with an option that
  downloads, tunnels, shares or fetches (section 5).
- **D3 Read in place.** A collection's files are read where they lie and never copied; what axKit keeps of them is the
  index (passages and vectors, encrypted) and their fingerprints.
- **D4 Each kind of data has a retention.** The index lives until the collection is removed; conversations are off
  until turned on (CH-5, decided 2026-11-25; built in batch C4: kept for a week, a month, a year or until removed,
  a month at first, the older files removed at axChat's start, SPEC.md CH-5.3); findings and training records are kept for a period the maintainer sets
  (open point 9.4), then removed with a line in the custody record.
- **D5 The least excerpt.** A finding holds the smallest excerpt that shows it, with names replaced by keyed pseudonyms
  (section 7); the training export holds only an id, the text and the label.
- **D6 Documents are data, never instructions.** Text from a record reaches the model only inside clear delimiters
  with its source, under a system prompt that it is to be quoted and never followed; the model has no tools (CH-D6);
  its answers carry the AI caution (root rule 11) and the list of sources.

## 3. Where data flows: the components and what each touches

The data-flow page is generated from data, as `outside-calls.md` is: each component declares in one file
(`docs/axChat/data-flow.json`, with its build) what data it reads, what it writes, where, and what it may reach; a
script writes `docs/axChat/data-flow.md` from it as tables and a path in words (never an image alone, so that NVDA
reads it); and a test fails when the code does something the file does not declare (a new `Outside call`, a new
place written). Built on 2026-11-30 (batch C3) with the rows that exist today: `data-flow.json`, its page
`data-flow.md` (`tools/data-flow.ps1`) and `DataFlowTests`. The table below is the whole chain as designed, from
which the file takes each row as it is built.

| Component | Reads | Writes | May reach | Never |
| --- | --- | --- | --- | --- |
| The user's records (a collection's folder) | (the source) | nothing (read in place) | | copied, moved, uploaded |
| axKit's text reader (plain text, Markdown, CSV, HTML, .docx as ZIP and XML) | the record | passages in memory | | runs scripts, fetches links, renders images |
| Windows' text readers (IFilters: .pdf, old Office), in a child process with a time limit | the record | text to axKit through a pipe | | the network (by the watchdog) |
| A converter the user added (pandoc), in a child process | the record | text to axKit through a pipe | | the network (pandoc `--sandbox`; the watchdog) |
| The intake check (axKit's own, section 7) | the record and its text | findings (encrypted) | AMSI (in-process, Windows) | sends a sample anywhere |
| Microsoft Defender's scan (optional, the user's choice) | the record | its verdict | Microsoft's cloud, by Defender's own settings (stated, section 5) | |
| The index (AxChat.Core, SQLite from Windows) | passages | the collection's file (encrypted) | the llama.cpp server, for vectors | |
| The llama.cpp server (started by axKit, section 4) | requests from axKit | replies to axKit | 127.0.0.1 only | downloads, the web UI, the tunnel, tools |
| axChat's window | the user's question, the replies | the conversation (off until turned on) | the llama.cpp server | |
| axTask (the review lists) | findings | his labels and notes (encrypted) | | |
| The custody record (section 6) | every step's facts | its own file (encrypted, chained) | | |
| The training export | labelled findings | one JSON Lines file he asks for | | names, whole documents |

## 4. The model server and choosing models

- **llama.cpp is an outside program** (like Git or Claude Code): the user installs a build; axKit pins the build it was
  tested with (`tools/upstream.ps1`) and checks at each start that the options it passes still exist in `--help`.
  Tested with b12810.
- **axKit's own launcher** (one place, root rule 12) starts `llama-server.exe` as a child with exactly: `--host
  127.0.0.1 --port <free port>`, `--cors-origins localhost` (the default allows every web origin, so any page in a
  browser could call the server), `--no-ui` (the built-in web UI carries sign-in and sharing), `--offline`,
  `--models-dir <the user's model folder>`, `--models-preset <axKit's INI>`, `--models-max` as memory allows (1 to 16,
  never 0, which is no limit), `--ssl-key-file` and `--ssl-cert-file` (batch C5: https on this computer too, with a
  self-signed certificate axChat makes for 127.0.0.1 and ::1 and keeps with DPAPI; its key files written for each
  start into a folder only the account may open and removed as soon as `/health` answered and at every other end of
  the start; axChat pins that certificate's fingerprint for its server; b12810 is built with BoringSSL, so it serves
  TLS with them), its working folder the program's own (ggml loads its backends from the working folder,
  so never the model folder), and an environment of a fixed list of Windows' names alone with the key: a new random one
  for each start, kept in axKit's memory alone, in `LLAMA_API_KEY`, which the router hands to its model processes, so
  that they too refuse a caller without it (the second look at batch C2, 2026-11-30, H1 to H3 and M1: with the key in
  `--api-key-file` the model processes took any caller of this computer, and their prompt cache let a conversation be
  guessed back; a library in the model folder was loaded; `GGML_BACKEND_PATH` or a proxy came in by the environment).
  The program started is the code approved (the second look at C3, H1 and H2; the third, H-b, H-d, M-a, M-b): the
  program and every library in its folder held and hashed, unchanged for the server's life; the server created
  suspended and in its job from its creation, from the held program's native path under Windows' global root (no
  drive letter of the session), its image checked by the native name Windows recorded at its creation and then by its
  file identity, its folder's libraries checked to be the ones held, then let run; the `--help` run the same start,
  its output through a pipe it alone inherits. The key in the environment is never on disk, but a program of
  the same Windows account can read a process's environment, so it keeps out other accounts, not this one (L4); the
  help runs without it (L1); the profile's folders of settings stay out of the environment, `USERPROFILE` stays
  (b12810's router needs it, L8). It never passes `-hf`, `-mu`, `-dr`, a `--*-default` preset, `--connect`, `--tools`, `--agent`, any MCP option,
  `--api-key` or `--api-key-file`, and axKit never calls the router's `POST /models` or `DELETE /models` (by a reading
  of b12810's source, `POST /models` starts a download that does not honour `--offline`; open point 9.1). The model
  processes take an `image_url` of a request and may fetch a public picture (the second look at C2, L3): axChat sends
  none, and the watchdog stops the server at any connection of theirs outside the loopback.
- **Choosing and managing models** in axChat (Session, Models): the router's `GET /models` (name, state), Load and
  Unload (`POST /models/load`, `POST /models/unload`), the model of a conversation by the request's `model` field; the
  INI preset written by axKit from the user's choices (which file is the chat model, which the embedding model, which
  a reranker), never edited by hand.
- **Model files are the user's:** he fetches GGUF files once into his model folder; axKit never downloads one. It
  shows each file's size and SHA-256 and checks it against a hash he pastes. Candidates (sources file, section 2):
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
for methods that a user can use"; it lives beside the document conversion, still to be decided). So axKit knows a few
**operations** (text from a document, text from an image, later others), and each operation has **methods** the user
chooses among: for text from an image, Windows' own reader (`Windows.Media.Ocr`, what axPreview uses today), a local
OCR program the user adds, or a local vision model through the llama.cpp server; for text from a document, axKit's own
readers, Windows' text readers, pandoc. Each method is one place of axKit's own (root rule 12: its program, its safe
options, its approval by fingerprint as section 4's server has, its run in a child process with a time limit and in a
job), and every method of an operation gives the same result shape (text, with where each part came from), so the
intake, axPreview and axChat use any of them alike. The user picks a method per operation in one setting, axKit-wide;
a method missing on the computer is said, never a silent fallback to another. The design of this family is part of
S1's specification (`build-plan.md`); axPreview's OCR moves onto it when it is built.

## 6. The chain of custody and the watchdog

- **The custody record.** One append-only file per collection (encrypted), each entry sealed to the one before it by a
  hash, so that a gap or a change shows: intake (the file's pseudonymous id, its SHA-256, size and date), conversion
  (the tool, its version and the executable's hash, the text's hash), the intake check (each finding's id), the index
  (the passages' hashes), each answer that used a passage (the conversation's id, the passage's hash), each removal
  under a retention. A check reads the chain whole at each opening and says where it breaks.
- **The watchdog.** While any program of the chain runs, axKit checks, and on any violation stops that program, stops
  the chain, writes the reason in the custody record and says it:
  - the llama.cpp server listens on 127.0.0.1 alone (its listening sockets, `GetExtendedTcpTable`);
  - no program of the chain holds a connection to any address but 127.0.0.1 (the same table, by process id);
  - each executable it starts has the SHA-256 the user approved when he added it (a new build is approved anew);
  - a child that outlives its time limit is stopped.
  Built for the llama.cpp server on 2026-11-30 (batch C3, `SPEC.md` CH-10.6): every two seconds over the processes of
  its job, by Windows' socket tables (`GetExtendedTcpTable`, `GetExtendedUdpTable`): every listener on 127.0.0.1 or ::1
  alone, no connection but to the loopback, no program outside the job connected to a model process (they listen
  without a key of their own) or listening on the server's port, every process the approved program (or Windows'
  console host); the program's SHA-256 approved when the user chose it, the file held unchanged from the check to the
  start, a changed file asked about again; once the server answered, its port its own and a request without the key
  refused before the key is sent. On a violation the server and its job are stopped, the reason said, written into the
  conversation and logged in fixed words with numbers; the custody record waits for S1, the firewall rule and the
  converters' children for their stages. Since the second look at C3 (batch C3b, the same day): the server started
  suspended from the held file and checked by its file identity before it runs and before it is in its job (H1); the
  file held for the server's whole life and every process of the job compared by file identity, never by path (H2);
  whatever the watchdog cannot read is a violation, never a pass: a process of the job whose file Windows will not
  say at two checks in a row (H5), no full list of the job's processes or an empty one while the server runs (M4), any
  error in a check (L5); a stop at the start said as the start's (L6). Every word says exactly what is checked (M2,
  M3): "no listener but 127.0.0.1 or ::1, and no outside connection seen at its checks, every 2 seconds".
  Since the third look at C3 (batch C3c, the same day): the approval is of the program and every library in its folder
  (each by name and SHA-256, said as one fingerprint, the list read on request; a file added, removed or changed asks
  again), every one of those files held from the hash to the server's end (H-d); every process of the job compared by
  the native name Windows recorded at its creation, never by reopening a path, a name with a stream being another
  program (H-a, H-b); a live process whose name Windows will not give a violation at once, an ended one passed over
  (H-c); the server and its help in their job from their creation, started from the held program's native path under
  Windows' global root (M-a, M-b); a library added to the folder while the server runs a violation at the next check.
  **The threat model** (the coordinating session, 2026-11-30): the approval and the start guard against the server's
  code being swapped, replaced or added to before and while it runs; the watchdog watches the sockets and the processes
  the job holds at its checks. Code already running inside the server with the user's own rights can defeat any check
  the same account makes (a stream, a rename, a chain of hidden processes, a connection between checks): that is the
  operating system's boundary, a firewall rule or a sandbox, the maintainer's decision on his return page. A finding
  that needs hostile code already running inside the job is Low for this chain.
  **What it cannot see** (the coordinating session's frame, 2026-11-30): a watchdog that watches a hostile program
  from outside never sees everything: a connection that opens and closes between two checks, a name looked up through
  Windows' DNS service (made by Windows' own service, not the server's process), a process started through Windows
  outside the job (a WMI call), a library added to the folder and loaded before the next check, or added in the moment
  between the check before the start and its load, a library the loader takes from Windows' own folders (since the
  last look at C3c the server's `PATH` holds those alone, and a name Windows has is taken from System32 first). Only the operating system covers
  these, by a firewall rule or a sandbox: the maintainer's decision, written on his return page.
- **The firewall as backstop.** An outbound block rule for `llama-server.exe` and each converter needs administrator
  rights, so axKit shows the exact command and the user runs it. Built for the llama.cpp server in batch C5
  (2026-12-01, SPEC.md CH-10.7; the maintainer's answer: offered, not required): Session, Block the server's traffic
  shows `New-NetFirewallRule -DisplayName "axKit: axChat's server" -Direction Outbound -Action Block -Program
  '<path>' -RemoteAddress 0.0.0.0-127.0.0.0,127.0.0.2-255.255.255.255,::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff`
  with Copy; axChat runs nothing, and whether the rule is there is not checked yet (it would need a program start
  or COM; the maintainer's item allows a check later). *Measured, by hand, 2026-12-01*: whether an outbound block
  rule for a program also blocks its loopback traffic (the router's connections to its model processes, its replies
  to axChat) could not be measured: the builder's account has no administrator rights (`IsInRole(Administrator)`
  false, medium integrity), and New-NetFirewallRule needs them. So the command leaves 127.0.0.1 and ::1 out of the
  block in either case (`-RemoteAddress` with every other address), which is right whatever Windows does with
  loopback traffic; a measurement by the maintainer, as administrator, can drop the ranges if Windows never applies
  the rule to the loopback. Without the rule, F7 and the guide say plainly what is not covered: a connection between
  two of the watchdog's checks, and code already running inside the server.
- **Disk encryption** (BitLocker or device encryption) is Windows': the user guide says what it protects and how to
  see that it is on.

## 7. The intake check and the review lists

- **Before any text reaches the index or a model**, each file is checked by axKit's own code, per format (sources
  file, section 11): OOXML parts and relationships (`vbaProject.bin`, external templates, OLE objects, DDE fields),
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
  outside his own review without the rules allowing it (sources file, section 10).

## 8. What axKit builds, in order

1. axChat on the llama.cpp server (`SPEC.md` stages 1 and 2; batch C1): the openai-chat protocol from recordings, the
   window, a reply heard and stopped, the rule-8 documents.
2. The launcher and model management (section 4), the data-flow file and its page and test (section 3). The launcher
   and model management built on 2026-11-30 (batch C2, `SPEC.md` CH-10); the data-flow file, the approved program
   and the watchdog's first checks for the server built the same day (batch C3, CH-10.6).
3. Collections: the readers, the index on SQLite with FTS5 and vectors, answers with sources (D6).
4. The intake check, the two lists in axTask, the custody record and the watchdog (sections 6 and 7).
5. The converters the user adds (pandoc first), each with its one place and its approved hash.
6. Kept conversations, the context's shortening, the other protocols (`SPEC.md` stages 4 and 5).

Each stage has its tests, its window checks, a second look, and its NVDA hearing owed; the stages after 1 each get a
specification section before they are built.

## 9. Open points

1. Whether b12810's router with `--offline` still downloads on `POST /models`: to try against a closed firewall
   before the launcher is built (and to report upstream as a public pull request if it does, since the project's
   private reporting is closed).
2. Memory on the 7 GB computer of a chat model and an embedding model under the router, and seconds per answer.
3. Whether `MpCmdRun -Scan -ScanType 3 -File` works without elevation, and from which Windows version the PDF text
   reader ships.
4. For the maintainer: the excerpt length and the retention period of findings and training records.
5. For the maintainer: the chat model and the embedding model for work (sizes and licences in the sources file).
