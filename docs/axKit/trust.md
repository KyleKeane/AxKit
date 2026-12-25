# The table of trust

Written by `tools/trust.ps1` from `docs/axKit/trust.json`; never edit it by hand. `tests/AxKit.Tests/TrustTests`
holds SPEC AX-11.25, plan statement 75, the flags of `docs/axKit/capabilities.json` and the code's sensitive apps
to the file, and every decision it names to the document that holds it.

## In short

- Protected apps, built: axPass, axClip.
- Protected apps, decided and not built: axHelp, axAutomate, the main axKit app.
- His decision pending: none.
- Not protected, by a decision: axChatLocal (left the list), axTask (ordinary, with the standard inbox), axTemplate (ordinary until it folds into axPass), axTerminal (ordinary, under the kept command line rule), axMCP (ordinary, under the kept command line rule).
- Proved askers, each decided and not built until the secure channel is built: a proved axHelp, a locked workflow's run, the inbox of the main axKit app.
- The secure channel: decided, not built, in 7 parts.
- Acts kept for proved askers: 9.
- Proposals to a protected app: decided, not built. Ordinary apps with an inbox: axTask, axTemplate.
- Proposed and under analysis, not decided: 9.

## What the states mean

- built: The code treats the app so today: it is a sensitive app of mcp.md MC-4.6 (Dispatch.App.Sensitive), whose door of axKit Tools opens only by his own command in its window. The door that never opens comes with the gate of phase 3's layer a (plan statement 90), and the protected store with layer d (plan statement 79).
- decided, not built: Decided by the maintainer and written here; the code does not do it yet. Until it is built, nothing of it holds and nothing is weaker than today (plan statement 90).
- proposed, under analysis: Not decided. A design to analyse, which he may take back once it is designed and analysed for security; or a question he was asked and has not answered; or a reading of the assistant's where two of his answers meet. Nothing of it is built, and no other entry of this table rests on it. Only the list of what is proposed has this state.

## The protected apps

One fact sorts an app: whether what it holds is a secret. A protected app holds secrets; every other app is ordinary. A protected app's window answers no program. Ask cannot be turned on there, by the key, a form, a stored value or any asker. The window is on no list, takes no request and raises no alert. It has no Permissions form and no role. No program starts it or hands it a file, and no step of a workflow reaches it. What it keeps private rests in the protected store, sealed, and is decrypted only by his hands with the master password (decided on 2026-12-25 for layer d, not built; axClip keeps nothing on the drive). At which moment that password is asked, and whether what is private is the whole app or the items and operations he marks, is under analysis at his request and not decided (PR-2 below). It is changed by his hands in its own window and by nothing else; a program's request reaches it only as a secure request, read inside the app. Its window is left out of pictures of the screen: said for axPass, axClip and the main axKit app, and not yet said for axHelp and axAutomate (PR-3 below). It says in one sentence what this does not protect against: a program running as him reads an unlocked app. An ordinary app keeps plain files he can open without axKit; its window shows in pictures; axKit Tools see it under the seven permissions, Ask off until he turns it on; and a program's change to an item window's data waits in the standard inbox. What is dangerous in an app because it runs is no third kind: it is one rule for both kinds, the kept command lines (plan statement 48a).

- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 76.
  - plan.md, statement 79.
  - plan.md, statement 88.
  - SPEC AX-11.25.
  - SPEC AX-11.14.
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 2: are a protected app's files closed to programs by their path in every window? Answered: "these should be stored in a protected store like keepassxc does and only decrypt them when they are approved. unify the protected apps into a single framework that keeps their data protected so that nothing else can edit them ... do an analysis to try to get consistency across all protected apps and unify this approach so that things can be consolidated into the unified framework for as few classes of apps as possible so that i can just know there are two types of apps and what the differences are"

### Protected: axPass

- State: built.
- Holds: Passwords: the entries of a KeePass database while that database's own password holds it open.
- Note: Decided on 2026-12-25 and not built: the one master password of all of axKit is axPass's own, and it unlocks the protected store of layer d; a KeePass database keeps its own password. The moment it is asked is under analysis at his request (PR-2 below). After phase 4, decided and not built: axKit's own handling of the KeePass format, in place of KeePassXC's program, and axTemplate folded into axPass under the name axPass.
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 79.
  - SPEC AX-11.25.
  - capabilities.json, D8.
  - His answer of 2026-12-25. Asked: The review of that day's architecture, question 1: whose password is the master password once axPass holds several databases, axPass's own or a KeePass database's? Answered: axPass's own, one for all of axKit; each KeePass database keeps its own password.

