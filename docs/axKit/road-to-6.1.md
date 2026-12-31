# The road to 6.1

**A record, and no longer the order of the work.** The order of the work is `plan.md`, "The seven steps" (the maintainer,
2026-12-31). This page is kept for its stages and points, which code, scripts and other pages cite, and for the
decisions in it. It was written on 2026-12-15 from the maintainer's decisions of that day and from a reading of every
open item against the code as it stood at commit 1b4af58e. What is still open of it is on the priorities list (root
`CLAUDE.md` rule 9). A figure marked "read" was read from the code and not yet measured. No release 6.1 is made at
this page's end: a release is made at the maintainer's word alone.

## 1. The frame (the maintainer, 2026-12-15)

- **Development speed is absolutely the first priority.** His words: "even tiny edits take hours". Nothing else of 6.1
  starts before the first cuts of stage 1 are in.
- **6.x closes faults and makes the existing system stable. New features are weighed for 7.0.** The events sent
  as JSON to a program on this computer are after 6, while the bus, the router, axKit's own handler and the sorting stay
  in 6 (`docs/axKit/events.md`, section 9, points 17 and 30; `plan.md`, step 4).
- **Right after 6.0.0**: "a testing and development inventory and prune for speed unless things are absolutely
  essential for security or privacy or performance".
- **The release after 6.1 is for stability**: the remaining faults. He agreed to it; its number is set when the
  releases after 6.1 are sequenced with him.
- **For 7.0 or later, as three bundles he named**: the unified settings of
  every event (its earcon and its spoken string) in axSettings, whose first form is in 6 (`plan.md`, step 6), and with them the events file and the events sent as JSON; the
  window and component framework unified and every existing app refactored onto it, before any new app; the key
  curriculum with a prune of the workflows in the tests and axWorkflow's workflow work. axKit speaking for itself,
  without NVDA, is not a major priority and comes last of the work on events.
- **axHelp becomes a local assistant** (his decisions of 2026-12-19; `plan.md`, step 7): on this computer alone, in
  place of Claude, a self-contained engine with no neural network, a model being axAI's alone. Its plan is
  `local-help.md`; it is a feature he has named for a 6.x release himself, and nothing of it is built before he
  has gone through the plan's other decisions.
- **Localization comes after the refactor, and its date of 2027-01-31 is dropped.** His words: "going for
  localization too soon will just make things cumbersome", and he would rather have axKit "more functional and
  stable in english first". It is done in two parts. In the refactor every word axKit says or shows moves into
  tables, in English alone. Translation follows as one file for each language: a first draft by an AI, read by a
  speaker of the language; a missing line falls back to English; the tests and the window scripts run in English
  alone, so that English development never waits on a translation.
- **6 is the Phoenix** (his yes of 2026-12-19): each major release is a mythical creature, and "we should arise as the core
  axkit at the end of this"; new apps and localization wait for 7. The releases within 6, and then its five phases, are
  dropped: `plan.md`, "The seven steps".

## 2. The order of the work

### Stage 1: speed

What a change cost on 2026-12-15, when this plan was written (measured on the development computer, 7 GB): the
tests of the shared code 9 to 13 minutes,
every test project about 20, the push check about 25, the window checks of nineteen apps about 2 hours, the pass with
NVDA about 4.

What the reading found:

- For one change to shared code the whole test suite runs three times before it is on GitHub: `test.ps1`, the push
  check on a fresh copy with a cold build, and GitHub's build. A release runs it five times. The quick checks of the
  pages run three times as well.
- `tools/window-passes.ps1` counts any commit to shared code as a change to every app's window, and 138 of 304
  commits since 2026-12-01 touch shared code. So nearly every release owes the full window checks and the full pass
  with NVDA.
- `tests/AxKit.Tests` references all forty projects of `src`, so its build is the whole bundle. Its slowest classes
  start real processes (read): `GuardTests` about 240 starts of Windows PowerShell, the process and pipe tests with
  real waits, and two collections that run one test at a time. About fifty classes each read the whole source tree
  again, with no shared cache.
- The assistant's own guard hook starts Windows PowerShell on every tool call, and timed out under load.

The work, in this order:

1. **Measure.** One run of the whole suite with the trx logger, which gives each test's time; `test.ps1` prints none
   today. The twenty slowest classes and the build's share go onto the item. An hour.
