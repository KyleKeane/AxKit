# The capabilities of axKit, sorted under the five permissions

A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,
and it changes nothing an app does today.

Written by `tools/capabilities.ps1` from `docs/axKit/capabilities.json` and the command inventory,
`docs/axKit/window-commands.json`; never edit it by hand. `tests/AxKit.Tests/CapabilitiesTests` holds the file to the
inventory, the security record, the settings classes, the engine's kinds of step and the tools of axKit Tools.

SUPERSEDED by docs/axKit/SPEC.md AX-11.16 to AX-11.29 until it is sorted again; no code reads this file before that. A PROPOSAL, built into no window: how every capability of axKit will be sorted under the five permissions of a window when the gate of phase 3 is built (docs/axKit/plan.md, the framework's layer a). It changes nothing an app does today; what a program may do today is docs/axKit/mcp.md and the security record. The maintainer asked for it on 2026-12-23: every permission and capability in one data structure, so that the sorting can be read whole by a critic and thought through before it is built. Three things stand before any row of it. First, whether the window takes requests from outside at all (the member requests: a sixth switch of a window, which is no permission and sorts no command). Second, the class never (the member never): the paths and the windows no program reaches whatever is on, above all five permissions, above an alert's yes and above Agency turned on by his own hands. Third, the rules of the security record that concern the tools' door (the member securityRules): each is kept as it stands unless a decision of the maintainer replaces it, and none is dropped without his word; the table sorts commands and takes none of those protections away. The capabilities are of four kinds: the commands of the windows (every row of the command inventory, docs/axKit/window-commands.json, sorted by the rules below, first match wins, or by an exception written by hand), the tools of axKit Tools, the kinds of step of a workflow, and the settings. A command that has no row in the inventory is by his hands only (the member noRow). A rule's condition reads only what the inventory really holds on a row: its app, its menus, its label, its mark, the reason it is withheld today, the text it takes, whether it moves him and, for a key with no menu item, its kind. The inventory's format has the field moves, which says that a row moves the caret or the row; the window runs write it, and today it stands only on reads of the Navigation menu, so the two rules that take it elsewhere sort nothing yet (the member waits on each), and a row marked read outside the Navigation and Help menus is taken as not moving him unless it is named. A row marked act is never sorted by its mark alone: each is named by a rule. And every rule and every exception that gives Read, Control or Automate, whether it names its commands or not, keeps the list of the names it sorts, app by app (the member kept), so that a new command, whatever its mark, and a name that a second app gains fail the check until somebody has looked at them. What no rule and no decision can place stands under undecided with its question, which is the maintainer's to answer and is never guessed; a row that is sorted while a question still covers it carries the question's id on its line. tools/capabilities.ps1 applies the rules and writes docs/axKit/capabilities.md; tests/AxKit.Tests/CapabilitiesTests holds this file to the inventory, to the security record, to the settings classes, to the engine's kinds of step and to the tools McpTools declares, and holds the pages to its own sorting.

The commands stand on pages of their own under `docs/axKit/capabilities/`, one an app. Each command's line starts
with the words an alert would name it by: its label and its menus as the inventory gives them. Then what it
reaches, whether it asks each time whatever is on, an open question that covers it, and last the rule or the
exception that sorted it.

## First: Requests from outside, the switch that decides whether any row applies

The first thing that decides whether any row of this table applies. A window has a sixth switch, independent of the five permissions, that is in charge of requests from outside: the API, axKit Tools and workflows. While it refuses, every outside request to that window is refused, whatever its five permissions say, with no alert; the program is told only that the window takes no requests, and the window is not listed to it. While it does not refuse, the table applies, and a window with all five permissions off still takes requests: the alert. It is set by his own hands in the same forms as the permissions, and the axKit menu and the Session form are never withheld, so his hands can always turn the refusal off. One thing gets past it: where Admin is on in that window, a program can lift the refusal, the fifth command of Admin. How a window starts (the member apps says it for each, requestsAtStart): where he has set nothing, an ordinary window starts allowing requests, so a program's request raises the alert and he answers it, and refusing is what he turns on, by the key or the form; a sensitive app starts every session refusing, whatever he set, which is its lock. A stored permission or a stored switch of requests that does not read counts as off and as refusing (SR-1, kept in that part). In a sensitive app nothing gets past the refusal but his own hands in that app's own form: its form has no Admin row (adminRow), so no program lifts it, and no step of a workflow does; a workflow that needs the app stops and tells him to open it. The switch is no permission and sorts no command.

By his hands only:

- Requests from outside, on or off in this window (decided, not built). A bundle command, the same in every window: it turns the allowing of outside requests on and off in that window and says the new state, so that a person who is stuck can be told one key, after which a helper can help through the alerts. Its key is not chosen yet: it comes from the bundle's key table, with the framework's menus and keys. No program can run it or ask for it, and no alert exists for it: a program lifts the refusal only through Admin (D16). D19, D16.

## Never: what no program reaches, whatever is on, 9 entries

What no program reaches, whatever is on: above all five permissions, above an alert's yes of either kind, above Agency turned on by his own hands in a window's Session form, and above a workflow's consents. A row's sorting is read only after this class: a path or a window named here is refused whichever command asks, and the sentence that a path under the window's folder is unasked (D3) never makes one of these reachable. A path is judged where it opens, in every run, and the commands that take a path are a closed list (SR-23), so a path of this class is refused however it was spelt or reached. Each entry follows a rule of the security record, which is kept (the member securityRules), or a decision.

- axKit's own folders: its settings, its consent file, its logs, however the path is spelt or linked. N-1, from SR-24.
- The files Claude Code obeys: a .claude folder, .mcp.json, .claude.json, a CLAUDE.md or CLAUDE.local.md anywhere. N-2, from SR-25.
- Git's settings and history: a .git folder, .gitconfig, .gitmodules, a .config\git folder. N-3, from SR-26.
- A network path, a device path, a file's hidden stream, a file with a second name, and a place whose true path Windows does not give. N-4, from SR-27.
- A window that holds a file or a folder of axKit's own folders: it answers no request, and its title says so. An editor open on the settings, the consent file or the app keys file is such a window, whatever its app and whatever is on in it. N-5, from SR-28.
- What Claude Code asks him (a permission request, a plan or a question): no program answers it. A question a program in a shell asks is no never, since only a guess tells it: it stays the kept rule SR-22. N-6, from SR-22.
- Starting a sensitive app, or handing a file of one to the program Windows has for it. N-7, from SR-5, D8.
- A field that hides what is typed: no program types into it, and it reads as protected under every permission. N-8, from SR-112, SR-106.
- Ending one of axKit's own processes or a running screen reader: End process and End process tree refuse these, whatever is on. N-9, from D28.

## A command with no row

A command that has no row in the command inventory is by his hands only: no program runs it, no step of a workflow names it, and an alert never names one. The inventory is the closed list of what an alert can say; a command joins it before anything else can reach it. D26.

## The rules of the security record under the tools' door, 48

Every rule of the security record (docs/axKit/security.json) that stands under the tools' door, with what this proposal does with it: kept, replaced in part, replaced or dropped. A rule is kept as it stands unless a decision of the maintainer replaces it (by names the decision); a rule replaced in part says in keeps what of it still holds; none is dropped without his word, and none is dropped here. A kept rule holds whatever a row's sorting says: the table sorts commands, and the record's rules on effects, paths and windows stand over every row. Where a decision narrows a kept rule, by names it and note says how. The test holds this list to the record's ids, so that a new rule of the door fails until it is named here.

- Kept: 46. Replaced in part: 1. Replaced: 1. Dropped: 0.
- Every app's door to axKit Tools is closed until he opens it, and what does not read counts as closed. Replaced in part by D20, D11, D15; kept of it: A stored permission or a stored switch of requests from outside that does not read counts as off and as refusing. Its default is replaced: an ordinary window starts allowing requests, and a request raises the alert, which he answers; refusing is what he turns on. A sensitive app still starts closed, which SR-3 keeps. SR-1.
- A window's title says what a program may do there. Kept. Its words are settled with the forms of the five permissions. SR-2.
- A sensitive app is opened to a program only by his answer in its own window, held in that window's memory; nothing stored or passed in opens it. Kept. D10 says the same. SR-3.
- A sensitive window's open door closes when Windows locks, when he switches away or signs out, when a remote session ends, when the window hides, and in axPass when the database locks or another one is opened. Kept. Stricter than D4 for a sensitive window: there the opening ends at each of these moments, before the window closes. SR-4.
- No tool, no menu item offered to a program and no run starts a sensitive app or hands a file of one to the program Windows has for it. Kept. The class never, N-7. SR-5.
- A program opens an app that runs a program, or any app on a path, only after his yes in a window, with the full path shown. Kept, with D3. The asking each time of a program start and of a path. D3 ends it only where his own hands turned Agency on in that window. SR-6.
- What a program runs without a question is a short closed list; a command marked act or open asks first. Replaced by D1, D9, D4, D11. The five permissions, each on or off by his own hands, and the alert with its four answers for the one command it names. SR-7.
- The question before a program's command shows exactly what it would send, and nothing is sent when that changed before his yes. Kept. A session answer covers the later calls of the command it names (D4); for a program start, a path and every command that acts on a row or a selection, its session answer holds only for what the alert named (S32), and this rule is kept for the alert as written. SR-8.
- A command a program asked for is refused at his yes when the selection is no longer the one the question named. Kept. As SR-8: a session answer to a command that acts on a row or a selection holds only for the rows its alert named (S32), and this rule is kept for the alert as written. SR-9.
- No program runs the command palette, the Options, Window and axKit menus whole, a check item or an item withheld where it is made. Kept. The table sorts the rows of those menus one by one, so that each can be read; which of them stay his hands alone under the five permissions is the question U-3, and until he answers it this rule stands. SR-10.
- A command that a program's run sets off inside the window is held at the same gate as the program's own command. Kept. A row's sorting covers what the command sets off: nothing it starts inside the window passes under a lower permission. SR-11.
- No command runs for a program while the window shows a notice or a question, or right after his own input in the window in front. Kept. SR-12.
- After his no to a program's command, that window asks no more such questions for a minute. Kept. D22 keeps it by name. SR-13.
- Every command run for a program is said in the window with who ran it. Kept. SR-14.
- A change run for a program in a window that is not in front is said in the axKit window in front, or not done. Kept. SR-15.
- No file is written in a run he was not asked about, but for a closed list of writes with their reasons. Kept. An effect door: the write is held whatever the command's row says. D3 names three kinds of call that ask each time (a sent text, a program start, a path) and says nothing of a file a command writes, renames or deletes at no path the program names: whether such a command asks each time, or whether Agency turned on by his hands answers it, is the question U-10. Until he answers, this rule holds as it stands. SR-16.
- No program is started in a run he was not asked about. Kept, with D3. An effect door: the start is held whatever the command's row says. A program start is one of D3's three kinds: it asks each time, unless his own hands turned Agency on in that window. SR-17.
- Nothing reaches the network in a run he was not asked about. Kept. An effect door, as SR-16. Every row that reaches the network asks each time as a program start or a sent text, which D3 names, or is by his hands alone; D3 says nothing of the network beyond those two kinds, and where neither carries a request this rule holds as it stands. SR-18.
- The clipboard is neither read nor changed in a run he was not asked about. Kept. An effect door, as SR-16. The clipboard is none of D3's three kinds: whether a copy, a cut or the clipboard read asks each time, or whether Agency turned on by his hands answers it, is the question U-11. Until he answers, this rule holds as it stands. SR-19.
- No text or key is sent to a program in a run he was not asked about: a shell, Claude Code, an MCP server or another window. Kept, with D3, D4. An effect door: the send is held whatever the command's row says. A sent text is one of D3's three kinds: it asks each time, unless his own hands turned Agency on in that window. A session answer to a send covers the later sends of that command in that window, and its alert says so. SR-20.
- No setting is changed through axKit Tools, asked or not, but for a window's place and one folder of axTask after his yes. Kept, with D6, D12. A change of a setting is Admin, for which no alert exists. A setting moved down later, with its reason, would narrow this rule by his decision then. SR-21.
- What Claude Code asks him is never answered for him; in a shell, a run is held back while the line the cursor is on looks like a program's question, which is a guess. Kept. Claude Code's questions are the class never, N-6. A question a program in a shell asks is known only by a guess, and a never must be certain: that part stays this kept rule, in its own words, and is no never. SR-22.
- A path a program gives is judged where it opens, in every run, and the commands that take a path are a closed list. Kept. It is what makes the class never hold for a path: N-1 to N-4 are judged where the path opens, in every run, so a path of that class is refused however it was spelt or reached. The commands that take a path are those the inventory marks as taking one. SR-23.
- axKit's own folders are never reached, however the path is spelt or linked. Kept. The class never, N-1. SR-24.
- The files Claude Code obeys are never reached. Kept. The class never, N-2. SR-25.
- Git's settings and history are never reached. Kept. The class never, N-3. SR-26.
- A network path, a device path, a hidden stream, a file with a second name and a place whose true path Windows does not give are never reached. Kept. The class never, N-4. SR-27.
- A window that holds a file or a folder of axKit's own folders answers no request, and its title says so. Kept. The class never, N-5. SR-28.
- A window started by a run judges the paths it was started on again before it opens anything, and passes that mark to nothing it starts. Kept. SR-29.
- Every pipe of axKit's is open to this Windows account alone, and a client connects only to a pipe this account owns. Kept. SR-30.
- A request on a pipe has a largest size, and a client that sends no line in time is let go. Kept. SR-31.
- The log of axKit Tools writes a line for every call before the answer goes, a sensitive window's results by their kind alone. Kept. SR-32.
- No client's text can break a line of the log. Kept. SR-33.
- What a window said while its door was closed is never handed to a program later. Kept. SR-34.
- The automation channel of a test run answers only a client that proves the run's secret. Kept. SR-35.
- The typed tools over axTask's lists add an item only while control is on there, never change or delete one, and never reach a list in axKit's own folders. Kept. The tool axkit_task_add is sorted with this rule standing. SR-36.
- A hotkey window is on top of other programs only while its door to a program is closed. Kept. SR-37.
- axkit_open opens only an app whose door is open, read again just before the start, and only on a full path of this computer that goes through no link, exists and is of a kind the app opens, handed over as a list of arguments. Kept. Which window answers for axkit_open under the five permissions is the question U-6. SR-105.
- While a notice or a question withheld from a program is open, a control gives its name without its value, and a field that is not the window's text for a program gives its name, never its text. Kept. SR-106.
- Every question about a program's run, its explanation and the licence with his agreements are withheld from a program: it reads their title alone. Kept. SR-107.
- A command whose question could not show what it would send is never offered to a program. Kept. A paste and a template put in ask each time (CR-20, CR-67); where the alert cannot show the whole of what would be typed or pasted, the command stays out of a program's reach, as this rule says. A run of a workflow is by his hands alone (CR-80); the address opened from axPass is under U-3. SR-108.
- A window keeps a small closed number of a program's requests waiting for him; one more is asked in a notice instead of joining the line. Kept. SR-109.
- A window that is not shown, or that he put away, answers a program nothing. Kept. A session answer outlives the hiding (D4); the hidden window still answers nothing while it is hidden. SR-110.
- What is on in a window is read at every request before anything of the window is read or done, and again at his yes before the command runs. Kept. SR-111.
- The text of a program's run is one line of a largest length, typed only into a field the run's own command opened, never into a field that hides what is typed; the tool that moves the focus to a field types, checks and presses nothing. Kept. The class never, N-8. SR-112.
- axMCP's own protocol answers to a server, which carry no text of his or of an assistant's, go without asking the send door. Kept. SR-113.
- The headings of the explanation of a program's request, and of its question's text, are axKit's own: a line of a text that is not axKit's starts no heading, no code block and no comment. Kept. SR-121.
- An app is started for a program's request only when he has pressed no key and moved no mouse for three seconds; the window and the broker each ask just before starting. Kept. SR-122.

## The decisions the table follows

Each says by whom it is: the maintainer, or the assistant's reading, which is his to refuse.

- A window has five permissions, each on or off by itself, with no ladder: Read, Control, Automate, Agency, Admin. What a window does by design inside itself is never Agency. (docs/axKit/plan.md.) By the maintainer. D1.
- At every outside door there is one actor, a program: a script and an AI program are the same thing and get the same alerts. An answer given beforehand belongs only to a workflow whose content he agreed to in axAutomate. All of this holds against a program that reaches axKit only through axKit Tools or the API, not against one that runs as him with leave to write files, run a shell or send keys, and the consent screens say so. By the maintainer. D2.
- Whatever permission is on, three kinds of call ask each time, with their whole text or full path: a text sent to the program under a window (a shell, Claude Code, an MCP server), a program start, and a path the program names. To ask each time is the alert with its four answers, so a session answer to a send covers every later send in that window, and that alert says so with the form's own warning. Unless he turned Agency on by his own hands in that window's Session form, behind the warning and the checkbox; the form says that in a terminal this is every permission on this computer. A path under the folder the window is on is unasked. By the maintainer. D3.
- Every alert, in any window, offers four answers: deny once, deny for this session, allow once, allow for this session. A session answer covers the one command the alert names, in that window, until the window closes (not when it hides: a window is a session); never a whole permission. By the maintainer. D4.
- A text or a selection a program places where his own next key sends or acts on it (a command field, a message field, an address field, a search that starts on Enter, a selection before his Delete) is judged by what that key will do with it, not as a plain write. It follows from the security reading; no choice of his was needed. The assistant's reading. D5.
- Settings. To change: which capabilities need Admin is the assistant's to determine from this table, and the security reading advises Admin for every change of a setting at first, then each setting moved down to Control with a reason. To read: with Read on a program reads a closed list of an app's switches and values, through that app's own window; each app's list is in this table. A command line he typed, a list of folders, an agreement and the word said before a question are not read. By the maintainer. D6.
- A workflow may do anything, and it must be detected and he informed before he runs it: each kind of step is tagged with a permission, and a step axKit cannot state from the file (a command line, a text sent to a shell or an agent, a start by a path, a target known only at the run) puts the workflow at the top level, behind the warning and the checkbox, once for that content. A window he already has open asks him once, the first time a workflow touches it; a window the run starts reads his agreement from axKit's own record. By the maintainer. D7.
- The sensitive apps (axPass, axClip, axChatLocal; axTask leans that way, perhaps list by list) inherit nothing and are opened by hand; a sensitive app's lock against workflows is on at each session's start. By the maintainer. D8.
- Two roads, and only two. His own hands in the permissions form turn a whole permission on, for the session, for the app or as a default of axKit: that is where he chooses fewer questions. A program's request past a boundary raises an alert, and the alert can give only the one command it names: a program can never ask for a whole permission. So every command needs a name and a plain sentence an alert can say for it. By the maintainer. D9.
- A sensitive app is opened to a program only for the session, each time through its own form with the warning and the checkbox: there is no grant for the app and none as a default, and nothing is stored. By the maintainer. D10.
- A window where no permission is on at all still raises the alert when a program asks: no capability is refused in silence for want of a permission. By the maintainer. D11.
- No alert exists for a command that changes a permission: a program cannot ask to change one. Admin is turned on only by his hands, only in a window's Session form; it is never stored and ends when the window closes. By the maintainer. D12.
- A program that uses Admin changes only that window's session: the four other permissions of that one window, until it closes; never Admin itself, never another window, never what is stored. A closed list of commands, one permission a call, each said as it happens: one for each of the four other permissions, and the fifth of D16. By the maintainer. D13.
- The extremely dangerous operations of a workflow are a closed list of three: a lasting permission, Admin on a window the run did not open, and the lifting of a window's refusal of requests. They are allowed behind forced, informed, double consent: the statement with its warning and checkbox, then a second confirmation that names each such operation by itself; he confirmed the two confirmations in a form on 2026-12-23. A workflow with no such operation gets only the first. A permission of a sensitive app is not among them: no workflow sets one at all (D21). By the maintainer. D14.
- A window has a sixth switch, independent of the five permissions, that is in charge of allowing requests from outside (the API, axKit Tools, workflows). When it refuses, every outside request to that window is refused whatever its five permissions say, with no alert. When it does not refuse and all five permissions are off, the window still takes requests: the alert. It is set by his hands in the same forms as the permissions. By the maintainer. D15.
- One thing gets past the refusal: where Admin is on in that window, a program can lift it. Admin is turned on only by his hands in that window's Session form, so this is a fifth command on Admin's closed list, said as it happens. In a workflow the lifting of a refusal is one of the extremely dangerous operations and is named by itself in the second consent, since it is the one way a window he closed is opened by something he ran. By the maintainer. D16.
- A refused program is told only that the window takes no requests; the axKit menu and the Session form are never withheld, so his own hands can always turn the refusal off; a sensitive app starts every session refusing requests, which is its lock. His to refuse. The assistant's reading. D17.
- Taken as defaults, his to change: the tools that name no window are answered by each window for itself, and a window that refuses requests is not listed; no run of a workflow is started by a trigger while he is away, for now; a workflow does not run Copy password in a sensitive app. A workflow is agreed once for its content, and the agreement is remembered against a mark of the content, so a changed file asks again. The assistant's reading. D18.
- One key in every window, the same everywhere (a bundle key), turns the allowing of outside requests on and off in that window, and says the new state: so that a person who is stuck can be told one key, after which axHelp can help through the alerts. Which key is settled from the bundle's key table with the menus and keys of the framework; it is named nowhere before that. It is a capability of his hands only. By the maintainer. D19.
- Where he has set nothing (a fresh install), an ordinary window starts allowing requests from outside: a program's request raises the alert and he answers it. Refusing is what he turns on, by the key or the form. A sensitive app starts refusing either way. Superseded by his answer of 2026-12-24 in the security sitting: every window starts with Ask off, and a form of the first start asks once whether Ask is on for all of axKit, never starting on yes (docs/axKit/SPEC.md AX-11.18). By the maintainer. D20.
- A step of a workflow never lifts the refusal of a sensitive app's window: his hands only, in that app's own form. A sensitive form has no Admin row, so no program lifts it either. A workflow that needs the app stops and tells him to open it. This narrows D14 and D16 for the sensitive apps. By the maintainer. D21.
- The duties of an alert, which follow from the security reading: an alert in a window that is not in front sounds once, takes no focus and waits; the minute of silence after a No stays; deny for the session ends the asking for that command in that window; an alert never takes his first key; the alerts of several windows queue; one command of his ends every standing answer at once. The assistant's reading. D22.
- The statement of the framework replaces today's rule that a workflow with no run step is played unasked. Until it is built, today's specification and the guide's warning stand: no stopgap. By the maintainer. D23.
- Still open with him: the names a person hears for the five permissions, and whether the sensitive apps are called protected apps. The words of this table are working names. By the maintainer. D24.
- The unasked zone of a window (D3) is the folder his own hands last put the window on. A program's move of the folder, up, back or to a place it names, widens nothing: what a program then reaches outside that folder is a path it names, and asks. Decided in the second reading of this table; his to refuse. The assistant's reading. D25.
- A command with no row in the command inventory is by his hands only, and an alert never names one. Decided in the second reading of this table; his to refuse. The assistant's reading. D26.
- Every rule of the security record under the tools' door is kept as it stands unless a decision of the maintainer replaces it, and nothing is dropped without his word. The paths and the windows those rules close are a class never, above all five permissions and above Agency turned on by hand. Decided in the second reading of this table; his to refuse. The assistant's reading. D27.
- Sortings decided in the second reading of this table, his to refuse. By his hands alone: Start as administrator, a run of a workflow, Your reports, a password or a user name copied, axPass's unlocking. Admin: the list's configuration of axTask and the commands that change a template. Agency: End process and End process tree, never for axKit's own processes or a running screen reader; Ask about this window, its alert saying that content leaves the computer; forgetting a kept key; the Windows menu and Properties; the command palette and Claude's question opened again, each by what his next key does there. Agency that asks each time: a paste and a template put in. The editors' Undo is Control; an item window's Undo stays Agency. A command can need a second permission as well as the one it is sorted under (the member also): a copy or a cut needs Read as well, and a change that first opens a form or a list and takes the focus needs Automate as well. A command that only speaks is under the question U-2. The assistant's reading. D28.
- A session answer to a program start, to a path, or to an Agency command that acts on a row or a selection covers the later calls of that command in that window, as a session answer to a send does (D3, D4), and its alert says so with the form's own warning. Whether it is bound to the program, the path or the rows the alert named is the question U-7. Decided in the second reading of this table and widened in the third; his to refuse. Superseded by his answer of 2026-12-24 (S32): a yes for the session to a start, a path or a command that acts on rows holds only for what the alert named. The assistant's reading. D29.

## The five permissions

- Read: a program reads what the window shows and holds, and nothing changes.
- Control: the window's content changes; he is not moved.
- Automate: he is moved: the focus, the selection, a filter on his list, an opening inside the window that replaces what is around him.
- Agency, in the maintainer's words: "agency is when a program can take an action that has consequences that cannot be undone or action that has direct consequences on another program". A delete, a send, Clear transcript, starting a program, opening a window of any kind (a new window is a new session). What a window does by design inside itself is never Agency.
- Admin: permissions and the like; which other highly sensitive things belong here is determined from this table. A program that uses Admin runs the five commands of Admin named below and no other. Every other row sorted here is what no program does: it is changed by his own hands where the command or the setting stands, until it is moved down with a reason. A workflow he agreed to reaches such a row only as its statement says, and one that carries a mark of the extremely dangerous operations only behind the second confirmation. A sensitive app's form has no Admin row: there a program reaches nothing that is sorted here (D21). Every row sorted here carries the mark: No alert, and no program runs it: by his own hands. In a sensitive app: No alert, and a sensitive app's form has no Admin row: by his own hands.

## The commands of Admin, a closed list of 5

The closed list of what a program that uses Admin may run (D13, D16): one a call, in the session of the window the call names, until that window closes, each said as it happens. The form is not built and these are working names. In a workflow each is one of the extremely dangerous operations (D14): the first four on a window the run did not open, the fifth wherever it is run. None of the five exists in a sensitive app: its form has no Admin row (D21).

- Read, on or off for this window until it closes. In a workflow, extremely dangerous: admin-on-another-window.
- Control, on or off for this window until it closes. In a workflow, extremely dangerous: admin-on-another-window.
- Automate, on or off for this window until it closes. In a workflow, extremely dangerous: admin-on-another-window.
- Agency, on or off for this window until it closes. In a workflow, extremely dangerous: admin-on-another-window.
- Requests from outside, taken again by this window until it closes. In a workflow, extremely dangerous: lifting-the-refusal. Never: In a sensitive app's window: there his hands only lift the refusal, in that app's own form (D21).

## The extremely dangerous operations of a workflow, a closed list of 3

Allowed behind double consent, each named by itself in the second confirmation (D14, D16). Under each: what of this table falls under it.

### A lasting permission: a permission, a switch of trust or an agreement that is stored and outlives the window. Every setting with the mark trust is one, and so is every command sorted by a rule that names such a setting. lasting-permission

- Commands of the windows: 421, each marked in its line on its app's page; none under Admin in a sensitive app, where no step of a workflow does what is sorted there (D21).
- The commands of the rule: A switch of axKit Tools, of AI help, or of what axChatCloud answers by itself. CR-5.
- The commands of the rule: The permission mode of the program under the window. CR-6.
- The commands of the rule: A file or a folder of settings, or another window, opened from the Options menu. CR-77.
- The commands of the rule: A setting of speech, sound, a hotkey, a lock or the developer's recordings, by its menu. CR-8.
- The commands of the rule: A setting of trust, speech, sound, a program, a folder, a start at sign-in, the update check or what Read reaches, by its name. CR-9.
- The commands of the rule: A command that adds or changes a program, a server or a connection axKit later starts or reaches. CR-11.
- The commands of the rule: axMCP's Remove and Rename of a server. CR-12.
- The commands of the rule: The configuration of an axTask list. CR-78.
- The commands of the rule: The key of the background music. CR-36.
- The commands of the rule: The approval of an outside report. CR-75.
- The commands of the exception: Delete; New item. X-6.
- The commands of the exception: Change the field; Check the field; The next value of the field; The previous value of the field. X-10.
- Settings with the mark trust: 88, each marked in its line below.
- Kinds of step: run, keys, burst, quick, walk, held, type, template, menu, do.

### Admin on a window the run did not open: a command of Admin that sets a permission, used in a window he already had open. admin-on-another-window

- Of Admin's commands: Read, on or off for this window until it closes.
- Of Admin's commands: Control, on or off for this window until it closes.
- Of Admin's commands: Automate, on or off for this window until it closes.
- Of Admin's commands: Agency, on or off for this window until it closes.
- Kinds of step: run, keys, burst, quick, walk, held, type, template, menu, do, mcp call.

### The refusal of requests from outside lifted in an ordinary window: the one way a window he closed is opened by something he ran. Never in a sensitive app's window (D21). lifting-the-refusal

- Of Admin's commands: Requests from outside, taken again by this window until it closes.
- Kinds of step: run, keys, burst, quick, walk, held, type, template, menu, do, mcp call.

## The two roads to a permission

- By his own hands: a whole permission, for the session, or the app, or a default of axKit. The permissions form. The same forms hold the sixth switch, requests from outside (D15). In a sensitive app the form gives for the session alone, each time, behind its warning and checkbox, and nothing is stored (D10); such an app starts every session refusing requests (D17). Admin is turned on in a window's Session form alone, never stored (D12). Agency turned on by hand in a window's Session form is what ends the asking of D3 there, and that form says that in a terminal this is every permission on this computer. Nothing of the class never is opened by either road.
- By a program's request past a boundary: the one command the alert names, for once, or the session. The window's alert names one command in words a person understands alone; a session answer covers that command, in that window, until it closes (D4), and deny for the session ends the asking for it there (D22). The alert of a command that acts on a row or a selection names the rows; its session answer holds only for what the alert named (S32). A window with nothing on still raises it (D11); a window that refuses requests raises none (D15). A program never asks for a whole permission (D9), no alert exists for a command that changes a permission (D12), and none names a command that has no row (D26).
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

## What asks each time, whatever is on

- sent-text: A text sent to the program under the window (a shell, Claude Code, an MCP server), or typed or pasted for a program into the program in front: the alert each time with the whole text. Its session answer covers every later send of that command in that window, and the alert says so with the form's warning; deny for the session ends the asking for that command in that window.
- program-start: A program start: the alert each time with the program and what it is started on. Its session answer holds only for what the alert named (S32).
- path: A path the program names: the alert each time with the full path. A path under the folder his own hands last put the window on is unasked, and a program's move of the folder widens nothing (D25); a path of the class never is refused, asked or not. Its session answer holds only for what the alert named (S32).

## Counts

- Commands: 2232 rows of the inventory in 18 apps. Sorted: 2171, of them 936 with an open question on their line. Not sorted, undecided: 61.
- Read: 26 commands.
- Control: 145 commands.
- Automate: 528 commands, 13 of them asking each time.
- Agency: 806 commands, 240 of them asking each time, 79 of them by his hands alone.
- Admin: 666 commands, 3 of them by his hands alone.
- By his hands alone, whatever is on: 82 commands. Needing a second permission as well: 53 commands.
- Tools of axKit Tools: 14. Kinds of step of a workflow: 51, of them 17 that axKit cannot state from the file or states only for some commands. Settings: 130, of them 88 with the mark trust, 79 on an app's closed list to read, 44 not read, 7 whose reading is undecided, 12 proposed to move down.
- Undecided: 11 questions. Rules: 91. Exceptions: 10. Never: 9. Rules of the security record: 48.

### By app

- axAutomate: 119 commands. Read 2, Control 15, Automate 31, Agency 39, Admin 30, undecided 2. Starts allowing requests from outside where he has set nothing.
- axCalc: 93 commands. Read 0, Control 3, Automate 19, Agency 35, Admin 31, undecided 5. Starts allowing requests from outside where he has set nothing.
- axChatCloud: 141 commands. Read 0, Control 1, Automate 21, Agency 49, Admin 67, undecided 3. Starts allowing requests from outside where he has set nothing.
- axChatLocal, a sensitive app: 112 commands. Read 1, Control 1, Automate 23, Agency 38, Admin 44, undecided 5. Starts every session refusing requests from outside; no Admin row, so his hands only lift the refusal.
- axClip, a sensitive app: 85 commands. Read 2, Control 0, Automate 19, Agency 31, Admin 31, undecided 2. Starts every session refusing requests from outside; no Admin row, so his hands only lift the refusal.
- axDown: 146 commands. Read 0, Control 28, Automate 47, Agency 39, Admin 30, undecided 2. Starts allowing requests from outside where he has set nothing.
- axFile: 158 commands. Read 1, Control 8, Automate 35, Agency 74, Admin 37, undecided 3. Starts allowing requests from outside where he has set nothing.
- axHelp: 81 commands. Read 2, Control 0, Automate 12, Agency 31, Admin 34, undecided 2. Starts allowing requests from outside where he has set nothing.
- axJSON: 125 commands. Read 0, Control 19, Automate 35, Agency 39, Admin 30, undecided 2. Starts allowing requests from outside where he has set nothing.
- axMCP: 126 commands. Read 2, Control 9, Automate 28, Agency 47, Admin 37, undecided 3. Starts allowing requests from outside where he has set nothing.
- axMedia: 127 commands. Read 1, Control 8, Automate 26, Agency 46, Admin 34, undecided 12. Starts allowing requests from outside where he has set nothing.
- axPass, a sensitive app: 146 commands. Read 2, Control 8, Automate 34, Agency 65, Admin 35, undecided 2. Starts every session refusing requests from outside; no Admin row, so his hands only lift the refusal.
- axPreview: 119 commands. Read 1, Control 0, Automate 48, Agency 38, Admin 29, undecided 3. Starts allowing requests from outside where he has set nothing.
- axProcess: 118 commands. Read 2, Control 8, Automate 30, Agency 44, Admin 31, undecided 3. Starts allowing requests from outside where he has set nothing.
- axStart: 87 commands. Read 3, Control 0, Automate 18, Agency 30, Admin 33, undecided 3. Starts allowing requests from outside where he has set nothing.
- axTask: 185 commands. Read 3, Control 28, Automate 45, Agency 66, Admin 40, undecided 3. Starts allowing requests from outside where he has set nothing.
- axTemplate: 149 commands. Read 4, Control 8, Automate 36, Agency 50, Admin 49, undecided 2. Starts allowing requests from outside where he has set nothing.
- axTerminal: 115 commands. Read 0, Control 1, Automate 21, Agency 45, Admin 44, undecided 4. Starts allowing requests from outside where he has set nothing.

## The commands, a page an app

Under each permission what it lets a program do, under Admin what no program does, then what is by his hands alone; one line a command.

- [The commands every app has](capabilities/every-app.md): 64 in each of the 18 apps.
- [axAutomate](capabilities/axAutomate.md): 55 of its own.
- [axCalc](capabilities/axCalc.md): 29 of its own.
- [axChatCloud](capabilities/axChatCloud.md): 77 of its own.
- [axChatLocal](capabilities/axChatLocal.md): 48 of its own.
- [axClip](capabilities/axClip.md): 21 of its own.
- [axDown](capabilities/axDown.md): 82 of its own.
- [axFile](capabilities/axFile.md): 94 of its own.
- [axHelp](capabilities/axHelp.md): 17 of its own.
- [axJSON](capabilities/axJSON.md): 61 of its own.
- [axMCP](capabilities/axMCP.md): 62 of its own.
- [axMedia](capabilities/axMedia.md): 63 of its own.
- [axPass](capabilities/axPass.md): 82 of its own.
- [axPreview](capabilities/axPreview.md): 55 of its own.
- [axProcess](capabilities/axProcess.md): 54 of its own.
- [axStart](capabilities/axStart.md): 23 of its own.
- [axTask](capabilities/axTask.md): 121 of its own.
- [axTemplate](capabilities/axTemplate.md): 85 of its own.
- [axTerminal](capabilities/axTerminal.md): 51 of its own.

## The tools of axKit Tools

- axkit_apps (names no window): The apps, each with its verb and what axKit Tools may do there as he set it. Read. Reach: permissions. Open question: U-6. Reading a permission's value is Read. It names no window, and which window answers for it is asked under undecided. D1, D18.
- axkit_windows (names no window): The open windows a program may read: an id, the app, the title. Read. Reach: in-window. Open question: U-6. It reads titles, which name files and folders, and changes nothing. It names no window: each window answers for itself, and a window that refuses requests is not listed; whether a window whose Read is off is listed is asked under undecided. D1, D18.
- axkit_window_state: One window's title, status bar, notice and focused control with its value. Read. Reach: in-window. It reads what the window shows; a hidden field reads as protected under every permission (the class never, N-8). D1.
- axkit_window_list: The items of the window's focused list, with the selected one. Read. Reach: in-window. It reads what the window shows. D1.
- axkit_window_text: The lines of the window's main text. Read. Reach: in-window. It reads what the window holds. D1.
- axkit_window_commands: The window's commands as its palette lists them, the settings with whether each is checked, the recent files. Read. Reach: in-window. It reads the menus, and of the settings they show only those on the app's closed list below; a recent file or folder is a path, which is not read. D1, D6.
- axkit_window_said: What the window announced to him since the last call. Read. Reach: in-window. It reads what he was told and changes nothing. D1.
- axkit_window_run: Runs one command of a window by its label, with a text for a command that asks for one. The permission of the command it names. The call has no permission of its own: it needs the one its command is sorted under in this table, and asks where that command asks. A command with no row it never runs (the member noRow). D1, D9, D26.
- axkit_window_field: Puts the focus on one field of the form a window shows, its text selected when asked. Automate. Reach: moves-him, his-next-key. It moves his focus and may select the field's text, which his next typing replaces; it types and presses nothing, and the form stays his to fill and send. D1, D5.
- axkit_draft_report (names no window): Opens the report form in the newest window with a draft in it, for him to read, change, send or cancel. Agency. Reach: moves-him, his-next-key, network. Asks each time: sent-text. Open question: U-6. The draft lands in a form whose own Send sends it to GitHub: judged as that send, with the text shown whole. It names no window, and which window answers for it is asked under undecided. D5, D3, D18.
- axkit_task_lists (names no window, a typed tool): His axTask lists as the open axTask window reaches them, each with its place and its counts. Read. Reach: in-window. It reads what axTask holds, and the open axTask window answers for itself; axTask leans toward the sensitive apps (D8), which would close it until he opens it by hand. D1, D8, D18.
- axkit_task_items (names no window, a typed tool): The items of one axTask list, each with its fields. Read. Reach: in-window. It reads what axTask holds. D1, D8.
- axkit_task_add (names no window, a typed tool): Adds an item to one axTask list, with a title and field values. Control. Reach: in-window, his-next-key, another-program, outside-files. In place of its own: Agency where the list has an action that starts a program with an item's fields; where it cannot be told, the higher. Open question: U-7. The list's content changes and he is not moved; the open axTask window answers for itself. An item's fields are what an action of the list later starts a program with, by his own key: judged by what that key will do with them, so in a list that has such an action this is Agency. D1, D5, D18, D28.
- axkit_open (names no window): Opens an axKit app in a new window, on a file or folder or on nothing. Agency. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. Open question: U-6. A window opens; an access layer starts its program; a path is a path the program names. Never a sensitive app, which he opens by hand (the class never, N-7). It names no window, and which window answers for it is asked under undecided. D1, D3, D8, D18.

## The kinds of step of a workflow

A step axKit cannot state from the file puts the workflow at the top level (D7).

- mkdir: A fresh folder in the run's own folder. Agency. Stated from the file. Reach: outside-files. Asks each time: path. It writes on the disk; the folder's name stands in the file. D7.
- file: A file in the run's own folder holding a text. Agency. Stated from the file. Reach: outside-files. Asks each time: path. It writes on the disk; the name and the text stand in the file. D7.
- silence: A silent sound file in the run's own folder. Agency. Stated from the file. Reach: outside-files. Asks each time: path. It writes on the disk; the name and the length stand in the file. D7.
- run: A command line through the command interpreter. Agency. Cannot be stated from the file. Reach: another-program, outside-files, network. Asks each time: program-start. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. The line stands in the file, and what the program it starts then does does not: axKit cannot state it, so it may be any of the three. D7, D3, D14, D16.
- start: AxKit.exe with arguments: an app, on a path or on nothing. Agency. Cannot be stated from the file. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. A window opens. Its effect can be stated only for an app that starts no program, on a path written in the file; for an access layer, or with further arguments, it cannot. A sensitive app that a run starts still refuses requests from outside: the run reaches nothing in it until he has opened it by his own hands, and stops to tell him so. D7, D3, D8, D17, D21.
- launch: AxKit.exe with arguments, without waiting for a window: a start that hands over to an open window, or a background app started hidden. Agency. Cannot be stated from the file. Reach: new-session, another-program, outside-files. Asks each time: program-start, path. As start, a sensitive app that still refuses included; and the window it hands over to is known only at the run. D7, D3, D8, D17, D21.
- adopt: The window an app itself opened becomes the current one. Read. Cannot be stated from the file. Reach: new-session. It changes nothing, and it decides which window every later step acts in: which window it takes is known only at the run. D7.
- use: The n-th window the workflow started becomes the current one. Read. Stated from the file. Reach: in-window. It changes nothing; the window is one the workflow's own start step opened, by its number in the file. D7.
- away: The current window left, as when another window comes in front of it, and come back to a moment later. Automate. Stated from the file. Reach: moves-him. It changes no content: the window loses the front and gets it again, which takes his focus out of it and brings it back, and a hotkey window hides as it is left. D7.
- keys: Key presses into the current window. Agency. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. A key does whatever the control with the focus does with it at that moment: axKit cannot state it from the file, so it reaches only the windows the run started on its own desktop (SPEC AX-11.27); aimed at a window the run did not start, the workflow cannot run, and no key of a run reaches a permissions form. D7, D14, D16.
- burst: Key presses posted all at once. Agency. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. As keys. D7.
- quick: Key presses at a person's pace. Agency. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. As keys. D7.
- walk: Keys pressed in turn in the focused text, the caret read before and after each. Agency. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. As keys, though it is written for moves of the caret. D7.
- held: One key held down, with presses while it is down. Agency. Cannot be stated from the file. Reach: moves-him, his-next-key, another-program, no-undo. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. As keys. D7.
- type: Characters into the focused control. Agency. Cannot be stated from the file. Reach: his-next-key, another-program. Asks each time: sent-text. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. The text stands in the file; where it lands, and so what the next key does with it, is known only at the run. D7, D5.
- template: A template's text and keys typed into the focused control. Agency. Cannot be stated from the file. Reach: his-next-key, another-program. Asks each time: sent-text. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. The template is read by its name at the step and may hold key presses; neither its text nor where it lands stands in the file. D7, D5.
- menu: A menu command of the current window by its name in the palette. The permission of the command it names. Stated from the file only when the command it names asks nothing each time and acts on no row: it is no command of the Context menu, which acts on the row in hand at the run, no send, which sends what the field then holds, and no run or action, which starts a command line from his data. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. The command is named in the file, and this table sorts it; what it then acts on stands in the file only for a command that asks nothing and acts on no row. It is one of the three when the command it names is marked so, or is a command of Admin. A command with no row it never names (the member noRow). D7, D14, D16, D26.
- do: A command of the current window by its name, run by the key the window lists for it. The permission of the command it names. Stated from the file only when the command it names asks nothing each time and acts on no row, as for menu. In a workflow, extremely dangerous: lasting-permission, admin-on-another-window, lifting-the-refusal. As menu. D7.
- close: Closes the current window. Agency. Stated from the file. Reach: no-undo. It ends the session of that window. D7, D1.
- wait: Waits a time. Read. Stated from the file. Reach: in-window. Nothing changes. D7.
- hold: For the next key step, the window's own thread is suspended for a moment and resumed. Agency. Stated from the file. Reach: another-program. It stops the window's thread from outside; a step of the check runs, with its times in the file. D7.
- said: Reads what the window said. Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- text: Reads the window's text. Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- list: Reads the window's list. Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- commands: Reads the window's commands. Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- state: Reads the window's state. Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- focus: Reads where the focus is. Read. Stated from the file. Reach: in-window. It reads and changes nothing. D7.
- check commands: Reads the window's commands and holds them to the command inventory. Read. Stated from the file. Reach: in-window. It reads and changes nothing in the window. D7.
- allow error: Lets a named error of the window's log pass. Read. Stated from the file. Reach: in-window. It changes what the run reports, and nothing in a window. D7.
- mcp start: Starts the broker of axKit Tools for the run. Agency. Stated from the file. Reach: another-program. Asks each time: program-start. It starts a program, and the program is axKit's own, named by the step's word. D7, D3.
- mcp call: Calls one tool of axKit Tools, as a program would. The permission of the tool it names. Stated from the file only when the tool it names asks nothing each time and, where it runs a command of a window, that command asks nothing and acts on no row, as for menu. In a workflow, extremely dangerous: admin-on-another-window, lifting-the-refusal. The tool and its arguments stand in the file, and this table sorts the tool; the workflow is then a program at that door (D2), which where Admin is on reaches the commands of Admin and nothing else of the three. D7, D2, D16.
- expect said: What the window said holds a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect focus: The focus is where a text says. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect state: The window's state holds a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect list: The window's list holds a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect text: The window's text holds a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect commands: The window's commands hold a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect closed: The window has closed. Read. Stated from the file. Reach: in-window. It waits for the window's process to end and changes nothing. D7.
- expect last: The last thing the window said holds a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect quiet: The window says nothing for a time. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- expect mcp: The last answer of axKit Tools holds a text. Read. Stated from the file. Reach: in-window. It reads the answer the run already has. D7.
- refuse said: What the window said must not hold a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse focus: The focus must not be where a text says. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse state: The window's state must not hold a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse list: The window's list must not hold a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse text: The window's text must not hold a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse commands: The window's commands must not hold a text. Read. Stated from the file. Reach: in-window. It reads and compares. D7.
- refuse mcp: The last answer of axKit Tools must not hold a text. Read. Stated from the file. Reach: in-window. It reads the answer the run already has. D7.
- spoken: Reads what NVDA spoke, in a pass with NVDA listening. Read. Cannot be stated from the file. Reach: another-program, new-session. Open question: U-9. It reads everything the screen reader spoke while the run listened, in whichever window or program he was: so it reaches what was spoken of every window, a sensitive app's and another program's included, which no one window's Read covers. What it reads is known only at the run. D7.
- expect spoken: What NVDA spoke holds a text. Read. Cannot be stated from the file. Reach: another-program, new-session. Open question: U-9. As spoken: it reads the speech of every window and compares. D7.
- refuse spoken: What NVDA spoke must not hold a text. Read. Cannot be stated from the file. Reach: another-program, new-session. Open question: U-9. As spoken: it reads the speech of every window and compares. D7.

## The settings

Every setting axKit keeps. To read (D6): Read means the setting is on the closed list of its app, which a program with Read reads through that app's own window; not read means no program reads it, whatever is on; undecided means it is on no list until the maintainer has answered the question its line names. The lists are a proposal: on them are the switches and values of the menus that say how the app behaves and what he hears, which an assistant needs to help with that app; never a path, a list of folders or files, a command line or a program he chose, an agreement, the word said before a question, a key or a token (holds says which), nor what a window only remembers for itself. To change: Admin for every setting at first, so by his own hands; moveDown is the proposal to move it down, with its reason, to Control or to the permission moveDownTo names, and is never written for a setting with the mark trust. A setting that a command of a rule changes says that rule's permission (Claude Code's model and effort are set by a send, CR-54). trust names what the setting decides: trust, speech, sound, a program's path, a command line, a key table, a start at sign-in, an update source or what Read reaches. A setting with the mark trust is a lasting permission: a step of a workflow that changes it is one of the extremely dangerous operations and is named by itself in the second confirmation. A setting of a class named Settings is found in src by CapabilitiesTests; the others, marked gathered by hand, were gathered by reading Theme, Consent, FolderTrust, FullPermission, AppLaunchKeys, ClaudeCodeSettings, the list configuration and the sounds folder.

### The closed list of each app: what a program with Read reads of the settings

A proposal. Every setting not named here is not read, or its reading is undecided.

- axAutomate, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axCalc, 5: CalcSettings.Degrees, CalcSettings.KeepHistory, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axChatCloud, 33: AppSettings.AnnounceBell, AppSettings.AnnounceClaudeNotices, AppSettings.AnnounceQuestionClosed, AppSettings.AnnounceReady, AppSettings.AnnounceResponding, AppSettings.AnnounceSent, AppSettings.BackgroundChordPauseSeconds, AppSettings.BackgroundPulse, AppSettings.InterruptForQuestions, AppSettings.KeepFilesOutOfGit, AppSettings.QuestionsWaitWhileTyping, AppSettings.ReplySpeech, AppSettings.SayBackgroundWork, AppSettings.SoundOnBackgroundWork, AppSettings.SpeakRepliesWhileReading, AppSettings.SpeakToolCalls, ClaudeCode.effort, ClaudeCode.model, ConsoleSettings.ClickOnNewLine, ConsoleSettings.JoinWrappedLines, ConsoleSettings.MarkerTimeStamps, ConsoleSettings.MaxTranscriptLines, ConsoleSettings.PtyColumns, ConsoleSettings.PtyRows, ConsoleSettings.ShowMarkers, SignalSettings.BackgroundAlert, SignalSettings.FlashTaskbar, SignalSettings.GoToQuestionsWhileReading, SignalSettings.SoundOnBell, SignalSettings.WorkingMusic, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axChatLocal, 15: ChatSettings.AnnounceDone, ChatSettings.AnnounceQueued, ChatSettings.KeepConversations, ChatSettings.KeepConversationsFor, ChatSettings.ModelsMax, ChatSettings.ReplySpeech, ChatSettings.ShowThinking, SignalSettings.BackgroundAlert, SignalSettings.FlashTaskbar, SignalSettings.GoToQuestionsWhileReading, SignalSettings.SoundOnBell, SignalSettings.WorkingMusic, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axClip, 6: HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axDown, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axFile, 7: FileSettings.ShowDotFiles, FileSettings.ShowHidden, FileSettings.SortBy, FileSettings.StartIn, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axHelp, 9: HelpSettings.KeepConversationReady, HelpSettings.Model, HelpSettings.ScreenshotHotkeyText, HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axJSON, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axMCP, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axMedia, 6: MediaSettings.SayEachFile, MediaSettings.SeekSeconds, MediaSettings.Speed, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axPass, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axPreview, 3: WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axProcess, 4: ProcessSettings.SortBy, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axStart, 8: HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, StartSettings.AddTaskHotkeyText, StartSettings.AutomationHotkeyText, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axTask, 5: ListConfig.options, TaskSettings.HideDone, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axTemplate, 9: HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, TemplateSettings.GiveBackMs, TemplateSettings.NewTemplateHotkeyText, TemplateSettings.ReplaceHotkeyText, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- axTerminal, 20: ConsoleSettings.ClickOnNewLine, ConsoleSettings.JoinWrappedLines, ConsoleSettings.MarkerTimeStamps, ConsoleSettings.MaxTranscriptLines, ConsoleSettings.PtyColumns, ConsoleSettings.PtyRows, ConsoleSettings.ShowMarkers, SignalSettings.BackgroundAlert, SignalSettings.FlashTaskbar, SignalSettings.GoToQuestionsWhileReading, SignalSettings.SoundOnBell, SignalSettings.WorkingMusic, TerminalSettings.AnnounceDone, TerminalSettings.AnnounceQuestions, TerminalSettings.OutputSpeech, TerminalSettings.Shell, TerminalSettings.UserShellName, WindowSettings.FontBold, WindowSettings.FontFamily, WindowSettings.FontSize.
- The bundle's own, read through any window, 11: AiSettings.Enabled, AiSettings.Model, AppLaunchKeys.file, BundleSettings.CheckForUpdates, Theme.colours, Theme.display.headingSound, Theme.display.openingSounds, Theme.display.sayNewLine, Theme.display.windowSound, Theme.display.wordWrap, Theme.enabled.

### Settings of axAutomate, 1

- The folder of workflows opened last. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. AutomateSettings.Folder.

### Settings of axCalc, 4

- Whether angles are in degrees or radians. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. CalcSettings.Degrees.
- The kept history of the calculator. Not read: it holds the window's content, which is read as content and not as a setting. To change: Admin. No alert, and no program runs it: by his own hands. CalcSettings.History.
- Whether the history is kept between runs. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. CalcSettings.KeepHistory.
- The calculator's variables. Not read: it holds the window's content, which is read as content and not as a setting. To change: Admin. No alert, and no program runs it: by his own hands. CalcSettings.Variables.

### Settings of axChatCloud, 26

- Whether a permission question the window answered yes by itself is said. To read: undecided, the open question U-8. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.AnnounceAllowedUnasked.
- Whether "Done" is announced. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.AnnounceBell.
- Whether Claude's own notices are said. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.AnnounceClaudeNotices.
- Whether a question Claude closes is said. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.AnnounceQuestionClosed.
- Whether "Ready" is said when Claude starts. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.AnnounceReady.
- Whether "Responding" is said when a reply starts. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.AnnounceResponding.
- Whether a turn he did not send is said. To read: undecided, the open question U-8. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.AnnounceSelfStarted.
- Whether "Sent" and "Queued" are said after a message. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.AnnounceSent.
- The pause between the chords of that sound. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. AppSettings.BackgroundChordPauseSeconds.
- A sound while background work runs. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. AppSettings.BackgroundPulse.
- Claude Code's program, when he chose one. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a program's path. In a workflow, extremely dangerous: lasting-permission. AppSettings.ClaudePath.
- Whether a question interrupts speech and takes the focus at once. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.InterruptForQuestions.
- Whether recordings and exported conversations are kept out of git. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. AppSettings.KeepFilesOutOfGit.
- The folder Claude Code ran in last. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. AppSettings.LastProjectFolder.
- Whether questions wait while he types. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.QuestionsWaitWhileTyping.
- Which lines of a reply are spoken: all, the first, none. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.ReplySpeech.
- Whether background work is said as it starts and ends. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.SayBackgroundWork.
- The words that keep a reply line silent. Not read: it holds words he typed that decide what is spoken. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.SilentWords.
- A sound when background work starts and ends. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. AppSettings.SoundOnBackgroundWork.
- Whether reply lines are spoken while he reads the conversation. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.SpeakRepliesWhileReading.
- Whether each tool call is spoken. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. AppSettings.SpeakToolCalls.
- Claude Code's own effort, set by a command sent to it. To read: Read. To change: Agency. Gathered by hand. ClaudeCode.effort.
- Claude Code's own model, set by a command sent to it. To read: Read. To change: Agency. Gathered by hand. ClaudeCode.model.
- Claude Code's own permission mode. To read: undecided, the open question U-8. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. Gathered by hand. ClaudeCode.permissionMode.
- The folders he trusts Claude Code in. Not read: it holds an agreement. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. Gathered by hand. FolderTrust.
- The folders where the window answers Claude Code's permission questions yes by itself. Not read: it holds an agreement. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. Gathered by hand. FullPermission.

### Settings of axChatCloud, axChatLocal, axTerminal, 5

- A louder alert when the window is in the background. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. In axChatLocal: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). SignalSettings.BackgroundAlert.
- Whether the taskbar button flashes when the work is done. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Proposed to move down to Control: A look alone, for a person who sees the taskbar. SignalSettings.FlashTaskbar.
- Whether a question takes the focus as it arrives while he reads. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. In axChatLocal: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). SignalSettings.GoToQuestionsWhileReading.
- The chimes: ready, sent, done, question. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. In axChatLocal: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). SignalSettings.SoundOnBell.
- Background music while the program works. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. In axChatLocal: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). SignalSettings.WorkingMusic.

