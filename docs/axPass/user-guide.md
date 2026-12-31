# axPass user guide

**axPass, access layer for KeePassXC.** axPass only shows what KeePassXC's command-line tool reads and passes your changes and your master password to it; KeePassXC, which you install, does all the encryption, under its own licence. Before axPass first unlocks or makes a database it shows a short reminder with a check box: you confirm that axPass is only an access layer and that following KeePassXC's terms is up to you. Help, About, Licence has these reminders and what you agreed to.

axPass opens a KeePass password database (a `.kdbx` file) in a window that NVDA reads well: its groups and entries
on the left, the selected entry's fields on the right. It is part of axKit, a bundle of apps for people who use a
screen reader. It reads and writes the database through KeePassXC's own command-line tool, so KeePassXC must be
installed; axPass never decrypts the file itself.

## Before you start

- Install KeePassXC: when it is missing, axPass's first notice offers Install KeePassXC now, which installs it without setting it to start with Windows. Or install it by hand from https://keepassxc.org/, or in a console: `winget install KeePassXCTeam.KeePassXC --custom "AUTOSTARTPROGRAM=0 LAUNCHAPPONEXIT=0"`.
- KeePassXC's own installer, run by hand or without those options, sets KeePassXC to start with Windows, and its window then opens at every sign-in. axPass does not need that. To turn it off: KeePassXC, Tools, Settings, General, Automatically launch KeePassXC at system startup. If an install from axPass ever sets it, the notice "KeePassXC is installed" says so.
- A database made by KeePass, KeePassXC or KeePassium opens in axPass, and the other way round.
- Start menu: `axKit axPass`. Console: `axPass`, or `axpass C:\Vault\mine.kdbx`. In File Explorer, a `.kdbx` file's
  Open with axKit submenu has axPass.

## Unlocking and locking

- axPass opens the database you had last, or Ctrl+O chooses one with the Windows file picker; Session, New database
  makes one, asking its master password twice. Made over an existing database, the old one is kept in its backups
  folder.
- The notice "Unlock mine" asks the master password. Its field hides what you type; NVDA calls it protected.
- A wrong password says "The password does not open mine" and asks again.
- Ctrl+L locks: axPass forgets the master password and everything it read, and asks again. It also locks after ten
  minutes without a key or a mouse move anywhere in Windows (Options, Lock after), when you lock Windows (Windows+L) or switch user, when the computer goes to sleep, and when the window closes. A lock that comes while the database is still being unlocked wins: the database stays locked, and the unlock notice says "Not unlocked: the window was locked while KeePassXC's tool was answering".
- axPass asks Windows to leave its memory out of a crash report, so that a crash never sends the master password or
  an entry to Microsoft.

## The window

- **The navigator**, on the left: the groups, then the entries, of the level shown. Right goes into a group, Left or
  Backspace back up; Right on an entry plays the edge sound. Enter opens: a group shows what is in it, an entry moves
  to its fields. Type the start of a name to jump to it.
- **The detail pane**, on the right: the entry's fields, "Title, text, Gmail", "UserName, user name, sam",
  "Password, password, hidden", "URL, text, …", "Notes, long text, …". Tab, Ctrl+Tab or F6 go there; Escape, Tab,
  Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab or F6 come back. A row reads its user name once the entry has been read. Right
  and Left change nothing in this pane and play the edge sound: in the other item apps they step through a choice and
  check or uncheck a check, and a user name or a password never changes on an arrow key.

The password is never spoken, never shown and never written anywhere by axPass.

## Using a password

- Ctrl+B copies the user name.
- Ctrl+C copies the password, and so does Ctrl+Enter on an entry. axPass marks the copy private, so Windows clipboard history (Windows+V), the cloud
  clipboard and axClipboard keep no copy of it, and clears the clipboard after 30 seconds, when it locks and when it closes,
  unless you copied something else meanwhile.
- Ctrl+U opens the URL in your browser, when it is a web address; anything else (a file, a network folder) is not
  opened.

What travels where: the master password and every password go to KeePassXC's tool through a private pipe only. When
you save an entry's notes, URL, user name or title, KeePassXC's tool can only take them on its command line, where
other programs you run, and Windows' process auditing if it is on, can see them. Keep secrets such as recovery codes
in a password field rather than in the notes.

## Changing entries


- Enter on a field changes it: Title, UserName, URL and Notes in a notice; Notes is a field of several lines, where
  Enter makes a new line and Tab then Enter on Save keeps it. A field cannot be emptied here: KeePassXC's tool
  takes an empty value as no change, so axPass says "URL cannot be emptied here" and the field keeps its text; empty
  it in KeePassXC's own window. For the same reason Ctrl+Z cannot take back what you wrote into an empty field: it
  says so once, and the next Ctrl+Z takes back the change before it.
- Enter on Password: type a new one, then type it again; or press Generate (Alt+G) for one of 20 letters, digits and
  signs, then Enter. Ctrl+Z does not bring an old password back.
