# Where axGIT's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axGIT's own folders names a place that lists axGIT or every app, and an outside call there a target that
lists axGIT by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axGIT writes

### hooks-text

- What: axGIT's Repository hooks saved as text at the user's Save.
- Where: Documents\axKit\axGIT\<repository> repository hooks <time>.txt (RepositoryHooks.Save)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: possible: the repository's name and its hooks' commands.
- Protection: the file door (ToolDoor.WriteFile) with the folder and the file.
- Kept: until the user deletes it.

### git-hooks-folder

- What: The empty folder of hooks every git run of axGIT is pointed at, so that no hook of a repository runs.
- Where: a folder of its own under the temporary folder (GitTrust.NoHooksFolder, or a fallback named by GitTrust.FallbackPrefix)
- Kind: temporary, a file axKit makes for a moment or for a program it starts, under the temporary folder or its own local folder.
- Personal: no.
- Protection: judged in ToolDoorTests: axGIT's own empty folder, made for a git run, which the program door holds (ProcessRun).
- Kept: emptied before each run; a fallback folder removed after its run.

Besides, axGIT writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axGIT reaches outside itself

### Git

- Kind: program.
- What: Git for Windows, the user's `git.exe`: looked for in `Git\cmd` under Program Files first, then in the folders of the PATH that are on a drive of this computer.
- How: one process per command, `git -C <repository> -c core.quotepath=false -c color.ui=never <command>`, with `GIT_TERMINAL_PROMPT=0`, `LC_ALL=C.UTF-8` and `GIT_PAGER=cat`; both outputs are read under a time limit.
- What it reaches: the repository's remotes on fetch, pull and push alone, after the user's consent for that server (AX-11.5); git's credential helper may ask for a sign-in in its own window. Every other command works on the repository on disk.
- When: one process per command axGIT runs, in a repository only after the user said git may run there (AG-1.6); it reaches a remote on fetch, pull and push alone.

Besides, axGIT reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axGIT"]
    app -->|writes| p1[("hooks-text")]
    app -->|writes| p2[("git-hooks-folder")]
    app -->|reaches| t1(["Git, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
