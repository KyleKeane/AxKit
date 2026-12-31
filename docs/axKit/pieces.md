# The pieces: the specification of every primitive and component

What each piece of a window does, for the rebuild of release 6 (`plan.md`, steps 2 and 4). Worked out with the
maintainer, page by page, on 2026-12-31. **Decided, not built, and tried on the bench before it is final.** What a user
meets today is in `SPEC.md` and the guides; where this page says otherwise than `SPEC.md`, this page is what is built
next ("What it changes", at the end). "The assistant's" marks what the maintainer was shown and did not object to, or
has not been asked: theirs to change.

## The rules of the layers

- Three layers: **primitives** (one thing the focus lands on), **components** (a fixed combination of primitives) and
  **windows**; an app is made of windows.
- The list is closed. A piece is added only when a screen cannot be made from what is here, and the maintainer says yes.
- A higher layer says only which pieces it holds, in what order, where the focus starts and returns, and what Enter and
  Escape do. It adds no key, sound or speech inside a piece, and works around no fault of a piece: the piece is mended.
- The specification comes first and the code after it. An abstraction stays only where a line here needs it. A known
  fault of today's piece is a line here that the new one must pass; nothing is mended before that.

## The three keys of every dialog

- **Enter acts on the thing the focus is on.** **Ctrl+Enter acts on the whole dialog. Escape goes back.**
- Enter never submits a form and never dismisses one (the maintainer: "it is used to engage with some controls").

## Primitives

Every primitive: Tab enters and leaves it, it has a name, and it has a short sound of its own as the focus lands on it
from another ("The sounds"). NVDA says its name and kind; axKit adds no words to that. Nothing but the user's own key
moves the user.

### Button

For: do one named thing, now.

1. Windows' own button, made in one place. The name says what it does, a verb first, never "OK" or "Yes" alone.
2. Enter or Space presses it, once for one press; a held key does not press again.
3. Alt with its letter presses it from anywhere in the same dialog. A plain letter never does.
4. The arrows move nothing and play the edge sound. (Windows would move to the next button.)
5. Pressing makes no sound; the outcome is what is heard.
6. When it cannot be used it stays, can be landed on, and says why when it is pressed (the assistant's). Never greyed
   out, never gone while its dialog shows.

### Row

For: say what one thing in a list is, in one line.

1. It takes no key and is no Tab stop: the list has the keys.
2. Three kinds: an item, a heading, and the one line that says why a list is empty.
3. An item's parts, in this order: its **name**, its **state** (selected; checked or not checked), its **details**.
4. The name starts with what tells it from its neighbours. A typed letter finds by the name alone.
5. NVDA reads the line and its place in the list. axKit adds a sound before it for a heading and for a selected row.
6. A state changed by the user's key: the new state alone is said, not the row again.
7. "Not selected" is never said. A row that can be checked always says "checked" or "not checked".
8. A row that changes while the user is on it says nothing; it reads anew the next time.
9. A row that cannot be selected says why when the user tries.

### List

For: move through rows and choose one, or several.

1. Entered on the row it was left on.
2. Up, Down, Home, End, Page Up and Page Down move. It never wraps. At an end: the edge sound, then the row again.
3. Left and Right play the edge sound, unless the window gives them a level to go into or out of.
4. A letter finds by name, more letters narrow, the same letter goes on, Shift goes back. None found: the edge sound.
5. Where several may be selected: Space, Shift with the arrows, Shift+Space, Ctrl+A, Ctrl+Shift+A, Escape.
6. After quick arrows the row it rests on is always heard. Hearing it twice is accepted, silence is not.
7. When the list changes the user stays on the same thing and nothing is said. If it is gone, the nearest row, which is
   said.
8. Empty: one row that says why.
9. The row shown, the row spoken and the row acted on are one row, after every key (a known fault).
10. What Enter, Delete and Context do is the window's or the component's.

### List with settings

The list, but each row is on or off. Space turns the row on or off, Ctrl+A all on, Ctrl+Shift+A all off. There is no
selecting, so that Space means one thing in a list.

### Read-only text

For: read what the user did not write, at their own pace, and take from it. A conversation, a help text and the words of
a question are all this.

1. Entered on the line it was left on. The arrows, Home, End and the page keys are Windows' own; NVDA reads.
2. Ctrl+Up and Ctrl+Down go by the whole line, with Shift by paragraph or heading.
3. Down on the last line and Up on the first play the edge sound.
4. A letter jumps to the next thing of its kind, with Shift to the one before, the same in every text: h a heading, 1 to
   6 a heading of that level, k a link, l a list, i a list item, t a table, q a quote, p a paragraph. None there: a sound
   and "No next heading". A conversation adds its own to these and changes none: y the user's messages, r each reply, c
   each piece of a reply, e errors, w what the AI did with a tool, a the questions it asked, m marks the line, b the next
   mark, Backspace back to the line before the jump. Where a line's number was on l, it is Shift+F12 alone.
5. Every other typed character plays the wooden bonk and does nothing more, in every read-only text. F7 reads it whole.
6. Selecting and finding as in every text. **Ctrl+C with nothing selected copies the whole line the caret is on**,
   however word wrap shows it; with a selection it copies that. Either way "Copied" and how it begins is said. Enter does
   nothing in a conversation too: it no longer takes a line into the field.
7. Where it grows, new lines go at the end and nothing is read again. The user's line stays theirs, also after the
   window was left and come back to. Feeding lines in is a piece of code of its own under the text.
8. When old lines are let go, the user's line is not among them.
9. Empty: one line that says why.
10. New lines never blank the window for a moment (a known fault).

### Field of one line

For: type or correct one short thing.

1. The name is an instruction ("Type the master password to unlock mine").
2. Entered by Tab with something in it, all of it is selected.
3. Up and Down move nothing and play the edge sound, unless a component gives them a meaning. (Windows would move one
   character.)
4. A pasted text of several lines goes in as one line, and that is said (the assistant's; what Windows does by itself is
   to be measured).
5. Nothing is refused in silence.
6. Hidden, for a password: the same field with one switch. What is in it is never read, copied or logged.
7. What is wrong with it is said when the user goes on, never while they type; the focus comes back to it with the text
   still there.

### Text of several lines

For: write more than a line.

1. Tab leaves it, but in an editor's window, where Tab types a tab.
2. Moving by line, word and paragraph as in the read-only text. In axEdit and in the full editor (8) alone Ctrl with a
   jump letter jumps; elsewhere Ctrl with a letter is the window's (a chat's Ctrl+I, Ctrl+K and Ctrl+P among them).