- Every change is written to the database at once, by KeePassXC's tool; there is nothing to save.
- Backups: before the first change after you unlock, axPass copies the database file into a folder beside it, called
  "mine backups" for mine.kdbx, named with the date and time. The newest 20 are kept. Session, Back up now makes one
  whenever you like; Session, Show backups in axFile opens the folder. To use one, open it with Ctrl+O and its master
  password; each is the encrypted file itself. A backup keeps what the database held then, under the master password
  it had then: after you change the master password, or delete an entry because it leaked, delete the older backups
  too (Session, Show backups in axFile).
- Ctrl+M moves the entry to another group, chosen from a list; Ctrl+Z moves it back.
- Ctrl+N makes a new entry here, Ctrl+Shift+N a new group. F2 renames an entry in place: type the new title over the old and press Enter, or Escape. A title cannot hold a slash.
- Delete moves an entry to the Recycle Bin group; Ctrl+Z brings it back. A group moves there after a question, and
  only KeePassXC's own window brings a group back. In the Recycle Bin, Delete removes for good after a question.
- What axPass says after Delete is what it then finds in the database: "Moved Gmail to the Recycle Bin; Ctrl+Z
  brings it back", or, in a database whose Recycle Bin is turned off, "Deleted Gmail for good: it went to no
  Recycle Bin". KeePassXC's tool says whether a database has a Recycle Bin and never which group it is, so where
  axPass cannot know what Delete will do it asks first, "Delete Gmail?", saying why, with Cancel the default. That
  is the first delete of an entry inside a group after each unlock: axPass takes no group for the Recycle Bin by
  its name, only the group it has seen a deleted entry arrive in, and after that first delete it knows the group
  until the window locks. An entry at the top of the database is deleted without the question.
- Ctrl+Z brings an entry back from the Recycle Bin only while it is the one entry of its name there: the tool finds
  an entry by its name alone and would move the older one. When a second entry of a name arrives there, axPass
  says that Ctrl+Z cannot bring it back; KeePassXC's own window moves it back.
- Space selects the entry you are on, and deselects it again; a selected entry reads ", selected", and the status bar
  counts them. Shift+Down and Shift+Up select as you move, Ctrl+A selects every entry of the group, Ctrl+Shift+A or
  Escape deselects all. Delete then moves all the selected entries to the Recycle Bin, one alone too and wherever
  the row you are on is, "Moved 3 entries to the Recycle Bin", and one Ctrl+Z brings them all back. Groups, and
  what is in the Recycle Bin, are not selected.
- Fields other than KeePass's own ones are shown and are changed in KeePassXC's own window. A group is renamed there
  too.
- Two entries with the same name in one group are one row, "Bank one, 2 entries of this name": KeePassXC's tool
  reaches only the first of them, so axPass shows no field of either and does nothing to either. Every command
  there says "Not done: two entries are named Bank one here. Rename one in KeePassXC, then press F5." Rename one of
  them in KeePassXC's own window and press F5, and each is a row of its own again. axPass makes no such pair
  itself: a rename to a title the group already has is refused, "There is an entry called Bank one here already",
  and Ctrl+Z moves nothing back into a group that has an entry of its name by then.
