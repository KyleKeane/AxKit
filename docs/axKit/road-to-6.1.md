# The road to 6.1

The plan of release 6.1, written on 2026-12-15 from the maintainer's decisions of that day and from a reading of every
open item against the code as it stood at commit 1b4af58e. It takes over from `road-to-6.md` as the order of the work on
the day 6.0.0 is released. Each piece of work has its item on the priorities list (root `CLAUDE.md` rule 9); this page
holds the order, the scope of each piece in a few lines, and what is the maintainer's to decide. A figure marked
"read" was read from the code and not yet measured.

Since 2026-12-21 this page is phase 1 of the five phases of `plan.md` ("The phases of 6, the Phoenix"), which is
where the order of all the work of 6 is stated. No release 6.1 is made at this page's end: a release is made at
the maintainer's word alone.

## 1. The frame (the maintainer, 2026-12-15)

- **Development speed is absolutely the first priority.** His words: "even tiny edits take hours". Nothing else of 6.1
  starts before the first cuts of stage 1 are in.
- **6.x closes faults and makes the existing system stable. New features are weighed for 7.0.** One of them has
  moved since, and moved back: by his sitting of 2026-12-24 the events sent as JSON to a program on this computer,
  a route of events, were to be built at the end of layer d of phase 3, and by his answer of 2026-12-25 the route
  is built after 6, while the bus, the router, axKit's own handler and the sorting stay in 6
  (`docs/axKit/events.md`, section 9, points 17 and 30; `docs/axKit/plan.md`, phase 3, layers b and d).
- **Right after 6.0.0**: "a testing and development inventory and prune for speed unless things are absolutely
  essential for security or privacy or performance".
- **The release after 6.1 is for stability**: the remaining faults. He agreed to it; its number is set when the
  releases after 6.1 are sequenced with him.
- **For 7.0 or later, as three bundles he named**: the unified settings of
  every event (its earcon and its spoken string) in axSettings, whose first form is in 6 (`plan.md`, phase 3, layer d), and with them the events file and the events sent as JSON; the
  window and component framework unified and every existing app refactored onto it, before any new app; the key
  curriculum with a prune of the workflows in the tests and axWorkflow's workflow work. axKit speaking for itself,
  without NVDA, is not a major priority and comes last of the work on events.
- **axHelp becomes a local assistant in a release of its own, 6.4** (his decisions of 2026-12-19; he said 6.3,
  and the split of the same day put two releases before it): on this computer alone, in
  place of Claude, a self-contained engine with no neural network, a model being axAI's alone. Its plan is
  `local-help.md`; it is a feature he has named for a 6.x release himself, and nothing of it is built before he
  has gone through the plan's other decisions.
- **Localization comes after the refactor, and its date of 2027-01-31 is dropped.** His words: "going for
  localization too soon will just make things cumbersome", and he would rather have axKit "more functional and
  stable in english first". It is done in two parts. In the refactor every word axKit says or shows moves into
  tables, in English alone. Translation follows as one file for each language: a first draft by an AI, read by a
  speaker of the language; a missing line falls back to English; the tests and the window scripts run in English
  alone, so that English development never waits on a translation.
- **The order of Phoenix** (his yes of 2026-12-19, each step his to change when it is reached). Each major release
  is a mythical creature and its minor releases are names within that theme: 6 is the Phoenix, 6.0 was Ash, and
  "we should arise as the core axkit at the end of this"; new apps and localization wait for 7. The releases of 6
  in their order, and how each of them closes, are stated once, in `plan.md` ("The releases of 6, the Phoenix"):
  6.1 Ember, the burn-down of this page; 6.2 the inventory and the menus, which left 6.1 the same day at his word
  ("that seems like separate from the item burn down"); 6.3 questions and forms; 6.4 axHelp; 6.5 the framework
  finished, which the bullet above placed in 7.0; 6.6 Rise. The Low items of 6.1 stay in it, worked last (his
  answer of the same day).
- So 6.1 is not held to three weeks by a date after it. It ends when its four stages are done; the assistant's
  estimate is three to four weeks once stage 1 has cut the time of a change.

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
work on notices and forms that remains is layer b of phase 3 in `plan.md`.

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

