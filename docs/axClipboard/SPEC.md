# axClipboard — Specification

axClipboard is an app of the axKit bundle (`docs/axKit/SPEC.md`): a clipboard history behind a hotkey, for a blind developer
who uses the NVDA screen reader. It runs as axOpen does, a background process with one hidden window,
and that window is the bundle's `HotkeyForm`, shared with axOpen. The document is kept in step with the
code. Requirements are numbered `CP-n.m` and decisions `CP-Dn`; the bundle's rules, AX-7, AX-8 and AX-9, are cited
by number and not repeated; axOpen's specification (`docs/axOpen/SPEC.md`, AS-n.m) is cited for what the two share.
In axClipboard's code and documents, "SPEC.md" means this file.

## 1. Summary

Windows' own clipboard history (Windows+V) is a panel that NVDA reads poorly. axClipboard keeps the text of every copy
while it runs; its hotkey, Ctrl+Shift+Comma unless the user chose another, brings up one search field over that history,
the newest first. Typing narrows it, Down and Up move through it with the caret kept in the field, as in axOpen, and
Enter pastes the item into the program that was in front. Nothing is spoken but the answer to a key.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: itself, axClipboard. Its global key moves to the one background process of layer c (section 8).
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): protected, closed to every program for good.
- **Keeps** (rule 7): no file but its settings. The history is in memory alone (CP-D5).
- **Leaves it**: the text the user pastes, to the program that was in front, at their own Enter.
- **The hold** (rule 6): nothing to hold; it opens no file.

**The window of release 6.** The maintainer's walk through axClipboard of 2027-01-01, approved and not built; it is heard
once more on the bench before the build. The sections below tell what is built today; where they say otherwise, this list
is what is built next.

- **The whole of it** (the maintainer, 2027-01-01): Ctrl+Shift+Right bracket, from any program, lists the texts that were copied,
  the newest first. Typing narrows the list, and the arrows move in it. Enter pastes the text where the user was, and
  Ctrl+C only copies it. It keeps 200 texts, no pictures and no files. No password of axVault comes here, since none
  ever goes to the clipboard (`docs/axPass/SPEC.md`, "In 7").
- **No place of axOpen's Tab**: the history opens on its own key alone (the assistant's, told to the maintainer on
  2027-01-01), since axOpen shows only what is known from things that are not encrypted (the maintainer, 2027-01-01;
  `docs/axOpen/SPEC.md`, "In 7").
- **Deleting**: Ctrl+Delete deletes the text the user is on. It is the same key in every list (the maintainer,
  2027-01-01). Plain Delete deletes letters in the field, and Ctrl+Shift+Delete clears the whole history after a question
  (the maintainer, 2027-01-01). Ctrl+Z brings a deleted text back until the window hides, from memory alone (the
  maintainer, 2026-12-31; bundle AX-8.20), and says "Restored most recently deleted item" (the maintainer, 2027-01-01).
- **The word is history**, never recording, in every command and every sentence (the maintainer, 2027-01-01). Ctrl+P
  pauses the history until the next start, and Options turns it off for good. While it is paused, "History is paused" is
  said after the first row each time the window opens (the maintainer, 2027-01-01).
