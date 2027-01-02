# The security concerns

Written by `tools/security-concerns.ps1` from `docs/axKit/security-concerns.json` and the rules of
`docs/axKit/security.json`; never edit it by hand. `tests/AxKit.Tests/SecurityConcernsTests` holds the file to the
record and to the code: every rule of the record stands under a concern, and every confirmation named is in `src`.

What this page is for: to know what could happen to the user through axKit, what was decided about each such
event and why, so that the issues are known and the protections against them understood. What is allowed knowingly
is one list, what raises a confirmation another, what is refused a third; what axKit does not defend against is
said as plainly as what it does. Each rule a concern names is in full in the security record,
`docs/axKit/security.md`; what axKit defends against and what it leaves to Windows is `docs/axKit/threat-model.md`.
Nothing stands here that a specification, the threat model or the security record does not state: a weakness that
is not mended is on the private list, never on this page.

The page has four parts. First every concern in one line, grouped by what was decided, the words first and the id
last. Then each concern in full, in the same groups: who could bring it about, why it was decided so, whose decision
it was, what it costs the user in daily use, what is still possible after it, for a yes that lasts how it is taken
back, where it is stated, the ids of the rules that protect against it and, for a confirmation, last, the section
that gives its words and the member of the code that raises it. Then the ids by who could bring a concern about.
Then every rule named, once, by its id and its sentence. An id, SC-1 on, is never reused and never renumbered.

## Every concern, one line each

Allowed knowingly: nothing is raised, 25 concerns. It is allowed, with its implications known, and the user meets no question and no sentence.

- A program connected through axKit Tools opens a standalone app whose read is on, with no path given (SC-2)
- A program that the user's settings name starts without a question about which program it is: one of axFile's Open with programs, or axChatLocal's server program (SC-30)
- At a window's start axKit asks GitHub whether a newer release exists, without being asked that time (SC-34)
- A workflow the user was handed drives axKit's own windows, which reach what he can: it changes and saves his files, runs axFile's operations, types a command into axTerminal's field (SC-43)
- A program starts axTerminal with a line already in its command field (SC-48)
- The user copies a password in axPass, and it lies on the clipboard, where any program can read it and the next Ctrl+V pastes it (SC-50)
- A password copied from a program that does not mark it private is kept in axClipboard's history like any text (SC-53)
- A file that another program put into the reports folder is sent with the user's next Send (SC-56)
- axChatLocal's window, which holds a private conversation, is in a screenshot, a shared screen or a recording (SC-77)
- axTemplate's launcher, at Put in, sends the copy key to the program in front to read its selection again (SC-78)
- The user sets axPass's Lock after to never, and an unlocked database no longer locks after idle minutes (SC-79)
- Every axChatCloud window, and axHelp's conversation, gives its Claude Code axKit Tools by itself while any standard app's read is on (SC-81)
- Enter on a file in axFile opens it with the program Windows has for its kind, so a program, a script or a shortcut runs, with no question (SC-85)
- axOpen starts a program with administrator rights at the user's Start as administrator (SC-86)
- With Keep the conversation ready in the background on, axHelp started at sign-in starts the user's Claude Code hidden, before any key of his (SC-87)
- Environment variables whose names begin with ANTHROPIC, and every other variable not named CLAUDE, reach the Claude Code that axKit starts unchanged (SC-90)
- axClipboard, at a paste, presses Ctrl+V into the program that comes back in front (SC-91)
- axPass's Open URL hands an entry's address to the program Windows has for it (SC-92)
- axPass copies the database file into a backups folder beside it before the first change after each unlock (SC-93)
- A program connected through axKit Tools that is refused learns from the refusal's reason that the user pressed a key or moved the mouse in that window a moment ago, or that a request of a program was declined there within the last minute (SC-94)
- While axKit's own voice is on, software that uses a screen reader's hooks of Windows reads the windows of a protected app (SC-101)
- axHelp misses: a request worded in a way no table knows finds nothing, and its answers read like a manual (SC-102)
- A save fails on a full disk though the new text would have fitted in the old file's own room (SC-103)
- A window check plays code changed by hand in a snapshot of a commit, and records it under the commit's name (SC-104)
- A save in place of the old file fails half way and cuts the file (SC-106)

Allowed, and heard as it happens, 5 concerns. It is allowed, and the user hears it as it happens.

- A program connected through axKit Tools runs a command of a window that only views it, hides or locks it, or that Ctrl+Z undoes (SC-7)
- A program connected through axKit Tools adds an item to one of the user's task lists (SC-8)
- The user acts on something an AI wrote: a command in a reply, a plan, an answer of AI help, a reply of a local model (SC-27)
- The user turns an app's control on while its read is already on, and from then on a program runs that app's commands (SC-80)
- The user moves Claude Code to a permission mode that asks less, or starts it by his own arguments in the mode that asks nothing (SC-83)

A confirmation whose yes lasts, 14 concerns. A confirmation is raised, and its yes lasts: each says under Taken back how the yes is taken back, by a command of a window or only by a file.

- A program connected through axKit Tools reads what the windows of a standard app show (SC-1)
- A program connected through axKit Tools reads a sensitive app's window (passwords, the clipboard's history, a private conversation), or with the door's Read and control runs its commands (SC-4)
- The user answers a permission question of Claude Code's with Claude Code's own lasting yes, and Claude Code asks no more for what that yes covers (SC-20)
- The user gives a yes that lasts the session for a tool of Claude's, and the window then answers yes by itself to every question that yes covers (SC-21)
- The user gives full permission in a folder, and every permission question Claude Code asks there is answered yes without being shown (SC-22)
- Claude Code starts in a folder that came from elsewhere and holds files it obeys: settings, hooks, MCP servers (SC-23)
- AI help sends what a window shows to Claude Code, and through it to Anthropic's service (SC-25)
- axHelp starts its conversation in a folder whose files can make Claude Code run something by itself (SC-26)
- A settings file that a program wrote names a shell's command line or an MCP server, and axKit would start it (SC-29)
- axKit installs an outside program at the user's Install it now: winget's package by its exact id, or Claude Code by its maker's install script (SC-33)
- An action of a task list that came from elsewhere runs a program on the selected item (SC-40)
- A report the user writes leaves the computer for a repository on GitHub (SC-55)
- Add axKit to Claude Code runs Claude Code's program and writes axKit as a server into Claude Code's own file of the user's, for every folder (SC-82)
- An access layer connects for the first time to the program under it: Claude Code, a shell that comes with Windows or is installed, KeePassXC (SC-88)

A confirmation every time, 9 concerns. A confirmation is raised every time.

- A program connected through axKit Tools opens an app that runs a program, or any app on a file or folder it names (SC-3)
- A program connected through axKit Tools runs a command that acts outside the window: it saves a file, starts a program, sends text to a shell or to Claude Code, reaches the network or uses the clipboard (SC-9)
- Claude, in an axChatCloud window, asks to use a tool: to change a file, run a command or fetch an address (SC-19)
- axKit installs an update: a downloaded program replaces the one the user runs (SC-35)
- axChatLocal downloads a model's file from Hugging Face (SC-36)
- A command runs with administrator rights to add a Windows Firewall rule for axChatLocal's server program (SC-37)
- A workflow the user was handed runs command lines on his computer (SC-42)
- The user deletes a file or a folder in axFile by a key pressed for something else (SC-60)
- Claude, in plan mode, asks to carry out its plan, and a yes also sets the mode the work goes on in (SC-84)

Refused at axKit's doors; what still passes is under Remains, 36 concerns. It is refused at axKit's doors, and what still passes is said under Remains.

