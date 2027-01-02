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
   hands it to Windows and is no request of the app's (axOpen, axFile and the like). In release 6 axVault starts
   no program (the maintainer, 2027-01-01).
2. **An access layer** is an interface with clear boundaries over an outside program, which does what it does on its own
   terms. Connected or not is a separate fact about the app.
3. **axAI is connected, always.** It promises of no conversation that it stays on this computer, a local model's
   included, since an MCP server a model is given is an outside program. A chat says which AI gets the words. The one
   helper with a promise is axHelp. axAI connects to any endpoint the user names: a cloud agent, a model on this
   computer, on the local network or on another computer.
4. **axHelp is local, with no AI, and nothing reaches it.** No name and no text calls it AI help or makes it sound
   like AI (the maintainer, 2026-12-29). It hands a request to axAI and gets nothing back: one way. No axKit Tools, no
   MCP and no API ever reads or controls it. A window's own axHelp, a request form inside an app, acts in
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
   once, under the window's permission, said, logged and taken back by Ctrl+Z. No inbox holds such a change. A change
   that does not come through the window is refused at once and logged, never queued or merged. A second window of the
   user's own on the same thing is read-only (the maintainer, 2026-12-31). A window that only reads holds nothing: it
   shows the copy it read and says that copy's time.
7. **What axKit keeps is one file**, plain or encrypted, a zip of JSON with an extension of the app's own (SPEC
   AX-11.25). Shared formats, Markdown and JSON among them, stay the files they are. A file is plain except where the
   user encrypts it and where it is always locked; encrypted files are built in release 6 (the maintainer,
   2026-12-31). No clock removes anything axKit keeps: nothing is deleted for its age unless the user turns that on
   (the maintainer, 2027-01-01).
