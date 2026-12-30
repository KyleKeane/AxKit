# axStart NVDA test plan

Run with NVDA before a release, after `.\run.ps1 -App start`. Every step says what NVDA should read; a step that reads
differently is a defect. The specification is `docs/axStart/SPEC.md` (AS-n.m). axStart needs no files of its own: it
reads the Start menu's programs. Write each pass into `docs/axKit/nvda-test-record.md`, by step.

Before starting: install the build (`publish.ps1`), or quit any running axStart (Session, Quit axStart). Have Notepad and Calculator installed (they are, on Windows 11).

## 1. Bringing it up and putting it away

1. In axChatCloud, press Ctrl+Shift+Space: NVDA says "axStart (axKit Tools: none) window, Search programs, edit" and nothing else.
2. Escape: axStart is gone and axChatCloud has the focus again, on the line it was on.
3. From File Explorer, then from the desktop (Windows+D): Ctrl+Shift+Space brings the field up each time, in front.
5a. Bring it up, then NVDA+N: the NVDA menu opens and the launcher stays; Escape: the menu closes and the field has the focus again. NVDA+Ctrl+G (the NVDA settings), then close it: the same.
4. Ctrl+Shift+Space while the field shows: it hides.
5. Bring it up, Alt+Tab to another program: axStart hides itself.
6. Bring it up, Alt+F4: it hides; Ctrl+Shift+Space brings it back (the process still runs).
7. Start menu, `axKit axStart`, while axStart runs: the field comes up; no second axStart starts (Task Manager shows one `AxKit.exe start`).

## 2. Typing and moving

1. Type `calc`: NVDA echoes the letters; after a pause, "Calculator, 1 of n".
2. Type `note`: "Notepad, 1 of n" (or the most started one). Down: the next match with its place. Up: back. Up at the first: the low note, then "Notepad, 1 of n" again.
3. Ctrl+End: the last match; Down there: the low note, then the last match again. Ctrl+Home: the first. Page Down and Page Up: a page of matches.
4. While on the second match, Backspace: the field loses a letter, NVDA reads it, and after the pause the first match of the new text is said. Left and Right move in the text; the caret was never in the list.
5. Type `xyz`: "No matching programs", without the text. Down: the low note, then "No matching programs" again.
6. Type `win power`: "Windows PowerShell" among the matches; `cafe` finds a name with "Café" if one is installed.
7. Escape with text in the field: hidden at once. Bring it up again: the field is empty.
8. Tab: the focus stays in the field. A click on the list: the focus comes back to the field.
9. Ctrl+S: "Nothing to save here". Help, Keyboard shortcuts: the notice, read from its first line; Escape closes it and the focus is back in the field with its text kept.

## 3. Starting

1. `calc`, Enter: Calculator starts in front; axStart is gone.
2. `notepad`, Enter: Notepad starts in front.
3. Bring it up, empty field: the most started programs first (Notepad and Calculator now lead).
4. `powershell`, Ctrl+Shift+Enter: Windows' administrator prompt; Yes: an elevated PowerShell. Again, No at the prompt: nothing said, axStart gone.
5. `calc`, Ctrl+Shift+Enter: "Cannot start as administrator".
6. `notepad++` (or any desktop program), F8: "<name>, desktop program, <path>". `calc`, F8: "Calculator, Store app".
7. A desktop program, Ctrl+O: axFile opens on its folder with the program file selected. A Store app, Ctrl+O: "No file location for <name>".
8. F5: "Programs refreshed, n programs".
9. `calc`: axCalc is among the matches, once, whatever the Start menu lists of axKit. Down to it, F8: "axCalc, an app of axKit". Enter: axCalc starts in front; axStart is gone.
10. `axfile` (or any app of axKit), Ctrl+Shift+Enter: "Not for an app of axKit" with the refused sound; the window stays. Ctrl+O: "No file location for axFile".

## 4. The hotkey

1. Options, Hotkeys, Search programs: the notice says the key in use; the field says "Ctrl+Shift+Space".
2. Press A alone: "Use Ctrl, Alt or the Windows key with it". Press Shift+A: the same.
3. Press Ctrl+Alt+K: the field says it and NVDA reads it. Enter: "Hotkey Ctrl+Alt+K".
4. Hide; Ctrl+Alt+K brings axStart up; Ctrl+Shift+Space no longer does.
5. Options, Hotkeys, Search programs, a key another program holds (if one is known), Enter: "<key> is taken by another program"; the old key still works.
6. Options, Hotkeys, Search programs, Escape: the key in use is unchanged. Set it back to Ctrl+Shift+Space.

## 5. Sign-in and update

