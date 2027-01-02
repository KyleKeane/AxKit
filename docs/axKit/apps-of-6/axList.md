# axList

What was decided for axList, the app of release 6 for lists. Decided 2026-12-31 and 2027-01-01, not built. A line without
a name is the maintainer's decision of 2026-12-31; any other says whose it is or its day. "(As today's axList does)" marks
what stays as it is, written out here. The rules are those of `docs/axKit/apps-of-7.md`, and the keys of the pieces are
`docs/axKit/pieces.md`'s, "List" and "Navigator". The window was walked through in words on both days, and is heard once
more on the bench before the build. Where a section says at its head that its lines are the assistant's, a line there
without a name is that.

## What it is

- **Takes the place of** today's axList, with sections inside a list. An action that runs a program, or puts a command into
  axTerminal, names a workflow of axWorkflow and holds no command of its own. The actions that set a field, move the item
  or open something stay in the list.
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary. A window with an encrypted list unlocked is closed to programs whole.
- **Keeps** (rule 7): each list in one file, a zip of its items, plain or encrypted, with an extension of axList's own, kept
  in the folder the user chose, its archived items in it. A list is never a folder.
- **Leaves it**: the name of a workflow and the item's values, to axWorkflow; a link in an item, to the browser, at the
  user's own key (the assistant's recommendation, the maintainer's to change).
- **The hold** (rule 6): the whole list is held from opening to closing. The item the user is on changes only by the
  window's own commands, each heard. While it has unsaved edits a program's change of it is refused, so that the program
  may try again after the save. Any other item changes at once, under the window's permission: said, logged and taken back
  by Ctrl+Z. Of two axList windows on the same list the second is read-only and offers to go to the first.
- **Everything starts fresh** (bundle AX-5.14): no older list or folder is read or converted, and none is deleted. The
  development list alone moves, by the tools.

## Encrypted lists

- **A list is encrypted or it is not**, and an encrypted one is locked or unlocked. No item has a state of its own: an item
  that needs the password is moved to an encrypted list (the maintainer, 2026-12-25).
- **Programs** have the full API on the plain lists. An encrypted list is invisible to them: no name, no count. While one is
  unlocked in a window, that window is closed to programs whole, and a second window on plain lists keeps answering (the
  maintainer, 2026-12-25).
- **The master password** is asked only after the user's own key, in the bundle's one form (`docs/axKit/pieces.md`,
  "Unlocking"). A window with an unlocked list is said to be in use (the maintainer, 2026-12-25).
- **A new list** is plain at first. A setting of axList changes that, and the form for a new list shows the choice.
- **The commands** New, Add from elsewhere, Remove from the list, Encrypt, Remove encryption, Lock and Export a copy stand
  in Actions, under the names every app uses (the maintainer, 2026-12-25).

## What a program may change

In a plain list, under the window's permission. The lines here are the assistant's.

- **By its name**: a program changes an item through one interface that changes a property of the item by its name, a
  nested name where needed (the maintainer, 2026-12-25).
- **A property the list does not have** is refused, and the refusal names those it has. Written all the same, the value
  would lie in the file and show in no field, and the program would tell the user that it is there.
- **An item it adds** has a title of one line, at most 200 characters, with no control character. A longer one is refused,
  and the refusal says that the rest goes into Notes. Each value is read as the field's own form reads it.

## The window