8. **Settings are inherited**, axKit's value and then the app's own; two switches of all of axKit, one for AI and one for
   the network, stand above every value (SPEC AX-5.13; the maintainer's later answers of 2026-12-31), in axSettings and in
   every window's menu, where they are only turned off. **AI off** stops
   axAI and all of axKit Tools, scripts included: every AI conversation ends, no AI program starts, and no request
   reaches any window through axKit Tools. The user's keys, their own workflows and axHelp go on. **Network off** refuses
   every request axKit makes off this computer and starts no cloud AI's program, no MCP server made by others, no
   installer, and no command a workflow hands over. A model on this computer still answers, and that alone. A program
   the user runs in axTerminal can still reach the network, and axKit says so as the switch is turned off. Permissions alone go down to the window, and everything starts
   closed: opening a window is the moment of informed consent. An AI needs two things open: axAI says which AI has which
   tools, the window says what any program may do in it, and the stricter wins. An AI started outside axKit meets the
   window's permissions alone: axKit manages its own windows and apps, not the programs behind them, so what the user
   gave an AI elsewhere is neither blocked nor changed (the maintainer, 2027-01-01; SPEC AX-11.16). No client is
   paired with axKit Tools: every call through them is logged with the asking program's name, and a command that acts
   outside its window asks first (the maintainer, 2026-12-31).
9. **Every MCP tool is one row of the same shape**: its name, what it says it does, the values it takes, its permission,
   what it runs. axKit Tools are the locked exemplar, a list that can be read and not edited. axUtilities' own
   functions are rows too, each off until it is turned on in axAI.
   axWorkflow's MCP offers workflows the same way, one row a workflow, run by name (its entry, below).
10. **A contract is a table, written as rows in C#**: the apps, the keys, the commands, the settings, the places, the
    connections. Code names a row, so that the compiler holds it, and never repeats a row's words.
11. **An app is protected or it is ordinary, whole** (SPEC AX-11.25). A protected app is closed to every program for good
    and left out of pictures of the screen: axAI, axClipboard, axHelp, axInbox, axNetwork (the maintainer, 2027-01-01),
    axSettings, axVault and axWorkflow. What
    may reach into one is named here and nowhere else: axHelp puts a request into axAI, and the user's own key a selected
    text, never a picture, with nothing coming back; axWorkflow's MCP names and runs the workflows the user offered, and reads and changes none;
    axHelp runs a workflow by its name, one shown in its list or one it may suggest; and Tab from axOpen's search goes on into
    axAI's conversations and axKit's own workflows with the words typed and the selected text, and no row comes back.
    Out of one goes what the user has selected in it, after a yes of theirs alone (below), and that its window is open, with
    the app's name and nothing more, for axOpen's Open windows (the maintainer, 2027-01-01).
    What an outside AI's program keeps in files of its own is not axKit's to seal, and axAI says so.
12. **axKit can do without NVDA** (the maintainer, 2026-12-31; built after 6). Everything a user hears is an event, so
    that all of it can go to another program or to axKit's own voice. While that voice is on, the protected apps are
    spoken by it alone. Its rules are in `plan.md`, "axKit's own voice, after 6".

**Copy diagnostics**, a command of every window, puts the last 200 lines of the log on the clipboard (`NumberTable`,
DiagnosticsLines), redacted, and none of them from a window of a protected app; a report holds twenty (ReportLogLines)
(the assistant's).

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
and so are the installers of outside programs (Claude Code, llama.cpp; KeePassXC not in release 6), which the app that misses one only names.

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
    axNetwork holds them by whether they start at all (their entry opened first). It writes no rule of Windows'
    firewall: the one such rule is a switch of axAI's for llama.cpp (the maintainer, 2027-01-01).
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
  is no request of the app's and has no entry (rule 1). axNetwork holds the programs above by whether they start at all (their entry opened first). The
  rule of Windows' firewall that axKit writes today, an outbound block for axChatLocal's server with the user's
  administrator yes, becomes a switch on axAI's page that sets up a model on this computer, off at first, a best attempt
  that promises nothing (the maintainer, 2027-01-01).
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
answer and Shift+F12 opens the list of notifications, over a full-screen program in axTerminal too. Tab and
Shift+Tab alone move between the parts of a window; Ctrl+Tab has no use, and Alt with a number or a symbol is kept free for
the maintainer. Ctrl+M is Move in every window, and the looping sounds of axAI and axTerminal are on Ctrl+U. Ctrl+Delete deletes as Delete does in every list, and Ctrl+Shift+N makes a new
container where the user is: a database or a group in axVault, a list or a section in axList, a folder in axFile. In a
form Ctrl+Up and Ctrl+Down go between the fields. A send while something waits for an answer is refused with the reason,
and the next send opens what waits. The keys from any program and the round of Tab through the search windows are in
`SPEC.md` AX-8.11 (the maintainer, 2027-01-01).
In every dialog with a list of answers Enter twice answers, or Shift+Enter once, and one Escape leaves (`pieces.md`, "The
two Enters"). A key that takes the selected text, pressed in a window of a protected app, brings a question first, which
starts on No; the text is read only after the yes, and a password field never gives its text (the maintainer, 2027-01-01).
Alt+Shift+F1 ends every permission given for a session, in every axKit window at once, and says what it ended; Alt+F2 to
Alt+F12, but for Alt+F4, stay without a use until the maintainer asks for one. A program's or an AI's text on the
clipboard asks every time, and no box ends that question.

"Built-in workflows" below are the ones of release 6, each chosen by the maintainer on 2027-01-01. Those of a protected app
are for reading: the user does the steps.

- **A, axAI**: every conversation with an AI, and every AI's permissions
  - Core features
    - Conversations with a cloud agent (Claude Code) and a local model, one window, connected as a whole (rule 3); each
      conversation says which AI gets the words and never moves from one to another.
    - The MCP servers' tools: see what a server offers, run a tool by hand, give a tool to an AI.
    - The one list of every AI's grants (above).
    - Ctrl+Shift+Apostrophe from any program brings a list of the conversations, to go back to one by typing its name; Enter opens it, and
      Shift+Enter opens it with the selected text as a quote in the message field, and Ctrl+N a new one with it. No key sends from another program, and
      no picture comes here by any way (the maintainer, 2027-01-01). What axHelp sends arrives in the message field, one
      conversation the default.
    - Ctrl+N is the one way to a new conversation, and no program clears one. In the text S goes to the next system line,
      V quotes the line or the selection into the message, and U with a kind's letter reads everything of that kind (the
      maintainer, 2027-01-01).
    - Built-in workflows: Talk with Claude about a folder. Read a long reply at your own pace, and take a line from it.
      Decide what Claude may do. Let Claude plan first, then approve. Go back to an earlier conversation. Talk with a model
      on your own computer. Keep your local conversations, locked. Add an MCP server and try one of its tools. Choose what
      each AI may use. Ask an AI about something in another program.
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
    - A question about a tool has the answers of every permission request, starting on a deny (SPEC AX-11.19), the
      conversation in the place of the session, and always last; always changes the
      AI's entry, beside the yes Claude Code keeps for itself, for exactly what was asked (the maintainer, 2027-01-01), and takes the harder gesture of a grave alert (SPEC AX-11.20), and the caution of rule 11 of the root notes comes first. No MCP editor inside axAI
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
    first (Ctrl+Shift+Right bracket; the maintainer, 2027-01-01); Enter pastes into the program you were in, and Ctrl+C
    copies without a paste; protected. Ctrl+Delete deletes the row, and Ctrl+Z brings the last
    one back. F8 says when a text was copied. While the history is paused, that is said each time the window opens (the
    maintainer, 2027-01-01).
  - Built-in workflows: Paste something you copied earlier. Keep something out of the clipboard history.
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
  - Built-in workflows: Write a text and save it. Find your way in a long text. Shape a text with headings, lists and
    bold. Put a text in another order. Mend a JSON file and make it tidy. Read a text with single letters. Change axKit's
    settings as a file.
  - From the codebase: axDown (`src/AxDown`) and axJSON (`src/AxJSON`), both on the text editor shell
    (`TextEditorForm`), joined at layer e.
- **F, axFile**: files and folders, and playing them
  - Core features: one folder as a plain list; open, rename, delete, cut, copy, paste, new folder; play the folder in
    view, audio and the sound of a video, with no picture (the maintainer, 2026-12-31), as an album or an audiobook. Played in the folder list itself (2026-12-31): Enter
    plays the file you are on, then the rest of the folder as its playlist, and Ctrl+P pauses and goes on (the
    maintainer, 2027-01-01); a short status of what plays; no list of the player's own. The address field always stands
    above the list, and Ctrl+T makes a new Markdown file (the maintainer, 2027-01-01). A folder opened with axKit and no app named opens here (the
    maintainer, 2026-12-31). The list follows its folder by itself (the maintainer, 2026-12-18 and 2027-01-01). Bookmarks stand in the
    user's own order, arranged in the list of bookmarks (the maintainer, 2027-01-01).
  - Built-in workflows: Find your way through your folders. Go straight to a folder and keep it as a bookmark. Find one
    file among many. Put files into a new folder. Delete and bring back. Pack into a zip and unpack it. Listen to a folder.
    Open files in a program of your own. Copy files to a stick and take it out. Read a file, then change it.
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
  - Ctrl+Shift+Semicolon from any program opens a field with a list under it (the maintainer, 2027-01-01): what is typed is
    the question, and the rows are Ask, a picture of the window the user came from, one of the whole screen, and the
    workflows of each database the user shows there. A window's own axHelp (rule 4) opens with Shift+F1, once it is built.
  - Pictures are its alone (the maintainer, 2027-01-01): one is taken as its row is chosen, and a short
    list offers to read its text or to save it. It stays in memory until the user
    saves it, and goes to no AI and no program. Each axKit window covers what is private in its own; a protected app
    gives none.
  - Built-in workflows: Ask axHelp how to do something. Ask about the window you are in. Let axHelp do it for you. Try
    again when axHelp got it wrong. Find a workflow, read it, or have it run.
  - From the codebase: axHelp (`src/AxHelp`, a hotkey window over Claude Code today), rebuilt local (plan
    `local-help.md`); its Claude Code part goes, and a conversation with Claude is axAI's.
- **I, axInbox**: every notification in one list
  - Its first form, in 6, whole (the maintainer, 2027-01-01): one list of the requests of programs that wait for the user's
    answer in any axKit window, and only what waits. Of a hidden window, which is silent, it also tells the failures and
    Done, and lists them until they are seen (the maintainer, 2027-01-01). The oldest is first. A row says the program's name and its file, and
    what it asks for. Ctrl+Shift+Left bracket opens it from any program. Enter opens a request, with the same question and the
    same gesture as in its own window; Delete answers it No at once. Protected, since it carries answers: no program sees
    what waits there. What is past is in each window's own list of notifications, Shift+F12.
  - Built-in workflow: Answer what programs ask of you.
  - Core features, after 6: Windows' notifications and axKit's in one list, newest first, read, acted on, cleared.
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
  - Ctrl+Shift+Period from any program opens a search over the lists, on the list used last: Shift+Enter adds the selected
    text to a list as an item, and Ctrl+N opens the form of a new item with it (the maintainer, 2027-01-01).
  - Built-in workflows: fifteen, by name in `docs/axKit/apps-of-6/axList.md`.
  - From the codebase: axList (`src/AxList`, the item window), renamed from axTask.
- **M, axMail**: mail and messages from people
  - Core features: mail read and written; later messaging services, as each allows a client of one's own; every
    connection through axNetwork.
  - From the codebase: New (axMail and axMessage of the plan).
- **N, axNetwork**: the one door to the network (above)
  - Its first form, in 6, whole (the maintainer, 2027-01-01): one list in five parts.
    - Connections: each way axKit and the programs it starts reach the network, every one shut until the user opens it.
      What is kept of them is encrypted, and after a restart the master password is asked before one can be used.
    - Updates: looked for only when the user asks. After an update axNetwork alone opens, and says the new version.
    - Programs to install: Claude Code and llama.cpp. KeePassXC is not among them.
    - Reports: those that waited while the network was off are each sent by the user, never by themselves.
    - AI models: the download of one that runs on this computer.
  - It is no firewall. It shuts axKit's own requests, and whether a program that goes to the network starts at all; what
    Claude Code, a command or any other program then sends does not pass through it. Protected and connected.
  - Built-in workflows: Bring axKit up to date. Install a program axKit works with. Send a report that waits. Get an AI
    model that runs on this computer. See what axKit sends, and shut it.
  - From the codebase: New; the Outside call comments and `outside-calls.md`, the updater, the report sender.
- **O, axOpen**: open what you had
  - Core features: one key from anywhere, and a search of the apps and programs. Tab goes on to other searches, each its
    own list and its own app's window, never one search filtered awkwardly (his caution): Programs, Bookmarks, Lists,
    Conversations, axKit's own workflows, Open windows. What is typed comes along. Only what is known without a password is
    there, so no encrypted conversation and no row that stands for one, and nothing new is made there. Bookmarks is axFile's
    list of them. Open windows holds axKit's windows, a protected app's by the app's name alone, and Enter goes to one (the
    maintainer, 2027-01-01).
    Ctrl+E shows a program's file in axFile; two programs of one name are told apart by their folder (the maintainer,
    2027-01-01). The recent files and folders come after 6.
  - Built-in workflows: Open any program from anywhere. Go to another app of axKit. Show where a program is on the disk.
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
    over a copy whose time it says (rule 6), a change of the file told unless a setting turns that off; the text read
    from a picture by Windows' own reader. After release 6 a modular add-on offers a choice of methods for that, never
    locked to one tool, beside the tooling that converts documents.
  - In release 7 (the maintainer, 2026-12-25 and 2027-01-01): the text taken out of a zip, a PDF, a Word document, slides or an
    OpenDocument text (the extraction tool).
  - Built-in workflows: six, by name in `docs/axKit/apps-of-6/axRead.md`.
  - From the codebase: axRead (`src/AxRead`, the text editor shell), renamed from axPreview.