### Protected: axClip

- State: built.
- Holds: The clipboard's history, which can hold a password, in memory alone.
- Note: It keeps nothing on the drive, sealed or not, so it has no database in the protected store.
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 79.
  - SPEC AX-11.25.
  - capabilities.json, D8.

### Protected: axHelp

- State: decided, not built.
- Holds: His conversation with the assistant and a screenshot he took into it.
- Note: In code an ordinary app today. It joins the code's list before the gate of layer a ships, in the same change that takes axChatLocal out (plan statement 91). It adds no MCP server and no other outside thing for now (his words of 2026-12-25; plan statement 8).
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 91.
  - plan.md, statement 8.
  - SPEC AX-11.25.
  - capabilities.json, D8.

### Protected: axAutomate

- State: decided, not built.
- Holds: His workflows, their consents and their locks: what a locked workflow may do in his windows.
- Note: In code an ordinary app today, and an item window. As a protected app it leaves the item windows whose changes go to the standard inbox; what a program asks of it waits as a secure request. His workflows rest in the protected store from layer d. A plain JSON workflow file still runs: unlocked, acting only in the windows its own run started. Only a workflow in the store can be locked.
- Decided in:
  - His answer of 2026-12-25. Asked: With his answers on the inbox's design (the question's own words were not recorded): axAutomate becomes a protected app too. Answered: Yes.
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 5: may a plain file still run as a workflow, unlocked and on a desktop of its own, a lock existing only inside the store? Answered: Yes: a plain JSON workflow runs unlocked, acting only in its own run's windows; only a workflow in the store can be locked, and only a locked one acts in his open windows.
  - plan.md, statement 75.
  - plan.md, statement 79.

### Protected: the main axKit app

- State: decided, not built.
- Not an app of the bundle yet.
- Holds: The inbox of every window's requests, and the permissions, the settings and the management of all of axKit.
- Note: It is built in phase 3, view by view, the inbox first (his answer to question 6 of the same design): the gate's side of the inbox in layer b, the inbox's window in layer c after the run key.
- Decided in:
  - His answer of 2026-12-25. Asked: The inbox's design, question 4: is the axKit app closed to every program? Answered: Closed to every program, left out of pictures of the screen, and protected, with axClip, axPass and axHelp.
  - His answer of 2026-12-25. Asked: The review of that day's architecture, question 2: may the inbox's window be built in layer c, right after the run key, with its gate side built and tested in layer b? Answered: The window in layer c after the run key, its gate side in layer b; "all at once" kept in full.
  - plan.md, statement 74a.

### Not protected: axChatLocal

- Why: left the list.
- A chat app under the permissions, treated as axChatCloud is in every rule (his choice of 2026-12-24, against the recommendation). A cloud agent he gives Read in that window reads the local conversation.
- In code: still a sensitive app today.
- Note: The code still treats it as a sensitive app. It leaves the code's list before the gate of layer a ships (plan statement 91). Decided on 2026-12-25 and not built: it and axChatCloud become one axChat, the windows merged at layer e, and a conversation never moves between local and cloud. A connection to a local model is not trusted (his words: "it is running a model that cannot be trusted"). An ordinary app may keep one sealed thing: a chat's kept conversations go into the protected store (his answer to the data audit of the days before), which is a property of that file and makes the app no protected app.
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 91.
  - plan.md, statement 79.
  - SPEC AX-11.25.

### Not protected: axTask

- Why: ordinary, with the standard inbox.
- An ordinary app under the permissions. A program's change waits in the standard inbox for his approval. An action of a list is a kept command line (plan statement 48a).
- Decided in:
  - plan.md, statement 73.
  - plan.md, statement 75.
  - A design he reviewed, 2026-12-25. The analysis of the two kinds of app, which he asked for and answered that day, lists axTask among the ordinary apps, and his answers on the inbox's design name axTask's inbox as the model of how a request waits. No answer of his to a question whether axTask is protected was recorded.

### Not protected: axTemplate

- Why: ordinary until it folds into axPass.
- An ordinary app under the permissions until it folds into axPass after phase 4; its templates stay plain files until then. A program's change of a template waits in the standard inbox.
- Note: His answer of that morning, protected like axClip, is taken back until the fold by this later answer, which he gave twice against the recommendation. With the fold its templates become a database of axPass in the protected store. Decided by his yes of 2026-12-25 and not built: Insert template leaves the other apps' menus in layer a, and a template is put in through axTemplate's own launcher and keys. What his two other answers of that morning become until the fold is not his word: PR-6 below.
- Decided in:
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 1: until the merge into axPass, does axTemplate become a protected app of its own at the gate of layer a? Answered: Ordinary until the merge.
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 2: is axTemplate protected from the gate of layer a, its templates in the store once the store exists? Answered: Ordinary until the merge, a second time: its templates stay plain files until it folds into axPass after phase 4.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate and axPass as one app: what becomes of axTemplate? Answered: axTemplate folds into axPass, the name axPass; the merge waits for the protected store, design first.
  - plan.md, statement 75.

