# axFile — Specification

axFile is an app of the axKit bundle (`docs/axKit/SPEC.md`): a file manager for one folder, for a blind developer who
uses the NVDA screen reader. axFile is file operations and management only: playing is axMedia's and reading is
axRead's (AF-D2). The document is kept in step with the code (a behaviour change updates it in
the same commit). Requirements are numbered `AF-n.m` and decisions `AF-Dn`; the bundle's rules, AX-7
(accessibility), AX-8 (keys) and AX-9 (the Window, axKit and Help menus), are cited by number and not repeated. In axFile's code and
documents, "SPEC.md" means this file.

## 1. Summary

One folder in one window: a list of its entries, folders first, named with its count (the folder is the title). Enter
does what File Explorer does: a folder opens in the list, a file opens in the program the user has made its default in
Windows (axDown, axJSON, axMedia, axRead or any other, once chosen there); Shift+Enter reads a file in axRead;
Backspace goes up. The operations, each one notice or one announcement: new folder, new text file, rename in place,
delete to the Recycle Bin, cut, copy and paste as files, move to a new folder, compress to zip and extract, copy the
path; marks with Space for several at once; sort, filter, bookmarks, This PC and the drives. Two stops for Tab, always:
the **address field** above, holding the folder's full path, where a path is typed and Enter goes there, and the folder
list. The **bookmarks**, the folders and files pinned with Ctrl+Space on the entry in focus or the marked entries, open
on demand with Ctrl+B: a list by name that typing filters, where Enter shows one. Every operation is
kept in the window's history: the status bar shows the newest, Ctrl+Z takes them back newest first, and Actions →
**Recent operations** reads them again and goes to where one left things. Sound and video go to axMedia (Play folder, Add to queue), reading to axRead, everything else in Windows
is one item away (Open with, Properties, the Windows menu). The window is reached from the other windows on the
folder of the file or project in hand, and sends back. It works entirely offline (bundle G6).

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: itself, axFile, with axMedia's player at layer e of phase 3, in release 6. The folder list itself plays: a
  play key on the file in focus, the folder plays on as its playlist, play keys only where none of axFile's are, and a
  short status of what plays. In 7, zip and unzip (AF-4.12) move to axZip.
- **What opens here**: a folder opened with axKit and no app named, and a sound or video file (the maintainer's answer of
  2026-12-31; bundle AX-1.2).
