# The table of trust

Written by `tools/trust.ps1` from `docs/axKit/trust.json`; never edit it by hand. `tests/AxKit.Tests/TrustTests`
holds SPEC AX-11.25, plan statement 75, the flags of `docs/axKit/capabilities.json` and the code's sensitive apps
to the file, and every decision it names to the document that holds it.

## In short

- Protected apps, built: axPass, axClip.
- Protected apps, decided and not built: axHelp, axAutomate, the main axKit app, axTemplate.
- His decision pending: none.
- Not protected, by a decision: axChatLocal (left the list), axTask (ordinary, with an inbox).
- Proved askers, each decided and not built until the secure channel is built: a proved axHelp, a locked workflow's run, the inbox of the main axKit app.
- The secure channel: decided, not built, in 7 parts.
- Acts kept for proved askers: 8.
- Proposals to a protected app: decided, not built. Ordinary apps with an inbox: axTask, axMCP.
- Proposed and under analysis, not decided: 1.

## What the states mean

- built: The code treats the app so today: it is a sensitive app of mcp.md MC-4.6 (Dispatch.App.Sensitive), whose door of axKit Tools opens only by his own command in its window. The door that never opens comes with the gate of phase 3's layer a (plan statement 90).
- decided, not built: Decided by the maintainer and written here; the code does not do it yet. Until it is built, nothing of it holds and nothing is weaker than today (plan statement 90).
- proposed, under analysis: Not decided. A design to analyse, which he may take back once it is designed and analysed for security. Nothing of it is built, and no other entry of this table rests on it. Only the list of what is proposed has this state.

## The protected apps

A protected app's window answers no program. Ask cannot be turned on there, by the key, a form, a stored value or any asker. The window is on no list, takes no request and raises no alert. It has no Permissions form and no role. No program starts it or hands it a file, and no step of a workflow reaches it. Its window is left out of pictures of the screen. It says in one sentence what this does not protect against: a program running as him reads an unlocked app.

- Decided in:
  - plan.md, statement 76.
  - plan.md, statement 88.
  - SPEC AX-11.25.
  - SPEC AX-11.14.

### Protected: axPass

- State: built.
- Holds: Passwords: the entries of a KeePass database while the master password holds it open.
- Decided in:
  - plan.md, statement 75.
  - SPEC AX-11.25.
  - capabilities.json, D8.

### Protected: axClip

- State: built.
- Holds: The clipboard's history, which can hold a password, in memory alone.
- Decided in:
  - plan.md, statement 75.
  - SPEC AX-11.25.
  - capabilities.json, D8.

### Protected: axHelp

- State: decided, not built.
- Holds: His conversation with the assistant and a screenshot he took into it.
- Note: In code an ordinary app today. It joins the code's list before the gate of layer a ships, in the same change that takes axChatLocal out (plan statement 91).
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 91.
  - SPEC AX-11.25.
  - capabilities.json, D8.

### Protected: axAutomate

- State: decided, not built.
- Holds: His workflows, their consents and their locks: what a locked workflow may do in his windows.
- Note: In code an ordinary app today, and an item window. As a protected app it leaves the item windows whose changes go to the inbox; what is proposed to it waits in its own proposals.
- Decided in:
  - His answer of 2026-12-25. Asked: With his answers on the inbox's design: does axAutomate become a protected app too? Answered: Yes.

### Protected: the main axKit app

- State: decided, not built.
- Not an app of the bundle yet.
- Holds: The inbox of every window's requests, and the permissions, the settings and the management of all of axKit.
- Note: It is built in phase 3, view by view, the inbox first (his answer to question 6 of the same design).
- Decided in:
  - His answer of 2026-12-25. Asked: The inbox's design, question 4: is the axKit app closed to every program? Answered: Closed to every program, left out of pictures of the screen, and protected, with axClip, axPass and axHelp.

### Protected: axTemplate

