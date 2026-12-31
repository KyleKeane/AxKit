# AxPass.Core, the pure code

Everything of axPass that needs no window, unit tested in `tests/AxPass.Tests` (with one test that runs KeePassXC's
tool on a throwaway database when KeePassXC is installed, and passes without running where it is not, as on the build
servers). The spec is `docs/axPass/SPEC.md` (PW-n.m); what the tool prints and takes is `docs/axPass/kdbx-notes.md`
section 8. The window is `src/AxPass`, with its own `CLAUDE.md`. The item format and the field types are `AxKit.Core`'s.

## Commands

```
.\test.ps1 AxPass
```

## Where things are

- `KeePassCliTexts` (root `CLAUDE.md` rule 12; `docs/axKit/access-layers.md`): the one table of the tool's
  words, as constants: the commands (`List`, `Show`, `Edit`, `Add`, `Remove`, `RemoveGroup`, `MakeGroup`, `Move`,
  `Generate`, `CreateDatabase`, `Info`), the options (`Quiet`, `ListOptions`, `TitleOption` and the other `edit` options,
  `PasswordPromptOption`, `ShowValueOptions`, `GenerateArguments`), the marks of its paths (`PathSeparator`, `Root`,
  `EmptyMark`, `RecycleBin`) and the names `show` prints. Every class here and the window name a command or an option
  by its constant; `KeePassCliTextsTests` fails when one is written as a string anywhere else, or when something
  searches the tool's error text. No prompt and no error text of the tool is matched anywhere.
- `KeePassCli` and `CliResult` (PW-5): `Find` (KeePassXC's install folder, then the path set and the PATH, those two
  only for a file `SignedByKeePassXC`: signed, the signature holding, the signer one of `KeePassCliTexts.Publishers`), `Run` (one command,
  the arguments in `ArgumentList`, the input lines on standard input, a timeout; through `AxKit.Core/ProcessRun`),
  `On` (the command, `-q`, the options, the database, the paths, each through `AsPath`); `AsPath`, the one place a
  path is made for the tool: the root's slash (`KeePassCliTexts.Root`) in front of every path, the root itself as it
  is, so that the tool reads it from the top alone and never looks for a bare title in every group (PW-5.2, tried in
  kdbx-notes 8; also SR-72's "-"); `CliResult.Why` (the tool's own words for a
  failure) and `SaidNothing` (a failure without words, which with `-q` is a wrong master password).
- `PassTree` and `PassNode`: `ls -R -f` read into groups and entries (`Parse`), a group's `Level` (groups first, the
  group given as the Recycle Bin last at the top), `CountIn` (the listing's lines, so two entries of one name
  count two, and two groups of one name count two, PW-6.9: removing the row's path takes both),
  `HasGroup`, `HasEntry`, `Count` (how many lines the
  listing had for a path: two entries, or two groups, of one name in a group are one node and two lines),
  `TwinGroupOf` (PW-6.9: the group of two or more of one name that a path is or lies in, at any depth, the one
  nearest the top; the tool cannot tell such groups apart, kdbx-notes 8), `NodeOf`, `Join` (the
  window's path, without the tool's slash), `RefusedName` (a slash), `DatabaseName`.
- `PassTwins` (PW-6.8): the words of a row that stands for two or more entries of one name, which the tool reaches
  only the first of: `Are` (a count over one), `RowText`, `Detail` (the detail pane's one line), `Refused` (every
  command there), `NotUndone` (Ctrl+Z of a step whose path two entries now share), `NotMovedBack` (Ctrl+Z of a move
  back into a group that holds the name now, in Move to a group's words with the group named), `Number` (in words up
  to nine). Beside them, the words of a row of two or more groups of one name (PW-6.9), which the tool cannot tell
  apart: `GroupRowText`, `NotOpened` (Enter and Right), `GroupDetail`, `GroupRefused` (every command there and on
  anything in them), `GroupNotUndone`; no entry's name and no count of what the groups hold is in them.
  The refresh key's name is given by the window. No field's value is in any of them.
- `PassLocks` (PW-4.3, PW-5.4): `DroppedByLock`, whether an unlock whose answer was dropped says the window was locked: a lock came since it was asked, and no later unlock was asked; `OfSessionSwitch` and `OfPowerMode`, which of Windows' events lock the database, by the name of Windows' reason, with the log's words (security rule SR-89; the session's switches are the ones `AxKit.Core/Mcp/McpRun.SessionSwitchCloses` names and the sleep the one `McpRun.PowerModeCloses` names, which also close the door to axKit Tools, never written a second time here); `IdleOver`, whether the idle minutes of Lock after are over (SR-90); `ClipboardSeconds`, the 30 seconds a copied password stays on the clipboard (SR-84). The window asks them; `PassWindowTests` holds them and the window's wiring.
- `PassBin.SeenBin` and `Fate`: a group is the bin only when it alone gained what was removed; with the tool not saying the bin is on, nothing is known, whatever was seen.
- `PassBin`, `DeleteFate` and `Removed` (PW-6.4b): what axPass knows of the Recycle Bin from the tool's
  own output and no more, since the tool never says which group it is: `IsOn` (`db-info`'s line,
  `KeePassCliTexts.RecycleBinOn`, with the command `Info`), `Known` (the group a deleted entry was seen to arrive
  in, and no other: not the tool's own name's top group either when the bin is on, which with the real bin under
  another name beside it would delete for good without the question), `Holds`, `Fate` (to the bin, for good, or not known,
  for which the delete asks first, `Question`), `MovedTo` and `Outcome` (what became of what was removed, from the
  listing before and after: the group that gained it, and whether it is the one of its name there, which is what
  lets `mv` reach it; never in a group of two or more of one name, PW-6.9), `Said` (the sentence after a delete), `StepSaid` and `NotSole` (Ctrl+Z's words). Never take
  a group for the bin by its name alone, and never move or delete in the bin by a name two entries have.
  `KeePassCli.Result` turns a run into a `CliResult`: ended at its limit, it failed.
- `EntryFields` (PW-6): `show` read into an `ItemDocument` of KeePass's fields (the password's value never read, its
  type `password`), other attributes after them; `EditOptions` (the `edit` options that make one document into
  another); `Emptied` and `CannotEmpty` (the fields a change would empty, which the tool's `edit` cannot do: it takes
  an empty value as not given, so the window refuses the change, and an undo that would need it, in its own words,
  PW-6.1); `IsStandard`, `ValueOf`.
- `Backups` (PW-4.5): `FolderFor` ("mine backups" beside the database), `Make` (the file copied, named with the time, the newest `Keep` kept), `List` (newest first, by name), `Changes` (the tool's commands that change the database).
- `NewDatabases` (PW-4.1a): `Make`, a new database made beside the place chosen and put there once made, the old one backed up first.
- `PassSettings`: the database open last, the tool's path when set, the minutes before the lock.

## Gotchas

- `show` prints a note of several lines over several lines; a new field starts only at a name `show` prints itself.
- The test data uses `sam` as a user name and `test-master-1` as a password, never a real name or secret.
