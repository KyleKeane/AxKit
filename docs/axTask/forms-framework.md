# axTask: actions and forms of a list (specification)

What a list's configuration holds and how axTask reads it: a list's actions and their forms (sections 2 to 8), the
decisions (section 9), the configuration as a file a person edits (section 11), the options axJSON offers (section
12), an item as its values (section 13), the item's form (section 14) and the one way an item is changed (section
15); the numbers 1 and 10 are not used. axTask's `SPEC.md` says the window's part of it (TK-4.0, TK-4.0a, TK-4.0b, TK-7a.1a). Requirement ids are AF-n.m.
It grows out of the action keys (`SPEC.md` TK-7a, `docs/axKit/reports.md` RP-8), which it takes in whole; its first
relative is the approval of outside reports (`docs/axKit/outside-reports.md`, TK-9), which stays code of its own
(AF-8.4). Built: all of it but what section 8 leaves out, a date's words and the form view in axJSON (AF-12.6), and
AF-14.3 in the bundle's specification. The priorities list's item "axTask: a general framework of buttons and forms in
items that build and run a command, a request or a tool call" points here.

## 2. What it is, in one paragraph

A list's `list.json` declares **actions**. An action has a name, may have a key, may have a **form** of fields the
user fills in, and does one thing, of a closed list of kinds. It acts on the item selected in the list. The first
three kinds are those of the action keys: `set` (write fields), `move` (to another list) and `open` (a field's
address, or an app on the item's file). Two kinds start a program: `run` (a program with its arguments, without a
window, its result said and its output shown when asked for) and `terminal` (the command line put into axTerminal's
command field, for the user to read there and send himself). What else was named (a web request, an MCP tool call, a
request in words to an AI) is reached through these two, and gets a kind of its own when a real use shows that it
needs one (section 8). The rules are few and the same in every list, so that a person and the assistant can both
write an action by hand and know what it will do.

## 3. The file

- **AF-3.1 Where.** `"actions"` in a list's `list.json` (`ListConfig.ActionsKey`, beside `"item fields"`): a list of
  objects, in the order the menu shows them. Per list, never per item (section 9, decision 9). An example:

  ```json
  "actions": [
    { "name": "Answer the report on GitHub",
      "key": "Ctrl+Shift+1",
      "fields": [ { "title": "Answer", "type": "longtext" } ],
      "does": "run",
      "program": "gh",
      "arguments": ["issue", "comment", "{Number}", "--repo", "KyleKeane/AxKit-reports", "--body-file", "-"],
      "input": "{form:Answer}",
      "then": { "set": { "Answered": "{today}" } } }
  ]
  ```

- **AF-3.2 An action's members.** `name` (needed; one of its name in the list; no control character; 60 characters
  at most), `key` (AF-6), `fields` (AF-5), `does` (`set`, `move`, `open`, `run`, `terminal`), and the kind's own:
  - `set`: `"set"`, fields and their values (`ActionKeys.ApplySet`); values may hold placeholders.
  - `move`: `"to"`, a list by a path relative to this one.
  - `open`: `"open"`, a field that holds a web address, or an app's verb (`ActionKeys.OpenRefusal`).
  - `run`: `"program"`, a program's name (found as `SystemPrograms` finds one, never in the list's own folder) or its
    full path; `"arguments"`, a list of texts; `"input"`, a text written to the program's standard input (the place
    for a text of several lines); `"folder"`, where it runs: `list` (the default), or a path; `"seconds"`, how long
    it may take (60 by default, 600 at most); `"then"`, with `"set"`: fields written when the program ended with exit
    code 0, as one undo step.
  - `terminal`: `"command"`, a list of texts, the program first; `"folder"` as for `run`.
- **AF-3.3 The action keys become actions.** The `"keys"` of a configuration of the earlier format (RP-8.1) are made
  actions by the conversion (AF-13.6): the action of digit n is an action with the key Ctrl+n. The app reads
  `"actions"` alone.
- **AF-3.4 What is not understood is never run.** An action with a kind this version does not know, a member of the
  wrong type or a missing one is shown in the menu and the form as "<name>, not understood: <why>", does nothing,
  and is kept in the file as it is (IA-4). One bad action leaves the others working.

## 4. Values