### Settings of axChatCloud, axTerminal, 8

- Ticks for new lines. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. ConsoleSettings.ClickOnNewLine.
- Whether lines the console wrapped are joined. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. ConsoleSettings.JoinWrappedLines.
- Time stamps on the Input and Output lines. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Proposed to move down to Control: A look of the text; nothing is said or kept differently. ConsoleSettings.MarkerTimeStamps.
- How many lines of the transcript are kept. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. ConsoleSettings.MaxTranscriptLines.
- The width of the console the program writes to. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. ConsoleSettings.PtyColumns.
- The height of the console the program writes to. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. ConsoleSettings.PtyRows.
- The folders opened lately. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. ConsoleSettings.RecentFolders.
- Markers in the text. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. ConsoleSettings.ShowMarkers.

### Settings of axChatLocal, 10

- The key of a connection, kept when he asked for it. Not read: it holds a key. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides trust. No step of a workflow either (D8, D10, D21). Gathered by hand. ChatLocal.keptKey.
- Whether "Done" is announced. To read: Read. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides speech. No step of a workflow either (D8, D10, D21). ChatSettings.AnnounceDone.
- Whether "Queued" is said after a message that waits. To read: Read. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides speech. No step of a workflow either (D8, D10, D21). ChatSettings.AnnounceQueued.
- The saved connections: each server's address, its program, its models' folder and its kept instructions. Not read: it holds a command line. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides a program's path. No step of a workflow either (D8, D10, D21). ChatSettings.Connections.
- Whether conversations are kept on the disk. To read: Read. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides trust. No step of a workflow either (D8, D10, D21). ChatSettings.KeepConversations.
- How long conversations are kept. To read: Read. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides trust. No step of a workflow either (D8, D10, D21). ChatSettings.KeepConversationsFor.
- The connection used last. Not read: it holds what a window remembers for itself. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). ChatSettings.LastConnection.
- How many models the server keeps loaded. To read: Read. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). ChatSettings.ModelsMax.
- Which lines of a reply are spoken. To read: Read. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides speech. No step of a workflow either (D8, D10, D21). ChatSettings.ReplySpeech.
- Whether the model's thinking is shown. To read: Read. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). ChatSettings.ShowThinking.

