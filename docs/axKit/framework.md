# The framework: a few window types on shared components

The maintainer's direction of 2026-11-22: a component library and a framework of interaction, window layout and
workflow, a constrained set of discrete window types that all use shared infrastructure, the smallest set of
interfaces that can support as many programs as can be mapped into them, so that the interface stays consistent and
easy to tweak if something goes wrong; and his leave to try to force the other apps into the shared framework,
consolidated as far as possible, so that the user remembers only the simplest set of heuristics. So where an app's own design and the
simplest shared shape differ, this document takes the shared shape (section 9). Requirements are numbered FW-n.m;
which app is on which type is `Dispatch.Apps` (`src/AxKit.Core/Dispatch.cs`, each app's `Window`), and each
component, each window type and each app's note the data of `docs/axKit/components.json`; `tools/components.ps1`
prints them as one page.

## 1. Summary

- **Components.** A window is made only of a few canonical pieces: the list, the text to read, the field, the
  choice in the field's place, the form, the notice, and the furniture every window has (menu bar, Context, status
  bar, palette). Each is one class of `AxKit.Forms`, with its keys, its words and its entry event.
- **Window types.** Every app's window is one of four types, each one piece of shared code: the conversation
  window, the editor, the navigator, the hotkey window. A fifth, the graph, comes much later and is not started.
- **An app adds only** its data (what the rows or the text are, how they are read and written), its commands on
  them, its keys, and its message passing with the program under it.
- **Every app is on a type** (`Dispatch.Apps`, printed by `tools/components.ps1`): axMedia, axProcess and axFile are navigators, and axCalc
  is a conversation window. The work left is to move the rest of axFile's commands onto the navigator's own, to
  make every list of items the one selectable list, and to lift what two apps of one type still do each in their
  own code into the type; the misfits of each key family under the rules of bundle SPEC AX-8.18 are the key
  audit's item.
- **Held by tests**, not by memory: which classes a window may derive from, which controls it may hold, and that
  every component raises its entry event.

## 2. Words

- **Component**: a control of the shared code that a window is composed of.
- **Window type**: a window's whole shape and interaction, as one shared class an app fills in.
- **Pane**: a component of a window that can hold the focus.
- **The row you are on**: the row the arrow keys chose, which NVDA reads. **Selected** rows are the ones marked
  with Space (SPEC AX-8.16). The two are never called by the same word.
- **Level**: what a list shows that one can go into and come out of (a folder, a list of items).
- **View**: another content of the same list, changed by a key, with its own row kept (Changes, Log, Branches).
- **Entry event**: the kind of event a component raises when the focus arrives in it from outside it.

## 3. The components

This section says what stands today. The maintainer decided on 2026-12-31 that the pieces are one closed list in three
layers, primitives, components and windows, each piece written anew from its specification and locked on a bench (not
built): `plan.md`, "The component library". There the list, the text to read and the field below are primitives, and the
choice, the form and the notice components. The specification of each, worked out with the maintainer that day, is
`pieces.md`: there the choice, the form and the notice are one component, the dialog. Sections 3 and 4 say what stands
today; what the window types become is "Decided on 2026-12-31, not built", at the end of section 9.

- FW-3.1 **The list** (`AxKitList`, with `ListSelection` for selecting): rows moved through with the arrow keys.
  Type-to-find, the edge sound at an end with the row said after it, rename in place and the selection are the
  component's. Every list of
  items a user acts on is this component with its selection on: Space selects everywhere (his decision), with the
  keys and words of AX-8.16. A row that cannot be selected says why.
- FW-3.2 **The text to read** (a read-only `AxKitTextBox`, the conversation's `TranscriptView`, a notice's text):
  the caret moves only on the user's command; letters jump by heading and the like; Ctrl+F finds.
- FW-3.3 **The field** (`AxKitTextBox`): one line or several, with the mode key (AX-8.13) and "new line" said.
- FW-3.4 **The choice in the field's place** (`ControlArea`): what a window waits on, a list of answers or a
  small field, shown where the field is, never a second window.
