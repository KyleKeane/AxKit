# axEdit

What was decided for axEdit, the one editor of release 6. Decided 2026-12-31 and 2027-01-01, not built. A line without a
name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. "(As today's axDown does)" marks
what stays as it is, written out here. The rules are those of `docs/axKit/apps-of-7.md`. The window was walked through in
words, and is heard once more on the bench before the build.

## What it is

- **Takes the place of** axDown and axJSON: one editor for Markdown, JSON and the text files that exist. The file decides:
  a key keeps one idea in every file, and the file's type says what the unit is (the maintainer, 2026-12-31). Making a
  JSON file tidy, and its repairs, come with it.
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): ordinary.
- **No visual editing mode** for sighted people: they use their own tools on the same files (the maintainer,
  2026-12-20).
- **Keeps** (rule 7): no database. A text file or a JSON file stays the file it is.
- **Leaves it**: nothing but the file the user saves, and a page of the Help menu they open in the browser.
- **The hold** (rule 6): the open file is held from opening to closing. Another program changes a passage only by the
  window's own commands, each heard. So the question about a change from outside goes, and the file is no longer read
  again by itself as the user comes back.
- **axKit's own files of settings and keys** are not held: for them the save asks (the assistant's). The question says
  that another program changed the file, and its answers are Write over, Reload and lose mine, and Cancel (as today's
  axDown does). One other case asks the same: a file made by another program where there was none ("Opening and
  saving"). Reload and lose mine is one step of the undo history: Ctrl+Z brings the user's own text back, and the
  caret stays on its line and column.

## The window

- **The whole of it**: Ctrl+O opens a file, Ctrl+S saves and says "Saved". Alt with the arrows moves the line or the item
  the caret is on, and with Shift the whole section. Ctrl+Space lets single letters jump, and the same key goes back to
  typing.
- **Where a file opens**: always on its first line. No place in a file is remembered.
- **A new file**: Ctrl+N makes one of the type the user is working in, JSON in a JSON file and Markdown in a Markdown file.
  In a text file, and with no file open, it makes Markdown (the assistant's). New JSON file is a menu command with no key,
  here and in axFile, and so is New Markdown file here (the assistant's).
- **Unsaved changes**: the question has three answers, Save, Go on without saving, Stay, and starts on Stay. Where Save
  fails or is cancelled, the closing, the New or the Open it was asked for does not happen: the failure is said, and the
  text stays. When Windows itself closes the editor, at a sign-out or a shutdown, the closing is stopped and the same
  question comes.
- **The times**: F6 says when the file was last saved, and Shift+F6 when it was opened. With no file open both play the
  edge sound. Before the first save F6 says "Not saved yet" (the assistant's).
- **F9** says, in this order: the file's short name, "unsaved changes" when there are some, when it was opened, when it was
  last saved, what else is settled, and the full path last. What else is settled is "Navigation mode" and "Read only"
  while they hold, and whether programs may ask this window. No line, no column, no encoding and no line ending are in it:
  the line has its own key, and F8 has the rest (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6). A star
  before the full path, or before the name of a text with no file yet, shows unsaved changes (the assistant's, as
  today's axDown does).
- **A program's change under Edit here** has one cost: like the user's own next key it empties what could be redone,
  so what the user had undone and not redone is gone. Ctrl+Z takes back the program's change alone.
- **The menus** keep the strict order of the groups, with Exit always last. So in Actions, Save comes before New and Open
  (the assistant's reading).
- **Open and Save as** use axKit's own place picker in place of Windows' file picker, at the maintainer's word when it is built
  (the maintainer, 2026-12-25; `docs/axKit/pieces.md`, "The field with a list under it").
- **Word wrap** is a menu command with no key. F11 is the full editor's key and plays the edge sound here (bundle AX-8.18
  rule 5).

## Opening and saving

- **What the editor refuses**: a file over 32 MB (`NumberTable:LargestTextFileMegabytes`), with its exact size, and a
  file that holds a NUL character, as no text file.
- **A path that does not exist** opens an empty text under that name, and the first save makes the file. Where another
  program has made a file there since, it counts as a file changed by another program: Save asks before writing over it,
  and without changes of the user's own the file is read in as the user comes back.
- **A file that cannot be read** as it is opened: a dialog gives the reason, and the window holds an empty Untitled
  text, never an empty text under the file's name. When reading a file again fails, the window keeps the text it had
  (the assistant's).
- **The form of the file is kept** (the assistant's): its encoding, its byte order mark and its line ending are
  written back as they were found. Without a mark, valid UTF-8 is UTF-8 and anything else Windows' own code page; the
  first line ending is the file's. A new file is UTF-8 without a mark, with Windows line endings.
- **A character the old encoding cannot hold**: nothing is written. A question names the encoding, the first such
  character and its line, and offers Save as UTF-8, which keeps every character, or Cancel.
- **Save as**: the document takes its new name only after the file is written. When the write fails, a dialog gives
  the reason, and the text, the old name and the unsaved state stay as they were (the assistant's).
- **The recent files** are the last ten opened or saved under a name (`NumberTable:RecentFilesKept`). One that is gone
  is left out of the menu or says that it no longer exists, and is never opened as a new empty file.
- **Windows' own code page, three traps**: .NET knows those pages only once `CodePagesEncodingProvider` is registered.
  The culture does not say which page it is, since axKit runs without cultures, so Windows is asked (`GetACP`). Where
  it answers UTF-8, 65001, which the file was just found not to be, 1252 is taken.

## The keys of a text

These are the maintainer's of 2026-12-31, where a line does not say otherwise.

- **In every file**: Ctrl+Enter adds another of what the caret is in, and Ctrl+S alone saves. A key whose kind the
  file has none of says so in a few words, and the caret stays. Where the caret is in nothing that can have another,
  such as before the first heading of a Markdown file, Ctrl+Enter plays the edge sound (the assistant's). Ctrl+G goes
  to a line (the maintainer, 2027-01-01), and Ctrl+Shift+G says the line number (the assistant's). A setting, here
  alone and off at first, says it while the user moves with the arrows (the maintainer, 2027-01-01).
- **In Markdown**: Ctrl+H the next heading, Ctrl+1 to Ctrl+6 the next at that depth, Ctrl+K a link and nothing else,
  Ctrl+P a paragraph and nothing else. Alt+Shift+Right and Left move the whole section the caret is in a level deeper
  or shallower; one heading line's own level is in the Format menu. Keys and that menu shape a text, bold among them,
  and JSON has the like.
- **Alt+Right and Alt+Left in Markdown** (the maintainer, 2026-12-30): on a plain or blank line Alt+Right makes it a
  list item, and on an item of the first level Alt+Left makes it a plain line again. On a heading they move the whole
  section a level.
- **Numbers in a Markdown list** (the assistant's): an item that becomes the first under another is numbered 1, since
  Markdown reads a numbered list under an item's words only from 1. What stands under it stays under it, and no other
  number changes by a move.
- **A new list item in Markdown** (the assistant's): Ctrl+Enter takes the marker of the item before it. On a numbered
  item it makes the next number, and numbers the items after it on, up to the first that already reads in order. On a
  task the new box is unchecked. In a list with blank lines between its items the new one has one too. "List item
  added" is said.
- **A move in Markdown never changes what the text means**: where another line would then read otherwise, such as a line that
  becomes code or a heading, the move is refused with the edge sound and the reason, and nothing changes (as today's
  axDown does).
- **In JSON**: Ctrl+H the next key name, and Ctrl+1 to Ctrl+6 the next at that depth. What Ctrl+Enter adds is the next
  value of an array, or a member chosen from those the object can have. Ctrl+D opens the values to choose from, those
  a linked file names as allowed there; the keys that stepped through them, and Ctrl+M, go. A choice made after the
  text changed puts nothing in, and says "The text changed: nothing put in" (the maintainer, 2027-01-01).
- **A move in JSON**: a member moved into an object that already has one of that name is moved. Both keep the name,
  and a warning says that two members have it (the maintainer, 2027-01-01). Where a comment stands beside a value that
  would leave its place, the move is refused with the reason, and nothing changes (the assistant's).
- **Mistakes and order in JSON** (the maintainer, 2027-01-01): Ctrl+E goes to the next mistake, and Ctrl+R makes the
  file tidy. Tidy is two spaces for each level and one member on a line. axEdit lets in nothing that the format's
  specification forbids. What must go to make the file valid, such as a comment or a trailing comma, is deleted only
  after the user said yes, and Ctrl+Z brings it back. What is missing, such as a comma, is put in on the way, and each
  kind is named with its count (the assistant's). A mistake that cannot be repaired leaves the text as it is, and its
  line is said (as today's axJSON does).

## What goes

- The commands that insert a link, a table, a code block or a template, whose place is taken by axVault's templates.
- New window.
- Stepping through JSON's values one by one.

## Built-in workflows

All seven:

1. Write a text and save it.
2. Find your way in a long text.
3. Shape a text with headings, lists and bold.
4. Put a text in another order.
5. Mend a JSON file and make it tidy.
6. Read a text with single letters.
7. Change axKit's settings as a file.