- **AF-4.1 Placeholders.** A text of an action may hold names in braces, filled in when the action runs: `{Title}`
  and `{<a field's title>}`, the selected item's field as its text; `{form:<a form field's title>}`, what was typed
  in the form; `{file}`, the item's file with its full path; `{name}`, the file's name without `.json`; `{folder}`,
  the list's folder; `{today}`, the date as 2026-11-21. An opening brace written twice is one opening brace itself, and a closing brace written twice one closing brace. These four names are written in lower case; `{field:<title>}` says an item's field whatever its title, for a field titled like one of them. A field of the list that the item's file does not hold yet is empty, not missing. A name the item or the
  form does not have refuses the action before anything happens: "Answer the report on GitHub names {Number}, which
  this item does not have".
- **AF-4.2 A value is one argument, never a piece of a command.** In `run`, each element of `arguments` is one
  argument of the program after its placeholders are filled. Nothing is ever joined into a command line by axTask,
  split again, or handed to a shell: a title or a note that holds quotes, an ampersand or a semicolon is that text,
  as one argument. This is the framework's first safety rule, because an item's fields can hold text from outside (a
  report's words, what an AI wrote), and such text must never become a second command.
- **AF-4.3 The program is fixed in the file.** `program`, and the first element of a terminal's `command`, hold no
  placeholder: what an action starts is read in the file, and only what it is given comes from the item.
- **AF-4.4 What a value may not hold.** A control character, a line break included, in an argument or a terminal
  command refuses the action: "The field Notes holds a line break, which an argument cannot; an action gives such a
  text as its input". `input` takes any text. A hidden form field (AF-5.3) may fill `input` alone.
- **AF-4.5 Quoting for the terminal.** A `terminal` action's elements become one command line for the shell the
  axTerminal window runs, each element quoted by that shell's rule, in one tested function per shell
  (`AxKit.Core/ShellQuote`): PowerShell, single quotes with a single quote doubled; cmd.exe, refused when an element
  holds a character cmd.exe would act on (`%`, `!`, `"`, `^`, `&`, `|`, `<`, `>`), as Claude Code's command line is.
  For a shell without a rule the action says so and does nothing. For both PowerShells three kinds
  of element are refused too, with the reason (found by running the line through powershell.exe, 2026-11-27): one
  that holds a double quote, an empty one, and one with a space in it and a backslash at its end; and (found by a
  real run) a program written bare that is one of PowerShell's own aliases or words
  (`sc` is Set-Content there, even after the call operator; the reason says to write `sc.exe`), and the element
  `--%`, after which PowerShell hands the rest of the line on unquoted. The single
  quotes are how PowerShell reads the line; Windows PowerShell 5.1 then hands such an element to the program in
  pieces, joined with the next, or not at all, while PowerShell 7.3 hands it on whole, so no one line is right
  for both.

## 5. Forms

- **AF-5.1 A form before the action.** An action with `fields` opens one form first (the bundle's `FormControls`,
  AX-8.10): a control for each field in order, then a line that says what the action will do (AF-7.1), then a button
  with the action's name and Cancel. Ctrl+Enter runs it; Escape leaves and nothing happened.
- **AF-5.2 A field** has a `title`, said as an instruction ("Type the answer": the title is written that way, as
  every field of the bundle is named), a `type` of the item format's own (`text`, `longtext`, `choice` with
  `options`, `date`), a first `value` that may hold placeholders (a field filled from the item, to be changed), and
  `required`, true unless the file says false: an empty needed field keeps the form open and says which.
- **AF-5.3 A hidden field** (`"hidden": true`) is typed unseen and read as protected, never kept, logged or said, and
  never for axKit Tools; it may fill a `run` action's `input` alone, since a program's arguments can be read by
  other programs and a terminal's command line is shown.

## 6. Keys

- **AF-6.1 Eighteen keys, and no other.** An action's key is Ctrl+1 to Ctrl+9 or Ctrl+Shift+1 to Ctrl+Shift+9. No
  action can therefore take a key of the window or the bundle (AX-8.4), by construction; `AxTaskKeys` holds the
  eighteen, and `KeyTests` the collisions. At the top level Ctrl+1 to Ctrl+3 and their Shift forms stay the heading
  keys: actions act in a list.
- **AF-6.2 Every action is in the menu.** Context, Actions of this list, lists each action by its name with its key,
  so that the command palette and F1 hold them; an action without a key is run from there.
- **AF-6.3 The user gives the key** in the list's configuration (section 11), as one of eighteen options. Where two
  actions name one key, the first in the file has it, and the second (as an action whose key is none of the eighteen) is shown as "<name>, not understood: Ctrl+1 is
  <the first's name>'s" and still runs from the menu.

## 7. What is said, asked and trusted

- **AF-7.1 One sentence says what an action does**, made from the file alone (`ConfiguredAction.Described`): "runs gh with
  7 arguments: issue, comment, {Number}, --repo, KyleKeane/AxKit-reports, --body-file, -; gives it {form:Answer} as
  input; then sets Answered: {today}" (the words a set has in the action keys, "Field: value"). The form's line, the menu's detail and the question of AF-7.2 all use it.
