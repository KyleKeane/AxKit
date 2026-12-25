# Where every app's data flows

Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json` (what each app writes), `docs/axKit/data-flows.json`
(what each app reaches outside itself, and when) and the targets of `tools/outside-calls.ps1`; never edit it by hand.
`tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a write in an app's own folders names a place that lists
that app or every app, an outside call there a target that lists that app by name, and an app is listed only where its
folders or the shared folders write or reach it. Every app is the shared code every window carries (`src/AxKit`,
`src/AxKit.Core`, `src/AxKit.Forms`).
Every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`. A fault of privacy or
security is looked for here first: what an app writes or reaches that its purpose does not explain.

Today: 46 places written and 17 targets reached, by 18 apps.

## What every app writes and reaches

Writes:

- app-settings, settings; personal: possible: the folders, files and repositories an app opened lately, the user's hotkeys; axChatLocal's system prompts, encrypted; axCalc's history and variables only while Keep history between runs is on (off at first since 2026-12-25, SPEC AX-5.12; Clear history and Clear variables clear them).
- bundle-settings, settings; personal: possible: the word said before a question is text the user typed; the setting is never logged nor sent, and the notice that edits it is withheld from axKit Tools; once said, the word is part of an announcement like every other, and a window that records its announcements can carry it into a report's fuller form (BundleSettings.QuestionWord; AxKitForm.RequestWord, Recent.Add; ReportFlow).
- recently-closed, settings; personal: yes: the paths of the files and folders the closed windows held; a sensitive app's entry keeps the app alone (RecentlyClosed.PathKept).
- ai-help-settings, settings; personal: possible: the paths of the folders the user lets Claude read.
- tools-settings, settings; personal: no.
- app-keys, settings; personal: no.
- theme, settings; personal: no.
- sounds-names, settings; personal: no.
- unreadable-settings-copy, backup; personal: possible: whatever the settings file held; an earlier axClip's copy held clipboard text, which axClip deletes (ClipSettings.RemoveCopyBeside).
- consent, consent; personal: yes: the paths of the folders and repositories agreed to, and the marks of what was agreed.
- reports, report; personal: yes: the report's text as the user wrote it, and what he chose to add.
- reports-settings, settings; personal: possible: the reporter id, a random number that names no one.
- log, log; personal: possible: while Options, Developer, Detailed log is on, full paths and programs' names (BundleSettings.DetailedLog); a failure sentence a window showed can hold a file's bare name, its full paths written as their kind and length (LogNames.WithoutPaths); and a line of the log of axKit Tools that could not be written there in time is written here with that line's own words (McpAudit.Append); a standard window's report takes of it today's errors, masked, or in the fuller form the last lines, redacted (ReportFlow), and Copy diagnostics the last 200 lines, redacted (AxKitForm.CopyDiagnostics); a sensitive window's report and Copy diagnostics take none (ReportPrivacy.LogLinesOf).
- event-log, log; personal: no.
- tools-log, log; personal: possible: the result's words, which name a command run and can quote a path (redacted, McpAudit.Result); never the arguments, which are hashed.
- list-copies, backup; personal: yes: the list's items as they were.
- ai-working-folder, user-content; personal: no: axKit's guides and instructions; the folder also holds the user's conversations with Claude, which Claude Code writes.
- claude-code-files, temporary; personal: no: the path of the program file.
- updates, cache; personal: no.
- old-program-files, program; personal: no.
- store-first-start, program; personal: no: the version.
- earlier-folders, program; personal: yes: the user's settings, lists and Claude's folder, moved whole.

Reaches:

- GitHub, network: the update check as a window starts, while Options, Check for updates at start is on, and at Help, Check for updates; the release's zip and its signature only when the user chooses Update; a report and the block list only when the user sends a report (F4, then Send or Ctrl+Enter), the unsent ones with it and when Your reports opens, never at a window's start.
- Claude Code, program: at the user's question to AI help (Shift+F1) in a window that offers it, every window but axChatLocal's; at Add axKit to Claude Code (axKit menu, axKit Tools); in axChatCloud as a session starts, for its check of the sign-in and at the user's Sign in; axHelp's conversation is an axChatCloud window.
- Installers, program: only when the user chooses Install it now in the notice of a missing program: Claude Code for AI help in any window and for axChatCloud, KeePassXC for axPass, PowerShell 7 or Git for Git Bash for axTerminal, llama.cpp for axChatLocal (AX-2.9).
- Windows, program: at the user's command: a link opened in the browser, Show in File Explorer, Windows' Open with, the Store's page or Windows' Startup apps page in the Store's copy, the installer script of an update the user chose; in axFile, a file opened, Properties and the Windows menu; in axPreview, Open with Windows default and the text of a picture; in axProcess, a service the user starts.
- axKit, program: a new window at the user's command (the axKit menu, the Window menu, axFile's Open with axKit apps and access layers) or at an AI assistant's axkit_open; the restart after an update; the background apps at the first start of the Store's copy; in axAutomate, the windows and the server of axKit Tools of a workflow's run, on the run's own desktop.
- axKit Tools, pipe: only while the user has opened axKit Tools to the app (axKit menu, axKit Tools): the window's pipe answers the server an AI assistant started; a sensitive app's window only after the user opened that window in it.
- Test automation, pipe: only in an automated run (axAutomate's F5 or tools/AxAutomate), never in normal use: each window of the run opens its pipe, and axAutomate connects to it.

## axStart

Its own page: `docs/axStart/data-flow.md`.

Writes, listed by its name (and what every app writes):

- sign-in-start, registry; personal: no: the program file's path.

Reaches, listed by its name (and what every app reaches):

- User programs, program: only the program the user picks: in axFile one the user added to Open with, on the selected entries; in axStart the one the user chooses to start.

## axFile

Its own page: `docs/axFile/data-flow.md`.

Writes, listed by its name (and what every app writes):

- user-files, user-content; personal: yes: the user's files.

Reaches, listed by its name (and what every app reaches):

- Windows, program: at the user's command: a link opened in the browser, Show in File Explorer, Windows' Open with, the Store's page or Windows' Startup apps page in the Store's copy, the installer script of an update the user chose; in axFile, a file opened, Properties and the Windows menu; in axPreview, Open with Windows default and the text of a picture; in axProcess, a service the user starts.
- User programs, program: only the program the user picks: in axFile one the user added to Open with, on the selected entries; in axStart the one the user chooses to start.

## axClip

Its own page: `docs/axClip/data-flow.md`.

Writes, listed by its name (and what every app writes):

- sign-in-start, registry; personal: no: the program file's path.

Reaches nothing listed by its name: only what every app reaches.

## axTemplate

Its own page: `docs/axTemplate/data-flow.md`.

Writes, listed by its name (and what every app writes):

- item-lists, user-content; personal: yes: the user's tasks, notes and templates.
- sign-in-start, registry; personal: no: the program file's path.

Reaches nothing listed by its name: only what every app reaches.

## axDown

Its own page: `docs/axDown/data-flow.md`.

Writes, listed by its name (and what every app writes):

- text-documents, user-content; personal: yes: the user's document.
- clipboard-picture, temporary; personal: yes: whatever the picture shows.

Reaches nothing listed by its name: only what every app reaches.

## axJSON

Its own page: `docs/axJSON/data-flow.md`.

Writes, listed by its name (and what every app writes):

- text-documents, user-content; personal: yes: the user's document.
- clipboard-picture, temporary; personal: yes: whatever the picture shows.

Reaches nothing listed by its name: only what every app reaches.

## axPreview

Its own page: `docs/axPreview/data-flow.md`.

Writes, listed by its name (and what every app writes):

- clipboard-picture, temporary; personal: yes: whatever the picture shows.
- preview-script, cache; personal: no.

Reaches, listed by its name (and what every app reaches):

- Windows, program: at the user's command: a link opened in the browser, Show in File Explorer, Windows' Open with, the Store's page or Windows' Startup apps page in the Store's copy, the installer script of an update the user chose; in axFile, a file opened, Properties and the Windows menu; in axPreview, Open with Windows default and the text of a picture; in axProcess, a service the user starts.

## axMedia

Its own page: `docs/axMedia/data-flow.md`.

Writes nothing listed by its name: only what every app writes.

Reaches nothing listed by its name: only what every app reaches.

## axTask

Its own page: `docs/axTask/data-flow.md`.

Writes, listed by its name (and what every app writes):

- item-lists, user-content; personal: yes: the user's tasks, notes and templates.
- list-history, user-content; personal: yes: the values of the items as they changed.
- approval-key, key; personal: yes: a secret, the private half encrypted with the approval passphrase (AES-GCM, PBKDF2).

Reaches, listed by its name (and what every app reaches):

- List actions, program: only when the user runs an action of a list, asked about before its first run on this computer and after every change of the action, Cancel the default answer (TK-7a).

## axCalc

Its own page: `docs/axCalc/data-flow.md`.

Writes, listed by its name (and what every app writes):

- saved-as-text, user-content; personal: yes: what the window showed.

Reaches nothing listed by its name: only what every app reaches.

## axProcess

Its own page: `docs/axProcess/data-flow.md`.

Writes, listed by its name (and what every app writes):

- startup-entries, registry; personal: no.

Reaches, listed by its name (and what every app reaches):

- Windows, program: at the user's command: a link opened in the browser, Show in File Explorer, Windows' Open with, the Store's page or Windows' Startup apps page in the Store's copy, the installer script of an update the user chose; in axFile, a file opened, Properties and the Windows menu; in axPreview, Open with Windows default and the text of a picture; in axProcess, a service the user starts.

## axAutomate

Its own page: `docs/axAutomate/data-flow.md`.

Writes, listed by its name (and what every app writes):

- workflow-runs, temporary; personal: possible: what a workflow's own steps write.
- failed-workflow-logs, temporary; personal: no: the logs of a run's own windows, never the user's.
- run-registry-stand-in, registry; personal: no: a stand-in of the run's own.

Reaches, listed by its name (and what every app reaches):

- axKit, program: a new window at the user's command (the axKit menu, the Window menu, axFile's Open with axKit apps and access layers) or at an AI assistant's axkit_open; the restart after an update; the background apps at the first start of the Store's copy; in axAutomate, the windows and the server of axKit Tools of a workflow's run, on the run's own desktop.
- Workflow commands, program: only in a workflow's run step, when the user runs a workflow in axAutomate (F5) or with tools/AxAutomate.
- Test automation, pipe: only in an automated run (axAutomate's F5 or tools/AxAutomate), never in normal use: each window of the run opens its pipe, and axAutomate connects to it.

## axTerminal

Its own page: `docs/axTerminal/data-flow.md`.

Writes, listed by its name (and what every app writes):

- saved-as-text, user-content; personal: yes: what the window showed.
- recordings, recording; personal: yes: everything the console showed, account details and paths among it.

Reaches, listed by its name (and what every app reaches):

- Shells, program: as an axTerminal window starts its shell, the one the user chose; the shell then runs what the user types.

## axPass

Its own page: `docs/axPass/data-flow.md`.

Writes, listed by its name (and what every app writes):

- pass-database, user-content; personal: yes: an existing file the user chose to write over.
- pass-backups, backup; personal: yes: the database, encrypted by KeePass as it was.

Reaches, listed by its name (and what every app reaches):

- KeePassXC, program: one process per command on the database the user opened, the master password the user typed on its input.

## axChatCloud

Its own page: `docs/axChatCloud/data-flow.md`.

Writes, listed by its name (and what every app writes):

- saved-as-text, user-content; personal: yes: what the window showed.
- git-exclude, user-content; personal: no.
- recordings, recording; personal: yes: everything the console showed, account details and paths among it.

Reaches, listed by its name (and what every app reaches):

- Claude Code, program: at the user's question to AI help (Shift+F1) in a window that offers it, every window but axChatLocal's; at Add axKit to Claude Code (axKit menu, axKit Tools); in axChatCloud as a session starts, for its check of the sign-in and at the user's Sign in; axHelp's conversation is an axChatCloud window.

## axChatLocal

Its own page: `docs/axChatLocal/data-flow.md`, written by `tools/data-flow.ps1` from `docs/axChatLocal/data-flow.json`.

Writes, listed by its name (and what every app writes):

- chat-keys, key; personal: yes: a secret, the key the user typed.
- chat-conversations, user-content; personal: yes: the messages and the replies.
- chat-models-preset, cache; personal: possible: the name of the model file in the user's model folder.
- chat-model, cache; personal: no.
- saved-as-text, user-content; personal: yes: what the window showed.

Reaches, listed by its name (and what every app reaches):

- Chat servers, network: only when the user presses Connect on a connection's page, opens a saved connection, chooses a command of the Session menu that asks the server, or sends a message; nothing while the window is idle but the watch of a load the user asked for (CH-7.1).
- Hugging Face, network: only when the user presses Download the model on the page of llama.cpp and says yes to its question, asked every time (CH-10.4a).
- llama-server, program: only at Session, Start the server, or at the opening of the kept connection "llama.cpp server, started by axChatLocal"; its --help right before each start (CH-10).
- Windows Firewall, program: only when the user chooses Add the rule now, Windows asking for administrator rights as its settings have it; never unasked and never in a test run (CH-10.6).

## axHelp

Its own page: `docs/axHelp/data-flow.md`.

Writes, listed by its name (and what every app writes):

- ai-folder-snapshot, settings; personal: possible: the names of the files in the working folder.
- screenshots, user-content; personal: yes: what was on the screen.
- sign-in-start, registry; personal: no: the program file's path.

Reaches nothing listed by its name: only what every app reaches.

## axMCP

Its own page: `docs/axMCP/data-flow.md`.

Writes, listed by its name (and what every app writes):

- tools-last-result, temporary; personal: possible: whatever the server's tool answered.

Reaches, listed by its name (and what every app reaches):

- MCP servers, program: only when the user starts a server in axMCP, after the user's consent for that server (AX-11.4).

## Each place and its apps

| Place | Kind | Apps | Personal |
| --- | --- | --- | --- |
| app-settings | settings | every app | possible: the folders, files and repositories an app opened lately, the user's hotkeys; axChatLocal's system prompts, encrypted; axCalc's history and variables only while Keep history between runs is on (off at first since 2026-12-25, SPEC AX-5.12; Clear history and Clear variables clear them) |
| bundle-settings | settings | every app | possible: the word said before a question is text the user typed; the setting is never logged nor sent, and the notice that edits it is withheld from axKit Tools; once said, the word is part of an announcement like every other, and a window that records its announcements can carry it into a report's fuller form (BundleSettings.QuestionWord; AxKitForm.RequestWord, Recent.Add; ReportFlow) |
| recently-closed | settings | every app | yes: the paths of the files and folders the closed windows held; a sensitive app's entry keeps the app alone (RecentlyClosed.PathKept) |
| ai-help-settings | settings | every app | possible: the paths of the folders the user lets Claude read |
| ai-folder-snapshot | settings | axHelp | possible: the names of the files in the working folder |
| tools-settings | settings | every app | no |
| app-keys | settings | every app | no |
| theme | settings | every app | no |
| sounds-names | settings | every app | no |
| unreadable-settings-copy | backup | every app | possible: whatever the settings file held; an earlier axClip's copy held clipboard text, which axClip deletes (ClipSettings.RemoveCopyBeside) |
| consent | consent | every app | yes: the paths of the folders and repositories agreed to, and the marks of what was agreed |
| reports | report | every app | yes: the report's text as the user wrote it, and what he chose to add |
| reports-settings | settings | every app | possible: the reporter id, a random number that names no one |
| log | log | every app | possible: while Options, Developer, Detailed log is on, full paths and programs' names (BundleSettings.DetailedLog); a failure sentence a window showed can hold a file's bare name, its full paths written as their kind and length (LogNames.WithoutPaths); and a line of the log of axKit Tools that could not be written there in time is written here with that line's own words (McpAudit.Append); a standard window's report takes of it today's errors, masked, or in the fuller form the last lines, redacted (ReportFlow), and Copy diagnostics the last 200 lines, redacted (AxKitForm.CopyDiagnostics); a sensitive window's report and Copy diagnostics take none (ReportPrivacy.LogLinesOf) |
| event-log | log | every app | no |
| tools-log | log | every app | possible: the result's words, which name a command run and can quote a path (redacted, McpAudit.Result); never the arguments, which are hashed |
| chat-keys | key | axChatLocal | yes: a secret, the key the user typed |
| chat-conversations | user-content | axChatLocal | yes: the messages and the replies |
| chat-models-preset | cache | axChatLocal | possible: the name of the model file in the user's model folder |
| chat-model | cache | axChatLocal | no |
| saved-as-text | user-content | axCalc, axChatLocal, axTerminal, axChatCloud | yes: what the window showed |
| text-documents | user-content | axDown, axJSON | yes: the user's document |
| item-lists | user-content | axTask, axTemplate | yes: the user's tasks, notes and templates |
| list-history | user-content | axTask | yes: the values of the items as they changed |
| list-copies | backup | every app | yes: the list's items as they were |
| approval-key | key | axTask | yes: a secret, the private half encrypted with the approval passphrase (AES-GCM, PBKDF2) |
| pass-database | user-content | axPass | yes: an existing file the user chose to write over |
| pass-backups | backup | axPass | yes: the database, encrypted by KeePass as it was |
| user-files | user-content | axFile | yes: the user's files |
| git-exclude | user-content | axChatCloud | no |
| ai-working-folder | user-content | every app | no: axKit's guides and instructions; the folder also holds the user's conversations with Claude, which Claude Code writes |
| screenshots | user-content | axHelp | yes: what was on the screen |
| recordings | recording | axTerminal, axChatCloud | yes: everything the console showed, account details and paths among it |
| claude-code-files | temporary | every app | no: the path of the program file |
| workflow-runs | temporary | axAutomate | possible: what a workflow's own steps write |
| failed-workflow-logs | temporary | axAutomate | no: the logs of a run's own windows, never the user's |
| clipboard-picture | temporary | axDown, axJSON, axPreview | yes: whatever the picture shows |
| tools-last-result | temporary | axMCP | possible: whatever the server's tool answered |
| preview-script | cache | axPreview | no |
| updates | cache | every app | no |
| old-program-files | program | every app | no |
| store-first-start | program | every app | no: the version |
| earlier-folders | program | every app | yes: the user's settings, lists and Claude's folder, moved whole |
| sign-in-start | registry | axStart, axClip, axHelp, axTemplate | no: the program file's path |
| run-registry-stand-in | registry | axAutomate | no: a stand-in of the run's own |
| startup-entries | registry | axProcess | no |

## Each target and its apps

The rules that guard each flow are those of `docs/axKit/security.json`, each with its reason in `docs/axKit/security.md`.

| Target | Kind | Apps | When | Guarded by |
| --- | --- | --- | --- | --- |
| GitHub | network | every app | the update check as a window starts, while Options, Check for updates at start is on, and at Help, Check for updates; the release's zip and its signature only when the user chooses Update; a report and the block list only when the user sends a report (F4, then Send or Ctrl+Enter), the unsent ones with it and when Your reports opens, never at a window's start. | SR-18, SR-49, SR-50, SR-51, SR-97, SR-100, SR-101 |
| Chat servers | network | axChatLocal | only when the user presses Connect on a connection's page, opens a saved connection, chooses a command of the Session menu that asks the server, or sends a message; nothing while the window is idle but the watch of a load the user asked for (CH-7.1). | SR-97, SR-98, SR-99 |
| Hugging Face | network | axChatLocal | only when the user presses Download the model on the page of llama.cpp and says yes to its question, asked every time (CH-10.4a). | SR-52, SR-97 |
| Claude Code | program | every app, axChatCloud | at the user's question to AI help (Shift+F1) in a window that offers it, every window but axChatLocal's; at Add axKit to Claude Code (axKit menu, axKit Tools); in axChatCloud as a session starts, for its check of the sign-in and at the user's Sign in; axHelp's conversation is an axChatCloud window. | SR-17, SR-22, SR-42, SR-43, SR-45, SR-46, SR-54, SR-59, SR-60, SR-61, SR-103 |
| Shells | program | axTerminal | as an axTerminal window starts its shell, the one the user chose; the shell then runs what the user types. | SR-17, SR-20, SR-45, SR-73 |
| KeePassXC | program | axPass | one process per command on the database the user opened, the master password the user typed on its input. | SR-70, SR-72, SR-82 |
| llama-server | program | axChatLocal | only at Session, Start the server, or at the opening of the kept connection "llama.cpp server, started by axChatLocal"; its --help right before each start (CH-10). | SR-17, SR-45 |
| Windows Firewall | program | axChatLocal | only when the user chooses Add the rule now, Windows asking for administrator rights as its settings have it; never unasked and never in a test run (CH-10.6). | SR-79 |
| MCP servers | program | axMCP | only when the user starts a server in axMCP, after the user's consent for that server (AX-11.4). | SR-20, SR-47, SR-80, SR-113 |
| Installers | program | every app | only when the user chooses Install it now in the notice of a missing program: Claude Code for AI help in any window and for axChatCloud, KeePassXC for axPass, PowerShell 7 or Git for Git Bash for axTerminal, llama.cpp for axChatLocal (AX-2.9). | SR-17, SR-48, SR-69 |
| Windows | program | every app, axFile, axPreview, axProcess | at the user's command: a link opened in the browser, Show in File Explorer, Windows' Open with, the Store's page or Windows' Startup apps page in the Store's copy, the installer script of an update the user chose; in axFile, a file opened, Properties and the Windows menu; in axPreview, Open with Windows default and the text of a picture; in axProcess, a service the user starts. | SR-5, SR-17, SR-23, SR-71 |
| User programs | program | axFile, axStart | only the program the user picks: in axFile one the user added to Open with, on the selected entries; in axStart the one the user chooses to start. | SR-17, SR-45, SR-47 |
| List actions | program | axTask | only when the user runs an action of a list, asked about before its first run on this computer and after every change of the action, Cancel the default answer (TK-7a). | SR-46, SR-62, SR-63, SR-64, SR-66 |
| axKit | program | every app, axAutomate | a new window at the user's command (the axKit menu, the Window menu, axFile's Open with axKit apps and access layers) or at an AI assistant's axkit_open; the restart after an update; the background apps at the first start of the Store's copy; in axAutomate, the windows and the server of axKit Tools of a workflow's run, on the run's own desktop. | SR-5, SR-6, SR-29, SR-105, SR-116 |
| axKit Tools | pipe | every app | only while the user has opened axKit Tools to the app (axKit menu, axKit Tools): the window's pipe answers the server an AI assistant started; a sensitive app's window only after the user opened that window in it. | SR-1, SR-3, SR-7, SR-30, SR-31, SR-106, SR-110, SR-111 |
| Workflow commands | program | axAutomate | only in a workflow's run step, when the user runs a workflow in axAutomate (F5) or with tools/AxAutomate. | SR-67, SR-68, SR-108 |
| Test automation | pipe | every app, axAutomate | only in an automated run (axAutomate's F5 or tools/AxAutomate), never in normal use: each window of the run opens its pipe, and axAutomate connects to it. | SR-30, SR-35 |

## The same as a picture

For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not
say. A box with round ends is something reached outside axKit, a drum a place written.

```mermaid
flowchart LR
    all["every app"]
    a1["axStart"]
    a2["axFile"]
    a3["axClip"]
    a4["axTemplate"]
    a5["axDown"]
    a6["axJSON"]
    a7["axPreview"]
    a9["axTask"]
    a10["axCalc"]
    a11["axProcess"]
    a12["axAutomate"]
    a13["axTerminal"]
    a14["axPass"]
    a15["axChatCloud"]
    a16["axChatLocal"]
    a17["axHelp"]
    a18["axMCP"]
    p1[("app-settings")]
    all -->|writes| p1
    p2[("bundle-settings")]
    all -->|writes| p2
    p3[("recently-closed")]
    all -->|writes| p3
    p4[("ai-help-settings")]
    all -->|writes| p4
    p5[("ai-folder-snapshot")]
    a17 -->|writes| p5
    p6[("tools-settings")]
    all -->|writes| p6
    p7[("app-keys")]
    all -->|writes| p7
    p8[("theme")]
    all -->|writes| p8
    p9[("sounds-names")]
    all -->|writes| p9
    p10[("unreadable-settings-copy")]
    all -->|writes| p10
    p11[("consent")]
    all -->|writes| p11
    p12[("reports")]
    all -->|writes| p12
    p13[("reports-settings")]
    all -->|writes| p13
    p14[("log")]
    all -->|writes| p14
    p15[("event-log")]
    all -->|writes| p15
    p16[("tools-log")]
    all -->|writes| p16
    p17[("chat-keys")]
    a16 -->|writes| p17
    p18[("chat-conversations")]
    a16 -->|writes| p18
    p19[("chat-models-preset")]
    a16 -->|writes| p19
    p20[("chat-model")]
    a16 -->|writes| p20
    p21[("saved-as-text")]
    a10 -->|writes| p21
    a16 -->|writes| p21
    a13 -->|writes| p21
    a15 -->|writes| p21
    p22[("text-documents")]
    a5 -->|writes| p22
    a6 -->|writes| p22
    p23[("item-lists")]
    a9 -->|writes| p23
    a4 -->|writes| p23
    p24[("list-history")]
    a9 -->|writes| p24
    p25[("list-copies")]
    all -->|writes| p25
    p26[("approval-key")]
    a9 -->|writes| p26
    p27[("pass-database")]
    a14 -->|writes| p27
    p28[("pass-backups")]
    a14 -->|writes| p28
    p29[("user-files")]
    a2 -->|writes| p29
    p30[("git-exclude")]
    a15 -->|writes| p30
    p31[("ai-working-folder")]
    all -->|writes| p31
    p32[("screenshots")]
    a17 -->|writes| p32
    p33[("recordings")]
    a13 -->|writes| p33
    a15 -->|writes| p33
    p34[("claude-code-files")]
    all -->|writes| p34
    p35[("workflow-runs")]
    a12 -->|writes| p35
    p36[("failed-workflow-logs")]
    a12 -->|writes| p36
    p37[("clipboard-picture")]
    a5 -->|writes| p37
    a6 -->|writes| p37
    a7 -->|writes| p37
    p38[("tools-last-result")]
    a18 -->|writes| p38
    p39[("preview-script")]
    a7 -->|writes| p39
    p40[("updates")]
    all -->|writes| p40
    p41[("old-program-files")]
    all -->|writes| p41
    p42[("store-first-start")]
    all -->|writes| p42
    p43[("earlier-folders")]
    all -->|writes| p43
    p44[("sign-in-start")]
    a1 -->|writes| p44
    a3 -->|writes| p44
    a17 -->|writes| p44
    a4 -->|writes| p44
    p45[("run-registry-stand-in")]
    a12 -->|writes| p45
    p46[("startup-entries")]
    a11 -->|writes| p46
    t1(["GitHub, network"])
    all -->|reaches| t1
    t2(["Chat servers, network"])
    a16 -->|reaches| t2
    t3(["Hugging Face, network"])
    a16 -->|reaches| t3
    t4(["Claude Code, program"])
    all -->|reaches| t4
    a15 -->|reaches| t4
    t5(["Shells, program"])
    a13 -->|reaches| t5
    t6(["KeePassXC, program"])
    a14 -->|reaches| t6
    t7(["llama-server, program"])
    a16 -->|reaches| t7
    t8(["Windows Firewall, program"])
    a16 -->|reaches| t8
    t9(["MCP servers, program"])
    a18 -->|reaches| t9
    t10(["Installers, program"])
    all -->|reaches| t10
    t11(["Windows, program"])
    all -->|reaches| t11
    a2 -->|reaches| t11
    a7 -->|reaches| t11
    a11 -->|reaches| t11
    t12(["User programs, program"])
    a2 -->|reaches| t12
    a1 -->|reaches| t12
    t13(["List actions, program"])
    a9 -->|reaches| t13
    t14(["axKit, program"])
    all -->|reaches| t14
    a12 -->|reaches| t14
    t15(["axKit Tools, pipe"])
    all -->|reaches| t15
    t16(["Workflow commands, program"])
    a12 -->|reaches| t16
    t17(["Test automation, pipe"])
    all -->|reaches| t17
    a12 -->|reaches| t17
```
