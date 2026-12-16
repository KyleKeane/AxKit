# axStart user guide

axStart is a program launcher, made for screen reader users: one key from anywhere brings up a search field, you type part of a program's name, Down and Up move through the programs that match while the caret stays in the field, and Enter starts the one you are on. The programs are the ones the Start menu has, the desktop programs and the Store apps (Settings, Calculator) alike. What you closed lately in axKit is there too. There are no web results and no suggestions.

## Install and start

axStart is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) starts axStart in the background and makes it start again each time you sign in to Windows. It has no window and no taskbar button until you press its hotkey, **Ctrl+Shift+Space**.

You can also start it from the Start menu, `axKit axStart`, or the console, `axStart`: the search field comes up, and axStart keeps running afterwards. Starting it again while it runs just brings up the field.

## Finding and starting a program

1. Press **Ctrl+Shift+Space** from any program. NVDA says "axStart (axKit Tools: none) window, Search programs and recently closed, edit". The end of the title in parentheses, as in every axKit window, says what axKit Tools may do there: none, read, or read and control once you turn them on with axKit, axKit Tools.
2. Type part of the name, for example `calc`. After a short pause axStart says the first match and how many there are: "Calculator, 1 of 2". "No programs match xyz" when nothing does.
3. **Down** and **Up** move to the next and the previous match, each said with its place: "Notepad++, 2 of 3". **Page Down** and **Page Up** move a page of matches, **Ctrl+Home** and **Ctrl+End** to the first and the last. At either end a low note sounds and nothing moves.
4. **Enter** starts the match you are on. axStart goes away and the program comes up in front.

The caret never leaves the field: you can type more, Backspace, Delete, Left and Right at any moment, and the matches follow what is typed, the first one selected again.

How matching works: every word you type must be in the name, in any order, with case and accents ignored; `win power` finds "Windows PowerShell". Names that start with what you typed come first, then names with a word that starts with it, then the rest. Among those, the programs you start most often from axStart come first.

## Getting back to what you closed

The files and folders you closed lately in axKit's windows are among the matches too, named as the Window menu's Recently closed names them: "notes.md, axDown, C:\notes\notes.md", without the end in parentheses that the window's own title had. axPass and axChatLocal are listed by their names alone, never by the database or connection they held. With nothing typed they come first, the newest first; type part of a name to find one. **Enter** opens it again in the app it was open in, **Ctrl+O** opens its folder in axFile, and **F8** says its name and "recently closed". A file that is gone is not listed.

## More keys in the field

- **Ctrl+Shift+Enter** starts the match as administrator; Windows asks first. A Store app cannot be started that way.
- **F8** says the match, its kind and where its program file is: "Notepad++, desktop program, C:\Program Files\Notepad++\notepad++.exe" or "Calculator, Store app".
- **Ctrl+O** opens the program file's folder in axFile, with the file selected.
- **F5** reads the list of programs again. axStart also reads it each time it comes up, so a program installed a moment ago is there.
- **Escape** hides axStart at once and puts you back where you were, whatever you had typed; the field is empty the next time. **Alt+F4** hides it too, and so does switching to another program.
- Pressing the hotkey while axStart shows hides it again.

## Options

- **Options, Hotkey**: press the key you want to bring axStart up, with Ctrl, Alt or the Windows key in it, then Enter. "Hotkey Ctrl+Alt+K" when it is set; "Ctrl+Alt+K is taken by another program" when another program holds it, and the old key stays. If the hotkey is taken when axStart starts, axStart shows itself once with a notice saying so, so that you can choose another.
- **Options, General, Start with Windows** (on): axStart starts in the background when you sign in.
- **Options, General, Say the first match while typing** (on): turn it off and axStart says nothing while you type; F8 says the match on demand.
- **Options, Text**: the font and its size, as in every axKit window.

## Ending axStart

axStart, **Quit axStart** ends it until the next sign-in or the next time you start it. Hiding the window does not end it.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Hide (Escape); Quit axStart; Refresh programs (F5).
- **Actions**: No actions here yet.
- **Navigation**: Nothing to move to here yet.
- **Context**: Information (F8); Open file location (Ctrl+O); Start (Enter); Start as administrator (Ctrl+Shift+Enter).
- **Options**: Check for updates at start; Edit app keys file; Hotkey; Keep a log of events; Open the sounds folder; Word said before a question; Developer (Open settings file); General (Say the first match while typing, Start with Windows); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Ctrl+Home (First match); Ctrl+End (Last match); Down (Next match); Page Down (Page down); Page Up (Page up); Up (Previous match).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## Updates

axStart offers a new axKit release as every axKit window does. An update stops axStart and starts it again in the background.

## If something goes wrong

- **The hotkey does nothing**: axStart may not be running. Start it from the Start menu, `axKit axStart`. If the field comes up with a notice that the hotkey is taken, choose another in Options, Hotkey.
- **The hotkey does nothing and starting axStart again asks a question**: when the running axStart has stopped answering, the new start says "axStart is running but does not answer. End it and start again?". No is the default and changes nothing; Yes ends that axStart alone and starts it again.
- **A program is missing**: axStart lists what the Start menu's All apps list has. Press F5 to read it again.
- **A program will not start**: axStart says why, in Windows' words, and stays open.
- The log is in `%LOCALAPPDATA%\AxKit\logs\axStart.log`; it never holds the names of the programs you start.

## About

axStart is an app of the axKit bundle by Dr. Kyle Keane (www.kylekeane.com), released under the GNU AGPL 3 licence. Help, About has the version, the licence and the full disclaimer.