- FW-3.5 **The form** (`FormControls` through `ShowForm`): several standard controls for one action.
- FW-3.6 **The notice** (`OverlayPanel`): a text with its buttons over the window; a question is a notice.
- FW-3.7 **The furniture**: the menu bar in the bundle's order (AX-9.1; a window over an outside program adds the
  program's menu, named for it, between Context and Options), the Context menu of what you are on
  (`ContextBarMenu`), the status bar of two parts (`StatusLayout.Pair`), the command palette, F1.
- FW-3.8 **Entry events, raised by the component itself** (his decision of 2026-11-22: "as automatic as possible
  so it is not another coding paradigm that might be forgotten"; "Every focus entry, automatic"). When the focus
  arrives in a component from outside it (something opened, Tab between panes, back from a notice), the component
  raises its kind and the kind's sound plays (the family Openings, AX-7.11). Moving inside it is silent. No window
  raises these. A new component cannot exist without declaring its entry event.
- Each component's class, its entry events and its sound in plain words are on the page `tools/components.ps1`
  prints (`.\tools\components.ps1`), from `components.json` and `docs/axKit/families.json`: the choice in the
  field's place raises a list's or a field's entry by what it holds, a form one entry for the form and none per
  control, and the notice none of its own, the entry being that of what holds its focus.

## 4. The window types

### 4.1 The conversation window (`ConversationForm`; over a program, `ConsoleForm`)

- FW-4.1 Two panes: the text of what was said, above, and under it the field, or the choice that stands in its
  place. Every pane key switches between them; Escape in the text goes to the field. A line of the text can be
  taken into the field with Enter. For a program one talks to in turns.
  The type is two classes: `ConversationForm` is the shape alone (the text, the field, the choice, the pane keys,
  find, the bookmarks, the Context menu on a line, the status bar, the signals and the music) and knows no program;
  `ConsoleForm` derives from it and adds a program under it (the process, the writes, the recording, the folders,
  the question before closing). A window without a console program derives from `ConversationForm` (axCalc,
  axChatLocal).
- Apps: axChatCloud and axTerminal, whose difference is the program, its keys and how messages pass; axCalc, which
  has no program: its text is the answers given, one line an answer, in a line store of its own, and Enter on a line
  takes the line's expression into the field; and axChatLocal.
- FW-4.2 **The type's, not each app's** (`ConsoleForm.Field.cs`, `ConsoleForm.Options.cs`, `ConsoleForm.Session.cs`,
  `ConsoleKeys`), since both console apps would otherwise do it in their own files in the same way:
  Enter sends and Escape only announces in the field; Ctrl+Enter sends; a line taken into the field; the three
  places on Alt+1, Alt+2, Alt+3 (until release 6: section "Decided on 2026-12-31, not built", 6); the Options of sounds; the folder's handling; the restart; the question before
  closing. "When it is done", the chimes and the music are the conversation window's (FW-4.1,
  `ConversationForm.Signals.cs`). Each app's own, each for a reason, and open to the maintainer's word: the Session
  menu, the speech choice, and the consent before the first start (the window base's `HasConsent`, called by each
  app).
- Other programs of this kind (a second agent, a database shell) fill the same places and get the same window
  (rule 12).

### 4.2 The editor (`TextEditorForm` with `EditorApp`)

- FW-4.3 One pane, the text, with the choice in place under it for Go to line and for the options of a place; a
  read-only variant with a list of details under it.
