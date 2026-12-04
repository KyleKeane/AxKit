# axPass — Specification

axPass is an app of the axKit bundle (`docs/axKit/SPEC.md`): a KeePass password database (`.kdbx`) read and changed in
a window NVDA reads well, for a blind developer who uses the NVDA screen reader. It is an item app: its window, keys
and field types are the shared ones of `docs/axKit/item-apps.md` (cited as IA-n.m and not repeated), and section 6
there is the one table of where axPass and axTask differ. This document holds only what is axPass's own. Written
2026-10-24 at the user's ask ("start building both apps"), before the engine has been run on this computer (the
format and the tool are in `docs/axPass/kdbx-notes.md`). Requirements are numbered `PW-n.m` and decisions `PW-Dn`. In
axPass's code and documents, "SPEC.md" means this file.

## 1. Summary

An **access layer** for KeePassXC (bundle AX-11, 2026-10-29): titled "axPass, access layer for KeePassXC"; before the first unlock and before Session, New database, the consent notice (AX-11.4); Not now says "Not connected to KeePassXC. Enter unlocks".

One database per window. The navigator is its groups and entries, moved through as axTask moves through lists and
items: Right into a group, Left back up, Enter or Tab to an entry's fields (Ctrl+Tab, Ctrl+Shift+Tab and F6 switch the
panes too, the bundle's keys, AX-8.2). An entry's fields are KeePass's own: Title,
UserName, Password, URL and Notes, read "UserName, user name, sam" and "Password, password, hidden". Ctrl+B copies
the user name and Ctrl+C the password, which the clipboard loses again after 30 seconds. Ctrl+L locks: the window
forgets the master password and shows only the notice that asks for it.

## 2. Goals and non-goals

- **G1 Read and use passwords by ear.** Find an entry (type-to-find, Ctrl+F), copy its user name and password, open
  its URL.
- **G2 Change them.** Add, rename, edit and archive entries and groups; generate a password.
- **G3 Never reimplement the format.** KeePassXC's command-line tool reads and writes the file (PW-D1); axPass never
  decrypts it itself.
- **G4 Keep the secret secret.** The password is never spoken, never shown, never written to a file by axPass, and
  never passed on a command line.
- **Non-goals for the first version.** Key files and hardware keys, attachments, one-time codes (TOTP), entry history,
  custom attributes changed in the app (they are read and shown), merge, a browser extension, auto-type.

## 3. Scenarios

1. `axpass C:\Vault\mine.kdbx`: the notice "Unlock mine", the field "Master password" whose text NVDA reads as
   stars. Type it, Enter: "mine, 3 groups, Email, group, 4 entries".
2. Right on Email: "Email, 4 entries, Gmail". Ctrl+B: "Copied the user name of Gmail". Ctrl+C: "Copied the password
   of Gmail; the clipboard clears in 30 seconds".
3. Tab: "Fields of Gmail, Title, text, Gmail". Down: "UserName, user name, sam", "Password, password, hidden".
   Enter on Password: the notice "Change Password" with a hidden field and a Generate button.
4. Ctrl+L: "Locked"; the unlock notice in place of the panes.

## 4. Opening, the password, locking

- **PW-4.1** axPass opens the `.kdbx` file of its command line, or the one it had last, or asks with the Windows
  file picker (Session, Open, Ctrl+O). A new database is Session, New: a file name, then the master password twice.
  The database it had last is looked at during the start only on a drive of this computer (bundle AX-9.5a): one on
  the network is not opened, and the window says "<path> is on the network and was not opened at start; Open
  database opens it." A database of the command line that is not on this computer is taken as given; KeePassXC's
  tool says so when it is not there.
- **PW-4.2** The master password is asked in a notice whose field hides what is typed (the shared `OverlayInput`
  gains a hidden form for it). A wrong password says "The password does not open mine" and asks again.
