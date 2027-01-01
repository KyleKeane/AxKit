# axHelp — Specification

Status: built, as two hotkeys into one conversation in axChatCloud, with axDescribe merged in (HE-D2).
Requirements are numbered HE-n.m. The bundle's rules are `docs/axKit/SPEC.md` (AX-7 accessibility, AX-8 keys, AX-11
access layers); axChatCloud's are `docs/axChatCloud/SPEC.md` (FR-n.m), whose window the conversation is; "SPEC.md" in axHelp's
code means this file.

## 1. Summary

axHelp is a conversation with Claude from anywhere on the computer. One hotkey (Ctrl+Shift+Semicolon, the semicolon key beside L) brings it up: an
axChatCloud window on Claude's own working folder, titled "axHelp", with the focus in its message field. It is one
conversation that goes on until the user clears it, read with axChatCloud's keys, its replies spoken as axChatCloud speaks
them, and Claude Code in it may do work on the computer, asking before each change. A second hotkey (Ctrl+Shift+Apostrophe)
takes a picture of the window in front and drops its path into that conversation's message field, so that a question
about the screen is one key and a sentence. `AxKit.exe help [--hidden | <picture>]`, Start entry `axKit axHelp`,
command `axHelp`; a background process from sign-in, as axOpen and axClipboard. It is an access layer (AX-11.1): Claude
Code, Anthropic's program, does the work under the user's own account and Anthropic's terms, with axChatCloud's own
agreement (AX-11.4) asked the first time.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: itself, axHelp, rebuilt local in phase 4 with no AI in it (`docs/axKit/local-help.md`). Its Claude Code
  part goes, and a conversation with Claude is axAI's.
- **Its window**: a conversation (the maintainer's answer of 2026-12-31): a text that grows with a field under it, where it
  starts, opened by its key from any program. Escape in the field hides it, and the user is back where they were. When
  it needs a choice it asks with a question (`docs/axKit/pieces.md`, "Windows"). The window of HE-2.2, a text that names
  the two hotkeys, goes.
- **Local or connected** (rules 1 and 4): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rules 4 and 11): protected. No axKit Tools, no MCP and no API ever reads or controls it. The
  axHelp app alone holds more than a window's permissions; a window's own axHelp, a later design, never does.
- **A window closed to it**: axHelp may raise a request there that the user can allow, a grave alert answered by its own
  gesture (the maintainer, 2027-01-01; bundle AX-11.20). It reaches no protected app (`docs/axKit/local-help.md`, LH-6.2).
- **A locked list**: axHelp does not read one until it answers about lists (the maintainer, 2027-01-01).
- **Keeps** (rule 7): nothing past its window; a log of questions is a switch, off at first.
- **Leaves it**: a request the user sends to axAI, one way, with nothing back; the name of a workflow offered to it, to
  axWorkflow, which runs it.
- **The hold** (rule 6): nothing to hold; it opens no file to edit.

**The window of release 6.** The maintainer's walk through axHelp of 2027-01-01, approved and not built; it is heard once
more on the bench before the build. The sections below tell what is built today; where they say otherwise, this list is
what is built next.

- **The whole of it** (the maintainer, 2027-01-01): axHelp tells how to do things in axKit. Ctrl+Shift+Semicolon opens it
  from any program, as a field with a list under it. What the user types is the question, and the first row is Ask, so that
  Enter asks at once (the assistant's form of the maintainer's idea). Shift+Enter asks with the selected text. The
  answer comes from axKit's own guides, with the keys as the user has them. axHelp can also do the thing in the window the
  user came from, and asks first. Where it understood wrong, the user chooses Try another way.
- **Conversations**: one general conversation, and one for each app (the maintainer, 2026-12-20, and again 2027-01-01).
- **Screenshots are axHelp's alone** (the maintainer, 2027-01-01). Nothing takes one to axAI.
  - They have no key of their own: the next rows of that list read the text in a picture of the window the user came from,
    or of the whole screen, and save the picture (the maintainer, 2027-01-01). The picture is taken as its row is chosen,
    with axHelp out of the way, so a menu that was open is gone from it.
- **Workflows in the list** (the maintainer, 2027-01-01): those of a database that is set to be shown here
  (`docs/axWorkflow/SPEC.md`, "In 7"). The rows under Ask narrow by the words that are typed (the assistant's). A template is
  made from the selected text in axVault alone.
  - axHelp reads the text in the picture on this computer, and cannot tell what the picture shows. Pictures are not kept
    (the maintainer, 2027-01-01).
  - Each window of axKit covers what it holds as private before axHelp gets its picture (the maintainer, 2027-01-01). A
    protected app gives none.
  - Another program's window cannot do that, so axHelp takes it as it is, and it stays on this computer (the assistant's
    reading).
- **New** (the maintainer, 2027-01-01): it finds axKit's built-in workflows, and reads them out or runs them. It changes a
  setting after one question for each. F8 says why it gave this answer, and Ctrl+O opens the page the answer comes from.
