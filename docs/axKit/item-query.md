# The query over a list of items (specification)

The maintainer, 2026-12-21: "a simple json in flat files query language since we are using simple structured data
structures that should be easily grabbed and searched", and "hopefully the unified flat file json query system will
work everywhere". His answer of the same day: "Write it and build the core". So: one query for every list of items of
the bundle, written here first and built from this page: axTask's lists, the priorities list, a list's own folder
under Archive (the closed items), any other folder of item files with a `list.json`. The items are the files as they
are (docs/axTask/forms-framework.md section 13): no database, no index, no copy; a list stays a folder a person reads in
axFile and a text editor.

The rules are IQ-n. Each has examples over the priorities list, whose fields are Done (a check), Started (a date),
Priority (a choice: High, Normal, Low), Release (a choice: 6.0.0, 6.1, 6.2 and on, 7.0, Later), Order (a number), Next
step (a choice: Build, Measure, Design together, Your decision, Your hearing, Your step, Waits), Waits on (a link), App
and Tags (texts), Estimate (a number), Where it is written (a text), Outcome (a choice: Built, Dropped, Not a fault,
Merged) and Notes (a long text). The field Component, when the list gets it, is read like every other field.

Built: the core, `AxKit.Core/ItemQuery` (tested in `ItemQueryTests`, one test or more for each rule), the form
`tools\item.ps1 query`, which runs the same rules in the script's own words and is held to the core by
`ItemScriptTests`, and axTask's window command Navigation, Query this list, over the list in view (the maintainer's
answer of 2026-12-22, "The window command now"; `docs/axTask/SPEC.md` TK-4.14). Planned, not built, each waiting for
its phase: the query as an argument of axKit Tools' `axkit_task_items` (the count alone, or the titles, in place of
every item whole); a smart list that holds a query; axHelp turning a question into a query.

## IQ-1 A query is one line of text

- **IQ-1.1** A query is one short line a person types and can say: the conditions, then what to look at, the order and
  whether the count alone is wanted, each in words. It is not JSON. Why: the maintainer types it without seeing it,
  on a command line and in a field; a line has one word for each thing and is read back by the screen reader as it
  was meant, where JSON would put braces, quotes and colons around every word, each one spoken and each one a place
  for a fault. A line goes through a command line whole (JSON's double quotes do not survive Windows PowerShell's
  `-File`). And axHelp is later to turn a spoken question into a query: a line close to the question is the short
  step. The items stay JSON; only the question about them is a line.
- **IQ-1.2** One obvious form for each thing: one word for each comparison, one way to write a date, one place for
  each part. What a query cannot say is said by none of its words: there are no functions, no brackets, no patterns
  and no nesting beyond all of these and any of these (IQ-4).
- Examples:
  - `Release is 6.1 and Next step is Build; open; by Order`
  - `App is axTask and Notes has query; count`
  - `Outcome is Dropped; closed`
  - `Component is Item window; by Release` (once the list has the field)

## IQ-2 What a query reads

