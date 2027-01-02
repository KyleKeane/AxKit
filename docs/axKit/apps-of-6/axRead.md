# axRead

What was decided for axRead, the app of release 6 that reads a file and changes nothing. Decided 2026-12-31 and
2027-01-01, not built. A line without a name is the maintainer's decision of 2026-12-31; any other says whose it is or its
day. "(As today's axRead does)" marks what stays as it is, written out here. The rules are those of
`docs/axKit/apps-of-7.md`, and the keys of the text are `docs/axKit/pieces.md`'s, "Read-only text". The window was walked
through in words on both days, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** today's axRead. Taking the text out of a file as Markdown, a PDF's text included, is the first work
  of release 7 and no part of 6 (the maintainer, 2026-12-25). Word documents, slides and OpenDocument texts go to release 7
  with it (the maintainer, 2027-01-01).
- **Local or connected** (rule 1): local. A picture's text is read by Windows' own reader, on this computer. The update and
  report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database; its settings alone. A picture read from the clipboard is on the disk until the
  window that read it closes, with no limit of number and no setting. What a window that ended badly left is deleted
  at the next start (the maintainer, 2026-12-19).
- **Leaves it**: the file, handed to another app at Ctrl+E.
- **The hold** (rule 6): it holds nothing. It shows the copy it read and says that copy's time, and other programs may
  change the file meanwhile. The file is no longer read again by itself as the user comes back to the window.
- **Pictures** open here when no app is named (bundle AX-1.2).

## What it opens

- **For release 6** (the maintainer, 2027-01-01): plain text, code and Markdown, and pictures for their words.
- **What counts as text** (the assistant's): a file of axEdit's kinds always. Any other when its first eight kilobytes
  (`NumberTable:TextSampleKilobytes`) hold no zero byte and few control characters.
- **A file it does not know, or a damaged one** (the maintainer, 2027-01-01): the readable runs of text inside it,
  from its first 32 MB (`NumberTable:ReadableRunsMegabytes`), under a first line that says why.
- **What it refuses** (the maintainer, 2027-01-01): a text over 32 MB alone (`NumberTable:LargestTextFileMegabytes`),
  with its size. No file is refused for a NUL character.
- **A path that does not exist** (the maintainer, 2027-01-01): "File not found" is said, and the window keeps what it
  showed.
- **A picture** (the maintainer, 2027-01-01): the page comes at once and the text follows, read for 30 seconds at most
  (`NumberTable:PictureTextSeconds`). Where Windows has no language for reading pictures, the page says so, and where
  to add one. A text that was cut is never shown as whole. When the time is over nothing is said and the page stays as
  it is; a text that arrives after another file was opened is dropped (the assistant's).
- **A zip** (the maintainer, 2026-11-09): its first 1000 entries (`NumberTable:ZipEntriesListed`), then one line that
  says how many more. The counts are of all.
- **The encoding, and the recent files**, are as in axEdit (`axEdit.md`, "Opening and saving").

## The window

- **The text is all there is.** A file opens on the first line of its text. The list of details under it goes: F8 shows the
  same details as information over the text, and Escape goes back to the line. The details are, as today's axRead gives
  them: the file's name, folder, size, type, dates and attributes; what was found in it, such as the lines, words and
  characters of a text, or the entries of a zip; and what Windows knows of it, such as a picture's size or a document's
  author.
- **Plain letters jump** (h, 1 to 6, k, l, i, t, q, p, with Shift back). The same jumps on Ctrl go, and so does `l` for the
  line number. Any other letter plays the bonk.
- **Lines**: Ctrl+G goes to a line (the maintainer, 2027-01-01), and Ctrl+Shift+G says the line number (the
  assistant's).
- **Ctrl+C with nothing selected** copies the whole line the caret is on. **Ctrl+F** finds.
- **Ctrl+E** takes a text to axEdit, a sound or a video to axFile, where it plays, and any other file to the program
  Windows has for it. The menu item's name follows. With no file open it says "No file yet" (the maintainer,
  2027-01-01).
- **F5** reads the file again: the caret is on the line and column it was on, and "Reloaded" is said. With no file
  open it says "No file yet" (the maintainer, 2027-01-01).
- **F9** says, in this order: the file's name, the time this copy was read, the full path (the maintainer,
  2027-01-01); then the kind of text, how many words, and whether programs may ask this window (the assistant's).
  After F5 the time is the new copy's (the assistant's). It says no line and no column, since the line number has its
  own key. When the file changed since this copy was read, F9 says that first, before the name (the assistant's).
- **The times have keys of their own** (the maintainer, 2027-01-01): F6 says when the file was last saved, and Shift+F6 when
  this copy was read. F9 keeps its time. With no file open both keys play the edge sound. After F5, Shift+F6 says the
  time of the new copy (the assistant's).
- **When the file changes**, a sound is heard at every change, never over speech. The words are said once, and not again
  until F5 has read the file again. The setting "Tell me when the file changes", on at first, turns off the sound and the
  words; F9 still says it (the maintainer, 2027-01-01).
- **The title** ends in the file's full path (the maintainer, 2026-11-26), and says "Permissions: <mode>", as every
  window's does (bundle AX-9.6).
- **F11** plays the edge sound; Word wrap is a menu command with no key (bundle AX-8.18 rule 5).

## The menus

They keep the strict order of the groups, with Exit always last (the maintainer, 2027-01-01). A bar stands for a
separator.

- Actions: Open (Ctrl+O), Open recent, Read the clipboard's picture (Ctrl+Shift+V) | Read in full (F7), Read with
  details (F8), Reload (F5) | Clear recent files and folders | Edit in axEdit (Ctrl+E; its name follows the file),
  Open with, Show in.
- Navigation: Go to what waits | Say the line number | Find, Find next, Find previous, Next, Previous, Start of the section,
  End of the section, Go to a line.
- Context: Copy | Select all.
- Options: Tell me when the file changes | Text | Permissions for axRead | Developer | All of axKit.
- Session: Say the status | End every session permission | Programs may ask this window, Permissions for this session
  | Exit.

## What goes

- The text of Word documents, slides, OpenDocument texts and PDFs, until release 7 (the maintainer, 2027-01-01).
- New window. axRead keeps one window: Ctrl+F1, then R, goes to the one that is there (the assistant's).
- The Markdown resources of the Help menu, which are axEdit's.
- Keyboard shortcuts, which goes from every app (bundle AX-9.1).

## Built-in workflows

All six (the maintainer, 2027-01-01):

1. Read a long document by its headings.
2. Read words that are only in a picture.
3. Find out what an unknown file is.
4. Practise jumping and finding in the user guide.
5. Keep something you read on the screen as a task. It comes once axList stands.
6. Your first ten minutes with axKit. It is for every app, and written here first.

## What Windows gives it: what to know

- **The text in a picture** is read by `Windows.Media.Ocr` through Windows PowerShell 5.1, which can load it without a
  package. A Windows with no recognition language reads nothing: that is said, and not that the picture holds no text.
- **The details of a file**, as Windows gives them, carry unseen marks of writing direction: they are taken out before
  a detail is shown, copied or compared. They are read on a thread of a single-threaded apartment, with a time limit,
  since a file's own handler can hang.
- **For release 7**: a document packed by Windows PowerShell 5.1 names its parts with backslashes. Each part is looked
  for under both separators, or a good document reads as empty.
