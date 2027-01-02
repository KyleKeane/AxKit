# The pieces, measured: what Windows and NVDA do under each piece

For whoever builds a piece of release 6 (`plan.md`, step 4). `pieces.md` says what each piece does. This page says what
was learned about Windows, WinForms and NVDA under it, so that nothing has to be found out twice. A row here is a line of
the piece's specification: the piece obeys it, and the bench proves it.

## How to read a row

- **The fact** is what Windows, WinForms or NVDA does.
- **Found** says how it is known. "Not said" means that the source states the fact and not how it was found. "Supposed"
  and "not measured" are the source's own words. "Pass" is a run of the window scripts with NVDA listening. NVDA was
  2025.3.3 in the passes of 2026-12-15 to 2026-12-18; the later records do not all name it.
- **The piece must** follows from the fact. Where it holds a number, the number is today's.
- **The bench** says what is tried to prove it. These trials are proposals (the assistant's); only the dialog's has been run (D15 to D18).
- **Source** is a file and its line **at commit 4dc32b25**. Most of these files go with the old code. Git still has
  them: `git show 4dc32b25:src/AxKit.Forms/EditKeys.cs`. Some lines of the notes files are long; the fact is somewhere
  in that line. A source that begins with SPEC is `docs/axKit/SPEC.md` at commit 2192a4b8, and A12 to A14, H7 and the
  later halves of M4, E4, E6 and H4 are read at that commit too.

Short names in the sources: **Forms** is `src/AxKit.Forms`, **notes** is `src/AxKit.Forms/notes`, **record** is
`docs/axKit/nvda-test-record.md`, **automation** is `docs/axKit/automation.md`. Every other source is under `src`, but
for those that begin with docs.

## Lines of pieces.md that are not yet proven

These are approved. The facts below make them hard, and the bench tries them first, in this order.

1. **The dialog's text, then its first answer or field** (dialog 2; rows D7, D8, D12, D13). It was the riskiest line, and
   the trial of 2026-12-31 held it (D15): one way said both whole and in order in every run. The bench proves it again in
   the piece itself, and the maintainer hears it there.
2. **After quick arrows the row it rests on is heard** (list 6; rows L2, L3, L4).
3. **All of a wrapped line is heard after Ctrl+Up and Ctrl+Down** (read-only text 2; row T1).
4. **Left and Right never leave an open menu** (menu 3; rows MN3, MN11). The bench needs its window in front for it.
5. **A very long text stays quick** (text of several lines 6; row T10).
6. **"Not selected" is not heard** (row 7; row R3). axKit never writes it. NVDA may add it.

## Every piece

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| A1 | In a text, NVDA takes a held Enter, Backspace or Delete and sends it on as fresh presses, each with its key-up 2 to 17 ms after. The first gap was about 521 ms, the later ones 19 to 51 ms. The mark by which Windows tells a repeat is not on them. | Measured, 2026-12-15 and 2026-12-22 | Pass over the repeats and act on a new press, with no key held back for a time (the maintainer, 2026-12-19 and 2027-01-01). Today's way, judging by time (`NumberTable`, ResentKeySeconds and ResentKeyMarginMilliseconds), counts a second press within a second as held and is not kept. How else the two are told apart is for the bench; if they cannot be, the maintainer is asked. | Hold each of the three for three seconds in a text, with NVDA and without: one press. Press Enter twice quickly: two. | notes/gotchas.md:19-71; Forms/AnswerKeys.cs:29-39, 142-160 |
| A2 | In a list, on a button and in a menu, the repeat mark (bit 30 of the key message) can be relied on. The exception is the first repeat after the focus came there from a text. | Measured, 2026-12-15; the exception was found by reading the code and is not measured | Use the mark there. For a key that began in a text, see A1. | Hold Enter in a text that opens a dialog whose first piece is a button. | notes/gotchas.md:35-36, 52-59; Forms/OverlayPanel.cs:449 |
| A3 | A second key ends the first key's repeat. Neither the message nor Windows' key state nor raw input then says that a key NVDA sent on is still held. | Measured, 2026-12-22 | Where a time is measured on the bench, take it from the key message, never from the clock as it is handled, and only while that key is the message being handled: Windows gives the time of the last message taken. | Recorded streams of keys as unit tests, then real keys. | notes/gotchas.md:37-47; Forms/AnswerKeys.cs:173-178; Forms/RestingRow.cs:69-72 |
| A4 | NVDA cancels its speech at each press it sends on. No window can stop that. | Measured, 2026-12-15 | Say again, once the key is let go, what a held key cut off. | Hold Enter into a dialog and hear all of the text after letting go. | notes/gotchas.md:29-33 |
| A5 | WinForms gives a form's keys to a control in several steps. A letter handled only as the key goes down still makes a typed character, and NVDA says the letter before the outcome. | The maintainer's report; pass, 2026-12-06 | Take a command letter before the control sees it. | Each letter with NVDA's typed characters on: no letter is heard. | Forms/TranscriptView.cs:561-568; notes/console.md:30 |
| A6 | A control hidden while it has the focus lets WinForms choose the next one. | Not said | Move the focus first, then hide. | Close a dialog and a small box, and ask where the focus is. | notes/lists.md:20; Forms/AxKitList.cs:547 |
| A7 | NVDA says a focused control's changed name by itself. | Not said | Not say a new name of the focused control as well. | Change a name under the focus. | AxTerminal/CLAUDE.md:40 |
| A8 | NVDA says a control's name, its kind and its first line as one utterance. | Pass | Nothing. The bench must not expect them apart. | None of its own. | automation:904-942 |
| A9 | A character nobody sees can stand in a name or a row. | Not said | Pass every name and row through the one place that makes such characters visible. | A name with control and zero-width characters. | notes/console.md:31 |
| A10 | A control counts as not visible while its window is not shown. | Not said | Keep "this is open" as a state of its own, never read off whether a control is visible. | Open a dialog before the window is first shown. | notes/gotchas.md:9; AxDown/CLAUDE.md:35 |
| A11 | Ctrl+Escape, Alt+Escape and Ctrl+Shift+Escape are Windows' and never reach a window. Windows' Magnifier takes Ctrl+Alt with H, K, L and M. | Not said; the Magnifier heard 2026-11-01 | Use none of them, and refuse them in a user's file of keys. | A file of keys that names one. | notes/gotchas.md:12; automation:844-847 |
| A12 | A see-through control inside a window (a layered child window) works only with a manifest that names Windows 8 or later, and without it is not drawn at all. | Not said | Paint in the colours beneath instead. | None: nothing of release 6 needs one. | notes/controls.md:32 |
| A13 | axKit runs without cultures, and there .NET's `string.Normalize` gives the text back unchanged, with no error. | Not said | Fold accents for finding by a table of axKit's own. Run the tests in the same mode, or they pass and the program fails. | Find a name with an accent by the plain letter. | AxKit.Core/notes/paths-windows-lists.md:169 |
| A14 | Putting an empty text on the clipboard throws an error in .NET. | Not said | Look for an empty text first, on every way that copies. | Copy an empty text. | AxTemplate/CLAUDE.md:43 |

## Button

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| B1 | In WinForms a button's letter fires without Alt while a button has the focus. | Not said | Let a letter press only with Alt, in one place. | The plain letter on a button, in a list and in a field: nothing. With Alt: it presses. | notes/notices.md:10 |
| B2 | WinForms' own call to press a button does nothing while the button cannot take the focus (hidden, or the window not shown). | Not said | Run the action from the piece's own code, whoever asks. | Press through UI Automation and as a command, shown and not shown. | notes/gotchas.md:9 |
| B3 | A repeat of the key that opened something reaches what was opened. | Measured, 2026-12-15 | Never act on it. Wait until the keys that were down are let go. | Hold Enter and Space on a button for three seconds: one press. | notes/gotchas.md:35-36; notes/notices.md:11 |
| B4 | A focused button takes Enter itself, before the window's own default button. | Not said | Set no default button and no cancel button in WinForms' way. Enter, Ctrl+Enter and Escape are the dialog's. | Enter on a text: the bonk. On a button: that button. | notes/gotchas.md:11 |

## Row

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| R1 | Setting a row's text in WinForms takes the row out, puts it back and selects it again. Code sees it as nothing selected and then the same row. | Pass, 2026-12-19: Space gave three sounds | Tell a rewritten row from an arrival, with no sound for the rewriting. | Space on a row: one sound and the state alone. | AxFile/notes/gotchas.md:17; notes/item.md:14; record:205-209 |
| R2 | A row rewritten in place by the user's own key was not read again. | Pass, 2026-12-18 | Rewrite in place, never fill the list again, for a changed state. | Change a row's state: the new state alone. | record:307-308 |
| R3 | NVDA says a row's place ("2 of 5") by itself, and was heard to say "not selected" of a row during quick arrows. | Pass, 2026-12-16 | Write neither into the row. | Read NVDA's log for a row, slowly and with quick arrows. | record:401, 462; automation:972 |
| R4 | A list box's own way to select several parts the place from what is selected. What NVDA says of a change there is not known. | Not measured | Keep the selection as a word in the row, on a list box that selects one row. | Space and Shift with the arrows: name, state, details, in that order. | AxFile/notes/gotchas.md:17; notes/lists.md:8 |
| R5 | NVDA reads a list that draws its own rows as before, when the box still keeps the rows' texts. The rows' height must be the box's own. | Pass, 2026-12-22; heights equal for five fonts at ten sizes | Keep the texts in the box where rows are drawn. | NVDA's words beside those for a plain list box. | notes/lists.md:11; record:98 |

## List

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| L1 | At an end nothing changes, so NVDA says nothing. It drops a focus event for the row it already holds. | Pass, 2026-12-16 | Play the edge sound, then say the row in words of its own. While the key is held the sound repeats. The row is said at the press and once more as the key is let go, never at a repeat (SPEC:1316; an older line says once, at the end: the bench decides). | Up on the first row; Down held on the last. | notes/lists.md:13, 24; Forms/RestingRow.cs:174-178; record:390-392 |
| L2 | While the window is held up NVDA says rows late, the waiting keys cut them, and it drops the event of the row it rests on: silence, "selected" alone, or a wrong row for 25 to 57 ms. NVDA takes a row 26 to 41 ms after its key. | Measured, 2026-12-16 | Say the resting row itself after a key that waited more than 50 ms. | Hold the window for 300 ms and send up, down, up 30 ms apart; NVDA's last word. | notes/lists.md:9; Forms/RestingRow.cs:69-78; AxKit.Core/KeyWait.cs:13-18; record:450-469 |
| L3 | Keys that leave a row and come back within NVDA's own time (up to 59 ms seen) can leave a wrong last word, with no window held up. No cause was found in axKit's code. | Four runs of five failed, 2026-12-16; five of five passed after the mend, 2026-12-19 | Say the resting row once after a run of quick keys: two keys or more, none more than 200 ms after the one before, and 200 ms without a key. Hearing the row twice is accepted. | Down, down, up, 30 ms apart, ten times. | record:394-408; Forms/RestingRow.cs:6-18, 123-133; AxKit.Core/KeyRun.cs:14-19; automation:959-989 |
| L4 | A pause that ran out while the window was held up is not the end of a run. A row said then can be the last word, and wrong. | Pass, 2026-12-19: the row was said 7 ms before the next arrow reached the list | Count such a pause once more. | Two arrows, a hold, a third arrow. | Forms/RestingRow.cs:271-275; AxKit.Core/KeyRun.cs:48-56; record:210-213 |
| L5 | One of the list's own words, already on its way as the window is held up, can be spoken after a later one. Each more word is one more chance of a wrong last word. | Measured on a trial, one run of four, 2026-12-16 | Say no row of its own but at an end, after a key that waited and after a quick run. | The trials of L2 and L3, NVDA's last word each time. | record:409-418 |
| L6 | A quick run whose last key moved no row and has words of its own, such as Space, loses those words if the row is said after it. | Not said | End such a run without the row. | Two quick arrows and Space: "Selected" is heard. | Forms/RestingRow.cs:123-133 |
| L7 | A real Shift comes before its arrow and repeats while held. Counted as a key it made each Shift+Down a quick run, and the row was said twice. Keys sent on a hidden desktop carry no such press. | Pass, 2026-12-18 | Not count Shift, Ctrl, Alt and the Windows key in a run. | Shift+Down with real keys. | AxKit.Core/KeyRun.cs:40-46; record:356-361 |
| L8 | When a row beside the selected one comes or goes, the list box's own place for the arrows can stay behind. Up then skips a row. | Pass, 2026-12-18 | Put that place on the selected row after every change. NVDA reads nothing for it. | Put a row in and take one out above the user's row, then the arrows. | notes/lists.md:16; Forms/AxKitList.cs:156-160; record:329-333 |
| L9 | Filling a list again and selecting the row again makes NVDA read that row a second time. Putting rows in and taking them out around it does not. | Pass, 2026-12-18 | Change a list in place, without clearing it, selecting, or stopping its drawing. | A change above and one below the user's row. | notes/item.md:12; Forms/ItemForm.cs:1319, 1335; record:300-333 |
| L10 | A list box takes Left and Right as Up and Down. | Not said | Take both keys away from it. | Left and Right in a list of one level: the edge sound, no move. | notes/lists.md:24 |
| L11 | A list box has its own jump by one letter. Enter, Space, Delete, Backspace and Tab that reach it move or make Windows' ding. | Not said | Find by letters itself, and take the command keys before the box. A space starts no search. | Letters, Shift with letters, Enter, Space: no ding and no jump of the box's own. | notes/lists.md:12; AxList/CLAUDE.md:72-74; AxFile/notes/gotchas.md:5; AxCalc/CLAUDE.md:31; AxProcess/CLAUDE.md:29; AxMedia/CLAUDE.md:53 |
| L12 | WinForms can throw "Collection was modified" as a list is taken down while a screen reader reads it. | Met with NVDA, 2026-11-24 | Run the taking down again; a third failure is an error. | Close a window with a list while NVDA reads it. Hard to force. | notes/lists.md:10; Forms/AxKitList.cs:430-435 |
| L13 | NVDA read a WinForms list view with columns as a table. | Not said | Be a list box. | NVDA says "list". | notes/gotchas.md:10 |
| L14 | A list that is empty as the focus comes says nothing by itself when its first rows arrive. | Not said | Say the list's name and its first row once, cutting nothing off. (The row that said why it was empty is gone, so list 7 asks for it.) | Go to a list that is still loading, then fill it. | AxProcess/CLAUDE.md:28 |

Keys that stay quiet in a list, on purpose: Ctrl+Page Down and Ctrl+Page Up move to the end of a section and NVDA reads
the row; at the end the edge sound plays (nine places: the lists of axMCP, axWorkflow and axList, and the fields beside
the last two, which go). Escape with nothing selected, nothing running and no search does nothing (three places: axMCP,
axWorkflow, axList). Source: docs/axKit/quiet-keys.json.

## List with settings

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| LS1 | WinForms' list with checks gives a typed character to code only when its formatting is switched on. Without it a letter jumps to a row. | Not said | Switch it on, or take characters before the box. | A letter: no jump of the box's own. | Forms/ControlArea.cs:206-209; notes/console.md:31 |
| LS2 | A row can be turned on or off by a click or by UI Automation, with no key. | Not said | Take it as a change like any other. | Toggle through UI Automation. | notes/console.md:32 |
| LS3 | NVDA said nothing on Space in a WinForms check box. | Heard; the version is not said | Say "checked" or "not checked" on the user's own change, if NVDA does not. It is not known what NVDA says for a row of a list with checks. | Space on a row: the state, once. | Forms/AxKitCheckBox.cs:5-11; notes/controls.md:27 |

## Read-only text

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| T1 | Windows' own Ctrl+Up and Ctrl+Down scroll one row and leave the caret. When axKit moves the caret by the whole line, NVDA reads after these two keys by itself, and was heard to read only the first row of a wrapped line. | Pass, 2026-12-22 | Move the caret itself, and see that all of the line is heard. | A long wrapped line, each key, NVDA's words: with NVDA alone, and with axKit saying the line. | Forms/EditKeys.cs:141-148; notes/gotchas.md:72; record:115, 1287-1291 |
| T2 | NVDA reads after Ctrl+Up and Ctrl+Down, and not after Ctrl+Shift with the arrows or Ctrl with the page keys. | Not said | Say the line itself for the keys NVDA does not read. | Each of these keys. | notes/gotchas.md:72; Forms/EditKeys.cs:141-148 |
| T3 | Windows' own page keys scroll the view and keep the caret on the same row of the screen. They can leave it out of sight, never reach the first or last row, and do nothing when the text fits. | Not said | Page by itself: one screen of rows from the caret, to the start of that row; near the end the last row, then the end; the same upwards. NVDA reads the row. | Page keys in a short and in a long text, to both ends. | Forms/EditKeys.cs:67-121; notes/gotchas.md:16; notes/controls.md:11 |
| T4 | NVDA reads the caret's line in several steps after a key, and waits up to 100 ms for the caret. A change between them makes it read a wrong line. Replacing the caret's line throws the caret to the line's start. | Not said | Hold new lines back after a key (250 ms today), and keep the user's line by what it is, not by its place. | Arrows while lines arrive; NVDA's words after each. | AxChatCloud/CLAUDE.md:62; Forms/TranscriptView.cs:25-39 |
| T5 | NVDA's continuous reading (Say all) moves the caret with no key. A change to the text cuts it off. | Not said | After the caret moved by neither the user's key nor the text's own code, hold new lines back (four seconds today). | Say all while lines arrive. | Forms/TranscriptView.cs:32-39, 438; notes/console.md:30; docs/axKit/development-environment.md:190-202 |
| T6 | Putting the caret back as the focus arrives looks like such a move. | Pass, 2026-12-02 | Mark its own moves, or lines are held back after every arrival. | Go into the text as a line arrives. | Forms/TranscriptView.cs:387 |
| T7 | Down on the last row leaves the caret where it is, and NVDA reads the row again. While the row grows, each Down repeats what was heard. | Heard; the maintainer, 2026-11-25 | Put what arrives after what was heard on a new line, and put held lines in before a Down on the last row. | Down at the end while a reply arrives. | AxChatCloud/CLAUDE.md:59; Forms/TranscriptView.cs:609-612 |
| T8 | The start of a wrapped row is the same position as the end of the row above. A caret set there shows on the row above, and the next Down repeats the row. Only the caret's place on the screen tells which. | Measured, 2026-12-22, with the edit control of common controls 6; the older one differs | Set every caret through one place. Let the control's own Left, from one position further and with no modifier down, bring it there. | Page, find and jump to the start of a wrapped row, then Down. | notes/gotchas.md:15; notes/controls.md:19 |
| T9 | As the focus arrives, even that did not hold: the next Down still went from the row above. | A window script, 2026-12-22 | Settle the caret just before the next Up, Down, Home or End. | Leave the text, come back, Down. | notes/gotchas.md:15; Forms/AxKitTextBox.cs:613 |
| T10 | A wrapped edit control wraps again everything below a change: 0.7 seconds at 20,000 lines for a change near the top. Reading the whole text, or WinForms' own scroll to the caret, copies all of it: about 1 ms at 20,000 lines. | Measured | Change the text at its end, let old lines go seldom, and ask with messages that copy nothing. | Add lines and let lines go at 20,000 lines, timed. | notes/gotchas.md:14; notes/console.md:30; Forms/AxKitTextBox.cs:6 |
| T11 | Changes made by position go wrong for good after one wrong change. | Three faults, now tests | Compare the length and the caret after each change, and set the whole text only on a difference. | Mixed changes between two updates. | AxChatCloud/CLAUDE.md:63; notes/console.md:30 |
| T12 | The edit control scrolls to the caret only while it has the focus. | Not said | Scroll by rows instead, from the first row shown. | New lines while the field has the focus. | notes/gotchas.md:16; Forms/EditKeys.cs:114 |
| T13 | While drawing is switched off the caret's place is not brought up to date until the next drawing. | Measured, 2026-12-22 | Not ask where the caret is shown during such a change. Whether switching drawing off causes the blank moment (read-only text 10) is not known. | New lines with drawing off and on. | notes/gotchas.md:15 |
| T14 | The question "which row is the caret on" gives the lower row even when the caret is shown at the end of the row above. | Measured, 2026-12-22 | Not use it for that. | T8 covers it. | notes/gotchas.md:15 |
| T15 | The answer to "which character is at this point" holds the row in 16 bits, and its position is right only below 64K characters. | Not said | Count rows from the first one shown. | Page in a text of more than 65,536 rows. | Forms/EditKeys.cs:95-98 |
| T16 | WinForms selects the whole text as the focus arrives, when code set the text and nothing was selected. | The maintainer's report, 2026-12-02 | Set the selection to what it is before the focus is handled. | Add a line, Tab away and back: the caret is kept, nothing is selected. | notes/controls.md:21; Forms/AxKitTextBox.cs:53-66 |
| T17 | The edit control does not say which end of a selection is the moving one. When code sets a selection, the caret is the second position given. | Not said | Keep both ends itself while the text changes under a selection. | Select backwards, let the text change, select further. | notes/controls.md:14 |
| T18 | A read-only text box takes the colour of a disabled control unless its colours are set. | Not said | Set its colours. | Look at it in each theme. | AxRead/CLAUDE.md:29 |
| T19 | A jump letter taken for the whole window is also taken from a small box that is open over the text. | Not said | Take it only while the text has the focus. | Type h in Find. | AxRead/CLAUDE.md:30 |

Keys that stay quiet in a text, on purpose: Escape in axRead's text and details, with nothing to give up (two places).
Eight more are axHelp's text, which has no command on Tab, Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab, F6, Ctrl+F, F3 and
Shift+F3. axHelp becomes a conversation window, where these keys have a meaning, so none of the eight stays. Source:
docs/axKit/quiet-keys.json.

## Field of one line

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| F1 | WinForms selects everything once after code set the text, however the focus came. Only its own handling of Tab tells that Tab brought it. | Not said; how it sounds is owed a hearing | Select all on Tab and Shift+Tab alone. Keep the caret on a click, on coming back and after a refusal. | Tab in; click in; come back after a refusal. | Forms/AxKitForm.cs:1702; Forms/FormControls.cs:216; record:586-596 |
| F2 | When the focus is sent to a field that already has it, or a new dialog's field takes the place of the one before, NVDA says nothing. | A question went unheard; not said how | Say the field's name and what is wrong. | Send an empty needed field with the cursor in it. | Forms/OverlayPanel.cs:1050-1055 |
| F3 | NVDA reads a hidden field as "protected". | Not said | Have one switch for it, and never give its text to a log or a program. | A password, with NVDA and through UI Automation. | Forms/OverlayPanel.cs:18; Forms/WindowReading.cs:14; automation:171 |
| F4 | The edit control's cut sends itself a copy. A copy can leave the clipboard as it was: in a password field, for one. | A window script | Say "Copied" once, only when the clipboard changed, and nothing for a hidden field. | Ctrl+C, Ctrl+X and the menu, with and without a selection. | notes/controls.md:18; Forms/AxKitTextBox.cs:634, 648 |
| F5 | A paste is the control's own, and its text may be a password. | Not said | Say that it was pasted, never the text. What Windows puts into a field of one line from several lines is not measured. | Paste several lines. | Forms/AxKitForm.Notices.cs:464 |

## Text of several lines

The rows of the read-only text on the caret, the page keys and Ctrl with the arrows hold here too (T1, T2, T3, T8, T9,
T10, T17).

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| M1 | Ctrl+H, Ctrl+I, Ctrl+J and Ctrl+M reach an edit control as Backspace, Tab, a line feed and Enter. | Not said | Swallow the character of every Ctrl letter it does not mean. | Every Ctrl letter: the text is unchanged. | AxDown/CLAUDE.md:30 |
| M2 | Turning word wrap on or off makes the control anew and loses the caret. | Not said | Keep the selection and put it back. | Turn it on and off in the middle of a text. | AxDown/CLAUDE.md:31 |
| M3 | While word wrap is on, WinForms counts wrapped rows as lines. | Not said | Count lines by line breaks. | The line's number in a wrapped text. | AxDown/CLAUDE.md:32 |
| M4 | With word wrap off the control scrolls sideways by a large part of its width, with no setting. Its unit of scrolling is not the font's average width (7 against 6 in Segoe UI 9). A caret out of sight is kept near x -20000. | The maintainer, 2026-11-30 | Scroll back one character at a time, only with the focus. The unit is (w / 26 + 1) / 2 in whole numbers, w being the width of the letters a to z and A to Z together; for a font of fixed pitch it is the character's width. Past the left edge and less than a view's width from the line's start, show the line from its start, as Home does. | Type past the right edge. | notes/gotchas.md:73; notes/controls.md:14; SPEC:1357 |
| M5 | A held Backspace that is refused was refused aloud at every repeat (A1). | Pass, 2026-12-21; measured 2026-12-22 | Say a refusal at the press alone. | Hold Backspace in navigation mode. | record:143; notes/controls.md:22 |
| M6 | A character that a program types comes with no key of its own. Paste, cut, clear and undo can come as messages with no key. | Not said | Guard navigation mode at the messages, not only at the keys. | Send a character, a paste and a cut in navigation mode. | Forms/AxKitForm.KeyTest.cs:274; notes/controls.md:22 |
| M7 | NVDA says a field of several lines whose text is selected as "edit multi line selected" and the text. | Pass | Nothing. It says when a selected text is heard by itself. | Come to such a field with its text selected. | record:67 |
| M8 | An edit control takes 32,767 characters unless told otherwise. | Not said | Lift that limit. How quick a very long text stays is measured (T10). | Type and paste at 20,000 lines, timed. | Forms/AxKitTextBox.cs:6 |

Keys that stay quiet in an editor's text, on purpose: Tab and Shift+Tab type a tab, which NVDA reads, and Escape has
nothing to give up (six places, in axDown and axJSON, which axEdit replaces). Source: docs/axKit/quiet-keys.json.

## Menu

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| MN1 | WinForms passes over a disabled item when the arrows move. A submenu with only such an item opens with nothing to read. | Not said | Use no disabled item. An unavailable command is an ordinary item that carries the word and refuses when chosen. An empty submenu has one item that says so. | An unavailable item and an empty submenu. | notes/menus-and-windows.md:11; Forms/RecentMenu.cs:5-8, 45-49; Forms/AxKitForm.cs:551 |
| MN2 | A menu bar of one row leaves out the menus that do not fit. Neither Alt with a letter nor the arrows reach them. | The maintainer, 2026-12-16 | Wrap the bar into rows. | A narrow window and a large font: every menu. | notes/menus-and-windows.md:17; Forms/AxKitForm.cs:515-520 |
| MN3 | A drop-down of the bar that code made loses its owner as it closes. Left and Right then open the menus beside it. | Not said | Use the drop-down WinForms makes. | Open, Escape, then Left and Right. | AxFile/notes/gotchas.md:16; AxFile/FileForm.cs:146 |
| MN4 | A WinForms context menu opened in a form's field was heard in none of three passes. Windows' own menu there was read at once. | Pass, 2026-11-24 | Show Context as the bar's own menu or as Windows' own. | Shift+F10 in a field, the first and the second time. | Forms/NativeMenu.cs:5-12; Forms/AxKitForm.cs:1092-1106, 1160; notes/controls.md:16 |
| MN5 | Windows' own menu opens with no item selected, and NVDA reads nothing until an arrow. | Not said | Send it a Down before it opens, with the window in front. | Open it and hear the first item. | AxFile/notes/gotchas.md:12; Forms/NativeMenu.cs:47-50 |
| MN6 | F10 is the menu key, and Shift changes a letter. A menu opened while the keys that asked are down closes as they are let go, or only beeps. | Pass, 2026-11-24 | Open once those keys are up (looked at every 20 ms, three seconds at most). | Context by each of its keys. | Forms/AxKitForm.cs:1092-1106, 1151, 1812 |
| MN7 | While the bar has the keyboard, WinForms also passes its keys to the window. | Not said | Run no command of the window for them. | Right on the bar over a list. | Forms/AxKitForm.cs:1823 |
| MN8 | An item's action runs after the menu closed, and the focus is not yet back. | Not said | Run what needs the focus a moment later, in its turn. | A command that opens a small box. | AxFile/notes/gotchas.md:12-13 |
| MN9 | A submenu filled only as it opens is empty or old for whatever reads it without opening it, such as the list of commands. | Not said | Take its rows from the table of commands. | F1's list beside the open menu. | notes/notices.md:25 |
| MN10 | Letting go of Alt after Alt with an arrow can open the bar. | Pass, 2026-12-18: held | Swallow that Alt. | Alt+Down, let go: no menu's name. | record:310-311 |
| MN11 | The keys of an open drop-down go to it and never to the window. Only a filter on the thread's messages sees them first. | The maintainer's report, 2026-11-24 | Stop Left and Right there, and take the window's keys such as F9 there. | Left, Right and F9 in an open menu. The window must be in front: a hidden desktop has no menu mode. | Forms/AxKitForm.cs:1567-1573; AxFile/notes/gotchas.md:13, 16 |

## Status bar

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| S1 | A part of the bar that does not fit is not drawn and is missing for NVDA. So is a stretching part that does not fit. | Not said | Give parts a fixed width when they do not all fit, and shorten the least needed first. | A long text in a narrow window. | notes/gotchas.md:13; Forms/StatusLayout.cs:3-20 |
| S2 | A name given to a part takes the place of its text for NVDA. | Not said | Give the parts no name. | NVDA's key for the status bar. | Forms/StatusLayout.cs:15 |
| S3 | In NVDA's laptop layout NVDA+End is the end of the line, and says "blank" over a full bar. | The maintainer, 2026-11-15 | Say the bar itself on F9. | F9 in both layouts. | Forms/BundleKeys.cs:42-46; Forms/AxKitForm.cs:1317-1322 |
| S4 | NVDA looks for the bar at the lowest left point of the window, which in WinForms lies in the unseen border. | Not said | Give the window's own area as its rectangle. | NVDA's key for the status bar, in both layouts. | notes/controls.md:31 |

## Dialog

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| D1 | A key that is down as a dialog opens acts in it. A key let go in another program is never told to this one. | Not said | Wait until those keys are let go, Escape too, and no longer than a second. | Open with a held Enter; Alt+Tab away with a key down. | notes/notices.md:11; Forms/OverlayPanel.cs:307 |
| D2 | The key-ups NVDA sends between repeats look like the key let go. A held Enter closed a dialog, and Escape pressed while Enter was held closed a form 291 ms after it opened. | Pass, 2026-12-15 and 2026-12-22 | Believe a key-up only after the repeat time without another press. Which key-up let Enter go was not measured. | A held Enter that opens a form, and Escape meanwhile, with NVDA. | notes/gotchas.md:32-71; record:104, 122-123, 527-531 |
| D3 | Letters typed a sixth of a second after a form opened were lost once. The cause was not found. | Seen once | Nothing is known. | Type at once after opening, and count the letters. | record:820-828 |
| D4 | A list whose answers are made anew while the user is on one can start elsewhere, and Enter then gives another answer. | Not said | Keep the answer by what it is. | Change a question under the cursor. | AxChatCloud/CLAUDE.md:60 |
| D5 | NVDA says a control's name again only for a new control. Two questions in the same list are not heard as two. | Not said | Give each question a control NVDA has not read, or say the text itself. | Two equal questions in a row. | Forms/ControlArea.cs:8; AxChatCloud/MainForm.Stream.cs:1747 |
| D6 | NVDA read a quote mark before a question as "greater". | Recorded speech, 2026-10-23 | Take marks out of what is spoken. | A question with marks in it. | AxChatCloud/MainForm.Area.cs:535 |
| D7 | With the cursor in a wrapped text, NVDA reads one row, the first. | Pass, 2026-12-21 and 22 | Say the whole text itself, as it opens and on F7. | A long text in a narrow window. | record:116, 148 |
| D8 | A level said 35 ms after a question took the focus made NVDA cut the question off. | Pass, 2026-12-21 | Let nothing else be said while a dialog opens. | A line from behind as a dialog opens. | record:142; Forms/ItemForm.cs:1173 |
| D9 | NVDA tells of a progress bar by its own settings. | Not said | Use Windows' own bar. Say the percent itself only when a covered one comes back. | Long work, with each of NVDA's settings. | notes/notices.md:14; Forms/AxKitForm.Notices.cs:344 |
| D10 | A dialog of progress can be covered by another. An Enter pressed twice on the one above reaches the one below. | Not said | Keep its value, and take no key at once as it comes back. | An alert over running work. | notes/notices.md:14 |
| D11 | A Windows dialog that closes activates the window and may leave the focus elsewhere. Words said as it closes were lost under NVDA's reading of the window. | Heard, 2026-11-11 | Put the focus back, and say the outcome after the window was read. | Choose a folder, then hear the outcome. | notes/window-base.md:26; AxList/TaskForm.Projects.cs:189-192 |
| D12 | A window does not decide whether NVDA says the focus or the window's words first. In a window that had just started, NVDA read the field before words raised 3 ms earlier. In one that had spoken before, it did not. | Pass | Prove the order, in a new window and in an old one. | A short and a long text, each in both. | record:68 |
| D13 | The sources disagree on whether the focus cuts words off ("Where the sources disagree", 1 and 2). | See there | As D12. | As D12, and a key pressed meanwhile stops both. | Forms/AxKitForm.Notices.cs:715; automation:854-857 |
| D14 | "Attention" comes after NVDA has read a dialog shown as the window starts. | Pass | Not count on a word before the text there. | A dialog at a window's start. | record:146 |
| D15 | Of twenty ways tried, one was played in full and was without fault (its twin with no wait was played 8 times, also without fault): the focus goes to the first answer or field, and 100 ms later one notification, the most recent alone kept, says the text and then that answer or field in axKit's words. Text and answer whole, in order, nothing twice: 60 of 60 openings where nothing was pressed meanwhile or the key came after 600 ms, short and long texts, information, questions and forms, in an old and a new window, by a key and by F6. In a second run of 22, listened to with a pause of 1.5 seconds as the end, the sound was as long as the words each time; four were texts of about 30 seconds heard to their end. | Trial with NVDA, 2026-12-31 | Open so, in every kind of dialog. | The same cases, in the piece. | The trial: `axkit-management\.process\dialog-trial` |
| D16 | The other ways: the text in the first piece's name or its group's, or a notification with the focus 150 ms after it, keeps the order but says an information's text twice. Today's way, a description, the role of a dialog and an alert never gave text and answer whole and in order; a notification or live region with the focus at once did so only for questions. | The same trial | Use none of them. | None. | The same |
| D17 | A key pressed 150 ms after a dialog opens always acted on the right piece, and stopped the reading. The text is then not said again. After 600 ms the text had been handed to NVDA whole. | The same trial | Let the key win. F7 says the text again. | Tab at once after opening, then F7. | The same |
| D18 | While the Enter that opened a dialog is still held, nothing of it is heard (A4). Said again once the key was let go, it was heard whole and in order, 6 of 6. | The same trial | Say it again when the key is let go. | Hold Enter into each kind of dialog. | The same |
| D19 | NVDA names the kind of each control as the focus lands on it. A form drawn inside the window is no dialog of Windows, so NVDA never says that it opened. | Not said | Say that it opened by the dialog's own sound and words. | The sound and the title as a form opens. | SPEC:4476 |

## Small box

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| SB1 | A text box selects all as the focus comes, unless a selection was set first. | Not said | Set the selection first; for a file the name before its ending. | Rename: what is selected, and what is said. | notes/lists.md:19; notes/item.md:14 |
| SB2 | See A6. | Not said | Give the focus back to the list or text before the box is hidden. | Escape, and leaving the box. | notes/lists.md:20 |
| SB3 | Enter in a box was refused once, 815 ms after it opened. Not seen again; the cause is not known. | One run, 2026-12-19 | Nothing is known. | Type quickly and press Enter after opening. | record:215-217 |

## Queue

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| Q1 | A question that comes under the user's keys can take an Enter meant for something else. Today a second counted from when the focus reaches it holds it shut. | The maintainer's decision: Enter twice, and no first second (security record SR-38) | Nothing is charged as a question comes under the keys, so that an Enter meant for something else answers nothing. | Enter pressed once at each arrival answers nothing; also with a held Enter. | notes/console.md:32; Forms/ControlArea.cs:8 |
| Q2 | What a window gave NVDA before, a long reply for one, runs into the question. Only words that interrupt cut it. NVDA cannot be asked what it is still reading. | Not said | Cut off what is left as the user goes to a question. | A question after a long spoken reply. | AxChatCloud/CLAUDE.md:64; AxChatCloud/MainForm.Area.cs:200 |
| Q3 | NVDA can read a waiting question by its own keys or by the mouse, if the question stands in the window with a name. | The maintainer, 2026-12-23 | Have no named control for a question that only waits. | NVDA's object navigation over a window where one waits. | Forms/ControlArea.cs:525-532 |
| Q4 | Every key cuts NVDA's speech, so words said while the user types are lost. | Not said | Let the sound be enough alone. The one line may be lost while the user types. | An arrival while typing. | Forms/Sounds.cs:286 |
| Q5 | NVDA says nothing from a window that is not in front (E3). | Pass, 2026-11-24 and 25 | Say the line as the window comes to the front, once. | An arrival in a window behind, then bring it to the front. | Forms/Announcer.cs:43; Forms/ConversationForm.cs:349; AxTerminal/TerminalForm.Screen.cs:337 |

## Field with a list under it

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| FL1 | With the cursor in the field NVDA says nothing of the list. | 2026-12-20 | Say every row moved to, and the best match after a pause (300 ms today), also when the field was emptied. | Type; Backspace to nothing; open. | notes/notices.md:33; Forms/RestingRow.cs:6 |
| FL2 | Words that wait for the pause can come over what the chosen command opened. | Not said | Drop them once the list is gone. | Enter within 300 ms of a letter. | notes/notices.md:35 |
| FL3 | A key can be handled after a letter typed later, and what it looked up is then old. | Measured, 2026-12-21 | Look up again in the text as it is now. | A letter and Down in one burst. | AxFile/FileForm.Completion.cs:256-262 |
| FL4 | A click gives the focus to the list. | Not said | Be no Tab stop, and give the focus back to the field. | Click a row. | notes/lists.md:21; Forms/HotkeyForm.cs:172 |

## Terminal's screen

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| TS1 | Windows' `edit` takes no key for about four seconds while the colours it asks for are not told. On the shell's own screen the same answers would be taken as typed. | Stated | Answer only while a program has the whole screen. | Start `edit`. | AxTerminal/CLAUDE.md:40 |
| TS2 | NVDA says a changed name (A7), so a name that holds the way the keys go is heard twice. | Not said | Keep that out of the name. | Ctrl+Space. | AxTerminal/CLAUDE.md:40 |
| TS3 | A drawing after a program has left the whole screen, and a cleared screen, put new text on old rows. | Recordings | Let the old rows go first, and keep no row's number from one drawing to the next. | Play the recordings. | AxTerminal.Core/CLAUDE.md:33, 34, 38 |
| TS4 | Rows that change under a selection lose the reader's place. | Not said | Keep both ends by row and column. | Select, and let the screen change. | AxTerminal/CLAUDE.md:41; AxTerminal.Core/CLAUDE.md:37 |
| TS5 | A key sent at once after Escape is read by Windows' console as one key with Alt. | Not said | Leave time between them. | Escape and a letter, quickly. | docs/axTerminal/SPEC.md:587 |
| TS6 | NVDA says the names of the characters that draw boxes. | Not said | Nothing is changed for it: they are kept, as today. | Read a framed row. | docs/axTerminal/SPEC.md:506 |
| TS7 | NVDA reads the line of the caret after an arrow. Whether it waits long enough for the program to move its cursor is not known. | Owed a hearing | Prove it. | Arrows in `edit`. | record:1699-1701 |
| TS8 | With a screen reader running, PowerShell works without its own line editing and ends a block of several lines only at an empty line. | Stated | Nothing here: the shell's own place sends one more Enter. | A recording. | AxTerminal.Core/CLAUDE.md:31; AxTerminal/TerminalForm.Input.cs:102 |

## The four windows

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| W1 | Windows activates a window as it shows, and WinForms then gives the focus to the first piece in the order of Tab. NVDA reads that one first. | The maintainer, 2026-12-21 | Set where the focus starts before the window is first shown. | Open each window: the first words. | Forms/ItemForm.cs:650; notes/item.md:14; AxList/TaskForm.QuickAdd.cs:74; AxTemplate/BrowserForm.cs:159 |
| W2 | Navigator: a level said over an open question cuts the question off. | Pass, 2026-12-21 | Say the level when the list has the focus again. | Go into a level that asks first. | Forms/ItemForm.cs:1173; record:142 |
| W3 | Navigator: after a change of level NVDA reads only the new row, which does not say where the user is. | Not said | Say the level, the count and the row, cutting NVDA's reading. | Right and Left between levels. | AxFile/FileForm.Browse.cs:288 |
| W4 | Navigator: a sound for a row, played as the window comes up, is heard far from the row's name. | The maintainer, 2026-12-22 | Play no row's sound as the window opens. | Open on a marked row. | AxFile/FileForm.Browse.cs:242; AxFile/FileForm.cs:217-220 |
| W5 | Navigator: a level read from the disk can arrive after the user has moved on. | Not said | Change the level only once it is read, and drop one that comes too late. | Right, and at once another key, on a slow folder. | AxFile/notes/gotchas.md:6; AxProcess/CLAUDE.md:31 |
| W6 | Conversation: NVDA hears a window's words through a control. | Not said | Raise them on the text or on the piece with the focus. | Words while the field has the focus. | Forms/ConversationForm.cs:297; AxTerminal/TerminalForm.Screen.cs:323 |
| W7 | Conversation: NVDA reads a field's name before its text each time the focus comes. Words said at the opening may be cut. | Heard once in a pass, 2026-11-22 | Put a caution that must be heard into the name. | A field another program filled. | AxTerminal/TerminalForm.cs:85 |
| W8 | Conversation: while the user reads at the end with the arrows, a line that arrives is heard twice, from NVDA and from the window. | Pass, 2026-12-20 | Not decided: the maintainer's to say. | Down at the end while lines arrive. | record:179 |
| W9 | Editor: a line's number that interrupts cuts NVDA's reading of the line. | Not said | Say it after what NVDA says, once for a run of keys. | Down held, with line numbers on. | Forms/TextEditorForm.cs:1061-1065 |
| W10 | Editor: a change made through the selection is to be heard as the window's words alone. | Not heard yet | Make its changes through the selection. | A command that changes the text. | Forms/TextEditorForm.cs:673; record:1283-1285 |
| W11 | Hotkey window: hiding it does not give the keyboard back. Windows makes another hidden window of the same program active, and typing goes nowhere. | Not said | Remember the window that was in front and give it the front while still having it; also when made active while hidden. | Escape, then type in the program. | AxOpen/CLAUDE.md:42; Forms/HotkeyForm.cs:1068-1078 |
| W12 | Hotkey window: when NVDA's own menu or settings come to the front, the user has not gone to another program. | Not said | Not hide for them. | NVDA+N over the window. | Forms/HotkeyForm.cs:1080-1090 |
| W13 | Hotkey window: made "always on top" as it is created, it becomes active while hidden, and its first showing is silent. | Pass, 2026-12-19 | Set that last, never as the window is made. | The first press after a hidden start. | notes/hotkey.md:14; AxOpen/CLAUDE.md:43; Forms/HotkeyForm.cs:160 |
| W14 | Hotkey window: NVDA takes a focus only in the window in front, or in one always on top, and drops it for good otherwise. | NVDA's own code; heard one time in three before, eight of eight after | In this order: put on top without activating, show without activating, take the front. | The first showing, eight times. | notes/hotkey.md:14; Forms/HotkeyForm.cs:896-916; record:200-204 |
| W15 | Hotkey window: once, under load, it showed and the keyboard stayed with the program behind. | The maintainer's report, 2026-12-15; not measured | Ask for the front once more, a quarter of a second later. | Show it on a busy computer. | Forms/HotkeyForm.cs:990-1017 |
| W16 | Hotkey window: one that stays on top lies over the program the user goes to, and is in pictures of it. | Stated | Be on top only as its key shows it. | Leave it open and go elsewhere. | notes/hotkey.md:14 |

## Window base

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| WB1 | NVDA says a window's title as it opens only if the window has the role of a window. Without it, it is a pane with no name. | Not said | Give it that role. | Open a window. | AxDown/CLAUDE.md:34; Forms/AxKitForm.cs:66 |
| WB2 | NVDA reads the title at once after a switch of windows. | Not said | Set a changed title first of all, in the window's own thread. | Switch to a window whose title has just changed. | notes/window-base.md:11; Forms/AxKitForm.cs:262, 1425-1428 |
| WB3 | An Alt still held as a window becomes active opens its menu bar when it is let go: Alt+F4 in another window, for one. | Not said | Swallow that Alt (for 1.5 seconds). Today Alt and F10 also do nothing while a dialog shows. | Alt+F4 in another window; Alt in a dialog. | notes/window-base.md:14; notes/gotchas.md:11 |
| WB4 | WinForms catches an error as it makes a window and opens the window all the same. | Not said | First of all leave the window out of pictures of the screen, before anything that can fail. | Read the code; force a refusal. | Forms/AxKitForm.cs:1176-1190 |
| WB5 | A font let go while a control still uses it fails at the next drawing. Windows' standard font is a new object at each asking. | Not said | Let a font go only when every control has the next one. | Change the text size with a dialog and a small box open. | notes/window-base.md:49 |
| WB6 | While a dialog of Windows is open, messages do not pass the app's own filters. | Not said | Take what follows it as not started by the user's key. | Save as, then a question. | notes/window-base.md:26 |
| WB7 | NVDA, Windows and other programs can take a key before the window. | Heard, 2026-11-01 | Offer the test of a key, which says what reached the window. | Test a key. | automation:844-847; Forms/AxKitForm.KeyTest.cs:8-12 |
| WB8 | A window that hides or gives the front away at once loses its last words. "Copied", said as a window hid, was never heard. Add a task's words were lost four times of four, and heard once the front was given away after them. | Pass, 2026-12-24 | Say the outcome, wait for the words' time, then go. | Each action that closes or hides a window. | record:28-37; AxList/TaskForm.QuickAdd.cs:227-231; AxClipboard/ClipForm.cs:358; AxTemplate/LauncherForm.cs:1012 |
| WB9 | A second start that hands over waits until the first has answered. The first cannot come to the front unless the second allows it, and NVDA then does not read what is new. | Not said | Answer first and do the work after. The second start gives its right to the front away. | Open a second file from Explorer. | Forms/AppMessage.cs:16-27; AxMedia/CLAUDE.md:56; AxRead/CLAUDE.md:31 |
| WB10 | A search for a window by its exact title misses one whose title changes. Windows keeps its windows in the order they were last used, so a list of axKit's open windows needs no order stored (SPEC:4953). Hidden windows are in no list of windows, and a copy may run that has no window yet. | Not said | Find it among all windows of the same program file, and give each window a title of its own. | A second start while the first is hidden, and while it still starts. | notes/menus-and-windows.md:10; AxOpen/CLAUDE.md:41; AxHelp/CLAUDE.md:30, 34 |
| WB11 | A form that was never shown has no controls yet. WinForms shows a maximised window with a call that activates it. | Not said | Not ask such a form for its controls, nor show a window that way when it is to stay behind. | Start hidden with a maximised place. | AxChatCloud/notes/put-away.md:12 |
| WB12 | A form cannot have a method named FindForm or Move: they hide WinForms' own. | The compiler | Not use the names. | The build. | notes/gotchas.md:8; AxOpen/CLAUDE.md:44 |
| WB13 | Now and then a key did nothing. Windows had taken it, and the window's messages never held it. Whether NVDA or Windows lost it is not known. | Seen, 2026-12-19 and 20 | Nothing is known. | Count the keys sent and the keys received. | record:177, 224-246; automation:1016-1029 |
| WB14 | Windows calls a window "not responding" after about five seconds without an answer. | Stated | Wait for nothing in the window's thread. | A slow disk under each action. | automation:1002-1003 |
| WB15 | `SetWindowDisplayAffinity` leaves a window out of pictures of the screen by one value; Windows before version 2004 takes that value as the older one, which blackens the window. A handle made afresh loses the setting. | Not said | Ask with the newer value as the handle is made, before anything else, and again for each new handle. Ask for the older value by name only where the newer is refused. Where both are refused the window opens as it is and says so once. | Take a picture of a protected window, also after a change that makes its handle anew. | SPEC:2904, 2913, 4856 |
| WB16 | The hand-over from a second start is `WM_COPYDATA`, sent with `SendMessageTimeout`, with `AllowSetForegroundWindow` before it. Both have been stable. | Stated | Use them (see WB9). | As WB9. | SPEC:4865 |

## Hotkey service

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| H1 | Keys tied to the app's own window came about two seconds after a hidden start, and a press before was lost. | The maintainer, 2026-12-20 | Take the keys first, before any window, and keep a press until it can be answered. | Press at once after a start. | notes/hotkey.md:6 |
| H2 | A key held by a window that only receives messages arrives while a dialog of Windows is open too. A key held by the thread does not. | Not said | Hold the keys with such a window. | The key while a picker is open. | notes/hotkey.md:6 |
| H3 | WinForms can make a window's handle anew while the window lives. | Not said | Hold the keys through that, until the end. | A change that makes the window anew, then the key. | notes/hotkey.md:6 |
| H4 | A key that reads the selection or a picture of the program in front finds axKit's own window there if that shows first. | Stated | Read first, then show. A picture of a window is a picture of that part of the screen, so whatever lies over it is in it: look at every window above it, not at the one in front alone. | The key over a selection. | AxHelp/CLAUDE.md:31; docs/axKit/framework.md, FW-6.5 |
| H5 | Windows refuses keys sent into a program run as administrator, and gives no error. | Not said | Say in the guide that Ctrl+V is then the user's own. It cannot be noticed. | Paste into such a program, by hand. | AxClipboard/CLAUDE.md:46; notes/hotkey.md:33 |
| H6 | A modifier that is down joins every key sent: Left becomes Ctrl+Left. | Not said | Send keys only when Ctrl, Shift, Alt and the Windows key are up. | Put a text in with the keys held. | AxTemplate/CLAUDE.md:43 |
| H7 | No program says that it has taken a paste. The one proof is a mark in the pasted text, found before the caret through UI Automation. | Not said | Give the clipboard back only once the paste is in: looked at every 50 ms, three seconds at most. Where the field cannot be read only time is left: today 300 ms before the caret moves and 600 ms more before the clipboard is given back. Given back too early, the old text is pasted. | Put a text in where the field can be read and where it cannot. | AxTemplate/CLAUDE.md:43 |
| H8 | `RegisterHotKey` gives a key from any program, held by a window that only takes messages (H2). It has been stable. | Stated | Use it. | As H1 and H2. | SPEC:4868 |

## Event door and speech

| Id | The fact | Found | The piece must | The bench | Source |
| --- | --- | --- | --- | --- | --- |
| E1 | NVDA drops an announcement that reaches it while the one before still waits. | Pass, 2026-11-01 | Join words that do not interrupt when they come within 300 ms. Words that interrupt take along what waited. Never count on two in a row. | Bursts of words. | Forms/AxKitForm.Notices.cs:734; notes/window-base.md:31; notes/gotchas.md:18; AxTerminal/TerminalForm.Model.cs:82 |
| E2 | An announcement is UI Automation's notification (Windows 10 version 1709 and later), which NVDA has read since 2018 and which has no second way beside a screen reader (SPEC:4899). It needs a control that exists. "Most recent" cuts off what NVDA is to say; "all" waits behind it. | Not said | Choose one of the two for each kind of event. | Words before the window exists, and during a reading. | Forms/Announcer.cs:5; notes/controls.md:25 |
| E3 | NVDA says nothing from a window that is not in front. Its own reading of a window that has just come to the front cuts off what is said at that moment. | Pass, 2026-11-24 and 25: waits of 500, 400 and 2000 ms were too short | Keep the words. Say them once the window has been in front for one second and the focus has stood still for 0.7, three seconds at most. | Open a window behind another, then bring it to the front. | Forms/AxKitForm.Notices.cs:707-725; automation:833-842 |
| E4 | NVDA reads a notification of Windows without the focus moving, and Windows' own sound can be left out. The notification stays in Windows' centre until the user clears it. | The maintainer's ear, 2026-12-21 | Never from the hidden window itself, which is silent in release 6: axInbox tells of it, with the sound, the app and the kind (the maintainer, 2027-01-01). NVDA drops what a program not in front says, so axInbox uses such a notification for its line until the bench shows another way (the assistant's). It is the balloon of the notification area (`Shell_NotifyIconW`), which needs no package identity, as a toast does, and is shown only from the desktop in front. Its icon stays until the window ends, since taking it away takes the notification out of Windows' centre. When Explorer starts again the icon is gone and the next notification fails: add it again and send once more. Where none can be shown, the sound alone is left. | A failure in a hidden window, on the real desktop: axInbox's line is heard. | Forms/BackgroundNotice.cs:6-22; notes/controls.md:26; SPEC:4377, 4890 |
| E5 | A second notification of the same icon is not heard while the first is on the screen. Two mends did not hold; with ten seconds between them it was heard. | Pass, 2026-12-24 | Not count on two in a row. | Two failures three seconds apart, and ten. | record:26, 87 |
| E6 | Windows' simple call for a sound opens the device each time and stutters when called quickly. One way of calling it silenced the sounds for good. | Reports of 1.1.0 and 1.2.1 | Keep the device open, prepare each sound once, and use a device of its own for whatever must not cut another. The calls are `waveOut`, old and kept by Windows, each sound a buffer queued behind the one playing; WASAPI is the way out if they ever go (SPEC:4872). A sound's data and its header stay pinned for the life of the program, since Windows reads and writes them after the call returned. The flags of a loop are set only after the header was prepared. A sound still queued is dropped and not queued again, so that quick clicks never pile up. | Quick clicks with a chime and the working music. | notes/gotchas.md:17; notes/sounds.md:5, 6 |
| E7 | Two sounds of one moment cut each other or stand in a line. | Pass, 2026-12-19 | Play one sound for a key. | Land on a marked row; open a dialog. | Forms/Sounds.cs:632-651; notes/sounds.md:5, 10; notes/controls.md:8 |
| E8 | The focus can pass through several pieces in one step. | Not said | Decide on a landing's sound when the thread is free: the last piece counts, and nothing plays if that key played another sound. | Tab; a dialog that opens. | notes/controls.md:8 |
| E9 | A sound plays at once while its words may wait to be joined. | Pass, 2026-12-18 | Promise no order between the two but where a line here says so. | A refusal just after an opening. | automation:853-854; record:372 |
| E10 | A single low note was lost under the speech after it. Clicks of 12 ms were lost too; 22 ms at twice the loudness were heard. | The maintainer's ear | Prove each landing sound between spoken rows, never in silence. The read-only text's sound is one low note. | Each sound of `pieces.md` while NVDA speaks. | Forms/Sounds.cs:300-304, 335-343; notes/sounds.md:5 |
| E11 | A sound is told from the speech only if it ends before NVDA speaks. | The maintainer's ear | Play it on the key, before the piece moves. | Each sound with its row. | Forms/Sounds.cs:306, 319; Forms/AxKitForm.Theme.cs:252-255 |
| E12 | Making a long sound takes 13 to 30 ms a chord. | Stated | Make it outside the window's thread. A start makes the opening sound alone, never every sound first (the working music alone is 14 seconds), and its log says the milliseconds from the start to the sound (SPEC:4570). | Time it. | notes/sounds.md:6 |

