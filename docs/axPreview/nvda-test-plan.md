# axPreview NVDA test plan

The files for this plan are in `manual_tests/axPreview`, made and reset by `.\manual_tests\prepare.ps1 axpreview`; its `_main.md` says which folder or file each section uses.

Run with NVDA before a release, on a folder with `README.md` (headings, links, a list), `plain.txt`, `app.log`, a `.json` file, an `.exe` or `.mp3`, and a file over 32 MB, after `.\run.ps1 -App preview C:\path\to\README.md` and from axFile on the same folder. Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axPreview/SPEC.md` (AP-n.m).

## 1. Start and the text (AP-1, AP-2)

1. Start axPreview on `README.md`: NVDA reads "README.md, axPreview, <full path> (axKit Tools: none) window", then "README.md, read only, edit, multi line" and the first line. Nothing else is spoken. The menu bar (Alt): Session, Actions, Navigation, Context, Options, Window, axKit, Help; Actions holds one item, "No actions here yet".
2. Down Arrow reads the next line; Ctrl+Right reads words; typing a letter changes nothing and says nothing; Ctrl+V does nothing. Shift+Down selects a line; Ctrl+A, Ctrl+C: the text on the clipboard.
3. `l`: "Line 2 of 40" (your numbers). F12: the field "Go to line (now line 2, column 1)" under the text; type `5`, Enter: "Line 5 of 40", the caret there; F12, type `x`, Enter: "Not a line number". Typing `l` into the Go to line field puts an l in the field.
4. Ctrl+H: "Install, heading level 2" (the next heading); Ctrl+Shift+H back; Ctrl+2: the next level 2 heading; Ctrl+K: the next link; Ctrl+L: the next list; Ctrl+I: the next list item; Ctrl+Q: "No next block quote" when there is none; Ctrl+T: a table or "No next table". Alt+N, X: the Next submenu lists them with their keys.
5. Ctrl+F, type `update`, Enter: the match selected and its line read; F3: the next; Shift+F3: back. Page Down, Page Up, Ctrl+Down, Ctrl+Up, Ctrl+Shift+Down, Ctrl+Shift+Up (by heading), Ctrl+Page Down, Ctrl+Page Up (the heading section's last and first line), Ctrl+P and Ctrl+Shift+P (by paragraph, the first line heard once) as in axDown; in `plain.txt` Ctrl+Shift+Down and Ctrl+Page Up go by paragraph instead, as in every text.
6. NVDA+End (NVDA+Shift+End in NVDA's laptop layout): "README.md", then "Line 5, Column 1 · UTF-8 · CRLF" (the file's values). F11: "Word wrap, not checked", the caret where it was; again: "Word wrap, checked".
7. Ctrl+S: "Nothing to save here". Help, Keyboard shortcuts: the notice; Ctrl+H in it jumps to its headings; Escape.
8. Ctrl+O: the Windows file picker on text files; pick `plain.txt`: the window shows it, the title "plain.txt, axPreview, <full path> (axKit Tools: none)"; Ctrl+H: "No next heading". Alt+S, R, with Options, Keep recent files and folders checked before the first file (Alt+O, F; bundle AX-5.12, off at first on a fresh computer): "Open recent file submenu", "1. plain.txt (…)", "2. README.md (…)"; 2: README.md is back. Alt+O, N, Clear recent files and folders, Enter on Clear: "Cleared n entries of the recent lists"; Alt+S, R: "No recent files".
9. Ctrl+O, All files, pick the `.exe`: it opens, its text the readable text inside it under "No preview for this kind yet; the readable text inside it follows.", or "No readable text was found in <name>."; Ctrl+E is "Open in Windows' program" in the Session menu (since 2026-10-24; the notice "Not a text file" before). Pick the file over 32 MB: the notice "Too large" naming the size. Pick `app.log`: it opens, since its bytes read as text.
9a. Console: `axpreview gone.txt` (a file that does not exist): the notice "File not found" naming it, the window empty, "Untitled, axPreview"; Enter closes it; Ctrl+E: "No file yet". Ctrl+O on a file whose first eight kilobytes are text with a NUL further in (make one): the error notice, and README.md is still shown.
10. Edit `README.md` in another program while axPreview is in the background, then Alt+Tab back: "Reloaded, README.md changed on disk", the caret on the same line. F5: "Reloaded".
11. Ctrl+E on README.md: a new axDown window on it, the focus there; Alt+F4 closes it. On the `.json` file, Alt+S: the item reads "Edit in axJSON Ctrl+E"; Ctrl+E: axJSON. Alt+S, I: File Explorer (no key; Ctrl+W until 2026-11-26), axTerminal, axFile; Enter on axFile: axFile on the folder with the file selected. Alt+S, I, File Explorer: File Explorer with the file selected.
12. Ctrl+N: a second axPreview window, "Untitled, axPreview", empty; Ctrl+E and Alt+S, I, File Explorer there: "No file yet"; Alt+F4.

## 2. The hand-over (AP-1.2, AP-1.3)

1. With an axPreview window open on README.md, in axFile on the folder, Shift+Enter on `plain.txt`: the axPreview window comes to the front showing `plain.txt`, NVDA reads its title and the text; no second window (Alt+W, O lists one axPreview). Shift+F10, E (Preview) on `app.log`: the same.
2. Shift+Enter on the `.exe` in axFile: the axPreview window comes to the front showing it in place of `app.log`, its text the readable text inside it under "No preview for this kind yet; the readable text inside it follows." (or "No readable text was found in <name>."), the Details list under it, and the Session menu's Ctrl+E item "Open in Windows' program" (since 2026-10-24; the notice "Not a text file" before). Back in axFile, Shift+Enter on `plain.txt`: the window shows `plain.txt`, NVDA reading its title and text; no second window.
3. Shift+Enter on a folder in axFile: a new axFile window on that folder, not axPreview.
4. Close the axPreview window; Shift+Enter on `README.md` in axFile: a new axPreview window opens on it.
5. In File Explorer, right-click `README.md`, Open with axKit, axPreview: the open window takes it. Make axPreview the default for `.log` (Settings, Apps, Default apps, or Open with, Always): Enter on `app.log` in axFile and a double click in File Explorer open axPreview. Set the default back if wanted.
6. Console: `axpreview C:\path\to\plain.txt`: the open window takes it and comes to the front; `axpreview --new C:\path\to\plain.txt`: a second window.

## 3. Text, notices, the Window, axKit and Help menus (AP-3)

1. Ctrl+Plus: "Text size 13" (or the next size), the caret where it was; Ctrl+Minus back. Options, Text, Font: the font picker; Escape.
2. Help, User guide: this guide; Ctrl+H moves through its headings; Escape.
3. Alt+W: the Window menu with Recently closed (the file an axPreview window had when it closed), Open windows, Close all windows, Say the status (F9: the status bar is said); Alt+H: Help with Command palette, Keyboard shortcuts, User guide, the resources, Send a report, Your reports, Diagnostics (Test a key and Copy diagnostics), Check for updates and About; Alt+K: the axKit menu with Apps, Access layers, Claude and axKit Tools; Alt+O: Options, ending after a separator with Theme, Open the sounds folder, Edit app keys file, Check for updates at start, Keep a log of events, Keep recent files and folders and Clear recent files and folders.
4. Help, Diagnostics, Copy diagnostics: "Copied diagnostics"; paste somewhere: the versions, the file with its encoding and the log's end. Alt+F4 closes without a question.

## 5. The Details list and the kinds of file (AP-6, AP-7)

Files: `README.md`, and a Word document, a zip, an MP3 and a picture of your own (any will do).

1. Open `README.md`: NVDA reads the text as before. Tab: "Details, list", then "File". Down: "Name: README.md", then the folder, "Size: …, … bytes", "Type: …", the dates. Down further: "Contents", the encoding, the line ending, the lines, words and characters; then "Windows' details" with whatever Windows has. Nothing is spoken but the lines.
2. Type `wor`: the Words line. Ctrl+C: "Copied: " and the number, "Copied: 312." (bundle AX-7.3d); paste into another program: the number alone. Enter: "Enter opens the Folder line in axFile". Up to the Folder line, Enter: axFile opens on the folder, README.md selected.
3. F6: back in the text, the caret where it was; F6 again: the list, on the same line. Shift+Tab from the list: the text. With Go to line open (F12), Tab goes text, field, list.
4. F5 while in the list: "Reloaded"; the list stays on its line. Listen for whether NVDA reads the line again, and note it.
5. Open the Word document: its text, headings starting with #; Ctrl+H moves by them; the status bar says "Word document"; the Details list's Contents group gives the paragraphs, headings and tables, and the Windows group its author or pages when Windows knows them. Session menu: "Open in Windows' program" (Ctrl+E) opens Word or the program Windows has.
6. Open the zip: one line per file with its size and date; the Details list counts files and folders and the packed and unpacked sizes.
7. Open the MP3: "<name> is a sound file (MP3). …"; the Windows group gives its length, bit rate, artist; Ctrl+E plays it in axMedia. Open a picture with words in it (a screenshot): "<name> is a picture (PNG). Reading its text…", then within a second or two "Text read: N lines" and the text in the window, one line per line, under a first line naming the picture; the Contents group has "Text lines: N"; the Windows group gives its dimensions; Ctrl+E opens it in Windows' program. A picture without words: "No text found in the picture".
7a. Alt+PrintScreen on any window, then in axPreview Ctrl+Shift+V: "Text read: N lines" and that window's text; the title names a file clipboard-<date>-<time>.png. With nothing but text on the clipboard: "No picture on the clipboard. Alt+PrintScreen copies the window in front; PrintScreen the whole screen".
8. Session, Open with on the README: "1. axDown", then Windows' program for it and Choose another program…; Enter on axDown opens it there once. Choose another program…: Windows' own dialog; Escape closes it, nothing changed.

## The menu bar and Context (bundle AX-9.1, AX-9.11, 2026-11-11)

1. In the text, Shift+F10: Context opens on "Copy Ctrl+C"; Alt, A: one item, "No actions here yet".
