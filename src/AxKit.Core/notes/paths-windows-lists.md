# AxKit.Core notes: Paths, windows and lists

- `KeptFiles`: axHelp's screenshots keep the newest `PicturesKept` (20): `KeepNewest(folder, pattern, keep, accepts)` deletes the older ones directly in the folder, a failed delete skipped (HE-3.2); a shared writer for `DataMapTests`, its caller names the place (`screenshots`). The clipboard's pictures (AP-7.2 item 4, name `clipboard-yyyyMMdd-HHmmss.png` alone) live as long as the window that read them: `HoldPicture` opens the file for reading sharing reading alone, `ReleasePictures` closes the handles and deletes the files as the window closes (a failed delete: one log line of the kind of failure, never the path), `DeleteLeftPictures(folder)` at a window's start (on a task) deletes every such file, and a file a living window holds refuses by Windows' sharing rule and stays; `IsClipboardPicturePath` says whether a path is one. Every delete asks `ToolDoor.SkipsOwnFile` with the folder (a closed list in `ToolDoorTests`): in a run through axKit Tools the user was not asked about nothing is deleted, without a word. The clipboard's members carry their own `Data written, clipboard-picture:` comments.
- `AppPaths`' two folders of AppData (the rest of `AppPaths` is in `notes/bundle.md`, which is at its size limit):
  `SettingsFolder` and `LocalFolder`, each a test run's own in a run, and the members built on them, with
  `RecordingsFolder` (a console window's recordings) and `StoreFirstStartFile` (`StoreFirstStart`'s marker) in the
  local folder. The bundle's settings files are still written out in full from Windows' folder, since `CasesTests`
  finds them by that form. `AppPathsSourceTests` refuses a path under axKit's folders of AppData built anywhere else in
  `src`, which would be the user's own in a test run; `AppPathsTests` holds each path to the file it always was.
- `LocalPaths` (AX-9.4, AX-9.5): whether a path is on a drive of this computer, where asking whether it
  exists answers at once, and `ExistsQuickly`, which asks of a local path only, since a share can take the network's
  timeout, which no menu may wait for. `AtStart` (AX-9.5a) is the path a window remembered, to
  start on: asked about only on a drive of this computer, and `NotOpenedAtStart`, the sentence for one that is
  not; `LocalPathsTests` reads the sources for a remembered path asked about another way.
- `FileSize`: a size as people say it,
  "512 bytes", "12 KB", "1.2 MB", "3.5 GB".
- `PathName` (AX-9.5): `Of`, the name of a path for a title, a label or an announcement, the last part or the drive's
  root itself.
- `RecentPaths` (AX-9.5): what every settings class does to its recent-path list, `Remember` (the newest first, once
  whatever the case, ten at most) and `Sanitize` after loading, which keeps whole paths only (`IsWhole`:
  an entry is handed to an app as an argument and must never read as an option); the list property stays in each
  class so that its file keeps its shape. `Kept` is the rule of the recent lists' switch (AX-5.12: off at first, an
  existing user's lists kept on; the switch is `BundleSettings.KeepRecentLists`, read by `BundleSettings.KeepsRecentLists`)
  and `Remember` with `kept` adds only while it is on. Each settings class's own remember without `kept` is a plain
  list: each window's own call reads the switch (`BundleSettings.KeepsRecentLists`) and passes it as `kept`, or makes
  no change of the list while it is off (the last folder alone where it keeps one); `RecentPathsTests` reads the
  windows for a remembering without it. `CountIn`,
  `Clear` and `ClearAll` are Options, Clear recent files and folders: the members of `ListMembers` counted and
  emptied in every app's settings file (a former name's too), the file's other members kept, and Recently closed
  emptied with them (`RecentlyClosed.Clear`); its words are here (`ClearQuestion`, `ClearText`, `ClearedSaid`).
