# axOpen — Specification

axOpen is an app of the axKit bundle (`docs/axKit/SPEC.md`): a program launcher for a blind developer who uses the
NVDA screen reader, at the user's ask of 2026-10-22: "i want a quick global key i hit to then search for a program
to launch". The document is kept in step with
the code (a behaviour change updates it in the same commit). Requirements are numbered `AS-n.m` and
decisions `AS-Dn`; the bundle's rules, AX-7 (accessibility), AX-8 (keys) and AX-9 (the Window, axKit and Help menus), are cited by
number and not repeated. In axOpen's code and documents, "SPEC.md" means this file.

## 1. Summary

One key from anywhere, Ctrl+Shift+Space unless the user chose another (AS-4.1), brings up a small window with one search
field. Typing narrows the list of installed programs to the names that match; Up and Down move through the matches
while the caret stays in the field, so that typing and Backspace go on working; Enter starts the program and the window
goes away. The programs are the ones the Start menu has: the desktop programs and the Store apps (Settings, Calculator)
alike. axOpen runs in the background from sign-in, with no window until the key is pressed and nothing in the
taskbar. It works entirely offline (bundle G6).

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: itself, axOpen. The recent files and the recent folders come after release 6 (the maintainer, 2027-01-01),
  each its own list. A bare `AxKit.exe` opens axOpen (the assistant's recommendation, the maintainer's to change).
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database; its keys are in its settings.
- **Leaves it**: the program, file or folder the user picks, handed to Windows to open; a list, a conversation or a
  built-in workflow, to the app it belongs to.
- **The hold** (rule 6): nothing to hold; it opens no file to edit.

**The window of release 6.** The maintainer's walk through axOpen of 2027-01-01, approved and not built; it is heard once
more on the bench before the build. The sections below tell what is built today; where they say otherwise, this list is
what is built next.

- **The whole of it** (the maintainer, 2027-01-01): Ctrl+Shift+Space, from any program, opens a search over all the
  programs, with a line that was selected already in the field. Typing says the best match and how many there are, and
  the programs started most come first. The arrows move through them while the focus stays in the field. Enter opens the
  program, and Ctrl+Shift+Enter opens it as administrator. F8 says what a program is and where its file is, F5 reads the
  list of programs again, and Escape goes back to where the user was. axKit's apps are in the same list and say so.
- **Tab in the search field** goes from one search to the next, and round (the maintainer, 2027-01-01):
  1. Programs, where it starts.
  2. Folders, which are axFile's bookmarks.
  3. Lists, the names of axList's lists.
  4. Conversations, those of all AIs in one search.
  5. Workflows, those built into axKit alone, found by their words. The user's own never show here.
- **What may be a place of Tab** (the maintainer, 2027-01-01): only what is known from things that are not encrypted. More
  places may come where they fit.
- **What stays out of Tab**: axVault and axClipboard, which have their own keys from any program (the assistant's, told to
  the maintainer on 2027-01-01). The user's own workflows are on Ctrl+Shift+Slash, which is axWorkflow's (the maintainer,
  2027-01-01; `docs/axWorkflow/SPEC.md`, "In 7").
- **Nothing new is made here** (the maintainer, 2027-01-01): no row among the existing things makes one. axOpen opens the
  app, and the user goes on there; or a workflow does it, as for a new conversation.
- **What was typed comes along** with Tab to the next place (the maintainer, 2027-01-01).
- **Encrypted conversations do not appear** here, and no row stands for them (the maintainer, 2027-01-01).
- **Each place is the window of its own app**, in a process of its own, shown where the last one was (the assistant's, told
  to the maintainer on 2027-01-01): axOpen never holds a title of a conversation, since axAI is a protected app and axOpen
  is not. That the change is quick, and that NVDA reads nothing extra, is tried on the bench first.
- **Not settled**: whether an encrypted list's name can be known without the password. Until it is, such a list stays out.
- **Show in axFile** is Ctrl+E, as in axList and axSettings. Ctrl+O has no use here any more (the maintainer, 2027-01-01).
- **Two programs with the same name**: the row says the name, then the folder, only when two are alike (the maintainer,
  2027-01-01). Any other row is the name alone, but that an app of axKit says it is one.