- State: decided, not built.
- Holds: His templates, which will hold addresses and other important things.
- Note: In code an ordinary app today, and an item window. Protected like axClip. Decided with it: its templates go into the encrypted protected store of phase 4, which axPass's master password unlocks; Insert template leaves the other eight apps, so that a template is put in only through axTemplate's own launcher; its windows are left out of pictures of the screen; the reading D30 of the table of capabilities, a program's change of a template under Edit here and Run commands, is retired; and a secret is named in a template by a mark and filled in at his own Enter, after phase 4.
- Decided in:
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 1: should axTemplate become a protected app held to axClip's standards, which retires D30? Answered: Protected, like axClip; D30 retired.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 2: where are its templates kept? Answered: In the encrypted protected store of phase 4, unlocked by axPass's master password; not plain files in Documents.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 4: does Insert template stay in the eight other apps? Answered: Removed from the other eight apps; templates are put in only through axTemplate's own launcher.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 5: are its windows left out of pictures of the screen? Answered: Yes.

### Not protected: axChatLocal

- Why: left the list.
- A chat app under the permissions, treated as axChatCloud is in every rule (his choice of 2026-12-24, against the recommendation). A cloud agent he gives Read in that window reads the local conversation.
- In code: still a sensitive app today.
- Note: The code still treats it as a sensitive app. It leaves the code's list before the gate of layer a ships (plan statement 91).
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 91.
  - SPEC AX-11.25.

### Not protected: axTask

- Why: ordinary, with an inbox.
- An ordinary app under the permissions. A program's change waits in its inbox for his approval.
- Decided in:
  - His answer of 2026-12-25. Asked: Whether axTask is a protected app. Answered: Not protected: an ordinary app, with its inbox.
  - plan.md, statement 73.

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
- Otherwise: Still a program, judged by each window's permissions like any other; Ask off refuses it. Until axHelp is local (phase 4), what its conversation's Claude Code asks is an outside program's request.
- May do, past a program:
  - RA-1: Answering a command's own question beforehand.
  - RA-2: Requesting a change of a permission, the request that he turn Ask on among them.
  - RA-3: Turning Start with Windows on or off.
  - RA-4: Writing past a protected app's proposals.
  - RA-5: Writing past the inbox of an ordinary app, axTask's among them.
  - RA-7: Reaching what another protected app holds.
- Decided in:
  - plan.md, statement 8.
  - plan.md, statement 10a.
  - SPEC AX-11.17.
  - capabilities.json, D2.

### Asker: a locked workflow's run

- State: decided, not built.
- Proved by: The secure channel, in the role of a run, which says: this is axAutomate, playing a run his hands started. And the workflow's signed lock, which the window verifies against the workflow's content as it is. A proved run of a workflow that is not locked gets nothing.
- Otherwise: A workflow that is not locked is a program and acts only in the windows its own run started, never in his open windows.
- May do, past a program:
  - RA-1: Answering a command's own question beforehand.
  - RA-2: Requesting a change of a permission, the request that he turn Ask on among them.
  - RA-3: Turning Start with Windows on or off.
  - RA-4: Writing past a protected app's proposals.
  - RA-5: Writing past the inbox of an ordinary app, axTask's among them.
  - RA-6: Ending one of axKit's own processes, or a running screen reader.
- Decided in:
  - plan.md, statement 9.
  - plan.md, statement 12.
  - plan.md, statement 13.
  - SPEC AX-11.27.
  - capabilities.json, D7.

### Asker: the inbox of the main axKit app

- State: decided, not built.
- Proved by: The secure channel, in a third role, the inbox. Only the inbox's own code gives that proof, for an answer his own key gave in the inbox's window in that turn. It ships all at once, an allow from the inbox with everything else.
- Otherwise: It is no asker of a program's. It asks no window to do anything of a program's: it carries his hands from the inbox to the window that asked.
- May do, past a program:
  - RA-8: Carrying his answer from the inbox to the window that asked.
- Decided in:
  - His answer of 2026-12-25. Asked: The inbox's design, question 3: may the inbox carry his answer to another window, as a third proved role of the handshake? Answered: Yes, a third proved role, all at once: allow from the inbox ships together with everything, not split between two layers.

## The secure channel

The handshake by which a window knows a proved asker, and the asker knows the window. It runs on the window's existing pipe; a connection that does not begin with the proof is a program's, exactly as today. It is built and tested with the gate of layer a.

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

