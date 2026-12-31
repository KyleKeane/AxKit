# axTemplate user guide

axTemplate keeps your templates: pieces of text you write once and put in again and again, made for screen reader users. It has two windows. The browser is where templates are made and changed. The launcher comes up over any program when you press Ctrl+Shift+Right bracket: you type a few letters, press Enter, and the template is put in where your caret was, or in place of what you had selected.

## Install

axTemplate is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry `axKit axTemplate` and a console command `axTemplate`. Any axKit window starts one too: Alt+K, Apps, axTemplate.

## Start

Starting axTemplate shows the browser. Its window's title is "Templates, axTemplate", and the focus starts in the list of your templates, on the left. With no template yet, the list has one line: "No templates yet: Ctrl+N makes one".

The launcher needs no start of yours. It runs in the background from the moment axKit is installed or updated, and again each time you sign in to Windows, so Ctrl+Shift+Right bracket (the closing square bracket, two keys right of P) brings it up from any program. To have it not start by itself, turn off Options, General, Start with Windows in the launcher's window. Starting axTemplate also starts the launcher when it is not running.

## Use

### The launcher, from any program

- Ctrl+Shift+Right bracket shows the launcher: one field, "Search templates", with your templates listed under it. The key again, or Escape, hides it, and you are back where you were.
- What you had selected in your program comes with it. A selection of one line is in the field, selected, and the templates are found by it: type to search for something else, which replaces it, or Backspace to clear it. A selection of several lines leaves the field empty, and you hear how many lines were taken. Either way, Enter puts the template you choose in in the selection's place, and the selection is what the template's `{selection}` stands for. With nothing selected the launcher comes up empty, as always. The launcher reads the selection the way your screen reader does, without pressing any key and without touching your clipboard. Pressed again while it still reads, the key plays the sound of a refusal and does nothing more: the launcher comes up as soon as the read ends.
- Type words of a template's name or of its text. Only the templates that hold every word stay in the list; those that hold them in their name come first, the names that start with your first word before the names that have it further in. With nothing typed, the templates you used last come first.
- Down and Up move through the list and say each template with its place, "Thanks, 1 of 3". The caret stays in the field. Ctrl+Home and Ctrl+End go to the first and the last, Page Down and Page Up by a screen.
- Enter puts the template into the program you came from: the launcher hides, and the text is pasted where your caret was, with that program's own paste, Ctrl+V, and you hear the sound of success, the same short swoop down and small bell as Replace at once's, with no words. When the template has a `{caret}` mark, the caret is then moved back to it, so you can type on at once.
- Ctrl+Enter does the same around what you had selected in that program: the selection is copied there first (the launcher presses Ctrl+C for you), stands where the template says `{selection}`, and the template takes its place. Do not use it in a terminal, where Ctrl+C ends the running command; and an editor that copies the whole line when nothing is selected gives that line. Where the launcher came up with your selection already, Ctrl+Enter is the same as Enter and presses nothing.
- Afterwards the clipboard holds what it held before, when that was text: a template does not cost you what you had copied. The template itself is kept out of clipboard histories, axClipboard's and Windows' own. A password you had copied in axPass, or anything else a program copied as private, is not put back, so that it never reaches a clipboard history and never stays past the time axPass clears it: copy it again where it came from.
- Shift+Enter only puts the text on the clipboard: the launcher hides and you are back in your program, which is the sign that it worked. Use it where pasting is another key, and in a program that runs as administrator, where Windows lets no other program press keys.
- F7 reads the template's text before you use it.
- A template of several lines: into a field of one line, it goes in on one line, its lines joined by spaces, since such a field keeps only the first line of a paste. Into a terminal, which runs each line as it is pasted, the launcher asks first: Enter puts it in on one line, where nothing runs until you press Enter; Put it in as it is lets each line run; Escape cancels. A template of one line whose `{selection}` turns out to hold several lines cannot ask, since the launcher is hidden by then: into a terminal it goes in on one line, and nothing runs. Elsewhere it goes in as it is.
- Ctrl+B opens the browser.
- Options, Hotkeys changes the key, and the two keys below. Session, Quit axTemplate ends the launcher; closing its window only hides it.
- Options, Wait before the clipboard comes back: what you had copied is put back on the clipboard after a template goes in. Where the launcher cannot see the program's text, it waits 0.6 seconds after pasting first; if a slow program pastes your old clipboard in place of the template, choose 1, 2 or 4 seconds.

