# axProcess — Specification

axProcess is an app of the axKit bundle (`docs/axKit/SPEC.md`): what runs on the computer, as lists, for a blind
developer who uses the NVDA screen reader. The document is kept in step with the code (a behaviour change updates
it in the same commit). Requirements are numbered `PR-n.m` and decisions `PR-Dn`; the bundle's rules, AX-7
(accessibility), AX-8 (keys) and AX-9 (the Window, axKit and Help menus), are cited by number and not repeated. In axProcess's code and
documents, "SPEC.md" means this file.

## 1. Summary

Task Manager answers "what is using the memory", "what hangs", "what starts with Windows", but its lists are grids
that NVDA reads in part, and its columns move. axProcess is one window with one list that shows one of three lists of this
computer: the running **processes** with their memory and processor use, the **services** with their state, and
the programs that **start** at sign-in. The window is a navigator, as axList's and axMedia's (PR-2.2): the three are
rows of the top level, "This computer", and it starts inside Processes. Arrows explore; Enter shows a row's details
with what can be done to it; Space selects processes and startup programs; Delete ends a process after a question,
and in Startup removes a startup program after one, with rows selected all of them; a startup program is turned
off and on again there as Task Manager does it (PR-5.4). Nothing refreshes by itself: F5 reads the computer again
(PR-D2).

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: a part of axSettings, at layer e of phase 3, in release 6: the programs running, the services and the
  programs that start at sign-in. axSettings has no specification yet, so its whole window is written here.
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary until it joins; then protected, the programs running included.
- **Keeps** (rule 7): axProcess has no database, its settings alone. axSettings keeps the settings, and, encrypted, the
  permissions and the agreements. A permission counts only on the computer where it was given; on another computer, or
  from a backup, everything starts with none (the maintainer, 2027-01-01).
- **Leaves it**: what the user ends, starts, stops or turns off, to Windows.
- **The hold** (rule 6): nothing to hold in the lists of this computer. They show what was read, until F5 (PR-D2).

**The window of axSettings in release 6.** The maintainer's walk through axSettings of 2027-01-01, approved and not built;
it is heard once more on the bench before the build. The sections below tell what is built today; where they say
otherwise, this list is what is built next.

- **The whole of it** (the maintainer, 2027-01-01): axSettings starts on one list: All of axKit, then each app, then
  Permissions, Agreements, Processes, Services and Startup programs. Right goes in, and Left goes back. F8 explains a
  setting. AI and the network are turned on again only here.
- **Settings are forms** (the maintainer, 2027-01-01): the list leads to a page, and the page is a form. A setting that is
  on or off is a check box. One whose two values are not just on and off is a list of radio buttons.
- **On an app's own page** each setting that can follow axKit is a list of radio buttons: As axKit, with axKit's value; On;
  Off (the maintainer, 2027-01-01). So Delete no longer gives axKit's value back.
- **Saving** (the maintainer, 2027-01-01): changes count when the page is saved. Ctrl+Enter saves. Escape leaves, and asks
  first if something changed.
- **Options** in each app stays, and shows that app's part (the maintainer, 2027-01-01).
- **Permissions and agreements** (the maintainer, 2027-01-01): every permission is in one place, and so are the command
  lines the user agreed to. The user takes them away there.
- **Keys** (the maintainer, 2027-01-01) are changed in one file of the user's own, which is opened from here. Each key that
  works from any program can be switched off here.
- **The master password** (the maintainer, 2027-01-01) is made and changed here, and typed twice each time. Both fields have
  the command to hear it (`docs/axPass/SPEC.md`, "In 7"). When it is changed, axSettings changes it on the encrypted files
  and lists any that still have the earlier one. Earlier ones have a database of their own in axVault, Old master
  passwords.
- **Processes** (the maintainer, 2027-01-01): what a row says is typed by the user, names with commas. It starts as today:
  the name, the memory, the processor use and the number. Delete ends a program after a question that starts on Leave it,
  and Ctrl+Delete does the same.
- **Services** (the maintainer, 2027-01-01): a service is started and stopped. Restart service goes: the user stops it, then
  starts it.
- **Startup programs** (the maintainer, 2027-01-01): turning one on or off is one line to check, in place of two commands.
  Removing one no longer asks, and Ctrl+Z brings it back.
- **Details** are text, with no buttons (the maintainer, 2027-01-01).
- **F9** has the summary of the computer that F7 had (the maintainer, 2027-01-01).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6). No program
  reads or controls axSettings (the maintainer, 2026-12-31).
- **What goes** (the maintainer, 2027-01-01): axProcess as an app of its own, and starting in the processes. Alt+1, Alt+2 and
  Alt+3 for the three lists. The Hotkey settings inside the apps. The setting to look for updates at the start: axNetwork
  looks when the user asks. The settings of KeePass. The settings start fresh.
