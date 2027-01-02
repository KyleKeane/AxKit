# The contract tables of release 6

`src/AxKit.Core/Contracts`, one file per table with its small enums beside it: what the maintainer approved for release 6,
as rows. Today's apps do not read them yet, and today's tables (`Dispatch.Apps`, `BundleKeys`, each window's keys) are
untouched. A row changes only at the maintainer's yes.

## The form of a table

- A table is a static class with a list `Rows`, a method `Of` that gives the row of an id, and a method `Page` that gives
  the table as Markdown through `TablePage`. A row is a plain record. No row is read from a file, found by reflection or
  generated.
- A row is named by a value of an enum, so that a wrong name does not compile. The rows stand in the enum's order.
- A column says only what no other row says. What follows from a column is computed (`AppRow.Letter`, `AppRow.Word`).
- What is not decided is a value of its own, `NotDecided`, never a guess or an empty cell. The page prints "not decided".
- A table names no type of `AxKit.Core` outside this folder, so that the tables build without the old code
  (`ContractTablesStandAloneTests`, with the two a comment may cite). `DataClass` stands here in the namespace `AxKit.Core`
  while `Dispatch.Apps` reads it too.
- A spoken sentence, a title or a label is not written here: the words are tables of their own. `PieceWords` has the words
  of the pieces and of every window; each app's own come later.

## The tables

- `AppTable`: the fifteen apps. `AppTable.Planned` holds the ten apps after release 6, each with what it is, whether it
  reaches the network and the tables in which nothing of it is decided, so that no letter is given twice. Their ids are
  `PlannedAppId`, so that no window or setting can name one. To build one is to take its row over to `AppTable.Rows`; the
  steps are in `docs/axKit/suite.md`. Which programs an app starts is said by the connections, which name the app. `AppRow.OfferedOn` is what
  Open with axKit offers it on, `AppRow.LayerOver` the outside programs it is an access layer over, and `AppRow.Figure` the
  notes as a window of it opens: the figure of the app it takes the place of until the maintainer chooses by ear, null where
  it takes no app's place or none is chosen. No two apps of one type of window share a figure.
- `AppAnswerTable`: the apps that have no row in a table that speaks of apps, with the decision that says so. An app with
  neither a row nor a decision is a gap, which the law app-answered of `tools/Core` names.
- `WindowTable`: the twenty-three windows, each with its app and its type. The parts of a window are a screen's;
  `WindowRow.AddressField` is axFile's alone. `WindowTable.SearchPlaces` is the six search windows Tab goes through, in
  order, each with what it shows there; each stays its own app's window in its own process. `WindowTable.HelpRows` is the
  list axHelp's key opens, and `WindowTable.HelpRowsWithTheSelection` the rows that take the selected text along.
- `KeyTable`: the keys. One row is one meaning and holds every chord that has it; it is two rows where the user may change
  one chord and not the other (`KeyId.CommandsList` and `KeyId.CommandsListSecond`). `Chord.Pressed` is a gesture of
  several presses, another chord than one press; the grave alert alone has any (`KeyId.QueueGraveAnswer`,
  `KeyId.QueueGraveDeny`).
  - `KeyScope` says where a key is heard: any program, every window, a piece, the windows of a type, or windows by name.
    The last two can be narrowed to the piece with the focus, and then a small box or a dialog over the window
    does not have the key (`KeyScope.IsHeardAt`). `KeyScope.NotIn` leaves out the dialog the queue brings up.
  - `KeyState` says in which state. `KeyState.WhereNothingElse` is the general Enter, Control+Enter and Escape.
    `KeyState.OnAnswer` and `KeyState.AnswerCharged` are the two Enters of a list of answers; no state is a time.
  - `KeyStateTable` says which of two states wins where both hold, or that they never do. A pair that shares a chord in
    one place and has no row there is a collision, so a new state is weighed against the others.
  - `KeyRow.InPlaceOf` names the row whose meaning this one takes over. Without it the two collide.
  - `KeyRow.UserMayChange` is true for every key of a command but those of `KeyTable.NeverTheUsers`.
  - `KeyRow.Command` is text, the name of a row of `CommandTable` (`CommandRowsTests`).
- `CommandTable`: every command a key runs or a judgement of today's is about, and the tools a program can call
  (`CommandTable.Tools`). They are copies of today's judgements, each with `Confirmed` false until the maintainer confirms it
  at its step; the same holds in `SoundTable` and `EventRecordTable`.
  - `CommandTable.RunsUnasked` is the one place that says whether a program runs a command with no question. It says no for
    a row that is not confirmed, whatever its columns hold, and, confirmed or not, for an act that `PermissionTable` asks every
    time; the one key to the window's own program (`Unasked.OwnProgram`) is excepted.
  - `CommandTable.SafetysOwn` is what no confirming loosens: a window of a protected app, an act no program does or no
    permission covers (`PermissionTable`), and a row with `HandsAlone`.
  - `CommandRow.Further` names the windows in which a command reaches further than elsewhere; there it is marked as acting
    and asks. This is the one list of the names that do not mean quite the same in every app.
  - `CommandRow.NotSaidIn` names the windows for which no page says what the command does there. It asks there.
  - **Left out, and why**: judgements of today's that let a program through unasked and have no row of their own. A command
    with no row is run by no program.
    - History of axList: a list keeps its history, and no page of release 6 says how it is shown.
    - Read the last output of axList, Recent operations of axFile, Find first: no page of release 6 has them.
    - Change of axList: it is `nav.open` on a field now, and asks.
    - New smart list: a saved search takes its place, and the command that keeps one has no row yet.
    - Next value and Previous value: axEdit's page says they go; `edit.values` opens the values to choose from.
    - List item, of the Format menu: it is `edit.move-in` on a plain line and `edit.move-out` on an item.
    - New section or list item: it is `edit.add`.
    - Claude's question again: what waits is reached by `all.go-waiting`, which is never a program's.
    - An action of a list whose form hides what is typed was withheld whole. `list.action` is one row for every action, so its
      `Why` alone says it, and the code of the action has to refuse it.
  - **Loosened from never to asks**, since `PermissionTable` asks for them: `file.bookmark`, `file.bookmark-address`,
    `text.paste` and `file.paste`. Today no program runs these even after a question. `read.clipboard-picture` asks, as it
    does today.
  - The name of a command is its row's, `<table>.<name>`; what the user hears of it is not here.
- `SoundTable`: a row for each `Sound`, with its numbers, how it was chosen and when. The numbers are those of `WaveTone`, in
  the order `Maker` says. `SoundTable.Families` has the longest time of each family, `SoundTable.Chords` the chords of the
  music and of the work behind, `SoundTable.Voices` what a window of an app with no figure opens with. Nine rows are
  confirmed, the double tick and the eight the maintainer chose by ear on 2027-01-02 (`SoundRowsTests` has the list).
- `EventRecordTable`: what one event carries and the marks set on it, the ten steps that say what produced it, the eight
  consents, and who is given it (`EventRecordTable.MayReach`, which reads the marks the door set, `EventMarks`).
  `EventRecordTable.KeptInAReport` says whether a report keeps the words, the shorter ones or nothing.
- `TakenKeys`: the chords that Windows, NVDA and Magnifier take, and those kept free (`TakenKeys.IsKeptFree`), Alt with a
  number or a symbol among them, which the maintainer gives a use later.
- `KeyCollisions`: the one rule of when two rows meet. The user's own file of keys is to be read through it too. Which
  pieces can have the focus in a window or a component it asks `PieceTable.FocusIn`.
- `EventTable`: the sixty-one kinds of event, each with its sound, whether it is spoken, whether it waits in the queue,
  whether it is kept in the list of notifications and the most a program may hear of it (`EventTable.HeardByProgram`: of a
  protected app, nothing). `EventRow.EndsWith` is the key an announcement that waits ends with, computed; `EventTable.InListOf`
  says what the list has for words, in a protected app never those announced, and
  `EventTable.Listed` makes the row once, as the notification arrives. `EventTable.PassedOnWhenHidden` names the kinds
  axInbox tells of for a hidden window, which itself is silent. The sound of a kind plays at every one, in a window behind
  another too. `EventRow.SilencedBy` is the setting that turns its sound off; what waits for the user has none.
  `EventRow.Speech`, computed and not proven yet, says whether its words cut off what is being said. The three kinds of a
  workflow's run wait for the maintainer's ear (`Sound.NotChosen`). Named `EventId`, since
  `EventKind` is today's list, which stays until step 3.
- `AlertTable`: the eleven kinds of question that hold something up, with the answer each starts on (`FirstAnswer`) and its
  gesture, `Gesture.TwoEnters` or the grave one. Only a grave alert starts on Allow, and only with the grave gesture.
  `WidestYes` is the most a kind offers; the answers of one question are made by `PermissionTable.AnswersTo`, and
  `AlertTable.IsGrave` says which of them the grave gesture alone gives, in an ordinary question too (`GraveAnswer`).
- `RefusalTable`: the eighteen reasons a program's request does not run, each with what the program is told.
- `NumberTable`: the eighty-four limits, waits, counts and sizes, each with its unit, where it is used and who chose it. A
  number in the code of a piece or an app is a row here and is named, never written again.
- `ValueTable`: the fifteen kinds of value a row, a form or a setting shows, and how each is said.

In these four an undecided cell is null or `NotDecided`, and their tests list each of them by name.

- `ConnectionTable`: the sixty-nine ways axKit reaches outside a window: requests, program starts, pipes, messages, the
  clipboard, other programs' windows, the screen reader. What is not in it is not made. `ConnectionRow.AtStart` is shut
  for everything that can go off this computer; `ConnectionRow.StoppedBy` names the switch that stops it. A file is no
  connection. Each end is a `ConnectionEnd`: windows by their rows, or something outside axKit in words.
  `ConnectionRow.Carries` marks the rows that carry a password, a picture or a selection, and
  `PicturesPasswordsAndSelectionsTests` holds which those are: one that is to carry one more joins its list there.
  `ConnectionAsks.FirstInAProtectedApp` is the selection's alone: read there only after a yes.
  `ConnectionTable.Planned` has what is decided of axBrowse's and axMail's connections, which are not made.
  A start of a program is on one of the two lists of `ProgramsThatReachTheNetworkStartShutTests`, whatever its row says.
- `PermissionTable`: the forty-four permissions: who asks, what (`Act`), how it stands at first and what is never given.
  `PermissionRow.Stands` is how long it stands once turned on ahead, `PermissionRow.Answer` how long the yes to one
  request lasts. `PermissionTable.Read` reads one row for one act: refused, asked, or that it goes; refused is its answer
  to everything else. It reads that row alone: who asks, the window's Ask and the other rows are read beside it. An act with no row is the user's hands' alone, and `PermissionTable.NoProgramDoes` lists what
  no one else does. An exception to that list is a row, and the test names each exception.
  - `PermissionTable.AnswersTo` is the one place that says which answers a request has, in the one order of
    `RequestAnswer`: the two denies, then the yeses its row's `PermissionRow.Answer` gives, "once" alone where the act is
    asked every time. `PermissionNow.DeniedForTheSession` turns what would be asked into a refusal.
  - `PermissionId.AiOwnTool` is the lasting yes axAI keeps itself. No yes that is kept covers an act any row asks every time
    (`PermissionTable.AskedEveryTime`): what a tool does is given to `AnswersTo` beside the act. Which tool does what is not
    written anywhere yet, and a tool of which that is not known is asked as the row says.
  - `PermissionTable.Roles` is the seven roles, each with what it adds to the one before; `PermissionTable.StandsFor` reads
    from the rows how long one may be given. `PermissionRow.StandsWhile` is the role a window has to have for a row to stand,
    `p.flow-hears` alone.
  - `PermissionTable.Lengths` says which length is written down and which ends as the computer is left.
  - `PermissionRow.LetsIn` says what judges the request a row lets in; of axHelp's it is not decided.
  - `PermissionRow.RunsOf` names whose runs of a workflow a row is about, the user's (axHelp's for them among these) or an
    AI's; for a run of the other, or one of which that is not said, the row refuses.
  - `PermissionRow.Decided` false: the row is closed, and nothing is built on it before the maintainer's yes.
