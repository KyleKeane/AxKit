# axDown user guide

axDown is a plain editor for Markdown and text files, made for NVDA and for anyone who reads with a screen reader. It is one app of axKit, one program that holds several apps for screen reader users; the others have their own guides. axDown opens one file in one window: a menu bar, the text, and a status bar. Nothing is spoken unless you ask for it or a command finishes.

## Install

axDown is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry `axKit axDown` and a console command `axDown`. Any axKit window starts one too: Alt+K, Apps, axDown. The README in the axKit zip, or on the releases page (https://github.com/KyleKeane/AxKit/releases), explains the installation: download `install.cmd` and double-click it. It also puts axDown in the "Open with axKit" submenu of the right-click menu of files and under "Open with" for `.md`, `.markdown` and `.txt` files; in the Start menu, press the Windows key and type `axd`. To make axDown the program that opens `.md` files when you press Enter on one, use Settings, Apps, Default apps, and choose axDown for `.md`; Windows does not let a program set that for itself.

## Start

- Start menu: axKit axDown opens an empty document called Untitled.
- File Explorer: right-click a file, open "Open with axKit" and choose axDown; or choose axDown under Windows' own "Open with".
- Console: `axdown notes.md`, or `axkit notes.md`, since a file means axDown. `axdown new.md` opens an empty document with that name, and the file is created when you save.

Each file opens in its own window; Alt+Tab moves between them.

## Write and read

The text is an ordinary Windows edit field, so NVDA's own keys read it: arrows for characters and lines, Ctrl+Left and Ctrl+Right for words, NVDA's say-all to read on from the caret, and so on. Type to write; Enter starts a new line, and axDown says "new line", which NVDA would not (Options, Text, Say new line turns that off, in every axKit window at once); Tab types a tab. Ctrl+C and Ctrl+X copy and cut the selected text and say how it begins, "Copied: The quick brown fox, and 40 more words.", the first four words and how many more there are; with nothing selected they say nothing. Ctrl+Z undoes the last change and Ctrl+Y does it again, as far back as the file was opened in this window, up to a few million characters of changes, the oldest dropped first: a run of typing is one step, a deletion the same, a paste or a cut one step each. axDown says "Undone" or "Redone", and "Nothing to undo" or "Nothing to redo" at the ends. Saving keeps the history; opening another file or a new document ends it. When an AI assistant asks through axKit Tools to run Undo, you are asked first, since a change after an undo drops what it took back; when it asks to run New, you are asked first too, and then axDown's own question about unsaved changes follows. Page Up and Page Down move a screen at a time and reach the first and last line. Down on the last line and Up on the first play the edge sound, as at the end of a list, and NVDA reads the line again; the same in every axKit text of several lines. Ctrl+Up and Ctrl+Down move to the start of the previous and next line, the whole line however many rows word wrap shows it on. Ctrl+P and Ctrl+Shift+P move to the next and previous paragraph, the lines up to a blank line, and axDown says its first line. In a Markdown file (.md or .markdown, and a new document) the heading is the parent of the lines, so Ctrl+Shift+Up and Ctrl+Shift+Down move to the previous and next heading, as Ctrl+Shift+H and Ctrl+H do, and Ctrl+Page Up and Ctrl+Page Down go to the first and the last line of the heading's section you are in, the heading and everything under it; on a blank line after the section's text Ctrl+Page Down stays where you are, with the edge sound. In a .txt file, and in other axKit texts, these four go by paragraph. Alt+Enter adds a new line after the paragraph and puts you on it, Alt+Shift+Enter one at the end of the file: "New line 8", or "Empty line 8" when an empty line was already there; Ctrl+Z takes it back. With word wrap off, the view moves one character at a time as you type or move past its edge, and the cursor is never left out of sight; going back past the left edge near the line's start shows the line from its start.

Long lines wrap at the window's edge, so Down Arrow reads one screen line at a time. Options, Text, Word wrap (F11) turns that off: each line of the file is then one line in the window, however long, and axDown says "Word wrap, not checked". Your place in the text is kept either way. The setting is one for every editor of axKit: axJSON and axPreview follow it the next time their window is active, and it is kept in the theme file, `%APPDATA%\AxKit\theme.json`, as `display.wordWrap`.

## Files

Ctrl+S saves and axDown says "Saved" (Ctrl+Enter adds a section or a list item instead, see Add a section or a list item). A new document asks for a name first, with the Windows file dialog; Ctrl+Shift+S, Save as, asks every time. Ctrl+O opens another file in this window and Ctrl+N starts an empty one; both ask first if you have unsaved changes; Session, New window starts an empty document in a new axDown window and leaves this one as it is. Closing the window asks too: a notice says "Save changes to notes.md?" with Save, Don't save and Cancel; Enter saves, Escape cancels. Session, Open recent file lists the last ten files you opened or saved; Session, Show current file in, File Explorer opens File Explorer with the file selected.

When another program changes the file while it is open here, for example Claude editing it while you are in axChatCloud, axDown notices when you come back to its window: with nothing unsaved it reloads the file, keeps your line, and says "Reloaded, notes.md changed on disk"; with unsaved changes it says "notes.md changed on disk; Save will ask", and Ctrl+S then offers Write over, Reload and lose mine, or Cancel.

axDown writes a file back the way it found it: the same encoding, with or without a byte order mark, and the same kind of line ending. The status bar shows what it found, for example "UTF-8 · CRLF". A new document is UTF-8 without a mark. If the file changed on disk while you had it open, saving asks before writing over it; the same when you opened a name that was no file yet and another program has made that file since.

An older file may be written in a Windows code page, which holds a few hundred characters and no more; the status bar then says, for example, "Windows-1252". When you save such a file with a character in it that its code page cannot hold (an arrow, an emoji, a letter of another script), axDown writes nothing and asks "Save as UTF-8?", naming the first such character and its line: Enter saves the file as UTF-8, which holds every character, and the status bar says "UTF-8" from then on; Escape writes nothing, and you can take the character out and save again.

The title is the file's name, then axDown, then the file's full path, with a star in front of the path while there are unsaved changes: "notes.md, axDown, *C:\work\notes.md". A new text is "Untitled, axDown". Every axKit window's title ends in what axKit Tools may do in it, in parentheses: "(axKit Tools: none)" until axKit Tools are let in (axKit, axKit Tools; in axClip, axPass and axChatLocal the Session menu), then "(axKit Tools: read)" or "(axKit Tools: read and control)", as in "notes.md, axDown, C:\work\notes.md (axKit Tools: none)". A switch turned in one window shows at once in the title of every other open window it applies to; a change another program made to axKit Tools' settings file shows in a window when you come back to it. The Window menu lists the windows without it.

## Find and go to a line

Ctrl+F opens Find in the window: type the text, press Enter, and the caret lands on the next match after it, which NVDA reads; "Not found" is spoken when there is none. F3 finds the next match again and Shift+F3 the previous one, without opening Find.

F12 asks for a line number; the field is named with where you are, for example "Go to line (now line 12, column 4)", so F12 is also how you ask where you are. Type a number and press Enter, or press Escape to stay. The status bar carries the line, the column and the encoding too; NVDA+End (NVDA+Shift+End in NVDA's laptop layout) reads it.

**Shift+F12** says the line you are on with no field, "Line 12 of 40" (Navigation, Say the line number). Options, Text, Say line numbers, off at first, has the line's number said by itself: while it is checked, a key that takes you to another line (an arrow, Page Up or Page Down, Ctrl+Home or Ctrl+End, a jump such as Ctrl+H, Find next) is followed by "Line 12", once NVDA has read the line and your keys have stopped, so a held arrow says only the line you stop on. Typing, Enter and the commands that change the text say no line number, and nor does a key that leaves you on your line. The menu shows whether it is checked, and from the command palette it says "Say line numbers, checked" or "not checked"; the setting is kept in `axDown.json`, so axJSON and axPreview have their own.

## Move by structure

In a Markdown file, the keys NVDA uses on a web page work with Ctrl: Ctrl+H moves to the next heading (a line that starts with one or more `#`, or a title underlined with a line of `===`, level 1, or `---`, level 2) and Ctrl+Shift+H to the previous one; Ctrl+1 to Ctrl+6 to the next heading of that level only; Ctrl+K to the next link, Ctrl+L to the next list, Ctrl+I to the next list item, Ctrl+Q to the next block quote, Ctrl+T to the next table and Ctrl+P to the next paragraph, each with Shift added for the previous one. The caret lands at the start of what was found and axDown says what it is, as NVDA would: "Install, heading level 2", "GitHub, link", "List with 3 items, one", "Block quote, …", "Table with 3 rows and 2 columns". When there is none, axDown says so ("No next link") and the caret stays. Lines inside code blocks (fenced ones, also under a list item or opened on the item's own line, and lines indented four spaces or a tab past where the text or an item's words start), a front matter block at the top of the file (between two `---` lines) and HTML comments (`<!--` to `-->`) are skipped, and a `#` line indented under a list item belongs to the item, not a heading. The Navigation menu lists all of them under Next and Previous. They work in the user guide and the other help texts too.

To move by structure without holding Ctrl, press Ctrl+Space: axDown says "Navigation mode", and the status bar adds "navigation mode" after the file's name. Now the same letters work alone, as in NVDA's browse mode and in axChatCloud's conversation: h and Shift+H for headings, 1 to 6 for a level, k for links, l for lists, i for list items, q for block quotes, t for tables, p for paragraphs. The arrows, Page Up, Page Down, Ctrl+Up and Ctrl+Down still move, and with Shift select; Ctrl+Shift+Up and Ctrl+Shift+Down go by heading and Ctrl+Page Up and Ctrl+Page Down to the heading section's edges in a Markdown file, by paragraph in any other; Ctrl+C copies and the Ctrl keys still jump. Each letter has its sound, heard before anything is read: a small click when it moves you, one flat low tone when there is nothing of that kind to go to, and a wooden bonk for a letter, a digit or a sign that has no command. Nothing can change the file in this mode: Enter, Backspace, Delete and a paste play the low edge sound and say "Navigation mode: press Ctrl+Space to edit" (a key held down says it once), and so do Undo, Cut and Paste from the menus. Press Ctrl+Space again to hear "Edit mode" and type as before. Every window starts in edit mode. axJSON works the same way with its own letters (k a key, j an object, l an array, i an item, e an error).

## Format

Actions, Format (Alt+A, F) writes Markdown's marks for you. Every command there acts where you are, and every one is a toggle: chosen again on the same text, it takes the format away. Each change is one step for Ctrl+Z, and axDown says in a word or two what it did.

- **Headings.** Shift+Alt+Right makes the line you are on a heading, or a heading one level deeper: it adds a number sign, and axDown says "Heading 1", "Heading 2". Shift+Alt+Left takes one away, down to a plain line, "No heading". The menu's Heading 1 to Heading 6 set a level at once; on a heading of that very level they take the number signs away. On a title underlined with `===` or `---`, on its words or its underline, they know its level too, inside a list item as well: a new level writes it with number signs instead, the underline gone, and no level takes the underline away. On a list item's line the number signs go after its dash or number, and on a quoted line after its `>`, so that "- Title" with Heading 2 is "- ## Title". Where the result would not read as said (taking the underline away would leave the words underlined by the next line), nothing changes and you hear the edge sound and why, such as "It would still read as a heading: nothing changed". A number sign at the end of a title's words is written `\#`, so that it stays part of the words.
- **Bold, Italic, Code.** Ctrl+B puts two asterisks on each side of the selection, or, with nothing selected, of the word the caret is in: "Bold on". Again: "Bold off". With the caret in no word it writes the empty marks with the caret between them, to type into. Italic (one asterisk) and Code (a backtick) work the same way, from the menu.
- **List item, Block quote.** On the line you are on, or on every line of a selection: a dash and a space, or a greater-than sign and a space, before each line; again takes them away. For several lines axDown says how many, "List item on, 3 lines".

In navigation mode nothing changes the text, these commands included.

## Add a section or a list item

**Ctrl+Enter** (Actions, New section or list item) adds another of what you are in, and puts the caret where you type its words. One Ctrl+Z takes it back.

- **On a list item**, on its own line or a line under it: a new item of the same list right after it and its nested items, with the same dash, star or plus, or the next number; the numbers after it go on counting so the list still reads in order. A task's item gets an empty box, "- [ ] ". axDown says "List item added".
- **Anywhere else under a heading**, on the heading, in its text or in a code block: a new heading of the same level after the section, before the next heading of that level, with a blank line around it when your headings have them. axDown says "Section added, heading 2".
- **Before the first heading**, on no list item: nothing changes, and you hear the edge sound.

In navigation mode nothing is added. Ctrl+Enter used to save in axDown; Ctrl+S saves.

## Move lines, sections and list items

Actions, Move (Alt+A, M) moves what you are in, and you move with it. Alt with Up or Down acts on the line, and Alt with Right or Left takes what your line is one level in or out: a plain line, a list item, or a heading with its section; Alt and Shift with Up or Down on its parent, the heading's section: the heading and everything under it, deeper headings too, up to the next heading of the same or a higher level. Each move is one step for Ctrl+Z, and axDown says where it went, with no heading sound even when you land on a heading. A move never changes what the text means: where the result would read otherwise (an item read as the words above it, a line joined to a title's underline, a line turned into code), nothing moves, and you hear the edge sound and why, such as "It would read as the words above it: nothing changed".

- **A line.** Alt+Down moves the line you are on below the next line, Alt+Up above the one before: "Moved below line 12". With a selection, every line it touches moves, and the same text stays selected. A title underlined with `===` or `---` moves, and is passed, together with its underline; where passing it would join your line to the title's words and a blank line is above the title, the blank line is passed with it, so your line joins the paragraph beyond. Where that cannot be done, axDown says so and names the remedy: "The heading Usage would change; written with number signs it would not: nothing moved". Alt+Page Up and Alt+Page Down move the line to the top or the bottom of what is under its heading, so it stays under that heading: "Moved to the top of the section Notes". A line inside a code block stays in it: at its first or last line you hear "The top of the code block: nothing moved", and Alt+Page Up and Alt+Page Down go to the top or the bottom of the block.
- **A section.** Shift+Alt+Down moves the section you are in below the next section of the same level, Shift+Alt+Up above the one before: "Moved below the heading Results". It never goes into a deeper level or out from under the heading above it. Shift+Alt+Page Up and Shift+Alt+Page Down move it first or last among its level.
- **A list item.** Alt+Right puts the list item you are on under the item above it, indented to where that item's words start; a numbered item that becomes the first one under its new parent is numbered 1, so that it reads as a list of its own ("10." becomes "1." and a space, so its words and the lines under it keep together). Alt+Left takes it back out, and the items and lines after it at its old level come under it, the first of them numbered 1 if it is numbered; when its marker is wider or narrower than its old parent's (a numbered item taken out from under a dash), they move by the difference, so that they stay under its words. The lines under it go along and only the blanks in front change: a tab in front of a line under it, or between an item's dash and its words, becomes spaces, so that the line moves with it, while a code block under it, at any depth, keeps every character of its code, tabs included. axDown says its level: "Level 2". On an item of the first level, Alt+Left makes it a plain line: its dash or number goes, and the items under it come out with it, one level shallower: "Plain line". Where its words would join the item above it, with no blank line between them, nothing changes and you hear why.
- **A plain line.** Alt+Right makes a plain line, or a blank one, a list item: of the list just above it when there is one, with its dash, star or plus, the next number, or an empty box after a task; else a dash. axDown says "List item", and on a blank line the caret waits after the marker. Alt+Left on a plain line: the edge sound, "Plain line: nothing changed". Lines of code, of the front matter, of a comment, of a table and of a block quote stay as they are, with the edge sound and where you are.
- **A heading and its section.** On a heading, Alt+Right and Alt+Left take the heading and every heading under it, up to the next heading of its level, one level deeper or shallower: "Section at heading 3". A title underlined with `===` or `---` changes its underline, and one underlined with `---` made deeper is written with number signs. Where a heading of the section is at level 6 already, or the heading is at level 1 going shallower, nothing changes and you hear the edge sound. Shift+Alt+Right and Shift+Alt+Left still change the one heading's level alone (see Format). The menu names the two List item deeper and List item shallower.

Where nothing can move (the first line, the last section of its level, a line inside a list item that opens none), you hear the edge sound and why, and nothing changes. In navigation mode nothing moves.

## Templates

Actions, Insert template (Alt+A, T) puts a ready-made piece of text in at the caret. axDown has three of its own, and every file you keep in your templates folder is one more.

- **Link.** Select the words that should be the link's text, then Insert template, Link: axDown writes the square brackets around them and the round brackets after, and the caret waits between the round brackets for the address. With nothing selected the square brackets are empty.
- **Table.** A table of two columns and two rows, with the caret in the first cell.
- **Code block.** A fenced block; what you had selected is inside it.
- **Your own.** Your templates are written in axTemplate (Options, General, Templates in axTemplate opens it). A template shows here when its check for axDown, or for every axKit app, is on; it is listed by its name after axDown's own.

In a template of your own, three marks have a meaning, and everything else is put in as you wrote it: `{caret}` is where the caret lands (after the text when you leave it out), `{selection}` is the text you had selected when you chose the template, and `{clipboard}` is the text on the clipboard at that moment.

Every template is a command, so the command palette finds it: F1, type "insert template" to hear them all, or the template's name. axDown says "Link inserted", and one Ctrl+Z takes a template back. In navigation mode nothing is put in.

## Text size and fonts

Ctrl+Plus and Ctrl+Minus make the text larger and smaller, and axDown says the new size. Options, Text, Font opens the Windows font dialog. Both are remembered.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Exit (Alt+F4); New (Ctrl+N); New window; Open (Ctrl+O); Save (Ctrl+S); Save as (Ctrl+Shift+S); Show current file in (axChatCloud, access layer for Claude Code, axFile, axTerminal, access layer for your shell, File Explorer).
- **Actions**: New section or list item (Ctrl+Enter); Redo (Ctrl+Y); Undo (Ctrl+Z); Format (Block quote, Bold (Ctrl+B), Code, Heading 1, Heading 2, Heading 3, Heading 4, Heading 5, Heading 6, Heading deeper (Shift+Alt+Right), Heading shallower (Shift+Alt+Left), Italic, List item); Insert template (Code block, Link, Table); Move (Line down (Alt+Down), Line to the bottom of the section (Alt+Page Down), Line to the top of the section (Alt+Page Up), Line up (Alt+Up), List item deeper (Alt+Right), List item shallower (Alt+Left), Section down (Shift+Alt+Down), Section first among its level (Shift+Alt+Page Up), Section last among its level (Shift+Alt+Page Down), Section up (Shift+Alt+Up)).
- **Navigation**: End of the heading section (Ctrl+Page Down); Find (Ctrl+F); Find first; Find next (F3); Find previous (Shift+F3); Go to line (F12); Say the line number (Shift+F12); Start of the heading section (Ctrl+Page Up); Next (Block quote (Ctrl+Q), Heading (Ctrl+H), Heading level 1 (Ctrl+1), Heading level 2 (Ctrl+2), Heading level 3 (Ctrl+3), Heading level 4 (Ctrl+4), Heading level 5 (Ctrl+5), Heading level 6 (Ctrl+6), Link (Ctrl+K), List (Ctrl+L), List item (Ctrl+I), Paragraph (Ctrl+P), Table (Ctrl+T)); Previous (Block quote (Ctrl+Shift+Q), Heading (Ctrl+Shift+H), Heading level 1 (Ctrl+Shift+1), Heading level 2 (Ctrl+Shift+2), Heading level 3 (Ctrl+Shift+3), Heading level 4 (Ctrl+Shift+4), Heading level 5 (Ctrl+Shift+5), Heading level 6 (Ctrl+Shift+6), Link (Ctrl+Shift+K), List (Ctrl+Shift+L), List item (Ctrl+Shift+I), Paragraph (Ctrl+Shift+P), Table (Ctrl+Shift+T)).
- **Context**: Copy (Ctrl+C); Cut (Ctrl+X); Paste (Ctrl+V); Select all (Ctrl+A).
- **Options**: Check for updates at start; Clear recent files and folders; Edit app keys file; Keep a log of events; Keep recent files and folders; Open the sounds folder; Say why a command is refused; Word said before a question; Developer (Detailed log, Open settings file); General (Templates in axTemplate); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say line numbers, Say new line, Smaller text (Ctrl+Minus), Sound on headings, Sound on opening a window, Windows text size, Word wrap (F11)); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Ctrl+Tab (Between the text and the field under it).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## Settings