- Apps: axDown, axJSON, axRead. They share the whole shell; each gives its jumps, its commands, and its offers.
- FW-4.4 **The options of a place** (`EditorOffer`, each with the key its app gives it in its own table; axJSON's
  AJ-5, Ctrl+P the list of them, Ctrl+D and Ctrl+Shift+D the next and the previous, Ctrl+M add a
  member) are the type's, open to every editor. axDown has none yet; what
  it would offer (a heading's level, a link's target, a list item's check) is a later item.
- Nothing structural is left to do in this type.

### 4.3 The navigator (`ItemForm`, made general)

- FW-4.5 One list of rows, with levels to go into and out of; optionally a second pane that shows more of the row
  you are on. **One rule for moving**: Right goes into a row that holds a level, Left and Backspace go up. Enter
  opens the row (goes in, or does the row's own opening), Space selects, Ctrl+Enter is the app's main action,
  Delete removes, F2 renames where rows have names, Escape gives up a selection, then goes back
  from the second pane, and Ctrl+Delete clears a filter. Every pane key switches panes.
- Apps: axList, axPass, axMCP, axWorkflow, axMedia, axProcess, axFile.
- FW-4.6 **No views.** A list has no second way of changing what it shows, and no keys for one.
  axProcess's three contents are three rows of the top level that one goes into with Right: Processes, Services and
  Startup. The count of each is in its row, as a list's count is
  in axList. Each level keeps the row one was on, as levels do.
  axProcess: `ProcessForm` derives from `ItemForm`. The window starts inside Processes, so that the common use costs
  no key; Left goes up to "This computer, 3 lists". Tab does not go round the three. Alt+1, 2 and 3 (until release 6) are jumps
  straight into a list from anywhere, like axList's keys to a list (the assistant's reading of decision 1, for the
  maintainer's word and the key map's audit: what goes is the second way of changing what the list shows, and a
  jump to a level is not one). Reading off the UI thread: the app turns the type's own way into a list down with an
  empty reason (`EntryRefused`), reads, and only then sets the level and fills. Space selects processes and startup
  programs, and Delete acts on all the selected after one question.
- FW-4.7 **What the type needed to take them**, each from the app that had it:
  1. Reading a level off the UI thread, a late answer dropped, "reading" as a state (axFile, axProcess).
  2. The second pane as one of two kinds, or none: the fields of the row (the detail pane), a text to read
     (no app uses it since 6.1). A third kind, a log of lines, held axFile's Favorites list on the left of its
     folder list until 2026-12-20, and went with it (point 8).
  3. Filter and sort (axFile, axProcess).
  4. The selection always available, rows saying whether they can be selected (built for axList and axFile).
  5. The line of an empty level and the line that says what is not shown (axFile).
  6. The rows offered in the command palette (axFile).
  7. An area of the app's own beside the panes (axMedia's video), and the status bar's first part free for what
     the app has to say of the moment (what plays).
  8. A field above the list, the window's other stop for Tab beside the list, in a navigator with no second pane
     (axFile's address field; the maintainer's word of 2026-12-20: "the address bar and the item list is the main
     stable parts of axfile so there are only two tabs always").
  In `ItemForm`, with nothing changed for the four item apps (`Pane`, `PlaceWith`, `StatusState`, `EmptyLine`):
  point 1, the busy state and the read ticket the three apps each kept (`ItemForm.Work.cs`; `EntryRefused` starts
  the read, and `UpLevel` is the app's where the level above is read too); point 2, the pane as none
  (`SecondPane`); point 8, the field above the list (`AddressName`, its instruction as its
  name, null for none; `AddressField`, the bundle's field of one line, docked under the menu bar, its entry sound the
  field's own; `InAddress`, where its keys act; `FocusAddress`, the focus there with the whole text selected): Tab,
  Shift+Tab and the bundle's focus keys go between the list and it, the window opens in the list, the place is
  `address` (`ItemPlaces.Address`), and while it has the focus `InNavigator` and `NotRenaming` are false, so that no
  command of the list or of the window acts from it; what Enter, Escape and its other keys do is the app's, its
  commands registered with `InAddress` before the shared keys, as the rename box's keys are its own (a window with
  the field and a second pane is refused as it is placed); point 3, filter
  and sort, for every navigator (FW-4.10a); point 5, the line of an empty level and the line of what is not shown
  (`AfterRowsLine`; a command on a line that is no row says that line, `NoRowSaid`); and point 7. A shared key the
  app gave to a command of its own that acts anywhere, or in the very place the shared one acts, is left to the app
  (`KeyTakenWhere`), which is what lets a window move onto the type with its own commands first and give them up
  one by one. Not to be built: point 6, the rows in the command palette, in any navigator (the maintainer,
  asked on 2026-11-23 whether every navigator should offer them: "Remove it from axFile too"). The palette holds commands only (bundle AX-10.5).
- FW-4.8 axList and axFile are the same window: one shows folders of items with a pane of fields, the
  other folders of files with the address field above the list and no second pane (FW-4.7 point 8;
  docs/axFile/SPEC.md AF-2.1, AF-D1; until 2026-12-20 the Favorites list was its second pane, of the log kind). Its
  bookmarks are a notice on demand, Ctrl+B, whose field and list of matches are the command palette's own
  (`AxKitForm.Matches.cs`, AF-9.1), and the history of operations has no pane (AF-9.2, AF-9.3). Their difference is
  their data and their commands.
- FW-4.9 **axMedia is a queue and its controls**, a navigator of one level whose rows are what will play (the
  maintainer: "maybe it just uses axfile as the content chooser and axmedia is just a queue and control area").
  Files are chosen in axFile and handed over (Ctrl+Enter plays a folder, Ctrl+Q adds); axMedia keeps no file
  browsing of its own beyond Open, which is Windows' picker. Space selects rows, Delete takes the selected ones out,
  Ctrl+Enter plays and pauses, Enter plays the row.
  `MediaForm` derives from `ItemForm` with one level and no second pane; the list, the selection, find, the Context
  menu and the navigator's keys are the type's, and what is left in the app is the queue's commands and the player.
  What the type has for a window like it, in `ItemForm`: Enter on an item as the app's own (`OpenItem`), the app's word for a row (`RowNoun`), a Context menu
  of one kind of row, and the navigator's keys an app has no use for left out (`KeysWithoutUse`: a queue has
  nothing to rename, to undo or to refresh, and no second list, so F2, Ctrl+Z, F5 and Ctrl+Shift+N are no keys
  of axMedia, rather than keys that say "not here"). One navigator key stays axMedia's own: Ctrl+N is New window;
  What is playing is the bundle's F7, the speed Ctrl+U and Ctrl+Shift+U, Alt+Up and Alt+Down move a file in the
  queue as the moves of every list (FW-4.10b), and Ctrl+Shift+Up and Ctrl+Shift+Down go between sections as
  elsewhere (bundle AX-8.19). Right, Left and Backspace in the queue play the edge sound (in a plain Windows list
  they move the row), the Context menu's item for an empty queue reads "Queue is empty", the words of the empty
  line, and the status bar says how many files are selected.
- FW-4.10 (the navigator of an access layer that left the bundle in 6.1, with the text as its second pane; it comes
  back from `docs/axKit/plan.md`, "Still to come").
- FW-4.10a **Filter and sort are the navigator's, in every app on it** (the maintainer, 2026-11-22: "i want any
  list to be able to be filtered or sorted"; what the user gets is bundle SPEC AX-8.17). The app gives its
  level's rows; the type decides which of them are shown and in which order, between the read and the list
  (`ItemForm.Arrange.cs`, the rules in `AxKit.Core/ListArrange`). Options begins with Filter… and Sort by in
  every navigator, put there by the type, without keys (his choice). What it asks of an app:
  - nothing, for the filter and for the two default orders (the list's own, and by name);
  - its orders by name and the chosen one, when it has orders of its own (axFile, axProcess), the app then
    giving its rows in that order;
  - a sort that is true to what the list does, where the order is the content: axMedia's queue is the order the files play in, so Name reorders the queue itself and The order added puts it back (one order alone would leave Sort by out);
  - that a row's place in the list is never taken for its place in the app's own data: the row carries what the
    app needs in its `Tag` (axMedia's place in the queue, axFile's entry).
  For the maintainer's word, as built: the filter looks at a row's name, not at everything its line says;
  headings keep their own counts under a filter (axList's "Your lists, heading level 1, 3 lists" while one of
  the three is shown); axProcess's three orders are of its processes, and its services and startup programs
  stay by name whatever is chosen; a thing made while a filter hides it is made and said, and not shown.
- FW-4.10b **The moves are the navigator's, in every list on it** (the maintainer, 2026-11-30: "Alt+Up and Down
  move a list item, Alt+Shift+Up and Down move a section, in every list"; what the user gets is bundle SPEC
  AX-8.18, "The moves of every list"). The type registers Alt+Up, Alt+Down, Alt+Page Up and Alt+Page Down for the
  item, Alt+Shift with them for its section, and Ctrl+Page Up and Ctrl+Page Down for the section's edges, in the
  navigator and in a second pane that is a list (`ItemForm.Order.cs`, the rules in `AxKit.Core/ListMove`). What it
  asks of an app is one capability: `OrderRefused`, null where the order is the user's own, and `WriteOrder`, which
  writes the shown rows' new order into the app's data, selects the moved row and says the type's sentence; by
  default nothing moves and the key says the order the list is in. axList's items and axMedia's queue are its
  instances (axFile's Favorites were one until 2026-12-20; its bookmarks are by name); no app may leave the keys out (`ListMoveKeysTests`).

### 4.4 The hotkey window (`HotkeyForm`)

- FW-4.11 A window that a key brings up from anywhere: a field that always holds the caret, and under it a list
  the arrow keys move through from the field. Enter does the app's thing with the row; Escape hides.
- Apps: axOpen, axClipboard, axTemplate's launcher (the app's second window, beside its browser on the
  navigator), and axHelp, whose own window is one text to read and no list: its conversation
  is an axChatCloud window titled "axHelp", which the hotkey brings up (docs/axHelp/SPEC.md HE-2). In release 6 axHelp
  is a conversation window of its own (section 9, decision 8).
- FW-4.12 Its list never takes the focus, and is the canonical list in this one mode (`AxKitList.Field`): no tab
  stop, a focus it is given goes back to the field,
  no entry sound, and the field's keys move it (`MoveFromField`: the edge sound at an end, the sound of nothing
  found when nothing matches). The list under a notice's field, the command palette's, is the same list in the
  same mode. Since the field has the keyboard, Space types a space there: this type's list has no selection of
  several, the one stated exception to FW-3.1 (section 9, decision 7).