## Where the sources disagree

The bench decides each. Until then nothing rests on either side.

1. **Does the focus cut words off?** One source says that a change of the focus alone does not cut NVDA off
   (AxChatCloud/MainForm.Area.cs:150). Another says that words raised before NVDA has read the new focus are cut by that
   reading (Forms/AxKitForm.Notices.cs:715), and a question was cut by a level said 35 ms after it (record:142).
   For a dialog it no longer matters: the one notification comes after the focus and takes the place of its reading (D15).
2. **Which is heard first, words raised just before the focus moves, or the piece?** The words
   (AxChatCloud/MainForm.Area.cs:236); the piece (record:68, automation:854-857).
3. **Is the first item of a menu shown on its own read?** Yes, with a Down sent first (Forms/NativeMenu.cs:5-12); not at
   its first opening, however it was shown (Forms/AxKitForm.cs:1092-1106).
4. **How many announcements of a burst does NVDA say?** The first few (notes/gotchas.md:18); not even the second
   (AxTerminal/TerminalForm.Model.cs:82, automation:838).
5. **Does the repeat mark tell a held key?** One rule relies on it everywhere (Forms/ControlArea.cs:8). In a text with
   NVDA it is not there (A1).
6. **Is a row said twice?** NVDA drops a second focus event for the same row (Forms/RestingRow.cs:6). It does not drop
   the list's own words, so a row said by both is heard twice (record:334).

