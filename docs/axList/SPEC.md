# axList — Specification

axList is an app of the axKit bundle (`docs/axKit/SPEC.md`): tasks and lists as a folder of small JSON files, for a
blind developer who uses the NVDA screen reader. It is an item app: its window, keys, field types and file format are
the shared ones of `docs/axKit/item-apps.md` (cited as IA-n.m and not repeated), and this document holds only what is
axList's own. axList is every list, from a plain one to full task management.
Requirements are numbered `TK-n.m` and decisions `TK-Dn`. In axList's code and documents, "SPEC.md" means this file.

## 1. Summary

A folder of lists: `Home\`, `Shopping\`, `Course plan\`, each item a file such as `Home\Fix the tap.json`, one level
deep (TK-D4). The top level is in sections (TK-3a): **Smart lists** (All tasks, every task not done from every list
by due date, and the saved filters), **Your lists**, the user's own sections, and **Archived lists**; Ctrl+Shift+Up and
Ctrl+Shift+Down move between them. Right or Enter goes into a list, Left back to the sections; Enter on an item opens
its form (TK-4.0a), and Tab goes to its fields in the detail pane (Ctrl+Tab, Ctrl+Shift+Tab and F6 switch the panes
too, the bundle's keys, AX-8.2).
Ctrl+Enter marks a task done; Space selects an item, and Ctrl+Enter, Delete and a list's actions then act on all the
selected ones (TK-4.4, TK-4.7).

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`; the detail is at the end of section 8.

- **Becomes**: itself, axList, with sections inside a list. Its actions that run a program or fill in a command move to
  axWorkflow: an action names a workflow and holds no command of its own.
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary. A window with an encrypted list unlocked is closed to programs whole.
- **Keeps** (rule 7): each list in one file, a zip of its items, plain or encrypted, with an extension of axList's own,
  kept in the folder the user chose, its archived items in it.
- **Leaves it**: the name of a workflow and the item's values, to axWorkflow; a link in an item, to the browser, at the
  user's own key (the assistant's recommendation, theirs to change).
- **The hold** (rule 6): the whole list is held from opening to closing. The item the user is on changes only by the
  window's commands; any other at once, under the window's permission.

**The window of release 6.** The maintainer's walks through axList of 2026-12-31 and 2027-01-01, approved and not built;
it is heard once more on the bench before the build. The pieces' own keys are `docs/axKit/pieces.md`'s, "List" and "Navigator". The
sections below tell what is built today; where they say otherwise, this list is what is built next.

- **The list is all there is.** There is no detail pane. F8 reads an item's details as information, and Enter opens its
  form, where Ctrl+Enter saves and Escape drops the changes. Ctrl+Tab plays the edge sound.
- **The start** is the list used last, on the row that was left. Left goes to the lists, in sections of the user's own
  of one level, and Right goes into a list.
- **What a row says** is set in each list (the maintainer, 2027-01-01): the field "Type what a row says" in Settings of
  this list. It holds names of fields with commas, at first "title, state, due". Any field of the list can be named, in
  the order it is heard, but the title always comes first. A value that is empty is left out. A name that is no field of
  the list is refused at the save, and the message names it. The row shows the same words as are spoken. F8 on the list
  reads which names it has.
- **What is said as a list opens** is set in each list too (the maintainer, 2027-01-01): one line, after the row, when
  something is due. The form of the setting is the assistant's: the field "Type what is said as the list opens" in
  Settings of this list, names with commas, at first "overdue, today". It also takes "next 7 days", and "late" in a list
  with estimates. Left empty, nothing is said. A name that is not known is refused at the save, and the message names
  it. What counts nothing is left out.