2. **The inventory and prune.** One row for every test class, every check that reads the sources, every generated
   page, every hook, the window scripts of each app, the scripts with NVDA and the tools. For each row: its time, the
   faults it has caught (the commits where its assertions changed with a fix, the pushes it refused), whether it
   guards security, privacy or performance, and whether another row holds the same thing. The rule: keep what guards
   security or privacy, what caught a fault in three months, and what costs under a second; move to a slow set what
   starts a process, waits on a clock or walks the whole tree; merge two rows that hold the same thing; prune the
   rest, one commit for each kind, with the reason in its message.
3. **One test run for one commit.** `test.ps1` writes a stamp of the commit it tested and the projects that passed;
   the push check skips what the stamp covers and runs the rest in one run. GitHub's build stays the full,
   independent check.
4. **A fast set and a slow set.** The slow set runs at the push and on GitHub alone.
5. **Window checks by what changed.** A change to shared code owes the scripts of the host apps that
   `components.json` names for the changed component. The checks of all eighteen apps and the pass with NVDA run once
   for a release.
6. The two statements found false are corrected: the push check's header ("a minute or two") and
   `working-process.md` 9.4.

Done when a change to shared code that concerns one app goes from the edit to GitHub in under thirty minutes, measured
the same way before and after, with nothing dropped silently.

