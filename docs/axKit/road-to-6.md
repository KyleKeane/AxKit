# The road to 6.0.0, and the standard after it

The plan from today to the release of 6.0.0, and how the bundle holds itself to its standard from then on. Written on
2026-12-01 at the maintainer's word: "there is no rush to release; we want to release a stable and major update with as
much iron clad security and privacy as we can achieve, with all the new tooling we have developed to hold the project
stable and secure", an audit of all the apps "hooked into the new security monitoring and analysis framework" so that
"we have a complete map of the entire app bundle that will be held to the highest standard by design and enforced in
the practices and data structures we are using", "an inventory of documentation and procedures to bring whatever we can
of the build system into the code, so that the work focuses on development and all quality assurance becomes a suite of
tests", and a path "coherently planned with sufficient detail to keep us on track", so that he "can rely on the
infrastructure to be self healing and self policing".

This file is the plan. Each stage says what it delivers, who does it (the assistant building now, or a specification
for the design sitting with Fable first), and when it is done. The priorities list holds an item for each stage; this
file holds the order and the reasons. A stage changes here before its work changes.

## 1. What already holds the bundle (the foundation)

Most of the machinery exists; the stages below extend it rather than start it.

- **Keys**: one table per window and `BundleKeys`; `KeyTests` (collisions, the F1 text); the key families as rules
  (`key-families.json`, `KeyFamiliesTests`); the generated `key-map.md` and `key-groups.md`.
- **Workflows**: every goal a window script reaches, recorded when it passes (`workflow-record.json`), the graph
  (`map.md`), the bound of four actions (`over-the-bounds.md`, G7), `tools/window-passes.ps1`.
- **Network and programs**: every outside call carries its comment, `outside-calls.md` is written from them, and
  `LocalFirstTests` holds who may reach the network.
- **Privacy**: `PrivacyTests` (no personal data in a file), `ReportPrivacy`, `UserSecret` (DPAPI), the never-read apps
  (`McpTools.NeverReadApps`, `PrivateWindowsTests`), and axChat's data rules and data-flow page with `DataFlowTests`
  (`docs/axChat/local-system.md`, `docs/axChat/data-flow.md`).
- **The windows**: `SecondWindowTests`, `ListTests`, `TextBoxTests`, `ComponentsTests`, `EventKindTests`, `NotesTests`.
- **The process**: `test.ps1` with its quick checks, `push-check.ps1` on every push, the commit hook's item line
  (rule 9), `session-start.ps1`, `release.ps1`'s refusals, `owed.md` for what only a hearing settles, `repairs.md` for
  what audits found.

## 2. The stages to 6.0.0

### Stage A: the work in flight (the assistant, now)

Each batch is built, tested by the assistant's own run, committed, pushed, and given a second look; a High or a Medium
from a look is fixed before the next batch; a chain ends when a look finds neither.

1. K3: every list's moves (Alt and Ctrl with the arrows and Page), axMedia's and axJSON's keys moved, the last word after
   a burst of arrows; with the last fix to axDown's list depth.