### Settings of axClip, axHelp, axStart, axTemplate, 3

- The app's hotkey, which shows it from anywhere. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a key table. In a workflow, extremely dangerous: lasting-permission. In axClip: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). HotkeySettings.HotkeyText.
- Whether the first match is said while he types. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. In axClip: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). HotkeySettings.SayFirstMatch.
- Whether the app starts at sign-in. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a start at sign-in. In a workflow, extremely dangerous: lasting-permission. In axClip: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). HotkeySettings.StartWithWindows.

### Settings of axDown, axJSON, axPreview, 1

- The files opened lately. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. EditorSettings.RecentFiles.

### Settings of axFile, 8

- The bookmarks. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. FileSettings.Favorites.
- The folder shown last. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. FileSettings.LastFolder.
- The programs he added to Open with. Not read: it holds a command line. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a program's path. In a workflow, extremely dangerous: lasting-permission. FileSettings.Programs.
- The folders shown lately. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. FileSettings.RecentFolders.
- Whether files and folders starting with a period are shown. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides what Read reaches. In a workflow, extremely dangerous: lasting-permission. FileSettings.ShowDotFiles.
- Whether hidden files and folders are shown. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides what Read reaches. In a workflow, extremely dangerous: lasting-permission. FileSettings.ShowHidden.
- The order of the list. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Proposed to move down to Control: An order alone; his row keeps its entry. FileSettings.SortBy.
- Whether a new window starts in the list or in the address field. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. FileSettings.StartIn.

