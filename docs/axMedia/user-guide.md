# axMedia user guide

axMedia is a player for sound and video files, made for screen reader users. One window holds one queue: the files to play, in order, as a plain list, the one playing marked. Enter plays the file you are on and the rest follow, like an audiobook or an album; Space pauses; a few keys seek, skip, change the speed and say where you are. It plays whatever Windows can decode.

## Install

axMedia is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry `axKit axMedia`, a console command `axMedia`, axMedia in the `Open with axKit` submenu when you right-click a sound or video file in File Explorer, and axMedia under Windows' own `Open with` for those files, so that you can make it the program that opens them when you press Enter on one: Settings, Apps, Default apps, axMedia, or right-click a file, Open with, Choose another app, axMedia, Always. Windows lets only you set that, never a program.

## Start

- From axFile: Enter on a sound or video file, once axMedia is its default program in Windows; otherwise the entry's menu (Shift+F10), Open with axKit apps, axMedia. Either way the file plays with the folder's other sound and video files after it, in name order, and the axMedia window comes to the front. axFile's Context, Play folder in axMedia, plays the whole folder here from the first file; Ctrl+Shift+Q adds the entry, or the selected entries, to the end of the queue without taking you out of axFile, "Added 24 to axMedia's queue".
- File Explorer: right-click a sound or video file, open `Open with axKit` and choose axMedia; or double-click it once axMedia is its default program.
- Start menu: `axKit axMedia`. Press the Windows key and type `axm`. The window opens with an empty queue; Ctrl+O adds files.
- Console: `axmedia C:\Music\Dune\03.mp3` (the file with the folder's others after it), `axmedia C:\Music\Dune` (the folder from the first file), `axmedia a.mp3 b.mp3` (those, in order), `axmedia --add C:\Music\More` (added to the end of the queue, nothing starts).

axMedia keeps one window: a file opened from axFile, File Explorer or the console while an axMedia window is open goes into that window, replacing its queue (or added to it, for an add), rather than opening another. A second window is the axKit menu's Apps, axMedia, or Ctrl+N, or `--new` on the console.

The window is named after the file playing, then axMedia, then the file's full path: "03 Chapter 3.mp3, axMedia, C:\Music\Dune\03 Chapter 3.mp3", or "axMedia" while nothing plays. The status bar (NVDA+End, or NVDA+Shift+End in NVDA's laptop layout) has what is playing and the time on the left, "Playing 03 Chapter 3.mp3 12:40 / 45:30", and the place and the speed on the right, "3 of 12, speed 1.25".

## The queue

The list is the one control, named with its count, "Queue, 12 items". Up, Down, Home, End, Page Up and Page Down move through the files (Right, Left and Backspace play the edge sound: a queue has no list to go into and no level above); typing the start of a name jumps to it, the same letter again to the next one, and Shift with a letter goes backwards; nothing is spoken until you ask. The file playing reads "(playing)" after its name. An empty queue shows one line, "Queue is empty".

- **Enter** plays the file you are on, "Playing 03 Chapter 3.mp3"; when it ends the next file plays, to the end of the queue: "End of queue" with the done chime. Files already played stay in the list until you clear it or remove them.
- **Delete** takes the file out of the queue, "Removed 03 Chapter 3.mp3"; the one playing goes on to the next, or stops at the end.
- **F8** says the file's place, "03 Chapter 3.mp3, 3 of 12", and, while it plays, "playing, 12:52 of 45:30".
- **Ctrl+F** finds the next file whose name contains the text; F3 and Shift+F3 the next and the previous match.
- **Ctrl+O**, Add files: the Windows file picker on sound and video files, several at once; they are added to the end of the queue, "Added 3". Nothing starts playing by itself; Enter on one does. **Ctrl+Shift+O**, Add folder: the Windows folder picker; the folder's sound and video files are added in name order, "Added 12", or "No sound or video files in Dune". Session, Open recent lists the files and folders added lately by number, "1. Dune (C:\Music\Dune)", so Alt+S, R, 1 adds the first again.
- Session, Clear queue empties the queue and stops the sound, "Queue cleared".
- **Session, Show current file in, File Explorer** shows the file playing, or the one you are on, selected in File Explorer; Session, Show current file in, axFile opens axFile on its folder with the file selected.
- **Ctrl+N** opens a second axMedia window with an empty queue.

## Selecting several files

The keys are the same in every axKit window that has a selection, axFile and axList among them.

- **Space** selects the file you are on, or deselects it again: "Selected", "Deselected", with the count when more
  than one is selected. A selected file's line ends in ", selected".
- **Shift+Down** and **Shift+Up** select as you move; **Shift+Home** and **Shift+End** to the first and the last.
  **Shift+Space** selects from the nearest selected file to the one you are on.
- **Ctrl+A** selects every file. **Ctrl+Shift+A** deselects all, and so does **Escape**: "None selected".
- With files selected, **Delete** takes them all out of the queue, "Removed 3 files". If the file playing is one
  of them, the next file left plays. With nothing selected, Delete takes out the file you are on.
- **F8** says how many are selected, after the file's place.

Until 5.10.0 Space paused the sound in the list. Pause is Ctrl+Enter now, from anywhere in the window.

### Putting the queue in your own order

- **Alt+Up** and **Alt+Down** move the file you are on one place, **Alt+Page Up** and **Alt+Page Down** to the top or the bottom: "Moved up: 04 Chapter 4.mp3, 3 of 12". The files then play in that order, and the file playing goes on playing. Options, Sort by, The order added keeps your order from then on.
- While the queue is sorted by name, these keys say "This list is sorted by name; its order cannot be changed".

