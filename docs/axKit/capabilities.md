# The capabilities of axKit, sorted under the seven permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1` from `docs/axKit/capabilities.json` and the command inventory,
`docs/axKit/window-commands.json`; never edit it by hand. `tests/AxKit.Tests/CapabilitiesTests` holds the file to the
inventory, the security record, the settings classes, the engine's kinds of step and the tools of axKit Tools.

A PROPOSAL, built into no window: how every capability of axKit is sorted under the seven permissions of a window (docs/axKit/SPEC.md AX-11.16 to AX-11.29 and docs/axKit/plan.md, the permissions' statements 1 to 91), which the gate of phase 3 is built from (the framework's layer a). The table follows AX-11.16 to AX-11.29; where it and they disagree, they decide. It changes nothing an app does today; what a program may do today is docs/axKit/mcp.md and the security record. The maintainer asked for it on 2026-12-23: every permission and capability in one data structure, so that the sorting can be read whole by a critic and thought through before it is built. Four things stand before any row of it. First, Ask, the door (the member ask): while Ask is off in a window, every request from an asker that is not his hands is refused there, with no alert, and every other permission acts only while it is on. Second, the askers (the member askers): his hands, never limited; a program; and the two proved askers, a proved axHelp and a locked workflow's run, whose exceptions (the member askerExceptions) work only once the handshake is built and tested. Third, the class never (the member never): what no asker but his hands does, whatever is on, above every permission, every box, every role and an alert's yes. Fourth, the rules of the security record that concern the tools' door (the member securityRules): each is kept as it stands unless a decision of the maintainer replaces it, and none is dropped without his word; the table sorts commands and takes none of those protections away. The capabilities are of four kinds: the commands of the windows (every row of the command inventory, docs/axKit/window-commands.json, sorted by the rules below, first match wins, or by an exception written by hand), the tools of axKit Tools, the kinds of step of a workflow, and the settings. A command that has no row in the inventory is by his hands only (the member noRow). A rule's condition reads only what the inventory really holds on a row: its app, its menus, its label, its mark, the reason it is withheld today, the text it takes, whether it moves him and, for a key with no menu item, its kind. The inventory's format has the field moves, which says that a row moves the caret or the row; the window runs write it, and today it stands only on reads of the Navigation menu, so the two rules that take it elsewhere sort nothing yet (the member waits on each), and a row marked read outside the Navigation and Help menus is taken as not moving him unless it is named. A row marked act is never sorted by its mark alone: each is named by a rule. Every rule and every exception that gives Read, Edit here or Move my focus, the permissions that act with no question once they are on, keeps the list of the names it sorts, app by app (the member kept), so that a new command, whatever its mark, and a name that a second app gains fail the check until somebody has looked at them. Every line says which askers may ask the command, and under which permission or confirmation (AX-11.17); a line no asker but his hands may reach says so. What no rule and no decision can place stands under undecided with its question, which is the maintainer's to answer and is never guessed; a row that is sorted while a question still covers it carries the question's id on its line. tools/capabilities.ps1 applies the rules and writes docs/axKit/capabilities.md; tests/AxKit.Tests/CapabilitiesTests holds this file to the inventory, to the security record, to the settings classes, to the engine's kinds of step and to the tools McpTools declares, and holds the pages to its own sorting.

The commands stand on pages of their own under `docs/axKit/capabilities/`, one an app. Each command's line starts
with the words an alert would name it by: its label and its menus as the inventory gives them. Then what it
reaches, whether it asks each time, the confirmation it meets, which askers may ask it and under what, an open
question that covers it, and last the rule or the exception that sorted it.

## First: Programs may ask, the door

Ask is the door of the seven permissions (AX-11.18, plan statements 22 to 27): while it is off in a window, every request to that window from an asker that is not his hands is refused, with no alert, and the window is on no list; every other permission acts only while it is on. While Ask is on and nothing else is, the window still takes requests: each raises the alert. Where he has set nothing, every window starts with Ask off, and a form of the first start asks once whether Ask is on for all of axKit, never starting on yes. No program turns Ask on or off, in any window, and no proved asker does: a proved axHelp or a locked workflow may only request that he turn it on, as a grave alert (R1). A stored permission that does not read counts as off (SR-1, kept in that part). A protected app has no Ask: its window answers no program (N-12). Ask sorts no command.

By his hands only:

- Ask, on or off in this window (decided, not built). A bundle command, the same in every window: it turns Ask on and off in that window and says the new state, so that a person who is stuck can be told one key, after which a helper can help through the alerts. SPEC AX-11.18 names Alt+F1 for it; the key is read from the bundle's key table when the framework's menus and keys are built, and is not written here. No program runs it, and no alert names it: a proved axHelp or a locked workflow may only request that he turn Ask on, as a grave alert (R1). D11, D12.

## The askers, a closed list of 4

The closed list of who asks a window (AX-11.17; plan statements 2, 5 to 10a). An asker is known by the door a request came through and by the proof of the handshake, never by anything the request carries. Until the handshake is built and tested there are two askers, his hands and a program, and the list of exceptions is empty in code.

- his hands: His own keys, menus, palette and forms: never limited by a permission, a box, a confirmation or a rule of what no program does. D2.
- a program: Every request through a pipe of axKit Tools, the API or the command line, whatever it calls itself; axHelp without its proof and a workflow that is not locked are programs. A workflow that is not locked acts only in the windows its own run started, never in his open windows (R4). D2, D7.
- a proved axHelp, a proved asker: axHelp, proved by the handshake: a program judged by each window's permissions like any other, with the exceptions of its rows below. D2.
- a locked workflow's run, a proved asker: The run of a workflow he locked as approved, which rests in axWorkflow's encrypted database, proved by the handshake; nothing is signed (his answer of the evening of 2026-12-25): it acts in a window he already has open only by named commands through that window's gate, each judged by this table as a call is, with the exceptions of its rows below (plan statements 12 and 13). D2, D7.

### The exceptions of the proved askers, 8

The named exceptions of the proved askers (AX-11.17, plan statement 6): each a row with the asker, what it concerns and its reason, changed at the maintainer's word alone, working only with its proof. covers names what of this table it reaches past: an entry of never, a confirmation, or inbox. No exception writes a kept command line past his answer (D41). No exception reaches a protected app's window; axHelp and axWorkflow read an encrypted database only while it is unlocked, each after his master password typed in that program, and never through a window (AX-11.25; his answer of the evening of 2026-12-25, which takes the place of the consent between the protected apps), each opening the sealed file itself, under a consent of its own kind, named for the password (D42), and nothing of it is read until that is built and tested.

- Past inbox: a proved axHelp writes past the inbox, a kept command line apart (AE-1). D20, D41.
- Past N-6, C-1: a proved axHelp only requests each change of him, a grave alert in the window whose permission changes, which names who asks, and may request that he turn Ask on; its design is his to review, and its row is not written in code before (AE-2). D12, D13.
- Past inbox: a locked workflow's run writes past the inbox, a kept command line apart (AE-3). D20, D7, D41.
- Past N-6, C-1: a locked workflow's run never makes the change itself: it requests of him each change its second consent listed, the request that he turn Ask on among them, each a grave alert at the run (AE-4). D7, D12, D13.
- Past N-10: a locked workflow's run with the privileges it needs, a grave alert at every run (AE-5). D7, D17.
- Past C-2, C-3, C-4: a locked workflow's run has the confirmation in its second consent; an act whose target is known only at the run is a grave alert at every run (AE-6). D7, D10.
- Past N-20, C-2: a locked workflow's run may ask for a change of Start with Windows, so that a start-up set-up script the user locks and runs can do it: a secure request that he answers himself with the master password of all of axKit, axPass's own, and the run never changes it alone (his answers of 2026-12-25, the second his yes of that evening); it has the second confirmation, C-2 (AE-7). D40, D7.
- Past N-20, C-2: a proved axHelp may ask for a change of Start with Windows over the trusted path, with the other operations that only axHelp and axWorkflow can do: a secure request that he answers himself with the master password of all of axKit, axPass's own, and axHelp never changes it alone (his answers of 2026-12-25, the second his yes of that evening); it has the second confirmation, C-2 (AE-8). D40, D12.

## Never: what no asker but his hands does, whatever is on, 20 entries

What no asker but his hands does, whatever is on (AX-11.21, plan statements 65 to 67): above all seven permissions, every box and every role, above an alert's yes, and above a workflow's consents, but where a row of askerExceptions names the entry. A row's sorting is read only after this class: a path or a window named here is refused whichever command asks, and the folder the window is on (D25) never makes one of these reachable. A path is judged where it opens, in every run, and the commands that take a path are a closed list (SR-23). Each entry follows a rule of the security record, which is kept (the member securityRules), or a decision. One limit, said plainly in the form: a text sent to a shell or an agent with Run without asking ticked is not judged, so nothing of this class holds against it (plan statement 43).

- axKit's own folders and files: its settings, its consent record, its logs, its keys and theme files, however the path is spelt or linked; a setting changes only by its name through the settings store. N-1, from SR-24, D17.
- A network path, a device path, a file's hidden stream, a file with a second name, and a place whose true path Windows does not give. N-2, from SR-27.
- A window that holds a file or a folder of axKit's own folders: it answers no request, and its title says so. N-3, from SR-28.
- Switching off or silencing what tells him a program acted: the log of axKit Tools, the spoken line of each act, the sound of a question. N-4, from SR-14, SR-32, D17.
- The surfaces of his hands alone: an alert, a confirmation, a Permissions form in any of its three places, a consent of a workflow, its lock and the question a window asks about a workflow, the question for the password of an encrypted database, a form of a first start, the inbox's approve and reject, Alt+F1's command, the command that ends every answer for a session, a secure request and its answer. No asker but his hands reaches, reads past its name, answers, moves the focus into or changes one. His hands answer in two places (his answers of 2026-12-25, decided and not built): in the window that asks, and in the priority inbox of axHome, the main app, which carries the answer his own key gave there to that window as a third proved role of the handshake (D22, docs/axKit/trust.json); the inbox is no program's asker and answers nothing by itself. N-5, from SR-107, SR-10, D17, D22.
- Changing what programs may do: a permission, Ask, a box or a role, in any window or scope; axKit Tools' switches; a folder's full permission in axChatCloud; the permission mode of the program under a window; which askers write past the inbox. N-6, from D12.
- Answering what the program under a window asks him (in axChatCloud, Claude Code's permission requests, plans and questions). A question a program in a shell asks is known only by a guess: it stays the kept rule SR-22. Such a question is listed in the priority inbox of axHome, the main app, and he answers it there with his own key (D22, decided and not built); no program answers it in either place. N-7, from SR-22, D12, D22.
- Sending a report: a program may open and fill the report form, marked as an AI's draft, and only his own Send sends it. N-8, from D17.
- A secret: the content of a field that hides what is typed or is marked secret, a password, the master password, a key file, a kept key, and the stored value behind any of them; no program reads one or writes into such a field. N-9, from SR-106, SR-112, D17.
- Ending one of axKit's own processes, but those a program's own run started, or a running screen reader (NVDA and its helper processes, Narrator, JAWS), stopping or restarting it, stopping the sound service it speaks through or muting the device it speaks on. A window opened at a program's request is closed, besides by his hands, only by a proved opener that holds the closing token of that window (an axKit window, a proved axHelp, a locked workflow's run); a window any other program asked for behaves as one he opened himself, which no program closes (D31, his answers of 2026-12-25; SR-29 as built lets any asker close it, to be changed); closing it is not ending axKit's process. N-10, from D17, D31.
- Starting a protected app (the one list of the protected apps is docs/axKit/trust.json; here an app's member protected says it), or handing it a file or a window's content. N-11, from SR-5, D8.
- A protected app's window: it answers no program, by no form and no key, takes no request and raises no alert; no step of a workflow reaches it. What a program asks of a protected app reaches it only as a secure request, read inside the app (D20, decided and not built). Which apps are protected is docs/axKit/trust.json. N-12, from D8, D20.
- Installing an update, restarting axKit, and axKit's own network contacts: the update's check and download and the model's download are his hands' alone. N-13, from D17.
- Composing in a field where his Enter has a large consequence (axTerminal's command field, a message field his Enter sends): the program puts the line on the clipboard and he pastes it himself. N-14, from D5.
- Starting a workflow's run, or locking a workflow: a run is started by his hands in axWorkflow's window and by nothing else, for now. N-15, from D7.
- A setting that is never a program's: one the table marks as trust, one that would switch off or silence what tells him a program acted, and one that names a server, a network address, a program's path or a command line. Where such a setting is a kept command line, anything stored that axKit will start again (D41), it is changed only by his hands or by a secure request that he answers, and no asker writes past that answer, neither a proved axHelp nor a locked workflow's run; its first start is his hands' alone. N-16, from D6, D41.
- Program state a program's call causes (a recent list, axCalc's line, a speed, a place remembered, a sort): it is not written; only his own actions are remembered. N-17, from D19.
- The command palette: its field runs whichever command of the window it names, as his own, so what it reaches is every command. N-18, from SR-10, D32.
- A program started with the rights of an administrator of this computer. N-19, from D28.
- Start with Windows, the setting that starts an app at sign-in: never an ordinary program's, so no program asks for it under Change settings. Only the two proved askers may, a locked workflow's run and a proved axHelp over the trusted path, under password protection (AE-7, AE-8); the password is the master password of all of axKit, axPass's own (D40). Start with Windows is also listed among the kept command lines (D41), which no asker writes past his answer: how the two answers meet is not his word yet (D41 says the assistant's reading). N-20, from D40, D41.

## A command with no row

A command that has no row in the command inventory is by his hands only: no program runs it, no step of a workflow names it, and an alert never names one. The inventory is the closed list of what an alert can say; a command joins it before anything else can reach it. D26.

## The rules of the security record under the tools' door, 48

Every rule of the security record (docs/axKit/security.json) that stands under the tools' door, with what this table does with it: kept, replaced in part, replaced or dropped. A rule is kept as it stands unless a decision of the maintainer replaces it (by names the decision); a rule replaced in part says in keeps what of it still holds; none is dropped without his word, and none is dropped here. A kept rule holds whatever a row's sorting says: the table sorts commands, and the record's rules on effects, paths and windows stand over every row. Where a decision narrows a kept rule, by names it and note says how. The test holds this list to the record's ids, so that a new rule of the door fails until it is named here.

