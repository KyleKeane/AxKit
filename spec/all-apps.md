# What holds in every app

What is true of every app of release 6 and has no other place: no rule with a check (`docs/axKit/rules.json`), no
security rule (`docs/axKit/security.json`), no piece (`docs/axKit/pieces.md`) and no row of a table
(`src/AxKit.Core/Contracts`) tells it. Where one of them says otherwise, it wins and the row here is mended.
**Decided, not built.**

One row is one fact, named by its number. A new row takes the next number under its heading, and a number is never
given to another fact. "The assistant's" marks what the maintainer was told and has not decided. `AllAppsPageTests`
holds the form of this page.

## 1. What axKit is

- 1.1 axKit is one self-contained program file, AxKit.exe, that holds every app, made for a blind developer who uses
  the NVDA screen reader. Nothing else has to be installed, and a download carries the .NET runtime once, about 70 MB.
- 1.2 axKit has one version, one installer, one update and one About for all its apps.
- 1.3 One process shows one window, so that each window is apart on the taskbar, in Alt+Tab and for NVDA.
- 1.4 No window has tabs: one window holds one file, one folder or one conversation. A tab would need its own state,
  close, title and status, and keys that change their meaning under the user's fingers.
- 1.5 An app adds only its data (what the rows or the text are, how they are read and written), its commands on them,
  its keys as rows of `KeyTable`, and its talk with the program under it through that program's one place.
- 1.6 Two apps on one type of window differ in those four alone. Any other difference is removed, or stands in the
  app's page with its reason.
- 1.7 An access layer is an interface with clear boundaries over an outside program, which does what it does on its
  own terms.
- 1.8 axKit says of each app in plain words what it does and who answers for what. The apps over another program are
  not listed apart.
- 1.9 A local app works as it is installed: nothing more to install, nothing to sign in to.
- 1.10 No local app needs a connected app or an outside program to do its own work. An app over a program may hand a
  result to a local app, as the user's own opening of it would. The one exception is a step of a workflow that runs a
  command, which axTerminal runs.
- 1.11 No feature costs an app speed or reliability for an ornament.
- 1.12 No hidden threshold decides what axKit does: a number may put things in order, never choose. A limit or a
  waiting time that is kept stands in `NumberTable`.

## 2. Names

- 2.1 The bundle is axKit, and so is its command. An app's name is ax in lower case and one word with a capital, an
  acronym in capitals. Both are written so wherever a person reads or hears them, since a screen reader then says them
  right.
- 2.2 In code a project, a folder and a class of an app begin with Ax (AxFile). The program file and axKit's folders
  of application data are written AxKit; its folder in Documents is axKit.
- 2.3 A file or a folder named after an app carries the app's present name in the app's own case (axFile.log), since
  that is what a screen reader says in a list of files.
- 2.4 A name typed in any case finds its app: in the Start menu, the list of commands, axOpen and a console. Code that
  tells the apps apart by name ignores case.
- 2.5 Only an app's own name and word start it. A name an app had before is no command and no alias, and any other
  word starts nothing.
- 2.6 The icon of each app shows the letter A and the app's own letter, in a colour of its own.
- 2.7 The door of a window to other programs is called axKit Tools, a name without the word AI.

## 3. Starting, the title and closing

- 3.1 Nothing of the bundle stands between the user and an app: every app is found by its own name in axOpen's search.
- 3.2 AxKit.exe and an app's word start that app. Everything after the word goes to the app unchanged.
- 3.3 AxKit.exe with `--help` or `--version` answers for all of axKit and lists the apps' words. An app's word with
  `--help` gives that app's usage text.
- 3.4 Started through a link of another name, the program starts the AxKit.exe beside it with the same arguments, lets
  it take the front and ends: every window runs as AxKit.exe.
- 3.5 An app started by its name, from axOpen or the Start menu, always opens empty. Only the keys that are for it
  take the text selected in the program in front.
- 3.6 A window's title says what is open, then the app's name, then the full path, and ends in "Permissions: <mode>".
  With nothing open the app's name takes the first place.
- 3.7 No build gives a window a permission its title cannot say.
- 3.8 The Session menu of every window that programs can reach has the checked item Programs may ask this window, so
  that the state is heard without being changed.
- 3.9 A close that a program asked for never discards unsaved work: the window asks as at the user's own close, and
  only the user answers.

## 4. Files and what is kept

- 4.1 A window reads the file or the database it lets the user edit into memory and is its one writer from opening to
  closing, against every program, axKit's own included.
- 4.2 One editor at a time. The unit is what one Save writes: an item of a list, an open file, a setting.
- 4.3 The user holds that unit from the first change until they save or discard it. No time ends it.
- 4.4 A second axKit window on a thing that is open is read-only: it says that the thing is open in another window and
  offers to go there.