- **The headings above the lists** are Your lists, Gathered and Archived lists, in this order at first. The user changes
  the order in the moment (the maintainer, 2027-01-01): Alt+Shift+Up and Alt+Shift+Down move these headings as they move
  a section. axList remembers the order, Archived lists stays last, and there is no setting for it (the assistant's).
- **The title** ends in the list's full path, as the maintainer asked on 2026-11-26, and says "Permissions: <mode>", as
  every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **Ctrl+N** types a new item in place. **Ctrl+Enter** marks one done. **Space** selects.
- **Where a new item lands** is a setting of each list, at the top or at the bottom, both as today and the bottom at first
  (the maintainer's ask; TK-4.10).
- **Ctrl+Shift+N** makes a new container where the user is: a list among the lists, a section inside a list. It says what
  it is making (the maintainer, 2027-01-01).
- **A new simple list** keeps its dates, as today: Done, Start, Due and Estimate (the maintainer, 2026-12-03; TK-4.1).
- **Delete archives** without a question, and Ctrl+Z takes it back (bundle AX-8.20). Ctrl+Delete deletes as Delete does,
  and Clear filter is a menu command beside Filter, with no key (the maintainer, 2027-01-01). An archived item stands in
  the section Archived of its own list, the last one, shown only while it holds something. There is no Archive folder.
- **Ctrl+M** moves an item to a section and **Ctrl+Shift+M** to another list. **Alt+Up and Alt+Down** move the item,
  and with Shift the whole section.
- **The menus** keep the strict order of the groups, with Exit always last (the maintainer, 2027-01-01). In Actions, New
  item is the first row. Context on an item has Open first and Done second, as its main action, and it has Move, Read and
  Edit as submenus (the maintainer, 2026-12-24).
- **The review of due items** (Ctrl+D) has four answers and starts on the first: Leave it, Mark it done, Move its date,
  Raise its priority to High. Mark it done is the maintainer's, 2027-01-01; the order is the assistant's.
- **Context on a list** holds its settings and Fields and actions: a list of them, with a small form for a field and
  one for an action. A list is no longer opened as JSON.
- **A saved search** takes the smart list's place. The user runs a query or a search, and Save as a list in Context
  keeps it. Delete removes it. To change one, it is run again and saved under the same name. It is never a file to edit,
  and saved searches are not grouped by their first word: the user puts them into sections with Ctrl+M.
- **Add a list from elsewhere** takes a list from any folder and remembers it, in place of Top folder and Recent top
  folders (TK-4.5a).
- **What goes besides**: project folders (section 7b, but for Find in every list), the Tags headings (TK-5.5) and the
  level jumps Ctrl+1 to Ctrl+3 in the list of lists.
- **What stays**: Find in every list, queries, filter, sort, the review of due items, the action keys, export, and the
  approval of outside reports.
- **Ctrl+Shift+Period**, from any program, opens a search over the lists, and starts on the one used last (the maintainer,
  2027-01-01). Enter opens the list. Shift+Enter adds the selected text to it as an item, and the user stays where they
  were. Ctrl+N opens the form for a new item.
- **Built-in workflows**, all fifteen (the maintainer, 2027-01-01):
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
- **Everything starts fresh** (bundle AX-5.14): no older list or folder is read or converted, and none is deleted. The
  development list alone moves, by the tools.

## 2. Goals and non-goals

- **G1 Tasks with dates.** Start and due dates as dates, done as a check, notes, priority, links to other items.
- **G2 One view of everything to do.** All tasks and the smart lists, read from the files every time.
- **G3 The files are the truth.** Every item can be opened in axJSON (Ctrl+J), changed by a script or an AI system,
  and synced by whatever syncs the user's files (bundle B-15). This holds until a list is one file held by its window
  ("In 7"); then a program changes an open list through the window.
- **G4 As simple as axFile.** The shape of IA-2, nothing more in the first version.
- **Non-goals for the first version.** Reminders that sound at a time, rules that act on their own (TK-6), recurring
  tasks, sharing. The format leaves room for them.

## 3. Scenarios

1. Start axList on the folder: "Lists, axList (axKit Tools: none) window", then "Lists, 4 lists list, Your lists, heading level 1, 2
   lists". Down: "Home, list, 2 items". Ctrl+1: "Smart lists, heading level 1, 1 smart list"; Down: "All tasks, 5 not
   done".
2. Type `h`: "Home, list, 2 items". Right: "Home, 2 items, Fix the tap, due 30 October". Tab: "Fields of Fix the tap,
   Title, text, Fix the tap". Down: "Done, check, not done", then "Due, date, 30 October 2026, Friday".
3. Enter on Due opens the item's form, "Fields of Fix the tap", with the focus in Due's box (TK-4.0a), its value
   not selected; Ctrl+A, type `2026-11-02`, Enter: "Saved", and the focus is back on "Due, date, 2 November 2026, Monday".
   Shift+Tab: "Fix the tap, due 2 November".
4. Ctrl+Enter: "Done: Fix the tap". Ctrl+Z: "Undone: Done: Fix the tap".
5. Ctrl+N, type `Call the plumber`, Enter: "Added Call the plumber", with the list's new-item fields (Done, Due).
6. Left: "Lists, 4 lists, Home, list, 3 items". Alt+0, All tasks: the tasks not done of every list, the soonest due
   first, each read with its list, "Call the plumber, in Home".

## 3a. The top level under headings

- **TK-3a.1 The headings**, in this order, each a row of one shape, "Smart lists, heading level 1, 3 smart lists"
  (TK-D13):
  - **Your lists**, level 1: the lists in no section of the user's own, by name; then a heading of **level 2 for each
    section of the user's own**, by name, each with its lists ("Jobs, heading level 2, 2 lists"). With no list at all:
    "Your lists, heading level 1, none: Ctrl+Shift+N makes one". An empty section of the user's does not exist.
  - **Projects**, level 1, while project folders are set and the user's own folder is shown ("Projects, heading level
    1, 2 project folders"): a heading of level 2 for each project folder, with the projects found under it (TK-7b.3).
  - **Smart lists**, level 1: All tasks, then the user's smart lists whose first word no other shares (TK-5); then a
    heading of level 2 for each first word two or more share, holding them (TK-5.2a); then **Tags**, level 2, only
    when the tasks hold any, with a heading of **level 3 for each symbol** (TK-5.5).
  - **Date lists**, level 1: Overdue, Due today, Due in the next 7 days, No due date (TK-5.4).
  - **Archived lists**, level 1, only when the Archive holds any: the lists in the Archive (IA-D4), a list archived
    whole and a list's own folder that Delete puts its items into ("Home, list, 2 items"), then one row "Archived
    items, 4" when the Archive holds items of its own (put there by Delete before 2026-12-22, and kept there), which
    opens like a list.
- **TK-3a.2 Moving by heading** in the navigator: Ctrl+Shift+Up and Ctrl+Shift+Down go to the heading of any level
  before or after the selection (bundle AX-8.18: Ctrl+Shift with an arrow moves by the parent, the section of a
  list's rows); Ctrl+1, Ctrl+2 and Ctrl+3 to the next heading of level 1, 2 or 3, Ctrl+Shift+1, Ctrl+Shift+2
  and Ctrl+Shift+3 to the one before, at a top level only (in a list, Ctrl+1 to Ctrl+3 are the list's action keys,
  TK-7a.1; TK-D14, TK-D20). Alt+0 is All tasks (TK-D21). NVDA reads
  the heading's row as the selection moves; with no heading further, the edge sound. A typed letter finds a row by its
  name as in every list. On a heading, Right and Enter play the edge sound and say "A section: Down goes into it";
  Down goes on to its first row. In the detail pane of a heading: its row and what it holds. (In an edit control
  Ctrl+Shift+Up and Ctrl+Shift+Down move by paragraph, AX-8.19; the navigator is a list, so they move by heading
  there, the same idea.)
- **TK-3a.3 A list's section** is the field Section (`text`) of its details (`list.json`), always shown first in the
  detail pane of a list, empty for Your lists. Enter on it changes it as any field; **Context, Move to section**
  (Ctrl+M) opens one form (bundle AX-8.10), "Move <list>": the list "Choose the section" with Your lists, the sections
  there are and "A new section", then the field "Type the new section's name, when you chose A new section", then Move
  and Cancel. Enter or Ctrl+Enter moves the list; a new section without a name, or with a name a section has, is said
  with the focus in the name's field and the form stays. A new
  list (Ctrl+Shift+N) joins the section of the row selected. A section is renamed by moving its lists.

## 4. axList's part of the shared shape

- **TK-4.0 The files** (`forms-framework.md` sections 11 and 13 are the specification, AF-n.m, and
  this section is axList's part of it). A list's `list.json` is its configuration (`axkit-list 2`): its details, the
  fields of its items in their order, its actions. An item's file is its names and values with `"schema"`, the link to
  that configuration; everything of a field but its value is the configuration's. An item shows its Title and then
  the configuration's fields: a field its file does not hold is shown empty and written with its first value; a value
  the configuration does not name is kept, not shown among the fields, and named in the item's last line ("2 more
  fields kept: Sprint, Old priority", Enter reads them; AF-11.3, AF-11.4). The field commands that changed one item's
  fields (new, rename, remove, move) are not in axList's Field menu, and their keys in the detail pane of an item's
  fields (Ctrl+N, F2, Delete) are keys with no command there: the sound of one, and nothing said or changed (the
  maintainer's decision of 2026-11-23, "Remove the keys there"); the fields are the list's configuration's. Ctrl+J on a list is **Edit the list's configuration**: the
  file in axJSON, written first with the fields its items hold when the list has none (AF-11.1); back in the window,
  one line says what it holds now ("The list's configuration changed: 5 fields, 2 actions") or that it does not read.
  A configuration that does not read (AF-11.7) is said in the list's row ("its configuration does not read"), with the
  level ("The list's configuration does not read: it is not JSON at line 12. Ctrl+J opens it") and in the details;
  the list's items are then shown with every value as text and nothing in the list is changed, as for an item whose
  configuration is not there (AF-13.4). A list of the earlier format (`axkit-list 1`, items of `axkit-item 1`) is not
  read: its row says "earlier format: Enter converts it", the gathering lists leave it out and say so in their name,
  and Right or Enter asks once, with Convert, Convert all such lists and Cancel; the copy goes among the Archived
  lists as "<name>, before conversion", and the conversion is one step for Ctrl+Z (AF-13.6). A list of the format now
  that holds an item of the earlier format, whose "item fields" is no list, is not converted: Convert says "The list's
  item fields are not a list: Ctrl+J opens its configuration in axJSON to mend", and nothing is written (AF-13.6).
- **TK-4.0a The item's form** (AF-14.1, AF-14.2). Enter on an item in
  the navigator opens "Fields of <item>", a form of the bundle's (AX-8.10): one standard control for each field of
  the item as its list's configuration gives it, the Title first, the focus in the title's box, with the form's sound and "Fields of <item>, form" (bundle AX-7.11); its explanation, read on F7, ends
  with the line of the fields the item keeps. A text and a number are a box of one line, a long text a box of
  several lines, a check a check box named by the field, a date and a date and time a box whose name says what it
  takes ("Type Due: a date such as 2026-11-30, today, tomorrow, +3 or a weekday; empty for none"), a choice a list of
  its options ("Choose Priority"; with "Not chosen" first while the field holds none of them), a link a box for the
  other item's title. Ctrl+Enter or Save, and Enter from a box of one line, a list or a check box, saves every field
  that was changed as one undo step, said once: "Saved" (the item and what changed are heard as the list reads the
  item the focus goes back to; the maintainer's choice of 2026-11-24, so that the title and the changed fields are
  not heard twice); nothing changed says "Nothing changed". A changed Title renames the item's file, the links following, as F2 does.
  A value a field does not take is said with its field's name and the focus in its box, and the form stays. A
  control left as it was changes nothing of its field, so a value the form cannot show as it is (a link whose item
  is gone, a value of the type the field had before, shown as text) is never rewritten. Escape leaves and nothing is
  changed. Enter on a field of an item in the detail pane opens the same form with the focus in that field, and the
  focus comes back to that field after it; the detail pane keeps its one-key changes (Space, Right and Left), and
  Enter on a list's own details still changes the one detail in a notice. Not in the search's level, where Enter
  opens the found item where it lives (TK-7b.4), and not on an item whose configuration is not there, which Enter
  shows in its fields in the detail pane. The rules are `AxKit.Core/ItemFormRules`; the window's side is
  `TaskForm.ItemForm.cs`.
- **TK-4.0b One way to change an item by name** (`forms-framework.md` section 15, AF-15). Every
  value of an item changes through `AxKit.Core/ItemChange`: the form and the detail pane's one-key changes, Ctrl+Enter's
  Done, a rename, a list's actions and Set fields, the links that follow a move, a new item's title words and Created,
  and the new item of axKit Tools. A key is a field's title, case aside, a level below it after a full stop; the value is
  checked against the field's type, and a refusal names what the type takes. Every field is changed in the window
  through the form (Enter, three steps: open, change, Enter) or the detail pane, so no command is added for it; the
  priorities list's tool has the same rules (`tools\item.ps1 set`, AF-15.5).
- **TK-4.1 The default fields.** A list made in axList with New list (Ctrl+Shift+N, one question, the list's name) is
  the simple list: Done (`check`),
  Start (`date`), Due (`date`) and Estimate (`number`, hours of work, TK-4.13), empty, no actions, its section the
  row's (TK-3a.3) and `"template": "Simple list"` among its details (TK-4.1b). A folder with no `list.json` and no item
  gets these same fields, its configuration written in the same step as its first item.
- **TK-4.1b Templates of a list** (the maintainer, 2026-12-03: "i will want this time management system included as an
  axkit template as well for managing my professional responsibilities using the deployed system"; then "the short
  term work is to just have all new lists be simple lists and then the user can tab onto its config pane to change
  it. we should not touch projects yet"). A template is a list's fields, actions and timeline
  settings, by name. The templates are, in this order, **Simple list** (TK-4.1) and the kinds that ship with axKit, by
  name: each kind a list's configuration (`list.json`, the shape of `forms-framework.md` section 11), a file of
  `src/AxList.Core/ListKinds` embedded in the program and named after the file, data and not code, so that a new kind
  is a new file. One function gives them (`AxList.Core/ListTemplates.Choices`), so that a kind of template added later
  (a person's own list saved as one, an item template of the then-action that makes a new item) joins both places
  below unchanged; none of those is built, and nothing of a section or a project has a template.
  - **The Template line.** A list's details (Tab from the list in the navigator) have, after Section, the line
    **Template**, a choice of the templates holding the one the list was last given ("Template, choice, Simple list";
    empty for a list made before 2026-12-03 or by hand). It changes as every choice of the pane: Right and Left to the
    next and the previous, Enter for the list of them. Choosing one **applies** it to the list's configuration: the
    template's item fields and actions in place of the list's; the hours a day and the days worked the template's, or
    emptied where the list had them and the template has none; its name kept in the details as `"template"`; the
    list's Notes, Section, order and history switch as they were. No item's file is touched: a value whose field the
    template does not have is kept and named in the item's last line, and shows again when a field of its name comes
    back (AF-11.3). One step, which Ctrl+Z takes back, said in one line: "Template Responsibilities with dates: 6
    fields, 3 actions" ("Template Simple list: 4 fields, no actions"); then, once, for a template other than the simple
    list whose items have an Estimate and whose hours of work a day are empty, the sentence of TK-4.13: "Days worked:
    Monday, Tuesday, Wednesday, Thursday, Friday. Set the hours of work a day in the list's details to see the
    expected day". A configuration changed by hand afterwards (Ctrl+J) keeps the template's name: the line says where
    the list started, not that it still matches.
  - **New list from a template** (Actions, Ctrl+Shift+T: Ctrl+Shift with T for template, the wider form of making as
    Ctrl+Shift+N is of Ctrl+N, AX-8.18 rule 2; Ctrl+T stays free for a new item from a template): one form, the item's
    form of every item window (AF-14.1), titled "New list from a template", over the window: **Type the list's name**,
    then **Choose the template**, the same choices, starting on the first kind that ships with axKit. Ctrl+Enter or
    Make makes the list in the section of the row with the template applied, as one step ("Made Work:
    Responsibilities with dates", "Undone: Made Work: Responsibilities with dates"), and the same sentence after it;
    Escape leaves and nothing is made. A template's settings are not in this form: they are changed in the list's
    details. Three steps: the command, the name (Tab, a template), Ctrl+Enter.
  - A kind is not one of axTemplate's templates, which are texts put into a field. A list of the person's own is not
    saved as a template: that needs a place for a person's own templates, a command and its question.
  - The first kind, **Responsibilities with dates** (the name is the maintainer's to change: it is the file's): the
    fields Done, Priority (High, Normal, Low; a new item starts at Normal), Due (a date), Estimate (hours of work),
    Waiting on (a text) and Notes (several lines), in that order after the Title; the actions Priority high (Ctrl+1),
    Priority normal (Ctrl+2) and Move its date (Ctrl+3: a form with one date field, "Type the new date", starting on
    the item's date); Sort by, Due date and Order of work, which its Due and Estimate bring (TK-4.12, TK-4.13); in its
    details, the hours a day empty and the days worked Monday to Friday. Nothing of the maintainer's own priorities
    list is in it.
  - Tested in `ListTemplatesTests` (the choices and the form; every kind reads without a passed-over member, its
    actions are understood and set only fields it has, each set action works on a new item; a template applied keeps
    the rest of the list and every item's values; the timeline runs on a list of the kind) and by
    `tests/scripts/axList/32-kinds-of-list.txt`.
- **TK-4.1a The day an item was made** (the maintainer's wish: "we should have a creation date for each item"). A
  list whose configuration names a field titled Created (any case),
  of type `date` or `datetime`, gets today's date in it, or the moment, for every item added, by Ctrl+N or through axKit
  Tools (TK-8.3); a value the tool gives is kept. Nothing fills it later, so items made before the field was named keep it
  empty, and a Created of another type is left alone. `TaskRules.WithCreated`. The record of every change, the
  item's second half, is not built.
- **TK-4.2 A task** is an item of a list whose configuration names a `check` field titled Done: a list of things that
  are not tasks is a list without it (the user's ask: plain lists and checklists, and an easy way between them). "Add
  Done to every item" and "Remove Done from every item" in Actions switch a whole list between the two, in its
  configuration alone (AF-13.3): no item's file is touched, a Done an item holds is kept while the list is plain and
  shows again when it is a checklist again ("Home is a plain list: Done is hidden, and kept in the items that have
  it"; "Home is a checklist already" when there is nothing to switch).
- **TK-4.3 The row summary** (IA-6): the Title, then "done" when Done is true, then "due" and the Due date when there is
  one: "Fix the tap, done, due 30 October". Overdue reads "overdue since 30 October".
- **TK-4.3b Ctrl+N in a list: the title typed in place** (the maintainer's ask: "adding an item should just happen
  in line in the same way editing the title does with f2"). In
  the list shown, Ctrl+N puts a row "New item" where the item will stand, at the top when new items go to the top
  (TK-4.10) and at the bottom otherwise, and opens F2's box over it, empty, named "Title of the new item". Enter with
  a title makes the item, "Added <title>", selected; Enter with nothing typed says "Type the item's title, or
  Escape" and keeps the box; Escape, or the focus leaving the box, takes the row away and says "No item made".
  The quick add is this; the detailed add is the item's form, Enter on it (TK-4.0a). From the top level a notice
  asks for the title (TK-4.3a).
- **TK-4.3c Plain words that fill the date and the priority** (the maintainer's ask; the form of the words his
  choice of 2026-11-25; `AxList.Core/TitleWords`). At the end of a new
  item's title, typed in place or in the notice: a date as the date fields take one (2026-12-01, today, tomorrow,
  +3, a weekday) fills Due, and a word after an exclamation mark fills Priority with the first choice that starts
  with it (!high, !l). They are read from the end, each kind once, in either order, and leave the title; a word is
  taken only when the list has the field (Due a date or a date and time, Priority a choice) and the word names a
  value of it, and never when it would leave the title empty. What is said names them: "Added Buy milk, due 26
  November, priority High". Only a new item's title is read: a rename keeps every word.
- **TK-4.3a Ctrl+N on a list at the top level** (the maintainer's wish: "ctrl+n in axtask when focused on a list
  should insert the task into the list that is in focus"). With a
  list selected among the sections, Ctrl+N asks for the title "In <the list>." and adds the item to that list, made
  as in the list itself; the focus stays on the list, and the window says "Added <title> to <the list>". Ctrl+Z takes
  it back. A list of the earlier format asks to be converted first, as Right does (AF-13.6). On a heading, a smart
  list, a project or the Archive, Ctrl+N still says "Items go in a list: Right on a list, then Ctrl+N".
- **TK-4.4 Ctrl+Enter marks a task done** (the maintainer's decision of 2026-11-22: "we should use space to mean
  select an item everywhere in axkit, so we can use ctrl+enter to mean mark as done in axlist"). Ctrl+Enter, the
  bundle's main action key, toggles Done on a task, in the navigator and from the
  detail pane alike: "Done: Fix the tap", "Not done: Fix the tap"; on an item of a plain list, the refused sound and
  "Not a task"; on a row that is no item (a list, a heading), the edge sound alone. Context, Done or not done, shows the key. With items selected it acts on them (TK-4.7).
- **TK-4.5 The start.** Without a path the window opens the list of the last run, on the row it was left on
  (TK-4.5c). That list is looked at during the
  start only on a drive of this computer (bundle AX-9.5a): elsewhere the top level shows and the window
  says "<path> is on the network and was not opened at start; Right on its list opens it." The top folder itself is
  read on the window's thread wherever it is (TK-D3).
- **TK-4.5a Another top folder, and the ones used lately** (the maintainer's wish: "we should add the open database
  and recent databases"). Session → Top folder… chooses another
  folder of lists with Windows' folder picker; Session → Recent top folders ▸ lists the top folders used before, the
  newest first, "1. Tasks (D:\Lists\Tasks)" as every recent list of the bundle (AX-9.5), without the one in use
  and without one that is gone; "No recent top folders" when there is none. Choosing one opens it as Top folder…
  does: the top level, its undo emptied, "Folder <name>. <the list>". Neither is ever run for axKit Tools: the top
  folder is the window's setting, and a tool's run would have it refused after the user's yes (docs/axKit/mcp.md
  MC-7.0). The list is kept in the settings file
  (`recentFolders`, at most ten, `RecentPaths`); a folder joins it when axList leaves it for another and when it
  is opened, by either command or from the command line. Both commands are marked act for axKit Tools, since they
  change the folder axList works in (MC-D12).
- **TK-4.5b A folder of axKit's own is never the top folder in the settings.** One rule, wherever the settings' top
  folder is written or read (`TaskSettings.KeptAsTopFolder`, the path as written, nothing asked of the disk): a folder
  in axKit's own folders is never axList's top folder in the settings. A start on such a folder (Help, Your reports
  opens the saved reports so), a start on an item's file in one, and Session's Top folder… or Recent top folders
  choosing one show it as the top of that window alone, a start folder of its own: it is not written into the
  settings nor joins the recent top folders, and the list open in it is not remembered. A saved top folder the rule
  refuses (an axList before this rule wrote the reports so) is not used at a start: the first recent top folder the
  rule keeps, else the default folder, is the top folder and is written in its place, with one line in the log and
  nothing said, the title naming the folder (`TaskSettings.MendTopFolder`). So the next axList started without a
  folder opens the user's own lists, and only the window on that folder serves no tool (docs/axKit/mcp.md MC-7.0a).
  A window on a start folder of its own (`TaskSettings.IsStartFolderOfItsOwn`: neither the user's top folder nor a
  project found) is the user's to work in as his own top is: Find in every list searches that folder too, beside his
  own lists and the projects, and a hit in it opens in it; Left at its top does nothing, with the edge's sound. Its
  top has no Projects sections, its smart lists gather its own items alone, and its close puts the user's own top
  folder into Recently closed, as for a project entered (TK-7b.3).
- **TK-4.5c A list opens on the row it was left on** (the maintainer's answer of 2026-12-14: "Yes, remember the
  row"). Right or Enter into a list, and the start that opens the list of the last run, select the item the user was
  on when he last left that list, in the place of its first row and with the same words: "Shopping, 3 items,
  Washer", nothing more. Where that item is gone (archived, moved, renamed, or hidden as done) the list opens on its
  first row. A list is left when the navigator shows another level (Left, Alt+0, a search, another top folder) and
  when the window closes; then the item it was on is kept in axList's settings file (`rowsLeftOn`, through
  `KeepRecent`, the settings' one way of writing a member; `TaskSettings.RememberRow`): the list's folder as a full
  path and the item's file name ("Fix the tap.json"), never a row number, the list left last first, at most 50 lists
  (`TaskSettings.RowsKept`), the oldest dropped. Nothing is written into a list's own folder. Every list that is a
  folder keeps its row: the user's own, a project's, an archived list and Archived items. A smart list, a date list,
  a tag's list and the search open on their first row: their rows come from many lists and change as tasks are done.
  Nothing is kept for a list in axKit's own folders (TK-4.5b), nor in a run through axKit Tools, which changes no
  setting (docs/axKit/mcp.md MC-7). A row the file names that is no plain file name, or a list that is no full path,
  is dropped as the file is read.
- **TK-4.5d The level read again as the window comes to the front** (the maintainer's answer of 2026-12-17: "Read
  again, say when changed"; another program had written two entries into a list while his window showed it). Each
  time the window comes to the front it compares the level shown, as the window last filled it, with the disk now:
  the files' names and their write times. A list is the files and folders right in its folder (its history left
  out); the top level and a smart list are the top folder's files (its smart lists), each list in it as a list is,
  and the Archive with the archived lists in it; the search is the files it found. The folder is read off the
  window's thread; what it finds is taken only while the window still shows the level as it filled it and nothing
  holds it. When nothing differs nothing is read again, nothing is said and the list is not touched. When something
  differs the level is read again on the row the user is on (a row that is gone leaves him where F5 would), the
  selection's marks of the rows still there are kept and those of the rows gone go, and one line is said after what
  the screen reader reads of the window, never interrupting it: "List changed, 2 new", "List changed, 1 changed",
  "List changed, 1 removed", together in that order ("List changed, 2 new, 1 changed, 1 removed"), a part whose count
  is zero left out. They are counted by name: a name not there before is new, a name there with another write time
  changed, a name gone removed, so a rename by another program is one removed and one new
  (`AxList.Core/OutsideChanges`). Nothing is looked at while a notice, a question or a form is open, while a rename
  or a field's change is open in either pane, while work runs or while the projects' refill waits for a notice
  (TK-7b.2): held is skipped, not kept for later, and the next coming to the front looks again. The configuration
  changed in axJSON (TK-4.0) says its own line instead, its fill reading the level whole. What axList writes itself
  is never said: every change of its own ends in the level filled again, which takes the picture afresh, and the
  approval key (TK-9) and the copies of a conversion that failed take it afresh themselves. No timer and no watcher of
  the folder: the look happens as the window comes to the front, nowhere else, and there is no setting. F5 stays as it
  is, and a file changed under an item about to be changed is still caught by the check before every write (IA-5.5).
- **TK-4.6 A damaged item is a row**. A `.json` file in a list that does not read as an item (not JSON, not an
  object, no list of fields, or a file that cannot be opened) is shown and said, never only counted with the files
  not shown, so that a due task whose file broke does not vanish from Due today without a word.
  - In its list it is a row after the items: "<file name>, not readable as an item, Enter opens it in axJSON"
    (`ItemFolder.UnreadableRow`), and the list's name says how many: "Home, 3 items, 1 not readable". Enter or Ctrl+J
    opens the file in axJSON, Ctrl+E shows it in axFile. F2 and Delete say "Not readable as an item: Enter opens it
    in axJSON, Ctrl+E shows it in axFile" and change nothing; Ctrl+Enter sounds the edge, and Space, which selects
    items, says the same sentence. It takes no part in the list's order (TK-4.9): on it
    Alt with an arrow or Page says "This file could not be read; it cannot be moved", an item after which it comes
    moves no further down (the edge sound, nothing written), and Ctrl+Page Down stops at the last item before it.
    Sorted by name it can stand between the items, and Ctrl+Page Up and Ctrl+Page Down still go to the first and the
    last item, never onto it; from it, the key whose item lies the other way sounds the edge. The detail pane holds
    the row's words, what to do, and the file's path. A file that is not `.json` is still only counted (IA-4.6).
  - A list that gathers items (All tasks, a date list, a tag's list, a smart list of the user's) says in its name how
    many files it could not read, "Due today, 2 items, 1 not readable", and ends with one row that says where:
    "1 item not readable, in Home" or "3 items not readable, in Home, Work" (`ItemFolder.UnreadableSummary`), the
    lists in their order. Enter on it says the row again; its detail pane lists the files' paths. The files are
    found in the same reading as the items (`ItemFolder.ReadAll`), so nothing is read twice.
  - The limits: the counts at the top level's rows ("All tasks, 3 not done") do not say it; the Archive is not
    looked at; and the projects' items, read off the window's thread by the look for projects (TK-5.6), are
    gathered without their damaged files, which show in the project's own lists once it is entered.
  - Checked by `tests/scripts/axList/10-damaged-item.txt` and `FolderTests`.
- **TK-4.7 Selecting several items, and what acts on them** (the bundle's selection, AX-8.16, which states the
  keys and the words: this window keeps none of its own). Two words are kept apart: the
  item **you are on**, which the arrow keys choose and NVDA reads, and the **selected** items, which Space marks.
  - **What is selected.** Items, in a list, in a smart list and in what a search found: **Space** selects the
    item you are on, or deselects it again; **Shift+Down, Shift+Up, Shift+Home, Shift+End** select as they move;
    **Shift+Space** selects from the nearest selected item to here; **Ctrl+A** selects every item shown, and
    Actions, Select all does; **Ctrl+Shift+A**, and **Escape** while any is selected, deselect all. Context acts on
    what the keys act on (bundle AX-8.16, the maintainer's word of 2026-12-19): with items selected its first line
    says how many, "2 selected items", and the commands for the item you are on alone (Open its form, Read in full,
    Read with details, Rename, History, the four moves in the list, Approve and Decline, Open in axJSON, Show in
    axFile) are unavailable. A selected
    item's line ends in ", selected", and the status bar's first part says how many are: "Home, 5 items, 2
    selected". A list, a project, a heading and a file that does not read as an item are not selected: Space
    there is refused, the refused sound and why ("Items are selected, not lists: Right goes into this one", "A
    heading: nothing to select"), and Ctrl+A at a top level the same with "No items here to select: go into a
    list, Right". The keys that select many pass over such rows; a Shift key that moves from a selection onto one says
    its words after the move, once, without interrupting and with no sound of its own, and a Shift key pressed
    on such a row whose range reaches no item (a list among lists, a heading before a list) is refused as Space
    is there, the refused sound and the same words, nothing moving (bundle AX-8.16).
  - **How long it lasts.** The selection is one level's: going into a list, back out, to a smart list or to a
    search starts with none. The same level filled again (a change written, F5, done tasks hidden) keeps the
    selected items that are still shown. Nothing of it is written anywhere, and it is not a step for Ctrl+Z.
  - **What acts on the selected items** when there are any, and on the item you are on alone otherwise:
    - **Ctrl+Enter**: the tasks among them done while any of those is not, and not done when every one is, so that
      one press never leaves them mixed and a second takes the first back. "Done: 2 tasks. 1 was done already."
      "Not done: 3 tasks". A selected item that is no task is passed over and counted: "1 selected item is not
      a task"; with no task among them, "None of the selected items is a task" and nothing changes.
    - **Delete**: each into its list's own folder in its own folder of lists' Archive (IA-D4), the links to them kept: "Archived 3 items". Not
      from what a search found ("Open an item where it lives first: Enter. The search archives nothing") and not
      for items in the Archive already.
    - **An action of the list that sets fields or moves** (TK-7a.1a): each item filled from its own values and
      written, "Priority high: 3 items"; all of them moved, "Later: 3 items moved to Later". An action's form is
      asked once, and a move's first press says what it does once (TK-7a.3). One item that refuses (a value its
      field does not hold) stops the action before anything is written.
    - **Ctrl+M, Move to a list** (Context; the move key, which on a list with nothing selected is Move to
      section, TK-3a.3): one form (bundle AX-8.10) named "Move 3 items" or "Move Fix the tap", with the folder's
      lists as a list (the Archive and the items' own list left out, a list of the earlier format too) and "A new
      list" last, then a field for the new list's name, refused as a new list's name is (TK-D4). Enter or
      Ctrl+Enter moves them, the links following: "3 items moved to Later", "Fix the tap moved to Someday". A
      new list is made beside the others with the fields and the section of the list the first item is in, and
      is part of the same step: Ctrl+Z brings the items back and takes the list away again. An item that is in
      the chosen list already stays ("Already in Later" when all are). Not from what a search found ("Open an
      item where it lives first: Enter. The search moves nothing"), and not for a project's item gathered into
      the user's smart lists ("An item of a project is moved inside its project: Right on the project first").
      This is also how what a smart list or a tag's list shows becomes a list of its own: Ctrl+A, Ctrl+M, A new
      list.
    Each is one step for Ctrl+Z ("Undone: Archived 3 items"), and each checks every item against its file as it
    was shown before anything is written (IA-5.5). Several moves are made one after the other, each from the disk
    as the one before left it, so that an item linking to two of the moved items is written right; a failure
    takes back what was done before it and says so (`TaskForm.CommitMoves`).
  - **What stays on the item you are on**, whatever is selected: Enter (its form), F2, F7, Ctrl+J, Ctrl+E,
    the detail pane and its changes, and an action of the list that opens something, runs a program or fills
    axTerminal's field: those are about one thing.
  - **Through axKit Tools** (bundle `mcp.md` MC-7.3): while items are selected, the target of a command asked to run
    is named with both, "Fix the tap, and 3 selected", and a change of the selection between the question and
    the run refuses the run, as a change of the item does.
  - The rules of Done on several and the words are pure code, `AxList.Core/ManyItems`, tested; the window's part
    is `TaskForm.Targets`. Checked by `tests/scripts/axList/20-selection.txt`.
  - Not built: selecting lists at the top level.
- **TK-4.7a Set fields and Clear fields of several items** (the maintainer's choice of 2026-11-24: "the first option is
  what i want, but then we need to give a separate mechanism for clearing fields which can be a separate dialog that
  has a list of all fields and the user can check the ones they want to clear"). Context, **Set fields…** and
  **Clear fields…**, no key, on the selected items or the item you are on, all of one list (items of several lists,
  as a smart list can show, are refused: "The selected items are in several lists: select items of one list, whose
  fields the form shows").
  - **Set fields…** is a form (bundle AX-8.10) titled "Set fields", one control for each field of the list but the
    Title, in its order, every one starting as "leave": a text box empty, a choice on "Leave as it is" before its
    options, and a check as a list of three lines, Leave as it is, Checked, Not checked (a check box has only two
    states). What is filled in is written into every item, each value taken as the item's form takes it (a date as
    today or +3, a link as the other item's title); what is left leaves each item's own value. "Fields set: 2
    items", or "Fields set: Priority: High" for one; "Nothing changed" when everything was left. A value refused
    names its field and keeps the form open.
  - **Clear fields…** is a form titled "Clear fields" with one list, "Check the fields to empty: Space checks or
    unchecks", of the list's fields but the Title; the checked ones are emptied in every item (a text, a date or a
    choice made empty, a check unchecked), "Fields cleared: 2 items". With none checked it says "Check at least one
    field to empty" and stays.
  - Each is one step for Ctrl+Z, and checks every item against its file first (IA-5.5), through the same write as
    a list's set action (`TaskForm.SetFields`). The rules are `AxList.Core/ManyFields`, tested in
    `ManyFieldsTests`; the window's part is `TaskForm.ManyFields.cs`; checked by
    `tests/scripts/axList/28-set-and-clear-fields.txt`.
- **TK-4.8 Filter and sort** (the navigator's, bundle AX-8.17). Options → Filter… shows only the rows of the level whose name contains a text (lists at the top level, items in a list), a heading staying while a row under it passes; Options → Sort by ▸ Name puts the rows in the order of their names, under each heading among themselves, Due date in the order of their Due dates (TK-4.12, offered where items have a Due), and The list's own order puts them back; Ctrl+Delete in the navigator clears the filter. Neither changes a file: the order of a list on disk and its smart lists are untouched.
- **TK-4.9 A list's own order** (the maintainer's ask, "editable lists like axtask should have the ability to be
  reordered"; the keys the maintainer's rule of 2026-11-30 of the unit and its parent, bundle AX-8.18: Alt with an
  arrow acts on the unit, Alt with Page moves it to the top or the bottom of its parent). In
  a list of the user's own, on an item: Alt+Up and Alt+Down move it one place, Alt+Page Up and Alt+Page Down to the
  top and the bottom (the Item menu's Move up, Move down, Move to
  the top, Move to the bottom), each one step for Ctrl+Z: "Moved up: Fix the tap, 3 of 12"; at an end the edge sound
  and nothing else. The order is the list's configuration's member `order`, the items' file names without ".json"
  (`AxList.Core/ListOrder`): the items it names come in its order, the others by name after them. A move among the
  items shown while done tasks are hidden keeps the hidden ones where they were. A rename keeps the item's place;
  an item archived or moved away leaves its name behind, which counts for nothing. Not at the top, in a smart list,
  the search or the Archive: "Items are moved in a list of yours: open one first"; not while the list is sorted by
  name: "This list is sorted by name; its order cannot be changed"; in the fields, the fields are in their list's
  order, changed in its configuration. A list without the member shows its items by name. The moves are the item
  window's, the same in every list (bundle AX-8.18, "The moves of every list"):
  axList says where its order is the user's and writes it (`TaskForm.Order.cs`); a list has no sections, so
  Alt+Shift with the arrows says "This list has no sections"; Ctrl+Page Up and Ctrl+Page Down go to the first and the
  last item.
- **TK-4.10 Where a new item lands** (the maintainer's ask: "a setting to let the user choose to add things at the
  top or bottom of a list"): Options, New items at the top of this list, a check of the list
  shown, its configuration's member `new items`, `"bottom"` at first. At the top a new item (Ctrl+N, an add through
  axKit Tools) stands first, the order written with it; at the bottom it stands last in a list that has an order, and in one
  without, by its name. The configuration's file can say it too, and axJSON edits it (Ctrl+J).
- **TK-4.11 A list's history of changes** (the maintainer's ask of 2026-11-22: "keep a record of all edits with a
  time and the field that was edited and what it went from and what it changed to"): Options, Keep
  a history of changes in this list, a check of the list shown, its configuration's member `keep history`, absent at
  first: a record of what the user does is kept only once he turns it on, and only on this computer. While it is on,
  every change axList makes in the list's items, and every Ctrl+Z, adds lines to `history.jsonl` beside `list.json`,
  one JSON object a line, never rewritten: the local time, the item by its title then, and the field with its value
  before and after, or `made`, `removed`, `moved to` or `moved from` with the other list (the Archive and every
  folder in it named Archive: an item archived into its list's own folder there is "moved to Archive", IA-D4). The
  copy of a list's configuration that Delete leaves in its folder under the Archive keeps no history. A change made outside axList
  (axJSON, a sync) is not in it. Context, Item, History reads the item's lines, newest first, followed back through
  its renames, in a notice: "History of Fix the tap, 2 changes", each line "2026-11-24 18:30, Done: from not checked
  to checked". Turned off, nothing more is written and the file stays. Options, Clear the history of changes in this
  list... (bundle AX-5.12, 2026-12-25: every history off at first, with a clear command) asks "Clear the history of
  changes of Home?" with Clear and Cancel, Cancel the default (Enter keeps the history; Alt+L clears), as Delete in
  axPass asks; Clear removes `history.jsonl` as one step, "The history of changes of Home is cleared", which Ctrl+Z
  puts back as it was, unless a line was added since. A history file that could not be read (too large, no text, a
  folder of its name, held or refused) has no step: the question says so with the reason and that nothing brings it
  back, Clear removes it with no undo, "The history of changes of Home is cleared for good", and a removal that fails
  says "The list's history could not be cleared: " with the system's words. It is offered whether the history is kept
  now or not, so that a history turned off can be cleared; the switch stays as it is, and a list that keeps one
  starts a new file at its next change. It works in a list and in the Archive, where an archived list keeps its
  history file. Without the file it says "Home has no history of changes to clear"; at the top, in a smart list or
  in the search's results, "Open a list of yours first: the history of changes is the list's own". It is never run
  through axKit Tools: the Options menu is withheld from them as settings, and the clear is marked act. The shape is kept plain for the long-term item
  of ids and history (`AxList.Core/ItemHistory`). `history.jsonl` is the list's own file, like `list.json`, and is
  not counted among the files not shown; a move's lines name the item by its Title, as every other line does and as the reading finds them,
  not by its file's name, which differs for a Title with a character a file name cannot hold and for an item kept
  as "name - 2.json".
- **TK-4.12 Target dates: the items whose date has come** (the maintainer, 2026-12-02: "adding a field into axtask next
  to priority that will help flag up things that are time sensitive and request an update about whether it is meant
  to increase in importance as a priority or whether the deadline should be shifted back. this should be a fairly
  simple and lightweight process that we will stabilize as a core feature to help people with executive function";
  `docs/axKit/road-to-6.md` section 5). An item's target date is its **Due** (TK-4.1: a list made in
  axList has it; a date, or a date and time, typed and read as every date is, "31 January 2027, Sunday"). An item is
  **due** when it is not done (a plain item counts as open) and its Due is today or before; nothing else is compared,
  no margin and no threshold.
  - **As a list opens**, by Right or Enter on it, and as the window starts on it (the window's note at its start, the
    kind start-note: no sound), the level's announcement ends with how many of its items are due, once, in the same
    announcement: "Home, 5 items, Buy paint, due 31 December 2099. 2 items are due". Nothing is said with none due,
    nor on a refill, a return from the search, a smart list or the top level.
  - **Actions, Review due items…** (Ctrl+D, D for due, AX-8.18 rule 2; marked change; withheld from axKit Tools, since
    each answer is the person's decision about their own priorities and a run's default button would make it) goes
    through the due items of the list shown, the earliest date first, one question each: a notice titled "Due item 1
    of 2" whose text is the item, its date read out, how far it is and its priority ("Fix the tap: due 2 March 2020,
    Monday, 3 days ago. Priority Normal."), over a plain list named "Choose what to do" that starts on its first line:
    **Raise its priority to High** (one option up in the item's Priority choice, its options in their list's order
    the most important first; an item without a priority goes to the last option; left out where the item has the
    first option already or no Priority choice, so the list then starts on Move its date), **Move its date** (one
    field, "Type the new date", the date as it is and selected, typed as every date is, 2027-01-31, tomorrow, +7, a
    weekday; an empty or wrong date refused in the field), and **Leave it**. Each change goes through the one way an
    item is changed (TK-4.0b) as one step of Ctrl+Z, its words said ("Fix the tap, Priority: High"; "Oil the hinge,
    Due: 1 June 2099, Monday"), and the next question follows; an item done, dated later or gone meanwhile is passed
    over. Escape, in the question or in the date's field, ends the review, nothing more said. After the last, "Review
    done: 2 due items", which waits behind the last answer's words. Three steps answer an item (G7): the question,
    the arrow to the answer, Enter. Outside a list: "Open a list first: the review goes through the due items of the
    list you are in"; with none due, the edge sound and "No item of this list is due".
  - **Options, Sort by, Due date** (TK-4.8) puts the items in the order of their Due dates, the earliest first, done
    or not, and those without a date last, each group in the list's own order; "Sorted by due date". It is offered
    in a list whose items have a Due field and in a smart list, and greyed elsewhere; while it is chosen, the moves of
    TK-4.9 say "This list is sorted by due date; its order cannot be changed".
  - **The line of an item** with a date ends with it (TK-4.3): "due 30 October", "due today", and before today, not
    done, "overdue since 30 October".
  - The rules are `AxList.Core/DueItems`, tested in `DueItemsTests`; the window's part is `TaskForm.Due.cs`; checked by
    `tests/scripts/axList/30-review-due-items.txt`. The priorities list's tool says the same of our own items
    (`tools\item.ps1 list -Field Due`, and the target dates line of `tools\session-start.ps1`).
- **TK-4.13 Time estimates, and what stands before a date** (the maintainer, 2026-12-03: "we should also probably start
  adding time estimates to the items in the queue so we can have a sense of when things might push any deadlines past
  due so we can flag them and adjust priorities to get them done by their deadline", and "mapping this onto a
  timeline should make it very easy computationally to know if there are any deadlines that are likely to be
  missed"). Nothing is estimated by axList: an estimate is typed by a person.
  - **The field.** An item's **Estimate** is a number of hours of work (a `number` field; a list may name another unit
    in its own words, the arithmetic does not care), empty when not estimated. A list made in axList has it next to
    Due (TK-4.1). A list whose items have an Estimate of type `number` has a timeline; any other has none.
  - **The two settings**, the list's own, in its details in `list.json`, written by the person and guessed by nobody:
    `hours a day`, a number above 0 and at most 24, empty at first, and `days worked`, the days of the week that count,
    their English names with commas between them, every day at first (empty or missing means every day). In the
    list's details (the detail pane of a list, TK-3a.3) they show under names that say what to type, **Hours of work
    a day, for the timeline** and **Days worked**, there whether the file holds them or not, and are changed as every
    detail is; a value that does not read is refused with its sentence ("Days worked: Mon is not a day of the week.
    Write the days with commas between them, such as Monday, Tuesday, Wednesday, or empty for every day"; "Hours of
    work a day, for the timeline: 30 is not a number of hours above 0 and at most 24. Type the hours, such as 6 or
    2.5, or empty for none") and writes nothing; the days are written in the week's order.
  - **The timeline.** The open items (a done task is not on it; a plain item is open), in the **order of work**: their
    Priority, the first option of the choice first, those without one last, each group in the list's own order
    (TK-4.9). They are laid end to end from today: each takes its estimate; an item without one takes no time, and is
    counted for every item after it, which says so; each day holds the hours a day when it is a day worked, nothing
    otherwise; today counts as a whole day. An item is expected on the first day by whose end the hours through it are
    worked (today, for work of no hours). An item with a Due is **late on the timeline** when that day is after its
    date, by so many days; one expected on its date has no day to spare. Without the hours a day there are the sums of
    hours and no days, and nothing is called late; settings that do not read give no days either, and say why. No
    other number takes part: no margin, no weight, no threshold. The function takes the hours of work of each day as a
    plain sequence, which the two settings make; a calendar's free time of each day may stand in their place later
    without a change to it (`AxList.Core/Timeline.Lay`, `Timeline.HoursOfDays`).
  - **Where it is said.** **F8, read with details** (bundle AX-8.18 rule 5; the Item menu's Read with details; marked
    read), on an item: its line's words, then its estimate, the work before it, the items before it without an
    estimate, and the day it is expected: "Fix the tap, due 31 January 2027: estimate 3 hours, 12 hours of work before
    it. Due 31 January 2027, expected 14 January 2027: 17 days to spare." or "...: 9 days late."; "Expected 14
    January" for an item without a date; without the hours a day, "Set the hours of work a day in the list's details
    to see the expected day", or the sentence of the setting that does not read. On a done task, "Done: not on the
    timeline"; in a list without an Estimate, "No timeline: the items of this list have no Estimate field"; on a row
    that is no item, the refusal sound and "Read with details reads an item: go to one first". **Options, Sort by,
    Order of work** (offered in a list whose items have an Estimate, greyed elsewhere) puts the open items in the order
    of work and the done ones after them in the list's order, each open item's line ending with its expected day,
    ", expected 14 January"; "Sorted by order of work"; the moves of TK-4.9 then say "This list is sorted by order of
    work; its order cannot be changed". In any order, the line of an item late on the timeline ends with ", late on
    the timeline". **As a list opens** (TK-4.12) the count of the items late on the timeline that are not due yet
    follows the due ones: "2 items are due, 1 more is late on the timeline", or "1 item is late on the timeline".
    **Review due items** goes through those items too, in the same order by date, with the same answers; the question
    of an item late on the timeline is said so first, "Late on the timeline: due 31 January 2027, expected 9 February
    2027: 9 days late. Fix the tap: due 31 January 2027, Sunday, in 59 days. Priority Normal.", under the title "Late
    item 2 of 3" for one that is not due; each question works the timeline out again, so that an item a raise of
    priority put in time is passed over; with any such item the review ends "Review done: 3 items"; with nothing to
    review in a list whose timeline has days, "No item of this list is due or late on the timeline".
  - The rules are `AxList.Core/Timeline`, tested in `TimelineTests`; the window's part is `TaskForm.Due.cs`; checked
    by `tests/scripts/axList/31-timeline.txt`. The priorities list's tool lays our own items by the same rules
    (`tools\item.ps1 timeline`; `list -Field Due` with each dated item's expected day; the target dates line of
    `tools\session-start.ps1` names every item late on the timeline and is then not ok: "decide: raise its priority,
    move its date, or cut what stands before it (tools\item.ps1 timeline)"); `ItemScriptTests` holds the script and
    `Timeline` to one result.
- **TK-4.14 Query this list** (the maintainer's answer of 2026-12-22, "The window command now"; the query is
  `docs/axKit/item-query.md`, IQ-1 to IQ-13, and its rules are `AxKit.Core/ItemQuery`'s alone): Navigation, Query this
  list, in the menu and the command palette, with no key (the find family's are taken: Ctrl+F, the list's find;
  Ctrl+Shift+F, every list's).
  - In a list (an archived one too), and in a query's own level for the list it ran over, a notice "Query this list"
    with one field, "Type the query", starting with the query typed last. The line is IQ's, exactly as
    `tools\item.ps1 query` takes it ("Priority is High; open; by Title"). Enter on a line that does not read is
    refused in IQ's own sentence ("Priority: Urgent is not one of its options: High, Normal, Low."), the field kept;
    an empty one says "The query is empty: write a condition, such as Release is 6.1, or open for every open item.";
    a list without a `list.json`, or one that does not read, is refused as the notice would open, in IQ-2.6's words.
    Escape closes the notice, nothing run. At the top, in a smart list or in the search: "Open a list first: a query
    runs over the list you are in".
  - It reads what IQ-2 names: the list, its own folder under the Archive, and the items of the Archive itself that
    name the list's `list.json`; nothing is written.
  - With `count`, or when nothing matches, the count alone is said and the list stays: "2 items match: 2 open and 0
    closed.", "No item matches." (the latter with the sound of nothing found).
  - Otherwise the items that match, in the query's order, in the search's level (TK-7b.4), said as a level is: "Query
    Priority is High, 2 items match: 1 open and 1 closed, Fix the tap, open, Priority High". A row is the item's
    title, then what IQ-11.1's line says of it before the title ("Old tap, closed, Priority High"). Nothing is said on
    the arrows but the row. Right and Enter open an item where it lives (an archived one in its list's folder under the
    Archive, "Archive, Home, 1 item, Old tap"); Left and Escape go back to the list, on the row it was left on; the
    rows are changed as a found item is (TK-7b.4: F2, Delete and a move say to open it where it lives first).
  - Open to axKit Tools, as Find in every list is: it reads and writes nothing, and its field takes a run's text
    (`docs/axKit/mcp.md` MC-7.9). Built in `TaskForm.Query.cs`; checked by `tests/scripts/axList/43-query-a-list.txt`.

## 5. All tasks and the smart lists

- **TK-5.1 All tasks** is the first entry under Smart lists, always there and never a folder: every task in a list
  (the Archive left out) whose Done is false, the soonest Due first, tasks without a due date after them in title order. A row adds
  "in Home" (TK-5.6). Enter or Tab opens the task's fields as anywhere else; a change is written to the task's own file.
- **TK-5.2 A smart list** is a file `<name>.filter.json` in the top folder, shown after All tasks under Smart lists
  as "Due this week, smart list, 3". Its content is the conditions every shown item meets:

```json
{
  "format": "axkit-filter 1",
  "match": "all",
  "conditions": [
    { "field": "Done", "is": false },
    { "field": "Due", "before": "+7" },
    { "list": "Work" }
  ],
  "order": [ "Due", "Title" ]
}
```

  The conditions: a field equals a value (`is`), a date before or after a date or a day count
  from today, the day itself included (`before`, `after`), a field is empty or not (`empty`), the item is in a list (`list`), a
  text field holds a word (`has`). `match` is `all` or `any`. A condition the app does not know shows the smart list
  as "Due this week, smart list, a condition not understood" and nothing in it. `order` is the fields to sort by, in turn (Due, then Title when it is left out); the items
  without a field, or with it empty, come after the rest. A key is a field's name, or an object that says how:
  `{ "field": "Priority", "by": "options", "descending": true }`. A choice sorts in its options' order by default
  (High, Normal, Low; change the order by changing the options), or alphabetically with `"by": "text"`;
  `descending` turns the order round (the user's ask of 2026-11-10: "fix the sort type on a field so that that is
  adjustable").
- **TK-5.2a Smart lists grouped**: the user's smart lists are grouped by the first word of their
  names. Every first word two or more share, case not minded, is a heading of level 2 under Smart lists, named as the
  first of them writes it ("App, heading level 2, 5 smart lists"), holding them by their full names ("App axDown,
  smart list, 3") in natural order; the groups in natural order after the lists whose first word no other shares.
  Nothing is renamed (TK-D17).
- **TK-5.3 A new smart list** (Actions, New smart list) asks its name, writes `<name>.filter.json` with All tasks'
  conditions and opens it in axJSON to change them; Ctrl+J on a smart list opens it again. The detail pane of a smart
  list says what it shows, how many, and its file; the conditions are written in axJSON, not field by field, until
  the need is heard (a filter is written once and read many times).
- **TK-5.4 The date lists**, built in like All tasks and never files, under the heading Date lists:
  **Overdue** (a Due before today), **Due today**, **Due in the next 7 days** (today to seven days on, both included)
  and **No due date**, each over the tasks not done, read "Overdue, 2". Their order is All tasks' (No due date by
  title). F2, Delete and Ctrl+J on one say it is built in.
- **TK-5.5 Tags**: a smart list for each tag in the Title or a text field (text, long text) of a
  task not done, read "#ui, 3", under the heading **Tags** (level 2, "Tags, heading level 2, 3 symbols"), left out
  while it would be empty. A tag is a symbol at the start of the text or after white space, then a letter, then
  letters, digits, "_" and "-": "@kyle", "#ui", "!urgent", "$budget", "%done", "&team". A symbol is any character that
  is not a letter, a digit or white space, except those that start ordinary prose or Markdown: ( [ { < " ' ` * _ ~ -
  / \ . , ; : = + | (TK-D18). So "(note", "-item", "$5" and an e-mail address are none, and "!" or "?" after a word
  never starts one. Under Tags, a heading of level 3 for each symbol, named so that NVDA says it: "@ at sign, heading
  level 3, 2 smart lists", "# number sign", "! exclamation mark", "? question mark", "$ dollar sign", "% percent
  sign", "& ampersand", "^ caret", "§ section sign", a symbol of no name in axList's table by its code point ("※
  U+203B"); "@" then "#" first, the others in the order they first appear. Under each, its tags in natural order. Two
  tags told apart only by case are one, shown as first seen. "@" names the person a task is assigned to (TK-D19).
- **TK-5.6 Gathered from everywhere**: at the user's own top level, All tasks, the smart lists,
  the tags and the date lists take the items of the user's own lists and of every project found (TK-7b.2)
  together, so that "#ui" in two projects is one list. Each item's row says where it lives: "Fix the tap, in Home" for
  the user's own, "Fix the tap, in alpha / Home" for a project's, as the search says it. A smart list's `list`
  condition names a list of the item's own folder of lists. The item's fields, Done, F2, Delete and its links change
  its own file, in its own folder of lists (a project's item goes to that project's Archive), through the one change
  and its undo. The projects' items are read by the look for projects, off the UI thread (TK-7b.2), and kept; a file
  the window changes itself is read again at once, so that a task marked done leaves Overdue as the key is pressed.
  In a project shown as the top, they gather that project alone (TK-D15).

## 5a. A list for a project's work

The maintainer, 2026-12-20, of the priorities list: "make these decisions into simple field assignments that will help
enforce simple and clear next steps". A list that holds a large project's work in a sequenced plan is an ordinary list
whose `list.json` names these fields; they are plain fields of its configuration (forms-framework.md AF-11.2,
AF-13.3), and nothing of the window knows them: it shows and changes each by its type, as any field.

- **TK-5a.1 The fields**, each a decision written as a value first and a sentence in the notes second:
  - **Release**, a choice: the release the item belongs to, its options in the order of the releases.
  - **Stage**, a choice (the maintainer, 2026-12-25): the stage of the work the item belongs to, its options in the
    order of the work (on the priorities list "1 burn-down" to "7 after 6"); that order is read from `list.json`,
    never typed in a tool. A release has stages once one of its open items holds one.
  - **Priority**, a choice (High, Normal, Low): its weight among the items of one place.
  - **Order**, a number: its place inside its release and stage, the lower first; an item without one comes after
    those with one.
  - **Next step**, a choice, in this order: Build, Measure, Design together, Your decision, Your hearing, Your step,
    Waits. The three that start with Your are the maintainer's steps, each behind an open ask of his.
  - **Waits on**, a link (IA-D3): the item that comes first. Set in the item's form by that item's title, as any link.
  - **Outcome**, a choice set at closing: Built, Dropped, Not a fault, Merged.
- **TK-5a.2 The release in work order** is a smart list (TK-5.2) of the release's open items sorted by those fields:
  `{ "list": "priorities" }`, `{ "field": "Done", "is": false }`, `{ "field": "Release", "has": "6.3" }`, with
  `"order": [ "Stage", "Order", "Priority", "Title" ]` (a choice sorts in its options' order, TK-5.2); an item without
  a Stage or an Order comes after the rest, as TK-5.2 sorts an empty field.
- **TK-5a.3 Who keeps them.** The tools of the maintainer's own list set them where a step happens (`tools\item.ps1`:
  an ask sets the item's Next step and its answer carries it on, done asks the Outcome, set writes a link from the
  words of a title and refuses a circle, new and set take a Stage by the words of one of its options) and say what is
  missing before a release (`tools\open-work.ps1`); they are `docs/axKit/working-process.md`'s, section 6. A list
  without these fields is not touched by any of it.
- **TK-5a.4 The order of work, checked.** Five checks hold the order, over a release's open items (`tools\items.ps1`
  Get-OrderFaults, one function): an open item without a Stage in a release that has stages; an open item whose Waits
  on names an open item of a later stage; a Next step Build while the item it waits on is open; two open items of one
  stage with the same Order. Where the list has the field Tags, the fifth holds every open item of 6.1 to 6.5 to the
  closed list of the plan's tags (sequencing pass one of 2026-12-25, the list itself in `tools\items.ps1` Get-KindTags
  and Get-FlagTags, nowhere else): exactly one kind (#design, #table, #build, #rename, #measure, #decision, #hearing,
  #gate), exactly one place (a unit tag #unit-<stage>-<n> of its own stage, the stage the first word of its Stage
  option without its full stops; #carried; or the kind #gate), and no tag outside the list (the flags #critical-path,
  #parallel, #solo, #carried, #trust, #private). `tools\item.ps1 plan` prints them under the plan, `tools\open-work.ps1 -Release` among the
  plan's fields, `tools\item.ps1 plan -Check` ends with 1 while one is there, and the session's start says
  "order of work: ok" or their count in one line that never fails it. Waits on holds one link, so the checks read one
  item waited on.
- **TK-5a.5 The order of work, held at the commit.** The commit-msg hook (`tools\item-of-commit.ps1`) asks the
  commit's own index what it changes under src before it writes anything. A commit that changes code there (every
  file but a note, .md) is refused, with the item that stands in its way, when an item it names waits on an open item,
  or holds a Stage later than the earliest stage that still holds an open item tagged #critical-path and is not tagged
  #parallel. A commit of documents and data alone is never refused for the order. While an open item tagged #solo has
  a Started date, a commit that changes anything under src is refused unless it names that item or an item of its
  unit, "Item: none" included. An item tagged #gate is closed, by `tools\item.ps1 done` or by a commit's "Item
  done:", only while `tools\trace.ps1 -Gate <its Stage>` passes, the gate item itself not counted. A closing item says
  each item it frees with its kind tag ("Waited on it, now free (#build, Next step Waits): <title>"), and
  `tools\item.ps1 plan -Unit <unit tag>` prints one unit's items in the order of work, which is what a builder's brief
  is written from.
- **Planned, not built:** a key that goes from a link to the item it names; a list shown under headings by the
  options of one of its choice fields (Release, Next step).

## 6. Later: rules (automation)

Recorded so the format has room; not built. A rule rests with axList's own data and is no loose file (rule 7 of
`docs/axKit/apps-of-7.md`); whether in its list's file or in one of axList's waits for the build. It says
**when** (a date field reaches a day, an item is marked done, an item is added to a list), **if** (the same
conditions as a smart list), **then** (set a field, move the item to a list, make a new item from a template, sound a
reminder through the bundle's notices). Rules run only while axList runs, or from the one background process of
layer c, which has no window, when reminders come; that choice waits for the build.

## 7. axList's own keys

On top of IA-3:

| Key | Where | What |
| --- | --- | --- |
| Ctrl+Enter | navigator and detail pane | done or not done, the selected tasks when items are selected (TK-4.4, TK-4.7) |
| Space, Shift+Space, Shift+Down, Shift+Up, Shift+Home, Shift+End, Ctrl+A, Ctrl+Shift+A, Escape | navigator | the bundle's selection keys (AX-8.16, TK-4.7) |
| Ctrl+J | anywhere | open the item, the list's `list.json` or the smart list in axJSON |
| Ctrl+E | anywhere | show the file or folder in axFile |
| Ctrl+H | navigator | hide or show done tasks in this list |
| Ctrl+D | anywhere, in a list | review the list's due items, one question each (TK-4.12), and those late on the timeline (TK-4.13) |
| F8 | anywhere, on an item | read with details: the item and where it stands on its list's timeline (TK-4.13) |
| Ctrl+Shift+T | anywhere | new list from a template, in one form: its name and its template (TK-4.1b) |
| Alt+0 | anywhere | to All tasks (TK-D21; the digits are the action keys, TK-7a.1) |
| Ctrl+1 to Ctrl+9 | anywhere, in a list | the list's action key on the item selected (TK-7a.1) |
| Ctrl+1, Ctrl+2, Ctrl+3 | navigator, at a top level | the next heading of level 1, 2 or 3 (TK-3a.2, TK-D14, TK-D20) |
| Ctrl+Shift+1, Ctrl+Shift+2, Ctrl+Shift+3 | navigator, at a top level | the heading of level 1, 2 or 3 before (TK-3a.2) |
| Ctrl+Shift+Up, Ctrl+Shift+Down | navigator | the heading before or after, of either level (TK-3a.2) |
| Ctrl+M | navigator, on a list | move the list to a section (TK-3a.3) |
| Ctrl+M | navigator, on an item or with items selected | move it, or the selected items, to a list chosen in a form, or to a new one (TK-4.7) |
| Ctrl+Shift+F | anywhere | find words in every list, the user's own and every project's (TK-7b.4) |
| Right, Enter, Escape | navigator, in the found level | open the item where it lives; back where the search started (TK-7b.4) |

## 7a. Action keys

The design is `docs/axKit/reports.md` section 8 (RP-8); the rules axList keeps:

- **TK-7a.1 Action keys.** Ctrl+1 to Ctrl+9 run the action the list's configuration gives the key among its
  `"actions"` (`{ "name": "Later", "key": "Ctrl+2", "does": "move", "to": "../Later" }`; under `"keys"` by digit in the
  earlier format, which the conversion turns into these, the same keys and the same actions, so that an acceptance
  of TK-7a.3 stands; RP-8.1), on the item selected in the navigator: `set` writes fields to values as one undo step
  (a value the item lacked is written; one the list's configuration does not name is kept, AF-11.3), `move` moves the item to a list by a path relative to this one, the links
  following (IA-D3), `open` opens a field's web address in the browser (the user's own act; axList itself asks the network nothing) or
  an app by its verb on the item's file
  (`json`, `file`; `claude` and `terminal` only in a folder on a drive of this computer, RP-8.1). A key without an action: the edge earcon and "No action
  on Ctrl+3 in this list; its actions are written in its configuration, Ctrl+J on the list"; outside a list, "Action
  keys act in a list: open one first". All tasks is Alt+0 (TK-D21), so that the digits are free for actions (RP-8.4).
  A `set` value is checked against its field's type like every change (TK-4.0b): one its field does not take refuses
  the whole action, on every item, and nothing is written ("Priority high: nothing was set. Priority: Urgent is not
  one of its options: High, Normal, Low"); a `then` after a program refused so says "<name>: done. Nothing was set:"
  and the reason.
- **TK-7a.1a The actions of a list** (`forms-framework.md` sections 2 to 7 are the specification, AF-n.m, and this
  is what is built of it). A list's actions are the entries of its configuration's `"actions"`, and nothing else: an
  action is written in the file, in axJSON (Ctrl+J on the list). Five kinds (`does`): `set`, `move`, `open` as above; `run`, a program with its arguments as a list; and
  `terminal`, a command handed to axTerminal's command field, never sent (below). Eighteen keys and no other:
  Ctrl+1 to Ctrl+9 and Ctrl+Shift+1 to Ctrl+Shift+9 (at a top level the first three of each are the heading keys);
  the first action of a key in the file has it. Context, Actions of this list, lists every action by its name with
  its key, made as the menu opens, then Read the last output; Actions has Stop the running action. An action that
  is not understood (a kind not known, a member of the wrong type, a second action of a name, a program or a folder
  with a placeholder, a hidden field named outside the input) is listed as "<name>, not understood: <why>", says so
  when chosen and is never run (AF-3.4). An action's texts may hold names in braces (AF-4.1): `{Title}` and any
  field's title, `{form:<a form field's title>}`, `{file}`, `{name}`, `{folder}`, `{today}`; a name the item or the
  form does not have refuses the action before anything happens. An action with `fields` opens its form first
  (AF-5): a control for each field, named by the field's title, the form's text saying what the action does;
  an empty needed field keeps the form open. A `run` action (AF-3.2, AF-4, AF-7): the program is fixed in the file,
  found on the search path or by its full path, never in the list's own folder and never off this computer
  (`ActionProgram`); each argument is one text after its names are filled, never joined into a command line, and a
  value with a line break is refused as an argument (`input` takes any text); before its first run on this
  computer, and after any change of the action in the file, a notice carries the bundle's AI caution (AX-11.12; the
  maintainer's decision of 2026-11-21, since an action may be an AI's): its name is "Run <name>? An AI may have
  written it: read the explanation before you run it", heard every time, and its text begins with "Read this
  first" and `AiCaution.Action` (who wrote the action is not known; it can be wrong; axKit checked none of it; an
  AI may have put it there because its own checks refused the command; running it is the user's own act). Under
  "The action" it then names the file the action is written in, what it does, the program by its full path, the
  folder, each argument as it is for the item on a line of
  its own with hidden characters written out, its input (not shown when it holds what was typed unseen) and what is
  set after; "axKit does not know what this program does or reaches. Running it is your own choice."; the answers
  Cancel, where Enter is, Run it once, and Run it, and do not ask again for this action, whose acceptance is the
  mark of TK-7a.3 of the list's folder and the whole action (`ListActions.MarkText`). A run asked for through axKit
  Tools is asked about whatever was accepted, and an action with a field typed unseen is never offered to axKit
  Tools (AF-7.5). The run is off the window's thread, one at a time, in a job that ends with the window (a program
  Windows will not put into it is ended and "could not be started" says why, AF-7.6): "Running
  <name>", then the done chime (`EventKind.TurnDone`, the sound of a finished command everywhere; the maintainer's
  choice of 2026-11-21) and "<name>: done" with what its `then` set, written as one undo step, or "<name> failed, exit code 1"
  with the failure sound and its output opened; "<name> was stopped after 60 seconds, its time limit"; Stop the
  running action: "<name> stopped". The output, both streams, its last 64 KB, is kept in memory for Read the last
  output and never logged; while a program runs the status bar's second part starts with "Running <name>."
  (AF-7.6). A `terminal` action (AF-4.5, AF-7.4): its `command`, a list of texts with the program first, is filled
  for the item and handed to a new axTerminal window in the action's folder, each part as an argument of that
  process; axTerminal makes the one line for its shell, each part quoted by the shell's rule, puts it into its
  command field and sends nothing (axTerminal's SPEC AT-1.5a). Asked about as a program is, before the first time
  and after any change of the action, and every time for a run through axKit Tools: "Put <name> into axTerminal?" with the same caution in its name and at the
  start of its text, then the folder
  and each part as it is for the item on a line of its own, "axTerminal puts the command into its command field and
  does not send it: you read it there and press Enter yourself. axKit does not know what the command does or
  reaches. Sending it is your own choice."; the answers Cancel, where Enter is, Put it there once, and Put it there,
  and do not ask again for this action. Then "<name> is in axTerminal's command field". Only in a folder on a drive
  of this computer. The rules are `AxList.Core` (`ListActions`, `ActionValues`,
  `ActionProgram`), the window `TaskForm.Actions.cs`; tested in `ListActionsTests`, `ActionKeysTests` and
  `tests/scripts/axList/19-list-actions.txt`.
- **TK-7a.3 A key that moves or opens is said first until the user accepts it**.
  A `list.json` can come from elsewhere (a shared folder, a sync, another program
  rewriting it), and its `actions` decide what Ctrl+1 to Ctrl+9 do. So an action that moves the item or opens something
  (a `set` is one undo step in the list and is never asked about) runs at the first press
  only when the user accepted it before. Otherwise the first press
  does nothing and says what the key now does: "Ctrl+2 in this list now moves to ../Later. Press it again to do
  it." (for an action chosen in the menu, its name and "Choose it again"; the words are `ConfiguredAction.Described`); the same action run
  again, still the same in the file, does it and accepts it, so that it is not asked about again. Another key, or
  the same key after the file changed, starts over. An acceptance is the user's own two presses: an action run through
  axKit Tools (TK-8) is said at its first run and done at its second like any other, and is never accepted by that,
  nor by the user's one press after a run through axKit Tools, while a `run` or a `terminal` action is asked about
  every time for a run through axKit Tools (AF-7.5). Each
  acceptance is an agreement
  of axList in the bundle's consent file (bundle AX-11.5a; `ListActions.Accepted`, `ListActions.Accept`), "an action
  of a list, <the first 8 letters of its mark>", with the whole mark: the SHA-256 of the list's folder and the whole
  action as the file holds it (`ListActions.MarkText`, `ListActions.Mark`), so that the file says nothing of a list.
  The consent file keeps its newest 1000 agreements of every kind (`Consent.MaxItems`) and is read fresh at every press. It is plain data (bundle AX-5.6, the maintainer's decision of 2026-12-02):
  an agreement it holds is an acceptance, whoever wrote it, and a file put back from a backup counts as it stands;
  Help, About, Licence lists each, and while axList is open on a list it says the accepted actions of that list by
  their names ("the action <name> of the list <list>", matched by mark as About opens, `ListActions.WordsByMark`,
  stored nowhere). An acceptance the file did not take is said ("Your yes could not be remembered:
  the consent file could not be written. It counts this once, and you are asked again next time.", a Settings
  notice): the action runs that once and is asked about again. The press's read of the file and an acceptance's
  write are done off the window's thread; when the window no longer shows the same list, items or action as the read
  or the write comes back (a key of the user's, an add through axKit Tools that selected its new item), nothing is
  done, and that is said without interrupting: "Later not done: the list or the item you are on changed meanwhile",
  after a write the file took ". It is accepted: run it again to do it". A second press while the read or the write
  runs hears "Working…" and counts for nothing: it never becomes the press that accepts. A settings file's `acceptedActionKeys` (written from
  5.9.0 until 2026-12-02, when acceptances became agreements of the consent file) accepts nothing and is never written again: each action accepted then asks once more, a Ctrl+digit
  key accepted before 2026-11-21 among them. The item of Context, Actions of
  this list, does the same as the key. Tested in `ActionKeysTests`; the window in `tests/scripts/axList/04-action-keys`.
- **TK-7a.2 axList is local only; the GitHub lists are gone** (the user's decision of 2026-11-14; RP-7, RP-D10).
  axList makes no network request and keeps no token, and has no command of GitHub. A list an earlier version made
  as a GitHub list, its `list.json` holding `"github": {"repository": "owner/name"}`, is an ordinary local list: its
  items are files like any other, its `"github"` member is kept in `list.json` untouched and means nothing (as
  everything axList does not know, IA-4), nothing is read, refused or reported, and its action keys work as in every
  list: a key that sets Kind or State writes the field in the file, a key that opens the Issue field opens the browser,
  and a key whose `open` is `axClaude` says "No field called axClaude, and no app called that". A token an earlier
  version kept stays in
  `%LOCALAPPDATA%\AxKit\github.token`, unused; no code reads or deletes it. A complex interaction such as GitHub gets
  an app of its own, an access layer over the `gh` CLI on the shared item window (`docs/axKit/plan.md`, Still to
  come: a GitHub app over the gh tool).

## 7b. Project folders and the search across every list

The user's request of 2026-11-10: "run a script to find axtask databases and bring them into some aggregated list ...
offer the ability to check for items that are across many lists ... keep track of many lists across projects". This
section is its first three parts: the folders of lists found, one place to reach them, and the search. Notifications
of items due are not built (the priorities item of the request); axKit Tools over the lists are section 7c.

- **TK-7b.1 Project folders.** Options → Add a project folder… (Options' own item, as Remove a project folder ▸ is, not
  a submenu of its own, so that no menu is three deep, AX-9.1) asks "Type the folder's path, or
  leave it empty for the folder picker": a typed path must be a whole path to a folder that is there, not one already
  and not the top folder or inside it ("No folder is there: …", "Projects is a project folder already", "That is your
  own top folder: its lists show at the top already", "That is inside your own top folder: …", the notice kept; the
  folder picker's choice is refused the same way, said); an empty field opens the
  Windows folder picker once the notice has closed (the notice says that in the picker Enter opens a folder and the
  Select Folder button chooses the one it is in). Either way the window goes to the user's own top level, the new
  folder's heading selected and the focus in the navigator, and says "Added Projects in Work, looking for lists",
  after the picker half a second later, once the window is in front again (TK-D12). Remove a project folder ▸ lists
  them as "1. Projects (C:\…)", or one item "No project folders yet"; a choice says "Removed Projects". When it removes
  the folder a project shown was found under, the window goes to the user's own top level and says so, "Removed
  Projects. Lists, 3 lists" (TK-D10). They are kept in axList's settings as `projectFolders`, full paths; none by
  default (TK-D6).
- **TK-7b.2 What is found.** A folder of lists, a folder holding at least one list (a folder with `list.json` at its
  top, or whose Archive holds one when every list was archived, so that an Archive is never a project of its own),
  under a project folder, the project folder itself included, to four folders down; hidden folders, `.git`,
  `node_modules`, `bin` and `obj` are never looked into, nor a folder of lists already found, nor the top folder or
  anything in it (TK-D7). The look reads every item of every project found too (TK-5.6), in the same walk. It runs off
  the UI thread at the start, on F5 at the top, when Left leaves a project for the user's own top, and after a project
  folder is added or removed; a search does it again and keeps what it read. A list is recognised by its `list.json` alone: a
  folder of lists whose lists were all made by hand without one (axList itself always writes it) is never found, and
  so cannot be reached in axList to change a list's details; it needs a `list.json` in one of its lists, made by
  making one list in it with axList (Session, Top folder on it, then Ctrl+Shift+N) or by adding the file. When it
  ends, the top level is read again only if what was found or any project's item changed, nothing said: the selection
  stays, and a row whose words changed is rewritten in place ("Projects in Work, heading level 2, looking for lists"
  becomes "…, 2 projects"); a level with other rows has them inserted and removed around the row selected, which
  is not read again, while that row stays and the rows that stay keep their order, and is filled again on the row
  selected otherwise (bundle AX-7.3). While a notice or a rename in
  place is open, the level is read again when the last notice closes.
- **TK-7b.3 Projects.** While project folders are set, the user's own top level has the heading **Projects** after
  Your lists, "Projects, heading level 1, 2 project folders", and under it a heading of level 2 for each project
  folder in the order they were added, "Projects in Work, heading level 2, 3 projects" ("looking for lists" until the
  first look ends, "none found" when it found nothing), each followed by the projects found under it: "tasks in alpha,
  project, 2 lists", by its folder's name, with the folder above it when two share a name ("tasks in alpha"), and
  that folder's path when two still share it ("tasks in alpha (D:\Work\alpha)"). A project under two project folders
  shows under the first. Right or Enter on a project opens it as a top folder of its own, "tasks in alpha, 2 lists,
  Your lists, heading level 1, 1 list": its headings, All tasks and smart lists, its Archive, every change and Ctrl+Z
  exactly as in the user's own folder (TK-D8). Left from a project's top goes back to the user's own top level on the
  project's row. On a project or a project folder's heading Ctrl+Shift+N, F2 and Delete make,
  rename and move nothing and say why (Ctrl+Shift+N: "A project's lists are made inside it: Right
  on a project first"; Delete: "A project stays: Options, Remove a project folder removes the folder it was found in"), and in
  the found level "Lists are made among the sections: Left first"; Ctrl+E shows a project's folder, or the project
  folder of its heading, in axFile. A project is never remembered as the list open last, nor a found item opened (TK-7b.4): the list
  open last of the user's own top folder stays as it was, so that the next start opens it (TK-D10).
- **TK-7b.4 The search across every list.** Ctrl+Shift+F, anywhere in the window, asks "Type the words to find in
  every list" (the last words typed, again). Every list of the user's own top folder and of every project is read off
  the UI thread, the Archive left out as All tasks leaves it, and an item holding every word in its Title or a text
  field (text and long text), case not minded, is found. "Searching every list" is said as the notice closes. What a
  search finds is dropped, nothing said, when another search was started meanwhile or when a notice or a rename in
  place is open as it ends, so that the focus stays where the user took it; Ctrl+Shift+F asks again with the words
  kept. Nothing found: the edge earcon and "Nothing found for zebra",
  the level unchanged. Otherwise the level "Found tap, 3 items", one row per item, "Fix the tap, in tasks in alpha /
  Home", the user's own lists first, named by the top folder's name. Right or Enter opens the item's list where it
  lives (in its project, when it is in one) with the item selected: "Home, 1 item, Fix the tap"; Left, Backspace or
  Escape goes back where the search was started, the row selected then selected again. In the found level Tab shows
  the item's fields, which change as anywhere, and Ctrl+Enter marks a task done in its own file, the selection staying on
  it (done tasks stay in the found level, Hide done or not); Space selects what was found, for Ctrl+Enter on several, and
  Escape gives a selection up before it leaves the search (TK-4.7); F2, Delete and a link's change say "Open it where it
  lives first", Ctrl+N "Items are made in a list: open the item where it lives first, Enter", the action keys "Action keys act in a list: open one first" (TK-D9).
- **TK-7b.5 The top folder** is never moved or changed by any of this: a project is shown, entered and changed where
  it is, and the user's top folder stays the one in the settings.

## 7c. axKit Tools over the lists

The second part of the user's request of 2026-11-10, "everything in axkit should be very clearly operational via mcp
servers": an AI client (axHelp's conversation, Claude Code) reads the lists and adds an item by words ("remind me
next week to call the dentist") without driving keys. The tools are the bundle's (`docs/axKit/mcp.md` section 9,
MC-8); this section is what the axList window does with them. Code: `TaskForm.Mcp.cs`, the pure half
`AxList.Core/TaskTools`.

- **TK-8.1 What is read.** `axkit_task_lists` gives the lists the window reaches: its own top folder's (the one in
  axList's settings, even while a project is shown as the top), by their own name ("Personal"), then the lists of each
  project found under the project folders (TK-7b.2) as "project / list" ("alpha / Home"; "tasks in alpha / Home" when two projects' folders are both named tasks and
  the project is told apart by the folder above, TK-7b), each with its
  place, its number of items and of tasks not done; the Archive and the smart lists never. While the first look for
  projects has not ended, the answer says so and gives the top folder's lists. `axkit_task_items` gives one list's
  items, each with its title, whether it is done (a task only) and its fields as title, type and value (a choice with
  its options); done items are left out and counted unless `done` is true. Reading changes nothing and says nothing.
- **TK-8.2 A list by its name.** The name as `axkit_task_lists` gives it, case not minded; a list's own name alone when
  exactly one list reached has it ("Home"); or its full path when that is one of the lists reached. A path anywhere
  else is refused: "… is not one of the axList window's lists: axKit Tools reach only the lists of its top folder and of
  its project folders" (MC-D12). A name that names none or several says so with the names to choose from.
- **TK-8.3 An item added.** `axkit_task_add` makes the item as Ctrl+N does: the fields of the list's configuration
  (TK-4.0; the default Done, Start and Due for a folder that has none yet; nothing is added to a list of the earlier
  format or to one whose configuration does not read, and the answer says what the user does first), the Title given (one line of at most 200 characters, since the window says it
  whole: "A title is at most 200 characters: put the rest in Notes."; no control character, a tab or an escape, in the
  title or a field's name: "A title holds no control characters."), into the list named, at a free file name (`ItemFiles.FreePath`, so nothing is ever
  overwritten), then each value given typed into its field as the field's own change takes it: a date as 2026-11-18,
  today, tomorrow, +7 or a weekday; a choice as one of its options; a check as true or false. A field the list does
  not have is refused with the fields it has ("Notes is not a field of this list. Its fields: Done, Start, Due."),
  since its value would be kept in the file and shown to no one (MC-D13). A link,
  a password or a user name, the Title among the fields and a value a field does not take are refused with the
  field's own reason ("Priority: Not one of the options: High, Normal, Low"), and nothing is written. It is one step of
  the window's undo, so Ctrl+Z takes it back ("Undone: Claude added Call the dentist to Personal") while the window is
  open: axList keeps every step until it closes (the maintainer's decision of 2026-12-16; it kept the newest 20, and
  a tool's steps pushed older ones out, the user's own among them). The window has no
  redo, so a step its Undo takes back is gone: an AI assistant's run of Actions, Undo through axKit Tools asks the user
  first, naming no item, since it takes back the newest step wherever it was, and the question says that step by its
  own words, "It sends: nothing; it takes back: Claude added Call the dentist to Personal", which the Yes compares
  (bundle `mcp.md` MC-7.0, MC-7.3a); the user's own Ctrl+Z is as it was.
- **TK-8.4 Heard.** The window says "Claude added Call the dentist to Personal" (the client's name as MC-7.5 gives it),
  and the panes are filled again: the new item is selected when its list is the one shown, otherwise the selection
  stays where the user left it (MC-D15). In a window behind, the chime and the taskbar flash of MC-7.5 instead.
- **TK-8.5 When it is refused.** A read needs axList's own "axKit Tools can read this app", an add its "axKit Tools
  can control this app" too (MC-7.2; axList's own door), each refused with the switch's place; an add is refused as well while the window
  shows a notice or a Windows dialog, while a rename is open in it, and in the window in front within 3 s of the
  user's key (MC-7.8), each with its reason. It never changes or deletes an item (MC-D11). A window that holds a
  folder in axKit's own folders (its top folder shown or its own, or a project folder) answers none of the three, and
  no list in those folders is reached by any window (docs/axKit/mcp.md MC-7.0a, MC-8.2); an add in a run through the
  tools is judged by every rule of MC-7.0 as it writes, wherever the list is (`ToolDoor.ItemEdit`).

## 7d. The maintainer's approval of outside reports

The process is `docs/axKit/outside-reports.md` (OR-n.m); axList's part of it:

- **TK-9.1 Approve and Decline.** The Item menu (and so Context) has "Approve this report..." and "Decline this
  report...", for an entry of the list `outside-reports` that is `Awaiting approval` (OR-5.1, OR-5.2; `TaskForm.Approvals.cs`,
  `AxList.Core/OutsideReports`). Anywhere else, or on another state, the refusal sound and why. The notice starts
  with the focus in its text, so that the entry is read first, and Tab goes to the passphrase field (OR-5.1); an entry
  with a character that is not spoken is not signed, and the refusal names the field and the character (OR-5.6).
- **TK-9.2 Approval passphrase.** Options, "Approval passphrase...", with the outside reports list open, sets up the
  key the first time and changes its passphrase after (OR-6.1, OR-6.3). Its notices say where the key file is kept,
  and for a change the fingerprint of the key in use; a change is refused while the last one is not pinned yet
  ("The last change of the approval passphrase is not pinned in the code repository yet").
- **TK-9.3 Never for axKit Tools.** The three items are withheld from them (`CommandPalette.NeverForAxKitTools`) and
  marked act; the passphrase field is hidden, and nothing of it is kept (OR-5.4, OR-5.5).
- **TK-9.4 Out of a crash report.** While a report is signed the passphrase and the opened key are in axList's memory,
  and so is the value typed into a list action's hidden field while it runs (TK-7a), so axList's process asks Windows,
  in the first statement of its `Run`, to leave its memory out of a crash report (bundle AX-11.14a, security rule
  SR-124; `SecretInMemory` in `Dispatch.Apps`, the data audit of 2026-12-25; the assistant's addition to the audit's
  list, the maintainer's to refuse). axList stays a standard app in every other rule.

## 7e. Add a task from anywhere

The maintainer, 2026-12-20, his words: "yes please use . to be the quick add task ... adding a task should be a form
with the ability to target a list and add dates and other basic things that any task has abailable ... it opens a
simple window with title and list selector and then if i hit one key it just saves and if i hit another it opens a
second form with the fields for that list ... it should save the item as soon as the first one is passed either way so
esc on the second screen just closes the details but the item remains from the first form". Asked whether it is built
now: "Build it now". Code: `src/AxList/TaskForm.QuickAdd.cs`, the pure half `AxList.Core/QuickTask`.

- **TK-10.1 The key.** axOpen's Ctrl+Shift+Period, from any program (axOpen's AS-4.4; bundle AX-8.11), starts
  axList with `--quick-add` in a start of its own, as axOpen starts any app: no app refers to another and no process
  is added. The lists of the top folder are read before the window is made, and the window comes up in the form "Add
  a task" alone: NVDA hears the window's title ("Quick add"), the form's title and "form", and the Title's box; nothing
  of a list is shown or read. The window is the one of its own start and ends with it; an axList window already open
  is not touched and never gets a second window (bundle AX-7.2). The program in front as the key was pressed is
  noted as the process starts, and gets the front back at the end (axOpen allows the start to take the front).
- **TK-10.2 The first form.** In this order, Tab between them as in every item form (AF-14.1): Title, the text selected
  in the program the key was pressed in when there is one (the maintainer, 2026-12-21, in a question form: "Yes, the
  selection (Recommended)"), selected whole in the box so that typing replaces it and Enter adds it, else empty. Only
  the selection: never the word at the caret, never the clipboard. It is the bundle's launch sequence
  (docs/axKit/framework.md FW-6.5, `AxKit.Forms/LaunchSelection`), the same as axOpen's search field's: taken as
  axTemplate's launcher takes its text in hand (`AxKit.Forms/SelectionInFront` over `FocusedText.InHand`: UI
  Automation alone, no key sent, the clipboard untouched), and nothing is taken from a password field, a console, a
  field that gives no text or a window of a sensitive app of axKit's (SR-104). axList reads it itself as its process
  starts, before its window is made (`LaunchSelection.Take`), so no text travels between processes. A title is one
  line, the sequence's (`AxKit.Core/LaunchText`, through `QuickTask.TitleFrom`): a selection of several lines gives its
  first line that holds anything, trimmed, a tab becomes a space and every other control and format character, a
  bidirectional override among them, is taken out, a character still unseen (a joiner that joins nothing, a
  character of private use) is written as a list line writes it, "‹U+200D›", and the line, codes counted, is cut at
  `ItemFiles.MaxStem` (120) characters (the Title's own length, under the sequence's 200), between two characters as
  seen and never inside a code; the Title is selected whole when one was taken. In a test run alone, `--quick-add --selection <words>` (`AxListApp.SelectionRequest`) brings the form up
  with the words as if the key had taken them, the window scripts' door
  (`tests/scripts/axList/36-add-a-task-with-the-selection.txt`); the switch is compiled into the Test build
  alone (`docs/axKit/test-build.json`), and any other start, every start of Release among them, is no start of Add a
  task: its command line is refused as one of more than one path, "axList opens one folder or item." The window judged is the one in front when axList's process starts, some hundreds of milliseconds after the key, the same gap the launcher has; List, one answer among the lists of the top folder (not the
  projects' nor the Archive), starting on the list the last task added by this key went to (kept by its folder's name
  in axList's settings, `quickAddList`; a name that is no plain folder name is dropped as the file is read), and on the
  first list at the first use or when that list is gone; Start and Due, the two dates every task has
  (TK-4.0's default fields; Done is not asked, since a task is added to be done), typed as in the item form ("today",
  "+3", "friday", 2026-12-24) and read the same way. Then the buttons, in this order: "Save and close", "Save and fill
  details" (Alt+D). Enter in a field is the first button; Escape closes the form, saves nothing and gives the front
  back. A title left empty is refused as the item form refuses a field that must be filled: "Type the task's title",
  the focus back in the Title, and the form stays. So is a date for a field the chosen list does not have ("Errands has
  no Due field: empty Due, or choose another list"), since it would be kept and shown to no one (as TK-8.3 refuses it),
  a list gone since the form opened, a list of the earlier format (to open in axList, which converts it, AF-13.6) and a
  list whose configuration does not read, each with the field to go back to.
- **TK-10.3 Saved as the first form is passed.** Either button writes the task into the list chosen as Ctrl+N
  writes one (TK-4.3b): the same item (the list's fields with their starting values, Created where the list has it,
  then the dates typed, as a title's date words give them, TK-4.3c), the same file at a free name, the same line of
  the history (TK-4.11), the list's configuration written first when it has none. The step's undo belongs to this
  window, which ends a moment later: a task added so is taken back in axList, by archiving it. Save and close
  says "Added to Home" and gives the front back, as axTemplate's Add and go back does (its TP-4.11). Save and fill
  details says the same and opens, in the same window in the first form's place, the saved item's own form, exactly the
  one Enter on it opens in axList (TK-4.0a), with every field of its list; saving there says its own words ("Saved")
  and gives the front back; Escape there leaves the task as the first form made it, says "Added to Home" again and
  gives the front back. The front is given back a moment after the words, never with them, so that they are heard
  first: NVDA drops words of a window that has just given the front away (measured 2026-12-24).
- **TK-10.4 An axList window already open** shows the new task as it shows any change made from outside (TK-4.5d):
  as it comes to the front, its level is read again and "List changed, 1 new" is said when the task is in the list it
  shows. Nothing of that was changed for this key.
- **TK-10.5 A locked flow** (the maintainer's rule of 2026-12-04): the first form's controls are the same whatever
  list is chosen; what differs by list is the second form alone.
- **TK-10.6 When it cannot add.** With no list in the top folder, a notice in the form's place says so and how to make
  one in axList (New list, Ctrl+Shift+N), and Escape closes the window; when the top folder cannot be read, the
  window's error says so with the reason, as axList's window says an error. Nothing is written in either. The window
  writes nothing of its own as it closes: not its place over axList's saved one, and no line of Recently closed. Its
  start plays the sound of a window opening, axList's (bundle AX-7.11a), as its process starts, then the
  form's own sound as the form shows: the first is what says that the key was taken while the window is made. The
  window has the door to axKit Tools every window has, closed by default, and answers none of axList's tools (TK-8).
  The door is axList's, one for the app: a user who opened it for reading, so that an AI assistant can read his
  lists, has opened this form for reading too, the title as he types it; nothing is run or changed in it (a form
  refuses every run), and while it shows, `axkit_task_*` asked of axList reaches this newest window and is answered
  with its refusal, an open axList window behind it not asked. Whether the form is withheld from reading is the
  maintainer's to decide.

## 8. Design decisions

- **TK-D1 The All tasks entry is not a file.** It is the one smart list nobody can delete or break; every other one is
  a file the user owns.
- **TK-D2 Done is a field by its title**, "Done", not a special key in the format: the format stays the shared one, and
  a script sets it as any other field. The cost: a user who renames Done in a list's configuration turns its tasks
  into plain items (the values of the old name are kept, AF-11.3); the list's line "Fields of its items" names the
  fields there are.
- **TK-D3 No index or cache.** All tasks and the smart lists read every file under the folder each time they open. A
  few thousand small files read in well under a second; an index waits until a real folder shows the need, and then
  it is a plain file too.
- **TK-D4 Lists hold items, not lists** (the user, 2026-10-24, over keeping folders inside folders). Sections group
  the lists, so a second level of lists is not needed to sort them, and Right and Left stay one step: into a list,
  back to the sections. A folder inside a list is not shown and is counted with the files not shown; so are items kept
  in the top folder itself.
- **TK-D5 A list's section is in its own details** (the user's choice of both ways in, 2026-10-24): no file of
  sections to keep in step; a list moved, synced or archived keeps its section; a script sets it as any field.
- **TK-D6 Project folders are named, never the whole disk** (taken for the user, who was away, 2026-11-11): the
  request said "not the whole disk", and a search of every drive would be slow and find folders the user never meant.
  One notice adds a folder, by a typed path or, with the field empty, by the Windows folder picker (the shape of
  axTerminal's Add a shell, AT-1.6a), so that one menu item serves both ways in.
- **TK-D7 A project is a folder holding lists** (2026-11-11): the request's "a folder with list.json at its top" is a
  list, and a list alone is not a folder axList opens as a top; its parent is. So what is found is the folder above a
  `list.json` folder, which is what a top folder is, and it opens with everything a top folder has. Four folders down
  covers `Projects\client\repo\tasks`; the folders skipped are the ones that hold thousands of files and no lists.
- **TK-D8 One row, then the projects as top folders** (2026-11-11; its one row is the Projects heading of TK-D13, and
  the smart lists gather every project, TK-D15): a user without project folders sees no Projects heading. A project
  entered replaces the top folder for as long as it is shown, so the smart lists, the Archive, the links and the undo
  all work there unchanged; the window holds one folder of lists at a time.
- **TK-D9 The search is a level of its own, read-only for what moves** (2026-11-11): Ctrl+Shift+F is free in axList
  and is axFile's filter key, the nearest meaning; Ctrl+F stays the bundle's find in the navigator. A found item's
  file is changed in place for its fields and Done, but a rename, an archive, a link and an action key need the
  item's own folder of lists (its Archive, the links to it), so they say to open it where it lives first. All the
  words must be in the item, as a search box usually means.
- **TK-D10 Leftovers of the project folders' review** (taken by the assistant on 2026-11-11, the user away, for the
  user to confirm): the last project folder removed leaves a project shown for the user's own top level, since
  nothing would lead back to it; opening a list in a project or a found item leaves the list open last alone, as the
  task asked, a found item in the user's own folder included (the user's own place is the list open before the
  search); and a list without `list.json` is not looked for (TK-7b.2), since a folder of plain folders is not told
  from any other folder of folders without it.
- **TK-D11 axKit Tools act through the open window** (taken by the assistant for the user, who was away,
  2026-11-11, to confirm; `docs/axKit/mcp.md` MC-D10 to MC-D16): the window already knows the folders, the template,
  the undo and the refresh, and shared code never references an app. Reading is free while axList's read is on; adding needs its
  control and is said; changing and deleting wait for a later version with the question of MC-7.3.
- **TK-D12 The folder picker opens after the notice closes** (2026-11-11, from the user's pass by ear). The picker
  gives the focus back to the control it took it from, which would be the notice's field while the notice is still
  closing, so that "Added" would never be heard and the empty field would be read again; it opens from the navigator, and the window goes to the folder's new heading. An announcement made as a
  Windows dialog closes is lost under NVDA's reading of the window coming back, so it is said half a second later.
- **TK-D13 Two levels of headings, one shape** (the user, 2026-11-11: "make this all a bit more efficient and
  consistent for the user"; supersedes the single Projects row and level of TK-D8): every heading row reads "name,
  heading level N, what it holds", the word NVDA uses for a document's headings, so that a level is heard the same way
  in axList as on a page. Five headings of level 1, those of level 2 and 3 under them (TK-D20); a heading that would hold nothing is
  left out (Projects without project folders, Tags without any, Archived lists with an empty
  Archive) except Your lists, which says how to make one. A project shown as the top
  has no Projects heading: projects are reached from the user's own top.
- **TK-D14 Ctrl+1 and Ctrl+2 go by heading at a top level** (2026-11-11): the level keys of a browse mode, on the
  digits; there the list's action keys never act (they need a list), so each place gives the keys one meaning, as
  Ctrl+Shift+Up does in a list and in a field. Ctrl+Shift+1 and Ctrl+Shift+2 go back, as Shift goes back with NVDA's
  letters. Alt+0 is All tasks; Ctrl+3 to Ctrl+9 at the top still say "Action keys act in a list".
- **TK-D15 The smart lists gather every project** (the user, 2026-11-11): one place for
  "#ui" across projects. The user's own items are read on each fill; the projects' are read off the UI
  thread by the look for projects, the same walk the search makes, and kept until the next look, so TK-D3's "no cache"
  holds for the folder shown and not for the projects (a file the window changes itself is read again at once; a
  change made outside axList shows after F5). A gathered item changes in its own folder of lists, rename, Archive and
  links included, where the found level says "Open it where it lives first" (TK-D9): a smart list's rows are
  the user's working view, the search's a jump. The user's own items are read "in Home", without the top folder's
  name, a project's "in alpha / Home".
- **TK-D16 A mention or a hashtag is a word after its mark** (taken by the assistant, 2026-11-11; any symbol by
  TK-D18): the common reading of "@" and "#" in notes; never after a letter or a digit, so that
  an address and "C#" are none; the tasks not done only, as All tasks, so that a finished project's tags fall away by
  themselves.
- **TK-D17 Smart lists grouped by their first word** (the user, 2026-11-11): the user names filters "App axClaude",
  "App axDown", "Tag ai", "Tag bug", so the first word is already a group; a heading per shared word makes forty
  filters a handful of headings, Ctrl+2 between them, with no setting and no file renamed. A first word only one
  filter has is no group, since a heading of one would add a row and say nothing. On the user's own lists the group
  "Tag" falls just before Tags, by natural order: the neighbourhood the user wished for came by itself, and nothing
  places it there.
- **TK-D18 A tag is any symbol before a word** (the user, 2026-11-11, generalizing Mentions and Hashtags into one Tags
  heading): "@", "#", "!", "$", "%", "&" and any symbol the user picks start a tag, each symbol a heading of level 3,
  so one rule covers them all and a new symbol needs no change in axList. The excluded symbols are those that open
  prose or Markdown ("(note", "-item", "*bold*", a quote); "!" and "?" are allowed, since after a word they never start
  one, and "!urgent" is a tag. A letter must follow the symbol, so "$5" and "#1" are none. Since NVDA may not read a
  bare symbol, a level-3 heading names it from a small table of names written in axList (no lookup in the system's
  character data), falling back to the code point. A word that ends in its own symbol is a placeholder, not a tag:
  "%USERPROFILE%" and "$VAR$" are none (seen on the user's own lists, 2026-11-11, where a path made "%USERPROFILE" a
  tag).
- **TK-D19 "@" means a person the item is assigned to** (the user, 2026-11-11): "@kyle" in a task assigns it; the
  "@ at sign" heading lists the people with their tasks. Notifications per person, and anything else an assignee
  does, are later work (the priorities item "axList assignees from @ with notifications per person"). The direction
  beyond it, also the user's: any symbol may later be tied to any kind of thing (a person, a place, a budget) and to
  handlers that act on its tags; nothing of that is built, and the rule of TK-D18 is the ground it stands on.
- **TK-D20 Three heading levels; Ctrl+3 by the third** (the user, 2026-11-11): the symbols under Tags are level 3,
  reached by Ctrl+3 and Ctrl+Shift+3 at a top level as Ctrl+1 and Ctrl+2 reach theirs (TK-D14), Ctrl+3 staying
  action key 3 in a list. Ctrl+Shift+Up and Ctrl+Shift+Down still go to the heading before or after, of any level. The names of
  the keys are axDown's ("Previous heading level 3"), so that the same key is the same thing in both windows.
- **TK-D22 Add a task from anywhere is a window of axList in a start of its own** (2026-12-20, taken by the builder
  within the maintainer's design of TK-10, "it opens a simple window with title and list selector"): axTemplate's New
  template from the text is the pattern, so the task is written by the window's own `Commit` (the same file, undo and
  history, TK-10.3) and no code of axList moves into axOpen. The first form asks Title, List, Start and Due
  ("the basic things that any task has"): the default fields of TK-4.0 that a list may lack are refused only when
  typed for a list without them, so the form stays one shape (TK-10.5); a title's date words are not read in this
  title, since the dates have their own boxes. The list remembered is a folder's name in axList's settings, the place
  `KeepRecent` writes the window's other remembered things.
- **TK-D21** Withdrawn, 2026-12-31: it kept Ctrl+0 for a heading level above 1. Ctrl with a number is the action keys
  alone, and sections have one level (point 5 below). All tasks is Alt+0 (bundle AX-8.18, a place of the window on
  Alt and a digit).

**Decided and not built** (the maintainer, 2026-12-25 and 2026-12-31; bundle SPEC.md AX-11.24 and AX-11.25;
`docs/axKit/trust.json`). Nothing above changes until it is built.

1. axList is an ordinary app under the permissions of phase 3. A program's change of an item the user is not on goes in
   at once when the window's permission allows it: said, logged and taken back by Ctrl+Z. No inbox holds such a change
   (2026-12-31). Until it is built a program's change is taken as section 7c says.
2. A list is one file, a zip of its items, and never a folder; an open list is held whole by its window (his yes of 2026-12-31; bundle AX-11.24 and
   AX-11.25). A list may be an encrypted database, a sealed list (his words of that day: "can we have a split of encrypted
   lists and decrypted lists ... the full api and just the data access is locked for encrypted lists"; his answer
   of that evening: yes). A list is encrypted or it is not, and an encrypted one is locked or unlocked. No item
   has a state of its own: an item that needs the password is moved to a sealed list. Programs have the full API
   on the plain lists. A sealed list is invisible to them: no name, no count. While one is unlocked and open in
   a window, that window is closed to programs whole, and a second window on plain lists keeps answering. The
   master password is asked only after his own key. Built in step 6 of the plan. His answers of the night of that day
   (`docs/axKit/plan.md`, "The sittings before layer a, held 2026-12-25"): whether a new list starts plain or
   encrypted is a setting of axList, and the New list form shows the choice (plain at first, his answer of
   2026-12-31); unlocking is the bundle's one form, the password first and then the ways to unlock
   (`docs/axKit/pieces.md`, "Unlocking"); a window with an unlocked sealed list is said to be in use;
   and the database commands (New, Add from elsewhere, Remove from the list, Encrypt, Remove encryption, Lock,
   Export a copy) stand in Actions under the names every app uses.
3. An action that runs a program, or puts a command into axTerminal, names a workflow of axWorkflow in place of the
   command (2026-12-31). Commands and scripts are axWorkflow's alone (`docs/axWorkflow/SPEC.md`, "In 7"). The actions
   that set a field, move the item or open something stay in the list.
4. The hold (2026-12-31; bundle SPEC.md AX-11.24): the whole list is held from opening to closing. The item the user is
   on changes only by the window's own commands, each heard, and while it has unsaved edits a program's change of it is
   refused with the outcome "held by his edit" and logged, so that the program may try again after the save. A list its
   window holds cannot go out of date, since that window is its one writer. Of two
   axList windows on the same list the second is read-only and offers to go to the first. The parts are the bundle's.
5. Sections inside a list, of one level (2026-12-31), the same in the list of lists. Typing jumps by name.
   Ctrl+Shift+Up and Ctrl+Shift+Down go to the section before or after; Alt+Up and Alt+Down move the item within its
   section; Alt+Shift+Up and Alt+Shift+Down move the whole section, as built; Ctrl+M moves an item to a section the
   user chooses, and Ctrl+Shift+M to another list. The level jumps Ctrl+1 to Ctrl+3 and Ctrl+Shift+1 to Ctrl+Shift+3 leave the list of lists:
   Ctrl with a number is the action keys alone.

## 9. Open questions

- Reminders (TK-6) need a process that runs when the window is closed: the one background process of layer c, which has
  no window.
- How a link is set (IA-4.2's search over the titles) across lists, and whether All tasks shows the items that wait
  on others. A list for a project's work names what it waits on in its field Waits on (TK-5a.1), and its release in
  work order is a smart list (TK-5a.2).
