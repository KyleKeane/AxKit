# Where axTask's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axTask's own folders names a place that lists axTask or every app, and an outside call there a target that
lists axTask by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axTask writes

### item-lists

- What: The item lists: axTask's items and lists with their configurations, axTemplate's templates with their configuration and their Archive.
- Where: axTask's top folder (AppPaths.TasksFolder, Documents\axKit\Tasks, or the folder the user chose) and its project folders; axTemplate's folder (AppPaths.TemplatesRoot, Documents\axKit\Templates); written by Changes and TemplateStore
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: the user's tasks, notes and templates.
- Protection: Changes: a named exception of the file door, since Ctrl+Z takes an item's edit back; refused in axKit's own folders and in a .git or .claude part of a path in every run through axKit Tools; a file is compared with what was read before it is changed.
- Kept: the user's files; an archived item moves to the Archive, never deleted by axTask.
- Also written by: axTemplate.

### list-history

- What: A list's history of changes, one line for each change of an item, only while the list's Keep history is on (off at first, SPEC AX-5.12).
- Where: history.jsonl beside a list's list.json (ItemHistory.FileName)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: the values of the items as they changed.
- Protection: a named exception of the file door, written with an item's edit (ToolDoor.Exceptions).
- Kept: until the user clears it (Options, Clear the history of changes in this list, after a question, one step Ctrl+Z takes back, ItemHistory.ClearStep; a file that could not be read removed with no undo, ItemHistory.RemoveUnread) or deletes it; it grows until then.

### approval-key

- What: The maintainer's approval key for outside reports, its public half and the line that records a change of it.
- Where: approval-key.json, approval-key.pub and approval-key-change.txt in the folder above the outside reports list (OutsideReports.KeyFileOf)
- Kind: key, a key, kept encrypted or pinned.
- Personal: yes: a secret, the private half encrypted with the approval passphrase (AES-GCM, PBKDF2).
- Protection: the file door (ToolDoor.WriteFile) with every file it writes; written whole or not at all, the key last and by a move; the commands that write it are withheld from axKit Tools.
- Kept: until the passphrase is changed again or the maintainer deletes it.

Besides, axTask writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axTask reaches outside itself

### List actions

- Kind: program.
- What: a program that an action of an axTask list names: the action is written in the list's configuration, `list.json`, by the user, by another program or by an AI, and axKit checks nothing of it.
- How: without a window, run to its end under a time limit, in a job that ends with the axTask window. The program is fixed in the file and found on the search path or by its full path, never in the list's own folder and never off this computer; what the selected item holds reaches it only as single arguments or as its input, never as a command line. Asked about before its first run on this computer and after every change of the action, with the program and every argument written out; Cancel is the default answer.
- What it reaches: whatever the program does, with the user's rights; axKit does not know it, and the question says so. axTask's own code makes no network request.
- When: only when the user runs an action of a list, asked about before its first run on this computer and after every change of the action, Cancel the default answer (TK-7a).
- Guarded by: SR-46, SR-62, SR-63, SR-64 and SR-66 (docs/axKit/security.md).

Besides, axTask reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axTask"]
    app -->|writes| p1[("item-lists")]
    app -->|writes| p2[("list-history")]
    app -->|writes| p3[("approval-key")]
    app -->|reaches| t1(["List actions, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
