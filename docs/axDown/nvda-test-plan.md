# axDown NVDA test plan

The files for this plan are in `manual_tests/axDown`, made and reset by `.\manual_tests\prepare.ps1 axdown`; its `_main.md` says which folder or file each section uses.

Run with NVDA before a release, after `.\run.ps1 -App down`. Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axDown/SPEC.md` (AD-n.m). Run the sections a change touches before a release;
run all of them before a release that changes the window. Prepare a folder with `plain.txt` (UTF-8, no
mark, CRLF), `bom.md` (UTF-8 with a mark, LF), `wide.txt` (UTF-16 LE), `ansi.txt` (Windows-1252 with an accented
letter), and a `long.md` with headings and lines longer than the window.

## 1. Install and start

1. `.\publish.ps1` installs axKit. Press the Windows key, type `axd`: "axKit axDown" is offered; Enter opens an
   empty window. NVDA reads the title "Untitled, axDown (axKit Tools: none)" and then "Untitled edit multi line".
2. Right-click `plain.txt` in File Explorer: the "Open with axKit" submenu lists axDown, and not axJSON; Enter on
   axDown opens the file. "Open with"
   lists axDown for `.md`, `.markdown` and `.txt`.
3. In a console: `axdown plain.txt` opens it; `axkit plain.txt` opens it in axDown, `axkit <folder>` opens axChatCloud;
   `axdown missing.md` opens an empty document named `missing.md`.
4. Two files from Explorer give two windows; Alt+Tab names both.

## 2. Reading and writing

1. In `long.md`, Down Arrow reads one line at a time; Ctrl+Right reads words; NVDA's say-all reads on. Nothing is
   spoken by axDown on these keys.
2. Type a sentence; Backspace and Delete behave as in Notepad; Enter makes a line; Tab types a tab (the focus does
   not leave the editor). Ctrl+Z: "Undone", the whole sentence is gone in one step; Ctrl+Y: "Redone", it is back.
3. Page Down moves a screen and reaches the last line; Page Up the first. In a short file both do something.
3a. In the tutorial file (bundle AX-8.19), Ctrl+Down moves to the start of the next line, one whole line per press however many rows it wraps to, and NVDA reads it; Ctrl+Up goes to the start of the current line, then to the one before. Ctrl+P moves to the first line of the next paragraph (the lines up to a blank line), a heading with blank lines around it being a paragraph of its own, and axDown says that line once; Ctrl+Shift+P goes to the start of the current paragraph, then to the one before; past the last, "No next paragraph". Ctrl+Shift+Down and Ctrl+Shift+Up go to the next and previous heading, said as Ctrl+H says it, NVDA adding nothing (no "selected" or "unselected"). Ctrl+Page Up: the heading of the section you are in; Ctrl+Page Down: the end of the section's last line with text, deeper headings' text included, the line said; once more: the edge sound. Alt+Enter in the middle of a paragraph: "New line N", the cursor on an empty line under the paragraph; Ctrl+Z takes it out. Alt+Shift+Enter: "New line N at the end"; again: "Empty line N at the end". The status bar's line number follows.
3b. Word wrap off (F11) on a long line: End, then type a few letters past the right edge, then Left past the left edge of the view and Home: the view moves by one character each time, never a jump; the caret stays where the keys put it and never leaves the view (the default font, Segoe UI, and a second font from Options, Text, Font, say Times New Roman); Down from the line's end to a short line shows the short line from its start.
4. F11: "Word wrap, not checked"; a long line is now one line; the caret stays on the same character. Again:
   "Word wrap, checked"; the caret stays.
5. Ctrl+M, Ctrl+H, Ctrl+I, Ctrl+J insert nothing.
5a. New line said (AD-2.8, bundle AX-7.8; `tests/scripts/axDown/12-say-new-line.txt`). At the end of a line, type a
   word and press Enter: NVDA says the word, then "new line". Enter in the middle of a line: "new line". Options,
   Text, Say new line: "Say new line, not checked"; Enter makes a line and nothing is said. Again: "Say new line, checked", and
   Enter says "new line" again. Arrow keys say nothing of it. In an item app's long text field (axTask, a list's
   Notes), Enter says "new line"; Tab, then Enter on Save keeps the text and says no "new line". In axTerminal,
   Shift+Enter in the command field says "new line" and Enter, which runs the command, does not.
5b. Heading sound (bundle AX-7.9; `tests/scripts/axDown/13-heading-sound.txt`). In a Markdown file, Down onto a
   heading's line: a short rising sound, then NVDA reads the heading; Down off it, and onto a plain line: no sound.
   Ctrl+Home onto a first-line heading and the heading jumps (Navigation, Next, Heading): the sound first. A `#` line in a
   fenced code block: no sound. A title underlined with `===` or `---` (`tests/scripts/axDown/22-setext-headings.txt`): the sound on the title's line, none on the underline. A long heading wrapped over two rows sounds once. Options, Text, Sound on headings:
   "Sound on headings, not checked", and Down onto a heading is silent; again: "Sound on headings, checked". In axPreview the same on
   a Markdown file, and in any notice's text (Help, Keyboard shortcuts) h and Down onto a heading line. By ear: is the sound over before NVDA
   starts, and does it carry over speech at your rate?
