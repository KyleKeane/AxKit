# axFile

What was decided for axFile, the app of release 6 for files and folders, and for playing them. Decided 2026-12-31 and
2027-01-01, not built. A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its
day. "(As today's axFile does)" marks what stays as it is, written out here. The rules are those of
`docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** today's axFile and axMedia (the maintainer, 2026-12-31). The folder list itself plays, and the
  folder is the playlist. axMedia's own list, its queue and its window go.
- **What opens here**: a folder opened with axKit and no app named, and a sound or video file (the maintainer, 2026-12-31;
  bundle AX-1.2).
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
    level off the text. Files are not offered.
  - While the text differs from the folder shown, three short lines over the list show what Enter, Escape and Tab do; they
    are not spoken.
- **Bookmarks**: Ctrl+Space stays the bookmark. In the list it adds or removes that of the row, in the address field that
  of the place its text names (as today's axFile does). They stand in the user's own order, which is arranged in the list
  of bookmarks and followed everywhere, in axOpen too. There Alt+Up and Alt+Down move one, as a row in every list (the
  assistant's).
- **A second start** of axFile opens another window.
- **A new file**: Ctrl+T makes a new Markdown file. There is no command for a new text file. New JSON file stands in the
  menu with no key. A text file that exists is shown and opened as before (the assistant's). Ctrl+Shift+N makes a folder
  and says what it is making.
- **The list follows its folder** by itself (the maintainer, 2026-12-18 and again 2027-01-01): what another program adds or
  removes appears without F5, the row the user is on is kept, and one short line says it, such as "Folder changed, 2 new".
  The line never cuts off the screen reader and names no file. Only names that come, go or change count, in that folder
  alone. A window that is not in front reads the folder again, silently, as the user comes back (as today's axFile does).
- **Two waits of one second stay**, the named exceptions to the rule that no hidden time decides what is heard: a file
  operation that takes longer says that it is still working, "Please wait", and the counting of a folder's size that takes
  longer says so and offers Cancel.
- **What a row says** is one setting for all of axFile: names with commas, from name, state, kind, size and date, at first
  "name, state, kind". The name always comes first.
- **Ctrl+M** moves the entry, or the selected ones, to a folder chosen in a folder picker: the key means Move in every list
  whose rows can be moved. Ctrl+X and Ctrl+V stay.
- **Context** keeps its two axKit submenus, Open with axKit apps and Open with axKit access layers (the maintainer,
  2026-11-23 and 2026-12-24, and again 2027-01-01), and has Send to (the maintainer, 2026-12-24). The submenus hold one line for each app of
  axKit that opens a path: the apps that stand alone in the first, the access layers in the second (as today's axFile
  does).
- **A database** of axKit, plain or encrypted, is one file in the list. Enter on it opens the app its extension belongs to (the
  maintainer, 2026-12-31).
- **The place picker**, in every window where a file or a folder is chosen, is made like the address field and the folder list.
  It takes the place of Windows' file and folder pickers, at the maintainer's word when it is built (the maintainer,
  2026-12-25; `docs/axKit/pieces.md`, "The field with a list under it").
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).

## Playing

- **The keys**: Enter plays the file and then the rest of the folder, Ctrl+P pauses and goes on, Ctrl+Right and Ctrl+Left
  skip 15 seconds, Ctrl+Shift+Right and Ctrl+Shift+Left go to the next and the previous file, Ctrl+U is faster and
  Ctrl+Shift+U slower. In the address field the arrows with Ctrl stay the field's own.
- **What plays** is said in a short status (the maintainer, 2026-12-31).
- **A video** plays its sound, and no picture is shown (the maintainer, 2026-12-31).

## Deleting

- **Delete** no longer asks where the Recycle Bin takes the entry; Ctrl+Z brings it back, with no
  limit of steps (bundle AX-8.20).
- **It asks, starting on No**, where the entry would be deleted for good or may be. There are three such cases, and the
  question names which: the drive has no Recycle Bin, the entry is too large for it, or it is not known whether the bin
  takes it (as today's axFile does).
- **An undo that would delete for good** asks in the same way: one that removes what a paste, a zip or an extract made,
  where the bin does not take it or may not (as today's axFile does).
- **A bookmark** that was removed comes back with Ctrl+Z too (the assistant's reading of the rule).
- **Ctrl+Delete** deletes as Delete does, by the same rules, and Clear filter is a menu command beside Filter, with no key.
- **A file with the mark** "Ask for the master password before deleting" asks for it here too (`axVault.md`).

## Zip, and programs of the user's own

- **Zip and unzip** are here in release 6 and move to axZip, an app after it (the maintainer, 2026-12-31). Compress to zip
  puts the entry, or the selected ones, into a new zip in the folder shown. Extract here puts a zip's contents into a new
  folder beside it, so that nothing is written over (as today's axFile does).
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
