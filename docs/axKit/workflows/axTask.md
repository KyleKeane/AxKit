# axTask: workflows

Written by `tools/workflows.ps1`; never edit it by hand. Every goal below is played by axKit's automated checks as it
is written here: the steps are what the check presses and types, and the lines under a step are what axKit says. A
line "You hear" gives what axKit says there; "something with" and words in quotes give a part of it. After "Type"
the text to type stands in quotes: the quotes and the full stop after them are not typed. The file names and the
words typed are the check's examples: use your own. Where a step names a command after its key, the key is that
command's in this version of axKit.

## Move through tasks and change an item's fields

Starts with: Open axTask with the folder tasks.

### Move among the lists by their headings

1. Press Ctrl+Shift+Up (Previous section; Navigation menu).
    You hear the sound Edge.
2. Press Ctrl+Shift+Down (Next section; Navigation menu).
3. Press Down.
4. Press Ctrl+1 (Next heading level 1).

### Open a list

1. Press Right.
    You hear: Home, 2 items, 1 file not shown, Fix the tap, due 30 October 2099.

### Hear the status bar

1. Press F9 (Say the status; Window menu).
    You hear something with "tasks" in it.
2. Press Down.

### Open an item's fields

1. Press Enter.
    You hear: Home, 2 items.
2. Press Enter.
3. Press Escape.
4. Press Tab.
5. Press Down three times.

### Move between the list and the fields

1. Press Escape.
2. Press Tab.
3. Press Shift+Tab.

### Mark a task done or not done

1. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Done: Fix the tap.
2. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Not done: Fix the tap.

### Set a due date by typing a weekday

1. Press Tab.
2. Press Enter.
3. Press Ctrl+A (Select all; Actions menu).
4. Type "friday".
5. Press Enter.
    You hear something with "Friday" in it.

### Give a field its first value

1. Press Down.
2. Press Enter.
3. Press Down twice.
4. Press Enter.
    You hear: Saved.

### Change a choice to its previous or next value

1. Press Left.
    You hear: Priority: High.
2. Press Left.
    You hear the sound Edge.
3. Press Right.
    You hear: Priority: Low.
4. Press Right.
    You hear the sound Edge.
5. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: Priority: Low.
6. Press Right.
    You hear: Priority: Low.
7. Press Home.

### Set a check field on or off

1. Press Right.
    You hear the sound Edge.
2. Press Left.
    You hear the sound Edge.
3. Press Down.
4. Press Left.
    You hear the sound Edge.
5. Press Right.
    You hear: Done: done.
6. Press Right.
    You hear the sound Edge.
7. Press Left.
    You hear: Done: not done.
8. Press Home.

### Rename an item

1. Press Escape.
2. Press F2 (Rename; Context menu).
3. Type "Fix the sink".
4. Press Enter.
    You hear: Renamed Fix the sink.

### Add an item

1. Press Left.
2. Type "s".
3. Press Right.
4. Press Ctrl+N (New item; Actions menu).
5. Type "Bread".
6. Press Enter.
    You hear: Added Bread.

### Archive an item and undo it

1. Press Delete.
    You hear: Archived Bread.
2. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: Archived Bread.

### Hear every field of an item

1. Press F7 (Read in full; Context menu).
    You hear: Milk. Notes: empty.

### Show all tasks, the soonest due first

1. Press Alt+0 (All tasks; Navigation menu).
    You hear: All tasks, 4 items, Fix the sink, due.
2. Press Left.

## Make lists, link items and use smart lists

Starts with: Open axTask with the folder tasks.

### Read a list's details

1. Press Down.
2. Press Tab.
3. Press Down three times.

### Write notes of several lines

1. Press Up.
2. Press Enter.
3. Type "First line".
4. Press Enter.
    You hear: new line.
5. Type "Second line".
6. Press Tab.
7. Press Enter.
    You hear: Notes: First line, and 1 more line.

### Link one item to another

1. Press Escape.
2. Press Right.
3. Press Tab.
4. Press End.
5. Press Enter.
6. Type "Washer".
7. Press Enter.
    You hear: Saved.

### Make a checklist a plain list and back

1. Press Left.
2. Choose Remove Done from every item in the Actions menu.
    You hear: Shopping is a plain list: Done is hidden, and kept in the items that have it.

