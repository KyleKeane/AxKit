# The pieces: the specification of every primitive and component

What each piece of a window does, for the rebuild of release 6 (`plan.md`, steps 2 and 4). Worked out with the
maintainer, page by page, on 2026-12-31. **Decided, not built, and tried on the bench before it is final.** What a user
meets today is in `SPEC.md` and the guides; where this page says otherwise than `SPEC.md`, this page is what is built
next ("What it changes", at the end). "The assistant's" marks what the maintainer was shown and did not object to, or
has not been asked: theirs to change. What Windows and NVDA were found to do under each piece, with how each is proved,
is in `pieces-measured.md`: its rows bind as the lines here do. "(kept)" marks what today's axKit does, taken over from
its old pages on 2027-01-01 because it was learned in use; that it stays is the assistant's choice. Words between
single quotes are said or shown as they stand, and `PieceWords` has or gets a row for them.

## The rules of the layers

- Three layers: **primitives** (one thing the focus lands on), **components** (a fixed combination of primitives) and
  **windows**; an app is made of windows.
- The list is closed. A piece is added only when a screen cannot be made from what is here, and the maintainer says yes.
- A higher layer says only which pieces it holds, in what order, where the focus starts and returns, and what Enter and
  Escape do. It adds no key, sound or speech inside a piece, and works around no fault of a piece: the piece is mended.
- The specification comes first and the code after it. An abstraction stays only where a line here needs it. A known
  fault of today's piece is a line here that the new one must pass; nothing is mended before that.
- The ways of moving are a list in levels and a form, with the one field of one line for a name. A table or a graph
  comes only when it is essential. A form the user can set up is described in JSON and holds its data in JSON, never in
  YAML (the maintainer, 2026-11-21).
- The assistant names pieces and components, with the words most natural to it. The names of the apps are the
  maintainer's alone, and no rename of an app is proposed (the maintainer, 2026-12-30).
- What was tuned by ear under NVDA is never flattened as windows come onto one type: a window's keys before the
  control's, the list that must not ding, words said on the control with the focus, a window shown without taking the
  front, a menu filled as it opens. Each stays until the bench has heard what takes its place (kept).

## The three keys of every dialog

- **Enter acts on the thing the focus is on.** **Ctrl+Enter acts on the whole dialog. Escape goes back.**
- Enter never submits a form and never dismisses one (the maintainer: "it is used to engage with some controls").
- **An answer takes Enter twice, or Shift+Enter once**, in every dialog with a list of answers.
- In a window, outside a dialog, Ctrl+Enter is what that app's page says. No rule makes it the window's most frequent
  act (the maintainer, 2026-12-31).

### The two Enters

The rule of every dialog with a list of answers, whether it arrived or the user opened it. The maintainer, 2027-01-01: "no
delay. let us use the double enter for any choice dialog like we have in axchatcloud. with the shift enter acting
immediately ... it seems important that we just do this consistently for all choice dialogs".

1. **The first Enter charges the answer the list is on and gives nothing**: it says "Enter again answers:" and the answer.
   **The second, a new press, gives it.** No time is measured, before, between or after.
2. Any other key loses the charge, with its sound, and does what it does. Shift, Ctrl, Alt or the Windows key pressed
   alone keeps it, since Ctrl is the key that stops NVDA's speech. It is lost without a key as well: when the answer or
   a tick changes by a click or UI Automation, when the menu is opened or an item of it chosen, when the question is
   shown again or replaced, and whenever the focus leaves the list or comes back to it, whoever moved it, since NVDA
   says a question when the focus reaches it (kept). Where Escape both loses the charge and leaves, the sound of
   leaving is heard alone (the assistant's; "The event door", 4).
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
9. Every other way to give an answer, Space or Alt with its letter on a button and a click, goes through the same one
   gate and charges as the first Enter does. A press through UI Automation never answers what a program asked (the
   maintainer, 2027-01-01).
10. A question of the user's own command starts on a refusal too, the answer that loses nothing (the maintainer,
    2026-12-31).

## Primitives

Every primitive, but the row, the menu and the status bar: Tab enters and leaves it, it has a name, and it has a short
sound of its own as the focus lands on it from another ("The sounds"). NVDA says its name and kind; axKit adds no words to
that. The terminal's screen, kept from today, has its own keys. In all of them nothing but the user's own key moves the
user.

### Button

For: do one named thing, now.