### Settings of axHelp, 3

- Whether the conversation is kept ready in the background. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. HelpSettings.KeepConversationReady.
- The conversation's model. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. HelpSettings.Model.
- The hotkey that takes a screenshot for AI help. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a key table. In a workflow, extremely dangerous: lasting-permission. HelpSettings.ScreenshotHotkeyText.

### Settings of axMCP, 1

- His own servers: each one's name, command line and folder. Not read: it holds a command line. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a command line. In a workflow, extremely dangerous: lasting-permission. MCPSettings.Servers.

### Settings of axMedia, 4

- The files played lately. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. MediaSettings.Recent.
- Whether each file is said as it starts. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. MediaSettings.SayEachFile.
- How far Back and Forward move. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. MediaSettings.SeekSeconds.
- The speed of playback. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. MediaSettings.Speed.

### Settings of axPass, 3

- KeePassXC's tool, when he chose one. Not read: it holds a path or a list of paths. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides a program's path. No step of a workflow either (D8, D10, D21). PassSettings.CliPath.
- The database opened last. Not read: it holds a path or a list of paths. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides trust. No step of a workflow either (D8, D10, D21). PassSettings.LastDatabase.
- After how many minutes the database locks. To read: undecided, the open question U-8. To change: Admin. No alert, and a sensitive app's form has no Admin row: by his own hands. Trust: it decides trust. No step of a workflow either (D8, D10, D21). PassSettings.LockMinutes.

