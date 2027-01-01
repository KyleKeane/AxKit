# A standalone program out of today's axChatCloud

For a Claude that is asked, at some later time, to make axChatCloud a small program of its own. Nothing of this is done
yet, and it is no part of release 6: do it only when the maintainer asks, in a repository of its own, and change nothing
in this one. Facts surveyed on 2027-01-01; the sizes are estimates, nothing was compiled after a cut.

**What the maintainer asked for** (2027-01-01): "make a standalone version of this axchatcloud with all og the old stuff
strupped out to just make this a simple standalone program without all the axkit overhead".

**What it is**: a conversation window over Claude Code for people who use the NVDA screen reader. Claude Code runs as a
child process and talks in its JSON stream; the window shows the conversation as text that NVDA reads, says replies,
and asks the user each permission question.

## Start here

1. **Ask the maintainer first**, one short question at a time: the program's name and icon (it may use none of axKit's
   names, and not "Claude" in its name); whether the window scripts and their engine come along; whether the offer to
   install Claude Code stays; whether the repository is public, and when.
2. **Take the source at commit `70c3665c`** of this repository: the axChatCloud the maintainer used while axKit was
   rebuilt. Release 6 deletes this code from `main`, so a later commit does not have it. Read it in a worktree
   (`git worktree add <folder> 70c3665c`).
3. **Export, never copy**: `git archive 70c3665c`, and take the files of this page out of it. A copied folder brings
   files git ignores, settings and keys among them. **The git history does not come along**: it holds private things.
   The new repository starts with one fresh commit.
4. Leave the patch of the set-aside copy alone. It only renames folders, pipes and settings so that two copies can run
   side by side, and strips nothing.
5. Read, at that commit: `docs/axChatCloud/SPEC.md`, `docs/axChatCloud/stream-mode.md`, the notes (`CLAUDE.md` and
   `notes/`) beside the code, then the rest of this page.

## The order of work

Each step builds and passes its tests before the next, and is one commit.

1. The export with one `Program.cs`, building and running as it is.
2. The new names of "Names that must change", all from one class of constants, **before the first run**, so that no
   run can touch axKit's settings or the maintainer's.
3. The check on the program's own folders, with its test (the trap below).
4. The cuts of "The cuts", in the order of the table; after each, compile and run the app's tests.
5. One settings file. New menus, About and help.
6. The list "Probably not needed either": try each, keep what breaks.
7. The source scans written again: no personal data, no network request, the caution's words, no test that starts the
   real Claude Code.
8. Comments and documents reworded, and personal data searched for in the source and in the finished program.
9. The maintainer hears it with NVDA. Until they say it works, it is not done.

**The trap**: the rule that Claude is never given an automatic yes for a call on the program's own folders (SR-103) is
worked out through the code of axKit Tools (`StreamAsking.AlwaysAsked`, by `ToolPaths.Resolve` and
`ToolDoor.IsAxKitPlaceAsWritten`). Cutting that code without a replacement removes the protection, and nothing else
fails. Write the small replacement first: the program's own settings, local and temporary folders, as written and as
resolved, and axKit's folders as well.

**Done when**: the program starts from one file, makes no network request of its own, runs beside axKit without sharing
a folder, a pipe or a setting, holds every rule of "Safety that must survive" by a test, and names nothing of the
bundle outside its notices.

## What is taken

axChatCloud itself is 53 files, 14,735 lines (`src/AxChatCloud`, `src/AxChatCloud.Core`), and all of it is taken but
`MainForm.Mcp.cs` and `MainForm.PutAway.cs`. Followed as it is, it reaches nearly all of the shared code, because every
window stands on `AxKitForm`, which names the updater, the reports, the AI help and every other kind of window. After
the cuts below about 112 files of `src/AxKit.Core` (16,300 lines) and 72 of `src/AxKit.Forms` (20,300 lines) are left,
or about 51,000 lines in all, and the list after the table takes some 4,000 more.

Core = `src/AxKit.Core`, Forms = `src/AxKit.Forms`; the number is the file's lines.