- `RecentlyClosed` (AX-9.4): the bundle's list of the last ten files and folders the windows held when they closed or
  swapped them, in `%APPDATA%\AxKit\recently-closed.json` through `SettingsFile`: `Remember` from a window (through the window base's `KeepClosed` alone, which leaves out a place the user's own hands did not name, docs/axKit/mcp.md MC-7.0), `Load` for
  the menu (entries whose path still exists), `Title` as a window's title is made, "notes.md, axDown, C:\notes\notes.md" (`AxKitWindows.Title`, AX-9.6). Besides:
  `Keeps`, the entries the list holds (an app's name, and a whole path or none), applied by `Read` and by
  `Remember`; `PathKept`, the path a closing window gives, none for a sensitive app (MC-4.6), whose entry is the app
  alone and reopens it as its own start does, applied again to every entry read from the file, so that a path the
  file holds for a sensitive app is never shown and is gone at the next write; and one writer at a time, `Remember` one `SettingsFile.Change` of the file (its mutex, given up after
  `SettingsFile.MutexWaitMilliseconds` with a line in the log and nothing written, never a hang). `Remember` from a
  window writes only while the recent lists' switch is on (AX-5.12; the four-argument `Remember` with `kept`), and
  `Clear` empties the list. Never write the file another way.
- `SeenWindow` with `ScreenArea` (docs/axHelp/SPEC.md HE-3.1a): a window of axKit's as axHelp's screenshot judges it,
  its titles, its command line and its rectangle; here because `AxKit.Forms/WindowOwner.InPicture` makes it and
  `AxHelp.Core/ScreenshotWindow` judges it, and neither project sees the other.
- `SensitiveWindow` (AX-11.13): `AppOf`, the sensitive app a `SeenWindow` belongs to and whether its app is told at
  all, from its titles and its command line; the one judgement of axHelp's screenshot (HE-3.1a) and of axTemplate's
  keys that take the text in hand (docs/axTemplate/SPEC.md TP-4.9), here on that second use.
- `AxKitWindows` (AX-9): the window lists of the axKit menu from the windows `AxKit.Forms.WindowMenu` reads off the system
  in Z order, which is recency: `Title`, every window's title by one rule (AX-9.6, the maintainer's word of
  2026-11-26: what is open, an `Opened` with its name and path, then the app's name alone, then the path, ", "
  between; the app's name alone for nothing), `KeptTitle`, the title as a record, an AI's prompt or a report keeps it
  (a sensitive app's window by its app's name alone, MC-4.6), `AppOf`, the app read back off a title (the last part that is
  an app's name before the path), Open windows without the current window, each app's windows with it, and the item labels
  with the number as the mnemonic and a full stop as a pause ("&1. notes.md, axDown, C:\notes\notes.md"; the apps'
  recent lists use the same `Label`); past the 35th, the number without a mnemonic ("36. notes.md"), so that the
  recent actions write every entry by its number, never by its name.
- `MenuText` (AX-6.4, AX-10.2): `Plain`, a menu item's or a button's text as spoken or searched, the mnemonic marker
  and the trailing dots gone; the palette's names, the notices' key line and the Speech menu choices read it.
  `CheckSaid`: what a check item says after it was chosen where no menu shows it, "Word wrap, checked",
  the one place for the words, the palette's and the automation channel's choose included.
  `Selected`: the first line of an item window's Context while rows are selected, "3 selected entries", "1 selected
  entry", by the app's noun (AX-8.16).
- `SaidTogether` (AX-7.3): `Sentence`, several
  announcements as one, joined by a full stop and a space; a piece another follows loses its own trailing full stops,
  the last arrives as given, so a command's words after "Claude ran ..." end as they do by its key (MC-7.5).
- `Palette` and `PaletteEntry` (AX-10): the command palette's lines: `Text` (a command's name with its menu path and
  key), `Find` (the matches for a typed text through `TextMatch`), `Spoken` ("Save as, File, Ctrl+Shift+S, 1 of 3")
  and `NoMatch`; `WithNothingTyped`: the list with nothing typed, the F1 text's lines (read, `IsCommand` false), `CommandsLine`, the commands and the keys alone.
- `KeyChord` (docs/axKit/user-workflows.md WF-2.2): the one chord vocabulary, the names a key press is
  written with, each with its virtual key code: a letter or a digit by itself, enter, escape (also esc), tab, space,
  backspace, delete, insert, the arrows, home, end, pageup, pagedown, plus, minus, period, comma, apps, f1 to f12,
  slash, semicolon, apostrophe, and add and subtract for the numeric keypad's plus and minus. `Code` (a name's code, in any case,
  null for none), `Name` (a code's first name), `Text` (a chord, the modifiers in the order ctrl, shift, alt and the
  key, in lower case: "ctrl+shift+w"; empty for a code without a name), `Normal` (a press put in that order, as given
  when a part is unknown) and `IsCommandChord` (it carries ctrl or alt, or its key is a function key). The automation
  channel's keys step reads a key's code here and the window writes its commands' keys with it
  (`AxKit.Forms/BundleKeys.Chord`); the names and codes are pinned by `KeyChordTests`. A new name is added to the table `Named` with its code, and `KeyTests` fails when
  a key table holds a key without one.
