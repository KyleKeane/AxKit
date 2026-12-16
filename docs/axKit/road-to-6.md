# The road to 6.0.0, and the standard after it

The plan to the release of 6.0.0, and how the bundle holds itself to its standard from then on. Its aim is the
maintainer's (2026-12-01): no rush to release; a stable and major update with as much security and privacy as can be
achieved; every app audited and held to the highest standard by the practices and data structures in use; whatever
can be of the build system brought into the code, so that all quality assurance becomes a suite of tests; and a path
planned in enough detail to keep the work on track, so that the infrastructure heals and polices itself.

This file is the plan. Each stage says what it delivers, who does it (the assistant building now, or a specification
for the design sitting with Fable first), and when it is done. The priorities list holds an item for each stage; this
file holds the order and the reasons. A stage changes here before its work changes.

## 1. What already holds the bundle (the foundation)

Most of the machinery exists; the stages below extend it rather than start it.

- **Keys**: one table per window and `BundleKeys`; `KeyTests` (collisions, the F1 text); the key families as rules
  (`key-families.json`, `KeyFamiliesTests`); the generated `key-map.md` and `key-groups.md`.
- **Workflows**: every goal a window script reaches, recorded when it passes (`workflow-record.json`), the graph
  (`workflow-graph.json`, its map printed by `tools/map.ps1`), the bound of four actions (`goal-counts.json` and
  `tools/graph-check.ps1`, G7), `tools/window-passes.ps1`.
- **Network and programs**: every outside call carries its comment, `outside-calls.md` is written from them, and
  `LocalFirstTests` holds who may reach the network.
- **Privacy**: `PrivacyTests` (no personal data in a file), `ReportPrivacy`, `UserSecret` (DPAPI), the sensitive apps
  (`Dispatch.App.Holds`, `PrivateWindowsTests`, `SensitiveDoorTests`), and axChatLocal's data rules and data-flow page with `DataFlowTests`
  (`docs/axChatLocal/local-system.md`, `docs/axChatLocal/data-flow.md`).
- **The windows**: `SecondWindowTests`, `ListTests`, `TextBoxTests`, `ComponentsTests`, `EventKindTests`, `NotesTests`.
- **The process**: `test.ps1` with its quick checks, `push-check.ps1` on every push, the commit hook's item line
  (rule 9), `session-start.ps1`, `release.ps1`'s refusals, `tools/owed.ps1` for what only a hearing settles.

## 2. The stages to 6.0.0

### Stage A: the work in flight (the assistant, now)

Each batch is built, committed, pushed and given its second look by risk (`working-process.md` section 2, step 7);
every stage ends with the hearing checkpoint (`working-process.md` section 11).

Done: K3, every list's moves; K4, axJSON's moves and jumps by the same rules; C5, axChatLocal's https and the firewall
rule offered, pruned by decision 3 of the afternoon (section 4): plain http to this computer, and no pins or
certificate of its own; and Claude Code on its stream alone, the screen source deleted for 6.0.0 (the maintainer,
2026-12-01: "abandon the screen mode in favor of fully investing in the stream mode"; sign-in through Claude Code's
own documented command). Its widening, Claude Code as a source inside axChatLocal, is replaced by two apps (section
4, decision 2 of the afternoon).

### Stage B: the release review's remaining batches (the assistant)

The batches the release review planned that remain: B3b, B5a, B5b with B1b, questions as lists (the
maintainer's decision of 2026-11-27), the shortenings (S1 to S3), and line endings made one rule (last). Each with its
brief and second look, and each asked first whether it is still needed (Q7, section 4). Done when: each is committed
with its look clean.

### Stage C: one data map of the whole bundle (a specification for Fable first, then the assistant)

axChatLocal's data-flow file becomes the model for every app. Its small version (section 4, decision 4 of the
afternoon) is one table of each app's kind of data with one test, and the channels' closed list (decision 5 of the
third part). The specification (for the design sitting) settles:

- **Every app declares its data**: what it reads, writes (where), may reach, and never does, in one file per app or one
  file for the bundle, with a **class** for each kind of data: secret (keys, passwords, a conversation), personal (the
  user's documents and records), user content (templates, lists), settings, and nothing personal.
- **The class decides the rules**, held by tests rather than by care: a secret is encrypted for the account and never
  logged, never in Recent, a report, AI help or axKit Tools; personal data never leaves the computer unless the user
  sends it; and so on. The never-read apps, `PrivacyTests`, `LocalFirstTests`, `ReportPrivacy` and the outside-calls
  page become views of this one model, not separate lists.
- **Tests hold the code to the map**, as `DataFlowTests` holds axChatLocal: every outside call, file write, program start,
  pipe and announcement that can carry data is declared, in every app; a new one without its declaration fails.
- **One generated page**, `docs/axKit/data-map.md`: every app, every kind of data, where it goes, read as tables and
  paths in words.

Done when: the specification is written and read by the maintainer, every app has its declaration, the tests hold it,
and the page is generated.

### Stage D: a security and privacy audit of every app against the map (the assistant, after Stage C)

For each app, the review axChat had: its threat model written (what it trusts, what is the operating system's
boundary), a read-only look at its data paths against its declaration, the findings fixed, a second look until clean.
In order of what they touch: axPass, axClip, axChatCloud's Claude Code connection, axTerminal, axGIT
(parked, but its trust is the most exposed), axFile, axMCP and axKit Tools, axHelp, then the rest. Its small
version (section 4, decision 4 of the afternoon) is one page of threat model and one look each for the seven pieces
that hold secrets or run downloaded code, named there. Done when: every app's chain ends clean.

### Stage E: documents and procedures into code (a specification for Fable first, then the assistant)

Its small version (section 4, decision 4 of the afternoon) is two locks. The stage:

- **An inventory of every document** (`documents.md` already says where each thing is written): for each, whether a
  script writes it, a test holds it, or it is written by hand, and its owner. A test that every document is in the
  inventory.
- **An inventory of every procedure** (`commands.md` and the assistant's own process): session start, a batch, a commit,
  a push, a second look, a release, a recording, a live check, the NVDA pass, the window passes, an outside report. For
  each: what enforces it (a script, a hook, a test, a check) or that it is still done by hand; each step done by hand
  more than once gets its script or check (root rule 10).
- **The review process itself becomes part of the project**: the briefs, the ledger, the handoff and the batch log live
  in `C:\Temp\axkit-tools`, outside any repository and lost with a cleaned folder. They move into the private
  management repository beside this one (`..\axkit-management`), with a tool that writes a brief's frame, appends the
  ledger and the batch log at each commit and look (`batch-log.jsonl`: start, end, builder minutes, findings), and
  summarizes them for estimates. The rules every agent follows (`brief-b5.md`, "How to work") become a document there,
  checked against the root notes.
- **The quality gates page**: every test and check, what it holds and since when, generated from the test classes
  themselves, so that "what guards this?" has one answer.
- **The checklists locked in**: `working-process.md` section 9 lists, stage by stage (every session, batch, commit,
  push, release and major release), what must be done and what enforces it today; Stage E gives every line marked by
  hand its lock (the first six are listed next), or writes why it stays by hand. The specification for the design
  sitting with Fable starts from that section.
- **The first locks**, in the order of what has been missed before:
  1. `release.ps1` refuses a release without a full NVDA pass recorded on this build's commit (built:
     `tools/window-passes.ps1 -Nvda`, `working-process.md` section 9.5), and with an owed hearing not carried
     knowingly (not built).
  2. `release.ps1` refuses a major version without a consolidation record (`working-process.md` section 9.6) dated
     after the last major's release.
  3. The push check refuses a commit of a batch whose pushed predecessor has no second look recorded in the batch log,
     or a chain with an open High or Medium.
  4. `tools/session-start.ps1` refuses to call itself ok while an outside program is unverified.
  5. The batch log written by `tools/commit.ps1` and by a small look-recording tool, never by hand.
  6. A page of every lock, generated from the checks themselves (the quality-gates page), so that `working-process.md`
     section 9 is a view of that data and cannot drift from it.

Done when: both inventories are pages held by tests, every recurring manual step has its tool, every line of
`working-process.md` section 9 is enforced or says why not, and the review process runs from the management repository.

### Stage F: the release preparation (the assistant; the maintainer's word to publish)

`tools\window-passes.ps1 -Run` until every window's goals pass; the live checks with Claude Code (Haiku, a temp
folder) on the live-checks items; the full NVDA pass (`.\nvda-pass.ps1`, the maintainer's word of 2026-11-29: run it
when ready); the owed hearings settled or listed; `.\release.ps1 -Rehearse 6.0.0 -WithTests`; the return page's "What to
try first" and "Owed your ear" filled. Then 6.0.0 waits for the maintainer's word.

## 3. After 6.0.0: the standard enforced

From 6.0.0 on, new work cannot drift, because the checks refuse it rather than a reviewer catching it:

- Every major release runs the consolidation of `working-process.md` section 9.6 (the inventory, the audit of every
  app, the pruning of documents, working files and memories, the next road written), and `release.ps1` refuses a
  major version without its record.
- `push-check.ps1` refuses a change that adds an outside call, a write, a program start, a key, a window or a workflow
  without its declaration (the data map, the key tables, the workflow graph), and a new app made without
  `tools/new-app.ps1`'s declarations.
- Every batch keeps its second look and its stop rule; the batch log gives each estimate.
- The next projects, each specified first: the localization table (an id for every text, one axKit-wide language), the
  foundations audit (each Windows API on its most stable form), axChatLocal's collections, intake check and custody record
  (S1), axTerminal's reading of full-screen programs, and the parked axGIT items.

