# axClip: workflows

Written by `tools/workflows.ps1`; never edit it by hand. Every goal below is played by axKit's automated checks as it
is written here: the steps are what the check presses and types, and the lines under a step are what axKit says. A
line "You hear" gives what axKit says there; "something with" and words in quotes give a part of it. After "Type"
the text to type stands in quotes: the quotes and the full stop after them are not typed. The file names and the
words typed are the check's examples: use your own. Where a step names a command after its key, the key is that
command's in this version of axKit.

## Find and paste something you copied earlier

Starts with: Open axClip.

### Move through the copied items

1. Type "axkitclip".
2. Press Down.
    You hear: axkitclip beta, 2 of 3.
3. Press Up.
    You hear: axkitclip gamma, 1 of 3.
4. Press Up.
    You hear the sound Edge.
    You hear: axkitclip gamma, 1 of 3.

### Jump to the newest or oldest item, or by a page

1. Press Ctrl+End (Last match).
    You hear: axkitclip alpha, 3 of 3.

### Jump to the newest item, then by a page

1. Press Ctrl+Home (First match).
    You hear: axkitclip gamma, 1 of 3.
2. Press Page Down.
    You hear: axkitclip alpha, 3 of 3.
3. Press Page Up.
    You hear: axkitclip gamma, 1 of 3.

### Read an item's whole text

1. Press F7 (Read in full; Context menu).
2. Press Escape.

### Pause the recording and start it again

1. Press Ctrl+P (Pause recording; Options menu).
    You hear: Recording paused.
2. Press Ctrl+P (Pause recording; Options menu).

### Remove an item

1. Press Delete.
    You hear: Removed.
2. Press Ctrl+End (Last match).
    You hear: axkitclip alpha, 2 of 2.

### Clear the clipboard history

1. Press Ctrl+Shift+Delete (Clear history; Actions menu).
2. Press Enter.
    You hear: Clipboard history cleared.
3. Press Down.
    You hear the sound Edge.

### Hide the window and show it again

1. Press Escape.
2. Open axClip again.

## Copy again, read a long copy, and the history ends with axClip

Starts with: Open axClip.

### Read a copy of several lines in full

1. Press Ctrl+Home (First match).
    You hear: axkitkeep first, 3 lines, 1 of 3.
2. Press F7 (Read in full; Context menu).
3. Press Escape.

## Narrow the clipboard history with several words

Starts with: Open axClip.

### Type a second word to narrow the list

1. Type "axkitword".
2. Press Ctrl+Home (First match).
    You hear: axkitword red pear, 1 of 3.
3. Type "red".
4. Press Ctrl+Home (First match).
    You hear: axkitword red pear, 1 of 2.

## Bring up axClip after it started with Windows

Starts with: Open axClip again, hidden.

### Bring up axClip for the first time after it started with Windows

1. Open axClip again.
2. Go to the window that opened.
    The focus moves to Search the clipboard.

### Hide axClip and bring it up again

1. Press Escape.
2. Open axClip again.

## Search the clipboard history for the text selected in another program

Starts with: Open axClip.

### Bring up axClip with the selected text

1. Open axClip again with --search-key "axkitsel green".
    You hear: axkitsel green pear, 1 of 1.

### Quit axClip

1. Choose Quit axClip in the Session menu.

## Bring up axClip with nothing selected in the program in front

Starts with: Open axClip.

### Bring up axClip with nothing taken

1. Open axClip again.

### Quit axClip

1. Choose Quit axClip in the Session menu.