### 4.5 The graph (later)

- FW-4.13 A viewer and editor of things and their links. Named by the maintainer as the one further type, "much
  later when everything else that is core is stable and deployed". Not designed here, not started.

## 5. Every app, mapped

Each app's type is the one `Dispatch.Apps` gives its window, and what its window holds beyond the type and what stays
the app's own is its note in `components.json`; `tools/components.ps1` prints both as the table of its section "The
apps" (`.\tools\components.ps1`). No list of the apps is kept here.

## 6. What an app may hold

- FW-6.1 An app's window class derives from one of the type classes and from nothing else. Only the type classes
  derive from the window base. An app has one window class; one that needs a second whole window of another type
  (axTemplate: a launcher called in the middle of other work, a browser that is sat in) names it in
  `components.json` (`second window`, `second type`), and each is a start of its own, never a window one opens
  over the other.
- FW-6.2 An app makes no control of its own kind: every control it places is a component of section 3.
- FW-6.3 An app's code is: where its rows or its text come from and how a change is written; its commands on
  them, each one entry of the window's command list; its key table; its talk with the program under it, behind
  that program's one adapter (rule 12, `events.md`).
- FW-6.4 A difference between two apps of one type is one of those, or it is removed. A difference kept is
  written in the app's specification with its reason.
