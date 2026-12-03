# axClip — Specification

axClip is an app of the axKit bundle (`docs/axKit/SPEC.md`): a clipboard history behind a hotkey, for a blind developer
who uses the NVDA screen reader. Built 2026-10-23 on the branch `axClip`, not yet heard under NVDA. It runs as axStart does, a background process with one hidden window,
and that window is the bundle's `HotkeyForm`, which came out of axStart for it. The document is kept in step with the
code. Requirements are numbered `CP-n.m` and decisions `CP-Dn`; the bundle's rules, AX-7, AX-8 and AX-9, are cited
by number and not repeated; axStart's specification (`docs/axStart/SPEC.md`, AS-n.m) is cited for what the two share.
In axClip's code and documents, "SPEC.md" means this file.

## 1. Summary

Windows' own clipboard history (Windows+V) is a panel that NVDA reads poorly. axClip keeps the text of every copy
while it runs; its hotkey, Ctrl+Shift+Comma unless the user chose another, brings up one search field over that history,
the newest first. Typing narrows it, Down and Up move through it with the caret kept in the field, as in axStart, and
Enter pastes the item into the program that was in front. Nothing is spoken but the answer to a key.

## 2. Goals and non-goals

- **G1 Everything copied, a key away.** The text of each copy, newest first, the same text once (a copy again moves
  it to the top).
- **G2 axStart's way.** The same window, field and keys as the launcher (AS-3), so that one habit serves both.
- **G3 Private by default** (CP-D2). The history lives in memory: it ends with the process unless the user turns on
  Keep history between runs. A copy that a password manager marks as not for history is never kept. Recording can be
  paused.
- **Non-goals.** Pictures, files and formatted text (only the plain text of a copy is kept), pinned items, sync
  between computers, editing an item, pasting as keystrokes.

## 3. Scenarios

1. In an editor, Ctrl+C on a line; later Ctrl+Shift+Comma: "axClip window, Search the clipboard, edit"; Down: "git status
   --porcelain, 1 of 12". Enter: axClip hides, the editor is in front again, and the line is pasted.
2. Ctrl+Shift+Comma, type `token`: after the pause, "export TOKEN=…, 1 of 2". F7: the whole text in a notice, to read
   with the arrows.
3. Before copying a password by hand: axClip's Options, Pause recording; the copies after it are not kept until it is
   turned on again.

## 4. Functional requirements

### CP-1 Launch, the background, the hotkey

- CP-1.1 `AxKit.exe clip [--hidden]`; the console command `axClip`; the Start menu entry "axKit axClip". One axClip runs
  at a time (the mutex `Local\AxKit.AxClip`); a second start shows the running one's window (AS-1.2), or with
  `--hidden` just ends. Without `--hidden` the window shows at once. A running axClip that does not answer is asked
  about: "axClip is running but does not answer. End it and start again?", No the default (bundle AX-1.9); a history
  that is not kept on disk goes with the copy that is ended.
- CP-1.2 Start with Windows (a setting, on at first): the value "axKit axClip" under the user's Run key,
  `"…\AxKit.exe" clip --hidden`, written only by the installed program (`SignInStart`, AS-1.3). The installer stops
  axClip before it changes anything and starts it again, hidden, after an install when the setting is on (AS-1.5).
- CP-1.3 The hotkey is Ctrl+Shift+Comma at first (CP-D1; Windows+Alt+V until 2026-11-14, Ctrl+Shift+Semicolon until
  2026-11-23 and Ctrl+Shift+Apostrophe until 2026-11-24, a file that still holds one of them
  it taken over as it is read); Options, Hotkey… chooses another the way axStart's does (AS-4.2),
  and a hotkey another program holds is said in a notice with the window shown (AS-4.3).