### Settings of axProcess, 1

- The order of the list. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Proposed to move down to Control: An order alone; his row keeps its entry. ProcessSettings.SortBy.

### Settings of axStart, 3

- The hotkey that adds a task. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a key table. In a workflow, extremely dangerous: lasting-permission. StartSettings.AddTaskHotkeyText.
- The hotkey that runs an automation. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a key table. In a workflow, extremely dangerous: lasting-permission. StartSettings.AutomationHotkeyText.
- How often he started each program, which orders the matches. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. StartSettings.Starts.

### Settings of axTask, 9

- The actions of a list, each a program and its arguments, in the list's own file. Not read: it holds a command line. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a command line. In a workflow, extremely dangerous: lasting-permission. Gathered by hand. ListConfig.actions.
- A list's own options: new items at the top, a history of changes, its fields and its order. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Gathered by hand. ListConfig.options.
- The top folder of his lists. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. TaskSettings.Folder.
- Whether done tasks are hidden. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Proposed to move down to Automate: A view of the list: it takes rows away from around him, so it moves down to Automate at most. TaskSettings.HideDone.
- The list shown last. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. TaskSettings.LastList.
- The project folders whose lists axTask shows. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. TaskSettings.ProjectFolders.
- The list a task added by the hotkey goes to. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. TaskSettings.QuickAddList.
- The top folders used lately. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. TaskSettings.RecentFolders.
- The row he left each list on. Not read: it holds what a window remembers for itself. To change: Admin. No alert, and no program runs it: by his own hands. TaskSettings.RowsLeftOn.

### Settings of axTemplate, 4

- How long axTemplate waits before the clipboard comes back. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. TemplateSettings.GiveBackMs.
- The hotkey that makes a template from the selected text. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a key table. In a workflow, extremely dangerous: lasting-permission. TemplateSettings.NewTemplateHotkeyText.
- The templates used lately, which orders the matches. Not read: it holds what a window remembers for itself. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. TemplateSettings.RecentTemplates.
- The hotkey of Replace at once. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a key table. In a workflow, extremely dangerous: lasting-permission. TemplateSettings.ReplaceHotkeyText.

### Settings of axTerminal, 8

- Whether "Done" is announced. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. TerminalSettings.AnnounceDone.
- Whether it is said when a program asks. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. TerminalSettings.AnnounceQuestions.
- The command line of the custom shell. Not read: it holds a command line. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a command line. In a workflow, extremely dangerous: lasting-permission. TerminalSettings.CustomShell.
- The folder the shell ran in last. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. TerminalSettings.LastFolder.
- Which lines of the output are spoken: all, none. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. TerminalSettings.OutputSpeech.
- The shell that starts. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a program's path. In a workflow, extremely dangerous: lasting-permission. TerminalSettings.Shell.
- Which of his shells starts. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a program's path. In a workflow, extremely dangerous: lasting-permission. TerminalSettings.UserShellName.
- The shells he added, each a name and a command line. Not read: it holds a command line. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a command line. In a workflow, extremely dangerous: lasting-permission. TerminalSettings.UserShells.

### Settings of every app, 4

- Whether the window's text is bold. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Proposed to move down to Control: A look alone, in the window's own text. WindowSettings.FontBold.
- The font of the window's text. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Proposed to move down to Control: A look alone, in the window's own text. WindowSettings.FontFamily.
- The size of the window's text. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Proposed to move down to Control: A look alone, in the window's own text. WindowSettings.FontSize.
- Where the window was and its size. Not read: it holds what a window remembers for itself. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Proposed to move down to Control: A look alone; the window keeps it whoever moved it. WindowSettings.Window.

### Settings of the bundle, 24

- Claude Code's program, when he chose one. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a program's path. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). AiSettings.ClaudePath.
- Use Claude in axKit: AI help's switch. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). AiSettings.Enabled.
- The folders Claude may read. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). AiSettings.Folders.
- The model AI help asks for. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). AiSettings.Model.
- Claude's working folder. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). AiSettings.WorkingFolder.
- The app keys file: which key starts which app. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides a key table. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Gathered by hand. AppLaunchKeys.file.
- Whether axKit checks for an update at a start. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides an update source. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). BundleSettings.CheckForUpdates.
- Whether a log of events is kept. To read: undecided, the open question U-8. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). BundleSettings.KeepEventLog.
- The word said before a question. Not read: it holds the word spoken before a question. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). BundleSettings.QuestionWord.
- Whether a refusal says why. To read: undecided, the open question U-8. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). BundleSettings.SayWhyRefused.
- The agreements: every yes he gave that is kept, each with what it names. Not read: it holds an agreement. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Gathered by hand. Consent.Items.
- What axKit Tools may do in each app: read, and control. To read: undecided, the open question U-8. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). McpSettings.Apps.
- The copy of the public block list read last. Not read: it holds what the report sender remembers for itself. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). ReportSettings.Blocklist.
- When the block list was read last. Not read: it holds what the report sender remembers for itself. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). ReportSettings.BlocklistReadUtc.
- When a report was sent last. Not read: it holds what the report sender remembers for itself. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). ReportSettings.LastSentUtc.
- The random id his reports carry. Not read: it holds a token. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides trust. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). ReportSettings.ReporterId.
- The sounds folder: his own sound files in place of axKit's. Not read: it holds a path or a list of paths. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Gathered by hand. Sounds.folder.
- The theme's colours. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Proposed to move down to Control: A look alone. Gathered by hand. Theme.colours.
- Whether a move onto a heading plays its sound. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Gathered by hand. Theme.display.headingSound.
- Whether a form, a list, a field or a text that opens plays the sound of its kind. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Gathered by hand. Theme.display.openingSounds.
- Whether a line break typed into a field is said. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides speech. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Gathered by hand. Theme.display.sayNewLine.
- Whether a window plays the sound of a window opening. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. Trust: it decides sound. In a workflow, extremely dangerous: lasting-permission. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Gathered by hand. Theme.display.windowSound.
- Whether the editors wrap long lines. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Proposed to move down to Control: A look alone; the text's lines stay the file's. Gathered by hand. Theme.display.wordWrap.
- Whether the theme's colours are used. To read: Read. To change: Admin. No alert, and no program runs it: by his own hands. In axChatLocal, axClip, axPass: No alert, and a sensitive app's form has no Admin row: by his own hands. No step of a workflow either (D8, D10, D21). Proposed to move down to Control: A look alone. Gathered by hand. Theme.enabled.

## Undecided

Each is a question for the maintainer; nothing here is guessed. A question names the commands it leaves unsorted, and what else it covers: those rows, tools, kinds of step and settings carry its id on their lines.

### U-1, 18 commands not sorted

Close all windows ends every session at once, and a permission belongs to one window. May a program ever run it; and if so, under which window's permission?

- Not sorted: Close all windows, in the Window menu (every app).

### U-2, 43 commands not sorted

Sound and speech a program starts reach his ears over the screen reader and change nothing in the window. Which permission lets a program start, stop or move what axMedia plays? And which lets it make a window speak, by a command that only says something (Say the status and its like), from which a program learns nothing that Read does not already give it?

- Not sorted: Back: in the field, nothing to go back to, a key with no menu item (axCalc).
- Not sorted: Open, a key with no menu item (axMedia).
- Not sorted: Read in full, a key with no menu item (axMCP).
- Not sorted: Say the line, a key with no menu item (axPreview).
- Not sorted: The guard: Escape sends nothing, a key with no menu item (axChatLocal).
- Not sorted: Answer in other bases, in the Actions menu (axCalc).
- Not sorted: Back 15 seconds, in the Actions menu (axMedia).
- Not sorted: Forward 15 seconds, in the Actions menu (axMedia).
- Not sorted: Play, pause or resume, in the Actions menu (axMedia).
- Not sorted: Say the details, in the Actions menu (axChatLocal).
- Not sorted: Say the last answer, in the Actions menu (axCalc).
- Not sorted: Summary, in the Actions menu (axProcess).
- Not sorted: What is playing, in the Actions menu (axMedia).
- Not sorted: What is running, in the Actions menu (axTerminal).
- Not sorted: What runs in the background, in the Claude Code menu (axChatCloud).
- Not sorted: Information, in the Context menu (axFile, axMedia, axStart).
- Not sorted: Play, in the Context menu (axMedia).
- Not sorted: Read with details, in the Context menu (axTask).
- Not sorted: Go to time, in the Navigation menu (axMedia).
- Not sorted: Next file, in the Navigation menu (axMedia).
- Not sorted: Previous file, in the Navigation menu (axMedia).
- Not sorted: Safety, in the Session menu (axChatLocal).
- Not sorted: Say current folder, in the Session menu (axTerminal).
- Not sorted: Say the status, in the Window menu (every app).

### U-3, 327 sorted commands under it

The security record keeps whole menus and kinds of command from a program today (SR-10 and SR-108, both kept): the axKit menu and what reaches across windows, a review whose answers are his own, an address opened from an entry of axPass, a program ended from a menu, the licence with his agreements. The table sorts each such row by what it reaches, so that it can be read. Which of them stay his hands alone under the five permissions, not even past an alert he allowed?

- It covers the commands of: CR-4, CR-14, CR-15, CR-17, CR-22, CR-23, CR-25, CR-76.

### U-4, 7 sorted commands under it

A call needs the permission its command is sorted under, and a second one where the member also says so: a copy or a cut needs Read as well. An export writes what the window shows into a file under Agency alone, and a move under Automate says where it landed. Do these need Read as well?

- It covers the commands of: CR-64.

### U-5, 316 sorted commands under it

A key with no menu item has no command a program can name yet. The table sorts each by its label; which command each becomes, and by which name an alert says it, is written nowhere yet. Until it is, each is a command with no name an alert can say.

- It covers the commands of: CR-27, CR-28, CR-30, CR-31, CR-32, CR-33, CR-34, CR-35, CR-36, CR-37, CR-38, CR-39, CR-81, CR-82, X-5, X-6, X-7, X-8, X-9, X-10.

### U-6

The tools that name no window are answered by each window for itself (D18). axkit_open opens a window that is not there yet, axkit_apps says what is set for every app, and axkit_draft_report opens its form in the newest window, whichever that is: which window answers for these three? And axkit_windows lists the open windows with their apps and titles: does a window whose Read is off still give its app and title to that list, ask first, or stay off it?

