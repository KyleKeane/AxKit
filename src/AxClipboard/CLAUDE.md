# axClipboard, the window

The WinForms side of axClipboard, the clipboard history: a background process with one hidden window that a global hotkey shows, a search field with the caret always in it, the items under it that never take the focus, a status bar, the bundle's notices. The window stands on `AxKit.Forms/HotkeyForm`, shared with axOpen (the hidden window, the hotkey, the showing and hiding, the rule of the foreground); the gotchas of the foreground are in `src/AxOpen/CLAUDE.md`. The pure code (the history, what a copy is kept for, the settings) is `src/AxClipboard.Core`, with its own `CLAUDE.md`. The spec is `docs/axClipboard/SPEC.md` ("SPEC.md" below); the guide `docs/axClipboard/user-guide.md` is embedded by `AxClipboard.csproj`; the manual test plan is `docs/axClipboard/nvda-test-plan.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\run.ps1 -App clipboard               # build AxKit and start axClipboard with its field shown; quit an installed axClipboard first
.\test.ps1 AxClipboard
```

## Where things are

- `AxClipboardApp`: the entry point `Run` (bundle AX-1.7), its first statement `AxKit.Core/CrashReport.LeaveHeapOut` (security rule SR-124, bundle AX-11.14a): `--hidden`, the mutex `Local\AxKit.AxClipboard` (`AppPaths.OneAtATime`), a second start's "show" through `AppMessage.SendTo`, as axOpen's, all inside `AppHost.OneCopy`, which asks about a running copy that does not answer (bundle AX-1.9).
- `ClipForm`: the controls, and the menus and keys as one command list (SPEC.md CP-5.1, CP-5.2; docs/axKit/app-kit.md AK-2: `Add` for a menu item with its key, from `AxClipboardKeys`; the match keys first through `HotkeyForm.AddMatchKeys`; no key switch); the hooks of `HotkeyForm` (`PrepareShowing` with the list made again, `AfterShowing`; the history is in memory only and never written, SPEC.md CP-3.4, CP-D5; a kept history an earlier version left in the file or its copy, which `ClipSettings.Load` removed, is said once through the base's `SayAtStart` with `ClipSettings.KeptHistoryRemovedText`, at the first showing, after a hidden start too; every Log call here passes literals alone and no file is written here, `NoClipboardTextOnDiskTests`); the hotkey, Start with Windows and the Hide, Quit, Hotkey and Say the first match items are `HotkeyForm`'s, from the app's `ClipSettings`); `OnHandleCreated` (`AddClipboardFormatListener`; the Run value is the base's, which the Store's copy never writes: there Options, General's item opens Windows' Startup apps page instead of the toggle, `HotkeyForm.StartWithWindowsItem`, bundle AX-13.4); `WndProc` (`WM_CLIPBOARDUPDATE` posted to `ReadClipboard`); `ReadClipboard` (the excluding formats through `PrivateClipboard.HasExcludingFormat`, the history value through `PrivateClipboard.FlagValue` of AxKit.Forms, which reads it with the clipboard's own calls since WinForms' `GetData` is obsolete in .NET 10, and gives 0, kept out, for a value that is there and cannot be read, the format names `AxKit.Core/ClipboardFormats`; the text through `Clipboard.GetText`; `PrivateClipboard.Sequence` taken before and after the three, and a difference, another copy landed in between, read again like a held clipboard; a clipboard held open, or with no text yet, read again after 100 ms, three reads in all; every reading again through its one local function `ReadAgain`, nothing thrown to reach it; `ClipPolicy.Keeps`); the items (`Fill` through `HotkeyForm.ShowMatches` and the hooks `MatchCount`, `SpokenMatch`, `NothingSaid`, `SayFirstMatch`, `Refill`; the 300 ms pause, `SelectMatch` with the edge sound and the match keys (`AddMatchKeys`) are `HotkeyForm`'s); the commands (`Paste`: on the clipboard, `HideWindow`, then after 150 ms Ctrl+V through `SendInput` only when `ForegroundBefore` is in front again, the decision `ClipPaste.SendsCtrlV` of AxClipboard.Core; `CopyOnly`, `ReadInFull`, `RemoveSelected`, `ClearHistory`, `TogglePause`).
- The selection as the words searched (SPEC.md CP-2.6, the maintainer's word of 2026-12-22; the bundle's launch sequence, docs/axKit/framework.md FW-6.5): `OnHotkey` is the hotkey window's one call, `ShowWithSelection(ClipHistory.SearchFrom)` (`src/AxKit.Forms/notes/hotkey.md`: the take before the window takes the front, SR-104, then the field with the line selected whole and the items made from it, said as typed words are); `OnVisibleChanged` empties the field as the window hides. In a test run of the Test build alone (`docs/axKit/test-build.json`; Release holds none of it) a second start's `--search-key <words>` (`AxClipboardApp.SearchKeyRequest`, `TakeHandOver`) brings words in place of a take (`tests/scripts/axClipboard/06-the-selection-searched.txt`).
- `AxClipboardKeys`: the window's keys (SPEC.md CP-5.2; bundle AX-8); the arrow and end keys keep axOpen's names. Shift+Enter is axFile's Preview too, in KeyTests' known list.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's.

## Rules

1. The caret stays in the field: no key moves the focus to the list; every move is one announcement on the field.
2. Nothing is said when a copy is kept or when the window hides; a copied text never goes into the log (bundle rule 6).
3. A paste is Ctrl+V to the window the user came from, and to no other (SPEC.md CP-D3).
4. Run the `accessibility-review` skill on a change here before it is pushed, and hear it with NVDA following the test plan at the time `docs/axKit/process.json` gives, axOpen's too while the two share `HotkeyForm`.
5. axClipboard is a sensitive app (`Dispatch.App.Holds`, SPEC.md CP-6.4, bundle `mcp.md` MC-4.6): its door to axKit Tools is
   the window base's, in the window's memory, opened only by the Session menu's Open this window to axKit Tools after
   its notice (`AxKitToolsSetup.OpenThisWindow`), never by a setting, a file or a start option; every hiding of the
   window closes it, silently (`HotkeyForm.HideWindow`), and so does Quit. While it is
   open, another program coming to the front does not hide the window (`HideIfAnotherProgramIsInFront` asks the door;
   the coordinator's decision, SPEC.md CP-6.4), so only the user's own hides close it, and the notice says so. Kept up
   so, the window is not on top of other programs and the program that came in front is the one a paste goes into
   (`AxKit.Core/HotkeyWindow`, the door's own open and close). Nothing here
   opens it, and nothing here hides the window but through `HideWindow` (`SensitiveDoorTests`).
   `ClipForm.HoldingAtDoor` names the history to the door's question (a list over the
   window, `AxKitForm.ShowDoorQuestion`), with its count, its change counter (`ClipHistory.Changes`) and the details' sentence of a copy made while the door is open (`CopiedWhileOpen`), whose answers clear it first through `ClearNow` (the same clearing as Clear history,
   without its question) or keep it; Clear history and Remove this item are `CommandPalette.NeverForAxKitTools`; Paste
   declares what it sends (`Command.Payload`, `PastePayload`: the window in front named through `WindowOwner.Describe`
   and the clip whole, `McpRun.SentPaste`; the window's handle is in the raw payload, so the Yes refuses another
   window). The window is left out of pictures of the screen by the window base, from the same sensitivity
   (`AxKitForm.LeftOutOfScreenPictures`, bundle AX-11.14); nothing here sets it.

## Gotchas

- The window's own `Clipboard.SetText` (a paste, a copy) raises `WM_CLIPBOARDUPDATE` too; the item then moves to the top, which is what Enter means anyway.
- `SendInput` into a program running as administrator is refused by Windows without an error (UIPI); the text is on the clipboard and the guide says to press Ctrl+V there.