## What the bench itself must know

- A hidden desktop has no window in front, no menu mode, no pasting into another program and no real press of Shift
  before a chord. NVDA is not there. Lines that rest on these are proven only with the bench's window in front and real
  keys: held keys, quick arrows, menus, the hotkey window. (AxFile/notes/gotchas.md:16; AxTemplate/CLAUDE.md:42;
  record:361; automation:241-257)
- There, Windows keeps only Enter and Escape down when a program says a key is down. (automation:252-254)
- Arrows and the keys beside them must be sent as those keys with their scan codes. Otherwise they are the number pad's,
  which NVDA keeps for itself. One of two keys sent in the same instant is lost now and then. (automation:831-832,
  849-852)
- NVDA refuses to be started from the assistant's process. (automation:717)
- An error in code run on a hidden desktop opens a box nobody sees, and looks like a standstill. (notes/gotchas.md:10)

## What binds no piece

These lessons are kept where the thing they are about is kept, and are not repeated here: the clipboard, the shell and
its files, Windows' media player, processes and services, the model server, Claude Code, the shells, KeePassXC's tool, the
servers of axMCP, text encodings and the installer. Each goes with the one place that speaks to that program or that part
of Windows (`CLAUDE.md`, rule 12). Until that place is built anew, they are in the notes beside today's code.
