# axDown, the window

The WinForms side of axDown: one plain edit control named after the file, a menu bar and a status bar. Its pure code (`TextDocument`, `EditorSettings`, `MarkdownOutline`) is in `src/AxKit.Core`, shared, tested in `tests/AxKit.Tests`. The spec is `docs/axDown/SPEC.md` ("SPEC.md" below); the guide `docs/axDown/user-guide.md` is embedded by `AxDown.csproj`; the manual test plan is `docs/axDown/nvda-test-plan.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\run.ps1 -App down C:\path\to\notes.md    # build AxKit and start axDown on the file (close a running AxKit first)
.\run.ps1 -App down                        # docs\axDown\tutorial.md, the guided tour with every Markdown structure to practise on
dotnet build AxKit.sln
.\test.ps1 AxKit     # TextDocumentTests, EditorSettingsTests, MarkdownOutlineTests, TextJumpsTests
```

## Where things are

- `AxDownApp`: the entry point `Run` that axKit's `Program` calls (bundle AX-1.7), one call into `AxKit.Forms.EditorHost.Run` with `App`, axDown's `EditorApp` record: name, verb, settings file, file filter, F1 text, guide, the Markdown key pairs, the Markdown resources pages, no commands on the whole text, and the format commands of SPEC.md AD-12 (`FormatCommands`: each one function of `AxKit.Core.MarkdownEdit`, given to the shell as an `EditorChange`); the moves of AD-12.7 (`MoveCommands`, Actions, Move: each one function of `AxKit.Core.MarkdownMove`; Alt+Right and Alt+Left, `AxDownKeys.UnitDeeper` and `UnitShallower`, are `MarkdownMove.Depth`, which chooses by the line: a plain line, a list item or a heading with its section, AD-D11) and the heading section's places of AD-2.3b (`MarkdownKeys.Places`, shared with axPreview); and the main action of AD-12.8, New section or list item on Ctrl+Enter (`MainAction`, `AxKit.Core.MarkdownContinue.Add`), which takes Ctrl+Enter from Save.
- The window is `AxKit.Forms/TextEditorForm`, the text editor shell shared with axJSON. Sections in those files (`TextEditorForm.cs`; `TextEditorForm.Files.cs`, the document; `TextEditorForm.Viewer.cs`, the viewer alone): menus (Session, Actions, Navigation, Context, Options, then the bundle's Window, axKit and Help), the editor, the document (load, save, save as, the changed-on-disk question, the unsaved-changes question), find, go to line and the navigation jumps and the Next and Previous submenus (from the app's `Jumps` through the shared `TextJump`, section 9), the app's commands, title and status, word wrap, fonts and the window, notices, help and updates, the menu items made from the key tables.
- `AxDownKeys`: the window's keys (SPEC.md AD-5): the Markdown letters (`AxKit.Forms.MarkdownKeys`, shared with axPreview) and the shell's keys (`AxKit.Forms.EditorKeys`), together in `All`; the bundle-wide ones are `AxKit.Forms.BundleKeys`. Every key is a command of the window's one command list (docs/axKit/app-kit.md AK-2): `TextEditorForm` makes each menu item and its key from one `Command` (`Add`, or `AddKey` for a key without an item: Tab, and the Show in File Explorer and Word wrap items, which go into submenus the base makes), and the base runs the list after the common keys, first match in registration order; the app's `EditorCommand`s (axJSON's Format) and `Jumps` become commands the same way. The keys the edit control would otherwise act on first are its `OnEditorKeyDown` (Page Up and Page Down and the line, paragraph and new line keys are `AxKitTextBox`'s own, bundle AX-8.19; the Ctrl+H, Ctrl+I, Ctrl+J and Ctrl+M guard, Alt+Backspace as Undo), and nowhere else; the menu items only display the keys (`ShortcutKeyDisplayString` from `BundleKeys.Text`), so that the keys stay off while a notice shows.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's (`AxKit.Core.BundleAbout`).
- Shared pieces used from `AxKit.Forms`: `OverlayPanel` and `Notice` (every question of the window's own), `ControlArea` (the Go to line field), `EditKeys` (the page and paragraph keys), `StatusLayout`, the window base's `Announce` (through `EventDoor`); from `AxKit.Core`: `AppPaths`, `Log`, `EditorSettings`; the update flow, the fonts, the window's place and its accessible object are the window base's (`AxKitForm`).

## Rules

1. Every control gets an `AccessibleName` (the editor's is the file's name). Nothing moves the caret except the user's command (find, go to line); a save, a reload or a word wrap change puts it back where it was. Nothing speaks on a plain key; the announcements are the list in SPEC.md AD-7, through one UI Automation notification on the editor (or on the notice while one shows).
2. No second window: questions and errors go through `ShowNotice`; the Windows file and font pickers are the only separate windows.
3. Run the `accessibility-review` skill on a change here before it is pushed, and hear it with NVDA following the test plan at the time `docs/axKit/process.json` gives.

## Gotchas

- In an EDIT control Ctrl+H, Ctrl+I, Ctrl+J and Ctrl+M arrive as Backspace, Tab, line feed and Enter characters: `OnEditorKeyDown` swallows the unhandled ones (SPEC.md AD-5.1), and a handled one sets `SuppressKeyPress`.
- Changing `WordWrap` recreates the control's handle and loses the caret; `ToggleWordWrap` saves and restores the selection.
- `GetLineFromCharIndex` counts wrapped rows while word wrap is on; the line and column of the status bar and Go to line count the file's lines by scanning the text for `\n` (`Position`), 300 ms after the last key so that typing stays cheap.
- `_editor.Text` copies the whole text on every read; it is read on command, by the status timer and, for the undo history (SPEC.md AD-2.5), once per change in `TextChanged`, accepted for the files the editor holds; nothing else reads it per keystroke.
- The form's `AccessibleRole` is `Window`: NVDA speaks a window with that role when it opens ("README.md - axDown window"); without it the window is a nameless pane and only the field is heard.
- The notice state is the window base's `NoticeOpen`, not the panel's `Visible` (false for every child while the form is not shown); the same flag keeps the window's shortcuts and Alt/F10 off while a notice shows (see `src/AxChatCloud/CLAUDE.md` for the full story of these behaviours, which every window shares).
- The notice flow (`ShowNotice`, `CloseNotice`, `Announce`), the fonts, the window's place and the update flow are the window base's, `AxKit.Forms/AxKitForm` (bundle AX-6.5).
