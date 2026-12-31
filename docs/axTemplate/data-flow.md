# Where axTemplate's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axTemplate's own folders names a place that lists axTemplate or every app, and an outside call there a target that
lists axTemplate by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axTemplate writes

### item-lists

- What: The item lists: axList's items and lists with their configurations, axTemplate's templates with their configuration and their Archive.
- Where: axList's top folder (AppPaths.ListsFolder, Documents\axKit\Lists, or the folder the user chose) and its project folders; axTemplate's folder (AppPaths.TemplatesRoot, Documents\axKit\Templates); written by Changes and TemplateStore
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: the user's tasks, notes and templates.
- Protection: Changes: a named exception of the file door, since Ctrl+Z takes an item's edit back; refused in axKit's own folders and in a .git or .claude part of a path in every run through axKit Tools; a file is compared with what was read before it is changed.
- Kept: the user's files; an archived item moves to the Archive, never deleted by axList.
- Also written by: axList.

### sign-in-start

- What: The Run value that starts a background app at sign-in, written and removed by its Start with Windows.
- Where: HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run, one value per app (SignInStart.Apply)
- Kind: registry, a value of the Windows registry.
- Personal: no: the program file's path.
- Protection: the settings door (ToolDoor.SettingsCheck) before the key is opened; the Store's copy uses its startup task instead.
- Kept: until the user turns Start with Windows off.
- Also written by: axOpen, axClipboard and axHelp.

Besides, axTemplate writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axTemplate reaches outside itself

axTemplate reaches nothing outside itself of its own: no network request, program or pipe but what every app reaches, GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axTemplate"]
    app -->|writes| p1[("item-lists")]
    app -->|writes| p2[("sign-in-start")]
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