6. Undo and redo (AD-2.5). Type a word, wait two seconds, type another: Ctrl+Z removes the second word only, Ctrl+Z
   again the first, a third Ctrl+Z says "Nothing to undo"; Ctrl+Y twice puts both back, a third says "Nothing to
   redo". Paste a line (Ctrl+V) and type after it: Ctrl+Z takes the typed text, then the pasted line. Hold Backspace
   over a few words: one Ctrl+Z restores them all, the caret after them. Type, Ctrl+S ("Saved"), Ctrl+Z: the typing
   is undone past the save and the title has its star again. Actions, Undo and Actions, Redo do the same as the keys. Alt+Backspace: "Undone" as Ctrl+Z (the undo of the window, not of the control); Shift+F10 in the text: the menu reads Undo, Redo, Cut, Copy, Paste, Select all.
   Open another file: Ctrl+Z says "Nothing to undo". Nothing but the announcement is spoken on any of these, and
   NVDA's arrow keys read the text as restored.
7. Copy and cut said (bundle AX-7.3d; script `23-copy-and-cut`). Select a line of more than four words with
   Shift+End, Ctrl+C: "Copied: " with its first four words and ", and n more words."; the selection stays and the
   caret has not moved. Edit, Copy and Shift+F10, Copy: the same line. Select two words, Ctrl+X: "Cut: " and the two
   words, once, with no "Copied" before it; the words are gone. Ctrl+C with nothing selected: nothing is said. Select
   one long word (a web address of more than 60 characters), Ctrl+C: its first 60 characters, cut there. By ear: is
   the line heard whole, and short enough?

## 3. Files

1. Open `bom.md`, change a letter, Ctrl+S: "Saved". A hex view shows the mark kept and LF endings only.
2. Open `wide.txt`, edit, save: still UTF-16 LE with its mark. `ansi.txt`: the accented letter survives a save.
3. Open `plain.txt`, Ctrl+S without a change: "Saved", the file unchanged byte for byte.
4a. Session, New window (no key; Ctrl+Shift+N until 2026-11-26): a second axDown window opens on Untitled, empty, and takes the focus; this window is unchanged. Close the new one.
4. Ctrl+N with unsaved changes: the notice "Save changes to plain.txt?" with Save, Don't save, Cancel; Escape
   cancels and the text is still there; Enter saves and the document is empty, "Untitled".
