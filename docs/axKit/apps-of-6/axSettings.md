# axSettings

What was decided for axSettings, the app of release 6 for every setting, every permission and what runs on the computer.
Decided 2026-12-31 and 2027-01-01, not built. A line without a name is the maintainer's decision of 2027-01-01; any other
says whose it is or its day. "(As today's axProcess does)" marks what stays as it is, written out here. The rules are
those of `docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench before
the build.

## What it is

- **Takes the place of** axProcess, which becomes a part of it (the maintainer, 2026-12-31): the programs running, the
  services and the programs that start at sign-in.
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): protected, the programs running included. No program reads or controls it (the
  maintainer, 2026-12-31).
- **Keeps** (rule 7): the settings, and, encrypted, the permissions and the agreements. A permission counts only on the
  computer where it was given; on another computer, or from a backup, everything starts with none. The settings start
  fresh.
- **Leaves it**: what the user ends, starts, stops or turns off, to Windows.
- **The hold** (rule 6): nothing to hold in the lists of this computer. They show what was read, until F5, and never change
  by themselves while they are read (as today's axProcess does).
- **A second start** goes to the window that is open, where the user was. axSettings starts on nothing: a file it is given is
  not opened (the assistant's).

## The window

- **The whole of it**: axSettings starts on one list: All of axKit, then each app, then Permissions, Agreements, Processes,
  Services and Startup programs. Right goes in, and Left goes back. F8 explains a setting. The two switches that
  stop all AI and the network stand here and in every window's menu, and are turned on again only here (the maintainer,
  2026-12-31). The rows Processes, Services and Startup programs each say how many they hold (the assistant's).
- **What axKit keeps** is one page, made from the data map (the maintainer, 2026-12-25): each place, what it holds, its size,
  Open, and Delete where deleting breaks nothing. axOpen's counts of use are deleted there too. They are a history: off
  at first, with a switch of its own, and kept only while it is on (the assistant's).
- **Cleaning up**: a button on that page cleans up the files of older versions. It lists them by name, asks, and then deletes
  them. axKit never deletes them by itself, but for axClipboard's old history. Among them is `github.token`, a token of
  the user's own GitHub account that axList 5.1.0 to 5.8.0 kept under the local application data (the assistant's).
- **Settings are forms**: the list leads to a page, and the page is a form. A setting that is on or off is a check box. One
  whose two values are not just on and off is a list of radio buttons.
- **On an app's own page** each setting that can follow axKit is a list of radio buttons: As axKit, with axKit's value; On;
  Off. So Delete no longer gives axKit's value back.
- **Saving**: changes count when the page is saved. Ctrl+Enter saves. Escape leaves, and asks first if something changed.
- **Options** in each app stays, and shows that app's part.
- **Ctrl+L** locks axSettings, as it locks axVault.
- **Details** are text, with no buttons.
- **F9** has the summary of the computer that F7 had: how many processes there are, how much of the memory is in use, and how
  busy the processor is (as today's axProcess does).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).

## Permissions, keys and the master password

- **Permissions and agreements**: every permission is in one place, and so are the command lines the user agreed to. The user
  takes them away there. For axAI and for axNetwork the list holds one line each that leads to their own page, since no
  protected app gives its data to another.
- **The roles** stand under "Programs may": a list of the seven, its last line "Set one by one". A role sets the permissions
  below it, and after one of them changes the list says the role with the change. A window keeps its permissions alone: a
  role is worked out from them and never stored, since a stored name could say more than they give (the assistant's
  proposal, to be heard at the walk of the form).
- **Run without asking** is turned on only behind a warning that says it is full trust, and a check box (the assistant's).
- **Keys** are changed in one file of the user's own, which is opened from here. Each key that works from any program can be
  switched off here. The test of a key is here too, and Escape closes it.
- **The master password** is made and changed here, and typed twice each time. Both fields have the command to hear it
  (`axVault.md`). One character is enough: only an empty one is refused, and there is no other rule, such as digits or
  signs.
- **When it is changed**, axSettings changes it on the encrypted files and lists any that still have the earlier one. It is
  the one exception to the rule that only an app's own window changes its files: axSettings changes the password and
  nothing else. A file that is not there at that moment keeps the earlier one.
- **The earlier one** is kept only if the user takes the offer made at the change. It is then an entry of Old master passwords,
  a database in axVault; otherwise nothing is kept.

## The computer

- **Processes**: what a row says is typed by the user, names with commas. At first it is the name, the memory, the processor
  use and the number (as today's axProcess does). Delete ends a program after a question that starts on
  Leave it, and Ctrl+Delete does the same.
- **Their order** is by memory at first, the one that uses the most first. By processor use and by name are the other two, and
  the chosen one is kept. Services and startup programs stand by name, whatever is chosen (as today's axProcess does).
- **Several at once**: Space selects processes and startup programs, and Delete acts on all the selected; for processes after
  one question (as today's axProcess does).
- **With the programs it started**: ending a program together with those is a command of its own, with a question that names
  both.
- **The window the user is in** can be ended from the list too. The question says that it is their own window and that it
  closes, and it starts on No.
- **The screen reader** is ended as any other program is, after the same question, with no word about speech.
- **Services**: a service is started and stopped. Restart service goes: the user stops it, then starts it. For one that has
  not done so after 30 seconds it is said that it is still stopping or starting. Where access is refused, it is said that
  services need administrator rights.
- **Startup programs**: turning one on or off is one line to check, in place of two commands. Removing one no longer asks.
  axSettings keeps what it removed, the entry's values or the file of the Startup folder, and Ctrl+Z writes it back.
- **The startup entries of Store apps** are rows like the others, with their state, and the same line turns one on or off (the
  maintainer, 2026-12-21). One is turned off, never removed.
- **What cannot be changed**: a startup program set for every user needs administrator rights, and is refused before anything
  is tried. One held by a policy says so and is left alone.

## Colours and sounds

The switches of the display are settings, in the submenu All of axKit at the end of Options in every window. The theme
file and the sounds folder are opened by commands of axSettings. They have no key: the menu and the list of commands
reach them. The lines here are the assistant's, as today's program does.

- **Edit theme file** opens the file in a new window of axEdit. Where there is none it is first written whole, every class
  with the word system: the editor then reads the whole list of classes to a user who cannot see the result, and a value
  is changed in place, never made up.
- **Reload theme** reads and paints the file again at once, and says one of four things: "Theme reloaded"; "Theme reloaded: 2
  values not understood," and their names; "No theme file" and the command that makes one; "No theme: the file is not a
  theme file; the log says why".
- **Open the sounds folder** shows it in axFile. Where it is missing it is made, with a list of every name a sound can have and
  what it is. A sound file put there under such a name takes the place of the built-in one, and taking it away brings the
  built-in one back (the maintainer, 2026-11-24).

## What Windows does under these lists

Learned or measured with today's axProcess, and binding for the build as `docs/axKit/pieces-measured.md` is.

1. **Protected processes**: Windows does not give the processor time of System, the antivirus and their like, and .NET throws.
   They are listed with their memory, and it is said that their processor use is not known, never 0.
2. **The memory of a process** is its working set. Task Manager's first page shows a smaller number, the private part alone.
   Neither is wrong, and the guide says so.
3. **Numbers are used again**: Windows gives the number of an ended process to a new one, and a process keeps the number of a
   parent long gone. Before an end the name is compared with the one shown. A process counts as the parent only if it
   started before the child; otherwise the programs it "started" would hold a stranger.
4. **How busy the processor is** comes from three times of Windows. The kernel's time includes the idle time, so busy is
   kernel plus user less idle, over kernel plus user.
5. **The switch of a startup entry** is a value of 12 bytes under StartupApproved, which Microsoft does not document. An odd
   first byte is off. axKit writes 02 and zeros for on, and 03, three zeros and the time for off.
6. **An entry for every user** has that switch in the computer's part of the registry, which only an administrator writes. So
   it cannot be turned off for one user alone.
7. **The name of a Store app's entry** is often a reference, `ms-resource:`, which Windows resolves through
   SHLoadIndirectString. The same call loads a file when it is handed a path, so only a reference of the package's own
   goes into it. Without a name the package's own name is shown.

## What goes

- axProcess as an app of its own, and starting in the processes.
- Alt+1, Alt+2 and Alt+3 for the three lists.
- The Hotkey settings inside the apps.
- The setting to look for updates at the start: axNetwork looks when the user asks.
- The settings of KeePass.

## Built-in workflows

All eight:

1. Find out what slows the computer, and end it.
2. See whether a service runs, and start it.
3. Keep a program from starting with Windows.
4. Make axKit as you like it, everywhere or in one app.
5. Change a key, and test it.
6. Stop AI or the network for all of axKit, and start it again.
7. Let programs into one app for good, and close it again.
8. Make your master password, unlock and lock.
