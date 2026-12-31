# The app kit: one command list per window, one place for an app

The kit is as much reusable, composable infrastructure as possible, so that a future app is light and is made through
easy processes that never touch the shared code unless the app brings a new control or interaction (the user's
request of 2026-10-24). Requirements AK-n.m.

## 1. An app

What an app is, a window type filled in with its data, its commands, its keys and its talk with the program under it,
is `framework.md` (section 1 and FW-6); the steps of a new app are `adding-an-app.md`. This page holds what the kit adds: one
command list per window (section 2) and one place for an app (section 4).

- AK-1.2 **Registered once**: its line in `Dispatch.Apps` and a `tools/new-app.ps1` run, which writes the folders, a
  first window on a window type, the documents as stubs and the places that must stay text or code (AK-4.2).
  Everything else reads `Dispatch.Apps` (AK-4.1).

## 2. Commands: one list per window

- AK-2.1 `Command(Label, Key, Run)` with `When` and `Mark` (`AxKit.Forms/Command.cs`): the menu's label with its
  letter, the key (from the window's key table, so that the collision test keeps static data), what runs, where the
  key acts (`When`: the list has the focus, the field has it; null for anywhere; the menu item always runs), and its
  mark for axKit Tools (read, open, change, act; `mcp.md` MC-3.1; the marks are `AxKit.Core/CommandMark.cs`, where the pure gate
  decides by them).
- AK-2.2 **Three ways an item is made, each with its mark** (not built: menu specifications, `MenuSpec`, and a scope
  per command, which no app needs): `Add(menu, command)` for a command, which
  makes the item, handles the key and gives the item the command's mark; `Item(text, action, key, mark)` for an item
  whose key another command of the list handles (the item apps' Context menus, whose keys are `ItemForm`'s shared
  commands), the mark a required argument; and `CommandPalette.Marked(new ToolStripMenuItem(...), mark)` for an item
  made where the menu is filled (a list of drives, programs, shells, apps). `Toggle` and `ChoiceItems` mark a setting
  change unless told otherwise; `Toggle` also keeps its item from axKit Tools, a setting being the user's (`mcp.md`
  MC-7.0), as the whole Options menu is. A submenu that only holds items needs no mark. `Item` also gives its item the
  key as a value (`CommandPalette.Keyed`, `user-workflows.md` WF-2.1), which covers every command made by `Add`
  as well; an item made by hand that shows a real key is given it in the same way where it is made (Send a report,
  Say the status), and `CommandPalette.KeyOf` reads it. The text an item shows for its key is never parsed: an item
  whose text describes a place ("Alt+F4", "Enter in the message field"), or whose key is the focused control's own
  (the editor shell's Cut, Copy, Paste and Select all), has a key text and no key as a value.
- AK-2.3 **The window base builds from them**: the menu bar with the bundle's frame, the same eight menus in every
  window (SPEC AX-9.1, B-19, put together by `AxKitForm.PlaceMenuBar`): Session (S, what the window
  holds, ending in Exit), Actions (A, what the app does, the same wherever the focus is), Navigation (N, the moves and
  the finds), Context (C, what acts on the focus, `ContextBarMenu`, opened by Shift+F10, AX-9.11), Options (O, the
  app's own settings, then Text, General and Developer), Window (W), axKit (K) and Help (H); an item goes in one of
  them by what it does, and an empty one of Actions, Navigation and Context holds one item that says so; the key
  handling (the window's own keys first, `ProcessWindowKey`, a rename box's or a state's; then `RunCommandKey`, which
  runs the first command of the list, in the order the window added them, whose key it is and whose `When` holds;
  then the focused control's); the F1 text (the bundle's section, the app's commands from their help, a short
  hand-written paragraph for the controls' own keys); the command palette (it already reads the menus). Menu, key, F1,
  palette and axKit Tools read the one list, so a command made once is in each of them. Not yet in every case: a key
  with no menu item that does what a menu item does is a row of its own in the command inventory beside the menu's
  row, a twin whose contract (AK-2.7) can differ from it; bringing the twins to one command is open work of phase 3,
  layer a (`plan.md`, the API's doors). The key test (bundle AX-8.12) reads the same list: each key press is said with the command the list would run for it where the focus is, and for a key a control handles itself the window may say what it does (`KeyTestOwn`).
- AK-2.4 Tests from the data: every command's key is in the F1 text; no key equals a bundle key; every command states
  its mark, and the act commands and items that start a program or reach past the window are pinned
  (`tests/AxKit.Tests/CommandMarkTests`, `mcp.md` MC-D7); no menu item with a click is made without a mark (the same
  tests, read off the sources, and the compiler for `Item`). And from the built window: `check commands`, which every
  app's first script asks (`AxKitForm.CommandProblems`), fails on a command that
  never runs (an earlier command has its key everywhere, or under the very condition it has itself: its row would
  name a key that does the other command), on any entry of the menus as they stand that states no mark, however it
  was made, and on a control the keyboard reaches with no accessible name (an edit field, a list, a drop-down, a tree,
  a button without text). A shared piece that adds
  its keys after the app's own leaves out a key the app has given to a command (`KeyTaken`).
- AK-2.5 **One source, every reader the same** (the user's rule of 2026-11-13: parity between the menus, the settings,
  the command palette and axKit Tools, with as few exceptions as possible, each one deliberate and for security).
  The menu bar is the one source of what a window can do: every command, every setting (a check item or a choice),
  and every list a menu fills as it opens (Open recent, Open windows, Recently closed). The palette, the
  `axkit_window_commands` and `axkit_window_run` of axKit Tools, the F1 text and the tests all read it through one function,
  `CommandPalette.Entries`, whose entries each have their name, menu path, key, checked state and mark
  (`CommandPalette.Commands` is the palette's lines made from them, which the palette and the channel's `menu` and
  `commands` take through `AxKitForm.MenuLines`, each line clicking its item through the window's one click,
  `AxKitForm.ClickFor`).
  A command of the list keeps its own mark (AK-2.1); an item that is not one takes its kind's: a setting is change, a
  recent file or window is open, Recently closed is open. Nothing is added to one reader alone: a new action is a menu
  item, and it is in all of them at once. No reader has entries of its own (AK-2.6; `SPEC.md` AX-10.5).
  One more reader (`user-workflows.md` WF-2.3 to WF-2.5): the automation channel's `commands data`,
  the window's commands as data (`AxKitForm.CommandRows`, `AxKit.Core/CommandListing`). It reads the same entries,
  each with its key as a value in the words a script presses (`BundleKeys.Chord`, `AxKit.Core/KeyChord`), adds the
  keys of the command list that have no menu item, folded by label, and says for every row which chord would run it
  at this moment. It is the listing a script's step names a command by, and the one the command inventory
  (`docs/axKit/window-commands.json`) and the workflow reference for people are written from (WF-2.6, WF-7); `choose` runs one entry by exactly its name and its menus, as a run through axKit Tools finds it
  (`CommandPalette.Find`).
  Where the rules are read together, who may run a command of which mark and what the user hears, is the table of
  `command-language.md` section 3. The table is one pure function with its tests,
  `AxKit.Core/CommandGate.Decide(origin, mark, state)` and `tests/AxKit.Tests/CommandGateTests`; a run through axKit
  Tools asks it (`AxKitForm.McpRunCommand`), and for the user's key, menu and palette it describes what WinForms' message
  handling and the key test's filter enforce (`command-language.md` CL-3.2, CL-4.9).
- AK-2.6 **The exceptions**, all here and nowhere else, each for security:
  1. axClipboard, axPass and axChatLocal, the sensitive apps, answer nothing through axKit Tools but while the user has opened that window
     to axKit Tools from it, and no tool opens one (MC-4.3, MC-4.6): the clipboard, secrets and a conversation that
     stays on this computer, one field (`Dispatch.App.Holds`), and the class secret in the table of each app's
     kind of data (`Dispatch.App.Data`, shown in `apps.md`);
     every other app answers by its own switches, read and control.
  2. An act entry asks the user before axKit Tools run it, naming its target (MC-7.3).
  3. The menu of axKit Tools and AI help's two settings are never offered through axKit Tools: a client never widens its
     own access. Withheld are the whole submenu axKit, axKit Tools, with everything in it (this app's two switches or
     a sensitive window's one item that says where its door is, the three for all apps, Add axKit to Claude Code,
     Read the log;
     `AxKitForm.CreateMcpMenu`), a sensitive window's Session, Open and Close this window to axKit Tools
     (`AxKitForm.AddSessionDoor`), and of AI help Use Claude in axKit and Folders Claude may read (`AxKitForm.Ai.cs`;
     `mcp.md` MC-7.1). The command palette itself, whose Run would click any item as the palette's own, and the whole
     axKit menu and Window menu, which reach other apps and windows, are withheld too, where the bar is made (`AxKitForm.PlaceMenuBar`): a tool reaches other apps through
     `axkit_windows` and `axkit_open` alone, and a command a tool's run sets off is asked at the gate as the tool's.
     What marks a click as the run's (`AxKitForm.InToolRun`) holds for the run's own thread and time: a click posted,
     timed or awaited from inside a run takes the runner at the call and carries it, as the palette's Run does (a click
     posted bare would run after the mark is put back, as nobody's), or it is not the run's. Withheld too, not for
     access but for the user's paths: Help, About, Licence, whose list of agreements holds the folders, repositories
     and files the user said yes to (`SPEC.md` AX-11.5a), and its notice's text (`mcp.md` MC-6.5).
  4. A setting changed through axKit Tools is said in the window like any command it runs (MC-5.1); the consent and
     access settings of AX-11 are under exception 3.

  Decided 2026-12-31, not built: a protected app's window answers no tool at all, opened or not (rule 11 of
  `apps-of-7.md`), AI help and its settings go (rule 5), and Add axKit to Claude Code moves to axAI.

  Not security, and kept as few as possible: axFile's Drives and the Open with submenus are filled only when opened,
  since reading them can stall on a network drive or the shell's handlers; the menus themselves and their keys work.
  No reader has entries the others have not: the command palette holds commands only, in every app, never a
  window's own entries such as axFile's files and folders, which no menu, tool or listing has (the maintainer's
  decision, 2026-11-23; `SPEC.md` AX-10.5); a row is found with the navigator's filter or by typing its first
  letters.
  The palette reads every menu, the recent lists included; `axkit_window_commands` and
  `axkit_window_run` read the same entries (`AxKitForm.ToolEntries`); exception 3 is `CommandPalette.NeverForAxKitTools`
  on the menus it covers; marks are given where items are made (`CommandPalette.Marked`: a command's through `Add`,
  `Toggle` and `ChoiceItems` change, the recent lists and the Window menu open, axChatCloud and axTerminal act). Every
  menu item states its mark: act wherever an item reaches outside its window (a file deleted or written elsewhere, a
  program started, the clipboard, the network, keys sent to Claude Code or a shell, another account's settings) and
  wherever there is doubt; an item with no mark is a failure of the tests and of `check commands`, not a silent
  default.
- AK-2.7 **The API: the catalogue as a contract** (the maintainer, 2026-12-22: "the menu just runs the api call and the
  mcp just runs the api call and hotkeys just run the api ... i would want parity across all of these"; `plan.md`,
  phase 2, lock 1). Every command of the command inventory (`window-commands.json`, which the window runs write from
  `CommandPalette.Entries` and the command list) has one contract, written as data and never by hand:
  - *takes*: `none`, `path`, `name` or `free` (`AxKit.Core/TextTaken`, the command's `Text` or `TakingText`), or
    `choice`, an item that is one of named values: a setting's check item, on or off (`Toggle`, every item that checks
    on its click, or a check the window keeps itself: Word wrap, Keep a log of events, the sounds of Options, Text), or
    one value of a group (`ChoiceItems`, a shell, a wait); the inventory's `choice`, which the window lists
    (`CommandPalette.IsChoice`, `user-workflows.md` 5.2). An item whose check the window keeps says so where it is made
    (`CommandPalette.AsChoice`, data alone); one that does not takes `none`.
  - *gives*, what it gives back as data beside its words: `words` (nothing beyond what the window says and the notice it
    shows, which every run gives), `place` (where the window stands after it), `state` (the window's state after the
    change) or `setting` (a setting's new value). From the code first: a choice gives `setting`; a menu item that moves
    the caret or the row gives `place` (the inventory's `moves`, declared where the command is made, `Command.Moves` or
    `CommandPalette.Moving`: the editors' Navigation, the conversation window's Find, axList's search and query), so the
    same move by its menu item and by a key alone gives one answer; a key with no menu item that moves gives `place`,
    one that reads `words`; else by its mark: read `words`, open `place`, change `state`, act `words`; then the
    exceptions, each by its app, its command and its reason (axMedia's Play, pause or resume, marked open, gives the
    playback's state). The marks stay as they are: read is the gate's word for what a command changes (security rule
    SR-7), and moving the caret changes nothing of the window's. No command gives more than its words and the notice
    yet: the kinds are what the doors of phase 3 hand back, and a command whose result becomes its own data changes its
    kind here first.
  - *mark*: read, open, change, act, as the code states it (AK-2.1, AK-2.5).
  - *doors*: the menu, a key, the command palette, axKit Tools and the command line, each with its closed list of
    reasons for a command it does not reach: a key with no menu item has no menu and no palette line (`keyAlone`), a
    command with no key at all has no key (`noKey`; a key the menu shows only as text, Alt+F4, counts as a key); axKit
    Tools withhold for a reason of `AxKit.Core/WithheldReason`, as the inventory writes it (`CommandPalette.WithheldWhy`,
    one source); the command line is an outside caller under the same lock, so a command withheld from axKit Tools is
    withheld from it for the same reason, the Options menu whole among them as a setting, and every other command is
    `notBuilt` until phase 3 builds it.

  The closed lists, the result of each mark and the exceptions are `docs/axKit/api.json`; everything else is the
  code's, through the inventory. `tools/AxAutomate/ApiContract` joins the two into one line a command and names what
  disagrees (a field outside its list, a row withheld from a door with no reason of that door's, an exception that
  names no row or equals its default); `tests/AxWorkflow.Tests/ApiContractTests` holds it, and `tools/api-page.ps1`
  writes the page `docs/axKit/api.md`, one heading an app, which the quick checks hold current.
  Decided 2026-12-31, not built: these closed lists are rows in C#, the command table's (layer a), and the JSON is
  written from them (rule 10 of `apps-of-7.md`; the columns are in `plan.md`, layer a).

  The lock is the window's, under every door, never a wrapper's: an app's door of axKit Tools closed by default, the
  withheld commands, each run said in the window and logged, the same whatever door the call came through. Every door
  that runs a command reaches it through the window's one click (`AxKitForm.ClickFor`) or, for the user's own key and
  menu item, the window's one run of a command; an outside caller reaches the click only past `CommandGate.Window` and
  `CommandGate.Decide`, with the app's door read for it. `tests/AxKit.Tests/ApiLockTests` holds, read as text off the
  sources: the lines of `src` that name `ClickFor`, `MenuLines`, `McpRunCommand`, `RunForMcp`, `AskToRunMcp`,
  `RunWindowKey` (the window's run of a key as the user's own), `RunCommandKey` or `RunPaletteEntry`, each as a whole
  word, called or handed on as a method group; the lines that call `Choose(` (the window's `Choose`, which clicks with
  the automation channel's origin, called by that channel alone); and every run of a delegate named `Run` (`.Run()`,
  `.Run.Invoke(`, `.Run?.Invoke(`, or handed on by a variable into a call, a list or a variable), each a closed list
  by file (and member, for the last two), so that a new line of any of them fails until it is judged;
  and the order of the gate's steps in the outside run. A caller that reaches these by another name (a delegate stored
  under a name of its own, reflection) is not seen by it. Not built, phase 3's (layer a): the command line of
  `AxKit.exe`, the doors that call the API by its name, and the check that the doors stay in parity.

  Decided on 2026-12-25 and not built (the maintainer's answers on the API's reach, `plan.md`, "The API's reach, his
  answers of 2026-12-25", where each stands in full; the page `api.md` is written from the inventory and `api.json`
  and says what is built, so it takes each of these when its part is built):
  - *Commands first, the menus inherit* (layer a's governing principle): a command's row is pure data in a `.Core`
    project, the window binds each row to what runs, and the menus, the keys, the palette, axKit Tools and the
    command line are made from the rows; nothing reads a command back from a built menu.
  - *An answer given beforehand* to the question a command itself raises: only the axHelp app, proved, and a locked
    workflow of axWorkflow, over the trusted path (the handshake, bundle `SPEC.md` AX-11.17), never a plain script,
    an AI or a window's own axHelp, which follows that window's permissions; a workflow only for a command those
    permissions allow it (rule 4 of `apps-of-7.md`); that path is the one policy for every exception of this kind.
  - *A setting's value* is read by a program by the setting's name, the settings of consent and of access
    excepted; changing a setting stays withheld, and the Options menu stays closed to programs, whole, until the
    settings store (layer d).
  - *Say the status, Filter and Clear the filter*, withheld today for the menu they stand in, open to programs
    under Read.
  - *No functions*: a read has no count and no sum, and the query language none either; whether anything built is
    bundled into a function is looked at from time to time, far later (`plan.md`, "Far future, not to build yet").
  - *What local help produces*: each command tagged with the path that produced it and the consent it carries, each
    path a row of the one router's table (`events.md` EV-12.18; `local-help.md` LH-6.3).

## 3. Window types

The window types, and which app is on which, are `framework.md` section 4 and `components.json`; each type takes its
commands as AK-2 says.

- AK-3.3 Kept as overrides of a window type, never flattened: the behaviours tuned under NVDA (a window's keys before
  the control's, the list that must not ding, axFile's own Tab, an announcement on the focused control, axMedia showing without
  activation, menus filled as they open).

## 4. One place for an app

- AK-4.1 **Read from `Dispatch.Apps`**, which carries each app's name, verb, project, group, what it opens, Show in,
  the description, the icon's letters and colour, File Explorer's entries (`Explorer`, `Types`) and Open with
  (`OpenWith`, `TypeName`): `install.ps1` through `AxKit.exe apps`, which prints the list as JSON (AX-1.4), since the
  installer runs from the zip without the source, with the listing kept as `apps.json` for an uninstall that cannot
  run the program; `run.ps1` (no hand-kept verb list) and `make-icon.ps1` off `Dispatch.cs` itself through
  `tools/apps.ps1`, since they run before a build; the project references of `AxKit` and `AxKit.Tests`, by an MSBuild
  glob over `src`; the taskbar id, from the project name; the Window menu and the other lists of the windows.
- AK-4.2 **Kept as text or code, each held to `Dispatch.Apps` by a test**: the READMEs, the
  changelog and the specs' lists (which point to `Dispatch.Apps` rather than repeat it, at the user's word), checked
  by `InventoryTests`; `Program.cs`'s table of the apps' entry points, verb to `Run` (`InventoryTests`); and
  `KeyTests`' two entries per app, its window's key table and its F1 text, which reference the window's classes and
  so are code, not data (`KeyTests.The_tables_name_exactly_the_apps`). `tools/new-app.ps1` writes these for a new app,
  with the `Dispatch.Apps` entry and the rest `adding-an-app.md` marks **(script)**, and prints what stays by hand.
  Still copies with no test: install.ps1's `$background` table and run.ps1's restart of the background apps.
- AK-4.3 **Decided 2026-12-31, not built**: an app's row also says whether the app is local or connected, and the
  extension of its own file where it keeps one (rules 1 and 7 of `apps-of-7.md`; the columns of the table of the apps
  are in `plan.md`, layer a).
