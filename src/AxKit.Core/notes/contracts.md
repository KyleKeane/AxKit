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
- A spoken sentence, a title or a label is not written here: the words are a table of their own, later.

## The tables

- `AppTable`: the fifteen apps. `AppTable.LaterNames` holds the ten apps after release 6, by name alone, so that no letter
  is given twice. Which programs an app starts is said by the connections, which name the app.
- `WindowTable`: the eighteen windows, each with its app and its type. The parts of a window are a screen's.
- `KeyTable`: the keys. One row is one meaning and holds every chord that has it; it is two rows where the user may change
  one chord and not the other (`KeyId.CommandsList` and `KeyId.CommandsListSecond`).
  - `KeyScope` says where a key is heard: any program, every window, a piece, the windows of a type, or windows by name.
    The last two can be narrowed to the piece with the focus.
  - `KeyState` says in which state. `KeyState.WhereNothingElse` is the general Enter, Control+Enter and Escape.
  - `KeyRow.InPlaceOf` names the row whose meaning this one takes over. Without it the two collide.
  - `KeyRow.UserMayChange` is true for every key of a command but those of `KeyTable.NeverTheUsers`.
  - `KeyRow.Command` is text until the commands are rows.
- `TakenKeys`: the chords that Windows, NVDA and Magnifier take, and those kept free for the user.
- `KeyCollisions`: the one rule of when two rows meet. The user's own file of keys is to be read through it too. Which
  pieces a type of window holds is written there until the pieces are a table.
- `EventTable`: the fifty-six kinds of event, each with its sound, whether it is spoken, whether it waits in the queue and
  the most a program may hear of it (`EventTable.HeardByProgram`: of a protected app, nothing). Named `EventId`, since
  `EventKind` is today's list, which stays until step 3.
- `AlertTable`: the eleven kinds of question that hold something up, with the answer each starts on (`FirstAnswer`) and its
  gesture. Only a grave alert starts on Allow, and only with the grave gesture.
- `RefusalTable`: the seventeen reasons a program's request does not run, each with what the program is told.
- `ValueTable`: the fifteen kinds of value a row, a form or a setting shows, and how each is said.

In these four an undecided cell is null or `NotDecided`, and their tests list each of them by name. They have no `Page` yet.

## The tests

`tests/AxKit.Tests/Contracts`. Each check is a reading of a list of rows, run on the real table and on a planted row that
it must refuse.
