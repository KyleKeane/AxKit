# axFile

What was decided for axFile, the app of release 6 for files and folders, and for playing them. Decided 2026-12-31 and
2027-01-01, not built. A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its
day. "(As today's axFile does)" marks what stays as it is, written out here. The rules are those of
`docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** today's axFile and axMedia (the maintainer, 2026-12-31). The folder list itself plays, and the
  folder is the playlist. axMedia's own list, its queue and its window go.
- **What opens here**: a folder opened with axKit and no app named, and a sound or video file (the maintainer,
  2026-12-31; bundle AX-1.2). From axFile the folder can be opened in axAI or in axTerminal (the maintainer,
  2026-12-31).
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database; its bookmarks and its Open with programs are in its settings.
- **Leaves it**: a file the user opens, handed to Windows or to another app; a page of the Help menu, to the browser.
- **The hold** (rule 6): it opens no file to edit and holds none; it reads a file to play it. A file that another window
  holds is that window's.

## The window

- **Its parts**: the address field above and the folder list, both always there. Tab and Shift+Tab go between them.
  Alt+D and Ctrl+O go to the field.
- **Start in** stays: an option says whether the window opens in the list or in the address field, the list at first (as
  today's axFile does).
- **The address field**: Enter on a folder's full path does as Enter on that folder in the list: it goes in, on the first
  item. What else the field does stays (the assistant's), as today's axFile does it:
  - It holds the full path of the folder shown and follows every move of the list. What was typed and not gone to is put
    back as the focus leaves the field.
  - It also takes a path with environment variables, a name or a relative path in the folder shown, "This PC" for the
    drives, and a file's path, which opens its folder with the file selected.
  - When there is no such place, "Not found" and the path are said, and the focus stays with the text.
  - Escape puts the folder's path back, selects it and says it, and the focus stays in the field.
  - Alt+Down and Alt+Up complete the name of a folder, Alt+Right goes into a completed one, and Alt+Left takes the last
    level off the text. Files are not offered. The whole path is not said there: one sound tells that a name was
    completed, another that a folder was gone into (the maintainer, 2026-12-19). As the field goes into a bookmarked
    folder, the bookmark's bell alone is heard, not the sound of a folder as well.
  - While the text differs from the folder shown, three short lines over the list show what Enter, Escape and Tab do; they
    are not spoken.
- **Bookmarks**: Ctrl+Space stays the bookmark. In the list it adds or removes that of the row, in the address field
  that of the place its text names (as today's axFile does). They stand in the user's own order, which is arranged in
  the list of bookmarks and followed everywhere, in axOpen too. There Alt+Up and Alt+Down move one, as a row in every
  list (the assistant's). With several entries selected, Ctrl+Space adds the bookmarks that are missing; only when
  every one is a bookmark already does it take them all out.
- **A second start** of axFile opens another window.
- **A new file**: Ctrl+T makes a new Markdown file. There is no command for a new text file. New JSON file stands in the
  menu with no key. A text file that exists is shown and opened as before (the assistant's). Ctrl+Shift+N makes a folder
  and says what it is making.
- **The list follows its folder** by itself (the maintainer, 2026-12-18 and again 2027-01-01): what another program adds or
  removes appears without F5, the row the user is on is kept, and one short line says it, such as "Folder changed, 2 new".
  The line never cuts off the screen reader and names no file. Only names that come, go or change count, in that folder
  alone. A window that is not in front reads the folder again, silently, as the user comes back (as today's axFile does).
- **Two waits of one second stay**, the named exceptions to the rule that no hidden time decides what is heard: a file
  operation that takes longer says once that it is still working, "Please wait", and the counting of a folder's size
  that takes longer says "Checking the size" and offers Cancel.
- **What a row says** is one setting for all of axFile: names with commas, from name, state, kind, size and date, at
  first "name, state, kind". The name always comes first. On a bookmarked row the word bookmark comes after the item's
  kind (the maintainer, 2026-12-22): it is a detail of the row, and the row's state is selected or checked. The bell
  plays only as the user moves onto such a row, never as the window opens or comes back to the front (the maintainer,
  2026-12-22).
- **Ctrl+M** moves the entry, or the selected ones, to a folder chosen in a folder picker: the key means Move in every list
  whose rows can be moved. Ctrl+X and Ctrl+V stay.
- **Context** is axKit's own simple menu, in the strict order of the groups. Open comes first, then the two axKit
  submenus, Open with axKit apps and Open with axKit access layers (the maintainer, 2026-11-23 and 2026-12-24, and again
  2027-01-01), and late in it Send to (the maintainer, 2026-12-24). Extract here stands beside Compress to zip. The
  submenus hold one line for each app of axKit that opens a path: the apps that stand alone in the first, the access
  layers in the second (as today's axFile does).
- **A database** of axKit, plain or encrypted, is one file in the list. Enter on it opens the app its extension belongs to (the
  maintainer, 2026-12-31).
- **The place picker**, in every window where a file or a folder is chosen, is made like the address field and the folder list.
  It takes the place of Windows' file and folder pickers, at the maintainer's word when it is built (the maintainer,
  2026-12-25; `docs/axKit/pieces.md`, "The field with a list under it").
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).

## The folder shown

- **The keys**: Right or Enter goes into a folder, and Left or Backspace out of it. Ctrl+B lists the bookmarks.
  Shift+Enter reads the file in axRead. F9 says what plays.
- **The drives** are a list at the very top of the tree, "This PC" in the address field. A drive has Properties and
  Eject (the maintainer, 2026-10-21).
- **What is left out**: hidden files have a switch, and files whose name starts with a period one of their own, both
  off at first. The last line of the list counts what is left out, such as "Not shown: 3 hidden, 2 starting with a
  period".
- **A folder that is gone**: when the folder shown was deleted or its drive was taken out, a dialog says that the
  folder was not found, and the nearest folder above it that still exists is shown.
- **When another program changed the folder**, it is read again once half a second has passed without a further
  change, and never while a dialog, a rename or an operation is open: the change is then remembered and read once
  afterwards (the assistant's).
- **The submenus of the drives and of Open with** are filled only as they are opened, since reading them can stall on a
  network drive or on another maker's part of Windows' menu. Programs and the list of commands do not get their lines
  beforehand.

## Copying, moving and renaming

- **A name that is taken** at a paste, a move, an extract or a compress is asked about. For one file the answers are
  cancel, replace, or append a number to the name. For several, the list of all of them is shown, with cancel, replace
  all, append a number to all, or go through each one.
- **Replace** puts the old file into the Recycle Bin, and Ctrl+Z puts it back. On a drive without a bin it is said
  first that the old file is gone for good.
- **A rename to a name that is taken** is stopped and said, and what was typed stays in the field.
- **Names that sound the same** are allowed, as in Windows: nothing is refused and nothing is said.
- **What is selected at a rename**: the name before the extension, so that typing keeps the extension. For a folder,
  and for a file just made, it is the whole name.
- **Several at once** (the maintainer, 2026-10-22): operations run side by side and the window never waits. A cut file
  that is still on its way is not pasted twice: "Already pasting" is said.
- **Two reasons of Windows are said in axKit's words** (the assistant's). One is "In use by another program: a
  terminal or an app runs in it, or the file is open". The other is access denied, which for a folder can mean that a
  file inside it is open.

## Playing

- **The keys**: Enter plays the file and then the rest of the folder, Ctrl+P pauses and goes on, Ctrl+Right and
  Ctrl+Left skip 15 seconds, Ctrl+Shift+Right and Ctrl+Shift+Left go to the next and the previous file, Ctrl+U is
  faster and Ctrl+Shift+U slower. In the address field the arrows with Ctrl stay the field's own. When nothing is
  playing, Ctrl+P plays the file the user is on (the maintainer, 2026-11-22).
- **The order** is the one the list shows, so a sort changes it (the maintainer, 2026-12-31), and a filter narrows what
  plays (the assistant's reading).
- **Going to another folder** stops nothing: it plays on through the files of the folder where play began.
- **The end**: after the last file playing stops, the done chime sounds and the end is said. It does not begin again.
- **A file that cannot be played**: "Cannot play", its name and the reason are said, and the next file is tried by
  itself.
- **What is said**: a pause says the place, "Paused at 0:12", and going on says "Playing". Next and previous say so at
  the two ends: "First file", and the end of what plays.
- **Go to time and Normal speed** stay, as menu commands with no key.
- **The speed** is kept for the next file and the next window. A speed a file does not take is refused with "is not
  supported here".
- **A program** may ask to play, to pause, to change the speed or to go on to the next file under Edit here, asked as
  any change in that window (the maintainer, 2026-12-30).
- **What plays** is said in a short status (the maintainer, 2026-12-31).
- **A video** plays its sound, and no picture is shown (the maintainer, 2026-12-31).

## Deleting

- **Delete** no longer asks where the Recycle Bin takes the entry; Ctrl+Z brings it back, with no
  limit of steps (bundle AX-8.20).
- **Undo** is one command, Ctrl+Z, for all the window did, and it says what it undid (the maintainer, 2026-11-26). Of
  two operations that ran at the same time it takes back first the one that ended last.
- **An undo is refused**, and the reason said, where what it would take back was changed since, such as "Not undone:
  notes has changed" or "has files now". A copy or an extracted folder is compared all the way down; a new folder or
  file goes only while it is empty. The next Ctrl+Z goes on to the operation before.
- **After a delete** axFile looks into the Recycle Bin and says what happened: deleted, deleted for good, or perhaps
  for good where the bin could not be read. Ctrl+Z is offered only for what the bin holds.
- **It asks, starting on No**, where the entry would be deleted for good or may be. There are three such cases, and the
  question names which: the drive has no Recycle Bin, the entry is too large for it, or it is not known whether the bin
  takes it (as today's axFile does).
- **A question that came too late is dropped**: when something else is open by the time the size was counted, "Delete of
  notes not asked" is said, with the entry's name and the reason.
- **An undo that would delete for good** asks in the same way: one that removes what a paste, a zip or an extract made,
  where the bin does not take it or may not (as today's axFile does).
- **A bookmark** that was removed comes back with Ctrl+Z too (the assistant's reading of the rule).
- **Ctrl+Delete** deletes as Delete does, by the same rules, and Clear filter is a menu command beside Filter, with no
  key.
- **A file with the mark** "Ask for the master password before deleting" asks for it here too (`axVault.md`).

## Zip, and programs of the user's own

- **Zip and unzip** are here in release 6 and move to axZip, an app after it (the maintainer, 2026-12-31). Compress to
  zip puts the entry, or the selected ones, into a new zip in the folder shown. Extract here puts a zip's contents
  into a new folder beside it (as today's axFile does). A name that is taken is asked about ("Copying, moving and
  renaming").
- **Programs of the user's own in Open with**: a list of programs, each a name and a path, run with the selected entries
  (as today's axFile does). Each is a kept command line: only the user's own hands change it, and its first start is
  theirs alone (the maintainer, 2026-12-25; bundle AX-11.21). A script among them becomes a workflow that
  takes the file, since axWorkflow alone runs scripts (the maintainer, 2026-12-31).

## Built-in workflows

All ten:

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

## Windows' shell and the Recycle Bin: what to know

Learned or measured with today's axFile; for whoever builds this one.

- **The file operations**: `SHFileOperationW` copies, moves, renames and deletes to the bin, with the shell's own
  progress and undo. Microsoft names `IFileOperation` as its successor; the old one is still shipped, and the new one
  is the way out. It needs a thread of its own in a single-threaded apartment, never one of the pool. Its list of
  paths ends in two nulls: .NET writes one and the code must write the other, or Windows reads on. With
  `FOF_MULTIDESTFILES` it takes one destination for each source, which gives a copy beside its original its new name.
- **An entry's Windows menu, Open with, Properties and Eject** are the shell's own interfaces, those File Explorer is
  built on, and stable. The menu loads other makers' code into axFile's process. A crash in it ends the window and
  cannot be caught, so that menu opens only at the user's own command. Its submenus stay empty unless the window hands
  the menu's messages on to the shell (`HandleMenuMsg`) while it is open.
- **COM interfaces declared in C#**: an array is handed over as a SAFEARRAY unless it is marked
  `UnmanagedType.LPArray`; `GetUIObjectOf` without the mark ends the whole process. An interface inherits no methods
  from the one it derives from: `IContextMenu2` and `IContextMenu3` each repeat those of `IContextMenu` first, in
  order.
- **Eject and bring back** are verbs of the shell's menus: `eject` on the drive, `undelete` on the items of the
  Recycle Bin's folder, called once for all of them. Two deletions of one path are two items: take the latest.
- **Where a deleted entry came from** stands in the file `$I` beside its `$R` file: the path and the time. There are
  two forms, one with the path's length before it, an older one with a field of fixed length. Microsoft promises
  neither.
- **Whether the bin will take an entry** can be told only in part. Its limit is in megabytes that can be read as
  1,000,000 or 1,048,576 bytes, room counts in clusters, and for several entries together over the limit nothing is
  known. An entry whose own path has 80 characters, and what lies below it reaches 260, is too long for it.
  `NukeOnDelete` and the policy `NoRecycleFiles` turn it off. So where it is not known, say so, and look into the bin
  after every delete.
- **A folder that will not be renamed**: Windows says that another process uses it when a program was started in it,
  not when its contents are being listed; a file open inside gives access denied (probed 2026-10-22). So axFile never
  keeps the folder shown as its own current directory.
- **A rename that changes capitals alone** works, but a check that the new name is free finds the old one: leave the
  check out there.
- **The watch of a folder** reports in bursts on a thread of the pool. An overflow means that something changed: read
  the folder again. Any other error means that the watch is over.
- **Files on the clipboard** say cut or copied in a second format, `Preferred DropEffect`: four bytes, 2 is a move. It
  is written with a cut, read at a paste, and the clipboard is cleared after a move, as File Explorer does.

## Windows' media player: what to know

Learned with today's axMedia, which plays through `MFPlay`.

- **Every BOOL** of its interfaces is declared as an int: a C# bool is handed to COM in two bytes, and the player
  reads four.
- **Its threads**: events come on a worker thread, and the player answers only the thread that made it; any other call
  fails with `E_NOINTERFACE`. An event's type and result are read where it comes, and the rest is done on the window's
  thread, handed in by the window and not taken from `SynchronizationContext.Current`.
- **The position** is a PROPVARIANT of type `VT_I8`, in units of 100 nanoseconds, the same as `TimeSpan.Ticks`.
- **A late event**: after a second file is started quickly, the failure or the end of the first can still arrive.
  Every event names its item: one that is not the item playing is passed over, or the new file is skipped.
- **The speed**: a file can refuse one, and the player then plays it at normal speed. So the speed is asked back
  before it is said.
