# Adding an app to axKit

The checklist for a new app of the bundle, written against what axDown took (2026-10-02). An app
is a window with a verb; everything else below exists so that the app can be built, changed and released without the
rest of the bundle in context (`docs/axKit/SPEC.md` 5.3). Work in this order: the spec first, then the pure code with
its tests, then the window, then the installer.

Since 2026-10-24 one run does the mechanical part (`docs/axKit/app-kit.md` AK-1.2, AK-4):

```
.\tools\new-app.ps1 axThing thing Utilities Files -Description 'axThing, what it is' [-IconLetters At -IconRgb 60,90,40]
```

on a branch of its own, from a clean working tree; then `git diff`, a build and `test.ps1`. It writes everything
marked **(script)** below, prints the rest, and `InventoryTests` fails until the text places have the app. What
reads `Dispatch.Apps` needs no step at all, marked **(automatic)**. The sections below say what each place is, for
the review of what the script wrote and for the steps it leaves.

## 1. Decide

- The name (`AxThing`), the verb `AxKit.exe` takes (`thing`), the console command (`axThing`), the Start menu entry
  (`axKit AxThing`), what in File Explorer opens it (a folder, a file, file types), and what it holds (so that
  `Dispatch` can route a path to it, if a path means this app).
- What is in version one and what waits. Barebones first (axDown AD-D2).

## 2. Documents (`docs/axThing/`)

The script writes the three as stubs with the headings below; the words are the app's author's.

- `SPEC.md`: summary, goals and non-goals, scenarios, requirements numbered `AT-n.m`, the keys (every key marked
  bundle-wide or window-specific, AX-8), notices and announcements (the list of everything spoken), settings, status
  bar, title, errors, architecture, decisions `AT-Dn`, testing, status. Cite the bundle rules (AX-7, AX-8) by number;
  "SPEC.md" in the app's code means this file.
- `user-guide.md`: the guide the app embeds (Help, User guide); install, start, use, settings, updates, if something
  goes wrong, about, disclaimer. About itself is the bundle's one notice (`AxKit.Core/BundleAbout`, AX-3.1): name the
  app in its text.
- `nvda-test-plan.md`: the manual checks, by section, run before a release.
- `data-flow.md`: what the app writes and reaches outside itself, written by `tools/data-flows.ps1` (run it once the
  app is in `Dispatch.Apps`, and again after each new write or outside call, which also names the app in
  `docs/axKit/data-map.json` or `docs/axKit/data-flows.json`); never by hand.

## 3. Pure code (`src/AxThing.Core/`, `tests/AxThing.Tests/`)

The script writes the project, `ThingSettings`, a first pure class (`ThingLines`, the list's lines and the title), their tests and the notes.

- `AxThing.Core.csproj` (net10.0), referencing `AxKit.Core` only. Everything that needs no window goes here.
- `ThingSettings`: a plain class of properties with defaults, `DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.AxThing).Name)` (the name read from the table, never written),
  `Load` through `SettingsFile.Load` plus a `Sanitize`, and `Change` through `SettingsFile.Change` with the same
  `Sanitize` (bundle AX-5.7); the window writes a setting with the base's `ChangeSettings`, where it is set.
- Tests for every rule in the spec that the pure code carries; the test project references only `AxThing.Core`; its file holds that one reference, since `tests/Directory.Build.props` makes every test project xunit on .NET 10.
- `CLAUDE.md`: what is here, the commands, the gotchas.

## 4. The window (`src/AxThing/`)

Every app is on one of the bundle's window types, never a window of its own (`docs/axKit/framework.md`,
`docs/axKit/components.json`). Choose the type first, then print what it gives an app before anything is written:
`.\tools\components.ps1 -Members <type>` (`navigator`, `conversation`, `editor`, `hotkey`, and `base` for what is
under all of them). The page is read from the code: what the app must write, what it may write in place of a
default, and what it may use, one sentence each.

The script writes a window on the navigator, `AxKit.Forms/ItemForm`: `AxThingApp` (with or without a path, by what
the app opens), `ThingForm` with one level of lines that nothing changes yet, the menus of the bundle's frame and find
in the list, an empty `AxThingKeys`, `HelpText`, the notes and the window's line in `docs/axKit/components.json`.
axWorkflow's `AutomateForm` is a window grown from it. An app of another type replaces it as this section says.