| Part | Files |
|---|---|
| Window base (Forms) | AxKitForm.cs 2490, .Notices 1009, .Theme 399, .KeyTest 324, .Commands 215, .Modes 211, .Places 190, .Find 179, .Fonts 155, .Matches 130, .Palette 114, .Consent 87, .Install 26; AppHost 341, Command 55, CommandPalette 430, BundleKeys 263, MenuShape 46, NativeMenu 77, ContextBarMenu 107, WindowMenu 273, RecentMenu 58, StatusLayout 54, ThemePainter 375, WindowAccessibleObject 27, User32 172, ForegroundReturn 60, ProgramInstaller 224, AxClipboard 50, PrivateClipboard 160, KeySender 140, UserKeyMoment 227 |
| Conversation window (Forms) | ConversationForm.cs 708, .Closing 47, .Requests 183, .Signals 146; ConsoleForm.cs 163, .Field 169, .Files 170, .Options 27, .Process 254, .Session 111; ConversationPlaces 19, Place 11, SessionControls 186, ConsoleKeys 20 |
| Controls (Forms) | OverlayPanel 1441, ControlArea 1056, TranscriptView 968, TranscriptKeys 31, AxKitTextBox 714, AxKitList 632, FormControls 461, FocusedText 440, EditKeys 422, RestingRow 285, AnswerKeys 256, TextJump 112, RowOutline 96, ListEdge 88, FormCheckList 82, ListKeys 80, SelectionKeys 50, ChoiceItems 44, AxKitCheckBox 19, MarkdownKeys 106 |
| Transcript and text (Core) | Transcript/TranscriptMirror 792, LineStore 228, ArrowKeyNote 148, Line 110, CaretKeep 91, UnvisitedQuestion 41, Utterance 34, ReplySpeechMode 16; MarkdownOutline 609, MarkdownBlocks 565, MarkdownSections 185, MarkdownPlain 158, MarkdownEdit 673; TextUnits 287, TextDocument 240, TextInHand 133, TextModes 107, NoWrapView 92, TextMatch 65, TextLines 62, RowCaret 60, Accents 60, TypedLineBreak 42, TextHoles 38, TextEdge 26, TextTaken 22, ConversationWords 17, ClosingWords 15 |
| Keys and lists (Core) | KeyTest 251, HeldKeyRun 209, KeyChord 159, Hotkey 149, KeyReference 86, KeyRun 64, KeyWait 26, KeyKind 20, ListConfig 342, FieldTypes 281, FlatItem 223, ItemDocument 93, ListEdgeKey 78, ListPatch 64, TypeAhead 37, ListRowLook 34, MenuText 34, CommandMark 20, ClipboardFormats 27, CopySaid 65, PasteTarget 106 |
| Events and sounds | Core: Events/EventKind 315, EventPresenter 208, EventLogger 157, RefusalWords 60, WindowType 22; Audio/WaveTone 519, CustomSounds 248, WindowSounds 154, AmbientSounds 95, OpeningSounds 52, SpokenSounds 30, MusicSwitch 28; SaidTogether 28, SeenWindow 18. Forms: Sounds 807, EventDoor 387, Announcer 51, BackgroundNotice 231 |
| Settings (Core) | SettingsFile 546, Theme 289, AppPaths 271, SafeFile 267, RecentPaths 239, RecentActions 153, Palette 87, WindowSettings 82, ConsoleSettings 63, WindowOpening 52, WindowPlace 42, FileCase 41, FileMutex 31, SignalSettings 31, WindowPlacement 11 |
| Log (Core) | LogNames 285, Redaction 135, Log 87, CommandLineText 60, LogRoll 29 |
| Safety (Core) | Consent 425, DisplayText 367, QuestionOpening 222, AnswerCharge 207, AiCaution 199, KeyHold 75, LocalPaths 68, FolderTrust 33, FullPermission 28 |
| Programs (Core) | ProcessRun 321, SystemPrograms 249, ProgramInstall 237, ChildJob 207, ClaudeCodeProgram 204, ThisProgram 158, Pty/StreamRecorder 82 |
| Small, and help | AutomationEnvironment 126, EmbeddedText 34, JsonText 52, JsonElements 13, PathName 15, BundleInfo 23, BundleHelp 186, Changes 238, AxKitWindows 114, StartTimes 114, RunMembership 73, Mcp/RequestWait 129, Mcp/MessageWaits 63. Forms: BundleWindows 251, AppMessage 293 |

### Probably not needed either

Judged by purpose, not by a compile.

| File(s) | Lines | Why it can probably go |
|---|---|---|
| Forms AppMessage, BundleWindows; Core RunMembership, AxKitWindows | 731 | hand-over between axKit's windows; a standalone needs at most "one window per folder" |
| Forms ConversationForm.Requests; Core Mcp/RequestWait, MessageWaits | 375 | requests of an AI through axKit Tools that wait for the user |
| Forms AxKitForm.KeyTest, Core KeyTest | 575 | the key test page; useful, not needed |
| Core ListConfig, ItemDocument, FlatItem, FieldTypes | 939 | the item window's schemas. `FieldTypes` is named directly by the app: see by which member |
| Core MarkdownEdit, Forms MarkdownKeys, Core TextDocument | 1,019 | editing of documents; the transcript only reads Markdown |
| Core StartTimes, Hotkey, SpokenSounds; Forms BackgroundNotice | 524 | start measurement, global hotkeys, axOpen's recorded voice, background process |
| `src/AxChatCloud` MainForm.Mcp, MainForm.PutAway | 541 | axKit Tools; axHelp's hidden conversation |