- `SettingTable`: the sixty-eight settings, each with the apps it is of, whose value it has (`Inherits`), its kind, the
  value it starts on and what a program may do with it. The two switches are the rows with `Inherits.Switch`, and
  `SettingRow.OffInEveryWindowsMenu`, computed, is theirs: a window's menu turns them off, axSettings alone on again.
  `SettingRow.HelpAsksUnder` names the permission under which axHelp asks for a change; null, and it may not.
- `FileTable`: the twenty-nine places axKit keeps something, each with one owner, one form, one ending and one data
  class. An ending an app has in `AppTable` is taken from there. `FileRow.OlderCopy`, computed, is the one older version
  beside an encrypted file; the record of the permissions has none. What the user granted is kept on this computer alone.
  `FileTable.OldDeleted` is the one thing of an earlier axKit that release 6 deletes unasked, axClipboard's old history.
- `FieldSwitchTable`: the four switches of a field in axVault, and what they start on in the three kinds of field. None is
  for an AI, a program or a picture, since axVault is protected. They are kept in the database, so they are no settings. `SwitchAt.LockedOff` is a switch that is there and says why it stays off.
  `FieldSwitchTable.Change` is a change of a field's kind: a password's value goes first, and no switch is turned on by it.
- `DeleteMarkTable`: the seven things that can ask for the master password before they are deleted for good. The mark is
  kept with the thing itself, and a delete asks where anything that goes by it is marked.
