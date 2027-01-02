# axClipboard

What was decided for axClipboard, the app of release 6 for what was copied. Decided 2026-12-31 and 2027-01-01, not built.
A line without a name is the maintainer's decision of 2027-01-01; any other says whose it is or its day. The rules are
those of `docs/axKit/apps-of-7.md`. The window was walked through in words, and is heard once more on the bench before
the build.

## What it is

- **Takes the place of** today's axClipboard. Its key from any program is held by the one background process.
- **Local or connected** (rule 1): local. The update and report requests are axNetwork's.
- **Protected or ordinary** (rule 11): protected, closed to every program for good.
- **Keeps** (rule 7): no file but its settings. The history is in memory alone and ends with axClipboard; it is never
  written to a file (the maintainer, 2026-12-03; as today's axClipboard does).
- **The history an old version kept in a file**: what versions 3.7.0 to 5.10.0 wrote is deleted without asking at
  axClipboard's first start, which says so. It is the one exception to release 6 touching no older file (bundle AX-5.14).
- **Leaves it**: the text the user pastes, to the program that was in front, at their own Enter.
- **The hold** (rule 6): nothing to hold; it opens no file.
- **What it cannot protect**: it keeps the history from the disk, from programs that ask axKit and from other
  accounts. Any program of the account can listen to the clipboard itself, and one that runs as the user can read the
  history out of memory.

## The window

- **The whole of it**: Ctrl+Shift+Right bracket, from any program, lists the texts that were copied, the newest first.
  Typing narrows the list, and the arrows move in it. Enter pastes the text where the user was, and Ctrl+C only copies
  it. It keeps 200 texts, no pictures and no files. Every copy is kept in order, each with its time, also of the same
  text. No password of axVault comes here, since none ever goes to the
  clipboard (`axVault.md`).
- **A private copy is left out**: one that its program marked as private. A copy of which that cannot be told is left
  out too, and that is said once: "Copy not kept, could not tell if it is private". Two cases count so: a clipboard
  that another program holds open at that moment, and a privacy mark that is there and cannot be read. A password that
  its program did not mark is kept like any text.
- **Also left out**, with nothing said: a text longer than one million characters, and a text of blanks alone.
- **Copied** is said as the word alone, here as in every protected app, never how the text begins. The window stays
  after that copy.
- **A paste** hides the window, and coming back to the program is the sign (the maintainer, 2026-11-23). A copy or a
  paste that failed stays and says why. When another window is in front by the time of the paste, nothing is typed,
  the text waits on the clipboard, and one short line says that the paste was left undone. After a paste the text
  stays on the clipboard; what was there before is not given back (the assistant's).
- **A row of a long text** says the first line that holds text, cut at 120 characters, then the number of lines.
- **Shift+Enter and Ctrl+N** have nothing to do here and say so, as in every search where nothing fits (the assistant's
  reading).
- **No place of axOpen's Tab**: the history opens on its own key alone (the assistant's, told to the maintainer), since
  axOpen shows only what is known from things that are not encrypted (`axOpen.md`).
- **Deleting**: Ctrl+Delete deletes the text the user is on. It is the same key in every list. Plain Delete deletes letters
  in the field, and Ctrl+Shift+Delete clears the whole history after a question. Ctrl+Z brings a deleted text back until
  the window hides, from memory alone (the maintainer, 2026-12-31; bundle AX-8.20), and says "Restored most recently
  deleted item".
- **The word is history**, never recording, in every command and every sentence. Ctrl+P pauses the history until the next
  start, and Options turns it off for good. While it is paused, "History is paused" is said after the first row each time
  the window opens.
- **When a text was copied**: F8 says it, above the whole text. F7 reads the text alone.
- **F9** says how many texts there are, and whether the history is on, paused or off (the assistant's).
- **The title** says "Permissions: <mode>", as every window's does (the maintainer, 2026-12-31; bundle AX-9.6).
- **The list of notifications** (Shift+F12) never holds a word of a copied text (the assistant's).
- **The menus** keep the strict order of the groups. This window has Hide in place of Exit, so Hide is the last line of
  Session (the assistant's reading).

## What goes

The Quit command, and changing the hotkey here, which is done in axSettings.

## Built-in workflows

Both:

1. Paste something you copied earlier.
2. Keep something out of the clipboard history.

## Windows' clipboard: what to know

- **The news of a copy can come too early**, before the text is there or while the other program still holds the
  clipboard. It is read again after 100 ms, three readings in all; one of three quick copies was missed once
  (2026-11-01). Then the copy is left out.
- **The mark and the text must be of one copy.** The clipboard's sequence number is taken before and after reading
  both. If it moved, the reading counts as failed and all is read again: a mark read from one copy and a text from the
  next would keep a password.
- **The mark `CanIncludeInClipboardHistory`** holds a number. WinForms' way to read such a format is obsolete in .NET
  10, so it is read with Windows' own clipboard calls.
- **axClipboard hears its own writing** to the clipboard as a copy like any other. What must not enter the history,
  such as a text a template puts there for a moment, is kept out on purpose.

## After release 6

Protecting the history while it is held in memory (the maintainer, 2026-12-16).
