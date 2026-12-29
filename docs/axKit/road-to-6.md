# The road to 6.0.0: the decisions that are still cited

This document holds the decisions of release 6.0.0 that the code, the tests and the security record still cite: section 4 (the audit of 2026-12-02 and what it changed, with the threat model restated) and section 5 (target dates). Its other sections (what held the bundle, the stages to 6.0.0, the standard after it, and where the road stood) were removed on 2026-12-21; they are in git's history. Open work is the priorities list and `docs/axKit/road-to-6.1.md`; a reference in section 4 to a section that was removed means that text in the history.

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
user.name or user.email, which is ordinary; the refusal is the rule of axGIT's specification, in git at commit
89dd6d88 (axGIT is parked).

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
   references the other (rule 4). **Changed on 2026-12-25, decided and not built**: the two apps become one axChat,
   merged at layer e of phase 3, and the two pathways stay apart inside it: two backends that never reference
   each other, and a conversation that never moves between local and cloud (`plan.md`, "The decisions of
   2026-12-25").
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
   every window, the grouping of the main app (named axHome since 2026-12-25), the documents and the tests are
   written from it. It is the table of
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
   **Taken back on 2026-12-25, decided and not built**: the rule "axKit does not encrypt its own data" no longer
   stands. What a protected app keeps rests in a protected store of axKit's own sealed format, unlocked by one
   master password, axPass's own; it is built in layer d of phase 3, and axKit's own handling of the KeePass
   format takes the place of KeePassXC's program after 6 (`plan.md`, statement 79; bundle SPEC.md
   AX-11.25). The store's one unit is the database, encrypted or not, locked or unlocked, with no state on a
   folder or an item; an ordinary app may keep encrypted databases too, and the password is asked only after his
   own key (his answers of the evening of that day; `plan.md`, statements 76a and 79). And there are two kinds of app, protected and ordinary, sorted by whether what the app holds is a
   secret; the one list of the protected apps is `docs/axKit/trust.json`, which replaces the sensitive apps named
   above when the gate of phase 3 is built. Until then the code is as this decision says.
   What stays of the apps' grouping in the menus and in axHome, the main app: apps and access layers, with the sensitive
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
  now"). As it stood that day, after 6.0.0 the order was the core infrastructure first (the main app, named axHome
  since 2026-12-25, with its list of which apps start automatically, and the background apps started on demand) as
  6.1, then the localization as 6.2 ("so localization can be 6.2 for example"), which still ended before its date.
  The order of the work now is the five phases of `plan.md`: axHome and the one background process are built in
  phase 3, and localization follows in 7, its date dropped (below).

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