- FW-6.5 **The launch sequence** (the maintainer's words of 2026-12-21: "launch app by name grab selection if it
  exists, when app is launched put content in field and select it, then play noise for app and event"; the list of
  apps and the limits were left to the assistant's best guess the same day). An app started by a key of the bundle
  over another program, whose first field is for typing and where a text put there does nothing by itself, starts
  with the text selected in that program, in these steps, the same for each: the window in front noted before
  anything of axKit takes it; its selection read off the window's thread through the one take (`SelectionInFront`,
  security record SR-104: UI Automation alone, from the focused element of that window alone, no key sent, the
  clipboard untouched, nothing from a console, a password field or a sensitive window of axKit's; the window none of
  the app's own process, and in a test run none but the run's own, whose process carries the run's mark and runs
  the run's program file), any failure no selection; one line made of it
  (`AxKit.Core/LaunchText`: the first line that holds anything, white space one space, the other control and format
  characters taken out, a character still unseen written as list lines write it, then cut at a text element's
  boundary and never inside a written code, so that the line, codes counted, is at most 200 characters, and a second
  pass over it changes nothing); the
  window shown, the line put in the app's first field by the app's one function and selected whole, so that typing
  replaces it; then the app's opening and words exactly as when started with nothing. With nothing selected, or a
  line that comes out empty, the start is the start with nothing. The text is never in a log, a window title or a
  notification. The first three steps are `AxKit.Forms/LaunchSelection` (`FrontToTakeFrom`, `TakeAsync` for a
  window that is made already, `Take` for a start before its window, `TakeInHandAsync` for axTemplate's text whole
  with its place); on the hotkey window the whole sequence is one call of the app's `OnHotkey`,
  `HotkeyForm.ShowWithSelection(<the app's one function>)` (the take, then the window shown with the line in its
  search field, selected whole, after its opening), or `HotkeyForm.TakeSelectionThen` for an app whose field is
  elsewhere (axHelp). The take is a hotkey's press alone: never a second start's hand-over, a menu command or a start
  by axKit Tools, so that no program that starts an app gets another program's selection by it. The apps (the
  maintainer's word of 2026-12-22, "all apps in and out of axkit should just act on the selection, people need to be
  aware of their actions", every decision made as if axHelp were already local and secure): axOpen's search field
  (docs/axOpen/SPEC.md AS-4.5), axClipboard's search over its history (docs/axClipboard/SPEC.md CP-2.6), axHelp's
  conversation's message field (docs/axHelp/SPEC.md HE-2.10: the line goes to axChatCloud's window by the hand-over
  that already carries text between the two processes, a "selection" of `AxKit.Forms/AppMessage`, never a command
  line, which every program of the account can read; selected whole there, said as any text handed over is, "Text
  added to your message from another window, not sent", and sent only by the user's own Enter), axList's Add a task
  (docs/axList/SPEC.md TK-10.2) and axTemplate's launcher (docs/axTemplate/SPEC.md TP-4.9: its three keys take
  through the same take and refusals, and keep the text whole with its place, so that Put in and Replace at once
  replace it there as before). The other apps have no key of the bundle that starts them over another program, and
  join when one is made.
