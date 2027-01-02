# The table of trust

Written by `tools/trust.ps1` from `docs/axKit/trust.json`; never edit it by hand. `tests/AxKit.Tests/TrustTests`
holds SPEC AX-11.25, plan statement 75, the flags of `docs/axKit/capabilities.json` and the code's sensitive apps
to the file, and every decision it names to the document that holds it.

## In short

- Protected apps, built: axPass, axClipboard.
- Protected apps, decided and not built: axHelp, axWorkflow, axAI, axInbox, axNetwork, axSettings.
- His decision pending: none.
- Not protected, by a decision: axChatLocal (ordinary by the answer of 2026-12-24, and closed in code until it joins axAI), axList (ordinary), axTemplate (ordinary until it joins axVault), axTerminal (ordinary, under the kept command line rule), axMCP (ordinary until it joins axAI, under the kept command line rule).
- Stored data, one unit, the database, encrypted or not, locked or unlocked: decided, not built, in 12 parts.
- Proved askers, each decided and not built until the secure channel is built: a proved axHelp, a locked workflow's run, axInbox, an axKit window.
- The secure channel: decided, not built, in 7 parts.
- Acts kept for proved askers: 8.
- Proposals to a protected app: decided, not built. Ordinary apps with an inbox: axList, axTemplate.
- Proposed and under analysis, not decided: 1.

## What the states mean

- built: The code treats the app so today: it is a sensitive app of mcp.md MC-4.6 (Dispatch.App.Sensitive), whose door of axKit Tools opens only by his own command in its window. The door that never opens comes with the gate of phase 3's layer a (plan statement 90), and the protected store with layer d (plan statement 79).
- decided, not built: Decided by the maintainer and written here; the code does not do it yet. Until it is built, nothing of it holds and nothing is weaker than today (plan statement 90).
- proposed, under analysis: Not decided. A design to analyse, which he may take back once it is designed and analysed for security; or a question he was asked and has not answered; or a reading of the assistant's where two of his answers meet. Nothing of it is built, and no other entry of this table rests on it. Only the list of what is proposed has this state.

## The protected apps

One fact sorts an app: whether what it holds is a secret. A protected app holds secrets; every other app is ordinary. An app is protected exactly when its data class is secret, one fact (his answer of the night of 2026-12-25), and a test holds the two as one set, with one exception: axChatLocal, whose class is secret, stays closed as a sensitive app, as it is today, until it joins axAI (the assistant's, 2026-12-31, the maintainer's to change). Protected names the kind of app and nothing else: no item, folder or database is called protected, private or secret. The protected apps are the canon's rule 11: axAI, axClipboard, axHelp, axInbox, axNetwork, axSettings, axVault and axWorkflow; axPass stands below for axVault and axChatCloud, axChatLocal and axMCP among the ordinary until each joins at layer e. A protected app's window is always closed to programs, for good: it answers no program, and what may reach into one is named by that rule alone. Ask cannot be turned on there, by the key, a form, a stored value or any asker. The window is on no list, takes no request of a program's and raises no alert. It has no Permissions form and no role. No program starts it or hands it a file, and no step of a workflow reaches it. What it keeps rests in encrypted databases of the protected store (decided on 2026-12-25 for layer d, not built; axClipboard keeps nothing on the drive). It starts and works without the password, which is asked only after the user's own key, in the app they are in. An unlocked database is read by the user's hands in its own window, and by axHelp, after the password typed in axHelp; it is changed by the user's hands in its own window and by nothing else (Stored data, below). Its window is left out of pictures of the screen: one rule for the kind. Its events leave axKit by no route, the user's own speech program included, and where axKit does without a screen reader axKit's own voice speaks them; a setting, off at first, lets its text go to no other program while that voice is on (2026-12-31; decided, not built, after 6; SPEC AX-7.17 and AX-11.25. What of it might be heard outside axKit stood as PR-4 among what is proposed; the id is not used again). It says in one sentence what this does not protect against: a program running as the user reads an unlocked app. Until its content is sealed, that sentence says so too (his yes of the night of 2026-12-25): "axWorkflow is protected: closed to programs. Its workflows are not encrypted yet." Its pipe is served for a proved role alone, each role with a closed list of what it may ask; every other connection is answered nothing, the same in every state, so that nothing tells locked from unlocked. An ordinary app keeps one file, plain or encrypted, or a shared format as it is (canon rule 7); its window shows in pictures; axKit Tools see it under the seven permissions, Ask off until the user turns it on; and a program's change in it goes in at once under the window's permission, said, logged and taken back by Ctrl+Z (canon rule 6). While an encrypted database is unlocked and open in an ordinary app's window, that window is closed to programs whole: the word for it is that the window is in use (Stored data, below). What is dangerous in an app because it runs is no third kind: it is one rule for both kinds, the kept command lines (plan statement 48a).

- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 76.
  - plan.md, statement 76a.
  - plan.md, statement 79.
  - plan.md, statement 88.
  - SPEC AX-11.25.
  - SPEC AX-11.14.
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 6, answered that evening (the question's own words then were not recorded): are the windows of axHelp and axWorkflow left out of pictures of the screen, as those of axPass, axClipboard and the main axKit app are, one rule for every protected app? Answered: Yes, one rule for the kind: every protected app's window is left out of pictures of the screen, axHelp and axWorkflow included.
  - His answer of 2026-12-25. Asked: The designs before layer a, the table of trust's columns, question 1, that night: does the data class secret become the one fact that makes an app protected, given to axHelp, axWorkflow and the main app in the change that takes axChatLocal out? Answered: Yes: an app is protected exactly when its data class is secret, one fact; a test holds the two as one set.
  - His answer of 2026-12-25. Asked: The designs before layer a, the table of trust's columns, question 2, that night: from layer a, axHelp and axWorkflow say protected before their content is sealed; does the window's one sentence say that its content is not sealed yet? Answered: Yes: "axWorkflow is protected: closed to programs. Its workflows are not encrypted yet."
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 2: are a protected app's files closed to programs by their path in every window? Answered: "these should be stored in a protected store like keepassxc does and only decrypt them when they are approved. unify the protected apps into a single framework that keeps their data protected so that nothing else can edit them ... do an analysis to try to get consistency across all protected apps and unify this approach so that things can be consolidated into the unified framework for as few classes of apps as possible so that i can just know there are two types of apps and what the differences are"
  - His answer of 2026-12-31. Asked: The inventory's question 9: what are the safety flags of an app that is joined from several? Answered: "The strictest wins, whole app": axAI and axVault are strict as a whole.
  - His answer of 2026-12-31. Asked: After the consistency check: does a program's change to a list wait for an approval, or go in at once under the window's permission? Answered: "At once": the inbox of such changes is dropped.
  - His answer of 2026-12-31. Asked: With NVDA off, how should the protected apps speak: by the program chosen as his speech, with a yes of its own? Answered: "Never, use a voice inside axKit".
  - His answer of 2026-12-31. Asked: While axKit's own voice is on, do the protected apps also stop giving their text to screen readers and to any other program that uses the same hooks of Windows? Answered: "Yes, as a separate setting".

### Protected: axPass

- State: built.
- Holds: Passwords: the entries of a KeePass database while that database's own password holds it open.
- Note: Decided on 2026-12-25 and not built: the one master password of all of axKit is axPass's own, and it unlocks the encrypted databases of the protected store of layer d; a KeePass database keeps its own password. It is asked only after his own key, in the app he is in, never at an app's start. axPass is one app of databases, each encrypted or not. At layer e, inside 6, axPass and axTemplate become axVault, protected as a whole (canon rule 11; 2026-12-31, "Every join in 6"). After 6: axKit's own handling of the KeePass format, in place of KeePassXC's program; until then neither axHelp nor axWorkflow reads a KeePass database. Three rules of the one app the fold makes, his yes to each on the night of 2026-12-25 (they stood as PR-7 among what is proposed; the id is not used again): Replace at once never pastes a field of the type password; a password goes in only by a key of its own, and only into a field that says it is a password field; and each database has two opt-ins, one for the search key and one for Replace at once, both off at first. A template's password goes in by its own key only, and Enter pastes the rest, which settles his earlier answer that a secret named in a template is filled in at his own Enter.
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 79.
  - SPEC AX-11.25.
  - capabilities.json, D8.
  - His answer of 2026-12-25. Asked: The review of that day's architecture, question 1: whose password is the master password once axPass holds several databases, axPass's own or a KeePass database's? Answered: axPass's own, one for all of axKit; each KeePass database keeps its own password.
  - His answer of 2026-12-25. Asked: The sequencing of that day, pass two, question 4, on the order of the fold of axTemplate into axPass and the KeePass handling (the question's own words were not recorded). Answered: The fold before KeePass; KeePass handling and its sizing after 6: "push keepass into the after 6 category of things to consider then".
  - His answer of 2026-12-31. Asked: After the consistency check: which of the joins of the canon are made in release 6? Answered: "Every join in 6", against the recommended three, axPass with axTemplate into axVault among them.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate and axPass as one app, questions 2 to 4, answered that night: does Replace at once never paste a password field; does a password go in only by a key of its own, into a field that says it is a password field; and has a database two opt-ins, each off at first? Answered: Yes to all three; and where it meets his earlier answer on a secret in a template: its own key only, Enter pastes the rest.

### Protected: axClipboard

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
- Holds: The request, axHelp's rules, and the selection or the screenshot the user took into it. Today, until axHelp is local: the user's conversation with Claude Code and a screenshot.
- Note: In code an ordinary app today. It joins the code's list before the gate of layer a ships (plan statement 91); axChatLocal stays on that list until it joins axAI. Local, with no AI, and nothing reaches it: no axKit Tools, no MCP and no API; it hands a request to axAI and gets nothing back (canon rule 4). It adds no MCP server and no other outside thing for now (his words of 2026-12-25; plan statement 8).
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 91.
  - plan.md, statement 8.
  - SPEC AX-11.25.
  - capabilities.json, D8.

### Protected: axWorkflow

- State: decided, not built.
- Holds: His stored workflows and their consents, in an encrypted database of its own: what a locked workflow may do in his windows.
- Note: In code an ordinary app today, and an item window. No program changes a workflow that is there: an AI hands in a draft, which waits in a section of its own, covered by no switch and run by nothing, until the user has read what differs and accepts it (2026-12-31). axWorkflow's MCP names and runs the workflows the user offered to AI, and axHelp runs by name those offered to it; two switches, both off at first (the canon's entry axWorkflow). axKit's own workflows are read-only. The workflows rest in axWorkflow's encrypted database, built on layer d's store, and run unasked after one unlock, for as long as the unlock's type says, the master password typed in axWorkflow. A locked workflow is a workflow that rests there and whose trusted field the user's hands set; their own later save is their consent and keeps it (2026-12-31); no cryptographic signature is made for it, and the user's signing of a workflow, Accept the risks, is another thing: a record in that database of a risk they accepted (2027-01-01). Whoever starts it, a run stays inside the permissions of the windows it acts in (canon rule 4). Commands, scripts and the actions of axList that run a program are axWorkflow's alone, each run in axTerminal, from release 6 on (2026-12-31). A workflow kept as a plain file never runs, the user's own included: it comes in as a draft (2027-01-01). The user may sign one workflow, an accepted risk ("Accept the risks", 2027-01-01): its steps then run with no question, a command line among them, which can do anything the user can do. Each signing lists every step that would ask with what could go wrong, and takes the master password; it ends with any change of the steps or as the user takes it back, has no time limit, counts only when the user starts the workflow, covers a step with a text filled in only by an agreement of its own, and never covers ending the screen reader, ending a process of axKit's or deleting for good. No workflow reads another encrypted database, unlocked or not: a step that needs a secret value stops, and the user puts it in with axVault's own key (2026-12-31).
- Decided in:
  - His answer of 2026-12-25. Asked: With his answers on the inbox's design (the question's own words were not recorded): axWorkflow becomes a protected app too. Answered: Yes.
  - His answer of 2026-12-31. Asked: After the consistency check: does a stored or locked workflow go past a window's permissions? Answered: "Stay inside them": the axHelp app is the only exception.
  - His answer of 2026-12-31. Asked: Do the commands of axWorkflow run in axTerminal from release 6 on, and may an AI change a workflow or only hand in a draft? Answered: "i agree with both of your recommendations": every command runs in axTerminal; an AI hands in a draft alone.
  - His answer of 2026-12-31. Asked: Is axUtilities helper functions alone, and are commands, scripts and axList's program actions axWorkflow's alone? Answered: "yes i completely agree with that split. axutilities is just helper functions and does not run any network or ai code as a vontract. a utility can be called by a workflow or ai, but does not extend its capabilities"
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 5: may a plain file still run as a workflow, unlocked and on a desktop of its own, a lock existing only inside the store? Answered: (Replaced on 2027-01-01, next.) Yes: a plain JSON workflow runs unlocked, acting only in its own run's windows; only a workflow in the store can be locked, and only a locked one acts in his open windows.
  - His answer of 2027-01-01. Asked: May a workflow kept as a plain file run? Answered: Never: it comes into axWorkflow as a draft.
  - His answer of 2027-01-01. Asked: May the user sign one workflow as an accepted risk, so that its steps run without asking, and how far does that reach? Answered: Yes, with the master password at every signing: for that one workflow until any step changes, only when the user starts it, a step with a text filled in by an agreement of its own, and never the steps that take the special gesture.
  - His answer of 2026-12-25. Asked: The analysis of axPass's model, question 3: do stored workflows and the yes of each kept command line rest in encrypted databases, with no signing: a stored workflow runs after the session's unlock in axWorkflow, and a line that cannot be checked asks him in place of starting? Answered: Agreed: "treat these as workflows locked in protected private workflow store"; the signed lock is dropped.
  - plan.md, statement 12.
  - plan.md, statement 75.
  - plan.md, statement 79.

### Protected: axAI

