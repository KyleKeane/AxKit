# axChat, the window

The WinForms side of axChat: the bundle's conversation window (`AxKit.Forms/ConversationForm`, `src/AxKit.Forms/notes/console.md`) over a chat server's HTTP API, as axCalc stands on it without a program behind it. The pure code is `src/AxChat.Core`, with its own `CLAUDE.md`. The spec is `docs/axChat/SPEC.md` ("SPEC.md" below); the guide `docs/axChat/user-guide.md` is embedded by `AxChat.csproj` for Help, User guide; the manual test plan is `docs/axChat/nvda-test-plan.md`; the window scripts are `tests/scripts/axChat`, played against the runner's stand-in of a chat server (`tools/AxAutomate/ChatStandIn.cs`). The bundle rules are in the root `CLAUDE.md`.

## Commands

```
& '.\scripts to run-individual-apps\run-axChat.ps1'                  # build axKit and start axChat (run.ps1 -App chat)
.\test.ps1 AxChat                 # the tests in Release, as CI runs them
.\tools\run-scripts.ps1 tests\scripts\axChat     # the window scripts, hidden, after a scratch build
```

## Where things are

- `AxChatApp`: the entry point `Run` that axKit's `Program` calls (bundle AX-1.7), one call into `AxKit.Forms/AppHost.Run`; one argument at most, a kept connection's name (CH-1.3).
- `ChatForm.Connections.cs` (CH-1.3, CH-2.4, CH-2.5): `OpenAtStart` (the named connection, else the one used last, else the form), `OpenKept` (Go with the kept model, or the server axChat starts), `KeepConnection` (from `Connected`), Session, Connect to (`ConnectTo`: the kept connections and "A new connection: the form" in the control area), Session, Connections (`EditConnections`, `EditConnection`: rename or remove in a form), Session, Choose the model (`ChooseModel`, `UseModel`).
- `ChatForm.Server.cs` (CH-10): Session, Start the server (`StartServer`: the pickers when nothing is chosen, then `Launch` off the window's thread: the checks, the program's SHA-256 against the approved one with its file held (`ProgramFile.Hold`; `AskApproval` when it is not), `LaunchApproved`: the help without the key, a new key in the environment, the port, the preset, the server started from the held file, which it keeps for its life, with its watchdog; `WaitForServer` on `/health`; the watchdog's `Serving` (a false one without a violation stops the server and says so) and a request without the key refused before the key is sent; `ConnectToServer`), `WatchServer` (an end by itself said), `Violated` (the watchdog or the check at the start stopped it: `WatchViolation.Said`, a system line, logged with `StoppedBy`), Stop the server, Choose the server program (approved by its hash, `HashOf`, then a start that waited) and the model folder (the bundle's `ChooseFile` and `ChooseFolder`), Session, Models (`ShowModels`, `ShowModelActions`, `LoadModel`), Session, Safety on F7 (`SaySafety`, CH-10.6). The server ends with the window (`OnFormClosing`). A plain start whose connection used last is the server asks first (`AskToStartServer`, in `ChatForm.Connections.cs`).
- `ChatForm`: the window (SPEC.md CH-1.2). The connection form (`ShowConnectForm`, CH-2.1) opens by itself at the start and from Session, Connect to; `Go` asks for the models off the window's thread, one Go at a time (`_connecting`, "Already connecting"), the kept key read, kept and forgotten off the window's thread too, and offers several models in the control area (CH-2.2); the form names its Key field from `ChatKeys.KeptNames`, read once as it opens (CH-7.3). `Connect` asks "Start a new conversation?" before a connection to another address while the conversation holds a turn (CH-2.4a); `Connected` keeps the connection in the settings without its key and writes the caution through `ChatTranscript.AddCaution`, for every model the conversation has none for and again after a new conversation (CH-6.1). `SendMessage` sends the conversation through `ChatRun.ReplyAsync` on a task, with the stop key's cancellation, and ends a reply whose request handed no end (the second guard, CH-4.6) and forgets a kept key a reply's 401 or 403 refused (CH-2.3); `Arrive` queues each event on the request's thread and asks for one batch at a time on the window's (`TakeArrived`, every `BatchMs`, root rule 3); `Ended` keeps the reply in the conversation, or takes the message back into the empty field or writes it out (`ChatTranscript.AddTakenBack`), and says the end with where the message went. The window raises the kinds at the door (root rule 13) and reads only `ChatTranscript` and the events.
- `AxChatKeys`: the window's keys (SPEC.md CH-8.2; bundle AX-8), the one place a key is changed; axClaude's keys wherever they do the same thing; `Transcript` the conversation's letters.
- `HelpText`: the F1 text, which starts its part with `AiCaution.Replies` (rule 11), and the embedded guide; About is the bundle's.

## Rules

1. Every control gets an `AccessibleName`; nothing speaks on an arrow key; the reply never moves the caret.
2. No second window (bundle AX-7.2): the connection form, questions and errors are notices; the model list is in the control area.
3. The window never reads the API: everything from the server comes as `ChatEvent`s through `ChatRun` (root rule 12).
4. Nothing of a message, a reply, an address or a key reaches the log or the diagnostics: numbers and fixed words only (CH-7.4). Nothing of the conversation leaves the window by axKit's own means (CH-7.5): axChat is a row of `AxKit.Core/Mcp/McpTools.NeverReadApps`, so the window records no announcement for a report, serves no pipe to the AI tools and refuses AI help; keep it so.
5. Run the `accessibility-review` skill on a change here before committing, and check it with NVDA following the test plan.

## Gotchas

- The window's own focus into the field after a form that held holds the field's Enter for a moment (bundle AX-6.4): a script waits 1.1 s before its first Enter after Go.
- The automation channel reads a field of several lines by its caret's line: after a quote the caret is on the empty line under it, so a script reads the field with `expect text`.
- Every list the window puts into the control area holds its answering keys for a moment after it is shown (`hold: true`, bundle AX-6.4): a script waits 1.1 s before its Enter, Escape or Space there, and in a form before Space on a button or a check box.
- The window scripts never start the real llama-server: 05 and 09 use the runner's stand-in of it (`tools/LlamaStandIn`, header line `# Llama stand-in`, its path written into the settings by a `run echo` step; settings written without the program's hash ask for its approval at the first start), 06 and 08 the chat stand-in's router (an address under `/router`). 09 trips the watchdog with the file `stand-in-connect` in the model folder: the stand-in tries a closed port of this computer's own network address.
- `EventKind.Busy` and `Cancelled` have no sound of their own and `Failed` has the notice's: raise a kind's sound only where the table gives it one (`EventDoor` logs an error otherwise, which fails a window script).
