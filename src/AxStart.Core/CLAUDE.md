# AxStart.Core, the pure code

Everything of axStart that needs no window: the programs as entries, the matching and its order, the settings (the hotkey as text is `AxKit.Core/Hotkey`). Unit tested in `tests/AxStart.Tests`. The spec is `docs/axStart/SPEC.md` ("SPEC.md" below); the window is `src/AxStart`, with its own `CLAUDE.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\test.ps1 axStart
```

## Where things are

- `ProgramEntry` and `ProgramKind` (AS-2.1, AS-3.3): a program of the shell's Applications folder, made by `From` from its display name and parsing name: a '!' means a packaged app (Store), a whole path or a known folder's id followed by a path means a desktop program with its file (the id turned into the folder by the function the window passes, `SHGetKnownFolderPath`), anything else an id the shell keeps to itself; `Information` is what F8 says. `ProgramKind.AxKit` (AS-D8) is one of axKit's own apps, made by `ProgramEntry.AxKit(name, verb)` with `AppVerb` set, no target; the window hands the names and verbs of `Dispatch.Apps` to `ProgramMatch.WithBundleApps`.
- `ProgramMatch` (AS-2.2): `Find` (`AxKit.Core.TextMatch`, shared with the command palette: every word of the text in the name, case and accents folded away; the rank by the first word: the name starts with it, a word of the name does, or anywhere; then the start counts, then `AxKit.Core.NaturalOrder`), `Distinct` (one entry per name), `WithBundleApps` (the apps of axKit added, a shell entry named exactly as an app or as the app's own Start menu entry, `App.StartMenuName`, case aside, left out), `Spoken` ("Calculator, 1 of 2"), `NoMatch` (a constant, "No matching programs", the text never after it), `SearchFrom` (AS-4.5: the words searched from the selection the key took, the first line that holds anything, cleaned as axTask's Add a task cleans its title, whole, never cut).
- `Hotkey` (AS-4) is in `AxKit.Core`, shared on its second use, axClip, with its tests in `tests/AxKit.Tests`: the modifiers as `RegisterHotKey` takes them and a virtual key code; `ToString` in the order Ctrl, Windows, Alt, Shift ("Ctrl+Shift+Space"), `Parse` in any order and case, `Refusal` (a key needs Ctrl, Alt or the Windows key, and must be in `Names`), `Default`.
- `StartSettings` (AS-5.1): the settings file, on the bundle's `HotkeySettings` (the hotkey as text, read through `Key`, Ctrl+Shift+Space when it is not a usable one; `StartWithWindows`; `SayFirstMatch`; shared with the other hotkey apps), with `Starts` (case-insensitive; names differing in case only are added together on loading), and `AddTaskHotkeyText` and `AutomationHotkeyText` (`addTaskHotkey`, `automationHotkey`, read through `AddTaskKey` and `AutomationKey`, the bundle's `HotkeySettings.KeyOf`; AS-4.4, 2026-12-20), the keys of Add a task (axTask's form) and of the automation to come, Ctrl+Shift+Period and Ctrl+Shift+Slash when the file has none (`DefaultAddTaskHotkey`, `DefaultAutomationHotkey`), an empty text when the user turned one off.