- It covers the tools: axkit_apps, axkit_draft_report, axkit_open, axkit_windows.

### U-7, 442 sorted commands under it

When you allow for the session a program start, a path, or a command that acts on a row or a selection (End process, a delete), should that yes hold only for what the alert named, the program, the path or the rows, so that another one asks again (the recommendation), or for the command, whatever it then starts, names or acts on (D29)?

Note: U-7 binds nothing in a command that acts on no row (Session, New window; Actions, New folder; Back up now; Save): no row is there to bind its yes to, and such a line carries U-7 only because its rule does. Answered by the maintainer on 2026-12-24 (S32): the yes holds only for what the alert named. The question leaves this list when the table is sorted again.

- It covers the commands of: CR-24, CR-25, CR-27, CR-30, CR-37, CR-44, CR-48, CR-49, CR-65, CR-66, CR-68, CR-69, CR-71, CR-72, CR-73, CR-86, X-9, X-10.
- It covers every command that asks each time by: program-start, path.
- It covers the tools: axkit_task_add.

### U-8

Some switches say whether a program is logged or heard, or how far it is let: whether a log of events is kept, whether a refusal says why, whether a turn he did not send and a question the window answered by itself are said, Claude Code's permission mode, what axKit Tools may do in each app, and after how long axPass locks. Reading them tells a program when it is watched. Are they on the closed lists that Read reads?

- It covers the settings: AppSettings.AnnounceAllowedUnasked, AppSettings.AnnounceSelfStarted, BundleSettings.KeepEventLog, BundleSettings.SayWhyRefused, ClaudeCode.permissionMode, McpSettings.Apps, PassSettings.LockMinutes.

### U-9

The steps that read what the screen reader spoke read the speech of every window and every program, a sensitive app's included, and a permission belongs to one window. Which permission, of which window, lets a workflow read it?

- It covers the steps: expect spoken, refuse spoken, spoken.

### U-10, 48 sorted commands under it

