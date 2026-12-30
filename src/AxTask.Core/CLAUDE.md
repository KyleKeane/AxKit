# AxTask.Core, the pure code

Everything of axTask that needs no window, unit tested in `tests/AxTask.Tests` over temporary folders. The item
format is `docs/axKit/item-apps.md` (IA-n.m), shared with axPass; axTask's own rules are `docs/axTask/SPEC.md` (TK-n.m).
The window is `src/AxTask`, with its own `CLAUDE.md`.

## Commands

```
.\test.ps1 AxTask
```

## Where things are

- The item format itself is `AxKit.Core`'s, with its tests in `tests/AxKit.Tests`: the window's document in memory
  (`ItemDocument`, `ItemField`, `FieldTypes`, `Parsed`; shared with axPass, IA-D5) and the lists' files
  (`ListConfig`, `FlatItem`, `ItemView`) with the converter of the earlier shape (`Conversion/`), which the reports
  list uses too (docs/axTask/forms-framework.md sections 11 and 13; `src/AxKit.Core/notes/text-and-editors.md`).
  axTask reads and writes one shape: an item is its names and values with its link `"schema"`, read through its
  list's `list.json`.
- `ItemFolder` with `ItemFile`, `ListRead`, `FolderLevel`, `TopLevel` (IA-4, IA-D4, TK-3a, TK-D4, AF-11, AF-13): a
  list's items (`Read`; a folder inside a list, hidden and dot entries left out, what is not an item counted; the
  list's own configuration in `FolderLevel.List`, with `ConfigProblem` when it does not read, AF-11.7; `Earlier` for
  a list of the earlier format, which is not read, AF-13.6, with `IsEarlier`, `EarlierLists`, `EarlierSummary`, and
  `ConversionRefused`, the words of `TaskRules.FieldsChangeRefused` for a list among them whose "item fields" is no
  list, which the conversion would write over), the
  top folder's lists and the Archive's (`ReadTop`), a list's section (`SectionOf`, the `SectionField` of its
  details; `NotesField`), `ReadItem` (the item read through the configuration its link names; with the text read,
  for `CheckFresh`), `ReadList` and `ReadConfig`, `NewItemFile` (a new item's file from the window's document),
  `StarterConfig` (the configuration a list without one gets, from what its items hold, AF-11.1), `NameOf`,
  `RefusedListName` (the part a list's and a smart list's name share: `NoListName`, `ListNameCharacters`,
  `ListNameTaken`) and `RefusedNewListName` (a list's name, new or renamed: those words, then `ArchiveNameRefused`),
  `AllItems` (the Archive left out), `ArchiveFolder`, `IsArchive`, `ListName`, `LinkTo`, `LinkByTitle` (a link typed
  as the other item's title, in the item's form and Set fields; `NoItemCalled`, `SeveralCalled`) and `Resolve` (IA-D3), `ArchiveOfList` (a list's own folder under the Archive, named by the list's folder name as
  `tools/item.ps1 archive` names it) and `ArchiveParts` (Delete of an item, IA-D4: a copy of the list's `list.json`
  written there first when it has none, without `keep history`, a starter for a list without one, the folder made by
  that write so an undo takes it away; then the move to a free name and the links after it). An `ItemFile` holds the file's own values (`Flat`), its `Config`, the `Document` the window
  shows (the Title, then the configuration's fields with the item's values), what is `Kept` (`KeptLine`),
  `ConfigProblem` (why it is shown as plain text and cannot be changed, AF-13.4) and `TextWith`, the file after a
  change to the document: every write of an item goes through it, so that only what changed is written. `FileStem`
  and `FreePath` (IA-4.5) are `AxKit.Core/ItemFiles`, shared with the reports list.
  A `.json` file that does not read as an item is in `FolderLevel.Unreadable` (TK-4.6), not in the count of
  files not shown; `ReadAll` gives a top folder's items and those files in one reading, `UnreadableRow` and
  `UnreadableSummary` are the two sentences.
- The changes on disk and their undo (`Changes`, `Step`, `FileChange`, and the stack `StepHistory`, IA-5.4) are `AxKit.Core`'s, shared with axTemplate's browser; this project and the window use them from there.
- `ListOrder` (SPEC.md TK-4.9, TK-4.10): a list's own order, the configuration's `order` (the items'
  file names without ".json") and `new items` (`top` or `bottom`): `Of`, `NewAtTop`, `Arrange` (named items in the
  order, the others by name after, or before for top), `Renamed`, `Added`, `WithOrder`, `WithNewItems`. The moves
  themselves are the item window's (bundle AX-8.18: `AxKit.Core/ListMove`, whose `Among` keeps
  hidden done tasks in place). `ItemFolder.Read` arranges by it. Tested in `ListOrderTests`.