## 4. The audit of 2026-12-02 and what it changed

An audit of everything done and of the process followed, at the maintainer's word: "ensure that we are not bloated and
are still achieving a stable and reliable infrastructure". This section keeps what it decided, in three parts, and the
threat model.

The maintainer's decisions (2026-12-02):

- The plan stays: everything of stages A to F in 6.0.0 (stages C to E in their small versions, decision 4 of the
  afternoon; the move of Claude Code into axChat, part of it then, replaced by decision 2 of the afternoon).
- The second look goes by risk, with a cap (`working-process.md` section 2, step 7). The audit's finding behind it:
  an inflated severity and fix rounds that add features keep a chain going round after round.
- The hearing debt is paid now, then at the end of every stage (`working-process.md` section 11): no stage starts
  while the stage before it has a window pass or an NVDA pass owed.
- The Wi-Fi and Bluetooth app (`plan.md`, now part of axSettings) comes after 6.0.0.

The assistant's own changes with them: builders stop recording window passes (the coordinator records after the
commit, since a pass recorded before the commit does not count); the return page carries only decisions that change
what the maintainer hears or presses, his privacy or security, each stage's entries folded into one paragraph when the
stage ends; a brief names its risk class.

### The second part of the audit: what is over-built

At the maintainer's word (2026-12-02): "bloat is vulnerability so we need to keep things extremely essentialist ...
do not be shy about asserting any changes".

What the audit of the code and of the scaffolding weighed, as the reasons of the decisions below:

- **The threat model**: no program of the same account can defend against hostile code already running as the user;
  Windows does (the firewall, BitLocker, the account's boundary). Machinery that serves that threat (a suspended start
  from held and hashed files, a watchdog over what the firewall rule enforces, https with a certificate and a private
  key written to disk for a path that has no wire, this computer's loopback, keyed marks inside a file already
  encrypted whole) adds code against a threat axKit cannot defend against.
- **Work spent on code about to go**: a review or a hearing spent on code that is to be deleted is lost.
- **The notes and the scaffolding**: notes that break rule B-10, sources and test files named after review rounds,
  records and generated pages nobody reads, quick checks that exist only to hold a committed page to its source, item
  lines that name an umbrella or none, several homes for open work. A lock in a script the assistant can edit is a
  reminder, not a wall: the walls are GitHub's build, a release at the maintainer's word, and his ear.

Found by the audit, with no decision on it: axGIT's allow-list of 58 settings refuses a repository with its own
user.name or user.email, which is ordinary; the refusal is the rule of `docs/axGIT/SPEC.md` (axGIT is parked).

The assistant proposed five changes. The maintainer decided the first, the second and the fourth as decisions 1, 3
and 4 below, and the third by decision 2 (two apps, in place of one entry in axChat that opens the Claude Code
window). Proposed by the assistant beside these, and not in decisions 1 to 4 as written here:

