# axPass, the window

The WinForms side of axPass: one KeePass database in the item apps' shared window, `AxKit.Forms/ItemForm` (the
navigator and the detail pane, the moves, the shared keys, every field command). The pure code (KeePassXC's tool as a
process, its output read into groups, entries and fields, a field's change into the tool's options, the settings) is
`src/AxPass.Core`, with its own `CLAUDE.md`. The shared shape is `docs/axKit/item-apps.md` (IA-n.m); axPass's own spec
is `docs/axPass/SPEC.md` ("SPEC.md" below), with the format and what the tool does in `docs/axPass/kdbx-notes.md`; the
guide `docs/axPass/user-guide.md` is embedded by `AxPass.csproj`; the manual test plan is `docs/axPass/nvda-test-plan.md`.

## Commands

```
.\manual_tests\prepare.ps1 axpass                 # the test database, password test-master-1 (needs KeePassXC)
.\run.ps1 -App pass manual_tests\axPass\test.kdbx    # build AxKit and start axPass on it
.\test.ps1 AxPass                                 # the tests in the Test build (tools\build-kind.ps1)
```

## Where things are

- `AxPassApp`: the entry point `Run`, one call into `AxKit.Forms/AppHost.Run` with the one database of the command line. Its first statement asks for the crash report without the heap (security rule SR-85, `AxKit.Core/CrashReport.LeaveHeapOut`, bundle AX-11.14a): nothing comes before it.
- `PassForm.cs`: the window on `ItemForm`: the menus (the bundle's eight through `PlaceMenuBar`, AX-9.1: Session; Actions with New entry, New group, Lock and Undo; Context over the Group, Entry and Field menus, never on the bar, from `ItemForm.CreateContextMenu`, "Locked: Enter unlocks the database" while `SelectionMenusAvailable` is false; Options with Lock after and the tool's place), axPass's own keys
  as commands of the window's one command list (`Add`, `AddKey`; docs/axKit/app-kit.md AK-2; each before
  `ItemForm`'s shared keys, so that Enter unlocks a locked window before it opens; a command that acts anywhere has
  `When = NotRenaming`, so that the rename box keeps its keys), the levels from the `PassTree` (`ReadLevel`, `EnterList`,
  `LeaveList`; a group's key ends in a slash, so that a group and an entry of one name differ), the detail (`DetailOf`;
  an entry's fields read with `show` when first selected, `ReadEntry`, kept in `_entries` until the window locks),
  unlocking and locking (`ShowUnlock`, `UnlockAsync`, `Lock`, `LockWhenIdle` from `GetLastInputInfo`), `ReloadAsync`,
  and `Cli`, the one way a command of the tool runs: off the UI thread, the master password first on its input, one
  at a time (`_busy`), its failure said, and before the first change after unlocking a backup (`_backedUp`,
  `Backups.Make`; no change without it; a command and an option are named by `KeePassCliTexts`' constants, never
  written as a string here, root `CLAUDE.md` rule 12, and `KeePassCliTextsTests` fails on one); `BackUpNowAsync` and `ShowBackups` for the Session menu.
- The selection (SPEC.md PW-6.4a, bundle AX-8.16; in `PassForm.Commands.cs`): `HasSelection`, `CanSelectRow` (an entry outside the Recycle Bin; never a group, never what is in the Recycle Bin), `LevelIdentity` (the database, the group and whether it is locked, so that the selection is given up when the group changes and when the window locks). Delete acts on the item window's `RowsInHand`, the selected entries whenever any is selected (two of one name refused first).
- The Recycle Bin (SPEC.md PW-6.4b): `_binOn` (the tool's `db-info` at each unlock and F5), `_binSeen` (the group a deleted entry was seen to arrive in) and `Bin` (`PassBin.Known`: that group and no other, never a group by its name, so the first delete inside a group after each unlock asks); F5 goes on when `db-info` fails (`Ran`, `Cli` without the failure's announcement); `DeleteRow` asks by `PassBin.Fate` (a question that says so where the end is not known, Cancel the default); `RemoveAsync` is the one removal: one `rm` or `rmdir` each through `Cli`, the database listed again, what became of each read from the two listings (`PassBin.Outcome`), the sentence that (`PassBin.Said`), and a `Step` only for the entries that are the one of their name in the bin. A `Call` of a step is `Sole` (run only while a listing read just before shows one entry of that path) or `Purge` (the undo of a new entry or group: removed, and deleted in the bin where it is the one of its name, `PurgeAsync`). Never write "Recycle Bin/<name>" into a run by hand.
- `ForgetDatabase` (with `ForgetDatabaseState`, the fields alone) is the one place that forgets a database, called by `Lock`, `OpenDatabase` and the made unlock; `PassWindowTests` lists the window's fields, and the item window's under it, as the database's or the window's, held against the classes by reflection, and makes a real window (on a thread of its own, never shown), gives it an open database's state, a selected entry and an entry's detail, and runs `ForgetDatabase` and then `Lock` on it: a new field is placed in one list or the other, and the test fails without the selection's clearing. `RemoveAsync` lists the database right before its first removal and takes a group for the bin by `PassBin.SeenBin` alone; F5 forgets the bin seen when `db-info` no longer says the bin is on. `_unlocksAsked` and `_locks` decide with `PassLocks.DroppedByLock` whether a dropped unlock says the window was locked.
- Nothing after the lock (PW-4.3): `_unlock` counts the unlocks asked for and made, the locks (Windows' own whatever the window's state) and the databases opened, and `Tool` is the one way the window waits for work off its thread (KeePassXC's tool, a backup's copy): it gives null when the count moved meanwhile. Every `KeePassCli.Run` and `Backups.Make` is written `await Tool(() => ...)`, and `Task.Run` stands in `Tool` alone; `PassWindowTests` fails on a wait that goes around it (the unlock itself and the new database's making included). `NotUnlocked` shows the unlock notice again after an unlock a lock dropped. Generate also puts its password only into the notice it was asked from. The Ctrl+Enter command's `When` only looks at the row (it is asked whenever the keys are listed; `SelectedEntry` speaks).
- Two or more entries of one name in a group (SPEC.md PW-6.8): one row, `PassTwins.RowText`; `EntriesNamed` (the
  listing's lines for its path, from the tree as last read) and `RefusedAsTwins` (the refused sound and
  `PassTwins.Refused`, true when refused), the one check every command that would read or change an entry asks before
  it reaches `Cli`: `SelectedEntry` (so the copies, Ctrl+Enter, Open URL and Move to a group), `RenameRefused` (F2:
  the words alone, from `TwinsSaid`; the item window refuses with them, sound and words), `RenameItem`, `SaveFields`, `ChangeSpecial`,
  `DeleteRow` (every row in hand) and `RemoveAsync` (against its own fresh listing), `CanSelectRow` with
  `NothingToSelect` (Space, and the Shift keys onto the row: `TwinsSaid`'s words, said by the item window), and `Undo` (`PassTwins.NotUndone`, the step passed over). A command that asks before it
  runs asks again at the answer: `MoveTo` (the group chosen for Ctrl+M) and `SetPassword`. `DetailOf` shows the one line
  of `PassTwins.Detail` and starts no `ReadEntry`, even with fields of that path read before; the level's count is
  `CountIn`. `TakeTree` is the one way a listing is taken in (every `ls`, F5 and the unlock included; the tree is set
  nowhere else but `ForgetDatabaseState`): it drops the kept fields (`_entries`) of every path the new listing or the one
  before it holds more than once, so that fields read from one entry never show under the other's row once one of the
  two is renamed; `ReadEntry` keeps no read of a path the latest listing shows as shared; `Undo` lists again after its
  runs and reads its entry only where that listing shows the path once. axPass makes no twins itself: `RefusedName`
  (F2's box, and `RenameItem` for the Title field) refuses a title the group holds, in New entry's words, and `Undo`
  refuses a move back into a group that holds the name now (`PassTwins.NotMovedBack`, `MoveDestination`).
  `_toolAsked` counts the commands asked of the tool on the first line of `Ran` and of `ReadEntry`; `PassWindowTests`
  runs each refusal on a never-shown window and holds by it that none asked the tool for anything, also where
  KeePassXC is not installed.
- Two or more groups of one name in a group (SPEC.md PW-6.9): one row, `PassTwins.GroupRowText`, counted as the
  groups they are, two for two (`PassTree.CountIn`, the listing's lines); `PassTree.TwinGroupOf` names the group of two a path is or lies in, at any depth, and
  `TwinGroupSaid` puts its name and count into `PassTwins`' words. `RefusedAsTwins` asks it first, for a group and for
  anything in one, so every command that asks it for an entry (above) refuses there too, and `DeleteRow`,
  `RemoveAsync` (its fresh listing), `SelectedEntry` (on the row itself), `NothingToSelect` and `RenameRefused` refuse
  on the row; `RefusedAsTwinPlace` is the same for a group as where something is made or moved (`NewItem` and
  `NewList`, at the key and at the answer; `MoveTo`'s group). `EntryRefused` keeps Enter and Right out of the row
  (`PassTwins.NotOpened`, the words alone, refused by the item window with the refused sound before them); `ReadLevel` leaves a level that is, or
  lies in, such a group for the level its row is in; `DetailOf` shows `PassTwins.GroupDetail` alone; `MoveChoices`
  offers no such group nor one in it; `TakeTree` drops the kept fields of every path in such a group of the new
  listing or the one before, and `ReadEntry` keeps none; `Undo` passes over a step whose runs send a path at or into
  one (`TwinGroupOfCall`, `PassTwins.GroupNotUndone`), and `PassBin.Outcome` takes nothing in one for the one of its name, so that
  `RemoveAsync` keeps no way back for an entry deleted into one (two groups called Recycle Bin) and `PurgeAsync`
  deletes nothing there. `DetailOf` shows the group's line for a row in one too and `ReadEntry` sends no path in one
  (a row shown until the next `Fill` after an `Undo`'s listing). `PassWindowTests` runs each refusal on a never-shown
  window.
- `PassForm.Commands.cs`: `SaveFields` (`edit` with `EntryFields.EditOptions`; a change that would empty a field is refused first, and a value written into an empty field is kept as a `Step` that Ctrl+Z says it cannot take back, PW-6.1), `RenameItem` (F2's box reaches it through the item window's `RenameTo`), `DeleteRow`
  (above; a group or the Recycle Bin's entries after a question), `NewItem`, `NewList`, `Undo` (the
  runs a `Step` keeps), the password's notices (`ChangeSpecial`, Generate, typed twice, `edit -p`), the copies (the
  user name by axPass, the password read with `show -s -a Password` and put on the clipboard marked private by `AxKit.Forms/PrivateClipboard`, cleared after 30 seconds, PW-5.4), the URL,
  the database's picker and `db-create`, the tool's place.
- `AxPassKeys`: the window's keys, `AxKit.Forms/ItemKeys.All`, the bundle's selection keys and its own; `All` feeds the collision test.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's.

## Rules

1. The master password and an entry's password never reach a log, the diagnostics, a file, a command line or an
   announcement; they go to the tool on standard input only, and the notice's field is emptied as soon as it is read.
2. Every command of the tool goes through `Cli` (or `KeePassCli` awaited through `Tool`, the one `Task.Run`), never on the UI thread.
3. axPass never decrypts the database itself (PW-D1); a need the tool cannot meet is said, not worked around.
4. Run the `accessibility-review` skill on a change here before it is pushed, and hear it with NVDA following the test plan at the time `docs/axKit/process.json` gives.
5. axPass is a sensitive app (`Dispatch.App.Holds`, SPEC.md PW-4.6, bundle `mcp.md` MC-4.6): its door to axKit Tools is
   the window base's, in the window's memory, opened only by the Session menu's Open this window to axKit Tools after
   its notice (`AxKitToolsSetup.OpenThisWindow`), never by a setting, a file or a start option. Nothing here opens it;
   every lock closes it first (`Lock` and `LockFromWindows` call `CloseSensitiveDoorFor`), and so do `ForgetDatabase`,
   each caller naming its cause by a constant, and `NewDatabase` before its first notice (`PassWindowTests`). Both
   answer whether a door was open; an unlock and another database then say `ToolsClosed` once, "axKit Tools closed"
   (the unlock in `AnnounceLevel`'s note, another database after its notice), and a lock says nothing of it. The
   window is left out of pictures of the screen by the window base, from the same sensitivity
   (`AxKitForm.LeftOutOfScreenPictures`, bundle AX-11.14); nothing here sets it.
6. Every notice gives fixed words to the recent actions (`Recorded`, `recorded:`): a literal, a constant this file
   declares (or the base's `FailTitle`), or one of another file of the class written with the class's name before it; never a title
   that names an entry, a group or the database (`SensitiveRecordTests`). When a title and its recorded words are
   the same, one constant serves both. When the tool fails, the log takes fixed words and the tool's exit code, never
   `CliResult.Why`, in a `Log.` line or a `Fail(` (`PassWindowTests`); the tool's words are shown in the window alone.
   The log can still hold a path in an exception's text (`Fail` with `ex.Message`) and in the updater's restart line;
   no line of it goes into a report or Copy diagnostics (`ReportPrivacy.LogLinesOf`), the start line counts the
   arguments (`CommandLineText.ForStartLine`), a bad command line is logged without its message (`ForBadLine`), and
   Recently closed keeps the app alone (`RecentlyClosed.PathKept`, at the close and at every read of the file).
7. A command that changes the database is marked act (`CommandMark.Act`, Undo and Move to a group among them), so a run
   through axKit Tools asks the user first, and so is Session, Refresh, which runs the tool (pinned in `CommandMarkTests`); Undo also acts on no selection (`CommandPalette.ActsOnNoSelection`), so its
   question names no entry, and carries the newest step's words (`McpRun.TakesBack`), so its question says what it
   takes back and its Yes compares them; the copies and Open URL are `CommandPalette.NeverForAxKitTools` in every menu line.

## Gotchas

- The tool's paths have no escape for a slash, so a title or a group name with one is refused, and `mv` moves entries
  only: a group in the Recycle Bin comes back in KeePassXC's own window.
- A path here is the listing's ("Email/Gmail", "Gmail" at the top); the tool gets it with a slash in front from
  `KeePassCli.On` alone. Never write the slash in front of a path here: `/` alone is the top, a move's destination.

- A notice holds the window's own keys, so Generate is its button's Alt+G, not a window key.
