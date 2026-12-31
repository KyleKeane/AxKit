# axClipboard user guide

axClipboard keeps a history of the text you copy, made for screen reader users. It runs in the background; one key from anywhere, Ctrl+Shift+Comma unless you choose another, brings up a search field over everything you copied, the newest first. Enter pastes the item into the program you were in.

## Install

axClipboard is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry `axKit axClipboard` and a console command `axClipboard`, and starts axClipboard in the background; it then starts with Windows, unless you turn that off in its Options, General.

## Using it

1. Copy text anywhere, as you always do (Ctrl+C). axClipboard keeps it quietly; nothing is said.
2. Press Ctrl+Shift+Comma. axClipboard comes up with the caret in its search field and the newest item selected. When text is selected in the program you pressed it in, axClipboard comes up with that text in its search field, selected, and only the items that hold it: type to replace it, or press Backspace to see every item. Text you just copied is often still selected there, so its own item comes up alone. Nothing is taken from a password field, a console or a private axKit window, and the clipboard is not read for it.
3. Down and Up move through the items; each is read with its place, "git status, 2 of 12". Ctrl+Home and Ctrl+End go to the first and the last, Page Down and Page Up a screen at a time.
4. Type part of what you want: only the items with every word you typed stay, and after a short pause the first is read.
5. **Enter** pastes the item into the program you were in. axClipboard hides, that program comes back to the front, and the text is pasted.

Other keys while axClipboard shows:

- **Shift+Enter** puts the item on the clipboard without pasting, for a program whose paste is another key.
- **F7** shows the item's whole text in a notice, to read with the arrow keys. Escape closes it.
- **Delete** removes the item; **Ctrl+Shift+Delete** clears the whole history, after a question.
- **Ctrl+P** pauses recording, for when you are about to copy something private; press it again to record again.
- **Escape**, or the hotkey again, hides axClipboard.

An item reads as its first line, cut at 120 characters, and says how many lines it has when there are more.

## Privacy

The history is kept in memory only: it is gone when axClipboard ends, and axClipboard writes nothing you copied to disk. Password managers that mark a copy as private (most do) are respected: such a copy is never kept. axClipboard keeps only text, never pictures or files, and its log never holds what you copied. axClipboard asks Windows to leave its memory out of a crash report, so that a crash never sends the history to Microsoft.

Windows leaves the axClipboard window out of every picture of the screen: a screenshot, screen sharing and a recording of the screen show what lies behind it (a black area on Windows before version 2004), so a sighted helper who looks at a shared screen does not see what it shows. NVDA reads it as before. Its title is "axClipboard" alone, but its menus still show while open, and NVDA's Speech Viewer, if it is open, shows what NVDA says, a clip included. Windows Magnifier's lens and docked views, NVDA's text recognition (NVDA+R) and anything else that reads the picture of the window show nothing of it either; whether Magnifier's full-screen view shows it is not yet known. Should Windows refuse, axClipboard says once, the first time it shows: "This window can be seen in pictures of the screen: Windows refused to leave it out".

Up to version 5.10.0, Options had Keep history between runs, which kept the history in axClipboard's settings file, encrypted for your Windows account. It is gone, since a file of everything you copied is a risk however it is locked. If you had it on, axClipboard removes the kept history from its settings file the first time it starts after the update, together with the copy of that file beside it (with .bad at the end of its name), and says once, the first time you bring it up: "The kept clipboard history was removed: axClipboard now keeps its history only while it runs." The update starts axClipboard in the background, so you hear this the first time you press the hotkey after it; if axClipboard ends before you ever bring it up, the history is removed all the same and nothing is said. One exception: a settings file that axClipboard cannot read is left as it is, with its copy beside it, so a history kept in such a file stays until you delete the two files, `axClipboard.json` and `axClipboard.json.bad` in `%APPDATA%\AxKit`; axClipboard then starts with its settings at their defaults.