- `KeyHold` (docs/axKit/SPEC.md AX-6.4; in `AxKit.Core` so that it is tested with a clock): the hold on
  the answering keys of a question or a notice that arrived by itself, and the one place its rule is written. `Start`
  (the clock's now, and how long; one second, `DefaultMs`, unless said) only ever moves the end later, `Holding` asks;
  there is no way to end a hold early, and `KeyHoldTests` fails on a new public member, since this hold is the one
  thing between a doubled Enter and a yes the user never heard once every question starts on its confirming answer (but the update notice, which starts on Later, AX-3.1, the maintainer's decision of 2026-12-22, and a form of a first start, which never starts on yes, `docs/axKit/plan.md`, phase 2, 11).
  The question area's and the notices' use of it is `AxKit.Forms`' (`notes/console.md`, "The hold"): one hold for each
  control of the area, nothing inherited, with the two rules beside it (a repeat never answers, a held key is heard).
  Its summary's rules 3 and 4: the hold counts again from when the focus
  arrives, and it is asked where an answer is taken, not only where a key is read.
- `AnswerCharge` with `EnterStep` (AX-6.4, "In a list that arrived by itself, Enter answers at the second press"; the
  maintainer's decision of 2026-12-20): the second Enter, pure. `Enter(repeat)` says what an Enter the hold let
  through does: a repeat nothing; with no charge it charges (`Charges`); charged and the key not let go since,
  nothing, so that a held Enter never counts; charged and let go, the charge is spent and it answers (`Answers`).
  `LetGo` notes Enter's key up only while charged; `Lose` spends a charge and says whether one was held (for the
  sound of its loss); `Spend` takes it in silence, for an answer given another way. No time is part of it.
  Escape the same way since 2026-12-24 (`EscapeStep`, "Escape leaves at the second press"): `Escape(repeat)` charges
  leaving (`LeavingCharged`) and the next press, let go between (`LetGoOfEscape`), leaves (`Leaves`); the two charges
  exclude each other, a plain Enter on a charged leaving and a plain Escape on a charged answer only losing it
  (`LosesCharge`), and each key's let-go counts for its own charge alone. `Leaving` names what a list's Escape does,
  and `Words` the words the first Escape says after "Escape again leaves: " (first drafts).
  `AxKit.Forms/ControlArea` holds one per list (`notes/console.md` of the Forms). `AnswerChargeTests`.
- `KeyRun` (AX-7.14): whether keys came as a quick run, two or more no more than `GapMs` (200 ms) apart by their
  message times, read across the clock's wrap; `Ran` until `Over`, after which the next key starts afresh. One
  number is the gap and the pause that ends the run; `PauseHeld` says whether a pause was found over later than
  the gap and `KeyWait.FreeMs`, so that the window was not free to count it and counts it once more.
  `AxKit.Forms/RestingRow` says the resting row after one.
  `KeyRunTests`.
- `HeldKeyRun` (AX-6.4, "A repeat never answers"; until 2026-12-22 the run of Enter alone):
  whether a key-down of Enter, Backspace or Delete is the same key still held, the one rule: a key-down of the same
  key within the larger of a second (`KeyHold.DefaultMs`) and Windows' repeat delay with `MarginMs` (100 ms, with its
  measurement) of that key's last key-down or key-up (`Within`, `WindowMs`; `RepeatDelayMs` reads Windows' setting 0 to 3; the message times read across their
  wrap), with no other key between (`Down`, `Up`; `OtherKey` ends the run: another key or a character the key does
  not type, `Types`, `TypedByKey`). `Judged` says which keys are judged with which modifiers (Enter without Ctrl or
  Alt, Backspace and Delete without Alt), `IsRunKey` which make a run. In a text NVDA re-sends a held key as fresh
  presses and releases without bit 30, and cancels its own speech at each. A repeat of Enter taken in silence is noted (`Taken`, `Waiting`), and once the key is
  let go (`AfterMs`, 250 ms after the last one) `Ended` says what the window does (`AfterHeldEnter`: say again the
  words the repeats cut off, nothing when its words came after them, a notice's text or the refused sound when it
  said nothing since the run began). `AxKit.Forms/AnswerKeys` feeds it from the thread's first message filter and
  asks it in `IsRepeat`, `RepeatTaken` and `HeldEnterEnded`, and for the notices' hold until the keys are let go in
  `UpMayBeResent` and `LetGoAfterMs`; `HeldEnterTests`.
