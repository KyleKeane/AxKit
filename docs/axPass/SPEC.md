# axPass — Specification

axPass is an app of the axKit bundle (`docs/axKit/SPEC.md`): a KeePass password database (`.kdbx`) read and changed in
a window NVDA reads well, for a blind developer who uses the NVDA screen reader. It is an item app: its window, keys
and field types are the shared ones of `docs/axKit/item-apps.md` (cited as IA-n.m and not repeated), and section 6
there is the one table of where axPass and axList differ. This document holds only what is axPass's own. Asked by
the user on 2026-10-24 ("start building both apps"); the format and the tool are in `docs/axPass/kdbx-notes.md`.
Requirements are numbered `PW-n.m` and decisions `PW-Dn`. In
axPass's code and documents, "SPEC.md" means this file.

## 1. Summary

An **access layer** for KeePassXC (bundle AX-11): titled "axPass, access layer for KeePassXC"; before the first unlock and before Session, New database, the consent notice (AX-11.4); Not now says "Not connected to KeePassXC. Enter unlocks".

One database per window. The navigator is its groups and entries, moved through as axList moves through lists and
items: Right into a group, Left back up, Enter or Tab to an entry's fields (Ctrl+Tab, Ctrl+Shift+Tab and F6 switch the
panes too, the bundle's keys, AX-8.2). An entry's fields are KeePass's own: Title,
UserName, Password, URL and Notes, read "UserName, user name, sam" and "Password, password, hidden". Ctrl+B copies
the user name and Ctrl+C the password, which the clipboard loses again after 30 seconds. Ctrl+L locks: the window
forgets the master password and shows only the notice that asks for it.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: axVault, joined with axTemplate at layer e of phase 3, in release 6 (`docs/axTemplate/SPEC.md`, section 9).
- **No KeePass file in release 6** (the maintainer, 2027-01-01): axVault opens no `.kdbx`. So in release 6 it neither runs
  nor installs KeePassXC (the assistant's reading). Nothing is brought over: the user types every password in again, and
  the KeePass file stays as it is (the maintainer, 2027-01-01).
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): protected as a whole, closed to every program for good.
- **Keeps** (rule 7): each database in one file, plain or encrypted, with an extension of axVault's own. axVault holds
  databases and nothing beside them (the maintainer, 2027-01-01).
- **Leaves it**: a value the user copies, to the clipboard, and never a password; one they put in, to the field they are in; an entry's
  address, to the browser, at the user's own key (the assistant's recommendation, theirs to change).
- **The hold** (rule 6): the open database is held by its window from opening to closing, and no program changes it.

**The window of release 6.** The maintainer's walk through axVault of 2027-01-01, approved and not built; it is heard once
more on the bench before the build. It is written here for axPass and axTemplate both. The sections below tell what is
built today; where they say otherwise, this list is what is built next.

- **The whole of it** (the maintainer, 2027-01-01): axVault holds the passwords and the templates. It starts on the
  databases. Right goes into one; a locked one asks for the master password, and for how long. Enter opens an entry, and
  F8 reads the rest. Ctrl+L locks, and so does Windows when it locks.
- **Databases alone** (the maintainer, 2027-01-01): every login, user name and template is an entry in a database. One
  database can be the default, where a new entry goes when none is open.