Dead for this app though in a kept file: the pseudo console in `ConsoleForm.Process.cs` (`StartProcess`, `PtyHost`, `WriteQueue`, the settle timers), since MainForm overrides `ProcessRunning` with `_stream is not null`; and the `Row`/`Feed` path of `LineStore` over `VtParser`/`Screen`. Keep `Post`, `StopProcess` and the recorder.

### What the app uses of the window bases

| File | Members used |
|---|---|
| AxKitForm.cs | AddKey After AppName ChangeSettings CopyText CreateDeveloperMenu CreateExitItem CreateGeneralMenu CreateHelpMenu CreateShowInMenu CreateTextMenu DiagnosticsLines Do FolderMissing KeepClosed KeepRecent NoticeOpen OpenInExplorer OpenUrl Overlay PathInHand PlaceMenuBar Recent RestartArguments RestoreWindow SaveCommand SavesWindowPlace SayAtStart SayStatus SetFixedTitle SetTitle Shortcuts ShowShortcuts ShowSystemDialog TakeHandOver Title Toggle UpdateRestartText WndProc |
| AxKitForm.Notices | Announce AskText BesideReaderSoundAlone CloseNotice PutAway Refuse RequestSound RequestWord SaidWhilePutAway ShowNotice ShowNoticeRaisedWhilePutAway Speak |
| AxKitForm.Commands, .Consent, .Fonts, .Install | Choose; HasConsent; ApplyTextFont; InstallProgram |
| AxKitForm.Mcp (cut) | FlashIfBehind McpDeniedLately OfferedRequest OfferedRequestShownIn ProgramAsks |
| AxKitForm.Updates (cut) | ClosingForUpdate RestartPending |
| ConsoleForm.* | SendField SendFieldName EscapeGuardText LineRefusedWhileAreaOpen AddPlaceItems Export Record Recording StartRecording CreateSoundsMenu Post ProcessRunning StopProcess Write ClosingQuestion FolderNotSetByUser FolderPickerText MarkFolderSet MarkStartFolder PickFolder RestartNow RestartProgram RestartQuestion SetFolder StartInFolder SwitchFolder ConsoleSettings OnProcessExited OpenInNewWindow RecentFoldersItem RecentFoldersInNewWindowItem RecordItem TranscriptTextItems WaitsOnItsOwnWork Working |
| ConversationForm.* | Transcript Input Model Area CloseArea BottomControl MenuBar Fail AddBookmarkItems AddFindItems CreateTranscriptContext OnNoticeOpened OnNoticeClosed OnTranscriptChanged OwnListRefused QuestionStaysWithReader SayBesideReader SetStatus SettingsNotSaved StateLabel UpdateStatus MarkRequestShown CloseConfirmed CloseWasConfirmed CreateDoneMenu CreateQuestionFocusItem LoopRuns Signal ToggleMusic UpdateMusic, and of .Requests: EndRequestWait MessageBeingTyped RequestTakenToWait RequestWaits ShowOfferedRequest ShowRequestAtKey ShowWaitingRequest WaitingMessages |

`AxKitForm.PlaceMenuBar` expects the bundle's menus: Session, Actions, Navigation, Context, (Claude Code), Options, Window, axKit, Help. It has to change when the axKit and Window menus go.

### Build files

| File | What to change |
|---|---|
| `src/AxKit.Core/AxKit.Core.csproj` | embeds every app's user guide, `docs/axKit/README.md`, NOTICE, PRIVACY, THIRD-PARTY-NOTICES, the changelog, workflow pages, key groups, key map, families, sounds, cases, outside-calls, the spoken .wav, and `Reports/reporter.token` if it is there (git-ignored, a secret). Keep only the notices and the files the kept code reads (families and sounds belong to EventKind and Sounds: check when building) |
| `src/AxChatCloud/AxChatCloud.csproj` | embeds `docs/axChatCloud/user-guide.md` |
| `src/AxKit/AxKit.csproj` | references every `src` project by wildcard, has the build guard, icon, and product, company and copyright at 17-19; replace by one exe project |
| `Directory.Build.props` | .NET 10, warnings as errors, the `Test` configuration with symbol `AXKIT_TEST_BUILD`; take and rename |

## The cuts

