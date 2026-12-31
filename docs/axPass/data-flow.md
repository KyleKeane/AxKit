# Where axPass's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axPass's own folders names a place that lists axPass or every app, and an outside call there a target that
lists axPass by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axPass writes

### pass-database

- What: The file the user names for a new KeePass database: made beside it under a name of its own by KeePassXC's tool, and put in its place once made, a database already there copied into its backups first.
- Where: the file the user chooses in Windows' save dialog (PassForm.NewDatabase)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: an existing file the user chose to write over.
- Protection: the file door (ToolDoor.WriteFile); Windows' dialog asks before an existing file is replaced.
- Kept: the user's file.

### pass-backups

- What: A copy of the KeePass database made before the first change after an unlock.
- Where: "<database> backups" beside the database (Backups.Make)
- Kind: backup, a copy kept before a change, or of a file that could not be read.
- Personal: yes: the database, encrypted by KeePass as it was.
- Protection: the file door (ToolDoor.WriteFile); the copy is the database's own bytes, encrypted with its master password.
- Kept: the newest copies alone (Backups.Keep); older ones are deleted.

Besides, axPass writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axPass reaches outside itself

### KeePassXC

- Kind: program.
- What: KeePassXC's command-line tool, `keepassxc-cli.exe`, from the user's installation of KeePassXC, found in its folder or on the PATH.
- How: one process per command with the database's path, the master password on its standard input, both outputs read under a time limit.
- What it reaches: nothing on the network: the tool has no network feature; it reads and writes the database file.
- When: one process per command on the database the user opened, the master password the user typed on its input.
- Guarded by: SR-70, SR-72 and SR-82 (docs/axKit/security.md).

Besides, axPass reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axPass"]
    app -->|writes| p1[("pass-database")]
    app -->|writes| p2[("pass-backups")]
    app -->|reaches| t1(["KeePassXC, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