How the caret gets to its place: where the program shows its text to screen readers (Word, Notepad, a field in a browser), the template is pasted with the mark `{caret}` still in it, and the launcher finds that mark back from the caret, selects it and deletes it, so the caret is exactly there, however slowly the program pastes. Where it does not (a terminal, some older programs), the caret is moved back with Left keys, one for each character after the mark; a program that changes what is pasted, by indenting it or closing a bracket by itself, can leave it a little off there. If you ever find `{caret}` left in your text, the program did not let the launcher find it in time: delete it yourself, and tell the maintainer with F4. The launcher waits until you have let go of Ctrl and Shift before it sends anything.

### Two more keys, from any program, with the text you have selected

The launcher has two more keys that start from your text: what you have selected in the program you are in, or, with nothing selected, the word at the caret. With the launcher's own key they are three keys side by side: Left bracket, Right bracket and Backslash. Nothing in your program changes until a template goes in: the launcher selects the word itself only at that moment.

- Ctrl+Shift+Left bracket, Replace at once: the text is replaced at once by the one template it names, with no window.  When the text has been replaced you hear a sound of success, a short swoop down and a small bell, and nothing is said; the program you are in shows the new text. That is the template whose name is the text, capitals or not; or else the one template whose name has, for every word of the text, a word that starts with it ("intro let" for "Intro letter"). Letters inside a word of a name do not count ("in" does not name "Link"), and a template's text is never looked at. This key has two outcomes only: your text is replaced, or nothing in your program changes and you hear the sound of nothing found, then a Windows notification says why, with no window and the focus left where it was: "No text taken"; "No matching template"; "Several templates match" (select the word and press Ctrl+Shift+Right bracket to list them and choose); "The template makes no text"; "Not put in: the place of the text changed" (the text is no longer where it was). A screen reader does not speak a program that is not in front, so the words come as a notification, which NVDA reads as it appears. Each one stays in Windows' notification centre until you clear it, and holds only that sentence, never your text. The first one puts axTemplate's icon among the notification area's hidden icons until you quit the launcher; the icon does nothing when pressed. Under Do not disturb you hear the sound alone.
- Ctrl+Shift+Backslash (the key right of the closing bracket), New template from the selected text or word: a window opens straight in the form for a new template, titled "Template from your text", with that text as its Text and the focus on the name; you hear the window's title, the name field and "New template, form", and nothing of the list. Type the name and press Enter (Add and go back): the template is added and you are back in your program. Alt+S (Add and stay in Templates) adds it and turns the window into the browser, on the new template. Escape adds nothing and takes you back.