- 4.5 Nothing under axKit in Documents is needed for axKit to run. Deleting any of it breaks nothing: what an app
  needs lies where the user does not go, and what it needs there it writes again, in plain code, with no network and
  no AI.
- 4.6 Where the user's Documents is synced, axKit's folder there is synced with it, by the user's own setup. axKit
  makes no request for it.
- 4.7 axKit never makes itself the default program for a kind of file, a choice Windows keeps for the user. An app is
  registered for its kinds of file, and its guide says how to choose it.
- 4.8 Every history that axKit keeps has a command that clears it.
- 4.9 Clear recent files and folders says how many entries there are, asks, starting on No, and then says how many
  went. With none it says so and asks nothing.

## 5. Deleting and taking back

- 5.1 Ctrl+Z goes back through everything done since the window was opened, with no limit of steps, and to nothing of
  an earlier window. Two exceptions: axVault forgets the steps at the lock, and axClipboard as its window hides.
- 5.2 A deleted file goes to the Recycle Bin, a deleted item to the archive of its list or database, and Ctrl+Z brings
  either back.

## 6. What a program changes in a window

- 6.1 The thing the user is on, or one with unsaved changes, changes only by the window's own commands, each heard as
  it runs. In a document that thing is the whole file, so a change of a passage is always a command.
- 6.2 A program changes any other item of the same database at once, under the window's permission. The window makes
  the change and writes it, says it and logs it, and Ctrl+Z takes it back. The user's row, caret and focus stay.
- 6.3 Which of the two holds is decided by where the user is, never by what the screen shows.
- 6.4 No such change waits in axInbox.
- 6.5 Only the user's own actions are remembered. What a program's call changes in a recent list, a speed, a place or
  a sort is never written, so that no program plants what the user meets at the next start.
- 6.6 No program's Undo brings back what the user's own hands cleared or removed, or what a form cleared at the user's
  answer.
- 6.7 A text or a selection that a program places where the user's own next key will send it or act on it is judged by
  what that key does, not as an edit.
- 6.8 A kept command line that a program proposed says so in its row for good.

## 7. What is asked and said

- 7.1 Whatever asks more than one thing for one action is one form, never one question after another.
- 7.2 A command that makes a new thing with properties that can be set opens a form for them. The exception is a new
  item of axList, which is typed in place.
- 7.3 A command that copies a named thing says what it copied by its name, never its value.
- 7.4 No key does nothing in silence: a key that changes nothing has its sound or its words. The few that stay silent
  stand in a closed list, each with its reason.

## 8. The rules of the keys

The keys are in `KeyTable`. These are the rules its rows follow.

- 8.1 What a combination means comes from the keys held with it, whatever the key, so that a key never learnt can be
  guessed.
- 8.2 The fewest rules with the fewest exceptions, and still what a user of Windows expects where a habit exists. A
  key that does not fit is moved to fit, and an exception that stays has its reason.
- 8.3 A key alone moves and reads where the user is. Shift with it goes the other way, or selects as it moves.
- 8.4 Ctrl with a letter acts on what the user is on. Ctrl+Shift with the same letter is its reverse or its wider
  form.
- 8.5 Ctrl with a number is the window's own numbered action, and Ctrl+Shift with it the reverse.
- 8.6 Alt with a letter is a menu, or a button of a dialog. Alt with a number or a symbol has no use.
- 8.7 Ctrl with an arrow moves by the unit, and Ctrl+Shift by its parent. Ctrl with a page key goes to the start or
  the end of the parent.
- 8.8 Alt with an arrow moves the thing itself, and Alt+Shift its parent. With a page key the thing, or with Shift its
  parent, goes first or last.
- 8.9 In a field of one line with choices under it, and in the fields of axTerminal and axFile's address, nothing can
  be moved: there Alt with an arrow opens what is offered or goes a level in or out.
- 8.10 A function key alone says or shows, and Shift with it is the reverse or another form. Four do something else:
  F2 renames, F3 finds the next, F4 sends a report and F5 refreshes.
- 8.11 Ctrl+Shift with Space or a punctuation key works from any program, and no other key does. Ctrl+Alt and
  Windows+Alt are never used.
- 8.12 Ctrl+N makes a new one of what the window holds.

## 9. Colours and the size of the text

- 9.1 Every window takes Windows' colours, light, dark or high contrast, and Windows' font. No app sets a colour of
  its own; the one thing that does is the theme, a file of the user's.
- 9.2 The user can set the font. As it grows, the parts of a window keep their share of it, with word wrap and scroll
  bars.
