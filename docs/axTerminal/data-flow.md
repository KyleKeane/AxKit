# Where axTerminal's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axTerminal's own folders names a place that lists axTerminal or every app, and an outside call there a target that
lists axTerminal by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axTerminal writes

### saved-as-text

- What: A window's text saved as a file the user names in Windows' save dialog: axCalc's history, axChatLocal's conversation, a console's transcript.
- Where: the file the user chooses (CalcForm.SaveHistory, ChatForm.SaveConversation, ConsoleForm.Export)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: what the window showed.
- Protection: the file door (ToolDoor.WriteFile); only at the user's own save and his choice of the file.
- Kept: the user's file.
- Also written by: axCalc, axChatLocal and axChatCloud.

### recordings

- What: A console's raw stream and its index, recorded at Options, Developer, Record raw stream, for a fixture.
- Where: %LOCALAPPDATA%\AxKit\recordings, or the file the user chooses (ConsoleForm.RecordingsFolder, StreamRecorder)
- Kind: recording, a recording of a console's output the user started.
- Personal: yes: everything the console showed, account details and paths among it.
- Protection: the file door (ToolDoor.WriteFile) for the recording; the folder is axKit's own (ToolDoor.SkipsOwnFile).
- Kept: until the user deletes it.
- Also written by: axChatCloud.

Besides, axTerminal writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axTerminal reaches outside itself

### Shells

- Kind: program.
- What: the user's shell for axTerminal: Windows PowerShell (`powershell.exe`) and Command Prompt (`cmd.exe`), Windows' own by their full paths; Git Bash (`Git\bin\bash.exe` of Git for Windows, never a bash.exe on the PATH); PowerShell 7 (`pwsh.exe` in `PowerShell\7` under Program Files first, then in the folders of the PATH that are on a drive of this computer).
- How: in a ConPTY pseudo console (PtyHost), as a terminal runs it, with axTerminal's prompt marks handed in on the command line for the two PowerShells (`-EncodedCommand`) and through the environment for Command Prompt and Git Bash; a custom shell and a shell of the user's own get none.
- What it reaches: whatever the commands the user types reach, with the user's rights.
- When: as an axTerminal window starts its shell, the one the user chose; the shell then runs what the user types.
- Guarded by: SR-17, SR-20, SR-45 and SR-73 (docs/axKit/security.md).

Besides, axTerminal reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axTerminal"]
    app -->|writes| p1[("saved-as-text")]
    app -->|writes| p2[("recordings")]
    app -->|reaches| t1(["Shells, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