### Make a plain list a checklist again

1. Choose Add Done to every item in the Actions menu.
    You hear: Shopping is a checklist: every item has Done.

### Make a new list

1. Press Ctrl+Shift+N (New list; Actions menu).
2. Type "Garden".
3. Press Enter.
    You hear: Made Garden.
4. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: Made Garden.

### Hide and show done tasks

1. Press Ctrl+H (Hide done tasks; Options menu).
    You hear: Hide done tasks, checked.
2. Press Left.
3. Press Right.
    You hear: Home, 1 item, 1 done hidden.
4. Press Ctrl+H (Hide done tasks; Options menu).
    You hear: Hide done tasks, not checked.

## Group lists into sections

Starts with: Open axTask with the folder tasks.

### Move a list into a new section

1. Type "w".
2. Press Ctrl+M (Move to section; Context menu).
3. Press End.
4. Press Enter.
    You hear the sound Edge.
    You hear: Type the section's name.
5. Type "Jobs".
6. Press Enter.
    You hear: Moved Work to Jobs.

### Move among the sections by their headings

1. Press Ctrl+Shift+Up (Previous section; Navigation menu).
2. Press Ctrl+Shift+Down twice (Next section; Navigation menu).
3. Press Ctrl+1 (Next heading level 1).

### Make a new list in a section

1. Press Ctrl+Shift+N (New list; Actions menu).
2. Type "Clients".
3. Press Enter.
    You hear: Made Clients.
4. Press Up.

### Put a list in a section from its details

1. Press Ctrl+Shift+Up (Previous section; Navigation menu).
2. Press Down.
3. Press Tab.
4. Press Enter.
5. Type "Jobs".
6. Press Enter.
    You hear: Section: Jobs.
7. Press Escape.

### Move a list back to Your lists

1. Press Ctrl+Shift+Up (Previous section; Navigation menu).
2. Type "h".
3. Press Ctrl+M (Move to section; Context menu).
4. Press Home.
5. Press Enter.
    You hear: Moved Home to Your lists.

### Archive a list and undo it

1. Press Left.
2. Press Delete.
    You hear: Archived Work.

## Act on items with action keys

Starts with: Open axTask with the folder tasks.

### Run an action key on an item

1. Press Left.
2. Press Home.
3. Press Down.
4. Press Right.
5. Press Ctrl+3 (Action key 3).
    You hear the sound Edge.
    You hear: No action on Ctrl+3 in this list; its actions are written in its configuration, Ctrl+J on the list.
6. Press Ctrl+1 (Action key 1).
    You hear: Done: Done: done.

### Move an item to another list with an action key

1. Press Ctrl+2 (Action key 2).
    You hear: Ctrl+2 in this list now moves to ../Later. Press it again to do it.
2. Press Ctrl+2 (Action key 2).
    You hear: Later: Fix the tap moved to Later.
3. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: Later: Fix the tap moved to Later.

### Give a list another action

1. Press F5 (Refresh; Session menu).
2. Press Ctrl+4 (Action key 4).
    You hear: Finish: Done: done.
3. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: Finish: Done: done.

## Add project folders and search every list

Starts with: Open axTask with the folder tasks.

### Find the project folders by their headings

1. Press Ctrl+1 (Next heading level 1).
2. Press Ctrl+2 (Next heading level 2).
3. Press Down twice.

### Mark a project's task done from All tasks

1. Press Down.
2. Press Right.
    You hear: All tasks, 2 items, Buy a tap, in Home.
3. Press Down.
4. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Done: Fix the tap.

### Open a project and mark a task done in it

1. Press Right.
    You hear: tasks in alpha, 1 list, Your lists, heading level 1, 1 list.
2. Press Ctrl+Shift+Down (Next section; Navigation menu).
3. Press Down.
4. Press Home.
5. Press Down.
6. Press Right.
    You hear: Home, 1 item, Fix the tap.
7. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Done: Fix the tap.

### Add a project folder by its path

1. Choose Add a project folder in the Options menu.
2. Type "nowhere".
3. Press Enter.
    You hear: No folder is there.
4. Press Ctrl+A (Select all; Actions menu).
5. Type "tasks".
6. Press Enter.
    You hear: That is your own top folder: its lists show at the top already.