- 9.3 The theme is for the sighted helper who reads beside a blind user, and for a user with low vision who needs a
  contrast of their own. Without the file a user keeps the colours of Windows and loses nothing.
- 9.4 The theme is colours alone: no image, no gradient, no animation, no gallery of themes and no window to pick one.
- 9.5 A colour is drawing only. The theme changes nothing a screen reader says, and painting it moves no focus and is
  never announced.
- 9.6 A theme file that is missing, is not JSON or is not of the theme's format paints nothing. That is logged once
  for a window and never spoken unasked.
- 9.7 The theme never paints a control that is off, which keeps the grey text of Windows.
- 9.8 While the high contrast of Windows is on, the theme is not painted: who turned it on chose the colours in
  Windows, and a theme over it would undo that choice.

## 10. Secrets and the protected apps

- 10.1 Data is private from the other programs of this account only while it is locked by a secret the user types, the
  master password.
- 10.2 Every app starts and works without the master password. It is asked only after the user's own key, in the app
  they are in, as they open something encrypted: never at a start and never at a program's request. A password
  question that arrives by itself is not axKit's.
- 10.3 axKit puts no secret and no selected text on the command line it starts a program with: the system can record
  one, and every program of the user's can read it.
- 10.4 A protected app has no Permissions form and no role, and no form opens it to programs. Its title says
  "Permissions: closed".
- 10.5 Nothing a protected app holds, shows or says reaches a program, so there is no question about sending a secret,
  and none is added. What passes all the same is named in `docs/axKit/apps-of-7.md`, rule 11, and nowhere else.
- 10.6 A protected app says in one sentence what it protects against and what not: programs that ask axKit are
  refused, and a program running as the user can read an unlocked app.
- 10.7 Until the content of a protected app is encrypted, that sentence says so too: closed to programs, and not
  encrypted yet.
- 10.8 The apps that ask Windows to leave their memory out of a crash report (`security.json`, SR-85 and SR-124) are
  every protected app, and axTerminal for what is sent to a shell without being recorded.

## 11. Agreements and permissions

- 11.1 No two agreements are joined in one where a yes allows different things.
- 11.2 No agreement starts on yes.
- 11.3 An agreement is not asked again, and never counts for more than its words said.
- 11.4 The caution about an AI is never part of a yes that is remembered.
- 11.5 What is asked for each folder is never asked once for all of axKit.
- 11.6 A no to an agreement is never written: nothing was agreed, so it is asked again at the next use of what it
  guards.
- 11.7 Every change of a permission, or of Ask, is said in the window it is for and logged, whoever made it, the
  user's own hands among them.
- 11.8 A program has agency when it can take an action whose consequences cannot be undone, or one that acts directly
  on another program.

## 12. The logs

- 12.1 Each line of a log has the time, the level and the process id, so that two windows that write one log are told
  apart.
- 12.2 A log turned off stops at once in every open window and in the background process: the switch is read again
  before each write, and what still waits is dropped.
- 12.3 Every line of every log passes one place before it is written, which takes the paths out. A path inside an
  error's own text is treated as one the code named.
- 12.4 That place takes a path whole: the profile folder and the Program Files folders first, so that a name with a
  space leaves no word behind; a path in quotes to its closing quote, where a quote before a letter belongs to the
  name; a path without quotes to its first space.
- 12.5 The names axKit gives its own files are no user's data and are written. A file directly in axKit's folder of
  settings, of this computer or of the program is written as that folder and its name; one deeper as the folder, its
  first folder, and the kind and the length of the last part.
- 12.6 The installer's log follows the same rule. What the installer prints to the console the user started it in
  keeps the paths whole.

## 13. When something fails

- 13.1 A request of axKit's own that fails costs no more than a missing update or a report that waits. Nothing else
  depends on one.
- 13.2 A database that is not found where it was stays in the app's list, is said as missing, and is never removed by
  itself.
- 13.3 An encrypted file that is gone, or that came back as an older copy, is said, and nothing in it opens until the
  user accepts it or restores a backup.
- 13.4 The installer's first line names the version it installs, whether over an earlier one, and the versions of
  Windows and PowerShell. A failure names the line and the statement where it stopped.
- 13.5 Where the background process cannot be started again after an install, that is said, and the install still
  counts as done.

## 14. Where axKit comes from

- 14.1 axKit comes two ways, and both are kept: from the Microsoft Store, whose package declares the entries, the
  aliases, the kinds of file and the start at sign-in, and which the Store installs, updates and removes; and from
  GitHub, with axKit's own installer and update.