- **IQ-2.1** A query runs over one list: a folder with its `list.json`, which gives the fields, and, where it is
  there, the list's own folder under Archive beside it, `<the folder above>\Archive\<the list's name>` (the name of
  the list's folder), where axTask's Delete and `tools\item.ps1 archive` put the closed items. Beside them, the items
  of `<the folder above>\Archive` itself, where axTask's Delete put an item before 2026-12-22 and where such items
  stay (the maintainer's answer of that day), that say they are of this list: an item whose `"schema"`, a path from
  its own folder, names this list's `list.json` (`../priorities/list.json`). An item there that names `list.json`
  beside it, as axTask left them, says nothing of its list and is not read by any list's query (axTask's Archived
  items row shows them); a file there that does not read, or names another list, is no item of this list and is not
  counted. Nothing else is read: no folder inside the list, no other list, no file but the `.json` files directly in
  those three folders.
- **IQ-2.2** An item is a `.json` file of the folder that reads as an item: a JSON object that names its
  configuration (`"schema"`). `list.json`, a name that starts with a full stop, and a hidden or system file are not
  items. A file that does not read as an item is passed over and counted (IQ-11.3).
- **IQ-2.3** Every item is read through the list's own `list.json`, the one the query was given, the archive's items
  too: the archive's copy of it is not read. A folder that is an archive (its name, or its parent's, is Archive) is
  queried as it is, every item of it closed, and has no archive of its own.
- **IQ-2.4** Each file is read once for each query, as it is on the disk at that moment: no cache and no index
  (the maintainer's decision of 2026-12-21: "well under a 1000" items; to weigh again only if a list grows huge).
  No limit is set on the number of items, of conditions or of the lines printed.
- **IQ-2.5** A query writes nothing, anywhere.
- **IQ-2.6** A folder that is not there: "The list's folder is not there." A folder without `list.json`: "The folder
  has no list.json, so the fields of its items are not known." A `list.json` that does not read, or is of another
  format: "The list's list.json does not read as a list's configuration (format axkit-list 2), so the fields of its
  items are not known."
- Examples:
  - `open` over `..\axkit-management\priorities` reads the priorities folder and `..\axkit-management\Archive\priorities`.
  - The same query over `..\axkit-management\Archive\priorities` reads that folder alone, and finds nothing: every item there is closed.
  - `Outcome is Merged` finds the closed items in the archive as readily as those still in the list.

## IQ-3 The parts of a query

- **IQ-3.1** A query is parts with semicolons between them:
  - the conditions (IQ-4): none means every item;
  - `open` or `closed` (IQ-9): neither means both;
  - `by` and the fields to order by (IQ-10);
  - `count`: the count alone, without the items (IQ-11).
- **IQ-3.2** Each part at most once, in any order; written in this order in every example. A part that is the word
  open, closed or count alone is that part; a part that starts with the word by is the order; any other part is the
  conditions. Case is not minded in any word of a query.
- **IQ-3.3** Refused, each in one sentence: an empty query ("The query is empty: write a condition, such as Release
  is 6.1, or open for every open item."), an empty part ("A part between semicolons is empty: write a part there, or
  take the semicolon away."), a part said twice ("The query says open or closed once.", "The query says count once.",
  "The query says by once: name every field to order by in it, with commas between them.", "The query has one part of
  conditions: join them with and, or with or, in that one part.").
- Examples:
  - `open; count`: how many items are open.
  - `Release is 7.0; open; by Priority, Order`
  - `closed; by Started descending`
  - `Release is 6.1; Release is 6.2` is refused: the conditions are one part.

## IQ-4 All of these, or any of these

- **IQ-4.1** The conditions are joined all by `and` (every one holds) or all by `or` (one at least holds). The two
  are never mixed in one query: "A query joins its conditions all with and or all with or, never both." There are no
  brackets.
- **IQ-4.2** A word and or or between conditions joins them; inside a value it is written in double quotes (IQ-7.4).
- **IQ-4.3** Refused: "A condition is missing before and.", "The query ends with or: a condition is missing after
  it."
- Examples:
  - `Release is 6.1 and Next step is Your decision`
  - `Release is 6.1 or Release is 6.2; open`
  - `App is axTask or App is axDown; count`

## IQ-5 A condition: a field, a comparison, a value

- **IQ-5.1** A condition is a field's key, a comparison (IQ-6) and, but for is empty and is not empty, a value
  (IQ-7). The fields are the Title and the fields of the list's `list.json` ("item fields"), by their titles as the
  list spells them, case not minded. A field the configuration does not name is not queried, even where an item's file
  keeps a value of that name (forms-framework.md AF-11.3).
- **IQ-5.2** A key is written as `tools\item.ps1 set` writes it (forms-framework.md AF-15.2): the field's title; a
  level below a field after a full stop (`Details.Link`); a full stop that is part of a title written twice (`v1..2`
  for the field v1.2). A level below a field has no type: it is compared as a text (IQ-6.2).
- **IQ-5.3** The key ends before the first comparison word (is, has, before, after, below, above) after which the
  words before it name a field. So a title that holds a comparison word is written as it is: `Where it is written has
  AxKit.Core`. A level whose name holds a comparison word as a word of its own cannot be named.
- **IQ-5.4** An item's file that does not hold a field the list names reads the field's empty value (a check false,
  anything else empty), as the list shows it.
- **IQ-5.5** Refused: a field the list does not have, with its fields ("Urgency is not a field of this list; its
  fields: Title, Done, Started, Priority, ..."); a condition without a comparison ("Release 6.1: no comparison in it; a
  condition is a field, a comparison and a value, such as Release is 6.1."); a key with an empty level ("Details.: A
  key is a field's title, with a full stop before each level below it; a full stop in a title is written twice.").
- Examples:
  - `next step is build` (the field Next step, the option Build)
  - `Where it is written has docs/axTask`
  - `Waits on is not empty; open`
  - `Urgency is High` is refused, with the fields of the list.

## IQ-6 The comparisons of each type, and no more

- **IQ-6.1** The comparisons, by the field's type (forms-framework.md AF-12.1):

  | Type | Comparisons |
  | --- | --- |
  | a check | is true, is false |
  | a choice | is, is not, is empty, is not empty |
  | a number | is, below, above, is empty, is not empty |
  | a date | is, before, after, is empty, is not empty |
  | a date and time | is, before, after, is empty, is not empty |
  | a text, and a type this version does not know | is, is not, has, has no, is empty, is not empty |
  | a long text | has, has no, is empty, is not empty |
  | a link | has, has no, is empty, is not empty |
  | a level below a field | is, is not, has, has no, is empty, is not empty |
  | a password | none: never compared or ordered by |

- **IQ-6.2** What each does: is, the whole value (IQ-8); is not, every item for which is does not hold, an empty
  value included; has, the text anywhere in the value; has no, every item for which has does not hold; before and
  after, a day or a moment before or after the one given, that day or moment itself included, so that the query and
  axTask's smart lists agree (TK-5.2; the maintainer's answer of 2026-12-21); below and above, a number strictly
  below or above; is empty, no value, or a value of blanks alone; is not empty, the rest. A value that is not of the
  field's type (a number field that holds "soon", AF-11.6) is not empty, and no comparison of a number, a date or a
  date and time holds for it; a check is true only when it holds true itself; a choice is compared by its text, so a
  value not among the options is not any of them.
- **IQ-6.3** A date and time compared with a date is compared by its day; with a date and time, by its minute. A date
  and time field that holds a date alone is that day's midnight.
- **IQ-6.4** Another comparison is refused with the ones the field takes: "Done is a check: it takes is true and is
  false.", "Notes is a long text: it takes has, has no, is empty and is not empty."; a comparison without its value:
  "Order below: the value is missing."
- Examples:
  - `Done is false and Started is empty` (open items not yet started)
  - `Order below 10 and Release is 6.1`
  - `Estimate above 4; open; by Estimate descending`
  - `Started after 2026-12-01; by Started`

## IQ-7 The values, as each type writes them

- **IQ-7.1** A check: true or false. A choice: one of its options, case aside, taken in the options' own spelling;
  an option that starts with the word Not is read whole first (`Outcome is Not a fault`; the other way, `Outcome is not
  Not a fault`). A number: written with a full stop for a fraction (2.5). A text, a long text, a link and a level: any
  text.
- **IQ-7.2** A date: 2027-01-31, today, or +3 and -3 for days from today. A date and time: 2027-01-31T14:00, or a date.
  No other form: not tomorrow, not a weekday, not 31 January (the words a person types in axTask's form are the
  form's, AF-15.3).
- **IQ-7.3** A value not of the field's type is refused in the words of a change of the field (forms-framework.md
  AF-15.3), after the key: "Priority: Urgent is not one of its options: High, Normal, Low.", "Done: Not true or false:
  yes.", "Order: Not a number: three.", "Started: Not a date: tomorrow. A date in a query is 2027-01-31, today, or +3
  or -3 for days from today."; a choice without options, "Priority: This choice has no options: add them in axJSON."
- **IQ-7.4** A value is the words after the comparison, up to the next and or or, with one blank between them. A
  value that holds the word and, or, a semicolon or a double quote is written in double quotes, alone, a double
  quote inside it written twice: `Notes has "salt and pepper"`, `Title has "the ""fast"" way"`. A double quote is
  always the start or the end of a quoted value: "A double quote is not closed: a value in double quotes stands alone,
  with a double quote inside it written twice."; "Title: a value in double quotes stands alone, with a double quote
  inside it written twice."; an empty quoted value, "Title: the value is empty; for a field with no value write Title
  is empty."
- Examples:
  - `Priority is high` (read as High)
  - `Outcome is Not a fault; closed`
  - `Started before -30; open`
  - `Notes has "before and after"`

## IQ-8 How a text is matched

- **IQ-8.1** Plainly: every character is itself. Nothing is a pattern, no character is a wildcard, and no regular
  expression is read; `Notes has a.*b (6.1)` finds those nine characters as they are.
- **IQ-8.2** Without regard to case. is compares the whole value with the query's, the blanks at the ends of both
  left out; has finds the query's value anywhere in the value, a line break included in a long text.
- **IQ-8.3** A number held in a text field is matched as it is written; a check's value is the text true or false; a
  value that holds a list or an object is matched as its JSON.
- Examples:
  - `Title has query` (any title with the letters q u e r y in a row)
  - `App is axtask` (finds axTask, not axTaskbar)
  - `Notes has no regex; open`
  - `Tags has #ui`

