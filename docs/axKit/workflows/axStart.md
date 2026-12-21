# axStart: workflows

Written by `tools/workflows.ps1`; never edit it by hand. Every goal below is played by axKit's automated checks as it
is written here: the steps are what the check presses and types, and the lines under a step are what axKit says. A
line "You hear" gives what axKit says there; "something with" and words in quotes give a part of it. After "Type"
the text to type stands in quotes: the quotes and the full stop after them are not typed. The file names and the
words typed are the check's examples: use your own. Where a step names a command after its key, the key is that
command's in this version of axKit.

## Find and start a program

Starts with: Open axStart.

### Refresh the list of programs

1. Press F5 (Refresh programs; Session menu).
    You hear: Programs refreshed.

### Move through the matches

1. Type "windows".
2. Press Down.
    You hear something with "2 of" in it.
3. Press Up.
    You hear something with "1 of" in it.
4. Press Up.
    You hear the sound Edge.
    You hear something with "1 of" in it.

### Jump to the first or last match, or by a page

1. Press Ctrl+End (Last match).

### Jump to the first match, then by a page

1. Press Ctrl+Home (First match).
    You hear something with "1 of" in it.
2. Press Page Down.
3. Press Page Up.
    You hear something with "1 of" in it.

### Hear the selected match's kind and path

1. Press F8 (Information; Context menu).
    You hear: Windows.

### Hide the window and show it again

1. Press Escape.
2. Open axStart again.

### Quit axStart

1. Choose Quit axStart in the Session menu.

## Search programs as you type and change axStart's hotkey

Starts with: Open axStart.

### Hear the first match as you type

1. Type "windows".
    You hear something with "1 of" in it.

### Hear the new first match after deleting a letter

1. Press Down.
    You hear something with "2 of" in it.
2. Press Backspace.
    You hear something with "1 of" in it.

### Search by several words

1. Press Ctrl+A.
2. Type "win power".
    You hear: PowerShell.

### Change the hotkey

1. Choose Search programs in the Options menu, Hotkeys.
2. Press A.
    You hear: Use Ctrl, Alt or the Windows key with it.
3. Press Ctrl+Alt+Shift+F9.
4. Press Enter.
    You hear: Hotkey Ctrl+Alt+Shift+F9.

### Quit axStart

1. Choose Quit axStart in the Session menu.

## Hear that nothing matches and turn the spoken match off

Starts with: Open axStart.

### Turn the spoken first match off and on

1. Choose Say the first match while typing in the Options menu, General.
    You hear: Say the first match while typing, not checked.

### Quit axStart

1. Choose Quit axStart in the Session menu.

## Find an app of axKit

Starts with: Open axStart.

### Find an app of axKit by its name

1. Type "axcalc".
    You hear: axCalc, 1 of 1.

### Hear that the match is an app of axKit

1. Press F8 (Information; Context menu).
    You hear: axCalc, an app of axKit.

### Quit axStart

1. Choose Quit axStart in the Session menu.

## Bring up axStart after it started with Windows

Starts with: Open axStart again, hidden.

### Bring up axStart for the first time after it started with Windows

1. Open axStart again.
2. Go to the window that opened.
    The focus moves to Search programs.

### Hide axStart and bring it up again

1. Press Escape.
2. Open axStart again.

### Quit axStart

1. Choose the menu item Quit axStart.

## Hear what axStart's key of running an automation will soon do

Starts with: Open axStart.

### Hear that the key of running an automation will soon run one

1. Open axStart again with --automation-key.
    You hear the sound AutomationSoon.

### Quit axStart

1. Choose Quit axStart in the Session menu.

## Press a key of axStart while it is still starting

### Add a task with its key pressed before axStart's window was made

1. Open axStart again with --task-key, hidden.
2. Go to the window that opened.
3. Press Escape.

### Quit axStart

1. Choose the menu item Quit axStart.

## The window that starts an app plays the mark at once

Starts with: Open axStart.

### Start an app from axStart and hear the mark here and the figure in the app

1. Type "axcalc".
    You hear: axCalc, 1 of 1.
2. Press Enter.
    You hear the sound WindowOpened.
3. Go to the window that opened.
    You hear the sound WindowFigure Conversation axCalc.
4. Close the window.

### Quit axStart

1. Go back to the first window.
2. Choose Quit axStart in the Session menu.

## Search programs for the text selected in another program

### Bring up axStart for the first time with the selected text

1. Open axStart with --search-key calculator.
2. Press Escape.

### Search programs for the selected text

1. Open axStart again with --search-key calculator.
    You hear something with "Calculator, 1" in it.

### Quit axStart

1. Choose Quit axStart in the Session menu.