- 14.2 The section on installing comes first in the README and names both ways.
- 14.3 The Store signs its copy. The program of the GitHub release is not signed for Windows, which every release's
  notes say, and Smart App Control may refuse it. The release key signs the zip, which is what an update checks.
- 14.4 The zip, the installed folder and the Store's package each carry the licence, the notice, the privacy page and
  the third-party notices beside the program, from one list.
- 14.5 axAI connects to and runs Claude Code in every copy of axKit, the Store's too.

## 15. Installing

- 15.1 The installer of the GitHub copy installs for the current user alone, into AxKit under Programs in the local
  application data, and never asks for an administrator.
- 15.2 install.cmd is the one file a user runs. Beside an extracted release it installs that folder; downloaded alone
  it fetches the newest release, checks its signature and installs it.
- 15.3 The installer keeps no list of the apps of its own: it asks the program for its table (`AxKit.exe apps`, as
  JSON) and writes every entry from the answer.
- 15.4 The installed folder keeps that answer as a file, so that an uninstall can remove every entry when the program
  itself cannot be started.
- 15.5 An entry in the Start menu is called axKit and the app's name, so that the entries stand together and a search
  finds the app by its own word. The Store allows eight a package; which eight is not chosen.
- 15.6 Each app has a console command of its name, and axKit one: files of one line in `.local\bin` of the user's
  profile, which work in cmd and in PowerShell. In the Store's package they are aliases.
- 15.7 Windows' list of installed apps has one entry for all of axKit, with its version, its publisher and its
  uninstall.
- 15.8 Each app stands by itself in Windows' Open with for the kinds of file it opens.
- 15.9 File Explorer's menu has one submenu, Open with axKit, on a folder, on a folder's background and on a file. It
  lists the apps that open that thing, from the one table of the apps, in the order of their names.
- 15.10 An install first removes what every earlier way of installing left: the program's folder, the Start menu
  entries, the console commands, File Explorer's keys, the entries of kinds of file, those at sign-in and the one in
  Windows' list of apps. It touches no settings and nothing the user made.
- 15.11 What an earlier version left is removed by names written out in the installer, each one, never by a pattern
  made from today's apps.
- 15.12 The installer says what it found of an earlier version. It stops a running copy only where that copy runs from
  the installed folder or an earlier version's, and never starts an earlier one again.

## 16. Updating

- 16.1 An update puts the new files in the place of the old in the installed folder, and removes there what the new
  version does not ship.
- 16.2 An update writes every entry again, so that Windows' list of installed apps shows the new version.

## 17. Uninstalling

- 17.1 An uninstall removes everything the install made and keeps the settings, the logs and everything under
  Documents.
- 17.2 It ends with one sentence that names what it left and where, each folder by its full path: "axKit was removed;
  it left your settings and logs in <folder> and <folder>, and what you made in <Documents>\axKit."
- 17.3 Only a switch of its own removes axKit's two folders of application data as well, and the closing sentence then
  says so. Nothing of axKit's ever removes the folder axKit in Documents.
- 17.4 While any copy of the program still runs, from any folder, an uninstall with that switch stops before it
  removes anything, since the copy holds the settings and the logs.
- 17.5 The uninstall that Windows' Settings starts keeps the settings. The switch does nothing without an uninstall,
  and says so.
- 17.6 A folder that could not be removed whole is named with the reason and stays in the list of what was left, and
  the uninstall ends as failed: "<folder> was not removed whole; part of it stays: <reason>".
- 17.7 A failure that nothing handles says "axKit was not removed: <reason>".
- 17.8 The folder of the console commands stays on the user's search path for commands, since it may hold other
  programs' commands (the assistant's).

## 18. What axKit cannot hold off

- 18.1 axKit holds limits on what axKit itself does. What a program or an AI reaches around it, the user's files or
  another program's windows, it cannot stop.
- 18.2 What a program or an AI does with what it read through axKit is its own, under its maker's terms. axKit decides
  only whether it reads.
- 18.3 axKit does not guard what the user does next with what a program left in a window: a text they save, a field
  they send, an item they run an action on.

## 19. What axKit says of itself

- 19.1 axKit is presented as a person's own tools, shared as they are, never as a product or a service: no customers,
  no support, no warranty.
- 19.2 What axKit says about terms and responsibility is a plain reminder, to its maker as to anyone else, never a
  contract and never legal advice.
- 19.3 The licence's own terms, its section 7 additions among them, are never reworded as reminders.
- 19.4 The program shows one short notice that points to the licence file.
- 19.5 Every window reaches About: the version, the licence notice with its disclaimer and who is responsible for
  what, the attribution, the privacy statement, the third-party notices and the guide. The texts are inside the
  program, so they are read with the network off.
