# axWorkflow, the window

The WinForms side of axWorkflow: the item apps' window (`AxKit.Forms/ItemForm`) over a folder of workflows, which views them (SPEC.md AU-6a) and runs them, Ctrl+R (AU-6b); changing them comes later. The pure code is `src/AxWorkflow.Core`, with its own `CLAUDE.md`. The spec is `docs/axWorkflow/SPEC.md` ("SPEC.md" below); the guide `docs/axWorkflow/user-guide.md` is embedded by `AxWorkflow.csproj` for Help, User guide; the manual test plan is `docs/axWorkflow/nvda-test-plan.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\run.ps1 -App workflow               # build axKit and start axWorkflow
.\test.ps1 AxWorkflow                 # the tests in the Test build (tools\build-kind.ps1)
```

## Where things are

- `AxWorkflowApp`: the entry point `Run` that axKit's `Program` calls (bundle AX-1.7), one call into `AxKit.Forms/AppHost.Run`.
- `AutomateForm`: the window on `ItemForm`: the levels (a stack of folders, then one workflow), the rows from `StepText.Rows`, the details from `StepText.Details`; every change refused with `ViewOnly`, through the window base's `Refuse`; Ctrl+O and Ctrl+J its own. The selection (SPEC.md AU-4.4a, bundle AX-8.16): `HasSelection`, `CanSelectRow` (a workflow of a folder's level), `NothingToSelect` (a folder's words, `FolderNotSelected`), `LevelIdentity` (the folder and the workflow gone into); `RunCommand` hands the selected workflows' files to the run, which runs those and no other.
- `AutomateForm.Run.cs` (SPEC.md AU-6b): Ctrl+R and Escape; the run on a background thread of its own (the files read there) through `ScriptRunner.Play(..., hosted: true)` with this program file as the run's exe; failing steps and each end posted to the window (`Post`) and said without interrupting (`RunSentences`); the outcomes by path, which the rows and the details read.
- `AxWorkflowKeys`: the window's keys (bundle AX-8), `ItemKeys.All` without Escape, which is Stop the run here (Escape stops a run before it gives a selection up), the bundle's selection keys, and its own; `All` feeds the collision test and the F1 text names the same keys.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's.

## Rules

1. Every control gets an `AccessibleName`; nothing speaks on an arrow key.
2. No second window (bundle AX-7.2): questions are notices.
3. Run the `accessibility-review` skill on a change here before it is pushed, and hear it with NVDA following the test plan at the time `docs/axKit/process.json` gives.

## Gotchas

- The F1 text's list of every key is made from the window's commands (bundle AX-7.2a), the keys this version only refuses among them; the hand-written part says in one sentence that they say so.
- A run inside the runner's own hidden desktop starts its windows on a further desktop of its own; that works (`tests/scripts/axWorkflow/02-run.txt`). In a script's `file` step, write `{temp}` for the inner run's `{temp}` and never a file name starting with n after a backslash (`\n` is a new line there).
- The run's thread is a background thread: a window closed during a run starts a foreground thread that waits up to 15 s for the run, then ends the run's own processes (`Run.Abandon`), so the process never stays invisible. Every exception on the run's thread is caught: one escaping it would end the user's window.
- Every call of `ScriptLines.CannotRun` or `Prepare` here passes `confined: true` (AU-6b.8), which also refuses a workflow that opens a sensitive app (AU-6b.10), and every `ScriptRunner.Play` passes `hosted: true`, which holds the same rule at the first step and at run time. A run with `run` steps, with a step that writes the settings its windows start with (under the `home` folder of the run's folder), with a start line that names a program for its window, opens a window on those settings or tells its window to write a file outside the run's folder, or that is live by its `# Needs:` line, waits on its thread for the notice of `CommandsAllowed` (AU-D11), Cancel the default; a closed window or a stop is a Cancel (the wait is `QuestionWait.Answered` of the Core, tested there without a window). The notice's title, its words and whether it is asked are `RunSentences.QuestionTitle` and `RunSentences.Question` of the workflows that will run (the live ones counted by the very `ScriptReader.IsLive` that lifts the guard for each), asked before the first `ScriptRunner.Play`. `WorkflowSettingsQuestionTests` reads every C# file of this folder: each `ScriptRunner.Play` must stand in a member that first makes that question of every workflow that will run and returns when it is not answered with Run, and the one `Notice.Ask` must have Cancel as its default. A new way to start a run here asks it too, in those very lines, or the test fails. What only the window script `tests/scripts/axWorkflow/02-run.txt` holds: that Enter and Escape reach Cancel in the notice, that "Not run" is said with nothing run, and that Run starts the run.
- Whether a workflow can run is `ScriptLines.CannotRun`, which reads no file; `Prepare` (a script's lines from its file) runs on the run's thread only.