## Playing

- **Ctrl+Enter**, from anywhere in the window, plays the file you are on when nothing is playing, "Playing 03 Chapter 3.mp3"; pauses what plays, "Paused at 12:40"; and resumes, "Playing".
- **Ctrl+Right** and **Ctrl+Left** move 15 seconds forward or back and say the new position, "12:25".
- **Ctrl+Shift+Right** and **Ctrl+Shift+Left** play the next or the previous file of the queue; "First file" and "End of queue" at the ends.
- **Ctrl+U** and **Ctrl+Shift+U** make it faster or slower by a quarter, between a half and three times: "Speed 1.25". The voice keeps its pitch. Actions, Normal speed goes back to 1. The speed stays for the next file and the next window. (Alt+Up and Alt+Down until 6.0.0: they move a file in the queue now, as in every list of axKit.)
- **F12** goes to a time: `12:40`, `1:02:10`, or `750` for seconds.
- **F7** says what is playing: "Playing 03 Chapter 3.mp3, 12:52 of 45:30, speed 1.25", or "Nothing playing".
- Options, Say each file as it starts (on by default) is the one thing axMedia says on its own: the next file's name when the queue moves on. Turn it off to hear nothing between chapters.
- Closing the window stops the sound; there is no Stop key, Ctrl+Enter pauses and plays.

The volume is Windows' own: your keyboard's volume keys work from anywhere. A video's picture is drawn in an area at the top of the window while it plays; the keys are the same. The formats are whatever Windows decodes: MP3, WAV, WMA, M4A and M4B, AAC and FLAC are built in; OGG, Opus and some video formats need the free codec extensions from the Microsoft Store (Help, Media resources). A file Windows cannot play is said, "Cannot play clip.ogg: this kind of file is not supported", and the next plays.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Add files (Ctrl+O); Add folder (Ctrl+Shift+O); Clear queue; Exit (Alt+F4); New window (Ctrl+N); Show current file in (axChatCloud, access layer for Claude Code, axFile, axTerminal, access layer for your shell, File Explorer).
- **Actions**: Back 15 seconds (Ctrl+Left); Deselect all (Ctrl+Shift+A); Faster (Ctrl+U); Forward 15 seconds (Ctrl+Right); Normal speed; Play, pause or resume (Ctrl+Enter); Select all (Ctrl+A); Slower (Ctrl+Shift+U); What is playing (F7).
- **Navigation**: Go to time (F12); Next file (Ctrl+Shift+Right); Previous file (Ctrl+Shift+Left).
- **Context**: Information (F8); Play (Enter); Queue is empty; Remove (Delete); Select or deselect (Space); Select to here (Shift+Space).
- **Options**: Check for updates at start; Clear recent files and folders; Edit app keys file; Filter; Keep a log of events; Keep recent files and folders; Open the sounds folder; Say each file as it starts; Say why a command is refused; Word said before a question; Developer (Detailed log, Open settings file); Sort by (Name, The order added); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Sound on opening a window, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Ctrl+Tab (Back to the list); Ctrl+Delete (Clear the filter); Delete (Delete); Ctrl+F (Find in the list); F3 (Find next); Shift+F3 (Find previous); Ctrl+Page Up (First item of the section); Right (Into the list); Ctrl+Page Down (Last item of the section); Alt+Down (Move the item down); Alt+Page Down (Move the item to the bottom of its section); Alt+Page Up (Move the item to the top of its section); Alt+Up (Move the item up); Shift+Alt+Down (Move the section down); Shift+Alt+Page Up (Move the section first); Shift+Alt+Page Down (Move the section last); Shift+Alt+Up (Move the section up); Ctrl+Shift+Down (Next section); Enter (Open); Ctrl+Shift+Up (Previous section); Space (Select or deselect); Shift+Space (Select to here); Shift+Home (Select to the first file); Shift+End (Select to the last file); Shift+Down (Select to the next file); Shift+Up (Select to the previous file); Shift+F10 (The Context menu); Left (Up a level).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## Settings

Everything you change is kept in `%APPDATA%\AxKit\axMedia.json`: the speed, Say each file as it starts, the recent files and folders, the font and text size, the update check, and one setting with no menu item: `seekSeconds` (what Ctrl+Left and Ctrl+Right move by, 15). Options, Developer, Open settings file opens it in axJSON.

## Updates

One update brings every app of axKit up to date. axMedia asks for a newer axKit when it starts, unless Options, Check for updates at start is off (one switch for every app; the Microsoft Store's copy has none, since the Store updates it), and offers it in a notice where Enter and Escape keep the version you have; Help, Check for updates asks at any time.

## If something goes wrong

axMedia's log is `%LOCALAPPDATA%\AxKit\logs\axMedia.log`; Help, Diagnostics, Copy diagnostics copies its end with the versions, for a bug report. "Cannot play …: this kind of file is not supported" means Windows has no decoder for the file; the Microsoft Store has free ones for OGG, Opus and several video formats.

## Filter and sort

Options, Filter (Alt+O, then F) shows only what has a text in its name: type part of a name, Enter, and the list holds only those rows and says so in its name, "Home, 4 items, filter tap, 1 shown". An empty text clears the filter, and so does Ctrl+Delete in the list. Options, Sort by Name puts the queue itself in the order of the names, so that the files play in that order; Sort by The order added puts it back. Filter and sort are the same in every list of axKit's navigators.

## About axMedia

axMedia is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`).

## Disclaimer

axMedia comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence). axMedia decodes with the codecs Windows has and changes nothing in your files.
