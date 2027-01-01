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
- A spoken sentence, a title or a label is not written here: the words are tables of their own. `PieceWords` is the
  first; the words every app shares and each app's own come later.

## The tables

- `AppTable`: the fifteen apps. `AppTable.LaterNames` holds the ten apps after release 6, by name alone, so that no letter
  is given twice. Which programs an app starts is said by the connections, which name the app.
- `WindowTable`: the eighteen windows, each with its app and its type. The parts of a window are a screen's;
  `WindowRow.AddressField` is axFile's alone.
- `KeyTable`: the keys. One row is one meaning and holds every chord that has it; it is two rows where the user may change
  one chord and not the other (`KeyId.CommandsList` and `KeyId.CommandsListSecond`).
  - `KeyScope` says where a key is heard: any program, every window, a piece, the windows of a type, or windows by name.
    The last two can be narrowed to the piece with the focus, and then a small box or a dialog over the window
    does not have the key (`KeyScope.IsHeardAt`).
  - `KeyState` says in which state. `KeyState.WhereNothingElse` is the general Enter, Control+Enter and Escape.
  - `KeyRow.InPlaceOf` names the row whose meaning this one takes over. Without it the two collide.
  - `KeyRow.UserMayChange` is true for every key of a command but those of `KeyTable.NeverTheUsers`.
  - `KeyRow.Command` is text until the commands are rows.
- `TakenKeys`: the chords that Windows, NVDA and Magnifier take, and those kept free for the user.
- `KeyCollisions`: the one rule of when two rows meet. The user's own file of keys is to be read through it too. Which
  pieces can have the focus in a window or a component it asks `PieceTable.FocusIn`.
- `EventTable`: the fifty-six kinds of event, each with its sound, whether it is spoken, whether it waits in the queue,
  whether it is kept in the list of notifications and the most a program may hear of it (`EventTable.HeardByProgram`: of a
  protected app, nothing). `EventRow.EndsWith` is the key an announcement that waits ends with, computed; `EventTable.InListOf`
  says what the list has for words, in a protected app never those announced, and
  `EventTable.Listed` makes the row once, as the notification arrives. Named `EventId`, since
  `EventKind` is today's list, which stays until step 3.
- `AlertTable`: the eleven kinds of question that hold something up, with the answer each starts on (`FirstAnswer`) and its
  gesture. Only a grave alert starts on Allow, and only with the grave gesture.
- `RefusalTable`: the seventeen reasons a program's request does not run, each with what the program is told.
- `ValueTable`: the fifteen kinds of value a row, a form or a setting shows, and how each is said.

In these four an undecided cell is null or `NotDecided`, and their tests list each of them by name.

- `ConnectionTable`: the fifty-eight ways axKit reaches outside a window: requests, program starts, pipes, messages, the
  clipboard, other programs' windows, the screen reader. What is not in it is not made. `ConnectionRow.AtStart` is shut
  for everything that can go off this computer; `ConnectionRow.StoppedBy` names the switch that stops it. A file is no
  connection. Each end is a `ConnectionEnd`: windows by their rows, or something outside axKit in words.
  A start of a program is on one of the two lists of `ProgramsThatReachTheNetworkStartShutTests`, whatever its row says.
- `PermissionTable`: the forty permissions: who asks, what (`Act`), how it stands at first and what is never given.
  `PermissionRow.Stands` is how long it stands once turned on ahead, `PermissionRow.Answer` how long the yes to one
  request lasts. `PermissionTable.Read` reads one row for one act: refused, asked, or that it goes; refused is its answer
  to everything else. It reads that row alone: who asks, the window's Ask and the other rows are read beside it. An act with no row is the user's hands' alone, and `PermissionTable.NoProgramDoes` lists what
  no one else does. An exception to that list is a row, and the test names each exception.
  - `PermissionTable.Lengths` says which length is written down and which ends as the computer is left.
  - `PermissionRow.LetsIn` says what judges the request a row lets in; of axHelp's it is not decided.
  - `PermissionRow.Decided` false: the row is closed, and nothing is built on it before the maintainer's yes.
- `SettingTable`: the fifty-six settings, each with the apps it is of, whose value it has (`Inherits`), its kind, the
  value it starts on and what a program may do with it. The two switches are the rows with `Inherits.Switch`.
  `SettingRow.HelpAsksUnder` names the permission under which axHelp asks for a change; null, and it may not.
- `FileTable`: the twenty-nine places axKit keeps something, each with one owner, one form, one ending and one data
  class. An ending an app has in `AppTable` is taken from there.
- `PieceTable`: the nineteen pieces of `docs/axKit/pieces.md` in three layers: ten primitives, four components, five
  windows. That page says what a piece does; a row has what it holds, where the focus starts and returns, what Enter,
  Control+Enter and Escape do, and the event of its landing sound.
  - `PieceRow.Holds` is what it is made of, in order. `HeldPiece.TabStop` false is the list under a field: no Tab stop
    there, and its keys are not heard. `HeldPiece.In` tells the editor that writes from the one that only reads, and
    the navigator with an address field from the others.
  - `PieceRow.Shows` is the dialog a queue brings up. A component holds no component, so it is not in `Holds`.
  - `PieceTable.Dialogs`: the three kinds of the one dialog, each with its event.
  - `PieceId.FormWindow` is a type of `WindowTable` that `pieces.md` does not describe.
- `PieceWords`: the thirty-six things a piece says or shows in fixed words, sixteen of them with the words `pieces.md` quotes and
  twenty not decided. A hole that is named and not in the text is said after it; the hole `key` is
  filled from `KeyTable`, never typed.

## The tests

`tests/AxKit.Tests/Contracts`. Each check is a reading of a list of rows, run on the real table and on a planted row that
it must refuse.
