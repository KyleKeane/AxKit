# Every place axKit writes

Written by `tools/data-map.ps1` from `docs/axKit/data-map.json`; never edit it by hand. `tests/AxKit.Tests/DataMapTests`
holds the code to the file: every write in `src` carries a `Data written, <place>:` comment naming a place of the file,
every place of the file is written somewhere, and every place has each of its fields. axChatLocal's own page of where its
data flows is `docs/axChatLocal/data-flow.md`.

Every place axKit writes on the computer (docs/axKit/road-to-6.1.md stage 2 point 2): each place with what it holds, where it is in words and by the code's own name, its kind of a closed list, its class of the closed list of five that an app's window has (Dispatch.DataClass: secret, personal, user content, settings, nothing personal; the maintainer's answer of 2026-12-25 to the data audit, question 1), the class of the most sensitive thing the place can hold, the apps that write it, whether it can hold personal content, what guards the write and how long it stays. tools/data-map.ps1 writes docs/axKit/data-map.md from this file, and tests/AxKit.Tests/DataMapTests holds the code of src to it: every write (a line WriteSites finds, the notion ToolDoorTests uses, or a call of a shared writer whose place is its caller's: SafeFile's writes, SettingsFile.Change, Changes.Apply and Changes.Undo, ListConversion.Apply) carries a 'Data written, <place>:' comment, at the end of its line or in the comment lines right above it, that names a place below; the shared writers' own lines and the lines that write to a pipe are a short named list in the test, each with its reason; every place below is written somewhere; and every place has one class of the list, the list being DataClass's members. In src/AxChatLocal and src/AxChatLocal.Core a comment names its place by axChatLocal's own key of docs/axChatLocal/data-flow.json, which the place's member axChatLocal gives. Not in the map, since no line of src writes them: what install.ps1 writes (the program's folder under %LOCALAPPDATA%\Programs\AxKit, the Start menu's shortcuts, the PATH and the Open with and file type keys under HKEY_CURRENT_USER, the Run values of the background apps), what release and development scripts write on the maintainer's computer, the Windows Firewall rule axChatLocal's Add the rule now asks Windows PowerShell to add (an outside call, docs/axKit/outside-calls.md and docs/axChatLocal/data-flow.md), and what the programs axKit starts write themselves (Claude Code, git, KeePassXC's tool, a shell, llama-server, an MCP server). The clipboard is no place on the disk: its doors are in AxKit.Forms/AxClipboard.

## The classes

A place has the class of the most sensitive thing it can hold; the five are the classes an app's window has (`Dispatch.DataClass`).

- secret: a password, a key, a token, the clipboard's history or a private conversation with a local model; 5 place(s): chat-keys, chat-conversations, approval-key, pass-database, pass-backups.
- personal: the user's documents and records and whatever names them: a path, a file's name, what a program under an access layer showed, a picture of the screen, a report, a log line that names a file; 17 place(s): app-settings, recently-closed, ai-help-settings, ai-folder-snapshot, unreadable-settings-copy, consent, reports, log, tools-log, saved-as-text, text-documents, user-files, screenshots, recordings, clipboard-picture, tools-last-result, earlier-folders.
- user-content: what the user wrote for an axKit app itself: lists, templates, workflows; 4 place(s): item-lists, list-history, list-copies, workflow-runs.
- settings: switches, sizes, keys and colours: values that name nothing of the user's; 5 place(s): bundle-settings, tools-settings, app-keys, theme, reports-settings.
- nothing-personal: axKit's own files: a downloaded update, a model, a script, a marker, a program's path; 15 place(s): sounds-names, event-log, chat-models-preset, chat-model, git-exclude, ai-working-folder, claude-code-files, failed-workflow-logs, preview-script, updates, old-program-files, store-first-start, sign-in-start, run-registry-stand-in, startup-entries.

## The kinds

- settings: a file of settings in axKit's settings folder or a template of one the user edits; 10 place(s).
- consent: the list of what the user agreed to; 1 place(s).
- log: a log axKit keeps of its own work; 3 place(s).
- report: a report the user wrote with F4; 1 place(s).
- key: a key, kept encrypted or pinned; 2 place(s).
- user-content: what the user wrote or chose: his documents, lists, files and the files axKit writes into a folder of his for him; 10 place(s).
- backup: a copy kept before a change, or of a file that could not be read; 3 place(s).
- recording: a recording of a console's output the user started; 1 place(s).
- temporary: a file axKit makes for a moment or for a program it starts, under the temporary folder or its own local folder; 5 place(s).
- cache: a file axKit downloads or makes again as it needs it; 4 place(s).
- program: the program's own files and the upkeep of its folders at a start; 3 place(s).
- registry: a value of the Windows registry; 3 place(s).