- CP-1.4 The window hides on Enter, Shift+Enter, Escape, Alt+F4 and another program coming to the front, and gives the
  front back to the program that had it (AS-3.4, the bundle's `HotkeyForm`); not on another program coming to the
  front while its door to axKit Tools is open (CP-6.4). Only Session, Quit axClip ends the
  process, and with it the history unless it is kept (CP-3.4).

### CP-2 The window

- CP-2.1 From the top: the menu bar; the field "Search the clipboard", where the caret always is; the list of items
  under it, which never takes the focus (AS-D2), named "Clipboard, N" (N the items shown); the status bar, with the
  number of items kept on the left and "Recording" or "Paused" on the right.
- CP-2.2 The window shows centred on the screen of the program in front, the field empty and the newest item selected.
- CP-2.3 Typing narrows the list to the items that hold every word typed, case and accents ignored
  (`AxKit.Core/TextMatch`), newest first; after a pause of 300 ms the first match is said with the count, "<label>, 1
  of 2", or "Nothing in the clipboard history matches <text>" (a setting, Say the first match while typing, on).
- CP-2.4 Down and Up move through the matches, Ctrl+Home and Ctrl+End to the first and the last, Page Down and Page Up
  by a screen; each says "<label>, <n> of <count>"; at an end the edge sound plays and the item is said again (AS-3.3).
- CP-2.5 An item's label is its first line that has text, the spaces in it run together, cut at 120 characters with
  "…", followed by ", <n> lines" when the text has more than one line.

### CP-3 What is kept

- CP-3.1 Each change of the clipboard (`AddClipboardFormatListener`) that holds text adds that text as the newest item,
  unless recording is paused, the text is empty or only spaces, it is over one million characters, or the copy carries
  one of the formats a program sets to keep it out of clipboard history: `ExcludeClipboardContentFromMonitorProcessing`,
  `Clipboard Viewer Ignore`, or `CanIncludeInClipboardHistory` with the value 0 (CP-D2); a value that is there and
  cannot be read counts as 0, so that the copy is left out (2026-11-27; until then it counted as no value, and the
  copy was kept).
- CP-3.2 A text that is in the history already moves to the top instead of being added again. At most 200 items; the
  oldest goes.
- CP-3.3 A clipboard another program holds open, or one with no text on it yet (a program that empties it and fills it
  in two steps; one of three quick copies was missed once, 2026-11-01), is read again after 100 ms, up to three times;
  a copy that cannot be read then is left out and logged ("The clipboard could not be read"). So is a read during
  which the clipboard changed (2026-11-27): the marks and the text are read in three steps, and the clipboard's
  sequence number is taken before and after them, so that a password copied in between is never read with the
  marks of the copy before it.
- CP-3.4 Options, Keep history between runs (off at first): on, the history is written to `axClip.json` each time an item
  is kept or removed, and read at the next start; off, the file holds none, and turning it off empties the
  file's history at once.
- CP-3.5 Options, Pause recording (Ctrl+P): "Recording paused", "Recording" again; it is off at every start.
- CP-3.6 **A kept history that cannot be opened, and the limit** (2026-11-16, bundle `repairs.md` R-69;
  `ClipSettings`, tested). The kept history is encrypted for the Windows account (CP-6.1), so a profile moved to
  another computer, or a password reset by an administrator, leaves a history Windows no longer gives back. axClip
  then starts with an empty history, copies the settings file as it was beside itself once, as `axClip.json.bad`
  (the history in it still encrypted, readable again only on the account that wrote it; Clear history deletes the
  copy, CP-6.1), writes one line to the log, and says at its first showing, once: "The kept clipboard history
  could not be read on this computer and starts empty." (`ClipSettings.HistoryNotReadText`; an announcement that
  interrupts nothing, no notice and no question). Keep history stays on, and the empty history is written where the
  sentence is said, at the first showing, so the sentence is said for one start; and only while the copy beside the
  file holds the history that could not be opened, made at this start or at an earlier one and the file not written
  since (`ClipSettings.WritesEmptyHistoryAtStart`, `UnreadCopyKept`). An axClip started hidden and never shown in that
  run says nothing and writes nothing, so the next start says it; one whose copy could not be made leaves the file as
  it is, and the sentence comes again at the next start (the closing look at c1bb8699, L3 to L5). A settings file
  that could not be read is not written (bundle AX-5.3). Until 6c130610 the hide wrote it; since then no hide writes
  the settings, and the sentence came at every start until 2026-12-03 (`tests/scripts/axClip/03`). What Windows gives
  back and is no list of items counts the same.
  The kept total has a limit, 8 MB of text (`ClipSettings.MaxKeptCharacters`, 8 x 1024 x 1024 characters): the
  newest items are kept up to it and the older ones are left out of the file, oldest first, with nothing said; the
  history in memory keeps its 200 items (CP-3.2).

### CP-4 Using an item

- CP-4.1 Enter pastes the selected item: it is put on the clipboard, the window hides and gives the front back, and
  after 150 ms, when that program's window is in front again, Ctrl+V is sent to it (`SendInput`). When another window
  is in front by then, nothing is pasted and the text stays on the clipboard. The item becomes the newest.