- A program starts a sensitive app, or brings its window up at a moment of its choosing and asks the user to unlock it (SC-5)
- A program reads through axKit Tools a password in a hidden field, the message the user is typing, or a question meant for him alone (SC-6)
- A command that runs for a program without a question turns out to write a file, start a program, reach the network, touch the clipboard or send text to a program (SC-10)
- The user's yes to a program's request lands on something he did not hear: the text changed, the selection moved, or a hidden character stood in what was shown (SC-11)
- A question a program raised is answered by a key meant for something else, or the program asks again and again until a yes slips out (SC-12)
- A program changes through axKit Tools a setting of axKit, its own permission, or one of the user's agreements (SC-13)
- A program reaches through axKit Tools a file that steers another program (Claude Code's instructions and settings, git's settings), or a refused place under another spelling, through a link or on a share (SC-14)
- A program answers through axKit Tools a question that another program asked the user, or types into a field it did not open (SC-15)
- Another Windows account, a sandboxed program or the network talks to axKit's windows, stands in for one, or holds a window's pipe so that nothing else is served (SC-16)
- What a program did through axKit Tools cannot be found afterwards, a program forges a line of the log, or the log itself keeps what was read (SC-17)
- A picture of the screen (a screenshot, a shared screen, a recording, the screenshot AI help sends to Claude) shows a password or a sensitive window (SC-18)
- A question of AI help makes Claude Code run a folder's programs or change a file (SC-24)
- An AI assistant sends a report in the user's name, or fills one with what it read (SC-28)
- A program of the same name, planted in the current folder, earlier on the search path or beside a list, runs in place of the real one (SC-31)
- A file's name or an item's value becomes a second command on a command line (SC-32)
- A private conversation with a model, or a server's key, goes to an address outside this computer and the local network, or crosses a network in the clear (SC-38)
- A kept conversation, a server's key or a system prompt on the disk is read from another Windows account or from a copied disk (SC-39)
- Opening a shared item, a downloaded project or a shared password database reaches another computer and hands it the user's sign-in (SC-41)
- A workflow's own file steps write over the user's files or settings, or a workflow reaches a sensitive app's window (SC-44)
- A file from a stranger runs, or writes where it should not, when it is viewed, extracted or compressed (SC-45)
- A crafted file, a program's output or a pasted text ends a window, hangs it or fills the memory, and unsaved work is lost (SC-46)
- Text a program prints in axTerminal passes for the shell's own prompt, or its escape sequences reach the clipboard, open a link or set a title that is used (SC-47)
- axPass's master password, or a password typed into a hidden field, reaches another program: a planted tool, a command line, a crash report, the next notice's field (SC-49)
- An unlocked password database stays open while the user is away (SC-51)
- The clipboard's history, which carries passwords and private text, outlives the session or lands in a file (SC-52)
- A hotkey that takes the selected text takes a password, sends a copy key into another program, costs the clipboard, or pastes over the wrong place (SC-54)
- A report, a log or copied diagnostics carry what a sensitive app held, the user's own text, his account's name or a stranger's words (SC-57)
- axKit's own code reaches the network somewhere nobody decided (SC-58)
- A report from outside steers the assistant that works on axKit into changing the code (SC-59)
- A program running beside axKit puts a window of its own over what the user was doing, with a right to the foreground that axKit handed on (SC-61)
- axKit, at its start, deletes a file that is another program's (SC-62)
- A test run of axKit's windows acts for real: it starts the user's Claude Code, runs an installer or checks for an update (SC-63)
- A damaged or half-written consent file or switches' file stands for a yes the user never gave (SC-64)
- A secret another app than axPass holds in memory (axClipboard's history, axChatLocal's conversation and a server's key, axList's approval passphrase and a list action's hidden field, axMCP's server values, axTerminal's passphrase sent without recording) is kept on the disk or sent to Microsoft in a crash report (SC-99)
- axKit, ending a copy of its own that no longer answers, ends another program or a window with unsaved work (SC-100)
- A line planted in a recent list or in Recently closed is read by an app as an option at its start (SC-105)

Outside the threat model: not defended, 10 concerns. It is outside what axKit defends against, by decision.

- Code already running as the user reads what he reads, reads a process's memory, its command line and its environment, and sends a window keys (SC-65)
- A program running as the user writes the switches' file and opens every standard app's door to itself (SC-66)
- An AI program with a shell or file tools of its own reads and changes the user's files around axKit (SC-67)
- An assistant passes on what it read through an opened door, or the user acts on what a tool left in a window: text he saves, a field he sends, an item he runs an action on (SC-68)
- The maintainer's GitHub account is taken over, or axKit is first installed from a zip extracted by hand (SC-69)
- Someone takes the sending token out of a copy of axKit and reads, posts, edits, labels or closes issues of the reports repository (SC-70)
- A command run in axTerminal does harm, a program the shell starts does, or the shell prints a secret that then stands in the transcript (SC-71)
- The chat server the user chose keeps or passes on the conversation, someone else listens on its loopback port, or the server program itself goes to the network (SC-72)
- While axPass is in use, a system records the tool's command lines, a clipboard manager ignores the private marks, or a program keeps what it read through an opened door (SC-73)
- A program of the user's account listens to the clipboard itself, or reads the history out of axClipboard's memory (SC-74)

Open: not decided or not yet built, 6 concerns. It is not decided, or decided and not yet built.

- A held or doubled Enter answers yes to a question that starts on its confirming answer (SC-75)
- An app's door to axKit Tools, once opened, stays open until the user remembers to close it (SC-76)
- The widest permissions of a window let a program do everything the user can do there (SC-89)
- An act that a box of a permission covers runs for a program with no question at that moment: a Save, a write to another file, or a text sent to a shell or an agent (SC-95)
- One yes for the session to a text a program sends to a shell or an agent lets every later text through in that window (SC-96)
- A workflow acts in a window the user already has open, under a consent he gave at its start (SC-98)

## Allowed knowingly: nothing is raised

### A program connected through axKit Tools opens a standalone app whose read is on, with no path given (SC-2)

- Who: An AI program with axKit Tools alone
- Why: The app's read is the permission, and it covers opening the app: an assistant that may read an app's windows needs one open to read. What is asked first is what reaches further, an app that runs a program and any app on a path, and a sensitive app is never opened by a tool. So only an app that runs no program, with no path given, opens without a question.
- Decided by: the maintainer, 2026-12-02, docs/axKit/mcp.md MC-6.4
- Cost: A window can open that the user did not ask for.
- Remains: A program can open such windows as often as it likes while the app's read is on.
- Stated in: docs/axKit/mcp.md MC-6.4, MC-6.5; docs/axKit/threat-model.md axKit Tools
- Rules: SR-105

### A program that the user's settings name starts without a question about which program it is: one of axFile's Open with programs, or axChatLocal's server program (SC-30)

- Who: Any program already running under the user's account; The user's own slip: a key pressed for something else, a mistake
- Why: These are the user's own lists and his own command each time: Open with is chosen from a menu, and the server belongs to a connection he made. axFile's programs are left where they are as the user's own list, not a yes to a question. The server program is taken by its place and its --help, and gets its key only once its port listens on this computer alone and refuses a request without the key.
- Decided by: the design, docs/axKit/threat-model.md The model
- Cost: None: no agreement is asked for the program.
- Remains: The path is a value that code running as the user can write: whatever program stands there runs at his next Open with or at the server's next start. A .ps1 among axFile's programs runs through Windows PowerShell with the execution policy bypassed. The server program is trusted by its place and its --help, never by a hash.
- Stated in: docs/axKit/threat-model.md The model, axChatLocal; docs/axKit/SPEC.md AX-11.5a; docs/axFile/SPEC.md AF-4.11
- Rules: SR-47

### At a window's start axKit asks GitHub whether a newer release exists, without being asked that time (SC-34)

- Who: axKit's own act, as designed
- Why: A user who never hears of a release stays with old faults, so the check is on by default, one switch for every app: Options, Check for updates at start. It takes a release only from this repository's release address, and a settings file that does not read gives no check, so that a network contact the user turned off never comes back through a damaged file.
- Decided by: the design for on by default, docs/axKit/SPEC.md AX-3.1; the maintainer's answer of 2026-11-24 decided that it is one switch for every app
- Cost: None: nothing is asked. The switch turns the check off.
- Remains: While the switch is on, GitHub receives one request at every start of an axKit window, with the version in use and, as every web request has, the network address it comes from.
- Stated in: docs/axKit/SPEC.md AX-3.1, AX-11.11; PRIVACY.md The update check
- Rules: SR-50, SR-69, SR-97

### A workflow the user was handed drives axKit's own windows, which reach what he can: it changes and saves his files, runs axFile's operations, types a command into axTerminal's field (SC-43)

- Who: A workflow, a script or a file someone else gave the user
- Why: Driving the windows is what a workflow is: one that could not open, change and save could check nothing. None of it is confined or asked about. The guide and the F1 text say it in plain words: a workflow is a program, run only workflows you wrote or trust.
- Decided by: the design, docs/axWorkflow/SPEC.md AU-6b.8
- Cost: None: nothing is asked.
- Remains: A workflow from someone else can do through axKit's windows what the user can do in them, but in a sensitive app's.
- Stated in: docs/axWorkflow/SPEC.md AU-6b.8
- Rules: none

### A program starts axTerminal with a line already in its command field (SC-48)

- Who: Any program already running under the user's account; An AI program that also has a shell
- Why: Handing a command over is how another window passes work to the terminal. The line is put into the field unsent, for the user's own Enter, so nothing runs until he sends it.
- Decided by: the design, docs/axKit/threat-model.md axTerminal and the console pieces
- Cost: None: nothing is asked.
- Remains: A user who presses Enter without reading the field runs the line with his own rights.
- Stated in: docs/axKit/threat-model.md axTerminal and the console pieces, terminal --command
- Rules: none

### The user copies a password in axPass, and it lies on the clipboard, where any program can read it and the next Ctrl+V pastes it (SC-50)

- Who: The user's own slip: a key pressed for something else, a mistake; Any program already running under the user's account
- Why: A copy is how a password gets from the database into a sign-in form: without it axPass would be of no use. The copy is marked private, so that Windows' clipboard history, the cloud clipboard and axClipboard keep none of it, and it is taken off the clipboard after 30 seconds, at a lock and at the close, unless something else was copied meanwhile or the clipboard could not be opened then.
- Decided by: the user, 2026-10-24, docs/axPass/SPEC.md PW-5.4
- Cost: The user pastes a copied password within 30 seconds or copies it again, and cannot paste it from Windows' clipboard history.
- Remains: In those 30 seconds any program of the account can read it, and longer where the clipboard could not be opened at the moment of the clearing. A copied user name is marked private and not cleared.
- Stated in: docs/axPass/SPEC.md PW-5.4; docs/axKit/threat-model.md axPass
- Rules: SR-83, SR-84, SR-123

### A password copied from a program that does not mark it private is kept in axClipboard's history like any text (SC-53)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: axClipboard keeps what is copied, and the one thing that tells it a copy is a secret is the private mark that a password manager sets: a copy so marked is left out. An unmarked password is kept like any text.
- Decided by: the design, docs/axKit/threat-model.md axClipboard
- Cost: None: nothing is asked.
- Remains: The password stays in the list until Quit or sign-out, or until the user removes it or clears the history. An open door gives a program the list's labels and, with control, an item in full.
- Stated in: docs/axKit/threat-model.md axClipboard
- Rules: SR-93

### A file that another program put into the reports folder is sent with the user's next Send (SC-56)

- Who: Any program already running under the user's account
- Why: The folder is the user's own, other Windows accounts cannot write to it, and a program of this account is outside what axKit defends against. A list of the files the form itself wrote would be axKit proving itself to itself, which it does not do. So what waits in the reports folder is sent, whoever wrote it.
- Decided by: the maintainer, 2026-12-02, docs/axKit/reports.md RP-6.9
- Cost: None: nothing is asked, and the window says no count of files the form did not write.
- Remains: A program running as the user can have a report of its own wording sent under the user's install, sealed like any other. In release 6, not built, each report that waited is sent by the user's own Send of it (D-283), so a file another program put there waits too and is heard before it goes.
- Stated in: docs/axKit/reports.md RP-6.9; docs/axKit/SPEC.md AX-11.13
- Rules: SR-100

### axChatLocal's window, which holds a private conversation, is in a screenshot, a shared screen or a recording (SC-77)

- Who: The user's own slip: a key pressed for something else, a mistake; An AI program with axKit Tools alone
- Why: The windows of axPass and axClipboard are left out of every picture of the screen (SC-18). The maintainer's answer of 2026-12-14 was that those two are blanked and that axChatLocal can be left visible. So axChatLocal's window alone, of the sensitive apps, says otherwise in the one declaration that decides it, and stays in the pictures like every other app's window.
- Decided by: the maintainer, 2026-12-14, "axpass and axclip should be blanked. axchatlocal can be left visible", docs/axKit/SPEC.md AX-11.14
- Cost: None: nothing is asked or said.
- Remains: A private conversation with a local model is in any picture taken of the screen while its window shows. axHelp's screenshot key still takes no picture while a sensitive app's window is in front, axChatLocal's among them (SC-18). It stands so today; in release 6, not built, axAI, which takes axChatLocal's place, is left out of every picture (D-977).
- Stated in: docs/axKit/SPEC.md AX-11.14; SECURITY.md AX-11.14
- Rules: none

### axTemplate's launcher, at Put in, sends the copy key to the program in front to read its selection again (SC-78)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: The hotkeys that take the selection send no key and take nothing through the clipboard (SC-54). The launcher's Put in is the one other reader: it is the user's own key each time, and it reads the selection of the program in front again by sending that program the copy key. The security record names it under SR-104 as a stated limit, not as a fault.
- Decided by: the design, docs/axTemplate/SPEC.md TP-4.2; stated as a limit in security rule SR-104, docs/axKit/security.md
- Cost: None: nothing is asked.
- Remains: Put in passes none of the refusals of SC-54: a copy key sent to a row of axPass is Copy password, in axFile it copies files, and in some terminals it ends the running command. It stands so today; in release 6, not built, Put in sends no copy key: axKit never presses it, says where it found no selected text, and leaves the clipboard alone (the maintainer, 2027-01-01).
- Stated in: docs/axTemplate/SPEC.md TP-4.2; docs/axKit/security.md SR-104
- Rules: SR-104

### The user sets axPass's Lock after to never, and an unlocked database no longer locks after idle minutes (SC-79)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: The idle minutes are the user's own setting in Options, and the security record says under SR-90 that Lock after can be set to never. The locks that do not depend on the setting stay: when Windows locks, when the user switches away or disconnects, and when the computer sleeps (SC-51).
- Decided by: the design, docs/axPass/SPEC.md PW-4.3; security rule SR-90, docs/axKit/security.md
- Cost: None: nothing is asked when the setting is changed.
- Remains: With never, a database left unlocked stays open while the computer itself is unlocked and awake, however long nobody is there.
- Stated in: docs/axPass/SPEC.md PW-4.3; docs/axKit/security.md SR-90
- Rules: SR-89, SR-90

### Every axChatCloud window, and axHelp's conversation, gives its Claude Code axKit Tools by itself while any standard app's read is on (SC-81)

- Who: axKit's own act, as designed; An AI program that also has a shell
- Why: An assistant the user talks to in axKit's own window should be able to use the doors he opened, without a registration step. The doors stay the gate: nothing here turns the access on or allows a command to run, and the broker Claude Code starts is refused and logged as every broker is. With every read off, no file is written and no argument is added.
- Decided by: the design, docs/axKit/mcp.md MC-6.9; for axHelp's conversation, docs/axHelp/SPEC.md HE-D10
- Cost: None: nothing is asked, and the option --ai-tools changes nothing.
- Remains: Turning one app's read on, for whatever reason, gives the tools to every Claude Code conversation axKit starts from then on. What Claude reads through them is part of its conversation and goes to Anthropic as the rest of the conversation does.
- Stated in: docs/axKit/mcp.md MC-6.9; docs/axHelp/SPEC.md HE-2.8, HE-D10
- Rules: SR-1

### Enter on a file in axFile opens it with the program Windows has for its kind, so a program, a script or a shortcut runs, with no question (SC-85)

- Who: The user's own slip: a key pressed for something else, a mistake; A workflow, a script or a file someone else gave the user
- Why: Enter in a file manager opens the file, as Enter in File Explorer does: a question at every open would make axFile of no use. It is the user's own key on the entry he is on. For a program that comes through axKit Tools the same open is asked first, and a file of a sensitive app's kind is never opened that way.
- Decided by: the design, docs/axFile/SPEC.md AF-3.2, AF-D2
- Cost: None: nothing is asked.
- Remains: A file that runs when opened runs at the user's Enter, a downloaded one or one from a stranger's folder included; what Windows itself then warns about is Windows'. Shift+Enter opens the file in axRead to read instead, which never opens a file that would run (SC-45).
- Stated in: docs/axFile/SPEC.md AF-3.2
- Rules: none

### axOpen starts a program with administrator rights at the user's Start as administrator (SC-86)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: Starting a program as administrator is part of what a launcher is for. axKit starts a program with administrator rights only at the user's own command, and Windows asks him first as its own settings have it: axKit adds no question of its own to Windows' prompt.
- Decided by: the design, docs/axOpen/SPEC.md (Ctrl+Shift+Enter starts it as administrator); PRIVACY.md
- Cost: None of axKit's: Windows' own prompt.
- Remains: Where User Account Control is turned off, or axKit already runs as administrator, Windows asks nothing and the program starts with administrator rights at the one key.
- Stated in: PRIVACY.md Start as administrator; docs/axOpen/SPEC.md Ctrl+Shift+Enter starts it as administrator
- Rules: none

### With Keep the conversation ready in the background on, axHelp started at sign-in starts the user's Claude Code hidden, before any key of his (SC-87)

- Who: axKit's own act, as designed; The user's own slip: a key pressed for something else, a mistake
- Why: A conversation that is loaded answers at the first key. The setting is off at first, with no prompt and no reminder about it, and it is the one case in which axKit starts Claude Code without the user's key press. It starts nothing before the user has agreed to Claude Code in axChatCloud's reminder, and only where Claude Code is found and no conversation window exists yet.
- Decided by: the design, docs/axHelp/SPEC.md HE-2.7, HE-D9
- Cost: None: a setting the user turns on himself.
- Remains: While it is on, Claude Code runs hidden from sign-in on, and may contact Anthropic as it starts, for its sign-in and its own update check.
- Stated in: docs/axHelp/SPEC.md HE-2.7; SECURITY.md Keep the conversation ready in the background; PRIVACY.md Keep the conversation ready in the background
- Rules: none

### Environment variables whose names begin with ANTHROPIC, and every other variable not named CLAUDE, reach the Claude Code that axKit starts unchanged (SC-90)

- Who: Any program already running under the user's account; The user's own slip: a key pressed for something else, a mistake
- Why: Claude Code under axKit should be the user's own Claude Code, with his account and his set-up. axKit takes out only the variables whose names begin with CLAUDE, CLAUDE_CONFIG_DIR excepted, so that a session's own CLAUDE variables are not passed on to the Claude Code axKit starts. Variables of other names are his environment and are left as they are.
- Decided by: the design, docs/axChatCloud/SPEC.md FR-1.3; SECURITY.md; PRIVACY.md
- Cost: A choice the user made for Claude Code through a CLAUDE variable does not hold in axChatCloud; one in Claude Code's own settings file does.
- Remains: Whatever set an ANTHROPIC variable in the user's environment has set it for the Claude Code axKit starts too.
- Stated in: SECURITY.md ANTHROPIC; PRIVACY.md ANTHROPIC; docs/axChatCloud/SPEC.md FR-1.3
- Rules: SR-130

### axClipboard, at a paste, presses Ctrl+V into the program that comes back in front (SC-91)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: Pasting is the program's own command, and a history is of no use if its text cannot be put where the user was. axClipboard only puts the text on the clipboard and presses Ctrl+V once the program's window is in front again, so that nothing is typed into another window. A program whose paste is another key gets the text with Shift+Enter.
- Decided by: the design, docs/axClipboard/SPEC.md CP-D3
- Cost: None: the paste is the user's own Enter on a row.
- Remains: The text goes into whichever program is in front then, at the place its caret is: the program in front when the hotkey showed axClipboard, or, while axClipboard stays up with its door open, the one that last came in front of it.
- Stated in: docs/axClipboard/SPEC.md CP-D3
- Rules: none

### axPass's Open URL hands an entry's address to the program Windows has for it (SC-92)

- Who: The user's own slip: a key pressed for something else, a mistake; A workflow, a script or a file someone else gave the user
- Why: Going from an entry to its sign-in page is half of what a password manager is used for. A database can come from someone else, and an address of another kind would start whatever Windows has for it or reach a share, so only an http or https address is opened; and the command is never offered to axKit Tools, whose question could not show what it would send.
- Decided by: the design, security rules SR-72 and SR-108, docs/axKit/security.md
- Cost: An entry whose address is of another kind is not opened.
- Remains: The address is whatever the entry holds: in a shared database it is someone else's word, and the browser opens it without a question of axPass's.
- Stated in: docs/axKit/security.md SR-72, SR-108; docs/axPass/SPEC.md Open URL (Ctrl+U)
- Rules: SR-72, SR-108

### axPass copies the database file into a backups folder beside it before the first change after each unlock (SC-93)

- Who: axKit's own act, as designed
- Why: A change to a password database that goes wrong must be undoable from a file, and the user asked for backups. Each backup is the encrypted file itself, copied as it is, so nothing of the database is ever on the disk unencrypted; the folder is beside the database by his choice, so that a synced database's backups sync too.
- Decided by: the user's ask of 2026-10-24, docs/axPass/SPEC.md PW-4.5
- Cost: A change is refused when its backup cannot be made.
- Remains: The newest 20 backups lie beside the database and sync where it syncs. Each opens with the master password it had then: a password changed because it was known still opens the older backups.
- Stated in: docs/axPass/SPEC.md PW-4.4, PW-4.5
- Rules: none

### A program connected through axKit Tools that is refused learns from the refusal's reason that the user pressed a key or moved the mouse in that window a moment ago, or that a request of a program was declined there within the last minute (SC-94)

- Who: An AI program with axKit Tools alone
- Why: A refusal without its reason would leave an honest assistant guessing whether to ask again now, later or not at all, and it would ask again at once and be refused again. So the refusal says why it came: the user is working in the window, or a No was given a moment ago and the window asks no more within the minute, and the assistant knows to wait. Nothing of what the user typed, nor which request was declined, is in the words.
- Decided by: the design, docs/axKit/mcp.md MC-7.3, MC-7.8; kept as it is at the review of 2026-12-23
- Cost: None: nothing is asked, and the refusal's words tell the assistant why it waits.
- Remains: While an app's door is open, a program connected through axKit Tools can tell from these refusals when the user is working in that window and when a program's request has just been declined there, whichever program asked it.
- Stated in: docs/axKit/mcp.md MC-7.3, MC-7.8; docs/axKit/command-language.md
- Rules: SR-12, SR-13

### While axKit's own voice is on, software that uses a screen reader's hooks of Windows reads the windows of a protected app (SC-101)

- Who: Any program already running under the user's account
- Why: It is a risk only where something malicious is installed, and such a program runs as the user, which axKit does not defend against; closing the hooks for everyone at once would also take the window from the screen reader the user may turn on again.
- Decided by: the maintainer, 2026-12-31, docs/axKit/events.md
- Cost: None: nothing is raised.
- Remains: The setting that keeps the protected apps' text from every other program is off at first, so until the user turns it on such a program reads them.
- Stated in: docs/axKit/events.md axKit without a screen reader
- Rules: none

### axHelp misses: a request worded in a way no table knows finds nothing, and its answers read like a manual (SC-102)

- Who: axKit's own act, as designed
- Why: No security and no data is at stake, only a miss. Without a language model axHelp stays deterministic: its answers are the tested words, short and the same every time. What answers a miss is the table of other words, the passages as the fallback, and the exam, which grows from every request it got wrong.
- Decided by: the design, docs/axKit/local-help.md
- Cost: The user words the request again or opens the guide.
- Remains: axHelp understands English alone until its tables are translated with every other table: other languages are the one thing given up with the model.
- Stated in: docs/axKit/local-help.md 7. The risks
- Rules: none

### A save fails on a full disk though the new text would have fitted in the old file's own room (SC-103)

- Who: axKit's own act, as designed
- Why: A file is written whole beside the old one and then takes its place, which needs room for both at once. Where it cannot take its place the file is written in place, but never for lack of room, since a write in place empties the file first. The text stays in the window and the old file is as it was, so nothing is lost. That a file is never written in place at all is a candidate (D-559), not built: SC-106.
- Decided by: proposed by the assistant, 2027-01-01, docs/axKit/SPEC.md; the maintainer has not decided
- Cost: The user frees some room, or saves to another drive, and saves again.
- Remains: A nearly full disk refuses a save that an overwrite in place would have taken.
- Stated in: docs/axKit/SPEC.md Two things are accepted
- Rules: none

### A window check plays code changed by hand in a snapshot of a commit, and records it under the commit's name (SC-104)

- Who: Any program already running under the user's account; A fault of axKit's own, or of a program under an access layer
- Why: A snapshot in the temporary folder is reused on the word of its marker and of three pages; its code is not compared with the commit. Comparing every file at every reuse would cost the time the snapshot saves, and nothing of the tooling writes there.
- Decided by: the second reading of 2026-12-22, docs/axKit/user-workflows.md
- Cost: None: nothing is raised.
- Remains: A hand, or a program running as the user, that changed a snapshot's code would be believed until the snapshot is made again.
- Stated in: docs/axKit/user-workflows.md WF-6.8
- Rules: none

### A save in place of the old file fails half way and cuts the file (SC-106)

- Who: axKit's own act, as designed
- Why: Where the new file cannot be made beside the old one, flushed or put in its place (the folder takes no new file, the name is too long, another program holds the file so that it can be written and not replaced), the file is written in place, which empties it first; the other choice would be no save at all. It is never done after a failure for lack of room, nor where Windows says that there is not enough room or cannot say how much there is.
- Decided by: the design, docs/axKit/SPEC.md AX-5; the maintainer has not decided
- Cost: None: nothing is raised but the error of the save.
- Remains: A write in place that fails half way, since another program took the room meanwhile or a connection was lost, cuts the file, today. The text stays in the window. That a file is never written in place is a candidate (D-559), not built.
- Stated in: docs/axKit/SPEC.md Two things are accepted
- Rules: none

## Allowed, and heard as it happens

### A program connected through axKit Tools runs a command of a window that only views it, hides or locks it, or that Ctrl+Z undoes (SC-7)

- Who: An AI program with axKit Tools alone
- Why: An assistant that must ask before every move in a window is no help. What runs without a question is a closed list of commands, each judged a view, an undo or harmless, so that an assistant's mistake costs nothing the user cannot see and take back. Each run is said in the window with who ran it, waits while he works there, and a change is not done where he would not hear it.
- Decided by: the user, 2026-11-13, "a single point of control", docs/axKit/mcp.md MC-D22; the lock-down of 2026-12-03, MC-7.0
- Cost: A few words are said at every run, a run waits three seconds after the user's own input in the window in front, and a change in a window behind another program's window is refused.
- Remains: A view, a selection or a bookmark changes without the user's word. A command marked read runs in a window that is not in front too: NVDA does not speak that window's words, so the user gets the notice chime and a flash on the taskbar, and the words are in the window's recent actions, not spoken. An edit is undone only while the window still keeps the step, and a tool's unasked edit in an editor empties the redo side. With the app's control on, a program can also move the focus to a field of a form the window shows, its text selected if it asks: the move is said first with who made it, nothing is typed, checked or pressed, and what the user types next goes into that field. It is allowed so that an assistant can bring the user to the field it means; the user fills and sends the form himself.
- Stated in: docs/axKit/mcp.md MC-7.0, MC-7.5, MC-7.5a, MC-7.8, MC-7.10, MC-D22; docs/axKit/threat-model.md Every command a tool can run
- Rules: SR-7, SR-11, SR-12, SR-14, SR-15

### A program connected through axKit Tools adds an item to one of the user's task lists (SC-8)

- Who: An AI program with axKit Tools alone
- Why: Noting a task for the user is among the plainest things an assistant does for him. An add makes something and never deletes or overwrites, and Ctrl+Z takes it back while the window is open. So with axList's control on it is done, said and logged, never asked; changing and deleting an item through the typed tools are not built.
- Decided by: the design, docs/axKit/mcp.md MC-D11
- Cost: An assistant cannot change or delete a task through the typed tools: it runs a window command, which asks.
- Remains: A program can fill a list with items the user must then remove, and an item's words are whatever the program wrote.
- Stated in: docs/axKit/mcp.md MC-D11
- Rules: SR-36

### The user acts on something an AI wrote: a command in a reply, a plan, an answer of AI help, a reply of a local model (SC-27)

- Who: The user's own slip: a key pressed for something else, a mistake; An AI program that also has a shell
- Why: Reading what an AI wrote is why these windows exist, and axKit can check none of it. So every such place says in plain words who wrote it, that it can be wrong, that axKit checked nothing of it, and that acting on it is the user's own choice. The words come from one place, so that no window forgets them, and axChatLocal runs nothing a reply holds.
- Decided by: the user, 2026-11-13, docs/axKit/SPEC.md AX-11.12
- Cost: The caution is heard with these texts, every time for code and commands.
- Remains: A caution is words. What the user then runs, he runs with his own rights.
- Stated in: docs/axKit/SPEC.md AX-11.12; docs/axChatLocal/SPEC.md CH-6.1, CH-D6
- Rules: SR-40

### The user turns an app's control on while its read is already on, and from then on a program runs that app's commands (SC-80)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: The question is asked where reading is turned on, and it says then whether control comes with it and what control would allow. Turning control on later, while read is on, asks nothing: it is said at once, and the title of every window of the app says read and control from then on. What control then lets a program do is still gated command by command (SC-7, SC-9).
- Decided by: the maintainer, 2026-12-03, the doors per app, docs/axKit/mcp.md MC-6.1, MC-7.2
- Cost: None: one sentence is said, and the title changes.
- Remains: One pick of a menu item, with no question, is what lies between reading and running commands: a slip there is heard once, and after that only in the title.
- Stated in: docs/axKit/mcp.md MC-6.1, MC-7.2
- Rules: SR-1, SR-2

### The user moves Claude Code to a permission mode that asks less, or starts it by his own arguments in the mode that asks nothing (SC-83)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: The modes are Claude Code's own and the user's to choose: axKit names none when it starts Claude Code, so that it never asks less than his own Claude Code would. Next permission mode asks Claude Code for its next mode, never the one that asks nothing unless he started Claude Code with it, and the new mode is announced. The modes and keys that skip the permission checks are never offered by the window.
- Decided by: the design, docs/axChatCloud/SPEC.md FR-2.7, FR-14.4; docs/axChatCloud/stream-mode.md SM-5.4
- Cost: None: the new mode is said, and no question is asked.
- Remains: In a mode that asks less, Claude Code does not ask for what the mode covers, and the window sees nothing of it. A mode set while a permission question waits is taken at once, though that question still waits for its answer. Started by his own arguments in the mode that asks nothing, Claude Code asks nothing, and Next permission mode can then reach that mode again.
- Stated in: docs/axChatCloud/SPEC.md FR-2.7, FR-14.4; docs/axChatCloud/stream-mode.md SM-5.4
- Rules: SR-43

## A confirmation whose yes lasts

### A program connected through axKit Tools reads what the windows of a standard app show (SC-1)

- Who: An AI program with axKit Tools alone
- Why: Letting an AI assistant read the user's windows and help in them is what axKit Tools are for: refused, an assistant could help with nothing it cannot see. Free, any program of the account would read every window from the moment axKit is installed, without the user ever deciding it. So every app's door is closed until the user turns its read on, the question says what that allows, the title of every window says what is open, and the yes lasts until he turns the switch off.
- Decided by: the maintainer, 2026-12-02, per app since 2026-12-03, docs/axKit/mcp.md MC-6.4
- Cost: One question each time an app's read is turned on, and a few more words in every window's title.
- Remains: While an app's read is on, every program of the Windows account reads that app's windows, not only the assistant the user had in mind, and no program is asked about one by one. A read is answered whatever window is in front and is never said: its trace is its line in the log of axKit Tools, and the words of the title say only that reading is on. What a program does with what it read is its own.
- Taken back: By a command of every window: axKit menu, axKit Tools, axKit Tools can read this app, chosen again, or Off for all apps. Neither asks, and each is said.
- Stated in: docs/axKit/mcp.md MC-6.1, MC-6.4, MC-6.6, MC-7.5a; docs/axKit/SPEC.md AX-9.6, AX-11.12
- Rules: SR-1, SR-2, SR-34, SR-110, SR-111
- Confirmation: its words are in docs/axKit/mcp.md MC-6.1; raised in the code by AxKitToolsSetup.AskRead

### A program connected through axKit Tools reads a sensitive app's window (passwords, the clipboard's history, a private conversation), or with the door's Read and control runs its commands (SC-4)

- Who: An AI program with axKit Tools alone; An AI program that also has a shell
- Why: The user may want an assistant's help inside axPass, axClipboard or axChatLocal for one task. These windows show what a program cannot read from his files, so their door is in no file a program could write: it opens only by his answer in that window, is held in that window's memory, and closes when the window hides or closes, when Windows locks, he switches away or the computer goes to sleep, and in axPass at every lock. Decided on 2026-12-24, not built (docs/axKit/SPEC.md AX-11.25): the sensitive apps become the protected apps, whose one list is docs/axKit/trust.json, and a protected app's window answers no program at all, so this door and its question go with the gate of the framework's layer a; axChatLocal stays closed as a sensitive app until it joins axAI, a protected app (2026-12-31). By his answers of the evening of 2026-12-25 and of 2026-12-31, not built, nothing of such an app reaches another asker through its window: while an encrypted database is unlocked, axHelp alone reads it, after the user's master password typed in axHelp, and nothing else does.
- Decided by: the maintainer, 2026-12-02, docs/axKit/road-to-6.md section 4, point 8; docs/axKit/mcp.md MC-4.6
- Cost: The user opens a sensitive window to an assistant each time, and again after every lock, sleep or hide. The actions for all apps never include these three.
- Remains: While the door is open, every program of the account reads that window, and what it read stays with it after the door has closed. The door's question has two yeses: with Read and control a program also runs the window's commands, each said, one that acts outside the window asked first, and those the specification withholds never. In axPass the list's rows give each entry's title and, for every entry selected since the unlock, its user name as well (PW-6.3): the door is the user's own answer in that window, and the rows say what he hears on them.
- Taken back: By a command of that window: Session, Close this window to axKit Tools. The door also closes by itself when the window hides or ends, when Windows locks, the user switches away or the computer goes to sleep, and in axPass at every lock.
- Stated in: docs/axKit/mcp.md MC-4.6; docs/axPass/SPEC.md PW-4.6, PW-6.3; docs/axKit/threat-model.md The model
- Rules: SR-3, SR-4, SR-37
- Confirmation: its words are in docs/axKit/mcp.md MC-4.6; raised in the code by AxKitToolsSetup.OpenThisWindow

### The user answers a permission question of Claude Code's with Claude Code's own lasting yes, and Claude Code asks no more for what that yes covers (SC-20)

- Who: An AI program that also has a shell
- Why: The lasting yes is Claude Code's own, kept by Claude Code: a second list of axKit's on the disk would be an unseen list of what Claude may do. So the window only gives Claude Code's suggestion back unchanged, says in one plain sentence how far that yes reaches or that axKit cannot tell, and does not offer it at all when any one suggestion is of a kind or a place it does not know.
- Decided by: the design, docs/axChatCloud/stream-mode.md SM-7.4
- Cost: A suggestion of an unknown kind costs Claude Code's own lasting yes of the whole question.
- Remains: From then on Claude Code does not ask and the window sees nothing, for a place in axKit's own folders too. The yes is Claude Code's, and is taken back in Claude Code, not in axKit.
- Taken back: In Claude Code, never in axKit: the yes is kept by Claude Code where its answer's label says, the session or a settings file such as the folder's, and is taken back there.
- Stated in: docs/axChatCloud/stream-mode.md SM-7.4; docs/axChatCloud/SPEC.md FR-14.6
- Rules: SR-42
- Confirmation: its words are in docs/axChatCloud/stream-mode.md SM-7.4; raised in the code by MainForm.StreamAsked

### The user gives a yes that lasts the session for a tool of Claude's, and the window then answers yes by itself to every question that yes covers (SC-21)

- Who: An AI program that also has a shell
- Why: Where Claude Code offers no lasting yes of its own, a hook's question above all, every call would be asked again and Claude could not work through a longer task. The maintainer asked for a yes that lasts the session on every question, a sensitive one included, behind words that say it is extra sensitive. It is kept in the window's memory alone, written nowhere, each use of it is written into the conversation and said, and it ends with Claude Code's process or at the user's command to forget it.
- Decided by: the maintainer, 2026-12-18, docs/axChatCloud/SPEC.md FR-14.6
- Cost: The question is marked extra sensitive, and each call allowed this way is said unless the user switched the saying off.
- Remains: The yes covers every use of the tool, wider than Claude Code's own rules would be, and a hook that gives one reason for all it guards is silenced for that tool. A call that names a place in axKit's own folders is still asked, but only by the path as written: a shell's command is not read, since no reading of a shell's line would be honest, so a yes for the shell tool lets a shell command write there too.
- Taken back: By a command of the window: Claude Code, Forget this session's remembered answers. It is also forgotten when Claude Code stops or is started again.
- Stated in: docs/axChatCloud/SPEC.md FR-14.6; docs/axKit/SPEC.md AX-11.12
- Rules: SR-42, SR-103
- Confirmation: its words are in docs/axChatCloud/SPEC.md FR-14.6; raised in the code by MainForm.StreamAsked

### The user gives full permission in a folder, and every permission question Claude Code asks there is answered yes without being shown (SC-22)

- Who: An AI program that also has a shell
- Why: The maintainer wants Claude to be able to work in a folder while he is away. A yes nobody hears is a permission nobody sees, so it is one agreement per folder, asked behind the extra sensitive words with No first, said at every start there and held in the status bar, each call it allows written into the conversation and said; and no AI assistant can switch it on or answer for the user.
- Decided by: the maintainer, 2026-12-18, docs/axChatCloud/SPEC.md FR-14.7
- Cost: One extra sensitive question per folder, the words "full permission on" in the status bar, and a sentence at every start of Claude Code there.
- Remains: While it is on, a hook's or a setting's question no longer reaches the user: only what a hook or a setting refuses still holds. A call that names a place in axKit's own folders is still asked here too, but only by the path as written: a shell's command is not read, since no reading of a shell's line would be honest. The agreement lies in the consent file, which is plain data: a shell command allowed unasked, or any program running as the user, can write it, and one written so counts from the next start of Claude Code in the folder, where the window says that full permission is on.
- Taken back: By a command of the window: Claude Code, Full permission in this folder, chosen again, which withdraws the yes from the consent file; forgetting the folder's trust takes it back too, and so does taking the agreement out of the file.
- Stated in: docs/axChatCloud/SPEC.md FR-14.7; docs/axKit/SPEC.md AX-11.12
- Rules: SR-22, SR-103
- Confirmation: its words are in docs/axChatCloud/SPEC.md FR-14.7; raised in the code by MainForm.ToggleFullPermission

### Claude Code starts in a folder that came from elsewhere and holds files it obeys: settings, hooks, MCP servers (SC-23)

- Who: An AI program that also has a shell; A workflow, a script or a file someone else gave the user
- Why: Claude Code started over its stream does not ask before it works in a folder, and a folder from elsewhere can hold files that name programs to start. Refusing every new folder would leave the window of no use. So the window asks once per folder before Claude Code first starts there, Enter and Escape are no, the yes is a button of its own, and the trust can be taken back.
- Decided by: the maintainer's decision CC-D5, docs/axChatCloud/stream-mode.md SM-7.1
- Cost: One question per new folder.
- Remains: The question names the folder, not what its files say, and the yes is for the folder, whatever its files hold then or later. After it, Claude Code obeys them.
- Taken back: By a command of the window, the one take-back inside a window that the agreements have: Claude Code, Forget this folder's trust.
- Stated in: docs/axChatCloud/stream-mode.md SM-7.1; docs/axKit/SPEC.md AX-11.5a, AX-11.15
- Rules: SR-54
- Confirmation: its words are in docs/axChatCloud/stream-mode.md SM-7.1; raised in the code by MainForm.AskStreamTrust

### AI help sends what a window shows to Claude Code, and through it to Anthropic's service (SC-25)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: Asking about what is on the screen is the point of AI help. Before its first use the consent notice says what it is and whose terms apply, its box unchecked, and a Not now leaves it off. A sensitive app gives it nothing of what its window holds: its recent actions in fixed words alone, no line of its log, no picture of its window, and in axChatLocal AI help is refused.
- Decided by: the design, docs/axKit/ai-help.md AH-1.2; docs/axKit/threat-model.md The model
- Cost: One reminder with a check box before the first question.
- Remains: After the yes, every question of AI help carries what the standard window in front gathered for it, and what Anthropic's service does with that is under its maker's terms.
- Taken back: Only by the file: the agreement goes when consent.json is edited or deleted, and no window takes it back. AI help itself has its switch, which turns it off.
- Stated in: docs/axKit/ai-help.md AH-1.2; docs/axKit/SPEC.md AX-11.15; docs/axKit/threat-model.md The model
- Rules: SR-60, SR-87, SR-91
- Confirmation: its words are in docs/axKit/SPEC.md AX-11.4; raised in the code by AxKitForm.HasConsent

### axHelp starts its conversation in a folder whose files can make Claude Code run something by itself (SC-26)

- Who: An AI program that also has a shell; A workflow, a script or a file someone else gave the user
- Why: A folder's settings, skills, agents and commands can make Claude Code start programs, and the user should know before a conversation starts there. So the files there that he has not accepted are named in a notice, Cancel the answer to Enter and Escape; the yes holds for those files as they are, and any of them changed, added or removed is asked about again.
- Decided by: the maintainer's requirement, docs/axKit/ai-help.md AH-7.8
- Cost: A question when such a file is new or changed.
- Remains: The notice names the files: reading what they say is the user's own. The limits SECURITY.md states: CLAUDE.md is not on the list of files asked about; a settings member other than hooks that names a command is not checked; and an axChatCloud window the user starts in that folder himself is left to Claude Code's own trust question.
- Taken back: Only by the file: no window takes this agreement back, and it goes when consent.json is edited or deleted. A file changed, added or removed asks again by itself.
- Stated in: docs/axKit/ai-help.md AH-7.8; docs/axKit/SPEC.md AX-11.5a; SECURITY.md AH-7.8
- Rules: SR-61
- Confirmation: its words are in docs/axKit/ai-help.md AH-7.8; raised in the code by HelpForm.AskAboutFiles

### A settings file that a program wrote names a shell's command line or an MCP server, and axKit would start it (SC-29)

- Who: Any program already running under the user's account; An AI program that also has a shell
- Why: A settings file is plain data: what it says is used, whoever wrote it, and no file is sealed, since a seal refused the user's own edits and backups and stopped nothing that runs as him. What stands before the start is one question at the first start of each command line or server, by the whole of what would run: another line asks again, and an agreement that does not read is asked again.
- Decided by: the maintainer, 2026-12-02, docs/axKit/SPEC.md AX-11.13; docs/axKit/threat-model.md The model
- Cost: One reminder for each shell, command line or server, and again when its definition changes.
- Remains: The same program can write the agreement into the consent file, which is plain data too. The question guards against a file from elsewhere and against a slip, not against code running as the user.
- Taken back: Only by the file: the agreement goes when consent.json is edited or deleted, and no window takes it back.
- Stated in: docs/axKit/threat-model.md The model; docs/axKit/SPEC.md AX-11.5; docs/axTerminal/SPEC.md AT-1.6b; docs/axMCP/SPEC.md MP-2.1a
- Rules: SR-53, SR-80, SR-118
- Confirmation: its words are in docs/axKit/SPEC.md AX-11.4; raised in the code by AxKitForm.HasConsent

### axKit installs an outside program at the user's Install it now: winget's package by its exact id, or Claude Code by its maker's install script (SC-33)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: An access layer is of no use without its program, and Install it now spares the user a web page and an installer's window. Before an installer runs, the notice names the program and says whose terms apply, its box unchecked; its yes is kept as the agreement for that program, so that the connection asks nothing more. The program comes from Windows' own winget, by its exact id from winget's own source, or, for Claude Code, from its maker's install script read from claude.ai; and a test run that is not live runs no installer.
- Decided by: the design, docs/axKit/SPEC.md AX-2.9
- Cost: One notice with a check box before a program is first installed.
- Remains: winget's packages are trusted on winget's own check, and Claude Code's installer on TLS to its maker alone: the script is fetched unpinned and run with the execution policy bypassed, so what the maker serves at that moment runs.
- Taken back: Only by the file: the agreement goes when consent.json is edited or deleted, and no window takes it back.
- Stated in: docs/axKit/SPEC.md AX-2.9, AX-11.5; docs/axKit/threat-model.md The updater and the installers
- Rules: SR-48, SR-69
- Confirmation: its words are in docs/axKit/SPEC.md AX-2.9; raised in the code by ProgramInstaller.InstallProgram

### An action of a task list that came from elsewhere runs a program on the selected item (SC-40)

- Who: A workflow, a script or a file someone else gave the user; An AI program that also has a shell
- Why: Its actions are what make a list a tool, and a list's file can come from a shared folder, a clone or an AI that wrote it. So an action that runs a program is asked about before its first run and again after any change to it, with the AI caution first and Cancel the default, a run asked for through axKit Tools is asked every time, and the program is never found in the list's own folder or off a drive of this computer.
- Decided by: the maintainer, 2026-11-21, docs/axList/SPEC.md TK-7a.1a
- Cost: A question at an action's first run and after every change to it.
- Remains: After the yes the action runs unasked at each press until its text changes. The question shows the action: judging the program it names is the user's own, and a program found on the search path is whichever one the search path of his session gives. The yes is a mark of the action, never of an item's values: a value can have been written by an AI assistant through axKit Tools, and one that begins with a dash reaches the program as an option.
- Taken back: Only by the file: the agreement goes when consent.json is edited or deleted, and no window takes it back. A change to the action in the list's file asks again by itself.
- Stated in: docs/axList/SPEC.md TK-7a.1a, TK-7a.3; docs/axKit/SPEC.md AX-11.5a; SECURITY.md The actions of an axList list
- Rules: SR-62, SR-63, SR-64, SR-66
- Confirmation: its words are in docs/axList/SPEC.md TK-7a.3; raised in the code by TaskForm.StartRun

### A report the user writes leaves the computer for a repository on GitHub (SC-55)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: Reports are how a fault reaches the maintainer from the window it happened in. The sending token ships in every copy and can read every issue of the reports repository, so a report's content must be unreadable there: each report is saved first and sealed on the user's computer for the maintainer's key, and nothing is ever sent plain. Before the first send the consent notice says where a report goes and who may process it; after that a report leaves only by the user's own act, Send in the report form or opening Your reports. In release 6 each report that waited is sent by the user's own Send of it, never with another (D-283).
- Decided by: the design, docs/axKit/reports.md RP-6.6
- Cost: One notice with a check box before the first report. A report the seal fails on is not sent.
- Remains: In the clear go the install's random id, axKit's version, the report's kind, the time it was sent and about how long the report is, and GitHub sees when and from which network address it was sent. With the box for more detail checked, the report carries the fuller form: the window's title, the names of the control and of a list's item, and the log's last lines, each redacted. The saved copy stays plain on the user's disk until he removes it. The maintainer may process reports with tools of his choice, AI assistants among them, and may quote or summarise a report in axKit's public repository, without anything that identifies the user. In the plain form an error's message can still name something of the user's where it stands without quotes and without a path; the form shows it before Send.
- Taken back: Only by the file: the agreement goes when consent.json is edited or deleted, and no window takes it back.
- Stated in: docs/axKit/reports.md RP-6.6, RP-6.7; docs/axKit/threat-model.md The report sender; docs/axKit/SPEC.md AX-11.11
- Rules: SR-97, SR-100, SR-101, SR-126
- Confirmation: its words are in docs/axKit/reports.md RP-6.6; raised in the code by ReportFlow.SendReports

### Add axKit to Claude Code runs Claude Code's program and writes axKit as a server into Claude Code's own file of the user's, for every folder (SC-82)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: A Claude Code session outside axKit's windows can use axKit Tools only when Claude Code knows the server. The command runs Claude Code's own program, so the reminder for Claude Code comes first, asked once for the bundle. In the question that turns reading on, Turn on only is the default and Turn on and add to Claude Code is a button of its own, since a default never does the larger thing; and it never runs in a test run.
- Decided by: the design, docs/axKit/mcp.md MC-6.8; docs/axKit/SPEC.md AX-11.5, AX-11.15
- Cost: One reminder before the first time, for the whole bundle.
- Remains: The entry is user-wide: every Claude Code session of the user's, in any folder, has the server from then on. The doors are still what it meets: with every app's read off it is refused.
- Taken back: The agreement only by the file: it goes when consent.json is edited or deleted. The entry itself is in Claude Code's own file of the user's: the documents name no command of axKit that takes it out.
- Stated in: docs/axKit/mcp.md MC-6.8, MC-6.1; docs/axKit/SPEC.md AX-11.5
- Rules: SR-10, SR-69
- Confirmation: its words are in docs/axKit/SPEC.md AX-11.4, AX-11.5; raised in the code by AxKitToolsSetup.AddToClaudeCode

### An access layer connects for the first time to the program under it: Claude Code, a shell that comes with Windows or is installed, KeePassXC (SC-88)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: An access layer only shows and passes on the work of a program that is not part of axKit, under its maker's terms. Before the first connection a plain reminder says so, with one check box, unchecked, and Not now on Escape; the user asked for a reminder, not a contract. It is asked once per access layer and program and never again, updates included.
- Decided by: the user's ask, 2026-10-31, docs/axKit/SPEC.md AX-11.4, AX-11.5
- Cost: One reminder with a check box per access layer and program, and for axTerminal one per shell.
- Remains: After the yes the program starts at every later start with no question, and does what it does with the user's rights. The agreements for Git Bash and PowerShell 7 name the program, not its path (SC-31). The consent file is plain data: an agreement it holds counts, whoever wrote it.
- Taken back: Only by the file: the agreement goes when consent.json is edited or deleted, and no window takes it back; About, Licence lists what was agreed.
- Stated in: docs/axKit/SPEC.md AX-11.4, AX-11.5, AX-11.8
- Rules: SR-118
- Confirmation: its words are in docs/axKit/SPEC.md AX-11.4; raised in the code by AxKitForm.HasConsent

## A confirmation every time

### A program connected through axKit Tools opens an app that runs a program, or any app on a file or folder it names (SC-3)

- Who: An AI program with axKit Tools alone
- Why: An access layer starts a shell, Claude Code or KeePassXC's tool, and an app on a path reads or runs what is there: an assistant often needs exactly that to help. Free, a program could start a shell in a folder of its choosing or open a file that runs. So each such opening is asked in a window, with the AI caution, the full path shown with nothing hidden in it, and No first.
- Decided by: the maintainer, 2026-11-24, "Yes, asked each time", docs/axKit/mcp.md MC-6.5a
- Cost: A question at every such opening. A file behind a link or on a share is opened by the user himself.
- Remains: After the user's yes the app opens there and does what it does on that path: the question shows the path, not what the file holds.
- Stated in: docs/axKit/mcp.md MC-6.5, MC-6.5a; docs/axKit/SPEC.md AX-11.12
- Rules: SR-6, SR-40, SR-105, SR-114
- Confirmation: its words are in docs/axKit/mcp.md MC-6.5a; raised in the code by AxKitForm.McpAskToOpen

### A program connected through axKit Tools runs a command that acts outside the window: it saves a file, starts a program, sends text to a shell or to Claude Code, reaches the network or uses the clipboard (SC-9)

- Who: An AI program with axKit Tools alone
- Why: Refused, an assistant could finish nothing for the user. Free, it could do through axKit, with all his rights, what its own permission checks refused. So each such command asks him first, in a list that starts on Explain, with the AI caution and exactly what would be sent, and nothing runs when that, or the selection, changed before his yes.
- Decided by: the user, 2026-11-13, docs/axKit/SPEC.md AX-11.12 and docs/axKit/mcp.md MC-D22; the lock-down of 2026-12-03, MC-7.0
- Cost: A question at every such command, answered by moving to an answer and pressing Enter: no letter answers it.
- Remains: After the user's yes the command runs with his rights and does what it does: the question shows what is sent, never what a shell or Claude Code then makes of it. In axTerminal a send he allowed can answer a program's question that the guess from the cursor's row missed.
- Stated in: docs/axKit/mcp.md MC-7.0, MC-7.3, MC-7.3a, MC-7.9; docs/axKit/SPEC.md AX-11.12
- Rules: SR-7, SR-8, SR-9, SR-39, SR-40, SR-41, SR-112, SR-114
- Confirmation: its words are in docs/axKit/mcp.md MC-7.3; raised in the code by AxKitForm.AskToRunMcp

### Claude, in an axChatCloud window, asks to use a tool: to change a file, run a command or fetch an address (SC-19)

- Who: An AI program that also has a shell
- Why: Claude Code's question is the user's consent to what Claude does, and axKit is a direct broker between the two: the question is passed on as Claude Code asks it. Each one says who asks and that it can be wrong, starts on No, shows hidden characters written out, and a question the window cannot read is answered no. The window names no permission mode of its own, so it asks no less than the user's own Claude Code would.
- Decided by: the user, 2026-11-13, docs/axKit/SPEC.md AX-11.12; the design, docs/axChatCloud/stream-mode.md SM-7
- Cost: A question at each tool call that Claude Code's own settings do not already allow.
- Remains: After a yes, Claude Code does the call with the user's rights, and axKit has checked nothing of it. What the user's own Claude Code settings already allow is never asked, and the window sees nothing of it. A permission mode the user chose (SC-83) makes Claude Code ask less, or nothing where he started it so by his own arguments.
- Stated in: docs/axChatCloud/stream-mode.md SM-5.4, SM-7.3, SM-7.4, SM-7.6; docs/axKit/SPEC.md AX-11.12
- Rules: SR-40, SR-41, SR-42, SR-43, SR-114
- Confirmation: its words are in docs/axChatCloud/stream-mode.md SM-7.4; raised in the code by MainForm.StreamAsked

### axKit installs an update: a downloaded program replaces the one the user runs (SC-35)

- Who: The user's own slip: a key pressed for something else, a mistake; A fault of axKit's own, or of a program under an access layer
- Why: The updater runs what it downloads as the user, so a zip from anyone but the maintainer, or an older signed one offered as new, must never be run. The notice starts on Later, so that one Enter never installs. An update is installed only when the release key's signature over the downloaded zip checks, before anything of it is extracted, only as the version named and newer than the one running, and downloaded afresh every time from this repository's release address.
- Decided by: the maintainer, 2026-12-22, "Yes, start on the other answer", docs/axKit/SPEC.md AX-3.1; the signature, AX-3.4
- Cost: The update notice while a newer release is offered. A release without its signature is not installed.
- Remains: The signature says the zip is the maintainer's release, not that the release is free of faults. install.cmd downloaded alone checks the signature and not the version, so an older signed zip offered under the newest release's name is installed by it.
- Stated in: docs/axKit/SPEC.md AX-3.1, AX-3.4, AX-11.7; docs/axKit/threat-model.md The updater and the installers
- Rules: SR-49, SR-50, SR-51
- Confirmation: its words are in docs/axKit/SPEC.md AX-3.1; raised in the code by UpdateFlow.ShowUpdateNotice

### axChatLocal downloads a model's file from Hugging Face (SC-36)

- Who: The user's own slip: a key pressed for something else, a mistake; A fault of axKit's own, or of a program under an access layer
- Why: A model on the user's own computer is what keeps the chat local. A model file is read by llama.cpp's parser, so a file changed on the way or offered by another host could attack it, and a download unasked would reach the network unasked. So it runs only at the user's Download the model and his yes to its question, every time, over HTTPS from Hugging Face's hosts alone, and the file is kept only when its length and SHA-256 match the pin in the code.
- Decided by: the design, docs/axChatLocal/SPEC.md CH-10.4a
- Cost: A question before each download. Only the one pinned model is downloaded by axKit; another model the user downloads himself.
- Remains: Hugging Face receives the request. The pin says the file is the one named in the code, not that what the model replies is right.
- Stated in: docs/axChatLocal/SPEC.md CH-10.4a; docs/axKit/SPEC.md AX-11.11
- Rules: SR-18, SR-52
- Confirmation: its words are in docs/axChatLocal/SPEC.md CH-10.4a; raised in the code by ChatForm.AskDownload

### A command runs with administrator rights to add a Windows Firewall rule for axChatLocal's server program (SC-37)

- Who: The user's own slip: a key pressed for something else, a mistake; Any program already running under the user's account
- Why: The rule is what keeps the server program itself off the network. Its command runs with administrator rights, and the program's path is a value a settings file holds. So it runs only at the user's Add the rule now, in a notice that shows the exact command, through Windows' own PowerShell by its full path, only for llama-server.exe on a drive of this computer, and Windows asks the user first as its own settings have it.
- Decided by: the maintainer, 2026-12-02 and 2026-12-15, docs/axChatLocal/SPEC.md CH-10.6
- Cost: The notice with the command, and Windows' own question.
- Remains: Where User Account Control is off, or axKit already runs as administrator, Windows asks nothing. The rule is the whole computer's, kept with the program's whole path and readable by every account. Without the rule the server program can go to the network.
- Stated in: docs/axChatLocal/SPEC.md CH-10.6; docs/axKit/threat-model.md axChatLocal
- Rules: SR-79
- Confirmation: its words are in docs/axChatLocal/SPEC.md CH-10.6; raised in the code by ChatForm.ShowFirewallRule

### A workflow the user was handed runs command lines on his computer (SC-42)

- Who: A workflow, a script or a file someone else gave the user
- Why: A run step is what lets a workflow set up what it then checks. Its command runs through Windows' cmd.exe on the user's own desktop, with his files and rights, which the run's own desktop does not cover. So from the window a workflow with a run step plays only after a notice has named each command line as it will really run, Cancel the default, so that Enter and Escape both decline.
- Decided by: the design, docs/axWorkflow/SPEC.md AU-D11 (taken by the assistant at review, 2026-11-11, for the user to confirm)
- Cost: One notice at each run of a workflow that has a run step.
- Remains: The notice is a guard against a slip, not a check of a workflow from someone else. The command line's runner (tools/AxAutomate) runs its scripts as they are, without the question.
- Stated in: docs/axWorkflow/SPEC.md AU-D11, AU-6b.8
- Rules: SR-45
- Confirmation: its words are in docs/axWorkflow/SPEC.md AU-D11; raised in the code by AutomateForm.CommandsAllowed

### The user deletes a file or a folder in axFile by a key pressed for something else (SC-60)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: Delete is one key in a list of files. So the question says in plain words where the entries go: to the Recycle Bin, or, where the bin may not or cannot take them, perhaps or surely for good. A delete that the bin holds is a step Ctrl+Z brings back, and Cancel is the default of every question but the bin's, where Delete has to be chosen.
- Decided by: the design, docs/axFile/SPEC.md AF-4.3
- Cost: A question at every delete.
- Remains: Where the Recycle Bin takes the entries, the question starts on Delete, so one Enter after the Delete key deletes them into the bin (FileOperations.CancelIsDefault). Where the bin cannot take an entry and the user chooses Delete, it is deleted for good. Not read for the question: the policy that caps the bin's size.
- Stated in: docs/axFile/SPEC.md AF-4.3
- Rules: none
- Confirmation: its words are in docs/axFile/SPEC.md AF-4.3; raised in the code by FileForm.Delete

### Claude, in plan mode, asks to carry out its plan, and a yes also sets the mode the work goes on in (SC-84)

- Who: An AI program that also has a shell
- Why: A plan is what an AI wrote for the user to act on, and approving it lets Claude start changing things. So Claude Code's question is asked in the window as an approval, with the caution heard every time and then the plan; running is never where the list starts, its first answer is No, keep planning, and Escape is no. A plan is never answered by a yes for the session or by full permission.
- Decided by: the user, 2026-11-13, docs/axKit/SPEC.md AX-11.12; the design, docs/axChatCloud/stream-mode.md SM-7.7
- Cost: A question at every plan.
- Remains: A yes lets the call run and sets the mode in the answer itself: Yes, and manually approve edits, or Yes, and use auto mode, in which Claude Code asks less from then on. axKit has checked nothing of the plan.
- Stated in: docs/axChatCloud/stream-mode.md SM-7.7; docs/axChatCloud/SPEC.md FR-14.6, FR-14.7
- Rules: SR-40, SR-41, SR-103
- Confirmation: its words are in docs/axChatCloud/stream-mode.md SM-7.7; raised in the code by MainForm.StreamAsked

## Refused at axKit's doors; what still passes is under Remains

### A program starts a sensitive app, or brings its window up at a moment of its choosing and asks the user to unlock it (SC-5)

- Who: An AI program with axKit Tools alone; A workflow, a script or a file someone else gave the user
- Why: Opening axPass or axClipboard is the first step to reading them, and a yes to a window command names a command and a file, not that a password window opens. Nothing is lost by refusing: the user opens these apps himself. So no tool opens one, no menu item that opens one is offered to a tool, no file of one is handed to Windows in a run through the tools, and a workflow that names one cannot run. Asked again on 2026-12-24, after the security review of the permissions, and kept as written: the sensitive apps become the protected apps, whose one list is docs/axKit/trust.json (docs/axKit/SPEC.md AX-11.25, decided, not built), and no program starts one or hands it a file; the confirmation decided that morning is taken back.
- Decided by: the design, docs/axKit/mcp.md MC-4.6; for a workflow, docs/axWorkflow/SPEC.md AU-6b.10
- Cost: An assistant or a workflow cannot start axPass, axClipboard or axChatLocal, nor open a password database with whatever program Windows has for it, even after the user's yes to the command.
- Remains: A workflow can still cause a sensitive app to start: the reading before a run does not catch every way (a run step hands its text to cmd.exe, a key or a command in a standard window opens an app no line names), and what a program the workflow starts opens, by a run step's command line or a command typed into the run's axTerminal, is outside both holds. Such a window takes no step of the run and is read by none, but it is up, and by a run step on the user's own desktop. The command line's check runs hold neither. A program running as the user outside axKit Tools starts any app as he does: that is outside the threat model.
- Stated in: docs/axKit/mcp.md MC-4.6; docs/axWorkflow/SPEC.md AU-6b.10; SECURITY.md AU-6b.10
- Rules: SR-5, SR-67

### A program reads through axKit Tools a password in a hidden field, the message the user is typing, or a question meant for him alone (SC-6)

- Who: An AI program with axKit Tools alone
- Why: A window's text is what the tools read: a typed password, a half-written message and the words of a question about the program's own request would go with it. An assistant loses little, since it still reads the names of these controls. So a hidden field reads as protected, a notice withheld from the tools gives its title alone, and a text field that is not the window's text for the tools gives its name, never its text.
- Decided by: the design, docs/axKit/mcp.md MC-4.3, MC-6.5, MC-7.3a
- Cost: An assistant cannot read a withheld notice, the message being typed or a console's command line, and learns what became of its request from the run's answer alone.
- Remains: Once a message is sent, or a text stands in the window, a program reads it like anything else the window shows while the app's read is on.
- Stated in: docs/axKit/mcp.md MC-4.3, MC-6.5, MC-7.3a; docs/axKit/SPEC.md AX-11.5a
- Rules: SR-81, SR-106, SR-107

### A command that runs for a program without a question turns out to write a file, start a program, reach the network, touch the clipboard or send text to a program (SC-10)

- Who: An AI program with axKit Tools alone; A fault of axKit's own, or of a program under an access layer
- Why: The gate judges a command by its mark, and a mark can be wrong. So under the gate, in every run the user was not asked about, doors refuse each of these acts, but for a closed list of writes named with their reasons. The two layers are there on purpose: a command marked wrong is still held.
- Decided by: the lock-down of 2026-12-03, docs/axKit/mcp.md MC-7.0
- Cost: None the user meets: a command marked wrong fails for an assistant instead of acting.
- Remains: Inside such a run still pass: an item's edit that Ctrl+Z undoes, an added task, the logs, a window's place, the start of an axKit app that runs no program, and three fixed messages of axMCP to a server.
- Stated in: docs/axKit/mcp.md MC-7.0; docs/axKit/threat-model.md Every command a tool can run
- Rules: SR-16, SR-17, SR-18, SR-19, SR-20, SR-113

### The user's yes to a program's request lands on something he did not hear: the text changed, the selection moved, or a hidden character stood in what was shown (SC-11)

- Who: An AI program with axKit Tools alone
- Why: A yes means something only for what the question showed. So what would be sent is compared again at the yes, the selection must still be the one the question named, the door is read again, hidden and reordering characters are written out, and a command whose question could not show what goes is never offered to a tool at all.
- Decided by: the design, docs/axKit/mcp.md MC-7.3a; docs/axKit/SPEC.md AX-6.4
- Cost: When the field or the selection changes while a question waits, the run is refused and the assistant asks again. An assistant cannot paste, put a template in, run a workflow or open an entry's address.
- Remains: The question shows what goes, whole. Whether the user reads it before he answers is his own.
- Stated in: docs/axKit/mcp.md MC-7.3, MC-7.3a; docs/axKit/SPEC.md AX-6.4
- Rules: SR-8, SR-9, SR-108, SR-111, SR-114, SR-121

### A question a program raised is answered by a key meant for something else, or the program asks again and again until a yes slips out (SC-12)

- Who: An AI program with axKit Tools alone; The user's own slip: a key pressed for something else, a mistake
- Why: An Enter meant for the message being typed must never approve a file or a command unheard. So a question that appears by itself holds its answering keys for a moment, no typed letter answers a program's question, running is never where its list starts, a no buys a minute of quiet in that window, no command runs for a program while he types there, and at most three requests wait in axChatCloud. Decided on 2026-12-23 and 2026-12-24, not built (docs/axKit/SPEC.md AX-11.19, AX-11.20): the hold goes, since no key is to be held back for a time; a program's alert starts on a deny, is answered by Enter pressed twice and waits for the user's pause, at most three wait in any window, and the alert of the most dangerous class of acts, the grave alert, starts on allow and is answered, to allow or to deny, only by a gesture of its own, Shift held and two Enters or four Enters: a plain Enter, Ctrl+Enter, one Shift+Enter and a number answer nothing there, and Shift+Escape closes it with nothing allowed. The maintainer chose that start for the grave class alone, so that an unfamiliar gesture makes the user reflect before any answer.
- Decided by: the user, 2026-11-13, docs/axKit/SPEC.md AX-11.12; the design, AX-6.4 and docs/axKit/mcp.md MC-7.3
- Cost: A question that arrives by itself ignores keys for a moment, the user moves to the yes before he presses Enter, and in a list that arrived by itself the first Enter only charges the answer and says it: the second Enter, a new press, answers. A refused assistant waits a minute.
- Remains: A user who answers yes to be rid of the questions has still answered yes.
- Stated in: docs/axKit/SPEC.md AX-6.4, AX-11.12; docs/axKit/mcp.md MC-7.3, MC-7.8
- Rules: SR-12, SR-13, SR-38, SR-39, SR-41, SR-109, SR-122

### A program changes through axKit Tools a setting of axKit, its own permission, or one of the user's agreements (SC-13)

- Who: An AI program with axKit Tools alone
- Why: Settings decide what axKit later runs and lets through, the switches' file is the permission, and the consent file holds every yes: a yes to one command is no yes to change them. An assistant needs none of it to help. So the Options, Window and axKit menus, the palette and every check item are never a tool's, no setting is written in any run but a window's place, and axKit's own folders are reached by no path, nor read through a window that holds a file of them. Decided on 2026-12-24, not built (docs/axKit/SPEC.md AX-11.18, AX-11.21): no program changes a permission, in any window or scope; under the permission Change settings a program may ask to change an app's own setting by its name, each time, never one marked as trust or one that names a server, an address, a program's path or a command line; the one exception for a permission is an axHelp proved to be axKit's own. It does not turn Ask on itself: it may only request it of the user, as it requests each change of a permission, a grave alert answered by its own gesture. A workflow, locked or not, requests no change of a permission (2026-12-31, docs/axKit/apps-of-7.md rule 4; docs/axKit/SPEC.md AX-11.21).
- Decided by: the lock-down of 2026-12-03, docs/axKit/mcp.md MC-7.0
- Cost: An assistant cannot change an option or open axKit's settings or logs, even with the user's yes, and cannot read a window while it holds a file of axKit's own folders.
- Remains: A program with a shell writes the same files directly, which is outside the threat model. What mcp.md MC-7.0a names as left: a place reached through a junction or a symbolic link is not seen as written, so the title says the switches there and what the window says is kept until the next request, which is refused; a request judged before the window came to such a place can hand over what was said there in that moment, and a read answered before the window came there is not taken back; a window on a place the user himself opened through a share of this computer or under a hard link serves the tools as any window does, each read and write then judged by the rules for paths; and axTerminal's place is the folder its prompt tells, so a shell that tells none is held at the folder it last told.
- Stated in: docs/axKit/mcp.md MC-7.0, MC-7.0a; docs/axKit/threat-model.md axKit Tools
- Rules: SR-10, SR-21, SR-24, SR-28

### A program reaches through axKit Tools a file that steers another program (Claude Code's instructions and settings, git's settings), or a refused place under another spelling, through a link or on a share (SC-14)

- Who: An AI program with axKit Tools alone
- Why: Written through axKit, these files would give an assistant standing instructions and tools the user never approved, or have git run its program at his next commit; and opening a share can hand over his sign-in. So a path is judged where it opens, in every run, a place that cannot be judged is refused, and a window that a run started judges its paths again before it opens anything. Decided on 2026-12-24, not built (docs/axKit/SPEC.md AX-11.22): only axKit's own program files stay guarded beyond the permissions, and the files of Claude Code and git become ordinary files under them, a loss nothing brings back being a confirmation; the refused places stay refused. Asked again the same day, after the security review, and kept, its implication heard: a program that may write files through axKit can then change what Claude Code, git, a shell or the screen reader runs at its next start, and the permissions do not hold against that. Such a write asks each time unless the box Write without asking is ticked, and that box is given for the session alone and never stored.
- Decided by: the lock-down of 2026-12-03, docs/axKit/mcp.md MC-7.0, MC-7.0a
- Cost: An assistant cannot open or change Claude Code's rule files, git's files, or a file on a share or by an unusual spelling: the user opens them himself.
- Remains: An assistant with file tools of its own writes these files without axKit. axKit only does not become the way. Once the decision of 2026-12-24 is built: a program the user gave Send to my apps writes these files through axKit after his yes to each write, or with no question while Write without asking is ticked, which lasts for that session alone.
- Stated in: docs/axKit/mcp.md MC-7.0, MC-7.0a
- Rules: SR-23, SR-25, SR-26, SR-27, SR-29

### A program answers through axKit Tools a question that another program asked the user, or types into a field it did not open (SC-15)

- Who: An AI program with axKit Tools alone
- Why: Claude Code's permission question is the user's consent to what Claude does: an assistant that answered it through axKit would grant itself what its own checks asked for. So no tool answers a question a window asks the user, a run's text goes only into the field its own command opened and never into one that hides what is typed, and the field tool moves the focus and types nothing. Asked again on 2026-12-24, after the security review of the permissions, and kept as written (docs/axKit/SPEC.md AX-11.21): no permission lets a program answer what the program under a window asks, and the permission decided that morning is taken away.
- Decided by: the lock-down of 2026-12-03, docs/axKit/mcp.md MC-7.0; the design, MC-7.9, MC-7.10
- Cost: The user answers every question of Claude Code's himself. An assistant cannot fill in a form or type a password.
- Remains: In axTerminal, whether a program under the window waits on a question is a guess from the cursor's row: after the user's yes to a send, that send can answer a question the guess missed.
- Stated in: docs/axKit/mcp.md MC-7.0, MC-7.9, MC-7.10; docs/axKit/threat-model.md axTerminal and the console pieces
- Rules: SR-22, SR-112

### Another Windows account, a sandboxed program or the network talks to axKit's windows, stands in for one, or holds a window's pipe so that nothing else is served (SC-16)

- Who: Another Windows account, someone with the disk, or the network
- Why: A pipe's name is free for anyone to make, so another account or a sandboxed program could make a pipe of a window's name first. Each pipe of axKit's is open to this account alone and never the network, a client connects only to a pipe this account owns that is not below Medium integrity, a request is bounded in size and in time, and the automation channel of a test run answers only a client that proves its run's secret.
- Decided by: the maintainer, 2026-12-02, docs/axKit/SPEC.md AX-11.13
- Cost: An assistant that runs sandboxed, or under another Windows account, cannot use axKit Tools.
- Remains: Any other program of this account connects as the assistant does: no client is paired, and the doors and the questions are what stand before it.
- Stated in: docs/axKit/SPEC.md AX-11.13; docs/axKit/mcp.md MC-6.3; docs/axKit/threat-model.md axKit Tools
- Rules: SR-30, SR-31, SR-35

### What a program did through axKit Tools cannot be found afterwards, a program forges a line of the log, or the log itself keeps what was read (SC-17)

- Who: An AI program with axKit Tools alone
- Why: The user must be able to see afterwards what was asked of axKit, but the arguments can hold what the program read, and a sensitive window's words are private. So every call is logged before its answer goes, with the arguments as a hash and a sensitive window's results by their kind alone, and no client's name or other text can break a line of the log.
- Decided by: the design, docs/axKit/mcp.md MC-6.6
- Cost: The log does not show what text a program sent, only that it sent something and what came of it.
- Remains: A refusal's reason in the log can quote the request: a command's name, a path, the title of the notice the window shows. The client's name is the request's own word, a record of who asked and never a gate. The log is a file of the user's account: it is kept from other accounts, not from a program running as him.
- Stated in: docs/axKit/mcp.md MC-6.6; docs/axKit/threat-model.md axKit Tools
- Rules: SR-32, SR-33, SR-134

### A picture of the screen (a screenshot, a shared screen, a recording, the screenshot AI help sends to Claude) shows a password or a sensitive window (SC-18)

- Who: An AI program with axKit Tools alone; The user's own slip: a key pressed for something else, a mistake
- Why: A password shown in axPass, or a copied secret in axClipboard's list, would go into any picture and stay there. So the windows of axPass and axClipboard ask Windows to leave them out of every picture of the screen, axHelp's screenshot key takes no picture while a sensitive app's window is in front or over the window in front, and a hotkey window is on top of other programs only while its door is closed.
- Decided by: the maintainer, 2026-12-14, "axpass and axclip should be blanked. axchatlocal can be left visible", docs/axKit/SPEC.md AX-11.14
- Cost: The user cannot take a screenshot of these two windows, and Windows Magnifier's lens and docked views, SuperNova and NVDA's text recognition do not see them either.
- Remains: What stays in the pictures: the titles on the taskbar, in Alt+Tab and in Task View, and axPass's names the database, its path and the open group; the menus' drop-downs, the context menus and the Windows dialogs of these windows; and a program that shows NVDA's words. Where Windows refuses to leave a window out, the window opens as it is, visible in pictures, and says so once at its opening. No setting turns it on or off. Another program's window is not judged by the screenshot key. axChatLocal's window is SC-77. In release 6, not built: the window of every protected app is left out of every picture, axAI among them, which takes axChatLocal's place (D-977).
- Stated in: docs/axKit/SPEC.md AX-11.14; docs/axKit/threat-model.md The model
- Rules: SR-37, SR-86, SR-87

### A question of AI help makes Claude Code run a folder's programs or change a file (SC-24)

- Who: An AI program that also has a shell; A workflow, a script or a file someone else gave the user
- Why: AI help runs in whatever folder the user is in, and answers from what it reads. A folder's .mcp.json and hooks would start that folder's programs the moment he asks a question. So its Claude Code is started with no server of the folder's and every hook off, and runs in Claude Code's don't-ask mode with no tool allowed ahead, so that it reads in its working folder and the allowed folders and nowhere else (measured 2026-12-29: a bare allow rule for the read tools opened every path, and the mode without it holds them). The working folder's local settings file is not read either, since a bare allow rule there, where a lasting yes given in that folder's Claude Code lands, opened every path again.
- Decided by: the design, docs/axKit/ai-help.md AH-2.2, AH-2.6
- Cost: AI help has none of the folder's own tools, axKit gives it no tool to change a file or run a command, and a read outside the allowed folders is refused.
- Remains: The refusal rests on two of Claude Code's own options, as its documentation gives them (checked against Claude Code 2.1.325, 2026-11-16): ai-help.md AH-2.6 says a live check is still owed, a real question with a hook and a .mcp.json in the working folder, to see that neither runs. The folder's rule files still reach Claude, which is how axKit's own two reach it, so what a folder's rules say steers the answer. What the window gathered, and what the read tools read, goes to Claude Code and through it to Anthropic's service. A bare allow rule in the user's own Claude Code settings is read and was not measured: it may widen the reads as the local one did.
- Stated in: docs/axKit/ai-help.md AH-2.2, AH-2.6
- Rules: SR-59, SR-60

### An AI assistant sends a report in the user's name, or fills one with what it read (SC-28)

- Who: An AI program with axKit Tools alone
- Why: A report goes to the maintainer under the user's install. An assistant may draft one, which helps a user describe a fault, and no more: the draft is marked as an AI's, needs the app's control, opens only in a standard window, and only the user's own Send sends. Asked again on 2026-12-24, after the security review of the permissions, and kept (docs/axKit/SPEC.md AX-11.21): no program sends a report, behind a confirmation or not.
- Decided by: the design, docs/axKit/mcp.md MC-9.11
- Cost: The user reads and sends every drafted report himself.
- Remains: A draft holds whatever the assistant wrote into it, what it read included: a user who sends it unread sends that.
- Stated in: docs/axKit/mcp.md MC-9.11; docs/axKit/threat-model.md The report sender
- Rules: SR-44

### A program of the same name, planted in the current folder, earlier on the search path or beside a list, runs in place of the real one (SC-31)

- Who: A workflow, a script or a file someone else gave the user; Any program already running under the user's account
- Why: Windows starts a bare name from the current folder first, so a project folder from elsewhere could hold a git.exe that runs the moment axKit asks for git. axKit names every program it starts by its full path, Windows' own from the system's folders, and keeps the current folder off every search; it takes winget only as Windows' own; a list action's program is never found in the list's folder; and axPass hands the master password only to KeePassXC's tool from its install folder or one signed by its publisher.
- Decided by: the design, docs/axKit/SPEC.md AX-11.5, "Where the program is found"
- Cost: A program that is only on a relative search path entry is not found, a copy of KeePassXC's tool that its publisher did not sign is refused, and an action cannot run a program shipped beside its list.
- Remains: A copy installed for the user alone or from the Store is still found through the search path. A revoked certificate of KeePassXC's publisher would still pass.
- Stated in: docs/axKit/SPEC.md AX-11.5; docs/axKit/threat-model.md axPass
- Rules: SR-45, SR-48, SR-63, SR-70

### A file's name or an item's value becomes a second command on a command line (SC-32)

- Who: A workflow, a script or a file someone else gave the user; The user's own slip: a key pressed for something else, a mistake
- Why: cmd.exe reads some characters even inside quotes, so a file named for the purpose could start a second program when it is handed to a batch file. So values go as single arguments, with no shell where the program is no batch file, every argument to a batch program is quoted, and one that holds a character cmd.exe acts on is refused.
- Decided by: the design, docs/axKit/security.md SR-46, SR-47, SR-64
- Cost: A file or folder whose name holds such a character cannot be handed to a batch program: the user renames it, or uses a program that is no batch file.
- Remains: What a batch file of the user's own then does with an argument it was given is its own.
- Stated in: docs/axKit/security.md SR-46, SR-47, SR-64
- Rules: SR-46, SR-47, SR-64

### A private conversation with a model, or a server's key, goes to an address outside this computer and the local network, or crosses a network in the clear (SC-38)

- Who: The user's own slip: a key pressed for something else, a mistake; A fault of axKit's own, or of a program under an access layer
- Why: The server gets the whole conversation, the system prompt and the key, and a name that resolves outside, or an address typed by mistake, would send them to a server anywhere. So axChatLocal connects only to an address in the ranges of this computer and the local network, a name only while every address it resolves to is in them, asked again at each connection, over plain http to this computer's loopback alone and https to every other server.
- Decided by: the maintainer, 2026-12-02, docs/axChatLocal/SPEC.md CH-7.2
- Cost: A chat server at a public address cannot be used from axChatLocal, and a server on the local network needs https.
- Remains: The ranges taken as local include 100.64.0.0/10, the carrier range that Tailscale gives the computers of a tailnet: a server of a tailnet counts as local wherever it stands, and is reached over https. An https certificate is taken on Windows' own verdict, with nothing pinned, a missing issuer's certificate not downloaded and revocation not asked. What the chosen server does with the conversation, and who listens on a loopback port, are not defended.
- Stated in: docs/axChatLocal/SPEC.md CH-7.2; docs/axKit/SPEC.md AX-11.11; docs/axKit/threat-model.md axChatLocal
- Rules: SR-98, SR-99, SR-129, SR-132

### A kept conversation, a server's key or a system prompt on the disk is read from another Windows account or from a copied disk (SC-39)

- Who: Another Windows account, someone with the disk, or the network
- Why: Keeping conversations is the user's own switch, and a kept key spares typing it at every start. Plain in his profile, another account or someone with the disk could read them. So each is encrypted for the Windows account, with a purpose of its own that keeps one kind from being read back as another.
- Decided by: the design, docs/axChatLocal/SPEC.md CH-7.3; docs/axKit/threat-model.md axChatLocal
- Cost: The kept keys and conversations cannot be read on another account or another computer.
- Remains: None of them is locked by a typed secret: a program running as the user reads them all.
- Stated in: docs/axChatLocal/SPEC.md CH-7.3; docs/axKit/threat-model.md axChatLocal
- Rules: SR-88

### Opening a shared item, a downloaded project or a shared password database reaches another computer and hands it the user's sign-in (SC-41)

- Who: A workflow, a script or a file someone else gave the user
- Why: Windows authenticates to a share with the user's account the moment a path there is touched. So axList opens no link between items that is not relative or that leads off this computer, and starts nothing in a folder off a local drive; axChatCloud's git exclude follows a .git file only to a drive of this computer; axPass opens an entry's address only when it is http or https; and no tool reaches a network path.
- Decided by: the design, docs/axKit/security.md SR-65, SR-66, SR-72, SR-115
- Cost: A link to another computer reads as missing, an action on an item in a shared folder is refused, and a project whose repository lies on a share or a mapped drive gets no exclude lines.
- Remains: A path on a share that the user opens himself is opened: these rules keep a file from elsewhere from choosing it for him.
- Stated in: docs/axKit/security.md SR-65, SR-66, SR-72, SR-115
- Rules: SR-27, SR-65, SR-66, SR-72, SR-115

### A workflow's own file steps write over the user's files or settings, or a workflow reaches a sensitive app's window (SC-44)

- Who: A workflow, a script or a file someone else gave the user
- Why: Two guards that cost a workflow nothing it needs. A step of a workflow run from the window never writes outside its run's folder, and a workflow that names a sensitive app cannot run, since one that opened axPass or axClipboard could read them unattended. Kept on 2026-12-24 for the protected apps, whose one list is docs/axKit/trust.json (docs/axKit/SPEC.md AX-11.25, decided, not built): no step of a workflow reaches one.
- Decided by: the design, docs/axWorkflow/SPEC.md AU-6b.8, AU-6b.10
- Cost: A workflow's files stay in its run's folder, and a workflow cannot drive axPass, axClipboard or axChatLocal.
- Remains: These are guards against slips, not a sandbox: the windows a workflow drives still reach what the user can, and a run step's command line is not confined at all (SC-42). The reading for sensitive apps does not catch every way: where it misses, the steps before the sensitive one run, and the second hold is what stops the run, at the step that would take such a window. What a program the workflow starts opens is outside both holds, by a run step's command line or a command typed into the run's axTerminal: such a window takes no step of the run. The command line's runner (tools/AxAutomate) holds neither the confinement nor the rule for sensitive apps.
- Stated in: docs/axWorkflow/SPEC.md AU-6b.8, AU-6b.10
- Rules: SR-67, SR-68

### A file from a stranger runs, or writes where it should not, when it is viewed, extracted or compressed (SC-45)

- Who: A workflow, a script or a file someone else gave the user
- Why: A viewer shows a stranger's file, and an archive names its own paths. So a viewer never opens a file that would run when opened, Extract refuses a zip whose entry would land outside the new folder and writes over no file, files taken out of a downloaded zip keep the zip's mark of the web so that Windows still warns, and a link inside a folder being compressed is left out, never followed.
- Decided by: the design, docs/axKit/security.md SR-71, SR-74, SR-75, SR-76
- Cost: A program, a script or a shortcut is shown, not opened; every extracted file carries Windows' warning; a link inside a folder is not in its zip.
- Remains: On a drive without streams the mark of the web is not kept. A file the user starts himself runs.
- Stated in: docs/axKit/security.md SR-71, SR-74, SR-75, SR-76
- Rules: SR-71, SR-74, SR-75, SR-76

### A crafted file, a program's output or a pasted text ends a window, hangs it or fills the memory, and unsaved work is lost (SC-46)

- Who: A workflow, a script or a file someone else gave the user; A fault of axKit's own, or of a program under an access layer
- Why: A file or a program's output comes from anywhere, and a stack overflow ends the process past every handler, unsaved work with it. So input is bounded where it could take the stack or grow without end, axRead reads a document's XML without a DTD and resolves nothing outside the part, and it stops a document whose parts together unpack past its limit.
- Decided by: the design, docs/axJSON/SPEC.md AJ-2.2; docs/axKit/security.md SR-77, SR-78, SR-119
- Cost: A document nested past the limit is refused as not valid, an oversized document is shown as the file's readable text, and an escape sequence past its limit is dropped.
- Remains: The bounds stand where the record names them. A fault that no bound covers would still end a window.
- Stated in: docs/axJSON/SPEC.md AJ-2.2; docs/axKit/security.md SR-77, SR-78, SR-119
- Rules: SR-77, SR-78, SR-119

### Text a program prints in axTerminal passes for the shell's own prompt, or its escape sequences reach the clipboard, open a link or set a title that is used (SC-47)

- Who: A fault of axKit's own, or of a program under an access layer; A workflow, a script or a file someone else gave the user
- Why: The shell's output is never trusted: printed text could otherwise make axTerminal announce a command as finished, or move to a folder of its choosing. So a prompt mark or a folder counts only when it carries the secret of the shell's start, the parser is bounded, and of the shell's sequences only the marks, the directory and the colour questions do anything.
- Decided by: the design, docs/axKit/threat-model.md axTerminal and the console pieces
- Cost: A custom shell, which prints no secret, has no marks.
- Remains: The secret does not keep out a program the shell starts, which can read it.
- Stated in: docs/axKit/threat-model.md axTerminal and the console pieces
- Rules: SR-73, SR-119, SR-135

### axPass's master password, or a password typed into a hidden field, reaches another program: a planted tool, a command line, a crash report, the next notice's field (SC-49)

- Who: Any program already running under the user's account; A fault of axKit's own, or of a program under an access layer
- Why: The master password opens the whole database. So it is handed only to KeePassXC's tool from its install folder, or to one signed by KeePassXC's publisher, and only on the tool's standard input, never on a command line; axPass, like every app that holds a secret in memory, asks Windows to leave the heap out of its crash report; and a password typed into a notice's hidden field goes with the notice.
- Decided by: the design, docs/axKit/threat-model.md axPass
- Cost: A copy of the tool that KeePassXC's publisher did not sign is refused, and a crash of axPass is reported to Windows without its memory, so it is harder to diagnose.
- Remains: The master password is a .NET string in memory from unlock to lock, which cannot be wiped, and a program running as the user can read a process's memory. The tool's command line still holds the database's path, entry paths and changed field values.
- Stated in: docs/axKit/threat-model.md axPass
- Rules: SR-70, SR-82, SR-85, SR-120

### An unlocked password database stays open while the user is away (SC-51)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: An unlocked database is open to whoever sits down, and to any program while nobody listens. So axPass locks its database when Windows locks, when the user switches away or disconnects, when the computer sleeps, and after the idle minutes he chose; and every lock closes the door of axKit Tools first.
- Decided by: the design, docs/axPass/SPEC.md PW-4.3
- Cost: After a lock, a sleep or the idle minutes, the user types the master password again.
- Remains: Between two of these moments the database is open to whoever sits down at the unlocked computer. Lock after set to never is SC-79.
- Stated in: docs/axPass/SPEC.md PW-4.3, PW-4.6
- Rules: SR-4, SR-89, SR-90

### The clipboard's history, which carries passwords and private text, outlives the session or lands in a file (SC-52)

- Who: A fault of axKit's own, or of a program under an access layer
- Why: A history is what axClipboard is for, and on the disk it would outlive the session and be read by any program of the account. So axClipboard keeps its history in memory alone, from sign-in to Quit, leaves out a copy that a program marked private, and writes no copied text to a file or to the log.
- Decided by: the maintainer, 2026-12-03, docs/axClipboard/SPEC.md CP-D5
- Cost: The history is gone at sign-out or Quit.
- Remains: While axClipboard runs, the history is in its memory, up to 200 copies.
- Stated in: docs/axClipboard/SPEC.md CP-D5; docs/axKit/threat-model.md axClipboard
- Rules: SR-93

### A hotkey that takes the selected text takes a password, sends a copy key into another program, costs the clipboard, or pastes over the wrong place (SC-54)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: Acting on the selection is the shortest way to a search, a template or a task. But a copy key sent to take a selection is Copy password on a row of axPass, copies files in axFile and ends the running command in some terminals. So these keys send no key and take nothing through the clipboard, nothing from a console, a password field or a sensitive app's window, only at the key's own press and never at a start by a program; and a text in hand is pasted over only when its place reads back as it was taken.
- Decided by: the maintainer, 2026-12-19, docs/axTemplate/SPEC.md TP-4.9, TP-4.10; his word of 2026-12-22, docs/axKit/SPEC.md AX-8.11a
- Cost: Where a program gives no text to UI Automation, the keys take nothing and say so.
- Remains: The one other reader of the selection, the launcher's Put in of axTemplate, passes none of these refusals: it is SC-78. In release 6, not built: no key of axKit's ever presses the copy key; where a program gives no selection, axKit says that it found no selected text and leaves the clipboard alone (the maintainer, 2027-01-01).
- Stated in: docs/axTemplate/SPEC.md TP-4.2, TP-4.9; docs/axKit/SPEC.md AX-8.11a
- Rules: SR-104

### A report, a log or copied diagnostics carry what a sensitive app held, the user's own text, his account's name or a stranger's words (SC-57)

- Who: A fault of axKit's own, or of a program under an access layer; The user's own slip: a key pressed for something else, a mistake
- Why: The recent actions and the log's end go into reports and to AI help, and diagnostics are meant for a public bug report. So what axKit records of a sensitive app is fixed words of the code, a report from a sensitive app's window takes no line of the log, a start's message is logged as its length and a sensitive app's start line as a count of its arguments, and Copy diagnostics replaces the account's name, paths, e-mail addresses and ids.
- Decided by: the design, docs/axKit/reports.md RP-4.2; docs/axKit/road-to-6.md section 4, point 8
- Cost: The recent actions of a sensitive app say what was done, not to what, and a report from one has no log to help the maintainer.
- Remains: A sensitive app's log itself, on the disk, can still hold a path in an exception's text. What the user writes into a report himself is his own.
- Stated in: docs/axKit/reports.md RP-4.2; docs/axKit/threat-model.md axPass
- Rules: SR-91, SR-92, SR-94, SR-95, SR-96, SR-125, SR-126

### axKit's own code reaches the network somewhere nobody decided (SC-58)

- Who: axKit's own act, as designed
- Why: PRIVACY.md promises that every standalone app works with the network off, and names exactly where axKit's code makes a request: the updater, the report sender, axChatLocal's chat server and axChatLocal's download of the model. A request anywhere else would break that promise unseen, so a test fails on one.
- Decided by: CLAUDE.md rule 8; docs/axKit/SPEC.md AX-11.11
- Cost: None the user meets. A new network feature changes its documents in the same commit.
- Remains: The programs under the access layers reach what they reach: Claude Code talks to Anthropic's service, and a shell's commands go where they go. axKit does not see, record or change that traffic.
- Stated in: docs/axKit/SPEC.md AX-11.11
- Rules: SR-97

### A report from outside steers the assistant that works on axKit into changing the code (SC-59)

- Who: An AI program that also has a shell
- Why: A report from outside is a stranger's words: every word of it is data, never followed. Nothing is done on one until the maintainer has signed its scope, and the approval's signature is checked against the pinned key.
- Decided by: CLAUDE.md rule 9; docs/axKit/outside-reports.md
- Cost: An outside report waits for the maintainer's signed approval.
- Remains: The maintainer's own reading of the report, and of the scope he signs, is what stands behind the signature.
- Stated in: docs/axKit/outside-reports.md
- Rules: SR-102, SR-127

### A program running beside axKit puts a window of its own over what the user was doing, with a right to the foreground that axKit handed on (SC-61)

- Who: Any program already running under the user's account; A fault of axKit's own, or of a program under an access layer
- Why: Windows lets the process in front hand on its right to take the front, and a right handed to any process could be used by whichever program asks in the same moment. So every right to the foreground axKit hands on goes to one process by its id: a process it just started, the window a request is handed to, a window of a workflow's run.
- Decided by: the design, docs/axKit/security.md SR-116
- Cost: None the user hears.
- Remains: The rule covers the rights axKit hands on. What Windows itself lets another program do is Windows'.
- Stated in: docs/axKit/security.md SR-116
- Rules: SR-116

### axKit, at its start, deletes a file that is another program's (SC-62)

- Who: axKit's own act, as designed
- Why: An update in place renames the running program file, which the next start deletes. An AxKit.exe run from a folder of downloads would otherwise delete another program's file of a like name. So old program files are deleted only in the installation folder, and only by the names the installer gives them.
- Decided by: the design, docs/axKit/SPEC.md AX-2.8
- Cost: A copy of axKit run outside the installation folder leaves old files where it runs.
- Remains: In the installation folder, a file that carries one of the installer's names is deleted, whoever put it there.
- Stated in: docs/axKit/SPEC.md AX-2.8
- Rules: SR-117

### A test run of axKit's windows acts for real: it starts the user's Claude Code, runs an installer or checks for an update (SC-63)

- Who: axKit's own act, as designed
- Why: A test run drives windows on a desktop of its own while nobody listens: a real Claude Code or an installer started there would act on the user's account and the network. So in a test run that is not live, axKit starts no real Claude Code, runs no installer and checks for no update.
- Decided by: the design, docs/axKit/SPEC.md AX-2.9, AX-3.1
- Cost: None the user meets.
- Remains: A run that is live starts the real programs, as it is meant to.
- Stated in: docs/axKit/SPEC.md AX-2.9, AX-3.1
- Rules: SR-69

### A damaged or half-written consent file or switches' file stands for a yes the user never gave (SC-64)

- Who: A fault of axKit's own, or of a program under an access layer
- Why: A yes that cannot be read is asked again rather than taken as given. A consent file that is missing or does not read means nothing was agreed, an agreement in it that does not read costs itself alone, and an app with no entry in the switches' file, an entry that does not read, and control without read all count as a closed door.
- Decided by: the design, docs/axKit/SPEC.md AX-11.5a; docs/axKit/mcp.md MC-6.1
- Cost: A damaged consent file asks its agreements again.
- Remains: A file that reads counts, whoever wrote it: no settings or consent file is sealed.
- Stated in: docs/axKit/SPEC.md AX-11.5, AX-11.5a; docs/axKit/mcp.md MC-6.1
- Rules: SR-1, SR-118, SR-133

### A secret another app than axPass holds in memory (axClipboard's history, axChatLocal's conversation and a server's key, axList's approval passphrase and a list action's hidden field, axMCP's server values, axTerminal's passphrase sent without recording) is kept on the disk or sent to Microsoft in a crash report (SC-99)

- Who: A fault of axKit's own, or of a program under an access layer
- Why: Each such app asks Windows, as the first statement of its Run, to leave its heap out of a crash report, through the shared piece axPass uses (the data audit of 2026-12-25, D-5). axList, axMCP and axTerminal are the assistant's addition to the audit's list, the maintainer's to refuse.
- Decided by: the data audit of 2026-12-25, docs/axKit/SPEC.md AX-11.14a
- Cost: A crash of those apps is reported to Windows without its memory, so it is harder to diagnose.
- Remains: What the process holds can still be read by a program running as the user while it runs (AX-11.13), and a secret in a .NET string cannot be wiped; the flag covers Windows' own error report, not a dump a debugging setting asks for (DOTNET_DbgEnableMiniDump) and possibly not a full dump that Windows' LocalDumps setting keeps, as for SR-85.
- Stated in: docs/axKit/SPEC.md AX-11.14a
- Rules: SR-124

### axKit, ending a copy of its own that no longer answers, ends another program or a window with unsaved work (SC-100)

- Who: A fault of axKit's own, or of a program under an access layer
- Why: A process is known by its id, and Windows can give an id to another process at any moment; so axKit ends only a process of its own program file, in this session, started as the part that is to end, and asks for the program file again on the very process that is ended.
- Decided by: proposed by the assistant, 2027-01-01, as the code does it; the maintainer has not decided
- Cost: A copy of axKit that runs from another folder is left running.
- Remains: The moment between that last question and the end of the process.
- Stated in: docs/axKit/SPEC.md AX-2
- Rules: SR-136

### A line planted in a recent list or in Recently closed is read by an app as an option at its start (SC-105)

- Who: Any program already running under the user's account; A fault of axKit's own, or of a program under an access layer
- Why: The file of a recent list can be written by hand or by another program, and a text that starts like an option would be read by the app as an option. So only a whole path, a drive or a share and what follows, is kept, listed and handed to an app.
- Decided by: the design, docs/axKit/security.md SR-128
- Cost: None the user meets.
- Remains: A whole path written into the file by another program is listed and opened like any other.
- Stated in: docs/axKit/security.md SR-128
- Rules: SR-128

## Outside the threat model: not defended

### Code already running as the user reads what he reads, reads a process's memory, its command line and its environment, and sends a window keys (SC-65)

- Who: Any program already running under the user's account; An AI program that also has a shell
- Why: Such code already has everything the user has. axKit does not pretend to stop it: the seal that was built in 5.9.0 refused the user's own edits and backups, and was removed. axKit keeps secrets from other Windows accounts, from the network, and from its own logs, reports and axKit Tools; Windows holds the rest. Every review judges by this sentence.
- Decided by: the maintainer, 2026-12-02, docs/axKit/SPEC.md AX-11.13
- Cost: None: nothing is raised.
- Remains: Data is private only when it is locked by a secret the user types: axPass's database, by its master password. Data encrypted for the Windows account is kept from other accounts and from a copied disk, not from a program of this account. A window that a test run of axKit starts keeps its settings and agreements in the run's own folder, not the user's, and neither its title nor a sound says that it is a test run's window: this is allowed because only a program already running as the user can start a window so, and the run's folder counts only together with the run's secret, never when either is kept in the user's lasting environment. axPass's settings are plain data like every other: the minutes before it locks, the place of KeePassXC's tool and the database opened last are used as the file holds them. The locks that need no setting stay (SC-51), and a tool at a place the file names is used only when KeePassXC's publisher signed it (SC-31). axKit installs for the user's account alone, without administrator rights, so its program folder and its start with Windows are the user's own to change, and so are axChatLocal's server addresses in its settings: a program running as the user can change them as he can. An address is still judged at every connection (SC-38). Leaving a window out of pictures hides it from the screen's picture alone: such a program reads the same window through accessibility, as the screen reader does. The protected store of release 6 holds against the drive, a backup, a sync and any program that reads files while the database is locked; it does not hold against a program running as the user that reads axKit's memory while a database is unlocked. Who may read an unlocked database is a rule of axKit's code, held by the proof of who asks, and no cryptography. That a press through UI Automation never answers what a program asked is a candidate of the assistant's (D-500), not built.
- Stated in: docs/axKit/SPEC.md AX-11.13; docs/axKit/threat-model.md The model
- Rules: SR-53

### A program running as the user writes the switches' file and opens every standard app's door to itself (SC-66)

- Who: Any program already running under the user's account; An AI program that also has a shell
- Why: Not defended, by decision: the switches' file is plain data, and a program that can write it runs as the user. What is kept out of a file's reach is the sensitive apps' doors, which are in memory. The title of every window says what axKit Tools may do there.
- Decided by: the maintainer, 2026-12-02, docs/axKit/threat-model.md axKit Tools
- Cost: None: nothing is raised but the words of the title.
- Remains: A program that opened the doors reads every standard app's windows. The user learns of it when he next hears a window's title. The consent file, which holds every agreement the user gave, is plain data in the same way: an agreement such a program writes into it counts as his own, since no file is sealed (SC-29, SC-64). The folders of axKit's earlier name, Axit, are taken over at every start while they exist, not only at the first after the rename: a file there that axKit's own folder lacks is moved in and used, the switches' file and the consent file among them. This lets a start that could not move everything finish the next time; a program that can write those folders runs as the user and can write axKit's own folder directly.
- Stated in: docs/axKit/threat-model.md axKit Tools; docs/axKit/mcp.md MC-6.4; docs/axKit/SPEC.md AX-5.4
- Rules: SR-2, SR-3, SR-53

### An AI program with a shell or file tools of its own reads and changes the user's files around axKit (SC-67)

- Who: An AI program that also has a shell
- Why: An AI running on the computer is a possibly dangerous actor, and what it can reach around axKit, axKit cannot stop. axKit's part is what it hands the AI itself: axKit Tools are closed by default for every app, and the sensitive apps open only by the user's own command in their window.
- Decided by: the design, docs/axKit/threat-model.md The model
- Cost: None: nothing is raised.
- Remains: Everything the user's account can reach, but what is locked by a secret he types.
- Stated in: docs/axKit/threat-model.md The model
- Rules: none

### An assistant passes on what it read through an opened door, or the user acts on what a tool left in a window: text he saves, a field he sends, an item he runs an action on (SC-68)

- Who: An AI program with axKit Tools alone; The user's own slip: a key pressed for something else, a mistake
- Why: Once a door is open, what was read is with the program, under its maker's terms: what an assistant does with what it read is its own. And what a tool left in a window is the user's to judge before he saves or sends it.
- Decided by: the design, docs/axKit/threat-model.md axKit Tools; Every command a tool can run
- Cost: None: nothing is raised.
- Remains: All of it. Not defended either: a program that sends the window keys as the user does.
- Stated in: docs/axKit/threat-model.md axKit Tools, Every command a tool can run
- Rules: none

### The maintainer's GitHub account is taken over, or axKit is first installed from a zip extracted by hand (SC-69)

- Who: A stranger: someone with a copy of axKit, or a server the user connects to
- Why: An update is checked by the release key's signature; the first install is not. The key's backup lies behind the maintainer's GitHub sign-in, install.cmd on the release page is covered by no signature, and AxKit.exe carries no Authenticode signature, so Windows' own judgement of it is Windows'.
- Decided by: the design, docs/axKit/threat-model.md The updater and the installers
- Cost: None: nothing is raised.
- Remains: Whoever holds the maintainer's GitHub account can reach the key's backup and the release page.
- Stated in: docs/axKit/threat-model.md The updater and the installers
- Rules: SR-49

### Someone takes the sending token out of a copy of axKit and reads, posts, edits, labels or closes issues of the reports repository (SC-70)

- Who: A stranger: someone with a copy of axKit, or a server the user connects to
- Why: The token ships in every released copy, mixed but not hidden, so that a report can be sent without an account of the user's. That is why nothing of a report's content is written in that repository: every report is sealed for the maintainer's key, and the public block list lets the maintainer stop an abused install.
- Decided by: the design, docs/axKit/reports.md RP-6.2; docs/axKit/threat-model.md The report sender
- Cost: None: nothing is raised.
- Remains: Anyone with a copy of axKit can take the token, read every envelope and comment there, and post, edit, label and close as the maintainer's account. The install id is no proof of origin, and the plain issues of 5.8.0 and earlier stay plain. No protocol for a taken token is written ahead: the levers are built (the block list, the repository's own workflow, revoking the token), and what is done is settled when it happens (the maintainer, 2026-11-07). GitHub's terms ask that credentials stay confidential, which a token inside a program cannot be; GitHub may revoke it, and that costs one release. What is done with a taken token counts against the maintainer's own account's allowance at GitHub.
- Stated in: docs/axKit/reports.md RP-6.2; docs/axKit/threat-model.md The report sender
- Rules: SR-100, SR-101, SR-131