## Kind: settings

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| app-settings | personal | Each app's settings: the window's place and size, its options, the folders, files and repositories it opened lately. | %APPDATA%\AxKit\<app>.json, AppPaths.SettingsFile(app) | every app | possible: the folders, files and repositories an app opened lately, the user's hotkeys; axChatLocal's system prompts, encrypted; axCalc's history and variables only while Keep history between runs is on (off at first since 2026-12-25, SPEC AX-5.12; Clear history and Clear variables clear them) | SettingsFile.Change: the settings door (ToolDoor.SettingsCheck) refuses every change in a run through axKit Tools but the window's place, and the file is written whole by SafeFile under a mutex; axKit Tools never reach the settings folder (ToolPaths); axChatLocal's system prompts are encrypted with DPAPI for the Windows account (UserSecret) | until the user deletes it; no app removes its own |
| bundle-settings | settings | The settings of the whole bundle, five members: the check for updates at a start, the log of events, whether the words of a refusal are said (sayWhyRefused), whether the logs name files, folders and programs in full (detailedLog), and the word said before a question (wordBeforeQuestion; the former member questionWord, 2026-12-15 to 2026-12-20, is kept in the file as it is and only read). | %APPDATA%\AxKit\bundle.json, AppPaths.BundleSettingsFile | every app | possible: the word said before a question is text the user typed; the setting is never logged nor sent, and the notice that edits it is withheld from axKit Tools; once said, the word is part of an announcement like every other, and a window that records its announcements can carry it into a report's fuller form (BundleSettings.QuestionWord; AxKitForm.RequestWord, Recent.Add; ReportFlow) | SettingsFile.Change and its settings door; written whole by SafeFile | until the user deletes it |
| recently-closed | personal | The bundle's list of the windows closed lately, for the Window menu. | %APPDATA%\AxKit\recently-closed.json, AppPaths.RecentlyClosedFile | every app | yes: the paths of the files and folders the closed windows held; a sensitive app's entry keeps the app alone (RecentlyClosed.PathKept) | SettingsFile.Change and its settings door; written whole by SafeFile | the newest entries alone, a bounded list; until the user deletes the file |
| ai-help-settings | personal | AI help's settings: its switch, Claude's working folder, the folders Claude may read, the model. | %APPDATA%\AxKit\ai-help.json, AppPaths.AiHelpFile | every app | possible: the paths of the folders the user lets Claude read | AiSettings.Change through SettingsFile.Change and its settings door; written whole by SafeFile | until the user deletes it |
| ai-folder-snapshot | personal | What AI help's last yes for a working folder covered: each file Claude Code obeys there, by its path in the folder and its hash. | %APPDATA%\AxKit\ai-folder-files.json, AppPaths.AiFolderFilesFile | axHelp | possible: the names of the files in the working folder | SettingsFile.Change and its settings door, written only after the user's yes; a file that does not read is moved aside first (unreadable-settings-copy) | until the next yes writes it again, or the user deletes it |
| tools-settings | settings | The two switches of axKit Tools: reading and opening, and running commands. | %APPDATA%\AxKit\mcp.json, AppPaths.McpFile | every app | no | SettingsFile.Change and its settings door, which refuses it in every run through axKit Tools; written whole by SafeFile | until the user deletes it |
| app-keys | settings | The user's own app keys: the template written once at Options, Edit app keys file, for him to change in axJSON. | %APPDATA%\AxKit\app-keys.json, AppPaths.AppKeysFile | every app | no | the settings door (ToolDoor.SettingsRefused) before the template is written, only when there is no file | until the user deletes it |
| theme | settings | The theme: a colour for every class of object the windows draw; the template written once at Theme, Edit theme file, and a colour chosen in the Theme menu. | %APPDATA%\AxKit\theme.json, AppPaths.ThemeFile | every app | no | the settings door (ToolDoor.SettingsRefused); a colour chosen is written whole by SafeFile, the template only when there is no file | until the user deletes it |
| sounds-names | nothing-personal | The list of the names a sound file may have, written into the user's sounds folder at Options, Open the sounds folder. | %APPDATA%\AxKit\sounds\sound names.txt, AppPaths.SoundsFolder with CustomSounds.NamesFile | every app | no | the settings door (ToolDoor.SettingsRefused) | written again at each Open the sounds folder; until the user deletes it |
| reports-settings | settings | The reports' own settings: this install's reporter id and the block list last read. | %APPDATA%\AxKit\reports.json, AppPaths.ReportsFile | every app | possible: the reporter id, a random number that names no one | SettingsFile.Change and its settings door; written whole by SafeFile | until the user deletes it |

## Kind: consent

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| consent | personal | Every yes the user gave that an app keeps: an access layer's first connection, an update's terms, a folder, a repository, an action of a list, the files of Claude's working folder. | %APPDATA%\AxKit\consent.json, AppPaths.ConsentFile | every app | yes: the paths of the folders and repositories agreed to, and the marks of what was agreed | Consent.Write through SettingsFile.Change and its settings door, so no run through axKit Tools gives a yes; written whole by SafeFile | a bounded list of the newest agreements; until the user withdraws one or deletes the file |