- `CommandListing` (WF-2.3 to WF-2.5, section 5.2): a window's commands as data. `Rows` makes them from
  the menu bar's entries (`MenuCommand`) and every command of the window's list that has a key (`KeyCommand`, with
  whether its key acts now and whether it is a key with no menu item): the menu rows in menu order, then the keys with
  no menu item folded by label, without regard to case (a menu row of that label with the same chord takes the key in,
  else the first row of that label gains the chord in `Also`; keys of one label with no menu row are one row, the
  first its key), and for each row `Now`, the first of its chords that would run it at this moment (a menu row's chord
  acts when no command has it or one that has it acts; a row of keys alone has a chord only when the first command
  acting on it carries the row's label). A row's `ai` is the item's own answer (`CommandPalette.ForAxKitTools`), the
  same for a sensitive app, whose window's door decides at run time (mcp.md MC-4.6). `Write` gives
  the one line the automation channel answers `commands data` with (`WindowCommands`, its rows `ListedCommand`) and
  `Read` reads it back, null for any answer that is no listing (the palette's lines, an error, a JSON string). The
  window side is `AxKit.Forms/AxKitForm.Commands.cs`. The catalogue (mcp.md MC-7.0): a row's `Text` (the text its
  field takes, `TextTaken`: path, name, free), `Withheld` (why axKit Tools may not run it, `WithheldReason`, empty
  where `Ai` is true; a key alone is `KeyAlone`) and `KeyKind` (what a key alone does, `KeyKind`: moves, reads,
  acts), written as `CommandCatalogue.Id` gives them and only where they hold a word. Beside them `Choice` (the API's
  contract, docs/axKit/app-kit.md AK-2.7): a menu item that is one of named values (`CommandPalette.IsChoice`: a check
  item that flips, one declared `CommandPalette.AsChoice`, or one of `ChoiceItems`), written `"choice": true` only
  where it is true, and `Moves`, a menu item that moves the caret or the row (`CommandPalette.Moves`), written
  `"moves": true` only where it is true; a key alone is never either, its kind says what it does.
- `KeyKind`, `TextTaken`, `WithheldReason` and `CommandCatalogue` (mcp.md MC-7.0, *The catalogue*): closed lists, data
  alone, which nothing decides by. `WithheldReason` holds the reasons the code gave on 2026-12-20, each member's
  summary its words (`tools/withheld.ps1` prints them); a new reason is a member with its summary.
  `CommandMarkTests` holds every withholding to a member and every member to a use.
- `TextMatch` (AX-10.3): whether a name holds every word of a typed text, case and accents folded away (`Fold`,
  `Words`), and its `Rank` by the first word (the name starts with it, a word does, anywhere), null when a word is
  missing.
- `TypeAhead` (docs/axFile/SPEC.md AF-3.6): where letters typed in a list
  jump, File Explorer's way: the prefix from the item in hand round the end, a run of one letter cycling from the next
  item.
- `ListRowLook`, with `RowLook` (docs/axKit/SPEC.md AX-7.7a): the look of a list's row, the current one filled with
  the keyboard in the list and outlined alone without it, every other plain; the outline's thickness an eighth of the
  row's height, one pixel at the least. The marks of several selected rows never enter it. The window's side is
  `AxKit.Forms/RowOutline`. Tested in `ListRowLookTests`.
- `ListEdgeKey`, with `ListEdgeStep` (docs/axKit/SPEC.md AX-8.6, AX-8.18 rule 1): what a plain key that reached a
  list itself does at its edge: Up or Home on the first row and Down or End on the last the sound and the row, the
  four in an empty list the sound alone, and Left or Right, which go through no items (the maintainer's word of
  2026-12-22), taken with the sound alone; any key with Shift, Ctrl or Alt nothing. The window's side is
  `AxKit.Forms/ListEdge`. Tested in `ListEdgeKeyTests`.
- `NaturalOrder`: `StrCmpLogicalW` of shlwapi as an `IComparer<string>`, File Explorer's order of names (2 before 10).
- `Marks`, with `MarkChange` and `MarkRow` (docs/axKit/SPEC.md AX-8.16): the selection of a list as a set of marks on the rows it shows, and the Shift range being made. One
  method per key of `AxKit.Forms/SelectionKeys` (`Toggle`, `All`, `None`, `ToHere`, `Extend`; `Keep` for a list made
  again, `Clear` for another level), each over the shown rows (a
  `MarkRow`: the key its mark is kept by, its name, and whether it can be selected at all, a heading cannot and is
  passed over by the keys that select many) and returning a `MarkChange`: the rows whose mark flipped and the words
  said. The words of a selection ("Selected, 3 selected", "None
  selected") are made here and nowhere else. `Items` is "1 item", "3 items". The window's side is
  `AxKit.Forms/ListSelection`.
- `ListMove`, with `MoveRow`, `ListMoveKind` and `ListMoved` (docs/axKit/SPEC.md AX-8.18, "The unit and its parent"): the moves of a list of the item window, pure. `Of` gives the rows' keys after a move (an item one place or to its section's top or bottom, never past a heading; a section, its heading with its rows, past the one before or after or first or last; the rows before the first heading belong to none and stay first), where the selected row is now, what moved and the one sentence ("Moved up: Fix the tap, 3 of 12 in Work", "Section moved up: Home, 1 of 2"); null where nothing is passed; `Refused` the words where the move cannot be asked (on a heading, no sections); `SectionEdge` the first or last item of the section, for Ctrl+Page Up and Down, past the rows that cannot move (`MoveRow.CanMove`) wherever a sort put them, and from such a row no step the other way; `Among` the whole order after a move among the rows shown (axTask's hidden done tasks, a filter); given the headings, a section's move carries its hidden rows with it and goes in front of the next heading; no caller passes headings yet. The window's side is `AxKit.Forms/ItemForm.Order.cs`. Tested in `ListMoveTests`.
- `ListArrange`, with `ArrangeRow` (docs/axKit/framework.md FW-4.10a; for every navigator): the filter and the sort of a navigator's list, as positions in the rows given (an `ArrangeRow`: its name, whether it is a list one goes into, whether it is a heading). `ByName` (Windows' natural order, lists first, a heading left in its place and the rows under it ordered among themselves), `Filter` (the names that contain a text in any case; a heading stays while a row under it passes, its own name not looked at), `Name` (the list's name under a filter, "Home, 4 items, filter tap, 1 shown") and `NoMatch` ("No names contain chap"). The window's side is `AxKit.Forms/ItemForm.Arrange.cs`.
- `ListPatch`, with `ListPatchPlan` (docs/axKit/SPEC.md AX-7.3): a list changed in place from the keys of its lines before and after, compared ignoring case: the indexes to remove, highest first, then for each new line whether it is inserted; null where a key is there twice or the keys that stay change their order. The window's side is `AxKit.Forms/AxKitList.Patch`, used by the item window's `Refill`. Tested in `ListPatchTests`.
- `Accents`: the accented letters of Latin-1 and Latin Extended-A taken apart (`Split`), put together
  (`Compose`) and stripped (`Strip`) from tables of their own, because the executable runs with invariant
  globalization, where `string.Normalize` returns its input; `TextMatch.Fold` and axFile's lookalike names use it. The
  test projects run in invariant mode too (`tests/Directory.Build.props`), so that a test meets what the executable
  meets.

- `ItemQuery` with `Query`, `QueryCondition`, `QueryOrderKey`, `QueryComparison`, `QueryScope`, `QueryItem`,
  `QueryFolder`, `QueryResult`, `QueryParsed` and `QueryAnswer` (docs/axKit/item-query.md, IQ-n; the maintainer's
  words of 2026-12-21): the query over a list of items in flat JSON files, one line of text. `Parse` reads it against
  the list's `ListConfig` (the Title and the item fields, by their titles; a level as `ItemChange.Levels` reads a key)
  or gives the one sentence of its refusal; `Answer` reads the folder's `list.json` (`ListOf`, its refusals the
  constants `NoFolder`, `NoListFile`, `NoConfiguration`), the folder's items, the list's own folder under Archive
  beside it (`ArchiveOf`, `IsArchive`) and the top Archive's items whose `"schema"` names this list's `list.json`
  (`TopArchiveOf`, `NamesConfiguration`: nothing else in such an item tells its list, so one whose schema is its own
  folder's `list.json` is no list's, and a file there that does not read is passed over uncounted), each file once
  with `FlatItem.Parse`, and runs it; `Run`, `Matches`, `Holds`, `Lines`, `Line`, `Parts` (open or closed and the
  fields named, which axTask's Query this list reads as its rows), `CountLine`, `TitleOf`, `EmptyQuery`. A text is matched plainly, case aside, never as a
  pattern. It writes nothing. `tools/item.ps1 query` runs the same rules in the script's own words: a change here is a
  change there, and `ItemScriptTests` fails when the two part. Tested in `ItemQueryTests`, one test or more a rule.

- `AxKitWindows.AppOf` takes the last part that is an app's name before the path (the first part after the second that is a whole path), so a folder "ideas, axTask" open in axFile is axFile's; `FileSize.Text` chooses the unit after rounding, never "1024 KB".