Everything you change is saved in `%APPDATA%\AxKit\axDown.json`: the font, the text size, the recent files, Say line numbers, and the window's place and size. Whether axKit checks for updates when it starts is one setting for every app, kept in `%APPDATA%\AxKit\bundle.json`, and Word wrap is in the theme file instead, the same for every editor of axKit.

## Updates

One update brings every app of axKit up to date. axDown asks for a newer axKit when it starts, unless Options, Check for updates at start is off (one switch for every app; the Microsoft Store's copy has none, since the Store updates it), and offers it in a notice where Enter and Escape keep the version you have; Help, Check for updates asks at any time. I accept all terms, install and restart, in that notice, closes axDown (asking first about unsaved changes) and starts the new version on the same file.

## If something goes wrong

- A file that cannot be opened, is not text, or is larger than 32 MB, is reported in a notice; the window stays open, empty and untitled, so that saving cannot write over the file.
- An error from axDown is a notice inside the window. Escape closes it. Help, Diagnostics, Copy diagnostics puts the version, the paths and the last log lines on the clipboard for a bug report; the log is in `%LOCALAPPDATA%\AxKit\logs\axDown.log`.

## About axDown

axDown is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`).

## Disclaimer

axDown comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence). axDown writes a file only when you save it, and asks before writing over one that changed on disk; keep a copy of what matters.
