# axKit over MCP: every feature to a client the user allowed

Asked by the user on 2026-10-24: "programmatic access to all the features with very well defined MCP APIs but with
absolute protection". Section 7 is reading and opening, section 8 running a window's command, section 9 the typed
data tools that read and add to axList's lists, and section 12 the permissions decided and not yet built. It rests on two things: the security fixes of the security audit
of 2026-10-24 (above all the channel's secret, `IsSecret` and the hand-over pipe, whose rules are now in the security record, `security.md`), and the command lists of `app-kit.md`, which are what the tools are made from.
Requirements are numbered MC-n.m.

## 1. Goals and non-goals

- G1. An AI client (Claude Code first, any MCP client) can do in axKit what the user can: open an app on a path, list
  and read what a window shows, run any command a window's own menus have, and hear back what the window said (the
  command palette, the axKit menu and the Window menu stay the user's, MC-7.1).
- G2. Only while the user allows it, by a door per app with two switches, read and control, that are the permission
  (MC-6.4; no client is paired):
  with an app's read on, any program of this Windows account can read what that app's windows show and open the app;
  with its control on too, run their commands. A sensitive app's door (MC-4.6) is opened only in its window, by the
  user, with its Session menu, until that window closes or hides. Every change heard as it happens, a command that acts outside its window asked of
  the user first, every call in an audit log the user can read in a window, written by the window that answered with
  the program that asked. Decided, not built (section 12; bundle SPEC.md AX-11.16 to AX-11.29): the two switches
  become seven permissions held by each window, Ask the door among them and off until the user turns it on, with
  boxes, an alert of four answers that starts on a deny, four confirmations raised as grave alerts, and seven roles;
  until the gate of layer a is built, G2 stands as written.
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
  pipes by that prefix. The pipe answers this user's programs at Medium integrity or above, the broker among them:
  another Windows account,
  a program in an AppContainer and a program below Medium integrity are kept out, any other program of this account
  is not (bundle AX-11.13, MC-6.3).
- MC-1.3 The test channel (`automation.md`) stays a separate, test-only tool behind its own secret (SR-35); MCP is never
  built on it.

## 3 to 6. The first design, cut

The first design of 2026-10-24 was not built as written and is cut; git keeps it: pairing (MC-2), a tool for each
command, a question of its own for an act tool and the folders granted to a client (MC-3.2 to MC-3.4). Pairing is
withdrawn (MC-6.4). What of it is built stands under sections 7 and 8 with its number kept: what is never exposed and
the sensitive apps (MC-4.1 to MC-4.6), the longest text a read gives (MC-3.5) and the log (MC-5.2) in section 7; the
marks (MC-3.1) and what a run says (MC-5.1) in section 8.

## 7. The first stage as built: read and open

Reading and opening, with the choices they needed; running a window's command is section 8, the typed data tools
section 9.

What a tool is never given, and the sensitive apps, whose windows a tool reaches only through a door the user opens
in each:

- MC-4.1 axPass: no tool reads or copies a password, the master password, a key file, a generated password or a
  field marked secret. No tool unlocks. axPass has no tool of its own: it is a sensitive app (MC-4.6), and while the
  user has opened its door a program reads what the window shows, an entry's title, user name, URL and notes among it.
- MC-4.2 The clipboard itself: a run through axKit Tools that the user was not asked about reads no clipboard (MC-7.0,
  *The doors*), and no tool reads it. axClipboard's history only while the user has opened axClipboard's door, whose question
  says how many items a program can then read (MC-4.6).
- MC-4.3 Any field the window marks secret (`IsSecret`, SR-81), in any app.
- MC-4.4 The settings files and the logs, the audit log among them: no tool reaches axKit's own folders (MC-7.0, *A
  path a tool gives is asked about every time*; MC-7.0a), and the audit log is written by the window that answers,
  or by the broker where none does (MC-6.6).