- **Its window**: the address field above and the folder list, both always there, as AF-2.1 says (the maintainer,
  2027-01-01: "i want to keep the address bar always visible"; 2026-12-20 the same, AF-D1). Ctrl+Tab goes between them.
  Alt+D and Ctrl+O go to the field. Enter on a folder's full path does as Enter on that folder in the list: it goes in,
  on the first item (the maintainer, 2027-01-01). What else AF-3.3 says of the field stays (the assistant's). Start in
  (AF-2.1a) stays (the maintainer, 2027-01-01). Ctrl+Space stays the bookmark.
- **A new file** (the maintainer, 2027-01-01): Ctrl+T makes a new Markdown file. There is no command for a new text file.
  New JSON file stands in the menu with no key. A text file that exists is shown and opened as before (the assistant's).
  Ctrl+Shift+N makes a folder and says what it is making (the maintainer, 2027-01-01).
- **The list follows its folder** by itself (the maintainer, 2026-12-18 and again 2027-01-01): what another program adds or
  removes appears without F5, the row the user is on is kept, and one short line says it, such as "Folder changed, 2 new",
  as the watch of AF-3.4 does today.
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **Context** keeps its two axKit submenus, Open with axKit apps and Open with axKit access layers (the maintainer,
  2026-11-23 and 2026-12-24), and has Send to (the maintainer, 2026-12-24).
- **Ctrl+M** moves the entry, or the selected ones, to a folder chosen in a folder picker: the key means Move in every list
  whose rows can be moved (the maintainer, 2027-01-01). Ctrl+X and Ctrl+V stay.
- **The playing keys** (the maintainer's walk, 2027-01-01): Enter plays the file and then the rest of the folder, Ctrl+P
  pauses and goes on, Ctrl+Right and Ctrl+Left skip 15 seconds, Ctrl+Shift+Right and Ctrl+Shift+Left go to the next and
  the previous file, Ctrl+U is faster and Ctrl+Shift+U slower. In the address field the arrows with Ctrl stay the
  field's own.
- **What a row says** is one setting for all of axFile (the maintainer, 2027-01-01): names with commas, from name, state,
  kind, size and date, at first "name, state, kind". The name always comes first.
- **Built-in workflows**, all ten (the maintainer, 2027-01-01):
  1. Find your way through your folders.
  2. Go straight to a folder and keep it as a bookmark.
  3. Find one file among many.
  4. Put files into a new folder.
  5. Delete and bring back.
  6. Pack into a zip and unpack it.
  7. Listen to a folder.
  8. Open files in a program of your own.
  9. Copy files to a stick and take it out.
  10. Read a file, then change it.
- **Deleting** (bundle AX-8.20): Delete no longer asks where the Recycle Bin takes the entry; Ctrl+Z brings it back. It
  asks, starting on No, where the entry would be deleted for good or may be (AF-4.3's other three answers), and so does
  an undo that would delete for good (AF-4.14). A bookmark removed comes back with Ctrl+Z
  too (the assistant's reading of the rule). Ctrl+Delete deletes as Delete does, by the same rules, and Clear filter is a
  menu command beside Filter, with no key (the maintainer, 2027-01-01).
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database; its bookmarks and its Open with programs are in its settings.
- **Leaves it**: a file the user opens, handed to Windows or to another app; a page of the Help menu, to the browser. A
  script of the user's own among the Open with programs (AF-4.11) becomes a workflow that takes the file, since axWorkflow
  alone runs scripts.
- **The hold** (rule 6): it opens no file to edit and holds none. A file that another window holds is that window's.

## 2. Goals and non-goals

- **G1 One list, native.** A list box NVDA reads item by item, a status bar, the bundle's notices; no tree, no grid,
  no icons that carry meaning (AX-7.1).
- **G2 Enter is the verb.** A folder opens here; a file opens as it would in File Explorer, in the user's own default
  program; the user learns one key, and the same key in both places.
- **G3 One job.** Files and folders: listing, choosing, moving, naming, deleting, and undoing. Playing is axMedia's,
  reading is axRead's, editing is the editors'; axFile hands over and says nothing more than it has to (AF-D2).
  Superseded for playing, 2026-12-31, not built: axFile plays the folder in its own list ("In 7").
- **G4 Streamlined.** The plan's worry on record: a file tree's behaviour is endless. The operations are the ones
  named here and no more (AF-D5).
- **G5 Nothing spoken unprompted** (AX-7.3), and nothing answered with silence: a command's result is one short
  announcement, a change of folder names the folder, a key that moves nothing says so (AF-3.1, AF-3.6); Recent
  operations is where the operations can be read again when wanted (AF-9.3).
- **Non-goals.** A tree or a second pane of any kind (the address field and the folder list are the window, AF-2.1; the bookmarks are a notice on demand, AF-9.1); drag and drop; a properties dialog of our own; search across folders;
  file type associations of our own (Windows' own, AF-D2); a player (until "In 7" is built), a viewer or an editor inside the
  window (the other apps'); a permanent delete (§7).

## 3. Scenarios

1. Start menu, "axKit axFile": the last folder opens, the list focused; NVDA reads "24 items, list, 01 Chapter
   1.mp3, 1 of 24". Up: one short low note, nothing moves. Down twice, Enter: the file opens in the program Windows has
   for `.mp3`, axMedia when the user has made it so, with the folder's other chapters after it. Backspace: "Music, 8
   items, Dune, folder".
2. In axChatCloud on a project, Alt+S, I, F: axFile opens on the project folder. Down to `docs`, Enter: "docs, 5 items,
   plan.md"; Shift+Enter on `plan.md`: axRead shows it to read. Backspace:
   "myproject, 12 items, docs, folder".
3. Ctrl+Shift+N, type `notes`, Enter: "Created notes", the folder selected. F2 on it, type `Notes`, Enter: "Renamed to
   Notes". Delete: "Delete Notes? It goes to the Recycle Bin with everything in it.", Enter: "Deleted Notes".
   Ctrl+Z: "Undone: Notes restored", the folder list on Notes; Actions → Recent operations: the first line reads
   "Deleted Notes, undone, 21:04".
4. Ctrl+Shift+C on `report.pdf`: "Copied path"; Enter on it: the PDF opens in the program Windows has for it.
5. Ctrl+F, type `chap`, Enter: the first entry whose name holds it is selected; F3 the next.
6. Alt+D (or F12, or Tab): the address field, "Address: type a folder and press Enter, C:\work\music", the path
   selected; type `%USERPROFILE%\Downloads`, Enter: the list is the Downloads folder, the focus in it, and the field
   holds the new path.
7. Space on `a.txt`: two clicks rising, "Selected"; Down, Space: "Selected, 2 selected"; Up: one click, "a.txt, selected"; Ctrl+X: "Cut 2 items";
   Enter on `docs`, Ctrl+V: "Pasted 2 items". Later, in another folder, Actions → Recent operations, Down to "Moved
   2 items, 21:05", Enter: the list is `docs` with `a.txt` selected.
8. Space on two folders of chapters, Ctrl+Q: "Added 24 to axMedia's queue"; the focus stays here and the sound
   goes on in axMedia.
9. In `D:\`, on `Downloads, folder`, Ctrl+Space: "Added to Bookmarks", and the entry reads "Downloads, folder,
   bookmark". Later, in another folder, Ctrl+B: "Bookmarks, Type to filter the bookmarks"; type `down`, and after a
   pause "Downloads"; Enter: "Downloads, 12 items, setup.exe", the focus in the folder list.

## 4. Functional requirements

### AF-1 Launch

- AF-1.1 `AxKit.exe file [<folder or file>]` (a file opens its folder with the file selected); the console command
  `axFile`; the Start menu entry "axKit axFile"; axFile under "Open with axKit" on folders and on files in File
  Explorer (AX-2.3). A folder or file given alone to `AxKit.exe` still means axChatCloud or an editor (AX-1.2; a folder is
  to be axFile's, "In 7"); axFile is always named by its verb. Without a path: the last folder opened, or the user's profile folder. A last folder that
  is not on a drive of this computer is not looked at during the start (bundle AX-9.5a): the profile folder opens
  and the window says "<path> is on the network and was not opened at start; Open recent opens it." A path given is
  looked at off the window's thread.
- AF-1.2 `AxFileApp.Run(args)` is the entry point (AX-1.7), one call into `AppHost.Run` with the log name `axFile`,
  the usage text, the settings (`axFile.json`) and the window. The process moves its working directory to the
  program's own folder first (the path of the command line already being full): a folder that is some process's
  current directory cannot be renamed or moved while that process runs (Windows' "being used by another process"),
  so a file manager holds none, and the apps it starts inherit none (AF-4.5).
- AF-1.3 **To and from the other windows.** axChatCloud's Session → Show current folder in ▸ **axFile**, the editors'
  Session → Show current file in ▸ **axFile** (the file's folder, the file selected), axTerminal's Session → Show current folder in ▸ **axFile** and axMedia's Session → Show
  current file in ▸ **axFile** each start a new axFile window (`WindowMenu.Start`, found again in the axKit menu, AX-9.3).
  From axFile, Session → Show current folder in ▸ **File Explorer** (no key), **axChatCloud**, **axTerminal** (bundle AX-9.10;
  "Folder missing" when the folder shown is gone);
  Context → **Show in File Explorer** (no key) opens File Explorer with the selected entry selected ("Folder
  missing" or "File missing" when the entry is gone); Context → **Preview** (Shift+Enter) and the axMedia items
  are AF-5.

### AF-2 The window

- AF-2.1 From the top: the menu bar; the **address field**, "Address: type a folder and press Enter" (its name is its
  instruction), holding the full path of the folder shown ("This PC" at This PC, empty before the first folder), which
  follows every move of the list (AF-3.3); the folder list, named with its count alone, "N items" ("24 items"; "1
  item"; "Empty" for none; "24 items, filter chap, 3 shown" under a filter, AF-3.8), where the window opens, at every
  start and whatever it was started with: the folder list is the window's active control from the moment it is made,
  so that Windows' activation as the window shows gives the focus to the list and never to the address field, the
  first in the order of Tab (the maintainer's round of 2026-12-21: it started in the address field; the item window's
  `PlaceWith`), unless Start in says the address field (AF-2.1a); the status bar. These two are the window's stops, always, and no pane comes or goes (the maintainer's word of
  2026-12-20, AF-D1): Tab, Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab and F6 go between them (AX-8.2), the field taking the
  focus with its whole path selected. A notice takes the place of both while it shows (AX-6.4). The window is the
  bundle's navigator (AF-D14): a folder is a level, its entries the rows; the address field is the navigator's field
  above its list (framework FW-4.7), and there is no second pane.
- AF-2.1a **Start in** (Options → Start in ▸ **The list** | **The address field**, one checked, as Sort by is; on
  Options itself, since under General it would be a menu deeper than the bundle's three levels; the maintainer's ask
  of 2026-12-22, "whether the window opens with focus on the items or the address bar would be a nice setting"): the
  list is the default, and a settings file without the setting, or with a value not understood, is the list
  (`startIn`, AF-8.1). With the address field chosen, every start, whatever it was started with (no path, a folder, a
  file to select, a second window by New window, another app's Show current folder in), has the field as the window's
  active control from the moment it is made, as the list is otherwise (the item window's `StartsInAddress`), and, as
  the start's folder is shown, the field holds its full path, the whole of it selected, as Go to folder (Alt+D) leaves
  it: NVDA reads the window and then the field, its name and the path, as at Alt+D, and the window says nothing of its
  own; the list behind it is on the entry AF-3.1 names (a file given is selected there), and no bookmark's bell plays
  for it, as at no start of the window (AF-3.9). A text typed into the field before the folder came in stays. The
  setting is read as the window is made and never after: a choice says "From the next start, axFile starts in the
  address field" or "From the next start, axFile starts in the list", is written through the settings' one way
  (`SettingsFile.Change`), and leaves the window it is made in where it is; New window and every later start follow
  it. Like the switches of Options → General, it is never run for axKit Tools (a setting).
- AF-2.2 Items: a file by its name as it is; a folder as "<name>, folder"; a drive of This PC as "<label> (C:), drive"
  (AF-3.10); a bookmark (AF-3.9) with "bookmark" after its type, "Music, folder, bookmark", "notes.txt,
  bookmark", "Local Disk (C:), drive, bookmark" (`Entry.RowLabel`, tested). Folders first, then files, each group in
  Windows' natural order (`StrCmpLogicalW`, so that `2` comes before `10`). Hidden and system entries are left out,
  and so are entries whose name starts with a period (`.git`, `.env`), each behind a switch in Options → General,
  **Show hidden files and folders** (`showHidden`) and **Show files and folders starting with a period**
  (`showDotFiles`), both off; a flip reads the folder again. What was left out is counted, and the list ends with one
  line that says so, "Not shown: 3 hidden, 2 starting with a period" (one part when one kind; no line when nothing was
  left out; `FolderListing.NotShownText`, tested), so that the count is there when wanted and never spoken
  otherwise. The list is read on a background task (AX-7.5); a folder of ten thousand entries fills in one
  update. An empty folder shows one item, "No items in this folder", selected, so that the list is never empty and the
  reason is read (the bundle's rule for empty lists, AX-9.5). Neither that item nor the not-shown line is an entry: a
  command on either says the line itself (AF-7).
- AF-2.3 The title is `<folder name>, axFile, <the folder's full path>` (`music, axFile, C:\work\music`; the maintainer's word of 2026-11-26, bundle AX-9.6); `This PC, axFile` on This PC, a drive's root once (`C:\, axFile`), and `axFile` before the first folder is in. The status bar's left label: the newest file operation's line (AF-9.2)
  ("Copied 3 items", "Compressing, 40 of 120 files"), empty before the first operation; while a folder is being read,
  "Reading…" in its place (the navigator's state for work off the UI thread, framework FW-4.7 point 1),
  and after it, while entries are selected, how many, as in every navigator ("Copied 3 items, 2 selected"; "2 selected"
  alone before the first operation; AX-8.16); the right label: the folder's
  full path. No AccessibleName, no Spring (axChatCloud §6.2).
- AF-2.4 **Information** (F8, the bundle's read with details; Context → Information): the selected entry on demand, "report.pdf, 1.2 MB, modified
  2026-10-18 14:02" or "docs, folder, modified 2026-10-18 14:02"; the items themselves stay names (AF-D7).

### AF-3 Browsing

- AF-3.1 **Enter** on a folder opens it in the list with its first entry selected. **Backspace** goes to the
  parent with the folder just left selected; at a drive's root, to This PC with that drive selected (AF-3.10), and at
  This PC, "Top". **Right Arrow** on a folder or a drive opens it, as Enter; **Left Arrow** goes up, as Backspace
  (the keys of a tree on the flat list, AF-D12). Right never opens a file: on a file, or on a line
  that is not an entry, it sounds the edge earcon (AF-3.6), as Left does at This PC. Every change of folder (Enter, Backspace, Enter in the address field, Open folder, a recent folder or a bookmark,
  a drive, This PC, an operation chosen in Recent operations) is announced as the folder's name, the list's count and the
  entry landed on, "docs, 5 items, plan.md" ("This PC, 3 items, Local Disk (C:), drive"; "temp, No items in this
  folder"), through one notification that cuts short NVDA's own reading of the new entry (the entry alone would not
  tell the folder landed in from the folder under the focus). The
  start is NVDA's own reading of the window, the list and its entry, and an undo says what it undid instead (AF-4.14).
- AF-3.2 **Enter** on a file opens it with the program the user has made its default in Windows (`ShellExecute`, as
  Enter in File Explorer; AF-D2); when Windows has none, the Windows dialog that picks a program, as File Explorer
  shows it (AF-4.7). The axKit apps register as programs for their kinds when axKit is installed (AX-2.3), so that
  axDown, axJSON, axMedia or axRead can be chosen there (the guide says how; an installer cannot set a default).
  For a program that comes through axKit Tools, after the user's yes as without it, a file of a type a sensitive app
  opens (a `.kdbx`, axPass's) is not opened this way nor with Open with Windows default: "Not done: a file of axPass
  is opened by the user, never through axKit Tools." (`docs/axKit/mcp.md` MC-4.6); the user's own Enter is as it was.
  **Shift+Enter** on a file opens it in axRead to read (Context → Preview; AF-5.3); on a folder it is File
  Explorer's Shift+Enter, the folder in a new axFile window. There is no Editor item (the maintainer's word of 2026-11-23): Open with axKit apps, axDown or axJSON, opens a file in an editor.
- AF-3.3 **Open folder…** (Ctrl+O): the Windows folder picker. **Open recent folder ▸**: the last ten folders opened
  by command, "1. name (path)" (AX-9.5): the start, Open folder, Enter in the address field, a bookmark, a recent
  item, and the folder the window closed on; Enter and Backspace in the list browse without joining it, so that a walk
  through a tree does not fill it. The start's folder of a window a run through axKit Tools started (`axkit_open`)
  joins neither the recent list nor the last folder, since the user's own hands did not name it, and Recently closed
  does not name it when the window closes on it; a folder he goes to there afterwards does (bundle docs/axKit/mcp.md
  MC-7.0, `KeepRecent`, `KeepClosed`). **The address field** (AF-2.1; the maintainer's word of 2026-12-20: "keep the
  address bar as a permanent fixture in axfile", AF-D1) holds the full path of the folder shown and follows every
  move while the focus is not in it; what is typed there and not gone to is put back to the folder's path as the focus
  leaves it for the list, and kept while a notice (the command palette, F1) stands over it. **Go to folder…** (F12,
  and Alt+D, File Explorer's and the browsers' key for the address, a second key of the same command since
  2026-12-19, bundle AX-8.18, AF-D17; Navigation → Go to folder) puts the focus in it from anywhere, the whole path
  selected so that typing replaces it; pressed in the field, it selects the path again and says it. It opened a
  notice "Go to folder" with a field "Path" until 2026-12-20. **Enter** in the field takes a path with environment
  variables (`%USERPROFILE%\Downloads`) and a file's path (its folder, the file selected), a name or a relative path
  (`notes.md`, `..\Music`) in the folder shown, never in the process's current folder, axKit's own (the text is
  resolved as axKit Tools judge it, `ToolPaths.Resolve`), and "This PC" for the drives: the folder is shown in the
  list, said as every change of folder is (AF-3.1), and the focus goes to the list; "Not found: <path>" when there is
  no such place, the focus staying in the field with the text. **Escape** in the field puts the folder's path back,
  drops the completion in hand, selects the whole path and says it, as Go to folder pressed in the field does, and the
  focus stays in the field (the maintainer's decision of 2026-12-20, after his first hearing: Escape "stays in the
  field"); it does the same every time, also when nothing was typed. **Tab, Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab and
  F6** go to the list, and the field shows the folder shown again as the focus leaves it. **The keys over the list**
  (the maintainer's ask of 2026-12-21, his decision of the same day: "Yes, today's keys in those lines"): while the
  field has the focus and its text differs from the folder shown (in any case: a path typed, a completion taken), three
  short lines stand over the folder list's top right corner, "Enter, go to this folder.", "Escape, put the path
  back.", "Tab, back to the list."; they go as the text is the folder's path again (Escape), as the focus leaves the
  field and while a notice stands over the window, and come back with the focus. They tell the keys as they are and
  change none. They are for the eye: nothing is said as they come or go (announce on demand only), and their words are
  their accessible name. They are the navigator's key lines (`AxKit.Forms/KeyHint`, the item window's
  `AddressKeyLines`, framework FW-4.7): a child of the window over the list, no window of its own (AX-7.2), never the
  focus, no stop for Tab, every click going through to the list under them; their font is the list's (the text size)
  and their colours the list's, the background the list's own moved a seventh of the way to its text colour, which
  reads as a veil over the list on a light theme and a dark one alike (a layered window that lets the rows show
  through was not taken: a child window can be layered only under a manifest that names Windows 8 or later, and one
  that is refused is not drawn at all; the rows under them are hidden while they show). While the field has the focus the list's keys do not act there
  (AF-6.2): Ctrl+Z, Ctrl+A, Delete, Home and End are the field's own. In a run through axKit Tools, a place no tool
  reaches (docs/axKit/mcp.md MC-7.0: a `.git` or `.claude` folder, axKit's own folders, a stream, a network path) is
  refused where it opens, with its words, whatever the text looked like; Go to folder and Move to folder are the
  commands that take a path (`Command.TakesPath`), whose text a tool's question names as the full path it opens; Go
  to folder's is typed into the address field and gone to as Enter goes (`FillOwnFieldForRun`, docs/axKit/mcp.md
  MC-7.9). So is every other open of a run through the tools: Enter, Right, Open recent folder and the bookmarks (the
  folder shown), Enter on a file, Open with, Properties, the Windows menu, Drive properties, Preview, Open with axKit
  apps and Play folder. In the field the moves by level are on Alt with the four arrows (AF-D12; AX-8.18 rule 4, the
  maintainer's decision of 2026-12-18), so that plain Left and Right only read the text letter by letter.
  **Alt+Down** and **Alt+Up** complete the
  path: the text up to its last backslash is a folder (with environment variables; a
  name without one is in the folder shown; an empty field is the drives), the rest the start of a name; the folders of
  that folder whose names start with it (files are never offered, the maintainer's word of 2026-12-20: "does this
  also mean the alt up and down in the address bar will not list files... i guess this would make sense to me", told
  back to him as what is built), in natural order and hidden or period-named ones as the
  list shows them, replace the text one per press, with a backslash at its end, each said as "Documents, folder, 2 of 5"; past either end the edge earcon and then the
  completion again, as the command palette and axOpen do at an end (AX-10.4); when no name starts with
  the text, the edge earcon alone. **Down Arrow** and **Up Arrow** alone are the field's own (one line: they move
  the caret to its end and its start, as in every other field of one line of the bundle, and complete nothing). They
  completed in the address field and in Move to folder's from 2026-12-18 as a week's trial, "to be asked again after a
  week"; it ended on 2026-12-20 with his words "remove plain up and down in that field, but keep alt+up and down"
  (one meaning for a key: both path fields alike). **Alt+Right** goes into a completed folder: while the field holds the completion's
  own text ending in a backslash, wherever the caret is, the folder's own entries are listed and the first one taken,
  as Right in the list goes into a folder, said by its name and kind alone, "level-2, folder", never a path and without
  its place among the matches (the maintainer's word of 2026-12-19; a kind of event for a jump of a level is his ear's to
  choose, none is built); in a folder with no folder inside the edge earcon and nothing changes (the field offers
  folders alone, so a completed entry is always a folder); with nothing
  completed yet (the text was typed) the first completion is taken as Alt+Down takes it, and a folder taken so is not
  gone into by the same press. **Alt+Left** goes back a level in the text alone, no folder read: the text is cut back
  to just after its last backslash before the end's name (`C:\Work\sam\Doc` becomes `C:\Work\sam\`); a text ending
  in a backslash loses that folder too (`C:\Work\sam\` becomes `C:\Work\`); a drive's root (`C:\`) and a text
  without a backslash become the empty field, the drives; an environment variable is one part
  (`%USERPROFILE%\Downloads\` becomes `%USERPROFILE%\`, then empty); a network path keeps its server and share
  together (`\\server\share\folder\` becomes `\\server\share\`, then empty, never `\\server\`); in an empty field the
  edge earcon and nothing changes. It says the folder the text now ends in, "sam", "C:" for a drive's root, the
  variable as typed, "Drives" for the empty field (an empty field completes among the drives, also with a folder
  shown: until 2026-12-18 the code took it in the folder shown, against this section); the caret goes to the end, and the completion in hand is forgotten,
  so the next Alt+Down completes from the new text. Left, Right, Home and End, alone or with Ctrl or Shift, are the
  field's own and never change the text (Right at the end of a completed folder went into it until 2026-12-18).
  What is typed in between is what the next completion starts from. **The bookmark keys work from the field**
  (2026-12-20): Ctrl+B opens the bookmarks, and Escape in that notice gives the focus back to the field with what was
  typed; Ctrl+Space adds the place the text names to the bookmarks, or takes it out (AF-3.9). Open, not built: the
  folder list following the address as it is typed (the maintainer is unsure); Ctrl+Shift+Left taking the backslash
  with the word is the text field's own. The folder is
  read on a task (`PathCompletion` in the pure code, tested, the cut of Alt+Left with its words among it). A read
  that comes back after the field's text changed (a letter typed before the key and handled after it) is made again
  on the text as it is then, so that a completion key always completes what the field holds and is never lost
  without a word (2026-12-21: it was dropped in silence, seen in window runs); a read that comes back after a newer
  completion key began is dropped, the newer one answering, and so is one whose field the focus left; each drop and
  each read made again is a line in the log, its reason in words, never the path. **New window** (Ctrl+N, File Explorer's key; Session →
  New window): another axFile window on the folder shown, through the bundle's starter (AX-9.2), so that two folders
  can be worked between; Ctrl+N is the other windows' New session, New document and New branch, and a new window of
  any app is the axKit menu's (AX-9).
- AF-3.4 **Refresh** (F5) reads the folder again keeping the selection by name; "Refreshed". Coming back to the window
  after another program changed the folder refreshes it the same way, silently (the list is a view and holds nothing
  unsaved; axDown AD-3.6 is the editors' rule).
  **The watch** (the maintainer's ask of 2026-12-18): while a folder on a disk is shown, Windows is asked to tell of
  changes of names in it, an entry made, removed or renamed, files and folders, in that folder alone and nothing
  beneath it (.NET's `FileSystemWatcher` with the name filters alone, no package). A file that only grows or is
  written again (a download under way) is no change of a name: its size and date show at F5. The watch is replaced at
  every change of folder and let go when the window closes. This PC is not watched, nor a folder the watch cannot be
  started on (a network place that refuses, a drive gone): nothing is said, the log gets one line with the kind of the
  failure and never the path, and everything is as without the watch. The watcher's events come off the window's
  thread and only mark "this folder changed"; one read for a burst: the folder is read again once no event has come
  for 500 milliseconds (the quiet time of a burst), an overflow of the watcher's buffer counting as a change, an event
  of a folder no longer shown dropped (`AxFile.Core/ChangeBatch`, tested). The read waits while a notice is open, the
  rename box is open, a read of the folder is under way or an operation of the window's own runs (a paste, a move, a
  delete with its weighing, a rename, a new entry, an undo): the change is remembered and read once, when that has
  ended; an operation of the window's own reads the folder itself as it ends. The read keeps the place as F5 does,
  through the navigator's refill: the entry you are on stays selected by its path, the marks on the entries still
  there and the filter kept, nothing moved under the caret and the focus where it was; while the same entries show,
  their rows are rewritten in place and nothing is read again; where entries came or went and the one you are on
  stays, their rows are inserted and removed around it, the selection never set again, so that its name is not read a
  second time (bundle AX-7.3). What is said is only what another program did, and
  only while this window is the active one: the names shown before the read (the entries as the filter shows them)
  are compared with the names after it, without regard to case, and when nothing differs (the change was the
  window's own and already shown, or was undone meanwhile) nothing is said; otherwise one line after what the screen
  reader is reading, never cutting it off: "Folder changed, 2 new", "Folder changed, 1 removed", "Folder changed, 2
  new, 1 removed" (a rename by another program is one new and one removed; no entry's name is in the line;
  `AxFile.Core/FolderChanges`, tested). While the window is not the active one the read is not made at all, and
  coming back reads silently, as above. The watch is no command: it has no key, no menu item, no setting and no
  sound, and a run through axKit Tools changes nothing of it.
- AF-3.5 A folder that is gone when it is asked for (deleted, an unplugged drive) gives the notice "Folder not found"
  naming it, and the list shows the nearest parent that exists.
- AF-3.6 The list's own keys stay native: arrows, Home, End, Page Up and Page Down. **Typing a name** jumps to it as
  in File Explorer: letters typed within a second of each other build one prefix, "cha", and the
  first entry whose name starts with it is selected, searched from the entry in hand and round the end, NVDA reading
  it; a new prefix begins after a second's pause and is searched from the next entry on; a run of the same letter ("a",
  "aa") cycles through the names starting with it, from the next entry on, as File Explorer does, while any other
  prefix is searched whole, so that a name with a doubled letter inside it ("aab") is found (`AxKit.Core/TypeAhead`,
  tested, the bundle's, AX-8.6); Shift
  with a letter searches the same way backwards; the edge earcon when no name starts with it (the list is
  the bundle's `AxKitList`, which has the type-ahead and the edge earcon built in). The list box's own
  one-letter jump gives way to this (`AxKit.Forms/AxKitList`, AX-8.6); Space is the selection's key (AF-3.7), so a name is typed up
  to its first space. At the ends, where a key moves nothing, the window sounds the **edge earcon** rather than
  nothing: one
  short low note (`Sounds.Edge`, A3 for 60 ms) on Up or Home at the first entry and Down or End at the last, in the
  folder list (`AxFileKeys.FirstItem`, `LastItem` and their seconds; the keys are the
  list's own everywhere else, `AxKitList`), and after it the entry the list stays on is said again, as in every
  list of the bundle (bundle AX-8.6; until 2026-12-16 the earcon alone). **Find** (Ctrl+F, the bundle's Find notice with the field "Name contains") selects the first entry
  whose name holds the text, F3 and Shift+F3 the next and the previous. NVDA reads the selected entry; the app adds nothing.
- AF-3.7 **Selection**. The list stays a single-selection list box, where the arrow keys choose
  the current entry (AF-3.6); the selection the operations act on is a set of marks on top of it. **Space** marks the
  current entry, or unmarks it again: its item reads "<name>, selected" while it is marked ("notes.md, selected";
  "docs, folder, selected"), so that an arrow key onto it says so and nothing is said on the others; the key answers
  "Selected" or "Deselected", with ", n selected" when more than that one is marked ("Selected, 3 selected";
  "Deselected, 2 selected"). **The sounds** are the bundle's, the same in every list where rows are selected (bundle
  AX-8.16, a first draft of 2026-12-19 for the maintainer's ear): two clicks rising as rows are selected, two falling
  as they are deselected, once for a key's whole act (a range, Select all, Deselect all, Escape), before the words; one
  click as the selection comes by an arrow, a page key, Home, End or a typed name onto a row that is selected, before
  NVDA reads it, and the same as a folder shown anew lands on a selected entry; a selected bookmark plays the click and
  then the bell (AF-3.9). The word ", selected" stays in the row. **Shift+Down**, **Shift+Up**, **Shift+Home** and **Shift+End** (the Shift multiselect
  File Explorer has) move the current entry and mark every entry from where the range began to
  there: the range begins where the first Shift key finds the current entry, moving back with Shift shrinks it, and
  the marks made before it stay; an arrow without Shift ends it, as does a change of the list's order or filter or
  a read of the folder, and the next Shift key begins a new one. Each entry passed reads ", selected" by itself and
  the keys say nothing more (only the items whose mark changed are rewritten); on a line after the entries (an
  empty folder's, the not-shown line) the keys say that line. **Shift+Space** marks every entry
  from the nearest marked entry to the current one, above or below, the one above when both are as near, "Selected, n
  selected"; with no other entry marked it is Space: the current entry marked, or unmarked again. **Ctrl+A** marks every entry, "n selected";
  **Ctrl+Shift+A** unmarks them all, "None selected", and so does **Escape** in the list while any are marked. F8 adds ", n selected" to the entry's information while
  any are marked (AF-2.4). Cut, Copy, Delete, Copy path, Move to folder, Compress to zip and Add to axMedia's queue
  act on the marked entries when there are any, and on the current entry alone otherwise (AF-4.3, AF-4.4, AF-4.8,
  AF-5.2; rather than File Explorer's right-click rule, AF-D10); Ctrl+Space too (AF-3.9). Enter, Rename, the ways to open
  and the Windows items stay on the current entry. **Context acts on what the keys act on** (bundle AX-8.16, AX-9.11;
  the maintainer's word of 2026-12-19, AF-D16): while entries are marked its first line says how many, "3 selected
  entries" ("1 selected entry"), a line that runs nothing and says itself again when chosen; under it the entry's
  menu in its order, the operations above acting on the marked entries (Copy path named **Copy paths** then), and
  the commands for one entry alone (Open, Windows default and Choose a program… under Open with, Open with axKit
  apps, Open with axKit access layers, Preview, Play folder in axMedia, Rename, Extract here, Show in File Explorer,
  Properties, Windows menu…) there and unavailable; Information stays, since it says the count. Its last two items,
  after a separator, are **Select or deselect this entry** (Space) and **Select to here** (Shift+Space), whatever is
  marked; **Select all** (Ctrl+A) and **Deselect all** (Ctrl+Shift+A) are in Actions. There is no Selection submenu
  (until 2026-12-19 Context held one with the operations on the marks alone). A change of the marks is no operation of the
  window's history (AF-9.2): Space on an entry and
  Escape take a selection back, and the status bar says how many are selected (AF-2.3). The marks live in one
  folder: showing another folder drops them, a refresh of the same folder keeps those still there, and a renamed or
  deleted entry loses its mark. The marks are on the entries the list shows: a filter, a new order or a read drops
  the marks on the entries it leaves out, with no line, so that the count said and the entries acted on are one set
  (a mark hidden by the filter would be counted and not acted on). The marks, their keys and
  their words are the bundle's (bundle AX-8.16, shared with the item windows): `Marks` in
  AxKit.Core (each key one method over the shown rows, returning the rows whose mark flipped and the
  words; tested), the keys in `AxKit.Forms/SelectionKeys`, and `AxKit.Forms/ListSelection`, which rewrites the
  items and says the words; nothing of them is axFile's own since the window is a navigator (AF-D14). A mouse click chooses the current entry and marks nothing. The marks are
  text in the items rather than the list box's own multiple selection (AF-D9).
- AF-3.8 **Sort and filter**. **Options → Sort by ▸** Name, Date, Size, one checked: folders first
  in every order, then by name (the natural order), by date newest first, or by size largest first, ties by name
  (`FolderListing.Sort`, tested); the entry in hand stays selected; "Sorted by date"; the order is a setting
  (`sortBy`) and holds for every folder and the next window. **Filter…** (Options → Filter…; the filter is the
  navigator's, the same in every app, and by the maintainer's choice without a key: bundle AX-8.17, which is where
  both are specified, axFile giving its three orders): the notice
  "Filter" with the field "Name contains" holding the filter in force; Filter lists only the entries whose name
  contains the text, any case, names the list "24 items, filter chap, 3 shown" so that the count is read with the
  list, and says the name and the entry at once, "24 items, filter chap, 3 shown, Chapter 1.mp3"; an empty field clears it,
  "Filter cleared", as does **Ctrl+Delete** in the list (Escape only clears the marks, AF-3.7). A filter that nothing passes shows the one item "No names contain <text>", and a command on
  it says the same. The filter lives in the folder: another folder drops it, a refresh keeps it. What the list shows
  is what the commands see: Select all marks the shown entries, find moves among the shown entries, and a mark on an entry the filter hides is gone (AF-3.7). Find (AF-3.6)
  jumps, the filter narrows; both are kept. Play folder (AF-5.1) hands the folder itself to axMedia, filter or not.
- AF-3.9 **Bookmarks** (favorites until 2026-12-20, the maintainer's word: "you can rename favorites to bookmarks";
  the word is "bookmark" wherever it is heard or read, AF-D18). **Ctrl+Space** (the toggle beside Space that selects,
  bundle AX-8.4a, the maintainer's word of 2026-12-19, AF-D17; Ctrl+D, the browsers' bookmark key, until then; its
  menu item, **Add to or remove from Bookmarks**, is in the entry's Context, AF-D16, and acts by the same rule) acts on
  the entry in focus in the folder list, a folder, a file or a drive at This PC (the maintainer's ask of 2026-12-18,
  AF-D15): it is added, "Added to Bookmarks", or, when it is one already, taken out, "Removed from Bookmarks". The
  folder shown is not what Ctrl+Space pins: to pin it, go up a level and press it on its entry. In the address field
  Ctrl+Space does the same to the place its text names (2026-12-20, his hearing of the address field): the text
  resolved as Enter resolves it (`FolderListing.Resolve`: a file's path is that file, a name or a relative path is in
  the folder shown), the folder shown while nothing was typed; the same sound and words as in the list; "Not found:
  <text>" as Enter refuses it; at This PC and before a folder is shown the lines the list says there ("Choose a drive
  first", "No folder"); the focus and the text stay. The window base leaves the key to the field's command
  there (bundle AX-8.4a: a field of one line outside a notice, as a list). In Move to folder's field and the
  forms Ctrl+Space stays the bundle's mode key (AX-8.4). **With entries marked** (AF-3.7; the
  maintainer's ask of 2026-12-19, AF-D16) Ctrl+Space acts on them, as Copy does, wherever the current entry is: those
  that are no bookmark yet are added after the bookmarks there are, in the order the list shows them, "Added 3 to
  Bookmarks" ("Added to Bookmarks" when one is); when every marked entry is a bookmark already, they are all taken
  out, "Removed 3 from Bookmarks" ("Removed from Bookmarks" for one). The marks stay as they were, and each row's word
  changes at once. The whole change is one change of the settings (`FileSettings.ToggleMany`, `BookmarksSaid`,
  tested), so that a change the settings door refuses leaves every bookmark and every row as it was. On a line that
  is no entry (the empty folder's, the filter's, "Not shown: …") that line is said and nothing changes, as every
  command on an entry does (AF-7); before a folder is shown, "No folder". In Ctrl+B's list Ctrl+Space takes the
  bookmark in hand out, as Delete does there (AF-9.1). **The word**: in the folder list a bookmark's row says
  "bookmark" after its type (the maintainer's round of 2026-12-21, "say bookmark after the item type"; right after
  its name until then), "Music, folder, bookmark", "notes.txt, bookmark" (a file's type is no word), "Local Disk
  (C:), drive, bookmark", ", selected" staying last ("notes.txt, bookmark, selected"; AF-2.2), so that an arrow key
  onto it says so, and so do the read-again key and the sentence of a change of folder that lands on it (AF-3.1);
  type-to-find, Find, the filter, a rename, Copy path and the marks go by the name and the path alone, never the
  word. After Ctrl+Space (or Delete in Ctrl+B's list) the row is rewritten at once, in place, as a mark's flip
  rewrites it, the selection staying where it is; another window's rows follow when its settings have the change
  (its next start). The bookmarks are compared by their paths in any case, a separator at the end left out
  (`FileSettings.SamePath`, tested). **Navigation → Bookmarks ▸** has **Bookmarks…** (Ctrl+B, AF-9.1) first, then a
  separator, then the bookmarks as "1. name (path)" (AX-9.5) in order by name as Ctrl+B lists them (the order added
  until 2026-12-20), those that still exist (on a drive of this computer, a folder or a file there; one on a share is
  listed without a look, as every recent list), or "No bookmarks yet"; choosing a folder shows it, choosing a file
  shows its folder with the file selected and the focus in the folder list (AF-9.1), and the folder joins the recent
  list. The bookmarks are a setting, kept under the name of the time they were favorites (`favorites`, AF-8.1), so
  every window and the next start have them. Being a setting, Add to or remove from Bookmarks and Ctrl+B's removal
  are never run for axKit Tools (docs/axKit/mcp.md MC-7.0); a change of them the settings door refused leaves the
  bookmarks and the rows as they were and says nothing of its own. **The sounds** (the maintainer's asks of 2026-12-18 and 2026-12-19,
  each chosen by his ear on 2026-12-19 from candidates played between spoken rows): one bright bell as the selection
  comes onto a bookmark's row in the folder list by the user's own key (an arrow, a page key, Home, End, a typed
  name) and also when a folder is shown anew with a bookmark on the row the list lands on (going in, going up, the
  address field, a bookmark or a recent operation chosen; the maintainer's word of 2026-12-19; never at the
  window's start, in the list or in the address field, AF-2.1a: NVDA reads the window first, and the bell "is not
  connected to what is heard after the sound", his word of 2026-12-22),
  before NVDA reads the row, the kind of event `landed-on-favorite` (the kinds keep their ids of the time, AF-D18); in
  the address field and Move to folder the same bell plays as a completion (Alt+Down, Alt+Up, Alt+Right)
  comes onto a match that is a bookmark, and the match is said with "bookmark" after its type as a row is, "Music,
  folder, bookmark, 2 of 5"; never as the window becomes the active one again (Alt+Tab back, a click on it: from
  2026-12-21 to 2026-12-22 the bell played then, before NVDA read the window and so far from the row's name; the
  maintainer's word of 2026-12-22, "you can just remove that sound on window focus"); never when the list is filled again around the row (F5, the watch, an operation's end),
  never when a key leaves the selection on the row it was on (Space marks a bookmark's row and takes the mark off
  without the bell), and never in Ctrl+B's list, where every line is one; on a bookmark that is also selected the
  bundle's click of a selected row plays first, then the bell (AF-3.7). Two bright bells going up as a bookmark is
  added (`favorite-added`), before "Added to Bookmarks", and the same two going down as one is taken out
  (`favorite-removed`), before "Removed from Bookmarks", by Ctrl+Space, Context's item, or Delete or Ctrl+Space in
  Ctrl+B's list, once for a change of several. They have no switch; a file `bookmark.wav`, `bookmark-added.wav` or
  `bookmark-removed.wav` in the sounds folder replaces one (AX-7.12), and a file of the former name, `favorite.wav`,
  `favorite-added.wav` or `favorite-removed.wav`, is still read where the new name has none
  (`CustomSounds.FormerNames`, tested). The word in the row stays beside the sound.
  Paste (Actions, Ctrl+V) is never run for axKit Tools either (mcp.md MC-7.3a):
  what it copies or moves is the clipboard's list of files, which a question asked for a tool could not show.
- AF-3.10 **This PC**: the level above the drives. Backspace or Left at a drive's root shows it,
  the drive just left selected; its entries are the ready drives in letter order, "Local Disk (C:), drive" (the
  volume's label, or the kind's name, Local Disk, Removable Disk, CD Drive, Network Drive, when it has none;
  `FolderListing.Drives`, tested), each a folder entry marked as a drive; Enter opens the drive's root; F8 says
  "Local Disk (C:), 120 GB free of 476 GB"; the title is "This PC" and the list is named by its count, as everywhere (AF-2.1); Backspace there, "Top". It
  is not a folder: the last folder, the recent list and the Recently closed list keep the folder before it (and Ctrl+N and the restart after an
  update start the new window on the last folder, since This PC is no path), the sort
  order leaves the letter order alone, and the commands that need a folder say "Choose a drive first" (New folder,
  Paste, Rename, Delete, Cut, Copy, Play folder, Add to queue, Show current folder in ▸ the other apps); Ctrl+Space there
  makes the drive in focus a bookmark (AF-3.9); Show
  current folder in ▸ File Explorer opens File Explorer's own This PC. The other items of the entry's menu work on a
  drive as on a folder (Open with axKit apps ▸, Open with axKit access layers ▸, Show in File Explorer, Properties, Windows menu…).
- AF-3.11 **The Drives menu** (for moving things to a stick and taking it out): **Navigation → Drives ▸**
  lists the ready drives as "1. Local Disk (C:)" (AX-9.5; a mapped network drive by its letter
  alone, "Network Drive (Z:)", and whether it is ready or not: the menu is filled on the window's own thread as it
  opens, and asking a network drive for its label can take the network's time limit when the server is away, which
  would freeze the window as it starts and whenever Drives opens; This PC's list and the address field's
  completion are read on a task and still ask, `FolderListing.Drives(askNetworkDrives)`), each opening the drive's root and joining the
  recent list, then **This PC** (the drives list, AF-3.10, the folder's drive selected), then **Eject this drive**
  and **Drive properties**, both for the drive in hand: the entry at This PC, or the folder's own drive. Eject is
  the shell's own: the drive's context menu is built as for Windows menu… (AF-4.7) and its item whose verb is
  `eject` is invoked (`Shell.Eject`), so a stick, a card or a disc comes out the way File Explorer's Eject does and
  Windows says the rest (safe to remove, or in use); "Ejecting <name>", and the list goes to This PC when it was on
  that drive; "Failed: This drive has no Eject" on a fixed disk, "Failed: <reason>" when Windows refuses. Drive
  properties is the Windows sheet of the drive (space, tools). The menu is refilled each time it opens, since a stick
  may have come or gone. Without a folder, "No folder".
- AF-3.12 **The command palette** (bundle AX-10) holds the window's commands and nothing else, as in every app. It
  lists no entry of the folder (the maintainer's decision of 2026-11-23): an entry is found
  with Options, Filter (AX-8.17) or by typing its first letters in the list (AX-8.6); nor a bookmark: the bookmarks
  are Ctrl+B's own list (AF-9.1), which shares the palette's field and list of matches and keeps its own lines.

### AF-4 Operations

Every operation here is an entry of the window's history (AF-9.2) as well as its announcement.

- AF-4.1 **New folder…** (Ctrl+Shift+N): the notice "New folder" with the field "Name" and the buttons Create and
  Cancel; Create makes it in the current folder, selects it and says "Created <name>". A name refused by AF-4.2's rules
  (the characters, `.` and `..`, a lookalike) is said and the notice stays, so that it can be put right, as every
  one-field notice of the bundle does (`AskText`). **New text file**
  (Ctrl+T): an empty file "New file.txt" ("New file - 2.txt" when that is taken,
  `FileOperations.CreateFile`, tested) is made in the current folder and selected, and the rename box (AF-4.2) opens
  on it at once with the whole name selected, not the stem alone, so that the name typed with its extension
  replaces it; Enter renames it, Escape keeps "New file.txt". When the box cannot open (the file hidden by the
  filter, the focus not on the list), "Created <name>" instead. **New Markdown file** and **New JSON file** (Actions,
  no key: a new file of each kind axKit edits) do the same with "New file.md" and "New file.json",
  empty too, so that Undo removes them as it removes a new text file.
- AF-4.2 **Rename** (F2): in place, as in File Explorer: a box ("New name") opens over the entry holding its name, the
  part before the extension selected (the whole name for a folder), so that typing replaces the name and keeps the
  extension; Enter renames, "Renamed to <new name>", the entry selected under its new name; Escape, or leaving the box
  (a click elsewhere, a notice opening, a change of folder or a refresh, so that the box never stays open over a new
  list), keeps the name with no announcement, the list's reading of the entry being the feedback; the same
  name again, "Name unchanged". A change of case alone is a rename too. The box is a text box
  that is a child of the list, shown only while a rename runs. A name
  that **reads the same** as another entry's without being it, differing only in case plus a trailing or doubled
  space, a different kind of space, an invisible character (a zero-width space, a joiner, a mark) or an accent
  written as one or two characters, is refused with "Reads the same as <that name>, which is already here" and the
  box stays (`FileOperations.Lookalike`, tested; the same for New folder…, AF-4.1, and Move to folder…,
  AF-4.13): Windows would keep both files, and the list would then read one name twice, which a user takes for a
  rename onto an existing name. A name that is exactly taken is Windows' own refusal,
  "Failed: There is already an entry named <name>".
- AF-4.3 **Delete…** (Delete; the question goes where Ctrl+Z can bring the entry back, "In 7"): the notice "Delete <name>? It goes to the Recycle Bin." (for a folder: "… with
  everything in it.") with the buttons Delete and Cancel; the deletion goes through the shell (`SHFileOperationW` with
  `FOF_ALLOWUNDO`, silent and without the shell's own confirmation), so that the Recycle Bin takes it; "Deleted
  <name>", the selection moves to the next entry. With entries marked (AF-3.7): "Delete n items? They go to the
  Recycle Bin." ("…, the folders with everything in them." when one is a folder), one shell operation for them all,
  "Deleted n items", and the first entry after the current one that stays is selected, else the last one before it.
  A permanent delete is not offered (§7). **Where the Recycle Bin cannot take an entry** the shell's delete "with
  undo allowed" deletes it for good and says nothing of it, so axFile says before the delete what it can tell and
  after it what happened. **Before the question**, off the UI thread, axFile looks whether every entry is still
  there: one gone meanwhile is "<name> is not there any more", and nothing is asked. Then it asks Windows, read only
  (`RecycleBin.Where`), for one of four answers. *No Recycle Bin* (`RecycleBin.Has`): a USB stick, a card, a mapped
  network drive and a share have none (the drive's kind is asked first, which touches no network); on a drive of this
  computer `SHQueryRecycleBinW` on its root, the drive's `NukeOnDelete` value (the bin's own "Don't move files to the
  Recycle Bin") and the policy `NoRecycleFiles` under `Software\Microsoft\Windows\CurrentVersion\Policies\Explorer`, in
  the user's or the computer's part of the registry, can say none; when Windows cannot say, the answer is no. The
  question: "Delete <name> for good? This drive has no Recycle Bin: it is deleted for good and cannot be brought
  back." *Too large*: each entry's plain length is larger than the bin's maximum read as its larger megabyte. The
  maximum is the value `MaxCapacity` (in megabytes, the Recycle Bin's own "Maximum size (MB)", whose megabyte is not
  said; `RecycleBin.MaximumOf`) under the drive's volume key
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\{guid}`, read both ways: N x
  1,000,000 bytes for what fits, N x 1,048,576 for what is too large. An entry's room is a file's length or a folder's
  files all the way down, hidden ones included, each rounded up to the drive's cluster, the count stopping as soon as
  it is over the smaller reading; an entry over it is counted again by its plain length, up to the larger. A junction
  or a link (a folder with the reparse-point attribute and a target: a junction, a mounted volume, a symbolic link;
  `RecycleBin.IsLink`) is not gone into (the delete removes the link alone); any other folder is walked, a cloud
  provider's folder too (listing it downloads nothing), and a link whose target cannot be read makes the size not
  known. The question: "Delete <name> for good? Too large for the Recycle Bin: it is deleted for good and cannot be
  brought back." *Not known to fit*, every other doubt: the maximum absent or not a number of megabytes, an entry
  between the two readings, a folder inside that cannot be read, entries that fit one by one but not together, some
  over the maximum and some within (what Windows does with several entries that pass the maximum together is not
  known), or a path too long for the bin: the bin keeps an entry under a path of its own ("X:\$Recycle.Bin\", the
  account's SID, "$R" and six characters: 80 characters, counted with three to spare), and with the path below the
  entry's folder that reaching 260 characters (MAX_PATH) the shell may not take it. The question: "Delete <name>,
  perhaps for good? The Recycle Bin may not take it: it may be deleted for good and then cannot be brought back."
  ("them", "they" for several). *To the Recycle Bin*: every room and the maximum known and the entries together within
  its smaller reading: the question above. Each text has the same additions for a folder and for several entries
  (`FileOperations.DeleteTitle` and `DeleteText`, tested word for word); Cancel is the default of every question but
  the bin's (`FileOperations.CancelIsDefault`, tested), Delete has to be chosen. Not read: the policy that caps the
  bin's size (`RecycleBinSize`), and a volume mounted in a folder, which is weighed by its host drive's values; there
  the look afterwards says what happened. **After the delete** axFile looks in the Recycle Bin (`Shell.InRecycleBin`:
  the shell's own list of the bin's items, matched by the original path their `$I` record holds, on a single-threaded
  thread of its own) for the entries with a record between the delete's start and its end, each with two seconds'
  margin for the clock read on either side (`RecycleBin.DeletedBetween`, tested: an older deletion of the same path,
  and one dated later, are not this one), and says what it found (`FileOperations.DeleteAndLookAsync` and
  `AfterDelete`, tested with the test's own delete and look): every entry there, "Deleted <name>" or "Deleted n
  items", with the step for Ctrl+Z; none, "Deleted <name> for good: it did not go to the Recycle Bin" ("they did not"
  for several), and no step; some, "Deleted n items, m of them for good: they did not go to the Recycle Bin" ("1 of
  them for good: it did not …"), the step holding only what is in the bin; a bin that cannot be read, the look's own
  failure included (a COM, cast, file or access failure: the delete was made and is never said failed), "Deleted
  <name>, perhaps for good: the Recycle Bin could not be read", and no step. On a drive without a bin nothing is looked
  for: "Deleted <name> for good", no step. **The wait**: when the count before the question takes more than a second
  (a large folder is counted up to the maximum), axFile looks first whether the question could be asked: with a
  notice of the user's own open, the rename box open or another folder shown, the count is stopped at once and
  "Delete of <name> not asked: another notice is open" ("… a rename is open", "… another folder is shown") is said.
  Otherwise the notice "Checking the size of <name>", "Cancel stops the count; nothing is deleted.", shows with one
  button, Cancel (Enter and Escape both press it), which stops the count and says "Delete cancelled" at once; it holds
  the window's keys as every notice does, and the question takes its place. When the count ends with a notice of the
  user's own open in its place, the rename box open or another folder shown, nothing of his is replaced and the same
  "not asked" line is said. Find in the notice's text (Ctrl+F) shows the notice again after the Find, as for every
  notice; a count that ends while the Find notice is up says "Delete of <name> not asked: another notice is open", and
  the Find, once its search or its Cancel is pressed, closes without showing the notice again (`Notice.StillWanted`).
  The notice's Cancel does nothing once the count is over. A second
  Delete while a count runs is refused, "Still checking the size of <name>". The weighing of what a paste that copied,
  a compress or an extract made, for its undo (`Operation.Stamped`, AF-4.14), runs on the operation's own task, whose
  line is already showing, and shows no notice.
- AF-4.4 **Copy path** (Ctrl+Shift+C): the full path to the clipboard, "Copied path"; with entries marked, each path
  on a line, "Copied n paths". Not an operation on disk: no entry in the history.
- AF-4.5 A failure (a name taken, a file in use, access denied) is one announcement, "Failed: <Windows' message>",
  when it is one line, a notice otherwise, and the operation's line reads "Failed: <reason>". Two of
  Windows' messages are said with what they mean here, since both come from something outside axFile: "In use by
  another program: a terminal or an app runs in it, or the file is open" (a folder that is a process's current
  directory, axTerminal or axChatCloud opened on it, a program started from Open with ▸ in it, or a file a program holds;
  verified 2026-10-22, when a folder renamed once could not be renamed again for this reason: axFile itself holds
  nothing, test `A_folder_is_renamed_twice_in_a_row_and_a_current_directory_says_in_use`), and "Access denied: a
  file inside is open in another program, or Windows protects the place". **Every operation runs on a thread of its
  own** (a task for the reads, the rename and the new folder; a single-threaded-apartment thread per shell operation
  for copy, move, delete and the Recycle Bin's Restore) and the window never waits for one: a second paste, delete or
  zip starts while the first runs, each with its own entry in the history (AF-9.2). One runner, `FileForm.RunOperation`, runs each of them:
  its line from Begin to End, the paths it writes or moves away held in flight while it runs, "<doing>, please
  wait" when it passes a second (Pasting, Deleting, Moving, Compressing, Extracting), its failure on the line and
  said, and its result shown and said; an operation that ends at once (a rename, a new folder or file) goes through
  `RunAtOnceAsync` the same way. Two operations at once are
  kept apart: a paste chooses its names around the paths a running paste is still writing ("notes - 2.md" for the
  same clipboard pasted twice, `FileOperations.Destinations` with the reserved paths), a cut whose files a paste is
  still moving says "Already pasting" rather than moving them twice, and when only some of its files are still
  on their way the others are pasted and the ones left out are counted, "Pasted 2 items, 1 already pasting", and a
  compress takes its zip's name at once so
  that a second compress picks the next (AF-4.12). An operation that ends in the folder shown reads the list again
  with its result selected; one that ends while another folder is shown says its result and leaves the list where
  the user is (pulling the list back to its own folder would be a move the user did not make, AX-7.3).
- AF-4.6 **The entry's menu** (Alt+C; Shift+F10, the Applications key and a right click open the same menu bar menu, AF-D13): the bar's Context menu (AX-9.11) as the list's context
  menu, the same items in the same order, on the selected entry (a right click selects the entry under it first, as
  File Explorer does). It is the window's own menu, fixed, with mnemonics and listed in F1, not the shell's (AF-D8).
  Its shape (AF-6.1; File Explorer's plain words and one flat list): Open,
  Open with ▸, Open with axKit apps ▸, Open with axKit access layers ▸, Preview, Play folder in axMedia, Add to axMedia's queue | Cut, Copy | Rename,
  Delete | Move to folder…, Compress to zip, Extract here | Add to or remove from Bookmarks | Copy path, Show in File
  Explorer, Information, Properties | Windows menu… | Select or deselect this entry, Select to here; while entries are
  marked, the line "n selected entries" first and the commands for one entry unavailable (AF-3.7); Paste, New folder and New text file act on the folder and are in Actions. There is one menu, the bar's Context menu, the standard drop-down
  (AX-6.6); the list has no context menu of its own (AF-D13). On a line that is no entry (an empty folder's, the
  not-shown line) Context holds one item, that line's words, in place of commands that could only say them (the
  navigator's rule; the entry's keys still say the line there, AF-7).
- AF-4.7 **Windows' own ways**, items of the entry's menu, each one of the system's own windows like the folder picker
  (AX-7.2): Open with ▸ **Windows default** opens the entry with the program Windows has for it (a folder in File Explorer),
  or, when Windows has none, the Windows dialog that picks a program and runs it, as File Explorer does on Enter;
  **Choose a program…** shows that dialog always ("Not a file" on a folder); **Properties** (Alt+Enter, File
  Explorer's key) shows the Windows Properties sheet of a file or a folder; **Windows menu…**, the last item,
  shows the shell's own context menu for the entry, File Explorer's classic menu with every installed program's
  entries (`IShellFolder` and `IContextMenu` through P/Invoke, tracked as a native popup the window owns, its first
  item selected, the shell's submenus such as Send to filled through the window's messages), and runs what is chosen.
  A refusal by Windows is "Failed: <reason>"; closing the dialog or the menu is not one.
- AF-4.8 **Cut, Copy, Paste** (Ctrl+X, Ctrl+C, Ctrl+V, in the list; Context): the entry, or the marked
  entries (AF-3.7), go on the clipboard as files in File Explorer's own formats (`CF_HDROP` and "Preferred
  DropEffect", move for a cut, copy otherwise; the paths as text too, one per line, so that a text field pastes them), "Cut <name>" or "Copied <name>", "Cut n items" or "Copied n items",
  so that File Explorer can paste them and axFile can paste what File Explorer cut or copied (cut and copy touch no
  disk and have no line, AF-9). Paste copies the clipboard's files into the folder shown, or moves them after a cut,
  through the shell (`SHFileOperationW`, undo allowed; the names are chosen first, `FileOperations.Destinations`, a
  name already there becoming "name - 2", "name - 3", one destination per source with `FOF_MULTIDESTFILES`, rather
  than a question, nothing overwritten; `FileOperations.CopyOrMoveAsync`, tested): "Pasted <name>" or "Pasted n
  items", the first one selected, the line "Copied n items" or "Moved n items"; "Pasting, please wait" when it takes
  longer than a second; after a move the clipboard is cleared, as File Explorer does. "Nothing to paste" without
  files on the clipboard; "Already in this folder" for a cut entry pasted where it is; "Already pasting" for a cut
  whose files a paste is still moving (AF-4.5).
- AF-4.9 **Open with axKit apps ▸** (A) **and Open with axKit access layers ▸** (S; two submenus, the maintainer's
  word of 2026-11-23): one item per app of the bundle that opens a path (`Dispatch.Apps` whose `Opens` is not Nothing), the
  standalone apps in the first and the access layers in the second, in the bundle's groups with their separators
  (AX-9.2), a new window of that app on the entry by what it opens (`Dispatch.PathFor`): axDown, axJSON,
  axRead and axPass on the file ("Not a file" on a folder), axMedia on the file with its folder's media files after
  it, or on a folder's (axMedia hands them to its open window itself),
  axFile on the folder (or the file in its folder), axChatCloud, axTerminal and axList on the folder, or on the entry's
  folder for a file.
- AF-4.10 (Ctrl+I inside the open context menu) went with the context menu (AF-D13): the bar's Item
  menu is a standard drop-down and does not take it; F8 in the list says the entry.
- AF-4.11 **The user's own programs in Open with ▸**: a list of programs and scripts, kept in the
  settings (`programs`, a name and a path each, AF-8.1), shown under Windows default and Choose a program… (AF-4.7)
  as "1. name (path)" (AX-9.5), or "No programs of your own yet" while the list is empty. Options holds **Add a program to Open with…**
  and **Remove a program from Open with ▸** (not under Open with, where they would make a menu three deep, AX-9.1). Add a program… opens the
  Windows file picker on programs and scripts (`.exe`, `.cmd`, `.bat`, `.ps1`, `.py`; every file behind the second
  filter), then the notice "Add a program" with the field "Name" holding the file's name without its extension and
  the buttons Add and Cancel; "Added <name>"; a blank name says "Type a name" and the notice stays (`AskText`).
  Remove a program ▸ lists them by name; choosing one takes it off,
  "Removed <name>". Choosing a program runs it once on the selected entries, or the current one (AF-3.7), every path
  an argument, in the first entry's folder: a `.ps1` through Windows PowerShell by its full path (`-NoProfile
  -ExecutionPolicy Bypass -File <script>`), since Windows opens a script file in an editor; a `.bat` or `.cmd` program
  is refused an entry whose name holds one of cmd.exe's special characters (`& | < > ^ % ! ( ) , ; =` or a quote),
  which cmd would run as a command ("<name> not started"); anything else as the shell starts it
  (`ShellExecute` with the arguments, so a batch file and a script whose type has a program registered run too);
  "Started <name>", or "Failed: <reason>" when it cannot start (the file gone, no program for the type). The list is
  refilled each time the submenu opens, so two windows see each other's additions after a restart only (the settings
  are the window's, AF-8.1). It is the shape the user-defined shells of axTerminal took (docs/axTerminal/SPEC.md
  AT-1.6a): a list in the app's settings, added through a notice for the name (here after the file
  picker; there followed by a notice for the command line), removed from a submenu.
  `UserPrograms` in `AxFile.Core` is tested; the menu and the start are the window's.
- AF-4.12 **Compress to zip, Extract here** (Context), through .NET's own `ZipFile`, no
  package (`Archives` in `AxFile.Core`, tested). **Compress to zip** puts the selected entries, or the current one
  (AF-3.7), into a new zip in the folder shown, named after the one entry without its extension ("notes.zip") or
  after the folder for several ("Dune.zip"), "name - 2.zip" when the name is taken (the name is taken the moment the
  compress starts, so two at once never share one), a folder's contents under its name; "Compressed to <name>", the
  zip selected; "Compressing, please wait" when it passes a second, the operation's line in the status bar
  counting the files meanwhile (AF-9.2). **Extract here** on a `.zip` makes a new folder named after it next to it
  ("Dune", or "Dune - 2" when taken) and extracts into it, so that nothing is written over; "Extracted to <name>",
  the folder selected; "Not a zip file" on anything else. A failure is "Failed: <reason>" (AF-4.5). Other archive
  kinds are the shell's (Windows menu…) or an installed program's (AF-4.11).
- AF-4.13 **Move to folder…** (Context; like zip but not compressed): the notice "Move to folder" with
  the field "Folder" and the buttons Move and Cancel, its text naming what moves ("a.txt will move into the folder
  typed …"). The field opens as Go to folder's notice did until 2026-12-20, holding the folder shown with a backslash
  at its end, the whole text selected and the caret at its end: the first Alt+Down
  lists the folders here, Alt+Left is the parent at once, an empty field is the drives, a name typed in place of the
  selected text or after it is a folder here, and Enter on the text untouched is "Already in this folder" (the
  coordinator's opening of 2026-12-18, for the maintainer's ear; the field opened empty until then). Alt+Down and
  Alt+Up complete the text as in the address field (AF-3.3; Down and Up alone complete nothing in either, 2026-12-20), folders and drives alone, Alt+Right going into
  a completed folder and Alt+Left back a level. A run through axKit Tools puts its text in place of the field's
  whole text, never after it. Move: a folder that exists (a name here, a relative or a full path, with environment variables;
  made full as axKit Tools judge it, `ToolPaths.Resolve`, and in a run through them refused where no tool reaches,
  docs/axKit/mcp.md MC-7.0) takes the selected entries, or the current one (AF-3.7); any other name is a new folder made here first (the name rules and "Reads the same as …"
  of New folder); a path to a folder that does not exist elsewhere is "Not found: <text>"; a folder moved into itself
  or its own subfolder is "Cannot move a folder into itself"; the folder the entries are in already, typed as "."
  or by its path, is "Already in this folder" (`FileOperations.AlreadyIn`, tested, so that no entry is renamed to
  "name - 2"), the notice staying open for another text. A drive typed alone ("D:") is its root, and a
  new folder's name is taken in a drive's root too. The move is the shell's (AF-4.8, undo allowed, names
  chosen first); "Moved <name> into <folder>" or "Moved n items into <folder>", the folder selected when it is here.
- AF-4.14 **Undo**. **Ctrl+Z** (Actions → Undo, one name whatever it would take back, the maintainer's decision of
  2026-11-25: one Undo that says what it undid, so that one name means one thing across apps,
  docs/axKit/command-language.md section 8 (c)) takes back the newest file operation of the window's history that can be taken back (AF-9.2; never a
  change of the marks, so that Ctrl+Z after a paste does not unmark an entry instead), one per
  press, from the folder list (in the address field and the rename box Ctrl+Z is the field's own undo of the
  typing), and selects the entry it touched: Rename, renamed back; New folder and New text file, deleted while still empty ("Not undone:
  notes has files now" otherwise); a paste that moved and Move to folder, moved back where they were, the new
  folder removed when it is empty; a paste that copied, Compress to zip and Extract here, the copies, the zip or the
  extracted folder deleted as a delete is, to the Recycle Bin where it takes them; Delete, brought back from the Recycle Bin, the shell's own undelete on the
  Recycle Bin's item, the one step that needs the shell again (the bin's items are matched by the original path their
  `$I` record holds, the latest deletion of each, and restored in one Restore command; "Not in the Recycle Bin any
  more" when none is there). "Undone: <what>" each time ("Undone: renamed back to <name>", "Undone: <name> removed",
  "Undone: moved back", "Undone: <what> sent to the Recycle Bin", "Undone: <what> restored"), its line reading ",
  undone" afterwards (in the status bar and Recent operations); an entry changed since by anything else (renamed in File Explorer meanwhile), "Not undone:
  <name> has changed", "Not undone: <name> has files now" / "has content now" (a new folder or file filled
  meanwhile), "Not undone: <name> is already here" (the place it would go back to is taken; a rename that changed
  only the case is not "already here"), the line saying so and dropped from what Undo takes next, as is a delete
  whose entries are "Not in the Recycle Bin any more" (emptied meanwhile); a failure of the undo itself is "Failed:
  <reason>" (AF-4.5) and the line stays to try again (a zip open in another program, closed and Ctrl+Z again); a second Ctrl+Z while one runs says "Undo is still running"; in the rename box Ctrl+Z is the
  box's own (AF-6.2). Three things hold. **The newest** is the operation that ended last, the one
  last heard of: a long copy that began before a rename and ended after it is taken first (`ActionLog.Newest`).
  **What Undo removes is removed only as the operation left it**: a paste's
  copy, a zip and an extracted folder keep their size and write time from the moment they were made, a folder's all
  the way down (`EntryStamp`, `Operation.Stamped`), and one changed since is "Not undone: <name> has changed"
  (a check of its being there alone would send a copy edited since to the Recycle Bin with the edit).
  **Where what Undo removes is not known to go to the Recycle Bin** (AF-4.3's answers, weighed by `RecycleBin.Where`
  as the operation ends, `Operation.Stamped`) an undo that removes what an operation made asks first, in the words of
  the answer, Cancel the default: "Delete <what> for good? Undo removes what this operation made, and this drive has
  no Recycle Bin: <what> would be deleted for good and cannot be brought back." ("…, and it is too large for the
  Recycle Bin: …" for what is too large), or "Delete <what>, perhaps for good? Undo removes what this operation made,
  and the Recycle Bin may not take it: <what> may be deleted for good and then cannot be brought back."
  (`Operation.UndoQuestion`, tested word for word). The removal is the delete's own, with the same look in the bin
  afterwards on a drive with one (`FileOperations.DeleteAndLookAsync`), and what is said is what it found
  (`Operation.RemovedText`): "Undone: <what> sent to the Recycle Bin", "Undone: <what> deleted for good", "Undone: n
  items removed, m of them for good", or "Undone: <what> removed, perhaps for good: the Recycle Bin could not be
  read". A delete keeps a step only for what the bin holds, so after a delete for good Ctrl+Z takes the operation
  before it. Eject, Open, the hand-overs, the bookmarks and the settings are not operations and have no undo;
  there is no redo. The last twenty operations of this window can be undone, gone with the window. An AI
  assistant's run of Actions, Undo through axKit Tools asks the user first (it is act): the question names no
  selected entry, since Undo takes the newest operation wherever the selection is, and says the operation by its
  own line, "It sends: nothing; it takes back: Renamed notes.md to todo.md", and its Yes is refused if the newest
  operation's line changed meanwhile (bundle `docs/axKit/mcp.md` MC-7.3, MC-7.3a). The lines and the
  operations are `ActionLog`, `Operation` and `FileOperations.CheckUndo` and `UndoAsync` in `AxFile.Core`, tested
  over a temporary folder; the Recycle Bin's records are `RecycleBin`, tested on synthetic records; the Restore itself
  is `Shell.Undelete`, checked by a console run on this machine.

### AF-5 Sound, video and reading: the hand-overs

axFile plays nothing and shows no text (G3, AF-D2): it starts the app on the paths, as the Window menu starts a window,
and the started process finds its open window and hands the paths over with the bundle's window message
(`AxKit.Forms/AppMessage`; axMedia AM-1.2, axRead AP-1.2). Nothing of it is on the network (G6).

- AF-5.1 **Play folder in axMedia** (Context, no key; Ctrl+Enter is Preview's second key, AF-5.3): axMedia on the folder shown, its sound
  and video files in name order from the first, the axMedia window in front; "No sound or video files here" when the
  list shows none (`MediaFiles.IsMedia` over the shown entries); "Choose a drive first" at This PC.
- AF-5.2 **Add to axMedia's queue** (Ctrl+Q in the list; Context): the entry, or the marked entries
  (AF-3.7), to the end of axMedia's queue, a folder as its media files, with `--add`; the focus stays here and axFile
  says "Added n to axMedia's queue", n being its own count of the media files among the entries (a folder read on a
  task, the hidden ones as the settings say); "No sound or video files to add" when the count is none. With no axMedia
  window open, one opens behind this window, without taking the focus (AM-D3), holding the queue for later.
- AF-5.3 **Preview** (Shift+Enter in the list, and Ctrl+Enter, the bundle's main action, the maintainer's choice of
  2026-11-26; Context): the file read in axRead, the window in front; a
  folder in a new axFile window (AF-3.2). axRead shows every file through its renderer (axRead AP-7): a file
  that is no text as the readable text inside it, with the Details list under it (AP-7.2, AP-7.5).
- AF-5.4 **Enter** on a sound or video file is Windows' default program (AF-3.2): axMedia when the user has made it
  so, which plays the file with its folder's other media files after it (AM-D2).

### AF-6 Menus, keys, texts

- AF-6.1 Menus (AX-9.1, the bundle's eight): **Session (S):** New window Ctrl+N | Open folder…
  Ctrl+O | Open recent folder ▸ | ─ | Refresh F5 | ─ | Show current folder in ▸ (File Explorer | axChatCloud |
  axTerminal) | ─ | Exit Alt+F4. **Actions (A):** Undo Ctrl+Z (AF-4.14) | Recent operations… (AF-9.3) | ─ | New folder… Ctrl+Shift+N |
  New text file Ctrl+T | New Markdown file | New JSON file | Paste Ctrl+V | ─ | Select all Ctrl+A | Deselect all Ctrl+Shift+A. **Navigation (N):**
  Bookmarks ▸ (Bookmarks… Ctrl+B | ─ | 1. name (path) … or No bookmarks yet; AF-3.9, AF-9.1) | Drives ▸ (1. Local Disk
  (C:) … | ─ | This PC | ─ | Eject this drive | Drive properties; AF-3.11) | Go to folder F12, also Alt+D (the address
  field, AF-3.3) | Up one level Backspace. **Context (C)** (AX-9.11): the entry's menu (AF-4.6): Open Enter | Open with ▸ (Windows default | Choose a program… | ─ | 1. name
  (path) … or No programs of your own yet) | Open with axKit apps ▸ (the standalone apps that open a path, by group) |
  Open with axKit access layers ▸ (the access layers that open a path, by group) | Preview
  Shift+Enter | Play folder in axMedia | Add to axMedia's queue Ctrl+Q | ─ | Cut Ctrl+X | Copy Ctrl+C |
  ─ | Rename F2 | Delete Delete | ─ | Move to folder… | Compress to zip | Extract here | ─ | Add to or remove from
  Bookmarks Ctrl+Space (AF-3.9) | ─ | Copy path Ctrl+Shift+C | Show in File Explorer | Information F8 | Properties
  Alt+Enter | ─ | Windows menu… | ─ | Select or deselect this entry Space | Select to here Shift+Space; while entries
  are marked (AF-3.7) the line "n selected entries" first, then the same items acting on the marked entries, Copy
  path named Copy paths, and those for one entry alone unavailable. **Options (O):** Filter… | Sort by ▸ (Name ✓ | Date | Size) | ─ | Add a program to Open with… | Remove a program from Open with ▸ | ─
  | Text ▸ (Font… | Larger text Ctrl+Plus | Smaller text Ctrl+Minus | Windows text size) | General ▸ (Show hidden files and folders | Show files and folders starting with a period) | Start in ▸ (The list ✓ | The address field; AF-2.1a) | Developer ▸ (Open
  settings file) | ─ | the settings of all of axKit (AX-9.1: Theme ▸ | Open the sounds folder | Edit app
  keys file… | Check for updates at start ✓ | Keep a log of events | Keep recent files and folders | Clear recent
  files and folders…). **Window (W)**, **axKit (K)** (AX-9.1). **Help
  (H):** Command palette… F1 | Keyboard shortcuts | User guide | ─ | File resources ▸ (Keyboard shortcuts in Windows, the Microsoft page, in the browser). Every item has a
  mnemonic (AX-7.4).
- AF-6.2 Keys (AX-8). Bundle-wide: F1 and Ctrl+Comma, the command palette with the keys, the control keys (Tab, Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab and F6, between
  the address field and the folder list, AF-2.1), Ctrl+F, F3, Shift+F3, Ctrl+S ("Nothing to save here"), Ctrl+Plus,
  Ctrl+Minus, Page Up and Page Down (the list's own here), Alt+F4. Window-specific (`AxFileKeys`): Enter,
  Shift+Enter, Backspace, Left, Right, F5, F2, Delete, Ctrl+N, Ctrl+O, F12, Alt+D, Ctrl+Space, Ctrl+B,
  F8, Ctrl+Shift+N, Ctrl+T, Ctrl+Shift+C, Escape, Ctrl+Delete (clear the filter), Shift+Up, Shift+Down, Shift+Home,
  Shift+End, Space, Shift+Space, Ctrl+A, Ctrl+Shift+A, Ctrl+Q (AF-5), Shift+F10, the Applications key,
  Alt+Enter, Ctrl+Z (AF-4.14), Ctrl+X, Ctrl+C, Ctrl+V; in the address field and Move to folder's field
  (AF-3.3) Alt+Down and Alt+Up (the completions; Down and Up alone are the field's own), Alt+Right (into a completed folder) and Alt+Left (back
  a level), which the field takes before the window's commands, so that Alt+Up and Alt+Down there never move an item
  of a list (the moves of every list, AX-8.18; the window's commands wait while a notice shows); in the address field
  Enter goes to the path typed and Escape puts the folder's path back, selected and said, the focus staying. Enter, Shift+Enter,
  Backspace, Left, Right, Space, Escape, F2, Delete, Ctrl+X, Ctrl+C, Ctrl+V, Ctrl+A, Ctrl+Shift+A, Shift+Space,
  Ctrl+Enter, Ctrl+Q, Ctrl+Space and the Shift arrows act on the entries only while the folder list has the focus
  (in the address field, a notice's field or the rename box they are the field's, Ctrl+Z its undo of the typing);
  Ctrl+Space in the folder list acts on the marked entries when there are any and on the entry in focus otherwise
  (AF-3.9); it is the bundle's mode key, which a list may take for its row's own switch (bundle AX-8.4a), and stays
  the mode key in Move to folder's field and the forms; in the address field it adds or removes the place the text
  names (AF-3.9); in Ctrl+B's list it takes the bookmark in
  hand out, as Delete does there, the list's own key (AF-9.1). Ctrl+B opens the bookmarks from anywhere (AF-9.1);
  Alt+D and F12 put the focus in the address field from anywhere (AF-3.3); Shift+F10 and the Applications key open
  the bar's Context menu from the folder list, on the entry (AF-D13, AX-9.11). Tab and the keys between the field and
  the list, Right and Left, the
  selection's keys, the two menu keys and Escape are the navigator's own commands (`ItemKeys`, `SelectionKeys`; AF-D14);
  `AxFileKeys` names them for this window. The collision test covers the table and lists the keys other windows use
  otherwise (Ctrl+N, F12, Ctrl+C, Ctrl+Shift+C). Ctrl+Enter is the bundle's main action
  (AX-8.10, `BundleKeys.MainAction`), here Preview, as Shift+Enter (AF-5.3),
  while the folder list has the focus, the edge sound elsewhere.
- AF-6.3 The F1 text (`HelpText.Shortcuts`) names them all; `docs/axFile/user-guide.md` is embedded (Help → User
  guide); About is the bundle's (AX-9.9).

### AF-7 Announcements

One UI Automation notification each, on the list that has the focus, or on the notice while one shows (AX-7.3):
"<folder>, <N items>, <entry>" (a change of folder, AF-3.1), "<N of M items, filter text>, <entry>" (AF-3.8), "Created
<name>", "Moved <what> into <name>" (AF-4.13), "Renamed to <name>", "Deleted <name>", "Deleted n items", "Deleted <what> for good", "Deleted <what> for good: it did not go to the Recycle Bin" ("they" for
several), "Deleted n items, m of them for good: …", "Deleted <what>, perhaps for good: the Recycle Bin could not be
read", "<name> is not there any more", "Delete of <what> not asked: …", "Still checking the size of <what>", "Delete
cancelled" (AF-4.3), "Already in this folder" (AF-4.13),
"Undone: <what> deleted for good", "Undone: n items removed, m of them for good", "Undone: <what> removed, perhaps for
good: the Recycle Bin could not be read" (AF-4.14),
"Copied path", "Copied n paths", "Cut <name>", "Copied <name>", "Cut n items", "Copied n items", "Selected",
"Deselected", "Selected, n selected", "Deselected, n selected", "n selected", "None selected" (AF-3.7), "Sorted by
<order>", "Filter cleared" (AF-3.8), "From the next start, axFile starts in the address field", "From the next
start, axFile starts in the list" (Start in, AF-2.1a), "Added to Bookmarks", "Removed from Bookmarks" (AF-3.9), "Top" (This PC,
AF-3.10), "Ejecting <name>" (AF-3.11), "Added <name>", "Removed <name>", "Started <name>" (AF-4.11), "Compressed to
<name>", "Extracted to <name>", "Compressing, please wait", "Extracting, please wait" (AF-4.12), "Pasted <name>",
"Pasted n items", "Pasted n items, m already pasting" (AF-4.5), "Pasting, please wait" (a paste longer than a second), the notice "Checking the size of <what>" (a delete's weighing longer than a second, AF-4.3), "Deleting, please wait", "Moving, please wait" (the same, AF-4.5), "Added n to axMedia's queue", "No sound or
video files here", "No sound or video files to add" (AF-5), "Undone: …", "Not undone: …", "Nothing to undo", "Undo is
still running" (AF-4.14), "No operations yet", "Still running", "Folder not found" (Recent operations, AF-9.3),
"No bookmarks yet: Ctrl+Space on an entry makes it a bookmark" (Ctrl+B with none), "<name>" (a bookmark in Ctrl+B's
list, by an arrow or after typing paused), "No bookmark matches", "<path>" (F8 there, AF-9.1), "<path>" or "Empty"
(Go to folder pressed in the address field, AF-3.3), "<name>, folder, n of m" and "<name>, n of
m" (a completion in a path field), "<folder>", "C:" and "Drives" (Alt+Left back a level there, the folder the text
now ends in, AF-3.3), "Refreshed", "Folder changed, n new", "Folder changed, n removed", "Folder changed, n new, m
removed" (the watch, AF-3.4, said without interrupting), "Not found: <path>", "Failed: <message>", "<name>, <size>,
modified <date>" (F8), "Not found" (find), "Nothing to save here", "Text size n", "Windows text size", "Copied
diagnostics", "<name>, <size>, modified <date>, n selected" (F8 with marks), "Failed: In use by another program: a
terminal or an app runs in it, or the file is open", "Failed: Access denied: a file inside is open in another program,
or Windows protects the place" (AF-4.5); and the guards "No folder" (nothing
listed yet), "No items in this folder" (a command on an empty folder's one item, AF-2.2), "No names contain <text>"
(the same under a filter, AF-3.8), "Not shown: …" (the same on the list's last line, AF-2.2), "Nothing selected"
(a command on an entry and the selection keys refuse with these as every list window refuses, the refused sound
before the words, bundle AX-7.3c), "Choose a drive first" (a folder command at This PC, AF-3.10), "Not a file" (Open with… on a folder), "Not
a zip file" (Extract here, AF-4.12), "Name unchanged" (a rename to the same name), "Nothing to paste" (no files on the
clipboard), "Already in this folder" (a cut entry pasted where it is), "Already pasting" (a cut still on its way,
AF-4.5), "Reads the same as <name>, which is already here" (AF-4.2), "Type a name" and the other reasons of `FileOperations.CheckName`. A new selection is NVDA's own
reading. The earcons: the edge (one short low note falling): a key that moves nothing at either end of a list,
and a typed name no entry starts with (AF-3.6); and the three of the bookmarks, a bell on a bookmark's row and two
bells up or down for one added or taken out (AF-3.9).

### AF-8 Settings, log, status

- AF-8.1 `%APPDATA%\AxKit\axFile.json` (AX-5.3; `FileSettings` on `WindowSettings`): `lastFolder`, `recentFolders`
  (ten), `favorites` (the bookmarks, AF-3.9, under the name of the time they were favorites, so that every file
  written before reads as it is and the rename of 2026-12-20 writes nothing new, `FileSettingsTests`; each by its
  full path, in the order added, which is kept and shown nowhere since the lists are by name; blanks and repeats
  dropped; the folders an older version kept stay as they are, nothing converted), `showHidden` off,
  `showDotFiles` off (AF-2.2), `sortBy` name (`name`, `date` or `size`, AF-3.8), `startIn` list (`list` or
  `addressField`, AF-2.1a; missing or not understood, the list), `programs` (the user's own, each a
  `name` and a `path`, AF-4.11; an entry without either is dropped), and the window base's font, update check and
  window fields. The player's keys an older file may hold (`speed`, `seekSeconds`, `sayEachFile`) are axMedia's
  (`axMedia.json`, with its own defaults) and are ignored here.
- AF-8.1a **The user's own programs are plain data** (bundle AX-5.6, the maintainer's decision of 2026-12-02): a
  program the file names is offered in Open with a custom program under the name the file gives it, whoever wrote
  it, and is started when the user chooses it; the `seal` an earlier version wrote is passed over. `FileSettings`,
  tested in `FileSettingsTests`.
- AF-8.2 The log is `%LOCALAPPDATA%\AxKit\logs\axFile.log`: the start, the exit, the errors of the operations with
  Windows' message; no names of files or folders.

### AF-9 The bookmarks and the history of operations

The window is the address field and the folder list, two stops for Tab and no pane beside them (the maintainer's
word of 2026-12-20, AF-D1); the bookmarks open on demand (AF-9.1), and the history of the operations is behind a
command (AF-D3).

- AF-9.1 **The bookmarks** (the maintainer's words of 2026-12-20: "make favorites into the on demand popup that
  behaves like axopen and axtemplate in that it opens a list that can be traversed with arrows and typing filters
  that list and enter opens it", "yes ctrl+b is good", and for the order, "By name"; AF-D18). **Ctrl+B** (Navigation
  → Bookmarks ▸ → **Bookmarks…**), from anywhere in the window, opens the notice "Bookmarks", the user's own (its
  keys are not held, bundle AX-6.4): a field, "Bookmarks:", named "Type to filter the bookmarks", and under it every
  bookmark, one line each by its name alone, "Music", "notes.txt" (F8 says the full path); a drive's or a share's
  root by its path (`FileSettings.BookmarkLine`, tested); two bookmarks of one name give two lines alike, F8 tells
  them apart. The lines are in order by name, the folder list's natural order (`FileSettings.BookmarksByName`,
  tested; two of one name by their paths). **Typing** keeps the bookmarks whose names hold every word typed, as the
  command palette's field does (bundle AX-10.4, `TextMatch`: case and accents ignored; the names starting with the
  first word first, then those with a word starting with it, then the rest, each group by name), and after a pause
  says the first match, or "No bookmark matches", which is then the list's one line. **Down** and **Up** (and Page
  Down, Page Up, Ctrl+Home, Ctrl+End) move in the list from the field, which keeps the focus, and say the line the
  list rests on, its name and nothing else; past either end the edge earcon and the line again (AX-8.6). The field
  and its list of matches are the palette's own pieces (`AxKitForm.Matches.cs`), the palette's lines kept apart
  (AF-3.12). **Enter** (the notice's Go) closes the notice and shows a folder in the folder list with its first entry
  selected, and a file in its folder with the file selected ("Downloads, 12 items, setup.exe, bookmark"), the focus
  in the folder list before the folder is said (AF-3.1); with nothing matching, "No bookmark matches" and the notice
  stays. Nothing is opened or started: a bookmark is a place. Whether a bookmark is a file is asked on a task, never
  on the window's thread (`FileSettings.FavoritePlace` decides where it goes, tested), after a run through axKit
  Tools has judged the path (MC-7.0). The folder joins the recent list, as a bookmark chosen from the submenu does; a
  bookmark that is gone gives the "Folder not found" notice and its nearest parent (AF-3.5). **Escape** (Close)
  closes the notice and the focus goes back where it was, from the address field to the field with what was typed
  there. After the user's own typing in the field the first match is said after the pause whether the field holds a
  text or not, so that Backspace to an empty field says the first bookmark (2026-12-20: it said nothing then, the
  fault of the shared list of matches, which the command palette has too and which is mended there alike); nothing is
  said as the notice opens. **Delete**, and **Ctrl+Space**, take the bookmark in hand
  out, "Removed from Bookmarks" with the bells going down, the list staying open on the line that took its place;
  the folder or file itself is not touched, its row in the folder list loses its word, and there is no undo (the
  bookmarks are a setting, AF-4.14). **F8** says the bookmark's full path. With no bookmark at all, Ctrl+B opens
  nothing and says, as a key that cannot act is refused (bundle AX-7.3c), "No bookmarks yet: Ctrl+Space on an entry
  makes it a bookmark". The list is filled from the settings without looking at the disk, so that a bookmark on the
  network never holds the window; a second window sees a bookmark added in the first at its next start (the
  settings are the window's, AF-8.1). Navigation → Bookmarks ▸ lists the same places with numbers, by name
  (AF-3.9). Until 2026-12-20 the favorites were a second list on the left of the folder list, always there, with
  Tab between the two, Alt+Up and Alt+Down to arrange them and their own Context line; the order the user arranged is
  still in the settings file and is shown nowhere.
- AF-9.2 **The history of operations.** Every file operation of this window is an entry of its history
  (`ActionLog`, tested), in time order, the last fifty kept and the last twenty undoable, gone with the window: "Renamed
  notes.md to todo.md", "Created temp", "Created New file.txt", "Moved 3 items into bundle", "Copied 3 items", "Moved
  2 items", "Compressed to docs.zip", "Extracted to docs - 2", "Deleted notes.md", "Deleted 2 items". A running
  operation reads what it is doing, "Copying 3 items", "Deleting 2 items", "Compressing, 40 of 120 files" (a few times
  a second at most; a paste through the shell has no count to give), and its line is replaced when it ends; a
  failure, "Failed: <reason>"; an entry that was undone, "Renamed notes.md to todo.md, undone"; one that could not be
  undone when asked, "…, not undone: notes.md has changed". The status bar's left label is the newest entry's line
  (AF-2.3), so that a running zip's count is there with NVDA+End (NVDA+Shift+End in NVDA's laptop layout). Nothing is spoken for an entry (the operation's own
  announcement, AF-7, is what is heard). A change of the selection has no entry (AF-3.7); Cut, Copy, Copy path, Open,
  the hand-overs and the bookmarks change nothing on disk and have none. Ctrl+Z takes back the newest entry that can
  be, one per press, from the folder list (AF-4.14).
- AF-9.3 **Recent operations.** Actions → **Recent operations…** shows the history in a notice "Recent operations"
  with the bundle's list, newest first, each line with its time, "Copied 3 items, 21:04" (a running one "Copying 3
  items, running"); "No operations yet" is said instead before the first. **Enter** (the notice's Choose) goes to where
  the chosen operation left things: the folder list shows the folder and selects the entry it made, renamed or moved
  (the new folder for a move into one, the first entry for a paste; the folder alone for a delete), and takes the
  focus before the folder is said (AF-3.1); once the operation is undone, where the undo put things back; "Still
  running" for a running one, "Folder not found" when the place is gone. **Escape** closes the notice where the focus
  was. The list is what the history held when it opened. An operation is taken back with Ctrl+Z only, newest first;
  there is no undo of one line out of order and no redo.

## 5. Architecture

```
src/AxFile.Core/    class library (net10.0): FolderListing (a folder's entries as records, folders first in natural
                    order, hidden left out; the list's name, the
                    information line, the parent, a typed path, the drives of This PC), FileOperations (the name
                    check, new folder, rename, delete to the Recycle Bin, copy and move into a folder, the last three
                    through SHFileOperationW, the undo checks and inverses, the messages), Operation and
                    OperationKind (one operation with what its undo needs and where it left things), ActionLog and
                    ActionEntry (the history of operations, its states, the limits), RecycleBin (the $I records; the
                    marks on the shown entries are AxKit.Core's Marks, AX-8.16),
                    UserPrograms and UserProgram (the user's own programs; AF-4.11), Archives (a zip from entries, a
                    zip into a new folder, free names; AF-4.12), FileSettings (with the bookmarks), FolderChanges and
                    ChangeBatch (the watch's line, its batching and waiting; AF-3.4); references AxKit.Core
                    (NaturalOrder; the window uses MediaFiles for the hand-over counts)
src/AxFile/         class library (net10.0-windows): AxFileApp (Run, Usage), FileForm (the window, on ItemForm, AF-D14,
                    in eight partial files: the controls, menus, hooks and keys; Browse; Completion (the address
                    field); Bookmarks;
                    Operations; Programs; History; Watch), AxFileKeys,
                    HelpText (F1 text, the embedded guide), Shell (Windows' own ways with an entry: the
                    Open with dialog, the Properties sheet, the shell's context menu through IShellFolder and
                    IContextMenu, Eject, the Recycle Bin's Restore; AF-4.7); references AxFile.Core, AxKit.Core, AxKit.Forms
tests/AxFile.Tests/ FolderListingTests, FileOperationsTests, UndoTests, ArchivesTests, PathCompletionTests, ActionLogTests,
                    FolderChangesTests (the watch's line and its batching, without a window or a disk),
                    UserProgramsTests and FileSettingsTests over temporary folders (the
                    Recycle Bin is not exercised), ActionLogTests, UserProgramsTests, FileSettingsTests
docs/axFile/        this spec, user-guide.md (embedded), nvda-test-plan.md
```

`FileForm` derives from the window base (AX-6.5): the notices, the fonts, the window's place, find in a list and the
update flow are the base's. The folder reads and the operations run on background tasks, the shell's delete on a
single-threaded-apartment thread of its own (AX-7.5). The player seam, the queue and the text rule live in AxMedia.Core
and AxRead.Core; `MediaFiles` and `NaturalOrder` are shared in `AxKit.Core`.

## 6. Design decisions

- **AF-D1 One list, no tree; the address field and the list, two stops always.** A tree view asks a screen reader
  user to track depth and expansion; a list of one folder with Backspace for up is what File Explorer's main pane is,
  and NVDA reads a list box best. The path is the depth, in the address field and the status bar. The maintainer's
  word of 2026-12-20: "keep the address bar as a permanent fixture in axfile and make favorites into the on demand
  popup ... the address bar and the item list is the main stable parts of axfile so there are only two tabs always".
  What changed for a user of the version before: Tab goes between the address field above and the folder list (it
  went to the Favorites list on the left, which is gone); Go to folder (F12, Alt+D) puts the focus in the field, the
  path selected, instead of opening a notice; Enter there goes to the path typed and the focus goes to the list;
  Escape puts the path back and returns to the list. The field is the item window's field above its list (framework
  FW-4.7), so that a second navigator with an address gets the same field, keys and Tab order. A pane that comes and
  goes was refused: two stops, always, are learnt once. Until 2026-12-20 the second control was the Favorites list,
  a list beside the folder list rather than a tab control.
- **AF-D2 Enter is Windows'; playing and reading are other apps'.** The user's direction of 2026-10-22: axFile is
  file operations and management only; playing is axMedia's and viewing axRead's, each an
  app with a tight hand-over; and Enter on a file opens it in the program the user has made its default in Windows,
  exactly as a double click in File Explorer does, the axKit apps registering as programs for their kinds so that they
  can be chosen there (an installer cannot set a default: Windows lets only the user). The costs are known and
  accepted: a second window for the sound, and a Windows setting to make before Enter plays in axMedia. The gains:
  one player for the whole bundle, a viewer with the whole window and the editors' keys, a file manager with one job,
  and a list that mirrors what Explorer does. Shift+Enter is the viewer's own key, since it has no other meaning on a
  file in a list; the hand-overs are one window message (`AppMessage`, AM-D4), nothing on the network.
  Superseded for playing, 2026-12-31, not built: the player joins this window ("In 7").
- **AF-D3 The bookmarks and the history on demand, no pane.** The maintainer's decision of 2026-11-23 was two
  panes, the favorites and the current file tree, and no pane of operations; his word of 2026-12-20 (AF-D1, AF-D18)
  made the favorites the bookmarks, a notice on demand (Ctrl+B, AF-9.1), and left the address field and the list as
  the window. The history has no pane (AF-9.2, AF-9.3): Ctrl+Z takes back the newest operation from the folder list;
  the status bar shows the newest line, a running count included; Actions → Recent operations lists the operations
  newest first in the bundle's notice with a list, where Enter goes to the chosen one's place. A notice was chosen
  over a submenu because a submenu filled as it opens cannot be reached by the automated checks nor read by axKit
  Tools as a list. Of what a pane would give, nothing is missed: undo is in order, newest first, never on one line
  whatever its place; the time is in the line; a running operation's count is in the status bar.
- **AF-D5 Streamlined operations.** New folder, rename, delete and copy the path; cut, copy and paste as files on
  the clipboard in File Explorer's own formats (`CF_HDROP` and the preferred drop effect) so that the two exchange
  them, with the shell doing the copy or the move (a dash and a number on a name already there rather than a
  question, §7); the zip, the move into a folder and Undo. File Explorer stays one menu item away for the rest (Show
  current folder in, File Explorer, and Context, Show in File Explorer).
- **AF-D7 Items are names; details on demand.** "report.pdf, 1.2 MB, 2026-10-18" on every arrow key is noise for a
  user who wants the name; F8 says the rest when asked (AX-7.3).
- **AF-D8 Our own context menu, Windows' behind one item.** The choice: the shell's context menu on every entry,
  or a menu of our own. The shell's menu is built by every installed program's shell extension, loaded into this
  process: a slow or broken one hangs or crashes the window, and its contents and order change with what is
  installed and with Windows updates, under the user's fingers. The window's own entry menu (Context) is fixed, has mnemonics,
  is listed in F1 and is covered by the collision test, so it is the context menu (AF-4.6), and the two things people
  reach for in the shell's menu, Open with and Properties, are items of it (AF-4.7). The whole shell menu stays one
  explicit item away, Windows menu…, for the rest (Send to, an archiver's entries), chosen knowingly.
- **AF-D9 Marks in the items, not the list box's multiple selection.** Select and deselect with Space. A
  multiple-selection list box (`LBS_MULTIPLESEL`) does that natively, but its arrow keys move a caret the
  app has to read and set through messages for everything "current" (Enter, F2, the folder's first entry, find), a
  screen reader may add "not selected" to every unmarked entry, and whether it speaks the toggle at all was not
  known. The marks are kept by the window and written into the items (", selected"), which NVDA reads as part of
  the name, so that the single-selection list the NVDA pass covered stays as it was and the feedback is one
  announcement of the app's own; a sighted helper sees the word.
- **AF-D10 The marks win; three menus name three targets.** The question: the target of a key when some entries
  are marked and the current one is not, without File Explorer's modes. The choices: the
  entry you hear decides (a marked current entry takes the whole selection, an unmarked one itself alone, File
  Explorer's right-click rule, audible on every arrow key since the item says ", selected"); the marks win when there
  are any; the keys on the current entry only, the marks through the menu. The user chose
  to keep the marks winning, and the menus carried the rest: Item is the entry, Selection is the marks (its operations
  said "None selected" rather than fall back), Folder is the folder. Since AF-D16 there is one Context, which acts on
  what the keys act on, the marks winning there too. The decision is recorded so that the first rule
  is not proposed again.
- **AF-D11 Sections as header lines in one list** (retired with the pane of operations, AF-D3). Recent operations is
  one list, newest first, a running operation marked ", running" in its line rather than in a section of its own;
  the changes of the marks are not in it (docs/axKit/framework.md section 9: the selection is the navigator's, the
  same in every app).

- **AF-D12 No tree; the tree's keys on the list, and completion in the address field.** The question: a tree to drive
  through folders and drives, or an AxOpen app with a tree and typing. A tree (always, or as a pane beside the list as
  File Explorer has it) adds a control to lose one's place in, and its one gain of its own, selecting across folders,
  is rare. The flat list takes the tree's Left and Right instead, and typing a path gets completion where a path is
  typed, the address field (Go to folder's notice until 2026-12-20). No separate app: the other windows reach axFile through Show current folder in; if
  an editor wants a quick-open, the completion moves to the shared pieces on its second use. The field's moves by
  level are on Alt with the four arrows (the maintainer's decision of 2026-12-18): "modified arrows, the same
  modifier for all four", "better than ever having plain arrows edit text", since Left and Right read a field letter
  by letter. Alt is AX-8.18 rule 4's modifier for what you are on and its choices, as axTerminal's recent commands
  are Alt+Down in its command field; Ctrl+Left and Ctrl+Right stay Windows' word keys. Alt+Down and Alt+Up complete,
  Alt+Right goes into a completed folder, Alt+Left goes back a level in the text; plain Right no longer goes into a
  folder, and plain Down and Up still completed for a week ("leave them for now and we can check
  back in a week"); the trial ended on 2026-12-20 with "remove plain up and down in that field, but keep alt+up and
  down", in both path fields. In Move to folder's field the Alt chords are taken in the field's own key event, after the window
  has passed over them (its commands wait while a notice shows), and Alt's release opens no menu while a notice shows
  (the window base swallows the menu key's `SC_KEYMENU` then); in the address field they are the window's commands
  for the field (`InAddress`), registered before the item window's, so that the list's moves on Alt+Up and Alt+Down
  never run from it. Move to folder's field opens holding the folder shown with a backslash at its end, so that an
  empty field is the drives and the first Down still lists the folders here: the coordinator's decision of
  2026-12-18, for the maintainer's ear.

- **AF-D13 One Item menu, opened by every way.** A list's own context menu (Shift+F10, the Applications key, a right click) never reads its first item the first time it opens (observed 2026-10-23), whether shown from code, with its first item selected, with a Down posted into it, or through the list's own WM_CONTEXTMENU (which leaves nothing selected), while Alt and the menu's letter read the bar's menu every time. At the user's word the three ways open the bar's Context menu (AX-9.11, Alt+C): the window posts SC_KEYMENU and then the letter C, as Alt and C typed, once Shift, F10 and the Applications key are up (with them down F10 closes the menu and the letter is Shift with the letter, a beep).

- **AF-D14 The window is the bundle's navigator** (the maintainer's decision of 2026-11-22, docs/axKit/framework.md
  FW-4.8: every app on one of a few window types, axFile on the item navigator). `FileForm` derives from `ItemForm`:
  a folder is a level and each
  shown entry a row (a folder a list, a file an item, the row's key its path); the folder list is the navigator and
  the address field its field above the list (`AddressName`, framework FW-4.7; the Favorites list was its second
  pane until 2026-12-20); the list, the field, the status bar, the marks of the selection (AX-8.16), Tab and the
  focus keys between the field and the list, Right and Left, the Context keys and Escape are the navigator's. What
  the navigator brings is named where it applies: the status bar ends with how many entries are selected (AF-2.3),
  and Context on a line that is no entry holds that line's words (AF-4.6). Enter, Backspace, F2, Delete, find,
  refresh and undo are axFile's own commands, each on the navigator's condition for its place, with their own
  words, order and marks (opening a file, a rename and a delete are acts a run through axKit Tools asks about first,
  where the navigator's own Open and Rename are not); the rename box and its steps are the navigator's, axFile
  saying how much of the name is selected, which names it refuses, and renaming (AF-4.2). The folder is still read
  on a background task and shown when the read is in (`EntryRefused` starts the read and the level stays until
  then).

- **AF-D15 Ctrl+D on the entry in focus; files too; the word in the row** (the maintainer's asks of 2026-12-18:
  "axfile favorites should have an earcon and the keyword favorite appended to the spoken output of the file or
  folder name in the tree", and "axfile add to favorite should act on the item that has focus rather than the folder
  in which we are working"). What changed for a user of the version before: Ctrl+D no longer pins the folder shown;
  it pins the entry the selection is on, a folder, a file or a drive, and to pin the folder shown you go up a level
  (Backspace) and press it on the folder's entry. A favorite may be a file; the favorites kept before, all folders,
  stay as they were. Enter on a file's favorite shows the file in its folder and opens nothing (a first draft, for his
  ear). A favorite's row says "favorite" after its name. In the Favorites list Ctrl+D, which pinned the folder shown
  there too, now takes the line out, as Delete. The earcon came on 2026-12-19, when he had chosen it by ear, with a
  pair for adding and removing that he asked for that day (AF-3.9).

- **AF-D16 One Context that acts on what the keys act on; Ctrl+D on the marked entries; the favorites command in
  Context** (the maintainer's asks of 2026-12-19: "i think the add to favoeites should be in the contect menu not
  navigation", "axfile favorite should be able to work on a selection as well as a single item", and for all menus:
  "simple and consistent and match standard expectations when reasonable and not use deep nesting"; then, on whether
  the Selection submenu should become a menu of the bar: "ugh should we just keep a single context menu and have it
  selectively gray out items that are only for single item selection and multi item selections?", his choice being
  one Context menu). What changed for a user of the version before: Context has no Selection submenu. While entries
  are marked Context acts on them, as the keys do: its first line says "3 selected entries", Copy path is named Copy
  paths, and the commands for one entry alone are there and unavailable (bundle AX-8.16, AX-9.11; AF-3.7). Select or
  deselect this entry and Select to here moved from the submenu to the end of Context; Select all and Deselect all
  stay in Actions. Ctrl+D acts on the marked entries when there are any, as Copy does: those that are no favorite yet
  are added, "Added 3 to Favorites", and when all are favorites already they are taken out, "Removed 3 from
  Favorites", the marks staying (AF-3.9). Its item, Add to or remove from Favorites, left Navigation, Favorites, which
  keeps the favorites to go to, for the entry's Context, by the same rule. Add to axMedia's queue is marked act, the
  stricter of the two marks it had (open in Context, act in the submenu). No key changed.

- **AF-D17 Ctrl+Space for the favorites; Alt+D for Go to folder** (the maintainer's decisions of 2026-12-19:
  "ctrl+space should be the add and remove from favorites key since space selects and ctrl+space would favorite",
  and "the standard alt+d to jump into the address bar and speak the full path"). What changed for a user of the
  version before: Add to or remove from Favorites is Ctrl+Space in the folder list and the Favorites list, where it
  was Ctrl+D, which does nothing in axFile now (AF-3.9). Ctrl+Space is the bundle's mode key; a list has no mode, so
  the bundle lets a list take it for a toggle of the row's own (bundle AX-8.4a), and in Go to folder's and Move to
  folder's field it is the mode key still. Alt+D opens Go to folder from either list, a second key of the command
  beside F12, its notice and its words unchanged (AF-3.3); no menu of the bar has D for its letter.

- **AF-D18 The favorites are the bookmarks, on demand, by name** (the maintainer's words of 2026-12-20: "make
  favorites into the on demand popup that behaves like axopen and axtemplate in that it opens a list that can be
  traversed with arrows and typing filters that list and enter opens it"; "yes ctrl+b is good and you can rename
  favorites to bookmarks"; the order, "By name"). What changed for a user of the version before: the word is
  "bookmark" wherever it is heard or read ("Music, folder, bookmark", after the type since 2026-12-21, AF-3.9; "Added
  to Bookmarks"; Navigation → Bookmarks ▸);
  Ctrl+B opens the bookmarks as a field with the list under it, typing filtering it as the command palette does,
  Enter going to one and Escape closing it (AF-9.1); the list and the submenu are by name, and Alt+Up and Alt+Down
  no longer arrange them (the order arranged stays in the settings file and nothing new is written for it). Ctrl+Space
  in the folder list is unchanged. **The names kept**, so that nothing stored changes: the settings member
  `favorites` (AF-8.1, `FileSettingsTests`: a file of favorites reads as the bookmarks, and a change writes the same
  member); the user's sound files of the former names, `favorite.wav`, `favorite-added.wav` and
  `favorite-removed.wav`, read where `bookmark.wav`, `bookmark-added.wav` or `bookmark-removed.wav` is not there
  (`CustomSounds.FormerNames`, `CustomSoundsTests`); and the kinds of event, `landed-on-favorite`, `favorite-added`
  and `favorite-removed`, whose ids are named in the families file, the sounds page and the tests, and which no user
  hears or reads by their ids (docs/axKit/events.md gives no rule that makes a rename cheap): their words for people
  say bookmark. **Navigation → Bookmarks ▸** keeps the places by number, with Bookmarks… (Ctrl+B) first, so that the
  menu shows the key where bookmarks are looked for and the places stay one arrow away in the menu as before.
  **Ctrl+B's field and its list** are the command palette's own pieces, moved into one (`AxKitForm.Matches.cs`,
  bundle M3), the palette's behaviour unchanged; the bookmarks never join the palette's entries (AF-3.12).

AF-D4 (the volume) and AF-D6 (the queue fixed at Enter) went to axMedia with the player (AM-D6, AM-D2).

## 7. Open questions

- A question on a name collision when pasting (replace, keep both, skip), where axFile now adds a dash and a number
  (AF-4.8); a paste of many items that names them.
- Shift+Delete, a permanent delete, after its own question.
- A "media only" filter of the list (the name filter and the sort orders are AF-3.8).
- Keeping the history of operations for the next start of the window on the same folder.
- A key for Recent operations (it has none); the bookmarks of one window following a bookmark added in another
  without a restart.
- A kind of event, and its sound, for a jump of a level in the address field (Alt+Right, Alt+Left): his ear's to
  choose; none is built (AF-3.3).

## 8. Status

Built: everything sections 4 to 6 describe. What every NVDA pass found is `docs/axKit/nvda-test-record.md`; what is
owed a hearing is what `tools\owed.ps1` prints. Owed: the address field and the bookmarks of 2026-12-20 (AF-2.1,
AF-3.3, AF-9.1) and Recent operations (AF-9, the test plan's section 6), not yet checked with NVDA; the round of
2026-12-21 (the start in the list, AF-2.1; the keys over the list, AF-3.3; the word after the type, AF-3.9): the
test plan's steps 1.1a, 1.7a and 6.2;
Start in of 2026-12-22 (AF-2.1a): the test plan's step 1.1b.

**Decided and not built** (the maintainer, 2026-12-24 and 2026-12-25; `docs/axKit/plan.md`, phase 3, layers a
and b, and "The sittings before layer a, held 2026-12-25"). Nothing above changes until it is built.

1. In layer a the menus of every window are gone through with him, axFile's first, as the model (his sitting of
   2026-12-24): the keys that only move or select are gathered in a submenu "Move and select" at the end of
   Navigation, so that the selection pair leaves Context; Find and Up one level join the navigators' menus;
   Context keeps its two axKit submenus and gains Send to. Alt+D stays as it is, and no File or Data menu joins
   the bar (his answer of the night of 2026-12-25).
2. The address field and the folder list (AF-2.1, AF-3.3) become one shared component of
   `AxKit.Forms`, the place picker (his idea and his yes of the night of 2026-12-25), which is the field with a list
   under it of `docs/axKit/pieces.md`: used in every New form, and in every Open and Save as. In this window the
   address field stays above the list ("In 7"). It takes the place of Windows' folder and file
   pickers in every window, at his word when it is built.
3. A program added to Open with (AF-4.11) is a kept command line (bundle SPEC.md AX-11.21): changed only by his
   own hands, its first start his hands' alone, the yes kept in axSettings' encrypted record of agreements.
4. Moved out of 6 on 2026-12-25: every app's setting of where its window starts, with Start in (AF-2.1a) as the
   model. axFile keeps its own.
5. In the list a database, plain or encrypted, is one file, and Enter on it opens the app its extension belongs to
   (the maintainer, 2026-12-31; bundle SPEC.md AX-11.25).
6. The player in the folder list, and zip and unzip moved to axZip, both of 2026-12-31, are "In 7" above.
