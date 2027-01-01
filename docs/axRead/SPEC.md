# axRead — Specification

axRead is an app of the axKit bundle (`docs/axKit/SPEC.md`): a read-only viewer for one file, for a blind developer
who uses the NVDA screen reader. What NVDA was heard to say is recorded in `docs/axKit/nvda-test-record.md`. axFile
is file operations and management only; viewing is this app's, as playing is axMedia's (`docs/axMedia/SPEC.md`),
with a tight hand-over (AP-D1). The document is kept in step with the code (a behaviour change updates it in
the same commit). Requirements are numbered `AP-n.m` and decisions `AP-Dn`; the bundle's rules, AX-7 (accessibility),
AX-8 (keys) and AX-9 (the Window, axKit and Help menus), and axDown's (`docs/axDown/SPEC.md`, cited as "axDown AD-n.m") are cited by
number and not repeated. In axRead's code and documents, "SPEC.md" means this file.

## 1. Summary

One file in one window, to read, not to change: a read-only text named after the file, with every reading key the
bundle's texts have (AX-7.2): the arrows, Page Up and Page Down, Ctrl+Up and Ctrl+Down by line and Ctrl+Shift with them by heading in a Markdown file (by paragraph in any other), Ctrl+P by paragraph, find, Go to
line, `l` for the line number, and for a Markdown file axDown's navigation keys (headings by level, links, lists,
list items, block quotes, tables). Ctrl+E opens the same file in its editor, axDown or axJSON, for the one time in ten
the reader wants to change something. The window is reached from axFile (Shift+Enter on a file, or Item → Preview),
from File Explorer (Open with axKit on a file, and as the file's default program when the user makes it so), from the
Start menu, the Window menu and the command line; a file opened while an axRead window is open goes into that window
rather than a new one (AP-1.2). It works entirely offline (bundle G6).

axRead is the general viewer (the user's direction of 2026-10-24), offered by Windows for every file type: two
panes, the **content** above (the read-only text) and the **details** under it, a list of everything that
can be read about the file (its size, its format, its dates, and whatever Windows' own property system and the
file's renderer know). What the content pane shows is chosen by the file's kind through one table of **renderers**
(AP-7): a text file's text, an archive's listing, a document's text, and for any other file the readable text inside
it, so that every file shows something and the details say what it is.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: itself, axRead, with the text of a file taken out as Markdown, the first work of 7 (section 10).
- **Local or connected** (rule 1): local. A picture's text is read by Windows' own reader, on this computer. Its update
  and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database; its settings alone.
- **Leaves it**: the file, handed to axEdit at Ctrl+E.
- **The hold** (rule 6): it holds nothing. It shows the copy it read and says that copy's time, and other programs may
  change the file meanwhile. The reload by itself on coming back (AP-2.4) goes.

**The window of release 6.** The maintainer's walks through axRead of 2026-12-31 and 2027-01-01, approved and not built;
it is heard once more on the bench before the build. The pieces' own keys are `docs/axKit/pieces.md`'s, "Read-only text". Sections 1
to 9 tell what is built today; where they say otherwise, this list is what is built next.

- **The text is all there is.** A file opens on the first line of its text. The Details list under it goes (AP-6): F8
  shows the same details as information over the text, and Escape goes back to the line.
- **Plain letters jump** (h, 1 to 6, k, l, i, t, q, p, with Shift back). The Ctrl jumps of AP-2.3 go, and `l` for the
  line number. Any other letter plays the bonk.
- **Lines**: Ctrl+G goes to a line (the maintainer, 2027-01-01), and Ctrl+Shift+G says the line number (the
  assistant's).
- **Ctrl+C with nothing selected** copies the whole line the caret is on.
- **F9** says, in this order: the file's name, the time this copy was read, the full path (the maintainer, 2027-01-01);
  then the kind of text, how many words, and whether programs may ask this window (the assistant's). After F5 the time is
  the new copy's (the assistant's). It says no line and no column, since the line number has its own key. When the file
  changed since this copy was read, F9 says so; where in the sentence is not settled.
- **The times have keys of their own** (the maintainer, 2027-01-01): F6 says when the file was last saved, and Shift+F6 when
  this copy was read. F9 keeps its time. With no file open both keys play the edge sound. After F5, Shift+F6 says the
  time of the new copy (the assistant's).
- **The title** ends in the file's full path, as the maintainer asked on 2026-11-26, and says "Permissions: <mode>", as
  every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **When the file changes**, a sound is heard at every change, never over speech. The words are said once, and not again
  until F5 has read the file again. The setting "Tell me when the file changes", on at first, turns off the sound and
  the words; F9 still says it (the maintainer, 2027-01-01).
- **The menus** keep the strict order of the groups, with Exit always last (the maintainer, 2027-01-01). A bar stands
  for a separator.
  - Actions: Open (Ctrl+O), Open recent, Read the clipboard's picture (Ctrl+Shift+V) | Read in full (F7), Read with
    details (F8), Reload (F5) | Clear recent files and folders | Edit in axEdit (Ctrl+E), Open with, Show in.
  - Navigation: Go to what waits | Say the line number | Find, Find next, Find previous, Next, Previous, Start of the
    section, End of the section, Go to a line.
  - Context: Copy | Select all.
  - Options: Tell me when the file changes | Text | Permissions for axRead | Developer | All of axKit.
  - Session: Say the status | End every session permission | Programs may ask this window, Permissions for this session |
    Exit.
- **Built-in workflows**, all six (the maintainer, 2027-01-01):
  1. Read a long document by its headings.
  2. Read words that are only in a picture.
  3. Find out what an unknown file is.
  4. Practise jumping and finding in the user guide.
  5. Keep something you read on the screen as a task. It comes once axList stands.
  6. Your first ten minutes with axKit. It is for every app, and written here first.
- **F11** plays the edge sound; Word wrap is a menu command with no key (bundle AX-8.18 rule 5).
- **Ctrl+E** opens the file in axEdit, and Ctrl+F finds.
- **What goes**: New window (Ctrl+F1, then R, opens another one), the Markdown resources of the Help menu, which are
  axEdit's, and Keyboard shortcuts, which goes from every app (bundle AX-9.1).
- **Pictures** open here when no app is named (bundle AX-1.2).

## 2. Goals and non-goals

- **G1 One text, native.** A read-only EDIT control NVDA reads line by line, a status bar, the bundle's notices
  (AX-7.1); nothing is edited here, so nothing can be lost here.
- **G2 Reading first.** Every key is a reading key; the editors' Ctrl letters work the same, so that a file read in
  axRead and edited in axDown is the same text under the same keys. In release 6 the plain letters are the jumps here
  and the Ctrl letters are the editor's alone ("In 7"; decided 2026-12-31, not built).
- **G3 One viewer.** axFile hands files to the axRead window that is open; a second window is a deliberate act (the
  axKit menu's Apps).
- **G4 Every file, as text.** Every kind, each through its renderer into the same read-only text (AP-D6), with the details pane beside it in the reading order (AP-6).
- **G5 Nothing spoken unprompted** (AX-7.3).
- **Non-goals.** Editing of any kind (Ctrl+E is the way out); pictures, sound or video shown or played (the details
  say what they are; axMedia plays; a picture's text is read by Windows' own reader, AP-7.2 item 4, AP-D11); a
  rendering of Markdown (the text is the text; the navigation keys are the structure); syntax colouring; tabs or a list
  of open files.

## 3. Scenarios

1. In axFile on a project, Shift+Enter on `README.md`: axRead opens on it, the window in front: NVDA reads
   "README.md, axRead, <full path> (axKit Tools: none) window", then "README.md, read only edit, multi line" and the first line. Ctrl+H: "Install,
   heading level 2"; Ctrl+K: the next link; `l`: "Line 12 of 40"; Ctrl+F `update`, Enter: the match selected and its
   line read. Escape does nothing here; Alt+Tab or the Window menu goes back to axFile. Ctrl+E: axDown on the same
   file, the caret on the same line.
2. Shift+Enter on `notes.txt` in axFile while axRead is open on `README.md`: the same window shows `notes.txt`;
   "Open recent" lists both.
3. Shift+Enter on `report.log` in axFile, a file no editor takes: axRead shows it, since its first bytes read as
   text. Shift+Enter on `tool.exe`: axRead shows the readable text inside it, the Details list saying what it is
   (AP-7).
4. In File Explorer, right-click `CHANGELOG.md`, Open with axKit, axRead: the window opens on it. The user makes
   axRead the default program for `.log` files in Windows' settings (the guide says how); from then on Enter on
   a `.log` in axFile, and a double click in File Explorer, open axRead.
5. The file changes on disk while axRead is in the background (Claude edited it); Alt+Tab back: "Reloaded,
   README.md changed on disk", the caret on the same line and column (axDown AD-3.6).

## 4. Functional requirements

### AP-1 Launch and the hand-over

- AP-1.1 `AxKit.exe read [<file>] [--new]`: the file shown; no path opens the window empty, named "Untitled" (Ctrl+O
  then); a path that does not exist is the notice "File not found" naming it, the window empty or keeping what it
  showed, never an empty window under the missing name, from which Edit in axDown would create the file. Start menu entry `axKit axRead`, console command `axRead`, File Explorer's Open with axKit ▸ axRead on
  every file, axRead under Windows' own Open with for every file type (the general viewer, AP-6 and
  AP-7; type name "File (axRead)"), so that the user can make it the default program for a kind in Windows'
  settings (AP-D2), the axKit menu's Apps (AX-9). A file alone on the command line keeps going to its editor
  (AX-1.2); the viewer is chosen by name or by Windows' association.
- AP-1.2 **One viewer.** A start with a file, from axFile, from File Explorer or from the command line, hands the
  file to the axRead window that is open, the most recent by Z order when there are several, brings it to the
  front and ends; it opens a window of its own only when there is none, or with `--new` (the axKit menu's Apps
  passes it). axFile does nothing special: it starts the app on the file.
- AP-1.3 **The hand-over** between the starting process and the open window is the bundle's `WM_COPYDATA` message
  (`AxKit.Forms/AppMessage`, `docs/axMedia/SPEC.md` AM-1.3) with the verb `open` and one path; the window answers
  nothing; the starting process ends once the message is taken. A file handed over by a start for a run through
  axKit Tools (the message's mark, AM-1.3) joins no recent list, and Recently closed does not name it when the window
  leaves it or closes (bundle docs/axKit/mcp.md MC-7.0).
- AP-1.4 Ways out: Session → Edit in axDown / Edit in axJSON (Ctrl+E; the editor by the file's kind, `.json` to axJSON,
  anything else to axDown, a new editor window on the file with the caret put on the viewer's line through the
  editor's own Go to line argument, §9 until the editors take one), Show current file in ▸ File Explorer (no key),
  axFile (the file selected in its folder), axTerminal (its folder); "File
  missing" when the file is gone (bundle AX-9.10); "axDown did not start" (or axJSON's, axMedia's name) when Edit's
  editor or Play's player could not be started, its line in the log naming the app and Windows' error number alone,
  never the file. The axKit
  menu (AX-9).

### AP-2 The text

- AP-2.1 One read-only, multi-line EDIT control named with the file's name (axDown AD-2.1), word wrap on by default
  (Options → Text → Word wrap, F11 until "In 7" is built; the bundle's one setting for the editors, in the theme file,
  `docs/axKit/theme.md` TH-6), the caret on the first line when a file opens; the arrows,
  Home, End, Ctrl+Home, Ctrl+End, Ctrl+Left and Ctrl+Right, Shift with any of them, Ctrl+A and Ctrl+C are the
  control's own; Page Up and Page Down one screen (AX-8.2); Ctrl+Up and Ctrl+Down the previous and next line
  (AX-8.19); as in axDown, in a
  Markdown file (`.md`, `.markdown`) the heading is the parent of the lines (axDown AD-2.3b): Ctrl+Shift+Up and Ctrl+Shift+Down
  the previous and next heading, Ctrl+Page Up and Ctrl+Page Down the heading section's first and last line (by
  paragraph and the paragraph's edges in any other file, a .txt, a log, JSON, code or a document's text); Ctrl+P
  and Ctrl+Shift+P the next and previous paragraph; Alt+Enter
  and Alt+Shift+Enter say "Read only: no new line here". Typing changes nothing and says nothing (the control is read-only).
- AP-2.2 **What opens:** a file whose first bytes read as text (the editors' kinds by extension, an empty file, a
  UTF-16 mark, or no zero byte and few control characters in the first eight kilobytes; `TextSniff`) up to 32 MB
  (axDown AD-3.1's limit), decoded as the editors decode (`TextDocument`: the
  mark, the code page, the line endings). Anything else goes to the next renderer of AP-7; a text file over the limit:
  the notice "Too large", "<name> is 33,554,433 bytes, over the 32 MB a window can open." (the editors' wording, AD-3.7); a reload of a file that cannot be read
  (held by another program): the error notice, the text kept (axDown AD-3.6); a file whose first eight kilobytes pass
  and which the reader refuses (a NUL further in): the error notice, the text kept as well. A reload (AP-2.4) of a file that has
  become one of these shows the same notice and keeps the text it had. A file handed over while a notice shows
  closes the notice first, so that the window read on activation is the file's; the update's progress notice stays,
  the file loading behind it.
- AP-2.3 **Navigation** (as built; the plain letters take the Ctrl letters' place, "In 7"), the window-specific keys of
  `AxReadKeys` (AX-8), axDown's letters (axDown §9): Ctrl+H
  heading, Ctrl+1 to Ctrl+6 a heading of that level, Ctrl+K link, Ctrl+L list, Ctrl+I list item, Ctrl+Q block quote,
  Ctrl+T table, each the next one and with Shift the previous one, through the bundle's `TextJump` over
  `MarkdownOutline`, announcing "Install, heading level 2" or "No next heading"; they work in every file (a plain
  text file has no headings, "No next heading"); Navigate → Next ▸ and Previous ▸ list them (axDown AD-D7). **`l`**
  says the line, "Line 12 of 40", and so does **Shift+F12**, the shell's Say the line number in every editor
  (Navigate, after Go to line; axDown AD-2.9); **F12** Go to line, the field in the question area under the text (axDown
  AD-6.4). Options → Text → Say line numbers, off at first, says "Line 12" after a key of the user's has taken the
  caret to another line, after NVDA's reading of the line, as in axDown (AD-2.9). **Ctrl+F**, **F3**, **Shift+F3** find (axDown AD-6.3). JSON files are text here; JSON's own keys come
  when axJSON's outline is shared (§9).
- AP-2.4 **Reload** (Session → Reload, F5): the file read again, the caret on the same line and column, "Reloaded"; and
  on coming back to the window, when the file's write time moved, the same by itself, "Reloaded, <name> changed on
  disk" (axDown AD-3.6, the branch with nothing unsaved, since nothing is ever unsaved here); the reload by itself goes
  ("In 7"; decided 2026-12-31, not built). Reload is act: for a
  picture it starts Windows PowerShell to read its text (AP-7.2, item 4), a program, so an AI assistant's run of it
  through axKit Tools asks the user first (bundle `docs/axKit/mcp.md` MC-D7, 2026-12-16); the user's own F5 is as it
  was.
- AP-2.5 The caret moves only on the user's command (AX-7.3): a reload, a word wrap change or a font change leaves it
  where it was.

### AP-3 Menus, keys, texts

- AP-3.1 Menus (AX-9.1, the bundle's eight): **Session (S):** New window Ctrl+N | Open… Ctrl+O | Open
  recent ▸ | ─ | Reload F5 | Read the clipboard's picture Ctrl+Shift+V (AP-7.2 item 4) | ─ | Edit in axDown Ctrl+E (or
  Edit in axJSON, by the file) | Show current file in ▸ (File Explorer | axChatCloud | axTerminal | axFile,
  bundle AX-9.10) | ─ | Exit Alt+F4. **Actions (A):** "No actions here yet", the viewer changing nothing. **Context (C)**,
  the selection (AX-9.11; Shift+F10, the Applications key and a right click in the text): Copy | Select all.
  **Navigation (N):** Find… Ctrl+F | Find next F3 | Find previous Shift+F3 | Go to line… F12 | Say the line number Shift+F12 | ─ |
  Next ▸ | Previous ▸ (Heading, Heading level 1 to 6, Link, List, List item, Block quote, Table). **Options (O):**
  Text ▸ (Word wrap F11 | Say line numbers | ─ | Font… | Larger text | Smaller text | Windows text size) | Developer ▸ (Open settings file) | ─ | the settings of all of axKit, Check for updates at
  start ✓ among them (AX-9.1). **Window (W)** (before Options), **axKit (K)** (AX-9.1). **Help (H):**
  Command palette… F1 | Keyboard shortcuts | User guide | ─ | Markdown resources ▸ (axDown's pages). Every item has a mnemonic (AX-7.4).
- AP-3.2 Keys (AX-8). Bundle-wide: F1 and Ctrl+Comma, the command palette with the keys, the control keys (the text, or the Go to line field while it shows), Ctrl+F,
  F3, Shift+F3, Ctrl+S ("Nothing to save here"), Ctrl+Plus, Ctrl+Minus, Page Up, Page Down, Ctrl+Up, Ctrl+Down, with
  Shift too, Alt+F4. Window-specific (`AxReadKeys`): Ctrl+O, Ctrl+N (New window, AX-9), F5, Ctrl+Shift+V, Ctrl+E, F12,
  Shift+F12, F11, `l`, the navigation keys of AP-2.3 with Ctrl+P and Ctrl+Shift+P, and axDown's Ctrl+Shift+Up and Down and
  Ctrl+Page Up and Down by heading and heading section (AP-2.1), in the bundle keys' place in a Markdown file. Ctrl+H, Ctrl+I, Ctrl+J and Ctrl+M never reach the
  control as characters (axDown AD-5.1; a read-only control takes none, the guard stays for the sound of it). The
  collision test covers the table.
- AP-3.3 The F1 text (`HelpText.Shortcuts`) names them all; `docs/axRead/user-guide.md` is embedded (Help → User
  guide); About is the bundle's (AX-9.9).

### AP-4 Announcements

On opening, NVDA speaks the window ("README.md, axRead, <full path> (axKit Tools: none) window") and the text ("README.md read only edit multi
line") and its first line; nothing of axRead's own. Afterwards, one UI Automation notification each on the text,
or on the notice while one shows (AX-7.3): "Line n of m" (`l`, Shift+F12, and after Go to line; "Not a line number"), "Line n" while Say line numbers is
checked, "Say line numbers, checked" / "Say line numbers, not checked", "Install,
heading level 2" and the other elements, "No next <kind>" / "No previous <kind>", "Not found", "Reloaded",
"Reloaded, <name> changed on disk", "Word wrap, checked" / "Word wrap, not checked", "Nothing to save here", "Text read: N lines" /
"No text found in the picture" / "Text not read: <why>" (a picture, when Windows' reader answers, AP-7.2 item 4), "No
picture on the clipboard. Alt+PrintScreen copies the window in front; PrintScreen the whole screen" and "The clipboard
is busy; try again" (Ctrl+Shift+V), "No file yet" (Ctrl+E,
F5 and the ways out on Untitled, File Explorer among them), "axDown did not start" (Ctrl+E when the editor could not be
started, AP-1.4), "Text size n", "Windows text size", "Copied diagnostics"; in the Details
list (AP-6.3) "Copied: " and how the value begins (bundle AX-7.3d), "The clipboard is busy; try again" and "Enter opens the Folder line in axFile". The notices:
"Too large" (AP-7.5), Keyboard shortcuts, User guide, About, the update notice,
and an error naming a file that could not be opened.

### AP-5 Settings, status bar, title, log

- AP-5.1 `%APPDATA%\AxKit\axRead.json` (AX-5.3; the editors' `EditorSettings`, since the viewer is the editor shell,
  AP-D4): `recentFiles` (ten), `sayLineNumbers` (AP-2.3), and the window base's font, update check and window fields; word wrap is the theme
  file's (TH-6), a `wordWrap` key left here ignored.
- AP-5.2 The status bar: the file's name on the left; "Line n, Column m · encoding · line ending" on the right, 300 ms
  after the last key (axDown AD-9). The title: "<name>, axRead, <full path>", "Untitled, axRead" with no file (bundle AX-9.6, the maintainer's word of 2026-11-26).
- AP-5.3 The log is `%LOCALAPPDATA%\AxKit\logs\axRead.log`: the start, the exit, the files that could not be read
  with Windows' message; no file names.

### AP-6 The details pane

- AP-6.1 **Two panes.** The content, the read-only text of AP-2, above; the details under it, the bundle's list
  (`AxKitList`, AX-8.6) named "Details", a third of the window's height, always there ("No file" as its one line in an
  untitled window, "Reading details" while another file's are read; the same file's lines stay until the new ones
  come, so that a reload does not move the user). Tab and Shift+Tab (the read-only text takes no Tab; the Go to line
  field comes between while it shows), and the bundle's Ctrl+Tab, Ctrl+Shift+Tab and F6, move between the two; a file
  opened or handed over puts the focus on the content, as now.
- AP-6.2 **What it lists**, one line each, "Name: value", in three groups with a heading line each, as a navigator's list
  has sections:
  1. **File:** Name, Folder, Size ("12.1 KB, 12,345 bytes"), Type (Windows' name for the kind, "Markdown File", and
     the extension), Modified, Created, Accessed (the dates as the bundle writes them, with the time), Attributes
     (Read-only, Hidden, System, Compressed, Encrypted, Offline, a link; Archive and Normal, set on nearly every file,
  are not said; the line left out when none is set).
  2. **Contents:** what the renderer found (AP-7): for a text, the encoding, the byte order mark, the line ending,
     the lines, the words and the characters; for an archive, the entries, the files and folders, the packed and
     unpacked sizes; for a document, the paragraphs or slides; for any other file, how much readable text was found.
  3. **Windows:** every other property Windows' property system holds for the file, by its own display name and
     formatted as Windows formats it (`SHGetPropertyStoreFromParsingName`, `PSGetPropertyDescription`,
     `PSFormatForDisplayAlloc`): a picture's dimensions and resolution, a sound's length, bit rate, artist and album, a
     video's frame size and rate, a document's author, title, pages and words, a program's version and company,
     whatever the kind's property handler gives. Empty values and the ones already listed above are left out.
- AP-6.3 **Keys in the pane:** the list's own (the arrows, Home, End, type-ahead, the edge earcon); Ctrl+C copies the
  line's value (the value alone, without its name, said as a copy of a text is, "Copied: " and how the value begins,
  bundle AX-7.3d; marked act as every copy of the bundle is, bundle
  `docs/axKit/mcp.md` MC-D7, though a key with no menu item is never offered to axKit Tools); Enter on the Folder line opens the folder in axFile with
  the file selected (AP-1.4's way out). Nothing is spoken on an arrow key beyond NVDA's own reading of the line.
- AP-6.4 **Read off the UI thread** (bundle rule 3): the file group from the file system, the contents from the
  renderer, the Windows group from the property store on a thread of its own (an STA thread, the property handlers
  being COM objects), each filling its group when it is done; a read that comes back after another file was opened is
  dropped. A property store that takes more than five seconds (a file on a slow share) leaves the Windows group with
  the line "Windows' details took too long", the rest shown.
- AP-6.5 Reload (F5) and the reload on coming back read the details again with the text; the line the user is on stays
  by its name.

### AP-7 The renderers

- AP-7.1 **One table** (`Renderers` in `AxRead.Core`): each renderer has a name ("Text", "Zip archive"), the file
  types it takes by extension, an optional test of the first bytes (a zip's "PK"), and a function from the file to
  what the content pane shows, a text and the lines of the Contents group (AP-6.2). The first renderer that takes a file
  shows it; the last takes every file. A new kind is one entry and its tests; nothing in the window changes. A renderer
  may answer in two steps: a first text at once and a function for the finished page (`Rendered.Later`),
  which the shell awaits off its thread and shows in the first page's place while the same file is still open, the
  caret at the first line, the status bar and the Details list read again, and the page's one sentence (`Said`) said.
- AP-7.2 **The renderers**, in the table's order:
  1. **Text:** a file that reads as text by AP-2.2's rule, shown as it is, with every key of AP-2.
  2. **Word document** (`.docx`), **PowerPoint** (`.pptx`), **OpenDocument text** (`.odt`): the document's text, a
     paragraph to a line, read from the XML inside the file (`System.IO.Compression`, no package added): headings
     written as Markdown headings ("# ", "## ") where the document marks them, a slide as "## Slide 3" followed by
     its text, so that Ctrl+H and the level keys move by heading and slide; tables as their cells separated by tabs.
  3. **Zip archive** (`.zip` and any file that starts as one): the listing, one entry to a line, the path, the
     unpacked size and the date ("docs/SPEC.md, 41 KB, 2026-10-24 14:02"), in File Explorer's order of names, a folder
     entry as "docs/, folder". The first 1,000 entries, then one line "and N more", so that an archive of tens of
     thousands does not fill the window; the Contents group says "Shown: the first 1,000 entries"
     then, and its counts are of every entry.
  4. **Picture:** the text Windows' own reader finds in it (`Windows.Media.Ocr`, run through Windows PowerShell,
     AP-D11; `PictureText`), in two steps: at once a line naming the picture and that its text is being read, with where
     its details are and that Ctrl+E opens it in Windows' program; then, when the reader answers (a second or two), the
     text one line per line of the picture under a first line naming the picture, and "Text read: N lines" said once;
     "No text was found in <name>." for a picture without text; a reader that fails says why ("The text of <name> could
     not be read: <why>"), a Windows without a recognition language where to add one. A picture larger than the reader
     takes (2,600 pixels a side) is scaled down for it. The Contents group holds "Text lines: N". Nothing leaves the
     computer. **Session → Read the clipboard's picture (Ctrl+Shift+V)**: the picture on the clipboard, which Windows'
     Alt+PrintScreen puts there from the window in front and PrintScreen from the whole screen, is saved as a PNG
     beside axRead's logs (`%LOCALAPPDATA%\AxKit\axread\clipboard-<date>-<time>.png`; no limit: a picture lives as long as the window that
     read it, which keeps the file open for reading, sharing reading alone, until it closes and then deletes it, a delete
     that fails being skipped with one line in the log naming the kind of failure; a window of the shell that starts
     deletes every file of that name in that folder no living window holds open, on a task, and Windows' own sharing
     rule passes over the held ones, `KeptFiles.HoldPicture`, `ReleasePictures`, `DeleteLeftPictures`; the picture joins
     no recent list and no Recently closed entry; a window showing a picture another window's close removed says it
     cannot be read at F5, as for any file deleted outside) and opened here, so
     that a dialog or a window that reads badly is read as text; "No picture on the clipboard" with those two keys
     named when there is none. The viewer's picture renderer stands in place of an axOCR app (AP-D11).
     **Sound, video:** a short text that names the kind and says that its details are in the pane below and that Ctrl+E
     plays it in axMedia; their content is not text and their readable strings are noise.
  5. **Anything else:** the readable text inside the file, the runs of four or more printable characters (ASCII and
     UTF-16) one to a line, under a first line "No preview for this kind yet; the readable text inside it follows.",
     from the first 32 MB of the file (the editors' limit), then "Shown from the first 32 MB." for a larger one. A
     file with no readable text says so in one line, "No readable text was found in <name>."
- AP-7.3 **The way out follows the renderer** (Ctrl+E, AP-1.4): Edit in axDown or axJSON for a text; Play in axMedia
  for sound and video; Open in Windows' program for everything else (the program Windows has for the kind, axFile's
  Enter, and Windows' Open with dialog when it has none). The Session menu's item is named after it as the file opens.
  A file whose kind runs when opened (a program, a script, a shortcut, an installer: Windows' own list,
  `AssocIsDangerous`, through `AxKit.Core/DangerousFiles`) is never handed to Windows to open, by Ctrl+E or by Open with's
  Windows' program: the notice "Not run from axRead" says so and where to run it if trusted (security rule SR-71); Choose another program stays, the user picking the program.
  **Session → Open with ▸** (the user's choice of 2026-10-24, over a list of defaults of axKit's own): the axKit apps that
  are programs for the file's type (their Open with types of `Dispatch.Apps`) and axDown for any text, numbered
  ("&1. axDown"), then Windows' program for it and Choose another program… (Windows' own dialog,
  `AxKit.Forms/WindowsOpenWith`). A choice opens the file once; a default is set where Windows keeps them, with that
  dialog's Always or in Settings, Default apps (B-9), never in a table of axRead's (AP-D10).
- AP-7.4 The status bar's right part is the renderer's: "Line n, Column m · encoding · line ending" for a text,
  "Line n, Column m · Word document" for the others.
- AP-7.5 The 32 MB file limit (AP-2.2) is the text renderer's; the others read the file as far as they need (an archive
  its directory, a document its text parts) and stop at 32 MB of text. No file is refused as "Not a text file":
  every file opens.

## 5. User interface

The menu bar; the read-only text above, the Details list under it (AP-6); the question area under the text for Go to
line; the status bar. The notices are the bundle's overlay in place of the panes (AX-7.2). The window has the
accessible role Window (AX-7.1).

## 6. Architecture

```
src/AxRead.Core/  class library (net10.0): TextSniff (whether a file's first bytes read as text, and the refusal
                     texts); Renderers and Rendered (AP-7: the table, the text, the
                     archive, the document, the media and the readable-text renderers); PictureText (AP-D11: a picture's
                     text through Windows' reader); FileDetails (AP-6.2: the
                     File group, and the Windows group through the property store by P/Invoke); references AxKit.Core
src/AxRead/       class library (net10.0-windows): AxReadApp (Run, Usage, the hand-over to an open window, the
                     EditorApp record with ReadOnly and Refuse), AxReadKeys (axDown's navigation letters, the
                     viewer's keys from EditorKeys.Viewer), HelpText; references AxRead.Core, AxKit.Core, AxKit.Forms
tests/AxRead.Tests/ TextSniffTests (the rule over bytes and files), RenderersTests, FileDetailsTests,
                     PictureTextTests
docs/axRead/      this spec, user-guide.md (embedded), nvda-test-plan.md
```

The window is `AxKit.Forms/TextEditorForm`, the text editor shell, in its read-only mode (AP-D4):
`EditorApp.ReadOnly` turns the editor control read-only, drops Undo, Redo, Cut, Paste, Save and the history, and adds the
viewer's commands (Reload, Edit in the editor, `l` for the line, the hand-over received through `AppMessage`); the
settings are the editors' `EditorSettings` in `axRead.json`. Nothing of the shell is copied; axDown and axJSON are
unchanged. What the viewer adds to the shell is marked with the flag in the shell's code, the one place a change to
the viewer is made (`src/AxKit.Forms/CLAUDE.md`). The record also carries the viewer's two
functions beside `Refuse`: `Render` (a path to the text and the renderer, AP-7) and `Details` (a path to the
details' lines, AP-6), and the shell's read-only mode adds the Details list under the text when `Details` is set
(AP-D8).

## 7. Design decisions

- **AP-D1 A viewer app, not a pane.** A preview pane in axFile would read a file in place, under the
  list. The user's direction of 2026-10-22: axFile is file operations and management; viewing is handled elsewhere;
  the apps stay simple and well scoped. A viewer of its own has the whole window, the editors' keys unchanged, Go to
  line and the status bar, and is reachable from File Explorer and the command line.
- **AP-D2 Enter is Windows', Shift+Enter is the viewer.** The user's decision of 2026-10-22: Enter on a file in axFile
  opens it in the program the user has made its default in Windows, so that axFile mirrors File Explorer, and the
  axKit apps register themselves as programs for their kinds so that the user can choose them there (the installer
  cannot set a default itself: Windows lets only the user do that, in Settings → Apps → Default apps or through
  Open with → Always; the guide says so). axRead is then one Open with axKit choice among others, with Shift+Enter
  in axFile as its own key (Shift+Enter has no other meaning on a file in a list; on a folder axFile gives it File
  Explorer's: the folder in a new window). The started viewer takes the focus, since the user asked to read.
- **AP-D3 Text first, whole.** The viewer takes what the editors take, 32 MB, and the EDIT control copes as axDown's
  does. Other kinds come through the renderers (AP-7) when there is a way to read them that NVDA reads well (§9).
- **AP-D4 Shared with the editors, not copied.** The viewer is the editor shell without editing:
  `TextEditorForm` has a read-only mode, two fields on `EditorApp` (`ReadOnly`, `Refuse`), rather than a second
  window on the shared pieces: the smaller change (B-10), and the editors' reload on activation, Go to line, status
  bar, word wrap, recent files, find and jumps come for nothing. Nothing is copied; axDown and axJSON are unchanged.
- **AP-D5 The hand-over is a window message** (axMedia's AM-D4), the same shared piece.
- **AP-D6 Every kind becomes text.** The content pane stays the one read-only EDIT control for every
  file, and a renderer turns a kind into text: NVDA reads one control the same way whatever the file, every reading
  key works on every kind, and no web view, picture control or third-party library enters the bundle (B-10).
- **AP-D7 The details come from Windows and the renderer.** Windows' property system already knows a picture's
  dimensions, a song's length and a document's author for every kind it has a handler for, through one API; the
  pane lists all of it, the Details tab of File Explorer's Properties as one list, with what the renderer counted.
- **AP-D8 Two panes in the shell's read-only mode**, not a window of axRead's own: the details list is one more
  control of the read-only mode, set by a function on the record, so AP-D4 holds and axDown and axJSON are unchanged.
- **AP-D9 The routing is one table, first match** (the user's ask, "a way to route the correct file type to the
  right renderer"): the renderers in order, each by its extensions and its first bytes, the last taking every file,
  so that what opens a kind is one place to read and change.
- **AP-D10 Defaults stay Windows'** (the user's decision of 2026-10-24, at the level that avoids feature creep):
  Ctrl+E's one way out and an Open with submenu, with Windows' dialog for any other program and for setting a
  default; no Edit with of axRead's own and no list of default programs for the axKit apps. A list of axKit's own would copy what Windows does
  accessibly already, and would disagree with it whenever the user changed one and not the other.
- **AP-D11 Windows PowerShell hosts Windows' reader** (in place of an axOCR app). The text of a
  picture comes from `Windows.Media.Ocr`, the engine every Windows 10 and 11 has, offline. Reaching it from .NET needs
  the Windows SDK's projection assemblies in the program (a targeting pack, against B-10's rule), while Windows
  PowerShell 5.1, which every Windows ships, loads WinRT types itself; so axRead writes its one small script beside
  its logs and runs it per picture through Windows PowerShell by its full path, as axPass runs KeePassXC's tool: no
  dependency, the engine Microsoft's, nothing on the network, a process per picture that takes about a second. An
  axOCR app with a hotkey for the window in front would be a second place for the same text: Windows'
  own Alt+PrintScreen and the clipboard command give it in this window. The renderer answers in two steps (AP-7.1) so
  that the window never waits on the process (AX-7.5).

## 8. Testing

- `tests/AxRead.Tests`: the text rule over bytes and over files in a temporary folder (`TextSniffTests`); the
  settings are the editors' (`EditorSettingsTests` in `tests/AxKit.Tests`); `RenderersTests` (the
  table's choice for each kind, and each renderer over files made in a temporary folder: a .docx, a .pptx and an .odt
  written as their XML in a zip, a zip, a binary with strings in it, an empty file) and `FileDetailsTests` (the File
  group of a temporary file, and that the list has its groups in order and the Windows group repeats nothing of the
  File group: no line there is named Name, Size, Type, Modified, Created, Accessed or Folder).
- `docs/axRead/nvda-test-plan.md`: opening from axFile (Shift+Enter and Item → Preview, with and without a window
  open), from File Explorer (Open with axKit, and as the default for a kind) and the Start menu; the reading keys and the jumps on the tutorial file; `l`, Go to line, find; a
  binary file; a changed-on-disk reload; Ctrl+E into the editor; two viewer windows.

## 9. Open questions

- The caret handed to the editor on Ctrl+E (a line argument for axDown and axJSON on the command line).
- JSON's navigation keys in the viewer, once axJSON's outline is shared on this second use.
- Other kinds: a PDF's text (Windows has no text API for PDF; a reader of its own is a larger piece; by the
  maintainer's decision of 2026-12-25 it is part of axRead's extraction, section 10), an Excel
  workbook's sheets, an e-book's chapters (an EPUB is a zip of XHTML).
- Rendering on a task of its own: a renderer runs on the UI thread, as the text read always has; a large binary's
  readable text (up to 32 MB scanned) holds the window for a moment.
- Markdown links followed (Enter on a link opening the browser or the linked file in this window).

## 10. Status

- Built: AP-1 to AP-7, the editor shell's read-only mode (AP-D4) with the two panes and the renderers, a picture's
  text through Windows' reader and Read the clipboard's picture among them (AP-7.2 item 4, AP-D11); tested in
  `TextSniffTests`, `RenderersTests`, `FileDetailsTests` and `PictureTextTests`, and by the scripts
  in `tests/scripts/axRead`.
- Heard under NVDA by `docs/axRead/nvda-test-plan.md` and `nvda-pass.ps1 axRead`; the record by step is
  `docs/axKit/nvda-test-record.md`, and what is owed a hearing is what `tools\owed.ps1` prints.
- Decided and not built (the maintainer, 2026-12-25; `docs/axKit/plan.md`, "The decisions of 2026-12-25"):
  axRead becomes a tool that extracts a file's text into structured Markdown, a PDF's text included (the plan's
  "Not planned: a PDF reader" changed with it): the first work of 7 and no part of 6, built on layer e's
  Markdown view, its specification written during 6 (his later answer of the same day). The app took its name
  axRead with the other names of 7 (`docs/axKit/apps-of-7.md`), the rename alone, changing no behaviour. That it
  holds nothing and says its copy's time, of 2026-12-31, is "In 7" above.