## Kind: log

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| log | personal | Each app's log: fixed words and numbers of what it did and what failed; a file, a folder and a program as their kind and their name's length, in full only while Options, Developer, Detailed log is on, and a starting line never beyond its program's name (SPEC AX-5.1a, LogNames). | %LOCALAPPDATA%\AxKit\logs\<app>.log, AppPaths.LogsFolder (Log) | every app | possible: while Options, Developer, Detailed log is on, full paths and programs' names (BundleSettings.DetailedLog); a failure sentence a window showed can hold a file's bare name, its full paths written as their kind and length (LogNames.WithoutPaths); and a line of the log of axKit Tools that could not be written there in time is written here with that line's own words (McpAudit.Append); a standard window's report takes of it today's errors, masked, or in the fuller form the last lines, redacted (ReportFlow), and Copy diagnostics the last 200 lines, redacted (AxKitForm.CopyDiagnostics); a sensitive window's report and Copy diagnostics take none (ReportPrivacy.LogLinesOf) | none: a named exception of the file door (ToolDoor.Exceptions), so that a run through axKit Tools is logged too; axKit Tools never reach the logs folder (ToolPaths) | past a megabyte the file becomes <app>.old.log, over the older one; until the user deletes them |
| event-log | nothing-personal | The time and the kind of each event a window raised, never a word of what was said; nothing while its switch is off. | %LOCALAPPDATA%\AxKit\logs\events.log, AppPaths.EventLogFile (EventLogger) | every app | no | none: a named exception of the file door (ToolDoor.Exceptions); off until the user turns it on (Options, Keep a log of events) | past a megabyte it becomes events.old.log, over the older one; until the user deletes them |
| tools-log | personal | One line for every call through axKit Tools: the time, the client, the tool, a short hash of the arguments and the result. | %LOCALAPPDATA%\AxKit\mcp-audit.log, AppPaths.McpAuditFile (McpAudit) | every app | possible: the result's words, which name a command run and can quote a path (redacted, McpAudit.Result); never the arguments, which are hashed | none: a named exception of the file door (ToolDoor.Exceptions); axKit Tools never reach the local folder (ToolPaths) | past a megabyte the file becomes mcp-audit.old.log, over the older one; until the user deletes them |

## Kind: report

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| reports | personal | The user's reports as a list axList reads: one item per report, sent or not, and the list's configuration. | %APPDATA%\AxKit\reports, AppPaths.ReportsFolder (ReportFiles) | every app | yes: the report's text as the user wrote it, and what he chose to add | SafeFile for each item, written whole; axKit Tools never reach the folder (ToolPaths, MC-7.0a), and its upkeep is skipped in a run through them (ToolDoor.Skips); the copy sent is encrypted for the maintainer's key and is no file | until the user deletes a report; a sent report is marked so and kept |

## Kind: key

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| chat-keys | secret | axChatLocal's key for each server address whose server took it. | %LOCALAPPDATA%\AxKit\axChatLocal-keys, one file per address named by a hash, AppPaths.ChatKeysFolder (ChatKeys) | axChatLocal | yes: a secret, the key the user typed | DPAPI for the Windows account (UserSecret); written whole by SafeFile; refused in a run through axKit Tools the user was not asked about (ToolDoor); axKit Tools never reach the local folder (ToolPaths) | until the server refuses the key or the user forgets it (Session, Forget the kept key) |
| approval-key | secret | The maintainer's approval key for outside reports, its public half and the line that records a change of it. | approval-key.json, approval-key.pub and approval-key-change.txt in the folder above the outside reports list (OutsideReports.KeyFileOf) | axList | yes: a secret, the private half encrypted with the approval passphrase (AES-GCM, PBKDF2) | the file door (ToolDoor.WriteFile) with every file it writes; written whole or not at all, the key last and by a move; the commands that write it are withheld from axKit Tools | until the passphrase is changed again or the maintainer deletes it |

