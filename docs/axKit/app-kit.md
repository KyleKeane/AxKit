# The app kit: a new app as a description

Asked by the user on 2026-10-24: "an extensive consolidation and refactor to minimize the codebase … as much reusable
composable modular infrastructure as possible … future apps extremely lightweight … through easy processes that do
not require you to ever touch core code unless there is a new control or interaction". Specification first; built
after the security fixes, one app per step. Requirements AK-n.m. The evidence (line counts, the copies) was the
inventory of 2026-10-24 and the review of the windows the same day, both in the git history.

## 1. What an app is today, and what it becomes

Today a key is written five times: a constant in the window's key table, its entry in `All`, a menu item, a `case` in
`ProcessWindowKey`, and a line in the F1 text; and a new app is added in seventeen places across the repository.
After the kit:

- AK-1.1 **An app is**: its Core (pure logic, tested), one description file `AxThingApp.cs` (its name, its archetype,
  its commands, its views or editor kind), its window only where it has behaviour no archetype has, and its documents
  (spec, guide, test plan). Nothing in `AxKit.Core` or `AxKit.Forms` changes for it unless it brings a control or an
  interaction no app has yet.
- AK-1.2 **Registered once**: its line in `Dispatch.Apps` (name, verb, project, group, what it opens, Show in) and a
  `tools/new-app.ps1` run, which writes the folders, the empty documents, the description, and the few text places that
  must stay text (the READMEs, the root notes, the issue forms, the changelog). Everything else reads `Dispatch.Apps`
  (AK-4).

## 2. Commands: one list per window