- MC-4.5 A test fails when a tool of axPass exists beyond MC-4.1, or when a command marked secret is listed.
- MC-4.6 **The sensitive apps** (built as axKit Tools' door per app; docs/axKit/road-to-6.md, "Revised the same
  evening, and this is what is built"):
  axClipboard (the clipboard's history), axPass (passwords) and axChatLocal (a conversation with a language model on this
  computer or the local network; `docs/axChatLocal/local-system.md` D1, D2). One field makes an app sensitive,
  `Dispatch.App.Holds`, what its window holds ("This window holds passwords."), and `Sensitive` is computed from it;
  `NoAiHelp` and `Report` are a sensitive app's words beside it. A sensitive window's door of axKit Tools lives in the
  window's memory: closed when the window opens, opened only by the user, in that window, with Session, Open this
  window to axKit Tools and the answer to its notice (Read, Read and control, or Cancel), closed by Session, Close
  this window to axKit Tools, by the window's hiding (axClipboard, `HotkeyForm.HideWindow`) or by the window's end. While
  the door is open a hotkey window does not hide by itself when another program comes to the front (the coordinator's
  decision, which the maintainer can turn back: a door that closed by itself would close as the user went to the
  assistant, without a word); it stays up until the user hides it, with Escape, Session, Hide,
  Alt+F4, the hotkey, the Window menu's Close all windows, or a paste or copy that hides it, and each of these closes
  the door. Kept up so it is an ordinary window, not on top of every program as the hotkey shows it: the program the
  user goes to lies over it, so that no picture of that program (AI help's, which copies the screen inside the front
  window) holds it, and the program that came in front is the one the front goes back to and a paste goes into
  (`HotkeyWindow.WhenAnotherProgramIsInFront` and `HotkeyWindow.OnTop`, the latter set by the door's own open and
  close). That hide is silent: every hide is then the user's own, and the door's question says it beforehand, in its details, in a
  hotkey window with the sentence "axClipboard stays up while it is open to axKit Tools; hiding it closes it to them." (the
  app's name from `Dispatch`). The two items are in the app's Session menu, added in one place of the window base (`AxKitForm.AddSessionDoor`),
  their letter T, or W where the Session menu has a T already (axChatLocal's Start the server), marked act and
  withheld from the tools; the axKit Tools submenu of a sensitive app holds one item in their place, "This app is
  sensitive: its door to axKit Tools is in the Session menu", which says that and does nothing else, whatever the
  door's state (it does not name the Open item, which the Session menu shows only while the door is closed). Its pipe starts when the door opens and stops when it closes, so
  that while closed the window is listed nowhere and answers nothing; what it said before the door opened is never
  handed over. No file opens it (an entry for a sensitive app in `mcp.json` is passed over and never written), the
  actions for all apps never touch it, and no tool opens a sensitive app (`axkit_open` refuses it, and every menu item
  that opens one is withheld from the tools, `WindowMenu.OpensApp`; and in every run through the tools, the user's yes
  to its command or not, the door of an app's start refuses a sensitive app, `ToolDoor.AppStart`, and a file of a
  type a sensitive app opens, a `.kdbx`, is never handed to the program Windows has for it, which may be axKit:
  `ToolDoor.SensitiveFileCheck` at axFile's Enter and Open with Windows default, axRead's Open with Windows
  default and a link that is a file, "Not done: a file of axPass is opened by the user, never through axKit Tools."; the
  security record's SR-5, found by its second reading on 2026-12-17). Whatever the door, a sensitive window records no
  announcement in its recent actions (`AxKitForm.RecordsAnnouncements`, RP-4.2); it records a notice by the fixed
  words the notice gives (`Notice.Recorded`, which every notice of the three apps gives, `SensitiveRecordTests`), else
  by "A notice" (`RecentActions.NoticeText`), never by its title, and a command that is an entry of a list of the
  user's things (axChatLocal's saved connections) by its number under its menus, "Session, Saved connections, entry 1"
  (`RecentActions.LabelOrEntryNumber`; "entry 1" alone where the menus are not known, as in the audit log), in its
  recent actions, in a tool's question there and in the line said in the window in front (`McpRun.HeardInFront`,
  which names the window by its app alone and who ran it as "an AI assistant"); AI help's context and the fuller report name the window by its app's name
  alone (`AxKitWindows.KeptTitle`), and so does the window that axHelp's picture holds (`WindowOwner.DescribeForAi`,
  which keeps a title of another program as it is); axHelp's screenshot key takes no picture of it, in front or over
  the window in front and in the picture (axHelp HE-3.1a);
  the focus is named by its kind and place alone in every report (`ReportPrivacy.NamesFocus`); its report holds no content of the
  window (the focus by its kind and place, the title by the app's name, the notices by their fixed words, and no line
  of its log, in either form and in Copy diagnostics, `ReportPrivacy.LogLinesOf`; axChatLocal's report form says that nothing of the conversation is in it),
  its start line in the log counts its arguments without writing them (`CommandLineText.ForStartLine`), and a command
  line it cannot start on is logged without its message (`ForBadLine`), its entry in
  Recently closed holds the app alone, without the file or database it held (`RecentlyClosed.PathKept`, applied to
  every entry read from the file as well, so that a path an earlier version wrote is never shown),
  AI help refuses where the app says so (axChatLocal, ai-help.md AH-1.5), a field marked secret is never read (MC-4.3),
  an item withheld from the tools stays withheld, no report is drafted in it (the broker hands a draft to the newest
  window that is not a sensitive app's, MC-9.11; a request that reaches one all the same is answered "No draft opens
  in axPass, a sensitive app: its report holds nothing of what its window shows, and a draft could.",
  `McpReport.SensitiveRefusal`), and a tool's request it asks the user about is recorded in its recent actions without
  its target or text, as a list's name and as a notice's title (`McpRun.AskRecorded`, `McpRun.AskTitleIn`), and with "An AI assistant" in place of the name the tool
  gave itself (`McpRun.SensitiveSpeaker`, `AiCaution.Assistant`: forty characters of the tool's choosing would otherwise ride into a report;
  the notice's text, which is not kept, names the tool), said once with the caution as the words of a tool without a
  name are (MC-6.6): "... An AI assistant asks to run this window's command Hide (Session). Asked by an AI
  assistant: read the explanation before you allow it", and in the title "Automation request: an AI assistant asks to run Hide". `PrivateWindowsTests` holds every app of `Dispatch.Apps` on one
  side of the field, by the table of each app's kind of data (`Dispatch.App.Data`, shown in `apps.md`: an app is
  sensitive exactly when its class is secret), and fails on an app whose own code keeps a secret
  (`UserSecret`), talks to a model server (`AxKitHttp.ForChat`) or shows a model's replies (`AiCaution.Replies`) and
  is not sensitive; `SensitiveDoorTests` holds that the door opens from the answer of its question alone.

  Whatever the door, never for axKit Tools (the lock-down, round 2, point 3): axPass's Copy password and Copy
  user name (in the Entry and the Field menus) and Open URL (the entry's address goes to the browser), axClipboard's Remove and Clear history (no undo), axChatLocal's Forget the kept key and Stop the
  server. axPass's changes of the database, New entry, New group, Rename and Change, are act: asked first, the
  question naming the entry by its title, never a secret. The door's question is one list over the window, as every
  question is (the maintainer's rule): its name, heard as it opens and again at any
  letter typed, is "Open this window to axKit Tools?" with what the window holds, for axClipboard "The history holds 14
  items; a program can read every one.", counted as the question opens, for the other sensitive apps their own
  sentence; its rows start on the first answer: "Clear the history, then open for Read", "Keep the 14 items and open
  for Read", "Clear the history, then open for Read and control", "Keep the 14 items and open for Read and control",
  then "Read the details", which shows the question's whole text, and "Cancel (Escape)"; Enter takes the row, Escape
  opens nothing and clears nothing (the maintainer, 2026-12-03: the user hears and acknowledges the choice to leave
  the history, never through a check box). With an empty history, and in the other sensitive apps, the two plain
  answers "Read" and "Read and control" stand. The answering keys hold for a moment as every question's do. What the
  window holds is read again at the answer, the count and a counter of every change (`ClipHistory.Changes`, because
  at the history's cap of 200 a copy leaves the count as it was): when either changed,
  nothing is opened or cleared and the question comes again, its name then saying first "The history changed while
  you were asked: it held 14 items and holds 15 now. Nothing was opened or cleared; you are asked again.", or, with
  the count as it was, "The history changed while you were asked: it still holds 200 items, not the same. Nothing was
  opened or cleared; you are asked again." The clearing is the window's own Clear history, done before the door
  opens. The window base builds the question (`AxKitForm.ShowDoorQuestion`); an app adds what it holds through one
  hook (`AxKitForm.HoldingAtDoor`, a `DoorHolding`: the noun, the count, the change counter and the clearing). A sensitive window's open door also closes when Windows locks, the user switches to
  another account, a remote session ends, the user signs out (`SystemEvents.SessionSwitch`) or the computer goes to
  sleep (`SystemEvents.PowerModeChanged`; both named once in `McpRun.SessionSwitchCloses` and
  `McpRun.PowerModeCloses`, which axPass's locks read too; this is MC-4.6's own rule), with nothing said and the same
  line in the window's log as a hide: "The door to axKit Tools closed: Windows locked" ("...: the computer went to
  sleep", "...: the window hid"). axPass's and axClipboard's windows are shut out of screen
  captures (`SetWindowDisplayAffinity` with `WDA_EXCLUDEFROMCAPTURE`; bundle SPEC.md AX-11.14, the maintainer's answer
  of 2026-12-14), whatever the door's state; axChatLocal's is not, by the same answer. Screen magnifiers that copy the
  screen, as Windows Magnifier's lens and docked views and SuperNova do, show such a window black or empty, and NVDA's
  recognition of the screen (OCR) gets nothing of it; the maintainer runs Magnifier at times.

  Decided, not built (bundle SPEC.md AX-11.25, MC-12.6): the sensitive apps become the protected apps, whose one
  list is the table of trust (`docs/axKit/trust.json`). axChatLocal stays closed as a sensitive app, with the privacy
  rules it holds here, until axChatLocal, axChatCloud and axMCP become axAI at
  layer e, a protected app; a protected app's window answers no program and is on
  no list, and the door and its question (Read, Read and control) go with the gate of layer a, nothing taking their
  place. The change is made in the code, the specifications, the security rules and the table of capabilities
  together; until then MC-4.6 stands as written.

The doors, the pipes and the tools:

- MC-6.1 **The doors per app** (2026-12-03, the maintainer's decision, docs/axKit/road-to-6.md, "Revised the same
  evening, and this is what is built"; in place of two switches for the bundle, "Let AI tools read and open axKit" and
  "Let AI tools run commands", in `{"enabled": ..., "runCommands": ...}`). Each standard app has a door of axKit Tools
  with two switches, read and control, control implying read: `%APPDATA%\AxKit\mcp.json`,
  `{"apps": {"calc": {"read": true, "control": false}}}`, by the app's verb, every door closed without an entry and
  control without read counting for nothing. The old file's `enabled` and `runCommands` are passed over and never
  written again: no migration, every door closed after the update. A sensitive app's door is not in the file
  (MC-4.6): an entry for one is passed over and taken out at every write. An entry under a verb no app has (a verb
  an app had before among them, docs/axKit/SPEC.md AX-1.1a) is passed over and taken out the same way, on purpose: the
  door of a renamed app is closed after the update until the user opens it again. The switches are in the bundle's menu,
  never an app's Options (the user's rule of 2026-10-24): axKit → axKit Tools ▸ (T) in every window. In a standard
  app: **axKit Tools can read this app** (R) and **axKit Tools can control this app** (C), checked from the file as
  the submenu opens; in a sensitive app, in their place, the one item **This app is sensitive: its door to axKit
  Tools is in the Session menu** (T), which says where the window's door is, whatever its state (MC-4.6). Then in
  every app **Read on for all apps** (A), **Control on for all apps** (N) and **Off for all apps** (F), which set every standard app's door in one write and never a sensitive
  one's, then **Add axKit to Claude Code** (D) and **Read the log** (L). The whole submenu is withheld from the tools
  (AK-2.6, exception 3). Turning reading on, for this app or for all where any was off, asks once, a notice saying
  what it allows, as it is: its title "Let axKit Tools read <app>?" or "Let axKit Tools read all apps?", its text
  `McpAccess.Explanation` ("axKit Tools let programs running as you read or control this window through axKit; axKit
  cannot speak for other ways a program might watch your screen."), then "While it is on, any program that runs
  under your Windows account can read what the <app> windows show (their text, lists and status) and open <app>: an
  AI assistant such as Claude Code, and any other program of yours. No program is asked about one by one: this switch is
  the permission.", then whether control comes with it (when the user chose control, "Control is turned on with it,
  so such a program may also run the windows' commands, each said as it happens, a command that acts outside its
  window asked of you first."; else "The windows' commands are run only after you also turn on control (axKit Tools
  can control this app), which is off."; axList's and all apps' name the axList lists too), for all that "axClipboard,
  axPass and axChatLocal are not touched: each is opened only in its own window, by you, with Session, Open this
  window to axKit Tools, until that window closes or hides.",
  and "Every call is written in the log by the window that answered it, with the program that asked (axKit Tools,
  Read the log). What an AI assistant does with what it reads is under its maker's terms, and it may send it to its maker's
  service."; when Claude Code is found, with **Turn on only** (the default), Turn on and add to Claude Code, and
  Cancel (the default never does the larger thing, bundle AX-11.15: adding runs Claude Code and writes its user-wide
  entry, MC-6.8); else with Turn on (the default) and Cancel. Turning control on while read is off asks the same notice, and its Turn on opens both; control on or off
  while read is on, reading off (control goes with it), and Off for all apps need no question. Each change is said:
  "axCalc, axKit Tools: read" (none, read, read and control: the three words a window's title uses), or for all
  "Every app but axClipboard, axPass and axChatLocal, axKit Tools: read". **Every window's title ends in its door's state**
  (the maintainer's decision of 2026-12-02; bundle SPEC.md AX-9.6): one space and "(axKit Tools: none)", "(axKit Tools:
  read)" or "(axKit Tools: read and control)", "axCalc (axKit Tools: read)"; a sensitive window's says its own door
  (MC-4.6), none until the user opens it there; a window on a place in axKit's own folders says none (MC-7.0a). The title is set again before a switch's words are said, in every
  other open window at once after a switch (a hand-over, AX-9.6; a window hidden or slow to take it follows later), as
  the window is shown again or activated, and when a call of axKit Tools finds the door other than the title says
  (MC-6.2), never lower than the door that call is answered by; changing it says nothing. A change of mcp.json by
  another program shows in a window when it is next shown, activated or called. The tools' answers keep the title the app gives, without
  the words (`axkit_windows`' `title`, `axkit_window_state`'s): the app's access is what `axkit_apps` says. Read on for all apps sets every standard app to
  read exactly, control off where it was on. Adding to Claude Code (MC-6.8) runs Claude Code's own `claude mcp add`
  for this user's every folder with this very `AxKit.exe` and the argument `mcp`; without Claude Code the notice gives
  that command line to copy. "Read the log" opens the audit log in axRead. There is no command that forgets a client:
  no client is paired (MC-6.4). Each window asks its own app's door at every connection,
  read from the file then, so that turning a door off in one window ends every program's access to that app at its
  next call. The file is plain data (bundle AX-5.6, the maintainer's decision of 2026-12-02): what it says of a
  standard app is used, whoever wrote it, a hand edit and a restored backup included; a seal an older file carries
  (from 3.7.0) is passed over, and its key file, `%LOCALAPPDATA%\AxKit\mcp.key`, is not read or written. A `clients`
  list an older file holds is passed over too. A change that was not written is never said as
  made: when the file could not be opened or written (another program held it),
  nothing is written and the window shows "axKit Tools were not changed: the setting's file could not be opened a
  moment ago, so it is left as it was. Try again." (`McpAccess.Change`); when the file is empty, holds no JSON
  object or names a setting twice (bundle AX-5.6),
  nothing is written either, every standard app's door stays closed, and the window says so in words of its
  own: "axKit Tools were not changed: its file, mcp.json in axKit's settings folder, is empty, holds no JSON object
  or names a setting twice,
  so it is left as it was and every standard app's door is closed. Delete the file, or put it right in axJSON, and
  turn the switch again." (`McpAccess.NoObject`; "every standard app's door", since a sensitive window's door is not
  in the file). One app's entry that does not
  read (a value of the wrong type) costs that entry alone: the others are used, and it is left out at the next write
  (`EachDoorAlone`, as consent.json's agreements are read). A file that names a standard app twice in two spellings
  (`CALC` and `calc`), or names any setting twice, the case of the names aside, is not read at all (bundle AX-5.3):
  which entry was meant is not guessed, every standard app's door reads closed, and neither a start nor a switch
  writes it; a switch turned shows the words of `McpAccess.NoObject` above. Only standard
  apps' verbs are kept: an entry for a
  sensitive app or for a verb no app has is left out at every write, and taken out by the first start that meets
  one in a file that reads and can write the file, so that one a start has met does not wait there for an app added later with that
  verb: every start of `AxKit.exe` that goes on to decide an app (a start for an Open with link, and `ask`, end
  before it) reads the
  file once, before any window or the broker reads a door, and when it holds an entry no door is read from (one of
  these) writes it once without
  them, under the file's lock, as a change is written (`McpAccess.OnlyStandardAtStart`, called by `Program`). That
  write turns no switch: such an entry was never read, so every door is what it was; it is a change of the file all
  the same, so what the open windows said before it is not handed to a program (MC-6.4). The start of an older
  axKit takes out the entry of an app only a newer version has, which is a verb no app has to it: always toward
  closed, the newer version's door reads closed until the user opens it again, and the older start's line of the
  log says that entries were taken out. A file without such an entry
  is not written, nor one that is missing, holds no object or names a setting twice (which is copied once to its
  `.bad` copy at that start, as at any read, bundle AX-5.3). A start an AI assistant's tool causes (the app `axkit_open` starts, the
  broker `AxKit.exe mcp`) makes the same one write, which only takes out entries no door is read from, always
  toward closed. What the start did is one or more lines of the log,
  none of which names an entry or counts them: that the file was written without such entries; or that it could not
  be written, after the line that says why, the file and every door as they were and the next start to try again;
  or that the file could not be read, with the failure's type,
  nothing written and the start going on. A file that names a setting twice gets no line of the start's own: the
  reading's line, written once as the `.bad` copy is kept, names the setting there twice (bundle AX-5.3), and the
  start goes on. What another window wrote meanwhile is kept (bundle AX-5.7).
  Decided, not built (bundle SPEC.md AX-11.18, MC-12.2): the two switches of each app give way to the seven
  permissions, set in the Permissions form of the axKit menu, the Options menu and the Session menu, each scope
  inheriting from the one before and each permission only in the scopes its reach allows, with the settings store
  (layer d); until then the switches, `mcp.json` and the title's words stay as written here.
- MC-6.2 **The windows' pipes**: every window serves its own pipe, `\\.\pipe\AxKit-mcp-<user SID>-<random>`, for the
  current user alone and refused over the network (the access list of SR-30). The broker finds them by listing the
  pipes with that prefix, so no file names them. A standard window serves its pipe from its first showing and
  answers every request, the broker's `hello` included, with "axKit Tools are closed for <app>: axKit menu, axKit
  Tools, axKit Tools can read this app." while its app's read is off, so that `axkit_windows` leaves it out. A
  sensitive window (MC-4.6) serves its pipe only while the user has opened its door, and none at all otherwise. The
  test channel stays apart (MC-1.3). A test run's windows name their pipe
  `...-run<mark>-<random>`, the mark twelve hex digits of the run's folder (`AppPaths.RunMark`, the same as its
  mutexes'), and a broker lists only the pipes of its own kind (`McpPipeName.SameKind`): the user's broker the user's
  windows, a run's broker that run's (so that a run's broker never knocks on the user's own windows). A window's id is the pipe's random part either way. A window put away by
  its own close and running on (axChatCloud's `--hide-on-close`, axHelp's conversation while hidden; `AxKitForm.PutAway`)
  answers every request, the broker's `hello` included, with "This window is hidden", so `axkit_windows`
  leaves it out and nothing reads or runs anything in it until its user brings it back. So does every window that
  is not shown (`McpChannel.HiddenWindow`, "This window is hidden until its user brings it up. Nothing
  was read or done."): a hotkey window running in the background (axOpen, axHelp, axTemplate's launcher) is no open
  window to axKit Tools, so that the question of MC-6.5a and a drafted report
  (MC-9.11) never open where nobody sees or hears them. A window that is minimized is shown, and answers. A window
  that holds a file or folder in axKit's own folders (the path its title names, and for axList its top folder and
  its project folders) answers every request with its refusal, the `hello` too, whatever its app's read says, and is
  left out the same way (MC-7.0a).
- MC-6.3 **One request, one answer, on a pipe of this account's alone**: the broker connects to a window's pipe, writes
  one line and reads one line; the window reads the line, asks the setting, and answers. Neither end asks the other
  to prove itself (the maintainer's decision of 2026-12-02): the pipe's access list lets in this Windows account
  alone and refuses the network (MC-6.2), the account's boundary is Windows', and a program of the same account at
  Medium integrity or above is outside the threat model (bundle AX-11.13). No end checks the other's program file and
  no challenge is answered with an HMAC; the key file `%LOCALAPPDATA%\AxKit\mcp.key` is not read or written. What
  follows from it: a
  broker reads the windows of every AxKit.exe of this account that is not a test run's (MC-6.2), a checkout's build
  and an installed one side by side included, and a program of this account can ask a window's pipe directly, where
  everything that guards holds as it does for the broker, since all of it is the window's: its app's door, the
  sensitive windows' doors, the question before a command that acts outside its window, the hidden windows' refusal, the
  draft report's limits and the log (MC-6.6). **A pipe is used only when this user owns it and it is not below
  Medium integrity**: a pipe's name is free for anyone to make, another Windows account included, and a client that
  wrote its requests to any pipe of the right name would believe its answers. Every client of an axKit
  pipe (the broker, the test runner) connects through
  `AxKit.Core/UserPipe.Connect`, which reads the pipe's owner and its mandatory label on the connected handle and
  gives the pipe only when this user owns it and it is not below Medium integrity (`UserPipe.Security` makes every
  pipe with this user its owner; a pipe without a label is Medium): a process of this user at Low integrity, a
  sandboxed one that is no AppContainer, makes a pipe this user owns, and without the label's check it would be
  sent an AI assistant's request and its answer believed. To a
  pipe refused nothing is written. That keeps out, with no secret, another Windows account, a program in an
  AppContainer and a program below Medium integrity; any other program of this account is not kept out (AX-11.13,
  which has no exception).
  `UserPipeTests` holds that no file of `src` makes a pipe's client end itself, and stages a Low pipe to show it
  refused. A window serves one instance of its pipe for its life, disconnected after each request, so that the
  name is never free between two. The
  broker connects at the Identification level, so a window can never act as the user it serves. A request
  longer than 64 KB is not read, nor an answer longer than 8 million characters (eight times the longest text a
  window gives), which ends the exchange; a request not sent within two seconds of the connection is not waited
  for, so that a client that connects and sends nothing cannot hold the window's pipe. Each of the window's steps
  on its thread (whether it is shown, then the request itself; a run has two halves after that check) waits at most
  ten seconds for the thread to take it up, and one not taken up by then is given up and never carried out later,
  answered "The window is busy and did not answer in time; nothing was done. Ask again in a moment."; one the
  window's thread took up gets ten seconds more, and past them, as for a run whose command the window had posted
  already and for a typed data tool's request (MC-8.5), the answer says that its outcome is not known, in the shape
  of `axkit_open`'s (MC-6.5): "The window did not finish the request in time, and whether it was done is not known:
  read the window (axkit_window_state, axkit_window_said) or its app's data before you ask again." with `notKnown`
  (`McpTools.RequestNotKnown`), and the log's line says "not known" (MC-6.6). A run whose second half is given up
  so keeps what its first half knew: the command's label with "unknown" ("Whether <command> ran is not known yet:
  axkit_window_said tells."), or "asked" when the user was asked, and what the window said (none from a sensitive
  window). So a window's answer can come later than the broker waits (10 s for a read, a field, a draft and an asked
  open, 25 s for a run and a typed data tool; a run's window may take some fifty seconds at worst): when the broker
  wrote the request and no answer came in its time, it answers the same not-known words and its log line says "not
  known" (`McpTools.NoAnswer`); only when the request never went (no pipe reached, no whole line written) does it
  say "The window did not answer.", which is then true of nothing done. A run's client hears the window's own
  answer only when it comes within the 25 s. Whatever fails is the call's answer and never ends the window's process
  or the broker.
- MC-6.4 **Each app's door is the permission** (the maintainer's decision of 2026-12-02, in place of pairing; per app
  by his decision of 2026-12-03, MC-6.1, in place of the bundle's two switches). An app's read and control (MC-6.1, MC-7.2), and a sensitive
  window's door (MC-4.6), are what the user allows, and nothing else is asked: no program is allowed one by one, none
  is remembered, and no window asks about the program that calls. With an app's read on, any program of this Windows
  account can read what that app's windows show and open the app (an app that starts a program asks the user first,
  MC-6.5a; a sensitive app is never opened by a tool); with its control also on, it can run the app's windows'
  commands, move to a form's field and, for axList, add items to its lists, each said in the window as it happens
  (MC-7.5), a command that acts outside its window asked of the user first (MC-7.3). The read notice says so in these
  words (MC-6.1). Each window decides by its own app's door, and the broker asks a door itself only where no window
  answers (`axkit_open`, a typed data tool's app); `axkit_apps` is always answered,
  with each app's state. Every call is written in
  the log by the window that answered it, with the program that asked (MC-6.6). Other Windows accounts are kept out
  by the pipes' access list and by their owner (MC-6.2, MC-6.3).
  Withdrawn: pairing, a client known by the program file of the broker's parent process, asked about once in a
  notice of the newest window ("<name> asks to use axKit", Allow behind a check box of consent, Deny the default, a
  minute's hold after a Deny), kept in the setting's `clients` list, forgotten by a command of the submenu, a program that
  runs any script it is given never paired, with ten calls a second at most for one broker. All of it was the
  broker's, and it guarded nothing the switches do not: a program of this account can start `AxKit.exe mcp` itself,
  with a parent process that names a paired client, or write to a window's pipe without the broker, so the pairing
  told no program apart from another. The agreements for clients it left in consent.json mean nothing; About,
  Consents still lists them, and withdraws them. Against code already running as the user
  there is no protection here, nor anywhere on Windows: such code can read every window through UI Automation
  without axKit at all (bundle AX-11.13).
  The name a client gives in `initialize` is its own word, for the window's announcements and the log, its hidden
  characters made visible (`DisplayText`). What a window
  announces is kept for `axkit_window_said` only from the first call answered while the access is on, never from before
  the file last changed, and in a sensitive window never from before its door opened.
  Decided, not built (bundle SPEC.md AX-11.16 to AX-11.19): the permission stays the user's switch and no client of
  axKit Tools is paired; what changes is that each window holds seven permissions in place of an app's two switches,
  and that a request past them raises an alert in its window, four answers for that one command, in place of a
  refusal. The handshake of AX-11.17 is no pairing of a client: it tells axKit's own axHelp and a workflow's run
  from every other program, and every request on these pipes stays a program's.
- MC-6.5 **The tools** (all `read` but the last): `axkit_apps` (the apps, each with its verb, its name, what it opens,
  `tools`, its door as the file holds it, "none", "read" or "read and control", or for a sensitive app "sensitive: only
  the user opens it, in its window (Session, Open this window to axKit Tools)", and `asksFirst`), `axkit_windows` (the
  open windows that serve a pipe: an id, the app, the title), and for one window by its id `axkit_window_state` (title,
  status bar, the notice shown and its text, the focused control and its value, a secret field as "protected", and
  `messageWaits`, below),
  `axkit_window_list` (the focused list's items, or the window's first list; in axChatCloud the list of a question
  in the message field's place has an empty name while the focus is elsewhere, as the screen reader reads it then,
  `ControlArea.NamedWithFocus`, axChatCloud SPEC.md D33, Arrival), `axkit_window_text` (the window's
  main text, at most 1 MB: the focused text, or the window's first visible text of several lines when the focus is in
  none; in a console window, axChatCloud's and axTerminal's, its view, the conversation or the terminal, wherever the
  focus is, with the text field the focus is in named beside it, its name and caret line and never its text, so that the
  tool reads the conversation and not the empty message field; each kind of window says its main text, `AxKitForm.McpMainText`; a secret field "protected"), `axkit_window_commands` (the window's command list: label, key,
  mark, and the menus that hold it; MC-7 runs one; never the command palette itself, nor anything of
  the axKit menu or the Window menu, which are the user's, withheld whole where the menu bar is made:
  axkit_windows and axkit_open reach the other apps) and `axkit_window_said` (what the window announced since the last call, the
  last 50). A notice withheld from axKit Tools (`Notice.NotForAxKitTools`; About, Licence, whose list of the user's
  agreements holds folders, repositories and files, bundle AX-11.5a): while it is
  open, the state and a run's answer give its title and never its text, the state with the member `noticeWithheld`
  true so that a withheld text is told apart from a notice without text, the
  focused control without its value, the
  text answer and the list answer are an error ("The window shows the user a notice or a question whose text is not
  given to axKit Tools."), `axkit_window_field` is refused with the same words, and what the
  window says is not kept for `axkit_window_said`. The About, Licence item itself is withheld (AK-2.6, exception 3).
  **One rule of what a tool may read** (the lock-down, round 2, point 4; `AxKitForm.ReadingForTools`, which the state,
  the list, the text and the field follow): the list of a question that shows what a command would send (MC-7.3a) is
  read by its name without it; while a notice or such a question is withheld, no value; a hidden field is
  "protected"; a text field that is not the window's text for the tools (the message field and the command field of a
  console window, a field of a notice there) gives its name alone: the state does not give the caret's line of the
  message field (the text answer names that field with its caret line beside the view, never its text). Find over a withheld notice is withheld too, and the word typed in
  it is not the one a later Find shows.
  **Whether a message of the user's waits** (the maintainer's decision of 2026-12-21, "Your check is enough"): the state's
  `messageWaits` says it in a conversation window whose field holds a message or a command the user sends, axChatCloud
  and axTerminal, by its kind alone, never the text, its length or its first words: "nothing waits"; "text in the
  message field" (more than blanks in the field, whatever has the focus, a control area or a notice in its place
  included); "1 message queued" or "3 messages queued" (axChatCloud: the messages Claude Code holds for after its
  turn, the status bar's count); "a message owed a send behind a question" (axChatCloud: the message the field's Enter
  owes a send once Claude's question is answered, axChatCloud's SPEC.md D33, Arrival; its text is the field's, not said
  twice); several joined by "; ", in that order. Nothing waiting is said in the same place, so that silence is never
  read as nothing waits; the member is null in every other window, axCalc's included (its field is an expression), and
  in a sensitive window (axChatLocal), which says nothing new; a window whose door is closed gives no state at all. The
  one place: the window type's `ConversationForm.WaitingMessages` (axChatCloud adds its two kinds), read by
  `AxKitForm.McpState` alone, the words Core's `MessageWaits`, which takes the field's text only to ask whether it
  holds more than blanks. The assistant reads it before it asks for a rebuild and before it runs Clear the
  conversation: a queued or owed message is answered first, when it arrives; text still in the field is the user's
  until they send it, so the assistant says that a message waits, sends nothing, and asks again once nothing waits
  (docs/axKit/working-process.md, section 9). The window asks nothing new at its own close. Every read runs as a tool's run
  (`AsToolCall`), and a window that is not shown is asked on its own thread, at the moment of use. `axkit_open` (`open`): an app by its verb, only while that app's read is on ("axKit Tools are closed for <app>: ..." otherwise), and never a sensitive app ("axKit Tools are closed for axPass, a sensitive app: only the user opens it, in its window: Session, Open this window to axKit Tools."; every menu item that opens a sensitive app is withheld from the tools too, `WindowMenu.OpensApp`), on a path or none (every access layer, which starts a program as it opens, an act, MC-3.1, `Dispatch.App.RunsAProgram`, and any app on a path, axList's making the path its top folder, MC-D12, only after the user's yes, with the full path, MC-6.5a and MC-7.0); the path fully qualified, on this computer
  (`LocalPaths`), through no link (a junction or a symbolic link, which may lead to a share; asked part by part
  before anything follows it), existing, and of a kind the app opens (`Dispatch.PathFor`). The path is first read as
  Windows reads it (`Path.GetFullPath`): forward slashes become backslashes and `.` and `..` are worked
  out, so that every check, every refusal and the argument the app is started with are of one spelling (a path
  written with forward slashes would otherwise be one part to the link check, which would pass it). Started as
  `AxKit.exe <verb> <path>` with the arguments as a list, never through a command interpreter. An open axKit window
  starts it where there is one (the window that started this session's Claude Code first, else the
  newest, as for the question of MC-6.5a: the broker's request `start`, `AxKitForm.McpStartApp`, which checks the
  arguments again and refuses an app that is asked first), so that the new window belongs to the user's desktop and
  not to the AI assistant's processes: the broker is a child of the AI assistant, and over axChatCloud's stream everything under
  Claude Code is ended together when Claude Code is restarted or its window closes (`ChildJob`, which lets nothing
  leave it), so that an axDown the broker started would go with them, its unsaved text lost. With no window open, or
  one that says it did not start the app and will not, the broker starts the app itself, through ShellExecute on the
  program file (which hands the new window none of the broker's handles), after it has read the app's door once
  more: a door closed since the first read, which may be why the window refused, is answered with the door's own
  refusal and nothing is started. The app is started once: the window answers one of three things, that it started the app, that it did not and will
  not (a refusal, or the request given up before its thread took it), or that it took the request up and has not
  finished (`notKnown`); the broker waits for that answer longer than the window may take over it (25 s against 20)
  and starts the app itself only on the second, never after a refusal because the user is working, below
  (`McpTools.StartOutcomeOf`). Where the window may be starting it, or
  no answer came to a request that went, nobody starts it again, and the client is told "whether the app opened is
  not known: look at axkit_windows before you ask again". The broker's longer wait keeps a window that is busy and the
  broker from each starting the app. Never under the user's hands: within 3 seconds of the user's last key or mouse
  move (`GetLastInputInfo`), whichever window is in front, the app is not started, by the window or by the broker,
  since the new window comes to the front: "The user is working right now (a key or the mouse within the last 3
  seconds): a new window opens only while the user pauses. Try again in a moment." (`McpTools.StartRefusal`; MC-7.8
  asks only about the window in front, which says nothing of a window not yet there). A window's answer in those
  words is final: the broker hands it to the client and starts nothing (`McpTools.StartOutcome.UserWorking`), since
  the app is started by the open window where there is one. What remains: with axChatCloud's window put away and no other axKit
  window open, an app opened over the stream is still one of Claude Code's processes and ends with it.
- MC-3.5 **Limits**: a text read is at most 1 MB per call (`McpChannel`; `axkit_window_text`, MC-6.5). There is no
  limit of calls a second (MC-6.6).
- MC-6.5a **Asked first** (the maintainer's choice of 2026-11-24, "Yes, asked each time", after Claude, refused axList
  on the management folder, wrote list files directly). An app that runs a program (`App.RunsAProgram` in
  `Dispatch.Apps`: every access layer, by the lock-down of 2026-12-03, point 7) on a folder or none, and any app on a
  path a tool gave (the lock-down's point 5) (`McpTools.AsksFirst`), are not started by the broker (axChatLocal, which may start
  llama.cpp's server on its kept connection, is a sensitive app, never opened by a tool, and `RunsAProgram` still
  marks the items that open it act). It sends the checked arguments to the window whose
  process started this session's Claude Code (axChatCloud, axHelp; found among the processes above the broker), or else the newest
  axKit window, and that window checks them again and asks (`AxKitForm.McpAskToOpen`): the notice "Open axList?"
  (named by `QuestionOpening.OpenAppName`), an attention request (bundle SPEC.md AX-6.4; the maintainer's answer of
  2026-12-21, "Yes, there too"): the sound of a notice that arrived by itself, then the user's word alone, "Attention"
  unless changed, just before the focus reads the notice, raised by the window base's one place as every request
  that arrives by itself is (`RequestSound`, `RequestWord`); its text starts with the AI caution (`AiCaution.OpenAsked`), then "Claude asks to open axList on <folder>. This makes it
  the folder axList works in: ..." (`McpTools.OpenMeans`; for axChatCloud, Claude Code starting there, for axTerminal a
  shell; the folder with its hidden and reordering characters made visible, `McpTools.OpenWhere`), the
  buttons No, first, the default and Escape, and Open, which starts the app as the Window menu does. No
  says "axList not opened". The client's answer is at once: "The user is asked in this <app> window whether to open
  axList; it opens only if they choose Open." Refused as a drafted report is (MC-7.8: a notice or a Windows dialog open,
  the key test, the user typing), and within the minute after the user's No to a program's command, to this question
  or to a drafted report (MC-7.3:
  "The user said no to a program's request a moment ago; this window asks no more within a minute."), which this
  question's No starts too; held to the app's read (MC-6.5) and not to its control, since nothing happens before
  the user's own Open.
