# The apps

Written by `tools/apps-page.ps1` from `Dispatch.Apps` (`src/AxKit.Core/Dispatch.cs`); never edit it by hand.
axKit has 18 apps, in the order every list of the windows shows them. A document that needs the apps
points here. The shared pieces every app stands on are `src/AxKit.Core` (pure code) and `src/AxKit.Forms` (the
window base and the shared controls), with their notes in each folder's `CLAUDE.md`; the executable is `src/AxKit`.
A new app is made with `tools/new-app.ps1` (`docs/axKit/adding-an-app.md`).
The keys here are the defaults; a user's own `app-keys.json` may give an app another key or none (SPEC AX-8.18 rule 6).
Each app's Data line is its row of the table of each app's kind of data (`Dispatch.App.Data`): the class of what its
window holds (secret, personal, user content, settings or nothing personal), then what that is. An app is sensitive
exactly when its class is secret (`PrivateWindowsTests`).

## Apps: getting around

### axOpen

- What: a program launcher behind a hotkey.
- Data: personal: the apps, the user's own app keys and the windows closed lately, with the paths they held.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F1 in every axKit window; command `axkit open`; opens nothing; runs in the background from sign-in; has a Start menu entry in the Store's copy.
- Code: `src/AxOpen` (the window), `src/AxOpen.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxOpen.Tests`.
- Documents: `docs/axOpen/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axOpen/`, 11 scripts (their workflows are in `docs/axKit/workflows/axOpen.md`).
- Run from the sources: `run.ps1 -App open`.

### axFile

- What: a file manager for one folder.
- Data: personal: the names of files and folders, which axKit Tools are there to read.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F2 in every axKit window; command `axkit file`; opens a file or a folder; has a Start menu entry in the Store's copy.
- Code: `src/AxFile` (the window), `src/AxFile.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxFile.Tests`.
- Documents: `docs/axFile/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axFile/`, 23 scripts (their workflows are in `docs/axKit/workflows/axFile.md`).
- Run from the sources: `run.ps1 -App file`.

### axClipboard

- What: a clipboard history behind a hotkey.
- Data: secret: the clipboard's history, which can hold a password, in memory alone.
- Sensitive: This window holds the clipboard's history. Its door of axKit Tools is opened only in its window, by the user, with Session, Open this window to axKit Tools, until that window closes or hides; never by a file, by the actions for all apps or by a tool.
- key Ctrl+F3 in every axKit window; command `axkit clipboard`; opens nothing; runs in the background from sign-in; has a Start menu entry in the Store's copy.
- Code: `src/AxClipboard` (the window), `src/AxClipboard.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxClipboard.Tests`.
- Documents: `docs/axClipboard/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axClipboard/`, 8 scripts (their workflows are in `docs/axKit/workflows/axClipboard.md`).
- Run from the sources: `run.ps1 -App clipboard`.

### axTemplate

- What: your templates, put in anywhere.
- Data: user content: the templates the user wrote to paste.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F4 in every axKit window; command `axkit template`; opens nothing; one of its windows runs in the background from sign-in.
- Code: `src/AxTemplate` (the window), `src/AxTemplate.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxTemplate.Tests`.
- Documents: `docs/axTemplate/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axTemplate/`, 9 scripts (their workflows are in `docs/axKit/workflows/axTemplate.md`).
- Run from the sources: `run.ps1 -App template`.

## Apps: documents and media

### axDown

- What: a plain editor for Markdown and text files.
- Data: personal: a document the user opened in it.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F5 in every axKit window; command `axkit down`; opens a file; has a Start menu entry in the Store's copy.
- Code: `src/AxDown` (the window; its pure code is in `src/AxKit.Core`); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxKit.Tests`.
- Documents: `docs/axDown/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `tutorial.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axDown/`, 30 scripts (their workflows are in `docs/axKit/workflows/axDown.md`).
- Run from the sources: `run.ps1 -App down`.

### axJSON

