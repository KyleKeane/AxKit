# Where axChatCloud's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of
`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a
write in axChatCloud's own folders names a place that lists axChatCloud or every app, and an outside call there a target that
lists axChatCloud by name. Every app is the shared code every window carries. The whole bundle: `docs/axKit/data-flows.md`;
every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.

## What axChatCloud writes

### saved-as-text

- What: A window's text saved as a file the user names in Windows' save dialog: axCalc's history, axChatLocal's conversation, a console's transcript.
- Where: the file the user chooses (CalcForm.SaveHistory, ChatForm.SaveConversation, ConsoleForm.Export)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: yes: what the window showed.
- Protection: the file door (ToolDoor.WriteFile); only at the user's own save and his choice of the file.
- Kept: the user's file.
- Also written by: axCalc, axChatLocal and axTerminal.

### git-exclude

- What: axChatCloud's own patterns added to a project's list of files git leaves out, so that its files are never committed.
- Where: <project>\.git\info\exclude (GitExclude.Update)
- Kind: user-content, what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him.
- Personal: no.
- Protection: judged in ToolDoorTests: written as a session starts, which the program door holds; written whole by SafeFile.
- Kept: until the user takes the lines out.

### recordings

- What: A console's raw stream and its index, recorded at Options, Developer, Record raw stream, for a fixture.
- Where: %LOCALAPPDATA%\AxKit\recordings, or the file the user chooses (ConsoleForm.RecordingsFolder, StreamRecorder)
- Kind: recording, a recording of a console's output the user started.
- Personal: yes: everything the console showed, account details and paths among it.
- Protection: the file door (ToolDoor.WriteFile) for the recording; the folder is axKit's own (ToolDoor.SkipsOwnFile).
- Kept: until the user deletes it.
- Also written by: axTerminal.

Besides, axChatCloud writes what every app writes: app-settings, bundle-settings, recently-closed, ai-help-settings, tools-settings, app-keys, theme, sounds-names, unreadable-settings-copy, consent, reports, reports-settings, log, event-log, tools-log, list-copies, ai-working-folder, claude-code-files, updates, old-program-files, store-first-start and earlier-folders.

## What axChatCloud reaches outside itself

### Claude Code

- Kind: program.
- What: Claude Code, Anthropic's command-line program, which the user installs: `claude.exe` of its native installer (`%USERPROFILE%\.local\bin`) or npm's `claude.cmd`, found on the PATH or in those folders, or where the user pointed axChatCloud.
- How: for a session, `claude -p --input-format stream-json --output-format stream-json --verbose` over pipes (StreamHost): what it prints is read and the user's messages and the window's requests are written to it; with `--permission-prompt-tool stdio` it asks its questions (a tool call that needs the user's word, Claude's own questions) on that same output, and the user's answer goes back on its input. For `claude mcp add` and `claude mcp remove`, a process without a window whose output is read. For its sign-in (docs/axChatCloud/stream-mode.md SM-6.2), `claude auth status` before a start of the stream and after an error that names `/login` or an early end, and `claude auth login`, which opens the browser, when the user chooses Sign in: a process without a window whose exit code alone is used; nothing it prints (it names the account) is shown, logged or kept. For AI help (`docs/axKit/ai-help.md`), `claude -p --output-format json --permission-mode dontAsk --setting-sources user,project --strict-mcp-config --settings <a file of axKit's that turns the hooks off>` once per question, the prompt on its standard input, the folders the user allowed as `--add-dir`, a follow-up with `--resume`; its don't-ask mode with no tool allowed ahead, so it reads only in Claude's working folder and the allowed folders, changes no file and runs no command, and it loads no server and runs no hook of its working folder, nor the working folder's local settings, where a lasting yes would widen it.
- What it reaches: Anthropic's service with the user's account, and whatever else Claude Code does from a terminal, its own update check included, under Anthropic's terms; axKit neither sees nor changes that traffic.
- When: at the user's question to AI help (Shift+F1) in a window that offers it, every window but axChatLocal's; at Add axKit to Claude Code (axKit menu, axKit Tools); in axChatCloud as a session starts, for its check of the sign-in and at the user's Sign in; axHelp's conversation is an axChatCloud window.
- Guarded by: SR-17, SR-22, SR-42, SR-43, SR-45, SR-46, SR-54, SR-59, SR-60, SR-61 and SR-103 (docs/axKit/security.md).
- Also reached by: every app.

Besides, axChatCloud reaches what every app reaches: GitHub (network), Installers (program), Windows (program), axKit (program), axKit Tools (pipe) and Test automation (pipe).

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    app["axChatCloud"]
    app -->|writes| p1[("saved-as-text")]
    app -->|writes| p2[("git-exclude")]
    app -->|writes| p3[("recordings")]
    app -->|reaches| t1(["Claude Code, program"])
    app -->|writes| pe[("what every app writes: 22 places")]
    app -->|reaches| te(["what every app reaches: 7 targets"])
```