- **AF-7.2 An action that starts a program is asked about before its first run.** A `set` is one undo step and is
  never asked about. `move` and `open` are asked about as the action keys are (TK-7a.3: said at the first press, done
  at the second). `run` and `terminal` open a notice before the first run on this computer, and again whenever
  anything of the action changed in the file: its title "Run <name>?" (a terminal action's "Put <name> into
  axTerminal?", AF-7.4, with the answers "Put it there once" and "Put it there, and do not ask again for this
  action") with the bundle's short caution
  (`AiCaution.ActionShort`), heard every time; its text begins with "Read this first" and `AiCaution.Action` (bundle
  AX-11.12), then, under "The action", the file the action is written in, the sentence of AF-7.1, the
  program as it was found with its full path, and every argument as it is filled for the item selected, one on a
  line, with every hidden character and every space that is not the plain one written out, an emoji's joiner too
  (`DisplayText.VisibleCommand`: what is run is shown with nothing hidden,
  bundle AX-6.4; the input, which is text, keeps `DisplayText.Visible`); "axKit does not know what this program does or
  reaches". The answers: Cancel, where Enter is; Run it once; Run it, and do not ask again for this action. The
  acceptance is a mark of the list's folder and the whole action as the file holds it
  (`ListActions.Accepted`, `ListActions.Accept`), kept as an agreement in the bundle's consent file
  (bundle AX-11.5a), so that a changed argument asks again; the
  consent file is plain data (bundle AX-5.6).
- **AF-7.3 Every run is heard.** "Running <name>" as it starts; at its end "<name>: done" (with the fields a `then`
  set, "Answered: 2026-11-21") or "<name> failed, exit code 1", with the sound of a failure (`EventKind.Failed`). Context,
  Actions of this list, Read the last output shows what the program wrote, both streams, the last 64 KB, as a
  read-only notice; a failure opens it by itself. Nothing of the output is logged.
- **AF-7.4 A terminal action never sends.** axTerminal opens in the folder with the command line in its command
  field: axTask hands the command's parts as arguments of axTerminal's `--command` option (its SPEC AT-1.5a), and
  axTerminal, which knows its shell, makes and quotes the line, so that axTask never joins one. The user reads it there, changes it if he likes, and presses Enter himself. axTask says "<name> is in
  axTerminal's command field". Only in a folder on a drive of this computer (SR-66), as `open` with `terminal` is.
- **AF-7.5 axKit Tools.** A `run` or `terminal` action is marked act: an AI assistant's request to run it asks the user
  first, as every act command does (`CommandGate`, mcp.md MC-7.3), with the question of AF-7.2 whatever was accepted
  before. An action with a hidden field is never offered to axKit Tools.
- **AF-7.6 One at a time, never on the window's thread.** A program runs off the UI thread (bundle rule 3) in a job
  that ends with the window (`AxKit.Core/ChildJob`), one action at a time in a window; the status bar says "Running
  <name>". Actions, Stop the running action ends it with what it started; its time limit does the same and says so.
  A program Windows will not put into the job is ended with what it started, never left running outside it: "<name>
  could not be started: Windows would not put the program into the job that ends it with its window, so it was ended
  at once" (`ChildJob.AddOrEnd`); where Windows gives no job at all, the program runs without one.
- **AF-7.7 Outside calls.** `run` is a program start and `terminal` hands a line to axTerminal: each carries its
  `Outside call` comment and its place on the outside-calls page (B-17). axTask's own code makes no network
  request (TK-7a.2): what a program of the user's choosing reaches is that program's doing, and the question
  of AF-7.2 says that axKit does not know it. `PRIVACY.md`, `SECURITY.md` and axTask's guide say so.

## 8. What the first build leaves out, and how it is reached meanwhile

- **AF-8.1 A web request.** Through `run`: `curl.exe`, which Windows includes, or a program made for the service
  (`gh api`). A kind of axTask's own that sends the request with axKit's code would end "axTask is local only"
  (TK-7a.2, the maintainer's decision of 2026-11-14) and is not proposed.
- **AF-8.2 An MCP tool call.** No kind. axKit's MCP pieces let an AI assistant into axKit's windows; a call outward to a
  server would be a new protocol client. It waits for a use that `run` cannot serve.
- **AF-8.3 A request in words to an AI.** Not axTask's (root rule 10: one shared AI service that no app's feature
  depends on). When it comes, it is a kind `ask` that hands the filled text to AI help, with `AiCaution`'s words and
  AI help's own consent, and what the AI proposes is never run by the action.
- **AF-8.4 The approval of outside reports stays code.** Approve this report and Decline this report sign with a key
  and a passphrase; nothing of that may be read from a list's file. They are listed with the list's actions in
  Context, so that the user finds one place, and are no actions of the file.
- **AF-8.5 An axAutomate workflow as an action.** Later, a kind `workflow` that starts one in axAutomate.

## 9. The decisions

The maintainer's decisions of 2026-11-21:

1. **A list's configuration decides which fields its items show: hide, keep, restore** (section 11). A field the
   configuration no longer names is hidden, kept in each file with its value, and shown again when it is named
   again.
2. **Eighteen fixed keys** (AF-6.1), not any key combination: no collision can be made, no key of the bundle can be
   lost to a list's file, and the choice is a short list of options.
3. **A program is asked about once, and again after a change** (AF-7.2), not at every run.
4. **`run` and `terminal` first** (five kinds in all); a web request goes through a program the action names, so
   that axTask's own code makes no network request (AF-8.1); a kind for a protocol comes later, each by his
   decision.
5. **An item's file is its names and values, and a link to the configuration it is read through** (section 13; his
   agreement of 2026-11-10): the types, the controls and everything else of a field are written once, in the list's
   configuration.