- **When a text was copied**: F8 says it, above the whole text. F7 reads the text alone (the maintainer, 2027-01-01).
- **F9** says how many texts there are, and whether the history is on, paused or off (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The list of notifications** (Shift+F12) never holds a word of a copied text (the assistant's).
- **The menus** keep the strict order of the groups (the maintainer, 2027-01-01). This window has Hide in place of Exit, so
  Hide is the last line of Session (the assistant's reading).
- **What goes** (the maintainer, 2027-01-01): the Quit command, and changing the hotkey here, which is done in axSettings.
- **Built-in workflows**, both (the maintainer, 2027-01-01):
  1. Paste something you copied earlier.
  2. Keep something out of the clipboard history.

## 2. Goals and non-goals

- **G1 Everything copied, a key away.** The text of each copy, newest first, the same text once (a copy again moves
  it to the top).
- **G2 axOpen's way.** The same window, field and keys as the launcher (AS-3), so that one habit serves both.
- **G3 Private** (CP-D2, CP-D5). The history lives in memory only: it ends with the process, and axClipboard writes no
  clipboard text to disk. A copy that a password manager marks as not for history is never kept. Recording can be
  paused.
- **Non-goals.** Pictures, files and formatted text (only the plain text of a copy is kept), pinned items, sync
  between computers, editing an item, pasting as keystrokes.

## 3. Scenarios

1. In an editor, Ctrl+C on a line; later Ctrl+Shift+Comma: "axClipboard (axKit Tools: none) window, Search the clipboard, edit"; Down: "git status
   --porcelain, 1 of 12". Enter: axClipboard hides, the editor is in front again, and the line is pasted.
2. Ctrl+Shift+Comma, type `token`: after the pause, "export TOKEN=…, 1 of 2". F7: the whole text in a notice, to read
   with the arrows.
3. Before copying a password by hand: axClipboard's Options, Pause recording; the copies after it are not kept until it is
   turned on again.

## 4. Functional requirements

### CP-1 Launch, the background, the hotkey

- CP-1.1 `AxKit.exe clipboard [--hidden]`; the console command `axClipboard`; the Start menu entry "axKit axClipboard". One axClipboard runs
  at a time (the mutex `Local\AxKit.AxClipboard`); a second start shows the running one's window (AS-1.2), or with
  `--hidden` just ends. Without `--hidden` the window shows at once. A running axClipboard that does not answer is asked
  about: "axClipboard is running but does not answer. End it and start again?", No the default (bundle AX-1.9); the
  history goes with the copy that is ended. The hotkey is registered before the window is made, and a press while the
  window is made waits for it and is answered once, as axOpen's (AS-1.1).
- CP-1.2 Start with Windows (a setting, on at first): the value "axKit axClipboard" under the user's Run key,
  `"…\AxKit.exe" clipboard --hidden`, written only by the installed program (`SignInStart`, AS-1.3). The installer stops
  axClipboard before it changes anything and starts it again, hidden, after an install when the setting is on (AS-1.5).
- CP-1.3 The hotkey is Ctrl+Shift+Comma at first (CP-D1; a settings file that still holds an earlier default,
  Windows+Alt+V, Ctrl+Shift+Semicolon or Ctrl+Shift+Apostrophe, has it taken over as it is read); Options, Hotkey…
  chooses another the way axOpen's does (AS-4.2), and a hotkey another program holds is said in a notice with the window shown (AS-4.3).
- CP-1.4 The window hides on Enter, Shift+Enter, Escape, Alt+F4 and another program coming to the front, and gives the
  front back to the program that had it (AS-3.4, the bundle's `HotkeyForm`); not on another program coming to the
  front while its door to axKit Tools is open (CP-6.4), when it stays up under that program. As the hotkey shows it,
  it is on top of every program, as the Start menu is. Only Session, Quit axClipboard ends the
  process, and with it the history (CP-3.4).

### CP-2 The window

- CP-2.1 From the top: the menu bar; the field "Search the clipboard", where the caret always is; the list of items
  under it, which never takes the focus (AS-D2), named "Clipboard, N" (N the items shown); the status bar, with the
  number of items kept on the left and "Recording" or "Paused" on the right.
- CP-2.2 The window shows centred on the screen of the program in front, the field empty and the newest item selected.
- CP-2.3 Typing narrows the list to the items that hold every word typed, case and accents ignored
  (`AxKit.Core/TextMatch`), the items that start with the first word first, then those with a word that starts with
  it, then the rest, newest first within each; after a pause of 300 ms the first match is said with the count, "<label>, 1
  of 2", or "Nothing in the clipboard history matches <text>" (a setting, Say the first match while typing, on).
- CP-2.4 Down and Up move through the matches, Ctrl+Home and Ctrl+End to the first and the last, Page Down and Page Up
  by a screen; each says "<label>, <n> of <count>"; at an end the edge sound plays and the item is said again (AS-3.3).
- CP-2.5 An item's label is its first line that has text, the spaces in it run together, cut at 120 characters with
  "…", followed by ", <n> lines" when the text has more than one line.
- CP-2.6 The hotkey, pressed in another program, starts the search with the text selected there (the maintainer's
  word of 2026-12-22, "all apps in and out of axkit should just act on the selection"; bundle AX-8.11a, the launch
  sequence of docs/axKit/framework.md FW-6.5): the selection is read before the window takes the front (UI Automation
  alone: no key is sent, the clipboard is not read for it, nothing is taken from a console, a password field or a
  sensitive window of axKit's, security record SR-104; a program that does not answer within 1.5 seconds gives
  nothing), made one line of at most 200 characters (`ClipHistory.SearchFrom`), and put in the field selected whole,
  so that typing replaces it; the list is narrowed by it at once and said as typed words are (CP-2.3: the first match
  after the pause, or "Nothing in the clipboard history matches <text>"). Backspace, the field's own key, clears the
  selected words and shows the whole history again; text just copied is often still selected in its program, so
  axClipboard then opens on that one item (his ear owed: `tools/owed.ps1`). Nothing selected, a window of axClipboard's own
  in front, or a press while the window shows: the window as before, the field empty. The field is emptied as the
  window hides, so that no selection stays in the hidden window. A start by a program (a second start, axKit Tools)
  never takes a selection. In a test run alone, a second start's `--search-key <words>` brings the words as the key
  would (`tests/scripts/axClipboard/06-the-selection-searched.txt`); the switch is compiled into the Test build alone
  (`docs/axKit/test-build.json`), and Release has none of it.

### CP-3 What is kept

- CP-3.1 Each change of the clipboard (`AddClipboardFormatListener`) that holds text adds that text as the newest item,
  unless recording is paused, the text is empty or only spaces, it is over one million characters, or the copy carries
  one of the formats a program sets to keep it out of clipboard history: `ExcludeClipboardContentFromMonitorProcessing`,
  `Clipboard Viewer Ignore`, or `CanIncludeInClipboardHistory` with the value 0 (CP-D2); a value that is there and
  cannot be read counts as 0, so that the copy is left out and never kept.
- CP-3.2 A text that is in the history already moves to the top instead of being added again. At most 200 items; the
  oldest goes.
- CP-3.3 A clipboard another program holds open, or one with no text on it yet (a program that empties it and fills it
  in two steps; one of three quick copies was missed once, 2026-11-01), is read again after 100 ms, three reads in all
  (the first and two again); a clipboard still held then is left out and logged ("The clipboard could not be read"),
  and one with still no text is left out without a word. A read during which the clipboard changed is read again the
  same way and, at the third read, left out and logged: the marks and the text are read in three steps, and the clipboard's
  sequence number is taken before and after them, so that a password copied in between is never read with the
  marks of the copy before it. The marks are read through the bundle's check of a private copy
  (`AxKit.Forms/PrivateClipboard`), under the format names written once in `AxKit.Core/ClipboardFormats`.
- CP-3.4 **The history lives in memory only** (the maintainer's decision of 2026-12-03, CP-D5; `ClipSettings`,
  tested). axClipboard writes no clipboard text to disk: the history ends with the process (held against a later change
  by `NoClipboardTextOnDiskTests`, which reads axClipboard's sources for every write of a file and every log line).
  Options, Keep history between
  runs (3.7.0 to 5.10.0: the history written to `axClipboard.json`, encrypted for the Windows account, each time an item
  was kept or removed) is removed, with everything that existed only for it: the encrypted items, the 8 MB limit of
  the file, the sentence for a kept history that could not be opened (CP-3.6) and the copy kept beside such a file.
  A settings file that still holds a kept history (an update from 5.10.0 or a development build) loses it at the
  first start. **The remover** is the load alone (`ClipSettings.Load`): its
  retired members, `keepHistory`, `protectedHistory` and the plain `history` a development build of 2026-10-23 wrote
  (no release did; `RetiredMembers`), are taken out through one change of the file (`SettingsFile.Change`); a change
  of a setting in the window leaves them in the file as any member this version does not know, so that a removal the
  load could not write (a read-only file) is logged and comes again at the next start. **The copy** beside the file,
  `axClipboard.json.bad`, is judged by what it holds at every load that read the file, whatever the file held: when its
  text names a retired member (a plain search for the name in quotes, since the copy of a file that did not read may
  be no JSON) it is deleted; a copy that names none is left; a delete that fails is logged and comes again at the next
  start, the copy being still there to be found; after a removal not written nothing is deleted. **The sentence**,
  "The kept clipboard history was removed: axClipboard now keeps its history only while it runs."
  (`ClipSettings.KeptHistoryRemovedText`), is said once, at the first showing, as the start note (an announcement
  that interrupts nothing), when and only when a kept history was found (the file's `protectedHistory` a text with
  something in it, or a copy that named `protectedHistory`) and after the load neither the file nor the copy holds
  one: when the file was written and the copy could not be deleted, nothing is said, and the next start deletes the
  copy and says it then. Nothing is said when no history was found (`keepHistory` alone, `protectedHistory` empty or
  null, the plain `history`): the members and the copy are removed without a word. A load that could not read the
  file writes and deletes nothing (bundle AX-5.3): the file and its copy are left as they are and nothing is said, and
  the next start that reads the file removes it; a history kept in a file that never reads again stays in it and in
  its copy until the user deletes the two. **The partly read file** (bundle AX-5.3), whose load made the copy: the
  removal writes the file without the values that did not read and the copy, which holds the history, is deleted, so
  those values are lost with it, and the error the window shows names no copy (the sentence "A copy is kept as ..."
  taken out of it by `ClipSettings.Load`). An axClipboard started hidden (the installer
  starts it so after an update) says the sentence the first time it is brought up; one quit before it was ever shown
  has removed the history and says nothing of it.
- CP-3.5 Options, Pause recording (Ctrl+P): "Recording paused", "Recording" again; it is off at every start.
- CP-3.6 (Withdrawn on 2026-12-03, with Keep history between runs, CP-3.4.) A kept history that Windows no longer gave
  back (a profile moved to another computer, a password reset) was said once, "The kept clipboard history could not
  be read on this computer and starts empty.", the file copied beside itself once as `axClipboard.json.bad` and the empty
  history written at the first showing; the kept total had a limit of 8 MB of text.

### CP-4 Using an item

- CP-4.1 Enter pastes the selected item: it is put on the clipboard, the window hides and gives the front back, and
  after 150 ms, when that program's window is in front again, Ctrl+V is sent to it (`SendInput`). When another window
  is in front by then, nothing is pasted and the text stays on the clipboard. The item becomes the newest.
- CP-4.2 Shift+Enter puts the item on the clipboard without pasting, and the window hides. Nothing is said (the
  maintainer's choice of 2026-11-23): NVDA speaks the window the front goes back to, and a "Copied" said as the
  window hides is never heard (the NVDA pass of 2026-11-23). Coming back is the sign that it worked; a
  copy that failed keeps the window and says why.
- CP-4.3 F7 (the bundle's read in full) shows the item's whole text in a notice titled "Clipboard text, <n> lines", read with the arrows;
  Escape closes it.
- CP-4.4 Delete removes the selected item: "Removed"; nothing brings it back today ("In 7"). Ctrl+Shift+Delete asks "Clear the clipboard history? Its N items
  cannot be brought back." with Clear and Cancel; Clear says "Clipboard history cleared". The clipboard itself is not
  changed.
- CP-4.5 A command with no item says "The clipboard history is empty" or the no-match line.

### CP-5 Menus, keys, texts

- CP-5.1 Menus (AX-9.1, the bundle's eight): **Session (S):** Hide Escape | Quit axClipboard. **Actions (A):**
  Clear history… Ctrl+Shift+Delete. **Navigation (N):** one item saying there is nothing yet. **Context (C)**, the clip
  the selection is on (AX-9.11): Paste Enter | Copy without pasting Shift+Enter | Read in full F7 | Remove Delete.
  **Options (O):** Hotkey… | Pause
  recording Ctrl+P ✓ | Text ▸ | General ▸ (Start with
  Windows ✓ | Say the first match while typing ✓) | Developer ▸. **Window (W)** (before Options), **axKit (K)** (AX-9.1). **Help (H):** Command
  palette… F1 | Keyboard shortcuts | User guide | ─ | Windows resources ▸ (Clipboard in Windows). Every item has a mnemonic.
- CP-5.2 Keys (AX-8). Bundle-wide: F1 and Ctrl+Comma, the command palette with the keys, F7 (read in full), Page Up, Page Down, Ctrl+Plus, Ctrl+Minus, Alt+F4. Window-specific
  (`AxClipboardKeys`): Down, Up, Ctrl+Home, Ctrl+End, Enter, Shift+Enter, Delete, Ctrl+Shift+Delete, Ctrl+P, Escape.
  The hotkey is a setting, not a key of the window. Delete and the arrows act on the list while the caret is in the
  field: the field's own Delete and Up and Down are not used (a search text is short; Backspace edits it).
- CP-5.3 The F1 text (`HelpText.Shortcuts`) names them all; `docs/axClipboard/user-guide.md` is embedded; About is the
  bundle's (AX-9.9).

### CP-6 Settings, announcements, log

- CP-6.1 `%APPDATA%\AxKit\axClipboard.json` (AX-5.3; `ClipSettings`): `fontFamily`, `fontSize`, `fontBold`,
  `checkForUpdates`, `hotkey` (`Ctrl+Shift+Comma`), `startWithWindows` (true), `sayFirstMatch` (true). No clipboard
  text: `keepHistory` and `protectedHistory`, through which a version up to 5.10.0 kept the history encrypted for the
  Windows account, and a development build's plain `history`, are removed by the first load
  that can write the file, and kept as they were by a change before that (CP-3.4).
- CP-6.2 Announcements (AX-7.3): the matches as in CP-2.3 and CP-2.4; "Removed"; "Clipboard history
  cleared"; "Recording paused"; "Recording"; "The clipboard history is empty"; "The kept clipboard history was
  removed: axClipboard now keeps its history only while it runs." (CP-3.4); the Hotkey notice's words (AS-4.2);
  the bundle's. Nothing is said when the window hides, and nothing when a copy is kept.
- CP-6.3 The log is `%LOCALAPPDATA%\AxKit\logs\axClipboard.log`: the start, the hotkey, the showing and hiding, a paste or a
  paste left undone, errors; never a copied text.
- CP-6.4 **A sensitive app** (`Dispatch.App.Holds`, the bundle's `mcp.md` MC-4.6): axClipboard records no
  announcement for a report, so a report from it carries its commands and notices alone, and nothing opens it through axKit Tools. Its process asks Windows to leave its memory, the history, out of a crash report, the first statement of its `Run` (bundle AX-11.14a, security rule SR-124, since 2026-12-25). Its door to axKit Tools is in
  the window's memory, closed at every start: Session, Open this window to axKit Tools (T) asks first, a list over
  the window as every question is ("Open this window to axKit Tools?", Read, Read and control, Read the details,
  Cancel (Escape); Enter takes the row, Escape cancels, a letter typed reads the question again), and only then does
  the window serve the tools; Session, Close this window to axKit Tools (T), every hiding of the window or Quit axClipboard
  closes it again. The title says the door, "axClipboard (axKit Tools: none)" while it is closed, hidden or shown again
  (bundle AX-9.6), and a second start still finds the window by "axClipboard" while it is open. While the history holds items (the maintainer, 2026-12-03), the question says how many
  and that a program can read every one ("Open this window to axKit Tools? The history holds 14 items; a program can
  read every one."), and its answers are four: Clear the history, then open for Read; Keep the 14 items and open for
  Read; Clear the history, then open for Read and control; Keep the 14 items and open for Read and control; then Read
  the details and Cancel (Escape). The list starts on the
  first, so Enter clears; with an empty history it asks as before. If the history changed while the question waited,
  its count or any copy at all (a change counter, `ClipHistory.Changes`: at the cap of 200 a copy leaves the count as
  it was), nothing is opened or cleared and the question comes again ("The history
  changed while you were asked: it held 14 items and holds 15 now. Nothing was opened or cleared; you are asked
  again.", or "... it still holds 200 items, not the same. ..."). Clear history and Remove this item are never run
  through axKit Tools (MC-4.6): only the user removes from the history. Paste, run through axKit Tools, asks first and names the
  window that takes the paste and the clip whole ("It sends: the key Ctrl+V into the window work - PowerShell, of
  pwsh, after the clip is put on the clipboard; the clip, 2 lines, line 1: ...; line 2: ..."), and at the Yes it is
  not done when the window in front or the clip changed meanwhile (MC-7.3a). Windows locking, a
  switch of user, a remote session ending or the computer going to sleep closes the door as a hiding does (MC-4.6).
  The hidings are Escape, Session, Hide, Alt+F4, the hotkey pressed while axClipboard is in front,
  the Window menu's Close all windows, a paste (Enter) and a copy without pasting (Shift+Enter); each closes the door without a word, since
  the user hid the window, so that a window the user no longer sees cannot be read. The one exception to CP-1.4
  (the coordinator's decision, which the maintainer can turn back): while the door is open, another program coming to the front does
  not hide the window, so that the user can go to the assistant and the door stays open; axClipboard stays up until the
  user hides it. Kept up so, it is an ordinary window and not on top of other programs (on top, it would lie over
  the program in front, and AI help's picture of that program, HE-4, would hold its list): the program the user goes to lies over it, and the hotkey brings it back in front; the door's
  own open and close set this (`HotkeyWindow.OnTop`). The program that came in front is the one axClipboard pastes into
  and gives the front back to (CP-D3). The door's question says so in its details, in one more sentence: "axClipboard stays up while it is
  open to axKit Tools; hiding it closes it to them." The details end that paragraph with what a copy does while the
  door is open (the maintainer, 2026-12-08; axClipboard's own words, `ClipForm.CopiedWhileOpen`, given to the question
  with the history, `DoorHolding.WhileOpen`): "What you copy while it is open to axKit Tools joins the history, and an
  AI assistant can read it there." A second start that shows it again finds it closed. The axKit menu's axKit Tools
  holds one item in their place, This app is sensitive: its door to axKit Tools is in the Session menu, which says
  that and does nothing else. The switches of the standard apps, Read on for all apps among them, never open it.
  Windows leaves the window out of every picture of the screen (bundle AX-11.14, the maintainer's answer of
  2026-12-14): a screenshot, screen sharing and a recording of the screen show what lies behind it (a black area on
  Windows before version 2004), so a sighted helper who looks at a shared screen does not see what it shows; NVDA reads
  it as before. Its title, wherever Windows shows it, is "axClipboard" and names nothing of the history; its menus'
  drop-downs still show, and so does, if it is open, NVDA's Speech Viewer with what is spoken, a clip included.

## 5. Architecture

```
src/AxClipboard.Core/    class library (net10.0): ClipEntry (one item: the text and its label), ClipHistory (the
                    items newest first: add with the move to the top and the limit, remove, clear, find),
                    ClipPolicy (whether a copy is kept, from the formats it carries), ClipPaste (whether Ctrl+V
                    is sent, CP-D3), ClipSettings (no history; removes the kept one of an earlier version);
                    references AxKit.Core (Hotkey, TextMatch, SettingsFile, ClipboardFormats)
src/AxClipboard/         class library (net10.0-windows): AxClipboardApp (Run, Usage, the mutex), ClipForm (the window on
                    AxKit.Forms/HotkeyForm: the listener, the field and the list, the paste), AxClipboardKeys, HelpText
tests/AxClipboard.Tests/ ClipHistoryTests (the history, the labels and the search, what a copy is kept for and how the
                    window reads it, and the settings), ClipPasteTests (the decision before a paste),
                    NoClipboardTextOnDiskTests (no clipboard text written to disk or to the log)
docs/axClipboard/        this spec, user-guide.md (embedded), nvda-test-plan.md, data-flow.md (where axClipboard's data
                    flows, written by tools/data-flows.ps1)
```

## 6. Design decisions

- **CP-D1 Ctrl+Shift+Comma** (the user's decision of 2026-11-14, his swap of 2026-11-23 and his move of 2026-11-24).
  Every system-wide key of axKit is on Ctrl+Shift (bundle AX-8.11, whose table is the one list of them): axOpen's
  Space, Period and Slash, axHelp's Semicolon and Apostrophe, axTemplate's two brackets and Backslash, and axClipboard's
  Comma, keys under the right hand that no axKit window uses and few programs do. Before 2026-12-20 Semicolon was
  axTemplate's, whose templates the user expected to use more ("i think templates should be ctrl+shift+; since it
  will be used more"), and Apostrophe was kept for axWorkflow's launcher until axTemplate took it
  (docs/axTemplate/SPEC.md TP-D11); since that day both are axHelp's. Not Ctrl+Shift+V, which pastes plain text in many programs, and not Windows+V, Windows' own history.
  Windows+Alt+V, the first default, is retired with axHelp's Windows+Alt keys, which the user expected other
  programs to take or to act on. A settings file that still holds it is taken over to the new key as it is read,
  and so are Ctrl+Shift+Semicolon and Ctrl+Shift+Apostrophe (`ClipSettings.RetiredDefaults`,
  `HotkeySettings.TakenOver`, tested) and written with the next change of the settings; a key the user chose is kept, and one who had
  chosen Windows+Alt+V themselves cannot be told from one who never chose: they get the new key and choose again
  (CP-1.3).
- **CP-D2 Private by default.** A clipboard holds passwords, tokens and personal text. The history is in memory only
  (CP-D5); the formats password managers set are honoured; recording can be paused; the log never holds a copied text
  (bundle rule 6).
- **CP-D3 Paste with Ctrl+V, after the front is back.** Pasting is the program's own command; axClipboard only puts the
  text on the clipboard and presses Ctrl+V once the program's window is in front again, so that nothing is typed into
  another window. A program whose paste is another key gets the text with Shift+Enter. The program is the one in
  front when the hotkey showed axClipboard, or, while axClipboard stays up with its door to axKit Tools open (CP-6.4), the one
  that last came in front of it, the one the user came back from, not the program of the last hotkey.
- **CP-D4 One window base with axOpen.** The hidden window, the hotkey and the rule of the foreground are the
  bundle's `HotkeyForm`, shared with axOpen on this second use, so that a fix to the foreground reaches both.
- **CP-D5 No kept file** (the maintainer's decision of 2026-12-03). Asked how the kept history should be protected,
  he answered "Remove the kept file": "leaving ... a file with clipboard history is very dangerous", and a file
  encrypted for the Windows account does not stop a program running as him (bundle AX-11.13). Keep history between
  runs is removed, and with it every line that existed only for it; the history lives in memory only and ends with
  axClipboard (CP-3.4). Whether to clear it when the door to axKit Tools opens is a question of its own (CP-6.4).

## 7. Open questions

- Pinned items that stay through Clear and the limit.
- Pictures and files, said by kind ("Picture, 1920 by 1080"; "3 files").
- A Today view, or the copy's time in the label. Until this is decided no time is kept: an item is its text alone.

## 8. Status

Built: CP-1 to CP-6, with their tests, on `HotkeyForm`. The test plan is `docs/axClipboard/nvda-test-plan.md`. What
every NVDA pass found is `docs/axKit/nvda-test-record.md`; what is owed a hearing is what `tools\owed.ps1` prints.

**Decided and not built** (the maintainer, 2026-12-21 to 2026-12-25; `docs/axKit/plan.md`, phase 3;
`docs/axKit/trust.json`, axClipboard). Nothing above changes until it is built. axClipboard stays a protected app, the
word that takes the place of sensitive (CP-6.4), closed to every program; it keeps its history in memory alone,
so it has no database in the protected store of layer d. In layer c its global key comes from the one
background process that holds every key that works in any program. Protecting the history while it is held is
planned for 7 (his answer of 2026-12-16).