5. Ctrl+S on Untitled opens the Windows Save dialog; cancelling returns to the editor with the focus where it was.
6. Ctrl+Shift+S saves under a new name; the title, the editor's name and the status bar show the new name.
7. With `plain.txt` open and unchanged, go to another window and append a line to the file there (in axChatCloud: "add
   a line to plain.txt"; or in a console: `echo more>> plain.txt`), then Alt+Tab back: "Reloaded, plain.txt changed
   on disk", the caret on the line it was on, and Ctrl+End reads the new line. Now type a character, go away, change
   the file again, come back: "plain.txt changed on disk; Save will ask", your character still there; Alt+Tab away
   and back again: nothing is said twice. Ctrl+S: the notice "The file changed on disk" with Write over, Reload and
   lose mine, Cancel; Escape keeps both; Ctrl+S, Down to "Reload and lose mine", Enter: "Reloaded", your character
   gone and the file's new line there; make a change, Ctrl+S, Enter on Write over: "Saved".
8. Close with Alt+F4 with unsaved changes: the notice; Don't save closes; Cancel stays.
9. Open a locked file, or one that is not text (a `.png`): a notice names the problem; Escape closes it; the window
   stays open on an empty "Untitled" document, and Ctrl+S opens the Save dialog instead of writing over the file. A
   missing file opens as an empty document of that name, which Ctrl+S creates.
10. First Alt+O, F, Keep recent files and folders (bundle AX-5.12; off at first on a fresh computer): "Keep recent
    files and folders, checked". Session, Open recent file lists `plain.txt` and the other files opened or saved in this window as "1. plain.txt
    (<path>)", newest first;
    choosing one opens it, after the unsaved-changes question when there are changes; before any file, "No recent files",
    which NVDA reads and which does nothing on Enter. Alt+O, N, Clear recent files and folders: the question "Clear
    recent files and folders?" with how many entries go, Clear and Cancel; Enter: "Cleared n entries of the recent
    lists", and Open recent file reads "No recent files".
11. Session, Show current file in, File Explorer (no key; Ctrl+W until 2026-11-26): a File Explorer window opens with the file selected and NVDA
    reads its title; Alt+F4 closes it and the focus is back in axDown. On Untitled: "No file yet".

## 4. Find and go to line

1. Ctrl+F: the notice with "Text to find"; type a word, Enter: the caret lands on the match, NVDA reads the line
   with the selection; F3 the next; Shift+F3 back; a word that is not there: "Not found".
2. F12: the field "Go to line (now line n, column m)" is read with the correct numbers; type a number, Enter:
   "Line n of m" and the caret is at the start of that line; a number past the end lands on the last line; a word
   instead of a number: "Not a line number" and the caret has not moved; Escape returns to the editor where it was.
2a. Shift+F12 (SPEC.md AD-2.9): "Line n of m", no field, the caret where it was; Navigate, Say the line number shows
   the key.
2b. F1, `say line numbers`, Enter: "Say line numbers, checked" (Alt+O, T shows the item checked). Down: NVDA reads
   the line, then "Line 2", nothing of the line cut off; Page Down, Ctrl+End, Ctrl+H, and Ctrl+F to a word on another
   line each end on the line's number; F12 with a number says its "Line n of m" alone. Hold Down over ten lines: one
   number, the last line's. Left and Right within a line, a typed letter, and Enter say no number. Again F1, `say line
   numbers`, Enter: "Say line numbers, not checked"; Down says the line alone. Close and reopen: the setting is kept.
3. NVDA+End (NVDA+Shift+End in NVDA's laptop layout) reads the status bar: the name, "Line n, Column m", the encoding and the line ending.

## 5. Text size and font

1. Ctrl+Plus: "Text size n"; the text is larger; Ctrl+Minus back. Close and reopen: the size is kept.
2. Options, Text, Font opens the Windows font dialog; a chosen font is used and kept.

## 6. Menus and help

1. Alt opens the menu; every item is read with its shortcut; Escape closes without changing the text.
2. Help, Keyboard shortcuts opens the shortcuts notice, its first line naming the text's own keys; Page Down and Page Up move a screen of
   its text, Ctrl+Down and Ctrl+Up a line, Ctrl+Shift+Down and Ctrl+Shift+Up a paragraph (a notice keeps the bundle's paragraph keys), Ctrl+P a paragraph too; h and Ctrl+H alike: "In every window of axKit, heading level 2" (the first section),
   Shift+H back; Ctrl+F, type `wrap`, Enter: the shortcuts text is back with "wrap" selected and NVDA reads the
   line, F3: the next line with it, Ctrl+F then Escape: the text is back where it was; Escape closes the notice and
   the focus is back in the editor at the same place.
3. Help, User guide shows this app's guide, and Ctrl+H, Ctrl+K, Ctrl+L and the other navigation keys move through it, spoken
   as in the editor, "No next table" when there is none; Help, About, Version names the version of axKit, the apps
   and the folders; About, Licence, Attribution and axKit guide open their notices, Escape closes each.
4. Alt+W: the Window menu with Open windows, Recently closed, Close all windows, Say the status (F9: the status bar is said); Alt+K: the axKit menu with Apps, Access layers, Claude and axKit Tools; Alt+O: Options, ending after a separator with Theme, Open the sounds folder, Edit app keys file, Check for updates at start, Keep a log of events, Keep recent files and folders and Clear recent files and folders;
   Alt+H: Help with Command palette, Keyboard shortcuts, User guide, the resources, Send a report, Your reports, Diagnostics (Test a key, Copy diagnostics), Check
   for updates and About (bundle AX-9.1); Help, About, axKit on GitHub: the browser opens the repository page. With a second
   axDown open, Open windows reads "1. <name> - axDown, 1 of 1" and Enter brings that window to the front; Alt+K, A, then axDown starts a new Untitled window. Alone, Open windows holds
   "No other open windows", which NVDA reads and which does nothing. Close a window that has `plain.txt` open: in another window Alt+W, R reads "1. plain.txt,
   axDown, <path>" and Enter opens it in a new window; Session, Open on another file puts the one you left there too. Alt+W, C
   (Close all windows) with unsaved changes in one window: that window asks "Save changes?" and the others close.
5. Options, Check for updates at start: read as checked; Enter unchecks it. Help, Diagnostics, Copy diagnostics: "Copied diagnostics"; Options, Developer, Open settings file: a new axJSON
   window on `axDown.json`. Help, Markdown resources, Markdown basics: the browser opens commonmark.org; GitHub
   Flavored Markdown opens its page.
6. The command palette (bundle AX-10), with the caret in the middle of a line. F1: "Command palette",
   the field "Search commands"; with nothing typed, Down: "A key alone moves and reads…, 2 of …", the rules of the
   keys, then the window's keys line by line, then "Every command of this window, by menu" and each command with its
   menu and key; Enter on a line of the rules says it again and the palette stays; Up back; Ctrl+Home at the first
   line plays the low note and says it again. Escape, Ctrl+Comma: the same palette. Type `wrap`: after a
   moment "Word wrap, …, 1 of 1"; Down: the low note, then "Word wrap, …, 1 of 1" again; Enter: the palette closes, NVDA is back in the editor at the same place, and
   "Word wrap, checked" (or "not checked") is said; Options shows the item changed. F1, type `xyz`:
   "No commands match xyz"; Enter says it again and the palette stays; Escape: back in the editor, nothing run.
   F1, `save as`, Enter: the Save as picker opens. Alt+H, P (Help, Command palette, the menu's first item) opens it too. Recent files and the
   Window menu's lists are not in it; Alt+K, Apps, axDown is ("axDown, axKit, Apps").
7. The key test (bundle AX-8.12; script `15-key-test`), with the caret in the middle of a line. Alt+H, D, T (Help,
   Diagnostics, Test a key): "Key test. Press any key to hear its name and what it does here. Press Escape to end."
   F9: "F9: Say the status" and no status; F4: "F4: Send a report" and no form; F12: "F12: Go to line";
   Ctrl+H: "Ctrl+H: Next, Heading"; a letter: "A: types the letter" and the text unchanged; Down: "Down: moves in the
   text" and the caret where it was; Enter: "Enter: makes a new line" and no line; Shift+F9: "Shift+F9: no command of this
   window"; Alt alone: "Alt alone: opens the menu bar", the bar closed; Ctrl alone: "Ctrl alone: no command of this
   window"; Alt+F4: "Alt+F4: Exit", the window still there. Escape: "Key test ended" at once, Escape itself not
   named. The title has no star, the caret is where it was, and the same keys act
   again. Started again and left with Alt+Tab: "Key test ended" as the window is left. A key that is never said did
   not reach axKit: NVDA+1, NVDA's input help, says whether NVDA saw it.

## 7. Updates and uninstall

1. Help, "Check for updates (axKit <version>)..." names the version you have and reports in a notice either way; Help, About, Version names it too
   and "Latest release on GitHub: axKit <version>" with the releases page.
2. With an older build installed (set `<Version>` in `src/AxKit/AxKit.csproj` below the latest release, `.\publish.ps1`,
   set it back), open a file: the notice "Update to axKit <newest>" opens by itself with four buttons. Escape (Later):
   the Help menu has "Update to axKit <newest>..." below Check for updates, and Check for updates asks GitHub again and opens
   the notice once more; Enter there closes it as Later does ("Enter or Escape: Later." ends its text). Tab to I accept
   all terms, install and restart and press it: the notice "Updating to axKit <newest>" with a progress bar that
   NVDA reports by its progress bar settings; "Downloaded. Installing" at about 80 percent, then "Installed.
   Restarting"; axDown closes and comes back on the same file (or empty, as it was), Help, About, Version naming the newest
   version. Again with the older build: Escape during the download says "Update cancelled" and keeps the version;
   I accept all terms, install and close says "Installed. Closing" and axDown does not come back; the Start menu entry is the newest
   version. With unsaved changes, I accept all terms, install and restart: the "Save changes?" question; Escape (Cancel): "Update
   installed. It starts with the next axDown", the window stays; a later Exit with Don't save closes without
   starting axDown again.
3. Settings, Apps, axKit, Uninstall removes axDown's Start entry, its file menu entries, Open with, and `axDown.cmd`
   together with everything else of axKit; `%APPDATA%\AxKit\axDown.json` stays.

## 8. Navigation (from the version with section 9 of the spec)

1. In `long.md`, Ctrl+H: the caret moves to the next heading and its line is spoken; Ctrl+Shift+H back; at the last
   heading: "No next heading", at the first: "No previous heading".
2. A heading-looking line inside a fenced code block is skipped.
3. Plain arrow keys still speak nothing of axDown's own.
4. Ctrl+2: the next level-2 heading, other levels skipped, spoken "…, heading level 2"; Ctrl+Shift+2 back; past the
   last one: "No next heading level 2". Navigation, Next and Navigation, Previous each list Heading and Heading level 1 to
   6 with their keys, and the items do the same as the keys.
5. Ctrl+K: the caret on the next link's first character, "GitHub, link"; Ctrl+Shift+K from inside a link: the link
   before it; a bare https address and an `<https://…>` address count, an image does not.
6. Ctrl+L: "List with 3 items, one" at the first item; Ctrl+I: the next item's text, nested items included; a numbered
   list after a bulleted one is a second list.
7. Ctrl+Q: "Block quote, " and the first line; Ctrl+T: "Table with 3 rows and 2 columns" at the header line; nothing
   inside a fenced code block counts. Navigation, Next and Navigation, Previous list Link, List, List item, Block quote
   and Table with their keys.
8. Navigation mode (bundle AX-8.13, AD-5.3): Ctrl+Space: "Navigation mode", and NVDA+End (NVDA+Shift+End in NVDA's laptop layout, or F9) reads ", navigation mode"
   after the file's name. h, Shift+H, 2, k, l, i: the same jumps and words as Ctrl with the letter, each after a
   high glassy tick that is over before NVDA speaks (on a heading the heading sound follows it). h past the last heading:
   a low buzz and no tick, then "No next heading". A letter or a digit that is no jump, Space or a sign: a
   wooden bonk, the text and the title unchanged. Enter, Backspace, Delete, Ctrl+V and Ctrl+Z: the edge sound, the
   text and the title unchanged. By ear: the three sounds are told apart from each other and from the edge sound,
   and none of them is heard in edit mode.
   Actions, Undo: the edge sound and "Navigation mode: press Ctrl+Space to edit". Arrows and Shift+arrows move and select as ever.
   Ctrl+Space: "Edit mode"; a letter types. In Help, User guide (a read-only text), Ctrl+Space: "Read only: there is
   no edit mode here".

## 9. AI help: a question about this window (docs/axKit/ai-help.md AH-1, AH-6; 2026-11-09)

The automated part is `tests/scripts/axDown/11-ask-claude.txt`, against a fake Claude; the steps marked "(real)" need
Claude Code installed and logged in, and are the user's by ear.

1. With Claude off (axKit menu, Claude, Use Claude in axKit unchecked) and no agreement recorded (delete `consent.json`
   first, or read the step with the agreement remembered: Shift+F1 says "Claude on" and opens the question field):
   Shift+F1 opens the reminder "Before Claude helps in axKit" at once, read with its check box; Escape: "Claude stays
   off", the editor has the focus.
2. Shift+F1 again: the reminder; Tab to the box, Space: "checked"; Enter: "Claude on", then the notice "Ask Claude
   about this window" with its field.
3. Shift+F1: the notice "Ask Claude about this window" is read, then "Your question about this window, edit". Type
   "how do I turn word wrap off" and Enter: "Asking Claude" as a notice; then "Claude says" and the answer, the focus
   on its text so that NVDA reads it from the top; Down reads it line by line (real: the answer names F11).
4. Tab: "Ask more about this answer, edit"; type "and back on?", Enter: "Asking Claude", then a new "Claude says" in
   the same conversation (real). Tab twice: the Copy button; Enter: "Copied"; the notice stays. Escape: the editor has
   the focus again, on the same line as before.
5. Shift+F1, then Escape: nothing asked, the editor has the focus. Ctrl+Slash: the same notice as Shift+F1 opens, and no character is typed into the text (bundle AX-8.15); Escape.
6. Alt+A, C, F: "Folders Claude may read", "No folders yet…", the text naming Claude's working folder; Tab to Add a
   folder, Enter: the folder picker; Escape it: the notice comes back; Escape closes it. Alt+A, C, W: axFile opens on
   `Documents\axKit\Claude`; Alt+F4.
7. Alt+A, C, U: "Claude off"; Alt+A, C, U: "Claude on" (the agreement is remembered); Alt+A, C, U: "Claude off".

## 10. Format (SPEC.md AD-12, 2026-11-22)

On a copy of `manual_tests/axDown/_main.md`, or any Markdown file.

1. On a plain line, Shift+Alt+Right: "Heading 1", and the line starts with a number sign and a space; again:
   "Heading 2". Shift+Alt+Left twice: "Heading 1", then "No heading" and the line is plain again; once more: the
   edge sound and "No heading". On a title underlined with `---` (`tests/scripts/axDown/22-setext-headings.txt`),
   Shift+Alt+Right: "Heading 3", the title now "### " and its words, the underline gone; Ctrl+Z: both lines back.
2. Alt+A, F: the Format menu reads Heading 1 to Heading 6, Heading deeper, Heading shallower, Bold, Italic, Code,
   List item, Block quote. Heading 3: "Heading 3"; the same again: "No heading".
3. With the caret in a word, Ctrl+B: "Bold on", two asterisks on each side of the word, the caret still in the
   word; Ctrl+B: "Bold off". Select three words, Ctrl+B: "Bold on", around all three. In an empty place, Ctrl+B,
   type a word: it stands between the asterisks.
4. Alt+A, F, I on a bold word: "Italic on", three asterisks; Ctrl+B there: "Bold off", one asterisk stays.
   Alt+A, F, C on a word: "Code on", a backtick on each side.
5. Select three lines, Alt+A, F, L: "List item on, 3 lines", each starts with a dash; again: "List item off, 3
   lines". Alt+A, F, Q on one line: "Block quote on"; again: "Block quote off".
6. Ctrl+Z after any of them: "Undone", the whole change back in one step.
7. Ctrl+Space, then Ctrl+B: the edge sound and "Navigation mode: press Ctrl+Space to edit"; nothing changed.
8. By ear, the maintainer's: whether "on" and "off" are the right words, and whether the three keys sit well.

## 10a. Moves (SPEC.md AD-12.7, batch K2, 2026-11-30)

On a copy of `manual_tests/axDown/_main.md`, or any Markdown file with headings of two levels and a list.

1. On a line under a heading, Alt+Down: "Moved below line N", NVDA reading nothing over it, the cursor on the moved
   line; Alt+Up: "Moved above line N+1"; on the first line Alt+Up: the edge sound and "The first line: nothing
   moved". Ctrl+Z: "Undone", one move back.
2. Alt+Page Up on a line in a section's text: "Moved to the top of the section ...", the line first under its
   heading; Alt+Page Down: at the bottom, above the blank line before the next heading. On a heading: "On a heading:
   nothing moved".
3. In a level 2 section with a level 3 heading in it, Shift+Alt+Down: "Moved below the heading ...", and Ctrl+Shift+Up
   and Down show the level 3 heading went with it; in the level 3 section with no other of its level,
   Shift+Alt+Down: "The last of its level here: nothing moved". Shift+Alt+Page Up: "Moved first, above the heading ...".
4. On the second item of a list, Alt+Right: "Level 2", the item indented under the first; Alt+Left: "Level 1". On a
   plain line Alt+Left: the edge sound and "Plain line: nothing changed" (Alt+Right there, section 10c).
5. Ctrl+Space, then Alt+Down: the edge sound and "Navigation mode: press Ctrl+Space to edit"; nothing moves.
5a. The second look at K2 (2026-12-01). Select two lines with Shift+Down and press Alt+Up: the same two lines are
   still selected after the move, NVDA reading the selection as it does after a key; with the selection made upward
   (Shift+Up), Shift+Up once more after the move extends it upward. Alt+Up onto a heading's line: the move's sentence
   alone, no heading sound. In a numbered list, Alt+Right on "2.": "Level 2", the item now "1." under the first. On
   the first line inside a fenced code block, Alt+Up: the edge sound and "The top of the code block: nothing moved".
   Open `manual_tests/axDown/plain.txt`: Ctrl+Shift+Down and Ctrl+Page Down go by paragraph and its end, as in
   every text, and Navigation, Start of the heading section is unavailable.
5b. Batch K3f. A move that would change what the text means is refused: in a list "1. A", then "2." with nothing
   after it, Alt+Right on "2.": the edge sound and "It would read as the words above it: nothing changed", the text as
   it was. On the underline of a title with a paragraph and a blank line above it, Alt+Up: the edge sound and "Line
   N would read as a heading: nothing moved".
5c. Batch K3g. On the line after a title underlined with `-----` that has a blank line above it, Alt+Up: "Moved above
   line N", the line now at the end of the paragraph above the blank line, the title as it was. In `docs/axDown/tutorial.md`,
   in section 7, Shift+Alt+Up, Shift+Alt+Down, Shift+Alt+Page Up and Shift+Alt+Page Down each move the section (no
   refusal). On a title "A" underlined with `---` and a rule `---` after it, Heading 2 from the menu: the edge sound and
   "It would still read as a heading: nothing changed".

6. By ear, the maintainer's: the words of each move, and whether Alt+Page should stop at the line's own heading
   (it does) or go into the deeper sections under it.

## 10b. New section or list item (SPEC.md AD-12.8, 2026-12-30)

On a copy of `manual_tests/axDown/_main.md`, or any Markdown file with headings of two levels and lists.

1. On an item of a bulleted list, Ctrl+Enter: "List item added"; Down and Up read the new item, its marker the
   same, under the item and the lines nested in it, and what you type goes after the marker.
2. On "2." of a numbered list of four, Ctrl+Enter: "List item added", the new item "3.", the ones after it now "4."
   and "5.". On a task "- [x] done", the new item reads "- [ ] ".
3. On a paragraph under a level 2 heading, Ctrl+Enter: "Section added, heading 2"; the caret after "## " on a line
   after the section's last line, a blank line before it where the file has them. Inside a fenced code block the
   same: the section the block is in.
4. On a line above the first heading that is no list item: the edge sound, nothing changed.
5. Ctrl+Z after any of them: "Undone", the whole change gone in one step. Ctrl+S still saves: "Saved".
6. Ctrl+Space, then Ctrl+Enter: the edge sound and "Navigation mode: press Ctrl+Space to edit"; nothing changed.
7. By ear, the maintainer's: the two sentences, and whether the caret lands where he wants to type.

## 10c. A level in or out (SPEC.md AD-12.7, AD-D11, 2026-12-30)

On a copy of `manual_tests/axDown/_main.md`, or any Markdown file with headings of three levels and a list; the
automated part is in `tests/scripts/axDown/20-moves-and-jumps.txt`.

1. On a level 2 heading with a level 3 heading under it, Alt+Right: "Section at heading 3"; Ctrl+Shift+Down and
   Ctrl+Shift+Up read both headings one level deeper. Alt+Left: "Section at heading 2", both back. Ctrl+Z after one:
   "Undone", every heading of the section back in one step.
2. On a level 1 heading, Alt+Left: the edge sound and "Heading 1: nothing changed". In a section with a level 6
   heading in it, Alt+Right: the edge sound and "A heading of level 6 in the section: nothing changed".
3. Shift+Alt+Right on the level 2 heading: "Heading 3", the heading alone, the one under it as it was.
4. On a plain line after a bulleted list and a blank line, Alt+Right: "List item", the line now an item of that list,
   the caret where it was in the words; on a blank line after a numbered list, the next number, the caret after it;
   after a task "- [x]", a new task's "- [ ] ".
5. On an item of the first level with an item nested under it and a blank line above it, Alt+Left: "Plain line", the
   marker gone and the nested item now of the first level. On the middle item of a list with no blank lines,
   Alt+Left: the edge sound and "It would read as the words of the item above it: nothing changed".
6. On a line in a fenced code block, Alt+Right: the edge sound and "On a line of code: nothing changed"; in a table:
   "In a table: nothing changed".
7. By ear, the maintainer's: the four sentences, and whether the menu names List item deeper and List item shallower
   should become Deeper and Shallower.

## 11. Templates (SPEC.md AD-13, 2026-11-23)

1. Select a word, Alt+A, T, L: "Link inserted"; the word stands in square brackets, and what you type next goes
   between the round brackets. With nothing selected: "Link inserted", empty square brackets.
2. Alt+A, T, T: "Table inserted", two columns and two rows; what you type goes into the first cell.
3. Select two lines, Alt+A, T, C: "Code block inserted", the lines inside the fence.
4. Options, General, Templates in axTemplate: axTemplate's browser opens. Make a template `Meeting` with the text
   `# Meeting {caret}` and a second line `Present: {selection}`, and check axDown. Back in axDown, select a name,
   Alt+A, T: the menu ends with "1. Meeting"; Enter: "Meeting inserted", the caret after "# Meeting ", the name
   after "Present: ". A template checked for axJSON alone is not in axDown's menu.
5. F1, `insert template`: the first match "Link, Actions, Insert template, 1 of 4"; Down reads the others.
   F1, `meeting`, Enter: "Meeting inserted".
6. Ctrl+Z after any of them: "Undone", the whole template gone in one step.
7. Ctrl+Space, then Alt+A, T, L: the edge sound and "Navigation mode: press Ctrl+Space to edit".
8. With no file in the folder, the menu's last item reads "No templates of your own yet" and does nothing.

## The menu bar and Context (bundle AX-9.1, AX-9.11, 2026-11-11)

1. In the text with a word selected, Shift+F10: Context opens on "Cut Ctrl+X" and NVDA reads it, not the edit control's own menu; the Applications key and a right click the same; Escape: back in the text, the caret and the selection where they were. Alt, then Right along the bar: Session, Actions, Navigation, Context, Options, Window, axKit, Help.