- **Ctrl+L** locks axSettings, as it locks axVault (the maintainer, 2027-01-01).
- **Built-in workflows**, all eight (the maintainer, 2027-01-01):
  1. Find out what slows the computer, and end it.
  2. See whether a service runs, and start it.
  3. Keep a program from starting with Windows.
  4. Make axKit as you like it, everywhere or in one app.
  5. Change a key, and test it.
  6. Stop AI or the network for all of axKit, and start it again.
  7. Let programs into one app for good, and close it again.
  8. Make your master password, unlock and lock.

## 2. Goals and non-goals

- **G1 The questions Task Manager answers.** Which process uses the most memory or processor time, end one that
  hangs, see which services run and start or stop one, see what starts at sign-in and turn it off, on again, or
  remove it.
- **G2 One list, the facts in the words**: "chrome, 350 MB, 2% CPU, process 1234". A list box, which
  NVDA reads best; no grid, no columns.
- **G3 Nothing moves under the reader** (AX-7.3): the list changes on the user's F5 or command, never on a timer.
- **G4 Windows' own APIs, nothing else** (B-10): the processes through .NET, the services through the Service Control
  Manager by P/Invoke, the startup programs from the registry's Run keys, the Startup folders and the state Windows
  keeps for the Store apps' startup tasks.
- **Non-goals.** Performance graphs, per-process network and disk use, GPU, users, the details of threads and
  handles, changing a process's priority or affinity, adding a startup program or editing one's command, changing
  the startup programs of the whole computer (they need administrator rights, PR-5.5), removing a Store app's
  startup task (PR-5.9), scheduled tasks, anything that needs administrator rights to read. Several computers.

## 3. Scenarios

1. Start axProcess (Start menu, `axProcess`, the Window, axKit and Help menus): "This computer, axProcess (axKit Tools: none) window", then "Processes, 214
   list, chrome, 1.2 GB, 3% CPU, process 9120, 1 of 214": the list sorted by memory, the largest first.
2. Down to a program that hangs, Delete: the notice "End notepad (process 4410)? Anything unsaved in it is lost." with
   End process and Cancel; Enter: "Ended notepad"; the list is read again.
3. F7: "214 processes. Memory 9.1 of 15.9 GB in use, 57%. Processor 12%".
4. Alt+2: "Services, 280 list, Windows Update (wuauserv), running, manual, 1 of 280". Enter on a stopped one: its
   details with Start, and a "needs administrator rights" notice when Windows refuses.
5. Alt+3: "Startup, 9 list, OneDrive, enabled, current user's Run key". Enter: the command and where it is set.
6. An installer set KeePassXC to start at sign-in, and its window gets in the screen reader's way. Alt+3, type `kee`,
   Shift+F10, Turn off: "KeePassXC turned off: it no longer starts with Windows"; the line reads "KeePassXC, disabled,
   current user's Run key". Or Delete: the question "Remove KeePassXC from the programs that start with Windows?",
   Cancel the default; Alt+R: "KeePassXC removed from the programs that start with Windows".

## 4. Functional requirements

### PR-1 Launch

- PR-1.1 `AxKit.exe process`; the console command `axProcess`; the Start menu entry "axKit axProcess". No File Explorer
  entry. Any argument is reported with the usage text (`AppHost`).
- PR-1.2 `AxProcessApp.Run(args)` is the entry point (AX-1.7): the host's log (`axProcess.log`), crash handling,
  `--help` and `--version`, the settings (`axProcess.json`), then `ProcessForm`.
- PR-1.4 Closing the window puts axProcess in the Window menu's Recently closed list, by its name, since it holds no file
  (AX-9.4); Enter there starts it again.
- PR-1.3 axProcess runs as the user, never elevated. What Windows refuses to a user (ending a system process,
  starting most services) is said as such (PR-3.3, PR-4.3).

### PR-2 The window

