# AxKit.Core notes: The bundle

- `Dispatch` (AX-1): which app a command line starts; `Apps`, each app's name, verb, project, `AppGroup`, what it
  `Opens` and whether Show in offers it, in the order every list of apps shows (AX-9.2), the one source of the axKit
  menu's Apps and Access layers, axFile's Open with axKit apps and access layers, the Show in submenus and the inventory test; `Holds` (docs/axKit/mcp.md MC-4.6: what a sensitive app's window holds, said in its notice; `Sensitive` is computed from it, and `NoAiHelp` and `Report` are a sensitive app's words beside it; axClip, axPass and axChatLocal, `PrivateWindowsTests`), `SensitiveNames` (their names for a sentence); `Data` (the table of each app's kind of data: what its window holds and its `DataClass`, secret, personal, user content, settings or nothing personal; shown in docs/axKit/apps.md; an app is sensitive exactly when its class is secret, `PrivateWindowsTests`); `Of` (an app by its verb), `OfVerb` (by a verb in any case, null for none), `ByName` (by a name in any case); `Former` (AX-1.1a), the one table of the verbs and names apps had before (`describe` and axDescribe are axHelp, `claude` and axClaude the window of Claude Code), which `OfVerb` and `ByName` read after the apps, so every finding of an app by a word takes them, `FormerNamesOf` gives the listing's `formerNames` (the Start entries the installer removes) and `FormerCommandsOf` its `formerCommands`, the rows marked `KeepsCommand` (axClaude's, not axDescribe's: the installer's commands and the package's aliases); `ConsentName` and `ConsentApp`, the key an app's agreements are kept under when it is not the name (axChatCloud's `Consent.ChatCloudApp`, "axClaude"); `PathFor` (the path an
  app is started on from a file or folder in hand), `EditorOf`; `Window`, the type of the app's window
  (`Events/WindowType`, held to docs/axKit/components.json by `ComponentsTests`; the navigator unless said, as
  tools/new-app.ps1 makes an app), which a start's sound of a window opening says before the window is made, and
  `KeepsOneWindow` (axMedia, axPreview: a start with a path hands it to the open window); `AtSignIn` marks the apps that run from sign-in
  (axStart, axClip) for the installer and the package; `WithApplicationVerb` (docs/axKit/store-distribution.md 3.2)
  puts the verb of the package entry a process was started from first ("AxDown" is down, "AxStartSignIn"
  is start --hidden; tools/make-manifest.ps1 names the entries) when the command line carries none;
  `CommandLineWords` splits a command line into its words, a quoted part kept whole, and `AppOfCommandLine` reads the app of another process's
  command line by the same reading (`WithApplicationVerb` on the program's name and the words after it: the verb after
  AxKit.exe, or a program named for its app, axPass.exe), null when it tells none (axHelp's screenshot, HE-3.1a;
  `BackgroundStart.IsCopyOf` splits with `CommandLineWords`).
- `PackageIdentity`: whether this process runs from the MSIX package, the Store's copy (`IsPackaged`,
  `FullName`), its family name (`FamilyName`, under which Windows keeps its startup tasks' state, `StartupTaskState`),
  and the id of the package entry that started it (`ApplicationId`), through kernel32's
  `GetCurrentPackageFullName`, `GetCurrentPackageFamilyName` and `GetCurrentApplicationUserModelId`; null and false outside a package, as in the
  tests and the zip's copy; `AliasPath` and `ProgramPath`, the path recorded for later use (the package's `axKit.exe`
  alias in the Store's copy, the process path otherwise), since the package folder changes with every update.
- `StoreFirstStart` (AX-13.4a to AX-13.4c): the background apps the Store's copy starts itself: `Applies` (packaged,
  no test run), `ToStart` (every background app at the first start after the install; axTemplate's launcher at the
  first start after an update and with a startup task's hidden start, unless its own setting is off; and at the first
  start after an update each app whose startup task Windows holds as on, `StartupTaskState.HoldsOn`, handed in as a
  function; never the app that is starting), `Marker`, `MarkerFile` and `Mark` (the version last started for);
  `Program.StartBackgroundApps` starts them hidden. Tested in `StoreFirstStartTests`.