7. Press Ctrl+A (Select all; Actions menu).
8. Type "more".
9. Press Enter.
    You hear: Added Projects in more, looking for lists.

### Search every list

1. Press Ctrl+Shift+F (Find in every list; Navigation menu).
2. Type "zebra".
3. Press Enter.
    You hear: Searching every list.
    You hear: Nothing found for zebra.
4. Press Ctrl+Shift+F (Find in every list; Navigation menu).
5. Press Ctrl+A (Select all; Actions menu).
6. Type "TAP".
7. Press Enter.
    You hear: Found TAP, 3 items, Buy a tap, in tasks / Home.
8. Press Down.
9. Press Tab.
10. Press Shift+Tab.
11. Press Escape.
    You hear: Lists, 1 list, gamma, project, 1 list.

### Remove a project folder

1. Choose the menu item 1. projects.
    You hear: Removed projects. Lists, 1 list.

## Group smart lists and find items by tag

Starts with: Open axTask with the folder tasks.

### Move among the tags by their symbols

1. Press Ctrl+3 (Next heading level 3).
2. Press Down.

### Gather a tag's items from every list

1. Press Right.
    You hear: #garden, 2 items, Call @Sam about #garden, in Home.
2. Press Down.
3. Press Left.
    You hear: Lists, 1 list, #garden, 2.

### Find the smart lists that share a first word

1. Press Ctrl+Shift+2 twice (Previous heading level 2).
2. Press Down twice.

## Close axTask and come back to the list you had

Starts with: Open axTask with the folder tasks.

### Come back to the list you had

1. Type "s".
2. Press Right.
    You hear: Shopping, 2 items, Milk.
3. Press Down.
4. Close the window.
5. Open axTask.

## Find out whether a key arrives and what it does, in an item window

Starts with: Open axTask with the folder tasks.

### Test what a key does

1. Choose Test a key in the Help menu, Diagnostics.
    You hear: Key test. Press any key to hear its name and what it does here. Press Escape to end.
2. Press F9 (Say the status; Window menu).
    You hear: F9: Say the status.

### End the key test

1. Press Escape.
    You hear: Key test ended.

## Find and mend a task whose file is damaged

Starts with: Open axTask with the folder tasks.

### Hear a damaged item in its list

1. Type "Home".
2. Press Right.
    You hear: Home, 1 item, 1 not readable, Fix the tap.
3. Press Down.

### Open a damaged item's file in axJSON

1. Press Enter.
2. Go to the window that opened.
3. Close the window.
4. Go back to the first window.

### Hear how many items a gathering list could not read

1. Press Alt+0 (All tasks; Navigation menu).
    You hear: All tasks, 1 item, 1 not readable, Fix the tap.
2. Press End.
3. Press Enter.
    You hear: 1 item not readable, in Home.

## Rename a list, and change the fields of its items

Starts with: Open axTask with the folder tasks.

### Rename a list

1. Press F2 (Rename; Context menu).
2. Press Ctrl+A (Select all; Actions menu).
3. Type "House".
4. Press Enter.
    You hear: Renamed Home to House.

### Read which fields a list's items have

1. Press Tab.
2. Press End.
3. Press Enter.
4. Press Escape.
5. Press Shift+Tab.

### Take a field out of a list and keep its values

1. Press F5 (Refresh; Session menu).
2. Press Right.
3. Press Tab.
4. Press Down twice.
5. Press Enter.
6. Press Escape.

### Put a field back and find its values again

1. Press Escape.
2. Press F5 (Refresh; Session menu).
3. Press Tab.
4. Press Home.
5. Press Down twice.
6. Press End.

## Set a date in words, and add an item with its list's fields

Starts with: Open axTask with the folder tasks.

### Give a task a date and time in words

1. Press Tab.
2. Press Down twice.
3. Press Enter.
4. Type "tomorrow 14:00".
5. Press Enter.
    You hear: Saved.

### Add an item with its list's fields

1. Press Ctrl+N (New item; Actions menu).
2. Type "Paint the door".
3. Press Enter.

## Make a smart list of your own

Starts with: Open axTask with the folder tasks.

### Make a smart list and see its file open in axJSON

1. Choose New smart list in the Actions menu.
2. Type "Soon".
3. Press Enter.
    You hear: Made the smart list Soon.