- `UtilityTable`: the one utility of release 6, Calculate, and the four marks every utility can carry, each with the app
  where it is managed.
- `DatabaseTable`: axVault and axWorkflow, whose databases are each hidden or discoverable (`DatabaseShows`), and the files
  of the database and of the titles that are then kept unencrypted. axVault has no switch that offers one to a program.
  `DatabaseTable.MayBeUnencrypted`: one of axVault only while it holds templates alone.
- `WorkflowSwitchTable`: the five switches of a database of workflows in their two groups (`RunStartedBy`), with their words,
  the permission each gives and what each needs; `WorkflowSwitchTable.StayOn` turns off what misses its need. They are kept
  in the record of the permissions, on this computer alone, never in the database; a workflow has none of its own.
- `WorkflowStepTable`: the twenty kinds of step a workflow can have, named as axWorkflow's page lists them, each on one of the four levels (`StepLevel`) with its
  reason, the permission it is asked under and what a signature of the workflow does for it (`Signing`).
  `WorkflowStepTable.Read` says of one step whether it goes or is asked, `WorkflowStepTable.Starts` in whose runs a signature
  counts, and `WorkflowStepTable.IsSigned` whether it counts in this one. `WorkflowStepTable.AYesCounts`: a yes that is
  remembered counts in the user's runs, and in an AI's only by its switch. A kind of step with no row is refused, so a new
  one needs its row and its level.
