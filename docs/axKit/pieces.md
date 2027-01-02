# The pieces: the specification of every primitive and component

What each piece of a window does, for the rebuild of release 6 (`plan.md`, steps 2 and 4). Worked out with the
maintainer, page by page, on 2026-12-31. **Decided, not built, and tried on the bench before it is final.** What a user
meets today is in `SPEC.md` and the guides; where this page says otherwise than `SPEC.md`, this page is what is built
next ("What it changes", at the end). "The assistant's" marks what the maintainer was shown and did not object to, or
has not been asked: theirs to change. What Windows and NVDA were found to do under each piece, with how each is proved,
is in `pieces-measured.md`: its rows bind as the lines here do.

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
- **An answer takes Enter twice, or Shift+Enter once**, in every dialog with a list of answers.

### The two Enters

The rule of every dialog with a list of answers, whether it arrived or the user opened it. The maintainer, 2027-01-01: "no
delay. let us use the double enter for any choice dialog like we have in axchatcloud. with the shift enter acting
immediately ... it seems important that we just do this consistently for all choice dialogs".

1. **The first Enter charges the answer the list is on and gives nothing**: it says "Enter again answers:" and the answer.
   **The second, a new press, gives it.** No time is measured, before, between or after.
2. Any other key loses the charge, with its sound, and does what it does.
3. **Shift+Enter gives the answer at once.** Ctrl+Enter does too (the assistant's reading).
4. **No setting turns the two Enters off** (the maintainer, 2027-01-01). Shift+Enter is the one press.
5. One Enter stays where nothing is answered: a form, information, a menu, a list that is no question, the small box. The
   grave alert has its own gesture and its own Escape.
6. **The next question opens with nothing charged, and the press that answered the one before never counts in it.** Enter
   has to be let go first, and a held key's repeats count nowhere. So of two quick presses meant for the one before, one at
   most lands on the next, and all it does is charge its answer and say it. Shift+Enter and Ctrl+Enter give an answer only
   when Shift or Ctrl was pressed anew after the question opened; still held from the one before, they charge as Enter does
   (this line is the assistant's).
   **The known cost**: two whole presses more, or a fresh Shift+Enter, without listening, give the answer the question
   starts on. That is a No where a program or an AI asks.
7. **A typed letter, digit or sign moves nothing**: the refusal sound, and the question is read again. So the question's
   own text has no jump letters either (settled from the maintainer's answers, 2027-01-01). Only the arrows, the
   page keys, Home and End move. The same where several answers may be ticked, Space apart (the maintainer, 2027-01-01).
8. After a question one very short hint says its keys (the maintainer, 2026-12-19). Its words name the two Enters and are
   not written yet.

## Primitives

Every primitive, but the row, the menu and the status bar: Tab enters and leaves it, it has a name, and it has a short
sound of its own as the focus lands on it from another ("The sounds"). NVDA says its name and kind; axKit adds no words to
that. The terminal's screen, kept from today, has its own keys. In all of them nothing but the user's own key moves the
user.

### Button

For: do one named thing, now.

1. Windows' own button, made in one place. The name says what it does, a verb first, never "OK" or "Yes" alone.
2. Enter or Space presses it, once for one press; a held key does not press again. A held key is told by time where NVDA
   hides the difference, so a second press of the same key within the time a key takes to repeat, about a second, counts
   as held and is passed over in silence.
3. Alt with its letter presses it from anywhere in the same dialog. A plain letter never does.
4. The arrows move nothing and play the edge sound. (Windows would move to the next button.)
5. Pressing makes no sound; the outcome is what is heard. An action that closes or hides its window says its outcome
   first, and the window goes once the words had their time: NVDA drops the words of a window that is gone.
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
7. axKit never writes "not selected"; whether NVDA adds it to the new list is shown on the bench. A row
   that can be checked always says "checked" or "not checked".
8. A row that changes while the user is on it says nothing; it reads anew the next time.
9. A row that cannot be selected says why when the user tries.

### List

For: move through rows and choose one, or several.

1. Entered on the row it was left on.
2. Up, Down, Home, End, Page Up and Page Down move. It never wraps. At an end: the edge sound, then the row again.
3. Left and Right play the edge sound, unless the window gives them a level to go into or out of.
4. A letter finds by name, more letters narrow, the same letter goes on, Shift goes back. None found: the edge sound.
   **The one exception is a list of answers**: there a letter moves nothing ("The two Enters", 7).
5. Where several may be selected: Space, Shift with the arrows, Shift+Space, Ctrl+A, Ctrl+Shift+A, Escape.
6. After quick arrows the row it rests on is always heard. Hearing it twice is accepted, silence is not.
   **Not yet proven**: the bench shows whether it can be held.
7. When the list changes the user stays on the same thing and nothing is said. If it is gone, the nearest row, which is
   said.
8. Empty: one row that says why.
9. The row shown, the row spoken and the row acted on are one row, after every key (a known fault).
10. What Enter, Delete and Context do is the window's or the component's. Where Delete deletes a row, Ctrl+Delete does the
    same (the maintainer, 2027-01-01).

### List with settings

The list, but each row is on or off. Space turns the row on or off, Ctrl+A all on, Ctrl+Shift+A all off. There is no
selecting, so that Space means one thing in a list.

### Read-only text

For: read what the user did not write, at their own pace, and take from it. A conversation, a help text and the words of
a question are all this.

1. Entered on the line it was left on. The arrows, Home and End are Windows' own; NVDA reads. The page keys are axKit's:
   a screen from the caret, and near an end the last row or the first and then the end itself. Windows' own
   page keys never reach the first or the last row.
2. Ctrl+Up and Ctrl+Down go by the whole line, with Shift by paragraph or heading. All of the line is heard, however word
   wrap shows it; whether NVDA says it or axKit is settled on the bench.
3. Down on the last line and Up on the first play the edge sound.
4. A letter jumps to the next thing of its kind, with Shift to the one before, the same in every text: h a heading, 1 to
   6 a heading of that level, k a link, l a list, i a list item, t a table, q a quote, p a paragraph. None there: a sound
   and "No next heading". A conversation adds its own to these and changes none: y the user's messages, r each reply, c
   each piece of a reply, e errors, w what the AI did with a tool, a the questions it asked, m marks the line, b the next
   mark, Backspace back to the line before the jump; s the next system line, v puts the line or the selection into the
   message field as a quote, and u and then a kind's letter reads everything of that kind from there to the end, the line
   staying where it was (the maintainer, 2027-01-01). Where a line's number was on l, it is
   Ctrl+Shift+G alone, and Ctrl+G goes to a line (the maintainer, 2027-01-01).
5. Every other typed character plays the wooden bonk and does nothing more, in every read-only text. F7 reads it whole.
6. Selecting and finding as in every text. **Ctrl+C with nothing selected copies the whole line the caret is on**,
   however word wrap shows it; with a selection it copies that. Either way "Copied" and how it begins is said. **In a
   protected app the word is said alone**, never how the text begins, in this and in every other piece. Enter does nothing
   in a conversation too: it no longer takes a line into the field.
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
5. Nothing is refused in silence. The one exception is a key that counts as held (button 2).
6. Hidden, for a password: the same field with one switch. What is in it is never read, copied or logged, but for one
   command of the user's own in the field, which says first that the password will be heard aloud and then plays it letter
   by letter (the maintainer, 2027-01-01). The letters are sounds axKit holds in memory, played as one and wiped; no
   speech engine, NVDA, file or other program gets the text. The command's key is not chosen. **The master password is typed twice**, when it is made and when it is changed, with that
   command in both fields; every other password is typed once.
7. What is wrong with it is said when the user goes on, never while they type; the focus comes back to it with the text
   still there.

### Text of several lines

For: write more than a line.

1. Tab leaves it, but in an editor's window, where Tab types a tab.
2. Moving by line, word, paragraph and page as in the read-only text, all of a wrapped line heard here too.
   In axEdit and in the full editor (8) alone Ctrl with a jump letter jumps; elsewhere Ctrl with a letter is the
   window's (a chat's Ctrl+I, Ctrl+K and Ctrl+P among them).
3. Down on the last line and Up on the first play the edge sound. A line break says "new line", behind a setting.
4. Navigation mode is in axEdit and the full editor alone. Elsewhere Ctrl+Space plays the edge sound.
5. Nothing puts text in or moves the caret while the user types. Leaving, or something that arrives, loses nothing.
6. No length limit is set. How quick a very long text stays is measured on the bench.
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
   It is an ordinary item that carries the word and refuses; Windows' disabled state is not used, since the arrows pass
   over it.
5. Never deeper than menu, submenu, command. A submenu with nothing in it says so.
6. Context holds what can be done with the thing the focus is on.
7. Every item is a row of the table of commands.

### Status bar

For: say how the window stands, when asked. F9 says it, in every window. It is no Tab stop and never speaks by itself.
F9 keeps its times in every app: axEdit says when the file was opened and when it was last saved, axRead when this copy
was read. In these two F6 says alone when the file was last saved and Shift+F6 when it was opened; in a window with no
file both play the edge sound (the maintainer, 2027-01-01).
The most needed thing first, always in the same order. A change that matters is an event of its own as well.

### The terminal's screen

For: work in a program that takes the whole screen of the terminal, such as `edit`. **Kept from today, not new**: axTerminal
alone has it, and it does what it does now (`docs/axTerminal/SPEC.md`, AT-9) and nothing more.

1. It opens with the focus as a program takes the whole screen, in place of the conversation and its field. It closes when
   the program leaves the whole screen or ends, and the focus is back where it was.
2. One read-only text, a line for each row, with no word wrap, every character as the program drew it. Its name says the
   program, "Screen of edit", and never which way the keys go.
3. **Keys to the program**, as it opens: every key goes to the program but Ctrl+Space, F1, Alt+F4 and, from release 6, F12
   and Shift+F12, while F6 goes to it again (the maintainer, 2027-01-01); Alt alone opens the menu bar. The caret stands where the program's cursor is, and NVDA reads its line.
4. **Reading the screen**, by Ctrl+Space and back by the same key: the arrows read, the window's commands work, find
   searches the screen, and nothing reaches the program. The change is said: "Reading the screen", "Keys to edit".
5. Nothing is said when the program draws again. What it marks, the entry of an open menu or a button, is said once as the
   mark moves, and cuts nothing off.
6. Only the rows that changed are changed. In reading the screen the caret and both ends of a selection stay on their row
   and column.
7. The keys to the window's other places move nothing and say where the user is and when those places come back.
8. A question that arrives waits in the queue.
9. Not done, as today: the mouse and the program's colours. Its rows never enter the conversation or its export.

## Components

### The dialog

One component for information, for a question and for a form. In place of what the window shows, never a second window.

1. Its shape: a text; then what is asked, which is nothing, a list of answers, or fields; then the buttons.
2. **As it opens the cursor is on the first thing after the text**: a question's first answer, a form's first field. Where
   nothing is asked the cursor is in the text (the assistant's). **Information and a question are read in full. A form
   says its title and its first field alone** (the maintainer, 2027-01-01): F7 reads its explanation, and a warning in it
   is always read. Shift+Tab goes back to the text, F7 reads it again. **The riskiest line of this page**: a window does
   not decide in which order NVDA speaks. It is tried first on the bench, and if the order cannot be held the maintainer
   is asked, with the choices.
3. **Enter**: on a text the bonk; on a button presses it; in a text of several lines a new line; on an answer the first
   press charges it and says "Enter again answers:" and the answer, and the second gives it ("The two Enters"); in a field
   of one line, and in a list that is one of a form's values, the edge sound.
4. **Ctrl+Enter**, from anywhere in it: sends the form, gives the answer the list is on, is done with the information. In
   a grave alert it does nothing, neither a yes nor a no (the maintainer, 2026-12-24).
5. **Escape** goes back, without a question but the one of 12. One press leaves a question and answers nothing,
   but in a grave alert (The queue, 8). What the user opened is closed and nothing is kept. What arrived stays in the queue.
6. Closed, the user is back where they were.
7. Something missing in a form: said, and the cursor is in that field, all the rest as it was. **A confirming answer that
   needs a box checked first**, and it is not: the refused sound, and that the box is not checked is said; nothing else
   happens (the maintainer, 2027-01-01).
8. An answer can take the user's own words (Other; a No with a reason). It puts a text of several lines in the list's
   place: Ctrl+Enter sends, Escape goes back to the answers, what was typed kept.
9. Several answers allowed: the list is a list with settings, Space turns an answer on or off, and the same two Enters send
   what is on. Shift+Enter and Ctrl+Enter send it at once.
10. While something long runs it shows how far it is; Escape cancels it and says so.
11. In a form Ctrl+Down and Ctrl+Up go to the next and the previous field, with the edge sound past the last and the
    first (the maintainer, 2026-11-23 and 2027-01-01).
12. A page of settings is a form too (the maintainer, 2027-01-01): what was changed counts when it is saved, and there alone
    Escape asks first, where something changed.
13. **In a form what is on or off is a check box, and a choice of one among several is a list of radio buttons** (the
    maintainer, 2027-01-01), a page of axSettings first of all. Space turns a check box on or off, the arrows choose among
    radio buttons, and both are Windows' own controls inside the form, no piece of their own; whether a landing on them
    has a sound is not chosen. An item's checks, which the user adds to, stay one list with settings (the assistant's).
14. Saving is an answer like any other, but it can fail. Where a question offers Save before a closing, a New or an Open
    and the saving fails, the closing, the New or the Open does not happen: the failure is said and the text stays.

A dialog opened from a dialog takes its place, and Escape goes back one step (the assistant's).

**The small box** is no dialog: one field of one line, shown over the text or on the row, for Find, Go to line, a filter,
renaming a row and typing a new row's name. Enter does its one thing, Escape closes it, and the user is back where they
were (the assistant's). A chat's message field is no dialog either: Enter sends there.

### The queue

What arrives by itself waits in one queue for each window. A form never does: it opens only by the user's own action, so
what needs a form arrives as a question whose answer opens it.

What arrived, and what is the user's own action: **a thing arrived when a program, an AI, a time or axKit Tools made it
appear**, a command run through axKit Tools among them. The rest is the user's own. When in doubt, it arrived.

1. What arrives never moves the user, whether they type or not. Its sound and one short line, heard once; never said again
   by itself (a known fault). **The line has one order** (the maintainer, 2027-01-01): the user's own word, which may be
   emptied, then the kind, then who asks, then the key: "Attention. Permission request from Claude. F12."
   NVDA says nothing from a window that is behind another, so there the line is said as the
   window comes to the front; of a hidden window axInbox tells (the event door, 5, below). **F12** goes to the first that waits, and the line ends with that key, read from the table of
   keys (the maintainer, 2027-01-01). When nothing waits F12 says "Nothing waits. Shift+F12 opens the past notifications"
   (the words are the assistant's).
2. What an action waits for comes first, then the rest, each in the order it came.
3. The action that asked stands still until the answer. Everything else in the window goes on. Nothing is checked over
   and over, and nothing runs out of time.
4. An action that is held up says so when the user tries it: what it waits for, and F12. **A send is the same in every
   window** (the maintainer, 2027-01-01): the first is refused with the reason, the next opens what waits, and after the
   last answer the user is back in the field, the text and the caret as they were; nothing is sent by itself.
5. Answered, the next one opens at once, with how many are left; after the last the user is back where they were.
6. Escape leaves the queue and takes nothing out of it. The same one is first the next time.
7. The next one opens under the user's keys with the cursor on an answer and nothing charged, so that no press meant for
   the one before answers it ("The two Enters", 6). It is never held shut for a time (security record SR-38).
8. What a program or an AI asks starts on a refusal, and its caution is in its text. **The answers of a permission request
   are the same everywhere** and written in one place, `SPEC.md` AX-11.19: the two denies, then allow once, for this
   session, and for each of the usual times (the maintainer, 2027-01-01). A deny for the session stands in the list of
   notifications, and the user can take it back there. The grave alert keeps its own
   gesture and its own Escape (`SPEC.md` AX-11.20): Enter and Shift+Enter alone are a step of that gesture, and Ctrl+Enter
   answers nothing.
9. A question taken back leaves the queue, and that is said if the user is in it.
10. **A window with questions waiting does not close** (the maintainer, 2027-01-01): it says how many wait and the key that
    goes to them. Windows ending the session closes it all the same, and the questions are then answered no.
11. An alert that comes while a form is open leaves the form as it is; the user comes back to the same field.

The list of notifications is opened by **Shift+F12**, in every window and at any time (the maintainer, 2027-01-01): what arrived
in this window, what waits and what is past. It is a dialog of information that holds the list above, where the cursor is.

1. Newest first. A row is the notification's words, its state, then its time.
2. Its state is one at a time: "waiting", it still needs an answer, read or not; "unread"; "read"; "resolved", answered or
   done; "outdated", it no longer applies.
3. Enter on a row that waits opens it, in one press: the list is no question. That press is no part of the two that answer
   it ("The two Enters", 6). Enter on any other row plays the edge sound, and Ctrl+Enter closes the list (the
   assistant's).
4. It is kept in the window's memory alone, written to no file, and gone as the window closes.
5. In a protected app a row holds no words of an item: a fixed sentence says what kind of thing arrived. The same holds in
   a window while something encrypted is unlocked in it. Which of the two a row has is settled as it arrives: words that
   may not be shown are never kept, so the row stays as it is after the lock. That something locked itself has its fixed
   sentence always (the assistant's).
6. A short answer to the user's own key is no notification. Which kinds of event are kept is in the table of events.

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
8. Where a row can be deleted Ctrl+Delete deletes it; Delete deletes a letter in the field (the maintainer, 2027-01-01).
9. Opened from another program with something selected there, it says what it brought. In every such search Shift+Enter does
   the special thing with the selected text, Ctrl+N makes something new from it, and Ctrl+C only copies, never a password;
   where nothing fits, it says so (the maintainer, 2027-01-01; SPEC AX-8.11). On a workflow that uses the selected text
   Shift+Enter with nothing selected asks for the text in a field, and Enter with something selected runs nothing, says
   why and names Shift+Enter; on any other workflow Enter runs it and Shift+Enter says that it takes no text (the
   maintainer, 2027-01-01; `apps-of-6/axWorkflow.md`). What is selected in a window of a protected
   app is read only after a yes, asked first and starting on No, and a password field never gives its text.

## Windows

Every window, the hotkey window too: a menu bar, one part or two, a status bar; a dialog takes the place of the parts
while it is open. **Tab goes to the next part and Shift+Tab to the one before, and no other key does** (the maintainer,
2027-01-01): Ctrl+Tab has no use, and Alt with a number or a symbol is kept free for the maintainer, with no use anywhere.
In an editor's text Tab stays a key of the text; anywhere else in a window of one part it plays the edge sound (the
assistant's). A window come back to is where it was left.
Ctrl+M means Move in every window, and the looping sounds of axAI and axTerminal are on Ctrl+U (the maintainer, 2027-01-01).
In the fields of several lines of those two there is nothing to move: it is refused with the edge sound, and makes no line break.
F12 goes to what waits, Shift+F12 opens the list of notifications, F9 says the status, F1 lists the commands. A window adds nothing inside its parts.

- **Conversation** (axAI, axTerminal, axHelp): the read-only text that grows, and the field under it, where it starts. Enter
  sends, Shift+Enter makes a new line, Escape in the text goes to the field. axHelp's is opened by Ask in
  the field with a list that its key brings up from any program, and Escape in its field hides it, the user back where they were; when it needs a choice it asks with a question.
  In axTerminal the terminal's screen takes the place of both while a program has the whole screen.
- **Editor** (axEdit; axRead, read-only): one text, where it starts. A file always opens on its first line, and no line in
  a file is remembered (the maintainer, 2027-01-01).
- **Navigator** (axFile, axList, axVault, axSettings and others): a list in levels, and nothing beside it but in axFile.
  Right goes in, Left and Backspace go out, Enter opens the row, F8 reads its details as information. At the top Left
  plays the edge sound, and where the list is the one part Tab does too. In axFile the address field always stands
  above the list, a stop of its own (the maintainer, 2027-01-01): Tab and Shift+Tab go between the two, Alt+D and Ctrl+O go to
  the field, and Enter on a full path goes into that folder, on its first item. The keys of a row and of what plays are
  heard in the list alone. Ctrl+Space stays: in the list it adds or removes the bookmark of the row, in the address field
  that of the place its text names. A list has no modes.
- **Hotkey window** (axOpen, axClipboard, axVault's search over another program, axAI's conversations, the search of
  workflows, the field axHelp's key opens; axFile's bookmarks and axList's lists): its one part is the field with a list under it. Escape hides it, and the user is
  back in the program they came from. Listening for the key is a service beside it. In six of them Tab goes on to the next
  search and Shift+Tab to the one before, what is typed and the selected text going along: Programs, Bookmarks, Lists,
  Conversations, Workflows, Open windows (the maintainer, 2027-01-01; SPEC AX-8.11). Open windows shows axKit's windows,
  and of a protected app's window the app's name alone.

## Under the pieces

Three parts that nobody lands on. They are not new: a line is what today's code does, or what was measured asks for,
unless it names the maintainer. Which of today's lines are kept is the assistant's.

### The window base

For: what is the same in every window, written once.

1. NVDA says the window's title as it opens. The title is right before NVDA reads it, also when it changed while the
   window was behind.
2. Where the focus starts is set before the window is first shown, so that nothing else is read first.
3. A window that is to stay out of pictures of the screen is left out before anything else is done.
4. After a dialog, a small box or a dialog of Windows the focus is back where it was. The focus moves before what had it is
   hidden.
5. An Alt let go after an Alt chord, or carried in from another window, opens no menu. F9 works in an open menu too.
6. A window closes or hides only after its last words had their time (button 5).
7. A second start of an app that keeps one window hands over what it brings: the first answers at once, comes to the front,
   and does the work after.
8. Nothing in it waits for a disk, a network or another program.
9. The test of a key says which key reached the window and what it does there.

### The hotkey service

For: the keys that work in every program.

1. One process with no window holds every such key and opens the app's window (the maintainer, 2026-12-31). Each app's key
   has a switch in axSettings. It starts by itself after an update and after the computer started (the maintainer,
   2027-01-01).
2. It takes the keys first of all as it starts, and keeps them until it ends. A key pressed before the app is ready is kept
   and answered.
3. A key that Windows does not give, since another program has it, is said once, with its name.
4. When a key takes the selection or a picture of the program in front, that is read before any window of axKit shows. The
   same key pressed meanwhile is passed over. In a window of a protected app the selection alone is not: it is asked for
   first, and read after the yes ("The field with a list under it", 9).
   A picture is axHelp's alone; a window of axKit's gives its own, with what is
   private in it covered, and one of a protected app gives none (the maintainer, 2027-01-01).
5. The window is shown, then brought to the front, and then has the focus, in that order: otherwise NVDA says nothing. If
   the front did not come, it is asked for once more.
6. As the window hides, the program the user came from has the front again, and what is typed goes there.
7. Keys are sent into another program only when it is in front and Ctrl, Shift, Alt and the Windows key are up.
8. In a test it takes none of the user's keys.

### The event door

For: the one way to a sound and to the screen reader. The events are in `events.md`; this is what a piece may rely on.

1. A piece raises a kind of event and says what happened. It never plays a sound or speaks to NVDA itself.
2. Each kind has one sound or none, from one table, and says whether its words cut off what NVDA is saying or wait.
3. Words that wait and come close together are joined into one, since NVDA drops the second of two. Words that cut take
   along what still waited.
4. One key gives one sound. When the focus passes through several pieces, the last one's sound is heard, and none if the
   key made another.
5. In a window that is not in front the words are kept, and said once it is in front and NVDA has read where the user is.
   Every question and every message of a window behind another has its sound, every time.
   The window's button on the taskbar flashes, by one setting of axKit for every app, on at first. **No time decides any of
   it**; what stays by time is named: axFile's two waits of one second (`docs/axKit/apps-of-6/axFile.md`) (all of it the
   maintainer's, 2027-01-01).
   **A hidden window makes no sound and says nothing** (the maintainer, 2027-01-01). axInbox passes on its questions, its
   failures and that it is done: the sound and one short line with the app and the kind, nothing of what the window holds
   (`docs/axKit/apps-of-6/axInbox.md`). How that line reaches NVDA, which hears nothing from a program not in front, is open
   (`pieces-measured.md`, E4).
6. What a held Enter cut off is said again once the key is let go.
7. Words that still wait are dropped when what they are about is gone.
8. It never moves the focus or the caret.
9. The table says of each kind whether it is kept in the list of notifications, and whether its words end with the key that
   opens what waits ("The queue").

## Unlocking

One form wherever something encrypted is opened (the maintainer: "a single form with the password getting focus and then a
list of buttons for the various options. ctrl+enter has a default that is set in settings"): the password, where the
cursor is; then the ways to unlock, a list that is part of the form: for this once, for a time, for the session. It is a
form and no question, so one Enter on a way unlocks in that way (the assistant's). Ctrl+Enter unlocks in the way chosen in
the settings.

## The keys can be changed by the user

The maintainer: "some configurable key mapping that a user can tweak ... super simple to have loaded from a file ... so we
are just setting a default configuration". The table of keys is the default. One file of the user's own holds only what
they changed, a line for each: the command and its key. It is read as an app starts (the rest of this section is the
assistant's).

1. A line that cannot be read, names no command, or gives a key that is taken where both are heard changes nothing: the
   default stands, and the app says once which line and why.
2. F1, the menus and the guides' own lists of keys show the keys as they are, never the defaults.
3. Not changeable, since safety or finding the way out rests on them: Enter, Ctrl+Enter, Escape, Tab, F1, F12, Alt+F1,
   Alt+Shift+F1, Alt+F4, and the gesture of a grave alert. Shift+F12 can be changed: what waits is reached without it.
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

First of all, for the dialog: that its text and what NVDA says of the first answer or field are both heard whole, in that
order, with a short and with a long text, and that a key pressed meanwhile stops them.

Then, beside every line above, on a bare control:

- a held Enter as NVDA sends it on;
- the arrows between two buttons and in a field of one line;
- after quick arrows, the row the list rests on, and whether NVDA adds "not selected";
- Left and Right in an open menu, a submenu and the Context menu, with the bench's window in front, since a hidden desktop
  has no open menus;
- a menu item that is unavailable and still landed on;
- the caret at the start of a wrapped row, and Up and Down from there while text arrives;
- all of a wrapped line after Ctrl+Up and Ctrl+Down;
- the last words of a window that closes or hides, and the line of a queue in a window that was behind;
- how quick a very long text stays.

## What it changes in SPEC.md

| Rule | Today | Next |
| --- | --- | --- |
| AX-6.4 | Enter twice answers a question that arrived, one Enter a question the user opened; its list can take the focus | F12 goes to it; Enter twice, or Shift+Enter once, answers in every list of answers, and one Escape leaves |
| AX-8.6, in a list of answers | a letter goes to the answer that begins with it | a letter moves nothing and the question is read again |
| AX-6.4, a window with questions waiting | it closes and they are answered no | it does not close, and says how many wait |
| AX-7.4, AX-8.10 rule 5 | Enter presses the default button from most controls | Enter acts on the control alone |
| AX-7.11 | a button has no sound, a form's controls are silent between them | each has its sound |
| AX-8.6 | a field of one line has no edge | Up and Down play the edge sound |
| AX-8.10, the two modes | navigation mode in every field of several lines but a message field | in axEdit and the full editor (F11) alone |
| axChatCloud's FR-5, the conversation's letters | i, t, q, k, l, o, s of its own | the standard letters, and y, r, c, e, w, a, m, b, s, v, u |
| the item window | a second part beside the list | one list, and in axFile the address field above it |
| AX-8.18, F11 | word wrap in the editors | the full editor; word wrap is in the menu, with no key |
| AX-8.18, F12 and F6 | F12 goes to a line or a folder, F6 to the next pane | F12 goes to what waits, Shift+F12 opens the list of notifications, Ctrl+G goes to a line, F6 and Shift+F6 say when a file was saved and opened |
| AX-8.2, AX-8.14 | Tab, Ctrl+Tab and F6 go between parts, Alt with a number to a place | Tab and Shift+Tab alone; Alt with a number or a symbol is kept free |
| AX-8.13 | the looping sounds are on Ctrl+M | they are on Ctrl+U, and Ctrl+M is Move everywhere |
| AX-8.16 | ", selected" ends the row | name, state, details |
| AX-9, AX-10.2 | an unavailable command is passed over and left out | it is there and says why |