- **For 7.0 or later**, new features, most with his own answer on the item: the events file (the events sent as JSON
  left this list on 2026-12-24 for the end of layer d of phase 3 and came back to it on 2026-12-25: the route of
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

- 2026-12-15: written. 6.0.0 is not released yet; nothing of this page has started.
- 2026-12-15: one decision of section 3 is answered and left it. Before a question whose own name says its kind the
  opening words are his word alone, "Action" and then "Permission request: ...", in place of the kind heard twice
  (the maintainer by ear: "it is very weird to hear action question question"); built for 6.0.0. Seven remain.
- 2026-12-16: 6.0.0 is released, and stage 1 has begun. Measured on an idle computer: the quick checks 76 seconds,
  the build of the test projects 92, every test 549, twelve minutes in all; six of 363 test classes hold 1,462 of
  the 2,281 summed seconds; GitHub's build takes 8 minutes and passed 99 of its last 100 runs. The maintainer's
  direction of the day: be critical of the whole process, remove what repeats and what costs much for little, check
  the wider context before anything is pruned, keep the procedure as simple diagrams, make the environment easy to
  move to another computer. Decisions 1 and 2 of section 3 are answered. Built the same day: the procedure as data
  (`process.json`, printed and checked by `tools\process.ps1`), with what was removed and why; the push check without
  tests and with the privacy scan of the pushed commits (`tools\privacy-scan.ps1`), 81 seconds where it took about
  25 minutes; `test.ps1` without the quick checks and without the slow set unless `-All`; `release.ps1` without a
  test run of its own. Step 3 of stage 1, the stamp, is therefore not built. Left of stage 1, in this order: the map
  of which check holds which rule, before any check is pruned or merged (on that day 89 test classes and 17 quick
  checks read the repository itself, and some rules had three holders); the scripts consolidated (tests are run
  five ways, the
  window scripts through four front ends, GitHub's build awaited by three loops); one script that sets up and
  checks a new computer, with the working notes and the assistant's memory moved into the management repository;
  the reuse measure of the window framework, from which the first slice of the framework work is placed.
- 2026-12-16: two of the four parts left of stage 1 are built. The map: `rules.json`, a closed list of rules (26
  that day;
  `tools\rules.ps1` prints today's), and a line on each of the 125 test classes of that day that says which rule it
  holds; `tools\rules.ps1` prints it, answers before a
  prune what a check holds and what else holds the same, and in the quick checks fails on a test class that reads
  the repository, a script with `-Check`, a hook or a row of the guard that names no rule. What it showed at once:
  rule 2 (no second window) is held by one test class alone, and rule 3 (the window's thread never waits) by one test
  of the menus, so in truth by care. The security record of stage 2 grows in the same file, as finer rules of the
  kind security, and is not a second structure. The new computer: `tools\new-computer.ps1` does what a person did in
  about twenty steps, apart from the programs, the sign-ins and the keys, and with `-Check` is a line of every
  session's start; the working notes are in the management repository's folder `.process` and the run outputs under
  `%TEMP%`. Left: the guard's own sentence still names the old fixed folder (its edit asks the maintainer), and
  whether the assistant's memory is copied beside the lists is his decision. Then the scripts, only where it cuts
  time or a failure, and the reuse measure of the window framework.
- 2026-12-16: added to stage 3, first: after `/clear` in axChatCloud the whole conversation is read, the clear is
  confirmed late, and NVDA says the cleared line again and again (the maintainer by ear), with a workflow check that
  stays.
- 2026-12-16, later: the reuse measure of the window framework is done, and it is small: what repeats is under
  3 percent of the apps' window code. Built from it: a list window runs a piece of work in the background through
  one method (`ItemForm.RunWork`), and `tools\components.ps1 -Members <type>` prints what a window type gives an
  app, from the summaries in the code, which the quick checks hold to be there. Found on the way and mended: a test
  put its program in front of the maintainer's window, which NVDA read as the window arriving again; the tests now
  run on a desktop of their own (`tools\own-desktop.ps1`), and the scripts' check holds that none starts them
  another way. The fault after `/clear` has its standing check (script 63), which passes on the hidden desktop and
  with NVDA listening; the fault as he heard it, in a long conversation, is not reproduced yet. The two things left
  open in the entry above are closed by his answers: the guard names the run outputs' folder, and the assistant's
  memory has its copy in the management repository, made at every push (`tools\sync-repos.ps1`) and put back by
  `tools\new-computer.ps1`. Measured and decided against: the guard as a compiled program (0.6 to 1.3 seconds a
  tool call today; his answer, "No, leave the guard"). Left of stage 1: the scripts, only where it cuts time or a
  failure.
- 2026-12-16, later: the scripts, the last part of stage 1, are closed by the rule "only where it cuts time or a
  failure": the window scripts' runner makes its scratch build itself when the code is newer; the three loops that
  wait for a run on GitHub and the four ways to start window scripts stay as they are, since one in their place
  would save no time and prevent no failure seen. Stage 1 is built; what it leaves is on the item of the
  development speed.
- 2026-12-16, later: added to stage 3 by his word: how a yes to a permission question is remembered in axChatCloud.
  His two decisions: a question that the guard forces says so and offers no "do not ask again"; an ordinary
  question offers Claude Code's own lasting yes. Measured with six new cases of the probe
  (`docs/axChatCloud/stream-mode.md` section 12, point 3): both need the question to come over Claude Code's own
  channel on the stream in place of axKit's relay, which that move retires.
- 2026-12-16, later: stage 3 point 6 is built, with his third decision (the fourth answer is only what Claude Code
  itself suggests, with its true reach; axKit's own whole-tool answer for the session is gone). The window asks on
  Claude Code's own channel, tested from four new recordings and three new window scripts, read by a second reader
  and repaired. Left of it: the relay, its pipe and the verb `ask` taken out of the code (the next commit), the pass
  with NVDA, and his ear on the new answers' words.
- 2026-12-16, later: two words of his on the shape of 6.1. Stage 4, every question a list of answers, moves to the
  stability release ("yes you can move the question work to a later release"). The flows of every app, as diagrams
  and as checks, come into 6.1 (stage 2, point 3a): he asked whether they would be extended to all apps during
  this release, after being told the diagram was planned one release later, and that is taken as his word; so
  decision 6 of section 3 is answered, and the diagram does not wait. 6.1 is then three stages: speed (built),
  security and privacy as data with the flows, and the faults of daily use.
- 2026-12-16, later: the new computer once more, by his word ("as easy as possible to move to another computer").
  Tried on a fresh clone (16 seconds; the check names what is missing). Found and mended: a new Windows refuses
  every script, which nothing said, so the first run is started with the policy passed over and the script sets
  this user's policy; the winget line for missing programs goes onto the clipboard; the page's two lists of what a
  computer needs are one. What still does not travel, by design: the keys (his own import), each app's settings and
  his content, and what he allowed the assistant in Claude Code on one computer.
- 2026-12-16, later: the relay, its pipe, the verb `ask` and their tests are out of the code, with the probe's cases
  of the relay and the bundle SPEC's one exception to AX-11.13, which now has none. Left of point 6: the pass with
  NVDA and his ear on the new answers' words.
- 2026-12-16, later: stage 2 begun with its two points of words. Point 5: `reports.md` RP-4.2, `PRIVACY.md` and
  axChatCloud's guide say that no report holds a recording and that none sent to the maintainer is read; the item is
  closed, and the option's name, which still says "for a bug report", is an item of 6.2 (a window word). Point 4: the
  threat model says that a program running as him can read axClipboard's history out of memory and that encrypting it
  there would not change that; decision 5 of section 3 is answered the same day: the vault is planned for 7.0.
- 2026-12-16, later: his two reports from the Store's copy are repaired on `main`. Every menu bar wraps onto more
  rows in a narrow window (axOpen had lost Options, Window, axKit and Help), and the first start after a Store
  update starts the hotkey apps that Windows holds as on. Owed: his ear on the bar in two rows, the window checks of
  every app (the bar is shared), and the proof of the restart at the update after the next submission.
- 2026-12-16, later: the window checks of all nineteen apps ran on the wrapped bar and passed, but for one script
  of axTerminal, which failed because Caps Lock was on at the computer; the checks' channel no longer depends on it.
- 2026-12-16, later: stage 2 point 1 is built: `docs/axKit/unasked-commands.json`, 155 judged entries for the 397
  commands a tool runs unasked, with `UnaskedCommandsTests`. Six commands were found that are none of the three
  kinds (axGIT's Refresh, Repository hooks and Show diff, axPass's Refresh, axRead's Reload, axMCP's Add
  server); each is to be marked act, which the lock-down's rule implies, with the window checks of those apps.
  Decision 4 is answered: axList keeps every step of a session.
- 2026-12-16, later: the six are act, the list holds every command with none waiting, and a source test
  (`CommandMarkTests.An_apps_own_marks_are_the_inventorys`, 230 pairs) holds the marks of each app's own folder to
  the inventory at the push; a mark in the shared windows is still seen only by a window run. Found on the way and
  corrected in the documents: nothing had refused axMCP's Add server in a tool's run. Point 1 is done but for a
  look at axMCP's Context, Rename (an item).
- 2026-12-16, later: three reports from the Store's copy (16, 17, 18), reviewed, approved by him in axList and in
  6.1 by his word: Copy and Cut say what they did (his words first), axClipboard after a Store update (covered by the
  repair), and the row said again at a list's edge (his answer: in every list). And a fault he named in the
  session, High: in a question's list quick arrows outrun what NVDA reads. Nothing has ever checked NVDA's own
  speech after quick keys; a check that does is built first, then the fix is chosen from what it measures.
- 2026-12-18: what the two days since built, each on `main` with GitHub's build passing, each owed his ear where it
  changes what he hears (`tools\owed.ps1`). The quick arrows: a list says its resting row itself after a quick run,
  measured first by a check that reads NVDA's own log. The edge of a list says its row again. Copy and Cut say what
  they took. axList looks at its level again as its window comes to the front and says what another program
  changed. axGIT is out of the bundle until the core is stable (his word). Stage 3 point 7, the window's own yes:
  a yes for the session behind the extra sensitive words, and full permission in a folder; read by a second reader
  and mended the same night (a call that names a place in axKit's own folders is always asked; the agreement is
  read again before each yes). Stage 2: every rule of the security record is held by a test of its real path, each
  seen to fail when its code was broken. The development tools he asked for on 2026-12-17: `commit.ps1` as one
  whole step, `item.ps1 from`, `test.ps1 -Class`, the pages `toolbox`, `touches` and the shape of the code,
  `bring.ps1` for a builder's work, and one lock so that tests and window runs take turns; the working process says
  the protocol in use (two builders in worktrees, a second reader for trust work). Being built: stage 3 point 1
  (axPass, two entries of one name) and point 2 (the consent file read and written off the window's thread). Left
  of stage 3: point 3 (keys that do nothing and say nothing) and point 4 (the page for his friend). Waiting for
  him, each one step: the guard's rows for the tooling, the two issue forms, and 6.1 sorted with him.
- 2026-12-18, afternoon: points 1 to 4 and 7 of stage 3 are built and on GitHub, and every app was heard with NVDA
  that morning. The edits that waited for him are made at his yes (the guard's rows, the issue forms, the commit
  script). He added three points to stage 3 that day (8 to 10: axOpen a simple list of apps, every app of axKit in
  its search, axFile's favorites) and one app to the plan for 7.0 (axRecent). Left of stage 3: the consent file
  still read on a window's thread in the shared window base (axHelp, the report form, the updater's question,
  About), two groups of one name in axPass, the fault after `/clear` in a long conversation, and points 8 to 10.
- 2026-12-19: points 8 to 10 of stage 3 are built and on GitHub (axFile's favorites with the three sounds of his
  ear, the Favorites list on the left, the one Context menu). His decisions of the day: a question that arrives
  while he types waits behind the message (built in a worktree, read a second time before it comes to `main`);
  axTemplate gets four system-wide keys side by side in place of a text expander, in 6.1 (being built); the
  menus of every app are put in order soon; axHelp becomes self-contained and local in 6.3 (`local-help.md`). At
  his ask the open items of 6.1 were sorted into six bundles, each one sprint with one set of window checks and
  one hearing, written on the item "6.1 sorted with the maintainer": axChatCloud's questions; the hotkey windows
  (axTemplate's keys, then axOpen's two faults and every app in its search); the menus, with the axKit menu and
  Help in every app and the list windows' small differences; trust without a window (the closed list of what a
  tool runs unasked, a sensitive app started through a file, the rules as data); axPass's doubles; and what he
  heard that is not yet explained. The menus and the closed list come before 6.3, which is built on both.
- 2026-12-21: his words of the day. No release 6.1 is needed now, and work planned for the later releases may be
  taken up at once where it needs no decision of his. "Every question a list of answers" is dropped: notices stay
  standard forms whose text he reads with the arrows. The six releases of 2026-12-19 become five phases with no
  release between them, the framework sooner, written in `plan.md` at his yes, with the taking of the selection
  and the forms of a first start pulled into phase 2, and, by the assistant's judgement, the planted fault for
  every check pulled there too. His hearings of the day closed two items (the word Attention gone before a form a
  global key opened; a charged question cancelled by Enter on a menu item) and approved the sound of success for a
  template put in. On GitHub: the settings Lows and axHelp's screenshot said by a notification. In hand: axOpen
  taking the selection, axFile's round, axProcess's Store entries, axList's query, four failures said by a
  notification, the name of Record raw stream and the settings' copy kept for mending. Asked what fits in sixty
  hours, the assistant's estimate: phase 1 apart from what waits on him; the locks of phase 2 apart from the
  inventory, which waits for his IT report; the launch sequence in every app and the count and proposal of the
  first start's forms, ready for his sitting; and of phase 3 the audit of layer a with a first proposal for
  axFile's menus, read-only.
