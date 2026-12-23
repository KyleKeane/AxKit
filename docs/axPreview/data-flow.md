# Where axPreview's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axPreview's own folders names a place that lists axPreview or every app, and an outside call there a target that
lists axPreview by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axPreview writes

### clipboard-picture

- What: The picture on the clipboard, saved for the viewer to read at Read the clipboard's picture.
- Where: %LOCALAPPDATA%\AxKit\axPreview\clipboard-<time>.png (TextEditorForm.ReadClipboardPicture)
- Kind: temporary, a file axKit makes for a moment or for a program it starts, under the temporary folder or its own local folder.
- Personal: yes: whatever the picture shows.
- Protection: axKit's own file at a place it chose (ToolDoor.WriteOwnFile): refused in a run through axKit Tools the user was not asked about.
- Kept: until the window that read it closes; what a window that ended badly left is deleted when a window next starts.
- Also written by: axDown and axJSON.

### preview-script

- What: axPreview's script that reads the text of a picture with Windows' own recognition.
- Where: %LOCALAPPDATA%\AxKit\axPreview\ocr.ps1, PictureText.ScriptPath
- Kind: cache, a file axKit downloads or makes again as it needs it.
- Personal: no.
- Protection: axKit's own file at a place it chose (ToolDoor.SkipsOwnFile).
- Kept: written again when it is missing or holds another text.

Besides, axPreview writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axPreview reaches outside itself

### Windows

- Kind: program.
- What: Windows itself: the shell (File Explorer's parts) and Windows' own programs by their full paths.
- How: ShellExecute with a file (the shell opens it with the program Windows has for it, or shows its Open with dialog), a web address (the default browser) or the verb `properties`; the shell's context menu interface IContextMenu for the Windows menu and the shell's own commands; the Open with dialog `SHOpenWithDialog`; `explorer.exe` for File Explorer; `ms-windows-store:` for axKit's page in the Microsoft Store app and `ms-settings:` for Windows' Startup apps page in the Settings app (the Store's copy, AX-13); `powershell.exe` for the installer's `install.ps1` and for axPreview's own script that asks Windows' text reader (`Windows.Media.Ocr`) for the text in a picture (docs/axPreview/SPEC.md AP-D11); the Service Control Manager to start a service.
- What it reaches: nothing on the network by itself; the browser, the program Windows picks for a file, a shell extension or a service then act on their own.
- When: at the user's command: a link opened in the browser, Show in File Explorer, Windows' Open with, the Store's page or Windows' Startup apps page in the Store's copy, the installer script of an update the user chose; in axFile, a file opened, Properties and the Windows menu; in axPreview, Open with Windows default and the text of a picture; in axProcess, a service the user starts.
- Guarded by: SR-5, SR-17, SR-23 and SR-71 (docs/axKit/security.md).
- Also reached by: every app, axFile and axProcess.

Besides, axPreview reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axPreview"]
    app -->|writes| p1[("clipboard-picture")]
    app -->|writes| p2[("preview-script")]
    app -->|reaches| t1(["Windows, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