- State: decided, not built.
- Not an app of the bundle yet.
- Holds: Every conversation with an AI, and every AI's grants: which AI has which tools.
- Note: axChatCloud, axChatLocal and axMCP become axAI at layer e, connected and protected as a whole. No program ever reads or controls it: only the user's own keys and axHelp's one-way send put a request into it. It promises of no conversation that it stays on this computer, a local model's included (canon rule 3); what an outside AI's program keeps in files of its own is not axKit's to seal, and axAI says so. Kept local conversations rest in an encrypted database, never as plain files. The MCP servers and the grants are two one-page forms of it; a server's starting line stays a kept command line (plan statement 48a). An AI needs axAI's grant and the window's permission, the stricter winning (canon rule 8).
- Decided in:
  - His answer of 2026-12-31. Asked: Is axAI closed to every program for good, as axPass is? Answered: "Closed for good". It takes the place of the answer of 2026-12-24 that the local chat is an ordinary app, once axAI is one app.
  - His answer of 2026-12-31. Asked: Is an AI's right to act set in axAI alone, or also by the window it acts in? Answered: "please make both need to be open"; an AI started elsewhere meets the window's permissions alone.
  - SPEC AX-11.25.

### Protected: axInbox

- State: decided, not built.
- Not an app of the bundle yet.
- Holds: The requests of programs that wait in every window of axKit, and the answers the user gives them there.
- Note: Its first form is of 6: the list of those requests, the gate's side in layer b and the window in layer c after the run key. Protected, since it carries answers (SPEC AX-11.24).
- Decided in:
  - His answer of 2026-12-31. Asked: After the consistency check: are small first forms of axInbox, axSettings, axNetwork and axUtilities built in 6? Answered: "All four, small"; axInbox and axSettings closed to all programs.
  - His answer of 2026-12-25. Asked: The inbox's design, question 4: is the axKit app closed to every program? Answered: Closed to every program, left out of pictures of the screen, and protected, with axClipboard, axPass and axHelp.
  - His answer of 2026-12-25. Asked: The review of that day's architecture, question 2: may the inbox's window be built in layer c, right after the run key, with its gate side built and tested in layer b? Answered: The window in layer c after the run key, its gate side in layer b; "all at once" kept in full.
  - SPEC AX-11.24.

### Protected: axNetwork

