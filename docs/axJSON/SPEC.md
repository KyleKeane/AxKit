# axJSON — Specification

axJSON is the third app of the axKit bundle (`docs/axKit/SPEC.md`): an editor for JSON files for a blind developer who
uses the NVDA screen reader. Raw mode (AJ-1, AJ-2, AJ-4) is built and checked with NVDA (the record:
`docs/axKit/nvda-test-record.md`); structured mode (AJ-3) is specified and not built (AJ-D3). The document is kept in step with the code (a behaviour
change updates it in the same commit). Requirements are numbered `AJ-n.m` and decisions `AJ-Dn`; the bundle's rules,
AX-7 (accessibility) and AX-8 (keys), and the editor shell's, axDown's AD-n in `docs/axDown/SPEC.md`, are cited by
number and not repeated. In axJSON's code and documents, "SPEC.md" means this file.

## 1. Summary

A blind developer edits JSON all day: Claude Code's `settings.json` and `.mcp.json`, VS Code's settings, `package.json`,
and the settings files of this bundle. axJSON opens one JSON file in one window. **Raw mode**, built, is the bundle's
text editor shell (the window axDown is) with the whole file in its plain edit control, plus keys that jump by the
file's structure (the next key, object, array, item, and the first error) and a Format command that lays the text out
and repairs what it safely can. **Structured mode**, planned, shows the same document as a form of ordinary Windows
input fields, one per value: a text field for a string or a number, a check box for a boolean, a list for an array, a
group for an object, laid out from a template when the file is one the app knows and from the document's own keys
otherwise. Native fields mean NVDA reads them by itself, and the caret cannot leave a value.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: a part of axEdit, with axDown, at layer e of phase 3, in release 6: one editor for Markdown, JSON and the
  text files that exist (the maintainer, 2027-01-01). The file decides: a key keeps one idea in every file, and the
  file's type says what the unit is. Format and its repairs go with it. The whole window, as the maintainer walked
  through it on 2027-01-01, is in `docs/axDown/SPEC.md`, "In 7"; here is what is JSON's alone.
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database. A JSON file stays the file it is.
- **Leaves it**: nothing but the file the user saves, and a page of the Help menu they open in the browser.
- **The hold** (rule 6): the open file is held from opening to closing. Another program changes a passage only by the
  window's own commands, each heard. axKit's own files of settings and keys are not held: for them the save asks (the
  assistant's).
- **Its keys** (entry E): Ctrl+H the next key name and Ctrl+1 to Ctrl+6 the next at that depth, Ctrl+Enter another of what
  the caret is in (the next value of an array, or a member chosen from those the object can have), and Ctrl+S alone
  saves. Ctrl+D opens the values to choose from; the keys that stepped through them, and Ctrl+M, go. A key whose kind the
  file has none of says so in a few words, and the caret stays. Ctrl+G goes to a line (the maintainer, 2027-01-01), and
  Ctrl+Shift+G says the line number (the assistant's).
- **Mistakes and order**: Ctrl+E goes to the next mistake, and Ctrl+R makes the file tidy (the maintainer, 2027-01-01).
- **A new JSON file** (the maintainer, 2027-01-01): Ctrl+N in a JSON file makes a JSON file. From anywhere else New JSON
  file is a menu command with no key, in axEdit and in axFile.
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **What goes** (the maintainer, 2027-01-01): stepping through the values one by one, and New window.
- **Built-in workflows** that are JSON's, two of axEdit's seven (the maintainer, 2027-01-01): Mend a JSON file and make it
  tidy. Change axKit's settings as a file.

## 2. Goals and non-goals

- **G1 Two views, one document** (structured mode planned). Raw mode and structured mode edit the same text; switching
  re-parses or re-renders, and the file on disk changes only on Save. Text that does not parse stays in raw mode with
  the first error named.
- **G2 Native controls only.** The raw editor is the EDIT control axDown uses; the form will be made of EDIT, check box,
  list box and group controls (AX-7.1). No tree control of the app's own, no owner-drawn grid.
- **G3 Templated forms, not a schema engine** (planned). A template is a plain record in code. JSON Schema is a non-goal.
- **G4 Faithful files.** As axDown (AD G2): encoding, byte order mark and line endings come back as they were. Formatting
  changes the text only when the user asks for it.
- **G5 Shared behaviour.** The window, files, find, go to line, notices, settings, text size and the update check are
  the editor shell's (AX-6.2, AD-1 to AD-11), not copied: axJSON is a record of what differs (AJ-D4).
- **Non-goals.** Several files at once; comments and trailing commas as a dialect to preserve (they are repaired or
  reported); schema validation; colouring; a tree view; editing anything but JSON.

## 3. Scenarios

1. Open `.claude/settings.json`, press Ctrl+K until "permissions, object with 2 keys" is heard, Ctrl+K again into its
   keys, add an entry, Ctrl+R, save.
2. Open an `.mcp.json` with a comma missing between two members: Ctrl+E says "No next error", since the parser puts
   that comma in; Format says "Formatted, repaired: 1 missing comma"; the user saves. With a value missing, Ctrl+E lands
   on the place and says "Error, line 12: expected a value, found '}'".
3. (Planned) Switch a known settings file to structured mode: a form with a labelled field per setting.
4. (Planned) Open an unknown JSON file in structured mode: a form from its keys.

## 4. Functional requirements

### AJ-1 Launch

- AJ-1.1 `AxKit.exe json [<file>]`; the console command `axJSON`; the Start menu entry "axKit axJSON"; axJSON under Open
  with for `.json` in File Explorer (B-9: never the default). A `.json` file given to `AxKit.exe` or `axkit` alone
  reaches here (AX-1.2); any other file is axDown's.
- AJ-1.2 One window, one document, as axDown (AD-1.3).
- AJ-1.3 `AxJSONApp.Run(args)` is the entry point (AX-1.7): one call into the editor shell's `EditorHost.Run` with
  axJSON's `EditorApp` (its name, verb, settings file `axJSON.json` and log `axJSON.log`, file filter `.json` and
  `.jsonc` with `json` as the default extension, F1 text, guide, key pairs, resources and the Format command).

### AJ-2 Raw mode

- AJ-2.1 The editor, files, find, go to line, line and column on demand, the unsaved-changes and changed-on-disk
  questions, the notices, the settings, the status bar, the title and the axKit menu are the editor shell's exactly as
  axDown's AD-2 to AD-11 describe them, with "axJSON" where they say "axDown".
- AJ-2.2 Structure keys, window-specific (`AxJSONKeys`), Ctrl with a letter for the next element of that kind and
  Ctrl+Shift for the previous one (axDown's convention, AD-5): **K** key, **J** object, **L** array, **I** item,
  **E** error (AJ-D5). Each jump moves the caret to the element and speaks it through one notification (AX-7.3):
  - a key, at its opening quote: "model: opus" (a string without its quotes, a number or a literal as written, cut at
    60 characters, "empty string" for ""), or for a container "permissions, object with 2 keys", "deny, empty array";
  - an object, at its brace: "object with 5 keys", or with its key, "permissions, object with 2 keys"; the next element is the next one after the caret, as NVDA's browse mode and axDown's headings have it, so the caret on the first brace, already on the whole document, goes on to the object after it and Ctrl+Shift+J reaches the document from inside it; the whole
    document is the first object;
  - an array, at its bracket: "allow, array with 2 items", "empty array";
  - an item of an array, at its first character: "Item 2 of 2, Read";
  - the error, at the place the document stops being JSON: "Error, line 3: expected a comma or a closing brace after
    model, found a string"; "No next error" when the document is JSON, which is the quickest check of a file.
  Past the last element "No next key" and the like, the caret staying. The Navigation menu's Next and Previous submenus
  list Key, Object, Array, Item and Error with their keys, made from the pairs (AD-4.2). The same pairs work in every
  notice text (AX-7.2). The outline is forgiving (AJ-D6): comments, single-quoted strings, unquoted keys, a trailing
  comma and a missing comma between members or items read as JSON (they are the formatter's repairs); the first other
  problem ends the outline there, with the elements before it still listed.
  In navigation mode (Ctrl+Space, bundle AX-8.13, axDown AD-5.3: the same shell) the letters alone do what Ctrl with
  them does here: k, j, l, i, e, and with Shift the previous one; nothing changes the text, and Format from the menu
  plays the edge sound and says "Navigation mode: press Ctrl+Space to edit".
- AJ-2.3 **Format**, Actions → Format (Ctrl+R): the document written out again with two spaces per level, one member
  or item per line, keys and strings in double quotes with JSON's escapes, the keys in their order, the text's own line
  ending and one at the end; empty containers as `{}` and `[]`. The repairs of AJ-2.2 are made on the way and named:
  "Formatted, repaired: 1 trailing comma, 1 unquoted key" (each kind with its count). "Formatted" when nothing needed
  repair, "Already formatted" when the text was already so (nothing changes, no unsaved-changes mark), "Nothing to
  format" for a blank document. A problem the parser cannot repair leaves the text as it is: "Not valid JSON: line 4,
  expected a value, found '}'". The whole text is replaced through the selection, one step for Undo, and the caret is
  put back at its offset.
- AJ-2.4 (Planned) The caret's path in the document ("permissions › allow › 3") on demand in the status bar.
- AJ-2.5 **Undo and redo** (at the user's ask of 2026-10-21, with axDown's AD-2.5): the history of
  the window's own that the shared shell keeps is axJSON's as it is axDown's: Ctrl+Z takes the last step back, Ctrl+Y
  puts it back, a Format is one step (AJ-2.3), and nothing reaches into an earlier file, window or session. An AI
  assistant's run of Actions, Undo or Session, New through axKit Tools asks the user first, as in axDown (AD-2.5).

### AJ-3 Structured mode (planned, not built)

- AJ-3.1 A form in place of the editor: for each key a labelled control named with the key and the template's label,
  reached with Tab and Shift+Tab, grouped by object. Kinds: text (EDIT), number (EDIT, checked on leaving), boolean
  (check box), choice (a list of the template's values), list (a list box with Add, Operations, Remove), object (a group,
  or a button that opens the group in place).
- AJ-3.2 Templates in code for the files the bundle's users have: Claude Code's `settings.json` and `.mcp.json`, axKit's
  own settings files; a generic form from the keys for everything else. A template is matched by file name and by the
  keys found.
- AJ-3.3 Leaving the form writes the values back into the text at their places, keeping the file's formatting around
  them; a key the template does not know is kept untouched.
- AJ-3.4 The switch between the modes is one window key; the title says which mode shows.
- AJ-3.5 Every change made in the form is a step of the same history (AJ-2.5): a field's new value, a template's
  entry added or removed, each one step, undone with Ctrl+Z in the form as in the text, since the form writes into
  the text (AJ-3.3) and the history is the text's. The undo matters most here, where a field is easy to change by
  mistake (the user's note of 2026-10-21).

### AJ-4 Menus, keys, texts

- AJ-4.1 The menus are the shell's (AD-4) with axJSON's additions: Actions → Format (Ctrl+R) after the control's
  own items, then Choose a value… and Add a member… (AJ-5), then Insert template ▸, axTemplate's templates checked for
  axJSON or for every axKit app (the editor shell's templates, docs/axDown/SPEC.md AD-13; axJSON has none of its
  own yet), with Options, General, Templates in axTemplate; Actions → Move ▸ with the twelve moves of AJ-6.1; Navigate → Next and Previous with the kinds of AJ-2.2, then the six siblings of AJ-6.2; Help → JSON resources ▸ (JSON syntax,
  `https://www.json.org/json-en.html`; Claude Code settings, `https://code.claude.com/docs/en/settings`), as axDown's
  Help has Markdown resources.
- AJ-4.2 Keys (AX-8): the shell's (`EditorKeys`, included in `AxJSONKeys.All`), then Ctrl+K, Ctrl+J, Ctrl+L, Ctrl+I,
  Ctrl+E with Ctrl+Shift for the previous one, Ctrl+R, and AJ-5's four, Ctrl+P, Ctrl+D, Ctrl+Shift+D and Ctrl+M (AJ-5.1b), AJ-6.1's moves (Alt and Alt+Shift with Up, Down, Page Up, Page Down, Right and Left) and AJ-6.2's jumps on the bundle's line and paragraph keys, which the collision test lists as taking their place in axJSON; the collision test covers them. Ctrl+J, a line feed
  in an EDIT control, is kept from the control as axDown keeps Ctrl+H and Ctrl+I (AD-5.1). Ctrl+Enter, the bundle's
  main action (AX-8.10), saves as Ctrl+S does (the maintainer, 2026-11-26): axJSON gives the shell no main action of
  its own (`EditorApp.MainAction`), while axDown's Ctrl+Enter adds a section or a list item since 2026-12-30
  (docs/axDown/SPEC.md AD-12.8, AD-D10). Shift+F12, the shell's Say the line number (Navigate, after Go to line),
  says "Line 12 of 40", and Options, Text, Say line numbers (off at first, kept in `axJSON.json`) says "Line 12"
  after a key of the user's has taken the caret to another line, as in axDown (docs/axDown/SPEC.md AD-2.9).
- AJ-4.3 The F1 text (`HelpText.Shortcuts`) names the shell's keys and AJ-2.2's; the user guide `docs/axJSON/user-guide.md`
  is embedded (Help → User guide); About is the bundle's (AX-9.9).

### AJ-5 Options: choosing in place of typing

For a file axJSON has an options table for, a value that is one of a few is chosen from a list, and an object's
missing members are added from a list that says what each is (docs/axList/forms-framework.md section 12, the
maintainer's wish of 2026-11-21: "a linked json that has allowed options", "a very simple options schema"). A table is
names and choices and nothing that validates: no file is refused, nothing is marked wrong, and a place the table does
not know has nothing to offer. JSON Schema stays a non-goal (G3).

- AJ-5.1 **The tables.** One table in code, `AxKit.Core/ListOptions`: every kind of object a list's configuration
  holds (the configuration, its details, a field of the items, an action, a field of an action's form, an action's
  `then`), each with its members in order, and each member with one line that says what it is, the value a new
  member starts with and, where the value is one of a few, the values (a field's `type`, an action's `does`, its
  `key`, `required` and `hidden`). axJSON has the table for a document whose root's `"format"` is `axkit-list 2`.
  The table is written out as `docs/axKit/axkit-list 2.options.json` (the format `axkit-options 1`) for a program
  that is not axKit; a test holds the file to the table, and tests hold the table to what the readers take
  (`ListOptionsTests`, axList's `ListActionsTests`).
- AJ-5.1b **The keys are Ctrl with a letter** (the maintainer's decision of 2026-11-30 that Alt+Up and Alt+Down
  move in every list and text, so that axJSON's own moves, AJ-6, have the four Alt arrows; the free keys chosen
  from the key map, bundle AX-8.18 rule 2, Ctrl with a letter acts on what you are on, Ctrl and Shift with it its
  reverse): **Ctrl+P** Choose a value, P for pick; **Ctrl+D** Next value, D for down the values, and
  **Ctrl+Shift+D** Previous value, its reverse; **Ctrl+M** Add a member, M for member. None of the four means
  anything to the edit control or NVDA (Ctrl+M, the edit control's Enter, is taken by the command first).
- AJ-5.1a **Retired: Alt with an arrow for the options** (the maintainer's decision of 2026-11-21: Alt+Right opened
  the value's list, Alt+Up and Alt+Down changed the value in line, Alt+Left stepped out to the object around it;
  retired by his decision of 2026-11-30, AJ-5.1b). AJ-5's
  keys are not Alt with an arrow: Alt with an arrow acts on the unit, here the moves of AJ-6.1, and with Shift on its
  parent; Ctrl with an arrow moves by the unit and Ctrl+Shift by the parent (bundle AX-8.18, the unit and its
  parent; `docs/axKit/key-families.json`, "Alt with an arrow").
- AJ-5.2 **Choose a value**, Actions → Choose a value… (Ctrl+P).
  With the caret on a member, on its key, in its value or just after it: a list in place of the Go to line field,
  named with the member and what it is ("type: What the field holds"), its lines the values, starting on the one
  that stands there. Enter writes the chosen value in place of the old one, quoted as the value needs, as one undo
  step, puts the caret on it and says it ("type: date"); Escape leaves, and nothing changed. Where there is no
  list, one sentence and nothing else: "title takes any value. The field's name, as it is shown and said", "No list
  of values here: put the caret on a member that has one, such as type or does", "axJSON has no options for this
  file: it has them for a list's configuration and for an item of a list", or "Not valid JSON: line 12, …".
- AJ-5.2a **Next value and Previous value**, Actions → Next value (Ctrl+D) and Previous value (Ctrl+Shift+D). The value of
  the member at the caret is written in line as the next or the previous of its values, as one undo step, the
  caret staying on it, and said with its place: "type: date, 4 of 8". At the last or the first value nothing
  changes: the edge sound and "type: link, the last of 8". A value that is none of the member's goes to the first,
  or from the other side to the last. Where there are no values, the sentences of AJ-5.2 and no sound.
- AJ-5.3 **Add a member**, Actions → Add a member… (Ctrl+M). With the caret in an object: a list of the members
  that kind of object can have and does not have yet, each line the name and what it is ("key: The key that runs
  it; without one it runs from the menu"), the list named for the object ("Add a member to an action of the list").
  Enter adds the member as the object's last, with its first value: on a line of its own, indented as the member
  before it; in an object written on one line, on that line; an empty object opens over three lines, with the
  text's own line endings (Windows' where the text has no line break at all). A
  trailing comma in the text is not doubled; where a comment stands before the closing brace, nothing is written and
  it says so, in an object that holds a comment alone as well, so that the comment is never lost. One undo step; the caret is on the new value, so that Choose a value can follow at once; it says "Added
  key: …". An object that has everything: "An action of the list has every member it can have".
- AJ-5.4 **An item's options come through its link.** A document whose root has `"schema"` with a plain file name
  (an item of a list, `"schema": "list.json"`) gets its table from the file of that name beside it, when that is a
  list's configuration: the Title, and each field the list names with its type said; a choice offers the list's
  options, a check true and false. It is the link axList reads the item through (AF-12.4). The link is followed
  only as a file name in the document's own folder, only on a drive of this computer (the window never waits on a
  network), only for a file of at most 1 MB, and only to read it; a name with a path in it is not followed. A value
  the list does not name (kept, AF-11.3) has no options.
- AJ-5.5 **Where it is.** `AxJSON.Core/JsonOffers` (pure: `TableOf`, `At`, `Values` and `Members`, each giving a list
  and the one edit a line makes, and `Step`, the one edit of a value in line), over the tree's nodes, which know
  their end (`JsonNode.End`); the shell shows it (`EditorOffer`, `Offered` and `TextEdit` of
  `AxKit.Forms/EditorApp`, `TextEditorForm.RunOffer` and `ApplyEdit`: a list, or one change made at once, or a
  sentence with the edge sound), and axJSON gives the four as data, with `ReadLinked` for AJ-5.4. Not in navigation mode, as every change. A
  choice made after the text changed under the open list (a reload on coming back to the window, a command run
  through axKit Tools) is not put in, since its place is the old text's, and that is said with the refused sound: "The
  text changed: nothing put in", never closing the list without a word. Tested
  in `JsonOffersTests`; the window in `tests/scripts/axJSON/07-options.txt`.
- AJ-5.6 **Left open** (AF-12.5, the maintainer's to settle): a date's `today` and `+3`, and a form view of the
  whole file (AJ-3) built from the same table.

### AJ-6 Moves and jumps by value

The maintainer's rules of 2026-11-30 for the bundle (AX-8.18): Alt with an arrow acts on the unit, Alt+Shift with it on
the unit's parent; Ctrl with an arrow moves by the unit, Ctrl+Shift by the parent; Page goes to the edge. In axJSON
the **unit** is the value the caret is in: a member with its name, or an element of an array (the innermost value at
the caret, a member's key counting as the member and the place just after a value as the value, as AJ-5's `At`), and,
where the caret is on none of a container's values, the value on the caret's line: the first one starting on that line
at or after the caret (the caret in its indentation, after Home), else the last one ending on that line before the
caret (after its comma, after End); its **parent** is the object or array that holds it. Only on a container's own
bracket lines, on a blank line and on a comment line is the unit the container itself. The moves and the jumps take the unit by this one rule, at the caret, whichever end of a selection it stands at.

- AJ-6.1 **The moves**, Actions → Move, each one undo step (AJ-2.5) and one sentence, the caret staying where it was in
  the moved value (at its key where the caret was before it, at its end where it was after it); a value exchanged with
  one written the same changes no character, and the caret goes to its new place, with no undo step; not in navigation
  mode, as every change:
  - **Alt+Up and Alt+Down** (Value up, Value down): the value one place before or after among its siblings, "model
    moved after permissions, 2 of 3"; **Alt+Page Up and Alt+Page Down** (Value first, Value last): first or last, the
    others keeping their order, "model moved last, 3 of 3".
  - **Alt+Right** (Value into the one before): into the value before it, an object or an array, as its last member or
    element, "model moved into settings, 3 of 3" ("Read moved into the array before it, 3 of 3" in an array).
    **Alt+Left** (Value out of its parent): out of its parent, just after the parent among the parent's siblings,
    "model moved out of settings, 2 of 3".
  - **Alt+Shift** with each of the six (Parent up, Parent down, Parent first, Parent last, Parent into the one before,
    Parent out of its own parent): the same for the parent, the caret staying where it was inside it.
  A value is said by its name in an object and by its value in an array ("Read", "object with 2 keys"), as the keys
  of AJ-2.2 read them.
- AJ-6.1a **Refused with words**, the edge sound and nothing changed, where a move cannot be made: at the first or the
  last place ("model is the first in its object: nothing moved"); nothing before the value to go into, or a value
  before it that is no object or array; a member into an array or an element into an object, going in or out ("The
  value before item is an array, and a member with a name cannot go into it", "1 has no name, and the object around
  its parent takes only members with one"); a name the object already has ("settings has a member named model
  already"); the top level ("model is at the top level", "The value is at the top level: it has no parent to move");
  the caret on the whole document ("put it on a value inside"); an empty document; a document that is not JSON ("Not
  valid JSON: line 4, …. Nothing moved"; the repairs of AJ-2.2 are taken, as the outline takes them).
- AJ-6.1b **What a move keeps and what it writes.** The values are moved as they are written: their keys, quotes,
  spacing and inner lines. Up, Down and Page exchange the values' own text and leave every comma, space, line break
  and comment between them where it stands, so a trailing comma and a missing comma stay where they were, and a
  comment between two values stays at its place, now beside the other value. Into and Out take the value out with
  one comma (the one after it, or the one before it for the last value; an object or array left with nothing is
  written `{}` or `[]`) and write it in with the comma it needs: after the target's last value, or after the parent,
  on a line of its own indented as its new neighbours (two spaces, or the file's own step, deeper than the line of an
  empty target), or on the container's one line when it is written on one (`[[1, 2], 3]` becomes `[[1, 2, 3]]`); the
  value's own later lines are indented by the same step, and the text's own line ending is used; the target's closing
  bracket stays where it stood, on a line of its own or on its last value's line. A trailing comma at
  the end of the target is not kept. A comment beside a value that would leave its place (before or after it, or in
  the target by its closing bracket) refuses the move: "A comment stands beside model: move it by hand. Nothing moved".
- AJ-6.2 **The jumps**, Navigate, after Next and Previous, in a JSON file (.json, .jsonc, and a new document): **Ctrl+Up
  and Ctrl+Down** (Previous sibling, Next sibling) to the previous or the next value among the unit's siblings,
  **Ctrl+Shift+Up and Ctrl+Shift+Down** (Previous and Next sibling of the parent) among the parent's, **Ctrl+Page Up and
  Ctrl+Page Down** (First sibling, Last sibling) to the first or the last; the caret at the member's key or the
  element's value, said as AJ-2.2 says it ("model: opus", "Item 2 of 5, Read"), one announcement. Where there is none,
  or the caret is on it already, the edge sound alone, as the bundle's text keys (AX-8.19). With the caret on a blank
  line or a comment line inside a container, or anywhere on the document's own value outside its members, Ctrl with
  an arrow and Page goes among that container's values: from the document's first brace (Ctrl+Home), Ctrl+Down
  reaches its first member; on a nested container's own bracket lines it is the unit, and they go among its
  siblings. These six are the bundle's line and
  paragraph keys (AX-8.19), which go by value in a JSON file, the value being its unit (as the heading section is
  a Markdown file's parent in axDown, AD-2.3b); in a file of another kind opened in axJSON they go by line and
  paragraph and the Navigate items are unavailable (`EditorApp.StructuredFile`). Navigation mode leaves them to the
  window's commands in a JSON file.
- AJ-6.3 **Where it is.** `AxJSON.Core/JsonMove` (pure: `Step`, `ToEdge`, `Into`, `Out`, each giving one `JsonEdit`
  with its edge flag, and the six jumps as `Element`s), tested in `JsonMoveTests` and against a model of the moves
  on generated documents in `JsonMovePropertyTests`; axJSON gives them to the shell as data (`EditorApp.Moves`, each
  `AtCaret`, `Places` and `StructuredFile`; `TextEditorForm.RunChange`, `ApplyEdit` and `GoToPlace`);
  the keys are `AxJSONKeys`; the window in `tests/scripts/axJSON/08-moves-and-jumps.txt`.

## 5. Architecture

```
src/AxJSON.Core/   class library (net10.0): JsonScanner (tokens, forgiving), JsonParser and JsonTree (the tree, the
                   repairs, the first problem), JsonOutline (the elements for the keys, AxKit.Core.Element), JsonFormat,
                   JsonOffers (AJ-5: the lists of values and of members, from AxKit.Core's ListOptions), JsonMove
                   (AJ-6: the moves and the jumps by value)
src/AxJSON/        class library (net10.0-windows): AxJSONApp (Run, and axJSON's EditorApp record), AxJSONKeys,
                   HelpText (F1 text, the embedded user guide); references AxJSON.Core, AxKit.Core, AxKit.Forms
src/AxKit.Forms/    TextEditorForm, EditorApp, EditorKeys, EditorHost: the text editor shell, shared with axDown
tests/AxJSON.Tests/ JsonOutlineTests, JsonFormatTests, JsonScannerTests, JsonOffersTests, JsonMoveTests
docs/axJSON/       this spec, user-guide.md (embedded), nvda-test-plan.md
```

The parser is the bundle's own (AJ-D6), not `System.Text.Json`: positions are character offsets into the text as the
edit control holds it, every input is accepted without an exception, and the repairs are the parser's own knowledge.

## 6. Design decisions

- **AJ-D1 Raw mode is the editor shell plus structure keys.** The editor NVDA reads best is already in the bundle;
  axJSON adds jumps and a formatter, nothing else to the editing.
- **AJ-D2 Structured mode is a form of real fields, from templates.** Real controls give field-bounded editing for free
  (the caret cannot leave a value), NVDA reads them natively, and a template is a record, not a schema engine. A tree
  or grid of the app's own was considered and dropped: it would be custom accessibility work for a worse result.
- **AJ-D3 Raw mode first.** Raw mode of axJSON first, structured mode as a later version, axDown's own pattern.
- **AJ-D4 One editor shell, one app per file type, one file per window.** From the outside the bundle is
  one editor for every file type: one program file, one installer, one update, and a path alone picks the app by its
  extension (AX-1.2). Inside, axDown's editor window is in the shared projects from this second use (`TextEditorForm`,
  AX-6.2, AX-6.3), and each file type is one app over it as a record (`EditorApp`): axDown is the shell plus Markdown,
  axJSON the shell plus JSON plus Format, so that one app's folders hold everything about its file type. What differs
  per type is small and is the seam that existed already: the outline that finds the elements, the key pairs
  (`TextJump`), the Navigation menu made from them, and the type's own commands. Tabs for several files in one window
  were considered and dropped (B-14): one file per window, and the axKit menu (AX-9) lists the open windows.
  One app per file type is superseded, 2026-12-31, not built: axEdit is the one editor ("In 7"). One file per window
  stands.
- **AJ-D5 The letters.** A letter keeps its meaning where the concept exists in both editors: L is a list in axDown and
  an array here, I an item in both. A letter with no counterpart is the type's own: K is a key here (a link in axDown,
  NVDA's letter; JSON has no links), E the error. O is Open in every editor window, so an object is J, the letter of
  JSON's braces. Format is Ctrl+R, R for reformat.
- **AJ-D6 A forgiving parser of the bundle's own.** `System.Text.Json` reads bytes, throws on the first fault and knows
  no repairs; the navigation needs character offsets into the editor's text, an outline of a file that is nearly
  JSON, and the formatter the list of what it put right. A scanner and a recursive parser of two hundred lines, tested,
  give all three.

## 7. Open questions

- Structured mode's version and shape (AJ-3): a list box with Edit for an array of objects, or one group per item.
- The caret's path in the status bar (AJ-2.4).
- Whether a `.jsonc` file should keep its comments on Format rather than lose them as repairs.

## 8. Status

Built: raw mode (AJ-1, AJ-2.1 to AJ-2.3, AJ-2.5, AJ-4) on the shared editor shell; the options (AJ-5), for a list's
configuration of axList and for an item of a list, from the bundle's table `AxKit.Core/ListOptions`, with the window
script `07-options.txt`; the moves and jumps by value (AJ-6), with the window script `08-moves-and-jumps.txt` and
`JsonMovePropertyTests`, which holds every move against a model. Add a member's mnemonic is A (M is the Move
submenu's). Not built: structured mode (AJ-3, AJ-3.5 with it) and the caret's path (AJ-2.4); what AJ-5.6 leaves open
is the maintainer's to settle. The test plan is `docs/axJSON/nvda-test-plan.md`. What every NVDA pass found is
`docs/axKit/nvda-test-record.md`; what is owed a hearing is what `tools\owed.ps1` prints.

**Decided and not built** (the maintainer, 2026-12-25; `docs/axKit/plan.md`, phase 3, layers a and b): the same
two changes as every editor's, Insert template leaving this window's menu and the place picker taking the Windows
file picker's place in Open and Save as, written once in `docs/axDown/SPEC.md`, section 10. The join into axEdit and
the hold of the open file, both of 2026-12-31, are "In 7" above. Nothing above changes until it is built.