- **F9** says how many programs there are or how many were found, when the list was read, and whether programs may ask
  this window (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The menus** keep the strict order of the groups (the maintainer, 2027-01-01). This window has Hide in place of Exit, so
  Hide is the last line of Session (the assistant's reading).
- **What goes** (the maintainer, 2027-01-01): the setting that turns off the spoken first match; changing the hotkey here,
  which is done in axSettings; and the spoken warning of an automation key, which is axWorkflow's.
- **Built-in workflows**, all three (the maintainer, 2027-01-01):
  1. Open any program from anywhere.
  2. Go to another app of axKit.
  3. Show where a program is on the disk.

## 2. Goals and non-goals

- **G1 One key, one field.** From any program, the hotkey puts the focus in the search field with nothing typed, or
  with the text selected in that program as the words searched (AS-4.5); NVDA says "axOpen (axKit Tools: none)
  window, Search programs, edit", the title ending in the state of its door of axKit Tools (bundle AX-9.6). Nothing
  else is in the way.
- **G2 The caret stays in the field.** Up, Down, Page Up, Page Down, Home and End with Ctrl move through the matches;
  the field keeps every editing key (AS-D2).
- **G3 Fast.** The list is in memory when the key is pressed; a match is said before the next key is typed.
- **G4 What the Start menu has, nothing more.** No web results, no files, no settings pages, no suggestions.
  Superseded for files, 2026-12-31, not built: recent files and recent folders get lists of their own ("In 7"). The
  search of programs stays as it is.
- **G5 Nothing spoken unprompted** (AX-7.3) beyond the match after typing, which is the answer to the typing (AS-3.2).
- **Non-goals.** Files and folders (axFile has them; the recent ones are "In 7"), web search, a calculator in the field, commands with arguments
  (axTerminal), pinning or groups, a tray icon (§9), a taskbar button while hidden.

## 3. Scenarios

1. In axChatCloud, Ctrl+Shift+Space: "axOpen (axKit Tools: none) window, Search programs, edit, blank". `calc`: NVDA echoes the letters, and
   after the typing pauses, "Calculator, 1 of 2". Enter: Calculator starts and is in front; axOpen is gone.
2. Ctrl+Shift+Space, `note`: "Notepad, 1 of 3". Down: "Notepad++, 2 of 3". Down: "OneNote, 3 of 3". Down: the edge
   earcon (AX-7, `Sounds.Edge`), then "OneNote, 3 of 3" again. Backspace twice: "Notepad, 1 of 9" after the pause, the selection back on the first.
3. Ctrl+Shift+Space, `xyz`: "No matching programs". Escape: axOpen is gone and the program from before has the focus
   again, its own place kept.
4. Ctrl+Shift+Space, `power`, Down to "Windows PowerShell", Ctrl+Shift+Enter: Windows asks for administrator rights
   (its own prompt) and PowerShell starts elevated.
5. Options → Hotkeys → Search programs…: "Press the new key"; the user presses Ctrl+Alt+K: the field says "Ctrl+Alt+K";
   Enter: "Hotkey Ctrl+Alt+K". From then on that key brings axOpen up and Ctrl+Shift+Space is free again.
6. A program installed a minute ago: Ctrl+Shift+Space, its name: it is there, since the list is read again on each
   showing, in the background (AS-2.1).
7. In Word, Ctrl+Shift+Period: axList's form Add a task comes up alone; a title, Enter: "Added to Home", and Word
   has the front again (AS-4.4; axList's TK-10). Ctrl+Shift+Slash: a voice says "This will soon run an automation",
   and Word keeps the focus; nothing shows.
8. In an e-mail, the word "calculator" selected, Ctrl+Shift+Space: axOpen comes up with "calculator" in its field,
   selected, NVDA reads the field, and after the pause "Calculator, 1 of 2"; Enter starts it. Typing instead
   replaces the word (AS-4.5).

## 4. Functional requirements

### AS-1 Launch, the background process, the hand-over

- AS-1.1 `AxKit.exe open [--hidden]`: the background process, the window shown at once unless `--hidden` (the
  sign-in start). Start menu entry `axKit axOpen`, console command `axOpen`, the axKit menu's Apps ▸ axOpen
  (AX-9). No path is taken; axOpen is not in File Explorer's Open with axKit submenu. The keys are alive before the
  window is made (the maintainer's report of 2026-12-20, after a restart of the computer: "can you please ensure it is
  added as a high priority startup item that launch and get that shortcut registered for immediate action"): the start
  registers them right after it has read the settings that name them, the search field's key and the two of AS-4.4
  (`HotkeyForm.RegisterAtStart`, on a message-only window of the process's own), where they were registered on the
  window as it was made, about two seconds after a start with `--hidden`, and a press in those seconds was lost. A
  press that comes before the window is ready waits for it and is answered once it is, as any press is: the same
  first showing, with its activation and its sound, each key once (two presses of the search field's key are one
  showing, not a showing and a hide), and the search field's key not at all when the start shows the window itself
  (`HotkeyWindow.WaitedPresses`); the log says how many presses waited. The log's line of start times (bundle
  AX-1.7b) has the moment the key was registered, `key`, between `opening` and `made`. A start whose window is never
  made, or whose making fails, lets every key go.
- AS-1.2 **One axOpen.** A start while axOpen runs hands over to the running one, which shows its window, and ends
  (the bundle's `AppMessage`, `docs/axMedia/SPEC.md` AM-1.3, with a new verb `show`); with `--hidden` it ends without
  showing anything. A running axOpen that does not answer is asked about: "axOpen is running but does not answer.
  End it and start again?", No the default (bundle AX-1.9). A start with `--hidden` asks nothing: when the running one
  does not answer (after an update, the old version still ending, or another copy of axKit holding the same place),
  it waits up to ten seconds for that one to end and is then axOpen, its keys registered, else it ends without them;
  the log says which (bundle AX-1.9, AX-13.4c).
- AS-1.3 **Start with Windows** (Options → General, a setting, on by default): the value `axKit axOpen` under the
  user's Run key (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`), `"<installed AxKit.exe>" start --hidden`,
  written or removed when the setting flips and checked at each start; only the installed program writes it, naming
  itself, so a development build never puts itself, or an older installed copy that does not know `start`, into the
  sign-in. A window of a test run never touches the Run key, neither to write the value nor to remove it
  (`SignInStart.Applies`: the run's settings are its own, the Run key is the user's, so a run's window with the
  setting off never removes the user's own value). The installer stops axOpen before an install or a removal
  and starts it hidden after an install or an update unless the setting is off (AX-2.3); the removal deletes the
  value.
- AS-1.4 **Quit axOpen** (axOpen menu) ends the process and frees the hotkey until the next sign-in or start. Alt+F4
  and Escape only hide the window (AS-3.4); Close all windows (AX-9.8) hides it too; the close that ends an update
  installed from this window (AX-3.2) closes it, so that the new version can start, rather than hiding it and
  leaving the old process to the installer's stop.
- AS-1.5 An update in place (AX-3.2) replaces the program file while axOpen runs: the installer stops the background
  process (told by its verb, `start`, on its command line) and starts the new version hidden (AS-1.3).

### AS-2 The programs

- AS-2.1 **The list** is the shell's Applications folder (`shell:AppsFolder`), which holds what the Start menu's All
  apps list holds: the shortcuts of both Start menu folders and the packaged apps, each with its display name and its
  parsing name (a path or an application user model id). Read on a background thread at start and again each time
  the window shows; the window searches the list it has meanwhile and swaps in the new one when it arrives, keeping
  the selection by name. Names that occur twice (the same program in the user's and the machine's Start menu) are
  one entry. Uninstallers and help files the folder holds ("Uninstall …", "… Help", "… Readme") stay, since they are
  what the Start menu shows (§9).
  Beside the shell's list stand the apps of axKit itself (AS-D8): one entry for each app of `Dispatch.Apps` except
  axOpen, named as Dispatch names it ("axCalc"), made at each read (`ProgramMatch.WithBundleApps`), since the Store's
  package has a Start menu entry for eight apps only and a copy that is not installed has none. A shell entry whose
  whole name, case aside, is an app's name or the name of the app's own Start menu entry ("axKit axFile", "axKit
  axTerminal, access layer for your shell": the installer's shortcut and the Store's entry alike,
  `App.StartMenuName`) is left out, so that the app is one row; any other name ("axFile Tools") stays. They count as
  programs.
- AS-2.2 **Matching**, in `AxOpen.Core` and tested: the typed text, trimmed, against each name, ignoring case and
  accents; a name matches when it contains every word of the text (`win power` matches "Windows PowerShell"). The
  order: a name that starts with the text first, then one whose word starts with it, then any other match; within
  each (placed by the text's first word, so that `win power` sits with the names starting with `win`), the programs
  started from axOpen more often first, then by name in File Explorer's order
  (`AxKit.Core/NaturalOrder`). An empty field matches every program, the most started first.
- AS-2.3 **Starting** (Enter): the selected match, or the first when the selection was never moved, through the shell
  (`ShellExecuteEx` on `shell:AppsFolder\<parsing name>`), so that a packaged app starts as the Start menu starts it;
  the window hides first, so that the program comes up in front. Ctrl+Shift+Enter starts it as administrator (the
  verb `runas`; Windows' own prompt); a packaged app that cannot be elevated says "Cannot start as administrator".
  A start that fails says "Could not start <name>: <Windows' message>" in the window, which stays. Each start counts
  one for the program's name (AS-5.1). An app of axKit starts through `WindowMenu.Start` with its verb, a new window of
  this program file as every window's own menu starts one; Ctrl+Shift+Enter on it says "Not for an app of axKit" with
  the refused sound, and the window stays.
- AS-2.4 **Open file location** (Ctrl+O) on a desktop program: axFile on the shortcut's target's folder, the target
  selected; on a packaged app, "No file location for <name>".
### AS-3 The window

- AS-3.1 One field named "Search programs" with the caret in it, and under it a list of the matches named "Programs,
  n" that never takes the focus (Tab and the mouse leave the focus in the field; AS-D2); the list is there for the
  eyes and for NVDA's object navigation. A status bar with "n programs" on the left. The window is small, centred on
  the screen with the focus, top-most while shown, without a taskbar button, and its title is "axOpen", which Windows shows with the door's state of axKit Tools after
  it, "axOpen (axKit Tools: none)" (bundle AX-9.6). Before the first read of the programs
  has come back the list's one line is "Reading the programs".
- AS-3.2 **Typing** refills the list with the matches of the new text and selects the first; 300 ms after the last
  change, one notification says the first match and the count, "Calculator, 1 of 2", or "No matching programs"
  (the sentence alone, never the text after it, which is the field's: the maintainer's decision of 2026-12-21),
  or "Reading the programs" before the first read has come back (the list's one line, as Down says it);
  with an empty field nothing is said. Options → General → Say the first match while typing (on) turns this off, and
  then F8 says it on demand.
- AS-3.3 **The keys in the field** (AS-D2): Down and Up move the selection one match and say it, "Notepad++, 2 of 3";
  Page Down and Page Up a page of matches; Ctrl+Home and Ctrl+End the first and the last; at an end, where nothing
  moves, the edge earcon and then the match again, "OneNote, 3 of 3" (the user's ask of 2026-10-23: with the earcon
  alone, the last thing heard would be NVDA's reading of the field), and with no match the earcon and the list's one line, "No
  matching programs". The match is said once the keys of a burst are handled, the one the list rests on, once per
  burst and not for every match passed (bundle AX-7.14; the earcon at an end comes at once). Left, Right, Home, End, Backspace, Delete, Ctrl+Backspace, Shift with the arrows, Ctrl+A, the
  clipboard keys and the field's own undo stay the field's. Enter starts (AS-2.3); F8 says the selected match and
  its kind and place, "Notepad++, desktop program, C:\Program Files\Notepad++\notepad++.exe" or "Calculator, Store
  app" or, for an app of axKit, "axCalc, an app of axKit".
- AS-3.4 **Escape** hides the window at once, whatever the field holds, never clearing the text first (the user's
  ask, 2026-10-22); Alt+F4 hides it the same way; Backspace and Ctrl+A clear the text. Hiding gives the focus back to the
  window that had it before the hotkey, by one rule (`GiveForegroundBack`): while the launcher is hidden this process never keeps the foreground, and whenever it holds it with
  the window hidden, the window of another program that was in front when the launcher last showed (or, before any
  showing, when the process started) gets it back. The rule runs as the window hides (left to Windows, the focus goes
  to one of axOpen's own hidden windows while NVDA still shows the program from before, and typing goes nowhere),
  when Windows activates the hidden window (it did so as axOpen started hidden, from the installer, at sign-in,
  from a console, while the window was made top-most as its handle was made, which no longer happens (AS-4.1); the
  rule stays for any other way: everything typed would go into a window nobody can see while NVDA still shows the
  program in front), and three seconds after a start, which leaves the front
  to the program started, since a process no longer in front could not start it in front (a program without a
  window, or a declined administrator prompt, brings nothing up). When the focus went to another program (AS-3.5),
  the rule finds nothing to do and it stays there. A quarter second after the window shows, it looks at which
  program has the front: when it is another program's window (NVDA's own aside), so that what is typed would go
  there, the log names that program (as the bundle's log names one, AX-5.1a), the window asks for the front once more, and the log says whether it came
  (`TakeTheFrontOnceMore`; the maintainer's report of 2026-12-15, once, with the processor held by other work).
  The text is empty each time the
  window shows, unless the hotkey took a selection (AS-4.5); the selection of the list starts on the first match.
- AS-3.5 The window hides by itself when it loses the focus to another program (Alt+Tab, a click elsewhere), as the
  Start menu does; a notice of its own (Hotkey…, Keyboard shortcuts, About) keeps it, and so do NVDA's own windows
  (its menu on NVDA+N, its settings), since NVDA is how the launcher is seen, not another program: a process named
  nvda is left out. In the shared hotkey window (`HotkeyForm`) a sensitive
  app's window whose door to axKit Tools is open keeps it too (axClipboard, axClipboard's CP-6.4, the bundle's `mcp.md` MC-4.6),
  and is then an ordinary window, not on top of every program as the hotkey shows it (`AxKit.Core/HotkeyWindow`);
  axOpen is not sensitive, so this changes nothing here: its window is on top of
  every program while it shows, as the Start menu is.

### AS-4 The hotkey

- AS-4.1 One system-wide key, `RegisterHotKey` on the background process's own window, registered before the window
  is made (AS-1.1), Ctrl+Shift+Space unless the
  user set another. Pressed while axOpen is hidden, it shows the window in front with the focus in the field (the
  process that receives a hotkey may take the foreground); pressed while the window shows, it hides it. Every
  showing, by the hotkey or by a second start, is the same, the first after a start with `--hidden` included: the
  window is activated, the focus in the field, and NVDA says the field. The window is made top-most (AS-3.1) as it
  shows, never as it is made: made top-most with its handle, the hidden window of a start with `--hidden` was the
  active one before anything showed it, Windows sends no activation to a window that is active already, and the
  first press after a sign-in was silent (the maintainer's reports of 2026-12-15 and 2026-12-19). The log says
  "Shown without an activation" of a showing that came without one. And the window is shown before it is activated:
  it shows without an activation, top-most already (put there without activating it), and only then takes the
  front, which activates it and brings the focus into the field. NVDA takes the focus of the field only while the
  field's window belongs to the window in front or is on top of every program, and when not, drops it for good.
  While the showing itself activated the window, the focus came into the field before the window was the one in
  front, and the first showing after a start with `--hidden`, which makes the controls and takes a tenth of a
  second, was activated, focused and not spoken. Top-most before the showing alone made it spoken one time in
  three; in this order it was spoken eight times of eight (the passes with NVDA of 2026-12-19,
  `tests/nvda-scripts/axOpen-first-showing.txt`, which hears it in every pass).
- AS-4.2 **Options → Hotkeys → Search programs…** (Options → Hotkey… until the two keys of AS-4.4 came): a notice
  "Hotkey" with one field, "Press the new key", that takes the next key
  pressed with its modifiers and shows it as a menu would ("Ctrl+Alt+K"); a key without Ctrl, Alt or the
  Windows key, or Escape, Enter or Tab alone, is not taken ("Use Ctrl, Alt or the Windows key with it"). Enter
  saves: the old key unregistered, the new one registered, "Hotkey Ctrl+Alt+K"; a key another program holds
  says "Ctrl+Alt+K is taken by another program" and the old key stays. Escape keeps the old key.
- AS-4.3 A hotkey that cannot be registered at start (another program took it) shows the window once with the
  notice "The hotkey Ctrl+Shift+Space is taken by another program. Options, Hotkeys, to choose another.", so that the
  user is never left with a launcher that cannot be reached.
- AS-4.4 **Add a task, and a key of a thing to come** (the maintainer's word of 2026-12-20: "you can place a
  placeholder string spoken on / that says this will soon run an automation and yes please use . to be the quick add
  task and i guess that needs to be built so place a placeholder spoken message on that one too"; and, of a window
  with a sentence, "no can you just play a stnrhesized speech wab file on thoe keypresses? i just want something to
  help us remember what will be there and break my achelp muscle memory"). Beside its own, axOpen, the launcher that
  always runs, holds two system-wide keys (`HotkeyForm.ExtraHotkeys`), each registered as the first one is, no
  keyboard hook:
  - **Add a task**, **Ctrl+Shift+Period**: axList started with `--quick-add`, in a start of its own as axOpen starts
    any app, which comes up in its form Add a task alone (axList's SPEC TK-10; built the same day, the maintainer's
    "Build it now"); axOpen allows the start to take the front, and shows nothing of its own. A start Windows
    refuses (a policy, an antivirus) is heard where the key was pressed (bundle AX-7.3e, the maintainer's decision of
    2026-12-21): the sound of a failure, then "axList did not start" (`StartSettings.AddTaskNotStarted`, one fixed
    sentence) through the door's `EventDoor.SayOrNotify`, a Windows notification from the hidden window, or said by
    axOpen when it is in front with the focus; Windows' error number is in the log alone. Held by `AddTaskKeyTests`
    (no script can make Windows refuse a start).
  - **Run an automation**, **Ctrl+Shift+Slash**: running an automation from any program, not built yet. Until then a
    press raises its kind of event, `AutomationSoon` (bundle `docs/axKit/events.md`), and does nothing else: no window
    shows, nothing takes the focus, nothing starts, and a shown axOpen keeps its field and its list as they were. The
    kind's sound is a recording of Windows' own voice saying "This will soon run an automation"
    (`AxKit.Core/Audio/SpokenSounds`, made once by `tools/spoken-sound.ps1`), since NVDA does not speak a program that
    is not in front; a sound given to the kind at the maintainer's ask, in the words above. A WAV file named
    `automation-soon.wav` in the sounds folder replaces it, as any sound's file does (AX-7.12). Add a task had the
    same kind of placeholder, a kind of event of its own and the voice "This will soon add a task", until its form was
    built.
  Each key is the user's to change or turn off under Options → Hotkeys, by its name
  (Turn it off in its notice, kept as an empty text, which stays off); a key Windows refuses is named in the notice
  of AS-4.3 by its own name. Period and Slash were axHelp's until the same day (docs/axHelp/SPEC.md HE-4.2), which
  takes a file that still holds them over to its new keys before it registers anything, so the two apps never ask
  for one key. In a test run neither default is registered (`HotkeyForm.RegisterKey`, `BundleKeys.SystemWide`), and
  a second start's `--task-key` or `--automation-key`, taken only in a test run (`AxOpenApp.Requests`) and compiled into the Test build alone
  (`docs/axKit/test-build.json`; Release has none of it), does
  what the key does, the window scripts' door (`tests/scripts/axOpen/07-keys-that-come-soon.txt`, and for Add a task
  `tests/scripts/axList/33-add-a-task-from-anywhere.txt`); a first start with one runs hidden and has the key pressed
  right after its keys are registered and before its window is made (`HotkeyForm.PressAtStart`), the press that waits
  for the window (AS-1.1; `tests/scripts/axOpen/08-a-key-pressed-before-the-window.txt`); any other start
  refuses them as unknown arguments.
- AS-4.5 **The selection as the words searched** (the maintainer's answers of 2026-12-21: "The text selected in the
  program in front", then "Put it in the search field"; the taking of the selection matching the other apps, axList's
  Add a task and axTemplate's search). The search field's key, pressed while axOpen is hidden, first reads the text
  selected in the program in front, before axOpen's window takes the front, and the window comes up with it in the
  field as the words searched, selected whole, so that the matches are made from it at once and typing replaces it.
  - It is the bundle's launch sequence (docs/axKit/framework.md FW-6.5), the same as Add a task's: the window in front
    noted and its selection read and made one line by `AxKit.Forms/LaunchSelection`, then the window's own showing.
  - The read is the bundle's one take of the selection (`AxKit.Forms/SelectionInFront`, security record SR-104), the
    same as Add a task's: UI Automation alone, no key sent, nothing in the program selected or changed, the clipboard
    never touched; nothing from a console, from a window of axKit's whose app is sensitive or cannot be told, from a
    field that says it is a password, or from one that gives no text; the selection alone, never the word at the
    caret. It runs off the window's thread and is given up after `SelectionInFront.ReadMs` (1.5 seconds), the time
    Add a task waits too: a program that does not answer holds the window no longer than that, and the window then
    comes up as without a selection. Any failure of the read is no selection.
  - The field has one line, so, as Add a task makes its title, the words are the launch sequence's line
    (`AxKit.Core/LaunchText`, through `ProgramMatch.SearchFrom`): the first line of the selection that holds anything,
    each white space in it one space, the other control and format characters taken out, trimmed, a character still
    unseen (a joiner that joins nothing, a character of private use) written as a list line writes it, "‹U+200D›",
    and then at most `LaunchText.Longest` (200) characters, the codes counted, cut between two characters as seen and
    never inside a code, the same for every app of the sequence (it was whole, however long, until the sequence was
    shared on 2026-12-21: a page selected by mistake is not read out whole).
    In the hidden window the field holds nothing: it is emptied as the window hides, but for a start's hide, which
    keeps it for the showing again after a start that failed and empties it once the start went through.
    With nothing selected, or nothing that may be taken, the field opens empty, as before.
  - The words put in are said as typed words are, by the same path and with no case of their own (the maintainer's
    decision of 2026-12-21: "both my typed searches and the inserted selection should both say no matching programs.
    since the text is selected on insertion it can just do whatever the screenreader does at that point"): NVDA reads
    the field as it takes the focus, with its text, and after the pause the first match, or "No matching programs",
    as Say the first match while typing says (AS-3.2); nothing else. The opening's sound is the window's own, after
    the read.
  - Nothing of the text is handed to the program started; the log says whether a selection was taken and how long
    the read took, never the text (AS-5.5).
  - Only the key from hidden takes: pressed while the window shows, it takes nothing (with the focus in the window it
    hides it, AS-4.1); a press while the read runs is passed over; a read that ends after the window was shown
    meanwhile, or closed by Quit or an update, shows nothing, and a window shown keeps what was typed in it; nothing
    is taken when a window of axOpen's own process is in front, nor by a second start's showing, nor in a test run
    from a window that is not the run's own (as Add a task's). In a test run `--search-key <words>`
    (`AxOpenApp.Requests`, compiled into the Test build alone, `docs/axKit/test-build.json`), as a second start's hand-over or as a first start, which runs hidden and comes up with
    them once its window is made, brings the window up with those words as if the key had taken them, the window
    scripts' door
    (`tests/scripts/axOpen/10-the-selection-searched.txt`); the taking itself is the NVDA plan's, by ear.

### AS-5 Settings, menus, keys, texts

- AS-5.1 `%APPDATA%\AxKit\axOpen.json` (AX-5.3): `hotkey` (the key as text, "Ctrl+Shift+Space"), `addTaskHotkey`
  and `automationHotkey` (AS-4.4: each a key's text, "Ctrl+Shift+Period" and "Ctrl+Shift+Slash" at first and for a
  file written before them, the empty text for none, which stays none; a text that is no usable key is its default
  again, `HotkeySettings.KeyOf`), `startWithWindows`
  (on), `sayFirstMatch` (on), `starts` (each program's display name and how often axOpen started it, for the order),
  and the window base's font, update check and window fields (the place is saved as every window's and never
  restored: the window is centred each time it shows).
- AS-5.2 Menus (AX-9.1, the bundle's eight): **Session (S):** Refresh programs F5 | ─ | Hide Escape |
  Quit axOpen. **Actions (A)** and **Navigation (N):** one item each saying there is nothing yet. **Context (C)**, the
  program the selection is on (AX-9.11): Start Enter | Start as administrator Ctrl+Shift+Enter | Open file location
  Ctrl+O | Information F8. **Options (O):** Hotkeys ▸ (Search programs… | Add a task… | Run an automation…, AS-4.4) | Text ▸ (Font… |
  Larger text | Smaller text | Windows text size) | General ▸ (Start with Windows ✓ | Say the first match while typing
  ✓) | Developer ▸ (Open settings file). **Window (W)**, **axKit (K)** (AX-9.1).
  **Help (H):** Command palette… F1 | Keyboard shortcuts | User guide | ─ | Windows resources ▸ (Keyboard shortcuts in Windows). Every
  item has a mnemonic (AX-7.4).
- AS-5.3 Keys (AX-8). Bundle-wide: F1 and Ctrl+Comma, the command palette with the keys, Ctrl+Plus, Ctrl+Minus, Ctrl+S ("Nothing to save here", the
  window base's answer in a window without a document, AX-8.2), Page Up and Page Down (in the field,
  AS-3.3), Alt+F4 (hides, AS-3.4). Window-specific (`AxOpenKeys`): Up, Down, Ctrl+Home, Ctrl+End (in the field,
  AS-3.3), Enter,
  Ctrl+Shift+Enter, Ctrl+O, F8, F5, Escape. The hotkey is a setting, not in a table; the collision test covers
  the table, and a Hotkey notice refuses a key of the table only when it has no Ctrl, Alt or Windows key (AS-4.2).
- AS-5.4 Announcements, one UI Automation notification each on the field, or on the notice while one shows (AX-7.3):
  "<name>, n of m", "No matching programs", the edge earcon, "<name>, desktop program, <path>" / "<name>, Store
  app", "Programs refreshed, n programs" (F5), "Could not start <name>: …", "Cannot start as administrator", "No file
  location for <name>", "Hotkey <key>", "<key> is taken by another program", "Text size n", "Nothing to save here"
  (Ctrl+S); a key of AS-4.4 has its recorded voice and no words. The notices: each key's Hotkey notice, the
  hotkey taken at start, Keyboard shortcuts, User guide, About, the update notice.
- AS-5.5 The log is `%LOCALAPPDATA%\AxKit\logs\axOpen.log`: the start, the hotkey registered or refused, the count of
  programs read, a start that failed with Windows' message, each showing and each hiding with its reason (Escape, the
  hotkey, a program started, or the process that came to the front, for a hide nobody asked for, as the bundle's log
  names a program, bundle AX-5.1a: its kind and its name's length, its program file's name only while Options,
  Developer, Detailed log is on), whether the hotkey took a selection and in how many milliseconds (AS-4.5); never the
  names of the programs started, nor the text taken.

## 5. User interface

The menu bar; the search field; the list of matches under it; the status bar. The notices are the bundle's overlay in
place of the field and the list (AX-7.2). The window has the accessible role Window (AX-7.1); it is about a quarter of
the screen's width and twelve lines of the list high, under the menu bar at that width: a window narrower than the
bar's eight menus has the bar in two rows or more, all eight menus on it (bundle AX-9.1), and the field under the last.

## 6. Architecture

```
src/AxOpen.Core/    class library (net10.0): ProgramEntry (display name, parsing name, kind, target, app verb, from
                     what the shell gives or from an app of axKit), ProgramMatch (the matching and the order of AS-2.2,
                     the list's lines of no match and of the first read, the words searched from a selection of
                     AS-4.5), StartSettings; references
                     AxKit.Core (whose Hotkey is a key as text and back with the rule of AS-4.2, and whose SignInStart
                     is the Run key's value)
src/AxOpen/         class library (net10.0-windows): AxOpenApp (Run, Usage, the one-instance hand-over), StartForm
                     (the window, on AxKit.Forms' HotkeyForm, which holds the hotkey, the hiding and the foreground:
                     the field, the list, the menus, and the keys as commands of one list), AppsFolder (the shell's
                     Applications folder read through IShellItem and IEnumShellItems, and the start through the
                     shell), AxOpenKeys, HelpText; references AxOpen.Core, AxKit.Core, AxKit.Forms
tests/AxOpen.Tests/ ProgramMatchTests (the order, the words, accents, the kinds, the words from a selection),
                     StartSettingsTests (the settings, the two keys of AS-4.4), StartSelectionSourceTests (AS-4.5's
                     take read from the window's source), AddTaskKeyTests (Add a task that did not start, heard
                     from behind, read from the window's source);
                     the hotkey's text both ways and its refusals are tests/AxKit.Tests' HotkeyTests
docs/axOpen/        this spec, user-guide.md (embedded), nvda-test-plan.md, data-flow.md (written by
                     tools/data-flows.ps1)
```

`AxKit.Forms/AppMessage` has the verb `show` and `SendTo`, a hand-over to a window the caller found: axOpen's is
hidden, so the Window menu's list of visible windows does not have it, and the starting process finds it by its title
and program file (`HotkeyForm.FindRunning`, `ThisProgram.Runs`: the same AxKit.exe, so that a test run's axOpen and
the user's own from another build never take each other's hand-over), one axOpen being held by the mutex `Local\AxKit.AxOpen` (`AppPaths.OneAtATime`:
with a mark of the run's folder in a test run, so that a run's axOpen and the user's never count as one). The installer stops
axOpen before it changes anything, starts it hidden afterwards, and its removal deletes the Run value.

## 7. Design decisions

- **AS-D1 The Start menu's list, through the shell.** `shell:AppsFolder` is the one list that holds the desktop
  programs and the packaged apps together, with the names the Start menu shows, and the shell starts either kind from
  its parsing name. Reading the Start menu folders' shortcuts would miss Settings, Calculator and every Store app.
- **AS-D2 The caret stays in the field.** The user's words: "i want to keep the cursor in the input field so i can keep
  typing or delete characters even while using up and down to select the program to launch". The list never takes
  the focus; Up and Down are the field's keys to the list, and each move is said through one notification, since
  NVDA does not follow a selection in a control without the focus. The field has one line, so Up and Down have no
  meaning of their own there.
- **AS-D3 A background process with a hidden window.** A global hotkey needs a process that runs: `RegisterHotKey`
  on a window of a process started at sign-in (a message-only window, made before the window the user sees, so that
  the key answers before that window is ready, AS-1.1), the window hidden until the key. No tray icon and no taskbar button:
  the hotkey and the Start menu entry are the ways in, Quit axOpen the way out.
- **AS-D4 The hotkey is the user's.** The user's ask of 2026-10-22: a setting chosen in the app, Ctrl+Shift+Space at
  first, with no Alt and no Windows key. Not Ctrl+Alt+Space: Windows Magnifier holds it (a preview of the whole
  desktop) while it runs. Not Windows+Alt+Space: the Alt reaches the program in front before axOpen comes up (its
  menu bar). Not Win+Space, which the user wished for next: it is Windows' own (the input language). Not Caps Lock with a letter, which was asked for
  and ruled out: Caps Lock is no modifier for `RegisterHotKey`, a keyboard hook is not allowed (AX-7), and it is
  NVDA's key in the laptop layout.
- **AS-D6 The Run key, not a Startup shortcut.** One registry value that axOpen writes and removes itself as the
  setting flips, plain .NET (`Microsoft.Win32.Registry`), in the place Task Manager's Startup apps lists; a shortcut
  would need the shell's link interfaces for the same effect.
- **AS-D5 The name.** axOpen, chosen over AxLaunch and AxRun: a stand-in for the Start menu's search.
- **AS-D7 A simple list of apps.** What was closed lately in an axKit window (AS-2.5, the user's ask of 2026-11-22) was taken out of the search on 2026-12-18 at the maintainer's word, "just a simple list of apps": the files and folders among the programs were confusing. A recent file is found in the app that opens it, through that app's recents, and the Window menu's Recently closed (AX-9.4) is as it was. Recent files and recent folders become lists of their own in axOpen, each on its own key ("In 7"). The number AS-2.5 is not used again.
- **AS-D8 The apps of axKit are in the list.** The maintainer's ask of 2026-12-18: some apps of axKit were not found by axOpen's search. The list was the shell's Applications folder alone, and the Store's package has a Start menu entry for eight apps (the `StoreEntry` marks of `Dispatch.Apps`), a copy that is not installed none. The apps now come from `Dispatch.Apps` at each read, one row for each, started by their verb (AS-2.3) and never as administrator; nothing is kept in a file and no setting is added.

## 8. Testing

- `tests/AxOpen.Tests`: the matching and its order over a fixed list of names (starts, word starts, words in any
  order, accents, the start counts, an empty text), the settings and the two keys of AS-4.4; the hotkey text both ways
  and the refused keys are `tests/AxKit.Tests/HotkeyTests`.
- `docs/axOpen/nvda-test-plan.md`: the hotkey from axChatCloud, File Explorer and the desktop; typing, Up and Down with
  the caret kept, Backspace, the edge; Enter on a desktop program and a Store app; Ctrl+Shift+Enter; Escape with text and
  the focus given back; Alt+Tab away; Hotkey… with a free key and a taken one; a program installed while axOpen
  runs; Start with Windows across a sign-out; the update in place; the two voices of AS-4.4 by ear.
- `tests/scripts/axOpen/07-keys-that-come-soon.txt`: each key of AS-4.4 raises its kind, the field kept, a hidden
  axOpen left hidden, and Options → Hotkeys holds them.
- `tests/scripts/axOpen/10-the-selection-searched.txt`: AS-4.5 through the scripts' door, a first start's and a
  second start's, the words in the field, selected whole, the first match or "No matching programs" said, typing
  replacing them, a long text cut at the sequence's 200 characters, and the next showing empty again.
- `tests/AxOpen.Tests/StartSelectionSourceTests`: the key takes through the launch sequence's
  `LaunchSelection.TakeAsync` alone, in the hotkey window's `ShowWithSelection` (`AxKit.Forms/HotkeyForm`), the window
  chosen by its `FrontToTakeFrom` with the window's visibility; a read that ends after a showing or a close shows nothing; no match is the sentence alone;
  and no log call names the text. The sequence's own refusals (in a test run another program's window, a shown window, axOpen's own process) and
  its failures are `tests/AxKit.Tests/LaunchSequenceSourceTests`'.

## 9. Open questions

- Leaving out uninstallers and help entries, as some launchers do.
- A tray icon for sighted helpers; recent documents of a program (jump lists); Control Panel and Settings pages as
  entries.
- What NVDA says when the window shows: whether "axOpen (axKit Tools: none) window" before the field is wanted or noise.

## 10. Status

Built: AS-1 to AS-5, with the tests of section 8, the window, the Applications folder read (desktop programs, Store
apps and the shell's own ids), the wiring and the installer. What every NVDA pass found is
`docs/axKit/nvda-test-record.md`; what is owed a hearing is what `tools\owed.ps1` prints.

**Decided and not built** (the maintainer, 2026-12-21 to 2026-12-25; `docs/axKit/plan.md`, phase 3, layer c).
Nothing above changes until it is built. In layer c one small background process holds every key that works in
any program and is the one Startup entry: axOpen's window comes up from it, as axClipboard's, axHelp's and
axTemplate's launcher do, the launch sequence (AS-4.5) its contract. That process has no window (2026-12-31).
Running an automation from any program (AS-4.4, Ctrl+Shift+Slash) is axWorkflow's, in release 6 (the maintainer,
2027-01-01; `docs/axWorkflow/SPEC.md`, "In 7"). The recent
files and the recent folders, of 2026-12-31, are "In 7" above.
