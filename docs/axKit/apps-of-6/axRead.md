# axRead

What was decided for axRead, the app of release 6 that reads a file and changes nothing. Decided 2026-12-31 and
2027-01-01, not built. A line without a name is the maintainer's decision of 2026-12-31; any other says whose it is or its
day. "(As today's axRead does)" marks what stays as it is, written out here. The rules are those of
`docs/axKit/apps-of-7.md`, and the keys of the text are `docs/axKit/pieces.md`'s, "Read-only text". The window was walked
through in words on both days, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** today's axRead. Taking the text out of a file as Markdown, a PDF's text included, is the first work
  of release 7 and no part of 6 (the maintainer, 2026-12-25).
- **Local or connected** (rule 1): local. A picture's text is read by Windows' own reader, on this computer. The update and
  report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary.
- **Keeps** (rule 7): no database; its settings alone.
- **Leaves it**: the file, handed to axEdit at Ctrl+E.
- **The hold** (rule 6): it holds nothing. It shows the copy it read and says that copy's time, and other programs may
  change the file meanwhile. The file is no longer read again by itself as the user comes back to the window.
- **Pictures** open here when no app is named (bundle AX-1.2).

## The window

- **The text is all there is.** A file opens on the first line of its text. The list of details under it goes: F8 shows the
  same details as information over the text, and Escape goes back to the line. The details are, as today's axRead gives
  them: the file's name, folder, size, type, dates and attributes; what was found in it, such as the lines, words and
  characters of a text, or the entries of a zip; and what Windows knows of it, such as a picture's size or a document's
  author.
- **Plain letters jump** (h, 1 to 6, k, l, i, t, q, p, with Shift back). The same jumps on Ctrl go, and so does `l` for the
  line number. Any other letter plays the bonk.
- **Lines**: Ctrl+G goes to a line (the maintainer, 2027-01-01), and Ctrl+Shift+G says the line number (the assistant's).
- **Ctrl+C with nothing selected** copies the whole line the caret is on. **Ctrl+F** finds. **Ctrl+E** opens the file in
  axEdit.
- **F9** says, in this order: the file's name, the time this copy was read, the full path (the maintainer, 2027-01-01);
  then the kind of text, how many words, and whether programs may ask this window (the assistant's). After F5 the time is
  the new copy's (the assistant's). It says no line and no column, since the line number has its own key. When the file
  changed since this copy was read, F9 says so.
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

- Actions: Open (Ctrl+O), Open recent, Read the clipboard's picture (Ctrl+Shift+V) | Read in full (F7), Read with details
  (F8), Reload (F5) | Clear recent files and folders | Edit in axEdit (Ctrl+E), Open with, Show in.
- Navigation: Go to what waits | Say the line number | Find, Find next, Find previous, Next, Previous, Start of the section,
  End of the section, Go to a line.
- Context: Copy | Select all.
- Options: Tell me when the file changes | Text | Permissions for axRead | Developer | All of axKit.
- Session: Say the status | End every session permission | Programs may ask this window, Permissions for this session | Exit.

## What goes

- New window: Ctrl+F1, then R, opens another one.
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

## Not settled

- Where in its sentence F9 says that the file changed.
- Whether Ctrl+F1, then R, opens one more window: `src/AxKit.Core/Contracts/AppTable.cs` says that a second start brings the
  window that is there to the front.