Judged inside the inventory, each done there or closed as pruned: the two key-hold tests that fail now and then (the
measuring runs show whether they still do), a log of each run's minutes, the inventory of procedures left from Stage E
of the road to 6.0.0 (in git's history), the host checks and script repairs left after the prune of the window scripts (step 5 needs them),
the goal title renames. The reflection on resources owed to the maintainer is the inventory's report.

### Stage 2: security and privacy as data

No window changes in this stage, so no window checks are owed for it.

1. **The closed list of the commands a tool runs unasked** (`docs/axKit/mcp.md` MC-7.0). The threat model says the
   list does not exist yet. The inventory of the built windows does (`window-commands.json`), and so does the pattern
   for the check (`command-exceptions.json`, `CommandMeaningsTests`). The work: a file with one entry for each
   command that reads or changes without asking, with its reason, and a check that fails on a command nobody judged
   and on an entry whose command is gone. Done when a command changed from "asks first" to "changes" fails the check
   with no other edit. Two or three rounds.
2. **The map of every place axKit writes.** Network requests, program starts and pipes are a generated page already
   (`outside-calls.md`), and every write call is found by a test, which asks only whether a door guards it. Missing:
   a list for the whole bundle of the places written (settings, logs, reports, the user's documents, recordings,
   caches), each with its class and its protection, a comment at every write that names its place, and the page
   `data-map.md`. axChatLocal has all of this for itself and is the model. Done when a new write without its place
   fails a test. Three or four rounds. Built on 2026-12-16: `data-map.json` with its page, a `Data written` comment
   at every write of `src`, and `DataMapTests`, which shares `WriteSites` with the door's test.
3. **The security record, its first part.** One file of the rules built today, each with its reason, its cost to the
   user, whether it may be turned back and what holds it; a comment at each place that holds a rule; a test both
   ways; a log line when a door stops a mis-marked command. New ids with their own prefix: 37 comments in the sources
   still name audits that were deleted, and are replaced in the same work. Done when deleting a guarded line fails a
   test that says the rule's reason. Four rounds, and two for a proof that the five highest rules bite. After 1 and
   2. The proofs for every rule go to the stability release. Built on 2026-12-17, the first round: `security.json`
   with the 83 rules of that day (SR-1 on) under the rules of `rules.json`, a `// Security rule SR-n:` comment at
   each place in `src`
   that holds one, `tools/security.ps1` with its page `security.md`, and `SecurityRecordTests`, which holds the file
   and the comments both ways, says a removed comment's rule and reason, and fails on an id of the deleted audits,
   every one of which was replaced. The second round, the same day, after a second reading: each sentence brought to
   what the code does, rules split and added and the ids numbered afresh once (102 rules), holders that fail and no
   other (six rules held by nothing yet, named in the test), a comment at every place that decides, the member
   `places` held by the test, and the old ids taken out of the documents too. The log line and the proofs are the
   next rounds.
3a. **The flows of every app as a diagram and as checks** (in 6.1 by his word of 2026-12-16: "extend the data and
   network diagrams and analysis and checks to all apps during this release"). What axChatLocal has for itself
   (`docs/axChatLocal/data-flow.md`, written from data and held by `DataFlowTests`: components, places, destinations,
   paths) is made for every app from the data map of point 2 and the outside calls: one generated page for each app
   and one for the bundle, and a test that fails on a write, a network request, a program start or a pipe that no
   flow declares. A tool for the assistant as much as a page: a fault of privacy or security is looked for in the
   flows first. After 2, since it is written from the map. Built on 2026-12-16: `data-flows.json` (each target of
   the outside calls with its apps and when), `tools/data-flows.ps1` with the bundle's page `data-flows.md` and a
   `data-flow.md` for each app, and `DataFlowsTests`, which holds every write and outside call in an app's own folders
   to a place or a target that lists the app, and every app listed to a write or a call in its folders or the shared ones.
4. **axClipboard's history.** Memory only is built and was his own decision of 2026-12-03 (`docs/axClipboard/SPEC.md` CP-D5).
   Encrypting it in memory would not keep it from a program running as him; only a secret he types would, and that
   is a new feature. The work for 6.1: one honest sentence in the threat model.
5. **Recordings of the stream.** One sentence in three documents, and the item closes.

### Stage 3: the faults of daily use

1. **axPass: two entries of one name.** The cause is found: rows are keyed by their path, and a second entry of the
   same path becomes no row. The password copied always belongs to the row shown. One rare case reaches a wrong
   entry: the list is stale because the entry was renamed or deleted in KeePassXC's own window, and a group holds an
   entry of the same title. Nothing is lost silently. The work: top-level entries named with a leading slash, and a
   row that stands for two entries says so and refuses copy, edit and delete. One or two rounds.
2. **Writes and a read that block the window** (axChatCloud's yes to a folder, axList, Compare): moved off the
   window's thread, root rule 3. A few hours, with a second reader since it is settings.
3. **Keys that do nothing and say nothing.** The workflow graph shows 42 (read): a key pressed, the place the same,
   no words and no sound. A check over the graph fails on such a key unless it is listed with its reason; each other
   one gets the edge sound or a short line. One or two rounds. First to move out if time is short.
4. **The page for the maintainer's friend**: the JSON record of an event, with examples and the questions for him. A
   page, no code.
5. **After `/clear` in axChatCloud** (added 2026-12-16, worked first of this stage): the whole conversation read, the
   clear confirmed late, the cleared line said again. Its standing check is script 63; the fault in a long
   conversation is still to be reproduced.
6. **A permission question says who asks, and a yes is remembered Claude Code's own way** (added 2026-12-16, his two
   decisions): the question moves from axKit's relay to Claude Code's own channel on the stream, which brings the
   reason of a hook that forces a question and the rule Claude Code suggests for a lasting yes
   (`docs/axChatCloud/stream-mode.md` section 12, point 3). It retires the relay and its pipe. Permissions are
   trust: the full chain, with a second reader and a pass with NVDA.
7. **An extra sensitive question whose yes is remembered for the session, and full permission as one setting**
   (added 2026-12-18, his word: "i want to give the remember for this session option even on sensitive things ...
   i would also like to have the ability to set something like giving full permissions for all operations to ensure
   that i can just set that and let you work"; worked first of the window work that is left). A question with no
   lasting yes of Claude Code's own (a hook forced it, as axKit's guard does) says that it is extra sensitive and
   needs extra consideration, who asks and why, and offers a yes for the session, kept in the window's memory alone
   and said in one line each time it answers by itself. One setting gives full permission in a folder: every
   permission question answered yes and said. Both are one mechanism, the window's own yes (designed 2026-12-18:
   answer 4 exists in every tool call's question, Claude Code's own lasting yes where it offers one and the
   session's yes where it does not; full permission is one consent of the folder). No mode of Claude Code's is
   named or offered, so `docs/axChatCloud/SPEC.md` FR-14.4 and the security record's SR-43 stand. What a hook
   refuses stays refused, since a refusal is no question, and a release stays at the maintainer's word. It changes
   the decision of 2026-12-16 "ask each time" and the record's SR-42. Trust: the full chain, a second reader, a
   pass with NVDA, his ear on the words.
8. **axOpen is a simple list of apps** (added 2026-12-18, his decision, which turns back his ask of 2026-11-22:
   "i want the axstart to just be a simple list of apps"). The recently closed files leave its search
   (`docs/axOpen/SPEC.md` AS-2.5, now its decision AS-D7): a deletion, so it went first of the three points added
   that day, and it is built (2026-12-18; the field's new name is owed his ear). A recent file
   is found in the app that opens it; in 7.0 they are a second list of axOpen, on a key of its own
   (`plan.md`, "Still to come").
9. **Every app of axKit is in axOpen's search** (added 2026-12-18, his ask). On an install from the Store only the
   eight apps with a Start menu entry are found, by Windows' search and by axOpen alike: the Store allows eight
   entries in one package (`tools/make-manifest.ps1`), and axOpen's list is the shell's. axOpen adds the bundle's
   own apps from `Dispatch.Apps` whatever the shell lists. With it, to find out and no code: whether the Store's
   limit still stands and whether the eight are the right eight.
10. **axFile: a favorite is the entry in focus, and is heard as one** (added 2026-12-18, his two asks). Ctrl+D
    makes a favorite of the file or folder that has the focus, where it pins the folder shown today; a favorite's
    row says "favorite" after its name, with an earcon. The earcon is a new kind of event, its sound chosen by his
    ear (root rule 13). One round, a pass with NVDA, his ear on the word and the sound.

### Stage 4: every question a list of answers (dropped, his word of 2026-12-21)

Dropped. On 2026-12-16 it moved to a later release ("you can move the question work to a later release"); on
2026-12-21 he ended it: many notices hold text he reads with the arrows, and they stay standard forms ("please just
leave them as standard forms"). What follows is the scope it had, kept so that nobody plans it again unknowing; the
work on notices and forms that remains is steps 2 and 4 of `plan.md`.

His decision of 2026-11-27, kept in 6.1 on 2026-12-15. About a hundred notices with choices become one list each:
Enter goes forward, Escape goes back, any letter reads the question again. Four steps: the list in the notice; the
order of the answers, held by a test; the window scripts of each app, with one new step of the runner that answers by
name; the documents. Eight to twelve rounds, most of them the scripts, which press buttons in about a thousand
places. It changes every window, so it owes the full window checks and the pass with NVDA, and it is placed last so
that stage 1 has made those cheap. If 6.1 grows too long, this stage is the one that moves to the stability
release.

## 3. What is the maintainer's to decide

Each is asked once, through the question form, when its stage begins. The assistant's recommendation is given first.

1. Answered, 2026-12-16, further than asked: GitHub's build is the one full run of the tests, and the push check
   runs none; it keeps the item lines, a privacy scan of every pushed commit, the quick checks and the packages.
2. Answered, 2026-12-16: yes. A change owes the window scripts of the apps that use what changed; all nineteen apps
   and the pass with NVDA run once, before a release.
3. Answered, 2026-12-21: yes. For what an AI asks to run (a permission request, a plan, an AI assistant's
   request), No stays where the answers start, as root rule 11 says. The rest of the question fell away with stage
   4, which he dropped the same day: no notice is made a list of answers.
4. Answered, 2026-12-16: no cap within a session. axList kept twenty steps of undo, so twenty-one changes by a tool
   pushed out his older steps.
5. Answered, 2026-12-16: yes. axClipboard's history stays in memory only, and a vault opened by a typed secret is a line
   of the plan for 7.0 (section 4).
6. Answered, 2026-12-16: the security record covers the rules built today, and the flows of every app, as diagrams
   and as checks, are made in 6.1 from the data map (stage 2, point 3a), not a release later.
7. Answered, 2026-12-19: the refusal of a quick second Enter in a text does not get in his way. The item that
   would tell a held key from a second press by the keyboard's own signals is closed, not built.

## 4. What left 6.1

- **For 7.0 or later**, new features, most with his own answer on the item: the events file (the route of
  events is built after 6, `docs/axKit/events.md` section 9, points 17 and 30); the settings bundle; the
  refactor onto one framework; localization; the learning and automation bundle; the queue of waiting questions; a refused step
  offered to the user; the stream's missing operations; the second interrupt with the list of messages;
  Windows' settings in axSettings; Agreements; background apps on demand; permissions given ahead; the summary line of a turn;
  a vault for axClipboard's history, opened by a secret he types (his answer of 2026-12-16).
- **Dropped**: every question a list of answers (stage 4, his word of 2026-12-21).
- **For the stability release**: axFile's rare roads of Delete; a question that Claude Code ended; the release
  review's low findings; the workflow graph's old places; a real held key in the runner; the automation channel's
  key up; the rest of Stage E; the security record's second part. The window checks of several apps at once, which
  he kept in 6.1, are judged when step 5 of stage 1 is in: with fewer apps owed, running them side by side may gain
  little for its risk (the clipboard and the hotkeys are shared by every desktop).
- **Closed as built or overtaken**, each after the one look its item names: the record of what a window said; the
  reflection on resources; an AI assistant told the truth about an unfinished request; the stream losing axKit Tools
  after Ready.
- **Hearings, on the list of what is owed his ear**: NVDA+End saying "blank" in axChatCloud; letters typed the
  moment axChatLocal's rename form opens.

## 5. Where it stands

The dated record that stood here, 2026-12-15 to 2026-12-21, is in git (this file at commit 505bb657). What was built is
in `CHANGELOG.md` and the commit history, what is open is on the priorities list, and where the work stands is `plan.md`.