- **S, axSettings**: every setting in one place
  - Its first form, in 6: the forms of Settings and Permissions, and the encrypted record of the permissions and the
    agreements given; axProcess joins it at layer e. Protected, the programs running included.
    Its pages are forms, and what was changed counts when the form is saved (the maintainer, 2027-01-01; SPEC AX-5.13). One
    page shows what axKit keeps, place by place, with a button that lists the files of older versions, asks and deletes them. The
    utilities that have a key are listed there. Ctrl+L locks it, as it locks axVault. A permission counts only on the computer where it was given.
  - Built-in workflows: Find out what slows the computer, and end it. See whether a service runs, and start it. Keep a
    program from starting with Windows. Make axKit as you like it, everywhere or in one app. Change a key, and test it.
    Stop AI or the network for all of axKit, and start it again. Let programs into one app for good, and close it again.
    Make your master password, unlock and lock.
  - Core features: axKit's own settings; Windows' settings, Wi-Fi and Bluetooth first; the programs running, the
    services and the programs that start at sign-in. The rules of the events that leave axKit, and how axKit speaks: a
    screen reader, a speech program of the user's, or a voice of axKit's own.
  - From the codebase: axProcess (`src/AxProcess`) joins it; axKit's settings today in each window's Options.
- **T, axTerminal**: the command line
  - Core features: your shell's output as a transcript, your commands passed to it; a command an AI handed in says
    so first (rule 11). A line sent while a program runs goes straight to it as its next line, and the field is named
    after the program, such as "input for git"; nothing is refused, and no dialog is made from a guess. The known
    edge: a program that ends without reading the line leaves it to the shell. A command's end is kept in the list of
    notifications (the maintainer, 2027-01-01).
  - Built-in workflows: Run a command and read what it said. Use an earlier command again. Answer a program, stop it, or
    keep a line out of the record. Work in another shell. Use a program that fills the screen.
  - From the codebase: axTerminal (`src/AxTerminal`), as it is.