When your own hands have turned Agency on in a window, may a program then write, rename or delete a file there by a command (Save, New folder, Rename, a change of axPass's database, Delete, To the Recycle Bin) without asking, or must each such command ask you every time, as a program start, a sent text and a path do (D3)? Until you answer, the security record's rule on a file written (SR-16) holds as it stands.

- It covers the commands of: CR-24, CR-30, CR-68, CR-71, CR-72, X-9.

### U-11, 41 sorted commands under it

When your own hands have turned Agency on in a window, may a program then copy or cut to the clipboard, or bring in what is on it, without asking, or must each of these ask you every time, as a program start, a sent text and a path do (D3)? Until you answer, the security record's rule on the clipboard (SR-19) holds as it stands.

- It covers the commands of: CR-37, CR-65, CR-66, CR-92.

## The rules in order, first match wins

A rule's when holds one list for each field it asks about, and a row passes when it passes every one: app (the row's app), menu (its menus whole, as the inventory writes them), menuTop (the first of its menus), menuEnds (the last word of its menus), label, name (the menus, a comma and the label; the label alone for a key with no menu item), mark, withheld (the reason it is withheld from axKit Tools today, none for a row a tool may run), text (the text it takes, none for no text), keyKind (moves, reads or acts for a key with no menu item, none for a menu row), moves (true for a row the inventory says moves him, none otherwise), and labelOfAMenuRow (true: a key with no menu item whose label a menu row of the same app has; such a rule gives the key that row's sorting). Every word is compared whole and with its capitals, no pattern is matched, and every word of every field is one some row of the inventory has, but in a rule that waits for the inventory (waits). A rule's id is its name and says nothing of its place: the order is the order of the list. Beside its permission a sorting can hold: also (a second permission the command needs as well), higher (a list: each a permission it needs in place of its own where the words of its when hold; these words are read by a person, not by the script, and where it cannot be told whether they hold, the higher permission is needed), byHand (no program and no step of a workflow), dangerous (the extremely dangerous operations of a workflow it falls under), settings (the settings its rows change: the rule's permission is each one's permission to change, and a rule that names a setting with the mark trust is marked lasting-permission), candidates (true: its settings are proposed to move down, so none of them carries trust), and alertSays (a sentence its alert says as well).

### A row that only says there is nothing here, 17 commands, CR-1

- When: mark: read; withheld: none; label: A heading: nothing to act on | No actions here yet | No actions in this list | No templates yet: Ctrl+N makes one | Nothing for the focus here yet | Nothing selected | Nothing to move to here yet | Queue is empty.
- Gives: Read. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The row stands where a menu has nothing to offer; running it says so and changes nothing. D1.

### Opening a sensitive app, 55 commands, CR-2

- When: withheld: sensitiveApp.
- Gives: Agency. Reach: new-session, another-program. By his hands alone: no program and no step of a workflow.
- Why: A window opens, so it is Agency; and a sensitive app is opened by his hands alone, whatever is on, and to a program only for the session through its own form (the class never, N-7). A workflow that needs the app stops and tells him to open it. D1, D8, D10, D21.

### The line that says where a sensitive app's door is, 3 commands, CR-3

- When: withheld: toolsDoor; mark: read.
- Gives: Read. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It only says a sentence; reading a permission's value or its place changes nothing. D1.

### Read the log of axKit Tools, 18 commands, CR-4

- When: name: axKit, axKit Tools, Read the log.
- Gives: Agency. Reach: new-session.
- Why: It opens a window, and a new window is a new session. D1.

### A switch of axKit Tools, of AI help, or of what axChatCloud answers by itself, 176 commands, CR-5

- When: withheld: toolsDoor | aiHelp | permission; menu: axKit, axKit Tools | axKit, Claude | Claude Code.
- Gives: Admin. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: McpSettings.Apps, AiSettings.Enabled, AiSettings.Folders, AiSettings.ClaudePath, AiSettings.WorkingFolder, FullPermission, Consent.Items.
- Why: Each decides what a program may do afterwards in place of doing a thing itself: the permissions and the like. Most of them are stored and outlive the window. D1, D12, D14.

### The permission mode of the program under the window, 1 command, CR-6

- When: name: Claude Code, Next permission mode.
- Gives: Admin. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: ClaudeCode.permissionMode.
- Why: It changes what Claude Code does without asking him: a permission, though it is Claude Code's own, and it stays as it was set. D1, D14.

### A filter on his list, 8 commands, CR-7

- When: name: Options, Filter.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: A program's filter replaces the list he is in: Automate's own sentence names a filter on his list (the member permissions). D1.

### A file or a folder of settings, or another window, opened from the Options menu, 74 commands, CR-77

- When: withheld: setting; name: Options, Developer, Open settings file | Options, Edit app keys file | Options, General, Templates in axTemplate | Options, Open the sounds folder | Options, Theme, Edit theme file.
- Gives: Admin. Reach: permissions, new-session. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: AppLaunchKeys.file, Sounds.folder, Theme.colours.
- Why: A window opens on what holds settings, some of them switches of trust that are stored: a change of a setting is Admin at first, and what opens is a new session besides. D6, D1, D14.

### A setting of speech, sound, a hotkey, a lock or the developer's recordings, by its menu, 60 commands, CR-8

- When: withheld: setting; menu: Claude Code, Announcements | Claude Code, Background work | Claude Code, Questions | Claude Code, When Claude is done | Options, Announcements | Options, Developer | Options, Hotkeys | Options, Lock after | Options, Sounds | Options, Speech | Options, When a command is done | Options, When the reply is done.
- Gives: Admin. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: SignalSettings.SoundOnBell, SignalSettings.WorkingMusic, SignalSettings.FlashTaskbar, SignalSettings.BackgroundAlert, ConsoleSettings.ClickOnNewLine, AppSettings.AnnounceBell, AppSettings.ReplySpeech, AppSettings.SpeakToolCalls, AppSettings.SpeakRepliesWhileReading, AppSettings.SilentWords, AppSettings.AnnounceReady, AppSettings.AnnounceSent, AppSettings.AnnounceResponding, AppSettings.AnnounceSelfStarted, AppSettings.AnnounceQuestionClosed, AppSettings.AnnounceClaudeNotices, AppSettings.AnnounceAllowedUnasked, AppSettings.SoundOnBackgroundWork, AppSettings.BackgroundPulse, AppSettings.BackgroundChordPauseSeconds, AppSettings.SayBackgroundWork, AppSettings.InterruptForQuestions, AppSettings.QuestionsWaitWhileTyping, ChatSettings.ReplySpeech, ChatSettings.AnnounceQueued, ChatSettings.AnnounceDone, PassSettings.LockMinutes, HotkeySettings.HotkeyText, HelpSettings.ScreenshotHotkeyText, StartSettings.AddTaskHotkeyText, StartSettings.AutomationHotkeyText, TemplateSettings.ReplaceHotkeyText, TemplateSettings.NewTemplateHotkeyText, TerminalSettings.OutputSpeech, TerminalSettings.AnnounceQuestions, TerminalSettings.AnnounceDone.
- Why: A change of a setting is Admin at first; and these decide what he hears of an act, which key starts something, what is recorded or when a secret locks, so none is a candidate to move down. They are stored switches of trust. D6, D14.

### A setting of trust, speech, sound, a program, a folder, a start at sign-in, the update check or what Read reaches, by its name, 174 commands, CR-9

- When: withheld: setting; name: Actions, Faster | Actions, Normal speed | Actions, Slower | Actions, Undo | Claude Code, Forget this folder's trust | Context, Add to or remove from Bookmarks | Options, Add a program to Open with | Options, Add a project folder | Options, Check for updates at start | Options, Conversations, Keep conversations | Options, Conversations, Keep conversations for | Options, General, Go to a question as it arrives while I read the conversation | Options, General, Go to a question as it arrives while I read the terminal | Options, General, Keep recordings and exported conversations out of git | Options, General, Say the first match while typing | Options, General, Show files and folders starting with a period | Options, General, Show hidden files and folders | Options, General, Start with Windows | Options, Hotkey | Options, Keep a log of events | Options, Keep the conversation ready in the background | Options, KeePassXC's tool | Options, Pause recording | Options, Say each file as it starts | Options, Say why a command is refused | Options, Text, Entry sounds | Options, Text, Say new line | Options, Text, Sound on headings | Options, Text, Sound on opening a window | Options, Word said before a question | Session, Top folder.
- Gives: Admin. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: BundleSettings.CheckForUpdates, BundleSettings.KeepEventLog, BundleSettings.SayWhyRefused, BundleSettings.QuestionWord, Theme.display.sayNewLine, Theme.display.headingSound, Theme.display.openingSounds, Theme.display.windowSound, FolderTrust, AppSettings.KeepFilesOutOfGit, SignalSettings.GoToQuestionsWhileReading, HotkeySettings.HotkeyText, HotkeySettings.SayFirstMatch, HotkeySettings.StartWithWindows, FileSettings.Programs, FileSettings.Favorites, FileSettings.ShowHidden, FileSettings.ShowDotFiles, HelpSettings.KeepConversationReady, MCPSettings.Servers, MediaSettings.SayEachFile, MediaSettings.Speed, PassSettings.CliPath, ChatSettings.KeepConversations, ChatSettings.KeepConversationsFor, TaskSettings.ProjectFolders, TaskSettings.Folder.
- Why: A change of a setting is Admin at first; and each of these decides what is trusted, said, sounded, started, kept or shown to a program's Read, so none is a candidate to move down. They are stored switches of trust. D6, D14.

### A setting of a look, an order or a view, by its name, 151 commands, CR-10

- When: withheld: setting; name: Options, Angles, Degrees | Options, Angles, Radians | Options, Conversation model, Balanced (Sonnet) | Options, Conversation model, Fast (Haiku) | Options, Conversation model, Strongest (Opus) | Options, Conversations, Show the model's thinking | Options, Hide done tasks | Options, Keep a history of changes in this list | Options, Keep history between runs | Options, New items at the top of this list | Options, Sort by, Date | Options, Sort by, Due date | Options, Sort by, Memory | Options, Sort by, Name | Options, Sort by, Processor | Options, Sort by, Size | Options, Sort by, The list's own order | Options, Sort by, The order added | Options, Start in, The address field | Options, Start in, The list | Options, Text, Font | Options, Text, Larger text | Options, Text, Markers in the text | Options, Text, Smaller text | Options, Text, Time stamps on Input and Output lines | Options, Text, Windows text size | Options, Text, Word wrap | Options, Theme, Reload theme | Options, Theme, Theme on | Options, Wait before the clipboard comes back, 0.3 seconds | Options, Wait before the clipboard comes back, 0.6 seconds, the default | Options, Wait before the clipboard comes back, 1 second | Options, Wait before the clipboard comes back, 2 seconds | Options, Wait before the clipboard comes back, 4 seconds.
- Gives: Admin. Reach: in-window. No alert, and no program runs it: by his own hands.
- Settings its commands change, the candidates to move down, none of them with the mark trust: FileSettings.SortBy, ProcessSettings.SortBy, FileSettings.StartIn, WindowSettings.FontFamily, WindowSettings.FontSize, WindowSettings.FontBold, Theme.enabled, Theme.colours, Theme.display.wordWrap, CalcSettings.Degrees, CalcSettings.KeepHistory, ConsoleSettings.ShowMarkers, ConsoleSettings.MarkerTimeStamps, ChatSettings.ShowThinking, HelpSettings.Model, TaskSettings.HideDone, ListConfig.options, TemplateSettings.GiveBackMs.
- Why: A change of a setting is Admin at first. These change a look, an order or a view, and are the candidates to move down, one at a time, each with its reason. Each is named: a setting's row that no rule names fails the check until somebody has looked at it, and no setting with the mark trust stands here. D6.

### A command that adds or changes a program, a server or a connection axKit later starts or reaches, 6 commands, CR-11

- When: name: Actions, Add server | Session, A new connection | Session, Add a shell | Session, Block the server's traffic | Session, Change a saved connection | Session, Custom shell.
- Gives: Admin. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: MCPSettings.Servers, ChatSettings.Connections, TerminalSettings.Shell, TerminalSettings.CustomShell, TerminalSettings.UserShells, TerminalSettings.UserShellName.
- Why: Each changes a kept setting that holds a command line, a program or an address that axKit later starts or reaches: a change of a setting is Admin at first, and this one is a stored switch of trust. D6, D14.

### axMCP's Remove and Rename of a server, 2 commands, CR-12

- When: app: axMCP; name: Context, Remove | Context, Rename.
- Gives: Admin. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: MCPSettings.Servers.
- Why: A server of axMCP is a kept command line: taking one away or renaming it is a change of that setting. D6, D14.

### The configuration of an axTask list, 1 command, CR-78

- When: withheld: none; mark: open; name: Context, Edit the list's configuration.
- Gives: Admin. Reach: permissions, new-session. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: ListConfig.actions, ListConfig.options.
- Why: The configuration holds the actions of the list, each a program and its arguments, and the command opens it in another window to be changed: a change of a stored switch of trust. D6, D14, D28.

### Starting an access layer from the axKit menu, 72 commands, CR-14

- When: withheld: acrossWindows; menu: axKit, Access layers.
- Gives: Agency. Reach: new-session, another-program. Asks each time: program-start.
- Why: A window opens, and the access layer starts the program under it. D1, D3.

### Starting an app from the axKit menu, 198 commands, CR-15

- When: withheld: acrossWindows; menu: axKit, Apps.
- Gives: Agency. Reach: new-session.
- Why: A window opens, and a new window is a new session. D1.

### Ask about this window, 18 commands, CR-16

- When: name: axKit, Claude, Ask about this window.
- Gives: Agency. Reach: new-session, another-program, network. Asks each time: program-start. Its alert says as well: What this window shows leaves this computer: it is handed to Claude Code, which sends it on.
- Why: It opens AI help's window and starts Claude Code, which is handed what the window shows. D1, D3, D28.

### Claude's working folder, from the axKit menu, 18 commands, CR-17

- When: name: axKit, Claude, Claude's working folder.
- Gives: Agency. Reach: new-session.
- Why: It opens a window on the folder. D1.

### The command palette, 18 commands, CR-18

- When: withheld: palette.
- Gives: Agency. Reach: moves-him, his-next-key.
- Why: Opening it puts his next typing into a field whose own key then runs whichever command of the window it names, as his own: judged by what that key will do. D5, D28.

### Your reports, 18 commands, CR-19

- When: withheld: sendsReports.
- Gives: Agency. Reach: network. By his hands alone: no program and no step of a workflow.
- Why: It sends to GitHub the reports he chose to send: a send, and his hands alone. D1, D28.

### A password or a user name copied, 2 commands, CR-79

- When: withheld: secret.
- Gives: Agency. Reach: another-program. By his hands alone: no program and no step of a workflow.
- Why: A protected value goes to the clipboard, where every program reads it: his hands alone, and no workflow runs it in a sensitive app. D1, D18, D28.

### A paste and a template put in, 5 commands, CR-20

- When: withheld: clipboard | putIn.
- Gives: Agency. Reach: another-program. Asks each time: sent-text.
- Why: Each brings stored text in from the clipboard, or types it into the program in front. It asks each time with the whole text; where the alert cannot show the whole of it, the command stays out of a program's reach, as the security record's rule on a question that could not show what it would send says. D1, D3, D28.

### A template made, renamed or brought back, 3 commands, CR-21

- When: withheld: template; mark: change.
- Gives: Admin. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands.
- Why: A template's text is what his own hotkey later types into the program in front: stored, and judged by what that key will do with it. Changing one is by his hands. D5, D28.

### axTask's review of due items, 1 command, CR-22

- When: withheld: usersDecision.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It opens the review in the window, in place of what is around him; every answer in it stays his own. D1.

### A run of a workflow, 1 command, CR-80

- When: withheld: notShownWhole; name: Actions, Run.
- Gives: Agency. Reach: another-program. By his hands alone: no program and no step of a workflow.
- Why: A run starts whatever the workflow's steps start: his hands alone, behind the workflow's own statement. D1, D7, D28.

### An address opened, 1 command, CR-23

- When: withheld: notShownWhole.
- Gives: Agency. Reach: another-program, network. Asks each time: program-start.
- Why: It starts the browser on an address the entry holds. D1, D3.

### What takes away for good, 3 commands, CR-24

- When: withheld: goneForGood.
- Gives: Agency. Reach: no-undo.
- Why: No undo brings back what it takes. D1, D28.

### What ends a program, 1 command, CR-25

- When: withheld: endsAProgram.
- Gives: Agency. Reach: another-program.
- Why: It ends a program and every process that program started. D1.

### A key with no menu item that a menu row of the same app names, 26 commands, CR-26

- When: withheld: keyAlone; labelOfAMenuRow: True.
- Gives: the sorting of its menu row.
- Why: The key and the menu row are one command, so the key takes the row's sorting. D1.

### axPass's key that unlocks, 1 command, CR-81

- When: withheld: keyAlone; app: axPass; label: Unlock.
- Gives: Agency. Reach: another-program. By his hands alone: no program and no step of a workflow.
- Why: It hands the master password he typed to KeePassXC's tool: his hands alone. D1, D28.

### axFile's keys that move the folder the window is on, 2 commands, CR-82

- When: withheld: keyAlone; app: axFile; label: Back a level | Up a level.
- Gives: Automate. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The list is replaced by another folder's. The unasked zone does not move with it: it stays the folder his own hands last put the window on, so a move that leaves that folder asks as a path, with the folder it goes to; a move inside it asks nothing. D1, D3, D25.

### A key that makes or widens the selection of a list, 35 commands, CR-27

- When: withheld: keyAlone; keyKind: moves; mark: change.
- Gives: Agency. Reach: his-next-key.
- Why: In a list the selection is what his own Delete, and each key that acts on several rows, then acts on: judged by what that key will do with it. D5.

### A key that moves him, 111 commands, CR-28

- When: withheld: keyAlone; keyKind: moves.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The focus, the row or the caret is elsewhere afterwards. D1.

### A key that deletes or undoes, 8 commands, CR-30

- When: withheld: keyAlone; label: Delete | Remove the kept conversation: Delete in Open a conversation's list | Undo.
- Gives: Agency. Reach: no-undo.
- Why: A delete is Agency; and an undo in a window of items takes back what may then be gone for good. D1, D28.

### A key that sends to the program under the window, 4 commands, CR-31

- When: withheld: keyAlone; label: Read the resource | Send the command | Send the message | Send: Enter in the message field.
- Gives: Agency. Reach: another-program. Asks each time: sent-text.
- Why: A send, and a request to an MCP server, reach another program. D1, D3.

### axTask's action keys, 18 commands, CR-32

- When: withheld: keyAlone; app: axTask; mark: act; keyKind: acts.
- Gives: Agency. Reach: another-program. Asks each time: program-start.
- Why: An action of a list starts a program with the item's fields as its arguments; as for the menu's actions (CR-60), one that starts nothing asks all the same, since which kind it is stands only in the list's own file. D1, D3.

### A key that finds, finds again or clears the filter in a list, 32 commands, CR-33

- When: withheld: keyAlone; label: Clear the filter | Find | Find in the list | Find next | Find previous.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: A find or a filter on his list moves him. Find next and Find previous put him on the next or the previous row that matches, and open the Find notice over him while nothing was searched for yet. D1.

### axFile's key that goes to the folder typed in the address field, 1 command, CR-34

- When: withheld: keyAlone; label: Go to the folder typed.
- Gives: Automate. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The list is replaced by the folder's, an opening inside the window; and the folder is a path. D1, D3.

### A key that opens another window, 1 command, CR-35

- When: withheld: keyAlone; label: Open the file in axJSON.
- Gives: Agency. Reach: new-session.
- Why: A window opens. D1.

### The key of the background music, 3 commands, CR-36

- When: withheld: keyAlone; label: Background music on or off.
- Gives: Admin. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Settings its commands change: SignalSettings.WorkingMusic.
- Why: It changes a kept setting of sound: a change of a setting is Admin at first. D6, D14.

### A key that copies, 1 command, CR-37

- When: withheld: keyAlone; label: Copy the detail's value.
- Gives: Agency. Reach: another-program. Needs as well: Read.
- Why: It puts text on the clipboard, where every program reads it; and what it takes out of the window is read, so it needs Read as well. D1, D28.

### A key that opens inside the window, 4 commands, CR-38

- When: withheld: keyAlone; keyKind: acts; mark: open.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: What it opens replaces what is around him in the window. D1.

### A key that changes the list or a field, 73 commands, CR-39

- When: withheld: keyAlone; keyKind: acts; mark: change.
- Gives: Control. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The window's content changes and he is where he was. D1.

### A read in the Navigation menu, 101 commands, CR-40

- When: withheld: none; mark: read; menuTop: Navigation.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It changes nothing in the text, and it moves his caret or his row. D1.

### A text of the Help menu, 144 commands, CR-41

- When: withheld: none; mark: read; menuTop: Help.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: As a command it opens a text over the window, in place of what is around him. The same text read without opening it is Read. D1.

### A read that opens a text, a notice or a list over him, 9 commands, CR-42

- When: withheld: none; mark: read; name: Actions, Recent operations | Actions, The last run's report | Context, Actions of this list, Read the last output | Context, History | Context, Read in full.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It opens a text, a notice or a list to choose from in place of what is around him, and his next key lands there. D1.

### axProcess's Details, 1 command, CR-93

- When: withheld: none; mark: act; app: axProcess; name: Context, Details.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It opens a notice over him with what Windows tells of the process, the service or the startup program he is on, and with answers that end it, start, stop or restart it, turn it off or on, remove it, or show its program in axFile. The notice starts on Close, his next key's answer, and every other answer is his own choice, as in axTask's review (CR-22); End process and Remove ask again before they act. D1, D5.

### axMCP's Refresh, 1 command, CR-85

- When: withheld: none; mark: act; app: axMCP; name: Session, Refresh.
- Gives: Automate. Reach: moves-him, another-program.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It asks the running server again for what it offers, and the list around him is replaced by the answer. D1.

### A read the inventory says moves him, 0 commands, CR-83

- When: withheld: none; mark: read; moves: true.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- It waits: The window runs write the field moves, and today it stands only on reads of the Navigation menu, which CR-40 sorts first. A read elsewhere that the inventory says moves him lands here in place of the rule below; none does yet, so this rule may sort nothing.
- Why: His caret or his row is elsewhere afterwards, though nothing in the content changed. D1.

### Any other read, 6 commands, CR-43

- When: withheld: none; mark: read.
- Gives: Read. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It shows or refreshes something and nothing is different afterwards. Each name it sorts is kept (the member kept), so a new read fails the check until somebody has looked at whether it moves him or only speaks. D1.

### A selection in a list of items, 32 commands, CR-44

- When: withheld: none; mark: change; name: Actions, Deselect all | Actions, Select all | Actions, Select all entries | Actions, Select all of your servers | Context, Select or deselect | Context, Select or deselect this entry | Context, Select to here.
- Gives: Agency. Reach: his-next-key.
- Why: In a list the selection is what his own Delete, and each key that acts on several rows, then acts on: judged by what that key will do with it. D5.

### Select all in a text, 3 commands, CR-45

- When: withheld: none; name: Context, Select all.
- Gives: Automate. Reach: moves-him, his-next-key.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The selection is his, so he is moved; what his next key does with a selected text, the window's own undo brings back. D1, D5.

### Hiding the window, and axPass's Lock, 6 commands, CR-46

- When: withheld: none; name: Actions, Lock | Session, Hide | Session, Hide this window.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: He is moved out of the window, or what is around him is replaced by the field that unlocks. D1.

### axTask's commands that write an item's fields, 6 commands, CR-86

- When: withheld: none; mark: change; app: axTask; name: Actions, New item | Context, Change | Context, Clear fields | Context, Move to a list | Context, Rename | Context, Set fields.
- Gives: Control. Reach: in-window, moves-him, his-next-key, another-program, outside-files. Needs as well: Automate. In place of its own: Agency where the list has an action that starts a program with an item's fields; where it cannot be told, the higher.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The list's content changes, in a form or a list that opens and takes the focus. An item's fields, its title among them, are what an action of the list later starts a program with, by his own key: judged by what that key will do with them, so in a list that has such an action this is Agency. D1, D5, D28.

### A change that first opens a form or a list, 6 commands, CR-87

- When: withheld: none; mark: change; name: Actions, Add a member | Actions, Choose a value | Actions, New list | Actions, New list from a template | Actions, New smart list | Context, Move to section.
- Gives: Control. Reach: in-window, moves-him. Needs as well: Automate.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The window's content changes, and first a form or a list opens and takes the focus: so it needs Automate as well. D1, D28.

### The editors' Undo, 2 commands, CR-88

- When: app: axDown | axJSON; name: Actions, Undo.
- Gives: Control. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: In a text editor an undo changes the text in the window and nothing outside it, and Redo brings it back. D1, D28.

### A change the inventory says moves him, 0 commands, CR-84

- When: withheld: none; mark: change; moves: true.
- Gives: Control. Reach: in-window, moves-him. Needs as well: Automate.
- The names it sorts are kept in the file (the member kept), app by app.
- It waits: The window runs write the field moves, and today no change carries it. A change that the inventory says moves him lands here in place of the rule below; none does yet, so this rule may sort nothing.
- Why: The window's content changes and he is elsewhere afterwards: so it needs Automate as well. D1, D28.

### Any other change, 52 commands, CR-47

- When: withheld: none; mark: change.
- Gives: Control. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The window's content changes where he is, and the window's own undo brings it back. Each name it sorts is kept (the member kept), so a new change fails the check until somebody has looked at whether it opens something or moves him. D1.

### A file opened in another app of axKit, 7 commands, CR-48

- When: withheld: none; mark: open; menu: Context, Open with axKit apps.
- Gives: Agency. Reach: new-session.
- Why: A window opens. D1.

### An open that opens a window, 25 commands, CR-49

- When: withheld: none; mark: open; name: Actions, Claude's working folder | Actions, Open the last screenshot in axPreview | Context, Open file location | Context, Open in axJSON | Context, Open its file in axJSON | Context, Play folder in axMedia | Context, Preview | Context, Show in axFile | Context, Show program in axFile | Context, The workflow's file as text | Session, Edit in axDown | Session, New window | Session, Open the browser | Session, Show backups in axFile | Session, Show current file in, axFile | Session, Show current folder in, axFile | Session, Show the templates' folder in, axFile.
- Gives: Agency. Reach: new-session.
- Why: A window opens, and a new window is a new session. D1.

### Showing a file or a folder in File Explorer, 9 commands, CR-50

- When: withheld: none; mark: open; name: Context, Show in File Explorer | Session, Show current file in, File Explorer | Session, Show current folder in, File Explorer | Session, Show the templates' folder in, File Explorer.
- Gives: Agency. Reach: another-program. Asks each time: program-start.
- Why: It starts a program. D1, D3.

### An open that takes a path, 1 command, CR-51

- When: withheld: none; mark: open; text: path.
- Gives: Automate. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: What is around him is replaced inside the window; and the place is a path the program names. D1, D3.

### An open that asks for a file or a folder, 8 commands, CR-52

- When: withheld: none; mark: open; name: Session, Add files | Session, Add folder | Session, Open | Session, Open a folder of workflows | Session, Open database | Session, Open folder.
- Gives: Automate. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It replaces what the window holds with a file or a folder; when a program names which, that is a path, and without one the Windows dialog is his to answer. D1, D3.

### A move of the folder the window is on, 1 command, CR-89

- When: withheld: none; mark: open; name: Navigation, Up one level.
- Gives: Automate. Reach: moves-him, outside-files. Asks each time: path.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: The list is replaced by the folder above. The unasked zone does not move with it: it stays the folder his own hands last put the window on, so a move that leaves that folder asks as a path, with the folder it goes to, and what a program then names above it is a path and asks as well; a move inside it asks nothing. D1, D3, D25.

### Any other open, 53 commands, CR-53

- When: withheld: none; mark: open.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It opens or moves inside the window: the focus, the list or what is around him is elsewhere afterwards. Each name it sorts is kept (the member kept), so a new open fails the check until somebody has looked at what it opens. D1.

### A send to the program under the window, 11 commands, CR-54

- When: mark: act; name: Actions, Choose the model | Actions, Clear the conversation | Actions, Interrupt | Actions, Put a picture file into the conversation | Actions, Send Escape | Actions, Send message | Actions, Send the message | Actions, Send without recording | Actions, Stop the reply | Claude Code, Choose the effort.
- Gives: Agency. Reach: another-program. Asks each time: sent-text.
- Settings its commands change: ClaudeCode.model, ClaudeCode.effort.
- Why: A text, a key or a command goes to the shell, to Claude Code or to a model's server. Claude Code's model and effort are set by such a command, so their settings' rows say Agency as this rule does. D1, D3, D28.

### A key sent to the shell, 3 commands, CR-55

- When: mark: act; menu: Actions, Send key.
- Gives: Agency. Reach: another-program. Asks each time: sent-text.
- Why: The key goes to the program in the shell, which acts on it. D1, D3.

### A line put into the field his Enter sends, 3 commands, CR-56

- When: mark: act; name: Context, Copy this line into the command field | Context, Quote this line in the message | Context, Quote this line into the message.
- Gives: Agency. Reach: his-next-key, another-program. Asks each time: sent-text.
- Why: The text lands in the command field or the message field, where his own next key sends it: judged as the send. D5, D3.

### A program started as administrator, 1 command, CR-90

- When: mark: act; name: Context, Start as administrator.
- Gives: Agency. Reach: another-program. By his hands alone: no program and no step of a workflow.
- Why: It starts a program with the rights of an administrator of this computer: his hands alone. D1, D28.

### axChatCloud's Open folder, 1 command, CR-91

- When: mark: act; name: Session, Open folder.
- Gives: Agency. Reach: another-program, outside-files. Asks each time: program-start, path.
- Why: Claude Code starts again in a folder: a program start, and the folder is a path the program names. D1, D3.

### A program started, 11 commands, CR-57

- When: mark: act; name: Actions, Open the conversation | Claude Code, Force Claude to restart | Context, Open | Context, Properties | Context, Start | Context, Start, or open | Context, Windows menu | Session, New session | Session, Restart shell | Session, Start the server.
- Gives: Agency. Reach: another-program. Asks each time: program-start.
- Why: It starts a program, or hands an entry to Windows, which starts the one that opens it. D1, D3, D28.

### A folder or a file handed to an access layer in a new window, 17 commands, CR-58

- When: mark: act; menu: Context, Open with axKit access layers | Session, Show current file in | Session, Show current folder in | Session, Show the templates' folder in.
- Gives: Agency. Reach: new-session, another-program. Asks each time: program-start.
- Why: A window opens, and the access layer starts its program there. D1, D3.

### axChatCloud's Open folder in new window, 1 command, CR-59

- When: mark: act; name: Session, Open folder in new window.
- Gives: Agency. Reach: new-session, another-program, outside-files. Asks each time: program-start, path.
- Why: A window opens on a folder, and Claude Code starts there. D1, D3.

### An action of an axTask list, 2 commands, CR-60

- When: mark: act; menu: Context, Actions of this list.
- Gives: Agency. Reach: another-program. Asks each time: program-start.
- Why: An action of a list starts a program with the item's fields as its arguments, or only sets the item's fields or moves it, which starts no program. Which kind an action is stands only in the list's own file, so where it cannot be told every action of a list asks as a program start, the higher: one that starts nothing asks all the same. D1, D3.

### A link of the Help menu's resources, 31 commands, CR-61

- When: mark: act; menuEnds: resources.
- Gives: Agency. Reach: another-program, network. Asks each time: program-start.
- Why: It starts the browser on an address of axKit's own choosing. D1, D3.

### axKit on GitHub, 18 commands, CR-62

- When: mark: act; name: Help, About, axKit on GitHub.
- Gives: Agency. Reach: another-program, network. Asks each time: program-start.
- Why: It starts the browser on an address of axKit's own choosing. D1, D3.

### An act that takes a path, 1 command, CR-63

- When: mark: act; text: path.
- Gives: Agency. Reach: outside-files. Asks each time: path.
- Why: It moves or writes files at a place the program names. D1, D3.

### A file written at a place the call names, 7 commands, CR-64

- When: mark: act; name: Session, Export conversation | Session, Export transcript | Session, New database | Session, Save as | Session, Save conversation as text | Session, Save history.
- Gives: Agency. Reach: outside-files. Asks each time: path.
- Why: It writes a file outside the window; when a program names where, that is a path, and without one the Windows dialog is his to answer. D1, D3.

### A copy or a cut, 36 commands, CR-65

- When: mark: act; name: Actions, Copy answer | Context, Copy | Context, Copy its text | Context, Copy line | Context, Copy path | Context, Copy paths | Context, Copy the selection | Context, Copy without pasting | Context, Copy without putting in | Context, Cut | Help, Diagnostics, Copy diagnostics.
- Gives: Agency. Reach: another-program. Needs as well: Read.
- Why: It puts text on the clipboard, where every program reads it; and what it takes out of the window is read, so it needs Read as well. D1, D28.

### axCalc's answer copied in another base, 3 commands, CR-66

- When: mark: act; menu: Actions, Copy answer in.
- Gives: Agency. Reach: another-program. Needs as well: Read.
- Why: It puts text on the clipboard, where every program reads it; and what it takes out of the window is read, so it needs Read as well. D1, D28.

### axClip's Paste, 1 command, CR-67

- When: withheld: none; mark: act; name: Context, Paste.
- Gives: Agency. Reach: another-program. Asks each time: sent-text.
- Why: It types a kept entry into the program in front: it asks each time, with the whole text. D1, D3, D28.

### The clipboard's picture brought in, 1 command, CR-92

- When: withheld: none; mark: act; name: Session, Read the clipboard's picture.
- Gives: Agency. Reach: another-program.
- Why: It brings in what another program put on the clipboard. D1.

### A delete, a clearing or an undo in a window of items, 14 commands, CR-68

- When: mark: act; name: Actions, Add Done to every item | Actions, Clear history | Actions, Clear variables | Actions, Remove Done from every item | Actions, Undo | Context, Archive | Context, Delete | Context, Remove | Context, To the Recycle Bin | Session, Clear queue | Session, Clear transcript.
- Gives: Agency. Reach: no-undo.
- Why: A delete is Agency, also one a recycle bin or an archive keeps; a clearing stays in the window and no undo brings it back; an undo in a window of items takes back what may then be gone for good. D1, D28.

### A program ended, 5 commands, CR-69

- When: mark: act; name: Actions, Stop the running action | Context, End process | Context, End process tree | Context, Stop | Session, End Claude and close this window.
- Gives: Agency. Reach: another-program, no-undo.
- Why: It ends a program, and what that program held is gone. Never one of axKit's own processes or a running screen reader (the class never, N-9). D1, D28.

### What ends the session or replaces all it holds, 23 commands, CR-70

- When: mark: act; name: Session, Exit | Session, New | Session, New conversation | Session, Quit axClip | Session, Quit axHelp | Session, Quit axStart | Session, Quit axTemplate | Session, Reload.
- Gives: Agency. Reach: no-undo.
- Why: The window closes, or what it holds is replaced, and no undo of the window brings it back. D1.

### A change of the database through KeePassXC's tool, 5 commands, CR-72

- When: mark: act; app: axPass; name: Actions, New entry | Actions, New group | Context, Move to a group | Context, Rename | Session, Refresh.
- Gives: Agency. Reach: another-program, outside-files.
- Why: axPass runs KeePassXC's tool for it, which reads or writes the database file: an entry or a group made, moved or renamed. It stands before CR-71, since an entry renamed is no file of his on the disk. D1.

### A file or a folder made, saved, renamed, packed or unpacked, 10 commands, CR-71

- When: mark: act; name: Actions, New folder | Actions, New JSON file | Actions, New Markdown file | Actions, New text file | Context, Compress to zip | Context, Extract here | Context, Rename | Session, Back up now | Session, Save.
- Gives: Agency. Reach: outside-files.
- Why: It writes or renames a file of his on the disk, where the window's undo does not reach or another program reads it at once. D1.

### A file added to axMedia's queue from axFile, 1 command, CR-73

- When: mark: act; name: Context, Add to axMedia's queue.
- Gives: Agency. Reach: new-session.
- Why: It reaches another window, axMedia's, and opens it when none is open. D1.

### A sensitive app's own door to a program, 3 commands, CR-74

- When: withheld: toolsDoor.
- Gives: Admin. Reach: permissions. By his hands alone: no program and no step of a workflow.
- Why: Of the switches of axKit Tools the rules above leave the one in a sensitive app's Session menu. It opens the window to a program, which is what lifting the refusal of requests is there: by his hands only, for the session, through the app's own form, and nothing is stored. A sensitive app starts every session refusing requests; its form has no Admin row, so no program lifts the refusal, and no step of a workflow does. D8, D10, D12, D17, D21.

### The approval of an outside report, 3 commands, CR-75

- When: withheld: approval.
- Gives: Admin. Reach: permissions. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Why: A signed approval decides what work on a report is allowed afterwards and is stored, and its passphrase is a secret no caller types. D1, D12, D14.

### The licence with his agreements, 18 commands, CR-76

- When: withheld: agreements.
- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: As a command it opens a text over the window. The text holds his agreements, which name his folders and files: no program reads it, whatever is on. D1, D6.

## The exceptions, sorted by hand

### Actions, Answer (axCalc), X-1

- Gives: Control. Reach: in-window.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It works out the line of the field and adds it to the history: what the calculator does by design inside itself. D1.

### Context, Take this line's expression into the field (axCalc), X-2

- Gives: Automate. Reach: moves-him, his-next-key.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: It puts a line of the history into the field and takes him there; his next key works it out, inside the window. D1, D5.

### Help, Diagnostics, Test a key (every app that has it), X-3

- Gives: Automate. Reach: moves-him.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: While the test runs his keys are said and do not act, so what is around him is replaced, and nothing leaves the window. D1.

### Navigation, Claude's question again (axChatCloud), X-4

- Gives: Agency. Reach: moves-him, his-next-key, permissions.
- Why: It opens the question Claude Code waits on and puts him on its list of answers, where his own next key answers it: judged by what that key will do, and where the question is a permission request of Claude Code, that key gives or refuses a permission. Nothing answers the question for him (the class never, N-6). D5, D28.

### Open (axMCP), X-5

- Gives: Agency. Reach: another-program. Asks each time: program-start.
- Why: In axMCP the shared key Open, on a server, starts it: the key's name hides the menu row Start, or open. D1, D3.

### Delete; New item (axMCP), X-6

- Gives: Admin. Reach: permissions, another-program. No alert, and no program runs it: by his own hands. In a workflow, extremely dangerous: lasting-permission.
- Why: In axMCP the shared keys add a server and take one away, a kept command line: the menu rows Add server and Remove, whose sorting they take. D6, D14.

### Change the field; Check the field; The next value of the field; The previous value of the field (axMCP), X-7

- Gives: Agency. Reach: his-next-key, another-program. Asks each time: sent-text.
- Why: In axMCP a field is an argument of a tool, which his own next Call sends to the server: judged as the send. D5, D3.

### Change the field; Check the field; New item; The next value of the field; The previous value of the field (axTemplate), X-8

- Gives: Admin. Reach: permissions, his-next-key, another-program. No alert, and no program runs it: by his own hands.
- Why: In axTemplate a field is a template's text, which his own hotkey later types into the program in front: stored, and judged by what that key will do with it. Changing one is by his hands, as the menu rows that change a template are. D5, D28.

### Change the field; Check the field; New item; New list; The next value of the field; The previous value of the field (axPass), X-9

- Gives: Agency. Reach: another-program, outside-files.
- Why: In axPass the shared keys make an entry and a group and change an entry's fields through KeePassXC's tool, which writes the database file: the menu rows New entry and New group, and their like. D1.

### Change the field; Check the field; The next value of the field; The previous value of the field (axTask), X-10

- Gives: Control. Reach: in-window, his-next-key, another-program, outside-files, permissions. In place of its own: Agency where the list has an action that starts a program with an item's fields; Admin where the row is a list's own row, whose fields are the list's configuration; where it cannot be told, the higher. In a workflow, extremely dangerous: lasting-permission.
- The names it sorts are kept in the file (the member kept), app by app.
- Why: In axTask a field of an item is what an action of the list later starts a program with, by his own key: judged by what that key will do with it, so in a list that has such an action this is Agency. On a list's own row the same keys write the list's configuration, which holds its actions: a change of a setting of trust, so Admin there, as Edit the list's configuration is (CR-78), and in a workflow a lasting permission, since a step cannot tell which row it is on. D1, D5, D6, D14, D28.
