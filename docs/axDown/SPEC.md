# axDown — Specification

axDown is the second app of the axKit bundle (`docs/axKit/SPEC.md`): a barebones editor for Markdown and plain text files
for a blind developer who uses the NVDA screen reader. Everything in sections 4 and 9 is built and checked with NVDA (the record: `docs/axKit/nvda-test-record.md`). The
document is kept in step with the code (a behaviour change updates it in the same commit). Requirements are numbered
`AD-n.m` and decisions `AD-Dn`. The bundle's rules that every app follows, AX-7 (accessibility) and AX-8 (keys), are
cited by number and not repeated.
In axDown's code and documents, "SPEC.md" means this file.

## 1. Summary

axDown opens one text file in one window: a menu bar, one plain multi-line edit control with the whole file in it,
and a status bar. It reads and writes the file exactly as it found it (encoding, byte order mark, line endings), asks
before unsaved changes are lost, finds text, goes to a line, and shows the line and column on demand. That is all of
version one. Navigation by Markdown structure (headings and their levels, links, lists and list items, block quotes,
tables) is section 9, and everything else people expect of an editor (several files, colouring, a preview, spelling) is
deliberately absent: those are other apps of the bundle or not wanted.

## In 7

Decided 2026-12-31 and 2027-01-01, not built. The rules are those of `docs/axKit/apps-of-7.md`.

- **Becomes**: a part of axEdit, with axJSON, at layer e of phase 3, in release 6: one editor for Markdown, JSON and the
  text files that exist (the maintainer, 2027-01-01). The file decides: a key keeps one idea in every file, and the
  file's type says what the unit is.
