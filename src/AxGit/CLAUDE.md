# axGIT, the window

The WinForms side of axGIT: one list, one read-only details text, a status bar, the bundle's notices. Since 2026-11-22 the window is a navigator, the bundle's item window (`AxKit.Forms/ItemForm`, `src/AxKit.Forms/notes/item.md`; `docs/axKit/framework.md` FW-4.10): the repository's level holds three lists (Changes, Log, Branches), the window starts inside Changes, and the second pane is a text, the details. Space selects files, and Stage, Unstage and Discard act on the selected files. Until then it was a window of its own with three views of one list, and Space staged one file. The pure code (git as a process, the parsers, the settings) is `src/AxGit.Core`, with its own `CLAUDE.md`. The spec is `docs/axGIT/SPEC.md` ("SPEC.md" below); the guide `docs/axGIT/user-guide.md` is embedded by `AxGit.csproj` for Help → User guide; the manual test plan is `docs/axGIT/nvda-test-plan.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
& '.\scripts to run-individual-apps\run-axGIT.ps1' C:\path\to\repo   # build AxKit and start axGIT on the repository that holds the path (run.ps1 -App git)
& '.\scripts to run-individual-apps\run-axGIT.ps1'                   # the last repository opened
dotnet build AxKit.sln
dotnet test tests/AxGit.Tests/AxGit.Tests.csproj
```

## Where things are

- `AxGitApp`: the entry point `Run` that axKit's `Program` calls (bundle AX-1.7), one call into `AxKit.Forms/AppHost.Run` with the one folder or file of the command line, the settings and the window; the log (`axGIT.log`), the crash handling, `--help` and `--version` are the host's.
- `GitForm`: the window (SPEC.md AG-2), in six partial files:
  - `GitForm.cs` (the menus, what the navigator asks for, the repository; `StartAsync` finds the repository's root in C# off the window's thread (`GitSession.RootOf`): no git runs in a folder before the user's answer, AG-1.6a; `OpenRepositoryAsync` reads the `.git`'s identity off the window's thread (`GitSession.IdentityOf`) and opens at once a repository answered for (`GitSettings.Trusts`), or asks the one question first (`AskToRun`, AG-1.6, the words `GitTrust.QuestionTitle` and `GitTrust.QuestionText` under the folder; Trust, the default, then Cancel, which says "Not opened"); `TrustAsync` keeps the answer where the identity lasts and says "Trusted"; `OpenAnsweredAsync` makes the `GitSession` and asks git to open it (`GitSession.OpenAsync`: its settings, its git folder), "Repository not opened" with git's words when git does not; `BecomeAsync` makes it the window's and reads its lists. Until the prune of 2026-11-30 this file held the trust notice with its risk lists, the check again before and after every command (CheckAgainAsync, AfterCheck) and Keep it off; all of it went.)
  - `GitForm.Run.cs` (running git: `RunGitAsync` for a read, `ChangeGitAsync` for a command that changes the repository, through `GitSession.ChangeAsync`; a command the session refuses (a stage of submodules alone) is said with its reason; a fetch, pull or push passes `GitReach.NoRedirects` (L1); every changing command of `GitForm.Commands.cs` uses it, ends its announcement with `SkippedWords` of its result (AG-1.6c) and then refreshes);
  - `GitForm.Views.cs` (the three lists and their reads, the files in hand, the status bar);
  - `GitForm.Commands.cs` (changes, history, branches);
  - `GitForm.Consent.cs` (bundle AX-11.5, AX-11.6: `ToServerAsync`, the questions of `GitReach`, then for a push to a folder, a share or the repository itself "Push not started" before any consent (`GitReach.PushRefused`, T2, AG-5.4c), then the consent before the first fetch, pull or push that reaches a server (a share's computer among them; the reminder names a port, `Reach.Place`), then for a push Git LFS's pre-push hook (`GitSession.LfsPushRefusedAsync`, D7, "Push not started": axGIT runs no hook, so its files would not be sent). The consent is for the host of every address git itself says the command would use and for a proxy the repository's own settings name (`GitReach`, AG-5.4a, AG-5.4b), and the sign-in line the first time a window reaches each server; the command gets the `Reach` that was asked about and puts its remote on git's command line (a pull the branch it follows, `Reach.Merge`, "Pull not started" without one, T3), and when git cannot name the server nothing runs and the notice "Fetch not started" (Pull, Push) says why; the consent before the first repository is in `StartAsync`, both through the base's `HasConsent`).
  - `GitForm.Hooks.cs` (AG-1.6d, 2026-11-30: Repository hooks, Ctrl+K, `ShowHooksAsync` through `GitSession.HooksAsync`, the text `RepositoryHooks.Text` in the details, kept with the details' text it showed, `_hooksShown`; `SaveHooksAsync`, `RepositoryHooks.Save` into Documents\axKit\axGIT; `OpenHookInTerminal`, Ctrl+T: the item of the caret's line (`RepositoryHooks.ItemAt`, the line counted by the text's own line ends, since the details wrap), one question (`GitTrust.OpenTitle`, `GitTrust.OpenText`), then `WindowMenu.StartWith` axTerminal with `RepositoryHooks.TerminalArguments`, typed and not sent (axTerminal's AT-1.5a), only for a folder on this computer; `SkippedWords`, each name said once for the repository open, `_said`).
  - The menus and keys (AG-6.1, AG-6.2) as one command list (`docs/axKit/app-kit.md` AK-2) from `BundleKeys` and `AxGitKeys`:
    - axGIT's own keys each one `Add(menu, new Command(...))` (wrapped in `Git` when it runs git: the item is disabled while a command runs and when git is missing); File Explorer's item is the one the base's Show in submenu is made around;
    - Enter, Delete, Right, Left, Tab, the selection keys, find and Shift+F10 are the item window's commands, registered by `PlaceControls` after axGIT's own; the menu items for them (`Item`, placed with `Placed`) only show the keys and state how far they reach (Switch to branch and Discard changes act, pinned in `CommandMarkTests`);
    - no `ProcessWindowKey` of its own.
    - the bar is the bundle's eight (`PlaceMenuBar`, AX-9.1, 2026-11-11): Actions with Stage, Unstage, Stage all, Unstage all, Commit, New branch, Fetch, Pull, Push and the selection's two; Navigation with the three lists and the way up; Context (the item window's `CreateContextMenu` with `MenuOf`, AX-9.11) over four menus off the bar, a file's, a commit's, a branch's and a list's, by the row you are on.
  - What the navigator asks for (`GitForm.cs`): `Pane` text; `ReadLevel` from what was read last (`LevelRows`: a row's key is the file's path, the commit's hash, the branch's name, its `Tag` the `ChangedFile`, `Commit` or `Branch`, which every command reads its kind from; `TopRow` for a list at the repository's level, with its count once read; no rows and "No repository" without one); `HasSelection` with `CanSelectRow` (a changed file); `LevelIdentity` (the repository and the list); `EntryRefused` (going into a list is the app's own, off the UI thread: an empty reason, and `ShowListAsync`); `LeaveList`; `OpenItem` (Enter by the kind of row: the diff, the commit, the switch); `DeleteRow` (Delete: Discard on a file, words on a commit, a branch and a list); `StatusState` (what runs, or the branch and the counts); `KeysWithoutUse`.
  - The lists (`GitForm.Views.cs`): `_level` (one of the three, or null at the repository's level), `_loaded` (read since last made stale) and `_kept` (the row each was left on);
    - `LoadAsync` reads one from git; `ShowListAsync` reads when needed, sets the level only once the read is in, fills on the kept row and says the name with the row; `RefreshAsync` reads the status and the list shown, all three at the repository's level, and fills on the row you are on;
    - `Stale` marks lists to read again;
    - `FilesInHand`: the selected files, or the file you are on; "For the files of Changes: Alt+1" in another list.
  - The commands, each `RunGitAsync` calls with the argument list the Core's records or `GitTexts` give, and git's output read by the Core alone (root `CLAUDE.md` rule 12: no option and no text of git's is written in the window, `GitTextsTests` fails on one) (`StageFilesAsync` for Stage and Unstage on the files in hand, up to `GitTexts.PathsPerCall` paths a call; `StageAllAsync`; `ShowDiffAsync`; `Discard` and `DiscardSeveral`, the second with Cancel the default; `Commit`; `ShowCommitAsync`; `SwitchBranchAsync`; `NewBranch`; `FetchAsync`, `PullAsync`, `PushAsync`). The details are the item window's `TextPane`, filled with its `ShowText`.
  - The notice flow, the fonts, the window placement, find and the update flow are the window base's and the item window's, which `GitForm` fills in with its hooks:
    - `git` plus the repository as the restart arguments;
    - Ctrl+S's "Nothing to save here. Ctrl+Shift+S stages, Ctrl+Enter commits" (`SaveCommand`).
- `AxGitKeys`: the window's keys (SPEC.md AG-6.2; bundle AX-8), the one place a key is changed; `All` feeds the collision test and the F1 text names the same keys.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's.

## Rules

1. Every control gets an `AccessibleName`; the list is named with what it shows and its count; nothing speaks on a plain arrow key; a command's result is one announcement (AG-7), on the list, or on the notice while one shows.
2. git never runs on the UI thread: `RunGitAsync` awaits the Core's process on a task, one command at a time (the item window's `BeginWork` and `EndWork`, 2026-11-23; `_busy` here until then), the status bar saying what runs and the git menu items disabled meanwhile.
3. No second window (bundle AX-7.2): questions and errors are notices; the folder picker and File Explorer are the system's own windows.
4. Run the `accessibility-review` skill on a change here before committing, and check it with NVDA following the test plan.

## Gotchas already learned

- Enter in a `ListBox` reaches `ProcessCmdKey` as `Keys.Return`; it is the item window's Open, which acts while the navigator has the focus, so that Enter in the details stays the control's own, and a command run keeps the list from dinging. `OpenItem` chooses by the row's `Tag`; a new kind of row needs its case there, in `DeleteRow`, in `MenuOf` and in `CanSelectRow`.
- `Commit` is a method of the window and a record of the Core: a pattern on the record names it in full (`AxGit.Core.Commit`).
- The level changes only after a list's read is in (`ShowListAsync`): the rows shown are always the level's.
- The base's `Do(Func<Task>)` wraps every command: an exception out of an awaited task would otherwise be unobserved; there it becomes an error notice.
- Changing the list's `AccessibleName` while it has the focus is silent for NVDA; going into a list therefore announces the name and the row you are on itself (AG-2.2).
- The focus moves to the details after Enter on a file or a commit (AG-D5); the announcement is raised after the focus change and without interrupting, so that NVDA's reading of the control is not cut off.