### Not protected: axTerminal

- Why: ordinary, under the kept command line rule.
- An ordinary app under the permissions. What is dangerous in it is what runs, and a shell is a kept command line: changed only by his hands or by a secure request that nobody writes past (plan statement 48a).
- Note: His question of that day, whether axTerminal is a protected app for its blast radius, was answered by the analysis he asked for: protected answers secrecy, and axTerminal is where agents work.
- Decided in:
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 3: is every kept command line changed only by his hands or a secure request, nobody writing past, with axTerminal and axMCP both ordinary and a standing answer to every text a grave answer? Answered: Yes, one rule; axTerminal and axMCP stay ordinary.
  - plan.md, statement 48a.
  - plan.md, statement 75.

### Not protected: axMCP

- Why: ordinary, under the kept command line rule.
- An ordinary app under the permissions. A server is a kept command line: a program's add, change or removal of one is a secure request that nobody writes past, and no entry of the standard inbox (plan statement 48a).
- Note: His question of that day, whether axMCP should be a protected app, was answered "Analysis first" and then by his answer on the analysis.
- Decided in:
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 3: is every kept command line changed only by his hands or a secure request, nobody writing past, with axTerminal and axMCP both ordinary and a standing answer to every text a grave answer? Answered: Yes, one rule; axTerminal and axMCP stay ordinary.
  - plan.md, statement 48a.
  - plan.md, statement 75.

## The proved askers

A proved asker is known by the proof of the secure channel alone, never by a name or by anything a request carries. A caller without the proof is a program. The proof by itself gives a name and nothing else: each thing a proved asker may do past a program is a row of the acts below, added one at a time at his word. Until the secure channel is built and tested there are two askers, his hands and a program, and the list of exceptions is empty in code.

- Decided in:
  - plan.md, statement 5.
  - plan.md, statement 6.
  - plan.md, statement 10.
  - SPEC AX-11.17.

### Asker: a proved axHelp

- State: decided, not built.
- Proved by: The secure channel, in the role axHelp. Only axHelp's own code gives that proof, for something his hands began in axHelp's own window.
- Otherwise: Still a program, judged by each window's permissions like any other; Ask off refuses it. Until axHelp is local (phase 4), what its conversation's Claude Code asks is an outside program's request. Proved or not, it changes no kept command line past his answer, and it adds no MCP server and no other outside thing for now.
- May do, past a program:
  - RA-1: Answering a command's own question beforehand.
  - RA-2: Requesting a change of a permission, the request that he turn Ask on among them.
  - RA-3: Turning Start with Windows on or off.
  - RA-4: Writing past a protected app's secure requests.
  - RA-5: Writing past the standard inbox of an ordinary app, axTask's among them.
  - RA-7: Reaching what another protected app holds.
  - RA-9: Closing a window it opened, by the closing token of that window.
- Decided in:
  - plan.md, statement 8.
  - plan.md, statement 10a.
  - plan.md, statement 48a.
  - SPEC AX-11.17.
  - capabilities.json, D2.

### Asker: a locked workflow's run

- State: decided, not built.
- Proved by: The secure channel, in the role of a run, which says: this is axAutomate, playing a run his hands started. And the workflow's lock, which the window verifies against the workflow's content as it is. Only a workflow that rests in the protected store can be locked. A proved run of a workflow that is not locked gets nothing.
- Otherwise: A workflow that is not locked, a plain JSON file among them, is a program and acts only in the windows its own run started, never in his open windows. Locked or not, it changes no kept command line past his answer.
- May do, past a program:
  - RA-1: Answering a command's own question beforehand.
  - RA-2: Requesting a change of a permission, the request that he turn Ask on among them.
  - RA-3: Turning Start with Windows on or off.
  - RA-4: Writing past a protected app's secure requests.
  - RA-5: Writing past the standard inbox of an ordinary app, axTask's among them.
  - RA-6: Ending one of axKit's own processes, or a running screen reader.
  - RA-9: Closing a window it opened, by the closing token of that window.