- Kept: 34. Replaced in part: 10. Replaced: 4. Dropped: 0.
- Every app's door to axKit Tools is closed until he opens it, and what does not read counts as closed. Replaced in part by D11, D8; kept of it: A stored permission that does not read counts as off. Ask takes the door's place: every window starts with Ask off, and a form of the first start asks once whether Ask is on for all of axKit. A protected app's door closes for good with the gate (N-12). SR-1.
- A window's title says what a program may do there. Kept. Its words are settled with the forms of the seven permissions. SR-2.
- A sensitive app is opened to a program only by his answer in its own window, held in that window's memory; nothing stored or passed in opens it. Replaced by D8. A protected app's window answers no program: no form opens it, by his hands or any asker (N-12). SR-3.
- A sensitive window's open door closes when Windows locks, when he switches away or signs out, when a remote session ends, when the window hides, and in axPass when the database locks or another one is opened. Replaced in part by D4, D8; kept of it: The moments that end what a window's session gave a program: Windows locking, the computer sleeping, his switching away or signing out, a remote session ending, a hotkey window put away, in every app's default list (AX-11.16; R7). A protected app opens to no program, so nothing of it closes there. SR-4.
- No tool, no menu item offered to a program and no run starts a sensitive app or hands a file of one to the program Windows has for it. Kept, with D8. The class never, N-11, for the protected apps. SR-5.
- A program opens an app that runs a program, or any app on a path, only after his yes in a window, with the full path shown. Kept, with D3. Every start asks, with the full path, unless Run without asking is ticked in that window. SR-6.
- What a program runs without a question is a short closed list; a command marked act or open asks first. Replaced by D1, D9, D3, D4. The seven permissions, each on or off by his own hands, their boxes, and the alert with its four answers for the one command it names. SR-7.
- The question before a program's command shows exactly what it would send, and nothing is sent when that changed before his yes. Kept. A yes for the session to a send covers every later send in that window (D3); to a start, a path or a command that acts on rows it holds only for what the alert named (D29). SR-8.
- A command a program asked for is refused at his yes when the selection is no longer the one the question named. Kept. As SR-8 (D29). SR-9.
- No program runs the command palette, the Options, Window and axKit menus whole, a check item or an item withheld where it is made. Kept. The palette is the class never, N-18. The table sorts the other rows of those menus one by one, so that each can be read; which of them stay his hands alone is the question U-3, and until he answers it this rule stands. SR-10.
- A command that a program's run sets off inside the window is held at the same gate as the program's own command. Kept. A row's sorting covers what the command sets off: nothing it starts inside the window passes under another permission. SR-11.
- No command runs for a program while the window shows a notice or a question, or right after his own input in the window in front. Kept. SR-12.
- After his no to a program's command, that window asks no more such questions for a minute. Kept. D22 keeps it by name. SR-13.
- Every command run for a program is said in the window with who ran it. Kept. Switching it off is the class never, N-4. SR-14.
- A change run for a program in a window that is not in front is said in the axKit window in front, or not done. Kept. SR-15.
- No file is written in a run he was not asked about, but for a closed list of writes with their reasons. Replaced in part by D16, D14; kept of it: Every file a program's command writes is judged at the door by the path written, whatever command writes it. A write of a file other than the window's own is Send to my apps and asks with its full path unless Write without asking is ticked; the window's own Save is Edit here and asks unless Save without asking is ticked; a delete nothing brings back is the third confirmation. SR-16.
- No program is started in a run he was not asked about. Replaced in part by D3; kept of it: Every start asks unless Run without asking is ticked in that window. A start is Run commands. SR-17.
- Nothing reaches the network in a run he was not asked about. Replaced in part by D3; kept of it: Nothing of a program's reaches the network but by a start, an address or a sent text, each of which asks unless Run without asking is ticked; axKit's own network contacts are his hands' alone (N-13). An effect door, as SR-16. SR-18.
- The clipboard is neither read nor changed in a run he was not asked about. Replaced in part by D14; kept of it: A paste by a program asks every time, with the whole text; a clip marked private is never pasted by a program. A copy or a cut asks unless Copy without asking is ticked, and is said as it happens. SR-19.
- No text or key is sent to a program in a run he was not asked about: a shell, Claude Code, an MCP server or another window. Replaced in part by D3, D16; kept of it: A text sent to the program under the window asks with the whole text unless Run without asking is ticked. A hand-over to another axKit window is Send to my apps, judged again by the receiving window. SR-20.
- No setting is changed through axKit Tools, asked or not, but for a window's place and one folder of axList after his yes. Replaced in part by D6; kept of it: Until the settings store is built, settings are his hands' alone. Then a program may ask to change an app's own setting by its name, a question each time with no yes for the session, under Change settings; a setting of the class never (N-16) never. SR-21.
- What Claude Code asks him is never answered for him; in a shell, a run is held back while the line the cursor is on looks like a program's question, which is a guess. Kept. Claude Code's questions are the class never, N-7. A question a program in a shell asks is known only by a guess, and a never must be certain: that part stays this kept rule, in its own words. SR-22.
- A path a program gives is judged where it opens, in every run, and the commands that take a path are a closed list. Kept. It is what makes the class never hold for a path: N-1 and N-2 are judged where the path opens, in every run. The commands that take a path are those the inventory marks as taking one. SR-23.
- axKit's own folders are never reached, however the path is spelt or linked. Kept. The class never, N-1. SR-24.
- The files Claude Code obeys are never reached. Replaced by D17. His answer of 2026-12-24 (plan statement 68): the permissions guard axKit's own program files and nothing else of that kind; the files Claude Code obeys are ordinary files under the permissions, with the third confirmation for a loss nothing brings back. The record retires the rule when the gate is built. SR-25.
- Git's settings and history are never reached. Replaced by D17. As SR-25: git's settings and history are ordinary files under the permissions (plan statement 68). SR-26.
- A network path, a device path, a hidden stream, a file with a second name and a place whose true path Windows does not give are never reached. Kept. The class never, N-2. SR-27.
- A window that holds a file or a folder of axKit's own folders answers no request, and its title says so. Kept. The class never, N-3. SR-28.
- A window started by a run judges the paths it was started on again before it opens anything, and passes that mark to nothing it starts. Replaced in part by D31; kept of it: The window judges its paths again and passes the mark to nothing it starts. Its close is no longer any asker's: a window opened at a program's request is closed only by that same program, besides his hands (D31, N-10); how the same program is known again is not designed. SR-29.
- Every pipe of axKit's is open to this Windows account alone, and a client connects only to a pipe this account owns. Kept. SR-30.
- A request on a pipe has a largest size, and a client that sends no line in time is let go. Kept. SR-31.
- The log of axKit Tools writes a line for every call before the answer goes, a sensitive window's results by their kind alone. Kept. Switching it off is the class never, N-4. SR-32.
- No client's text can break a line of the log. Kept. SR-33.
- What a window said while its door was closed is never handed to a program later. Kept. SR-34.
- The automation channel of a test run answers only a client that proves the run's secret. Kept. The steps of keys, typed characters and templates reach only the windows the run started on its own desktop (D7). SR-35.
- The typed tools over axList's lists add an item only while control is on there, never change or delete one, and never reach a list in axKit's own folders. Replaced in part by D20; kept of it: The typed tools never change or delete an item and never reach a list in axKit's own folders. An add is Edit here in an item window and lands in the inbox (AX-11.24). SR-36.
- A hotkey window is on top of other programs only while its door to a program is closed. Kept. SR-37.
- axkit_open opens only an app whose door is open, read again just before the start, and only on a full path of this computer that goes through no link, exists and is of a kind the app opens, handed over as a list of arguments. Kept, with D18. axkit_open is judged by what is set for all of axKit and always asks (plan statement 81). SR-105.
- While a notice or a question withheld from a program is open, a control gives its name without its value, and a field that is not the window's text for a program gives its name, never its text. Kept. The class never, N-9 and N-5. SR-106.
- Every question about a program's run, its explanation and the licence with his agreements are withheld from a program: it reads their title alone. Kept. The class never, N-5. SR-107.
- A command whose question could not show what it would send is never offered to a program. Kept. A paste asks each time (CR-20, CR-98); a template put in is the question U-15 and axClipboard's Paste is his hands' alone (CR-67); where the alert cannot show the whole of what would be pasted, the command stays out of a program's reach, as this rule says. SR-108.
- A window keeps a small closed number of a program's requests waiting for him; one more is asked in a notice instead of joining the line. Kept. SR-109.
- A window that is not shown, or that he put away, answers a program nothing. Kept. A session answer outlives the hiding (D4); the hidden window still answers nothing while it is hidden. SR-110.
- What is on in a window is read at every request before anything of the window is read or done, and again at his yes before the command runs. Kept. SR-111.
- The text of a program's run is one line of a largest length, typed only into a field the run's own command opened, never into a field that hides what is typed; the tool that moves the focus to a field types, checks and presses nothing. Kept. The class never, N-9. SR-112.
- axMCP's own protocol answers to a server, which carry no text of his or of an assistant's, go without asking the send door. Kept. SR-113.
- The headings of the explanation of a program's request, and of its question's text, are axKit's own: a line of a text that is not axKit's starts no heading, no code block and no comment. Kept. SR-121.
- An app is started for a program's request only when he has pressed no key and moved no mouse for three seconds; the window and the broker each ask just before starting. Kept. SR-122.

## The decisions the table follows

Each says by whom it is: the maintainer, or the assistant's reading, which is his to refuse.