## Kind: user-content

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| chat-conversations | secret | axChatLocal's kept conversations, one file each, only while Options, Conversations, Keep conversations is on. | Documents\axKit\axChatLocal\conversations, AppPaths.ChatConversationsFolder (KeptConversations) | axChatLocal | yes: the messages and the replies | DPAPI for the Windows account, the whole file (UserSecret); a file of its own written beside it and moved or replaced in place | removed at axChatLocal's start once older than the period the user chose, or by the user; nothing while the switch is off |
| saved-as-text | personal | A window's text saved as a file the user names in Windows' save dialog: axCalc's history, axChatLocal's conversation, a console's transcript. | the file the user chooses (CalcForm.SaveHistory, ChatForm.SaveConversation, ConsoleForm.Export) | axCalc, axChatLocal, axTerminal, axChatCloud | yes: what the window showed | the file door (ToolDoor.WriteFile); only at the user's own save and his choice of the file | the user's file |
| text-documents | personal | The document an editor saves: the file it opened, or the one the user names at Save as. | the user's file (TextDocument.Write, from TextEditorForm) | axDown, axJSON | yes: the user's document | SafeFile: the file door, and the file written whole through a file beside it and a move | the user's file |
| item-lists | user-content | The item lists: axList's items and lists with their configurations, axTemplate's templates with their configuration and their Archive. | axList's top folder (AppPaths.ListsFolder, Documents\axKit\Lists, or the folder the user chose) and its project folders; axTemplate's folder (AppPaths.TemplatesRoot, Documents\axKit\Templates); written by Changes and TemplateStore | axList, axTemplate | yes: the user's tasks, notes and templates | Changes: a named exception of the file door, since Ctrl+Z takes an item's edit back; refused in axKit's own folders and in a .git or .claude part of a path in every run through axKit Tools; a file is compared with what was read before it is changed | the user's files; an archived item moves to the Archive, never deleted by axList |
| list-history | user-content | A list's history of changes, one line for each change of an item, only while the list's Keep history is on (off at first, SPEC AX-5.12). | history.jsonl beside a list's list.json (ItemHistory.FileName) | axList | yes: the values of the items as they changed | a named exception of the file door, written with an item's edit (ToolDoor.Exceptions) | until the user clears it (Options, Clear the history of changes in this list, after a question, one step Ctrl+Z takes back, ItemHistory.ClearStep; a file that could not be read removed with no undo, ItemHistory.RemoveUnread) or deletes it; it grows until then |
| pass-database | secret | The file the user names for a new KeePass database: made beside it under a name of its own by KeePassXC's tool, and put in its place once made, a database already there copied into its backups first. | the file the user chooses in Windows' save dialog (PassForm.NewDatabase) | axPass | yes: an existing file the user chose to write over | the file door (ToolDoor.WriteFile); Windows' dialog asks before an existing file is replaced | the user's file |
| user-files | personal | What axFile does to the user's files and folders: a new file or folder, a rename, a move, a copy, a deletion and their undo, a zip made or unpacked, and the mark of a downloaded file on what it unpacks. | the user's paths (FileOperations, Archives) | axFile | yes: the user's files | the file door (ToolDoor.WriteFile or WriteCheck) with every path it changes; the shell's operation for a copy, a move and a deletion to the Recycle Bin | the user's files |
| git-exclude | nothing-personal | axChatCloud's own patterns added to a project's list of files git leaves out, so that its files are never committed. | <project>\.git\info\exclude (GitExclude.Update) | axChatCloud | no | judged in ToolDoorTests: written as a session starts, which the program door holds; written whole by SafeFile | until the user takes the lines out |
| ai-working-folder | nothing-personal | Claude's working folder for AI help and axHelp: made before a question, axKit's guides and their marker kept current there, and axHelp's two files (CLAUDE.md and the agent) written where missing. | Documents\axKit\Claude, or the folder AI help's settings name (AiSettings.EnsureWorkingFolder, AiDocumentation.Write, WorkingFolderFiles.WriteMissing) | every app | no: axKit's guides and instructions; the folder also holds the user's conversations with Claude, which Claude Code writes | judged in ToolDoorTests: written right before a question, whose program the program door holds; axHelp's two files after the file door (ToolDoor.WriteFile); a file of the user's own is never written over | until the user deletes it; axKit's guides of an earlier version are deleted when it writes the new ones |
| screenshots | personal | axHelp's pictures of a window, taken by its screenshot hotkey for Claude to read. | screenshots in Claude's working folder (ScreenPicture.Capture, from HelpForm.TakeScreenshot) | axHelp | yes: what was on the screen | the file door (ToolDoor.WriteFile); refused before anything is written when a sensitive window of axKit's is in the picture (ScreenshotWindow.Refusal) | the newest HelpSettings.ScreenshotsKept alone; older ones are deleted |

## Kind: backup

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| unreadable-settings-copy | personal | A settings file that could not be read, copied or moved beside itself as .bad, for mending; axClipboard deletes such a copy when it holds the clipboard history an earlier version kept. | <settings file>.bad beside the file, made by SettingsFile.KeepBadCopy and AiFolderCheck.MovedAside | every app | possible: whatever the settings file held; an earlier axClipboard's copy held clipboard text, which axClipboard deletes (ClipSettings.RemoveCopyBeside) | none of the doors: it is made by a read of the settings, which changes nothing of them (judged in ToolDoorTests); axKit Tools never reach the settings folder (ToolPaths) | until the user deletes it; a newer bad copy never writes over an older one: when .bad is there, the new copy is named .bad-yyyyMMddTHHmmssZ (UTC), with -2, -3 after it if that name is taken too |
| list-copies | user-content | The copy of a list kept before its conversion from the earlier format, and its removal when the conversion did not happen. | "<list>, before conversion" in the Archive beside axList's lists, or beside the reports folder (ListConversion.KeepCopy) | every app | yes: the list's items as they were | the file door (ToolDoor.WriteFile) with the folder the copy goes into | until the user deletes it |
| pass-backups | secret | A copy of the KeePass database made before the first change after an unlock. | "<database> backups" beside the database (Backups.Make) | axPass | yes: the database, encrypted by KeePass as it was | the file door (ToolDoor.WriteFile); the copy is the database's own bytes, encrypted with its master password | the newest copies alone (Backups.Keep); older ones are deleted |