- FW-6.5a **The contract of the background process** (docs/axKit/plan.md, step 6, "What the others rest on"): the one
  background process that is to hold every key that works in any program starts each app by this sequence, unchanged:
  its steps above, its refusals (SR-104), the take at a key's press alone, and the scripts of each app started with a
  selection and with none (the test run's door hands words in place of a take: axOpen's and axClipboard's
  `--search-key`, axHelp's `--selection`, axList's `--quick-add --selection`, axTemplate's `--search`), passing
  unchanged, are its proof.

## 7. Held by tests

- FW-7.1 `ComponentsTests`: every app is on the type `Dispatch.Apps` gives it; every window class of an app derives
  from a type class (FW-6.1); no app has a window of its own on the bare window base, and a new app's window derives
  from a type; a second window class that `components.json` does not name fails (AX-7.2, one window).
- FW-7.2 `ListTests`: every list is the list. `ComponentsTests`, since 2026-12-19: no app builds a control of
  Windows Forms itself, derives a class from one or puts one into its window; the places that stood that day are
  named in `components.json` ("built by hand", each with why), each to go with the component library (`plan.md`),
  and a place it does not name fails.
- FW-7.3 A components file, `docs/axKit/components.json`, names each component with its class, its entry events and
  its keys by family, and each window type with its panes; a script prints a page from it
  (`tools/components.ps1`), each sound in the words of `families.json`; a test holds the sources to it. The same script says which apps replace each member of a
  type (`-Overrides`) and measures the code's shape (`-Shape`), both read from the sources.
- FW-7.4 `ComponentsTests`: no window raises an entry event; a component does (the four kinds named only where
  they are defined, in the components and in the one place of the window base that plays them).
- FW-7.5 `LaunchSequenceSourceTests`: every app of the launch sequence (FW-6.5, its one list in the test) takes
  through `LaunchSelection` and makes its line by `LaunchText`; no other file reads the selection or the text in
  hand another way, axTemplate's launcher included (its Put in's own reads for `{selection}`, TP-4.2, named with
  their reason); the take is reached by a hotkey's press alone, never a hand-over; the sequence refuses a shown
  window, a window of its own process and, in a test run, a window that is not the run's own, reads
  only from the window it judged (`LaunchSelectionTests` holds both rules), takes every failure for no selection and
  logs no text.
  `LaunchTextTests` holds the line's limits.
