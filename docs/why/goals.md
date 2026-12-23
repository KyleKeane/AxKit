# The goals: what a person does at a computer, and every way axKit reaches each

Written by `tools/taxonomy.ps1` from [`docs/axKit/taxonomy.json`](../axKit/taxonomy.json), the window scripts of `tests/scripts` and [the command inventory](../axKit/window-commands.json), never by hand.

1. The tasks a person does at a computer stand here in three levels: an activity, the goals under it, and the tasks under a goal. Every task of [the list of computing tasks](tasks.md) and every goal of axKit's window scripts is placed once.
2. A task's reach is told by what shows it: reaches, a window script walks it; stated, a specification of an app states it whole and no window script walks it yet; in part, a window script walks part of it, a specification states part of it, or another task's goals reach part of it; not yet otherwise.
3. The ways to a goal are counted from the steps of its window script and the command inventory, never written by hand. A goal of a script is one the automated checks play as its page writes it.
4. The help ladder is the order in which a person can ask axKit for help, from the lowest rung. Each goal of a script is counted at the lowest rung that needs no AI and tells every step it needs: a step's rung is the keys of the window alone for a plain key or a key of the place, the menu bar for a command on it, the command palette for a key with no menu item, and the goal's rung the highest its steps need. AI help is counted apart.
5. Where a task is on [the benchmark](benchmark.md), its line links to its row there, which counts its keys, what is heard and the time.

## The totals

- Activities: 20. Goals: 112. Tasks: 300: reaches 105, stated 3, in part 12, not yet 180.
- Tasks of the list of computing tasks placed: 73.
- Goals of the window scripts placed: 897.
- By way, of those goals: Keyboard navigation alone 198, A shortcut 488, A menu 446, The command palette 446, axHelp step by step 87.
- On a workflow page, which AI help reads: 897. That is no way of its own: AI help is switched on by the user and needs Claude Code and the network today, and every answer of it carries the caution of the bundle's SPEC AX-11.12.
- By the lowest rung of help that needs no AI: The keys of the window alone 286, The menu bar 496, The command palette 95, a step the walk does not match to a row of the inventory 20.
- With a step the walk does not match to a row of the inventory: 20. A gap of the reading, not of the person: such a goal is given no way and no rung, AI help's included, and is named with its cause under "Goals with a step the walk does not match to a row of the inventory" below.
- On no rung at all, without such a step: 0.

## The ways

- Keyboard navigation alone: The goal needs only the keys every list and text has: the arrows, Home, End, the page keys, Tab, Enter, Escape, Space, Backspace, Delete and typing.
- A shortcut: Every command the goal runs has a key of a window's table, or the goal presses a key of the place it is in (a letter in a list or a conversation, a key of the field).
- A menu: Every command the goal runs is an item of the menu bar, at the path the inventory gives, and the goal presses no key of a place.
- The command palette: Every command the goal runs can be run from the command palette by its name: every item of the menu bar is an entry of the palette.
- axHelp step by step: axHelp could run every step of the goal through axKit Tools: each step is a command whose row the inventory opens to axKit Tools. It runs only in an app whose door the user has opened, closed by default, with AI help switched on, Claude Code and the network, and at the user's yes. That a goal's steps stand on its workflow page, which AI help reads, is counted apart and is no way.

## Goals with a step the walk does not match to a row of the inventory

Each step by its cause, the first that fits, with how many goals have it and how it leaves this list. A goal with steps of two causes is under each.

### In a window the script adopts: 2