- **U, axUtilities**: small helper functions
  - The contract (the maintainer, 2026-12-31: "axutilities is just helper functions and does not run any network or ai
    code"): a utility takes a value and gives a value back. It touches no file, no window, no program, no network and no
    AI. A workflow or an AI may call one, and that gives the caller no power it did not have.
  - A utility of the user's own is a recipe of building blocks axKit provides, data and never code. One that is shared is
    a file, and arrives as a draft to read and accept, as a workflow does. Code of the user's own is a script, and a
    workflow runs it.
  - Its first form, in 6 (the maintainer, 2027-01-01): one utility, Calculate, with plus, minus, times, divided, brackets
    and percent, "a simple placeholder utility". No names, no functions, no other number bases, no setting. The window opens
    on the list, and answers are forgotten as it closes.
  - Each utility can carry three marks, and one that does is listed by itself where that mark is managed: a key of its own,
    in axSettings; a step of a workflow, in axWorkflow; offered to an AI, in axAI, off until the user turns it on.
  - Built-in workflow: Work something out.
  - Core features, after 6: one list of small tools, each with a clear interface, run from the list or a key of the user's. A large collection of single-page utilities, each launched on its own: converters, number bases,
    simple math (2026-12-31, the maintainer's word: "axutilities should be plural ... the one place to try to gather extra little
    bits of useful thngs"); each can be offered to an AI as a row of axUtilities' MCP.
  - From the codebase: New; the functions of axCalc (`src/AxCalc`).
- **V, axVault**: passwords, secrets and templates
  - Core features: databases and nothing beside them, one of them the default (the maintainer, 2027-01-01): logins, user
    names and templates, each an entry of one, kept encrypted (a database may be unencrypted only while it holds templates
    alone; the maintainer, 2027-01-01); templates put in where the caret is; a folder of the user's
    files sealed as one file. One meaning per key for every entry: Enter opens it, Ctrl+N makes one, Delete archives it,
    Ctrl+C copies a template or a user name, and Ctrl+Enter does nothing. **No password goes to the clipboard, by any key.** In the window that Ctrl+Shift+Slash brings up
    over another program, Enter puts in the user name and Ctrl+Shift+Enter the password, set straight into the password
    field the user came from; Shift+Enter puts a template around the selected text, and Ctrl+N makes one from it. Every field has switches for what it
    allows (SPEC AX-5.13). Each database is hidden, as a new one starts, or discoverable: locked, a hidden one shows its
    title alone, and a discoverable one the titles of its entries too, kept unencrypted, and nothing else of them (the
    maintainer, 2027-01-01; SPEC AX-11.25). Every one takes part in that search. None can be offered to an AI or a program. What a row says is set for each database, and what a row of that window says is a setting. No
    KeePass file is opened in 6, and nothing is brought over. A forgotten master password
    means what it sealed is lost: there is no second way in. The editor's link, table and code block are templates here
    (the maintainer, 2026-12-31). Protected as a whole.
  - Built-in workflows: Find a login, use it, and lock. Keep your first password. Change an entry and take the change
    back. Delete something and get it back. Write a template with a place for the caret. Put a template into what you are
    writing. Encrypt a database and keep a copy elsewhere. Log in to a web page.
  - From the codebase: axPass (`src/AxPass`) and axTemplate (`src/AxTemplate`), joined (item "axPass: axTemplate
    folds into axPass"), renamed.
- **W, axWorkflow**: workflows
  - Core features: workflows as lists of steps, read and run, a script or a command among the steps, from
    the list or a key of the user's; later found by the workflow discovery program.
  - Sections and filters as axList has them, the same shared list, so that the user groups and orders the workflows.
  - An MCP of its own (the maintainer, 2026-12-31): one row a workflow, its name, what it does and what it takes. A
    workflow is run by name, one at a time; its steps are never read or changed that way.
  - Five switches, all off at first, in two groups (the maintainer, 2027-01-01; their words in SPEC AX-11.27). When you run
    them yourself: show them in axHelp's list, let axHelp suggest them, run without asking. When an AI runs them: let an AI
    see them, a row of the MCP each, and ask to run them; let it run them without asking, only with the one before on. A
    run from axHelp counts as the user's own, and neither group's switch counts for the other's runs. All are set for a
    whole database of workflows, never for one workflow or a section: there can be several databases, and a workflow is moved
    to change what it may do, which is said. The one thing given to a single workflow is the user's signature, Accept the
    risks, after which its steps run without asking, until any of them changes; the master password is typed for it, and
    it counts only when the user starts the workflow (the maintainer, 2027-01-01; SPEC AX-11.27). The switches are kept on this computer alone and do not come along with a copied
    database. The user's own save is the consent to what they changed, so the switches stay as they are.
  - A database is hidden, as a new one starts, or discoverable: locked, a hidden one shows its title alone, and of a
    discoverable one the workflows' names show in the search, kept unencrypted, never their steps. To run one asks for the
    master password. Only a discoverable one can be shown in axHelp's list, and hidden again it leaves that list. A key of its own for a workflow comes after 6.
  - What a step asks depends on its kind, on four levels: never; once, then remembered; every time in its final form; every
    time with the special gesture (the maintainer, 2027-01-01; `docs/axKit/apps-of-6/axWorkflow.md`). A command line or a web
    address is shown whole at the step itself, and what was shown is what runs.
  - A workflow kept as a plain file never runs: it comes in as a draft (the maintainer, 2027-01-01).
  - No program ever changes a workflow that is there, or puts one in (rule 11). An AI, or a person who shares one, gives
    an ordinary file, which the user opens in axWorkflow with their own hands. It is a draft, which waits in a section of its own, marked with who it is from, that no switch covers and nothing runs, until the
    user has read what differs, and every window and command it uses, and accepts it; each database of workflows is one encrypted file, whose seal is the signature;
    axKit's own are read-only, and a copy of one is the user's.
  - axKit's own workflows are listed in every window, as its commands are. The switch that lets axHelp suggest them is on from the
    start for them alone; those for an AI are off for all (the maintainer, 2026-12-31).
  - The user writes a workflow of their own in a form for each step, the app and the command chosen from lists (the
    maintainer, 2026-12-31).
  - Whoever starts it, a run stays inside the permissions of the windows it acts in (rule 4), with one exception: when the
    user presses Run on one of axKit's own, that is enough for that run in that window, and what would ask by hand still
    asks (the maintainer, 2026-12-31). Protected.
  - Ctrl+Shift+Comma from any program opens a search over the user's own workflows, axKit's among them: Enter says what one
    does, then runs it, Shift+Enter passes the selected text on as the workflow's variable, Enter on a workflow that uses it
    runs nothing while something is selected and names Shift+Enter, and while its database is locked the master password is asked first. The windows a run opened stay open
    (the maintainer, 2027-01-01).
  - Built-in workflows: Find and use a workflow of axKit's. Make your first workflow. Put a command line into a workflow.
    Take a workflow from somebody, and give one away. Find out why a workflow stopped. Let a workflow run without asking.
    Let axHelp or an AI run a workflow by its name.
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

- axCalc (`src/AxCalc`) is retired once axUtilities has Calculate, at layer e: no calculator app of axKit's own. Its simple
  arithmetic goes on there, and nothing more of it in release 6 (the maintainer, 2027-01-01).
- axAudio, an audio workshop, was considered and left out.
- Not apps, so no letter: the rewrite key (its program chosen in axAI), axKit's own file and folder picker (a piece
  every window uses), the axKit Tools broker. "axKit" stays the bundle's name and its command.