- FW-7.6 `MeasureScriptTests`: `docs/axKit/measurements.json` is the baseline the steps of `plan.md` are measured against: dated measurements of the shape
  of the code, what a new app of each window type must write itself, the counts of scripts, goals, checks and
  commands, and where the time of a start goes (the first start cold and the median warm, per app), each with its
  commit and the processors' load, taken by `tools/measure.ps1 -Write` and only ever appended; `tools/measure.ps1`
  prints the newest against the one before. The first measurement (commit 9d4de250) is what each is judged
  against. Steps 4 to 6 of `plan.md` are measured again in `shape` and `newApp` (how far two apps of one type differ,
  what a new app writes); the settings store of step 5 and the background process of step 6 in `starts` (`-StartTimes`,
  at a quiet time); every step in `counts`, which is also how fast a change is checked.

## 9. Decisions

### Taken under his word of 2026-11-22, "do not get too attached to the current design"

Each removed something an app had.

1. **Views go; levels stay** (FW-4.6). axGIT's and axProcess's three contents are three rows to go into. No key
   changes views there, and Tab in axProcess does not cycle them.
2. **axCalc is a conversation window.** A field with its results above it, a result taken back into the field with
   Enter on its line. No history line is removed alone with Delete; Clear history stays.
3. **axFile's selection is never written into its history of operations.** Space and Escape undo a selection; the
   history holds only what changed files.
4. **axMedia is a queue and its controls.** It keeps no browsing of its own; axFile chooses and hands over.
5. **axGIT is made simple**: staging acts on the selected files; Space selects.
6. **Tab switches panes in every window**; where there is one pane it does nothing.

### Decided by him on 2026-11-22 ("Yes, take all four as proposed"; axCalc: "should just be using the same as axclaude and axterminal")

7. **No selection of several in the hotkey windows**, since Space types into their field: the one exception to
   "Space selects".
8. **axHelp** stays a hotkey window, since being called from anywhere is its point. Its conversation is an
   axChatCloud window titled "axHelp" (his ask of 2026-11-10: a seamless conversation, just like axChatCloud's), so
   the conversation is the conversation window whole, and axHelp's own window is one text to read, a component
   (FW-3.2). So it is built. The maintainer decided on 2026-12-31 that axHelp's window is a conversation window, still
   opened by its key from any program; not built.
9. **The second pane of the navigator** in three kinds (fields, text, log), no more. (Superseded: the log kind
   went with axFile's Favorites list on 2026-12-20, so two kinds stand, FW-4.7 point 2. In release 6 there is no second
   pane; decided 2026-12-31, not built.)
10. **Enter on a row** keeps the app's own opening (a form in axList, the file in axFile, the text in axGIT, the
    details in axProcess, play in axMedia): the one key in which apps of the type differ.

No point is open.

### Decided by him on the night of 2026-12-25, not built

From the sittings of that night (`plan.md`, "The sittings before layer a, held 2026-12-25"). Each is
built with its step of `plan.md`; until then everything above stands as built.