2. K4: axJSON's moves and jumps by the same rules.
3. C5: axChat's https to every server, this computer included, with certificates pinned; the firewall rule offered
   (the maintainer's answers of 2026-12-01).
4. axClaude on the stream alone (the maintainer, 2026-12-01: "abandon the screen mode in favor of fully investing in the
   stream mode"; deleted for 6.0.0; sign-in through Claude Code's own documented command): an inventory of the screen
   source first, then a batch that gives the stream what only the screen has (sign-in, the Microsoft Store copy, AI
   help's conversation), then a batch that removes the screen source, its parser, tests, recordings and verification.
   Widened the same day (his second answer): in 6.0.0 Claude Code becomes a source inside axChat, over its stream, and
   axClaude retires in the same release. The design is written in `docs/axChat` before any build (from the inventory,
   checked against `spin-out.md` section 8): each conversation bound to one source and named; nothing of one source's
   conversation reaching another; axChat never read by AI help or the AI tools, for every source; Claude Code's
   permissions, questions and tools with their AI cautions (rule 11).

Done when: each is committed with its look clean of High and Medium.

### Stage B: the release review's remaining batches (the assistant)

The batches planned in the review of 2026-11-27 that axChat's week moved back: B3b, B5a, B5b with B1b, questions as lists
(the maintainer's decision of 2026-11-27), the shortenings (S1 to S3), and line endings made one rule (last). Each with
its brief and second look. Done when: each is committed with its look clean.

### Stage C: one data map of the whole bundle (a specification for Fable first, then the assistant)

axChat's data-flow file becomes the model for every app. The specification (for the design sitting) settles:

- **Every app declares its data**: what it reads, writes (where), may reach, and never does, in one file per app or one
  file for the bundle, with a **class** for each kind of data: secret (keys, passwords, a conversation), personal (the
  user's documents and records), user content (templates, lists), settings, and nothing personal.
- **The class decides the rules**, held by tests rather than by care: a secret is encrypted for the account and never
  logged, never in Recent, a report, AI help or the AI tools; personal data never leaves the computer unless the user
  sends it; and so on. The never-read apps, `PrivacyTests`, `LocalFirstTests`, `ReportPrivacy` and the outside-calls
  page become views of this one model, not separate lists.
- **Tests hold the code to the map**, as `DataFlowTests` holds axChat: every outside call, file write, program start,
  pipe and announcement that can carry data is declared, in every app; a new one without its declaration fails.
- **One generated page**, `docs/axKit/data-map.md`: every app, every kind of data, where it goes, read as tables and
  paths in words.

Done when: the specification is written and read by the maintainer, every app has its declaration, the tests hold it,
and the page is generated.

### Stage D: a security and privacy audit of every app against the map (the assistant, after Stage C)

For each app, the review axChat had: its threat model written (what it trusts, what is the operating system's
boundary), a read-only look at its data paths against its declaration, the findings fixed, a second look until clean.
In order of what they touch: axPass, axClip, axChat's Claude Code connection (axClaude retires in 6.0.0, stage A item
4), axTerminal, axGIT (parked, but its trust is the most exposed),
axFile, axMCP and the AI tools, axHelp, then the rest. Done when: every app's chain ends clean.

### Stage E: documents and procedures into code (a specification for Fable first, then the assistant)

- **An inventory of every document** (`documents.md` already says where each thing is written): for each, whether a
  script writes it, a test holds it, or it is written by hand, and its owner. A test that every document is in the
  inventory.
- **An inventory of every procedure** (`commands.md` and the assistant's own process): session start, a batch, a commit,
  a push, a second look, a release, a recording, a live check, the NVDA pass, the window passes, an outside report. For
  each: what enforces it (a script, a hook, a test, a check) or that it is still done by hand; each step done by hand
  more than once gets its script or check (root rule 10).
- **The review process itself becomes part of the project**: the briefs, the ledger, the handoff and the batch log live
  today in `C:\Temp\axkit-tools`, outside any repository and lost with a cleaned folder. They move into the private
  management repository beside this one (`..\axkit-management`), with a tool that writes a brief's frame, appends the
  ledger and the batch log at each commit and look (`batch-log.jsonl`: start, end, builder minutes, findings), and
  summarizes them for estimates. The rules every agent follows (`brief-b5.md`, "How to work") become a document there,
  checked against the root notes.
- **The quality gates page**: every test and check, what it holds and since when, generated from the test classes
  themselves, so that "what guards this?" has one answer.
- **The checklists locked in**: `working-process.md` section 9 lists, stage by stage (every session, batch, commit,
  push, release and major release), what must be done and what enforces it today; Stage E gives every line marked by
  hand its lock (section 9.7 names the first six), or writes why it stays by hand. The specification for the design
  sitting with Fable starts from that section.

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
  foundations audit (each Windows API on its most stable form), axChat's collections, intake check and custody record
  (S1), axTerminal's reading of full-screen programs, and the parked axGIT items.

## 4. Where it stands

- 2026-12-01: written. Stage A running (K3). Stages C and E wait for their specifications with Fable.
- 2026-12-01: K3 committed (0ccce427). The checklists by stage written (`working-process.md` section 9); Stage E locks them.
