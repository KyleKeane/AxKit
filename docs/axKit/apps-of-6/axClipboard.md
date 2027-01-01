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

## The window

- **The whole of it**: Ctrl+Shift+Right bracket, from any program, lists the texts that were copied, the newest first.
  Typing narrows the list, and the arrows move in it. Enter pastes the text where the user was, and Ctrl+C only copies
  it. It keeps 200 texts, no pictures and no files. No password of axVault comes here, since none ever goes to the
  clipboard (`axVault.md`).
- **A private copy is left out**: one that its program marked as private. A copy of which that cannot be told counts as
  private.
- **Copied** is said as the word alone, here as in every protected app, never how the text begins.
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

## After release 6

Protecting the history while it is held in memory (the maintainer, 2026-12-16).
