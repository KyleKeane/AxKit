# axHelp NVDA test plan

Run with NVDA before a release, after `.\run.ps1 -App help`. Every step says what NVDA should read; a step that reads
differently is a defect. The specification is `docs/axHelp/SPEC.md` (HE-n.m). Before starting: Claude Code installed and
logged in, axChatCloud's agreement given, and a running axHelp quit first (axHelp, Quit axHelp). The automated part is `tests/scripts/axHelp`, which `nvda-pass.ps1 axHelp` runs; the steps marked "(real)"
need a real reply and a real screen and are the user's by ear.

## 1. axHelp's window (HE-1, HE-2.2)

1. Start menu, axKit axHelp: NVDA says "axHelp hotkeys (axKit Tools: none) window", then "axHelp, edit, read only" and the first line
   "axHelp: your conversation with Claude, from any program." Down reads the hotkeys as set.
2. Help, Keyboard shortcuts: the keyboard shortcuts, with the two hotkeys and Enter, Ctrl+D, Ctrl+O; Escape. Escape again: the window hides.
3. Alt: the menu bar, axHelp, Options, Window, Claude, Help; Options, Conversation model: Fast (Haiku) checked.

## 2. The conversation (HE-2.1, HE-2.3, HE-2.4)

1. In Notepad, press Ctrl+Shift+Semicolon: "axHelp (axKit Tools: none) window", then "Message to Claude, edit". The first time, axChatCloud's reminder
   and Claude Code's trust question come first; answer them. `Documents\axKit\Claude` now has CLAUDE.md and
   `.claude\agents\agent.md`.
2. Type "what is the capital of France", Enter: the reply, spoken by axChatCloud's Speak replies setting (real). Alt+3:
   the reply. The status bar names the folder.
3. Alt+Tab to Notepad, Ctrl+Shift+Semicolon: the same window, the reply still there; no second window starts (Window menu,
   Open windows lists one "axHelp").
4. In the conversation, "/model": the model is Haiku (real). Options, Conversation model in axHelp's window, Balanced:
   "sonnet, from the conversation's next start ...". End the conversation (its Session, End Claude and close this
   window), Ctrl+Shift+Semicolon: the conversation continues on Sonnet (real). Set Fast again.
5. "Make a folder named Test on my desktop": Claude hands it to its agent or asks before creating it (real); answer.
6. The guides (HE-2.6). Actions, Claude's working folder in axHelp's window: axFile on the folder, whose list holds
   `documentation` and `screenshots` beside CLAUDE.md; Right into `documentation`: index.md, axKit.md and one file
   per app (axFile.md, axList.md), and axkit-version.txt. In the conversation, "in axFile, how do I select several
   files?": Claude reads the guide (a tool line names documentation and axFile.md) and answers Space (real). "what is
   axKit's phone number?": Claude says the guides do not cover it (real). Add a file `mine.md` to `documentation`,
   change a word in `axFile.md`, delete `axkit-version.txt`, press Ctrl+Shift+Semicolon: `axFile.md` is as axKit wrote
   it, `mine.md` is still there.
