# Where axOpen's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axOpen's own folders names a place that lists axOpen or every app, and an outside call there a target that
lists axOpen by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axOpen writes

### sign-in-start

- What: The Run value that starts a background app at sign-in, written and removed by its Start with Windows.
- Where: HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run, one value per app (SignInStart.Apply)
- Kind: registry, a value of the Windows registry.
- Personal: no: the program file's path.
- Protection: the settings door (ToolDoor.SettingsCheck) before the key is opened; the Store's copy uses its startup task instead.
- Kept: until the user turns Start with Windows off.
- Also written by: axClipboard, axHelp and axTemplate.

Besides, axOpen writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axOpen reaches outside itself

### User programs

- Kind: program.
- What: programs the user chose: one added to axFile's Open with list, by the path the user gave (a script runs through Windows PowerShell); one picked in axOpen, by its name in the shell's Applications folder or its target file.
- How: started through the shell with the selected entries' paths as arguments (axFile), or as the Start menu starts it, as administrator when the user asks (axOpen).
- What it reaches: whatever the program does, with the user's rights.
- When: only the program the user picks: in axFile one the user added to Open with, on the selected entries; in axOpen the one the user chooses to start.
- Guarded by: SR-17, SR-45 and SR-47 (docs/axKit/security.md).
- Also reached by: axFile.

Besides, axOpen reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axOpen"]
    app -->|writes| p1[("sign-in-start")]
    app -->|reaches| t1(["User programs, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