- Decided in:
  - plan.md, statement 9.
  - plan.md, statement 12.
  - plan.md, statement 13.
  - plan.md, statement 48a.
  - plan.md, statement 79.
  - SPEC AX-11.27.
  - capabilities.json, D7.

### Asker: the inbox of the main axKit app

- State: decided, not built.
- Proved by: The secure channel, in a third role, the inbox. Only the inbox's own code gives that proof, for an answer his own key gave in the inbox's window in that turn. It ships all at once, an allow from the inbox with everything else: the gate's side is built and tested in layer b, and the window in layer c after the run key, so that every answer travels under both keys.
- Otherwise: It is no asker of a program's. It asks no window to do anything of a program's: it carries his hands from the inbox to the window that asked.
- May do, past a program:
  - RA-8: Carrying his answer from the inbox to the window that asked.
- Decided in:
  - His answer of 2026-12-25. Asked: The inbox's design, question 3: may the inbox carry his answer to another window, as a third proved role of the handshake? Answered: Yes, a third proved role, all at once: allow from the inbox ships together with everything, not split between two layers.
  - His answer of 2026-12-25. Asked: The review of that day's architecture, question 2: may the inbox's window be built in layer c, right after the run key, with its gate side built and tested in layer b? Answered: The window in layer c after the run key, its gate side in layer b; "all at once" kept in full.
  - plan.md, statement 10a.
  - plan.md, statement 65.

## The secure channel

