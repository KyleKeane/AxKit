# axKit — Bundle Specification

Describes axKit, the bundle of accessible Windows apps (plan: `docs/axKit/plan.md`). Every
requirement is built unless its text says otherwise; this document is kept in step with the code (a behaviour change
updates it in the same commit), and what each release brought is section 7. It covers only what crosses apps. Each
app has its own specification, `docs/<app>/SPEC.md` (section 3). Requirements here are numbered `AX-n.m` and
decisions `B-n`, so that they never clash with an app's `FR-n.m` and `D-n`.

## 1. Summary

axKit is one installed Windows program, `AxKit.exe`, that holds several accessible apps for a blind developer who uses
the NVDA screen reader. Each app is a separate window that starts on its own, has its own Start menu entry, its place in
File Explorer's Open with axKit submenu and its own console command, and all of them share one installer, one updater, one
version number and one release workflow. The apps are **axChatCloud**, the front end for the Claude Code CLI,
**axDown**, a barebones editor for Markdown and text files, **axJSON**, **axTerminal**, **axFile**,
**axMedia**, **axRead**, **axOpen**, **axProcess**, **axList**, **axPass**, **axCalc**, **axClipboard**, **axChatLocal**, a conversation with a language model on a local server, and the others of section 3. The apps of release 7, what each is built from, what joins what and what is
retired are `docs/axKit/apps-of-7.md` (below: the canon), whose twelve rules every app keeps.

## 2. Goals and non-goals

- **G1 One download, one install, one update.** The bundle is a single self-contained executable with the .NET
  runtime inside it, so the zip stays one file of about 70 MB whatever the number of apps.
- **G2 Apps that start apart.** Windows+`axc` and Windows+`axd` each find one app; a folder opens in axChatCloud, a file
  in axDown; each app has its own command word. Nothing about the bundle is in the user's way.
- **G3 Modular code and documents.** A change to one app needs only that app's folders, spec and notes in context.
  This is what makes the repository workable for smaller AI models and cheap to extend.
- **G4 Plain code.** Zero third-party runtime dependencies, as axChatCloud always had, and no coding paradigm that a
  smaller model would struggle to edit: plain classes, static methods, one obvious way to do each thing.
- **G5 Nothing breaks.** axChatCloud behaves as released; every commit builds and passes the tests, and a change to a window is checked with NVDA before it is released.
- **G6 Local first.** Decided 2026-12-31, not built: an app is local or it is connected, whole; a local app makes no
  network request at all; and no window but axAI's holds an AI (canon rules 1, 3 and 5). As built: every standalone
  app has its full utility with the network off. An access layer has the utility
  of its program: axPass's work on the disk, axTerminal's is the commands typed, and axChatCloud's needs
  Claude Code's service, so axChatCloud is the one app that needs the network. axKit's own code makes network requests in
  four places and nowhere else, which AX-11.11 lists, first to fourth, each with its conditions. An access layer reaches the network only
  through the program it runs (AX-11.11), axChatLocal aside, whose program is a server it talks to over HTTP. No
  feature depends on the AI help in the other apps, which is retired (B-15).
- **G7 Three steps, four at most.** No goal takes more than four actions, and ideally none more than three (the
  maintainer, 2026-11-26). An action is one key, one chord or one choice in a list; typing
  a name counts as one. A goal that needs more is a fault of the design, to be shortened, never a matter for the guide.
- **G8 A refusal is said, and the step is offered with informed consent.** (The maintainer, 2026-12-14; a principle
  for the design of every interaction, not yet built: the item "axKit: a step the program behind a chat refused is
  said as refused and offered to the user to run, with informed consent".) When the program behind a window, or a
  guard around it, refuses a step, the window says so in those words: what was refused and by what. It never leaves
  the user to find a command somewhere and carry it to another window by hand. Where the step can be run for the
  user, the same place offers to run it on his behalf, through axKit Tools, and what protects him is informed
  consent, not extra work: the information (who asks, what exactly would run, shown whole, and what it changes)
  and the answers together, in one simple form with buttons, or, during a chat, in the question that stands in
  place of the message field. A full form or notice never opens without an action of the user's; the question of
  a chat may come by itself. The cautions of AX-11.12 hold for every such offer (who wrote it, that axKit checked
  nothing of it, running never where the list starts), each yes is for one run and axKit keeps none (as it writes no yes to a permission question into any settings
  file, `docs/axChatCloud/stream-mode.md` SM-7; decided 2027-01-01, not built: in release 6 axAI keeps a lasting yes of its
  own, AX-11.19), and
  no question that waits for the user's decision is lost: every asker goes through one queue, one question shown
  at a time, kept over a restart (the item "axKit: one queue of the questions that wait for the user").

Non-goals: a plugin system or loading apps from separate files (apps are compiled in); more than one window per
process; an installer that needs administrator rights; setting Windows default programs silently (Windows does not
allow it, see B-9).

## 3. The apps

The apps are named ax and a word, the ax in lower case and the word as it is written, as axChatCloud and axJSON are (the user's rule, 2026-10-23); every app's name is in `docs/axKit/apps.md`, written from `Dispatch.Apps`, and each has its entry below (`InventoryTests` holds the entries to `Dispatch.Apps` both ways). A screen reader then says the name as ax and a word it knows, and an acronym keeps its capitals. Nothing depends on the case: the Start menu, the command palette, axOpen and the console commands (`axchatcloud`) find a name typed in any case, and the code that tells the apps apart by name (a window's title, the Recently closed list, the hand-over) ignores case, so an entry saved under the old spelling still opens. The code keeps the C# spelling of its projects, folders and classes (`src/AxChatCloud`, `AxChatCloudApp`), which no screen reader speaks; `Dispatch.App` holds both, `Name` and `Project`.

- **axChatCloud**: `AxKit.exe chatcloud [<folder>] [options]`, Start entry `axKit axChatCloud`, Open with axKit on
  folders, command `axChatCloud`. Specification
  `docs/axChatCloud/SPEC.md`.
- **axDown**: `AxKit.exe down [<file>]`, Start entry `axKit axDown`,
  Open with axKit on files and Open with for `.md`, `.markdown`, `.txt`, command `axDown`. Specification
  `docs/axDown/SPEC.md`, guide `docs/axDown/user-guide.md`, test plan `docs/axDown/nvda-test-plan.md`.
- **axJSON**: `AxKit.exe json [<file>]`, Start entry `axKit axJSON`, Open with axKit on `.json` files and Open with
  for `.json`, command `axJSON`. The text editor shell axDown is, with JSON's navigation keys and a Format command.
  Specification `docs/axJSON/SPEC.md`, guide `docs/axJSON/user-guide.md`, test plan `docs/axJSON/nvda-test-plan.md`.
- **axTerminal**: `AxKit.exe terminal [<folder>]`, Start entry `axKit axTerminal`, Open with
  axKit on folders, command `axTerminal`. A shell (PowerShell, or cmd) in axChatCloud's window: the output as a
  transcript with exchange blocks, the shell's integration marks for Done and Failed. Specification
  `docs/axTerminal/SPEC.md`, guide `docs/axTerminal/user-guide.md`, test plan `docs/axTerminal/nvda-test-plan.md`.
- **axFile**: `AxKit.exe file [<folder or file>]`, Start entry `axKit axFile`, Open with axKit
  on folders and on files, command `axFile`. A file manager for one folder as one list, Enter the verb (a folder
  here, a file in the user's default program, as in File Explorer), the file operations with Undo and an Actions
  list of every operation. Specification `docs/axFile/SPEC.md`, guide `docs/axFile/user-guide.md`, test plan
  `docs/axFile/nvda-test-plan.md`.
- **axMedia**: `AxKit.exe media [<file or folder>...] [--add] [--new]`, Start entry `axKit axMedia`, Open
  with axKit on sound and video files and Open with for their kinds, command `axMedia`. A player with one queue; a start with paths hands them to the open
  axMedia window (`AppMessage`). Specification `docs/axMedia/SPEC.md`, guide `docs/axMedia/user-guide.md`, test plan
  `docs/axMedia/nvda-test-plan.md`.
- **axRead**: `AxKit.exe read [<file>] [--new]`, Start entry `axKit axRead`, Open with axKit on
  every file and Open with for every file type, command `axRead`. A read-only viewer for
  one text file: the text editor shell in its read-only mode, with axDown's navigation keys; a start with a file
  hands it to the open axRead window. Specification `docs/axRead/SPEC.md`, guide `docs/axRead/user-guide.md`,
  test plan `docs/axRead/nvda-test-plan.md`.
- **axOpen**: `AxKit.exe open [--hidden]`, Start entry `axKit axOpen`, command
  `axOpen`, no File Explorer entry. A program launcher: a background process from sign-in (the Run key) with a
  global hotkey, Ctrl+Shift+Space unless the user chose another, that shows one search field over the Start menu's
  programs, Down and Up through the matches with the caret kept in the field; and two hotkeys of things to come,
  Ctrl+Shift+Period (add a task) and Ctrl+Shift+Slash (run an automation), each a recorded voice that says what it
  will soon do (AS-4.4). Specification `docs/axOpen/SPEC.md`,
  guide `docs/axOpen/user-guide.md`, test plan `docs/axOpen/nvda-test-plan.md`.
- **axProcess**: `AxKit.exe process`, Start entry `axKit axProcess`, command `axProcess`,
  no File Explorer entry. What runs on the computer as one list with three views (processes, services, startup
  programs), read on F5 and never on a timer; a process ended after a question, a service started or stopped, a
  startup program of the user's own turned off, on again or removed after a question.
  Specification `docs/axProcess/SPEC.md`, guide `docs/axProcess/user-guide.md`, test plan
  `docs/axProcess/nvda-test-plan.md`.
- **axList**: `AxKit.exe list [<folder>]`, Start entry `axKit axList`, command `axList`,
  folders in File Explorer's Open with axKit submenu. Tasks and lists as a folder of JSON files, one per item, in a
  navigator like axFile's with a detail pane of the item's typed fields; the item apps' shared shape is
  `docs/axKit/item-apps.md`. Specification `docs/axList/SPEC.md`, guide `docs/axList/user-guide.md`, test plan
  `docs/axList/nvda-test-plan.md`.
- **axPass**: `AxKit.exe pass [<database>]`, Start entry `axKit axPass`, command `axPass`,
  `.kdbx` files in File Explorer's Open with axKit submenu and Open with. A KeePass database in axList's two panes,
  through KeePassXC's command-line tool, which must be installed. Specification `docs/axPass/SPEC.md`, guide
  `docs/axPass/user-guide.md`, test plan `docs/axPass/nvda-test-plan.md`.
- **axCalc**: `AxKit.exe calc`, Start entry `axKit axCalc`, command `axCalc`, no File
  Explorer entry. A calculator as one expression field and a history list: Enter says the answer, the history keeps
  every answer to read back, copy and recall, and Ctrl+I says an answer in hexadecimal, binary and octal.
  Specification `docs/axCalc/SPEC.md`, guide `docs/axCalc/user-guide.md`, test plan `docs/axCalc/nvda-test-plan.md`.
- **axClipboard**: `AxKit.exe clipboard [--hidden]`, Start entry `axKit axClipboard`, command `axClipboard`, no File
  Explorer entry. A clipboard history behind a hotkey (Ctrl+Shift+Comma unless the user chose another): a background
  process from sign-in, as axOpen, on the bundle's `HotkeyForm`, with one search field over the text of every copy;
  Enter pastes into the program that was in front. Specification `docs/axClipboard/SPEC.md`, guide
  `docs/axClipboard/user-guide.md`, test plan `docs/axClipboard/nvda-test-plan.md`.
- **axMCP** (an access layer, AX-11, for MCP servers): `AxKit.exe mcpclient [<folder>]`, Start entry `axKit axMCP`, command `axMCP`: the MCP servers Claude Code knows on this computer and the user's own, in the item apps' window (`item-apps.md`); a server started by hand as a child process on its standard input and output shows its tools, resources and prompts, a tool's arguments are the detail pane's fields, Ctrl+Enter calls it and the result is a notice text; remote servers are listed and not started (its MP-D2). Specification `docs/axMCP/SPEC.md`, guide `docs/axMCP/user-guide.md`, test plan `docs/axMCP/nvda-test-plan.md`.
- **axHelp** (an access layer, AX-11, for Claude Code): `AxKit.exe help [--hidden | <picture>]`, Start entry `axKit axHelp`, command `axHelp`: a background process whose hotkey, Ctrl+Shift+Semicolon (AX-8.11), brings up the conversation, an axChatCloud window on Claude's working folder titled axHelp, on a model of axHelp's own, and whose second hotkey, Ctrl+Shift+Apostrophe, puts a picture of the window in front into it (`docs/axHelp/SPEC.md`).

- **axWorkflow**: `AxKit.exe workflow [<folder>]`, Start entry `axKit axWorkflow`, command `axWorkflow`: the workflows that drive axKit's windows, the automated checks of every app first, read step by step in the item apps' window (`docs/axWorkflow/SPEC.md`).
- **axTemplate**: `AxKit.exe template [--launcher | --hidden]`, Start entry `axKit axTemplate`, command `axTemplate`: the user's templates, each an item of the item format in one folder, with a browser on the item apps' window and a launcher behind a hotkey (Ctrl+Shift+Right bracket unless the user chose another), a background process as axClipboard's, that takes the selection of the program in front with it and puts a template into that program, with two more hotkeys that start from the selected text or word (Ctrl+Shift+Left bracket and Backslash: replace it at once, a new template of it) (`docs/axTemplate/SPEC.md`). The one app with two windows, each of a bundle type (TP-D8).
- **axChatLocal** (an access layer, AX-11, for language model servers): `AxKit.exe chatlocal`, Start entry `axKit axChatLocal`, command `axChatLocal`: a conversation with a language model over a chat API, llama.cpp's server on this computer first or any OpenAI-compatible server, in the bundle's conversation window; the reply arrives as it is written and is spoken a sentence at a time, stopped with Ctrl+I, and every reply is labelled as the model's (AX-11.12). The third and the fourth of the places where axKit's own code makes network requests: to the address the user gave and nowhere else, and the download of one pinned model file from Hugging Face when the user presses Download the model and says yes (AX-11.11). Specification `docs/axChatLocal/SPEC.md`, guide `docs/axChatLocal/user-guide.md`, test plan `docs/axChatLocal/nvda-test-plan.md`.

## 4. Functional requirements

### AX-1 Launch and dispatch

- AX-1.1 The first argument may be a verb naming an app, as `chatcloud` and `down` are (every app's verb is in `docs/axKit/apps.md`, written from `Dispatch.Apps`, the one list, and in the app's entry of section 3). The rest of the arguments go to that app
  unchanged, so `AxKit.exe chatcloud C:\src --record x.vt` starts axChatCloud with `C:\src --record x.vt`.
- AX-1.1a **An app answers to its name and its verb alone**. Everything in the program that finds an app by a word
  goes through `Dispatch.OfVerb` and `Dispatch.ByName`, which read `Dispatch.Apps` and nothing else: a start
  (`Decide`, an open action of axList, the window scripts' `start`), a key the user gave an app (`app-keys.json`), the
  recently closed list, a template's apps, a window found by its title (`AxKitWindows`, the broker of axKit Tools),
  the settings files read for the bundle's settings (`BundleSettings.AppFileNames`, AX-3.1). Each app has one console
  command, one Start entry and one alias in the Store's package, by its name; a restart writes its verb. Any other
  word starts nothing and names no app. Tested in `DispatchTests`, `InstallScriptTests`, `AxKitWindowsTests` and
  `BundleSettingsTests`.
- AX-1.2 Without a verb, a first argument that is an existing folder goes to axChatCloud and an existing file to axDown,
  or to axJSON when its extension is `.json`, to axPass when it is `.kdbx`, or to axMedia when it is a sound or video
  file (`MediaFiles.IsMedia`),
  with the remaining arguments. A path that does not exist is reported with the usage text (a message box, since no
  window exists yet, as `--help` does). Decided 2026-12-31, not built (the maintainer's answer): a folder goes to
  axFile, a picture to axRead, a sound or a video to axFile, and a text or a JSON file to axEdit.
- AX-1.3 Without any argument, `AxKit.exe` starts axChatCloud on the current folder, which is what `axChatCloud` does
  (B-8). axChatCloud keeps its own rule for a current folder that is the program's own folder.
- AX-1.4 `--help` and `--version` answer for the bundle and list the verbs; `AxKit.exe chatcloud --help` is the app's own
  usage text. Two verbs are not apps: `mcp`, the broker of axKit Tools an MCP client starts, with no window
  (`docs/axKit/mcp.md` MC-1.1); and `apps`, with no window either, which writes `Dispatch.Apps` as JSON to standard
  output (each app's name, verb, project, Start menu description, File Explorer submenu entries, file types and Open
  with types), which `install.ps1` builds its entries from (AX-2.2, AX-2.3; `docs/axKit/app-kit.md` AK-4.1). The
  installation keeps that listing as `apps.json`, which an uninstall reads when the program cannot be run.
- AX-1.5 The dispatch is pure code in `AxKit.Core` (`Dispatch`): arguments in, app name and arguments out. It is unit
  tested and has no knowledge of the apps beyond their names.
- AX-1.6 Each process sets a Windows application id before its window opens (`AxKit.AxChatCloud`, `AxKit.AxDown`, `AxKit.AxJSON`, `AxKit.AxTerminal`, `AxKit.AxFile`, `AxKit.AxMedia`, `AxKit.AxRead`, `AxKit.AxOpen`, `AxKit.AxProcess`, `AxKit.AxList`, `AxKit.AxPass`, `AxKit.AxCalc`, `AxKit.AxClipboard`, `AxKit.AxMCP`, `AxKit.AxHelp`, `AxKit.AxWorkflow`, `AxKit.AxTemplate`, `AxKit.AxChatLocal`), so the
  taskbar shows the apps apart and Win+number keys reach the right one.
- AX-1.7 An app is a class library with one entry point, `static void Run(string[] args)` on a class named
  `<App>App`, plus a `Usage` text. `AxKit`'s `Program` only dispatches; the entry point is one call into
  `AxKit.Forms/AppHost.Run`, which owns the log, the crash handling (an exception in a UI handler is logged and shown
  in the window as a notice, or in a message box when no window exists yet), the start and exit lines in the log,
  `--help` and `--version`, and runs the window the app makes from the rest of its arguments (`AppHost.OnePath`
  for an app that takes one file or folder, `AppHost.BadCommandLine` for the rest).
- AX-1.7b Every start that runs a window, hidden ones included, writes one line in its log once its message loop is
  idle for the first time: the milliseconds after the process started at each stage of a closed list
  (`AxKit.Core/StartTimes`, `StartStage`: main, prepared, host, logged, opening, key, made, loaded, shown, idle; a stage
  the start did not pass as a dash; key is a background app's own system-wide key registered, before its window is
  made, docs/axOpen/SPEC.md AS-1.1), then the just-in-time compiler's time and methods until then and the assemblies
  loaded, numbers alone. Each mark is one read of the stopwatch kept in memory; nothing is
  written before the idle. `tools/start-time.ps1` starts apps on a desktop of its own and reads the lines.
- AX-1.8 In the Store's copy (AX-13), a process started from one of the package's entries takes the entry's verb when
  the command line carries none (`Dispatch.WithApplicationVerb` with `PackageIdentity.ApplicationId`, before `Decide`).
- AX-1.9 **A background app that does not answer** (`AxKit.Core/BackgroundStart`,
  tested in `BackgroundStartTests`, and `AxKit.Forms/AppHost.OneCopy`, the one start of axOpen, axClipboard, axHelp and axTemplate's launcher).
  Each runs one copy, hidden, held by a named mutex; a second start hands its wish to the first copy's window ("show",
  or axHelp's picture) and ends. A first copy that hangs has a dead hotkey, and a start that only handed over would
  do nothing, without a word. So the second start waits up to three seconds for the first copy's window (a copy that
  is still starting has none yet), hands over, and takes the hand-over's answer within its five seconds as the sign
  that the copy lives; a start with `--hidden`, which has nothing to hand over, sends an empty message instead.
  - The copy answered: this start ends.
  - The window is there and did not answer, or there is no window although the mutex is held: one message box (no
    window of the app exists yet, AX-7.2), titled with the app's name: "axClipboard is running but does not answer. End
    it and start again?", Yes and No, No the default. No, Escape or closing it ends this start and changes nothing.
  - Yes ends every process of this very program file (`ThisProgram.Runs`, the image path) in this Windows session
    whose command line, as Windows keeps it, names the app's verb as its first argument (`ThisProgram.CommandLineOf`,
    `BackgroundStart.IsCopyOf`): never a process by its name alone, never another app of the bundle, never another
    program. Then this process takes the mutex and starts as the app. If the mutex is still held after three seconds
    (the copy runs another program file, or would not end), a message box says "axClipboard could not be ended, so it was
    not started again. Sign out of Windows and in again, or end its AxKit.exe in Task Manager, then start axClipboard."
  - Nothing is asked by a start with `--hidden` (the sign-in's: nobody asked for anything) or inside a test run.
    A start inside a test run without `--hidden` ends, and the log says that the copy did not answer. A start with
    `--hidden` waits instead for the mutex to be let go, up to ten seconds (`BackgroundStart.LetGoWait`, with why:
    the copy that holds it may be ending, AX-13.4c), and takes it (`BackgroundStart.TakeWhenLetGo`; a holder that
    ended without letting go counts as let go): then it is the copy and registers its keys, the mutex always taken
    before any key, so that no two processes of one app hold keys. If the time passes it ends, holding no key. The
    log says which: "axOpen: a hidden start found another copy holding its place and waited <n> ms for it to end;
    this start is the copy now and registers its keys", or "axOpen: a hidden start waited 10 seconds for the copy
    holding its place to end; it did not, so this start ends without its keys".
  - What the ended copy had only in memory is lost: axClipboard's history, which is never kept on disk.
  - The limits: a copy whose command line does not carry the verb is not ended and the second message box comes: a
    process the Store's package started from an entry without parameters (AX-1.8). Not checked against a copy that really hangs by any script: a test run
    never asks.

### AX-2 Installation

- AX-2.1 `install.ps1` installs for the current user into `%LOCALAPPDATA%\Programs\AxKit` with no administrator
  rights, from the extracted zip or from `publish\win-x64`; `install.cmd` runs it with the execution policy bypassed
  and, downloaded alone, fetches the latest release first. `-Uninstall` removes everything of axKit and keeps the
  settings and the logs (AX-2.1a). This is axClaude 1.x's installer (`docs/axChatCloud/SPEC.md` FR-8.7, D18) with the names changed.
  The zip, the installed folder and the Store's package (AX-13) carry the same four files beside `AxKit.exe`:
  `LICENSE`, `NOTICE.md`, `PRIVACY.md` and `THIRD-PARTY-NOTICES.md`, one list in `publish.ps1` (`$notices`) that its
  zip and its package both copy, and among the files `install.ps1` copies (`InstallScriptTests`).
- AX-2.1a **What an uninstall leaves, and the switch that removes the settings** (the maintainer's answer of
  2026-12-25). `-Uninstall` ends with one sentence of what it left and where: "axKit was removed; it left your
  settings and logs in `<AppData\Roaming>\AxKit` and `<AppData\Local>\AxKit`, and what you made in
  `<Documents>\axKit`.", each folder by its full path. Nothing more is removed unless asked: `-Uninstall
  -RemoveSettings` (`install.cmd -Uninstall -RemoveSettings`) removes axKit's two folders under AppData as well, the
  settings folder and the local one of AX-5.1 (`AppPaths.SettingsFolder`: the settings, the agreements, the saved
  reports, the user's own sounds in `sounds`; `AppPaths.LocalFolder`: the logs, the log of axKit Tools, axChatLocal's
  keys, downloaded updates), and says "axKit was removed, with `<the two folders>`; it left what you made in
  `<Documents>\axKit`." Documents\axKit is never removed (AX-5.11): it is the user's. The removal is by a fixed list
  of the two paths built from Windows' own roots (`Get-DataFolders` in `install.ps1`), checked before anything is
  stopped or removed: a root that is not a full path below a drive, and a folder that is Documents\axKit, inside it
  or holding it (or the folder Documents\axKit leads to, where it is a link), build no list and stop the uninstall
  with nothing changed. A plain uninstall only names the two folders and never stops on them. With
  `-RemoveSettings`, any copy of `AxKit.exe` still running, from any folder (a build from the source too), stops the
  uninstall before anything is removed, since it holds the settings and the logs. Each folder is removed only when
  it is exactly one of the list and is not itself a link (`Remove-DataFolder`): every link inside is removed first, as
  a link alone and never followed (.NET Framework's own removal leaves the folder, reporting a failure, when it meets a
  junction), then the folder by .NET's removal; a folder whose removal fails is named, "`<folder>` was not removed whole;
  part of it stays: `<reason>`", stays in the sentence's list of what was left, and the uninstall ends with exit code
  1. An error nothing handles during an uninstall says "axKit was not removed: `<reason>`". `-RemoveSettings`
  without `-Uninstall` changes nothing and says so. Settings, Apps' Uninstall passes no switch, so it keeps the
  settings. Tested in `InstallScriptTests` on a temporary folder, never on the user's. The Store's copy has no such
  switch: Windows removes its package, and with it the files the package made under AppData (AX-5.5, AX-13.5).
- AX-2.2 Start menu: one shortcut per app, named `axKit <App>`, each starting `AxKit.exe <verb>` with the app's icon.
  Windows search matches the start of each word, so `axc`, `axd` and `axj` find them and `axkit` lists them (checked).
- AX-2.3 File Explorer: one submenu, **Open with axKit**, in the right-click menu of folders, of a folder's background
  and of files, listing the apps that open what was right-clicked, by name, in the order of their names. It is a
  static cascading menu (`HKCU\Software\Classes\Directory\shell\AxKit`, `Directory\Background\shell\AxKit` and
  `*\shell\AxKit`, each with `MUIVerb`, an empty `SubCommands` and the apps as verbs under its `shell` subkey, running
  `AxKit.exe <verb> "%1"`, `%V` on the background). An app that opens only some file types says so with `AppliesTo`
  (`System.FileExtension:=".json"`), so the registry shows an app only where it belongs and no app checks the path
  it is given. The table is held once, in `Dispatch.Apps`: each app's `Opens`, or its `Explorer` where the submenu
  offers it on less, and its `Types`; an app that is also a program for its file types, under Windows' own Open with
  and in Settings, Default apps (where the user, never the installer, makes it the default, B-9), says so in the same
  entry (`OpenWith`, `TypeName`, its ProgID, which `install.ps1` makes, `AxKit.<name>`). `install.ps1` reads it through `AxKit.exe apps`
  (AX-1.4) into its `$apps` and writes the keys from it. One row, as `Dispatch.Apps` gives it:

  | App | Folders, and a folder's background | Files | Program for (Open with, Default apps) |
  | --- | --- | --- | --- |
  | axJSON | | `.json` | `.json` (`AxKit.axJSON`) |

  Every app's row is its entry of `Dispatch.Apps`; `docs/axKit/apps.md` says of each app what it opens.

  Windows' Open with lists one program per program file, under the name of the last ProgID registered for it
  (with one program file, axRead alone is offered for `.md`, `.txt` and `.json`). So each app with `OpenWith`
  types has a hard link of `AxKit.exe` under its own name in the installation folder, as `axDown.exe` and `axJSON.exe` are,
  made again on every install, and its ProgID runs
  `<app>.exe <verb> "%1"`. Started under any name but `AxKit.exe`, the program starts the `AxKit.exe` beside it with
  the same arguments, lets it take the foreground and ends, so every window runs as `AxKit.exe` (`Program.cs`). A
  link still running at an update is renamed aside as `<app>.old.<time>.exe`, as the program file is (AX-2.8). A
  type's `OpenWithProgids` key is made only when it is missing and axKit's value is added to it: `New-Item -Force` on
  an existing key empties it, which would remove the other programs' values of the user's own registry for
  these types, and axDown's when axRead's came next.

  On Windows 11 the submenu is in the full menu (Shift+F10, or Show more options), as every program's own entries
  are. The installer removes the entry of its own each app had up to 2.13.0 (`Open in axClaude` and the like).
- AX-2.4 Console commands: `axKit.cmd` and one `<name>.cmd` per app of `Dispatch.Apps` (`axDown.cmd`; every app is in `docs/axKit/apps.md`) in `%USERPROFILE%\.local\bin`, one line each, passing their arguments to `AxKit.exe`
  and `AxKit.exe <verb>`. They work from cmd and from PowerShell.
- AX-2.5 Settings, Apps lists one entry, `axKit`, with the version, the publisher and an Uninstall that runs
  `install.cmd -Uninstall`.
- AX-2.6 Installing over an installation of an earlier name removes it completely first: Axit, the bundle's name up to
  4.0.0 (B-16): its folder `%LOCALAPPDATA%\Programs\Axit`, its Start menu entries (`Axit <App>` by title, by name or by
  project, as the versions made them), `axit.cmd`, the `Open with Axit` keys, the ProgIDs `Axit.<App>` with their Open
  with values, the sign-in values `Axit axStart` and `Axit axClip`, and its Apps entry; and axClaude 1.x (any version):
  its folder, Start entry, `axClaude.cmd`, registry keys and Apps entry; and what axKit itself left under the names apps
  had before: the Start entries `axKit <name>`, the console commands `<name>.cmd`, the ProgID `AxKit.axPreview` with its
  Open with value, and the sign-in values `AxKit axStart` and `AxKit axClip` of axStart, axTask, axAutomate, axClip and
  axPreview (up to 2026-12-30), axClaude's Start entries (up to 5.10.0) and command (up to 6.0.0), and axDescribe's Start
  entries, command and sign-in value; each name is written out in `install.ps1`, never made from today's apps. The
  installer says what it found, and stops an
  `Axit.exe` running in the background as it stops `AxKit.exe`, and a background copy started under a verb of before
  (`start`, `clip`, `describe`), each only when it runs from the installed folder or an earlier name's folder; none of
  these is started again. Axit's settings and logs move on the first start
  (AX-5.4); the axClaude 1.x settings file is left where it is (AX-5.2). An
  installed Axit up to 4.0.0 cannot take the update to axKit itself: its updater accepts a release's files only under
  the old repository address, which GitHub rewrites to the new one once the repository is renamed (B-16), so its update
  notice shows these release notes and its download fails with "no Windows zip attached"; the way over is
  `install.cmd` from the release page, with the Axit windows closed.
- AX-2.7 The hand-over parameters stay: `install.ps1 -WaitForProcess <pid> -Start <folder> [-ContinueConversation]
  -LogFile <file>` installs after that process ends and starts axChatCloud on the folder, as the 1.7.0 updater expects.
  `-StartFile <file>` starts axDown on the file the same way; nothing is renamed. Copies up to 2.2.0 update
  this way; from 2.3.0 the apps use AX-2.8.
- AX-2.8 In place: `install.ps1 -InPlace -LogFile <file>` installs while the app keeps running. The new files are
  written over the old ones, and what earlier versions left goes, as on a fresh install: their File Explorer
  entries, what the names before left (AX-2.6), axClaude 1.x's folder, Apps entry and Start menu entry, and files in the folder this version does not ship;
  the running `AxKit.exe` is first renamed `AxKit.old.exe` (a running
  program file can be renamed but not overwritten or deleted), and `AxKit.exe` deletes any `AxKit.old*.exe` next to it
  when it starts. The shortcuts, menus, shims and the Apps entry are written again, so the version shown in Settings,
  Apps is the new one. The app, not the installer, starts the new version afterwards (AX-3.2).
- AX-2.9 **The programs an app needs and Windows lacks** (the user's ask, 2026-10-24): Git (for Git Bash in
  axTerminal), KeePassXC (axPass), Claude Code (axChatCloud), PowerShell 7 (axTerminal) and llama.cpp
  (axChatLocal). axKit's installer installs
  none of them, so that it stays a per-user install without an administrator prompt and installs nothing nobody asked
  for. Each app checks for its program and, when it is missing, its notice says so and offers **Install it now**
  (`AxKit.Core.ProgramInstall`, `AxKitForm.InstallProgram`); axChatLocal offers it as the button "Install llama.cpp
  now" on its page of llama.cpp, whose program the user chooses there (docs/axChatLocal/SPEC.md CH-10.1a): the maker's
  own package through winget by its exact id
  (`Git.Git`, `KeePassXCTeam.KeePassXC`, `Microsoft.PowerShell`, `ggml.llamacpp`), or the maker's own installer (Claude Code's, for the
  user only), never a copy of axKit's; every question answered, silent, no window. The notice says beforehand whether
  Windows will ask for an administrator's yes (`ProgramInstall.AdministratorWords`): llama.cpp's package needs none,
  but winget installs Microsoft's Visual C++ runtime with it when that is missing, and then Windows asks, which its
  own sentence says (`AdministratorNote`). When it ends the PATH is read again from Windows and the app checks
  for the program itself: found, "KeePassXC is installed" and the app goes on (axPass asks for
  the master password, axChatCloud starts Claude, axTerminal switches to the shell, axChatLocal's page comes back with
  the program's path); not found, a notice with the
  installer's exit code and last line, Try again and the download page. A caller whose button sat on a page of its
  own (axChatLocal's) gets that page back when the user is left with nothing installed: after Not now, after the
  download page opened, and as the failure's notice closes (`InstallProgram`'s `left`). Without winget (an older Windows 10) the
  download page opens instead. Only on the user's command, never on a timer or at start (B-15); each install is
  logged. **Install it now and the update install nothing in a test run that is not live**: while the run's guard is
  set (`AXKIT_NO_REAL_CLAUDE`, under which Claude Code's launcher starts only the run's stand-ins,
  docs/axKit/automation.md, "The guard"), Install it now asks nothing and runs nothing, and says "Nothing was
  installed: the variable AXKIT_NO_REAL_CLAUDE is set for this window, as in a test run that is not live, and such a
  window runs no installer." (`ProgramInstall.RefusedInRun`, `ProgramInstall.NotInRun`); the update flow refuses
  the same way (AX-3.1). Each refusal is logged as an error, and the run fails at the step during which it came,
  which no `allow` line excuses (`AutomationEnvironment.GuardRefusals`). A command that a `run` step or axTerminal
  runs is not held by this guard. Removing such a program is Settings, Apps, as for any program. A shell that is not installed is not offered
  in axTerminal (AT-1.2a). winget is the one Windows puts in the user's WindowsApps folder, never one on the PATH,
  and installs from its own source (`--source winget`, security rule SR-48); Claude Code's installer runs in
  Windows PowerShell by its full path. One install at a time in a window: a second Install it now, while one runs or
  after the window stopped waiting for one (it is never killed), says so. Install it now is never the notice's
  default button: Enter is Close, as the key line says (the first default of a notice is its Enter, OverlayPanel).
  The end closes only its own progress notice; a failure while the user is in another notice is announced, not shown
  over it. The installer's output is read under the same deadline, so a helper left running cannot hold it.
  **An install adds no start at sign-in and opens no window of the program** (a program's window started at every
  sign-in, as KeePassXC's installer sets up by default, blocks the screen reader there):
  KeePassXC's installer writes a value `KeePassXC` under the user's Run key and offers to start KeePassXC when it ends
  unless told otherwise (its user guide, "Installer Options": `AUTOSTARTPROGRAM` and `LAUNCHAPPONEXIT`, both on by
  default), so winget passes it `AUTOSTARTPROGRAM=0 LAUNCHAPPONEXIT=0` beside its own silent options (`--custom`,
  `ProgramInstall.InstallerArguments`; the other programs have none). And whatever an installer's options are named:
  for a program with a window of its own (`ProgramInstall.ProgramFile`, KeePassXC's) the window reads the user's Run
  key before and after the install (`SignInEntries`, read only), and when a value that was not there now names the
  program's file (`AddedSignInEntry`), the end of the install is a notice, "KeePassXC is installed", that says so and
  where to turn it off: "KeePassXC's installer set it to start with Windows. axPass does not need that. To turn it
  off: KeePassXC, Tools, Settings, General, Automatically launch KeePassXC at system startup." The app goes on when
  the notice closes; while another notice shows, and after an install that failed, the same words are said or added
  to the notice. axKit never removes the value: the setting is the user's and the program's.
  Decided 2026-12-31, not built: Install it now moves to axNetwork (the canon, "What moves by rule 1").
- AX-2.10 The Microsoft Store's copy installs nothing of the above itself: its package declares the Start menu entries,
  the console aliases, the file types and the startup tasks, and the Store installs, updates and removes it (AX-13).

### AX-3 Updates

Decided 2026-12-31, not built: the update check and the download leave every window for axNetwork, in its first form
of layer d (the canon, "What moves by rule 1"). Until then they are as this section says.

- AX-3.1 One version for the bundle, `<Version>` in `src/AxKit/AxKit.csproj`. A newer GitHub release is offered as
  axChatCloud does (`docs/axChatCloud/SPEC.md` FR-1.10, D25): asked once at startup when the setting is on, a notice with
  the release notes. The setting is the bundle's, one switch for every app (the maintainer's answer of 2026-11-24):
  Options, Check for updates at start, on by default, in `%APPDATA%\AxKit\bundle.json`
  (`AxKit.Core/BundleSettings`); the first time the bundle's file is not there the switch starts off if any app had
  turned off its own switch of an earlier version (Options, General), in its file under its name
  (`BundleSettings.AppFileNames`, AX-1.1a) (the file's second switch, Keep a log of
  events, is AX-9.1's). A file that is there and could not be read at all (held by another program, no JSON object),
  or whose `checkForUpdates` itself did not read, gives no check at start (`BundleSettings.Read`, `SettingsFile.ValueRead`):
  the default is on, and a network contact the user turned off never comes back through a damaged file (AX-11.11);
  the menu item then shows unchecked, and Check for updates by hand still asks. A `checkForUpdates` that did not read
  stays in the file (AX-5.3), so this lasts until the user turns the switch on or mends the file; bundle.json's error
  is said in no window. A `checkForUpdates` that read is the user's own, whatever other value of the file did not read. The notice has
  four buttons: I accept all terms, install and restart, I accept all terms, install and close, Open release page, Later
  (Enter and Escape). It starts on Later, so that one Enter never installs (the maintainer's decision of 2026-12-22,
  "Yes, start on the other answer"; `docs/axKit/plan.md`, phase 2, 11); an install is chosen by its own button or its letter with Alt (`RefusingDefaultTests`). A development build (Debug, as `run.ps1` makes it) does not ask at startup, since its version is whatever
  the working tree said when it was last built; Check for updates still asks. Every window's Help menu ends with Check for updates (axKit <version>), always, naming the version in use
  and asking GitHub again every time (a check whose first try fails because GitHub's name is not found or no
  connection is made asks once more two seconds later before it says "GitHub could not be reached", since right after
  the Microsoft Store's update the network can still be coming up, `UpdateCheck.FetchWithRetryAsync`;
  the Store's copy's notice of a failure adds that the Store installs its updates by itself and the check only asks
  GitHub for the newest version), Update to axKit <version> below it while a newer release is known, and About, the
  bundle's About in sections (AX-9.9, `AxKit.Core/BundleAbout`), the same in every window. Every text of the update
  flow names axKit, never an app: the version is the bundle's. **Under a test run's guard** (`AXKIT_NO_REAL_CLAUDE`,
  AX-2.9) a window neither checks for updates nor installs one: the check at start is left out without a word;
  Check for updates says "No update check was made: the variable AXKIT_NO_REAL_CLAUDE is set for this window, as in
  a test run that is not live, and such a window does not check for updates." and the update's notice and its install
  say "No update was installed: the variable AXKIT_NO_REAL_CLAUDE is set for this window, as in a test run that is not
  live, and such a window runs no installer.", each logged as an error, nothing asked, downloaded or run
  (`ProgramInstall.UpdateNotCheckedInRun`, `UpdateNotInstalledInRun`; `InstallGuardTests`).
- AX-3.2 Either update runs behind one notice with one progress bar (`Notice.Progress`; NVDA reports a progress bar
  by its own settings, so nothing is spoken about the progress itself): the zip is downloaded into
  `%LOCALAPPDATA%\AxKit\updates\<version>` (the bar to 80 percent; Cancel keeps the installed version), then the
  downloaded version's `install.ps1 -InPlace` runs while the app keeps running (AX-2.8; "Downloaded. Installing";
  the installer's lines move the bar to 100; Cancel no longer applies and says so), then the window closes
  ("Installed. Restarting" or "Installed. Closing") and, after I accept all terms, install and restart, starts the installed program file
  itself with what it had open (axChatCloud: the folder, and `-- --continue` when a message was sent; axDown: the file,
  or nothing). A failed installer leaves the running version in place and shows its output in a notice. A download
  counts as complete when it holds `install.ps1` and a program file. Cancel counts until the download is unpacked, a
  download that is not a zip is a failed update like any other, and an installed program file that cannot be
  started as the window closes is logged (`StartInstalled`), the window closing all the same; an installer that
  cannot be started (PowerShell blocked by a policy) or an update that passes ten minutes is a failed update like
  any other, a notice and the running version kept, never a crash notice over the progress.
  The window's close for an installed update is a real close in every window, the one that otherwise hides on
  closing included (axOpen, `ClosingForUpdate`). Each app's close
  question after I accept all terms, install and restart (axChatCloud's Keep working, axTerminal's Keep running, axDown's Cancel in the save question) keeps the window
  on the old program file and says "Update installed. It starts with the next axChatCloud" (or axTerminal, axDown).
- AX-3.6 **A failed update's notice** (the user's ask, 2026-10-24): what failed, then the details to send (the versions,
  Windows' version, and the installer's output or the error with its kind), with **Copy details** (D; the details on
  the clipboard, "Copied the details", the notice staying), Open release page and Close. The details are generic:
  the account's folder in every path, the account name and any e-mail address are replaced by `<user>`, `<name>` and
  `<email>` (`Updater.FailureDetails` over `Redaction`, tested); the app's log and `update.log` keep the text on the
  machine, its paths written as AX-5.1a says. The installer says where it failed: its last error names the line of `install.ps1` and the
  statement, and its first line names the version installed, in place or not, and Windows' and PowerShell's versions;
  when the new program answers its list of apps (`AxKit.exe apps`) wrongly, it says why and reads the zip's `apps.json`; when
  Windows will not start the new program at all (Smart App Control: "An Application Control policy has
  blocked this file"), it stops before anything is changed, the running version kept, and says so; an uninstall reads
  `apps.json` then. A background app that cannot be started again after an install is said, not a failure.
- AX-3.3 The 1.7.0 bridge (B-6): axClaude 1.7.0 accepts a download whose program file is not `AxClaude.exe`, so an
  installed axClaude updates into axKit through Help, Update now. The first axKit release is 2.0.0.
- AX-3.4 The update check and the version comparison are pure code in `AxKit.Core/Updates/UpdateCheck`, unit tested;
  the download and the hand-over are `AxKit.Core/Updates/Updater`. **No way back** (`Updater.VersionRefusal`): the signature covers the zip and not the number its release carries, so once the
  signature holds and the zip is extracted, the program inside is asked its own version, which must be the one the
  release names and newer than the one running; otherwise the download is deleted and the notice says which of the
  two failed. An older signed zip offered under a newer number is thus never installed. **Signed releases** (2026-10-24, the user's
  decision; security rules SR-49 to SR-51): every release's zip is signed with the release key, an ECDSA P-256 key that
  lives on the maintainer's development computer, encrypted for its Windows account (`tools/release-key.ps1`).
  A passphrase-encrypted backup of it lies beside its passphrase in the private repository `KyleKeane/AxKit-keys`
  (the maintainer's decision, 2026-11-15), from which a second development computer imports it:
  the key is then protected by the maintainer's GitHub sign-in alone. The release workflow leaves a draft (a build job that can only read, then a job that uploads and attests
  the build's provenance); `release.ps1` then runs `tools/sign-release.ps1`, which checks the provenance (the release workflow, the tag and the tag's own commit), signs the
  zip's SHA-256, uploads `<zip>.sig` and publishes. The updater asks for assets only at this repository's releases
  address (GitHub sends the request on to its file host, which is followed), downloads afresh every time, and extracts
  nothing unless the zip's signature checks against the public half in `AxKit.Core/Updates/ReleaseSigning` and the zip
  matches GitHub's recorded checksum when GitHub gave one; the release's page, opened in the browser at the user's
  key, is the answer's only when it lies under this repository's releases, and the releases page otherwise;
  `install.cmd` alone checks the signature
  in Windows PowerShell, into a folder of a random name; `install.cmd` beside `install.ps1` (an extracted zip, the
  installed folder) checks nothing and installs that folder. Both installers start Windows PowerShell by its full path
  under the Windows folder, never by its bare name, which a file beside them could answer to (`ReleaseKeyTests`). A
  release without a signature is never installed by the apps. Losing the key means one release installed by hand with a new key's public half in it.
  **Not signed for Windows.** `AxKit.exe` in the GitHub release carries no Authenticode signature, and every
  release's notes say so (`tests/AxKit.Tests/ReleaseWorkflowTests.cs` keeps the sentence); Windows' Smart App
  Control may refuse it, and an update it refuses stops without changing anything (AX-3.6). The signed copy of axKit
  is the Microsoft Store's, which Microsoft signs after certification (AX-13; `docs/axKit/store-distribution.md`
  4.4); axKit is signed for Windows through the Store alone (the user's decision, 2026-11-09). The release key signs
  the zip.
- AX-3.7 The Store's copy has no updater: the Microsoft Store installs its updates, signed with Microsoft's
  certificate, and Check for updates there says where the copy stands and opens the Store page (AX-13.3).

### AX-4 Releases

- AX-4.1 `release.ps1 <version>` checks that `CHANGELOG.md` has a `## <version>` section, fetches origin and stops
  when `origin/main` has commits that `main` does not (nothing is released over work pushed from elsewhere; skipped
  with `-NoPush`, which pushes nothing and may run offline), refuses unless GitHub's newest build of `origin/main`
  passed (that build runs every test project in Release; `release.ps1` runs no test of its own, the maintainer's
  decision of 2026-12-16, `docs/axKit/process.json`), sets `<Version>`, commits `Release <version>`, tags
  `v<version>`, pushes `main`, waits for GitHub's build of that commit to pass, and only then pushes the tag.
  `.github/workflows/release.yml` checks the
  tag against the version, tests, runs `publish.ps1 -NoInstall` and creates the GitHub release `axKit <version>` with
  `AxKit-<version>-win-x64.zip` and `install.cmd` attached and the CHANGELOG section as notes, as a draft that is
  published once the files are up (the update check reads the latest published release, and one made while the zip
  is still uploading would have a window download a half-written zip).
  `release.ps1 -Rehearse` is run before a release: it makes the checks and asks git and GitHub the real run's
  questions, through the same functions, about the build of main's newest commit and the newest published release,
  and changes nothing (`docs/axKit/commands.md`).
- AX-4.2 `publish.ps1` publishes `src/AxKit` self-contained, single file, into `publish\win-x64` with `install.cmd`,
  `install.ps1`, `LICENSE`, `NOTICE.md`, `PRIVACY.md`, `THIRD-PARTY-NOTICES.md` and `docs/axKit/README.md` as `README.md`,
  and zips it.
- AX-4.3 One `CHANGELOG.md`; every bullet starts with the app it concerns (`axChatCloud:`, `axDown:`, `axKit:` for the
  bundle itself, `For developers:` for the repository, the scripts and the tests); every released section's heading
  carries its date.
- AX-4.4 `build.yml` runs the tests of the whole solution in Release on every push to any branch and on every pull
  request, so that a branch fails before it is merged rather than at its release; it is the one full run of the
  tests, and `release.ps1` releases only a `main` whose build passed. `test.ps1` runs the tests locally (every
  `tests/*.Tests.csproj`, or one app's, in Release, over the test projects alone so that a running axKit's
  `bin\Debug` is never written; without the slow set unless `-All`); `run.ps1 -Test` calls it. When each test, check and pass runs is
  `docs/axKit/process.json`.
- AX-4.5 The repository's own pages: `README.md` (what axKit is, the apps, install, build, test, release,
  where things are), `CONTRIBUTING.md` (how a change is made: spec first, one app's folders, tests, the NVDA plan and
  its record, the changelog, the licence of contributions; the repository takes no outside contributions), `SECURITY.md`
  (a security problem is reported with F4, sealed for the maintainer's key before it leaves the computer), `PRIVACY.md` (every network contact and outside program, also in the zip and About),
  `GOVERNANCE.md` (the roles, how releases are made, the maintainer's commitments), `CODE_OF_CONDUCT.md`,
  `THIRD-PARTY-NOTICES.md` (the .NET runtime and Windows Forms in the program, under MIT) and
  `NOTICE.md` (the licence's section 7 terms, the disclaimer and the risks app by app; `LICENSE` is the GNU AGPL 3 only,
  and `CONTRIBUTING.md` holds the contributor licence), with the README's code signing
  policy linked from every release page. A bug, an idea or a security problem is reported with F4 in any window; the
  repository takes no issues and no private advisories, and pull requests come from collaborators alone (2026-12-26).
  It keeps a pull request checklist (for the maintainer's own pulls and Dependabot's), and Dependabot (`.github/dependabot.yml`) keeping the workflow actions and the test packages current, monthly; the
  apps themselves have no packages (G4, B-10).

### AX-5 Settings, logs and paths

- AX-5.1 Each app has its own settings file, `%APPDATA%\AxKit\<app>.json` (`axDown.json`; axChatCloud's is `axChatCloud.json`, AX-5.2a), and its own
  log, `%LOCALAPPDATA%\AxKit\logs\<app>.log`, each line with the time, the level and the process id in brackets, so
  that two windows of one app writing one log can be told apart. The updater's log is `%LOCALAPPDATA%\AxKit\logs\update.log`. The bundle
  has one file of its own, `%APPDATA%\AxKit\recently-closed.json`, the Recently closed list of the Window menu (AX-9.4).
  **Every file and folder name that carries an app's name is written in the app's own case** (the user's ask
  of 2026-11-10: NVDA reads an all-lower-case `axdown` oddly): the settings and log files (`axDown.json`,
  `axDown.log`), the console commands and the package's aliases (`axDown.cmd`, `axDown.exe`), the documents' folders
  (`docs/axDown`) and the test folders. Windows finds a file typed in any case;
  the spelling is what a screen reader says in a folder listing. A settings or log file an earlier version left in
  lower case is renamed to the app's case the first time it is read (`FileCase`). The bundle's own folders and the
  program file keep `AxKit`, the repository's spelling.
  The files axKit writes for Claude Code to read at its start are in `%TEMP%\AxKit` (`AppPaths.ClaudeCodeFilesFolder`),
  which the Store's copy and Claude Code see alike (AX-13.5), and never roam: `claude-mcp.json`, axKit Tools for every
  axChatCloud window's Claude Code (docs/axKit/mcp.md MC-6.9), and `claude-no-hooks.json`, AI help's
  settings (docs/axKit/ai-help.md AH-2.6); each is written before a start when it is missing or holds another text.
- AX-5.1a **What a log line holds of a name** (the maintainer's answers of 2026-12-25 to the data audit, questions 3
  and 11). A normal log names no path and no program: a file is written as its kind and the length of its name ("a
  .md file, its name 9 characters"), a folder as "a folder, its name 9 characters", a program as "a .exe program, its
  name 8 characters" (the program that takes the front from a window, a process, service or startup entry axProcess
  acted on). One plain switch of the bundle, **Options, Developer, Detailed log** (D; `detailedLog` in `bundle.json`,
  `BundleSettings.DetailedLog`; off at first), turns the full paths and names on, for chasing a fault; the item says
  "Detailed log, checked" or "not checked", and every window follows it from its next line. A starting line (a
  shell's in axTerminal, Claude Code's in axChatCloud, a server's in axMCP) is never logged beyond its program's name,
  whatever the switch: it can hold a token; nor are Claude Code's own arguments after `--` on an app's start line,
  which are counted ("<claude arguments, 2 parts>": a session's id, an inline `--mcp-config`). One place decides all
  of it, `AxKit.Core/LogNames`: a line names a file, a folder, a program or a starting line only through it, and `Log`
  puts every line through it before writing, so that a full path in an exception's text or a failure sentence is
  written the same way: the profile folder and the Program Files folders are taken whole first, so that a name with a
  space leaves no word behind; then a path in quotes goes whole to its closing quote of the same kind (a quote
  followed by a letter is the path's own, as in "John's notes"), one without quotes to its first space, a `\\?\` path
  like any other. The names axKit gives its own files and the apps' names are no user's data and stay: what is
  directly in axKit's settings folder, its local folder or its program folder, and a file directly in `logs`, is
  written as that folder and the name ("axKit's settings folder, axList.json"); deeper, where the name can be the
  user's (a recording saved under a name typed, a report named after its title, a sound put in `sounds`), as the
  folder, its first folder and the last part's kind and length ("axKit's local folder, recordings, a .vt file, its
  name 12 characters"); a stack frame's path inside axKit's own source keeps its part from `src\`. The installer's `update.log` writes its paths the same way (`install.ps1`'s
  `Get-LoggedText`); its console keeps them whole. The log of axKit Tools (`mcp-audit.log`) holds to the same rule: each line names its caller's program, and any path in the client's word or the result, by kind and length through `LogNames`, the full names only while Detailed log is on.
- AX-5.2 (Withdrawn.) axClaude 1.x's `%APPDATA%\AxClaude\settings.json` is not taken over; no install of 1.x is
  left to take over.
- AX-5.2a **axChatCloud reads its own settings file alone**, `axChatCloud.json`. A file of the name the app had before,
  `axClaude.json`, is not read, copied, changed or deleted. Tested in axChatCloud's `SettingsTests`.
- AX-5.3 The reading and writing of a settings file (JSON, a missing or unreadable file falls back to the defaults
  and the error is reported once) is one piece of shared code, `AxKit.Core/SettingsFile`; each app's settings class is
  its own plain record of properties. A file that is not valid JSON (a typo after Options → Developer → Open settings file) is
  copied to `<app>.json.bad` before the defaults are used, and the error names the copy (an older copy is never
  replaced: a new one is named `<app>.json.bad-<UTC date and time>`); no change writes over such
  a file (AX-5.7). A file that names a member twice in one object, anywhere in it and the case of the names aside, is
  read the same way, whichever of the two values would read: which was meant is not guessed, the error names the member
  (`it names "size" twice`, `SettingsFile.NamesAMemberTwice`), so such an `mcp.json` reads as every door of axKit Tools closed and
  such a `consent.json` as nothing agreed. Two cases lose
  less than that. A file one or more of whose values
  do not read (a word where a number belongs, a kind that does not exist) loses those values alone: each is left at
  its default (axChatLocal's retention excepted, which is then until removed, the value that deletes nothing,
  docs/axChatLocal/SPEC.md CH-5.3) and named in the error, and the rest of the file is loaded.
  The value itself stays in the file as the file holds it (the maintainer's answer of 2026-12-14, "Keep my value"):
  every change writes it back as it was, as it writes a member this version does not know (AX-5.8), the saving of the
  window's place included, and only a change of that very setting writes the new value over it (a change that sets it
  to the default it was read as cannot be told from no change and leaves it). So every start of a window names it
  again, until the user mends the file or sets that setting to a value other than its default
  (`SettingsFile.WithNotRead`; bundle.json's error is named in no window, AX-3.1). Three kinds of value are not kept
  so: axChatLocal's retention, which reads without an error and is written back as until removed (CH-5.3); an entry of
  axKit Tools' doors in `mcp.json` that does not read, which is closed and left out at the next write (docs/axKit/mcp.md MC-6.1); and a
  list the app itself sets whole (the recently closed list, the agreements of `consent.json`), whose next change
  writes the app's own list. The file read in part is copied to `<app>.json.bad` once, as the user left it: while a
  `.bad` copy is there, a file read in part is not copied again (it reads in part again after every write) and the log
  says nothing more of it. The window says
  before the error "The settings file was read, except for the settings named here.", and "The settings file could
  not be read, so the defaults are used. Nothing is saved until the app is started again." only of a file nothing
  could be taken from (`SettingsFile.Heading`, `NotReadHeading`). A file that is
  there and cannot be opened (another program holds it: a sync client, a backup, a virus scanner) is tried again
  three times, a tenth of a second apart; if it still cannot be opened, the defaults serve that run, and they are
  never written over it. A window whose own load could not read the file (it could not be opened, or holds nothing
  a setting could be taken from) writes nothing into it for as long as it is open, even after the file is free or
  mended: its changes last until it closes and are not written, the not-written sentence of AX-5.9 is said once,
  and its place is not kept as it closes (`WindowSettings.ChangeIfRead`, `SettingsFile.NotRead`), so that such a
  window's empty history and lists are never written over the file's. The report sender keeps
  the same rule for its own file. A file one or more of whose values did not read was read, and its changes are
  written (AX-5.7, AX-5.9). **The defaults never act on the user's content or on Windows**: a value that did not read
  (the file not read at all, or that value among the values not understood, so at its default) deletes, moves and
  overwrites nothing outside the settings file, and turns on no network contact. Each such act is held by its own
  value alone: a value that read is the user's own and acts, whatever other value of the file did not read, since a
  value not read stays unread until the file is mended. axChatLocal
  removes no kept conversation by age while its retention did not read (docs/axChatLocal/SPEC.md CH-5.3), a hotkey
  app does not write its Start with Windows value under the Run key while that value did not read
  (`SignInStart.AppliesAtStart`), and the update check at start is off while its switch did not read (AX-3.1); the
  first start whose load reads that value acts on it. `SettingsFile.ValueRead` is the rule, the window base's
  `SettingsLoadError` what a window asks it of; a setting the user changes in the window acts as always.
- AX-5.4 The first start after the rename (B-16, 5.0.0) moves what Axit, the bundle's name up to 4.0.0, kept in
  `%APPDATA%\Axit` and `%LOCALAPPDATA%\Axit` into the AxKit folders (`AppPaths.TakeOverOldFolders`, called by `Program`
  before anything reads a setting), entry by entry: a file the new folder lacks is moved, one it has stays, a subfolder
  is taken over the same way, and the old folder goes once it is empty, so that a start that could not move everything
  (a file the old program still held) finishes the next time. The settings, the recently closed list, the consents,
  the setting of axKit Tools, the logs and the audit log all come along. Never in a test run. Tested in
  `AppPathsTests`.
- AX-5.5 In the Store's copy the same paths are Windows' to redirect: a new file under AppData lands in the package's
  private folder and goes with the package when it is uninstalled, an existing one is modified in place (AX-13.5).
- AX-5.6 **A settings file is plain data** (2026-12-02, the maintainer's decision; AX-11.13). What a settings file
  says is used, whoever wrote it: axKit's own menus, the user's hand edit (Options, Developer, Open settings file), a
  file put back from a backup, a profile copied from another computer. axKit does not seal its own files or prove
  itself to itself: a file changed by another program is a file changed by code running as the user, which axKit does
  not defend against, and a seal would refuse the user's own edit and backup as well. It holds for every file of
  `%APPDATA%\AxKit`: the apps' settings (axTerminal's shells, axChatCloud's `claudePath`, axMCP's servers, axFile's
  programs), AI help's settings, the setting of axKit Tools (docs/axKit/mcp.md MC-6.1), the agreements in `consent.json`
  (AX-11.5; also every yes given to a thing inside an app, AX-11.5a: axChatCloud's trusted folders,
  axList's acceptances of a list's actions and the files accepted in Claude's working
  folder). A file read through `SettingsFile` (the settings files, the switches of axKit Tools and `consent.json`) that
  names a member twice has neither value used: it is read as a file that cannot be read (AX-5.3). `app-keys.json` keeps
  its own rule (AX-8.18): the first entry of an app is taken, the second skipped and the refusal logged.
  - **Starting a program a settings file names still asks the first time**, where an agreement is asked,
    through the one record of agreements (AX-11.5): a shell by its command line (docs/axTerminal/SPEC.md AT-1.6b), an
    MCP server by the whole of what would run (docs/axMCP/SPEC.md MP-2.1a), Claude Code and KeePassXC by their
    names. The agreement is itself a line of a plain file.
  - **A file an earlier version sealed.** Such a file carries a member `seal`, an HMAC under a key kept in
    `%LOCALAPPDATA%\AxKit\settings-seal.key` (that of axKit Tools in `mcp.key` beside it). The member is passed over as any
    member this version does not know, the values beside it are read as they stand, and neither key file is read or
    written. No file is converted. axList's acceptances kept under that key do not count: each accepted action asks
    once more (docs/axList/SPEC.md TK-7a.3).
  - Secrets are another matter and stay protected: what Windows' protection for this account (DPAPI, `UserSecret`)
    keeps from other accounts is inside what axKit defends (AX-11.13).
  - Tested in each settings class's tests (`The_file_is_plain_data_a_hand_edit_is_used_and_an_old_seal_member_is_passed_over`
    and its like).
- AX-5.7 **A change writes only itself** (`SettingsFile.Change`, the window base's `ChangeSettings`, tested in `SettingsFileTests`, `SettingsChangeTests` and
  each settings class's tests). Every write of a settings file is one change: under a mutex named after the file, the
  file is read as it is now, the change is made on what was read, and the file is written whole or not at all. A
  window makes the same change on its own settings first, which it reads from. So a favourite, a shell or a server
  added in one window is never lost when another window changes anything. Nothing is asked and nothing is said.
  - A change sets only the settings it is about. A list is set whole from a copy of the window's own list, so the
    other window's addition to that same list is lost when this window changes the list; lists are not merged. A
    few changes are kept by name in the file's own list instead (axChatCloud's kept sessions, axOpen's start counts,
    axTerminal's removal of a shell; the yeses of AX-11.5a are agreements in `consent.json`, one each),
    so that another window's entries stay. A window does not take the other's change into its own memory, so it
    shows it only after its next start.
  - Closing a window writes its place and nothing else; a setting is written where it is set. A window whose own load
    could not read the file writes neither (AX-5.3).
  - Each settings class puts what it reads in order (its `Sanitize`, the migrations among it) on every fresh read,
    the change's included. A member the file holds that this version does not know is kept (AX-5.8), and so is a
    value that did not read, unless the change set that setting (AX-5.3).
  - A file that could not be opened, holds no JSON object or names a member twice, is never replaced: the change writes nothing and the
    window says so (AX-5.9). `Change` is the one member of `SettingsFile` that writes a settings file
    (`SettingsFileTests`, `Change_is_the_one_member_that_writes_a_settings_file`). The one exception: AI help's snapshot of what the last yes covered in
    Claude's working folder (`ai-folder-files.json`, AX-11.5a) decides nothing, so when a yes's change of it is
    refused and the file was opened and holds no JSON object or names a member twice, `AiFolderCheck.Remember` moves it aside whole to
    `ai-folder-files.json.bad` (an older copy there replaced) and makes the change once more on the file now missing;
    a file that could not be opened or moved is left as it was, and the log says so.
  - A read that decides trust or a start (an agreement of AX-11.5 or AX-11.5a, read from `consent.json` before
    the start it decides) is a fresh read of the file; reading writes nothing.
  - **Whole or not at all** is `AxKit.Core/SafeFile`, the one way every file the user or the app depends on is
    written (a settings file, a document an editor saves, an axList item, the theme, a report, a key): the bytes go
    to a temporary file of its own name beside the target, flushed to the disk, which then takes the target's place
    in one step. A write into the temporary file that fails, whatever its cause, fails the save with the target as
    it was. Where the temporary file cannot be made, flushed or put in place (the folder takes no new file, the name
    is too long for the temporary file's ending, another program holds the target open so that it can be written
    but not replaced) the file is written in place, which empties it first; so that write is never made after a
    failure for lack of room (the disk full, the account's quota spent), nor where Windows cannot say how much room
    the folder has (asked of the folder with a backslash at its end, and with the long-path prefix at 260 characters
    or more) or says it has less than the bytes need. The save then fails with that failure, or with Windows'
    "There is not enough space on the disk", and the file is as it was; Windows' sentence of a failure names the file
    saved where it named the temporary file. Where the old file is gone and the new one
    whole beside its place (what Windows' error 1176 leaves), the new one is moved into its place once more; when
    that fails too it is kept, and the error names it. Putting in place is two renames by Windows: a crash between
    them leaves no file under its name and the new text whole in the temporary file beside it. Two things are accepted: a save that would have fitted in the
    old file's own room fails on a full disk all the same, and a write in place that fails half way for another
    fault (another program taking the room meanwhile, a lost connection) cuts the file (`SafeFileTests`).
- AX-5.8 **Settings a version does not know are kept**. The base of the windows'
  settings classes (`WindowSettings`), the consent list and the recently closed list each hold the members of their
  file that this version has no property for (`OtherMembers`, the serializer's extension data) and write them back
  as they were at every change, so a setting a newer version added survives an older copy's change. A copy of a
  version before this rule still drops them. The two lists are read again as they are written, and
  only their entries replaced. A setting an app itself retired is not such a member: the app takes it out as it
  reads (axChatCloud's `backgroundPulseSeconds`), so it goes with the next change. AI help's settings, the settings of
  axKit Tools and the reports' settings are not on that base and keep only what they know. A value of a member this
  version does know that does not read is kept by `SettingsFile.Change` itself, in these three files too, with the
  exceptions AX-5.3 names (axChatLocal's retention, an unread door of `mcp.json`, a list the app itself sets whole).
- AX-5.9 **A settings file that cannot be written is said**. When a change cannot be
  written (a read-only file, a full disk, a folder that refuses, a file another program holds or that does not read,
  another window's change that does not end within two seconds; and every change of a window whose own load could not
  read the file, AX-5.3), the window says once in its run, as a notice, or as
  a system line in the console windows: "Settings could not be saved: the settings file could not be read or
  written. What you change lasts until this window closes." (`SettingsFile.NotWritten`), and goes on with its own
  value. A window whose own load could not read the file says the same sentence at its first change, and nothing
  more: its start said "Nothing is saved until the app is started again." once (AX-5.3). Every failure is logged
  with its reason; the close of a window says nothing.
- AX-5.10 **The table of cases** (the maintainer's ask for a stability reference, 2026-11-16). How axKit handles
  each unexpected situation is written once, as data: `docs/axKit/cases.json`, one row per case, with the thing acted
  on and the situation (each from a closed list in the file's head), the apps, what axKit does, the exact words it
  says, the test or window script that proves it, and the requirement it comes from; `tools/cases.ps1` writes
  `cases.md` from it for reading. A change to how an unexpected situation is handled changes its row in the same
  commit, and a new kind of failure that is handled gets a row. `CasesTests` holds this in part: a row whose proof
  names a test method or a script's goal that no longer exists fails, a row whose sentence is a constant of the code
  fails when the constant's text changes, a row without a proof must say what is owed, and every settings file of
  `AppPaths` and every settings class has a row. What it cannot hold is that a change of behaviour whose test and
  words stay the same reaches its row: that is the commit's to do.
- AX-5.11 **What the user writes is in Documents, in a folder `axKit`** (the maintainer's decision of 2026-11-23;
  `AppPaths.UserFolder`). Two kinds of file, two places:
  - Under AppData, as AX-5.1 has it: settings, logs, downloaded updates, and whatever axKit keeps for itself. The
    user is not meant to open them.
  - Under `Documents\axKit`: what the user makes with an app and would want to keep, find in File Explorer or
    axFile, back up or sync. axTemplate's templates, `Documents\axKit\Templates` (TP-2.1), and axList's
    lists for someone who set no top folder, `Documents\axKit\Lists`, named for the app (the names of 7,
    2026-12-30; no earlier place is read; a folder the user set stays), and AI help's working folder,
    `Documents\axKit\Claude`, where Claude Code keeps its notes for the user (ai-help.md AH-D6; no
    earlier place is read). A later app with content of the
    user's own puts it in a folder of its own beside them. Decided and not built (AX-11.25): what a
    protected app keeps rests in encrypted databases of the protected store, and not as plain files here, with an
    export to plain JSON by the user's hands; a database of an ordinary app is one file, plain or, where the user
    encrypts it, sealed; the templates stay plain files here until axTemplate joins axVault. A list, a vault or a set
    of templates is kept where the user chooses.
  - No start moves an earlier folder of the user's content: what an earlier version kept elsewhere in Documents is left
    where it is (the fresh start of 2026-12-30).
  - Where Windows names no Documents folder, the folder is `Documents\axKit` in the profile folder
    (`AppPaths.DocumentsFolderFor`; Windows is asked without a look at the disk, so that a redirected folder that
    is away for the moment is still the one), and a folder that is no full path is never moved, so that an empty
    answer never makes a path relative to whatever folder the process was started in.
  - The test of which place: nothing under `Documents\axKit` is needed for axKit to run, and deleting any of it
    breaks nothing (a list's `list.json` is written again); and the content is the user's, not axKit's.
  - Why it matters most in the Store's copy: AppData is the package's private folder there (AX-5.5, AX-13.5),
    which Windows removes with an uninstall; Documents is never redirected and never removed. Where the user's
    Documents is synced by OneDrive, this folder is synced with it, by the user's own setup; axKit itself makes
    no network request for it (rule 8).
- AX-5.12 **A history is off at first, with a clear command** (the maintainer's answer of 2026-12-25 to the data
  audit's question 5: "axCalc's history off by default, and every other app's history the same"). A record of what
  the user did that an app keeps between runs is off until the user turns it on, and the app has a command that
  clears it. The histories: axCalc's history and variables (Options, Keep history between runs, off at first since
  2026-12-25; Clear history, Clear variables; axCalc AC-9.1), a list's history of changes in axList (Options, Keep a
  history of changes in this list, off at first; Clear the history of changes in this list, in a list and in the
  Archive, after a question; axList TK-4.11) and axChatLocal's kept conversations (Keep conversations, off at first;
  Delete in Open a conversation; CH-5.3). Only the default for a fresh setting changed: a settings file that holds the
  switch on keeps it on, and a history kept on the disk stays as it is until the user clears it. Not histories in this
  sense: axClipboard's history, which lives in memory alone and is the app (CP-3.4); and axOpen's count of starts, which
  orders its list and is to be cleared from the data page (plan.md, phase 3). The recent lists are histories too (the
  maintainer's answer of 2026-12-25): the apps' recent files and folders (axDown, axJSON, axRead, axFile,
  axTerminal, axChatCloud, axMedia, axList's recent top folders) and the Window menu's Recently closed (AX-9.4) are off
  at first, with one switch and one clear for all of them, the bundle's, at the end of every window's Options beside
  Keep a log of events. **Keep recent files and folders** (a check item; `bundle.json`'s `keepRecentLists`, null
  until the user decides it): off, nothing new is written to any recent list or to Recently closed, and the lists keep
  what they held; a switch never set reads on for an install that already keeps a list (an entry in an app's recent
  list or in Recently closed), so an existing user's lists stay, and off for a fresh one (`RecentPaths.Kept`,
  `BundleSettings.KeepsRecentLists`); turned over, it is saved and its new state said ("Keep recent files and folders,
  checked"). **Clear recent files and folders...** asks first in the window's notice, with the number of entries, Enter
  on Clear and Escape leaving them, then empties every app's recent list and Recently closed and says how many went
  ("Cleared 12 entries of the recent lists"); with none, it says so without a question. The clear saves the switch as
  it reads before it empties anything, where it was never set (`BundleSettings.SettleRecentLists`), so that the
  emptied lists never turn it off. The last folder or file a window starts on (axFile's last folder, axList's top
  folder and the list open last) is no recent list and is kept either way. The window scripts that use a recent list
  turn the switch on first.
- AX-5.13 **Settings are inherited: the bundle, then the app** (the maintainer's answers of 2026-12-31; decided, not
  built; `docs/axKit/plan.md`, phase 3, layer d). His words: "i am not sure anything that is not a core axkit wide app
  should ever ve locked, so that there is consistency and only things that are about the entire bundle should be
  separated. everything else should be able to be customized per app. we will figure out how to make it simple but since
  this will be the case that we have them we should just embrace inheritence".
  - Every setting has a value for all of axKit, and any app may replace it with its own. The maintainer named among
    these: keeping recent lists, the event log and the detailed log, and saying why something was refused.
  - Only what is about the bundle itself stands apart, and no app replaces it: checking for updates, which is
    axNetwork's, the question word, and the flash on the taskbar when something waits in a window behind another, on at
    first (the maintainer, 2027-01-01).
  - A setting that only one app has is set in that app and has no value for all of axKit. axEdit has one: the line number
    is said while the user moves with the arrows, off at first; in every other window its key alone says it (the
    maintainer, 2027-01-01). axRead gains one: whether a
    file that changes is told, on at first; off, there is no sound and there are no words (the maintainer, 2027-01-01).
    axFile has two: what a row of its list says, as names with commas from name, state, kind, size and date, the name
    always first and at first "name, state, kind"; and where it starts, the list at first or the address field (the
    maintainer, 2027-01-01). Others the maintainer chose on the same day: what a process says in axSettings, at first
    "name, memory, processor use, number"; time stamps in axAI and in axTerminal, off at first; and in axVault what a row of
    its search over another program says, at first "title, database, kind", the title always first and never a password,
    and which database is the default, where a new entry goes when none is open. axUtilities has no setting.
  - What is set for one list of axList is kept in that list and is none of these settings (the maintainer, 2027-01-01).
  - The pages of axSettings are forms, of check boxes and lists of options (the maintainer, 2027-01-01). What was
    changed counts when the form is saved, all of it at once: Ctrl+Enter saves, and Escape leaves, with a question first
    where something changed. On an app's own page a setting that follows axKit's offers As axKit with axKit's value, then
    its own values: On and Off for one that is on or off.
  - What is set for one database of axVault is kept in that database (the maintainer, 2027-01-01). Every field there has a
    switch each for: copied; said in a row; searched; put into another program. None is for an AI, a program or a picture,
    since axVault has no setting for AI and its window is left out of every picture (the maintainer, 2027-01-01). Password,
    user name and template are only what the switches start on. A user name and a template start with
    all four on. A password starts with one on, put into another program. **Its switch for the
    clipboard is locked off: it is there, says why, and cannot be turned on**; its switch for a row is
    locked off too (the assistant's). A field that was a password gets none of them by a change of its kind: its
    value is emptied first, which the user is told before, and a change of kind turns no switch on (the assistant's). No
    database of it is offered to an AI or a program (AX-11.25).
  - The permissions alone go down to the window (AX-11.18). "i do not think we should do window level settings except
    permissions unless i am forgetting some other importat window only thing": any other found while this is built is
    brought to them.
  - The settings of AI and of the network inherit as every other does, the app's own value winning; a local app has no
    setting of the network, since it makes no request. Above them stand two switches of all of axKit, one for AI and
    one for the network, that no app's value overrules. What each one stops is canon rule 8 (the maintainer's answer
    of 2026-12-31). **Both stand in every window's menu as well as in axSettings, and the menu only turns them off**:
    turning one on again happens in axSettings alone (the maintainer, 2026-12-31).
  - **What axKit keeps is one page of axSettings**: each place, what it holds, its size, Open, and Delete where deleting
    breaks nothing (the maintainer, 2026-12-25), and a button that cleans up the files of older versions (AX-5.14).
  - An inherited value says so and from where, in the place of the value's own word, so that the user can find where to
    change it ("a simple insertion of the string on top of the default word"). The words are open.
  - To confirm with the maintainer when it is built: what an app only remembers (recent folders, window places) is no
    setting and is stored apart.

  - The settings are one plain text file, and the keys the user changed are another (`docs/axKit/pieces.md`, "The keys
    can be changed by the user").

  Until it is built, the settings are as AX-5.1 to AX-5.12 say.
- AX-5.14 **Release 6 starts fresh** (the maintainer's answer of 2026-12-31: "Everything starts fresh"; decided, not
  built). No setting, list, template, history or agreement of an earlier axKit is read, brought in or converted, and no
  importer is built. The old files stay where they are, and axKit never deletes them by itself. The page of what axKit keeps,
  in axSettings, has a button that cleans them up at the user's word (the maintainer, 2027-01-01): it lists the files of
  older versions by name, asks, and then deletes them. **The one exception
  is an old clipboard history** (the maintainer, 2027-01-01): what axClipboard 3.7.0 to 5.10.0 kept of it on the disk, the
  copy beside it included, is deleted without asking at axClipboard's first start, which says so. The maintainer's
  development list alone moves, for the tools. What AX-5.4 to AX-5.8 say of an earlier version's files is today's code, until then.

### AX-6 Shared pieces

- AX-6.1 `AxKit.Core` is the pure code every app may use and no window needs (net10.0, no WinForms, unit tested in
  `tests/AxKit.Tests`), each piece with its bullet in `src/AxKit.Core/CLAUDE.md` and its notes in `src/AxKit.Core/notes`,
  which `NotesTests` holds to the sources.
- AX-6.2 `AxKit.Forms` is the WinForms code every app uses (checked with NVDA, its pure parts unit tested in
  `tests/AxKit.Tests`): the window base `AxKitForm` (AX-6.5), the kinds of window every app is on (the text editor
  shell `TextEditorForm`, the conversation window `ConversationForm` with the console window `ConsoleForm` over it,
  the item window `ItemForm` and the hotkey window `HotkeyForm`, `docs/axKit/framework.md`) and the shared controls;
  which app is on which window type is `docs/axKit/components.json`, which `ComponentsTests` holds to the code, what
  each type gives an app `tools/components.ps1 -Members <type>` prints from the code, and each piece has its bullet in
  `src/AxKit.Forms/CLAUDE.md` and its notes in `src/AxKit.Forms/notes`.
- AX-6.3 A piece moves into a shared project only when a second app needs it, in a commit of its own, with the
  accessibility review; it moves unchanged where possible (B-3).
- AX-6.4 The notices and the question area are the bundle's one way of asking the user something, so that every
  window asks the same way: a notice has a title, a text, named buttons that Enter and Escape reach, the key line and
  the chime; a question in the message field's place is a list or a field named with the question, Enter answers
  (in a list that arrived by itself the second Enter, below), Escape cancels. An app that needs to ask uses these and does not draw its own dialog.
  **Decided 2026-12-31, not built**: one dialog for information, a question and a form, and one queue for what arrives
  (`docs/axKit/pieces.md`, "The dialog" and "The queue"). What arrives never moves the focus. F12 goes to it, and one Escape
  leaves it in the queue. **In every dialog with a list of answers, whether it arrived or the user opened it, Enter twice
  answers, or Shift+Enter once** (the maintainer, 2027-01-01, in place of the one Enter of 2026-12-31): no time is measured,
  nothing is held for a first second, no setting turns it off, and a letter moves nothing there. A window with questions
  waiting does not close. A send while something waits for an answer is refused with the reason, the
  next send opens what waits, and after the last answer the user is back in the field with their text, nothing sent by
  itself (the maintainer, 2027-01-01). A form opens only by the user's own action. The points below tell what is
  built today: the list that can take the focus, the second Enter and the second Escape. Of them the second Enter goes on,
  for every list of answers now, and so does the grave alert's gesture with its second Escape (AX-11.20). The hold of a
  question's keys ends with this dialog (security record SR-38), since a charge takes its place.
  - **A list that arrives by itself is named by its kind, after the user's word** (the maintainer's words of
    2026-12-20; AX-9.1, Word said before a question): its name starts with its kind, "Question: ", "Permission
    request: " (a program's leave to use a tool), "Approval: " (a plan) or "Automation request: " (what offers to run
    something for the user: an AI assistant's request to run a window command, MC-7.3), from one table
    (`AxKit.Core/QuestionOpening`), and just before the focus reaches it the user's word is said, "Attention" by
    default, so that it is heard "Attention. Automation request: ...". Never before a list the user opened with a
    command of his own, nor before a question he brings up with his own key. The word comes before the AI caution
    of AX-11.12 and replaces none of it. In a conversation window (axChatCloud, axTerminal, axChatLocal) a list that
    arrives by itself while the view is the active control is shown at once and leaves the focus with the reader
    (the maintainer, 2026-12-22: "it should always arrive when it does... but it should not necessarily take the
    cursor"): the word, the kind and the focus key are said in place of the focus, "Attention. Automation request. Tab
    goes to it" (`QuestionOpening.BesideReader`), and the user goes to it with that key, where its hold starts again;
    Options, General, Go to a question as it arrives while I read the conversation (the view's own name in each window;
    `goToQuestionsWhileReading`, off in a new install) moves the focus to it as before (`QuestionOpening.StaysWithReader`).
    The words are said again each time the window becomes the active one while the list still shows unvisited
    (`UnvisitedQuestion`). axChatCloud hears such a list by its sound alone while its chimes are on, at its arrival
    and again at each return to the window while it waits unvisited, and its list has no name, nor the line over it a
    text, until the focus arrives there (the maintainer's decision of 2026-12-23, after a question spoken over and over
    while he read; `AxKitForm.BesideReaderSoundAlone`, `ControlArea.NamedWithFocus`; axChatCloud SPEC.md D33,
    Arrival); axTerminal and axChatLocal keep the words. A request (what a program or an AI assistant asks, shown by a request's road and so marked,
    never a list of the window's own that a run through axKit Tools opened) is never emptied unanswered: while one
    shows, every command that would put a list or a field of the window's own in its place, and Enter on a line, is
    refused with "Answer the question first. Tab goes to it" (`QuestionOpening.AnswerFirst`), by one guard,
    `ConversationForm.OwnListRefused` (`OwnListGuardTests`). In release 6 the line of everything that arrives by itself has
    one order, the word, the kind, who asks and F12 (the maintainer, 2027-01-01; decided, not built; `docs/axKit/pieces.md`,
    "The queue", 1).
  - **Everything that asks the user by itself is one system, the attention requests** (the maintainer, 2026-12-21:
    "make sure all similar things like the attention and requests to open apps and run code are all part of the
    unified attention request system and have the same spec for making composite earcons and will pipe cleanly
    through the event handler"; `docs/axKit/sounds.md`, "The attention requests"): a question, a permission request
    or an approval of a program shown in the window, an AI assistant's automation request (as a list or, where a
    window has no place for one, as a notice), its request to open an app ("Open axList?", MC-6.5a), a notice that
    arrived by itself, and a failure told in a notice. Each is raised in one place of the window base
    (`AxKitForm.RequestSound`, `RequestWord`), at the moments it had before: its sound at the door by the request's
    own kind (events.md EV-5.7), the sound each request has, chosen by the maintainer's ear, with no part shared by
    the requests (his decision of 2026-12-21, after hearing seven candidates for one: "it is fine as is"); then, just
    before the focus reaches it, the user's word, raised as the same kind; then the focus reads its name. Whether the word is
    said is one fact (`QuestionOpening.Arrived`): the request arrived by itself (a list's `byItself`, by which its
    Enter is two steps; a notice's `Unprompted`, by which it chimes) and no key or command of the user's put it before
    him; so it is never said before a list whose Enter is one step, nor before a notice that does not chime. Nor before
    a notice shown at the user's own moment (`Notice.WordBefore`, the window base's `UserMoment`, the fact that decides
    a notice's hold): an error notice that answers his own key, a save that fails as he presses Ctrl+S, keeps its
    sound and its hold and has no word (the maintainer's decision of 2026-12-21, "No, not after my own command"); the
    same error after an await, a timer or a run through axKit Tools has it. Nor before any notice or form of a
    window that a key of his, pressed anywhere, opened for one task (`AxKitForm.OpenedByGlobalKey`: Add a task from
    anywhere, New template from the text, every hotkey window): the whole window answers his own key, so its forms
    keep their sound and have no word (the maintainer, 2026-12-21: "we should only use that word for dialogs within
    an app not for the global wizards"); an AI assistant's request keeps its word there too. No notice and no window
    composes its own sound or word (`EventDoorTests`).
  - **A letter presses a notice's button only with Alt** (the maintainer's decision of 2026-12-08), in every notice
    and form: Alt with a button's underlined letter presses it from wherever the focus is in the notice. A plain
    letter presses nothing, also with the focus on a button, a check box or a radio button, where Windows would press
    the button with that letter: a key meant for somewhere else never answers a notice. In a field the letter is
    typed, in a list it finds as every list's letters do (AX-8.6), and a letter the notice gives a meaning keeps it.
    Alt with a letter that no button of the notice has presses nothing, and the menu bar stays closed behind the
    notice. One place holds it for every notice (`OverlayPanel.ProcessDialogChar`; `OverlayPanelHoldTests`). The
    notices that let what an AI assistant asked happen carry no letter at all (docs/axKit/mcp.md MC-7.3).
  - **A question that arrives by itself holds its answering keys** (the rule is written once, in
    `AxKit.Core/KeyHold`, and tested with a clock and with the key messages Windows sends: `KeyHoldTests`,
    `ControlAreaHoldTests`, `ControlAreaKeyMessageTests`, `OverlayPanelHoldTests`). A question or a notice
    the user did not open with a command of their own has not been heard when it appears, and a key that reaches it
    then was meant for what stood there before: a message being typed, or the question just answered, whose Enter
    was pressed twice. So for a moment after it is shown (one second) its answering
    keys do nothing: in a list of the question area Enter, Escape, Space and everything typed (a letter, a digit, a
    punctuation mark, with Shift or without); in a field there Enter and Escape, what is typed going into the field;
    in a notice Enter and Escape (each also with Shift, which a window takes for the same press), Ctrl+Enter, Space
    on a button or a check box, a button's letter with Alt, and a letter the notice gives a meaning. Escape is held
    like Enter because it answers too: it presses the notice's cancel button, and for some notices cancelling acts.
    The keys that only move (the arrows, Page Up and Down, Home, End, Tab) are never held. Five things hold, and no
    caller can turn them off:
    1. *Whatever came before.* A question that follows the user's own answer arrives by itself too: that the user
       acted a moment ago says nothing about the new question. Whether the user acted lately may decide whether a
       chime plays, never whether the keys are held.
    2. *One hold for each control of the question area, never shortened.* A control's hold is its own, new with the
       control: a second from when it appears, and, for the control that was answered, as long as the window says
       after the answer went (three seconds in axChatCloud, so that a second Enter does not send it twice). There is
       no call that ends a hold early. The control shown next has a hold of its own and takes over nothing of the
       one before: its own second is what protects it. A notice shown while
       another notice's hold runs still takes over what is left of that second.
    3. *Every control the question area shows holds*, with one exception that its caller must write out as
       `hold: false`: a control the user opened with a command of their own a moment ago, whose first keys are meant
       for it (Go to line, an editor's offer, axTerminal's recent commands). `ControlAreaHoldTests` lists those
       callers and fails on any other, and on a hold that is worked out instead of written. One opened by a command
       run through axKit Tools is held all the same (`AxKitForm.RunForMcp`, `ControlArea.HoldAsArrived`). *Every notice
       holds too*, a form (`ShowForm`) and a notice with a field (`AskText`) among them, with the same kind of
       exception, written out: `Notice.ByUser()` (`AskText`'s and `ShowForm`'s `byUser: true`), for the first result
       of the user's own key or command shown in the same breath: a help or a read-only text, the details of what is
       selected, an explanation chosen from a list, the Find notice and the command palette, a field or a form the
       command opens, the command's own confirmation. **A question whose default answer loses or ends something is
       not let go by the key's release**: it holds by time, whoever opened it (Clear the history?, End process?,
       Discard the changes?, New session, Restart now, Write over), so that Enter pressed twice cannot confirm it: the
       maintainer's decision of 2026-12-15, on the proposal of the reviews of 2026-12-14, beside his decision of
       2026-12-02 for every other notice he opens. `Notice.ByUser()` itself
       leaves a notice held when its default button is not the cancel and it has no field to type into, as the
       notice is built, whatever its source looks like; a maker whose default loses nothing says why,
       `ByUser(defaultLosesNothing: ...)` (Save changes?, Archive it?, a form's button, Let axKit Tools read?, whose
       Turn on the same menu item turns off), and `NoticeHoldTests` lists those makers. What a program, a
       job, a flow or an AI assistant asks is never one, nor a question a flow can bring (the closing question, Save
       changes?), nor one shown after a Windows dialog or an install. `NoticeHoldTests` lists the callers and fails
       on any other, and on one made after an await, a post (`BeginInvoke`, `Post`), a timer's tick, a task or a
       continuation in the same member; what reaches a shared helper from elsewhere is not seen there, and the window
       base catches it at run time. The window base takes the exception away again where it cannot hold. *Shown at a
       moment that is not the user's*, a `ByUser` notice holds for the full moment with its chime, exactly as one
       without the mark: the moment is the user's only while a key of the user's, a menu item picked (by the user,
       the palette or a script) or the palette's posted run of a command is being handled, that one message of the
       window's thread and no later one (`UserKeyMoment.MarkInput` and `InInput`, counted by a message filter of
       the thread, `MessageCount`; `AxKitForm.UserMoment`), never inside a message another thread or program sent,
       never while a run through axKit Tools is on and never for a click made through it (its pick marks nothing), never
       from the start of a loop of Windows' own inside the message (the system menu, a move or a size from the keyboard),
       and never inside or after a modal loop. After an await, a post, a timer's tick, the end of a program or an install it
       is not; a window key pressed while a menu is open runs posted, as the user's command for its length. *Without the chime* it holds when shown by a notice's button or in the action after one closed (what
       follows an answer arrives by itself, point 1), inside a command clicked for a program through axKit Tools
       (`ClickedForToolCaller`; docs/axKit/mcp.md MC-7.9), whose own code says `ByUser` for the user's key, and after
       a Windows dialog the command ran (Save as, then "Save as UTF-8?": the key that closed the dialog was the
       dialog's; `UserKeyMoment.LoopEnded`, from a modal loop's end until the next key of the user's that reaches the
       window's own key handling, so that after a dialog a list's Enter or a mouse pick still holds by time, without the
       chime, until such a key) (`Notice.AsShown`, which `AxKitForm.ShowNotice` asks first). **A notice the user opened takes its keys when
       the keys that opened it are let go** (the maintainer's decision of 2026-12-02; the wait ends after a moment at
       most, below): a `ByUser` notice
       shown at the user's moment (Keyboard shortcuts, About, a field or a form, a menu item chosen with Enter) has
       no timed wait of its own: the panel notes which keys are down as it is shown (`GetKeyboardState`, read as the
       window's thread reads the keyboard) and holds its answering keys until each of those is up (a key up, the
       window active again, or a fresh press finds it up; a key pressed after the notice opened is not waited for, a
       repeat never answers; a key-up that may be NVDA's counts later: in a text NVDA sends each repeat of a held
       Enter, Backspace or Delete on as a fresh press and release, so the key-up of such a key whose last key-down
       came to a text, marked or not (NVDA's first key-down sent on after one it let through may be marked, since
       Windows still reads the key down), lets the key go only once the time of that rule (below, "A repeat never answers"; a
       second on the maintainer's computer) has passed since it with no new key-down of it, and a key-down of that key
       within the time, wherever it goes (a list, a check box or a button of the notice, where Windows may send it
       unmarked after NVDA's key-up), is the key still held: no answer and no sound, and the time starts again; while
       a key whose last key-down went to a list, a button or a menu is let go at its key-up (a key let go there and
       pressed again answers at once), and is waited for again when a key-down of it that NVDA may have sent on (in a
       text, a repeat by its time) comes within the time of that key-up, since the key-downs that keep coming are the
       key never let go (a key-up after the list's Enter that opened axList's form: an order not measured under NVDA,
       where the key-up more likely follows NVDA's first key-down sent on in the form's text; the window scripts'
       `held resent` reproduces the symptom by the first order, `HeldEnterTests` holds the second; 2026-12-22);
       measured 2026-12-22: Escape pressed while Enter was held came 0.7 ms after such a key-up and closed axList's
       form, `AnswerKeys.UpMayBeResent`, `OverlayPanel`), and at most for the moment a timed hold lasts (`KeyHold.DefaultMs`), whichever comes
       first: after that Escape always closes it and Enter answers it. A held Enter never answers it; an Enter let
       go and pressed again does (`tests/scripts/axCalc/06-confirmation-holds.txt` shows Variables taking its keys
       at once and Clear the history? holding). The table of `NoticeHoldTests` stays as the list of the places that
       may be the user's at all. `Notice.ByItself()` adds the chime of a notice
       that arrived by itself (`Notice.Unprompted`), and what may be worked out is only that chime (`Notice.Silent`).
       The text a run through axKit Tools carries is typed into the field the run opened and its button run without the
       hold (`OverlayPanel.Fill`, as `ControlArea.Fill`): no key of the user's, which is what the hold is for.
    4. *The hold counts again from when the focus arrives.* The moment is there so that the question is heard before
       a key answers it, and NVDA says a question when the focus reaches it, not when it is drawn. What arrived by
       itself therefore starts its second when it is shown and again each time the focus comes to it, whoever moved
       the focus: the window's own timer (axChatCloud puts the focus on a question a second after showing it when the
       user was in the conversation, the very moment its first hold ends: an Enter typed in the conversation
       would then approve a file unheard), a notice that closes and hands the focus to the
       question under it, the window becoming the active one again, a menu that closes, and the user's
       own focus key. The last is accepted: after F6 or Tab into a question that arrived by itself, its answering
       keys wait the second once more; the arrows move at once. One arrival starts nothing: when the user went from
       a list into notices of their own (`ByUser`, the palette or a help text by its key, an explanation chosen with
       Enter) and the last of them closes, the focus handed back to that same list starts no second, since the
       user heard the list before they opened the notice (`ControlArea.FocusReturned`, called by the window base
       alone, `AxKitForm.FocusBackAfterNotice`); after a notice of the chain that held, to another control, or to a
       list the user left while its own hold still ran (a palette opened inside the hold and closed at once would
       give the list back with its second run out; noted when the first notice opens), it
       starts as always. A notice does the same when the focus comes back into it or its window becomes the active
       one. A control the user opened themselves (`hold: false`) starts no hold when the focus arrives either. And
       the field of a conversation window holds its Enter for the same second when the window itself puts the focus
       back into it because a question that arrived by itself has closed (`ConversationForm.CloseArea`, an AI's
       request answered), and because a notice that held its keys has closed
       (`ConversationForm.FocusBackAfterNotice`): an
       Enter meant for the question would otherwise send whatever the field holds, in axTerminal a command. After a
       list or a notice the user opened (axTerminal's recent commands, whose Enter puts a command into the field for
       the next Enter to run; a help text) the field holds nothing.
    5. *The hold is asked where an answer is taken, not only where a key is read.* In the question area every
       callback that takes an answer (the list's choice, its Escape, a letter of the list's own, a typed character,
       a field's Enter and Escape) passes one gate after its key was read (`ControlArea.Takes`), and in a notice the
       one method that runs a button (`OverlayPanel.Choose`), whatever pressed it: a key, a click, a letter with
       Alt, the window's own press of the default button, UI Automation's Invoke. Held, the gate raises the refusal
       and nothing happens. So a key path that the reading of the keys does not know is harmless, Shift+Enter and
       Shift+Escape among them, for which a window presses its buttons as for the plain keys. The conversation window's field asks its
       hold the same way where Enter and Ctrl+Enter send (`ConversationForm.FieldTakesEnter`).
    Two rules stand beside the hold, for the question area and the notices alike (`AxKit.Forms/AnswerKeys`):
    - **A repeat never answers.** A key that answers and arrives as the repeat of a key held down (Windows marks
      such a key message: the key was down already) answers nothing, held or not, and makes no sound: a repeat is
      not a press. Without this a key held down longer than any hold would answer whatever came in the meantime, the
      next question on the answer its list starts on. In a list of the question area that is Enter, Escape, Space
      and every letter and digit, a screen's own letter among them; in
      a field there Enter and Escape; in a notice every key named above. In the field of a conversation window a
      repeat of Enter or Ctrl+Enter never sends, in axChatCloud, axTerminal and axCalc alike, so that an Enter held a
      moment too long does not answer what the program asks next. The arrows repeat, and so does everything typed
      into a field. **In a text, a key-down of Enter, Backspace or Delete that comes within a second, or within
      Windows' repeat delay and a margin of 100 ms when that is longer, of the same key's last key-down or key-up,
      with no other key between, is a repeat: it does nothing and makes no sound; a key held down is taken once, and
      what the repeats of an Enter cut off is said a moment after it is let go.** One rule, one time
      (`AxKit.Core/HeldKeyRun.WindowMs`): the second (`KeyHold.DefaultMs`) is the time an Enter in a text was a repeat
      within before 2026-12-22, so that a doubled Enter up to a second apart is still taken once; the delay is
      Windows' own keyboard setting, read from Windows each time (`SPI_GETKEYBOARDDELAY`, 0 to 3 for about 250 ms to
      1 second), and with the margin it is the longer only at the setting 3, 1.1 s, where a keyboard's first repeat
      comes after the second; the margin is the one number of axKit's own beside the second
      (`AxKit.Core/HeldKeyRun.MarginMs`), since the keyboard's first repeat came some 20 ms after the setting and
      message times move in steps of about 16 ms (measured 2026-12-22 on the maintainer's computer, NVDA running, his
      own finger: a held key's first repeat 520.8 to 522.9 ms after the press at a setting of 500 ms, the repeats after
      it 19 to 52 ms apart, each re-sent key-up 2 to 17 ms after its key-down; the time there is the second). In a text (a field, a notice's text, the message field, an editor) an Enter, plain or with Shift,
      within that time of the Enter before it, acted on or not and wherever it went (a menu, a list, another control,
      the same field), or of its key-up, with no key-down of another key (a modifier's too) and no typed character
      but a line break between, is a repeat, and so is the character it types; so is a Backspace or a Delete, with
      any modifier but Alt, within that time of the one before (and Backspace's character): in an editable text NVDA
      takes these keys and sends each on as a new press and release each time the keyboard repeats it, without the
      mark (measured 2026-12-15: Enter held two seconds in the message field said "Nothing to send" about fifty
      times, and closed the Keyboard shortcuts notice that Enter had opened from the menu; 2026-12-22: Backspace held
      in axDown's navigation mode said why at every repeat). Each key-down is judged against the one before, so a key
      held for ten seconds is one press to its end, and the key acts again once that time has passed since its last
      key-down or key-up. Another key or a character between ends the run,
      since a held key makes nothing but its own presses: "2, Enter, 3, Enter" typed fast, "y, Enter" after a command's
      Enter, and text a program or the window scripts send as characters alone all act. Such an Enter, like a marked
      repeat, makes no sound when it is taken; such a Backspace or Delete in navigation mode plays the refused sound
      without its words, as a marked repeat does (AX-8.13). But NVDA cancels its own speech at every key press, a re-sent Enter
      included, so the words the run's first Enter brought ("Nothing to send") are cut off while the key is held; no
      window can stop that. So each such Enter taken in silence puts off one wait of a quarter of a second
      (`HeldKeyRun.AfterMs`, 250 ms; the window's own one-shot timer), which ends a moment after the key is let go, or
      after a single quick second press; then, once, in the window that holds the text: words the window gave the
      screen reader after the run's first Enter and no later than its last repeat taken are said again, the newest of
      them, words only (the sound that came with them is not played twice); words given after the last repeat were
      heard, and nothing is said again; with nothing said since the run began, a notice says its text as its own
      read-in-full command does, and anywhere else the refused sound plays once, so that a person's quick second
      Enter on something that says nothing is never swallowed in silence (the maintainer's hearing of 2026-12-15,
      "i hear two earcons", and his decision of the same day). Another key, a typed character or a fresh Enter ends
      the wait and nothing is said. A marked repeat gets nothing of this. The window notes the words it gives the
      screen reader with their moment where every announcement reaches it (`EventDoor`, `AxKitForm.NoteSaid`), on
      the clock of the key messages' times. Every key-down, key-up and character the window's thread takes is noted,
      at the message's own time, by its first message filter (`MessageCount`); the one function `AnswerKeys.IsRepeat`
      asks it (`AxKit.Core/HeldKeyRun`), where a repeat of Enter is taken `AnswerKeys.RepeatTaken` starts the wait,
      and the key test (Help, Diagnostics, Test a key) names a held key once. A
      window's own filter of its keys asks the same function (`ConversationForm.IsKeyRepeat`: axChatLocal's, so that
      the Enter that sent a message, held, does not end the reading of the reply), and `HeldEnterTests` holds that
      nothing under `src` reads the mark by itself. Nothing changes for a list or a button, where NVDA lets the key
      through marked; nor for a document or a field of several lines, where Enter is a new line and nothing asks;
      nor is Ctrl+Enter, Alt+Enter, Alt with Backspace or Delete, or any other key judged by time (NVDA sends on in a
      text Enter and the numeric keypad's Enter alone of the keys that answer, read from its own files 2026-12-15, and
      the arrows and the other caret keys, which only move and are never asked whether they repeat), though such a
      key with a modifier is the key before for the one after it. Without NVDA nothing changes for a key whose
      repeats Windows marks. What the rule costs is a person's quick second press of such a key in such a text
      within that time (a notice opened with Enter and closed with Enter at once, Enter twice at a shell's prompt,
      Backspace twice in navigation mode): it does nothing, what the first Enter said is said again a moment later
      (or the refused sound plays, when it said nothing), and it is pressed again.
    - **A held key is heard.** A fresh press of an answering key that a hold takes raises the kind of event
      `Refused` at the door (bundle rule 13; no words, which would
      cut off NVDA's reading of the question), at each press, with no limit. A key that did nothing is never
      silence: whatever a held list takes is heard, Shift with a letter and a punctuation mark included. Whether
      the sound stays is the maintainer's to hear.
    - **In a list that arrived by itself, Enter answers at the second press** (the maintainer's decision of
      2026-12-20). Whether a list arrived by itself is a value of its own, given where the list is shown
      (`ControlArea.ShowList`'s `byItself`), never worked out from the hold nor the hold from it. A list that a
      program or an AI can make appear arrived (a program's question: Claude's question, a permission request, a
      plan's approval, axChatCloud's lists, which come of what Claude Code answers; axChatLocal's Choose the model
      offered after a connection; an AI assistant's request; any list that a command run through axKit Tools opened)
      and takes two Enters; a list the user opened with a command of their own (axChatLocal's Session and Options
      lists, the door's question of axKit Tools, axTerminal's recent commands, an editor's offer) keeps one, held or
      not. When in doubt a list arrived; `ControlAreaHoldTests` holds every list shown as opened to a closed list of
      callers. The one place that decides it is the area (`ControlArea`, its `Finish`), never a window; Escape there
      is two steps as well (the next point). The first Enter
      that the hold lets through answers nothing: it charges the answer the focus is on, raises the kind
      `AnswerCharged` (a rising swoop and a note) and says, through the window's `Announce`, "Enter again answers:"
      and the answer. The next Enter answers it, however long after: no time is measured, and there is no setting;
      the kind `ChargedAnswerSent` (a low note and a falling swoop) is raised once the window has taken the answer,
      in place of its sent chime, and never after a refusal (what was asked no longer waits, nothing ticked), which
      is heard alone. The second Enter must be a new press: the key let go between the two (the list's own key-up of Enter),
      and a held Enter, whose repeats never answer, never counts; an Enter that the hold took charges nothing. Any
      other key in the list (an arrow, a letter, a digit, Space, Escape, which does nothing else then (the next point), Tab, a window's key such as F7 or Ctrl+Q,
      a character that comes alone), the selection or a tick changed without a key (a click, UI Automation), a menu
      item of the window picked, by the menu's own keys, a click, the palette, a script or axKit Tools, before its
      command runs (the focus stays in the list, and the menu's keys never reach it: the one Enter after a menu
      command answered, measured 2026-12-21; `ControlArea.MenuPicked`, from the window base's one place of every
      pick), the menu bar opened without a pick (Alt let go, F10, a click on it: `MenuActivate`, so Alt keeps the
      charge only while it is held for another key that opens no menu), the focus leaving the list, and the question
      shown again or replaced lose the
      charge, with the kind `ChargeLost` (a falling swoop) when one was held; Shift, Ctrl, Alt or Windows pressed
      alone keep it, since Ctrl stops the screen reader's speech. Shift+Enter and Ctrl+Enter answer at once, through
      the same gate as every answer (`ControlArea.Takes`): never inside the hold, never as a repeat, and heard as
      `ChargedAnswerSent` exactly as the second Enter is (the maintainer's word of 2026-12-21), in a list that
      charges; in a list the user opened they play the sound an answer plays otherwise. An answer's
      number answers as before. The rule is `AxKit.Core/AnswerCharge` (`AnswerChargeTests`), the keys
      `ControlAreaKeyMessageTests`; the hold and the rules above are unchanged by it.
    - **In a list that arrived by itself, Escape leaves at the second press** (the maintainer's decision of
      2026-12-24: "require double esc to leave an attention alert with the same charging noise and a different closing
      noise since it is not a send"), in the same lists as the second Enter and nowhere else: a list the user opened
      keeps its one Escape, as it keeps its one Enter, and a field keeps both. The first Escape that the hold lets
      through leaves nothing: it charges leaving, raises the same kind `AnswerCharged` (the same sound) and says,
      through the window's `Announce`, "Escape again leaves:" and what leaving does in that list, named where the list
      is shown (`ShowList`'s `leaving`, which `ControlAreaHoldTests` wants in every call of a list that arrived):
      "cancels" for a program's question and a choice a program offered (axChatCloud's lists, axChatLocal's models
      offered), "answers No" for an AI assistant's request (every window's), "goes back" for a list the user opened that
      a command run through axKit Tools showed. The next Escape, a new press with Escape let go between (a held
      Escape's repeats never count), leaves as one Escape did before, and the kind `ChargedLeave` is raised once the
      window has taken it, never after a refusal. `ChargedLeave` is distinct from `ChargedAnswerSent`, since leaving is
      not a send; its sound, three short struck notes falling (G5, D5, G4), is the maintainer's pick by ear of 2026-12-24 ("close, three struck notes down"), and its words are the leaving's own. The two charges exclude each
      other, each press of either key one step: Escape while the answer is charged loses that charge (`ChargeLost`)
      and does nothing else, so that leaving then takes two more Escapes; Enter while leaving is charged loses it the
      same way, and answering takes two more Enters. Any other key, the focus leaving, a menu pick and the list shown
      again lose a charged leaving as they lose a charged answer. **Shift+Escape leaves at once**, the double Escape
      in one press, through the same gate (`ControlArea.Takes`): never inside the hold, never as a repeat, heard as
      `ChargedLeave`, spending any charge held without the sound of a loss. The pairs are so: Enter twice or
      Shift+Enter answers, and Ctrl+Enter, the main-action key, answers at once in such a list as it did; Escape twice
      or Shift+Escape leaves. In such a list Shift+Escape is the list's own key, taken before the window's commands
      (axTerminal's Shift+Escape, Send Escape to the shell, acts in its command field and conversation, never inside a
      list of the control area that charges); in a list the user opened it stays what it was (no answer of the list's,
      and the window's command where it has one). Ctrl+Escape is never used: Windows opens Start on it.
    The plan of 2026-11-27 to make every question a list that starts on its confirming answer was dropped by the
    maintainer on 2026-12-21 (`docs/axKit/plan.md`, layer b): notices stay standard forms, and for what an AI or a
    program asks, No stays where the answers start (root rule 11, SR-41). The update notice starts on Later
    (AX-3.1), and a form of a first start never starts on yes (`docs/axKit/plan.md`, phase 2, 11). Decided and not
    built: a program's alert starts on a deny (2026-12-24), and Enter twice, or Shift+Enter once, answers it once F12 has
    gone to it (2027-01-01). The alert of the most dangerous class of acts, the grave alert, is the one exception to where the answers start and to how
    a list that arrived is answered: it starts on allow, and an allow is given only by a
    gesture of its own, Shift held and two Enters or four Enters; a plain Enter, Ctrl+Enter, one Shift+Enter and a
    number answer nothing there. The leaving rule holds there as a deny: Escape pressed twice denies, and
    Shift+Escape is one deny (the maintainer's answers of 2026-12-31; AX-11.19, AX-11.20). Decided on 2026-12-31 and
    not built: **what arrives by itself moves nothing**, whether the user types or not, and it is said once. The rules
    are the queue's (`docs/axKit/pieces.md`). His words: "we should try to
    use the answer 1 that does not move focus as the defauly behaviour, but i suspect there will be subtle moments when
    we need to figure out how to gracefully handle this". Those moments are found and handled one by one, each brought
    to them.
    The hold and the charged answer above are the one thing between a doubled, held or typed-ahead Enter and a yes the
    user never heard, so a change to them is a change to that protection, and a new way for a question to appear
    goes through the question area or a notice and nowhere else: a question built on them has rules 4 and 5
    without writing them. A notice the window opens for the user's own command, which is that command's first
    result and whose default answer loses or ends nothing, holds only while the keys that opened it are down, and a
    moment at most, and says so with `Notice.ByUser()` (point 3); everything else holds for its moment.
    A notice that comes by itself (no key of the user's handled, not from a notice's button) in place of a question
    the user has not answered (a notice that holds and has a cancel and a second choice, whatever its default: an AI
    assistant's request to run a command included) runs that
    question's cancel first, as Escape would, so that what waited on it hears a no at once, and its text begins with
    "Replaces:" and the question's title (`Notice.ReplacesUnanswered`,
    `Notice.Replacing`, `Notice.InPlaceOf`), so that the question never goes without an answer and without a word. The
    plainer of the two ways: no queue of notices; a notice that only informs or shows progress is its flow's own,
    which replaces it with its result. **A progress notice comes back** (the maintainer's answer of 2026-12-14): a
    progress notice with its Cancel (the update's download, axChatLocal's model download, a program's install)
    that another notice takes the place of while it shows (one that came by itself, an error) is kept by the panel
    (`OverlayPanel.Covered`), and so is one the command palette opens over (the palette, and a notice the command
    run from it shows, cover it in turn, `KeepCovered`); whenever the notice over it closes, answered, by Escape or
    by the palette, and nothing else opens, the window base shows it again, the same notice with its Cancel, its bar where the work stands, holding its keys for its moment as
    everything that comes by itself, and says where the work stands once NVDA reads it ("45 percent",
    `OverlayPanel.StandsWords`; nothing while the total is unknown). If the work ended meanwhile, nothing comes
    back (`Notice.StillWanted`, which every progress notice gives; `NoticeHoldTests` reads the sources for it), and
    what ended is said as its flow says it.
    A modal loop ends "opened by the user": a Windows dialog, the shell's
    dialogs and menu, any dialog of the system's inside the command of a key runs keys of its own, and the notice the
    command shows after it is no first result of that key any more; it holds for its moment, though made `ByUser`.
    Every modal loop of a window goes
    through the window base's one place for it (`AxKitForm.InModalLoop`, `ShowSystemDialog`; `ModalLoopTests` reads
    every source for one outside it). So the Enter that closes Save as, pressed twice, never answers "Save as
    UTF-8?", which Ctrl+Shift+S "opened" seconds before.
    A tick of a list with check boxes is an answer too: inside the hold a click or UI Automation's Toggle, which pass
    no key, change no box and are heard.
  - **Nothing unseen in what is asked.** The name and the answers of every question in the question area are shown
    with each character that is neither seen nor heard written out as its code (`AxKit.Core/DisplayText`,
    `DisplayTextTests`), by the area itself, so that it holds for every window. Which characters these are is said
    by Unicode's own classes, not by a list, which is always found short: every
    code point whose general category is Format, Control, Surrogate (half a pair, alone), PrivateUse or
    OtherNotAssigned, the line and paragraph separators, and the default ignorable code points that have another
    category (the fillers, the variation selectors, the combining grapheme joiner; the Unicode Character Database,
    DerivedCoreProperties.txt). A few exceptions keep an emoji an emoji and a word a word, each between characters
    that make it seen and never next to ASCII or a sign of mathematics, money or a modifier ("&gt;", "|", "=" are
    symbols by their class, and a joiner between two "&gt;" would show "echo added &gt;&gt; target.txt" for what bash
    runs as a truncation): U+FE0F
    right after a picture of Unicode's Extended_Pictographic set (one table of ranges, emoji-data.txt) or in a
    keycap; U+200D between two such pictures, the first of which may carry its U+FE0F or a skin tone; U+200C
    between two letters of a script that writes with it (Arabic, Syriac, the Indic scripts); the tag characters of
    the three recommended flags (England, Scotland, Wales). Two characters that are seen yet look like nothing are
    written out as well: the braille blank (U+2800) and **a combining mark on anything but a letter**: a mark (categories Mn, Mc, Me) whose cluster does not begin with a letter, at the
    start of a text or on a sign, a digit, a space, a picture or a hidden character, in every text. A mark rides on
    the sign before it: "&gt;U+0338&gt;" reads as two signs, one crossed out, and bash runs "echo added &gt;U+0338&gt;
    target.txt" as a truncation into a file named by the mark. Marks on letters stay (a decomposed accent, the vowel
    signs of Devanagari and Arabic); a keycap's U+20E3 after a digit, # or * with its picture selector stays an emoji
    in a question's answer, and shows its parts in a command. A hidden character is no letter for this rule, though
    its category says so (the Hangul fillers U+3164, U+115F, U+1160, U+FFA0 would carry a mark unseen). In ordinary
    text a U+200D or U+200C right after a virama (canonical combining class 9)
    stays, since it asks for an Indic half form or keeps a conjunct apart.
    **No hidden character in a command, ever**: in a command offered to run and in the label
    of a permission question (`DisplayText.VisibleCommand`) none of these exceptions holds, every joiner, non-joiner,
    variation selector and tag character is written out, emoji or not, since a command is run and not read, and so is
    a space that is not the plain one (a no-break space, an em space), since it reads as a space and a shell may take
    it for part of a word. A question's name and its answers keep such spaces (`DisplayText.VisibleLine`): they are
    sentences, Claude Code itself writes a no-break space after its bullets, and the command a permission question
    names is in its label, which every answer carries.
- AX-6.5 **The window base.** Every window of an app derives from `AxKit.Forms/AxKitForm`, which holds what the
  windows share and no app copies: the notice flow (`ShowNotice`, `CloseNotice`, `Fail`, `ShowError`; Alt, F10 and
  the window's shortcuts swallowed while a notice shows), `Announce`, the text font with its size keys and the
  Windows font picker (the choice said), the window's place and size, the settings saving and the notice for a
  settings file that could not be read, the Window, axKit and Help menus with the
  update check, the update notice and the install in place (AX-3), find in a text box, in a list, in a transcript
  and in a notice's text (one Find notice, one last text), Copy diagnostics (the account's name, its paths, e-mail addresses and ids replaced by `Redaction`, since it is meant for a public bug report, security rule SR-94), `OpenUrl`, `OpenInExplorer`, the
  Windows folder picker (`ChooseFolder`), `Do` (a command's task with an escaped exception turned into a notice),
  the hand-over from a starting process of the app (`AppMessage`, answered at once and applied after; a verb that
  hands over a place carries whether the starting process is a window a run through axKit Tools started, and then
  its paths join no recent list and no Recently closed, mcp.md MC-7.0), the submenus
  and the menu every window has (Options → Text, General and Developer; Help: `CreateTextMenu`,
  `CreateGeneralMenu`, `CreateDeveloperMenu`, `CreateHelpMenu`, each with the window's own items in their place;
  `Toggle` for a checked setting; `CreateExitItem` for the last item of the first menu), the
  window's pipe for axKit Tools (`McpChannel`, MC-6.2), the window role for NVDA
  (AX-7.1) and the common part of the key switch (the text size keys everywhere, the palette on F1 and Ctrl+Comma, Ctrl+S). A
  window adds its controls (the `Overlay` first) and fills in the hooks: the F1 text, what to hide for a notice and
  what to show after, the control the focus falls back to after one (`FocusTarget`), whether the chime follows a
  setting, what gets the font, how the new version starts it again (`RestartArguments`, by default the app's verb and `PathInHand`; `UpdateRestartText`), what
  to note of an update (`UpdateNoted`), its diagnostics lines, the control its announcements are raised on
  (`AnnounceSource`), what Ctrl+S does (`SaveCommand`;
  "Nothing to save here" by default), what it does with a hand-over (`TakeHandOver`), how it reports a settings file
  it could not read (`SettingsNotRead`; a notice by default, a system line in the console windows), and its own
  keys, as commands (docs/axKit/app-kit.md AK-2; `ProcessWindowKey` for what must come before them). **The focus across a notice is one rule, the base's**: when the first
  notice of a chain opens, the control that has the focus is remembered and `OnNoticeOpened` is called with it; a
  notice a notice's button opens, or one shown while one is open, continues the chain; when the last one closes,
  `OnNoticeClosed` is called and that control gets the focus back if it is still there and visible (the Actions
  list of axFile, an item's fields, a transcript), and `FocusTarget` otherwise (an answered question's list, the
  message field behind a question). No window decides where the focus goes after a notice. The
  settings each window needs are an abstract class in `AxKit.Core`, `WindowSettings` (the text font and the
  window's place, and `Change`, one change of the file, AX-5.7; the update check at start is the bundle's,
  `BundleSettings`, AX-3.1), which every app's settings class derives from while its file keeps its own shape. The base is one class
  in partial files, one per section (the hooks and the menus, the notices, find, the fonts, the updates, the palette).
- AX-6.7 **The words of every window are in tables** (the maintainer's answers of 2026-12-31; decided, not built;
  `docs/axKit/plan.md`, step 2). Each app has one table of its words and the bundle has one shared table, all rows in
  C# as every contract table is (canon rule 10). Files are for translations alone, one for each language. Code names a
  sentence by its row. A test fails on words typed in a window's code that are not from its table, as `HandKeyTests`
  does for keys. The words move into the tables app by app.

### AX-8 Keys

- AX-8.1 Every key an app handles is one of two kinds: **bundle-wide**, meaning the same in every window of axKit, or
  **window-specific**, meaning something in one window only. Each app's keyboard table in its spec marks every key
  with its kind.
- AX-8.2 Bundle-wide keys are defined once, in `AxKit.Forms/BundleKeys`, a plain static class of constants, and every
  window uses those constants. The list: F1 the command palette with the keys, palette and help in one, and
  Ctrl+Comma the same, its second key (AX-10); Tab,
  Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab and F6 move between the window's controls (and between a notice's text, field
  and buttons; in an editor with no field under the text, Ctrl+Tab, Ctrl+Shift+Tab and F6 have nowhere to go and give the edge sound); Ctrl+F find, F3 and Shift+F3 next and previous, in a notice's text as well (AX-7.2); Ctrl+S save (what the window holds: the editors' file; axChatCloud and axTerminal, which have no
  document of their own, export their transcript to a text file with it, from the bottom of their first menu, so that
  Save and Save as keep their place in the editors' and the first menus share one order; a window with nothing to
  save says "Nothing to save here", axProcess adding the keys that do something, through the base's `SaveCommand`); Ctrl+Plus and Ctrl+Minus text size; Enter and Escape on a notice; Page Up and Page Down one screen in an
  edit control, then the very start or end of its text, so that repeated presses always get there, and in a field
  of one line its start or end at once, the edge sound when already there (the maintainer's ask of 2026-11-23;
  `EditKeys.Page`; a window that gives these keys to a list under its field, the palette and the hotkey windows,
  keeps them); in a text field of several lines Ctrl+Up and Ctrl+Down the start of the previous and next logical
  line, Ctrl+Shift+Up and Ctrl+Shift+Down the start of the previous and next paragraph, Ctrl+Page Up and Ctrl+Page
  Down the start and the end of the paragraph, Alt+Enter a new line after the paragraph and Alt+Shift+Enter one at
  the end of the field (AX-8.19); F4 a report to axKit's maintainer (docs/axKit/reports.md RP-2.1); F9 the status bar said by axKit itself, in a notice too (`BundleKeys.SayStatus`, AX-7.10); F7 read in full what you are on, in a notice its text (`BundleKeys.ReadInFull`, AX-8.18 rule 5); Ctrl+Space edit mode or navigation mode in an editable text of several lines (`BundleKeys.ToggleMode`, AX-8.13); Ctrl+Enter the main action of where the focus is (`BundleKeys.MainAction`, AX-8.10 rule 3); Shift+F1 a question to Claude about this window, Windows' own key for help about the thing in front (`docs/axKit/ai-help.md` AH-6), and Ctrl+Slash a further key of the same command (`BundleKeys.AskClaudeAlso`, AX-8.15); Ctrl+Period the context menu where the focus is, as Shift+F10 and the Applications key open it (`BundleKeys.ContextMenu`, AX-8.15); Alt+F4 exit; Alt and F10 the menu. Everything else is window-specific.
  Decided 2026-12-31 and 2027-01-01, not built: F12 goes to what waits for an answer, Shift+F12 opens the list of
  notifications (AX-8.18 rule 5), and Tab and Shift+Tab alone move
  between the parts of a window (the maintainer's later answer of 2027-01-01, in place of Ctrl+Tab, which has no use then). In
  an editor's text Tab stays a key of the text; in any other window of one part it plays the edge sound (the assistant's). F11 is the full editor (AX-8.18 rule 5); Ctrl+F1 is the list of the apps, Alt+F1 lets
  programs ask this window or stops them, and Alt+Shift+F1 ends every permission given for a session (AX-8.18 rule 6). Shift+F1 loses AI help (canon rule 5)
  and opens the window's own axHelp, once that is built (AX-8.11).
- AX-8.3 Window-specific keys are defined once per window, in one table (`<Project>Keys` in the app's window project, `AxDownKeys` and `AxChatCloudKeys`; one for every app of `Dispatch.Apps`, which `InventoryTests` and `KeyTests` hold), as constants
  with names that say what the key does. Changing a key is a change to that one line: the menu item and the key
  handler read the table, and the F1 text's list of every key is made from the window's commands (AX-7.2a). Single-letter quick keys
  (axChatCloud's `h`, `i`, `o`) are in the table too. The text editor shell's keys (`AxKit.Forms/EditorKeys`: Ctrl+N new,
  Ctrl+O open, Ctrl+Shift+S save as, F12 go to line, F11 word wrap, which loses its key in release 6, AX-8.18 rule 5;
  New window and Show in File Explorer have their menu items without a key) are
  defined once for every editor window, and each editor app's table includes them, so that one table per window
  still holds every key and the collision test sees them.
- AX-8.4 A unit test in `tests/AxKit.Tests` fails when a window-specific key equals a bundle-wide key, and lists the
  keys that two windows use for different actions, so that a collision between apps is seen before it is felt. A
  window key may take a bundle key's place in one control only by the user's decision, listed by name in the test's
  `Overrides` with its spec line: axTerminal's command field, Ctrl+Up and Ctrl+Down for the history (AT-3.9; an
  exception to the lines of every text, AX-8.19, for the maintainer to weigh: a command is the field's unit); the
  item apps' navigator and axMedia's queue, Ctrl+Shift+Up and Ctrl+Shift+Down by
  section (item-apps IA-2.3a), a list having no paragraphs;
  axFile's Alt+Enter, Properties, Windows' own key, in its lists.
- AX-8.4a **A bundle key a list may take: Ctrl+Space, the row's own toggle** (the maintainer's decision of
  2026-12-19: "ctrl+space should be the add and remove from favorites key since space selects and ctrl+space would
  favorite", and Ctrl+Space alone for it). Beside the exceptions of AX-8.4, which are one control each, one rule by
  the kind of place: the mode key (AX-8.13) toggles what the place can toggle. A text or a form toggles its mode; a
  list has no mode, so a window may give the key there a toggle of the row's own, beside Space's selection (AX-8.16):
  axFile's Add to or remove from Bookmarks in its folder list and in the list of its bookmarks (AF-3.9). A field of
  one line has no mode either, so a window may give the key a command for such a field of its own, outside a notice
  (the maintainer's hearing of 2026-12-20: "i should be able to add and remove bookmarks from the address bar"):
  axFile's address field, the bookmark of the place its text names. The keys a list or such a field may take are
  `BundleKeys.OwnInLists`, the mode key alone; a window's table may hold one (`KeyTests`), its command gives the
  place where it acts (its `When`, `KeyTests` reading the sources), and the window base gives the key to that
  command only while an `AxKitList`, or a field of one line with no notice open, has the focus and the command acts
  there (`AxKitForm.ListOwnsKey`); in every other place, a notice's path field and the forms included, the key is
  the mode key as before, and in a list or a field of a window that gave it no meaning, the edge sound as before.
  The key test (AX-8.12) names the command there.
- AX-8.5 A key is never handled anywhere but through its table, and no key is intercepted that NVDA uses (AX-7.4).
  The text a menu item shows for its key comes from the tables too (`BundleKeys.Text`: "Ctrl+Shift+S", "Shift+Escape"),
  so that a key changed in its table changes in the menus by itself; only Windows' own keys (Alt+F4, the edit
  control's Ctrl+Z, Ctrl+X, Ctrl+C, Ctrl+V, Ctrl+A) and descriptions ("Enter in the message field") are written out.
  A key of the number row ends in a full stop ("Ctrl+1.", "Alt+1."): NVDA speaks the shortcut directly before the position of
  the item in the menu ("1 of 9"), and the synthesizer runs "Ctrl+1  1 of 9" together into "Ctrl+11 of 9"; the full
  stop is a pause between the two.
- AX-8.6 Type-to-find in every list a user moves through by typing (File Explorer's way, axFile's AF-3.6): letters typed within a second of each other build one prefix and select the first item that starts
  with it from the one in hand, round the end; the same letter again goes on to the next item starting with it; Shift
  with a letter searches the same way backwards (the user's ask; the case of the letters never matters, so a capital
  only says the direction); the edge earcon when no item starts with it; nothing is said but what NVDA reads of the
  selection. Up or Home on the first item and Down or End on the last play the edge earcon too, since the key moves
  nothing, and then the list says the row it stays on, in axKit's own words, so that the sound is never the one thing
  heard at an end (the maintainer's answer of 2026-12-16 to an outside report: "Yes, in every list"; the one
  exception to AX-7.3's rule that nothing speaks on a plain arrow key). NVDA says nothing there by itself and drops a
  focus event of the row it already holds (AX-7.14), so the row goes as one notification on the list, interrupting,
  once the key is handled (`RestingRow.EdgeMet`): the row's text, without NVDA's count; nothing of it is logged or
  kept among the recent actions. A key held down at an end plays the sound at each repeat and says the row at its
  press and once more when it is let go, never once per repeat. In a list that holds nothing, each of the four plays
  the sound alone. A list whose one row says that it is empty (axFile's "No items in this folder", AF-2.2) holds a
  row: Up, Home, Down and End there are at an end, and the sound is followed by that row, said again as in any list
  (the maintainer, by ear in axFile, 2026-12-19: "Sound and row, as now"). A plain Left or Right, which go through no items (AX-8.18 rule 1), plays the sound alone and
  moves nothing, wherever the window gives it no meaning of its own in that list (the maintainer's word of
  2026-12-22). Both are built into one control, `AxKit.Forms/AxKitList`, the list of every app (`AxKit.Core/TypeAhead` the
  search, tested; the edge is `AxKit.Forms/ListEdge` over `AxKit.Core/ListEdgeKey`, tested): a window makes an `AxKitList` and has them, and gives it the names to search only when its items
  are not all names (`Names`). `ListTests` fails on a plain `ListBox` in an app; its one named exception is a
  question's answers (axChatCloud D33), where, on a question of Claude's, every character typed but Space reads the question again and none jumps to an answer. That list has the edge as every list does
  (the same `ListEdge`; the maintainer's word of 2026-12-22: "the attention alert does not have the boundary noises
  and it should"): the sound and the row at an end, the sound alone in an empty list and for Left and Right; none of
  these keys answers, and none is held. The lists under a field that keeps the
  caret (axOpen's and axClipboard's matches and the palette's, never focused) are the same control in its mode for
  that (`AxKitList.Field`, docs/axKit/framework.md FW-4.12): the field's keys move the selection,
  with the edge earcon at an end, and nothing typed reaches the list.
  A text of several lines has the same end (the maintainer, 2026-12-22: "down on the bottom of a document anywhere
  should have the same bonk as in a list at the bottom. and same for up at the top"): Down with no modifier on its
  last row and Up with none on its first, nothing selected, play the edge earcon when no command or handler of the
  window takes the key and the control moves nothing (the caret and the text as they were). The key stays the
  control's: nothing is said, and NVDA reads the row again as it does; a key held down sounds at each repeat, as in a
  list. In every text of the bundle, the editors, the conversation (once the output held back is put in, which Down
  on its last row does first), a notice's text, a form's field and the message field alike; a field of one line has none today, and in release 6 Up and Down
  play it there too (decided 2026-12-31, not built; `docs/axKit/pieces.md`, "Field of one line"). Built into
  `AxKit.Forms/AxKitTextBox` (`AxKit.Core/TextEdge` the rule, tested).
- AX-8.7 F2 renames in place in every list whose items can be renamed (the user's rule, 2026-10-24; axFile's AF-4.2): a box named "New name" over the item, holding its name with the part that changes selected (a
  file's name before its extension); Enter takes it, and a name the window refuses is said and the box stays; Escape,
  or the focus leaving the box, keeps the old name; Ctrl+Z in the box undoes the typing. Built into `AxKitList`
  (`BeginRename`, `EndRename`, `Renaming`), so that a window only says what renaming means for its items. In axFile's
  folder list, axList's and axPass's navigators, and the item apps' field titles.
- AX-8.8 A check box says its new state when the user toggles it, "checked" or "not checked", as one announcement
  (NVDA itself says nothing on Space in such a box). Built into `AxKit.Forms/AxKitCheckBox`, the one
  check box of the bundle; `CheckBoxTests` fails on a plain `CheckBox`.
- AX-8.9 Every edit control of the bundle is `AxKit.Forms/AxKitTextBox` (the user's ask, 2026-11-09): no length cap (the control's own 32 767 characters cut a long paste
  short), and in a multi-line control the bundle's page, line, paragraph and new line keys (AX-8.2, AX-8.19) after the
  window's own handler, so that a window's key on the same stroke comes first (axTerminal's Ctrl+Up is its history).
  Word wrap is the control's, on, everywhere but the editors, which take it from the theme file's display settings
  (`docs/axKit/theme.md` TH-6). **With word wrap off the view moves one character at a time** (the maintainer's ask of
  2026-11-30: the Windows control jumps by a large part of its width the first times the caret passes the right
  edge, which is jarring): when the caret passes the right or the left edge, by typing, an arrow, End, Home, a paste
  or any key, the view scrolls so that the caret stands just inside that edge, never further; the caret never moves
  for it (`EditKeys.KeepView`, `AxKit.Core/NoWrapView`). Past the left edge less than a view's width from the line's
  start (Down to a short line from a long one scrolled far), the view goes to the line's start, as Home shows it. The
  step is the control's own, which Windows works out from the font (the width of a to z and A to Z halved over 26
  for a proportional font, `NoWrapView.Unit`: 7 pixels for Segoe UI 9, whose average character is 6), and the view is
  measured again after the scroll and stepped once more while the caret is outside it; a change of the field's size
  scrolls the caret back into view the same way (a step taken as the font's average width would leave the caret out
  of sight with Segoe UI). The automation state's "room" is -1 for a caret outside the view.
  **With word wrap on, a caret the window puts at the start of a wrapped row is on that row** (the maintainer's report
  of 2026-12-22): the first position of a row that continues a paragraph is also the end of the row above, and the
  Windows control shows a caret a window or the screen reader sets there at the end of the row above, from which Down
  went along the row just heard. Every place that puts a caret with nothing selected (Page Up and Page Down, the line
  and paragraph keys, the editors' jumps, Go to line, an edit's caret, a notice's text) goes through
  `AxKitTextBox.PlaceCaret`, which shows it at its row's start, and after any other selection message (NVDA's Say all,
  the caret put back as the focus arrives) the next Up, Down, Home or End goes from that row's start; the end of the
  row above is kept only where the user's own key left the caret (End), `AxKit.Core/RowCaret`.
  **A field keeps its caret and its selection when the focus leaves and comes back**
  (otherwise, after the window sets a field's text, the message field emptied
  by a send, the next Tab into it selects everything typed since, and the next key replaces it); a value is selected
  on arrival only where a form does so on purpose (a form opened on a field, a field reached by its key, a notice's
  field with a first value). `TextBoxTests` fails on a plain `TextBox`, on a text control
  of another kind (a rich text box, a class of its own), on a second subscription of the keys, which would move the
  caret twice, and on a window that acts on the line, paragraph or new line keys or the view itself, by their names
  in `BundleKeys` or written out (`Keys.Control | Keys.Up`), outside a key table. A window that gives a Markdown
  text the heading as the parent (axDown, axRead, in a Markdown file alone) declares the keys it takes in their
  place (`AxKitTextBox.WindowTextKeys`, set again as each document is shown) and handles them as commands of its own
  that act only then (docs/axDown/SPEC.md AD-2.3b).
- AX-8.10 **Fields and forms: standard controls, used the standard way** (the user's decisions of 2026-11-14). The
  reason: a screen reader user in a field knows only that they are in a field. No visual clue tells what kind of
  form it is, and an interface used rarely must not need a remembered name or a change of mode. So a form is made of
  the controls every Windows user already knows, behaving as they do everywhere, so that what the user expects holds
  and good habits are taught. **Decided 2026-12-31, not built** (`docs/axKit/pieces.md`, "The dialog"): Enter acts on
  the control the focus is on and never sends or closes a form, Ctrl+Enter alone sends it, and Escape closes it without
  a question; it has no navigation mode; and one field alone is the small box, where Enter still does its one thing. So
  rules 4, 5, 9 for a notice, 17 for the detail pane, and 18 are today's. The rules:
  1. **A form opens with the focus in its first field, ready to type.**
  2. **Tab and Shift+Tab move between the fields and the buttons, in order.** Each is a real control with its
     `AccessibleName`, read by NVDA itself: a text box (`AxKitTextBox`), a list for a choice (`AxKitList`), a check
     box that Space toggles (`AxKitCheckBox`), buttons. The window adds no speech of its own to a move. As in
     Windows' dialogs, Tab or Shift+Tab into a text box of one line that holds a value selects all of it, a hidden
     one included: typing replaces the value, and an arrow key first keeps it and moves in it; NVDA reads the
     selection itself. A box of several lines is never selected so, and the focus that comes another way (the form's
     start, its check of a missing field, a button that filled the field, a click, Ctrl+Down) leaves the caret where
     it was (`FormControls.SelectsOnTab`, with the window base's `ProcessTabKey`). A choice shown as a list (`AddList`,
     `AddCheckList`) is a list of items: Up and Down move through it; Left and Right move nothing
     there and play the edge sound, as in every list (AX-8.18 rule 1; the coordinator's decision of 2026-12-22 on
     the maintainer's words "up and down is about going through items"). Left and Right change a value only in the
     fields of an item in the item window's detail pane (rule 4).
  3. **Ctrl+Enter does the main action, in every window and every form** (`BundleKeys.MainAction`, bundle-wide,
     AX-8.2): it sends a form from any of its controls. The table below says what it is in each app.
  4. **In the item window's fields pane, which is an item editor and not a form, Right and Left change the field in
     focus** (docs/axKit/item-apps.md IA-5.6). On a choice, Right is the next value and Left the previous, stopping
     at the ends with the edge sound, never wrapping; a choice whose value is none of its options takes the first
     on Right. On a check, Right checks and Left unchecks, a direction and not a toggle; already in that state, the
     edge sound. Every change is spoken once, as the field's name and its new value ("Priority: Low"), and is one
     Ctrl+Z step where the window has undo. Space still toggles a check and Enter still opens a choice. On any
     other kind of field Right and Left play the edge sound and change nothing. Never on axPass's protected fields,
     the user name and the password (`AxKit.Core/FieldStep`, tested).
  5. **Enter in a text box does what it does in every text box.** In a box of several lines it makes a new line and
     never sends (chosen over "Enter sends, Shift+Enter breaks a line", by which a stray Enter sends an unfinished
     report). In a one-line box of a form with several fields, and in a list, on a
     check box or in a text that is only read, Enter presses the form's default button, as Windows does; on a
     button it presses that button.
  6. **A question with one text field keeps the short way**: Enter answers at once (`AxKitForm.AskText`).
  7. **Escape cancels the form and keeps nothing**: no draft, and the window says "Cancelled". In a one-field
     question Escape cancels that question.
  8. **A plain list of answers stays where no form is needed**: the question interface (`ControlArea`'s list of
     answers) is unchanged.
  9. **Ctrl+Enter is the main action of where the focus is, and never two things in one press.** While a notice
     shows it presses the notice's default button from whichever control has the focus (`OverlayPanel.PressMain`):
     a form's Send, a long text's Save from inside its box, any other notice's main button, as Enter does there. In
     a window it does the window's one main action where the focus is, when there is one. Where there is none it
     does nothing and plays the edge sound; it never reaches the control, so it puts no line break into a text.
  10. **A form's explanation and disclaimer are the notice's own text at the top**, never a row or a field of their
     own and never shortened away. The text names the form's keys itself (`Notice.KeyLine` false: the line made
     from the buttons, "Enter: Send", would be untrue where Enter is a new line). Since the focus starts in the
     first field, the window says the title and the word "form" as the form opens, after NVDA has read the field,
     and the text on demand, F7 (AX-7.11); the report's
     form and an action's form of an axList list still say their text at opening, which is what will happen.
  11. **A required field left empty**: Send and Ctrl+Enter move the focus to that field, play the edge sound and
     say what is missing ("Type a few words first").
  12. **The value steps of rule 4 have no sound of their own**: the edge sound at the ends, speech for the change.
  13. **Withdrawn (the user's decision, 2026-11-14): a form as a list of fields.** A form as one list, a row per
     field read with its value ("Kind: Bug") and a Send row at the end, with Enter acting on the row in focus and
     opening an edit box for a text, does not open ready to type, takes too many steps to send, reads too much
     aloud, buries the disclaimer, and does not feel like a form. Rules 1, 2, 5 and 10 are what he decided
     in its place. Do not build it again; the first form is the report (docs/axKit/reports.md RP-3).
  14. **Whatever asks more than one thing for one action is one form, never one question after another** (the
     user, 2026-11-14). Every form is
     made of one piece: `AxKit.Forms/FormControls`, the controls in Tab order (a text box of one line or of several,
     a list for a choice of one, a check box; never radio buttons), each under its caption and named with an
     instruction ("Type the name of the server"), shown by `AxKitForm.ShowForm` with the form's explanation, its
     default button and Cancel. The window's check runs before the button acts: what is missing or refused is said
     with the edge sound and the focus in that control, and the form stays open. The forms: the report (F4); axTerminal,
     Add a shell (AT-1.6a); axMCP, Add server (MP-1.3); axList, Action
     keys (TK-7a.1) and Move to section (TK-3a.3). Left as they are: a question with one field (rule 6); a list to
     choose one thing from, which is one question; and a password asked twice, axPass's master password for a new
     database and an entry's new password, each in the notice's own hidden field, which is emptied as the notice
     closes.
  15. **Ctrl+Down and Ctrl+Up move to the next and the previous field of any form** (the maintainer, 2026-11-23), from any of its controls, the edge sound past the first or
     the last; in a form a box of several lines gives up its line keys, which are the same keys, and keeps its
     paragraph keys on Ctrl+Shift with the arrows (`FormControls.ProcessCmdKey`; AX-8.19: the field is a form's unit). Every form has it, since every form is `FormControls`. Release 6 keeps these two keys (the maintainer, 2027-01-01).
  16. **Every field of a form has a key, its name and its number**, by which it is focused, its text selected, or the
     form started in it (`FormControls.Key`, `Focus`, `StartIn`; the maintainer, 2026-11-23). axKit Tools, a find by a field's name and a navigation mode in a form build on
     these keys (their item in the priorities list).
  17. **The item window's form is one for every app of it** (the maintainer, 2026-11-23): Enter on a row opens the row's form, every field in its document's order, and Enter on a field
     of the detail pane opens the same form in that field (`AxKit.Forms/ItemForm.Form.cs`, the rules
     `AxKit.Core/ItemFormRules`). An app says only which rows have a form, with the item's document and what a save
     writes (`FormOf`, an `ItemFormSource`); axList and axTemplate do (TK-4.0a, TP-8.3a). The detail pane stays for
     reading, with its one-key changes (rule 4). A new item's form is the same form, empty (`OpenItemForm` with a
     fresh document, its own title and Add; axTemplate's Ctrl+N, TP-8.4).
  18. **Ctrl+Space in a form is the form's navigation mode** (the maintainer, 2026-11-23): from any field, nothing is typed; Down and Up move between the fields; the start of a field's name goes
     to it, as type-ahead in a list (`AxKit.Core/TypeAhead`, AX-8.6, over each field's first key or its caption), and
     its number goes to it where the form numbers its fields; Space still checks a check box; Enter, or Ctrl+Space
     again, goes back to typing in that field, "Edit mode" said; leaving the form ends it. In a form the mode key is the
     form's, so a box of several lines there has no navigation mode of its own. Every form's explanation (F7) ends
     with these keys, written from the key table (`FormControls.KeysLine`).
  19. **A group of checks of one kind is one list** (the maintainer's choice of 2026-11-23, over a check box each;
     both are Windows' own, a check box each for a few unlike options, one list for many of a kind): one Tab stop, Down and Up through the lines, Space
     checks or unchecks the line, Ctrl+A checks every line and Ctrl+Shift+A none, each line saying "checked" or "not
     checked"; Check all and Uncheck all buttons just before it (`AxKit.Forms/FormCheckList`,
     `FormControls.AddCheckList`, `AddButton`). The item form makes one of two or more checks in a row
     (`ItemForm.Form.cs`), named by the source's `ChecksName`; in navigation mode a typed name lands on its line,
     and Space presses a button there too.

  What Ctrl+Enter does, per app. A window gives the key its main action as a command on `BundleKeys.MainAction`;
  no window's key table holds Ctrl+Enter, and `KeyTests` fails on one that does.

  | App | What Ctrl+Enter does |
  | --- | --- |
  | Every window, while a notice shows | the notice's default button from any of its controls: a form's Send, a long text's Save, a plain notice's Close, as Enter there |
  | axChatCloud | in the message field, sends the message, as Enter; elsewhere the edge sound |
  | axTerminal | in the command field, sends the command, as Enter; elsewhere the edge sound. Send without recording (AT-3.4) has no key: Actions menu and the palette |
  | axMCP | call the tool or fetch the prompt selected (MP-3.4) |
  | axFile | in the folder list, Preview, as Shift+Enter (AF-5.3; the maintainer, 2026-11-26; Play folder in axMedia, AF-5.1, is in the Context menu without a key); outside the folder list the edge sound |
  | axTemplate | in the browser, copies the template's text, its marks filled with nothing (TP-8.4); in the launcher, puts the template in around what is selected in the program in front, which is sent the copy key first (TP-4.2) |
  | axDown | in the text, New section or list item: the next item of the list the caret is on, else a heading of the section's level after the section, before the first heading the edge sound (AD-12.8; the maintainer, 2026-12-30); Save is Ctrl+S; Enter makes the line break |
  | axJSON | Save, as Ctrl+S; Enter makes the line break |
  | axList | Done or not done, on an item (TK-4.4) |
  | axMedia | play, pause or resume, from anywhere in the window (AM-4.3, AM-D7) |
  | axPass | Copy password, as Ctrl+C, on an entry of an unlocked database (PW-7); elsewhere the edge sound |
  | axProcess | End process on a process, with the question Delete asks (PR-6.2); elsewhere the edge sound |
  | axWorkflow | Run, as Ctrl+R (AU-4.4) |
  | axHelp | Open the conversation, as Enter (HE-6) |
  | axRead, axCalc, axOpen, axClipboard | the edge sound (axRead by the maintainer's choice of 2026-11-26: reading needs no command) |
- AX-8.11 **The system-wide keys are on Ctrl+Shift** (the user's decision of 2026-11-14). A system-wide key is a
  background app's hotkey: Windows takes the combination from every program while that app runs, axKit's own windows
  among them. Each is a setting of its app, and these are what they are at first:

  | Key | What it does | Where it is set |
  | --- | --- | --- |
  | Ctrl+Shift+Space | axOpen's search field (AS-4.1) | `AxKit.Core/Hotkey.Default`; Options, Hotkeys, Search programs in axOpen |
  | Ctrl+Shift+Period, the greater-than sign's key | axOpen's add a task: axList's form Add a task alone, a title, a list and the dates, saved into the list chosen, its end going back to the program in front (AS-4.4; axList's TK-10) | `AxOpen.Core/StartSettings.DefaultAddTaskHotkey`; Options, Hotkeys, Add a task in axOpen |
  | Ctrl+Shift+Slash, the question mark's key | axOpen's run an automation, not built yet: a recorded voice says "This will soon run an automation" (AS-4.4) | `StartSettings.DefaultAutomationHotkey`; Options, Hotkeys, Run an automation in axOpen |
  | Ctrl+Shift+Semicolon | axHelp's conversation with Claude (HE-4.1) | `AxHelp.Core/HelpSettings.DefaultHotkey`; Options, Hotkey in axHelp |
  | Ctrl+Shift+Apostrophe, the quote key | a screenshot of the window in front into axHelp's conversation (HE-4.1, HE-4.3) | `HelpSettings.DefaultScreenshotHotkey`; `screenshotHotkey` in `axHelp.json` |
  | Ctrl+Shift+Comma, the less-than sign's key | axClipboard's search field over the clipboard history (CP-1.3) | `AxClipboard.Core/ClipSettings.DefaultHotkey`; Options, Hotkey in axClipboard |
  | Ctrl+Shift+Right bracket | axTemplate's search field over the templates, with the selection of the program in front taken with it (TP-1.3, TP-4.9) | `AxTemplate.Core/TemplateSettings.DefaultHotkey`; Options, Hotkeys, Search in axTemplate's launcher |
  | Ctrl+Shift+Left bracket | axTemplate's replace at once, the text by the template it names (TP-4.10) | `TemplateSettings.DefaultReplaceHotkey`; Options, Hotkeys in axTemplate's launcher |
  | Ctrl+Shift+Backslash, right of Right bracket | axTemplate's new template from the selected text or word (TP-4.11) | `TemplateSettings.DefaultNewTemplateHotkey`; Options, Hotkeys in axTemplate's launcher |

  The Windows+Alt keys, axHelp's Windows+Alt+H and Windows+Alt+S and axClipboard's Windows+Alt+V, are retired: the user
  expected other programs to take them or to act on them. A settings file that still holds one of them is taken over to the new key as it is
  read (`AxKit.Core/HotkeySettings.TakenOver`, tested; an app names its `RetiredDefaults`), and a key the user chose
  stays. No table, the bundle's or a window's, holds one of the nine keys: the key would
  never reach the window. `BundleKeys.SystemWide` lists them, and `KeyTests` fails on a table that holds one and on
  a default that left the list. axMedia's Faster and Slower
  are Ctrl+U and Ctrl+Shift+U (AM-D8). Outside axKit, Word and Outlook lose their larger and smaller font on the comma
  and period keys while axClipboard and axOpen run. A hotkey's key is one of `Hotkey.Names`: a letter, a digit,
  a function key, a navigation key, Slash, Comma, Semicolon, Apostrophe, Left bracket, Right bracket, Backslash or
  Period, Period only with Shift, since Ctrl+Period is the Context menu in every window (AX-8.15). Backslash is the
  key right of Right bracket on a US keyboard, Windows' VK_OEM_5 (`Keys.OemPipe`), not the 102-key keyboard's extra
  key beside the left Shift (VK_OEM_102, `Keys.OemBackslash`), which is no hotkey key. The keys of 2026-12-20 (the
  maintainer: "i am tempted to use [ as replace in place selection or adjacent word and ] as template search from
  selection and \ as the make template from selection or adjacent word. that will give ; and ' for other things that
  will likely be more frequently used. i am tempted to make ; axhelp and ' axhelp with screenshot"; and of Period and
  Slash, "you can place a placeholder string spoken on / that says this will soon run an automation and yes please
  use . to be the quick add task"): axTemplate's three keys side by side on the brackets and Backslash, its search
  taking the selection (TP-D11), axHelp on Semicolon and Apostrophe (HE-D5), axOpen's two keys of things to come on
  Period and Slash (AS-4.4), axClipboard on Comma (the user's decision of 2026-11-24). No window uses any of them; a test
  run registers none of them (`HotkeyForm.RegisterKey`). A settings file that holds an app's old default is taken
  over to the new one as it is read, by each app's own load before it registers a key (`HotkeySettings.RetiredDefaults`,
  `HelpSettings.RetiredScreenshotHotkeys` for the screenshot, `TemplateSettings.RetiredNewTemplateHotkey` for New
  template), so that no two background apps ask for one key after the update, whichever starts first (`KeyTests`).

  **Decided and not built** (the maintainer's answers of 2026-12-31). One process with no window holds every key that
  works from anywhere and opens the app's window; one app's key is silenced by a switch for each app in axSettings
  (`docs/axKit/plan.md`, phase 3, layer c). What follows is the maintainer's of 2027-01-01, where nothing else is said.
  - That process starts by itself after an update and after the computer started, so that the keys work. Of the windows
    axNetwork alone opens by itself, after an update and no other time, and says the new version.
  - The keys, which take the place of the table above: **Ctrl+Shift+Space** axOpen; **Ctrl+Shift+Comma** a search over the
    user's own workflows, axKit's among them; **Ctrl+Shift+Period** the search over axList's lists, which starts on the
    list used last and names it as it opens; **Ctrl+Shift+Slash** axVault's search; **Ctrl+Shift+Semicolon** axHelp;
    **Ctrl+Shift+Apostrophe** axAI's conversations, with a field to type a name in; **Ctrl+Shift+Left bracket** axInbox;
    **Ctrl+Shift+Right bracket** axClipboard. Backslash, Minus, Equals and the grave accent have no use. axList's form for
    one item, axHelp's picture, axVault's new template and axVault's replace at once have no key of their own from any
    program.
  - **axHelp's key opens a field with a list under it.** What is typed is the question, and the first row is Ask. Then
    come a picture of the window the user came from, one of the whole screen, and the workflows of each database the user
    shows there (AX-11.27). That the picture and the workflows are rows there is the maintainer's; the order, and that the rows under
    Ask narrow by what is typed, are the assistant's. A template has no row: it is made in axVault's search alone. The
    selected text goes with the question into axHelp's conversation, and is forgotten at every other row (the assistant's).
  - **Shift+F1 opens a window's own axHelp**, in every window, once that is built (canon rule 4; `docs/axKit/plan.md`, step 7).
  - No key sends something to axAI from another program.
  - The picture is for axHelp alone, taken as its row is chosen. It is handled on this computer, in memory. No picture reaches axAI, a program or a workflow,
    and axAI has no command for one (AX-11.14). In a picture of the whole screen every axKit window has its private parts
    covered as in a picture of its own, and a protected one is left out. The process that reads the text in it gets it in
    memory, never as a path on the disk; whether Windows' reader takes it so is not tried (these two the assistant's).
  - **Every search opened from another program has the same keys**: Enter does the normal thing, Shift+Enter the special
    one with the selected text, Ctrl+N makes something new from the selected text, and Ctrl+C only copies, never a
    password. Where nothing fits, the window says so.
    - axList's lists: Shift+Enter adds the text to the list as an item, and Ctrl+N opens the form of a new item with it.
    - axAI's conversations: Shift+Enter quotes it in the message field of that conversation and Ctrl+N puts it in that of a
      new one; the user sends it.
    - axVault's search: Shift+Enter puts the template around it, and Ctrl+N makes a template from it. Ctrl+C copies a
      template or a user name. Ctrl+Enter does nothing, and in axVault's own window these last two keys are the same.
    - Workflows, in axWorkflow's search and in axOpen's place of them alike: the selected text is a variable of a workflow
      that uses it, and goes along only by Shift+Enter (the maintainer, 2027-01-01). On such a workflow, with nothing
      selected, Enter runs it with an empty text and Shift+Enter asks for the text in a field, then runs it; with a text
      selected, Enter runs nothing, says why and names Shift+Enter, and Shift+Enter runs it with the text. Any other
      workflow runs on Enter whatever is selected, and on Shift+Enter says that it takes no text. Nothing new is made.
    - In axVault's search and the workflows', a locked database shows what AX-11.25 says.
    - axOpen, the bookmarks and the open windows have nothing special and nothing new. Nor has axClipboard, where Ctrl+C
      copies without a paste.
    - Each such window says what selection it brought. axClipboard takes none at all (the assistant's).
  - **One rule for every key that takes the selection, in a window of a protected app** (the maintainer, 2027-01-01): the app
    that receives it opens with a question that explains the risk and starts on No, and the text is read only after the
    yes. A password field never gives its text, whatever is answered. Selected text never goes on the command line of a
    program axKit starts, where other programs can read it: it goes from window to window. A step of a workflow is no
    such line: a text may be put into its command line or its web address, which is then shown whole with the text in it and
    asked every time, starting on a deny (the maintainer, 2027-01-01; AX-11.27).
  - **Tab in axOpen's search goes on to the next search, and Shift+Tab to the one before**: Programs, Bookmarks (axFile's
    list of bookmarks, in the order the user gave them), Lists (axList's), Conversations (axAI's), Workflows (axKit's own
    alone), Open windows, and round. **Open windows** holds axKit's windows: Enter goes to one, a protected app's shows the
    app's name alone, and windows closed lately are left out (the maintainer, 2027-01-01). What is typed goes
    along, and the text selected as the first search opened (the latter the assistant's). Each is its own app's window in its own process, and no row of one is shown in another. They show only what
    is known without a password and make nothing new: an encrypted conversation is not there, and no row stands for it, and the
    user's own workflows are not there, from a discoverable database or not. axVault and axClipboard are not in the round.
  - The key of axVault's search works over axKit's own windows too, and is the way to a template from any field: no
    Insert template command stands in the menus of another app.
- AX-8.11a **A system-wide key starts its app with the selection** (the maintainer's words of 2026-12-21: "if a user
  wants to do something they can always type over the selection when an app opens with the selection of the
  prebious app placed. this could unify the launch code into some modular chunks like launch app by name grab
  selection if it exists, when app is launched put content in field and select it, then play noise for app and
  event"; and of 2026-12-22: "all apps in and out of axkit should just act on the selection, people need to be aware
  of their actions ... let us now make all decisions under the assumption that axhelp is secure and local"). Every
  app that a key of the table above starts over another program, and whose first field takes a text that does
  nothing by itself, starts with the text selected in that program in that field, selected whole, so that typing
  replaces it, by one launch sequence (docs/axKit/framework.md FW-6.5): axOpen's search field (AS-4.5), axClipboard's
  search (CP-2.6), axHelp's conversation's message field (HE-2.10, sent only by the user's own Enter), axList's Add a
  task through axOpen's key (TK-10.2) and axTemplate's three keys (TP-4.9 to TP-4.11). What is taken is said as
  typed text is, and nothing found as each app says it for typed words. The take is UI Automation alone, with the
  refusals of security record SR-104 (no key sent, the clipboard untouched, nothing from a console, a password field
   or a sensitive window of axKit's), and only a key's press takes: a start by a program, axKit Tools among them,
  never does. The take reads only the window that was in front as the key was pressed, never a focus elsewhere, and
  in a test run only a window of the run's own: its process carries the run's mark and runs the run's program file. The text is never in a log, a title, a notification or a command line.
- AX-8.12 **The key test: whether a key reaches the window, and what it does there** (the user's decision,
  2026-11-15: a keyboard can make a function key another key, which then never reaches the window). Every window
  has **Help, Diagnostics, Test a key**, in the menu and the command palette, with no key of its own; it is not
  offered while a notice shows, as no menu command is. It is built once, in the window base
  (`AxKitForm.KeyTest.cs`), and its words are pure code (`AxKit.Core/KeyTest`, `KeyTestSession`, tested in
  `KeyTestTests`).
  - **Starting** says, as one interrupting announcement of the window (AX-7.3): "Key test. Press any key to hear its
    name and what it does here. Press Escape to end."
  - **While it runs, every key press that reaches the window is said and not carried out**: no command runs, no
    character is typed, no selection or caret moves, Alt and F10 open no menu, Alt+F4 closes nothing. Each press is
    one interrupting announcement, once per press (a held key's repeats say nothing): the key as the bundle spells
    it (`BundleKeys.Text` without the number row's full stop: "Ctrl+Comma", "F9", "Alt+Left"; "PageDown",
    "CapsLock" and the bracket, quote and backslash keys by plain names), a colon, and what it does in this window
    where the focus is, the first of these that applies:
    1. a bundle key the window base handles itself in every window (F1, Ctrl+Comma, F4, Shift+F1, F9, Ctrl+S, the
       text size keys): the name of the menu item that shows the key, "F9: Say the status", "F4: Send a report",
       "Ctrl+Plus: Text, Larger text"; and the two further keys of AX-8.15, which no menu shows, by the key each
       stands beside: "Ctrl+Slash: Ask Claude about this window, as Shift+F1", "Ctrl+Period: The Context menu, as
       Shift+F10";
    2. a command of the window's list (docs/axKit/app-kit.md AK-2) on that key whose `When` holds now, the first in
       the list's order, by its menu item's name, with its submenu in front when it is in one: "Ctrl+B: What runs in
       the background", "Ctrl+H: Next, Heading", "Ctrl+Shift+Up: Previous section" in an item window's navigator, where
       the same key in a text is the bundle's "Ctrl+Shift+Up: Previous paragraph" (the overrides of AX-8.4); then a key a menu
       item shows that is no command of the list ("Alt+F4: Exit"), and "Alt+H: opens the Help menu" for each menu of
       the bar by its letter;
    3. Windows' own keys for a window: "Alt+F4: closes this window" (where no menu item shows the key), "F10: opens
       the menu bar", "Shift+F10: opens the Context menu" (and the Applications key), "Alt+Space: opens the window's
       own menu: restore, move, size, close", "Ctrl+Enter: the main action; there is none where you are";
    4. what the window says of a key its focused control handles itself (`KeyTestOwn`; the console windows: "H:
       moves to the next heading", "Shift+H: moves to the previous heading", "Ctrl+Alt+H: reads every heading from
       the caret's line to the end", "L: says the line number", and in the field "Enter: sends what the field
       holds");
    5. what a control of the focused kind does with the key: in a text that can be typed in, "A: types the letter",
       "Space: types a space", "5: types the character", "Enter: makes a new line" (a text of several lines),
       "Backspace: deletes the character before the caret", "Delete: deletes the character after the caret",
       "Ctrl+V: pastes", "Ctrl+X: cuts the selected text", "Ctrl+Z: undoes the last change of the text"; in any
       text, "Down: moves in the text", "Shift+Right: selects text", "Ctrl+A: selects all the text", "Ctrl+C: copies
       the selected text", and in a text of several lines the bundle's line, paragraph and new line keys by their names (AX-8.19); in a list,
       "Down: moves in the list" and "A: finds the next item that starts with what you type" (AX-8.6); "Space:
       checks or unchecks the box", "Enter: presses the button"; "Tab: moves to the next control", "Shift+Tab: moves
       to the previous control"; where the kind of control is not known, "Down: moves in the list or the text";
    6. otherwise "<key>: no command of this window". The line is kept honest rather than complete: a key a window
       handles in a control's own handler and outside its command list is said this way unless rule 4 names it.
  - **A modifier alone** is named once, when it is released with no other key pressed since it went down: "Alt
    alone: opens the menu bar", "Ctrl alone: no command of this window", "Ctrl+Shift alone: no command of this
    window", "Windows key alone: opens the Start menu, Windows' own key"; in a combination only the combination is
    said. A character that arrives with no key press (a program that sends text) is said as "z: a character sent
    without a key press; it types the character" and is not typed.
  - **It ends** on Escape, at once, with nothing held (the user's decision of 2026-11-15). Escape itself is therefore never named by the test, nor carried
    out: in axOpen, where Escape is Hide, it ends the test and hides nothing. Shift+Escape, Ctrl+Escape and
    Alt+Escape are keys of their own, said like any other. It also ends when the window is no longer in front or is hidden, since its keys go elsewhere then, when a notice arrives
    (the notice's keys must answer it), and when the window closes. Every end says "Key test ended", at once, but
    the closing window's. Nothing was changed meanwhile: the focus, the caret, the selection and the text are as
    they were, and the same keys act again.
  - **What it cannot catch is the point.** A key that is not said did not reach axKit: the keyboard itself (an Fn
    layer), Windows (a system-wide hotkey, the Windows key's combinations, Alt+Tab, Ctrl+Alt+Delete, the Print
    Screen key's snipping tool), NVDA (its own commands and the NVDA key) or another program took it. The guide
    says so and names NVDA's input help, NVDA+1, which says whether NVDA saw the key. The background apps' own
    system-wide keys (AX-8.11) are taken by Windows the same way and are not said. Two things Windows does with a
    key before any window sees it happen all the same: Caps Lock, Num Lock and Scroll Lock switch their state (the
    key is still said), and a key that takes the window out of the foreground (the Windows key) ends the test.
  - **How the keys are caught**: a message filter on the window's thread while the test runs
    (`Application.AddMessageFilter`, removed as it ends), ahead of `ProcessCmdKey`, the menus and every control: it
    takes every keyboard message (key down and up, system key down and up, the character messages) addressed to the
    window or a control in it. The automation channel's `keys` and `type` arrive the same way, so the window
    scripts play it (`15-key-test` of axDown, `09-key-test` of axFile and axList, `04-key-test` of axOpen,
    `23-key-test` of axChatCloud); a modifier alone needs the real keyboard and is in the unit tests and the NVDA plans.
  - **axKit Tools** (docs/axKit/mcp.md MC-7.3): a window in its key test is read as ever, and nothing is run in
    it: `axkit_window_run` and a typed data tool that changes are refused with "The window is in its key test: the
    user is trying keys, and nothing is carried out meanwhile. Commands run once the user has ended it."
    (`KeyTest.AxKitToolsRefusal`). Test a key itself is marked act, so a run of it through axKit Tools asks the user first:
    it takes the window's keys until the user ends it.
  - **What the key test does not hold: the automation channel's `menu`.** It clicks a menu item by the start of its
    palette line and sends no key, so a command sent that way runs while the test is on; the scripts use it so (a
    notice opened through the menu ends the test). Only a run has the channel, a test's or one of axWorkflow's (its own secret,
    docs/axKit/automation.md; AX-11.17 for the Test build, `docs/axKit/test-build.json`); no user and no program through axKit Tools can reach it. The channel's `choose` is held
    (the maintainer's decision, 2026-11-25, docs/axKit/command-language.md section 8 (a) 4): `AxKitForm.Choose` asks the gate
    (`CommandGate.Window`) and refuses in the key test, "the window is in its key test: nothing is carried out until
    it ends"; a script's `do` step never sends it there anyway, since the listing gives no key that acts
    (docs/axKit/user-workflows.md WF-2.5), and a test fails on a `do` step inside a key test.
  - In every F1 text (`BundleHelp.KeyTestLine`) and in the bundle's guide ("If a key does nothing").
- AX-8.13 **Edit mode and navigation mode: Ctrl+Space, the mode key** (the user's decision of 2026-11-15; he is not sure it is the right key and will take his own confusion in use as the sign to change it, so it is
  one line, `BundleKeys.ToggleMode`). The words and the rule of the keys are `AxKit.Core/TextModes` (tested in
  `TextModesTests`); the control is `AxKitTextBox` and the key is handled by the window base (`AxKitForm.Modes.cs`).
  Decided 2026-12-31, not built: navigation mode is in axEdit and the full editor alone, and Ctrl+Space plays the edge
  sound in every other text (`docs/axKit/pieces.md`, "Text of several lines"). A letter that finds nothing of its kind
  plays the edge sound, and the low buzz goes. What follows is built.
  - **Which texts have the two modes: every editable text of several lines, that is every `AxKitTextBox` that is
    multi-line and not read-only** (`AxKitTextBox.HasModes`), wherever it is, a notice included, **but a message
    field**. That covers: the editors' text (axDown, axJSON); axTerminal's command field; and the fields of several
    lines of a notice or a form (the report's words, F4; a long text field of the item window, IA-4.2; axList's Action
    keys value, TK-7a.1; the custom arguments of the console windows' New session). A field of one line has no modes,
    nor does a text that cannot be edited; a new field of several lines anywhere has them by being made. **A message
    field has no navigation mode and always types** (`AxKitTextBox.IsMessageField`, set by the conversation window for
    its field: axChatCloud, axChatLocal and axCalc; axTerminal's command field keeps the modes): the mode key there plays
    the edge sound, as anywhere without modes.
  - **The key, in an editable text of several lines**, toggles between **edit mode**, as every text has always been
    (keys type; axDown's and axJSON's Ctrl+letter jumps move), and **navigation mode**, and says the new mode as one
    interrupting announcement: "Navigation mode", "Edit mode". Where the window has a status bar it shows the mode:
    the editors add ", navigation mode" to the file's part ("notes.md, unsaved changes, navigation mode"), axTerminal
    ", field in navigation mode" to the state, so that F9 says it too. **Every text starts in edit mode**, at
    every start of a window and in every new notice; the mode is not remembered between runs (the plainest answer:
    nothing is lost by it, and the user never finds a window that will not type).
    The mode belongs to the text: a field hidden by the control area or a notice keeps its mode until it is shown
    again.
  - **In a text that cannot be edited at all** (axChatCloud's conversation, axTerminal's terminal, axRead's text,
    axHelp's text, a notice's text), the key changes nothing and says "Read only: there is no edit mode here".
  - **Anywhere else** (a list, a button, a field of one line, a window whose focus is in no text) it plays the edge
    sound and does nothing more, but in a list whose window gives the key a toggle of the row's own there (AX-8.4a:
    axFile's favorite in its two lists, the maintainer's decision of 2026-12-19). No window gives Ctrl+Space a meaning
    of its own anywhere else: axChatCloud's and axTerminal's
    background music is on Ctrl+M (`AxChatCloudKeys.ToggleMusic`,
    `AxTerminalKeys.ToggleMusic`); a command of the window, so it is taken before the field, where Ctrl+M would be a
    line break. Decided 2027-01-01, not built: Ctrl+M is Move in every window, with no exception, and the looping sounds of
    axAI and axTerminal are on Ctrl+U. In menu mode the key is the menu's.
  - **In navigation mode**, every key down goes to the text before anything else (the text box's own shortcuts, a
    notice's keys, the window's commands):
    1. **The jump letters**: the window's own Ctrl jumps without Ctrl (`TextJump.Letters`), the next element and with
       Shift the previous one, spoken as the Ctrl key's jump is ("Install, heading level 2", "No next link"). One
       table serves both modes, so a Ctrl key changed changes its letter. In Markdown (axDown, and every other text
       of the rule, whose letters are Markdown's): h heading, 1 to 6 a heading of that level, k link, l list, i list
       item, q block quote, t table, as NVDA's browse mode and axDown's Ctrl keys (AD-D7). In axJSON: k key, j object,
       l array, i item, e error. The conversation's quick key table is not used: its kinds are the transcript's
       lines (input, output, tool lines), which a text being written has not; the editors' jump pairs over
       `MarkdownOutline` are the shared machinery for a text, and every notice's text uses their letters.
       **Each letter has one sound, before anything moves or is said**: a letter whose command has
       somewhere to go gives a high glassy tick (`Sounds.NavKey`: 6 ms, a pure 3800 Hz sine, its loudest sample 0.3
       of full scale, a rise over 10 samples, dying away as exp(-700 t), over before the screen reader speaks); a
       letter whose command finds nothing of its kind gives a low buzz instead of the tick (`Sounds.Nothing`: 150 Hz
       with its third and fifth harmonics, 110 ms, 0.3, faded over 6 ms at each end), and "No next heading" is said.
       All three sounds of this rule were chosen by the maintainer by ear on 2026-11-16 (a click of 2200 Hz with
       noise is too like axChatCloud's line tick). The
       window finds out whether there is somewhere to go before it plays either
       (`TextJump.Jump`'s `before`), so a key never gives both. Where the letter lands on a heading, the heading
       sound (AX-7.9) follows and takes the tick's place on the device. Never in edit mode, never for a key with
       Ctrl or Alt, never for the moves of rule 2.
    2. **The moves**: the arrows, Home, End, Page Up and Page Down, Ctrl with them, and the line and paragraph keys
       move (AX-8.19), and Shift with the arrows, Home and End selects, as in edit mode; Ctrl+Up and Ctrl+Down go by
       line in every text, axTerminal's command field included, whose history they are in edit mode (the history
       would replace the text). Alt+Enter and Alt+Shift+Enter, which add a line, are refused.
    3. **Copy and the commands**: Ctrl+C, Ctrl+Insert and Ctrl+A act as ever; every other key with Ctrl or Alt goes on
       to the window and the menus (the Ctrl jumps, F1, F7, F8, F9, Ctrl+M, Ctrl+Alt with a letter in a console window), and
       Escape, Tab and the function keys too.
    4. **A key that would change the text is refused with the edge sound and why, and changes nothing**: every key that types
       a character (a letter that is no jump, a digit that is no jump, Space, a sign, the number pad), Enter (it never
       sends a message or a command in navigation mode), Backspace, Delete, Ctrl+Backspace, Ctrl+Delete,
       Alt+Backspace, Ctrl+V, Ctrl+X, Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z, Shift+Insert, Shift+Delete, and Ctrl+Enter, the
       main action, which would send what the field holds. A character that still reaches the control (Tab in an
       editor, a character a program sends, one that Ctrl+Alt makes on some keyboards) and a paste, cut, clear or
       undo message are stopped by the control itself, in the same way. Each press says why after the sound,
       "Navigation mode: press Ctrl+Space to edit" (the maintainer's rule of 2026-12-21, AX-7.3c: every refusal says
       why, until 2026-12-21 the edge sound alone), through the window base's `RefuseInNavigationMode`; the repeats
       of a key held down give the sound alone, since the press said why, and Options, Say why a command is refused
       turns the words off everywhere. **A plain key with no command at
       all** has a sound of its own (`Sounds.Unassigned`: a wooden bonk, 70 ms, falling from 420
       towards 260 Hz with a wood block's overtone, 0.4):
       a key that would type a character with no Ctrl
       or Alt held, that is a letter or a digit that is no jump, Space, a sign, the number pad
       (`TextModes.Unassigned`). In navigation mode the plain keys are commands, and this one is not assigned. The
       edge sound stays for an edit refused (Enter, Backspace, Delete, the keys with Ctrl or Alt, Shift+Insert,
       Shift+Delete, the messages the control stops) and for the ends of lists and texts.
    5. **A menu command that would change the text** (the editors' Undo, Redo, Cut, Paste and axJSON's Format) does
       nothing, plays the edge sound and says "Navigation mode: press Ctrl+Space to edit", since a command chosen
       from a menu needs its reason. The sound is the one the command's key gives (Ctrl+Z, rule 4), so the refusal
       sounds the same from the menu, from the command palette and when axKit Tools run the command (MC-7.5), which
       gives what the menu item gives.
  - The key test (AX-8.12) says the mode key by what it does where the focus is ("Ctrl+Space: Edit mode or
    navigation mode: to navigation mode", "...: says this text is read only", "...: there is no text with modes where
    you are"), and in a text in navigation mode its letters and refused keys by what they do there ("H: moves to the
    next heading", "A: changes nothing in navigation mode").
  - In every F1 text (`BundleHelp.ModeLine`), the editors' own section, the console windows' field sections, and the
    guides.
- AX-8.14 **Alt and a number: the window's places and views** (the maintainer's decision of 2026-11-16, from the key
  groups, `docs/axKit/key-groups.md`: Ctrl and a number is a heading of that level, so a place is not on it). **Decided
  2027-01-01, not built: these keys go.** Tab and Shift+Tab alone go between the parts of a window, and Alt with a number or a
  symbol, with Shift too (the last the assistant's), has no use in any window and is kept free for the maintainer
  (`src/AxKit.Core/Contracts/TakenKeys.cs`). Until then: Alt+1,
  Alt+2 and Alt+3 go to the first, second and third place or view of a window: axChatCloud's message field,
  conversation and latest response; axTerminal's command field, terminal and latest output;
  axProcess's Processes, Services and Startup. The Alt key is the command's key: the menus, the F1
  texts and the guides show it, and a sentence that names the key names it (made from the table). Ctrl+1, Ctrl+2 and Ctrl+3 are not keys of these commands (AX-8.18 rule 3). Ctrl and a number stays the heading of that level in
  axDown, axRead and axList. A menu shows the key with the number row's full stop, "Alt+1." (AX-8.5). The key
  reaches the window as Alt with an arrow does: the window base takes the key press before Windows makes a menu
  character of it, so no menu opens and nothing beeps, in a text field as in a list (checked on the test desktop in
  axTerminal's field and terminal and axProcess; with the real keyboard and NVDA it is owed a hearing).
- AX-8.15 **Ctrl and a punctuation key: inside the window**, the partner of the same key with Ctrl and
  Shift, which is system-wide (AX-8.11). Two keys, both the bundle's (`BundleKeys`), in every window:
  - **Ctrl+Slash** runs Ask about this window, as Shift+F1 does, which stays the key the menu shows; Ctrl+Shift+Slash
    was axHelp's conversation from anywhere until 2026-12-20, axOpen's run an automation since (AX-8.11).
  - **Ctrl+Period** opens the context menu where the focus is: exactly what Shift+F10 does there, which stays, as
    does the Applications key. One place, the window base (`AxKitForm.ProcessCmdKey`): it runs the window's command
    on Shift+F10 whose `When` holds (a list's Context menu in the item windows, axFile, axMedia and
    axProcess), never while a notice shows; where no command takes that, it posts Windows' own request for a context
    menu (`WM_CONTEXTMENU`) to the focused control, as Windows does for Shift+F10: a text whose stand-in opens the
    bar's Context menu opens it (AX-9.11), a plain edit control shows Windows' own menu, and a control with neither
    does nothing. No window gets a menu it did not have. The bar's menu opens once Ctrl and the period key are up,
    as it waits for Shift and F10. Not in menu mode, where the keys are the menu's. Ctrl+Shift+Period is
    axOpen's add a task (AX-8.11), and Ctrl+Period can be no hotkey.
  - Neither is in a window's table or is a system-wide key (`KeyTests`); both are in every F1 text, in the key test
    (AX-8.12) and in the window's list of its commands as further keys of the commands they run.
- AX-8.16 **Selecting things in a list: Space, and one piece of code for every window** (the maintainer's decision
  of 2026-11-22; axFile's selection, AF-3.7, is the model).
  - **What a selection is.** A list stays a single-selection list box, where the arrow keys choose the current
    row and NVDA reads it; the selection the commands act on is a set of marks on top of it. A selected row's item
    reads "<its words>, selected", so that an arrow key onto it says so and nothing is said on the others.
    Decided 2026-12-31, not built: a row says its name, then its state, then its details (`docs/axKit/pieces.md`,
    "Row").
  - **The keys**, the same in every window that has a selection, defined once in `AxKit.Forms/SelectionKeys`:
    **Space** selects the current row, or deselects it again, "Selected" or "Deselected", with ", n selected" when
    more than that one is ("Selected, 3 selected"). **Shift+Down**, **Shift+Up**, **Shift+Home** and **Shift+End**
    move the current row and select every row from where the range began to there, as in every Windows list;
    moving back with Shift shrinks the range, the rows selected before it stay, and nothing more is said than each
    row reached, which reads ", selected" by itself; at an end of the list, where the key cannot move, the edge
    sound, as for the arrow alone (AX-8.6). **Shift+Space** selects every row from the nearest selected
    one to the current one, "Selected, n selected"; with no other row selected it is Space. **Ctrl+A** selects
    every row the list shows, "n selected"; **Ctrl+Shift+A** deselects them all, "None selected", and so does
    **Escape** in the list while any row is selected, before Escape does anything else there. A row that cannot be
    selected (a heading) is passed over by the keys that select many, and Space on it is refused with why in the
    window's words: the refused sound and then the words (AX-7.3c), or the item window's own "Nothing to select
    here" where the window has no words for that row. A Shift key pressed on such a row whose range reaches no row that can be selected (a list
    among lists in axList, a heading before a list) is refused in the same way, with the words Space says there, and
    nothing moves: the focus stays on the row, which is not read again (the maintainer's answer of 2026-12-21:
    "refused sound and focus stays on the current item without being spoken again", with a message saying why). A
    Shift key that moves onto or over such rows from a range that holds a row that can be selected, and selects
    nothing, moves as always, and once the move is made says the same words once, without interrupting and with no
    sound of its own (the maintainer's item of 2026-12-19: Shift+Down on a row that cannot be selected said nothing).
    At an end of the list the edge sound comes first, as above, on any row.
  - **The sounds** (chosen by the maintainer's ear on 2026-12-19; the same in every list where rows are selected,
    each a kind of event with its one sound): **two small clicks going up** as rows are selected (`row-selected`) and
    **the same two going down** as rows are deselected (`row-deselected`), before the words, once for the whole act,
    never once a row: Space, Shift+Space, Ctrl+A, Ctrl+Shift+A and Escape, and each of the four Shift keys that
    select as they move (a Shift key whose range crosses where it began, selecting and deselecting at once, is heard
    as selecting); none where no row's mark changed (Ctrl+A with every row selected already, a Shift key at an end
    of the list, which plays the edge sound). **One small click** as the user's own key (an arrow, a page key, Home,
    End, a typed name, a section jump) comes onto a row that is selected (`landed-on-selected`), before NVDA reads
    the row, its word ", selected" staying in the row; never for a fill, never for the row a key leaves the
    selection on (Space's own clicks are heard there), never for the move of a Shift key, whose range has its one
    sound. On a row that is selected and a favorite of axFile's, the click and then the favorite's bell (AF-3.9).
    axFile's folder list plays the click too where a place chosen in the same folder (a favorite, a recent
    operation) lands on a selected row, as its bell plays there. The judgement of a move is the item window's
    (`ItemForm.CameOntoRow`), the act's sound `ListSelection`'s. No switch; a file `selected.wav`,
    `deselected.wav` or `on-selected.wav` in the sounds folder replaces one (AX-7.12). These are first drafts of the
    coordinator's for his ear: the word beside the sound, one sound for a range, the click before the bell, the
    clicks up alone on Space, the click on a place chosen.
  - **What the commands act on.** A command that can act on several things acts on the selected rows when there
    are any, and on the current row alone otherwise; a command that is about one thing (Enter, F2, the ways to
    open) stays on the current row. Each window's specification names which of its commands are which. **Context**
    (AX-9.11) acts on what the keys act on (the maintainer's word of 2026-12-19): while rows are selected its first
    line says how many ("3 selected entries", a line that runs nothing, made as its line for nothing to act on), and
    a command for one row alone is there and unavailable, never hidden; it has no submenu of the selection. "When
    there are any" is one selected row too, wherever the current row is: in a navigator this is decided in one
    place, the item window's `RowsInHand`, and a window has no other way to the selected rows, so that Delete with
    one row selected and the arrow keys moved on never acts on the row under the arrow keys (`RowsInHandTests`).
  - **How long it lasts.** The selection lives in one level (a folder, a list): showing another drops it; the same
    level read again keeps the rows still there. The marks are on rows the list shows, so that the count said and
    the rows acted on are one set.
  - **The code.** `AxKit.Core/Marks` is the marks and the words (each key one method over the shown rows, each a
    `MarkRow` of a key, a name and whether it can be selected; pure, tested in `MarksTests`).
    `AxKit.Forms/ListSelection` is one list's selection in a window: it rewrites the items whose mark flipped in
    place, so that the list is not made again under NVDA, says what the key says, and makes the four commands
    that select as they move. A window gives it its rows and its words for an item, makes its commands on
    `SelectionKeys`, and asks it what is selected. No window keeps marks, their keys or their words of its own.
  - **The windows on it**: axFile's folder list (AF-3.7), which also records each change as a line of its Actions
    list; and the item window's navigator (`ItemForm`: `HasSelection`, `CanSelectRow`, `NothingToSelect`,
    `RowsInHand`), switched on by axList, whose items it selects (docs/axList/SPEC.md TK-4.7; its status bar says
    how many are selected, and the target of a command run through axKit Tools that is asked about names the selection too). An item
    app says it has a selection only once its commands act on one, so that nothing is ever selected that a
    command then passes by, and it says which rows: axPass selects entries
    outside the Recycle Bin, which Delete moves there with one undo (docs/axPass/SPEC.md PW-6.4a), axMCP selects
    Your servers, which Delete removes with one undo (docs/axMCP/SPEC.md MP-1.5a), and axWorkflow selects the
    workflows of a folder, which F5 runs (docs/axWorkflow/SPEC.md AU-4.4a); on any other row Space is refused
    with the window's words for it (a server of Claude Code's, a folder of workflows, a group of twins), or with
    "Nothing to select here" where there are none. The other navigators on the type select the same way: axMedia's files, axProcess's
    processes and startup programs. Every
    other list with a use for a selection follows, one app at a time (the priorities list). axMedia's queue is
    on it (docs/axMedia/SPEC.md AM-3.5): Space selects files, Delete takes the selected ones
    out, and pause is on Ctrl+Enter there (AM-D7).
  - **Space does not mark a task done** in axList: that is Ctrl+Enter, the bundle's main action key, there
    (TK-4.4).
- AX-8.17 **Filter and sort in every navigator's list** (the maintainer, 2026-11-22; axFile's AF-3.8 is the model;
  docs/axKit/framework.md FW-4.10a).
  In every window on the navigator (axList, axPass, axMCP, axWorkflow, axMedia, axProcess, axFile) the
  Options menu begins with **Filter…** and **Sort by ▸**. The item window puts them there itself, so that no
  app adds them and none can be without them. Neither has a key (his choice of the same day: Ctrl+Shift+F is Find
  everywhere in axList); both are in the command palette.
  - **Filter…** opens the notice "Filter" with the field "Name contains". The level then shows only the rows
    whose name contains the text, in any case (a text with `*` or `?` is a pattern over the whole name instead,
    `*.mp3` or `chapter ?`, so that Select all after it chooses the entries by a pattern for one operation on them
    all; `ListArrange.Passes`), and the list's name says so after the level's own: "Home, 4
    items, filter tap, 1 shown". What is said is the
    list's new name and the row landed on. A heading stays while a row under it, up to the next heading,
    passes; a heading's own name is not looked at. A level whose rows all fail the filter shows the one line
    "No names contain <text>". An empty text clears the filter, "Filter cleared", and so does **Ctrl+Delete** in
    the list (`ItemKeys.ClearFilter`, AX-8.18). The filter lives in one
    level: going into a list, up a level or to another folder drops it; the same level read again keeps it.
    The selection is on shown rows only, so a row the filter hides loses its mark.
  - **Sort by ▸** holds the orders of the list, one checked; choosing one says "Sorted by <order>" and keeps
    the row you are on. By default they are **The list's own order**, as the app gives its rows, and **Name**:
    Windows' natural order (2 before 10), lists before the other rows as folders come before files, a heading
    left in its place and the rows under it ordered among themselves. An app with orders of its own names them
    and keeps the chosen one in its settings: axFile Name, Date and Size (AF-3.8), axProcess Memory, Processor
    and Name, the order of its processes (PR-3.2). The default choice is kept for the window, not saved. A list
    whose order is what it does keeps the sort true to it: in axMedia Name reorders the queue itself, so that the files play in the order shown, and The order added puts it back (AM-3.6). One order alone would leave Sort by out.
  - In code: the rules are `AxKit.Core/ListArrange` (tested), the window's side
    `AxKit.Forms/ItemForm.Arrange.cs`; an app gives its level's rows (`ReadLevel`) and the item window decides
    which are shown and in which order, so a row's place in the list is never its place in the app's own data.
- AX-8.18 **The rules of the keys, on one page** (the maintainer, 2026-11-23). What a combination means comes from its modifier, whatever the key, so that a key never learnt
  can be guessed. Every key of a table falls under one rule; the key map (`key-map.md`, `key-families.json`) is
  the same rules by family, and a key that fits none is a fault of the table. The maintainer's principle, 2026-11-26:
  the fewest rules with the fewest exceptions, none being ideal, and keys that match the muscle memory of Windows'
  main interactions. So an exception stands only for a key
  Windows itself taught (copy, rename, refresh, the next pane), each with its reason in `key-families.json`.
  1. No modifier: move and read where you are. Shift with the same key: the other direction, or select as you move.
     In a list, Up and Down go through the items; Left and Right never do (the maintainer's word of 2026-12-22, "left
     and right ... are being used to mean to move into and out of a nested structure, while up and down is about
     going through items"): they go out of and into a level where the list has levels (the item window's navigator,
     IA-3), change the value where the list holds an item's fields (AX-8.10 rule 4), and otherwise move nothing and
     play the edge sound (AX-8.6). Windows' list box takes them as Up and Down; every list of axKit gives that up
     (`AxKit.Core/ListEdgeKey`, `AxKit.Forms/ListEdge`, `ListTests`). Only the plain keys: with Shift, Ctrl or Alt
     they keep their meanings, and a text inside a list (a rename box) keeps them for its caret.
  2. Ctrl with a letter: act on what you are on. Ctrl+Shift with the same letter: its reverse or wider form. In a
     text, Ctrl with NVDA's browse-mode letter jumps while you type (h a heading, k a link, l a list, i a list item,
     q a block quote, t a table in the editors; axJSON's k, j, l, i and e), since the letter alone types there and
     moves only in navigation mode (the maintainer's decision of 2026-11-26). Decided 2026-12-31, not built: Ctrl with
     a jump letter jumps in axEdit and the full editor alone; in a text that is only read the plain letter jumps, the
     same letters in every one (`docs/axKit/pieces.md`, "Read-only text").
  3. Ctrl with a number: the window's own numbered action (a heading level in the editors, an action key in
     axList). Ctrl+Shift with the same number: its reverse. So a list of axList has nine actions of its own, and not
     eighteen (the maintainer, 2027-01-01; not built). Nothing on numbers works outside the window. A place is
     Alt with a number, never Ctrl (rule 4): axList's All tasks is Alt+0. Decided 2027-01-01, not built: Alt with a number
     or a symbol has no use and is kept free (AX-8.14), and All tasks has no key.
  4. Alt with a letter: a menu; while a notice shows, the notice's button with that letter, never a plain letter
     (AX-6.4). Alt with a number: a place of the window (AX-8.14). Alt with an arrow: acts on what
     you are on, moving it (an item of every list, a line of a text in axDown) or its choices
     (axTerminal's recent commands on Alt+Down in its command field); with Shift, on its parent (the unit and its
     parent, below). Alt+Up and Alt+Down are the moves of every list (the maintainer, 2026-11-30), so axMedia's
     Faster and Slower are Ctrl+U and
     Ctrl+Shift+U, axJSON's Choose a value Ctrl+P, Next value and Previous value Ctrl+D and Ctrl+Shift+D, Add a member
     Ctrl+M (rule 2), so that axJSON's own moves (docs/axJSON/SPEC.md AJ-6) have the four arrows. Decided 2027-01-01, not
     built: **Ctrl+M means Move in every window**, and Ctrl+U turns the looping sounds of axAI and axTerminal on and off.
  5. A function key alone: say or show. Shift with it: the reverse or another form. Five of them mean the same in
     every window, in the maintainer's order of 2026-11-26, with F1 before them: **F1** shows the command palette
     with the keys, palette and help in one (AX-10; Ctrl+Comma the same); **F7** reads in full what you are on, a bundle key (`BundleKeys.ReadInFull`: in a
     notice or a form its text, AX-7.11; in a window its own reading, which it registers as a command on the key,
     the edge sound where it has none); **F8** reads with details, a key of each window
     (Information in axFile, axOpen and axMedia, the favorite's folder, axCalc's other bases, axChatCloud's background
     work, axTerminal's current folder, axWorkflow's last report); **F9** says the status, a bundle key (AX-7.10);
     **F11** shows the text another way (the editors' word wrap; decided 2026-12-31, not built: F11 opens a field of
     several lines as the full editor and means nothing else, it plays the edge sound in axEdit and axRead, and Word
     wrap is a menu command with no key, `docs/axKit/pieces.md`, "Text of several lines" 8);
     **F12** goes to: the go-to field (Go to line in the editors, Go to folder in axFile, Go to time in axMedia).
     The keys Windows taught stay as listed exceptions: F2 rename, F3 find
     next, F4 the report, F5 refresh and reload, F6 the next pane. Decided by the maintainer on 2027-01-01, not
     built: **F12 goes to what waits for an answer, and Shift+F12 opens the list of notifications** (`docs/axKit/pieces.md`,
     "The queue"), in every window, and over a full-screen program in axTerminal too, which no longer gets the two and gets
     F6 again; Tab and Shift+Tab alone then move between the panes (AX-8.2), and F6 says when
     the file was last saved and Shift+F6 when it was opened, in axEdit and axRead, and elsewhere both play the edge
     sound. Go to a line is then
     Ctrl+G and Say the line number Ctrl+Shift+G, in every text, and axFile's Go to keeps Alt+D and Ctrl+O.
  6. Ctrl with a function key: open a standalone app; Ctrl+Shift with a function key: open an access layer, so that
     the key says which kind of app it opens. Each group of apps (AX-9.2) takes one block of four function keys, as
     the keyboard groups them, F1 to F4, F5 to F8, F9 to F12, the groups in the bundle's order and the apps within a
     group too (the maintainer, 2026-11-23); which app has which key is written only on the generated `apps.md` and in
     the F1 texts, both made from the code. A key kept free (`AppLaunchKeys.KeptFree`) is no app's: its place in the
     block is skipped as if its app were there, so that the apps after it keep their keys. Ctrl+Shift+F2 is kept so,
     the key of an access layer that left the bundle in 6.1 and is to come back (the maintainer's word of 2026-12-17,
     `docs/axKit/plan.md`, "Still to come"); a user's own table may still give it to an app. The same in every axKit window, shown in Apps and Access layers, handled
     by the base before the window's own keys (`AxKit.Core/AppLaunchKeys`, `BundleKeys.LaunchKey`). Only axKit's
     windows take them, nothing for all of Windows. Those are the defaults; **the user's own table** (the
     maintainer's decision of 2026-11-25) is `app-keys.json` in the settings folder (`AppPaths.AppKeysFile`,
     `%APPDATA%\AxKit`, beside the theme file, since it is a setting and deleting it gives back the defaults,
     AX-5.11), a JSON object of an app's name and its key in the words the menus show, `"axFile": "Ctrl+F11"`, or
     `"none"`, which takes the app's key away; an app the file leaves out keeps its default, and an `about` member
     holds the file's one sentence of explanation, since JSON has no comments. Options, Edit app keys file (AX-9.1)
     writes the file with every app's key as it holds when there is none, and opens it in axJSON. The file is read
     once as a process starts, before any window exists (`BundleKeys.LoadAppKeys`; each window is its own process,
     B-2), so a change holds in every window opened after it, and in a background app from its next start. The
     shape of this rule, as built: a standalone app takes Ctrl with a function key, an access layer Ctrl+Shift with one,
     so that the key still says which kind of app it opens. An entry is skipped, its app keeping its default, and a
     line of `axKit.log` says why, never a notice and never a crash, when it names no app, names an app a second
     time, is no key that can be read, is not the shape of the rule, is a bundle key, or is the key another app ends
     up with (AX-8.4: two apps may swap their keys in one file; an entry that takes the key of an app the file leaves
     out is refused); a file that is no JSON object gives every default. Everything that shows the keys follows the
     table that holds: Apps and Access layers, the F1 texts (the default blocks, then the keys the file changed) and
     what F1 lists from the window's commands; `apps.md` and the guides give the defaults. No window's table holds a
     Ctrl or Ctrl+Shift function key (`KeyTests`), so a key the user gives an app ends no window's command.
     Decided 2026-12-31, not built: Ctrl+F1 in every window opens the Apps submenu of the axKit menu, and an app's
     letter there opens it (the canon, "The apps"); all of this rule 6 goes then, the user's own table of app keys and
     the key kept free with it, and
     every other Ctrl and Ctrl+Shift function key is free. Alt+F1 lets programs ask this window or
     stops them, and Alt+Shift+F1 ends every permission given for a session, in every window at once (AX-11.18). Alt+F2 to Alt+F12 stay empty but
     for Alt+F4. The keys themselves can be changed by the user, in one file (`docs/axKit/pieces.md`, "The keys can be
     changed by the user").
  7. Ctrl+Shift with Space or a punctuation key: the few keys that work anywhere in Windows, one per background app
     (AX-8.11). Not Ctrl+Alt, which NVDA's table keys, Windows Magnifier and the AltGr letters of many keyboards take.

  Beside the seven, the keys that end, take away and switch (the maintainer's decisions of 2026-11-26): **Escape**
  only goes back or closes; **Delete** removes what you are on; **Ctrl+Delete** clears what you typed, the same key
  everywhere (`ItemKeys.ClearFilter`: the navigator's filter, FW-4.10a, and axCalc's field; in those
  places Windows' Ctrl+Delete, the next word deleted, gives way); **Ctrl+Space** turns between the two modes
  (AX-8.13), or in a list toggles the row's own switch where the window gives it one (AX-8.4a), and **Ctrl+Enter** does the most frequent action where you are (AX-8.10 rule 3).

  Every window's F1 text begins with these rules, one short line each, for the ear (`BundleHelp.RulesSection`, the
  maintainer's ask of 2026-11-26), so that people learn the principles and can guess the keys; the text is
  written once there and every window's F1 text starts with it.

  The keys of the tables under the rules, besides the function keys above: Bookmark this
  line Ctrl+K (axCalc, axChatCloud, axTerminal); Interrupt Ctrl+I (axChatCloud, axTerminal; axChatCloud's raw Ctrl+C
  is in the palette without a key); axChatCloud's Next permission mode
  Ctrl+P and Send queued messages now Ctrl+Shift+Enter; axList's Hide done tasks Ctrl+H; axFile's Add to
  axMedia's queue Ctrl+Q and New text file Ctrl+T, with no Alt+Up (Backspace goes up), and Alt+D beside F12 for Go
  to folder (the maintainer's decision of 2026-12-19: "the standard alt+d to jump into the address bar and speak the
  full path", the key every file manager and browser of Windows has for its address field; no menu of axFile's bar
  has D for its letter); axFile's Add to or remove from Favorites is Ctrl+Space in its two lists (AX-8.4a); axJSON's Format Ctrl+R; axWorkflow's Run Ctrl+R (F5 is Refresh there, as
  in the other navigators); axTerminal's Recent commands Alt+Down; axMedia's
  Faster and Slower Ctrl+U and Ctrl+Shift+U (Ctrl+Up and Ctrl+Down go between sections there). What stays
  an exception, each with its reason, is `key-families.json`.

  The consolidations of the same day (the maintainer's decision, 2026-11-26): **Ctrl+N** makes a new one of what the
  window holds, a document in the editors, a session in axChatCloud and
  axTerminal, a window in axFile, axMedia and axRead (in the editors Session,
  New window has no key, and axKit, Apps opens a new window of any app); **Ctrl+Shift+Delete** clears
  a history, axCalc's and axClipboard's, and axTerminal's transcript; **Ctrl+W** opens File
  Explorer in no window (Show current folder in, File Explorer has no key, and axFile's Context menu keeps
  Show in File Explorer), so Ctrl+W and Ctrl+Shift+W are free in every window; **Enter**
  opens or confirms and **Ctrl+Enter** does the most frequent action, each window that differs a question for the
  maintainer; one **Options** menu holds the window's settings and, at its end, those of all of axKit (AX-9.1).

  **The unit and its parent** (the maintainer's rules of 2026-11-30, for every window): Ctrl with an arrow moves by the unit, Ctrl+Shift with it by the unit's parent; Ctrl with Page Up or Page
  Down goes to the start or the end of the parent; Alt with an arrow acts on the unit (its choices, or moving it),
  Alt+Shift with an arrow on its parent; Alt with Page Up or Page Down moves the thing to the top or the bottom of its
  parent, Alt+Shift with them the parent first or last among its own. In a text field the unit is the logical line
  and the parent the paragraph (AX-8.19); in a list of the item window the unit is the item, as Up and Down, and the
  parent the section, the rows under a heading of the list up to the next heading (`ItemKeys.PreviousSection`,
  Ctrl+Shift+Up and Ctrl+Shift+Down). In
  axDown and axRead the parent of a Markdown file's lines is the heading section, and the paragraph has its
  letter, Ctrl+P (docs/axDown/SPEC.md AD-2.3b; axDown's moves by these units AD-12.7); axJSON's own moves
  are its AJ-6; axTerminal's Ctrl+Up and Ctrl+Down in its command field stay its history (AX-8.4), an exception
  the maintainer weighs.

  **The moves of every list** (the maintainer's decision, 2026-11-30: an operation of the core component, never one
  app's): in every list of the
  item window, its navigator and a second pane that is a list (`AxKit.Forms/ItemForm.Order.cs`, the rules
  `AxKit.Core/ListMove`, the keys `ItemKeys.Moves`):
  - **Alt+Up** and **Alt+Down** move the item you are on one place, **Alt+Page Up** and **Alt+Page Down** to the top
    or the bottom of its section; an item moves among the items of its own section and never past a heading.
    **Alt+Shift+Up** and **Alt+Shift+Down** move its section, the heading with its rows, past the section before or
    after it, **Alt+Shift+Page Up** and **Alt+Shift+Page Down** first or last; the rows before the first heading
    belong to no section and stay first. **Ctrl+Page Up** and **Ctrl+Page Down** go to the first and the last item of
    the section (of the list where it has no headings), the parent's edges.
  - One capability of the item window says where anything moves: an app whose order is the user's own says so
    (`OrderRefused` gives none) and writes the new order (`WriteOrder`): axList's items in a list of the user's
    (TK-4.9, each move one step of Ctrl+Z), axFile's Favorites (AF-9.1), axMedia's queue in the order added (AM-3.7).
    Everywhere else the key says why, with the refused sound, and nothing moves: "This list is sorted by name; its
    order cannot be changed" (the order chosen in Sort by, or the app's own), "This list keeps the order it is given;
    its order cannot be changed", or the app's words (axList at its top level: "Items are moved in a list of yours:
    open one first"). On a heading an item's move says "A heading: with Shift added the keys move its section"; in a
    list without headings a section's move says "This list has no sections".
  - The selection stays on the moved item, and one announcement says what moved and its new place: "Moved up: Fix
    the tap, 3 of 12", "Moved to the top: Bread, 1 of 4 in Groceries", "Section moved down: Home, 2 of 3"; where nothing
    is passed, the edge sound alone. A row the list does not show (a filter, axList's hidden done tasks) keeps its
    place among the others (`ListMove.Among`); a section's move carries the hidden rows of its section with it, and
    goes in front of the next heading, never between a section and its hidden rows.
  - A row that takes no part in the order (`CanMove`: axList's file that does not read as an item, TK-4.6) ends the
    rows that move: nothing moves past it or onto it, and on it the move says why, in the app's words or "This row
    cannot be moved". Ctrl+Page Up and Ctrl+Page Down go to the first and the last row of the section that can move,
    in any order the list is shown in (sorted by name such a row may stand between the items), and from such a row
    the key whose edge lies the other way sounds the edge (`ListMove.SectionEdge`);
    from a line of the list after its rows (axFile's "Not shown: 1 hidden"), Ctrl+Page Up goes as from the last row,
    and Ctrl+Page Down sounds the edge. A move whose whole order comes out as it was writes nothing, no
    step for Ctrl+Z, and sounds the edge (`OrderUnchanged`).
  - The keys are in every item window's table (`ItemKeys.Moves`, `ListMoveKeysTests`: no app leaves them out), taken
    from the bundle's paragraph keys on purpose for Ctrl+Page (`KeyTests`' overrides, as the section keys are).
  - **Decided and not built** (the maintainer's answer of 2026-12-31): a row may be moved in every list whose order is
    the user's (axList's items, bookmarks, a workflow's steps, a playlist); never in a list of fixed order (folders,
    search results). The keys stay today's, by their later answer of the same day ("Keep today's keys"): Alt+Up and
    Alt+Down the item within its section, Alt+Shift+Up and Alt+Shift+Down the whole section, Ctrl+M an item to a
    section the user chooses, and Ctrl+Shift+M to another list.

- AX-8.19 **The text field's units and their keys** (the maintainer's asks of 2026-11-30; one shared
  piece, `AxKit.Forms/EditKeys` in `AxKitTextBox`, AX-8.9, with the definitions in `AxKit.Core/TextUnits`):
  - **A logical line** is everything between two line breaks, however many rows word wrap shows it on; a last line
    without a line break is a line. **A paragraph** is a run of lines with text up to a blank line, a blank line being
    empty or holding only spaces; in a field with no blank line between two lines with text, each line is a paragraph
    of its own (blank lines before the first text and after the last do not count, so a field ended with Enter keeps
    its lines as paragraphs). A blank line belongs to no paragraph. "Spaces" are every character .NET counts as white
    space (`char.IsWhiteSpace`): the space, the tab, the no-break space and the other Unicode spaces. A line break is the edit control's own, a carriage return and a line feed; `TextUnits` counts a lone
    line feed as one too, where the control shows it on the same row (a lone carriage return is no break for
    either; the bundle's texts reach a field with both characters).
  - **Ctrl+Down** goes to the start of the next logical line, on the last line to the end of the text; **Ctrl+Up** to
    the start of the line the caret is in when it is past it, else to the start of the line before. With word wrap
    on they go by the whole line where Up and Down go by the row shown. NVDA reads the line itself, as for its own
    paragraph keys; nothing more is said.
  - **Ctrl+Shift+Down** goes to the start of the next paragraph, on the last to the end of the text; **Ctrl+Shift+Up**
    to the start of the paragraph the caret is in when it is past it, else of the one before (from a blank line, the
    one above it). These keys do not grow the selection by paragraph (the maintainer accepted it); Shift with the
    arrows selects by row.
  - **Ctrl+Page Up** goes to the start of the paragraph the caret is in, **Ctrl+Page Down** to its end, the end of its
    last line; from a blank line, the start of the paragraph above it and the end of the one below it.
  - For the four Ctrl+Shift and Ctrl+Page keys the line reached is said, one announcement ("Blank" for a blank line),
    since they are no move keys of NVDA's. Where nothing moves (the start or the end already, no paragraph that way),
    the edge sound alone.
  - **Alt+Enter** puts a new line after the paragraph the caret is in and the caret on it: the caret goes to the end of
    the paragraph's last line and a line break goes in there, so the new line belongs to the paragraph. Nothing is
    added where an empty line is ready to type on: on a blank line the caret goes to its end; after the paragraph, a
    blank line that is the field's last line, or is followed by another blank line, takes the caret (a line added
    there would only leave one more blank line). **Alt+Shift+Enter** does the same at the end of the field: a line
    break after the last line, or, when the last line is blank already, the caret to its end and nothing added. One
    announcement: "New line 8", or "Empty line 8" where nothing was added, with "at the end" after either for
    Alt+Shift+Enter. One Ctrl+Z takes the line out (the control's own undo; the editors' history as one step). A field
    of one line says "A field of one line: no new line here", a text that cannot be edited "Read only: no new line
    here", each with the refused sound, and nothing changes; navigation mode refuses both keys (AX-8.13).
  - In a form (AX-8.10) Ctrl+Up and Ctrl+Down go to the previous and the next field, the form's unit; a box of several
    lines there keeps its paragraph, Page and new line keys. In axTerminal's command field Ctrl+Up and Ctrl+Down are
    the history (AX-8.4), and navigation mode gives them the lines there too. In axDown's and axRead's
    text of a Markdown file, the parent is the heading section: Ctrl+Shift+Up and Down go by heading and Ctrl+Page Up and Down
    to the section's first and last line, and Ctrl+P and Ctrl+Shift+P by paragraph (docs/axDown/SPEC.md
    AD-2.3b); in any other file there (a .txt, a log) the four keep the paragraph, and so do their notices.
  - The F1 texts name the keys from the table (`EditKeys.KeysLine`); the key test names them by the bundle's names
    (AX-8.12).
- AX-8.20 **Deleting, one rule for every app** (the maintainer's answer of 2026-12-31: "Yes, one rule for all"; decided,
  not built). Until it is built each app deletes as its own specification says.
  - **Ctrl+Delete deletes as Delete does, in every list whose rows can be deleted** (the maintainer, 2027-01-01), and in
    a field with a list under it too, where Delete deletes a letter. Clear filter has no key.
  - Delete never asks where the thing can be brought back, and Ctrl+Z brings it back.
  - **Ask for the master password before deleting for good** is a mark the user can set on one thing: a database or an
    entry of axVault, a list, a workflow, a conversation kept in axAI (the maintainer, 2027-01-01). It is off at first,
    and always on for axVault's database of old master passwords. A database of axWorkflow can carry it too, and deleting a
    thing asks also where anything inside it is marked (both the assistant's). It asks also while the thing is unlocked, and never for
    a move to the archive. axFile asks too where such a file is deleted there; another program cannot be stopped.
  - **Ctrl+Z has no limit of steps, in any app** (the maintainer, 2027-01-01): it goes back to the opening of the window. In
    axVault the steps are forgotten as it locks.
  - A file goes to the Recycle Bin. An item of a list or a vault goes to the archive of that list or vault.
  - A question comes first only where nothing can bring the thing back, and it starts on No: ending a program, clearing
    a history, and a file on a drive with no Recycle Bin or one the bin may not take.
  - In axClipboard a deleted clip comes back with Ctrl+Z until the window hides, from memory alone.
  - A program's request to delete for good, or to end a program, is asked every time with the harder gesture
    (AX-11.20).

### AX-9 The bundle's menus: Options, Window, axKit, Help

- AX-9.1 Every window's menu bar is the app's own menus first, then four of the bundle's, in this order, the same in
  every window and each built once in the window base, so that no app has a copy (the user, 2026-11-10: menus by
  clear categories of the user's intent, inherited by every app; Options before Window, since the options are about
  the app itself and the window starts to bridge into axKit):
  - **Options** (O), the settings (AX-6.4), right after the app's own menus (Context the last of them): the app's
    own submenus, then Text, General and Developer; then, after a separator, **the settings of
    all of axKit**, the same in every window and added by the base (`AxKitForm.AddBundleOptions`): Theme ▸ (H;
    `theme.md` TH-4), Open the sounds folder (O, AX-7.12), Edit app keys file… (K, AX-8.18 rule 6), and the bundle's
    switches, all in `%APPDATA%\AxKit\bundle.json` (`AxKit.Core/BundleSettings`): Check for updates at start (U,
    AX-3.1; not in the Store's copy) and **Keep a log of events** (E; `events.md` section 9 point 5, the maintainer's
    decision of 2026-11-25; off by default). While it is on, every event raised at the
    door (`AxKit.Forms/EventDoor`), by its sound or by its words, is a line of `%LOCALAPPDATA%\AxKit\logs\events.log`:
    its local time and its kind's id, "2026-11-25 14:03:05.123 refused", never a word of what was said or shown; one
    kind once in one turn of the window's thread. Nothing is written while it is off; past 1 MB the file becomes
    `events.old.log`, replacing the one before; it stays on the computer (`AxKit.Core/Events/EventLogger`). Turned
    in one window, it holds in the others from their next activation; the item says "Keep a log of events,
    checked" or "not checked". Then **Keep recent files and folders** (F; AX-5.12, `keepRecentLists`,
    `BundleSettings.KeepRecentLists`; off at first for a fresh install), checked as the switch reads when Options
    opens, and **Clear recent files and folders…** (N; AX-5.12), its clear, after a question. Then **Say why a command is refused** (Y; AX-7.3c, the maintainer's rule of
    2026-12-21), the bundle's third switch (`sayWhyRefused`, `BundleSettings.SayWhyRefused`; on by default): on, every
    refusal says why after the refused sound; off, the refused sound alone. Turned in one window, it holds in the
    others from their next activation (each window's own `AxKit.Core/Events/RefusalWords`, which the door asks); the item says its name
    with "checked" or "not checked". Last, **Word said before a question…** (Q; the maintainer's wishes of 2026-12-15 and
    2026-12-20, `AxKitForm.AskQuestionWord`), the fourth setting of `bundle.json` (`wordBeforeQuestion`,
    `BundleSettings.QuestionWord`): the user's own word, said first, just before the focus moves, at every list that
    arrives by itself and takes the focus (a question Claude asks, axChatCloud D33, FR-7.4b, and AI help on its window;
    an AI assistant's request to run a command, in every window, MC-7.3), and at every notice that arrives by itself
    (an AI assistant's request to open an app, "Open axList?", MC-6.5a, the maintainer's answer of 2026-12-21, "Yes,
    there too"; an AI assistant's request where a window has no place for its list; an update found at start, settings
    that do not read, a hotkey taken, an error notice not shown at the user's own moment: AX-6.4, the attention
    requests), alone before a notice, whose
    title says what it is; before a list, the word and the question's kind, one of the closed
    list `AskType`, the one table of the kinds' words: "Question"; "Permission request" for a program's leave to use a
    tool (a tool call Claude asks leave for); "Approval" for a plan to approve (a kind of its own, his word of
    2026-12-15: "make it an approval"); "Automation request" for a list that offers to run something for the user (an
    AI assistant's request to run a window command; his word of 2026-12-20: "things that you will run should be called
    automation requests"). Where the question's own name starts with its kind, as that of every question Claude asks
    and of every AI assistant's request does ("Permission request: Claude asks to use ...", "Automation request: it
    acts outside this window. ..."), the word is said alone, "Attention", and the name says the kind, once (the
    maintainer by ear, 2026-12-15: "it is very weird to hear action question question"); where the name does not,
    the word and the kind are one announcement, "Attention. Question"; in a turn Claude Code began by itself,
    "Attention about background work". The word is said before every list that arrives by itself (his answer of
    2026-12-20, "Every arriving list"; the maintainer by ear, 2026-12-15: "it did not say my word", of a question that
    opened while nothing was being read), never before one the user opens with a command of his own, nor a question
    that waited and is brought up by his own key (axChatCloud D33, Arrival): those get the words of an empty word.
    They interrupt where what NVDA is reading is to be cut off (axChatCloud D33, Arrival), and are said after it
    otherwise, and the focus then says the question, once. The kind is always said, once; the word is "Attention" by
    default ("Action" from 2026-12-15 to 2026-12-20), any text, and empty says the kind alone, or nothing before a
    name that says its kind when nothing is to be cut off, the one case where no words are said
    (`QuestionOpening.Said`). One function builds the words for every window (`AxKit.Core/QuestionOpening.Words`,
    root rule 12, so that a second agent gets the same; whether they interrupt is each window's to say), from the word
    read from the file at each question (`BundleSettings.ReadQuestionWord`): a change in one window is heard in every
    other at its next question. The item opens the one-field notice (`AskText`) with the word as it is: Enter saves,
    Escape leaves it. Leading and trailing spaces are trimmed, line breaks and other control characters become spaces,
    and more than 100 characters is cut, which the notice says; a missing file, one that does not read, a value that is
    no text and null are "Attention" (AX-5.3). A file of before 2026-12-20 holds the word under `questionWord`, which
    every change of the file wrote with its default: there "Action" is read as that default and gives "Attention",
    and any other text is the user's own and stays, until a word is saved, which `wordBeforeQuestion` holds from then
    on (`questionWord` kept in the file as it is, AX-5.8, and no longer read). The word is the user's text: the setting is never logged nor sent, the notice and its field are
    withheld from axKit Tools (`Notice.NotForAxKitTools`; Options is never theirs, MC-7.1), what is said after the save
    names no word ("Saved"; "Saved, cut to 100 characters"; "Saved: no word, a question says its kind alone"), and
    `bundle.json` is in axKit's own folder, which axKit Tools never reach (MC-7.0a). Once said before a question, the
    word is part of an announcement like every other: it stands among the window's last announcements, which an AI
    assistant can read through axKit Tools only while that window is open to it (`axkit_window_said`), and among the
    recent actions of a report written from that window, which the user reads before sending it (`reports.md`
    RP-4.1); the log of events holds kinds alone, never a word. A new bundle-wide setting joins
    this section; once AX-5.13 is built an app's own value of it stands in the app's part of Options.
  - **Window** (W; `AxKit.Forms/WindowMenu`, `CreateWindowMenu`), after Options: Open windows ▸ (O),
    Recently closed ▸ (R) and Close all windows (C); then, after a separator, Say the status (S, F9, AX-7.10), the
    one item about this window alone. The whole menu is the user's, withheld from axKit Tools where the bar is made
    (`CommandPalette.NeverForAxKitTools`, `mcp.md` MC-7.1).
  - **axKit** (K; `AxKitForm.CreateAxKitMenu`): what is the bundle's rather than the app's and is no setting, each a submenu: Apps ▸ (A) and Access layers ▸ (L), the bundle's apps
    (AX-9.2; the maintainer, 2026-11-23), then after a separator Claude ▸ (C;
    `CreateClaudeMenu`, `ai-help.md` AH-1.1: Use Claude in axKit, the switch; Ask about this window…, Shift+F1; Folders
    Claude may read… and Claude's working folder), axKit Tools ▸ (T; `mcp.md` MC-6.1, a door per app: in a standard
    app axKit Tools can read
    this app and axKit Tools can control this app (MC-7.2, `axkit_window_run`, a window's command run by its name, said
    in the window, an act one asked first, never in a window in front the user is typing in, and for axList an item
    added to its lists, MC-8; turned off with the app's read; a run may move the caret or the focus as the command's key
    would, the one exception to AX-7's caret rule, `mcp.md` MC-7.8, MC-D8); in a sensitive app, axClipboard, axPass and
    axChatLocal, the one item This app is sensitive: its door to axKit Tools is in the Session menu, which says that
    and does nothing else, since the window's door is in its Session menu, Open this window to axKit Tools and Close this
    window to axKit Tools (T, or W where the Session menu has a T; MC-4.6: the door in the window's memory until it
    closes or hides, a hotkey window not hiding by itself while it is open, and then not on top of every program);
    then Read on for all apps, Control on for all
    apps, Off for all apps, Add axKit to Claude Code (decided 2026-12-31, not built: it moves to axAI, canon rule 5),
    Read the log; the window's title ends in its door's state,
    "(axKit Tools: read)", AX-9.6; decided, not built: the switches give way to the Permissions form, AX-11.18). The two services keep their switches with their
    commands, one subject each. The whole menu is the user's, withheld from axKit Tools where the bar is made
    (`CommandPalette.NeverForAxKitTools`, `mcp.md` MC-7.1): a tool reaches the other
    apps through `axkit_windows` and `axkit_open` alone. A new bundle-wide action that is no setting joins here; a setting joins Options' section
    for all of axKit; neither ever joins an app's own menus.
  - **Help** (H; `AxKitForm.CreateHelpMenu`, which the window calls with its guide and pages): Command palette… (P,
    F1, AX-10; never opened through axKit Tools, and refused when a tool's run would open it, `mcp.md`
    MC-7.1), Keyboard shortcuts (K, the F1 text as a text of its own, with its
    heading keys and find; no key; decided 2026-12-31, not built: it goes from every app, since F1 lists every key),
    User guide (G), Sounds (O: every sound of axKit in words, what is heard, when,
    and the switch that turns it off; the page `docs/axKit/sounds.md`, written from the file the sounds come from, the
    same in every window), the app's resources ▸; Send a report… (S, F4),
    Your reports (Y, docs/axKit/reports.md RP-2.2) and Diagnostics ▸ (D; `CreateDiagnosticsMenu`, the user's
    submenu, 2026-11-15: what finds out why something does not work, the same two items in every window: Test a key, T,
    AX-8.12, and Copy diagnostics, C; Developer keeps Open
    settings file, Detailed log (D, AX-5.1a) and the window's own items, such as the consoles' Record raw stream, which are settings and files
    of the app and not a diagnosis of the window); Check for updates (U), Update to (T, while a newer release is
    known) and About ▸ (A, AX-9.9).

  The lists are filled each time the menu opens, so that they show the windows and the files of that moment.

  **Every bar is the same eight menus, in this order, each with its letter** (the user's word, 2026-11-11, B-19):
  **Session** (S), **Actions** (A), **Navigation** (N), **Context** (C), **Options** (O), **Window** (W), **axKit**
  (K) and **Help** (H). The window base puts the bar together (`AxKitForm.PlaceMenuBar`, `BarMenus`), naming the
  window's five menus itself, so that no window spells one differently; `MenuTests` fails on another order or a letter
  used twice. **The bar wraps onto more rows when the window is narrower than its menus**, so that every menu is
  reachable at every width and text size, by Alt and its letter and by Left and Right in the bar's order
  (`AxKitForm.WrapMenuBar`, `MenuBarLayoutTests`; the maintainer's report of 2026-12-16: in a bar of one row WinForms
  leaves out the menus past the window's width, and axOpen's window, a quarter of the screen wide, showed fewer). **One menu more in a window over an outside program** (the maintainer's decision of 2026-12-14, B-19;
  root rule 12): the program's menu, named for the program behind the window, between Context and Options, with a
  letter no menu of the eight has (`PlaceMenuBar`'s `program`, `AxKitForm.ProgramMenuNameFits`, logged as an error
  otherwise; `MenuTests`): every command and setting the window has only because that program is the one behind it,
  by one test, whether a conversation window over another program would have the entry in the same words. Its
  settings are withheld from axKit Tools as Options is. axChatCloud's is **Claude Code** (L; its SPEC.md FR-10); a
  second agent's window fills the same place under its own name. Every other item of an app goes in one of the eight
  by one rule:
  - **Session**: what concerns the window's file, folder, database, session or connection as a whole: new, open,
    recent, save, show in, refresh, close, Exit last.
  - **Actions**: everything else the app does, the same wherever the focus is: new item, new list, undo, lock, run,
    the app's own commands on the whole thing.
  - **Navigation**: what moves the focus or the selection, or finds: go to, find, next and previous heading or
    section, bookmarks, levels, the views, the panes.
  - **Context**: what acts on the thing the focus is on, the selection or the caret, and changes with the focus
    (AX-9.11).
  - **Options**: what changes how things are shown or behave, a setting: the app's own items or submenus first, then
    Text, General and Developer.
  Within a menu, items stand in groups parted by separators. No item is deeper than the bar's menu, a submenu and
  an item (axKit, Access layers, axChatCloud is the deepest; `AxKit.Forms/MenuShape`, a deeper one logged as an error as
  the bar is placed, `MenuTests`). A submenu holds one kind where it can, commands or check items
  (toggles and choices); the mixes kept are Options' Text (the app's display toggles beside the text size) and Theme,
  and axKit's Claude and axKit Tools (switches with their commands), each one subject.
  Actions, Navigation and Context are never empty: one with nothing yet holds one enabled item that says so ("No
  actions here yet", "Nothing to move to here yet", "Nothing for the focus here yet"), since WinForms skips a disabled
  item and NVDA reads nothing. Decided 2026-12-31, not built (`docs/axKit/pieces.md`, "Menu"): a command that cannot be
  used now stays in its menu, can be landed on, reads "unavailable" at its end, and says why when it is chosen; and Left
  and Right never leave an open menu for its neighbour.

  **Decided and not built: Session is the window and its access, and the bar gains no menu** (the maintainer's
  answers of the night of 2026-12-25; built with the command rows of phase 3's layer a, until which everything
  above stands as built; `docs/axKit/plan.md`, "The sittings before layer a, held 2026-12-25"). Session keeps
  what concerns the window, its session and who may reach it, and gains three items in every window: Say the
  status (F9, from the Window menu), Programs may ask this window (Alt+F1, a checked item, AX-11.18) and, with
  layer d, Permissions for this session. The commands about what the window holds (new, open, save, export,
  refresh, the database commands of AX-11.25, the clears) go into Actions, in a few submenus for each app where
  needed (his words: "actions is not the same across apps so you can add a few submenus in there to keep it from
  getting too deep"). A menu of their own, named Data and then File, was drafted and dropped: no File menu, and
  axFile's Alt+D stays. Once axSettings has its forms (layer d, AX-11.24), the settings of all of axKit at the end of
  Options become one item that opens them. Inside every menu of every app the items stand in the strict order of the
  groups (`docs/axKit/plan.md`, "The command rows, the menus and the keys"), and Exit is always the last item of its menu
  (the maintainer, 2027-01-01).
- AX-9.2 **Apps ▸** (A) **and Access layers ▸** (L), in the axKit menu (AX-9.1): one item per app of the bundle (`Dispatch.Apps`), the standalone
  apps under Apps and the access layers under Access layers (the maintainer, 2026-11-23), each item with the letter after ax as the mnemonic and
  its key (AX-8.18 rule 6, which also says what Ctrl+F1 is to be). It starts `AxKit.exe <verb>` with no arguments: a new process and a new window (B-2), the
  app starting as it does from its Start menu entry. The apps stand in groups, a separator between them, each group
  on its block of four function keys (`AppGroup`, by what the apps are for): the apps
  getting around, documents and media, and tools; the access layers programs, AI, and utilities (the maintainer,
  2026-11-23: the standalone apps wholly apart from the access layers, axHelp and axMCP among the utilities, and
  Ctrl+Shift+F5 to F8 the block of the AI access layers; the keys go with AX-8.18 rule 6). Which app is in which group is written only on the
  generated `apps.md`. Every list of apps in the windows has this order and these separators (`WindowMenu.AddApps`);
  axFile has the same split as two entries of its Context menu, Open with axKit apps and Open with axKit access
  layers (AF-4.9). A new app is one line in `Dispatch.Apps`,
  with its group, what it opens and whether Show in offers it; every list, its key, Show in (AX-9.10) and Recently
  closed (AX-9.4) follow from that line.
- AX-9.3 **Open windows ▸** (O): every open window of the bundle's apps except this one, the most recently used first.
  The order is the one Windows keeps its top-level windows in, which is Alt+Tab's, so nothing is stored and Alt+W, O,
  1 is always the window the user was in before this one.
- AX-9.4 **Recently closed ▸** (R): the last ten files and folders a window of any app held when it closed or replaced
  them (axDown's file, axChatCloud's project folder), the newest first, each app and path once, those that still exist
  (checked as the menu opens for a path on a drive of this computer only, since a share or a mapped network drive
  can take the network's timeout to answer, which no menu may wait for; a path elsewhere is listed as it is and
  found missing when chosen; `AxKit.Core/LocalPaths`, tested; the apps' recent lists follow the same
  rule, AX-9.5); Enter starts that app on it in a new window. An app that holds no file or folder (axProcess, axCalc,
  axClipboard, axOpen) is listed by its name alone when its window closes, once, and Enter starts it; so is a sensitive
  app (axPass, axChatLocal; MC-4.6), whatever it held, so that a database's path is never written into the list, and
  Enter starts it as its own start does (axPass on the database used last; `RecentlyClosed.PathKept`). The
  window base does it for every window as it closes (`AxKitForm.PathInHand`: the file or folder, empty for an app that
  holds none, which is the default, so that a new app is listed without a line of its own; nothing for a window with
  nothing to open again, an untitled text or axFile at This PC); a window that swaps its file or folder remembers the
  old one itself. Both go through one helper, `AxKitForm.KeepClosed`, under the rule of the recent lists (mcp.md
  MC-7.0): nothing in a run through axKit Tools, and no place the user's own hands did not name, the start's place of a
  window a run through axKit Tools started, one such a start handed over, a folder set inside a run
  (`AxKitForm.PathInHandNotNamedByUser`, each window's own mark, the place left by the mark it had); what the user
  opens himself afterwards is listed as always. A background app's window (axOpen, axClipboard) hides on Alt+F4 and is listed when Quit ends it. The list is one file for the bundle, `%APPDATA%\AxKit\recently-closed.json`
  (AX-5.1), written whole by the window that closes or swaps (`AxKit.Core/RecentlyClosed`, through `SettingsFile`).
  One window writes at a time: the reading, the adding and the writing happen under a
  mutex named after the file, so that windows closing in the same instant are all on the list; a window that does
  not get its turn within half a second writes nothing, logs that and closes, and never waits longer. Only whole
  paths are kept, in this list and in the apps' recent lists (`RecentPaths.IsWhole`: a drive or a share and what
  follows): an entry that is anything else, written into a file by hand or by another program, is neither listed nor
  handed to an app, where text such as `--secret` would be read as an option. Nothing else about windows is stored.
- AX-9.5 A window's or a file's item is its number, a full stop and a title, "1. notes.md, axDown, C:\notes\notes.md":
  the number is the mnemonic (1 to 9, then a to z), so that Alt+W, O, 1 or Alt+W, R, 1 acts without an arrow key, and
  the full stop is a pause before the name (AX-8.5). A window's title is the window's own; a closed item's is made by
  the same rule as a window's (AX-9.6): the file's or folder's name, the app, the full path
  (`RecentlyClosed.Title`). The apps' own recent lists have a shape of their own,
  "1. myproject (C:\src\myproject)" (axChatCloud FR-8.5, axDown AD-4.1). Enter brings a window to the
  front, restored when it was minimized. A list with nothing in it holds one item that says so and does nothing, enabled
  ("No other open windows", "No open axDown windows", "Nothing recently closed"; the apps' own lists likewise, "No
  recent folders", "No recent files"): WinForms skips disabled items when the keyboard moves through a menu, so a
  submenu of only a disabled item opens with nothing selected and leaves the screen reader with nothing to read.
- AX-9.5a **A remembered path that is not on this computer is not looked at during a start** (`LocalPaths.AtStart`, tested in `LocalPathsTests`). A window that starts without a path opens
  what it remembered: axFile its last folder, axTerminal and axChatCloud their last folder, axPass its last database, axList the list of the last run,
  axWorkflow its folder. Asking whether such a path exists can take the network's time limit when it is on a share
  or a mapped network drive that is away, and that wait would be on the window's thread before the window shows, in
  silence. So the path is asked about only when it is on a drive of this computer (`LocalPaths.IsLocal`, which
  touches no network). One that is not is not looked at: the window opens on what it opens when nothing is
  remembered (the profile folder, the current folder, the folder question, no database, the top
  level, no folder) and says, once it shows, without interrupting, or as a system line in the console windows:
  "<path> is on the network and was not opened at start; Open recent opens it." (`LocalPaths.NotOpenedAtStart`).
  Where the window has no Open recent submenu the sentence names its own command: "Open database" in axPass, "Open a
  folder of workflows" in axWorkflow, "Right on its list" in axList. Nothing is asked.
  - A path given on the command line is the user's own ask and is opened. axFile looks at it off the
    window's thread; axPass takes a database that is not on this computer as given, and KeePassXC's tool says so
    when it is not there. Left as they are, each a wait before the window when the path is on a share that is away:
    the folder or file given to axList and axWorkflow, which read their folder on the window's thread in any case,
    the folder given to axChatCloud and axTerminal, and `AxKit.exe <path>` without a verb, which must know whether the
    path is a folder or a file to choose the app (AX-1.2).
  - `LocalPathsTests` reads the sources and fails on a line that asks `Directory.Exists` or `File.Exists` of a path
    the settings remember (`settings.Last…`, `settings.Recent…`, `settings.Folder`) outside `LocalPaths` and
    `RecentMenu`. It reads one line at a time; a check written over two lines is not seen.
  - axList's limit: its top folder is read on the window's thread whatever it is on (docs/axList/SPEC.md TK-D3), so
    a top folder on a share that is away still waits.
- AX-9.6 The windows are the visible, unowned, titled top-level windows of every process named as this one, told
  apart by the app their title names. **Every window's title is one rule** (the maintainer's word of 2026-11-26;
  `AxKitWindows.Title`, through
  `AxKitForm.SetTitle` with an `Opened`): what the window holds open first (a folder's or a file's name, a list's,
  a database's), then the app's name alone (the access layers too, without "access layer for",
  AX-11.2), then the full path, a comma and a space between the parts so that NVDA reads three parts with a pause:
  "notes.md, axDown, C:\work\notes.md", "myproject, axChatCloud, C:\src\myproject", "music, axFile, C:\work\music",
  "Home, axList, C:\lists\Home". A window with nothing open has the app's name alone
  ("axFile" before its first folder, "axCalc", "axMedia" while nothing plays); an
  editor's untitled text is a thing open, "Untitled, axDown"; a thing with no path has no third part ("This PC, axFile", "This computer,
  axProcess", a smart list of axList), and a path that is its own name (a drive's root) is said once ("C:\,
  axFile"). The editors' star of unsaved changes stays where it stood: before the full path, "notes.md, axDown,
  *C:\work\notes.md", and before the name of an untitled text, "*Untitled, axDown". axTerminal adds its shell as a
  fourth part ("work, axTerminal, C:\work, PowerShell"); axHelp's conversation keeps its own title, "axHelp"
  (axChatCloud FR-9.2; `AxKitForm.SetFixedTitle`, which keeps its folder as the place the window holds), and the hotkey windows (axOpen, axClipboard, axHelp's hotkeys) theirs, the name alone, by which a
  second start finds them. **The title ends in the state of the window's door of axKit Tools** (the maintainer's
  decision of 2026-12-02, "the title always says its state"; docs/axKit/mcp.md MC-6.1, MC-4.6): one space and
  "(axKit Tools: none)", "(axKit Tools: read)" or "(axKit Tools: read and control)", "notes.md, axDown,
  C:\work\notes.md (axKit Tools: none)", "axClipboard (axKit Tools: read)" while its door is open. The words are
  `McpAccess.TitleWithDoor`'s alone, added by the window base to the title the app gives (`AxKitForm.Title`; `Text`,
  which WinForms gives NVDA as the window's name, holds the title with the words). The state is the door as the
  window last read it, and it reads it: as its handle is made; as it is shown again; as it is activated, first; when
  it turns a switch or its sensitive door (before the words that say it); when a switch is turned in another window
  of the bundle, at once, through a hand-over to every other open window whose title shows the door's words
  (`AppMessage.Door`, which a window of an earlier version does not know; a window that is hidden follows as it is
  shown again; one that is busy, when it is free again, and it can hold the ones after it up to five seconds); and
  when a call of axKit Tools finds the door other than the title says (before the call's answer wherever the call
  goes to the window's thread, and never lower than the door the call is answered by). A change of axKit Tools'
  settings file by another program shows in a window when it is next shown, activated or called. A sensitive window says none until its door is opened in it, and none
  again once it closes or the window hides. A window whose title's path (for axList its top folders and project
  folders too) is in axKit's own folders as written says none whatever its app's switches say, and the switches again
  once it leaves (mcp.md MC-7.0a). Decided and not built (the maintainer's answer of 2026-12-31): the title says
  "Permissions: <mode>", the mode by the exact name the schema has for it, where it fits ("i like permissions and you
  should use the exact names we are using if they fir"). "Closed" takes the place of "none", in the title and in the
  core schema ("i really like closed instead of none and that could change in our core schema"), so that today's none,
  read, and read and control become closed, read, and the schema's own name for the third. It comes with the forms of
  AX-11.18, in layer d; until then the words above stand. Every title of release 6 keeps the full path and has these
  words (the maintainer, 2027-01-01); a protected app's says closed. Changing the title says nothing. Every reader of a title
  sees the title the app gave: inside the process `AxKitForm.Title` (the answers of axKit Tools, the automation channel's
  `title`, a report's window line, AI help's context), outside it the words taken off once by
  `McpAccess.TitleWithoutDoor` (`BundleWindows`, for the Window menu, Close all windows and a second start's search,
  and `WindowOwner`); a path that itself ends in parentheses keeps them. The app is read off a title (`AxKitWindows.AppOf`) as its first part after the first that
  is an app's name, so that a name with a comma ("Smith, John.docx") still finds its app; a title of one part is the
  app. A window of
  none of the apps (the bundle's own message box, AX-1.4) is listed nowhere. The lists are pure code in
  `AxKit.Core/AxKitWindows` and `AxKit.Core/RecentlyClosed`, unit tested; only the listing and the switch (user32
  `EnumWindows`, `SetForegroundWindow`) and the menu itself are in `WindowMenu`.
- AX-9.7 Only axKit's windows are listed; Alt+Tab stays the way to everything else. Alt+W, Alt+A and Alt+H are menu mnemonics, not keys
  of the tables (AX-8); the F1 texts name it. A separator carries no text and NVDA passes over it; the groups are
  told apart by their names, not by headers, which would be one more stop on every pass through the menu.
- AX-9.8 **Close all windows** (C) posts the close command Alt+F4 sends (`WM_SYSCOMMAND` `SC_CLOSE`) to every other
  open axKit window and then to this one; each window closes as it does on Alt+F4 and asks there what it would ask
  then (axDown's Save changes?, axChatCloud's Close axChatCloud? while Claude works), so nothing is lost without a question.
- AX-9.9 **Check for updates (axKit n)…** (U) and **Update to axKit n…** (T, while a newer release is known) are the
  window's own update items (AX-3.1), at the end of Help with About. **About ▸** (A) is the bundle's About in sections,
  the same in every window (`AxKit.Core/BundleAbout`), each shown as a notice of the window: **Version** (V; the
  version, the apps, the latest release as the window knows it, the releases page, the settings and logs folders),
  **Licence** (L; `NOTICE.md`, embedded: the GNU AGPL 3 notice, the additional terms of its section 7, the warranty
  and liability disclaimer in full words, and who is responsible for what: the standalone apps, the access layers
  with what axKit, the other program and the user each do, and the bundle's services; `LICENSE`
  beside it is the AGPL),
  **Attribution** (A; the maker, the Anthropic note, what axKit is built with), **Privacy** (P; `PRIVACY.md`, embedded:
  everything axKit contacts over the network and when, the outside programs it runs, what stays on the computer),
  **Third-party notices** (N; `THIRD-PARTY-NOTICES.md`, embedded: the .NET runtime and Windows Forms in
  the program under MIT, the Unicode data), **axKit guide** (G; `docs/axKit/README.md`,
  the zip's guide, embedded by `AxKit.Core`: install, start, update, remove; its headings take the window's heading
  keys, AX-7.2), and **axKit on GitHub** (H; the repository page, `UpdateCheck.RepositoryPage`, in the browser).
- AX-9.10 **Show current folder in ▸** (one builder, `AxKitForm.CreateShowInMenu`): the window's File
  Explorer item (no key), then the apps that work in a folder (`App.ShowIn`: axFile, then the access layers axChatCloud and axTerminal, in
  that order) but the window's own, each a new window on the file or folder in hand: axChatCloud and axTerminal on a
  file's folder, axFile on the folder or with the file selected
  (`Dispatch.PathFor`). The windows that hold a folder or a file have it: axChatCloud and axTerminal ("Show current folder
  in"), axFile ("Show current folder in"), the editors and axRead ("Show
  current file in") and axMedia ("Show current file in"). With nothing in hand the window says why ("No project
  folder", "No file yet", the empty queue). A path that is gone says "Folder missing" or "File
  missing", by what the window holds, and starts nothing, File Explorer included (`SaidMissing`, `OpenInExplorer`;
  one wording in every window).
- AX-9.11 **Context follows the focus** (B-19; `AxKit.Forms/ContextBarMenu`): the bar's Context menu holds
  what acts on the thing the focus is on, and only that: in the item apps the list's, the item's or the field's
  commands by where the focus is and what is selected (`ItemForm.CreateContextMenu`): Context acts on what the keys
  act on, the selected rows while there are any, its first line then saying how many and a command for one row alone
  unavailable (AX-8.16); in axProcess the view's process,
  service or startup commands. The window keeps one menu of items for each kind of thing, never on the bar, and
  Context takes the items of the one for now each time it opens, as the palette reads it and as it is read through
  axKit Tools (every reader reads the bar alone, `CommandPalette.Entries`, which refreshes Context first; an item held off the bar is not among the entries), so
  that the palette and `axkit_window_commands` offer the commands of the focus and no other. With nothing to act on
  it holds one enabled item that says why ("Nothing selected", "A heading: nothing to act on", axPass's "Locked: Enter
  unlocks the database"). **Shift+F10, the Applications key and a right click open Context** in every window
  (`OpenBarMenu` with C).

- AX-6.6 **Menus are the standard ones.** A menu bar item's drop-down is the one WinForms makes for it; no window
  assigns a drop-down of its own (a `ContextMenuStrip` or any `ToolStripDropDown` set as `DropDown`). A hand-made
  drop-down has its owner item cleared when it closes, after which the bar no longer leaves auto-expansion on Escape,
  and Left and Right open the neighbours' menus instead of moving along the bar. `MenuTests` in
  `tests/AxKit.Tests` scans the sources for the construct. A key that must work inside an open menu goes in a context
  menu subclass (axFile's `ItemMenu`), which has no owner item. In menu mode WinForms routes the keys to the menu
  bar, which hands the ones it does not use up to the window's `ProcessCmdKey`; the window base gives a key that
  comes from a `ToolStrip` to the menu alone, never to the window's keys, F1 and the palette included (so that
  Right moves along the bar and does not open the entry in axFile's list, and F1 opens nothing over an open menu).
  In release 6 Left and Right in an open menu play the edge sound where there is no submenu to go into or out of (AX-9.1;
  decided 2026-12-31, not built).

- AX-6.6a **The window's own keys work from an open menu** (the maintainer, 2026-11-23). In menu mode the keys belong to the menu (AX-6.6), except the keys
  of the whole window, which need no selection and no caret: the command palette (F1 and Ctrl+Comma), F4, asking Claude, Ctrl+S and
  the app keys (AX-8.18 rule 6). The menu closes first and the key runs once it has, so that nothing opens over an
  open menu (which would leave the bar unusable). F9 says the status and leaves the menu open; the
  text size keys work there too. `AxKitForm.IsWindowKey`, `RunWindowKey`, `CloseMenus`. With a drop-down
  open, WinForms hands the keys to the drop-down, a window of its own, and the form never sees them: a filter of the thread's messages
  (`AxKitForm.MenuKeyFilter`, added once with the first window) takes such a key before the drop-down does, for the
  window whose bar the drop-down hangs from. Menu mode opens only in the window in front, so the check is an NVDA-tier
  script (`tests/nvda-scripts/axCalc-keys-from-a-menu.txt`).

### AX-10 The command palette

The user's ask of 2026-10-21: one key in every window finds any of the window's commands by
name, so that a command is reached without knowing its menu or its key, and its key is learnt on the way. It is the
keys' help as well, palette and help in one (the maintainer, 2026-11-26).

- AX-10.1 **F1** (`BundleKeys.CommandPalette`, AX-8.2) in any window opens the palette as a notice of the window
  (AX-6.4, AX-7.2), titled "Command palette": one field named "Search commands" with the caret in it, and under it a
  list that never takes the focus, axOpen's shape (docs/axOpen/SPEC.md AS-3.1, AS-D2), named "Keys and commands,
  n" while the field is empty and "Commands, n" once something is typed. **Ctrl+Comma** (`CommandPaletteAlso`)
  opens the same, a second key (on trial from 2026-11-26; the maintainer's answer of 2026-12-14 after his use of both: both stay).
  The keyboard shortcuts' text is Help → Keyboard shortcuts, without a key (AX-7.2a; the item goes, AX-9.1), and is the
  text that Ask about this window and AI help's documentation read. Help → Command palette… (the first item of Help, AX-9.1) opens the palette too, so
  that it is found from the menus. While another notice shows the key does nothing; from an open menu it closes the
  menu first (AX-6.6a). In axTerminal's screen view with the keys going to the program, F1 still reaches the
  window, Ctrl+Comma goes to the program.
- AX-10.2 **The entries** are the window's menu bar as it stands when the palette opens, the Window, axKit and Help menus
  included: every enabled item that does something when chosen, in menu order. An entry reads its name, then its menu
  path, then its key when it has one, then "checked" for a checked item: "Save as, File, Ctrl+Shift+S", "Larger text,
  Options, Text, Ctrl+Plus", "Word wrap, Edit, Ctrl+Shift+W, checked". The name is the item's text without its
  mnemonic ampersand and its trailing dots. Left out: separators, items that only open a submenu and disabled items
  (decided 2026-12-31, not built: an unavailable command is there and says why, AX-9.1).
  The recent lists are filled before the palette reads them, as on opening, so that each is one search away (the
  user's ask of 2026-11-13): every Open recent submenu, axFile's Favorites, and the Window menu's
  Open windows and Recently closed, an entry reading "1. notes.md (C:\...), Open recent file, Session". The lists that
  are slow to fill are still left out, their keys working: axFile's Drives, the Open with submenus and axFile's
  Remove a program; a window marks such a submenu where it attaches its filling (`CommandPalette.NoEntry`). A
  menu whose items change their text or check mark as
  it opens (axFile's Undo named after what it would undo, axTerminal's Switch shell with the shell in use checked)
  is marked where its refreshing is attached (`CommandPalette.RefreshedOnOpening`), and the palette runs the
  refresh before reading, so that no such item reads as it last stood. The palette reads
  the menus and keeps no list of its own: a command added to a menu is in the palette.
  **With nothing typed** the list is first the window's F1 text, each line that holds a word a line of
  the list, its indent and a heading's marks taken off: the rules of the keys (`BundleHelp.RulesSection`) first, then
  the bundle's section and the app's own; then the line "Every command of this window, by menu: Enter runs the one
  you are on" and every entry above, in menu order, in place of the text's generated "Every key of this window";
  then the keys with no menu item as that section gives them (`KeyReference.AloneLines`). A line of the text runs
  nothing (`PaletteEntry.IsCommand`); the entries run their commands (`Palette.WithNothingTyped`, tested).
- AX-10.3 **Matching** is axOpen's (AS-2.2), in `AxKit.Core`: the typed text, trimmed, case
  and accents ignored, against the entry's whole line; an entry matches when its line holds every typed word (`text
  larger` finds "Larger text, Options, Text"). The order: a line that starts with the first word, then a line with a
  word that starts with it, then any other match; within each, menu order; only the entries are matched, never the
  lines of the text. An empty field lists the text and every entry (AX-10.2). Every list that filters as the user
  types (axOpen, the palette, axClipboard, axTemplate, axFile's bookmarks) orders by this rank alone, and
  `FilteredListsTests` holds it; the item window's Filter (Options, Filter...) is the one other filter: it shows what
  passes in the list's own sort order, and an item list never filters by typing (the maintainer, 2026-12-20: "we do
  not want a filter in an item list since someone might type and then forget they have something that is
  filtering"), it keeps type-to-find.
- AX-10.4 **The keys in the field** are axOpen's (AS-3.2, AS-3.3): typing refills the list and selects the first
  match, and 300 ms after the last change one notification says it and the count, "Save as, File, Ctrl+Shift+S, 1 of
  3", or "No commands match xyz"; Down and Up, Page Down and Page Up, Ctrl+Home and Ctrl+End move the selection and
  say it; at an end, where nothing moves, the edge earcon and then the match again, "Save as, File, Ctrl+Shift+S, 1
  of 1", so that the last thing heard is the position and not the typed text (the earcon alone would leave NVDA's
  reading of the field as the last thing heard), and with nothing matching the earcon and "No commands
  match …"; the field's editing keys stay its own. **Enter** closes the palette, gives the
  focus back to the control that had it, and then runs the selected entry as a click on its menu item would, so that
  the command acts where the user was; a checked setting run this way says its new state, "Word wrap, not checked",
  since no menu shows it. Enter on a line of the text says the line again and the palette stays. Enter with nothing
  matching says "No commands match …" and the palette stays. **Escape**
  closes the palette with the focus back and nothing run. A word of the palette that waits, the first match after
  the pause in typing or the row a burst of keys rests on (AX-7.14), is said only while the palette shows: never
  after it closed, over the notice the command it ran opened (a Down and an Enter in one burst would have the
  palette's row said over Filter's field); the hotkey windows' list the same, never while a notice shows.
- AX-10.5 **Commands only.** The palette holds the window's commands and nothing else, in every app (the maintainer's
  decision of 2026-11-23). No window adds entries of its own after the commands, axFile's folder entries
  ("notes.md, file", "docs, folder") included: a row is found with the navigator's filter (AX-8.17) or by typing its first
  letters (AX-8.6), and the palette stays the one list of what a window can do. What a window offers by name
  through the palette it offers as a command, in a menu: the templates of an editor are such commands. The lines of
  the F1 text with nothing typed (AX-10.2) are the bundle's help, the same in every window, and no window's entries.
  In release 6 too (the maintainer, 2027-01-01): axKit's built-in workflows are found in axOpen's round (AX-8.11) and by
  axHelp, never in the palette.
- AX-10.6 The palette is the window base's (`AxKitForm`, AX-6.5) with the matching in `AxKit.Core` (unit tested); no app
  writes code for it. Every window's F1 text names F1 and Ctrl+Comma (`BundleHelp.PaletteLine`).

### AX-11 Access layers and consent

The user's ask of 2026-10-29 (NVDA checks owed): so that no one can be confused about what axKit
is, every app that works through another program or service says so wherever its name appears, and the user agrees,
inside the window and before the first connection, that axKit is only the access layer and that the other program's
terms are theirs to know. `NOTICE.md` ("Who is responsible for what") is the full text this section points to.

- AX-11.1 **Two kinds of app.** A **standalone app** needs only Windows and works with the network off. An **access
  layer** shows what another program does and passes the user's commands to it; that program does the work, under
  its maker's terms (axChatCloud for Claude Code and through it Anthropic's service, axPass for KeePassXC; every
  access layer with its program is in `docs/axKit/apps.md`). Which app is which is written once, in `Dispatch.Apps`: `App.AccessLayerFor`, the
  program's name ("Claude Code", "your shell", "KeePassXC"), empty for a standalone app; `docs/axKit/apps.md`
  lists the two kinds apart, written from it, and no other list of them is kept by hand. A new app that starts or
  talks to a program axKit does not include is an access layer. Whether an app is connected is a separate fact about
  it (canon rules 1 and 2; decided 2026-12-31, not built).
- AX-11.1a **The principles of each kind** (the maintainer's words of 2026-11-22). Each new feature is held to its kind's:
  - A standalone app works out of the box: nothing to install or sign in to, no network request of its own (root
    rule 8; the update check and the report sender are the bundle's, never an app's, and move to axNetwork: decided
    2026-12-31, not built), nothing that costs speed or
    reliability for an ornament; its data is files the user can read, copy and keep (AX-5.11; the one file of a
    database: AX-11.25).
  - An access layer is a stable interface over a program that changes: what the user hears and presses stays when
    the program changes (root rule 12), everything read from or sent to the program goes through the layer's one
    place for it, and the boundary is said in words: before the program first runs, the consent notice (AX-11.4);
    when the program is missing, the notice that offers its maker's install (AX-2.9, axNetwork's once it is built); when a step is the program's
    own and not axKit's (a sign-in, a permission the program asks, a command offered to run), the user is told that
    it is the program's and decides, and axKit never answers for the program or for the user.
  - Where they meet: a standalone app never needs an access layer to do its work; an access layer may hand its
    results to a standalone app (a file to axDown) as the user's own opening would.
- AX-11.2 **The keyword.** An access layer's name is never shown alone: wherever the user meets it, it reads
  "<name>, access layer for <program>" ("axChatCloud, access layer for Claude Code"), from one place,
  `App.Title` (the name alone for a standalone app; the phrase "access layer" is one constant). That is: the axKit menu's Apps and Access layers,
  the Window menu's app submenus and Show current folder in list, axFile's Open with axKit apps and access layers, the command palette,
  About, Version, the Start menu entry's name and description, File Explorer's Open with axKit submenu, Windows' Open
  with list, the installer's lines, the first line of each access layer's user guide and F1 text, both READMEs and
  `NOTICE.md`. The console commands (`axChatCloud`) and the verbs stay single words. A window's title is the one
  exception (the maintainer's word of 2026-11-26, AX-9.6): it names the app by its name alone, "myproject, axChatCloud,
  C:\src\myproject", and so do the lists made of titles, the Window menu's Open windows and Recently closed.
- AX-11.3 **Grouped apart.** Every list of apps shows the standalone apps first, in their groups (AX-9.2), then the
  access layers, with a separator before them (in File Explorer's submenu, the separator flag of its entry), the
  AI access layers and the utilities among them last (`AppGroup.Ai`, `AppGroup.Utilities`); the axKit menu has them
  as two submenus, Apps and Access layers (AX-9.2), and the docs list them the same way under "Apps" and "Access
  layers" (`apps.md`, written from the code). `Dispatch.Apps` is in that order, and a test
  fails when an access layer stands before a standalone app.
- AX-11.4 **The consent notice.** Before an access layer connects to a program or service for the first time, it shows
  a notice in its own window (AX-7.2; the window's input waits behind it), titled "Before <app> connects to
  <program>". A plain reminder, not a contract (the user's ask, 2026-10-31: personal tools, not a product): "A reminder:
  axChatCloud is only an access layer. It shows what Claude Code does and passes your commands to it; Claude Code is not
  part of axKit", what the other program does, that its terms are between the user and its maker with their address in
  the text, and that axKit is a set of personal tools shared as they are. Below the text, one check box, unchecked:
  "I understand that <app> is only an access layer, and that following the terms of <program> is up to me". Two
  buttons, the fewest that work: **Connect** (Enter; with the box unchecked it says "Check the box first"
  and nothing else happens) and **Not now** (Escape: the window stays, not connected, with one line
  saying so and how to connect, the app's Restart or Open). The check box is a real `CheckBox` with that text as its
  name, after the text and before the buttons in the Tab order; Space toggles it. `OverlayPanel` has the check box
  as an optional part of a notice (`Notice.Consent`), for every app.
- AX-11.5 **When it is asked.** Once per access layer and program, the first time it connects, kept with its date and
  axKit's version in `%APPDATA%\AxKit\consent.json` (`AxKit.Core/Consent`, unit tested); never again for the same pair,
  updates included (AX-11.7 covers those). The pairs:
  - axChatCloud, Claude Code: before it first starts Claude Code. The agreement is kept under the app's name,
    "axChatCloud", as every app's is (`Dispatch.App.ConsentApp`); one kept under the name the app had before counts for
    nothing, so the user is asked again. The window's consent, the trust
    of a folder (AX-11.5a) and axHelp, which starts the window's conversation, read it under that key. AI help keeps
    its own agreement, under "AI help".
  - axTerminal, each shell on its own: before it first starts PowerShell, Command Prompt, Git Bash or PowerShell 7,
    those that come with Windows included. A command line of the user's own (Custom, one of the user's shells) is
    agreed to as that command line (`ConsentTarget.CommandLineShell`, docs/axTerminal/SPEC.md AT-1.6b): the agreement for one command line is not one for another, and the question names the line.
    The agreement keeps the line's mark, the SHA-256 of the line as it is started (`ConsentTarget.Mark`), compared
    exactly: a line that differs from the one agreed to in a capital or a space inside it asks, and an agreement kept for it
    before the mark asks once and is then kept with it. Every other agreement's target is compared without regard to
    capitals, as before.
  - Where the program is found. The agreements for Git Bash and for PowerShell 7 name the
    program, not its path, and neither the question nor axTerminal's "Shell started" line says a path. So
    `git.exe` and `pwsh.exe` are looked for first in their install folders, which only an administrator can write
    (`Git\cmd` and `PowerShell\7` under Program Files and Program Files (x86), asked of Windows, not of the
    environment), and only then in the PATH's folders, of which those that are not on a drive of this computer are
    passed over (`SystemPrograms.Installed`, `LocalPaths.IsLocal`; tested). A program of the same name in a folder
    earlier in the PATH, or on a share, is then not what runs under the agreement while the real one is installed.
    A copy installed for the user alone or from the Store is still found through the PATH.
  - axPass, KeePassXC: before the first master password goes to it (unlocking a database) and before File, New
    database.
  - axKit Tools (AX-9, `docs/axKit/mcp.md`): no agreement of this kind (MC-6.4, the maintainer's decision of
    2026-12-02: each app's door is the permission). The question that turns an app's read on says what it allows and
    that what an AI assistant does with what it reads is under its maker's terms. An agreement an earlier pairing notice
    left in consent.json means nothing. About, Licence lists it
    (AX-11.8); it goes only when the file is edited or deleted, since the one take-back inside a window is axChatCloud's,
    for its folder's trust (AX-11.5a).
  - Every window, axKit menu, axKit Tools, Add axKit to Claude Code (MC-6.8): it runs Claude Code's program (`claude mcp
    add`), so an agreement for Claude Code comes first, asked once for the bundle, "Before axKit connects to Claude
    Code", under the app "axKit"; one an earlier version kept under a window's own app counts in that window (AX-11.15).
  - A program installed from Install it now (AX-2.9) is agreed to in the same step, under the name the app connects to
    it by (axTerminal installs Git for Windows as its shell Git Bash), so that the connection asks nothing more.
  - **Install it now** (AX-2.9): before an installer runs, the same notice for the program it installs, titled
    "Before <app> installs <program>", with **Install** in place of Connect; its acceptance counts for the app's first
    connection, so the user agrees once, in the step they were already taking.
  The notice is the window base's (`AxKitForm.HasConsent`, the one check: true goes on, false has shown the reminder, whose Connect runs the caller again), the programs' words and addresses `ConsentTarget` in `AxKit.Core/Consent.cs`.
  A custom shell has no address for its terms: its notice says so.
  The file is plain data (AX-5.6): an agreement it holds counts, whoever wrote it, and one taken out of
  it is asked again.
- AX-11.5a **A yes to a thing inside an app**. A yes the
  user gives to a thing one app asks about is an agreement in the same `consent.json`, through `Consent`, beside the
  agreements of AX-11.5, never a member or a file of the app's own. The kinds, each with its one target:
  - axChatCloud: "Claude Code in the folder <full path>", the stream's trust question (docs/axChatCloud/stream-mode.md
    SM-7.1; `FolderTrust`).
  - axList: "an action of a list, <the first 8 letters of its mark>", with the whole mark (the SHA-256 of the list's
    folder and the action's whole text) as its mark (docs/axList/SPEC.md TK-7a.3; `ListActions.Accepted`, `ListActions.Accept`). While axList is open on a list, its own About, Licence names the accepted actions of that list ("the action <name> of the list <list>") in place of that target, worked out as About opens by matching the marks (`AxKitForm.AgreementWords`, `ListActions.WordsByMark`) and never stored; every other line and every other window says the target.
  - AI help: "the files of Claude's working folder, <full path of the folder>", one agreement for the folder, its mark
    one SHA-256 over every obeyed file's path and content hash in the ordinal order of the paths (docs/axKit/ai-help.md
    AH-7.8; `AiFolderCheck.Mark`, `AiFolderCheck.NotAccepted`, `AiFolderCheck.Accept`). Any of them changed, added or
    removed gives another mark, and the question is asked again (one agreement a file would freeze the window for
    seconds at a few hundred files and push the other agreements out of the file).
    The yes is one write, off the window's thread. After it, beside the consent file, a snapshot of what the yes
    covered, each file's path and hash (`ai-folder-files.json`, `AiFolderCheck.Remember`): it is no trust store and decides nothing, the decision never reads it, and the notice believes it
    only while the mark made of its own entries is the agreement's mark; then it names only what is new, changed and
    gone since the yes (`AiFolderCheck.Compare`), and otherwise every file with one sentence of which case it is. A
    snapshot file that holds no JSON object or names a member twice is moved aside whole to `ai-folder-files.json.bad` at the next yes and
    written fresh (AX-5.7, the one exception). No window takes this agreement back, so no snapshot entry is removed with one.
  The record has one member for it, `mark` (written only when there is one): an agreement with a mark counts only
  for the same mark, so a changed file or a changed action is asked about again, and a
  new yes for the same target replaces the old one. Every decision reads the file fresh at the moment it decides,
  and the window keeps no copy (axChatCloud off the window's thread, axChatCloud also after the choice of a
  conversation to resume; axList and AI help on it, as every agreement of AX-11.5 is read, a small local file). A write of the file is made
  off the window's thread, the reminder of AX-11.4, the reports' consent and an update's acceptance included: a
  write waits for a file another window holds, and that wait is the pool's; the reminder's agreement counts for
  the window at once, the reports' sending goes on when its write has come back, and an update's acceptance is
  written as the install's first step, under its progress notice. One write stays on the thread, named with its
  reason in `ConsentOffThreadTests`, which holds the rest: axHelp's trust of Claude's working folder, once, right
  before the conversation's window starts and reads it. A take-back (axChatCloud's Forget
  this folder's trust) is `Consent.Withdraw`. A yes the file did not take is said ("Your yes could not be remembered:
  the consent file could not be written. It counts this once, and you are asked again next time.", `Consent.NotKept`;
  axChatCloud a system line, axList a notice, AI help only its log, since its window is hidden then)
  and counts for the one start or run it was given for; a take-back the file did not take is said as not done. The
  file keeps its newest 1000 agreements with a mark, the oldest with a mark going first (`Consent.MaxItems`); an
  agreement without one (an access layer's first connection, an update's terms, the reports, a folder for Claude
  Code) is never counted nor pushed out. Each
  agreement is read alone: one that does not read (a date made a word) is asked again and left out at the next
  write, and every other counts and is kept. The list holds folder, repository and file paths, so it is not
  for axKit Tools: About, Licence is withheld from them (`CommandPalette.NeverForAxKitTools`), and while its notice is
  open (`Notice.NotForAxKitTools`) the state and a run's answer give its title alone, the text answer gives nothing, and
  what the window says then is not kept for `axkit_window_said` (docs/axKit/mcp.md MC-6.5). A question to Claude about
  the window (AH-6.2) and a report (RP-4.2) never hold it: they carry a notice's title alone.
  An older settings file's member (axChatCloud's `trustedFolders`, axList's
  `acceptedActionKeys`) and an older list of `ai-folder-files.json` are passed over: they count
  for nothing, and no yes is carried over (each is asked once more); the file of that name holds AI help's snapshot,
  which decides nothing, and an old list in it is believed by no notice, since no
  agreement's mark is made of it. Left where they are, as the user's own lists or
  settings and not a yes to a question: axFile's Open with programs, AI help's folders in `ai-help.json` and the two
  switches of axKit Tools in `mcp.json`.
- AX-11.6 **Reminders at sign-in.** One line says whose account it is, without a check box: axChatCloud, on sending
  `/login`: "You are signing in to Anthropic through Claude Code; the account and its terms are between you and
  Anthropic", spoken after "Sent" and kept as a system line; over Claude Code's stream the same words begin the
  question to sign in, before anything is run (docs/axChatCloud/stream-mode.md SM-6.2).
- AX-11.7 **Updates.** The update notice (AX-3.1) says first: "A reminder: installing means you accept axKit
  <version>'s licence and NOTICE.md, linked in the notes below". Its first
  two buttons read **I accept all terms, install and restart** and **I accept all terms, install and close**;
  Open release page and Later stay, and Later is Enter's answer (AX-3.1, the decision of 2026-12-22). The acceptance is kept in `consent.json` with the version and the date. Every
  release's notes carry the same sentence with the links to that tag's `LICENSE` and `NOTICE.md` (`release.yml`,
  before the code signing policy line), so the update notice shows them too.
- AX-11.8 **About.** About, Version lists the apps in the two kinds ("Standalone apps, which need only Windows: axFile,
  … Access layers, which only show and pass on the work of a program you install, under its maker's terms: axChatCloud
  for Claude Code, …"). About, Licence (AX-9.9) is `NOTICE.md` followed by "What you have agreed to on this computer",
  one line each ("axChatCloud, Claude Code, 29 October 2026, axKit 4.0.0"; "Update to axKit 4.0.0, 29 October 2026";
  and the yeses of AX-11.5a, such as "axChatCloud, Claude Code in the folder C:\Projects\notes, 2 December 2026, axKit
  5.10.0", "axList, an action of a list, 1a2b3c4d, …" and "AI
  help, the files of Claude's working folder, C:\Projects\Claude, …"),
  "Nothing yet." when empty (an agreement kept under a name no app has now counts for nothing and is not listed), and what deleting the file forgets, in one sentence: "Deleting consent.json in <the
  settings folder> forgets every agreement at once: each program's first connection, each update's terms, the
  reports, the folders and repositories you trusted, the actions of your lists and the files of Claude's working
  folder, so that each is asked again." No menu of its own, to keep the controls few; About lists, the one take-back inside a window is
  axChatCloud's Forget this folder's trust, and every other agreement goes by the file. About, Licence is never offered
  to axKit Tools, nor its text given to them (AX-11.5a).
- AX-11.10 **The framing** (2026-10-31, the user's decision): axKit is presented as the tools its maker uses every day
  as a blind scientist, shared in case they help others, and never as a product or a service: no customers, no
  support, no warranty. The texts the user meets (the consent reminder, the update notice, F1's access layer line, the
  installer, the README, the guides, `NOTICE.md` outside the licence's own terms) are worded as plain reminders, to
  the maker as the main user and to anyone else using the tools, not as a vendor's legal notices. The licence and its
  section 7 terms keep their full words, since the licence needs them.
- AX-11.9 **Tests.** The access layers are the last group and carry the keyword (`DispatchTests`); window titles are
  made by AX-9.6's rule, what is open, the app's name alone, the path, and read back to their app, a name with a
  comma in it included (`AxKitWindowsTests`); a closed item's title follows the same rule (`RecentlyClosedTests`); `Consent` records, reads, withdraws and takes a damaged file as nothing
  agreed, holds an agreement with a mark to that mark and keeps the newest agreements to its bound (`ConsentTests`);
  each kind of AX-11.5a: an agreement written is found by a second reader, a withdrawn one is not, and an old file's
  member neither trusts nor is written again (`TrustedFoldersOfOldSettingsTests`, `ActionKeysTests`,
  `AiFolderCheckTests`); every program Install it now offers has its
  consent target with an address (`ConsentTests`).
- AX-11.11 **How an access layer meets the network.** An access layer starts its program as a child
  process of the window (the shells in a ConPTY pseudo console, Claude Code and `keepassxc-cli.exe` as
  processes with their standard streams on pipes) and talks to it over that pseudo console or those pipes, on the
  computer, never over the network. The program's network use is its own, as from a terminal: Claude Code talks to
  Anthropic's service and checks for its own updates; a shell's commands reach what they reach; KeePassXC's tool has no network feature. axKit does not see, record or change that
  traffic; it reads what the program prints and passes on what the user types. axKit's own code makes network requests
  in four places, and this is the one list of them (G6 and B-15 cite it; axList is local only, docs/axKit/reports.md
  RP-7). Decided 2026-12-31, not built: axNetwork is the one door, and the canon's "What moves by rule 1" says which
  of the four moves where; this list is rewritten in the commit that moves each. As built:
  - The first, over HTTPS to GitHub: the updater (AX-3), the update check, a setting that can be off, and the
    download the user chooses, which the updater takes only from this repository's release address.
  - The second, over HTTPS to GitHub: the report sender (AX-12, docs/axKit/reports.md RP-6), which posts a report the
    user sends (F4), saved on the user's computer first and encrypted there for the maintainer's key before it goes
    (AX-12.3a), as an issue of the private reports repository, only on the user's Send, and so contacts two
    addresses of GitHub: first the block list's file in the public repository `KyleKeane/AxKit-blocklist`
    (`raw.githubusercontent.com`; a read without a token that sends nothing of the user's but the request, at most
    once a day), then the API that takes the sealed report (`api.github.com`). For these two a network failure is
    never more than a missing update or a report that waits for the next.
  - The third: axChatLocal (docs/axChatLocal/SPEC.md CH-7), an access layer over language model servers
    whose one program is llama.cpp's server, started at the user's command (CH-10; beside it Windows PowerShell with
    administrator rights for the one command of its firewall rule, only at the user's Add the rule now, Windows asking
    the user first as its own settings have it, never in a window of a test run, CH-10.6): to the chat server whose
    address the user typed on a connection's page, on this computer or the local network alone, and to no other,
    nothing before the user's Connect or the opening of a saved connection and nothing while the window is idle: on
    connecting one `GET <address>/v1/models`, and for each
    message the user sends one `POST <address>/v1/chat/completions` with the conversation of that window, the reply
    read as it comes; only to an address of this computer or the local network (the ranges of CH-7.2,
    a name only while every address it resolves to is in them, asked again as each connection is made; every other
    address refused before anything is sent), over plain http to this computer's loopback alone and https to every
    other server (plain http to the network refused the same way), a certificate by Windows' own verdict, with
    no proxy, no redirect followed (`AxKitHttp.ForChat`, one client a window), the user's key sent only there as
    `Authorization: Bearer` and kept with DPAPI for the Windows account alone (CH-7.3). With a server on the same
    computer it keeps its full utility with the network off.
  - The fourth: axChatLocal's download of the model (docs/axChatLocal/SPEC.md CH-10.4a): one file pinned by its
    length and SHA-256, over HTTPS from huggingface.co and the Hugging Face hosts its redirects name (hf.co and the
    names under either), every other host refused, only when the user presses Download the model on its page and
    says yes to its question, through `AxKitHttp`'s download client, which follows no redirect by itself, keeps no
    cookie, sends no credentials, uses no proxy and reads no environment variable; the file is kept only when it
    matches the pinned length and SHA-256. The model can as well be put into the folder by hand, so nothing of
    axChatLocal needs the network after it.

  Nothing else in the code makes a network request or
  listens for one, and the remaining addresses in the code are the Help menus' links, opened in the browser, and the
  installers' (AX-2.9: winget from its own source, Anthropic's installer script). `PRIVACY.md`, `README.md`,
  `docs/axKit/README.md` and `SECURITY.md` say this in these terms, and a change here changes them in the same commit;
  `docs/axKit/outside-calls.md` lists every such call in the code, written from the sources (B-17).
  axChatCloud runs Claude Code as one process over pipes, with no window of its own (docs/axChatCloud/stream-mode.md),
  with the user's environment but for the variables whose names begin with CLAUDE, of which `CLAUDE_CONFIG_DIR`
  alone is kept; every Claude Code axKit starts gets that environment, AI help's question and Add axKit to Claude
  Code too (`ClaudeCodeProgram.ChildEnvironment`). Beside it axChatCloud runs `claude auth status` before each start and `claude auth login` at the
  user's choice, in the user's home folder, and reads their exit code alone; Claude Code may contact Anthropic in
  both. That Claude Code asks each of its questions (a tool call that needs the user's word, a question of Claude's
  own) on its stream itself (`--permission-prompt-tool stdio`), and the window writes the user's answer on its input;
  a question the window cannot read is answered no. axChatCloud reads the session files Claude Code keeps, in memory only, to
  show a conversation's earlier messages and to list a folder's conversations, and at every start it looks at the
  names and dates of the folder's session files to find the newest (SM-8). A program start and its pipes on the
  computer, no network contact of axKit's own; axKit listens on no port, also not on this computer
  (docs/axKit/mcp.md section 1). The four documents named above say it.

- AX-11.12 **What an AI wrote or asks for says so (2026-11-13, the user's decision).** Wherever a window shows text an
  AI wrote for the user to act on, or lets something an AI asked for happen, it says in plain words who wrote it, that
  it can be wrong, that axKit checked nothing of it, and that acting on it is the user's own choice. The words are one
  class, `AxKit.Core/AiCaution`, so that every window uses the same ones. Code and commands get the most care: the
  caution is the first thing in their explanation and part of the question's name, heard every time it is read; it
  says that a command may be offered because the AI's own permission or safety checks refused it, to run it with
  care, to read every detail first and not to run what is not understood; running is never the answer a list starts
  on or a notice's default, save the grave alert of AX-11.20 (decided on 2026-12-24 and not built), which starts on
  allow and is answered only by a gesture of its own, the one exception, written here and into root rule 11 at the
  maintainer's yes of 2026-12-25 on the root notes; the caution also stands beside Run commands and its box when the
  user turns them on, and on the role Delegate, and comes first in every confirmation and every question of Run
  commands (decided on 2026-12-25 and not built, `docs/axKit/plan.md` statement 80); the AI's own words about its
  command are labelled as the AI's; and
  the command itself is
  shown with no character hidden, every joiner, selector and space that is not the plain one written out as its code
  (`DisplayText.VisibleCommand`, AX-6.4, "No hidden character in a command, ever": an emoji's joiner between two
  "&gt;" would hide that an append is a truncation), and every combining mark on anything but
  a letter written out too (a mark on "&gt;" would do the same). Where it stands:
  an AI assistant's run of a window's command through axKit Tools (MC-7.3: an automation request, the kind of every list that offers to run something for the user, the maintainer's word of 2026-12-20; asked through a list that starts on Explain, its name starting "Automation request: " after the user's word, "Attention" (AX-9.1), never "Permission request", and holding "Asked by
  Claude, an AI: read the explanation before you allow it", its explanation starting with "Read this first", which says that axKit has checked none of the request and that an AI can ask axKit to run a command because its own permission or safety checks refused it, and showing the text the command is run with whole, MC-7.9; while axTerminal's screen view hides the question's place, the request is held and said once with that same name, and its question, shown later, says after the caution when it was asked, `docs/axTerminal/SPEC.md` AT-9.11); AI help's answers ("Claude says" ends with who wrote it and that it can be wrong; `docs/axKit/ai-help.md`
  AH-3.1); the question that turns on an app's read for axKit Tools ("Let axKit Tools read axCalc?"), which says that any program of this Windows account can then read that app's windows, an AI assistant among them, that the switch is the permission, and that what an AI assistant does with what it reads is under its maker's terms (MC-6.1, MC-6.4); a tool call Claude asks leave for in an
  axChatCloud window fed by Claude Code's stream (`docs/axChatCloud/stream-mode.md` SM-7.4, SM-7.6: the question
  names who asks and for what, "Asked by Claude, an AI: read the explanation before you allow it" is its text, heard
  every time; the list starts on No; and its explanation, everything Claude asks to do, begins with
  `AiCaution.ToolCall`: who asks, that it can be wrong, that axKit checked none of it, to read all of it and not to
  allow what is not understood, and that allowing it is the user's own act; where answer 4 is Claude Code's own
  lasting yes, the explanation, after the caution, says in one plain sentence how far that yes reaches, or that axKit
  cannot tell and Claude may ask again (`LastingReach`, SM-7.4); where Claude Code offers no lasting yes of
  its own and answer 4 is the window's yes for the session, the question is extra sensitive, its title starting
  `AiCaution.ExtraSensitive` and its text holding `AiCaution.ExtraCare` after the caution, and each call that yes
  then allows is written into the conversation and, unless the user switched that off, said, `docs/axChatCloud/SPEC.md` FR-14.6); full permission in an
  axChatCloud window's folder (`docs/axChatCloud/SPEC.md` FR-14.7: an extra sensitive question first, No first and
  Enter and Escape no, its text `AiCaution.ExtraCare` and `AiCaution.FullPermission`: that every permission question
  Claude Code asks there is then answered yes unasked, that Claude, an AI, can be wrong and axKit checks none of it,
  that a hook's or a setting's question is answered yes too, and that giving it is the user's own act; each call it
  allows written into the conversation and said the same way, and a call that names a place in axKit's own folders
  still asked); an action of an axList list that runs a
  program or puts a command into axTerminal (`docs/axList/SPEC.md` TK-7a.1a, the maintainer's decision of 2026-11-21:
  who wrote an action in a list's file is not known, and it may be an AI, so the question's name ends "An AI may have
  written it: read the explanation before you run it" and its text begins with `AiCaution.Action`; Cancel is where
  Enter is); axHelp's offer to carry out the steps it gave (`docs/axKit/ai-help.md` AH-7.3b: Claude says
  `AiCaution.OfferToDo` with the offer, word for word, and runs nothing before the user's yes; each command then
  runs as MC-7 says, heard, an act asked first); a report an AI assistant drafted (`docs/axKit/mcp.md` MC-9.11:
  the form's text starts with `AiCaution.Drafted`, its words with who drafted them, and only the user's
  Send sends); an AI assistant's opening of an access layer, or of any app on a path (`docs/axKit/mcp.md` MC-6.5a;
  every access layer and every path, MC-7.0: the notice "Open axList?"
  begins with `AiCaution.OpenAsked`, then what opening does and where; on a path, with `AiCaution.OpenPathAsked`
  in its place, "Claude, an AI model, asks to open C:\work\notes.md in axDown.", and the caution's other sentences
  after it, who asks named again first in axKit's own words, never after the path alone (`AiCaution.OpenCautionFor`:
  "Claude can be wrong, and axKit has checked nothing of why it asks. ...", "The assistant can be wrong, ..."); No is
  first, the default and Escape,
  and only the user's Open opens); a program that connected to axKit Tools without a name is "an AI assistant that
  gave no name" (`AiCaution.Unnamed`, MC-6.6), said once in each of these texts, with a capital at a sentence's start,
  the caution's sentences adding no "an AI model" after it ("An AI assistant that gave no name asks to run a command of
  this window, ...", "Asked by an AI assistant: read the explanation before you allow it", "axKit does not know why
  the assistant asks"), and every clause of the caution stays; an AI assistant's run of a command marked open, or of any command with a path for its
  text (MC-7.0: asked as an act is, the question naming the text and the app it opens in); an AI assistant's run of a command that sends something on (MC-7.3a: the question names what it sends, the field's text with its count of lines, the key, the arguments, or for axClipboard's Paste the window that takes it and the clip, "It sends: ..." in the list's name and the explanation; every question about a tool's own run is the user's alone, with what it sends or without, no tool reads its words, and the recent actions keep it without what it sends; a command whose question cannot show what goes is never for the tools; and nothing at all is sent while the program in the window waits on its own question, axChatCloud's as it reads it, axTerminal's by the heuristic of its "Asks:"); Claude's plan for approval in an axChatCloud window fed
  by Claude Code's stream (`docs/axChatCloud/stream-mode.md` SM-7.7: the question's text begins with
  `AiCaution.PlanAsked`, who wrote the plan and that approving lets Claude carry it out, heard every time, then the
  plan; the list starts on "No, keep planning"; "Read the whole plan" opens it with `AiCaution.Plan` first: who wrote
  it, that it can be wrong, that axKit checked none of it, what manual approval and auto mode let happen, and that
  approving is the user's own act); axChatLocal's conversation with a language
  model (`docs/axChatLocal/SPEC.md` CH-6): every reply stands under the label `ai:`, the same for every model
  and server, and every connection to a model the conversation has no caution for, the conversation a new
  conversation starts, and the F1 text, give `AiCaution.Replies` (CH-6.1; every connection and new conversation,
  so that a saved conversation always carries it): who writes the replies,
  that they can be wrong, that axKit checked none of them, that axChatLocal runs nothing a reply holds, and that acting on
  one is the user's own choice; a tool call a model asks for is shown as a line and never carried out (CH-D6). No tool of axKit Tools offers the user a command to run
  (`docs/axKit/mcp.md` MC-9). axChatCloud's conversation itself is Claude
  Code's own output, shown as it comes, under the access layer's consent (AX-11.4). These are reminders in plain
  words, as the consent notices are (AX-11.10), not legal advice. A new feature of this kind brings its caution in
  the same commit, in these terms, and a line here.
- AX-11.13 **What axKit defends against (2026-12-02, the maintainer's decision).** axKit does not defend against code
  already running as the user: such code reads what the user reads. axKit keeps secrets from other accounts (DPAPI),
  from the network, and from its own logs, reports and axKit Tools. Windows holds the rest: the firewall, BitLocker, the
  account's boundary. Every review judges by this sentence. What follows from it: **the account's
  boundary is held at every pipe of axKit's own, with no secret** (a pipe is made for this account alone and is
  connected to only when this account owns it and it is not below Medium integrity, `AxKit.Core/UserPipe`;
  `docs/axKit/mcp.md` MC-6.3): another Windows account, a program in an AppContainer and a program below Medium
  integrity (a sandboxed one) are kept out; any other program of this account is not. And **axKit does
  not prove itself to itself**: no program-file check stands between its own processes (the hand-over between
  windows), no client of axKit Tools is paired (the two switches are the permission, MC-6.4), and what waits in the
  reports folder is sent (`docs/axKit/reports.md` RP-6.9). One thing joined this on 2026-12-25, decided and not
  built: **the protected store** (AX-11.25), in which what a protected app keeps, and a database of an ordinary
  app that the user encrypts, rests sealed under the master
  password. It holds against the drive, a backup, a sync and any program that reads or writes files while the
  database is locked (DPAPI keeps a file from other accounts, and any program running as the user reads it); it does
  not hold against code running as the user that reads axKit's memory while a database is unlocked, where the key
  stays for the session. That only axHelp reads an unlocked database is a rule of axKit's code and
  the handshake, not cryptography: it holds against an agent that works through file tools and axKit Tools, and
  not against code running as the user. It takes back
  the rule of 2026-12-02 that axKit does not encrypt its own data (`docs/axKit/road-to-6.md`, section 4,
  decision 8). "axKit does not prove itself to itself" has one exception, decided on 2026-12-24 and not
  built, which tells askers apart and is no defence against code running as the user: the handshake by which a
  window knows axHelp, a workflow's run, axInbox and an axKit window that asks axSettings from every other program (AX-11.17; its protocol decided on 2026-12-25):
  a fresh key for each connection, made by the window and put into the process Windows names at the other end of
  the pipe, which must run the same program file as the window's own, proved by challenge and answer both ways, the
  request sealed under it, and from layer c the background process's run key as a second key; code running as the
  user that reads axKit's memory passes it, which is accepted. Until
  it is built there is none. The one there was before, the relay of
  Claude Code's questions checking its window's process (the maintainer's decision of 2026-12-13), went with the
  relay on 2026-12-16, when axChatCloud's questions moved onto Claude Code's own stream
  (`docs/axChatCloud/stream-mode.md` SM-7.3), where no pipe of axKit's own carries them. The program file is still
  asked where it says which copy of axKit a window or a process is (a background app's second start, AX-1.9), which
  is no defence.
- AX-11.14 **Left out of pictures of the screen (2026-12-14, the maintainer's answer: "axpass and axclip should be
  blanked. axchatlocal can be left visible").** The windows of axPass and axClipboard ask Windows to leave them out of every
  picture of the screen (`SetWindowDisplayAffinity` with `WDA_EXCLUDEFROMCAPTURE`; Windows before version 2004 takes
  it as `WDA_MONITOR`, and the code asks `WDA_MONITOR` again only where Windows refuses the first): in a screenshot,
  screen sharing and a recording of the screen the window's own surface is not there, and the picture shows what lies
  behind it (a black area where `WDA_MONITOR` holds), and so does anything else that reads the picture: Windows
  Magnifier's lens and docked views, SuperNova, NVDA's text recognition (NVDA+R); whether Magnifier's full-screen
  view shows the window is not known. What stays in the pictures: the window's title outside it, on the taskbar, in
  Alt+Tab and in Task View (axPass's names the database, its path and the open group); the drop-downs of the menu
  bar, the context menus and the Windows dialogs (the file pickers) of these windows, each a window of its own; and a
  program that shows NVDA's words, such as NVDA's Speech Viewer, which shows what is spoken. NVDA reads the windows
  as before, through accessibility. It is set as the window's handle is made, before anything else there, and again
  for a handle made afresh; the automation channel's `state` says what Windows reports (`leftOutOfPictures`,
  `GetWindowDisplayAffinity`), and Copy diagnostics says it in every window. Where Windows refuses both, the window
  opens as it is, the log has one line with Windows' error code, and the window says once at its opening: "This
  window can be seen in pictures of the screen: Windows refused to leave it out". One declaration decides it: the
  window base's `LeftOutOfScreenPictures` follows the app's sensitivity (`Dispatch.App.Sensitive`, `mcp.md` MC-4.6),
  and axChatLocal's window alone says otherwise; every other app's window stays in the pictures. No setting turns it
  on or off (`PrivateWindowsTests`). Decided and not built: it
  is one rule for the kind, and the window of every protected app is left out, axAI's among them (canon rule 11;
  AX-11.25); axTemplate's are left out from its join into axVault. And for the picture axHelp takes (AX-8.11) a window of
  axKit's makes its own, with what it holds as private covered before axHelp gets it, and a protected app gives none (the
  maintainer, 2027-01-01). A window of another program cannot do that: axHelp takes it as it is, and it stays on this
  computer. Like every protection here it is not one against code running as the user
  (AX-11.13), which reads the windows through accessibility as NVDA does.
- AX-11.14a **Left out of a crash report** (security rules SR-85 and SR-124; the data audit of 2026-12-25, finding
  D-5). Every app that holds a secret in memory asks Windows to leave its memory out of a crash report (`WerSetFlags`
  with `WER_FAULT_REPORTING_FLAG_NOHEAP`), so that a crash report Windows keeps on the disk or sends to Microsoft
  carries no password, key or private text the process held. The apps: every sensitive app
  (`Dispatch.App.Sensitive`: axClipboard, axPass, axChatLocal), and every other app that states the secret it holds in
  memory (`Dispatch.App.SecretInMemory`: axList, the approval passphrase and key while a report is signed and a
  list action's hidden field; axMCP, the values of an MCP server's environment variables and its command line,
  which can be tokens; axTerminal, a passphrase or token sent without recording, AT-3.4, and a shell's own command
  line). axList, axMCP and axTerminal are the assistant's addition to the audit's list, the maintainer's to refuse;
  axChatCloud, axHelp and axTemplate are left out, since what they hold is what the user typed for an AI or his own
  text, not a secret. One shared piece asks (`AxKit.Core/CrashReport`, moved unchanged from axPass), as the first statement of
  each such app's `Run`, before `AppHost.Run` sets up the log, the settings or the window; nothing else calls it
  (`PassWindowTests` for axPass and the piece, `CrashReportTests` for the others and the list). What `Program` does
  before it calls the app's `Run` (choosing the app from the command line) holds no secret. A crash of those apps is
  reported to Windows without its memory, so it is harder to diagnose. It is not a defence
  against code running as the user (AX-11.13), which reads a process's memory while it runs.
- AX-11.15 **The forms of a first start** (plan.md phase 2, point 11; the maintainer's word of 2026-12-21, "build the
  consent and we will fix things later", with the limits: no two forms joined where a yes allows different things, no
  form that starts on yes, no agreement asked again or taken for more than it said, AX-11.12's caution never part of a
  remembered yes, nothing asked per folder made per bundle). The count of 2026-12-21, from the code and the window
  scripts that start each app on a fresh profile (the run's own folders, `AppPaths.RunMark`): a person who starts every
  app once meets five forms, the same five before and after this section, since each guards a different thing at its
  first use: axChatCloud's reminder and its folder's trust, axTerminal's reminder for its first shell, axPass's reminder
  before its first unlock (with a database), and axChatLocal's "A new connection". Every other form below comes only
  at the first use of what it guards. Each form, with its decision in its last words:
  - axChatCloud, Claude Code (AX-11.4, AX-11.5): at the first start of Claude Code, "Before axChatCloud connects to
    Claude Code", the box unchecked; a yes lets axChatCloud start Claude Code, a Not now leaves the window not
    connected and the next start asks again; `consent.json`, app "axChatCloud", once for the app (axHelp's conversation
    reads the same). Stays: its yes is the conversation's alone.
  - axChatCloud, the folder's trust (SM-7.1, AX-11.5a): before Claude Code's first start in a folder, "Start Claude Code
    in this folder?", Do not start the default; a yes lets Claude Code start there (a folder's settings can name
    programs), a no leaves nothing started and asks at the next start; `consent.json`, "Claude Code in the folder
    <path>", per folder. Stays, per folder.
  - axChatCloud, the sign-in (SM-6.2, AX-11.6): before a start while Claude Code is not signed in; Claude Code's own
    step, asked while it is not signed in, nothing kept by axKit. Stays.
  - axTerminal, each shell (AX-11.5, AT-1.6b): before a shell's first start, "Before axTerminal connects to <shell>",
    the box unchecked; a yes lets that shell start, a Not now leaves no shell; `consent.json`, app "axTerminal", per
    shell, and per command line with the line's mark. Stays: each shell is its own program.
  - axPass, KeePassXC (AX-11.5): before the first master password goes to KeePassXC and before New database; a yes
    lets the password go to KeePassXC's tool; `consent.json`, app "axPass". Stays: a sensitive app's own form.
  - axChatLocal, "A new connection" (CH-2.1): at a first start with nothing saved, the kind of connection, then its
    page; it connects to nothing by itself; `axChatLocal.json`. Stays: a sensitive app's own form, which allows
    nothing alone. Its caution (CH-6.1) is a line of the conversation, never a form and never remembered.
  - axMCP, each server (MP-2.1a, SR-80): at a server's first start, "Before axMCP starts <server>", the box unchecked,
    by the whole of what would run; `consent.json`, app "axMCP", per server and command line. Stays.
  - AI help (AH-1.2): at the first Shift+F1, "Before Claude helps in axKit", the box unchecked; a yes turns AI help on
    and lets it send what the window gathered to Claude Code with read-only tools; Not now leaves it off;
    `consent.json`, app "AI help", once for the bundle already. Stays: it allows other things than axChatCloud's yes.
  - AI help, the files of Claude's working folder (AH-7.8, HE-2.9, SR-61): before a start with files Claude Code would
    obey, Cancel the default; `consent.json` with the files' mark, per folder. Stays, per folder.
  - Add axKit to Claude Code (MC-6.8): before Claude Code's `claude mcp add` first runs, the reminder, the box
    unchecked; a yes lets axKit run Claude Code's own command that writes axKit Tools into Claude Code's list of
    servers for the user's account, a Not now adds nothing. Until 2026-12-21 it was asked in each window under the
    window's own app, the same thing asked again in every app, with the words of a connection to Claude Code. **Asked
    once for the bundle**: "Before axKit connects to Claude Code", with words of its own that say what it writes
    (`ConsentTarget.AddToClaudeCode`, whose program is still "Claude Code"): its first sentence, "A reminder: Claude
    Code is another maker's program, not part of axKit. This lets axKit run one command of Claude Code's own.", and
    its box, "I agree that axKit adds axKit Tools to Claude Code's list of servers for my account, and that following
    the terms of Claude Code is up to me", in place of an access layer's (`ConsentTarget.Opening`, `Box`; every other
    target keeps the access layer's words). It is kept under the app "axKit" (`Consent.BundleApp`), and it counts in
    every window (`Consent.AddToClaudeCodeAgreed`). An agreement for Claude Code kept under a window's own app counts in
    that window alone, as it did before: one an earlier version's Add kept there, axChatCloud's own connection in
    axChatCloud's window, and Install it now's of Claude Code in axChatCloud's window, which is that connection's
    (below). The leftover, said plainly: a yes for Claude Code that an earlier version kept under a window's own app
    (the connection in axChatCloud, or AI help's install before 2026-12-21) still counts in that window for what that
    window does with Claude Code, Add included, since a kept yes holds the app and the program and not the words it
    was given to; nothing already agreed is asked again. The bundle's yes is never taken for an app's own connection
    or for AI help's.
  - Install it now (AX-2.9): before an installer runs, "Before <app> installs <program>", the box unchecked; its yes
    counts for that app's first connection to the program, under the app's own key (axChatCloud: Claude Code; axPass:
    KeePassXC; axTerminal: the shell; axChatLocal: llama.cpp). AI help's Install Claude Code now, which every window
    offers, is the exception: titled "Before AI help installs Claude Code", in AI help's words, and kept under "AI
    help", so that its yes is AI help's alone and never the window's own connection or Add axKit to Claude Code's. Stays.
  - The reports (RP-6.6): before the first report goes, its check box; `consent.json`, app "axKit". Stays.
  - axList, an action of a list (TK-7a.3, SR-62): before an action's first run and after any change to it, Cancel the
    default; `consent.json` with the action's mark. Stays.
  Not forms of a first start, so not in the count: the update notice (AX-3.1, AX-11.7), asked for each release while
  one is offered; the question that turns an app's read of axKit Tools on (MC-6.1), asked each time its switch is
  turned on, whose default is Turn on only, since the default never does the larger thing (Turn on and add to Claude
  Code also runs Claude Code and writes its entry: a button of its own); the notices of a settings file that did not
  read (AX-5.3). A Not now or a no is never written: nothing
  was agreed, so what it guards asks again at its next use, as each section above says. Held by
  `FirstStartFormsTests` (a fresh profile agrees to nothing; the bundle's yes and the earlier yeses from consent files)
  and `RefusingDefaultTests` (the reminder's default goes on only with its box checked; the trust questions' default
  is no; Add asks once under the bundle's app with its own words; AI help's install keeps its yes under "AI help";
  the read question's default adds nothing to Claude Code).

#### What programs may do in a window (decided 2026-12-23 and 2026-12-24, not built)

AX-11.16 to AX-11.29 are the specification of the permissions as the maintainer decided them on 2026-12-23,
reshaped them on 2026-12-24 and settled them in the security sitting of that afternoon, after the whole design had
been reviewed for security a second time, and in his answers of the same day on the readings the editor of that
sitting had made beyond his words (`docs/axKit/plan.md`, "The permissions, decided 2026-12-23 and reshaped
2026-12-24", where they were first written as numbered statements; a number in brackets here is the plan's
statement). These sections are the one source of those decisions since 2026-12-29: the plan keeps each statement's
number, with one line that points here, and keeps whole only the statements these sections do not carry in full
(48a, 74a, 75, 76a, 78, 79 and 89). **Nothing of them is
built.** Until each part is built, what is built stands as it is written: the door of each standard app with its two
switches, read and control (`docs/axKit/mcp.md` MC-6.1, MC-7.2), a sensitive window's door in its Session menu
(MC-4.6), the gate and the questions of MC-7.0 and MC-7.3, the window's title (AX-9.6), and the rules of the security
record that hold them (`docs/axKit/security.md`). Each section below says what it takes the place of; AX-11.29 says
the order of the build. Two mechanisms are decided here and still to be designed, each reviewed by the maintainer
before it is built (the handshake was reviewed on 2026-12-25, and its protocol is decided: AX-11.17): how
a proved axHelp asks for a change of a permission, and requests that Ask be turned on (AX-11.18, AX-11.21), and the
protected store with its unlock (AX-11.25). The
grave alert's charging sound and the sound of leaving it are chosen (AX-11.20).

**Agency**, in the maintainer's words of 2026-12-23: a program has agency when it can take an action whose consequences
cannot be undone, or one that acts directly on another program.

- AX-11.16 **What the permissions judge** (1 to 4). **The principle** (the maintainer, 2027-01-01): axKit manages its own
  windows and apps, not the programs behind them. What the user gave Claude Code, a local model or any other program
  outside axKit, a connection to axKit Tools among it, is the user's choice: axKit neither blocks it nor changes it.
  Closed in an AI's entry in axAI says only what axAI itself hands over. Every window protects itself by its own
  permissions, whoever asks. The permissions say only what a program may do in a window. The
  user's own keys, menus, command palette and forms are never judged by them. At every outside door there is one
  kind of actor, a program: a script and an AI program are the same thing and get the same questions, and no outside
  door carries an answer given beforehand (such an answer belongs only to a workflow whose content the user agreed
  to, by its consent and its lock, AX-11.27, and, for the question a command itself raises, to a proved axHelp as
  well: each over the trusted path alone, the handshake of AX-11.17 and for a workflow its lock, never a plain
  script and never an AI, and that path is the one policy for every exception of this kind; the maintainer's
  answer of 2026-12-25, `docs/axKit/plan.md`, "The API's reach, his answers of 2026-12-25"). The permissions hold against a program that reaches axKit only through axKit Tools or its API; both, and
  the API's command line, reach a window only through its pipe (`AxKit.Core/UserPipe`), and axKit opens no listening
  port; not against a program that runs as the user with leave to write files, run a shell or send keys (AX-11.13),
  and the consent screens say so, and that a program running as the user can read any window. Every request names one
  window, and that window holds its own permissions: no request is for all windows, and the tools that name no window
  are judged as AX-11.28 says. A window's session ends when the window closes, when its process ends, and at the
  Session menu's new session or restart. What is given for a session, its permissions and every answer of an alert,
  is held in the window's memory and never written; no restore of a window brings it back. When it ends is a setting
  of each app, kept in the settings store of layer d and changed by the user's hands alone, and its default is the
  most secure value (the maintainer's answer of 2026-12-24: "make this a user setting for each app. have the
  default be the most secure option"): what was given for a session ends as well when Windows locks, when the
  computer sleeps, when the
  user signs out or switches user, when a remote session ends, and when a hotkey window is put away (the list of
  SR-4, for every window; a remote session's end is in the default at the maintainer's answer of 2026-12-24, its
  cost heard: for a user who works over a remote session, each disconnect ends what was given for the session);
  what is stored for an app stays. The setting offers these values (his answer of 2026-12-31, decided and not built):
  when the window closes, the default and the most secure; when the app's last window closes; when he signs out of
  Windows; and also after 5, 15 or 60 minutes, whichever comes first. Until the store exists the default holds
  everywhere. A permission given for a time or until sign-out ends as well when Windows locks, when the computer sleeps,
  at a switch of user and when a remote session ends (the maintainer's later answer of the same day, "Yes, it ends"). The
  value "when the app's last window closes" ends at those moments too, by the same rule: an app's own setting can only end
  it earlier, never carry it past them. Where what was given is held
  once it outlives its window is open (AX-11.29).
  A minimized window keeps its session and answers nothing
  while it is not shown (SR-110). A window opened from another inherits nothing of the first one's session.
- AX-11.17 **The askers** (5 to 10a). There are two askers until the handshake below is built and tested: **the
  user's hands**, and **a program**. A program is every other asker: axHelp, and an outside program through axKit
  Tools, the API or the API's command line
  (`docs/axKit/api.md`). All are judged alike, by the window's permissions and their boxes and past them by the alert
  (AX-11.19). The handshake adds two **proved askers**, axHelp and a workflow's run (AX-11.27),
  each known by its proof alone and never by a name; a caller without the proof is a program. It proves a third
  role as well, axInbox (decided, not built),
  which is no asker of a program's: it carries the answer the user's own key gave there to the window that
  asked, and asks no window to do anything else (AX-11.21, AX-11.24). And a fourth, an axKit window (decided, not
  built): any axKit window, proved, may ask axSettings one thing, whether
  this exact kept command line is approved, and gets yes or no (AX-11.21). So the roles are four, axHelp, a run,
  the inbox and an axKit window, each with a closed list of what it may ask; the inbox's list is built and tested
  at the gate in layer b, and its window in layer c, after the run key, so that every answer it carries ships at
  once under both keys ("a third proved role of the handshake, all at once"). The table of trust
  (`docs/axKit/trust.json`) lists the four with the acts kept for each. The record of a call's origin (the door,
  the proved role, the path and the consent, from which the asker is worked out and which no request states) and
  the closed list of a call's outcomes are tables of layer a, decided that night and not built
  (`docs/axKit/plan.md`, "The designs owed before layer a"). The test door was decided with them (his
  answer of the same night, on the analysis he asked for) and its first half is built (2026-12-26): a test run that
  is counted as the user's hands exists only in a Test build, decided when the program is compiled; every reading
  of a window script's switch is compiled into that build alone and into no other (`docs/axKit/test-build.json`,
  his answer of 2026-12-26); the tests and the window scripts play that build, and three checks prove that the
  shipped Release has none of it (`NoTestDoorTests` on the code, the projects and the scripts; the marker search
  of `publish.ps1` before every pack; and `NoTestDoorTests`' fact that `publish.ps1` and `release.ps1` name no
  configuration but Release). Not yet built: the shipped window itself refuses
  the automation channel in a protected window, and in a run whose settings folder is not a run's own. The
  channel itself ships, for axWorkflow's runs. A workflow's run asks
  a window it did not start only where the workflow is locked: a workflow that is not locked does not run
  (AX-11.27; the maintainer's answers of 2026-12-24, "Unlocked
  acts in none", and of 2027-01-01), so until the lock is built no workflow acts there. The list is closed and
  the same for every permission, every confirmation and every rule of what no program does. Every rule,
  and every row of the table of capabilities (`docs/axKit/capabilities.json`), records for whom it allows and for
  whom it blocks, by asker, and the table names each action that can end one of axKit's own processes or the screen
  reader. An exception is named data: one row, with the proved asker, the window or the action it concerns and its
  reason, each added alone at the maintainer's word. Only a proved asker has exceptions, and a row works only once
  the handshake is built and tested: until then the list is empty in the code.
  - The user's hands are never limited by a permission, a box, a confirmation or a rule of what no program does; the
    forms are his. They need no exceptions.
  - A program has no exceptions.
  - An asker is known by the door a request came through and by the handshake's proof, never by anything the request
    carries: a name, a field, an argument, a file or the program's own word. Every request on a pipe of axKit Tools,
    on the API or on its command line is a program's, whatever it calls itself. The name a client gives is its own
    word (`docs/axKit/mcp.md` MC-6.4): it is shown and logged after the kind axKit states ("a program, which calls
    itself ..."), and a name that is an asker's or an app of axKit's is never shown as that asker. The hand-over
    between axKit's own processes (`AppMessage`) is no door of the permissions and carries no asker (AX-11.13):
    nothing an exception allows is ever done on a hand-over's word. A test fails when a request from one of these
    doors is judged as another asker.
  - **The handshake** (10a; the maintainer's answer of 2026-12-24: "we should handle this through some secure
    handshake ... the project is opensource so cannot rely on secrets ... a salted and hashed key derived by some
    mechanism that knowing the protocol would not allow someone
    to fake"; its protocol decided by his answers of 2026-12-25 on the design written for his review). The window
    makes a fresh random key for each connection, and a connection carries one request. It asks Windows which
    process is at the other end of the pipe: that process must run the same program file as the window's own, and
    a copy of axKit anywhere else is a program. The window puts the key into that process and nowhere else: never
    on the pipe, in a file, a command line, an environment variable or a window message. The asker proves that it
    holds the key by challenge and answer, the key itself never sent, and the window proves the same key back, so
    that each end knows the other; the request and its answer then travel sealed under the key, and the key ends
    with the connection. Both must hold, Windows' word about the process and the proof of the key. From layer c a
    second key stands beside the first: the run key of the one background process, made at its start, held in
    memory only and handed only to the processes that process starts itself, by an inherited handle, so that a
    proof needs both keys (the maintainer's choice, "Per connection plus a run key", against the recommendation that
    the key of one connection stand alone; its implication, heard: from layer c every start goes through the
    background process, and a window or
    an axHelp that the background process did not start knows no one). A proof that fails is an ordinary
    program's request: the window says nothing of it, ever, and judges the request as any program's; axHelp tells
    the user in one sentence. It is built with the gate, in layer a, and read a second time in full: at layer a it
    is built and tested with the tests' own console programs and with the window scripts of the refusal, and the
    list of exceptions stays empty. It does not hold against code already running as the user that reads axKit's
    memory, which is accepted (AX-11.13, which gains the handshake as its one exception). The maintainer's answers
    name it three ways, the trusted path, the secure channel and once a protected path: they are this one
    handshake, and the table of trust writes it the secure channel. (The protected apps' path of AX-7.17 is
    another thing: the router's path for a protected app's events.)
  - **axHelp** is a program (the threat model of an on-device AI, 2026-12-03), and Ask off refuses it as it refuses
    every program, the one request of AX-11.18 apart. Until axHelp is local (phase 4), what its conversation's
    Claude Code asks through axKit Tools is
    an outside program's request; the exceptions are the local, proved axHelp's, and they are the axHelp app's alone:
    a window's own axHelp, a request form inside an app, acts in that window alone, strictly under its permissions,
    and has none (canon rule 4; decided 2026-12-31, not built). No axKit Tools, no MCP and no API reaches axHelp
    itself. Its rows, decided, each working only with the proof: it
    adds no MCP server and no other outside thing for now (the maintainer's words of 2026-12-25: "i think axhelp should not
    allow mcps or any other things to be added for now"; one path for parsers and
    outside things may come later, and their thought, no decision, is that what axHelp runs in axTerminal becomes
    the mechanism by which a command reaches an outside handler); it may ask for a change of a permission (AX-11.21), and where Ask is off it may request
    that the user turn Ask on (AX-11.18); and it reads an encrypted database only while it is unlocked and after
    the user's master password typed in axHelp itself (AX-11.25). A possible later row, designed and added at
    the maintainer's word: a protected path for ending one of axKit's own processes.
  - A workflow's run is known to a window of the user's by the handshake, never by a name, and what the user
    approved of it by its lock, which is the proved axWorkflow's word that the workflow rests in its encrypted
    database; the window verifies no signature (AX-11.27). It stays inside the permissions of the windows it acts in,
    locked or not, whoever started it (canon rule 4; the maintainer's answer of 2026-12-31, "Stay inside them"): it
    requests no permission and never that Ask be turned on, and the lock saves only repeated questions about what
    those permissions already allow. A workflow that is not locked does not run; only a
    locked workflow acts in the user's windows, under its consents. Until the handshake and the lock are built and
    tested, no workflow acts in a window its run did not
    start. One row stands for a locked run, with its proof and the privileges it needs: it may end one of
    axKit's own processes, or a running screen reader, each asked as a grave alert at every run (the maintainer,
    2026-12-24, and again on 2026-12-31 beside canon rule 4: "Keep it, asked every time"). No window's permission
    is about a process, so it is named here as the one exception.
- AX-11.18 **The seven permissions** (16 to 50). A window has seven permissions and no ladder among them: each is on
  or off by itself, and none turns another on. Where one is of little use without another, the dependency is written
  below and the form says it, without turning the other on. Every permission but Ask acts only while Ask is on. Some
  permissions have **boxes**: a consent given ahead for one kind of act, which then goes without a question;
  unticked, the program may still ask for that act, a question each time. The words under each box say that a tick is
  consent given ahead and not the only way the program gets the act, and they say its implications at the moment the
  user ticks it. Each box is placed at the role its full reach belongs to (AX-11.28) and may be ticked only in the
  scopes that role may be given in: Save without asking for the session or one app, Write
  without asking and Run without asking for the session alone (the maintainer's answer of 2026-12-24, "Yes, as
  read"). Where a box would open, in one app, a path to an act past its role's reach (a
  loss nothing brings back above all), that app's operation is a **named exclusion**, kept as data with its reason:
  the box never covers it, and it asks as a grave alert (AX-11.20). The boxes are kept by the maintainer's choice of
  2026-12-24 against the recommendation that nothing be approved ahead ("having to go find a window to approve a
  request is going to be confusing and not very secure because i will be disorientated possibly so i am thinking
  we should allow pre-consent with information about implications. but if there is the ability for one path to do
  destructive things that are not meant to be allowed at that tier then we need to bump that up to the next tier
  or add an exclusion for that particular operation in a particular app"); its implication,
  which the form says: an act a box covers happens before the user has heard a single request for it. The user sets
  the permissions in the **Permissions form**, one kind of form reached from three places, each inheriting from the
  one before: Permissions in the axKit menu (the defaults every window takes), Permissions in the Options menu (this
  app, across all sessions) and Permissions in the Session menu (this session alone, the **Session form**). The form
  has one heading, "Programs may", and under it a checkbox for each permission with its boxes under it; what he hears
  is the heading and the phrase. It is the inheritance of the settings store, the same as the font size's and the
  other settings' to be unified (`docs/axKit/plan.md`, phase 3, layer d), built in that layer after the protected
  store, since what it writes, the user's agreements and permission grants, rests in the encrypted record of
  axSettings (AX-11.25; decided, not
  built). Until then the two switches of today stay as they are, and past them only the alert gives a
  program more. The store fails closed (SR-1): a file that is missing is a fresh install; a permission or a role whose
  value is there and does not read is off at that scope and takes no wider value; a file that does not read leaves
  every permission off, Ask among them, and the window says so; a value at a scope the form does not offer, and any
  value for a protected app, is passed over and taken out at the next write. Where a permission may be set follows
  its reach: what stays inside the window and does not move the user (Ask, Read, Edit here), all three scopes; what
  moves him or leaves the window for another axKit window or a file (Move my focus, Send to my apps), and a change of
  settings, the session or one app, never as axKit's default; what reaches a program that is not axKit (Run
  commands), the session alone, held in the window's memory and never stored. Beside these scopes a permission may be
  given for a limited time (his answer of 2026-12-31): 5, 15 or 60 minutes, as the vault's unlock times; it ends by
  itself and says so. A program never asks for a permission:
  an alert gives only the one command it names, and a change of a permission is the user's hands' alone (AX-11.21).
  The table of capabilities gives every command, every tool of axKit Tools, every kind of step of a workflow and every
  setting the permission it needs; at run time a command, a tool, a kind of step or a setting with no row, or with a
  row that does not read, is the user's hands' alone, refused with no alert and logged, and so is a request whose
  asker or permission is on none of the closed lists; `docs/axKit/capabilities.json` is sorted under these seven
  permissions, with the asker of each row, and its undecided rows are settled before the gate of layer a. (Decided
  2026-12-31, not built: such a table is rows in C#, canon rule 10; the JSON file, if it stays, is written from them.)
  With Ask on, a program may ask for six things that today's axKit refuses outright, each asked of the user (the
  maintainer's answer of 2026-12-31, "Yes, they may ask"): to paste, to change an ordinary setting, to open an app, to
  run something, with its whole text shown, to delete for good, and to end a program. The last two take the harder
  gesture every time (AX-11.20). With Ask off a program gets nothing.
  The seven, each with the phrase heard, its boxes and the scopes it may be set in:
  - **Ask**, "Programs may ask" (22 to 27): requests from every asker but the user's hands reach this window at all:
    axHelp, a locked workflow, and an outside program through the API and axKit Tools; Ask is the door, and the six
    others say what a request let in may do. While Ask is off, every such request to the window is refused, with no
    alert, whatever else is on, but one: a proved axHelp's request to be let in there.
    It does not turn Ask on: after the handshake proved who it is (AX-11.17), it may ask the user
    to let one request of its own into that window; the request is a grave alert there (AX-11.20) which names who asks, and the
    user answers it. A workflow never asks for it (canon rule 4). axHelp may make the request only when the user asked it
    about that window (the maintainer's answer of 2027-01-01); without that it is refused, and no question reaches the
    user. Nothing is given before the alert's gesture. It has the usual answers of AX-11.19: a deny once or for the
    session, and a yes once, for the session or for one of the usual times (the maintainer, 2027-01-01). The yes lets
    axHelp into that one window for as long as it says, and Ask stays off for everybody else; while it lasts a request
    still needs the user's own question about that window (the assistant's). Which permissions
    judge the request that was let in is not decided, and until it is nothing goes by it. The request reaches neither a
    protected app nor a window in use, in which something encrypted is unlocked (both AX-11.25). Of a window in use it is
    refused at once, and for one whose Ask is off the alert is raised, so axHelp can tell the two apart; that is
    accepted, since axHelp is axKit's own, local and protected, and learns only that the window is not to be asked now
    (the assistant's). How the request travels is still to
    design, with AX-11.21's. The refused program is told only that the window takes no requests (so that axHelp
    can tell
    the user how to open it), and the window is not listed by the tools that name no window. The axKit menu and the
    Session form are never hidden from the user's hands or blocked to them: no notice, alert or program's request
    stands in their way, so his hands can always turn Ask on. While Ask is on and nothing else is, each request raises
    the alert. Where the user has set nothing, as on a fresh install, every window starts with Ask off, an ordinary
    window and a protected app alike; turning Ask on is what the user does, by the key or the form, and a form of the
    first start asks once whether Ask is on for all of axKit, never starting on yes (it joins AX-11.15's forms when
    it is built; the maintainer's answer of 2026-12-24, "Off at first"). Its words, his yes of 2026-12-31: "Programs
    may ask your axKit windows? AI assistants and your own workflows can ask a window to read or do things, and each
    request is asked of you." Its answers: "No, programs may not ask", the first, and "Yes, programs may ask"; then
    "You can change this later in Permissions." Nothing is carried over from today's switches, read and control, into
    the seven permissions (his answer of 2026-12-31, "Everything starts closed", against the mapping recommended):
    every window starts with all seven off, and he opens what he wants. One bundle key, Alt+F1, the same in every
    axKit window, turns Ask on and off in that window and says the new state, "Programs may ask this window: on" or
    "Programs may ask this window: off", so that a person who is stuck can be told one key, after which axHelp
    can help through the alerts; it joins the bundle's key table with the menus and keys of layer a; in a
    protected app it turns nothing on and says "This app is protected: programs cannot ask it" (AX-11.25). Alt+F2 to
    Alt+F12, but for Alt+F4 (Windows' Close), stay without a use until the maintainer asks for one (AX-11.29).
    No program turns Ask on or off, in any window
    (AX-11.21), and no proved asker does either: a proved axHelp may only request that the
    user turn it on, as above. No boxes; all three scopes.
  - **Read**, "Programs may read" (28 to 30): nothing changes; the program sees what the window shows and holds,
    its state and what it
    said, and a closed list of the app's switches and values through that app's own window, each app's list in the
    table of capabilities. A setting's value is read by the setting's name, and the settings of consent and of
    access are never read (the maintainer's answer of 2026-12-25). Command lines the user typed, folder lists, agreements, the word said before a question
    and a secret (AX-11.21) are never read. While Read is off, the window is not on the list of windows a program
    reads, and a read raises the alert. Read hands the text to the program, which may send it on by its own ways, so
    asking about a window or sending its text to an agent takes no confirmation; that holds because what a protected
    app holds reaches no program (AX-11.25) and a secret is never read. No boxes; all three scopes.
  - **Edit here**, "Programs may edit here" (31 to 34): what the window holds changes, in the window's memory, and the
    user is not moved: his caret, row and focus stay, since a program reads and writes by a place of its own. It covers
    typing into the window's own fields (but those of AX-11.23), the moves, formatting, Undo and clearing (AX-11.23).
    Its only two ways out of the window are the window's own file and the clipboard; nothing reaches another window, a
    setting or the program under the window. Box **Save without asking**: the Save of the file the window itself holds
    goes without a question. Unticked, each such Save asks every time. A copy, a cut and a paste by a program ask
    every time, and no box covers them: a program could otherwise change what the user pastes next (the maintainer,
    2026-12-31, "Always ask, remove the box", in place of the box Copy without asking). A
    program's copy or cut is said as it happens, with its first words and that it took the place of what the
    clipboard held; a paste's alert shows the whole text that would go in (SR-8); a clip marked private (SR-83) is
    never pasted by a program. A program or an AI that would put a text on the clipboard raises a plain question each
    time, with the text to read and Deny first; it is no grave alert; and a workflow the user started copies without
    asking (the maintainer's answer of 2026-12-31). In an item window of an ordinary app (axList; axTemplate until it joins
    axVault), a program's change goes in at once under this permission (AX-11.24). A program's change of a kept
    command line in an item window is AX-11.21's. Of little use without Read, since the program changes what it cannot see; the box needs Edit
    here. Edit here: all three scopes; its box, placed at the role Assistant: the session or
    one app.
  - **Move my focus**, "Programs may move my focus" (35): the user is moved: his focus, caret or row, a filter, an
    opening inside the window, and so what NVDA says next (root rule 1 is the reason for this boundary). It is his
    attention, not reach: no content changes and nothing goes out. A path opened by such a command outside the folder
    the window is on asks. No boxes; the session or one app, never as axKit's default.
  - **Send to my apps**, "Programs may send to my apps" (36 to 39): handing something from this window to another axKit
    window, or opening another axKit window with an argument; the receiving window judges what arrives as a program's
    request by its own permissions: its Ask, and the permission the act needs there (Edit here for what it adds, Move
    my focus for what moves the user, Run commands for what starts a program), the mark of the run carried as SR-29
    has it, so that a hand-over can raise an alert there too. And writing a file other than the window's own: Save
    as, an export, a new file, a rename, a move, a delete. It reaches no program that is not axKit. Box **Write
    without asking**, placed at the role Operator: such a write goes without a question; unticked, each such write
    asks, with its full path. A delete that nothing brings back confirms either way (AX-11.20). No program starts a
    protected app or hands it a file (SR-5 stands). The session or one app, never as axKit's default; its box for
    the session alone, never stored.
  - **Run commands**, "Programs may run commands" (40 to 44): free text to the program under the window (a shell,
    Claude Code, an MCP server), a start of a program, an address opened, a process ended. It asks, with the alert's
    answers (AX-11.19): every free text sent, with the whole text shown; every start; every address. A program may ask to open a
    web address, and is asked about each time: the question shows the whole address and starts on a deny, its yes is for that
    one opening, and no box ends it (the maintainer, 2027-01-01, in place of the user's hands alone). Ending a process the
    window did not start is the fourth confirmation (AX-11.20), whatever is on. A yes for the session to a start, a
    path, or a command that acts on rows or a selection holds only for what the alert named. A yes for the session to
    a send covers every later send in that window, and that alert says so in plain words, with the same warning as
    the form: its answer for the session stands last and reads "Allow every text a program sends here until this
    session ends" (the maintainer's choice of 2026-12-24 against the recommendation that a yes hold only for the
    same text; its implication: one such yes is the whole shell, or the whole agent, for the rest of the session).
    By the maintainer's answers of 2026-12-25 and 2027-01-01, decided and not built, every yes to a text that outlasts that
    one text, for the session and for 5, 15 or 60 minutes, is a grave answer, given only by the
    grave alert's gesture (AX-11.20); the other answers of that alert stay ordinary, and how a grave
    answer stands in an alert that is otherwise ordinary is settled at layer b's design sitting.
    Every start asks, an access layer opened on the user's own folder and a start from his own closed list among
    them, and so does every address, axKit's fixed ones among them. Two things do not ask: Interrupt and Escape to
    the window's own program; and a path under the folder the window is on, named to be listed, read or shown inside
    an axKit window. That folder is the one the user's own hands last put the window on; a program's move of it
    widens nothing (`docs/axKit/capabilities.json` D25), and a tool that names no window has none. A start of a
    program, of a script or of any file that Windows runs or hands to another program is a start, under that folder
    or not, judged at the program door whatever command led there (axFile's Enter on such a file among them). Box
    **Run without asking**, placed at the role Delegate: these questions end; each call is still said as it happens
    and logged. Free text sent to a shell or an agent is the one thing axKit cannot judge, since it can write
    anywhere: with the box unticked the question shows the whole text, and with it ticked nothing is shown before it
    goes. The box is full trust, and the form says so plainly, behind a warning and a checkbox: a shell reaches
    axKit's own settings and files directly, so no rule of AX-11.21 holds against a text sent under it, and in a
    terminal it is every permission on this computer. Of little use in an access layer without Read. It and its
    box: the session alone, held in the window's memory and never stored.
  - **Change settings**, "Programs may change settings" (45 to 49; the name heard by the maintainer and kept,
    2026-12-24): a program may ask to change an app's own setting,
    by the setting's name through the settings store, a question each time, with no yes for the session; until the
    store is built, settings are the user's hands' alone. It never reaches a permission: who may ask a window and
    what a program may do there is set by the user's hands alone (AX-11.21), and no question offers a program a
    change of a permission. Each setting's row in the table says what a change of it is. A change that would switch
    off or silence what tells the user a program acted is never a program's (AX-11.21). A setting the table marks as
    trust is never a program's. Start with Windows is never a program's and keeps the mark trust; only a proved axHelp over the trusted path may ask for its change, by a request that the user answers with the master password of all of axKit, and it does not change it itself (the maintainer's answers of 2026-12-25; a locked workflow no longer asks for it, canon rule 4; it is the rule of the kept command lines, AX-11.21). A setting that names a server, a
    network address, a program's path or a command line is the user's hands' alone (root rule 8; AX-11.22); where it
    is a kept command line, a program may only hand in a secure request, which the user answers (AX-11.21). The
    question shows the setting's name, its value now and the value asked, the program's text as data (SR-114,
    SR-121). No boxes, since it always asks; the session or one app, never as axKit's default.
  The eighth permission of the reshape, Answer the program's questions, was taken away by the maintainer's answer of
  2026-12-24 ("Never"): no program answers what the program under a window asks the user (AX-11.21; plan statement
  50).
- AX-11.19 **The alert** (53 to 56; built with notices and forms, layer b). A program's request past what is on raises
  an alert in its window, which can give only the one command it names. **Every permission request offers the
  same answers, in this order** (the maintainer, 2027-01-01, in place of the four of 2026-12-31): deny once,
  deny for this session, allow once, allow for this session, and allow for each of the usual times, 5, 15 and 60 minutes.
  This is the one place that says them, and every request points here: a program's, axHelp's asking to be let in, a
  workflow's. An act that a rule asks each time (AX-11.21, AX-11.27) offers the two denies and allow once alone, and so does
  a grave alert but where its own rule gives it an allow for the session, and with it the usual times (AX-11.20), as axHelp's
  asking to be let in has. An AI's run of a workflow keeps its
  yes for the one run unless that database's switch is on. A tool that does what a rule asks each time is asked as that act
  is. A question about an AI's tool in axAI has the conversation in the
  place of the session, and always last. What is
  asked is explained in its read-only Markdown element. The alert's list
  starts on the first of them, a deny: for what a program asks, No stays where the answers start (root
  rule 11, SR-41; `docs/axKit/plan.md`, layer b). One class of alert is the exception, at the maintainer's word:
  the grave alert, and so each confirmation, starts on allow, and nothing but a gesture of its own answers it
  (AX-11.20); one that offers two allows starts on allow once, the smaller, and an act that a rule asks each time
  offers no allow for this session (the assistant's, 2026-12-31, the maintainer's to change). "Allow for this session" covers the one command named, in that
  window, until the window's session ends (AX-11.16), never a whole permission, and for a send what AX-11.18 says of
  Run commands; "Deny for this session" refuses without asking again until the session ends, stands in the window's list of
  notifications, and can be taken back by the user (the maintainer, 2027-01-01); after a deny, the minute in
  which the window asks nothing again stays (SR-13), but not after Shift+Escape in a grave alert (AX-11.20). An
  alert in a window that is not in front makes its sound as it arrives, and so does each one after it (the maintainer,
  2027-01-01), takes no focus and waits, and is said once more as that
  window comes to the front (the coordinator's). One in a hidden window is silent there, and axInbox tells of it
  (AX-11.24). No alert ever moves the user: it waits in its window's queue, F12 goes
  to it, and Enter twice, or Shift+Enter once, answers an ordinary one (the maintainer, 2027-01-01, in place of the one
  Enter of 2026-12-31; AX-6.4, `docs/axKit/pieces.md`, "The two Enters"). A held or repeated Enter never counts, and an
  alert that opens under the user's keys, as the next of a queue does, opens with nothing charged: no press meant for the
  one before answers it (SR-38). In a grave alert no
  plain key answers (AX-11.20). What keeps a key
  meant for elsewhere away is that the alert waits for the user and that its list starts on a deny. At most three
  requests wait in one window; a further one
  is refused and told so (SR-109, widened from axChatCloud). One command of the user's ends every permission given for
  a session at once (AX-11.29). The alert keeps every guard of the question it takes the place of (MC-7.3): it shows exactly
  what would be sent or done, and nothing happens when that changed before the yes (SR-8, SR-9); what the allowed
  command sets off is held at the same gate (SR-11); the window's permissions are read again at the yes (SR-111); no
  asker reads an alert past its name (SR-107); the program's own texts stand in it as data, hidden characters written
  out and no line of theirs a heading (SR-114, SR-121); a process is named by its program file and its number, never
  by a window's title. **A program that is refused** is told a short reason and never the title of what is open, and a
  protected app says nothing to it (the maintainer's answer of 2026-12-31; less than axKit Tools tell a program
  today). Until it is built, a call past what is on is refused or asked as MC-7.3 says.
  **axAI's own lasting yes** (the maintainer, 2027-01-01; decided, not built). Claude Code keeps its own lasting yes where it
  offers one. axAI keeps one beside it, in that AI's entry in its encrypted file, and answers by it when the same is asked
  again, or where Claude Code offered no lasting answer. Its form is the assistant's, designed with a second reader before it
  is built: it covers exactly what was asked, the same tool and the same command or file, never something like it; each
  answer it gives leaves a line in the text; the user sees it and takes it back in the entry, which does not change Claude
  Code's own list, and axAI says so; and what a rule asks every time is never answered by it. It is given by the grave
  gesture (AX-11.20).
- AX-11.20 **The four confirmations, and the grave alert** (56a to 64). Four kinds of act confirm whatever is on, in
  every role and with every box ticked: allow once, deny once, deny for this session, and no yes for the session.
  Each is a grave alert, names the act and its target in one sentence and opens with the caution of root rule 11
  (AX-11.26):
  1. A lasting widening of what programs may do: an app's or axKit's permission, axKit Tools' switches, a folder's
     full permission in axChatCloud, Claude Code's permission mode. No program may ask for one (AX-11.21); it is met
     only by a proved axHelp.
  2. A change of what will run later without the user: Startup, a scheduled start.
  3. A delete that nothing brings back: outside the Recycle Bin, emptying it, an overwrite no undo holds; not a Save
     of the window's own file, not a clearing with its undo.
  4. Ending a program the window did not start.
  Sending a report, the fifth confirmation of the reshape, is no confirmation and no program's act (AX-11.21; the
  maintainer's answer of 2026-12-24, "No, your Send"). One more act asks each time under its own permission, with no
  yes for the session: a change of a setting (Change settings). The user's hands are never asked these; a program
  always is; a workflow has them in its second consent, asked again at each run until the user locks it, since
  nothing of a consent is remembered without the lock; a locked one still meets those that
  ask at every run (AX-11.27).
  **The grave alert** (56a; the maintainer's answers of 2026-12-24: "separate the agreement gesture for certain
  attention alerts and make them different in their noise so that habituated actions do not have unintended
  activations in dangerous actions ... only use it for the most dangerous class of potential consequence"). The
  grave class is a closed list, and a new grave act joins it only at the maintainer's word: the four
  confirmations; the acts a locked workflow is asked at every run (AX-11.27); any change of a permission
  that a proved axHelp requests of the user, and its request to be let into a window whose Ask is off (AX-11.18); and an act that a box's named exclusion keeps
  out of the box (AX-11.18). Joined at the maintainer's word on 2026-12-25: the answer that lets every later text of a program
  through for a session (AX-11.18, Run commands); and, on the night of that day, for 6: a program's change of a
  kept command line (AX-11.21). Joined at the maintainer's word on 2026-12-31: the answer "always" in an AI's question
  about a tool, which gives a lasting yes (canon, axAI), axAI's own beside Claude Code's among them; the question's other
  answers stay ordinary. Joined at the
  maintainer's word on 2027-01-01: the user's own start of an app of axKit as administrator from axOpen, asked each time,
  since everything that app starts gets the same rights; no program may ask for it (the assistant's); every other yes to a
  text sent into the user's axAI or axTerminal window that outlasts that one text, which is 5, 15 or 60 minutes beside the
  session; and the answer "always" for one exact command line or web address of a workflow, of which a changed one asks again
  (AX-11.27). Which answers of an ordinary alert are grave is read in one place (`AlertTable.IsGrave`). A secure request is answered by the same gesture (AX-11.24). The alert's classes are
  drawn as a table at layer b's sitting, so that a third, stronger class, which only a proposal names (the table
  of trust, PR-1), would be a row and no rewrite. Every other alert of a program is ordinary and is answered by Enter twice or
  Shift+Enter once (AX-11.19).
  A confirmation offers the three answers above. A grave alert that is not a confirmation offers the two denies, allow once,
  allow for this session (the maintainer's answer of 2026-12-31, against the recommendation that it never offer the
  last) and, beside it, allow for each of the usual times (the maintainer, 2027-01-01). An act of the class that a rule of its own asks each time (AX-11.21, AX-11.27) offers no allow for this
  session (AX-11.19: the assistant's, 2026-12-31, the maintainer's to change). A grave alert starts on
  allow, the grave class alone: every other alert starts on a deny (AX-11.19). An answer on its list, allow or deny,
  is given only by
  a gesture of its own (his words: "start on allow and make that the gesture to accept and arrow to deny still
  requires the same gesture ... we want to have the user get caught in the moment with unfamiliar special gesture
  to cause reflection"): with Shift held, a first Enter charges the answer the list is on, with the sound of a
  charge, and a second Enter, a new press with Shift still held, gives that answer;
  Shift let go between the two loses the charge (the kind `ChargeLost`). With one key: Enter four times, each a
  new press. To deny, the user moves to a deny with the arrows and makes the same gesture there, or presses Escape
  twice, or Shift+Escape (below). Nothing else
  answers there, neither to allow nor to deny: not a plain Enter short of the four, not Ctrl+Enter (his word:
  "ctrl+enter is a bit of the thing someone might do just to force their way through actions"), which gives neither a yes
  nor a no, not one Shift+Enter, not an answer's number, not a held or repeated Enter. Every other key loses the charge, in either
  form of the gesture, as a selection changed without a key and the focus leaving the list do (AX-11.19), so the
  arrows to another answer start the gesture afresh. Escape pressed twice denies. Shift+Escape is one deny and
  nothing more: no quiet minute follows it (SR-13's minute, AX-11.19). A plain Enter allows nothing and says to press
  the allow key or Escape (the maintainer's answers of 2026-12-31).
  **The known cost**: six Enters in a row from a message field, two that open what waits (`docs/axKit/pieces.md`, "The
  queue", 4) and four here, can allow a grave act. The maintainer left it so, knowingly (2027-01-01); the assistant had
  recommended another key between the two.
  The point is reflection through an unfamiliar gesture; it is the one exception to the start on a No
  that AX-11.19, AX-11.12 and root rule 11 keep for everything else a program asks, and AX-11.12 and rule 11 say
  so since the maintainer's yes of 2026-12-25 to that change of the root notes. Both its sounds are chosen by the
  maintainer's ear: the charge's, a rise and a held note (2026-12-20), and that of leaving by Escape twice, three struck
  notes going down (2026-12-24). The charge's is the one every list of answers has (`EventTable`, `AnswerCharged`); a
  charging sound of the grave alert's own, asked for on 2026-12-24, was not chosen. It is built with the alert, in layer
  b. A mark of the charge for the eye, for a
  sighted person and for one who cannot hear the sound, comes later, audio first (`docs/axKit/plan.md`, "Far
  future, not to build yet").
- AX-11.21 **What no program does** (45a, 48a, 50, 62, 65 to 67). Whatever is on and whatever the role, no asker but the
  user's hands: switches off what tells the user a program acted (the log of axKit Tools, the spoken line of each
  act, the sound of a question); reaches axKit's own folders and files (settings, the consent record, logs), however
  spelt or linked, a setting changing only by its name through the settings store; reaches a network path, a device
  path, a hidden stream, a second name or a place without a true path; or is answered by a window that holds a file
  of axKit's own folders, which answers no request and says so in its title (SR-24, SR-27, SR-28). No asker but the
  user's hands reaches, reads past its name, answers, moves the focus into or changes: an alert; a confirmation; a
  Permissions form in any of its three places; a consent of a workflow, its lock, and the question a window asks
  about a workflow; the question for the password of an encrypted database; a form of a first start; axInbox's
  answers; a secure request and its answer (AX-11.24); a workflow's draft and its acceptance (AX-11.27); Alt+F1's command; the command that ends every permission given for a
  session. Each is withheld from every outside
  door for the reason permission, on the parity check's closed list. Edit here, `axkit_window_field` and Move my
  focus never reach their controls. A test over the command inventory holds it.
  - **The user answers in two places** (65, 74a; decided, not built). An alert, a grave alert and a program's own
    question are each answered in the window
    that asks, and in axInbox (AX-11.24), which carries the answer the user's own key gave there
    to that window as a third proved role of the handshake (AX-11.17). The inbox answers nothing by itself and is
    no asker of a program's; a grave alert takes the same special gesture there as in its window, to allow and to
    deny. So "no answer arrives on a pipe" is not the rule to build or to test: the rule is that an answer comes
    from the user's own key, in the window or carried by the proved inbox, and from nothing else, and a test holds that
    no answer arrives at a gate any other way.
  - **No asker writes a kept command line past the user's answer** (48a; the maintainer's answer of 2026-12-25 on the
    analysis they asked for, decided and not built). A kept command line is anything stored that axKit will start
    again: a shell of axTerminal, a server of axMCP, an Open with program of axFile, an action of a list of
    axList (axWorkflow's, decided 2026-12-31, not built: AX-11.27), the server program of a chat connection, a
    workflow's run step, and Start with Windows. It is changed
    only by the user's hands or by a secure request that the user answers (AX-11.24),
    and nobody writes past that answer, a proved axHelp and a locked workflow included. Its first start is the user's
    hands' alone, agreed for that exact line by its mark (`docs/axTerminal/SPEC.md` AT-1.6b and SR-80 today), and
    that yes is kept in the encrypted record of axSettings (AX-11.25) and no longer in a plain file. An ordinary window never
    takes the master password: it asks axSettings, over the proved connection (AX-11.17), whether this exact
    line is approved; that question is the whole list of the handshake's fourth role, an axKit window. In 6 a program's change of a kept command line raises a grave alert (AX-11.20)
    that the user answers on the spot ("Ask me each time"); the secure request, which can wait, takes that seat in
    7.0. While that record is unlocked, an approved line starts with no question; while it is
    locked, the window asks the user for that one start, and never starts the line silently. It is one rule about an
    act, the same in a protected app and an ordinary one, and no third kind of app; but no program's request reaches a
    protected app at all (canon rule 11), so there the user's hands alone change such a line, Start with Windows apart
    (below): no program can even ask to change the line that starts a server in axAI. What runs once (a text sent to a shell or an agent, a start, a tool's call) stays the alert of
    Run commands, and its standing answer, "Allow every text a program sends here until this session ends",
    becomes a grave answer (AX-11.20). axHelp adds no MCP server and no other outside thing for now, and a chat
    connection to a local model is not trusted (the maintainer's words of the same day). A change of Start with Windows
    that a proved axHelp asks for is answered by the user with
    the master password, and axHelp does not change it itself (the table of trust, RA-3).
  - **No program changes what programs may do** (45a): a permission, Ask, a box or a role, in any window or scope;
    axKit Tools' switches; a folder's full permission in axChatCloud; the permission mode of the program under a
    window. One exception, a row of AX-11.17 that works only with its
    proof: a proved axHelp may request a change of the user. It changes no permission itself;
    every such request is raised as a grave alert (AX-11.20) in the window whose permission changes, which
    names who asks, and the user answers it, its request to be let into a window whose Ask is off among them: the yes
    lets axHelp alone in, and Ask stays off (AX-11.18). It reaches neither a protected app nor a window in
    use. A workflow requests none, locked or not (canon rule 4). How a
    proved axHelp's request travels is still to design, and the maintainer reviews it before it is built. The request to
    be let in has its row (AX-11.18); a change of any other permission has none.
  - **No program answers what the program under a window asks the user** (50; in axChatCloud, Claude Code's
    permission requests, plans and questions): MC-7.0's *A program's question is the user's* stands (SR-22, SR-103).
    What lets an agent work while the user is away is his own yes for the session and a folder's full permission,
    given beforehand, which are his answers.
  - **No program sends a report** (62): a program may open and fill the report form, marked as an AI's draft, and
    only the user's own Send sends it (SR-44, MC-9.11, root rule 8).
  - **No program reads a secret** (66): the content of a field that hides what is typed or is marked secret, shown
    or masked, a password, the master password, a key file, a generated password, and the stored value behind any
    of them, in what the window shows, holds, said or keeps for undo (MC-4.1, SR-81 and SR-106 stand); and none
    writes into such a field for now, since an overwrite or a clearing of a stored password is a loss; a tightly
    managed route by which a program fills such a field where nothing is lost is to be designed.
  - **No program ends one of axKit's own processes, but those its own run started, or a running screen reader**
    (67); a locked workflow with the privileges it needs may, asked as a grave alert at every run (AX-11.17,
    AX-11.27), a
    workflow that is not locked may not, and axHelp perhaps later. The screen
    reader is a closed list in the table of capabilities (NVDA and its helper processes, Narrator, JAWS). What the
    table records as ending it includes stopping, turning off or restarting it, stopping the sound service it
    speaks through, and muting the device it speaks on. Installing an update and restarting axKit end axKit's own
    processes and are never a program's. axKit's own network contacts are made as root rule 8 says and never by a
    program's call: the update's check and download and the model's download by the user's hands alone. Only the program that asked for it, besides his hands,
    may close a window that was started at a program's request and has kept that mark (the maintainer's answer of 2026-12-25; the code lets any asker, to be changed) (`ToolDoor.StartedForTool`,
    SR-29); closing it is not ending axKit's process. How the same program is known again, his answer of the same
    day (decided, not built): only a proved opener, an axKit window, a proved axHelp or a locked workflow's run,
    gets a closing token for the window it opened, and a window that any other program asked for behaves as one
    the user opened himself, which no program closes. No identity is claimed for an outside program, which is a
    new connection at every call. Such a close never discards unsaved work: the window asks as
    it asks the user, and that question is his alone.
  - **One limit**, said plainly here and in the form: a text sent to a shell or an agent with Run without asking
    ticked is not judged, and a shell reaches axKit's own files directly, so nothing of this section holds against
    such a text (AX-11.18; the maintainer's answer of 2026-12-24, which keeps that box at the role Delegate as
    full trust).
- AX-11.22 **Only axKit's own files are guarded, and no side door** (68, 69). The permissions guard axKit's own program
  files and nothing else of that kind. Every other file, another program's settings and history among them, is an
  ordinary file under the permissions, with the third confirmation for a loss nothing brings back; this takes the
  place of the guard of the files Claude Code obeys and of git's files (SR-25, SR-26) when the gate is built. The hooks
  and settings of git and of Claude Code are ordinary files too, and no second confirmation covers them: writing a
  file is writing a file, under Send to my apps and its box, while what a program does to a window is what axKit
  manages (the maintainer's answer of 2026-12-24: "writing any file is just writing a file. but direct influence
  over the window is managed by us in axkit... i do not want to have a list of protected files that we manage. we
  can use something like gitignore in the future to let users do that for themselves"; asked again the same day
  after the
  security review, and kept against the recommendation that these places stay out of a program's reach). So a
  program that may write files through axKit can change what Claude Code, Git, a shell or the screen reader runs at
  its next start; the permissions do not hold against that, and the consent screens say so. axChatCloud itself
  starts Claude Code in that folder, and for a Claude Code whose own file tools the user denied, a Save as through
  axKit is a road around his no. A list of files the user keeps for himself, in the shape of a `.gitignore`, may
  come later (`docs/axKit/plan.md`, "Far future, not to build yet"); a guard of an outside program's own files
  inside its access layer may come far later. Anything that changes a permission or a setting of axKit's, or what
  Windows starts, is never reached by a side door: it is judged at the door by the path written, whatever command
  writes it. axKit's own folders and files and the consent record: never (AX-11.21); a permission: never
  (AX-11.21); Startup and a scheduled start: the second confirmation; a workflow file: a plain file never
  runs, whatever is written into it, and comes into axWorkflow as a draft (AX-11.27); an item window's own
  data file: held while a window has it open, and a file like any other while none does (AX-11.24). With the
  protected store of layer d (AX-11.25; decided, not built)
  what a protected app keeps is a sealed file and no plain one: a write over it from outside fails its seal and is
  refused, so the judging by path stays for the ordinary apps' files (a list; a template while axTemplate is
  an ordinary app) and for a plain workflow file, which never runs. Free text sent to a shell or an agent is the one limit, shown whole in the question of Run commands
  unless Run without asking is ticked.
- AX-11.23 **Program state, clearing, composing** (70 to 72). Program state that a program's call causes (a recent list,
  axCalc's line, a speed, a place remembered, a sort) is not written: only the user's own actions are remembered, and
  what must be kept goes to an encrypted store later. Clearing is Edit here, like Backspace in a field (Clear
  transcript, Clear history, Clear queue, Remove), and each clearing gets an undo held in memory, so that everything a
  program does under Edit here the user can take back; the undo is the user's way back from what a program cleared,
  so no program's Undo brings back what the user's own hands cleared or removed, or what a form cleared at his
  answer, and in a protected app a clearing by his hands keeps nothing to undo (axClipboard CP-4.4). One clip the user
  deletes there is not a clearing: Ctrl+Z brings it back until the window hides (AX-8.20). The undo moved out
  of 6 on 2026-12-25 (`docs/axKit/plan.md`, "Moved out of 6 on 2026-12-25"); until those undos are built, a
  clearing stays as MC-7.0's gate marks it. No program composes in a field where the user's Enter has a
  large consequence (axTerminal's command field, a message field his Enter sends): it puts the line on the clipboard
  and he pastes it himself. A text or a selection a program places where his own next key sends it or acts on it is
  judged by what that key will do with it.
- AX-11.24 **The inbox, and what is open** (73, 74, 74a; decided, not built). A program's change in an item window of
  an ordinary app goes in at once, under the window's permission: it is said, logged and taken back by Ctrl+Z, and
  nothing holds it for approval (canon rule 6; the maintainer's answer of 2026-12-31, "At once"). Until that is built
  such a change is taken as MC-7.0 and MC-8 say. The main app designed on 2026-12-25 is gone (2026-12-30): its inbox is
  axInbox's, its apps and access layers axOpen's, its settings, permissions and record of agreements axSettings'.
  - **A secure request** (74a) is a program's change of a kept command line (AX-11.21) that waits for the user, where
    it is read and accepted or refused. Nobody writes past one. No program asks anything of a protected app, so there
    is none there (canon rule 11). It is read whole, with the asking program's full path; one at a time, never as a
    selection; it is answered by the grave alert's gesture; and a kept command line that a program proposed says so in
    its row for good (the maintainer's yes to all four on the night of 2026-12-25). It is of 7.0; in 6 its place is
    the grave alert on such a change.
  - **axInbox** (74a; the maintainer's answers of 2026-12-25 on the inbox, and of 2026-12-31 on its first form in 6).
    Its first form is one list: every request of a program that waits for
    the user in any axKit window, the oldest first, each with the name of the program that asks and its file (the
    maintainer, 2027-01-01). Ctrl+Shift+Left bracket opens it from any program (AX-8.11). It holds only what waits, and what a hidden window told, until it is seen (below). The gate's side is built in layer b, the window in layer c after the run key. A
    program's own question is listed and answered there; a grave alert is answered
    there, to allow and to deny, by the same special gesture as in its window; axInbox carries the answer as a
    third proved role of the handshake, shipped all at once (AX-11.17, AX-11.21); and it lists the answers that stand
    for a session, each of which the user can end (that view is of 7.0; the
    one command of AX-11.19 still ends them all). A request that waits has no timer:
    it ends by the user's answer, by the command that ends every permission given for a session, by the session's end or by the asker leaving,
    and by nothing else.
    Its id, the window's id and a count, is in the log, in the alert's record and in the answer, and is not
    spoken in the quick review; every request has a details page, a full-page form with all its details in a
    read-only Markdown pane and a button for every action, reporting included. Each request still shows in its own
    window (AX-11.19, AX-11.20), and a window never depends on
    the inbox. **It speaks for a hidden window** (the maintainer, 2027-01-01): that window makes no sound and says nothing,
    and axInbox passes on its questions, its failures and that it is done (`docs/axKit/apps-of-6/axInbox.md`). axInbox is a protected app (AX-11.25), since it carries answers.
  - **What is open is held** (canon rule 6; the maintainer's word of 2026-12-31: "i do not want to let
    things change files on disk while i am working on them, all collaborative edits should come through my
    boundaries as determined in the window"). A window holds the file or the database it lets the user edit from its
    opening to its closing, before any change and against every program, axKit's own included: it reads it into
    memory, nothing else can write it, and the window is its one writer. A list is held whole, not by its item.
    Any other actor's change therefore comes through the window, under the window's permissions, in one of two ways:
    1. *What the user is on*, the item the row or the caret is on, or one with unsaved changes: nothing changes it
       directly. It changes only through the window's own commands, each heard as it runs, and One editor at a time
       holds over them: what has unsaved changes is refused. In a document the unit is the whole file, so a change
       of a passage is always such a command.
    2. *Everything else in the same database*: axKit Tools change it directly, and the window makes the change and
       writes it. It never moves the user's row, caret or focus.
    What decides is where the user is, never what the screen happens to show. A database unlocked from its sealed file
    stays closed to programs whole (AX-11.25), so neither way exists there. axKit Tools gain the command that replaces a passage in an open editor
    before the hold is built, so that a refused write always has a way through the window.
  - **One editor at a time** (the maintainer's answers of the night of 2026-12-25), inside a window that holds its
    file. The unit is what one Save writes: one
    item of a list, one open file, one setting. The user holds it from the first
    change until they save or discard, with no timer. Meanwhile a change of it from anyone else, a proved axHelp and a
    stored workflow included, is refused
    at once with the outcome "held by his edit", so that the asker may try again after the save, and the
    refusal is logged; nothing is queued and nothing is merged. Of two axKit windows on the same thing the second is read-only: it
    says that the thing is open in another window and offers to go there.
  - **A window that only reads holds nothing** ("read only does not need to lock", 2026-12-31): it reads the file into
    memory once, shows that copy and says its time, and other programs may change the file meanwhile. When its copy is
    out of date it stays still and says so with one
    short sound, the double tick the maintainer chose on 2026-12-30, on the kind `changed-on-disk` (the table of events
    approved on 2026-12-31; root rule 13);
    F5 reads the file again and keeps the row.
- AX-11.25 **The two kinds of app, and the protected apps** (75 to 79, 88). There are two kinds of app, sorted by one
  fact: whether what the app holds is a secret (the maintainer's ask of 2026-12-25, "so that i can just know there
  are two types of apps and what the differences are", and his answers of that day on the analysis he asked for;
  decided, not built). A protected app holds secrets; every other app is ordinary. (This sorting stands beside
  AX-11.1's, standalone app or access layer, which says what an app needs to work; this one says what it holds.)
  The one list of the protected
  apps, each with its state, is the table of trust
  (`docs/axKit/trust.json`, its page `docs/axKit/trust.md`), which also holds the proved askers (AX-11.17), the
  secure channel that proves them and the acts kept for them; no other document keeps a list of its own, and
  `TrustTests` holds the three sentences that follow, and
  the code's sensitive apps, to that table. The protected apps that are built: axPass and axClipboard. Each of the two is
  built as a sensitive app of MC-4.6, whose door closes for good with the gate of layer a. The protected apps that
  are decided and not built: axHelp, axWorkflow, axAI, axInbox, axNetwork and axSettings. They and axVault, which axPass
  and axTemplate become at layer e, are the list of canon rule 11 (the maintainer's answers of 2026-12-24 to 2027-01-01).
  An app is protected exactly when its data class is secret, one fact (the maintainer's answer of the night of 2026-12-25),
  with one exception: axChatLocal, whose class is secret, stays closed as a sensitive app, as it is today, until it joins
  axAI (the assistant's, 2026-12-31, the maintainer's to change). Each app gets the class secret in the change that makes
  it protected, and a test holds the two as one set but for that exception. Until each is built, the app is what the code makes it today. The
  decision of the maintainer that is pending: none. Ordinary until each joins its protected app at layer e, inside
  6: axTemplate, which joins axPass as axVault, its templates plain files until then; and axChatCloud and
  axMCP, which become axAI with axChatLocal, itself closed until then as it is today. Ordinary for good: axTerminal, whose danger is what runs and is held by the rule of the
  kept command lines (AX-11.21); and axList. Insert template
  leaves the other apps' menus with layer a's commands (decided, not built; until then the editors and the
  conversation windows keep it as built). axTemplate's windows are left out of
  pictures, and the reading D30 of the table of capabilities is retired, only at its join. Proposed, never
  decided, never built on as if it were, and moved after 6 by the maintainer's answer of the evening of 2026-12-25: a query
  language of axPass by which a proved axHelp alone asks for a password's value only at the moment it is
  needed, each request an alert stronger than a grave one (the table of trust, PR-1; the maintainer may take it back
  once it is designed and analysed for security).
  "Protected" names the kind of app and nothing else: no item, no folder and no database is called protected,
  private or secret, and stored data has one unit, the database (below, "The database is the one unit").
  What is true of a protected app, each a fact of the kind and no setting: its window is always closed to
  programs; what it keeps rests in encrypted databases of the protected store below; it starts and works without
  the password, which is asked only after the user's own key, in the app he is in; an unlocked database is read
  by his hands in its own window, and by axHelp after his password typed in axHelp;
  it is changed by his hands in its own window and by nothing else;
  no program's request reaches it, and what else reaches into one is canon rule 11's to name; axKit Tools never see it; and its logs name
  the command and the kind of target alone. Its window is left out of pictures of the screen (AX-11.14): one
  rule for the kind, axHelp and axWorkflow included, by his yes of the evening of 2026-12-25 (built for axPass
  and axClipboard; a picture that axHelp itself takes of another window is not touched by it). What is
  true of an ordinary app: its content is one file, a zip that any zip program opens, or a shared format, Markdown and
  JSON among them, that stays the file it is (below); it is read and changed by
  the user's hands, and by a program under the seven permissions, Ask off until the user turns it on (AX-11.24); and
  its window shows in pictures. An ordinary app may keep
  encrypted databases too (the maintainer's answer of the evening of 2026-12-25; decided, not built, layer e):
  axList's sealed lists. Programs have the full API on the plain ones; an encrypted one is
  invisible to programs, with no name and no count; and while one is unlocked and open in a window, that window
  is closed to programs whole, never filtered. The word for that state (the night of 2026-12-25; decided, not
  built): the window is in use, not "protected", which names the kind of app. At the unlock the user hears
  "Bank unlocked. Window in use: programs are refused until you lock it." Programs are not told: a window in use
  gives a program exactly the refusal of Ask off (AX-11.18), with no reason, and the record of spoken lines that
  programs can read keeps none of it; the code holds one status value, and the words come from a table. That is
  no third kind: a protected app's window is always closed
  to programs, and an ordinary app's is open under the permissions and closed whole while an encrypted
  database is unlocked in it.
  **axAI** (decided 2026-12-31, not built): axChatCloud, axChatLocal and axMCP become one app at layer e, connected
  and protected as a whole (canon rules 3 and 11; "Closed for good"). A conversation never moves from one AI to
  another, and none is promised to stay on this computer; its kept local conversations rest in an encrypted
  database, never as plain files, and a cloud conversation lies in Claude Code's own files, which axKit cannot seal and axAI says so. The
  backends stay projects that never reference each other. A program's request never reaches it; axHelp and the user's
  own key hand it a request, one way. The list of MCP servers made by others is kept inside it, closed to programs as
  all of it is, and never as a list of axList's, since a server's entry holds the command that starts it (the
  maintainer, 2026-12-31). Until the join
  axChatLocal stays closed to programs as it is today: the step of layer a that was to open it (the maintainer's
  answer of 2026-12-24) is dropped, since axAI closes it again for good.
  The list of the protected apps
  takes the place of MC-4.6's sensitive apps (axClipboard, axPass, axChatLocal) when it is built, in the code, the
  specifications, the security rules and the table of capabilities together. A protected app's window answers no
  program: Ask cannot be turned on there, by the key, a form, a stored value or any asker, so the window is on no
  list, takes no request and raises no alert; no form opens it to programs, it has no Permissions form and no role,
  and Alt+F1 there says "This app is protected: programs cannot ask it" (the maintainer's answer of 2026-12-24,
  "never is what i am thinking", which takes back the form that opened a protected app for a session). What it
  holds, shows and says reaches no program, which is what lets the design leave out a confirmation for sending the
  user's secrets. Its window says in one sentence what this protects against and what not: a program running as the
  user reads an unlocked app. A setting in axSettings, off at first, lets the protected apps give their text to no
  screen reader and no other program that reads windows while axKit's own voice is on, which stops AI assistants,
  automation tools and simple snooping programs, not a program running as the user that records keys or reads memory,
  and leaves a braille display with nothing from those apps while it holds; with the voice off they work with NVDA as
  today (the maintainer, 2026-12-31; decided, not built, after 6; `docs/axKit/events.md`, EV-16.20). A protected
  window's events leave by no route, the user's own speech program included; where axKit does without a screen reader,
  axKit's own voice speaks them (AX-7.17). Until its content is sealed, a protected window's sentence says that as well (his
  yes of the night of 2026-12-25): "axWorkflow is protected: closed to programs. Its workflows are not encrypted
  yet." No window is the exception: what axHelp reads of an unlocked database, it reads from the
  database and never through a window (below). Its pipe is served for a proved role alone, each role with a closed
  list of what it may ask (AX-11.17),
  and every other connection is answered nothing, the same in every state, so that nothing tells locked from
  unlocked (the maintainer's
  answers of that night on the protected door; `docs/axKit/plan.md`, "The designs owed before layer a"). No program starts a protected app or hands it a file (SR-5 stands), and no step of a
  workflow reaches a protected app's window, and a workflow that names one cannot run (`docs/axWorkflow/SPEC.md`
  AU-6b.10 stands); a workflow is given no
  speech of a protected app (AX-11.27). Its free-form commands (sending, pasting into another program, opening an
  address, and their kind) are the user's hands only.
  - **Who reads an unlocked database, and when the password is asked** (76a; the maintainer's answers of the
    evening of 2026-12-25, decided and not built). It takes the place of the consent between the protected apps
    that stood here (his answer of 2026-12-24: "i do want axhelp to be able to access this info with sufficient
    proof and verification to know that it is the program it says it is"). While an encrypted database is
    unlocked, axHelp may read it and no other program of axKit may, only after the user's
    master password is typed in axHelp itself, for as long as the unlock's type says (below). No workflow reads one
    (the maintainer, 2026-12-31, "No, stop and ask me", in place of the answer of 2026-12-25): a step that needs a
    secret value stops, and the user puts it in with axVault's own key; what is said of axWorkflow below is the unlock
    of its own file of workflows. The
    password typed there is the consent,
    and no consent is kept for a pair of apps. In the record of a call it is a consent of its own kind, named for
    the password and not the consent of a session, so that the log tells the two apart; and axHelp
    opens the sealed file itself, read-only, with no other window needed (his answers of the night of
    2026-12-25). It reads and does not change. Only the user's own hands change a
    database, in its own app's window, while it is unlocked. Nothing else reaches it, ever: no tool of axKit
    Tools, no other app and no outside program. A field of the type password stays hidden from axHelp's text
    (`docs/axPass/SPEC.md` PW-6.2: the field's type inside the database, no mark the user sets). The password is
    asked only after his own key, in the app he is in, at the moment he opens something encrypted; never at an
    app's start, and never at a program's request, so a password question that arrives by itself is not axKit's.
    **Every unlock has a type** (his words of the night of 2026-12-25, decided and not built; it takes the place
    of the unlock for the session alone that the analysis proposed): for this operation, which serves
    axWorkflow, axHelp and the insert and replace keys; for the session, which lasts until that app closes, his Lock
    command, or the moment Windows locks or sleeps, the user is switched or a remote session ends (the maintainer's
    answer of 2026-12-31, "They lock too", one rule with the permissions, and a timed choice ends then as well); or one of a few timed choices, 5, 15 or 60 minutes, which are a
    setting of axKit and of each app. Unlocking is one form everywhere: the password first, where the cursor is, then
    the ways to unlock as a list of answers; Ctrl+Enter unlocks in the way set in the settings
    (`docs/axKit/pieces.md`, "Unlocking"). A request of axHelp's or axWorkflow's names the
    type it asks for, and his password grants it (the assistant's reading, his to change: such a request is
    raised in that program's own window, after his own key there, so that no password question arrives by
    itself). There is no hidden idle clock: a timed unlock is a choice he makes (a KeePass database, after 6, keeps
    its ten minutes). The key stays in that program's memory for as long as the unlock's type says. Until axHelp
    is local it is Claude Code, a program, and reads nothing encrypted; it
    reads no KeePass database until axKit handles that format itself, after 6; and axClipboard keeps no database, so
    nothing of it is read (the assistant's reading, his to refuse).
  - What MC-4.6 holds for a sensitive app holds for a protected app (77): its log lines, its recent actions and the
    records of its notices name the command and the kind of target, never a text, a title or a field's value (SR-32,
    SR-91); no report is drafted in it (SR-44); every copy from it is put with the private formats (SR-83). The
    change of the list concerns who is on it: of the rules that name a sensitive app, axHelp gains each,
    axChatLocal stays under each, axChatCloud comes under them only as axAI, and axAI has each.
  - Until the gate of layer a, a protected app keeps MC-4.6's door in its Session menu as it is built; with the gate
    that door closes for good, and axHelp's entry in `mcp.json` is passed over and taken out as a sensitive app's is
    (SR-1).
  - **The protected store** (79; the maintainer's words and answers of 2026-12-25, decided and not built; his
    words: "these should be stored in a protected store like keepassxc does and only decrypt them when they are
    approved. unify the protected apps into a single framework that keeps their data protected so that nothing
    else can edit them"). What a protected app keeps rests in one protected store, the same framework for every
    protected app that keeps something; axClipboard keeps no history on the drive, sealed or not (CP-D5 stands). It is
    built in layer d, with its unlock, beside the settings store, and not after phase 4. Its format is axKit's own
    sealed format, not the KeePass format: one sealed file for each database, so that a locked store tells no
    names and no count, but for the titles of a database the user made discoverable (below); inside, the items are today's JSON item format; and an export to plain JSON, by the
    user's hands alone, into a folder he picks, keeps him from being locked in. There is one master password for
    all of axKit, axPass's own, which the store itself checks; a KeePass database, after 6, keeps its own password.
    **Its shape, its place and its commands** (his answers of the night of 2026-12-25, decided and not built;
    `docs/axKit/plan.md`, "The sittings before layer a, held 2026-12-25"). A database is one
    file, plain or encrypted (the maintainer's yes of 2026-12-31, in place of the plain folder of JSON files of
    2026-12-25): a zip of JSON files, one for each item. A plain one is that zip, so any zip program opens it and
    its items can be mended by hand. An encrypted one is the same zip sealed whole with AES-GCM from .NET, never
    with zip's own password, which leaves the names inside readable; it opens anywhere with the master password
    alone. Each app has one extension of its own for both, a row of `Dispatch.Apps`, so that Windows opens the right
    app: .axlist, .axvault, .axworkflow, .axai, .axutility and .axsettings (the coordinator's, 2026-12-31, the
    maintainer's to change). This is for the data axKit owns: Markdown, JSON and every other shared
    format stay the files they are. There is no second form of a database, a folder of its items least of all: the
    maintainer's own development list is one file too, its scripts write through one library, and Git is given a
    readable copy of it at each sync. Cryptomator's vault is sized after 6, beside
    KeePass. A New
    database opens a form that asks its place every time, as every New of a thing with properties opens a form; a new
    list of axList starts plain, and a setting changes that (the maintainer, 2026-12-31, "Plain");
    a database anywhere is in the app's list by its place, and one that is not found is said as missing and
    never removed by itself. The database commands have the same names in every app and stand in Actions (New,
    Add from elsewhere, Remove from the list, Encrypt, Remove encryption, Lock, Export a copy).
    **The database is the one unit** (the maintainer's answers of the evening of 2026-12-25 to the analysis of
    axPass's model that he asked for, his words: "a database can be encrypted or not ... we just lock or unlock
    the database"). A database is a set of items in one file. It is encrypted or it is not, and an encrypted one is
    locked or unlocked. Nothing else has a state: no folder, no item and no third state; finer control is another
    database (the switches of a field of axVault, AX-5.13, shut single operations and open nothing). A database that is not encrypted is a plain file that any program with file tools reads, and changes
    while no window holds it (AX-11.24). Locked, nothing reads an encrypted one. Unlocked, it is read and changed as the entry above says.
    This holds in axPass and in every app that keeps a database. A field of the type password inside a database stays (axPass
    PW-6.2). In release 6 axVault holds databases and nothing beside them, one of them the default, and opens no KeePass
    file. **A database of axVault may be unencrypted only while it holds templates alone**: as soon as a password or a user
    name is to go in, it is encrypted (the maintainer, 2027-01-01), before that is written, and Remove encryption is refused
    with the reason while it holds one (both the assistant's). **No password is ever put on the clipboard**: at the user's own key it is set straight into the password field
    they came from, and where that fails, this is said and nothing else is tried (the maintainer, 2027-01-01).
    **An encrypted database of axVault or of axWorkflow is hidden or discoverable**, set for each (the maintainer,
    2027-01-01). Locked, a hidden one shows its own title alone. Of a discoverable one the titles in it show too, in the
    search of its app, and so they are kept unencrypted, where any program can read them; everything else in it is
    encrypted, and using anything in it asks for the master password. A new one starts hidden, and what discoverable means
    is said before it is turned on (both the assistant's). Every database takes part in the search its app's key opens; no
    switch leaves one out (the maintainer, 2027-01-01). The unlock is the one
    a workflow's lock stands on (AX-11.27): a workflow may still be a plain JSON file, which runs unlocked and
    acts only in the windows its own run started, and only a workflow that rests in axWorkflow's encrypted
    database is locked. The
    yes of a kept command line (AX-11.21), every agreement
    and every permission grant rest in the encrypted record of axSettings (the maintainer's answers of the night of
    2026-12-25 and of 2026-12-31): a plain setting goes in the settings store, and
    anything that grants rests where no program can write, so that the Permissions form of AX-11.18 is built
    after the store in layer d. While
    that record is locked, a kept command line asks the user for that one start and a lasting grant counts as not
    given: the window asks or refuses. A permission counts only on the computer where it was given: on another one, or
    from a backup, everything starts with none (the maintainer, 2027-01-01). The five switches of a database of workflows
    (AX-11.27) rest in that record too, by database, never in the database itself: a copied one starts with all of them off
    (the maintainer, the same day). What axNetwork keeps of the opened connections is encrypted too: after a restart the
    master password is asked before a connection can be used (the maintainer, 2027-01-01).
    **An encrypted file that is gone, or that was put back as an older copy, is said, and nothing in it opens until the user
    accepts it or restores a backup** (the maintainer, 2026-12-30). Designed before it is built, for the maintainer's review: the key
    never crosses a pipe, a window message or the hand-over and is never written unwrapped; what seals a file,
    from what .NET gives with no package; which process holds the key; and what the store defends against, said
    in AX-11.13's terms: the drive, a backup, a sync and any program that reads or writes files while the store
    is locked, not code running as the user that reads axKit's memory while it is unlocked. What stood here as
    under analysis is answered (the evening of 2026-12-25): the password is asked on demand, after his own key,
    and the database is the unit; what locks a database again is the type of its unlock, which he chooses
    (the entry on its readers, above; "a store locks when axPass locks" stood here before), and the words of a
    database's row and of its password prompt are left to the maintainer's ear. This takes
    back the rule of 2026-12-02 that axKit does not encrypt its own data (`docs/axKit/road-to-6.md`, section 4,
    decision 8). axTemplate joins axPass as axVault at layer e (2026-12-31, "Every join in 6"), designed
    first. After 6 (the maintainer's answer of 2026-12-25): axKit's own handling of the KeePass format, which takes the place of
    KeePassXC's program and is aimed at compatibility with the KeePass apps of a phone, in stages.
- AX-11.26 **The caution of root rule 11** (80). The caution of root rule 11 (`AiCaution`, AX-11.12) stands in full
  beside Run commands and its box when the user turns them on, and on the role Delegate; it comes first in every
  confirmation and every question of Run commands; and each act is said as a program's as it happens, where the user
  is: an act that is not a read, in a window that is not in front, is said in the axKit window in front, or is not
  done (MC-7.5a). Every change of a permission, of Ask or of a role is said in its window and written in the log,
  whoever made it, the user's hands among them. Root rule 11 and AX-11.12 carry the caution's sentence since the
  maintainer's yes of 2026-12-25 on the root notes, and with it the one exception to "running is never where a list starts",
  the grave alert's start on allow (AX-11.20); the words come from `AiCaution`, never written afresh.
- AX-11.27 **A workflow's consents and its lock** (9, 11 to 15, 82). A workflow of axWorkflow may do anything its
  windows' permissions allow (canon rule 4) but what
  no program does (AX-11.21) and what AX-11.25 and this section keep from it; it is detected and the user is
  informed before they run it. Cutting the most dangerous acts later,
  and shipping set-up scripts inside axKit, stay possible. Its privileges are the user's consent at its start: the
  statement of the workflow with its warning and checkbox, and a second consent that lists each act of it that a
  confirmation covers (AX-11.20), each with a checkbox of its
  own, so that the user hears each; a workflow with none of these acts gets only the first consent. No workflow turns Ask
  on, changes a permission or requests one, locked or not (canon rule 4): one with a step that needs a permission a
  window its run did not start does not give is caught when axKit
  reads the workflow before the run and does not run, and axKit says which permission, in which window. What the
  consent lists for a window the run did not start works only once the user has
  locked the workflow, and nothing of a consent is remembered between runs without the lock.
  - **Who changes and who runs a workflow** (the maintainer's answers of 2026-12-31; decided, not built; the canon's
    entry axWorkflow). The user's own save is the consent to what they changed, and the switches and the lock stay as
    they are. No program ever changes a workflow that is there, and nothing reaches into axWorkflow: an AI hands over a
    draft as an ordinary file, which the user opens in axWorkflow with their own hands (the later answer of the same
    day). There it waits in a section of its own, marked as an AI's, covered by no switch and run by nothing, until the
    user has read what differs and accepts it; the acceptance counts as their own save. A workflow or a utility someone shares is one file and
    arrives as a draft in the same way. axKit's own workflows are read-only, and a copy of one is the user's. A
    workflow offered to axHelp is run by its name there; one offered to AI is a row of axWorkflow's MCP, which axAI
    can give to an AI: run by name, one at a time, its steps never read or changed that way.
  - **What workflows may do is set for a whole database of them** (the maintainer, 2027-01-01; decided, not built).
    There can be several databases, and a workflow is moved to another to change what it may do; none has a switch of its
    own, and no section has. The switches are five, all off at first, kept on this computer alone (AX-11.25). They stand in
    two groups, which are told apart: a run started from axHelp counts as the user's own, and a run an AI starts has a
    switch of its own (the maintainer, 2027-01-01; the words are the assistant's).
    - **When you run them yourself**:
      - "Show these workflows in axHelp's list" (AX-8.11): the user chooses the row. It can be on only while the database
        is discoverable, and goes off as that is hidden again (AX-11.25; the assistant's). The names then stand in that list
        while the database is locked, and nothing of the steps does; to run one, the master password is asked first.
      - "Let axHelp suggest these workflows when they fit your question": axHelp runs one by its name.
      - "When you start one, from any search or axHelp, run it without asking".
    - **When an AI runs them**:
      - "Let an AI see these workflows and ask you to run them": each is a row of axWorkflow's MCP.
      - "Let an AI run these workflows without asking you": it can be on only while the one before it is, and goes off with
        it. The caution of `AiCaution` is heard before it is turned on.
    - The switch for the user's own runs never counts for a run an AI starts, and the AI's never for the user's. Without
      asking is a run in windows of its own, while the database is unlocked. What a window of the user's, a command line, a
      grave alert or a script kept elsewhere asks is asked as its step's level says, below (the assistant's reading). The one
      thing given to a single workflow is the user's signature, below.
    - axKit's own workflows are in no database: axHelp suggests them from the start, and the other four are off. A key of
      its own for a workflow is not in release 6.
  - **What a step asks** (the maintainer, 2027-01-01; decided, not built). Each kind of step stands on one of four levels,
    which are rows with their reasons (`src/AxKit.Core/Contracts/WorkflowStepTable.cs`):
    1. Never asks: opening an app of axKit, waiting, checking, a note, closing its own window, a command in a window of
       axKit, which stays inside that window's permissions, and playing a sound (the maintainer, 2027-01-01); asking the user
       for a word or a file, and calling a utility (the assistant's); and putting a text on the clipboard in the user's own
       run (the maintainer, 2026-12-31), which in a run an AI starts is asked every time.
    2. Asks once, then remembers it: a command line or a web address that never changes. Changed, it asks again. The
       "always" takes the grave gesture (AX-11.20). The yes counts in the user's own runs; in a run an AI starts it counts
       only while the switch for an AI's runs is on, and without it that question has the denies and the one run.
    3. Asks every time, in its final form: a command line or a web address with a text filled in, whether that was
       selected, typed, or came out of an earlier step; and a script kept in a file outside the database.
    4. Asks every time with the grave alert's gesture: ending the screen reader, starting it again, ending a process of
       axKit's, and deleting for good.

    A kind of step with no row never runs.

    The question stands at the step itself. The command line or the web address, which is the only request to the network a
    workflow makes, is composed to its last form, shown whole with the text in it, and asked, starting on a deny; what was
    shown is what runs, letter for letter, and nothing is filled in, worked out or read again after the yes. It is asked too
    where the workflow may run without asking. On No the run stops there and says which steps were done. Its answers are
    AX-11.19's.
  - **An event to a receiver**, a sound engine first, is a kind of step with its rule and its row, not built: the sending
    comes after release 6 with the connection to the engine. The event has a name of a fixed list, with numbers or choices and
    never free text, and goes to a receiver on this computer that was approved once; then without asking (the
    maintainer, 2027-01-01).
  - **Accept the risks: the signature of one workflow** (the maintainer, 2027-01-01; decided, not built). A command of
    axWorkflow lists every step that would ask, with its command or its address and a plain sentence on what could go wrong; a
    part filled in later is named as a blank that could hold anything. The master password is typed at every signing. From
    then on those steps run without asking: the risk, said plainly there, is that a command line can do anything the user can
    do, and that no question is heard before it.
    - It holds for that one workflow exactly as it was. Any change of its steps ends it, the user can take it back at any
      time, and it has no time limit. It is kept in the workflow's encrypted file. It is the one exception to what is set for a
      whole database alone.
    - It counts only when the user starts the workflow, never when an AI or another program does.
    - It covers level 2. Level 3 is covered only by an agreement of its own, with its own warning, given before the password;
      without it those steps alone keep asking. Level 4 is never covered.
    - The assistant's readings, the maintainer's to change: a script kept outside the database is not covered, since its
      content can change while the signature stands; on another computer, or in a file from a backup, a signature does not
      count; and a run from axHelp is not covered.
  - **Commands run in axTerminal** (the maintainer's answers of 2026-12-31; decided, not built, from release 6 on).
    Commands, scripts and the actions of axList that run a program are axWorkflow's alone. Each goes through one
    function that hands the command to axTerminal, where it is flagged, asked about and stopped by the two switches
    of AX-5.13: with the network off it is refused. A step that runs a script kept outside the workflow's
    database asks at every run. axUtilities is
    helper functions alone, a value in and a value out: a utility touches no file, window, program, network or AI, and
    a workflow or an AI that calls one gains no power by it. A utility of the user's own is a recipe of building
    blocks axKit provides, data and never code.
  - **The lock** (12; the maintainer's answers of 2026-12-24, reshaped by his answer of the evening of
    2026-12-25; decided, not built). A locked workflow is a workflow that rests in axWorkflow's encrypted
    database (his words: "treat these as workflows locked in protected private workflow store"). The user puts
    it there after his consent, in axWorkflow's window, by his hands; no program and no door of the API does
    ("the api will not allow a program to lock a workflow"). Nothing is signed: the signed lock, its signing key
    and the public half that any window was to read are dropped. The database's seal proves the content, since
    a program that writes files cannot alter a sealed file without the key. axWorkflow reads that database only
    after the user's master password is typed in axWorkflow itself (AX-11.25: one master password
    for all of axKit, axPass's own, which the store itself checks, so the lock needs no KeePass database; the
    store and its unlock are built in layer d, and axWorkflow's database on that unlock, once). After that one
    unlock his stored workflows run unasked for as long as the unlock's type says (AX-11.25: for this
    operation, for the session, or a timed choice), and before it none runs. A window that a
    locked workflow's run asks believes a proved axWorkflow, by the handshake (AX-11.17), and verifies nothing
    itself. **A workflow kept as a plain file never runs**, the user's own included: it comes into axWorkflow as a draft, and
    runs once the user has read it and accepted it into an encrypted database (the maintainer, 2027-01-01, in place of
    the plain file that ran unlocked). The window scripts of the repository are no workflows of the user's: its own runner
    plays them in the test build, as today (the assistant's reading). Given up with the
    signature: a run before the session's first unlock, such as one at sign-in; private workflows that run at
    sign-in, under an administrator mode that trusts an unchanged script, moved out of 6
    (`docs/axKit/plan.md`, "Moved out of 6 on 2026-12-25"). Only the user's hands change a stored workflow, in
    axWorkflow's window, while the database is unlocked. A stored workflow is trusted by a field inside the
    database that the user's hands
    set, and their own later save keeps it (above); everything a trusted workflow
    runs or reads as instructions rests inside the database, and a step that points at a file outside it asks
    the user at each run; and a trusted workflow or script that tries to use one that is not trusted asks, even
    when that one rests in the encrypted store. So a locked workflow, wherever this specification says one, is
    a stored workflow whose field is set. Nothing is remembered without
    the lock, and a workflow that is not locked, be it a draft, a plain file or a stored one whose field is not set, does not
    run (the assistant's, the stricter reading of the maintainer's answers of 2026-12-24, "Unlocked acts in none", and of
    2027-01-01 above). Beside the steps of levels 3 and 4
    above, three things still ask at
    every run of a locked workflow, as grave alerts (AX-11.20): ending the
    screen reader, ending one of axKit's own processes (AX-11.17), and an act whose target is known only at the run. Where the user denies a grave alert that a locked
    workflow's run raised, the run stops, and one line says where (the maintainer's answer of 2026-12-31). A workflow that ends the screen reader starts
    it again before its next
    step and at its end, failed or stopped included. Nothing is signed: the seal stands
    where a signature would. Still to design with the store, and reviewed by the maintainer first: what of a
    stored workflow's scripts, data files and lists rests in the database with it, since the seal proves only
    what is inside, and what stands for a step that
    names a folder or a list read at the run.
  - A step axKit cannot state from the file (a command line, a text sent to a shell or an agent, a start by a path, a
    target known only at the run) puts the workflow behind the first consent's warning and checkbox.
  - Only a locked workflow acts in a window the user already has open, under its consents, and one that is not
    locked runs nowhere (above). A window
    the user already has open asks him once, in that window, the first time a locked workflow touches it, and
    remembers, for that workflow as it then stood, until the window's session ends; a window the run starts itself
    reads his agreement from axKit's own record and asks nothing. In a window the run did not start, a locked
    workflow acts only by named commands through that window's gate, each judged by the table of capabilities as a
    call is. A workflow's keys, typed characters and clicks, locked or not, reach only the windows the run started
    on its own desktop: the automation
    channel is never opened on the user's own windows (SR-35, `docs/axWorkflow/SPEC.md` AU-5.3), and a workflow with
    such a step aimed at a window the run did not start is caught in the same way before the run and does not run.
    This is
    what lets a consent name each act, so
    that he hears each. That a workflow acts in the user's windows under its consent at all is the maintainer's
    choice of 2026-12-24 ("As decided, corrected") against the recommendation that it be a program like any other
    there, kept the same day for a locked workflow alone; its implication: a consent given at the start is spent
    later in a window he may be using for something else, with no question at that moment but those asked at every
    run.
  - The spoken steps of a workflow are free in windows the run started on its own desktop; the speech of a window of
    his is given to a locked workflow alone, and only where every permission of that window is on (the role
    Delegate, computed from
    the checkboxes, never a stored name), and it is that window's own record of what it said, as `axkit_window_said`
    reads it, never the screen reader's capture, which hears every window and stays with the run's own desktop and
    the pass; a protected app's never. A protected app's window that a run started itself stays closed to the run.
  - A run is started by the user's hands, in axWorkflow's window, in the search of workflows its key opens or at a row of
    axHelp's list (the last two 2027-01-01, AX-8.11); by axHelp, by name, for a workflow offered to it, which counts as the user's own; and
    by an AI through axWorkflow's MCP, one at a time, for one offered to AI (above; these two decided 2026-12-31,
    not built). By nothing else: no trigger while the user is
    away, no other program, no API or command line, and no workflow. Whoever starts it, it stays inside the
    permissions of the windows it acts in.
  The statement of a workflow takes the place of axWorkflow's present rule of consent; until it is built,
  axWorkflow's specification and its guide's warning stand.
- AX-11.28 **The tools that name no window, and the roles** (81, 83 to 87). The tools of axKit Tools that name no window
  (opening an app, listing the apps, drafting a report) are judged by the permissions set for all of axKit, in the
  Permissions form of layer d: what is
  set for every app as Read; opening an app counts as Send to my apps, which is never set for all of axKit, so
  `axkit_open` always asks; and a drafted report is sent only by the user's own Send. Opening an app that runs a
  program is a start as well and asks as Run commands says (SR-6); opening any app on a path asks with the full path
  shown, as a path a program names. Neither question is ended by anything set for all of axKit. SR-105's judging of
  the path and SR-122's wait for the user's pause stand.
  A **role** is a named set of permissions and boxes given in one step; each role holds everything of the one before
  it, while the permissions stay independent and can be set one by one instead; Ask is on in every role:
  1. **Requester**: Ask.
  2. **Reader**: adds Read.
  3. **Editor**: adds Edit here, without its boxes.
  4. **Assistant**: adds Move my focus and the box of Edit here, Save without asking.
  5. **Collaborator**: adds Send to my apps, asking.
  6. **Operator**: adds Run commands, asking, and Write without asking.
  7. **Delegate**: everything, adding Run without asking and Change settings.
  What he hears names the role: "Give programs the role: Editor". A role may be given in a scope only where
  everything it holds may be set there: Requester, Reader and Editor in any scope; Assistant and Collaborator for
  the session or one app, never as axKit's default; Operator and Delegate for the session alone, never stored. In
  every role the confirmations still ask and the rules of what no program does still hold, with the one limit
  AX-11.21 says of Run without asking. The form's shape is a proposal to be heard at layer d: under "Programs may",
  first a plain list of the seven roles with a last line "Set one by one"; picking a role ticks the checkboxes below
  it, each keeping its name, its sentence and its dependency; after a checkbox changes, the list says the role with
  the change, and the window's state is exactly the checkboxes. Delegate carries the caution of rule 11 and a warning
  with a checkbox before it applies. A protected app has no form and no role (AX-11.25).
- AX-11.29 **The order of the build, and what is open** (89 to 91). The table of capabilities (step 3 of phase 3),
  sorted under the seven permissions (its undecided rows settled), and these sections come before anything of layer
  a's gate; the gate of layer a judges a
  program's calls by the seven permissions and their boxes, and the handshake (AX-11.17) is built and tested with
  it; until layer b brings the alert a call past them is refused or asked as today; the alert, the grave alert and
  the command that ends every permission given for a session come with layer b, and the confirmations with them: until then
  each act they cover keeps today's rule; the three forms, the roles, the form of the first start that asks about
  Ask and each app's setting for what ends a session come with the settings store and axSettings' first form, in layer d, and a program's
  change of a setting no earlier; the protected store and its unlock in layer d as well, beside the settings store
  (AX-11.25), and inside that layer the Permissions form after the store, since the user's agreements and permission
  grants rest in it, and the kept command lines' yeses move into axSettings' encrypted record there (AX-11.21); of
  axInbox (AX-11.24), the gate's side in layer b and its first window in layer c after the run
  key; the hold of what is open with the one file of a database, which axList needs before it holds a list whole; the lock of a workflow, which is axWorkflow's encrypted
  database of stored workflows, with
  axWorkflow's change, after layer b and on layer d's unlock by axKit's master password (the assistant's plan: in
  layer e, so that it is built once); an ordinary app's encrypted databases, and the window closed whole while one
  is unlocked in it, in layer e; every join of the canon in layer e, axVault and axAI among them; what axHelp reads of an unlocked database (AX-11.25) with
  its own change, in phase 4; and axKit's own handling of the KeePass format after 6 (the
  maintainer's answers of 2026-12-25 and 2026-12-31; `docs/axKit/plan.md`, "Moved out of 6 on 2026-12-25", is the one list of
  what left 6 for 7).
  **Between the layers nothing is weaker than today.** From layer a until layer d's forms, a standard window's
  permissions come from today's two switches and from nothing else: Ask is on in a window of an app whose read is on
  today, unless Alt+F1 turned it off in that window, and off in every other until Alt+F1 turns it on, so that no
  setting of the user's is lost by the move; Read is the app's read; what the app's control allows is asked exactly
  where today's gate asks (SR-7); nothing is approved ahead; and no program changes a switch or a setting or answers
  a program's question; `axkit_apps`, `axkit_open` and `axkit_draft_report` are judged as today (SR-6, SR-44, SR-105,
  SR-122). Until the handshake is built and tested, every asker but the user's hands is a program and the list of
  exceptions is empty; until the lock of a workflow is built as well, no workflow acts in a window its run did not
  start, as today. No build between two layers lets a program do what the build before it refused or asked, but
  where a decision of the maintainer's says so by name. Every rule of the record keeps its text and its tests until
  the layer that builds what replaces it, and the window scripts of `tests/scripts/mcp` pass unchanged at the close
  of layer a. When layer d's forms take the switches' place nothing is carried over, and every window starts with all
  seven permissions off (AX-11.18; the maintainer's answer of 2026-12-31). No build sets a permission the window's
  title cannot say: the title says "Permissions: <mode>" when layer
  d's forms ship (AX-9.6), and from layer a the Session menu shows Ask's state as a checked item, Programs may ask this
  window, so that it is heard without being changed (AX-9.1; the axKit menu was planned for it until the
  maintainer's answer of the night of 2026-12-25: Session is the window and its access).
  Before the gate ships, each held by its tests: a check that no asker reads a protected app or a secret (AX-11.21,
  AX-11.25); the handshake, and a test that a request without its proof is judged as a program's; the change of the
  protected apps, made once and from the table of trust (axHelp and axWorkflow in, axChatLocal staying closed as it is
  until it joins axAI, axTemplate staying ordinary), in code, specifications, security rules, the table and its tests together, with the door they
  keep until the gate (AX-11.25). (The sentence of AX-11.26 stood here as owed: root rule 11 and AX-11.12 carry it
  since 2026-12-25.) Conditions on rows, whatever the layer: a clearing stays as MC-7.0's gate marks it until its
  undo is
  built; an outside program's change in an item window stays as MC-7.0 and MC-8 say until the hold of AX-11.24 is built; a
  program's edit of a workflow and its Save of a `.workflow.json` stay refused or asked as today until the lock of
  AX-11.27 is built.
  Each rule of AX-11.16 to AX-11.28 enters the security record in the layer that builds it, its heldBy named before
  its code. With layer a: Ask off refuses with no alert and the window is on no list; Alt+F1 turns Ask on and off,
  says the state and is withheld from every outside door; an asker comes from its door and its proof and from
  nothing a request carries; the rules of what no program does hold in every role; a secret is never read or
  written; no program composes in a field whose Enter sends; program state a call causes is not written; a protected
  app answers no program. With layer b: the alert as AX-11.19 says it; the grave alert's start on allow and its
  gesture, its two ways to deny by Escape, and that nothing else answers in it, to allow or to deny; the confirmations ask in every role (one test
  over the roles times the acts); "allow for this
  session" holds only for what the alert named, a send apart; the command that ends every permission given for a session. With layer d: the
  store refuses a scope the form does not offer and every stored value for a protected app; what AX-11.18 says of a
  program's change of a setting; what ends a session; the protected store's seal and its unlock. With layer b,
  for the inbox: the inbox role and what it may carry, and that a kept command line is written past by no
  asker; with layer c: axInbox's window. With layer e: an encrypted database of an ordinary app is invisible
  to programs, and its window is closed whole while one is unlocked in it. With axWorkflow's change: the
  statement of a workflow, its lock and its speech, that no program changes a stored workflow, that its commands run in
  axTerminal, what each kind of step asks, what the user's signature covers, and that a workflow not locked does
  not run. One test class a group: AskTests, AskerDoorTests,
  HandshakeTests, NeverTests, AlertTests, GraveAlertTests, ConfirmationTests, PermissionStoreTests,
  ProtectedAppTests, ExceptionsTests.
  The command that ends every permission given for a session is **Alt+Shift+F1**, in every axKit window and for all of them
  at once: the permissions, boxes and roles given for the session, those given for a limited time, and the answers of
  alerts. It acts with no question and says what it ended, and a lasting permission stays (the maintainer,
  2026-12-31; layer b). Alt+F2 to Alt+F12, but for Alt+F4, stay without a use until the maintainer asks for one (the
  same day).
  Open, for the maintainer (`docs/axKit/plan.md`, the list under "What waits", says what each waits for): where what was given is held once it outlives its
  window (AX-11.16); the words of each box's
  implications; his review of the two
  designs still to write (the handshake's protocol is decided, AX-11.17: how a proved axHelp asks for a change of
  a permission and requests that Ask be turned
  on, and the protected store with its unlock); the maintainer's ear on what ends an unlock's session and on the words of a
  database's state (AX-11.25); each named
  exclusion of a box; the route by which a program fills a secret
  field, and any further row of exceptions.

### AX-12 Reports from every window

The design is `docs/axKit/reports.md` (RP-n); this section fixes what the bundle promises.

- AX-12.1 **F4 in every window** (`BundleKeys.Report`, AX-8.2) and the Help menu's Send a report… open the notice
  "Report to axKit", a form of standard controls (AX-8.10; `ReportControls`): the user's words first and focused,
  where Enter makes a new line; then the kind (Feedback, Bug, Feature request), a check box for more detail, and one
  text that is only read, what is sent with the report: the app and version, the commands last
  run, the kind of control in focus and its place and the log's errors of the last day masked: by itself
  the window adds nothing that can name the user's files, folders, lists or items (`ReportPrivacy`, reports.md
  RP-4.2a); the check box, not checked, adds the window's title, the names, what the window said (`RecentActions`;
  never in axChatCloud, axTerminal, axPass, axClipboard and axChatLocal) and the log's last lines, redacted (`Redaction`). The report's
  title is the first line of the words. Send, or Ctrl+Enter in any control, sends; Escape cancels the form and keeps
  nothing (RP-D13). Your reports opens the
  Reports list in axList. Decided 2026-12-31, not built: F4 stays in every window and writes the sealed report, and
  axNetwork sends it (the canon, "What moves by rule 1"). The report is sealed at once, so that its writer cannot read it
  again (the maintainer, 2027-01-01).
- AX-12.2 **Saved first, sent second.** Send writes the report as an item of the axList list `%APPDATA%\AxKit\reports`
  (RP-5), then sends it and every unsent one, oldest first, as an issue of the reports repository `KyleKeane/AxKit-reports`
  over GitHub's REST API (RP-6). Nothing is sent at a window's start; the unsent go with the next report and when Your
  reports opens (RP-6.7). Escape cancels the form and keeps nothing (RP-D13; a draft an earlier version kept stays in the list).
- AX-12.3 **axKit's own reporter token.** The issue is posted with a token of the maintainer's own GitHub account
  that GitHub limits to that repository's issues, which the release build carries (RP-6.2; no separate account); every report carries the
  install's random reporter id and the version (RP-6.3). A block list, read before a send from a public repository
  of its own that holds only random install ids and versions (`KyleKeane/AxKit-blocklist`), the reports
  repository's own workflow, and the token's revocation at a release are the levers against abuse (RP-6.4). A
  blocked install or version posts nothing and is told so in a notice: an install with its install id, Copy install
  id and Open the block list page, where to ask if it is a mistake; a version to update axKit. A report
  that cannot go stays saved, and the notice offers it for copying (RP-6.5).
- AX-12.3a **Sealed on the user's computer, a private repository (2026-11-14, the user's decision).** The reporter
  token is in every copy and can read the repository's issues, so nothing of a report leaves the computer in the
  clear: the sender encrypts the report with the maintainer's public key, a constant in the code (`ReportSeal`: a
  fresh AES-256-GCM key per report, wrapped with RSA 3072 OAEP-SHA256), before any request, and a report that cannot
  be encrypted is not sent. The issue's title is the kind and the version; its body is one JSON object, the envelope
  (RP-6.1a): in the clear the format, the reporter id, the version, the kind, a fingerprint of the key and the
  method; sealed, the report. Only the private key, on the maintainer's computer, with a passphrase-encrypted backup
  beside its passphrase in his private repository on GitHub (`tools/ReportKey`, `reports-setup.md` section 5), opens it. The report saved in Your reports stays as the user wrote it, until release 6 (AX-12.1).
- AX-12.4 **Consent once** (AX-11.4's shape): before the first report goes, a notice says that the report is
  encrypted on the user's computer, stored as an issue in a private repository on GitHub whose issues the token
  inside every copy that posts reports can also read and change, so that the encryption keeps it private and only
  the maintainer's key can read it, that the maintainer may use tools of his choice to process reports, such as AI
  assistants, which then receive what a report holds, that GitHub stores the encrypted text and sees when and from
  which network address it came, under GitHub's terms, that the install's random id, axKit's version, the report's
  kind and the time it was sent are not encrypted, that nothing in it is meant to name the user unless they write it
  or check the detail box, and that the maintainer may quote or summarise a report in the public repository without
  anything that identifies the user; with the check box; recorded in `consent.json` under
  the app name "axKit" and the target "GitHub, reports encrypted for the maintainer", and listed in About, Licence
  (RP-6.6). An agreement given to earlier words does not count: those of 5.1.0 to 5.8.0, which said "public issue"
  (target "GitHub"), and those after them, which called the repository one that only the maintainer can open
  (target "GitHub, encrypted reports"); the user is asked again. The report sender is the second place axKit's own code
  meets the network, beside the updater (G6, AX-11.11, `PRIVACY.md`).

### AX-13 The Microsoft Store copy

- AX-13.1 **One package.** axKit also ships as an MSIX package through the Microsoft Store (`docs/axKit/store-distribution.md`):
  the Store ID 9PK01L2K5000 (`AxKit.Core/StoreListing`), the identity `axKit.axKit`, the publisher
  `CN=F1B55F68-5EAE-4338-B94B-73044EAE40DA`, the publisher display name axKit, as Partner Center gave them. `publish.ps1
  -Msix` builds it: a folder publish (every file as a file), `AppxManifest.xml` written by `tools/make-manifest.ps1` from
  the apps listing (AX-1.4), the images by `tools/make-icon.ps1 -Png`, the four files of the licence and the notices
  beside `AxKit.exe` as in the zip (`LICENSE`, `NOTICE.md`, `PRIVACY.md`, `THIRD-PARTY-NOTICES.md`, AX-2.1), packed by the Windows SDK's `makeappx` (Windows
  Kits, or the tools `tools/get-sdk-tools.ps1` fetches into `tools/sdk` from Microsoft's package, their signatures
  checked) into `publish\AxKit-<version>.msix`, unsigned: the Store signs it with Microsoft's certificate after
  certification, which Smart App Control accepts. The version is the bundle's with `.0` appended; the fourth part is
  the Store's. The package needs Windows 10 version 2004 (10.0.19041, the `uap10` manifest namespace); the zip keeps
  1809 (5.4). Its one capability is `runFullTrust`.
- AX-13.2 **The entries.** The Store allows eight `<Application>` entries per package and no hidden one (its package
  validation refuses a package that declares more than 8, and `AppListEntry="none"` needs a
  waiver the account has not), so the package has eight entries, the apps marked `StoreEntry` in `Dispatch.Apps`
  (`docs/axKit/apps.md` says of each app whether it has one; the maintainer's choice, changed in `Dispatch.Apps` and
  nowhere else; `DispatchTests` keeps the count), all running `AxKit.exe`, named as AX-2.2's Start menu entries
  (`axKit axChatCloud, access layer for Claude Code`), each with its own images, so that Windows search finds them as
  it finds the GitHub install's. The axChatCloud entry comes first, has the id `AxKit` and no parameters, so that it starts axChatCloud as
  `AxKit.exe` does with nothing (AX-1.3), and carries what the whole bundle needs: every app's console command,
  `axKit.exe` and `<name>.exe` for every app (`axDown.exe`, `axCalc.exe`), on the PATH through the user's
  WindowsApps folder in place of AX-2.4's `.cmd` shims, and the file types of the apps without an entry. Windows gives
  a process started through a command the command's own path as the first word of its command line
  (`"…\WindowsApps\axDown.exe"`), so `Dispatch.VerbOfProgramName` reads the app off it, and a file opened
  with a type of the first entry reaches its app by its kind (AX-1.2). Every other entry runs `AxKit.exe` with its verb
  as the entry's parameters (`uap10:Parameters`, which Windows passes), and an app with Open with
  types (AX-2.3's last column) declares them under its own entry, so that Windows' Open with lists it on them; a type
  is declared once per package, by the first app of the list that has it, and axRead, whose Open with says every
  file, declares none: a package cannot claim every file, and AX-2.3's submenu (the apps on folders, axDown and
  axRead on any file) has no form in a package without a COM server, which this copy does not have. Each app with
  `AtSignIn` and an entry (axOpen, axClipboard, axHelp) carries a startup task on its entry with `<verb> --hidden` as the
  task's own parameters, which Windows lists under Settings, Apps, Startup; an app with `AtSignIn` and no entry has
  no startup task in the package: the Store's copy starts it from another window (its Start with Windows item says so,
  `HotkeyForm`), the GitHub install from the Run key, and `DispatchTests` fails on one, so that such an app
  is added on purpose. The apps without an entry (axJSON and axCalc among them, `docs/axKit/apps.md`) are reached by their command, by a file of their
  kind, by the axKit menu's Apps and Access layers in any window, by their keys, and from axFile; axOpen lists the Start menu's programs and so
  knows the eight.
  `AxKit.Core/PackageIdentity` tells whether the process runs from the package (`GetCurrentPackageFullName`) and which
  entry started it (`GetCurrentApplicationUserModelId`); `Dispatch.WithApplicationVerb` puts the verb first when the
  command line carries none, the command's name before the entry's, nothing for the first entry, so that the dispatch
  holds whether or not Windows passes the parameters (AX-1.8; tested in `DispatchTests`).
- AX-13.3 **No updater.** The Store installs, updates and uninstalls the package. The Store's copy makes no update check
  at start, has no Check for updates at start setting (Options), downloads nothing and never shows Update to.
  Check for updates (Help menu) still asks GitHub for the latest release, so that About, Version and the notice can say
  where this copy stands; the notice says that the Microsoft Store installs updates by itself, usually within a day of
  a release, and offers Open axKit in the Microsoft Store (`ms-windows-store://pdp/?productid=9PK01L2K5000`, where
  Update appears as soon as the Store has the release), Open release page and Close. About, Version names the Store and
  the package. `install.ps1`, the Run key, the File Explorer keys, the shims and the Settings, Apps entry are not
  written, the package providing their equivalents; `Program.DeleteOldProgramFiles` does nothing outside the install
  folder; the release key's check of the zip does not apply.
- AX-13.4 **Start with Windows** is Windows' own page in the Store's copy: `SignInStart.Apply` writes nothing (a Run
  value written by a packaged process goes to the package's private registry and would never run), and the Options,
  General item of axOpen and axClipboard opens Settings, Apps, Startup (`ms-settings:startupapps`,
  `SignInStart.OpenWindowsStartupSettings`, `HotkeyForm.StartWithWindowsItem`) and says to turn the app on or off there.
- AX-13.4a **The background apps right after the install** (otherwise axOpen's
  hotkey does nothing until Windows is restarted). Windows runs a package's startup tasks at a sign-in, and
  only after an app of the package was started once. So the first start of any app of the Store's copy starts axOpen,
  axClipboard and axHelp itself, hidden, once per install (`StoreFirstStart`, `Program.StartBackgroundApps`): a marker
  file in the package's private folder says it was done and goes with an uninstall. Afterwards Windows' Startup apps
  page alone decides, so an app turned off there is never started by axKit. Never in a test run. Nothing is said:
  the apps wait behind their hotkeys as they do after a sign-in. When the app the user started shows a window, they
  are started once that window is in front (at most five seconds later), so that each gives the foreground back to it
  as its hidden window is made (AS-3.4); started earlier, they would give it to the window in front before, and
  axOpen's first start would say nothing. Should that app end within those seconds, they wait
  for the next sign-in.
- AX-13.4b **A background app without a startup task** (the maintainer's word of 2026-11-23 that axTemplate's hotkey
  is on for everyone after an installation and after an update, docs/axTemplate/SPEC.md TP-1.4). axTemplate's
  launcher runs in the background as axClipboard does, and has no entry in the package (the eight are taken, AX-13.2),
  so Windows has no startup task for it and no line on its Startup apps page (`Dispatch.App.InBackground`). axKit
  starts it itself in the Store's copy, hidden, at three moments: with the first start after the install
  (AX-13.4a); with the first start of any app after an update, which the marker tells by holding the version it
  was written for (a marker of before this rule is empty, so the update that brings the launcher starts it); and
  whenever a startup task starts its app hidden, which is the sign-in. After the first start, its own setting
  says no: Options, General, Start with Windows in its window is the toggle of that setting there, not Windows'
  page (`SignInStart.TurnedOff`, read from its settings file as the process starts). A start of it while it runs
  ends by itself, as every second start of a background app. In the copy from GitHub the installer starts it with
  the others, and its first run writes its Run value.
- AX-13.4c **The background apps after an update** (otherwise, after the Store installs an update, axOpen's hotkey
  does nothing until an app is opened). The Store ends the package's running
  processes to update it, and its startup tasks run only at a sign-in. So each background app of the hotkey window
  (axOpen, axClipboard, axHelp) registers with Windows, as its window's handle is made, to be started again after an
  update only (`RegisterApplicationRestart` with its verb and `--hidden`, not after a crash, a hang or a restart of
  Windows; `HotkeyForm.RestartAfterUpdate`), in the Store's copy alone and never in a test run. Windows starts again
  only what was running; an app the user had quit or turned off stays so. Windows does so only for a process that
  registered before the update (the registration came with 6.0.0: the maintainer's report of 2026-12-16, axOpen's
  hotkey gone after the Store's update to 6.0.0, until a sign-in), so the first app opened after an update, which
  the marker tells (AX-13.4b), also starts, hidden, each of axOpen, axClipboard and axHelp whose startup task Windows holds
  as on, besides axTemplate's launcher, never the app that is starting itself (`StoreFirstStart.ToStart`). Windows
  keeps the state its Startup apps page shows per user in the registry,
  `HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\<package family name>\<task id>`,
  the DWORD `State`, 2 for on, 0 and 1 for off (1: turned off by the user); the task's id is the app's project name
  (`tools/make-manifest.ps1`). Microsoft documents no such place, so it is read only, defensively, and only ever to
  start more (`AxKit.Core/StartupTaskState`): anything but a DWORD of 2 (no key, no value, a value of another type, a
  read that fails) is off, and such an app is started by nothing of axKit's, as before, so that an app the user turned
  off there is never started. An app Windows did start again ends the second start by itself, as every second start
  of a background app with `--hidden` (AX-1.9). A second start with `--hidden` can find the app's mutex held and no
  window of its own program file that answers: the old version's process still ending, or another copy of axKit, a
  development build or the GitHub install, holding the same mutex, which carries no package or version in its name.
  Such a start waits for the mutex as AX-1.9 says: a start that ended at once left nobody holding the keys once that
  other process ended. The logs say which road brought an app
  back after an update, or why none did, one line at each: the old process's "Registered to start again after an
  update" (or "Not registered to start again after an update: <code>") in the app's log; `axKit.log`'s "First start
  after the install" or "First start after an update: background apps to start hidden: <verbs>"
  (`Program.StartBackgroundApps`), written by the first app opened; and in the app's own log its "<app> <version>
  starting ... arguments: --hidden" line, then, when another copy held its place, one of AX-1.9's two lines on the
  wait. None of the new lines names a path; the start line names the program file, as every start line
  does (AX-1.7).
- AX-13.5 **AppData and the programs axKit starts.** A packaged desktop app's new files under AppData Local and Roaming
  land in the package's private folder (`%LOCALAPPDATA%\Packages\axKit.axKit_<hash>\LocalCache`), its writes under HKCU
  in a private hive, and its package folder is read-only. So axKit's own files of AX-5 go with the
  package when it is uninstalled; a file that already exists under `%APPDATA%\AxKit` from an unpackaged install stays
  readable and is modified in place, a new one is private, and a development copy and the Store copy on one computer
  share only what existed before the Store copy's first start. The programs axKit starts run outside the package, as
  the children of a packaged desktop app do by default (Windows reports no package for a child started by `CreateProcess`, by .NET's `Process.Start` or through the shell, and
  their AppData writes land in the user's folders): Claude Code, the shells in the pseudo console, git, KeePassXC's
  tool, winget and the installers, the programs the user starts from axOpen and axFile, and the browser all behave as
  they do without axKit. A child that runs a program file of the package keeps the identity (Apps and Access layers, the window of
  axKit Tools). `PackageIdentity.ProgramPath` is the path recorded for later use in the Store's copy, the alias
  `%LOCALAPPDATA%\Microsoft\WindowsApps\axKit.exe`, since the package folder changes with every update (the
  `claude mcp add` command line of axKit Tools, AxKitToolsSetup.cs). The capability that turns virtualization off,
  `unvirtualizedResources`, is restricted to games and not used.
  The files that name this program for Claude Code (AX-5.1) are written in the temporary folder, not under AppData,
  where a new file is private to the package and Claude Code, running outside it, would not find it at the path it is
  given (docs/axKit/store-distribution.md 3.4). So the Store's copy starts Claude Code over its stream as
  every copy does, with its questions on the stream itself and axKit Tools (docs/axChatCloud/stream-mode.md SM-9.6).
- AX-13.6 **The listing and the release.** The listing (name axKit, category Developer tools, free, every market,
  discoverable; its texts in `docs/axKit/store-listing.md`) begins with the programs the access layers need (Store
  policy 10.2.4), discloses that axChatCloud shows the output of a live generative AI (11.16; the F4 report is the means
  to report content, AX-12) and links `PRIVACY.md` (10.5.1). The release workflow builds the package beside the zip and
  attaches it to the draft release (`ReleaseWorkflowTests` keeps it). The first publication goes through Partner
  Center's website by hand, as Microsoft requires (`docs/axKit/store-setup.md` section 3), and so does every later
  one: once a GitHub release is published, that release's attested `AxKit-<version>.msix`, never a rebuild, is
  uploaded in Partner Center as a new submission (a copy of the last published one, the old package removed and the
  new one added, What's new from the release notes), by the maintainer or through `tools/EdgeDrive`, which drives his
  signed-in browser on the development computer and holds no credential (`store-setup.md` sections 5 and 6). No
  workflow and no script of the repository submits to the Store (the maintainer's decision, 2026-11-13), since
  Partner Center opens Microsoft's submission API to no Individual account (`store-setup.md` section 2). Certification runs at Microsoft's
  afterwards and the Store updates every installed copy by itself. `winget install 9PK01L2K5000 -s msstore`
  installs the Store's copy. The zip of AX-2 and AX-3 stays, for developers and for a
  computer without the Store.

### AX-7 Accessibility rules every app follows

These are the rules of `docs/axChatCloud/SPEC.md` that are not about Claude; app specifications refer to them by number.

- AX-7.1 Every control has an `AccessibleName` (one exception, by the maintainer's decision of 2026-12-23:
  axChatCloud's control area names its list or field only while the focus is in it, the name given as the focus
  arrives and before the screen reader reads it, `ControlArea.NamedWithFocus`, so that a question waiting beside the
  reader holds nothing to be read again by itself; axChatCloud SPEC.md D33, Arrival); every action works from the keyboard; menu items have mnemonics and
  shortcuts. Native Win32 controls (EDIT, menus, status bar, `ListBox`) are used because NVDA reads them reliably;
  no WPF, no web view, no owner-drawn controls.
- AX-7.1a **The title names what is open, then the app, then the path** (the maintainer's word of 2026-11-26): every
  window's title is "<what is open>, <app>, <full path>", "myproject, axChatCloud, C:\src\myproject", "notes.md, axDown,
  C:\work\notes.md", and the app's name alone with nothing open; NVDA reads it as the focus lands on the window, the
  place first. One rule in the window base for every app (`AxKitForm.SetTitle`); the details are AX-9.6.
- AX-7.2 No second window of the app's own: questions, errors and help texts are notices drawn inside the window
  (`OverlayPanel`), never a `Form` or a `MessageBox` once a window exists. A notice's button may open the next notice
  (the update's progress, an error, axDown's changed-on-disk question after Save), which then stays in view. The
  Windows folder, file and font pickers, and the shell's own dialogs and menu an app hands an entry to (axFile's Open
  with, Properties and Windows menu, docs/axFile/SPEC.md AF-4.7), are the only separate windows. The pickers are
  shown through the window base's `ShowSystemDialog`, which marks the window while one is up (`DialogShowing`),
  since a dialog's closing activates the window before the command that opened it has gone on (else the editors
  would say "Reloaded" in the middle of Save as, and axFile would read its folder again), and which puts the focus
  back on the control that had it when the dialog closes, OK or cancel alike, one rule for every window. A
  dialog opened from a notice's button leaves the focus to the notice (axChatCloud's Locate claude.exe, the New session
  notice's Choose folder).
  Decided and not built (the maintainer's idea and yes of the night of 2026-12-25; phase 3's layer b): **the place
  picker**, one shared component of `AxKit.Forms` made of axFile's address field and folder list. In every New
  form it is a field with axFile's address keys and a button that expands it, in the same window, into the address
  and the item list, filtered by kind; it stands in every Open and Save as too, in place of Windows' folder and
  file pickers. When it is built, and at his word, the separate windows narrow to the font picker and the shell's
  own dialogs and menu. With it, by his rule of the same night: every New of a thing with properties opens a form.
  A notice's text takes the heading letters in every window (`TextJump.HeadingLetters`, the default of
  `OverlayPanel.Jumps`; the letters of axChatCloud's transcript): h and Shift+H the next and the previous heading, 1 to 6
  and Shift with them a heading of that level, by the text's Markdown headings; an editor's notices take the editor's
  own Ctrl+letter pairs as well (every kind of axDown's section 9, JSON's kinds in axJSON), so that its convention
  holds in its notices too. The jump is `TextJump`, the code the editors use on their own text; the result is
  announced on the notice, "No next heading" and the like when there is none, and the caret stays. A notice's text
  is searched with the bundle's find keys (AX-8.2): Ctrl+F puts the Find notice in the notice's place, and Find next
  brings the notice back with the match selected and the focus in its text (Cancel brings it back as it was); F3 and
  Shift+F3 find the next and the previous match there, "Not found" when there is none. The F1 texts are written under
  Markdown headings, one per group of keys, starting with the rules of the keys ("How the keys go", AX-8.18)
  and then a line naming the text's own keys, so that the letters and the
  find walk them, and every text ends with the bundle's Notices section, where the app's notices
  appear and a notice's keys, the same words in every window (`BundleHelp.NoticesSection`).
- AX-7.2a Every key of the window is in its F1 text by construction (the maintainer, 2026-11-23: one source of truth
  for the keys, nothing kept by hand): after the app's own text comes "## Every key of this window", made as the text
  opens (Help, Keyboard shortcuts; F1's command palette, with nothing typed, lists the same text's lines with the
  commands in place of this section, AX-10.2) from the window's command list as it stands (`AxKit.Core/KeyReference`, from `AxKitForm.CommandRows`): a heading per
  top menu ("### File menu") with a line per command that has a key ("Ctrl+O: Open", a submenu after the label:
  "Ctrl+H: Heading (Next)"), then "### Keys with no menu item". Ask about this window hands Claude the same whole
  text. The app's own part says only what the generated list cannot (the maintainer, 2026-11-16,
  user-workflows.md WF-D-25): what a key does in context (what is
  said, where the focus goes, what a refusal means), the order of a task, the words to expect, the keys no command
  carries (a list's letters, a hotkey, the edit control's own keys) and an expression's syntax, in plain sentences
  under its section headings; a line that only names a key and its command's label has no place there, since the
  list gives it. No check holds that part to naming every key; its key names come from the key tables (`HandKeyTests`). Under F1's line in the bundle's section, one
  sentence (`BundleHelp.HowToLine`) points to the user guide in the Help menu and, with AI help on, to Ask about
  this window, which answers from the app's how-to page (`workflows-<app>.md`, ai-help.md AH-7.1).
- AX-7.3 The caret never moves except as the direct result of the user's own command. The result of a navigation
  command is announced through a UI Automation notification, joined into one notification when several things arrive
  at once. Nothing speaks on a plain arrow key; information is given on demand. The one exception is a key that
  meets an end of a list and moves nothing: the list says the row it stays on (AX-8.6). Two notifications raised back to back
  are not both spoken (NVDA drops the second), so what a window has to say at one moment goes as one: the pieces
  joined by a full stop and a space, each piece that another follows without its own trailing full stop, the last
  piece exactly as it was given, its own full stop included (`AxKit.Core/SaidTogether`), so that a sentence ends the
  same joined as said alone. What a window
  announces before it has been activated for the first time waits for the activation and is said then, in order
  (`AxKitForm.Announce`): NVDA ignores a window that is not in front, and a window started by a program in
  the background comes up behind until it is activated, so what it said as it opened would be lost. It is said once the
  window has been in front for a second and its focus has held still for 0.7 seconds, three seconds at most:
  said while NVDA has yet to read where the focus landed, it would be cut off by that reading (axMedia's "Cannot
  play" as its window opens).
  A navigator's list read again for a change off the user's command (another program's write: axFile's watch of the
  folder, axList's "List changed"; the item window's `Refill`) leaves the row the user is on as it is: rows that came
  or went are inserted and removed around it and the rows that stayed rewritten only where their words changed, the
  selection never set again (`AxKit.Core/ListPatch`, `AxKitList.Patch`); only where that row went, nothing was
  selected or the rows that stay changed their order is the list made again, on the row selected.
  A paste into an editable text, by Ctrl+V, Shift+Insert or an Edit menu's Paste, is said once the control has done it
  (the user's ask, 2026-10-25: the edit control's own paste is silent): "Pasted", "Pasted, 3 lines" for several into a
  text of several lines, "Nothing to paste as text" when the clipboard holds none; never the text itself, which may be a
  password (`AxKitForm.SayPasteAfter`). A read-only text pastes nothing and says nothing.
- AX-7.3c One way to refuse, to fail and to say a switch (the maintainer's choice of 2026-11-25):
  a command that cannot act now (nothing selected, nothing to undo, nothing to paste, not in this list) plays
  the refused sound and says why, interrupting, through the window base's `Refuse`, inside a notice too (a required
  field left empty, the consent box not checked, a text the notice's own check refuses; `EventDoorTests`
  fails on words of a refusal without the sound). In the item window every refusal is the window's own call of
  `Refuse` (the maintainer's items of 2026-12-19, a refusal said without its sound and "Nothing selected" said in
  two ways): an app gives the words alone (`EntryRefused`, `RenameRefused`, `RefusedName`, `NothingToSelect`) and
  the item window refuses with them; a command on no row is `RefuseNoRow`, one "Nothing selected" for every list
  window; "Working…" while a piece of work runs is a refusal too; an end of a list or a level with nothing to say
  stays the edge sound with no words (`ItemRefusalTests`). **Every refusal says why** (the maintainer's rule of
  2026-12-21: "refused sounds should have optional spoken error messages that can be toggled on or off in settings
  since these are very important for learning"): wherever the refused kind is raised, its words go with it through
  the door; a key that would change a text in navigation mode says "Navigation mode: press Ctrl+Space to edit"
  (AX-8.13). A closed list of places keeps the sound alone, each with why (`RefusalWordsTests`): a press the hold on
  a question took (AX-6.4), where words would talk over NVDA's reading of the question; the repeat of a key held down
  in navigation mode, whose press said why; and a text in no window of axKit's, with no window to say it. A notice's
  instructions, "Check the box first" and the words of an empty required field, keep the refused sound but are said
  as plain words, whatever the switch: without them the notice cannot be answered. A row that cannot be selected
  says the app's words for it, or the item window's own "Nothing to select here". The words
  can be turned off: Options, **Say why a command is refused** (AX-9.1; on by default, his answer of 2026-12-21), the
  refused sound playing alone then; the door (`EventDoor`) alone asks the switch, each window's own reading of it, and
  leaves the words unspoken, so that no window asks it; what the window said (the automation channel, axKit Tools,
  `axkit_window_said`) still records them, marked "Not spoken". An error notice is of the failure
  kind in every window (`ShowError`, `Fail`); a switch toggled says its menu item's name with "checked" or "not
  checked" (`MenuText.CheckSaid`), Word wrap, Hide done tasks and the theme's switches included. An answer that is empty ("No variables", "No changes") is no refusal.
- AX-7.3d **A copy or a cut of selected text says the word and how the text begins** (the maintainer's choice of
  2026-12-17): after the user's own Copy or Cut of selected text in a text of axKit, one short line, "Copied: The quick
  brown fox, and 40 more words.", "Cut: one two.". The words are `AxKit.Core/CopySaid`: a word is a run of characters
  between spaces, tabs and line breaks; the first four words are said, joined by single spaces, then ", and n more
  words" (", and 1 more word") when there are more, then a full stop (none after four words or fewer that end in a
  full stop, a question mark or an exclamation mark of their own: "Copied: The end."); the words said are at most 60 characters
  together, and where the first four are longer the first 60 characters of them are said, cut there, the count still
  of the words after the first four, so that a long address or token is not read out whole; a text of spaces and line
  breaks alone, "Copied: no words.". One place for every text box (`AxKitTextBox`, at the control's own copy and cut
  messages, so that the key, the context menu and the Edit menu's item are one case), the conversation's text
  (`TranscriptView`'s Ctrl+C) and the viewer's Details list (axRead AP-6.3, the value copied); said through the
  window's one announcement, interrupting, the event Done, no sound of its own. Nothing is said without a selection,
  in a password field (Windows copies nothing there), for a cut that took nothing out (a read-only text, navigation
  mode, AX-8.13), for a copy that put nothing on the clipboard, nor for a message a program sent while the user is
  not in the text. In a sensitive app (axPass, axClipboard, axChatLocal) the word alone, "Copied." or "Cut.", never a
  character of the text. The line is never recorded with the text: the recent actions of a report get the word
  alone (`AxKitForm.Announce` with the recorded words, RP-4.2), and no log line holds a character of it. A command
  that copies a named thing keeps its own words ("Copied path", "Copied the password of ...", "Copied diagnostics",
  a notice's Copy button). Tested in `CopySaidTests`, `TextBoxTests` and axDown's `23-copy-and-cut` script.
- AX-7.3e **A hotkey window that is not in front says a failure by a Windows notification** (the maintainer's three
  decisions of 2026-12-21). In release 6 a hidden window is silent and axInbox tells of it instead (the maintainer,
  2027-01-01; decided, not built; AX-11.24). Until then: NVDA does not speak a UI Automation notification of a program that is not in front (its
  source: notifications of background programs are dropped, with no setting around it), so a hotkey window's words
  from the background were heard by no one. The way: the kind's sound, then a Windows notification, which NVDA reads as
  it appears in the user's own voice and speed; nothing takes the focus; under Do not disturb the notification is
  silent and the sound alone is heard. Which moments: a notification only when something did not happen, a success
  being its sound alone. Afterwards: axKit does not take its notification away; it stays in Windows' notification
  centre until the user clears it. One shared piece for every hotkey window, through the door (rule 13):
  `EventDoor.SayOrNotify(kind, window, words)`, raised after the kind's own sound; a window shown with the focus in it
  says the words as any announcement; a window that is not gives them to `AxKit.Forms/BackgroundNotice`: the
  notification area's balloon (`Shell_NotifyIconW`, no package identity needed), titled with the app's name, without
  Windows' own notification sound. Its icon, the program file's, named by the app ("axTemplate"), is added at the first
  such notification of the process and taken away only at the window's end (Quit, or Windows' end); it is in the
  notification area's hidden icons and does nothing when pressed. Only a fixed sentence of the window's is shown, never
  a text the user had in hand, a template's contents or anything of a sensitive window. Nothing is shown from a desktop
  that is not the one in front: a window script on its own desktop shows none on the user's. The record of what the
  window said (the automation channel's, axKit Tools' `axkit_window_said`) holds the words after "Notified: ". Moved
  to it first: axTemplate's Replace at once (TP-4.10); then, after the maintainer heard that one ("Right as it is",
  2026-12-21), axHelp's screenshot that could not be taken (docs/axHelp/SPEC.md HE-3.1b); then, at his decision of the
  same day ("Yes, all four the same way"), each the kind's sound and then one sentence, the reason in the log alone:
  axHelp's refusal of a sensitive window (HE-3.1a: the refused sound, then, in the notification, "No screenshot: a
  sensitive app's window is in the picture", which names no app, since Windows keeps a notification with its time;
  the refusal that names the app is said by axHelp's window in front and logged); axHelp's conversation that did not
  start (HE-2.1a: the sound of a failure, "axChatCloud did not start") and axOpen's Add a task that did not start
  (axOpen AS-4.4: "axList did not start"); a working folder of AI help that cannot be made (docs/axKit/ai-help.md
  AH-2.1: the sound of a failure, "Claude's working folder could not be made; the log says why",
  `AiSettings.WorkingFolderNotMade`, by the door from behind in a hotkey window and said in any other). axTemplate's
  search key pressed again while its read runs (TP-4.9) is a press passed over: the refused sound alone, no words,
  since the first press's launcher comes up the moment its read ends. Every caller of `SayOrNotify` and the sentences
  it may give are held by `NotifiedWordsTests`. Tested in `BackgroundWordsTests`, `FailuresFromBehindTests` (axHelp),
  `AddTaskKeyTests` (axOpen) and `LauncherSoundsTests` (axTemplate); heard in `tests/nvda-scripts/axTemplate-background-words.txt`,
  `tests/nvda-scripts/axHelp-screenshot-not-taken.txt`, `tests/nvda-scripts/axHelp-screenshot-refused.txt` and
  `tests/nvda-scripts/axHelp-working-folder-not-made.txt`.
- AX-7.4 Enter and Escape reach a notice's buttons from every control (`AcceptButton`, `CancelButton`); handled keys
  set `SuppressKeyPress`; NVDA's own key combinations are never intercepted and no global keyboard hook is installed.
  Decided 2026-12-31, not built: Enter acts on the control the focus is on alone, never on a button elsewhere in the
  dialog; Ctrl+Enter acts on the whole dialog and Escape goes back (`docs/axKit/pieces.md`, "The three keys of every
  dialog").
- AX-7.5 The UI thread never blocks on I/O; background work is marshalled to the UI thread and batched.
- AX-7.6 Any change to focus handling, key handling, announcements or an edit control is checked with NVDA against
  the app's test plan before a release.
- AX-7.7 Colours are the system colours and follow the Windows app theme: the entry point calls
  `Application.SetColorMode(SystemColorMode.System)` before any window exists, so every window is light or dark as
  Windows is when the app starts, and a high contrast theme applies as it always has. No app sets a colour of its own,
  with one exception: axMedia's video area is black (AM-2.4), the colour of a video surface everywhere, so that a
  picture's letterbox is not the window's colour. A theme file of the user's,
  `%APPDATA%\AxKit\theme.json`, may give each class of object a colour of its own, applied by the window base alone
  (`docs/axKit/theme.md`); without the file, or with `system` everywhere in it, nothing in this rule changes.
- AX-7.7a The current row of a list, the one the focus is on or will land on, is filled with Windows' selection colours
  while the keyboard is in the list (or in the field it shows its matches under) and drawn with an outline alone, in
  the list's own text colour and no fill, while the keyboard is elsewhere, so that the eye sees where the focus will
  land and that the list has it not yet; the focus alone decides, and the outline is an eighth of the row's height,
  so it grows with the text (the maintainer's words of 2026-12-22). Every list of the bundle draws its rows by this
  one rule (`AxKit.Core/ListRowLook`, `AxKit.Forms/RowOutline`), keeping its strings and its rows' height, so nothing
  NVDA reads of a list changes; the rows selected with Space (AX-8.16) are told by their words, never by this look.
- AX-7.8 A line break typed is said (the user's ask, 2026-11-11: spoken everywhere, B-18).
  NVDA says nothing for Enter, so in every field where a key puts a line break into the text, the editors of axDown
  and axJSON, an item app's long text, axChatCloud's message and axTerminal's command with Shift+Enter, the report's
  words, the New session notice's arguments, any field of several lines, the window says "new line" through its one
  announcement (`AxKitForm.Announce`, not interrupting, so that NVDA's echo of the word just typed comes first). It is
  said only when a line break went in: the field (`AxKitTextBox`) keeps its text and selection as Enter goes down and
  compares them once the key is handled (`AxKit.Core.TypedLineBreak`), so Enter that sends a message, opens, presses a
  notice's button or meets a read-only text says nothing of it, and a line break with an editor's indent after it
  counts. One setting for every window, on by default: Options, Text, Say new line, in every window's menu, palette
  and F1 text (`BundleHelp.Section`), kept in the theme file's display settings as `display.sayNewLine`
  (`docs/axKit/theme.md` TH-6.5), so that a change in one window holds in all; it says "Say new line, checked" or "Say new
  line, not checked" (AX-7.3c).
- AX-7.9 A heading reached is heard before it is read (the user's ask, 2026-11-11). When the user's own key takes the selection onto a heading row of a list (a section of the item apps'
  navigator, `ItemRow.IsSection`: axList, axPass, axMCP, axWorkflow) or the caret onto a Markdown heading's line in a
  text (axDown's and axRead's text, every notice's text), the window plays the heading sound (`Sounds.Heading`, a
  low note leaping an octave, 85 ms, over before NVDA starts reading) as the key is handled, so that NVDA's reading
  follows it: the arrows, the page keys, Home and End, type-to-find, the section and heading jumps alike. Only the
  user's key counts (`AxKitList.UserMovedSelection`, `AxKitTextBox.UserMovedLine`, each measured around the key's own
  handling): a fill, a refill or a move the window makes never sounds (AX-7.3), nor a key that changes the text or
  selects; a heading wrapped over two rows sounds once. axJSON's text has no headings; the consoles' transcripts are
  left out (their headings are line kinds the text does not mark unless Markers in the text is on). One setting for
  every window, on by default: Options, Text, Sound on headings, in every window's menu, palette and F1 text, kept in
  the theme file's display settings as `display.headingSound` (`docs/axKit/theme.md` TH-6.6); it says "Sound on
  headings on" or "Sound on headings, not checked".
- AX-7.10 **Say the status: F9 in every window** (the key is the user's choice, AX-8.18 rule 5). Every window's status
  bar is two labels of a native status strip (`StatusLayout.Pair`), which NVDA reads with NVDA+End (NVDA+Shift+End
  in NVDA's laptop layout). NVDA finds a status bar by a lookup on the screen, at the bottom-left of the foreground
  window (the reason for `WindowAccessibleObject`), and finds axKit's as it stands. The "blank" heard in axChatCloud
  while the status bar held its full text (2026-11-15 to 2026-12-21) was the key, not the lookup: in NVDA's laptop
  layout, which the development computer's NVDA uses (its settings, read 2026-12-21), NVDA+End moves the review
  cursor to the end of the line, which on an empty field says "blank"; the status bar is read there by
  NVDA+Shift+End (`tests/nvda-scripts/axChatCloud-status-bar-read.txt` presses both). The status also has a command of
  axKit's own that depends on neither the layout nor the lookup: **F9**
  (`BundleKeys.SayStatus`), and Window, Say the status, say the status bar's texts as one interrupting announcement
  of the window (`AxKitForm.SayStatus`, AX-7.3): the labels' texts in order, an empty one left out, each without its
  own final full stop and parted by one, so that they are heard as separate parts ("Claude: ready | 1 shell in the
  background | auto mode on. C:\work"); **"No status"** for a window with no status bar or no text in it
  (`AxKitForm.StatusWords`, tested). The texts are read in one place, `AxKitForm.StatusTexts`, off the window's
  status strip, so no window does anything for it; the automation channel's `state` and that of axKit Tools read the same.
  The caret and the focus stay. It works from a text field and from a list, and **while a notice shows** too, said
  on the notice: the status is still true behind it, the command only informs, and so it stands with the text size
  keys, the bundle keys that work in a notice, where F1, F4, the palette and Shift+F1, which each open a notice, wait
  (AX-7.2). An open menu keeps the key. A window put away says nothing (axChatCloud FR-9.6). In every F1 text
  (`BundleHelp.StatusLine`), the command palette and the menu, marked read for axKit Tools.
- AX-7.11 **What the focus enters says its kind: a sound, one word for a form, and the explanation on demand**
  (the maintainer, 2026-11-22: only the essential words as the focus moves, a sound with some character for each
  way of working that starts, and raised at every focus entry, as automatically as possible). **Decided 2026-12-31, not
  built**: every primitive has its own short sound at each landing, the button and the controls inside a form too, and
  information, a question and a form each have theirs, chosen by the maintainer's ear (`docs/axKit/pieces.md`, "The
  sounds"); they take the place of the four below. As a dialog opens its text is read, whatever kind it is. What
  follows is built.
  - **What NVDA says by itself and what axKit adds.** NVDA names the kind of each control as the focus lands on
    it: "list", "edit", "check box", "button". That is NVDA's and stays. A form of axKit is a part of the window
    and no dialog (AX-7.2), so NVDA never says that a form opened; that is axKit's to say.
  - **Four kinds of entry**, by the way of working that starts, each a kind of event of its own (`EventKind`,
    `docs/axKit/families.json`): the focus entered a **form** (several things asked for one action, Tab between
    them), a **list**, a **field** to type in, or a **text** to read.
  - **Raised by the component itself, at every entry of the focus from outside it** (framework FW-3.8): the list
    (`AxKitList.OnEnter`), the text box (`AxKitTextBox.OnEnter`: a text to read when it is read-only, the
    conversation's text among them, a field otherwise), the form (`FormControls.OnEnter`, once for all its
    controls, which are silent as the focus moves between them) and the answers in the field's place
    (`ControlArea`'s list). So it sounds when something opens, when Tab or F6 moves to another pane, when the
    focus comes back from a notice, and when a window starts; a window of a hotkey (axOpen, axClipboard, axHelp,
    axTemplate's launcher) clears its active control as it hides, so that every showing enters its field afresh and
    sounds, not only the first (the maintainer's choice, 2026-11-24); moving inside a component is silent. No window
    raises an entry, and a component cannot be used without it. The rename box in a list is a field and sounds as
    one.
  - **One sound for one command** (`AxKitForm.SoundOnEntry`): the entry is played once the window's thread has
    finished what it was doing. A focus that passes through one component on its way to another sounds only
    where it ends. When the same key press or the same arrival already played another sound (a refusal, nothing
    found, a notice that opened by itself with its notice sound, a question a program asks, an AI's request),
    that sound stands alone and the entry is silent. "The same" is exact and no matter of time: the door counts
    the turns of the window's thread, one for each key, tick or posted call it takes up, and an entry is silent
    only when a sound of a moment played in the very turn that asked for it (`EventDoor.Turn`, `SoundedIn`; the
    ticks of arriving lines do not count). A window of time ("another sound within 150 ms") would silence the
    entry of a second key pressed right after a first.
  - **The sound** plays before NVDA reads where the focus arrived (through the door,
    rule 13). The four are one family, **Openings**, in one voice used for nothing else, small bell pings
    (`AxKit.Core/Audio/OpeningSounds`, `WaveTone.Pings`): every one begins with the same mark, three quick beeps
    running up a chord, which says that the way of working changed; then it goes down as its kind. An extended
    tone stands for text, discrete beeps stand for items, and a form has both: a field is the mark and one
    extended tone, the simplest; a text the same an octave lower; a list the mark and four quick beeps going down
    by steps; a form the mark, then beep, beep, tone, and the same lower, the most complex, as a form is. Chosen
    by the maintainer's ear on 2026-11-22. The form's sound is 0.7 s, the one sound of a moment
    beside the call from another window that is longer than half a second, as he chose it; the others are under
    half a second.
  - **The switch**: Options, Text, **Entry sounds**, on at first, the same in every window
    (`display.openingSounds` of the theme file, `docs/axKit/theme.md` TH-6.7); "Entry sounds, checked" or "not checked".
  - **The words of a form.** The focus starts in the form's first control and never on its text. After NVDA has
    read that control, the window says the title and the one word: "Move 2 items, form". The explanation is not
    said at opening. It stays the notice's text at the top (AX-8.10 rule 10): **F7** reads it, and Shift+Tab from the
    first control goes to it. Two forms say their text after the word, because it is what will happen and not
    how a form is used (`ShowForm`'s `sayText`): the report, which says what is sent and to whom
    (`docs/axKit/reports.md`), and the form of an action of an axList list, which says what the action written
    in the list's file will do (rule 11, AX-11.12). A list, a field and a text get no word from axKit: NVDA's
    own "list" and "edit" say it, and the sound came first.
  - **F7 in a notice** (AX-8.18 rule 5) reads the notice's whole text again, any notice's, from any of its controls
    (`OverlayPanel.ReadText`, taken by the window base while a notice shows, before the window's commands): the
    same key that reads what you are on in the windows that have such a key. In every F1 text
    (`BundleHelp.NoticeLine`).
  - **Not done, open to his word**: no sound for leaving.
  - Tested: `OpeningSoundsTests` (the sounds), `ThemeTests` (the switch), `EventKindTests` and `EventDoorTests`
    (the kinds, the table and the door), `ComponentsTests` (only the components name the four kinds);
    `tests/scripts/axList/21-what-opens.txt` hears each of the four and the switch, `18-item-form.txt` and
    `20-selection.txt` the form's sound, its words and F7.
- AX-7.11a **A window says it is opening, and whose, before it is there** (the maintainer's sounds, chosen by
  ear on 2026-12-20 from candidates played with their spoken names): the kind of event `WindowOpened`
  (`docs/axKit/events.md`), which carries the window's app and type, has one sound of parts (`AxKit.Core/Events/EventPresenter.PartsOf`,
  the samples `AxKit.Core/Audio/WindowSounds`): the **mark**, the same for every window, five notes running up a
  chord, C5, E5, G5, C6, E6, 25 ms each; 40 ms of silence; then the **app's own figure**, which is the voice of the
  window's type with the app's own pitches or order. The **voice** of each type: a text editor one held note, E5,
  140 ms; a conversation window, and the console window over it, two tiny pops, the second lower, 60 ms apart; an
  item window three struck notes going down, A5, F5, D5; a hotkey window a double wooden knock. The figures, one line
  per app in `WindowSounds.Figures` (axTemplate's browser and launcher a line each): item window, three strikes,
  axFile A5 F5 D5, axList D5 F5 A5, axPass A5 D5 A5, axMCP D5 A5 D5, axWorkflow A5 A5 D5, axMedia D5 D5 A5,
  axProcess F5 F5 F5, axTemplate's browser A5 F5 A5; text editor, axDown E5 held, axJSON E5 G5, axRead E5 C5,
  70 ms each; conversation window, a high pop (from 700 Hz) and a low one (from 520 Hz), axChatCloud high low,
  axChatLocal low high, axTerminal high high, axCalc low low; hotkey window, knocks from 420 Hz (middle), 560 Hz
  (high) and 320 Hz (low), axOpen middle middle, axClipboard high low, axHelp low high, axTemplate's launcher middle
  middle middle. No two apps of one type share a figure. A window whose app has no line of its own, or whose app
  cannot be told, plays its type's voice in place of a figure (none today); a window of none of the four types has
  the mark alone. The type of each app is `Dispatch.Apps`' `Window`, held to `components.json` by `ComponentsTests`.
  - **When**: as early as the opening is known, so that the wait for the window is heard for what it is. A start
    that will show a window plays it before the window is made, the first thing the process does after its log's
    first line and the answer to `--help` (`AppHost.Run`, by `AxKit.Core/WindowOpening.AtStart`); a hotkey window's
    start once it is the one copy (`AppHost.OneCopy`). A hotkey window plays it at the hotkey, before anything else
    of the showing, and a window that a second start brings to the front with its file, folder, picture or message
    (axMedia, axRead, axChatCloud put away, axHelp's conversation) as the hand-over arrives. Once per opening:
    the first showing after a start that played it plays nothing more (`EventDoor.TakeOpeningAtStart`).
  - **The mark at once** (the maintainer, 2026-12-21: "Yes, build it"; the sound itself stays): where an axKit window
    starts an app that will show a window (`WindowMenu.StartKept`, which axOpen's Enter, every window's Apps menu
    and each start from a window go through), it plays the mark alone at that moment, before the new process exists,
    by the same question the new process asks (`WindowOpening.AtStart`; a hand-over to an open window, a hidden
    start and a hotkey app's start play none there), and says so in the new process's own environment
    (`WindowOpening.MarkPlayedVariable`, never a guess by time). The new process plays the app's figure alone, at
    its start, with no breath before it: the figure follows the mark by however long the start took. A start from Windows (the Start menu, a file opened) has no such word and plays mark and
    figure as before, as does a start by a starter whose sounds are off or muted, or for an app whose whole opening
    the user has put in the sounds folder (AX-7.12). A start that then fails is said as it was (the log, and the
    caller's line where it has one); the mark has been heard.
  - **Never** for a start that shows nothing: `--hidden` (at sign-in, axHelp's conversation kept ready), a second
    start that hands its paths or its "show" to the window already open and ends (there that window plays it, once,
    as it comes up), a hand-over that leaves the window where it is (axMedia's Add, End). Never when a window only
    gets the focus back: Alt+Tab, a notice closing, a hotkey window hidden again.
  - **Nothing taken away**: whatever a window plays or says at its opening today still comes, after it. Nothing cuts
    it short: while it is still playing, a chime or an entry sound waits behind it instead of clearing it
    (`Sounds`' `Unbroken`). It is made and played apart from every other sound, so that a start does not first make
    them all (the working music alone is 14 seconds). The log of the start says how many milliseconds after the
    process started it was handed to the sound device.
  - **The switch**: Options, Text, **Sound on opening a window**, beside Entry sounds, on at first, the same in every
    window (`display.windowSound` of the theme file, `docs/axKit/theme.md` TH-6.8), read at a start before any window;
    "Sound on opening a window, checked" or "not checked". Each part has its name in the user's sounds folder
    (AX-7.12): `window-mark`, `editor-voice`, `conversation-voice`, `navigator-voice`, `hotkey-voice`; and each app's
    window has one name for its whole opening, the mark and the figure together, which replaces both
    (`axfile-opening`, `axtemplate-launcher-opening`; the figure has no file of its own, since it is heard only after
    the mark).
  - The automation channel records it as "WindowOpened", the type and the app whose figure it plays,
    "WindowOpened Navigator axFile" ("WindowOpened Navigator" for a window that plays its type's voice); one played at
    a start, before the channel listens, is given to the channel as it starts.
  - Tested: `WindowSoundsTests` (each part and each app's figure number for number, every app's window with its
    figure, no two of a type alike, the breath, the mark alone, the names in the sounds folder), `WaveToneTests`
    (`Silence`, `Joined`, which tools\SoundTry shares), `EventKindTests` and `EventDoorTests` (the kind, its parts by
    type, its own call), `WindowOpeningTests` (a start that shows nothing plays nothing), `ComponentsTests` (the
    types), `ThemeTests` (the switch); one window script of each type expects it at its start.
- AX-7.12 **Your own sounds** (the user's ask, 2026-11-15):
  a WAV file in `%APPDATA%\AxKit\sounds` named as one of axKit's sounds (`edge.wav`, `notice.wav`, `working-music.wav`;
  every name is in `AxKit.Core/Audio/CustomSounds.Names`, one for each window's whole opening among them) plays in place of the built-in one, from the next start of a
  window, since every sound is made once as the first one plays; taking the file away brings the built-in one back.
  Options, Open the sounds folder makes the folder when it is missing, writes `sound names.txt` there with every
  name and what it is, and shows the folder in axFile. A file of any common shape is taken (PCM of 8, 16, 24 or 32
  bits, or 32-bit float, mono or stereo, any rate) and made into the one shape the sound devices play, 16-bit mono at
  the bundle's rate; a file that is not one, or longer than 60 seconds, or over 64 MB (refused by its length
  before any of it is read: a minute of the largest shape taken is 46 MB), is passed over, the built-in
  sound plays, and the log says why. Which kind of event plays which sound is unchanged (rule 13, `EventPresenter`); only the sound's
  samples are the user's. The background chords, made by count, have no file. Tested in `CustomSoundsTests`.
- AX-7.14 **The last word after a burst of arrows is the row the list rests on** (otherwise,
  arrowing quickly through a question's answers in axChatCloud, the user sometimes hears the answer
  before the one he landed on). axKit's code raises every move's events in key order, ending on the last row, and
  NVDA likely races with a busy window. So the rule is held in one piece,
  `AxKit.Forms/RestingRow`: once every key of a burst has been handled, at the first idle moment of the window's
  thread, a list the user moves in sends the focus event for the row it rests on again
  (`AccessibilityNotifyClients(AccessibleEvents.Focus, index)`; NVDA drops a duplicate of what it said last, so
  nothing is said twice), and a list said in axKit's own words, the hotkey windows' list under the field and the
  command palette's, says its row then, once per burst, in place of once per key. The focus event alone does not
  hold the rule when the window was held up while the keys came (measured with NVDA on 2026-12-16, the window's
  thread held still for 300 ms between three arrows): NVDA waits in its question to the window about a row, says
  that row late when the window answers, its own queued key presses cut the speech, and it drops the focus event of
  the resting row when that row is the one it already holds; the user hears nothing, or the word "selected" alone.
  So a key that waited for the window marks its burst (`AxKit.Core/KeyWait`: the key's message time against the
  clock as the list takes it, a wait over 50 ms, which is the 30 ms between a held arrow's repeats and one 16 ms
  tick of Windows' clock, rounded up), and at rest a list the user moves in then says its row in axKit's own words
  as well, after the focus event, interrupting, which NVDA cannot drop; the words are the row's text as the list
  shows it, one notification on the list, the event is Landed, the row is not among the window's recent actions
  (a row moved over is no action), and the log gets one line without content ("A list key waited for the window; the
  list said its resting row itself"), so that a user's own log says how often their window is held up. And after
  a quick run of keys the list says the row it rests on itself as well, once, when the keys have stopped (the
  maintainer's choice of 2026-12-17, "Say the row when keys stop", after runs that turned round and ended on a row
  already passed were still heard wrongly with NVDA): a run is two keys or more, each no more than 200 ms after the
  one before by their own message times (`AxKit.Core/KeyRun.GapMs`; quick taps are about 120 ms apart, a held
  arrow's repeats 30 ms, and a person who listens to each row takes 300 ms and more), and it is over when the same
  200 ms have passed without a key, so that nothing is said between two keys of one run. The words are the row's
  text, one notification on the list, interrupting, the event Landed, with no line in the log. Two things keep
  those words the last ones (both found by the pass with NVDA of 2026-12-19, in a question's list with the window
  held still around the arrows, where NVDA's last word was a row before the one landed on). The words said for a
  hold or for an end of the list do not end the run: a key that follows them within the 200 ms goes on with the
  run, and its row is said when the keys have stopped; ended there, that key was a single one left to the screen
  reader, and the list's own words for the row before it were what was heard last. And the pause must be counted
  by a window free to count it: when it is found over more than 50 ms late (`KeyRun.PauseHeld`, the gap and
  `KeyWait.FreeMs`), the window's thread stood still while it ran, and a key of the run can still be on its way,
  since NVDA holds a key back while it waits for a window; the pause is then counted once more before the row is
  said, once a run, so that a window that is always slow still says its row. The cost is known:
  where NVDA said the resting row itself, the row is heard twice, begun by NVDA and said again. A single key, and
  keys a person listened between, are left to the screen reader alone, but for a key at a list's end, which moves
  nothing: there the edge sound is followed by the row in axKit's own words (AX-8.6, the maintainer's answer of
  2026-12-16, "Yes, in every list"); a letter typed to find a row is one key,
  though Windows sends its press and its character as two messages, and Shift, Ctrl, Alt or the Windows key held
  with a key is no key of its own, so Shift+Down is one key. A run whose last key moved no row and has a
  word of its own, Space selecting the row right after quick arrows, ends without the row said: "Selected, 2
  selected" is the last word, and the row said after it would cut it off (found by axFile's first window script on
  2026-12-18). Every list class of the bundle
  holds it: `AxKitList`, and the control area's two lists, a question's answers, which cannot derive from it
  (`ListTests`). A window script's step `hold <after-ms> <for-ms>` holds the window's thread still around the next
  keys, which is how the checks reach that state (automation.md section 3, "A window held still"). A window script's step `burst` posts its presses at once with no pause between them, and `quick`
  presses them at a person's pace, a set number of milliseconds apart, as real keys with NVDA listening. `expect
  last` checks the window's own record of its last word, which must come after the last key and name the row the
  list rests on (the channel's `last`; `AxWorkflow.Core/LastWord`), and with NVDA listening NVDA's own last word as
  well: the last thing NVDA's capture add-on (`tools/nvda-capture`) logged it saying after the last key, once it is
  quiet, must name that row and no other row of the list and must not have been cut off (`AxWorkflow.Core/HeardLast`), and
  the step prints the timeline of the keys and of what NVDA logged (docs/axKit/automation.md section 3, "Fast keys and NVDA's last
  word"). What NVDA says after fast keys is owed a hearing until such a pass has run (docs/axKit/nvda-test-record.md).
- AX-7.15 **A window left and come back to has its focus where it was** (the maintainer's word of 2026-12-22): a
  window left (Alt+Tab away, another window brought in front of it, a hide) and come back to has the focus on the same
  control and at the same place in it (the same row of a list, the same caret and selection of a text) as when it was
  left, unless something the user did there or a question that arrived while it was away moved it on, and when that
  control is gone or hidden by then the focus goes where it goes after a notice whose control is gone (the window's
  `FocusTarget`, AX-6.5), with nothing said at the return but what the screen reader says of that control (no sound of
  a row). A hotkey window hides when another program comes in front and empties its field as it hides
  (docs/axOpen/SPEC.md AS-3.5), so its return by its key is a fresh showing in its field, by that window's own rule.
  Held by the window scripts `90-focus-comes-back.txt` of every app's folder (axChatCloud's `126-focus-comes-back.txt`
  and `127-focus-comes-back-in-a-question.txt`),
  each of which moves a row or the caret, leaves the window and comes back with the step `away`, and expects the focus
  where it was (docs/axKit/automation.md section 2).
- AX-7.16 **Everything a window tells the user is one record, broadcast by one bus and given out by one router**
  (not built; `docs/axKit/events.md`, sections 11 to 14 and 17, where each requirement says whether it is decided,
  directed or proposed). A window raises a kind of event at the door (root rule 13).
  - **Decided**, in the maintainer's sitting of 2026-12-24 (`events.md` section 9, points 8, 17 and 18): there is
    one bus, one a process, on the window's thread; what receives its events is a closed list written in code,
    with nothing added at run time, by a setting, by an app or by a file; every event carries its window, its
    asker, its time, its id and whether it is private or an AI's; a window's speech record holds only what that
    window said; and the bus is built as the first step of layer b of the framework (`docs/axKit/plan.md`, phase
    3), with nothing sent to any program until the route is built. This takes back "No message bus, no
    subscribers" of the decision of 2026-11-17 (`events.md` section 8).
  - **Directed and decided**, by the maintainer on 2026-12-25 (`events.md` section 9, points 20 to 22, 26 and 29),
    which refines the sitting's "five subscribers" and wins where the two differ. The bus is separated from what
    receives its events. The bus is a single thing that makes one canonical packet of each event and applies the
    base sanitizing, what no client at all may have, with the marks. It gives to a router, still inside axKit,
    which applies a filter for each client before it gives the packet: axKit's own handler, the component that
    plays and speaks alongside the screen reader, is given more than an outside engine (AX-7.17), its sibling,
    which takes the raw packets; a receiver may filter further by itself. No outside client is given what the
    handler alone may have: that guarantee is the router's filter, held by a test. Every event carries what
    produced it, one or more of ten steps, and one of seven consents, and one router table has a row for each
    path. (Eight consents since the night of that day: a consent of its own kind for his password, AX-11.25;
    `events.md` section 9, point 31.) The first four steps of the build, the tables, the speech queue as a plain class with a clock, the
    record made at the door and the sanitizing with its cases, go before layer b's sitting.
  - **Proposed**, the design around those, which the maintainer has not decided and which is settled at layer b's
    sitting before it is built. The event as one record, with its fields. The marks the bus sets and the filters
    read, so that no filter and no client works out an event's facts for itself. The router as one function with
    its two clients written in its body, and two paths, the plain one and the protected one, on which a protected
    app's event (AX-11.25) reaches the handler and no route: the handler first and at once, a route through a
    queue of its own, and no client holding the window's thread or another client (root rule 3). The augmentation
    handler as a component of its own with a contract, its inputs,
    its outputs, its states and what it never does: pure code in `AxKit.Core/Events`, with the record, the bus and
    the router, tested alone with a clock, and only
    what touches the devices and the screen reader in `AxKit.Forms`; its four parts are the sounds, the speech
    queue, the speech record and the log of events. The speech queue as one a window and the one place words reach
    the screen reader, joining what is said at one moment and holding what a window says before it is in front,
    each as it is heard today (AX-7.3). That what the screen reader reads by itself (the focus, a name, a value, a
    menu, a typed character, a title) is not raised as an event in 6 and is never recorded as said, with one
    exception, a list's resting row sent again after a burst of keys (AX-7.14), which is an event of the kind
    `landed`. The contract as data, four tables with the checks that hold the code to them (root rule 14), and the
    build in small steps. And that the move changes nothing a user hears.
  - **Since the maintainer's decisions of 2026-12-31** (AX-7.17), the schema of 6 has a place for each thing a screen
    reader reads by itself, found by an inventory of what it says that axKit does not raise. They are raised after 6
    (the assistant's reading, the maintainer's to change). The native controls stay, so that a screen reader reads them
    as before.
  - Until it is built, the door stands as `events.md` section 10 says it.
- AX-7.17 **Events out of axKit, and axKit without a screen reader** (not built, and built after 6, while the bus, the
  router, the handler, the schema and the sorting of every place are of 6; `docs/axKit/events.md`, sections 14 to 17,
  where each requirement says whether it is decided, directed or proposed). axKit sends no event to any program today,
  and none until a route is built, made by the user and turned on by the user. A route sends packets to a program on
  this computer that the user named, the engine: the router's second client (AX-7.16), and the only one outside axKit.
  - **Three places, with one job each** (decided by the maintainer on 2026-12-31; `events.md` section 9, point 35).
    axSettings holds all of the configuration: the rules of which apps, which kinds of event and which fields leave,
    as rows of the schema's own names, off at first, everything not named staying in. Each window applies the rules to
    its own events, in its own process, before anything leaves it. axNetwork does the transport alone: it holds the
    connection to the engine, a WebSocket on this computer, adds no filter, and is the one app that opens it. No other
    window opens a connection, so that every local app stays local (canon rule 1).
  - **What stands of the earlier decisions** (`events.md` section 9, points 9, 10, 13, 15 to 17, 19, 20, 22, 25 and 27).
    The engine listens; axKit connects out to it and opens no listening port. The engine is the sibling of axKit's own
    handler and takes the raw packets, never what the handler made of them and never what the handler alone may have.
    The packet's format has a number, a packet says what happened, never what to play or to say, and what is sent is
    JSON. An app is named in a route's rules by the user's hands, apart from the permissions of AX-11.18. How axKit
    knows the real engine: a key the user carries to the engine once, proved by both sides; the program Windows
    reports at the other end, agreed to by the user once; and every message sealed after the proof. Only sorted words
    are sent: every place that raises an event says what produced it before any route is built. Private, protected and
    AI-marked fields obey their bounds whatever a rule names. The engine may send back only its hello, and any other
    message ends the route until the user's hands turn it on again. A route runs no command, answers no question and
    changes no setting. How long it stays on is its own setting, whose default ends it at sign-out. One command in
    every window turns every route off, with no key until the maintainer asks for one (AX-11.29).
  - **A screen reader can be left out whole** (decided, the same day). A route is either a copy beside the screen
    reader, which is given everything as with no route, or the whole output, speech included.
  - **A protected app's events never leave** (decided, the same day: "Never, use a voice inside axKit"), to the user's
    own speech program neither. The protected apps' path of the router reaches axKit's own handler and no route, no
    rule can name a protected app, and its window hands nothing to axNetwork.
  - **axKit's own voice** (decided, the same day). It speaks the protected apps where axKit does without a screen
    reader, and comes in time for every window. One command in the axKit menu of every window turns it on or off for
    all of axKit at once, and the choice is kept over restarts; it is never set for one window. axKit never looks
    whether a screen reader runs, and nothing switches by itself, when the engine stops neither. While the voice is on,
    NVDA is quiet in axKit's windows; that is measured first, with a braille display. The setting that lets the
    protected apps give their text to no other program is AX-11.25's.
  - **The assistant's reading**, the maintainer's to change, settled at the route's own sitting (`events.md`, "axKit
    without a screen reader"). One choice in axSettings says how axKit speaks: a screen reader; the user's speech
    program, with axKit's voice for the protected apps; or axKit's voice for all; the protected apps speak while the
    choice is one of the last two, so that they are never read twice. Everything heard must be an event, or it is
    silent without a screen reader (AX-7.16). The hop through axNetwork is measured before it is built upon, speech and
    its stop go before everything else, and no key press waits for it. When the engine stops, a sound of its own says
    so, chosen by the maintainer's ear, and nothing else happens until the user's command. axNetwork keeps, shows and
    logs no word it hands on, only the kinds and counts, and takes them over the proved channel (AX-11.17). The network
    switch ends every route, and axKit's voice keeps working. axKit speaks for its own windows alone: Windows and
    other programs still need a screen reader.
  - **Proposed**, settled at the same sitting. The bound on words, applied by the router's outside filter from the
    marks the bus set, whatever a rule names: the word said before a question; a
    secret or anything read from one; a withheld notice's words; words raised while a notice withheld from
    programs is open or while the window is on a place of axKit's own folders; the shorter words kept for the
    recent actions; what Read never gives a program (AX-11.18: command lines the user typed, folder lists,
    agreements); and anything raised before the route was sending. How the user hears these words when the engine is
    the whole output is open (EV-16.15). Words that may be an AI's are marked as an AI's
    in the bus and leave only with the mark (root rule 11). While no route is sending in a window no outside view is made there.
    Making a route, every change of its rules and turning it on or off are the user's hands' alone, withheld
    from every outside door, and each change is said in its window and written in that app's log.
  - AX-7.3's rule that nothing speaks on a plain arrow key is a rule beside a screen reader. axKit's own voice must say
    what the arrows reach, so that rule gains its exception when the voice is designed.
  - When the route is built it joins the page of the outside calls (B-17), as axNetwork's, and `PRIVACY.md` says it in the
    same commit.

## 5. Architecture

### 5.1 Projects and references

```
src/AxKit/            executable (net10.0-windows): Program (crash handling, version, log start, dispatch), icons
src/AxKit.Core/       class library (net10.0), no WinForms, unit tested
src/AxKit.Forms/      class library (net10.0-windows), WinForms pieces the apps use: the window base, the kinds of
                     window and the shared controls (AX-6.2)
src/<Project>/        class library (net10.0-windows) for each app: <Project>App, its window, <Project>Keys, HelpText
src/<Project>.Core/   class library (net10.0) for each app: its pure code (axDown has none: its pure code is AxKit.Core's)
tests/AxKit.Tests     the shared projects' tests and the bundle's own checks of the sources
tests/<Project>.Tests for each app with a .Core project
```

Every app's folders, by its project name, are in `docs/axKit/apps.md`, written from `Dispatch.Apps`.

References point one way: `AxKit` references every app; an app's window project references its own `.Core`,
`AxKit.Core` and `AxKit.Forms`; an app's `.Core` references `AxKit.Core` and never `AxKit.Forms`; the shared projects
reference nothing of the apps. `tests/AxKit.Tests/LayoutTests` reads the project files and fails when this is broken,
and `InventoryTests` fails when an app lacks one of its places (5.3 M1, `adding-an-app.md`).

The .NET version is one property, `AxKitDotNet` in `Directory.Build.props`, from which every project's
`TargetFramework` is built (`$(AxKitDotNet)` for the pure projects, `$(AxKitDotNet)-windows` for WinForms), and the SDK
band is `global.json`, which the workflows read too. .NET 10 is an LTS release supported until
November 2028; the move to the next LTS is those two files and a run of the tests (`docs/axKit/longevity.md`).

### 5.2 Documents

```
CLAUDE.md               the map of the bundle and its rules (short); each project has its own CLAUDE.md with its notes
README.md, CONTRIBUTING.md, SECURITY.md, PRIVACY.md, GOVERNANCE.md, CODE_OF_CONDUCT.md, THIRD-PARTY-NOTICES.md   the repository's own pages (AX-4.5)
docs/axKit/              SPEC.md (this), README.md (the zip's guide: install, the apps, uninstall), adding-an-app.md, plan.md,
                        nvda-test-record.md (what every NVDA pass found; when
                        each goal last passed is in workflow-record.json)
                        and longevity.md (the practices for the years ahead); a finished review, inventory or
                        report is deleted and stays in the git history
docs/<app>/             SPEC.md, user-guide.md (embedded by the app's project), nvda-test-plan.md, for each app of section 3;
                        docs/axChatCloud also stream-mode.md, docs/axDown also tutorial.md
```

### 5.3 Modularity rules

- M1 One app, one set of folders: `src/<App>`, `src/<App>.Core`, `docs/<app>/`, `tests/<App>.Tests`. Nothing of the
  app lives elsewhere.
- M2 References point one way (5.1), enforced by a test.
- M3 Shared code moves on the second use, unchanged where possible, one piece per commit.
- M4 Notes next to the code: `src/<Project>/CLAUDE.md` holds that project's gotchas and points to its spec. Claude
  Code reads a nested `CLAUDE.md` when it works on files in that folder. The root `CLAUDE.md` is the map and the
  bundle rules, about 60 lines.
- M5 One spec per app, complete on its own; the bundle spec covers only what crosses apps and the accessibility
  rules (AX-7), which app specs cite by number. In axChatCloud's code and documents, "SPEC.md" means
  `docs/axChatCloud/SPEC.md`.
- M6 One version, one changelog with app prefixes, one release.
- M7 An app's texts belong to the app: its user guide is embedded by its own project, its F1 text lives in its
  `HelpText`, its usage text in its `StartupOptions`.
- M8 A new app follows `docs/axKit/adding-an-app.md`.
- M9 Keys live in tables (AX-8): one bundle-wide table in `AxKit.Forms`, one table per window; a key is changed in its
  table and nowhere else.

### 5.4 The Windows APIs depended on

Every call into Windows outside WinForms is behind one file, listed here with what it is for and what to do when
Windows retires it (`docs/axKit/longevity.md` 3.6; the list is checked against Windows' deprecation notices once a
year, section 5 of that page). WinForms itself (the EDIT control, the menus, the status bar, the ListBox, the common
dialogs) is .NET's, shipped inside the executable, and every project is marked as Windows code for the analyzer
(`Directory.Build.props`).

- **ConPTY**, `kernel32` (`src/AxKit.Core/Pty/PtyHost.cs`): `CreatePseudoConsole`, `ClosePseudoConsole`,
  `CreatePipe`, `CreateProcess` with a thread attribute list, `GetStdHandle`, `SetStdHandle`, `WaitForSingleObject`,
  `GetExitCodeProcess`, `TerminateProcess`, `CloseHandle`. The console axChatCloud and axTerminal run their programs
  in. Windows 10 1809 and later: the one API without a fallback, hence the Windows requirement (axChatCloud's FR-13.1
  names it when it is missing).
- **`GetACP`**, `kernel32` (`src/AxKit.Core/TextDocument.cs`): the system code page, for a text file that is neither
  UTF-8 nor UTF-16 (axDown's AD-3.1). Stable; `Encoding.Default` is no replacement, being UTF-8 on .NET.
- **`StrCmpLogicalW`**, `shlwapi` (`src/AxKit.Core/NaturalOrder.cs`): Explorer's order of names, numbers compared as
  numbers, for axFile's entries and axMedia's queue. Stable; the fallback is a comparer of our own under the same
  tests.
- **The window calls more than one file makes**, `user32` (`SendMessage`, `PostMessage`, `SetForegroundWindow`,
  `GetForegroundWindow`, `IsWindowVisible`, `GetWindowThreadProcessId`, `GetFocus`, `GetWindowRect` in `src/AxKit.Forms/User32.cs`,
  declared once and used through `using static`): the bullets below name the file whose call it is.
  Stable.
- **The EDIT control's messages**, `user32` (`GetCaretPos` in `src/AxKit.Forms/EditKeys.cs`, `SendMessage` from
  `User32.cs`, `TranscriptView.cs`'s own `SendLineMessage`): line and caret positions and the scrolling of the views. As
  old as Windows; WinForms' TextBox is the same control.
- **`FlashWindowEx`**, `user32` (`src/AxKit.Forms/ConversationForm.Signals.cs`): the taskbar flash when Claude, the
  shell or a reply of axChatLocal's wants attention while the window is in the background. Stable; without it the sounds remain.
- **`SetWindowDisplayAffinity`** and **`GetWindowDisplayAffinity`**, `user32` (`src/AxKit.Forms/AxKitForm.cs`, their one file; set by
  `OnHandleCreated`, read for the automation channel's `state` and Copy diagnostics): axPass's and axClipboard's
  windows left out of pictures of the screen (AX-11.14), `WDA_EXCLUDEFROMCAPTURE`, which Windows before version 2004
  takes as `WDA_MONITOR`; `WDA_MONITOR` is asked again only where the first is refused. Stable; where Windows refuses
  both, the window opens as it is, in the pictures, and says so once.
- **The window list**, `user32` (`EnumWindows`, `GetWindowText` and `GetWindowTextLength` in
  `src/AxKit.Forms/BundleWindows.cs`, `ShowWindow` in `src/AxKit.Forms/WindowMenu.cs`; `GetWindow`, `IsIconic`,
  `GetWindowThreadProcessId`, `IsWindowVisible`, `SetForegroundWindow` and `PostMessage` from `User32.cs`): the Window
  menu's list of the bundle's windows and the switch to one. Stable.
- **`WM_COPYDATA`**, `user32` (`SendMessageTimeoutW`, `AllowSetForegroundWindow` in `src/AxKit.Forms/AppMessage.cs`;
  `GetWindowThreadProcessId` from `User32.cs`): the hand-over from a second start to the open window of axMedia or
  axRead (AX-7.2). Stable.
- **`RegisterHotKey`**, `user32` (with `UnregisterHotKey`, `IsWindow`, `GetKeyState`, `PeekMessageW` in
  `src/AxKit.Forms/HotkeyForm.cs`; `GetForegroundWindow`, `SetForegroundWindow`, `IsWindowVisible`,
  `GetWindowThreadProcessId`, `SendMessage`, `PostMessage` from `User32.cs`): axOpen's and axClipboard's system-wide key,
  registered on a message-only window before the window is made, and the foreground given back (AS-1.1, AS-4.1). Stable.
- **`waveOut`**, `winmm` (`waveOutOpen`, `waveOutPrepareHeader`, `waveOutWrite`, `waveOutReset`,
  `waveOutUnprepareHeader`, `waveOutClose` in `src/AxKit.Forms/Sounds.cs`): the earcons, each a buffer queued behind
  the one playing. Legacy, kept by Windows for compatibility (`PlaySound` and .NET's `SoundPlayer` rest on it); the
  fallback is WASAPI through COM in the same file.
- **`SHFileOperationW`**, `shell32` (`src/AxFile.Core/FileOperations.cs`): copy, move, rename, delete to the Recycle
  Bin, with the shell's own progress, conflicts and undo (axFile's AF-4). Superseded by `IFileOperation` (Vista),
  still shipped; the fallback is `IFileOperation` through COM, in the same file.
- **The shell's folders and menus**, `shell32`, `shlwapi`, `user32` (`SHGetDesktopFolder`, `SHParseDisplayName`,
  `SHBindToParent`, `SHGetKnownFolderIDList`, `SHOpenWithDialog`, `ShellExecuteExW`, `StrRetToBufW`, the
  interfaces `IShellFolder` and `IContextMenu`, and the menu functions `CreatePopupMenu`, `TrackPopupMenuEx`,
  `GetMenuItemCount`, `GetMenuItemID`, `DestroyMenu` in `src/AxFile/Shell.cs`, `PostMessage` from `User32.cs`): an entry's Windows
  menu, Open with, Properties, Eject (AF-4.7). Stable: the interfaces Explorer itself is built on.
- **`shell:AppsFolder`**, `shell32` (`SHCreateItemFromParsingName`, `SHGetKnownFolderPath`, the interfaces
  `IShellItem` and `IEnumShellItems` in `src/AxOpen/AppsFolder.cs`): the Start menu's programs for axOpen
  (AS-2.1). The folder's parsing name is not promised by Microsoft; the fallback is the Start menu's shortcut folders
  (the user's and the common one), which lose the Store apps.
- **`SetCurrentProcessExplicitAppUserModelID`**, `shell32` (`src/AxKit/Program.cs`): one taskbar group per app
  (AX-1.6). Stable.
- **`Shell_NotifyIconW`**, `shell32`, with `OpenInputDesktop`, `GetThreadDesktop`, `GetUserObjectInformationW` and
  `CloseDesktop`, `user32` (`src/AxKit.Forms/BackgroundNotice.cs`): the words of a hotkey window that is not in front,
  as the notification area's balloon, which Windows 10 and 11 show as a notification (AX-7.3e); nothing from a desktop
  that is not the one in front. As old as Windows; the balloon a notification since Windows 10. No package identity
  needed, which a toast would need; the fallback is the sound alone.
- **MFPlay**, `mfplay` (`MFPCreateMediaPlayer`, the interfaces `IMFPMediaPlayer`, `IMFPMediaItem` and
  `IMFPMediaPlayerCallback` in `src/AxMedia.Core/MediaPlayer.cs`): axMedia's playback. Its documentation carries a
  deprecation notice while it is still shipped, Windows 11 included; the fallback is the Media Session (AM-D5),
  behind the same seam.
- **UI Automation notifications** (`AccessibleObject.RaiseAutomationNotification`, WinForms over
  `UiaRaiseNotificationEvent`, in `src/AxKit.Forms/Announcer.cs`): everything the apps say (AX-7.3). Windows 10
  1709 and later; NVDA has read them since 2018.
- **The package identity**, `kernel32` (`GetCurrentPackageFullName`, `GetCurrentApplicationUserModelId`,
  `GetCommandLineW` in `src/AxKit.Core/PackageIdentity.cs`): whether this process runs from the MSIX package, the
  Store's copy, which of the package's entries started it, and the console command it was started through, the
  command line's first word as Windows holds it, which .NET replaces by the program file's path (AX-13.2). Windows 8
  and later, the command line as old as Windows; stable. Without them every copy would behave as the zip's, which is
  the fallback.

## 6. Design decisions

- **B-1 One executable with a verb per app.** A self-contained .NET executable carries the runtime, about 70 MB; one
  per app would multiply the download, and two executables sharing a runtime folder would need a multi-file publish
  or an installed .NET, which the project has always avoided. One executable keeps the zip, the installer, the Apps
  entry and the updater as they are. A later app is another verb.
- **B-2 Apps are class libraries with one entry point.** `AxKit`'s `Program` stays the only `Main`; each app is
  `<App>App.Run(args)`. One process shows one window; that keeps the apps apart for the taskbar, Alt+Tab and NVDA.
- **B-3 Shared code moves on the second use, unchanged.** Nothing is generalised on a guess, and moving code as it is
  kept axClaude's behaviour identical when it became one app of the bundle (G5).
- **B-4 Names.** The bundle is axKit (Axit from 2.0.0 to 4.0.0, B-16); the apps keep their names; Start entries are
  `axKit <App>` so that the bundle name groups them and the app name is still a word that search matches.
- **B-5 Settings and logs per app, under `AxKit`.** One folder for the bundle, one file per app, so an app's settings
  code knows only its own record. The settings file of axClaude 1.x is not taken over (AX-5.2).
- **B-6 A bridge release before the rename.** The 1.6.0 updater finds a release's zip by its `-win-x64.zip` ending
  but refuses a download without `AxClaude.exe`. 1.7.0 relaxes that check, so every installed copy can take the 2.0.0
  update instead of failing with an error.
- **B-7 The GitHub repository is renamed with the 2.0.0 release**, to `Axit` then and to `AxKit` with 5.0.0 (B-16).
  GitHub redirects the old web and API addresses, so installed 1.7.0 copies still find the releases;
  `UpdateCheck.Repository`, the installer and the guides then name the new address.
- **B-8 `axkit` without an argument starts axChatCloud on the current folder.** That is what `axChatCloud` does, and a
  console inside a project is where the command is typed. The usage text is one `--help` away. The assistant's
  recommendation of 2026-12-31, not the maintainer's word: a bare `AxKit.exe`, the Store's first Start entry and the
  bare word `axkit` in a console open axOpen, since it is the list of the apps and needs no program installed. A
  folder, a file and an option go where they go today (AX-1.2). Until that is decided and built this decision stands
  as written.
- **B-9 No silent default program.** Windows protects the user's choice of default program; an installer cannot set
  it without a prompt. axDown is registered as a program for its file types and offered in the right-click menu; the
  guide says how to make it the default in Settings, Default apps.
- **B-10 Plain code only.** Plain classes, static methods, records for data, one way to do each thing. No dependency
  injection, no interfaces with one implementation, no reflection beyond the two reads WinForms needs, no source
  generators, no NuGet packages. This is what lets a smaller model make a change without reading the whole code.
- **B-11 Releases go from `main`; larger work runs on a branch.** `main` is always releasable; a branch merges when
  its NVDA checks have passed.
- **B-12 Keys are tables, in two kinds.** Several windows will want the same letters, and a key that means one thing
  in one window and another in the next is what a screen reader user feels first. Every key is either bundle-wide or
  window-specific (AX-8); the tables make a collision visible in a test and a change a one-line edit, which is what a
  smaller model needs when the keys have to move.
- **B-13 The notices and the question area are shared, not copied.** They work and they are what the user knows;
  every window asks the same way (AX-6.4).
- **B-14 An axKit menu instead of tabs.** One window holds one file or one conversation (B-2). Tabs in one window
  are not used for an editor of several files: a tab needs a
  modified state of its own, a close of its own against the window's, a title and a status bar that follow it, and
  keys whose meaning changes with the tab under the user's fingers, the thing a screen reader user feels first (B-12).
  The Window menu (AX-9) gives the one thing tabs give, a list of what is open in one place, by recency and by app;
  Windows' own order of its windows is the recency, so nothing is stored or kept in step, and Alt+Tab is unchanged.
- **B-15 Local first (2026-10-18; rewritten 2026-12-31).** The apps are tools over files, folders,
  repositories and a shell on the user's machine, and they stay useful on a plane or behind a firewall. What that
  means for each app is the canon's: local or connected, whole (rule 1); axHelp local, with no AI (rule 4); every
  connection a door of axNetwork's, every AI a door of axAI's ("Two doors, held hard"); decided, not built. As built: every
  standalone app works entirely offline, the access layers work offline except for what their programs reach on the
  user's command (AX-11.11), every network request of axKit's own can be turned off without loss of any app's utility,
  and the update check is the only call a window makes on its own (G6; the four places are AX-11.11's). The AI help
  every window calls (Shift+F1, `docs/axKit/ai-help.md`) is retired (rule 5): it is built until the commit that takes
  it out, and no feature depends on it.
- **B-16 The bundle is axKit (2026-11-05, 5.0.0).** Axit, its name from 2.0.0 to 4.0.0, is a commercial product's name
  elsewhere, so the bundle took a new one before applying for code signing: ax, the
  prefix every app carries, and kit, the kit of them; checked free of software products, packages, GitHub names and
  trademarks. Written axKit where it is shown, spoken or written, as the apps are (axChatCloud), and AxKit in code,
  files, paths, namespaces, registry names and the program file (`AxKit.exe`), as the apps' code is (AxChatCloud): the
  console command `axkit`, the settings folders `%APPDATA%\AxKit` and `%LOCALAPPDATA%\AxKit`, the Explorer submenu
  `Open with axKit`, the MCP server `axkit` with the tools `axkit_…`, the repository `KyleKeane/AxKit` (the old address
  redirects). The rename was one pass over every file, path and name, and the version a major one, 5.0.0: the program
  file, the install folder and the zip's name changed, so an installed Axit cannot update into it on its own (AX-2.6)
  and is installed over with `install.cmd`, its settings moving on the first start (AX-5.4). B-6 had a bridge release
  for 1.7.0; none could serve here, since the updater of 4.0.0 trusts a release's files only under the old repository
  address, which GitHub rewrites for every release once the repository is renamed. The recorded fixtures keep the
  name of the folder they were recorded in.
- **B-17 Every outside call is listed from the sources (2026-11-05).** Everything axKit reaches outside its own
  process, the network requests of its own code, the programs it starts and the pipes it opens, is on one page,
  `docs/axKit/outside-calls.md`, written by `tools/outside-calls.ps1` and never by hand: by what is reached (GitHub,
  Claude Code, Git, the shells, KeePassXC, the installers, Windows, the user's programs, axKit itself, the pipes of
  axKit Tools, the test automation's pipe), each with what it is, where it is (the program file or the endpoint), how axKit
  reaches it, what it may reach in turn and its documentation, then every call under it with its app, file and line,
  the function it stands in, the function it calls and what the call does for the user; and the functions themselves,
  where each is defined and used, and what is watched for and not used. The script finds the calls by the functions
  that reach outside (.NET's HttpClient, Process.Start, the bundle's ProcessRun and PtyHost, Windows' CreateProcess,
  ShellExecuteEx, IContextMenu.InvokeCommand, SHOpenWithDialog and StartService, the named pipes, the MCP server's
  standard input) in every `.cs` file under `src`, and reads each call's explanation from the comment it carries, on
  the line above it or at its end: `// Outside call, <kind>, <what is reached>: <what it does and why>`, the kind one
  of network, program and pipe, what is reached a key of the script's table (several, separated by commas, for a
  shared piece). A call without that comment, with the wrong kind or with an unknown key fails the script; `build.yml`
  runs it with `-Check` on every push, which also fails when the page is not what the sources give; `release.ps1`
  writes the page before the tests and commits it with the release, so it is exact at every tag. A new way of
  reaching outside joins the script's table of functions, a new program or service its table of targets, in the same
  commit as the code. Why: the user asked (2026-11-05) for the interface between axKit and the programs and services
  it works through to be defined, audited and watched automatically, so that a call added later cannot go unlisted;
  `PRIVACY.md`, `SECURITY.md` and the README stay the plain-language statements and link to the page (AX-11.11, G6).
- **B-18 "New line" is said by the field, in every window, behind one setting (2026-11-11).** The user decided on
  2026-11-11 that the line break is spoken everywhere a key puts one into a text. The details, decided on the user's
  word to use best judgement: it lives in
  `AxKitTextBox`, the edit control under every field, so that every field has it by being made and no
  window repeats it; it is said by comparing the text before and after the key rather than by the key alone, since the
  same Enter sends, opens or presses a button elsewhere; it goes through the window's one announcement and does not
  interrupt; the words are "new line", lower case, NVDA's own word for a line break; the setting is on by default and
  is one for the bundle, in the theme file's display settings beside the editors' word wrap (TH-6.4: a setting the user
  wants the same in every window is a key there, never a setting per app), with its item in every window's Options,
  Text, since it is about the text. Pasted text with line breaks is said by the paste's own sentence ("Pasted, 3
  lines", AX-7.3), not as new lines.
- **B-19 One bar of eight menus in every window, and Context follows the focus (2026-11-11).** The user's choice:
  one menu whose items follow the focus, beside an Actions menu whose items never change, in every app with a
  selection and in the editors and the consoles too; and the whole bar fixed, "Session, Actions, Navigation, Context,
  Options, Window, axKit, Help", each with its letter, every other menu folded into these by what its items do
  (AX-9.1). Why: the same menu in the same
  place with the same letter in every window is what a screen reader user learns once; a menu that is greyed out is
  skipped by the keys and read as nothing, while Context with one item saying why tells the user where they are; and
  the commands of the focus in one menu let Shift+F10 mean the same thing everywhere. The window base builds the bar
  so that no window can drift from it. One exception, the maintainer's of 2026-12-14 ("the claude code specific
  things need a home of their own that can change if i use a different backend in axchatcloud"; his answer: "A menu
  named Claude Code"): a window over an outside program has a ninth menu, named for the program, between Context and
  Options, so that what changes with the program lives in one place and the eight stay the same in every window
  (AX-9.1).

## 7. Status

What each release brought is `CHANGELOG.md`, one section per version, and the release notes on GitHub.