- What: an editor for JSON files.
- Data: personal: a document the user opened in it.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F6 in every axKit window; command `axkit json`; opens a file.
- Code: `src/AxJSON` (the window), `src/AxJSON.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxJSON.Tests`.
- Documents: `docs/axJSON/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axJSON/`, 9 scripts (their workflows are in `docs/axKit/workflows/axJSON.md`).
- Run from the sources: `run.ps1 -App json`.

### axRead

- What: a read-only viewer for text files.
- Data: personal: a document the user opened in it.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F7 in every axKit window; command `axkit read`; opens a file.
- Code: `src/AxRead` (the window), `src/AxRead.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxRead.Tests`.
- Documents: `docs/axRead/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axRead/`, 10 scripts (their workflows are in `docs/axKit/workflows/axRead.md`).
- Run from the sources: `run.ps1 -App read`.

### axMedia

- What: a player for sound and video files.
- Data: personal: the media files of a folder and the player.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F8 in every axKit window; command `axkit media`; opens a file or a folder.
- Code: `src/AxMedia` (the window), `src/AxMedia.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxMedia.Tests`.
- Documents: `docs/axMedia/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axMedia/`, 10 scripts (their workflows are in `docs/axKit/workflows/axMedia.md`).
- Run from the sources: `run.ps1 -App media`.

## Apps: tools

### axList

