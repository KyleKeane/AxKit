# axPass NVDA test plan

The files for this plan are in `manual_tests/axPass`, made and reset by `.\manual_tests\prepare.ps1 axpass`; its `_main.md` says which folder or file each section uses.

Run with NVDA before a release, with KeePassXC installed, on the database of `manual_tests/axPass` (made and reset by
`.\manual_tests\prepare.ps1 axpass`, whose master password is `test-master-1`), after
`.\run.ps1 -App pass manual_tests\axPass\test.kdbx`, never on your own database. The database holds the groups `Email`
(`Gmail`, user name `sam`, a URL and two lines of notes) and `Work`, and the entry `Top entry`. Every step says what NVDA
should read; a step that reads differently is a defect. The specifications are `docs/axKit/item-apps.md` (IA-n.m) and
`docs/axPass/SPEC.md` (PW-n.m).

## 1. Unlocking (PW-4)

1. Start axPass: "test, axPass, <the database's full path> (axKit Tools: none) window", then the notice "Unlock test" with the field "Type the master password to unlock test, protected".
   Type `wrong`, Enter: "The password does not open test." and the notice again.
2. Type `test-master-1`, Enter: "Unlocking test", then "test, 3 items, Email, group, 1 item".
3. Ctrl+L: "Locked" and the unlock notice. Escape: "test, locked: Enter unlocks". Enter: the notice again; unlock.
4. The door to axKit Tools at an unlock (PW-4.6): Ctrl+L, Escape; Session, Open this window to axKit Tools, Read:
   "axPass, axKit Tools: read". Enter, unlock: "test, 3 items, Email, group, 1 item. axKit Tools closed", and the title
   ends in "(axKit Tools: none)". Open it again, then Ctrl+O and choose `test.kdbx`: the unlock notice's field, then
   "axKit Tools closed". Unlock; open it again, then Session, New database and a new file name in a scratch folder:
   the master password's field, then "axKit Tools closed"; Escape, and delete the file if one was made. Unlock with
   the door closed: nothing of axKit Tools is said.
5. Left out of pictures of the screen (PW-4.6, bundle AX-11.14): that Windows holds the window out is the script's
   (`tests/scripts/axPass/01-unlock-read-change.txt`, `leftOutOfPictures`); owed, by a sighted look or a capture
   tool once: a real screenshot of the whole screen shows what lies behind axPass, and axDown beside it as it is.

## 2. Moving and reading (IA-2, IA-3, PW-6)