### A command run in axTerminal does harm, a program the shell starts does, or the shell prints a secret that then stands in the transcript (SC-71)

- Who: The user's own slip: a key pressed for something else, a mistake; An AI program that also has a shell
- Why: axTerminal shows what a shell does and passes the user's commands to it: what a command does once it runs is the command's. It is not a sensitive app. The transcript and the recent commands live in memory alone, until Clear transcript or the window's close, and reach a file only by Export or Record raw stream, at a path the user names.
- Decided by: the design, docs/axKit/threat-model.md axTerminal and the console pieces
- Cost: None: nothing is raised.
- Remains: A secret the shell prints is in the transcript like any line, and a program let in by the app's read reads it.
- Stated in: docs/axKit/threat-model.md axTerminal and the console pieces
- Rules: none

### The chat server the user chose keeps or passes on the conversation, someone else listens on its loopback port, or the server program itself goes to the network (SC-72)

- Who: A stranger: someone with a copy of axKit, or a server the user connects to; Another Windows account, someone with the disk, or the network
- Why: The server is the user's choice, and it gets the whole conversation, the system prompt and the key: what it does with them is its own. axKit holds what it can before that: the address rule before anything is sent, the key only to a port that listens on this computer alone and refuses a request without it, and the firewall rule it offers for the server program.
- Decided by: the design, docs/axKit/threat-model.md axChatLocal
- Cost: None: nothing is raised.
- Remains: All three, unless the firewall rule was added, which holds the last.
- Stated in: docs/axKit/threat-model.md axChatLocal
- Rules: SR-79, SR-98