## Kind: recording

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| recordings | personal | A console's raw stream and its index, recorded at Options, Developer, Record raw stream, for a fixture. | %LOCALAPPDATA%\AxKit\recordings, or the file the user chooses (ConsoleForm.RecordingsFolder, StreamRecorder) | axTerminal, axChatCloud | yes: everything the console showed, account details and paths among it | the file door (ToolDoor.WriteFile) for the recording; the folder is axKit's own (ToolDoor.SkipsOwnFile) | until the user deletes it |

## Kind: temporary

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| claude-code-files | nothing-personal | The files Claude Code reads at its start: the configuration that names axKit Tools, and the settings that turn hooks off for a question of AI help. | %TEMP%\AxKit\claude-mcp.json and claude-no-hooks.json, AppPaths.ClaudeCodeFilesFolder | every app | no: the path of the program file | judged in ToolDoorTests: written right before Claude Code starts, which the program door holds; written whole by SafeFile; axKit Tools never reach the folder (ToolPaths) | written again when missing or different; until the temporary folder is cleaned |
| workflow-runs | user-content | A workflow run's own folder: the home of its windows and the files and folders its steps make. | a folder of its own under the temporary folder (Run.StepOf, Run.WriteSilence, AutomateForm.RunJobs) | axWorkflow | possible: what a workflow's own steps write | judged in ToolDoorTests: the run's own folder, started by an act command, which asks; a step's path outside the run's folder is refused before a run from the window (ScriptLines) | deleted after the run, unless it was asked to be kept |
| failed-workflow-logs | nothing-personal | The logs of a window script that failed, kept although the run's folder is deleted, by the command line over axWorkflow's engine (tools/AxAutomate). | %TEMP%\axkit-automate-failed\<run>\<script>, FailedLogs.Folder | axWorkflow | no: the logs of a run's own windows, never the user's | judged in ToolDoorTests: a run's own logs under the temporary folder | the newest ten runs' folders alone (FailedLogs.RunsKept) |
| clipboard-picture | personal | The picture on the clipboard, saved for the viewer to read at Read the clipboard's picture. | %LOCALAPPDATA%\AxKit\axRead\clipboard-<time>.png (TextEditorForm.ReadClipboardPicture) | axDown, axJSON, axRead | yes: whatever the picture shows | axKit's own file at a place it chose (ToolDoor.WriteOwnFile): refused in a run through axKit Tools the user was not asked about | until the window that read it closes; what a window that ended badly left is deleted when a window next starts |
| tools-last-result | personal | axMCP's last answer of a server, whole, written for axJSON at Ctrl+J. | %LOCALAPPDATA%\AxKit\axMCP\last-result.json (MCPForm.OpenLastResult) | axMCP | possible: whatever the server's tool answered | axKit's own file at a place it chose (ToolDoor.WriteOwnFile) | written over by the next Ctrl+J |

## Kind: cache

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| chat-models-preset | nothing-personal | axChatLocal's preset for llama-server's router: which file of the model folder is the chat model, with its context size. | %APPDATA%\AxKit\axChatLocal-models.ini, written by ChatForm.Launch | axChatLocal | possible: the name of the model file in the user's model folder | axKit's own file at a place it chose (SafeFile.WriteOwnText): skipped in a run through axKit Tools the user was not asked about | written again at each start of the server |
| chat-model | nothing-personal | The model axChatLocal downloads at the user's Download the model, and its partial file while it comes. | the model folder of axChatLocal's page of llama.cpp, or Documents\axKit\Models (ModelDownload) | axChatLocal | no | the file door (ToolDoor.WriteFile); the file takes the model's name only when its length and SHA-256 are the ones written into axKit | until the user deletes it; a partial file that does not match is deleted |
| preview-script | nothing-personal | axRead's script that reads the text of a picture with Windows' own recognition. | %LOCALAPPDATA%\AxKit\axRead\ocr.ps1, PictureText.ScriptPath | axRead | no | axKit's own file at a place it chose (ToolDoor.SkipsOwnFile) | written again when it is missing or holds another text |
| updates | nothing-personal | A downloaded update: its zip and the folder it is unpacked into. | %LOCALAPPDATA%\AxKit\updates, AppPaths.UpdatesFolder (Updater) | every app | no | the file door (ToolDoor.WriteFile) and the network door; the zip is unpacked only after its signature by the release key is checked | an older download is deleted when the next one starts |

