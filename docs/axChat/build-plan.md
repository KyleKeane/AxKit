# axChat: the build plan

The order in which axChat is built, each batch with what it delivers and when it is done, so that the work follows
the specification (`SPEC.md`) and the design record (`local-system.md`) and never wanders. Written on 2026-11-30, when
the maintainer asked for axChat on his local model at work, "with care and intentionality", following the existing
frameworks. Each batch is one builder's work in the shared checkout, then the coordinating session's own test run, a
commit, and a read-only second look; a High or a Medium from that look is fixed before the next batch starts.

## What every batch keeps

- The window is `ConversationForm` (docs/axKit/framework.md); no window of axChat's own; keys from axChat's key table;
  every list an `AxKitList`; every announcement through the form's `Announce` (root rules 1, 2, 5).
- Everything that does not need a window is in `AxChat.Core`, pure and unit tested from recordings (root rule 12:
  one place per outside program: the protocol for the server's HTTP, the launcher for `llama-server.exe`).
- The data rules D1 to D6 of `local-system.md` section 2, and root rules 8 (network) and 11 (what an AI wrote).
- Window checks are scripts under `tests/scripts/axChat`, run hidden against a replay stand-in that serves recorded
  bytes on 127.0.0.1; no script reaches a real server or the network.
- The NVDA hearings each batch owes go into `docs/axKit/nvda-test-record.md`; the full NVDA pass comes with the 6.0.0
  preparation.

## The batches

| Batch | Delivers | Done when |
| --- | --- | --- |
| C1 | The app (`AxKit.exe chat`, adding-an-app.md); `AxChat.Core` with the openai-chat protocol, `StreamLines`, `ChatEvent`, `Conversation`, `AddressRule`; recordings from llama-server b12810; the window: the connection form, Go, the model list, a reply streamed and spoken, stopped, errors in the server's words; the `ai:` label and the caution; the rule-8 documents (SPEC stages 1 and 2) | a reply from the local server is heard and stopped in the window, every piece tested from recordings, the scripts pass, the documents say the new network contact |
| C2 | The llama.cpp launcher (`local-system.md` section 4: the safe options, the DPAPI key file, the clean environment, the option check against `--help`); model management through the router (Session, Models: list, load, unload; the INI preset written by axKit); kept connections (CH-2.4) and choosing the model (CH-2.5) | axChat starts and stops the user's server itself with only the options of section 4, lists and loads his models, and keeps his connections |
| C3 | The data-flow file (`docs/axChat/data-flow.json`), its generated page and the test that holds the code to it (`local-system.md` section 3); the watchdog's first checks for the server: listening on 127.0.0.1 alone, no connection but loopback, the executable's approved hash (section 6) | the page is generated and tested, and the watchdog stops the server and says why when a check fails (tested with a stand-in) |
| C4 | Kept conversations, off until turned on (CH-5, D4), encrypted (D1); the context's shortening | a conversation turned on is kept encrypted and reopened |
| S1 | Specification sections, not code: collections (the readers, the index on Windows' SQLite with FTS5 and vectors, answers with sources), the intake check and the two review lists in axTask, the custody record (`local-system.md` sections 6 to 8) | written for the maintainer's review; built only after he has read them |

The batches after S1 (collections, the intake check, the custody record, the converters he adds, the Anthropic and
Ollama protocols) wait for his review of S1, and the parts the design sitting with Fable is to weigh (`spin-out.md`:
Claude Code's stream as a source of axChat) wait for that sitting.

## Where it stands

- 2026-11-30: the design record and this plan written; C1 briefed (`C:\Temp\axkit-tools\brief-axchat1.md` on the
  development computer); nothing built.
- 2026-11-30: C1 built in the shared checkout, not yet committed: `AxKit.exe chat`, `AxChat.Core` with its tests
  from the recordings of llama-server b12810 (`tests/fixtures/chat`, recorded with `tools/ChatRecord`), the window,
  the runner's stand-in of a chat server and the scripts `tests/scripts/axChat` 01 to 04 (passed on the hidden
  desktop), the rule-8 documents. Owed: its NVDA hearing (`docs/axKit/nvda-test-record.md`) and the second look.
- 2026-11-30: C1 committed (3369a5e2); its second look found one High (H1: the replies reached the window's recent
  actions, and so a report's fuller form and AI help's context) and three Mediums (M1 a malformed chunk left a reply
  without its end, M2 another address received the conversation unasked, M3 a finish followed by a dropped
  connection was a failure), with Lows. Batch C1b (`C:\Temp\axkit-tools\brief-axchat1b.md`) fixed them, not yet
  committed: axChat is a row of `McpTools.NeverReadApps` (no announcement recorded, no pipe, no AI help, the report
  says so), `PrivateWindowsTests` for the class, `SecondLookTests` for the rest, scripts 02 and 04 extended. L7 (a
  `.local` name and an internal https name) is the maintainer's to decide. C2 may start once C1b is committed.
- 2026-11-30: C1b committed (cdb268fe). C2 built in the shared checkout, not yet committed (`C:\Temp\axkit-tools\brief-axchat2.md`):
  the launcher (`LlamaServer`, `ServerProcess`: exactly the options of `local-system.md` section 4, the option check
  against `--help`, the clean environment, the DPAPI key in a file removed once the server answers, the child in a
  job), model management through the router (`RouterModels`, `RouterRun`, Session, Models; never `POST` or `DELETE
  /models`, `RouterTests`), the preset written by axKit (`ModelPreset`), the kept connections and Choose the model
  (`Connections`, `AxKit.exe chat <name>`), SPEC.md CH-10; the router's recordings `tests/fixtures/chat/llama-router`;
  the stand-in of llama-server `tools/LlamaStandIn` and the chat stand-in's router; scripts 05 to 08. Owed: its NVDA
  hearing and the second look. Open point 9.1 (a download on `POST /models` with `--offline`) was not tried: axKit
  never calls it.
- 2026-11-30: C2 committed (bfa429eb); its second look found three Highs (H1 a library in the model folder loaded into
  the server, its working folder; H2 the model processes took any local caller without the key; H3 the key's file
  left on a close during a start) and three Mediums (M1 the environment by a deny-list, M2 a start that starts a
  program unasked, M3 the port's owner unchecked), with Lows. C3 built in the shared checkout, not yet committed
  (`C:\Temp\axkit-tools\brief-axchat3.md`), with those findings folded in: the data-flow file `data-flow.json`, its
  page `data-flow.md` (`tools/data-flow.ps1`, in `tools/pages.ps1`) and `DataFlowTests`; the approved program
  (`ProgramApproval`) and the watchdog (`SocketTable`, `ServerWatch`, `Watchdog`, `ChildJob.ProcessIds`), Session,
  Safety on F7 (SPEC.md CH-10.6); the key new at each start in `LLAMA_API_KEY` and no key file, the environment by an
  allow-list, the program's own working folder, a job required, `--models-max` 1 to 16, the question at a plain start
  and axChat among `McpTools.StartsAProgram`; script 09 and script 05 extended. Owed: its NVDA hearing and the second
  look.
- 2026-11-30: C3 committed (f4f3ed40); its second look found Highs (H1 a junction turned after the hash started
  another program; H2 the approved file free to be renamed and replaced once the server ran; H5 a process of the job
  that refused to be asked was passed over as ended), Mediums (M2, M3 words that claimed more than the watchdog checks;
  M4 an empty process list taken as an end) and Lows. The frame: a watchdog from outside never sees everything (a
  connection between checks, a name looked up through Windows, a process started outside the job); the operating
  system's firewall rule or sandbox is the maintainer's decision. C3b built in the shared checkout, not yet committed
  (`C:\Temp\axkit-tools\brief-axchat3b.md`): the server started suspended from the held file's final path and checked
  by its file identity before it runs and before it is in its job (`ProgramFile`, `ServerProcess.StartApproved`); the
  file held for the server's life and the job's programs compared by file identity; whatever the watchdog cannot read
  a violation (`ChildJob.ProcessIds` null, `CheckList`, `CheckPrograms` with one check's grace, `Guarded`); a stop at
  the start said as the start's; every word saying exactly what is checked, held by `WatchdogTests` over every text
  of axChat's; the help without the key in a job of its own; `APPDATA` and `LOCALAPPDATA` out (`USERPROFILE` stays:
  b12810's router needs it, tried by hand); `DataFlowTests` with the forms the look listed; the log of events in
  `data-flow.json`. Owed: its NVDA hearing and the second look.
- 2026-11-30: C3b committed with C3's second look folded in (1e785d95). C4 built in the shared checkout, not yet
  committed (`C:\Temp\axkit-tools\brief-axchat4.md`): kept conversations, off until turned on (Options, Keep
  conversations; `KeptConversations`), each one file in `Documents\axKit\axChat\conversations` encrypted for the
  Windows account and named by its date, time and a number, never by a word of it (the decision against CH-5.3's
  first wording, in the spec); Session, Open a conversation (Enter opens, Delete removes after a question on Keep
  it); Options, Keep conversations for (a month at first), the older files removed at the start, said once; the
  context's shortening at the user's word (`OpenAiChat.Overflow`, `ContextShortening`, the exchanges marked not sent);
  the connection's system prompt (CH-5.1); the data-flow file's new place; scripts 10 and 11, 07 extended; the chat
  stand-in's replies in turn (`+`). Owed: its NVDA hearing and the second look.
- 2026-11-30: C4 committed (36991f83). C3c built in the shared checkout, not yet committed
  (`C:\Temp\axkit-tools\brief-axchat3c.md`), the third look at C3 (commit 1e785d95): the approval covers the server's
  code, the program and every library in its folder by name and SHA-256, one fingerprint, the files listed in the
  question, each held from the hash to the server's end (`HeldProgram`, H-d); a process compared by the native name
  Windows recorded at its creation, a stream or a link elsewhere another program (H-a, H-b); a process Windows will not
  name a violation at once, an ended one passed over (H-c); the server and its help created suspended in their job
  (`PROC_THREAD_ATTRIBUTE_JOB_LIST`) from the held program's native path under `\\.\GLOBALROOT` (M-a, M-b), the help's
  output through a pipe it alone inherits; each refusal in words true of it; the threat model in local-system.md
  section 6, the user guide, SECURITY.md and F7's words. The real llama-server b12810 ran once by hand through it.
  Owed: its NVDA hearing.
- 2026-11-30: C3c committed (1214d13b). C4b built in the shared checkout, not yet committed
  (`C:\Temp\axkit-tools\brief-axchat4b.md`), the second look at C4 (36991f83) with the last look at C3c folded in: the
  server a conversation was held with kept as a keyed mark (`HeldServer`) and CH-2.4a's question before an opened
  conversation reaches another server (H1); the system prompt encrypted in the settings (H2); one window per kept
  file (`KeptHold`), a name taken in one step (`WriteNew`), a file gone never made again (`Rewrite`), removals after
  the writes (M1); no host in a kept file (M2); the shortening offered only when it can fit (M3); `UserSecret` with a
  purpose, the retention's leftover temporary files, ASCII digits, the too-long forms alone (the Lows); and from C3c's
  last look: the server's `PATH` Windows' own folders alone, the loader's System32 mitigation, a folder that cannot
  be read in words of its own, a missing library without Windows' window, a library of another processor refused.
  Owed: its NVDA hearing.
- 2026-11-30: C4b committed (b8e9c3ba). C4c built in the shared checkout, not yet committed
  (`C:\Temp\axkit-tools\brief-axchat4c.md`), the second look at C4b: no opening while a reply comes and no message
  while an opening is read, a reply added only to the conversation it was asked in (`Conversation.Identity`, M-a);
  every exchange offered, with "little room to reply", when only that fits the whole context (`LittleRoom`, M-b); the
  close waits two seconds at most for the last keep (`KeepingSteps`, M-c); and the Lows: the shortening's resend asks
  CH-2.4a's question, no plain system prompt of C4 read or kept in a `.bad` copy, old blobs written again with their
  purpose, the marks' key replaced only when DPAPI refused it, an opened file keeps its own names until held again, the
  question's and the guide's words. Owed: its NVDA hearing.
- 2026-11-30: C4c committed (9c4700b6). C4d built in the shared checkout, not yet committed
  (`C:\Temp\axkit-tools\brief-axchat4d.md`), the second look at C4c: no connection taken and nothing asked while a
  reply is coming (`Connect` and `Offer`, M1; script 03 with the stand-in's `late-` model list); "nothing fits" at the
  whole context (L1); an old file written again on opening keeps its last-write time (L2); the shortening's refused
  Send it puts the message back and its question names what is sent (L3); `Replying` everywhere (L4); Ctrl+N refused
  while an opening is read (L5); the spec's words (L6). Owed: its NVDA hearing.
