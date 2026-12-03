# axChatLocal, the window

The WinForms side of axChatLocal: the bundle's conversation window (`AxKit.Forms/ConversationForm`, `src/AxKit.Forms/notes/console.md`) over a chat server's HTTP API. The pure code is `src/AxChatLocal.Core`, with its own `CLAUDE.md`. The spec is `docs/axChatLocal/SPEC.md` ("SPEC.md" below); the guide `docs/axChatLocal/user-guide.md` is embedded by `AxChatLocal.csproj` for Help, User guide; the manual test plan is `docs/axChatLocal/nvda-test-plan.md`; the window scripts are `tests/scripts/axChatLocal`, played against the runner's stand-ins (`tools/AxAutomate/ChatStandIn.cs`, `tools/LlamaStandIn`).

## Commands

```
& '.\scripts to run-individual-apps\run-axChatLocal.ps1'                  # build axKit and start axChatLocal (run.ps1 -App chatlocal)
.\test.ps1 AxChatLocal                 # the tests in Release, as CI runs them
.\tools\run-scripts.ps1 tests\scripts\axChatLocal     # the window scripts, hidden, after a scratch build
```

## Where things are

- `AxChatLocalApp`: the entry point `Run` that axKit's `Program` calls; one argument at most, a kept connection's name (CH-1.3).
- `ChatForm` (CH-1.2, CH-2, CH-4): the connection form and `Go`, which asks for the models off the window's thread, one Go at a time; `Connect`, which asks "Start a new conversation?" before a conversation goes to another server (CH-2.4a); `SendMessage` and `StartRequest` through `ChatRun.ReplyAsync` on a task; `Arrive` and `TakeArrived`, the reply's events in batches on the window's thread (root rule 3); `Ended`, which keeps the reply or takes the message back. `Http` is the window's one client: each connection only to a host whose addresses the rule takes for the scheme (`AddressRule.AddressesFor`, CH-7.2: plain http to this computer alone, https to the local network).
- `ChatForm.Connections.cs` (CH-1.3, CH-2.4, CH-2.5): the start on a kept connection, Session, Connect to, Session, Connections (rename, remove, the system prompt), Session, Choose the model. A plain start whose last connection is the server axChatLocal starts asks first (`AskToStartServer`): starting a program is an act.
- `ChatForm.Server.cs` (CH-10): Session, Start the server (`StartServer`, `Launch` off the window's thread: the help, the option check, a new key, the plain start), the two checks once the health answers (its port listens on this computer alone; a request without the key is refused), each stopping the server with words (`StopAtStart`); `WatchServer` (an end by itself said); Stop the server; the two pickers; Session, Models; Session, Safety on F7 (`SaySafety`: where the server listens and the firewall rule's state, each read as it is asked, off the window's thread); Block the server's traffic (`ShowFirewallRule`). The server ends with the window.
- `ChatForm.Kept.cs` (CH-5.2, CH-5.3): Options, Keep conversations and Keep conversations for; `KeepNow` after each reply, each write after the one before (`Chain`), never again once the file is removed; Session, Open a conversation (list, Enter, Delete with its question); an opened conversation goes on with the connection in use; `RemoveOldKept` at the start, never after a load of the settings that gave an error (the base's `SettingsLoadError`, `SettingsFile.ReadWhole`, bundle AX-5.3; the closing look at 95773473: the default month deleted what a year kept); the shortening's offer (`OfferShortening`, `SendShortened`).
- `AxChatLocalKeys`: the window's keys (CH-8.2; bundle AX-8), the one place a key is changed.
- `HelpText`: the F1 text, which starts with `AiCaution.Replies` (rule 11), and the embedded guide.

## Rules

1. Every control gets an `AccessibleName`; nothing speaks on an arrow key; the reply never moves the caret.
2. No second window (bundle AX-7.2): the connection form, questions and errors are notices; lists are in the control area.
3. The window never reads the API: everything from the server comes as `ChatEvent`s through `ChatRun` (root rule 12).
4. Nothing of a message, a reply, an address or a key reaches the log or the diagnostics: numbers and fixed words only (CH-7.4; `KeptConversationsTests` scans the window's log lines). Nothing of the conversation leaves the window by axKit's own means (CH-7.5) but while the user has opened this window to axKit Tools, in it, until it closes: axChatLocal is a sensitive app (`Holds` in `AxKit.Core/Dispatch.cs`, docs/axKit/mcp.md MC-4.6), never opened by a tool, no announcement of it recorded, no report holding its content, AI help refused; keep it so.
5. Run the `accessibility-review` skill on a change here before committing, and check it with NVDA following the test plan.

## Gotchas

- A form or a list that the window put up holds its answering keys for a moment (bundle AX-6.4): a script waits 1.1 s before its first Enter, Escape or Space there, and before the first Enter in the field after one.
- The automation channel reads a field of several lines by its caret's line: after a quote, a script reads the field with `expect text`. A form with a field of several lines (the system prompt) saves with Ctrl+Enter.
- The window scripts never start the real llama-server: 05 uses the runner's stand-in of it (header line `# Llama stand-in`, its path written into the settings by a `run echo` step), 06 and 08 the chat stand-in's router (an address under `/router`). Both stand-ins speak plain http on 127.0.0.1.
- A script that tries an address the rule refuses (outside the local network, or plain http to the network) types it in numbers, so that not even a name is looked up.
- A kept conversation's file is written only through `KeptConversations` and only while the option is on; never name a file by a word of the conversation, never log a write's reason (it can hold a path of the user's). Every write and removal goes through `Chain`, so that a removal never overtakes a write.
- `EventKind.Busy` and `Cancelled` have no sound of their own and `Failed` has the notice's: raise a kind's sound only where the table gives it one (`EventDoor` logs an error otherwise, which fails a window script).