What a proved asker may do that an ordinary program may not. Each works only with its proof, once the secure channel is built and tested. A program that asks for one is refused or asked as any program is.

### RA-1: Answering a command's own question beforehand.

- Who: a proved axHelp, a locked workflow's run.
- How: Over the trusted path alone. It is the one policy for every exception of this kind; no outside door carries an answer given beforehand.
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
- How: A locked workflow: a start-up set-up workflow he locks and runs. axHelp: over a protected path, under password protection. Never an ordinary program.
- Decided in:
  - His answer of 2026-12-25. Asked: The reading D40 of the table of capabilities, as he corrected it the same morning: who may change Start with Windows? Answered: A signed and locked workflow, and axHelp over a protected path under password protection; never an ordinary program.

### RA-4: Writing past a protected app's proposals.

- Who: a proved axHelp, a locked workflow's run.
- How: What either adds goes in directly. Everything else that is proposed to a protected app waits in that app's proposals for him.
- Decided in:
  - His answer of 2026-12-25. Asked: With his answers on the inbox's design: how does a protected app take what is proposed to it? Answered: One shared proposal component inside each protected app; only locked workflows and a proved axHelp bypass it.

### RA-5: Writing past the inbox of an ordinary app, axTask's among them.

- Who: a proved axHelp, a locked workflow's run.
- How: What either adds goes in directly, past the inbox. Every program's change lands in the inbox, whatever box is ticked. Who writes past it is this list, never a setting.
- Decided in:
  - plan.md, statement 74.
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

## The proposals

What is proposed to a protected app waits inside that app, where he reads it and accepts or refuses, as a workflow's additions wait in axTask's inbox.

- State: decided, not built.
- One proposal component, shared by every protected app: one code and one experience, used inside each protected app.
- The inbox of the main axKit app lists only that a proposal waits, from whom and in which app. It never shows the proposal's content. Enter there opens that app's proposals.
- Only a locked workflow's run and a proved axHelp write past it (the act RA-4).
- Decided in:
  - His answer of 2026-12-25. Asked: With his answers on the inbox's design: how does a protected app take what is proposed to it? Answered: Protected apps share one proposal-handling component, used inside each protected app; the central inbox lists that a proposal waits, from whom and in which app, never its content, and Enter opens that app's proposals.

### Ordinary, with an inbox: axTask

- State: decided, not built.
- An ordinary app with an inbox: a program's change to a task list waits there for his approval.
- Decided in:
  - His answer of 2026-12-25. Asked: Whether axTask is a protected app. Answered: Not protected: an ordinary app, with its inbox.
  - plan.md, statement 73.
  - plan.md, statement 74.

### Ordinary, with an inbox: axMCP

- State: decided, not built.
- An ordinary app with an inbox: a program's change to its list of servers waits there for his approval.
- Decided in:
  - plan.md, statement 74.
  - capabilities.json, D20.

## Proposed and under analysis, not decided

What is proposed and under analysis. Nothing here is decided, and nothing here is read as a decision anywhere: each entry is a design to analyse, which he may take back after the analysis.

### PR-1, not decided: A query language of axPass, by which axTemplate, axAutomate and axHelp ask for a password's value only at the moment it is needed, so that a secret of axPass is never copied or kept in a second place.

- State: proposed, under analysis.
- How: Each request would raise an alert stronger than a grave alert: Shift held and three Enters, with a sound of its own.
- May he take it back: Yes. It is to be designed and analysed for security first, and he may revoke it then. It needs to be handled with extreme care.
- Said in:
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 3: how does a secret reach a template? Answered: Secrets of axPass are never duplicated or stored in several places; axTemplate, axAutomate and axHelp request a password's value with the same query language only at the moment needed; even their request raises an alert stronger than grave, Shift plus three Enters, with its own sound.
  - His answer of 2026-12-25. Asked: The same morning, on that query language of axPass. Answered: "we can consider whether to revoke that axPass query language in the future once it is designed and analyzed for security; not sure how best to handle it; it needs to be handled with extreme care."