A text editor app, one more file type, has no window of its own: it is an `EditorApp` record (name, verb, settings
file, file filter, F1 text, guide, the `TextJump` pairs of its outline, its resources pages, its commands on the text)
handed to `AxKit.Forms/EditorHost.Run`, as `AxDownApp` and `AxJSONApp` do; the window is `AxKit.Forms/TextEditorForm`.
Its own code is the outline and the commands (pure, in its Core, tested), its key table (the shell's keys through
`EditorKeys.All` plus its letters) and its texts. An app around a program in a pseudo console derives its window from
`AxKit.Forms/ConsoleForm`, as axChatCloud and axTerminal do: its settings class from `AxKit.Core/ConsoleSettings`, its model
from `AxKit.Core/Transcript/LineStore`, and the window fills in the console hooks (`Working`, `OnTranscriptChanged`,
`UpdateStatus`, `OnProcessExited`, `ProcessConsoleKey`; for the field `SendField`, `SendFieldName`, `EscapeGuardText` and `WithLine`; for the session `ClosingQuestion`, `RestartQuestion`, `RestartNow`, `FolderPickerText`, `SetFolder` and `StartInFolder`) besides
the base's. A hotkey app derives from `AxKit.Forms/HotkeyForm`, as axClipboard's `ClipForm` does, the smallest window of
that type. The rest of this section is for the navigator the
script writes, and what it says of the base holds for every type.

- `AxThing.csproj` (net10.0-windows, WinForms), referencing `AxThing.Core`, `AxKit.Core` and `AxKit.Forms`, embedding
  the guide as `UserGuide.md`.
- `AxThingApp.Run(string[] args)` and `Usage`: one call into `AxKit.Forms/AppHost.Run` with the app's name, its log
  name, its usage text and a function from the remaining arguments to the window (`AppHost.OnePath` reads one file
  or folder and reports anything else); the host owns the log, the crash handling, `--help` and `--version`.
  `AxFileApp` is the example.
- `ThingForm`: the window, derived from `AxKit.Forms/ItemForm`, which holds the navigator, the detail pane, the moves,
  the selection and the shared keys, over the window base `AxKitForm` (AX-6.5) with the notices, `Announce`, the
  fonts, the window's place, the settings and the update flow. Pass the app's name, its settings (a class derived from
  `AxKit.Core/WindowSettings`), the settings path and the settings error to the base; write what `components.ps1
  -Members navigator` lists under "An app must write" and, of the rest, what the app does otherwise than the default;
  end the constructor with `PlaceControls(menu)`, after the menus and the app's own commands. Use the other shared
  pieces, never a copy: `ControlArea` for a field or a list in the input's place, `EditKeys` for an edit control's
  page and paragraph keys, `StatusLayout` for two status labels, `Notice` records for every question and text of the
  window's own, `CreateExitItem` for the end of the first menu, `ChooseFolder` for the folder picker.
