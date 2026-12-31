# The four families: what starts something, the functions, the events, the sounds

Written by `tools/families.ps1` from `docs/axKit/families.json`; never by hand. One data structure for the four families of axKit and the links between them, asked by the maintainer on 2026-11-16 so that he and the assistant name the same things by the same short names. It describes what the code does today, read from the code that day; it changes no behaviour. Since 2026-11-17 the kinds of event and the sounds are in code too (AxKit.Core/Events: EventKind, EventSound and the table EventPresenter), held to this file both ways by EventKindTests, and every sound is played by raising its kind at the door (AxKit.Forms/EventDoor; docs/axKit/events.md, section 10). Each of the four lists has the same shape, a family with its members. The keys stay in docs/axKit/key-families.json and the commands in docs/axKit/window-commands.json; this file names them and does not copy them. Where the same kind of event sounds one way in one place and another way elsewhere, the event's note says so: those are the open choices, and a sound is added or changed only when the maintainer has chosen it by ear.

Status: proposed. In numbers: 68 kinds of event, 43 with a sound, 25 without; 43 sounds; 11 families of functions; 13 kinds of start.

## How to read it

Read it as a chain. Something starts (your own hands, the program underneath, an AI, axKit itself, Windows). When it is your hands, a key or a menu runs a function, a command of the window. The function ends in an event, a kind of thing that happened. The event has a sound or none, and words or none. Events that nobody's hands started enter the chain at the event.

Each thing has a short name to say or to search for, written `like this`: an event, a sound, a way of starting.

## 1. What starts something

### Your own hands

What you do yourself, in the window that has the focus or from anywhere in Windows. Only these run a command without anything being asked or said about who ran it.

- `key`: A key of the window. A key of one of the families of keys (docs/axKit/key-groups.md). It runs the command that holds it, or it is the control's own key, as the arrows are.
- `typing`: Typing. Characters typed into a field. Typing is no command: NVDA echoes it and axKit says nothing, except in a text's navigation mode, where a letter is a command or is refused.
- `menu`: A menu item. A command chosen from the menu bar or the Context menu.
- `palette`: The command palette. F1 (or Ctrl+Comma), with nothing typed the keys and every command, words typed to find one, a line chosen with Enter. It runs what the menu item runs, and says a check item's new state since no menu shows it.
- `hotkey`: A key from anywhere in Windows. Ctrl+Shift with Space or a punctuation key, in any program: it brings up axOpen, axClipboard, axHelp or axTemplate's launcher, has axTemplate put a template in, or, on Period and Slash, says what it will soon do.

### The program under an access layer

A program axKit runs and reads for you: Claude Code, a shell, KeePassXC's tool, an MCP server, the media engine, an installer. What it prints, asks and ends with reaches you as events you did not start at that moment.

- `program`: The program underneath. Its output, its questions, its state (working, ready), its end.

### An AI

An AI assistant through axKit Tools, while an app's switches allow it, or AI help. What an AI starts always says so (rule 11): the words name who ran or asks, and anything that acts outside the window asks first.

- `ai-tool`: A call through axKit Tools. An AI assistant runs a command of a window by name, adds a task or opens an app.
- `ai-help`: AI help answering. Claude's answer to Shift+F1 or Ask about this window, which comes up to a minute after you asked.

### axKit itself

What axKit does on its own: something it started for you ends later, a wait runs out, or another axKit window hands something over.

- `job`: Work of axKit's that ends later. A copy, a git command, a download, an install, a report being sent, a workflow run, a search of every list: started by your command, finished in the background.
- `timer`: A wait that ran out. A timer: axPass locking after idle minutes, the repeating chord of background work, a question shown once Claude is idle.
- `other-window`: Another axKit window. A second start that hands its file or text to the window already open, or a hotkey app bringing a window up.

### Windows

The system around axKit. axKit looks at these when its window comes to the front, not all the time.

- `system`: Windows. The clipboard changed, a file or folder changed on disk, the window came to the front or went behind, the computer was locked, the colours changed.

### The automated checks

Only in a test run, on a desktop of its own, never in your windows.

- `script`: A window script. The runner presses the key a command has now, or chooses its menu item (docs/axKit/command-language.md CL-2.1).

## 2. The functions

A function is a command of a window (`docs/axKit/command-language.md`): 2294 in the inventory, of which 347 are a key with no menu item. The menu a command is in is its family; its mark says how far it reaches.

### The marks, and the events a command of each mark ends in

- **read**: It says or shows something and changes nothing.
  - Ends in: `said`, `opened`.
- **open**: It opens a window or a file, or moves within the window.
  - Ends in: `landed`, `landed-on-heading`, `opened`, `nothing-found`, `edge`.
- **change**: It changes the window's own state or the file the window holds.
  - Ends in: `changed`, `done`, `refused`.
- **act**: It reaches outside the window: it deletes, moves, sends, starts a program, writes the clipboard or uses the network. Through axKit Tools you are asked before one runs.
  - Ends in: `done`, `sent`, `asked`, `busy`, `failed`, `cancelled`, `job-finished`, `late-notice`.

### The families, by menu

- `session`, the Session menu: What the window holds as a whole: open, new, save, refresh, restart, hide, exit, and the same place opened in another app.
  - 117 commands in 18 apps: read 8, open 37, change 6, act 66.
- `navigation`, the Navigation menu: Go somewhere in what the window holds: find, the next heading, link or list, go to a line, a bookmark, the next file.
  - 142 commands in 18 apps: read 112, open 30.
- `actions`, the Actions menu: Do something with the whole of what the window holds: undo and redo, run, push and pull, a new item, interrupt.
  - 131 commands in 18 apps: read 11, open 7, change 73, act 40.
- `context`, the Context menu: Do something with the one thing the focus is on: copy, cut, paste, rename, delete, open, information. Shift+F10 and Ctrl+Period open it.
  - 139 commands in 18 apps: read 18, open 23, change 37, act 61.
- `program`, the Claude Code menu: In a window over an outside program, what it has only because of that program, under the program's name: in axChatCloud, Claude Code's restart, permission mode, effort and background work, the folder's trust, and their settings.
  - 23 commands in 1 app: read 1, change 18, act 4.
- `options`, the Options menu: Settings, each said with its new state: text, speech, sounds, announcements, what happens when something is done.
  - 503 commands in 18 apps: read 1, open 82, change 391, act 29.
- `window`, the Window menu: The other windows of axKit: a new window of any app, close all windows, say the status.
  - 36 commands in 18 apps: read 18, act 18.
- `axkit`, the axKit menu: The services of the whole bundle: axKit Tools and what they may do, Claude for AI help, the theme.
  - 555 commands in 18 apps: read 3, open 234, act 318.
- `help`, the Help menu: The command palette with the keys (F1), the keyboard shortcuts as a text, the user guide, sending a report (F4), about, diagnostics and the key test.
  - 301 commands in 18 apps: read 180, open 18, act 103.
- `keys-alone`: Commands that are a key with no menu item, because their meaning depends on where the focus is: Tab between panes, Enter on a row, Right into a list, F3 for find next. axKit Tools never run these.
  - 347 rows of the inventory.
- `control-keys`: Not commands at all: the keys a control handles itself, the arrows in a list or a text and typing in a field. The inventory does not hold them; the families of keys do.

## 3. The events

### What came of your own command

You pressed a key, typed, or chose a command, and this is how it ended. Every command ends in one of these kinds, so nothing you do is ever silent. A command run through axKit Tools gets the same ending, with the words that say who ran it in front.

- `typed`: You typed a character into a field.
  - Started by: `typing`.
  - Heard: no sound.
  - Said: None from axKit: NVDA echoes what you type.
  - In: Every field.
  - Raised: not yet; no place of the code gives its moment this kind.
- `landed`: The key or command moved you, and there is something there.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: no sound.
  - Said: NVDA reads the new place itself, or axKit says it: 'docs, 5 items, plan.md', 'Line 12 of 80', 'Install, heading level 2'.
  - In: Every window.
- `landed-on-heading`: The move landed on a heading of a text or on a section row of a list.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `Heading`.
  - Said: The heading itself, read after the sound.
  - In: Texts with Markdown headings (axDown, axRead), the text of every notice, and the section rows of the item windows (axList, axPass, axMCP, axWorkflow).
  - Note: Not in the conversations of axChatCloud and axTerminal, and not in axJSON.
- `landed-on-favorite`: The move landed on a row that is one of your bookmarks.
  - Started by: `key`, `typing`.
  - Heard: sound `Favorite`.
  - Said: The row itself, read after the sound, with the word bookmark after its type: 'Music, folder, bookmark'.
  - In: axFile's folder list, and its address field's completion.
  - Note: For a move by your own key in the folder list (an arrow, a page key, Home, End or a typed name), for the row you land on when a folder is shown anew, and for a completion of the address field that is a bookmark. Not for a read of the same folder, and not in the list of Ctrl+B, where every line is one. The maintainer's ask of 2026-12-18; the sound chosen by ear on 2026-12-19. Favorites were renamed bookmarks on 2026-12-20; the kind's id and the sound's name stay.