1. Options, General, Start with Windows is checked; sign out and in: Ctrl+Shift+Space works without starting anything, and the very first press is heard: NVDA says "axStart (axKit Tools: none) window, Search programs, edit", as at every later press (AS-4.1; the first press after a hidden start was silent until 2026-12-19). Without signing out: Session, Quit axStart, then `axKit start --hidden` from a console, and the first Ctrl+Shift+Space is heard the same. `tests/nvda-scripts/axStart-first-showing.txt` is this step with the pass's own hotkey.
2. Uncheck it, sign out and in: the hotkey does nothing until axStart is started from the Start menu. Check it again.
3. Options, General, Say the first match while typing off: typing says nothing; F8 says the match. On again.
4. An update in place from another axKit window: afterwards Ctrl+Shift+Space still works (axStart was stopped and started again hidden).
5. Session, Quit axStart: the hotkey does nothing until axStart is started again.

## 6. Add a task, and a key of a thing to come (AS-4.4, 2026-12-20)

1. In Word, with axStart hidden: Ctrl+Shift+Period brings up axTask's form Add a task alone (axTask's test plan, section 16, hears the form itself); Escape: Word has the front again. Ctrl+Shift+Slash plays a voice, "This will soon run an automation"; nothing comes up, the caret stays in Word, and NVDA says nothing of a window.
2. The voice is clear at the usual volume, and neither key brings axHelp up any more (axHelp's keys are Ctrl+Shift+Semicolon and Ctrl+Shift+Apostrophe).
3. With axStart shown: Ctrl+Shift+Slash plays its voice and the window stays as it was; Ctrl+Shift+Period brings up the form over it.
4. Options, Hotkeys, Add a task: the notice says "Ctrl+Shift+Period"; press Ctrl+Alt+K, Enter; Ctrl+Alt+K now brings up the form and Ctrl+Shift+Period does nothing. Options, Hotkeys, Add a task, Turn it off: no key brings it up. Set it back to Ctrl+Shift+Period. The same for Run an automation, with its voice.
5. A form that does not start (bundle AX-7.3e, 2026-12-21): only when Windows refuses to start axKit (a policy, an antivirus), which no script brings about: Ctrl+Shift+Period in Word plays the sound of a failure, then a Windows notification NVDA reads, "axTask did not start"; the caret stays in Word. Held by `AddTaskKeyTests` until such a moment is heard.

## 7. The selection as the words searched (AS-4.5, 2026-12-21)

Say the first match while typing on, as at first. Have Notepad open with a line "calculator and notepad".

1. In Notepad, select the word "calculator" (Ctrl+Shift+Right), Ctrl+Shift+Space: axStart comes up; NVDA says the window and "Search programs, edit" with "calculator" selected, and after the pause "Calculator, 1 of n", as for typed text; nothing else. Enter: Calculator starts.
2. Again with "calculator" selected, Ctrl+Shift+Space, then type `note`: the selected word is replaced, "Notepad, 1 of n" after the pause. Escape: Notepad has the front again with its selection unchanged, and the clipboard holds what it held before.
2a. Select "zzqqxx" in Notepad, Ctrl+Shift+Space: NVDA reads the field, then after the pause "No matching programs", without the text, as for typed text.
3. Select the whole line and the empty line after it (Shift+Down twice), Ctrl+Shift+Space: the field holds the first line, selected. A line of more than 200 characters selected: the field holds its first 200 (the launch sequence's longest, docs/axKit/framework.md FW-6.5).
4. Nothing selected in Notepad, the caret in a word, Ctrl+Shift+Space: the field is empty, as always.
5. With axStart shown and the focus in its field, Ctrl+Shift+Space hides it and takes nothing. Bring it up empty, then NVDA+N and Ctrl+Shift+Space: nothing of NVDA's menu is taken.
6. In axPass, a row selected, and in a password field of a web page with its text selected: Ctrl+Shift+Space brings axStart up with the field empty. In a console (axTerminal or Windows Terminal) with text selected: empty too.
7. Options, General, Say the first match while typing off; select "calculator" in Notepad, Ctrl+Shift+Space: NVDA reads the field with its text and nothing after it, as for typed text; F8 says "Calculator, Store app". Turn the setting on again.
8. The log (`%LOCALAPPDATA%\AxKit\logs\axStart.log`) says "A text in hand taken through UI Automation in n ms" or "No text taken in n ms", and never the word.

## The menu bar and Context (bundle AX-9.1, AX-9.11, 2026-11-11)

1. With a match selected, Alt, C: Context opens on "Start Enter"; Alt, A: one item, "No actions here yet".
