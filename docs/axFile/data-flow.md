# Where axFile's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axFile's own folders names a place that lists axFile or every app, and an outside call there a target that
lists axFile by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axFile writes

### user-files

- What: What axFile does to the user's files and folders: a new file or folder, a rename, a move, a copy, a deletion and their undo, a zip made or unpacked, and the mark of a downloaded file on what it unpacks.
- Where: the user's paths (FileOperations, Archives)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: the user's files.
- Protection: the file door (ToolDoor.WriteFile or WriteCheck) with every path it changes; the shell's operation for a copy, a move and a deletion to the Recycle Bin.
- Kept: the user's files.

Besides, axFile writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axFile reaches outside itself

### Windows

- Kind: program.
- What: Windows itself: the shell (File Explorer's parts) and Windows' own programs by their full paths.
- How: ShellExecute with a file (the shell opens it with the program Windows has for it, or shows its Open with dialog), a web address (the default browser) or the verb `properties`; the shell's context menu interface IContextMenu for the Windows menu and the shell's own commands; the Open with dialog `SHOpenWithDialog`; `explorer.exe` for File Explorer; `ms-windows-store:` for axKit's page in the Microsoft Store app and `ms-settings:` for Windows' Startup apps page in the Settings app (the Store's copy, AX-13); `powershell.exe` for the installer's `install.ps1` and for axPreview's own script that asks Windows' text reader (`Windows.Media.Ocr`) for the text in a picture (docs/axPreview/SPEC.md AP-D11); the Service Control Manager to start a service.
- What it reaches: nothing on the network by itself; the browser, the program Windows picks for a file, a shell extension or a service then act on their own.
- When: at the user's command: a link opened in the browser, Show in File Explorer, Windows' Open with, the Store's page or Windows' Startup apps page in the Store's copy, the installer script of an update the user chose; in axFile, a file opened, Properties and the Windows menu; in axPreview, Open with Windows default and the text of a picture; in axProcess, a service the user starts.
- Guarded by: SR-5, SR-17, SR-23 and SR-71 (docs/axKit/security.md).
- Also reached by: every app, axPreview and axProcess.

### User programs

- Kind: program.
- What: programs the user chose: one added to axFile's Open with list, by the path the user gave (a script runs through Windows PowerShell); one picked in axStart, by its name in the shell's Applications folder or its target file.
- How: started through the shell with the selected entries' paths as arguments (axFile), or as the Start menu starts it, as administrator when the user asks (axStart).
- What it reaches: whatever the program does, with the user's rights.
- When: only the program the user picks: in axFile one the user added to Open with, on the selected entries; in axStart the one the user chooses to start.
- Guarded by: SR-17, SR-45 and SR-47 (docs/axKit/security.md).
- Also reached by: axStart.

Besides, axFile reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axFile"]
    app -->|writes| p1[("user-files")]
    app -->|reaches| t1(["Windows, program"])
    app -->|reaches| t2(["User programs, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
