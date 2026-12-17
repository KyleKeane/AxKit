# Where axCalc's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axCalc's own folders names a place that lists axCalc or every app, and an outside call there a target that
lists axCalc by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axCalc writes

### saved-as-text

- What: A window's text saved as a file the user names in Windows' save dialog: axCalc's history, axChatLocal's conversation, a console's transcript.
- Where: the file the user chooses (CalcForm.SaveHistory, ChatForm.SaveConversation, ConsoleForm.Export)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: what the window showed.
- Protection: the file door (ToolDoor.WriteFile); only at the user's own save and his choice of the file.
- Kept: the user's file.
- Also written by: axChatLocal, axTerminal and axChatCloud.

Besides, axCalc writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axCalc reaches outside itself

axCalc reaches nothing outside itself of its own: no network request, program or pipe but what every app reaches, GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axCalc"]
    app -->|writes| p1[("saved-as-text")]
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