- `StoreListing` (AX-13): the Store ID and the addresses made from it (the Store page `ms-windows-store:`,
  the web page, the `winget install` line).
- `BundleInfo`: the version, read from the executable.
- `AppPaths` (AX-5.1): settings, logs, updates and the recently closed list under the `AxKit` folders; `ChatKeysFolder` (docs/axChatLocal/SPEC.md CH-7.3), axChatLocal's keys under the local folder, one DPAPI file a server address; `UserFolder` (AX-5.11), what the user writes, in Documents, with `TemplatesRoot`, `TasksFolder` and `ChatConversationsFolder` (axChatLocal's kept conversations, CH-5.3, encrypted files written only while their option is on) in it, and `TakeOverUserFolders`, the first start's move of the earlier folders into it (guarded by `IsTaskFolder` and `NamesFolder`); `ConsentFile`;
  `SettingsFolder`; `ClaudeCodeFilesFolder` (AX-5.1, AX-13.5), the one folder of the files Claude Code reads at its
  start (`McpClaudeConfigFile`, `ClaudeNoHooksFile`): `AxKit` in the temporary
  folder, a test run's home in a run, since a new folder the Store's package makes under AppData is private to it and
  Claude Code runs outside it (docs/axKit/store-distribution.md 3.4);
  `TakeOverOldFolders` (AX-5.4), the Axit folders of up to 4.0.0 moved into them on the first start
  through `TakeOverFolder` (the whole folder in one rename when the new one is not there, entry by
  entry only into a folder that exists, and nothing for a path that is not whole; `DocumentsFolderFor` gives
  `UserFolder` the profile's Documents when Windows names none), tested in `AppPathsTests`; `OneAtATime`, the name of the mutex that
  keeps one process of a background app (axStart, axClip, axHelp, axTemplate's launcher), marked with the run's folder in a test
  run so that the run's app and the user's own never count as one.
- `Ai` (docs/axKit/ai-help.md): `AiSettings` (AH-1.1: `ai-help.json`, the switch, the folders Claude
  may read, the model, `claudePath`, and `WorkingFolder` (plain data, bundle AX-5.6: what the file says is used) with `DefaultWorkingFolder`, `Documents\axKit\Claude` or the
  test run's home, `EnsureWorkingFolder`, `WorkingFolderNotMade`, AH-2.1, AH-D6), `AiRequest` (the command line of `claude -p`, the
  process started in the working folder with every allowed folder as `--add-dir`, the run with the prompt on standard
  input; `Line` is `ClaudeCodeProgram.LineFor` over `Arguments`, and a refused line, a `claude.cmd` with a folder
  holding `%`, is an error answer without a run, AH-2.1a), `AiAnswer` (the JSON result read), `AiPrompts` with `WindowContext` (the prompts: about this window, from
  anywhere, a screen's picture, a picture file, a follow-up); tested in `AiTests`. `AiDocumentation` (AH-7): axKit's guides in
  the working folder; a new app needs its `Guide.<name>.md` line in the csproj. Beside them the workflow pages
  (`docs/axKit/user-workflows.md` WF-8): `WorkflowsName`, `WorkflowPages` (each group's page, found by trying the
  names of `Dispatch.Apps`, axkit-tools (`ToolsPage`) and nvda-only, never by listing resources) as `WorkflowPageName`
  (the page of axKit Tools as `workflows-ai-tools.md`, its name on disk in the working folder), and
  `WindowCommandsName`, embedded from `docs/axKit` as `tools/workflows.ps1` wrote them when axKit is built (a new group
  that is not an app needs its name in `WorkflowPages`; `AiDocumentationTests` fails on a page left out); `FurtherPages`
  (`families.md`, `cases.md`, `outside-calls.md`, `privacy.md`, `changelog.md`, each a line of the table and
  a line of the csproj; a new Markdown document of `docs/axKit` or the repository's top fails `AiDocumentationTests`
  until it is added there or named in that test as a developer's); `Rule`
  tells Claude how to answer from them and ends with `Manner` (AH-7.3a: no remark on the user's rest,
  health or the time of day unless asked; in axKit's rule file, which is kept at its text, never in the user's
  CLAUDE.md). The tools' rule (`AxKitToolsRule`) has `ListedNotLoaded`, one bullet: tools listed and not yet loaded are
  loaded without a word to the user. A sentence added to either rule is a constant the tests compare.
- `AiCaution` (AX-11.12, root rule 11): the words that go with anything an AI wrote or asks to do, one place for every window: `Written` (under an answer of AI help), `Asked` (in the name of the list a run of a window command through axKit Tools asks through) and `Request` (in that question's text and explanation); `Unnamed`, "An AI assistant that gave no name", for a program that connected to axKit Tools without a name, and `Assistant`, a sensitive window's fixed speaker: words that say it is an AI, so the sentences that take who asks add no "an AI model" after them (`SaysAi`), put them with a small letter inside a sentence (`InLine`) and name them again "The assistant" (`Again`); `ExtraSensitive` and `ExtraCare` (the title's start and the sentence of an extra sensitive question, axChatCloud's FR-14.6 and FR-14.7), `FullPermission` (the text of the question that gives full permission in a folder, FR-14.7); `Replies` (axChatLocal, docs/axChatLocal/SPEC.md CH-6.1: over the conversation at a window's first connection and in its F1 text: who writes the replies under `ai:`, that they can be wrong, that axKit checked none of them, that axChatLocal runs nothing a reply holds, and whose choice acting on one is; axChatLocal's `ChatTests` holds its parts). A new feature of the kind takes its words from here.
- `Consent` with `ConsentRecord` and `ConsentTarget` (AX-11.4, AX-11.5): what the user agreed to, one file
  for the bundle, `%APPDATA%\AxKit\consent.json`: `Given`, `Record` (a file that cannot be written is logged and the
  window keeps the agreement for its session; it answers whether it was written, false also when the save passed
  the file over), `Withdraw` (whether it was written), `Line` for About, Licence;
  every yes an app keeps is an agreement here (AX-11.5a, road-to-6.md section 4, decision 2), asked
  of the file at the moment it decides: the folders Claude Code works in over its stream (`FolderTrust`, below), axTask's actions of a list (`ListActions.Accepted`, `Accept`) and the files of Claude's
  working folder (`Ai/AiFolderCheck`, one agreement for the folder, `Mark` one hash over all its obeyed files). `ConsentRecord.Mark` is the one member the record gained for them: what exactly
  the yes was for where the target's words cannot hold it (the working folder's files, an action's hash), compared exactly by `Given`, never shown, not written when null; `Record` replaces an agreement of
  the same app and target whatever its mark. `MaxItems` (1000) bounds the agreements with a mark, the oldest with a
  mark going first; one without a mark is never pushed out. Each agreement is read
  alone (`EachAgreementAlone`, the converter of `ConsentList.Items`, with the file's own options): one that does not read costs itself alone and is left
  out at the next write. `NotKept` is what a window says, through `SettingsNotSaved`, of a yes the file did not take;
  the targets' words and addresses (`ClaudeCode`, `Git`, `KeePassXC`, `Shell` per shell, `Server` per host,
  `For` from an installed program's name, which throws for a name it does not know). Tested in `ConsentTests`.
  `BundleApp`, `AddToClaudeCodeAgreed`: agreements asked once for every window (AX-11.15; `FirstStartFormsTests`).
  The file is plain data (AX-5.6; `notes/safety.md`): an agreement it holds counts, whoever wrote it.
  `CommandLineShell` (axTerminal's user's shells) names the line and marks it (`ConsentTarget.Mark`, its
  SHA-256, compared exactly; target words stay loose). `ConsentTarget.Name`
  is what the notice's sentences call the program: `Program` itself unless the target is longer than a name
  (axMCP's `ServerConsent`, whose target holds the whole of what would run).
- `FolderTrust` (docs/axChatCloud/stream-mode.md SM-7.1, CC-D5):
  the trust of a folder Claude Code works in over its stream, one agreement in the consent file under the app's
  consent key, "axClaude" byte for byte after the rename (`App`, from `Dispatch.App.ConsentApp`; `Target`): `IsTrusted`, `Trust` and `Forget`, each on the file as it is now. axChatCloud's window asks before
  the stream starts in a folder not trusted; axHelp trusts its own working folder before it starts its conversation
  there (docs/axHelp/SPEC.md HE-2.1). Tested in `FolderTrustTests`.
- `FullPermission` (docs/axChatCloud/SPEC.md FR-14.7, security record SR-103): full permission for Claude Code in a
  folder, one agreement in the consent file under the same app as `FolderTrust`, its target "Full permission for
  Claude Code in the folder <path>", apart from the folder's trust: `IsGiven`, `Give` (whether the file took it) and
  `Withdraw`, each on the file as it is now. Only axChatCloud's window gives it, after its extra sensitive question.
  Tested in `FullPermissionTests`.
- `Theme` with `ThemeColor` (docs/axKit/theme.md): the theme file `%APPDATA%\AxKit\theme.json`, one for the
  bundle, a colour (`#RRGGBB`) or `system` for every class of object the windows draw (`Classes`, `Keys`); `Load` and
  `Read` give the theme or null with the reason, `Template` the whole file with `system` everywhere, `SetEnabled` writes
  the switch and keeps every other key; `WindowSoundOn` reads the switch of the sound of a window opening (TH-6.8) at
  a start, before any window; values not understood are `system` and listed. Colours are integers here, so
  the project stays off the desktop assemblies. Tested in `ThemeTests`, which also fails on a colour named outside
  `AxKit.Forms/ThemePainter.cs` and axMedia's video surface (TH-5.2).
- `AppLaunchKeys` with `AppLaunchKey` and `AppKeysResolved` (AX-8.18 rule 6; the user's own table): `Default`, each app's key by its group's block of four function keys; `Current`, the table of this
  process, `Default` until `Load` reads `AppPaths.AppKeysFile` (`app-keys.json`, beside the theme file), which
  `AxKit.Forms/BundleKeys.LoadAppKeys` calls once from `Program.Start`, before any window, with the bundle's other
  keys (`BundleKeys.Fixed`) as chords. The tests never load it, so they see the defaults. `Resolve` is the rule:
  an app's name (any case) and a key in the menus' words or `none`, an `about` member skipped; an entry is refused,
  as a line of the log and never a notice, for a name that is no app, a second entry of an app, a key `KeyChord.Parse`
  cannot read or a JSON value that is no text, a key not of the rule's shape (Ctrl with F1 to F12 for a standalone
  app, Ctrl+Shift for an access layer), a bundle key, a key an entry before it took, or a default key of an app the
  file leaves out (refused until no two apps share a key, so a refusal that keeps a default can refuse another
  entry); the keys stand in the order of `Default`. `Template` is the file Edit app keys file writes when there is
  none, `Changes` the keys a table moved, for `BundleHelp.AppKeysLine`. Tested in `AppLaunchKeysTests`; `KeyTests`
  holds every window's table off the Ctrl and Ctrl+Shift function keys, so a user's key never ends a window's command.
- `SettingsFile` (AX-5.3): how every app's settings file is read and written, and an unreadable one copied to
  `.bad`. A file naming a member twice reads as unreadable. A value that does not read costs that value alone (`WithoutWhatDoesNotRead`), and stays in the file: `Change` writes it back as the file holds it (`WithNotRead`,
  on the JSON text, so it holds for every settings class, with or without `OtherMembers`) unless the change set that
  member, told by its serialized value before and after the change (the "before" is taken after the sanitizing, so
  what a class puts in order there is no setting the change made; `BundleSettings.Change` gives its update check as
  the sanitizing). Not kept so: a value a converter reads without an error (axChatLocal's retention, `KeepForReader`),
  an entry the class reads one by one and leaves out (`mcp.json`'s doors), and a list the app itself sets
  whole (the recent list). Since such a file reads in part again after every write, one
  is copied to `.bad` only while none is there (log line "Settings read in part"); a
  file not read at all is copied too, never over an older copy: with `.bad` there, the name is
  `.bad-yyyyMMddTHHmmssZ` (UTC, then `-2`, `-3`). A file that is there and cannot be opened is tried again three times (`ReadText`).
  `Load` reads and writes nothing, so a window reads as often as needed (a read that decides trust or a start is a
  fresh `Load`). `Parse` is the same reading of a text the caller read, once, without the retries (`Events/RefusalWords`' switch, read at each activation). `Change` is the one write (AX-5.7): under the file's mutex (`MutexName`, waited for
  `MutexWaitMilliseconds`) the file read fresh, the change made on it and the file written whole (`SafeFile`); false,
  with the reason logged, when the mutex was not had, when the file could not be opened or read as an object (so it
  is never replaced), or when the write failed. `TakeOver` (AX-5.2a) copies a file of an app's name before
  to its present name once, under the new file's mutex and through `SafeFile`, only when the new file is absent and
  the old one there, never changed; it answers the error of a failed copy (the window then starts as if
  it could not read the file). No other member writes a settings file (`SettingsFileTests`,
  `Change_is_the_one_member_that_writes_a_settings_file`, which names the write calls the file may hold:
  Change's `SafeFile` write, `KeepBadCopy`'s copy to `.bad`, `ReadObject`'s `FileCase.Match`). `HoldsNoObject`
  (internal) only answers, under the mutex, whether a file is there, opened and holds no object; the one exception of AX-5.7 uses it, in the snapshot's own words: AI help's snapshot decides nothing, so
  `AiFolderCheck.Remember` moves a damaged one aside whole to `ai-folder-files.json.bad` and changes it once more on
  the file now missing; one that could not be opened or moved is left, and the log says so. Each settings class overrides `WindowSettings.Change` with its own
  type and its `Sanitize`, given as `Change`'s `sanitize`, so that a migration runs on every fresh read before the
  change; in a run through axKit Tools the window's place alone may differ between what the sanitizing made and
  what the change wrote (`OnlyPlaceDiffers`, MC-7.0), so that a file holding a retired name does not refuse it. `Heading` is the sentence a window says
  before a load's error text: that the file was read except for the settings named (`PartlyReadHeading`), or that it
  could not be read and the defaults are used (`NotReadHeading`, which ends with `NothingSavedUntilStarted`); `NotRead` asks the second of a load's error, after
  which nothing loaded is written (the window base through `WindowSettings.ChangeIfRead`, the report sender in its
  `Keep`; AX-5.3). `ValueRead(error, member)` asks whether a load read one member: false after a load that could not
  read the file (`NotRead`) and when the error's list of values not understood names the member, true otherwise. A
  loaded value acts outside the file only when its own member read: axChatLocal's removal by age
  (`KeptConversations.RetentionRead`), the Run key at a hotkey app's start (`SignInStart.AppliesAtStart`), the update
  check at start (`BundleSettings.Read`); another value that did not read never holds it, since it stays unread until
  the file is mended. `NotWritten` is the sentence of a change that
  could not be written (AX-5.9), said once in a window's run by `AxKitForm.ChangeSettings`, after a load that could
  not read as after a failed write: `NothingSavedUntilStarted` is said once, at the start, inside `NotReadHeading`.
- `FileMutex` (AX-5.7): the mutex of a file several windows read, change and write. `Name(kind, file)` is the same for every process that writes the file, whatever the case of its path; `Held(mutex, wait)` waits and counts a mutex left by an ended process as held. `SettingsFile.Change` does its read, its change and its write under it (`MutexWaitMilliseconds`; a change that does not get it in time writes nothing and says so, never a hang). The check is `tests/scripts/axFile/11-two-windows-save.txt`.
- `FileCase` (AX-5.1): `Match(path)` renames a file that exists under another case to the path's own
  spelling, so that a settings or log file an earlier version left as `axdown.json` becomes `axDown.json`, the name
  NVDA says as the app is said; `SettingsFile.Load` and `Log.UseApp` call it first. Tested in `FileCaseTests`.
- `WindowSettings` (AX-6.5): the base of every app's settings class, the font, the update check and the window's
  place with their sanitising; `WindowPlacement` is the window's place and size. `OtherMembers` keeps the file's
  members this version does not know (AX-5.8); the consent list and the recently closed list have the same.
  `ChangeIfRead` is `Change` unless the window's own load could not read the file (AX-5.3). `Retire` takes a member
  an earlier version of the app wrote out of those members, so that it is passed over and never written back: the
  seal, and the yeses that are kept in the consent file (axChatCloud's `trustedFolders`, axTask's
  `acceptedActionKeys`).
- `ConsoleSettings` (AX-6.5): on `SignalSettings`, the base of axChatCloud's and axTerminal's classes: the
  console size, the recent folders (`RememberRecentFolder`), the ticks, the transcript options, with
  `SanitizeConsole`; the JSON names are the ones the two apps' files hold.
- `SignalSettings`: on `WindowSettings`, the sounds and the signals of a conversation window (the chimes
  `SoundOnBell`, `WorkingMusic`, `FlashTaskbar`, `BackgroundAlert`), the base of `ConsoleSettings` and of
  axChatLocal's `ChatSettings`; `AxKit.Forms/ConversationForm.Signals.cs` reads them. The JSON names stay.
- `ClosingWords`: the words of the question before closing that more than one window says: `Unsent`, a
  message typed and not sent (axChatCloud FR-1.7, axChatLocal CH-4.9).
- `ConversationWords`: the words of a message sent while a reply runs that both chat apps say: `Queued`,
  `MessageTaken`, and `Taken(count)` ("2 messages taken").
- `QuestionOpening` (the maintainer's wishes of 2026-12-15 and 2026-12-20; bundle AX-9.1, axChatCloud D33): the
  words said as a question takes the focus, the one function for every window and every program behind it (root
  rule 12), and the one table of the kinds' words: `Words` is the user's word, then the kind, "Attention.
  Question", "Attention. Permission request", "Attention. Approval" or "Attention. Automation request" (the closed
  list `AskType`: a question, a program's leave to use a tool, a plan to approve, a list that offers to run
  something for the user), the kind with `AboutBackground` in a turn the program began by itself, the kind alone
  for an empty word; given `named`, a question whose own name starts with its kind (every question Claude asks, an
  AI assistant's request), it is the word alone, "Attention", or "Attention about background work", so that the
  kind is heard once, from the name (the maintainer by ear, 2026-12-15: "it is very weird to hear action question
  question"), and still the kind alone for an empty word. `arrived`: the word is said only before a list that
  arrived by itself (the maintainer, 2026-12-20, "Every arriving list"); before one the user opened or brought up
  with his own key the words are those of an empty word. `Arrived` is that fact for every attention request
  (docs/axKit/sounds.md): it came by itself (a list's `byItself`, a notice's `Unprompted`) and no key or command of
  his put it before him. `EventOf` is the kind a request's words are raised as; `OpenAppName` names "Open axTask?".
  The window base raises them in one place (`RequestSound`, `RequestWord`). `Said(word, named, cuts, arrived)` says whether the words
  are said at all: at every list that arrived by itself and takes the focus (the maintainer by ear, 2026-12-15: "it
  did not say my word"), but where they would be the kind alone before a name that says it with nothing to cut
  off; whether they interrupt is the window's to say (`cuts`). `QuestionKind`, `PermissionKind`, `ApprovalKind`
  and `AutomationKind` also start a question's name (axChatCloud's `Question.Heading`, `Mcp/McpRun.Label`) and the
  sentence of a question that waits (axChatCloud's `QuestionWait`; `Mcp/RequestWait` for an AI's request). `Cleaned` makes every control character a
  space, trims the ends and cuts at `MaxWordLength` (never half a surrogate pair); `Cut` says whether it cut. The
  word is `BundleSettings.QuestionWord` (`bundle.json`, member `wordBeforeQuestion`, null until the user saves one,
  default `DefaultWord`, "Attention"), read at every question by `BundleSettings.ReadQuestionWord` (a missing or
  unreadable file, a value that is no text and null give the former member `questionWord` of 2026-12-15 when it
  holds a text other than its default `FormerDefaultWord`, "Action", which every change of the file wrote, else
  the default), so that a change in another window holds at the next question; Options, Word said before a
  question, changes it (`AxKit.Forms/AxKitForm.AskQuestionWord`). The word is the user's text: never logged.
  `StaysWithReader` (`SignalSettings.GoToQuestionsWhileReading`), `BesideReader`: axChatCloud D33, Arrival.
  Tested in `QuestionOpeningTests` and `BundleSettingsTests`.
- `Transcript/ReplySpeechMode`: none, first lines, all, the Speak replies choices of axChatCloud and
  axChatLocal.
- `HotkeySettings`: on `WindowSettings`, the base of the classes of axStart, axClip, axHelp and axTemplate: the hotkey as text
  (`HotkeyText`, read as `Key`, the app's `DefaultHotkey` when the text is not a usable one), Start with Windows and
  Say the first match while typing, with `SanitizeHotkey`; the JSON names are the same in the four files.
  `RetiredDefaults` with `TakenOver` (AX-8.11): a file's retired default becomes the new one on loading, before the
  window registers anything, so that keys moved between apps (the maintainer's keys of 2026-12-20) never ask for one
  key twice. `KeyOf` reads a further key's text (axTemplate's two, axStart's two): empty is off and stays off, a text
  that is no usable key is the default (moved here from axTemplate on its second use).
  `AxKit.Forms/HotkeyForm` reads it without knowing the app.
- `Log`: one file per app (`Log.UseApp` first); `LogRoll` rolls it and two more logs.
- `StartTimes` with `StartStage` (AX-1.7b): a stopwatch mark per stage of a start, kept in memory (`Mark`, the first
  time only), and the log's one line of them written at the first idle (`Line`, `Since`; `AxKit.Forms/AppHost`):
  the milliseconds after the process started at each stage, then the compiler's time and methods and the assemblies
  loaded, numbers alone. `Key` is a background app's own (`AxKit.Forms/HotkeyForm.RegisterAtStart`, docs/axStart/SPEC.md
  AS-1.1): its system-wide key registered, after the opening and before the window is made; a dash elsewhere.
  `tools/start-time.ps1` reads it.
- `Updates/UpdateCheck` (the latest GitHub release: JSON parsing, version comparison, `FetchWithRetryAsync` asking once more after a passing failure, a name not found or no connection, AX-3.1; the repository name lives here)
  and `Updates/Updater` (the download and the hand-over to `install.ps1`, AX-3); `Updates/ReleaseSigning`, the release
  key's public half and the check of a zip's signature before anything is installed (AX-3.4, SR-49).
- `BundleAbout` (AX-9.9): the About sections of the bundle, each a notice's title and text: Version (with the window's
  latest-release state), Licence, Attribution, and the axKit guide, `docs/axKit/README.md` embedded by
  `AxKit.Core.csproj` as `AxKitGuide.md`, read through `EmbeddedText`, which every app's `HelpText.UserGuide` uses for
  its own guide.
- `BundleHelp` (docs/axKit/app-kit.md AK-2.3, AX-7.2): the start and the end of every F1 text, written once (`NoticesSection`, the Notices section every text ends with, the same words in every window, with the app's name and what its notices cover): `Section`
  takes the app's name and its own lines of the section (what Tab moves between, what Ctrl+F finds, what Ctrl+S does;
  all the window keys in axChatCloud and axTerminal, whose heading is "Anywhere") and returns the first line naming the
  text's keys and the section with F1, the palette, `ReportLine`, `MainActionLine`, the app's lines, the text size, the menu with Alt+F4 (`altF4` when
  it does more than close the app) and `BundleMenusLine`; each `HelpText.Shortcuts` adds its own sections after it.
- `RecentActions` with `RecentActionKind` (docs/axKit/reports.md RP-4.1): the last twenty actions of one
  window for a report, the commands run, what it said and the notices it showed, each with its time; `Lines(now)`
  gives the report's lines oldest first ("12 s ago: Find, Ctrl+F", "12 s ago, said: 3 matches") and `Age` the ages as
  people say them; `CommandText` is how every command is written, by its name and key, an entry of a numbered list of
  the user's things by its menus and its number ("Session, Open recent file, entry 2"); `LabelOrEntryNumber`, a label
  with its menus as one text by the same rule, without the key ("Session, Saved connections, entry 1"; "entry 1" with
  no menus; a fixed label alone); `NoticeText`, how a notice is written, by its fixed words when it gives them,
  else by its title, in a sensitive window (MC-4.6) by `UnnamedNotice`, "A notice". The window base
  fills one (`AxKitForm.Recent`). Tested in `RecentActionsTests`.
- `Ai/AiFolderCheck` (docs/axKit/ai-help.md AH-7.8): the files in Claude's working folder that Claude Code obeys and axKit did not write, found by name and place (`.mcp.json`; the two settings files for their `hooks` member alone, hashed by that member's text; every file under `.claude\skills`, `commands`, `output-styles`, `plugins`, `agents`, `rules` but axKit's two rules and a file the caller wrote that still holds its text), each with a SHA-256. `NotAccepted` gives them all unless the consent file, read at the moment it decides, holds the folder's agreement with the mark they make now (AX-11.5a: one agreement for the folder under the app `ConsentApp`, AI help, its target `AcceptanceTarget`, "the files of Claude's working folder" with the folder's full path, its `Mark` one SHA-256 over every file's path and hash in ordinal order; an acceptance of an older form, in `ai-folder-files.json` or one agreement a file, is passed over), `Accept` records the user's Start anyway, one write, then `Remember` writes the snapshot of what the yes covered (`AiFolderSnapshot`, each file's path and hash per folder, in `AppPaths.AiFolderFilesFile`, ai-folder-files.json), `NoticeTitle` and `NoticeText` are the notice's words. The snapshot decides nothing: `NotAccepted` never reads it; `Compare` gives the notice a `SinceLastYes` (`NoneKept` without an agreement, `ChangesNotKnown` when the snapshot is missing, unreadable or its own `Mark` is not the agreement's, else `ChangesKnown` with the files new, changed and gone), and `NoticeText` names only those under "New among them:", "Changed:" and "No longer among them:", or every file with the case's one sentence, settings files and `.mcp.json` first (`InNoticeOrder`) and always named, the others at most `NamesShown` names, a group with no room "N files, not named here." on its heading's line. `Remember` moves a snapshot file that holds no JSON object aside to `.bad` and writes it fresh (`MovedAside`, under the file's mutex from the look to the move). `SkipsCheck` decides whether the start after a Start anyway (`StartAnyway`: the folder, the mark of the files shown, whether the consent file took it) skips the check: never after a yes written, and one not written only for its folder and while the files make the mark shown. axHelp's window asks (HE-2.9); never flag `CLAUDE.md`, or a settings file for its permission answers. `AiRequest.Arguments` carries `--strict-mcp-config` and `--settings <AppPaths.ClaudeNoHooksFile>` (AH-2.6), so a question obeys no hook and no server of the folder. Tested in `AiFolderCheckTests` and `AiTests`.

- `CustomSounds.MaxBytes`: a sound file over 64 MB is refused by its length in `Or`, before any of it is read.