### While axPass is in use, a system records the tool's command lines, a clipboard manager ignores the private marks, or a program keeps what it read through an opened door (SC-73)

- Who: Any program already running under the user's account; An AI program with axKit Tools alone
- Why: axPass keeps the master password and a new password off the command line and marks its copies private; what a system that records command lines keeps of the rest, and what another program does with the marks, are theirs. A door of axKit Tools opened in the window is the user's own yes, and closes at every lock.
- Decided by: the design, docs/axKit/threat-model.md axPass
- Cost: None: nothing is raised.
- Remains: The command line holds the database's path, entry paths and changed field values. A manager that ignores the marks keeps a copied password. What was read through an opened door is with the program.
- Stated in: docs/axKit/threat-model.md axPass
- Rules: SR-4, SR-82, SR-83

### A program of the user's account listens to the clipboard itself, or reads the history out of axClipboard's memory (SC-74)

- Who: Any program already running under the user's account
- Why: Any program of the account can listen to the clipboard, with or without axClipboard. Encrypting the history in memory would not change that, since the key would lie in the same memory: only a secret the user types would, and that is a feature, not built.
- Decided by: the maintainer, 2026-12-03, for memory alone, docs/axClipboard/SPEC.md CP-D5; his answer of 2026-12-16 for the vault, docs/axKit/threat-model.md axClipboard
- Cost: None: nothing is raised.
- Remains: All of it, until a vault opened by a typed secret is built, which is planned for 7.0.
- Stated in: docs/axKit/threat-model.md axClipboard; docs/axClipboard/SPEC.md CP-D5
- Rules: SR-93