6. **One format, and a conversion**: the app reads the one shape. A file of the earlier shape is recognised and its
   conversion offered; the converter is a module of its own, apart from the app's core.
7. **An item's details open as a standard form on Enter** (section 14), and the bundle keeps to few ways of moving:
   a tree, a form, a text; a table or a graph only when one becomes essential.
8. **JSON stays** (his question; AF-14.5).

Taken by the assistant in writing this, his to change:

9. **Per list, in `list.json`**, never per item: every item of a list has the same actions (from his ask of
   2026-11-21: form specifications built out per task list, in the list's configuration).
10. **Arguments, not command text** (AF-4.2). It costs the convenience of typing a command line as one text, and
    buys that no item's content can ever change what runs. A command line as text is what `terminal` is for, where
    the user reads it before he sends it.
11. **The approval stays code** (AF-8.4).
12. **The name is "actions"**; the action keys become actions with a key in the conversion (AF-3.3).

## 11. The configuration is a file a person edits

- **AF-11.1 One JSON file, opened from the list.** A list's configuration is its `list.json`, plain JSON, and
  nothing of a list is configured anywhere else. Context, on a list: **Edit the list's configuration** (Ctrl+J, Open
  in axJSON elsewhere, named for what it is on a list) opens it in axJSON. A list that has no file yet gets one
  written first, with its fields as they are and an empty list of actions, so that there is something to edit and
  its members are there to be filled in: the fields the list's items hold, each once, typed by JSON's own kind of the
  first value (true or false a check, a number a number, a text of several lines a long text), or Done, Start, Due
  and Estimate (a number, SPEC.md TK-4.13) for a folder without an item; the same file is written, in the same step,
  by the first item added to such a folder (`ItemFolder.StarterConfig`). When axTask's window comes back to the
  front, it looks at the configuration it opened this way; when the file changed, it reads the panes again and says
  what the file holds now in one line ("The list's configuration changed: 5 fields, 2 actions", with what its reader
  passed over; or that it does not read, AF-11.7). There is no form of axTask's own for making an action: the
  configuration is the file, edited in axJSON.
- **AF-11.2 The members**, all there are:
  - `"format"`: `axkit-list 2` (section 13: the shape before it is converted, never read beside this one).
  - `"details"`: the list's own values, by name: `"Notes"`, `"Section"`, and, for a list whose items have an
    `Estimate` of type `number`, the two settings of its timeline (SPEC.md TK-4.13): `"hours a day"`, a
    number above 0 and at most 24, empty or missing for none, and `"days worked"`, the days of the week with commas
    between them, empty or missing for every day. Written by the person, never guessed: the list's details show them
    under names that are instructions, "Hours of work a day, for the timeline" and "Days worked", whether the file
    holds them or not, a value that does not read is refused with its sentence, and the days are written in the
    week's order (`AxTask.Core/Timeline.SettingValue`). `"template"` (SPEC.md TK-4.1b): the name of the
    template the list was last given, which the details' line Template shows and changes; a hand edit afterwards
    keeps it.
  - `"item fields"`: **the fields of the list's items**, in the order they are shown; each a `title`, a `type` and
    the `value` a new item starts with, a choice with its `options` (`"new item"` in the earlier format).
  - `"actions"`: section 3 (the `"keys"` of the action keys become actions in the conversion, AF-13.6).
  - Anything else is kept as it is and means nothing (IA-4).