- CP-4.2 Shift+Enter puts the item on the clipboard without pasting, and the window hides. Nothing is said (the
  maintainer's choice of 2026-11-23): NVDA speaks the window the front goes back to, and the "Copied" said until
  then as the window hid was never heard (the NVDA pass of that day). Coming back is the sign that it worked; a
  copy that failed keeps the window and says why.
- CP-4.3 F7 (the bundle's read in full; Ctrl+Q until 2026-11-26) shows the item's whole text in a notice titled "Clipboard text, <n> lines", read with the arrows;
  Escape closes it.
- CP-4.4 Delete removes the selected item: "Removed". Ctrl+Shift+Delete asks "Clear the clipboard history? Its N items
  cannot be brought back." with Clear and Cancel; Clear says "Clipboard history cleared". The clipboard itself is not
  changed.
- CP-4.5 A command with no item says "The clipboard history is empty" or the no-match line.

### CP-5 Menus, keys, texts

- CP-5.1 Menus (AX-9.1, the bundle's eight since 2026-11-11): **Session (S):** Hide Escape | Quit axClip. **Actions (A):**
  Clear history… Ctrl+Shift+Delete. **Navigation (N):** one item saying there is nothing yet. **Context (C)**, the clip
  the selection is on (AX-9.11): Paste Enter | Copy without pasting Shift+Enter | Read in full F7 | Remove Delete.
  **Options (O):** Hotkey… | Pause
  recording Ctrl+P ✓ | Keep history between runs ✓ | Text ▸ | General ▸ (Start with
  Windows ✓ | Say the first match while typing ✓) | Developer ▸. **Window (W)** (before Options), **axKit (K)** (AX-9.1). **Help (H):** Command
  palette… F1 | Keyboard shortcuts | User guide | ─ | Windows resources ▸ (Clipboard in Windows). Every item has a mnemonic.
- CP-5.2 Keys (AX-8). Bundle-wide: F1 and Ctrl+Comma, the command palette with the keys (Ctrl+Shift+P until 2026-11-26), F7 (read in full), Page Up, Page Down, Ctrl+Plus, Ctrl+Minus, Alt+F4. Window-specific
  (`AxClipKeys`): Down, Up, Ctrl+Home, Ctrl+End, Enter, Shift+Enter, Delete, Ctrl+Shift+Delete, Ctrl+P, Escape.
  The hotkey is a setting, not a key of the window. Delete and the arrows act on the list while the caret is in the
  field: the field's own Delete and Up and Down are not used (a search text is short; Backspace edits it).
- CP-5.3 The F1 text (`HelpText.Shortcuts`) names them all; `docs/axClip/user-guide.md` is embedded; About is the
  bundle's (AX-9.9).

### CP-6 Settings, announcements, log

- CP-6.1 `%APPDATA%\AxKit\axClip.json` (AX-5.3; `ClipSettings`): `fontFamily`, `fontSize`, `fontBold`,
  `checkForUpdates`, `hotkey` (`Ctrl+Shift+Comma`), `startWithWindows` (true), `sayFirstMatch` (true), `keepHistory`
  (false), `protectedHistory` (the items, newest first, only while Keep history is on, as JSON of `text` and `copied`, the time, encrypted for the Windows account with DPAPI, `AxKit.Core/UserSecret`, so that the file elsewhere shows nothing; security audit S-21; Clear history also removes a `.bad` copy of the file).
- CP-6.2 Announcements (AX-7.3): the matches as in CP-2.3 and CP-2.4; "Removed"; "Clipboard history
  cleared"; "Recording paused"; "Recording"; "The clipboard history is empty"; "The kept clipboard history could not be read
  on this computer and starts empty." (CP-3.6); the Hotkey notice's words (AS-4.2);
  the bundle's. Nothing is said when the window hides, and nothing when a copy is kept.
- CP-6.3 The log is `%LOCALAPPDATA%\AxKit\logs\axClip.log`: the start, the hotkey, the showing and hiding, a paste or a
  paste left undone, errors; never a copied text.
- CP-6.4 **A sensitive app** (`Dispatch.App.Holds`, the bundle's `mcp.md` MC-4.6, 2026-12-03): axClip records no
  announcement for a report, so a report from it carries its commands and notices alone, and no AI tool opens it. Its door to axKit Tools is in
  the window's memory, closed at every start: Session, Open this window to axKit Tools (T) asks first
  ("Open this window to axKit Tools?", Read, Read and control, Cancel), and only then does the window serve the
  tools; Session, Close this window to axKit Tools (T), every hiding of the window or Quit axClip closes it again.
  The hidings are Escape, Session, Hide, Alt+F4, the hotkey pressed while axClip is in front,
  the Window menu's Close all windows, a paste (Enter) and a copy without pasting (Shift+Enter); each closes the door without a word, since
  the user hid the window (the second look at 15d63a62, M1: until then hiding kept it open, and a window the user no
  longer saw could be read). The one exception to CP-1.4 (the closing look at 54fc94be, M1, the coordinator's
  decision, which the maintainer can turn back): while the door is open, another program coming to the front does
  not hide the window, so that the user can go to the assistant and the door stays open; axClip stays up until the
  user hides it. The door's notice says so in one more sentence: "axClip stays up while it is open to axKit Tools;
  hiding it closes it to them." A second start that shows it again finds it closed. The axKit menu's axKit Tools
  holds one item in their place, This app is sensitive: its door to axKit Tools is in the Session menu, which says
  that and does nothing else. The switches of the standard apps, Read on for all apps among them, never open it.

## 5. Architecture

```
src/AxClip.Core/    class library (net10.0): ClipEntry (one item: the text, the time, the label), ClipHistory (the
                    items newest first: add with the move to the top and the limit, remove, clear, find),
                    ClipPolicy (whether a copy is kept, from the formats it carries), ClipSettings; references
                    AxKit.Core (Hotkey, TextMatch, SettingsFile)
src/AxClip/         class library (net10.0-windows): AxClipApp (Run, Usage, the mutex), ClipForm (the window on
                    AxKit.Forms/HotkeyForm: the listener, the field and the list, the paste), AxClipKeys, HelpText
tests/AxClip.Tests/ ClipHistoryTests, ClipPolicyTests, ClipSettingsTests
docs/axClip/        this spec, user-guide.md (embedded), nvda-test-plan.md
```

## 6. Design decisions

- **CP-D1 Ctrl+Shift+Comma** (the user's decision of 2026-11-14, his swap of 2026-11-23 and his move of 2026-11-24).
  Every system-wide key of axKit is on Ctrl+Shift (bundle AX-8.11): axStart's Space, axHelp's Slash and Period,
  axTemplate's Semicolon, axClip's Comma, and Apostrophe kept for axAutomate's launcher, keys under the right hand
  that no axKit window uses and few programs do. axClip had Semicolon from 2026-11-14; on 2026-11-23 the user gave it
  to axTemplate, whose templates he expects to use more ("i think templates should be ctrl+shift+; since it will be
  used more"), and axClip took Apostrophe, the key beside it. On 2026-11-24 he gave Apostrophe to axAutomate's
  launcher, and axClip took Comma, axHelp's screenshot moving on to Period. Not Ctrl+Shift+V, which pastes plain text in many programs, and not
  Windows+V, Windows' own history. Until then the key was Windows+Alt+V, chosen on 2026-10-23 as free in Windows and
  in NVDA; it is retired with axHelp's Windows+Alt keys, which the user expected other programs to take or to act
  on. A settings file that still holds it is taken over to the new key as it is read, and so is Ctrl+Shift+Semicolon (`ClipSettings.RetiredDefaults`,
  `HotkeySettings.TakenOver`, tested) and written with the next change of the settings; a key the user chose is kept, and one who had
  chosen Windows+Alt+V themselves cannot be told from one who never chose: they get the new key and choose again
  (CP-1.3).
- **CP-D2 Private by default.** A clipboard holds passwords, tokens and personal text. The history is in memory unless
  the user asks for the file; the formats password managers set are honoured; recording can be paused; the log never
  holds a copied text (bundle rule 6).
- **CP-D3 Paste with Ctrl+V, after the front is back.** Pasting is the program's own command; axClip only puts the
  text on the clipboard and presses Ctrl+V once the program's window is in front again, so that nothing is typed into
  another window. A program whose paste is another key gets the text with Shift+Enter.
- **CP-D4 One window base with axStart.** The hidden window, the hotkey and the rule of the foreground are the
  bundle's `HotkeyForm`, moved out of axStart on this second use, so that a fix to the foreground reaches both.

## 7. Open questions

- Pinned items that stay through Clear and the limit.
- Pictures and files, said by kind ("Picture, 1920 by 1080"; "3 files").
- A Today view, or the copy's time in the label.

## 8. Status

- 2026-10-23: built on the branch `axClip` (CP-1 to CP-6) with its tests, after `HotkeyForm` came out of axStart in
  three commits; not yet run under NVDA. axStart's own test plan is to be run again before the branch merges, since
  its window now stands on `HotkeyForm`. The test plan is `docs/axClip/nvda-test-plan.md`.