- A window has seven permissions and no ladder among them, each on or off by itself: Programs may ask (Ask), Programs may read (Read), Programs may edit here (Edit here), Programs may move my focus (Move my focus), Programs may send to my apps (Send to my apps), Programs may run commands (Run commands), Programs may change settings (Change settings). Ask is the door: every other permission acts only while it is on. Some have boxes, a consent given ahead for one kind of act, which then goes without a question. Where a permission may be set follows its reach. (docs/axKit/SPEC.md AX-11.18.) By the maintainer. D1.
- The askers are a closed list: his hands, never limited; a program, which is every other asker until the handshake is built and tested; and two proved askers, a proved axHelp and a locked workflow's run, known by the door and the proof of the handshake, never by anything a request carries. An exception is named data, one row with the proved asker, what it concerns and its reason, changed at the maintainer's word alone and working only with its proof. All of this holds against a program that reaches axKit only through its doors, not against one that runs as him. By the maintainer. D2.
- Run commands: free text to the program under the window, a start of a program, an address opened, a process ended. It asks, with the alert's four answers: every free text sent, with the whole text shown; every start; every address. Interrupt and Escape to the window's own program do not ask, nor a path under the folder the window is on named to be listed, read or shown inside an axKit window. A yes for the session to a send covers every later send in that window, and that alert says so. Box Run without asking, at the role Delegate, ends these questions; Run commands and its box are given for the session alone. By the maintainer. D3.
- A program's request past what is on raises an alert in its window, which can give only the one command it names, with four answers: deny once, deny for this session, allow once, allow for this session. A yes for the session covers that one command in that window until the window's session ends. What ends a session's answers by default includes Windows locking, the computer sleeping, his switching away or signing out, a remote session ending and a hotkey window put away, in every app's list (AX-11.16; R7). One command of his ends every answer he gave for a session at once. By the maintainer. D4.
- A text or a selection a program places where his own next key sends it or acts on it is judged by what that key will do with it, not as a plain write. No program composes in a field where his Enter has a large consequence: it puts the line on the clipboard and he pastes it himself. By the maintainer. D5.
- Change settings: a program may ask to change an app's own setting by its name, through the settings store, a question each time, with no yes for the session, for the session or one app, never as axKit's default; until the store is built, settings are his hands' alone. Each setting's row says what a change of it is: one that would switch off or silence what tells him a program acted, one the table marks as trust, and one that names a server, a network address, a program's path or a command line are never a program's; Start with Windows is never an ordinary program's; only a locked workflow's run and a proved axHelp, under password protection (D40, N-20). To read: with Read on, a program reads a closed list of an app's switches and values, through that app's own window; each app's list is in this table. By the maintainer. D6.
- A workflow may do anything but what no program does. Its second consent lists each act a confirmation covers and each change of a permission it will request. After his consent he may lock it as approved: a locked workflow rests in axWorkflow's encrypted database, read by axWorkflow after his master password typed there, for as long as the unlock's type says (D42), and nothing is signed (his answer of the evening of 2026-12-25, which drops the signed lock over a content mark). Only a locked workflow acts in a window he already has open, by named commands through that window's gate, each judged by this table as a call is; a workflow that is not locked acts only in the windows its own run started (R4). A workflow's keys, typed characters and clicks, locked or not, reach only the windows the run started on its own desktop. No workflow changes a permission or turns Ask on itself: a locked one requests of him each change its consent listed, raised at the run as a grave alert (R1, R6; his decision of 2026-12-25, reading his answers strictly). A locked workflow still meets at every run, as grave alerts: a lasting widening of a permission, ending the screen reader, an act whose target is known only at the run, each change of a permission it requests, and ending one of axKit's own processes (R5). A run is started by his hands in axWorkflow's window and by nothing else, for now. By the maintainer. D7.
- There are two kinds of app, protected and ordinary, sorted by one fact: whether what the app holds is a secret (his ask and his answers of 2026-12-25). The one list of the protected apps, each with its state, is docs/axKit/trust.json, and this table keeps no list of its own: the member protected of an app here says what is decided and is held to that table, the member sensitive what the code does today. The main app, named axHome by his answer of the night of that day, which holds the inbox and the management of all of axKit, is protected and has no row here until it is an app of the bundle. An app is protected exactly when its data class is secret, one fact (his answer of the same night): axHelp, axWorkflow and axHome get the class secret in the one change that makes axChatLocal ordinary, and a test holds the two as one set. Ordinary by a decision of that day: axTemplate, until it folds into axPass after phase 4, its templates plain files until then (his answer, given twice, which takes back his answer of that morning until the fold); axTerminal and axMCP, whose danger is what runs and is held by the kept command line rule (D41); axList. A protected app's window answers no program: Ask cannot be turned on there, by the key, a form, a stored value or any asker; it has no Permissions form and no role; no program starts it or hands it a file; no step of a workflow reaches it. What a protected app keeps rests in encrypted databases of the protected store, built with its unlock in layer d, under the master password of all of axKit, axPass's own (plan statement 79; decided, not built). Stored data has one unit, the database, encrypted or not, locked or unlocked, with no state on a folder or an item; the password is asked only after his own key, in the app he is in; an unlocked database is read by axHelp and axWorkflow, each after his password typed in that program, and changed by his hands alone; an ordinary app may keep encrypted databases too, invisible to programs, its window closed to programs whole while one is unlocked in it (his answers of the evening of 2026-12-25; docs/axKit/trust.json, Stored data). His word for such a window, of that night: it is in use, and a program gets from it exactly the refusal of Ask off, with no reason. axChatLocal is a chat app under the permissions, treated as axChatCloud is in every rule, and the two become one axChat. By the maintainer. D8.
- Two roads, and only two. His own hands in the Permissions form, reached from three places, turn a whole permission or a role on, in the scopes its reach allows. A program's request past what is on raises an alert, and the alert can give only the one command it names: a program never asks for a whole permission. So every command needs a name and a plain sentence an alert can say for it. By the maintainer. D9.
- Four kinds of act confirm whatever is on, in every role and with every box ticked, each a grave alert with allow once, deny once, deny for this session and no yes for the session: a lasting widening of what programs may do; a change of what will run later without him (Startup, a scheduled start); a delete nothing brings back; ending a program the window did not start. A change of a setting asks each time under its own permission. His hands are never asked these; a program always is; a workflow has them in its second consent. By the maintainer. D10.
- Ask, the door: while it is off in a window, every request from an asker that is not his hands is refused there, with no alert; while it is on and nothing else is, each request raises the alert. Every window starts with Ask off where he has set nothing. One key in every window, the same everywhere, turns Ask on and off and says the new state: a capability of his hands only. By the maintainer. D11.
- No program changes what programs may do (plan statement 45a), and no question offers a program a change of a permission. Two exceptions, each a row of the askers' exceptions and working only with its proof: a locked workflow, for the changes its second consent listed, and a proved axHelp; each only requests the change of him as a grave alert, neither turns Ask on, each may only request that he turn it on (R1), and neither reaches a protected app. By the maintainer. D12.
- The grave alert (plan statement 56a; R2, R6): its class is closed: the four confirmations; the acts of a locked workflow that ask at every run; any change of a permission a proved axHelp or a workflow requests, the request of Ask included; and an act a box's named exclusion keeps out of the box. Joined at his word on the night of 2026-12-25, for 6: a program's change of a kept command line (D41). It starts on allow; every answer is given by the special gesture; Shift+Escape closes it. Every other alert of a program is ordinary. By the maintainer. D13.
- Edit here: what the window holds changes, in the window's memory, and he is not moved; typing into the window's own fields, the moves, formatting, Undo and clearing. Its only two ways out are the window's own file and the clipboard. Box Save without asking and box Copy without asking, at the role Assistant, for the session or one app (R3); a paste by a program asks every time, and no box covers it. In an item window a program's change goes to the inbox, and the Save box is not offered there. By the maintainer. D14.
- Move my focus: he is moved, his focus, caret or row, a filter, an opening inside the window, and so what the screen reader says next. No content changes and nothing goes out. A path opened by such a command outside the folder the window is on asks. No boxes; for the session or one app. By the maintainer. D15.
- Send to my apps: handing something from this window to another axKit window, or opening another axKit window with an argument, which the receiving window judges as a program's request by its own permissions; and writing a file other than the window's own: Save as, an export, a new file, a rename, a move, a delete. It reaches no program that is not axKit. Box Write without asking, at the role Operator, for the session alone (R3); a delete nothing brings back confirms either way. No program starts a protected app or hands it a file. By the maintainer. D16.
- What no program does, whatever is on and whatever the role: the class never of AX-11.21. The permissions guard axKit's own program files and nothing else of that kind: every other file, another program's settings and history among them, the files Claude Code obeys and git's settings included, is an ordinary file under the permissions, with the third confirmation for a loss nothing brings back (his answer of 2026-12-24). Nothing that changes a permission, a setting of axKit's or what Windows starts is reached by a side door: it is judged at the door by the path written. By the maintainer. D17.
- The tools of axKit Tools that name no window are judged by the permissions set for all of axKit: what is set for every app as Read; opening an app counts as Send to my apps, which is never set for all of axKit, so axkit_open always asks. The spoken steps of a workflow are free in windows the run started on its own desktop; the speech of a window of his is given to a locked workflow alone where every permission of that window is on, from that window's own record, never the screen reader's capture. By the maintainer. D18.
- Program state a program's call causes (a recent list, axCalc's line, a speed, a place remembered, a sort) is not written. Clearing is Edit here, like Backspace in a field, and each clearing gets an undo held in memory. The undo moved out of 6, to 7.0, by his word of the evening of 2026-12-25 on the scope of 6 (plan statement 71); until it is built a clearing keeps the permission it has today (plan statement 91). By the maintainer. D19.
- A program's change in an item window of an ordinary app waits in one inbox for his approval, the standard inbox: axList first, and axTemplate while it is an ordinary app, until it folds into axPass (the member itemWindow of an app here marks these, held to docs/axKit/trust.json). Only his hands write directly; every program lands in the inbox, whatever box is ticked. Who writes past the inbox is the list of the askers' exceptions, changed at the maintainer's word alone: a proved axHelp and a locked workflow, a kept command line apart (D41). His words of 2026-12-25 make two inbox frameworks of it, decided and not built: the standard inbox, and the secure requests, for what a program asks of a protected app and for a program's change of a kept command line, read inside the app, while the inbox of axHome says only that one waits; both are drawn at one design sitting as one list component. By his word of the evening of 2026-12-25 on the scope of 6, the standard inbox and the secure requests' component moved out of 6, to 7, their design with them; until they are built a program's change in an item window is taken as it is today. His answers of the night of that day, decided and not built: one editor at a time, the unit what one Save writes, held while it has unsaved changes with no timer, so that a change from anyone else, a proved axHelp and a stored workflow among them, is refused at once with the outcome held by his edit, tried again after his save and logged; in 7.0 those refusals become rows of the standard inbox. axWorkflow left the item windows when it became a protected app. axMCP left them as well: a server is a kept command line, so a program's add, change or removal of one is a secure request and no entry of the standard inbox. The assistant's note, not his word: this table has no outcome 'waits as a secure request' yet, and none for the grave alert that a program's change of a kept command line raises in 6 (D41; the outcomes of a call are a table of layer a, docs/axKit/plan.md, "The designs owed before layer a"); until it has, a server's rows stay sorted as his hands' alone (CR-12, X-6), and what else a program changes in axMCP's list, its order or a section, reads as plain Edit here. By the maintainer. D20.
- A role is a named set of permissions and boxes, each holding everything of the one before: Requester (Ask), Reader (Read), Editor (Edit here), Assistant (Move my focus and both boxes of Edit here), Collaborator (Send to my apps), Operator (Run commands and Write without asking), Delegate (Run without asking and Change settings). A role may be given in a scope only where everything it holds may be set there. By the maintainer. D21.
- The duties of an alert, which follow from the security reading: an alert in a window that is not in front sounds once, takes no focus and waits; the minute of silence after a No stays; deny for the session ends the asking for that command in that window; an alert never takes his first key; the alerts of several windows queue; one command of his ends every standing answer at once. His answer of 2026-12-25: the duties stand, and the alerts gather in an inbox, the first view of the main app (since the night of that day its first region of five, the priority inbox of axHome), opened by a global hotkey, where he reviews the requests and either opens the window to approve there or approves or denies from the inbox. His answers on its design, of the same day, decided and not built: a program's own question is listed and answered in the inbox; a grave alert is answered there, to allow and to deny, by the same special gesture as in its window; the inbox carries his answer to the window that asked as a third proved role of the handshake, shipped all at once; the main app, axHome, is closed to every program, left out of pictures of the screen and protected; the inbox lists the answers that stand for a session, each of which he can end; and the app is built in phase 3, part by part, the gate's side of the inbox in layer b and its window in layer c after the run key (docs/axKit/plan.md, statement 74a; docs/axKit/trust.json). His answers of the night of that day on the outcomes of a call, decided and not built: a request that waits has no timer, and ends by his answer, his command that ends every answer, the session's end or the asker leaving; its id is not spoken in the quick review; and every request has a details page, a full-page form with all its details, the id among them, in a Markdown pane, and a button for every action, reporting included. Each request still shows in its own window, and a window never depends on the inbox. By the maintainer. D22.
- The statement of a workflow takes the place of axWorkflow's present rule of consent. Until it is built, today's specification and the guide's warning stand: no stopgap. By the maintainer. D23.
- The names a person hears are the seven of D1, Change settings among them (R8), and the sensitive apps are called the protected apps. By the maintainer. D24.
- The unasked zone of a window (D3) is the folder his own hands last put the window on. A program's move of the folder, up, back or to a place it names, widens nothing: what a program then reaches outside that folder is a path it names, and asks. (his answer of 2026-12-25). By the maintainer. D25.
- A command with no row in the command inventory is by his hands only, and an alert never names one: the safe default for anything new. Every command is to be sorted and assigned in the table; a command that fits no app belongs to the planned main app, the management window, named axHome that night, and a check makes an unsorted command fail (his answer of 2026-12-25). By the maintainer. D26.
- Every rule of the security record under the tools' door is kept as it stands unless a decision of the maintainer replaces it, and nothing is dropped without his word. The paths and the windows those rules close are in the class never, above all seven permissions, every box and every role. (his answer of 2026-12-25). By the maintainer. D27.
- Start as administrator is his hands' alone (N-19): it starts a program with the rights of an administrator of this computer, which no permission describes. (his answer of 2026-12-25). By the maintainer. D28.
- A yes for the session to a start, a path or a command that acts on rows or a selection holds only for what the alert named (S32); a yes for the session to a send covers every later send in that window (Q9). By the maintainer. D29.
- A template's text is what his own hotkey later types into the program in front: a change of one is Edit here in axTemplate, an item window, and needs Run commands as well, judged by what that key will do. His answers of 2026-12-25, in their order: this stands for now (Edit here and Run commands), with an analysis asked for; then, on that analysis, axTemplate protected like axClipboard and this reading retired; then, asked twice whether axTemplate is protected on its own before it folds into axPass, "Ordinary until the merge". So axTemplate is an ordinary app and an item window until the fold after phase 4, and this reading stands until then: the retiring takes effect only at the fold into axPass, by his yes of the evening of 2026-12-25 (docs/axKit/trust.json, axTemplate). By the maintainer. D30.
- Exit and Quit end axKit's own process of that app: the class never, N-10. A window opened at a program's request may be closed only by that same program, besides his hands; otherwise it behaves as a window he started, separated from the apps only by not being of the process that started it (his answer of 2026-12-25, which changed the reading). How the same program is known again, his answer of the same day: only a proved opener (an axKit window, a proved axHelp, a locked workflow's run) gets a closing token for the window it opened, and Close takes the token; a window any other program asked for behaves as one he opened himself (decided, not built). By the maintainer. D31.
- The command palette stays out of every program's reach (SR-10, kept): its field runs whichever command of the window it names, as his own, so no one permission covers what his next key does there. The same holds for the menus (his answer of 2026-12-25, which extended the reading): programs reach a window only through the API, a command by name through the gate; no door opens a menu, types into the palette or sends a key, so that the menus, the palette and the keys are away from every program alike. The doors are to offer command rows by name and no tool that opens a menu, sends a key or types into the palette, and the automation channel exists only in a run, for the run's own windows (AU-5.3); a check is to hold it (layer a): the one that exists is the palette's refusal, McpRun.PaletteNotForTools. What cannot be enforced is a program running as him that sends keys at the operating system level (SendInput), the threat model's line (AX-11.13). By the maintainer. D32.
- Ask about this window opens axHelp, a protected app, and hands it what the window shows: the class never, N-11. (his answer of 2026-12-25). By the maintainer. D33.
- Interrupt, Send Escape and Stop the reply go to the window's own program and ask nothing, under Run commands, as Interrupt and Escape do in plan statement 42. Stop the reply is added to the two acts that statement frees from asking: a widening, accepted (his answer of 2026-12-25). By the maintainer. D34.
- The clipboard's picture brought in is a paste: Edit here, asked every time. axFile's Paste writes files into the folder: Send to my apps, and a paste. (his answer of 2026-12-25). By the maintainer. D35.
- Each setting's classification: a setting marked trust is never a program's (N-16), but those that decide what programs may do (N-6), the record of his agreements, which is axKit's own file (N-1), and the kept key (N-9); a remembered place, a recent list or a history is program state (N-17); Claude Code's model and effort are set by a send (Run commands); Start with Windows is never an ordinary program's; only a locked workflow's run and a proved axHelp, under password protection (D40, N-20); every other setting is Change settings. (his answer of 2026-12-25). By the maintainer. D37.
- A sort a program's call causes reorders the list he is in, as a filter does: Move my focus, and the sort is not written (N-17). A speed is program state as well; what lets a program change what axMedia plays stays the question U-2. (his answer of 2026-12-25). By the maintainer. D38.
- The steps of keys, typed characters and templates are Run commands, whose effect axKit cannot state from the file; they reach only the windows the run started on its own desktop. (his answer of 2026-12-25). By the maintainer. D39.
- Start with Windows is never an ordinary program's: the assistant's reading that it become Change settings with the second confirmation is refused, and it keeps the mark trust against every other asker (N-20, his answer of 2026-12-25). Two askers may ask for its change, under password protection: a locked workflow's run (his word then: locked and signed; nothing is signed since the evening of that day), so that he can send a start-up set-up script that the user locks and runs, and a proved axHelp over the trusted path, with the other operations that only axHelp and axWorkflow can do, under password protection (AE-7, AE-8; his answer of 2026-12-25). By his yes of the evening of that day the change of either is a secure request that he answers himself with the master password, and neither changes it alone (D41). Which password guards it, his answer of the same day to the question whose password the master password is: axPass's own, one for all of axKit, while a KeePass database keeps its own. The second confirmation, C-2, is the assistant's reading. By the maintainer. D40.
- The kept command lines, one rule (his answer of 2026-12-25 on the analysis he asked for, plan statement 48a; decided, not built). A kept command line is anything stored that axKit will start again: a shell of axTerminal, a server of axMCP, an Open with program of axFile, an action of a list of axList, the server program of a chat connection, a workflow's run step, and Start with Windows. It is changed only by his hands or by a secure request that he answers, never through the standard inbox, and no asker writes past his answer, neither a proved axHelp nor a locked workflow's run. Its first start is his hands' alone, agreed for that exact line, and that yes is kept in an encrypted database of axHome, the main app: an ordinary window asks axHome over the proved connection whether that exact line is approved, the one question of the handshake's fourth proved role, an axKit window (his answer of the night of 2026-12-25; docs/axKit/trust.json, RA-11); unlocked, the line starts with no question, and locked, the window asks him for that one start and never starts it silently (his answer of the evening of 2026-12-25). In 6, where the secure requests are not built, a program's change of a kept command line raises a grave alert that he answers on the spot, and is not refused (his answer of the night of 2026-12-25, "Ask me each time", against the recommendation); the secure request takes that seat in 7.0. It is a rule about an act, the same in a protected app and an ordinary one, so axTerminal and axMCP stay ordinary apps. What runs once stays the alert of Run commands; its standing answer, "Allow every text a program sends here until this session ends", becomes a grave answer. axHelp adds no MCP server and no other outside thing for now, and a connection to a local model is not trusted (his words of the same day). Where this rule meets D40 on Start with Windows, his yes of the evening of 2026-12-25 settles it: the change a locked workflow's run or a proved axHelp may ask for there is the secure request of this rule, which he answers himself with the master password, and neither changes it alone (docs/axKit/trust.json, RA-3). By the maintainer. D41.
- The designs before layer a, his answers of the night of 2026-12-25, decided and not built (docs/axKit/plan.md, "The designs owed before layer a"). A command's row has an id, table.name, whose first part names a table of rows from a closed list and never an app; the tables are named for what the apps become: reader, chat, template (until the fold into axPass) and home, where the commands of no app go (D26). A setting's name is plain words in the form of a command's id (bundle.font-size), what he says and types to axHelp, and not the code's name: the ids of the member settings here are the code's names of today, and are renamed once, when layer a keys this table by those names. The question a command itself raises stands on its row by its kind (confirm, name, path, choice, secret); a question of the kind secret may be answered beforehand by a stored workflow, from the encrypted store it reads (docs/axKit/trust.json, RA-1). A call's origin is one record, the door, the proved role, the path and the consent, from which the asker is worked out and which no request states; a read of an unlocked database by axHelp or axWorkflow carries a consent of its own kind, named for the password, and each of the two opens the sealed file itself. The handshake proves four roles: axHelp, a run, the inbox of axHome and an axKit window, which asks axHome only whether an exact kept command line is approved. The test door is decided with them, on the analysis he asked for: a test run that is counted as his hands exists only in a Test build, decided when the program is compiled; the tests and the window scripts move to that build, and three checks prove that the shipped Release has none of it; the shipped window refuses the automation channel in a protected window and in a run whose settings folder is not a run's own; and the channel itself ships, for axWorkflow's runs (docs/axKit/trust.json, the askers). Every unlock has a type, his words of the same night: for this operation, for the session, or one of a few timed choices; he picks the type and then types the password. By the maintainer. D42.

## The seven permissions

- "Programs may ask", in short Ask, the door. Ask: requests from every asker but his hands reach this window at all; every other permission acts only while it is on. Set for: axKit's default, or this app, or this session. No boxes.
- "Programs may read", in short Read. Read: a program sees what the window shows and holds, its state and its closed list of settings, and nothing changes. Set for: axKit's default, or this app, or this session. No boxes.
- "Programs may edit here", in short Edit here. Edit here: what the window holds changes, in the window's memory, and he is not moved; its only ways out are the window's own file and the clipboard. Set for: axKit's default, or this app, or this session. Boxes: Save without asking, at the role Assistant, for this app or this session, ending the asking by own-save; Copy without asking, at the role Assistant, for this app or this session, ending the asking by clipboard.
- "Programs may move my focus", in short Move my focus. Move my focus: he is moved, his focus, caret or row, a filter, an opening inside the window, and so what the screen reader says next. Set for: this app, or this session. No boxes.
- "Programs may send to my apps", in short Send to my apps. Send to my apps: something is handed to another axKit window, which judges it by its own permissions, or a file other than the window's own is written. Set for: this app, or this session. Boxes: Write without asking, at the role Operator, for this session, ending the asking by file-write.
- "Programs may run commands", in short Run commands. Run commands: free text to the program under the window, a program started, an address opened, a process ended. Set for: this session. Boxes: Run without asking, at the role Delegate, for this session, ending the asking by sent-text, program-start, address, path.
- "Programs may change settings", in short Change settings. Change settings: a program asks to change an app's own setting by its name, a question each time with no yes for the session. Set for: this app, or this session. No boxes.

## The roles, each holding the one before

- Requester: adds Ask. Given for: axKit's default, or this app, or this session.
- Reader: adds Read. Given for: axKit's default, or this app, or this session.
- Editor: adds Edit here. Given for: axKit's default, or this app, or this session.
- Assistant: adds Move my focus, save-without-asking, copy-without-asking. Given for: this app, or this session.
- Collaborator: adds Send to my apps. Given for: this app, or this session.
- Operator: adds Run commands, write-without-asking. Given for: this session.
- Delegate: adds run-without-asking, Change settings. Given for: this session.

## The four confirmations, whatever is on

- A lasting widening of what programs may do: an app's or axKit's permission, axKit Tools' switches, a folder's full permission in axChatCloud, Claude Code's permission mode. No program may ask for one (N-6); it is met only by the two proved askers, and at every run of a locked workflow. Commands that meet it always: 0. C-1, from D10, D12.
- A change of what will run later without him: Startup, a scheduled start. Commands that meet it always: 0. C-2, from D10.
- A delete that nothing brings back: outside the Recycle Bin, emptying it, an overwrite no undo holds; not a Save of the window's own file, not a clearing with its undo. Commands that meet it always: 3. C-3, from D10.
- Ending a program the window did not start. Commands that meet it always: 4. C-4, from D10.

## The grave alert, a closed class

The grave class is closed (AX-11.20; R2, R6): an alert of it starts on allow, every answer is given by the special gesture, and Shift+Escape closes it. Every other alert of a program is ordinary.

- The four confirmations, C-1 to C-4.
- The acts of a locked workflow that ask at every run: a lasting widening of a permission, ending the screen reader, an act whose target is known only at the run, ending one of axKit's own processes.
- Any change of a permission a proved axHelp or a workflow requests of him, the request that he turn Ask on included.
- An act that a box's named exclusion keeps out of the box (the member exclusions).
- In 6, a program's change of a kept command line, which he answers on the spot (D41; his answer of the night of 2026-12-25, decided and not built).

## The named exclusions of the boxes

The named exclusions of the boxes (AX-11.18): an act a box never covers, asked as a grave alert even with the box ticked. Each is added at the maintainer's word alone; the list is empty until he names one.

None yet.

## The two roads to a permission

- By his own hands: a whole permission, a box or a role, for the session, or the app, or a default of axKit. The Permissions form, one kind of form reached from three places. Where a permission may be set follows its reach: Ask, Read and Edit here in all three scopes; Move my focus, Send to my apps and Change settings for the session or one app; Run commands for the session alone. The boxes Save without asking and Copy without asking for the session or one app; Write without asking and Run without asking for the session alone, never stored (R3). A protected app has no Permissions form. Nothing of the class never is opened by either road.
- By a program's request past what is on: the one command the alert names, for once, or the session. The window's alert names one command in words a person understands alone; a yes for the session covers that command, in that window, until its session ends (D4), a send every later send (D3), a start, a path or rows only what the alert named (D29). A window with Ask on and nothing else still raises it; a window with Ask off raises none. A program never asks for a whole permission (D9), and none names a command that has no row (D26). The grave alert is a closed class (the member grave): it starts on allow, every answer is given by the special gesture, Shift+Escape closes it, and it has no yes for the session (R2, R6).
- An alert names a command by its label and its menus as the inventory gives them, after the window's app: the label, then 'in the' and the menus; a key with no menu item by its label and 'a key with no menu item'. The page starts each command's line with these words. Where a rule has the member alertSays, the alert says that sentence as well.

## What a capability reaches

- in-window: It stays in the window: what the window shows or holds.
- moves-him: It moves him: his focus, his caret, his row, a filter on his list, or what is around him in the window; so it reaches what the screen reader says next.
- another-program: It reaches another program: one is started, ended or handed text, or the clipboard, which every program reads, is set or read.
- no-undo: No undo of the window brings back what it took or ended.
- new-session: A window opens, or another window of axKit is reached: a new window is a new session.
- permissions: It reaches what decides what a program may do afterwards, or what he hears of it: a permission, an agreement, a switch of trust, a setting of that kind.
- his-next-key: It places a text or a selection where his own next key sends or acts on it (D5).
- outside-files: It reads or writes a file or a folder of his outside the window's own content.
- network: It leads to a request over the network, by axKit or by the program it starts.

## What asks

- sent-text: A free text sent to the program under the window (a shell, Claude Code, an MCP server): the alert each time with the whole text. A text typed into whatever program is in front is no send of this kind (U-15). Its yes for the session covers every later send in that window, and the alert says so (D3). Ended by the box: Run without asking.
- program-start: A program start: the alert each time with the program and what it is started on. Its yes for the session holds only for what the alert named (D29). Ended by the box: Run without asking.
- address: An address opened: the alert each time with the whole address, axKit's fixed ones among them (D3). Ended by the box: Run without asking.
- path: A path the program names: the alert each time with the full path. A path under the folder his own hands last put the window on, named to be listed, read or shown, is unasked, and a program's move of the folder widens nothing (D25); a path of the class never is refused, asked or not. Its yes for the session holds only for what the alert named (D29). Ended by the box: Run without asking.
- file-write: A file other than the window's own written, renamed, moved or deleted: the alert each time with its full path, unless Write without asking is ticked (D16). Ended by the box: Write without asking.
- own-save: The Save of the file the window itself holds: the alert each time, unless Save without asking is ticked (D14). Ended by the box: Save without asking.
- clipboard: A copy or a cut to the clipboard: the alert each time, unless Copy without asking is ticked; said as it happens with its first words (D14). Ended by the box: Copy without asking.
- paste: A paste by a program: the alert every time with the whole text; no box covers it, and a clip marked private is never pasted by a program (D14). No box ends it.
- setting-change: A change of a setting by its name: the alert each time with the setting's name, its value now and the value asked, and no yes for the session (D6). No box ends it.

## Counts

- Commands: 2294 rows of the inventory in 18 apps. Sorted: 2228, of them 614 with an open question on their line. Not sorted, undecided: 66.
- Read: 26 commands.
- Edit here: 237 commands, 45 of them asking each time, 2 of them meeting a confirmation.
- Move my focus: 630 commands, 13 of them asking each time.
- Send to my apps: 345 commands, 110 of them asking each time, 1 of them meeting a confirmation.
- Run commands: 121 commands, 110 of them asking each time, 4 of them meeting a confirmation.
- Change settings: 135 commands, 135 of them asking each time.
- What no program does: 734 commands: N-1 90, N-5 2, N-6 108, N-7 1, N-8 18, N-9 6, N-10 20, N-11 92, N-12 1, N-14 3, N-15 1, N-16 369, N-18 18, N-19 1, N-20 4.
- By asker: 1213 commands that a program, a proved axHelp and a locked workflow's run may ask under their permission; 104 that a proved asker alone may ask, by its exception; 911 that no asker but his hands reaches, of them 435 in a protected app.
- Needing a second permission as well: 152 commands.
- Tools of axKit Tools: 14. Kinds of step of a workflow: 51, of them 17 that axKit cannot state from the file or states only for some commands. Settings: 133, of them 27 a program may ask to change, 106 no program changes, 91 with the mark trust, 80 on an app's closed list to read, 44 not read, 9 whose reading is undecided.
- Undecided: 8 questions. Rules: 107. Exceptions: 10. Never: 20. Askers' exceptions: 8. Rules of the security record: 48.

### By app

- axCalc: 96 commands. Read 0, Edit here 11, Move my focus 19, Send to my apps 16, Run commands 2, Change settings 9, no program 34, undecided 5. Its windows start with Ask off where he has set nothing (D11).
- axChatCloud: 144 commands. Read 0, Edit here 3, Move my focus 21, Send to my apps 19, Run commands 16, Change settings 9, no program 73, undecided 3. Its windows start with Ask off where he has set nothing (D11).
- axChatLocal: 115 commands. Read 1, Edit here 4, Move my focus 23, Send to my apps 17, Run commands 7, Change settings 8, no program 50, undecided 5. Its windows start with Ask off where he has set nothing (D11).
- axClipboard, a protected app: 88 commands. Read 2, Edit here 4, Move my focus 19, Send to my apps 15, Run commands 2, Change settings 6, no program 38, undecided 2. Its window answers no program: no asker but his hands reaches any of it (D8).
- axDown: 152 commands. Read 0, Edit here 35, Move my focus 48, Send to my apps 21, Run commands 4, Change settings 7, no program 35, undecided 2. Its windows start with Ask off where he has set nothing (D11).
- axFile: 161 commands. Read 1, Edit here 13, Move my focus 47, Send to my apps 43, Run commands 7, Change settings 8, no program 39, undecided 3. Its windows start with Ask off where he has set nothing (D11).
- axHelp, a protected app: 84 commands. Read 2, Edit here 1, Move my focus 12, Send to my apps 17, Run commands 4, Change settings 9, no program 37, undecided 2. Its window answers no program: no asker but his hands reaches any of it (D8).
- axJSON: 130 commands. Read 0, Edit here 25, Move my focus 36, Send to my apps 21, Run commands 4, Change settings 7, no program 35, undecided 2. Its windows start with Ask off where he has set nothing (D11).
- axList, an item window: 189 commands. Read 3, Edit here 34, Move my focus 58, Send to my apps 18, Run commands 23, Change settings 9, no program 41, undecided 3. Its windows start with Ask off where he has set nothing (D11).
- axMCP: 129 commands. Read 2, Edit here 10, Move my focus 41, Send to my apps 15, Run commands 11, Change settings 6, no program 41, undecided 3. Its windows start with Ask off where he has set nothing (D11).
- axMedia: 130 commands. Read 1, Edit here 12, Move my focus 38, Send to my apps 19, Run commands 4, Change settings 6, no program 35, undecided 15. Its windows start with Ask off where he has set nothing (D11).
- axOpen: 90 commands. Read 3, Edit here 1, Move my focus 18, Send to my apps 16, Run commands 3, Change settings 6, no program 40, undecided 3. Its windows start with Ask off where he has set nothing (D11).
- axPass, a protected app: 149 commands. Read 2, Edit here 25, Move my focus 48, Send to my apps 18, Run commands 4, Change settings 6, no program 44, undecided 2. Its window answers no program: no asker but his hands reaches any of it (D8).
- axProcess: 121 commands. Read 2, Edit here 10, Move my focus 43, Send to my apps 16, Run commands 7, Change settings 6, no program 34, undecided 3. Its windows start with Ask off where he has set nothing (D11).
- axRead: 124 commands. Read 1, Edit here 5, Move my focus 49, Send to my apps 20, Run commands 4, Change settings 7, no program 35, undecided 3. Its windows start with Ask off where he has set nothing (D11).
- axTemplate, an item window: 152 commands. Read 4, Edit here 22, Move my focus 48, Send to my apps 20, Run commands 3, Change settings 11, no program 40, undecided 4. Its windows start with Ask off where he has set nothing (D11).
- axTerminal: 118 commands. Read 0, Edit here 4, Move my focus 21, Send to my apps 18, Run commands 14, Change settings 9, no program 48, undecided 4. Its windows start with Ask off where he has set nothing (D11).
- axWorkflow, a protected app: 122 commands. Read 2, Edit here 18, Move my focus 41, Send to my apps 16, Run commands 2, Change settings 6, no program 35, undecided 2. Its window answers no program: no asker but his hands reaches any of it (D8).

## The commands, a page an app

Under each permission what it lets a program do, then what no program does; one line a command, with its askers.

- [The commands every app has](capabilities/every-app.md): 67 in each of the 18 apps.
- [axCalc](capabilities/axCalc.md): 29 of its own.
- [axChatCloud](capabilities/axChatCloud.md): 77 of its own.
- [axChatLocal](capabilities/axChatLocal.md): 48 of its own.
- [axClipboard](capabilities/axClipboard.md): 21 of its own.
- [axDown](capabilities/axDown.md): 85 of its own.
- [axFile](capabilities/axFile.md): 94 of its own.
- [axHelp](capabilities/axHelp.md): 17 of its own.
- [axJSON](capabilities/axJSON.md): 63 of its own.
- [axList](capabilities/axList.md): 122 of its own.
- [axMCP](capabilities/axMCP.md): 62 of its own.
- [axMedia](capabilities/axMedia.md): 63 of its own.
- [axOpen](capabilities/axOpen.md): 23 of its own.
- [axPass](capabilities/axPass.md): 82 of its own.
- [axProcess](capabilities/axProcess.md): 54 of its own.
- [axRead](capabilities/axRead.md): 57 of its own.
- [axTemplate](capabilities/axTemplate.md): 85 of its own.
- [axTerminal](capabilities/axTerminal.md): 51 of its own.
- [axWorkflow](capabilities/axWorkflow.md): 55 of its own.

## The tools of axKit Tools

A tool is a program's request at that door, whoever calls it.

- axkit_apps (names no window): The apps, each with its verb and what axKit Tools may do there as he set it. Gives: Read. Reach: permissions. Reading a permission's value is Read; it names no window, and is judged by what is set for all of axKit as Read. D1, D18.
- axkit_windows (names no window): The open windows a program may read: an id, the app, the title. Gives: Read. Reach: in-window. It reads titles, which name files and folders, and changes nothing. A window whose Ask or Read is off is not on the list, nor is a protected app's. D1, D11, D18.
- axkit_window_state: One window's title, status bar, notice and focused control with its value. Gives: Read. Reach: in-window. It reads what the window shows; a hidden field reads as protected under every permission (the class never, N-9). D1.
- axkit_window_list: The items of the window's focused list, with the selected one. Gives: Read. Reach: in-window. It reads what the window shows. D1.
- axkit_window_text: The lines of the window's main text. Gives: Read. Reach: in-window. It reads what the window holds. D1.
- axkit_window_commands: The window's commands as its palette lists them, the settings with whether each is checked, the recent files. Gives: Read. Reach: in-window. It reads the menus, and of the settings they show only those on the app's closed list below; a recent file or folder is a path, which is not read. D1, D6.
- axkit_window_said: What the window announced to him since the last call. Gives: Read. Reach: in-window. It reads what he was told and changes nothing. D1.
- axkit_window_run: Runs one command of a window by its label, with a text for a command that asks for one. Gives: the permission of the command it names. The call has no permission of its own: it needs the one its command is sorted under in this table, and asks where that command asks. A command with no row it never runs (the member noRow), and a command of the class never it never runs. D1, D9, D26.
- axkit_window_field: Puts the focus on one field of the form a window shows, its text selected when asked. Gives: Move my focus. Reach: moves-him, his-next-key. It moves his focus and may select the field's text, which his next typing replaces; it types and presses nothing, the form stays his to fill and send, and it never reaches a control of the class never (N-5). D15, D5.
- axkit_draft_report (names no window): Opens the report form in the newest window with a draft in it, for him to read, change, send or cancel. Gives: Move my focus. Reach: moves-him, his-next-key. Needs as well: Edit here. Open question: U-14. The draft lands in a form, marked as an AI's draft, which it opens over him; only his own Send sends it (N-8). It names no window, and is judged by what is set for all of axKit, which is the question U-14. D18, D15, D14.
- axkit_task_lists (names no window, a typed tool): His axList lists as the open axList window reaches them, each with its place and its counts. Gives: Read. Reach: in-window. It reads what axList holds, and the open axList window answers for itself. D1, D18.
- axkit_task_items (names no window, a typed tool): The items of one axList list, each with its fields. Gives: Read. Reach: in-window. It reads what axList holds. D1.
- axkit_task_add (names no window, a typed tool): Adds an item to one axList list, with a title and field values. Gives: Edit here. Reach: in-window, his-next-key, another-program. In place of its own: Run commands where the list has an action that starts a program with an item's fields; where it cannot be told, the higher. The list's content changes and he is not moved; axList is an item window, so the add lands in the inbox. An item's fields are what an action of the list later starts a program with, by his own key: so in a list that has such an action it needs Run commands. D14, D20, D5.
- axkit_open (names no window): Opens an axKit app in a new window, on a file or folder or on nothing. Gives: Send to my apps. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. In place of its own: Run commands where the app runs a program; no program, N-11 where the app is a protected app; where it cannot be told, the higher. Opening an app counts as Send to my apps, which is never set for all of axKit, so it always asks; an app that runs a program is a start as well, and a path is a path the program names. Never a protected app. D18, D16, D3, D8.

## The kinds of step of a workflow

A step axKit cannot state from the file puts the workflow behind the first consent's warning and checkbox (D7). Keys, typed characters and templates reach only the windows the run started on its own desktop.

- mkdir: A fresh folder in the run's own folder. Gives: Send to my apps. Stated from the file. Reach: outside-files. Asks each time: file-write. It writes on the disk; the folder's name stands in the file. D7, D16.
- file: A file in the run's own folder holding a text. Gives: Send to my apps. Stated from the file. Reach: outside-files. Asks each time: file-write. It writes on the disk; the name and the text stand in the file. D7, D16.
- silence: A silent sound file in the run's own folder. Gives: Send to my apps. Stated from the file. Reach: outside-files. Asks each time: file-write. It writes on the disk; the name and the length stand in the file. D7, D16.
- run: A command line through the command interpreter. Gives: Run commands. Cannot be stated from the file. Reach: another-program, outside-files, network. Asks each time: program-start. The line stands in the file, and what the program it starts then does does not: axKit cannot state it, which puts the workflow behind the first consent's warning and checkbox. D7, D3.
- start: AxKit.exe with arguments: an app, on a path or on nothing. Gives: Send to my apps. Cannot be stated from the file. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. Needs as well: Run commands. In place of its own: no program, N-12 where the app is a protected app; where it cannot be told, the higher. A window opens. Its effect can be stated only for an app that starts no program, on a path written in the file; for an access layer, or with further arguments, it cannot. No step reaches a protected app's window, and a workflow that names one cannot run. D7, D16, D3, D8.
- launch: AxKit.exe with arguments, without waiting for a window: a start that hands over to an open window, or a background app started hidden. Gives: Send to my apps. Cannot be stated from the file. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. Needs as well: Run commands. In place of its own: no program, N-12 where the app is a protected app; where it cannot be told, the higher. As start; and the window it hands over to is known only at the run, which, for a window the run did not start, a locked workflow alone may reach. D7, D16, D3, D8.
- adopt: The window an app itself opened becomes the current one. Gives: Read. Cannot be stated from the file. Reach: new-session. It changes nothing, and it decides which window every later step acts in: which window it takes is known only at the run. D7.
- use: The n-th window the workflow started becomes the current one. Gives: Read. Stated from the file. Reach: in-window. It changes nothing; the window is one the workflow's own start step opened, by its number in the file. D7.
- away: The current window left, as when another window comes in front of it, and come back to a moment later. Gives: Move my focus. Stated from the file. Reach: moves-him. It changes no content: the window loses the front and gets it again, which takes the focus out of it and brings it back, and a hotkey window hides as it is left. D7, D15.
- keys: Key presses into the current window. Gives: Run commands. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. A key does whatever the control with the focus does with it at that moment: axKit cannot state it from the file, so it reaches only the windows the run started on its own desktop (SPEC AX-11.27); aimed at a window the run did not start, the workflow cannot run, and no key of a run reaches a permissions form. D7, D39.
- burst: Key presses posted all at once. Gives: Run commands. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. As keys: axKit cannot state from the file what the keys do, so it reaches only the windows the run started on its own desktop (SPEC AX-11.27); aimed at a window the run did not start, the workflow cannot run, and no key of a run reaches a permissions form. D7, D39.
- quick: Key presses at a person's pace. Gives: Run commands. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. As keys: axKit cannot state from the file what the keys do, so it reaches only the windows the run started on its own desktop (SPEC AX-11.27); aimed at a window the run did not start, the workflow cannot run, and no key of a run reaches a permissions form. D7, D39.
- walk: Keys pressed in turn in the focused text, the caret read before and after each. Gives: Run commands. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. As keys, though it is written for moves of the caret, so it reaches only the windows the run started on its own desktop (SPEC AX-11.27); aimed at a window the run did not start, the workflow cannot run, and no key of a run reaches a permissions form. D7, D39.
- held: One key held down, with presses while it is down. Gives: Run commands. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. As keys: axKit cannot state from the file what the keys do, so it reaches only the windows the run started on its own desktop (SPEC AX-11.27); aimed at a window the run did not start, the workflow cannot run, and no key of a run reaches a permissions form. D7, D39.
- type: Characters into the focused control. Gives: Run commands. Cannot be stated from the file. Reach: his-next-key, another-program. Asks each time: sent-text. The text stands in the file; where it lands, and so what the next key does with it, is known only at the run, so it reaches only the windows the run started on its own desktop (SPEC AX-11.27); aimed at a window the run did not start, the workflow cannot run, and no key of a run reaches a permissions form. D7, D5, D39.
- template: A template's text and keys typed into the focused control. Gives: Run commands. Cannot be stated from the file. Reach: his-next-key, another-program. Asks each time: sent-text. The template is read by its name at the step and may hold key presses; neither its text nor where it lands stands in the file, so it reaches only the windows the run started on its own desktop (SPEC AX-11.27); aimed at a window the run did not start, the workflow cannot run, and no key of a run reaches a permissions form. D7, D5, D39.
- menu: A menu command of the current window by its name in the palette. Gives: the permission of the command it names. Stated from the file only when the command it names asks nothing each time and acts on no row: it is no command of the Context menu, which acts on the row in hand at the run, no send, which sends what the field then holds, and no run or action, which starts a command line from his data. The command is named in the file, and this table sorts it; what it then acts on stands in the file only for a command that asks nothing and acts on no row. In a window the run did not start only a locked workflow names a command, through that window's gate, judged as a call is (plan statement 13). A command with no row it never names (the member noRow), and a command of the class never it never names. D7, D26.
- do: A command of the current window by its name, run by the key the window lists for it. Gives: the permission of the command it names. Stated from the file only when the command it names asks nothing each time and acts on no row, as for menu. As menu. D7.
- close: Closes the current window. Gives: Run commands. Stated from the file. Reach: no-undo. It ends the session of a window the run started; only the program that asked for a window may close it (D31, his answer of 2026-12-25; SR-29 as built lets any asker, to be changed), and such a close never discards unsaved work. D7, D17.
- wait: Waits a time. Gives: Read. Stated from the file. Reach: in-window. Nothing changes. D7.
- hold: For the next key step, the window's own thread is suspended for a moment and resumed. Gives: Run commands. Stated from the file. Reach: another-program. It stops the window's thread from outside, for a key step, which reaches only the windows the run started; its times stand in the file. D7, D39.
- said: Reads what the window said. Gives: Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- text: Reads the window's text. Gives: Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- list: Reads the window's list. Gives: Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- commands: Reads the window's commands. Gives: Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- state: Reads the window's state. Gives: Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- focus: Reads where the focus is. Gives: Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- check commands: Reads the window's commands and holds them to the command inventory. Gives: Read. Stated from the file. Reach: in-window. It reads and changes nothing in the window. D7.
- allow error: Lets a named error of the window's log pass. Gives: Read. Stated from the file. Reach: in-window. It changes what the run reports, and nothing in a window. D7.
- mcp start: Starts the broker of axKit Tools for the run. Gives: Run commands. Stated from the file. Reach: another-program. Asks each time: program-start. It starts a program, and the program is axKit's own, named by the step's word. D7, D3.
- mcp call: Calls one tool of axKit Tools, as a program would. Gives: the permission of the tool it names. Stated from the file only when the tool it names asks nothing each time and, where it runs a command of a window, that command asks nothing and acts on no row, as for menu. The tool and its arguments stand in the file, and this table sorts the tool; at that door the workflow is a program (D2), whatever it calls itself. A workflow that is not locked acts in none of his windows (R4): a call aimed at one of his windows is caught when axKit reads the workflow before the run, or, where its target is known only at the run, refused at the step, and the run stops (SPEC AX-11.27). D7, D2.
- expect said: What the window said holds a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect focus: The focus is where a text says. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect state: The window's state holds a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect list: The window's list holds a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect text: The window's text holds a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect commands: The window's commands hold a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect closed: The window has closed. Gives: Read. Stated from the file. Reach: in-window. It waits for the window's process to end and changes nothing. D7.
- expect last: The last thing the window said holds a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect quiet: The window says nothing for a time. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect mcp: The last answer of axKit Tools holds a text. Gives: Read. Stated from the file. Reach: in-window. It reads the answer the run already has. D7.
- refuse said: What the window said must not hold a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse focus: The focus must not be where a text says. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse state: The window's state must not hold a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse list: The window's list must not hold a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse text: The window's text must not hold a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse commands: The window's commands must not hold a text. Gives: Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse mcp: The last answer of axKit Tools must not hold a text. Gives: Read. Stated from the file. Reach: in-window. It reads the answer the run already has. D7.
- spoken: Reads what NVDA spoke, in a pass with NVDA listening. Gives: Read. Cannot be stated from the file. Reach: another-program, new-session. The screen reader's capture hears every window, so it stays with the run's own desktop and the pass: free in the windows the run started there; the speech of a window of his is given to a locked workflow alone, where every permission of that window is on, from that window's own record, never the capture; a protected app's speech never. D7, D18.
- expect spoken: What NVDA spoke holds a text. Gives: Read. Cannot be stated from the file. Reach: another-program, new-session. As spoken: it reads the capture of the run's own desktop and compares. D7, D18.
- refuse spoken: What NVDA spoke must not hold a text. Gives: Read. Cannot be stated from the file. Reach: another-program, new-session. As spoken: it reads the capture of the run's own desktop and compares. D7, D18.

## The settings

Every setting axKit keeps. To read (D6): Read means the setting is on the closed list of its app, which a program with Read reads through that app's own window; not read means no program reads it, whatever is on; undecided means it is on no list until the maintainer has answered the question its line names. The lists are a proposal: on them are the switches and values of the menus that say how the app behaves and what he hears, which an assistant needs to help with that app; never a path, a list of folders or files, a command line or a program he chose, an agreement, the word said before a question, a key or a token (holds says which), nor what a window only remembers for itself. To change (D6, D37): change names the permission a change of it needs, Change settings for an app's own setting, asked each time by its name with no yes for the session; never names the entry of the class never that keeps it from every program: N-16 for a setting marked trust or one that names a server, an address, a program's path or a command line, N-6 for one that decides what programs may do, N-9 for a secret, N-17 for program state, which is not written. confirmation names the confirmation a change of it meets as well. A setting that a command of a rule changes says that rule's permission or never (Claude Code's model and effort are set by a send, CR-54). trust names what the setting decides: trust, speech, sound, a program's path, a command line, a key table, an update source or what Read reaches. A setting of a class named Settings is found in src by CapabilitiesTests; the others, marked gathered by hand, were gathered by reading Theme, Consent, FolderTrust, FullPermission, AppLaunchKeys, ClaudeCodeSettings, the list configuration and the sounds folder.

### The closed list of each app: what a program with Read reads of the settings

A proposal. Every setting not named here is not read, or its reading is undecided. A protected app answers no program, so nothing of its list is read until that changes.

- axCalc, 5: CalcSettings.Degrees, CalcSettings.KeepHistory, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axChatCloud, 33: AppSettings.AnnounceBell, AppSettings.AnnounceClaudeNotices, AppSettings.AnnounceQuestionClosed, AppSettings.AnnounceReady, AppSettings.AnnounceResponding, AppSettings.AnnounceSent, AppSettings.BackgroundChordPauseSeconds, AppSettings.BackgroundPulse, AppSettings.InterruptForQuestions, AppSettings.KeepFilesOutOfGit, AppSettings.QuestionsWaitWhileTyping, AppSettings.ReplySpeech, AppSettings.SayBackgroundWork, AppSettings.SoundOnBackgroundWork, AppSettings.SpeakRepliesWhileReading, AppSettings.SpeakToolCalls, ClaudeCode.effort, ClaudeCode.model, ConsoleSettings.ClickOnNewLine, ConsoleSettings.JoinWrappedLines, ConsoleSettings.MarkerTimeStamps, ConsoleSettings.MaxTranscriptLines, ConsoleSettings.PtyColumns, ConsoleSettings.PtyRows, ConsoleSettings.ShowMarkers, SignalSettings.BackgroundAlert, SignalSettings.FlashTaskbar, SignalSettings.GoToQuestionsWhileReading, SignalSettings.SoundOnBell, SignalSettings.WorkingMusic, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axChatLocal, 15: ChatSettings.AnnounceDone, ChatSettings.AnnounceQueued, ChatSettings.KeepConversations, ChatSettings.KeepConversationsFor, ChatSettings.ModelsMax, ChatSettings.ReplySpeech, ChatSettings.ShowThinking, SignalSettings.BackgroundAlert, SignalSettings.FlashTaskbar, SignalSettings.GoToQuestionsWhileReading, SignalSettings.SoundOnBell, SignalSettings.WorkingMusic, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axClipboard, 6: HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axDown, 4: EditorSettings.SayLineNumbers, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axFile, 7: FileSettings.ShowDotFiles, FileSettings.ShowHidden, FileSettings.SortBy, FileSettings.StartIn, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axHelp, 9: HelpSettings.KeepConversationReady, HelpSettings.Model, HelpSettings.ScreenshotHotkeyText, HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axJSON, 4: EditorSettings.SayLineNumbers, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axList, 5: ListConfig.options, TaskSettings.HideDone, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axMCP, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axMedia, 6: MediaSettings.SayEachFile, MediaSettings.SeekSeconds, MediaSettings.Speed, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axOpen, 8: HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, StartSettings.AddTaskHotkeyText, StartSettings.AutomationHotkeyText, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axPass, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axProcess, 4: ProcessSettings.SortBy, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axRead, 4: EditorSettings.SayLineNumbers, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axTemplate, 9: HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, TemplateSettings.GiveBackMs, TemplateSettings.NewTemplateHotkeyText, TemplateSettings.ReplaceHotkeyText, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axTerminal, 20: ConsoleSettings.ClickOnNewLine, ConsoleSettings.JoinWrappedLines, ConsoleSettings.MarkerTimeStamps, ConsoleSettings.MaxTranscriptLines, ConsoleSettings.PtyColumns, ConsoleSettings.PtyRows, ConsoleSettings.ShowMarkers, SignalSettings.BackgroundAlert, SignalSettings.FlashTaskbar, SignalSettings.GoToQuestionsWhileReading, SignalSettings.SoundOnBell, SignalSettings.WorkingMusic, TerminalSettings.AnnounceDone, TerminalSettings.AnnounceQuestions, TerminalSettings.OutputSpeech, TerminalSettings.Shell, TerminalSettings.UserShellName, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axWorkflow, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- The bundle's own, read through any window, 11: AiSettings.Enabled, AiSettings.Model, AppLaunchKeys.file, BundleSettings.CheckForUpdates, Theme.colours, Theme.display.headingSound, Theme.display.openingSounds, Theme.display.sayNewLine, Theme.display.windowSound, Theme.display.wordWrap, Theme.enabled.

### Settings of axCalc, 4

- Whether angles are in degrees or radians. To read: Read. To change: Change settings, asked each time. CalcSettings.Degrees.
- The kept history of the calculator. Not read: it holds the window's content, which is read as content and not as a setting. To change: no program, N-17. CalcSettings.History.
- Whether the history is kept between runs. To read: Read. To change: Change settings, asked each time. CalcSettings.KeepHistory.
- The calculator's variables. Not read: it holds the window's content, which is read as content and not as a setting. To change: no program, N-17. CalcSettings.Variables.

### Settings of axChatCloud, 26

- Whether a permission question the window answered yes by itself is said. To read: undecided, the open question U-8. To change: no program, N-16. Trust: it decides speech. AppSettings.AnnounceAllowedUnasked.
- Whether "Done" is announced. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.AnnounceBell.
- Whether Claude's own notices are said. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.AnnounceClaudeNotices.
- Whether a question Claude closes is said. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.AnnounceQuestionClosed.
- Whether "Ready" is said when Claude starts. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.AnnounceReady.
- Whether "Responding" is said when a reply starts. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.AnnounceResponding.
- Whether a turn he did not send is said. To read: undecided, the open question U-8. To change: no program, N-16. Trust: it decides speech. AppSettings.AnnounceSelfStarted.
- Whether "Sent" and "Queued" are said after a message. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.AnnounceSent.
- The pause between the chords of that sound. To read: Read. To change: no program, N-16. Trust: it decides sound. AppSettings.BackgroundChordPauseSeconds.
- A sound while background work runs. To read: Read. To change: no program, N-16. Trust: it decides sound. AppSettings.BackgroundPulse.
- Claude Code's program, when he chose one. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides a program's path. AppSettings.ClaudePath.
- Whether a question interrupts speech and takes the focus at once. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.InterruptForQuestions.
- Whether recordings and exported conversations are kept out of git. To read: Read. To change: no program, N-16. Trust: it decides trust. AppSettings.KeepFilesOutOfGit.
- The folder Claude Code ran in last. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. AppSettings.LastProjectFolder.
- Whether questions wait while he types. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.QuestionsWaitWhileTyping.
- Which lines of a reply are spoken: all, the first, none. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.ReplySpeech.
- Whether background work is said as it starts and ends. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.SayBackgroundWork.
- The words that keep a reply line silent. Not read: it holds words he typed that decide what is spoken. To change: no program, N-16. Trust: it decides speech. AppSettings.SilentWords.
- A sound when background work starts and ends. To read: Read. To change: no program, N-16. Trust: it decides sound. AppSettings.SoundOnBackgroundWork.
- Whether reply lines are spoken while he reads the conversation. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.SpeakRepliesWhileReading.
- Whether each tool call is spoken. To read: Read. To change: no program, N-16. Trust: it decides speech. AppSettings.SpeakToolCalls.
- Claude Code's own effort, set by a command sent to it. To read: Read. To change: Run commands, asked each time. Gathered by hand. ClaudeCode.effort.
- Claude Code's own model, set by a command sent to it. To read: Read. To change: Run commands, asked each time. Gathered by hand. ClaudeCode.model.
- Claude Code's own permission mode. To read: undecided, the open question U-8. To change: no program, N-6. Trust: it decides trust. Gathered by hand. ClaudeCode.permissionMode.
- The folders he trusts Claude Code in. Not read: it holds an agreement. To change: no program, N-16. Trust: it decides trust. Gathered by hand. FolderTrust.
- The folders where the window answers Claude Code's permission questions yes by itself. Not read: it holds an agreement. To change: no program, N-6. Trust: it decides trust. Gathered by hand. FullPermission.

### Settings of axChatCloud, axChatLocal, axTerminal, 5

- A louder alert when the window is in the background. To read: Read. To change: no program, N-16. Trust: it decides sound. SignalSettings.BackgroundAlert.
- Whether the taskbar button flashes when the work is done. To read: Read. To change: Change settings, asked each time. SignalSettings.FlashTaskbar.
- Whether a question takes the focus as it arrives while he reads. To read: Read. To change: no program, N-16. Trust: it decides speech. SignalSettings.GoToQuestionsWhileReading.
- The chimes: ready, sent, done, question. To read: Read. To change: no program, N-16. Trust: it decides sound. SignalSettings.SoundOnBell.
- Background music while the program works. To read: Read. To change: no program, N-16. Trust: it decides sound. SignalSettings.WorkingMusic.

### Settings of axChatCloud, axTerminal, 8

- Ticks for new lines. To read: Read. To change: no program, N-16. Trust: it decides sound. ConsoleSettings.ClickOnNewLine.
- Whether lines the console wrapped are joined. To read: Read. To change: Change settings, asked each time. ConsoleSettings.JoinWrappedLines.
- Time stamps on the Input and Output lines. To read: Read. To change: Change settings, asked each time. ConsoleSettings.MarkerTimeStamps.
- How many lines of the transcript are kept. To read: Read. To change: Change settings, asked each time. ConsoleSettings.MaxTranscriptLines.
- The width of the console the program writes to. To read: Read. To change: Change settings, asked each time. ConsoleSettings.PtyColumns.
- The height of the console the program writes to. To read: Read. To change: Change settings, asked each time. ConsoleSettings.PtyRows.
- The folders opened lately. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. ConsoleSettings.RecentFolders.
- Markers in the text. To read: Read. To change: Change settings, asked each time. ConsoleSettings.ShowMarkers.

### Settings of axChatLocal, 10

- The key of a connection, kept when he asked for it. Not read: it holds a key. To change: no program, N-9. Trust: it decides trust. Gathered by hand. ChatLocal.keptKey.
- Whether "Done" is announced. To read: Read. To change: no program, N-16. Trust: it decides speech. ChatSettings.AnnounceDone.
- Whether "Queued" is said after a message that waits. To read: Read. To change: no program, N-16. Trust: it decides speech. ChatSettings.AnnounceQueued.
- The saved connections: each server's address, its program, its models' folder and its kept instructions. Not read: it holds a command line. To change: no program, N-16. Trust: it decides a program's path. ChatSettings.Connections.
- Whether conversations are kept on the disk. To read: Read. To change: no program, N-16. Trust: it decides trust. ChatSettings.KeepConversations.
- How long conversations are kept. To read: Read. To change: no program, N-16. Trust: it decides trust. ChatSettings.KeepConversationsFor.
- The connection used last. Not read: it holds what a window remembers for itself. To change: no program, N-17. ChatSettings.LastConnection.
- How many models the server keeps loaded. To read: Read. To change: Change settings, asked each time. ChatSettings.ModelsMax.
- Which lines of a reply are spoken. To read: Read. To change: no program, N-16. Trust: it decides speech. ChatSettings.ReplySpeech.
- Whether the model's thinking is shown. To read: Read. To change: Change settings, asked each time. ChatSettings.ShowThinking.

### Settings of axClipboard, axHelp, axOpen, axTemplate, 3

- The app's hotkey, which shows it from anywhere. To read: Read. To change: no program, N-16. Trust: it decides a key table. HotkeySettings.HotkeyText.
- Whether the first match is said while he types. To read: Read. To change: no program, N-16. Trust: it decides speech. HotkeySettings.SayFirstMatch.
- Whether the app starts at sign-in. To read: Read. To change: no program, N-20. Trust: it decides a start at sign-in. HotkeySettings.StartWithWindows.

### Settings of axDown, axJSON, axRead, 2

- The files opened lately. Not read: it holds a path or a list of paths. To change: no program, N-17. EditorSettings.RecentFiles.
- Whether the line number is said when a key of the user's takes the caret to another line. To read: Read. To change: no program, N-16. Trust: it decides speech. EditorSettings.SayLineNumbers.

### Settings of axFile, 8

- The bookmarks. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. FileSettings.Favorites.
- The folder shown last. Not read: it holds a path or a list of paths. To change: no program, N-17. FileSettings.LastFolder.
- The programs he added to Open with. Not read: it holds a command line. To change: no program, N-16. Trust: it decides a program's path. FileSettings.Programs.
- The folders shown lately. Not read: it holds a path or a list of paths. To change: no program, N-17. FileSettings.RecentFolders.
- Whether files and folders starting with a period are shown. To read: Read. To change: no program, N-16. Trust: it decides what Read reaches. FileSettings.ShowDotFiles.
- Whether hidden files and folders are shown. To read: Read. To change: no program, N-16. Trust: it decides what Read reaches. FileSettings.ShowHidden.
- The order of the list. To read: Read. To change: no program, N-17. FileSettings.SortBy.
- Whether a new window starts in the list or in the address field. To read: Read. To change: Change settings, asked each time. FileSettings.StartIn.

### Settings of axHelp, 3

- Whether the conversation is kept ready in the background. To read: Read. To change: no program, N-16. Trust: it decides trust. HelpSettings.KeepConversationReady.
- The conversation's model. To read: Read. To change: Change settings, asked each time. In a protected app: his hands alone; a protected app answers no program (N-12). HelpSettings.Model.
- The hotkey that takes a screenshot for AI help. To read: Read. To change: no program, N-16. Trust: it decides a key table. HelpSettings.ScreenshotHotkeyText.

### Settings of axList, 9

- The actions of a list, each a program and its arguments, in the list's own file. Not read: it holds a command line. To change: no program, N-16. Trust: it decides a command line. Gathered by hand. ListConfig.actions.
- A list's own options: new items at the top, a history of changes, its fields and its order. To read: Read. To change: Change settings, asked each time. Gathered by hand. ListConfig.options.
- The top folder of his lists. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. TaskSettings.Folder.
- Whether done tasks are hidden. To read: Read. To change: Change settings, asked each time. TaskSettings.HideDone.
- The list shown last. Not read: it holds a path or a list of paths. To change: no program, N-17. TaskSettings.LastList.
- The project folders whose lists axList shows. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. TaskSettings.ProjectFolders.
- The list a task added by the hotkey goes to. Not read: it holds a path or a list of paths. To change: Change settings, asked each time. TaskSettings.QuickAddList.
- The top folders used lately. Not read: it holds a path or a list of paths. To change: no program, N-17. TaskSettings.RecentFolders.
- The row he left each list on. Not read: it holds what a window remembers for itself. To change: no program, N-17. TaskSettings.RowsLeftOn.

### Settings of axMCP, 1

- His own servers: each one's name, command line and folder. Not read: it holds a command line. To change: no program, N-16. Trust: it decides a command line. MCPSettings.Servers.

### Settings of axMedia, 4

- The files played lately. Not read: it holds a path or a list of paths. To change: no program, N-17. MediaSettings.Recent.
- Whether each file is said as it starts. To read: Read. To change: no program, N-16. Trust: it decides speech. MediaSettings.SayEachFile.
- How far Back and Forward move. To read: Read. To change: Change settings, asked each time. MediaSettings.SeekSeconds.
- The speed of playback. To read: Read. To change: no program, N-17. Trust: it decides sound. MediaSettings.Speed.

### Settings of axOpen, 3

- The hotkey that adds a task. To read: Read. To change: no program, N-16. Trust: it decides a key table. StartSettings.AddTaskHotkeyText.
- The hotkey that runs an automation. To read: Read. To change: no program, N-16. Trust: it decides a key table. StartSettings.AutomationHotkeyText.
- How often he started each program, which orders the matches. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. StartSettings.Starts.

### Settings of axPass, 3

- KeePassXC's tool, when he chose one. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides a program's path. PassSettings.CliPath.
- The database opened last. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. PassSettings.LastDatabase.
- After how many minutes the database locks. To read: undecided, the open question U-8. To change: no program, N-16. Trust: it decides trust. PassSettings.LockMinutes.

### Settings of axProcess, 1

- The order of the list. To read: Read. To change: no program, N-17. ProcessSettings.SortBy.

### Settings of axTemplate, 4

- How long axTemplate waits before the clipboard comes back. To read: Read. To change: Change settings, asked each time. TemplateSettings.GiveBackMs.
- The hotkey that makes a template from the selected text. To read: Read. To change: no program, N-16. Trust: it decides a key table. TemplateSettings.NewTemplateHotkeyText.
- The templates used lately, which orders the matches. Not read: it holds what a window remembers for itself. To change: no program, N-16. Trust: it decides trust. TemplateSettings.RecentTemplates.
- The hotkey of Replace at once. To read: Read. To change: no program, N-16. Trust: it decides a key table. TemplateSettings.ReplaceHotkeyText.

### Settings of axTerminal, 8

- Whether "Done" is announced. To read: Read. To change: no program, N-16. Trust: it decides speech. TerminalSettings.AnnounceDone.
- Whether it is said when a program asks. To read: Read. To change: no program, N-16. Trust: it decides speech. TerminalSettings.AnnounceQuestions.
- The command line of the custom shell. Not read: it holds a command line. To change: no program, N-16. Trust: it decides a command line. TerminalSettings.CustomShell.
- The folder the shell ran in last. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. TerminalSettings.LastFolder.
- Which lines of the output are spoken: all, none. To read: Read. To change: no program, N-16. Trust: it decides speech. TerminalSettings.OutputSpeech.
- The shell that starts. To read: Read. To change: no program, N-16. Trust: it decides a program's path. TerminalSettings.Shell.
- Which of his shells starts. To read: Read. To change: no program, N-16. Trust: it decides a program's path. TerminalSettings.UserShellName.
- The shells he added, each a name and a command line. Not read: it holds a command line. To change: no program, N-16. Trust: it decides a command line. TerminalSettings.UserShells.

### Settings of axWorkflow, 1

- The folder of workflows opened last. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. AutomateSettings.Folder.

### Settings of every app, 4

- Whether the window's text is bold. To read: Read. To change: Change settings, asked each time. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). WindowSettings.FontBold.
- The font of the window's text. To read: Read. To change: Change settings, asked each time. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). WindowSettings.FontFamily.
- The size of the window's text. To read: Read. To change: Change settings, asked each time. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). WindowSettings.FontSize.
- Where the window was and its size. Not read: it holds what a window remembers for itself. To change: no program, N-17. WindowSettings.Window.

### Settings of the bundle, 26

- Claude Code's program, when he chose one. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides a program's path. AiSettings.ClaudePath.
- Use Claude in axKit: AI help's switch. To read: Read. To change: no program, N-16. Trust: it decides trust. AiSettings.Enabled.
- The folders Claude may read. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. AiSettings.Folders.
- The model AI help asks for. To read: Read. To change: Change settings, asked each time. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). AiSettings.Model.
- Claude's working folder. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides trust. AiSettings.WorkingFolder.
- The app keys file: which key starts which app. To read: Read. To change: no program, N-16. Trust: it decides a key table. Gathered by hand. AppLaunchKeys.file.
- Whether axKit checks for an update at a start. To read: Read. To change: no program, N-16. Trust: it decides an update source. BundleSettings.CheckForUpdates.
- Whether the logs name files, folders and programs in full. To read: undecided, the open question U-8. To change: no program, N-16. Trust: it decides trust. BundleSettings.DetailedLog.
- Whether a log of events is kept. To read: undecided, the open question U-8. To change: no program, N-16. Trust: it decides trust. BundleSettings.KeepEventLog.
- Whether every app's recent files and folders and the Window menu's Recently closed are kept. To read: undecided, the open question U-8. To change: no program, N-16. Trust: it decides trust. BundleSettings.KeepRecentLists.
- The word said before a question. Not read: it holds the word spoken before a question. To change: no program, N-16. Trust: it decides speech. BundleSettings.QuestionWord.
- Whether a refusal says why. To read: undecided, the open question U-8. To change: no program, N-16. Trust: it decides speech. BundleSettings.SayWhyRefused.
- The agreements: every yes he gave that is kept, each with what it names. Not read: it holds an agreement. To change: no program, N-1. Trust: it decides trust. Gathered by hand. Consent.Items.
- What axKit Tools may do in each app: read, and control. To read: undecided, the open question U-8. To change: no program, N-6. Trust: it decides trust. McpSettings.Apps.
- The copy of the public block list read last. Not read: it holds what the report sender remembers for itself. To change: no program, N-16. Trust: it decides trust. ReportSettings.Blocklist.
- When the block list was read last. Not read: it holds what the report sender remembers for itself. To change: no program, N-17. ReportSettings.BlocklistReadUtc.
- When a report was sent last. Not read: it holds what the report sender remembers for itself. To change: no program, N-17. ReportSettings.LastSentUtc.
- The random id his reports carry. Not read: it holds a token. To change: no program, N-16. Trust: it decides trust. ReportSettings.ReporterId.
- The sounds folder: his own sound files in place of axKit's. Not read: it holds a path or a list of paths. To change: no program, N-16. Trust: it decides sound. Gathered by hand. Sounds.folder.
- The theme's colours. To read: Read. To change: Change settings, asked each time. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Gathered by hand. Theme.colours.
- Whether a move onto a heading plays its sound. To read: Read. To change: no program, N-16. Trust: it decides sound. Gathered by hand. Theme.display.headingSound.
- Whether a form, a list, a field or a text that opens plays the sound of its kind. To read: Read. To change: no program, N-16. Trust: it decides sound. Gathered by hand. Theme.display.openingSounds.
- Whether a line break typed into a field is said. To read: Read. To change: no program, N-16. Trust: it decides speech. Gathered by hand. Theme.display.sayNewLine.
- Whether a window plays the sound of a window opening. To read: Read. To change: no program, N-16. Trust: it decides sound. Gathered by hand. Theme.display.windowSound.
- Whether the editors wrap long lines. To read: Read. To change: Change settings, asked each time. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Gathered by hand. Theme.display.wordWrap.
- Whether the theme's colours are used. To read: Read. To change: Change settings, asked each time. In axClipboard, axHelp, axPass, axWorkflow: his hands alone; a protected app answers no program (N-12). Gathered by hand. Theme.enabled.

## Undecided

Each is a question for the maintainer; nothing here is guessed. A question names the commands it leaves unsorted, and what else it covers: those rows, tools, kinds of step and settings carry its id on their lines.

### U-1, 18 commands not sorted

Close all windows ends every session at once, and a permission belongs to one window. May a program ever run it; and if so, under which window's permission?

- Not sorted: Close all windows, in the Window menu (every app).

### U-2, 46 commands not sorted

Sound and speech a program starts reach his ears over the screen reader and change nothing in the window. Which permission lets a program start, stop, speed up or move what axMedia plays? And which lets it make a window speak, by a command that only says something (Say the status and its like), from which a program learns nothing that Read does not already give it?

- Not sorted: Back: in the field, nothing to go back to, a key with no menu item (axCalc).
- Not sorted: Open, a key with no menu item (axMedia).
- Not sorted: Read in full, a key with no menu item (axMCP).
- Not sorted: Say the line, a key with no menu item (axRead).
- Not sorted: The guard: Escape sends nothing, a key with no menu item (axChatLocal).
- Not sorted: Answer in other bases, in the Actions menu (axCalc).
- Not sorted: Back 15 seconds, in the Actions menu (axMedia).
- Not sorted: Faster, in the Actions menu (axMedia).
- Not sorted: Forward 15 seconds, in the Actions menu (axMedia).
- Not sorted: Normal speed, in the Actions menu (axMedia).
- Not sorted: Play, pause or resume, in the Actions menu (axMedia).
- Not sorted: Say the details, in the Actions menu (axChatLocal).
- Not sorted: Say the last answer, in the Actions menu (axCalc).
- Not sorted: Slower, in the Actions menu (axMedia).
- Not sorted: Summary, in the Actions menu (axProcess).
- Not sorted: What is playing, in the Actions menu (axMedia).
- Not sorted: What is running, in the Actions menu (axTerminal).
- Not sorted: What runs in the background, in the Claude Code menu (axChatCloud).
- Not sorted: Information, in the Context menu (axFile, axMedia, axOpen).
- Not sorted: Play, in the Context menu (axMedia).
- Not sorted: Read with details, in the Context menu (axList).
- Not sorted: Go to time, in the Navigation menu (axMedia).
- Not sorted: Next file, in the Navigation menu (axMedia).
- Not sorted: Previous file, in the Navigation menu (axMedia).
- Not sorted: Safety, in the Session menu (axChatLocal).
- Not sorted: Say current folder, in the Session menu (axTerminal).
- Not sorted: Say the status, in the Window menu (every app).

### U-3, 291 sorted commands under it

The security record keeps whole menus and kinds of command from a program today (SR-10 and SR-108, both kept): the axKit menu and what reaches across windows, a review whose answers are his own, an address opened from an entry, a program ended from a menu, the licence with his agreements. The table sorts each such row by what it reaches, so that it can be read. Which of them stay his hands alone under the seven permissions, not even past an alert he allowed?

- It covers the commands of: CR-14, CR-15, CR-17, CR-22, CR-23, CR-25, CR-76, CR-94.

### U-4, 7 sorted commands under it

A call needs the permission its command is sorted under, and a second one where the member also says so: a copy or a cut needs Read as well. An export writes what the window shows into a file under Send to my apps alone. Does it need Read as well?

- It covers the commands of: CR-64.

### U-5, 316 sorted commands under it

A key with no menu item has no command a program can name yet. The table sorts each by its label; which command each becomes, and by which name an alert says it, is written nowhere yet. Until it is, each is a command with no name an alert can say.

- It covers the commands of: CR-27, CR-28, CR-30, CR-31, CR-32, CR-33, CR-34, CR-35, CR-36, CR-37, CR-38, CR-39, CR-81, CR-82, CR-101, CR-102, CR-103, X-5, X-6, X-7, X-8, X-9, X-10.

### U-8

Some switches say whether a program is logged or heard, or how far it is let: whether a log of events is kept, whether his recent files and folders are kept, whether the logs name files, folders and programs in full, whether a refusal says why, whether a turn he did not send and a question the window answered by itself are said, Claude Code's permission mode, what axKit Tools may do in each app, and after how long axPass locks. Reading them tells a program when it is watched. Are they on the closed lists that Read reads?

- It covers the settings: AppSettings.AnnounceAllowedUnasked, AppSettings.AnnounceSelfStarted, BundleSettings.KeepEventLog, BundleSettings.KeepRecentLists, BundleSettings.DetailedLog, BundleSettings.SayWhyRefused, ClaudeCode.permissionMode, McpSettings.Apps, PassSettings.LockMinutes.

### U-14

axkit_draft_report names no window and is judged by what is set for all of axKit (plan statement 81), and Move my focus and Edit here, which opening and filling a form would need, are not both set there in every scope. Which permission set for all of axKit lets a program open the report form with a draft, or does it always ask, as axkit_open does?

- It covers the tools: axkit_draft_report.

### U-15, 2 commands not sorted

axTemplate's Put in types a template, its keys included, into whatever program is in front. Run commands reaches only the program under the window (AX-11.18), and the program in front can be any program: an axKit field whose Enter sends (N-14) or a protected app's field (N-12); axClipboard's pasting into another program is kept for his hands alone (AX-11.25). May a program ever ask to put a template in, under which permission, and must its alert show the whole text with its keys? Until he answers, no program puts one in.

- Not sorted: Put in, in the Context menu (axTemplate).
- Not sorted: Put in, with that program's selection, in the Context menu (axTemplate).

## The rules in order, first match wins

A rule's when holds one list for each field it asks about, and a row passes when it passes every one: app (the row's app), menu (its menus whole, as the inventory writes them), menuTop (the first of its menus), menuEnds (the last word of its menus), label, name (the menus, a comma and the label; the label alone for a key with no menu item), mark, withheld (the reason it is withheld from axKit Tools today, none for a row a tool may run), text (the text it takes, none for no text), keyKind (moves, reads or acts for a key with no menu item, none for a menu row), moves (true for a row the inventory says moves him, none otherwise), and labelOfAMenuRow (true: a key with no menu item whose label a menu row of the same app has; such a rule gives the key that row's sorting). Every word is compared whole and with its capitals, no pattern is matched, and every word of every field is one some row of the inventory has, but in a rule that waits for the inventory (waits). A rule's id is its name and says nothing of its place: the order is the order of the list. A sorting holds either permission (one of the six permissions after Ask) or never (an entry of the class never), and beside it can hold: also (a second permission the command needs as well), confirmation (one of the four confirmations it meets, whatever is on), higher (a list: each a permission, a confirmation or an entry of never it needs in place of its own where the words of its when hold; these words are read by a person, not by the script, and where it cannot be told whether they hold, the higher is needed), asks (the kinds of asking of the member asking), settings (the settings its rows change: each one's change is the rule's permission or never), and alertSays (a sentence its alert says as well). Which askers may ask a row is worked out from its sorting, its app (protected, an item window) and the askers' exceptions, and stands on its line.

### A row that only says there is nothing here, 17 commands, CR-1

- When: mark: read; withheld: none; label: A heading: nothing to act on | No actions here yet | No actions in this list | No templates yet: Ctrl+N makes one | Nothing for the focus here yet | Nothing selected | Nothing to move to here yet | Queue is empty.
- Gives: Read. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The row stands where a menu has nothing to offer; running it says so and changes nothing. D1.

### Opening a protected app, 73 commands, CR-2

- When: name: axKit, Access layers, axHelp, access layer for Claude Code | axKit, Access layers, axPass, access layer for KeePassXC | axKit, Apps, axWorkflow | axKit, Apps, axClipboard | Context, Open with axKit access layers, axPass, access layer for KeePassXC.
- Gives: no program, N-11. Reach: new-session, another-program.
- Why: Each opens a protected app (docs/axKit/trust.json is the one list): no program starts one or hands it a file, and no step of a workflow reaches one. D8, D16.

### Opening axChatLocal, 18 commands, CR-94

- When: name: axKit, Access layers, axChatLocal, access layer for language model servers.
- Gives: Send to my apps. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands.
- Why: axChatLocal is a chat app under the permissions, treated as axChatCloud is: another axKit window opens, and the access layer starts its program there, which is a start. D8, D16, D3.

### The line that says where a sensitive app's door is, 3 commands, CR-3

- When: withheld: toolsDoor; mark: read.
- Gives: Read. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It only says a sentence; reading a permission's value or its place changes nothing. D1.

### Read the log of axKit Tools, 18 commands, CR-4

- When: name: axKit, axKit Tools, Read the log.
- Gives: no program, N-1. Reach: new-session.
- Why: It opens the log of axKit Tools, one of axKit's own files, which no program reaches; a window that holds it answers no request. D17.

### A switch of AI help, 72 commands, CR-96

- When: withheld: aiHelp; menu: axKit, Claude.
- Gives: no program, N-16. Reach: permissions.
- Settings its commands change: AiSettings.Enabled, AiSettings.Folders, AiSettings.ClaudePath, AiSettings.WorkingFolder.
- Why: Each is a stored switch of trust, a program's path or the folders a program reads: a setting that is never a program's. D6, D17.

### A switch of axKit Tools, or of what axChatCloud answers by itself, 104 commands, CR-5

- When: withheld: toolsDoor | permission; menu: axKit, axKit Tools | Claude Code.
- Gives: no program, N-6. Reach: permissions.
- Settings its commands change: McpSettings.Apps, FullPermission.
- Why: Each decides what a program may do afterwards in place of doing a thing itself: what programs may do, which no program changes. D12, D17.

### The permission mode of the program under the window, 1 command, CR-6

- When: name: Claude Code, Next permission mode.
- Gives: no program, N-6. Reach: permissions, another-program.
- Settings its commands change: ClaudeCode.permissionMode.
- Why: It changes what Claude Code does without asking him: the permission mode of the program under a window, which no program changes. D12.

### A filter on his list, 8 commands, CR-7

- When: name: Options, Filter.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: A program's filter replaces the list he is in: Move my focus names a filter. D15.

### axTemplate's window, from the Options menu, 2 commands, CR-97

- When: name: Options, General, Templates in axTemplate.
- Gives: Send to my apps. Reach: new-session.
- Why: It opens another axKit window, axTemplate's, which judges what arrives by its own permissions. D16.

### A file or a folder of axKit's own, opened from the Options menu, 72 commands, CR-77

- When: withheld: setting; name: Options, Developer, Open settings file | Options, Edit app keys file | Options, Open the sounds folder | Options, Theme, Edit theme file.
- Gives: no program, N-1. Reach: permissions, new-session.
- Why: Each opens a file or a folder of axKit's own (its settings, its keys, its theme, its sounds), which no program reaches; a setting changes only by its name through the settings store. D17, D6.

### A setting of a look, an order or a view, by its name, 135 commands, CR-10

- When: withheld: setting; name: Claude Code, When Claude is done, Flash the taskbar button | Options, Angles, Degrees | Options, Angles, Radians | Options, Conversation model, Balanced (Sonnet) | Options, Conversation model, Fast (Haiku) | Options, Conversation model, Strongest (Opus) | Options, Conversations, Show the model's thinking | Options, Hide done tasks | Options, Keep a history of changes in this list | Options, Keep history between runs | Options, New items at the top of this list | Options, Start in, The address field | Options, Start in, The list | Options, Text, Font | Options, Text, Larger text | Options, Text, Markers in the text | Options, Text, Smaller text | Options, Text, Time stamps on Input and Output lines | Options, Text, Windows text size | Options, Text, Word wrap | Options, Theme, Reload theme | Options, Theme, Theme on | Options, Wait before the clipboard comes back, 0.3 seconds | Options, Wait before the clipboard comes back, 0.6 seconds, the default | Options, Wait before the clipboard comes back, 1 second | Options, Wait before the clipboard comes back, 2 seconds | Options, Wait before the clipboard comes back, 4 seconds | Options, When a command is done, Flash the taskbar button | Options, When the reply is done, Flash the taskbar button.
- Gives: Change settings. Reach: in-window. Asks each time: setting-change.
- Settings its commands change: FileSettings.StartIn, WindowSettings.FontFamily, WindowSettings.FontSize, WindowSettings.FontBold, Theme.enabled, Theme.colours, Theme.display.wordWrap, CalcSettings.Degrees, CalcSettings.KeepHistory, ConsoleSettings.ShowMarkers, ConsoleSettings.MarkerTimeStamps, ChatSettings.ShowThinking, HelpSettings.Model, TaskSettings.HideDone, ListConfig.options, TemplateSettings.GiveBackMs, SignalSettings.FlashTaskbar.
- Why: A change of an app's own setting by its name, asked each time with no yes for the session. These change a look, an order, a view or a signal that adds to what he is told; none is marked trust, none silences what tells him a program acted, and none names a server, an address, a program's path or a command line. It stands before the rules of the settings that are never a program's, so that Flash the taskbar button is read here. D6, D37.

### A sort of the list, 19 commands, CR-110

- When: withheld: setting; name: Options, Sort by, Date | Options, Sort by, Due date | Options, Sort by, Memory | Options, Sort by, Name | Options, Sort by, Processor | Options, Sort by, Size | Options, Sort by, The list's own order | Options, Sort by, The order added.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: A program's sort reorders the list he is in, as a filter does; the sort a program's call causes is program state and is not written (N-17). D15, D19, D38.

### A setting of speech, sound, a hotkey, a lock or the developer's recordings, by its menu, 75 commands, CR-8

- When: withheld: setting; menu: Claude Code, Announcements | Claude Code, Background work | Claude Code, Questions | Claude Code, When Claude is done | Options, Announcements | Options, Developer | Options, Hotkeys | Options, Lock after | Options, Sounds | Options, Speech | Options, When a command is done | Options, When the reply is done.
- Gives: no program, N-16. Reach: permissions.
- Settings its commands change: BundleSettings.DetailedLog, SignalSettings.SoundOnBell, SignalSettings.WorkingMusic, SignalSettings.BackgroundAlert, ConsoleSettings.ClickOnNewLine, AppSettings.AnnounceBell, AppSettings.ReplySpeech, AppSettings.SpeakToolCalls, AppSettings.SpeakRepliesWhileReading, AppSettings.SilentWords, AppSettings.AnnounceReady, AppSettings.AnnounceSent, AppSettings.AnnounceResponding, AppSettings.AnnounceSelfStarted, AppSettings.AnnounceQuestionClosed, AppSettings.AnnounceClaudeNotices, AppSettings.AnnounceAllowedUnasked, AppSettings.SoundOnBackgroundWork, AppSettings.BackgroundPulse, AppSettings.BackgroundChordPauseSeconds, AppSettings.SayBackgroundWork, AppSettings.InterruptForQuestions, AppSettings.QuestionsWaitWhileTyping, ChatSettings.ReplySpeech, ChatSettings.AnnounceQueued, ChatSettings.AnnounceDone, PassSettings.LockMinutes, HotkeySettings.HotkeyText, HelpSettings.ScreenshotHotkeyText, StartSettings.AddTaskHotkeyText, StartSettings.AutomationHotkeyText, TemplateSettings.ReplaceHotkeyText, TemplateSettings.NewTemplateHotkeyText, TerminalSettings.OutputSpeech, TerminalSettings.AnnounceQuestions, TerminalSettings.AnnounceDone.
- Why: These decide what he hears of an act, which key starts something, what is recorded or when a secret locks: settings the table marks as trust, never a program's, and a change that would silence what tells him a program acted is never a program's either. D6, D17.

### Start with Windows, 4 commands, CR-109

- When: name: Options, General, Start with Windows.
- Gives: no program, N-20. Reach: permissions, another-program.
- Settings its commands change: HotkeySettings.StartWithWindows.
- Why: A start at sign-in is a change of what will run later without him: never an ordinary program's. A locked workflow's run and a proved axHelp over the trusted path, under password protection, are the two askers that may, with the second confirmation, C-2 (AE-7, AE-8). D6, D10, D40.

### A setting of trust, speech, sound, a program, a folder, the update check or what Read reaches, by its name, 207 commands, CR-9

- When: withheld: setting; name: Actions, Undo | Claude Code, Forget this folder's trust | Context, Add to or remove from Bookmarks | Options, Add a program to Open with | Options, Add a project folder | Options, Check for updates at start | Options, Clear recent files and folders | Options, Clear the history of changes in this list | Options, Conversations, Keep conversations | Options, Conversations, Keep conversations for | Options, General, Go to a question as it arrives while I read the conversation | Options, General, Go to a question as it arrives while I read the terminal | Options, General, Keep recordings and exported conversations out of git | Options, General, Say the first match while typing | Options, General, Show files and folders starting with a period | Options, General, Show hidden files and folders | Options, Hotkey | Options, Keep a log of events | Options, Keep recent files and folders | Options, Keep the conversation ready in the background | Options, KeePassXC's tool | Options, Pause recording | Options, Say each file as it starts | Options, Say why a command is refused | Options, Text, Entry sounds | Options, Text, Say line numbers | Options, Text, Say new line | Options, Text, Sound on headings | Options, Text, Sound on opening a window | Options, Word said before a question | Session, Top folder.
- Gives: no program, N-16. Reach: permissions.
- Settings its commands change: BundleSettings.CheckForUpdates, BundleSettings.KeepEventLog, BundleSettings.KeepRecentLists, BundleSettings.SayWhyRefused, BundleSettings.QuestionWord, Theme.display.sayNewLine, EditorSettings.SayLineNumbers, Theme.display.headingSound, Theme.display.openingSounds, Theme.display.windowSound, FolderTrust, AppSettings.KeepFilesOutOfGit, SignalSettings.GoToQuestionsWhileReading, HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, FileSettings.Programs, FileSettings.Favorites, FileSettings.ShowHidden, FileSettings.ShowDotFiles, HelpSettings.KeepConversationReady, MCPSettings.Servers, MediaSettings.SayEachFile, PassSettings.CliPath, ChatSettings.KeepConversations, ChatSettings.KeepConversationsFor, TaskSettings.ProjectFolders, TaskSettings.Folder.
- Why: Each decides what is trusted, said, sounded, started, kept or shown to a program's Read, or names a program's path or a folder: settings the table marks as trust, never a program's. D6, D17.

### A command that adds or changes a program, a server or a connection axKit later starts or reaches, 5 commands, CR-11

- When: name: Session, A new connection | Session, Add a shell | Session, Block the server's traffic | Session, Change a saved connection | Session, Custom shell.
- Gives: no program, N-16. Reach: permissions, another-program.
- Settings its commands change: MCPSettings.Servers, ChatSettings.Connections, TerminalSettings.Shell, TerminalSettings.CustomShell, TerminalSettings.UserShells, TerminalSettings.UserShellName.
- Why: Each changes a kept setting that holds a command line, a program or an address that axKit later starts or reaches: his hands' alone. D6, D17.

### axMCP's list of servers: Add server, Remove and Rename, 3 commands, CR-12

- When: app: axMCP; name: Actions, Add server | Context, Remove | Context, Rename.
- Gives: no program, N-16. Reach: permissions, another-program.
- Settings its commands change: MCPSettings.Servers.
- Why: A server of axMCP is a kept command line: changed only by his hands, or by a secure request that he answers and no asker writes past (his answer of 2026-12-25, which closed the question U-13; decided, not built). D6, D41.

### The configuration of an axList list, 1 command, CR-78

- When: withheld: none; mark: open; name: Context, Edit the list's configuration.
- Gives: no program, N-16. Reach: permissions, new-session.
- Settings its commands change: ListConfig.actions.
- Why: The configuration holds the actions of the list, each a program and its arguments, a command line: his hands' alone. D6.

### Starting an access layer from the axKit menu, 54 commands, CR-14

- When: withheld: acrossWindows; menu: axKit, Access layers.
- Gives: Send to my apps. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands.
- Why: Another axKit window opens, and the access layer starts the program under it, which is a start. D16, D3.

### Starting an app from the axKit menu, 180 commands, CR-15

- When: withheld: acrossWindows; menu: axKit, Apps.
- Gives: Send to my apps. Reach: new-session.
- Why: Another axKit window opens, which judges what arrives by its own permissions. D16.

### Ask about this window, 18 commands, CR-16

- When: name: axKit, Claude, Ask about this window.
- Gives: no program, N-11. Reach: new-session, another-program, network.
- Why: It opens axHelp, a protected app, and hands it what the window shows. D8, D33.

### Claude's working folder, from the axKit menu, 18 commands, CR-17

- When: name: axKit, Claude, Claude's working folder.
- Gives: Send to my apps. Reach: new-session.
- Why: It opens another axKit window on the folder. D16.

### The command palette, 18 commands, CR-18

- When: withheld: palette.
- Gives: no program, N-18. Reach: moves-him, his-next-key.
- Why: Opening it puts his next typing into a field whose own key then runs whichever command of the window it names, as his own. D32, D5.

### Your reports, 18 commands, CR-19

- When: withheld: sendsReports.
- Gives: no program, N-8. Reach: network.
- Why: It sends to GitHub the reports he chose to send: no program sends a report. D17.

### A password or a user name copied, 2 commands, CR-79

- When: withheld: secret.
- Gives: no program, N-9. Reach: another-program.
- Why: A protected value goes to the clipboard, where every program reads it: a secret, which no program reads. D17, D8.

### axFile's Paste, 1 command, CR-98

- When: withheld: clipboard; app: axFile.
- Gives: Send to my apps. Reach: outside-files, another-program. Asks each time: file-write, paste. In place of its own: the confirmation C-3 where a pasted file takes the place of one no undo brings back; where it cannot be told, the higher.
- Why: It takes the files the clipboard names and writes them into the folder: a write of files other than the window's own, and a paste, which asks every time. D16, D14, D35.

### A paste in an editor, 2 commands, CR-20

- When: withheld: clipboard.
- Gives: Edit here. Reach: in-window, another-program. Asks each time: paste.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It brings what another program put on the clipboard into the window's text: a paste by a program asks every time with the whole text, and no box covers it. D14.

### A template made, renamed or brought back, 3 commands, CR-21

- When: withheld: template; mark: change.
- Gives: Edit here. Reach: in-window, his-next-key, another-program. Needs as well: Run commands.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: axTemplate is an item window, so a program's change lands in the inbox; a template's text is what his own hotkey later types into the program in front, judged by what that key will do, so it needs Run commands as well. D20, D5, D30.

### axList's review of due items, 1 command, CR-22

- When: withheld: usersDecision.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It opens the review in the window, in place of what is around him; every answer in it stays his own. D15.

### A run of a workflow, 1 command, CR-80

- When: withheld: notShownWhole; name: Actions, Run.
- Gives: no program, N-15. Reach: another-program.
- Why: A run is started by his hands in axWorkflow's window and by nothing else, for now. D7.

### An address opened, 1 command, CR-23

- When: withheld: notShownWhole.
- Gives: Run commands. Reach: another-program, network. Asks each time: address.
- Why: It starts the browser on an address the entry holds: every address asks. D3.

### Forgetting axChatLocal's kept key, 1 command, CR-24

- When: app: axChatLocal; name: Session, Forget the kept key.
- Gives: no program, N-9. Reach: no-undo.
- Why: The kept key is a secret, which no program reads or writes. D17.

### What axClipboard takes away for good, 2 commands, CR-100

- When: withheld: goneForGood.
- Gives: Edit here. Reach: no-undo. Confirms: C-3, whatever is on.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: axClipboard is a protected app and answers no program; the row is sorted as its act would be: a clearing in a protected app keeps nothing to undo, so it is a delete nothing brings back, the third confirmation. D8, D19, D10.

### What ends the program the window started, 1 command, CR-25

- When: withheld: endsAProgram.
- Gives: Run commands. Reach: another-program.
- Why: It ends the program the window started and every process that program started: a process ended, with no confirmation, since the window started it. D3.

### A key with no menu item that a menu row of the same app names, 26 commands, CR-26

- When: withheld: keyAlone; labelOfAMenuRow: True.
- Gives: the sorting of its menu row.
- Why: The key and the menu row are one command, so the key takes the row's sorting. D1.

### axPass's key that unlocks, 1 command, CR-81

- When: withheld: keyAlone; app: axPass; label: Unlock.
- Gives: no program, N-9. Reach: another-program.
- Why: It hands the master password he typed to KeePassXC's tool: a secret. D17.

### axFile's keys that move the folder the window is on, 2 commands, CR-82

- When: withheld: keyAlone; app: axFile; label: Back a level | Up a level.
- Gives: Move my focus. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The list is replaced by another folder's. The unasked zone does not move with it: it stays the folder his own hands last put the window on, so a move that leaves that folder asks as a path, with the folder it goes to; a move inside it asks nothing. D15, D25.

### A key that makes or widens the selection of a list, 35 commands, CR-27

- When: withheld: keyAlone; keyKind: moves; mark: change.
- Gives: Move my focus. Reach: moves-him, his-next-key. In place of its own: Edit here where his next key there changes or deletes the rows in the window; Send to my apps where his next key there writes or deletes files; Run commands where his next key there starts or ends a program; where it cannot be told, the higher.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The selection is his and moves him; in a list it is what his own Delete, and each key that acts on several rows, then acts on: judged by what that key will do with it. D15, D5.

### A key that moves him, 111 commands, CR-28

- When: withheld: keyAlone; keyKind: moves.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The focus, the row or the caret is elsewhere afterwards. D15.

### axProcess's Delete key, 1 command, CR-101

- When: withheld: keyAlone; app: axProcess; label: Delete.
- Gives: Run commands. Reach: another-program, no-undo. Confirms: C-4, whatever is on. In place of its own: no program, N-10 where the process is one of axKit's own or a running screen reader; the confirmation C-2 where in Startup it removes a startup program; where it cannot be told, the higher.
- Why: It ends the process he is on, the selected ones with it, or in Startup removes the startup program: a program the window did not start, the fourth confirmation. D3, D10, D17.

### axPass's Delete key, 1 command, CR-102

- When: withheld: keyAlone; app: axPass; label: Delete.
- Gives: Edit here. Reach: another-program, outside-files. In place of its own: the confirmation C-3 where the database has no Recycle Bin, or the entry is already in it: KeePassXC's tool then deletes it for good (src/AxPass.Core/PassBin.cs); where it cannot be told, the higher.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: axPass is a protected app and answers no program; the row is sorted as CR-72 sorts the changes of its database, To the Recycle Bin with its higher. D8, D14.

### axChatLocal's key that removes a kept conversation, 1 command, CR-103

- When: withheld: keyAlone; label: Remove the kept conversation: Delete in Open a conversation's list.
- Gives: Send to my apps. Reach: outside-files, no-undo. Asks each time: file-write. Confirms: C-3, whatever is on.
- Why: It deletes the conversation's file, which is not the window's own and goes to no Recycle Bin: a delete nothing brings back. D16, D10.

### A key that deletes or undoes in a window of items, 5 commands, CR-30

- When: withheld: keyAlone; label: Delete | Undo.
- Gives: Edit here. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: A delete in a window of items is a clearing in the window, with its undo, and an undo takes a change back: Edit here; in an item window a program's change lands in the inbox. D14, D19, D20.

### A key that sends to the program under the window, 4 commands, CR-31

- When: withheld: keyAlone; label: Read the resource | Send the command | Send the message | Send: Enter in the message field.
- Gives: Run commands. Reach: another-program. Asks each time: sent-text.
- Why: A send, and a request to an MCP server, are free text to the program under the window. D3.

### axList's action keys, 18 commands, CR-32

- When: withheld: keyAlone; app: axList; mark: act; keyKind: acts.
- Gives: Run commands. Reach: another-program. Asks each time: program-start.
- Why: An action of a list starts a program with the item's fields as its arguments; as for the menu's actions (CR-60), one that starts nothing asks all the same, since which kind it is stands only in the list's own file. D3.

### A key that finds, finds again or clears the filter in a list, 32 commands, CR-33

- When: withheld: keyAlone; label: Clear the filter | Find | Find in the list | Find next | Find previous.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: A find or a filter on his list moves him. Find next and Find previous put him on the next or the previous row that matches, and open the Find notice over him while nothing was searched for yet. D15.

### axFile's key that goes to the folder typed in the address field, 1 command, CR-34

- When: withheld: keyAlone; label: Go to the folder typed.
- Gives: Move my focus. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The list is replaced by the folder's, an opening inside the window; and the folder is a path. D15, D25.

### A key that opens another window, 1 command, CR-35

- When: withheld: keyAlone; label: Open the file in axJSON.
- Gives: Send to my apps. Reach: new-session.
- Why: Another axKit window opens with the file. D16.

### The key of the background music, 3 commands, CR-36

- When: withheld: keyAlone; label: Background music on or off.
- Gives: no program, N-16. Reach: permissions.
- Settings its commands change: SignalSettings.WorkingMusic.
- Why: It changes a kept setting of sound that tells him a program works, which the table marks as trust. D6.

### A key that copies, 1 command, CR-37

- When: withheld: keyAlone; label: Copy the detail's value.
- Gives: Edit here. Reach: another-program. Asks each time: clipboard. Needs as well: Read.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It puts text on the clipboard, one of Edit here's two ways out, asked unless Copy without asking is ticked; what it takes out of the window is read, so it needs Read as well. D14.

### A key that opens inside the window, 4 commands, CR-38

- When: withheld: keyAlone; keyKind: acts; mark: open.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: What it opens replaces what is around him in the window. D15.

### A key that changes the list or a field, 73 commands, CR-39

- When: withheld: keyAlone; keyKind: acts; mark: change.
- Gives: Edit here. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The window's content changes and he is where he was. D14.

### A read in the Navigation menu, 104 commands, CR-40

- When: withheld: none; mark: read; menuTop: Navigation.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It changes nothing in the text, and it moves his caret or his row. D15.

### A text of the Help menu, 144 commands, CR-41

- When: withheld: none; mark: read; menuTop: Help.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: As a command it opens a text over the window, in place of what is around him. The same text read without opening it is Read. D15.

### A read that opens a text, a notice or a list over him, 9 commands, CR-42

- When: withheld: none; mark: read; name: Actions, Recent operations | Actions, The last run's report | Context, Actions of this list, Read the last output | Context, History | Context, Read in full.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It opens a text, a notice or a list to choose from in place of what is around him, and his next key lands there. D15.

### axProcess's Details, 1 command, CR-93

- When: withheld: none; mark: act; app: axProcess; name: Context, Details.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It opens a notice over him with what Windows tells of the process, the service or the startup program he is on, and with answers that end it, start, stop or restart it, turn it off or on, remove it, or show its program in axFile. The notice starts on Close, his next key's answer, and every other answer is his own choice, as in axList's review (CR-22); End process and Remove ask again before they act. D15, D5.

### axMCP's Refresh, 1 command, CR-85

- When: withheld: none; mark: act; app: axMCP; name: Session, Refresh.
- Gives: Move my focus. Reach: moves-him, another-program.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It asks the running server again for what it offers, by axMCP's own protocol (SR-113), and the list around him is replaced by the answer. D15.

### A read the inventory says moves him, 0 commands, CR-83

- When: withheld: none; mark: read; moves: true.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- It waits: The window runs write the field moves, and today it stands only on reads of the Navigation menu, which CR-40 sorts first. A read elsewhere that the inventory says moves him lands here in place of the rule below; none does yet, so this rule may sort nothing.
- Why: His caret or his row is elsewhere afterwards, though nothing in the content changed. D15.

### Any other read, 6 commands, CR-43

- When: withheld: none; mark: read.
- Gives: Read. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It shows or refreshes something and nothing is different afterwards. Each name it sorts is kept (the member kept), so a new read fails the check until somebody has looked at whether it moves him or only speaks. D1.

### A selection in a list of items, 32 commands, CR-44

- When: withheld: none; mark: change; name: Actions, Deselect all | Actions, Select all | Actions, Select all entries | Actions, Select all of your servers | Context, Select or deselect | Context, Select or deselect this entry | Context, Select to here.
- Gives: Move my focus. Reach: moves-him, his-next-key. In place of its own: Edit here where his next key there changes or deletes the rows in the window; Send to my apps where his next key there writes or deletes files; Run commands where his next key there starts or ends a program; where it cannot be told, the higher.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The selection is his and moves him; in a list it is what his own Delete, and each key that acts on several rows, then acts on: judged by what that key will do with it, as for the keys that select (CR-27). D15, D5.

### Select all in a text, 3 commands, CR-45

- When: withheld: none; name: Context, Select all.
- Gives: Move my focus. Reach: moves-him, his-next-key.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The selection is his, so he is moved; what his next key does with a selected text, the window's own undo brings back. D15, D5.

### Hiding the window, and axPass's Lock, 6 commands, CR-46

- When: withheld: none; name: Actions, Lock | Session, Hide | Session, Hide this window.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: He is moved out of the window, or what is around him is replaced by the field that unlocks. D15.

### axList's commands that write an item's fields, 6 commands, CR-86

- When: withheld: none; mark: change; app: axList; name: Actions, New item | Context, Change | Context, Clear fields | Context, Move to a list | Context, Rename | Context, Set fields.
- Gives: Edit here. Reach: in-window, moves-him, his-next-key, another-program. Needs as well: Move my focus. In place of its own: Run commands where the list has an action that starts a program with an item's fields; where it cannot be told, the higher.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The list's content changes, in a form or a list that opens and takes the focus; axList is an item window, so a program's change lands in the inbox. An item's fields are what an action of the list later starts a program with, by his own key: judged by what that key will do with them, so in a list that has such an action it needs Run commands. D14, D20, D5.

### A change that first opens a form or a list, 6 commands, CR-87

- When: withheld: none; mark: change; name: Actions, Add a member | Actions, Choose a value | Actions, New list | Actions, New list from a template | Actions, New smart list | Context, Move to section.
- Gives: Edit here. Reach: in-window, moves-him. Needs as well: Move my focus.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The window's content changes, and first a form or a list opens and takes the focus: so it needs Move my focus as well. D14, D15.

### The editors' Undo, 2 commands, CR-88

- When: app: axDown | axJSON; name: Actions, Undo.
- Gives: Edit here. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: In a text editor an undo changes the text in the window and nothing outside it, and Redo brings it back. D14.

### A change the inventory says moves him, 0 commands, CR-84

- When: withheld: none; mark: change; moves: true.
- Gives: Edit here. Reach: in-window, moves-him. Needs as well: Move my focus.
- The names it sorts are kept in the file (the member kept), app by app.
- It waits: The window runs write the field moves, and today no change carries it. A change that the inventory says moves him lands here in place of the rule below; none does yet, so this rule may sort nothing.
- Why: The window's content changes and he is elsewhere afterwards: so it needs Move my focus as well. D14, D15.

### Any other change, 53 commands, CR-47

- When: withheld: none; mark: change.
- Gives: Edit here. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The window's content changes where he is, and the window's own undo brings it back. Each name it sorts is kept (the member kept), so a new change fails the check until somebody has looked at whether it opens something or moves him. D14.

### A file opened in another app of axKit, 7 commands, CR-48

- When: withheld: none; mark: open; menu: Context, Open with axKit apps.
- Gives: Send to my apps. Reach: new-session. In place of its own: no program, N-11 where the app is a protected app; where it cannot be told, the higher.
- Why: Another axKit window opens with an argument, and judges it by its own permissions. D16, D8.

### An open that opens another axKit window, 25 commands, CR-49

- When: withheld: none; mark: open; name: Actions, Claude's working folder | Actions, Open the last screenshot in axRead | Context, Open file location | Context, Open in axJSON | Context, Open its file in axJSON | Context, Play folder in axMedia | Context, Preview | Context, Show in axFile | Context, Show program in axFile | Context, The workflow's file as text | Session, Edit in axDown | Session, New window | Session, Open the browser | Session, Show backups in axFile | Session, Show current file in, axFile | Session, Show current folder in, axFile | Session, Show the templates' folder in, axFile.
- Gives: Send to my apps. Reach: new-session.
- Why: Another axKit window opens, with an argument or none, and judges what arrives by its own permissions. D16.

### Showing a file or a folder in File Explorer, 9 commands, CR-50

- When: withheld: none; mark: open; name: Context, Show in File Explorer | Session, Show current file in, File Explorer | Session, Show current folder in, File Explorer | Session, Show the templates' folder in, File Explorer.
- Gives: Run commands. Reach: another-program. Asks each time: program-start.
- Why: It starts a program that is not axKit. D3.

### An open that takes a path, 1 command, CR-51

- When: withheld: none; mark: open; text: path.
- Gives: Move my focus. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: What is around him is replaced inside the window; and the place is a path the program names. D15, D25.

### An open that asks for a file or a folder, 8 commands, CR-52

- When: withheld: none; mark: open; name: Session, Add files | Session, Add folder | Session, Open | Session, Open a folder of workflows | Session, Open database | Session, Open folder.
- Gives: Move my focus. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It replaces what the window holds with a file or a folder; when a program names which, that is a path, and without one the Windows dialog is his to answer. D15, D25.

### A move of the folder the window is on, 1 command, CR-89

- When: withheld: none; mark: open; name: Navigation, Up one level.
- Gives: Move my focus. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The list is replaced by the folder above. The unasked zone does not move with it: it stays the folder his own hands last put the window on, so a move that leaves that folder asks as a path, with the folder it goes to, and what a program then names above it is a path and asks as well; a move inside it asks nothing. D15, D25.

### Any other open, 53 commands, CR-53

- When: withheld: none; mark: open.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It opens or moves inside the window: the focus, the list or what is around him is elsewhere afterwards. Each name it sorts is kept (the member kept), so a new open fails the check until somebody has looked at what it opens. D15.

### An interrupt of the program under the window, 4 commands, CR-104

- When: mark: act; name: Actions, Interrupt | Actions, Send Escape | Actions, Stop the reply.
- Gives: Run commands. Reach: another-program.
- Why: Interrupt and Escape go to the window's own program and ask nothing; Stop the reply ends the reply the window's own program is giving, which is the same act. D3, D34.

### A send to the program under the window, 7 commands, CR-54

- When: mark: act; name: Actions, Choose the model | Actions, Clear the conversation | Actions, Put a picture file into the conversation | Actions, Send message | Actions, Send the message | Actions, Send without recording | Claude Code, Choose the effort.
- Gives: Run commands. Reach: another-program. Asks each time: sent-text.
- Settings its commands change: ClaudeCode.model, ClaudeCode.effort.
- Why: A text or a command goes to the shell, to Claude Code or to a model's server. Claude Code's model and effort are set by such a command, so their settings' rows say Run commands as this rule does. D3, D37.

### A key sent to the shell, 3 commands, CR-55

- When: mark: act; menu: Actions, Send key.
- Gives: Run commands. Reach: another-program. Asks each time: sent-text.
- Why: The key goes to the program in the shell, which acts on it. D3.

### A line put into the field his Enter sends, 3 commands, CR-56

- When: mark: act; name: Context, Copy this line into the command field | Context, Quote this line in the message | Context, Quote this line into the message.
- Gives: no program, N-14. Reach: his-next-key, another-program.
- Why: The text lands in the command field or the message field, where his own Enter sends it: no program composes there. D5.

### A program started as administrator, 1 command, CR-90

- When: mark: act; name: Context, Start as administrator.
- Gives: no program, N-19. Reach: another-program.
- Why: It starts a program with the rights of an administrator of this computer. D28.

### axChatCloud's Open folder, 1 command, CR-91

- When: mark: act; name: Session, Open folder.
- Gives: Run commands. Reach: another-program, outside-files. Asks each time: program-start, path.
- Why: Claude Code starts again in a folder: a program start, and the folder is a path the program names. D3, D25.

### A program started, 11 commands, CR-57

- When: mark: act; name: Actions, Open the conversation | Claude Code, Force Claude to restart | Context, Open | Context, Properties | Context, Start | Context, Start, or open | Context, Windows menu | Session, New session | Session, Restart shell | Session, Start the server.
- Gives: Run commands. Reach: another-program. Asks each time: program-start.
- Why: It starts a program, or hands an entry to Windows, which starts the one that opens it: every start asks, a file Windows runs included. D3.

### A folder or a file handed to an access layer in a new window, 17 commands, CR-58

- When: mark: act; menu: Context, Open with axKit access layers | Session, Show current file in | Session, Show current folder in | Session, Show the templates' folder in.
- Gives: Send to my apps. Reach: new-session, another-program. Asks each time: program-start. Needs as well: Run commands. In place of its own: no program, N-11 where the access layer is a protected app; where it cannot be told, the higher.
- Why: Another axKit window opens with the folder or the file, and the access layer starts its program there, which is a start. D16, D3, D8.

### axChatCloud's Open folder in new window, 1 command, CR-59

- When: mark: act; name: Session, Open folder in new window.
- Gives: Send to my apps. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. Needs as well: Run commands.
- Why: Another axKit window opens on a folder, and Claude Code starts there. D16, D3, D25.

### An action of an axList list, 2 commands, CR-60

- When: mark: act; menu: Context, Actions of this list.
- Gives: Run commands. Reach: another-program. Asks each time: program-start.
- Why: An action of a list starts a program with the item's fields as its arguments, or only sets the item's fields or moves it, which starts no program. Which kind an action is stands only in the list's own file, so every action of a list asks as a program start: one that starts nothing asks all the same. D3.

### A link of the Help menu's resources, 31 commands, CR-61

- When: mark: act; menuEnds: resources.
- Gives: Run commands. Reach: another-program, network. Asks each time: address, program-start.
- Why: It starts the browser on an address of axKit's own choosing, or a tool of Windows: every address and every start asks, axKit's fixed ones among them. D3.

### axKit on GitHub, 18 commands, CR-62

- When: mark: act; name: Help, About, axKit on GitHub.
- Gives: Run commands. Reach: another-program, network. Asks each time: address.
- Why: It starts the browser on an address of axKit's own choosing: every address asks. D3.

### An act that takes a path, 1 command, CR-63

- When: mark: act; text: path.
- Gives: Send to my apps. Reach: outside-files. Asks each time: file-write, path. In place of its own: the confirmation C-3 where it overwrites a file no undo brings back; where it cannot be told, the higher.
- Why: It moves or writes files at a place the program names: a write of a file other than the window's own. D16, D25.

### A file written at a place the call names, 7 commands, CR-64

- When: mark: act; name: Session, Export conversation | Session, Export transcript | Session, New database | Session, Save as | Session, Save conversation as text | Session, Save history.
- Gives: Send to my apps. Reach: outside-files. Asks each time: file-write, path. In place of its own: the confirmation C-3 where it overwrites a file no undo brings back; where it cannot be told, the higher.
- Why: It writes a file other than the window's own; when a program names where, that is a path, and without one the Windows dialog is his to answer. D16, D25.

### A copy or a cut, 36 commands, CR-65

- When: mark: act; name: Actions, Copy answer | Context, Copy | Context, Copy its text | Context, Copy line | Context, Copy path | Context, Copy paths | Context, Copy the selection | Context, Copy without pasting | Context, Copy without putting in | Context, Cut | Help, Diagnostics, Copy diagnostics.
- Gives: Edit here. Reach: another-program. Asks each time: clipboard. Needs as well: Read.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It puts text on the clipboard, one of Edit here's two ways out, asked unless Copy without asking is ticked; what it takes out of the window is read, so it needs Read as well. D14.

### axCalc's answer copied in another base, 3 commands, CR-66

- When: mark: act; menu: Actions, Copy answer in.
- Gives: Edit here. Reach: another-program. Asks each time: clipboard. Needs as well: Read.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It puts text on the clipboard, asked unless Copy without asking is ticked; what it takes out of the window is read, so it needs Read as well. D14.

### axClipboard's Paste, 1 command, CR-67

- When: withheld: none; mark: act; app: axClipboard; name: Context, Paste.
- Gives: no program, N-12. Reach: another-program.
- Why: It types a kept entry into whatever program is in front. AX-11.25 keeps axClipboard's pasting into another program for his hands alone, and axClipboard is a protected app, whose window answers no program. D8.

### The clipboard's picture brought in, 1 command, CR-92

- When: withheld: none; mark: act; name: Session, Read the clipboard's picture.
- Gives: Edit here. Reach: another-program, in-window. Asks each time: paste.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It brings in what another program put on the clipboard: a paste, asked every time. D14, D35.

### axFile's Delete and Undo, 2 commands, CR-105

- When: mark: act; app: axFile; name: Actions, Undo | Context, Delete | Context, To the Recycle Bin.
- Gives: Send to my apps. Reach: outside-files. Asks each time: file-write. In place of its own: the confirmation C-3 where the delete is outside the Recycle Bin, or the undo takes away what no undo brings back; where it cannot be told, the higher.
- Why: It deletes, or takes back a move or a rename of, files of his on the disk: a write of files other than the window's own. D16, D10.

### A clearing, a delete or an undo in a window of items, 11 commands, CR-68

- When: mark: act; name: Actions, Add Done to every item | Actions, Clear history | Actions, Clear variables | Actions, Remove Done from every item | Actions, Undo | Context, Archive | Context, Delete | Context, Remove | Session, Clear queue | Session, Clear transcript.
- Gives: Edit here. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: Clearing is Edit here, like Backspace in a field, and each clearing gets an undo held in memory; until a clearing's undo is built, the clearing stays as MC-7.0's gate marks it today (SPEC AX-11.29). A delete or an undo in a window of items changes what the window holds, and in an item window a program's change lands in the inbox. D19, D14, D20.

### A process ended in axProcess, 2 commands, CR-69

- When: mark: act; name: Context, End process | Context, End process tree.
- Gives: Run commands. Reach: another-program, no-undo. Confirms: C-4, whatever is on. In place of its own: no program, N-10 where the process is one of axKit's own or a running screen reader; where it cannot be told, the higher.
- Why: It ends a program the window did not start, and what that program held is gone: the fourth confirmation, and never one of axKit's own processes or a running screen reader. D3, D10, D17.

### A program the window started, ended, 2 commands, CR-106

- When: mark: act; name: Actions, Stop the running action | Context, Stop.
- Gives: Run commands. Reach: another-program, no-undo.
- Why: It ends a program the window itself started: a process ended, with no confirmation. End Claude and close this window closes the window as well, and so stands with Exit (CR-70). D3.

### Exit and Quit, 20 commands, CR-70

- When: mark: act; name: Session, End Claude and close this window | Session, Exit | Session, Quit axClipboard | Session, Quit axHelp | Session, Quit axOpen | Session, Quit axTemplate.
- Gives: no program, N-10. Reach: no-undo.
- Why: It ends axKit's own process of that app (End Claude and close this window ends Claude Code and closes the window). A window started at a program's request may be closed only by that same program (D31, his answer of 2026-12-25; SR-29 as built lets any asker, to be changed); such a close never discards unsaved work. D17, D31.

### What replaces all the window holds, 4 commands, CR-107

- When: mark: act; name: Session, New | Session, New conversation | Session, Reload.
- Gives: Edit here. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: What the window holds is replaced in the window's memory, a clearing with its undo; the window asks first where unsaved work would go, and that question is his alone. D14, D19.

### A change of the database through KeePassXC's tool, 6 commands, CR-72

- When: mark: act; app: axPass; name: Actions, New entry | Actions, New group | Context, Move to a group | Context, Rename | Context, To the Recycle Bin | Session, Refresh.
- Gives: Edit here. Reach: another-program, outside-files. In place of its own: the confirmation C-3 where To the Recycle Bin where the database has no Recycle Bin, or the entry is already in it: KeePassXC's tool then deletes it for good (src/AxPass.Core/PassBin.cs); where it cannot be told, the higher.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: axPass is a protected app and answers no program; the row is sorted as its act would be: axPass runs KeePassXC's tool, which changes the database the window holds. An entry put in the database's Recycle Bin is a move to that group, which brings it back; where the database has no bin, or the entry is in it already, the same command deletes it for good, the higher. It stands before CR-71, since an entry renamed is no file of his on the disk. D8, D14.

### The Save of the window's own file, 2 commands, CR-108

- When: mark: act; name: Session, Save; app: axDown | axJSON.
- Gives: Edit here. Reach: outside-files. Asks each time: own-save.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The window's own file is one of Edit here's two ways out: asked unless Save without asking is ticked. D14.

### A file or a folder made, saved, renamed, packed or unpacked, 8 commands, CR-71

- When: mark: act; name: Actions, New folder | Actions, New JSON file | Actions, New Markdown file | Actions, New text file | Context, Compress to zip | Context, Extract here | Context, Rename | Session, Back up now | Session, Save.
- Gives: Send to my apps. Reach: outside-files. Asks each time: file-write. In place of its own: the confirmation C-3 where it overwrites a file no undo brings back; where it cannot be told, the higher.
- Why: It writes or renames a file of his on the disk, other than the window's own. D16, D10.

### A file added to axMedia's queue from axFile, 1 command, CR-73

- When: mark: act; name: Context, Add to axMedia's queue.
- Gives: Send to my apps. Reach: new-session.
- Why: It hands a file to another axKit window, axMedia's, and opens it when none is open; axMedia judges it by its own permissions. D16.

### A sensitive app's own door to a program, 3 commands, CR-74

- When: withheld: toolsDoor.
- Gives: no program, N-6. Reach: permissions.
- Why: Of the switches of axKit Tools the rules above leave the one in a sensitive app's Session menu. It opens the window to a program: what programs may do there, which no program changes; with the gate a protected app's door closes for good (N-12). D12, D8.

### The passphrase of the approvals, 1 command, CR-111

- When: withheld: approval; name: Options, Approval passphrase.
- Gives: no program, N-9. Reach: permissions.
- Why: The passphrase that signs an approval is a secret: no program reads it or types it, and no asker's exception reaches it. D17.

### The approval of an outside report, 2 commands, CR-75

- When: withheld: approval.
- Gives: no program, N-5. Reach: permissions.
- Why: A signed approval is his answer to an outside report: what work on it is allowed afterwards, kept in his record. It is a surface of his hands alone, which no asker reaches or answers, and no proved asker's exception covers it (those cover a change of a permission alone, AX-11.17 and AX-11.21). D12, D17.

### The licence with his agreements, 18 commands, CR-76

- When: withheld: agreements.
- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: As a command it opens a text over the window. The text holds his agreements, which name his folders and files: no program reads it, whatever is on (SR-107). D15.

## The exceptions, sorted by hand

### Actions, Answer (axCalc), X-1

- Gives: Edit here. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It works out the line of the field and adds it to the history: a change of what the window holds. D14.

### Context, Take this line's expression into the field (axCalc), X-2

- Gives: Move my focus. Reach: moves-him, his-next-key.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It puts a line of the history into the field and takes him there; his next key works it out, inside the window. D15, D5.

### Help, Diagnostics, Test a key (every app that has it), X-3

- Gives: Move my focus. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: While the test runs his keys are said and do not act, so what is around him is replaced, and nothing leaves the window. D15.

### Navigation, Claude's question again (axChatCloud), X-4

- Gives: no program, N-7. Reach: moves-him, his-next-key, permissions.
- Why: It opens the question Claude Code waits on and puts him on its list of answers, where his own next key answers it: judged by what that key will do, which is an answer no program gives. D5, D12.

### Open (axMCP), X-5

- Gives: Run commands. Reach: another-program. Asks each time: program-start.
- Why: In axMCP the shared key Open, on a server, starts it: the key's name hides the menu row Start, or open. D3.

### Delete; New item (axMCP), X-6

- Gives: no program, N-16. Reach: permissions, another-program.
- Why: In axMCP the shared keys add a server and take one away, a kept command line: the menu rows Add server and Remove, whose sorting they take (CR-12). D6, D41.

### Change the field; Check the field; The next value of the field; The previous value of the field (axMCP), X-7

- Gives: Run commands. Reach: his-next-key, another-program. Asks each time: sent-text.
- Why: In axMCP a field is an argument of a tool, which his own next Call sends to the server: judged as the send. D5, D3.

### Change the field; Check the field; New item; The next value of the field; The previous value of the field (axTemplate), X-8

- Gives: Edit here. Reach: in-window, his-next-key, another-program. Needs as well: Run commands.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: In axTemplate a field is a template's text, which his own hotkey later types into the program in front: as the menu rows that change a template (CR-21). D20, D5, D30.

### Change the field; Check the field; New item; New list; The next value of the field; The previous value of the field (axPass), X-9

- Gives: Edit here. Reach: another-program, outside-files.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: In axPass the shared keys make an entry and a group and change an entry's fields through KeePassXC's tool: as the menu rows New entry and New group (CR-72). D8, D14.

### Change the field; Check the field; The next value of the field; The previous value of the field (axList), X-10

- Gives: Edit here. Reach: in-window, his-next-key, another-program, permissions. In place of its own: Run commands where the list has an action that starts a program with an item's fields; no program, N-16 where the row is a list's own row, whose fields are the list's configuration; where it cannot be told, the higher.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: In axList a field of an item is what an action of the list later starts a program with, by his own key: judged by what that key will do with it, so in a list that has such an action it needs Run commands. On a list's own row the same keys write the list's configuration, which holds its actions, a command line: his hands' alone there, as Edit the list's configuration is (CR-78). D14, D20, D5, D6.