- **AF-11.3 Hide, keep, restore** (the maintainer's decision of 2026-11-21). An item of a list shows its Title and
  then the fields the list's configuration names, in the configuration's order. A field the configuration names and
  the item's file does not hold is shown empty, and is written into the file when it is first given a value. A
  field the file holds and the configuration does not name is **kept**: it stays in the file with its value, is
  not shown among the fields, and is shown again, with the value it had, as soon as the configuration names it
  again. Nothing a change of the configuration does ever removes or rewrites a value in an item's file.
- **AF-11.4 What is kept is said.** The detail pane's last line of such an item is "2 more fields kept: Sprint,
  Old priority"; Enter on it reads them with their values, read-only. So a hidden value is never a surprise, and a
  field renamed in the configuration (a new name is a new field) is seen at once: the old name stands among the
  kept ones.
- **AF-11.5 One rule for every list.** A list whose configuration names no field shows its items' Titles alone, and
  what an item holds besides is kept and named in its last line, as in any list. An exception for such a list
  ("a list without named fields shows every field") would make the last field one takes out of a list the one that
  brings every hidden value back into view (take Done out of a list that has only Done, and Done shows again, as a
  field of no list); one rule is simpler to hold in the head.
  A folder with no `list.json` at all is AF-13.4's case: every value as text, nothing changed, until the
  configuration is written (AF-11.1). The gathering lists (All tasks, the date lists, a search) read each item
  through its own list's configuration.
- **AF-11.6 A type that changed.** A value the field's new type cannot hold is shown as its text with "kept as
  text: the field is now a date", is not changed, and is replaced only when the user gives the field a new value.
- **AF-11.7 A configuration that does not read** (a comma too many after an edit) changes nothing in the folder:
  the list is shown as one without a configuration (every value of an item as text, no actions; AF-13.4), its row
  says "its configuration does not read", the level and the detail pane say "The list's configuration does not
  read: it is not JSON at line 12. Ctrl+J opens it", and axTask writes nothing in that list until the file reads
  again: no item changed, none added, no detail set. A name written twice in one object, anywhere in the file, is
  such a file too: "does not read: it names a member twice" (an item's file with a name twice is a damaged item,
  SPEC.md TK-4.6; both are read through `AxKit.Core/JsonText`, since .NET's own reader lets such a file through and
  fails later, where nothing would catch it and the list would not fill at all). A member of the wrong kind (actions that are no list, an item
  field without a title, two fields of one title, a field named Title or schema, a type this version does not know,
  which is read as text) is passed over with its own sentence in the list's details and in the line said on coming
  back from axJSON, and the rest of the file counts. A change of the fields (a checklist made plain, a template
  applied) writes every item field passed over back as it was read, after the field it followed
  (`ListConfig.WithItemFields`, tested); a second field of a title goes with that field when the change takes it
  away, since, kept alone, it would be read as the field taken away. While `"item fields"` itself is no list, the
  list's items have no fields, what the file holds there is kept, and a change of the fields, which would write over
  it, is refused: "The list's item fields are not a list: Ctrl+J opens its configuration in axJSON to mend"
  (`ListConfig.ItemFieldsNotAList`, `AxTask.Core/TaskRules.FieldsChangeRefused`, tested); so is the conversion of an
  earlier item written into such a list (AF-13.6).
- **AF-11.8 axPass is left as it is**: its entries are KeePassXC's and have no list configuration. The item
  window's shared code learns a list's field order from the app (`ItemForm`), and only axTask gives one.

## 12. The options, for axJSON

- **AF-12.1 A small table, written once.** Every member of the configuration and the values it can take are one
  table in code (`AxKit.Core/ListOptions`, AF-12.6), by which a test holds this document's lists. Where a value is
  one of a few, the table names them: a field's `type` (`text`,
  `longtext`, `number`, `date`, `datetime`, `check`, `choice`, `link`: the item format's own, `FieldTypes.All`), an action's `does` (`set`, `move`, `open`, `run`,
  `terminal`), its `key` (the eighteen), `folder` (`list`, or a path), `required` and `hidden` (`true`, `false`).
- **AF-12.2 As a file axJSON loads.** The table is written out as one small JSON file of axKit's own shape,
  `docs/axKit/axkit-list 2.options.json` (`ListOptions.FileName`): for each kind of object (the configuration, a
  field, an action, a form's field) its members in order, each with a line that says what it is and, where it has
  them, its values. It is not JSON Schema, which stays a non-goal of axJSON (its SPEC, G3): a list of names and
  choices, nothing that validates.
- **AF-12.3 What axJSON does with it** (axJSON's SPEC AJ-5). For a file whose
  `"format"` axJSON has such a table for: at a value that has choices, a command lists them and writes the one
  chosen; in an object, a command lists the members it can have and does not have yet, with what each is, and adds
  the one chosen with a first value. So a configuration is written by choosing, and nothing has to be remembered.
- **AF-12.4 One link, followed by both apps** (the maintainer's ask: "a linked json that has allowed options"). The
  link is the one an item already carries: axJSON, opening an item with a `"schema"` member, reads the configuration
  it names and knows each member's type and options from it, as axTask does; a configuration is known by its
  `"format"` (AF-12.6). So the options, the field types and the kinds of control are held in plain JSON, in one
  place, for every program that reads the data.
- **AF-12.5 How axJSON offers them: the proposal, to be settled when axJSON is taken up.** The maintainer named three ways
  and left the choice open. Proposed, simplest first: (1) in the text, on a value that has options, a key
  steps to the next and the previous option, as Right and Left do on a choice in axTask's fields, and a command
  opens the list of them; a date takes `today` and `+3`. This needs no new view and is where to begin. (2) A form
  view of the whole file in place of the text, one command to go there and back: the same form axTask opens on
  Enter (AF-14.1), built from the same linked file by the same shared code, so that it is written once. The text
  stays the truth, and the form is another way to change it.
- **AF-12.6 As built** (axJSON's SPEC AJ-5 says it in full). The table is `AxKit.Core/ListOptions`,
  not a class of axTask: axJSON reads it, and an app never references another; axTask's test holds the actions'
  side of it to the actions' reader. The file is
  `docs/axKit/axkit-list 2.options.json`, named for the format, written from the table and held by a
  test; it is in the repository for other programs, and axJSON uses the table in code. A configuration is known by
  its `"format"`, and names no options file itself: a file shipped with axKit has no place a `list.json` could link
  to. An item is known by its `"schema"` link, which axJSON follows to the configuration beside it, on this
  computer only. Of AF-12.5's ways, the list and the step in line are built (Ctrl+P and Ctrl+D, Ctrl+Shift+D on a
  value; Ctrl+M for an object's missing members); a date's `today` and `+3` and the form view are not, and stay his
  to settle.


## 13. An item is its values, read through its list's configuration

The maintainer's decision of 2026-11-21 (agreed in principle on 2026-11-10). Giving every field of every item its own
type, control and options, as the earlier format does, is what he calls a nearly impossible task to keep right, and
it is: the same fact written in a thousand files cannot be changed in one place.

- **AF-13.1 The file.** An item is one JSON object of names and values, and one link:

  ```json
  {
    "schema": "list.json",
    "Title": "Fix the tap",
    "Done": false,
    "Due": "2026-11-30",
    "Notes": "Under the sink.\nBring the wrench."
  }
  ```

  Title first, then the configuration's fields in its order, then what is kept (AF-11.3), one member a line. A
  value is JSON's own: a text, `true` or `false` for a check, a date as `2026-11-30`, a choice as its option's text,
  a link as a path relative to the file.
- **AF-13.2 The link.** `"schema"` is always there: the path, relative to the item's file, of the configuration it
  is read through. For an item of a list that is `list.json`, its folder's own. It is the one name a field cannot
  have. An item moved to another list keeps the same words and is therefore read through its new list's
  configuration; what that one does not name is kept, and comes back if the item returns (AF-11.3). A file in the
  item's own folder is read wherever that folder is, a share or a mapped network drive included, since the folder
  was read to get the item; a link that leaves the folder (`../Shared/list.json`) is followed only on a drive of
  this computer, the rule for links between items (SR-65), and never when it is a whole path
  (`ItemFolder.ConfigurationFile`, tested; were the own folder's file held to that rule too, every item of a folder
  of lists kept on a server, Documents redirected to a share, would be shown as text that nothing could change).
- **AF-13.3 Everything of a field but its value is the configuration's**: its type, its options, the value a new
  item starts with, its place in the order. A change there holds for every item at once, and no item's file is
  touched by it.
- **AF-13.4 Read through the right configuration, or not at all.** An item whose `"schema"` names a file that is
  not there or does not read is shown with its names and values as plain text, read-only, with one line that says
  why ("Its configuration, list.json, is not there"); nothing is guessed from the values, and nothing is written.
  The gathering lists read each item through its own list's configuration (AF-11.5). An item's kind of file is
  known by the `"schema"` member.
- **AF-13.5 One format in the app.** axTask reads and writes this shape and no other. There is no second reader
  kept beside it.
- **AF-13.6 The conversion.** A list in the earlier shape (`"format": "axkit-list 1"`, items with `title`, `type`
  and `value` objects, `"new item"`, `"keys"`) is recognised when it is met: its row says "earlier format: Enter
  converts it", and opening it asks once, "This list is written in axTask's earlier format, and is not opened until
  it is converted. Convert it? A copy is kept among the Archived lists", with what changes, that Ctrl+Z takes it
  back, and that a copy of axKit older than this one does not read a converted list. With more than one such list in
  the folder of lists, the question has a third answer, "Convert all N lists" (ten lists should not be ten
  questions). Convert copies the folder's files into the Archive as `<name>, before conversion` (the
  Archive and not beside the list, where the copy would itself be a list of the earlier format among the user's
  own; with several lists, every list is planned before the first copy is made, and a conversion that cannot be
  prepared or written leaves no copy behind, `ListConversion.Prepare`), then writes the configuration and every item anew, as one step that Ctrl+Z takes back
  (whole or not at all: a file that cannot be written takes the ones written before it back, `Changes.Apply`):
  the fields of `"new item"` and of the items themselves become `"item fields"` (the configuration's own first; a
  field only some items hold is added after them, so that nothing is hidden by the conversion), every item becomes
  its values, the list's `"fields"` become `"details"`, and `"keys"` become actions. A list not converted is not
  opened, and the gathering lists leave it out and say so in their name ("All tasks, 3 items, 1 list in the earlier
  format is not read: Old. Open one to convert it"). The converter is a module of its own (`AxKit.Core/Conversion`,
  a folder and a namespace apart, with its own tests and the earlier shape's reader inside it: `EarlierFormat`,
  texts in and texts out, and `ListConversion`, the folder's side): the apps' code calls it where a list is met and
  knows nothing of the earlier shape. It sits in the shared code, beside the item format, because two things meet
  earlier lists: axTask, and the report form's own list (`reports.md` RP-5.1), which is converted without a question
  the first time the form or the sender meets it, a copy kept beside it, since a report that waits there must still
  be sent. A later change of format gets a converter of its own beside it, and the app still reads one. Nothing is
  dropped by it: a name that cannot stay (a field called `schema`, a second field of a title, a field without one)
  is kept under another name, which is a field of the list too, and said; a file that is neither of the earlier
  shape nor an item of the shape now is left as it is, and said; an item already of the shape now is left without a
  word, and a list half converted (one an earlier version of axKit wrote an item into) is finished the same way.
  Such a list whose `"item fields"` is no list (a file mended by hand, AF-11.7) is not converted, since the fields
  the earlier items bring would be written over what the user wrote there and the converted items would show no
  fields: Convert says "The list's item fields are not a list: Ctrl+J opens its configuration in axJSON to mend" (the
  list's name first when several are converted), the same words as a change of the fields, and nothing is written
  and no copy made (`ItemFolder.ConversionRefused`; `EarlierFormat.Convert` refuses the same, which the report form's
  list logs, tested). The code: `ListConfig`, `FlatItem`, `ItemView`, `Conversion`, and in axTask `ItemFolder`, `TaskForm.Conversion.cs`;
  window scripts 12, 16 and 17 of `tests/scripts/axTask`.
- **AF-13.7 What moves with it**: the scripts of `tools` that read and write the lists (`items.ps1`, `item.ps1`,
  `approvals.ps1`, `outside-report.ps1`, `reports-check.ps1`), axTask's part of axKit Tools (`TaskTools`), the smart lists'
  conditions and the links between items are of this shape, and so are the maintainer's own lists. An approval's
  signature is over a report's values, not over the file's shape (OR-5.3), so the approvals given stand.
- **AF-13.8 axPass is not touched**: its entries are KeePassXC's. The shared item window (`ItemForm`) is handed
  fields and values by each app.

## 14. The item's form, and the few ways of moving

- **AF-14.1 Enter on an item opens its form** (section 9, decision 7): one standard control for each field of the
  list's configuration, in its order, by the bundle's rules for forms (bundle SPEC AX-8.10): the focus in the first
  field, Tab and Shift+Tab between the controls, each read by NVDA as what it is, Ctrl+Enter saves the whole form
  as one undo step, Escape leaves and nothing is changed. By type: a text box; a box of several lines; a check
  box; a date as a text box that takes a date, `today` or `+3` and says the day back; a choice as a list of its
  options. A choice is a list and not a group of radio buttons, by the maintainer's own earlier decision: in a
  radio group the arrows choose as they move, in a list they explore and nothing is chosen until one leaves it
  (AX-8.10 rule 2). The fields that are kept and not shown are named in the form's last line.
- **AF-14.2 The detail pane stays for reading.** Tab from the list reaches the item's fields as lines, read
  without opening anything, with the one-key changes it has (Right and Left on a choice or a check, Space on a
  check). Enter on one of its lines opens the same form with the focus on that field: an item's field has no notice
  of its own for a change.
- **AF-14.3 The few ways of moving, in every app** (the maintainer's direction, section 9, decision 7; to be written
  into the bundle's SPEC when the first app follows it). A window is made of three things and no more:
  - a **tree**: lines one moves through with the arrows, Right into a level and Left out of it (the navigators,
    the lists of every app);
  - a **form**: standard controls with Tab between them, where the arrows belong to the control one is in, which is
    why a form is its own place and never part of a tree. A question that takes one text (a new name, words to
    find, a passphrase) is a form of one field, with the same keys, and is not a third thing;
  - a **text**: read and written with the caret (the editors, a conversation, the text of a notice).
  A table and a graph have ways of moving of their own, and come when something cannot be done without them.
- **AF-14.4 A form the user can change is a template and its values, both JSON**, wherever it is possible and has
  a point: a list's items (section 13), an action's form (section 5), and what comes later. One shape for a field
  everywhere: `title`, `type`, `value`, `options`, `required`, `hidden`. A whole list's configuration ships as such
  a template too (SPEC.md TK-4.1b): the kinds of list are `list.json` files in
  `src/AxTask.Core/ListKinds`, embedded in the program and read by `AxTask.Core/ListKinds`, and a new kind is a new
  file. With the simple list they are the templates of a list (`AxTask.Core/ListTemplates.Choices`, the one place
  they come from): a list's details have the line Template, whose choice applies one (its fields, actions and
  timeline settings in place of the list's, the rest of the list and every item's values kept, AF-11.3), and New list
  from a template is the item's form (AF-14.1) of a name and that choice. They are not axTemplate's templates, which
  are texts put into a field.
- **AF-14.5 JSON, not YAML** (the maintainer's decision of 2026-11-21, on his question). JSON stays, for four
  reasons. Its structure is said by characters that
  are there, braces and brackets, while YAML's is said by how far a line is indented, which a screen reader does
  not speak unless asked and which a single space changes without a sound: his own worry, and the deciding one. A
  JSON file that is wrong does not read, and says where; a YAML file that is indented wrongly reads, as something
  else. YAML guesses types (`no` is false, `1.10` is a number, a date becomes a date), and JSON never does. And
  .NET reads JSON by itself, while a YAML reader would be a package, which the bundle does not take, or a parser
  of our own. What makes a file hard to read is not JSON but a shape of three members for every field, the earlier
  format's. The flat item of section 13 reads as a list of names and values, nearly what YAML would give, without
  its risks; and axJSON is the tool that moves through it by structure.

## 15. One way to change an item by name

The maintainer, 2026-12-03: "please ensure axtask has a clean api for changing an item and its properties by name.
this should be simple like updateItem(key->newValue) or give the nested key to make it able to target deeper levels
if that is ever needed. axtask is the center of executive function."

- **AF-15.1 One function.** `AxKit.Core/ItemChange.Set(item, key, value)`, or `Set(item, map)` for several values at
  once, is the only way a value of an item is changed: by the item window's field commands (Space, Right and Left,
  Enter's notices) and its form (AF-14.1), by a list's set action, its `then` and Set fields (`ActionKeys.ApplySet`
  calls it), by Ctrl+Enter's Done, by the review of due items' Raise its priority and Move its date (SPEC.md TK-4.12),
  by a rename, by the links that follow a move, by the new item of axKit Tools
  (`TaskTools.NewItem`), by a new item's title words and its Created date, by axTemplate's rename and axPass's, and,
  in its own words, by `tools\item.ps1 set` (AF-15.5). It is shared code since it serves two apps' window
  (`ItemForm`, axTask and axPass). It writes nothing: it returns the changed item and what changed, each key
  with its old and new value, or the refusal's sentence and no item; the one writer of an item's file stays
  `ItemView.Changed` (axTask's `ItemFile.TextWith`), and an item's file is changed by name through `SetFile`, which
  reads the item through its list's configuration, changes it, and writes only what changed. Several values are one
  call, one write and one step of Ctrl+Z. Undo writes a file back as it was and sets no value.
- **AF-15.2 The key.** A field's title as the list's configuration has it, found without regard to case
  (`priority` is Priority). A level below a field is written after a full stop, `Details.Link`; a full stop that is
  part of a title is written twice, `v1..2` for the field v1.2 (`ItemChange.Key` makes a key of a title, `Levels`
  reads one back; a key with an empty level, `Details.`, is refused with the rule). A level below a field has no
  type in the configuration, so its value is kept as it is given; an empty field becomes an object of members, and
  a field that holds a value of its own has no levels: "App.Kind: App holds a value, not fields of its own".
- **AF-15.3 The value is checked against the field's type** as the list's configuration gives it, and the refusal
  names what the type takes: a choice takes one of its options, in the options' own spelling, or empty ("Priority:
  Urgent is not one of its options: High, Normal, Low"); a date takes 2027-01-31 or empty ("Due: Not a date:
  tomorrow. A date is written 2027-01-31, or empty for none"; the words a person types in the window, today, +3, a
  weekday, are the form's and the notice's, which turn them into this form first); a date and time 2027-01-31T14:00
  or empty; a check true or false ("Done: Not true or false: yes"); a number a number or empty ("Estimate: Not a
  number: three"); a text one line; a long text and a link any text; a field of a type this version does not know
  the value as it is given; the Title one line that is never empty. Null is the field's empty value.
- **AF-15.4 A field the item lacks** is refused by name with the fields it has ("Urgency is not a field of this
  item. Its fields: Title, Done, Priority"), unless the caller may add one: a list's set action may (RP-8.1), and
  the field is added at the end, typed by the value's own kind. A set action whose value its field's type does not
  hold is refused whole, nothing written ("Priority high: nothing was set. Priority: Urgent is not one of its
  options: High, Normal, Low").
- **AF-15.5 The tool.** `tools\item.ps1 set -Name <words of the title> -Field <key> -Value <value>` sets one value
  of an item of the priorities list with the same rules and the same words of refusal, after "Not written: ", and
  prints one line: "Priorities list, Priority High: <title>". `release` is its short way for the field Release. The
  Title is not set by it (axTask renames the item's file with its Title), and Done set to true waits for the
  maintainer's open asks as `done` does. `ItemScriptTests` runs it on a temporary list and holds its refusals to
  `ItemChange`'s, word for word.
- **AF-15.6 Held.** `ItemChangeTests` holds the rules; its source check fails on any file of `src` that sets a value
  into an item's document but `ItemChange`, or writes a value into an item's file outside the places it names, each
  with its reason: the writer itself (`ItemView.Changed`, `ItemFolder.NewItemFile`), the converter of the earlier
  format, the report sender, which sets its own report's Status without reading the list's configuration so that a
  report is sent while the user's list.json does not read (RP-6), and an approval, which writes the entry's own
  values, never through a configuration's view (OR-5).