| # | Cut | Lines gone | What breaks (kept files that name it) | Small replacement |
|---|---|---|---|---|
| 1 | Dispatcher: Core Dispatch, `src/AxKit/Program.cs` | 694 + 358 | AppHost, AppMessage, AppSettings.DefaultPath, StartupOptions.RestartArguments, AxChatCloudApp.Name, AxKitForm (+.Consent, .Theme), AxKitWindows, BundleHelp, CustomSounds, FolderTrust.App, FullPermission.App, WindowMenu, WindowOpening, WindowSounds | one class of constants (program name, display name, version, repository address) and one Program.cs, see 2.1 |
| 2 | axKit Tools (MCP): Core Mcp/*, Forms McpChannel 795, AxKitForm.Mcp 1646, AxKitToolsSetup 403, McpBroker; Core ToolDoor 364, ToolPaths 537, ToolScope 91 | largest cut | MainForm.Mcp whole; `AxKitToolsArguments` in MainForm.Process 100-180; the `toolsFile` branches in MainForm.Stream 568-580 and 615-620; the last argument of `ClaudeCodeStream.StartArguments`; `NeverForAxKitTools` in MainForm.Ui; `ToolDoor` calls in MainForm.Area, .Input, .Stream, StreamAsking, StreamHost, SafeFile, SettingsFile, ProcessRun, ConsoleForm.*, AxKitForm, AxClipboard, WindowMenu, KeySender, StreamRecorder, Theme, Changes, AppMessage | delete the calls, which do nothing outside a tool run. **Exception:** `StreamAsking.AlwaysAsked` uses `ToolPaths.Resolve` and `ToolDoor.IsAxKitPlaceAsWritten`. Write a small "own folders" check first: own settings, local and temp folders, as written and resolved, and axKit's folders too |
| 3 | Updater: Core Updates/* 550, Forms UpdateFlow 435, AxKitForm.Updates 69 | 1,054 | ClosingQuestion texts in MainForm.cs, ConversationForm.Closing (`RestartPending`), `UpdateRestartText`, `RestartArguments`, items in Options and Help | nothing |
| 4 | Reports: Core Reports/* 1,318, Forms ReportFlow 356, ReportControls 61, AxKitForm.Report 82 | 1,817 | AxKitForm.CopyDiagnostics (AxKitForm.cs:2448) through ReportPrivacy; the F4 item | keep `ReportPrivacy`'s diagnostics function (about ReportPrivacy.cs:79-83) beside `Redaction` |
| 5 | AI help: Core Ai/* about 1,439, Forms AiHelpFlow 433, AxKitForm.Ai 65 | 1,937 | AxKitForm.cs and the axKit menu, Shift+F1 | nothing |
| 6 | Shared settings: Core BundleSettings 278 | 278 | LogNames.SettingsPath and .Detailed, EventLogger, RefusalWords, KeepsRecentLists in MainForm.Process, the question word, Theme | the few members move into the app's one settings file. `LogNames.Detailed` must stay off when the file is missing or unreadable |
| 7 | Other window types: ItemForm, HotkeyForm, TextEditorForm and theirs | see B | only by name in AxKitForm.Theme, AppHost, EventDoor, BackgroundNotice, AxKitForm.cs | delete those lines |
| 8 | Store package: PackageIdentity, StoreListing | | MainForm.Process.ProgramPath, AxKitForm (2 places) | `Environment.ProcessPath` |
| 9 | Sign-in start, background process, global hotkeys | | AppHost, and words in Sounds and EventDoor | nothing; axChatCloud has no global hotkey |
| 10 | Templates, app-keys file, RecentlyClosed | | AxKitForm.Palette, .Commands; `KeepClosed` | nothing |
| 11 | Window and axKit menus | 273 | PlaceMenuBar, CreateShowInMenu ("Show current folder in" other apps) | Explorer only |
| 12 | AutomationChannel 879 (with AutomationEnvironment) | 879 | AppHost; every window script needs it | drop with the scripts, or keep in a test build only. Keep the guard `AXKIT_NO_REAL_CLAUDE` (SR-69) in either case, renamed |
| 13 | AppPaths 271 | | all settings and log paths | `%APPDATA%\<Name>` and `%LOCALAPPDATA%\<Name>`. Drop `TakeOverOldFolders` |
| 14 | 18 icons | | `ApplicationIcon` | one new icon |
| 15 | Help, About, licence: BundleAbout, BundleHelp | | Help menu | one About text that meets section 7 |

Words: "axKit" stands in strings in `src/AxChatCloud` on 6 lines (MainForm.Process 141, 147, 154; MainForm.Stream 578, 619, 751), in `src/AxChatCloud.Core` on 7 (ClaudeCodeStream 683; LastingReach 76, 92; StreamAsking 55, 64, 76, 381), in Forms on 93 and in Core on 170 (many in cut files). "axChatCloud" has to be searched in addition.

### What Program.cs still does, in this order

1. `SystemPrograms.KeepCurrentFolderOffSearches()`, before any program can be started.
2. `ApplicationConfiguration.Initialize()`, the colour mode, the taskbar id.
3. `Log.UseApp`, then the three handlers of unhandled exceptions.
4. `--help` and `--version`; `StartupOptions.Parse` and its message for a bad command line.
5. `AppSettings.Load`, `MainForm`, `Application.Run`.

Dropped: verb table, Open-with restart, old folders, access switch, background start, old program files, one-copy logic.

## Everything outside the program

### Programs started

| Program | Where | Stays |
|---|---|---|
| Claude Code, the conversation (`-p --input-format stream-json --output-format stream-json --verbose --replay-user-messages --permission-prompt-tool stdio`) | StreamHost.cs:117, in a job object that ends with the window | yes |
| Claude Code, `auth status` and `auth login` | ClaudeLauncher.cs:107 through ProcessRun.cs:109 | yes |
| cmd.exe, only for npm's `claude.cmd` | SystemPrograms, ClaudeLauncher | yes |
| Windows PowerShell with Anthropic's install line | ProgramInstaller.cs:187; ProgramInstall.cs:43 | yes, or cut with the install offer |
| default browser | AxKitForm.cs:2392 | yes |
| Explorer | AxKitForm.cs:2420 | yes |
| `claude mcp add`, AI help's Claude, pseudo console shells, other axKit apps, the MCP broker, winget, installer and restart, Open with | AxKitToolsSetup 356, AiRequest 115, PtyHost 107, WindowMenu 225, McpBroker 436, ProgramInstall 148, Updater 247 and 302, UpdateFlow 181, Program.cs 185 and 282 | no |

Claude Code is found in this order: `--claude` or the setting `claudePath`; `claude.exe` or `claude.cmd` in the full folders of PATH; `%USERPROFILE%\.local\bin\claude.exe`; `%APPDATA%\npm\claude.cmd`. The child gets the environment without the `CLAUDE*` variables, save `CLAUDE_CONFIG_DIR`.

### Files

| Read or written | What | Stays |
|---|---|---|
| read | Claude Code's session files, `<its config>\projects\<folder>\*.jsonl`, shared, never written | yes |
| read | `.claude.json` in the profile, to see whether it names the axKit server | no |
| read | `.git`, `commondir` | yes |
| written | `%APPDATA%\AxKit\axChatCloud.json` and `consent.json`, with `.bad` copies of an unreadable file | yes, renamed |
| written | `%APPDATA%\AxKit\`: bundle, theme, app-keys, recently-closed, mcp, ai-help and reports files, the sounds folder | theme and sounds only if wanted |
| written | `%LOCALAPPDATA%\AxKit\logs\axChatCloud.log` and its `.old.log`, `events.log`; `recordings` | yes, renamed |
| written | `%TEMP%\AxKit\claude-mcp.json`, `claude-no-hooks.json` | no |
| written | at the user's command: export `axchatcloud-<folder>-<date>.txt`, recording `axchatcloud-<date>.jsonl` and `.chunks.txt` | yes, renamed |
| written | a marked block in `<project>\.git\info\exclude` (GitExclude.cs) | yes, renamed |

Nothing is written into Claude Code's own settings (decision D37).

### Pipes, registry, environment, network

- **Pipes**: the child's standard pipes. The MCP pipe `AxKit-mcp-<user SID>-...` goes. The test pipe `axkit-auto-<pid>` exists in test runs only.
- **Window message**: the hand-over by WM_COPYDATA (AppMessage.cs) checks the sender's program path. It goes, or stays for a second start.
- **Registry**: the app needs none. SignInStart writes the user's Run key and ProgramInstall reads it around an install (section "SignInEntries"); both can go.
- **Environment read**: PATH, CLAUDE_CONFIG_DIR, AXKIT_AUTOMATION, AXKIT_HOME, AXKIT_NO_REAL_CLAUDE, AXKIT_STANDIN, AXKIT_TOOL_START, AXKIT_OPENING_MARK_PLAYED. Set: `NoDefaultCurrentDirectoryInExePath=1`.
- **Network**: none of the app's own once updater and reports are cut. Claude Code talks to Anthropic. The browser opens code.claude.com and anthropic.com pages. The rule can become a test: no HttpClient and no socket anywhere in the source.

### Names that must change

| Name today | Where |
|---|---|
| `AxKit.exe`, install folder `Programs\AxKit`, command `axChatCloud` | AxKit.csproj, install.ps1, Dispatch |
| `%APPDATA%\AxKit`, `%LOCALAPPDATA%\AxKit`, `%TEMP%\AxKit`; also not `AxKit-kept` | AppPaths.cs |
| `axChatCloud.json`, `axChatCloud.log`, file stems `axchatcloud-` | AppSettings, Log, MainForm.Export, recorder |
| mutexes `Local\AxKit.<app>` and `AxKit.Settings.<hash>` | AppHost; SettingsFile.cs:399 |
| taskbar id `AxKit.AxChatCloud` | AppHost |
| pipes `AxKit-mcp-`, `axkit-auto-`; variables `AXKIT_*`; symbol `AXKIT_TEST_BUILD` | McpChannel, AutomationChannel, AutomationEnvironment, Directory.Build.props |
| **git exclude block**, its two marker lines and the patterns `axchatcloud-*` | GitExclude.cs. With the same markers, one program switching its block off removes the other's |
| window title "axChatCloud" | AxChatCloudApp, used by BundleWindows to find windows |
| MCP server name `axkit`, Store product id | cut |
| app name under which agreements are kept | FolderTrust.App. Agreements given to axKit should be asked afresh, not copied |
| assemblies and namespaces `AxKit.*`, `AxChatCloud.*` | no clash on disk; rename for the licence's sake |

Shared on purpose and not a clash: Claude Code's own sessions and sign-in. Two programs on one session at once was not examined beyond SessionHandover's presence.

Command line today: folder, `--project`, `--claude`, `--record`, `-- <Claude Code arguments>` (default `--continue`) stay. `--message`, `--title`, `--model`, `--hide-on-close`, `--hidden` serve axHelp. `--ai-tools`, `--source`, `--cols`, `--rows`, `--no-ax` are leftovers.

## Safety that must survive

The rules are in `docs/axKit/security.json` at the commit, each with its tests and places.

| Rule | What must stay true | Tests that hold it |
|---|---|---|
| SR-38, AX-6.4 | a question that appears by itself does not take a key already on its way: the answering keys are held | KeyHoldTests, NoticeHoldTests, ControlAreaHoldTests, OverlayPanelHoldTests, HeldEnterTests |
| SR-40, AX-11.12 | the caution on what an AI wrote or asks for comes from `AiCaution` alone, is heard with every question and stands first in its explanation (StreamAsking 360, 363, 605, 726, 729, 738; MainForm.Stream 1419-1420) | AiCautionWordsTests |
| SR-41 | a permission question starts on No | StreamAskingTests |
| SR-42 | Claude Code's question is passed on as asked; a lasting yes goes back unchanged; a session yes lives in memory only and is asked with an extra question | StreamAskingTests, SessionYesTests, ClaudeCodeStreamTests |
| SR-43, FR-14.4 | the window starts Claude Code with no permission mode of its own and never offers bypassing permissions | ClaudeCodeStreamTests.A_windows_start_asks_no_less_than_the_users_own_Claude_Code |
| SR-45, 46, 47 | programs by full path; an argument cmd.exe would act on is refused | SystemProgramsTests, ClaudeCodeProgramTests |
| SR-48 | the installer only from its maker's source | ProgramInstallTests, InstallGuardTests |
| SR-53, 118 | agreements read fresh from disk at every decision; missing or damaged means none | ConsentTests, ConsentOffThreadTests |
| SR-54, SM-7.1 | a folder not trusted before is asked about; Enter and Escape mean no | FolderTrustTests, RefusingDefaultTests |
| SR-69 | no test starts the real Claude | ClaudeCodeGuardTests, InstallGuardTests |
| SR-94 | copied diagnostics are redacted | PrivacyTests (Redact), ReportPrivacyTests (Copy diagnostics) |
| SR-95 | a message on the command line is logged by length | CommandLineTextTests |
| SR-103, FR-14.7 | an automatic yes only where the user gave it, each one written and said; never for questions, plans, unreadable calls or **the program's own folders** | SessionYesTests, FullPermissionTests, StreamAskingTests.A_call_that_names_a_place_in_axKits_own_folders_is_always_asked, window scripts 53 and 54 |
| SR-114 | hidden and misleading characters are shown | DisplayTextTests, StreamAskingTests.Hidden_characters... |
| SR-115 | the exclude block stays on this computer | GitExcludeStaysOnThisComputerTests |
| SR-116, 119 | the foreground is judged by process id; sizes are bounded (1 MB, 1,024 levels; an unreadable question is answered No) | StreamAskingTests, ClaudeCodeStreamTests; holders in security.json |
| SR-121 | lines of a call's input cannot pass for headings of the explanation | StreamAskingTests.The_lines_of_a_calls_input_start_no_heading... |
| AX-11.4 to 11.6 | the agreement before the first connection, and the reminder at sign-in | ConsentTests, ConsentWaitTests |
| AX-6.4 | in a question that arrived by itself the first plain Enter or Escape only charges and the next one answers or leaves (AnswerCharge, ControlArea) | AnswerChargeTests |

AX-11.19 and AX-11.20 (the grave alert that starts on Allow) are decided for release 6 and **not built** (security.json, `turnBack` of the rules 76, 136 and 389 by line): they are not part of today's program.

Falling away with axKit Tools: SR-13, 17, 20, 22, 109 and the other rules about the tools' door and scopes.

Never shown in full, logged or kept:

- The output of `claude auth`: only its exit code is used.
- Claude Code's error text goes to the window (its last lines), never to the log.
- Message text, question ids, and the rule, folder or reason of a suggestion are not logged.
- The session's id and the start's arguments are not logged (MainForm.Stream, `LogNames.StartLine`).
- Every line goes through `LogNames.WithoutPaths`. Names become kind and length unless the user turns the detailed log on. An exception in a handler is logged by its type.
- Session yeses are in memory only. No copy of a conversation is made but the export or recording the user starts.

Two holders live in large source scans (PrivacyTests, LocalFirstTests). They must be written again for the new tree, not forgotten.

## Tests, fixtures and scripts

| Set | Size | Verdict |
|---|---|---|
| `tests/AxChatCloud.Tests` | 39 .cs files; 9,746 lines with project and lock file | take whole; references only AxChatCloud.Core (xunit 2.9.3, runner 4.0.1, Test.Sdk 18.11.0: build time only) |
| `tests/Shared` | 10 files, 787 lines | take; ScriptLimit, ScriptStarts and TestToolPaths mostly not needed |
| `tests/AxKit.Tests`, only kept types | 54 files, 5,219 lines | take as they are |
| same, scans of the repository's sources | 18 files, 3,478 lines | adapt; drop ApiLockTests and KeyFamiliesTests |
| same, naming cut types too | 179 files, 56,782 lines | take about 35 after splitting, named below |
| same, nothing of it | 78 files | leave |
| `tests/fixtures/streams` | 65 files, 2,576 lines | take; recorded with Claude Code 2.1.326 to 2.1.334 by ClaudeProbe's whitelist |
| `tests/fixtures/records`, `claude-files` | 8 and 18 files | take; `chat`, `shell-*.vt` and pictures stay |
| `tools/ClaudeProbe` | 7 files, 3,412 lines | take: makes fixtures, checks a new Claude Code |
| `tests/scripts/axChatCloud` | 64 files, 5,819 lines | see below |
| `tests/nvda-scripts/axChatCloud-*.txt` | 15 files | take if a runner is taken (`nvda-pass.ps1`, `tools/nvda-capture`) |
| `docs/axChatCloud/nvda-test-plan.md`, `manual_tests/axChatCloud/_main.md` | 463 lines; 1 file | take as the plan by hand |

The 54 taken as they are: Accents, AnswerCharge, ArrowKeyNote, AutomationEnvironment, CaretKeep, ChatCloudQuickKey, ClaudeCodeProgram, CommandLineText, CopySaid, CustomSounds, DisplayText, FormLists, HiddenField, KeyChord, KeyHold, KeyRun, KeyWait, ListEdgeKey, ListPatch, Log, MarkdownOutline, MarkdownPlain, MenuText, MessageWaits, MusicSwitch, NoWrapView, OpeningSounds, PasteWords, PathName, ProgramInstall, RecentActions, RequestWait, RowCaret, RowOutline, RunMembership, SpokenSounds, StartTimes, StatusWords, StepHistory, StreamRecorder, TextEdge, TextHoles, TextInHand, TextLines, TextMatch, TextUnits, TranscriptMirror, TypeAhead, TypedLineBreak, UnvisitedQuestion, Utterance, WaveTone, WindowPlace (each `...Tests.cs`) and WriteSites.cs.

Worth splitting (lines): ControlAreaKeyMessage 1213, HeldEnter 1158, NoticeHold 727, SettingsFile 667, ControlAreaHold 646, KeyTests 644, AmbientSounds 408, ProcessRun 397, OverlayPanelHold 381, EventDoor 379, EventKind 361, Consent 313, QuestionOpening 298, ChildJob 285, SafeFile 246, LogNames 220, ReadingBreak 200, RecentPaths 196, SystemPrograms 187, LocalFirst 170, ClaudeCodeStart 133, EventLogger 128, TextModes 123, EmbeddedText 103, FolderTrust 88, FullPermission 66; and ConsentOffThread, MarkdownBlocks, MarkdownSections, WindowTitle, TranscriptView, OwnListGuard, ClaudeCodeGuard, the diagnostics part of ReportPrivacy.

Adapt: AiCautionWords, CommandMark, EscapeHeld, ForegroundTaken, InstallGuard, LiteralHoles, LocalPaths, Menu, PoolWait, Privacy, PrivateClipboard, RefusingDefault, RegexLeftover, TextBox, Theme, Upstream.

Window scripts: each starts `start chatcloud <folder>`, names `home\AxKit\axChatCloud.json` and `consent.json`, and uses the stand-in `tools/AxAutomate/StreamStandIn.cs` (901 lines).

- Bundle only: 109 (a request through axKit Tools), 90 (a hidden window for axHelp; it starts help).
- To adapt, by pattern: 38, 40, 51, 57, 59, 107, 108. Of these 38, 107 and 108 call the axKit Tools with an `mcp` line.
- Need the real Claude: 48, 49, 52, 89.
- **The cost**: the script engine is not in `tools/AxAutomate` (31 files) but in `src/AxWorkflow.Core` (44 files). Taking the scripts means taking that, a small runner and AutomationChannel. Leaving them out loses the automated check of focus, keys and speech order.

Documents: `docs/axChatCloud/SPEC.md` 800 lines (17-109, "In 7", is the design of release 6 and not today's program), `stream-mode.md` 1,224, `stream-shape.json` 47, `user-guide.md` 208. `data-flow.md` is generated: leave it. Of the notes, the most useful are `src/AxKit.Forms/notes/gotchas.md`, `console.md`, `controls.md`, `notices.md`, `lists.md`, `sounds.md`, `window-base.md`; `src/AxKit.Core/notes/console-and-transcript.md`, `safety.md`, `events-and-sounds.md`; `src/AxChatCloud.Core/notes/*`, `src/AxChatCloud/notes/message-path.md`, and both `CLAUDE.md`. Paragraphs of `docs/axKit/SPEC.md` they cite (AX-5 to AX-8, AX-11) must be copied in, or the references point nowhere.

## Personal data

Searched on 2027-01-01 by pattern in every tracked file: no e-mail address, account path, token, private key or computer
name was found. What is still to be done:

- **No history.** It holds things the files no longer do.
- **Names of private and sibling repositories** stand in a few comments and in the privacy page: all in code that is cut
  or text that is rewritten. Search for them.
- **Ids of Anthropic's service** in `tests/fixtures/records`: `long-reply-entries.jsonl` was recorded, lines 28 and 44;
  replace its ids with made-up ones. The same for the GUIDs in the tests, which look made up and were not each
  confirmed.
- **Words of or about the maintainer**, in about 150 files: decisions with dates, what they heard, measurements on their
  computer. Reword each to its plain reason. The licence identity stays where the notices need it.
- **The finished program**: a build can write the account's path into symbols and binaries. Build with
  `DebugType=none` and a path map, then search the program itself for the path.
- Search again at the end, and show the maintainer the result before anything is published. Publishing is their act.


## Licence, notices, names

| What | Source | For the standalone |
|---|---|---|
| AGPL-3.0-only, whole text | `LICENSE` | carry unchanged |
| additional terms under its section 7 | `NOTICE.md` | carry, rewritten for the new name |
| a, b, g: warranty, liability, indemnification | `NOTICE.md` | keep |
| c: attribution "Based on axKit by Dr. Kyle Keane (www.kylekeane.com)" with the link to axKit's repository | `NOTICE.md` | in the source, in LICENSE or NOTICE, and in About |
| d: a modified version is marked as such | `NOTICE.md` | in name, About and download page, with who changed it |
| e: no right to the names axKit, axChatCloud and the other apps' names, or the icons | `NOTICE.md` | new name and icon. The terms do not bind the copyright holder |
| f: the author's name not as endorsement | `NOTICE.md` | keep |
| offer of the source | AGPL | link in About to the exact source of the build |
| .NET runtime and Windows Forms, MIT | `THIRD-PARTY-NOTICES.md` | carry: a self-contained exe holds them |
| Unicode licence, for `Vt/Wcwidth.cs` | same | goes if that file goes |
| xunit and test SDK | same | build time only, not in the exe |
| privacy statement | `PRIVACY.md` | write anew: no requests of its own, Claude Code's own terms |
| not affiliated with Anthropic, NV Access or Microsoft | `NOTICE.md` 171, 217; `user-guide.md` 208; BundleAbout 69 | keep |

Names it may not use: axKit, axChatCloud, the other ax names (as above). "Claude" and "Claude Code" are Anthropic's: say only what it works with, not in the program's name (the app left its first name for that reason; CHANGELOG 421). "Axit" is another maker's product name (`docs/axKit/SPEC.md` B-16).

There are no third-party runtime packages. Sounds are synthesised in WaveTone; the one recorded voice, `automation-soon.wav`, is axOpen's and stays behind.
