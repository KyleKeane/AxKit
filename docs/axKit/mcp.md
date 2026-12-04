# axKit over MCP: every feature to a client the user allowed

Asked by the user on 2026-10-24: "programmatic access to all the features with very well defined MCP APIs but with
absolute protection". Specification first (the user's order: spec, infrastructure, build); the first stage, read and
open, is built (section 7, 2026-10-24), and since 2026-11-11 one tool runs a window's command (section 8) and the
first typed data tools read and add to axTask's lists (section 9).
It depends on two things before it: the security fixes of the security audit of 2026-10-24 (S-11 to S-13 above all),
and the command lists of `app-kit.md`, which are what the tools are made from. Requirements are numbered MC-n.m.

## 1. Goals and non-goals

- G1. An AI client (Claude Code first, any MCP client) can do in axKit what the user can: open an app on a path, list
  and read what a window shows, run any command a window's own menus have, and hear back what the window said (the
  command palette, the axKit menu and the Window menu stay the user's, MC-7.1).
- G2. Only while the user allows it, by a door per app with two switches, read and control, that are the permission
  (MC-6.4; since 2026-12-02 no client is paired; since 2026-12-03 per app, in place of the bundle's two switches):
  with an app's read on, any program of this Windows account can read what that app's windows show and open the app;
  with its control on too, run their commands. A sensitive app's door (MC-4.6) is opened only in its window, by the
  user, with its Session menu, until that window closes or hides. Every change heard as it happens, a command that acts outside its window asked of
  the user first, every call in an audit log the user can read in a window, written by the window that answered with
  the program that asked.
- G3. One definition: a tool is a window's command (`app-kit.md`), so a new app's commands are tools without a line of
  MCP code, and a command the user cannot see in a menu cannot be called.
- Non-goal: raw keys, typed characters or screen reading as tools (the test channel's `keys` and `type`). They make
  every safeguard below moot.
- Non-goal: any network listener. Not TCP, not HTTP, not on localhost: a web page can reach localhost.

## 2. Shape

- MC-1.1 **The broker**: `AxKit.exe mcp`, started by the MCP client as its child, speaking MCP over standard input and
  output (JSON-RPC 2.0, the stdio transport). It is not a window and holds no state of the apps; it is configured in
  the client as `{"command": "<installed AxKit.exe>", "args": ["mcp"]}`.
- MC-1.2 **The windows' side**: every axKit window serves one named pipe, `\\.\pipe\AxKit-mcp-<user SID>-<random>`,
  made with an access list for the current user's SID alone, remote clients refused; the broker finds the windows'
  pipes by that prefix. The pipe answers this user's programs at Medium integrity or above, the broker among them
  (since 2026-12-02; until then only a client whose process was the installed `AxKit.exe`): another Windows account,
  a program in an AppContainer and a program below Medium integrity are kept out, any other program of this account
  is not (bundle AX-11.13, MC-6.3).
- MC-1.3 The test channel (`automation.md`) stays a separate, test-only tool behind its own secret (S-11); MCP is never
  built on it.

## 3. Pairing and authentication

**The first design (2026-10-24), not built as written.** This section is kept as the record of what was first
specified. What the code does is section 7 (MC-6, read and open) and section 8 (MC-7, running a window's command);
where they differ from this section, they hold (MC-6.7 and MC-7.7 name what was left out).

- MC-2.1 **Off by default.** axKit menu → AI tools → "Let AI tools read and open axKit" in every window (MC-6.1), one setting for the
  bundle. Off: the broker answers every call with "axKit's MCP access is off" and nothing else.
- MC-2.2 **Pairing**: the first call of a client that is not paired shows a notice in the axKit window in front (or
  opens axStart's): "Claude Code asks to use axKit. It can: <the scopes asked>. Allow?", with Allow and Deny; Enter on
  Allow pairs, nothing else does. The client is recorded by its process's program file and its command line. The
  pairing key (256 bits) is kept for the user with DPAPI in `%LOCALAPPDATA%\AxKit\mcp.key`; each connection proves it by
  a challenge and HMAC, never by the key itself.
- MC-2.3 **Forget**: axKit menu → AI tools → Forget AI tools lists the paired clients with what each may do; Delete forgets one.
  Let AI tools read and open axKit, unchecked in the AI tools submenu (since 2026-12-03 axKit Tools, with a door per
  app, MC-6.1), turns the setting off at once and ends every connection.

## 4. Tools and what each may do

**The first design (2026-10-24), not built as written.** This section is kept as the record of what was first
specified. What the code does is section 7 (MC-6, read and open) and section 8 (MC-7, running a window's command);
where they differ from this section, they hold (MC-6.7 and MC-7.7 name what was left out).

- MC-3.1 **Scopes**, granted per client and per app at pairing and changed in "MCP clients…":
  - **read**: list the apps and their open windows; a window's title, status and focused item; a list's items; a
    text's lines (an editor's, a viewer's, a transcript's); what the window said lately.
  - **open**: start an app on a path or none, bring a window to the front without taking the keyboard from the user.
  - **change**: a command that changes the app's own state or a file the user opened in it (save, rename, stage, add to
    the queue, a field of an axTask item).
  - **act**: a command that acts outside the window: delete, move, run in axTerminal, send a message to Claude in
    axClaude, push, start a program, install, update.
- MC-3.2 **Tools are commands.** Every command of a window's command list (`app-kit.md`) is one tool, named
  `<app>.<command>` from its menu name ("axfile.delete", "axgit.commit"), with its scope from the command's own mark,
  its arguments typed (a path, a name, a text), its description from its help text. `tools/list` lists only the tools
  the client's scopes allow. Arguments are checked as the menu checks them: the same refusal says the same words.
- MC-3.3 **Confirmation**: an **act** tool is never run on the client's word alone. The window shows a notice naming
  the client, the command and its arguments ("Claude Code asks to delete notes.md in C:\work. Allow?"); only the user's
  own Enter on Allow runs it, a key the client cannot press (no key tool exists). "Allow for this session" is offered
  per tool, never for delete, install or update.
- MC-3.4 **Paths**: a path argument must be on this computer (`LocalPaths`), never a share, and inside the folders the
  user granted the client ("MCP clients…", folders); a path outside asks as an act tool does.
- MC-3.5 **Limits**: at most 10 calls a second per client; a text read is at most 1 MB per call.

## 5. What is never exposed

**The first design (2026-10-24), not built as written.** This section is kept as the record of what was first
specified. What the code does is section 7 (MC-6, read and open) and section 8 (MC-7, running a window's command);
where they differ from this section, they hold (MC-6.7 and MC-7.7 name what was left out).

- MC-4.1 axPass: no tool reads or copies a password, the master password, a key file, notes, a generated password or a
  field marked secret. With the read scope a client may know whether a database is open and locked, and the titles of
  entries in the group shown, only after a pairing that names axPass explicitly. No tool unlocks. (As built: axPass is
  a sensitive app, MC-4.6.)
- MC-4.2 axClip's history contents; the clipboard itself. (As built: axClip is a sensitive app, MC-4.6.)
- MC-4.3 Any field the window marks secret (`IsSecret`, S-12), in any app.
- MC-4.4 The settings files, the logs, the pairing key, the audit log's writing.
- MC-4.5 A test fails when a tool of axPass exists beyond MC-4.1, or when a command marked secret is listed.
- MC-4.6 **The sensitive apps** (built as axKit Tools' door per app, 2026-12-03; docs/axKit/road-to-6.md, "Revised the
  same evening, and this is what is built"; before that, from 2026-11-30, the apps that were never read):
  axClip (the clipboard's history), axPass (passwords) and axChatLocal (a conversation with a language model on this
  computer or the local network; `docs/axChatLocal/local-system.md` D1, D2). One field makes an app sensitive,
  `Dispatch.App.Holds`, what its window holds ("This window holds passwords."), and `Sensitive` is computed from it;
  `NoAiHelp` and `Report` are a sensitive app's words beside it. A sensitive window's door of axKit Tools lives in the
  window's memory: closed when the window opens, opened only by the user, in that window, with Session, Open this
  window to axKit Tools and the answer to its notice (Read, Read and control, or Cancel), closed by Session, Close
  this window to axKit Tools, by the window's hiding (axClip, `HotkeyForm.HideWindow`) or by the window's end. While
  the door is open a hotkey window does not hide by itself when another program comes to the front (the closing look
  at 54fc94be, M1, the coordinator's decision, which the maintainer can turn back: until then the door closed as the
  user went to the assistant, without a word); it stays up until the user hides it, with Escape, Session, Hide,
  Alt+F4, the hotkey, the Window menu's Close all windows, or a paste or copy that hides it, and each of these closes
  the door. Kept up so it is an ordinary window, not on top of every program as the hotkey shows it: the program the
  user goes to lies over it, so that no picture of that program (AI help's, which copies the screen inside the front
  window) holds it, and the program that came in front is the one the front goes back to and a paste goes into (the
  closing look at 322f76d5, M1 and L2; `HotkeyWindow.WhenAnotherProgramIsInFront` and `HotkeyWindow.OnTop`, the
  latter set by the door's own open and close). That hide is silent: every hide is then the user's own, and the door's question says it beforehand, in its details, in a
  hotkey window with the sentence "axClip stays up while it is open to axKit Tools; hiding it closes it to them." (the
  app's name from `Dispatch`). The two items are in the app's Session menu since the second look at
  15d63a62 (until then axKit menu, axKit Tools), added in one place of the window base (`AxKitForm.AddSessionDoor`),
  their letter T, or W where the Session menu has a T already (axChatLocal's Start the server), marked act and
  withheld from the tools; the axKit Tools submenu of a sensitive app holds one item in their place, "This app is
  sensitive: its door to axKit Tools is in the Session menu", which says that and does nothing else, whatever the
  door's state (the closing look at 54fc94be, L5: until then it named the Open item, which the Session menu shows only
  while the door is closed). Its pipe starts when the door opens and stops when it closes, so
  that while closed the window is listed nowhere and answers nothing; what it said before the door opened is never
  handed over. No file opens it (an entry for a sensitive app in `mcp.json` is passed over and never written), the
  actions for all apps never touch it, and no tool opens a sensitive app (`axkit_open` refuses it, and every menu item
  that opens one is withheld from the tools, `WindowMenu.OpensApp`). Whatever the door, a sensitive window records no
  announcement in its recent actions (`AxKitForm.RecordsAnnouncements`, RP-4.2), its report holds no content of the
  window (every field taken as secret, and axChatLocal's report form says that nothing of the conversation is in it),
  AI help refuses where the app says so (axChatLocal, ai-help.md AH-1.5), a field marked secret is never read (MC-4.3),
  an item withheld from the tools stays withheld, no report is drafted in it (the broker hands a draft to the newest
  window that is not a sensitive app's, MC-9.11; a request that reaches one all the same is answered "No draft opens
  in axPass, a sensitive app: its report holds nothing of what its window shows, and a draft could.",
  `McpReport.SensitiveRefusal`), and a tool's request it asks the user about is recorded in its recent actions without
  its target or text, as a list's name and as a notice's title (`McpRun.AskRecorded`, `McpRun.AskTitleIn`; the
  closing look at 54fc94be, L4: until then the text was kept), and with "An AI tool" in place of the name the tool
  gave itself (`McpRun.SensitiveSpeaker`; the closing look at 322f76d5, L3: forty characters of the tool's choosing
  would ride into a report; the notice's text, which is not kept, names the tool as before). `PrivateWindowsTests` holds every app of `Dispatch.Apps` on one
  side of the field, with the reason for each standard one, and fails on an app whose own code keeps a secret
  (`UserSecret`), talks to a model server (`AxKitHttp.ForChat`) or shows a model's replies (`AiCaution.Replies`) and
  is not sensitive; `SensitiveDoorTests` holds that the door opens from the answer of its question alone.

  Since the lock-down, round 2 (point 3): whatever the door, never for axKit Tools: axPass's Copy password and Copy
  user name (in the Entry and the Field menus) and Open URL (the entry's address goes to the browser; the closing
  look at d24044ba, L5), axClip's Remove and Clear history (no undo), axChatLocal's Forget the kept key and Stop the
  server. axPass's changes of the database, New entry, New group, Rename and Change, are act: asked first, the
  question naming the entry by its title, never a secret. The door's question is one list over the window, as every
  question is (the maintainer's rule; the closing look at d24044ba): its name, heard as it opens and again at any
  letter typed, is "Open this window to axKit Tools?" with what the window holds, for axClip "The history holds 14
  items; a program can read every one.", counted as the question opens, for the other sensitive apps their own
  sentence; its rows start on the first answer: "Clear the history, then open for Read", "Keep the 14 items and open
  for Read", "Clear the history, then open for Read and control", "Keep the 14 items and open for Read and control",
  then "Read the details", which shows the question's whole text, and "Cancel (Escape)"; Enter takes the row, Escape
  opens nothing and clears nothing (the maintainer, 2026-12-03: the user hears and acknowledges the choice to leave
  the history, never through a check box). With an empty history, and in the other sensitive apps, the two plain
  answers "Read" and "Read and control" stand. The answering keys hold for a moment as every question's do. What the
  window holds is read again at the answer, the count and a counter of every change (`ClipHistory.Changes`; the
  closing look at d24044ba, L7: at the history's cap of 200 a copy leaves the count as it was): when either changed,
  nothing is opened or cleared and the question comes again, its name then saying first "The history changed while
  you were asked: it held 14 items and holds 15 now. Nothing was opened or cleared; you are asked again.", or, with
  the count as it was, "The history changed while you were asked: it still holds 200 items, not the same. Nothing was
  opened or cleared; you are asked again." The clearing is the window's own Clear history, done before the door
  opens. The window base builds the question (`AxKitForm.ShowDoorQuestion`); an app adds what it holds through one
  hook (`AxKitForm.HoldingAtDoor`, a `DoorHolding`: the noun, the count, the change counter and the clearing). A sensitive window's open door also closes when Windows locks, the user switches to
  another account, a remote session ends or the user signs out (`SystemEvents.SessionSwitch`; the coordinator's
  decision, which the maintainer can turn back), with the same line in the window's log as a hide: "The door to axKit
  Tools closed: Windows locked" ("...: the window hid"). Not built: shutting a sensitive window out of screen
  captures (`SetWindowDisplayAffinity` with `WDA_EXCLUDEFROMCAPTURE`): screen magnifiers that copy the screen, as
  Windows Magnifier's lens and docked views and SuperNova do, show such a window black or empty, and NVDA's
  recognition of the screen (OCR) gets nothing of it; the maintainer runs Magnifier at times.

## 6. Heard and recorded

**The first design (2026-10-24), not built as written.** This section is kept as the record of what was first
specified. What the code does is section 7 (MC-6, read and open) and section 8 (MC-7, running a window's command);
where they differ from this section, they hold (MC-6.7 and MC-7.7 name what was left out).

- MC-5.1 Every command an AI tool runs is said in the window it acts on, whatever its mark, a read or an open as well
  as a change or an act: "Claude ran Say the status" (`AxKitForm.RunForMcp` asks no mark; MC-7.5 has the words).
  Corrected on 2026-11-16 to what the code does: the first design had only a change or act run announced, as "Claude
  Code: deleted notes.md", and reads silent, counted in the status bar ("AI read 3 times"); neither was built
  (MC-6.7).
- MC-5.2 The audit log, `%LOCALAPPDATA%\AxKit\mcp-audit.log`: the time, the client, the tool, a hash of the arguments
  and their kinds, the result, whether the user confirmed. axKit menu → AI tools → Read the log opens it in
  axPreview.

## 7. The first stage as built (2026-10-24, the branch `app-kit`): read and open

Step 3 of section 8, with the choices it needed; what is not here waits for the later steps.

- MC-6.1 **The doors per app** (2026-12-03, the maintainer's decision, docs/axKit/road-to-6.md, "Revised the same
  evening, and this is what is built"; until then two switches for the bundle, "Let AI tools read and open axKit" and
  "Let AI tools run commands", in `{"enabled": ..., "runCommands": ...}`). Each standard app has a door of axKit Tools
  with two switches, read and control, control implying read: `%APPDATA%\AxKit\mcp.json`,
  `{"apps": {"calc": {"read": true, "control": false}}}`, by the app's verb, every door closed without an entry and
  control without read counting for nothing. The old file's `enabled` and `runCommands` are passed over and never
  written again: no migration, every door closed after the update. A sensitive app's door is not in the file
  (MC-4.6): an entry for one is passed over and taken out at every write. The switches are in the bundle's menu,
  never an app's Options (the user's rule of 2026-10-24): axKit → axKit Tools ▸ (T) in every window. In a standard
  app: **axKit Tools can read this app** (R) and **axKit Tools can control this app** (C), checked from the file as
  the submenu opens; in a sensitive app, in their place, the one item **This app is sensitive: its door to axKit
  Tools is in the Session menu** (T), which says where the window's door is, whatever its state (MC-4.6; until the
  second look at 15d63a62 the door's two items were here). Then in every app **Read on for all apps** (A), **Control on for all
  apps** (N) and **Off for all apps** (F), which set every standard app's door in one write and never a sensitive
  one's, then **Add axKit to Claude Code** (D) and **Read the log** (L). The whole submenu is withheld from the tools
  (AK-2.6, exception 3). Turning reading on, for this app or for all where any was off, asks once, a notice saying
  what it allows, as it is: its title "Let axKit Tools read <app>?" or "Let axKit Tools read all apps?", its text
  `McpAccess.Explanation` ("axKit Tools let programs running as you read or control this window through axKit; axKit
  cannot speak for other ways a program might watch your screen."), then "While it is on, any program that runs
  under your Windows account can read what the <app> windows show (their text, lists and status) and open <app>: an
  AI tool such as Claude Code, and any other program of yours. No program is asked about one by one: this switch is
  the permission.", then whether control comes with it (when the user chose control, "Control is turned on with it,
  so such a program may also run the windows' commands, each said as it happens, a command that acts outside its
  window asked of you first."; else "The windows' commands are run only after you also turn on control (axKit Tools
  can control this app), which is off."; axTask's and all apps' name the axTask lists too), for all that "axClip,
  axPass and axChatLocal are not touched: each is opened only in its own window, by you, with Session, Open this
  window to axKit Tools, until that window closes or hides.",
  and "Every call is written in the log by the window that answered it, with the program that asked (axKit Tools,
  Read the log). What an AI tool does with what it reads is under its maker's terms, and it may send it to its maker's
  service."; with **Turn on and add to Claude Code** (the default, when Claude Code is found), Turn on only, and
  Cancel. Turning control on while read is off asks the same notice, and its Turn on opens both; control on or off
  while read is on, reading off (control goes with it), and Off for all apps need no question. Each change is said:
  "axCalc, axKit Tools: read" (none, read, read and control: the three words a window's title will use), or for all
  "Every app but axClip, axPass and axChatLocal, axKit Tools: read". Read on for all apps sets every standard app to
  read exactly, control off where it was on. Adding to Claude Code (MC-6.8) runs Claude Code's own `claude mcp add`
  for this user's every folder with this very `AxKit.exe` and the argument `mcp`; without Claude Code the notice gives
  that command line to copy. "Read the log" opens the audit log in axPreview. "Forget AI tools", which forgot every
  paired client, went with pairing on 2026-12-02 (MC-6.4). Each window asks its own app's door at every connection,
  read from the file then, so that turning a door off in one window ends every program's access to that app at its
  next call. The file is plain data (bundle AX-5.6, the maintainer's decision of 2026-12-02): what it says of a
  standard app is used, whoever wrote it, a hand edit and a restored backup included; the seal it carried from 3.7.0
  until then is passed over, and its key file, `%LOCALAPPDATA%\AxKit\mcp.key`, is no longer read or written. The
  `clients` list a file of before 2026-12-02 holds is passed over too. A change that was not written is never said as
  made (2026-11-27): when the file could not be opened or written (another program held it, `repairs.md` R-51),
  nothing is written and the window shows "axKit Tools were not changed: the setting's file could not be opened a
  moment ago, so it is left as it was. Try again." (`McpAccess.Change`); when the file is empty or holds no JSON
  object, nothing is written either, every standard app's door stays closed, and the window says so in words of its
  own: "axKit Tools were not changed: its file, mcp.json in axKit's settings folder, is empty or holds no JSON object,
  so it is left as it was and every standard app's door is closed. Delete the file, or put it right in axJSON, and
  turn the switch again." (`McpAccess.NoObject`; the second look at 15d63a62, L5; "every standard app's door" since
  the closing look at 54fc94be, L8, since a sensitive window's door is not in the file). One app's entry that does not
  read (a value of the wrong type) costs that entry alone: the others are used, and it is left out at the next write
  (`EachDoorAlone`, as consent.json's agreements are read). Only standard apps' verbs are kept: an entry for a
  sensitive app or for a verb no app has is left out at every write, and not before (the closing look at 54fc94be,
  L7): until a switch is turned an entry of a verb no app has stays in the file, and an app added later with that verb
  would read it. What another window wrote meanwhile is kept
  (bundle AX-5.7).
- MC-6.2 **The windows' pipes**: every window serves its own pipe, `\\.\pipe\AxKit-mcp-<user SID>-<random>`, for the
  current user alone and refused over the network (the access list of S-11). The broker finds them by listing the
  pipes with that prefix, so no file names them. A standard window serves its pipe from its first showing and
  answers every request, the broker's `hello` included, with "axKit Tools are closed for <app>: axKit menu, axKit
  Tools, axKit Tools can read this app." while its app's read is off, so that `axkit_windows` leaves it out. A
  sensitive window (MC-4.6) serves its pipe only while the user has opened its door, and none at all otherwise. The
  test channel stays apart (MC-1.3). A test run's windows name their pipe
  `...-run<mark>-<random>`, the mark twelve hex digits of the run's folder (`AppPaths.RunMark`, the same as its
  mutexes'), and a broker lists only the pipes of its own kind (`McpPipeName.SameKind`): the user's broker the user's
  windows, a run's broker that run's (2026-11-12: a run's broker had knocked on the user's own windows). A window's id is the pipe's random part either way. A window put away by
  its own close and running on (axClaude's `--hide-on-close`, axHelp's conversation while hidden; `AxKitForm.PutAway`,
  2026-11-15) answers every request, the broker's `hello` included, with "This window is hidden", so `axkit_windows`
  leaves it out and nothing reads or runs anything in it until its user brings it back. So does every window that
  is not shown (2026-11-27; `McpChannel.HiddenWindow`, "This window is hidden until its user brings it up. Nothing
  was read or done."): a hotkey window running in the background (axStart, axHelp, axTemplate's launcher) is no open
  window to the AI tools, so that the question of MC-6.5a and a drafted report
  (MC-9.11) never open where nobody sees or hears them. A window that is minimized is shown, and answers.
- MC-6.3 **One request, one answer, on a pipe of this account's alone**: the broker connects to a window's pipe, writes
  one line and reads one line; the window reads the line, asks the setting, and answers. Neither end asks the other
  to prove itself (the maintainer's decision of 2026-12-02): the pipe's access list lets in this Windows account
  alone and refuses the network (MC-6.2), the account's boundary is Windows', and a program of the same account at
  Medium integrity or above is outside the threat model (bundle AX-11.13). Until then the window answered only a process running this very program
  file, the broker spoke only to a pipe served by it, and each end answered a challenge of the other's with an HMAC
  under a key in `%LOCALAPPDATA%\AxKit\mcp.key`; that file is no longer read or written. What follows from it: a
  broker reads the windows of every AxKit.exe of this account that is not a test run's (MC-6.2), a checkout's build
  and an installed one side by side included, and a program of this account can ask a window's pipe directly, where
  everything that guards holds as it does for the broker, since all of it is the window's: its app's door, the
  sensitive windows' doors, the question before a command that acts outside its window, the hidden windows' refusal, the
  draft report's limits and the log (MC-6.6). **A pipe is used only when this user owns it and it is not below
  Medium integrity** (the second looks at d439333f and 1d49fd6f, 2026-12-02): a pipe's name is free for anyone to make, another Windows account included, and until then
  the broker wrote its requests to any pipe of the right name and believed its answers. Every client of an axKit
  pipe (the broker, the relays of Claude Code's questions and events, the test runner) connects through
  `AxKit.Core/UserPipe.Connect`, which reads the pipe's owner and its mandatory label on the connected handle and
  gives the pipe only when this user owns it and it is not below Medium integrity (`UserPipe.Security` makes every
  pipe with this user its owner; a pipe without a label is Medium): a process of this user at Low integrity, a
  sandboxed one that is no AppContainer, makes a pipe this user owns, and until the second look at 1d49fd6f it was
  sent an AI tool's request, a hook event or Claude Code's permission question and its answer was believed. To a
  pipe refused nothing is written. That keeps out, with no secret, another Windows account, a program in an
  AppContainer and a program below Medium integrity; any other program of this account is not kept out (AX-11.13).
  `UserPipeTests` holds that no file of `src` makes a pipe's client end itself, and stages a Low pipe to show it
  refused. A window serves one instance of its pipe for its life, disconnected after each request, so that the
  name is never free between two (the hooks' and the questions' pipes did so already). The
  broker connects at the Identification level, so a window can never act as the user it serves. A request
  longer than 64 KB is not read, nor an answer longer than 8 million characters (eight times the longest text a
  window gives), which ends the exchange; a request not sent within two seconds of the connection is not waited
  for, so that a client that connects and sends nothing cannot hold the window's pipe; a request waits at most ten
  seconds for the window's thread; whatever fails is the call's answer and never ends the window's process or the
  broker.
- MC-6.4 **Each app's door is the permission** (the maintainer's decision of 2026-12-02, until then pairing; per app
  since 2026-12-03, until then the bundle's two switches). An app's read and control (MC-6.1, MC-7.2), and a sensitive
  window's door (MC-4.6), are what the user allows, and nothing else is asked: no AI tool is allowed one by one, none
  is remembered, and no window asks about the program that calls. With an app's read on, any program of this Windows
  account can read what that app's windows show and open the app (an app that starts a program asks the user first,
  MC-6.5a; a sensitive app is never opened by a tool); with its control also on, it can run the app's windows'
  commands, move to a form's field and, for axTask, add items to its lists, each said in the window as it happens
  (MC-7.5), a command that acts outside its window asked of the user first (MC-7.3). The read notice says so in these
  words (MC-6.1). Each window decides by its own app's door, and the broker asks a door itself only where no window
  answers (`axkit_open`, a typed data tool's app, an offered command's axClaude); `axkit_apps` is always answered,
  with each app's state. Every call is written in
  the log by the window that answered it, with the program that asked (MC-6.6). Other Windows accounts are kept out
  by the pipes' access list and by their owner (MC-6.2, MC-6.3).
  Until 2026-12-02 a client was paired: known by the program file of the broker's parent process, asked about once
  in a notice of the newest window ("<name> asks to use axKit", Allow behind a check box of consent, Deny the
  default, a minute's hold after a Deny), kept in the setting's `clients` list, forgotten by "Forget AI tools", and a
  program that runs any script it is given was never paired; with ten calls a second at most for one broker. All of
  it was the broker's, and went: a program of this account can start `AxKit.exe mcp` itself, with a parent process
  that names a paired client, or write to a window's pipe without the broker, so the pairing told no program apart
  from another and guarded nothing the switches do not. The agreements for AI tools it left in consent.json mean
  nothing any more; About, Consents still lists them, and withdraws them. Against code already running as the user
  there is no protection here, nor anywhere on Windows: such code can read every window through UI Automation
  without axKit at all (bundle AX-11.13).
  The name a client gives in `initialize` is its own word, for the window's announcements and the log, its hidden
  characters made visible (`DisplayText`). What a window
  announces is kept for `axkit_window_said` only from the first call answered while the access is on, never from before
  the file last changed, and in a sensitive window never from before its door opened.
- MC-6.5 **The tools** (all `read` but the last): `axkit_apps` (the apps, each with its verb, its name, what it opens,
  `tools`, its door as the file holds it, "none", "read" or "read and control", or for a sensitive app "sensitive: only
  the user opens it, in its window (Session, Open this window to axKit Tools)", and `asksFirst`), `axkit_windows` (the
  open windows that serve a pipe: an id, the app, the title), and for one window by its id `axkit_window_state` (title,
  status bar, the notice shown and its text, the focused control and its value, a secret field as "protected"),
  `axkit_window_list` (the focused list's items, or the window's first list), `axkit_window_text` (the window's
  main text, at most 1 MB: the focused text, or the window's first visible text of several lines when the focus is in
  none; in a console window, axClaude's and axTerminal's, its view, the conversation or the terminal, wherever the
  focus is, with the text field the focus is in named beside it, its name and caret line and never its text; until
  2026-11-15 the focused field came first there too, so the tool read the empty message field and never the
  conversation; each kind of window says its main text, `AxKitForm.McpMainText`; a secret field "protected"), `axkit_window_commands` (the window's command list: label, key,
  mark, and since 2026-11-11 the menus that hold it; MC-7 runs one; never the command palette itself, nor anything of
  the axKit menu or the Window menu, which are the user's, withheld whole where the menu bar is made, the second look
  at 15d63a62, H1, L1, L2: axkit_windows and axkit_open reach the other apps) and `axkit_window_said` (what the window announced since the last call, the
  last 50). A notice withheld from the AI tools (`Notice.NotForAiTools`; About, Licence, whose list of the user's
  agreements holds folders, repositories and files, bundle AX-11.5a; the second look at 2032522e, M2): while it is
  open, the state and a run's answer give its title and never its text, the state with the member `noticeWithheld`
  true so that a withheld text is told apart from a notice without text (the closing look at 7ac85f6b, L3), the
  focused control without its value, the
  text answer and the list answer are an error ("The window shows the user a notice or a question whose text is not
  given to AI tools."), `axkit_window_field` is refused with the same words, and what the
  window says is not kept for `axkit_window_said`. The About, Licence item itself is withheld (AK-2.6, exception 3).
  **One rule of what a tool may read** (the lock-down, round 2, point 4; `AxKitForm.ReadingForTools`, which the state,
  the list, the text and the field follow): the list of a question that shows what a command would send (MC-7.3a) is
  read by its name without it; while a notice or such a question is withheld, no value; a hidden field is
  "protected"; a text field that is not the window's text for the tools (the message field and the command field of a
  console window, a field of a notice there) gives its name alone: the state no longer gives the caret's line of the
  message field, which the text answer never gave. Find over a withheld notice is withheld too, and the word typed in
  it is not the one a later Find shows (the closing look at c1bb8699, L10). Every read runs as a tool's run
  (`AsToolCall`), and a window that is not shown is asked on its own thread, at the moment of use (322f76d5). `axkit_open` (`open`): an app by its verb, only while that app's read is on ("axKit Tools are closed for <app>: ..." otherwise), and never a sensitive app ("axKit Tools are closed for axPass, a sensitive app: only the user opens it, in its window: Session, Open this window to axKit Tools.", 2026-12-03; every menu item that opens a sensitive app is withheld from the tools too, `WindowMenu.OpensApp`), on a path or none (every access layer, which starts a program as it opens, an act, MC-3.1, `Dispatch.App.RunsAProgram`, and any app on a path, axTask's making the path its top folder, MC-D12, only after the user's yes, with the full path, MC-6.5a and MC-7.0); the path fully qualified, on this computer
  (`LocalPaths`), through no link (a junction or a symbolic link, which may lead to a share; asked part by part
  before anything follows it), existing, and of a kind the app opens (`Dispatch.PathFor`). The path is first read as
  Windows reads it (`Path.GetFullPath`, 2026-11-27): forward slashes become backslashes and `.` and `..` are worked
  out, so that every check, every refusal and the argument the app is started with are of one spelling; until then
  a path written with forward slashes was one part to the link check, which passed it. Started as
  `AxKit.exe <verb> <path>` with the arguments as a list, never through a command interpreter. An open axKit window
  starts it where there is one (2026-11-27; the window that started this session's Claude Code first, else the
  newest, as for the question of MC-6.5a: the broker's request `start`, `AxKitForm.McpStartApp`, which checks the
  arguments again and refuses an app that is asked first), so that the new window belongs to the user's desktop and
  not to the AI tool's processes: the broker is a child of the AI tool, and over axClaude's stream everything under
  Claude Code is ended together when Claude Code is restarted or its window closes (`ChildJob`, which lets nothing
  leave it), so that an axDown the broker had started went with them, its unsaved text lost. With no window open, or
  one that says it did not start the app and will not, the broker starts the app itself, through ShellExecute on the
  program file (which hands the new window none of the broker's handles), after it has read the app's door once
  more: a door closed since the first read, which may be why the window refused, is answered with the door's own
  refusal and nothing is started (the closing look at 322f76d5, L4). The app is started once (the second
  review of 2026-11-27): the window answers one of three things, that it started the app, that it did not and will
  not (a refusal, or the request given up before its thread took it), or that it took the request up and has not
  finished (`notKnown`); the broker waits for that answer longer than the window may take over it (25 s against 20)
  and starts the app itself only on the second (`McpTools.StartOutcomeOf`). Where the window may be starting it, or
  no answer came to a request that went, nobody starts it again, and the client is told "whether the app opened is
  not known: look at axkit_windows before you ask again". Until then both sides waited ten seconds and every answer
  that was no yes counted as a refusal, so a window that was busy for ten seconds and the broker each started the
  app. What remains: with axClaude's window put away and no other axKit
  window open, an app opened over the stream is still one of Claude Code's processes and ends with it.
- MC-6.5a **Asked first** (the maintainer's choice of 2026-11-24, "Yes, asked each time", after Claude, refused axTask
  on the management folder, wrote list files directly). An app that runs a program (`App.RunsAProgram` in
  `Dispatch.Apps`: every access layer, since the lock-down of 2026-12-03, point 7; axClaude and axTerminal alone until
  then) on a folder or none, and any app on a path a tool gave (point 5; axTask on a folder alone until then)
  (`McpTools.AsksFirst`), are not started by the broker (axChatLocal was asked first from 2026-11-30, since it
  may start llama.cpp's server on its kept connection; since 2026-12-03 it is a sensitive app, never opened by a tool,
  and `RunsAProgram` still marks the items that open it act). It sends the checked arguments to the window whose
  process started this session's Claude Code (axClaude, axHelp; the same search as MC-9's offer), or else the newest
  axKit window, and that window checks them again and asks (`AxKitForm.McpAskToOpen`): the notice "Open axTask?" whose
  text starts with the AI caution (`AiCaution.OpenAsked`), then "Claude asks to open axTask on <folder>. This makes it
  the folder axTask works in: ..." (`McpTools.OpenMeans`; for axClaude, Claude Code starting there, for axTerminal a
  shell; the folder with its hidden and reordering characters made visible, `McpTools.OpenWhere`, 2026-11-27), the
  buttons No, first, the default and Escape, and Open, which starts the app as the Window menu does. No
  says "axTask not opened". The client's answer is at once: "The user is asked in this <app> window whether to open
  axTask; it opens only if they choose Open." Refused as a drafted report is (MC-7.8: a notice or a Windows dialog open,
  the key test, the user typing); held to the app's read (MC-6.5) and not to its control, since nothing happens before
  the user's own Open.
- MC-6.6 **The log**: every call in `%LOCALAPPDATA%\AxKit\mcp-audit.log`, one
  line: the time, the client's name and program, the tool, the first 16 hex digits of the SHA-256 of its arguments,
  and the result (done, refused and why, failed). The arguments themselves are not written. **The window that
  answers a call writes its line** (the second look at d439333f, 2026-12-02; `McpChannel.Answer`, after the answer
  is written, for every request but the broker's `hello`, a refusal too): until then the broker wrote it, and a
  program that asked a window's pipe directly left no line. The client's name is the request's own word (a program
  that names none is "An AI tool"); the program is the one at the pipe's other end as Windows names it, and when
  that is axKit's own broker, the program that started the broker, which is the AI client (`McpAudit.Asker`). Both
  are a record of who asked, never a gate. The broker writes only what no window answered: its own work (the list of
  apps and of windows, an app it starts itself) and its refusals (an app's door closed where no window answers, no
  such window)
  (`McpBroker.Run`). The limit of ten calls a second for one broker went on 2026-12-02 with pairing: it stood in
  the broker alone, where it held no program that did not choose to go through it. A line of
  `axkit_window_run` says what became of the command, named by the label the window matched and never by the
  client's own argument (`McpAudit.RunResult`, 2026-11-27): "done: ran Word wrap" only for a command the window
  ran; "asked the user: Delete" for an act command, which runs only on the user's Yes in the window (MC-7.3; what
  the window then says tells what the user answered); "not run: Find" when a notice, a dialog, the
  switch or a disabled item stopped it in between; "not known" when the window had not taken it up or closed.
  Until then every run without an error was written "done: ran" with the name the client gave. A line of
  `axkit_open` says the same of an app (`McpAudit.Result`, the third review of 2026-11-27): "asked the user" for
  an app that is asked first (MC-6.5a), where nothing opens before the user's Open, and which until then read
  "done"; "not known" when the window that was asked to start the app did not say how it ended, which until then
  read "refused or failed" though the app may have opened; "done" only for an app that was started. The window's
  own log says each time it gives a start up (the request never taken up by its thread; taken up and not ended in
  time), and the broker counts a request as sent to a window only once its line has gone to the pipe. A client
  that asks again at once after "not known" can still start the app a second time: the priorities list has it.
- MC-6.8 **Added to Claude Code**: Claude Code found where axClaude finds it (`AxKit.Core/ClaudeCodeProgram`, one
  search for both since 2026-11-09, axClaude FR-1.2: `claude.exe` or `claude.cmd` in every PATH folder, then its
  installer's `%USERPROFILE%\.local\bin\claude.exe`, then npm's `%APPDATA%\npm\claude.cmd`; a `.cmd` runs through
  cmd.exe by FR-1.2's rule, every argument quoted, and a path holding a percent sign, an exclamation mark or a double
  quote is refused with the sentence that names it, shown as Claude Code's error line is); run without a window, off the window's
  thread, with the arguments as a list: `claude mcp remove --scope user axkit` (an earlier entry, perhaps of another
  build, gone; its failure when there is none is ignored), then `claude mcp add --scope user axkit -- <AxKit.exe> mcp`.
  The result is said: "axKit is added to Claude Code: a new Claude session can use it", or Claude Code's own error
  line. Never in a test run, which must not touch the user's Claude Code settings. The entry this writes is the
  top-level `mcpServers` of Claude Code's own file of the user's (`.claude.json` in the profile, or in
  `CLAUDE_CONFIG_DIR`); since 2026-11-26 every axClaude window reads that file at each start of Claude Code, read
  only, to know whether the entry is there (`McpClaudeCode.UserFile`, `NamesServer`; MC-6.9), and logs only that it
  was found.
- MC-6.9 **Given to every conversation by itself** (2026-11-15 for axHelp's conversation, `docs/axHelp/SPEC.md`
  HE-2.8, HE-D10, then by the option `--ai-tools`; every axClaude window since 2026-11-26, the option accepted and
  changing nothing). Every axClaude window, screen and stream alike (axClaude FR-9.7), gives its Claude Code this very
  `AxKit.exe` as the server `axkit` at every start, **only while any standard app's read of axKit Tools is on**
  (`McpAccess.AnyRead`; until 2026-12-03 while Let AI tools read and open axKit was on), and not
  when the user's own Claude Code configuration names `axkit` already (MC-6.8: that entry gives the same tools, and
  the server is never named twice). Otherwise it writes
  `%TEMP%\AxKit\claude-mcp.json` (`McpClaudeCode.ConfigText`: `{"mcpServers": {"axkit": {"type": "stdio",
  "command": "<this AxKit.exe>", "args": ["mcp"], "alwaysLoad": true}}}`; written again when it names another program
  file; `alwaysLoad`, since 2026-11-26, makes Claude Code wait for the server before its first request, five seconds at
  most, and load its tools up front, since a message sent in the first seconds once went out before the tools were
  there) and adds
  Claude Code's `--mcp-config <file>` to the command line (`McpClaudeCode.SessionArguments`). Off: no file, no
  argument. The consent is unchanged and is the gate: nothing here turns the access on or allows
  commands to run; the broker Claude Code then starts is the same `AxKit.exe mcp` as MC-1.1's, refused and logged
  as every broker. No registration is written into Claude Code's settings for it, so MC-6.8
  stays the one registration for every folder, and a test run, which never runs MC-6.8, can use this one: the file
  is in the run's own folder. The same server name as MC-6.8's entry, so that there are never two axKit servers'
  tools in one session. No new program start of axKit's and no network contact: Claude Code starts the broker, as
  it does for a registered server. What Claude reads through the tools is part of its conversation and goes to
  Anthropic as the rest of the conversation does, as before.
- MC-6.7 **Not in this stage**: change and act tools and their confirmation (MC-3.3; since 2026-11-11 section 8), the "MCP clients…" list with
  scopes per app and folders (MC-2.3, MC-3.4), the reads counted in the status bar (MC-5.1), axPass's titles (MC-4.1).

The test runner is a client like any other (2026-11-16, `docs/axKit/user-workflows.md` WF-9): a run of
`tools/AxAutomate` given `--ai-tools` runs the `do` steps of the scripts through `axkit_window_run`, as the client it
already is in the scripts of `tests/scripts/mcp`. It adds no tool and changes no gate, no rule and no word of this
document. In each script it turns the window's app's read on in the window's menu, makes its first call and
turns the app's control on, by the very steps of `tests/scripts/mcp/02-run-commands.txt`, and writes nothing
into a settings file; it runs only commands the tools run without asking (never an act command, whose question only
the user answers, MC-7.3), and each is said in the window as it runs (MC-7.5). Its broker is started with the run's
home folder, so it reads the run's own `mcp.json` and lists only the run's own windows (MC-6.2): never
the user's windows or setting. The mode is described in `docs/axKit/automation.md`.

## 8. Running a window's command (2026-11-11, the branch `push2/mcp-run`)

The first part of the user's request of 2026-11-10, "everything in axkit should be very clearly operational via mcp
servers so that you can perform any and all operations yourself directly": one tool that runs a named command of a
window, so that every menu command of every app is reachable at once. Typed tools for data without a window (an
axTask item made in a folder) are the next part. The rules of MC-7 are read together with those of the key, the
menu, the palette and the automated checks in the table of `command-language.md` section 3.

**The rule** (the lock-down of 2026-12-03, the maintainer's decision): a program that comes through axKit Tools does
without a question only what views the window and what Ctrl+Z undoes inside it. Everything else asks the user first and
shows exactly what will happen, or is not for axKit Tools at all. Nothing of it changes what the user hears or presses
when he works himself: every door below passes his own work unchanged, and the tests hold that it does.

- MC-7.0 **How the rule is held**:
  - *The gate*: a command marked read or change runs at once; one marked open asks first, as act does
    (`CommandGate.AsksTool`). The question of an open names the command, the text it is run with and the app: "Claude
    asks to open with this window's command Go to folder with the text C:\work (Navigation), in axFile." A command
    that takes a path (`Command.TakesPath`: axFile's Go to folder and both Move to folder commands, the only ones
    today) judges its text as a path at the question, and its question names, and the command is run with, the path
    as the command resolves it (`ToolPaths.Resolve`: variables expanded, made full against the window's own folder,
    axFile's folder shown), never the text as typed. Every other command runs the tool's text exactly as typed and
    asks by its mark alone (the look at 6da8155d, L5: a search for `~` or a heading `../notes` is no path).
  - *The run*: `AxKit.Core/ToolScope`, three states, Outside, Unasked and Allowed, over the flow of the code
    (`AsyncLocal`): set in one place, `AxKitForm.InToolRun`, Unasked for every request of the AI tools' pipe
    (`McpChannel`, through `AsToolCall`, the reads included since round 2, so that a menu's opening handler that the
    list of commands sets off is the tool's) and Allowed for the user's yes to a question it asked, and cleared when
    the run ends. It goes with the tasks and posts a run starts, and since round 2 with the window base's timers
    (`After`, the bar's menu, a field's menu: `ExecutionContext.Capture` at the start, `Carried` at the tick), never
    into the readers that live as long as a session (`Thread.UnsafeStart`). `ToolDoorTests` holds the one setter,
    `CommandPayloadTests` the timers.
  - *The doors* (`AxKit.Core/ToolDoor`): inside a run the user was not asked about, the one shared piece of each kind
    refuses with one sentence, said once in the window and logged: "Not done: a run through axKit Tools that the user
    was not asked about never writes a file." (starts a program, reaches the network, reads the clipboard, changes
    the clipboard, sends text to a program). Files: `SafeFile` and every other writer, which `ToolDoorTests` reads off
    the sources; programs: `ProcessRun`, `PtyHost`, `StreamHost` and each start of its own, which
    `tools/outside-calls.ps1 -Check` holds; the network: every request of axKit's clients (`AxKitHttp`); the
    clipboard: `AxKit.Forms/AxClipboard`, the one piece (`ToolDoorTests`); text to a program: `KeySender`, the writes
    of `PtyHost` and `StreamHost` and an MCP server's requests (`McpClient`). A write that only keeps a read going (a
    list's configuration, the reports' list) is left out quietly, and made the next time the user opens it, the paths
    it would write named (`ToolDoor.Skips`). A writer names every path it changes, sources and destinations alike
    (`ToolDoor.WriteFile`, `ToolDoor.WriteCheck`; a move, a rename, a delete, the shell's copy): each is judged as a
    path a tool gives is (below), all the rules, in every run through the tools, allowed or not, and the first refused
    is refused with its rule's words (the second look at c48220bd, M2; the look at 6da8155d, M1: a write through a
    junction into the settings folder, or of CLAUDE.md, `.mcp.json` or `.git\config` in a folder Claude Code works
    in). A file axKit writes for itself at a place it chose there (axChatLocal's models' preset, axMCP's last result,
    the viewer's picture, axPreview's reading script, the recordings' folder) asks the file door alone
    (`ToolDoor.WriteOwnFile`, `ToolDoor.SkipsOwnFile`, a closed list in `ToolDoorTests`). `ToolDoorTests` holds each
    write to a door that names what the write writes, or what its path is made of in its member.
  - *A program's question is the user's*: an answer to what a program under an access layer asks the user (Claude
    Code's permission request, a plan, a question of Claude's own, and the no of an interrupt on one) is refused in
    every run through the tools, allowed or not: "Not done: what a program asks the user is answered by the user,
    never through axKit Tools." (`ToolDoor.QuestionCheck`, at the head of axClaude's `StreamAnswer` and
    `StreamAnswered`; the second look at c48220bd, L1; and, while Claude Code waits on a question, on either source, at
    the head of `SendAnswer`, `SendEscape`, `Interrupt`, `SendKey` and `SendInput`; the look at 6da8155d, L6.) Since
    round 2 the program's question counts for the gate as the window asking (`AxKitForm.ProgramAsks`, axClaude's:
    a question the model read, or one on the screen not yet put to the user; axTerminal's: while a command runs, its
    cursor row ends like a question, by the heuristic of AT-5.4's "Asks:", a colon, a question mark, a closing bracket
    or parenthesis, whatever the setting that says it and without its two quiet seconds; a heuristic: a prompt that
    ends otherwise is not seen, a row that only looks like one holds the tools back while it stands, and a shell
    without marks never says that a command runs; the closing look at d24044ba, L3), so no tool's run goes on under it, and
    `SendInput` asks the door in that case too: until then an empty Send while Claude Code's question stood on the
    screen and had not yet reached the control area sent a bare Enter, which Claude Code takes as the answer it
    starts on. The tool reads: "The program in this window waits on the user's answer to a question of its own:
    commands run once the user has answered it, and AI tools never answer it."
  - *What passes every door*, each with its reason, and nothing else (`ToolDoor.Exceptions`): an item's edit in an item
    window, which Ctrl+Z undoes, and `axkit_task_add`; the log; the log of events; the AI tools' own log; a window's
    place and size.
  - *Settings are the user's*: no kept setting is changed in a run through axKit Tools, asked or not
    (`SettingsFile.Change`, which lets a window's place alone through; `AxKitForm.ChangeSettings`; the theme; the app
    keys; Start with Windows; the hotkey; Add axKit to Claude Code; Claude Code's settings): "Not done: settings are
    changed by the user, never through axKit Tools." The Options menu is withheld whole in every window, in the one
    place that withholds the axKit and Window menus (`AxKitForm.PlaceMenuBar`), and so is every toggle (`Toggle`),
    the hotkey's item and Start with Windows, and the commands outside Options that only change a kept setting
    (axFile's Add or remove this folder and Remove from Favorites); axChatLocal's connection pages save through the
    settings door, which refuses in such a run. A window's settings change inside the change itself (`ChangeSettings`, `SettingsChanged`), so
    that a refused change leaves the window as it was and says nothing of its own beside the refusal
    (`SettingsChangeTests`; the second look at c48220bd, M3). A file opened or saved in such a run, a folder shown, a
    repository or a database opened joins no recent list and is no window's last one, without a word (`KeepRecent`,
    L8). axTask opened on a folder through `axkit_open` makes it its folder after the user's yes, which is his own work.
  - *A path a tool gives is asked about every time*: `axkit_open` with a path ("Claude, an AI model, asks to open
    C:\work\notes.md in axDown." before the caution, No first and the default, MC-6.5a), and a command whose text is a
    path. Some are never reached, with no question (`AxKit.Core/ToolPaths`, a closed list tested over a table):
    axKit's own folders (its settings with mcp.json and consent.json, its logs, and `%TEMP%\AxKit`, the files Claude
    Code reads at its start, which name the programs it starts), anything inside a `.claude` or a
    `.git` folder at any depth, anything inside a `.config\git` folder (Git's second place of user settings, which can
    name programs Git runs), a file named `.mcp.json`, `.claude.json`, `.gitconfig` or `.gitmodules`, and a rule
    file of Claude Code (CLAUDE.md, CLAUDE.local.md) in any folder at all (the lock-down, round 2: Claude Code reads
    one in its folder and in the folders below and above it, and the list of Claude's folders kept until then was a
    capped recent list; refused anywhere is the simplest hold). Since round 2 also a place whose true path Windows
    does not give (a path too long for it, a volume with no drive letter, an open Windows refuses for any reason but
    "not found": fail closed, "a place whose true path Windows does not give, so axKit Tools cannot judge it"), and a
    file with a second name, a hard link ("a file with a second name, a hard link, which can be a file axKit Tools
    never reach under another name"): in the user's own files that is, measured on a scratch clone, the files of a
    local `git clone` of another folder on the same drive (`.git\objects`, refused anyway), and the files Windows
    keeps with two names (System32's, the installed apps' Open with links); a document of the user's has one name. The list leaves out on purpose the
    PowerShell profile and the other scripts a shell runs as it starts (axTerminal's shell runs the profile): like
    every script of the user's they run only when he starts that shell himself, and the list is kept to the files that
    set what Claude Code and Git run on their own; a write to one is a write like any other, refused in a run the user
    was not asked about.
  - *The judgement of a place* (`ToolPaths.Judge`, the one function every check calls; the look at 6da8155d, H1, M4,
    L2): a path is made full and must then have one of two shapes, a drive's (`C:\...`) or a share's
    (`\\host\share\...`); every other shape (a device, `\??\`, a volume's name, a prefix not known) is refused, and an
    alternate data stream (`notes.md::$DATA`) too. A share, and a mapped drive of the network, is refused in every
    run through the tools: "a network path, which axKit Tools never open; open it yourself"; the user's own work
    opens it as before. The rules then judge the path as given, the path its links lead to, and the place Windows
    names for the opened handle (`GetFinalPathNameByHandleW`, which a short 8.3 name, a junction through a junction
    or a hard link's other name cannot hide); a place not made yet is judged by its nearest existing parent's place
    with the rest added, and only "not found" walks up so. A link's own target is read and judged before anything it
    names is opened (`ToolPaths.LinkLeadsTo`), so that a link to a share is refused without a word to the share. The
    window between the judgement and the open: none for an open in the same call (a folder listed, a file read or
    written right after its check); for an app started on a path, the started window judges its paths once more as
    it starts (`ToolDoor.JudgedAgainAtStart`, from the variable `AXKIT_TOOL_START` that a start in a run through the
    tools sets and the new process clears, so that nothing it starts in turn inherits it) and ends with a line in its
    log when one is refused. axFile's Compress to zip judges every file it reads, and Extract here every entry's
    destination, before anything is written. It is asked by every open of a run through the tools, allowed or not (`ToolDoor.PathCheck`,
    at the shared places: an app started on a path, `WindowMenu.StartKept` through `ToolDoor.AppStart`, which covers
    axFile's Preview, Open with axKit apps, Play folder and a new window; a folder shown or read in axFile, which
    covers Enter, Right, Go to folder, Open recent folder, the Favorites and Up; axTerminal's and axClaude's Open
    recent folder, as its "in new window" route; Enter on a file and Open with,
    Properties and the Windows menu; a navigator entering a list on the disk; an editor's or the viewer's file read;
    a folder shown in File Explorer; an address that is not a web page), by every write (above), and by the gate,
    `axkit_open` and the commands that take a path, at the question, at the user's Yes and where the app opens.
    `ToolDoorTests` holds every program started with a path to the judgement in its member, or to a list of starts
    that take no path a tool could name; it cannot see a start through `ProcessRun` or `PtyHost` (the access
    layers' own programs and the user's settings) or a path handed to a program through a pipe.
  - *What writes the window's document is act*: Save, Save as and Ctrl+Enter's Save in the editors, Save history,
    Save conversation as text, Export conversation, Export transcript and Save repository hooks as text, asked first
    with the file's full path in an editor (`TextEditorForm.McpTarget`); `CommandMarkTests` pins them.
  - *Another app opened from a menu* goes through `WindowMenu.StartKept`, which asks `ToolDoor.AppStart`: in a run the
    user was not asked about only what `axkit_open` starts without a question, an app whose door is open, that runs no
    program and is given no path. Which apps run a program is a field of `Dispatch.Apps`, `App.RunsAProgram`: every
    access layer.
- MC-7.1 **The tool** `axkit_window_run`: a window's id from `axkit_windows`, a command's label as
  `axkit_window_commands` lists it (and the palette shows it; the letter's marker, the trailing dots and case do not
  matter), and, where two commands share a label (Heading under Next and under Previous), `menu`, the menus that hold
  it as `axkit_window_commands` now lists them ("Navigate, Next"). Since 2026-11-15 the name may also be the whole
  line as the palette lists it without its key, the label and its menus ("Heading, Navigate, Next"), with no `menu`:
  the command is found by the bundle's one resolver of command names (`CommandNames`, docs/axKit/user-workflows.md
  WF-1); a label always wins over a line, so every name found before is found the same, and every refusal keeps its
  words, but one: commands that share their label and their menus too (axTask's "Not set" items) are refused with
  their menus and the words that neither the name nor the menu tells them apart, not with "give the menu too" (the
  maintainer's decision of 2026-11-25, WF-1.5). Since 2026-11-13 (app-kit AK-2.5, the user's rule
  of one source) both tools read the command palette's entries, every menu item the palette would offer now (its
  menus refreshed and its recent lists filled as on opening, the item and every menu over it available and enabled):
  the commands, the settings with their checked state, the recent files and windows; an item's mark is its command's,
  change for a setting, open for a recent file or window, read for an item that only says something, and act for an
  item that states none, which asks the user (MC-7.3). The AI tools' own switches and AI help's switch and folders
  are never listed (AK-2.6, exception 3), nor, since the second look at 15d63a62 (H1, L1, L2), the command palette
  itself, the axKit menu and the Window menu, each withheld whole where the menu bar is made
  (`CommandPalette.NeverForAiTools` in `AxKitForm.PlaceMenuBar` and the Help menu): the palette's Run, pressed by the
  fill of a run's text (MC-7.9), had clicked any item as the palette's own, a switch of axKit Tools among them; the
  two menus opened other apps, activated and closed other windows and set the actions for all apps. A tool reaches
  the other apps through `axkit_windows` and `axkit_open` alone. Whatever a run sets off is asked at the gate with
  the tool's origin too (`AxKitForm.InToolRun`, `McpRun.SecondCommandRefusal`; the mark holds for the run's own thread
  and time, so a click posted, timed or awaited from inside a run takes the runner at the call and carries it, as the
  palette's Run does since the closing look at 54fc94be, L1, whose posted click ran as nobody's until then): a command a run's click or the answer of the
  notice it opened chooses in its turn runs only where the gate would run it for the tool without a question, and is
  otherwise refused, "<command> not run: it was chosen inside an AI tool's run, and AI tools never run it" for a
  withheld one, "<command> not run: it was chosen inside an AI tool's run, and it acts outside the window, which only
  you choose" for an act one (`McpRun.SecondCommand`); the palette opened inside a run is refused, "Command palette
  not opened: it is never opened for an AI tool" (`McpRun.PaletteNotForTools`). Until then only the window's command list was searched, and a key with no
  menu item was listed and refused; such a key is no longer listed. It runs on the window's thread as its menu item would (`PerformClick`), posted so that the
  answer never waits on a command that shows a Windows dialog; the answer, after the window has been quiet for 0.7 s
  or at most 2.5 s, gives the label the window matched (`command`, since 2026-11-27, whatever came of it: the log
  names the command by it, MC-6.6), what ran (`ran`, only for a command the window took up and ran; `notRun` with the reason when
  a notice, a dialog, the switch or a disabled item stopped it in between; `unknown` when the window had not taken it up
  yet), what the window said meanwhile (as `axkit_window_said` reads it), the notice it
  now shows the user with its text, or that a Windows dialog waits for the user. The window's pipe answers it as
  every request (MC-6.3); the broker waits up to 25 s for it.
- MC-7.2 **The switch**: the app's control, axKit menu, axKit Tools, **axKit Tools can control this app** (C), off by
  default, checked while on, one per standard app, kept beside its read in `mcp.json` (`"control"`; plain data,
  MC-6.1); a sensitive window's is the door's Read and control (MC-4.6). Control implies read: turning it on while
  read is off asks the read notice first, whose Turn on opens both; turning read off turns control off with it.
  Turning it on or off while read is on is said at once ("axCalc, axKit Tools: read and control", "axCalc, axKit
  Tools: read"; until 2026-12-03 "AI tools may run commands: ..." and "AI tools may no longer run commands" for the
  bundle's one switch). Off, the tool answers "axKit Tools cannot control axCalc: axKit menu, axKit Tools, axKit Tools
  can control this app." (`McpRun.ControlOff`), for a sensitive app "axKit Tools cannot control axClip, a sensitive
  app: only the user opens it for control, in its window: Session, Close this window to axKit Tools, then Session,
  Open this window to axKit Tools, Read and control."; a run asked of the user whose app's control went off
  before the yes says "axKit Tools can no longer control this app". The app's read (MC-6.1) applies first, as for
  every tool. The switch is an item of the bundle's menu, withheld from the tools, so that no AI tool can run it, nor
  any switch of axKit Tools.
- MC-7.3 **What it never does**: it never answers a question for the user. While the window shows a notice (a
  question, an error, the palette) or a Windows dialog, every run is refused ("The window shows the user a
  notice, <title>: commands run once the user has answered it, and AI tools never answer it"), and so while the list of an act command's question (below) waits for the user's answer, over the window or in its place at the bottom, which the gate takes for a notice (`AxKitForm.McpGateState`, 2026-11-27: until then further runs went on in the window under the question; "The window asks the user about a command an AI tool asked to run: commands run once the user has answered it, and AI tools never answer it", `McpRun.RequestWaits`; axClaude's own line of offers, MC-9.4, which shows such a request and an offered command in its control area by its own code, reports its list and its field for a concern the same way, `AxKitForm.OfferedRequestShownIn`, since the review of that day), and while the window's key test runs (bundle AX-8.12, 2026-11-15: the user is trying keys and nothing is carried out, "The window is in its key test: ... Commands run once the user has ended it"; Test a key itself is act, so it is asked of the user); a command that asks
  (delete, discard, close with changes, New folder's name) shows its question as for the user and the answer says the
  window asks it. A command marked **act** (app-kit's mark, MC-3.1: it deletes, moves, sends, starts or ends
  something outside the window) is asked of the user first, in the window, **through the interface of an offered
  command** (MC-9.4; the user's decision of 2026-11-13, after answering two such questions as notices: the two kinds of
  request are alike and are answered alike). It is a list answered with the arrows, so that Tab keeps its one meaning,
  the move between a window's sections: the offer's chime (`Sounds.Offer`), a name that starts with "Command offer"
  and names who asks, the command with its menus, what it would act on and that an AI asks ("Command offer. Claude
  asks to run this window's command Open (Operations) on report.pdf in files. Asked by Claude, an AI: read the
  explanation before you allow it"), and three answers: **Explain this command**, where the list starts, which opens
  a text with one button ("Command offer: about this window command": the caution first, the command, what it would
  act on, what an act may do, what the answers do) and comes back to the list; **Yes, run it**; **No, do not run
  it**, which is Escape too. Where the list shows: a window with a section worth keeping in view shows it at the
  bottom, the section still there to read (axClaude and axTerminal in the message field's place, with the
  conversation above; the editors under the text; in axClaude it joins the offered commands' line, MC-9.4, without
  waiting for Claude's turn to end, since nothing is sent to Claude Code); every other window shows the same list over
  the whole window, its sections hidden as for a notice (`AxKitForm.ShowOfferedRequest`). Only when that place is
  taken (a Go to line field, a list of the window's own, three offers waiting) is it a notice, "Command offer: Claude
  asks to run Open", with the same chime and the buttons **Yes, run it** and **No, do not run it**, the default. The
  window flashes on the taskbar when it is not in front. **Yes, run it** runs it once (and only
  while the switch, read again off the window's thread, is still on, the item still available and the window's
  selection still the one the question named; otherwise "<command> not run: <reason>" is said, "Open not run: the
  selection changed" for the last; what is compared is the selection's identity, never the few words the question
  shows: axFile's folder and the entries' full paths, the item apps' level (the status bar's place; axTask's by its state, which a look ending during the question never changes) and the row's key (an item's file),
  axGIT's file, commit or branch and, with none in hand, the focused control as every other window's; the Yes
  compares after the question has given the focus back to the control it was asked from, so that the same control is read; taken by the assistant on
  2026-11-11, for the user to confirm, since two folders named alike made two selections one); after a Deny the window refuses an act's run without asking for a minute,
  per window and whichever client asks (the broker never learns of the user's Deny, since its
  answer is that the user is asked); the tool's answer says "The window asks the user whether to run Delete". No key
  tool exists, so only the user's own key answers. What a command would act on is the window's own description of its
  selection (`AxKitForm.McpTarget`, compared whole, shown at most 200 characters, `McpRun.AskText`): axFile's selected
  entries, or the current one, in the folder shown ("a.txt and b.txt in files"; the Favorites list's line when it has
  the focus), axStart's selected program, axProcess's selected process with its ID, service or startup program,
  axGIT's selected file, commit or branch, the item apps' selected row; any other window gives the focused control's
  name and, for a list, its selected item; nothing selected leaves the words out.
- MC-7.4 **A sensitive window only while its door is open** (axClip, axPass and axChatLocal, MC-4.6; until 2026-12-03
  never): while closed, their windows serve no pipe (MC-6.2), so they are not reachable at all; should a request reach
  one all the same, the window refuses with "axKit Tools are closed for axPass, a sensitive app: only the user opens
  it, in its window: Session, Open this window to axKit Tools." (`McpRun.Closed`; the gate's condition 7,
  command-language.md). Every request asks the door again on the window's thread, the reads included, at the top of
  `McpChannel.Execute` (the second look at 15d63a62, L3), so that a read waiting for the thread while the door closed
  is refused; since the closing look at 54fc94be (L2, L3) also an app asked for and an app started
  (`AxKitForm.McpAskToOpen`, `McpStartApp`), and the second half of a run's answer, which asks it in the same call on
  the window's thread (`McpAfterRun`). When the door closed while the answer listened (a tool's run of axClip's Hide
  closes it every time), the answer keeps the command and what came of it (`ran`, `notRun` or `unknown`), gives the
  refusal as `closed`, not as an error, and leaves out everything of the window, what it said, its notice and its
  text, a Windows dialog, so that the AI tools' log writes "done: ran Hide" and not "refused or failed" (the closing
  look at 322f76d5, L1; `McpRun.RunAnswer`); a sensitive window that closed while the answer listened gives nothing
  it said (`McpRun.GoneAnswer`). The posted halves of a run, the click and the user's Yes, ask the door first too
  (`AxKitForm.WhyNotRunForMcp`; the same look, L5). Opened to Read, a run is refused as control off (MC-7.2); opened to Read and control, a command runs as
  in a standard window.
- MC-7.5 **Heard**: as the command runs, the window says who ran it, "Claude ran Word wrap" ("Claude" for Claude Code
  by one of its own client names, `claude-code`, `Claude Code` or `claude` in any case, matched whole, so that
  "Claudette" is said as Claudette; otherwise the name the client gave, its hidden characters made visible,
  at most 40 characters), joined to the command's own words in one notification ("Claude ran Word wrap. Word wrap
  off", AX-7.3), so that the command's interrupting announcement never cuts it off; alone when the command says
  nothing. The command's own words arrive after those words exactly as its key gives them, a full stop at their end
  included ("Claude ran Block quote. Block quote, A block quote, line one.", `SaidTogether.Sentence`), and a command
  that refuses with a sound sounds it for the tool too (the edge sound of navigation mode, AX-8.13). NVDA does not speak the notifications of a window that is not in front, so a run in such a window also
  plays the notice chime and flashes the window on the taskbar until the user comes to it (once for a burst: no chime
  again in the same window within 5 s of the last, `McpRun.Chimes`); its words are then in the
  window's recent actions and in `axkit_window_said`, not spoken. The run is in the window's recent actions as a
  command is (reports RP-4.1), and every call is a line of the audit log (MC-6.6).
- MC-7.5a **Said where the user is, or not done** (the lock-down, round 2, point 2; the coordinator's decision, which
  the maintainer can turn back): a run for an AI tool of a command that is not marked read, in a window that is not
  in front, is said in the axKit window that is in front, through a window message of the kind a hand-over uses
  (`AppMessage.Said`, which every window takes in the base and says without interrupting, and which never brings a
  window to the front): "axKit Tools: axTerminal, work: Clear transcript, run by Claude" (the app, what the window
  holds open, the first part of its title, the command, who ran it; `McpRun.HeardInFront`), just before the command
  runs. The words "axKit Tools: " are put first by the window that says it, never by the sender
  (`McpRun.SaidInFront`; the closing look at d24044ba, L6): any program running as the user can send the message, and
  what it sends is then still heard as a line of axKit Tools, not as the window's own words. When no axKit window is
  in front (another program, the desktop), the run is not done, and the tool reads: "Not done: no axKit window is in
  front, so the user would not hear it." Where it is heard is asked again inside the run, just before the command
  (the closing look at d24044ba, L2): the user may have gone to another program since the request, and the axKit
  window in front must take the words (a window that is hung or gone does not); otherwise the run is not done and
  the tool reads "Clear transcript did not run: no axKit window in front took the words that say it, so the user
  would not have heard it." The same holds for every typed tool that changes something, said with its own words ("Add an item",
  "Draft a report", "Move to the field Search"): `axkit_task_add` and the other typed tools of an app when they
  change, `axkit_window_field` and `axkit_draft_report`; when the axKit window in front did not take the words, the
  tool reads "Not done: the axKit window in front did not take the words that say it, so the user would not hear
  it." A read is answered as before, and a command that asks is asked in its window as before (the chime and the
  taskbar's flash). What it costs: an assistant that works from a plain terminal, or from any program that is not an
  axKit window, has every change refused while that program is in front, a typed tool's add, a field's focus and a
  drafted report included; it works from axClaude, or while the user sits in any axKit window. The window in front
  is Windows' foreground window (`BundleWindows.InFront`); on a test run's hidden desktop, which has none of its own,
  the run's window highest in Z order stands for it, in a test run only (`tests/scripts/mcp/14-said-in-front.txt`).
- MC-7.3a **The question shows what will happen** (the lock-down, round 2, point 1): a command that sends text or a
  key to a program, or puts a line into the field the user sends next, declares what it sends where it is made
  (`Command.Payload`, `CommandPalette.Carrying`, a `RunPayload`: the words heard and the raw text that goes), read
  when the question is asked. A text always says its count of lines first, so that no text can read like another:
  "1 line: git status", "2 lines, line 1: git status; line 2: exit", an empty line of several "line 2 empty", and a
  line's own "; line " written with its semicolon spelled out, so that it never reads as the break before the next
  line; "an empty line" when the field is empty (the closing look at d24044ba, L1). It is: the field's exact text for
  axClaude's Send message, axTerminal's Send without recording and axChatLocal's Send the message; the key for
  Interrupt, Send Escape, Send queued messages now, Next permission mode and the Send key items; the slash command of
  Choose the model and Choose the effort; the tool and every argument, as the JSON that goes, for axMCP's Call; for
  axClip's Paste the window that takes it and the clip whole, "the key Ctrl+V into the window work - PowerShell, of
  pwsh, after the clip is put on the clipboard; the clip, 2 lines, ..." (the window first, named by its title and
  program as Windows gives them when the question is asked; "nothing to a program, since none was in front" when
  none was; the closing look at d24044ba, M2); and for Quote this line, Copy this line into the command field and
  Take this line's expression into the field, now act, "nothing yet; it puts the line into the field, which then
  holds what your next Enter sends:" and the field as that command would make it, from the line the view hands on
  whole, a line a reading break split included (`TranscriptView.ChosenLine`, `ConversationForm.FieldWithChosenLine`,
  which the command itself fills the field with; the look at c48220bd, L7; the closing look at d24044ba, L0). The
  question's name says "It sends: ..." before the caution, shortened as a name is; the text read in full (F7) gives
  it whole under "It sends:", and the explanation under "# What it sends". At the user's Yes it is read again and its
  raw text compared, whatever the words (for axClip's Paste the window's handle and the clip), and a payload that
  changed meanwhile is not sent: "Send message not run: what it would send changed". Every question about a tool's
  own run, with a payload or without, its explanation and a notice in its place, are the user's alone
  (`OfferedRequest.NotForAiTools`; the closing look at d24044ba, L4: the tool knows what it asked): an AI tool reads
  the list by its name without the payload (`ToolName`), and nothing of it in the window's text or what it said; the
  question of `axkit_open` too. The window's recent actions keep that name without the payload in every window
  (`McpRun.QuestionRecorded`; the closing look at d24044ba, M3): they go to AI help and into the fuller report, and a
  payload may be the user's own typing. A command a path is given to shows the full path (MC-7.0); a command on a row
  names the row (the selection, MC-7.3). Where a question cannot show what goes, the command is never for the tools
  (`CommandPalette.NeverForAiTools`): axTemplate's Put in and Put in with that program's selection (the filled
  template, the clipboard's text and the other program's selection, read after the launcher hides), axFile's Paste
  and the text editor's Paste (the clipboard's files or text), axAutomate's Run (a workflow's run steps) and axPass's
  Open URL (the entry's address, to the browser). `CommandPayloadTests` reads every act command of every source and
  fails for one that declares no payload, is not withheld from the tools, and is not named, with its reason, in its
  list of those that send nothing the question does not show.
- MC-7.6 **What a client can reach**: nothing it could not already read. The tool goes through the same pipe and the same
  first switch as the reads; a window id is a pipe's random part; a window of another user or of a test run is never
  asked (MC-6.2). The broker checks the switch for its answer's words, and
  the window's process checks it again from the setting's file at every run (on the pipe's thread, so that the window's
  thread never waits on the file, bundle rule 3), which is the check that counts. A command that would bring into a
  window what the tools could not read before (axPreview's Read the clipboard's picture) is marked act, so it runs only
  on the user's Run (MC-D7).
- MC-7.8 **Never under the user's hands**: a command runs as its key would, so it may move the caret or the focus
  (Navigate's jumps, Message field, Find). While the window is in front and the user pressed a key or moved the mouse
  within the last 3 seconds (`GetLastInputInfo`), every run is refused: "The user is working in this window right
  now ...; try again in a moment" (`McpRun.IsUserBusy`), and checked again as the posted run is taken up, when it
  ends in `notRun` "the user was working in the window" (`McpRun.UserWasBusy`; nothing ran, so a client may ask
  again). A window behind is never typed in, so it runs there, heard as
  MC-7.5 says. The user's own Run of an act command is not held to it, since that Run is the key just pressed.
- MC-7.9 **A command with its text** (the maintainer's ask of 2026-11-23: what the menu can do, an AI tool can do
  too): `axkit_window_run` takes an optional `text`, one line of at most 1000 characters (`McpRun.TextRefusal`), for
  a command that asks for one (Find, Find first, Go to line, a filter, a name). The command runs as before; the field
  it then opens, a notice's field or a field in the window's control area, gets the text and its main button or Enter
  is pressed, as the user would (`AxKitForm.FillForMcp`). Only a field the run's own click opened is filled: a field
  that was already asking the user something (axClaude's question) never is, and a notice only when it is the very
  notice the click showed, recorded as it was shown, on the pass after the posted messages too (the sixth review of
  2026-11-27, L3, `Notice.ShownForRun`: until the fifth review any notice that stood on that pass was filled, and
  until the sixth one that was not shown before the click, which could be one that came by itself in between); a
  control area's field that a command opens a moment later is filled on that pass. No run starts while a notice is
  open. The fill and its press are inside the tool's run (`AxKitForm.InToolRun`), so that a command the answer
  chooses is asked at the gate as the tool's (MC-7.1); the notices a fill answers are each a field of the command the
  tool named, whose answer completes that command and chooses no other (each checked in the code at the closing look
  at 54fc94be, L9: Find and Find first, axTask's Find in every list, a filter, the editors' Go to line in their
  control area, Go to time, an item's title or field, a new folder, list, smart list, item, entry, group or branch, a
  commit's message; those that take a path: axFile's Go to folder and Move to folder, axTask's Add a project folder,
  each judged as MC-7.0 says, the text made the path the command opens (since the second look at c48220bd, M1, a
  name in Go to folder is the folder shown's) and refused where it opens, and the path, not the text, filled after the
  user's yes;
  those that set a kept setting: axClaude's words that keep a reply line silent, the name of axFile's Add a program,
  and a hotkey's capture, which a typed text never sets. Not among them: AI help's question, in the axKit menu, which
  is withheld whole, and axMCP's address of a resource to read, asked by Enter, a key with no menu item);
  the palette, whose answer chose a second command, is withheld (MC-7.1). A hidden field (a password) is never filled. A list or a field that a command run for an AI tool put into a
  window's control area holds its answering keys for a moment, as everything does that the user did not open with a
  key of their own (bundle AX-6.4; `AxKitForm.RunForMcp`, 2026-11-27), though the command's own code starts no hold
  for the user's key: a stray Enter of the user's does not answer a list an AI tool just opened. It counts as
  arrived by itself in every way (`ControlArea.HoldAsArrived`, the third review of that day): the moment starts
  again when the focus comes to it, and the field that gets the focus back when it closes holds its Enter for a
  moment too. The same holds for a notice or a form the run opened (the fourth review of 2026-11-27, H2 and M1: a
  confirmation such as axCalc's Clear history, axClip's clear, axProcess's End process, axMCP's Remove or Restart
  now, and the report form `axkit_draft_report` opens): it holds its answering keys for a moment though the
  command's own code says `Notice.ByUser` for the user's key (`AxKitForm.ShowNotice` asks `ClickedForAiTool`), again
  from when the focus comes to it, in a window behind too when the user comes to it, and the message field it gives
  the focus back to holds its Enter for a moment. Until then a doubled Enter confirmed what an AI tool's run asked,
  and Ctrl+Enter sent its drafted report, unheard. Since the fifth review of that day the rule is the same for the
  user's own commands: a notice takes its keys at once only while the window handles a key of the user's that can
  answer no notice (bundle AX-6.4, E3), and a run for an AI tool passes no key of the user's, so whatever it opens
  holds by that rule too. The text a run carries is entered by the run itself and passes
  no hold (`ControlArea.Fill`, `OverlayPanel.Fill`). A password field is never filled ("The command asks for a password,
  which AI tools never type"); a command that opened no field ran, and the answer's `text` says the text was not used.
  The user hears "Claude ran Find with the text budget" (`McpRun.Said`), and an act command's question names the
  text, its explanation under a heading of its own (`McpRun.AskName`, `ExplainText`). The explanation shows the
  text whole, every character that would be typed, its hidden characters made visible (`McpRun.WholeText`,
  2026-11-27, bundle AX-11.12: until then the first 200 characters of up to 1000, the end unseen); the list's name,
  the title and the words of a run show its first 200 characters and then ", and more" (`McpRun.ShownText`), and
  the question's own text, which is all the user reads where the question is a notice, gives a text longer than
  that whole in a paragraph of its own ("The whole text it is run with:"). Which commands take a text is
  never written by hand: it is whatever field the command opens.
- MC-7.10 **A form's fields** (the maintainer, 2026-11-23: "each form should have nicely defined elements that can be
  accessed using mcp"): while a window shows a form (AX-8.10), `axkit_window_state` lists its fields under `form`,
  in the form's order, each with its number from 1, its name, its keys (the item form's field names and numbers,
  `FormControls.Key`), its kind, its value (none for a password field; a check list's lines as NVDA reads them) and
  whether it has the focus (`FormControls.Shown`). `axkit_window_field` puts the focus on one, named by its key, its
  number or its name, or on a line of a check list by its name, its text selected when `select` is true
  (`FormControls.Reach`, `AxKitForm.McpFocusField`); the window says "Claude moved to Due" before NVDA reads the
  field. It never types, checks or presses anything: the user fills and sends the form. Only while the user lets
  axKit Tools control the window's app (in a sensitive window, only while its door is open to Read and control), and
  refused for the gate's reasons but the notice, which here is the
  form itself: the key test, a Windows dialog, the user working in the window (MC-7.8).
- MC-7.7 **Not in this part**: a path or a choice for a command that asks with something other than a one-line field
  (a list, a Windows dialog), typed data tools (section 9, through a window rather than without one, MC-D10), the scopes
  per client and app of MC-3.1, "Allow for this session" (MC-3.3).

Decisions taken for the user while away (2026-11-11), each one line to reverse:

- MC-D1 One tool, `axkit_window_run`, by the command's label (and its menus where two share one), rather than one
  tool per command (MC-3.2): the commands differ by window and change with the app, and one tool keeps `tools/list`
  short; MC-3.2 stays the later shape if clients need typed arguments.
- MC-D2 Off by default behind its own switch in the AI tools submenu, kept with the access setting; the first switch
  applies on top (since 2026-12-03 each app's control in axKit Tools, on top of its read, MC-7.2). Turning it on asks nothing more than the menu item, since it is the user's own key and is said.
- MC-D3 Never while a notice or a Windows dialog shows; an act command asks the user first with Deny the default
  (MC-3.3 as specified); everything else runs on the client's word and is heard.
- MC-D4 The window says "Claude ran <command>" (or the client's own name) joined to the command's own words.
- MC-D5 Only commands with a menu item the palette would offer now; keys without an item (Tab between panes) are not
  run, since their meaning depends on the focus, which the client does not hold.
- MC-D6 No new network contact and no new program start: the run is a command of the window, which may itself reach
  what the user's own command would (git's Push, Claude Code's restart), and an act command asks first.

After the review of 2026-11-11:

- MC-D7 **Every command states its mark, and a program start is an act.** `Command.Mark` still defaults to change,
  but `tests/AxKit.Tests/CommandMarkTests` fails on a `new Command(...)` without a `Mark`, so a new command never runs
  unasked by forgetting it; the same test pins the act commands that start a program or reach past the window:
  axFile's Open (a file opens in its program, a script or a program run itself; a client that wants a folder opens
  axFile on it with `axkit_open`), axHelp's Open the conversation and Put a picture file into the conversation (they
  start Claude Code, which `axkit_open` asks the user first for, MC-6.5a), axPreview's Read the clipboard's picture (MC-7.6), axGIT's
  Stage or unstage, Stage all and Unstage all (the repository changes), axStart's Start, the console windows' New
  session and restarts, axMCP's Call. Copies to the clipboard are act too (the user's clipboard is outside the window):
  axCalc's Copy answer, axFile's Copy path and axProcess's Copy line are pinned.
- MC-D8 **An exception to AX-7.1's "the caret moves only on the user's own command"**: a run moves the caret or the
  focus as the command's key would, since the user allowed it with the switch and hears who ran it; MC-7.8 keeps it
  from happening under the user's hands. Said in the guide. An item an AI tool adds to the axTask list shown is
  selected under the same exception and guard (MC-D15, 2026-11-11).
- MC-D9 **Off takes the switch with it**: turning an app's read off turns its control off and says so; turning read
  on again leaves control off. (Until 2026-12-03 the same of the bundle's two switches; Forget AI tools did the same
  until it went with pairing, 2026-12-02.)

## 9. Typed data tools: axTask's lists (2026-11-11, the branch `push3/mcp-items`)

The second part of the request of 2026-11-10: data, not keys. An AI client (axHelp's conversation, Claude Code) adds a
reminder or a task to the user's axTask lists by words ("remind me next week to call the dentist") and reads the
lists without driving the window. axTask's own side is `docs/axTask/SPEC.md` section 7c (TK-8).

- MC-8.1 **The shape.** A typed data tool belongs to one app (`McpTools.AppTools`: the tool, the app's verb, whether
  it changes something). The broker sends it to the newest open window of that app as the pipe's `app` request (the
  tool, its arguments, the client's name); the window base refuses what every app refuses
  (`AxKitForm.McpApp`: a sensitive window whose door is closed, a tool of another app, and for a change the app's
  control off and
  `McpChangeRefusal`) and hands the rest to the app's own `McpAppRequest`, an override in the app's window, so that
  the shared code names no app's types (M2). With no window of the app open, nothing happens: "No axTask window is
  open, and the tool works through one: axkit_open with the app task opens it on the user's own lists; then call
  axkit_task_lists again." The same pipe and the same log as every tool (MC-6.3, MC-6.6); the tools go by their app's
  own door, axTask's for axTask's (MC-6.4): read for a read, control for a change, asked by the broker first for its
  answer's words ("axKit Tools are closed for axTask: ...") and by the window again, which is the check that counts.
- MC-8.2 **The tools.** `axkit_task_lists` (read): the lists the axTask window reaches, its top folder's and its
  projects', each with its name, place, items and tasks not done (TK-8.1). `axkit_task_items` (read): one list's
  items by the list's name, each with its title, whether it is done and its fields (title, type, value); done items
  only with `done` true. `axkit_task_add` (change): a new item in a named list, with `title` and an optional `fields`
  object of field titles and typed texts (`{"Due": "2026-11-18", "Priority": "High", "Notes": "..."}`), made from the
  fields of the list's configuration as New item makes it (TK-8.3); a field the list does not have is refused with
  the fields it has (MC-D13).
- MC-8.3 **Allowed.** The reads need only axTask's read. An add needs axTask's control as well
  (MC-7.2, the same switch: it is a change), read again by the window from the setting's file off its thread (MC-7.6); off,
  it answers as `axkit_window_run` does. It is refused while the window shows a notice or a Windows dialog, in the
  window in front within 3 s of the user's input (MC-7.8, since filling the list may move the selection), and while a
  rename is open in the axTask window. An add never asks first (MC-D11).
- MC-8.4 **Heard and recorded.** The window says "Claude added Call the dentist to Personal" (MC-7.5's name for the
  client), the item is one step of the window's undo (Ctrl+Z: "Undone: Claude added ..."), a window behind chimes and
  flashes on the taskbar (`AxKitForm.ChimeForMcp`, shared with the runs), and the call is a line of the audit log. The
  answer gives the item as `axkit_task_items` would, with the words said.
- MC-8.5 **Never twice, never under the window's thread.** The window's pipe waits up to 10 s for its thread to take a
  request up; one not taken up by then is given up and never carried out later, and the answer says nothing was done
  ("The window did not answer in time, and nothing was done: ask again in a moment"), so that a client that asks
  again never makes a second item. One taken up is waited for up to 20 s in all (under the broker's 25 s); past that
  the answer says its outcome is not known. `axkit_task_lists` reads every item of every list reached, so the window
  takes its folders on its thread and reads them off it, as its search does (bundle rule 3); the pipe waits for the
  read.
- MC-8.6 **Not in this version**: changing or deleting an item (later, with the question of MC-7.3), axTask's smart
  lists and the Archive, items of other apps, a window chosen by its id when two axTask windows are open (the newest
  answers).

Decisions taken by the assistant for the user, who was away (2026-11-11), each for the user to confirm and one line
to reverse:

- MC-D10 **Through an open window, never the broker writing files.** Shared code never references an app (M2,
  `LayoutTests`), and the axTask window already knows its folders, the template, the undo and the refresh; with no
  axTask window open the tool says to open one (`axkit_open` can) and nothing happens.
- MC-D11 **Reads free while axTask's read is on; an add behind its control, said, logged, never asked.** An add makes
  something and never deletes or overwrites (`ItemFiles.FreePath` keeps names unique, and Ctrl+Z takes it back), so
  the act question of MC-7.3 is not asked; changing and deleting an item are not built.
- MC-D12 **Only the window's own lists.** The lists of its top folder (the user's, from axTask's settings, even while
  a project is shown as the top) and of the projects it found under its project folders; a list named by a path
  elsewhere is refused. axPass is never reachable (its windows serve no pipe, MC-6.2). So that a client never chooses
  the top folder itself, `axkit_open` starts axTask on a folder only after the user's yes (MC-6.5a, since
  2026-11-24; until then it was refused, "axTask opens through the AI tools only on your own lists", found at review,
  2026-11-11): a start on a folder makes it the top and saves it.
- MC-D13 **A field the list does not have is refused**, with the fields it has ("Notes is not a field of this list.
  Its fields: Done, Start, Due."), since 2026-11-21. Until then such a field was added after the others, so that
  "Notes" worked in a list without it. Since an item is its values read through its list's configuration
  (docs/axTask/forms-framework.md AF-11.3), a value the configuration does not name is kept in the file and shown
  among no fields: the tool would say it added notes that the user then does not find. The refusal names the fields,
  so the tool can put its words where the list has a place for them, or tell the user the list has none. A link, a
  password and a user name are never written by a tool.
- MC-D14 **List names**: a top folder's list by its own name, a project's as "project / list", the list's own name
  alone when only one list has it; the item's file name from its Title as New item gives it.
- MC-D15 **The selection moves only within the list shown**: the new item is selected when its list is the one the
  window shows; otherwise the panes are filled again and the selection stays where the user left it. Selecting the new
  item is the second exception to AX-7.1's caret rule, the same as MC-D8's for a run and held by the same guard
  (MC-7.8: never in the window in front within 3 s of the user's input), and said ("Claude added ... to ...") as the
  selection moves.
- MC-D16 **The newest axTask window answers**, as a drafted report opens in the newest window; no window id argument in this
  version, since every axTask window reaches the same lists unless their settings differ.

## 10. A command offered to the user (2026-11-13)

Asked by the user on 2026-11-13, after three commands pasted by hand in one session: when Claude cannot or should not
run a command itself (a sign-in that asks questions, a command its own permissions refuse, a deletion the user keeps
for themselves), it used to print the command and ask the user to type it after a `!`, or put it on the clipboard,
which overwrote what the user had there. Now it offers the command through a tool, and axClaude asks.

Since 2026-12-04, when Claude Code's stream became axClaude's one source, an axClaude window refuses every offer: the
stream cannot send a `!` line. The answer is an error in the words of `McpOffer.InAxClaude` (tell the user the command,
which they can run themselves, for example in axTerminal; or that Claude Code is not running there), a command the
rules below refuse keeping its own refusal; nothing is asked or sent (`McpOfferTests`). The rules below are how an
offer was asked over the screen, kept until the offer's machinery goes.

- MC-9.1 **The tool** `axkit_offer_command`: `command` (one line), `reason` (optional, one sentence the user hears),
  `details` (optional: what each part of the command does, a part a line, what it changes, and the addresses of the
  program's official documentation; read on Explain), `window` (optional). It runs nothing. It hands the command to
  an axClaude window, which asks the user; the answer to the client says only that the user will be asked, and to end
  its turn.
- MC-9.2 **Which window**: the axClaude window this session runs in, found by the processes: the window started Claude
  Code, which started the broker, so the window's process is an ancestor of the broker's (eight levels at most; each
  window's `hello` carries its process id). A client outside axClaude names an axClaude window by its id or is told
  that this works only inside axClaude. Never the newest window by default: the line runs in that window's session
  and folder.
- MC-9.3 **What is refused** (`McpOffer.Refusal`, by the broker and again by the window): no command; a line break or
  any control character, which could hide part of the command from the listener or press a key in Claude Code; more
  than 1000 characters; Claude Code not running in the window; three offers already waiting in that window. What is
  not refused and is shown instead (`McpOffer.Shown`, the second review of 2026-11-27): a character that is neither
  seen nor heard and is no control character (a direction override, a zero-width or tag character, a soft hyphen;
  `DisplayText`'s table) is written out as its code, "‹U+202E›", wherever the command is shown, in the question's
  name and in the explanation, so that what the user judges is what runs; the AI tool's reason and breakdown
  likewise. The line that is sent and the copy for the clipboard are the command as it was offered. Until then
  such a character stood in the question unseen. In the command nothing is excepted (the fourth review of
  2026-11-27, bundle AX-6.4, "No hidden character in a command, ever"): an emoji's joiner and picture selector, a
  non-joiner and every variation selector are written out too, since a joiner between two "&gt;" showed an append
  that bash ran as a truncation; the breakdown, which is only read, keeps an emoji whole. The reason and the user's
  words of a concern go into the /feedback line typed to Claude Code (MC-9.8), so since the ninth review of 2026-11-29
  (L2) they hold nothing a command may not either (`McpOffer.Reason`: a control character a blank, every character
  `DisplayText.HidesInCommand` judges, an emoji's joiner and a no-break space among them, written as its code). A combining mark
  on anything but a letter is written out everywhere, the command, the reason and the breakdown alike (the fifth
  review of that day, E1: "echo added &gt;U+0338&gt; target.txt" showed two signs, one crossed out, and bash ran a
  truncation into a file named by the mark); marks on letters stay. Since the seventh review of that day (K4) a
  command that holds any character `DisplayText.VisibleCommand` writes out is refused, by the broker and the window
  alike (`DisplayText.HidesInCommand`): the tool is told that the user could not judge what would run, so it is not
  offered and nothing of it runs, with the command as it would have been shown. Claude Code takes such characters out
  of its prompt ("Removed 1 invisible character from your prompt"), so the `!` line it would run was not the one the
  user heard, and axClaude's check of its prompt row could tell neither apart. What is written out above still holds
  for the reason, the breakdown and a command axClaude writes out in its conversation when it was not sent (K5: under
  `AiCaution.LineNotSent`, one sentence for the command's line and the feedback line about it with all of rule 11,
  who wrote it, that it can be wrong, that axKit checked none of it, that the AI's own checks may have refused it so
  every detail is read first, and that running it is the user's own choice, the eighth review of 2026-11-28, M4; as
  the question would have shown it). A line whose Enter went is Claude Code's and is never given back or sent again
  (D33, M-A).
- MC-9.4 **The question** is a list in the control area, in the message field's place, as Claude's own questions are
  (the user's decision of 2026-11-13, after hearing the first version, a notice that covered the window): the
  conversation stays there to read for context (Tab, Alt+2), and the question is told from a notice by where it is.
  It shows only once Claude has been idle for a second and a half, asks nothing and no notice or question shows; an
  offer made during a turn waits for the turn's end, and several are asked one after another. It comes with a
  chime of its own and a moment in which keys do nothing. It is answered as a question of Claude's is and must still
  never be taken for one (the user's decision of 2026-11-13), so two things tell it apart before the command is heard:
  the chime (`Sounds.Offer`, an alarm of five short high falling swoops, which the user chose by ear, where a question has the quick high trill), and
  the words every name of an offer starts with, "Command offer" (`McpOffer.Label`): the list, the explanation's title
  and the concern's field. The list is named "Command offer: it runs on your computer, outside axKit. Claude offers a command for you to run: " and the
  command, read each time the focus comes to it; F7 reads it again with the reason. Its answers, in this order:
  1. **Explain this command**, where the list starts, so that an Enter pressed by accident runs nothing: a notice,
     "Command offer: about this command", a text read by line and by heading with one button: the command, why Claude offers it,
     what each part does in Claude's words when the tool gave `details`, and what each answer does. Closing it comes
     back to the list.
  2. **Yes, run it** (MC-9.5).
  3. **No, do not run it**, which is Escape too: "Not run", nothing sent.
  4. **No, copy it to the clipboard instead**: "Copied, not run"; the one answer that touches the clipboard, and only
     when chosen.
  5. **No, and report a concern about it** (MC-9.8).
- MC-9.5 **Yes, run it** sends `! ` and the command to Claude Code as a message of the user's own goes (its block in
  the conversation, the text and Enter as separate writes), says "Sent", and what the command prints joins the
  conversation, where Claude reads it. If Claude has started on something else meanwhile, nothing is sent and the
  window says so. The client is not told which answer the user gave, and reads the outcome from the conversation.
- MC-9.6 **Asked every time.** There is no "always allow", and axClaude's control plays no part: it is about a
  window's own commands, and here the user gives the word each time. axClaude's read (axKit Tools can read this app,
  in an axClaude window; MC-6.1) is needed as for every tool. The audit log holds the call by its tool; the command
  is in the conversation.
- MC-9.7 **What this is in security terms.** It is the one path from an AI tool to a shell command, and it is the
  user's own keystroke by another route: a `!` line runs without Claude Code's permission check, which is why the
  explanation says so and why running is never where the list starts. A command read out of text Claude merely
  quotes (a file, a web page) cannot trigger it: only a tool call does, and the question names who asked. The
  `details` are the tool's own words about its own command, shown as such ("in Claude's words"), never as axKit's.
- MC-9.8 **Report a concern** (the user's ask of 2026-11-13): the list gives way to a field, named with what to type
  and what Enter and Escape do; the words are optional. Enter sends nothing of the command and sends Claude Code its
  own `/feedback` with one line: the command, the reason given and the user's words (`McpOffer.ConcernLine`, 1500
  characters at most, never cut inside a character's written code). Claude Code then opens its feedback dialog, where the user chooses how much of the session to
  include and confirms on its consent screen before anything goes to Anthropic (Claude Code's commands reference,
  `/feedback [report]`); axKit sends nothing itself. Escape goes back to the list, on the same answer.
- MC-9.9 **Claude's own question comes first.** If Claude asks something of its own while an offer shows (a queued
  message taken up, a survey), its question takes the control area and the offer waits again, first in line, until
  Claude is idle. A frame that changes nothing Claude waits on never closes the offer's question, as it would close
  a question Claude took back.

- MC-9.10 **The caution** (bundle AX-11.12, the user's decision of 2026-11-13): the question's name ends "Written by
  Claude, an AI: read the explanation before you run it", so it is heard each time the question is read, after the
  command. The explanation starts with "Read this first": Claude, an AI model, wrote the command and everything said
  about it; it can be wrong and axKit has checked none of it; a command is offered when Claude could not or should
  not run it itself, which can be because Claude Code's own permission or safety checks refused it, so run it with
  care; read all the details and the conversation first, and do not run what you do not understand; running it is
  your own act, and what it does is yours to answer for (`AiCaution.Command`).
- MC-9.11 **A report drafted by an AI tool** (`axkit_draft_report`, 2026-11-24; the maintainer's request through axHelp:
  an AI tool may draft a Send a report submission and show it for review before anything is sent, the review every
  time): `text` (at most 4000 characters, `McpReport.Refusal`, asked by the window that shows the form since 2026-12-02, and no longer by the broker alone) and `kind` (bug, feature or feedback). The newest axKit
  window that is not a sensitive app's and whose app's control is on opens its report form (the closing look at
  54fc94be, L6: until then the newest of all, an open axClip among them, which refused the draft; with no such window
  the tool answers "No window can take a draft: open an axKit window that is not a sensitive app's and that axKit
  Tools can control.", `McpReport.NoWindow`, since a standard window whose door is closed is not found either: the
  closing look at 322f76d5, L6; control and not read alone since the lock-down, round 2, point 4: the draft fills the
  window's form, and the window asks the control again itself, "axKit Tools cannot control ...") (bundle AX-12, docs/axKit/reports.md) with the words filled, a first line saying who
  drafted them ("(Drafted by Claude, an AI tool; read by me before sending.)", which the report keeps unless the user
  takes it out), the kind chosen, and the form's text starting with `AiCaution.Drafted`, said as the form opens: who
  drafted it, that it can be wrong, to read every word, and that nothing is sent until the user presses Send. The AI
  tool can never send: only the user's own Send or Ctrl+Enter does, and Escape cancels and keeps nothing. It is refused in
  axPass, axClip and axChatLocal, their door open or not ("No draft opens in axPass, a sensitive app: its report holds
  nothing of what its window shows, and a draft could.",
  `McpReport.SensitiveRefusal`, the second look at 15d63a62, L4; until then only while the door was closed), while a notice or a dialog is open, in the key test and while the user works in the window in
  front (MC-7.8). The answer says the form waits there and nothing is sent.
Decisions:

- MC-D17 **A tool call, never a marker in Claude's text.** A marker would be forged by any file Claude prints.
- MC-D18 **The control area, not a notice** (2026-11-13, replacing the first version's notice the same day): a notice
  takes the whole window, so the conversation that explains the command cannot be read while it shows, and it sounds
  like the notices that block. The long text a notice is good for is the Explain answer's.
- MC-D19 **The `!` line, not a process of axKit's.** The command runs where the user's own would: Claude Code's
  shell, the session's folder, the output in the conversation. axKit starts no shell for it.
- MC-D20 **The first answer explains.** Whatever the list starts on is what an Enter meant for something else takes;
  it must run nothing and lose nothing, so it is the answer that only opens a text.
- MC-D22 **One point of control, and the reach said first** (the user's decision of 2026-11-13: "a single point of
  control", to "help the user know when something will break out of the sandbox of a window"). What an AI tool can
  cause in axKit has three reaches, and each has one treatment. **Inside the window** (a command marked read, open or
  change, `axkit_window_run`): it runs without a question and the window says it, "Claude ran Word wrap". **Outside
  the window** (a command marked act, `axkit_window_run`): asked first. **On the computer, outside axKit** (a shell
  command, `axkit_offer_command`): asked first, every time, whatever the run switch says; axKit never runs it, the
  user's Yes sends it to Claude Code. The two that ask use one interface (MC-7.3, MC-9.4) and their names start with
  the label and the reach, from one place in the code (`McpOffer.Start`, `ReachWindow`, `ReachComputer`): "Command
  offer: it acts outside this window" and "Command offer: it runs on your computer, outside axKit". The explanation
  of each has a section "How far it reaches" right after "Read this first". There is no other way for an AI tool to
  make something happen: the tools that only read never ask, and the typed data tools (MC-8) change one list's item
  inside its window and say so. A new tool that acts states its reach here and uses the same interface.
- MC-D21 **A concern goes through Claude Code's own feedback**, with its consent screen, not through a sender of
  axKit's: the report is about Claude's behaviour, and Anthropic's own channel carries the session's context.
Code: `AxKit.Core/Mcp/McpOffer` (the rules and the words, `McpOfferTests`), `McpBroker.Offer` (the window),
`AxClaude/MainForm.Mcp.cs` (the wait, the notice, the send). Checked by `tests/scripts/axClaude/18-offered-command.txt`.

## 11. Built in this order

1. The security fixes S-11 to S-13 (the channel's secret, `IsSecret`, the hand-over pipe).
2. The command lists of `app-kit.md` in the first apps, with their scope marks.
3. The windows' pipe and the broker with read and open tools only; pairing; the audit log.
4. Change tools, then act tools with their confirmation notice:
   `axkit_window_run` (section 8, 2026-11-11) runs every menu command, an act one after the user's Run; typed data
   tools for axTask's lists (section 9, 2026-11-11) read them and add an item; changing an item, and other apps' data,
   next.
5. An NVDA pass of pairing, confirmation and the announcements; then on by the user's choice.