- MC-6.6 **The log**: every call in `%LOCALAPPDATA%\AxKit\mcp-audit.log`, one
  line: the time, the client's name and program, the tool, the first 16 hex digits of the SHA-256 of its arguments,
  and the result (done, refused and why, failed). The arguments themselves are not written; a refusal's reason can
  quote the request (a command's name, a path, the title of the notice the window shows). A sensitive window's
  line (MC-4.6) holds none of its words: a refusal is "refused or failed" with the gate's own name for it,
  "refused or failed (Notice)" (`McpRun.RefusalKind`: Notice, Dialog, KeyTest, AppNeverRun, RunCommandsOff, UserBusy,
  DeniedLately), or "refused or failed" alone for a reason the gate did not give, and a command that is an entry of
  a list of the user's things is named by its number ("done: ran entry 1"). The program that asked, and any path in the
  client's name or the result, is written by its kind and the length of its name, like every other log ("a .exe program,
  its name 10 characters"; `LogNames`, SPEC AX-5.1a), the full names only while Options, Developer, Detailed log is on. **The window that
  answers a call writes its line** (`McpChannel.Answer`, before the answer is written, for every request but the
  broker's `hello`, a refusal too), so that a program that asks a window's pipe directly leaves its line too. The client's name is the request's own word (a program
  that names none is "An AI assistant that gave no name", `AiCaution.Unnamed`, in the log and in every word the user
  hears of it, said once in each text: with a capital at a sentence's start ("An AI assistant that gave no name ran
  Word wrap"), with a small letter inside one ("run by an AI assistant that gave no name"), and the caution's sentences
  add no "an AI model" after it ("Asked by an AI assistant: read the explanation before you allow it"), naming it
  again as "the assistant" ("axKit does not know why the assistant asks", "The assistant can be wrong"); a program
  that speaks MCP to the broker without a name in its `initialize` is named so too (`McpProtocol.ClientName`); the program is the one at the pipe's other end as Windows names it, and when
  that is axKit's own broker, the program that started the broker, which is the AI client (`McpAudit.Asker`). Both
  are a record of who asked, never a gate. The broker writes only what no window answered: its own work (the list of
  apps and of windows, an app it starts itself) and its refusals (an app's door closed where no window answers, no
  such window)
  (`McpBroker.Run`). There is no limit of calls a second: one in the broker alone would hold no program that did not
  choose to go through it (it went with pairing, MC-6.4). Every window of axKit answers calls, so two can write a
  line at the same instant: the line is written under one mutex of the user's for the file (`McpAudit.MutexName`,
  named as a settings file's is, `FileMutex`), which covers the roll to `mcp-audit.old.log` and the append together,
  so that no line is lost to the other window's write and no two windows roll the file at once (the second would
  replace the old file with a short one). The wait for it is **500 ms** at the longest (`McpAudit.MutexWaitMilliseconds`): a
  holder keeps it for one append and at most one roll, each well under a millisecond, so half a second is hundreds of
  lines in a row, and short beside a call. When the wait ends without it, the line goes to the app's own log instead
  ("The log of axKit Tools was not written: another window held it for 500 ms. The line: ..."), with nothing of the
  call beyond what the line itself holds, and the call goes on. A mutex whose holder ended is taken, never an error. A line of
  `axkit_window_run` says what became of the command, named by the label the window matched and never by the
  client's own argument (`McpAudit.RunResult`): "done: ran Word wrap" only for a command the window
  ran; "asked the user: Delete" for an act command, which runs only on the user's Yes in the window (MC-7.3; what
  the window then says tells what the user answered); "not run: Find" when a notice, a dialog, the
  switch or a disabled item stopped it in between; "not known" when the window had not taken it up or closed.
  Any request the window took up and did not finish in time (`McpTools.RequestNotKnown`, MC-6.3), a typed data
  tool's too, is "not known", and so is the broker's own line for a request it wrote and got no answer to in its time.
  A line of `axkit_open` says the same of an app (`McpAudit.Result`): "asked the user" for an app that is asked
  first (MC-6.5a), where nothing opens before the user's Open; "not known" when the window that was asked to start
  the app did not say how it ended, since the app may have opened; "done" only for an app that was started. The window's
  own log says each time it gives a start up (the request never taken up by its thread; taken up and not ended in
  time), and the broker counts a request as sent to a window only once its line has gone to the pipe. A client
  that asks again at once after "not known" can still start the app a second time: the priorities list has it.
- MC-5.2 **The audit log**, `%LOCALAPPDATA%\AxKit\mcp-audit.log`, its lines as MC-6.6 says: axKit menu, axKit Tools,
  Read the log opens it in axRead (MC-6.1).
- MC-6.8 **Added to Claude Code** (decided 2026-12-31, not built: the command leaves every window and moves to axAI):
  Claude Code found where axChatCloud finds it (`AxKit.Core/ClaudeCodeProgram`, one
  search for both, axChatCloud FR-1.2: `claude.exe` or `claude.cmd` in every PATH folder, then its
  installer's `%USERPROFILE%\.local\bin\claude.exe`, then npm's `%APPDATA%\npm\claude.cmd`; a `.cmd` runs through
  cmd.exe by FR-1.2's rule, every argument quoted, and a path holding a percent sign, an exclamation mark or a double
  quote is refused with the sentence that names it, shown as Claude Code's error line is); run without a window, off the window's
  thread, with the arguments as a list: `claude mcp remove --scope user axkit` (an earlier entry, perhaps of another
  build, gone; its failure when there is none is ignored), then `claude mcp add --scope user axkit -- <AxKit.exe> mcp`.
  The result is said: "axKit is added to Claude Code: a new Claude session can use it", or Claude Code's own error
  line. Each runs with the environment every Claude Code started by axKit gets (axChatCloud FR-1.3,
  `ClaudeCodeProgram.SetEnvironment`): this process's, without the variables whose names begin with CLAUDE,
  `CLAUDE_CONFIG_DIR` excepted. Before it first runs, the reminder for Claude Code (bundle AX-11.4), asked once for
  the bundle and counted in every window, "Before axKit connects to Claude Code", kept under the app "axKit"; a yes an
  earlier version kept under a window's own app counts in that window alone (bundle AX-11.5, AX-11.15). Never in a test run, which must not touch the user's Claude Code settings. The entry this writes is the
  top-level `mcpServers` of Claude Code's own file of the user's (`.claude.json` in the profile, or in
  `CLAUDE_CONFIG_DIR`); every axChatCloud window reads that file at each start of Claude Code, read
  only, to know whether the entry is there (`McpClaudeCode.UserFile`, `NamesServer`; MC-6.9), and logs only that it
  was found.
- MC-6.9 **Given to every conversation by itself** (axHelp's conversation, `docs/axHelp/SPEC.md` HE-2.8, HE-D10, and
  every axChatCloud window; the option `--ai-tools` is accepted and changes nothing). Every axChatCloud window (axChatCloud FR-9.7) gives its Claude Code this very
  `AxKit.exe` as the server `axkit` at every start, **only while any standard app's read of axKit Tools is on**
  (`McpAccess.AnyRead`), and not
  when the user's own Claude Code configuration names `axkit` already (MC-6.8: that entry gives the same tools, and
  the server is never named twice). Otherwise it writes
  `%TEMP%\AxKit\claude-mcp.json` (`McpClaudeCode.ConfigText`: `{"mcpServers": {"axkit": {"type": "stdio",
  "command": "<this AxKit.exe>", "args": ["mcp"], "alwaysLoad": true}}}`; written again when it names another program
  file; `alwaysLoad` makes Claude Code wait for the server before its first request, five seconds at
  most, and load its tools up front, so that a message sent in the first seconds does not go out before the tools are
  there) and adds
  Claude Code's `--mcp-config <file>` to the command line (`McpClaudeCode.SessionArguments`). Off: no file, no
  argument. The consent is unchanged and is the gate: nothing here turns the access on or allows
  commands to run; the broker Claude Code then starts is the same `AxKit.exe mcp` as MC-1.1's, refused and logged
  as every broker. No registration is written into Claude Code's settings for it, so MC-6.8
  stays the one registration for every folder, and a test run, which never runs MC-6.8, can use this one: the file
  is in the run's own folder. The same server name as MC-6.8's entry, so that there are never two axKit servers'
  tools in one session. No new program start of axKit's and no network contact: Claude Code starts the broker, as
  it does for a registered server. What Claude reads through the tools is part of its conversation and goes to
  Anthropic as the rest of the conversation does.
- MC-6.7 **Not in this stage**: change and act tools and their confirmation (section 8 has them); and of the first
  design, cut, a list of clients with scopes per app and folders, the reads counted in the status bar and the user's
  answer in the log's line (the window's words tell it, MC-6.6).

## 8. Running a window's command

The first part of the user's request of 2026-11-10, "everything in axkit should be very clearly operational via mcp
servers so that you can perform any and all operations yourself directly": one tool that runs a named command of a
window, so that every menu command of every app is reachable at once. Typed tools for data are section 9. The rules of MC-7 are read together with those of the key, the
menu, the palette and the automated checks in the table of `command-language.md` section 3.