## Kind: program

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| old-program-files | nothing-personal | The program files an update in place renamed aside, deleted at the next start. | AxKit.old*.exe and <app>.old.*.exe beside AxKit.exe (Program.DeleteOldProgramFiles) | every app | no | judged in ToolDoorTests: the process's start, before any window or tool | until the next start |
| store-first-start | nothing-personal | The mark of the first start of the Store's copy after an install or an update. | %LOCALAPPDATA%\AxKit\store-first-start.done, StoreFirstStart.MarkerFile | every app | no: the version | judged in ToolDoorTests: the process's start in the Store's copy | written again after the next update |
| earlier-folders | personal | What an earlier version kept moved into today's folders at a start: the Axit folders into AxKit, Documents\axKit Claude into Documents\axKit; and an app's settings file kept under its earlier name copied to its new one. | %APPDATA%\Axit and %LOCALAPPDATA%\Axit into the AxKit folders, Documents\axKit Claude into AppPaths.UserFolder (AppPaths.TakeOverFolder); an earlier settings file into AppPaths.SettingsFile(app) (SettingsFile.TakeOver) | every app | yes: the user's settings and Claude's folder, moved whole | judged in ToolDoorTests: the process's start, before any window; never in a test run; a settings file through the settings door and SafeFile, the old one kept | once: the old folder goes when it is empty |

## Kind: registry