1. Right on Email: "Email, 1 item, Gmail". Right on Gmail: the edge sound. Left: back on Email.
2. Enter on Gmail (or Tab, Ctrl+Tab or F6, the bundle's pane keys): "Fields of Gmail", "Title, text, Gmail". Down: "UserName, user name, sam", "Password,
   password, hidden", "URL, text, https://mail.example.com", "Notes, long text, line one, and 1 more line".
3. F7 on Password: "Password, password, hidden". Escape; F7 in the navigator: every field, the password
   "hidden".
4. After the entry has been read, the navigator's row reads "Gmail, sam".

## 3. Copying (PW-5.4, PW-7)

1. Ctrl+B on Gmail: "Copied the user name of Gmail"; paste it in axDown: `sam`.
2. Ctrl+C: "Copied the password of Gmail; the clipboard clears in 30 seconds". Paste at once: the password; after 30
   seconds, paste again: nothing.
3. Ctrl+U: the browser opens the URL.

## 4. Changing (IA-5, PW-6)

1. In the fields, Right and Left on UserName, on Password and on Title: the edge sound, nothing said, nothing changed, the focus still in the pane (IA-5.6). Enter on UserName, type `sam2`, Enter: "UserName: sam2". Ctrl+Z: "Undone: UserName: sam2"; it reads
   sam again. Enter on URL, Ctrl+A, Delete, Enter: "URL cannot be emptied here: KeePassXC's tool takes an empty value as no change. Empty it in KeePassXC's own window", and the URL reads as before. Write notes into an empty Notes, then Ctrl+Z: "Not undone: Notes: …. Notes cannot be emptied here: …"; Ctrl+Z again takes back the change before it, or says "Nothing to undo".
2. Enter on Password: the notice "New password for Gmail", its field protected. Alt+G: "Generated a password of 20
   characters; Enter sets it"; Enter: "Password set for Gmail".
3. Enter on Password, type `one`, Enter, type `two`, Enter: "The two passwords differ: nothing changed".
4. Ctrl+N on Gmail's field list: the knock of a key with no command, and nothing opens.
5. F2 in the navigator on Gmail, type `Gmail personal`: "Renamed Gmail personal". Type `a/b` instead: "A name cannot
   hold a slash …".
6. Ctrl+N in Email, type `Bank`: "Added Bank; Tab, then Enter on Password sets its password". Delete on Bank: "Moved
   Bank to the Recycle Bin; Ctrl+Z brings it back". Ctrl+Z: Bank is back.
6a. Several at once (PW-6.4a): in Email, Space on an entry: "Selected", the row reads ", selected"; Ctrl+A: "2
   selected". Delete: "Moved 2 entries to the Recycle Bin; Ctrl+Z brings them back", the group empty. Ctrl+Z:
   "Undone: Moved 2 entries to the Recycle Bin", both back, none selected. Space on a group: the refused sound and "Nothing to select here".
7. Delete on the group Work: the question "Move the group"; Cancel is the default.
8. Ctrl+M on Gmail personal: the list "Group" on "The top of the database"; Down to Work, Enter: "Moved Gmail personal
   to Work". Ctrl+Z: "Undone: Moved Gmail personal to Work", back in Email.
9. Every password field says what to do: "Type the master password to unlock test", "Type a new password for
   Gmail", "Re-enter the password for Gmail".
10. After the first change, Session, Show backups in axFile: the folder "test backups" with one copy named with the time.
    Session, Back up now: "Backed up: test …kdbx, in test backups".

## 5. The rest

1. Shift+F10 in each pane: Context opens with the commands of the group, the entry or the field the focus is on, and NVDA reads its first item. Locked, Context holds "Locked: Enter unlocks the database".
2. F1: the command palette, with nothing typed the rules of the keys and the keys; Escape. Help, Keyboard shortcuts:
   the keys as a text; Help, User guide: the guide. Alt+H, About, Version names axPass.
3. Options, Lock after, 5 minutes: "axPass locks after 5 minutes without a key"; wait five minutes away: locked.
4. Close and start again: the unlock notice for the same database.

## 6. The review of 2026-11-27 (PW-6.4b, PW-6.4a, PW-4.3)

The runner's script is `tests/scripts/axPass/06-delete-says-what-happened.txt`, on a database made new.

1. In a new database, Delete on an entry inside a group: the notice "Delete <name>?", "This database has a Recycle Bin, but KeePassXC's tool does not say which group it is. …", Cancel the default; Enter keeps the entry. Delete, Alt+D: "Moved <name> to the Recycle Bin; Ctrl+Z brings it back". From then on Delete on an entry asks nothing.
2. Space on an entry, Down to another, Delete: the selected entry is moved, the one you are on stays.
3. Delete on an entry whose name an entry in the Recycle Bin has already: "Moved <name> to the Recycle Bin. Ctrl+Z cannot bring it back: another entry there is called <name>, and only KeePassXC's own window tells them apart". Ctrl+Z: "Not undone: Moved <name> to the Recycle Bin. The Recycle Bin holds more than one entry called <name>, …", and the next Ctrl+Z reaches the change before it.
4. Ctrl+C on an entry and Ctrl+L at once: "Locked"; paste somewhere: nothing of the password. Enter on Password, Alt+G and Ctrl+L at once: the unlock notice's field is empty.
5. F1 on a group or a locked window: the palette opens and nothing is said of selecting an entry.
6. Two entries of one name in a group (PW-6.8; made with KeePassXC's tool on the test database, while axPass is
   open: `mv` of a second Bank one from another group into Email, then F5): the row reads "Bank one, 2 entries of
   this name", Email's row and the level count both. Tab to the detail pane: the one line "Two entries are named
   Bank one in this group. KeePassXC's tool reaches only the first, …", no field. Back in the navigator, each of
   Space, F2, Ctrl+C, Ctrl+Enter, Ctrl+B, Ctrl+U, Ctrl+M and Delete: the refused sound and "Not done: two entries
   are named Bank one here. Rename one in KeePassXC, then press F5.", no notice, no rename box, nothing on the
   clipboard. Type "ba": the row is reached as any other. Rename one of the two in KeePassXC, F5: two rows, and the
   detail of the one left named Bank one shows its own user name (read again), not the other's. F2 on another entry
   of Email, type "Bank one", Enter: "There is an entry called Bank one here already", the box still open.
7. An entry at the top named like one in a group (PW-5.2; "Bank one" at the top and in Email): Ctrl+B and Ctrl+C on
   the top one copy its own user name and password, F2 renames it alone, Delete moves it alone; Email's Bank one is
   unchanged.
8. Two groups of one name (PW-6.9; made with KeePassXC's tool on the test database, while axPass is open: `mkdir`
   Old, `add` Old/First, `rmdir` Old, `mkdir` Old, `add` Old/Second, `rmdir` Old, then F5, and go into the Recycle
   Bin): the row reads "Old, 2 groups of this name", and the Recycle Bin's level counts the two groups, as two items. Tab to the detail
   pane: the one line "Two groups are named Old in this group. KeePassXC's tool cannot tell them apart, …", no entry
   named. Back in the navigator, Enter and Right: the refused sound and "Not opened: two groups are named Old here.
   Rename one in KeePassXC, then press F5.", the level unchanged. Each of Space, F2, Ctrl+C, Ctrl+B, Ctrl+U, Ctrl+M
   and Delete: the refused sound and "Not done: two groups are named Old here. Rename one in KeePassXC, then press
   F5.", no notice, no rename box. Ctrl+M on an entry elsewhere: the list of groups has no Old. Type "ol": the row is
   reached as any other.
