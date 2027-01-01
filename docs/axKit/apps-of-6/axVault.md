# axVault

What was decided for axVault, the app of release 6 for passwords and templates. Decided 2026-12-31 and 2027-01-01, not
built. A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules
are those of `docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench
before the build.

## What it is

- **Takes the place of** axPass and axTemplate (the maintainer, 2026-12-31).
- **No KeePass file in release 6**: axVault opens no `.kdbx`. So in release 6 it neither runs nor installs KeePassXC (the
  assistant's reading). Nothing is brought over: the user types every password in again, and the KeePass file stays as it
  is.
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): protected as a whole, closed to every program for good.
- **Keeps** (rule 7): each database in one file, with an extension of axVault's own. axVault holds databases and nothing
  beside them.
- **Leaves it**: a user name or a template the user copies, to the clipboard, and never a password; what they put in, to the
  field they are in; an entry's address, to the browser, at the user's own key (the assistant's recommendation, the
  maintainer's to change).
- **The hold** (rule 6): the open database is held by its window from opening to closing, and no program changes it.

## Databases

- **Databases alone**: every login, user name and template is an entry in a database. One database can be the default, where
  a new entry goes when none is open.
- **Encrypted or not**: a database may be unencrypted only while it holds templates alone. As soon as it holds a password or
  a user name it is encrypted. An unencrypted one works from sign-in with no password (the maintainer, 2026-12-25).
- **The database is the unit**: no entry and no group is encrypted or locked by itself. A template that needs the password is
  moved into an encrypted database (the maintainer, 2026-12-25).
- **Discoverable or hidden**, set for each database. Discoverable: the titles of its entries are kept unencrypted and show
  while it is locked. Hidden: only the database's own title shows, and the titles of its entries not until it is unlocked.
  In both, everything else of an entry is encrypted, and using one asks for the master password. A new database starts
  hidden, and making it discoverable says first that other programs can read the titles on the disk (the assistant's).
- **No database here is ever offered** to an AI or another program.
- **One master password** is that of all of axKit, and axKit checks it itself (the maintainer, 2026-12-25). It is made in
  axSettings.
- **The commands** New, Add from elsewhere, Remove from the list, Encrypt, Remove encryption, Lock and Export a copy stand in
  Actions, under the names every app uses. New opens a form that asks for the database's place every time (the
  maintainer, 2026-12-25).
- **A window with an unlocked database** is said to be in use (the maintainer, 2026-12-25).
- **An encrypted file that is gone, or was put back as an older copy**, is said, and nothing in it opens until the user
  accepts it or restores a backup (the maintainer, 2026-12-30; bundle AX-11.25).
- **Old master passwords** is a database of its own, with an entry for each earlier master password. It always has the mark
  "Ask for the master password before deleting". A file that still has an earlier password asks for the present one alone:
  axKit takes the earlier one from this database, opens the file and gives it the present one (the assistant's).

## The window

- **The whole of it**: axVault holds the passwords and the templates. It starts on the databases. Right goes into one; a
  locked one asks for the master password, and for how long. Enter opens an entry, and F8 reads the rest. Ctrl+L locks, and
  so does Windows when it locks.
- **On an entry** Ctrl+C copies the user name, and on a template the template. Ctrl+Enter does nothing, as in the search over
  another program. Ctrl+N makes a new entry.
- **Ctrl+Shift+N** makes a new container where the user is: a database in the list of databases, a group inside a database.
  It says what it is making.
- **Ctrl+M** moves an entry to another section.
- **What a row says** is set in each database: names with commas, from title, user name, address, group and date of change.
  The title always comes first, and a password is never allowed. At first an entry says its title and user name, and a
  template its title and how many lines it has.
- **F9** says, in this order: the database's short name; locked, or the minutes until it locks; the rows, and how many are
  selected; the filter and the order; and the full path of its file last (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The list of notifications** (Shift+F12) never holds a title or a user name (the assistant's).
- **The menus** keep the strict order of the groups, with Exit always last. In the search window Hide is last (the
  assistant's reading).

## Passwords

- **No password ever touches the clipboard.** A password goes by a path of its own, written straight into the password field
  the user came from. Where the field cannot be written, axVault says so and offers to read the password aloud, and nothing
  else is tried.
- **It goes in only by a key of its own**, and only into a field that says it is a password field (the maintainer,
  2026-12-25).
- **A password is never spoken**, but at that offer and by the command below, in the field where it is typed.
- **Typing one**: the password of an entry is typed once. The master password is typed twice, when it is made and when it is
  changed.
- **The command to hear it** is in every field where a password is typed. It reads what was typed letter by letter, from
  sounds kept in memory (the maintainer's idea), so that no speech program gets the words, and only when its key is
  pressed. It says first that it will be heard aloud. Both fields of the master password have it. The sounds are all of one
  length, are joined in memory and wiped after; a sign without a sound is said as "other character" (the assistant's).

## The switches of a field

- **Every field of a database has switches** for what may be done with it: copied, said in a row, searched, put into another
  program, read by AI and programs, shown in a picture. They are set in the database's configuration. The kinds password,
  user name and template are ready-made starts of these switches. So a template may be copied and a password not. axList
  has none of this.
- **For a password the switch for copying is locked off.** It is there, and says why it cannot be turned on. No row says a
  password either.
- **The switch for AI and programs** does not open a protected app, which axVault is (the assistant's reading).

## From any program

- **Ctrl+Shift+Slash** opens a search, which shows templates and passwords in one list. Every database takes part in it, and
  no switch takes one out; a hidden one shows only its title until it is unlocked.
- **Its keys**: Enter puts in the template or the user name, and Ctrl+Shift+Enter the password. Shift+Enter puts the template
  around the text that was selected. Ctrl+C copies a template or a user name, and never a password. Ctrl+Enter does
  nothing. Ctrl+N makes a new template from the selected text. Where that text is selected in a window of a protected app,
  axVault's own among them, it asks first, starting on No. "Copied" is said as the word alone.
- **Replacing a short name at once goes**, and the key it had, since Enter puts the template over what is selected. So does
  the key that made a new template.
- **What a row of the search says**: the entry's title, its database, the kind of database, then an extra word that is set in
  each database. A setting of axVault says what is spoken and in which order, by names with commas. The title stays first,
  and a password is never allowed (the assistant's).
- **axVault never watches what is typed.** A program that reads every key, to put in a text as its short name is typed, would
  see every password; the maintainer refused it as too invasive (2026-12-19).
- **No Insert template in other windows**: this key alone takes the command's place, in axKit's own windows too. No other
  window has such a command in its menus. In axEdit the commands that insert a link, a table, a code block or a template
  go; the templates here take their place.

## Deleting

- **Delete archives**, and Ctrl+Z brings back (bundle AX-8.20). Ctrl+Delete deletes as Delete does, and Clear filter is a menu
  command with no key.
- **The mark "Ask for the master password before deleting"** can be turned on for one thing: a database or a single entry
  here, a list in axList, a workflow, a conversation kept in axAI. It is off until it is turned on. The master password is
  asked when the thing is deleted for good, also while it is unlocked, and never for a move to Archived. axFile asks too
  where such a file is deleted there. Other programs cannot be stopped.

## Built-in workflows

All eight:

1. Find a login, use it, and lock.
2. Keep your first password.
3. Change an entry and take the change back.
4. Delete something and get it back.
5. Write a template with a place for the caret.
6. Put a template into what you are writing.
7. Encrypt a database and keep a copy elsewhere.
8. Log in to a web page.

## After release 6

axKit's own handling of the KeePass format, in stages, with the aim that KeePassium Pro on a phone can use the same file. A
`.kdbx` file is then one kind of database here, and nothing of axKit's own goes into it (the maintainer, 2026-12-25).

## Not settled

- Where the sounds of the letters come from, and their voice, which the maintainer chooses by ear. Windows' newer voice is
  ruled out for the typed words, since it writes them into a trace.
- Whether a template can hold a secret from another entry, and how.