**The rule** (the lock-down of 2026-12-03, the maintainer's decision): a program that comes through axKit Tools does
without a question only what views the window, hides or locks it, and what Ctrl+Z undoes inside it (MC-7.0,
*The list*: `docs/axKit/unasked-commands.json` names each command, its kind and why). Everything else asks the user first and
shows exactly what will happen, or is not for axKit Tools at all. Nothing of it changes what the user hears or presses
when he works himself: every door below passes his own work unchanged, and the tests hold that it does.

- MC-3.1 **The marks**: every command of a window states what it does beyond reading its window (`CommandMark`,
  MC-D7), and the gate goes by its mark (MC-7.0):
  - **read**: it says or shows something and changes nothing.
  - **open**: it opens a window or a file, or moves in the window.
  - **change**: it changes the app's own state or a file the user opened in it (Word wrap, a field of an axList item).
  - **act**: a command that acts outside the window: delete, move, run in axTerminal, send a message to Claude in
    axChatCloud, push, start a program, install, update; or inside it takes away what no Ctrl+Z brings back or fills
    what the user sends next (MC-7.0).
- MC-7.0 **How the rule is held**: each piece below is a rule of the security record, `docs/axKit/security.md`
  (SR-1 to SR-37 under tools-door), with its reason, its cost and the code and tests that hold it. Decided, not
  built (MC-12.3): the gate of layer a judges each call by the seven permissions and their boxes, from the table of
  capabilities, in place of the marks alone; until it is built, the pieces below stand as written.
  - *The gate*: a command marked read or change runs at once; one marked open asks first, as act does
    (`CommandGate.AsksTool`). A command that stays in its window but takes away what no Ctrl+Z brings back is marked
    act, so it asks: axTerminal's Clear transcript (the user's record of what ran); the editors' Undo (the next change,
    a tool's or the user's next key, empties the redo side, and what it took back is gone; Redo stays change); the Undo
    of axList and axPass and the item window's Undo key (an item window has no redo, so a step taken back is gone) and axFile's Undo (the newest file
    operation, which no redo puts back): each question says what it takes back, by the words "Undone:" would say, and
    the Yes compares them; axChatLocal's Stop the reply (as axChatCloud's
    Interrupt); axMedia's Clear queue and Remove (the queue has no undo); axCalc's Answer (it may set a variable, and
    the question names the expression, as a message sent is named); axMCP's Change... on an argument of a tool or a
    prompt (the user's own Call sends it; the question names the argument and the text); and, in a conversation window
    (axChatCloud, axTerminal, axChatLocal, axCalc), each template of Actions, Insert template, which goes into the
    field the user sends next (MC-7.3a); in the editors an inserted template is an edit Ctrl+Z undoes, and stays
    change. So is a command that opens the window's own question whose answers drop or write what the user has, the
    tool's question first and the window's after it: the editors' New (on unsaved changes, Save or Don't save),
    axCalc's Clear variables, axChatLocal's New conversation (on a conversation kept nowhere), and axProcess's Details,
    whose notice offers End process, Start, Stop, Restart, Turn off, Turn on or Remove (2026-12-23); each is act whatever the
    window's state. So is a command that starts a program only to read, since a program start is an act (MC-D7):
    axPass's Refresh (KeePassXC's tool, the master password on
    its input) and axRead's Reload (Windows PowerShell, for a picture's text); so is one that sends a program
    requests only to read, axMCP's Refresh (on a running server's level, the requests for its lists, 2026-12-23);
    and axMCP's Add server, whose form
    adds a server kept in the settings, which no tool's Ctrl+Z takes back (axMCP's Undo is never for axKit Tools); the
    six were found when *The list* was made and decided act on 2026-12-16 (three of them left with their app in 6.1). `CommandMarkTests` pins each, but the Undo of axPass and axFile, which `CommandPayloadTests` holds
    (their rows of what acts on no selection, and the words each takes back). What Ctrl+Z undoes is undone while it is
    among the steps the window keeps: axList keeps every step until the window closes (the maintainer's decision of
    2026-12-16, `StepHistory.NoCap`; it kept the newest 20, and a tool's steps pushed older ones out), so a tool's
    change there is always taken back by Ctrl+Z; an editor keeps its steps up to four million characters of changed text
    (`EditHistory.Limit`), the oldest dropped beyond that. In an editor a tool's unasked edit, like the user's own next
    key, empties the redo side, so what the user had undone and not redone is gone; Ctrl+Z takes back the tool's edit
    alone. A selection and a bookmark count as views here: the selection commands of a window with a selection (Select
    or deselect, Select to here, Select all, Deselect all, AX-8.16) and a conversation window's Bookmark this line mark
    what the window shows and change nothing of it; a selection does change what the user's own next command acts on,
    and each is said, and a tool's run of a command on the selection asks with the selected names (MC-7.3); the same
    Bookmark this line takes a bookmark back. Without a question, and neither a view nor undone by Ctrl+Z, a tool runs these alone,
    each harmless: axPass's
    Lock (the safe way: the database closes, and the user's master password opens it again; the window's undo steps
    go with it, as at every lock), Hide in the hotkey windows
    and axChatCloud's Hide this window (the window goes out of sight; its hotkey or a start shows it again). The
    question of an open names the command, the text it is run with and the app: "Claude
    asks to open with this window's command Go to folder with the text C:\work (Navigation), in axFile." A command
    that takes a path (`Command.TakesPath`: axFile's Go to folder and both Move to folder commands, the only ones)
    judges its text as a path at the question, and its question names, and the command is run with, the path
    as the command resolves it (`ToolPaths.Resolve`: variables expanded, made full against the window's own folder,
    axFile's folder shown), never the text as typed. Every other command runs the tool's text exactly as typed and
    asks by its mark alone (a search for `~` or a heading `../notes` is no path).
  - *The list* (2026-12-16): every command that runs unasked, a row of the command inventory
    (`docs/axKit/window-commands.json`) that axKit Tools may run and that is marked read or change, is judged app by
    app in `docs/axKit/unasked-commands.json`, by its canonical name, with its mark, its kind (view, undo or harmless,
    a closed list) and a reason true of the code; an undo's reason names the limit of the steps its window keeps.
    `tools/AxAutomate/UnaskedCommands` reads it and `tests/AxWorkflow.Tests/UnaskedCommandsTests` fails on a command
    that runs unasked in an app and is not judged there, on an app of an entry where it no longer runs unasked, on a
    mark that differs from the inventory's, and on an entry without its reason or of another kind. The six commands
    found the day the list was made that ran unasked and were none of the three kinds are act since (the gate, above),
    so every command that runs unasked is judged there. The chain from the code to the check: a command's mark is
    written in its window's code, and reaches the inventory only through a window run (the runner's `--inventory
    write`, or a run whose window lists a row otherwise than the inventory, `CommandInventory.Stale`, which fails that
    script); the tests, here and on GitHub at every push, hold the list to the inventory as it is written. A mark
    changed in an app's own folder fails at the push all the same: `CommandMarkTests.An_apps_own_marks_are_the_inventorys`
    holds every label written as a literal beside its mark in `src/<the app's project>` to the app's menu rows in the
    inventory (a command whose label is made at run time, a row of keys alone and a label of two marks passed over; at
    least 200 pairs compared, 230 on 2026-12-16). The same test closes the hole of a menu item no window run ever
    listed (one shown only with an entry, a file or a field in hand, which a `check commands` step at the window's
    opening never sees): a menu item marked read or change in an app's folder, not withheld from axKit Tools, with no
    menu row in the app's inventory fails it, until a script lists the window's commands at the state that shows it
    (found on 2026-12-16: such commands in six apps, each listed and judged since, among them axTemplate's Copy
    its text, which was marked read and wrote the clipboard; it is act and never for axKit Tools). A mark changed in a
    shared piece (`AxKit.Forms`, which serves many
    apps) is not read there: it fails no check at the push, and `release.ps1` refuses while a window changed after its
    last recorded run (`tools/window-passes.ps1`), so the inventory is current, and the check has spoken, at the latest
    before a release.
  - *The catalogue* (2026-12-20, the maintainer: what he can do and what axKit Tools can do kept in parity, catalogued
    and held mechanically, and "very strategic and essential about any operation that is blocked" from the tools):
    every command withheld from axKit Tools says why, from the closed list `AxKit.Core/WithheldReason` (the reasons the
    code gave that day, each member's summary its words: a setting, a menu that reaches past the window, a switch of
    axKit Tools, AI help, the palette, the reports, the agreements, a sensitive app, the clipboard, axTemplate's Put in
    and templates, a secret, Claude Code's permissions, an approval, the user's decision, what a question cannot show
    whole, what is gone for good, the end of a program, and a key with no menu item). `CommandPalette.NeverForAxKitTools`
    takes the reason, and a withheld menu passes it to what is under it (`CommandPalette.WithheldWhy`). Every key with
    no menu item states its kind, `AxKit.Core/KeyKind`: it moves (focus, selection, through a text, a list or a field),
    reads (says something or the edge sound) or acts (changes or opens: a key that opens a notice with a field, Find
    in an item window or axFile's list, acts, 2026-12-21); `AxKitForm.AddKey` takes it first. A command
    that opens a field for a text says of what kind, `AxKit.Core/TextTaken` (a path, a name, a free text; a command's
    `Text`, or `CommandPalette.TakingText` for a menu item; the commands MC-7.9 names and no other). All three are data alone: the gate, the doors and the
    words said to a tool are as they were. Each row of the command inventory carries them (`text`, `withheld`,
    `keyKind`, each only where it holds a word), and `docs/axKit/api.md` shows every command with each door it is
    not reached through and the reason. `CommandMarkTests` holds it: a key with no menu item
    without its kind fails, a key that acts with no menu command of its window that runs the same fails unless it
    stands in `ActsWithoutCommand` with why (a key of a shared piece is judged in each app whose inventory lists it as
    a key alone that acts, by that app's menus, and one app's key it refuses or runs another way stands in
    `ActsWithoutCommandIn` with why), a withholding without a reason of the list fails, a command whose kind of text
    MC-7.9 does not name or a name there with no such command fails, and so does a row of
    the inventory a tool may not run without its reason or a key alone without its kind. The catalogue is part of a
    contract for every command and every door, axKit Tools one of them: what it takes (a choice too, the inventory's
    `choice`), what it gives back beside its words, and the doors it is reached through, each with its reason when not
    (`app-kit.md` AK-2.7, `docs/axKit/api.json`, the page `docs/axKit/api.md`).
  - *The run*: `AxKit.Core/ToolScope`, three states, Outside, Unasked and Allowed, over the flow of the code
    (`AsyncLocal`): set in one place, `AxKitForm.InToolRun`, Unasked for every request of the pipe of axKit Tools
    (`McpChannel`, through `AsToolCall`, the reads included, so that a menu's opening handler that the
    list of commands sets off is the tool's) and Allowed for the user's yes to a question it asked, and cleared when
    the run ends. It goes with the tasks and posts a run starts, and with the window base's timers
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
    is refused with its rule's words (a write through a junction into the settings folder among them, or of CLAUDE.md,
    `.mcp.json` or `.git\config` in a folder Claude Code works in). A file axKit writes for itself at a place it chose there (axChatLocal's models' preset, axMCP's last result,
    the viewer's picture, axRead's reading script, the recordings' folder, the older screenshots of axHelp's deleted after a new
    one, the clipboard's pictures deleted as their window closes or at a window's start) asks the file door alone
    (`ToolDoor.WriteOwnFile`, `ToolDoor.SkipsOwnFile`, a closed list in `ToolDoorTests`). `ToolDoorTests` holds each
    write to a door that names what the write writes, or what its path is made of in its member.
  - *A program's question is the user's*: an answer to what a program under an access layer asks the user (Claude
    Code's permission request, a plan, a question of Claude's own, and the no of an interrupt on one) is refused in
    every run through the tools, allowed or not: "Not done: what a program asks the user is answered by the user,
    never through axKit Tools." (`ToolDoor.QuestionCheck`, at the head of axChatCloud's `StreamAnswer` and
    `StreamAnswered`; and, while Claude Code waits on a question, at the head of
    `SendAnswer`, `SendEscape`, `Interrupt`, `SendInput` and `ClearConversation`.) The program's question counts for the gate as the window asking (`AxKitForm.ProgramAsks`, axChatCloud's:
    a question the model read; axTerminal's: while a command runs, its
    cursor row ends like a question, by the heuristic of AT-5.4's "Asks:", a colon, a question mark, a closing bracket
    or parenthesis, whatever the setting that says it and without its two quiet seconds; a heuristic: a prompt that
    ends otherwise is not seen, a row that only looks like one holds the tools back while it stands, and a shell
    without marks never says that a command runs), so no tool's run goes on under it, and
    axChatCloud's `SendInput` asks the door in that case too; axTerminal's sends ask the gate alone, at the request
    and at the user's Yes, so a line that goes out after the first of several is not asked about again. The tool reads: "The program in this window waits on the user's answer to a question of its own:
    commands run once the user has answered it, and axKit Tools never answer it."
    Asked again on 2026-12-24, after the security review, and kept (bundle SPEC.md AX-11.21, MC-12.5): no permission
    lets a program answer what the program under a window asks the user.
  - *What passes every door*, each with its reason, and nothing else (`ToolDoor.Exceptions`): an item's edit in an item
    window, which Ctrl+Z undoes, and `axkit_task_add`; the log; the log of events; the log of axKit Tools; a window's
    place and size. The item's edit passes the file door alone: in every run through the tools, allowed or not, each
    path it writes, removes or moves, and each of its undo, is judged first as every write's is (`ToolDoor.ItemEdit`,
    from `Changes.Apply` and `Changes.Undo`), so that it never reaches axKit's own folders or any other place below,
    whatever window serves (MC-7.0a).
  - *Settings are the user's*: no kept setting is changed in a run through axKit Tools, asked or not
    (`SettingsFile.Change`, which lets a window's place alone through, compared with the file as the app's own
    sanitizing reads it, so that a retired name the file holds refuses nothing; `AxKitForm.ChangeSettings`; the theme; the app
    keys; Start with Windows; the hotkey; Add axKit to Claude Code; Claude Code's settings): "Not done: settings are
    changed by the user, never through axKit Tools." The Options menu is withheld whole in every window, in the one
    place that withholds the axKit and Window menus (`AxKitForm.PlaceMenuBar`), and so is every toggle (`Toggle`),
    every settings submenu of a program's menu (axChatCloud's Claude Code, AX-9.1: When Claude is done, Questions,
    Background work, Announcements),
    the hotkey's item and Start with Windows, and the commands outside Options that only change a kept setting
    (axFile's Add to or remove from Bookmarks, in Context, axTerminal's Remove a shell, whose removal of the
    shell in use, when the settings refuse it, ends nothing; axMCP's Undo, which changes Your servers, and keeps its
    step when the settings refuse it; axMedia's Faster, Slower and Normal speed, which change the kept speed;
    axChatCloud's Forget this folder's trust, which writes the consent file); axChatLocal's connection pages save through the
    settings door, which refuses in such a run. A window's settings change inside the change itself (`ChangeSettings`, `SettingsChanged`), so
    that a refused change leaves the window as it was and says nothing of its own beside the refusal
    (`SettingsChangeTests`). A file opened or saved in such a run, a folder shown, a
    repository or a database opened joins no recent list, is no window's last one and is not named by Recently closed,
    without a word (`KeepRecent`, `KeepClosed`). Nor
    does any place the user's own hands did not name (`ToolDoor.KeepsRecent`, `namedForTool`): the place a window a run
    through the tools started was started on when the start was given one (a start given none opens the user's own
    remembered folder, which is his), which that window keeps the start's mark for the life of its process
    (`ToolDoor.StartedForTool`; axFile's folder, the editors' and axRead's file, axMedia's paths, axWorkflow's folder,
    axMCP's folder, axChatCloud's and axTerminal's folder); the place such a start hands over to a window of axMedia or axRead that
    the user has open, whose message carries the mark (`HandOver.ForTool`, on the verbs that hand over a place alone:
    play, add and open); and a console window's folder set inside a run, when its program starts there later or the
    window leaves it (`ConsoleForm.FolderNotSetByUser`). Recently closed takes the place a window leaves by that place's
    own mark (`AxKitForm.PathInHandNotNamedByUser`). What the user opens himself afterwards,
    the same folder again included, is remembered as always. axList opened through `axkit_open` on a folder makes it its
    top folder and one of its recent top folders (its TK-4.5a), and on an item's file outside its top folder makes that file's
    folder its top folder, after the user's yes, which is his own work; that top folder is the one Recently closed names as the window closes.
    Decided, not built (bundle SPEC.md AX-11.18, AX-11.23): an app's own settings are changed by a program only under
    Change settings, by the setting's name through the settings store, asking each time, never a permission, a
    setting marked as trust or one that names a server, an address, a program's path or a command line; program
    state a call causes (a recent list, a place remembered) is not written. Until the store is built, settings stay
    the user's alone, as here.
  - *A path a tool gives is asked about every time*: `axkit_open` with a path ("Claude, an AI model, asks to open
    C:\work\notes.md in axDown." before the caution's other sentences, which name who asks again, "Claude can be
    wrong, ...", No first and the default, MC-6.5a), and a command whose text is a
    path. Some are never reached, with no question (`AxKit.Core/ToolPaths`, a closed list tested over a table):
    axKit's own folders (its settings with mcp.json and consent.json, its logs, and `%TEMP%\AxKit`, the files Claude
    Code reads at its start, which name the programs it starts), anything inside a `.claude` or a
    `.git` folder at any depth, anything inside a `.config\git` folder (Git's second place of user settings, which can
    name programs Git runs), a file named `.mcp.json`, `.claude.json`, `.gitconfig` or `.gitmodules`, and a rule
    file of Claude Code (CLAUDE.md, CLAUDE.local.md) in any folder at all (the lock-down, round 2: Claude Code reads
    one in its folder and in the folders below and above it, and a list of Claude's folders would be a capped recent
    list; refused anywhere is the simplest hold). Also a place whose true path Windows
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
    Decided, not built (bundle SPEC.md AX-11.21, AX-11.22): only axKit's own program files are guarded beyond the
    permissions; the files Claude Code obeys and Git's settings, hooks and history become ordinary files under the
    permissions, a loss nothing brings back being the third confirmation, and a list the user keeps for himself, in
    the shape of a `.gitignore`, may come later. Asked again on 2026-12-24, after the security review, and kept, with
    its implication said plainly: a program that may write files through axKit can then change what Claude Code,
    Git, a shell or the screen reader runs at its next start. Until the gate is built the list above stands, those
    files in it.
  - *The judgement of a place* (`ToolPaths.Judge`, the one function every check calls): a path is made full and must then have one of two shapes, a drive's (`C:\...`) or a share's
    (`\\host\share\...`); every other shape (a device, `\??\`, a volume's name, a prefix not known) is refused, and an
    alternate data stream (`notes.md::$DATA`) too. A share, and a mapped drive of the network, is refused in every
    run through the tools: "a network path, which axKit Tools never open; open it yourself"; the user's own work
    opens it. The rules then judge the path as given, the path its links lead to, and the place Windows
    names for the opened handle (`GetFinalPathNameByHandleW`, which a short 8.3 name, a junction through a junction
    or a hard link's other name cannot hide); a place not made yet is judged by its nearest existing parent's place
    with the rest added, and only "not found" walks up so. A link's own target is read and judged before anything it
    names is opened (`ToolPaths.LinkLeadsTo`), so that a link to a share is refused without a word to the share. The
    window between the judgement and the open: none for an open in the same call (a folder listed, a file read or
    written right after its check); for an app started on a path, the started window judges its paths once more as
    it starts (`ToolDoor.JudgedAgainAtStart`, from the variable `AXKIT_TOOL_START` that a start in a run through the
    tools sets and the new process clears, so that nothing it starts in turn inherits it, and keeps as its mark) and ends with a line in its
    log when one is refused. axFile's Compress to zip judges every file it reads, and Extract here every entry's
    destination, before anything is written. It is asked by every open of a run through the tools, allowed or not (`ToolDoor.PathCheck`,
    at the shared places: an app started on a path, `WindowMenu.StartKept` through `ToolDoor.AppStart`, which covers
    axFile's Preview, Open with axKit apps, Play folder and a new window; a folder shown or read in axFile, which
    covers Enter, Right, Go to folder, Open recent folder, the Bookmarks and Up; axTerminal's and axChatCloud's Open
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
    access layer. Decided, not built (bundle SPEC.md AX-11.18): opening another axKit window is Send to my
    apps, the opened window judging what arrives by its own permissions; every start of a program asks under Run
    commands, an access layer on the user's own folder among them; and no program starts a protected app or hands
    it a file, as today (SR-5).
- MC-7.0a **A window on axKit's own folders serves no tool**: a window that holds a file or folder in axKit's own
  folders (the judgement's first rule, `ToolDoor.IsAxKitPlace`) answers nothing through axKit Tools, whatever its
  app's switches say: an axList window on the saved reports (Help, Your reports opens one on
  `%APPDATA%\AxKit\reports`), an editor on a settings file the user opened himself (Options, Open settings file; the
  theme's and the app keys' files), axFile in one of those folders, axTerminal in one as far as its prompt tells.
  What a window holds is the path its title names (`AxKitForm.SetTitle` and, for a title the app fixes such as
  axChatCloud's `--title`, `SetFixedTitle`: every title with a path goes through them, `AxKitWindows.PlaceOf`), and for
  axList its top folder and its project folders as well: the top shown, the user's own, the top a search shown was
  started from, and every project folder whose items it gathers (`PlacesHeld`); for axTerminal the path is the folder its prompt tells (the start folder until a
  prompt tells one), so a shell that tells no folder is held at the folder it last told. The window keeps those paths
  as one list of strings, set on its own thread as they change; the pipe judges that list on its own thread at each
  request, the broker's `hello` too, with every link followed (`ToolDoor.IsAxKitPlace`, so that nothing is asked of a
  disk on the window's thread, bundle rule 3), and hands the verdict to the window. A window on such a place is refused
  there and then: it is left out of `axkit_windows`, and every request gets "axKit Tools never reach this axList
  window: it holds a file or folder in axKit's own folders, where its settings, its consent and its logs are."
  (`McpRun.OnAxKitPlace`, the decision `McpRun.PlaceRefusal`; the place itself is not named, and the log of axKit
  Tools writes the refusal as a closed door). The verbs ask the same refusal again on the window's thread, in the one
  place a sensitive window's closed door is asked (`AxKitForm.ClosedRefusal`; the gate's condition 6 for a run), from
  the pipe's verdict when the places are still those it judged, else from the paths as written
  (`ToolDoor.IsAxKitPlaceAsWritten`, nothing asked of the disk). A refused request is returned to the program as its
  error; nothing is said in the window. The title says "(axKit Tools: none)" while a path the window holds is in
  axKit's own folders as written, whatever the app's switches say (AX-9.6), and says the switches again when it
  leaves. What the window says on a place that is in those folders as written is never kept for a program: from the
  moment a path as written is in them nothing it says is recorded, and what was recorded before is dropped. A place
  reached through a link (a junction or a symbolic link into those folders) is not seen as written: the title says
  the switches there and what the window says is kept until the next request, which the pipe refuses for its place,
  and that refusal drops what was kept and records nothing until a request is answered again (SR-34's rule, as for a
  closed door). A request the pipe judged before the window came to such a place, and answers after it, can hand
  over what was said there in that moment. It is asked at each request, since a window's place changes as the user works (an editor's Open, axFile's Enter); a read
  answered before the window came to the place is not taken back. A place the user himself opened through a share of
  this computer (a network path) or under a second name of a file (a hard link) is judged by those rules, not as
  axKit's own folder: such a window serves the tools as any window does, while every read and write a tool asks
  through it judges every rule (MC-7.0). The typed tools over axList's lists find no list in those folders either
  (MC-8.2), and an item's edit in any run through the tools is judged by every rule of MC-7.0 and refused there
  (`ToolDoor.ItemEdit`, above: a write, a move in or out, and an undo). So the reports, their kinds and statuses, and
  an Undo that would bring an archived report back, are neither read through the window that shows them nor changed
  through the tools; what is left is named above (a share or a hard link the user opened, axTerminal's screen, a read
  answered before). Why the gate and not a pipe that stops: a standard window's pipe runs from its first showing, its
  place changes while it runs, and the one check every verb already asks holds that at the moment of each request.
- MC-7.1 **The tool** `axkit_window_run`: a window's id from `axkit_windows`, a command's label as
  `axkit_window_commands` lists it (and the palette shows it; the letter's marker, the trailing dots and case do not
  matter), and, where two commands share a label (Heading under Next and under Previous), `menu`, the menus that hold
  it as `axkit_window_commands` lists them ("Navigate, Next"). The name may also be the whole
  line as the palette lists it without its key, the label and its menus ("Heading, Navigate, Next"), with no `menu`:
  the command is found by the bundle's one resolver of command names (`CommandNames`, docs/axKit/user-workflows.md
  WF-1); a label always wins over a line, so every label is found as a label, and every refusal keeps its
  words, but one: commands that share their label and their menus too (axList's "Not set" items) are refused with
  their menus and the words that neither the name nor the menu tells them apart, not with "give the menu too" (the
  maintainer's decision of 2026-11-25, WF-1.5). Both tools read the command palette's entries (app-kit AK-2.5, the
  user's rule of one source), every menu item the palette would offer at that moment (its
  menus refreshed and its recent lists filled as on opening, the item and every menu over it available and enabled):
  the commands, the settings with their checked state, the recent files and windows; an item's mark is its command's,
  change for a setting, open for a recent file or window, read for an item that only says something, and act for an
  item that states none, which asks the user (MC-7.3). The switches of axKit Tools themselves and AI help's switch and folders
  are never listed (AK-2.6, exception 3), nor the command palette
  itself, the axKit menu and the Window menu, each withheld whole where the menu bar is made
  (`CommandPalette.NeverForAxKitTools` in `AxKitForm.PlaceMenuBar` and the Help menu): the palette's Run, pressed by the
  fill of a run's text (MC-7.9), would click any item as the palette's own, a switch of axKit Tools among them; the
  two menus open other apps, activate and close other windows and set the actions for all apps. A tool reaches
  the other apps through `axkit_windows` and `axkit_open` alone. Whatever a run sets off is asked at the gate with
  the tool's origin too (`AxKitForm.InToolRun`, `McpRun.SecondCommandRefusal`; the mark holds for the run's own thread
  and time, so a click posted, timed or awaited from inside a run takes the runner at the call and carries it, as the
  palette's Run does, so that its posted click never runs as nobody's): a command a run's click or the answer of the
  notice it opened chooses in its turn runs only where the gate would run it for the tool without a question, and is
  otherwise refused, "<command> not run: it was chosen inside an AI assistant's run, and it is never run through
  axKit Tools" for a withheld one, "<command> not run: it was chosen inside an AI assistant's run, and it acts outside
  the window, which only you choose" for an act one (`McpRun.SecondCommand`); the palette opened inside a run is refused,
  "Command palette not opened: it is never opened through axKit Tools" (`McpRun.PaletteNotForTools`). A key with no menu item is not
  listed. It runs on the window's thread as its menu item would (`PerformClick`), posted so that the
  answer never waits on a command that shows a Windows dialog; the answer, after the window has been quiet for 0.7 s
  or at most 2.5 s, gives the label the window matched (`command`, whatever came of it: the log
  names the command by it, MC-6.6), what ran (`ran`, only for a command the window took up and ran; `notRun` with the reason when
  a notice, a dialog, the switch or a disabled item stopped it in between; `unknown` when the window had not taken it up
  yet), what the window said meanwhile (as `axkit_window_said` reads it), the notice it
  now shows the user with its text, or that a Windows dialog waits for the user. The window's pipe answers it as
  every request (MC-6.3); the broker waits up to 25 s for it. A run whose command the window had posted, or asked the
  user about, and whose window then did not answer in time is answered with its label and `unknown`, or `asked`,
  never as nothing done; one whose window's answer comes after the broker's 25 s is answered not known by the broker
  (MC-6.3).
- MC-7.2 **The switch**: the app's control, axKit menu, axKit Tools, **axKit Tools can control this app** (C), off by
  default, checked while on, one per standard app, kept beside its read in `mcp.json` (`"control"`; plain data,
  MC-6.1); a sensitive window's is the door's Read and control (MC-4.6). Control implies read: turning it on while
  read is off asks the read notice first, whose Turn on opens both; turning read off turns control off with it.
  Turning it on or off while read is on is said at once ("axCalc, axKit Tools: read and control", "axCalc, axKit
  Tools: read"). Off, the tool answers "axKit Tools cannot control axCalc: axKit menu, axKit Tools, axKit Tools
  can control this app." (`McpRun.ControlOff`), for a sensitive app "axKit Tools cannot control axClipboard, a sensitive
  app: only the user opens it for control, in its window: Session, Close this window to axKit Tools, then Session,
  Open this window to axKit Tools, Read and control."; a run asked of the user whose app's control went off
  before the yes says "axKit Tools can no longer control this app". The app's read (MC-6.1) applies first, as for
  every tool. The switch is an item of the bundle's menu, withheld from the tools, so that no program can run it, nor
  any switch of axKit Tools. Decided, not built (bundle SPEC.md AX-11.18, MC-12.2): what control allows is spread
  over Edit here, Move my focus, Send to my apps and Run commands, with their boxes, by the table of capabilities;
  no program changes a switch. Until then this switch stands.
- MC-7.3 **What it never does** (decided, not built, MC-12.4: a call past the window's permissions raises
  the alert of bundle SPEC.md AX-11.19, four answers for the one command, starting on a deny and keeping the guards
  of this section; until then this section stands, and that no program answers a program's question stands after it too, MC-12.5): it never answers a question for the user. While the window shows a notice (a
  question, an error, the palette) or a Windows dialog, every run is refused ("The window shows the user a
  notice, <title>: commands run once the user has answered it, and axKit Tools never answer it"), and so while the list of an act command's question (below) waits for the user's answer, over the window or in its place at the bottom, which the gate takes for a notice, so that no further run goes on in the window under the question (`AxKitForm.McpGateState`; "The window asks the user about a command an AI assistant asked to run: commands run once the user has answered it, and axKit Tools never answer it", `McpRun.RequestWaits`; axChatCloud's own line of offers, which shows such a request in its control area by its own code, reports its list the same way, `AxKitForm.OfferedRequestShownIn`), and while the window's key test runs (bundle AX-8.12: the user is trying keys and nothing is carried out, "The window is in its key test: ... Commands run once the user has ended it"; Test a key itself is act, so it is asked of the user); a command that asks
  (delete, discard, close with changes, New folder's name) shows its question as for the user and the answer says the
  window asks it. A command marked **act** (app-kit's mark, MC-3.1: it deletes, moves, sends, starts or ends
  something outside the window, or inside it takes away what no Ctrl+Z brings back or fills what the user sends
  next, MC-7.0) is asked of the user first, in the window (the user's decision of 2026-11-13). It is a
  list answered with the arrows, so that Tab keeps its one meaning,
  the move between a window's sections: the chime of the kind `ai-asks-to-run` (`Sounds.Offer`), then the user's word,
  "Attention" by default, said just before the focus reaches the list and raised as the same kind, both through the
  window base's one place of the attention requests (docs/axKit/SPEC.md AX-6.4 and AX-9.1, the
  maintainer's answer of 2026-12-20: "Every arriving list"), a name that starts with "Automation request", the kind's
  word of every list that offers to run something for the user (`McpRun.Label`, `QuestionOpening.AutomationKind`;
  the maintainer, 2026-12-20: "things that you will run should be called automation requests"), never "Permission
  request", which is a program's request to use a tool,
  and names who asks, the command with its menus, what it would act on and that an AI asks ("Automation request: it
  acts outside this window. Claude asks to run this window's command Open (Operations) on report.pdf in files. Asked
  by Claude, an AI: read the explanation before you allow it"), and three answers: **Explain this command**, where the list starts, which opens
  a text with one button ("Automation request: about this window command": the caution first, the command, what it would
  act on, what an act may do, what the answers do) and comes back to the list; **Yes, run it**; **No, do not run
  it**, which is Escape too. As every list that arrived by itself, it answers at the second Enter: the first charges
  the answer the focus is on and says "Enter again answers:" with it, and Shift+Enter or Ctrl+Enter answers at once,
  and its Escape is No at the second press, the first saying "Escape again leaves: answers No", or at once with
  Shift+Escape (docs/axKit/SPEC.md AX-6.4); so does a list that a command run through axKit Tools opened. The door's question,
  opened by the user's own command, answers at the first Enter. No typed character answers the list: every character typed in it but Space, an answer's
  number included, reads the list's name again (the question, never what a run would send) and moves nothing, as the
  door's question does (`ControlArea.ShowList`'s `typed`; axChatCloud's line of offers the same), so that a 2 typed for
  the line the user was writing never moves it to Yes; the notice form below has buttons without letters. The caution's words are `AiCaution.RunAsked`, `AiCaution.Request` and
  `AiCaution.RunWhy`, and no others: who asks, that the request can be wrong, that axKit has checked none of it,
  that an AI can ask axKit to run a command because its own permission or safety checks refused the same thing, to
  allow it with care and only knowing what the command will do, that allowing it is the user's own act, and that
  axKit does not know why it is asked; where the question is a notice, the notice's text holds `AiCaution.Request`
  too. Where the list shows: a window with a section worth keeping in view shows it at the
  bottom, the section still there to read (axChatCloud and axTerminal in the message field's place, with the
  conversation above, and behind a message being typed there it waits for the user's Enter, MC-7.3b; the editors
  under the text; in axChatCloud it joins the window's line of offers, without
  waiting for Claude's turn to end, since nothing is sent to Claude Code); every other window shows the same list over
  the whole window, its sections hidden as for a notice (`AxKitForm.ShowOfferedRequest`). While axTerminal's screen
  view of a full-screen program shows (docs/axTerminal/SPEC.md AT-9.11), its field's place is hidden behind the
  screen: the request is held, said once with the question's name and "The question shows when edit leaves the whole
  screen" (again when the window comes to the front, if it was behind), and shown as any other once the program has
  left the screen and the user has paused (MC-7.8), its name, text and explanation then ending with "Asked while edit
  held the screen"; held, it counts as the question that waits (`AxKitForm.OfferedRequestHeld`): every further request
  that would run, ask or move anything, `axkit_window_field` included (MC-7.10), is refused with
  `McpRun.RequestWaits`, while the reads are answered; and the tool's answer is the same "The window asks the user
  whether to run ...". Only when that place is
  taken (a Go to line field, a list of the window's own, three offers waiting) is it a notice, "Automation request: Claude
  asks to run Open", of the kind `ai-asks-to-run` (`Notice.Kind`), with the same chime and the user's word before it,
  raised by the window base's one place of the attention requests as the list's are (`RequestSound`, `RequestWord`;
  docs/axKit/SPEC.md AX-6.4), and the buttons **Yes, run it** and **No, do not run it**, the default. In
  that notice form the two buttons carry no letter (`McpRun.YesButton`, `McpRun.NoButton`; the question that names what
  a run would send is the same notice): after the notice's hold it is answered by Enter or Space on a button, Enter on
  its text and Escape being No, and no typed character, a letter with Alt or without included, presses either button
  (`OverlayPanelHoldTests`). So does every notice whose answer lets what a program asked through axKit Tools happen:
  `axkit_open`'s "Open axList?" (**No**, the default, and **Open**: `McpRun.NotOpenButton`, `McpRun.OpenButton`,
  MC-6.5a) and the report form with an AI assistant's draft, whose **Send** carries no letter
  (`McpReport.DraftSendButton`; the user's own form keeps Alt+S). The window flashes on the taskbar when it is not in front. **Yes, run it** runs it once (the switch is read first, and
  the target, what it would send and the path are compared after it, with nothing awaited between the comparison and
  the run; and only
  while the switch, read again off the window's thread, is still on, the item still available and the window's
  selection still the one the question named; otherwise "<command> not run: <reason>" is said, "Open not run: the
  selection changed" for the last; what is compared is the selection's identity, never the few words the question
  shows: axFile's folder and the entries' full paths, the item apps' level (the status bar's place; axList's by its state, which a look ending during the question never changes) and the row's key (an item's file),
  and, with none in hand, the focused control as every other window's; the Yes
  compares after the question has given the focus back to the control it was asked from, so that the same control is read; the assistant's choice of
  2026-11-11, for the user to confirm, since two folders named alike would make two selections one); after a Deny the window refuses an act's run without asking for a minute,
  per window and whichever client asks (the broker never learns of the user's Deny, since its
  answer is that the user is asked). The minute covers three questions: the question for a command, `axkit_open`'s
  "Open axList?" (MC-6.5a) and the report form with an AI assistant's draft (MC-9.11); the No of each, or the form's
  Cancel, starts it, and inside it none of the three is put before the user (`AxKitForm.McpQuestionDenied`,
  `McpQuestionRefusal`), axChatCloud's requests that wait in its own line included, which it drops unasked with a
  line in the conversation, "A command an AI assistant asked to run is dropped, and nothing of it ran." followed by
  the minute's words (`McpTools.DroppedInMinute`, `AxKitForm.McpDeniedLately`). The tool's answer says "The window asks the user whether to run Delete". No key
  tool exists, so only the user's own key answers. What a command would act on is the window's own description of its
  selection (`AxKitForm.McpTarget`, compared whole; the list's name and the notice show at most 200 characters and,
  where they cut words that list several things, how many more there are, "... and 35 more, 40 in all"; the
  explanation gives it whole, `McpRun.TargetWhole`: the words whole, then the selected things each whole on a line of
  its own under "The 3 selected, one a line:", `RunTarget.Names`, then axFile's folder by its full path, "In the folder
  C:\work\files", `RunTarget.Folder`; the notice, whose first sentence cuts a long target, gives the same under "What it
  would act on, whole:"): axFile's selected
  entries, or the current one, in the folder shown ("a.txt and b.txt in files"), axOpen's selected program, axProcess's selected process with its ID, service or startup program,
  the item apps' row you are on and, while rows are selected, their count
  ("Fix the tap, and 3 selected"); any other window gives the focused control's
  name and, for a list, its selected item; nothing selected leaves the words out. A command that acts on no selection
  (the Undo of axPass and axList, which undoes the last step wherever it was, axFile's Undo, which takes back the
  newest file operation, and axMedia's Clear queue, which empties the whole queue; `CommandPalette.ActsOnNoSelection`)
  names no target in
  its question, and its Yes is never refused because the selection moved.
- MC-7.4 **A sensitive window only while its door is open** (axClipboard, axPass and axChatLocal, MC-4.6): while closed, their windows serve no pipe (MC-6.2), so they are not reachable at all; should a request reach
  one all the same, the window refuses with "axKit Tools are closed for axPass, a sensitive app: only the user opens
  it, in its window: Session, Open this window to axKit Tools." (`McpRun.Closed`; the gate's condition 6,
  command-language.md). Every request asks the door again on the window's thread, the reads included, at the top of
  `McpChannel.Execute`, so that a read waiting for the thread while the door closed
  is refused; so do an app asked for and an app started
  (`AxKitForm.McpAskToOpen`, `McpStartApp`), and the second half of a run's answer, which asks it in the same call on
  the window's thread (`McpAfterRun`). When the door closed while the answer listened (a tool's run of axClipboard's Hide
  closes it every time), the answer keeps the command and what came of it (`ran`, `notRun` or `unknown`), gives the
  refusal as `closed`, not as an error, and leaves out everything of the window, what it said, its notice and its
  text, a Windows dialog, so that the log of axKit Tools writes "done: ran Hide" and not "refused or failed" (`McpRun.RunAnswer`); a sensitive window that closed while the answer listened gives nothing
  it said (`McpRun.GoneAnswer`). The posted halves of a run, the click and the user's Yes, ask the door first too
  (`AxKitForm.WhyNotRunForMcp`). Opened to Read, a run is refused as control off (MC-7.2); opened to Read and control, a command runs as
  in a standard window. Decided, not built (bundle SPEC.md AX-11.25, MC-12.6): a protected app (the
  table of trust, `docs/axKit/trust.json`) answers no program and is on no list, and this door goes with the gate of layer a; until then this section
  stands.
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
- MC-5.1 Every command an AI assistant runs is said in the window it acts on, whatever its mark, a read or an open as well
  as a change or an act: "Claude ran Say the status" (`AxKitForm.RunForMcp` asks no mark; MC-7.5 has the words).
- MC-7.5a **Said where the user is, or not done** (the lock-down, round 2, point 2; the coordinator's decision, which
  the maintainer can turn back): a run through axKit Tools of a command that is not marked read, in a window that is not
  in front, is said in the axKit window that is in front, through a window message of the kind a hand-over uses
  (`AppMessage.Said`, which every window takes in the base and says without interrupting, and which never brings a
  window to the front): "axKit Tools: axTerminal, work: Bookmark this line, run by Claude" (the app, what the window
  holds open, the first part of its title, the command, who ran it; `McpRun.HeardInFront`), just before the command
  runs. A sensitive app's window is named by its app alone, who ran it is "an AI assistant", and an entry of a list
  of the user's things is named by its number under its menus (MC-4.6): "axKit Tools: axChatLocal: Session, Saved
  connections, entry 1, run by an AI assistant". The words "axKit Tools: " are put first by the window that says it, never by the sender
  (`McpRun.SaidInFront`), because any program running as the user can send the message, and
  what it sends is then still heard as a line of axKit Tools, not as the window's own words. When no axKit window is
  in front (another program, the desktop), the run is not done, and the tool reads: "Not done: no axKit window is in
  front, so the user would not hear it." Where it is heard is asked again inside the run, just before the command:
  the user may have gone to another program since the request, and the axKit
  window in front must take the words (a window that is hung or gone does not); otherwise the run is not done and
  the tool reads "Bookmark this line did not run: no axKit window in front took the words that say it, so the user
  would not have heard it." The same holds for every typed tool that changes something, said with its own words ("Add an item",
  "Draft a report", "Move to the field Search"): `axkit_task_add` and the other typed tools of an app when they
  change, `axkit_window_field` and `axkit_draft_report`; when the axKit window in front did not take the words, the
  tool reads "Not done: the axKit window in front did not take the words that say it, so the user would not hear
  it." A read is answered whatever window is in front, and a command that asks is asked in its own window (the chime
  and the taskbar's flash). What it costs: an assistant that works from a plain terminal, or from any program that is not an
  axKit window, has every change refused while that program is in front, a typed tool's add, a field's focus and a
  drafted report included; it works from axChatCloud, or while the user sits in any axKit window. The window in front
  is Windows' foreground window (`BundleWindows.InFront`); on a test run's hidden desktop, which has none of its own,
  the run's window highest in Z order stands for it, in a test run only (`tests/scripts/mcp/14-said-in-front.txt`).
- MC-7.3a **The question shows what will happen** (the lock-down, round 2, point 1): a command that sends text or a
  key to a program, or puts a line into the field the user sends next, declares what it sends where it is made
  (`Command.Payload`, `CommandPalette.Carrying`, a `RunPayload`: the words heard and the raw text that goes), read
  when the question is asked. A text always says its count of lines first, so that no text can read like another:
  "1 line: git status", "2 lines, line 1: git status; line 2: exit", an empty line of several "line 2 empty", and a
  line's own "; line " written with its semicolon spelled out, so that it never reads as the break before the next
  line. What an empty field sends is said as the window's own send judges it. In axTerminal, the one window whose
  send writes Enter alone for a field of blanks alone (a tab or a no-break space too, `ShellTexts.FieldSends`, the
  one judgement of the send and its question), "an empty line, Enter alone, which runs or answers whatever the
  program's line holds now" (`McpRun.EmptyLine`), since the program under the window takes Enter alone as the running
  of what stands on its line or as the answer to what it asks there. axChatCloud's Send message, axChatLocal's Send
  the message and axCalc's Answer send nothing from a field of blanks alone, and say "nothing: the field holds no
  text" (`McpRun.SentOrNothing`); axClipboard's Paste of an empty clip, which axClipboard never keeps, would say "nothing: the
  clip is empty". It is: the field's exact text for
  axChatCloud's Send message, axTerminal's Send without recording and axChatLocal's Send the message; the key for
  axTerminal's Interrupt, Send Escape and Send key items; for axChatCloud's Interrupt and Next permission mode the
  request that goes over Claude Code's stream, the next mode named in Claude Code's words ("a request that moves
  Claude Code to its next permission mode, accept edits on"); the slash command of
  Choose the model and Choose the effort, and axChatCloud's Clear the conversation, "1 line: /clear" (act, asked
  first: what the conversation loses no Ctrl+Z brings back; sent at the end of the turn that runs, axChatCloud's SPEC.md
  FR-2.13; the window's own command is the one way a tool clears the conversation, there is no tool of its own); the tool and every argument, as the JSON that goes, for axMCP's Call; for
  axClipboard's Paste the window that takes it and the clip whole, "the key Ctrl+V into the window work - PowerShell, of
  pwsh, after the clip is put on the clipboard; the clip, 2 lines, ..." (the window first, named by its title and
  program as Windows gives them when the question is asked; "nothing to a program, since none was in front" when
  none was); and for Quote this line, Copy this line into the command field and
  Take this line's expression into the field, which are act, "nothing yet; it puts the line into the field, which then
  holds what your next Enter sends:" and the field as that command would make it, from the line the view hands on
  whole, a line a reading break split included (`TranscriptView.ChosenLine`, `ConversationForm.FieldWithChosenLine`,
  which the command itself fills the field with); and for a template of Actions, Insert template in a conversation
  window (axChatCloud, axTerminal, axChatLocal, axCalc), act as well, "nothing yet; it puts the template into the
  field, which then holds what your next Enter sends:" and the field as the template put in at its selection would make
  it (`McpRun.PutTemplateInField`, `AxKitForm.TemplatePayload`, by the same method the insert uses and the splice
  `TextTemplate.Into`, the payload and the insert asking the field the same, `TemplateFieldNow`); a run through axKit
  Tools there, asked or not, reads no clipboard, so a template's place for the clipboard stays empty and the words say
  so right after "the field", before its text, so that a name cut short keeps them: "(the clipboard's place left
  empty: axKit Tools read no clipboard)"; where the field stays empty (a template that is the clipboard's place
  alone, into an empty field), the empty line's words come first and the clipboard's after them, so that the name
  cut short has whole what the next Enter does and the explanation has both; and it puts in the text the question
  showed, the template's file not read again. For axCalc's Answer, the field's exact text, as a message sent. For the Undo of axList, axPass and axFile,
  "nothing; it takes back:" and the step's own words (axFile's: the newest operation's, "Renamed notes.md to
  todo.md"), as "Undone:" would say them ("nothing: there is no step to take back" without one; `McpRun.TakesBack`),
  compared at the Yes. For axMCP's Change... on an argument, "nothing to the server
  now; it sets the argument query of search, which your next Call sends", the argument's key compared at the Yes; the
  text it is set to is the run's own, given whole in the explanation. The
  question's name says "It sends: ..." before the caution, shortened as a name is; the text read in full (F7) gives
  it whole under "It sends:", and the explanation under "# What it sends". At the user's Yes it is read again and its
  raw text compared, whatever the words (for axClipboard's Paste the window's handle and the clip), and a payload that
  changed meanwhile is not sent: "Send message not run: what it would send changed". Every question about a tool's
  own run, with a payload or without, its explanation and a notice in its place, are the user's alone
  (`OfferedRequest.NotForAxKitTools`; the tool knows what it asked): a program reads
  the list by its name without the payload (`ToolName`), and nothing of it in the window's text or what it said; the
  question of `axkit_open` too. The window's recent actions keep that name without the payload in every window
  (`McpRun.QuestionRecorded`), since they go to AI help and into the fuller report, and a
  payload may be the user's own typing. A command a path is given to shows the full path (MC-7.0); a command on a row
  names the row (the selection, MC-7.3). Where a question cannot show what goes, the command is never for the tools
  (`CommandPalette.NeverForAxKitTools`): axTemplate's Put in and Put in with that program's selection (the filled
  template, the clipboard's text and the other program's selection, read after the launcher hides), axFile's Paste
  and the text editor's Paste (the clipboard's files or text), axWorkflow's Run (a workflow's run steps) and axPass's
  Open URL (the entry's address, to the browser). `CommandPayloadTests` reads every act command of every source and
  fails for one that declares no payload, is not withheld from the tools, and is not named, with its reason, in its
  list of those that send nothing the question does not show.
- MC-7.3b **A request waits behind the message being typed** (the maintainer, 2026-12-20, "Keep in 6.1": the same
  waiting question as Claude's in axChatCloud, its SPEC.md D33, Arrival). In a conversation window whose field holds a message or a command (axTerminal,
  axChatLocal, axChatCloud; not axCalc, whose expression is what Answer works on and may have been put there by the
  assistant itself: its requests are shown at once, `ConversationForm.RequestsWaitBehindField`), when the list of MC-7.3 would take the field's place
  while the window is the axKit window in front, its field has the focus and holds more than blanks, it is not shown:
  the field keeps its text, its caret and the focus, and the request's sound (`ai-asks-to-run`) and one sentence,
  "Automation request waiting", are heard, never interrupting, without the user's word, since nothing arrived in front
  of him; nothing of the command, a path or what it would send. **Enter** (or Ctrl+Enter) in the field shows it and
  sends nothing, no message, no command, no line to a shell: the press is consumed whole. axChatCloud's Claude's
  question again (F7, Ctrl+Q) shows it too, after a question of Claude's that waits, which comes first; axTerminal and
  axChatLocal have no key that reads what waits again, and Enter is their way. Shown so, it is the same list, held,
  starting on Explain this command, its caution heard whole, its first Enter charging the answer as every list an AI
  made appear (docs/axKit/SPEC.md AX-6.4), without its sound and without the user's word. **Nothing is owed a send**,
  unlike Claude's questions in axChatCloud: after the user's answer the text is in the field as he left it, the focus
  back there, and nothing is sent by itself; a typed line in axTerminal is a command of a shell, and nothing runs after
  an answer that the user did not send himself (root rule 11, axChatCloud FR-2.10). While it waits it is the question
  that waits to the gate, as AT-9.11's held request is (`AxKitForm.OfferedRequestHeld`): every further run, question or
  move of a field is refused with `McpRun.RequestWaits`, so no second request is shown or queued in front of it, while
  the reads are answered. The tool's answer was given when it asked ("The window asks the user whether to run ...;
  axkit_window_said tells what came of it"), so no time limit of the call passes while the user types on; a request has
  no time of its own, and an assistant cannot take one back. It ends unasked and without a sound when the window's program stops (axChatCloud's run of Claude Code, with the line "A command an AI assistant
  asked to run was not answered when Claude stopped"), when a sensitive window's door closes (MC-4.6; a request that is shown stays there, and the door is asked
  again at its Yes), and with the window; the log ("Request flow: ") and the recent actions keep its kind and the event, never its text. An empty
  field, another control active, a window behind as it comes: shown at once, as before. Once it waits it waits for
  the user's Enter or key, also when the field is emptied meanwhile (his own Send from the menu, his text deleted):
  nothing shows it by itself then; in axChatCloud a message owed a send by a question of Claude's is kept unsent
  while a request waits ("Message not sent, still in the field"), so that the request is never left behind a field
  a send emptied; MC-7.8's refusal within 3 s of the user's
  input stands in front of all of this. No setting: axChatCloud's Questions wait while I type governs Claude's
  questions alone. The rule is `AxKit.Core/Mcp/RequestWait`, told the facts by `ConversationForm`
  (`RequestTakenToWait`, `ShowWaitingRequest`, `EndRequestWait`).
- MC-7.6 **What a client can reach**: nothing it could not already read. The tool goes through the same pipe and the same
  first switch as the reads; a window id is a pipe's random part; a window of another user or of a test run is never
  asked (MC-6.2). The broker checks the switch for its answer's words, and
  the window's process checks it again from the setting's file at every run (on the pipe's thread, so that the window's
  thread never waits on the file, bundle rule 3), which is the check that counts. A command that would bring into a
  window what the tools could not read before (axRead's Read the clipboard's picture) is marked act, so it runs only
  on the user's Run (MC-D7).
- MC-7.8 **Never under the user's hands**: a command runs as its key would, so it may move the caret or the focus
  (Navigate's jumps, Message field, Find). While the window is in front and the user pressed a key or moved the mouse
  within the last 3 seconds (`GetLastInputInfo`), every run is refused: "The user is working in this window right
  now ...; try again in a moment" (`McpRun.IsUserBusy`), and checked again as the posted run is taken up, when it
  ends in `notRun` "the user was working in the window" (`McpRun.UserWasBusy`; nothing ran, so a client may ask
  again). A window behind is never typed in, so it runs there, heard as
  MC-7.5 says. The user's own Run of an act command is not held to it, since that Run is the key just pressed.
  These refusals, and the minute's (MC-7.3), tell the calling program why it waits: that the user pressed a key or
  moved the mouse in that window a moment ago, or that a program's request was declined there within the minute.
  That is kept so that an assistant waits and does not ask again at once; nothing of what the user typed, and not
  which request was declined, is in the words.
- MC-7.9 **A command with its text** (the maintainer's ask of 2026-11-23: what the menu can do, an AI assistant can
  do too): `axkit_window_run` takes an optional `text`, one line of at most 1000 characters (`McpRun.TextRefusal`), for
  a command that asks for one (Find, Find first, Go to line, a filter, a name). The command runs as it does without one; the field
  it then opens, a notice's field or a field in the window's control area, gets the text and its main button or Enter
  is pressed, as the user would (`AxKitForm.FillForMcp`). Only a field the run's own click opened is filled: a field
  that was already asking the user something (axChatCloud's question) never is, and a notice only when it is the very
  notice the click showed, recorded as it was shown, on the pass after the posted messages too (`Notice.ShownForRun`: never another notice
  that stands on that pass, nor one that was not shown before the click, which could be one that came by itself in
  between); a control area's field that a command opens a moment later is filled on that pass. No run starts while a notice is
  open. The fill and its press are inside the tool's run (`AxKitForm.InToolRun`), so that a command the answer
  chooses is asked at the gate as the tool's (MC-7.1); the notices a fill answers are each a field of the command the
  tool named, whose answer completes that command and chooses no other (each checked in the code: Find and Find first, axList's Find in every list, axList's Query this list, a filter, the editors' Go to line in their
  control area, Go to time, an item's title or field, a new folder, list, smart list, item, entry or group; those that
  take a path: axFile's Go to folder (since 2026-12-20 the window's address field, no
  notice: the text is typed there after Go to folder's own click, `FillOwnFieldForRun`) and Move to folder, axList's Add a project folder,
  each judged as MC-7.0 says, the text made the path the command opens (a
  name in Go to folder is the folder shown's) and refused where it opens, and the path, not the text, filled after the
  user's yes;
  those that set a kept setting: axChatCloud's words that keep a reply line silent, the name of axFile's Add a program,
  the word said before a question, and a hotkey's capture, which a typed text never sets. Not among them: AI help's question, in the axKit menu, which
  is withheld whole, and axMCP's address of a resource to read, asked by Enter, a key with no menu item; nor a form
  (MC-7.10: axList's New list from a template, its Change... and axTemplate's on an item with a form, a server added
  in axMCP), whose fields a run never types, nor the rename box F2 opens in the list, which is no notice's field);
  the palette, whose answer chose a second command, is withheld (MC-7.1). The command inventory's kind of text
  (`TextTaken`: path, name, free) is the commands these names give and no other, held both ways by `CommandMarkTests`
  (the second reader's finding of 2026-12-20). A hidden field (a password) is never filled. A list or a field that a command run through axKit Tools put into a
  window's control area holds its answering keys for a moment, as everything does that the user did not open with a
  key of their own (bundle AX-6.4; `AxKitForm.RunForMcp`), though the command's own code starts no hold
  for the user's key: a stray Enter of the user's does not answer a list a run through axKit Tools just opened. It counts as
  arrived by itself in every way (`ControlArea.HoldAsArrived`): the moment starts
  again when the focus comes to it, and the field that gets the focus back when it closes holds its Enter for a
  moment too. The same holds for a notice or a form the run opened (a confirmation such as axCalc's Clear history, axClipboard's clear, axProcess's End process, axMCP's Remove or Restart
  now, and the report form `axkit_draft_report` opens): it holds its answering keys for a moment though the
  command's own code says `Notice.ByUser` for the user's key (`AxKitForm.ShowNotice` asks `ClickedForToolCaller`), again
  from when the focus comes to it, in a window behind too when the user comes to it, and the message field it gives
  the focus back to holds its Enter for a moment, so that a doubled Enter never confirms what a run through axKit Tools asked,
  nor Ctrl+Enter sends its drafted report, unheard. The rule is the same for the user's own commands: a notice takes its keys at once only while the window handles a key of the user's that can
  answer no notice (bundle AX-6.4, E3), and a run through axKit Tools passes no key of the user's, so whatever it opens
  holds by that rule too. The text a run carries is entered by the run itself and passes
  no hold (`ControlArea.Fill`, `OverlayPanel.Fill`). A password field is never filled ("The command asks for a password,
  which axKit Tools never type"); a command that opened no field ran, and the answer's `text` says the text was not used.
  The user hears "Claude ran Find with the text budget" (`McpRun.Said`), and an act command's question names the
  text, its explanation under a heading of its own (`McpRun.AskName`, `ExplainText`). The explanation shows the
  text whole, every character that would be typed, its hidden characters made visible (`McpRun.WholeText`,
  bundle AX-11.12: never only the first 200 characters of up to 1000, the end unseen). The explanation is read by
  heading, and its headings are axKit's own: a line of it, or of the question's text, that starts with a text that
  is not axKit's own (who asks, the command's name, the run's text, what it sends, what it would act on and each
  selected thing) and would read as a heading, or as the start of a code block or of a comment, has its first
  character written as its code, "‹U+0023› Notes" for "# Notes", as a hidden character is. A line of only `=` or
  only `-` is written so only where a line with words stands directly above it in the same block, where it would
  underline that line into a heading: the second and later of the selected things, and a later line of a text of
  several lines; under a blank line, where every other such text stands, it is as it was, so that Find with the text
  "---" is shown and heard as "---". Every other line is as it was (`McpRun.OnItsOwnLine`). The list's name,
  the title and the words of a run show its first 200 characters and then ", and more" (`McpRun.ShownText`), and
  the question's own text, which is all the user reads where the question is a notice, gives a text longer than
  that whole in a paragraph of its own ("The whole text it is run with:"). What a run fills is whatever
  field the command's own click opens (no list of commands decides it); the kind of text a command takes is written by
  hand where the command is made (`Command.Text`, `Command.TakesPath`, `CommandPalette.TakingText`), for the
  inventory's `text` and the words said to the tool, and `CommandMarkTests` holds that writing both ways to the names
  of MC-7.9.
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
  form itself: the key test, a Windows dialog, the user working in the window (MC-7.8). Refused as well, before the
  form is looked for: while the window shows a notice or a question whose text is withheld from axKit Tools ("The
  window shows the user a notice or a question whose text is not given to axKit Tools.", MC-7.3a), and while the
  window holds an AI's request to ask later (axTerminal's screen view, docs/axTerminal/SPEC.md AT-9.11; the words of
  `McpRun.RequestWaits`), so that no focus moves under a question that waits.
- MC-7.7 **Not in this part**: a path or a choice for a command that asks with something other than a one-line field
  (a list, a Windows dialog), typed data tools (section 9, through a window rather than without one, MC-D10), and of
  the first design, cut, scopes per client and app and an "Allow for this session".

Decisions taken for the user while away (2026-11-11), each one line to reverse:

- MC-D1 One tool, `axkit_window_run`, by the command's label (and its menus where two share one), rather than one
  tool per command (the first design's `<app>.<command>`, cut): the commands differ by window and change with the app,
  and one tool keeps `tools/list` short; a tool per command stays the later shape if clients need typed arguments.
- MC-D2 Off by default behind its own switch in the submenu of axKit Tools, kept with the access setting; the first switch
  applies on top (as built, each app's control in axKit Tools, on top of its read, MC-7.2). Turning it on asks nothing more than the menu item, since it is the user's own key and is said.
- MC-D3 Never while a notice or a Windows dialog shows; an act command asks the user first with Deny the default
  (MC-7.3); everything else runs on the client's word and is heard.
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
  start Claude Code, which `axkit_open` asks the user first for, MC-6.5a), axRead's Read the clipboard's picture (MC-7.6), axOpen's Start, the console windows' New
  session and restarts, axMCP's Call. A program started only to read is an act as well (2026-12-16; MC-7.0's gate
  names the commands pinned for it). Copies to the clipboard are act too (the user's clipboard is outside the window):
  axCalc's Copy answer, axFile's Copy path and axProcess's Copy line are pinned, and the rule is held by the label in
  every source: a command whose label starts with Copy or Cut is act (`CommandMarkTests.A_command_that_copies_or_cuts_is_act`;
  axTemplate's Copy its text, a menu item, and the viewer's Copy the detail's value, a key alone, were marked read
  until 2026-12-16). So are the commands that stay in
  their window but take away what no Ctrl+Z brings back, fill what the user sends next or open the window's own
  question whose answers drop or write what the user has: MC-7.0's gate names each.
- MC-D8 **An exception to AX-7.1's "the caret moves only on the user's own command"**: a run moves the caret or the
  focus as the command's key would, since the user allowed it with the switch and hears who ran it; MC-7.8 keeps it
  from happening under the user's hands. Said in the guide. An item an AI assistant adds to the axList list shown is
  selected under the same exception and guard (MC-D15).
- MC-D9 **Off takes the switch with it**: turning an app's read off turns its control off and says so; turning read
  on again leaves control off.

## 9. Typed data tools: axList's lists

The second part of the request of 2026-11-10: data, not keys. An AI client (axHelp's conversation, Claude Code) adds a
reminder or a task to the user's axList lists by words ("remind me next week to call the dentist") and reads the
lists without driving the window. axList's own side is `docs/axList/SPEC.md` section 7c (TK-8).

Decided 2026-12-31, not built: a list is one file, never a folder, and while a window holds it that window is its one
writer, so a tool's change comes through it. The change goes in at once under the window's permission, said, logged
and taken back by Ctrl+Z; what the user is on changes only by the window's own commands (rules 6 and 7 of
`apps-of-7.md`; bundle SPEC.md AX-11.24, AX-11.25). Below, a list's folder is what is built.

- MC-8.1 **The shape.** A typed data tool belongs to one app (`McpTools.AppTools`: the tool, the app's verb, whether
  it changes something). The broker sends it to the newest open window of that app as the pipe's `app` request (the
  tool, its arguments, the client's name); the window base refuses what every app refuses
  (`AxKitForm.McpApp`: a sensitive window whose door is closed, a tool of another app, and for a change the app's
  control off and
  `McpChangeRefusal`; a window on axKit's own folders answers no tool at all, MC-7.0a) and hands the rest to the app's own `McpAppRequest`, an override in the app's window, so that
  the shared code names no app's types (M2). With no window of the app open, nothing happens: "No axList window is
  open, and the tool works through one: axkit_open with the app task opens it on the user's own lists; then call
  axkit_task_lists again." The same pipe and the same log as every tool (MC-6.3, MC-6.6); the tools go by their app's
  own door, axList's for axList's (MC-6.4): read for a read, control for a change, asked by the broker first for its
  answer's words ("axKit Tools are closed for axList: ...") and by the window again, which is the check that counts.
- MC-8.2 **The tools.** `axkit_task_lists` (read): the lists the axList window reaches, its top folder's and its
  projects', each with its name, place, items and tasks not done (TK-8.1). `axkit_task_items` (read): one list's
  items by the list's name, each with its title, whether it is done and its fields (title, type, value); done items
  only with `done` true. `axkit_task_add` (change): a new item in a named list, with `title` and an optional `fields`
  object of field titles and typed texts (`{"Due": "2026-11-18", "Priority": "High", "Notes": "..."}`), made from the
  fields of the list's configuration as New item makes it (TK-8.3); a field the list does not have is refused with
  the fields it has (MC-D13). A list in axKit's own folders (the saved reports) is never among the lists reached, by
  any of the three, whichever window answers (MC-7.0a): a window that holds a folder there (the top folder shown, the
  user's own, or a project folder whose items it gathers) answers none of them, and every list the tools reach is
  judged as well (`TaskForm.OutsideAxKit`): by the reads off the window's thread with every link followed, so that a
  list that is a link into those folders is left out, and by an add as written, whose write is judged by every rule of
  MC-7.0 (`ToolDoor.ItemEdit`). The saved reports are shown only in the window started on them (Help, Your reports),
  and a folder in axKit's own folders is never axList's top folder in the settings (docs/axList/SPEC.md TK-4.5b), so
  the user's other axList windows answer as before.
- MC-8.3 **Allowed.** The reads need only axList's read. An add needs axList's control as well
  (MC-7.2, the same switch: it is a change), read again by the window from the setting's file off its thread (MC-7.6); off,
  it answers as `axkit_window_run` does. It is refused while the window shows a notice or a Windows dialog, in the
  window in front within 3 s of the user's input (MC-7.8, since filling the list may move the selection), and while a
  rename is open in the axList window. An add never asks first (MC-D11).
- MC-8.4 **Heard and recorded.** The window says "Claude added Call the dentist to Personal" (MC-7.5's name for the
  client), the item is one step of the window's undo (Ctrl+Z: "Undone: Claude added ...", while the window
  is open, MC-7.0), a window behind chimes and
  flashes on the taskbar (`AxKitForm.ChimeForMcp`, shared with the runs), and the call is a line of the audit log. The
  answer gives the item as `axkit_task_items` would, with the words said.
- MC-8.5 **Never twice, never under the window's thread.** The window's pipe waits up to 10 s for its thread to take a
  request up; one not taken up by then is given up and never carried out later, and the answer says nothing was done
  ("The window did not answer in time, and nothing was done: ask again in a moment"), so that a client that asks
  again never makes a second item. One taken up is waited for up to 20 s in all (under the broker's 25 s); past that
  the answer says its outcome is not known, in MC-6.3's words with `notKnown` (`McpTools.RequestNotKnown`), and the
  log's line says "not known". `axkit_task_lists` reads every item of every list reached, so the window
  takes its folders on its thread and reads them off it, as its search does (bundle rule 3); the pipe waits for the
  read.
- MC-8.6 **Not in this version**: changing or deleting an item (later, with the question of MC-7.3), axList's smart
  lists and the Archive, items of other apps, a window chosen by its id when two axList windows are open (the newest
  answers).

Decisions taken by the assistant for the user, who was away (2026-11-11), each for the user to confirm and one line
to reverse:

- MC-D10 **Through an open window, never the broker writing files.** Shared code never references an app (M2,
  `LayoutTests`), and the axList window already knows its folders, the template, the undo and the refresh; with no
  axList window open the tool says to open one (`axkit_open` can) and nothing happens.
- MC-D11 **Reads free while axList's read is on; an add behind its control, said, logged, never asked.** An add makes
  something and never deletes or overwrites (`ItemFiles.FreePath` keeps names unique, and Ctrl+Z takes it back while
  the window is open), so
  the act question of MC-7.3 is not asked; changing and deleting an item are not built.
- MC-D12 **Only the window's own lists.** The lists of its top folder (the user's, from axList's settings, even while
  a project is shown as the top) and of the projects it found under its project folders; a list named by a path
  elsewhere is refused. axPass is never reachable (its windows serve no pipe, MC-6.2). So that a client never chooses
  the top folder itself, `axkit_open` starts axList on a folder only after the user's yes (MC-6.5a): a start
  on a folder makes it the top and saves it.
- MC-D13 **A field the list does not have is refused**, with the fields it has ("Notes is not a field of this list.
  Its fields: Done, Start, Due."). Since an item is its values read through its list's configuration
  (docs/axList/forms-framework.md AF-11.3), a value the configuration does not name is kept in the file and shown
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
- MC-D16 **The newest axList window answers**, as a drafted report opens in the newest window; no window id argument in this
  version, since every axList window reaches the same lists unless their settings differ.

## 10. No command offered to the user, and a drafted report

No AI assistant offers the user a command to run on the computer outside axKit through axKit Tools. The name of the retired tool,
`axkit_offer_command`, is in no tools list and no instructions of the server, and a call of it is answered as a call
of any tool that does not exist (the broker's "No tool ...", `McpTests`). MC-9.1 to MC-9.10 are retired; git keeps
them. An AI assistant's request to run a command of a window is MC-7.3: the list in the control area that starts on
Explain, the chime, the "Automation request" label (`McpRun.Label`), the caution and the gate.

- MC-9.11 **A report drafted by an AI assistant** (`axkit_draft_report`; the maintainer's request through axHelp, 2026-11-24:
  an AI tool may draft a Send a report submission and show it for review before anything is sent, the review every
  time): `text` (at most 4000 characters, `McpReport.Refusal`, asked by the window that shows the form, and not by the
  broker alone) and `kind` (bug, feature or feedback). The newest axKit
  window that is not a sensitive app's and whose app's control is on opens its report form (not the newest of all,
  which could be an open axClipboard that refuses the draft; with no such window
  the tool answers "No window can take a draft: open an axKit window that is not a sensitive app's and that axKit
  Tools can control.", `McpReport.NoWindow`, since a standard window whose door is closed is not found either;
  control and not read alone, by the lock-down, round 2, point 4: the draft fills the
  window's form, and the window asks the control again itself, "axKit Tools cannot control ...") (bundle AX-12, docs/axKit/reports.md) with the words filled, a first line saying who
  drafted them ("(Drafted by Claude, an AI assistant; read by me before sending.)", which the report keeps unless the user
  takes it out), the kind chosen, and the form's text starting with `AiCaution.Drafted`, said as the form opens: who
  drafted it, that it can be wrong, to read every word, and that nothing is sent until the user presses Send. The AI
  assistant can never send: only the user's own Send or Ctrl+Enter does, and Escape cancels and keeps nothing. It is refused in
  axPass, axClipboard and axChatLocal, their door open or not ("No draft opens in axPass, a sensitive app: its report holds
  nothing of what its window shows, and a draft could.",
  `McpReport.SensitiveRefusal`), while a notice or a dialog is open, in the key test, while the user works in the window in
  front (MC-7.8), and within the minute after the user's No to a program's command, to `axkit_open`'s question or to
  a drafted report (MC-7.3), which the Cancel of a drafted report starts too. The answer says the form waits there and nothing is sent.

Decisions:

- MC-D17 to MC-D21 are retired with the offered command. The control area and the first answer that explains hold
  for an AI assistant's request to run a window command (MC-7.3).
- MC-D22 **One point of control, and the reach said first** (the user's decision of 2026-11-13: "a single point of
  control", to "help the user know when something will break out of the sandbox of a window"). What an AI assistant
  can cause in axKit has two reaches, and each has one treatment. **Inside the window** (a command marked read or change,
  `axkit_window_run`): it runs without a question and the window says it, "Claude ran Word wrap"; a command marked
  open asks first, naming the command, its text and the app (MC-7.0, the gate). **Outside the window**, or what no
  Ctrl+Z brings back inside it, or what fills what the user sends next (a command marked act, `axkit_window_run`): asked first (MC-7.3), its name starting
  with the label and the reach from one place in the code (`McpRun.Start`, `ReachWindow`): "Automation request: it acts
  outside this window". The explanation has a section "How far it reaches" right after "Read this first", whose
  words, and the notice's, add "or inside it takes away what no undo brings back or fills what you send next"
  (`McpRun.ActsInside`). No tool of axKit Tools gives the user a shell
  command to run, and none runs one itself: the widest reach is a window's own command marked act, asked first
  (MC-7.3). There is no other way for an AI assistant to make
  something happen: the tools that only read never ask, and the typed data tools (MC-8) change one list's item inside
  its window and say so. A new tool that acts states its reach here and uses the same interface.

## 11. Replaced: one key for the switch, with its level and its duration

The maintainer's decisions of 2026-12-20, replaced by the permissions he decided on 2026-12-23 and reshaped on
2026-12-24 (section 12). Of this section, MC-11.1 stays as the direction and MC-11.6 is built; MC-11.2 to MC-11.5 and
MC-11.7 are kept below with what replaced or changed each, for the documents that cite them.

- MC-11.1 **Everything the user can do in a window, a tool can do there while he allows it** ("axhelp become the main
  operation hub that can in theory do absolutely everything i can do within the app, but only with my permission",
  given for one window and for a controlled time during the session (a permission may be given for 5, 15 or 60
  minutes and ends by itself: decided 2026-12-31, bundle SPEC.md AX-11.18); to do things himself he switches the tools
  off and runs the program by hand). What stays withheld is short and each has its reason (his word: to be "very
  strategic and essential" about any operation the tools are refused, "since that will become a point of
  friction").
- MC-11.2 **One key, the same in every window** (changed): Alt+F1 turns Ask on and off in the window and says the new
  state, "Programs may ask this window: on" or "off", in place of opening a list of levels (bundle SPEC.md AX-11.18,
  the maintainer's answer of 2026-12-24); it joins the bundle's key table with layer a.
- MC-11.3 **A list of seven rows, the level and the duration together** (replaced): the seven roles of the Permissions
  form, each a set of the seven permissions and their boxes, with "Set one by one" after them (bundle SPEC.md
  AX-11.28).
- MC-11.4 **The levels Read, Control and Automate** (replaced): seven independent permissions with no ladder among
  them (bundle SPEC.md AX-11.18; MC-12.2 says where Read, Control and Automate went).
- MC-11.5 **The durations** (replaced): a permission is set for this session, for one app across its sessions, or as
  axKit's default, the three scopes of the Permissions form, each permission only in the scopes its reach allows
  (Run commands for the session alone); what ends a session is a setting of each app, its default the most secure
  value; and since 2026-12-31 a permission may also be given for 5, 15 or 60 minutes, after which it ends by itself
  (bundle SPEC.md AX-11.16, AX-11.18).
- MC-11.6 **The catalogue, built first** (built 2026-12-20: MC-7.0, *The catalogue*; its page script left on 2026-12-29, `docs/axKit/removed.md`).
  Every command has a generated row that says its mark, whether it takes a
  text and of which kind, and whether it is withheld from the tools and why, from a closed list of reasons; a key
  bound without a command says in code whether it moves, reads or acts, and one that acts has its command. Tests
  hold each of these for every app. The page of the withheld commands, by reason, is what the maintainer goes
  through to decide which commands each permission opens (the table of capabilities, MC-12.3).
- MC-11.7 **The switch itself is never a tool's** (changed): the Permissions form and the key of Ask are the user's
  own, and no program changes a switch: a permission, Ask, a box or a role, in any window (bundle SPEC.md AX-11.21,
  the maintainer's answer of 2026-12-24). The one asker AX-11.21 names, a proved axHelp, only requests a change of the
  user, and comes through no door of axKit Tools; a workflow requests none.

## 12. Decided, not built: the permissions as axKit Tools meet them

The model is the bundle's, bundle SPEC.md AX-11.16 to AX-11.29 (the maintainer's decisions of 2026-12-23 and
2026-12-24 and his answers in the security sitting of 2026-12-24, `docs/axKit/plan.md`, "The permissions, decided
2026-12-23 and reshaped 2026-12-24"). This section says what it changes at the doors of axKit Tools. **Nothing of it
is built**: sections 1 to 10 say what is, and each part of them stands until the part that replaces it is built, in
the order of AX-11.29, where no build between two layers lets a program do what the build before it refused or
asked.

- MC-12.1 **One asker at these doors.** axKit Tools, the API and the API's command line are the doors of one asker,
  a program (AX-11.17): judged by the window's permissions and their boxes, and past them by the alert, with no
  exceptions. A script and an AI program are the same asker. Every request on a pipe of axKit Tools is a program's,
  whatever name the client gives (MC-6.4): none is judged as axHelp's or a workflow's by anything it carries, and
  until axHelp is local its conversation's Claude Code is an outside program. axHelp and a workflow's run become
  askers of their own only by the handshake of AX-11.17, a proof no client of these doors can give: a fresh key for
  each connection, made by the window and put into the process Windows names at the other end of the pipe, which
  must run the same program file as the window's own, proved by challenge and answer both ways, the request sealed
  under it, and from layer c the background process's run key as a second key. A proof that fails is an ordinary
  program's request, and the window says nothing of it. It is decided and not built, its protocol decided by the
  maintainer's answers of 2026-12-25; until it is built and
  tested there are two askers, the user's hands and a program, and the list of exceptions is empty. Of a
  workflow's runs only a locked workflow's asks a window the run did not start: one that is not locked acts only in
  the windows its own run started (AX-11.27).
- MC-12.2 **The names.** The door of an app (MC-6.1) becomes the permission **Ask**, held by each window; the app's read
  becomes **Read**; what control allows (MC-7.2), and the level Automate of MC-11.4, are spread over **Edit here**,
  **Move my focus**, **Send to my apps** and **Run commands**, by the table of capabilities; the switches themselves
  stay the user's hands' alone, and an app's own settings are under **Change settings**. The permissions are seven.
  The table of capabilities is sorted under these seven names.
- MC-12.3 **The gate.** The gate of layer a judges each call by the seven permissions and their boxes, reading the
  permission each command, tool, kind of workflow step and setting needs from the table of capabilities
  (`docs/axKit/capabilities.json`, sorted under the seven, its undecided rows settled first), which comes first; the marks of MC-3.1 and the list of what runs unasked
  (MC-7.0) are the table's inputs until then. Until layer b brings the alert, a call past what is on is refused or
  asked as MC-7.3 says. From layer a until layer d's forms a window's permissions come from today's two switches and
  from nothing else, and `axkit_apps`, `axkit_open` and `axkit_draft_report` are judged as today (AX-11.29).
- MC-12.4 **Ask off, and the alert.** Where the user has set nothing, every window starts with Ask off, as every
  door starts closed today (SR-1). While a window's Ask is off, every request to it is refused with no alert, the
  answer saying only that the window takes no requests, and `axkit_windows` does not list it (as a closed door is left
  out today, MC-6.2). No call through these doors turns Ask on or asks for it: the one request a window with Ask
  off still takes, a proved axHelp's request to be let in, which starts on a deny like every permission request (the
  maintainer, 2027-01-01), comes through no door of axKit Tools (AX-11.18). While Ask is on, a request past the other
  permissions raises the alert in its window (AX-11.19): the answers of every permission request for that one command,
  a yes for the session never a whole permission, but that a yes for the session or for a time to a send covers every
  later send in that window, which the alert says in plain words and which is given by the grave alert alone (the
  maintainer, 2027-01-01). The alert starts on a deny
  and keeps the guards of MC-7.3's question (AX-11.19). The acts of the most dangerous class, a closed list, raise
  a grave alert, which starts on allow and is answered, to allow or to deny, only by a gesture of its own; a plain
  Enter, Ctrl+Enter, one Shift+Enter and a number answer nothing there, a plain Enter says which key allows, and
  Shift+Escape is one deny, with no quiet minute after it (AX-11.20).
- MC-12.5 **The program's questions.** Unchanged: no program answers what the agent under a window asks the user
  (MC-7.0, SR-22; the maintainer's answer of 2026-12-24, "Never", which took the permission Answer the program's
  questions away).
- MC-12.6 **The protected apps.** The protected apps take the place of MC-4.6's sensitive apps; the one list of
  them, each with its state, is the table of trust (`docs/axKit/trust.json`), and this page keeps none. axChatLocal
  stays closed as it is today until it, axChatCloud and axMCP become
  axAI, a protected app, at layer e of `plan.md` (the maintainer, 2026-12-31). A protected app's window
  answers no program and is on no list: Ask cannot be turned on there, and no form opens it. `axkit_open` of a
  protected app stays refused (SR-5), axHelp's and axChatLocal's too. No tool of axKit Tools reaches an encrypted
  database, ever, locked or unlocked: while one
  is unlocked, only axHelp reads it, after the user's master password typed in axHelp,
  which passes through no door of axKit Tools (AX-11.25; the maintainer's answers of the evening of 2026-12-25 and of
  2026-12-31, which took axWorkflow out). An ordinary app's encrypted database, a
  sealed list of axList, is invisible to every tool, with no name and no count,
  and a window in which one is unlocked is closed to programs whole (decided, not built, layer e). Decided and not
  built: no program asks anything of a protected app (AX-11.25), and a server of axMCP, like every kept command line,
  is changed only by the user's hands or by a
  secure request that nobody writes past (AX-11.21, AX-11.24); axMCP stays an ordinary app until it is part of axAI, and the
  list of servers is then kept inside axAI, never as a list of axList's (the maintainer, 2026-12-31).
- MC-12.7 **The tools that name no window.** `axkit_apps`, `axkit_open` and `axkit_draft_report` are judged by the
  permissions set for all of axKit (AX-11.28): listing the apps by Read, opening an app by Send to my apps, which is
  never set for all of axKit, so that `axkit_open` always asks, and a drafted report is sent only by the user's own
  Send, as today (MC-9.11). A start of an access layer and a path a program names ask as today (SR-6, SR-105,
  SR-122).
- MC-12.8 **Still heard and logged.** Every act of a program is said in its window as it happens (MC-7.5) and written in
  the log (MC-6.6), whatever is on; no asker but the user's hands switches either off (AX-11.21). The caution of root
  rule 11 comes first in every confirmation and every question of Run commands (AX-11.26). MC-7.5a stands: an act
  that is not a read, in a window that is not in front, is said in the axKit window in front, or is not done. Every
  change of a permission, of Ask or of a role is said in its window and written in the log, whoever made it, the
  user's hands among them.
- MC-12.9 **One table of tools, and two grants** (decided 2026-12-31, not built; rules 8 and 9 of `apps-of-7.md`).
  Every MCP tool, axKit's own and any other, is one row of the same shape: its name, what it says it does, the values
  it takes, its permission, what it runs. axKit Tools are the locked exemplar: their rows can be read and never
  edited. The utilities of axUtilities are rows as well, each with values in and one value out and no permission to act,
  since a utility touches no file, window, program, network or AI, and an AI that calls one gains no power by it. Each
  is off until the user turns it on in axAI, and off again when it changes. An AI started in axKit needs both grants:
  axAI says which AI has which tools, the window says what any program may do in it, and the stricter wins. An AI
  started outside axKit meets the window's permissions alone.
- MC-12.10 **A passage replaced in an open editor** (decided 2026-12-31, not built). A command of the editors by which
  a program replaces one passage of the open text, under the window's permission, as one step of its undo. It is built
  before the hold, since a program can then no longer change the file of an open editor by itself (bundle SPEC.md
  AX-11.24).
- MC-12.11 **axWorkflow's own MCP** (decided 2026-12-31, not built; `apps-of-7.md`, axWorkflow). It names and runs the
  workflows the user has offered to AI, one row a workflow, run by name, and reads and changes none. A workflow is
  offered by a switch that is off at first. An AI may hand in a workflow only as a draft. A workflow it runs stays
  inside the permissions of the windows it acts in, so the AI gains no power by it.
- MC-12.12 **What the form of a permission says** (the assistant's, from today's agreement). Any program that runs
  under this Windows account gets what is given, an AI assistant and any other, and none is asked about one by one;
  axKit speaks for its own door alone, not for other ways a program may watch the screen; and what an AI assistant
  does with what it reads is under its maker's terms, and it may send it to its maker's service.
- MC-12.13 **Run without asking** (the maintainer, 2026-12-15): a program runs without a question only the commands of
  one closed list, `docs/axKit/unasked-commands.json`, which a test holds.
- MC-12.14 **A message that waits** (the maintainer, 2026-12-21): a program that reads the state of an ordinary
  conversation window learns that a message of the user's waits to be sent: the kind of what waits, never its text. A
  protected app gives nothing, axAI among them.
- MC-12.15 **A program that gives no name** is named once, as "an AI assistant that gave no name" (the maintainer,
  2026-12-08).
- MC-12.16 **A line another process hands to a window to be said** is marked as coming from axKit Tools by the window
  that receives it, always, and never by the sender (the assistant's).
- MC-12.17 **The connector starts an app itself** only where no window of axKit is open; else an open window starts
  it. It starts the app through the shell, never a protected app, never after a window refused and never twice (the
  assistant's).
- MC-12.18 **The sizes and times of a call** (the assistant's; each number is a row of NumberTable).
  - What a window said: the last 50 announcements are kept for a program to read, each with its time, and only from
    the first call answered while the access is on (AnnouncementsKept).
  - One read gives at most 5000 rows of a list, with the whole count beside them, and at most 1,000,000 characters of
    a text, with a mark that it was cut (RowsInOneRead, CharactersInOneRead). Of a field without the focus it gives
    the name and the caret's line.
  - The answer to a command listens up to 2.5 seconds for what the window says and ends after 0.7 seconds of quiet
    (OutcomeListenSeconds, OutcomeQuietSeconds). A request to an app may take 20 seconds in all, under the 25 the
    connector waits (RequestSeconds, ConnectorWaitSeconds). A request that waits on the user's answer has no timer.
- MC-12.19 **No fault leaves the thread that serves a window's pipe** (the assistant's): the pipe is made again after
  a growing pause, 2 seconds at most; after more than 20 failures in a row the window serves no pipe any more, and the
  window itself goes on (PipeRetryPauseSeconds, PipeFailuresInARow).