- `landed-on-selected`: The move landed on a row that is selected.
  - Started by: `key`, `typing`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `OnSelected`.
  - Said: The row itself, read after the sound, with the word selected after its words: 'notes.txt, selected'.
  - In: Every list where rows are selected: the item windows (axFile, axList, axPass, axMCP, axWorkflow, axMedia, axProcess, axTemplate's browser).
  - Note: Only for a move onto another row: an arrow, a page key, Home, End, a typed name, a section jump; in axFile also a place chosen in the same folder that lands on a selected entry. Never for a list filled anew, never for Space on the row you are on, never for the move of a Shift key that selects as it moves, whose range has its one sound. On a bookmark that is selected too, this click and then the bookmark's bell. The sound chosen by the maintainer's ear on 2026-12-19; when it plays is a first draft for his ear.
- `taken`: In a text's navigation mode, a letter was taken as a command that has somewhere to go.
  - Started by: `key`.
  - Heard: sound `NavKey`.
  - Said: What the jump lands on, after the sound.
  - In: Every text of several lines that you can type in, while it is in navigation mode.
  - Note: Only for a letter alone. The same jump with Ctrl, from the menu or from the palette has no sound before it.
- `nothing-found`: The command ran and there is nothing of that kind to go to: no next heading, no match, nothing found.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `Nothing` or `Edge`.
  - Said: Often the reason: 'No next heading', 'No commands match x', 'Nothing found for x', 'Not found'. Sometimes none.
  - In: Every window.
  - Note: Not one sound today. Nothing (the low buzz) only for a letter in navigation mode. Edge for a typed name that no entry starts with, for the palette and the hotkey windows with no match, for a section or heading jump in the item windows, and for axList's search of every list. No sound at all, only words, for a Ctrl jump in an editor, for Find ('Not found') and for axFile's filter.
- `edge`: Nothing further that way: the first or last entry of a list, Up on the first row or Down on the last row of a text, the top level, a row that cannot be gone into, the end of the history, a key that selects as it moves at an end of the list.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `Edge`.
  - Said: At the first or last entry of a list, and in the palette, the hotkey windows and axFile's folder field, the entry you are on is said again. None in a list that holds nothing. None at the first or last row of a text, where the screen reader reads the row again. 'Top of the fields', 'A section: Down goes into it'.
  - In: Every list and every text of several lines of every window.
  - Note: Two places give words and no sound for the same thing: axMedia's 'First file' and 'End of queue' on Ctrl+Shift+Left and Right, and axFile's 'Top' on Backspace at This PC, where Left at the same place plays the edge.
- `no-command`: The key has no command where you are.
  - Started by: `key`.
  - Heard: sound `Unassigned` or `Edge`.
  - Said: None, or the reason: 'No action on Ctrl+4 in this list'.
  - In: Navigation mode of a text; the item windows; every window for Ctrl+Enter.
  - Note: Unassigned (the wooden bonk) only for a plain key that would type in navigation mode. Edge for Ctrl+Enter where the window has no main action, for Ctrl+Space where there is no text with modes, for Space on a row that cannot be checked, and for an action key with no action. A key no window knows gets nothing from axKit.
- `refused`: The change you asked for is not allowed here and nothing changed: navigation mode, a read-only text, a locked database, a form with a field still empty. Also a key that answers pressed in the first second of a question or of a notice (every notice but one your own command opened at once), in the first second after you arrived on it, while your answer is still on its way, or, in a notice your own command opened, while the key that opened it is still down: the key was held back and answered nothing (SPEC AX-6.4). In a question's list that is Enter, Escape, Space and everything typed, and a tick of a box by a click; in a notice Enter and Escape, with Shift or without, Ctrl+Enter, Space on a button, a button's letter with Alt and a click on a button. And Enter in the field of a conversation window in the second after the window put you back into it from a question or a notice that held its keys.
  - Started by: `key`, `typing`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `Edge`.
  - Said: Why, every time (2026-12-21): 'Navigation mode: press Ctrl+Space to edit', 'Not a task', 'Select an item first', 'Type the field's title', 'A heading: nothing to select', 'Nothing to select here' where the app has none. A notice's 'Check the box first' and an empty required field's words are always said, whatever the switch. None for a key a question or a notice held back, so that NVDA's reading of the question is not cut off, and none for the repeats of a key held down in navigation mode, whose press said why. Options, Say why a command is refused, turns the words off: the sound alone.
  - In: Every window.
  - Note: Some refusals have words and no sound: 'Read only: there is no edit mode here', axPass's 'Locked: Enter unlocks'. In the list windows every refusal has both, the sound and then the words (2026-12-20). A held key sounds at each press; the repeats of a key held down sound nothing and answer nothing. Whether the sound of a held key stays is the maintainer's to hear (2026-11-27).
- `not-with-source`: The command needs a way of reaching the program underneath that this window is not on, and nothing was sent: in axChatCloud, a slash command Claude Code has only in its interactive mode, typed as a message over the stream.
  - Started by: `typing`, `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: no sound.
  - Said: The command, the item or the key and 'is not yet supported in axKit': '/hooks is not yet supported in axKit'.
  - In: axChatCloud.
  - Note: 2026-11-26 (docs/axChatCloud/stream-mode.md SM-5.7, SM-5.8). Raised as 'said' until then. It has no sound until the maintainer has chosen one by ear.
- `said`: A command that only tells you something said it: the status, the line number, the current folder.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: no sound.
  - Said: The information itself.
  - In: Every window.
  - Note: Since 2026-11-25 every word a window says goes through the door with its kind. A place that does not name its kind yet is counted as this one, whatever it says, until it is given its own.
- `question-read-again`: The question the program asks was read again: you typed a character in its list of answers (any but Space, which ticks an answer), or pressed the key that reads it again.
  - Started by: `typing`, `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `Unassigned`.
  - Said: The whole question, the short instruction after a question Claude asks ('Arrows select, Enter twice submits'), and the answer you are on. Typing never jumps to an answer in that list, not even its number, y or n.
  - In: axChatCloud.
  - Note: The maintainer's word, 2026-11-26: 'every key reads the question and it should also emit a distinct earcon'. On 2026-12-19 he chose by ear the wooden bonk of a key with no command in navigation mode for it, heard beside the edge sound ('bonk noises to interrupt me from thinking i am typing'): it is heard where a key answered nothing, a character typed in the list of a question Claude asks (since 2026-12-20 the list holds the answers alone, and its question's lines are no rows), never at the key that reads the question again on purpose, nor in the list of an AI assistant's request, where the words alone are said.
- `changed`: A setting or a state of the window changed.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: no sound.
  - Said: The new state: 'Word wrap off', 'Text size 14', 'Navigation mode', 'checked'. From the palette, 'Word wrap, checked'.
  - In: Every window.
  - Note: A plain menu toggle says nothing by itself where its own code does not; run through axKit Tools, only 'Claude ran Word wrap' is sure to be said.
- `favorite-added`: Your command made a bookmark of the entry you are on, or of the selected entries.
  - Started by: `key`, `menu`, `palette`.
  - Heard: sound `FavoriteAdded`.
  - Said: 'Added to Bookmarks', 'Added 3 to Bookmarks', after the sound.
  - In: axFile.
  - Note: The maintainer's ask of 2026-12-19, chosen by ear the same day. Never started by axKit Tools: the bookmarks are a setting. Favorites were renamed bookmarks on 2026-12-20; the kind's id and the sound's name stay.
- `favorite-removed`: Your command took the entry you are on, the selected entries or a line of the bookmarks of Ctrl+B out of the bookmarks.
  - Started by: `key`, `menu`, `palette`.
  - Heard: sound `FavoriteRemoved`.
  - Said: 'Removed from Bookmarks', 'Removed 3 from Bookmarks', after the sound.
  - In: axFile.
  - Note: The maintainer's ask of 2026-12-19: 'the inverse of adding'. Never started by axKit Tools: the bookmarks are a setting. Favorites were renamed bookmarks on 2026-12-20; the kind's id and the sound's name stay.