3. Down on the last line and Up on the first play the edge sound. A line break says "new line", behind a setting.
4. Navigation mode is in axEdit and the full editor alone. Elsewhere Ctrl+Space plays the edge sound.
5. Nothing puts text in or moves the caret while the user types. Leaving, or something that arrives, loses nothing.
6. No length limit.
7. Saving, and whether a chat's message field sends with Enter, are the window's.
8. **The full editor: F11** in any such field, a chat's message field too, shows the same text over the whole window with
   navigation mode and the Ctrl jumps on. It is one text, never a copy, so nothing is lost either way; F11 or Escape goes
   back to the field, the caret where it was in the text. Enter makes a new line there, and nothing is sent or saved from
   it (the assistant's). It is built and proven on the bench with this piece (the maintainer's choice), so what it has
   is this piece's own and axEdit's window uses the same. F11 means this alone, as full screen in most programs: in
   axEdit and axRead, which are full size already, it plays the edge sound. **Word wrap is a command of the menu with no
   key**, the same in axEdit, axRead and the full editor.

### Menu

For: find any command of the window, with its key.

1. Windows' own menu, read by NVDA. The same menus, in the same order, with the same letters, in every window.
2. Alt opens the bar; Escape goes back one level at a time, and then to where the user was.
3. **Left and Right never leave an open menu.** Right opens the submenu the user is on, Left goes out of one; otherwise
   nothing moves and the edge sound plays. On the bar itself, no menu open, they go along it. (Asked by the maintainer:
   "i stumble out of menus sometimes by accident".)
4. A command that cannot be used now stays, can be landed on, reads "unavailable" at its end, and choosing it says why.
5. Never deeper than menu, submenu, command. A submenu with nothing in it says so.
6. Context holds what can be done with the thing the focus is on.
7. Every item is a row of the table of commands.

### Status bar

For: say how the window stands, when asked. F9 says it, in every window. It is no Tab stop and never speaks by itself.
The most needed thing first, always in the same order. A change that matters is an event of its own as well.

## Components

### The dialog

One component for information, for a question and for a form. In place of what the window shows, never a second window.

1. Its shape: a text; then what is asked, which is nothing, a list of answers, or fields; then the buttons.
2. **As it opens its text is read, and the cursor is on the first thing after the text**: a question's first answer, a
   form's first field. Where nothing is asked the cursor is in the text (the assistant's). Shift+Tab goes back to the
   text, F7 reads it again.
