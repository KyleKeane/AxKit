# axClipboard NVDA test plan

Run with NVDA before a release, after `.\run.ps1 -App clipboard`, with axDown open on a scratch file. Quit an installed axClipboard first. Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axClipboard/SPEC.md` (CP-n.m). axOpen's plan (`docs/axOpen/nvda-test-plan.md`) is run in the same pass while the two share `HotkeyForm`.

## 1. Start and the hotkey (CP-1)

1. Start axClipboard: "axClipboard (axKit Tools: none) window", then "Search the clipboard, edit". Escape: axClipboard hides and NVDA reads the window you were in; typing goes there.
2. In axDown, copy three different lines (Ctrl+C on each). Nothing is spoken by axClipboard.
3. Press End in axDown, so that nothing is selected there. Ctrl+Shift+Comma: "axClipboard (axKit Tools: none) window, Search the clipboard, edit". Down: the third line you copied, "…, 1 of 3". Ctrl+Shift+Comma again: axClipboard hides.
4. Run `axClipboard` in a console while axClipboard runs: the running window comes to the front; no second axClipboard starts.
5. Alt+F4 in axClipboard: it hides, it does not end; Ctrl+Shift+Comma brings it back with the items.
6. The selection (CP-2.6, the launch sequence): in axDown select a word of the second line you copied, Ctrl+Shift+Comma: the field holds that word, selected ("Search the clipboard, edit, selected <word>"), and after the pause "<that line>, 1 of 1". Type a letter: it replaces the word. Escape, then Ctrl+Shift+Comma with nothing selected in axDown: the field is empty and every item is there. Select a word no item holds: after the pause "Nothing in the clipboard history matches <word>". A password field, or a console, with text selected: the field is empty. What is heard once the words are in the field is `tests/nvda-scripts/axClipboard-selection-searched.txt`.

## 2. The items (CP-2, CP-3)

1. Down, Up: each item read with its place; at the last one, Down plays the low edge sound and reads it again. Ctrl+Home, Ctrl+End: the first and the last.
2. Type a word of one item: after a moment "<that item>, 1 of 1". Backspace the word: the list shows all items again.
3. Copy the first line again in axDown, then Ctrl+Shift+Comma, Down: that line is first, and it is in the list once.
4. Copy a text of three lines: its item reads "<first line>, 3 lines". F7: the notice "Clipboard text, 3 lines" with the whole text; Escape.
5. Ctrl+P: "Recording paused"; copy a line in axDown; Ctrl+Shift+Comma: that line is not in the list. Ctrl+P: "Recording". NVDA+End (NVDA+Shift+End in NVDA's laptop layout): "N items" and "Recording".
6. Copy a password from a password manager that marks it private (KeePassXC, Bitwarden, 1Password): it is not in the list.

## 3. Pasting (CP-4)

1. In axDown, put the caret on an empty line. Ctrl+Shift+Comma, Down to an item, Enter: axClipboard hides, NVDA reads axDown, and the item is pasted at the caret.
2. Ctrl+Shift+Comma, an item, Shift+Enter: axClipboard hides and NVDA reads the window you were in; nothing is said by axClipboard and nothing is pasted; Ctrl+V in axDown pastes it.
3. Delete on an item: "Removed". Ctrl+Shift+Delete: the notice "Clear the clipboard history?"; Escape: nothing changes; again and Enter: "Clipboard history cleared"; Down: the low sound and "The clipboard history is empty".

## 4. Settings and the rest (CP-5, CP-6)

1. Options, Hotkey: the notice "Press the key that brings axClipboard up…"; press Ctrl+Alt+Shift+V: the field says it; Enter: "Hotkey Ctrl+Alt+Shift+V"; the new key shows axClipboard. Set it back to Ctrl+Shift+Comma.
1a. The key taken over (CP-D1, 2026-11-14): with axClipboard ended, set `"hotkey": "Windows+Alt+V"` in `%APPDATA%\AxKit\axClipboard.json`, as 5.8.0 left it. Start axClipboard: Windows+Alt+V does nothing, Ctrl+Shift+Comma brings it up, and Options, Hotkey says "Now: Ctrl+Shift+Comma". Then choose Ctrl+Alt+Shift+V, quit and start again: that key still brings axClipboard up. Set it back.
2. The history in memory only (CP-3.4, 2026-12-03): copy two lines, Session, Quit axClipboard, start it again: the history is empty. Options has no Keep history between runs.
2a. A history an earlier version kept (CP-3.4): with axClipboard ended, put `"keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA=="` into `%APPDATA%\AxKit\axClipboard.json`, as 5.10.0 left it. Start axClipboard and bring it up: after the field's name NVDA says "The kept clipboard history was removed: axClipboard now keeps its history only while it runs." once; the list is empty, and the file holds neither member and has no `axClipboard.json.bad` beside it. Hide it, quit, start again: nothing is said.
2b. The same after a start in the background, as after an update (CP-3.4): quit axClipboard, put the two members back, and run `axClipboard --hidden` in a console: nothing is said. Ctrl+Shift+Comma: after the field's name NVDA says "The kept clipboard history was removed: axClipboard now keeps its history only while it runs." once.
3. Help, Keyboard shortcuts: the notice; Escape. F1: the command palette, Down reads the rules of the keys; Escape.
   Help, User guide: this guide.
4. Alt+H, About, Version names axClipboard among the apps.
5. The door to axKit Tools (CP-6.4): Session, Open this window to axKit Tools: a list over the window, its name "Open this window to axKit Tools?" with what the history holds, on "Read" (with an empty history) or "Clear the history, then open for Read"; Down reads each answer, then "Read the details" and "Cancel (Escape)"; a letter typed reads the question again; Read the details shows the text, its first paragraph ending with "axClipboard stays up while it is open to axKit Tools; hiding it closes it to them. What you copy while it is open to axKit Tools joins the history, and an AI assistant can read it there.", and Escape comes back to the list; Escape on the list opens nothing, the window stays up with the caret in its field. Open it again; Enter on Read: "axClipboard, axKit Tools: read". With items kept, a copy made in another program while the list waits, then Enter on a Keep answer: the question again, its name saying first "The history changed while you were asked". Alt+Tab to axDown: axClipboard stays on screen behind axDown (axDown lies over it; seen, or NVDA's object review of the screen) and says nothing. Alt+Tab back, if Windows lists axClipboard there (a window that is not on the taskbar may not be; note which), else Ctrl+Shift+Comma: axClipboard is in front again; with a clip selected, Enter pastes it into axDown, the program you came from (CP-D3). Bring axClipboard up again with Ctrl+Shift+Comma, open the door once more, Alt+Tab to axDown, then Ctrl+Shift+Comma: axClipboard comes in front with the caret in its field. Escape: axClipboard hides with nothing said. Ctrl+Shift+Comma: Session offers Open this window to axKit Tools again. With the door closed, Alt+Tab to axDown hides axClipboard as before.
6. Left out of pictures of the screen (CP-6.4, bundle AX-11.14): that Windows holds the window out is the script's (`tests/scripts/axClipboard/01-basics.txt`, `leftOutOfPictures`); owed, by a sighted look or a capture tool once, with axClipboard's door to axKit Tools open so that it stays up when the capture tool comes in front: a real screenshot of the whole screen shows what lies behind axClipboard, and axDown as it is.

## The menu bar and Context (bundle AX-9.1, AX-9.11, 2026-11-11)

1. With a clip selected, Alt, C: Context opens on "Paste Enter"; Alt, A: "Clear history".