- What: tasks and lists.
- Data: user content: the user's task lists, which axKit Tools read and add to on purpose (MC-8); a passphrase field is secret by its control.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F9 in every axKit window; command `axkit list`; opens a folder; has a Start menu entry in the Store's copy.
- Code: `src/AxList` (the window), `src/AxList.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxList.Tests`.
- Documents: `docs/axList/` (`data-flow.md`, `forms-framework.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axList/`, 42 scripts (their workflows are in `docs/axKit/workflows/axList.md`).
- Run from the sources: `run.ps1 -App list`.

### axCalc

- What: a calculator with a history.
- Data: nothing personal: sums.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F10 in every axKit window; command `axkit calc`; opens nothing.
- Code: `src/AxCalc` (the window), `src/AxCalc.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxCalc.Tests`.
- Documents: `docs/axCalc/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axCalc/`, 9 scripts (their workflows are in `docs/axKit/workflows/axCalc.md`).
- Run from the sources: `run.ps1 -App calc`.

### axProcess

- What: the processes, services and startup programs.
- Data: nothing personal: the running processes, the services and the startup programs, as Windows tells any program.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F11 in every axKit window; command `axkit process`; opens nothing.
- Code: `src/AxProcess` (the window), `src/AxProcess.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxProcess.Tests`.
- Documents: `docs/axProcess/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axProcess/`, 8 scripts (their workflows are in `docs/axKit/workflows/axProcess.md`).
- Run from the sources: `run.ps1 -App process`.

### axWorkflow

- What: workflows that drive the windows of axKit.
- Data: user content: the workflows and their runs.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+F12 in every axKit window; command `axkit workflow`; opens a folder.
- Code: `src/AxWorkflow` (the window), `src/AxWorkflow.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxWorkflow.Tests`.
- Documents: `docs/axWorkflow/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axWorkflow/`, 8 scripts (their workflows are in `docs/axKit/workflows/axWorkflow.md`).
- Run from the sources: `run.ps1 -App workflow`.

## Access layers: programs

### axTerminal

- What: access layer for your shell: PowerShell, Command Prompt or Git Bash as a transcript.
- Access layer for: your shell, which must be installed; the app reaches the network only through it.
- Data: personal: a shell's commands and output, which hold whatever a command prints.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+Shift+F1 in every axKit window; command `axkit terminal`; opens a folder; has a Start menu entry in the Store's copy.
- Code: `src/AxTerminal` (the window), `src/AxTerminal.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxTerminal.Tests`.
- Documents: `docs/axTerminal/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axTerminal/`, 19 scripts (their workflows are in `docs/axKit/workflows/axTerminal.md`).
- Run from the sources: `run.ps1 -App terminal`.

### axPass

- What: access layer for KeePassXC: a KeePass password database.
- Access layer for: KeePassXC, which must be installed; the app reaches the network only through it.
- Data: secret: a KeePass database's entries, while the master password the user typed holds it open.
- Sensitive: This window holds passwords. Its door of axKit Tools is opened only in its window, by the user, with Session, Open this window to axKit Tools, until that window closes or hides; never by a file, by the actions for all apps or by a tool.
- key Ctrl+Shift+F3 in every axKit window; command `axkit pass`; opens a file.
- Code: `src/AxPass` (the window), `src/AxPass.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxPass.Tests`.
- Documents: `docs/axPass/` (`data-flow.md`, `kdbx-notes.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axPass/`, 7 scripts (their workflows are in `docs/axKit/workflows/axPass.md`).
- Run from the sources: `run.ps1 -App pass`.

## Access layers: AI

### axChatCloud

- What: access layer for Claude Code: its conversation as plain text.
- Access layer for: Claude Code, which must be installed; the app reaches the network only through it.
- Data: personal: Claude Code's conversation, which Claude Code sends to Anthropic itself.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+Shift+F5 in every axKit window; command `axkit chatcloud`; opens a folder; has a Start menu entry in the Store's copy.
- Code: `src/AxChatCloud` (the window), `src/AxChatCloud.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxChatCloud.Tests`.
- Documents: `docs/axChatCloud/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `stream-mode.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axChatCloud/`, 71 scripts (their workflows are in `docs/axKit/workflows/axChatCloud.md`).
- Run from the sources: `run.ps1 -App chatcloud`.

### axChatLocal

- What: access layer for language model servers: a conversation with a language model on this computer or your local network, heard as it is written.
- Access layer for: language model servers, which must be installed; the app reaches the network only through it.
- Data: secret: a private conversation with a language model on this computer or the local network, and a server's key.
- Sensitive: This window holds a private conversation with a language model on this computer or your local network. Its door of axKit Tools is opened only in its window, by the user, with Session, Open this window to axKit Tools, until that window closes or hides; never by a file, by the actions for all apps or by a tool.
- key Ctrl+Shift+F6 in every axKit window; command `axkit chatlocal`; opens nothing.
- Code: `src/AxChatLocal` (the window), `src/AxChatLocal.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxChatLocal.Tests`.
- Documents: `docs/axChatLocal/` (`data-flow.md`, `local-system.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axChatLocal/`, 20 scripts (their workflows are in `docs/axKit/workflows/axChatLocal.md`).
- Run from the sources: `run.ps1 -App chatlocal`.

## Access layers: utilities

### axHelp

- What: access layer for Claude Code: your conversation with Claude and a screenshot into it, from anywhere, behind two hotkeys.
- Access layer for: Claude Code, which must be installed; the app reaches the network only through it.
- Data: personal: a conversation with Claude in axChatCloud's window, and a screenshot the user took into it.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+Shift+F9 in every axKit window; command `axkit help`; opens nothing; runs in the background from sign-in; has a Start menu entry in the Store's copy.
- Code: `src/AxHelp` (the window), `src/AxHelp.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxHelp.Tests`.
- Documents: `docs/axHelp/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axHelp/`, 6 scripts (their workflows are in `docs/axKit/workflows/axHelp.md`).
- Run from the sources: `run.ps1 -App help`.

### axMCP

- What: access layer for MCP servers: the tools, resources and prompts of any MCP server on this computer, started and run by hand.
- Access layer for: MCP servers, which must be installed; the app reaches the network only through it.
- Data: personal: the MCP servers the user added and what their tools answer.
- axKit Tools: a standard app, its two switches (read, control) in the axKit menu of its windows.
- key Ctrl+Shift+F10 in every axKit window; command `axkit mcpclient`; opens a folder.
- Code: `src/AxMCP` (the window), `src/AxMCP.Core` (pure code); notes in each folder's `CLAUDE.md`.
- Tests: `tests/AxMCP.Tests`.
- Documents: `docs/axMCP/` (`data-flow.md`, `nvda-test-plan.md`, `SPEC.md`, `user-guide.md`).
- Automated checks: `tests/scripts/axMCP/`, 7 scripts (their workflows are in `docs/axKit/workflows/axMCP.md`).
- Run from the sources: `run.ps1 -App mcpclient`.