- **PW-4.3** Lock (Ctrl+L, after ten minutes without a key, a setting, and at once when Windows locks, the user switches or disconnects, or the computer sleeps, security audit S-18): the panes are cleared, the password
  dropped, the unlock notice shown. Closing the window locks it. Nothing of the database reaches the window, a
  field or the clipboard after the lock (the review of 2026-11-27): a run of the tool that ends after the window
  locked, after another database was opened or after this one was unlocked again is dropped where every run comes
  back (`Cli`, the entry's read, the password's Generate), each by the count of unlocks it started under. Until
  then a password asked for with Ctrl+C just before the lock was put on the clipboard after it, where the lock's
  own clearing had already passed, and a generated password could land in the unlock notice's field. The review's
  second pass of the same day: the unlock itself and a new database's making were outside that count. With the
  password of one database typed and another database opened (Ctrl+O) while the tool worked, the first one's
  answer made it the window's under the other's unlock notice; and Windows locking during an unlock did nothing,
  since no password was held yet, so the database was open afterwards. Now the window waits for the tool, and for
  a backup's copy, in one way (`PassForm.Tool`), which gives no answer when the count has moved; an unlock is
  counted as it is asked for; and Windows' lock counts whatever the window's state. An unlock whose answer was
  dropped by a lock shows the unlock notice again, with "Not unlocked: the window was locked while KeePassXC's
  tool was answering. Type the master password again." `PassWindowTests` holds that no wait goes around the one way.
  The review's third pass of the same day: that sentence comes only when the window really locked since the
  unlock was asked (Ctrl+L or Windows' own lock, counted apart) and no later unlock was asked (`PassLocks`, L1);
  until then the password entered twice while the tool was slow dropped the first answer, said the window had been
  locked though it had not, and left that notice over the database the second unlock opened. And everything the
  window holds of a database is forgotten in one place (`ForgetDatabase`: the password, the tree, the group shown,
  this unlock's backup, the Recycle Bin known and seen, the entries read and being read, the undo steps, the
  selection, a copied password), by Lock, by opening another database and by an unlock that is made (M6: a new
  database made from an unlocked window kept the other database's undo steps, so Ctrl+Z ran them on the new one).
  `PassWindowTests` holds the list of those fields against the window's class, so that a new field is placed.
- **PW-4.4** axPass never keeps a copy of the database or of any entry on disk but the backups of PW-4.5, which are
  the encrypted file itself.
- **PW-4.5 Backups** (asked 2026-10-24): before the first change after each unlock, the `.kdbx` file is copied as it
  is into a folder beside it, "mine backups" next to mine.kdbx (the user's choice, so that a synced database's backups
  sync too), named with the time ("mine 2026-10-24 15-30-05.kdbx"); the newest 20 are kept. A change is refused when
  its backup cannot be made. Session, Back up now makes one at once; Session, Show backups in axFile opens the folder. A
  backup opens like any database (Ctrl+O), with the master password it had then.
- **PW-4.6 A sensitive app** (`Dispatch.App.Holds`, the bundle's `mcp.md` MC-4.6, 2026-12-03): axPass records no
  announcement for a report, so a report from it carries its commands and notices alone, no AI tool opens it, and a
  field it marks secret is never shown to one. Its door to axKit Tools is in the window's memory, closed at every start: Session,
  Open this window to axKit Tools (T) asks first, a list over the window as every question is ("Open this window to
  axKit Tools?", Read, Read and control, Read the details, Cancel (Escape); buttons until the closing look at
  d24044ba), and only then does the window serve the tools; Session, Close this window to axKit Tools (T), or closing the window,
  closes it again (in the axKit menu's axKit Tools until the second look at 15d63a62, which holds one item in their
  place now, This app is sensitive: its door to axKit Tools is in the Session menu, saying that and nothing else). The
  switches of the standard apps, Read on for all apps among them, never open it. Round 2 of the lock-down
  (2026-12-03): Copy user name and Copy password, in the entry's menu and the field's, are never run by an AI tool
  (MC-4.6), so no tool puts a password on the clipboard; nor is Open URL (the closing look at d24044ba, L5: the
  entry's address goes to the browser, and a question names the entry, not the address); New entry, New group, Rename and Change are asked of the
  user before an AI tool's run, as an act is (MC-7.3), since each writes to the database; Windows locking, a switch of
  user or a remote session ending closes the door (MC-4.6).

## 5. The engine (PW-D1)

- **PW-5.1** `keepassxc-cli.exe`, found in KeePassXC's install folder first (Program Files, which only an administrator can write), then at a path the user sets (Options) or on the PATH, those two only when Windows finds the file signed, the signature holding, and the signer KeePassXC's own publisher (`AxKit.Core/Signatures`, `KeePassCli.SignedByKeePassXC`, the names in `KeePassCliTexts.Publishers`; security audit S-19 and `repairs.md` R-55: a program planted where the user can write would receive the master password, and a valid signature of some other publisher does not make it the tool). A file refused for its signer is logged with the signer's name.
  Without it, the notice "KeePassXC is not installed" offers Install KeePassXC now (bundle AX-2.9, one
  administrator prompt) and its download page; once installed, the unlock notice follows.
- **PW-5.2** One process per command, the database's path and the entry's path as arguments, the master password as
  the first line of standard input, `-q` so the prompt goes nowhere (read from the tool's source, kdbx-notes 7). The
  commands: `ls -R -f` for the groups and entries, `show` (without `-s`, so the password stays hidden) for an entry's
  fields (and `show -s -a Password` for a copy, PW-5.4), `add`, `edit`, `mkdir`, `mv`, `rm`, `generate`, `db-create`.
- **PW-5.3** Every command runs off the UI thread (bundle rule 3); the panes say "Reading mine…" while the list is read.
- **PW-5.4** A copy of the password (Ctrl+C) reads that one password from the tool at the moment of the key
  (`show -s -a Password <entry>`) and puts it on the clipboard marked private (`AxKit.Forms/PrivateClipboard`: the
  formats password managers set, so that Windows clipboard history, the cloud clipboard and axClip keep no copy), then
  clears it after 30 seconds, when the window locks and when it closes, unless something else was copied meanwhile
  (the clipboard's sequence number, never a second read of the password). The user name (Ctrl+B) goes the same way,
  without the clearing. Until 2026-10-24 the tool's own `clip` copied it, which on Windows sets none of those marks
  (security audit S-15, the user's decision).

## 6. axPass's part of the shared shape

- **PW-6.1 The fields** are KeePass's standard ones in this order: Title (`text`), UserName (`username`), Password
  (`password`), URL (`text`), Notes (`longtext`); then the entry's custom attributes, read only (Enter: "Change it in
  KeePassXC"). Ctrl+N, F2 and Delete have no command in the fields (the knock; item-apps.md IA-5.3). **A field cannot be emptied here** (2026-11-21):
  the tool's `edit` takes an option with an empty value as not given (`kdbx-notes.md` section 8), so axPass does not
  start it for such a change and says "URL cannot be emptied here: KeePassXC's tool takes an empty value as no
  change. Empty it in KeePassXC's own window"; the field keeps its value. For the same reason a value written into
  an empty field cannot be taken back: Ctrl+Z says "Not undone: Notes: …. Notes cannot be emptied here: …" once
  and passes over that change, so that the next Ctrl+Z reaches the one before it (`EntryFields.Emptied`,
  `CannotEmpty`; until then the user heard the tool's own "Not changing any field for entry …", or nothing, and the
  field stayed). A need the tool cannot meet is said, not worked around (PW-D1).
- **PW-6.2 The two extra types.** `username` reads and changes as `text`. `password` reads "hidden"; F7 (read in full) on it
  reads it as hidden too; Enter changes it in a hidden field, with Generate (Alt+G) filling it from `generate` (20
  characters, upper and lower case, digits, signs), and asks a typed one twice. Ctrl+Z does not bring an old password
  back: axPass never knew it.
- **PW-6.3 The row summary** (IA-6): the title, and the user name once the entry has been read ("Gmail, sam"): `ls`
  gives titles only, and each entry is read with `show` when it is first selected, off the UI thread.
- **PW-6.4 Delete** moves the entry or the group to KeePass's Recycle Bin group (`rm` or `rmdir`, which make the group
  on first use); Ctrl+Z moves an entry back with `mv`; a group cannot come back that way (the tool moves entries only), so
  Delete on a group asks first and says that KeePassXC's own window brings it back. In the Recycle Bin, Delete removes
  for good after a question, since the tool asks none. A title cannot hold a slash (the tool's paths have no escape).
- **PW-6.4b What axPass knows of the Recycle Bin, and says no more than** (the review of 2026-11-27; `PassBin`).
  The database marks its Recycle Bin by the group's own identity, and KeePassXC's tool prints that nowhere:
  `db-info` says whether the database has one ("Recycle bin is enabled."), `ls` lists groups by name, and `rm`
  moves an entry to the bin or, with the bin off or for an entry in it, deletes it for good, without a word under
  `-q`. Until this review axPass took the top group named "Recycle Bin" for the bin, so that in a database with
  the bin off, or with its bin under another name (made by a KeePassXC in another language), Delete removed an
  entry for good under "Moved … to the Recycle Bin; Ctrl+Z brings it back". Now:
  - *The bin is known* in one way: axPass has seen a deleted entry arrive in a group since the unlock, whatever
    that group is called. (Until the review's second pass the top group of the tool's own name for the bin,
    "Recycle Bin", was taken too when `db-info` said the database has a bin; with the real bin under another name
    beside a group of that name, an entry in the real bin was then deleted for good without the question.) So
    after each unlock the first delete of an entry inside a group asks, and from then on the group it arrived in
    is the bin. Whether the database has a bin at all is `db-info`'s line, read at each unlock and each F5; an F5
    whose `db-info` fails goes on to read the list, with the bin not known to be on, as an unlock does (F5
    stopped there until the second pass). A tool that words its line otherwise makes axPass know less and ask
    more, never the other way. The review's third pass (M7): a group is taken for the bin only when it is the
    one group that gained what was removed (`PassBin.SeenBin`; a group of the same name gaining an entry at the
    same time elsewhere, through KeePassXC's own window or a sync, made the wrong group the bin), compared with a
    listing read right before the first removal, not the tree as last read; and once the tool no longer says the
    bin is on, the bin seen counts no more and every delete asks (`Fate` passed over the tool's word once a bin
    was known, so an entry went for good under "Moved to the Recycle Bin" after KeePassXC had turned the bin off).
  - *A delete whose end is not known asks first*, Cancel the default: "Delete <name>?" with "This database has a
    Recycle Bin, but KeePassXC's tool does not say which group it is. If <name> is in it already, it is deleted
    for good, and nothing brings it back." or, where the tool did not say the database has one, "KeePassXC's tool
    does not say that this database has a Recycle Bin. It may be deleted for good, and nothing brings it back
    then." Not known is: the bin's group not known, for anything but an entry at the top of a database that has a
    bin (the top is never inside the bin). So in a new database, which has no group for the bin until the first
    delete, the first delete of an entry inside a group asks once; from then on the group it arrived in is the bin.
  - *After every delete the database is listed again*, and what is said is what the two listings show: "Moved
    <name> to the Recycle Bin; Ctrl+Z brings it back" (", the group <group>" after "the Recycle Bin" when the
    group has another name), or "Deleted <name> for good: it went to no Recycle Bin".
  - *Ctrl+Z moves an entry back only while it is the one entry of its name in the bin.* The tool reaches an entry
    by its path alone and, of two of one name, takes the first, the older one (tried, 2.8.0); so an entry that
    arrives beside another of its name says "Moved <name> to the Recycle Bin. Ctrl+Z cannot bring it back:
    another entry there is called <name>, and only KeePassXC's own window tells them apart", and before a move
    back the database is listed again: with more than one entry of the name there, or none, Ctrl+Z says "Not
    undone: Moved <name> to the Recycle Bin. The Recycle Bin holds more than one entry called <name>, or none,
    and KeePassXC's tool reaches an entry by its name alone: KeePassXC's own window moves it back", once, and
    passes over that change. The undo of a new entry or group removes it and, where that leaves it in the bin as
    the one of its name, deletes it there (until then it deleted "Recycle Bin/<name>" by name, which with an
    older entry of that name there was the older one).
- **PW-6.4a Several entries** (2026-11-22; bundle AX-8.16). Space selects an entry outside the Recycle Bin, with
  the bundle's other selection keys; the status bar counts them. A group is not selected (only KeePassXC brings a
  group back, so a group goes one at a time, after its question), nor is anything in the Recycle Bin (there Delete
  is for good, one at a time, after its question): on those Space is the edge sound. With entries selected, one
  alone too and wherever the row you are on is (bundle AX-8.16; until 2026-11-27 one selected entry was passed
  over for the row you are on), Delete moves each to the Recycle Bin, one run of the tool an entry, in the list's order, with no
  question where the bin is known (PW-6.4b; one question for all of them where it is not), as for one entry, since Ctrl+Z brings them back: "Moved 3 entries to the Recycle Bin; Ctrl+Z brings
  them back". One Ctrl+Z moves all of them back ("Undone: Moved 3 entries to the Recycle Bin"). Two selected
  entries of one name are refused before anything is moved ("Two of the selected entries are called <name>: move
  those to the Recycle Bin one at a time, so that Ctrl+Z can tell them apart"), since in the Recycle Bin the name
  is all the way back has. A run the tool refuses stops the rest; what was moved until then is said ("Moved 2 of
  3 entries …") and can be undone. The selection is given up when the group changes and when the window locks.
  Copy, Open URL, Rename and Move to a group stay on the entry you are on.

- **PW-6.5 Moving an entry** (Ctrl+M, Context, Move to a group; asked 2026-10-24): a list of the groups, the top of
  the database first and the Recycle Bin left out; `mv` to it (`/` for the top), and Ctrl+Z moves it back.
- **PW-6.6 Every change is saved at once.** axPass holds no copy of the database: each change is one run of the tool,
  which writes the `.kdbx` file before axPass says the change, so there is nothing to save and nothing lost when the
  window closes or locks (Ctrl+S says so). The user's worry of 2026-10-24, that saving a whole database on every edit
  might be complex, is the tool's work, not axPass's.
- **PW-6.7 Every password field says what to do** (asked 2026-10-24: the master password's field and an entry's
  read the same; then, an instruction rather than a name): "Type the master password to unlock mine", "Type a new
  password for Gmail", "Re-enter the password for Gmail", "Type a master password for the new database mine",
  "Re-enter the master password for mine".

## 7. Keys

On top of IA-3, in `AxPassKeys`:

| Key | Where | What |
| --- | --- | --- |
| Ctrl+B | anywhere | copy the user name of the selected entry |
| Ctrl+C | anywhere | copy the password; cleared after 30 seconds |
| Ctrl+Enter | on an entry of an unlocked database | copy the password, as Ctrl+C: the bundle's main action (AX-8.10, 2026-11-26); elsewhere the edge sound |
| Ctrl+U | anywhere | open the URL in the browser |
| Alt+G | in a password's notice | Generate, the notice's button (a notice holds the window's own keys) |
| Ctrl+L | anywhere | lock |
| Ctrl+O | anywhere | open another database |
| Ctrl+M | navigator, on an entry | move it to another group (PW-6.5) |

## 8. Decisions

- **PW-D1 KeePassXC's command-line tool is the engine** (plan, B-10): Argon2, ChaCha20 and the format stay KeePassXC's.
  The cost: KeePassXC must be installed, with the Visual C++ runtime its installer brings (kdbx-notes 7).
- **PW-D2 The master password lives in the window's memory while unlocked**, as a .NET string, which cannot be wiped
  on demand; it goes when the window locks or closes and the garbage collector runs. Said plainly here rather than
  promised away. It reaches the tool through a pipe, never a command line, a file or an environment variable. An
  entry's own password is read only for the moment of a copy (PW-5.4); notes, URL, user name and title, when saved,
  reach the tool as command-line arguments, which the tool has no other way to take, and which another program of the
  user's or the system's process auditing can see (security audit S-16): the user guide says so.
- **PW-D5 Filter and sort are the navigator's** (2026-11-22; bundle AX-8.17): Options → Filter… shows only the groups and entries of the level whose name contains a text, and Options → Sort by ▸ puts them by name or back in the database's own order; Ctrl+Delete in the list clears the filter. Both act on what the list shows and change nothing in the database; neither reads a field's value, so a password never takes part.
- **PW-D3 KeePass's standard fields only, in the first version**: the tool has no command that changes a custom
  attribute (its manual, kdbx-notes 6), and axPass never edits the file itself.
- **PW-D4 The clipboard is axPass's, marked private** (2026-10-24, replacing "the clipboard is cleared by the tool"): a copied password is in axPass's memory for the moment of the copy only, never for the session, and is cleared by axPass (PW-5.4).

## 9. Open questions, to settle by running the tool

- Settled by running the tool (kdbx-notes 8): the output of `ls -R -f` and `show`, `edit -p` reading the new
  password twice after the master password, the pipe, `rm` and `rmdir` moving to the Recycle Bin and deleting for
  good inside it, about 100 ms a command with AES-KDF.
- Still open: a title holding a slash; custom attributes in `show`; `clip` from a window with no console; a large
  database with Argon2, where a process per command may be slow enough to want KeePassXC's `open` mode.

## 10. Status

Built 2026-10-24 on the branch `axTask`, after KeePassXC 2.8.0 was installed and its tool tried (kdbx-notes 8); not yet
heard under NVDA. axTask's window and the item format moved to `AxKit.Forms/ItemForm` and `AxKit.Core` first (IA-D5).
