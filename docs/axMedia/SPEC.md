# axMedia — Specification

axMedia is an app of the axKit bundle (`docs/axKit/SPEC.md`): a player for sound and video files with one queue, for a
blind developer who uses the NVDA screen reader. What NVDA was heard to say is recorded in
`docs/axKit/nvda-test-record.md`. axFile is file operations and management only (`docs/axFile/SPEC.md` AF-5);
playing is this app's and viewing axRead's (`docs/axRead/SPEC.md`), each with a tight hand-over (AM-D1). The
document is kept in step with the code (a behaviour change updates it in the same commit).
Requirements are numbered `AM-n.m` and decisions `AM-Dn`; the bundle's rules, AX-7 (accessibility), AX-8 (keys) and
AX-9 (the Window, axKit and Help menus), are cited by number and not repeated. In axMedia's code and documents, "SPEC.md" means this
file.

## 1. Summary

One queue in one window: a list of the files to play, in order, the one playing marked, named with its count. Enter
plays the file under the selection and the rest follow; the transport keys pause, seek, skip, change the speed and say
the position on demand; the keyboard's own keys set the volume; what plays is in the status bar and the title. The
window is reached from axFile (Enter on a sound or video file once axMedia is the user's default program for it,
Play folder, Add to queue, Open with axKit apps), from File Explorer (Open with axKit on a media file, or as the default
program), from the Start menu, the Window menu and the command line. A start with files while an axMedia window is
open hands them to that window rather than opening another (AM-1.2). A video's picture is drawn in an area at the
top of the window. It works entirely offline (bundle G6).

## In 7

Decided 2026-12-31, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: the player inside axFile, at layer e of phase 3, in release 6. The folder list plays, and the folder is the
  playlist (`docs/axFile/SPEC.md`, "In 7"). axMedia's own list, its queue and its window go.
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): nothing but settings.
- **Leaves it**: nothing.
- **The hold** (rule 6): it reads a file to play it and holds none.

## 2. Goals and non-goals

- **G1 One list, native.** A list box NVDA reads item by item, a status bar, the bundle's notices (AX-7.1).
- **G2 The queue is the thing.** A folder of files in order is a playlist; so is what was added from anywhere. The
  queue is fixed when play starts and the user is free to roam elsewhere (AM-D2).