- Two groups with the same name in one group are one row too, "Bank, 2 groups of this name": KeePassXC's tool cannot
  tell them apart, so axPass does not open the row ("Not opened: two groups are named Bank here. Rename one in
  KeePassXC, then press F5."), shows nothing that is in them, and every command there, or on anything in them, says
  "Not done: two groups are named Bank here. Rename one in KeePassXC, then press F5." Two groups of one name come from
  KeePassXC's own window, a merge or a sync, and in the Recycle Bin from deleting two groups of one name; rename one
  in KeePassXC's own window and press F5.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Back up now; Exit (Alt+F4); New database; Open database (Ctrl+O); Open this window to axKit Tools; Refresh (F5); Show backups in axFile.
- **Actions**: Deselect all (Ctrl+Shift+A); Lock (Ctrl+L); New entry (Ctrl+N); New group (Ctrl+Shift+N); Select all entries (Ctrl+A); Undo (Ctrl+Z).
- **Navigation**: Nothing to move to here yet.
- **Context**: Copy password (Ctrl+C); Copy user name (Ctrl+B); Move to a group (Ctrl+M); Open (Enter); Open its fields (Enter); Open URL (Ctrl+U); Read in full (F7); Rename (F2); Select or deselect (Space); Select to here (Shift+Space); To the Recycle Bin (Delete).
- **Options**: Check for updates at start; Clear recent files and folders; Edit app keys file; Filter; Keep a log of events; Keep recent files and folders; KeePassXC's tool; Open the sounds folder; Say why a command is refused; Word said before a question; Developer (Detailed log, Open settings file); Lock after (10 minutes, 30 minutes, 5 minutes, 60 minutes, Never); Sort by (Name, The list's own order); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Sound on opening a window, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Ctrl+Slash (Ask about this window); Enter (Change the field); Space (Check the field); Ctrl+Delete (Clear the filter); Ctrl+Enter (Copy password); Delete (Delete); Ctrl+Shift+A (Deselect all); Ctrl+F (Find in the list); F3 (Find next); Shift+F3 (Find previous); Ctrl+Page Up (First item of the section); Right (Into the list); Ctrl+Page Down (Last item of the section); Alt+Down (Move the item down); Alt+Page Down (Move the item to the bottom of its section); Alt+Page Up (Move the item to the top of its section); Alt+Up (Move the item up); Shift+Alt+Down (Move the section down); Shift+Alt+Page Up (Move the section first); Shift+Alt+Page Down (Move the section last); Shift+Alt+Up (Move the section up); Ctrl+N (New item); Ctrl+Shift+N (New list); Ctrl+Shift+Down (Next section); Enter (Open); Ctrl+Shift+Up (Previous section); F7 (Read in full); F2 (Rename); Ctrl+A (Select all); Space (Select or deselect); Shift+Space (Select to here); Shift+Home (Select to the first entry); Shift+End (Select to the last entry); Shift+Down (Select to the next entry); Shift+Up (Select to the previous entry); Ctrl+Tab (Switch between the navigator and the detail pane); Shift+F10 (The Context menu); Shift+F10 (The field's menu); Right (The next value of the field); Left (The previous value of the field); Tab (To the detail pane); Tab (To the navigator); Ctrl+Z (Undo); Enter (Unlock); Left (Up a level).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## If something goes wrong

- "KeePassXC is not installed": install it, then start axPass again. If it is installed somewhere unusual, Options,
  KeePassXC's tool tells axPass where `keepassxc-cli.exe` is. A tool outside Program Files is used only when it
  carries the signature of KeePassXC's publisher; any other file is not used and never gets your master password,
  and the log says who signed it.
- "Still working on the last command": a large database takes a moment for each command; wait for the last one.
- Help, Diagnostics, Copy diagnostics puts what is needed for a bug report on the clipboard. It never holds a
  password or anything from the database, and no line of axPass's log. A report from axPass carries no line of the
  log either. The log itself, which stays on your computer, writes a failure of KeePassXC's tool in fixed words
  with its exit code, never the tool's own message, which can name an entry; the message is shown to you in the
  window alone. The log can still hold a path in the text of an error (a backup that could not be made). A report
  and AI help get axPass's commands and a fixed name for each notice, "Unlock a database", "New entry", never a
  title that names an entry, a group or the database. Window, Recently closed lists axPass by its name alone, never
  the database; choosing it opens axPass on the database you used last.
- Windows leaves the axPass window out of every picture of the screen: a screenshot, screen sharing and a recording
  of the screen show what lies behind it (a black area on Windows before version 2004), so a sighted helper who looks
  at a shared screen does not see what it shows. NVDA reads it as before. Its title still shows on the taskbar, in
  Alt+Tab and in Task View, and it names the database, its folder and the group you are in, as do its menus while open
  and the Windows file pickers, and NVDA's Speech Viewer, if it is open, shows what NVDA says. Windows Magnifier's lens
  and docked views, NVDA's text recognition (NVDA+R) and anything else that reads the picture of the window show
  nothing of it either; whether Magnifier's full-screen view shows it is not yet known. Should Windows refuse, axPass
  says once as it opens: "This window can be seen in pictures of the screen: Windows refused to leave it out".
- AI assistants such as Claude Code cannot see an axPass window or run its commands, and none can start axPass, unless
  you open that window to them yourself: Session, Open this window to axKit Tools, which asks first
  and lasts until you choose Session, Close this window to axKit Tools or close the window (every start begins closed, and
  Read on for all apps leaves it closed; Windows locking or a switch to another user closes it too, and so does every
  lock of the database: Lock, the idle lock, Windows locking or the computer going to sleep; and opening another
  database, making a new one or unlocking one). The window's
  title says which: it ends in "(axKit Tools: none)" while closed, and "(axKit Tools: read)" or "(axKit Tools: read
  and control)" while open. When an unlock, or another database opened or made, closes a door you had opened, axPass
  says "axKit Tools closed" once: after the group you are in at an unlock, after the master password's field for
  another database. Even then a
  password is never shown to them, they never run Copy user name, Copy password or Open URL, and a change they ask for (New
  entry, New group, Rename, Change, Undo, Move to a group) is asked of you first.

## Filter and sort

Options, Filter (Alt+O, then F) shows only what has a text in its name: type part of a name, Enter, and the list holds only those rows and says so in its name, "Home, 4 items, filter tap, 1 shown". An empty text clears the filter, and so does Ctrl+Delete in the list; going into another list drops it. Options, Sort by puts the list in the order of its names, or back in its own order. Both are the same in every list of axKit's navigators, and neither changes anything that is stored.

## About axPass

axPass is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`). KeePassXC is a separate project; axPass only runs its
command-line tool.

## Disclaimer

axPass comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence). Keep a backup of your database.