- `ItemHistory` with `Entry` (SPEC.md TK-4.11): a list's history of changes, kept only when its
  configuration's `keep history` is true (`On`, `With`), in `history.jsonl` beside list.json: `Lines` (a step's
  parts as lines, per list folder: a field changed with from and to, made, removed, moved to or from another list;
  only item files), `Undone` (an undo's parts as the change it makes), `Of` (one item's lines newest first, followed
  back through its Title's changes) and `Said`; `ClearStep` (the step that removes the history file, null without one,
  throwing for a file that does not read or a folder of its name) and `RemoveUnread` (such a file removed with no step;
  the question's words `ClearQuestion`, `ClearText`, `ClearUnreadText`, and `Cleared`, `ClearedForGood`, `NotCleared`,
  `NothingToClear`, `ClearOutsideList`, bundle AX-5.12); `ListNamed` gives "Archive" for a folder of the Archive (the top
  one or a list's own under it), which the window passes to `Lines` as its `listName`. Tested in `ItemHistoryTests`.
- `Links` (IA-D3): `AfterMove` (the writes that keep every link pointing where it did when a file or a folder moves,
  both the links to it and the links it holds), `Spoken` ("missing: name"), `Remap`.
- The item's form rules, `ItemFormRules`, are `AxKit.Core`'s, shared with axTemplate's form (`src/AxKit.Core/notes/text-and-editors.md`).
- The actions of a list, pure (docs/axTask/forms-framework.md sections 3 to 7; the window's side is
  `TaskForm.Actions.cs`). `ActionProgram.Find`: the program a `run` action names, found on the search path or by a
  full path, never in the list's own folder, never off this computer, a program file only.
  `ListActions` with `ConfiguredAction` and `ActionField`: `Read` gives the entries of a configuration's `"actions"`
  in the file's order, each with its kind (`set`, `move`, `open`, `run`, `terminal`), its key of the eighteen
  (`ParseKey`, `KeyText`; a second action of a key gets `KeyProblem` and still runs from the menu), its form's fields,
  and `NotUnderstood`, why it is never run (a kind not known, a member of the wrong type, a program or a folder with
  a placeholder, a hidden field named outside the input); `Described` is the one sentence of what it does, `Label`
  the menu's words, `MarkText` what an acceptance is for (the list's folder and the whole action as the file
  holds it), `WordsByMark` the names About, Licence says for the accepted actions of an open list ("the action X of the list Y"), by the same `Mark`, kept nowhere. `ActionValues` with `ActionContext`, `FilledRun` and `FilledTerminal`: the names in braces (`Names`,
  `IsFixed`), `Fill`, and `Run`, `Terminal` and `Set`, which fill an action for an item. A value fills the one text it
  stands in and that text stays one argument; nothing here joins or splits a command line; a line break in an
  argument refuses the action. The terminal's command line is quoted by `AxKit.Core/ShellQuote`. Tested in
  `ListActionsTests`.