- **Local or connected** (rule 1): local. Its update and report requests move to axNetwork (rule 1's table).
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database. A text file stays the file it is.
- **Leaves it**: nothing but the file the user saves, and a page of the Help menu they open in the browser.
- **The hold** (rule 6): the open file is held from opening to closing. Another program changes a passage only by the
  window's own commands, each heard. AD-3.6, the question about a change from outside, goes with it. axKit's own files of
  settings and keys are not held: for them the save asks (the assistant's).
- **Its keys** (entry E): Ctrl+H the next heading, Ctrl+1 to Ctrl+6 the next at that depth, Ctrl+K a link and nothing
  else, Ctrl+P a paragraph and nothing else, Ctrl+Enter another of what the caret is in. Alt+Shift+Right and Left move the
  whole section the caret is in a level deeper or shallower; one heading line's own level is in the Format menu. A key
  whose kind the file has none of says so in a few words, and the caret stays. Ctrl+G goes to a line (the maintainer,
  2027-01-01), and Ctrl+Shift+G says the line number (the assistant's).

**The window of release 6.** The maintainer's walk through axEdit of 2027-01-01, approved and not built; it is heard once
more on the bench before the build. It is written here for axDown and axJSON both. The sections below tell what is built
today; where they say otherwise, this list is what is built next.

- **The whole of it** (the maintainer, 2027-01-01): Ctrl+O opens a file, Ctrl+S saves and says "Saved". Alt with the
  arrows moves the line or the item the caret is on, and with Shift the whole section. Ctrl+Space lets single letters
  jump, and the same key goes back to typing. What is JSON's alone is in `docs/axJSON/SPEC.md`, "In 7".
- **Where a file opens**: always on its first line. No place in a file is remembered (the maintainer, 2027-01-01).
- **A new file**: Ctrl+N makes one of the type the user is working in, JSON in a JSON file and Markdown in a Markdown
  file (the maintainer, 2027-01-01). In a text file, and with no file open, it makes Markdown (the assistant's). New JSON
  file is a menu command with no key (the maintainer, 2027-01-01), and so is New Markdown file (the assistant's).
- **Unsaved changes**: the question has three answers, Save, Go on without saving, Stay (the maintainer, 2027-01-01).
- **The times**: F6 says when the file was last saved, and Shift+F6 when it was opened. With no file open both play the
  edge sound (the maintainer, 2027-01-01). Before the first save F6 says "Not saved yet" (the assistant's).
- **F9** says, in this order: the file's short name, "unsaved changes" when there are some, when it was opened, when it
  was last saved, what else is settled, and the full path last (the maintainer, 2027-01-01). What else is settled is
  "Navigation mode" and "Read only" while they hold, and whether programs may ask this window. No line, no column, no
  encoding and no line ending are in it: the line has its own key, and F8 has the rest (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The menus** keep the strict order of the groups, with Exit always last (the maintainer, 2027-01-01). So in Actions,
  Save comes before New and Open (the assistant's reading).
- **Word wrap** is a menu command with no key. F11 is the full editor's key and plays the edge sound here (bundle AX-8.18
  rule 5).
- **What goes** (the maintainer, 2027-01-01): the commands that insert a link, a table, a code block or a template, whose
  place is taken by axVault's templates; New window; and stepping through JSON's values one by one.
- **Built-in workflows**, all seven (the maintainer, 2027-01-01):
  1. Write a text and save it.
  2. Find your way in a long text.
  3. Shape a text with headings, lists and bold.
  4. Put a text in another order.
  5. Mend a JSON file and make it tidy.
  6. Read a text with single letters.
  7. Change axKit's settings as a file.

## 2. Goals and non-goals

- **G1 A plain Windows edit field.** The editor is the native EDIT control, the control NVDA reads best: characters,
  words, lines and selection are spoken by NVDA itself, with its own keys, and axDown adds nothing to that reading.
- **G2 Faithful files.** A file comes back from axDown byte for byte the same where it was not edited: the encoding,
  the byte order mark and the line endings are kept.
- **G3 Barebones.** Every feature in section 4 is there because a text file cannot be edited safely without it.
  Anything that can wait, waits.
- **G4 Information on demand.** Nothing is spoken on a plain key press; position, state and results are given when
  asked for or when a command finishes (AX-7.3).
- **G5 Shared behaviour.** Notices, the question area, paging, text size and the update check are the bundle's
  (AX-6), so a user of axChatCloud already knows them.

Non-goals (version one): several files or tabs in one window (open a second window instead, AD-D3); syntax
colouring or any formatting; a Markdown preview; auto-save; spelling; printing; a replace command; encodings beyond
UTF-8, UTF-16 and the system code page; files that are not text; files over 32 MB (AD-3.7).

## 3. Scenarios

- S1 Open from File Explorer: right-click `notes.md`, Open with axKit, axDown; the window opens with the caret at the start
  and NVDA reads the editor's name, which is the file's name.
- S2 Start empty: Start menu, axKit axDown; an empty document named Untitled; type; Ctrl+S asks for a name.
- S3 Edit and save: arrows and NVDA's reading keys to move, type, Ctrl+S; "Saved" is spoken, the title loses its
  changed mark.
- S4 Find: Ctrl+F, type, Enter lands on the match and NVDA reads its line; F3 for the next one; "Not found" when
  there is none.
- S5 Go to a line: F12; the field is named with the current line and column; type a number, Enter.
- S6 Leave with unsaved changes: Alt+F4; a notice asks Save, Don't save or Cancel; Enter saves.
- S7 The file changed on disk while open: Ctrl+S warns and asks before writing over it.
- S8 Console: `axdown notes.md`, or `axkit notes.md`; `axdown new.md` opens an empty document that gets the name on
  the first save.

## 4. Functional requirements

### AD-1 Launch

- AD-1.1 `AxKit.exe down [<file>]`; the console command `axDown` stands for `AxKit down`, and a file alone given to
  `AxKit.exe` or `axkit` reaches here (AX-1). `--help` and `--version` answer as in axChatCloud (FR-9.5 there).
- AD-1.2 With an existing file, it is opened (AD-3). With a path that does not exist, the document is empty and has
  that name; the file is created on the first save. Without a file, the document is empty and called Untitled.
- AD-1.3 One window, one document (AD-D3). A second file opens a second window, as File Explorer does.
- AD-1.4 `AxDownApp.Run(args)` is the entry point (AX-1.7): one call into the editor shell's `EditorHost.Run` with
  axDown's `EditorApp` (its name, verb, settings file, file types, F1 text, guide, Markdown keys and resources),
  which names the log, reads the settings (AD-8), opens the shell's `TextEditorForm` and owns the crash handling.
  The window is the text editor shell of `AxKit.Forms`, shared with axJSON (AX-6.3).

### AD-2 The editor

- AD-2.1 The bundle's edit control (`AxKitTextBox`, AX-8.9): Multiline, AcceptsTab, AcceptsReturn, WordWrap as the
  theme file's display setting says (on by default; `docs/axKit/theme.md` TH-6, one value for axDown, axJSON and
  axRead), ScrollBars Vertical (Both while word wrap is off), HideSelection false, MaxLength 0. Its `AccessibleName` is the
  file's name (`notes.md`), or Untitled, so that NVDA says the name when the focus arrives (AX-7.1).
- AD-2.2 The text is the file's, with line endings normalised to `\r\n` for the control; the original line ending
  is remembered and written back (AD-3.4).
- AD-2.3 Page Up and Page Down move one screen and reach the ends through the bundle's `EditKeys.Page` (as axChatCloud's
  FR-2.1): the control's own keys do nothing while the text fits. The bundle's line, paragraph and new line keys of
  every text field (AX-8.19, `EditKeys.Move` and `EditKeys.NewLine`): Ctrl+Up and Ctrl+Down the start of
  the previous and next logical line, the whole line however word wrap shows it (Ctrl+Up from inside one goes to its
  start first, Ctrl+Down from the last to the end of the file); Ctrl+Shift+Up and Ctrl+Shift+Down the start of the
  previous and next paragraph, a run of lines up to a blank line; Ctrl+Page Up and Ctrl+Page Down the start and the end of the paragraph; Alt+Enter a new line
  after the paragraph and Alt+Shift+Enter one at the end of the file, the caret on it, one step for Undo. The
  control's own Ctrl+Up and Ctrl+Down scroll a row and leave the caret where it is, as Notepad's do, which NVDA,
  reading at the caret after the key, reported as the same text again. NVDA reads the line after Ctrl+Up and
  Ctrl+Down; for the other keys the bundle says the line reached, or "New line 8", one announcement. In a Markdown
  document the heading is the parent of its lines, so Ctrl+Shift+Up and Down and Ctrl+Page Up and Down go by it
  there (AD-2.3b), and the paragraph has its letter, Ctrl+P.
- AD-2.3b **The heading as the parent** (the maintainer's rules of 2026-11-30: "Ctrl+arrow moves by the
  unit, Ctrl+Shift by the parent; Page goes to the edge; letters with Ctrl jump to the next thing of a kind, Ctrl+Shift
  to the previous"; the same in axRead). In a Markdown document alone, a file of a Markdown kind (`.md`,
  `.markdown`; `MarkdownOutline.Extensions`) or a new document of axDown's, decided as each document is shown: in any
  other file (a `.txt`, a log, JSON, code) Ctrl+Shift+Up and Down and Ctrl+Page Up and Down keep the bundle's meaning,
  by paragraph (AX-8.19), and the menu items of the section's edges are unavailable. A heading's section is the
  heading and
  everything under it, deeper headings with their content, up to the next heading of the same or a higher level, or
  the end of the file; the lines before the first heading are a section of no heading. A line starting with # in a
  fenced code block, a front matter block or an HTML comment, or indented under a list item, is no heading, and a
  setext heading (words underlined with `=` or `-`) is one, its section starting at its words
  (section 9). **Ctrl+Shift+Down** and **Ctrl+Shift+Up** go to the next and the
  previous heading of any level, exactly as Ctrl+H and Ctrl+Shift+H, said the same way ("Install, heading level 2",
  "No next heading"; the maintainer accepted the overlap as useful). **Ctrl+Page Up** goes to the first line of the
  section the caret is in, its heading (the innermost section: inside a level 3 heading's text, that heading), said
  as a heading jump says it; **Ctrl+Page Down** to the end of the section's last line with text, deeper headings'
  content included, the line said; where the caret is there already, or past it on a blank line after the section's
  text (the key never goes back), the edge sound alone. **Ctrl+P** and
  **Ctrl+Shift+P** go to the next and the previous paragraph, a paragraph as every text field has it (AX-8.19), its
  first line said ("No next paragraph" when there is none); in navigation mode p and Shift+P. The keys are
  `MarkdownKeys` (`NextHeadingByParent`, `SectionStart`, `NextParagraph` and their pairs); the heading pair is the
  same command as Ctrl+H, its second key (`TextJump.NextAlso`); the section's edges are Navigation, Start of the
  heading section and End of the heading section (`EditorApp.Places`); in a Markdown document the text leaves these
  keys to the window in navigation mode too (`AxKitTextBox.WindowTextKeys`, empty in any other), and the commands act
  only there (`Command.When`), so that elsewhere the keys reach the text. The notices' texts keep the bundle's paragraph keys. In code:
  `AxKit.Core/MarkdownSections` (the sections and the two places) and `MarkdownOutline` (the paragraph as a kind),
  pure and tested (`MarkdownSectionsTests`).
- AD-2.3a With word wrap off the view moves one character at a time as the caret passes the right or the left edge,
  never the Windows control's jump by a large part of the width (the maintainer's ask of 2026-11-30, bundle AX-8.9,
  `EditKeys.KeepView`); the caret never moves for it. Home on a long line shows its start again, and so does the left
  edge passed less than a view's width from the line's start. The step is the control's own, as Windows measures the
  font (a proportional font's is wider than its average character), and the view is measured again after each step,
  so the caret never ends outside it; a change of the window's size keeps it in view too.
- AD-2.4 Turning word wrap off and on keeps the caret where it was. (WinForms recreates the control's handle on that
  change and loses the position; the form saves `SelectionStart` and restores it, then scrolls to the caret.) F11
  writes the value into the theme file (TH-6.2); another editor window follows it when next activated, the caret kept
  the same way.
- AD-2.5 **Undo and redo** (the user's ask, 2026-10-21). The window keeps a history of its own of every change to the text since the file was opened in
  it: a run of typing is one step until a pause of a second or the caret leaves the run's end, a deletion the same;
  a cut, a paste, a Format (axJSON, AJ-2.3) and a reload from disk (AD-3.6) are one step each. **Ctrl+Z** takes the
  last step back and **Ctrl+Y** (or Ctrl+Shift+Z) puts it back, in Edit as Undo and Redo; the caret goes to where
  the change was (after the text put back: where a run of typing began, after a deletion restored), and the one
  announcement is "Undone" or "Redone", "Nothing to undo" or "Nothing to redo" at the ends (the line is read on
  demand through Go to line, AD-6.4). Save does not clear the history, so a save can be undone past; Open, New and
  the window's close end it: nothing reaches back into an earlier file, window or session, which is the user's
  rule. The history is pure code, `AxKit.Core/EditHistory`, tested: each step holds the changed span's position, the
  text removed and the text inserted, found from the text before and after a change by the common prefix and
  suffix, the caret settling which of equal places it was when the texts allow several ("a" typed next to an "a");
  a change made by a typed key (a character, Backspace, Delete) at the open run's caret joins the run, any other
  change (a paste, a cut, a command, a reload) is a step of its own and closes the run; the step is applied back
  through the selection (`Select` and `SelectedText`, as Format is), so that NVDA hears nothing but the
  announcement and the control's own undo stays coherent. The history is bounded by the size of its deltas, a few
  megabytes, the oldest steps dropped first. An undo is a change: the unsaved mark stays until the next save.
  The next change after an undo empties the redo side, so what an undo took back can be gone: an AI assistant's run
  of Actions, Undo through axKit Tools asks the user first, and so does its run of Session, New, before the window's
  own question about unsaved changes; Redo and the other edits run unasked, since Ctrl+Z takes them back (bundle
  `docs/axKit/mcp.md` MC-7.0). A tool's unasked edit, like the user's own next key, empties the redo side, so what
  the user had undone and not redone is gone; Ctrl+Z takes back the tool's edit alone. axJSON is the same window
  (`TextEditorForm`).
- AD-2.6 The caret never moves except on the user's own command (AX-7.3): a save, a reload or a word wrap change
  leaves it where it was.
- AD-2.7 The font is the setting's (family, size, bold), the Windows system font when none is set; Ctrl+Plus and
  Ctrl+Minus change the size in steps and remember it (AX-8.2); Options, Font opens the Windows font picker (the only
  separate windows are the Windows pickers, AX-7.2).
- AD-2.8 A line break typed is said, "new line" (for every field, bundle AX-7.8 and B-18): Enter in the text, at the end of a line or in its middle, says
  "new line" through the window's one announcement, after NVDA's own echo of the word typed; the editor itself does
  nothing for it, since the bundle's edit control (`AxKitTextBox`, AD-2.1) says it in every window. Options, Text, Say
  new line turns it off and on for every window of axKit ("Say new line, not checked", "Say new line, checked"), kept in the theme
  file beside word wrap (theme.md TH-6.5). axRead's read-only text says nothing on Enter.
- AD-2.9 **Line numbers** (the maintainer's ask of 2026-12-30: "a setting that turns line-number announcements on and
  off", and "an on-demand key that always announces the current line number, whether or not the setting is on").
  Navigate, Say the line number (**Shift+F12**, Go to line's other form, bundle AX-8.18 rule 5: F12 shows the field
  that names the line, Shift+F12 says it with no field) says "Line 12 of 40" whatever the setting, the file's lines
  counted as the status bar counts them (`Position`), never the wrapped rows; the same in axJSON and axRead (the
  shell's, `EditorKeys.SayLine`), where axRead's l says it too (AP-2.3). Options, Text, Say line numbers, off at
  first, kept in the editor's settings file (`sayLineNumbers`, AD-8): while on, a key of the user's that takes the
  caret to another line of the file (the arrows, Page Up and Page Down, Ctrl+Home and Ctrl+End, the line, paragraph
  and heading keys, the jumps and places, Find next and Find, from a key, the menu or the palette) is followed by
  "Line 12", once the keys have stopped for the bundle's gap of a run (`KeyRun.GapMs`, 200 ms, the pause after which
  a list says the row it rests on, AX-7.14), so that a held arrow or a quick run of them says the last line alone.
  The words are a notification that does not interrupt (UI Automation's processing "all"): NVDA says them after its
  own reading of the line, never cutting it off. Nothing is said on a key that changes the text (a character typed,
  Enter, Backspace, a format command, a move: each has its own words), on a key that leaves the caret on its line, on
  a move the window makes itself (a reload, Undo, a save), after Go to line, whose "Line 12 of 40" says it, or while a
  notice shows. Turned over from the command palette it says "Say line numbers, checked" or "Say line numbers, not checked",
  as every toggle of a setting does (the window base's); from the menu the item's check shows it.

### AD-3 Files

- AD-3.1 Reading: the bytes are decoded as UTF-8 with a byte order mark, UTF-16 little or big endian with a mark,
  otherwise UTF-8 when the bytes are valid UTF-8, otherwise the system code page (`Encoding.Default` is UTF-8 in
  .NET; the ANSI page comes from `CodePagesEncodingProvider`, built into .NET, no package). When the system page is
  UTF-8 itself (Windows' "Use Unicode UTF-8 for worldwide language support" option), Windows-1252 is used instead:
  the bytes were just found not to be UTF-8, and decoding them as UTF-8 would replace every non-ASCII byte.
- AD-3.2 The encoding and whether there was a mark are remembered with the document and shown in the status bar
  ("UTF-8", "UTF-8 with BOM", "UTF-16 LE", "Windows-1252").
- AD-3.3 Writing: the text goes back in the remembered encoding, with the mark when there was one. A new document is
  UTF-8 without a mark.
- AD-3.3a A character the file's encoding cannot hold. A file read in a Windows code page (AD-3.1)
  holds only that page's characters; one typed or pasted from outside it (an arrow, an emoji, a letter of another
  script) would be written as a question mark, or as a letter that looks like it, without a word. Before a save the
  text is checked against the encoding (`TextDocument.Holds`: it comes back the same from its bytes; UTF-8 and
  UTF-16 hold everything). When it does not fit, nothing is written and a notice asks, "Save as UTF-8?": it names
  the encoding, the first character that does not fit and its line, and what would happen; **Save as UTF-8**
  (Enter) writes the file as UTF-8 without a mark, its line ending kept, and the status bar says "UTF-8" from then
  on; **Cancel** (Escape) writes nothing. Asked once per save; after Save as UTF-8 the document is UTF-8. The item
  apps' files (axList, axTemplate, the reports list) are written by axKit, not typed into: a file of theirs found
  in a code page that cannot hold the new text is written as UTF-8 without a question (`Changes`, tested).
- AD-3.4 Line endings: the file's first line ending (`\r\n`, `\n` or `\r`) is remembered and used for every line on
  save; a file with none keeps `\r\n`. The status bar shows it ("CRLF", "LF"). A lone LF or CR in the text (pasted
  from a Unix clipboard) goes out as the file's ending too (`TextDocument.ToBytes`, tested), so that a CRLF file
  never gains bare LFs.
- AD-3.5 Save writes the file in place (as Notepad does) and then reads its last write time, which Ctrl+S and the
  close check compare against (AD-3.6). Save as asks for a path with the Windows file picker, then saves and renames
  the document (title, editor name, status bar) once the write has succeeded; a write that fails is the error notice
  and the document stays as it was.
- AD-3.6 Changed on disk: the file's last write time is compared with the one remembered when the window becomes
  active again (`OnActivated`, but not as one of the Windows dialogs closes, which activates the window before Save as has
  written; nothing is watched or polled while it stays active, since the user leaves it to let
  another program, Claude, work and comes back) and at the moment of saving. Back in the window with no unsaved
  changes and a changed file, the editor reloads it, keeps the caret on its line and column (on a line that got shorter, at its end, never
  between a CR and its LF: `TextLines`, tested), and says "Reloaded,
  <name> changed on disk"; a reload that cannot read the file (another program still holds it) is the error notice
  with the text kept; that same file is not tried again on coming back to the window, and Save then asks as for
  any changed file, since what is on disk is not what the window holds; with unsaved changes it says once, until the file changes again,
  "<name> changed on disk; Save will ask". Save with a changed file asks through a notice ("<name> was changed by another program since you
  opened it. Write over it, or reload it and lose your changes?") with Write over (Enter), Reload and lose mine, and
  Cancel (Escape); Reload drops the unsaved text and reloads with the caret kept, saying "Reloaded". A file that was
  not there when its path was opened (AD-3.7: an empty document of that name, which the first save creates) and
  that another program has made since is a changed file too: reloaded on coming back with nothing unsaved, and
  asked about at the save, "<name> was made by another program since you opened it. …". No merging,
  which is git's work, and no deleted-file case (a file that is gone is simply not compared). The same in axJSON,
  the same shell. This goes when the open file is held ("In 7"; decided 2026-12-31, not built).
- AD-3.7 A file over 32 MB is refused with a notice, since the EDIT control stops being usable long before that, and
  so is a file that is not text: one whose decoded text holds a NUL character (a PNG, UTF-16 without a mark), since
  the EDIT control keeps only the text before the first NUL and a save would write that truncation back. A file that
  cannot be opened (over the limit, not text, locked, no permission) is reported in a notice (the limit's names the
  size in bytes and the limit, without an app's name, since the reader is every editor's) and the window stays
  open with an empty, untitled document, so that Save cannot write the empty editor over the file (Save as names a
  new one). A missing file opens as an empty document of that name, created by the first save.
- AD-3.8 Open, New and Exit check for unsaved changes first (AD-6.1).
- AD-3.9 All of this is pure code in `AxKit.Core/TextDocument` (shared with axJSON; bytes in, text plus encoding plus line ending out,
  and back), unit tested for every encoding and line ending case, with the window only calling it.

### AD-4 Commands and menus

- AD-4.1 File, shaped as axChatCloud's Session menu: New (Ctrl+N), New window (an empty document in a new
  window of the app, this window left as it is, the viewer's Session menu's shape, AP-3.2; no key: Ctrl+N is the key that
  makes a new one of what the window holds, bundle AX-8.18), Open… (Ctrl+O), Open recent file ▸ (the last ten
  files opened or saved under a name, newest first, those that still exist, kept in the settings, each as its number, a
  full stop, the file's name and its full path, "1. notes.md (C:\notes\notes.md)", the Window menu's shape, AX-9.5; never the
  start's file of a window a run through axKit Tools started, nor a file such a start handed over to an open axRead
  window, since the user's own hands did not name it, and Recently closed names neither when the window leaves it or
  closes, bundle docs/axKit/mcp.md MC-7.0; choosing one opens it
  in this window after the unsaved-changes question; "No recent files", an item that does nothing, when there are
  none, AX-9.5); then Save (Ctrl+S), Save as… (Ctrl+Shift+S), where every Windows program has them (the standard
  order of a File menu, shared with axChatCloud's Session menu, whose Save slot is empty); then Show current file in ▸
  File Explorer (no key; the file selected in File Explorer, one of the system's own windows; "No file yet" on
  Untitled, "File missing" when the file is gone, bundle AX-9.10), axChatCloud (Claude in the file's folder), axTerminal (a shell in the file's folder,
  docs/axTerminal/SPEC.md AT-1.5) and axFile (the file's folder listed with the file selected, docs/axFile/SPEC.md AF-1.3), the bundle's one
  submenu (AX-9.10); then Exit (Alt+F4).
- AD-4.2 Edit: Undo (Ctrl+Z) and Redo (Ctrl+Y) over the window's own history (AD-2.5), then Cut, Copy, Paste,
  Select all (the control's own, listed for discoverability), New section or list item (Ctrl+Enter, AD-12.8), Format ▸, the format commands of AD-12, and Insert template ▸, the templates of AD-13.
  Navigate (as axChatCloud's): Find… (Ctrl+F), Find next (F3), Find previous (Shift+F3), Go to line… (F12), Say the
  line number (Shift+F12, AD-2.9), then the
  submenus Next and Previous with one item per kind of section 9, made from the key pairs of the table: the kind's
  name with NVDA's letter as the mnemonic ("Heading", "Heading level 1" to "6", "Link", "List", "List item", "Block
  quote", "Table") and the key, Ctrl+letter under Next and Ctrl+Shift+letter under Previous (AD-5, §9).
- AD-4.3 Options, as axChatCloud's: every setting lives in the submenu for what it is about, none outside one. Text ▸:
  Word wrap (checked; F11), Say line numbers (AD-2.9), Font…, Larger text (Ctrl+Plus), Smaller text (Ctrl+Minus), Windows text size.
  The update check at start is the bundle's, at the end of Options with the other settings of all of axKit (bundle
  AX-3.1, AX-9.1). Developer ▸: Open settings file (axDown.json, written first, in a new axJSON window; the window base's
  `OpenSettingsFile`, the same in every window). Copy diagnostics (AD-11) is Help, Diagnostics, the bundle's (AX-9.1).
- AD-4.4 Help: Command palette (F1), Keyboard shortcuts (no key), User guide, Markdown resources ▸ (Markdown basics, `https://commonmark.org/help/`;
  GitHub Flavored Markdown, `https://github.github.com/gfm/`; in the browser), as axChatCloud's Help has Claude Code
  resources; the app's own items only.
- AD-4.5 The bundle's menus, the same in every window (bundle AX-9.1): the settings of all of axKit at the end of
  Options; Window, with Open windows (the other open axKit windows, most recently used first), Recently closed (the
  last ten files and folders any axKit window held, AX-9.4; axDown adds its file when the window closes or opens
  another) and Close all windows (every axKit window closes as on Alt+F4, asking about unsaved changes where there
  are any); axKit, with the bundle's apps, Claude (the bundle's AI help in one submenu) and axKit Tools; and in Help
  the bundle's items: Check for updates (axKit n) and, while a newer release is known, Update to axKit n, as
  axChatCloud has them (FR-1.10 there, the bundle's `Updater`, AX-3: I accept all terms, install and restart, I accept
  all terms, install and close, Open release page, Later; one progress bar for the download and the in-place
  install, Cancel during the download; after I accept all terms, install and restart axDown starts the new version
  itself, on the file or empty), and About, the bundle's sections (AX-9.9: Version, Licence, Attribution, axKit
  guide, axKit on GitHub). Enter on a window brings it to the front, on a closed file opens it in a new window.
- AD-4.6 Every menu item has a mnemonic and a shortcut or a shortcut text (AX-7.1); the Window menu's items,
  made when it opens, have their number as the mnemonic and no shortcut.

### AD-5 Keys

Every key is bundle-wide (the same in every window of axKit, `AxKit.Forms/BundleKeys`) or window-specific
(`axDown/AxDownKeys`) (AX-8). The table is the spec of `AxDownKeys`; the F1 text reads from it.

Bundle-wide (AX-8.2): F1 and Ctrl+Comma the command palette with the keys (AX-10); Tab, Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab and F6 move between the window's
controls (in axDown the editor, and the field under it while Go to line or Find shows: Ctrl+Tab and F6 go to the
field and back, "Between the text and the field under it", and with no field under the text they give the edge sound; in a notice they move between its text, field
and buttons); Ctrl+F find, F3 and Shift+F3 next and previous; Ctrl+S save; Ctrl+Plus and Ctrl+Minus text size; Enter
and Escape on a notice; Ctrl+Enter, the main action (AX-8.10), in the text a new section or list item (AD-12.8; never a line break), in the field under it the edge sound; Page Up and Page Down one screen in an edit control; Ctrl+Up and Ctrl+Down the previous and
next line, Alt+Enter and Alt+Shift+Enter a new line after the paragraph and at the end (AD-2.3, AX-8.19); Ctrl+Space
edit mode or navigation mode (AD-5.3); Alt+F4 exit; Alt and F10 the menu. The bundle's Ctrl+Shift+Up and Down and
Ctrl+Page Up and Down, by paragraph in every other text, go by heading and heading section in a Markdown document
here (AD-2.3b).

Window-specific: Ctrl+N new document; Ctrl+O open; Ctrl+Shift+S save as; Ctrl+Z undo, Ctrl+Y or Ctrl+Shift+Z redo (AD-2.5); F12 go to line; Shift+F12 say the line number (AD-2.9); F11 word wrap;
Ctrl+H heading, Ctrl+1 to Ctrl+6 a heading of that level, Ctrl+K link, Ctrl+L list, Ctrl+I list item, Ctrl+Q block
quote, Ctrl+T table, Ctrl+P paragraph, each the next one, and with Shift the previous one (section 9); Ctrl+Shift+Down
and Ctrl+Shift+Up the next and previous heading, Ctrl+Page Up and Ctrl+Page Down the heading section's first and last
line (AD-2.3b); Ctrl+B bold, Shift+Alt+Right heading deeper and Shift+Alt+Left heading shallower (AD-12); Alt+Up and
Alt+Down the line, Shift+Alt+Up and Shift+Alt+Down the heading section, Alt+Page Up and Alt+Page Down the line to its
section's top and bottom, Shift+Alt+Page Up and Shift+Alt+Page Down the section first and last among its level,
Alt+Right and Alt+Left a list item deeper and shallower (AD-12.7).
Everything else in the editor is the control's own: arrows, Home, End, Ctrl+Home, Ctrl+End, Ctrl+Left and
Ctrl+Right by word, Shift with any of them to select, Ctrl+A, Ctrl+C, Ctrl+X, Ctrl+V, Delete, Backspace,
Ctrl+Backspace, Tab (types a tab), Enter (a new line).

- AD-5.1 In an EDIT control Ctrl+H, Ctrl+I, Ctrl+J and Ctrl+M arrive as the characters Backspace, Tab, line feed
  and Enter. A handled key sets `SuppressKeyPress`; a key in that group that axDown does not handle is swallowed
  the same way, so that Ctrl+M never inserts a line.
- AD-5.2 NVDA's own key combinations are never intercepted; no global hook (AX-7.4).
- AD-5.3 **Ctrl+Space, edit mode and navigation mode** (bundle-wide, AX-8.13; the user's ask of 2026-11-15: Ctrl+key
  jumps in edit mode, and plain keys to navigate and select). The text
  starts in edit mode, as above. Ctrl+Space says "Navigation mode": the letters of the Ctrl jumps of section 9 move
  without Ctrl, h and Shift+H heading, 1 to 6 (Shift with them back) a heading of that level, k link, l list, i list
  item, q block quote, t table, p paragraph, spoken as the Ctrl keys' jumps are; the Ctrl keys still work; the arrows, Home, End,
  the page and paragraph keys move and with Shift select; Ctrl+C and Ctrl+A act; a key that would change the text
  changes nothing and the file stays unchanged (no star in the title): a plain key that would type (a letter that is
  no jump, a digit, Space, a sign) plays the wooden bonk of a key with no command, and Enter, Tab, Backspace, Delete,
  Ctrl+V, Ctrl+X, Ctrl+Z and Ctrl+Y play the edge sound. A letter that jumps gives a high tick first, and a low buzz
  in its place when there is nothing of its kind to go to (the three sounds are the bundle's, AX-8.13). Undo, Redo, Cut, Paste and an app's command
  (axJSON's Format) from the menus play the edge sound and say "Navigation mode: press Ctrl+Space to edit" (bundle
  AX-8.13, the same when axKit Tools run one). The status bar's left part ends in
  ", navigation mode" (AD-9). Ctrl+Space again says "Edit mode". The mode is not remembered: every window starts in
  edit mode, and New and Open keep the mode the window is in. axJSON is the same shell (its letters k, j, l, i, e);
  axRead's text is read only, and Ctrl+Space there says "Read only: there is no edit mode here".

### AD-6 Notices and questions

All through the bundle's `OverlayPanel` and `ControlArea` (AX-6.4, AX-7.2): drawn in the window over the editor,
never a separate window.

- AD-6.1 Unsaved changes: "Save changes to notes.md?" with Save (default), Don't save and Cancel; before New, Open and
  Exit, and when Windows closes the window. Save with no name yet opens the file picker first. Cancel on the way out
  after I accept all terms, install and restart keeps this window on the old program file and says "Update installed. It starts with the
  next axDown" (AX-3.2); a later Exit does not start the new version as if the restart had been chosen.
- AD-6.2 Changed on disk (AD-3.6); file errors (AD-3.7); the update notice (AX-3); Keyboard shortcuts; User guide;
  About. In the text of any of them, the navigation keys of section 9 work as in the editor (bundle AX-7.2).
- AD-6.3 Find: the notice with the field "Text to find" (as axChatCloud's); Enter finds the next match from the caret,
  wrapping once at the end, selects it and returns the focus to the editor, where NVDA reads the selection's line.
  "Not found" is spoken when there is none. F3 and Shift+F3 repeat without the notice. The status bar's line and
  column follow every match, whatever opened the notice and whatever answered it (a key, the menu, the command
  palette, a run through axKit Tools): the notice's Find next is the window's own find (`TextEditorForm.FindInEditor`).
- AD-6.3a Find first (Navigate menu, no key): the same notice, but its Find next searches from the top of the file,
  so the first place the text stands is found wherever the caret was; "Not found" leaves the caret where it was; F3
  goes on from the match. A run through axKit Tools runs it with its text (docs/axKit/mcp.md MC-7.9).
- AD-6.4 Go to line: a field in the question area under the editor, named "Go to line (now line 12, column 4)";
  Enter moves the caret to the start of that line (clamped to the last) and says "Line n of m", or "Not a line
  number" when the text is not a number, the caret staying; Escape cancels; the name is how the position is read on
  demand (G4), and the status bar carries it too (AD-9).

### AD-7 Announcements

On opening, NVDA speaks the window ("README.md, axDown, <full path> (axKit Tools: none) window"), then the field ("README.md edit multi line"): the
window has the accessible role Window, as axChatCloud's has, so that NVDA names it; nothing of axDown's own is spoken
then. Afterwards, spoken through one UI Automation notification on the editor (AX-7.3), and only these: "Saved" (after a save and
after Save as); "Reloaded, <name> changed on disk" and "<name> changed on disk; Save will ask" on coming back to the window, "Reloaded" after Reload and lose mine (AD-3.6); "Not found" (find); "Line n of m" after Go to line, or "Not a line number", and after Say the line number (AD-2.9); "Line n", while Say line numbers is on, after a key that took the caret to another line, not interrupting (AD-2.9); "Word wrap, checked" / "Word wrap, not checked"; "Say line numbers, checked" / "Say line numbers, not checked"; "Undone", "Redone", "Nothing to undo", "Nothing to redo" (AD-2.5); "Text size n"; "No file yet" (Show current file in on Untitled);
"Install, heading level 2" after a heading jump, "No next heading" / "No previous heading" when there is none;
a template's name and "inserted", "Link inserted" (AD-13); "List item added" and "Section added, heading 2" after Ctrl+Enter, and before the first heading the edge sound alone (AD-12.8); the format commands' sentences, "Heading 2", "No heading", "Bold on", "Bold off", "List item on, 3 lines" and their like (AD-12);
the moves' sentences, "Moved below line 12", "2 lines moved above line 4", "Moved below the heading Results", "Moved first, above the heading Install", "Moved to the top of the section Notes", "Level 2", "List item", "Plain line", "Section at heading 3", and where nothing moves, after the edge sound, "The first line: nothing moved", "The last of its level here: nothing moved", "Plain line: nothing changed" and their like (AD-12.7);
a paragraph's first line after Ctrl+P, "No next paragraph", and the heading or the line Ctrl+Page Up and Ctrl+Page Down reach (AD-2.3b);
"Navigation mode" / "Edit mode" on Ctrl+Space, and "Navigation mode: press Ctrl+Space to edit", after the edge sound, for a menu command that would change the text in navigation mode (AD-5.3);
after Copy or Cut of selected text, the word and how the text begins, "Copied: The quick brown fox, and 40 more words.", "Cut: one two." (bundle AX-7.3d). Opening a file speaks nothing of its own: the focus arrives in the editor and NVDA reads
its name (the file's) and the first line.

### AD-8 Settings

`%APPDATA%\AxKit\axDown.json` through the bundle's `SettingsFile` (AX-5): `fontFamily` (null = system), `fontSize`
(0 = system), `fontBold`, `recentFiles` (the last ten files opened or saved under a name, newest first, AD-4.1), `sayLineNumbers` (Options, Text, Say line numbers, false at first, AD-2.9), `window` (placement). The update check is not here: it is the bundle's, `checkForUpdates` in `bundle.json` (AD-4.3); an older `axDown.json`'s `checkForUpdates` is read once. A plain class,
`EditorSettings`, in `AxKit.Core` (shared with axJSON, each editor app with its own file), with the sanity checks after loading as `AppSettings` has.
Word wrap is not here: it is the bundle's, `display.wordWrap` in the theme file (`docs/axKit/theme.md` TH-6); a `wordWrap` key left from an earlier version is ignored.

### AD-9 Status bar

Two labels through the bundle's `StatusLayout` (no `Spring`, fixed widths when the texts do not fit, as axChatCloud's
§6.2): the left one the document's state ("notes.md", "notes.md, unsaved changes", and ", navigation mode" at the end while the text is in navigation mode, AD-5.3), the right one "Line 12,
Column 4 · UTF-8 · CRLF", updated on caret moves (the file's lines counted by scanning the text 300 ms after the last key, `Position`, since `EM_LINEFROMCHAR` counts wrapped rows while word wrap is on). NVDA
reads it with NVDA+End (NVDA+Shift+End in NVDA's laptop layout); nothing is spoken automatically.

### AD-10 Title

`notes.md, axDown, C:\work\notes.md`: the file's name, the app, the full path (the maintainer's word of 2026-11-26,
bundle AX-9.6). With unsaved changes the star stands before the path: `notes.md, axDown, *C:\work\notes.md` (the
Notepad convention, AD-D5); an untitled text is `Untitled, axDown`, `*Untitled, axDown` once changed.

### AD-11 Errors and diagnostics

As axChatCloud's FR-13: an exception in a handler is logged to `%LOCALAPPDATA%\AxKit\logs\axDown.log` and shown as a
notice; Help, Diagnostics, Copy diagnostics puts the version, the paths and the log's tail on the clipboard.

### AD-12 Format

The maintainer's ask of 2026-11-22: heading toggles and other Markdown editing quick keys. The commands, the keys
and what is said are the assistant's recommendations, taken on his word in his absence; they are open to his word
and his ear (AD-12.6).

- AD-12.1 **Where.** Actions, Format: a submenu, after Undo and Redo. Every item is in the command palette. Each
  acts where the user is, on the caret's line or on the selection, and each is a **toggle**: chosen again on the
  same text, it takes the format away. A change is one undo step (AD-2.5), and one sentence is said. In navigation
  mode nothing changes: the edge sound and "Navigation mode: press Ctrl+Space to edit" (AD-5.3).
- AD-12.2 **Headings**, on the caret's line. Heading 1 to Heading 6 make the line a heading of that level or change
  its level, said "Heading 2"; on a heading of that very level the number signs go, said "No heading". Heading
  deeper (Shift+Alt+Right) adds a number sign: a plain line becomes a heading of level 1, a heading goes one
  level deeper; at level 6 nothing changes, the edge sound and "Heading 6". Heading shallower (Shift+Alt+Left)
  takes one: a heading of level 1 becomes a plain line, "No heading"; on a plain line the edge sound and "No
  heading". The caret keeps its place in the line's words. On an underlined (setext) heading, on its words or on its
  underline, the commands know its level (1 for "===", 2 for "---"): a new level rewrites it as a heading of number
  signs of that level, its lines of words joined by a space and its underline taken away ("Title" over "-----",
  Shift+Alt+Right: "### Title"), and no level takes the underline away and leaves the words as they were; one change,
  so one step for Ctrl+Z. From the underline the caret goes to the words' start, or
  with no level to their end. An underlined heading inside a list item is known too, and keeps its item: "- Title"
  over "  ---", Heading 3, is "- ### Title". On a list item's own line the number
  signs are read and written after its marker, and on a block quote's line after its "> ", so that the item stays an
  item and the quote a quote: "- ### Title", Heading 3, is "- Title"; "- Title", Heading 2, is "- ## Title"; "> Title",
  Heading 2, is "> ## Title". Every heading command reads its result
  again: where the line would not come out as a heading of the level said with its words, or a list item's line would
  no longer open its item, or would still be a heading
  after No heading (an underline taken away under which a rule or another underline would underline the words
  again), nothing changes, the edge sound, and "It would still read as a heading: nothing changed" or "It would not
  read as heading 2: nothing changed"; a number sign at the end of the words is written "\#", so that it stays a word
  and is not taken for the heading's closing marks ("Title #" over "===", Heading 2: "## Title \#"). Some lines
  are left as they are, with the edge sound: a line of code, a fence's own line
  among them ("Not on a line of code: nothing changed"), whose marks would end the code; a task's line, "- [ ] task"
  ("Not on a task's line: nothing changed"), whose marks would come before the box and end the task; a line of the
  front matter or of a comment ("Not in the front matter: nothing changed", "Not in a comment: nothing changed"); and a list item or a line of code inside a block quote, "> - item" ("Not on a list
  item in a quote: nothing changed", "Not on a line of code in a quote: nothing changed"), since a quote's lines are
  not read as holding items, and the marks would come before the item's marker. The quote's lines are read together,
  their signs taken off, so that every line of a fence inside the quote is code, and "2." under a quoted paragraph,
  which continues it, is no item.
- AD-12.3 **Bold** (Ctrl+B), **Italic** and **Code**: two asterisks, one asterisk, or a backtick on both sides of
  the selection (without the blanks at its ends); with no selection, of the word the caret is in or at an end
  of; in no word, the empty marks with the caret between them, to type into. Said "Bold on", "Bold off", and the
  same for Italic and Code. Bold and italic together are three asterisks, and each comes off alone. A selection
  that takes the marks in and one that leaves them out are the same thing. Code around text that holds a
  backtick is two backticks. After the change the caret is where it was in the words, or after the selection's
  text; nothing stays selected.
- AD-12.4 **List item** and **Block quote**, on the caret's line or on every line the selection touches (a
  selection that ends at the start of a line does not touch that line). List item puts "- " before each line's
  words, after its indentation, and takes "- ", "* " or "+ " away when every such line is an item already. Block
  quote puts "> " at each line's start and takes it away when every line is quoted. Empty lines are not counted:
  a list leaves them empty, a quote gives them its sign alone so that it stays one quote. Said "List item on",
  "Block quote off", and for several lines the count after it, "List item on, 3 lines".
- AD-12.5 **Keys** (`AxDownKeys`): Ctrl+B bold, as in every editor; Shift+Alt+Right and Shift+Alt+Left heading
  deeper and shallower, the keys Word has for a heading's level. The letters of the kinds are the jumps of
  section 9 (Ctrl+H, Ctrl+I, Ctrl+K, Ctrl+L, Ctrl+Q, Ctrl+T, Ctrl+P, Ctrl+1 to Ctrl+6, and Shift with them), so the
  other commands have no key and are reached by Alt+A, F and the item's letter, or by the palette. Alt with Up, Down,
  Right, Left, Page Up and Page Down, and Alt+Shift with Up, Down, Page Up and Page Down, are the moves (AD-12.7);
  Alt+Shift with Right and Left stay a heading's level.
- AD-12.6 **In code.** Each command is a pure function of `AxKit.Core/MarkdownEdit` from the text and the caret or
  the selection to one change (`MarkdownEditTests`); `AxDownApp` gives them to the editor shell as its
  `EditorApp.Format` (`EditorChange`), and the shell holds the submenu, the undo step, the refusal in navigation
  mode and the saying, for every editor that names format commands. **Open, for the maintainer:** the three keys;
  whether Italic, Code, List item and Block quote should have keys at the cost of others; the words "on" and
  "off". The templates he asked for with this one are AD-13; axJSON's own format commands, if
  any are wanted beside Format, are not.
- AD-12.7 **Moves** (the maintainer's rules of 2026-11-30: "Alt+arrow acts on the unit, Alt+Shift+arrow on
  its parent"; Actions, Move, after Format). Each is one undo step and one sentence, and only that: a move that
  takes the caret onto a heading's line plays no heading sound; the caret moves with what it
  was in, at its place in the line, and a selection a line move moved is selected again, on the same characters, its
  active end where it was; in navigation mode nothing changes, as for Format (AD-5.3); where nothing can
  move, the edge sound and the sentence why, and nothing changes. The line breaks stay where they are, so a last line
  without one keeps that and a CRLF file stays CRLF. **A move never changes what the text means** (`AxKit.Core/MarkdownMoveCheck`): every move's result is read once more, and where a line
  it does not move as its own would read otherwise (an item, its kind of code, a heading's underline, a line hidden in
  a comment or in the front matter), a heading would change its level or its words or a new one would appear, or the
  moved list item would not be an item at the level said with every line under it still under it, or a line after
  the moved item's own lines would change its items (deeper, none may; shallower, the lines that were under its old
  parent after it come under it, as the move says), the move is refused: the edge sound, nothing changed, and the
  reason, "It would read as the words above it: nothing changed", "It would underline the words above it as a
  heading: nothing changed", "Line 7 would read as code: nothing changed", "Line 2 would no longer be in the front
  matter: nothing moved", "Line 4 would go under another item: nothing changed", "The heading Title would change;
  written with number signs it would not: nothing moved" (an underlined heading's reason names the remedy; a heading
  with no words is "an empty heading"). A line move's own lines may change (a line moved into a code block is code
  there); a section's lines and a list move's lines may not. A line that is blank before and after is compared for
  code only where it enters or leaves a fence: the blank lines after indented code are not of it (CommonMark), so a
  section that ends in indented code moves like any other. Each move
  reads its text once and its result once (a move on docs/axKit/SPEC.md, 2,717 lines, took about 13 ms).
  - **Alt+Down** and **Alt+Up** move the logical line (everything between two line breaks, never a wrapped row of
    it), or every line a selection touches (a selection that ends at a line's start does not touch that line), below
    the next line or above the one before: "Moved below line 12", the passed line's number now; "3 lines moved above
    line 4"; at the ends "The last line: nothing moved", "The first line: nothing moved". A line inside a fenced code
    block never leaves it: at the block's edge "The top of the code block: nothing moved" or "The bottom of the code
    block: nothing moved". A setext heading's lines, its words and its underline, move as one and are passed as
    one, so that a move never parts a heading from its underline; the sentence counts the lines the caret or the
    selection touched, and names the passed heading's first line going up and its underline going down. Where passing a setext heading alone would join the moved line to its words and a blank line is above the
    heading, the blank line is passed with it, so that the line joins the paragraph on the far side, as it would past a
    heading of number signs in two steps ("Run it." over a blank line and "Usage" over "-----", Alt+Down: "Moved below
    line 7", the underline's number now).
  - **Shift+Alt+Down** and **Shift+Alt+Up** move the heading section the caret is in (the innermost: inside a level 3
    heading's text, that level 3 section), with everything it holds, past the next or the previous section of the
    same level under the same heading of a higher level: never into a deeper level, never out of its parent. "Moved
    below the heading Results"; with none that way "The last of its level here: nothing moved" or "The first ...";
    before the first heading "Not under a heading: nothing moved". Each section's blank lines after its last line
    with text stay where they are, between the sections, so the spacing does not travel.
  - **Alt+Page Up** and **Alt+Page Down** move the line (or the selection's lines) to the top or the bottom of what
    is under its heading, up to the next heading of any level, so that it stays under the same heading: above the
    first line with text there, or below the last. "Moved to the top of the section Notes" (before the first heading
    "of the text before the first heading"); there already, "At the top of the section Notes: nothing moved"; on a
    heading line, a setext heading's underline among them, "On a heading: nothing moved" (Shift+Alt+Page Up and Down
    move a section); the top is below a setext heading's underline. A line inside a fenced
    code block goes to the top or the bottom of the block's own lines: "Moved to the top of the code block";
    so does a line of the front matter, between its "---" lines, and of an HTML comment, between its opening and
    closing lines: "Moved to the bottom of the front matter", "Moved to the top of the comment".
  - **Shift+Alt+Page Up** and **Shift+Alt+Page Down** move the heading section first or last among the sections of
    its level under the same parent: "Moved first, above the heading Install", "Moved last, below the heading Notes".
  - **Alt+Right** and **Alt+Left** take the unit of the caret's line one level in or out, by what the line is
    (AD-D11; `MarkdownMove.Depth`), one undo step and one sentence each:
    - On a heading's line (a setext heading's underline among them), the heading and every heading of its section
      (up to the next heading of its level or a higher one) one level deeper or shallower: one number sign more or
      fewer; an underlined heading of level 1 or 2 changes its underline's character, and one of level 2 made deeper
      is written with number signs, its words on one line and the underline gone, as Shift+Alt+Right writes it. Said
      "Section at heading 3", the heading's new level. Where a heading of the section is at level 6, Alt+Right changes
      nothing, "A heading of level 6 in the section: nothing changed"; on a heading of level 1, Alt+Left, "Heading 1:
      nothing changed"; both with the edge sound. A shallower section takes the sections after it of its new level
      under it, as Alt+Left on a list item takes its siblings. Shift+Alt+Right and Shift+Alt+Left still change the
      one line's level alone (AD-12.5).
    - On a list item, the item's level, below. Alt+Left on an item of the first level makes it a plain line: its
      marker and the blanks after it go, and every line under it comes out with it by as many columns, its own items
      one level shallower, "Plain line". The items after it at its level stay, a list of their own after it. Where
      its words would join the item above it ("- a", "- b", "- c", Alt+Left on b: no blank line between them), "It
      would read as the words of the item above it: nothing changed"; where an item after it would no longer read as
      one ("1. a", "2. b", Alt+Left on a: "2." cannot start a list after a paragraph's line), the reason, as for
      every move.
    - On a plain line or a blank one, Alt+Right makes it a list item of the first level: the marker of the item of the
      first level the nearest line with text above it is in, when it is in one (the same bullet, an ordered list's
      next number, an unchecked box after a task's marker), at that item's indentation; else "- ". The line's own
      blanks in front give way to the marker, the caret keeps its place in the words, or stands after the marker on
      a blank line, and the lines of its paragraph after it become the item's words. Said "List item". Where it
      would not read as an item (an empty item or "2." right after a paragraph's line), the reason. Alt+Left on a
      plain line: "Plain line: nothing changed", with the edge sound.
    - On a line of code, the front matter, a comment, a table or a block quote nothing changes, with the edge sound:
      "On a line of code: nothing changed", "In the front matter: ...", "In a comment: ...", "In a table: ...", "In a
      block quote: ...". A line inside a list item that opens none is "Not a list item: nothing changed", as before.
  - On a list item, **Alt+Right** puts the list item the caret is on under the item above it at its level, indented to where that
    item's words start, CommonMark's content column (two spaces under "- ", three under "1. ", four under "-" and a
    tab: a tab counts to the next multiple of 4); **Alt+Left** puts it at its parent's indentation. Items with up
    to three spaces in front of the words of the item above are of its level (" * b" under "- a" is beside it). The
    lines under it (its nested items, its continuation lines) go along; Alt+Left also takes the siblings after it
    under it, as a word processor's outdent does, since they stay where they were and it comes out to its parent's
    level. They move with it by as many columns as its words stand further from its marker than its old
    parent's words from the parent's (none when the markers are of one width), so that each stands to its words as it
    stood to the parent's and reads as it read there, one level under it: "- a", "  1. b", "  2. c", Alt+Left on b, is
    "- a", "1. b", "   1. c". Said by the level it is at now, "Level 2". With no item
    above at its level "No item above it at its level to go under: nothing changed"; at the first level Alt+Left
    makes it a plain line (above). Only the indentation changes, at the item's own column: deeper puts the spaces in there and
    keeps the rest of each line, shallower takes out the columns just in front of it (a tab across that column
    written as its spaces), so each line keeps its own blanks and every character of the code under the item stays
    as it was; on a line that is no code, every tab of the blanks after that column is written as its spaces
    too, since a tab after the columns put in would still end at the same multiple of 4 and a child indented with a
    tab would be left behind by a move of three columns, and on the line of the item or of
    an item under it so are the blanks between its marker and its words, so that every item's words move by exactly
    the move's columns and the lines under it stay under it ("-", a tab and "```make" goes two columns deeper as "-",
    three spaces and "```make"); on a code line only the tabs in
    front of where its code starts are, the one across that column among them, as CommonMark reads it as spaces,
    except after a move of a multiple of four columns: then that tab ends at the same column relative to the code and
    stays a tab (after another move the code shown is the same, in other bytes); a
    line of code with blanks alone moves with the code, its blanks past the code's start being code. The items, their levels, the lines that go along and the code are one reading of the text's block
    structure that the navigation keys of section 9 share (`AxKit.Core/MarkdownBlocks`), so that a tab or
    a fence is read the same way by both. Code is found against the items it is under, as CommonMark does, at any
    depth (a Makefile's tab under an item of the second level among them): a fence indented up to three
    columns past the words of its item, or opened on the item's own line ("- ```make"), its code from the fence's indentation, or from the item's words, closed by a run as long of its character
    and, unclosed, ending with its item; three backticks with another backtick after them on the line are inline code,
    no fence; an indented code block four columns or more past them, never inside a paragraph, its code from four
    columns past them; an item whose marker five blanks or more follow starts with indented code, never a fence ("-",
    five spaces and "```"). A dash in code is no item. An ordered item that becomes the first child of
    its new parent is numbered 1, its "." or ")" kept, since CommonMark reads an ordered list under an item's words
    as a list only from 1 (the coordinating session's decision against "not renumbered", on the maintainer's
    return page). A number that gets shorter ("10." to "1.") takes as many spaces after it, so
    that the item's words move by the move's columns and the lines under it stay under it, a code block's bytes kept;
    where that would make five blanks after the marker (indented code), or the item has no words, its blanks stay and
    the item's words and the lines under it move by as many columns less. Alt+Left numbers the
    ordered sibling after it that it takes under it as its first item 1 the same way, its words where the move put them, since
    right under the item's words "2." would be read as their text; when the spaces would make five blanks,
    it stays as it is, and only where the result reads it as an item right under the moved one (not inside the moved
    item's unclosed fence). No other number changes.
  - In code: each move a pure function of `AxKit.Core/MarkdownMove` to one `MarkdownChange`, on the sections of
    `MarkdownSections` (`MarkdownMoveTests`: nested headings, a section at the end without a final line break, CRLF,
    a list with mixed markers, a fenced block with lines starting with #, the renumbered
    first child, tabs, a line at a code block's edge and a kept selection, code under
    an item of any depth, with generated nested lists whose every code line keeps its code through every depth
    change, a fence on an item's own line and a tab across the code's start, a tab after a marker, five blanks after
    it and whitespace-only lines of code, the generated lists with a tab in every place one can take, numbers of one,
    two and three digits, and setext headings; the unit's depth on a heading's section, an underlined heading, a
    plain and a blank line, an item of the first level, code, front matter, a table, a quote and every line of a mixed
    text both ways; `MarkdownBlocksTests` the shared reading; `MarkdownSectionsTests` front matter,
    comments, a heading under a list item and setext headings); `AxDownApp` gives them to the shell as
    `EditorApp.Moves`. **Open, for the maintainer:** the words; whether Alt+Page should go into deeper sections (now
    a line stays under its own heading); whether moving a list item should renumber the rest of an ordered list
    (only the first child is numbered 1 now).
- AD-12.8 **New section or list item** (Ctrl+Enter, axDown's main action, bundle AX-8.10 rule 3; the maintainer's
  ask of 2026-12-30, AD-D10). Actions, New section or list item, first after Undo and Redo, adds another of what the
  caret is in, as one undo step and one sentence; in navigation mode nothing changes, as for Format (AD-5.3). Its key
  acts while the text has the focus; in the field under it Ctrl+Enter is the edge sound. Save keeps Ctrl+S.
  - **On a list item** (on any line of it: its own, a continuation line, a line under it): a new item of the same
    list right after the item and everything under it (its nested items, its continuation lines), at its
    indentation and with its marker: "-", "*" or "+" as it is; a task's box unchecked, "- [ ] "; an ordered item the
    next number with the list's own delimiter, "." or ")", and the items after it in the same list numbered on so that
    the text reads in order, up to the first that already does (a number larger than the one before it); a number
    that gets longer ("9." to "10.") takes a space after it away where there are two, else the lines under it get a
    space more in front, so that they stay under it. The blanks after the marker are copied, so the words start at the
    same column (one space for an item with none or with five or more). In a loose list, a blank line between its
    items, the new item gets its blank line too. The caret after the new marker. Said "List item added".
  - **Otherwise, in a heading's section** (on its heading, in its text, in a code block or a table in it; on a blank
    line): a new heading of the section's level, of number signs (an underlined heading's section too), after the
    section, the innermost one the caret is in: after its last line with text, before the next heading of the same
    or a higher level, or at the end of the text. Where the file sets its headings apart with blank lines (a blank
    line after the section's heading or before the next heading), the new heading has one before it and one after it;
    otherwise none. The caret after the number signs and the space. Said "Section added, heading 2".
  - **Before the first heading**, on no list item (the front matter, a dash in it among them): nothing changes, the
    edge sound and nothing more, as the bundle's main action where a window has none.
  - In code: a pure function of `AxKit.Core/MarkdownContinue` to one `MarkdownChange` (`MarkdownContinueTests`), on
    `MarkdownBlocks`' reading and `MarkdownSections`' sections; `AxDownApp` gives it to the shell as
    `EditorApp.MainAction`. axJSON gives none, so its Ctrl+Enter still saves (AJ-2.2); the viewer has none.

### AD-13 Templates

The second half of the maintainer's ask of 2026-11-22, template injection, narrowed by him on 2026-11-23 to the
simple framework: a template put in with the caret placed, to be extended later. He chose the first templates: a
link, a table, a code block, and files of his own.

- AD-13.1 **Where.** Actions, Insert template: a submenu, after Format. Its items are the app's own templates, then
  the user's, made again each time the menu opens. Every item is a command, so the command palette lists them all:
  F1 and "template" shows every one, and a template's name finds it (his word: the command palette, typing "template"). No key of its own, and no text expander.
- AD-13.2 **What a template is.** Plain text, put in at the caret in the place of the selection, as one undo step
  (AD-2.5). Three marks, and nothing else to learn (`AxKit.Core/TextTemplate`):
  - `{caret}`: where the caret lands. The first one counts; without one the caret lands after the text.
  - `{selection}`: the text that was selected when the template was chosen; empty when nothing was.
  - `{clipboard}`: the clipboard's text at that moment; empty when it holds none. The clipboard is read only for a
    template that names it. (The assistant's reading of "templates can take clipboard contents as a passthrough";
    his to strike.)
  Every other character is the template's own, braces too. What comes in through a mark is put in as it is and
  never read for marks. Line endings become the edit control's.
- AD-13.3 **axDown's own templates.**
  - **Link**: `[{selection}]({caret})`. The selected words become the link's text and the caret waits where the
    address goes; with nothing selected the text is empty (his example).
  - **Table**: two columns and two rows, the caret in the first cell.
  - **Code block**: a fenced block with the selection inside it and the caret after it.
- AD-13.4 **The user's own** are axTemplate's (docs/axTemplate/SPEC.md TP-5): every template whose check for axDown, or for
  every axKit app, is on, by its name, in the order of the names, numbered in the menu as the recent files are.
  They are read off the UI thread as the window comes up and each time it is active again, and a template's file
  is read again when it is chosen, so that a change made in axTemplate a moment ago is in. Options, General,
  Templates in axTemplate opens axTemplate's browser, where templates are written and checked for an app. With
  none for axDown, the menu's last item says "No templates of your own for axDown yet" and does nothing.
- AD-13.5 **What is said.** The template's name and "inserted": "Link inserted", "Meeting notes inserted". NVDA
  reads nothing by itself when text arrives this way. In navigation mode nothing is put in: the edge sound and
  "Navigation mode: press Ctrl+Space to edit" (AD-5.3).
- AD-13.6 **In code.** The marks are filled by a pure function (`TextTemplate.Expand`, `TextTemplateTests`). The
  editor shell holds the menu, the reading of axTemplate's templates off the UI thread
  (`AxKit.Core/TemplateStore`), the undo step and the saying for every editor that names templates
  (`EditorApp.Templates`); axJSON has the menu with the templates checked for axJSON and none of its own yet. **Paused, his word:** placeholders to fill and a key that
  finds the next one, a form behind a template, a text expander.

## 5. User interface

```
| File  Edit  Navigate  Options  AxKit  Help                         |
| notes.md (multi-line edit, the whole file)                        |
|                                                                   |
| notes.md, unsaved changes | Line 12, Column 4 · UTF-8 · CRLF      |
```

Controls and accessible names: the editor `TextBox` named after the file; the `MenuStrip`; the `StatusStrip` with
two labels and no names (NVDA+End, or NVDA+Shift+End in NVDA's laptop layout, reads the text); notices and the question area as the bundle's (AX-6.4). Minimum
size 500×300; the system font and colours, light or dark as Windows is (AX-7.7).

## 6. Architecture

```
src/AxDown/        class library (net10.0-windows): AxDownApp (Run, and axDown's EditorApp record), AxDownKeys,
                   HelpText (F1 text, the embedded user guide); references AxKit.Core, AxKit.Forms
src/AxKit.Forms/    TextEditorForm (the window), EditorApp, EditorKeys, EditorHost: the text editor shell, shared
                   with axJSON (AX-6.2, AX-6.3)
src/AxKit.Core/     TextDocument (read and write with encoding and line ending), EditorSettings and MarkdownOutline,
                   axDown's pure code, shared (AX-6.3); tests in tests/AxKit.Tests
docs/axDown/       this spec, user-guide.md (embedded, Help, User guide), nvda-test-plan.md
```

Shared pieces axDown uses (AX-6): `OverlayPanel` and `Notice`,
`ControlArea` (the Go to line field), `EditKeys` (the page and paragraph keys), `Announcer`, `StatusLayout`, the font handling, `Sounds` (the notice chime),
`BundleKeys`; from `AxKit.Core`: `SettingsFile`, `AppPaths`, `Log`, `Updater`, `BundleInfo`.

Data flow: `TextDocument.Read(path)` gives text, encoding, mark and line ending; the form puts the text in the
control; `document.Write(path, text)` writes it back with the encoding, the mark and the line ending it was read with. No background thread: files
are read and written on the UI thread (a 32 MB file is the ceiling, AD-3.7).

## 7. Design decisions

- **AD-D1 The EDIT control, not RichTextBox.** It is the control axChatCloud already proved with NVDA; RichEdit reads
  differently, wraps differently and would invite formatting. The known costs (re-wrap near the top of a large text,
  one-level undo) are accepted for a document editor; the undo is the window's own history (AD-2.5), and the
  control's own undo is out of reach: its buffer is emptied after each change, Alt+Backspace is the window's Undo,
  and the text's context menu is the window's own, the bar's Context menu (Cut, Copy, Paste, Select all; AX-9.11),
  opened by Shift+F10, the Applications key and a right click in the text, since the control's menu would undo
  through its buffer, which the history would record as another step.
- **AD-D2 Barebones first.** Version one has what section 4 lists and nothing more, so that the window is simple
  to learn and the code simple to change (AX B-10); the navigation keys come second (section 9); collaborative and
  AI-assisted editing are other apps of the bundle, not features of this one.
- **AD-D3 One document per window.** Tabs or a file list are another control to explain and to focus; a second
  window costs nothing and Alt+Tab already handles it. The dispatcher starts a new process per file.
- **AD-D4 Files come back as they went in.** Encoding, mark and line ending are read once and written back; axDown
  never converts a file unless asked (there is no such command in version one).
- **AD-D5 The Notepad title convention**, a star for unsaved changes: short, known, read by NVDA as "star". It stands before the path (`notes.md, axDown, *C:\work\notes.md`, AD-10).
- **AD-D6 Go to line carries the position.** One key, F12, both tells the line and column (in the field's name)
  and moves; a separate "where am I" key would be one more key to learn, and the status bar is there for NVDA+End
  (NVDA+Shift+End in NVDA's laptop layout). The maintainer asked for one all the same on 2026-12-30: Shift+F12, F12's
  other form, says the line with no field (AD-2.9, AD-D10).
- **AD-D7 Navigation letters are NVDA's browse-mode letters.** The defaults are the keys NVDA
  users already know from web pages, with Ctrl for the next item and Ctrl+Shift for the previous: H heading, 1 to 6
  a heading of that level, K link, L list, I list item, Q block quote, T table. Ctrl+H is otherwise Replace in some
  editors, which axDown does not have.
- **AD-D8 No file watching.** The changed-on-disk check at save time catches the case that loses work; a watcher
  would speak at the wrong moments and add a thread.
- **AD-D9 Open with, not the default.** axDown registers for `.md`, `.markdown` and `.txt` and is in the Open
  with axKit submenu of every file; Windows decides defaults (AX B-9).
- **AD-D10 Ctrl+Enter adds another of what the caret is in** (the maintainer, 2026-12-30, from his phone: "Ctrl+Enter
  adds a new unit of the same type as the one the caret is in: on a section, it adds a new section; on a list item, it
  adds a new item of that list, so the list continues"). He said "add a new list", read as a new item of the list
  the caret is in: a new empty list right after a list would read as the same list. Ctrl+Enter was Save's second key
  in axDown since 2026-11-26; it gives way to this, and Save keeps Ctrl+S; axJSON keeps Ctrl+Enter as Save (his
  decision of 2026-11-26 stands for it). The same day: Say line numbers and Say the line number, Shift+F12 (AD-2.9),
  the key taken from the tables, Shift with Go to line's F12 (AX-8.18 rule 5), and in no table before.
- **AD-D11 Alt+Right and Alt+Left take the line's unit one level in or out, whatever it is** (the maintainer,
  2026-12-30, dictated from his phone: "Holdt plus left and right arrow should also work on headings and any other
  hierarchy", read as Alt; and after it "Alt left and right on a black line should act at Clart shift enter does for
  sections and should turn the line into or out of a list item", read as a blank line, and as the Alt+Shift arrows
  do for a heading, which make a plain line a heading of level 1 and back). One rule for the two keys (AD-12.7): a plain or blank line becomes a list
  item, a list item goes a level deeper or shallower and one of the first level becomes a plain line, a heading
  takes its whole section a level deeper or shallower. Alt+Shift+Right and Alt+Shift+Left stay the one line's
  heading level (his rule of 2026-11-30). The menu items keep their names, List item deeper and List item shallower,
  until the command names change with the tables of every app that names them (the capabilities, the commands
  without an ask, the workflow graph).

## 8. Testing

Unit tests (xunit, `tests/AxKit.Tests`, where axDown's shared pure code is tested): `TextDocumentTests` with byte arrays for UTF-8 with and without a mark,
UTF-16 LE and BE with marks, Windows-1252, `\r\n`, `\n`, `\r` and no line ending, round trips that reproduce the
bytes, a new document's defaults; `EditorSettingsTests` (AD-8) and `EditHistoryTests` (AD-2.5); `TextJumpsTests`
and `MarkdownOutlineTests` for the navigation keys (§9). The window has no automated tests; `docs/axDown/nvda-test-plan.md` covers it, and
the off-screen probe approach of axChatCloud checks layout and keys without disturbing the user.

## 9. Markdown navigation

- `AxKit.Core/MarkdownOutline` (the bundle's, AX-6.1): from the text and a caret position, the next and previous element of each kind, outside
  code (fenced blocks, ` ``` ` or `~~~` closed by a run as long of the same character, under a list item of any depth
  or opened on the item's own line among them, and indented code, as AD-12.7 reads them: one reading of the text's
  block structure, `AxKit.Core/MarkdownBlocks`, that the moves share; a reading of its own would let a fence on an
  item's line make every item after it vanish), a front matter block at the file's start (a first line `---`, not followed by
  a blank line, Pandoc's rule, up to the next `---` or `...`) and HTML comments that start a line (`<!--` up to the
  line with `-->`, which `<!-->` and `<!--->` hold themselves, or, opened under a list item, to the end of that item),
  whose lines have no Markdown structure; an item with no words and a blank line right after it holds no line after
  that (CommonMark 5.2); pure, tested. Headings: a line of one to six `#` followed by a space (or
  hashes alone), after at most three spaces, unless it is inside a list item (its blanks reach the item's words),
  where it is the item's own; a heading after a lazy continuation line (an item's paragraph continued
  without its indentation) is inside the item when its blanks reach the item's words, as CommonMark reads it; the
  text without the marks and closing hashes, and the level, which the
  level keys filter by. A setext heading is one for these keys, the heading
  sound, the sections and the moves: a paragraph's lines followed, in the same container and up to three columns in,
  by a line of `=` (level 1) or `-` (level 2) with no blanks between the marks; it starts at the paragraph's first
  line, which plays the heading sound, its text the paragraph's lines joined, and its underline is no rule and no
  item. A rule (`* * *`, `- - -`, `***`) is no list item and ends a paragraph. Links: `[text](target)`, `[text][ref]`, `<https://…>` and bare addresses starting with
  http:// or https://; not images (`![alt](src)`) and nothing inside a code span. List items: a line with a bullet
  (`-`, `*`, `+`) or a number with `.` or `)` and a space, up to three columns past the words of the item it is in, or
  past the margin (a tab counted to the next multiple of 4); four columns or more past them the line is indented code,
  or the text of the paragraph before it, as CommonMark reads it (a tab-indented dash at the first
  level after a blank line is code; a dash four columns past the margin under an item whose
  words it does not reach continues that item's words); an item's words start at CommonMark's content column; in a
  paragraph only a bullet, `1.` or `1)` with words after it starts an item ("1986. A great year" in a wrapped
  paragraph stays its text, and so does "2." under an item's words), while past an item whose words a line does
  not reach any marker does. Lists: a run of the
  first level's items of one marker kind with nothing of the text's own between them but blank lines (their nested
  items and other lines belong to it); an item of another kind, or one after a line of the text's own, starts the
  next list; the items counted are the list's own, not the nested ones.
  Block quotes: a run of lines starting with `>` after at most three spaces. Tables: a header line with cells between
  pipes, a delimiter row of dashes under it, then the body lines with a pipe. The block kinds are found by line: next
  means on a line after the caret's, previous on a line before it, so a jump from inside one never lands on itself.
  Links are inline: next starts after the caret, previous ends at or before it.
- Keys per AD-D7, NVDA's browse-mode letters with Ctrl for the next and Ctrl+Shift for the previous: H any heading,
  1 to 6 a heading of that level, K link, L list, I list item, Q block quote, T table, P paragraph (a
  paragraph as every text field has it, AX-8.19, said by its first line). Ctrl+Shift+Down and Up are a second pair
  for H (AD-2.3b). The jump moves the caret to the
  start of the element (a block's first line, a link's first character) and speaks it as NVDA's browse mode would,
  through one notification: "Install, heading level 2"; "GitHub, link" (the address itself for a bare one); "List
  with 3 items, one" (the first item follows the count); the item's text for a list item ("blank" for an empty one);
  "Block quote, first line"; "Table with 3 rows and 2 columns". "No next heading", "No previous link", "No next
  heading level 2" and so on when there is none, and the caret stays; nothing on a plain arrow key. The Navigate
  menu lists the kinds under Next and Previous, one item per kind. The same keys work in a notice's text (AD-6.2).

## 10. Status

- Built: sections 4 and 9, the format commands, the moves and the templates (AD-12, AD-13). axDown is the text
  editor shell's `EditorApp` record, its Markdown keys and its texts (AD-1.4).
- Heard under NVDA by `docs/axDown/nvda-test-plan.md`; the record by step is `docs/axKit/nvda-test-record.md`, and
  what is owed a hearing is what `tools\owed.ps1` prints.
- Decided and not built (the maintainer, 2026-12-23 to 2026-12-25; `docs/axKit/plan.md`, phase 3, layers a and
  b). Nothing above changes until it is built. In layer a Actions, Insert template leaves this window's menu
  (AD-13.1; his yes of 2026-12-25, `docs/axTemplate/SPEC.md`, section 9, point 3), and a template is put in
  through axTemplate's own launcher and its keys; whether this app's own templates of AD-13 (a link, a table, a
  code block) go with the menu item was not asked of him. In layer b the read-only Markdown element of every
  form, notice and alert takes its heading jumps from this window's, and the place picker of `AxKit.Forms`
  takes the place of the Windows file picker in Open and Save as (AD-3), at his word when it is built. The join into
  axEdit and the hold of the open file, both of 2026-12-31, are "In 7" above.