Where the text is taken from: only from programs that show their text to screen readers (Notepad, Word, a field in a browser, axKit's own fields); the launcher reads the selection or the word there without pressing any key and without touching your clipboard. Elsewhere, in a terminal, in a password field, and in the windows of axClipboard, axPass and axChatLocal, nothing is taken, by these keys or by the launcher's own: the launcher comes up empty, Replace at once plays the sound of nothing found and says "No text taken", and New template opens its form with an empty Text. A selection of several lines is taken whole by the launcher and by New template. Replace at once does not take it: you hear the sound of nothing found and "No matching template".

Before a template goes in over your text, the launcher checks that you are still in the window it was taken from and that the text is still where it was. If not, nothing is put in: after Enter in the launcher, the launcher comes up again and says "Not put in: the place of the text changed"; with Replace at once, you hear the sound of nothing found and the same words, by a notification.

Options, Hotkeys in the launcher's window changes any of the three keys, and turns either of these two off. A settings file from before these keys moved keeps a key you chose yourself; a key still at its old default moves to the new one.

### The templates, on the left

- Up, Down, Home and End move through the templates. Typing the start of a name jumps to it.
- Ctrl+N makes a new template: its form opens, empty. Type the name, Tab to the Text and write it, check where it shows, then Ctrl+Enter, or Enter from the name, adds it.
- Enter opens the template's form: every field in one place, the name first, then the Text, then the checks. Tab or Ctrl+Down goes to the next field, Shift+Tab or Ctrl+Up to the one before. Ctrl+Enter saves everything as one change, which Ctrl+Z takes back; Escape leaves and changes nothing. A new name renames the file too.
- F2 renames the template. Its file is renamed with it.
- Delete (Template, Archive) moves the template into the Archive folder beside your templates, after a question. With several selected (Space selects), it moves those, and the question says how many. Nothing is lost: the Archive folder is in your templates' folder, which Session, Show the templates' folder in opens, and a file moved back out of it is a template again.
- Ctrl+Z takes back the last change, whichever it was: a field, a rename, a new template, an archiving. It works for as long as the window is open.
- Ctrl+Enter copies the template's text to the clipboard, with its marks filled with nothing, so that you can paste it somewhere and see what it makes.
- Ctrl+J opens the template's file in axJSON.
- F7 reads every field of the template. F5 reads the templates again.

### The fields, on the right, to read

- Title is the template's name.
- Text is what is put in. In the form it is a box of several lines: there Enter is a new line.
- Then come checks, one for each axKit app where the template also shows. Space checks or unchecks one right here. In the form they are one list: Down and Up move through the apps, Space checks or unchecks one, Ctrl+A checks them all, and the Check all and Uncheck all buttons just before the list check or uncheck them all. Enter on any field opens the form with the focus in that field. A template checked for an app is in that app's Actions, Insert template and in its command palette: axDown, axJSON, axCalc, axTerminal and axChatCloud. The checks for axList, axPass and axMCP are for their forms, which are still being finished; there, and in any field, the launcher's hotkey puts a template in. The launcher lists every template whatever its checks.

### The marks in a text

Three marks can stand in a template's text. Each is written with its curly brackets.

- `{caret}` is where the caret is left after the template is put in.
- `{selection}` is replaced by the text that was selected when the template was put in. With Enter the launcher reads it without pressing any key, in programs that show their text to screen readers (Word, Notepad, a browser's field); in another program it is empty with Enter, and Ctrl+Enter takes it by pressing Ctrl+C there first.
- `{clipboard}` is replaced by the clipboard's text, as it was when the launcher came up.

A link's template, for example, is `[{selection}]({caret})`: the selected words become the link's text, and the caret waits where the address goes.

### Where the templates are

Each template is one small JSON file in the folder `axKit\Templates` of your Documents. The files are yours: copy them to another computer, back them up, or delete them; axKit needs none of them to run, and writes the folder's `list.json` again when it is missing. Session, Show the templates' folder in, opens it in File Explorer or axFile. A file there that is not a template is listed with "not a template" after its name; Ctrl+J opens it in axJSON to mend.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Exit (Alt+F4); Hide (Escape); Open the browser (Ctrl+B); Quit axTemplate; Refresh (F5); Show the templates' folder in (axChatCloud, access layer for Claude Code, axFile, axTerminal, access layer for your shell, File Explorer).
- **Actions**: Deselect all (Ctrl+Shift+A); New template (Ctrl+N); No actions here yet; Select all (Ctrl+A); Undo (Ctrl+Z).
- **Navigation**: Nothing to move to here yet.
- **Context**: Archive (Delete); Copy its text (Ctrl+Enter); Copy without putting in (Shift+Enter); No templates yet: Ctrl+N makes one; Open its file in axJSON (Ctrl+J); Open its form (Enter); Put in (Enter); Put in, with that program's selection (Ctrl+Enter); Read in full (F7); Rename (F2); Select or deselect (Space); Select to here (Shift+Space).
- **Options**: Check for updates at start; Clear recent files and folders; Edit app keys file; Filter; Keep a log of events; Keep recent files and folders; Open the sounds folder; Say why a command is refused; Word said before a question; Developer (Detailed log, Open settings file); General (Say the first match while typing, Start with Windows); Hotkeys (New template from the selected text or word, Replace at once, Search); Sort by (Name, The list's own order); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Sound on opening a window, Windows text size); Theme (Edit theme file, Reload theme, Theme on); Wait before the clipboard comes back (0.3 seconds, 0.6 seconds, the default, 1 second, 2 seconds, 4 seconds).
- Keys without a menu item: Enter (Change the field); Space (Check the field); Ctrl+Delete (Clear the filter); Delete (Delete); Ctrl+F (Find in the list); F3 (Find next); Shift+F3 (Find previous); Ctrl+Page Up (First item of the section); Ctrl+Home (First match); Right (Into the list); Ctrl+Page Down (Last item of the section); Ctrl+End (Last match); Alt+Down (Move the item down); Alt+Page Down (Move the item to the bottom of its section); Alt+Page Up (Move the item to the top of its section); Alt+Up (Move the item up); Shift+Alt+Down (Move the section down); Shift+Alt+Page Up (Move the section first); Shift+Alt+Page Down (Move the section last); Shift+Alt+Up (Move the section up); Ctrl+N (New item); Down (Next match); Enter (Open); Page Down (Page down); Page Up (Page up); Up (Previous match); F7 (Read in full); F2 (Rename); Space (Select or deselect); Shift+Space (Select to here); Shift+Home (Select to the first template); Shift+End (Select to the last template); Shift+Down (Select to the next template); Shift+Up (Select to the previous template); Ctrl+Tab (Switch between the navigator and the detail pane); Shift+F10 (The Context menu); Shift+F10 (The field's menu); Right (The next value of the field); Left (The previous value of the field); Tab (To the detail pane); Tab (To the navigator); Left (Up a level).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## Settings

In the browser, Options, Filter and Sort by arrange the list; Ctrl+Delete clears the filter. In the launcher, Options, Hotkeys sets the key that brings it up and the two keys that start from your text, and Options, General has Start with Windows and Say the first match while typing. In both, Options, Text sets the font and its size, and Options, General the update check.

## Updates

One update brings every app of axKit up to date. axTemplate asks for a newer axKit when it starts, unless Options, Check for updates at start is off (one switch for every app; the Microsoft Store's copy has none, since the Store updates it), and offers it in a notice where Enter and Escape keep the version you have; Help, Check for updates asks at any time.

## If something goes wrong

- "The template changed on disk; it is read again": the file was changed outside this window, in axJSON for example, after the window read it. Nothing was changed; do what you wanted again.
- The hotkey does nothing: the launcher is not running (after Quit, or with Start with Windows turned off), or another program has the key. Start axTemplate once; if the key is taken, the launcher shows itself and says so when it starts, and Options, Hotkeys in its window chooses another.
- The launcher came up empty though you had selected something: the program in front shows screen readers no text, or it is a terminal, a password field or a window of axClipboard, axPass or axChatLocal, from which nothing is ever taken. Type your search; Ctrl+Enter copies the selection there with Ctrl+C, where that is safe.
- "Not put in: the place of the text changed": between taking your text and putting the template in, another window came to the front, or the text moved or changed. Nothing was put in; go back, and press the key again.
- Enter pasted nothing: when another window came to the front in between, or Windows did not take the paste key, nothing is pasted, no sound of success plays, and the text waits on the clipboard for Ctrl+V. A program that runs as administrator takes no keys from the launcher, and Windows does not tell the launcher so: you may hear the sound of success though nothing was pasted. Paste there yourself, or use Shift+Enter.
- Options, Developer, Copy diagnostics copies what helps a bug report.

## Filter and sort

Options, Filter (Alt+O, then F) shows only what has a text in its name: type part of a name, Enter, and the list holds only those rows and says so in its name, "Home, 4 items, filter tap, 1 shown". An empty text clears the filter, and so does Ctrl+Delete in the list; going into another list drops it. Options, Sort by puts the list in the order of its names, or back in its own order. Both are the same in every list of axKit's navigators, and neither changes anything that is stored.

## About axTemplate

axTemplate is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`).

## Disclaimer

axTemplate comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence).