- State: decided, not built.
- Not an app of the bundle yet.
- Holds: Which connections the user opened, and what crossed each of them.
- Note: Its first form is of 6: the connections, the updates, the programs to install, the reports that waited and the AI models. It is connected and protected, as axAI is. What it keeps of the opened connections is encrypted, and after a restart the master password is asked before one can be used.
- Decided in:
  - His answer of 2027-01-01. Asked: Asked that day (the question's own words were not recorded): is axNetwork an ordinary app or a protected one? Answered: Protected.
  - His answer of 2027-01-01. Asked: Asked that day (the question's own words were not recorded): is what axNetwork keeps of the opened connections a plain file or encrypted? Answered: Encrypted; after a restart the master password is asked before a connection can be used.
  - plan.md, statement 75.
  - SPEC AX-11.25.

### Protected: axSettings

- State: decided, not built.
- Not an app of the bundle yet.
- Holds: The encrypted record of the permissions and the agreements the user gave, the yes of each kept command line among them.
- Note: Its first form is of 6, in layer d: the forms of Settings and Permissions, and that record. axProcess joins it at layer e. An axKit window asks it over the proved connection for the agreements, for the permission grants, and whether an exact kept command line is approved, the three questions of the handshake's fourth role (D-322, D-714; plan statement 48a; the act RA-11).
- Decided in:
  - His answer of 2026-12-31. Asked: After the consistency check: are small first forms of axInbox, axSettings, axNetwork and axUtilities built in 6? Answered: "All four, small"; axSettings has Settings, Permissions and the encrypted record of permissions given; axInbox and axSettings closed to all programs.
  - SPEC AX-11.25.

### Not protected: axChatLocal

- Why: ordinary by the answer of 2026-12-24, and closed in code until it joins axAI.
- A chat app that stays closed to programs as the code has it today, until it, axChatCloud and axMCP become axAI at layer e, which is protected. The step that was to open it at layer a (his choice of 2026-12-24) is dropped, since axAI is closed for good (2026-12-31).
- In code: still a sensitive app today.
- Note: The code treats it as a sensitive app, and it stays on the code's list until axAI takes its place (plan statement 75). A connection to a local model is not trusted (his words: "it is running a model that cannot be trusted"). A cloud conversation cannot be encrypted: Claude Code keeps it in its own files.
- Decided in:
  - plan.md, statement 75.
  - plan.md, statement 91.
  - plan.md, statement 79.
  - SPEC AX-11.25.

### Not protected: axList

- Why: ordinary.
- An ordinary app under the permissions. A program's change goes in at once under the window's permission (canon rule 6). An action of a list is a kept command line (plan statement 48a), and one that runs a program becomes axWorkflow's (decided 2026-12-31, not built).
- Note: Decided on the evening of 2026-12-25 and not built: a list may be an encrypted database, a sealed list. Programs have the full API on the plain lists. A sealed list is invisible to them: no name and no count. While one is unlocked and open in a window, that window is closed to programs whole. Built in layer e. Whether a new list starts plain or encrypted is a setting of axList, and the New list form shows the choice (his answer of the night of that day); it starts plain, and the setting changes that (2026-12-31, "Plain").
- Decided in:
  - His answer of 2026-12-25. Asked: Asked that night (the question's own words were not recorded): does a new list of axList start plain or encrypted? Answered: It is an axList setting; the New list form shows the choice.
  - His answer of 2026-12-31. Asked: When you make a new list in axList, should it start plain or encrypted? Answered: "Plain".
  - plan.md, statement 73.
  - plan.md, statement 75.
  - His answer of 2026-12-25. Asked: The analysis of axPass's model, question 4: may an ordinary app keep encrypted databases too (axList's lists, axChat's local conversations), its window closed to programs while one is unlocked in it, built at layer e? Answered: Yes, ordinary apps too; two kinds of app stay.
  - A design he reviewed, 2026-12-25. The analysis of the two kinds of app, which he asked for and answered that day, lists axList among the ordinary apps. No answer of his to a question whether axList is protected was recorded.

### Not protected: axTemplate

- Why: ordinary until it joins axVault.
- An ordinary app under the permissions until it and axPass become axVault at layer e; its templates stay plain files until then. A program's change of a template goes in at once under the window's permission (canon rule 6).
- Note: His answer of the morning of 2026-12-25, protected like axClipboard, is taken back until the join by a later answer, given twice against the recommendation. With the join its templates become databases of axVault, each encrypted or not: one that is not encrypted works from sign-in with no password, and an encrypted one gives no rows until it is unlocked. The join does not wait for the KeePass format, which is after 6. Decided by his yes of 2026-12-25 and not built: Insert template leaves the other apps' menus in layer a, and a template is put in through axTemplate's own launcher and keys. His two other answers of that morning take effect only at the join, by his yes of 2026-12-25: its windows left out of pictures of the screen, and the reading D30 retired. Until then a program's change of a template is as D30 reads it, Edit here and Run commands.
- Decided in:
  - His answer of 2026-12-25. Asked: Asked that evening, where the assistant's reading stood (the question's own words were not recorded): do his two answers on a protected axTemplate, its windows left out of pictures of the screen and the reading D30 retired, take effect only at the fold into axPass? Answered: Yes.
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 1: until the merge into axPass, does axTemplate become a protected app of its own at the gate of layer a? Answered: Ordinary until the merge.
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 2: is axTemplate protected from the gate of layer a, its templates in the store once the store exists? Answered: Ordinary until the merge, a second time: its templates stay plain files until it folds into axPass after phase 4.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate and axPass as one app: what becomes of axTemplate? Answered: axTemplate folds into axPass, the name axPass; the merge waits for the protected store, design first. (The name is axVault since the canon of 2026-12-30, and the time layer e since 2026-12-31.)
  - plan.md, statement 75.

### Not protected: axTerminal

- Why: ordinary, under the kept command line rule.
- An ordinary app under the permissions, and a connected one: the shell's commands reach what they reach (canon rule 1). The commands of axWorkflow run in it (2026-12-31). What is dangerous in it is what runs, and a shell is a kept command line: changed only by his hands or by a secure request that nobody writes past (plan statement 48a).
- Note: His question of that day, whether axTerminal is a protected app for its blast radius, was answered by the analysis he asked for: protected answers secrecy, and axTerminal is where agents work.
- Decided in:
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 3: is every kept command line changed only by his hands or a secure request, nobody writing past, with axTerminal and axMCP both ordinary and a standing answer to every text a grave answer? Answered: Yes, one rule; axTerminal and axMCP stay ordinary.
  - plan.md, statement 48a.
  - plan.md, statement 75.

### Not protected: axMCP

- Why: ordinary until it joins axAI, under the kept command line rule.
- An ordinary app under the permissions until it becomes two one-page forms of axAI at layer e, which is protected. A server is a kept command line, there and here: a program's add, change or removal of one is a secure request that nobody writes past (plan statement 48a), and in axAI, which no program reaches, the user's hands' alone.
- Note: His question of that day, whether axMCP should be a protected app, was answered "Analysis first" and then by his answer on the analysis. Two additions of that analysis, his yes to both on the night of 2026-12-25, decided and not built (they stood as PR-9 among what is proposed; the id is not used again): the question before a server's start says where its definition came from, a folder's own file among them; and an agreement to start a server counts for one client alone, so that a model given that server asks again.
- Decided in:
  - His answer of 2026-12-25. Asked: The analysis of whether axMCP should be a protected app, section 4 and question 3, answered that night: does the start question say where a server's definition came from, and does an agreement to start a server count for one client alone? Answered: Yes to both.
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 3: is every kept command line changed only by his hands or a secure request, nobody writing past, with axTerminal and axMCP both ordinary and a standing answer to every text a grave answer? Answered: Yes, one rule; axTerminal and axMCP stay ordinary.
  - plan.md, statement 48a.
  - plan.md, statement 75.

## Stored data

Stored data has one unit, the database: in axPass, and in any app that keeps one. A database is a set of items in one file. It is encrypted or it is not, and an encrypted one is locked or unlocked. Nothing else has a state. His words of the evening of 2026-12-25, refusing three states of an item: "a database can be encrypted or not ... my simple mind is thinking we just lock or unlock the database". The analysis he asked for found that the model holds, and he answered its four questions yes. Where an earlier entry of that day said plain, locked and private as three states of an item, or a mark on an item, this stands.

- State: decided, not built.
- The database is the only unit. No folder and no item has a state, and there is no third state: finer control is another database. A database that is not encrypted is a plain file, which any program with file tools reads, and changes while no window holds it. Locked, an encrypted database is read by nothing, no program and no app of axKit, and tells no names and no count. A field of the type password inside a database stays hidden everywhere: that is the field's type in code (axPass PW-6.2), no mark he sets.
- While an encrypted database is unlocked, axHelp may read it, only after his password is typed in axHelp, for as long as the unlock's type says (the act RA-10; the part unlock-types, below). No workflow reads one (2026-12-31). Only his own hands change it, in its own app's window. Nothing else reaches it, ever: no tool of axKit Tools and no other app. A password field stays hidden from axHelp's text. axHelp opens the sealed file itself, read-only, with the password typed in axHelp, and needs no other window for it. In the record of a call that read carries a consent of its own kind, named for the password and not the consent of a session, so that the log tells the two apart (his answers of the night of 2026-12-25).
- The one master password is asked only after his own key, in the app he is in, at the moment he opens something encrypted: never at an app's start, and never at a program's request. A password question that arrives by itself is not axKit's. Each program that opens an encrypted database asks for itself, and holds the key in memory for as long as the unlock's type says.
- Every unlock has a type, which he picks before he types the password: for this operation, which serves axWorkflow, axHelp and the insert and replace keys; for the session, until Windows locks or sleeps, he signs out, or his Lock command; or one of a few timed choices. A request of axHelp's or axWorkflow's names the type it asks for, and his password grants it. The timed choices are a setting of axKit and of each app; defaults for each level of asker are his idea for later. There is no hidden idle clock: a timed unlock is his own choice, and a KeePass database keeps its ten minutes. The assistant's reading, his to change: such a request is raised in that program's own window, after his own key there. What stays for his ear: the words on a database's row and in its password prompt, and which timed choices are offered. (This stood as PR-2 among what is proposed until his words of the night of 2026-12-25; the id is not used again.)
- Stored workflows rest in axWorkflow's encrypted database and run unasked after one unlock, for as long as the unlock's type says. The signed lock and its public key are dropped: the seal proves the content, and a window believes a proved axWorkflow. A stored workflow is trusted by a field inside that database which the user's hands set, and a locked workflow is a stored workflow whose field is set. Only the user's own save changes a stored workflow, an accepted draft counting as one, and that save is their consent: the field and the switches stay (2026-12-31, in place of the asking after a change). Everything a trusted workflow runs or reads as instructions rests inside the database; a step that points at a file outside it asks him at each run. A trusted workflow or script that tries to use one that is not trusted asks him, even when that one rests in the encrypted store. (This stood as PR-11 among what is proposed; the id is not used again.) A workflow that is not stored there, a plain file among them, never runs: it comes in as a draft (2027-01-01). The user's signature of one workflow, the accepted risk, is kept in the same encrypted file, and counts on no other computer and in no file from a backup (the last the assistant's). Running private workflows at sign-in, under an administrator mode that trusts an unchanged script, moved out of 6, to 7.
- The yes to each kept command line rests in the encrypted record of axSettings. An ordinary window never takes the master password: it asks axSettings, over the proved connection, whether that exact line is approved, which is one of the three questions of the handshake's fourth role, an axKit window (the act RA-11). Unlocked, the line starts with no question. Locked, the window asks him for that one start, and never starts the line silently. The user's agreements and permission grants rest in the same record (his yes of the night of 2026-12-25, where the assistant's reading stood as PR-10; the id is not used again): while it is locked, a lasting grant counts as not given, and the window asks or refuses.
- An ordinary app may keep encrypted databases too: axList's sealed lists. Programs have the full API on the plain ones. An encrypted one is invisible to programs: no name and no count. While one is unlocked and open in a window, that window is closed to programs whole, never filtered. Built in layer e. Two kinds of app stay: protected, always closed to programs, and ordinary.
- His word for a window with an unlocked encrypted database: the window is in use, until he locks it. Not protected, which names the kind of app, and not open or closed to programs, which were recommended. He hears at the unlock: "Bank unlocked. Window in use: programs are refused until you lock it." Programs are not told: a window in use gives a program exactly the refusal of Ask off, with no reason, and the record of spoken lines that programs can read keeps none of it. The code holds one status value; the words come from a table, localized later.
- A database is one file, plain or encrypted: a zip of JSON files, one for each item. An encrypted database is that zip sealed whole with AES-GCM from .NET, never with zip's own password, and opens anywhere with the master password alone. Each app has one extension of its own for both. There is no folder form. Shared formats (Markdown, JSON) stay the files they are. He had Cryptomator weighed first: its vault is sized after 6, beside the KeePass format.
- A New database opens a form that asks its place every time, among its properties, as a new chat's form does; his general rule is that every New of a thing with properties opens a form. A database anywhere is in its app's list by its place. One that is not found is said as missing and is never removed from the list by itself. The form offers the app's own folder under Documents\axKit first: that is the assistant's reading, his to change.
- The database commands have the same names in every app, each app saying its own noun: New, Add from elsewhere, Remove from the list, Encrypt, Remove encryption, Lock, Export a copy. They stand in the Actions menu, in a submenu where an app needs one, since no menu is added for what a window holds; their rows are written in layer a, marked not built.
- No consent is kept for a pair of protected apps, since the password typed in axHelp is that consent. Moved after 6: the query language of axPass (PR-1 below).
- Decided in:
  - His answer of 2026-12-25. Asked: The analysis of axPass's model, question 1: is the database the only unit, encrypted or not, locked or unlocked, with no state on a folder or an item and no third state? Answered: Yes: the database is the only unit; the three states are dropped, and finer control is another database.
  - His answer of 2026-12-25. Asked: The analysis of axPass's model, question 2: while a database is unlocked, do axHelp and axWorkflow read it, each after his password typed in that program, for the session; do only his hands change it, in its own app's window; does nothing else reach it, ever; and does a password field stay hidden from axHelp's text? Answered: Yes, as written.
  - His answer of 2026-12-25. Asked: The analysis of axPass's model, question 3: do stored workflows and the yes of each kept command line rest in encrypted databases, with no signing: a stored workflow runs after the session's unlock in axWorkflow, and a line that cannot be checked asks him in place of starting? Answered: Agreed: "treat these as workflows locked in protected private workflow store"; the signed lock is dropped, and the kept command lines' yeses rest in the main app's encrypted database. On private workflows at sign-in: "add axautomate on start for private workflows to the add or drop list later to revisit".
  - His answer of 2026-12-25. Asked: The analysis of axPass's model, question 4: may an ordinary app keep encrypted databases too (axList's lists, axChat's local conversations), its window closed to programs while one is unlocked in it, built at layer e? Answered: Yes, ordinary apps too; two kinds of app stay.
  - His answer of 2026-12-25. Asked: The sitting on the databases, that night, question 1: should we say a window is open to programs or closed to programs, and keep the word protected only for the kind of app? Answered: Not protected and not open: his word is "in use", heard as "Bank unlocked. Window in use: programs are refused until you lock it." Programs are not told; they get the refusal of Ask off with no reason.
  - His answer of 2026-12-25. Asked: The sitting on the databases, that night, question 2: do the database commands have the same names in every app, in the Session menu? Answered: "in a menu of their own that is a sibling of session ... every app window needs a session that controls the window and access. then things that are about the contents of the app in that session should have their own menu added to all apps"; then, on the menu proposal he asked for, his final word: no new menu, the contents commands go into Actions, "you can add a few submenus in there to keep it from getting too deep".
  - His answer of 2026-12-25. Asked: The sitting on the databases, that night, question 3: where do databases live, each new one in the app's own folder with no question, one elsewhere added as a link? Answered: "ask every time and we can use a form like we do for new chats. so every app that creates a new thing that has any properties that can be set should open a form"; a database anywhere is in the list by its place, and one not found is said as missing, never removed by itself.
  - His answer of 2026-12-25. Asked: The sitting on the databases, that night, question 4: is a plain database a folder of JSON files and an encrypted one a single sealed file that opens on another computer with the master password alone? Answered: Yes, after he had Cryptomator weighed: in 6 one sealed file, the folder zipped and sealed with AES-GCM from .NET; a plain database stays a folder of JSON; Cryptomator's vault is sized after 6, beside KeePass. (The folder was replaced on 2026-12-31 by the next entry: one file, plain or encrypted.)
  - His answer of 2026-12-31. Asked: In place of the plain folder: is a database one file, a zip, sealed whole with AES-GCM when it is encrypted, with one extension for each app, and shared formats left as they are? Answered: His idea ("just using a simple zip with and without encryption", "do we try to have our own file extension like docx does ... i am thinking we should"), and his yes to it as put here: "i agree with your refinements to my thoughts above completely."
  - His answer of 2026-12-25. Asked: Asked that night (the question's own words were not recorded), on what was left of the unlock: what ends an unlock's session, and does an answer for this once stand beside the answer for the session? Answered: "these should be asked of the user or decided by axhelp or axautomate. if the user does it they should choose the type of unlock and then enter their password"; then: "add the timed option as well. i guess just give a few discrete options. so it is unlock for this operation (i guess that is only useful for axautomate and axhelp, oh and for insertion and replacement), allow for this session, and then a few timed options. oh the timed options could be a user setting for axkit and perhaps for each app and if we want to go nuts we could add defaults for various permissions levels of requesters".
  - His answer of 2026-12-25. Asked: Asked that night (the question's own words were not recorded), where the assistant's reading stood: do his agreements, the yes to each kept command line among them, and his permission grants rest in axHome's encrypted database, and what does a window do while it is locked? Answered: Yes: they rest in axHome's encrypted database; an ordinary window asks axHome over the proved connection; while it is locked a kept line asks him for that one start, and a lasting grant counts as not given. (axHome is gone since 2026-12-30: the record is axSettings', his answer of 2026-12-31.)
  - His answer of 2026-12-25. Asked: Asked that night (the question's own words were not recorded): is a workflow locked by resting in axWorkflow's encrypted database, or by a field inside it that his hands set, and does a stored workflow he changed ask again? Answered: (The asking after a change was replaced on 2026-12-31: his own save is his consent, and the field stays.) "Field, and ask after a change": a trusted field his hands set, cleared by any change; what a trusted workflow runs or reads as instructions rests inside the database, and a step pointing at an outside file asks at each run; and his addition: a trusted workflow or script that tries to use one not trusted asks him, even when that one rests in the encrypted store.
  - His answer of 2026-12-25. Asked: Asked that night (the question's own words were not recorded): does a new list of axList start plain or encrypted? Answered: It is an axList setting; the New list form shows the choice.
  - His answer of 2026-12-25. Asked: The designs before layer a, the origin of a call, question 2, that night: does a read by axHelp or axWorkflow after his password carry the consent of a session, with no new value in the list? Answered: No: a consent of its own kind, named for the password, so that the log tells it apart.
  - His answer of 2026-12-25. Asked: The designs before layer a, the protected door, question 2, that night: does axHelp or axWorkflow open the sealed file itself after his password, or ask the owner's unlocked window through the door? Answered: Itself: each opens the sealed file read-only, with the password typed in that program; no other window is needed.
  - plan.md, statement 12.
  - plan.md, statement 48a.
  - plan.md, statement 75.
  - plan.md, statement 76a.
  - plan.md, statement 79.
  - SPEC AX-11.25.

## The proved askers

A proved asker is known by the proof of the secure channel alone, never by a name or by anything a request carries. A caller without the proof is a program. The proof by itself gives a name and nothing else: each thing a proved asker may do past a program is a row of the acts below, added one at a time at his word. Until the secure channel is built and tested there are two askers, his hands and a program, and the list of exceptions is empty in code. The test door, decided on the night of 2026-12-25 and not built: a test run that is counted as his hands exists only in a Test build, decided when the program is compiled; the tests and the window scripts move to that build, and three checks prove that the shipped Release has none of it; and the shipped window itself refuses the automation channel in a protected window, and in a run whose settings folder is not a run's own. The channel itself ships, for axWorkflow's runs.

- Decided in:
  - His answer of 2026-12-25. Asked: The designs before layer a, the origin of a call, question 1, that night: is a test run an asker of its own, which exists only in a window the runner started? Answered: First an analysis: "we can keep tests working exactly as we want them to work during development which is to be able to be completely like the real thing, but we do not want this mechanism to be exploited after deployment"; then, on that analysis, yes to all three of its points: the test run counted as his hands exists only in a Test build; the tests and the window scripts move to it, and three checks prove the shipped Release has none; and the shipped window refuses the channel in a protected window and in a run whose settings folder is not a run's own.
  - plan.md, statement 5.
  - plan.md, statement 6.
  - plan.md, statement 10.
  - SPEC AX-11.17.

### Asker: a proved axHelp

- State: decided, not built.
- Proved by: The secure channel, in the role axHelp. Only axHelp's own code gives that proof, for something his hands began in axHelp's own window.
- Otherwise: Still a program, judged by each window's permissions like any other; Ask off refuses it. The proof is the axHelp app's alone: a window's own axHelp, a request form inside an app, acts in that window strictly under its permissions and has no act of this table (canon rule 4). Until axHelp is local (phase 4), what its conversation's Claude Code asks is an outside program's request. Proved or not, it changes no kept command line past his answer, and it adds no MCP server and no other outside thing for now.
- May do, past a program:
  - RA-1: Answering a command's own question beforehand.
  - RA-2: Requesting a change of a permission, the request that the user turn Ask on among them.
  - RA-3: Asking for Start with Windows to be turned on or off.
  - RA-9: Closing a window it opened, by the closing token of that window.
  - RA-10: Reading an encrypted database while it is unlocked.
- Decided in:
  - plan.md, statement 8.
  - plan.md, statement 10a.
  - plan.md, statement 48a.
  - SPEC AX-11.17.
  - capabilities.json, D2.

### Asker: a locked workflow's run

- State: decided, not built.
- Proved by: The secure channel, in the role of a run, which says: this is axWorkflow, playing a run his hands started. And the workflow's lock: it rests in axWorkflow's encrypted database, which axWorkflow reads only after his master password typed there in that session, and its trusted field is set by the user's hands; their own later save keeps it. The window believes the proved axWorkflow and verifies no cryptographic signature: none is made, and the database's seal proves the content (his answer of the evening of 2026-12-25). A proved run of a workflow that is not locked gets nothing.
- Otherwise: Locked or not, and whoever started it, it stays inside the permissions of the windows it acts in, requests no change of them and never asks that Ask be turned on; the lock saves only repeated questions about what they already allow (canon rule 4). A workflow that is not locked, a plain file among them, does not run (2027-01-01). Locked or not, it changes no kept command line past his answer.
- May do, past a program:
  - RA-1: Answering a command's own question beforehand.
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

### Asker: axInbox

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

### Asker: an axKit window

- State: decided, not built.
- Proved by: The secure channel, in a fourth role, an axKit window. Any window of axKit gives that proof when it is about to start a kept command line.
- Otherwise: It is no asker of a program's, and its list holds three questions (D-714): the agreements, the permission grants, and whether an exact kept command line is approved. Of the agreements and the grants it is given those that stand for itself, its own window and app (the assistant's bound: no decision says it). It asks axSettings these and nothing else, and reads nothing else of axSettings' record. An ask that is not on its list is answered nothing, as every other connection to a protected app is.
- May do, past a program:
  - RA-11: Asking axSettings for the agreements, for the permission grants, and whether an exact kept command line is approved.
- Decided in:
  - His answer of 2026-12-25. Asked: The designs before layer a, the protected door, question 1, that night: may any axKit window, proved, ask the main app one thing, whether this exact kept line is approved, yes or no, as a fourth role? Answered: Yes, a fourth proved role, an axKit window, with one question on its list: is this exact kept line approved, yes or no, asked of axHome, whose encrypted database holds the approvals.
  - His answer of 2026-12-30. Asked: D-322: where are the agreements, the permission grants and the yes to each kept command line kept? Answered: In the encrypted record of axSettings, asked over the proved connection; while it is locked a kept line asks for that one start, and a lasting grant counts as not given.
  - His answer of 2026-12-25. Asked: D-714: may an ordinary axKit window ask the protected settings app anything? Answered: As a proved role, over the proved connection: the agreements, the permission grants and whether this exact kept command line is approved (D-322).
  - plan.md, statement 10a.
  - plan.md, statement 48a.

## The secure channel

The handshake by which a window knows a proved asker, and the asker knows the window. It runs on the window's existing pipe; a connection that does not begin with the proof is a program's, exactly as today. It is built and tested with the gate of layer a. His answers also call it the trusted path, and once a protected path: one thing, written the secure channel here. (The path of a protected app's events in docs/axKit/events.md is another thing.)

- State: decided, not built.
- It does not hold against code already running as him (SPEC AX-11.13).

### Channel, part 1: key

- The window makes a fresh key for each connection and puts it into the process Windows names at the other end. The key is never sent on the pipe, nor put in a file, a command line, an environment variable or a window message, and it ends with its connection: each request is proved afresh.
- Decided in:
  - His answer of 2026-12-25. Asked: The handshake's design, question 1: where does the key come from? Answered: Per connection plus a run key.
  - plan.md, statement 10a.

### Channel, part 2: run-key

- From layer c, the background process's run key is a second key: made as that process starts, held in memory alone, and handed only to the processes it starts itself, by an inherited handle. Every start goes through that process, and a window or an axHelp that the background process did not start knows no one.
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

What a proved asker may do that an ordinary program may not. Each works only with its proof, once the secure channel is built and tested. A program that asks for one is refused or asked as any program is. One class stands outside every row: a kept command line is changed only by his hands or by a secure request that he answers, and no proved asker writes past it (plan statement 48a). In 6, where the secure requests are not built, a program's change of a kept command line raises a grave alert that he answers on the spot (his answer of the night of 2026-12-25).

### RA-1: Answering a command's own question beforehand.

- Who: a proved axHelp, a locked workflow's run.
- How: Over the secure channel alone (his word there: the trusted path). It is the one policy for every exception of this kind; no outside door carries an answer given beforehand. A question of the kind secret is answered beforehand by nobody: a stored workflow might until 2026-12-31 (his answer of the night of 2026-12-25), when no workflow came to read a secret any more. The query language by which one would ask axPass for a value moved out of 6 (PR-1).
- Decided in:
  - His answer of 2026-12-25. Asked: The review of the API, question 2: who may answer a command's own question beforehand? Answered: Only axHelp and a signed, locked workflow, over the trusted path: the one policy for every such exception.
  - His answer of 2026-12-25. Asked: The designs before layer a, the command row's fields, question 3, that night: is a question of the kind secret answered beforehand by nobody, proved or not? Answered: No: a stored workflow may answer one beforehand, from the encrypted store it reads.
  - plan.md, statement 2.

### RA-2: Requesting a change of a permission, the request that the user turn Ask on among them.

- Who: a proved axHelp.
- How: Each request is a grave alert that the user answers, in the window whose permission changes. axHelp never makes the change itself. A workflow had this row until 2026-12-31: it stays inside the windows' permissions and requests none (canon rule 4).
- Decided in:
  - plan.md, statement 45a.
  - plan.md, statement 23.
  - His answer of 2026-12-31. Asked: After the consistency check: does a stored or locked workflow go past a window's permissions? Answered: "Stay inside them": the axHelp app is the only exception.
  - capabilities.json, AE-2.

### RA-3: Asking for Start with Windows to be turned on or off.

- Who: a proved axHelp.
- How: Over the secure channel (his words: a protected path). Never an ordinary program. axHelp does not change it alone: Start with Windows is a kept command line, and the change it asks for is a request that the user answers with the master password of all of axKit, axPass's own (his yes of 2026-12-25). A locked workflow had this row until 2026-12-31 (canon rule 4).
- Decided in:
  - His answer of 2026-12-25. Asked: Asked that evening, where the assistant's reading stood (the question's own words were not recorded): is a change of Start with Windows by a locked workflow of axWorkflow or by a proved axHelp a secure request that he answers himself with the master password, neither changing it alone? Answered: Yes.
  - plan.md, statement 48a.
  - His answer of 2026-12-25. Asked: The reading D40 of the table of capabilities, as he corrected it the same morning: who may change Start with Windows? Answered: A signed and locked workflow, and axHelp over a protected path under password protection; never an ordinary program.
  - His answer of 2026-12-25. Asked: The review of that day's architecture, question 1, asked as the one answer that settles the lock, Start with Windows and the stores: whose password is the master password? Answered: axPass's own, one for all of axKit; each KeePass database keeps its own password.
  - capabilities.json, D40.

### RA-6: Ending one of axKit's own processes, or a running screen reader.

- Who: a locked workflow's run.
- How: With the privileges the workflow needs, each a grave alert at every run. A workflow that ends the screen reader starts it again. The maintainer kept this row on 2026-12-31 beside canon rule 4 ("Keep it, asked every time"): no window's permission is about a process, so it is the one named exception. For axHelp it is a possible later row, not decided.
- Decided in:
  - plan.md, statement 9.
  - plan.md, statement 12.
  - plan.md, statement 67.
  - capabilities.json, AE-5.

### RA-8: Carrying his answer from the inbox to the window that asked.

- Who: axInbox.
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

### RA-10: Reading an encrypted database while it is unlocked.

- Who: a proved axHelp.
- How: axHelp, only after his master password is typed in axHelp itself, for as long as the unlock's type says (for this operation, for the session, or a timed choice). axWorkflow was the second reader until 2026-12-31. axHelp opens the sealed file itself, read-only, and needs no other window; the read carries a consent of its own kind, named for the password, never the consent of a session (his answers of the night of 2026-12-25). It reads and does not change: only his hands change a database, in its own app's window. It reads the database, never a protected app's window, which answers no program. A field of the type password stays hidden from axHelp's text. Nothing else reads an encrypted database, ever. Until axHelp is local it is a program and reads nothing encrypted, and it reads no KeePass database until axKit handles that format itself, after 6. Three acts that stood in this list are gone, and their ids are not used again: RA-4 and RA-7 since the evening of 2026-12-25, and RA-5 since 2026-12-31, when a program's change to a list came to go in at once.
- Decided in:
  - His answer of 2026-12-25. Asked: The analysis of axPass's model, question 2: while a database is unlocked, do axHelp and axWorkflow read it, each after his password typed in that program, for the session; do only his hands change it, in its own app's window; does nothing else reach it, ever; and does a password field stay hidden from axHelp's text? Answered: Yes, as written.
  - plan.md, statement 76a.
  - SPEC AX-11.25.

### RA-11: Asking axSettings for the agreements, for the permission grants, and whether an exact kept command line is approved.

- Who: an axKit window.
- How: Over the secure channel, in the role of an axKit window, and nothing else. It asks for the agreements and the permission grants (D-322, D-714), and is given those that stand for itself, its own window and app (the assistant's bound: no decision says it). For a kept command line the window names the exact line, and axSettings, whose encrypted record holds the approvals, answers yes or no. While that record is unlocked, an approved line then starts with no question; while it is locked, the window asks him for that one start and never starts the line silently. The window never takes the master password and reads nothing else of the record.
- Decided in:
  - His answer of 2026-12-25. Asked: The designs before layer a, the protected door, question 1, that night: may any axKit window, proved, ask the main app one thing, whether this exact kept line is approved, yes or no, as a fourth role? Answered: Yes, a fourth proved role, an axKit window, with one question on its list.
  - His answer of 2026-12-30. Asked: D-322: where are the agreements, the permission grants and the yes to each kept command line kept? Answered: In the encrypted record of axSettings, asked over the proved connection; while it is locked a kept line asks for that one start, and a lasting grant counts as not given.
  - His answer of 2026-12-25. Asked: D-714: may an ordinary axKit window ask the protected settings app anything? Answered: As a proved role, over the proved connection: the agreements, the permission grants and whether this exact kept command line is approved (D-322).
  - plan.md, statement 48a.
  - SPEC AX-11.21.

## The proposals

The secure requests. A secure request is a program's change of a kept command line, waiting where the user reads it and accepts or refuses. A program asks nothing of a protected app (canon rule 11), so there is none there. Its name is the maintainer's to give: the answers on the inbox's design called it the proposals. A program's change in an ordinary app's item window, axList first, waits nowhere: it goes in at once under the window's permission (canon rule 6; 2026-12-31).

- State: decided, not built.
- axInbox lists every request of a program that waits, from whom and in which window; its first form is of 6 (SPEC AX-11.24).
- Nobody writes past a secure request.
- A kept command line is anything stored that axKit will start again: a shell of axTerminal, a server of axMCP, an Open with program of axFile, an action of a list of axList (one that runs a program becomes axWorkflow's, decided 2026-12-31, not built), the server program of a chat connection, a workflow's run step, Start with Windows. It is changed only by the user's hands or by a secure request, and nobody writes past it, neither a proved axHelp nor a locked workflow. In 6, where the secure requests are not built, a program's change of one raises a grave alert that the user answers on the spot, and is not refused (his answer of the night of 2026-12-25: "Ask me each time"); the secure request takes that seat in 7.0. In a protected app no program changes one at all (canon rule 11). Its first start is the user's hands' alone, and that yes is kept in the encrypted record of axSettings, which an axKit window asks over the proved connection (Stored data, above; the act RA-11). Every agreement and every permission grant rests there too, a plain setting staying in the settings store, so the Permissions form is built after the store in layer d (plan statement 79). "Allow every text a program sends here until this session ends" becomes a grave answer.
- The secure requests are of 7.0 (his word of the evening of 2026-12-25 on the scope of 6). Until then a program's change in an item window stays as it is today until the hold of SPEC AX-11.24 is built, and a program's change of a kept command line raises the grave alert above.
- How a secure request is answered, his yes to all four parts on the night of 2026-12-25 (they stood as PR-8 among what is proposed; the id is not used again): it is read whole, with the asking program's full path; one at a time, never as a selection; by the grave alert's gesture; and a kept command line that a program proposed says so in its row for good. In 6 this is the grave alert that a program's change of a kept command line raises.
- A request that waits has no timer: it ends by his answer, by his command that ends every permission given for a session, by the session's end or by the asker leaving. Its id, the window's id and a count, stands in the log, in the alert's record and in the answer, and is not spoken in the quick review. Every request has a details page: a full-page form with all its details, the id among them, in a Markdown pane, and a button for every action, reporting included (his answers of the night of 2026-12-25 on the outcomes of a call).
- One editor at a time (his answers of the same night). The unit is what one Save writes: one item of a list, one open file, one setting. The user holds it while it has unsaved changes, with no timer. A change from anyone else is then refused at once with the outcome held by his edit, tried again after the save, and logged; a proved axHelp and a stored workflow are refused in the same way. Nothing is queued or merged. The window holds the whole file from its opening to its closing (canon rule 6; SPEC AX-11.24).
- Decided in:
  - His answer of 2026-12-31. Asked: Is axAI closed to every program for good, as axPass is? Answered: "Closed for good"; canon rule 11 says the same of every protected app, so no program's request waits in one.
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 3: is a program's add, remove or rename of a server in axMCP an inbox entry he approves, or his hands' alone? Answered: "it should be in an inbox and as we start scoping all these inboxes we should unify the inbox framework and unify the more serious request inbox whatever it ends up being called. we should bring these things together into a shared framework one for the standard inbox and another for the more secure requests that are ending up in the protected apps."
  - His answer of 2026-12-25. Asked: The analysis of the two kinds of app, question 3: is every kept command line changed only by his hands or a secure request, nobody writing past, with axTerminal and axMCP both ordinary and a standing answer to every text a grave answer? Answered: Yes, one rule; axTerminal and axMCP stay ordinary.
  - His answer of 2026-12-25. Asked: The sequencing of that day, pass two, question 1: do all agreements and permission grants, not only a kept command line's yes, rest in the protected store's signed record, so that the Permissions form is built after the store in layer d? Answered: Yes.
  - His answer of 2026-12-25. Asked: The analysis of axPass's model, question 2: while a database is unlocked, do axHelp and axWorkflow read it, each after his password typed in that program, for the session; do only his hands change it, in its own app's window; does nothing else reach it, ever; and does a password field stay hidden from axHelp's text? Answered: Yes, as written.
  - A design he reviewed, 2026-12-25. The pass over the scope of 6, which he asked for and answered that evening: by his last word on it the inbox of changes and the protected apps' proposal component are of 7, in the one list of what moved out of 6 (docs/axKit/plan.md, "Moved out of 6 on 2026-12-25"). (Both are dropped since 2026-12-31; the secure request of a kept command line stays of 7.)
  - His answer of 2026-12-25. Asked: Asked that night (the question's own words were not recorded), on the analyses of axMCP and of the two kinds of app: is a secure request read whole with the asking program's full path, one at a time and never as a selection, answered by the grave alert's gesture, and does a kept command line a program proposed say so in its row for good? Answered: Yes to all four parts; in 6 it is the grave alert on a program's change of a kept command line.
  - His answer of 2026-12-31. Asked: After the consistency check: does a program's change to a list wait for an approval, or go in at once under the window's permission? Answered: "At once": the inbox of such changes is dropped.
  - His answer of 2026-12-25. Asked: The designs before layer a, the outcomes of a call, question 1, that night: has a request that waits no time limit? Answered: No timer: it ends by his answer, his end-all command, the session's end or the asker leaving.
  - His answer of 2026-12-25. Asked: The designs before layer a, the outcomes of a call, question 2, that night: in 6, is a program's change of a kept command line refused as his hands' alone, never queued? Answered: No: it raises a grave alert he answers on the spot, "Ask me each time"; the inbox's seat fills in 7.0.
  - His answer of 2026-12-25. Asked: The designs before layer a, the outcomes of a call, question 3, that night: is the request's id data and log only, never spoken? Answered: Not spoken in the quick review; every request has a details page, a full-page form with all details, the id among them, in a Markdown pane, and buttons for every action, reporting included.
  - His answer of 2026-12-25. Asked: The sitting on one editor at a time, that night, questions 1 to 3 and 5: how big is the thing one editor holds, while is it held, do a proved axHelp and a stored workflow wait too, and what happens to a change that waited? Answered: What one Save writes; while unsaved, no timer; they wait too; and "we simply refuse and keep a record of failed attempts for the user to review after ... only things that can no longer be done get flagged for resolution like conflict merging in git": refused with the outcome held by his edit, a retry after his save, logged; rows of the standard inbox in 7.0. (That inbox is dropped since 2026-12-31.)
  - plan.md, statement 74a.
  - plan.md, statement 48a.
  - plan.md, statement 56.
  - plan.md, statement 79.

### Ordinary, with an inbox: axList

- State: decided, not built.
- An ordinary app with an item window: a program's change to a list goes in at once under the window's permission, said, logged and taken back by Ctrl+Z; no inbox holds it (canon rule 6).
- Decided in:
  - His answer of 2026-12-31. Asked: After the consistency check: does a program's change to a list wait for an approval, or go in at once under the window's permission? Answered: "At once": the inbox of such changes is dropped.
  - SPEC AX-11.24.

### Ordinary, with an inbox: axTemplate

- State: decided, not built.
- An ordinary app with an item window until it joins axVault: a program's change of a template goes in at once, as in axList, and needs Run commands as well.
- Decided in:
  - His answer of 2026-12-25. Asked: The review of that day's decisions, question 1: until the merge into axPass, does axTemplate become a protected app of its own at the gate of layer a? Answered: Ordinary until the merge.
  - plan.md, statement 33.
  - capabilities.json, D20.
  - capabilities.json, D30.

## Proposed and under analysis, not decided

What is proposed and under analysis, what he was asked and has not answered, and what is the assistant's reading where two of his answers meet. Nothing here is decided, and nothing here is read as a decision anywhere: each entry waits for his word, and he may take it back.

### PR-1, not decided: A query language of axPass, by which a proved axHelp alone asks for a password's value only at the moment it is needed, so that a secret of axPass is never copied or kept in a second place.

- State: proposed, under analysis.
- How: Each request would raise an alert stronger than a grave alert: Shift held and three Enters, with a sound of its own. Moved after 6 by his answer of the evening of 2026-12-25 on the scope of 6: the join of axTemplate and axPass does not need it, and the clipboard serves until then. A secret named in an axMCP server's starting line is the same mechanism and moved with it.
- May he take it back: Yes. It is to be designed and analysed for security first, and he may revoke it then. It needs to be handled with extreme care.
- Said in:
  - A design he reviewed, 2026-12-25. The pass over the scope of 6, which he asked for and answered that evening: four items moved after 6, this query language among them.
  - His answer of 2026-12-25. Asked: The analysis of axTemplate, question 3: how does a secret reach a template? Answered: Secrets of axPass are never duplicated or stored in several places; axTemplate, axWorkflow and axHelp request a password's value with the same query language only at the moment needed; even their request raises an alert stronger than grave, Shift plus three Enters, with its own sound.
  - His answer of 2026-12-25. Asked: The same morning, on that query language of axPass. Answered: "we can consider whether to revoke that axPass query language in the future once it is designed and analyzed for security; not sure how best to handle it; it needs to be handled with extreme care."