- The menu bar is put together by the base, one call: `PlaceMenuBar(menu, session, actions, navigation, context,
  options, help)` with the window's own five menus, which the base names, and `help` from `CreateHelpMenu(...)`; the
  base adds the bundle's Window and axKit menus itself (AX-9.1), and a window over an outside program gives its
  program's menu as the last argument; Help places the
  window's Check for updates and Update to items and the bundle's About submenu (AX-9.9); Help holds the app's own
  items only; the window's title is what it holds open, the app's name and the full path, "notes.md, axThing,
  C:\work\notes.md", and the name alone with nothing open (AX-9.6: the window gives an `Opened`, the navigator from
  `ReadLevel`, any window through `SetTitle`, and the base writes the title), and the app's name in it
  is how the Window menu tells the apps' windows apart; Recently closed takes the window when it closes by itself
  (AX-9.4: by the app's name alone, or by the file or folder the window gives as `PathInHand`), and a window that
  swaps its file calls `RecentlyClosed.Remember` for the old one; it closes as on Alt+F4 when Close all windows posts
  `SC_CLOSE` (AX-9.8). A window that holds a file or a folder takes the bundle's Show in submenu,
  `CreateShowInMenu` (AX-9.10), never one of its own.
- `AxThingKeys`: the window's keys as constants with an `All` list; every key is a command of the window
  (docs/axKit/app-kit.md AK-2): `Add(menu, new Command(label, AxThingKeys.Key, run) { When, Mark })` makes the menu
  item and handles the key, `AddKey(kind, ...)` a key with no item, with what the key does (`KeyKind`: it moves, reads
  or acts; a key that acts has a menu command of the window that does the same, `CommandMarkTests`); `ProcessWindowKey` only for what must come before them
  (the base handles the text size keys, F1 and the notice's hold first). axCalc's `CalcForm` is the small example.
- `HelpText`: the F1 text (bundle-wide keys first, then the app's) and the embedded guide.
- The base sets `AccessibleRole = AccessibleRole.Window`: NVDA then speaks the window's title when it opens
  ("notes.md, axThing, C:\work\notes.md (axKit Tools: none) window") before the focused control; without the role the window is a nameless pane to NVDA and
  the app is never named (axDown 2.1.1).
- Every control gets an `AccessibleName`; the caret moves only on the user's command; nothing speaks on a plain key.
- A list the user moves through is `AxKit.Forms/AxKitList`, never a plain `ListBox`: it has type-to-find (Shift with a letter
  backwards) and the edge earcon at its ends built in (AX-8.6), so the window writes nothing for them; set `Names` only
  when some items are not names (an empty list's one line). `tests/AxKit.Tests/ListTests` fails on a plain list box.
- `CLAUDE.md`: where things are, the rules, the gotchas.

## 5. Wiring

- `AxKit.Core/Dispatch` **(script)**: the verb constant, the usage text (the app's line, the verb in the first line,
  the console command), and the entry in `Apps`, placed in its group: the name, the verb, the project, the
  `AppGroup`, what it `Opens`, `ShowIn` for an app that works in a folder, its `Data` (what its window holds, in a
  few words, and the class of that: `DataClass.Secret`, `Personal`, `UserContent`, `Settings` or `NothingPersonal`;
  a secret class makes the app sensitive and needs its `Holds` sentence), its `Window` (the type of its window, as
  in `components.json`: `WindowType.Navigator`, `Conversation`, `Editor` or `Hotkey`), and for the scripts its `Description`
  (the Start menu entry's), its `Icon` (two letters and a colour), `Explorer` when File Explorer's Open with axKit
  submenu should offer it on other things than it `Opens`, the `Types` that submenu shows it on, and the `OpenWith`
  types with their `TypeName`. The script writes the name, verb, project, group, opens, description, icon, the
  window's type (the navigator) and `Data` as a draft: the class of what a window holds is a privacy statement that
  only the app's author can make, so the draft says `Personal`, the careful class of a standard app, in words that
  say nothing is decided. The rest is by hand, as is a rule in `Decide` when a path alone should open the app (AX-1.2). The entry gives the app
  its item under Apps or Access layers, its key (AX-8.18 rule 6), its place in axFile's Open with axKit apps or access layers and the Show in
  submenus, and its line in About, Version (AX-9.2) **(automatic)**; `DispatchTests` and `BundleAboutTests` cover
  every entry by themselves, and the app order `DispatchTests` expects is rewritten by the script.
- `src/AxKit.Core/AxKit.Core.csproj` **(script)**: the app's guide embedded once more, `Guide.axThing.md`, which
  axKit writes into the documentation folder of Claude's working folder (`ai-help.md` AH-7.2);
  `AiDocumentationTests` fails without the line.
- `src/AxKit/Program.cs` **(script)**: the line `[Dispatch.AxThing] = arguments => AxThingApp.Run(arguments),` in
  `Runs` (a lambda, never the method itself, so that a start loads the file of the app started and no other, AX-1.7b),
  and its `using`;
  the taskbar id `AxKit.AxThing` follows from the project name (AX-1.6).
- The project references **(automatic)**: `src/AxKit/AxKit.csproj` and `tests/AxKit.Tests` reference every project of
  `src` by a glob. `AxKit.sln`: the three projects **(script**, `dotnet sln add`, and their rows of the Test build
  mapped to it, which `NoTestDoorTests` holds**)**.
- `tests/AxKit.Tests/KeyTests` **(script)**: the window's table in `Windows` and its F1 text in `F1Texts`; by hand,
  the known keys and the overrides when the window's keys meet another window's. A navigator's table holds the
  navigator's keys, `ItemKeys.All`, and stands among the item windows' tables in `ListMoveKeysTests`; its four keys
  that take a bundle key's place on purpose, the sections and their edges (AX-8.18, AX-8.19), are in `KeyTests`'
  overrides **(script)**.
- By hand, four checks of `tests/AxKit.Tests` that fail for a new app until its author has done their step
  (`tools/check-new-app.ps1` holds these and the two of section 6 to what fails for a scaffolded app):
  `PrivateWindowsTests`, once `Data` is decided, the app's name in the test's table of the classes as it stands;
  `CapabilitiesTests`, the app's row in "apps" of `docs/axKit/capabilities.json` (sensitive, protected, itemWindow,
  overAProgram); `WindowSoundsTests`, the window's own figure in `AxKit.Core/Audio/WindowSounds.Figures`, which the
  maintainer chooses by ear, or the app's name in the test's `PlaysItsTypesVoice` until he has; `AppLaunchKeysTests`,
  the app's key (AX-8.18 rule 6): a group holds at most four apps, one block of function keys, and the three groups
  of standalone apps hold four each (2026-12-30), so a fifth needs the maintainer's decision on the groups.
- `run.ps1` **(automatic)**: `-App` takes any verb of `Dispatch.Apps`, read off `Dispatch.cs` by `tools/apps.ps1`,
  and leaves the path out for an app that opens nothing. `tests/scripts/axThing/01-start.txt` **(script)** is a first `tools/AxAutomate` script. By hand: the
  examples in `run.ps1`'s help, and its list of the background apps it starts (`open`, `clipboard`, `help`).

## 6. Installer and release

- The icon: `src/AxKit/AxThing.ico` **(script**, through `tools/make-icon.ps1 -Out`**)**; `make-icon.ps1` without
  arguments draws every app's icon from its `Icon` in `Dispatch.Apps` **(automatic)**; `publish.ps1` copies every
  `.ico` next to the executable (a project item would be bundled into the single file) **(automatic)**.
- `install.ps1` **(automatic)**: it builds its table from `AxKit.exe apps` (AX-1.4), which prints `Dispatch.Apps` as
  JSON, and keeps the listing as `apps.json` in the installation for an uninstall that cannot run the program. The
  Start menu entry, the shim, the submenu entries, the ProgID, the icon's copy, the removal and the `Say` lines all
  follow (AX-2.3). By hand: a background app's line in `$background`; a `-Start…` parameter for the updater if the
  app should come back on what it had open, and the matching argument in `Updater.StartInstalled`, the window's `RestartArguments()`; the header
  comment's list of commands.
- `src/AxKit/AxKit.csproj`: the `<Description>`; `docs/axKit/SPEC.md`: the taskbar id in AX-1.6 **(script)**; the verb needs no line there (AX-1.1 points at
  `docs/axKit/apps.md`, written from `Dispatch.Apps`).
- The text places **(script, as drafts to rewrite in real words)**: `README.md` (the repository's page) and
  `docs/axKit/README.md` (the zip's guide), the app in the list; `docs/axKit/SPEC.md` section 3, the app's entry;
  `docs/axKit/apps.md`, written again from `Dispatch.Apps` by `tools/apps-page.ps1` (the root `CLAUDE.md` names no app:
  it points to that page); `CHANGELOG.md`, a bullet with the app's name in front under Unreleased. By hand:
  `docs/axKit/SPEC.md`'s summary, the zip guide's Start entries and commands, and its removal from
  `docs/axKit/plan.md`'s Still to come.
- The documents and the code the script wrote are a first draft: the spec, the guide and the test plan are stubs,
  and the window is one list. The test projects restore in locked mode (`tests/Directory.Build.props`), so the
  script ends with `dotnet restore AxKit.sln --force-evaluate` **(script)**, which writes the new test project's
  `packages.lock.json` and the new references into `tests/AxKit.Tests/packages.lock.json`; commit both. It changes
  no package, which `tools/packages.ps1 -Check` holds.
- By hand, once the window's first script plays: the command inventory `docs/axKit/window-commands.json` with the
  app's commands, written from its window by the runner's `--inventory write` (`docs/axKit/automation.md`;
  `ToolsWithheldTests` fails until the inventory holds every app), then the Menus section of the app's guide, written
  by `tools/guide-menus.ps1` from that inventory (`EmbeddedTextTests`).
- `tests/AxKit.Tests/InventoryTests` checks the places that stay text or code for every app of `Dispatch.Apps` (the
  folders, the three documents, the notes, the key table, the icon, the pages, the map, the spec,
  the program's line, the executable's description, the changelog) and fails until the new app has them all
  (axOpen was missing from nine of them on 2026-10-23).
- Build to a scratch folder, run every test project (`.\test.ps1`), run the `accessibility-review` skill on the window,
  play its window script on a desktop of its own (`docs/axKit/automation.md`), publish without installing and check the
  zip, then install and run the app's NVDA test plan before the release.
