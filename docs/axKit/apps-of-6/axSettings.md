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

## The window

- **The whole of it**: axSettings starts on one list: All of axKit, then each app, then Permissions, Agreements, Processes,
  Services and Startup programs. Right goes in, and Left goes back. F8 explains a setting. The two switches that
  stop all AI and the network stand here and in every window's menu, and are turned on again only here (the maintainer,
  2026-12-31).
- **What axKit keeps** is one page (the maintainer, 2026-12-25): each place, what it holds, its size, Open, and Delete where
  deleting breaks nothing. A button there cleans up the files of older versions: it lists them by name, asks, and then
  deletes them. axKit never deletes them by itself, but for axClipboard's old history.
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
  takes them away there.
- **Keys** are changed in one file of the user's own, which is opened from here. Each key that works from any program can be
  switched off here.
- **The master password** is made and changed here, and typed twice each time. Both fields have the command to hear it
  (`axVault.md`). When it is changed, axSettings changes it on the encrypted files and lists any that still have the
  earlier one. Earlier ones have a database of their own in axVault, Old master passwords.

## The computer

- **Processes**: what a row says is typed by the user, names with commas. At first it is the name, the memory, the processor
  use and the number (as today's axProcess does). Delete ends a program after a question that starts on
  Leave it, and Ctrl+Delete does the same.
- **Services**: a service is started and stopped. Restart service goes: the user stops it, then starts it.
- **Startup programs**: turning one on or off is one line to check, in place of two commands. Removing one no longer asks, and
  Ctrl+Z brings it back.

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