4. Go to the window that opened.
5. Close the window.
6. Go back to the first window.

## Approve or decline a report from outside with the approval passphrase

Starts with: Open axTask with the folder lists.

### A wrong passphrase approves nothing

1. Choose Approve this report in the Context menu.
2. Press Tab.
3. Type "not the passphrase at all".
4. Press Enter.
    You hear the sound Edge.
    You hear: That is not the approval passphrase.

### Approve an entry with the passphrase

1. Choose Approve this report in the Context menu.
2. Press Tab.
3. Type "a long test passphrase".
4. Press Enter.
    You hear: Approved: axStart: said nothing on its first launch.

## Convert a list written in axTask's earlier format

Starts with: Open axTask with the folder tasks.

### Convert a list of the earlier format

1. Type "ho".
2. Press Right.
3. Press Escape.
4. Press Enter twice.
    You hear: Converted Home: 2 items. A copy is among the Archived lists.

### Take a conversion back

1. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: Converted Home: 2 items.

### Convert every list of the earlier format at once

1. Press Enter.
2. Press Tab twice.
3. Press Enter.
    You hear: Converted 2 lists: 3 items. A copy is among the Archived lists.

## Give a list its configuration

Starts with: Open axTask with the folder tasks.

### Give a list its configuration

1. Press Left.
2. Press Tab.
3. Press End.
4. Press Shift+Tab.
5. Press Ctrl+J (Edit the list's configuration; Context menu).
    You hear: Written the configuration of Notes.

### Add an item to a list that has no configuration yet

1. Press Left.
2. Type "em".
3. Press Right.
4. Press Ctrl+N (New item; Actions menu).
5. Type "First thing".
6. Press Enter.
    You hear: Added First thing.

## Change an item in its form

Starts with: Open axTask with the folder tasks.

### Open an item's form and move through its fields

1. Press Enter.
    You hear the sound FormOpen.
    You hear: Fields of Fix the tap, form.
2. Press F7 (Read in full; Context menu).
    You hear: The fields of Fix the tap. Tab moves.
    You hear: 1 more field kept: Sprint.
3. Press Tab.

### Change several fields of an item and save them as one step

1. Press Enter.
2. Press Tab.
3. Press Space.
4. Press Tab.
5. Press Ctrl+A (Select all; Actions menu).
6. Type "2099-11-02".
7. Press Tab.
8. Press Down twice.
9. Press Tab.
10. Press Ctrl+A (Select all; Actions menu).
11. Type "Hall".
12. Press Tab.
13. Type "First line".
14. Press Enter.
15. Type "Second line".
16. Press Tab.
17. Type "Washer".
18. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Saved.

### Rename an item in its form

1. Press Enter.
2. Press Tab six times.
3. Type "Washer".
4. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Saved.
5. Press Down.
6. Press Enter.
7. Press Ctrl+A (Select all; Actions menu).
8. Type "Washer 15 mm".
9. Press Enter.
    You hear: Saved.

### Open the form on a field from the detail pane

1. Press Up.
2. Press Tab.
3. Press Down four times.
4. Press Enter.
5. Press Ctrl+A (Select all; Actions menu).
6. Type "Bathroom".
7. Press Enter.
    You hear: Saved.

## Run the actions of a list

Starts with: Open axTask with the folder tasks.

### Set fields with an action's key

1. Press Ctrl+1 (Action key 1).
    You hear: Mark it a bug: Kind: Bug.
2. Press Ctrl+9 (Action key 9).
    You hear: No action on Ctrl+9 in this list.

### Read what a program would do before its first run, and cancel it

1. Press Ctrl+Shift+4 (Action key Shift+4).
2. Press Enter.

### Run a program on an item, and hear how it ends

1. Press Ctrl+Shift+4 (Action key Shift+4).
2. Press Tab three times.
3. Press Enter.
    You hear: Running Find the kind.
    You hear something with "Find the kind: done. Checked" in it.

### Fill in an action's form

1. Choose the menu item Find what I type.
2. Press Enter.
    You hear: Type the word to look for: this is needed.
3. Type "the tap".
4. Press Enter.
5. Press Tab twice.
6. Press Enter.
    You hear: Find what I type: done.

### Stop a running action

1. Choose the menu item Wait.
2. Press Tab twice.
3. Press Enter.
    You hear: Running Wait.

### Put a command into axTerminal's command field

1. Choose the menu item Look in the terminal.
2. Press Enter.
3. Choose the menu item Look in the terminal.
4. Press Tab twice.
5. Press Enter.
    You hear: Look in the terminal is in axTerminal's command field.
6. Go to the window that opened.

## Select several items and act on all of them

Starts with: Open axTask with the folder tasks.

### Select a range as you move, with Shift and an arrow

1. Press Shift+Down.
2. Press Shift+Up.
3. Press End.
4. Press Shift+Space.
    You hear: Selected, 4 selected.

### Give the selection up with Escape, and select every item with Ctrl+A

1. Press Escape.
    You hear: None selected.
2. Press Ctrl+A (Select all; Actions menu).
    You hear: 5 selected.
3. Press Ctrl+Shift+A (Deselect all; Actions menu).
    You hear: None selected.

### Mark several tasks done at once

1. Press Home.
2. Press Space.
3. Press Down.
4. Press Space.
5. Press End.
6. Press Space.
    You hear: Selected, 3 selected.
7. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Done: 2 tasks. 1 was done already.

### Set a field of every selected item with an action of the list

1. Press Ctrl+1 (Action key 1).
    You hear: Priority high: 3 items.
2. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: Priority high: 3 items.

### Move every selected item to another list with an action of the list

1. Press Ctrl+2 (Action key 2).
    You hear: Ctrl+2 in this list now moves to ../Later. Press it again to do it.
2. Press Ctrl+2 (Action key 2).
    You hear: Later: 3 items moved to Later.

### Archive several items at once

1. Press Home.
2. Press Space.
3. Press Down.
4. Press Space.
    You hear: Selected, 2 selected.
5. Press Delete.
    You hear: Archived 2 items.

### Move the selected items to a list chosen in a form

1. Press Space.
2. Press Down.
3. Press Space.
    You hear: Selected, 2 selected.
4. Press Ctrl+M.
    You hear the sound FormOpen.
    You hear: Move 2 items, form.
5. Press Enter.
    You hear: 2 items moved to Later.

### Move an item to a new list

1. Press Ctrl+M.
2. Press End.
3. Press Enter.
    You hear: Type the list's name.
4. Type "Someday".
5. Press Enter.
    You hear: Buy paint moved to Someday.

## Hear what kind of thing opened

Starts with: Open axTask with the folder tasks.

### Hear that a text to read opened

1. Choose Keyboard shortcuts in the Help menu.
    You hear the sound TextOpen.
2. Press Escape.

### Hear that a field to type in opened

1. Press Ctrl+F (Find in the list).
    You hear the sound FieldOpen.
2. Press Escape.

### Hear that a form opened, and its explanation only on demand

1. Press Ctrl+M.
    You hear the sound FormOpen.
    You hear: Move Fix the tap, form.
2. Press F7 (Read in full; Context menu).
    You hear: Now in Home. Up and Down choose the list.
3. Press Escape.

### Turn the entry sounds off and on

1. Choose Entry sounds in the Options menu, Text.
    You hear: Entry sounds, not checked.

## Filter and sort a list of axTask

Starts with: Open axTask with the folder tasks.

### Narrow the lists to those whose name contains a text

1. Choose Filter in the Options menu.
2. Type "shop".
3. Press Enter.
    You hear: filter shop, 1 shown.

### Put a list's items in the order of their names

1. Type "h".
2. Press Right.
3. Choose Name in the Options menu, Sort by.
    You hear: Sorted by name.

### Find an item by a text in its name

1. Press Home.
2. Press Ctrl+F (Find in the list).
3. Type "ta".
4. Press Enter.

## Hear the end of a list that holds one item or none

Starts with: Open axTask with the folder tasks.

### Hear that a list with no item has nowhere to go

1. Press Left, Up.
2. Press Right.
3. Press Up.
    You hear the sound Edge.
4. Press Down.
    You hear the sound Edge.
5. Press Home.
    You hear the sound Edge.
6. Press End.
    You hear the sound Edge.

## Add an item to a list without going into it

Starts with: Open axTask with the folder tasks.

### Add an item to a list from the top level

1. Press Ctrl+N (New item; Actions menu).
2. Type "Paint the door".
3. Press Enter.
    You hear: Added Paint the door to Home.

## Open a folder of lists used lately

Starts with: Open axTask with the folder work. Close the window. Open axTask with the folder tasks.

### Open a folder of lists used lately

1. Press F1 (Command palette; Help menu).
2. Type "work".
    You hear something with "1. work" in it.
    You hear: Session, Recent top folders.
3. Press Enter.
    You hear: Folder work.
4. Press Down.

## Keep the day each item was made

Starts with: Open axTask with the folder tasks.

### Add an item, and its Created field holds the day

1. Press Ctrl+N (New item; Actions menu).
2. Type "Paint the door".
3. Press Enter.
    You hear: Added Paint the door.

### Give a new item its due date and priority in its title

1. Press Left.
2. Press Down.
3. Press Right.
4. Press Ctrl+N (New item; Actions menu).
5. Type "Call the plumber tomorrow !high".
6. Press Enter.
    You hear: Added Call the plumber, due.
    You hear something with "priority High" in it.

## Put a list in your own order

Starts with: Open axTask with the folder tasks.

### Move an item down in its list

1. Press Alt+Down.
    You hear: Moved down: Apples, 2 of 3.

### Move an item to the bottom of its list

1. Press Alt+Page Down.
    You hear: Moved to the bottom: Apples, 3 of 3.

### Put new items at the top of a list

1. Choose New items at the top of this list in the Options menu.
    You hear: New items go to the top of Home.

## Set or clear fields of several items at once

Starts with: Open axTask with the folder tasks.

### Set fields of the selected items

1. Press Space.
2. Press Down.
3. Press Space.
    You hear: Selected, 2 selected.
4. Choose Set fields in the Context menu.
    You hear: Set fields, form.
5. Press Tab.
6. Press Down.
7. Press Tab.
8. Type "Garage".
9. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Fields set: 2 items.

### Clear fields of the selected items

1. Choose Clear fields in the Context menu.
    You hear: Clear fields, form.
2. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Check at least one field to empty.
3. Press End.
4. Press Space.
5. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Fields cleared: 2 items.

## Keep a history of a list's changes and read an item's

Starts with: Open axTask with the folder tasks.

### Turn on the history of a list

1. Choose Keep a history of changes in this list in the Options menu.
    You hear: A history of changes is kept for Home.

### Read what changed in an item

1. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Done: Fix the tap.
2. Press Ctrl+Z (Undo; Actions menu).
    You hear: Undone: Done: Fix the tap.
3. Choose History in the Context menu.
4. Press Escape.

## Review the items whose date has come

Starts with: Open axTask with the folder tasks.

### Hear how many items are due as a list opens

1. Press Right.
    You hear: Home, 5 items, Buy paint, due 31 December 2099. 2 items are due.

### Review the due items one at a time

1. Press Ctrl+D (Review due items; Actions menu).
2. Press Enter.
3. Type "2099-06-01".
4. Press Enter.
    You hear: Oil the hinge, Due: 1 June 2099, Monday.
5. Press Enter.
    You hear: Fix the tap, Priority: High.
    You hear: Review done: 2 due items.

### Put a list's items in the order of their dates

1. Choose Due date in the Options menu, Sort by.
    You hear: Sorted by due date.

## See what stands before a date on the timeline

Starts with: Open axTask with the folder tasks.

### Hear which items are late on the timeline as a list opens

1. Press Right.
    You hear: Home, 5 items, Buy paint, done. 1 item is due, 1 more is late on the timeline.
2. Press Down twice.

### Hear where an item stands with F8

1. Press F8 (Read with details; Context menu).
    You hear: Oil the hinge, due 1 June 2099: estimate 2 hours, 1000000 hours of work before it. Due 1 June 2099, expected.

### Put a list's items in the order of work

1. Choose the menu item Order of work, Options, Sort by.
    You hear: Sorted by order of work.

### Review the due items and those late on the timeline

1. Press Ctrl+D (Review due items; Actions menu).
2. Press F7 (Read in full; Context menu).
    You hear: Late on the timeline: due 2 March 2020, expected.
3. Press Down twice.
4. Press Enter twice.
    You hear: Oil the hinge, Priority: High.
    You hear: Review done: 2 items.

### Change the hours of work a day in the list's details

1. Press Enter.
2. Press Ctrl+A (Select all; Actions menu).
3. Type "6".
4. Press Enter.
    You hear: Hours of work a day, for the timeline.

### Set the days worked in the list's details

1. Press Down.
2. Press Enter.
3. Press Ctrl+A (Select all; Actions menu).
4. Type "sunday, monday".
5. Press Enter.
    You hear: Days worked.

## Make a list of responsibilities with dates and see its timeline

Starts with: Open axTask with the folder tasks.

### Make a simple list

1. Press Ctrl+Shift+N (New list; Actions menu).
2. Type "Work".
3. Press Enter.
    You hear: Made Work.

### Give the list a template in its details

1. Press Tab.
2. Press Down.
3. Press Right.
    You hear: Template Responsibilities with dates: 6 fields, 3 actions.
    You hear: Days worked: Monday, Tuesday, Wednesday, Thursday, Friday. Set the hours of work a day in the list's details to see the expected day.

### Set the hours of work a day in the list's details

1. Press Down twice.
2. Press Enter.
3. Press Ctrl+A (Select all; Actions menu).
4. Type "6".
5. Press Enter.
    You hear: Hours of work a day, for the timeline.

### Add an item with a date to the list

1. Press Right.
2. Press Ctrl+N (New item; Actions menu).
3. Type "Prepare the budget 2099-06-01".
4. Press Enter.
    You hear: Added Prepare the budget, due.

### Give the item its estimate

1. Press Tab.
2. Press Down four times.
3. Press Enter.
4. Type "3".
5. Press Enter.

### Hear the day an item is expected with F8

1. Press Escape.
2. Press F8 (Read with details; Context menu).
    You hear: Prepare the budget, due 1 June 2099: estimate 3 hours, no work before it. Due 1 June 2099, expected.

### Make a list of a kind that ships with axKit

1. Press Ctrl+Shift+T (New list from a template; Actions menu).
2. Type "Clients".
3. Press Tab.
4. Press Ctrl+Enter (Done or not done; Context menu).
    You hear: Made Clients: Responsibilities with dates.
    You hear: Days worked: Monday, Tuesday, Wednesday, Thursday, Friday. Set the hours of work a day in the list's details to see the expected day.

## Add a task from anywhere

### Add a task with the key from any program

1. Open axStart.
2. Press Escape.
3. Open axStart again with --task-key.
4. Go to the window that opened.
    You hear: Add a task, form.
5. Type "Buy stamps".
6. Press Enter.
    You hear: Added to Home.

### Add a task and fill in its details

1. Open axTask with --quick-add.
2. Type "Paint the door".
3. Press Tab.
4. Press Up.
5. Press Alt+D.
    You hear: Added to Home.
6. Press Escape.
    You hear: Added to Home.

## Add a task with the text selected in another program

### Add the selected text as a task

1. Open axTask with --quick-add --selection "Buy stamps".
    You hear: Add a task, form.
2. Press Enter.
    You hear: Added to Home.

## Clear a list's history of changes

Starts with: Open axTask with the folder tasks.

### Clear the history of a list

1. Choose Clear the history of changes in this list in the Options menu.
2. Press Alt+L.
    You hear: The history of changes of Home is cleared.

## Query a list of axTask

Starts with: Open axTask with the folder tasks.

### Query this list is refused where no list is shown

1. Choose Query this list in the Navigation menu.
    You hear: Open a list first: a query runs over the list you are in.

### Query a list by a field's value

1. Press Down.
2. Press Right.
    You hear: Home, 3 items, Buy paint.
3. Choose Query this list in the Navigation menu.

### Count the items a query finds

1. Choose Query this list in the Navigation menu.
2. Press Ctrl+A (Select all; Actions menu).
3. Type "open; count".
4. Press Enter.
    You hear: 2 items match: 2 open and 0 closed.

### Open an item a query found where it lives

1. Choose Query this list in the Navigation menu.
2. Press Ctrl+A (Select all; Actions menu).
3. Type "Priority is High; by Title".
4. Press Enter.
    You hear: Query Priority is High; by Title, 2 items match: 1 open and 1 closed, Fix the tap, open, Priority High.