- `row-selected`: Your command selected a row of a list, or several.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `Selected`.
  - Said: 'Selected', 'Selected, 3 selected', '5 selected', after the sound; none for a key that selects as it moves, where the row reached reads 'selected' by itself.
  - In: Every list where rows are selected: the item windows (axFile, axList, axPass, axMCP, axWorkflow, axMedia, axProcess, axTemplate's browser).
  - Note: Once for the whole act, never once a row: Space, Shift+Space, Ctrl+A and each Shift key that selects as it moves. A Shift key whose range crosses where it began, selecting and deselecting at once, is heard as selecting. None where no row's mark changed. The sound chosen by the maintainer's ear on 2026-12-19.
- `row-deselected`: Your command deselected a row of a list, or several, and selected none.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `Deselected`.
  - Said: 'Deselected', 'Deselected, 2 selected', 'None selected', after the sound; none for a key that shrinks a range as it moves.
  - In: Every list where rows are selected: the item windows (axFile, axList, axPass, axMCP, axWorkflow, axMedia, axProcess, axTemplate's browser).
  - Note: Once for the whole act, never once a row: Space on a selected row, Ctrl+Shift+A, Escape while rows are selected, and a Shift key that shrinks a range. None where no row's mark changed. The mirror of row-selected, chosen by the maintainer's ear on 2026-12-19.
- `done`: The command did its work at once.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: no sound.
  - Said: A few words: 'Saved', 'Copied', 'Undone: rename', 'Refreshed: Processes', 'Pasted, 3 lines'.
  - In: Every window.
- `succeeded`: The work of your own command succeeded where no window of axKit shows it: the program you are in shows the result and axKit says nothing in words.
  - Started by: `hotkey`, `script`.
  - Heard: sound `Success`.
  - Said: None: the program you are in shows the text.
  - In: axTemplate (Replace at once, once the template was put in).
  - Note: The maintainer's decision of 2026-12-21: 'when a template is successfully replaced there should be a sound of success'. The sound, swoop and bell, chosen by his ear the same day from five candidates. Enter in the launcher (Put in) plays nothing: he did not ask for it. The sound of success for later uses.
- `sent`: Your message, command or answer went out to the program underneath.
  - Started by: `key`, `menu`.
  - Heard: sound `Sent`.
  - Said: 'Sent', 'Queued', 'Sent, not recorded', 'Sent: 1, Green'. In axChatCloud the words are a setting, one for a message and an answer alike; in axTerminal they are always said.
  - In: axChatCloud and axTerminal.
  - Note: In axChatCloud the sound plays once for each message and once for each answer, with the chimes on; an answer chosen in the list that asks for your own words next, such as Other, plays it with the words, not before. An answer sent by the second of two Enters plays the charged answer's sound in its place (charged-answer-sent).
- `answer-charged`: You pressed Enter in the list of a question that came by itself (Claude's question, a permission, an approval, a program's question, an AI assistant's request): the first Enter answers nothing and charges the answer; the next Enter sends it, however long after, unless another key came between (SPEC AX-6.4). Or you pressed Escape there: the first Escape leaves nothing and charges leaving; the next Escape leaves.
  - Started by: `key`, `script`.
  - Heard: sound `Charged`.
  - Said: 'Enter again answers: 1. Yes', the answer you are on, after the sound; for Escape, 'Escape again leaves: cancels' (or 'answers No' at an AI assistant's request, 'goes back' in a list you opened that an AI's run showed). First drafts for the maintainer's ear.
  - In: Every window with a question in place of its field: axChatCloud, axChatLocal, axTerminal, axCalc, and an AI assistant's request in any of them.
  - Note: The maintainer's decision of 2026-12-20, in place of question rows above the answers: Enter once charges, a second Enter sends, no matter how long the delay; Shift+Enter and Ctrl+Enter answer at once. The sound, rise and hold, chosen by his ear the same day. For Escape his decision of 2026-12-24, 'require double esc to leave an attention alert with the same charging noise': the same sound, and Shift+Escape leaves at once. Not in a list you opened yourself, where one Enter answers and one Escape leaves. A key the hold took, or a repeat of a key held down, charges nothing.
- `charge-lost`: The charged answer or the charged leaving of a question was lost: you pressed another key in its list (an arrow, a letter, a number, Tab, a key of the window; Escape on a charged answer, Enter on a charged leaving), the focus left the list, or the question was shown again or taken away.
  - Started by: `key`, `typing`, `program`, `script`.
  - Heard: sound `ChargeLost`.
  - Said: None: the key's own words follow, or the question's.
  - In: As answer-charged.
  - Note: Heard once for each charge, and never where nothing was charged. Shift, Ctrl and Alt pressed alone keep the charge. Escape on a charged answer, and Enter on a charged leaving, only lose that charge: the next press of the key charges its own. The sound, one fall, chosen by the maintainer's ear on 2026-12-20.
- `charged-answer-sent`: The second Enter sent the charged answer of a question that came by itself.
  - Started by: `key`, `script`.
  - Heard: sound `ChargedSent`.
  - Said: What the answer says, as for any answer: 'Sent: 1, Red'.
  - In: As answer-charged.
  - Note: In place of the sound an answer plays otherwise (sent in axChatCloud). Shift+Enter and Ctrl+Enter, which answer at once, play it as well; a number key keeps what an answer plays. The sound, the sent note then away, chosen by the maintainer's ear on 2026-12-20: 'similar to the message sent noise, but distinctive since it is a charged send'.
- `charged-leave`: The second Escape left the list of a question that came by itself, as one Escape did before: the question cancelled, an AI assistant's request answered No, a list gone back from. Or Shift+Escape left it at once.
  - Started by: `key`, `script`.
  - Heard: sound `ChargedClose`.
  - Said: What leaving says, as before: 'Cancelled', or what the No of a request says.
  - In: As answer-charged.
  - Note: The maintainer's decision of 2026-12-24: 'require double esc to leave an attention alert with the same charging noise and a different closing noise since it is not a send', Shift+Escape the double Escape in one press. Not heard after a refusal (what was asked no longer waits). The sound, three struck notes down, chosen by his ear on 2026-12-24 from three candidates: a closing gesture that falls, unlike charged-answer-sent's note and swoop and charge-lost's swoop.
- `recalled`: An earlier command came back into the field from the history.
  - Started by: `key`.
  - Heard: sound `Recall`.
  - Said: The command, or 'blank'.
  - In: axTerminal.
- `asked`: The command asks before it acts: 'Delete a.txt?', 'Save changes to notes.md?', a consent before the first connection.
  - Started by: `key`, `menu`, `palette`, `script`.
  - Heard: no sound.
  - Said: The question, read as the notice opens; the answers are a list or buttons.
  - In: Every window.
  - Raised: not yet; no place of the code gives its moment this kind.
- `opened`: Something opened at your command: a help text, the palette, a field or a form in the window, another axKit window, an outside program.
  - Started by: `key`, `menu`, `palette`, `hotkey`, `ai-tool`, `script`.
  - Heard: no sound.
  - Said: NVDA reads what opened. 'Started Notepad', 'Opening x' for an outside program.
  - In: Every window.
  - Note: The focus arriving in a list, a text, a field or a form has a kind of its own since 2026-11-22, raised by the component itself: form-entered, list-entered, field-entered, text-entered. This kind is what is left: another window, an outside program.
  - Raised: not yet; no place of the code gives its moment this kind.
- `form-entered`: The focus entered a form from outside it: several things asked for one action, Tab between them (SPEC AX-7.11). Once for the form; moving between its controls is silent.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `FormOpen`.
  - Said: After NVDA has read the first control: the title and the one word, 'Move 2 items, form'. The explanation is not said: F7 reads it. Two forms say their text after the word, since it is what will happen and not how a form is used: the report, and an action of an axList list.
  - In: Every window with a form: the report (F4), axList's item form, Move to section, Move to a list and an action's form, axMCP's Add server, axTerminal's Add a shell, the item windows' New field, axChatCloud's New session.
- `list-entered`: The focus entered a list from outside it: one opened, Tab or F6 came to it, a notice closed over it, the window started on it (SPEC AX-7.11). Moving inside it is silent.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `ListOpen`.
  - Said: NVDA reads the list and its line.
  - In: Every list of every window, and the answers in the field's place.
- `field-entered`: The focus entered a field to type in from outside it: a message field, a document, a name asked for, Find, the command palette, a rename in place (SPEC AX-7.11).
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `FieldOpen`.
  - Said: NVDA reads the field.
  - In: Every field of every window.
- `text-entered`: The focus entered a text to read from outside it: a conversation, a help text, a question's words with its buttons, an answer, a file shown read-only (SPEC AX-7.11).
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `TextOpen`.
  - Said: NVDA reads the text.
  - In: Every read-only text of every window.
  - Note: When the same command just played another sound (a notice that opened by itself, a refusal, a program's question), that sound stands alone and the entry is silent. So for all four kinds.
- `busy`: The command started work that takes time.
  - Started by: `key`, `menu`, `palette`, `script`.
  - Heard: no sound.
  - Said: 'Unlocking x', 'Calling x', 'Searching every list', then after a second 'x, please wait'. Pressed again: 'Working'.
  - In: axFile, axPass, axMCP, axList, axWorkflow, AI help, the updater.
  - Note: No sound for a start or an end outside axChatCloud; the end is the event job-finished.
- `failed`: The command could not do it.
  - Started by: `key`, `menu`, `palette`, `ai-tool`, `script`.
  - Heard: sound `Notice`.
  - Said: One line is spoken with no sound: 'Failed: the reason'. Several lines, or an error with a title, open a notice, and that notice plays the notice sound; your word, 'Attention', comes before its title only when the notice does not answer your own key.
  - In: Every window.
  - Note: The error notice chimes even though your own command caused it, because every error notice is marked as coming by itself. A program that an action of an axList list ran and that failed, or could not be started, plays the same sound with its one line, 'Miss failed, exit code 1', since it ends some time after the key; its output then opens as a plain notice. So does a reply of axChatLocal's that fails, 'Failed: the server's words', which ends some time after the message was sent.
- `cancelled`: You said no, pressed Escape, or the thing was called off.
  - Started by: `key`, `menu`.
  - Heard: no sound.
  - Said: 'Cancelled', 'Delete not run', 'Not started'.
  - In: Every window.
- `automation-soon`: Ctrl+Shift+Slash was pressed in any program: the key of running an automation from anywhere, whose work is not built yet.
  - Started by: `hotkey`.
  - Heard: sound `AutomationSoon`.
  - Said: None: the recorded voice is the whole of it, since NVDA does not speak a program that is not in front.
  - In: axOpen, which holds the key.
  - Note: The sound is the recording the maintainer asked for on 2026-12-20, a voice of Windows saying 'This will soon run an automation'; nothing shows, nothing takes the focus, nothing starts. It goes when automations run from a key.

### Something arrived

Something came in that you did not ask for at that moment: a line from the program underneath, a file changed by another program, a copy on the clipboard. Mostly there is nothing to do.

- `line`: A line of output arrived from the program.
  - Started by: `program`.
  - Heard: sound `Click`.
  - Said: None with the sound; the line may be spoken after it (reply-spoken).
  - In: axChatCloud and axTerminal.
- `tool-call`: Claude called a tool.
  - Started by: `program`.
  - Heard: sound `Tool`.
  - Said: The tool call's row, when Speak tool calls is on.
  - In: axChatCloud.
- `reply-spoken`: Lines of a reply or of a command's output became final and are spoken.
  - Started by: `program`.
  - Heard: no sound.
  - Said: The lines, joined into one announcement that does not interrupt.
  - In: axChatCloud (Speak replies) and axTerminal (Speak output).
- `reply-while-typing`: A piece of Claude's reply arrived while you were typing a message: the message field shows, has the focus in the window in front and holds text. A piece is one stop of the C key, a claude: line, so a long turn with tool calls between its texts rings several times; thinking, a tool call, a question, a notice and a conversation read back in ring nothing.
  - Started by: `program`.
  - Heard: sound `ReplyBells`.
  - Said: None of its own: what is spoken of the reply is unchanged, and every key you type cuts it, which is why the bells are there.
  - In: axChatCloud.
  - Note: The maintainer's decision of 2026-12-21: 'as i type i can hear that something has arrived that i should go listen to when i am done with my typing', once for each piece of the reply. One more sound at that moment, queued behind the Responding chime, never in its place. Off with the chimes.
- `program-said`: The program announced something of its own: Claude's bracketed rows such as accept edits on, its detailed view on or off, the conversation cleared; a full-screen program's selected entry or button in focus, when it moved.
  - Started by: `program`.
  - Heard: no sound.
  - Said: The row, or 'Conversation cleared', 'Claude's detailed view is on'; in axTerminal's screen view the marked entry, 'New File, Ctrl+N'.
  - In: axChatCloud, axTerminal.
- `status-changed`: The status bar or the title followed the program: working, waiting for your answer, 2 messages waiting, the mode line, the shell's folder.
  - Started by: `program`, `timer`.
  - Heard: no sound.
  - Said: None. F8 says the status when you ask.
  - In: Every window with a status bar.
  - Raised: not yet; no place of the code gives its moment this kind.
- `clipboard-entry`: Something was copied in any program while axClipboard keeps the history.
  - Started by: `system`.
  - Heard: no sound.
  - Said: None; the list is refilled with your place kept.
  - In: axClipboard.
  - Raised: not yet; no place of the code gives its moment this kind.
- `changed-on-disk`: Another program changed the file or the folder the window shows. axKit looks when the window comes to the front.
  - Started by: `system`.
  - Heard: no sound.
  - Said: 'Reloaded, notes.md changed on disk', or 'notes.md changed on disk; Save will ask'. axFile refills silently.
  - In: axDown, axJSON, axRead, axFile; the item windows find it at a save.
  - Raised: not yet; no place of the code gives its moment this kind.
- `handed-over`: Another axKit window handed something to this one: a file to open, files to play, text for the message.
  - Started by: `other-window`.
  - Heard: no sound.
  - Said: 'Playing song.mp3', 'Text added to your message from another window, not sent', or NVDA reads the file that opened.
  - In: axRead, axMedia, axChatCloud, the hotkey apps.
  - Raised: not yet; no place of the code gives its moment this kind.

### Where the program stands

The steps of a turn with the program underneath: it is ready, it began to answer, it is working, it is done, it ended. Rising opens, falling closes.

- `ready`: The program is ready for your first message or command of this run.
  - Started by: `program`.
  - Heard: sound `Ready`.
  - Said: 'Ready'.
  - In: axChatCloud and axTerminal.
- `responding`: Claude began its reply.
  - Started by: `program`.
  - Heard: sound `Responding`.
  - Said: 'Responding'; 'Responding to background work' in a turn Claude Code began by itself.
  - In: axChatCloud.
  - Note: axTerminal has no such moment.
- `working`: The program is working: Claude on a turn, a command running in the shell.
  - Started by: `program`.
  - Heard: sound `Music`.
  - Said: None; the status bar says working, in axChatCloud 'working on background work' in a turn Claude Code began by itself.
  - In: axChatCloud and axTerminal.
- `turn-self-started`: The program began a turn by itself: work in the background ended and Claude Code took it up, with no message of yours.
  - Started by: `program`.
  - Heard: no sound.
  - Said: 'Claude goes on by itself'.
  - In: axChatCloud.
  - Note: Words only, by a switch of Claude Code, Announcements; the working music has started just before them.
  - Raised: not yet; no place of the code gives its moment this kind.
- `turn-done`: The turn is over: Claude finished, a shell command finished, a program that an action of an axList list ran ended without an error, the last file of axMedia's queue ended.
  - Started by: `program`.
  - Heard: sound `Done`.
  - Said: 'Done'; in axChatCloud 'Done with background work' at the end of a turn Claude Code began by itself; in axTerminal also 'Failed' or 'Failed, exit code 2'; in axMedia 'End of queue'; in axList the action's name and 'done'.
  - In: axChatCloud, axTerminal, axMedia, axList.
  - Note: A shell command that failed plays the same sound as one that worked. axMedia's sound has no switch. The call in MainForm.PutAway.cs, for a turn ending while axChatCloud is put away, is switched off in code.
- `next-track`: The next file of the queue started playing.
  - Started by: `program`.
  - Heard: no sound.
  - Said: 'Playing song.mp3', when Say each file as it starts is on.
  - In: axMedia.
  - Raised: not yet; no place of the code gives its moment this kind.
- `program-ended`: The program underneath ended or crashed.
  - Started by: `program`.
  - Heard: no sound.
  - Said: 'Claude stopped', 'The shell ended', 'server stopped (exit code 1)'.
  - In: axChatCloud, axTerminal, axMCP.
  - Note: No sound today, although it ends everything the turn sounds announce.

### Something asks you

Something wants an answer or your attention, and you did not start it at that moment. What asks to run code is the loudest of all.

- `program-asks`: The program asks a question or a permission.
  - Started by: `program`.
  - Heard: sound `Notice` or `Question`.
  - Said: The question and the answer you are on, or 'Claude asks', or in axTerminal 'Asks: the row'; in axChatCloud, just before every question that arrives by itself and takes the focus, your word alone, 'Attention' (Options, Word said before a question), and then the question, whose name says its kind, never before one you bring up with your own key; ending 'about background work' in a turn Claude Code began by itself. The words cut off what NVDA reads where the question does, and come after it otherwise.
  - In: axChatCloud and axTerminal.
  - Note: Two sounds for one thing. Notice (the trill) when axChatCloud shows the question as a list in the window. Question (two notes) when it cannot be shown as a list, and for axTerminal's guess that a program asks.
- `question-closed`: The program took its question back by itself.
  - Started by: `program`.
  - Heard: no sound.
  - Said: 'Question closed'.
  - In: axChatCloud.
  - Raised: not yet; no place of the code gives its moment this kind.
- `ai-asks-to-run`: An AI assistant asks to run a command of this window that acts outside the window.
  - Started by: `ai-tool`.
  - Heard: sound `Offer`.
  - Said: Your word, 'Attention', then the list 'Automation request: it acts outside this window. Claude asks to run this window's command Delete on a.txt', with the caution; it starts on Explain, and in a notice No is the default.
  - In: Every window but axPass, axClipboard and axChatLocal.
  - Note: Five falling swoops, the one class that glides.
- `notice-by-itself`: A notice opened that no command of yours asked for: an update was found at start, the settings could not be read or saved, a hotkey is taken, a program is missing, the folder is gone, a repository wants to be trusted, the window met an unexpected error.
  - Started by: `job`, `timer`, `system`, `program`, `other-window`.
  - Heard: sound `Notice`.
  - Said: Your word, 'Attention' (Options, Word said before a question), just before the focus reaches the notice, then the notice's title and its own text; the same before an AI assistant's request to open an app, 'Open axList?'. Enter, Escape and the other keys that answer it are held for a second after it shows, and again for a second after you come back to it, so that a key already on its way answers nothing.
  - In: Every window.
  - Note: The sound can be switched off only in axChatCloud and axTerminal (with their chimes). In those two windows the settings notes are a line of the conversation and make no sound.
- `late-notice`: A notice that comes some time after your command, when its work is finished: 'Claude says', 'x is installed', 'Result of x', 'Report not sent', the unlock question after axPass locked itself.
  - Started by: `job`, `ai-help`, `timer`, `system`.
  - Heard: no sound.
  - Said: The notice's own text.
  - In: Every window.
  - Note: No sound, although you may have moved on to something else: these notices are not marked as coming by themselves.
  - Raised: not yet; no place of the code gives its moment this kind.
- `called-from-behind`: The program is done or asks while its window is not in front.
  - Started by: `program`.
  - Heard: sound `Alert`.
  - Said: Those of the event behind it; the taskbar button flashes.
  - In: axChatCloud and axTerminal.
  - Note: Off at first. When on, it takes the place of the done and question sounds, and plays even with the chimes off.

### Work that goes on behind

Work that runs while you do something else, and what is done on your behalf without your hands.

- `background-started`: Claude started work in the background: an agent, a shell, a workflow.
  - Started by: `program`.
  - Heard: sound `BackgroundStart`.
  - Said: 'In the background: general-purpose started: the description', or 'In the background: 1 shell started', when Say background work is on.
  - In: axChatCloud.
- `background-running`: Work is still running in the background.
  - Started by: `timer`.
  - Heard: sound `BackgroundChord`.
  - Said: None; the status bar counts what runs.
  - In: axChatCloud.
- `background-finished`: Work in the background finished.
  - Started by: `program`.
  - Heard: sound `BackgroundFinish`.
  - Said: 'In the background: the description finished', or 'In the background: 1 shell finished', when Say background work is on.
  - In: axChatCloud.
- `job-finished`: Work of axKit's own that you started a while ago ended: a copy, a push, an install, a report sent, a server started, a workflow run, a picture's text read.
  - Started by: `job`, `program`.
  - Heard: no sound.
  - Said: The result: 'Pasted 3 items', 'Pushed', 'Git is installed', 'Sent, report 12', 'Text read: 40'. A failure is 'Failed: the reason' or an error notice.
  - In: axFile, axPass, axMCP, axWorkflow, axRead, the updater, the report sender.
  - Note: No sound for the end of any work outside axChatCloud.
  - Raised: not yet; no place of the code gives its moment this kind.
- `ai-ran`: An AI assistant ran a command of this window or added a task.
  - Started by: `ai-tool`.
  - Heard: sound `Notice`.
  - Said: 'Claude ran Word wrap', joined to what the command itself says; 'Claude added Buy milk to Home'.
  - In: Every window but axPass, axClipboard and axChatLocal.
  - Note: The sound and a flash of the taskbar only when the window is not in front, once for a burst, since NVDA does not speak for a window behind. This is the one use of the notice sound that no switch turns off.
- `locked-itself`: axPass locked the database: the idle minutes ran out, or Windows was locked.
  - Started by: `timer`, `system`.
  - Heard: no sound.
  - Said: 'Locked', then the unlock question.
  - In: axPass.
  - Raised: not yet; no place of the code gives its moment this kind.
- `upkeep`: axKit did something small for you without a word: a list refilled, the theme repainted, a copied password cleared from the clipboard after 30 seconds, an entry's details read.
  - Started by: `timer`, `system`, `job`.
  - Heard: no sound.
  - Said: None, on purpose.
  - In: Every window.
  - Raised: never, on purpose.

### The window itself

A window opening, coming back, or changing how its keys work.

- `window-opened`: A window opened, or a hotkey or a second start brought it up from out of sight. Heard as early as the opening is known: a start plays it before its window is made, a hotkey or a hand-over before anything else of the showing. A start that shows nothing (at sign-in, hidden, or handing its file to the window already open) plays nothing; a window that only gets the focus back plays nothing.
  - Started by: `key`, `menu`, `hotkey`, `ai-tool`, `other-window`.
  - Heard: sound `WindowMark` or `EditorVoice` or `ConversationVoice` or `NavigatorVoice` or `HotkeyVoice` or `AppFigure`.
  - Said: NVDA reads the title and the focus; what the window had to say before it was in front follows as one sentence.
  - In: Every window.
  - Note: One sound of parts, chosen by the window's app and type (EventDoor.WindowOpened with both; AX-7.11a): the mark, 40 ms of silence, then the app's own figure, which is the voice of its type with the app's own notes; the voice of the type alone for a window whose app has no figure; the mark alone for a window of none of the types. Every app's window has its figure today (AxKit.Core/Audio/WindowSounds.Figures). Off with Options, Text, Sound on opening a window.
- `brought-up`: A hotkey brought axChatCloud's window back while the message field still held unsent text.
  - Started by: `hotkey`, `other-window`.
  - Heard: sound `Recall`.
  - Said: 'Unsent message in the field'.
  - In: axChatCloud.
  - Note: The recall sound has a second meaning here; its first is a command come back from the history.
- `start-note`: The window had something to tell at its start: a remembered folder on the network was not opened, no project folder is chosen.
  - Started by: `job`.
  - Heard: no sound.
  - Said: The note, said when the window comes to the front, or a line of the conversation in axChatCloud and axTerminal.
  - In: Every window.
  - Raised: not yet; no place of the code gives its moment this kind.

## 4. The sounds

### Ticks: something arrived, nothing to do

Tiny and struck, over within a few hundredths of a second, never a held note. Ticks never wait behind each other.

- `Click`: A typewriter strike: a burst of noise over a 1500 Hz tone, 10 ms.
  - Chosen: The sound of 1.3.0, which the maintainer likes; softer ones tried in 2.4.0 went unheard under speech.
  - Switch: Options, Sounds, Ticks for new lines, in axChatCloud and axTerminal.
  - The sound of: `line`.
  - Played from 2 files: AxChatCloud/MainForm.Model.cs, AxTerminal/TerminalForm.Model.cs.
- `Tool`: A tiny mouth pop, 30 ms, a round tone falling from 700 towards 300 Hz.
  - Chosen: By ear, 2026-11-15, the first of three pops.
  - Switch: Options, Sounds, Ticks for new lines and tool calls, in axChatCloud.
  - The sound of: `tool-call`.
  - Played from 1 file: AxChatCloud/MainForm.Model.cs.

### Moves: where your own key took you

Very short, right after your key and over before NVDA speaks. Each says how the move ended, or what your key did to a bookmark or to the selection.

- `Edge`: A4 falling to A3, loud, about an eighth of a second.
  - Chosen: Asked 2026-10-22; made louder and given its upper note on 2026-10-23 after it was lost under speech. Not chosen from candidates.
  - Switch: None: it always plays.
  - The sound of: `nothing-found`, `edge`, `no-command`, `refused`.
  - Played from 30 files: AxCalc/CalcForm.cs, AxChatLocal/ChatForm.Server.cs, AxFile/FileForm.Browse.cs, AxFile/FileForm.Completion.cs, AxHelp/HelpForm.cs, AxKit.Forms/AnswerKeys.cs, AxKit.Forms/AxKitForm.cs, AxKit.Forms/AxKitForm.Modes.cs, AxKit.Forms/AxKitForm.Notices.cs, AxKit.Forms/AxKitList.cs, AxKit.Forms/AxKitTextBox.cs, AxKit.Forms/EditKeys.cs, AxKit.Forms/FormControls.cs, AxKit.Forms/ItemForm.cs, AxKit.Forms/ItemForm.Fields.cs, AxKit.Forms/ItemForm.Order.cs, AxKit.Forms/ListEdge.cs, AxKit.Forms/ListSelection.cs, AxKit.Forms/OverlayPanel.cs, AxKit.Forms/TextEditorForm.cs, AxKit.Forms/TextEditorForm.Viewer.cs, AxKit.Forms/TranscriptView.cs, AxList/TaskForm.Actions.cs, AxList/TaskForm.Commands.cs, AxList/TaskForm.cs, AxList/TaskForm.Due.cs, AxList/TaskForm.Projects.cs, AxList/TaskForm.Query.cs, AxTemplate/LauncherForm.cs, AxTerminal/TerminalForm.Input.cs.
- `Heading`: G4 leaping an octave to G5, 85 ms.
  - Chosen: Asked 2026-11-11. Not chosen from candidates.
  - Switch: Options, Text, Sound on headings, in every window.
  - The sound of: `landed-on-heading`.
  - Played from 1 file: AxKit.Forms/AxKitForm.Theme.cs.
- `Favorite`: One bright bell, C7, 160 ms.
  - Chosen: By ear, 2026-12-19, from a second round of five played between spoken rows, after the first five were not 'cheery and bright' enough.
  - Switch: None: it always plays.
  - The sound of: `landed-on-favorite`.
  - Played from 3 files: AxFile/FileForm.Browse.cs, AxFile/FileForm.Completion.cs, AxFile/FileForm.cs.
- `FavoriteAdded`: Two bright bells going up, G6 to C7, ending on the bell of a bookmark's row, 180 ms.
  - Chosen: By ear, 2026-12-19, from four pairs: what arrives rises.
  - Switch: None: it always plays.
  - The sound of: `favorite-added`.
  - Played from 1 file: AxFile/FileForm.Bookmarks.cs.
- `FavoriteRemoved`: The same two bells going down, C7 to G6, 180 ms.
  - Chosen: By ear, 2026-12-19, with its pair: what leaves falls.
  - Switch: None: it always plays.
  - The sound of: `favorite-removed`.
  - Played from 1 file: AxFile/FileForm.Bookmarks.cs.
- `Selected`: Two struck clicks going up, 900 then 1500 Hz, 22 ms each, loud, a little noise in each strike, as the line tick is made.
  - Chosen: By ear, 2026-12-19; a pop going up, a knock and notes going up were heard and passed over. Made twice as loud and each click longer by ear on 2026-12-20, since the voice swallowed the first ones.
  - Switch: None: it always plays.
  - The sound of: `row-selected`.
  - Played from 1 file: AxKit.Forms/ListSelection.cs.
- `Deselected`: The same two clicks going down, 1500 then 900 Hz.
  - Chosen: By ear, 2026-12-19, the mirror of selecting; nothing else was asked for.
  - Switch: None: it always plays.
  - The sound of: `row-deselected`.
  - Played from 1 file: AxKit.Forms/ListSelection.cs.
- `OnSelected`: One struck click, 1200 Hz, 22 ms, a little softer than the two.
  - Chosen: By ear, 2026-12-19; a small pop, a soft knock and one note were heard and passed over. Made twice as loud and longer with the two, 2026-12-20.
  - Switch: None: it always plays.
  - The sound of: `landed-on-selected`.
  - Played from 2 files: AxFile/FileForm.Browse.cs, AxKit.Forms/ItemForm.cs.
- `NavKey`: A high glassy tick: a pure 3800 Hz, 6 ms.
  - Chosen: By ear, 2026-11-16, from five ticks; the first click was too like the line tick.
  - Switch: None: it always plays.
  - The sound of: `taken`.
  - Played from 1 file: AxKit.Forms/AxKitForm.Modes.cs.
- `Nothing`: A low buzz: 150 Hz with its third and fifth harmonics, 110 ms.
  - Chosen: By ear, 2026-11-16, from four flat tones.
  - Switch: None: it always plays.
  - The sound of: `nothing-found`.
  - Played from 1 file: AxKit.Forms/AxKitForm.Modes.cs.
- `Unassigned`: A wooden bonk, 70 ms, falling from 420 towards 260 Hz with a wood block's overtone.
  - Chosen: By ear, 2026-11-16, from four bonks, after four kinds of blip were turned down.
  - Switch: None: it always plays.
  - The sound of: `no-command`, `question-read-again`.
  - Played from 4 files: AxChatCloud/MainForm.Area.cs, AxKit.Forms/AxKitForm.Modes.cs, AxKit.Forms/FormControls.cs, AxKit.Forms/ItemForm.cs.
- `Recall`: E5 rising a fourth to A5, 85 ms.
  - Chosen: Asked 2026-10-23. Not chosen from candidates.
  - Switch: None: it always plays.
  - The sound of: `recalled`, `brought-up`.
  - Played from 2 files: AxChatCloud/MainForm.PutAway.cs, AxTerminal/TerminalForm.Input.cs.

### Openings: a way of working starts

Bell pings, the voice of these four (the two reply bells and the bell that ends a success sound are bells too). Every one begins with the same mark, three quick beeps running up, which says the way you work has changed; then it goes down as its kind. An extended tone is text, discrete beeps are items, and a form has both.

- `FormOpen`: The mark, then beep, beep, tone, and the same lower: D6 twice and a held D5, A5 twice and a held A4. 0.7 s, the most complex, as a form is.
  - Chosen: By ear, 2026-11-22: 'Mark 4 with the descending kinds' and 'Form B', after three sets and a second round in one voice.
  - Switch: Options, Text, Entry sounds, in every window.
  - The sound of: `form-entered`.
  - Played from 1 file: AxKit.Forms/AxKitForm.Theme.cs.
- `ListOpen`: The mark, then four quick beeps in a line going down by steps: A5, F sharp 5, E5, D5. 0.4 s.
  - Chosen: By ear, 2026-11-22, with the others of its family.
  - Switch: Options, Text, Entry sounds, in every window.
  - The sound of: `list-entered`.
  - Played from 1 file: AxKit.Forms/AxKitForm.Theme.cs.
- `FieldOpen`: The mark, then one extended tone, A4: the simplest. 0.44 s.
  - Chosen: By ear, 2026-11-22, with the others of its family.
  - Switch: Options, Text, Entry sounds, in every window.
  - The sound of: `field-entered`.
  - Played from 1 file: AxKit.Forms/AxKitForm.Theme.cs.
- `TextOpen`: The mark, then one extended tone an octave lower, A3, a little softer. 0.44 s.
  - Chosen: By ear, 2026-11-22, with the others of its family.
  - Switch: Options, Text, Entry sounds, in every window.
  - The sound of: `text-entered`.
  - Played from 1 file: AxKit.Forms/AxKitForm.Theme.cs.

### Turns: where the conversation stands

One to three smooth notes at an even pace. Rising opens, falling closes. Beside the sent swoop, the three swoops of an answer charged by Enter: up as it charges, down as it is lost, a low note and away as it goes. Beside the replying chime, two small bells for each piece of Claude's reply that arrives while you type, since your keys cut its words.

- `Ready`: One high note, C6.
  - Chosen: From the first versions. Not chosen from candidates.
  - Switch: Options, Sounds, Chimes, in axChatCloud and axTerminal.
  - The sound of: `ready`.
  - Played from 3 files: AxChatCloud/MainForm.Model.cs, AxChatLocal/ChatForm.cs, AxTerminal/TerminalForm.Model.cs.
- `Sent`: A quick swoop downward from 1400 to 300 Hz in 120 ms.
  - Chosen: By ear, 2026-12-21, from eight falling candidates played with their names: 'fall alone'. Until then one low note, A4, from the first versions.
  - Switch: Options, Sounds, Chimes, in axChatCloud and axTerminal.
  - The sound of: `sent`.
  - Played from 4 files: AxChatCloud/MainForm.Area.cs, AxChatCloud/MainForm.Input.cs, AxChatLocal/ChatForm.cs, AxTerminal/TerminalForm.Input.cs.
- `Charged`: A swoop up from 300 to 1000 Hz in 200 ms, then 1000 Hz held 120 ms.
  - Chosen: By ear, 2026-12-20, from candidates played with their names: 'rise and hold', after his ask for 'a cool charging phaser noise for the first enter press on the questions'.
  - Switch: None: it always plays.
  - The sound of: `answer-charged`.
  - Played from 1 file: AxKit.Forms/ControlArea.cs.
- `ChargeLost`: A swoop down from 1000 to 300 Hz in 200 ms.
  - Chosen: By ear, 2026-12-20, with its pair: 'one fall', 'a discharge noise when another key is pressed'.
  - Switch: None: it always plays.
  - The sound of: `charge-lost`.
  - Played from 1 file: AxKit.Forms/ControlArea.cs.
- `ChargedSent`: The low note the sent sound had until 2026-12-21, A4 for 80 ms, then a swoop away from 1400 to 300 Hz in 160 ms.
  - Chosen: By ear, 2026-12-20: 'the sent note then away', 'similar to the message sent noise, but distinctive since it is a charged send'.
  - Switch: None: it always plays.
  - The sound of: `charged-answer-sent`.
  - Played from 1 file: AxKit.Forms/ControlArea.cs.
- `ChargedClose`: Three short struck notes falling, G5, D5, G4, 60 ms each.
  - Chosen: By ear, 2026-12-24, from three candidates: 'close, three struck notes down', 'like a mallet closing a lid', for 'a different closing noise since it is not a send'.
  - Switch: None: it always plays.
  - The sound of: `charged-leave`.
  - Played from 1 file: AxKit.Forms/ControlArea.cs.
- `Responding`: C5, E5, up to a held G5.
  - Chosen: From the first versions. Not chosen from candidates.
  - Switch: Options, Sounds, Chimes, in axChatCloud.
  - The sound of: `responding`.
  - Played from 2 files: AxChatCloud/MainForm.cs, AxChatLocal/ChatForm.cs.
- `ReplyBells`: Two small bells, C6 then G6, the second ringing out.
  - Chosen: By ear, 2026-12-21, from six candidates played with their names: 'i liked the first one you played', 'two soft bells rising'.
  - Switch: Options, Sounds, Chimes, in axChatCloud: the bells follow the chimes, though the item's words do not name them.
  - The sound of: `reply-while-typing`.
  - Played from 1 file: AxChatCloud/MainForm.cs.
- `Done`: G5, E5, down to a held C5.
  - Chosen: From the first versions. Not chosen from candidates.
  - Switch: Options, Sounds, Chimes, in axChatCloud and axTerminal. No switch in axMedia.
  - The sound of: `turn-done`.
  - Played from 4 files: AxChatCloud/MainForm.PutAway.cs, AxKit.Forms/ConversationForm.Signals.cs, AxList/TaskForm.Actions.cs, AxMedia/MediaForm.Player.cs.
- `Success`: A short swoop down from 1200 to 600 Hz in 80 ms, then a small high bell, G6, ringing out for 150 ms.
  - Chosen: By ear, 2026-12-21, from five candidates played with their names: 'swoop and bell'.
  - Switch: None: it always plays.
  - The sound of: `succeeded`.
  - Played from 1 file: AxTemplate/LauncherForm.cs.

### Asks: something wants an answer

Short figures on one or two notes.

- `Question`: The same note twice, E5.
  - Chosen: From the first versions. Not chosen from candidates.
  - Switch: Options, Sounds, Chimes, in axChatCloud and axTerminal.
  - The sound of: `program-asks`.
  - Played from 1 file: AxKit.Forms/ConversationForm.Signals.cs.
- `Notice`: A quick trill, C6 and E6 twice.
  - Chosen: Not chosen from candidates.
  - Switch: Options, Sounds, Chimes, in axChatCloud and axTerminal. No switch in the other windows.
  - The sound of: `failed`, `program-asks`, `notice-by-itself`, `ai-ran`.
  - Played from 9 files: AxChatLocal/ChatForm.cs, AxChatLocal/ChatForm.Kept.cs, AxChatLocal/ChatForm.Server.cs, AxHelp/HelpForm.cs, AxKit.Forms/AiHelpFlow.cs, AxKit.Forms/AxKitForm.Mcp.cs, AxKit.Forms/AxKitForm.Notices.cs, AxList/TaskForm.Actions.cs, AxOpen/StartForm.cs.

### Code: something asks to run or to act beyond the window

An alarm and not a chime, the loudest class, and the one of five swoops in a row (single swoops glide in the turns too: sent, charged, lost, success). Decide with care.

- `Offer`: Five swoops falling from 2400 to 900 Hz, 400 ms in all.
  - Chosen: By ear, 2026-11-13, played one by one.
  - Switch: Options, Sounds, Chimes, in axChatCloud and axTerminal. No switch in the other windows; the words are said either way.
  - The sound of: `ai-asks-to-run`.
  - Played from 1 file: AxKit.Forms/AxKitForm.Notices.cs.

### The call from another window

Long and loud, the only sound longer than half a second: go to that window.

- `Alert`: G5, C6 up to a held E6, and once more.
  - Chosen: Not chosen from candidates.
  - Switch: Claude Code, When Claude is done (in axTerminal, Options, When a command is done), Louder alert when the window is in the background. Off at first.
  - The sound of: `called-from-behind`.
  - Played from 1 file: AxKit.Forms/ConversationForm.Signals.cs.

### Lasting sounds: work that goes on

Not a signal of a moment: sound that tells you something is still going on, soft enough to speak over.

- `Music`: Four slow soft chords with a faint ping in each, 14 seconds, looping without a seam.
  - Chosen: Made to the maintainer's description, 2026-11-15: gentler, like the lift of a building of the future.
  - Switch: Options, Sounds, Background music, or Ctrl+M, in axChatCloud and axTerminal. Off at first.
  - The sound of: `working`.
  - Played from 2 files: AxChatLocal/ChatForm.cs, AxKit.Forms/ConversationForm.Signals.cs.
- `BackgroundStart`: Three quick bell notes rising, with a sparkle.
  - Chosen: By ear, 2026-11-15: what arrives rises.
  - Switch: Claude Code, Background work, Play a sound when background work starts and ends, in axChatCloud.
  - The sound of: `background-started`.
  - Played from 1 file: AxChatCloud/MainForm.Background.cs.
- `BackgroundFinish`: Three quick bell notes falling, with a sparkle.
  - Chosen: By ear, 2026-11-15: what leaves falls.
  - Switch: Claude Code, Background work, Play a sound when background work starts and ends, in axChatCloud.
  - The sound of: `background-finished`.
  - Played from 1 file: AxChatCloud/MainForm.Background.cs.
- `BackgroundChord`: A slow soft chord with a long tail, one of four at random, with a tone more for each thing running.
  - Chosen: By ear, 2026-11-15.
  - Switch: Claude Code, Background work, Play a sound while background work runs, in axChatCloud; the pause between chords is chosen there too.
  - The sound of: `background-running`.
  - Played from 1 file: AxChatCloud/MainForm.Background.cs.

### Windows: a window opens

The same quick rising mark for every window, then, after a breath, the app's own figure: the voice of its kind of window, sung with the app's own notes, so that the kind tells you what to expect and the notes whose window it is. It comes before the window, so you know to wait for it.

- `WindowMark`: Five notes running up a chord, C5, E5, G5, C6, E6, 25 ms each, 125 ms; then 40 ms of silence before the voice.
  - Chosen: By ear, 2026-12-20, from candidates played with their spoken names.
  - Switch: Options, Text, Sound on opening a window, in every window.
  - The sound of: `window-opened`.
  - Played from 3 files: AxKit.Forms/AppHost.cs, AxKit.Forms/AxKitForm.Theme.cs, AxKit.Forms/WindowMenu.cs.
- `EditorVoice`: One held note, E5, 140 ms, after the mark.
  - Chosen: By ear, 2026-12-20, from candidates played with their spoken names.
  - Switch: Options, Text, Sound on opening a window, in every window.
  - The sound of: `window-opened`.
- `ConversationVoice`: Two tiny mouth pops, the first falling from 700 towards 300 Hz, the second from 520 towards 240 Hz, 30 ms each with 60 ms between, after the mark.
  - Chosen: By ear, 2026-12-20, from candidates played with their spoken names.
  - Switch: Options, Text, Sound on opening a window, in every window.
  - The sound of: `window-opened`.
- `NavigatorVoice`: Three struck notes going down, A5, F5, D5, 50 ms each, after the mark.
  - Chosen: By ear, 2026-12-20, from candidates played with their spoken names.
  - Switch: Options, Text, Sound on opening a window, in every window.
  - The sound of: `window-opened`.
- `HotkeyVoice`: Two wooden knocks, each 70 ms falling from 420 towards 260 Hz, nothing between, after the mark.
  - Chosen: By ear, 2026-12-20, from candidates played with their spoken names.
  - Switch: Options, Text, Sound on opening a window, in every window.
  - The sound of: `window-opened`.
- `AppFigure`: After the mark and 40 ms of silence, the voice of the window's kind with the app's own notes, in place of the voice. Item window, three strikes of 50 ms: axFile A5 F5 D5; axList D5 F5 A5; axPass A5 D5 A5; axMCP D5 A5 D5; axWorkflow A5 A5 D5; axMedia D5 D5 A5; axProcess F5 F5 F5; axTemplate's browser A5 F5 A5. Text editor: axDown E5 held 140 ms; axJSON E5 then G5, 70 ms each; axRead E5 then C5, 70 ms each. Conversation window, two pops 60 ms apart, high falling from 700 Hz and low from 520 Hz: axChatCloud high, low; axChatLocal low, high; axTerminal high, high; axCalc low, low. Hotkey window, knocks with nothing between, middle from 420 Hz, high from 560 Hz, low from 320 Hz: axOpen middle, middle; axClipboard high, low; axHelp low, high; axTemplate's launcher middle, middle, middle.
  - Chosen: By ear, 2026-12-20, from candidates played with their spoken names.
  - Switch: Options, Text, Sound on opening a window, in every window.
  - The sound of: `window-opened`.

### Spoken: a recorded voice

A voice of Windows' own speech, recorded once into a small sound file that axKit carries, for a key whose work is not built yet: it says what the key will do, from any program, since NVDA does not speak a program that is not in front.

- `AutomationSoon`: A voice of Windows saying 'This will soon run an automation', recorded by tools\spoken-sound.ps1.
  - Chosen: Asked by the maintainer on 2026-12-20: 'can you just play a synthesized speech wav file on those keypresses? i just want something to help us remember what will be there and break my axhelp muscle memory'. Its pair, the voice of adding a task, went when that key started axList's form Add a task.
  - Switch: None: it always plays.
  - The sound of: `automation-soon`.
  - Played from 1 file: AxOpen/StartForm.cs.

## 5. The keys, and what you can hear after one

Each family of keys (`docs/axKit/key-groups.md`) with the kinds of event its keys end in, and so the sounds that can follow a key of that family.

- `system-wide`, Ctrl+Shift+Space and Ctrl+Shift+punctuation: bring up axKit from anywhere in Windows.
  - `window-opened`: sound `WindowMark` or `EditorVoice` or `ConversationVoice` or `NavigatorVoice` or `HotkeyVoice` or `AppFigure`.
  - `brought-up`: sound `Recall`.
- `ctrl-punct`, Ctrl+punctuation: the in-window partner of the same key with Ctrl+Shift.
  - `opened`: no sound.
  - `busy`: no sound.
  - `late-notice`: no sound.
  - Note: Ctrl+Period opens the Context menu. Ctrl+Slash asks Claude about the window: the answer is a late notice.
- `space`, Space and Ctrl+Space: select, or toggle.
  - `changed`: no sound.
  - `row-selected`: sound `Selected`.
  - `row-deselected`: sound `Deselected`.
  - `favorite-added`: sound `FavoriteAdded`.
  - `favorite-removed`: sound `FavoriteRemoved`.
  - `no-command`: sound `Unassigned` or `Edge`.
  - Note: Ctrl+Space says the new mode; in axFile's folder list it adds a bookmark or takes one out, and in its list of bookmarks it takes one out, each with its own sound. Space and Shift+Space select or deselect, each with its clicks. Space on a row that cannot be checked plays the edge.
- `ctrl-letter`, Ctrl+letter: act on what is selected.
  - `done`: no sound.
  - `changed`: no sound.
  - `row-selected`: sound `Selected`.
  - `said`: no sound.
  - `opened`: no sound.
  - `asked`: no sound.
  - `busy`: no sound.
  - `failed`: sound `Notice`.
  - `refused`: sound `Edge`.
  - Note: Ctrl+A in a list selects every row, with the clicks of selecting.
- `ctrl-digit`, Ctrl+digit: the window's own numbered action.
  - `landed`: no sound.
  - `landed-on-heading`: sound `Heading`.
  - `nothing-found`: sound `Nothing` or `Edge`.
  - `no-command`: sound `Unassigned` or `Edge`.
  - `refused`: sound `Edge`.
  - Note: In axList, Ctrl with a digit is also an action key of a list, which is where no-command and refused come from.
- `ctrl-shift-digit`, Ctrl+Shift+digit: go to the previous heading of that level.
  - `landed`: no sound.
  - `landed-on-heading`: sound `Heading`.
  - `nothing-found`: sound `Nothing` or `Edge`.
- `alt-digit`, Alt+digit: go to a place or view of the window.
  - `landed`: no sound.
- `ctrl-shift-letter`, Ctrl+Shift+letter: the reverse or the wider form of the same letter with Ctrl.
  - `done`: no sound.
  - `changed`: no sound.
  - `row-deselected`: sound `Deselected`.
  - `opened`: no sound.
  - `asked`: no sound.
  - `busy`: no sound.
  - `failed`: sound `Notice`.
  - Note: Ctrl+Shift+A in a list deselects every row, with the clicks of deselecting.
- `f-keys`, F-keys (F1 to F12 alone): say or show.
  - `said`: no sound.
  - `opened`: no sound.
  - `landed`: no sound.
  - `nothing-found`: sound `Nothing` or `Edge`.
  - `done`: no sound.
  - Note: F1 and F4 open, F3 lands or says Not found, F5 refreshes, F6 lands in the other pane, F9 says the status.
- `shift-f-keys`, Shift+F-key, and the Applications key: the reverse or the other form of the same F-key.
  - `opened`: no sound.
  - `landed`: no sound.
  - `nothing-found`: sound `Nothing` or `Edge`.
  - `busy`: no sound.
  - `late-notice`: no sound.
- `ctrl-f-keys`, Ctrl+F-key: open a standalone app.
  - `opened`: no sound.
  - Note: The app's new window opens with its own sound; the window the key was pressed in says nothing.
- `ctrl-shift-f-keys`, Ctrl+Shift+F-key: open an access layer.
  - `opened`: no sound.
  - Note: As Ctrl with a function key, for an access layer.
- `enter`, Enter: open or confirm.
  - `opened`: no sound.
  - `landed`: no sound.
  - `sent`: sound `Sent`.
  - `answer-charged`: sound `Charged`.
  - `charged-answer-sent`: sound `ChargedSent`.
  - `charge-lost`: sound `ChargeLost`.
  - `asked`: no sound.
  - `edge`: sound `Edge`.
  - `refused`: sound `Edge`.
  - Note: In the list of a question that came by itself the first Enter charges the answer and the next sends it; Shift+Enter and Ctrl+Enter send at once. Enter while leaving is charged there only loses that charge.
- `enter-forms`, Enter with Ctrl, Shift or Alt: another form of open or confirm.
  - `sent`: sound `Sent`.
  - `done`: no sound.
  - `opened`: no sound.
  - `no-command`: sound `Unassigned` or `Edge`.
  - `refused`: sound `Edge`.
  - Note: Ctrl+Enter where the window has no main action plays the edge.
- `escape`, Escape and Shift+Escape: go back or close; with Shift, Escape sent to the program under the window, or in a question that came by itself leaving at once.
  - `cancelled`: no sound.
  - `landed`: no sound.
  - `said`: no sound.
  - `done`: no sound.
  - `row-deselected`: sound `Deselected`.
  - `answer-charged`: sound `Charged`.
  - `charge-lost`: sound `ChargeLost`.
  - `charged-leave`: sound `ChargedClose`.
  - Note: Escape in axChatCloud's message field only speaks; Ctrl+I interrupts the program, and Shift+Escape sends Escape to axTerminal's program. In a list with rows selected, Escape deselects them all first. In the list of a question that came by itself Escape charges leaving first, with the sound of a charge, and the next Escape leaves; Shift+Escape leaves at once (there it is the list's key, before axTerminal's). In such a list whose answer Enter charged, Escape only loses that charge.
- `delete`, Delete, Ctrl+Delete and Ctrl+Shift+Delete: remove.
  - `asked`: no sound.
  - `done`: no sound.
  - `favorite-removed`: sound `FavoriteRemoved`.
  - `refused`: sound `Edge`.
  - Note: Delete in axFile's list of bookmarks takes the line out of the bookmarks, with the sound of that.
- `ctrl-tab`, Ctrl+Tab and Ctrl+Shift+Tab: move between panes.
  - `landed`: no sound.
- `moves`, The arrows, Page Up, Page Down, Tab, Shift+Tab and Backspace: move through what you are on.
  - `landed`: no sound.
  - `landed-on-heading`: sound `Heading`.
  - `landed-on-favorite`: sound `Favorite`.
  - `landed-on-selected`: sound `OnSelected`.
  - `edge`: sound `Edge`.
  - `charge-lost`: sound `ChargeLost`.
  - Note: A move in the list of a question whose answer Enter charged loses the charge first.
- `shift-select`, Shift with an arrow, Home, End or Space: select.
  - `landed`: no sound.
  - `row-selected`: sound `Selected`.
  - `row-deselected`: sound `Deselected`.
  - `edge`: sound `Edge`.
  - `refused`: sound `Edge`.
  - Note: One sound for the key's whole range, never one a row. On a row that cannot be selected, where the range reaches none that can, the key is refused and says why, and nothing moves.
- `ctrl-arrows`, Ctrl or Ctrl+Shift with an arrow, Ctrl with Home, End, Page Up or Page Down: move by the unit, or with Shift by its parent; Page to the parent's edge.
  - `landed`: no sound.
  - `landed-on-heading`: sound `Heading`.
  - `nothing-found`: sound `Nothing` or `Edge`.
  - `edge`: sound `Edge`.
  - `recalled`: sound `Recall`.
  - Note: In axTerminal's command field Ctrl+Up and Ctrl+Down go through the history: recalled, or the edge at its end.
- `alt-arrows`, Alt or Alt+Shift with an arrow, Page Up or Page Down: act on what you are on: moving it, or its choices.
  - `done`: no sound.
  - `edge`: sound `Edge`.
- `text-size`, Ctrl+Plus and Ctrl+Minus: make the text larger or smaller.
  - `changed`: no sound.
- `letter`, A letter alone, or with Shift: in a view you read, a quick command: go to the next thing of a kind, or say something.
  - `taken`: sound `NavKey`.
  - `landed`: no sound.
  - `landed-on-heading`: sound `Heading`.
  - `landed-on-favorite`: sound `Favorite`.
  - `landed-on-selected`: sound `OnSelected`.
  - `nothing-found`: sound `Nothing` or `Edge`.
  - `no-command`: sound `Unassigned` or `Edge`.
  - `refused`: sound `Edge`.
  - Note: The three sounds of navigation mode belong to this family: the tick, the buzz and the bonk.
- `alt-letter`, Alt+letter: open a menu.
  - `opened`: no sound.

## 6. Events with no sound

Every kind of event that has words or a change on the screen and no sound of its own today, by class. A sound is added only when the maintainer has chosen it by ear.

- What came of your own command:
  - `typed`: You typed a character into a field.
  - `landed`: The key or command moved you, and there is something there.
  - `not-with-source`: The command needs a way of reaching the program underneath that this window is not on, and nothing was sent: in axChatCloud, a slash command Claude Code has only in its interactive mode, typed as a message over the stream.
  - `said`: A command that only tells you something said it: the status, the line number, the current folder.
  - `changed`: A setting or a state of the window changed.
  - `done`: The command did its work at once.
  - `asked`: The command asks before it acts: 'Delete a.txt?', 'Save changes to notes.md?', a consent before the first connection.
  - `opened`: Something opened at your command: a help text, the palette, a field or a form in the window, another axKit window, an outside program.
  - `busy`: The command started work that takes time.
  - `cancelled`: You said no, pressed Escape, or the thing was called off.

- Something arrived:
  - `reply-spoken`: Lines of a reply or of a command's output became final and are spoken.
  - `program-said`: The program announced something of its own: Claude's bracketed rows such as accept edits on, its detailed view on or off, the conversation cleared; a full-screen program's selected entry or button in focus, when it moved.
  - `status-changed`: The status bar or the title followed the program: working, waiting for your answer, 2 messages waiting, the mode line, the shell's folder.
  - `clipboard-entry`: Something was copied in any program while axClipboard keeps the history.
  - `changed-on-disk`: Another program changed the file or the folder the window shows. axKit looks when the window comes to the front.
  - `handed-over`: Another axKit window handed something to this one: a file to open, files to play, text for the message.

- Where the program stands:
  - `turn-self-started`: The program began a turn by itself: work in the background ended and Claude Code took it up, with no message of yours.
  - `next-track`: The next file of the queue started playing.
  - `program-ended`: The program underneath ended or crashed.

- Something asks you:
  - `question-closed`: The program took its question back by itself.
  - `late-notice`: A notice that comes some time after your command, when its work is finished: 'Claude says', 'x is installed', 'Result of x', 'Report not sent', the unlock question after axPass locked itself.

- Work that goes on behind:
  - `job-finished`: Work of axKit's own that you started a while ago ended: a copy, a push, an install, a report sent, a server started, a workflow run, a picture's text read.
  - `locked-itself`: axPass locked the database: the idle minutes ran out, or Windows was locked.
  - `upkeep`: axKit did something small for you without a word: a list refilled, the theme repainted, a copied password cleared from the clipboard after 30 seconds, an entry's details read.

- The window itself:
  - `start-note`: The window had something to tell at its start: a remembered folder on the network was not opened, no project folder is chosen.