## IQ-9 Open, closed or both

- **IQ-9.1** An item is closed when its Done is true (the value in its file, whatever the list's configuration
  names) or it is read from an archive (IQ-2); any other item is open.
- **IQ-9.2** `open` looks at the open items alone, `closed` at the closed ones; without either, at both.
- Examples:
  - `Release is 6.1; open`
  - `App is axCalc; closed`
  - `Release is 6.1` (open and closed together)

## IQ-10 The order

- **IQ-10.1** `by` and the fields' titles with commas between them, each followed by descending or not: `by Release,
  Priority, Order descending`. The items are ordered by the first field, then the second where the first is the same,
  and so on; then by title in Windows' own order of names (Item 9 before Item 10), then by the file's path.
- **IQ-10.2** By type: a choice in its options' order (6.1 before 6.2 before Later; a value not among them after
  them); a number, a date, a date and time by their value; a check false before true; anything else by its text in
  Windows' order of names. An empty value, or one not of the field's type, comes after the rest, descending too.
- **IQ-10.3** Without by: the open items first, then the closed ones, each half by title.
- **IQ-10.4** A field the list does not have is refused as in IQ-5.5; "by" alone: "by: name the fields to order by,
  with commas between them, such as by Order, Title."
- Examples:
  - `Release is 6.1; open; by Order, Priority`
  - `open; by Release, Order`
  - `closed; by Started descending`

## IQ-11 What is said

- **IQ-11.1** One line for each item, in the order: open or closed, then each field the query names (its conditions,
  then its order, each once) with the item's value, "empty" for none, then a colon and the title (the file's name
  when the Title is empty). The Title and a long text are not repeated in the line. For example: "open, Release 6.1,
  Next step Build, Order 15: axTask: a query over a list's items by a field's value, ...".
- **IQ-11.2** The last line is the count: "3 items match: 2 open and 1 closed.", "1 item matches: 1 open and 0
  closed.", or "No item matches." An empty result is said by that line alone; it is no refusal.
- **IQ-11.3** Files passed over are said in the same line: "3 items match: 2 open and 1 closed; 1 file does not read
  as an item and is passed over."
- **IQ-11.4** With `count`, the last line alone.
- Examples:
  - `Release is 6.1; open; count` gives one line, such as "24 items match: 24 open and 0 closed."
  - `Outcome is Dropped; closed` gives "closed, Outcome Dropped: ..." for each, then the count.
  - `Release is 9.0` is refused: 9.0 is not one of Release's options. `Release is Later and App is axPreview` may give "No item matches."

## IQ-12 What is refused

- **IQ-12.1** A query that does not read is refused whole, nothing run, in one sentence that names what is wrong and
  how it is written (IQ-2.6, IQ-3.3, IQ-4.3, IQ-5.5, IQ-6.4, IQ-7.3, IQ-7.4, IQ-10.4). `tools\item.ps1 query` prints it
  after "Not run: " and ends with 1; a query that ran ends with 0, whatever it found.
- **IQ-12.2** Nothing is guessed: a field is found by its title, a value by its type, and a query that could be read
  two ways is refused rather than read one of them, but for the two written rules (IQ-5.3, IQ-7.1).
- Examples:
  - `Priority is Urgent`: "Priority: Urgent is not one of its options: High, Normal, Low."
  - `Notes is regex`: "Notes is a long text: it takes has, has no, is empty and is not empty."
  - `Release is 6.1 and App is axTask or App is axDown`: "A query joins its conditions all with and or all with or, never both."

## IQ-13 Where it is built

- **IQ-13.1** `AxKit.Core/ItemQuery`, pure but for the reading of the files: `Parse` (the line read against a list's
  configuration, or the refusal), `ListOf` (that configuration, or IQ-2.6's sentence), `Answer` (the list and its
  archive read, `NamesConfiguration` for the Archive's own items, the query run), `Run`, `Lines` and `Parts` (an
  item's line before its title). `ItemQueryTests` holds the rules on lists a test writes in a temporary folder.
- **IQ-13.3** axTask's Navigation, Query this list (`docs/axTask/SPEC.md` TK-4.14): the line typed in a notice's
  field, refused there in the sentences above, run over the list shown with `Answer`, its items in the window's list,
  each its title and then its line's parts; with count, or with nothing found, the count's line alone.
- **IQ-13.2** `tools\item.ps1 query -Query <the query> [-List <folder>] [-Only open|closed]`, over the priorities list
  or the folder -List names; -Only is open or closed written in the query. `ItemScriptTests` runs it over one list
  beside the core and holds the two to one result, every line and every refusal word for word.