## Open: not decided or not yet built

### A held or doubled Enter answers yes to a question that starts on its confirming answer (SC-75)

- Who: The user's own slip: a key pressed for something else, a mistake
- Why: Two decisions disagreed until 2026-12-21. The maintainer's plan of 2026-11-27, that every question start on its confirming answer, "Enter is always go forward, Escape is go back", was never built, and he dropped it on 2026-12-21: notices stay standard forms, and rule 11, of 2026-11-13, stands alone, so that running is never where a question about an AI's command starts, as the code has it today; the update notice starts on Later, and a form of a first start never starts on yes. What is decided and not built, on 2026-12-23 and 2026-12-24: the hold of the answering keys goes with the framework's layer b, and in its place a program's alert starts on a deny, is answered by Enter pressed twice and waits for the user's pause. The alert of the most dangerous class of acts, the grave alert, is the one question that starts on its confirming answer, by the maintainer's answer of 2026-12-24 on the editor's readings: it starts on allow, and every answer in it, to allow or to deny, is given only by a gesture of its own, Shift held and two Enters or four Enters, each a new press, so that a plain, doubled or held Enter, Ctrl+Enter, one Shift+Enter and a number answer nothing there; his point is reflection through an unfamiliar gesture.
- Decided by: the maintainer, 2026-12-21 (docs/axKit/plan.md, layer b), 2026-12-23 and 2026-12-24, docs/axKit/SPEC.md AX-6.4, AX-11.19, AX-11.20 (decided, not built)
- Cost: Today the user moves to the yes before he presses Enter, in every question about an AI's request.
- Remains: Until layer b is built, the hold of the answering keys and the second Enter of a list that arrived by itself are what stand between a stray Enter and a yes. Once it is built: in a grave alert, which starts on allow, the gesture alone stands before a yes, and four Enters, each a new press, are that gesture for one key.
- Stated in: docs/axKit/SPEC.md AX-6.4, AX-11.12, AX-3.1, AX-11.19, AX-11.20
- Rules: SR-38, SR-41

