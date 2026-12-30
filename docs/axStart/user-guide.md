# axStart user guide

axStart is a program launcher, made for screen reader users: one key from anywhere brings up a search field, you type part of a program's name, Down and Up move through the programs that match while the caret stays in the field, and Enter starts the one you are on. The programs are the ones the Start menu has, the desktop programs and the Store apps (Settings, Calculator) alike. The apps of axKit itself are there too, each once, whether or not the Start menu lists them (the Store's copy lists only eight); Enter starts the app in a new window. There are no web results and no suggestions.

## Install and start

axStart is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) starts axStart in the background and makes it start again each time you sign in to Windows. It has no window and no taskbar button until you press its hotkey, **Ctrl+Shift+Space**.

You can also start it from the Start menu, `axKit axStart`, or the console, `axStart`: the search field comes up, and axStart keeps running afterwards. Starting it again while it runs just brings up the field.

## Finding and starting a program

1. Press **Ctrl+Shift+Space** from any program. NVDA says "axStart (axKit Tools: none) window, Search programs, edit". The end of the title in parentheses, as in every axKit window, says what axKit Tools may do there: none, read, or read and control once you turn them on with axKit, axKit Tools.
2. Type part of the name, for example `calc`. After a short pause axStart says the first match and how many there are: "Calculator, 1 of 2". "No matching programs" when nothing does.
3. **Down** and **Up** move to the next and the previous match, each said with its place: "Notepad++, 2 of 3". **Page Down** and **Page Up** move a page of matches, **Ctrl+Home** and **Ctrl+End** to the first and the last. At either end a low note sounds and nothing moves.
4. **Enter** starts the match you are on. axStart goes away and the program comes up in front.

The caret never leaves the field: you can type more, Backspace, Delete, Left and Right at any moment, and the matches follow what is typed, the first one selected again.

## Searching for the text you selected

Select a program's name in any program, an e-mail or a page, and press **Ctrl+Shift+Space**: axStart comes up with that text in its field, all of it selected, and the matches made from it at once. NVDA reads the field with its text, and after the pause axStart says the first match, or "No matching programs", as when you type (unless Say the first match while typing is off; F8 says it then). Enter starts the first match; typing replaces the text, since it is selected.

- Only what is selected is taken, never the word at the caret, and only the first line of it that holds anything, up to 200 characters. A character you could neither see nor hear is written out in the field as its code, "‹U+200D›". axTask's Add a task takes your selection the same way.
- axStart reads the selection the way a screen reader does: it presses no key in the program, selects nothing there and never touches your clipboard.
- Nothing is taken from a console, from a password field, or from an axKit window that keeps its text private (axClip, axPass, axChatLocal). With nothing taken, or nothing selected, axStart comes up with the field empty, as always.
- A program that does not answer holds axStart back for a second and a half at most; it then comes up with the field empty.
- The text is never written to the log, and nothing of it is handed to the program you start.

How matching works: every word you type must be in the name, in any order, with case and accents ignored; `win power` finds "Windows PowerShell". Names that start with what you typed come first, then names with a word that starts with it, then the rest. Among those, the programs you start most often from axStart come first.

## More keys in the field

- **Ctrl+Shift+Enter** starts the match as administrator; Windows asks first. A Store app cannot be started that way, and an app of axKit never is: "Not for an app of axKit".
- **F8** says the match, its kind and where its program file is: "Notepad++, desktop program, C:\Program Files\Notepad++\notepad++.exe" "Calculator, Store app" or "axCalc, an app of axKit".
- **Ctrl+O** opens the program file's folder in axFile, with the file selected.
- **F5** reads the list of programs again. axStart also reads it each time it comes up, so a program installed a moment ago is there.
- **Escape** hides axStart at once and puts you back where you were, whatever you had typed; the field is empty the next time. **Alt+F4** hides it too, and so does switching to another program.
- Pressing the hotkey while axStart shows hides it again; it takes no text then.

## Add a task, and a key of a thing to come

axStart holds two more keys, from any program.

- **Ctrl+Shift+Period**: Add a task. axTask's small form comes up, without your lists: type the title, choose the list and the dates, and Enter adds the task and takes you back where you were. axTask's guide, "Add a task from anywhere", says the rest. Should Windows refuse to start it, you hear the sound of a failure and then a Windows notification, "axTask did not start", where you are; axStart's log has Windows' reason.
- **Ctrl+Shift+Slash**: for running an automation, not built yet. It plays a voice, "This will soon run an automation", and nothing else happens: no window, and the program you are in keeps the focus. To hear another sound, put a WAV file named `automation-soon.wav` into the sounds folder (Options, Open the sounds folder).

These two keys were axHelp's until axHelp moved to Ctrl+Shift+Semicolon and Ctrl+Shift+Apostrophe.

## Settings

- **Options, Hotkeys, Search programs**: press the key you want to bring axStart up, with Ctrl, Alt or the Windows key in it, then Enter. "Hotkey Ctrl+Alt+K" when it is set; "Ctrl+Alt+K is taken by another program" when another program holds it, and the old key stays. If the hotkey is taken when axStart starts, axStart shows itself once with a notice saying so, so that you can choose another.
- **Options, Hotkeys, Add a task** and **Run an automation**: the same for those two keys; Turn it off in the notice gives a key to nothing.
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
- **Options**: Check for updates at start; Clear recent files and folders; Edit app keys file; Keep a log of events; Keep recent files and folders; Open the sounds folder; Say why a command is refused; Word said before a question; Developer (Detailed log, Open settings file); General (Say the first match while typing, Start with Windows); Hotkeys (Add a task, Run an automation, Search programs); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Sound on opening a window, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Ctrl+Home (First match); Ctrl+End (Last match); Down (Next match); Page Down (Page down); Page Up (Page up); Up (Previous match).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## Updates

One update brings every app of axKit up to date. axStart asks for a newer axKit when it starts, unless Options, Check for updates at start is off (one switch for every app; the Microsoft Store's copy has none, since the Store updates it), and offers it in a notice where Enter and Escape keep the version you have; Help, Check for updates asks at any time. An update stops axStart and starts it again in the background.

## If something goes wrong

- **The hotkey does nothing**: axStart may not be running. Start it from the Start menu, `axKit axStart`. If the field comes up with a notice that the hotkey is taken, choose another in Options, Hotkeys.
- **The hotkey does nothing and starting axStart again asks a question**: when the running axStart has stopped answering, the new start says "axStart is running but does not answer. End it and start again?". No is the default and changes nothing; Yes ends that axStart alone and starts it again.
- **A program is missing**: axStart lists what the Start menu's All apps list has. Press F5 to read it again.
- **A program will not start**: axStart says why, in Windows' words, and stays open.
- The log is in `%LOCALAPPDATA%\AxKit\logs\axStart.log`; it never holds the names of the programs you start.

## About axStart

axStart is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`).

## Disclaimer

axStart comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence).