- `WorkflowTextTable`: the cases of Enter and Shift+Enter in the search of the workflows, by whether the workflow uses the
  selected text and whether something is selected. Each names its row of `KeyTable`.
- `PieceTable`: the nineteen pieces of `docs/axKit/pieces.md` in three layers: ten primitives, four components, five
  windows. That page says what a piece does; a row has what it holds, where the focus starts and returns, what Enter,
  Control+Enter and Escape do, and the event of its landing sound.
  - `PieceRow.Holds` is what it is made of, in order. `HeldPiece.TabStop` false is the list under a field: no Tab stop
    there, and its keys are not heard. `HeldPiece.In` tells the editor that writes from the one that only reads, and
    the navigator with an address field from the others.
  - `PieceRow.Shows` is the dialog a queue brings up. A component holds no component, so it is not in `Holds`.
  - `PieceTable.Dialogs`: the three kinds of the one dialog, each with its event, what it says as it opens
    (`ReadAtOpening`) and how it shows a choice (`ChoiceShown`).
  - `PieceId.FormWindow` is a type of `WindowTable` that `pieces.md` does not describe.
- `PieceWords`: the ninety things a piece or every window says or shows in fixed words, eighteen of them with the words
  `pieces.md` quotes, fifty-three that stand here alone (`PieceWordRow.NotOnThePage`) and nineteen not decided. A row with no
  piece is every window's. `PieceWordId.QueueArrived` holds the order of the line of what arrives by itself. A hole that
  is named and not in the text is said after it; the hole `key` is filled from `KeyTable`, never typed.
  `PieceWordRow.BareWhereProtected`: in a protected app no hole is filled.
  `PieceWordRow.SaidWith` names the event whose sound is heard with the words, a refusal's so far.
- `WordTable`: the forty words with one meaning, twenty-four of the maintainer's sitting of 2027-01-01 and sixteen the canon
  has for its own parts. A row has the meaning, the words not used in its place, tags of the register, the place that defines
  the thing and, once it is written, the decision, which links back to the row.
  - `OldWord.Sense` null is a word used for nothing: `WordTableTests` looks for it in the tables, `apps-of-6`, `pieces.md`
    and `framework.md`. With a sense it is wrong there alone, which no test can tell, and the page says "unheld".
  - `banned-words-waiting.json` beside the test counts what stood there as the table was written, and only shrinks.
  - `tools/decisions.ps1` reads the rows as text, so a row stays in this form: words in plain quotes, `Never` and
    `InOneSense` for the old ones. No pair of it stands in `tools/decision-words.json` as well.
  - Left out, since the canon has each in two meanings: list, field, entry and connection.

## The tests

`tests/AxKit.Tests/Contracts`. Each check is a reading of a list of rows, run on the real table and on a planted row that
it must refuse.