- `ManyItems` (TK-4.7, bundle AX-8.16): a command on several selected items, pure: `DoneNow` (Ctrl+Enter
  on several tasks marks them done while any is not, not done only when every one is), `DoneSaid` ("Done: 2 tasks. 1
  was done already. 1 selected item is not a task."), `Items` ("3 items"). The marks themselves and their words are
  the bundle's, `AxKit.Core/Marks`. Tested in `ManyItemsTests`.
- `ManyFields` (TK-4.7a): Set fields and Clear fields on several items: `Controls` (the list's fields but
  the Title, each starting as "leave": an empty box, `Leave` before a choice's options, a check as Leave, Checked,
  Not checked), `Set` (what was filled in, by field title, parsed as the item's form parses it; the first refusal
  with its control), `Clearable` and `Cleared` (a check unchecked, anything else an empty text). Tested in
  `ManyFieldsTests`.
- `TitleWords` (TK-4.3c): a date and a !priority at the end of a new item's title, read from the end, each kind once, taken only when the list has Due (a date or date and time) or Priority (a choice) and the word names a value, never emptying the title; `Read` gives the title left, the values by field and `Said` (", due 26 November, priority High"). `TaskForm.AddItem` uses it. Tested in `TitleWordsTests`.
- `TaskWords`: the sentences axTask says or shows in two or more places, each once; the window and this project call them and never type the words again. Constants for fixed words: the refusals `MoveToAnItemFirst`, `OpenWhereItLivesFirst`, `MovedInAListOfYours`, `ConfigurationDoesNotRead`, `NoFieldsButTheTitle`; a field's name that is also what its empty field is refused with, `TypeItemTitle`, `TypeListName` (`ItemFolder.NoListName` is it), `TypeWordToFind`, `TypeCurrentPassphrase`, `TypeNewPassphrase`; the headings of the question before an action runs, `ReadThisFirst`, `TheAction`. Functions for a sentence with a name in it: `DetailsOf`, `FilesNotShown`, `ApprovalKeyNotRead`, `TypePassphraseTo`, `CannotBeFilled`, `StillRunning`, `InTheFile`, `InTheFolder`, `NotAListOfTexts`. A sentence written once stays where it is said; a menu's label and a key's name stay in the menus and in `AxTaskKeys`, where the command inventory and `CommandMarkTests` read them as text. No test class of its own: `ListActionsTests` holds `InTheFolder` and `NotAListOfTexts` by their words, the window scripts of axTask the spoken ones they reach.
- `DueItems` (TK-4.12): the target dates, pure: `IsDue` (not done, Due today or before; nothing else compared), `Said` ("2 items are due"), `ByDue` (the places in date order, those without a date last, stable), `RaisedPriority` (one option up in the Priority choice, the last for none, null at the first or without the choice), `Answers` with `RaiseAnswer`, `MoveAnswer`, `LeaveAnswer`, `DaysSaid` and `Question`; `Said` counts the items late on the timeline after the due ones. Tested in `DueItemsTests`.
- `Timeline` with `TimelineItem`, `TimelinePlace`, `TimelineEntry` and `TimelineSettings` (TK-4.13): the time estimates, pure. `Lay` (the items end to end from today over a plain sequence of the hours of work of each day, each its `Estimate` or none and counted; `Before`, `Through`, `WithoutEstimateBefore`, `Expected`, `DaysToSpare`, `Late`), `HoursOfDays` (that sequence from the list's two settings, endless, null without hours), `OrderOfWork` and `PriorityRank` (Priority, then the order given), `EstimateOf`, `HasEstimate`, `Of` (a list's open items in the order of work, laid), the settings (`SettingsOf` from the list's details `hours a day` and `days worked`, `HoursRefusal`, `ParseDays`, `DaysText`, `IsSetting`, `DetailOfTitle`, `SettingValue`) and the words (`HoursSaid`, `SpareSaid`, `DueSentence`, `LineEnd`, `Detail`, `LateSaid`). No other number takes part. `tools/item.ps1 timeline` lays the priorities list by the same rules in its own words; `ItemScriptTests` holds the two to one result. Tested in `TimelineTests`.
- `ListKinds` with `ListKind` (TK-4.1b): the kinds of list that ship with axKit, each a `list.json` in the folder `ListKinds` beside it, embedded by `AxTask.Core.csproj` as `ListKinds.<name>.json` and named after its file (data, not code: a new kind is a new file; the first, Responsibilities with dates); `All`, by name.
- `ListTemplates` with `ListTemplate` (TK-4.1b): the templates of a list. `Choices` is the one place they come from (`Simple`, the usual fields, then each kind); a kind of template added later joins there, and the two places that use them take it unchanged: a person's own list saved as a template and the item templates of the then-action that makes a new item (SPEC.md TK-4.1b) are the ones named, none built. `Named`, `NameOf` (the `"template"` detail), `Applied` (the template's item fields, actions and timeline settings in place of the list's, the rest kept, its name recorded; no item file touched), `NewList` (a new list's configuration with its section), `AppliedSaid` ("Template Responsibilities with dates: 6 fields, 3 actions"), `MadeSaid`, `SaidAfter` (the hours' sentence of TK-4.13, for a template other than the simple list), and New list from a template's form (`FormDocument`, `FromForm`; `NameField`, `TemplateField`). Tested in `ListTemplatesTests`: the choices and the form, every kind reads whole and its actions set only its fields and work on a new item, a template applied keeps the rest of the list and the items' values, the timeline runs on a list of the kind.
- `TaskRules` (TK-4): Done, Start and Due, `HasDue` (a Due date or date and time: Sort by, Due date), `DefaultTemplate` (with Estimate; the simple list's fields, `ListTemplates.Simple`), `TemplateOf` (the fields of a list's configuration),
  `IsTask`, `IsDone`, `WithDone` (Done set through `ItemChange`), `WithCreated`, `NewItem` (a new item with its list's fields and its Created, what Ctrl+N and Add a task from anywhere both make, TK-10.3), `Due`, `Summary`, `TemplateWithDone` (a checklist or a plain list is the configuration's
  alone, AF-13.3: no item's file is touched), `FieldsChangeRefused` (what a change of the fields says while "item
  fields" is no list, AF-11.7), `DoneIndex`.
- `SmartList` (TK-5): All tasks and the `.filter.json` files: `InFolder`, `Read` (a file not understood is a smart
  list that shows nothing, with `NotUnderstood`), `Items` (of one top folder, or of `GatheredItem`s from several, each
  matched against its own top, TK-5.6), `Count`, `Matches`, `NewFileText`; its `order` keys are `OrderKey` (a name, or `field` with `by` options or text and `descending`; a choice by its options' order).
  The built-in lists have no `Path` (`BuiltIn`, `Key` "smart:" and the name, `Described` for the detail pane) and a
  rule of their own after the conditions: `AllTasks`, `DateLists` (`Overdue`, `DueToday`, `DueInSevenDays`,
  `NoDueDate`, TK-5.4), and `Tagged(token)` for a tag (TK-5.5); `Grouped` (the user's smart lists by a shared first word, TK-5.2a). Tested in `SmartListTests`.
- `Tags` (TK-5.5, TK-D18): the tags of a text, any symbol after white space before a letter, the prose and
  Markdown symbols `Excluded` (`IsSymbol`, `In`, `Has`), an item's words (`TextOf`: Title and text fields), the tags of
  the tasks not done by symbol, @ and # first (`InTasks`), and a symbol's spoken name from a small table (`Spoken`, "@
  at sign", the code point otherwise). Tested in `SmartListTests`.
- `OutsideChanges` with `LookKind`, `LookScope`, `LookPicture` and `LookDifference` (SPEC.md TK-4.5d): the level read again as the window comes to the front, pure. `Take` (a picture of what a level is read from: a list's files and folders, its history and hidden entries left out; a top folder's files but a `list.json`, each folder in it as a list and the Archive's archived lists; the search's files; each file by name with its write time, a folder by name alone; null when the folder cannot be read to the end, so that a fault of reading is never every file removed), `Compare` (by name: not there before is new, another write time changed, gone removed; a rename is one of each) and `Said` ("List changed, 2 new, 1 changed, 1 removed", a part of zero left out; null for none). It holds what `TaskForm.ReadLevel` reads and no more: a new kind of file a level reads joins `Take` in the same change. `ItemFolder.Hidden` is the one rule of what is never read. Tested in `OutsideChangesTests`.
- `TaskSettings`: the top folder, the list open last, the row each list was left on (`RowsLeftOn` of `RowLeftOn`, the list's full path and the item's file name, the list left last first, at most `RowsKept`; `RowOf`, `RememberRow`; a row that is no plain file name or a list that is no full path dropped by `Sanitize`; TK-4.5c), whether done tasks are hidden, the project folders (`ProjectFolders`, `RefusedProjectFolder`, `ProjectFolderOf`; full paths once, TK-7b.1), the list the last task from anywhere went to (`QuickAddList`, a folder's name, dropped by `Sanitize` when it is no plain file name; TK-10.2). The actions of a list the user accepted are not here (TK-7a.3, AF-7.2): each is an agreement in the bundle's consent file (bundle AX-11.5a) through `ListActions.Accepted` and `ListActions.Accept` (`ListActions.Mark` of `MarkText`, a SHA-256, as the agreement's mark and its first 8 letters in the target, so that nothing of a list is readable from the file); `Sanitize` retires an older file's `acceptedActionKeys`, which accepts nothing.
- `Projects` with `TaskProject` (its `Root`, the project folder it was found under, TK-7b.3), `GatheredItem` (an item with its top and its place's name; `Where`, "Home" or "alpha / Home", TK-5.6) and `SearchHit` (TK-7b): `Find` (the folders of lists under the project folders, four folders down, hidden folders and `.git`, `node_modules`, `bin`, `obj` skipped, the top folder left out, names told apart by the folder above), `Gather` (every item of each place, the Archive left out), `GatherOne` (one file read again as a project's item, or null), `Inside`, `Words`, `Matches` (every word in the Title or a text field, case not minded) and `Search` (over places, or over items already gathered). Read-only; the window calls them off the UI thread. Tested in `ProjectsTests`.
- `TaskTools` with `ReachableList` (TK-8, docs/axKit/mcp.md MC-8): the pure half of axTask's part of axKit Tools: `Lists` (the top folder's lists by name, then each project's as "project / list"), `Find` (a list by its name, its own name when unique, or its full path when reached; a path elsewhere refused), `ItemOf` (an item as JSON: the fields its list's configuration names, a password or user name field "protected"), `NewItem` (`ItemDocument.NewItem` with the list's fields, then each typed value through `FieldTypes.Parse`; a field the list does not have is refused with the fields it has, since its value would be kept and shown to no one, AF-11.3; link, password, user name refused). Tested in `TaskToolsTests`.
- `QuickTask` (TK-10): the pure half of Add a task from anywhere: the first form's document (`Document`: Title, List of one answer starting on `StartList`, Start and Due, the same controls whatever the lists, TK-10.5), `ListOf`, and `Item`, the task the form makes (`TaskRules.NewItem`, then each date through `ItemChange.SetFile`; an empty title, a date for a field the list lacks and a value its field refuses each refused with the field to go back to); its words (`FormTitle`, `WindowTitle`, `NoTitle`, `NoField`, `Said`, `NoLists`, `ReadFailed`). Tested in `QuickTaskTests`, the item compared with the one Ctrl+N makes from the same title and date.
- `ActionKeys` (docs/axKit/reports.md RP-8, TK-7a): what a list's actions (`ListActions`) share with the action
  keys they grew from: `ApplySet` (fields set
  through `AxKit.Core/ItemChange`, a missing one added with the value's type, a value its field does not take
  refusing the whole set; forms-framework.md AF-15) and `SpokenSet` ("Kind: Bug, Done: done"); `OpenRefusal`, which keeps an
  `open` of axChatCloud or axTerminal off a folder that is not on a drive of this computer (security rule SR-66). The mark of a Ctrl+digit key accepted before 2026-11-21 went with the settings' seal on
  2026-12-02: such a key asks once more. The acceptances
  of a whole action are agreements in the consent file (`ListActions.Accepted`, `ListActions.Accept`, AF-7.2,
  bundle AX-11.5a). Tested in `ActionKeysTests`. axTask is local only (RP-7, TK-7a.2): a `"github"` member in a `list.json` is kept as any member axTask does
  not know and means nothing.

- `Approvals` with `ApprovalEntry`, `ApprovalPublicKey` and `ApprovalException`, and `OutsideReports`
  (docs/axKit/outside-reports.md sections 5 and 6): the maintainer's signed approval of an outside report.
  `Approvals.Text` is the approval text of OR-5.3 (each field a line, the review as its SHA-256), `MakeKey` the key
  file (RSA 3072, the private half under AES-GCM with a key from the passphrase by PBKDF2, the public half as
  associated data), `Sign`, `Verify` (never throws), `ChangeText` for a change of key, `PinnedText` and `ReadPinned`
  for `docs/axKit/approval-key.pub`. `OutsideReports` is the list's side: `IsList`, `KeyFileOf`, `Field`, `EntryOf`,
  `Refusal` (with `Unheard`: an entry holding a character a screen reader does not speak is not signed, OR-5.6),
  `NoticeText`, `Signed`. All of them read the entry's own file (`FlatItem`), never the item as the list's
  configuration shows it: what an approval signs must not depend on which fields a configuration names.
  `tools/approvals.ps1` makes the same text and verifies in Windows PowerShell:
  a change to `Text` is a change to that script too, and `ApprovalScriptTests` fails when the two part. Tested in
  `ApprovalsTests` and `ApprovalScriptTests`.

## Gotchas

- `TextDocument.Read` gives CRLF text whatever the file holds, and `ToText` writes CRLF, so the text kept for the
  freshness check compares equal after a round trip.
- `NaturalOrder` is `StrCmpLogicalW`: the tests run on Windows only, as the whole bundle does.

- `ItemFolder.ConfigurationFile` is the file an item's `"schema"` names: its own folder's file wherever the folder is (a share too), a link out of the folder only on this computer (`Resolve` keeps the rule for links between items). `ItemFolder.Read` skips `history.jsonl` as it skips `list.json`. `ItemHistory.Lines` names a moved item by its Title (a write of the same step, or the `titleAt` reader the window passes). `OutsideReports.WriteKey` writes a new approval key whole or not at all (the change's line removed and the public half put back when a write fails). The readers of JSON here go through `AxKit.Core/JsonText`.
