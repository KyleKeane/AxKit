# axStart, the window

The WinForms side of axStart, the program launcher: a background process from sign-in with one hidden window that a global hotkey shows, a search field with the caret always in it, the list of matches under it that never takes the focus, a status bar, the bundle's notices. The pure code (the entries, the matching, the hotkey as text, the settings) is `src/AxStart.Core`, with its own `CLAUDE.md`. The spec is `docs/axStart/SPEC.md` ("SPEC.md" below); the guide `docs/axStart/user-guide.md` is embedded by `AxStart.csproj` for Help → User guide; the manual test plan is `docs/axStart/nvda-test-plan.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\run.ps1 -App start              # build AxKit and start axStart with its field shown; quit an installed axStart first
dotnet build AxKit.sln
.\test.ps1 axStart
```

## Where things are

- `AxStartApp`: the entry point `Run` that axKit's `Program` calls (bundle AX-1.7): `--hidden` read off the command line; the mutex `Local\AxKit.AxStart` (`AppPaths.OneAtATime`: marked with the run's folder in a test run, so that a run's axStart and the user's never count as one) held for the life of the process (SPEC.md AS-1.2); a second start finds the first's hidden window (`HotkeyForm.FindRunning`: `BundleWindows.Titled`, a walk of the top-level windows, each title compared with "axStart" once the door's words of axKit Tools are taken off; the owner process running this very program file, `ThisProgram.Runs`, so that a build's test instance never finds the user's own from another build) and hands it `AppMessage.Show` through `AppMessage.SendTo`, or with `--hidden` just ends; otherwise one call into `AxKit.Forms/AppHost.Run` with the settings and the window. The mutex, the search for the window and the hand-over are one call, `AppHost.OneCopy`, which asks about a running copy that does not answer (bundle AX-1.9).
- `StartForm` (on `AxKit.Forms/HotkeyForm`, which holds the hidden window, the hotkey and its notice, the Run key, the showing and hiding with the rule of the foreground, the search field over the matches and the menu items both hotkey apps place; its bullet in `src/AxKit.Forms/CLAUDE.md` is the current description). `StartForm` keeps what is axStart's alone:
  - the controls (the status bar with the count of programs, AS-3.1; the field and the list are the base's, AS-D2), the menus (AS-5.2: Start, Start as administrator, Open file location, Information, Refresh programs, then the base's Hide and Quit, Hotkey..., Start with Windows and Say the first match), the hooks the window base asks for (`HideForNotice`, `ShowAfterNotice`, `FocusTarget`, `ApplyFont`, `DiagnosticsLines`);
  - the commands and their keys as one list (docs/axKit/app-kit.md AK-2: `Add` for a menu item with its key, from `BundleKeys` and `AxStartKeys`; the match keys first through `HotkeyForm.AddMatchKeys`; no key switch);
  - the hooks of `HotkeyForm`: `PrepareShowing` (the field emptied unless a start failed, the window centred on the screen of the program that had the focus, AS-3.4), `AfterShowing` (the caret in the field, a fresh read of the programs, AS-2.1), `OnHandleCreated` (the base's, then the programs read);
  - the matches (`Fill` through `HotkeyForm.ShowMatches`, and the hooks `MatchCount`, `SpokenMatch`, `NothingSaid`, `Refill`; `RefreshAsync` reads the programs on a thread of their own);
  - the commands (`StartSelected`, hidden first; an entry of kind `AxKit` (AS-D8, added in `RefreshAsync` from `Dispatch.Apps` but axStart) starts through `WindowMenu.Start` with its verb and is refused as administrator, "Not for an app of axKit"; `OpenFileLocation` through `WindowMenu.Start` with axFile's verb; `SayInformation`, `SayFirstOrNothing`);
  - the base's `Do` runs the reads.
- `AppsFolder` (AS-2.1, AS-2.3, AS-D1): the shell's Applications folder read on an STA thread of its own (`SHCreateItemFromParsingName("shell:AppsFolder")`, `BindToHandler` with `BHID_EnumItems`, `IEnumShellItems`, each item's normal display name and parent-relative parsing name, `SHGetKnownFolderPath` for a known folder's id), and `Start` through `Process.Start` with the shell on `shell:AppsFolder\<parsing name>`, or the program file itself with `runas`; ERROR_CANCELLED (the user's No at Windows' prompt) is no error.
- `SignInStart` (AS-1.3, AS-D6) is `AxKit.Core`'s, shared with axClip: the value "axKit axStart" under the user's Run key, naming the installed program only. In the Store's copy (bundle AX-13.4) nothing is written: the package's startup task runs axStart hidden at sign-in, Windows lists it under Settings, Apps, Startup, and Options, General's item (`HotkeyForm.StartWithWindowsItem`) opens that page instead of the toggle.
- `AxStartKeys`: the window's keys (AS-5.3; bundle AX-8), the one place a key is changed; `All` feeds the collision test and the F1 text names the same keys. Page Up and Page Down are the bundle's keys, commands with the match keys from `HotkeyForm.AddMatchKeys`.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's.

## Rules

1. The caret stays in the field (AS-D2): no key ever moves the focus to the list; every move through the matches is one announcement on the field, "Notepad++, 2 of 3"; the edge earcon where nothing moves.
2. Nothing is said while typing except the first match after the 300 ms pause (a setting), which is the answer to the typing; nothing is said when the window hides.
3. The programs are read on a thread of their own; the window searches the list it has meanwhile.
4. The window hides; only Quit axStart and Windows' end close it, since the hotkey lives on its handle.
5. Run the `accessibility-review` skill on a change here before it is pushed, and hear it with NVDA following the test plan at the time `docs/axKit/process.json` gives.

## Gotchas already learned

- The hidden window is not in the Window menu's window list (`WindowMenu.OpenWindows` takes visible windows only), which is why the hand-over needs `AppMessage.SendTo` and `FindRunning`.
- Hiding a window does not give the focus back by itself: Windows activates one of this process's own hidden windows, NVDA goes on showing the program from before, and typing goes nowhere. `ShowWindowInFront` keeps the foreground window in `_giveBackTo` when it is another program's, and `GiveForegroundBack`, the one rule, calls `SetForegroundWindow` on it whenever this process holds the front with the window hidden, allowed because the process is in front at that moment: as the window hides, on an activation while hidden, and three seconds after a start, which leaves the front to the program started.
- Starting hidden activated the hidden window: WinForms applies `TopMost` as it makes the handle, with a `SetWindowPos` that activates, so right after `AxKit.exe start --hidden` the active window was axStart's, invisible, and the first showing got no activation and was silent (2026-12-19). `TopMost` is therefore set only as the window shows (`HotkeyForm.ShowWindowInFront`, `src/AxKit.Forms/notes/hotkey.md`), never in a constructor, and the window shows without an activation, on top already, and takes the front after: NVDA drops the field's focus event for good while the window is neither in front nor always on top, which left the first showing activated, focused and unspoken while `Show` itself activated it (heard by `tests/nvda-scripts/axStart-first-showing.txt`); the log says "Shown without an activation" should a showing come without one again. For any other activation while hidden, `WndProc` answers a `WM_ACTIVATE` while the window is not visible (`IsWindowVisible`, since `Visible` changes before `ShowWindow` returns) with the same rule (`GiveForegroundBack`, posted). The log says "Activated while hidden; the front given back".
- `Move` is a `Control` member (an event's raiser); the method that moves the selection is `SelectMatch`.
- The installer tells axStart's process from the other apps' by its command line (`AxKit.exe start`), through `Win32_Process`, and stops it before it changes anything (AS-1.5).