- **The list is all there is.** There is no detail pane. F8 reads an item's details as information, and Enter opens its
  form, where Ctrl+Enter saves and Escape drops the changes. In the list, its one part, Tab plays the edge sound (the
  assistant's).
- **The start** is the list used last, on the row that was left. The row is remembered for each list; where that item is
  gone, the list opens on its first row (the maintainer, 2026-12-14). Left goes to the lists, in sections of the user's
  own of one level, and Right goes into a list.
- **Sections** have one level, inside a list and among the lists. Typing jumps by name. Ctrl+Shift+Up and Ctrl+Shift+Down
  go to the section before or after.
- **The headings above the lists** are Your lists, Gathered and Archived lists, in this order at first. The user changes the
  order in the moment (the maintainer, 2027-01-01): Alt+Shift+Up and Alt+Shift+Down move these headings as they move a
  section. axList remembers the order, Archived lists stays last, and there is no setting for it (the assistant's).
- **The title** ends in the list's full path (the maintainer, 2026-11-26), and says "Permissions: <mode>", as every
  window's does (bundle AX-9.6).
- **The menus** keep the strict order of the groups, with Exit always last (the maintainer, 2027-01-01). In Actions, New
  item is the first row.
- **Context on an item** has Open first and Done second, as its main action, and then the strict order of the groups, with
  the submenus Move, Read out and Change (the maintainer, 2026-12-24 and 2027-01-01). Change holds Rename, Set fields and
  Clear fields. Approve and Decline stand there only on a report that waits.
- **The actions of the list** stand in Context on an item and in the list of commands, each under the name the user gave it
  and with its key; one without a key stands there too (the maintainer, 2027-01-01).

## What is said

- **What a row says** is set in each list (the maintainer, 2027-01-01): the field "Type what a row says" in Settings of this
  list. It holds names of fields with commas, at first "title, state, due". Any field of the list can be named, in the
  order it is heard, but the title always comes first. A value that is empty is left out. A name that is no field of the
  list is refused at the save, and the message names it. The row shows the same words as are spoken. F8 on the list reads
  which names it has.
- **What is said as a list opens** is set in each list too (the maintainer, 2027-01-01): one line, after the row, when
  something is due. The form of the setting is the assistant's: the field "Type what is said as the list opens" in
  Settings of this list, names with commas, at first "overdue, today". It also takes "next 7 days", and "late" in a list
  with estimates. Left empty, nothing is said. A name that is not known is refused at the save, and the message names it.
  What counts nothing is left out.
- **When an item is due**: on its day, and overdue after it. There is no warning before the day and no margin, and a done
  item is never due (the maintainer, 2027-01-01).
- **After an item's form is saved** only "Saved" is said, and the list then reads the item once. A save that changed
  nothing says "Nothing changed" (the maintainer, 2026-11-24).
- **Ctrl+Z after a saved form** takes back one field at a time, the last one first, and says which field it took back (the
  maintainer, 2027-01-01).

## An item and its fields

The lines here are the assistant's, and most are as today's axList does.

- **An item holds only its fields**, as names and values, with a link to the schema it is read through. The type and the
  control of each field stand once, in the list's configuration (the maintainer, 2026-11-21). Both are JSON inside the
  list's file.
- **A field** has a title, a type, the value a new item starts with and, for a choice, its options.
- **The order** of an item's fields is the one the list gives them, the title first.
- **A new item** gets every field of its list, each with the value the list starts it with. A field that an item does not
  hold is shown empty.
- **A field taken out of a list** is hidden, and its value stays in each item, named in the item's last line. It shows again
  when the field is put back. No change of a list's fields deletes anything of an item (the maintainer, 2026-11-21).
- **Done and Due can be taken out** like any other field, on purpose: the app then treats each item as having none. It is
  judged again when it is heard in use.
- **The day an item was made** is kept only in a list that has a field named Created. It is filled once, as the item is
  added, and never after. Items made before stay empty (the maintainer's).
- **A link to another item** is the other item's id inside the list, and a path only for a file outside it. It is read as the
  other item's title, or as missing with its name, and it is set by typing the other item's title.
- **An item that does not read** is a row that says it is damaged, never left out in silence. Where the list's fields cannot
  be read, its items are shown with every value as text, and are not changed.

## Making, moving and deleting

- **Ctrl+N** types a new item in place. Words at the end of its title fill its fields: a date in digits, or a word such as
  tomorrow, fills Due, and a priority after an exclamation mark fills Priority. They leave the title, and what was taken
  is said. This is only where the list has the field (the maintainer, 2027-01-01).
- **Ctrl+Enter** marks an item done. On several selected items it marks them all done; only when every one is done already
  does it mark them not done. It says how many were passed over (the maintainer, 2027-01-01). A done item stays where it
  is until the user deletes it (as today's axList does).
- **Space** selects.
- **Set fields** is one form for all the selected items: a field left empty, or on "Leave as it is", keeps what each item
  has. **Clear fields** is a form of its own, a list of the fields to clear (the maintainer, 2026-11-24).
- **Where a new item lands** is a setting of each list, at the top or at the bottom, and the bottom at first (the
  maintainer's ask; as today's axList does).
- **Ctrl+Shift+N** makes a new container where the user is: a list among the lists, a section inside a list. It says what it
  is making (the maintainer, 2027-01-01).
- **A new simple list** keeps its fields: Done, Start, Due and Estimate, which is the hours of work (the maintainer,
  2026-12-03; as today's axList does). A new list is a simple list, and what it is made from is changed in its own settings
  (the maintainer, 2026-12-04).
- **New list from a pattern** is a command that asks for a name and a pattern (the maintainer, 2026-12-04). One pattern
  comes with axList, Responsibilities with dates (the maintainer, 2026-12-03): the fields Priority, Due, Estimate and
  Waiting on; the actions Priority high, Priority normal and Move its date; the days worked Monday to Friday.
- **Delete archives** without a question, and Ctrl+Z takes it back (bundle AX-8.20). Ctrl+Delete deletes as Delete does, and
  Clear filter is a menu command beside Filter, with no key (the maintainer, 2027-01-01). An archived item stands in the
  section Archived of its own list, the last one, shown only while it holds something. There is no Archive folder.
- **The mark "Ask for the master password before deleting"** can be turned on for a list (the maintainer, 2027-01-01;
  `axVault.md`).
- **Ctrl+M** moves an item to a section and **Ctrl+Shift+M** to another list. **Alt+Up and Alt+Down** move the item
  within its section, and with Shift the whole section.
- **The review of due items** (Ctrl+D) has four answers and starts on the first: Leave it, Mark it done, Move its date,
  Change its priority. The last opens the list of priorities, starting on the one the item has, and is left out for an item
  without the field. That answer and Mark it done are the maintainer's, 2027-01-01; the order is the assistant's.

## Settings, searches and places

- **Context on a list** holds its settings and Fields and actions: a list of them, with a small form for a field and one for
  an action. A list is no longer opened as JSON.
- **A saved search** takes the smart list's place. The user runs a query or a search, and Save as a list in Context keeps
  it. Delete removes it. To change one, it is run again and saved under the same name. It is never a file to edit, and
  saved searches are not grouped by their first word: the user puts them into sections with Ctrl+M.
- **Add a list from elsewhere** takes a list from any folder and remembers it. It takes the place of Top folder, which
  chose the one folder of lists, and of Recent top folders.
- **No field is blocked from single operations** here: that is axVault's alone (the maintainer, 2027-01-01).

## From any program

Ctrl+Shift+Period opens a search over the lists, and starts on the one used last, which is named as the search opens (the
maintainer, 2027-01-01). Enter opens the list. Shift+Enter adds the selected text to it as an item, and the user stays
where they were. Ctrl+N opens the form for a new item. Ctrl+C only copies.

## The timeline

How a list with estimates says when its items will be finished (the maintainer, 2026-12-03 and 2027-01-01).

- **An estimate** is an item's hours of work, written by a person. Nothing is guessed.
- **What a list needs first**, in its settings: the hours of work a day, which are empty at first, and the days worked,
  which are every day until the user names some.
- **The finishing day**: the open items are laid end to end from today, by priority and then by the list's order, each
  taking its estimate out of the hours of work a day.
- **An item is late** when its finishing day comes after its due date. Its row says so, and the review of due items asks
  about it too.
- **F8 on an item** says its finishing day beside its due date. An item without an estimate counts no time, and F8 says how
  many such items come before.

## Queries

One typed line of conditions on the fields of the list the user is in, and no JSON. In a date, before and after include
that day (the maintainer, 2026-12-22). Its words are below, under "The words of a query". The numbered lines are the
assistant's, as today's axList does.

1. There is one word for each comparison, one way to write a date and one place for each part. There are no brackets, no
   patterns, no functions and no nesting. The line stays close to a spoken question, since axHelp is to turn a question
   into a query later.
2. A query runs over one list, its items and those in its section Archived, and reads nothing else.
3. An item is closed when it is marked done or stands in Archived. Every other item is open.
4. A query writes nothing, anywhere.
5. Query this list takes the line in the field of a form. A query that does not read is refused whole, and nothing of it
   runs: one sentence says what is wrong and how it is written, and the form stays.
6. Nothing is guessed: a query that could be read in two ways is refused.
7. The found items then stand in the window's list. Each says its title, then open or closed, then each field the query
   named, with the item's value or "empty". A long text is not read out in the row.
8. The count is said last: "3 items match: 2 open and 1 closed." Where only the count was asked for, or nothing was found,
   it is said alone. "No item matches." is no refusal.
9. An item that does not read is passed over, and said in the same line as the count.

### The words of a query

Copies of today's judgements (`docs/axKit/item-query.md`), which the maintainer has not confirmed (the maintainer,
2027-01-01). Where that page reads a folder and its archive, the list is one file with its section Archived, as above.

1. **The parts** stand with semicolons between them, each at most once and in any order: the conditions, open or closed,
   by, count. With no condition every item is meant; with neither open nor closed, both.
2. **Conditions** are joined all by and, or all by or, never both in one query.
3. **A condition** is a field, a comparison and a value: "Order below 10". The field is named by its title, ending before the
   first comparison after which the words name a field. Capitals and small letters are the same in every word.
4. **A level below a field** comes after a full stop, and is compared as a text. A full stop that is part of a title is
   written twice.
5. **by** names fields with commas between them, each with descending after it or not: "by Release, Order descending".
   Where the first field is the same the second decides, and so on, then the title in Windows' order of names, then the
   item's place in the list. Without by, the open items come first, each half by title.
6. **count** alone asks for the number and not the items.
7. **The comparisons of each type**, and no others:
   1. a check: is true, is false;
   2. a choice: is, is not, is empty, is not empty;
   3. a number: is, below, above, is empty, is not empty;
   4. a date, and a date and time: is, before, after, is empty, is not empty;
   5. a text, and a level below a field: is, is not, has, has no, is empty, is not empty;
   6. a long text and a link: has, has no, is empty, is not empty;
   7. a password: none, and nothing is ordered by it.
8. **is** compares the whole value, without the blanks at the ends of either, and **has** finds the text anywhere in it, over
   the end of a line too. **is not** and **has no** are every item for which the other does not hold, an empty value among
   them. **is empty** is no value, or blanks alone.
9. **below** and **above** leave out the number itself; **before** and **after** include the day, or the moment, that is
   given.
10. **A date** is written 2027-01-31, today, or +3 and -3 for days from today, and in no other form: not tomorrow, not a
    weekday, not 31 January. A date and time is 2027-01-31T14:00, or a date. Compared with a date it is compared by its day,
    with a date and time by its minute, and where it holds a date alone it is that day's midnight. A number has a full stop
    for its fraction.
11. **A choice** is one of its options. One that starts with the word Not is read whole first.
12. **A field an item does not hold** is read as empty, and a check as false. **A value that is not of its field's type**, such
    as a word in a number, is not empty, and no comparison of a number, a date or a date and time holds for it. A check is
    true only where it holds true itself. A choice is compared by its text, so a value that is not among the options is none
    of them.
13. **Double quotes** stand around a value that holds and, or, a semicolon or a double quote, which is written twice inside
    it.
14. **What is refused** is refused whole, with nothing run, in one sentence. Nothing is guessed. The sentences, with the
    words of the query in question in them:
    1. an empty query: "The query is empty: write a condition, such as Release is 6.1, or open for every open item.";
    2. an empty part: "A part between semicolons is empty: write a part there, or take the semicolon away.";
    3. a part said twice: "The query says open or closed once.", "The query says count once.", "The query says by once:
       name every field to order by in it, with commas between them.", "The query has one part of conditions: join them
       with and, or with or, in that one part.";
    4. and mixed with or: "A query joins its conditions all with and or all with or, never both.";
    5. a condition left out: "A condition is missing before and.", "The query ends with or: a condition is missing after
       it.";
    6. a field the list does not have: "Urgency is not a field of this list; its fields: Title, Done, Started, Priority,
       ...";
    7. no comparison: "Release 6.1: no comparison in it; a condition is a field, a comparison and a value, such as Release
       is 6.1.";
    8. an empty level: "Details.: A key is a field's title, with a full stop before each level below it; a full stop in a
       title is written twice.";
    9. a comparison the field does not take: "Done is a check: it takes is true and is false.";
    10. no value: "Order below: the value is missing.";
    11. a value not of the field's type: "Priority: Urgent is not one of its options: High, Normal, Low.", "Done: Not true
        or false: yes.", "Order: Not a number: three.", "Started: Not a date: tomorrow. A date in a query is 2027-01-31,
        today, or +3 or -3 for days from today.", and for a choice with none, "Priority: This choice has no options";
    12. double quotes: "A double quote is not closed: a value in double quotes stands alone, with a double quote inside it
        written twice.", "Title: a value in double quotes stands alone, with a double quote inside it written twice.",
        "Title: the value is empty; for a field with no value write Title is empty.";
    13. by alone: "by: name the fields to order by, with commas between them, such as by Order, Title.".

## What stays

Each of these stays, as today's axList does it, where nothing above says otherwise:

- **Find in every list** (Ctrl+Shift+F): words are typed, and the items that hold all of them are the result. Here,
  in Filter and in a query each character is itself: no character is a wildcard, and no regular expression is read.
- **Queries**, above.
- **Filter** shows only the rows whose name holds a text. It has no key. While it is on, "filtered" is said before the
  list's name as the user enters the list (the maintainer, 2026-11-13 and 2026-12-21).
- **Sort** is by the list's own order, by name, by due date, or by order of work. Nothing is sorted until the user sorts. In
  it and in a query a choice goes by the order of its options, never by the alphabet; a number and a date by value; what
  is not done before what is done; a text in Windows' order of names. An empty value, and one that is not of its field's
  type, comes last, also when descending.
- **The history of a list's changes**, where it is on, holds each change of a field with its time and the value before and
  after, and each item made, removed or moved. An undo is a line of its own, and an item is followed through its renames
  (the maintainer, 2026-11-22).
- **The review of due items**, above.
- **The action keys**: a list has nine actions of its own, on Ctrl with 1 to 9, as the list's settings give them.
  Ctrl+Shift with the number is the reverse of that action, where today's axList has nine more actions (the maintainer,
  2027-01-01). An action's row names its reverse; where it has none, Ctrl+Shift with the number plays the edge sound (the
  assistant's). Ctrl with a number is the action keys alone. A new list has no action on a number until the user gives it
  one, or its pattern brings it (the assistant's).
- **An action that moves an item or opens something** says at its first press what it does, and does it at the second, until
  the user has accepted that action. One that only sets a field is never asked about, since Ctrl+Z takes it back (the
  maintainer, 2027-01-01).
- **Export**, which is Export a copy, above.
- **The approval of outside reports**, below.

## The approval of outside reports

Approve and Decline on an entry that waits, with a passphrase of its own, and never for a program
(`docs/axKit/outside-reports.md`). The numbered lines are the assistant's, as today's axList does.

1. The form shows the entry's title, category, item, priority and proposal and the whole harm review, and then asks for the
   passphrase. The entry is read in full as the form opens, as a warning is, and the form opens on its first field.
2. A right passphrase signs the entry. The signature, its day and the state are written as one step of the undo, and
   "Approved" or "Declined" is said with the title.
3. The signature is written only if the entry's file is still as it was shown: what is signed is what was heard.
4. A wrong passphrase writes nothing, and nothing of it is counted or logged.
5. The form that makes a key says where the key file will lie.
6. A change of the passphrase asks for the current one first, makes a new key and signs it with the old one. While a change
   is not pinned in the repository yet, the next one is refused.
7. Options, Approval passphrase says the key's fingerprint first, so that the maintainer can compare it with the pinned file
   on GitHub without asking anyone.

## What goes

- Project folders: the folders elsewhere on the disk that are searched for lists. Find in every list stays.
- The Tags headings, which gather the items by words that start with a symbol, such as # or @.
- The level jumps Ctrl+1 to Ctrl+3, and with Shift, in the list of lists.

## Built-in workflows

All fifteen (the maintainer, 2027-01-01):

1. Make your first list.
2. Work in a list day by day.
3. Catch a task before you forget it.
4. Put your lists and items in order.
5. Go through what is due.
6. Make a list that says when you will finish.
7. Know whether you will finish in time.
8. Change many items at once.
9. Keep a search as a list.
10. Find things by name, field and word.
11. Give a list one key for a daily step.
12. Get back what you deleted, and see what changed.
13. Work on a list together with an AI. It comes with axAI.
14. Copy a list to another disk.
15. Keep a list only you can read. It comes with the encryption.
