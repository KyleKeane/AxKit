# Where axAutomate's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axAutomate's own folders names a place that lists axAutomate or every app, and an outside call there a target that
lists axAutomate by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axAutomate writes

### workflow-runs

- What: A workflow run's own folder: the home of its windows and the files and folders its steps make.
- Where: a folder of its own under the temporary folder (Run.StepOf, Run.WriteSilence, AutomateForm.RunJobs)
- Kind: temporary, a file axKit makes for a moment or for a program it starts, under the temporary folder or its own local folder.
- Personal: possible: what a workflow's own steps write.
- Protection: judged in ToolDoorTests: the run's own folder, started by an act command, which asks; a step's path outside the run's folder is refused before a run from the window (ScriptLines).
- Kept: deleted after the run, unless it was asked to be kept.

### failed-workflow-logs

- What: The logs of a window script that failed, kept although the run's folder is deleted, by the command line over axAutomate's engine (tools/AxAutomate).
- Where: %TEMP%\axkit-automate-failed\<run>\<script>, FailedLogs.Folder
- Kind: temporary, a file axKit makes for a moment or for a program it starts, under the temporary folder or its own local folder.
- Personal: no: the logs of a run's own windows, never the user's.
- Protection: judged in ToolDoorTests: a run's own logs under the temporary folder.
- Kept: the newest ten runs' folders alone (FailedLogs.RunsKept).

### run-registry-stand-in

- What: The registry stand-in a window script's run seeds for a window to read in place of the computer's own (axProcess's Startup view), deleted by the command line over axAutomate's engine when the script's run ends.
- Where: HKEY_CURRENT_USER\Software\AxKit\Runs\<the run's mark> (RunRegistryKey.Delete)
- Kind: registry, a value of the Windows registry.
- Personal: no: a stand-in of the run's own.
- Protection: judged in ToolDoorTests: only the key of the run's own mark is deleted, never the key above it.
- Kept: deleted when the script's run ends.

Besides, axAutomate writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axAutomate reaches outside itself

### axKit

- Kind: program.
- What: axKit itself, this very program file: a new window of an app, the restart under its own name when started through an Open with hard link, the restart after an update, a window an AI assistant asked for through axKit Tools, the windows and the server of axKit Tools of a workflow's run (axAutomate, on the run's own desktop).
- How: a new process of this program file (or the installed `AxKit.exe` after an update) with the app's verb and path; a test run's variables go only to a window of the run (security rule SR-35).
- What it reaches: nothing new: the same program.
- When: a new window at the user's command (the axKit menu, the Window menu, axFile's Open with axKit apps and access layers) or at an AI assistant's axkit_open; the restart after an update; the background apps at the first start of the Store's copy; in axAutomate, the windows and the server of axKit Tools of a workflow's run, on the run's own desktop.
- Guarded by: SR-5, SR-6, SR-29, SR-105 and SR-116 (docs/axKit/security.md).
- Also reached by: every app.

### Workflow commands

- Kind: program.
- What: the command line of a workflow's `run` step (a test's `git init`, `findstr`, `copy`), through Windows' own `cmd.exe`, when a workflow runs: in axAutomate's window (F5) or with tools/AxAutomate.
- How: `cmd.exe /d /s /c "<command line>"` without a window, in the run's own folder, both outputs read, waited for up to 60 seconds and ended with its process tree after that.
- What it reaches: whatever the command reaches, with the user's rights; the workflows of `tests/scripts` make and read files in the run's folder.
- When: only in a workflow's run step, when the user runs a workflow in axAutomate (F5) or with tools/AxAutomate.
- Guarded by: SR-67, SR-68 and SR-108 (docs/axKit/security.md).

### Test automation

- Kind: pipe.
- What: the automation channel of a window of a workflow's run, in a run only: axAutomate's window (F5) or tools/AxAutomate, the bundle's own test driver, starts the run's windows on a desktop of the run's own with the run's secret (`AXKIT_AUTOMATION`), and each opens the pipe `axkit-auto-<process id>` for it. Never in normal use; the user's own windows never open it.
- How: a named pipe this Windows account alone may open; the run's secret and folder are handed to the run's windows alone in their own environment, and go from it to the window's memory at its start (security rule SR-35).
- What it reaches: nothing on the network.
- When: only in an automated run (axAutomate's F5 or tools/AxAutomate), never in normal use: each window of the run opens its pipe, and axAutomate connects to it.
- Guarded by: SR-30 and SR-35 (docs/axKit/security.md).
- Also reached by: every app.

Besides, axAutomate reaches what every app reaches: GitHub (network), Claude Code (program), Installers (program), Windows (program) and axKit Tools (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axAutomate"]
    app -->|writes| p1[("workflow-runs")]
    app -->|writes| p2[("failed-workflow-logs")]
    app -->|writes| p3[("run-registry-stand-in")]
    app -->|reaches| t1(["axKit, program"])
    app -->|reaches| t2(["Workflow commands, program"])
    app -->|reaches| t3(["Test automation, pipe"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