The step is in a window the script takes over with `adopt` (a hand-over, a new window, another app's form), and the script's lines do not name that window's app, so the walk asks no app's rows. It leaves when the walk can read the adopted window's app from the script.

- Choose to start axFile in the list again (axFile, "Start axFile in the address field"): `menu The list`.
- Hand a picture to the hidden conversation (axHelp, "Close axHelp's conversation and bring the same one back"): `keys ctrl+a`.

### A numbered entry of a list: 5

The inventory leaves a numbered entry of a list out on purpose (`CommandInventory.Kept`): it is the user's data, never a command of the window. It stays.

- Connect again from the menu (axChatLocal, "Connect to a model on a local server"): `menu 1. A running server`.
- Connect to another saved connection from the menu (axChatLocal, "Open a saved connection by its title"): `menu 2. Second server`.
- Remove a project folder (axTask, "Add project folders and search every list"): `menu 1. projects`.
- Switch to a shell of your own (axTerminal, "Add a shell of your own"): `menu 1. Test cmd`.
- Remove a shell of your own (axTerminal, "Add a shell of your own"): `menu 1. Remove Test cmd`.

### A name the inventory leaves out on purpose or never holds: 6

Named in the file's `namedSteps`, each with why: a shell of the computer or a label that holds axKit's version, which the inventory leaves out on purpose (`CommandInventory.Kept`), or an action of the script's own list, the user's data, which it never holds. It stays.

- Check for updates (axDown, "Check for updates and remove axKit"): `menu Check for updates (axKit` (a label that holds axKit's version).
- Fill in an action's form (axTask, "Run the actions of a list"): `menu Find what I type` (an action of the script's own list).
- Stop a running action (axTask, "Run the actions of a list"): `menu Wait` (an action of the script's own list).
- Put a command into axTerminal's command field (axTask, "Run the actions of a list"): `menu Look in the terminal` (an action of the script's own list).
- Switch to another shell (axTerminal, "Switch shells and folders"): `menu Windows PowerShell` (a shell of the computer).
- Switch the shell and find the handed command written for it (axTerminal, "Switch the shell with a handed command still in the field"): `menu Command Prompt` (a shell of the computer).

### A command the inventory does not list yet: 7

The window has the command, and the inventory, written from the windows themselves, does not hold it: the windows did not offer it in the state the inventory's run saw. It leaves once the inventory is written again from a run that reaches it (`AxAutomate --inventory write`).

- Turn a startup program off (axProcess, "Turn a startup program off, on again, or remove it"): `menu Turn off`.
- Turn a startup program on again (axProcess, "Turn a startup program off, on again, or remove it"): `menu Turn on`.
- Turn a Startup folder shortcut off and on again from its details (axProcess, "Turn a startup program off, on again, or remove it"): `menu Turn off`.
- Turn a Store app's startup entry off (axProcess, "Turn a Store app's startup entry off and on again"): `menu Turn off`.
- Turn a Store app's startup entry on again (axProcess, "Turn a Store app's startup entry off and on again"): `menu Turn on`.
- Put a list's items in the order of work (axTask, "See what stands before a date on the timeline"): `menu Order of work, Options, Sort by`.
- Close this window to axKit Tools (mcp, "Open a sensitive window to axKit Tools until it closes"): `menu Close this window to axKit Tools`.

## The rungs of help, from the lowest

1. The keys of the window alone: no key and no menu item, in every window. No rung is asked: the goal needs only the keys every list and text has and the keys of the place it is in, such as a letter that finds an entry of a list. No row of the command inventory names these keys, so no rung of it is counted for them.
2. The menu bar: Alt, Windows' own key, in every window. It opens the menu bar: every command of the window is an item there, with its key beside it.
3. The command palette: F1, the Help menu, in 18 of 18 apps. With nothing typed it lists the rules of the keys, the window's keys and every command, the keys with no menu item among them; a word typed finds a command by its name, and Enter runs it.
4. The keyboard shortcuts: no key; the Help menu, in 18 of 18 apps. The window's keys as a text to read, by heading.
5. The key test: no key; the Help, Diagnostics menu, in 18 of 18 apps. Each key pressed says what it would do, and nothing is done, until the test ends.
6. Read in full: F7, the Context menu, in 12 of 18 apps, in 6 of them by its key under the app's own name for it. Reads in full what you are on: a notice's or a form's text with its explanation, or the window's own reading of where you are.
7. Say the status: F9, the Window menu, in 18 of 18 apps. Says the window's status bar: where you are, and what the last command did.
8. The user guide: no key; the Help menu, in 18 of 18 apps. The app's guide, opened as a text to read by heading.
9. Say why a command is refused: no key; the Options menu, in 18 of 18 apps. A setting: a key that does nothing where it is pressed is followed by the reason in words.
10. Send a report: F4, the Help menu, in 18 of 18 apps. A report of what went wrong, written to the maintainer, kept on the computer first and sent only when you choose.
11. Ask about this window: Shift+F1, the axKit, Claude menu, in 18 of 18 apps. AI help, an optional service that works once you turn it on: Claude answers a question about the window you are in from axKit's guides and the workflow pages, which hold every goal's steps with their keys. Its answer can be wrong, and axKit checks nothing of it.
12. axHelp: Ctrl+Shift+F9, the axKit, Access layers menu, in 18 of 18 apps. A conversation with Claude from anywhere on the computer: it answers from the same guides and pages, and at your yes may carry the steps out through axKit Tools, in the apps you allow. Its answer can be wrong, and axKit checks nothing of it.

## The moments of asking for help

Each moment with the rungs that answer it today, from the lowest.

### What can I do here?

1. The command palette: F1.
2. The keyboard shortcuts: Help menu.
3. The user guide: Help menu.
4. Ask about this window: Shift+F1.
5. axHelp: Ctrl+Shift+F9.

### Which key does this, or what does this key do?

1. The menu bar: Alt.
2. The command palette: F1.
3. The keyboard shortcuts: Help menu.
4. The key test: Help, Diagnostics menu.

### Where am I?

1. Read in full: F7.
2. Say the status: F9.
3. Ask about this window: Shift+F1.

### What just happened?

1. Read in full: F7.
2. Say the status: F9.
3. Ask about this window: Shift+F1.

### What is this question asking me?

1. Read in full: F7.
2. Ask about this window: Shift+F1.

### It did not work: why?

1. Read in full: F7.
2. Say the status: F9.
3. Say why a command is refused: Options menu.
4. Send a report: F4.
5. Ask about this window: Shift+F1.
6. axHelp: Ctrl+Shift+F9.

### I have just opened this app: what is it, and where do I start?

1. The command palette: F1.
2. The keyboard shortcuts: Help menu.
3. The user guide: Help menu.
4. Ask about this window: Shift+F1.

### How do I get done a thing I can name?

1. The menu bar: Alt.
2. The command palette: F1.
3. Ask about this window: Shift+F1.
4. axHelp: Ctrl+Shift+F9.

## Keep, find and organise files

11 goals, 33 tasks: reaches 14, stated 2, in part 2, not yet 15. Goals of the window scripts: 99.

### Search for a file across all my folders

- Search every folder of a drive for a file by its name: not yet.
- Search the files of a folder and its folders for a word inside them: not yet.
- List the files I changed in the last days: not yet.

### Get back a file I deleted

- Undo the last delete, which brings the files back from the Recycle Bin to their folder: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 2, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The command palette 2.
  - Its goals:
    - [Undo a delete](../axKit/workflows/axFile.md#undo-a-delete)
    - [Undo the delete of several entries](../axKit/workflows/axFile.md#undo-the-delete-of-several-entries)
- Restore a file deleted long ago from the Recycle Bin: not yet.
- Empty the Recycle Bin: not yet.

### Use drives and USB sticks

- Hear that a USB stick was plugged in, and open it: not yet.
- Copy files onto a USB stick: stated, as axFile's SPEC.md AF-3.11 with AF-4.5 states it whole; no window script walks it yet.
- Eject a USB stick safely before pulling it out: stated, as axFile's SPEC.md AF-3.11 states it whole; no window script walks it yet.
- Open a shared folder of the network: in part, the part axFile's SPEC.md AF-3.11 states; no window script walks it yet.

### Pack and unpack archives of every kind

- Unpack a 7z, rar or tar archive: not yet.
- Open an archive locked with a password: not yet.

### Move through my folders and files

- Open a folder and move through what it holds: reaches. 10 goals of the scripts.
  - Ways: Keyboard navigation alone 5, A shortcut 3, A menu 4, The command palette 4, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 6, The menu bar 4.
  - Its goals:
    - [Open a folder in axFile](../axKit/workflows/axFile.md#open-a-folder-in-axfile)
    - [Move through the list of files](../axKit/workflows/axFile.md#move-through-the-list-of-files)
    - [Move between the list and the address field](../axKit/workflows/axFile.md#move-between-the-list-and-the-address-field)
    - [Open a folder in the list](../axKit/workflows/axFile.md#open-a-folder-in-the-list)
    - [Go back to the folder above](../axKit/workflows/axFile.md#go-back-to-the-folder-above)
    - [Go to the drives of This PC](../axKit/workflows/axFile.md#go-to-the-drives-of-this-pc)
    - [Open a drive](../axKit/workflows/axFile.md#open-a-drive)
    - [Move down and up the folder tree](../axKit/workflows/axFile.md#move-down-and-up-the-folder-tree)
    - [Refresh the folder after a change from outside](../axKit/workflows/axFile.md#refresh-the-folder-after-a-change-from-outside)
    - [Show hidden files and names that start with a period](../axKit/workflows/axFile.md#show-hidden-files-and-names-that-start-with-a-period)
- Go straight to a folder or a file by its path: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 4, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 2, The command palette 2.
  - Its goals:
    - [Go to a folder by its path](../axKit/workflows/axFile.md#go-to-a-folder-by-its-path)
    - [Go to a folder named by an environment variable](../axKit/workflows/axFile.md#go-to-a-folder-named-by-an-environment-variable)
    - [Go to a file by its path](../axKit/workflows/axFile.md#go-to-a-file-by-its-path)
    - [Complete a path from its first letters](../axKit/workflows/axFile.md#complete-a-path-from-its-first-letters)
    - [Open a completed path](../axKit/workflows/axFile.md#open-a-completed-path)
- Hear the details of a folder or a file: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - Its goals:
    - [Hear the details of a folder or a file](../axKit/workflows/axFile.md#hear-the-details-of-a-folder-or-a-file)
- Start where I left off, in the list or the address field: reaches. 12 goals of the scripts.
  - Ways: Keyboard navigation alone 4, A shortcut 3, A menu 4, The command palette 4, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 7, The menu bar 4, a step the walk does not match to a row of the inventory 1.
  - Its goals:
    - [Open axFile on the last folder](../axKit/workflows/axFile.md#open-axfile-on-the-last-folder)
    - [Start axFile on a folder in the list](../axKit/workflows/axFile.md#start-axfile-on-a-folder-in-the-list)
    - [Start axFile on a file in the list with the file selected](../axKit/workflows/axFile.md#start-axfile-on-a-file-in-the-list-with-the-file-selected)
    - [Start axFile with no path in the list](../axKit/workflows/axFile.md#start-axfile-with-no-path-in-the-list)
    - [Reach the address field from the list after the start](../axKit/workflows/axFile.md#reach-the-address-field-from-the-list-after-the-start)
    - [Choose to start axFile in the address field](../axKit/workflows/axFile.md#choose-to-start-axfile-in-the-address-field)
    - [Start axFile in the address field with the folder's path selected](../axKit/workflows/axFile.md#start-axfile-in-the-address-field-with-the-folders-path-selected)
    - [Start axFile on a file in the address field with the file selected in the list](../axKit/workflows/axFile.md#start-axfile-on-a-file-in-the-address-field-with-the-file-selected-in-the-list)
    - [Open a new window that starts in the address field](../axKit/workflows/axFile.md#open-a-new-window-that-starts-in-the-address-field)
    - [Choose to start axFile in the list again](../axKit/workflows/axFile.md#choose-to-start-axfile-in-the-list-again)
    - [Make the first entry of a folder a bookmark](../axKit/workflows/axFile.md#make-the-first-entry-of-a-folder-a-bookmark)
    - [Start axFile on a bookmark's row and hear no bell](../axKit/workflows/axFile.md#start-axfile-on-a-bookmarks-row-and-hear-no-bell)
- Hear a folder change while I am in it: reaches. 7 goals of the scripts.
  - Ways: Keyboard navigation alone 4, A shortcut 3, A menu 3, The command palette 3, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 4, The menu bar 3.
  - Its goals:
    - [See a file another program writes into the folder shown](../axKit/workflows/axFile.md#see-a-file-another-program-writes-into-the-folder-shown)
    - [Make a folder and hear only your own words](../axKit/workflows/axFile.md#make-a-folder-and-hear-only-your-own-words)
    - [Go up to the file another program wrote right above yours](../axKit/workflows/axFile.md#go-up-to-the-file-another-program-wrote-right-above-yours)
    - [Go down to the file another program wrote right below yours](../axKit/workflows/axFile.md#go-down-to-the-file-another-program-wrote-right-below-yours)
    - [Go up past the place of a file another program removed](../axKit/workflows/axFile.md#go-up-past-the-place-of-a-file-another-program-removed)
    - [Make the entry right above yours a bookmark](../axKit/workflows/axFile.md#make-the-entry-right-above-yours-a-bookmark)
    - [Go up to the entry right above yours after its words changed](../axKit/workflows/axFile.md#go-up-to-the-entry-right-above-yours-after-its-words-changed)

### Find a file I am looking for

- Find a file by its name or a part of it: reaches. 7 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 4, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 2, The command palette 4.
  - Its goals:
    - [Find a file by typing its name](../axKit/workflows/axFile.md#find-a-file-by-typing-its-name)
    - [Find a file by part of its name](../axKit/workflows/axFile.md#find-a-file-by-part-of-its-name)
    - [Go to the next and the previous match](../axKit/workflows/axFile.md#go-to-the-next-and-the-previous-match)
    - [Go back to the previous match](../axKit/workflows/axFile.md#go-back-to-the-previous-match)
    - [Show only the entries whose names contain a word](../axKit/workflows/axFile.md#show-only-the-entries-whose-names-contain-a-word)
    - [Clear the filter](../axKit/workflows/axFile.md#clear-the-filter)
    - [Sort the list by date, size or name](../axKit/workflows/axFile.md#sort-the-list-by-date-size-or-name)
- Find a file I remember only in part: in part, by the goals of "Find a file by its name or a part of it". 7 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 4, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 2, The command palette 4.
  - On the benchmark: [T07, Finding a half-remembered document](benchmark.md#t07-finding-a-half-remembered-document).
- Find a file by what it is about: not yet.

### Organise files into folders

- Make, move, rename, compress and delete files and folders: reaches. 19 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 8, A menu 13, The command palette 13, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 1, The menu bar 13, The command palette 5.
  - On the benchmark: [B.2.1, Organising research materials into folders](benchmark.md#b21-organising-research-materials-into-folders).
  - Its goals:
    - [Make a new folder](../axKit/workflows/axFile.md#make-a-new-folder)
    - [Make a new text file](../axKit/workflows/axFile.md#make-a-new-text-file)
    - [Move selected files into a new folder](../axKit/workflows/axFile.md#move-selected-files-into-a-new-folder)
    - [Rename a folder](../axKit/workflows/axFile.md#rename-a-folder)
    - [Delete a folder to the Recycle Bin](../axKit/workflows/axFile.md#delete-a-folder-to-the-recycle-bin)
    - [Compress a folder to a zip file](../axKit/workflows/axFile.md#compress-a-folder-to-a-zip-file)
    - [Compress selected files into one zip file](../axKit/workflows/axFile.md#compress-selected-files-into-one-zip-file)
    - [Extract a zip file here](../axKit/workflows/axFile.md#extract-a-zip-file-here)
    - [Undo a rename](../axKit/workflows/axFile.md#undo-a-rename)
    - [Undo a new folder](../axKit/workflows/axFile.md#undo-a-new-folder)
    - [Undo a move to a folder](../axKit/workflows/axFile.md#undo-a-move-to-a-folder)
    - [Undo a compress](../axKit/workflows/axFile.md#undo-a-compress)
    - [Move a file into a folder by typing its name](../axKit/workflows/axFile.md#move-a-file-into-a-folder-by-typing-its-name)
    - [Undo the move](../axKit/workflows/axFile.md#undo-the-move)
    - [Complete the folder with Alt and Down](../axKit/workflows/axFile.md#complete-the-folder-with-alt-and-down)
    - [Undo a new text file](../axKit/workflows/axFile.md#undo-a-new-text-file)
    - [Make a new Markdown file and a new JSON file](../axKit/workflows/axFile.md#make-a-new-markdown-file-and-a-new-json-file)
    - [Make a new JSON file](../axKit/workflows/axFile.md#make-a-new-json-file)
    - [Rename the folder once the program has ended](../axKit/workflows/axFile.md#rename-the-folder-once-the-program-has-ended)
- Select several files and act on them at once: reaches. 7 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 3, A menu 3, The command palette 3, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 3, The menu bar 3, The command palette 1.
  - On the benchmark: [B.2.2, Acting on many files at once](benchmark.md#b22-acting-on-many-files-at-once).
  - Its goals:
    - [Select several entries](../axKit/workflows/axFile.md#select-several-entries)
    - [Select all the entries](../axKit/workflows/axFile.md#select-all-the-entries)
    - [Clear the selection](../axKit/workflows/axFile.md#clear-the-selection)
    - [Select a run of entries in a row](../axKit/workflows/axFile.md#select-a-run-of-entries-in-a-row)
    - [Select every entry from here to the last](../axKit/workflows/axFile.md#select-every-entry-from-here-to-the-last)
    - [Select entries without an operation](../axKit/workflows/axFile.md#select-entries-without-an-operation)
    - [Select every entry from the marked one to here](../axKit/workflows/axFile.md#select-every-entry-from-the-marked-one-to-here)
- Go back over what I did to files, and undo it: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 3, A menu 5, The command palette 5, axHelp step by step 2.
  - Lowest rung: The menu bar 5, The command palette 1.
  - Its goals:
    - [See the last operation in the status bar](../axKit/workflows/axFile.md#see-the-last-operation-in-the-status-bar)
    - [Read the recent operations again](../axKit/workflows/axFile.md#read-the-recent-operations-again)
    - [Go to the folder of an operation from Recent operations](../axKit/workflows/axFile.md#go-to-the-folder-of-an-operation-from-recent-operations)
    - [Undo the newest operation by its key](../axKit/workflows/axFile.md#undo-the-newest-operation-by-its-key)
    - [Go to an operation done in another folder](../axKit/workflows/axFile.md#go-to-an-operation-done-in-another-folder)
    - [Undo the newest operation from the folder list](../axKit/workflows/axFile.md#undo-the-newest-operation-from-the-folder-list)

### Keep the folders and files I use at hand

- Bookmark folders and files and go to them: reaches. 15 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 12, A menu 11, The command palette 11, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 3, The menu bar 11, The command palette 1.
  - Its goals:
    - [Add a folder to the bookmarks and remove it](../axKit/workflows/axFile.md#add-a-folder-to-the-bookmarks-and-remove-it)
    - [Remove the folder from the bookmarks](../axKit/workflows/axFile.md#remove-the-folder-from-the-bookmarks)
    - [Keep a bookmark from the address field](../axKit/workflows/axFile.md#keep-a-bookmark-from-the-address-field)
    - [Add a folder to the bookmarks](../axKit/workflows/axFile.md#add-a-folder-to-the-bookmarks)
    - [Open the bookmarks and move through them](../axKit/workflows/axFile.md#open-the-bookmarks-and-move-through-them)
    - [Filter the bookmarks by typing](../axKit/workflows/axFile.md#filter-the-bookmarks-by-typing)
    - [Go to a bookmark from the list](../axKit/workflows/axFile.md#go-to-a-bookmark-from-the-list)
    - [Remove a bookmark from the list](../axKit/workflows/axFile.md#remove-a-bookmark-from-the-list)
    - [Add the folder in focus to the bookmarks](../axKit/workflows/axFile.md#add-the-folder-in-focus-to-the-bookmarks)
    - [Add a file to the bookmarks](../axKit/workflows/axFile.md#add-a-file-to-the-bookmarks)
    - [Show a bookmarked file from the bookmarks](../axKit/workflows/axFile.md#show-a-bookmarked-file-from-the-bookmarks)
    - [Hear the bell when the selection comes onto a bookmark](../axKit/workflows/axFile.md#hear-the-bell-when-the-selection-comes-onto-a-bookmark)
    - [Add the selected entries to the bookmarks](../axKit/workflows/axFile.md#add-the-selected-entries-to-the-bookmarks)
    - [Remove the selected entries from the bookmarks](../axKit/workflows/axFile.md#remove-the-selected-entries-from-the-bookmarks)
    - [Hear the bell and the word bookmark on a match in the address field](../axKit/workflows/axFile.md#hear-the-bell-and-the-word-bookmark-on-a-match-in-the-address-field)
- Open a folder I used lately: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - Its goals:
    - [Open a recent folder from the command palette](../axKit/workflows/axFile.md#open-a-recent-folder-from-the-command-palette)

### Open a file in the app that suits it

- Read or play a file from the list of files: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 2, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 4, The menu bar 1.
  - Its goals:
    - [Read a file in axPreview](../axKit/workflows/axFile.md#read-a-file-in-axpreview)
    - [Read another file in the same axPreview window](../axKit/workflows/axFile.md#read-another-file-in-the-same-axpreview-window)
    - [Open a folder in a new axFile window](../axKit/workflows/axFile.md#open-a-folder-in-a-new-axfile-window)
    - [Show a file in the open window](../axKit/workflows/axPreview.md#show-a-file-in-the-open-window)
    - [Open a second window](../axKit/workflows/axPreview.md#open-a-second-window)
- Show the file I work on among the files of its folder: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 2, The command palette 2, axHelp step by step 2.
  - Lowest rung: The menu bar 2.
  - Its goals:
    - [Show the file of an axDown window in axFile](../axKit/workflows/axFile.md#show-the-file-of-an-axdown-window-in-axfile)
    - [Show the current file in another app](../axKit/workflows/axDown.md#show-the-current-file-in-another-app)

### Share and sync files kept online

- Find a document on a shared site of many folders: not yet.
  - On the benchmark: [T05, Finding a document many folders down a SharePoint site](benchmark.md#t05-finding-a-document-many-folders-down-a-sharepoint-site).
- Choose who may open a file: not yet.
  - On the benchmark: [B.1.1, Setting who a file is shared with](benchmark.md#b11-setting-who-a-file-is-shared-with).
- Know whether my files are in sync: not yet.
  - On the benchmark: [B.1.2, Knowing whether files are in sync](benchmark.md#b12-knowing-whether-files-are-in-sync).
- Bring back an earlier version of a file: not yet.
  - On the benchmark: [B.1.3, Restoring an earlier version](benchmark.md#b13-restoring-an-earlier-version).

### Keep a backup of my files

- Know that a backup finished: not yet.
  - On the benchmark: [B.2.3, Knowing that a backup finished](benchmark.md#b23-knowing-that-a-backup-finished).
- Bring a file back from a backup: not yet.

## Read and write documents

12 goals, 40 tasks: reaches 22, stated 0, in part 1, not yet 17. Goals of the window scripts: 133.

### Check and polish what I wrote

- Check the spelling of a document word by word: not yet.
- Check the grammar and the style of a text: not yet.
- Count the words and characters of a document: not yet.
- Replace a word everywhere it stands in a document: not yet.

### Work on Word documents with others

- Change a Word document and save it as Word again: not yet.
- Read the comments of a document and answer them: not yet.
- Add a footnote and read the footnotes: not yet.
- Give a Word document headings by its styles: not yet.

### Fill in a PDF

- Fill in the fields of a PDF form and save it: not yet.
- Sign a PDF: not yet.

### Open, save and switch documents

- Open a text file, or start a new one: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 0, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 5.
  - Its goals:
    - [Open axDown with an empty document](../axKit/workflows/axDown.md#open-axdown-with-an-empty-document)
    - [Open a file in axDown](../axKit/workflows/axDown.md#open-a-file-in-axdown)
    - [Open a text file without naming an app](../axKit/workflows/axDown.md#open-a-text-file-without-naming-an-app)
    - [Start a new file by its name](../axKit/workflows/axDown.md#start-a-new-file-by-its-name)
    - [Hear why a file that is not text will not open](../axKit/workflows/axDown.md#hear-why-a-file-that-is-not-text-will-not-open)
- Save my changes, and keep them safe from another program's: reaches. 7 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 5, A menu 6, The command palette 6, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 6.
  - Its goals:
    - [Save a change to a file](../axKit/workflows/axDown.md#save-a-change-to-a-file)
    - [Open a new empty window](../axKit/workflows/axDown.md#open-a-new-empty-window)
    - [Start a new document when the text has changes](../axKit/workflows/axDown.md#start-a-new-document-when-the-text-has-changes)
    - [Reload a file that another program changed](../axKit/workflows/axDown.md#reload-a-file-that-another-program-changed)
    - [Save over the changes of another program](../axKit/workflows/axDown.md#save-over-the-changes-of-another-program)
    - [Create a file by saving it](../axKit/workflows/axDown.md#create-a-file-by-saving-it)
    - [Close a window without saving its changes](../axKit/workflows/axDown.md#close-a-window-without-saving-its-changes)

### Read a document

- Read a text by line, word, paragraph and page: reaches. 11 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 10, A menu 3, The command palette 3, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 7, The menu bar 4.
  - Its goals:
    - [Read the text line by line and word by word](../axKit/workflows/axDown.md#read-the-text-line-by-line-and-word-by-word)
    - [Move by paragraph](../axKit/workflows/axDown.md#move-by-paragraph)
    - [Hear the line and column](../axKit/workflows/axDown.md#hear-the-line-and-column)
    - [Move by line however word wrap shows it](../axKit/workflows/axDown.md#move-by-line-however-word-wrap-shows-it)
    - [Turn word wrap off and on](../axKit/workflows/axDown.md#turn-word-wrap-off-and-on)
    - [Move by page](../axKit/workflows/axDown.md#move-by-page)
    - [Turn on navigation mode](../axKit/workflows/axDown.md#turn-on-navigation-mode)
    - [Move by single letters](../axKit/workflows/axDown.md#move-by-single-letters)
    - [Go back to edit mode and type](../axKit/workflows/axDown.md#go-back-to-edit-mode-and-type)
    - [Down after Page Down to the start of a wrapped row goes from that row](../axKit/workflows/axDown.md#down-after-page-down-to-the-start-of-a-wrapped-row-goes-from-that-row)
    - [Down after the focus comes back to the start of a wrapped row goes from that row](../axKit/workflows/axDown.md#down-after-the-focus-comes-back-to-the-start-of-a-wrapped-row-goes-from-that-row)
- Move by headings, lists, links and tables: reaches. 12 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 12, A menu 5, The command palette 5, axHelp step by step 2.
  - Lowest rung: The menu bar 12.
  - Its goals:
    - [Move to the next heading](../axKit/workflows/axDown.md#move-to-the-next-heading)
    - [Move back to the previous heading](../axKit/workflows/axDown.md#move-back-to-the-previous-heading)
    - [Move to a heading of one level](../axKit/workflows/axDown.md#move-to-a-heading-of-one-level)
    - [Move by heading from the menu](../axKit/workflows/axDown.md#move-by-heading-from-the-menu)
    - [Move to the next link](../axKit/workflows/axDown.md#move-to-the-next-link)
    - [Move back to the previous link](../axKit/workflows/axDown.md#move-back-to-the-previous-link)
    - [Move by list and by list item](../axKit/workflows/axDown.md#move-by-list-and-by-list-item)
    - [Move to a block quote or a table](../axKit/workflows/axDown.md#move-to-a-block-quote-or-a-table)
    - [Move to a table](../axKit/workflows/axDown.md#move-to-a-table)
    - [Go to a heading underlined with dashes](../axKit/workflows/axDown.md#go-to-a-heading-underlined-with-dashes)
    - [Move a heading up with its underline](../axKit/workflows/axDown.md#move-a-heading-up-with-its-underline)
    - [Make an underlined heading one level deeper](../axKit/workflows/axDown.md#make-an-underlined-heading-one-level-deeper)
- Look at a file without changing it: reaches. 9 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 5, A menu 2, The command palette 2, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 4, The menu bar 4, The command palette 1.
  - Its goals:
    - [Open a text file in axPreview](../axKit/workflows/axPreview.md#open-a-text-file-in-axpreview)
    - [Read the text line by line](../axKit/workflows/axPreview.md#read-the-text-line-by-line)
    - [Go to a line by its number](../axKit/workflows/axPreview.md#go-to-a-line-by-its-number)
    - [Find a word in the text](../axKit/workflows/axPreview.md#find-a-word-in-the-text)
    - [Turn word wrap off and on](../axKit/workflows/axPreview.md#turn-word-wrap-off-and-on)
    - [Reload the file after a change](../axKit/workflows/axPreview.md#reload-the-file-after-a-change)
    - [Read a file's details](../axKit/workflows/axPreview.md#read-a-files-details-1)
    - [Find a line of the details by typing its first letters](../axKit/workflows/axPreview.md#find-a-line-of-the-details-by-typing-its-first-letters)
    - [Move between the text and the details](../axKit/workflows/axPreview.md#move-between-the-text-and-the-details)

### Find a place in a document

- Find a word, and go to a line by its number: reaches. 3 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 3, A menu 3, The command palette 3, axHelp step by step 1.
  - Lowest rung: The menu bar 3.
  - Its goals:
    - [Find a word in the text](../axKit/workflows/axDown.md#find-a-word-in-the-text)
    - [Go to the next and the previous match](../axKit/workflows/axDown.md#go-to-the-next-and-the-previous-match)
    - [Go to a line by its number](../axKit/workflows/axDown.md#go-to-a-line-by-its-number)

### Write and edit text

- Type, undo and redo, and hear the new lines: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 2, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2, The menu bar 2.
  - Its goals:
    - [Type text, then undo and redo it](../axKit/workflows/axDown.md#type-text-then-undo-and-redo-it)
    - [Start a new line and hear it said](../axKit/workflows/axDown.md#start-a-new-line-and-hear-it-said)
    - [Split a line in two](../axKit/workflows/axDown.md#split-a-line-in-two)
    - [Turn the spoken new line off and on](../axKit/workflows/axDown.md#turn-the-spoken-new-line-off-and-on)
- Add lines, and read the long ones: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 4, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 3, The menu bar 1.
  - Its goals:
    - [Add a new line after the paragraph](../axKit/workflows/axDown.md#add-a-new-line-after-the-paragraph)
    - [Add a new line at the end of the text](../axKit/workflows/axDown.md#add-a-new-line-at-the-end-of-the-text)
    - [Read a long line with word wrap off, one character at a time](../axKit/workflows/axDown.md#read-a-long-line-with-word-wrap-off-one-character-at-a-time)
    - [Read a long line with word wrap off in a proportional font](../axKit/workflows/axDown.md#read-a-long-line-with-word-wrap-off-in-a-proportional-font)
- Move lines, sections and list items: reaches. 8 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 8, A menu 7, The command palette 7, axHelp step by step 1.
  - Lowest rung: The menu bar 8.
  - Its goals:
    - [Move a line down and back up](../axKit/workflows/axDown.md#move-a-line-down-and-back-up)
    - [Move a heading's section past the next one of its level](../axKit/workflows/axDown.md#move-a-headings-section-past-the-next-one-of-its-level)
    - [Move a section first among its level](../axKit/workflows/axDown.md#move-a-section-first-among-its-level)
    - [Move a line to the top of its section](../axKit/workflows/axDown.md#move-a-line-to-the-top-of-its-section)
    - [Make a list item deeper and shallower](../axKit/workflows/axDown.md#make-a-list-item-deeper-and-shallower)
    - [Go to the end and the start of a heading section](../axKit/workflows/axDown.md#go-to-the-end-and-the-start-of-a-heading-section)
    - [Move by paragraph in a text file](../axKit/workflows/axDown.md#move-by-paragraph-in-a-text-file)
    - [Make a numbered item the first under the one above](../axKit/workflows/axDown.md#make-a-numbered-item-the-first-under-the-one-above)
- Select, copy and cut text, and hear what was taken: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 6, A menu 4, The command palette 4, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2, The menu bar 4.
  - Its goals:
    - [Copy a selection and hear how it begins](../axKit/workflows/axDown.md#copy-a-selection-and-hear-how-it-begins)
    - [Cut a selection, hear it, and the text is gone](../axKit/workflows/axDown.md#cut-a-selection-hear-it-and-the-text-is-gone)
    - [Select all the text](../axKit/workflows/axJSON.md#select-all-the-text)
    - [Select all the text from the command palette](../axKit/workflows/axJSON.md#select-all-the-text-from-the-command-palette)
    - [Select all the text](../axKit/workflows/axPreview.md#select-all-the-text)
    - [Select all the text from the command palette](../axKit/workflows/axPreview.md#select-all-the-text-from-the-command-palette)

### Give a document its structure and format

- Make headings, bold and italic words, and lists: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 2, A menu 5, The command palette 5, axHelp step by step 3.
  - Lowest rung: The menu bar 5.
  - Its goals:
    - [Make a line a heading and change its level](../axKit/workflows/axDown.md#make-a-line-a-heading-and-change-its-level)
    - [Set a heading's level from the menu](../axKit/workflows/axDown.md#set-a-headings-level-from-the-menu)
    - [Make the word at the caret bold and take it off again](../axKit/workflows/axDown.md#make-the-word-at-the-caret-bold-and-take-it-off-again)
    - [Make the selected words italic](../axKit/workflows/axDown.md#make-the-selected-words-italic)
    - [Make several lines list items and undo it in one step](../axKit/workflows/axDown.md#make-several-lines-list-items-and-undo-it-in-one-step)
- Make a table a reader can follow: in part. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - On the benchmark: [C.1.3, Making accessible tables](benchmark.md#c13-making-accessible-tables).
  - Its goals:
    - [Put in a table and type into its first cell](../axKit/workflows/axDown.md#put-in-a-table-and-type-into-its-first-cell)
- Lay out a paper as a journal asks: not yet.
  - On the benchmark: [C.1.1, Formatting a paper for a journal](benchmark.md#c11-formatting-a-paper-for-a-journal).
- Print a document: not yet.
- Save a document as a PDF: not yet.

### Read documents of other kinds

- Read a Word or an OpenDocument text: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 2, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 2.
  - Its goals:
    - [Read a Word document](../axKit/workflows/axPreview.md#read-a-word-document)
    - [Read an OpenDocument text by its headings](../axKit/workflows/axPreview.md#read-an-opendocument-text-by-its-headings)
- See what a zip file holds: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 0, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1.
  - Its goals:
    - [Read the contents of a zip](../axKit/workflows/axPreview.md#read-the-contents-of-a-zip)
- Read the text in a picture: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 2, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 1.
  - Its goals:
    - [Read the text in a picture](../axKit/workflows/axPreview.md#read-the-text-in-a-picture)
    - [Read the text of a picture on the clipboard](../axKit/workflows/axPreview.md#read-the-text-of-a-picture-on-the-clipboard)
- Read what any other file holds: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 0, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2.
  - Its goals:
    - [Preview a sound file](../axKit/workflows/axPreview.md#preview-a-sound-file)
    - [Read the text inside any other file](../axKit/workflows/axPreview.md#read-the-text-inside-any-other-file)
- Read a paper laid out in two columns: not yet.
  - On the benchmark: [T08, Reading two-column papers in PDF](benchmark.md#t08-reading-two-column-papers-in-pdf).
- Read a printed letter by scanning it: not yet.

### Follow the changes in a shared document

- Compare two versions by their tracked changes: not yet.
  - On the benchmark: [T06, Comparing two versions of a document by its tracked changes](benchmark.md#t06-comparing-two-versions-of-a-document-by-its-tracked-changes).
- Follow what each co-author changed: not yet.
  - On the benchmark: [C.1.2, Following the co-authors' changes](benchmark.md#c12-following-the-co-authors-changes).

### Edit structured data files

- Open a data file: reaches. 3 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2, The menu bar 1.
  - Its goals:
    - [Open axJSON with an empty document](../axKit/workflows/axJSON.md#open-axjson-with-an-empty-document)
    - [Open a JSON file](../axKit/workflows/axJSON.md#open-a-json-file)
    - [Reload a file that another program changed](../axKit/workflows/axJSON.md#reload-a-file-that-another-program-changed)
- Move through a data file by its structure: reaches. 11 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 11, A menu 2, The command palette 2, axHelp step by step 2.
  - Lowest rung: The menu bar 11.
  - Its goals:
    - [Move from key to key](../axKit/workflows/axJSON.md#move-from-key-to-key)
    - [Move back from key to key](../axKit/workflows/axJSON.md#move-back-from-key-to-key)
    - [Move to the next object and back to the whole file](../axKit/workflows/axJSON.md#move-to-the-next-object-and-back-to-the-whole-file)
    - [Move through arrays and their items](../axKit/workflows/axJSON.md#move-through-arrays-and-their-items)
    - [Move from item to item of an array](../axKit/workflows/axJSON.md#move-from-item-to-item-of-an-array)
    - [Move by the structure from the Navigation menu](../axKit/workflows/axJSON.md#move-by-the-structure-from-the-navigation-menu)
    - [Go to the next and the previous error](../axKit/workflows/axJSON.md#go-to-the-next-and-the-previous-error)
    - [Go from value to value](../axKit/workflows/axJSON.md#go-from-value-to-value)
    - [Move a member one place down](../axKit/workflows/axJSON.md#move-a-member-one-place-down)
    - [Move an element of an array last](../axKit/workflows/axJSON.md#move-an-element-of-an-array-last)
    - [Move a member into the object before it and out again](../axKit/workflows/axJSON.md#move-a-member-into-the-object-before-it-and-out-again)
- Lay out and repair a data file: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 4, A menu 2, The command palette 2, axHelp step by step 2.
  - Lowest rung: The menu bar 4.
  - Its goals:
    - [Format a file written on one line](../axKit/workflows/axJSON.md#format-a-file-written-on-one-line)
    - [Format and repair a broken file](../axKit/workflows/axJSON.md#format-and-repair-a-broken-file)
    - [Repair a single-quoted value](../axKit/workflows/axJSON.md#repair-a-single-quoted-value)
    - [Undo and redo a format](../axKit/workflows/axJSON.md#undo-and-redo-a-format)
- Write a configuration by choosing its values: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 6, A menu 3, The command palette 3, axHelp step by step 1.
  - Lowest rung: The menu bar 6.
  - Its goals:
    - [Choose a value from the values a member can take](../axKit/workflows/axJSON.md#choose-a-value-from-the-values-a-member-can-take)
    - [Change a value in line to the next and the previous](../axKit/workflows/axJSON.md#change-a-value-in-line-to-the-next-and-the-previous)
    - [Add a member an object can have](../axKit/workflows/axJSON.md#add-a-member-an-object-can-have)
    - [Add a key to an action and choose it](../axKit/workflows/axJSON.md#add-a-key-to-an-action-and-choose-it)
    - [Choose the new key's value](../axKit/workflows/axJSON.md#choose-the-new-keys-value)
    - [Choose an item's value through its link to the list's configuration](../axKit/workflows/axJSON.md#choose-an-items-value-through-its-link-to-the-lists-configuration)

### Put in text I use often

- Put a template in where I write: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 3, A menu 3, The command palette 3, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 4.
  - Its goals:
    - [Put a template into the field and type at its caret](../axKit/workflows/axCalc.md#put-a-template-into-the-field-and-type-at-its-caret)
    - [Put a template in around the selected text](../axKit/workflows/axCalc.md#put-a-template-in-around-the-selected-text)
    - [Type a template into the field with a workflow step](../axKit/workflows/axCalc.md#type-a-template-into-the-field-with-a-workflow-step)
    - [Make the selected word a link and type its address](../axKit/workflows/axDown.md#make-the-selected-word-a-link-and-type-its-address)
    - [Put in a template of your own from the command palette, with the selected words carried into it](../axKit/workflows/axDown.md#put-in-a-template-of-your-own-from-the-command-palette-with-the-selected-words-carried-into-it)
- Find a template and use it in any program: reaches. 13 goals of the scripts.
  - Ways: Keyboard navigation alone 5, A shortcut 4, A menu 5, The command palette 5, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 7, The menu bar 5, The command palette 1.
  - Its goals:
    - [Move through the templates](../axKit/workflows/axTemplate.md#move-through-the-templates)
    - [Find a template by a word of its name or its text](../axKit/workflows/axTemplate.md#find-a-template-by-a-word-of-its-name-or-its-text)
    - [Read a template before using it](../axKit/workflows/axTemplate.md#read-a-template-before-using-it)
    - [Copy a template without putting it in](../axKit/workflows/axTemplate.md#copy-a-template-without-putting-it-in)
    - [Search for templates with the selected text](../axKit/workflows/axTemplate.md#search-for-templates-with-the-selected-text)
    - [Hear that no template matches the word to replace](../axKit/workflows/axTemplate.md#hear-that-no-template-matches-the-word-to-replace)
    - [Open the browser from the launcher](../axKit/workflows/axTemplate.md#open-the-browser-from-the-launcher)
    - [Bring up the launcher for the first time after it started with Windows](../axKit/workflows/axTemplate.md#bring-up-the-launcher-for-the-first-time-after-it-started-with-windows)
    - [Hide the launcher and bring it up again](../axKit/workflows/axTemplate.md#hide-the-launcher-and-bring-it-up-again)
    - [Bring up the launcher with the selected text](../axKit/workflows/axTemplate.md#bring-up-the-launcher-with-the-selected-text)
    - [Quit the launcher](../axKit/workflows/axTemplate.md#quit-the-launcher)
    - [Bring up the launcher with nothing taken](../axKit/workflows/axTemplate.md#bring-up-the-launcher-with-nothing-taken)
    - [Quit the launcher](../axKit/workflows/axTemplate.md#quit-the-launcher-1)
- Make, rename and put away templates: reaches. 9 goals of the scripts.
  - Ways: Keyboard navigation alone 2, A shortcut 7, A menu 6, The command palette 6, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 3, The menu bar 6.
  - Its goals:
    - [Make a template](../axKit/workflows/axTemplate.md#make-a-template)
    - [Write the text of a template in its form](../axKit/workflows/axTemplate.md#write-the-text-of-a-template-in-its-form)
    - [Rename a template](../axKit/workflows/axTemplate.md#rename-a-template)
    - [Archive a template and bring it back](../axKit/workflows/axTemplate.md#archive-a-template-and-bring-it-back)
    - [Rename a template from its Title field](../axKit/workflows/axTemplate.md#rename-a-template-from-its-title-field)
    - [Archive several templates at once](../axKit/workflows/axTemplate.md#archive-several-templates-at-once)
    - [Bring the archived templates back](../axKit/workflows/axTemplate.md#bring-the-archived-templates-back)
    - [Make a template from the text and go back](../axKit/workflows/axTemplate.md#make-a-template-from-the-text-and-go-back)
    - [Make a template from the text and stay in Templates](../axKit/workflows/axTemplate.md#make-a-template-from-the-text-and-stay-in-templates)

## Talk with people: mail, messages and meetings

8 goals, 27 tasks: reaches 0, stated 0, in part 0, not yet 27. Goals of the window scripts: 0.

### Answer the invitations I am sent

- Accept or decline an invitation to a meeting: not yet.
- Invite people to a meeting: not yet.

### Keep junk out of my mail

- Mark a message as junk: not yet.
- Look through the junk folder for a message I need: not yet.
- Stop the mail of a list I no longer want: not yet.

### Call and text people

- Make and answer a voice call on the computer: not yet.
- Send and read text messages of my phone: not yet.

### Follow and post on social media

- Read the posts of the people I follow: not yet.
- Write a post and answer one: not yet.

### Find what needs me in my mail

- Pick out the urgent messages of a full inbox: not yet.
  - On the benchmark: [T01, Scanning the inbox for urgent messages](benchmark.md#t01-scanning-the-inbox-for-urgent-messages).
- Gather what a long thread asks of me: not yet.
  - On the benchmark: [A.1.1, Extracting the action items of an e-mail thread](benchmark.md#a11-extracting-the-action-items-of-an-e-mail-thread).
- Find an old message: not yet.
  - On the benchmark: [A.1.4, Searching old e-mail](benchmark.md#a14-searching-old-e-mail).

### Write, answer and file mail

- Write and send a message: not yet.
- Answer a message: not yet.
- Open and save what a message brings: not yet.
  - On the benchmark: [A.1.2, Managing e-mail attachments](benchmark.md#a12-managing-e-mail-attachments).
- Sort incoming mail by rules: not yet.
  - On the benchmark: [A.1.3, Setting up e-mail rules and filters](benchmark.md#a13-setting-up-e-mail-rules-and-filters).
- Keep my contacts: not yet.

### Follow and join conversations in chat

- Follow a conversation with its replies: not yet.
  - On the benchmark: [T02, Following the threads of a Teams channel](benchmark.md#t02-following-the-threads-of-a-teams-channel).
- Keep up with many channels: not yet.
  - On the benchmark: [A.2.1, Keeping up with many channels](benchmark.md#a21-keeping-up-with-many-channels).
- React to a message: not yet.
  - On the benchmark: [A.2.2, Reacting to a message](benchmark.md#a22-reacting-to-a-message).
- Find what a channel decided before: not yet.
  - On the benchmark: [A.2.3, Searching a channel's history](benchmark.md#a23-searching-a-channels-history).
- Write in a channel: not yet.

### Take part in a video meeting

- Join a meeting, and hear why it did not connect: not yet.
  - On the benchmark: [A.3.1, Joining a meeting that fails to connect](benchmark.md#a31-joining-a-meeting-that-fails-to-connect).
- Follow what a speaker shows on the screen: not yet.
  - On the benchmark: [T03, Following a shared screen in a video meeting](benchmark.md#t03-following-a-shared-screen-in-a-video-meeting).
- Run small groups in a meeting: not yet.
  - On the benchmark: [A.3.2, Running a meeting's breakout rooms](benchmark.md#a32-running-a-meetings-breakout-rooms).
- Record a meeting, and know it is recording: not yet.
  - On the benchmark: [A.3.3, Recording a meeting](benchmark.md#a33-recording-a-meeting).
- Turn my microphone on and off, and ask to speak: not yet.

## Use the web and find information

5 goals, 18 tasks: reaches 0, stated 0, in part 0, not yet 18. Goals of the window scripts: 0.

### Work in my web browser

- Open, move between and close tabs: not yet.
- Sign in to a site, and stay signed in: not yet.
- Get past a banner that asks about cookies: not yet.
- Find a page I visited before: not yet.

### Use the sites of everyday life

- Find a place and the way there on a map: not yet.
- Find and play a video on a video site: not yet.
- Book a train, a flight or a hotel: not yet.
- Read the news: not yet.

### Read and move through web pages

- Open a web page and read it: not yet.
- Move through a page by its headings, links and regions: not yet.
- Search the web: not yet.
- Download a file: not yet.
- Keep pages to come back to: not yet.

### Get through the forms and checks of a site

- Prove I am a person to a site: not yet.
  - On the benchmark: [I.2.1, Getting past a CAPTCHA](benchmark.md#i21-getting-past-a-captcha).
- Find which field of a form is wrong: not yet.
  - On the benchmark: [I.2.2, Finding the error in a form](benchmark.md#i22-finding-the-error-in-a-form).
- Know whether a page is still loading: not yet.
  - On the benchmark: [I.2.3, Knowing that a page is still loading](benchmark.md#i23-knowing-that-a-page-is-still-loading).

### Do my business online

- Buy something: not yet.
- Pay a bill, or see an account: not yet.

## Plan my time and my work

8 goals, 20 tasks: reaches 9, stated 0, in part 0, not yet 11. Goals of the window scripts: 99.

### Keep notes

- Write a note and find it again later: not yet.
- Sort my notes into topics: not yet.

### Work across time zones

- Tell what time it is in another city: not yet.
- Find an hour that suits people in several time zones: not yet.

### Keep lists of what to do

- Move through my lists and the fields of their items: reaches. 17 goals of the scripts.
  - Ways: Keyboard navigation alone 6, A shortcut 11, A menu 10, The command palette 10, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 6, The menu bar 10, The command palette 1.
  - Its goals:
    - [Move among the lists by their headings](../axKit/workflows/axTask.md#move-among-the-lists-by-their-headings)
    - [Open a list](../axKit/workflows/axTask.md#open-a-list)
    - [Hear the status bar](../axKit/workflows/axTask.md#hear-the-status-bar)
    - [Open an item's fields](../axKit/workflows/axTask.md#open-an-items-fields)
    - [Move between the list and the fields](../axKit/workflows/axTask.md#move-between-the-list-and-the-fields)
    - [Mark a task done or not done](../axKit/workflows/axTask.md#mark-a-task-done-or-not-done)
    - [Set a due date by typing a weekday](../axKit/workflows/axTask.md#set-a-due-date-by-typing-a-weekday)
    - [Give a field its first value](../axKit/workflows/axTask.md#give-a-field-its-first-value)
    - [Change a choice to its previous or next value](../axKit/workflows/axTask.md#change-a-choice-to-its-previous-or-next-value)
    - [Set a check field on or off](../axKit/workflows/axTask.md#set-a-check-field-on-or-off)
    - [Rename an item](../axKit/workflows/axTask.md#rename-an-item)
    - [Add an item](../axKit/workflows/axTask.md#add-an-item)
    - [Archive an item and undo it](../axKit/workflows/axTask.md#archive-an-item-and-undo-it)
    - [Hear every field of an item](../axKit/workflows/axTask.md#hear-every-field-of-an-item)
    - [Show all tasks, the soonest due first](../axKit/workflows/axTask.md#show-all-tasks-the-soonest-due-first)
    - [Come back to the list you had](../axKit/workflows/axTask.md#come-back-to-the-list-you-had)
    - [Open a folder of lists used lately](../axKit/workflows/axTask.md#open-a-folder-of-lists-used-lately-1)
- Make lists, group them and give them their fields: reaches. 29 goals of the scripts.
  - Ways: Keyboard navigation alone 10, A shortcut 16, A menu 16, The command palette 16, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 10, The menu bar 16, The command palette 3.
  - Its goals:
    - [Read a list's details](../axKit/workflows/axTask.md#read-a-lists-details)
    - [Write notes of several lines](../axKit/workflows/axTask.md#write-notes-of-several-lines)
    - [Link one item to another](../axKit/workflows/axTask.md#link-one-item-to-another)
    - [Make a checklist a plain list and back](../axKit/workflows/axTask.md#make-a-checklist-a-plain-list-and-back)
    - [Make a plain list a checklist again](../axKit/workflows/axTask.md#make-a-plain-list-a-checklist-again)
    - [Make a new list](../axKit/workflows/axTask.md#make-a-new-list)
    - [Hide and show done tasks](../axKit/workflows/axTask.md#hide-and-show-done-tasks)
    - [Move a list into a new section](../axKit/workflows/axTask.md#move-a-list-into-a-new-section)
    - [Move among the sections by their headings](../axKit/workflows/axTask.md#move-among-the-sections-by-their-headings)
    - [Make a new list in a section](../axKit/workflows/axTask.md#make-a-new-list-in-a-section)
    - [Put a list in a section from its details](../axKit/workflows/axTask.md#put-a-list-in-a-section-from-its-details)
    - [Move a list back to Your lists](../axKit/workflows/axTask.md#move-a-list-back-to-your-lists)
    - [Archive a list and undo it](../axKit/workflows/axTask.md#archive-a-list-and-undo-it)
    - [Rename a list](../axKit/workflows/axTask.md#rename-a-list)
    - [Read which fields a list's items have](../axKit/workflows/axTask.md#read-which-fields-a-lists-items-have)
    - [Take a field out of a list and keep its values](../axKit/workflows/axTask.md#take-a-field-out-of-a-list-and-keep-its-values)
    - [Put a field back and find its values again](../axKit/workflows/axTask.md#put-a-field-back-and-find-its-values-again)
    - [Give a list its configuration](../axKit/workflows/axTask.md#give-a-list-its-configuration-1)
    - [Add an item to a list that has no configuration yet](../axKit/workflows/axTask.md#add-an-item-to-a-list-that-has-no-configuration-yet)
    - [Make a smart list and see its file open in axJSON](../axKit/workflows/axTask.md#make-a-smart-list-and-see-its-file-open-in-axjson)
    - [Move among the tags by their symbols](../axKit/workflows/axTask.md#move-among-the-tags-by-their-symbols)
    - [Gather a tag's items from every list](../axKit/workflows/axTask.md#gather-a-tags-items-from-every-list)
    - [Find the smart lists that share a first word](../axKit/workflows/axTask.md#find-the-smart-lists-that-share-a-first-word)
    - [Convert a list of the earlier format](../axKit/workflows/axTask.md#convert-a-list-of-the-earlier-format)
    - [Take a conversion back](../axKit/workflows/axTask.md#take-a-conversion-back)
    - [Convert every list of the earlier format at once](../axKit/workflows/axTask.md#convert-every-list-of-the-earlier-format-at-once)
    - [Hear a damaged item in its list](../axKit/workflows/axTask.md#hear-a-damaged-item-in-its-list)
    - [Open a damaged item's file in axJSON](../axKit/workflows/axTask.md#open-a-damaged-items-file-in-axjson)
    - [Hear how many items a gathering list could not read](../axKit/workflows/axTask.md#hear-how-many-items-a-gathering-list-could-not-read)
- Add items and change them: reaches. 14 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 10, A menu 13, The command palette 13, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 1, The menu bar 13.
  - Its goals:
    - [Give a task a date and time in words](../axKit/workflows/axTask.md#give-a-task-a-date-and-time-in-words)
    - [Add an item with its list's fields](../axKit/workflows/axTask.md#add-an-item-with-its-lists-fields)
    - [Open an item's form and move through its fields](../axKit/workflows/axTask.md#open-an-items-form-and-move-through-its-fields)
    - [Change several fields of an item and save them as one step](../axKit/workflows/axTask.md#change-several-fields-of-an-item-and-save-them-as-one-step)
    - [Rename an item in its form](../axKit/workflows/axTask.md#rename-an-item-in-its-form)
    - [Open the form on a field from the detail pane](../axKit/workflows/axTask.md#open-the-form-on-a-field-from-the-detail-pane)
    - [Add an item to a list from the top level](../axKit/workflows/axTask.md#add-an-item-to-a-list-from-the-top-level)
    - [Add an item, and its Created field holds the day](../axKit/workflows/axTask.md#add-an-item-and-its-created-field-holds-the-day)
    - [Give a new item its due date and priority in its title](../axKit/workflows/axTask.md#give-a-new-item-its-due-date-and-priority-in-its-title)
    - [Move an item down in its list](../axKit/workflows/axTask.md#move-an-item-down-in-its-list)
    - [Move an item to the bottom of its list](../axKit/workflows/axTask.md#move-an-item-to-the-bottom-of-its-list)
    - [Put new items at the top of a list](../axKit/workflows/axTask.md#put-new-items-at-the-top-of-a-list)
    - [Turn on the history of a list](../axKit/workflows/axTask.md#turn-on-the-history-of-a-list)
    - [Read what changed in an item](../axKit/workflows/axTask.md#read-what-changed-in-an-item)
- Act on several items at once: reaches. 10 goals of the scripts.
  - Ways: Keyboard navigation alone 2, A shortcut 6, A menu 6, The command palette 6, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2, The menu bar 6, The command palette 2.
  - Its goals:
    - [Select a range as you move, with Shift and an arrow](../axKit/workflows/axTask.md#select-a-range-as-you-move-with-shift-and-an-arrow)
    - [Give the selection up with Escape, and select every item with Ctrl+A](../axKit/workflows/axTask.md#give-the-selection-up-with-escape-and-select-every-item-with-ctrla)
    - [Mark several tasks done at once](../axKit/workflows/axTask.md#mark-several-tasks-done-at-once)
    - [Set a field of every selected item with an action of the list](../axKit/workflows/axTask.md#set-a-field-of-every-selected-item-with-an-action-of-the-list)
    - [Move every selected item to another list with an action of the list](../axKit/workflows/axTask.md#move-every-selected-item-to-another-list-with-an-action-of-the-list)
    - [Archive several items at once](../axKit/workflows/axTask.md#archive-several-items-at-once)
    - [Move the selected items to a list chosen in a form](../axKit/workflows/axTask.md#move-the-selected-items-to-a-list-chosen-in-a-form)
    - [Move an item to a new list](../axKit/workflows/axTask.md#move-an-item-to-a-new-list)
    - [Set fields of the selected items](../axKit/workflows/axTask.md#set-fields-of-the-selected-items)
    - [Clear fields of the selected items](../axKit/workflows/axTask.md#clear-fields-of-the-selected-items)
- Find, narrow and sort items: reaches. 3 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The menu bar 2, The command palette 1.
  - Its goals:
    - [Narrow the lists to those whose name contains a text](../axKit/workflows/axTask.md#narrow-the-lists-to-those-whose-name-contains-a-text)
    - [Put a list's items in the order of their names](../axKit/workflows/axTask.md#put-a-lists-items-in-the-order-of-their-names)
    - [Find an item by a text in its name](../axKit/workflows/axTask.md#find-an-item-by-a-text-in-its-name)

### Note a task the moment it comes up

- Add a task from any program: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 1, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 4.
  - Its goals:
    - [Add a task with the key from any program](../axKit/workflows/axTask.md#add-a-task-with-the-key-from-any-program)
    - [Add a task and fill in its details](../axKit/workflows/axTask.md#add-a-task-and-fill-in-its-details)
    - [Add the selected text as a task](../axKit/workflows/axTask.md#add-the-selected-text-as-a-task)
    - [Add a task with its key pressed before axStart's window was made](../axKit/workflows/axStart.md#add-a-task-with-its-key-pressed-before-axstarts-window-was-made)

### See what is due and what is late

- Go through the items whose date has come: reaches. 3 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 1, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 2.
  - Its goals:
    - [Hear how many items are due as a list opens](../axKit/workflows/axTask.md#hear-how-many-items-are-due-as-a-list-opens)
    - [Review the due items one at a time](../axKit/workflows/axTask.md#review-the-due-items-one-at-a-time)
    - [Put a list's items in the order of their dates](../axKit/workflows/axTask.md#put-a-lists-items-in-the-order-of-their-dates)
- See what must be done before a date: reaches. 13 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 9, A menu 9, The command palette 9, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 3, The menu bar 9, a step the walk does not match to a row of the inventory 1.
  - Its goals:
    - [Hear which items are late on the timeline as a list opens](../axKit/workflows/axTask.md#hear-which-items-are-late-on-the-timeline-as-a-list-opens)
    - [Hear where an item stands with F8](../axKit/workflows/axTask.md#hear-where-an-item-stands-with-f8)
    - [Put a list's items in the order of work](../axKit/workflows/axTask.md#put-a-lists-items-in-the-order-of-work)
    - [Review the due items and those late on the timeline](../axKit/workflows/axTask.md#review-the-due-items-and-those-late-on-the-timeline)
    - [Change the hours of work a day in the list's details](../axKit/workflows/axTask.md#change-the-hours-of-work-a-day-in-the-lists-details)
    - [Set the days worked in the list's details](../axKit/workflows/axTask.md#set-the-days-worked-in-the-lists-details)
    - [Make a simple list](../axKit/workflows/axTask.md#make-a-simple-list)
    - [Give the list a template in its details](../axKit/workflows/axTask.md#give-the-list-a-template-in-its-details)
    - [Set the hours of work a day in the list's details](../axKit/workflows/axTask.md#set-the-hours-of-work-a-day-in-the-lists-details)
    - [Add an item with a date to the list](../axKit/workflows/axTask.md#add-an-item-with-a-date-to-the-list)
    - [Give the item its estimate](../axKit/workflows/axTask.md#give-the-item-its-estimate)
    - [Hear the day an item is expected with F8](../axKit/workflows/axTask.md#hear-the-day-an-item-is-expected-with-f8)
    - [Make a list of a kind that ships with axKit](../axKit/workflows/axTask.md#make-a-list-of-a-kind-that-ships-with-axkit)

### Keep the tasks of my projects

- Gather the lists of my project folders, and search them all: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 4, A menu 4, The command palette 4, axHelp step by step 0.
  - Lowest rung: The menu bar 4, The command palette 1, a step the walk does not match to a row of the inventory 1.
  - Its goals:
    - [Find the project folders by their headings](../axKit/workflows/axTask.md#find-the-project-folders-by-their-headings)
    - [Mark a project's task done from All tasks](../axKit/workflows/axTask.md#mark-a-projects-task-done-from-all-tasks)
    - [Open a project and mark a task done in it](../axKit/workflows/axTask.md#open-a-project-and-mark-a-task-done-in-it)
    - [Add a project folder by its path](../axKit/workflows/axTask.md#add-a-project-folder-by-its-path)
    - [Search every list](../axKit/workflows/axTask.md#search-every-list)
    - [Remove a project folder](../axKit/workflows/axTask.md#remove-a-project-folder)

### Find time and schedule it

- Find a free time in my calendar: not yet.
  - On the benchmark: [T20, Reading a calendar to find a time](benchmark.md#t20-reading-a-calendar-to-find-a-time).
- Fit meetings around a journey: not yet.
  - On the benchmark: [E.1.1, Fitting meetings around travel](benchmark.md#e11-fitting-meetings-around-travel).
- Set up a meeting that comes back: not yet.
  - On the benchmark: [E.1.2, Setting up a recurring meeting](benchmark.md#e12-setting-up-a-recurring-meeting).
- Add an event to my calendar: not yet.
- Be reminded before an event: not yet.

### Keep track of the time

- Set a timer or an alarm: not yet.
- Hear the time and the date: not yet.

## Work with numbers and data

4 goals, 13 tasks: reaches 4, stated 0, in part 0, not yet 9. Goals of the window scripts: 26.

### Calculate

- Calculate an expression, and go on from its answer: reaches. 7 goals of the scripts.
  - Ways: Keyboard navigation alone 6, A shortcut 1, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 6, The command palette 1.
  - Its goals:
    - [Calculate an expression](../axKit/workflows/axCalc.md#calculate-an-expression)
    - [Empty the field](../axKit/workflows/axCalc.md#empty-the-field)
    - [Go on from the last answer](../axKit/workflows/axCalc.md#go-on-from-the-last-answer)
    - [Put an earlier expression back in the field](../axKit/workflows/axCalc.md#put-an-earlier-expression-back-in-the-field)
    - [Go back from the history to the field](../axKit/workflows/axCalc.md#go-back-from-the-history-to-the-field)
    - [Get to the end and the start of the field with the page keys](../axKit/workflows/axCalc.md#get-to-the-end-and-the-start-of-the-field-with-the-page-keys)
    - [Get to the start of the field](../axKit/workflows/axCalc.md#get-to-the-start-of-the-field)
- Use variables, angles and earlier answers: reaches. 9 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 2, A menu 6, The command palette 6, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 3, The menu bar 6.
  - Its goals:
    - [Use the last answer by its name](../axKit/workflows/axCalc.md#use-the-last-answer-by-its-name)
    - [Set a variable and use it](../axKit/workflows/axCalc.md#set-a-variable-and-use-it)
    - [Switch angles between degrees and radians](../axKit/workflows/axCalc.md#switch-angles-between-degrees-and-radians)
    - [Change an entry of the history and answer it again](../axKit/workflows/axCalc.md#change-an-entry-of-the-history-and-answer-it-again)
    - [Find an entry in the history](../axKit/workflows/axCalc.md#find-an-entry-in-the-history)
    - [See the variables and clear them](../axKit/workflows/axCalc.md#see-the-variables-and-clear-them)
    - [Clear the variables](../axKit/workflows/axCalc.md#clear-the-variables)
    - [Clear the history](../axKit/workflows/axCalc.md#clear-the-history)
    - [Stop keeping the history between runs](../axKit/workflows/axCalc.md#stop-keeping-the-history-between-runs)
- Go back through my calculations, and hear an answer in other bases: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 5, A menu 4, The command palette 4, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 2, The menu bar 4.
  - Its goals:
    - [Hear the last answer in other bases](../axKit/workflows/axCalc.md#hear-the-last-answer-in-other-bases)
    - [Move through the history one line at a time](../axKit/workflows/axCalc.md#move-through-the-history-one-line-at-a-time)
    - [Hear the answer of an entry in other bases](../axKit/workflows/axCalc.md#hear-the-answer-of-an-entry-in-other-bases)
    - [Move from answer to answer with a letter](../axKit/workflows/axCalc.md#move-from-answer-to-answer-with-a-letter)
    - [Find the next and the previous match in the history](../axKit/workflows/axCalc.md#find-the-next-and-the-previous-match-in-the-history)
    - [Go back to the previous match](../axKit/workflows/axCalc.md#go-back-to-the-previous-match)
- Convert units and currencies: not yet.

### Ask questions of a list of records

- Find the records of a list by their fields, and count them: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 4, The command palette 4, axHelp step by step 1.
  - Lowest rung: The menu bar 4.
  - Its goals:
    - [Query this list is refused where no list is shown](../axKit/workflows/axTask.md#query-this-list-is-refused-where-no-list-is-shown)
    - [Query a list by a field's value](../axKit/workflows/axTask.md#query-a-list-by-a-fields-value)
    - [Count the items a query finds](../axKit/workflows/axTask.md#count-the-items-a-query-finds)
    - [Open an item a query found where it lives](../axKit/workflows/axTask.md#open-an-item-a-query-found-where-it-lives)

### Work in a spreadsheet

- See the patterns in a table of figures: not yet.
  - On the benchmark: [T15, Seeing patterns in spreadsheet data](benchmark.md#t15-seeing-patterns-in-spreadsheet-data).
- Clean up the data of a table: not yet.
  - On the benchmark: [G.1.1, Cleaning data](benchmark.md#g11-cleaning-data).
- Summarise a table by its groups: not yet.
  - On the benchmark: [G.1.2, Making a pivot table](benchmark.md#g12-making-a-pivot-table).
- Know what the colours of a table mean: not yet.
  - On the benchmark: [G.1.3, Reading conditional formatting](benchmark.md#g13-reading-conditional-formatting).
- Enter and read figures in a spreadsheet: not yet.

### Run statistics and read what they say

- Understand a statistical plot: not yet.
  - On the benchmark: [T16, Reading the plots of statistical software](benchmark.md#t16-reading-the-plots-of-statistical-software).
- Set up a statistical model: not yet.
  - On the benchmark: [G.2.1, Specifying a statistical model](benchmark.md#g21-specifying-a-statistical-model).
- Read what a statistics program printed: not yet.
  - On the benchmark: [G.2.2, Interpreting statistical output](benchmark.md#g22-interpreting-statistical-output).

## Listen to and watch media

7 goals, 15 tasks: reaches 2, stated 0, in part 0, not yet 13. Goals of the window scripts: 31.

### Keep my photos

- Bring the photos of my phone onto the computer: not yet.
- Sort photos into albums by date and place: not yet.
- Send a photo to someone: not yet.

### Keep a music library

- Find a song by its artist or album: not yet.
- Make a playlist and play it: not yet.

### Set the sound of the computer

- Turn the volume up, down or off: not yet.
- Choose the headphones or speakers the sound comes from: not yet.
- Choose the microphone and test it: not yet.

### Play sound and video files

- Build a play queue and put it in order: reaches. 23 goals of the scripts.
  - Ways: Keyboard navigation alone 5, A shortcut 10, A menu 10, The command palette 10, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 10, The menu bar 10, The command palette 3.
  - Its goals:
    - [Open axMedia with an empty queue](../axKit/workflows/axMedia.md#open-axmedia-with-an-empty-queue)
    - [Play a folder of sound files](../axKit/workflows/axMedia.md#play-a-folder-of-sound-files)
    - [Move through the queue](../axKit/workflows/axMedia.md#move-through-the-queue)
    - [Find a file by part of its name](../axKit/workflows/axMedia.md#find-a-file-by-part-of-its-name)
    - [Play another file of the queue](../axKit/workflows/axMedia.md#play-another-file-of-the-queue)
    - [Hear the information of a file](../axKit/workflows/axMedia.md#hear-the-information-of-a-file)
    - [Remove files and clear the queue](../axKit/workflows/axMedia.md#remove-files-and-clear-the-queue)
    - [Clear the queue](../axKit/workflows/axMedia.md#clear-the-queue)
    - [Add a folder to the queue with no window open](../axKit/workflows/axMedia.md#add-a-folder-to-the-queue-with-no-window-open)
    - [Start playing with the main action key](../axKit/workflows/axMedia.md#start-playing-with-the-main-action-key)
    - [Play a file with its folder around it](../axKit/workflows/axMedia.md#play-a-file-with-its-folder-around-it)
    - [Play a file in the open window](../axKit/workflows/axMedia.md#play-a-file-in-the-open-window)
    - [Add a folder to the open window's queue](../axKit/workflows/axMedia.md#add-a-folder-to-the-open-windows-queue)
    - [Open a second window on a file](../axKit/workflows/axMedia.md#open-a-second-window-on-a-file)
    - [Play the selected file from the Context menu](../axKit/workflows/axMedia.md#play-the-selected-file-from-the-context-menu)
    - [Remove a file found in the command palette](../axKit/workflows/axMedia.md#remove-a-file-found-in-the-command-palette)
    - [Add a recent folder to the queue from the palette](../axKit/workflows/axMedia.md#add-a-recent-folder-to-the-queue-from-the-palette)
    - [Select files with Space and with Shift and an arrow](../axKit/workflows/axMedia.md#select-files-with-space-and-with-shift-and-an-arrow)
    - [Take the selected files out of the queue](../axKit/workflows/axMedia.md#take-the-selected-files-out-of-the-queue)
    - [Narrow the queue to the files whose name contains a text](../axKit/workflows/axMedia.md#narrow-the-queue-to-the-files-whose-name-contains-a-text)
    - [Clear the filter](../axKit/workflows/axMedia.md#clear-the-filter)
    - [Put the queue in the order of the files' names](../axKit/workflows/axMedia.md#put-the-queue-in-the-order-of-the-files-names)
    - [Move a file in the queue](../axKit/workflows/axMedia.md#move-a-file-in-the-queue)
- Play, pause, seek and change the speed: reaches. 8 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 5, A menu 7, The command palette 7, axHelp step by step 3.
  - Lowest rung: The keys of the window alone 1, The menu bar 7.
  - Its goals:
    - [Play, pause and resume](../axKit/workflows/axMedia.md#play-pause-and-resume)
    - [Move forward, back and to a time](../axKit/workflows/axMedia.md#move-forward-back-and-to-a-time)
    - [Go to a time in the file](../axKit/workflows/axMedia.md#go-to-a-time-in-the-file)
    - [Change the playing speed](../axKit/workflows/axMedia.md#change-the-playing-speed)
    - [Go back to the normal speed](../axKit/workflows/axMedia.md#go-back-to-the-normal-speed)
    - [Hear what is playing and go to the next or the previous file](../axKit/workflows/axMedia.md#hear-what-is-playing-and-go-to-the-next-or-the-previous-file)
    - [Stop saying each file as it starts](../axKit/workflows/axMedia.md#stop-saying-each-file-as-it-starts)
    - [Hear that a file cannot be played, and the next one plays](../axKit/workflows/axMedia.md#hear-that-a-file-cannot-be-played-and-the-next-one-plays)

### Listen to what is broadcast

- Listen to the radio or a podcast: not yet.

### Know what a picture or a video shows

- Hear what a photo shows: not yet.
- Follow what a video shows: not yet.

### Record speech and write it down

- Record my voice: not yet.
- Turn a recording into text: not yet.

## Program, and run commands

5 goals, 17 tasks: reaches 4, stated 0, in part 6, not yet 7. Goals of the window scripts: 46.

### Build and test my code

- Build a project and hear its first error: in part, by the goals of "Run a command and read its output". 22 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 16, A menu 15, The command palette 15, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 3, The menu bar 17, The command palette 1, a step the walk does not match to a row of the inventory 1.
- Run the tests and hear which failed: in part, by the goals of "Run a command and read its output". 22 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 16, A menu 15, The command palette 15, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 3, The menu bar 17, The command palette 1, a step the walk does not match to a row of the inventory 1.
- Add a package to a project, or update one: in part, by the goals of "Run a command and read its output". 22 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 16, A menu 15, The command palette 15, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 3, The menu bar 17, The command palette 1, a step the walk does not match to a row of the inventory 1.

### Find my way through code and its output

- Search the code of a project for a name: in part, by the goals of "Run a command and read its output". 22 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 16, A menu 15, The command palette 15, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 3, The menu bar 17, The command palette 1, a step the walk does not match to a row of the inventory 1.
- Read a long log and find its errors: in part, by the goals of "Read, find and bookmark in the output". 7 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 7, A menu 3, The command palette 3, axHelp step by step 2.
  - Lowest rung: The menu bar 7.

### Run commands in a shell

- Run a command and read its output: reaches. 22 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 16, A menu 15, The command palette 15, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 3, The menu bar 17, The command palette 1, a step the walk does not match to a row of the inventory 1.
  - Its goals:
    - [Move between the command field and the terminal](../axKit/workflows/axTerminal.md#move-between-the-command-field-and-the-terminal)
    - [Go back to the command field](../axKit/workflows/axTerminal.md#go-back-to-the-command-field)
    - [Hear the state, the shell and the prompt](../axKit/workflows/axTerminal.md#hear-the-state-the-shell-and-the-prompt)
    - [Hear Done before a command's output](../axKit/workflows/axTerminal.md#hear-done-before-a-commands-output)
    - [Turn the word Done off](../axKit/workflows/axTerminal.md#turn-the-word-done-off)
    - [Run a command and read its output by headings](../axKit/workflows/axTerminal.md#run-a-command-and-read-its-output-by-headings)
    - [Turn the heading marks in the text off and on](../axKit/workflows/axTerminal.md#turn-the-heading-marks-in-the-text-off-and-on)
    - [Turn the heading marks back on](../axKit/workflows/axTerminal.md#turn-the-heading-marks-back-on)
    - [Answer a program that asks](../axKit/workflows/axTerminal.md#answer-a-program-that-asks)
    - [Send a command of several lines](../axKit/workflows/axTerminal.md#send-a-command-of-several-lines)
    - [Send a command without recording it](../axKit/workflows/axTerminal.md#send-a-command-without-recording-it)
    - [Put a recent command back in the field](../axKit/workflows/axTerminal.md#put-a-recent-command-back-in-the-field)
    - [Copy a command line of the terminal into the field](../axKit/workflows/axTerminal.md#copy-a-command-line-of-the-terminal-into-the-field)
    - [Interrupt a long command](../axKit/workflows/axTerminal.md#interrupt-a-long-command)
    - [Play music while a command runs](../axKit/workflows/axTerminal.md#play-music-while-a-command-runs)
    - [Go back through earlier commands](../axKit/workflows/axTerminal.md#go-back-through-earlier-commands)
    - [Come forward again to what was typed](../axKit/workflows/axTerminal.md#come-forward-again-to-what-was-typed)
    - [Read the field in navigation mode](../axKit/workflows/axTerminal.md#read-the-field-in-navigation-mode)
    - [Go back to edit mode in the field](../axKit/workflows/axTerminal.md#go-back-to-edit-mode-in-the-field)
    - [Read a handed command in the field before sending it](../axKit/workflows/axTerminal.md#read-a-handed-command-in-the-field-before-sending-it)
    - [Send the handed command yourself](../axKit/workflows/axTerminal.md#send-the-handed-command-yourself)
    - [Switch the shell and find the handed command written for it](../axKit/workflows/axTerminal.md#switch-the-shell-and-find-the-handed-command-written-for-it)
- Read, find and bookmark in the output: reaches. 7 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 7, A menu 3, The command palette 3, axHelp step by step 2.
  - Lowest rung: The menu bar 7.
  - Its goals:
    - [Clear the window](../axKit/workflows/axTerminal.md#clear-the-window)
    - [Set a bookmark and go back to it](../axKit/workflows/axTerminal.md#set-a-bookmark-and-go-back-to-it)
    - [Find text in the terminal](../axKit/workflows/axTerminal.md#find-text-in-the-terminal)
    - [Close the window while a command runs](../axKit/workflows/axTerminal.md#close-the-window-while-a-command-runs)
    - [Bookmark a line and remove the bookmark](../axKit/workflows/axTerminal.md#bookmark-a-line-and-remove-the-bookmark)
    - [Copy a line into the command field](../axKit/workflows/axTerminal.md#copy-a-line-into-the-command-field)
    - [Run a Context command from the palette](../axKit/workflows/axTerminal.md#run-a-context-command-from-the-palette)
- Choose my shell and my folder: reaches. 11 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 6, A menu 6, The command palette 6, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 1, The menu bar 6, The command palette 1, a step the walk does not match to a row of the inventory 3.
  - Its goals:
    - [Start a new session in another shell](../axKit/workflows/axTerminal.md#start-a-new-session-in-another-shell)
    - [Switch to another shell](../axKit/workflows/axTerminal.md#switch-to-another-shell)
    - [Hear the current folder's full path](../axKit/workflows/axTerminal.md#hear-the-current-folders-full-path)
    - [Restart the shell](../axKit/workflows/axTerminal.md#restart-the-shell)
    - [Restart the shell while a command runs](../axKit/workflows/axTerminal.md#restart-the-shell-while-a-command-runs)
    - [Start the shell again after it ended](../axKit/workflows/axTerminal.md#start-the-shell-again-after-it-ended)
    - [Agree to the reminder and start the shell](../axKit/workflows/axTerminal.md#agree-to-the-reminder-and-start-the-shell)
    - [Add a shell of your own](../axKit/workflows/axTerminal.md#add-a-shell-of-your-own-1)
    - [Switch to a shell of your own](../axKit/workflows/axTerminal.md#switch-to-a-shell-of-your-own)
    - [Remove a shell of your own](../axKit/workflows/axTerminal.md#remove-a-shell-of-your-own)
    - [Start a session in a recent folder from the command palette](../axKit/workflows/axTerminal.md#start-a-session-in-a-recent-folder-from-the-command-palette)
- Use a program that takes the whole screen: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 5, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 3, The menu bar 3.
  - Its goals:
    - [Open a full-screen program and type into it](../axKit/workflows/axTerminal.md#open-a-full-screen-program-and-type-into-it)
    - [Read the screen and go back to the program](../axKit/workflows/axTerminal.md#read-the-screen-and-go-back-to-the-program)
    - [Find text on the screen](../axKit/workflows/axTerminal.md#find-text-on-the-screen)
    - [Hear a menu's selected entry](../axKit/workflows/axTerminal.md#hear-a-menus-selected-entry)
    - [Leave the program and come back to the field](../axKit/workflows/axTerminal.md#leave-the-program-and-come-back-to-the-field)
    - [Get the terminal back from a program that ends on the whole screen](../axKit/workflows/axTerminal.md#get-the-terminal-back-from-a-program-that-ends-on-the-whole-screen)

### Write and understand code

- Find my way around a program's code: not yet.
  - On the benchmark: [G.3.1, Finding one's way around code](benchmark.md#g31-finding-ones-way-around-code).
- Review a change to code: not yet.
  - On the benchmark: [G.3.2, Reviewing code changes](benchmark.md#g32-reviewing-code-changes).
- Keep versions of code: in part, by the goals of "Run a command and read its output". 22 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 16, A menu 15, The command palette 15, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 3, The menu bar 17, The command palette 1, a step the walk does not match to a row of the inventory 1.
  - On the benchmark: [G.3.3, Using version control](benchmark.md#g33-using-version-control).
- Find why a program goes wrong: not yet.
  - On the benchmark: [T17, Debugging code in an IDE](benchmark.md#t17-debugging-code-in-an-ide).
- Edit code in an editor that knows its language: not yet.

### Work in notebooks of code

- Move from cell to cell: not yet.
  - On the benchmark: [H.1.1, Moving between a notebook's cells](benchmark.md#h11-moving-between-a-notebooks-cells).
- Understand the plots a notebook draws: not yet.
  - On the benchmark: [H.1.2, Reading a notebook's plots](benchmark.md#h12-reading-a-notebooks-plots).
- Use a notebook's controls: not yet.
  - On the benchmark: [H.1.3, Using a notebook's interactive widgets](benchmark.md#h13-using-a-notebooks-interactive-widgets).

## Work with an AI assistant

6 goals, 17 tasks: reaches 17, stated 0, in part 0, not yet 0. Goals of the window scripts: 272.

### Converse with an agent that works on my computer

- Send a message and hear the reply: reaches. 24 goals of the scripts.
  - Ways: Keyboard navigation alone 5, A shortcut 18, A menu 13, The command palette 13, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 6, The menu bar 13, The command palette 5.
  - Its goals:
    - [Send a message and hear the reply and Done](../axKit/workflows/axChatCloud.md#send-a-message-and-hear-the-reply-and-done)
    - [Start a new session and send a message](../axKit/workflows/axChatCloud.md#start-a-new-session-and-send-a-message)
    - [Start Claude Code in a folder with a slow start hook and hear Ready](../axKit/workflows/axChatCloud.md#start-claude-code-in-a-folder-with-a-slow-start-hook-and-hear-ready)
    - [Send a message and hear Done](../axKit/workflows/axChatCloud.md#send-a-message-and-hear-done)
    - [Allow a command Claude asks to run, once](../axKit/workflows/axChatCloud.md#allow-a-command-claude-asks-to-run-once)
    - [Interrupt a reply and go on](../axKit/workflows/axChatCloud.md#interrupt-a-reply-and-go-on)
    - [Clear the conversation, Tab out and back, and go on](../axKit/workflows/axChatCloud.md#clear-the-conversation-tab-out-and-back-and-go-on)
    - [Run a command that only prints, and go on](../axKit/workflows/axChatCloud.md#run-a-command-that-only-prints-and-go-on)
    - [Send a message while Claude works and hear it taken](../axKit/workflows/axChatCloud.md#send-a-message-while-claude-works-and-hear-it-taken)
    - [Send two messages while Claude works and hear them taken once](../axKit/workflows/axChatCloud.md#send-two-messages-while-claude-works-and-hear-them-taken-once)
    - [Send a message and hear its reply without bells](../axKit/workflows/axChatCloud.md#send-a-message-and-hear-its-reply-without-bells)
    - [Keep typing while Claude replies, and hear two bells for each piece of the reply](../axKit/workflows/axChatCloud.md#keep-typing-while-claude-replies-and-hear-two-bells-for-each-piece-of-the-reply)
    - [Hear only the first line of each message of a reply](../axKit/workflows/axChatCloud.md#hear-only-the-first-line-of-each-message-of-a-reply)
    - [Keep the reply's lines silent while reading the conversation](../axKit/workflows/axChatCloud.md#keep-the-replys-lines-silent-while-reading-the-conversation)
    - [Run a command in the background and hear Claude go on by itself when it ends](../axKit/workflows/axChatCloud.md#run-a-command-in-the-background-and-hear-claude-go-on-by-itself-when-it-ends)
    - [Send a message whose turn runs a command in the background](../axKit/workflows/axChatCloud.md#send-a-message-whose-turn-runs-a-command-in-the-background)
    - [Allow the second command and hear the turn end with no message taken](../axKit/workflows/axChatCloud.md#allow-the-second-command-and-hear-the-turn-end-with-no-message-taken)
    - [Hear what runs in the background](../axKit/workflows/axChatCloud.md#hear-what-runs-in-the-background)
    - [Run a command the stream lists that prints its words, and go on](../axKit/workflows/axChatCloud.md#run-a-command-the-stream-lists-that-prints-its-words-and-go-on)
    - [Send a name that is no command as a message](../axKit/workflows/axChatCloud.md#send-a-name-that-is-no-command-as-a-message)
    - [Turn the background music off and on during a reply](../axKit/workflows/axChatCloud.md#turn-the-background-music-off-and-on-during-a-reply)
    - [Send a message a hook blocks and hear why](../axKit/workflows/axChatCloud.md#send-a-message-a-hook-blocks-and-hear-why)
    - [Send the next message and hear it answered](../axKit/workflows/axChatCloud.md#send-the-next-message-and-hear-it-answered)
    - [Learn that Claude Code ended and stay in the window](../axKit/workflows/axChatCloud.md#learn-that-claude-code-ended-and-stay-in-the-window)
- Read the conversation, and what the tools printed: reaches. 11 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 9, A menu 2, The command palette 2, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 1, The menu bar 7, The command palette 3.
  - Its goals:
    - [Hear the reply, and not what the tools printed](../axKit/workflows/axChatCloud.md#hear-the-reply-and-not-what-the-tools-printed)
    - [Read the first lines of what each command printed under its call](../axKit/workflows/axChatCloud.md#read-the-first-lines-of-what-each-command-printed-under-its-call)
    - [Quote a line of the reply in your next message](../axKit/workflows/axChatCloud.md#quote-a-line-of-the-reply-in-your-next-message)
    - [Down from the start of a wrapped row goes to the next row after output arrives](../axKit/workflows/axChatCloud.md#down-from-the-start-of-a-wrapped-row-goes-to-the-next-row-after-output-arrives)
    - [Down from the start of a wrapped row goes to the next row after the focus came back and output arrived](../axKit/workflows/axChatCloud.md#down-from-the-start-of-a-wrapped-row-goes-to-the-next-row-after-the-focus-came-back-and-output-arrived)
    - [Read the conversation while a permission request arrives, the focus staying there](../axKit/workflows/axChatCloud.md#read-the-conversation-while-a-permission-request-arrives-the-focus-staying-there)
    - [Go to the question with Tab and answer it](../axKit/workflows/axChatCloud.md#go-to-the-question-with-tab-and-answer-it)
    - [Let a question take the keyboard from the conversation as it arrives](../axKit/workflows/axChatCloud.md#let-a-question-take-the-keyboard-from-the-conversation-as-it-arrives)
    - [Answer the question the window went to](../axKit/workflows/axChatCloud.md#answer-the-question-the-window-went-to)
    - [Let a question take the keyboard at once as it arrives](../axKit/workflows/axChatCloud.md#let-a-question-take-the-keyboard-at-once-as-it-arrives)
    - [Answer the question that took the keyboard at once](../axKit/workflows/axChatCloud.md#answer-the-question-that-took-the-keyboard-at-once)
- Answer what the agent asks me: reaches. 19 goals of the scripts.
  - Ways: Keyboard navigation alone 4, A shortcut 13, A menu 9, The command palette 9, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 4, The menu bar 13, The command palette 2.
  - Its goals:
    - [Answer the first question in your own words](../axKit/workflows/axChatCloud.md#answer-the-first-question-in-your-own-words)
    - [Choose Other and type your own answer](../axKit/workflows/axChatCloud.md#choose-other-and-type-your-own-answer)
    - [Tick several answers of the second question](../axKit/workflows/axChatCloud.md#tick-several-answers-of-the-second-question)
    - [Keep typing while Claude asks for permission](../axKit/workflows/axChatCloud.md#keep-typing-while-claude-asks-for-permission)
    - [Press Enter to open the permission request that waited, and answer it](../axKit/workflows/axChatCloud.md#press-enter-to-open-the-permission-request-that-waited-and-answer-it)
    - [Open a waiting question with Claude's question again, and find your words kept](../axKit/workflows/axChatCloud.md#open-a-waiting-question-with-claudes-question-again-and-find-your-words-kept)
    - [Empty the field, and press Enter to open the permission request that waited](../axKit/workflows/axChatCloud.md#empty-the-field-and-press-enter-to-open-the-permission-request-that-waited)
    - [Hear that Claude took back a question that waited](../axKit/workflows/axChatCloud.md#hear-that-claude-took-back-a-question-that-waited)
    - [Close the window while a question waits, and keep working](../axKit/workflows/axChatCloud.md#close-the-window-while-a-question-waits-and-keep-working)
    - [Open the permission request that waited, and find its keys held for a moment](../axKit/workflows/axChatCloud.md#open-the-permission-request-that-waited-and-find-its-keys-held-for-a-moment)
    - [Press Enter on a slash command while a question waits, and run nothing](../axKit/workflows/axChatCloud.md#press-enter-on-a-slash-command-while-a-question-waits-and-run-nothing)
    - [Cancel the question that Enter opened, and find your message kept](../axKit/workflows/axChatCloud.md#cancel-the-question-that-enter-opened-and-find-your-message-kept)
    - [The question asked in place of one taken back answers nothing at the first Enter](../axKit/workflows/axChatCloud.md#the-question-asked-in-place-of-one-taken-back-answers-nothing-at-the-first-enter)
    - [Keep typing while Claude asks for permission, and answer nothing by mistake](../axKit/workflows/axChatCloud.md#keep-typing-while-claude-asks-for-permission-and-answer-nothing-by-mistake)
    - [Press Enter again to answer, and find your words where you left them](../axKit/workflows/axChatCloud.md#press-enter-again-to-answer-and-find-your-words-where-you-left-them)
    - [Hear the question again with Claude's question again, its instruction and your answer last](../axKit/workflows/axChatCloud.md#hear-the-question-again-with-claudes-question-again-its-instruction-and-your-answer-last)
    - [Answer a question that arrives while the field is empty, starting on No](../axKit/workflows/axChatCloud.md#answer-a-question-that-arrives-while-the-field-is-empty-starting-on-no)
    - [Save a word of your own to be said before a question](../axKit/workflows/axChatCloud.md#save-a-word-of-your-own-to-be-said-before-a-question)
    - [Save a word of more than 100 characters, and hear that it was cut](../axKit/workflows/axChatCloud.md#save-a-word-of-more-than-100-characters-and-hear-that-it-was-cut)
- Start, stop, clear and take up a conversation again: reaches. 29 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 23, A menu 23, The command palette 23, axHelp step by step 8.
  - Lowest rung: The keys of the window alone 2, The menu bar 23, The command palette 4.
  - Its goals:
    - [Go to Claude Code's next permission mode](../axKit/workflows/axChatCloud.md#go-to-claude-codes-next-permission-mode)
    - [Send a message in the new mode](../axKit/workflows/axChatCloud.md#send-a-message-in-the-new-mode)
    - [Restart Claude Code](../axKit/workflows/axChatCloud.md#restart-claude-code)
    - [Choose the model from the list Claude Code gave](../axKit/workflows/axChatCloud.md#choose-the-model-from-the-list-claude-code-gave)
    - [Choose the effort](../axKit/workflows/axChatCloud.md#choose-the-effort)
    - [Send a message after the choices](../axKit/workflows/axChatCloud.md#send-a-message-after-the-choices)
    - [Hear the folder's conversations, newest first](../axKit/workflows/axChatCloud.md#hear-the-folders-conversations-newest-first)
    - [Start nothing when no conversation is chosen](../axKit/workflows/axChatCloud.md#start-nothing-when-no-conversation-is-chosen)
    - [Choose the conversation and go on with it](../axKit/workflows/axChatCloud.md#choose-the-conversation-and-go-on-with-it)
    - [Read the earlier conversation in a new window](../axKit/workflows/axChatCloud.md#read-the-earlier-conversation-in-a-new-window)
    - [Go on with the conversation](../axKit/workflows/axChatCloud.md#go-on-with-the-conversation)
    - [Take the conversation up over the stream again and read its earlier part](../axKit/workflows/axChatCloud.md#take-the-conversation-up-over-the-stream-again-and-read-its-earlier-part)
    - [Clear the conversation and go on](../axKit/workflows/axChatCloud.md#clear-the-conversation-and-go-on)
    - [Compact the conversation and go on](../axKit/workflows/axChatCloud.md#compact-the-conversation-and-go-on)
    - [Clear the conversation at a clear point, after your yes and after Claude's turn](../axKit/workflows/axChatCloud.md#clear-the-conversation-at-a-clear-point-after-your-yes-and-after-claudes-turn)
    - [Keep the conversation when the assistant asks to clear it](../axKit/workflows/axChatCloud.md#keep-the-conversation-when-the-assistant-asks-to-clear-it)
    - [Clear the conversation yourself from the Actions menu](../axKit/workflows/axChatCloud.md#clear-the-conversation-yourself-from-the-actions-menu)
    - [A message sent while the clear waits drops it](../axKit/workflows/axChatCloud.md#a-message-sent-while-the-clear-waits-drops-it)
    - [An interrupt while the clear waits drops it](../axKit/workflows/axChatCloud.md#an-interrupt-while-the-clear-waits-drops-it)
    - [Claude stopping while the clear waits drops it](../axKit/workflows/axChatCloud.md#claude-stopping-while-the-clear-waits-drops-it)
    - [Clear a conversation taken up from before](../axKit/workflows/axChatCloud.md#clear-a-conversation-taken-up-from-before)
    - [Go on after the clear, which is not said again](../axKit/workflows/axChatCloud.md#go-on-after-the-clear-which-is-not-said-again)
    - [Bring up the hidden conversation](../axKit/workflows/axChatCloud.md#bring-up-the-hidden-conversation)
    - [Hide the conversation again](../axKit/workflows/axChatCloud.md#hide-the-conversation-again)
    - [End Claude and close the window for good](../axKit/workflows/axChatCloud.md#end-claude-and-close-the-window-for-good)
    - [Refuse a waiting question with the interrupt key](../axKit/workflows/axChatCloud.md#refuse-a-waiting-question-with-the-interrupt-key)
    - [Interrupt the turn that runs](../axKit/workflows/axChatCloud.md#interrupt-the-turn-that-runs)
    - [Go on after the interrupt](../axKit/workflows/axChatCloud.md#go-on-after-the-interrupt)
    - [Send a message while Claude works, then interrupt the turn](../axKit/workflows/axChatCloud.md#send-a-message-while-claude-works-then-interrupt-the-turn)

### Decide what the agent may do

- Allow or refuse each thing the agent asks to do: reaches. 23 goals of the scripts.
  - Ways: Keyboard navigation alone 5, A shortcut 18, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 5, The menu bar 2, The command palette 16.
  - Its goals:
    - [Say yes to Claude Code in this folder](../axKit/workflows/axChatCloud.md#say-yes-to-claude-code-in-this-folder)
    - [Hear what Claude asks to do, with no first](../axKit/workflows/axChatCloud.md#hear-what-claude-asks-to-do-with-no-first)
    - [Read everything Claude asks to do before answering](../axKit/workflows/axChatCloud.md#read-everything-claude-asks-to-do-before-answering)
    - [Allow it once](../axKit/workflows/axChatCloud.md#allow-it-once)
    - [Be asked again and say yes](../axKit/workflows/axChatCloud.md#be-asked-again-and-say-yes)
    - [Refuse what Claude asks to do](../axKit/workflows/axChatCloud.md#refuse-what-claude-asks-to-do)
    - [Allow the first of two calls that read the same](../axKit/workflows/axChatCloud.md#allow-the-first-of-two-calls-that-read-the-same)
    - [Hear the second call asked anew, with no first](../axKit/workflows/axChatCloud.md#hear-the-second-call-asked-anew-with-no-first)
    - [Allow it with the lasting yes Claude Code suggests](../axKit/workflows/axChatCloud.md#allow-it-with-the-lasting-yes-claude-code-suggests)
    - [Hear that a hook asks, and the hook's reason](../axKit/workflows/axChatCloud.md#hear-that-a-hook-asks-and-the-hooks-reason)
    - [Find Explain as the last answer, and refuse the call](../axKit/workflows/axChatCloud.md#find-explain-as-the-last-answer-and-refuse-the-call)
    - [Hear the next question start on No after Claude Code took the first back](../axKit/workflows/axChatCloud.md#hear-the-next-question-start-on-no-after-claude-code-took-the-first-back)
    - [Start Claude Code over its stream in a folder](../axKit/workflows/axChatCloud.md#start-claude-code-over-its-stream-in-a-folder)
    - [Answer Claude Code's own question for a command](../axKit/workflows/axChatCloud.md#answer-claude-codes-own-question-for-a-command)
    - [Refuse a command Claude asks to run](../axKit/workflows/axChatCloud.md#refuse-a-command-claude-asks-to-run)
    - [Stop a reply Claude is writing](../axKit/workflows/axChatCloud.md#stop-a-reply-claude-is-writing)
    - [Answer a question Claude asks you](../axKit/workflows/axChatCloud.md#answer-a-question-claude-asks-you)
    - [Hear both refusals before any yes](../axKit/workflows/axChatCloud.md#hear-both-refusals-before-any-yes)
    - [Choose to tell Claude why, then go back to the list](../axKit/workflows/axChatCloud.md#choose-to-tell-claude-why-then-go-back-to-the-list)
    - [Refuse with your own words](../axKit/workflows/axChatCloud.md#refuse-with-your-own-words)
    - [Refuse a first call](../axKit/workflows/axChatCloud.md#refuse-a-first-call)
    - [Allow a command with the rule Claude Code suggests for this folder](../axKit/workflows/axChatCloud.md#allow-a-command-with-the-rule-claude-code-suggests-for-this-folder)
    - [Allow a Write with the mode Claude Code suggests for this session](../axKit/workflows/axChatCloud.md#allow-a-write-with-the-mode-claude-code-suggests-for-this-session)
- Give a wider permission for a while, and take it back: reaches. 13 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 7, A menu 4, The command palette 4, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 3, The menu bar 4, The command palette 6.
  - Its goals:
    - [Hear that the question is extra sensitive, and that answer 4 is a yes for the session](../axKit/workflows/axChatCloud.md#hear-that-the-question-is-extra-sensitive-and-that-answer-4-is-a-yes-for-the-session)
    - [Read what the yes for the session remembers before giving it](../axKit/workflows/axChatCloud.md#read-what-the-yes-for-the-session-remembers-before-giving-it)
    - [Allow every use of Write for the rest of the session](../axKit/workflows/axChatCloud.md#allow-every-use-of-write-for-the-rest-of-the-session)
    - [Hear a call of another tool asked as ever](../axKit/workflows/axChatCloud.md#hear-a-call-of-another-tool-asked-as-ever)
    - [Forget the session's remembered answers](../axKit/workflows/axChatCloud.md#forget-the-sessions-remembered-answers)
    - [Hear the question of full permission, and give nothing with Enter](../axKit/workflows/axChatCloud.md#hear-the-question-of-full-permission-and-give-nothing-with-enter)
    - [Hear a tool call allowed without asking while full permission is on](../axKit/workflows/axChatCloud.md#hear-a-tool-call-allowed-without-asking-while-full-permission-is-on)
    - [Switch full permission off, without a question](../axKit/workflows/axChatCloud.md#switch-full-permission-off-without-a-question)
    - [Hear the next call asked as ever, and refuse it](../axKit/workflows/axChatCloud.md#hear-the-next-call-asked-as-ever-and-refuse-it)
    - [Go to plan mode](../axKit/workflows/axChatCloud.md#go-to-plan-mode)
    - [Hear the plan with its caution, the no that keeps planning first](../axKit/workflows/axChatCloud.md#hear-the-plan-with-its-caution-the-no-that-keeps-planning-first)
    - [Read the whole plan before answering](../axKit/workflows/axChatCloud.md#read-the-whole-plan-before-answering)
    - [Approve the plan and approve each edit yourself](../axKit/workflows/axChatCloud.md#approve-the-plan-and-approve-each-edit-yourself)

### Converse with a model on my own computer

- Connect to a model, and choose it: reaches. 22 goals of the scripts.
  - Ways: Keyboard navigation alone 5, A shortcut 7, A menu 11, The command palette 11, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 8, The menu bar 12, a step the walk does not match to a row of the inventory 2.
  - Its goals:
    - [Connect to a server that is already running](../axKit/workflows/axChatLocal.md#connect-to-a-server-that-is-already-running)
    - [Hear the model and the tokens](../axKit/workflows/axChatLocal.md#hear-the-model-and-the-tokens)
    - [Connect again from the menu](../axKit/workflows/axChatLocal.md#connect-again-from-the-menu)
    - [Open a saved connection by its title](../axKit/workflows/axChatLocal.md#open-a-saved-connection-by-its-title-1)
    - [Connect to another saved connection from the menu](../axKit/workflows/axChatLocal.md#connect-to-another-saved-connection-from-the-menu)
    - [Connect to a saved connection from the command palette](../axKit/workflows/axChatLocal.md#connect-to-a-saved-connection-from-the-command-palette)
    - [Save a system prompt on a saved connection](../axKit/workflows/axChatLocal.md#save-a-system-prompt-on-a-saved-connection)
    - [Fill a new connection from a saved one](../axKit/workflows/axChatLocal.md#fill-a-new-connection-from-a-saved-one)
    - [Replace a saved connection by a new one of its title](../axKit/workflows/axChatLocal.md#replace-a-saved-connection-by-a-new-one-of-its-title)
    - [Open the connection used last at the next start](../axKit/workflows/axChatLocal.md#open-the-connection-used-last-at-the-next-start)
    - [Delete a saved connection](../axKit/workflows/axChatLocal.md#delete-a-saved-connection)
    - [Start llama.cpp's server from a new connection](../axKit/workflows/axChatLocal.md#start-llamacpps-server-from-a-new-connection-1)
    - [Start llama.cpp's server from the menu](../axKit/workflows/axChatLocal.md#start-llamacpps-server-from-the-menu)
    - [Start the server](../axKit/workflows/axChatLocal.md#start-the-server)
    - [Hear where the server listens and whether a firewall rule holds it](../axKit/workflows/axChatLocal.md#hear-where-the-server-listens-and-whether-a-firewall-rule-holds-it)
    - [Stop the server](../axKit/workflows/axChatLocal.md#stop-the-server)
    - [Start it again with the chat model loaded at its start](../axKit/workflows/axChatLocal.md#start-it-again-with-the-chat-model-loaded-at-its-start)
    - [Start the server at the next start after its question](../axKit/workflows/axChatLocal.md#start-the-server-at-the-next-start-after-its-question)
    - [List the models and load one](../axKit/workflows/axChatLocal.md#list-the-models-and-load-one)
    - [Unload a model](../axKit/workflows/axChatLocal.md#unload-a-model)
    - [Choose another model](../axKit/workflows/axChatLocal.md#choose-another-model)
    - [Ask the model chosen](../axKit/workflows/axChatLocal.md#ask-the-model-chosen)
- Ask the model, and hear its reply: reaches. 25 goals of the scripts.
  - Ways: Keyboard navigation alone 10, A shortcut 10, A menu 10, The command palette 10, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 13, The menu bar 12.
  - Its goals:
    - [Send a message and hear the reply](../axKit/workflows/axChatLocal.md#send-a-message-and-hear-the-reply)
    - [Go to the reply with its letter](../axKit/workflows/axChatLocal.md#go-to-the-reply-with-its-letter)
    - [Quote a line of the reply into the message](../axKit/workflows/axChatLocal.md#quote-a-line-of-the-reply-into-the-message)
    - [Hear how many tokens the reply took](../axKit/workflows/axChatLocal.md#hear-how-many-tokens-the-reply-took)
    - [Start a new conversation](../axKit/workflows/axChatLocal.md#start-a-new-conversation)
    - [Stop the reply](../axKit/workflows/axChatLocal.md#stop-the-reply)
    - [Send the next message after a stop](../axKit/workflows/axChatLocal.md#send-the-next-message-after-a-stop)
    - [Hear that the key was not accepted](../axKit/workflows/axChatLocal.md#hear-that-the-key-was-not-accepted)
    - [Hear a request the server refused](../axKit/workflows/axChatLocal.md#hear-a-request-the-server-refused)
    - [Hear that the model is still loading](../axKit/workflows/axChatLocal.md#hear-that-the-model-is-still-loading)
    - [Send it again without the oldest exchange](../axKit/workflows/axChatLocal.md#send-it-again-without-the-oldest-exchange)
    - [Decline, and the message is back in the field](../axKit/workflows/axChatLocal.md#decline-and-the-message-is-back-in-the-field)
    - [Stop hearing a long reply](../axKit/workflows/axChatLocal.md#stop-hearing-a-long-reply)
    - [Send a message while a reply is written](../axKit/workflows/axChatLocal.md#send-a-message-while-a-reply-is-written)
    - [Stop the reply, and the message that waits goes](../axKit/workflows/axChatLocal.md#stop-the-reply-and-the-message-that-waits-goes)
    - [Send a message while a reply is written and hear it taken](../axKit/workflows/axChatLocal.md#send-a-message-while-a-reply-is-written-and-hear-it-taken)
    - [Stop hearing a long reply with a key, and hear its end](../axKit/workflows/axChatLocal.md#stop-hearing-a-long-reply-with-a-key-and-hear-its-end)
    - [Turn on Keep conversations](../axKit/workflows/axChatLocal.md#turn-on-keep-conversations)
    - [Send a message whose conversation is kept](../axKit/workflows/axChatLocal.md#send-a-message-whose-conversation-is-kept)
    - [Start a new conversation while the one before is kept](../axKit/workflows/axChatLocal.md#start-a-new-conversation-while-the-one-before-is-kept)
    - [Open the kept conversation](../axKit/workflows/axChatLocal.md#open-the-kept-conversation)
    - [Go on in the kept conversation](../axKit/workflows/axChatLocal.md#go-on-in-the-kept-conversation)
    - [Open a kept conversation on another connection](../axKit/workflows/axChatLocal.md#open-a-kept-conversation-on-another-connection)
    - [Go on with it on the connection in use](../axKit/workflows/axChatLocal.md#go-on-with-it-on-the-connection-in-use)
    - [Remove a kept conversation](../axKit/workflows/axChatLocal.md#remove-a-kept-conversation)
- Choose how the replies are heard: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 2, A menu 4, The command palette 4, axHelp step by step 0.
  - Lowest rung: The menu bar 4, The command palette 2.
  - Its goals:
    - [Turn the chimes off](../axKit/workflows/axChatLocal.md#turn-the-chimes-off)
    - [Turn the background music off with its key](../axKit/workflows/axChatLocal.md#turn-the-background-music-off-with-its-key)
    - [Turn the background music on again with its key](../axKit/workflows/axChatLocal.md#turn-the-background-music-on-again-with-its-key)
    - [Turn the Queued announcement off](../axKit/workflows/axChatLocal.md#turn-the-queued-announcement-off)
    - [Hear only the first line of each reply](../axKit/workflows/axChatLocal.md#hear-only-the-first-line-of-each-reply)
    - [Show the model's thinking](../axKit/workflows/axChatLocal.md#show-the-models-thinking)

### Ask for help where I am

- Ask about the window I am in: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 2, A menu 4, The command palette 4, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 4.
  - Its goals:
    - [Turn Claude on by agreeing to the reminder](../axKit/workflows/axDown.md#turn-claude-on-by-agreeing-to-the-reminder)
    - [Turn Claude off and on](../axKit/workflows/axDown.md#turn-claude-off-and-on)
    - [Ask Claude about this window](../axKit/workflows/axDown.md#ask-claude-about-this-window)
    - [Ask more about an answer](../axKit/workflows/axDown.md#ask-more-about-an-answer)
    - [See the folders Claude may read](../axKit/workflows/axDown.md#see-the-folders-claude-may-read)
- Ask from anywhere, with a picture of the screen: reaches. 11 goals of the scripts.
  - Ways: Keyboard navigation alone 2, A shortcut 2, A menu 6, The command palette 6, axHelp step by step 4.
  - Lowest rung: The keys of the window alone 4, The menu bar 6, a step the walk does not match to a row of the inventory 1.
  - Its goals:
    - [Turn on axKit Tools](../axKit/workflows/axHelp.md#turn-on-axkit-tools)
    - [Open a conversation with Claude](../axKit/workflows/axHelp.md#open-a-conversation-with-claude)
    - [Hand a picture to a new conversation](../axKit/workflows/axHelp.md#hand-a-picture-to-a-new-conversation)
    - [Quit axHelp](../axKit/workflows/axHelp.md#quit-axhelp)
    - [Hide the conversation](../axKit/workflows/axHelp.md#hide-the-conversation)
    - [Bring the same conversation back](../axKit/workflows/axHelp.md#bring-the-same-conversation-back)
    - [Hand a picture to the hidden conversation](../axKit/workflows/axHelp.md#hand-a-picture-to-the-hidden-conversation)
    - [Bring up the conversation with the selected text](../axKit/workflows/axHelp.md#bring-up-the-conversation-with-the-selected-text)
    - [Close the conversation and quit axHelp](../axKit/workflows/axHelp.md#close-the-conversation-and-quit-axhelp)
    - [Bring up the conversation with nothing selected](../axKit/workflows/axHelp.md#bring-up-the-conversation-with-nothing-selected)
    - [Close the conversation and quit axHelp](../axKit/workflows/axHelp.md#close-the-conversation-and-quit-axhelp-1)

### Let an assistant read and act in my windows

- Choose what an assistant may read and do: reaches. 9 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 5, The command palette 5, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 4, The menu bar 5.
  - Its goals:
    - [Turn on axKit Tools](../axKit/workflows/axkit-tools.md#turn-on-axkit-tools)
    - [Let an AI assistant read a window's text, state and commands](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-read-a-windows-text-state-and-commands)
    - [Let axKit Tools read every app](../axKit/workflows/axkit-tools.md#let-axkit-tools-read-every-app)
    - [Turn off axKit Tools](../axKit/workflows/axkit-tools.md#turn-off-axkit-tools)
    - [Let axKit Tools control an app](../axKit/workflows/axkit-tools.md#let-axkit-tools-control-an-app)
    - [Let an AI assistant run a window's command](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-run-a-windows-command)
    - [Let an AI assistant change a setting](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-change-a-setting)
    - [Let an AI assistant run a command with its text](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-run-a-command-with-its-text)
    - [Stop axKit Tools from controlling an app](../axKit/workflows/axkit-tools.md#stop-axkit-tools-from-controlling-an-app)
- Let an assistant read a window, a form or my tasks: reaches. 12 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 2, A menu 5, The command palette 5, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 7, The menu bar 5.
  - Its goals:
    - [Let an AI assistant read the terminal while you type](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-read-the-terminal-while-you-type)
    - [Close axTerminal to axKit Tools again](../axKit/workflows/axkit-tools.md#close-axterminal-to-axkit-tools-again)
    - [Let an AI assistant read the fields of a form](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-read-the-fields-of-a-form)
    - [Let an AI assistant move to a field of a form](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-move-to-a-field-of-a-form)
    - [Let an AI assistant read the task lists](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-read-the-task-lists)
    - [Let an AI assistant read a list's items](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-read-a-lists-items)
    - [Let axKit Tools control axTask, so that an AI assistant can add tasks](../axKit/workflows/axkit-tools.md#let-axkit-tools-control-axtask-so-that-an-ai-assistant-can-add-tasks)
    - [Let an AI assistant add a task](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-add-a-task)
    - [Undo a task an AI assistant added](../axKit/workflows/axkit-tools.md#undo-a-task-an-ai-assistant-added)
    - [Let an AI assistant add a task to another list](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-add-a-task-to-another-list)
    - [Let an AI assistant add a task to a project's list](../axKit/workflows/axkit-tools.md#let-an-ai-assistant-add-a-task-to-a-projects-list)
    - [Stop axKit Tools from adding tasks](../axKit/workflows/axkit-tools.md#stop-axkit-tools-from-adding-tasks)
- Approve or refuse an assistant before it acts: reaches. 30 goals of the scripts.
  - Ways: Keyboard navigation alone 19, A shortcut 9, A menu 6, The command palette 6, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 21, The menu bar 6, The command palette 3.
  - Its goals:
    - [Read the explanation of a command an AI assistant asks to run](../axKit/workflows/axkit-tools.md#read-the-explanation-of-a-command-an-ai-assistant-asks-to-run)
    - [Allow a command an AI assistant asks to run](../axKit/workflows/axkit-tools.md#allow-a-command-an-ai-assistant-asks-to-run)
    - [Deny a command an AI assistant asks to run](../axKit/workflows/axkit-tools.md#deny-a-command-an-ai-assistant-asks-to-run)
    - [Read the caution of a command an AI assistant asks to run, from the list under the text](../axKit/workflows/axkit-tools.md#read-the-caution-of-a-command-an-ai-assistant-asks-to-run-from-the-list-under-the-text)
    - [Deny a command an AI assistant asks to run after reading its caution, and go back to the text](../axKit/workflows/axkit-tools.md#deny-a-command-an-ai-assistant-asks-to-run-after-reading-its-caution-and-go-back-to-the-text)
    - [Keep the history when a command an AI assistant ran asks to clear it](../axKit/workflows/axkit-tools.md#keep-the-history-when-a-command-an-ai-assistant-ran-asks-to-clear-it)
    - [Allow an AI assistant to save the file](../axKit/workflows/axkit-tools.md#allow-an-ai-assistant-to-save-the-file)
    - [Decline an AI assistant's request to save the file](../axKit/workflows/axkit-tools.md#decline-an-ai-assistants-request-to-save-the-file)
    - [Hear a change an AI assistant runs in a window behind the one you are in](../axKit/workflows/axkit-tools.md#hear-a-change-an-ai-assistant-runs-in-a-window-behind-the-one-you-are-in)
    - [Keep the transcript when an AI assistant asks to clear it](../axKit/workflows/axkit-tools.md#keep-the-transcript-when-an-ai-assistant-asks-to-clear-it)
    - [Hear which step an AI assistant's Undo would take back, and keep it](../axKit/workflows/axkit-tools.md#hear-which-step-an-ai-assistants-undo-would-take-back-and-keep-it)
    - [Let an AI assistant's Undo take back the step it named](../axKit/workflows/axkit-tools.md#let-an-ai-assistants-undo-take-back-the-step-it-named)
    - [Hear the field as an AI assistant's template would leave it, and keep the field](../axKit/workflows/axkit-tools.md#hear-the-field-as-an-ai-assistants-template-would-leave-it-and-keep-the-field)
    - [Keep your typing when an AI assistant asks to undo it](../axKit/workflows/axkit-tools.md#keep-your-typing-when-an-ai-assistant-asks-to-undo-it)
    - [Let an AI assistant clear the conversation asked while the message field is empty](../axKit/workflows/axChatCloud.md#let-an-ai-assistant-clear-the-conversation-asked-while-the-message-field-is-empty)
    - [Finish typing a message while an AI assistant's request waits](../axKit/workflows/axChatCloud.md#finish-typing-a-message-while-an-ai-assistants-request-waits)
    - [Show the waiting request with Enter, and send nothing](../axKit/workflows/axChatCloud.md#show-the-waiting-request-with-enter-and-send-nothing)
    - [Send the message with your own Enter after the answer](../axKit/workflows/axChatCloud.md#send-the-message-with-your-own-enter-after-the-answer)
    - [Finish typing a message while an AI assistant's request waits](../axKit/workflows/axChatLocal.md#finish-typing-a-message-while-an-ai-assistants-request-waits-1)
    - [Show the waiting request with Enter, and send nothing](../axKit/workflows/axChatLocal.md#show-the-waiting-request-with-enter-and-send-nothing)
    - [Send the message with your own Enter after the answer](../axKit/workflows/axChatLocal.md#send-the-message-with-your-own-enter-after-the-answer)
    - [Answer an AI assistant's request that came while a program held the screen](../axKit/workflows/axTerminal.md#answer-an-ai-assistants-request-that-came-while-a-program-held-the-screen)
    - [Answer a held request after the key test](../axKit/workflows/axTerminal.md#answer-a-held-request-after-the-key-test)
    - [Hear that an AI assistant's question went behind a program that took the screen](../axKit/workflows/axTerminal.md#hear-that-an-ai-assistants-question-went-behind-a-program-that-took-the-screen)
    - [Answer an AI assistant's request asked while the command field is empty](../axKit/workflows/axTerminal.md#answer-an-ai-assistants-request-asked-while-the-command-field-is-empty)
    - [Finish typing a command while an AI assistant's request waits](../axKit/workflows/axTerminal.md#finish-typing-a-command-while-an-ai-assistants-request-waits-1)
    - [Show the waiting request with Enter, and run nothing](../axKit/workflows/axTerminal.md#show-the-waiting-request-with-enter-and-run-nothing)
    - [Run the typed command with your own Enter after the answer](../axKit/workflows/axTerminal.md#run-the-typed-command-with-your-own-enter-after-the-answer)
    - [Read the terminal while an AI assistant's request arrives, the focus staying there](../axKit/workflows/axTerminal.md#read-the-terminal-while-an-ai-assistants-request-arrives-the-focus-staying-there)
    - [Go to the request with Tab and answer it](../axKit/workflows/axTerminal.md#go-to-the-request-with-tab-and-answer-it)

### Try the tools a tool server offers

- Start a server and call its tools: reaches. 17 goals of the scripts.
  - Ways: Keyboard navigation alone 10, A shortcut 7, A menu 3, The command palette 3, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 13, The menu bar 3, The command palette 1.
  - Its goals:
    - [Find a server by its name](../axKit/workflows/axMCP.md#find-a-server-by-its-name)
    - [Read a server's details](../axKit/workflows/axMCP.md#read-a-servers-details)
    - [Start a server and open its tools](../axKit/workflows/axMCP.md#start-a-server-and-open-its-tools)
    - [Read a tool's description and its arguments](../axKit/workflows/axMCP.md#read-a-tools-description-and-its-arguments)
    - [Fill in an argument and call the tool](../axKit/workflows/axMCP.md#fill-in-an-argument-and-call-the-tool)
    - [Open a tool's answer in axJSON](../axKit/workflows/axMCP.md#open-a-tools-answer-in-axjson)
    - [Read a resource](../axKit/workflows/axMCP.md#read-a-resource)
    - [Stop a server](../axKit/workflows/axMCP.md#stop-a-server)
    - [Read the names of a server's environment variables](../axKit/workflows/axMCP.md#read-the-names-of-a-servers-environment-variables)
    - [Start a server with Enter](../axKit/workflows/axMCP.md#start-a-server-with-enter)
    - [Stop the server selected at the top level](../axKit/workflows/axMCP.md#stop-the-server-selected-at-the-top-level)
    - [Fill in a number](../axKit/workflows/axMCP.md#fill-in-a-number)
    - [Step through a choice with Right and Left](../axKit/workflows/axMCP.md#step-through-a-choice-with-right-and-left)
    - [Choose from a choice's list](../axKit/workflows/axMCP.md#choose-from-a-choices-list)
    - [Call the tool and move by the headings of its result](../axKit/workflows/axMCP.md#call-the-tool-and-move-by-the-headings-of-its-result)
    - [Find a word in a result](../axKit/workflows/axMCP.md#find-a-word-in-a-result)
    - [Start a server again after it stopped](../axKit/workflows/axMCP.md#start-a-server-again-after-it-stopped)
- Add and remove servers of my own: reaches. 12 goals of the scripts.
  - Ways: Keyboard navigation alone 4, A shortcut 8, A menu 5, The command palette 5, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 6, The menu bar 5, The command palette 1.
  - Its goals:
    - [Add a server of your own](../axKit/workflows/axMCP.md#add-a-server-of-your-own)
    - [Rename a server and undo the rename](../axKit/workflows/axMCP.md#rename-a-server-and-undo-the-rename)
    - [Undo the rename](../axKit/workflows/axMCP.md#undo-the-rename)
    - [Remove a server](../axKit/workflows/axMCP.md#remove-a-server)
    - [Undo the removal of a server](../axKit/workflows/axMCP.md#undo-the-removal-of-a-server)
    - [Remove several of your servers at once and bring them back](../axKit/workflows/axMCP.md#remove-several-of-your-servers-at-once-and-bring-them-back)
    - [Bring the removed servers back](../axKit/workflows/axMCP.md#bring-the-removed-servers-back)
    - [Start a server](../axKit/workflows/axMCP.md#start-a-server)
    - [Tick a yes-or-no argument and call the tool](../axKit/workflows/axMCP.md#tick-a-yes-or-no-argument-and-call-the-tool)
    - [Read a resource from a template](../axKit/workflows/axMCP.md#read-a-resource-from-a-template)
    - [Read a prompt's arguments](../axKit/workflows/axMCP.md#read-a-prompts-arguments)
    - [Fill in a prompt and fetch it](../axKit/workflows/axMCP.md#fill-in-a-prompt-and-fetch-it)
- Find, narrow and sort the servers: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 2, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The menu bar 2, The command palette 2.
  - Its goals:
    - [Find a server and go to the next and the previous match](../axKit/workflows/axMCP.md#find-a-server-and-go-to-the-next-and-the-previous-match)
    - [Go back to the previous match](../axKit/workflows/axMCP.md#go-back-to-the-previous-match)
    - [Show only the servers whose name contains a text](../axKit/workflows/axMCP.md#show-only-the-servers-whose-name-contains-a-text)
    - [Put the servers in the order of their names](../axKit/workflows/axMCP.md#put-the-servers-in-the-order-of-their-names)

## Run my computer

14 goals, 24 tasks: reaches 9, stated 1, in part 1, not yet 13. Goals of the window scripts: 71.

### Connect the computer to networks and devices

- Join a Wi-Fi network: not yet.
- Pair a Bluetooth device: not yet.
- Add a printer, and hear why a print did not come out: not yet.

### Look after the power

- Hear how much battery is left: not yet.
- Put the computer to sleep, restart it or shut it down: not yet.

### Install and remove programs

- Install a program: not yet.
- Uninstall a program: not yet.

### Keep room on the disk

- Hear how much room the disk has left: in part, by the goals of "Hear the details of a folder or a file". 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
- Find what takes the most room, and clear it: not yet.

### Deal with what Windows tells me

- Read the notifications I missed, and clear them: not yet.
- Silence notifications for a while: not yet.

### Capture the screen

- Take a screenshot and save it: stated, as axHelp's SPEC.md HE-3.1 states it whole; no window script walks it yet.
- Send a screenshot to someone who helps me: not yet.

### Start a program

- Find a program by a word of its name, and start it: reaches. 19 goals of the scripts.
  - Ways: Keyboard navigation alone 8, A shortcut 6, A menu 4, The command palette 4, axHelp step by step 3.
  - Lowest rung: The keys of the window alone 12, The menu bar 5, The command palette 2.
  - Its goals:
    - [Refresh the list of programs](../axKit/workflows/axStart.md#refresh-the-list-of-programs)
    - [Move through the matches](../axKit/workflows/axStart.md#move-through-the-matches)
    - [Jump to the first or last match, or by a page](../axKit/workflows/axStart.md#jump-to-the-first-or-last-match-or-by-a-page)
    - [Jump to the first match, then by a page](../axKit/workflows/axStart.md#jump-to-the-first-match-then-by-a-page)
    - [Hear the selected match's kind and path](../axKit/workflows/axStart.md#hear-the-selected-matchs-kind-and-path)
    - [Hide the window and show it again](../axKit/workflows/axStart.md#hide-the-window-and-show-it-again)
    - [Hear the first match as you type](../axKit/workflows/axStart.md#hear-the-first-match-as-you-type)
    - [Hear the new first match after deleting a letter](../axKit/workflows/axStart.md#hear-the-new-first-match-after-deleting-a-letter)
    - [Search by several words](../axKit/workflows/axStart.md#search-by-several-words)
    - [Change the hotkey](../axKit/workflows/axStart.md#change-the-hotkey)
    - [Turn the spoken first match off and on](../axKit/workflows/axStart.md#turn-the-spoken-first-match-off-and-on)
    - [Find an app of axKit by its name](../axKit/workflows/axStart.md#find-an-app-of-axkit-by-its-name)
    - [Hear that the match is an app of axKit](../axKit/workflows/axStart.md#hear-that-the-match-is-an-app-of-axkit)
    - [Bring up axStart for the first time after it started with Windows](../axKit/workflows/axStart.md#bring-up-axstart-for-the-first-time-after-it-started-with-windows)
    - [Hide axStart and bring it up again](../axKit/workflows/axStart.md#hide-axstart-and-bring-it-up-again)
    - [Hear that the key of running an automation will soon run one](../axKit/workflows/axStart.md#hear-that-the-key-of-running-an-automation-will-soon-run-one)
    - [Start an app from axStart and hear the mark here and the figure in the app](../axKit/workflows/axStart.md#start-an-app-from-axstart-and-hear-the-mark-here-and-the-figure-in-the-app)
    - [Bring up axStart for the first time with the selected text](../axKit/workflows/axStart.md#bring-up-axstart-for-the-first-time-with-the-selected-text)
    - [Search programs for the selected text](../axKit/workflows/axStart.md#search-programs-for-the-selected-text)

### Move between apps and windows

- Open an app of axKit from any of its windows: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - Its goals:
    - [Open another app with its key](../axKit/workflows/axCalc.md#open-another-app-with-its-key)
- Open a file or a window I had lately: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 4, A menu 4, The command palette 4, axHelp step by step 0.
  - Lowest rung: The menu bar 4.
  - Its goals:
    - [Open a recent file from the palette](../axKit/workflows/axDown.md#open-a-recent-file-from-the-palette)
    - [Find another open window from the palette](../axKit/workflows/axDown.md#find-another-open-window-from-the-palette)
    - [Reopen a window that was closed](../axKit/workflows/axDown.md#reopen-a-window-that-was-closed)
    - [Open a recent file from the palette](../axKit/workflows/axPreview.md#open-a-recent-file-from-the-palette)
- Close a window: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 0, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1.
  - Its goals:
    - [Close the window](../axKit/workflows/axPreview.md#close-the-window)

### See what runs, and end it

- Find a process and end it: reaches. 9 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 5, A menu 6, The command palette 6, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 1, The menu bar 6, The command palette 2.
  - Its goals:
    - [Hear how much memory is in use](../axKit/workflows/axProcess.md#hear-how-much-memory-is-in-use)
    - [Refresh the list](../axKit/workflows/axProcess.md#refresh-the-list)
    - [Sort the processes by name, processor or memory](../axKit/workflows/axProcess.md#sort-the-processes-by-name-processor-or-memory)
    - [Find a process and read its details](../axKit/workflows/axProcess.md#find-a-process-and-read-its-details)
    - [End a process](../axKit/workflows/axProcess.md#end-a-process)
    - [Find a process by typing its name](../axKit/workflows/axProcess.md#find-a-process-by-typing-its-name)
    - [End a process with the processes it started](../axKit/workflows/axProcess.md#end-a-process-with-the-processes-it-started-1)
    - [Select two processes with Space and Shift+Down](../axKit/workflows/axProcess.md#select-two-processes-with-space-and-shiftdown)
    - [End the selected processes together](../axKit/workflows/axProcess.md#end-the-selected-processes-together)
- Read the services of the computer: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 5, A menu 4, The command palette 4, axHelp step by step 2.
  - Lowest rung: The menu bar 4, The command palette 1.
  - Its goals:
    - [Show the services](../axKit/workflows/axProcess.md#show-the-services)
    - [Read a service's details](../axKit/workflows/axProcess.md#read-a-services-details)
    - [Go back from the services to the processes](../axKit/workflows/axProcess.md#go-back-from-the-services-to-the-processes)
    - [Go up to This computer and into another list](../axKit/workflows/axProcess.md#go-up-to-this-computer-and-into-another-list)
    - [Find a service by typing its name](../axKit/workflows/axProcess.md#find-a-service-by-typing-its-name)

### Choose what starts with Windows

- Turn a startup program off, on again, or remove it: reaches. 12 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 7, A menu 4, The command palette 4, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 3, The menu bar 4, a step the walk does not match to a row of the inventory 5.
  - Its goals:
    - [Read a startup program's details](../axKit/workflows/axProcess.md#read-a-startup-programs-details)
    - [Show the startup programs](../axKit/workflows/axProcess.md#show-the-startup-programs)
    - [Turn a startup program off](../axKit/workflows/axProcess.md#turn-a-startup-program-off)
    - [Turn a startup program on again](../axKit/workflows/axProcess.md#turn-a-startup-program-on-again)
    - [Remove a startup program](../axKit/workflows/axProcess.md#remove-a-startup-program)
    - [Turn a Startup folder shortcut off and on again from its details](../axKit/workflows/axProcess.md#turn-a-startup-folder-shortcut-off-and-on-again-from-its-details)
    - [Turn the shortcut on again from its details](../axKit/workflows/axProcess.md#turn-the-shortcut-on-again-from-its-details)
    - [Remove a shortcut from the Startup folder](../axKit/workflows/axProcess.md#remove-a-shortcut-from-the-startup-folder)
    - [Select two startup programs and remove them together](../axKit/workflows/axProcess.md#select-two-startup-programs-and-remove-them-together)
    - [Show the startup entries of Store apps](../axKit/workflows/axProcess.md#show-the-startup-entries-of-store-apps)
    - [Turn a Store app's startup entry off](../axKit/workflows/axProcess.md#turn-a-store-apps-startup-entry-off)
    - [Turn a Store app's startup entry on again](../axKit/workflows/axProcess.md#turn-a-store-apps-startup-entry-on-again)

### Find and paste what I copied before

- Go back through what I copied, and paste it: reaches. 16 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 8, A menu 5, The command palette 5, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 6, The menu bar 5, The command palette 5.
  - Its goals:
    - [Move through the copied items](../axKit/workflows/axClip.md#move-through-the-copied-items)
    - [Jump to the newest or oldest item, or by a page](../axKit/workflows/axClip.md#jump-to-the-newest-or-oldest-item-or-by-a-page)
    - [Jump to the newest item, then by a page](../axKit/workflows/axClip.md#jump-to-the-newest-item-then-by-a-page)
    - [Read an item's whole text](../axKit/workflows/axClip.md#read-an-items-whole-text)
    - [Pause the recording and start it again](../axKit/workflows/axClip.md#pause-the-recording-and-start-it-again)
    - [Remove an item](../axKit/workflows/axClip.md#remove-an-item)
    - [Clear the clipboard history](../axKit/workflows/axClip.md#clear-the-clipboard-history)
    - [Hide the window and show it again](../axKit/workflows/axClip.md#hide-the-window-and-show-it-again)
    - [Read a copy of several lines in full](../axKit/workflows/axClip.md#read-a-copy-of-several-lines-in-full)
    - [Type a second word to narrow the list](../axKit/workflows/axClip.md#type-a-second-word-to-narrow-the-list)
    - [Bring up axClip for the first time after it started with Windows](../axKit/workflows/axClip.md#bring-up-axclip-for-the-first-time-after-it-started-with-windows)
    - [Hide axClip and bring it up again](../axKit/workflows/axClip.md#hide-axclip-and-bring-it-up-again)
    - [Bring up axClip with the selected text](../axKit/workflows/axClip.md#bring-up-axclip-with-the-selected-text)
    - [Quit axClip](../axKit/workflows/axClip.md#quit-axclip)
    - [Bring up axClip with nothing taken](../axKit/workflows/axClip.md#bring-up-axclip-with-nothing-taken)
    - [Quit axClip](../axKit/workflows/axClip.md#quit-axclip-1)

### Keep my programs up to date

- Check for updates, and hear which version I have: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 3, The command palette 3, axHelp step by step 0.
  - Lowest rung: The menu bar 3, a step the walk does not match to a row of the inventory 1.
  - Its goals:
    - [Hear the version of axKit](../axKit/workflows/axDown.md#hear-the-version-of-axkit)
    - [Check for updates](../axKit/workflows/axDown.md#check-for-updates)
    - [Hear the version of axKit with its apps and folders](../axKit/workflows/axDown.md#hear-the-version-of-axkit-with-its-apps-and-folders)
    - [Turn the update check at start on or off](../axKit/workflows/axDown.md#turn-the-update-check-at-start-on-or-off)

### Change the computer's settings

- Change what the screen shows: not yet.

### Notice what the screen shows without saying it

- Find and answer a dialog that appeared unannounced: not yet.
  - On the benchmark: [T04, Finding and answering a dialog that was not announced](benchmark.md#t04-finding-and-answering-a-dialog-that-was-not-announced).

## Keep passwords and private things safe

4 goals, 9 tasks: reaches 6, stated 0, in part 0, not yet 3. Goals of the window scripts: 42.

### Keep my accounts safe

- Type the code of my second factor when a site asks: not yet.
- Tell a false message that wants my password from a real one: not yet.
- Get back into an account I am locked out of: not yet.

### Keep my passwords

- Open my password database, and choose when it locks: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 1, A menu 2, The command palette 2, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 3, The menu bar 2.
  - Its goals:
    - [Unlock a password database](../axKit/workflows/axPass.md#unlock-a-password-database)
    - [Refresh the database](../axKit/workflows/axPass.md#refresh-the-database)
    - [Agree to the reminder and unlock the database](../axKit/workflows/axPass.md#agree-to-the-reminder-and-unlock-the-database)
    - [Choose when axPass locks by itself](../axKit/workflows/axPass.md#choose-when-axpass-locks-by-itself)
    - [Open the last database again without naming it](../axKit/workflows/axPass.md#open-the-last-database-again-without-naming-it)
- Find an entry and read its fields: reaches. 8 goals of the scripts.
  - Ways: Keyboard navigation alone 2, A shortcut 4, A menu 5, The command palette 5, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2, The menu bar 5, The command palette 1.
  - Its goals:
    - [Open a group and go back up](../axKit/workflows/axPass.md#open-a-group-and-go-back-up)
    - [Read an entry's fields](../axKit/workflows/axPass.md#read-an-entrys-fields)
    - [Move between the entries and the fields](../axKit/workflows/axPass.md#move-between-the-entries-and-the-fields)
    - [Hear one field of an entry](../axKit/workflows/axPass.md#hear-one-field-of-an-entry)
    - [Hear every field of an entry at once](../axKit/workflows/axPass.md#hear-every-field-of-an-entry-at-once)
    - [Show only the entries whose name contains a text](../axKit/workflows/axPass.md#show-only-the-entries-whose-name-contains-a-text)
    - [Put the entries in the order of their names](../axKit/workflows/axPass.md#put-the-entries-in-the-order-of-their-names)
    - [Select entries as you move and deselect them all](../axKit/workflows/axPass.md#select-entries-as-you-move-and-deselect-them-all)
- Add, change and delete entries: reaches. 19 goals of the scripts.
  - Ways: Keyboard navigation alone 6, A shortcut 13, A menu 9, The command palette 9, axHelp step by step 2.
  - Lowest rung: The keys of the window alone 10, The menu bar 9.
  - Its goals:
    - [Change a user name](../axKit/workflows/axPass.md#change-a-user-name)
    - [Undo a change](../axKit/workflows/axPass.md#undo-a-change)
    - [Rename an entry](../axKit/workflows/axPass.md#rename-an-entry)
    - [Add an entry](../axKit/workflows/axPass.md#add-an-entry)
    - [Move an entry to the Recycle Bin and undo it](../axKit/workflows/axPass.md#move-an-entry-to-the-recycle-bin-and-undo-it)
    - [Move several entries to the Recycle Bin at once and undo it](../axKit/workflows/axPass.md#move-several-entries-to-the-recycle-bin-at-once-and-undo-it)
    - [Bring the entries back from the Recycle Bin](../axKit/workflows/axPass.md#bring-the-entries-back-from-the-recycle-bin)
    - [Set a generated password](../axKit/workflows/axPass.md#set-a-generated-password)
    - [Move an entry to another group](../axKit/workflows/axPass.md#move-an-entry-to-another-group)
    - [Write an entry's notes over two lines](../axKit/workflows/axPass.md#write-an-entrys-notes-over-two-lines)
    - [Change an entry's URL](../axKit/workflows/axPass.md#change-an-entrys-url)
    - [Set a password typed twice](../axKit/workflows/axPass.md#set-a-password-typed-twice)
    - [Change an entry's title in its fields](../axKit/workflows/axPass.md#change-an-entrys-title-in-its-fields)
    - [Move an entry to the Recycle Bin](../axKit/workflows/axPass.md#move-an-entry-to-the-recycle-bin)
    - [Make a new group](../axKit/workflows/axPass.md#make-a-new-group)
    - [Move a group to the Recycle Bin](../axKit/workflows/axPass.md#move-a-group-to-the-recycle-bin)
    - [Delete an entry for good from the Recycle Bin](../axKit/workflows/axPass.md#delete-an-entry-for-good-from-the-recycle-bin)
    - [Delete an entry and hear where it went](../axKit/workflows/axPass.md#delete-an-entry-and-hear-where-it-went)
    - [Bring a deleted entry back](../axKit/workflows/axPass.md#bring-a-deleted-entry-back)
- Make a backup of my passwords: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 2, The command palette 2, axHelp step by step 1.
  - Lowest rung: The menu bar 2.
  - Its goals:
    - [Make a backup now](../axKit/workflows/axPass.md#make-a-backup-now)
    - [Show the backups in axFile](../axKit/workflows/axPass.md#show-the-backups-in-axfile)

### Keep my private windows from AI assistants and programs

- Open a private window to an assistant only while I need it: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 5, The command palette 5, axHelp step by step 0.
  - Lowest rung: The menu bar 5, a step the walk does not match to a row of the inventory 1.
  - Its goals:
    - [Open this window to axKit Tools](../axKit/workflows/axkit-tools.md#open-this-window-to-axkit-tools)
    - [Close this window to axKit Tools](../axKit/workflows/axkit-tools.md#close-this-window-to-axkit-tools)
    - [Open axClip's window to axKit Tools](../axKit/workflows/axkit-tools.md#open-axclips-window-to-axkit-tools)
    - [Keep the clipboard history when you open axClip to axKit Tools](../axKit/workflows/axkit-tools.md#keep-the-clipboard-history-when-you-open-axclip-to-axkit-tools)
    - [Clear the clipboard history as you open axClip to axKit Tools](../axKit/workflows/axkit-tools.md#clear-the-clipboard-history-as-you-open-axclip-to-axkit-tools)
    - [Say yes to an AI assistant's Open on a password database and hear that it was not done](../axKit/workflows/axkit-tools.md#say-yes-to-an-ai-assistants-open-on-a-password-database-and-hear-that-it-was-not-done)

### Approve with a secret only I know

- Approve or decline an entry with my passphrase: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The menu bar 2.
  - Its goals:
    - [A wrong passphrase approves nothing](../axKit/workflows/axTask.md#a-wrong-passphrase-approves-nothing)
    - [Approve an entry with the passphrase](../axKit/workflows/axTask.md#approve-an-entry-with-the-passphrase)

## Teach and assess

3 goals, 11 tasks: reaches 1, stated 0, in part 2, not yet 8. Goals of the window scripts: 1.

### Run a course online

- Enter and look up grades in a course's grade book: not yet.
  - On the benchmark: [T11, Working in the Blackboard Grade Center](benchmark.md#t11-working-in-the-blackboard-grade-center).
- Build the modules of a course: not yet.
  - On the benchmark: [D.1.1, Building a course's modules](benchmark.md#d11-building-a-courses-modules).
- Set up an assignment: not yet.
  - On the benchmark: [D.1.2, Setting up an assignment](benchmark.md#d12-setting-up-an-assignment).
- Keep watch over a course's discussions: not yet.
  - On the benchmark: [D.1.3, Keeping watch over discussion forums](benchmark.md#d13-keeping-watch-over-discussion-forums).

### Assess students' work

- Review the videos students hand in: in part, by the goals of "Play, pause, seek and change the speed". 8 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 5, A menu 7, The command palette 7, axHelp step by step 3.
  - Lowest rung: The keys of the window alone 1, The menu bar 7.
  - On the benchmark: [T12, Reviewing students' video submissions](benchmark.md#t12-reviewing-students-video-submissions).
- Review a report of matching text: not yet.
  - On the benchmark: [T13, Reviewing Turnitin similarity reports](benchmark.md#t13-reviewing-turnitin-similarity-reports).
- Write the questions of an exam: not yet.
  - On the benchmark: [D.2.1, Writing exam questions](benchmark.md#d21-writing-exam-questions).
- Work out final grades: not yet.
  - On the benchmark: [D.2.2, Working out the final grades](benchmark.md#d22-working-out-the-final-grades).
- Give feedback by voice: not yet.
  - On the benchmark: [D.2.3, Giving feedback by voice](benchmark.md#d23-giving-feedback-by-voice).

### Make and read presentations

- Read a presentation slide by slide: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - Its goals:
    - [Read a PowerPoint presentation slide by slide](../axKit/workflows/axPreview.md#read-a-powerpoint-presentation-slide-by-slide)
- Make a presentation every student can follow: in part, by the goals of "Read a presentation slide by slide". 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - On the benchmark: [T14, Making accessible PowerPoint presentations](benchmark.md#t14-making-accessible-powerpoint-presentations).

## Do research and write it up

5 goals, 11 tasks: reaches 0, stated 0, in part 0, not yet 11. Goals of the window scripts: 0.

### Read a paper with its figures and equations

- Understand a figure or a chart: not yet.
  - On the benchmark: [T09, Understanding scientific figures and charts](benchmark.md#t09-understanding-scientific-figures-and-charts).
- Understand an equation: not yet.
  - On the benchmark: [T10, Understanding the equations in a paper](benchmark.md#t10-understanding-the-equations-in-a-paper).

### Search the literature

- Search a database of papers: not yet.
  - On the benchmark: [I.1.1, Searching the literature](benchmark.md#i11-searching-the-literature).
- Take the citations I found with me: not yet.
  - On the benchmark: [I.1.2, Exporting citations](benchmark.md#i12-exporting-citations).

### Keep my references

- Remove the references I have twice: not yet.
  - On the benchmark: [C.2.1, Removing duplicate references](benchmark.md#c21-removing-duplicate-references).
- Keep notes on a paper beside its reference: not yet.
  - On the benchmark: [C.2.2, Annotating a PDF in a reference manager](benchmark.md#c22-annotating-a-pdf-in-a-reference-manager).

### Write in LaTeX

- Understand why a document did not compile: not yet.
  - On the benchmark: [C.3.1, Understanding a LaTeX error](benchmark.md#c31-understanding-a-latex-error).
- Check an equation as it will be printed: not yet.
  - On the benchmark: [C.3.2, Checking an equation as it is typeset](benchmark.md#c32-checking-an-equation-as-it-is-typeset).

### Supervise research students

- Follow how each student is getting on: not yet.
  - On the benchmark: [F.1.1, Following students' progress](benchmark.md#f11-following-students-progress).
- Review a chapter of a thesis: not yet.
  - On the benchmark: [F.1.2, Reviewing a thesis chapter](benchmark.md#f12-reviewing-a-thesis-chapter).
- Write a letter of reference: not yet.
  - On the benchmark: [F.1.3, Writing letters of reference](benchmark.md#f13-writing-letters-of-reference).

## Handle forms and administration

2 goals, 5 tasks: reaches 0, stated 0, in part 0, not yet 5. Goals of the window scripts: 0.

### Fill in long forms

- Fill in a long form of an employer's site: not yet.
  - On the benchmark: [T19, Filling in long forms on an HR portal](benchmark.md#t19-filling-in-long-forms-on-an-hr-portal).
- Ask for leave: not yet.
  - On the benchmark: [E.2.1, Requesting leave](benchmark.md#e21-requesting-leave).
- Send in an application for ethical review: not yet.
  - On the benchmark: [E.2.3, Submitting an ethics application](benchmark.md#e23-submitting-an-ethics-application).

### Claim and keep track of money

- Claim expenses with pictures of the receipts: not yet.
  - On the benchmark: [T18, Making an expense claim with pictures of receipts](benchmark.md#t18-making-an-expense-claim-with-pictures-of-receipts).
- Keep track of what is left of a budget: not yet.
  - On the benchmark: [E.2.2, Keeping track of a grant's budget](benchmark.md#e22-keeping-track-of-a-grants-budget).

## Automate repeated work

2 goals, 3 tasks: reaches 3, stated 0, in part 0, not yet 0. Goals of the window scripts: 32.

### Run a series of steps again and again

- Browse the workflows, and read their steps: reaches. 12 goals of the scripts.
  - Ways: Keyboard navigation alone 6, A shortcut 3, A menu 5, The command palette 5, axHelp step by step 1.
  - Lowest rung: The keys of the window alone 7, The menu bar 5.
  - Its goals:
    - [Open a folder of workflows](../axKit/workflows/axAutomate.md#open-a-folder-of-workflows)
    - [Open a workflow and read its steps](../axKit/workflows/axAutomate.md#open-a-workflow-and-read-its-steps)
    - [Read a step's details](../axKit/workflows/axAutomate.md#read-a-steps-details)
    - [Read what a workflow covers and whether it can run](../axKit/workflows/axAutomate.md#read-what-a-workflow-covers-and-whether-it-can-run)
    - [Read the marks after a step's sentence](../axKit/workflows/axAutomate.md#read-the-marks-after-a-steps-sentence)
    - [Read what a step does when it fails and what it reports](../axKit/workflows/axAutomate.md#read-what-a-step-does-when-it-fails-and-what-it-reports)
    - [Read the folder again after a workflow was added](../axKit/workflows/axAutomate.md#read-the-folder-again-after-a-workflow-was-added)
    - [Read every key of the window](../axKit/workflows/axAutomate.md#read-every-key-of-the-window)
    - [Open a workflow file as text in axJSON](../axKit/workflows/axAutomate.md#open-a-workflow-file-as-text-in-axjson)
    - [Open a script as text in axDown](../axKit/workflows/axAutomate.md#open-a-script-as-text-in-axdown)
    - [Put the workflows in the order of their names](../axKit/workflows/axAutomate.md#put-the-workflows-in-the-order-of-their-names)
    - [Come back to the folder used last](../axKit/workflows/axAutomate.md#come-back-to-the-folder-used-last)
- Run workflows, and hear how they went: reaches. 11 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 8, A menu 8, The command palette 8, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 3, The menu bar 8.
  - Its goals:
    - [Run every workflow of a folder](../axKit/workflows/axAutomate.md#run-every-workflow-of-a-folder)
    - [Read how a workflow's last run went](../axKit/workflows/axAutomate.md#read-how-a-workflows-last-run-went)
    - [Read why a step of the run failed](../axKit/workflows/axAutomate.md#read-why-a-step-of-the-run-failed)
    - [Read the report of a workflow's last run](../axKit/workflows/axAutomate.md#read-the-report-of-a-workflows-last-run)
    - [Run one workflow and stop it partway](../axKit/workflows/axAutomate.md#run-one-workflow-and-stop-it-partway)
    - [Run a workflow that runs commands](../axKit/workflows/axAutomate.md#run-a-workflow-that-runs-commands)
    - [Stop the run of a folder partway](../axKit/workflows/axAutomate.md#stop-the-run-of-a-folder-partway)
    - [Read on the rows how far a stopped run came](../axKit/workflows/axAutomate.md#read-on-the-rows-how-far-a-stopped-run-came)
    - [Run only the workflows you selected](../axKit/workflows/axAutomate.md#run-only-the-workflows-you-selected)
    - [Hear why a workflow that opens a sensitive app cannot run](../axKit/workflows/axAutomate.md#hear-why-a-workflow-that-opens-a-sensitive-app-cannot-run)
    - [Run a folder whose workflows open sensitive apps](../axKit/workflows/axAutomate.md#run-a-folder-whose-workflows-open-sensitive-apps)

### Let a list act on its items

- Run an action of a list on an item: reaches. 9 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 6, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The command palette 6, a step the walk does not match to a row of the inventory 3.
  - Its goals:
    - [Run an action key on an item](../axKit/workflows/axTask.md#run-an-action-key-on-an-item)
    - [Move an item to another list with an action key](../axKit/workflows/axTask.md#move-an-item-to-another-list-with-an-action-key)
    - [Give a list another action](../axKit/workflows/axTask.md#give-a-list-another-action)
    - [Set fields with an action's key](../axKit/workflows/axTask.md#set-fields-with-an-actions-key)
    - [Read what a program would do before its first run, and cancel it](../axKit/workflows/axTask.md#read-what-a-program-would-do-before-its-first-run-and-cancel-it)
    - [Run a program on an item, and hear how it ends](../axKit/workflows/axTask.md#run-a-program-on-an-item-and-hear-how-it-ends)
    - [Fill in an action's form](../axKit/workflows/axTask.md#fill-in-an-actions-form)
    - [Stop a running action](../axKit/workflows/axTask.md#stop-a-running-action)
    - [Put a command into axTerminal's command field](../axKit/workflows/axTask.md#put-a-command-into-axterminals-command-field)

## Learn and look things up

4 goals, 7 tasks: reaches 0, stated 0, in part 0, not yet 7. Goals of the window scripts: 0.

### Read books

- Read an ebook by chapter and keep my place: not yet.
- Read a DAISY talking book: not yet.
- Borrow a book from a library for blind readers: not yet.

### Understand words and languages

- Look up what a word means: not yet.
- Translate a text into my language: not yet.

### Look something up

- Look up a fact: not yet.

### Learn something new

- Take a course online: not yet.

## Play games

1 goal, 3 tasks: reaches 0, stated 0, in part 0, not yet 3. Goals of the window scripts: 0.

### Play a game by ear

- Play a card or board game against the computer: not yet.
- Solve a word puzzle: not yet.
- Play a game with friends online: not yet.

## Look after my health online

1 goal, 4 tasks: reaches 0, stated 0, in part 0, not yet 4. Goals of the window scripts: 0.

### Use my doctor's patient portal

- Book an appointment: not yet.
- Read my test results: not yet.
- Send a message to my doctor: not yet.
- Order a repeat prescription: not yet.

## Look for work

1 goal, 4 tasks: reaches 0, stated 0, in part 0, not yet 4. Goals of the window scripts: 0.

### Apply for a job

- Search a job site for openings: not yet.
- Write my CV and keep it up to date: not yet.
- Fill in an employer's application form and upload my CV: not yet.
- Take an interview by video call: not yet.

## Use the computer by ear and keyboard

9 goals, 19 tasks: reaches 14, stated 0, in part 0, not yet 5. Goals of the window scripts: 45.

### Set up how I read the screen

- Read and write on a braille display: not yet.
- Change the speech rate and the voice of my screen reader: not yet.
- Enlarge part of the screen with a magnifier: not yet.

### Learn the keys of a program

- Practise a program's keys until I know them: not yet.
- Follow a lesson in using a new program: not yet.

### Find out what I can do here

- Find a command by its name, and run it: reaches. 3 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 3, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 2.
  - Its goals:
    - [Read the keys in the command palette](../axKit/workflows/axCalc.md#read-the-keys-in-the-command-palette)
    - [Move through the commands of the palette](../axKit/workflows/axDown.md#move-through-the-commands-of-the-palette)
    - [Run a command found by its name](../axKit/workflows/axDown.md#run-a-command-found-by-its-name)
- Read the keys of the window: reaches. 7 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 2, A menu 5, The command palette 5, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2, The menu bar 5.
  - Its goals:
    - [Read the keyboard shortcuts](../axKit/workflows/axCalc.md#read-the-keyboard-shortcuts)
    - [Open the keyboard shortcuts](../axKit/workflows/axDown.md#open-the-keyboard-shortcuts)
    - [Move through the keyboard shortcuts by heading](../axKit/workflows/axDown.md#move-through-the-keyboard-shortcuts-by-heading)
    - [Find a word in the keyboard shortcuts](../axKit/workflows/axDown.md#find-a-word-in-the-keyboard-shortcuts)
    - [Close the keyboard shortcuts and go back to the text](../axKit/workflows/axDown.md#close-the-keyboard-shortcuts-and-go-back-to-the-text)
    - [Read the keyboard shortcuts](../axKit/workflows/axMedia.md#read-the-keyboard-shortcuts)
    - [Read the keyboard shortcuts](../axKit/workflows/axProcess.md#read-the-keyboard-shortcuts)
- Read the guide of an app: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 6, The command palette 6, axHelp step by step 2.
  - Lowest rung: The menu bar 6.
  - Its goals:
    - [Read the user guide](../axKit/workflows/axDown.md#read-the-user-guide)
    - [Read the licence, the attribution and the axKit guide](../axKit/workflows/axDown.md#read-the-licence-the-attribution-and-the-axkit-guide)
    - [Read the attribution](../axKit/workflows/axDown.md#read-the-attribution)
    - [Read the axKit guide](../axKit/workflows/axDown.md#read-the-axkit-guide)
    - [Read the user guide](../axKit/workflows/axFile.md#read-the-user-guide)
    - [Read the user guide](../axKit/workflows/axPreview.md#read-the-user-guide)
- Learn what each sound means: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - Its goals:
    - [Read what each sound means](../axKit/workflows/axFile.md#read-what-each-sound-means)

### Find out what a key does

- Press a key and hear what it would do, with nothing done: reaches. 6 goals of the scripts.
  - Ways: Keyboard navigation alone 2, A shortcut 2, A menu 4, The command palette 4, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2, The menu bar 4.
  - Its goals:
    - [Start the key test](../axKit/workflows/axDown.md#start-the-key-test)
    - [Hear what a key does without doing it](../axKit/workflows/axDown.md#hear-what-a-key-does-without-doing-it)
    - [End the key test](../axKit/workflows/axDown.md#end-the-key-test)
    - [Hear what a key does without doing it](../axKit/workflows/axFile.md#hear-what-a-key-does-without-doing-it)
    - [Test what a key does](../axKit/workflows/axTask.md#test-what-a-key-does)
    - [End the key test](../axKit/workflows/axTask.md#end-the-key-test)

### Know where I am and what happened

- Hear the status of the window: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 1, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - Its goals:
    - [Hear the status bar](../axKit/workflows/axFile.md#hear-the-status-bar)
- Hear what kind of thing opened: reaches. 4 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 2, A menu 3, The command palette 3, axHelp step by step 0.
  - Lowest rung: The menu bar 3, The command palette 1.
  - Its goals:
    - [Hear that a text to read opened](../axKit/workflows/axTask.md#hear-that-a-text-to-read-opened)
    - [Hear that a field to type in opened](../axKit/workflows/axTask.md#hear-that-a-field-to-type-in-opened)
    - [Hear that a form opened, and its explanation only on demand](../axKit/workflows/axTask.md#hear-that-a-form-opened-and-its-explanation-only-on-demand)
    - [Turn the entry sounds off and on](../axKit/workflows/axTask.md#turn-the-entry-sounds-off-and-on)

### Know when I reach the end

- Hear the first and the last of a list or a text: reaches. 5 goals of the scripts.
  - Ways: Keyboard navigation alone 3, A shortcut 2, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 4, The menu bar 1.
  - Its goals:
    - [Hear that Left and Right move through no items of a list](../axKit/workflows/axCalc.md#hear-that-left-and-right-move-through-no-items-of-a-list-1)
    - [Hear the edge sound at the first and the last line](../axKit/workflows/axDown.md#hear-the-edge-sound-at-the-first-and-the-last-line)
    - [Hear the edge sound at the end of the conversation](../axKit/workflows/axChatCloud.md#hear-the-edge-sound-at-the-end-of-the-conversation)
    - [Hear the ends of a question's answers](../axKit/workflows/axChatCloud.md#hear-the-ends-of-a-questions-answers)
    - [Hear that a list with no item has nowhere to go](../axKit/workflows/axTask.md#hear-that-a-list-with-no-item-has-nowhere-to-go)

### Keep control of the keyboard

- Land on the item a fast run of arrows reaches: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 0, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 1.
  - Its goals:
    - [Run quickly down a question's answers and land on the last](../axKit/workflows/axChatCloud.md#run-quickly-down-a-questions-answers-and-land-on-the-last)
    - [Run quickly down a folder and land on the file you counted to](../axKit/workflows/axFile.md#run-quickly-down-a-folder-and-land-on-the-file-you-counted-to)
- Come back to a field where I left it: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 2, A shortcut 0, A menu 0, The command palette 0, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 2.
  - Its goals:
    - [Leave a field with Tab and come back, and type on where the caret was](../axKit/workflows/axChatCloud.md#leave-a-field-with-tab-and-come-back-and-type-on-where-the-caret-was)
    - [Do the same after the window set the field's text](../axKit/workflows/axChatCloud.md#do-the-same-after-the-window-set-the-fields-text)

### Set how the text looks and sounds

- Change the size of the text, and its font: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 2, A menu 2, The command palette 2, axHelp step by step 0.
  - Lowest rung: The menu bar 2.
  - Its goals:
    - [Change the text size](../axKit/workflows/axDown.md#change-the-text-size)
    - [Change the text size](../axKit/workflows/axPreview.md#change-the-text-size)
- Change the colours: reaches. 3 goals of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 3, The command palette 3, axHelp step by step 0.
  - Lowest rung: The menu bar 3.
  - Its goals:
    - [Make a theme file and open it](../axKit/workflows/axDown.md#make-a-theme-file-and-open-it)
    - [Reload the theme](../axKit/workflows/axDown.md#reload-the-theme)
    - [Turn the theme off and on](../axKit/workflows/axDown.md#turn-the-theme-off-and-on)
- Turn the sounds of a text on and off: reaches. 2 goals of the scripts.
  - Ways: Keyboard navigation alone 1, A shortcut 0, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The keys of the window alone 1, The menu bar 1.
  - Its goals:
    - [Hear the sound when the caret reaches a heading](../axKit/workflows/axDown.md#hear-the-sound-when-the-caret-reaches-a-heading)
    - [Turn the heading sound off and on](../axKit/workflows/axDown.md#turn-the-heading-sound-off-and-on)

### Keep my settings as I set them

- Change a setting with two windows of an app open: reaches. 1 goal of the scripts.
  - Ways: Keyboard navigation alone 0, A shortcut 0, A menu 1, The command palette 1, axHelp step by step 0.
  - Lowest rung: The menu bar 1.
  - Its goals:
    - [Change one setting in each of two windows](../axKit/workflows/axFile.md#change-one-setting-in-each-of-two-windows)