- **Discoverable or hidden**, set for each database (the maintainer, 2027-01-01). Discoverable: the titles of its entries are
  kept unencrypted and show while it is locked. Hidden: only the database's own title shows, and the titles of its entries
  not until it is unlocked. In both, everything else of an entry is encrypted, and using one asks for the master password.
  A new database starts hidden, and making it discoverable says first that other programs can read the titles on the disk
  (the assistant's). No database here is ever offered to an AI or another program.
- **No password ever touches the clipboard** (the maintainer, 2027-01-01): a password goes by a path of its own, written
  straight into the password field the user came from. Where the field cannot be written,
  axVault says so and offers to read the password aloud, and nothing else is tried.
- **On an entry** in axVault's own window Ctrl+C copies the user name, and on a template the template. Ctrl+Enter does
  nothing, as in the search over another program (the maintainer, 2027-01-01).
- **A password is never spoken** (the maintainer, 2027-01-01), but for the one command below, in the field where it is
  typed.
- **From any program** (the maintainer, 2027-01-01): Ctrl+Shift+Slash opens a search. Enter puts in the template or
  the user name, and Ctrl+Shift+Enter the password. Shift+Enter puts the template around the text that was selected.
  Ctrl+C copies a template or a user name, and never a password. Ctrl+Enter does nothing there. Ctrl+N makes a
  new template from the selected text. Replacing a short name at once goes, since Enter puts the template over what is
  selected.
- **The switches of a field** (the maintainer, 2027-01-01): every field of a database has switches for what may be done with
  it: copied, said in a row, searched, put into another program, read by AI and programs, shown in a picture. They are
  set in the database's configuration. The kinds password, user name and template are ready-made starts of these
  switches. axList has none of this.
  - For a password the switch for copying is locked off. It is there, and says why it cannot be turned on (the maintainer,
    2027-01-01). No row says a password either, as the two points below say.
  - The switch for AI and programs does not open a protected app, which axVault is (the assistant's reading).
- **What a row says** is set in each database (the maintainer, 2027-01-01): names with commas, from title, user name,
  address, group and date of change. The title always comes first, and a password is never allowed. As planned at first,
  an entry says its title and user name, and a template its title and how many lines it has.
- **What a row of the search says** (the maintainer, 2027-01-01): the entry's title, its database, the kind of database,
  then an extra word that is set in each database. A setting of axVault says what is spoken and in which order, by names
  with commas. The title stays first, and a password is never allowed (the assistant's).
- **Typing a password**: the password of an entry is typed once. The master password is typed twice, when it is made and
  when it is changed (the maintainer, 2027-01-01).
- **The command to hear it** (the maintainer, 2027-01-01) is in every field where a password is typed. It reads what was
  typed letter by letter, from sounds kept in memory (the maintainer's idea), so that no speech program gets the words,
  and only when its key is pressed. It says first that it will be heard aloud. Both fields of the master password have it.
- **Ctrl+Shift+N** makes a new container where the user is: a database in the list of databases, a group inside a
  database. It says what it is making (the maintainer, 2027-01-01).
- **Ctrl+M** moves an entry to another section (the maintainer, 2027-01-01).
- **Deleting**: Delete archives, and Ctrl+Z brings back (bundle AX-8.20). Ctrl+Delete deletes as Delete does, and Clear
  filter is a menu command with no key (the maintainer, 2027-01-01).
- **The mark "Ask for the master password before deleting"** (the maintainer, 2027-01-01) can be turned on for one thing: a
  database or a single entry here, a list in axList, a workflow, a conversation kept in axAI. It is off until it is turned
  on. The master password is asked when the thing is deleted for good, also while it is unlocked, and never for a move to
  Archived. axFile asks too where such a file is deleted there. Other programs cannot be stopped.
- **Old master passwords** (the maintainer, 2027-01-01) is a database of its own in axVault, with an entry for each earlier
  master password. It always has the mark above.
- **F9** says, in this order: the database's short name; locked, or the minutes until it locks; the rows, and how many are
  selected; the filter and the order; and the full path of its file last (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The list of notifications** (Shift+F12) never holds a title or a user name (the assistant's).
- **The menus** keep the strict order of the groups, with Exit always last (the maintainer, 2027-01-01). In the search
  window Hide is last (the assistant's reading).
- **Built-in workflows**, all nine (the maintainer, 2027-01-01):
  1. Find a login, use it, and lock.
  2. Keep your first password.
  3. Change an entry and take the change back.
  4. Delete something and get it back.
  5. Write a template with a place for the caret.
  6. Put a template into what you are writing.
  7. Have a short name replaced by a whole text.
  8. Encrypt a database and keep a copy elsewhere.
  9. Log in to a web page.

## 2. Goals and non-goals

- **G1 Read and use passwords by ear.** Find an entry (type-to-find, Ctrl+F), copy its user name and password, open
  its URL.
- **G2 Change them.** Add, rename, edit and archive entries and groups; generate a password.
- **G3 Never reimplement the format.** KeePassXC's command-line tool reads and writes the file (PW-D1); axPass never
  decrypts it itself. This is what is built. It is superseded by the maintainer's decisions of 2026-12-23 to
  2026-12-25, not built (section 10, "Decided and not built"): axKit's own handling of the KeePass format takes
  the place of KeePassXC's program after 6, in stages.
- **G4 Keep the secret secret.** The password is never spoken, never shown, never written to a file by axPass, and
  never passed on a command line.
- **Non-goals for the first version.** Key files and hardware keys, attachments, one-time codes (TOTP), entry history,
  custom attributes changed in the app (they are read and shown), merge, a browser extension, auto-type.

## 3. Scenarios

1. `axpass C:\Vault\mine.kdbx`: the notice "Unlock mine", the field "Type the master password to unlock mine" whose
   text NVDA reads as stars. Type it, Enter: "mine, 3 items, Email, group, 4 items" (a level counts its groups and
   entries together, as items).
2. Right on Email: "Email, 4 items, Gmail". Ctrl+B: "Copied the user name of Gmail". Ctrl+C: "Copied the password
   of Gmail; the clipboard clears in 30 seconds".
3. Tab: "Fields of Gmail, Title, text, Gmail". Down: "UserName, user name, sam", "Password, password, hidden".
   Enter on Password: the notice "New password for Gmail" with a hidden field and a Generate button.
4. Ctrl+L: "Locked"; the unlock notice in place of the panes.

## 4. Opening, the password, locking

- **PW-4.1** axPass opens the `.kdbx` file of its command line, or the one it had last, or asks with the Windows
  file picker (Session, Open, Ctrl+O). A new database is Session, New: a file name, then the master password twice.
  The database it had last is looked at during the start only on a drive of this computer (bundle AX-9.5a): one on
  the network is not opened, and the window says "<path> is on the network and was not opened at start; Open
  database opens it." A database of the command line that is not on this computer is taken as given; KeePassXC's
  tool says so when it is not there.
- **PW-4.1a** A new database over an existing one never costs the old one: KeePassXC's tool makes the new file under
  a name of its own beside the place chosen, and only once it is made is the old database copied into its backups
  (PW-4.5) and the new file put in its place. When the tool fails, or the copy cannot be made, the old database is as
  it was and nothing half made is left.
- **PW-4.2** The master password is asked in a notice whose field hides what is typed (the shared `OverlayInput`
  gains a hidden form for it). A wrong password says "The password does not open mine" and asks again.
- **PW-4.3** Lock (Ctrl+L, after ten minutes without a key, a setting, and at once when Windows locks, the user switches or disconnects, or the computer sleeps, security rules SR-89 and SR-90): the panes are cleared, the password
  dropped, the unlock notice shown. Closing the window locks it. Nothing of the database reaches the window, a
  field or the clipboard after the lock: a run of the tool that ends after the window
  locked, after another database was opened or after this one was unlocked again is dropped where every run comes
  back (`Cli`, the entry's read, the password's Generate), each by the count of unlocks it started under. Otherwise
  a password asked for with Ctrl+C just before the lock would be put on the clipboard after it, where the lock's
  own clearing had already passed, and a generated password could land in the unlock notice's field. The unlock
  itself and a new database's making are inside that count: otherwise, with the
  password of one database typed and another database opened (Ctrl+O) while the tool worked, the first one's
  answer would make it the window's under the other's unlock notice; and Windows locking during an unlock would do
  nothing, since no password was held yet, so the database would be open afterwards. The window waits for the tool, and for
  a backup's copy, in one way (`PassForm.Tool`), which gives no answer when the count has moved; an unlock is
  counted as it is asked for; and Windows' lock counts whatever the window's state. An unlock whose answer was
  dropped by a lock shows the unlock notice again, with "Not unlocked: the window was locked while KeePassXC's
  tool was answering. Type the master password again." `PassWindowTests` holds that no wait goes around the one way.
  That sentence comes only when the window really locked since the
  unlock was asked (Ctrl+L or Windows' own lock, counted apart) and no later unlock was asked (`PassLocks`);
  otherwise the password entered twice while the tool was slow would drop the first answer, say the window had been
  locked though it had not, and leave that notice over the database the second unlock opened. And everything the
  window holds of a database is forgotten in one place (`ForgetDatabase`: the password, the tree, the group shown,
  this unlock's backup, the Recycle Bin known and seen, the entries read and being read, the undo steps, the
  selection, a copied password), by Lock, by opening another database and by an unlock that is made, so that a new
  database made from an unlocked window never keeps the other database's undo steps for Ctrl+Z to run on the new one.
  `PassWindowTests` holds the list of those fields against the window's class, so that a new field is placed.
- **PW-4.4** axPass never keeps a copy of the database or of any entry on disk but the backups of PW-4.5, which are
  the encrypted file itself.
- **PW-4.5 Backups** (the user's ask of 2026-10-24): before the first change after each unlock, the `.kdbx` file is copied as it
  is into a folder beside it, "mine backups" next to mine.kdbx (the user's choice, so that a synced database's backups
  sync too), named with the time ("mine 2026-10-24 15-30-05.kdbx"); the newest 20 are kept. A change is refused when
  its backup cannot be made. Session, Back up now makes one at once; Session, Show backups in axFile opens the folder. A
  backup opens like any database (Ctrl+O), with the master password it had then.
- **PW-4.6 A sensitive app** (`Dispatch.App.Holds`, the bundle's `mcp.md` MC-4.6): axPass records no
  announcement for a report, so a report from it carries its commands and notices alone, nothing opens it through axKit
  Tools, and a field it marks secret is never shown through them. Its process asks Windows to leave its memory,
  the master password among it, out of a crash report, the first statement of its `Run` (security rule SR-85),
  through the shared piece every app that holds a secret in memory calls since 2026-12-25 (bundle AX-11.14a). Its door to axKit Tools is in the window's memory, closed at every start: Session,
  Open this window to axKit Tools (T) asks first, a list over the window as every question is ("Open this window to
  axKit Tools?", Read, Read and control, Read the details, Cancel (Escape)), and only then does the window serve the
  tools; Session, Close this window to axKit Tools (T), or closing the window, closes it again. The window's title
  ends in the door's state, "(axKit Tools: none)" while it is closed (bundle AX-9.6). The axKit menu's
  axKit Tools holds, in place of those two items, one item, This app is sensitive: its door to axKit Tools is in
  the Session menu, saying that and nothing else. The switches of the standard apps, Read on for all apps among
  them, never open it. Copy user name and Copy password, in the entry's menu and the
  field's, are never run through axKit Tools (MC-4.6; the lock-down's second round, 2026-12-03, the assistant's, which
  the maintainer can turn back), so no tool puts a password on the clipboard; nor is Open URL (the
  entry's address goes to the browser, and a question names the entry, not the address); New entry, New group,
  Rename, Change, Undo and Move to a group are asked of the user before a run through axKit Tools, as an act is
  (MC-7.3), since each writes to the database; so is Refresh (F5), which writes nothing but runs KeePassXC's tool
  with the master password on its input, a program started (MC-D7; 2026-12-16); Undo undoes the last step wherever it was, so its question names no
  entry and its Yes is not refused because the selection moved: it says the step it takes back by the step's own
  words ("It sends: nothing; it takes back: ..."), and its Yes is refused if the newest step's words changed (MC-7.3a). Windows locking, a switch of user, a remote session ending or the computer going to sleep closes
  the door (MC-4.6), and so does every lock of the database (Lock, Ctrl+L; the idle lock; Windows locking or the
  computer going to sleep), whether or not one was open, and every time the window lets go of the database it held
  (another database opened, a new one made once its file is named, an unlock made), by the same code and words in the log as the window's hide:
  "The door to axKit Tools closed: the database locked", "...: another database opened", "...: a database unlocked",
  or Windows' own cause; the title says
  "(axKit Tools: none)" again, so that no program reads a database, or the same one after an unlock, before the
  user opens the door anew. An unlock, or another database opened or made, that closed a door the user had opened
  says so once, "axKit Tools closed": the unlock after the level, in its one announcement ("test, 3 items, Email,
  group, 1 item. axKit Tools closed"), another database after what NVDA reads of its notice's field, queued and never
  over it (and said all the same if no notice is open by then). With no door open nothing of it is said, and a lock, Windows' lock or the computer's sleep says nothing of it. Each notice of the window is kept in the recent actions by fixed words, never by its title, which names
  an entry, a group or the database: "Unlock a database", "KeePassXC is not installed", "Delete several entries?",
  "Delete a group?", "Delete an entry?", "Move the group", "Delete for good", "Move an entry", "New entry",
  "New group", "Type it again", "New password for an entry", "Master password for a database" and "Error"
  (`SensitiveRecordTests`). When KeePassXC's tool fails, axPass's log holds fixed words and the tool's exit code,
  never the tool's own words, which can name an entry: "An entry could not be read: KeePassXC's tool ended with
  code 1", "A new database could not be made: KeePassXC's tool ended with code 1"; the tool's words are shown in the
  window alone. A full path in an exception's text (a backup or the clipboard that failed, through the window's error
  notice) is written as its kind and its name's length, as the bundle's log writes every path, unless Options,
  Developer, Detailed log is on (bundle AX-5.1a); the log can still hold a file's bare name there and in the updater's line of a restart, which names the arguments the app starts again
  with; its start line counts the arguments without writing them ("arguments: 1, not written"), and a command line
  it cannot start on is logged without its message,
  so the database's path given at the start stays out. No line of axPass's log goes into a report, in either form,
  or into Copy diagnostics (bundle reports.md RP-4.2), and Recently closed keeps "axPass" alone, without the
  database (bundle AX-9.4): choosing it starts axPass as its own start does, on the database used last. Windows
  leaves the window out of every picture of the screen (bundle AX-11.14, the maintainer's answer of 2026-12-14): a
  screenshot, screen sharing and a recording of the screen show what lies behind it (a black area on Windows before
  version 2004), so a sighted helper who looks at a shared screen does not see what it shows; NVDA reads it as before.
  Its title still shows on the taskbar, in Alt+Tab and in Task View, naming the database, its path and the open group,
  and so do its menus' drop-downs, the Windows file pickers and, if it is open, NVDA's Speech Viewer with what is spoken.

## 5. The engine (PW-D1)

- **PW-5.1** `keepassxc-cli.exe`, found in KeePassXC's install folder first (Program Files, which only an administrator can write), then at a path the user sets (Options) or on the PATH, those two only when Windows finds the file signed, the signature holding, and the signer KeePassXC's own publisher (`AxKit.Core/Signatures`, `KeePassCli.SignedByKeePassXC`, the names in `KeePassCliTexts.Publishers`; security rule SR-70: a program planted where the user can write would receive the master password, and a valid signature of some other publisher does not make it the tool). A file refused for its signer is logged with the signer's name.
  Without it, the notice "KeePassXC is not installed" offers Install KeePassXC now (bundle AX-2.9, one
  administrator prompt) and its download page; once installed, the unlock notice follows.
- **PW-5.2** One process per command, the database's path and the entry's path as arguments, the master password as
  the first line of standard input, `-q` so the prompt goes nowhere (read from the tool's source, kdbx-notes 7). The
  commands: `ls -R -f` for the groups and entries, `show` (without `-s`, so the password stays hidden) for an entry's
  fields (and `show -s -a Password` for a copy, PW-5.4), `add`, `edit`, `mkdir`, `mv`, `rm`, `generate`, `db-create`.
  **Every path is given from the top**: the tool gets each entry's and group's path with a slash in front
  (`/Email/Gmail`, `/Bank one`; the top itself, a move's destination, is `/`), made in one place
  (`KeePassCli.AsPath`, the mark `KeePassCliTexts.Root`). Without it the tool looks for a bare title in every
  group, so that with no "Bank one" at the top `show "Bank one"` printed `Email/Bank one`, and an entry could not
  be added at the top while a group held its title; with it each command reaches the top alone (tried, 2.8.0,
  kdbx-notes 8). A name that starts with "-" is so never read as an option either (security rule SR-72). The
  slash is the tool's: no row, title or sentence of axPass's has it. Where the tool refuses a command, its own
  words are shown as they are (`CliResult.Why`; no text of the tool's is matched or changed, root rule 12), so a
  path in them is shown as axPass sent it, with the slash: "Could not find entry with path /Email/Bank one."
- **PW-5.3** Every command runs off the UI thread (bundle rule 3); the panes say "Reading mine…" while the list is read.
- **PW-5.4** A copy of the password (Ctrl+C) reads that one password from the tool at the moment of the key
  (`show -s -a Password <entry>`) and puts it on the clipboard marked private (`AxKit.Forms/PrivateClipboard`: the
  formats password managers set, so that Windows clipboard history, the cloud clipboard and axClipboard keep no copy), then
  clears it after 30 seconds, when the window locks and when it closes, unless something else was copied meanwhile
  (the clipboard's sequence number, never a second read of the password). The user name (Ctrl+B) goes the same way,
  without the clearing. The tool's own `clip` is not used: on Windows it sets none of those marks (security
  rule SR-83; the user's decision, 2026-10-24, PW-D4).

## 6. axPass's part of the shared shape

- **PW-6.1 The fields** are KeePass's standard ones in this order: Title (`text`), UserName (`username`), Password
  (`password`), URL (`text`), Notes (`longtext`); then the entry's custom attributes, read only (Enter: "<name> is changed in
  KeePassXC's own window"). Ctrl+N, F2 and Delete have no command in the fields (the knock; item-apps.md IA-5.3). **A field cannot be emptied here**:
  the tool's `edit` takes an option with an empty value as not given (`kdbx-notes.md` section 8), so axPass does not
  start it for such a change and says "URL cannot be emptied here: KeePassXC's tool takes an empty value as no
  change. Empty it in KeePassXC's own window"; the field keeps its value. For the same reason a value written into
  an empty field cannot be taken back: Ctrl+Z says "Not undone: Notes: …. Notes cannot be emptied here: …" once
  and passes over that change, so that the next Ctrl+Z reaches the one before it (`EntryFields.Emptied`,
  `CannotEmpty`), rather than the user hearing the tool's own "Not changing any field for entry …", or nothing, with
  the field unchanged. A need the tool cannot meet is said, not worked around (PW-D1).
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
- **PW-6.4b What axPass knows of the Recycle Bin, and says no more than** (`PassBin`).
  The database marks its Recycle Bin by the group's own identity, and KeePassXC's tool prints that nowhere:
  `db-info` says whether the database has one ("Recycle bin is enabled."), `ls` lists groups by name, and `rm`
  moves an entry to the bin or, with the bin off or for an entry in it, deletes it for good, without a word under
  `-q`. axPass never takes a group for the bin by its name: in a database with the bin
  off, or with its bin under another name (made by a KeePassXC in another language), Delete would remove an entry
  for good under "Moved … to the Recycle Bin; Ctrl+Z brings it back". So:
  - *The bin is known* in one way: axPass has seen a deleted entry arrive in a group since the unlock, whatever
    that group is called. The top group of the tool's own name for the bin, "Recycle Bin", is not taken for it,
    not even when `db-info` says the database has a bin: with the real bin under another name beside a group of
    that name, an entry in the real bin would be deleted for good without the question. So
    after each unlock the first delete of an entry inside a group asks, and from then on the group it arrived in
    is the bin. Whether the database has a bin at all is `db-info`'s line, read at each unlock and each F5; an F5
    whose `db-info` fails goes on to read the list, with the bin not known to be on, as an unlock does. A tool
    that words its line otherwise makes axPass know less and ask more, never the other way. A group is taken for
    the bin only when it is the one group that gained what was removed (`PassBin.SeenBin`; otherwise a group of
    the same name gaining an entry at the same time elsewhere, through KeePassXC's own window or a sync, would make
    the wrong group the bin), compared with a listing read right before the first removal, not the tree as last
    read; and once the tool does not say the bin is on, the bin seen counts no more and every delete asks
    (`PassBin.Fate` never passes over the tool's word, so that no entry goes for good under "Moved to the Recycle
    Bin" after KeePassXC turned the bin off).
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
    the one of its name, deletes it there (never "Recycle Bin/<name>" by name, which with an older entry of that
    name there would be the older one).
- **PW-6.4a Several entries** (bundle AX-8.16). Space selects an entry outside the Recycle Bin, with
  the bundle's other selection keys; the status bar counts them. A group is not selected (only KeePassXC brings a
  group back, so a group goes one at a time, after its question), nor is anything in the Recycle Bin (there Delete
  is for good, one at a time, after its question): on those Space is refused, the refused sound and the window's words for the row (a group of twins' own words, the
  item window's "Nothing to select here" where it has none), and a Shift key pressed on such a row whose range
  reaches no entry that can be selected is refused the same way, nothing moving. With entries selected, one
  alone too and wherever the row you are on is (bundle AX-8.16; never the row you are on in a selected entry's
  place), Delete moves each to the Recycle Bin, one run of the tool an entry, in the list's order, with no
  question where the bin is known (PW-6.4b; one question for all of them where it is not), as for one entry, since Ctrl+Z brings them back: "Moved 3 entries to the Recycle Bin; Ctrl+Z brings
  them back". One Ctrl+Z moves all of them back ("Undone: Moved 3 entries to the Recycle Bin"). Two selected
  entries of one name are refused before anything is moved ("Two of the selected entries are called <name>: move
  those to the Recycle Bin one at a time, so that Ctrl+Z can tell them apart"), since in the Recycle Bin the name
  is all the way back has. A run the tool refuses stops the rest; what was moved until then is said ("Moved 2 of
  3 entries …") and can be undone. The selection is given up when the group changes and when the window locks.
  Copy, Open URL, Rename and Move to a group stay on the entry you are on.

- **PW-6.5 Moving an entry** (Ctrl+M, Context, Move to a group; the user's ask of 2026-10-24): a list of the groups, the top of
  the database first and the Recycle Bin left out; `mv` to it (`/` for the top), and Ctrl+Z moves it back.
- **PW-6.6 Every change is saved at once.** axPass holds no copy of the database: each change is one run of the tool,
  which writes the `.kdbx` file before axPass says the change, so there is nothing to save and nothing lost when the
  window closes or locks (Ctrl+S says so). Saving a whole database on every edit is the tool's work, not axPass's.
- **PW-6.7 Every password field says what to do** (the user's ask of 2026-10-24: an instruction rather than a
  name, so that the master password's field and an entry's do not read the same): "Type the master password to unlock mine", "Type a new
  password for Gmail", "Re-enter the password for Gmail", "Type a master password for the new database mine",
  "Re-enter the master password for mine".
- **PW-6.8 Two or more entries of one name in one group** (found 2026-11-27 with the tool, 2.8.0). The tool lists
  them as as many lines of one path and reaches an entry by its path alone, so of them it reaches only the first
  (kdbx-notes 8); KeePassXC's own window, a move onto a title and a new title onto one make them. axPass shows them
  as one row that says so and acts on neither (`PassTwins`, the words; `PassTree.Count`, the listing's lines):
  - *The row* ends with how many share the name: "Bank one, 2 entries of this name". Search and type-to-find reach
    it as any other row; the group's count and the level's count the listing's lines, so that a group holding two
    of one name and one other is "3 items".
  - *The fields kept* of an entry, read when it was first selected, never show under another entry's row: every
    listing the window takes in (F5, the unlock, after every change; `TakeTree`) drops them for every path it holds
    more than once and for every path the listing before it held more than once, so that once one of two is renamed
    in KeePassXC and F5 pressed, the one left is read again rather than shown with fields that may be the other's;
    a read that comes back for a path the latest listing shows as shared is not kept; and Ctrl+Z reads its entry
    again only after a listing read after its runs, and only for a path that listing shows once.
  - *The detail pane* shows no field of either entry, not even one read before the second appeared, and nothing
    is read with `show`: one line, "Two entries are named Bank one in this group. KeePassXC's tool reaches only
    the first, so axPass shows and changes neither. Rename one of them in KeePassXC, then press F5." ("Three
    entries", by the count, in words up to nine, then in figures; "none of them" for "neither" from three on).
  - *Every command that would read or change the entry is refused there*, with the refused sound and "Not done:
    two entries are named Bank one here. Rename one in KeePassXC, then press F5.", before KeePassXC's tool is
    started and before any question: Copy password (Ctrl+C, Ctrl+Enter, the Entry and Field menus), Copy user name
    (Ctrl+B), Open URL (Ctrl+U), Move to a group (Ctrl+M), Rename (F2, said in place of the rename box, and a new
    Title from the detail pane), Delete (also a selected entry that came to share its name since it was selected,
    and, against the listing Delete reads right before it removes, an entry that has come to share its name since
    the list was last read: the list is shown again as it is), a change of a field and of the password, and Space,
    since such a row is not selected. A command that asks before it runs asks again where the answer is taken, since
    a listing taken in meanwhile (F5's) may have made the row such a one: Move to a group at the group chosen, the
    password at the password set; Delete at its own fresh listing, a field and a rename at their saving. A run of
    any of them through axKit Tools is refused the same way.
  - *axPass makes none itself*: F2 and the Title field refuse a title another entry of the group has already, the
    box kept open, in New entry's words: "There is an entry called Bank one here already" (the tool's `edit -t`
    would take it without a word, kdbx-notes 8); New entry and Move to a group refused such a name before.
  - *Ctrl+Z* of a change whose way back reaches an entry by a path two entries now share says "Not undone:
    Renamed Bank one. Two entries are named Bank one there now, and KeePassXC's tool reaches only the first of
    them" once and passes over that change, as one the tool cannot take back (PW-6.1); the Recycle Bin's own rule
    for its entries is PW-6.4b's, unchanged. So does Ctrl+Z of a move back (of Move to a group, or from the
    Recycle Bin) into a group that holds an entry of the name now, which would make two of one name there:
    "Not undone: Moved Bank one to Other. There is an entry called Bank one in Email already" ("at the top of the
    database" for the top), before anything is moved.
  - What is shown is the list as last read: two of one name made in KeePassXC's own window after it are found at
    F5, and by Delete's own listing.
- **PW-6.9 Two or more groups of one name in one group** (found 2026-12-18 with the tool, 2.8.0). The tool's `mkdir`
  refuses a second group of a name, but two deletes of groups of one name make two in the Recycle Bin, and a `merge`,
  a sync and KeePassXC's own window make them anywhere. The tool lists them as as many lines of one path, each followed
  by what it holds, and cannot tell them apart: the group's path reaches the first (`ls`, `rmdir`, and `add`, `mkdir`
  and `mv` into it), while a path under it reaches whichever of them holds the first entry or group of that path
  (kdbx-notes 8). axPass shows them as one row that says so, is not entered, and acts on neither, nor on anything in
  them (`PassTwins`, the words; `PassTree.TwinGroupOf`, the group of two a path is or lies in, at any depth):
  - *The row* ends with how many share the name: "Bank, 2 groups of this name", with no count of what they hold. The
    row is one, and the level's count and the count of the group they are in count them as the groups they are, as
    the listing's lines (PW-6.8's count): a group holding two groups of one name is "2 items", since its removal
    takes both with all they hold.
  - *Enter and Right* do not go in: the refused sound and "Not opened: two groups are named Bank here. Rename one in
    KeePassXC, then press F5." ("three groups", by the count, in words up to nine, then in figures).
  - *The detail pane* shows one line: "Two groups are named Bank in this group. KeePassXC's tool cannot tell them
    apart, so axPass shows and changes neither, nor anything in them. Rename one of them in KeePassXC, then press F5."
    ("none of them" for "neither" from three on), and no entry's name and no count of what they hold.
  - *Nothing in them is shown*: no row (the row is not entered; a level shown that becomes such a group, or lies in
    one, at F5 or after a change, is left for the level its row is in), nothing found by Find or type-to-find (both
    look at the level shown alone, where only the row itself is), no group of them, or in them, in Move to a group's
    list; the fields kept of an entry read before are dropped by the listing that shows the two (`TakeTree`), and a
    read that comes back for a path in them is not kept.
  - *Every command that would send the tool the group's path, or a path in it, is refused*, with the refused sound and
    "Not done: two groups are named Bank here. Rename one in KeePassXC, then press F5.", before the tool is started
    and before any question: on the row, Rename (F2), Delete (the Recycle Bin's own two groups of one name too, where
    `rmdir` would delete the first for good), Move to a group (and the copies, Open URL and Space, which say the same
    in place of "Select an entry first" or the edge sound); the row's group, or one in it, as the group chosen for Move
    to a group, asked again at the answer; New entry and New group where the level shown is, or lies in, such a group,
    at the key and again at the answer; and, for an entry in such a group (a notice answered after a listing showed
    the two), a change of a field and of the password, a rename, a move, the copies, Open URL and Delete (against
    its own fresh listing too). Ctrl+Z of a change whose way back sends a path that is, or lies in, such a group (the
    entry or group it acts on, or the group a move goes back into) says "Not undone: Renamed Gmail. Two groups are
    named Email there now, and KeePassXC's tool cannot tell them apart" once and passes over that change; the undo
    of a new entry or group leaves it where its removal put it when that is in such a group. An entry deleted into a
    group that is, or lies in, such a group (two groups called Recycle Bin) is said as one that shares its name there
    (PW-6.4b's "Ctrl+Z cannot bring it back: …"), and no way back is kept for it (`PassBin.Outcome`). A run of any of them
    through axKit Tools is refused the same way.
  - axPass makes none outside the Recycle Bin: New group refuses a name the group holds ("There is a group called Bank
    here already"), and the tool's `mkdir` refuses it too; the tool has no command that renames or moves a group. A
    group deleted while the Recycle Bin holds a group of its name joins it there as the second of the name (PW-6.4's
    delete, unchanged), which this point then holds.

## 7. Keys

On top of IA-3, in `AxPassKeys`:

| Key | Where | What |
| --- | --- | --- |
| Ctrl+B | anywhere | copy the user name of the selected entry |
| Ctrl+C | anywhere | copy the password; cleared after 30 seconds |
| Ctrl+Enter | on an entry of an unlocked database | copy the password, as Ctrl+C: the bundle's main action (AX-8.10); elsewhere the edge sound |
| Ctrl+U | anywhere | open the URL in the browser |
| Alt+G | in a password's notice | Generate, the notice's button (a notice holds the window's own keys) |
| Ctrl+L | anywhere | lock |
| Ctrl+O | anywhere | open another database |
| Ctrl+M | navigator, on an entry | move it to another group (PW-6.5) |

## 8. Design decisions

- **PW-D1 KeePassXC's command-line tool is the engine** (plan, B-10): Argon2, ChaCha20 and the format stay KeePassXC's.
  The cost: KeePassXC must be installed, with the Visual C++ runtime its installer brings (kdbx-notes 7). Superseded,
  not built (section 10, "Decided and not built"): KeePassXC's tool stays the engine of a `.kdbx` only until axKit's
  own handling of the format replaces it, after 6; the engine stays one place of its own (root rule 12).
- **PW-D2 The master password lives in the window's memory while unlocked**, as a .NET string, which cannot be wiped
  on demand; it goes when the window locks or closes and the garbage collector runs. Said plainly here rather than
  promised away. It reaches the tool through a pipe, never a command line, a file or an environment variable. An
  entry's own password is read only for the moment of a copy (PW-5.4); notes, URL, user name and title, when saved,
  reach the tool as command-line arguments, which the tool has no other way to take, and which another program of the
  user's or the system's process auditing can see (security rule SR-82): the user guide says so.
- **PW-D5 Filter and sort are the navigator's** (bundle AX-8.17): Options → Filter… shows only the groups and entries of the level whose name contains a text, and Options → Sort by ▸ puts them by name or back in the database's own order; Ctrl+Delete in the list clears the filter. Both act on what the list shows and change nothing in the database; neither reads a field's value, so a password never takes part.
- **PW-D3 KeePass's standard fields only, in the first version**: the tool has no command that changes a custom
  attribute (its manual, kdbx-notes 6), and axPass never edits the file itself.
- **PW-D4 The clipboard is axPass's, marked private** (the user's decision, 2026-10-24; not the tool's own clearing): a copied password is in axPass's memory for the moment of the copy only, never for the session, and is cleared by axPass (PW-5.4).

## 9. Open questions, to settle by running the tool

- What running the tool settled is kdbx-notes 8.
- Still open: a title holding a slash; custom attributes in `show`; `clip` from a window with no console; a large
  database with Argon2, where a process per command may be slow enough to want KeePassXC's `open` mode.

## 10. Status

Built: everything sections 4 to 7 describe, on the item window `AxKit.Forms/ItemForm` and the item format of
`AxKit.Core` (IA-D5), against KeePassXC's tool as tried with KeePassXC 2.8.0 (kdbx-notes 8). What every NVDA pass
found is `docs/axKit/nvda-test-record.md`; what is owed a hearing is what `tools\owed.ps1` prints.

**Decided and not built** (the maintainer's decisions of 2026-12-23 to 2026-12-25; `docs/axKit/plan.md`, the
permissions' statement 79 and "The decisions of 2026-12-25"; bundle SPEC.md AX-11.25). Nothing above changes until
each is built; each is designed first, for his review.

1. axPass is a protected app (`docs/axKit/trust.json`), and its master password becomes the one master password of
   all of axKit: it unlocks the protected store, which is built in layer d of phase 3 in axKit's own sealed format
   (one sealed file for each database, the items in today's JSON item format, an export to plain JSON by the
   user's hands). The store itself checks that password, so the unlock needs neither KeePassXC nor a KeePass
   database. A KeePass database keeps its own password.
2. The database is the one unit of stored data (his answers of the evening of 2026-12-25 to the analysis of
   axPass's model; bundle SPEC.md AX-11.25, `docs/axKit/trust.json`, "Stored data"). A database is encrypted or
   it is not, and an encrypted one is locked or unlocked. No folder and no item has a state, and there is no
   third state: finer control is another database. A database that is not encrypted is one plain file, a zip of its items
   (2026-12-31). The field
   type password inside a database stays as PW-6.2 has it, hidden everywhere. The words plain, locked and
   private as three states of an item, written earlier that day, are dropped.
3. Who reads an unlocked database, when the master password is asked and the type of every unlock (this
   operation, the session, a timed choice) are bundle SPEC.md AX-11.25 and AX-11.13, and `docs/axKit/trust.md`
   names which apps are protected; axPass keeps only its own part: a password field stays hidden from axHelp's
   text, and neither reads a KeePass database until axKit handles that format itself (point 5).
4. The sitting on the databases of 2026-12-25 (`docs/axKit/plan.md`, "The sittings before layer a, held
   2026-12-25"): a window with an unlocked database is in use ("Bank unlocked. Window in use: programs are
   refused until you lock it."), the database commands (New, Add from elsewhere, Remove from the list,
   Encrypt, Remove encryption, Lock, Export a copy) stand in Actions with the same names in every app, a New
   database opens a form that asks its place every time, and an encrypted database is one sealed file (AX-11.25).
   The words of a database's row and of its password prompt are left to his ear.
5. After 6 (his answer of 2026-12-25): axKit's own handling of the KeePass format, which takes the place of
   KeePassXC's program (G3 and PW-D1 above are superseded by it), aimed at compatibility with KeePassium Pro on a
   phone, in stages. A `.kdbx` is then one kind of database in axVault.
6. The join of axPass and axTemplate, as axVault at layer e, is written once, in `docs/axTemplate/SPEC.md`,
   section 9 (point 1 there). It is an app of its own on the item window, no part of axFile. The analysis written for
   that merge assumed that KeePassXC's program stays the engine of a KeePass database; point 5 replaces that
   assumption wherever it is read. Its rule that nothing of axKit's own goes into a `.kdbx` file stays, as a rule
   of the format. Three of its questions he answered on the night of 2026-12-25, yes to each (the table of
   trust, axPass): Replace at once never pastes a field of the type password; a password goes in only by a key
   of its own, and only into a field that says it is a password field; and each database has two opt-ins, one
   for the search key and one for Replace at once, both off at first.
7. Moved out of 6 on 2026-12-25, proposed and never decided: the query language by which axTemplate, axWorkflow
   and axHelp would ask axPass for a password's value (the table of trust, PR-1).
8. This takes back the rule of 2026-12-02 that axKit does not encrypt its own data (`docs/axKit/road-to-6.md`,
   section 4, decision 8).
9. One meaning per key for every entry of axVault (2026-12-31): Enter opens it, Ctrl+N makes one, and Delete archives it.
   Ctrl+Enter was to copy its main value; since a password never goes to the clipboard, it does nothing, and Ctrl+C copies
   the user name or the template (the maintainer, 2027-01-01; "In 7"). A template's browser is opened
   from the menu.