AI assistants such as Claude Code cannot see axClipboard's window or run its commands, and none can start axClipboard, unless you open the window to them yourself: Session, Open this window to axKit Tools, which asks first and lasts until you choose Session, Close this window to axKit Tools, the window hides or you quit axClipboard. While it is open, axClipboard stays up when you go to another program, such as the assistant, so that the assistant can still read it; it no longer hides by itself then. It is then an ordinary window, not on top of other programs: the program you go to lies over it, so that no picture of that program holds axClipboard's list, and the hotkey brings axClipboard back, where Enter pastes into the program you came from. It hides only when you hide it: Escape, Session, Hide, Alt+F4, the hotkey, the Window menu's Close all windows, a paste (Enter) or a copy without pasting (Shift+Enter). Each of these closes it to axKit Tools without a word, and the window shows again closed; so does Windows locking or a switch to another user. Every start begins closed, and Read on for all apps leaves it closed. The window's title says which: "axClipboard (axKit Tools: none)" while closed, "axClipboard (axKit Tools: read)" or "axClipboard (axKit Tools: read and control)" while open. The question is a list, as every question is: Up and Down move through the answers, Enter takes one, Escape cancels, and any letter you type reads the question again; "Read the details" shows its whole text, which also says that what you copy while axClipboard is open to axKit Tools joins the history, and an AI assistant can read it there. When the history holds items, it asks whether to clear it first: it says how many items a program could read, and its list starts on "Clear the history, then open for Read"; the items are kept only if you choose a "Keep" answer, and Escape opens nothing and clears nothing. If anything is copied while the question waits, nothing is opened and you are asked again. axKit Tools never run Clear history or Remove this item. When an AI assistant asks to run Paste, the question names the window the clip would go into and the whole clip, and nothing is pasted if that window or the clip changed before your Yes. A report (F4) from axClipboard carries its commands and the titles of its notices, never a copied text.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Hide (Escape); Open this window to axKit Tools; Quit axClipboard.
- **Actions**: Clear history (Ctrl+Shift+Delete).
- **Navigation**: Nothing to move to here yet.
- **Context**: Copy without pasting (Shift+Enter); Paste (Enter); Read in full (F7); Remove (Delete).
- **Options**: Check for updates at start; Clear recent files and folders; Edit app keys file; Hotkey; Keep a log of events; Keep recent files and folders; Open the sounds folder; Pause recording (Ctrl+P); Say why a command is refused; Word said before a question; Developer (Detailed log, Open settings file); General (Say the first match while typing, Start with Windows); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Sound on opening a window, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Ctrl+Home (First match); Ctrl+End (Last match); Down (Next match); Page Down (Page down); Page Up (Page up); Up (Previous match).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## The hotkey

Options, Hotkey: press the new key with Ctrl, Alt or the Windows key, then Enter. When another program already holds the key, axClipboard says so and keeps the one before.

Up to version 5.8.0 the key was Windows+Alt+V. If you never changed it, axClipboard moves you to Ctrl+Shift+Comma by itself; a key you chose stays yours.

## Settings

axClipboard keeps the font, the text size, the update check, the hotkey, Start with Windows and Say the first match while typing in `%APPDATA%\AxKit\axClipboard.json`, never the history. Options, Developer, Open settings file opens it in axJSON.

## Updates

One update brings every app of axKit up to date. axClipboard asks for a newer axKit when it starts, unless Options, Check for updates at start is off (one switch for every app; the Microsoft Store's copy has none, since the Store updates it), and offers it in a notice where Enter and Escape keep the version you have; Help, Check for updates asks at any time. axClipboard is started again after an update, and its history starts empty.

## If something goes wrong

If the hotkey does nothing, start axClipboard again from the Start menu. When the running axClipboard has stopped answering, the new start asks "axClipboard is running but does not answer. End it and start again?". No is the default and changes nothing; Yes ends that axClipboard alone and starts it again, and its history starts empty.

axClipboard's log is `%LOCALAPPDATA%\AxKit\logs\axClipboard.log`. If Enter does not paste, the program you were in did not come back to the front in time, or it runs as administrator, where Windows does not let axClipboard press keys: the text is on the clipboard, so press Ctrl+V there yourself.

## About axClipboard

axClipboard is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`).

## Disclaimer

axClipboard comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence). A clipboard history holds whatever you copy. Pause recording before you copy something private that no password manager marks, and clear the history (Ctrl+Shift+Delete) before you leave this computer to others while axClipboard runs.