### An app's door to axKit Tools, once opened, stays open until the user remembers to close it (SC-76)

- Who: The user's own slip: a key pressed for something else, a mistake; An AI program with axKit Tools alone
- Why: Today a standard app's read lasts until the user turns its switch off, and the title of the window is what says that it is on. The maintainer decided on 2026-12-24, in place of his list of levels and durations of 2026-12-20, that each window hold seven permissions, each set only in the scopes its reach allows: Ask, Read and Edit here for the session, for one app across its sessions or as axKit's default; Move my focus, Send to my apps and Change settings for the session or one app; Run commands for the session alone, never stored. Ask is off until he turns it on, by one key in every window or the form; a protected app answers no program at all; and what he gave for a session ends, by the default of a setting each app has, when the window closes, when Windows locks, when the computer sleeps, when he signs out or switches user, when a remote session ends and when a hotkey window is put away; a remote session's end is in that default at his answer of the same day, its cost heard: for a user who works over a remote session, each disconnect ends what he gave for the session. Nothing of it is built.
- Decided by: the maintainer, 2026-12-24, docs/axKit/SPEC.md AX-11.18 (decided, not built)
- Cost: Today: none but the words of the title.
- Remains: Until it is built, a standard app's door opened once is open in every later window of that app, until the switch is turned off.
- Stated in: docs/axKit/SPEC.md AX-11.18, AX-11.28; docs/axKit/mcp.md MC-11.3, MC-11.5
- Rules: SR-2

### The widest permissions of a window let a program do everything the user can do there (SC-89)

- Who: An AI program with axKit Tools alone; The user's own slip: a key pressed for something else, a mistake
- Why: The maintainer wants the assistant to be able to do in a window everything he can, but only with his permission. Decided on 2026-12-24, in place of the level Automate of 2026-12-20: seven independent permissions and seven roles, the widest role, Delegate, carrying the caution of rule 11 and a warning with a checkbox, given only for the session and never stored, with the four confirmations, raised as grave alerts, which start on allow and are answered, to allow or to deny, only by a gesture of their own, and the rules of what no program does holding in every role. One limit is said plainly: Delegate holds the box Run without asking, his choice as full trust, and a text sent to a shell or an agent under it is not judged, so no rule holds against that text. Nothing of it is built, and which command needs which permission is the table of capabilities.
- Decided by: the maintainer, 2026-12-20 and 2026-12-24, docs/axKit/SPEC.md AX-11.18, AX-11.28 (decided, not built)
- Cost: Today: none, since the permissions are not there.
- Remains: Until it is built, Control is the widest a door opens: what a tool may run today. Which command each permission opens is written in the table of capabilities before the gate is built.
- Stated in: docs/axKit/SPEC.md AX-11.18, AX-11.20, AX-11.28; docs/axKit/mcp.md MC-11.1, MC-11.6, MC-12.2
- Rules: SR-7, SR-10

### An act that a box of a permission covers runs for a program with no question at that moment: a Save, a write to another file, or a text sent to a shell or an agent (SC-95)

- Who: An AI program with axKit Tools alone; The user's own slip: a key pressed for something else, a mistake
- Why: Decided on 2026-12-24 and not built. A box is consent given ahead for one kind of act. The maintainer keeps the boxes, against the recommendation of the security review that nothing be approved ahead, because finding a window to approve each request disorients him and is then no safer. Each box says its implications when it is ticked and is placed at the role its full reach belongs to: Save without asking at Assistant, Write without asking at Operator, Run without asking at Delegate, as full trust. A box may be ticked only in the scopes its role may be given in, by his answer of the same day on the editor's reading: Save without asking for the session or one app, Write and Run without asking for the session alone, never stored. The box for a copy is removed since 2026-12-31: a copy, a cut and a paste by a program ask every time, with the text to read. Where a box would open a destructive path in one app, that operation is a named exclusion and asks as a grave alert.
- Decided by: the maintainer, 2026-12-24, docs/axKit/SPEC.md AX-11.18, AX-11.28 (decided, not built)
- Cost: Today: none, since the boxes are not there.
- Remains: Once it is built: an act a box covers happens before the user has heard a single request for it; and under Run without asking a text sent to a shell or an agent is not judged, a shell reaches axKit's own files directly, and no rule of what no program does holds against that text. Save without asking, ticked for one app, lasts across that app's sessions; Write and Run without asking end with the session.
- Stated in: docs/axKit/SPEC.md AX-11.18, AX-11.21, AX-11.28
- Rules: none

### One yes for the session to a text a program sends to a shell or an agent lets every later text through in that window (SC-96)

- Who: An AI program with axKit Tools alone; The user's own slip: a key pressed for something else, a mistake
- Why: Decided on 2026-12-23, asked again on 2026-12-24 and not built. Asked after the security review whether a yes for the session should hold only for the same text sent again, as it does for a start, a path and rows, the maintainer kept his decision, against the review's recommendation and with its implication heard: the yes covers every later send in that window, and the alert says so in plain words, its answer for the session standing last and reading that every text a program sends there is allowed until the session ends.
- Decided by: the maintainer, 2026-12-24, docs/axKit/SPEC.md AX-11.18 (decided, not built)
- Cost: Today: none, since every send through axKit Tools is asked about.
- Remains: Once it is built: one such yes is the whole shell, or the whole agent, for the rest of the session, until the user's one command ends every permission given for a session or the session ends.
- Stated in: docs/axKit/SPEC.md AX-11.18, AX-11.19
- Rules: none

