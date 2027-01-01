# AxKit.Core, the shared pure code

Code every app may use and no window needs (`docs/axKit/SPEC.md` AX-6.1). One bullet per piece; where a piece is here
and not where one would look for it, the bullet says why.

## Where the notes are

The notes of each piece are in `src/AxKit.Core/notes`, one file per kind (one file would outgrow NotesTests' limit), so that a change to one kind is made with that file alone in hand. Read the file of the piece you change before changing it, and keep its bullet current in the same commit.

- `notes/bundle.md`, the bundle: Dispatch, PackageIdentity, the Store, AppPaths, Ai, AiCaution, Consent, FolderTrust, FullPermission, Theme, AppLaunchKeys (the app keys and the user's app-keys.json), the settings files, Log, Updates, BundleAbout, BundleHelp, RecentActions, QuestionOpening (the words said as a question takes the focus).
- `notes/events-and-sounds.md`, events and sounds: Events (the kinds of event and the table that gives each its sound, the log of events), Audio (every sound's samples, the sound of a window opening with each app's own figure), WindowOpening.
- `notes/paths-windows-lists.md`, paths, windows and lists: LocalPaths, FileSize, PathName, RecentPaths, RecentlyClosed, SeenWindow, SensitiveWindow, AxKitWindows, MenuText, Palette, TextMatch, TypeAhead, ListRowLook (the look of a list's current row), ListEdgeKey (the keys at a list's edge, and Left and Right), NaturalOrder, Marks, ListMove, ListArrange, ListPatch, ItemQuery (the query over a list's item files), Accents, KeyChord, KeyHold (the hold on a question's answering keys), HeldKeyRun (a key held in a text, told by Windows' repeat delay), AnswerCharge (the second Enter and the second Escape of a list that arrived by itself), CommandListing, and the catalogue's closed lists KeyKind, TextTaken and WithheldReason with CommandCatalogue.
- `notes/safety.md`, safety: SystemPrograms, ProgramInstall, AutomationEnvironment, ProcessRun, DisplayText, LaunchText (the launch sequence's line), Signatures, Redaction, LogNames (what a log line holds of a name), why no settings file is sealed, ThisProgram, UserPipe (every pipe of axKit's own), ChildJob, SafeFile (a file written whole or not at all), CrashReport (a crash report without the heap).
- `notes/axkit-tools.md`, axKit Tools: ToolScope, ToolDoor and ToolPaths (the lock-down, docs/axKit/mcp.md MC-7.0), McpAccess, McpPipeName, McpProtocol, ClaudeCodeProgram, McpClaudeCode, McpTools, CommandNames, CommandGate, McpRun, RequestWait (a request that waits behind the message being typed).
- `notes/background-apps.md`, background apps: SignInStart, StartupTaskState, Hotkey, HotkeyWindow.
- `notes/text-and-editors.md`, text and the editors: TypedLineBreak, CopySaid, TextUnits, RowCaret, NoWrapView, TextLines, MarkdownOutline, MarkdownSections, MarkdownMove, MarkdownMoveCheck, MarkdownEdit, TextTemplate, TextHoles (a sentence with named holes), TextDocument, EditorSettings, EditHistory, the item format, JsonText, FieldStep, Changes, TemplateStore, ItemFiles, Reports, AxKitHttp, MediaFiles.
- `notes/contracts.md`, the contract tables of release 6 (`src/AxKit.Core/Contracts`): the apps, their windows, every key, the events, the alerts, the refusals, the kinds of value, the connections, the permissions, the settings, the files and the pieces with their fixed words as rows, the form every further table takes, and what the tests hold. Its rows change only at the maintainer's yes.
- `notes/console-and-transcript.md`, the console and the transcript: PtyHost, VtParser, Screen, Line, LineStore, TranscriptMirror, Utterance, CaretKeep (the view's caret while it has not the focus), UnvisitedQuestion.

## Tests

Every piece is tested in `tests/AxKit.Tests`, one `<Piece>Tests.cs` file per piece (`VtScreenTests`,
`VtScreenOperationTests`, `ScreenMarkTests`, `ScreenAlternateTests` and `ScreenPageTests` for the screen; `TranscriptMirrorTests`,
`ReadingBreakTests`, `UtteranceTests` and `StreamRecorderTests`); the
mirror is tested further in `tests/AxChatCloud.Tests`, where the recordings of Claude Code's stream drive it. The same project holds the bundle's own checks of the
sources: `LayoutTests` (the project references point one way, M2), `InventoryTests` (every app in every place it must
be), `KeyTests` (no window key equals a bundle key, AX-8.4), `ListTests`, `MenuTests`, `CheckBoxTests`, `CommandMarkTests` (every `new Command` states its `Mark`, the act commands that start a program or reach past the window stay act, docs/axKit/mcp.md MC-D7, every command whose label starts with Copy or Cut is act, the marks written in an app's own folder are its rows' in the command inventory, and a menu item marked read or change that is not withheld has a row there, so none runs for a tool unjudged, MC-7.0; and the catalogue: every key with no menu item states its kind, a key that acts has a menu command of its window that runs the same or stands in `ActsWithoutCommand` with why (a shared piece's key judged app by app from the inventory, `ActsWithoutCommandIn`), every withholding names its `WithheldReason`, every command that takes a text is named in mcp.md MC-7.9 and every name there takes one (`TextNames`), and the inventory's rows carry them) and `ReleaseWorkflowTests` (the workflows' shape). Four more, each closing a kind of fault found once: `JsonTextTests` (JSON a person wrote is read through `JsonText`, which refuses a name written twice), `ReadFailureTests` (a file that reads through `TextDocument.Read` names what it throws; no task is started and dropped), `LiteralHolesTests` (no string without its dollar sign holds a key table's hole) and `DocCommentTests` (one doc comment a member, one summary a comment). `DataMapTests` holds every write in `src` (a line `WriteSites` finds, the notion `ToolDoorTests` shares, a Delete or MoveTo on any object counted in a file that names `FileInfo`, `DirectoryInfo` or `FileSystemInfo`; or a call of SafeFile, `SettingsFile.Change`, `Changes.Apply` or `Undo`, `ListConversion.Apply`, `KeptFiles.KeepNewest`) to a `// Data written, <place id>: <a few words>` comment at the line's end or right above it, naming a place of `docs/axKit/data-map.json`; a new place is added to that file and its page written with `tools/data-map.ps1`. `DataFlowsTests` holds the apps of each place and of each target of the outside calls (`docs/axKit/data-flows.json`) to the folders that write or reach it: a new write in an app's own folders means its place lists that app (or every app), a new outside call there that its target lists the app by name, and `tools/data-flows.ps1` writes the pages again. `SecurityRecordTests` holds `docs/axKit/security.json` and the `// Security rule SR-n: <the rule's first words>.` comments in `src` to each other: a place that holds a rule keeps its comment on the line above, a removed one fails with the rule's reason, and `tools/security.ps1` writes the page again.

## Gotchas

- `TextDocument`: the Windows code pages come from `CodePagesEncodingProvider`, registered in its static constructor;
  the system's ANSI page is asked with `GetACP`, since the executable runs with invariant globalization and the
  culture cannot tell; an answer of 65001 falls back to 1252, since the bytes were just found not to be UTF-8; the
  encodings are constructed with their marks so that `GetPreamble` knows them; `GetBytes` never writes a mark,
  `ToBytes` adds it when the file had one.

## Rules

Nothing here references an app (M2); a piece arrives here only when a second app needs it, unchanged where possible
(M3); plain static classes and records, no frameworks (B-10). An app's settings class stays in the app; only the file
handling is shared.
