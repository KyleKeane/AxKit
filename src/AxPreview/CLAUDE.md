# axPreview, the app side

axPreview has no window of its own: it is the text editor shell (`src/AxKit.Forms/TextEditorForm`) in its read-only mode, with what differs as data (`EditorApp` with `ReadOnly` and `Refuse`). This folder holds that data, the key table and the texts. The pure code (`TextSniff`) is `src/AxPreview.Core`, with its own `CLAUDE.md`. The spec is `docs/axPreview/SPEC.md` ("SPEC.md" below); the guide `docs/axPreview/user-guide.md` is embedded by `AxPreview.csproj` for Help → User guide; the manual test plan is `docs/axPreview/nvda-test-plan.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\run.ps1 -App preview C:\path\to\README.md   # build AxKit and start axPreview on the file
.\run.ps1 -App preview                        # an empty window
dotnet build AxKit.sln
.\test.ps1 AxPreview
```

## Where things are

- `AxPreviewApp`: the entry point `Run` that axKit's `Program` calls (bundle AX-1.7): `--new` read off the command line, the one file through `AppHost.OnePath`, then, with a file and an open axPreview window, one `AppMessage.Send` with the verb `open` and no window of this process (SPEC.md AP-1.2); otherwise the shell's window on `App`, axPreview's `EditorApp`: name, verb, the settings file `axPreview.json` (the editors' `EditorSettings`), the file filter, the F1 text, the guide, axDown's key pairs, the Markdown resources, no commands, `ReadOnly: true`, `Refuse`, which turns `TextSniff.Refuse` into the notice the shell shows for a text too large, `Render` (`Page`: `Renderers.Render` as the shell's `ViewerPage`, SPEC.md AP-7) and `Details` (`FileDetails.Lines`, AP-6), which give the shell's read-only mode its Details list under the text, Ctrl+E by the page and Session → Open with (`TextEditorForm.Viewer.cs`).
- The window is `AxKit.Forms/TextEditorForm` in read-only mode (SPEC.md AP-D4: a flag on the record rather than a second window on the shared pieces, since the viewer is the editor without editing): the editor control read-only with the window's colours, no Undo or Redo, the Session menu with New window, Open, Open recent, Reload (F5), Read the clipboard's picture, Edit in axDown or axJSON (Ctrl+E, named after the file's kind; "axDown did not start" when `WindowMenu.StartKept` gives nothing back, `StartOrSay`), Open with, Show current file in and Exit; Ctrl+S says "Nothing to save here"; `l` says the line while the text has the focus (a command with `When` the text is focused); the shell's commands that write (Save as, Undo, Redo) are not made in read-only mode, so their keys do nothing (the window's menus and keys are one command list, docs/axKit/app-kit.md AK-2); a hand-over message in `WndProc` loads the file (`AppMessage.Receive`); the undo history, Save and the unsaved-changes questions never run, since the text never changes. The viewer's own part of the shell is `TextEditorForm.Viewer.cs`: a path that does not exist is the notice "File not found" (AP-1.1), a file the sniff passes and the reader refuses keeps the text (AP-2.2), and a hand-over leaves the update's progress notice alone.
- `AxPreviewKeys`: the window's keys (SPEC.md AP-3.2): the shell's viewer keys (`AxKit.Forms.EditorKeys.Viewer`) and axDown's navigation letters, `AxKit.Forms.MarkdownKeys`, the one table of both; `All` feeds the collision test and the F1 text names the same keys; `Jumps` is the list the shell and every notice text take.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's.

## Rules

1. Nothing moves the caret except the user's command; a reload, a word wrap change or a font change leaves it where it was. Nothing speaks on a plain key; the announcements are SPEC.md AP-4.
2. No second window: the notices are the shell's; the Windows file and font pickers are the only separate windows.
3. Run the `accessibility-review` skill on a change to the shell's read-only mode before it is pushed, and hear it with NVDA following the test plan at the time `docs/axKit/process.json` gives.

## Gotchas already learned

- A read-only `TextBox` paints itself in the control colour unless its `BackColor` and `ForeColor` are set to the window's; the shell sets them in read-only mode.
- `l` is a plain letter: the shell takes it only while the text has the focus, so that the Go to line field still accepts it.
- The hand-over's `SendMessage` waits for the answer: the shell sets `m.Result` to 1 and posts the load with `BeginInvoke`, so that a 32 MB file never holds the starting process.