- **Where it finds nothing** it offers to put the question into axAI, and the user sends it there (the maintainer,
  2027-01-01). The offer is left out until axAI is built (the assistant's).
- **It is the one that matches what the user means**: the search of workflows in axOpen goes by their words alone (the
  maintainer, 2027-01-01; `docs/axOpen/SPEC.md`, "In 7").
- **Enter while something waits for an answer** is refused first and opens it next, as in every app (the maintainer,
  2027-01-01; `docs/axChatCloud/SPEC.md`, "In 7").
- **What goes** (the maintainer, 2027-01-01): the talk with Claude, general questions, and work on the user's files or
  computer. Choosing the model, keeping it ready in the background, the working folder, the guides folder, ending Claude,
  the working music and Interrupt. The last twenty pictures, and opening the last one in axRead. The Quit command; the
  key can be switched off in axSettings. Claude's answers on Shift+F1 in every window.
- **A window's own axHelp** comes after this app, a form that acts in that window alone, under its permissions. Its key is
  Shift+F1 (the maintainer, 2027-01-01).
- **Built-in workflows**, all five (the maintainer, 2027-01-01):
  1. Ask axHelp how to do something.
  2. Ask about the window you are in.
  3. Let axHelp do it for you.
  4. Try again when axHelp got it wrong.
  5. Find a workflow, read it, or have it run.

## 2. Goals and non-goals

- G1. One key from anywhere, and the conversation is there, in the state the user left it.
- G2. Just like axChatCloud, because it is axChatCloud: no second chat window to build, learn or keep right.
- G3. Fast by default: axHelp's own model, the fast one, whatever Claude Code's default is; a stronger model only for
  work that needs it, through a subagent (HE-2.4).
- G4. Decoupled from the user's projects: its own folder, its own conversations, its own permissions.
- Non-goal: a print-mode answer in a notice. That is Shift+F1 in every window today (`docs/axKit/ai-help.md`
  AH-6), and AI help is retired (rule 5 of `docs/axKit/apps-of-7.md`; decided 2026-12-31, not built).

## 3. Scenarios

- In Word, Ctrl+Shift+Semicolon: "axHelp" and the message field. "how do I make a table of contents", Enter; the reply is
  spoken as it comes. Later, Ctrl+Shift+Semicolon again: the same conversation, the earlier answer still there under h and the
  reply keys.
- A dialog NVDA reads badly: Ctrl+Shift+Apostrophe. The conversation comes up with "Screenshot of "Save changes?": C:\...\
  2026-11-10 14.02.11.png " in its field; type "which button is the default?", Enter.
- "Move every PDF in my Downloads folder into a folder named Papers": the conversation hands it to its agent, Claude
  Code asks before it moves anything, and says what it did.
- Start menu, axKit axHelp: axHelp's own window, a text naming the two hotkeys; Enter opens the conversation.

## 4. Functional requirements

### HE-1 Launch, the background process, the hand-over

- HE-1.1 `AxKit.exe help` shows axHelp's window and keeps running; `--hidden` runs it hidden until a hotkey, as at
  sign-in (`HotkeyForm`, axOpen AS-1.1, AS-1.3); `AxKit.exe help <picture>` puts the picture into the conversation
  (HE-3.3) without showing the window. Start with Windows (Options, General) writes the Run key. In the Store's copy
  axHelp has no startup task (bundle AX-13.2) and is started from any window's Window menu, Access layers, or by its key.
- HE-1.2 One axHelp at a time (a named mutex, `AppPaths.OneAtATime`): a second start hands "show", or "open" with its
  picture, to the running one's window (`AppMessage`), found by its title "axHelp hotkeys" (never "axHelp", which is the
  conversation's), and ends; with `--hidden` it just ends. A running axHelp that does not answer is asked about:
  "axHelp is running but does not answer. End it and start again?", No the default (bundle AX-1.9); only axHelp's own
  process is ended, never the conversation's window, which is axChatCloud's.
- HE-1.3 Alt+F4 and Close all windows hide axHelp's window; Session, Quit axHelp ends the process. **The conversation
  hides too** (HE-D7: otherwise Alt+F4 on the conversation, then the hotkey, would start a new axChatCloud that loads
  Claude Code and replays the conversation). It is an axChatCloud window started with
  `--hide-on-close` (axChatCloud FR-9.6): Alt+F4, its close command and Close all windows hide it, without a question,
  Claude Code running on with everything as it was, and the hotkeys bring that same window back (HE-2.1). While
  hidden it is in no Window menu, not in Alt+Tab and not counted by Close all windows; axKit Tools do not list it;
  it says nothing and plays nothing: a reply that arrives is read in the conversation when it is shown, and a
  question of Claude's waits and is asked then. Its own Session menu ends it: End Claude and close this window, with
  axChatCloud's question while Claude is in the middle of something (FR-1.7). **Quit axHelp asks the conversation to end
  with it**, hidden or on view (the "end" hand-over), as does axHelp's close for an update: with axHelp gone nothing
  would bring a hidden conversation back. It is a request, and nothing is lost without a word (axChatCloud FR-9.6): a
  conversation with nothing to lose ends at once, unheard; one where Claude is at work or waits for an answer comes
  to the front with axChatCloud's "Close axChatCloud?" (FR-1.7), and one with a message typed and not sent, or a command
  an AI assistant asked to run and not answered, with "Close this conversation?", whose Enter keeps it open. axHelp itself ends either way,
  since its own process holds nothing; a conversation the user kept stays on view as a window of its own and from
  then on closes on Alt+F4 as any axChatCloud window. A conversation axHelp started a moment ago whose window does not
  exist yet has its process ended with axHelp (`Conversation.AtQuit`), so that none is left running unseen. Windows'
  own end closes both. The cost, said in the guide:
  Claude Code stays in memory while the conversation is hidden.
- HE-1.4 (Withdrawn: axHelp answers to its verb `help` alone, bundle AX-1.1a.)

### HE-2 The conversation

- HE-2.1 **The conversation's hotkey** (and Enter in axHelp's window) brings up the conversation. The window titled
  "axHelp" of this program, on view or hidden (`HotkeyForm.FindRunning`, which finds hidden windows; the Window
  menu's list does not), is handed "show" (`AppMessage`, which passes on the hotkey's right to the front) and brings
  itself up: made visible when it was hidden, in front, **the focus in the message field, always**, whether it was
  hidden, behind other windows or in front with the focus in the conversation (the user's decision, 2026-11-15;
  HE-D8). While Claude waits on an answer, the question's list stands
  in the message field's place and takes the focus; a notice on view keeps it. Showing is the same window made
  visible: nothing is started, rebuilt, replayed or read out again, and NVDA says only what it says for a window
  coming to the front (the user's ask: as quick as possible, with no window loading and filling with content). Coming
  back to the window another way, Alt+Tab or the taskbar, changes nothing: the focus and the caret are where they
  were. When no such window exists, a new
  axChatCloud window is started, `AxKit.exe chatcloud <working folder> --title axHelp --model <model> --hide-on-close`
  (`HelpSettings.ConversationArguments`; axKit Tools need no option, HE-2.8; no source, so the conversation is fed as
  every axChatCloud window is, by Claude Code's stream, docs/axChatCloud/stream-mode.md SM-9.5), which continues the folder's last conversation (axChatCloud FR-9.1). Just before the start axHelp trusts the
  working folder for Claude Code (`FolderTrust`, an agreement of axChatCloud's in the consent file, stream-mode.md SM-7.1),
  so that the stream's question about the folder never waits in a hidden window; the folder is axHelp's own, and its
  files that Claude Code would obey are checked first (HE-2.9). axHelp
  keeps the process it started, and a press while that process runs and its window is not there yet waits for the
  window, however long the start takes, and never starts a second (`Conversation.Next`: hand over to the window,
  wait for a started process, start only when there is neither; one conversation at a time in every order of start,
  press and quit). axHelp's own window hides first.
  Everything in the conversation is
  axChatCloud's: the message field, the transcript and its keys, the replies spoken by Options, Speech, Speak replies, the
  questions Claude asks, Session, New session to clear it, Claude Code's `/resume` for the folder's earlier
  conversations.
- HE-2.1a **A conversation that did not start** (Windows refused the program file: a policy, an antivirus) is heard
  where the key was pressed (bundle AX-7.3e, the maintainer's decision of 2026-12-21): the sound of a failure, then
  "axChatCloud did not start" (`Conversation.NotStarted`, one fixed sentence) through the door's
  `EventDoor.SayOrNotify`, a Windows notification from the hidden window; Windows' error number is in the log alone. The front goes back to the program as after any
  start. The start ahead of HE-2.7, which no key of the user's asked for, says nothing whatever comes of it.
- HE-2.2 **axHelp's window** is one read-only text, named "axHelp", that says what the two hotkeys do as they are set,
  where Claude works, and whether the screenshot's hotkey is taken; the menus hold the rest (HE-6). It is shown by a
  start without the hotkey, never by a hotkey.
- HE-2.3 **The model.** The conversation starts with axHelp's own model, `model` in `axHelp.json`, the fast one
  (`haiku`) by default; Options, Conversation model offers Fast (Haiku), Balanced (Sonnet), Strongest (Opus). Given as
  `--model` at the start, it wins over Claude Code's saved default, so a model chosen elsewhere never changes axHelp's;
  a change counts from the conversation's next start (its Session, End Claude and close this window, then the
  hotkey: closing alone hides it, HE-1.3). `/model` typed inside the conversation changes that session and
  is saved by Claude Code as its default for new sessions everywhere, axChatCloud's included; the guide says to choose
  axHelp's model in its Options instead. The file's `model` is kept only when it is a model's name
  (`HelpSettings.IsModelName`: `^[A-Za-z0-9][A-Za-z0-9._\[\]-]*$`, a hundred characters at most, so `haiku`,
  `claude-sonnet-4-5` and `opus[1m]`); anything else is the default, with a line in the log that holds the value's
  length and not the value, and nothing said. The name goes onto Claude Code's command line, where a value that
  starts with a hyphen would be read as an option;
  `HelpSettings.ConversationArguments` checks it once more.
- HE-2.4 **The working folder** is AI help's (`ai-help.md` AH-2.1, AH-D6): `Documents\axKit\Claude` unless
  `ai-help.json` names another. Claude Code keeps per folder the conversations, the "always allow" answers and the
  CLAUDE.md, so nothing of axHelp reaches the user's projects. Before the conversation's start axHelp writes, each only
  when missing (`WorkingFolderFiles`): `CLAUDE.md` (short spoken replies; a message starting "Screenshot of" or
  "Picture" names a picture file to read first; work of several steps on the computer goes to the subagent) and
  `.claude\agents\agent.md`, a Claude Code subagent named agent on the strongest model (`model: opus`). The user's own
  changes to either stay. What axHelp itself puts into the folder has a place: the two files above, the folder
  `screenshots` (HE-3.1) and axKit's `documentation` (HE-2.6) with its two rule files under `.claude\rules`
  (the guides', HE-2.6, and that of axKit Tools, HE-2.8); nothing of
  axHelp's lands loose at the top. (The conversation's Export, axChatCloud's, proposes the folder in the Windows save
  dialog, as for any project; where the file goes is the user's choice there.)
- HE-2.5 **Permissions.** The conversation is Claude Code in its interactive mode: it may read, write and run commands
  on the computer, and asks before each change unless the user allowed it (axChatCloud's questions, FR-2.x; the mode with
  Ctrl+Shift+M). This is the agent the user asked for on 2026-11-10; its power is Claude Code's, under the user's eye.
- HE-2.6 **axKit's guides** (the user's ask of 2026-11-15: axKit's documentation copied into axHelp's folder for
  Claude to find answers in; the whole of it is `ai-help.md` AH-7, since Shift+F1 uses the same
  folder). The working folder holds `documentation`: `index.md`, `axKit.md` (the bundle's guide) and one guide per
  app under its name (`axFile.md`); beside them the workflow pages (`docs/axKit/user-workflows.md` WF-8):
  `workflows.md`, what a user can do in each app as workflows and their goals, one `workflows-<page>.md` per group
  with the steps of its goals and their keys (`workflows-axFile.md`, `workflows-ai-tools.md`,
  `workflows-nvda-only.md`), and `window-commands.md`, every command of every window with its menu and its key; the
  two key pages; and `families.md` (what each sound and event means), `sounds.md` (every sound in a user's words,
  when it is heard and its switch), `cases.md` (what axKit
  does when something goes wrong), `outside-calls.md` and `privacy.md` (what axKit contacts and runs) and
  `changelog.md` (what changed in each version), which the rule names by the question each answers (`ai-help.md`
  AH-7.1, AH-7.3); and
  `.claude\rules\axkit-documentation.md`, which Claude Code loads at every start beside CLAUDE.md and which tells
  Claude: for a question about axKit or one of its apps, read the index and the fitting guide first, answer from it,
  and say when the guides do not cover it; what an app can do, from `workflows.md`, naming the workflows and goals
  that fit; how to do something, by the goal's steps as written in the app's workflows file, keys included, the
  checks' example names said to be examples and replaced by the user's own, nothing else changed; never a key or a
  menu that no workflows file, `window-commands.md` or guide names, `window-commands.md` deciding where a guide
  differs; and, where no goal covers the question, the app's guide and `window-commands.md`, saying when it is not
  sure; then, once, an offer to carry the steps out through axKit Tools, with the caution of
  `AiCaution.OfferToDo`, nothing run before the user's yes (`ai-help.md` AH-7.3b). These files are axKit's, unlike the
  two of HE-2.4: written where missing, written again where one no longer holds axKit's text (`ai-help.md` AH-7.7:
  compared with the text built into axKit, in code alone, so that a file a user, another program or Claude itself
  changed cannot mislead an answer) and written again by each new version of axKit (the marker
  `documentation\axkit-version.txt`), at every use of the folder (the hotkeys, Enter, Claude's working folder); a
  file of the user's own beside them is left alone, and the user's CLAUDE.md is never read or changed for it. A new
  folder's CLAUDE.md names the guides too (`WorkingFolderFiles.Instructions`). Nothing is indexed and nothing leaves
  the computer for it: Claude Code's own Read, Grep and Glob find the text, and a guide goes to Anthropic only as
  any file Claude reads for an answer does. `AxKit.Core/Ai/AiDocumentation`; `AiHelpFlow.AiWorkingFolder` writes.
- HE-2.7 **Ready before the first press, when the user turns it on.** The setting Options, Keep the
  conversation ready in the background (`keepConversationReady`) is **off at first** (HE-D9): Claude Code starts at
  the first press of the hotkey and never before the user acts. There is no prompt, no first-run question and no
  reminder about the setting: it is in Options and in the guide. With it on, when axHelp starts hidden (`--hidden`:
  sign-in, `run.ps1`), it starts the conversation's window hidden as well (`--hide-on-close --hidden`, axChatCloud
  FR-9.6), so that Claude Code is loaded when the hotkey is first pressed. Only when all of these hold
  (`HelpSettings.StartsConversationHidden`): the setting is on; the user has already agreed to axChatCloud's reminder for Claude Code (read
  from the bundle's consent file, nothing shown: Claude Code is never started before that agreement, and axChatCloud
  checks it again itself); Claude Code is found where axKit looks; and no conversation window exists yet. Otherwise
  nothing is started until the first press, which starts it on view, and closing still hides it. A hidden
  start shows nothing, says nothing, plays nothing and never takes the focus or the foreground; Claude Code's trust
  question for a new folder, or any other question at its start, waits unspoken, and is asked when the window is
  first shown, as a question that has just arrived. **With the setting on, this is a moment at which Claude Code runs
  without the user's key**: at sign-in, and Claude Code may contact Anthropic as it starts (its sign-in check, its
  own update check; nothing of the user's is sent until a message is). It exists only when the user turned the
  setting on; `PRIVACY.md`, the READMEs and the guide say so. The cost: Claude Code in memory from sign-in while the
  setting is on.
- HE-2.8 **axKit Tools, by themselves, with instructions** (the user's ask of 2026-11-15: the tools loaded by
  themselves, with full instructions and language rules for when to use which tool). Two parts.
  - **The tools.** The conversation is an axChatCloud window, and every axChatCloud window gives Claude Code the tools
    (axChatCloud FR-9.7; `HelpSettings.ConversationArguments` passes no option for them). At every start of Claude
    Code in that window, axChatCloud reads the setting of axKit Tools (`mcp.md` MC-6.1). **At least one app open** (axKit
    Tools can read a standard app), unless the user's own Claude Code configuration names the
    server `axkit` already (MC-6.8), which then gives the tools itself: it writes `%TEMP%\AxKit\claude-mcp.json`, which names this very program file
    (`PackageIdentity.ProgramPath`: the Store copy's alias, the installed file, or a development build) as the server
    `axkit` with the argument `mcp`, when the file is missing or names another program file, and adds
    `--mcp-config <that file>` to Claude Code's command line (`mcp.md` MC-6.9). **Every app closed: nothing is
    written, nothing is added, nothing is asked**, and axChatCloud gives the conversation nothing of the tools; the
    guide and the rule file say where an app is opened. Each app's switches stay the one gate: axHelp turns nothing
    on, shows no new question, and each app's control (MC-7.2) and every question of the tools are
    unchanged. Whether any app is open counts from Claude Code's next start in the window (Session, End Claude and
    close this window, then the hotkey; or Force Claude to restart).
  - **What the user meets the first time**, with the tools on: nothing at the start (a server given on the command
    line has no approval question, unlike a `.mcp.json` in the folder). At Claude's first use of a tool, Claude Code's
    own permission question for that tool (with its "don't ask again" answer, kept per folder by Claude Code), which
    reaches the user through axChatCloud's question flow as every permission question does (FR-2.x; this one for an
    MCP tool is not yet among the recorded fixtures, so its reading as a list is owed a pass). It is not new, and it is not answered for the
    user. There is no pairing notice: each app's door is the permission (MC-6.4).
  - **The instructions.** A second rule file of axKit's, `<working folder>\.claude\rules\axkit-tools.md`
    (`ai-help.md` AH-8, `AxKit.Core/Ai/AxKitToolsRule`), written and kept current with the guides (HE-2.6: the same
    marker, the same list of files, never a file of the user's). It says what the tools are for and that the user
    hears every action; the language rules, what the user is likely to say and which tool or guide answers it; each
    tool with its own description from `McpTools`, when to use it, when not, and what to say before and after; the limits (axPass, axClipboard and axChatLocal never readable, no answer to
    a window's question, a refused call never retried another way); and what to say when the tools are not there.
    It is written whether the tools are on or off, so that Claude can say where they are turned on. A new folder's
    CLAUDE.md points at the rules (`WorkingFolderFiles.Instructions`); an existing one is never edited.
  - **Shift+F1 stays without the tools.** Its print-mode questions run in Claude Code's don't-ask mode, reading
    inside Claude's working folder and the allowed folders alone (`ai-help.md` AH-2.2), and any other tool is refused in print mode; it gets the window's text from axKit
    itself already (AH-6).
- HE-2.9 **Files in the working folder that Claude Code would obey are asked about before a start** (`ai-help.md`
  AH-7.8, which says which files and why). The conversation is Claude Code in its
  interactive mode: once the folder is trusted, a hook in its settings files runs without a further word, and a
  skill, a command, an agent or a rule file there leads Claude. Before axHelp starts the conversation
  (`OpenConversation`, after `PrepareWorkingFolder`), `AxKit.Core/Ai/AiFolderCheck.NotAccepted` lists such files
  that axKit did not write, all of them unless the user accepted them as they are now (`WorkingFolderFiles.Obeyed` names the agent file as
  axHelp writes it, which is not asked about while it holds that text). When there is one, axHelp's own window
  comes up with the notice "Claude's working folder holds files that can run commands" (AH-7.8's text), before
  Claude Code starts: Open the folder (the notice stays open), Start anyway and remember these files, and Cancel,
  the answer to Enter and Escape, which starts nothing and puts the window back out of sight when it was. Remember
  keeps one agreement of AI help for the folder in the bundle's consent file, its mark one hash over every file's
  path and hash (bundle AX-11.5a, `AiFolderCheck.Accept`), written once and off the window's thread; any file changed, added or removed since asks again.
  One the file did not take is written to the log alone and asked about at the next start. After the agreement,
  the snapshot of what it covered (each file's path and hash, `ai-folder-files.json`), which decides nothing: with a snapshot that matches the agreement the notice says "Since the last yes axKit
  kept:" and names only the files new, changed and no longer among them, under "New among them:", "Changed:" and
  "No longer among them:", and counts the others; without one it names every
  file and says once that no yes is kept for the folder's files, or that at least one changed, came or went and
  axKit cannot say which. The two settings files and `.mcp.json` are always named; the cap of twenty counts the
  other names alone (AH-7.8 has the words). A snapshot that holds no JSON object is moved aside
  to `ai-folder-files.json.bad` at the next yes and written fresh. While the yes is being written a second start (the hotkey, a picture) waits for it rather than
  ask again (`Conversation.Next`'s third input). The start that follows a yes the
  consent file took checks again: it finds the agreement, or asks again about a file that came or changed while the
  notice stood open (Open the folder keeps it open). One the file did not take skips the check for the folder it
  was given for alone, and only while the files are as they were shown (`AiFolderCheck.SkipsCheck`, which compares
  the two marks). A question asked again that way is answered as the first: its
  Cancel puts the window back out of sight when it was out of sight before the first question.
  When there is none, nothing is said and nothing is asked. The start ahead of HE-2.7 never starts in such a folder: it
  writes one log line and leaves the start to the user's next ask, which shows the notice. A conversation that is
  already running is brought up without a check. Pure part tested in `HelpTests` and
  `tests/AxKit.Tests/AiFolderCheckTests`; the notice itself is owed a window check and a hearing with NVDA (no
  script starts the conversation without a live Claude Code).
- HE-2.10 **The conversation's hotkey takes the selection** (the maintainer's word of 2026-12-22: "all apps in and out
  of axkit should just act on the selection, people need to be aware of their actions ... let us now make all
  decisions under the assumption that axhelp is secure and local"; bundle AX-8.11a, the launch sequence of
  docs/axKit/framework.md FW-6.5). The hotkey, pressed in another program, reads the text selected there before
  anything of axKit takes the front (UI Automation alone: no key is sent, the clipboard is not read for it, nothing is
  taken from a console, a password field or a sensitive window of axKit's, security record SR-104; a program that does
  not answer within 1.5 seconds gives nothing), makes it one line of at most 200 characters, and brings up the
  conversation with that line added to its message field on a line of its own, **selected whole**, so that typing
  replaces it, and **never sent**: one Enter of the user's alone sends it, as any message. The line travels to the
  conversation's window by the road that already carries text between the two processes, the hand-over of
  `AxKit.Forms/AppMessage` (one `WM_COPYDATA` message to that window, the verb "selection"), never the clipboard, a
  file or a command line (a start's command line is visible to every program of the account): a conversation not yet
  open is started hidden without it (as the start ahead of HE-2.7 is), and the line waits for its window, as a press
  does (HE-2.1), and is handed over once it is there, which brings the window up with the line already in its field, so
  that it never shows without it and nothing lands under the user's typing. One line waits at a time: a press while it
  waits replaces it and hands nothing itself, so that the field gets one text. A hand-over the window does not take is
  tried once more; refused again, the window is brought up as a press brings it ("show"), without the line, and a
  start that ends without a window is said the same way: the failure's sound and "axChatCloud did not start" from
  behind (HE-2.1a), never the line's words. The conversation says it as it says every text
  handed to its field, "Text added to your message from another window, not sent" (axChatCloud FR-9.2a), after NVDA
  has read the field with its selected text. Until axHelp is local (`docs/axKit/local-help.md`), what is sent goes to
  Anthropic through Claude Code, as everything typed there: that is why the line is selected and said, and never
  sent by itself. Nothing selected, a window of axHelp's own in front, the conversation itself in front (whose own
  text, a draft selected in its field among it, would come back doubled), or a test run: the conversation as before,
  with nothing added. A start by a program (a second start, axKit Tools) never takes a selection; the commands Open
  the conversation take none either. In a test run alone, a second start's `--selection <words>` hands the words as
  the hotkey would (`tests/scripts/axHelp/04-the-selection-in-the-message.txt`); the switch is compiled into the
  Test build alone (`docs/axKit/test-build.json`), and Release has none of it.
- HE-2.11 **The conversation follows the off switch of AI** (the maintainer's answer of 2026-12-31, "Yes, off means
  off"; decided, not built): with AI help off, axHelp's Claude Code does not start either. Once AI help is retired, it
  follows the one switch that stops AI in all of axKit (bundle SPEC.md AX-5.13). The local axHelp has no AI, and keeps
  working with that switch off (rule 8 of `docs/axKit/apps-of-7.md`).

### HE-3 Screenshots and pictures

- HE-3.1 **The screenshot's hotkey** takes a picture of the window in front at that moment (`ScreenPicture`:
  `GetWindowRect`, `Graphics.CopyFromScreen`, the whole screen it is on when the window's rectangle does not meet its
  screen, the primary screen when it gives none) into
  `<working folder>\screenshots\<yyyy-MM-dd HH.mm.ss>.png`, puts the path on the clipboard, and brings up the
  conversation with `Screenshot of "<title>": <path> ` in its message field, the caret at the end (axChatCloud's
  "message" hand-over or `--message`), for the user to type the question and press Enter. A title that names a
  sensitive app of axKit's the way axKit's titles do (axPass, axClipboard, axChatLocal) is named there by that app's name
  alone, "axPass", never as it is; the title of any other window, another program's or a standard app's, is named as
  it is (`WindowOwner.DescribeForAi`, `AxKitWindows.KeptTitle`; the bundle's mcp.md MC-4.6); the picture itself shows what the window shows. A picture that could not be
  taken is said (HE-3.1b), and nothing else happens.
- HE-3.1b **A picture that could not be taken** (copied from the screen or written into the folder: the screenshots
  folder cannot be made, the disk refuses the file) is heard where the key was pressed (bundle AX-7.3e; his ear on
  axTemplate's Replace at once, 2026-12-21, "Right as it is"): the sound of a failure, then "The screenshot could not
  be taken" (`ScreenshotWindow.NotTaken`, one fixed sentence) through the door's `EventDoor.SayOrNotify`, a Windows
  notification from the hidden window, which NVDA reads while the user stays in the program, or said by axHelp's
  window when it is in front with the focus. The reason is written to the log alone: Windows' text of it can name the
  working folder's path, and the notification stays in Windows' notification centre. The same way since the
  maintainer's decision of 2026-12-21 ("Yes, all four the same way"): the refusal of HE-3.1a, and a working folder
  that cannot be made (the bundle's AI help, `ai-help.md` AH-2.1: the sound of a failure, then "Claude's working folder
  could not be made; the log says why", `AiSettings.WorkingFolderNotMade`, the kind of the failure in the log alone, never its message, which names the path), which
  either hotkey can meet before anything else is done.
- HE-3.1a **No picture of a sensitive app's window**: what is judged before the picture is taken is the window in
  front and the windows of axKit's that lie over it inside the picture. A window of axKit's is one whose process is
  named as this one (`BundleWindows.InPicture`: the name of the running program, AxKit unless the file was renamed;
  a renamed copy, or one run another way, is another program here). When the window in front is axKit's and its app
  is sensitive (`App.Sensitive`: axClipboard, axPass, axChatLocal), no picture is taken, nothing is written, copied or put
  into the conversation, and the refusal is said with its sound: "No screenshot: axPass is a sensitive app, and axHelp
  takes no picture of its windows" by axHelp's window when it is in front, and written to the log. Pressed in another
  program (HE-3.1b's way, bundle AX-7.3e) it is the refused sound, then a Windows notification from the hidden window
  that names no app: "No screenshot: a sensitive app's window is in the picture" (`ScreenshotWindow.SensitiveNotified`,
  through `ScreenshotWindow.Notified` and `EventDoor.SayOrNotify`'s second form), since Windows keeps a notification
  with its time and a name there would be a trail of which sensitive app was in front when. The refusal of a window
  whose app cannot be told names none and is notified as it is. Never the window's title or anything it shows. Every window of axKit's that Windows lists above the window in front (visible, not
  minimized; every one on view when the picture is the whole screen, `BundleWindows.InPicture`) whose rectangle meets
  the picture, or whose rectangle Windows does not give, is judged the same way: "No screenshot: a window of axPass is
  in the picture, and axHelp takes no picture of a sensitive app's windows". The picture is the whole screen when the
  window in front gives no rectangle, or one that does not meet its screen (minimized, off the screen):
  `ScreenshotWindow.PictureOf` says which it is, and the part of the screen judged is the part copied. One under the
  window in front, or beside the picture, costs nothing. The app is told by the window's title, then the titles of the windows that own
  it (a Save As dialog's owner names its app), each read as axKit writes titles (`AxKitWindows.AppOf`), and by its
  process's command line, read as a start reads it (`Dispatch.AppOfCommandLine`: the verb after AxKit.exe, or a
  program named for its app, axPass.exe); any of them naming a sensitive app is enough. With the command line telling
  an app, a title can add a sensitive app and never take one away, so a name of the user's in a title cannot pass a
  sensitive window off as another app's. With the command line telling none (a start with no verb, such as on a file,
  the Store's entry or its alias, or a command line that cannot be read) the titles alone tell, and any part of a
  title that is a sensitive app's name refuses, so a title such as "axDown, notes" given to a database cannot pass it
  off either. A window of axKit's whose app neither its titles nor its command line tell is refused: "No screenshot:
  axHelp cannot tell which app of axKit this window belongs to" (axHelp's own window and a dialog of a copy started
  without a verb can be refused so). The decision is `ScreenshotWindow.Refusal`, the facts from `WindowOwner.InPicture`
  (one listing of the processes at each press). Not judged: another program's window, whatever it shows (a program that shows axClipboard's
  list, a window of another program over part of axPass's), a picture file the user gives (HE-3.3), and what another
  program shows of a sensitive app; the package entry's own id, which would tell the app of a Store start with no
  verb, is not read.
- HE-3.2 The working folder keeps the twenty newest screenshots (`HelpSettings.ScreenshotsKept`); a new one deletes the
  oldest beyond them. Claude Code reads them where they are, inside its own folder, without a question.
- HE-3.3 **A picture file of the user's**: Ctrl+D in axHelp's window (the Windows file picker on the Pictures folder,
  the kinds Claude Code reads, `PictureFile.Kinds`) or `AxKit.exe help <picture>` puts `Picture <name>: <path> ` into
  the conversation's field the same way. A file that is not a picture is refused with the kinds named, said in the
  window or shown before any window. Claude Code asks before it reads a file outside its folder.
- HE-3.4 Ctrl+O opens the newest screenshot in axRead, whose reader gives the text in it (AP-D11); "No screenshot yet"
  when there is none.

### HE-4 The hotkeys

- HE-4.1 Ctrl+Shift+Semicolon, the semicolon key beside L, for the conversation (changed in Options, Hotkey, AS-4.2)
  and Ctrl+Shift+Apostrophe, the quote key right of it, for the screenshot (`screenshotHotkey` in `axHelp.json`), each
  kept in the settings (HE-D5; the bundle's system-wide keys, AX-8.11; the maintainer's keys of 2026-12-20, Slash and
  Period before). The conversation's hotkey
  while axHelp's own window is in front hides it. A taken conversation hotkey shows the window with the notice (AS-4.3);
  a taken screenshot hotkey is said in the window's text. Both are registered before the window is made, and a press
  while the window is made waits for it and is answered once, as axOpen's (AS-1.1); the screenshot's then pictures the
  window in front at that moment.
- HE-4.2 A settings file that holds one of the former keys is taken over to the new key as it is read, each of the
  two on its own (`HelpSettings.Load` through `HotkeySettings.TakenOver`), before the start registers anything, and
  written with the next save; a key the user chose is kept. The conversation's former keys: Windows+Alt+H (HE-D5) and
  Ctrl+Shift+Slash (until 2026-12-20, axOpen's run an automation since, docs/axOpen/SPEC.md AS-4.4); the
  screenshot's: Windows+Alt+S, Ctrl+Shift+Comma and Ctrl+Shift+Period (until 2026-12-20, axOpen's add a task since).
  So axHelp never asks for axOpen's two keys, and axTemplate, which takes Semicolon and Apostrophe over the same way
  at its own load (docs/axTemplate/SPEC.md TP-1.3), never for axHelp's, whichever starts first (`HelpTests`;
  `KeyTests`, the files of before the keys of 2026-12-20). A user who had chosen a former key themselves cannot be told
  from one who never chose: they get the new key and choose again.
- HE-4.3 Ctrl+Shift+Apostrophe is the screenshot's, and Ctrl+Shift+Comma axClipboard's (the maintainer's decisions of
  2026-11-24 and 2026-12-20, AX-8.11); a file that holds a former key for the screenshot is taken over to it
  (`HelpSettings.RetiredScreenshotHotkeys`). Ctrl+Period without Shift cannot be a hotkey: it is the Context menu in
  every axKit window.

### HE-5 Settings

- HE-5.1 `%APPDATA%\AxKit\axHelp.json` (`HelpSettings` on `HotkeySettings`): `hotkey`, `screenshotHotkey`, `model`,
  `keepConversationReady` (HE-2.7), `startWithWindows`, the font and the update check. An `exchanges` member, which an older file holds, is not read.

### HE-6 Menus and keys

The bundle's eight menus (AX-9.1): Session (S): Hide (Escape), Quit axHelp. Actions (A): Open the
conversation (Enter, and Ctrl+Enter, the bundle's main action, AX-8.10), Put a picture file into the conversation… (Ctrl+D), Open the last screenshot in axRead
(Ctrl+O), Claude's working folder. Navigation and Context hold one item each that says they have nothing yet. Options:
Hotkey…, Conversation model ▸, Keep the conversation ready in the background (HE-2.7), Text ▸, General ▸ (Start with Windows), Developer ▸. Then the bundle's Window, axKit and Help
(AX-9.1). Bundle-wide keys (AX-8.2): F1 and Ctrl+Comma, the command palette with the keys, F4, Shift+F1, the text size keys, Alt and Alt+F4. The F1 text
names them all (`HelpText.Shortcuts`).

## 5. Architecture

`src/AxHelp`: `HelpForm` on `AxKit.Forms/HotkeyForm` (`OnHotkey` and the second hotkey, `OpenConversation`,
`StartConversationHidden`, `TakeScreenshot`, `PutPicture`), `ScreenPicture`, `AxHelpApp`, `AxHelpKeys`, `HelpText`.
`src/AxHelp.Core`: `HelpSettings` (the two hotkeys, the model, `ConversationArguments`), `PictureFile`,
`WorkingFolderFiles`; tested in `tests/AxHelp.Tests`. The guides (HE-2.6) are the bundle's, `AxKit.Core/Ai/AiDocumentation`, and so are the rule file of axKit Tools
(`AxKit.Core/Ai/AxKitToolsRule`) and their config file (`AxKit.Core/Mcp/McpClaudeCode`), HE-2.8. axChatCloud's part: axKit Tools for every window
(`MainForm.AxKitToolsArguments`, FR-9.7), `--title` and the "message" hand-over
(`MainForm.TakeHandOver`, FR-9.2). `HotkeyForm`'s part: `OnHotkey`, `ExtraHotkeys` (the screenshot's key, without a name: kept out of Options and said by axHelp's own text).

## 6. Design decisions

- **HE-D1 axChatCloud is the conversation.** The user asked for axHelp as a seamless conversation just like
  axChatCloud's, with past conversations and agent work. axChatCloud has every one of these, checked with NVDA over many releases; a
  second chat window would copy it and drift. axHelp adds only what is its own: the hotkeys, the folder, the model.
- **HE-D2 One app, two hotkeys** (the user's choice of 2026-11-10 over two apps into one conversation): axDescribe's
  only work left was the picture, which is a message of the same conversation.
- **HE-D3 The model at the start, not `/model`.** A command-line model is the one setting Claude Code's saved default
  cannot override, so the fast chat stays fast; the subagent carries the strong model only where it is needed.
- **HE-D4 Ongoing, cleared by the user** (the user's decision, 2026-11-10), so
  that old answers stay reachable with the heading and reply keys.
- **HE-D5 The hotkeys are on Ctrl+Shift** (the user's decision of 2026-11-14, with axOpen's Ctrl+Shift+Space): at
  first the question mark's key, saying "help", and the greater-than sign's key beside it for the screenshot (HE-4.3);
  since 2026-12-20 Semicolon and Apostrophe, under the right hand's resting fingers, the maintainer: "i am tempted to
  make ; axhelp and ' axhelp with screenshot. it is just easier erhonomics for the most frequently used operation. then
  we can use , . / for other things" (Period and Slash are axOpen's two keys of things to come). Windows+Alt+H and
  Windows+Alt+S are retired: the user expected other programs to take them or to act on them. Not Ctrl+Shift+H or
  Ctrl+Shift+I, which are keys of axKit's editors and of every browser; not Ctrl+Shift+Enter, Excel's and
  several chat programs'. No window of axKit uses Ctrl+Shift+Semicolon or Apostrophe (AX-8.11). The cost outside
  axKit of Comma and Period, Word's and Outlook's smaller and larger font, is axClipboard's and axOpen's now.
- **HE-D6 The guides as files, told by a rule file** (`ai-help.md` AH-D7): the retrieval is Claude
  Code's own reading of a folder, and the instruction is a file of axKit's in `.claude\rules`, not a line in the
  user's CLAUDE.md (which is theirs and written once) and not a system prompt option on the command line (which
  Claude Code records with a conversation's first request, so it would not reach the conversation that goes on).
- **HE-D7 The conversation hides; it does not close.** A conversation the user returns to all day
  should cost nothing to return to. Closing would end Claude Code, and the next press would pay for its start and for
  the replay of the conversation, with the reading that goes with it. Hiding keeps the window, the caret, the text typed
  and Claude Code as they were; axChatCloud has one option for it and knows nothing of axHelp. Ending is still one
  command, in the conversation's own Session menu, and Quit axHelp ends everything of axHelp's.
- **HE-D8 The hotkey means "let me type"** (the user's decision, 2026-11-15): it always puts the focus in the message field, since that
  is what the key is pressed for; every other way back to the window leaves the user where they were reading.
- **HE-D9 Claude Code is started ahead only when the user turned that on; the setting is off at first** (the
  user's decision, 2026-11-15). By default Claude Code never starts, and so never contacts Anthropic, before the user
  acts: the first press of the hotkey. The instant return after that comes from hiding on close (HE-D7) and costs no
  new contact. A user who wants the first press instant too turns the setting on, and the guide says what it costs:
  memory, and Claude Code starting at sign-in. No prompt, no first-run question, no reminder: the setting is only in
  Options and in the guide. The other conditions stay: axChatCloud's agreement for Claude Code given, Claude Code
  installed.
- **HE-D10 The tools on the conversation's own command line; the instructions as a rule file** (HE-2.8). Three ways to give the conversation the tools were weighed against Claude Code's documentation
  (code.claude.com/docs/en/mcp and /cli-reference, read 2026-11-15).
  (a) A `.mcp.json` in the working folder, project scope: "Claude Code prompts for approval in interactive sessions
  before using project-scoped servers from `.mcp.json` files", a question at the start that is Claude Code's own
  security prompt for a file anyone could have put there; the file would sit loose at the top of the user's folder
  (HE-2.4), and a file in a folder cannot follow the consent, which lives in axKit's own setting.
  (b) `--mcp-config`, "Load MCP servers from JSON files or strings", on the conversation's command line: no approval
  question, decided anew at every start from that setting, in the one place that builds Claude Code's command
  line (root rule 12), and always this very program file. **Chosen.**
  (c) Nothing new, relying on Add axKit to Claude Code (MC-6.8, `claude mcp add --scope user`), which does make the
  tools available in every folder, the working folder included (checked 2026-11-15: a session in another folder had
  them). It stays as it is for the user's other Claude Code sessions, but it is not enough for axHelp: a user who
  chose Turn on only has no entry; the entry names the program file of the day it was made, whose broker is started.
  A broker reads the windows of every AxKit.exe of this account that is not a test run's (MC-6.3), so an entry of
  another copy (a development build beside the Store's) reaches this window too, and fails only when its program file
  is gone. The server on the command line has the same name, `axkit`, as
  that entry, so that the tools' names are the same either way and Claude Code can hold one axKit server: its
  documentation says of the scopes that "Claude Code matches duplicates ... by name" and "connects to it once"; it
  does not say so of a server given on the command line beside a user-scope entry of the same name. That case does
  not arise: a window whose user's Claude Code file names `axkit` already names nothing more, and the user's entry
  gives the tools (axChatCloud FR-9.7); the NVDA test plan's `/mcp` step checks it on a Claude Code that has both.
  The cost, accepted: an entry made by another
  copy of axKit gives that copy's broker, which sees only that copy's windows (MC-6.3); Add axKit to Claude Code in
  the copy in use makes the entry its own again.
  The file is a file, not the JSON on the command line, because npm's `claude.cmd` runs through cmd.exe, where an
  argument holding a double quote is refused (axChatCloud FR-1.2). It is in axKit's own folder, not the working folder.
  Claude Code's permission question for each tool is left as it is, not allowed ahead with `--allowedTools`: what a
  tool reads goes into the conversation and so to Anthropic, and skipping a question about that is the user's to
  choose ("don't ask again"), never axKit's default.
  The instructions are a rule file for HE-D6's reasons, and generated from `McpTools`, so that they cannot name a
  tool that is gone.

## 7. Testing

`tests/AxHelp.Tests` (the settings, the conversation's command line, the working folder's files, the picture files);
`tests/AxKit.Tests/AiDocumentationTests` (the guides: every app's among them, written where missing, again by another
version, a file of the user's kept); `AxKitToolsRuleTests` (HE-2.8: every tool of `McpTools` in the rule file and no
tool that does not exist, the caution's words, the length) and `McpTests` (the config file, and nothing while the
tools are off);
`tests/scripts/axHelp` (`01-start.txt` opens axHelp to axKit Tools and checks the rule file and the config file; the window, the conversation brought up from it and from a picture start, against the real
axChatCloud with Haiku; `02-hide-and-show.txt`: closing hides, the same window comes back with the focus in the message
field, coming back otherwise keeps the focus, Quit axHelp ends a hidden conversation); the hidden start itself is
`tests/scripts/axChatCloud/90-stream-hidden-window.txt`, and its conditions `HelpTests`: no script starts axHelp hidden, since
a hidden hotkey window has no automation channel; the NVDA test plan `docs/axHelp/nvda-test-plan.md`, whose real conversation and screenshots are
the user's by ear, with the test pictures of `tests/fixtures/pictures`.

**Decided and not built** (the maintainer, 2026-12-19 to 2026-12-31; `docs/axKit/local-help.md`;
`docs/axKit/plan.md`, phase 4 and "The decisions of 2026-12-25"; `docs/axKit/trust.json`). Nothing above changes
until it is built.

1. axHelp becomes local and self-contained, in place of the conversation with Claude described above: the plan
   is `docs/axKit/local-help.md`, built in phase 4, its decisions D1 to D8 all answered. In 6 it is the stages 0 to 5 of that page and no more (his answer of the evening of
   2026-12-25): its extras (the request templates filled in a
   discussion, a rule tree he edits, the recent activity of the apps as context) and the parsing of a plain
   question about a list moved out of 6, to 7.
2. axHelp is a protected app (`docs/axKit/trust.json`): in code it joins the list before the gate of layer a of
   phase 3 ships, in the change that takes axChatLocal out. A window knows a proved axHelp from every other
   program by the handshake (bundle SPEC.md AX-11.17), built and tested with layer a's gate.
3. It adds no MCP server and no other outside thing for now (his words of 2026-12-25).
4. An encrypted database that is unlocked may be read by axHelp, read-only, after his master password typed in
   axHelp, and a password field stays hidden from its text: written once in bundle SPEC.md AX-11.25 (his answers
   of the evening and the night of 2026-12-25).
5. Its two global keys come from the one background process of layer c, which has no window, as every key that works
   in any program does; a switch for each app in axSettings silences one app's key (his answer of 2026-12-31).
6. His answers of 2026-12-31, in full in `docs/axKit/local-help.md` section 8: axHelp keeps taking the selection and a
   screenshot, handled on this computer, and a different key sends the selection, never a screenshot, to a chat of axAI
   (D1, as the answers of 2027-01-01 in "In 7" changed it); it tries all its
   methods, and when none fits or the chosen one was wrong it says so and offers a list of handlers to try again with,
   axAI among them (D3); it may change a setting, each asked (D4); it keeps nothing past the window, with a log of
   questions as a switch, off at first (D7).