| Place | Class | What | Where | Apps | Personal | Protection | Kept |
| --- | --- | --- | --- | --- | --- | --- | --- |
| sign-in-start | nothing-personal | The Run value that starts a background app at sign-in, written and removed by its Start with Windows. | HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run, one value per app (SignInStart.Apply) | axOpen, axClipboard, axHelp, axTemplate | no: the program file's path | the settings door (ToolDoor.SettingsCheck) before the key is opened; the Store's copy uses its startup task instead | until the user turns Start with Windows off |
| run-registry-stand-in | nothing-personal | The registry stand-in a window script's run seeds for a window to read in place of the computer's own (axProcess's Startup view), deleted by the command line over axWorkflow's engine when the script's run ends. | HKEY_CURRENT_USER\Software\AxKit\Runs\<the run's mark> (RunRegistryKey.Delete) | axWorkflow | no: a stand-in of the run's own | judged in ToolDoorTests: only the key of the run's own mark is deleted, never the key above it | deleted when the script's run ends |
| startup-entries | nothing-personal | A startup program turned on or off (its StartupApproved value, or a Store app's task's State), or removed (its Run value or its file in a Startup folder), at the user's command in axProcess. | the Run keys and StartupApproved keys under HKEY_CURRENT_USER and HKEY_LOCAL_MACHINE, the user's and everyone's Startup folders, and the value State of a Store app's startup task's existing key under HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData (StartupList.Apply, StartupPlaces) | axProcess | no | the file door (ToolDoor.WriteFile) with the entry's file or key; the computer's entries refused without administrator rights (StartupChange.Refusal); a Store app's task only switched, 1 or 2, in its own key that already holds a known State, never a key made, never removed, and a policy's state left (StoreTasks.Decide) | the user's choice |

## App: every app

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| app-settings | settings | personal | %APPDATA%\AxKit\<app>.json, AppPaths.SettingsFile(app) | possible: the folders, files and repositories an app opened lately, the user's hotkeys; axChatLocal's system prompts, encrypted; axCalc's history and variables only while Keep history between runs is on (off at first since 2026-12-25, SPEC AX-5.12; Clear history and Clear variables clear them) |
| bundle-settings | settings | settings | %APPDATA%\AxKit\bundle.json, AppPaths.BundleSettingsFile | possible: the word said before a question is text the user typed; the setting is never logged nor sent, and the notice that edits it is withheld from axKit Tools; once said, the word is part of an announcement like every other, and a window that records its announcements can carry it into a report's fuller form (BundleSettings.QuestionWord; AxKitForm.RequestWord, Recent.Add; ReportFlow) |
| recently-closed | settings | personal | %APPDATA%\AxKit\recently-closed.json, AppPaths.RecentlyClosedFile | yes: the paths of the files and folders the closed windows held; a sensitive app's entry keeps the app alone (RecentlyClosed.PathKept) |
| ai-help-settings | settings | personal | %APPDATA%\AxKit\ai-help.json, AppPaths.AiHelpFile | possible: the paths of the folders the user lets Claude read |
| tools-settings | settings | settings | %APPDATA%\AxKit\mcp.json, AppPaths.McpFile | no |
| app-keys | settings | settings | %APPDATA%\AxKit\app-keys.json, AppPaths.AppKeysFile | no |
| theme | settings | settings | %APPDATA%\AxKit\theme.json, AppPaths.ThemeFile | no |
| sounds-names | settings | nothing-personal | %APPDATA%\AxKit\sounds\sound names.txt, AppPaths.SoundsFolder with CustomSounds.NamesFile | no |
| unreadable-settings-copy | backup | personal | <settings file>.bad beside the file, made by SettingsFile.KeepBadCopy and AiFolderCheck.MovedAside | possible: whatever the settings file held; an earlier axClipboard's copy held clipboard text, which axClipboard deletes (ClipSettings.RemoveCopyBeside) |
| consent | consent | personal | %APPDATA%\AxKit\consent.json, AppPaths.ConsentFile | yes: the paths of the folders and repositories agreed to, and the marks of what was agreed |
| reports | report | personal | %APPDATA%\AxKit\reports, AppPaths.ReportsFolder (ReportFiles) | yes: the report's text as the user wrote it, and what he chose to add |
| reports-settings | settings | settings | %APPDATA%\AxKit\reports.json, AppPaths.ReportsFile | possible: the reporter id, a random number that names no one |
| log | log | personal | %LOCALAPPDATA%\AxKit\logs\<app>.log, AppPaths.LogsFolder (Log) | possible: while Options, Developer, Detailed log is on, full paths and programs' names (BundleSettings.DetailedLog); a failure sentence a window showed can hold a file's bare name, its full paths written as their kind and length (LogNames.WithoutPaths); and a line of the log of axKit Tools that could not be written there in time is written here with that line's own words (McpAudit.Append); a standard window's report takes of it today's errors, masked, or in the fuller form the last lines, redacted (ReportFlow), and Copy diagnostics the last 200 lines, redacted (AxKitForm.CopyDiagnostics); a sensitive window's report and Copy diagnostics take none (ReportPrivacy.LogLinesOf) |
| event-log | log | nothing-personal | %LOCALAPPDATA%\AxKit\logs\events.log, AppPaths.EventLogFile (EventLogger) | no |
| tools-log | log | personal | %LOCALAPPDATA%\AxKit\mcp-audit.log, AppPaths.McpAuditFile (McpAudit) | possible: the result's words, which name a command run and can quote a path (redacted, McpAudit.Result); never the arguments, which are hashed |
| list-copies | backup | user-content | "<list>, before conversion" in the Archive beside axList's lists, or beside the reports folder (ListConversion.KeepCopy) | yes: the list's items as they were |
| ai-working-folder | user-content | nothing-personal | Documents\axKit\Claude, or the folder AI help's settings name (AiSettings.EnsureWorkingFolder, AiDocumentation.Write, WorkingFolderFiles.WriteMissing) | no: axKit's guides and instructions; the folder also holds the user's conversations with Claude, which Claude Code writes |
| claude-code-files | temporary | nothing-personal | %TEMP%\AxKit\claude-mcp.json and claude-no-hooks.json, AppPaths.ClaudeCodeFilesFolder | no: the path of the program file |
| updates | cache | nothing-personal | %LOCALAPPDATA%\AxKit\updates, AppPaths.UpdatesFolder (Updater) | no |
| old-program-files | program | nothing-personal | AxKit.old*.exe and <app>.old.*.exe beside AxKit.exe (Program.DeleteOldProgramFiles) | no |
| store-first-start | program | nothing-personal | %LOCALAPPDATA%\AxKit\store-first-start.done, StoreFirstStart.MarkerFile | no: the version |
| earlier-folders | program | personal | %APPDATA%\Axit and %LOCALAPPDATA%\Axit into the AxKit folders, Documents\axKit Claude into AppPaths.UserFolder (AppPaths.TakeOverFolder); an earlier settings file into AppPaths.SettingsFile(app) (SettingsFile.TakeOver) | yes: the user's settings and Claude's folder, moved whole |

## App: axCalc

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| saved-as-text | user-content | personal | the file the user chooses (CalcForm.SaveHistory, ChatForm.SaveConversation, ConsoleForm.Export) | yes: what the window showed |

## App: axChatCloud

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| saved-as-text | user-content | personal | the file the user chooses (CalcForm.SaveHistory, ChatForm.SaveConversation, ConsoleForm.Export) | yes: what the window showed |
| git-exclude | user-content | nothing-personal | <project>\.git\info\exclude (GitExclude.Update) | no |
| recordings | recording | personal | %LOCALAPPDATA%\AxKit\recordings, or the file the user chooses (ConsoleForm.RecordingsFolder, StreamRecorder) | yes: everything the console showed, account details and paths among it |

## App: axChatLocal

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| chat-keys | key | secret | %LOCALAPPDATA%\AxKit\axChatLocal-keys, one file per address named by a hash, AppPaths.ChatKeysFolder (ChatKeys) | yes: a secret, the key the user typed |
| chat-conversations | user-content | secret | Documents\axKit\axChatLocal\conversations, AppPaths.ChatConversationsFolder (KeptConversations) | yes: the messages and the replies |
| chat-models-preset | cache | nothing-personal | %APPDATA%\AxKit\axChatLocal-models.ini, written by ChatForm.Launch | possible: the name of the model file in the user's model folder |
| chat-model | cache | nothing-personal | the model folder of axChatLocal's page of llama.cpp, or Documents\axKit\Models (ModelDownload) | no |
| saved-as-text | user-content | personal | the file the user chooses (CalcForm.SaveHistory, ChatForm.SaveConversation, ConsoleForm.Export) | yes: what the window showed |

## App: axClipboard

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| sign-in-start | registry | nothing-personal | HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run, one value per app (SignInStart.Apply) | no: the program file's path |

## App: axDown

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| text-documents | user-content | personal | the user's file (TextDocument.Write, from TextEditorForm) | yes: the user's document |
| clipboard-picture | temporary | personal | %LOCALAPPDATA%\AxKit\axRead\clipboard-<time>.png (TextEditorForm.ReadClipboardPicture) | yes: whatever the picture shows |

## App: axFile

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| user-files | user-content | personal | the user's paths (FileOperations, Archives) | yes: the user's files |

## App: axHelp

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| ai-folder-snapshot | settings | personal | %APPDATA%\AxKit\ai-folder-files.json, AppPaths.AiFolderFilesFile | possible: the names of the files in the working folder |
| screenshots | user-content | personal | screenshots in Claude's working folder (ScreenPicture.Capture, from HelpForm.TakeScreenshot) | yes: what was on the screen |
| sign-in-start | registry | nothing-personal | HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run, one value per app (SignInStart.Apply) | no: the program file's path |

## App: axJSON

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| text-documents | user-content | personal | the user's file (TextDocument.Write, from TextEditorForm) | yes: the user's document |
| clipboard-picture | temporary | personal | %LOCALAPPDATA%\AxKit\axRead\clipboard-<time>.png (TextEditorForm.ReadClipboardPicture) | yes: whatever the picture shows |

## App: axList

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| item-lists | user-content | user-content | axList's top folder (AppPaths.ListsFolder, Documents\axKit\Lists, or the folder the user chose) and its project folders; axTemplate's folder (AppPaths.TemplatesRoot, Documents\axKit\Templates); written by Changes and TemplateStore | yes: the user's tasks, notes and templates |
| list-history | user-content | user-content | history.jsonl beside a list's list.json (ItemHistory.FileName) | yes: the values of the items as they changed |
| approval-key | key | secret | approval-key.json, approval-key.pub and approval-key-change.txt in the folder above the outside reports list (OutsideReports.KeyFileOf) | yes: a secret, the private half encrypted with the approval passphrase (AES-GCM, PBKDF2) |

## App: axMCP

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| tools-last-result | temporary | personal | %LOCALAPPDATA%\AxKit\axMCP\last-result.json (MCPForm.OpenLastResult) | possible: whatever the server's tool answered |

## App: axOpen

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| sign-in-start | registry | nothing-personal | HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run, one value per app (SignInStart.Apply) | no: the program file's path |

## App: axPass

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| pass-database | user-content | secret | the file the user chooses in Windows' save dialog (PassForm.NewDatabase) | yes: an existing file the user chose to write over |
| pass-backups | backup | secret | "<database> backups" beside the database (Backups.Make) | yes: the database, encrypted by KeePass as it was |

## App: axProcess

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| startup-entries | registry | nothing-personal | the Run keys and StartupApproved keys under HKEY_CURRENT_USER and HKEY_LOCAL_MACHINE, the user's and everyone's Startup folders, and the value State of a Store app's startup task's existing key under HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData (StartupList.Apply, StartupPlaces) | no |

## App: axRead

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| clipboard-picture | temporary | personal | %LOCALAPPDATA%\AxKit\axRead\clipboard-<time>.png (TextEditorForm.ReadClipboardPicture) | yes: whatever the picture shows |
| preview-script | cache | nothing-personal | %LOCALAPPDATA%\AxKit\axRead\ocr.ps1, PictureText.ScriptPath | no |

## App: axTemplate

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| item-lists | user-content | user-content | axList's top folder (AppPaths.ListsFolder, Documents\axKit\Lists, or the folder the user chose) and its project folders; axTemplate's folder (AppPaths.TemplatesRoot, Documents\axKit\Templates); written by Changes and TemplateStore | yes: the user's tasks, notes and templates |
| sign-in-start | registry | nothing-personal | HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run, one value per app (SignInStart.Apply) | no: the program file's path |

## App: axTerminal

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| saved-as-text | user-content | personal | the file the user chooses (CalcForm.SaveHistory, ChatForm.SaveConversation, ConsoleForm.Export) | yes: what the window showed |
| recordings | recording | personal | %LOCALAPPDATA%\AxKit\recordings, or the file the user chooses (ConsoleForm.RecordingsFolder, StreamRecorder) | yes: everything the console showed, account details and paths among it |

## App: axWorkflow

| Place | Kind | Class | Where | Personal |
| --- | --- | --- | --- | --- |
| workflow-runs | temporary | user-content | a folder of its own under the temporary folder (Run.StepOf, Run.WriteSilence, AutomateForm.RunJobs) | possible: what a workflow's own steps write |
| failed-workflow-logs | temporary | nothing-personal | %TEMP%\axkit-automate-failed\<run>\<script>, FailedLogs.Folder | no: the logs of a run's own windows, never the user's |
| run-registry-stand-in | registry | nothing-personal | HKEY_CURRENT_USER\Software\AxKit\Runs\<the run's mark> (RunRegistryKey.Delete) | no: a stand-in of the run's own |