- **G3 One player.** axFile and the others hand files to the axMedia window that is open; a second window is a
  deliberate act (the axKit menu's Apps, or its key).
- **G4 Streamlined.** The transport, the speed, the position, and no more; the rest waits (§9).
- **G5 Nothing spoken unprompted** (AX-7.3) but two things the user asked for by playing the queue: the name of the
  next file when the player moves on (a setting, AM-4.3), and "End of queue" with the done chime when it ends (AM-3.3).
- **Non-goals.** Tags (ID3), album art, an equalizer, shuffle and repeat, streaming addresses, a library or a
  search, playlist files (§9), a picture beyond a plain area, a preview or a viewer
  of anything that is not sound or video (another app's, when one exists).

## 3. Scenarios

1. In axFile on a folder of chapters, with axMedia the default program for `.mp3` in Windows' settings, Enter on
   `03 Chapter 3.mp3`: axMedia opens with the folder's media files as the queue, the third playing, the window in
   front: NVDA reads "03 Chapter 3.mp3, axMedia, <full path> (axKit Tools: none) window", then "Queue, 12 items, 03 Chapter 3.mp3 (playing), 3 of
   12". Ctrl+Enter: "Paused at 12:40". Ctrl+Enter: "Playing". Ctrl+Left: "12:25". Ctrl+U: "Speed 1.25". F7:
   "Playing 03 Chapter 3.mp3, 12:52 of 45:30, speed 1.25". Without that default, Enter opens the file in whatever
   plays it on the machine, and Context → Open with axKit apps → axMedia does the same as above.
2. The chapter ends: "Playing 04 Chapter 4.mp3" and the next plays; the window can be left in the background, Alt+Tab
   or the Window menu brings the keys back.
3. Back in axFile, Space on two folders and Ctrl+Shift+Q: "Added 24 to axMedia's queue"; the sound goes on and the
   focus stays in axFile.
4. Start menu, "axKit axMedia": the window opens with "Queue is empty"; Ctrl+O, pick three files: "Added 3", the first
   selected; Enter: "Playing <name>". Ctrl+Shift+O on a folder: its media files are appended.
5. In File Explorer, right-click an `.mp3`, Open with axKit, axMedia: the file plays with its folder's media files
   after it.
6. Enter on a video file: "Playing <name>", the picture appears at the top of the window; Ctrl+Enter pauses it.
7. A file Windows cannot decode: "Cannot play clip.ogg: this kind of file is not supported" and the next plays.

## 4. Functional requirements

### AM-1 Launch and the hand-over

- AM-1.1 `AxKit.exe media [<file or folder>...] [--add] [--new]`: a file is played with its folder's other media files
  after it, in name order (AM-3.2); a folder's media files are played from the first; several paths are appended in
  that order and the first plays; with `--add` the paths are appended and nothing starts; no path opens the window
  with an empty queue (§9 for the last queue). Start menu entry `axKit axMedia`, console command `axMedia`, File
  Explorer's Open with axKit ▸ axMedia on files of the media kinds (AM-4.1) and axMedia under Windows' own Open with for
  them (type name "Media file (axMedia)"), so that the user can make it the default program for a kind in Windows'
  settings (the installer cannot; the guide says how), the axKit menu's Apps (AX-9). A media file alone on the
  command line (`AxKit song.mp3`) starts axMedia (AX-1.2).
- AM-1.2 **One player.** A start with paths, from axFile, from File Explorer (a double click once axMedia is the
  default, or Open with axKit) or from the command line, hands them to the axMedia window that is open, the most
  recent by Z order when there are several, and ends; it opens a window of its own only when there is none, or with
  `--new` (the axKit menu's Apps passes it). A play brings the window to the front, since the user chose to
  open the file in its app; an add leaves the focus where it is, and axFile says "Added 24 to axMedia's queue"
  (AM-D3). axFile does nothing special: it starts the app on the paths, with `--add` for Add to queue; Enter on a
  media file is Windows' default program, axMedia when the user has chosen it (`docs/axFile/SPEC.md` section 9).
- AM-1.3 **The hand-over** between the starting process and the open window is one window message, `WM_COPYDATA`,
  to the axMedia window found by its title's ending through the same window list the Window menu reads
  (`AxKit.Core/AxKitWindows`), carrying a verb (`play`, `add`; axRead's `open`, axOpen's `show`) and the paths, one
  per line, the word `for-tool` after the verb of a play, an add or an open when the starting process is a window a
  run through axKit Tools started (a message without it, an older version's too, is the user's own; no other verb
  carries it); the window answers 1 once it has taken the message, and the starting process, which waits up to five
  seconds for the answer, ends on it (AM-D4). The sending and the receiving are
  one shared piece, `AxKit.Forms/AppMessage`, which axRead uses the same way. Nothing listens on the network (G6).
  Hand-overs that arrive while one is being applied wait in a queue and apply in the order they came, one at a time.
- AM-1.4 Ways out: Show current file in ▸ File Explorer (no key: the playing file, or the file under the selection,
  selected in File Explorer; "File missing" when it is gone, bundle AX-9.10), axChatCloud and axTerminal (in its folder) and axFile
  (the same file selected in its folder, a new axFile window; `docs/axFile/SPEC.md` AF-1.1), the bundle's one submenu
  (AX-9.10). The axKit menu (AX-9).

### AM-2 The window

- AM-2.1 One list, "Queue", named with its count ("Queue, 12 items"; "Queue is empty" as its one item when empty,
  AX-9.5): the files in order as "03 Chapter 3.mp3", the one playing or paused marked "03 Chapter 3.mp3 (playing)".
  The Up and Down arrow keys, Home, End, Page Up and Page Down and a typed letter are the list's own; nothing is
  spoken on them (AX-7.3). The window is a navigator, the bundle's item window (`docs/axKit/framework.md` FW-4.9):
  the queue is its one level, the files its rows, and it has no
  second pane. So the list, its selection (AM-3.5), find, the Context menu and the keys of a navigator are the
  shared ones: Right, Left and Backspace, which go into a list and up a level in other navigators, play the edge
  sound here, where there is neither; F2, Ctrl+Z, F5 and Ctrl+Shift+N, a navigator's rename, undo, refresh and new
  list, are no keys of this window, since a queue has no use for them.
- AM-2.2 The status bar: on the left the state, the file and the time while something plays, "Playing 03 Chapter
  3.mp3 12:40 / 45:30", moving every second; on the right the place and the speed, "3 of 12, speed 1.25"; both empty
  otherwise. While files are selected the left part ends in how many, ", 3 selected" (AX-8.16; "3 selected" alone
  while nothing plays). The labels have no accessible name and no spring (`AxKit.Forms/StatusLayout`).
- AM-2.3 The title: "<name>, axMedia, <full path>" while a file plays or is paused (and for a start on one file before it plays), "axMedia" otherwise (bundle AX-9.6, the maintainer's word of 2026-11-26); the Window menu names the
  window by it (AX-9).
- AM-2.4 A video's picture is drawn in an area at the top of the window (not focusable; never a window of its own,
  AX-7.2), two fifths of the height while a video plays or is paused, hidden otherwise; its sound goes the same way.
  The area is black, the colour of a video surface everywhere, so that a picture's letterbox is not the window's
  colour: the one colour an app sets (AX-7.7).

### AM-3 The queue

- AM-3.1 **In the list:** Enter plays the file under the selection ("Playing <name>"); Delete takes it out ("Removed
  <name>"; the one playing goes on to the next, or stops at the end); F8 says the file's place, "03 Chapter
  3.mp3, 3 of 12", with the position while it is the one playing ("…, playing, 12:52 of 45:30"); Ctrl+F finds by name
  (the bundle's find, AX-8.2). Session → Clear queue empties it and stops, "Queue cleared". The queue has no undo, so
  an AI assistant's run of Clear queue or of Context, Remove through axKit Tools asks the user first (bundle
  `docs/axKit/mcp.md` MC-7.0); Clear queue empties the whole queue wherever the selection is, so its question names
  no file and its Yes is not refused because the selection moved (MC-7.3).
- AM-3.2 **Adding:** Session → Add files… (Ctrl+O), the Windows file picker on the media kinds, several at once,
  appended in the picker's order, "Added 3"; Session → Add folder… (Ctrl+Shift+O), the Windows folder picker, the
  folder's media files appended in name order, hidden ones left out, "Added 12", "No sound or video files in
  <folder>" when none; Session → Open recent ▸, the last ten files and folders added by command or handed over as
  one path (a start, a play or an add from axFile), "1. name (path)" (AX-9.5), one chosen appended again; never the
  path of a start for a run through axKit Tools (`axkit_open`), this window's own or one handed over (the message's
  mark, AM-1.3), since the user's own hands did not name it, and Recently closed does not name a file so queued when
  the window closes on it, until the user queues it himself (bundle docs/axKit/mcp.md MC-7.0). A start
  with paths (AM-1.2): a file replaces the queue with its folder's media files from that file
  (AM-D2) and plays; a folder replaces it with the folder's from the first; `--add` appends the paths, a folder as
  its media files. Nothing starts playing on an add when nothing was playing.
- AM-3.3 When a file ends the next plays, to the end of the queue: "End of queue" with the done chime (the shared
  `Sounds`). Files already played stay in the queue until it is cleared or they are removed.
- AM-3.4 The queue is the window's: closing the window drops it (§9 for keeping it).
- AM-3.5 **Selecting files** (the bundle's selection, AX-8.16, which states the keys and the words; the maintainer's
  decision, AM-D7). **Space** selects the file you are on, or
  deselects it again, its line then ending in ", selected" ("beta.wav, selected"; the one playing, "alpha.wav
  (playing), selected"); **Shift+Down, Shift+Up, Shift+Home, Shift+End** select as they move; **Shift+Space** from
  the nearest selected file to here; **Ctrl+A** every file (Actions, Select all); **Ctrl+Shift+A**, and **Escape**
  while any is selected, none. Context acts on what the keys act on (bundle AX-8.16, the maintainer's word of
  2026-12-19): with files selected its first line says how many, "3 selected files", and Play and Information, which
  are about the file you are on, are unavailable. With files selected, **Delete** takes them all out of the queue, whatever file
  you are on, "Removed 3 files"; when the file playing is among them the next file left plays, or the sound stops
  at the end. With nothing selected Delete takes out the file you are on. Enter, F8 and the ways
  out stay on the file you are on; F8 adds ", n selected" while any are. A new queue (a play that replaces
  it, Clear queue) starts with none selected; files added keep what was selected. A file queued twice is two
  rows, each selected by itself. On the empty queue's line the keys say that line. The window's part is
  `MediaForm`'s `Selection`, the bundle's `ListSelection`; the script is `tests/scripts/axMedia/07-selection.txt`.
- AM-3.6 **Filter and sort** (the navigator's, bundle AX-8.17). Options → **Filter…** shows only the files whose name contains a text; a row under the filter is still its own file of the queue, so Enter plays that file and F8 says its place in the whole queue, and Ctrl+Delete in the queue clears the filter. Options → **Sort by ▸ Name** reorders the queue itself (the maintainer's choice of 2026-11-22: a list shown in another order than it plays in would mislead), in Windows' natural order; the file playing stays the one playing, at its new place, and what plays next is what follows it there; files added later take their place by name. **The order added** puts the queue back in the order the files came. The choice is kept for the window, not saved (`PlayQueue.OrderBy`, tested).
- AM-3.7 **Moving a file in the queue** (the maintainer's decision of 2026-11-30, AM-D8; the moves of every list,
  bundle AX-8.18): in the order added,
  the queue's order is the user's own: Alt+Up and Alt+Down move the file you are on one place, Alt+Page Up and
  Alt+Page Down to the top or the bottom, "Moved up: alpha.wav, 1 of 2", the file staying selected; the files then
  play in that order, the one playing still the one playing, and The order added is this order from then on
  (`PlayQueue.Reorder`, tested). Sorted by name: "This list is sorted by name; its order cannot be changed". The queue
  has no sections, so Alt+Shift with the arrows says "This list has no sections". No undo, as for the queue's other
  changes.

### AM-4 Playing

- AM-4.1 **Media files**, by extension (`MediaFiles.Extensions`, tested): sound `.mp3`, `.wav`, `.wma`, `.m4a`,
  `.m4b`, `.aac`, `.flac`, `.ogg`, `.opus`, `.aiff`; video `.mp4`, `.m4v`, `.mov`, `.avi`, `.wmv`, `.mkv`, `.webm`.
  Whether Windows plays one depends on its decoders (the Store's extensions for some); a file that cannot be opened
  says "Cannot play <name>: <reason>" and the player moves to the next.
- AM-4.2 **Engine**: Windows' own media stack through one P/Invoke seam, `MediaPlayer` in `AxMedia.Core`, no package
  (B-10): Media Foundation through MFPlay (AM-D5). The file is opened synchronously, so that one that cannot be opened
  says so at once; playing starts when the engine reports the item set; its events come back on the window's thread.
  A rate other than 1 keeps the pitch. A rate the engine refuses: "Speed n is not supported here", and the speed
  stays: the rate is kept only once the engine has accepted it, and a rate accepted for one file and refused by the
  next falls back to 1 for that file, which the status bar and F7 show, since they read the player's rate. An
  event of a file replaced before it was set (two plays in quick succession) is told from the new file's by the item
  it names, and left alone, so that the old file's failure never skips the new one. A Windows without the media components (an N edition without the Media Feature Pack has no `mfplay.dll`)
  gives "Cannot play <name>: the media player could not be created: Windows' media components are missing…", not a
  crash.
- AM-4.3 **Keys**, from anywhere in the window: **Ctrl+Enter**, the bundle's main action key, plays, pauses or resumes (AM-D7): with nothing playing it plays the file you are on, "Playing <name>", and "Queue is empty" with nothing queued; otherwise it pauses or resumes
  ("Paused at 12:40" / "Playing"); **Ctrl+Right** and **Ctrl+Left** move 15 seconds forward or back (`seekSeconds`),
  saying the position reached, "12:25", the file's end at most; **Ctrl+Shift+Right** and **Ctrl+Shift+Left** the next and the previous file ("Playing <name>"; "First
  file" and "End of queue" at the ends); **Ctrl+U** and **Ctrl+Shift+U** faster and slower by 0.25 (AM-D8)
  between 0.5 and 3 ("Speed 1.25"), Play → Normal speed back to 1, the speed kept in the settings for the next file
  and the next window (a kept setting, so Faster, Slower and Normal speed are never run through axKit Tools, bundle
  `docs/axKit/mcp.md` MC-7.0); **F12** Go to time…, the notice with the field "Time" (`12:40`, `1:02:10`, or `750` for
  seconds), the position reached, "12:40", when done; **F7** What is playing: "Playing <name>, 12:52 of 45:30, speed 1.25", "Paused …"
  or "Nothing playing". "Say each file as it starts" (`sayEachFile`, default on; Options) is the one
  unprompted announcement (G5). The volume is Windows' own (AM-D6). Stop as a command is not offered: Ctrl+Enter pauses,
  Clear queue stops.
- AM-4.4 Closing the window stops the player.
- AM-4.5 The time format is `m:ss` under an hour and `h:mm:ss` over (`MediaFiles.FormatTime`, tested).

### AM-5 Menus, keys, texts

- AM-5.1 Menus (AX-9.1, the bundle's eight): **Session (S):** New window Ctrl+N | Add files… Ctrl+O |
  Add folder… Ctrl+Shift+O (named Add, since they add to the queue; Open folder is axFile's, for a folder opened in
  its list, docs/axKit/command-exceptions.json) | Open recent ▸ | ─ | Clear queue | ─ | Show current file in ▸ (File Explorer |
  axChatCloud | axTerminal | axFile) | ─ | Exit Alt+F4. **Actions (A):** Play, pause or resume Ctrl+Enter | Forward 15
  seconds Ctrl+Right | Back 15 seconds Ctrl+Left | ─ | Faster Ctrl+U | Slower Ctrl+Shift+U | Normal
  speed | ─ | What is playing F7. **Navigation (N):** Next file Ctrl+Shift+Right | Previous file Ctrl+Shift+Left |
  Go to time… F12. **Context (C)**, the file selected (AX-9.11; Shift+F10, the Applications key and a right click in
  the queue): Play Enter | Remove Delete | Information F8 | ─ | Select or deselect Space | Select to here Shift+Space;
  with files selected, the line "n selected files" first and Play and Information unavailable (AM-3.5); one
  item, "Queue is empty", the empty line's words, while it is empty. **Options
  (O):** Say each file as it starts ✓ | Text ▸ | Developer ▸ (Open settings
  file) | ─ | the settings of all of axKit (AX-9.1). **Window (W)**, **axKit (K)** (AX-9.1). **Help (H):** Command palette… F1 | Keyboard shortcuts | User guide | ─ | Media resources ▸ (Formats Windows plays, Microsoft's
  page on Media Foundation; Free codecs in the Microsoft Store, a Store search for media extensions; each in the
  browser). Every item has a mnemonic (AX-7.4).
- AM-5.2 Keys (AX-8). Bundle-wide: F1 and Ctrl+Comma, the command palette with the keys, the control keys (one control, so they stay in the list), Ctrl+F, F3, Shift+F3,
  Ctrl+S ("Nothing to save here"), Ctrl+Plus, Ctrl+Minus, Alt+F4. Window-specific (`AxMediaKeys`): Enter, Delete,
  Space and the other selection keys, and Shift+F10 in the list (AM-3.5), which are the navigator's keys
  (`ItemKeys`, `SelectionKeys`), named in the table by what they do in a queue, Ctrl+Shift+Up and Ctrl+Shift+Down between sections among them (bundle AX-8.19; the queue has
  none, so they play the edge sound) and Ctrl+Delete, clear the filter, and the moves of every list (AM-3.7);
  Ctrl+Enter, F8, Ctrl+O, Ctrl+Shift+O, Ctrl+N (New window, AX-9), Ctrl+Right, Ctrl+Left,
  Ctrl+Shift+Right, Ctrl+Shift+Left, F12, Ctrl+U, Ctrl+Shift+U from anywhere in the window, with the bundle's F7 What is
  playing (in a notice's field they are the field's own, AX-7.2). The collision test covers the table.
- AM-5.3 The F1 text (`HelpText.Shortcuts`) names them all; `docs/axMedia/user-guide.md` is embedded (Help → User
  guide); About is the bundle's (AX-9.9).

### AM-6 Announcements

One UI Automation notification each, on the list, or on the notice while one shows (AX-7.3): "Playing <name>",
"Paused at m:ss", "Playing" (resumed), "m:ss" after a seek or Go to time, "Speed n", "Speed n is not supported here",
"First file", "End of queue", "Nothing playing", "Playing <name>, m:ss of m:ss, speed n", "Paused <name>, …", "Cannot
play <name>: <reason>", "Removed <name>", "Queue cleared", "Added n", "No sound or video files in <folder>" (a folder
opened or handed over; "… in <file>" for one file that is none, "… in n paths" for several), "No sound or video files
to add" (a recent file that is gone), "<name>, n of m", "<name>, n of m, playing, m:ss of m:ss" and "…, paused, m:ss of
m:ss" (F8), "Queue is empty" (a command on the empty line, Space and Ctrl+Enter there among them: a refusal of the list
window, the refused sound before the words, bundle AX-7.3c; with a filter nothing passes, the filter's line),
"Not a time", "Not found" (find), "Nothing to save
here", "Text size n", "Windows text size", "Copied diagnostics". In axFile: "Added n to axMedia's queue", "No sound or
video files to add", "No sound or video files here"
(`docs/axFile/SPEC.md`). A new selection is NVDA's own reading.

### AM-7 Settings, log, errors

- AM-7.1 `%APPDATA%\AxKit\axMedia.json` (AX-5.3; `MediaSettings` on `WindowSettings`): `speed` 1, `seekSeconds` 15,
  `sayEachFile` on, `recent` (the last ten files and folders added by command or handed over), and the window base's font, update
  check and window fields. axFile's `speed`, `seekSeconds` and `sayEachFile` are not carried over: the defaults are
  theirs.
- AM-7.2 The log is `%LOCALAPPDATA%\AxKit\logs\axMedia.log`: the start, the exit, the player's errors with Windows'
  message; no names of files.
- AM-7.3 Errors are one announcement when the reason is one line ("Cannot play …") and a notice otherwise (AX-7.2);
  a crash is the bundle's report (AX-1.7).

## 5. User interface

The menu bar; the video area at the top while a video plays; the queue list filling the window; the status bar. The
notices (Go to time, Keyboard shortcuts, User guide, About, the update notice) are the bundle's overlay in place of
the list (AX-7.2). The window has the accessible role Window, so that NVDA names it on opening (AX-7.1).

## 6. Architecture

```
src/AxMedia.Core/   class library (net10.0): MediaPlayer (MFPlay through P/Invoke: open, play, pause, position,
                    length, speed, the started, ended and failed events, a window handle for video), PlayQueue (the
                    paths, the index playing, Set, Add, Remove, MoveOn, the lines), MediaFolder (a
                    folder's media files in name order, hidden ones left out), MediaSettings; references AxKit.Core
src/AxMedia/        class library (net10.0-windows): AxMediaApp (Run, Usage), MediaForm (the window, on ItemForm, the
                    bundle's navigator: the queue as its one level, the video area, the status bar and its clock, the menus, the keys, the player's
                    events, the hand-over received through AppMessage), AxMediaKeys, HelpText; references AxMedia.Core, AxKit.Core,
                    AxKit.Forms
tests/AxMedia.Tests/ PlayQueueTests, MediaFolderTests over a temporary folder, MediaSettingsTests, the
                    player's reason texts (MediaPlayerTests); the player itself is checked by ear
docs/axMedia/       this spec, user-guide.md (embedded), nvda-test-plan.md
```

Shared (AX-6.3): `MediaFiles` (the extensions, `IsMedia`, the time format and the typed time, the speed steps) and
`NaturalOrder` are in `AxKit.Core`, since axFile asks which entries are media (Enter, Add to queue) and axMedia
orders a folder's files as axFile does; a folder's media files are `MediaFolder` in AxMedia.Core. In `AxKit.Forms`:
`AppMessage`, the `WM_COPYDATA` hand-over (AM-1.3), sent by a second axMedia process and received by `MediaForm`. The player is driven from the UI thread and its
events are posted back to it (AX-7.5).

## 7. Design decisions

- **AM-D1 A separate app after all.** A player in axFile would have a folder's files as a playlist, the list
  already there. The user's direction of 2026-10-22: axFile is file operations
  and management; viewing and playing are handled elsewhere, with tight integration. The costs are known and
  accepted: the transport keys are in another window (Alt+Tab, or the Window menu's most recent window, brings them
  back), and a hand-over mechanism exists (AM-1.3). The gains: one player for the whole bundle, reached from File
  Explorer and the command line as well, a queue that outlives the folder list, and an axFile with one job.
- **AM-D2 The queue is what was handed over**: a play from axFile replaces the queue with the folder's
  media files from the chosen one, in name order, and nothing changes it while the user browses elsewhere; an add
  appends. axFile's own order and its hidden-files setting are not carried: axMedia reads the folder itself, in name
  order, hidden files left out, so that the hand-over is a path, not a list.
- **AM-D3 Play takes the focus, Add does not.** Opening a media file in axMedia is opening it in its app, as opening a
  Markdown file in axDown is; the keys are then where the sound is. Add to queue is a background act, answered in
  axFile; a window that an add opens, when none was open, shows without activation and is meant to stay behind. Windows may bring a new window to the front all the same, and NVDA then reads that window and what axFile said is lost: so the window an add opened says "Added 1" itself, once, when the user arrives in it (the maintainer's ask, 2026-11-22). Enter in axFile itself is Windows' default program (the user's decision of 2026-10-22, `docs/axRead/SPEC.md`
  AP-D2): axMedia gets Enter when the user has made it the default for the kind, as in File Explorer.
- **AM-D4 The hand-over is a window message, sent by the app to itself.** A second axMedia process started with
  paths finds the open window and hands them over with `WM_COPYDATA`, Win32 of the plainest kind, synchronous and
  one-way, needing no server, no pipe, no file, and nothing of it is on the network (G6); it works the same from
  axFile, from File Explorer and from a console, and axFile needs to know nothing of it. The window list already
  exists for the axKit menu (AX-9). The message carries text only.
- **AM-D5 Windows' own decoders through one seam: MFPlay.** No codec ships with the
  bundle (B-10); MFPlay rather than MCI, because Media Foundation keeps the pitch at a changed rate and decodes
  FLAC, AAC in MP4 and Opus; `mfplay.dll` ships with Windows 11; the Media Engine is the fallback should a Windows drop
  it.
- **AM-D6 Volume is Windows'.** The keyboard's volume keys change the system volume from any window and are read by
  NVDA.
- **AM-D7 Ctrl+Enter pauses; Space selects** (the maintainer's decision of 2026-11-22). Space selects in every list of axKit (bundle AX-8.16), so a
  user never has to remember which lists mark and which play; Ctrl+Enter is the bundle's main action key, and
  the main action of a player is pause and resume, from anywhere in the window. Ctrl+Enter is the one key for it.
  While a notice shows, the keys are the notice's, as in every window (AX-6.5).
- **AM-D8 Ctrl+U is faster, Ctrl+Shift+U slower** (the maintainer's decision of 2026-11-30 that Alt+Up and Alt+Down
  move an item in every list, the queue's files too, AM-3.7, and that the speed moves to a free key told to him; U
  for speeding up, Shift for its reverse, bundle AX-8.18 rule 2). The other keys near it are taken: Ctrl+Shift+Up
  and Ctrl+Shift+Down go between sections, as in the other item windows (AM-5.2), and Ctrl+Shift+Period and
  Ctrl+Shift+Comma are the bundle's system-wide keys, axOpen's add a task and axClipboard's search field
  (bundle AX-8.11), which never reach a window. Ctrl+Left and Ctrl+Right stay the player's way through the file.

## 8. Testing

- `tests/AxMedia.Tests`: the queue, a folder's media files in order, the settings' defaults and
  sanitising, the player's reason texts; `tests/AxKit.Tests` holds `MediaFilesTests` and `AppMessageTests`,
  `AppMessage`'s text form (the verb and the paths in and out).
- Playing is checked by ear and with NVDA, `docs/axMedia/nvda-test-plan.md`: the hand-over from axFile (Open with axKit apps,
  Play folder, Add to queue, and Enter once axMedia is the default, with and without an axMedia window open), from
  File Explorer, the transport keys, the speed and the pitch, a video, a file Windows cannot decode, the background
  announcement, two axMedia windows.

## 9. Open questions

- Closed, 2026-12-31: a queue kept for the next start, a playlist file as the queue, and remote keys in axFile. The queue
  goes, and the player is axFile's ("In 7").
- Whether an audiobook resumes where it stopped, a position for each file: axFile's to decide with the player.

## 10. Status

- Built: AM-1 to AM-7, the window on the item window (`MediaForm`), the player and the queue in `AxMedia.Core`,
  `AppMessage` in `AxKit.Forms`, the dispatcher's media rule (AX-1.2) and the installer's Open with registration;
  tested in `tests/AxMedia.Tests` and `tests/AxKit.Tests` (§8) and by the scripts under `tests/scripts/axMedia`.
- Heard under NVDA by `docs/axMedia/nvda-test-plan.md`; the record by step is `docs/axKit/nvda-test-record.md`, and
  what is owed a hearing is what `tools\owed.ps1` prints.
- Decided and not built (the maintainer, the night of 2026-12-25; `docs/axKit/plan.md`, phase 3, layer b):
  the place picker of `AxKit.Forms`, made of axFile's address field and folder list, takes the place of the
  Windows file picker of Add files (AM-3.2), as of every Open in every window, at his word when it is built.
  Nothing above changes until then. The join into axFile, of 2026-12-31, is "In 7" above.