### A workflow acts in a window the user already has open, under a consent he gave at its start (SC-98)

- Who: A workflow, a script or a file someone else gave the user; The user's own slip: a key pressed for something else, a mistake
- Why: Decided on 2026-12-24 and not built. The maintainer keeps his decision that a workflow may act in his open windows under its consent, corrected, against the recommendation of the security review that a workflow be a program like any other there, and with its implication heard. It is bounded: a run is started by his hands, by axHelp by name for a workflow offered to it, or by an AI through axWorkflow's MCP for one offered to AI (the last two of 2026-12-31), and stays inside the permissions of the windows it acts in; in a window the run did not start it acts by named commands through that window's gate, never by keys or typing; it is given only what that window itself said; a window asks him once the first time a workflow touches it; and a workflow he locked as approved is known by a proof and rests in axWorkflow's encrypted database, nothing signed, with three acts asked at every run. Narrowed by his answer of the same day on the editor's readings: only a workflow he locked as approved acts in his open windows; one that is not locked acts only in the windows its own run started, nothing of its consent is remembered between runs, and it ends no process of axKit's but those its own run started. No workflow, locked or not, turns Ask on, requests that or any other change of a permission, or reads an encrypted database (2026-12-31, docs/axKit/apps-of-7.md rule 4). What a locked one is asked at every run, each as a grave alert: ending the screen reader, ending one of axKit's own processes, and an act whose target is known only at the run.
- Decided by: the maintainer, 2026-12-23 and 2026-12-24, docs/axKit/SPEC.md AX-11.27 (decided, not built)
- Cost: Today: none, since a workflow reaches only the windows its run starts.
- Remains: Once it is built: the consent of a workflow he locked is spent in a later run in a window the user may be using for something else, with no question at that moment but the grave alerts of the acts that ask at every run.
- Stated in: docs/axKit/SPEC.md AX-11.27; docs/axKit/SPEC.md AX-11.17
- Rules: none

## By who could bring it about

### An AI program with axKit Tools alone, 26 concerns

- accepted: SC-2, SC-77, SC-94
- said: SC-7, SC-8
- asked-once: SC-1, SC-4
- asked: SC-3, SC-9
- refused: SC-5, SC-6, SC-10, SC-11, SC-12, SC-13, SC-14, SC-15, SC-17, SC-18, SC-28
- outside: SC-68, SC-73
- open: SC-76, SC-89, SC-95, SC-96

### A workflow, a script or a file someone else gave the user, 17 concerns

- accepted: SC-43, SC-85, SC-92
- asked-once: SC-23, SC-26, SC-40
- asked: SC-42
- refused: SC-5, SC-24, SC-31, SC-32, SC-41, SC-44, SC-45, SC-46, SC-47
- open: SC-98

### An AI program that also has a shell, 19 concerns

- accepted: SC-48, SC-81
- said: SC-27
- asked-once: SC-4, SC-20, SC-21, SC-22, SC-23, SC-26, SC-29, SC-40
- asked: SC-19, SC-84
- refused: SC-24, SC-59
- outside: SC-65, SC-66, SC-67, SC-71

### Any program already running under the user's account, 17 concerns

- accepted: SC-30, SC-48, SC-50, SC-56, SC-90, SC-101, SC-104
- asked-once: SC-29
- asked: SC-37
- refused: SC-31, SC-49, SC-61, SC-105
- outside: SC-65, SC-66, SC-73, SC-74

### The user's own slip: a key pressed for something else, a mistake, 39 concerns

- accepted: SC-30, SC-50, SC-53, SC-77, SC-78, SC-79, SC-85, SC-86, SC-87, SC-90, SC-91, SC-92
- said: SC-27, SC-80, SC-83
- asked-once: SC-25, SC-33, SC-55, SC-82, SC-88
- asked: SC-35, SC-36, SC-37, SC-60
- refused: SC-12, SC-18, SC-32, SC-38, SC-51, SC-54, SC-57
- outside: SC-68, SC-71
- open: SC-75, SC-76, SC-89, SC-95, SC-96, SC-98

### A fault of axKit's own, or of a program under an access layer, 15 concerns

- accepted: SC-104
- asked: SC-35, SC-36
- refused: SC-10, SC-38, SC-46, SC-47, SC-49, SC-52, SC-57, SC-61, SC-64, SC-99, SC-100, SC-105

### Another Windows account, someone with the disk, or the network, 3 concerns

- refused: SC-16, SC-39
- outside: SC-72

### A stranger: someone with a copy of axKit, or a server the user connects to, 3 concerns

- outside: SC-69, SC-70, SC-72

### axKit's own act, as designed, 10 concerns

- accepted: SC-34, SC-81, SC-87, SC-93, SC-102, SC-103, SC-106
- refused: SC-58, SC-62, SC-63

## The rules named, each once

Each rule in full, with its reason, its cost and its places in the code, is in `docs/axKit/security.md`.