1. Windows' own button, made in one place. The name says what it does, a verb first, never "OK" or "Yes" alone.
2. Enter or Space presses it, once for one press; a held key does not press again. Its repeats are told by Windows' own
   mark and passed over, for as long as it is held; a new press acts, and no key is held back for a time (the
   maintainer, 2026-12-19 and 2027-01-01). The bench proves it with NVDA first, which hides that mark in a text
   (`pieces-measured.md`, A1); if it cannot be held, the maintainer is asked then (the assistant's).
3. Alt with its letter presses it from anywhere in the same dialog. A plain letter never does. Alt with a letter that
   no button of the dialog has presses nothing, and the menu stays closed behind the dialog (kept).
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
   The sound plays as the user arrives on the row by a key of their own, a bookmark's too: never as its window opens or
   comes back (the maintainer, 2026-12-22), never when the window fills the list or moves a row itself, never for a key
   that changes the text or selects, and once for a heading that is wrapped over two rows (kept).
6. A state changed by the user's key: the new state alone is said, not the row again.
7. axKit never writes "not selected"; whether NVDA adds it to the new list is shown on the bench. A row
   that can be checked always says "checked" or "not checked".
8. A row that changes while the user is on it says nothing; it reads anew the next time.
9. A row that cannot be selected says why when the user tries. Where the window gives no reason of its own: 'Nothing to
   select here' (kept).
10. After the rows one more line may say what the list leaves out, such as files that start with a period. A command on
    it says that line (kept).
11. Selected is said of a row marked with Space, or with Shift and the arrows, and of no other. The row the arrows are
    on is the row the user is on (kept).
12. Right and Enter on a heading are refused: it says that it is a section and that Down goes into it. Enter in an
    empty level says that nothing is here, and the key that adds an item (the assistant's).

### List

For: move through rows and choose one, or several.

1. Entered on the row it was left on.
2. Up, Down, Home, End, Page Up and Page Down move. It never wraps. At an end: the edge sound, then the row again.
3. Left and Right play the edge sound, unless the window gives them a level to go into or out of.
4. A letter finds by name, more letters narrow, the same letter goes on, Shift goes back. None found: the edge sound.
   **The one exception is a list of answers**: there a letter moves nothing ("The two Enters", 7). The search starts
   after the row the user is on and goes round the end (kept). Every move but the search's own starts a new one, and so
   does a list filled anew. A space goes on with a name; Shift searches back only with a letter (the maintainer,
   2027-01-01).
5. Where several may be selected: Space, Shift with the arrows, Shift+Space, Ctrl+A, Ctrl+Shift+A, Escape.
6. After quick arrows the row it rests on is always heard. Hearing it twice is accepted, silence is not.
   **Not yet proven**: the bench shows whether it can be held.
7. When the list changes the user stays on the same thing and nothing is said. If it is gone: the first row after it
   that stays, and only where there is none the nearest before it. That row is said (the maintainer, 2027-01-01).
8. Empty: one row that says why.
9. The row shown, the row spoken and the row acted on are one row, after every key (a known fault). A row's number in
   the list is never taken for its place in the app's data: under a filter or a sort they differ, and a command acts on
   the thing the row stands for (kept).
10. What Enter, Delete and Context do is the window's or the component's. Where Delete deletes a row, Ctrl+Delete does
    the same (the maintainer, 2027-01-01). Both act on the selected rows where there are any, else on the row the user
    is on (the assistant's reading).
11. A right click selects the row under the mouse first, and opens the Context menu for it as the button comes up (the
    assistant's).
12. **The row the focus is on is filled with Windows' own selection colours, whatever the theme says.** While the
    keyboard is elsewhere it has an outline alone, in the theme's text colour of lists, an eighth of the row's height
    (`NumberTable`, RowOutlineShare), so that the eye sees where the focus will land. The field with the focus has a
    clear mark of high contrast. The same in every window (the maintainer, 2026-12-22).
13. A level that is slow to read is read beside the window. The list says that it is reading, and an answer that comes
    after the user went elsewhere is dropped and never fills the list. It is one piece, and sounds and behaves the same
    in every app (the maintainer, 2026-11-23).
14. Ctrl+Z takes a step back and nothing brings it forward again: a list has no Redo, which is a text's alone (the
    maintainer, 2027-01-01).

#### Selecting rows

1. One selected row is a selection, wherever the user has moved to since. A command for several rows gets them from the
   list in one call and in no other way, so that Delete never takes the row under the arrows while another is selected
   (kept).
2. Shift+Space selects every row from the nearest selected one to this one, and with none selected does what Space does
   (kept).
3. The keys that select many pass over a row that cannot be selected (kept).
4. Shift with a key that moves, onto or over rows that cannot be selected, moves as always and then says once why
   nothing was selected, with no sound and cutting nothing off; at an end the edge sound comes first. Where its range
   reaches no row that can be selected it is refused and nothing moves (kept).
5. The selection belongs to the level shown. Another level drops it; the same level read again keeps it on the rows
   still there. Only rows the list shows are selected, and one that a filter hides is selected no more, so that the
   count said and the rows acted on are the same (kept).
6. Rows can be selected only where a command of the window acts on several, so that nothing is selected that a command
   then passes by (kept).
7. Selecting is no step of Ctrl+Z. Space and Escape take a selection back (kept).

#### Moving rows

1. A row can be moved in every list whose order is the user's own, never in one of fixed order: Alt+Up and Alt+Down
   move the item within its section, Alt+Shift with them the whole section, and Ctrl+M moves it to a section the user
   chooses (the maintainer, 2026-12-31). In a list of another order, by name or by date, a move key moves nothing and
   says the order the list is in (kept).
2. **A move key that changes no order**, as on the first row moved up, plays the edge sound alone: nothing is written,
   Ctrl+Z gets no step, and no words are said (the maintainer, 2027-01-01).
3. An item never goes past a heading. The rows before the first heading belong to no section and stay first (kept).
4. The moved row stays the one the user is on, and one line says what moved and where it is now: 'Moved up: {name}, {n}
   of {count}', with 'in {section}' where the list has sections, and the same for down, to the top, to the bottom and
   for 'Section moved up' and its fellows (kept).
5. A row that is hidden, by a filter or a setting, keeps its place among the others when a shown row moves. A section
   that moves takes its hidden rows along and lands in front of the next heading, never between a section and its
   hidden rows (kept).
6. A row that takes no part in the order ends the rows that move: nothing moves past it or onto it. On it the move says
   why, in the app's words or as 'This row cannot be moved' (kept).

### List with settings

The list, but each row is on or off. Space turns the row on or off, Ctrl+A all on, Ctrl+Shift+A all off. There is no
selecting, so that Space means one thing in a list. After Ctrl+A or Ctrl+Shift+A one line is said, never each row: 'All
{count} checked' or 'None checked' (the assistant's). It is for checks the user adds to, such as an item's own; what is
on or off in a form is a check box (the dialog, 13).

### Read-only text

For: read what the user did not write, at their own pace, and take from it. A conversation, a help text and the words of
a question are all this.

1. Entered on the line it was left on. The arrows, Home and End are Windows' own; NVDA reads. The page keys are axKit's:
   a screen from the caret, and near an end the last row or the first and then the end itself. Windows' own
   page keys never reach the first or the last row.
2. Ctrl+Up and Ctrl+Down go by the whole line, with Shift by paragraph or heading. All of the line is heard, however
   word wrap shows it; whether NVDA says it or axKit is settled on the bench. A line is what stands between two line
   breaks. A paragraph is a run of lines with text up to a blank line, which is empty or holds only white space; in a
   text with no blank line between its lines each line is a paragraph. Ctrl+Down lands on the start of the next line,
   and on the last line on the end of the text; Ctrl+Up on the start of the caret's own line when it is past it, else
   of the line before; the paragraph keys the same way (kept).
3. Down on the last line and Up on the first play the edge sound.
4. A letter jumps to the next thing of its kind, with Shift to the one before, the same in every text: h a heading, 1
   to 6 a heading of that level, k a link, l a list, i a list item, t a table, q a quote, p a paragraph. None there: a
   sound and "No next heading". A conversation adds its own to these and changes none: y the user's messages, r each
   reply, c each piece of a reply, e errors, w what the AI did with a tool, a the questions it asked, m marks the line,
   b the next mark, Backspace back to the line before the jump; s the next system line, v puts the line or the
   selection into the message field as a quote, and u and then a kind's letter reads everything of that kind from there
   to the end, the line staying where it was (the maintainer, 2027-01-01). Where a line's number was on l, it is
   Ctrl+Shift+G alone, and Ctrl+G goes to a line (the maintainer, 2027-01-01). **A dialog's text is left out**: no
   letter jumps there, in information and in a form as in a question (the maintainer, 2026-12-31 and 2027-01-01). A
   letter that jumps gives its tick before anything is said; on a heading the heading's sound takes the tick's place.
   An arrow, and a jump with Ctrl, give no tick (kept).
5. Every other typed character plays the wooden bonk and does nothing more, in every read-only text. F7 reads it whole.
6. Selecting and finding as in every text. **Ctrl+C with nothing selected copies the whole line the caret is on**,
   however word wrap shows it; with a selection it copies that. Either way, and after Ctrl+X in a text that can be
   changed, one short line says the word, "Copied", then how the text begins and how much more there is (the
   maintainer, 2026-12-17; `NumberTable`, CopiedWords and CopiedCharacters). **In a protected app and in a password
   field the word is said alone**, never how the text begins, in this and in every other piece. Enter does nothing in a
   conversation too: it no longer takes a line into the field.
7. Where it grows, new lines go at the end and nothing is read again. The user's line stays theirs, also after the
   window was left and come back to. Feeding lines in is a piece of code of its own under the text. While text is
   selected new lines are still added below, and the selection and the caret stay as they are (the maintainer,
   2027-01-01).
8. When old lines are let go, the user's line is not among them.
9. Empty: one line that says why.
10. New lines never blank the window for a moment (a known fault).
11. A bookmark is a line of its own in front of the line it marks. A jump to it reads only the row it lands on, once
    (the assistant's).
12. A letter pressed as a jump is not spoken as a typed character (the maintainer's leaning, 2026-12-05).
13. Backspace steps back through the lines jumped from, one a press, each said as the line gone back to. With none left
    it says so, with the edge sound. The last 100 are kept (`NumberTable`, JumpsKept; the maintainer, 2026-09-19).
    NVDA's own two words before that line stay: removing them costs a delay and may break with a new NVDA (the
    maintainer, 2026-12-21).
14. A jump only moves the caret, and the row it lands on is read once, so that the next Down repeats nothing. Whether
    NVDA or axKit says it is settled on the bench (the maintainer, 2026-12-31).
15. Every text outside the editors always wraps, a dialog's, a field's and a conversation's, since a line past the
    window's edge there could not be reached. The editors alone may show a long line whole, a table or a line of code
    (kept).

### Field of one line

For: type or correct one short thing.

1. The name is an instruction ("Type the master password to unlock mine").
2. Entered by Tab with something in it, all of it is selected.
3. Up and Down move nothing and play the edge sound, unless a component gives them a meaning. (Windows would move one
   character.)
4. A pasted text of several lines goes in as one line, and that is said (the assistant's; what Windows does by itself
   is to be measured). It takes the place of the selection, is never sent, and the words are '{name} inserted on one
   line' (the assistant's).
5. Nothing is refused in silence. The one exception is a key that counts as held (button 2).
6. Hidden, for a password: the same field with one switch. What is in it is never read, copied or logged, but for one
   command of the user's own in the field, which says first that the password will be heard aloud and then plays it
   letter by letter (the maintainer, 2027-01-01). The letters are sounds axKit holds in memory, played as one and
   wiped; no speech engine, NVDA, file or other program gets the text. The command's key is not chosen. **The master
   password is typed twice**, when it is made and when it is changed, with that command in both fields; every other
   password is typed once. A hidden field is emptied as its dialog closes (kept).
7. What is wrong with it is said when the user goes on, never while they type; the focus comes back to it with the text
   still there.
8. Ctrl+C with nothing selected copies nothing in a field the user types in, of one line or of several, and says that
   nothing is selected (the maintainer, 2027-01-01).
9. That something was copied is said only when the user's own key in the field changed the clipboard: never for a cut
   that took nothing out, never for a copy that a program's message made, and never where Windows copied nothing, as
   from a password field (kept).
10. Page Up and Page Down go to the start and the end of the field, and play the edge sound when the caret is there
    already (kept).

### Text of several lines

For: write more than a line.

1. Tab leaves it, but in an editor's window, where Tab types a tab.
2. Moving by line, word, paragraph and page as in the read-only text, all of a wrapped line heard here too.
   In axEdit and in the full editor (8) alone Ctrl with a jump letter jumps; elsewhere Ctrl with a letter is the
   window's (a chat's Ctrl+I, Ctrl+K and Ctrl+P among them).
3. Down on the last line and Up on the first play the edge sound. A line break says "new line", behind a setting. It
   waits and cuts nothing, so that NVDA says the word just typed first, and it is said only when the key did put a line
   break in (kept). A paste is said wherever text is pasted (the maintainer, 2026-11-11).
4. Navigation mode is in axEdit and the full editor alone. Elsewhere Ctrl+Space plays the edge sound. A text of axEdit
   starts in edit mode, and the mode is never remembered between two starts, so that the user never finds a window that
   will not type. The mode is the text's own and stays while a dialog covers it. In navigation mode nothing changes the
   text: a typed character that is no jump, Enter, Alt+Enter, Backspace, Delete, paste, cut, undo and redo are refused
   with the edge sound and 'Navigation mode: press {key} to edit', and Ctrl+Enter sends or saves nothing (kept).
5. Nothing puts text in or moves the caret while the user types. Leaving, or something that arrives, loses nothing.
   Tabbed back into, the caret is where the user left it and the text is never selected whole; a standing test watches
   it (the maintainer, 2026-12-02).
6. No length limit is set. How quick a very long text stays is measured on the bench.
7. Saving, and whether a chat's message field sends with Enter, are the window's.
8. **The full editor: F11** in any such field, a chat's message field too, shows the same text over the whole window with
   navigation mode and the Ctrl jumps on. It is one text, never a copy, so nothing is lost either way; F11 or Escape goes
   back to the field, the caret where it was in the text. Enter makes a new line there, and nothing is sent or saved from
   it (the assistant's). It is built and proven on the bench with this piece (the maintainer's choice), so what it has
   is this piece's own and axEdit's window uses the same. F11 means this alone, as full screen in most programs: in
   axEdit and axRead, which are full size already, it plays the edge sound. **Word wrap is a command of the menu with no
   key**, the same in axEdit, axRead and the full editor.
9. A text without word wrap moves by one character at a time as the caret passes the edge, never in large jumps, in
   every text that can have word wrap off (the maintainer, 2026-11-30). Word wrap turned on or off keeps the caret
   where it was in the text (kept).
10. One Undo takes back a run of typing or of deleting, which ends after a pause of a second (`NumberTable`,
    UndoRunPauseSeconds). A paste, a command or a template is a step of its own. It says that it is undone, or that
    nothing is to undo (the maintainer, 2027-01-01).
11. Ctrl+M never makes a line break: it runs the window's command where a row of the table of keys gives it one, and
    plays the edge sound otherwise (the assistant's). The bench proves it.
12. Ctrl+Enter never reaches the text and puts no line break in. Where it has no use there, the edge sound (kept).

### Menu

For: find any command of the window, with its key.

1. Windows' own menu, read by NVDA. The same menus, in the same order, with the same letters, in every window. They are
   Session (S), Actions (A), Navigation (N), Context (C), Options (O), Window (W), axKit (K) and Help (H); Context
   follows the focus (the maintainer, 2026-12-16). Session holds the window and its access: the status, whether
   programs may ask this window, the permissions. New, open, save and export stand in Actions (the maintainer,
   2026-12-25). The order goes outward from the window's own work: Options is still about the app, Window and axKit
   lead out of it, and Help is last (kept).
2. Alt opens the bar; Escape goes back one level at a time, and then to where the user was.
3. **Left and Right never leave an open menu.** Right opens the submenu the user is on, Left goes out of one; otherwise
   nothing moves and the edge sound plays. On the bar itself, no menu open, they go along it. (Asked by the maintainer:
   "i stumble out of menus sometimes by accident".)
4. A command that cannot be used now stays, can be landed on, reads "unavailable" at its end, and choosing it says why.
   It is an ordinary item that carries the word and refuses; Windows' disabled state is not used, since the arrows pass
   over it.
5. Never deeper than menu, submenu, command. A submenu with nothing in it says so. The items of one submenu are of one
   kind where that can be (the maintainer, 2026-12-19). A menu of the bar with nothing in it says so as well, by one
   item that can be landed on: 'No actions here yet', 'Nothing to move to here yet', 'Nothing for the focus here yet',
   and in the lists 'No recent folders' and 'No recent files' (kept).
6. Context holds what can be done with the thing the focus is on. It acts as the keys do, on the selected rows where
   there are any, else on the row the user is on, and its first line says which. F2 and Enter always act on the row the
   user is on. It works on bookmarks too (the maintainer, 2026-12-19). With nothing to act on, one item says why:
   'Nothing selected' or 'A heading: nothing to act on' (kept).
7. Every item is a row of the table of commands.
8. A row of a recent list reads its number as its letter with a full stop, then the name, then the whole path, the same
   for files, folders and windows (the maintainer, 2026-10-18).
9. Every window's Help has one submenu named Resources, with r as its letter, which holds the window's links (the
   maintainer, 2026-12-30), and Send a report with its key F4 (kept).
10. An item is kept from running into its position number in speech by a pause that is heard and not seen: no full stop
    on the screen and no invisible character (the maintainer, 2026-10-18). A full stop on the screen stays only where
    the bench finds no clean way.
11. A submenu that lists things of the moment, recent files for one, is filled as it opens. Whatever reads it without
    opening it takes the same rows (kept; `pieces-measured.md`, MN9).
12. The groups of a menu are parted by separators, which NVDA passes over. A group has no heading item, which would be
    one more stop on every pass (kept).
13. The list of the apps that Ctrl+F1 opens is a menu, so a letter chooses in it, and a list's finding by a letter
    needs no second exception (the assistant's).

### Status bar

For: say how the window stands, when asked. F9 says it, in every window. It is no Tab stop and never speaks by itself.
F9 keeps its times in every app: axEdit says when the file was opened and when it was last saved, axRead when this copy
was read. In these two F6 says alone when the file was last saved and Shift+F6 when it was opened; in a window with no
file both play the edge sound (the maintainer, 2027-01-01). The most needed thing first, always in the same order. A
change that matters is an event of its own as well. F9 says the parts in their order as one line that cuts off what
NVDA is saying. An empty part is left out, and each part ends in one full stop so that they are heard apart (kept).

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
8. A question that arrives waits in the queue. It is told once, its sound and then its words, and F12 shows it over the
   program. The program is named from the process tree and never by the first word of the line; where that gives
   nothing it is 'a full screen program' (the maintainer, 2027-01-01).
9. Not done, as today: the mouse and the program's colours. Its rows never enter the conversation or its export.

## Components

### The dialog

One component for information, for a question and for a form. In place of what the window shows, never a second window.

1. Its shape: a text; then what is asked, which is nothing, a list of answers, or fields; then the buttons. A form's
   explanation and its disclaimer are that text, never a row or a field of their own, and never shortened away (kept).
2. **As it opens the cursor is on the first thing after the text**: a question's first answer, a form's first field.
   Where nothing is asked the cursor is in the text (the assistant's). **Information and a question are read in full. A
   form says its title and its first field alone** (the maintainer, 2027-01-01): F7 reads its explanation, and a
   warning in it is always read. Shift+Tab goes back to the text, F7 reads it again. **The riskiest line of this
   page**: a window does not decide in which order NVDA speaks. It is tried first on the bench, and if the order cannot
   be held the maintainer is asked, with the choices. What a report sends and to whom is such a warning (the
   assistant's). The text has no navigation mode.
3. **Enter**: on a text the bonk; on a button presses it; in a text of several lines a new line; on an answer the first
   press charges it and says "Enter again answers:" and the answer, and the second gives it ("The two Enters"); in a field
   of one line, and in a list that is one of a form's values, the edge sound.
4. **Ctrl+Enter**, from anywhere in it: sends the form, gives the answer the list is on, is done with the information. In
   a grave alert it does nothing, neither a yes nor a no (the maintainer, 2026-12-24).
5. **Escape** goes back, without a question but the one of 12. One press leaves a question and answers nothing, but in
   a grave alert (The queue, 8). What the user opened is closed and nothing is kept. What arrived stays in the queue.
   That holds for what an AI asks too: its question goes back to waiting (the maintainer, 2027-01-01). So Escape starts
   nothing. Where cancelling would itself act, the cancel is an answer of the list.
6. Closed, the user is back where they were.
7. Something missing in a form: said, and the cursor is in that field, all the rest as it was. It is one short sentence
   that says to type something first, with the refused sound, unless the window gives words of its own (the
   assistant's). **A confirming answer that needs a box checked first**, and it is not: the refused sound, and that the
   box is not checked is said; nothing else happens (the maintainer, 2027-01-01). Both are said whatever the setting
   Say why a command is refused, since without the words the dialog cannot be answered (kept).
8. An answer can take the user's own words (Other; a No with a reason). It puts a text of several lines in the list's
   place: Ctrl+Enter sends, Escape goes back to the answers, what was typed kept. Choosing Other says that Other was
   chosen, not the question again (the maintainer, 2026-12-31).
9. Several answers allowed: the list is a list with settings, Space turns an answer on or off, and the same two Enters send
   what is on. Shift+Enter and Ctrl+Enter send it at once.
10. While something long runs it shows how far it is; Escape cancels it and says so.
11. In a form Ctrl+Down and Ctrl+Up go to the next and the previous field, with the edge sound past the last and the
    first (the maintainer, 2026-11-23 and 2027-01-01). Finding a field by its name is wished and not decided.
12. A page of settings is a form too (the maintainer, 2027-01-01): what was changed counts when it is saved, and there alone
    Escape asks first, where something changed.
13. **In a form what is on or off is a check box, and a choice of one among several is a list of radio buttons** (the
    maintainer, 2027-01-01), a page of axSettings first of all. Space turns a check box on or off, the arrows choose
    among radio buttons, and both are Windows' own controls inside the form, no piece of their own; whether a landing
    on them has a sound is not chosen. An item's checks, which the user adds to, stay one list with settings (the
    assistant's). Right and Left on anything else in a form but a text play the edge sound (the assistant's).
14. Saving is an answer like any other, but it can fail. Where a question offers Save before a closing, a New or an
    Open and the saving fails or is cancelled, the closing, the New or the Open does not happen: a failure is said, and
    the window stays with the text and its changes (the maintainer, 2027-01-01).
15. Each answer of a list names the core of what is asked, so that it is heard on the answer as well; never a bare Yes
    (the maintainer, 2026-11-26). A question that confirms an act names the act and its target in one sentence (kept).
16. The number of an answer is said once: where the program under the window already numbers its answers, axKit adds
    none (the maintainer, 2026-10-22).
17. A failure of the user's own command with a reason of one line is said: the word Failed and the reason. A reason of
    several lines opens a dialog (the maintainer, 2027-01-01).
18. Nothing on a dialog's page changes by itself while the user is in it (the maintainer, 2026-12-04).

A dialog opened from a dialog takes its place, and Escape goes back one step (the assistant's).

#### Forms

1. A form is real controls in the order of Tab, never one list of fields with a row that sends. Such a form was tried
   for the report and withdrawn on 2026-11-14: it was not ready to type in, took too many steps, read too much aloud
   and buried the disclaimer. It is not built again.
2. A field of an item is read as its title, its type and its value, such as 'Due, date, 30 October 2026', and each type
   is set in its own simple way (kept).
3. Sending a form in which no value was changed writes nothing, and the words say so, unless the form is one that saves
   its document as it stands (the maintainer, 2027-01-01).
4. After a form of several fields was saved, Ctrl+Z takes back one field at a time, the last first, and says which (the
   maintainer, 2027-01-01).
5. A form that is left keeps nothing of what was typed, on the disk or anywhere. The title of a report is the first
   line of its words (kept).

#### An agreement

1. A dialog that needs an agreement is a form, since it holds a check box: the text, then the one box, then the
   buttons. Enter on its button or Ctrl+Enter confirms, and with the box not checked dialog 7 holds (the maintainer,
   2027-01-01).
2. The box of an app over another program says 'I understand that {app} is only an access layer, and that following the
   terms of {program} is up to me' (kept).
3. **No box that gives consent or costs privacy starts checked.**

#### While something long runs

1. Where the work cannot be stopped, as an install under way, Escape says so and stops nothing (the maintainer,
   2027-01-01).
2. Covered by another dialog, it comes back with its Cancel when the other is answered, and says where the work stands
   (the maintainer, 2026-12-14). If the work ended meanwhile it does not come back, and the end is said (kept).
3. Tab reads on. Every other key, Enter too, only says to press Tab to read more or Escape to cancel, and Enter never
   closes it. It is one shared piece (the maintainer, 2026-12-21).

#### The window's keys while a dialog is open

1. **F7, F9, the text size, Find in its text, F12 and Shift+F12 work. F1, F4, Ctrl+F1, F8, the menu and the window's
   own keys wait until it closes** (the maintainer, 2027-01-01).
2. Nothing that arrived, and no dialog a program raised, keeps the user from Alt+F1, Alt+Shift+F1 and the forms of
   permissions: there the user can always change who may ask (the maintainer, 2026-12-31).
3. Find works in a dialog's text: the small box takes the dialog's place, Find next brings the dialog back with the
   match selected and the cursor in its text, and Escape brings it back as it was (kept).

### The small box

It is no dialog: one field of one line, shown over the text or on the row, for Find, Go to line, a filter, renaming a
row and typing a new row's name. Enter does its one thing, Escape closes it, and the user is back where they were (the
assistant's). A chat's message field is no dialog either: Enter sends there.

1. **Go to line**: a number past the last line says how many lines the file has, and the field stays open with the
   number selected (the maintainer, 2027-01-01). A number below 1 goes to the first line. Anything that is no number
   says 'Not a line number', and the caret stays (the assistant's).
2. **A new row's name**: Enter on an empty name is refused with a line that says to type the title or press Escape, and
   the box stays. Escape, or leaving the box, removes the row, restores the selection and says so (the maintainer,
   2027-01-01).
3. Renaming a row to the name it has says that the name is unchanged; the box closes and nothing is written (the
   assistant's).
4. A word searched for in a text that is withheld from programs is withheld from them too, and is not offered in the
   next Find, which starts empty (the maintainer, 2027-01-01).
5. Find never minds the case of the letters. When nothing matches, the caret and the selection stay where they were. F3
   before anything was searched for opens Find (the maintainer, 2027-01-01).
6. Find goes round once at the end of the text, and the line is said with where it went round, from the top or from the
   end, in every text (the maintainer, 2027-01-01).
7. Where the focus leaves the box it closes and nothing is done, as at Escape (kept).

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
   and over, and nothing runs out of time. A program's request is held in the same way, until the answer, the end of
   the session or until the asker leaves.
4. An action that is held up says so when the user tries it: what it waits for, and F12. **A send is the same in every
   window** (the maintainer, 2027-01-01): the first is refused with the reason, the next opens what waits, and after
   the last answer the user is back in the field, the text and the caret as they were; nothing is sent by itself. Where
   a waiting message does go out right after an answer, both sounds are heard, the answer's and the send's (the
   maintainer, 2026-12-21).
5. Answered, the next one opens at once, with how many are left; after the last the user is back where they were. Back
   in the field, neither Enter nor Ctrl+Enter is taken until the key that answered was let go, so that the press that
   answered never sends what the field holds, in axTerminal a command (kept).
6. Escape leaves the queue and takes nothing out of it. The same one is first the next time.
7. The next one opens under the user's keys with the cursor on an answer and nothing charged, so that no press meant for
   the one before answers it ("The two Enters", 6). It is never held shut for a time (security record SR-38).
8. What a program or an AI asks starts on a refusal, and its caution is in its text. **The answers of a permission
   request are the same everywhere** and written in one place, `SPEC.md` AX-11.19: the two denies, then allow once, for
   this session, and for each of the usual times (the maintainer, 2027-01-01). A deny for the session stands in the
   list of notifications, and the user can take it back there. The grave alert keeps its own gesture and its own Escape
   (`SPEC.md` AX-11.20): Enter and Shift+Enter alone are a step of that gesture, and Ctrl+Enter answers nothing. Its
   own Escape is Escape twice, or Shift+Escape once, and it denies (the maintainer, 2027-01-01); a plain Enter says
   which gesture allows, and a deny there starts no quiet minute (kept). An AI's own command and an AI's request for a
   window command ask in the same way: one question, a list of answers with the window's text still readable, and the
   user is told when something would leave the window's bounds (the maintainer, 2026-11-13). Who asks is named by its
   program file and its process number, never by a window's title, which the program itself sets (kept).
9. A question taken back leaves the queue, and that is said if the user is in it.
10. **A window with questions waiting does not close** (the maintainer, 2027-01-01): it says how many wait and the key that
    goes to them. Windows ending the session closes it all the same, and the questions are then answered no.
11. An alert that comes while a form is open leaves the form as it is; the user comes back to the same field.

#### The word, the kind and the line

1. The kinds of what asks are named 'Question', 'Permission request' and 'Approval'; the last is a plan that an AI asks
   the user to approve (the maintainer, 2026-12-15).
2. Where nobody asks for anything the line is the word, what arrived and the key (the assistant's).
3. The user's word is said before what arrived by itself alone: never before what the user opened, and never before a
   failure that answers their own key, which has its sound and no word. The same failure shown later, after a wait or a
   run through axKit Tools, arrived and has the word (kept).
4. The word comes before the caution and takes nothing of it away (kept).
5. The kind is heard once: where a question's own first words say its kind, the line does not say it again (kept).
6. A window that a key from any program opened for one task answers the user's own key: its dialogs have their sound
   and no word. What an AI asks there has the word (kept).

#### The user's own action, told exactly

1. Something is the user's own only while the one message of their key, their menu pick, their click or the run of one
   command from the list of commands is handled in the window's thread. One place of the window base decides it (the
   assistant's).
2. What is shown after a wait, a post, a timer, the end of a program or an install, inside a message from another
   thread or program, or during a run through axKit Tools, arrived. So did a pick made for a program, and anything
   inside or just after a picker, a menu's own loop or a move by Windows (the assistant's).
3. What a dialog's own button or answer shows next, and what is shown after a dialog of Windows closed, arrived as
   well, since the key that closed it was that dialog's. It has no arrival sound (kept).
4. A question that a flow can bring, the closing question among them, arrived (kept).

#### The list of notifications

The list of notifications is opened by **Shift+F12**, in every window and at any time (the maintainer, 2027-01-01): what arrived
in this window, what waits and what is past. It is a dialog of information that holds the list above, where the cursor is.

1. Newest first. A row is the notification's words, its state, then its time.
2. Its state is one at a time: "waiting", it still needs an answer, read or not; "unread"; "read"; "resolved", answered or
   done; "outdated", it no longer applies.
3. Enter on a row that waits opens it, in one press: the list is no question. That press is no part of the two that answer
   it ("The two Enters", 6). Enter on any other row plays the edge sound, and Ctrl+Enter closes the list (the
   assistant's).
4. It is kept in the window's memory alone, written to no file, and gone as the window closes.
5. In a protected app a row holds no words of an item: a fixed sentence says what kind of thing arrived. The same holds
   in a window while something encrypted is unlocked in it. Which of the two a row has is settled as it arrives: words
   that may not be shown are never kept, so the row stays as it is after the lock. That something locked itself has its
   fixed sentence always (the assistant's). What is kept of a question about a program's request, in this list and in a
   report, is its name without what it would send, which may be the user's own typing (kept).
6. A short answer to the user's own key is no notification. Which kinds of event are kept is in the table of events.

### The field with a list under it

For: type a few letters and take the thing they find. The list of commands (F1), and the windows a hotkey opens. Shown
to the maintainer only by its name so far.

1. The cursor stays in the field. The list is the list above, but no Tab stop. Space types a space there, so no several
   rows are selected: the one exception to Space selects (the maintainer, 2026-11-22).
2. Typing narrows the list and goes to the best match, which is said after a short pause with how many there are.
3. Up, Down and the page keys move in the list, and Ctrl+Home and Ctrl+End to its ends; axKit says the row, since the
   focus is not on it. At an end: the edge sound, then the row again.
4. Enter takes the row. Escape closes and nothing is done; the user is back where they were. The list closes and the
   focus is back before a command runs, so that it acts where the user was. A setting turned this way says its new
   state (kept).
5. Nothing found: "No commands match" alone; what was typed, or brought along, is not said again (the maintainer,
   2026-12-21). Enter then says it again and closes nothing.
6. The order of what is found is one rule, the same in every such list. What is typed is trimmed and matched without
   regard to case or accents, and a row is found when it holds every typed word, in any order, in its name, its menus
   or its key. First the rows that start with the first word, then the rows with a word that starts with it, then the
   rest (the maintainer, 2026-12-21); within each, the list's own order, in axOpen the program started most. No list
   and no search of axKit finds by likeness of spelling. axHelp alone may mend a request, and a mended request is
   always shown before it runs (the maintainer, 2027-01-01).
7. Choosing a file or a folder is this piece as well: Enter on a folder goes into it (the assistant's; the place picker
   of `plan.md`). A name that is no folder yet can be chosen where files are moved: it is made as a folder, and Ctrl+Z
   removes it again while it is empty. Choosing a name under which a file exists asks before it is written over,
   starting on No, since no undo brings the old file back (the maintainer, 2027-01-01).
8. Where a row can be deleted Ctrl+Delete deletes it; Delete deletes a letter in the field (the maintainer, 2027-01-01).
9. Opened from another program with something selected there, it says what it brought. In every such search Shift+Enter
   does the special thing with the selected text, Ctrl+N makes something new from it, and Ctrl+C only copies, never a
   password; where nothing fits, it says so (the maintainer, 2027-01-01; SPEC AX-8.11). On a workflow that uses the
   selected text Shift+Enter with nothing selected asks for the text in a field, and Enter with something selected runs
   nothing, says why and names Shift+Enter; on any other workflow Enter runs it and Shift+Enter says that it takes no
   text (the maintainer, 2027-01-01; `apps-of-6/axWorkflow.md`). What is selected in a window of a protected app is
   read only after a yes, asked first and starting on No, and a password field never gives its text. What it brought
   stands in the field as one line, selected whole, so that typing replaces it (kept; `NumberTable`,
   SelectionInFieldCharacters). The app that is to receive the text of a protected app opens with that question, and
   the question explains the risk (the maintainer, 2027-01-01).

#### The list of commands

1. It holds commands alone, in every app, never the rows of the window's list and never the recent files: a row is
   found with the filter or by typing its first letters (the maintainer, 2026-11-23). The built-in workflows of the app
   stand in it as its commands do.
2. It is made whole from the commands and the workflows, never written by hand. The rules of the keys are heard at the
   top of each app's guide, which is made in the same way (the maintainer, 2026-11-26; where they stand is the
   assistant's).
3. A row says the command's name, then its menu and submenu, then its key, then 'checked' where it is. The rows stand
   in the order of the menus. Separators, and items that only open a submenu, are left out (kept).
4. The field is named 'Search commands' and the list 'Commands, {count}' (kept).
5. F1 waits while a dialog shows. From an open menu it closes the menu first (kept).

## Windows

Every window, the hotkey window too: a menu bar, one part or two, a status bar; a dialog takes the place of the parts
while it is open. **Tab goes to the next part and Shift+Tab to the one before, and no other key does** (the maintainer,
2027-01-01): Ctrl+Tab has no use, and Alt with a number or a symbol is kept free for the maintainer, with no use
anywhere. In an editor's text Tab stays a key of the text; anywhere else in a window of one part it plays the edge
sound (the assistant's). A window come back to is where it was left. Ctrl+M means Move in every window, and the looping
sounds of axAI and axTerminal are on Ctrl+U (the maintainer, 2027-01-01). In the fields of several lines of those two
there is nothing to move: it is refused with the edge sound, and makes no line break. F12 goes to what waits, Shift+F12
opens the list of notifications, F9 says the status, F1 lists the commands. A window adds nothing inside its parts.
There are four types of window. A screen that is a form and nothing else, which the table of windows names Form, is a
dialog of a form in place of the parts, and no fifth type.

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

#### Every window

1. A check proves for every window of every app that the focus comes back where it was. A setting for the place an app
   starts in is wished for every app, with axFile as the model, and not decided (the maintainer, 2026-12-22).
2. Ctrl with a number is the window's own numbered action, and Ctrl+Shift with it the reverse. No number key works from
   another program (the maintainer, 2027-01-01).
3. Close all windows closes each window as Alt+F4 does: each asks what it would ask, and a window with questions
   waiting stays and says so ("The queue", 10). No program runs it (the maintainer, 2026-12-30, for the last).
4. The steps to a goal are counted from the part a window starts on: the field of a conversation or a hotkey window,
   the text of an editor, the list of a navigator (kept).

#### The conversation

1. An error is also a line in the text, beside its entry in the log, the status and the dialog. A settings file that
   could not be written is such a line as well (the maintainer, 2027-01-01).
2. A shutdown or a sign-out while an AI works in axAI or a command runs in axTerminal is held, and the user is asked:
   stop it and shut down, or stay. A window with nothing running closes without asking (the maintainer, 2027-01-01).
3. The field and the band over it are tinted where the theme says system, light or dark as Windows is, so that a
   sighted helper tells the field the user types in from the text above it (kept).

#### The navigator: filter and sort

1. **Every list of a navigator can be filtered and sorted** (the maintainer, 2026-11-22 and 2026-12-21). Filter, Clear
   filter and Sort by stand first in Options and in the list of commands, with no key. A list of items never filters as
   the user types.
2. A filter looks at a row's name alone, without regard to case. A text with * or ? is a pattern over the whole name,
   so that Ctrl+A after it takes every entry of one kind (kept).
3. A heading stays while a row under it passes, and its own name is not looked at. It says how many it holds in all,
   also while a filter shows fewer (the assistant's).
4. Under a filter the list's name says the filter and how many rows are shown, after the level's own name and count.
   Setting one says that name and the row landed on. Where nothing passes, the one row is 'No names contain {text}'
   (kept).
5. A filter belongs to the level shown: another level drops it, the same level read again keeps it. A thing made while
   a filter hides it is made and said, and not shown (kept).
6. Every navigator has two orders, the list's own and by name, and an app may add orders of its own. By name is
   Windows' natural order, 2 before 10; rows that hold others come first; a heading keeps its place and the rows under
   it are ordered among themselves. Choosing one says 'Sorted by {order}', and the user stays on the same row (kept).

#### The navigator: lines over the list

A few lines of keys may be shown for the eye over a list. They never take the focus, are no stop for Tab, let clicks
through, and nothing is said as they come or go (the maintainer, 2026-12-21).

#### The hotkey window: showing and hiding

1. It opens on the screen of the program the user was in (the assistant's).
2. Its field is empty each time it is shown, with two exceptions: after a start that failed the typed text is kept, and
   a selection brought from the program in front stands in it, all selected (the maintainer, 2027-01-01).
3. Its own key, pressed while it is in front, hides it, as Escape does (the maintainer, 2027-01-01). Escape hides it at
   once, whatever the field holds, and never clears the text first (kept).
4. It hides as well when the user goes to another program, as the Start menu does, and the front stays with that
   program. It stays up for the screen reader's own windows, for a picker of its own and while a dialog is open (the
   maintainer, 2027-01-01).
5. As it hides, a dialog of its own that is open is closed unanswered and the words still waiting are dropped. At the
   next showing its field is entered afresh, so that the landing sound is heard every time. A question that arrived
   goes on waiting (the maintainer, 2026-11-24).
6. No such search is more than one level deep, so all of them are one experience, the AIs with their conversations
   included (the maintainer, 2027-01-01).

## Under the pieces

The shared parts that nobody lands on. They are not new: a line is what today's code does, or what was measured asks
for, unless it names the maintainer. Which of today's lines are kept is the assistant's.

### The window base

For: what is the same in every window, written once.

1. NVDA says the window's title as it opens. The title is right before NVDA reads it, also when it changed while the
   window was behind. A title says what is open first, a folder's or a file's name, then the app's name alone, then the
   full path, parted by a comma and a space, and then the permissions, 'Permissions: {mode}' (the maintainer,
   2026-11-26). With nothing open it starts with the app's name; a thing with no path has no third part; a path that is
   its own name is said once; a text with no name yet is a thing open; and a change of the title is not spoken (kept).
2. Where the focus starts is set before the window is first shown, so that nothing else is read first.
3. A window that is to stay out of pictures of the screen is left out before anything else is done. It is done again
   whenever Windows makes the window's handle afresh. Where Windows refuses, the window opens all the same, in the
   pictures, and says so once (kept; `pieces-measured.md`, WB15).
4. After a dialog, a small box or a dialog of Windows the focus is back where it was. The focus moves before what had it is
   hidden.
5. An Alt let go after an Alt chord, or carried in from another window, opens no menu. Every key that needs no
   selection and no caret works while the focus is on a menu (the maintainer, 2026-11-24): F1, F4, F12, Shift+F12 and
   the text size. The menu closes first and the key runs once it has, still as the user's own action, since nothing
   opens over an open menu. F9 says the status and leaves the menu open (kept).
6. A window closes or hides only after its last words had their time (button 5).
7. A second start of an app that keeps one window hands over what it brings: the first answers at once, comes to the
   front, and does the work after. What a run through axKit Tools hands over joins no list of recent things (kept).
8. Nothing in it waits for a disk, a network or another program. A window that starts on what it remembered looks at a
   remembered path only when it is on a drive of this computer: a share that is away would hold the window back in
   silence. A path the user gives at a start is their own ask, and is opened and looked at off the window's thread
   (kept).
9. The test of a key says which key reached the window and what it does there. More under "Testing a key", below.

#### Starting and closing

1. An app starts very fast: a start of many seconds is not accepted, and a start is measured to find what slows it (the
   maintainer, 2026-12-20). Every start of a window writes one line of its times to the log, numbers alone. Each mark
   is one look at a clock kept in memory, and nothing is written before the window is idle, so that measuring slows no
   start (kept).
2. Before its window opens each app gives Windows an application id of its own. Without it the taskbar groups every app
   as one program, and the Windows key with a number reaches the wrong window (kept).
3. An app that cannot start on its command line does not start and says why with the usage text, in a message box of
   Windows, since there is no window yet. A protected app logs it and shows no message, which could repeat the
   arguments (the assistant's).
4. After a failure nobody planned for the app keeps running if it can: the failure is logged and shown as an error in
   the window, with its kind and the log's place. On a background thread it is logged and nothing is shown (the
   assistant's). Before a window exists it is a message box (kept).
5. A window does not ignore an Alt+F4 that was already held as it got the focus: it is left as it is (the maintainer,
   2026-11-15).
6. A window's place and size are written as it closes, and nothing else is; one that was never seen writes none. A kept
   place that is no longer on a screen is fitted into the screen it shares the most with; on no screen at all, Windows
   places it (the assistant's).
7. When a window loses the front the log gets one line. The name of the program that took it is written only while
   Detailed log is on; else the line says no window, or a program that has ended (the assistant's).
8. The window keeps the name of every command run, by a key, a menu, the list of commands, a script or axKit Tools, and
   never what the user typed. It leaves the computer only inside a report the user sends, and a protected app's never
   does (the maintainer, 2026-11-25 and 2026-11-26).

#### The look

1. A window follows Windows' theme, high contrast and fonts, and lets the font be set. When the font grows the parts
   keep their share of the window, with word wrap and scroll bars (the maintainer, 2026-10-14).
2. At a limit of the text size the size is said again, with no refusal sound. Windows text size clears family, size and
   bold at once. A font family that the computer lacks falls back to Windows' own, unsaid (the assistant's).
3. The window base paints every control from the theme by the control's kind; an app writes nothing to have the theme.
   It does so before the window's first paint, again when a dialog opens or the field's place changes, whose controls
   are new, and at Reload theme (kept).
4. When a window comes to the front and the theme's file was written since it was read, the window reads and paints it
   again, in silence. The file's one stamp is looked at, and nothing is watched in between (kept).
5. What is set back to system is painted as the control is with no theme, and painted again when Windows changes
   between light and dark. The two colours of the caption work on Windows 11 alone; on Windows 10 they do nothing, and
   the log says so once (kept).

#### Testing a key

1. The command is Test a key, under Help, in every window's menu and list of commands. It has no key of its own, and
   waits while a dialog shows. A workflow of axSettings uses it to change a key and test it (the maintainer,
   2026-11-15; the place is the assistant's).
2. **While it runs nothing is carried out**: no command, no character, no move, no menu, and Alt+F4 closes nothing. A
   click on the menu bar is no key and passes a guard that looks at keys alone, so the mouse is held as well (kept).
3. One press is said once, and a held key's repeats say nothing: the key's name as the table of keys names it, a colon,
   and the command that key would run where the focus is, or what the piece itself does with it. The test never
   guesses: with no row it is '{key}: no command of this window' (kept).
4. Ctrl, Shift, Alt or the Windows key alone is named once, as it is let go with no other key pressed since. In a
   combination the combination alone is said. A character that comes with no key press is said as 'a character sent
   without a key press' (kept).
5. **Plain Escape ends it and does nothing else** (the maintainer, 2026-11-15); a window that Escape hides stays.
   Shift+Escape is a key of its own and is said. The test ends as well when the window is no longer in front, is hidden
   or closes, and when a dialog opens in it. Every end but the closing window's says 'Key test ended'. The focus, the
   caret, the selection and the text are as they were (kept).
6. A key that is not said did not reach the window. NVDA's input help, NVDA+1, says whether NVDA saw it. axKit's own
   keys from any program are not said either, since Windows takes them first (kept).
7. A step of a workflow that names a command waits while the test runs, as at a dialog (the assistant's).

#### The opening sound

1. It is played before anything else of the opening, once: as the first thing a start does, before the window is made;
   at a key from any program, before the window shows; and as a hand-over arrives. No other sound cuts it off (the
   maintainer, 2026-12-21 and 2027-01-01).
2. Where a window of axKit starts an app, that window plays the short mark at once and tells the new process so by its
   environment, never by a guess of time; the new process plays the app's figure alone. A start from Windows plays both
   (kept).
3. None for a start that shows nothing, for a hand-over that leaves the window where it is, or when a window only gets
   the focus back (kept).

### The hotkey service

For: the keys that work in every program.

1. One process with no window holds every such key and opens the app's window (the maintainer, 2026-12-31). Each app's
   key has a switch in axSettings. It starts by itself after an update and after the computer started (the maintainer,
   2027-01-01). It starts by itself after an install as well (the maintainer, 2027-01-01). Once the user turned Start
   with Windows off, only the user's own hands turn it on again, after an update too.
2. It takes the keys first of all as it starts, and keeps them until it ends. A key pressed before the app is ready is
   kept and answered. Before the keys it takes its one place, so that no two processes ever hold them (kept).
3. A key that Windows does not give, since another program has it, is said once, with its name. It is said who has it:
   one held by another command of axKit can be taken over, and that command is left without a key; one held by another
   program cannot, and another key is chosen (the maintainer, 2027-01-01).
4. When a key takes the selection or a picture of the program in front, that is read before any window of axKit shows.
   The same key pressed meanwhile is passed over. In a window of a protected app the selection alone is not: it is
   asked for first, and read after the yes ("The field with a list under it", 9). A picture is axHelp's alone; a window
   of axKit's gives its own, with what is private in it covered, and one of a protected app gives none (the maintainer,
   2027-01-01). It waits for the selection a second and a half at most; then the window opens with nothing taken (the
   assistant's; `NumberTable`, SelectionWaitSeconds). A key pressed again while its first press still works plays the
   refused sound alone (kept).
5. The window is shown, then brought to the front, and then has the focus, in that order: otherwise NVDA says nothing. If
   the front did not come, it is asked for once more.
6. As the window hides, the program the user came from has the front again, and what is typed goes there.
7. Keys are sent into another program only when it is in front and Ctrl, Shift, Alt and the Windows key are up.
8. In a test it takes none of the user's keys.
9. A key acts once for each press: Windows is asked to send no repeats while it is held (the maintainer, 2027-01-01).
10. The text selected in another program reaches the app as a window message to its window, never on a command line.
    Where the window is not there yet the text waits in memory until it is, and a later press replaces it (the
    assistant's).
11. Nothing is read from a field of another program that does not say whether it is a password field. A field is read
    only when it says that it is none, and that is asked before any text is read (the assistant's).
12. An app started by its name, from axOpen or the Start menu, always opens empty: only the keys that are for it take
    the selection (the maintainer, 2026-12-24).
13. A key for any program is refused, each time with its reason, when it has none of Ctrl, Alt and the Windows key,
    when it is outside the named list of keys, and when it is Ctrl+Period (the assistant's).
14. A key held for every program is lost to every other one: Word and Outlook lose larger and smaller font on
    Ctrl+Shift+Comma and Ctrl+Shift+Period. The key's switch in axSettings gives it back (kept).

#### When the process that holds the keys does not answer

1. A start that finds the process running asks it and waits for its answer (`NumberTable`, StartWaitsForWindowSeconds
   and StartWaitsForAnswerSeconds). Where it answers, the second start ends by itself (kept).
2. Where the place is held and nothing answers, the old version still ending after an update or another copy of axKit,
   a start that shows nothing waits for the place and does not end. One that ended at once left nobody holding the keys
   (kept).
3. A process that hangs is said to the user, never passed over in silence, since its keys are dead. A message box of
   Windows, as no window is there, asks: '{name} is running but does not answer. End it and start again?', with Yes and
   No, starting on No. No, Escape and closing it change nothing (kept).
4. Could it not be ended (`NumberTable`, EndedCopySeconds): '{name} could not be ended, so it was not started again.
   Sign out of Windows and in again, or end its AxKit.exe in Task Manager, then start {name}.' (kept)
5. A start at sign-in asks nothing, since nobody asked for anything. A start in a test asks nothing either: it ends,
   and the log says why (kept).

### The event door

For: the one way to a sound and to the screen reader. The events are in `events.md`; this is what a piece may rely on.

1. A piece raises a kind of event and says what happened. It never plays a sound or speaks to NVDA itself.
2. Each kind has one sound or none, from one table, and says whether its words cut off what NVDA is saying or wait.
3. Words that wait and come close together are joined into one, since NVDA drops the second of two. Words that cut take
   along what still waited. The wait runs from the first piece and is never begun again, so that a steady trickle of
   words is still said (kept; `NumberTable`, SpeechGapMilliseconds).
4. One key gives one sound. When the focus passes through several pieces, the last one's sound is heard, and none if
   the key made another. One key is told by the turn of the window's thread that handled it, never by a time, which
   would silence the landing of a second key pressed right after (kept). **The one exception**: on a row that is both
   selected and a bookmark the click and then the bell are heard (the assistant's).
5. In a window that is not in front the words are kept, and said once it is in front and NVDA has read where the user
   is. Every question and every message of a window behind another has its sound, every time. The window's button on
   the taskbar flashes, by one setting of axKit for every app, on at first. **No time decides any of it**; what stays
   by time is named: axFile's two waits of one second (`docs/axKit/apps-of-6/axFile.md`) (all of it the maintainer's,
   2027-01-01). **A hidden window makes no sound and says nothing** (the maintainer, 2027-01-01). axInbox passes on its
   questions, its failures and that it is done: the sound and one short line with the app and the kind, nothing of what
   the window holds (`docs/axKit/apps-of-6/axInbox.md`). Until the bench shows another way, that line reaches the user
   as a notification of Windows with one fixed sentence, which stays in Windows' centre until the user clears it (the
   assistant's; `pieces-measured.md`, E4). Where the louder call from behind is on, it is heard in place of the sound
   of what arrived and never with it (the maintainer, 2027-01-01). A notification of Windows is shown only from the
   desktop in front, so a check on a desktop of its own shows none (kept).
6. What a held Enter cut off is said again once the key is let go. That is the newest words given since the key's first
   press, the words alone, once. If nothing was said, a dialog says its text, and elsewhere the refused sound plays
   once. Another key, or a fresh Enter, ends the wait and nothing is said (kept).
7. Words that still wait are dropped when what they are about is gone.
8. It never moves the focus or the caret.
9. The table says of each kind whether it is kept in the list of notifications, and whether its words end with the key that
   opens what waits ("The queue").

#### More on the words

1. axKit says nothing of its own on a plain arrow key: the screen reader says what the user landed on (kept).
2. The user's own navigation wins: the speech of what arrives gives way to it (the maintainer, 2026-09-19).
3. A copy that fails because another program holds the clipboard: one short line that it could not be copied and to try
   again, with the failure's sound, the same in every window (the assistant's).
4. An answer that is empty, such as no changes, is an answer: words with no refused sound (kept).
5. Who ran a command for a program and the command's own words go out as one notification: a separate one would be cut
   off by the command's interrupting words. A refusal's sound sounds for a program's run as for the user's key (kept).
6. Words that a setting leaves unspoken are still in the record of what the window said, marked as not spoken (kept).

#### More on the sounds

1. An event is raised whether or not its sound is on. A setting silences the sound alone, and the record, the list of
   notifications and every other part still learn what happened (the assistant's; `events.md`, EV-11.5).
2. A chime clears what is queued and plays at once. The small ticks and bells wait and cut nothing, each skipped while
   its own is queued. Nothing cuts a window's opening sound (the maintainer, 2027-01-01).
3. With no sound device, or when the device goes away, that is logged once and axKit stays silent; what is said goes
   on. When a write to the device fails the device is closed, and the next sound opens the current one (the maintainer,
   2027-01-01).
4. While something waits a moment behind the saving of a lasting yes, the soft sound of work in the background plays
   from the start of the wait to its end, with no words and no threshold of time (the maintainer, 2026-12-22).
5. In a test no sound is played: each is recorded by its name for the checks, and the user's own sound files are not
   read (the assistant's).

### The settings store

For: every setting, read and saved in one way. Its inheritance and its two switches are in `plan.md`, "The settings
store".

1. **A file that cannot be read** is copied aside before the defaults are used, and the error names the copy. An older
   copy is never overwritten: the new one has its date and time in its name (the maintainer, 2026-12-21). Nothing is
   written over the unread file.
2. **A value that cannot be read** takes the default of its row and is named once at each start; every other value of
   the file is used. It stays in the file untouched: every save writes it back as it is, and only the user's own change
   of that setting replaces it (the maintainer, 2026-12-14).
3. A file read in part counts as read: changes are saved to it. It is copied aside once, as the user left it, and not
   again while that copy is there (kept).
4. **Every save is one change**: under a lock the file is read as it is now, the one change is made on it, and it is
   written whole or not at all. What another window saved meanwhile is kept (kept).
5. A setting that is a list is saved whole: where two windows change the same list, the later save wins. Where windows
   add entries one by one, a permission, a count, a kept conversation, the save adds or removes that entry in the
   file's own list, so that no other window's entry is lost (kept).
6. A setting this version does not know is written back as it was, so that an older copy of axKit never drops what a
   newer one added. One that axKit itself retired is taken out at the next save (kept).
7. A setting is written at the moment it is set. Every failed save is logged with its reason, and a window that closes
   says nothing about it (kept).

### The one-file library

For: writing a file the user or axKit depends on. What it is beyond this is in `plan.md`, "The one-file library".

1. The new file is written beside the old, flushed to the disk and read back, then put in the old one's place; never
   written in place. If that fails the file stays as it was, and the new one stays beside it, marked as new (the
   assistant's).
2. A failed save names the user's file, never the one beside it (kept).

### axKit Tools

For: what an AI or a program may read and run in a window. All of it is in `mcp.md` and the tables of permissions and
refusals.

1. In the window it is one door of the window base, and no piece of the screen. What it raises arrives, and waits in
   the queue ("The queue", 3).
2. The window that receives a program's request tells the user of it, always as coming from axKit Tools; never the
   sender.

The protected store is in `apps-of-6/axVault.md`, "Databases", and its form of unlocking is below. The adapter, the one
place that speaks to an outside program, is in `events.md`, section 4.

## Unlocking

One form wherever something encrypted is opened (the maintainer: "a single form with the password getting focus and then a
list of buttons for the various options. ctrl+enter has a default that is set in settings"): the password, where the
cursor is; then the ways to unlock, a list that is part of the form: for this once, for a time, for the session. It is a
form and no question, so one Enter on a way unlocks in that way (the assistant's). Ctrl+Enter unlocks in the way chosen in
the settings.

1. A forgotten master password means that what it encrypted is lost. Nobody has a second way in, and the form in which
   the password is made says so (the maintainer, 2026-12-31).
2. Nothing locks by a hidden clock: a time is a choice the user made in the form or in the settings (the maintainer,
   2026-12-31).
3. Where Windows locks and an encrypted file locks with it, its unsaved text is kept: it is written encrypted beside
   the file with the same password, and offered at the next unlock. Where Windows gives no time it is still lost (the
   maintainer, 2027-01-01).
4. Where axHelp or a run asks for an unlock, the form names the length asked for, and it opens in that app's own window
   after the user's own key there (the assistant's).

## The keys can be changed by the user

The maintainer: "some configurable key mapping that a user can tweak ... super simple to have loaded from a file ... so we
are just setting a default configuration". The table of keys is the default. One file of the user's own holds only what
they changed, a line for each: the command and its key. It is read as an app starts (the rest of this section is the
assistant's).

1. A line that cannot be read or names no command changes nothing: the default stands, and the app says once which line
   and why. Where the file names a command twice the first line counts, and the second is said in the same way (kept).
   **Of a key that is taken where both are heard it is said who has it** (the maintainer, 2027-01-01): one held by
   another command of axKit can be taken over, and that command is left without a key; one held by another program
   cannot, and another key is chosen.
2. F1, the menus and the guides' own lists of keys show the keys as they are, never the defaults.
3. Not changeable, since safety or finding the way out rests on them: Enter, Ctrl+Enter, Escape, Tab, F1, F12, Alt+F1,
   Alt+Shift+F1, Alt+F4, and the gesture of a grave alert. Shift+F12 can be changed: what waits is reached without it.
4. No program, AI or workflow writes the file through axKit.

A key is tried in one order: the window's own keys of the moment, such as a rename box's, then the command that has the
key where the focus is, then the piece in focus (kept).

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
3. The two lists sound alike, and the two fields. What comes to the user rises in tone. What goes away falls. The rule
   holds for new sounds; five older sounds that break it stay as they are, kept by ear (the maintainer, 2026-12-21).
4. A sound file in the sounds folder, named as a sound, replaces the built-in one, from the next start of a window.
   Removing the file brings the built-in back, and a menu command opens the folder (the maintainer, 2026-11-24).
5. A sound is distinct enough to be heard while the screen reader speaks. One that speech swallows is too soft (the
   maintainer, 2026-12-20).
6. A new sound is chosen by the maintainer's ear from candidates, each played with a spoken name before it and heard
   beside speech, again as often as they ask (the maintainer, 2026-12-20).
7. A window whose app has no figure of its own plays the voice of its type after the mark (kept).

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
- a second press of Enter right after the first, on a button and into a dialog, with NVDA: it acts, and a held one does
  not ("Button", 2);
- Ctrl+M and Ctrl+Enter in every field of several lines: no line break;
- the sounds of selecting, heard: the word beside the sound, one sound for a whole range, the click before a bookmark's
  bell, the clicks on Space;
- the question at a background process that really hangs, which no check has proved.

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
