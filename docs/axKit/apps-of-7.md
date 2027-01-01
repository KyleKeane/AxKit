# The apps of 7, one letter each

**Architectural canon.** The maintainer, 2026-12-30: these apps "will be the units of everything and should be
treated with extreme respect as architectural canon unless something drastic happens in the future i will stick with
this". Every inventory of axKit (the commands, the capabilities, the components, the workflows, the keys, the data
places, the outside calls) is to be reframed around them; a change to this list is his alone.

The names of axKit's apps from release 7, confirmed by the maintainer on 2026-12-30 ("i really like this please lock
this in"): one plain word each, every first letter different, so that ax and a letter names one app. Each entry has
the app's core features and where it comes from: the code it is built from when that code exists today, or "New"
when nothing of it is written. Five plain renames are done (axOpen, axList, axWorkflow, axClipboard, axRead); nothing
else here is built. The plain renames happen once, before layer a records its baseline, as a fresh start ("old words should not work after the rename ... you should not try to keep
old crap that is deprecated": no former command words, no aliases). Every join is made in release 6, at layer e (his answer of 2026-12-31, "Every
join in 6"): axAI, axEdit, axFile with the player, axSettings with axProcess, and axVault. Four new apps get a small
first form in 6, each with only the parts that need a home then: axInbox in layer c, axSettings and axNetwork in layer d,
axUtilities in layer e ("All four, small"). Every other new app is a design of 7, with its item (plan.md, "Later apps"). A behaviour of a built app is its own `SPEC.md`'s, never this page's.

## The rules every app keeps

The maintainer's decisions of 2026-12-31, decided and not built; the bundle's `SPEC.md` holds the requirement where one
is named. An app's entry below never says otherwise.

1. **An app is local or it is connected, whole.** A local app makes no network request at all, and there is no
   permission in it that would let one through: an optional network feature is essential to its app or it is removed. No
   window is local and connected at once ("it will be too confusing"). Connected: axAI, axBrowse, axMail, axNetwork
   and axTerminal (the maintainer, 2026-12-31: the shell's commands reach what they reach). Every other app is local.
   One local app has steps that run a command, axWorkflow, and each goes through one function that hands it to
   axTerminal, from release 6 on: there it is flagged, asked and stopped by the switches. No other app runs one. Opening a file, a link or a program the user picks
   hands it to Windows and is no request of the app's (axOpen, axFile and the like); axVault runs KeePassXC's tool,
   which reaches nothing.
2. **An access layer** is an interface with clear boundaries over an outside program, which does what it does on its own
   terms. Connected or not is a separate fact about the app.
3. **axAI is connected, always.** It promises of no conversation that it stays on this computer, a local model's
   included, since an MCP server a model is given is an outside program. A chat says which AI gets the words. The one
   helper with a promise is axHelp. axAI connects to any endpoint the user names: a cloud agent, a model on this
   computer, on the local network or on another computer.
4. **axHelp is local, with no AI, and nothing reaches it.** It hands a request to axAI and gets nothing back: one way. No
   axKit Tools, no MCP and no API ever reads or controls it. A window's own axHelp, a request form inside an app, acts in
   that window alone and strictly under that window's permissions; only the axHelp app holds more than a window does.
   No other asker does: a workflow, stored and locked or not, stays inside the permissions of the windows it acts in,
   and its lock saves only repeated questions about what they already allow. One exception is named: a stored workflow
   of the user's own may end or restart the screen reader, or end one of axKit's own processes, asked by a grave alert
   at every run; no program, AI or draft may. No workflow reads an encrypted database: a step that needs a secret
   stops, and the user puts it in with axVault's own key (both the maintainer's, 2026-12-31). The specification of the
   window's helper is written after the local axHelp is built.
5. **AI help is retired** (Shift+F1, Claude's answers inside a window). Claude leaves every window but axAI's; what stays
   is Add axKit to Claude Code, which moves to axAI.
6. **What is open to edit is held** by its window from opening to closing, against every program; another's change comes
   through the window (SPEC AX-11.24): to what the user is on, by the window's commands, heard; to anything else, at
   once, under the window's permission, said, logged and taken back by Ctrl+Z. No inbox holds such a change. A window that only reads holds nothing: it shows the copy it read and says that
   copy's time.
7. **What axKit keeps is one file**, plain or encrypted, a zip of JSON with an extension of the app's own (SPEC
   AX-11.25). Shared formats, Markdown and JSON among them, stay the files they are.
8. **Settings are inherited**, axKit's value and then the app's own; two switches of all of axKit, one for AI and one for
   the network, stand above every value (SPEC AX-5.13; the maintainer's later answers of 2026-12-31). **AI off** stops
   axAI and all of axKit Tools, scripts included: every AI conversation ends, no AI program starts, and no request
   reaches any window through axKit Tools. The user's keys, their own workflows and axHelp go on. **Network off** refuses
   every request axKit makes off this computer and starts no cloud AI's program, no MCP server made by others, no
   installer, and no command a workflow hands over. A model on this computer still answers, and that alone. A program
   the user runs in axTerminal can still reach the network, and axKit says so as the switch is turned off. Permissions alone go down to the window, and everything starts
   closed: opening a window is the moment of informed consent. An AI needs two things open: axAI says which AI has which
   tools, the window says what any program may do in it, and the stricter wins. An AI started outside axKit meets the
   window's permissions alone.
9. **Every MCP tool is one row of the same shape**: its name, what it says it does, the values it takes, its permission,
   what it runs. axKit Tools are the locked exemplar, a list that can be read and not edited. axUtilities' own
   functions are rows too, each off until it is turned on in axAI.
   axWorkflow's MCP offers workflows the same way, one row a workflow, run by name (its entry, below).
10. **A contract is a table, written as rows in C#**: the apps, the keys, the commands, the settings, the places, the
    connections. Code names a row, so that the compiler holds it, and never repeats a row's words.
11. **An app is protected or it is ordinary, whole** (SPEC AX-11.25). A protected app is closed to every program for good
    and left out of pictures of the screen: axAI, axClipboard, axHelp, axInbox, axSettings, axVault and axWorkflow. What
    may reach into one is named here and nowhere else: axHelp and the user's own key put a request into axAI, with
    nothing coming back; axWorkflow's MCP names and runs the workflows the user offered, and reads and changes none.
    What an outside AI's program keeps in files of its own is not axKit's to seal, and axAI says so.
12. **axKit can do without NVDA** (the maintainer, 2026-12-31; built after 6). Everything a user hears is an event, so
    that all of it can go to another program or to axKit's own voice. The protected apps are spoken by axKit's voice
    alone. One command in the axKit menu of every window turns the voice on or off for all of axKit, and the choice is
    kept; axKit never looks for a screen reader, and nothing switches by itself. A setting, off at first, lets the
    protected apps give their text to no other program while the voice is on.

### What moves by rule 1

From the audit of 2026-12-31 of every network and file feature. Worked out by the assistant and
agreed by the maintainer the same day ("i think you got all the right decisions"); not built:

| Feature | From | To |
|---|---|---|
| Update check, only when the user asks for one: axKit never looks by itself (the maintainer, 2026-12-31) | every window | axNetwork |
| Update download, Install it now | every window | axNetwork |
| Sending a report (F4 stays and writes the sealed report) | every window | axNetwork |
| Add axKit to Claude Code | every window | axAI |
| The model's download | axChatLocal | axNetwork |
| Actions that run a program | axList | axWorkflow, the action naming a workflow |
| Web request | axData, planned | axBrowse, its answer saved as a file (his word) |
| A service's calendar kept in step | axPlan, planned | gone; a calendar file is imported |

The assistant's recommendations, told to the maintainer and theirs to change: a link in the user's own text still opens
the browser, at the user's own key; a script, whatever it needs, is a step of a workflow and runs in axTerminal; Git's
GitHub side has no app and is typed in axTerminal until Git's return is designed; the update of axKit is axNetwork's,
and so are the installers of outside programs (KeePassXC, llama.cpp), which the app that misses one only names.

## Two doors, held hard

His word with the names: network connections "extremely managed through axnetwork", and AI "extremely controlled
through axai".

- **axNetwork is the one door to the network.**
  - Every connection axKit makes is an entry of axNetwork's list: what it reaches, which app asked, whether it is
    open, what has crossed. Shut until the user opens it; closing it disconnects at once. What it keeps of the
    opened connections is encrypted (SPEC AX-11.25).
  - Only the connected apps make requests, each from its own process through the door; axKit's own are made by axNetwork.
    They pass through it in code: the update check and download, the report sender, a chat server on
    the network, the model's download, and later axBrowse, axMail and GitHub. Today each is
    marked by its "Outside call" comment (B-17) and listed in `outside-calls.md`: those are the places it takes over.
  - The programs an access layer starts (Claude Code, a shell, Git, an MCP server) reach the network themselves.
    axNetwork holds them by whether they start at all (their entry opened first) and, a question for the design,
    by a Windows Firewall rule per program.
  - A connected app whose connection is shut says so and names axNetwork. A local app has none to shut.
  - His picture: a gate in a wall, "a real world thing to help people think about their vulnerabilities".
  - Events leave axKit by it alone (the maintainer, 2026-12-31; after 6): axSettings holds the rules of which apps,
    which events and which fields leave, each window applies them itself, and axNetwork sends what it is given and
    filters nothing. Nothing of a protected app leaves.
- **axAI is the one door to AI.**
  - Every AI that axKit lets act or speak is started, set and seen in axAI: a cloud agent (Claude Code, later a
    second agent of the same kind), a local model, the rewrite key's program.
  - Which AI has which MCP tools, axKit Tools among them, is granted in axAI, and one list there shows every grant;
    revoking one ends it. The window an AI acts in must be open as well (rule 8).
  - Rule 11 holds everywhere an AI's words or requests reach the user: the caution from `AiCaution`, never written
    afresh. axHelp itself has no AI (its local design, no neural network); where it would ask one, it offers to send the request
    to an axAI chat, one way.
  - An AI reaches the network only through axNetwork: an AI's connection is an entry there like any other.

## The network, app by app (the inventory, 2026-12-30)

His word: "we should start with an inventory of network calls that other apps might need, i think they should have
none if at all possible and i do like the routing through the single app for small things".

- **The door is already one place in the code.** Every network request axKit's own code makes is made by a client
  of `AxKitHttp` (`src/AxKit.Core/AxKitHttp.cs`), and every request of those clients passes one handler,
  `NetworkDoor`, as it is sent; no other code makes a request (AX-11.11; `outside-calls.md` lists every one). So his
  question, whether axNetwork switches an app's connection off or carries its data between windows, has a plain
  answer: no window carries another's data. Each connected app's request goes out from its own process through the shared
  door; the door asks axNetwork's state (open or shut, per connection) before it lets the request go, and writes
  what crossed to the record axNetwork reads. Switching off and routing are the same backend: the door. axNetwork is
  the window over it.
- **Today: 13 network requests, under three targets** (`outside-calls.md`):
  - GitHub: the update check, the update's download, the report sender and the public block list it reads first.
    Shared by every app: the "small things", each one connection of axKit's own in axNetwork's list.
  - Chat servers: axChatLocal's server on this computer or the local network (its models, the conversation).
  - Hugging Face: axChatLocal's one download of the model, on the user's press.
- **Programs that reach the network themselves**, started by an access layer, outside the door: Claude Code
  (axChatCloud, axHelp), the shell and every command typed in it (axTerminal), MCP servers (axMCP; remote ones are
  never started today), and the installers of Install it now. What Windows opens for a file or a link the user picks
  is no request of the app's and has no entry (rule 1). axNetwork holds the programs above by whether they start at all (their entry opened first) and, a question for the design, by a Windows
  Firewall rule per program (axKit writes one today, an outbound block for axChatLocal's server, with the user's
  administrator yes).
- **What each app of 7 needs**:
  - None, the network never reached: axClipboard, axData (his word of 2026-12-31), axEdit, axFile, axGraph, axHelp, axInbox, axJournal, axKeep,
    axList, axOpen, axPlan, axQuiz, axRead (text from pictures is Windows' own reader, on this computer), axSettings
    (Wi-Fi and Bluetooth are Windows' own settings, not a request of axKit's), axVault, axXray, axZip.
  - Through axNetwork's door: axAI (a cloud agent's program, a chat server anywhere), axBrowse (pages),
    axMail (mail and messaging services), GitHub's side of Git (push, pull, issues; its app is open).
  - Programs the user starts, reaching what they reach: axTerminal's shell, and the commands axWorkflow's run steps
    hand to it; each start the user's act, shown in axNetwork as a program that may reach the network.
  - axKit's own, today in every window and moving to axNetwork: the update check and download, the report sender, the model's download.

## The apps

From one app to another (2026-12-31): Ctrl+F1 in every window opens a short list of the apps, and an app's letter
below opens it; the Ctrl and Ctrl+Shift function keys of today's Apps menu go.

More keys are the same in every window (the maintainer, 2026-12-31 and 2027-01-01): F12 goes to what waits for an
answer and Shift+F12 opens the list of notifications, over a full-screen program in axTerminal too, while Ctrl+Tab alone
moves between the parts of a window;
Alt+Shift+F1 ends every permission given for a session, in every axKit window at once, and says what it ended; Alt+F2 to
Alt+F12, but for Alt+F4, stay without a use until the maintainer asks for one. A program's or an AI's text on the
clipboard asks every time, and no box ends that question.

- **A, axAI**: every conversation with an AI, and every AI's permissions
  - Core features
    - Conversations with a cloud agent (Claude Code) and a local model, one window, connected as a whole (rule 3); each
      conversation says which AI gets the words and never moves from one to another.
    - The MCP servers' tools: see what a server offers, run a tool by hand, give a tool to an AI.
    - The one list of every AI's grants (above).
    - A key from anywhere brings a list of the conversations, to go back to one by typing its name; another key sends the
      selection or a screenshot to one. What axHelp sends arrives the same way, one conversation the default.
    - One window (his answers of 2026-12-31): the MCP servers and the grants are two one-page forms over it, never a
      window of their own: one form installs, turns on and off and removes the servers; one form for each AI
      gives it Closed, Ask, Read or Read and control over axKit's own tools, and Closed, Ask or Allowed over each server
      made by others, since only that server says what its tools do. Closed: refused, and no alert reaches the user. Ask:
      nothing is given, each request is a question. Read: reading goes without one, anything else is asked. They are the
      window's own permissions said short (SPEC AX-11.18, where Ask is on by itself too). Where axAI and the window would
      both ask about one act, the user is asked once, in the window it acts in, with the AI named.
    - The AIs are named entries (2026-12-31): a name, where it runs (a program, a server's address, a model on this
      computer), the model, and its tools. They are the shared list, with axList's sections and filters, inside the one
      window, as the servers and the conversations are. One model may have several entries. Every conversation with an AI
      has that AI's tools, no more and no fewer. A new conversation asks which AI, the last one first, and a folder where
      that AI works in one.
    - A question about a tool: No, where the focus starts, this once, this conversation, always; always changes the
      AI's entry and takes the harder gesture of a grave alert (SPEC AX-11.20), and the caution of rule 11 of the root notes comes first. No MCP editor inside axAI
      and no editor nested in a form: the servers are one more shared list inside axAI, with axList's keys, sections and
      filters, a server made from a template. It is not a list of axList's, where a program the user allows may change an
      item: a server's entry holds the command that starts it (the maintainer, 2026-12-31, "Inside axAI"). axMCP is
      redesigned from the ground into these forms. Where every MCP tool is kept is rule 9.
    - Protected as a whole (his answer of 2026-12-31, "Closed for good"; rule 11).
  - From the codebase
    - axChatCloud (`src/AxChatCloud`, the conversation window over Claude Code's stream) and axChatLocal
      (`src/AxChatLocal`, a local server, kept conversations, the model download), merged at layer e (item "axChat:
      the two chat windows become one app at layer e").
    - axMCP (`src/AxMCP`, the navigator of MCP servers and their tools).
    - The caution (`AxKit.Core/AiCaution`), the permissions of axKit Tools (`docs/axKit/mcp.md`).
- **B, axBrowse**: the web, read as text
  - Core features: a page as headings, links and paragraphs to read like a transcript; follow a link; no web view
    (B-10); every page through axNetwork.
  - From the codebase: New (the AxWeb idea of 2026-10-23); the reading keys of axRead.
- **C, axClipboard**: the history of what you copy
  - Core features: kept in the background; one key from anywhere brings a search over everything copied, newest
    first; Enter pastes into the program you were in; protected.
  - From the codebase: axClipboard (`src/AxClipboard`, the hotkey window), renamed from axClip.
- **D, axData**: data as tables
  - Core features: spreadsheets (CSV and the common sheet formats) read row by row and cell by cell, and changed;
    a database's tables and a query field (SQLite); a budget as one kind of sheet.
    Local only: a web request is axBrowse's, its answer saved as a file that axData opens. Its features are to be
    thought through with the maintainer before anything is built. No calculator of its own: "i do not want to try to handle calculations ourselves".
  - From the codebase: New (axSQL, axHTTP and axBudget of the plan); the list and the item window.
- **E, axEdit**: every text file
  - Core features: Markdown, plain text and JSON in one editor; navigation by heading, paragraph, list item and JSON
    structure; Ctrl+Enter adds a section or a list item; the line number on a key; JSON's Format and repair.
  - The keys (2026-12-31): the file decides, dead simple. A key keeps one idea in every file ("the next unit of this
    kind"), and the file's type says what the unit is; the keys every type shares are stated apart and unified as far
    as they go. Decided one by one the same day, not built:
    - The arrows: Alt acts on what the caret is on, Alt+Shift on its parent, in every file, Right and Left a level in or
      out with everything under it. One heading line's own level is in the Format menu.
    - Ctrl+H is the next name, a heading or a JSON key, and Ctrl+1 to Ctrl+6 the next at that depth; Ctrl+K is a link and
      nothing else; Ctrl+L a list or an array, Ctrl+I its item; Ctrl+P a paragraph and nothing else. Shift with each goes
      back.
    - Ctrl+Enter adds another of what the caret is in, in every file; Ctrl+S alone saves.
    - Ctrl+N makes a file of the type in hand, F6 says when the file was last saved and Shift+F6 when it was opened (the
      maintainer, 2027-01-01).
    - Ctrl+D, in JSON, opens the values to choose from; the keys that stepped through them, and Ctrl+M, go.
    - A key whose kind this sort of file has none of says so in a few words ("No tables in a JSON file"), and the caret
      stays. No key does something else because the file is another.
  - From the codebase: axDown (`src/AxDown`) and axJSON (`src/AxJSON`), both on the text editor shell
    (`TextEditorForm`), joined at layer e.
- **F, axFile**: files and folders, and playing them
  - Core features: one folder as a plain list; open, rename, delete, cut, copy, paste, new folder; play the folder in
    view, audio and the sound of a video, with no picture (the maintainer, 2026-12-31), as an album or an audiobook. Played in the folder list itself (2026-12-31): Enter
    plays the file you are on, then the rest of the folder as its playlist, and Ctrl+P pauses and goes on (the
    maintainer, 2027-01-01); a short status of what plays; no list of the player's own. The address field always stands
    above the list, and Ctrl+T makes a new Markdown file (the maintainer, 2027-01-01). A folder opened with axKit and no app named opens here (the
    maintainer, 2026-12-31).
  - From the codebase: axFile (`src/AxFile`); the player from axMedia (`src/AxMedia`), joining it (item "axFile plays
    a folder of audio and video").
- **G, axGraph**: mind maps
  - Core features: things and the links between them, moved through by keys, each with its details; later, graphs of
    numbers.
  - From the codebase: New (the far-future window for things and their links, `framework.md` FW-4.13).
- **H, axHelp**: the local helper
  - Core features: a request in plain words answered by rules, from axKit's own documents and commands; its rules as a
    list the user changes; guided learning. No AI of its own. It takes the selection and a screenshot, and handles both
    here. When no way of it fits, it says so and offers a list of ways to try, sending the request to axAI among them.
    Its window is a conversation, opened by its key from anywhere (the maintainer, 2026-12-31).
  - From the codebase: axHelp (`src/AxHelp`, a hotkey window over Claude Code today), rebuilt local (plan
    `local-help.md`); its Claude Code part goes, and a conversation with Claude is axAI's.
- **I, axInbox**: every notification in one list
  - Its first form, in 6: the requests of programs that wait for the user's answer. Protected, since it carries answers.
  - Core features: Windows' notifications and axKit's in one list, newest first, read, acted on, cleared.
  - From the codebase: New (the far-future "one list of notifications"); axKit's own events (`EventKind`).
- **J, axJournal**: a dated journal
  - Core features: entries written and read back by date; local only.
  - From the codebase: New.
- **K, axKeep**: quick capture
  - Core features: one key from anywhere, type or paste, Enter, and it is kept, like a post-it note; the notes newest
    first, moved to axList or axJournal, or thrown away.
  - From the codebase: New; the hotkey window.
- **L, axList**: lists from templates
  - Core features: a plain list to full task management, by template; one file per list, held whole while it is open
    (rules 6 and 7); sections inside a list, one level; lists filtered and sorted; a search saved as a list; an
    archived item in the section Archived of its own list.
  - From the codebase: axList (`src/AxList`, the item window), renamed from axTask.
- **M, axMail**: mail and messages from people
  - Core features: mail read and written; later messaging services, as each allows a client of one's own; every
    connection through axNetwork.
  - From the codebase: New (axMail and axMessage of the plan).
- **N, axNetwork**: the one door to the network (above)
  - Its first form, in 6: updates, the installers, sending reports, the model's download, and the list of connections.
  - From the codebase: New; the Outside call comments and `outside-calls.md`, the updater, the report sender.
- **O, axOpen**: open what you had
  - Core features: one key from anywhere; the apps and programs, the recent files, the recent folders, each its own
    list on its own key, never one search filtered awkwardly (his caution).
  - From the codebase: axOpen (`src/AxOpen`, the hotkey window), renamed from axStart; axRecent of the plan joins it.
- **P, axPlan**: the calendar and the plan of the day
  - Core features: the days and their appointments; the free time in whole blocks; the plan of the day from
    axList's work.
  - From the codebase: New (axCalendar and the plan of the day of the plan). A calendar comes in as a file; none is synced.
- **Q, axQuiz**: interval practice
  - Core features: collections of anything to learn, each asked again after an interval that grows or shrinks; the
    key curriculum as one set.
  - From the codebase: New (the practice app of 2026-12-20); the item window.
- **R, axRead**: read a file without changing it
  - Core features: the text of a file and nothing beside it, read-only, with the jump letters of every text,
    over a copy whose time it says (rule 6), a change of the file told unless a setting turns that off; the text taken out of a zip, a PDF, a Word document or a picture (the
    extraction tool).
  - From the codebase: axRead (`src/AxRead`, the text editor shell), renamed from axPreview.
- **S, axSettings**: every setting in one place
  - Its first form, in 6: the forms of Settings and Permissions, and the encrypted record of the permissions and the
    agreements given; axProcess joins it at layer e. Protected, the programs running included.
  - Core features: axKit's own settings; Windows' settings, Wi-Fi and Bluetooth first; the programs running, the
    services and the programs that start at sign-in. The rules of the events that leave axKit, and how axKit speaks: a
    screen reader, a speech program of the user's, or a voice of axKit's own.
  - From the codebase: axProcess (`src/AxProcess`) joins it; axKit's settings today in each window's Options.
- **T, axTerminal**: the command line
  - Core features: your shell's output as a transcript, your commands passed to it; a command an AI handed in says
    so first (rule 11).
  - From the codebase: axTerminal (`src/AxTerminal`), as it is.
- **U, axUtilities**: small helper functions
  - The contract (the maintainer, 2026-12-31: "axutilities is just helper functions and does not run any network or ai
    code"): a utility takes a value and gives a value back. It touches no file, no window, no program, no network and no
    AI. A workflow or an AI may call one, and that gives the caller no power it did not have.
  - A utility of the user's own is a recipe of building blocks axKit provides, data and never code. One that is shared is
    a file, and arrives as a draft to read and accept, as a workflow does. Code of the user's own is a script, and a
    workflow runs it.
  - Its first form, in 6: axCalc's functions.
  - Core features: one list of small tools, each with a clear interface, run from the list or a key of the user's. A large collection of single-page utilities, each launched on its own: converters, number bases,
    simple math (2026-12-31, the maintainer's word: "axutilities should be plural ... the one place to try to gather extra little
    bits of useful thngs"); each can be offered to an AI as a row of axUtilities' MCP.
  - From the codebase: New; the functions of axCalc (`src/AxCalc`).
- **V, axVault**: passwords, secrets and templates
  - Core features: passwords and secrets kept encrypted; templates put in where the caret is; a folder of the user's files sealed as one file. One
    meaning per key for every entry (2026-12-31): Enter opens it, Ctrl+Enter copies its main value, Ctrl+N makes one,
    Delete archives it; a second value has its own key. In the window that comes up over another program, Enter puts in
    the user name and Ctrl+Shift+Enter the password, that one in a password field alone. A forgotten master password
    means what it sealed is lost: there is no second way in. The editor's link, table and code block are templates here
    (the maintainer, 2026-12-31). Protected as a whole.
  - From the codebase: axPass (`src/AxPass`) and axTemplate (`src/AxTemplate`), joined (item "axPass: axTemplate
    folds into axPass"), renamed.
- **W, axWorkflow**: workflows
  - Core features: workflows as lists of steps, read and run, a script or a command among the steps, from
    the list or a key of the user's; later found by the workflow discovery program.
  - Sections and filters as axList has them, the same shared list, so that the user groups and orders the workflows.
  - An MCP of its own (the maintainer, 2026-12-31): one row a workflow, its name, what it does and what it takes. A
    workflow is run by name, one at a time; its steps are never read or changed that way.
  - Two switches, both off at first: *offered to axHelp*, which runs it by name, and *offered to AI*, a row of the MCP
    that axAI can then give to an AI. Each workflow has them, and so has a section, for everything in it; a workflow's
    own value wins, and an inherited one says which section it is from. Putting a workflow into a section that offers
    says so. The user's own save is the consent to what they changed, so the switches stay as they are.
  - No program ever changes a workflow that is there, or puts one in (rule 11). An AI, or a person who shares one, gives
    an ordinary file, which the user opens in axWorkflow with their own hands. It is a draft, which waits in a section of its own, marked with who it is from, that no switch covers and nothing runs, until the
    user has read what differs, and every window and command it uses, and accepts it; the workflows rest in one encrypted file, whose seal is the signature;
    axKit's own are read-only, and a copy of one is the user's.
  - axKit's own workflows are listed in every window, as its commands are. The switch *offered to axHelp* is on from the
    start for them alone; *offered to AI* is off for all (the maintainer, 2026-12-31).
  - The user writes a workflow of their own in a form for each step, the app and the command chosen from lists (the
    maintainer, 2026-12-31).
  - Whoever starts it, a run stays inside the permissions of the windows it acts in (rule 4), with one exception: when the
    user presses Run on one of axKit's own, that is enough for that run in that window, and what would ask by hand still
    asks (the maintainer, 2026-12-31). Protected.
  - From the codebase: axWorkflow (`src/AxWorkflow`), renamed from axAutomate.
- **X, axXray**: look inside a window NVDA cannot read
  - Core features: a window's objects and what UI Automation sees of each; later, the screen parser that finds an
    inaccessible window's objects and acts on them.
  - From the codebase: New.
- **Y**: free.
- **Z, axZip**: archives
  - Core features: zip a folder, take a zip apart, read what is inside before taking it out.
  - From the codebase: axFile's zip and unzip, moved into an app of its own.

## Retired, and out of the list

- axCalc (`src/AxCalc`) is retired once axUtilities has all its functions, at layer e: no calculator app of axKit's own; its number bases and simple math
  become utilities of axUtilities (2026-12-31).
- axAudio, an audio workshop, was considered and left out.
- Not apps, so no letter: the rewrite key (its program chosen in axAI), axKit's own file and folder picker (a piece
  every window uses), the axKit Tools broker. "axKit" stays the bundle's name and its command.