- Of the second, beyond decision 3: kept conversations as one encrypted file each; no migrations of its own formats
  (the maintainer's decision of 2026-12-02, `docs/axChatLocal/SPEC.md` CH-5.3); the data-flow file folded into the
  outside-calls page (taken up by decision 5 of the third part).
- Of the third, **delete first, then hear**: the screen source goes as soon as the maintainer has used the stream
  (gate G0), before any hearing or audit is spent on it (Q4).
- The fifth, the assistant's own, done as it goes (Q5): **the scaffolding cut**, dated records and finished plans deleted, git being the
  archive; the repairs pages; pages nobody reads; tests that read scripts for wording; tools never used; the
  priorities list down to live work, with no umbrella items.

### The maintainer's decisions on the proposals (2026-12-02, afternoon)

1. **The threat model, in one sentence**: axKit does not defend against code already running as the user; it keeps
   secrets from other accounts, from the network and from its own logs, reports and AI tools; Windows holds the rest
   (the firewall, BitLocker, the account's boundary). Every review judges by it. The sentence stands in the bundle's
   SPEC, AX-11.13.
2. **Two apps, two pathways** (his own answer: two apps "so that we can keep the two separate pathways separated for
   security and privacy. then we can go intense on local model connectors and leave all the cloud connected access
   layers managed in a separate way"; the names he first gave became axChatLocal and axChatCloud the same day). It
   replaces CC-D3 (Claude Code inside axChat, axClaude retired). **axChatLocal** is axChat, renamed: it reaches this
   computer and the local network alone and refuses every other address. **axChatCloud** is axClaude, renamed once its
   screen source was deleted: Claude Code over its stream, and later remote servers and other cloud agents. Both sit
   on the one conversation window of the shared code, where the keys, the reading and the speech live once; neither
   references the other (rule 4).
3. **axChatLocal pruned before it ships**: the server started plainly in a job, with its exact options, clean
   environment and random key; no watchdog and no suspended start from held files; the firewall rule the control, its
   state said on F7; plain http to this computer, and no https machinery, pins or certificate of its own, since it
   reaches no address beyond the local network (a local-network server's transport is settled in its batch).
4. **Stages C, D and E in their small versions**, before 6.0.0: one table of each app's kind of data with one test;
   one page of threat model and one look each for the seven pieces that hold secrets or run downloaded code (axPass,
   axClip, axChatLocal, axTerminal, the AI tools, the report sender, the updater with the installer); two
   locks (no release without an NVDA pass on that commit; no ok at session start while an outside program is
   unverified).

Each batch is small, its risk class named, and a fix round adds nothing; the order is the one after the third part
(Q1 to Q7, below).

With decision 2, axChatLocal's SPEC section CH-11 is withdrawn: of it the sign-in by `claude auth`, the folder trust
and the Store copy's inline settings stay true for axChatCloud.

### The third part: decisions higher up that force edge-case code

The maintainer (2026-12-02, evening): "ensure that it did not make unnecessary bloat to manage edge cases
that could be better solved upstream with a better architecture decision at a higher level ... keep things simple so
we can easily diagram the data flow and communication channels to keep things highly transparent and locked down".
Also his: the two chat apps are named axChatLocal and axChatCloud ("the word chat is read first and then the
qualifier"), and axChatLocal keeps reaching this computer and his network.

The decisions at that level, each with who took it (the eighth came later the same evening):

1. **axKit does not seal its own files or prove itself to itself** (the maintainer: yes). The seals guard against a
   settings file changed by another program, which is code running as the user; they also refuse his own hand edit and
   a restored backup. `SettingsSeal`, its tests, the seal members of the settings classes and the two-way challenge of
   the AI tools' pipe go. Starting a program a settings file names still asks the first time, through the consent
   record. The pipe keeps its access list and its two switches. And, the same day: **pairing is dropped, the two
   switches are the permission** (the maintainer); the broker answers a pipe only when this user owns it, which keeps
   other accounts out with no secret; every call is logged by the window that answers it, with the program that asked;
   the program-file checks between axKit's own processes and the reports' written-by-the-form list go by the same
   reasoning. His one exception, 2026-12-13: the relay of Claude Code's questions writes only to a pipe the
   axChatCloud window's own process serves, checked by process id and creation time (`docs/axChatCloud/stream-mode.md` SM-7.3;
   retired with the relay on 2026-12-16, and AX-11.13 has no exception now).
2. **No window saves a whole settings object** (the assistant's; he notices nothing): every change is "lock, read
   the file fresh, change one member, write" (`RecentlyClosed.Remember` is the pattern), and a yes the user gave goes
   into the one consent file, in place of five trust stores. The view, the merge, the not-read guard, the first step
   and the members always the window's go: the code in which each review round found a High the round before had made.
3. **Nothing generated is committed** (the assistant's): the pages are written before the build and embedded from
   there; the records of window passes are made by the release, and the NVDA pass on the release's commit is one line.
   The quick checks that hold a committed page to its source and the stale-page refusals go with them. The reason: 39 percent of the commits from 2026-11-01 to 2026-12-02 touched a generated page or a record.
4. **What arrives by itself never takes the focus** (the maintainer: build it behind an option, to try both): a
   question a program asks is announced with its sound and waits; the message field stays under his hands; one key goes
   to the question, and then the keys answer at once, with no hold. If he keeps it, the holds, their labelled call
   sites, two allow-lists and their tests go.
5. **The channels are a closed list in code with four doors** (the assistant's; stage C in its small version): start a
   program, the network, a pipe, a window message; one test bans every other way; the page of about twenty entries
   (name, kind, who serves, who connects, what crosses, the guard, when it is open) is written from the list, in place
   of the outside-calls comments and axChatLocal's data-flow file.
6. **Claude Code's questions over its own stream** (after 6.0.0, after a recording proves it); the hooks' pipe goes
   with the screen source.
7. **The window checks stay a runner, scripts and stand-ins** (the assistant's): nothing new is built on the layers
   above them; the traces and the converter are gone (the maintainer, 2026-12-04: "All may go"); whether anyone uses the
   graph is decided after 6.0.0.

8. **The apps' primary category** (the maintainer, 2026-12-02, late: "first and foremost clear what the apps do and
   what they allow other programs to do"). The word for the access is **axKit Tools** (the maintainer: "we are really
   saying that axKit MCP can read or control, since we cannot say whether there are other ways someone could scrape the
   data"). It names axKit's own door, not who comes through it: each window's channel through which a program running
   as the user (an AI assistant through axKit's MCP server, or any other) reads what the window shows or runs its
   commands. The switches are "axKit Tools can read" and "axKit Tools can control"; what the menus call "AI tools"
   becomes "axKit Tools" everywhere. The explanation, said wherever a switch is: axKit Tools let programs running as
   you read or control this window through axKit; axKit cannot speak for other ways a program might watch your screen.
   The category is one field of the one list of apps (`Dispatch.Apps`), a closed list; the axKit menu's grouping in
   every window, the main axKit app's grouping, the documents and the tests are written from it. It is the table of
   the small stage C.

   Withdrawn by the revision below: the first version's four groups (private apps that no program can ever read,
   tools-enabled apps, private access layers and tools-enabled access layers) with their first assignment, the
   never-read list written from them, and a title that said nothing while neither switch was on.

   **Revised the same evening, and this is what is built** (the maintainer: "i found this a helpful exercise, but
   now i am thinking we do not need to have a special category of private apps since the whole point is to let users
   automate things as they wish, but with informed consent"). There is no private category. Every app has the door
   of axKit Tools, closed until the user opens it, and the title always says its state: "(axKit Tools: none)",
   "(axKit Tools: read)" or "(axKit Tools: read and control)". Two kinds of app differ only in how the door opens:
   - **Standard apps and access layers** (an access layer adds the managed interaction with the program it serves,
     which governs its own side): each app's settings hold its two switches, and the axKit menu's actions turn
     reading or control on, or off, for all of them at once.
   - **Sensitive apps** (axPass, axClip, axChatLocal, and any marked later; one field of the list of apps): never
     touched by "for all", and never opened by a settings file. The user turns axKit Tools on with a command in that
     window, after a caution that names what could be read (passwords, the clipboard's history, a private
     conversation) and that an AI assistant may send what it reads to its maker; it holds until that window closes,
     and is then off again. So no file a program wrote can open that door, and the consent is given each time.
   **The test for a sensitive app, kept as the principle** (the maintainer's yes, 2026-12-02): an app is sensitive
   when its window shows something a program could not simply read from the user's files: content unlocked by a secret
   he typed (axPass, over KeePass's encrypted database), or content that lives only in memory or is encrypted for the
   account (axClip's history, axChatLocal's conversation). Every other app's data is plain files by design, which
   Windows protects (the account, the disk's encryption), so its door is an ordinary switch: closing it would hide
   nothing a program could not read anyway. And the rule beneath it: axKit does not encrypt its own data; real secrets
   belong in a program built for them (KeePass), with axKit as the access layer; everything else stays plain. A new
   app is asked this one question at its birth. (Asked, for 7.0 or later: a password on a single file. It would be
   the first exception to this rule, so it is decided then, with what holds the password, and such a file's app
   becomes sensitive while the file is open. His second thought keeps the rule whole: an access layer over
   Cryptomator, perhaps named axEncrypt, beside axPass, with a vault as an optional encrypted folder for axKit's plain
   files; `plan.md`, AxCryptomator.)
   What stays of the apps' grouping in the menus and the main axKit app: apps and access layers, with the sensitive
   ones marked. What axKit's own logs, recent lists, reports and AI help may hold of a sensitive app does not change:
   nothing of its content, whatever the door's state. The never-read list and its special cases in the code go.

   **Workflows and the sensitive apps** (the maintainer, the same evening; built with axAutomate's launcher, 6.1): a
   workflow is agreed to by its content, at the moment it is saved in axAutomate, not when it runs ("we do not want
   to have someone make a workflow that triggers while they are away and have it get blocked"): when a workflow uses a
   sensitive app, the save names each such app and the access the workflow will have there, read or read and control,
   worked out from its steps, says that the app will be started with that access for the run alone, and holds a check
   box, unchecked at first, that acknowledges the warning and gives the consent; the save does not complete without it.
   The agreement is kept in the consent record against the saved content, so an approved workflow runs unattended with
   no question. A workflow whose content matches no agreement (changed outside axAutomate's save, or received from
   someone) does not run its sensitive part: it says so, and that opening and saving it in axAutomate approves it. A
   workflow so agreed is the one thing that may start a sensitive app's window with the door of axKit Tools open, for
   that run alone, the title saying so. No signing, no passphrase and no trusted folder: he weighed a signature with a
   choice of proof (nothing, a passphrase, Windows Hello) and chose the simpler rule. Until the launcher is built, no
   workflow opens a sensitive app's door.

Left as they are, by the audit's own word: one process per window; the single doors for sounds and the network; the
closed lists of apps, keys and events; the editors' move commands (over-built, but pure, finished and reviewed).

The order after them (a decision's number in this list is the third part's):

- Q1 axChatLocal: the look's fixes and the rename. Done.
- Q2 the seals removed (decision 1), then the settings change in two steps (decision 2), then the apps' category
  with the per-app permissions and the title's words (decision 8), built on the new settings change. Risk class:
  settings, trust and axKit Tools, the full second look. Done, the title's words and the menus' words with it (axKit
  Tools steps 2 and 3, under Prune first below).
- Q3 the stream stands alone in axChatCloud (sign-in by `claude auth`, the checks only the screen held, axHelp), the
  waiting question behind its option (decision 4), the conversation window's keys in one shared table.
- Q4 the screen source deleted once the maintainer says the stream serves him (his word, given on 2026-12-02: "Yes,
  delete it then", once Q3 is finished and its checks pass); axClaude renamed axChatCloud, with the old command and
  settings file still taken; the Store copy. Done.
- Q5 the scaffolding: nothing generated committed (decision 3), the dated records and unused tools deleted, the
  notes brought back under rule B-10; and the tests in three layers (the maintainer, 2026-12-02: "a set of tests for
  the various components that are run in one of the apps ... then each test run on an app should be focused on it's
  core capabilities"). The reason: without the layers a change in the shared window code makes every app's window
  pass owed again (`tools/window-passes.ps1`), though the six components of `components.json` are the same code in
  every window. The layers: **a component's checks**, one set for each component, run in one app that hosts it, and
  heard through NVDA there once (the field's first check is the caret that returns where it was after Tab); **an
  app's checks**, only what that app alone does; **an app's wiring check**, one short script per app that says the
  window opens, the focus lands and its main goal works, which is also where NVDA hears what matters in the app's own
  context. The audit comes first and changes nothing: every goal
  of every script, every section of the NVDA test plans and every unit test that repeats a window check is marked
  component (which one), app or wiring, with the time each script takes; then a proposal of what moves, what merges
  and what goes, with the minutes saved, for his word. The rule for the build after it: no check goes unless the
  commit names the component check that covers it; `components.json` names each component's checks and its host, and
  `ComponentsTests` fails on a component without any; a change in a component's file then owes that component's set
  and the wiring checks, not every app's pass. Nothing is added to the script language or the runner (decision 7).
- Q6 the channels' closed list and its page (decision 5); the one page of threat model and one look each for the
  pieces that hold secrets or run downloaded code; the two locks. And, in 6.1 (section 6), the security record (the
  maintainer, 2026-12-03: the decisions "with rationale" on hand, "clearly linked to code with comments or other mechanisms to
  ensure that in a future prune we do not accidentally reverse these", the data flows with tests, "highly monitored
  and any violations ... flagged for repair as high priority"): `security.json` and `flows.json` with their page, a
  `Security rule` comment at every place that holds a rule, tests both ways, each rule's tests proven to bite, and a
  log mark when a door stops a command that should not have reached it (its item; built after the lock-down of
  axKit Tools). Its last step: a review of every written principle and decision (the root `CLAUDE.md`,
  the specifications' security and privacy sections, this file's section 4, `SECURITY.md`, `PRIVACY.md`) against the
  code, each found tied to a check or a test, or named as held by words only.
  **axClip keeps no file** (the maintainer, 2026-12-03, asked how the kept history should be protected: "Remove the
  kept file"): the history lives only while axClip runs (built, `docs/axClip/SPEC.md` CP-D5); a file encrypted for
  the Windows account does not stop a program running as him, and axKit builds no encryption of its own. Opening
  axClip to axKit Tools asks, in a plain list, whether to clear the history first or keep its items.
- Q7 stage B's batches, each asked first whether it is still needed; then the hearing checkpoint and stage F.
- After 6.0.0: axSettings (the settings of Windows, Wi-Fi and Bluetooth first) and axKit, the bundle's main app
  (`plan.md`).

**Prune first (the maintainer, 2026-12-04).** Core functionality belongs in the NVDA and automation tests, so that
it is monitored and fixed, and the project is kept clean, since "one of the greatest things we can do for security is
to maintain a clean and well structured project with well defined boundaries" (his words, after a `/clear` over the
stream left the message field taking no typing, a fault in daily use that no check had found). He chose to prune first. So:

- The rounds not built then (axKit Tools steps 2 and 3, both built since; the automation guard; the security
  record, the list of agreements and the key hold, which are 6.1's, section 6) come after Q4: they are built once, on
  the code without the screen source. What is built of the lock-down stays.
- The order it set before them: the repair of `/clear` with the audit of every menu item and command over the
  stream; the core set (below); Q3; his test; Q4.
- **The core set** is Q5's wiring check brought forward and widened for an access layer: for each app the few goals
  that must work every day, by name, each with a window script; for axChatCloud against the real program too (start,
  a message and its reply, a question answered, each slash command the run takes and then a message again, the
  interrupt, a new session). `tools/upstream.ps1 -Verify` runs it on every new version of the program, and it passes
  before the maintainer is told of a point to test. Its item: "axKit: core functions watch".
- No new feature and no new app until 6.0.0: what is asked for meanwhile goes on the list with its release, and is
  built before 6.0.0 only when something he uses daily is broken or unsafe, or it deletes code.
- The way back from the screen source's deletion: release 5.10.0 keeps it.

### The threat model restated (the maintainer, 2026-12-03)

"With an AI running on device we need to assume that there is a potentially dangerous actor on the computer so we
should lock down anything they can do, especially with our axKit Tools; but we also must think about their access to
sensitive data and ensure that anything private is locally managed and only our app can unlock it ... we should hold
this together with a systematic assurance that we do not violate this accidentally as we continue to develop things."

It joins the sentence of 2026-12-02 (axKit does not defend against code already running as the user), which stays
true of what axKit can enforce. In three parts:

1. **What axKit itself hands an AI, axKit Tools**: closed by default, per app; a sensitive app only by the user's own
   command in its window; every command a tool can run is marked, and the dangerous ones are withheld or ask the
   user first. Tests on the command inventory hold it, and Stage D makes one pass over every command a tool can run.
2. **What an AI can reach around axKit** (the user's files, his keys) axKit cannot stop. So data is private only when
   it is locked by a secret he types: KeePass through axPass, and Cryptomator later (`plan.md`). Data encrypted for
   the Windows account alone (axChatLocal's kept conversations) can be read by any program
   running as him, an AI with a shell included: `PRIVACY.md` and `SECURITY.md` say exactly this, and whether such data
   moves under a typed secret is decided with the Cryptomator layer.
3. **The assurance**: the data map with a class for every piece of data and tests holding it (Stage C; its classes
   gain "sensitive" and "locked by a typed secret"), the audit of every app against it (Stage D), and the push check
   refusing an undeclared write, outside call or program start (Stage E). All three are in 6.0.0, in their small
   versions (his answer of 2026-12-07, section 6).

His decision the same night on the releases: **6.0.0 is the stable and secure baseline**, and gains from 6.1 the
security parts alone: a guard so that no workflow opens a sensitive app's door until workflows carry their consent,
the pass over every command a tool can run, and the plain statement about data encrypted for the account. The
features, the signing of the program file and the localization stay in 6.1.

## 5. Target dates (the maintainer, 2026-12-02)

A release is planned by its number and, where the world sets one, by a date: "in our release plan can we also add target
deadlines so that we can not only manage releases by number, but also tie some features into target dates. This should
help us prioritize." The system is to stay simple and light, and becomes a core feature of axTask for anyone who
manages items:

- A date is the item's Due field, beside its Priority and its Release. An item without a date has none.
- The dated open items are read soonest first at every session's start, and in axTask as a list by date.
- When a date nears or has passed, the item asks one question: does its priority rise, or does the date move back.
  The answer is written on the item. Nothing rises or moves by itself.
- A date holds whatever the release number is: when a release slips, a dated item ships in whichever release is ready
  by its date.
- A date is the last day, not the plan (the maintainer, 2026-12-03: "push localization after the other core
  infrastructure such as the main app ... yes it needs to happen by then, but we have a long time between then and
  now"). After 6.0.0 the order is the core infrastructure first (the main axKit app with its list of which apps start
  automatically, the background apps started on demand) as 6.1, then the localization as 6.2 ("so localization can
  be 6.2 for example"), which still ends before its date.

The tool is built in parts, the item "Target dates". A date is written on an item with
`tools\item.ps1 set -Name <words of the title> -Field Due -Value 2027-01-31`, the one way of setting a value of an
item by its field's name, checked as axTask checks it (`docs/axTask/forms-framework.md` AF-15). `tools\item.ps1 list
-Field Due` reads the dated open items, the earliest first, each with its date, the days left or past, its Release and
its Priority; `tools/session-start.ps1` says them in one line, "target dates: <title> 2027-01-31 (59 days); ...", not
ok while one is past its date ("decide: raise its priority or move its date (tools\item.ps1 set)"). In axTask
(`docs/axTask/SPEC.md` TK-4.12) a list says as it opens how many of its items are due, today or before; Actions,
Review due items (Ctrl+D) asks of each whether its priority rises, its date moves or it is left; Sort by, Due date
puts the list in the order of its dates. The time estimates and the timeline (the maintainer, 2026-12-03: "start
adding time estimates to the items in the queue so we can have a sense of when things might push any deadlines past
due"; `docs/axTask/SPEC.md` TK-4.13): an item's Estimate is its hours of work, written by a person, never guessed;
the list's details hold its hours of work a day and its days worked. The open items are laid end to end from today in
the order of work (Priority, then the list's order), and an item expected after its date is late on the timeline.
`tools\item.ps1 timeline` prints the order of work with each item's expected day ("due 2027-01-31, expected
2027-01-14: 17 days to spare"), `list -Field Due` adds the expected day to each dated item, and the session's line
names every item late on the timeline, not ok then: "decide: raise its priority, move its date, or cut what stands
before it (tools\item.ps1 timeline)". In axTask, F8 on an item says where it stands, Sort by, Order of work puts the
list in that order, a late item's line says so, and the review asks about it. The same system ships ready made for
anyone (the maintainer, 2026-12-03: "i will want this time management system included as an axkit template as well";
`docs/axTask/SPEC.md` TK-4.1b): the template Responsibilities with dates, chosen on the Template line of a list's
details or in New list from a template (Ctrl+Shift+T): Priority, Due, Estimate and Waiting on, the actions Priority
high, Priority normal and Move its date, and days worked Monday to Friday.

Dated items (each date is its item's Due, written with the set command above; the table follows the items, as
`tools\item.ps1 list -Field Due` reads them):

| Date | What | Why |
|---|---|---|
| 2027-01-31 | Localization: axKit in Spanish, German and Hindi, each heard with NVDA in that language | An international conference the maintainer attends |

Withdrawn on 2026-12-15: the maintainer dropped this date and placed localization after the refactor onto one
framework (`road-to-6.1.md` section 1). No item carries a date now; what follows is the record of how it stood.

What the first date means for the order above: the texts are translated after Q4, so that nothing is translated and
then deleted with the screen mode or renamed with axClaude; gathering each app's texts into one place per app can
start before, app by app; and the stages after Q4 are weighed against the date, each asked whether it must come
before the localization or can follow it.

## 6. Where it stands

- Stage A is done (section 2).
- Q1, Q2 and Q4 are done. Of Q3, the
  stream stands alone in axChatCloud, with sign-in by `claude auth`, the checks only the screen held, and axHelp's
  conversation on the stream. Not built of Q3: the waiting question behind its option (decision 4 of the third
  part), since a question still takes the focus (`docs/axChatCloud/SPEC.md`, D33); and the conversation window's
  keys in one shared table: the console windows share `ConsoleKeys`, and axChatLocal's table repeats axChatCloud's
  keys by its rule CH-8.2.
- Q5 is under way: generated pages that nobody reads have left the repository, the record of the audits' findings is
  deleted, the window scripts are pruned app by app to what is their own with the shared components' checks in
  their hosts, the documents are shortened to what is true now, and the comments of the code, the tests and the
  tools say what is, without their history. The audit of the tests in three layers is done;
  what of it waits on the maintainer is on its item, "Tests in three layers".
- Next after Q5, in this order: the rounds of "Prune first" that come after Q4 and stay in 6.0.0 (axKit Tools steps
  2 and 3, built: every window's title says its door's state, and every menu, notice and guide says axKit Tools;
  then the automation guard, built), each read against the pruned code before it is built; the rest of
  Q6 in its small version, built: axClip keeping no file, the one table of each app's kind of data
  (`Dispatch.App.Data`, on the apps page, held by `PrivateWindowsTests`), the eight looks with their repairs (the
  last three rounds: nothing of a sensitive app in a record, three doors of axKit Tools closed, a tool asking before
  what Ctrl+Z cannot bring back), both locks, the second as `tools/window-passes.ps1 -Nvda` in `release.ps1`, and
  the threat model page, `threat-model.md`; the channels' closed list and its page stay for 6.1 with the whole data
  map; what is left of Q3, by the Release its items carry; Q7, done as a triage: every finding of the stage B
  batches was read against the code, two are items for 6.0.0 (a delete in axFile of an entry too large for the
  Recycle Bin, and a save on a full disk), and the rest waits for 6.1 on the review's item; the hearing checkpoint;
  stage F.
- Before the release's lock, the hands-on round (the maintainer, 2026-12-05: "there are so many issues with the apps
  and interactions that are coming up with basic testing"): every item from his own use of the two chat apps that
  has Release 6.0.0 on the priorities list, each repaired with a check that would have caught it.
- The security stages (the maintainer, 2026-12-07, asked how much of them 6.0.0 must hold: "it can push the larger
  security work to later release so that it can continue working and try to get to a stable release for 6.0"):
  6.0.0 holds stages C, D and E in their small versions (decision 4 of the afternoon of 2026-12-02) with the three
  security parts he named on 2026-12-03 (the guard on workflows, the pass over every command a tool can run, the
  plain statement about data encrypted for the account). The security record is 6.1's, and so are the stages in
  full, which wait for their specifications with Fable. The list of agreements and the key hold of a notice the
  user opened himself are 6.1's as well (his sorting of 2026-12-05; each item's Release on the priorities list
  says where a round belongs).
- The checklists by stage are written (`working-process.md` section 9); Stage E locks them.
- What is owed a hearing: `tools\owed.ps1`.
