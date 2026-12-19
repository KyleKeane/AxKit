# Where axJSON's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axJSON's own folders names a place that lists axJSON or every app, and an outside call there a target that
lists axJSON by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axJSON writes

### text-documents

- What: The document an editor saves: the file it opened, or the one the user names at Save as.
- Where: the user's file (TextDocument.Write, from TextEditorForm)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: the user's document.
- Protection: SafeFile: the file door, and the file written whole through a file beside it and a move.
- Kept: the user's file.
- Also written by: axDown.

### clipboard-picture

- What: The picture on the clipboard, saved for the viewer to read at Read the clipboard's picture.
- Where: %LOCALAPPDATA%\AxKit\axPreview\clipboard-<time>.png (TextEditorForm.ReadClipboardPicture)
- Kind: temporary, a file axKit makes for a moment or for a program it starts, under the temporary folder or its own local folder.
- Personal: yes: whatever the picture shows.
- Protection: axKit's own file at a place it chose (ToolDoor.WriteOwnFile): refused in a run through axKit Tools the user was not asked about.
- Kept: until the window that read it closes; what a window that ended badly left is deleted when a window next starts.
- Also written by: axDown and axPreview.

Besides, axJSON writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axJSON reaches outside itself

axJSON reaches nothing outside itself of its own: no network request, program or pipe but what every app reaches, GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axJSON"]
    app -->|writes| p1[("text-documents")]
    app -->|writes| p2[("clipboard-picture")]
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