The handshake by which a window knows a proved asker, and the asker knows the window. It runs on the window's existing pipe; a connection that does not begin with the proof is a program's, exactly as today. It is built and tested with the gate of layer a. His answers also call it the trusted path, and once a protected path: one thing, written the secure channel here. (The path of a protected app's events in docs/axKit/events.md is another thing.)

- State: decided, not built.
- It does not hold against code already running as him (SPEC AX-11.13).

### Channel, part 1: key

- The window makes a fresh key for each connection and puts it into the process Windows names at the other end. The key is never sent on the pipe, and it ends with its connection: each request is proved afresh.
- Decided in:
  - His answer of 2026-12-25. Asked: The handshake's design, question 1: where does the key come from? Answered: Per connection plus a run key.
  - plan.md, statement 10a.

### Channel, part 2: run-key

- From layer c, the background process's run key is a second key. Every start goes through that process, and a window or an axHelp that the background process did not start knows no one.
- Decided in:
  - His answer of 2026-12-25. Asked: The handshake's design, question 1: where does the key come from? Answered: Per connection plus a run key.

### Channel, part 3: same-program

- The process at the other end must run the same program file as the window's own. A copy of axKit from anywhere else is a program.
- Decided in:
  - His answer of 2026-12-25. Asked: The handshake's design, question 2: what is axKit's own program? Answered: The same program file as the window's.

### Channel, part 4: both-ways

- Challenge and answer, both ways: the asker proves that it holds the key, and the window proves the same key back before the asker sends anything.
- Decided in:
  - plan.md, statement 10a.
  - A design he reviewed, 2026-12-25. The handshake's design, which he reviewed and settled with five answers that day; the design itself is kept outside the repository.

### Channel, part 5: sealed

- Sealed: the request and its answer each travel under the connection's key, so that a line changed on the way is seen.
- Decided in:
  - A design he reviewed, 2026-12-25. The handshake's design, which he reviewed and settled with five answers that day; the design itself is kept outside the repository.

### Channel, part 6: failed-proof

- A failed proof is an ordinary program: judged, answered and logged as any program is. The window says nothing, ever. axHelp tells him in one sentence when he asked it for something that needs the proof.
- Decided in:
  - His answer of 2026-12-25. Asked: The handshake's design, question 3: when a window does not know a true axHelp, does he hear it? Answered: The window says nothing ever; axHelp tells him in one sentence.

### Channel, part 7: tested

- At layer a it is built and tested with the tests' own console programs and with window scripts for the refusal alone. The list of exceptions stays empty until a row is added at his word.
- Decided in:
  - His answer of 2026-12-25. Asked: The handshake's design, question 5: what counts as built and tested at layer a? Answered: The tests' own console programs and the refusal window scripts; the list of exceptions stays empty.
  - plan.md, statement 6.

## The acts kept for proved askers

What a proved asker may do that an ordinary program may not. Each works only with its proof, once the secure channel is built and tested. A program that asks for one is refused or asked as any program is. One class stands outside every row: a kept command line is changed only by his hands or by a secure request that he answers, and no proved asker writes past it (plan statement 48a).

### RA-1: Answering a command's own question beforehand.

- Who: a proved axHelp, a locked workflow's run.
- How: Over the secure channel alone (his word there: the trusted path). It is the one policy for every exception of this kind; no outside door carries an answer given beforehand.
- Decided in:
  - His answer of 2026-12-25. Asked: The review of the API, question 2: who may answer a command's own question beforehand? Answered: Only axHelp and a signed, locked workflow, over the trusted path: the one policy for every such exception.
  - plan.md, statement 2.

### RA-2: Requesting a change of a permission, the request that he turn Ask on among them.

- Who: a proved axHelp, a locked workflow's run.
- How: Each request is a grave alert that he answers, in the window whose permission changes; a locked workflow's is raised at the run, for a change its second consent listed. Neither ever makes the change itself: the strict reading, decided.
- Decided in:
  - plan.md, statement 45a.
  - plan.md, statement 23.
  - His answer of 2026-12-25. Asked: The security review: does a locked workflow change a permission its consent listed itself, or only request it? Answered: The strict reading: a locked workflow never changes a permission itself; each change is a grave-alert request.
  - capabilities.json, AE-2.
  - capabilities.json, AE-4.

### RA-3: Turning Start with Windows on or off.

- Who: a proved axHelp, a locked workflow's run.
- How: A locked workflow: a start-up set-up workflow he locks and runs. axHelp: over the secure channel (his words: a protected path), under password protection. The password is the master password of all of axKit, axPass's own. Never an ordinary program. Start with Windows is also listed among the kept command lines, which nobody writes past his answer: how the two answers of one day meet is not his word yet (PR-5 below).
- Decided in:
  - His answer of 2026-12-25. Asked: The reading D40 of the table of capabilities, as he corrected it the same morning: who may change Start with Windows? Answered: A signed and locked workflow, and axHelp over a protected path under password protection; never an ordinary program.
  - His answer of 2026-12-25. Asked: The review of that day's architecture, question 1, asked as the one answer that settles the lock, Start with Windows and the stores: whose password is the master password? Answered: axPass's own, one for all of axKit; each KeePass database keeps its own password.
  - capabilities.json, D40.

### RA-4: Writing past a protected app's secure requests.

- Who: a proved axHelp, a locked workflow's run.
- How: What either adds goes in directly. Everything else that is asked of a protected app waits in that app's secure requests for him. A kept command line apart: a workflow's run step is one, and a workflow that holds one waits for his answer whoever adds it.
- Decided in:
  - His answer of 2026-12-25. Asked: With his answers on the inbox's design: how does a protected app take what is proposed to it? Answered: One shared proposal component inside each protected app; only locked workflows and a proved axHelp bypass it.
  - plan.md, statement 74a.
  - plan.md, statement 48a.

### RA-5: Writing past the standard inbox of an ordinary app, axTask's among them.

- Who: a proved axHelp, a locked workflow's run.
- How: What either adds goes in directly, past the inbox. Every program's change lands in the inbox, whatever box is ticked. Who writes past it is this list, never a setting. A kept command line apart: an action of a list of axTask is one, and nobody writes past his answer there.
- Decided in:
  - plan.md, statement 74.
  - plan.md, statement 48a.
  - capabilities.json, AE-1.
  - capabilities.json, AE-3.

### RA-6: Ending one of axKit's own processes, or a running screen reader.

- Who: a locked workflow's run.
- How: With the privileges the workflow needs, each a grave alert at every run. A workflow that ends the screen reader starts it again. For axHelp it is a possible later row, not decided.
- Decided in:
  - plan.md, statement 9.
  - plan.md, statement 12.
  - plan.md, statement 67.
  - capabilities.json, AE-5.

### RA-7: Reaching what another protected app holds.

- Who: a proved axHelp.
- How: Only by a consent given for that pair, axHelp and that one app, inside the protected app, by his hands; for a secret, with his authentication as well. The consent's design is still to write and is his to review first.
- Decided in:
  - plan.md, statement 76a.
  - SPEC AX-11.25.

### RA-8: Carrying his answer from the inbox to the window that asked.

- Who: the inbox of the main axKit app.
- How: An ordinary alert, a grave alert and a program's own question are each answered from the inbox; a grave alert takes the same special gesture there as in its window, to allow and to deny. The inbox also lists the answers that stand for a session, each of which he can end.
- Decided in:
  - His answer of 2026-12-25. Asked: The inbox's design, question 1: do a program's own questions stand in the inbox? Answered: Listed and answered in the inbox.
  - His answer of 2026-12-25. Asked: The inbox's design, question 2: may a grave alert be answered from the inbox? Answered: Yes, allow and deny, with the same special gesture.
  - His answer of 2026-12-25. Asked: The inbox's design, question 5: does the inbox also list the answers that stand? Answered: Yes, each endable.

### RA-9: Closing a window it opened, by the closing token of that window.

- Who: a proved axHelp, a locked workflow's run.
- How: Only a proved opener gets a closing token for the window it opened: an axKit window, a proved axHelp, a locked workflow's run. A window any other program asked for behaves as one he opened himself, and no program closes it.
- Decided in:
  - His answer of 2026-12-25. Asked: The reading D31 of the table of capabilities, asked again with the review of that day's decisions: who closes a window that was opened at a program's request? Answered: Only a proved opener (an axKit window, a proved axHelp, a locked workflow's run) gets a closing token for the window it opened; any other program's window behaves as one he opened himself.
  - plan.md, statement 67.
  - capabilities.json, D31.

## The proposals

The secure requests. A secure request is what a program asks of a protected app, or a program's change of a kept command line in any app. It waits where he reads it and accepts or refuses, never in the standard inbox. His words of 2026-12-25: "we should bring these things together into a shared framework one for the standard inbox and another for the more secure requests that are ending up in the protected apps". Its name is his to give: his answers on the inbox's design called it the proposals. The standard inbox is the ordinary apps': a program's change in an item window waits there for his approval, axTask first.

- State: decided, not built.
- One component, shared by every protected app: one code and one experience, used inside each protected app, where he reads a request and accepts or refuses.
- The inbox of the main axKit app lists only that a secure request waits, from whom and in which app. It never shows its content. Enter there opens that app's own list.
- Only a locked workflow's run and a proved axHelp write past a protected app's secure requests (the act RA-4), a kept command line apart.
- A kept command line is anything stored that axKit will start again: a shell of axTerminal, a server of axMCP, an Open with program of axFile, an action of a list of axTask, the server program of a chat connection, a workflow's run step, Start with Windows. It is changed only by his hands or by a secure request, and nobody writes past it, neither a proved axHelp nor a locked workflow. Its first start is his hands' alone, and that yes is kept in the protected store. By his answer of the same day every agreement and every permission grant rests there too, in the store's signed record, a plain setting staying in the settings store, so the Permissions form is built after the store in layer d (plan statement 79). "Allow every text a program sends here until this session ends" becomes a grave answer.
- The standard inbox and the secure requests are two frameworks, drawn at one design sitting as one list component with its sources, before the first is built. The gate's side is built in layer b, the inbox's window in layer c, the item windows' standard inbox in layer e.
- Decided in:
  - His answer of 2026-12-25. Asked: With his answers on the inbox's design: how does a protected app take what is proposed to it? Answered: Protected apps share one proposal-handling component, used inside each protected app; the central inbox lists that a proposal waits, from whom and in which app, never its content, and Enter opens that app's proposals.
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 3: is a program's add, remove or rename of a server in axMCP an inbox entry he approves, or his hands' alone? Answered: "it should be in an inbox and as we start scoping all these inboxes we should unify the inbox framework and unify the more serious request inbox whatever it ends up being called. we should bring these things together into a shared framework one for the standard inbox and another for the more secure requests that are ending up in the protected apps."
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 3: is every kept command line changed only by his hands or a secure request, nobody writing past, with axTerminal and axMCP both ordinary and a standing answer to every text a grave answer? Answered: Yes, one rule; axTerminal and axMCP stay ordinary.
  - His answer of 2026-12-25. Asked: The sequencing of that day, pass two, question 1: do all agreements and permission grants, not only a kept command line's yes, rest in the protected store's signed record, so that the Permissions form is built after the store in layer d? Answered: Yes.
  - plan.md, statement 74a.
  - plan.md, statement 48a.
  - plan.md, statement 79.

### Ordinary, with an inbox: axTask

- State: decided, not built.
- An ordinary app with the standard inbox: a program's change to a task list waits there for his approval.
- Decided in:
  - plan.md, statement 73.
  - plan.md, statement 74.
  - A design he reviewed, 2026-12-25. His answers on the inbox's design name axTask's inbox as the model of how a request waits, and the analysis of the two kinds of app, which he answered that day, lists axTask among the ordinary apps.

### Ordinary, with an inbox: axTemplate

- State: decided, not built.
- An ordinary app with the standard inbox until it folds into axPass: a program's change of a template waits there for his approval, and needs Run commands as well.
- Decided in:
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 1: until the merge into axPass, does axTemplate become a protected app of its own at the gate of layer a? Answered: Ordinary until the merge.
  - plan.md, statement 33.
  - capabilities.json, D20.
  - capabilities.json, D30.

## Proposed and under analysis, not decided

What is proposed and under analysis, what he was asked and has not answered, and what is the assistant's reading where two of his answers meet. Nothing here is decided, and nothing here is read as a decision anywhere: each entry waits for his word, and he may take it back.

### PR-1, not decided: A query language of axPass, by which axTemplate, axAutomate and axHelp ask for a password's value only at the moment it is needed, so that a secret of axPass is never copied or kept in a second place.

- State: proposed, under analysis.
- How: Each request would raise an alert stronger than a grave alert: Shift held and three Enters, with a sound of its own.
- May he take it back: Yes. It is to be designed and analysed for security first, and he may revoke it then. It needs to be handled with extreme care.
- Said in:
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 3: how does a secret reach a template? Answered: Secrets of axPass are never duplicated or stored in several places; axTemplate, axAutomate and axHelp request a password's value with the same query language only at the moment needed; even their request raises an alert stronger than grave, Shift plus three Enters, with its own sound.
  - His answer of 2026-12-25. Asked: The same morning, on that query language of axPass. Answered: "we can consider whether to revoke that axPass query language in the future once it is designed and analyzed for security; not sure how best to handle it; it needs to be handled with extreme care."

### PR-2, not decided: The moment the one master password is asked, and how fine what is private is. Whether an app starts and works freely and asks for the password only at the moment he asks it for something marked private, as Windows asks at Run as administrator, with an answer for this once or for the session. Whether a template or a database is switched between private and plain, sealed and opened when he applies the change. Whether what is private is a whole app or the items and operations he marks. And with these, what locks the store again.

- State: proposed, under analysis.
- How: Under analysis at his request. He was asked whether one unlock serves all of axKit, and answered with a thought and the ask for an analysis, not with a decision. Decided and unchanged: one master password for all of axKit, the protected store in layer d, its own sealed format and the export. The assistant's note, no word of his: a prompt at the moment of use reaches what a protected app is (plan statement 75 sorts whole apps) and the consent between the protected apps (plan statement 76a), and the analysis says how. "A store locks when axPass locks" stood in plan statement 79 before.
- May he take it back: It is no decision. Nothing of the unlock is built, and no sentence says when the password is asked, before the analysis is read and he has answered.
- Said in:
  - His answer of 2026-12-25. Asked: The sequencing of that day, pass one, question 2: does one unlock serve all of axKit, each protected app opening only its own store? Answered: "i want a single password to unlock them all, but i am actually thinking i would like to gate that unlock moment until it is needed. i want to be able to use axhelp for instance to ask about documentation and have it do things that are within the permissions and allowances. it would be nice to have templates that are convenient and not protected, this could be done in the list of templates with a simple toggle that encrypts and decrypts on the apply button that would save things to disk. i would want these apps to launch and work from the beginning and only if i request them to do something that is marked as private would i want them to ask for the password. this is essentially like windows run as administrator behavior. this would mean that certain operations that axhelp could parse and run would be marked as private or protected and would then request the password and i could allow once or allow for the session. so actually this sounds more like i want a per app password prompt that only triggers at the moment of trying to use something that is marked as protected. can you run an analysis to investigate whether you think this is reasonable and functional?"
  - A design he reviewed, 2026-12-25. The analysis of the two kinds of app, which he asked for: its question 4, what locks the store again, has no recorded answer.

### PR-3, not decided: Whether the windows of axHelp and axAutomate are left out of pictures of the screen, as those of axPass, axClip and the main axKit app are: one rule for every protected app.

- State: proposed, under analysis.
- How: A question he was asked and has not answered. A screenshot that axHelp itself takes of another window is not touched by it.
- May he take it back: It is no decision. Until he answers, the rule is written for the three apps he said it for.
- Said in:
  - A design he reviewed, 2026-12-25. The review of that day's decisions asks it as its question 6, and the analysis of the two kinds of app recommends one rule; no answer of his is recorded.

### PR-4, not decided: What of a protected app's events is made audible outside axKit: ignored, rendered on a path of axKit's own, or handed to an outside program that proved itself a trusted handler.

- State: proposed, under analysis.
- How: He chose to keep a path of its own for a protected app's events and to decide later. Until then no route sends anything of a protected app, and the outside engine's route is after 6.
- May he take it back: It is no decision. Each of the three ends is his to choose.
- Said in:
  - His answer of 2026-12-25. Asked: The event architecture, question 3: what of a protected app goes on a route? Answered: Not sure. "Manage a differentiated path for that info and decide later: either ignore it or have an alternative output rendering path managed within axKit with appropriate security and protections; we might also allow an external program to engage in an authentication protocol to become a trusted handler if they prove the data is handed to them with as much protection as inside axKit, and only at the user's discretion by adding that connection."

### PR-5, not decided: How a locked workflow's run or a proved axHelp changes Start with Windows (the act RA-3), while Start with Windows is a kept command line that nobody writes past.

- State: proposed, under analysis.
- How: The assistant's reading, his to refuse: the change those two askers may make is the secure request of the kept command line rule, which he answers under the master password. Two answers of one day meet here, and no word of his takes either back.
- May he take it back: Yes. It is a reading, written so that the two answers are not read as one decision.
- Said in:
  - His answer of 2026-12-25. Asked: The reading D40 of the table of capabilities, as he corrected it the same morning: who may change Start with Windows? Answered: A signed and locked workflow, and axHelp over a protected path under password protection; never an ordinary program.
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 3, which lists Start with Windows among the kept command lines: is every kept command line changed only by his hands or a secure request, nobody writing past? Answered: Yes, one rule.

### PR-6, not decided: What two of his answers of the morning on axTemplate become while it is an ordinary app: its windows left out of pictures of the screen, and the reading D30 retired.

- State: proposed, under analysis.
- How: The assistant's reading, his to refuse: each was given for a protected axTemplate and takes effect with the fold into axPass. Until then a program's change of a template is as D30 reads it, Edit here and Run commands, into the standard inbox. The third answer of that morning is no part of this reading: Insert template leaves the other apps' menus in layer a by his own yes, given after "Ordinary until the merge" (decided, not built; plan statement 75 and layer a).
- May he take it back: Yes. He may want either of the two earlier.
- Said in:
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 1: should axTemplate become a protected app held to axClip's standards, which retires D30? Answered: Protected, like axClip; D30 retired.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 4: does Insert template stay in the eight other apps? Answered: Removed from the other eight apps; templates are put in only through axTemplate's own launcher.
  - His answer of 2026-12-25. Asked: The sequencing of that day, pass one, question 1: does Insert template leave the other eight apps in layer a, though axTemplate stays ordinary until the merge? Answered: Yes.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 5: are its windows left out of pictures of the screen? Answered: Yes.
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 1, asked after those three: until the merge into axPass, does axTemplate become a protected app of its own? Answered: Ordinary until the merge.

### PR-7, not decided: Three rules of the one app that axTemplate and axPass become: Replace at once never pastes a field of the type password; a password goes in by a key of its own, only into a field that says it is a password field; and a database has two opt-ins, one for the search key and one for Replace at once, each off at first.

- State: proposed, under analysis.
- How: Questions he was asked and has not answered. His earlier answer that a secret named in a template is filled in at his own Enter meets the second of them, which says that Enter never puts in a password.
- May he take it back: They are no decisions. The fold is designed first, for his review, and built after phase 4.
- Said in:
  - A design he reviewed, 2026-12-25. The analysis of axTemplate and axPass as one app, which he read and answered in its first question (the merge waits for the protected store, design first); its questions 2, 3 and 4 have no recorded answer. Where that analysis assumes that KeePassXC's program stays, his earlier word replaces it: axKit's own handling of the KeePass format takes its place after phase 4.

### PR-8, not decided: How a secure request is answered: read whole with the asking program's full path, one at a time and never as a selection, by the grave alert's gesture; and a kept command line that a program proposed says so in its row for good.

- State: proposed, under analysis.
- How: The words of the analyses he asked for. His answer took up the rule (his hands or a secure request, nobody writing past); the gesture, one at a time and the lasting mark are not his words.
- May he take it back: Yes. They are drawn at the design sitting of the two inboxes, for his review.
- Said in:
  - A design he reviewed, 2026-12-25. The analysis of whether axMCP should be a protected app, and the analysis of the two kinds of app, both asked for by him that day.

### PR-9, not decided: Two additions for a server of axMCP: the consent before a start says where the definition came from, a folder's own file among them; and an agreement to start a server counts for one client alone, so that a model given that server asks again.

- State: proposed, under analysis.
- How: Proposed by the analysis he asked for; its third question, whether an agreement counts for one client alone, has no recorded answer.
- May he take it back: They are no decisions.
- Said in:
  - A design he reviewed, 2026-12-25. The analysis of whether axMCP should be a protected app, section 4 and question 3.