- AK-2.1 `Command(Label, Key, Run)` with `When` and `Mark` (`AxKit.Forms/Command.cs`): the menu's label with its
  letter, the key (from the window's key table, so that the collision test keeps static data), what runs, where the
  key acts (`When`: the list has the focus, the field has it; null for anywhere; the menu item always runs), and its
  mark for the AI tools (read, open, change, act; `mcp.md` MC-3.1; the marks are `AxKit.Core/CommandMark.cs` since
  2026-11-16, where the pure gate decides by them).
- AK-2.2 **Three ways an item is made, each with its mark** (as built; the menu specifications first planned here,
  `MenuSpec` and a scope per command, were never needed and are not built): `Add(menu, command)` for a command, which
  makes the item, handles the key and gives the item the command's mark; `Item(text, action, key, mark)` for an item
  whose key another command of the list handles (the item apps' Context menus, whose keys are `ItemForm`'s shared
  commands), the mark a required argument; and `CommandPalette.Marked(new ToolStripMenuItem(...), mark)` for an item
  made where the menu is filled (a list of drives, programs, shells, apps). `Toggle` and `ChoiceItems` mark a setting
  change unless told otherwise; `Toggle` also keeps its item from the AI tools, a setting being the user's (the lock-down
  of 2026-12-03, `mcp.md` MC-7.0), as the whole Options menu is. A submenu that only holds items needs no mark. `Item` also gives its item the key as
  a value (`CommandPalette.Keyed`, 2026-11-15, `user-workflows.md` WF-2.1), which covers every command made by `Add`
  as well; an item made by hand that shows a real key is given it in the same way where it is made (Send a report,
  Say the status), and `CommandPalette.KeyOf` reads it. The text an item shows for its key is never parsed: an item
  whose text describes a place ("Alt+F4", "Enter in the message field"), or whose key is the focused control's own
  (the editor shell's Cut, Copy, Paste and Select all), has a key text and no key as a value.
- AK-2.3 **The window base builds from them**: the menu bar with the bundle's frame, the same eight menus in every
  window (SPEC AX-9.1, B-19, since 2026-11-11 put together by `AxKitForm.PlaceMenuBar`): Session (S, what the window
  holds, ending in Exit), Actions (A, what the app does, the same wherever the focus is), Navigation (N, the moves and
  the finds), Context (C, what acts on the focus, `ContextBarMenu`, opened by Shift+F10, AX-9.11), Options (O, the
  app's own settings, then Text, General and Developer), Window (W), axKit (K) and Help (H); an item goes in one of
  them by what it does, and an empty one of Actions, Navigation and Context holds one item that says so; the key handling (`RunCommand`, one
  loop over the commands in scope order, the window's own keys first, then the focused control's); the F1 text (the
  bundle's section, the app's commands from their help, a short hand-written paragraph for the controls' own keys);
  the command palette (it already reads the menus). Menu, key, F1, palette and MCP cannot disagree, since there is one
  list. The key test (bundle AX-8.12) reads the same list: each key press is said with the command the list would run for it where the focus is, and for a key a control handles itself the window may say what it does (`KeyTestOwn`).
- AK-2.4 Tests from the data: every command's key is in the F1 text; no key equals a bundle key; every command states
  its mark, and the act commands and items that start a program or reach past the window are pinned
  (`tests/AxKit.Tests/CommandMarkTests`, `mcp.md` MC-D7); no menu item with a click is made without a mark (the same
  tests, read off the sources, and the compiler for `Item`). And from the built window: `check commands`, which every
  app's first script asks (`AxKitForm.CommandProblems`), fails on a command that
  never runs (an earlier command has its key everywhere, or under the very condition it has itself: its row would
  name a key that does the other command, as axAutomate's Refresh stood on F5, which runs there, until 2026-11-21),
  on any entry of the menus as they stand that states no mark, however it was made, and on a control the keyboard
  reaches with no accessible name (an edit field, a list, a drop-down, a tree, a button without text; 2026-11-25). A shared piece that adds
  its keys after the app's own leaves out a key the app has given to a command (`KeyTaken`).
- AK-2.5 **One source, every reader the same** (the user's rule of 2026-11-13: parity between the menus, the settings,
  the command palette and the AI tools, with as few exceptions as possible, each one deliberate and for security).
  The menu bar is the one source of what a window can do: every command, every setting (a check item or a choice),
  and every list a menu fills as it opens (Open recent, Open windows, Recently closed). The palette, the AI tools'
  `axkit_window_commands` and `axkit_window_run`, the F1 text and the tests all read it through one function,
  `CommandPalette.Entries`, whose entries each have their name, menu path, key, checked state and mark
  (`CommandPalette.Commands` is the palette's lines made from them, which the palette and the channel's `menu` and
  `commands` take through `AxKitForm.MenuLines`, each line clicking its item through the window's one click,
  `AxKitForm.ClickFor`).
  A command of the list keeps its own mark (AK-2.1); an item that is not one takes its kind's: a setting is change, a
  recent file or window is open, Recently closed is open. Nothing is added to one reader alone: a new action is a menu
  item, and it is in all of them at once. No reader has entries of its own: the palette held axFile's folder entries
  until 2026-11-23, when the maintainer took them out ("Remove it from axFile too"; `SPEC.md` AX-10.5).
  One more reader since 2026-11-15 (`user-workflows.md` WF-2.3 to WF-2.5): the automation channel's `commands data`,
  the window's commands as data (`AxKitForm.CommandRows`, `AxKit.Core/CommandListing`). It reads the same entries,
  each with its key as a value in the words a script presses (`BundleKeys.Chord`, `AxKit.Core/KeyChord`), adds the
  keys of the command list that have no menu item, folded by label, and says for every row which chord would run it
  at this moment. It is the listing a script's step names a command by, and the one the command inventory
  (`docs/axKit/window-commands.json`) and the workflow reference for people are written from as those are built
  (WF-2.6, WF-7); `choose` runs one entry by exactly its name and its menus, as the AI tools' run finds it
  (`CommandPalette.Find`).
  Where the rules are read together, who may run a command of which mark and what the user hears, is the table of
  `command-language.md` section 3. Since 2026-11-16 the table is one pure function with its tests,
  `AxKit.Core/CommandGate.Decide(origin, mark, state)` and `tests/AxKit.Tests/CommandGateTests`; the AI tool's run
  asks it (`AxKitForm.McpRunCommand`), and for the user's key, menu and palette it describes what WinForms' message
  handling and the key test's filter enforce (`command-language.md` CL-3.2, CL-4.9).
- AK-2.6 **The exceptions**, all here and nowhere else, each for security:
  1. axClip, axPass and axChatLocal, the sensitive apps, answer no AI tool but while the user has opened that window
     to axKit Tools from it, and no tool opens one (MC-4.3, MC-4.6): the clipboard, secrets and a conversation that
     stays on this computer, one field (`Dispatch.App.Holds`; until 2026-12-03 the table `McpTools.NeverReadApps`);
     every other app answers by its own switches, read and control.
  2. An act entry asks the user before an AI tool runs it, naming its target (MC-7.3).
  3. axKit Tools' own menu and AI help's two settings are never offered to an AI tool: a client never widens its
     own access. Withheld are the whole submenu axKit, axKit Tools, with everything in it (this app's two switches or
     a sensitive window's one item that says where its door is, the three for all apps, Add axKit to Claude Code,
     Read the log;
     `AxKitForm.CreateMcpMenu`), a sensitive window's Session, Open and Close this window to axKit Tools
     (`AxKitForm.AddSessionDoor`), and of AI help Use Claude in axKit and Folders Claude may read (`AxKitForm.Ai.cs`;
     `mcp.md` MC-7.1). Since the second look at 15d63a62 (H1, L1, L2) the command palette itself, whose Run clicked
     any item as the palette's own, and the whole axKit menu and Window menu, which reach other apps and windows,
     are withheld too, where the bar is made (`AxKitForm.PlaceMenuBar`): a tool reaches other apps through
     `axkit_windows` and `axkit_open` alone, and a command a tool's run sets off is asked at the gate as the tool's.
     What marks a click as the run's (`AxKitForm.InToolRun`) holds for the run's own thread and time: a click posted,
     timed or awaited from inside a run takes the runner at the call and carries it, as the palette's Run does (the
     closing look at 54fc94be, L1; until then it posted the click bare, which ran after the mark was put back, as
     nobody's), or it is not the run's. Withheld too, not for access but for the user's paths: Help, About, Licence, whose list of
     agreements holds the folders, repositories and files the user said yes to (`SPEC.md` AX-11.5a; the second look
     at 2032522e, M2), and its notice's text (`mcp.md` MC-6.5).
  4. A setting that an AI tool changes is said in the window like any command it runs (MC-5.1); the consent and
     access settings of AX-11 are under exception 3.
  Not security, and kept as few as possible: axFile's Drives and the Open with submenus are filled only when opened,
  since reading them can stall on a network drive or the shell's handlers; the menus themselves and their keys work.
  No reader has entries the others have not: until 2026-11-23 the command palette held a window's own entries after
  the commands, which were axFile's, the shown folder's files and folders. They were no commands (no menu, no AI
  tool and no listing had them), and the maintainer took them out: the palette holds commands only, in every app
  (`SPEC.md` AX-10.5); a row is found with the navigator's filter or by typing its first letters.
  Built 2026-11-13: the palette reads every menu, the recent lists included; `axkit_window_commands` and
  `axkit_window_run` read the same entries (`AxKitForm.ToolEntries`); exception 3 is `CommandPalette.NeverForAiTools`
  on the menus it covers; marks are given where items are made (`CommandPalette.Marked`: a command's through `Add`,
  `Toggle` and `ChoiceItems` change, the recent lists and the Window menu open, axChatCloud and axTerminal act). Since
  2026-11-13 every menu item states its mark (`docs/axKit/repairs.json` R-11, R-37): the last 160 were judged one by
  one, act wherever an item reaches outside its window (a file deleted or written elsewhere, a program started, the
  clipboard, the network, keys sent to Claude Code or a shell, another account's settings) and wherever there was
  doubt; an item with no mark is now a failure of the tests and of `check commands`, not a silent default.
## 3. Archetypes

- AK-3.1 The windows keep their archetype bases and gain one: **`ListWindow`** (shapes of axGIT, axProcess, axMedia,
  axCalc and most of axFile): one list with views (the record of a view and the refresh, show, stale and cycle flow, once; overtaken on 2026-11-22 by `docs/axKit/framework.md`, where views are levels of the navigator),
  an optional details pane, an optional field, Tab between them, find in the list or the details, the default
  bodies of the base's hooks (hide for a notice, the font, the focus).
- AK-3.2 The others stay: `TextEditorForm` with `EditorApp` (axDown is 112 lines; the model of the kit), `ConsoleForm`,
  `ItemForm`, `HotkeyForm`. Each takes commands as AK-2 does.
- AK-3.3 Kept as overrides, never flattened: the behaviours tuned under NVDA (a window's keys before the control's, the
  list that must not ding, axFile's own Tab, an announcement on the focused control, axMedia showing without
  activation, menus filled as they open).

## 4. One place for an app

- AK-4.1 Read from `Dispatch.Apps` (extended with the description, the icon's letters and colour, the file types, Open
  with): `run.ps1` (no hand-kept verb list), `install.ps1` (through an `AxKit.exe apps` listing), `make-icon.ps1`, the
  project references (an MSBuild glob), `Program.cs` (one table), `KeyTests` (one entry per app).
- AK-4.2 Kept as text, checked by `InventoryTests`: the READMEs, the root notes, the issue forms, the changelog, the
  specs' lists (which point to `Dispatch.Apps` rather than repeat it, at the user's word).
- AK-4.3 **Built 2026-10-24** (branch `app-kit`). `Dispatch.Apps` carries the description, the icon's letters and
  colour, File Explorer's entries (`Explorer`, `Types`) and Open with (`OpenWith`, `TypeName`). Read from it now:
  `Program.cs` (one table, verb to `Run`, the taskbar id from the project name); `install.ps1` through `AxKit.exe
  apps`, which prints the list as JSON (AX-1.4), since the installer runs from the zip without the source, with the
  listing kept as `apps.json` for an uninstall that cannot run the program; `run.ps1` and `make-icon.ps1` off
  `Dispatch.cs` itself through `tools/apps.ps1`, since they run before a build; the project references of `AxKit` and
  `AxKit.Tests`, by a glob over `src`. `tools/new-app.ps1` writes the rest of a new app's places: the folders and a
  first window (one list on `AxKitForm`), the documents as stubs, the run and AxAutomate scripts, the icon, the
  `Dispatch.Apps` entry with its verb and usage, the line in `Program.cs`, the `KeyTests` and `DispatchTests`
  entries, the solution, the issue forms, AX-1.1 and AX-1.6, and drafts of the README, map, spec and changelog lines;
  it prints what stays by hand (`adding-an-app.md` marks each place). Still a copy: `KeyTests`' two entries per app,
  which reference the window's classes and so are code, not data; install.ps1's `$background` table and run.ps1's
  restart of the two background apps; the prose of the documents.

## 5. Order, one step per commit, each shippable

1. The records, the builders and the tests, unused.
2. axCalc on them (the smallest), then axProcess, then axGIT moving the views flow into `ListWindow`, then axMedia.
3. axTask and axPass through `ItemForm`, axStart and axClip through `HotkeyForm`, axTerminal and axChatCloud, the editors.
4. axFile last (the most states).
5. In parallel, the registration places of AK-4, then `tools/new-app.ps1` (done 2026-10-24, AK-4.3).

Every step: the app's NVDA test plan passed before the next, as the bundle's rule says.