- PR-2.1 From the top: the menu bar; the list, named with what it shows and its count ("Processes, 214", "Services,
  280", "Startup, 9"; "This computer, 3 lists" at the top); the status bar. A notice takes the list's place while it shows (AX-6.4). The focus starts in the list.
- PR-2.2 **Levels** (a navigator, the bundle's item window, `docs/axKit/framework.md` FW-4.6; PR-D1). The top level, "This computer, 3 lists", has three rows, Processes, Services
  and Startup, each with its count once it has been read ("Processes, 214"). Right or Enter on one goes into it; Left
  or Backspace in a list goes up, onto the list left ("This computer, 3 lists, Processes, 214"); Left at the top and
  Right on a row of a list play the edge sound. The window starts inside Processes, so that the common use costs no
  key. Alt+1 Processes, Alt+2 Services and Alt+3 Startup go straight into a list from anywhere (Navigation;
  bundle AX-8.14); the key says the list's name and the row you are on, "Startup, 9.
  OneDrive, enabled, …", also when that list already shows (axChatCloud D26). Tab and Shift+Tab are the bundle's
  focus keys and come back to the list, as in every navigator without a second pane. A list is read the first time it is gone into and on F5; each
  keeps the row it was left on by its key (the process ID, the service's name, the startup entry's name and place),
  across a refresh and across a visit to another list. Space selects processes and startup programs (bundle
  AX-8.16; PR-3.3a, PR-5.6a); a service is not selected, since nothing here acts on several services, and says so.
- PR-2.3 F5 reads the list shown again, on a background task (AX-7.5), and says "Refreshed: <the list's name>"; at
  This computer it reads all three, so that each row has its count.
  While a read runs the status bar says "Reading…" and a second F5 says "Working…".
- PR-2.4 The title is "This computer, axProcess" (bundle AX-9.6, the maintainer's word of 2026-11-26). The status bar's left label is the list's name, the right one the
  memory in use ("Memory 57% in use"). No AccessibleName, no Spring (`StatusLayout`).
- PR-2.5 F7, the bundle's read in full, says the summary: the number of processes, the memory in use of the total and its percentage, and the
  processor's use over the last read ("214 processes. Memory 9.1 of 15.9 GB in use, 57%. Processor 12%").
- PR-2.6 Up or Home on the first item and Down or End on the last play the bundle's edge earcon (`Sounds.Edge`), since the
  key moves nothing (as axFile's AF-3.6), and the item the list stays on is said again (bundle AX-8.6). Ctrl+C copies the selected item's line ("Copied"); Ctrl+F finds an item by its text, F3 and Shift+F3 the next
  and the previous, wrapping once (the bundle's find in a list).

### PR-3 Processes

- PR-3.1 Each process is "<name>, <memory>, <n>% CPU, process <id>": the name without `.exe`, the working set
  ("350 MB", "350.4 MB", "1.2 GB", "900 KB": the bundle's `AxKit.Core/FileSize`, one decimal from megabytes up, the format every app says sizes in), the processor use over one second, rounded to a whole percent of the whole computer
  ("0% CPU" for an idle one; left out for a process Windows does not let the user measure), and the process ID.
- PR-3.2 Sort by ▸ Memory (the default), Processor, Name (Options; the choice is kept, PR-7.1; the navigator's Sort by, bundle AX-8.17, with these three orders, which are of the processes: services and startup programs stay by name whatever is chosen; Options → Filter… is the navigator's too, in all three lists). Memory and processor
  sort the largest first; ties go by name.
- PR-3.3 Delete, or Context → End process, asks "End <name> (process <id>)? Anything unsaved in it is lost." with End
  process and Cancel. When the process is a screen reader's (a closed table in `ProcessEnd`: nvda, jfw, Narrator; compared
  without case and without ".exe", so "nvda_helper" is none), or, for End process tree, the tree holds one, the text
  begins with one more sentence: "This is the screen reader: speech stops when it ends." Nothing else of the question
  changes, and Cancel stays where the answers start. End runs `Process.Kill` on a background task, says "Ended <name>" and reads the list again. End
  process tree (Context → End process tree) ends its child processes too, with the question "End <name> and the
  processes it started?". A process that is already gone says "<name> has already ended"; one Windows refuses says
  "Could not end <name>: access is denied. It may need administrator rights". axProcess's own process is refused:
  "That is this window: close it with Alt+F4". End process tree on a process that started this window, itself or
  through the processes between, is refused in the question's place, since ending that tree would end the window
  that asks: "<name> started this window, so ending it with the processes it started would end axProcess too. End
  process ends <name> alone" (`ProcessEnd`; where Windows' own end of a tree refuses it too, the same words are said,
  never "<name> has already ended"). Who started whom is Windows' record of the starting process's id, and an id alone is not
  enough: the process that started one may have ended and its id gone to a process started later, on which End
  process tree would be refused wrongly. So a process counts as the one that started another only when it was
  running first (by the two start times; where Windows gives no time the id counts, and the tree is not ended).
  The start times are on the wall clock, which can be set back between two starts: a parent that reads younger
  than its child by five seconds or less still counts as its parent, and the refusal stands
  (`ProcessEnd.ClockDoubt`); the limit is a clock set back by more than that between the two starts, which still
  makes a real ancestor read as a stranger. When Windows could not end every process of a tree: "Not every process
  <name> started could be ended: 2 could not, <Windows' first reason>".
- PR-3.3a **Several processes** (AX-8.16). With processes selected, Delete acts on the selected ones,
  wherever the row you are on is (one selected process too, never the row you are on in its place):
  one selected is asked about as in PR-3.3; with two or more Delete asks once, "End 3
  processes?", with "Anything unsaved in them is lost." and each by its name and process ID (when one of them is a
  screen reader's, by the table of PR-3.3, the text begins with one more sentence, "One of these is the screen reader:
  speech stops when it ends."; otherwise it is unchanged; this question ends each process alone, never its tree); End processes ends each
  on a background task and says one sentence, "Ended 3 processes", or "Ended 2 of 3 processes." with the sentence of
  each that could not be ended; the selection is given up and the list read again. With this window among the
  selected nothing is asked: "This window is among the selected: deselect it first, or close it with Alt+F4". End
  process tree acts on the row you are on alone.
- PR-3.4 Enter, or Context → Details, shows a notice titled with the process's name: the process ID, the memory, the
  processor use, the program file, the start time and the number of threads, each on its own line, those Windows lets
  the user read; with the buttons End process, Show program in axFile and Close (the default and the cancel button).
  Both buttons act on the process the details are of, also when the row under the arrow keys has changed since;
  the same holds for a startup program's details (PR-5.3).
- PR-3.5 Ctrl+E, or Context → Show program in axFile, opens axFile on the program file's folder with the file selected
  (`WindowMenu.Start`); "Windows does not say where <name>'s program is" when it cannot be read.

### PR-4 Services

- PR-4.1 Each service is "<display name> (<name>), <state>, <start type>", the name once when the display name holds it already ("ActiveX Installer (AxInstSV)") or is it: the states running, stopped, starting,
  stopping, paused; the start types automatic, automatic (delayed), manual, disabled. Sorted by display name.
- PR-4.2 Enter, or Context → Details, shows a notice titled with the display name: the name, the state, the start
  type, the process ID while it runs, with the buttons Start (while stopped), Stop (while running and it accepts a stop),
  Restart (while running), Close.
- PR-4.3 Start, Stop and Restart go to the Service Control Manager on a background task and wait up to 30 seconds for
  the new state: "Started <display name>", "Stopped <display name>", "Restarted <display name>", "<display name> is
  still starting" (or "still stopping" for a stop) when the wait runs out. A refusal is "Could not start <display name>: access is denied. Services
  need administrator rights to start and stop"; other errors are Windows' own message.

### PR-5 Startup

- PR-5.1 The list holds what starts at sign-in from the five usual places: the Run key of the current user, the Run
  key of the computer and its 32-bit twin, the user's Startup folder and the Startup folder of all users; and the
  startup tasks of the Store apps (PR-5.9). Each is
  "<name>, <enabled or disabled>, <place>"; the place is "current user's Run key", "computer's Run key", "computer's
  Run key (32-bit)", "your Startup folder", "all users' Startup folder". Sorted by name. A file of a Startup folder
  is named without its extension and is a row of its own by its whole file name: `sync.lnk` and `sync.bat` of one
  folder are two rows, also when the list keeps the selection, and two files of
  one folder that share a name are each named with the extension, "sync.lnk, enabled, your Startup folder" and
  "sync.bat, enabled, your Startup folder", so that the rows, the question before a removal and its sentence tell
  them apart (`StartupList.FolderNames`).
- PR-5.2 Disabled is what Task Manager's Startup tab set: the entry's value under the matching `StartupApproved` key
  has an odd first byte. Without such a value the entry is enabled.
- PR-5.3 Enter, or Context → Details, shows a notice titled with the name: the command, the place, enabled or
  disabled, and the program file read from the command (the quoted path, or the text up to `.exe`); Show program in
  axFile (also Ctrl+E) opens it. The notice's buttons: Turn off (an enabled entry) or Turn on (a disabled one),
  Remove, Show program in axFile, Close (the default and the cancel button).
- PR-5.4 **Turn off and Turn on** (Context; the details' buttons; no key, as a service's Start and Stop) set the
  switch Task Manager's Startup apps tab sets and nothing else: the entry's value under its `StartupApproved` key,
  12 bytes, `02` and eleven zero bytes for on, `03`, three zero bytes and the time as a FILETIME for off
  (`StartupChange.ApprovedBytes`). The key is `...\Explorer\StartupApproved\Run` for a Run key, `Run32` for the
  computer's 32-bit Run key and `StartupFolder` for a Startup folder (the value named after the file, with its
  extension), in the hive of the entry itself: HKEY_CURRENT_USER for the user's entries, HKEY_LOCAL_MACHINE for the
  computer's. Nothing is deleted, the command is not touched, and each undoes the other. Seen on the developer's
  computer on 2026-11-14, read and not written: values of 12 bytes, `03 00 00 00` and a FILETIME, or zeros, in the
  user's key, `06` and zeros in the computer's, each in the hive of its entry. Microsoft does not document the key.
- PR-5.5 **The user's own entries act at once; the whole computer's are refused.** The current user's Run key and
  the user's Startup folder are the user's to change. The computer's Run keys and all users' Startup folder are set
  for every user of the computer (`StartupChange.NeedsAdministrator`), and their switch lies under
  HKEY_LOCAL_MACHINE: without administrator rights nothing is tried, no elevation is asked for (PR-1.3), and the
  window says "<name> is set for every user of this computer: turning it off needs administrator rights. Use Task
  Manager's Startup apps tab, or Settings, Apps, Startup" ("turning it on" for Turn on; for Remove, "removing it
  needs administrator rights. Task Manager's Startup apps tab, or Settings, Apps, Startup, turns it off"), with no
  question before it. An axProcess that was started as an administrator acts on them as on the user's own.
- PR-5.6 **Remove** (Delete in Startup, Context, the details' button) takes the entry out for good, after a
  question: the notice "Remove <name> from the programs that start with Windows?" with the lines "Command <command>",
  "Set in <place>", what is deleted ("The entry is deleted from the Run key for good. The program itself stays on
  the computer.", or for a Startup folder "The file in the Startup folder is deleted for good, not sent to the
  Recycle Bin. The program itself stays on the computer.") and "Turn off is the gentler way: it keeps the entry, and
  Turn on brings it back."; the buttons Remove (Alt+R) and Cancel, Cancel the default and Escape's (the window base's
  `Notice.Ask`, as axPass's deletions). Remove deletes the value of the Run key, or the file in the Startup folder (a
  file that is not in that folder is never deleted), and then the entry's `StartupApproved` value, so that an entry
  of the same name made later is not off from its first day. The file is deleted, not sent to the Recycle Bin: the
  bundle's one Recycle Bin operation is axFile's own (`AxFile.Core`), which another app may not reference (bundle
  5.3); when it moves to the shared code, Remove uses it and the question's line changes.
- PR-5.6a **Several startup programs** (AX-8.16). With startup programs selected, Delete acts on the
  selected ones, wherever the row you are on is (one selected entry too, never the row you are on in its place):
  one selected is asked about as in PR-5.6; with two or more selected, Delete asks once, "Remove 3
  startup programs from the programs that start with Windows?", with what is deleted ("Each entry is deleted for
  good from its Run key or its Startup folder, not sent to the Recycle Bin. The programs themselves stay on the
  computer.") and their names; an entry that cannot be removed here (the whole computer's, without administrator
  rights, PR-5.5) is named in a line of its own, "Not removed, since …", and stays; with only such entries selected
  nothing is asked and PR-5.5's sentence is said. Remove (Alt+R) and Cancel, Cancel the default. Each is removed on a
  background task; one sentence, "Removed 3 startup programs", or "Removed 2 of 3 startup programs." with the
  sentence of each that was not; the selection is given up and the list read again. Turn off and Turn on act on the
  row you are on alone.
- PR-5.7 **One sentence per command, the list in place.** The change runs on a background task (the status bar says
  "Turning off <name>…" meanwhile, a second command "Working…"); then one announcement: "<name> turned off: it no
  longer starts with Windows", "<name> turned on: it starts with Windows again", "<name> removed from the programs
  that start with Windows"; "<name> is already turned off" (or "on") when there is nothing to do; "<name> is no longer
  among the programs that start with Windows. Nothing changed" when the entry went meanwhile; "Could not turn off
  <name>: access is denied. Nothing changed" (or "turn on", "remove") when Windows refuses, and "Could not … <name>:"
  with Windows' message for anything else. After a change, or an entry found gone, the view is read again without a
  word: the selection stays on the entry, whose line now reads enabled or disabled, and after a removal is on the
  entry that followed it (the one before it when it was the last). The words and the decisions are
  `AxProcess.Core/StartupChange`, pure and unit tested; the registry and the folders are `StartupList.Apply`.
- PR-5.8 **No check ever touches what starts with Windows** (the safety rule of this section). The five places are
  one record, `StartupPlaces`: Windows' own, or a stand-in. A window of a test run (`AppPaths.RunMark`: the run's
  secret and folder, `docs/axKit/automation.md`) reads and changes a stand-in of the run's own and never the
  computer's: the registry key `HKEY_CURRENT_USER\Software\AxKit\Runs\<the run's mark>\Startup`, under which the
  same key paths lie below `User` and `Computer`, and the folders `AxKit\startup\yours` and `AxKit\startup\everyone`
  of the run's folder. A stand-in never has administrator rights, so its computer-wide entries are refused as a
  user's are, and a stand-in outside `Software\AxKit` is refused when it is made. The check scripts seed the
  stand-in (a file for a folder entry; a PowerShell step the script writes for the registry, which finds the key from
  the run's folder as `AppPaths.MarkOf` does) and delete its key at their end; a script that fails before its end
  leaves its key under `Software\AxKit\Runs`, which starts nothing. The unit tests exercise the registry and the
  folders on a stand-in of their own (`Software\AxKit\Tests\Startup-<random>` and a temporary folder, deleted at
  the end) and never name the real places for a change: `StartupPlaces.Current`, the window's way to them, appears in
  no test source, and every `StartupList.Apply` of the tests is given the test's stand-in
  (`StartupChangeTests.No_test_names_the_real_places`). So the Startup view of a check shows the stand-in's entries
  and no other, which the scripts expect by their count. The Store apps' tasks (PR-5.9) are read in a test run from
  the same key paths below the stand-in's `User`; their unit tests are on data alone and touch no registry.
- PR-5.9 **The startup tasks of Store apps** (the maintainer's decision of 2026-12-21, "Show and switch"). A Store
  (MSIX) package may declare tasks that start it at sign-in; Windows keeps each one's state for the user under
  `HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\<package family name>\<task id>`,
  the DWORD `State`: 0 off as installed, 1 turned off by the user, 2 on, 3 turned off by a policy, 4 turned on by a
  policy (the shapes seen on the developer's computer on 2026-12-21, read only: the states 0, 1 and 2, names plain and
  as a package's resource with and without `/Resources/`; Microsoft documents no such place, the same one axKit's own
  `StartupTaskState` reads, AX-13.4c). Each task is a row like the others, "<name>, <state>, Store app", sorted among
  them by its name: "Contoso Notes, enabled, Store app"; "<name>, enabled by a policy, Store app" or "disabled by a
  policy" for 4 and 3. A value that is none of the five (another number, another kind of value) reads "disabled",
  the details saying "Disabled: Windows keeps a state for it that axProcess does not know", and is never switched.
  Only a task its package's manifest was read and declares is a row, and so only such a task is ever switched: a key
  that holds a `State` and that the manifest does not name is left out, and so is every task of a package whose
  manifest could not be read (no full name in the family key's `Schemas`, which is never itself a task; no record
  or folder of the package; no `AppxManifest.xml`, one past 4 MB, or one that is no XML). A task a manifest declares
  that has no key with a `State` yet is not listed either, as the rows come from those keys alone (on the
  developer's computer on 2026-12-21 every declared task had its key). The name is the task's display name from
  the manifest, the name Windows' Startup apps page shows; else the package's display name from Windows' record of
  the user's packages (`...\AppModel\Repository\Packages\<full name>`, the full name from `Schemas`); else the
  package's own name, the family name up to its publisher's hash. A name that is a resource of the package is
  resolved by Windows (`SHLoadIndirectString`), and only the package's own resources: the reference is refused,
  and the next name taken, when what follows `ms-resource:` holds any of `{ } @ ?` or a control character, or names
  another package; no package is started and no file of a package is run; the manifest is read as XML text without
  a DTD. A name is the package maker's text: it is cut to 100 characters (at a space past the half where there is
  one, with "…" after it) and any character not seen is written as its code, as the bundle's names are
  (`DisplayText.Visible`), before it is in a row, a sentence, a notice's title or the log. Two tasks that would read
  alike have their task's id after the name, "axKit (AxOpen)". axKit's own three, axOpen, axClipboard and axHelp, are
  listed so when axKit is installed from the Store ("axKit axOpen, enabled, Store app"). Enter shows "Package
  <family name>", "Task <task id>", "Set by its Store app" and the state, with Turn off or Turn on and Close; Show
  program in axFile says "Windows does not say where <name>'s program is". **Turn off** writes 1 and **Turn on** 2,
  as Task Manager does, into the value `State` of the task's own key, which must be there already: the key is never
  made, no other value and no other key is written, and only the user's own hive. What the key holds is read again
  just before the write: a key or value gone is PR-5.7's "no longer among"; already so is "<name> is already turned
  off" (a task off as installed counts as off). Refused before anything is tried, with the refused sound through the
  door and one sentence (bundle AX-7.3c), each also when it is found at the write: **Remove**, "<name> is its Store
  app's own entry, which goes when the app is uninstalled: Turn off keeps it from starting with Windows", no question
  asked, and with several selected it is named in a line of its own, "Not removed, since they are their Store apps'
  own and go when the apps are uninstalled: …"; a **policy's** state, "<name> is set by a policy of this computer,
  which axProcess does not change. Nothing changed"; an **unknown** state, "<name> is in a state axProcess does not
  know, so it is left as it is. Settings, Apps, Startup changes it". A write Windows refuses is PR-5.7's "Could not
  turn off <name>: access is denied. Nothing changed", any other failure "Could not … <name>:" with Windows' message.
  The decisions and the words are `AxProcess.Core/StoreTasks` and `StartupChange`, pure and tested from data
  (`StoreTasksTests`); the read and the write are `StoreTasks.Read` and `StartupList.Apply`, on the window's
  background task as the list's others.

### PR-6 Menus, keys, texts

- PR-6.1 Menus (AX-9.1, the bundle's eight): **Session (S):** Refresh F5 | ─ | Exit Alt+F4.
  **Actions (A):** Summary F7 | ─ | Select all Ctrl+A | Deselect all Ctrl+Shift+A. **Navigation (N):** Processes
  Alt+1 | Services Alt+2 | Startup Alt+3 | ─ | Up to This computer Left.
  **Context (C)**, what acts on the row you are on, by its kind (AX-9.11): on a process, Details Enter | End
  process… Delete | End process tree… | Show program in axFile Ctrl+E | Copy line Ctrl+C | ─ | Select or deselect
  Space | Select to here Shift+Space; on a service, Details Enter | Start | Stop | Restart | Copy line Ctrl+C; on a
  startup program, Details Enter | Turn off | Turn on | Remove… Delete | Show program in axFile Ctrl+E | Copy line
  Ctrl+C | ─ | Select or deselect Space | Select to here Shift+Space; on a list of This computer, Open Enter | Copy
  line Ctrl+C; "Nothing selected" on an empty list. So a process command is never at hand among the services and the
  reverse (the user's ask, 2026-10-24). Context acts on what the keys act on (bundle AX-8.16, the maintainer's word of
  2026-12-19): with rows selected its first line says how many, "3 selected items", End process and Remove act on
  them, and the commands for the row you are on alone (Details, End process tree, Turn off, Turn on, Show program in
  axFile, Copy line) are unavailable.
  **Options (O):** Filter… | Sort by ▸ (Memory ✓ | Processor | Name; the navigator's menu, bundle AX-8.17, with the orders of the processes) | Text ▸ | General ▸ | Developer ▸. **Window (W)**,
  **axKit (K)** (AX-9.1). **Help (H):** Command palette… F1 | Keyboard shortcuts | User guide | ─ | Windows resources ▸ (Task Manager |
  Services). Every item has a mnemonic (AX-7.4). Shift+F10, the Applications key and a right click in the list open
  Context, as Alt and C open it, so that NVDA reads its first item (the window base's `OpenBarMenu`, axFile's AF-D13).
- PR-6.2 Keys (AX-8). Bundle-wide: F1 and Ctrl+Comma, the command palette with the keys, Ctrl+F, F3, Shift+F3, Ctrl+S ("Nothing to save here. F5
  refreshes, Delete ends a process"), Ctrl+Plus, Ctrl+Minus, Alt+F4. Window-specific (`AxProcessKeys`): Alt+1 (AX-8.14),
  Alt+2, Alt+3, F5, Ctrl+E, Ctrl+C, Ctrl+Delete (clear the filter), with the bundle's F7 as the summary, and the navigator's keys (`ItemKeys`, `SelectionKeys`), named in the
  table by what they do here: Right, Left, Backspace, Enter, Delete, Space and the other selection keys, Shift+F10
  and the Applications key, with Up, Down, Home and End at the ends of the list. They act while the list has the
  focus. F2, Ctrl+Z, Ctrl+N and Ctrl+Shift+N, a navigator's rename, undo and new, are no keys of this window, which
  has no use for them. Delete acts by the kind of row: End process on a process (PR-3.3), Remove on a startup
  program (PR-5.6), each on all the selected rows when there are several; on a service "A service is not ended:
  Enter shows it, with Stop where it can be stopped"; on a list of This computer "A list: Right goes into it".
  Ctrl+Enter, the bundle's main action (AX-8.10; the maintainer, 2026-11-26), is End process on a process, with the
  question Delete asks (PR-3.3, PR-3.3a); on a service, a startup program or a list, the edge sound.
  Ctrl+E on a service says "Show program is for a process or a startup program". End process, End process tree, Start, Stop, Restart, Turn off, Turn on, Remove
  and Copy line are marked act (`CommandMark.Act`): a run through axKit Tools asks the user before it runs one (`docs/axKit/mcp.md`
  MC-7.3). So is Details, on a process, a service and a startup program alike, since its notice offers End process, Start,
  Stop, Restart, Turn off, Turn on or Remove (MC-7.0, the gate; 2026-12-23); the user's own Enter is as it was.
- PR-6.3 The F1 text (`HelpText.Shortcuts`) names them all; `docs/axProcess/user-guide.md` is embedded (Help, User
  guide); About is the bundle's (AX-9.9).

### PR-7 Settings, announcements, log

- PR-7.1 `%APPDATA%\AxKit\axProcess.json` (AX-5.3; `ProcessSettings`): `fontFamily`, `fontSize`, `fontBold`,
  `checkForUpdates`, `window`, `sortBy` (`memory`, `processor` or `name`).
- PR-7.2 Announcements, one UI Automation notification each (AX-7.3): the list's name with the row you are on; the
  level's name with the list left, on the way up; the selection's words (AX-8.16) and the sentences of PR-3.3a and
  PR-5.6a;
  "Refreshed: <name>"; "Working…"; the summary; "Ended <name>", "<name> has already ended", the refusals of PR-3.3;
  "Started", "Stopped", "Restarted <display name>", "<display name> is still starting" and the refusals of PR-4.3;
  the sentences of PR-5.7 for a startup program turned off, turned on or removed and of PR-5.5 for one of the whole
  computer; the three refusals of PR-5.9 for a Store app's task, each with the refused sound; "Sorted by memory", "Sorted by processor", "Sorted by name"; "Copied"; "Nothing selected"; the three
  refusals of PR-6.2; "Not found" (find); the bundle's text size and diagnostics announcements. "Working…",
  "Nothing selected" and Space's "Services are not selected: nothing here acts on several of them" on a service
  are refusals of the item window: the refused sound, then the words (bundle AX-7.3c); a Shift key pressed on a
  service is refused as Space is there, the refused sound and those words, the focus staying (AX-8.16); on a list
  of This computer, Space says the item window's own "Nothing to select here".
  Nothing is spoken on an arrow key.
- PR-7.3 The log is `%LOCALAPPDATA%\AxKit\logs\axProcess.log`: the start, the exit, every process ended, every
  service started or stopped and every startup program turned off, turned on or removed, by its name with what it
  came to, and errors.

## 5. Architecture

```
src/AxProcess.Core/    class library (net10.0): ProcessTable (the samples, the processor use between two of them,
                       the rows and their order), ProcessRow, SizeText, ServiceManager (the Service Control Manager
                       by P/Invoke: the list, start, stop, the wait) with ServiceRow, StartupList (the Run keys and
                       the Startup folders, read and changed) with StartupEntry, StartupPlaces (Windows' own places
                       or a test run's stand-in) and CommandLine (the program of a command), StartupChange (which
                       entries need administrator rights, the StartupApproved bytes, the question, the sentences),
                       StoreTasks (the Store apps' startup tasks: their states, names and rows, read; PR-5.9),
                       SystemInfo (the memory, a process's program file and details, by P/Invoke) with
                       SystemTimes (the processors' busy share), ProcessSettings; references AxKit.Core
src/AxProcess/         class library (net10.0-windows): AxProcessApp (Run, Usage), ProcessForm (the window),
                       AxProcessKeys, HelpText; references AxProcess.Core, AxKit.Core, AxKit.Forms
tests/AxProcess.Tests/ ProcessTableTests, ServiceAndStartupTests (labels, order, the processor arithmetic, the
                       command parsing, the StartupApproved bytes, and a read of this computer's lists),
                       StartupChangeTests (the decisions, the bytes and the words from data; turn off, turn on and
                       remove on a stand-in of the test's own, PR-5.8), StoreTasksTests (the Store apps' tasks from
                       data alone, PR-5.9)
docs/axProcess/        this spec, user-guide.md (embedded), nvda-test-plan.md
```

## 6. Design decisions

- **PR-D1 One list with views**: one control to learn, the view's name said on its key.
  **Replaced by levels** (PR-2.2): the bundle is consolidated onto a few window types
  (`docs/axKit/framework.md`), and in the navigator a second content of the list is a level one goes into, not a
  view one switches to (FW-4.6, the maintainer's word on the framework's decisions, 2026-11-22). Still one
  control; the list's name is still said on Alt+1, 2 and 3. What it costs: Tab does not go round the three.
- **PR-D2 No refresh on a timer.** Task Manager's lists change every second, which moves what a screen reader is
  reading; F5 reads again on the user's word, and every command that changes something reads again after it.
- **PR-D3 The processor use over one second.** One reading of a process's processor time says nothing; two, a
  second apart, on a background task, give the share of the last second, which is what Task Manager shows.
- **PR-D4 The startup list changed at the user's ask.** Turning an entry off writes the
  `StartupApproved` keys that Task Manager writes, and the computer's half needs administrator rights; writing is
  the user's ask of 2026-11-14, after an installer set a program to start at sign-in and its window blocked the
  screen reader: Turn off and Turn on (Task Manager's switch, nothing deleted) and
  Remove after a question (PR-5.4 to PR-5.7), for the user's own entries; the computer's are said to need
  administrator rights and are left to Windows' own places, since axProcess never asks for elevation (PR-1.3).
- **PR-D5 Turn off before Remove.** Turn off is reversible and is what Windows itself offers, so it has no question;
  Remove deletes, so it asks, Cancel is the default, and its question names Turn off as the gentler way. A program
  that writes its Run entry again at each start comes back after a removal and stays off after Turn off, another
  reason the question points there.
- **PR-D6 The checks' own start-up places.** A check that turned off a real entry, even one it made itself in the
  real Run key, would be one crash away from changing what the user's computer starts. So the places are data
  (`StartupPlaces`), a test run's are its own (PR-5.8), and the same registry code runs on both.

## 7. Open questions

- Grouping a program's processes into one item ("chrome, 12 processes, 1.2 GB").
- The startup programs Windows keeps elsewhere: scheduled tasks that run at sign-in (the Store apps' tasks are
  PR-5.9).
- Remove through the Recycle Bin for a Startup folder's file, once axFile's operation is shared code (PR-5.6).
- A filter field for the service list, which is long.

## 8. Status

Built: PR-1 to PR-7, with their tests. The window is a navigator (PR-2.2): the three lists of This computer, Space
selecting processes and startup programs, Delete acting on all the selected (PR-3.3a, PR-5.6a). Turn off, Turn on
and Remove in Startup (PR-5.4 to PR-5.8) have unit tests and the check script
`tests/scripts/axProcess/04-startup-turn-off-remove.txt`, run on the test desktop; `06-select-several.txt` checks
the selection. The Store apps' startup tasks (PR-5.9) have `StoreTasksTests` and `07-store-app-startup.txt`, on the
run's stand-in. The test plan is `docs/axProcess/nvda-test-plan.md`. What every NVDA pass found is
`docs/axKit/nvda-test-record.md`; what is owed a hearing is what `tools\owed.ps1` prints.