3. **Enter**: on a text the bonk; on a button presses it; in a text of several lines a new line; on an answer gives that
   answer; in a field of one line, and in a list that is one of a form's values, the edge sound.
4. **Ctrl+Enter**, from anywhere in it: sends the form, gives the answer the list is on, is done with the information.
5. **Escape** goes back, without a question. What the user opened is closed and nothing is kept. What arrived stays in
   the queue.
6. Closed, the user is back where they were.
7. Something missing in a form: said, and the cursor is in that field, all the rest as it was.
8. An answer can take the user's own words (Other; a No with a reason). It puts a text of several lines in the list's
   place: Ctrl+Enter sends, Escape goes back to the answers, what was typed kept.
9. Several answers allowed: the list is a list with settings, and Ctrl+Enter sends.
10. While something long runs it shows how far it is; Escape cancels it and says so.

A dialog opened from a dialog takes its place, and Escape goes back one step (the assistant's). An item's checks in a form
are one list with settings; there is no check box by itself.

**The small box** is no dialog: one field of one line, shown over the text or on the row, for Find, Go to line, a filter,
renaming a row and typing a new row's name. Enter does its one thing, Escape closes it, and the user is back where they
were (the assistant's). A chat's message field is no dialog either: Enter sends there.

### The queue

What arrives by itself waits in one queue for each window. A form never does: it opens only by the user's own action, so
what needs a form arrives as a question whose answer opens it.

1. What arrives never moves the user, whether they type or not. Its sound and one short line, once; never said again by
   itself (a known fault). **F6** goes to the first that waits.
2. What an action waits for comes first, then the rest, each in the order it came.
3. The action that asked stands still until the answer. Everything else in the window goes on. Nothing is checked over
   and over, and nothing runs out of time.
4. An action that is held up says so when the user tries it: what it waits for, and F6.
5. Answered, the next one opens at once, with how many are left; after the last the user is back where they were.
6. Escape leaves the queue and takes nothing out of it. The same one is first the next time.
7. The next one opens under the user's keys with the cursor on an answer, so for its first second it takes no Enter and
   no Ctrl+Enter (security record SR-38, which stands). The first, reached by F6, needs no such second.
8. What a program or an AI asks starts on a refusal, and its caution is in its text. The grave alert keeps its own
   gesture (`SPEC.md` AX-11.20).
9. A question taken back leaves the queue, and that is said if the user is in it.
10. A window closed with questions waiting says how many, and closing answers them no (the assistant's).
11. An alert that comes while a form is open leaves the form as it is; the user comes back to the same field.

### The field with a list under it

For: type a few letters and take the thing they find. The list of commands (F1), and the windows a hotkey opens. Shown
to the maintainer only by its name so far.

1. The cursor stays in the field. The list is the list above, but no Tab stop.
2. Typing narrows the list and goes to the best match, which is said after a short pause with how many there are.
3. Up, Down and the page keys move in the list, and Ctrl+Home and Ctrl+End to its ends; axKit says the row, since the
   focus is not on it. At an end: the edge sound, then the row again.
4. Enter takes the row. Escape closes and nothing is done; the user is back where they were.
5. Nothing found: "No commands match" and what was typed. Enter then says it again and closes nothing.
6. The order of what is found is one rule, the same in every such list.
7. Choosing a file or a folder is this piece as well: Enter on a folder goes into it (the assistant's; the place picker of
   `plan.md`).

## Windows

Every window: a menu bar, one part or two, a status bar; a dialog takes the place of the parts while it is
open. Ctrl+Tab goes to the next part, and Tab does too but in an editor's text. A window come back to is where it was left.
F6 goes to what waits, F9 says the status, F1 lists the commands. A window adds nothing inside its parts.

- **Conversation** (axAI, axTerminal, axHelp): the read-only text that grows, and the field under it, where it starts. Enter
  sends, Shift+Enter makes a new line, Escape in the text goes to the field. axHelp's is opened by its key from any
  program, and Escape in its field hides it, the user back where they were; when it needs a choice it asks with a question.
- **Editor** (axEdit; axRead, read-only): one text, where it starts.
- **Navigator** (axFile, axList, axVault, axSettings and others): a list in levels and nothing beside it, in every app.
  Right goes in, Left and Backspace go out, Enter opens the row, F8 reads its details as information. At the top Left
  plays the edge sound, and Ctrl+Tab does everywhere in it. axFile's address field is a small box opened by its key, and
  its Ctrl+Space, which adds a bookmark, stays: a list has no modes.
- **Hotkey window** (axOpen, axClipboard): the field with a list under it and nothing else. Escape hides it, and the user is
  back in the program they came from. Listening for the key is a service beside it.

## Unlocking

One form wherever something encrypted is opened (the maintainer: "a single form with the password getting focus and then a
list of buttons for the various options. ctrl+enter has a default that is set in settings"): the password, where the
cursor is; then the ways to unlock as a list of answers, for this once, for a time, for the session. Enter on one unlocks
in that way. Ctrl+Enter unlocks in the way chosen in the settings.

## The keys can be changed by the user

The maintainer: "some configurable key mapping that a user can tweak ... super simple to have loaded from a file ... so we
are just setting a default configuration". The table of keys is the default. One file of the user's own holds only what
they changed, a line for each: the command and its key. It is read as an app starts (the rest of this section is the
assistant's).

1. A line that cannot be read, names no command, or gives a key that is taken where both are heard changes nothing: the
   default stands, and the app says once which line and why.
2. F1, the menus and the guides' own lists of keys show the keys as they are, never the defaults.
3. Not changeable, since safety or finding the way out rests on them: Enter, Ctrl+Enter, Escape, Tab, F1, F6, Alt+F1,
   Alt+Shift+F1, Alt+F4, and the gesture of a grave alert.
4. No program, AI or workflow writes the file through axKit.

## The sounds

Asked by the maintainer: "a distinctive noise for each form element" and "a sound for info, choice dialog, and form".
Chosen by their ear on 2026-12-31 ("it is good"), as the calls of `WaveTone` below; the kinds join the closed list of
events (`events.md`) with the contracts.

| Heard on | Sound |
| --- | --- |
| Button | Notes 0.4 988:35 |
| List | Notes 0.4 880:20 740:20 622:20 523:35 |
| List with settings | Notes 0.4 880:20 740:20 622:20 523:20 1047:40 |
| Read-only text | Notes 0.4 294:95 |
| Field of one line | Notes 0.35 698:95 |
| Text of several lines | Notes 0.35 698:45 0:18 698:60 |
| A dialog of information | Notes 0.35 523.25:80 659.25:150 |
| A question | Notes 0.35 523.25:70 659.25:70 987.77:150 |
| A form | Notes 0.35 392:55 523.25:55 659.25:55 783.99:160 |

1. Each primitive that Tab reaches has a sound: button, list, list with settings, read-only text, field of one line, text
   of several lines. It is heard at each landing, inside a form too, so it is very short.
2. The dialog has three: information, question, form. As it opens its own is heard alone, and the piece the cursor lands
   on is silent that once.
3. The two lists sound alike, and the two fields. What comes to the user rises in tone.

## What the bench must prove

Beside every line above, on a bare control: a held Enter as NVDA sends it on; the arrows between two buttons and in a
field of one line; Left and Right in an open menu, a submenu and the Context menu; a menu item that is unavailable and
still landed on; the caret at the start of a wrapped row, and Up and Down from there while text arrives; and, first for
the dialog, that its text and what NVDA says of the first answer or field are both heard whole, in that order, with a
short and with a long text, and that a key pressed meanwhile stops them.

## What it changes in SPEC.md

| Rule | Today | Next |
| --- | --- | --- |
| AX-6.4 | Enter twice answers a question that arrived; its list can take the focus | F6 goes to it, one Enter answers |
| AX-7.4, AX-8.10 rule 5 | Enter presses the default button from most controls | Enter acts on the control alone |
| AX-7.11 | a button has no sound, a form's controls are silent between them | each has its sound |
| AX-8.6 | a field of one line has no edge | Up and Down play the edge sound |
| AX-8.10, the two modes | navigation mode in every field of several lines but a message field | in axEdit and the full editor (F11) alone |
| axChatCloud's FR-5, the conversation's letters | i, t, q, k, l, o, s of its own | the standard letters, and y, r, c, e, w, a, m, b |
| the item window | a second part beside the list | one list |
| AX-8.18, F11 | word wrap in the editors | the full editor; word wrap is in the menu, with no key |
| AX-8.16 | ", selected" ends the row | name, state, details |
| AX-9, AX-10.2 | an unavailable command is passed over and left out | it is there and says why |