7. axKit Tools (HE-2.8). With every app closed to axKit Tools (axKit menu, axKit Tools, Off for all apps): in the
   conversation, "what is in my axDown window?": Claude says axDown is closed to axKit Tools and names the menu item
   (real); `/mcp` lists no axkit server unless axKit was added to Claude Code earlier. Open a file in axDown, axKit
   Tools can read this app there (Read), end the
   conversation (its Session, End Claude and close this window), Ctrl+Shift+Semicolon: no question at the start. "What
   is in my axDown window?": Claude Code's permission question for the tool, read as a list in the message
   field's place, and no notice about Claude Code in any axKit window (no tool is paired since 2026-12-02: each
   app's switches are the permission); after it, Claude says what the file holds in a sentence or two (real). "What did axDown just say?"
   and "remind me tomorrow to water the plants" (with axList open and its axKit Tools can read this app and can control this app on: "Claude added
   ..." is heard). `/mcp`: one server named axkit, also when axKit was added to Claude Code before (owed: Claude
   Code's documentation does not say what it does with the same name twice). In axFile, the working folder's
   `.claude\rules` holds `axkit-tools.md` beside `axkit-documentation.md`.

## 3. Screenshots and pictures (HE-3)

1. In Notepad with a line typed, Ctrl+Shift+Apostrophe: the conversation comes up, its field holding "Screenshot of "Untitled -
   Notepad": <path> " with the caret at the end; Ctrl+V in Notepad later pastes the same path.
2. Type "what does it say?", Enter: the reply reads the line (real).
3. In axHelp's window, Ctrl+D: the Windows file picker, "Choose a picture to put into the conversation"; type the path of
   `tests\fixtures\pictures\dialog.png`, Enter: the conversation's field holds "Picture dialog.png: <path> "; type "which
   button is the default?", Enter (real: Yes).
4. In a terminal, `axHelp <repository>\tests\fixtures\pictures\chart.png`: the conversation's field gets the chart's
   path. `axHelp <repository>\README.md`: a message box "README.md is not a picture axHelp can pass to Claude".
5. axHelp's window, Ctrl+O: axRead opens on the newest screenshot and reads its text; Alt+F4.
6. `axKit describe` in a terminal: a message that there is no folder or file at describe; the verb axHelp had before starts nothing (bundle AX-1.1a).
7. No picture of a sensitive app's window (HE-3.1a). With axPass open on a test database (never your own) and in
   front, Ctrl+Shift+Apostrophe: the refusal's sound and then a Windows notification NVDA reads, "No screenshot: a
   sensitive app's window is in the picture" (bundle AX-7.3e), which names no app; the focus stays in axPass, the
   conversation does not come up and the clipboard is unchanged. In axPass, File, Save as
   (its Windows dialog in front): the same words. Escape, then Alt+Tab to Notepad and Ctrl+Shift+Apostrophe: the picture
   of Notepad is taken, axPass lying under it. Each refusal is heard once, and nothing else is said. Not part of this
   step: a sensitive window lying over the window in front inside the picture ("No screenshot: a window of axPass is
   in the picture, ...") and a window whose app cannot be told ("No screenshot: axHelp cannot tell which app of axKit
   this window belongs to"). No way by the keyboard brings either about with axKit started as the Start menu's
   entries and the typed commands start it (axPass has no always on top, and the window in front is the top one);
   the tests alone hold them (`ScreenshotWindowTests`).
8. A picture that could not be taken (HE-3.1b), heard from another program: `tests/nvda-scripts/axHelp-screenshot-not-taken.txt`,
   run by `.\nvda-pass.ps1 axHelp`. In axDown with axHelp hidden and a file named `screenshots` in place of the
   working folder's folder of that name (the script's own home, never your own), Ctrl+Shift+Apostrophe: the sound of
   a failure, then a Windows notification NVDA reads, "The screenshot could not be taken"; no window of axKit's comes
   up, the conversation neither, and the focus stays in axDown. Owed his ear: whether the failure's sound and the
   notification sound right after Replace at once's.
9. The other failures from behind (HE-3.1a, HE-2.1a, AI help's AH-2.1; the maintainer's decision of 2026-12-21),
   each the kind's sound and then a Windows notification NVDA reads, the focus staying in the program:
   `tests/nvda-scripts/axHelp-screenshot-refused.txt` (axChatLocal in front, a sensitive app: the refused sound, "No
   screenshot: a sensitive app's window is in the picture", never the app's name) and
   `tests/nvda-scripts/axHelp-working-folder-not-made.txt` (a file named `Claude` in place of the working folder, the
   script's own home: the sound of a failure, "Claude's working folder could not be made; the log says why", from the screenshot key and
   from the conversation's key alike). A conversation that does not start ("axChatCloud did not start") needs Windows
   to refuse the program file and is held by the tests alone (`FailuresFromBehindTests`).

## 4. Quit

1. Session, Quit axHelp: the process ends (Task Manager has no `AxKit.exe help`), and the conversation ends with it,
   on view or hidden (HE-1.3, section 6).

## 5. The keys taken over (HE-4.2, 2026-11-14 and 2026-12-20)

1. With axHelp ended, set `"hotkey": "Windows+Alt+H"` and `"screenshotHotkey": "Windows+Alt+S"` in
   `%APPDATA%\AxKit\axHelp.json`, as 5.8.0 left them. Start axHelp: its text names Ctrl+Shift+Semicolon and
   Ctrl+Shift+Apostrophe; Windows+Alt+H does nothing; Ctrl+Shift+Semicolon brings the conversation up.
2. Options, Hotkey, press Ctrl+Alt+J, Enter: "Hotkey Ctrl+Alt+J". Quit axHelp and start it again: Ctrl+Alt+J still
   brings the conversation up, and Ctrl+Shift+Semicolon does not. Set it back: Options, Hotkey, Ctrl+Shift+Semicolon, Enter.
3. In an axKit window (axDown, axMedia) with axHelp running, Ctrl+Shift+Right bracket: nothing of axHelp's happens (the key is axTemplate's search, docs/axTemplate/SPEC.md TP-4.9; with axTemplate's launcher running, its launcher comes up instead).
4. In Word with axHelp running: Ctrl+Shift+Apostrophe takes the screenshot; Ctrl+Shift+Period and Ctrl+Shift+Slash bring nothing of axHelp's up (with axOpen running, each plays its voice of what it will soon do, docs/axOpen/nvda-test-plan.md section 6).
5. The keys of 2026-12-20 (HE-4.2): with axHelp ended, set `"hotkey": "Ctrl+Shift+Slash"` and `"screenshotHotkey": "Ctrl+Shift+Period"`, the defaults until then. Start axHelp: its text names Ctrl+Shift+Semicolon and Ctrl+Shift+Apostrophe, and both work; with axOpen and axTemplate's launcher running too, after a restart of all three in any order, no notice of a key taken by another program.

## 6. The conversation hides and comes back (HE-1.3, HE-2.1, HE-2.7, 2026-11-15)

The automated part is `tests/scripts/axHelp/02-hide-and-show.txt` and `tests/scripts/axChatCloud/90-stream-hidden-window.txt`;
what the foreground and NVDA do on the real desktop is by ear.

1. With the conversation open and a few words typed in its message field, Alt+F4: no question, nothing said, the
   window gone and the program you were in before in front, its keys working. Alt+Tab does not list axHelp; Window,
   Open windows in another axKit window does not either.
2. Ctrl+Shift+Semicolon: NVDA says "axHelp" and "Message to Claude, edit" with your words, at once; nothing of the
   conversation is read again, no "Ready", no chime.
3. Alt+2 into the conversation, Up a few lines. Alt+Tab away and back: the caret is on the same line.
   Ctrl+Shift+Semicolon from another program: the focus is in the message field.
4. Send "count slowly to five", Alt+F4 at once: nothing is spoken, no tick or chime while it is hidden.
   Ctrl+Shift+Semicolon a little later: "Done" is said once, the reply is in the conversation (h, Alt+3).
5. With the conversation hidden, Ctrl+Shift+Apostrophe in Notepad: the conversation comes up with the screenshot's line.
6. In the conversation, Session, End Claude and close this window: the window closes (Task Manager: its `AxKit.exe
   claude` and Claude Code are gone). Ctrl+Shift+Semicolon starts it afresh, the conversation continued.
7. With the conversation hidden, axHelp's window, Session, Quit axHelp: both processes end.
8. Ready before the first press (real, after `run.ps1` or a sign-in, axChatCloud's agreement given). As installed, the
   setting is off: after a start in the background Task Manager shows no `AxKit.exe chatcloud` until the hotkey is
   pressed. Options, Keep the conversation ready in the background: checked, "On: from axHelp's next start in the
   background ...". Quit axHelp and start it hidden again: without pressing anything, Task Manager shows `AxKit.exe
   chatcloud ... --hide-on-close --hidden`; nothing was said and the program in front kept the keyboard.
   Ctrl+Shift+Semicolon: the conversation at once, "Ready" not said again. Turn the setting off again.
9. With the setting on, in a folder Claude Code has not been trusted for (`workingFolder` in `ai-help.json` set to a
   new folder), start axHelp hidden: nothing is said. Ctrl+Shift+Semicolon: the trust question is asked now, with its chime and its list.

The steps above press the hotkey with nothing selected in the program in front (press End there first).

## 7. The selection into the message field (HE-2.10, the launch sequence, 2026-12-22)

The automated part is `tests/scripts/axHelp/04-the-selection-in-the-message.txt` and
`05-no-selection-nothing-added.txt` (a test run's `--selection` in place of a take); what is heard once the words are in
the field is `tests/nvda-scripts/axHelp-selection-in-the-message.txt`. The taking itself is by ear:

1. In axDown select a word, Ctrl+Shift+Semicolon: the conversation comes up, NVDA reads "Message to Claude, edit,
   selected <word>", then "Text added to your message from another window, not sent". Nothing is sent: the transcript
   has no new line. Type a letter: it replaces the word. Ctrl+A, Delete.
2. Select two lines in axDown, Ctrl+Shift+Semicolon: the field holds the first line alone, selected.
3. With a few words already typed in the message field, hide the conversation, select a word in axDown and press the
   hotkey: the words are kept, the selected word is on a line of its own after them, selected.
4. Quit axHelp, start it again (the conversation not open), select a word in axDown, Ctrl+Shift+Semicolon: the
   conversation starts out of sight and comes up already holding the word, selected (it never shows with the field
   empty); Task Manager's command line of `AxKit.exe chatcloud` holds no `--message` and not the word.
5. Nothing selected in axDown, Ctrl+Shift+Semicolon: the conversation as in section 6, nothing added and "Text added"
   not said. In a password field, or a console, with text selected: nothing added.
6. In the conversation itself, type a few words, Shift+Home to select them, Ctrl+Shift+Semicolon: nothing is added and
   "Text added" is not said; the words are there once, as typed.

## The menu bar and Context (bundle AX-9.1, AX-9.11, 2026-11-11)

1. Alt, then Right along the bar: Session, Actions, Navigation, Context, Options, Window, axKit, Help; Alt, A: Open the conversation first.
