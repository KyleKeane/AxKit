# Where axHelp's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axHelp's own folders names a place that lists axHelp or every app, and an outside call there a target that
lists axHelp by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axHelp writes

### ai-folder-snapshot

- What: What AI help's last yes for a working folder covered: each file Claude Code obeys there, by its path in the folder and its hash.
- Where: %APPDATA%\AxKit\ai-folder-files.json, AppPaths.AiFolderFilesFile
- Kind: settings, a file of settings in axKit's settings folder or a template of one the user edits.
- Personal: possible: the names of the files in the working folder.
- Protection: SettingsFile.Change and its settings door, written only after the user's yes; a file that does not read is moved aside first (unreadable-settings-copy).
- Kept: until the next yes writes it again, or the user deletes it.

### screenshots

- What: axHelp's pictures of a window, taken by its screenshot hotkey for Claude to read.
- Where: screenshots in Claude's working folder (ScreenPicture.Capture, from HelpForm.TakeScreenshot)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: what was on the screen.
- Protection: the file door (ToolDoor.WriteFile); refused before anything is written when a sensitive window of axKit's is in the picture (ScreenshotWindow.Refusal).
- Kept: the newest HelpSettings.ScreenshotsKept alone; older ones are deleted.

### sign-in-start

- What: The Run value that starts a background app at sign-in, written and removed by its Start with Windows.
- Where: HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run, one value per app (SignInStart.Apply)
- Kind: registry, a value of the Windows registry.
- Personal: no: the program file's path.
- Protection: the settings door (ToolDoor.SettingsCheck) before the key is opened; the Store's copy uses its startup task instead.
- Kept: until the user turns Start with Windows off.
- Also written by: axOpen, axClipboard and axTemplate.

Besides, axHelp writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axHelp reaches outside itself

axHelp reaches nothing outside itself of its own: no network request, program or pipe but what every app reaches, GitHub (network), Claude Code (program), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axHelp"]
    app -->|writes| p1[("ai-folder-snapshot")]
    app -->|writes| p2[("screenshots")]
    app -->|writes| p3[("sign-in-start")]
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