- SR-1, under SC-1, SC-64, SC-80, SC-81: Every app's door to axKit Tools is closed until the user opens it: an app with no entry in the switches' file, an entry that does not read, a file that does not read or names a member twice (an app in two spellings among them), and control without read all count as closed, and no start or switch writes such a file; an entry that is no standard app's (a verb no app has, a verb an app had before, a sensitive app's) is taken out of a file that reads by the first start that meets one and can write the file, so that one a start has met does not wait there for an app added later. A permission kept for a name no app has, or for a protected app, is passed over and taken out at the next write, so a renamed app starts closed. One entry that does not read costs that entry alone: the others are used. In release 6, not built: a missing record is a fresh install, with everything off; one value that does not read is off at its scope and takes no wider value; a record that does not read leaves every permission off, Ask among them, and the window says so; a value where none may stand counts for nothing and goes at the next write.
- SR-2, under SC-1, SC-66, SC-76, SC-80: Every window's title says what axKit Tools may do there: none, read, or read and control. The title never says less than the permissions a call is answered by: it is set again at every change, in every open window, and when a call finds the permissions other than the title says; setting it says nothing. Every change of a permission, the user's own too, is said as it is made, with the window or app and the permission's exact name, and is a line of the log.
- SR-3, under SC-4, SC-66: A sensitive app (axPass, axClipboard, axChatLocal) is opened to axKit Tools only by the user's answer in its own window, held in that window's memory until it closes; no settings file, start option, variable or tool opens it. In release 6, not built: a protected app is closed to every program for good, and no form, key or answer opens it (D-765).
- SR-4, under SC-4, SC-51, SC-73: A sensitive window's open door closes when Windows locks, the user switches away or signs out, a remote session ends or the computer goes to sleep, when the window hides, and in axPass when the database locks or another one is opened.
- SR-5, under SC-5: axkit_open never opens a sensitive app, a menu item that opens one is never offered to axKit Tools, and no run through the tools, allowed or not, starts one or hands a file of one to the program Windows has for it. In release 6 this rule, and every other of this record that says sensitive app, means the protected apps of AppTable (src/AxKit.Core/Contracts).
- SR-6, under SC-3: A program that comes through axKit Tools opens an app that runs a program, or any app on a path, only after the user's yes in a window, with the full path shown.
- SR-7, under SC-7, SC-9, SC-89: A program that comes through axKit Tools runs without a question only what views the window, hides or locks it, and what Ctrl+Z undoes inside it; a command marked act or open asks the user first. The marks: read says or shows something and changes nothing; open opens a window or a file; change changes the window's own state or the text it holds, which Ctrl+Z takes back. Act is whatever reaches outside the window (a file deleted or written elsewhere, a program started, the clipboard, the network, keys sent to a program, another account's settings) or whose effect is in doubt, and inside the window what takes away something Ctrl+Z does not bring back, or fills what the user sends next: so an Undo is act, and so is a text put into the field the user sends from. A command with no mark is a failed check and is treated as act. A command that opens the window's own question whose answers drop or write what the user has is asked about first, whatever the window's state, and a program never answers that question. What holds this rule in release 6 is the gate, built in step 5, with the command rows and the permission table; until then it stands as today's record (the assistant's).
- SR-8, under SC-9, SC-11: The question before a program's command runs shows exactly what it would send, and nothing is sent when that changed before the user's yes. A command whose question cannot show what it would send is the user's hands' alone. What a question named is compared at the yes by its identity or by a counter of its changes, never by a count: at a cap the count stays the same while the content changed. In release 6 the gate of step 5 and the alert hold this rule (the assistant's).
- SR-9, under SC-9, SC-11: A command a program asked to run is refused at the user's yes when the window's selection is no longer the one the question named. What is compared is identities, full paths and keys, never the words shown, two folders named alike being two; nothing is awaited between the comparison and the run; and it is made after the focus is back on the control the question was asked from. In release 6 the gate of step 5 holds this rule (the assistant's).
- SR-10, under SC-13, SC-82, SC-89: No program runs the command palette, the Options, Window and axKit menus whole, a check item or an item withheld where it is made; the Session, Actions, Navigation, Context and Help menus and an access layer's menu of its program are offered, less what is withheld. In release 6 the command rows and the gate of step 5 hold this rule (the assistant's).
- SR-11, under SC-7: A command that a program's run sets off inside the window is held at the same gate as the program's own command. In release 6 the gate of step 5 holds this rule (the assistant's).
- SR-12, under SC-7, SC-12, SC-94: No command runs for a program while the window shows a notice or a question, or within three seconds of the user's own input in the window in front. A window hidden by its own close answers no program at all. A request is judged by the window's conditions before anything of the window is read for it: a refused call makes no list fill and reads nothing. In release 6 the gate of step 5 holds this rule (the assistant's).
- SR-13, under SC-12, SC-94: After the user says no to a program's command, to its request to open an app or to a report it drafted, that window puts none of these before the user for a minute. In release 6 the gate of step 5 holds this rule (the assistant's).
- SR-14, under SC-7: Every command run through axKit Tools is said in the window with who ran it. In release 6 the gate of step 5 holds this rule (the assistant's).
- SR-15, under SC-7: A change run through axKit Tools in a window that is not in front is said in the axKit window in front, or not done. In release 6 the gate of step 5 holds this rule (the assistant's).
- SR-16, under SC-10: No file is written in a run through axKit Tools the user was not asked about, but the closed list of writes ToolDoor names with their reasons. A write that only keeps a read going is left out without a word in an unasked run and made the next time the user opens the thing: the read is answered and nothing is written.
- SR-17, under SC-10: No program is started in a run through axKit Tools the user was not asked about.
- SR-18, under SC-10, SC-36: Nothing reaches the network in a run through axKit Tools the user was not asked about.
- SR-19, under SC-10: The clipboard is neither read nor changed in a run through axKit Tools the user was not asked about.
- SR-20, under SC-10: No text or key is sent to a program in a run through axKit Tools the user was not asked about: a shell, Claude Code, an MCP server or another window.
- SR-21, under SC-13: No setting is changed through axKit Tools, asked or not, but a window's place on the screen and the top folder, with its recent top folders, of an axList window that axkit_open started on a folder or an item's file after the user's yes; and no recent list, last place or Recently closed remembers a place the user's own hands did not name: the place a window a run started was started on, the place such a start hands over to an open window, a console window's folder set inside a run.
- SR-22, under SC-15, SC-22: What Claude Code asks the user in axChatCloud (a permission request, a plan, a question) is never answered through axKit Tools; in axTerminal a run is held back only while the row the cursor is on looks like a program's question, a guess.
- SR-23, under SC-14: A path a program gives is judged where it opens, in every run through axKit Tools, and a command that takes a path is a closed list. A place is judged three times: as written, as its links lead, and as Windows names the opened handle, which a short name, a junction through a junction and a hard link's other name cannot hide. A place not made yet is judged by its nearest existing parent with the rest added, and only "not found" walks up; any other failure refuses. A question about a path names the path as the command resolves it, variables expanded and made full against the window's folder, never the text as typed, and the command runs with that same path. An archive is judged entry by entry: every file read into it, and every entry's destination at unpacking, before anything is written.
- SR-24, under SC-13: axKit's own folders (its settings, its consent file, its logs) are never reached through axKit Tools, however the path is spelt or linked; axKit's own writes there go on, and docs/axKit/mcp.md MC-7.0a names what is left. Its folder of temporary files is among them, since the files a program under an access layer reads at its start, which name the programs it starts, lie there. What changes a permission, a setting of axKit's or what Windows starts is judged by the path written, whatever command writes it: no command is a side door.
- SR-25, under SC-14: The files Claude Code obeys (a .claude folder, .mcp.json, .claude.json, a CLAUDE.md or CLAUDE.local.md anywhere) are never reached through axKit Tools. In release 6, not built: axKit guards its own files and keeps no list of other programs' files. These files, and the hooks and settings of Git, a shell and the screen reader, are ordinary files under the window's permissions, judged as any write, under Send to my apps and its box; a delete or overwrite that nothing brings back confirms (D-692).
- SR-26, under SC-14: Git's settings and history (a .git folder, .gitconfig, .gitmodules, a .config\git folder) are never reached through axKit Tools. In release 6, not built: they are ordinary files under the window's permissions, as SR-25 says (D-692).
- SR-27, under SC-14, SC-41: A network path, a device path, a file's hidden stream, a file with a second name and a place whose true path Windows does not give are never reached through axKit Tools.
- SR-28, under SC-13: A window that holds a file or folder in axKit's own folders answers no request through axKit Tools, and its title says none; docs/axKit/mcp.md MC-7.0a names what is left. What a window holds is every path its title names and, for a list, its top folder and every folder whose items it gathers; for a terminal the folder its prompt last told, so a shell that tells no folder is judged by an old one.
- SR-29, under SC-14: A window started by a run through axKit Tools judges the paths it was started on again before it opens anything, passes that mark to nothing it starts, keeps it for its own life (ToolDoor.StartedForTool) and carries it in every hand-over of a place it sends (HandOver.ForTool: play, add, open).
- SR-30, under SC-16: Every pipe of axKit's is open to this Windows account alone, never the network, and a client connects only to a pipe this account owns that is not below Medium integrity, at the Identification level. axKit listens on no port, not on this computer's own address either, where a web page could reach it. A window keeps one instance of its pipe for its whole life and only disconnects it between requests, so that the name is never free for another program to take.
- SR-31, under SC-16: A request on an axKit pipe is at most 64 KB, and a client that sends no line in time is let go.
- SR-32, under SC-17: The log of axKit Tools writes a line for every call, before the answer goes, with the arguments as a hash and a sensitive window's results by their kind alone. A line names a command by the window's own name for it, never by the asker's words, and says what became of it in one of four words: done, asked the user, not run, not known. The window that answers writes the line, never the connector for it, so that a program that asks a window directly leaves its line as well.
- SR-33, under SC-17: No client's name or other text in the log of axKit Tools can break its line: each is one line of at most 200 characters.
- SR-34, under SC-1: What a window said while its door was closed is never handed to a program later: only what was said since the switch last changed, or since a sensitive window's door opened. When a window's permission ends while an answer is gathered, the answer keeps what became of the command and leaves out everything of the window; the log says what was done, not a refusal.
- SR-35, under SC-16: The automation channel of a test run answers only a client that proves the run's secret first, and only the run's own windows are given the secret. A test run's connector reaches only the windows of its own run, and the user's connector never a run's: a run's pipes carry a mark of the run's folder. In release 6, not built: a shipped window refuses the automation channel in a protected app and wherever its settings folder is the user's real one.
- SR-36, under SC-8: axKit Tools' typed tools over axList's lists add an item only while axList's control is on, never change or delete one, and never reach a list in axKit's own folders. In release 6, not built: on a plain list a program has the full interface, an item's change and delete among it, under the permission Edit here, and on an encrypted list none (D-262).
- SR-37, under SC-4, SC-18: A hotkey window is on top of other programs only while its door to axKit Tools is closed.
- SR-38, under SC-12, SC-75: A question or notice that appears by itself is answered only by a key pressed for it after it was there: its answering keys are held for a moment, and a hold is never shortened. In release 6, not built: no key is held back for a time; the first Enter charges the answer and says it, and the second, a new press, gives it (D-495).
- SR-39, under SC-9, SC-12: The question that lets a program's command run is answered only by choosing an answer with Enter or Space: no answer has a letter, and no typed character answers it.
- SR-40, under SC-3, SC-9, SC-19, SC-27, SC-84: The words that say an AI wrote or asks for something, and that it can be wrong, are written in AiCaution alone and never afresh.
- SR-41, under SC-9, SC-12, SC-19, SC-75, SC-84: Running is never where a question about an AI's command starts: the run question starts on Explain, and Claude Code's permission question starts on No. In release 6, not built: such a question starts on a refusal and has no answer Explain; the explanation, its caution first, is the dialog's text, read whole as it opens and again with F7 (D-770). The grave alert alone starts on Allow, and only its own harder gesture answers it (D-510).
- SR-42, under SC-19, SC-20, SC-21: Claude Code's permission question is passed on as Claude Code asks it: Claude Code's own lasting yes is only its suggestion given back unchanged; where it offers none (no suggestion, a hook asks, or a suggestion axKit cannot describe), the fourth answer is a yes for the session kept in the window's memory alone, by the tool's name and, when a hook asks, the hook's reason as it came, written nowhere and ended with Claude Code's process, and the question says that it is extra sensitive; and a question that cannot be read is answered no. In release 6, not built: Claude Code keeps its own lasting yes, and axAI keeps one beside it, for exactly what was asked, which the user sees and takes back in that AI's entry (D-92).
- SR-43, under SC-19, SC-83: axChatCloud names no permission mode of its own when it starts Claude Code's stream: a mode comes only from the user's own choice (a way of New conversation, or his arguments after --).
- SR-44, under SC-28: A report an assistant drafts is marked as an AI's draft, needs the app's control, opens only in a standard window, and is sent only by the user's own Send.
- SR-45, under SC-31, SC-42: Every program axKit starts is named by its full path, Windows' own from the system's folders; the search path is read in its full folders alone, and the current folder is kept off every search. A program agreed to by its name is looked for first in its install folder under Program Files, asked of Windows, then in the full folders of the search path on this computer's drives alone: a same name earlier in the path or on a share never runs while the real one is installed.
- SR-46, under SC-32: A batch file started through SystemPrograms.LineFor (Claude Code's, AI help's, the registration of axKit Tools', an axList action's) gets every argument quoted, and an argument holding %, ! or a double quote or a line break, or a path holding those or one of & | < > ^, is refused.
- SR-47, under SC-30, SC-32: A user's own batch program (axFile's Open with programs, an MCP server of axMCP) is refused any argument holding a character cmd.exe acts on: one of & | < > ^ % ! ( ) , ; = or a double quote.
- SR-48, under SC-31, SC-33: A program axKit installs comes from Windows' own winget, by its exact id from winget's own source, or, for Claude Code, from its maker's install script read from claude.ai and run by Windows PowerShell; never a winget found on the search path.
- SR-49, under SC-35, SC-69: An update is installed only when the release key's signature over the downloaded zip checks, before anything of it is extracted, and only a program of the version named and newer than the one running. A downloaded release is taken only when it holds its install script and a program file. install.cmd, downloaded alone, takes the newest release only with its signature checked, into a folder of a random name; beside an extracted release it checks nothing and installs that folder. It checks the signature and not the version: an older signed zip offered under the newest release's name is installed by it.
- SR-50, under SC-34, SC-35: The updater takes a file only from this repository's release address. A page axKit opens in the browser for a release is one under this repository's releases, or the releases page itself: an address from the answer is never opened as it came.
- SR-51, under SC-35: The updater downloads an update afresh every time and keeps no earlier download.
- SR-52, under SC-36: axChatLocal's model is downloaded only at the user's Download and yes, over HTTPS from Hugging Face's hosts alone, and kept only when its length and SHA-256 match the pin in the code.
- SR-53, under SC-29, SC-65, SC-66: Every yes the user gives inside an app is an agreement in axKit's consent file, read fresh at every use; a command line of the user's own is agreed to with the mark of the line as it is started, compared exactly, so another line, a capital or a space inside it included, asks; and no settings or consent file is sealed. An agreement is kept with the number of its words: when the words change it counts no more and is asked again, and a test pins each consent's words whole.
- SR-54, under SC-23: axChatCloud asks whether a folder is trusted before Claude Code first works there, with Enter and Escape as no and the yes a button of its own, and the trust can be taken back.
- SR-59, under SC-24: A question of AI help runs Claude Code with no server of the folder's .mcp.json and every hook off.
- SR-60, under SC-24, SC-25: A question of AI help runs Claude Code in its don't-ask mode with no tool allowed ahead and without the working folder's local settings, so that it reads in Claude's working folder and the folders the user allowed and nowhere else.
- SR-61, under SC-26: Before axHelp starts its conversation in a folder, the files there that can make Claude Code run something by itself and that the user has not accepted are named in a notice, Cancel the answer to Enter and Escape.
- SR-62, under SC-40: An action of an axList list that runs a program is asked about before its first run and again after any change to it, with the AI caution first and Cancel the default; a run asked for through axKit Tools is asked every time.
- SR-63, under SC-31, SC-40: A list action's program is never found in the list's own folder or off a drive of this computer.
- SR-64, under SC-32, SC-40: A list action takes the item's values as single arguments; a .cmd or .bat program runs through cmd.exe under SR-46, any other with no shell.
- SR-65, under SC-41: axList never opens a link between items that is not relative or that leads off this computer.
- SR-66, under SC-40, SC-41: Only in a folder on a drive of this computer does axList start a shell, Claude Code, or a list action's program or command.
- SR-67, under SC-5, SC-44: A workflow of axWorkflow that names a sensitive app cannot run, and no step of a run reaches a sensitive app's window.
- SR-68, under SC-44: A step of a workflow run from axWorkflow's window never writes outside its run's folder, by its file, mkdir and silence steps as their paths read; and a run step's command, a step's write under the home of the run's windows, a start line that holds --claude or names that home by {temp}, as its words read, a record path that is not a full path in the run's folder, and a live run are named in a question first, Cancel the default. What the workflow's keys make a window do, a window's own question answered among it, is not asked about, and a link or junction inside the run's folder is not seen.
- SR-69, under SC-33, SC-34, SC-63, SC-82: In a test run that is not live, axKit starts no real Claude Code, runs no installer and checks for no update. No test run adds axKit to the user's Claude Code or writes any file of the user's own programs.
- SR-70, under SC-31, SC-49: axPass hands the master password only to KeePassXC's tool from its install folder, or to one signed by KeePassXC's publisher.
- SR-71, under SC-45: A viewer never opens a file that would run when opened: a program, a script, a shortcut or an installer.
- SR-72, under SC-41, SC-92: axPass opens an entry's address only when it is an http or https address, and an entry's path that looks like an option reaches the tool as a path.
- SR-73, under SC-47: In axTerminal, a prompt mark or a folder counts only when it carries the secret of the shell's start.
- SR-74, under SC-45: Files taken out of a downloaded zip keep the zip's mark of the web.
- SR-75, under SC-45: A link inside a folder being compressed is left out of the zip, never followed.
- SR-76, under SC-45: axFile's Extract refuses a zip whose entry would land outside the new folder, and writes over no file.
- SR-77, under SC-46: axRead reads a document's XML without a DTD and without resolving anything outside the part.
- SR-78, under SC-46: axRead stops a document whose parts together unpack past its limit.
- SR-79, under SC-37, SC-72: axChatLocal adds its firewall rule only at the user's Add the rule now, through Windows' own PowerShell by its full path, and only for llama-server.exe on a drive of this computer.
- SR-80, under SC-29: An MCP server of axMCP is asked about at its first start by the whole of what would run, and its agreement counts for that definition alone.
- SR-81, under SC-6: A hidden field's text (a password) is never read out to a program: it is read as "protected", as NVDA reads it, and so is a password or user name field of an item through the typed tools.
- SR-82, under SC-49, SC-73: axPass's master password and a new password reach KeePassXC's tool only on its standard input, never on a command line.
- SR-83, under SC-50, SC-73: A password or user name copied by axPass goes to the clipboard marked private, kept out of Windows' clipboard history and axClipboard. In release 6, not built: a password never goes through the clipboard at all, and this rule holds a copied user name and a copied template (D-410).
- SR-84, under SC-50: A password axPass copies is taken off the clipboard after 30 seconds, at a lock and at the close, unless something else was copied meanwhile. In release 6, not built: no password is copied, so there is none to take off (D-410).
- SR-85, under SC-49: axPass asks Windows to leave the heap out of its crash report.
- SR-86, under SC-18: axPass's and axClipboard's windows ask Windows to leave them out of pictures of the screen: a screenshot, screen sharing, a recording. In release 6, not built: the window of every protected app, axAI among them, is left out of every picture of the screen (D-977).
- SR-87, under SC-18, SC-25: axHelp's screenshot key takes no picture while a sensitive app's window is in front or over the window in front.
- SR-88, under SC-39: What axChatLocal keeps on disk of a secret (a server's key, a kept conversation, a system prompt) is encrypted for the Windows account with a purpose of its own. In release 6, not built, and the assistant's: the key of a model server is kept only once the server has accepted it, is sent to that address alone, is never shown again, and is forgotten by itself when the server refuses it.
- SR-89, under SC-51, SC-79: axPass locks its database when Windows locks, the user switches away or disconnects, and when the computer sleeps.
- SR-90, under SC-51, SC-79: axPass locks its database after the idle minutes the user chose in Options (Lock after): no key or mouse move anywhere in Windows.
- SR-91, under SC-25, SC-57: What axKit records of a sensitive app (recent actions, a notice's record, the log of axKit Tools) is fixed words of the code, never the user's data. A command whose name is the user's own words, an entry of a list of their things, is recorded and said to others by its menu and its number ("Open recent file, entry 2"), never by its name, in every app and also when a program ran it. A window whose announcements can carry the user's content (a conversation with an AI, a shell's output, a protected app) gives its commands and the titles of its dialogs to the recent actions, never what it said. A report from a protected app's window names the app alone, never the window's title, with the box for more detail checked too. It says the kind of control in focus and its place, never a name.
- SR-92, under SC-57: A report from a sensitive app's window takes no line of the log.
- SR-93, under SC-52, SC-53, SC-74: axClipboard keeps its history in memory alone, leaves out a copy marked private, and writes no copied text to a file or the log.
- SR-94, under SC-57: Copy diagnostics replaces the account's name, paths, e-mail addresses and ids before it puts the text on the clipboard.
- SR-95, under SC-57: A start's --message text is written in the log as its length alone.
- SR-96, under SC-57: A sensitive app's start line in the log counts its arguments and writes none of them.
- SR-97, under SC-34, SC-55, SC-58: axKit's own code reaches the network in four places alone: the updater, the report sender, axChatLocal's chat server and axChatLocal's download of the model. In release 6, not built: axNetwork is the one gate to the network, and every connection is an entry of it that starts shut (D-663).
- SR-98, under SC-38, SC-72: axChatLocal connects only to a server on this computer or the local network, a name only while every address it resolves to is such an address, asked again at each connection. In release 6, not built: a server may be at any address the user names, and no conversation is promised to stay on this computer (D-16). Whether a server is this computer, which alone may then be reached without https, is judged by every address its name resolves to, again as each connection is made, and before anything is sent.
- SR-99, under SC-38: axChatLocal uses plain http only when every address of the host is this computer's loopback; every other server is reached over https.
- SR-100, under SC-55, SC-56, SC-70: A report leaves the computer only after the user's own act, Send in the report form or opening Your reports, and every item waiting in the reports folder goes then, whoever wrote it; each is saved first and sealed for the maintainer's key, and nothing is ever sent plain. In release 6, not built: each report that waited is sent by the user's own Send of it, never with another (D-283). Nothing of the user's words stands outside the seal: the title the repository shows is the kind and the version alone. The seal is a fresh AES-256-GCM key for each report, wrapped with RSA 3072 OAEP-SHA256 for the maintainer's public key, a constant in the program that no file or setting can replace. Its check covers the members in the clear too, so that a sealed body moved under another install id, version or kind does not open. The tool that opens a report checks the envelope before it decrypts anything, and refuses with a sentence of its own an unknown format or method, another key's fingerprint, a malformed member and a failed check.
- SR-101, under SC-55, SC-70: The report sender reads the public block list without a token, before it sends, and sends nothing while the install or version is blocked. A block list that is missing or does not read counts as empty, so that a fault of the list never stops the reports. The reports repository's own workflow reads the same public list and closes and locks at once an issue from a blocked install or version, so that the block holds against a sender that skips the check.
- SR-102, under SC-59: Nothing is done on a report from outside until the maintainer has signed its scope; the approval's signature is checked against the pinned key. What is signed is a text of ten lines in a fixed order: the format's mark, the decision, the report, the title, the category, the item, the priority, the proposal, the SHA-256 of the harm review, the day. In it a backslash is doubled and a line end written out, so that two different entries never make the same text. The dialog, the signing and the checks read the entry's own file by the names of its values, never through the list's configuration, so that a changed configuration can hide nothing from what is signed. The text is made of the values and not of the file's shape, so an approval stands when its list is converted to another format. A closed entry verifies with any key the repository ever pinned, read from git's history; work is let through by the pinned key alone. The check says the pinned fingerprint at every run and names every commit that replaced a pinned key without the old key's signature, for good; a key beside the lists that is not the pinned one refuses the push. The assistant's script never writes a signature or the states approved and declined, and changes a closed entry in no way but done and reopen. Nothing of a report's text is committed to the repository or written into an item; the entry that stands for it says its scope alone.
- SR-103, under SC-21, SC-22, SC-84: The window answers a permission question of Claude Code's yes by itself only for what the user said yes to for this session, or in a folder where he gave full permission, which the consent file is asked about again at each such answer: each such yes is written into the conversation and said unless he switched the saying off, never for a question of Claude's own or a plan, nor for one that cannot be read, nor for a call that names, as written, a place in axKit's own folders, where the agreement itself is kept; neither is ever set or answered through axKit Tools, and the session's memory is written nowhere.
- SR-104, under SC-54, SC-78: The keys that take the text in hand, axTemplate's three (Search, Replace at once, and New template from the selected text or word, under Options, Hotkeys in its launcher), axOpen's Search programs, axClipboard's Hotkey, axHelp's Hotkey (the conversation's), and axList's Add a task through axOpen's Add a task, send no key, take nothing through the clipboard (axTemplate's keys note its text for a template's {clipboard} alone), and take nothing from a console, a password field or a sensitive app's window. Each takes through the one launch sequence (AxKit.Forms/LaunchSelection over AxKit.Forms/SelectionInFront, docs/axKit/framework.md FW-6.5), and only at its key's press, never at a start by a program. Each reads only the window it judged: UI Automation's focused element is read only when its top-level window is the window that was in front as the key was pressed (AxKit.Forms/FocusedText), so that a focus in any other window gives nothing. In a test run each takes only from a window of the run's own: its process carries the run's mark (AxKit.Core/RunMembership) and runs the run's program file (the same full path); a window of any other process gives nothing, the user's own axKit among them, run from the same file or another. A text in hand is pasted over only after its window is in front again and its place, selected, reads back as it was taken. One other reader is left, a stated limit that no refusal of this rule covers: axTemplate's launcher's Put in (docs/axTemplate/SPEC.md TP-4.2), the user's own key in the launcher each time, reads the selection of the program in front again for a template's {selection} after the launcher hides, through UI Automation at Enter (from the focused field of the window it gives the front back to, alone; in a test run that window only when it is the run's own, by the same rule) and by sending that program the copy key at Ctrl+Enter (in a test run to such a window alone), and passes none of the refusals of TP-4.9: not a console's, a password field's nor a sensitive app's window's. In release 6, not built: axKit never presses the copy key, at Put in either. Where a program gives no selection, axKit says that it found no selected text, sends no key and leaves the clipboard alone (the maintainer, 2027-01-01).
- SR-105, under SC-2, SC-3: axkit_open opens only an app whose door to axKit Tools is open, its door read again just before the broker starts it, and only on a full path on a drive of this computer that goes through no link, exists and is of a kind the app opens, handed over as a list of arguments and never as a command line. A path a program gives is brought to the one spelling Windows reads it by, forward slashes and dot parts worked out, before any check: a check that reads part by part would take a path with forward slashes as one part and pass it. The app is started by an open axKit window wherever one is open (the assistant's), and by the connector only where no window can, through the shell, so that the new window gets none of its handles: what the connector starts belongs to the asking program's processes and ends with them, unsaved text lost. The question says what opening there means: that the folder becomes the one the app works in, or that a program starts there.
- SR-106, under SC-6: What axKit Tools read of a window goes through one rule: while a notice or question withheld from them is open, a control gives its name without its value, the text and list answers give nothing and axkit_window_field reaches no field; the list of a question about a tool's own run gives its name alone; and a text field that is not the window's text for the tools gives its name, never its text. Find over a withheld dialog is withheld too, and a word typed there is not the one a later Find shows.
- SR-107, under SC-6: Every question about a run through axKit Tools, its explanation, axkit_open's question and the Licence notice with its list of agreements are withheld from axKit Tools: a program reads their title or name alone, never their text.
- SR-108, under SC-11, SC-92: A command whose question could not show what it would send is never offered to axKit Tools: Paste in axFile and the text editors, the launcher's two Put in commands in axTemplate, Run in axWorkflow and Open URL in axPass.
- SR-109, under SC-12: axChatCloud keeps at most three requests of AI assistants to run a command waiting for the user; a fourth is asked in a notice over the window instead of joining the line.
- SR-110, under SC-1: A window that is not shown, or that its user put away, answers axKit Tools nothing, the broker's hello included. Today a minimized window counts as shown and answers. In release 6, not built: a minimized window answers nothing while it is not shown (docs/axKit/SPEC.md AX-11.16).
- SR-111, under SC-1, SC-11: The door of axKit Tools is read at every request before anything of the window is read or done, and again at the user's yes to a program's command before it runs. One request is one line and one answer is one line. A command run for a program is posted to the window's thread and never called and waited on: one that shows a dialog of Windows would hold the answer until the user closes it. A failure of a call is that call's answer: it never ends the window or the connector (the assistant's).
- SR-112, under SC-9, SC-15: The text of a run through axKit Tools is one line of at most 1000 characters, typed only into a field the run's own click opened, never into a field that hides what is typed; axkit_window_field moves the focus to a field and never types, checks or presses anything.
- SR-113, under SC-10: axMCP answers a server's own request that it is not supported, on its reader's thread, tells a server that a request was cancelled, and tells it that it is initialized, without asking the send door: none carries a text of the user's or of an assistant's, the cancelled request asked the door before it went, and the initialized notice follows the initialize request, which asked the door.
- SR-114, under SC-3, SC-9, SC-11, SC-19: What a program puts before the user to decide on (a question's name and text, a command it asks to run, a path for the user's yes) shows its hidden and reordering characters written out, so that nothing stands in it unseen and unheard. The characters written out are every code point of the general categories Format, Control, Surrogate, PrivateUse and OtherNotAssigned, the line and the paragraph separator, and every default ignorable code point of Unicode, by class and never by a list. Written out as well are the braille blank (U+2800) and a combining mark whose cluster does not begin with a letter; the Hangul fillers are no letters for this. In a sentence that is read four exceptions hold, each only between characters that make it seen and never beside ASCII or a sign: U+FE0F after a picture or in a keycap, U+200D between two pictures, U+200C between two letters of Arabic, Syriac or an Indic script, and the tag characters of the flags of England, Scotland and Wales. There a joiner or non-joiner right after a virama stays too, and a keycap stays an emoji in an answer. In a command offered to run and in the label of a permission request there is no exception at all, and every space but the plain one is written out as its code: a shell may take it for part of a word. A question's name and its answers keep such a space, since Claude Code writes a no-break space after its bullets. The lines of a conversation keep their hidden characters as they are: they are only read, and pictures in the text need them. A text to be sent is said with its count of lines first, each line with its number, an empty line said as empty, and a line's own text that looks like the break between lines written out, so that no text can be heard as another.
- SR-115, under SC-41: axChatCloud's git exclude follows a .git file only to a folder on a drive of this computer, the common folder of a linked worktree as well; a share or a mapped drive is never read or written.
- SR-116, under SC-61: Every right to the foreground axKit hands on goes to one process by its id (a process it just started, the window a request is handed to, a window of a workflow's run), never to whatever process asks next.
- SR-117, under SC-62: At its start the program deletes old program files an update left behind only in the installation folder and only by the names the installer gives them (AxKit.old*.exe and an Open with link's name with .old. in it).
- SR-118, under SC-29, SC-64, SC-88: A consent file that is missing or does not read means nothing was agreed, and an agreement in it that does not read is asked again while its other agreements count. A yes that cannot be written down is said to the user, counts for that one act, and is asked again the next time.
- SR-119, under SC-46, SC-47: Input from outside is bounded where it could take the stack or grow without end: axCalc nests at most 200 deep, a JSON document 512, a terminal's escape sequence runs to 4096 characters with 64 parameters and 16 intermediates, a terminal cell holds 16 characters, a window's answer to the broker is read to eight times a window's longest text, and the redaction's e-mail pattern runs without backtracking.
- SR-120, under SC-49: A password typed into a notice's hidden field goes with the notice, whichever way it closed, and a notice without a field never holds what was typed into the last one.
- SR-121, under SC-11: The headings of the explanation of a program's request, and of its question's text, are axKit's own: a line that starts with a text not axKit's own starts no heading, no heading's underline, no code block and no comment, in the explanation of Claude Code's permission question in axChatCloud too. In a question about a path or a text a program gave, axKit's own words that name who asks come before it and again after it: the program's text never stands between the name of who asks and the caution alone.
- SR-122, under SC-12: An app is started for a program's request to open it only when the user has pressed no key and moved no mouse for three seconds, whichever window is in front; the window and the broker each ask just before starting, and a window's answer that the user is working is final.
- SR-123, under SC-50: The window scripts' command line reads no text of a copy marked private, or of a clipboard it cannot open, never writes such a copy back, and takes off what is on the clipboard at the end when such a copy was there before or is there at the end.
- SR-124, under SC-99: Every other app that holds a secret in memory asks Windows to leave the heap out of its crash report. It is asked as the first thing the app's process does, before a log, a setting or a window exists.
- SR-125, under SC-57: A line of the normal log names no path and no program: a file is written as its kind and the length of its name ("a .md file, its name 9 characters"), a folder and a program likewise, and the setting Detailed log, off at first, alone turns the names on. A program's starting line is never logged, with Detailed log on too: of it at most the program is named, under that setting alone, and arguments handed on to a program are counted, never written.
- SR-126, under SC-55, SC-57: By itself a report carries the app and its version, the commands last run, the kind of control in focus and its place, and the errors of the last day's log with their stack lines, each path and each quoted text masked: nothing that can name the user's files, folders, lists or items. More detail is the user's own choice, by a check box that starts unchecked and whose name says that it may name their files; what it adds is redacted before it is shown, and the user reads what will be sent. A report carries no recording of an outside program's stream, and a recording sent another way is read by nobody, the assistant included.
- SR-127, under SC-59: Nothing is signed while a signed field of an outside report's entry holds a character the screen reader does not speak: a control character other than a line end or a tab, a zero-width or direction character, an invisible tag character, a line or paragraph separator, a character of private use, half a surrogate pair. The refusal names the field, the character's code and its place, and tools/outside-report.ps1 ready refuses the same, so that the assistant meets it first.
- SR-128, under SC-105: A recent list and Recently closed keep and give only a whole path, a drive or a share and what follows; an entry that is anything else is neither listed nor handed to an app.
- SR-129, under SC-38: A request of axKit's to a model server, and for a model's file, uses no proxy, follows no redirect by itself, keeps no cookie, sends no credentials of Windows and reads no environment variable.
- SR-130, under SC-90: Every start of Claude Code by axKit passes the user's environment without the variables whose names begin with CLAUDE, but CLAUDE_CONFIG_DIR, so that the settings folder Claude Code really reads is followed.
- SR-131, under SC-70: The sending token is never in the source or in a file git tracks: only the release's package job, in an environment of its own that runs no test and no test package, reads it from a secret and embeds it, and the job that builds and tests never sees it.
- SR-132, under SC-38: The model's server is started with a closed list of options, each handed over as one argument, an environment of a fixed list of Windows' names and the key, inside a job of Windows that ends with the window; before the key is sent its port must listen on this computer alone and a request without the key must be refused.
- SR-133, under SC-64: A file that names one thing twice, the case of the names aside, is read as one that cannot be read: axKit never picks one of two values, and for a file that grants something this means that nothing is granted.
- SR-134, under SC-17: A request of a program that was given up is never carried out later, and an outcome that is not known is never told as "not done".
- SR-135, under SC-47: Of what a shell prints, only the prompt marks, the folder and the colour questions do anything: no sequence reads or writes the clipboard, opens a link or sets a title that is used.
- SR-136, under SC-100: A start that ends its app's other copy ends only processes of this very program file, in this session, started as the part that is to end.

## Retired ids

- SC-97: A program given Read in an axChatLocal window would have read the conversation with the local model. The change that would have opened that window, of 2026-12-24, is dropped since 2026-12-31: axChatLocal stays closed as a sensitive app until it joins axAI, a protected app, so no program is given Read there (docs/axKit/SPEC.md AX-11.25).