1. **The place picker**, a shared component of `AxKit.Forms` made of axFile's address field and folder list
   (step 4; since 2026-12-31 it is the piece "The field with a list under it" of `pieces.md`): what it is and where it
   stands is SPEC AX-7.2, "Decided and not built".
2. **Every New of a thing with properties opens a form** (his words: "every app that creates a new thing that
   has any properties that can be set should open a form"), as a new chat's does. A new item of axList is typed in
   place since 2026-12-31 (`docs/axKit/apps-of-6/axList.md`).
3. **Session is the window and its access; the contents commands are in Actions.** No menu is added to the bar
   (SPEC AX-9.1).
4. **A list gone out of date stays still and says so** with one short sound, the double tick (the maintainer's
   choice of 2026-12-30); F5 updates it and keeps his row. Since 2026-12-31 this is only for a window that reads: one that edits holds its file
   from opening to closing, so its list cannot go out of date (SPEC AX-11.24; rule 6 of `apps-of-7.md`). axFile's list of
   a folder is no such list: it follows its folder by itself (the maintainer, 2026-12-18 and again 2027-01-01).
5. **Of two axKit windows on the same thing the second is read-only**, and offers to go to the first (step 6). It
   shows the copy it read and says that copy's time (2026-12-31).
6. Taken back on 2026-12-30: there is no main app. The inbox's window is axInbox's, on one list (step 6), and the
   forms of settings and permissions are axSettings' (step 6), each one page on the standard form mechanism.

### Decided on 2026-12-31, not built

The four window types stay. What each becomes in release 6 is `pieces.md`, "Windows", and which app is on which was approved
by the maintainer with the table of apps and windows. What changes from sections 3 and 4:

1. **The conversation window** (FW-4.1): Enter in the text does nothing, and no longer takes a line into the field. What
   waits for an answer waits in the queue, and F12 goes to it; Enter in the field is then refused with the reason, and the
   next Enter opens what waits. In the text V puts the line or the selection into the message as a quote, S goes to the
   next system line, and U with a kind's letter reads everything of that kind to the end (the maintainer, 2027-01-01).
2. **The editor** (FW-4.3): the text alone. axRead has no list of details under it; F8 shows them as information.
3. **The navigator** (FW-4.5, FW-4.7 points 2 and 8, FW-4.8): one list and nothing beside it, in every app but axFile. F8
   reads a row's details, Enter opens the row. axFile keeps its address field above the list, always there, and its
   bookmarks stand in the user's own order, no longer by name (the maintainer, 2027-01-01).
4. **The hotkey window** (FW-4.11): axOpen and axClipboard, axVault's search over another program, axAI's list of
   conversations, the search of workflows, axHelp's field with its list, and axFile's bookmarks and axList's lists in the
   round Tab makes from axOpen's search, its last place the open windows (SPEC AX-8.11; the maintainer, 2027-01-01). A
   selection in a window of a protected app is read only after a yes (the same). The conversation that axHelp's Ask
   opens is a conversation window (decision 8).
5. **Every dialog with a list of answers** takes Enter twice, or Shift+Enter once, in every window; a page of settings is a
   form with check boxes and radio buttons (`pieces.md`, "The two Enters" and "The dialog"; the maintainer, 2027-01-01).
   A permission request offers the same answers everywhere (SPEC AX-11.19).
6. **Tab and Shift+Tab alone** go between the parts of a window. The three places on Alt+1 to Alt+3 (FW-4.2, FW-4.6) and
   Ctrl+Tab go: Alt with a number or a symbol is kept free for the maintainer. Ctrl+M is Move in every window, and the
   looping sounds are on Ctrl+U (the maintainer, 2027-01-01; `pieces.md`, "Windows").
7. **The launch sequence** (FW-6.5) stays. In axHelp the line goes into the message field of its own window, with no
   hand-over to axChatCloud's (the assistant's reading of decision 8).
8. **What holds in release 6 is in `pieces.md`**, this page's filter and sort, moves, theme and order of the keys too.
   This page goes with the old windows (`files-of-6.json`, step 3), so nothing new is written here.
