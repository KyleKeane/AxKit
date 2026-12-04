# NVDA manual test plan

The files for this plan are in `manual_tests/axClaude`, made and reset by `.\manual_tests\prepare.ps1 axclaude`; its `_main.md` says which folder or file each section uses.

Start NVDA before the app. Use the default NVDA settings unless a step says otherwise. Note the app build, the Claude Code version (`claude --version`) and the NVDA version at the top of each run.

Each step says what to do and what NVDA must say or do. A step fails if NVDA says nothing, says the wrong thing, or the caret ends up somewhere else.

## Corrections from the automated run (2026-10-23)

The scripts in `tests/scripts/axClaude` follow this plan; where the plan and the app or Claude Code 2.1.309 disagreed and
the app follows its spec, the plan's step reads as below.

- 4.10: the Find notice's Tab order follows the screen, the field above its text: from the field, Tab reaches the text,
  then Find next and Cancel; Shift+Tab from the field reaches Cancel.
- 4.11: before the comment is sent, Alt+2 returns to the copied line (FR-2.9); once it is sent and Claude replies, the
  conversation's caret has followed the newest line, since the focus was not there (FR-3.3).
- 4.9: in a wrapped paragraph Down moves by row, not to the next paragraph; Ctrl+Down moves by the whole line, Ctrl+Shift+Down by paragraph.
- 5.5, 6, 8.4: Claude Code 2.1.309 refuses `sleep 20`; ask for `ping -n 20 127.0.0.1` and allow it at the permission question.
- 7.5: arguments that match no preset select Custom in New session (FR-8.6).
- 12.6: `/tasks` with nothing running lists only "Close (Escape)"; since 2026-10-24 it is a notice (FR-2.11).
- 12.20: Escape is held for a second like the other answering keys; press it after the trill has ended.
- 12.21: `/permissions` is a screen with tabs now; reach the "Not sent, Claude asks" guard with a question instead.

## 26. Claude Code over its stream, the default (docs/axClaude/stream-mode.md, 2026-11-17; first in this plan since the gate G0, 2026-12-01)

The stream feeds every new axClaude window since the gate G0 (2026-12-01), so this section comes first; its number stays
26 so that the record and the other documents still find it. Sections 1 to 25 are the screen's, the way back: a window
the screen feeds, opened after Options, "Feed axClaude from the screen (the way back)" is checked (step 18 below). The
hearing of this section is owed (the gate G1 of `docs/axChatLocal/claude-code-source.md`). The stand-in scripts `37-stream-turn.txt` to `44-stream-same-question.txt`, `50-stream-choices.txt`,
`51-stream-older.txt`, `55-stream-refused-why.txt` to `59-stream-plan.txt` play recordings of Claude Code's
real stream through the stand-in of `tools/AxAutomate` and need no Claude Code; with `--nvda` every expected line must
be spoken by NVDA too (`.\nvda-pass.ps1 axClaude` runs them). The live scripts 48, 49 and 52 need Claude Code signed
in. What they cover, to be heard once by ear in a real conversation as well (SM-10.5), in a new window on a folder of
your own (written whole for stage 8 on 2026-11-26; steps 9 to 13 are the first round of
the must-build list, `stream-mode.md` section 13, steps 14 to 16 the second):

1. The folder's question (script 40, 41): "Start Claude Code in this folder?" with its text. Enter: nothing starts,
   F9 says "Claude: stopped", and the conversation says that Claude Code was not started. Ctrl+Shift+R asks again;
   Tab to "Start Claude Code", Enter: "Ready", and F9 says "Claude: ready" with the mode.
1a. The yes remembered (CC-D5, 2026-12-01; script 41): close the window and open the same folder with the stream
   again: no question, "Ready". Session, "Forget this folder's trust": "Trust of <folder> forgotten: Claude Code asks
   again before it starts there over its stream"; Ctrl+Shift+R asks the folder's question again. The same item on a
   folder not trusted says so with the edge sound.
2. A turn (script 37): a message, "Sent", the reply's words when Speak replies is on, "Done". The conversation has
   "# Input 1", the message, "# Output 1 Reply from Claude" and "claude:" with the reply; h, i, o, c and t land as
   with the screen. Whether a reply with Markdown reads well as it is.
3. A tool call (script 40, 41): "Claude asks to use" with the tool and what it is about, then "Asked by Claude, an
   AI: read the explanation before you allow it", then "1. No". F9: "Claude: waiting for your answer". Down to
   "Explain what Claude asks to do", Enter: a text that starts with who asks, that it can be wrong and that axKit
   checked none of it, then the tool and each part of the call; Enter closes it and the list is still there. Each
   answer ends in the call's tool and target, with ", and more" where the command has more than its first three
   words ("1. No, Bash ping -n 2, and more"). "Yes, once": "Sent: 3, Yes, once", and the
   turn goes on to "Done". "No": "Sent: 1, No", and the call's line reads "tool error:". "Yes, and do not ask again":
   the conversation keeps "System: You allowed Claude to use Bash without asking for the rest of this session".
   Two calls of one tool about one file (script 44): the second is asked anew, its list on No. A call that comes
   while a list of the window's own shows (Choose the model) takes the list's place and is asked as any other; Enter
   pressed at once on its list does nothing, and a second later it answers (script 62). A command of two lines:
   every answer ends ", and more", as the title does. Whether the
   question is too long to hear every time, and whether the answers are the right ones (section 12, point 3).
4. Claude's own questions (script 42): "Question 1 of 2:" and the question, the answers by number, "Other" last.
   Other: "Sent: 4, Other. Your words next", a field "You chose Other. Your answer"; Escape goes back to the list;
   words and Enter: "Sent:" with the words, "Next question". A question with several answers has check boxes:
   Space ticks, Enter sends. After the last answer the conversation holds "User answered Claude's questions:" and a
   line for each question with its answer, as with the screen, and Claude's reply is not read with them.
5. The interrupt (script 43): Ctrl+I on a waiting question says "Cancelled" and the turn goes on; Ctrl+I
   while Claude works says "Interrupted", F9 says "Claude: ready", and no "Done" is said. With nothing running:
   "Nothing to interrupt".
6. The mode key and what only a screen takes (script 38): Ctrl+P says the next mode, "accept edits on", and
   F9 has it. Send queued messages now, the Send key items and Ctrl+O say "Send queued messages now is not yet supported in axKit", "Send key is not yet supported in axKit" and "Ctrl+O is not yet supported in axKit". Enter in the
   empty message field says "Nothing to send". Whether that one sentence is the right one (section 12, point 4).
   Choose the model and Choose the effort (script 50): a list of the window's own, "Choose the model. 1. Default
   (recommended)", the model in use marked; Enter says "Sent:" with the name, and the conversation gets "you: /model"
   with the name and Claude Code's line under it; Escape says "Cancelled" and sends nothing.
   A fast run of arrows (script 82, bundle AX-7.14, K3): in Choose the model, hold Down until the last answer, then
   hold Up to the first, and press Down four times as fast as you can: the last answer NVDA reads is the one the list
   rests on, never the one before it, and none is read twice. The capture add-on's log (axkit-nvda-speech.log) has a
   "focus" line for every focus NVDA took, the last on the resting answer.
7. The end and the way back (script 39): when Claude Code ends by itself, "Claude stopped"; when that is within
   seconds of its start, a notice "Claude Code ended right after its start" offers "Open with the screen"; Escape
   stays. Options, Developer, Say the event sources: "Source: the stream. Claude Code runs." and the numbers.
8. The conversation from before (script 51, live 52): close the window and open the folder again:
   "# Input 1 from previous session", the message, "# Output 1 from previous session Reply from Claude" and the
   replies stand before "Ready", and nothing of them is spoken. Then the same folder with the screen (Options, "Feed
   axClaude from the screen (the way back)" checked, new window): Claude Code's own conversation shows the same exchange; and back to the stream: it goes on with it.
9. "No, and tell Claude why" (script 55, SM-7.4): ask Claude to write a file. The list says "1. No", then Down:
   "2. No, and tell Claude why" with the call's tool and target. Enter: "Sent: 2, No, and tell Claude why. Your words
   next", and a field named with the question and "You chose No, and tell Claude why. Your answer". Escape: back to
   the list, on "1. No". Down, Enter, type "Write notes.txt instead", Enter: "Sent:" with the words; Claude's reply
   follows the words (it writes notes.txt, or asks for it), and the conversation has "System: You refused Claude's
   use of Write and told Claude: Write notes.txt instead". Whether "Your words next" and the field's name say enough.
10. A typed command of the screen alone (script 56, SM-5.8): type `/hooks`, Enter: "/hooks is not yet supported in axKit",
   and `/hooks` stays in the message field; Enter again says it again and sends nothing. The same for `/rewind`.
   `/tasks`: the field is emptied and F8's words are said, "Nothing runs in the background"; `/help` opens Keyboard
   shortcuts; `/login` opens the notice that offers the screen. `/compact` and `/context` are sent as before, and
   `/goal` says "Done. No goal set." with its usage (script 88). Type `/probe-word`, Enter: "Not
   sent: Claude Code takes no command /probe-word. It would go to Claude as a message. Enter again sends it so";
   Enter again: "Sent", and Claude answers it as a message. A path (`/tmp/notes is empty`) is a message at once.
   Whether the new kind of moment wants a sound (it has none: `not-with-source`, docs/axKit/earcons.md class 2).
   Whether "is not yet supported in axKit" is short enough (scripts 56, 88; SPEC.md FR-16.7). Alt+O, Q, A (Answer from a
   list): "Answer from a list off, for windows the screen feeds; not used with the stream"; Alt+O, Q, A again puts it
   back. Whether the words are short enough.
11. A typed ! line (script 56, SM-5.9): type `!dir`, Enter: "Not sent: over the stream a ! line is no shell command.
   It would go to Claude as a message. Enter again sends it so", with the refused sound; Enter again: "Sent", and
   Claude may ask to run it with its own tool, a question like step 3.
12. Signing in (SM-6.2; script 56 plays it with the stand-in, and a typed `/login`): type `/login`, Enter:
   the notice "Sign in to Claude Code" says "You are signing in to Anthropic through Claude Code; the account and its
   terms are between you and Anthropic" first, then what the sign-in does, on "Sign in to Claude Code"; Escape (Not
   now) closes it and the field is empty. Signed out (not to be caused on purpose), a start says "Claude Code is not
   signed in" with the same words; Enter opens the browser and "Signing in to Claude Code" waits, Escape stops waiting
   and "Not signed in" is heard; signed in in the browser, "Signed in", then "Ready".
13. The copy from the Microsoft Store (SM-9.6; only on a computer with the Store's copy installed): Options,
   "Feed axClaude from the screen (the way back)" is a plain item; Enter says "The copy of axKit from the
   Microsoft Store cannot start Claude Code over its stream yet, so every axClaude window is fed from the screen",
   and a new window is fed from the screen whatever the setting says.
14. What a tool printed (script 57, SM-4.11): ask Claude to run `seq 1 12` (or `dir`) with its shell tool. With Speak
   replies on all lines, the reply is said with "Done" and nothing of what the command printed. In the conversation,
   t to the tool line, then Down: the first three lines of the output, then "… +9 lines" (the count of the rest);
   a command that printed nothing has Claude Code's own line for it. p does not stop on output lines that follow the
   tool line. Whether three lines are the right number, and whether the rest should be readable with a key.
15. Choose a conversation to resume (script 58, SM-8.5): New session, "Choose a conversation to resume", Enter, and
   the folder's question if this window has not asked it: a list "Choose a conversation to resume", newest first,
   each item a date, a time and the first words of the conversation's first message; F9 says "Claude: starting".
   Escape: "Cancelled", the conversation says that no conversation was chosen and Claude Code was not started, F9
   "Claude: stopped"; Ctrl+Shift+R asks again. Enter on a conversation: "Sent: 1," and its name, its earlier part
   stands in the conversation before "Ready", and Claude knows what was said there. In a folder with no earlier
   conversation: a line says so, and a new conversation begins.
16. Plan approval (script 59, SM-7.7): Ctrl+P twice, "plan mode on"; ask for a small plan. The question: "Claude has a
   plan and asks to carry it out", "Written by Claude, an AI: read the whole plan before you approve it. Approving
   lets Claude carry it out", then the plan; "1. No, keep planning, and tell Claude what to change". "4. Read the whole
   plan" opens a text that starts with who wrote it, that it can be wrong and that axKit checked none of it, then the
   plan; Enter closes it and the list is still there. "1": a field, your words, Enter: Claude plans again and asks
   anew, and the conversation keeps "System: You sent Claude's plan back to keep planning and told Claude:" with your
   words. "2. Yes, and manually approve edits": "Sent: 2,", "manual mode on", and Claude asks before its edits; "3.
   Yes, and use auto mode": "auto mode on", and Claude goes on without asking where auto mode allows it. The
   conversation keeps "You approved Claude's plan," and the plan. Whether the plan is too long to hear as the
   question's name, and whether the order of the answers is right.
17. By ear alone, in a real conversation: that Claude Code's questions come as fast as with the screen; that a long
   command or a file's whole content can be read in the explanation with the arrow keys; that the status bar and
   the music follow a turn; and your own use in daily work, now that the stream is the default (`stream-mode.md`
   SM-10.5 lists what to try).
18. The way back (script 37, SM-9.1): Options, Right Arrow past the submenus: "Feed axClaude from the screen (the way
   back)", a check item, not checked, outside every submenu; Developer no longer holds a switch of the source. Enter:
   "Claude Code's screen, from the next axClaude window. This window keeps the stream". A new window on a folder is fed
   from the screen (Say the event sources names the screen's sources, and Claude Code's own `/config` opens). Options,
   the same item again: "Claude Code's stream, from the next axClaude window", and the next new window is the stream's
   again. The choice holds after axKit is started again.

## 1. Startup and focus

1. Start the app on a folder that has never been used with Claude. NVDA reads the window title (`<folder>, axClaude, <full path>`), then "Message to Claude edit multi line", and no description.
2. Ctrl+Tab: "Conversation read only edit multi line", then the current line.
3. Ctrl+Tab again: the message field.
4. F6 twice, then Ctrl+Shift+Tab twice: as steps 2 and 3.
4a. Alt+2: as step 2. Alt+2 again: "Conversation" only, the caret does not move. Alt+1: the message field. Alt+1 again: "Message to Claude". Alt+3: the newest "# Output" line, focus in the conversation ("No response yet" before the first reply). Navigation menu, Conversation while the conversation has the focus: NVDA reads the conversation control again, because the menu gives the focus back. No menu opens and Windows makes no sound for Alt and the number, in the field as in the view; the menu bar stays closed when Alt is let go.
5. Tab from the message field: the conversation. Tab again: the message field. Shift+Tab: the conversation, Shift+Tab again: the message field. The same with a question's list in the field's place, and never a hidden control.
6. Alt: the menu bar opens; Left and Right move across Session, Actions, Navigation, Context, Options, Window, axKit, Help; each item reads its name, mnemonic and shortcut. In Options, Right Arrow opens Sounds, Speech, When Claude is done, Questions, Text, General and Developer as submenus, and nothing of axClaude's own stands outside them but "Feed axClaude from the screen (the way back)" (section 26, step 18); in every menu a mnemonic letter chooses one item at once, never cycling between two. Escape closes it. In Navigation, Message field reads "Alt+1", a pause, then "1 of 9", never "Ctrl+11 of 9"; the same for Conversation and Latest response.
7. NVDA+End: the status bar, "Claude: ready | manual mode on" (or the current state) followed by the project path. Never "No status bar found", whether the window is maximized, sized to the work area or small. Later, once Claude has named the session (the name follows the mode), make the window narrow and press NVDA+End: the state, the mode, the session name and the full path are all read, even though the path is cut short on screen.

## 2. Dialogs and plain conversation

1. With Options, Questions, "Answer from a list" off for steps 1 and 2 (section 12 step 1 covers the same start at the defaults), and focus in the conversation, read the trust prompt with Down Arrow: "Permission Required: Accessing workspace", the folder path, the `y.` and `n.` options and "Enter y/n:".
2. Ctrl+Tab, type `y`, Enter: "Sent". Within a few seconds: "Done" or "Claude asks" (a second startup dialog may follow; answer it).
3. Type `What is 2+2?`, Shift+Enter, `Answer in one line.` NVDA reads the new line as you type. Enter: "Sent" with a short low note, within a moment (it is said when the message's Enter goes, once Claude Code shows the message on its prompt row, D33); the field empties and keeps the focus. Then "Responding" with a rising chime, then "Done" with three falling notes. A message of five screen rows and more is sent the same way; "Not sent yet" must never come. Type a second message and press Enter at once after the first: it goes after the first, each with its own "Sent", never joined to it on Claude Code's row (D33, one message in flight). A message sent while Claude works ("Queued") must never be followed three seconds later by "Claude's prompt row still shows a draft" (D33, a message is in flight until Claude Code has taken it: Claude Code's row is bare again once it queues it). Send `/clear`, then a message at once: neither comes back, and the message is not joined to anything (the seventh review of 2026-11-27, K1; script 77 on the stand-in). Send `/permissions`: the screen opens and nothing comes back into the field (the eighth review of 2026-11-28, M-A; script 79). A message whose Enter Claude Code drops twice (rare in its first seconds) is never given back: "Claude's prompt row still shows a draft after your Enter", and Enter in the empty field sends it (scripts 73 and 78); the same is said when Ctrl+I comes while the row still shows the draft, the next message is then never typed onto it nor empties it, and Ctrl+Shift+R writes the message out with "may not have taken it" (the ninth review of 2026-11-29, H1; script 80); after a question drawn over the draft, it is said once the row shows it again (M2; script 78). Send a message with a tab in it (pasted from a table): it goes, with no "Not sent yet" (M1). With a message on its way, Alt+F4: "Close axClaude?" says the message would be lost; Escape keeps the window. With text in the field, Ctrl+Shift+R while a message waits: after the restart the conversation says "Not sent: Claude stopped before it took your message" with the message in it, and the field still holds your text.
4. Ctrl+Tab, Shift+O: "# Output 1 Reply from Claude". Down Arrow: a blank line, then Claude's reply. Up Arrow from the marker: a blank line, "Answer in one line.", "What is 2+2?", "# Input 1". No line starts with "you:".
5. `i`: "No next input". Shift+I: "Input 1 heading level 1".
6. Ctrl+Tab. Up and Down in the empty field: NVDA says "blank", nothing is put into the field and axClaude says nothing.
7. Page keys in the field. With one line typed: Page Down and Page Up read that line again, nothing else happens. Type five short lines, Ctrl+Home: Page Down reads the fourth line, then the fifth, then the fifth again; Page Up reads the third, then the first, then the first again. End reads nothing new and Home returns to the start of the line; Ctrl+End puts the caret after the fifth line and Ctrl+Home before the first. The app says nothing for any of these. Ctrl+A, Delete.
7a. Line and paragraph keys in the field (bundle AX-8.19). Type `one`, Shift+Enter twice, `two`, Shift+Enter, `three`, Shift+Enter twice, `four`: three paragraphs, the second of two lines. Ctrl+Home, then Ctrl+Shift+Down: "two" said once, then "four", then the edge sound at the end of the message. Ctrl+Shift+Up: "four" (its start), then "two", then "one", then the edge sound. Ctrl+Down from "two": NVDA reads "three". Alt+Enter on "two": "New line 5", the cursor on an empty line under "three"; Ctrl+Z takes it out. Ctrl+A, Delete.

8. Help, Keyboard shortcuts: in the shortcuts text, Page Down moves a screen of lines and Page Up back; Ctrl+Shift+Down says the next section's heading line ("## Message field", "## Conversation"), Ctrl+Shift+Up the one before; Escape closes the notice.
9. With two exchanges in the conversation, type `/clear`, Enter: "Sent", then "Conversation cleared". Ctrl+Home: the first line is "System: Conversation cleared by /clear; the previous one stays on disk, and /resume brings it back", with nothing above it and nothing below it; the status bar's session name is gone. Send a message: its block is "# Input 1" again and the reply follows under it; `h` from the top stops at that heading with no blank line before it.

## 3. Reading while output arrives

1. Ask for a long answer ("Write 40 numbered lines"). Ctrl+Tab at once and read the header lines with Up and Down while Claude streams.
2. The caret never moves on its own; NVDA never starts speaking incoming lines; Down Arrow continues from where you were.
3. After "Done", Alt+3: "# Output 2 Reply from Claude", focus in the conversation. Alt+1, then Alt+3 again: the same line. Down Arrow: the blank line, then the first reply line.
4. Ask for one long paragraph ("Write one paragraph of 300 words with no line breaks") and Alt+2 at once. Press Down until you reach the line Claude is still writing, then keep pressing Down every second or two while it grows. Each press reads only text you have not heard yet, starting with a whole word; when nothing new has arrived, NVDA re-reads the last row. `l` on any of those pieces: the same line number. After "Done", press Up to the paragraph's first row, then Down through it: it reads in screen rows, and once you have moved to another line and back, Enter copies it as one line and Ctrl+S saves it as one line.
5. Selection: on a reply line, Shift+Down twice: "selected" and the text of each row. Ctrl+C: "Copied"; Alt+1 and Ctrl+V in the message field: the two rows. Alt+2, Escape: "Selection cleared", and Down reads the row after the one the selection started on; Escape again: the message field. Ask for a long answer, Alt+2 at once and select a row with Shift+Down while Claude writes: the selected text stays as it is (Shift+Down again extends it by the next row, never by changed text) until a plain arrow key, after which `l` shows that the conversation has grown. Ctrl+Shift+End, then Down: "unselected" and the last row; the conversation is usable as before.

## 4. Headings and quick keys

1. Ask for a markdown answer with two `##` headings and a bulleted list.
2. Ctrl+Home, then `h` repeatedly: the "# Input" and "# Output" line of each exchange, spoken without the hash and followed by "heading level 1", and Claude's headings followed by "heading level 2", in order. Shift+H goes back. `1`: only the markers.
3. `2`: only Claude's level 2 headings. `3`: "No next heading level 3". Options → Text → Markers in the text off: `h` still says "Input 1 heading level 1", Up and Down read "Input 1" without the hash, the caret stays on its line, and an exported conversation keeps `# Input 1`; on again.
4. `p`: the first line of the next paragraph (a line with text after a blank line, or a `claude:` line), read out; Shift+P goes back. Past the last one: "No next paragraph". After a turn with several tool calls, `o` to its output marker and then `p` repeatedly: each of Claude's short messages between the tool calls is a stop, although no blank line sits in front of it, then each paragraph of the final reply; the tool lines and their output are not stops, even after a blank line, and Ctrl+Alt+P from the output marker reads the same stops without them.
5. `o` / Shift+O, `r` / Shift+R (the same lines as `o`), `i` / Shift+I, `c`, `t`, `e`, `d`, `s`: each announcement matches SPEC.md §6.4.
6. Escape in the conversation: the message field has the focus and nothing was sent (the status still says "ready").
7. Ask for a reply longer than the window ("Write 60 numbered lines"). After "Done", Ctrl+Tab: the newest line. Page Up: a line about one screen higher, once per press, up to the first line, which then repeats. Page Down: one screen at a time down to the last line, which then repeats. The app says nothing itself; NVDA reads each line once.
7a. On the same reply, `o`: its output marker. Ctrl+Shift+Down (the paragraph key since 2026-11-30, bundle AX-8.19; Ctrl+Down goes by line): the first reply line, which follows the blank line under the marker. The numbered lines have no blank line between them, so the next Ctrl+Shift+Down goes past all of them to the next "# Output" marker, or to the end of the conversation when there is none, and once more plays the edge sound. Each line reached is said once by axClaude, NVDA adding no "selected". Ctrl+Shift+Up: back to the first reply line, then to the output marker, then to the paragraph before it. On the markdown answer of section 4 step 4 (two headings and a list), Ctrl+Shift+Down stops where `p` stops: each heading, each paragraph, the list. Ctrl+Down on a long wrapped reply line goes to the next line whole, NVDA reading it. These keys are not jumps: Backspace afterwards goes back to the line before the last quick key, not to where Ctrl+Shift+Down started.
8. `l`: "Line 37 of 120" or similar. Ctrl+Home, `l`: "Line 1 of 120". Ctrl+End, `l`: the last number equals the total. Arrow keys read only the text, never a number.
9. Ask for one paragraph of about 400 words with no line breaks. Read it: it is one line (Down Arrow from its start goes to the next paragraph or the done line, and `l` before and after differ by one), not fragments that end mid-sentence.
10. Ctrl+F: the Find notice takes the place of the conversation, in the same window: "Text to find edit" and no new window title; Shift+Tab reaches its text, "Enter: Find next. Escape: Cancel." Type a word from the paragraph, Enter: the notice closes, focus is in the conversation, NVDA says the line with the word. F3: the next line with the word, or the same line with "From the top" in front when it is the only one. Shift+F3 goes backwards ("From the end" after a wrap). Ctrl+F: the field holds the previous word, selected; type `zzqqx`, Enter: "Not found: zzqqx" and the caret stays. Ctrl+F, delete the text, Enter: "Type the text to find" and the field keeps the focus; Tab: "Find next button", Tab: "Cancel button", Tab: the field again, nothing else. Alt: the menu does not open. Escape: the notice closes and the focus returns to where it was. F3 in the message field works too and moves the focus to the conversation.
11. On a reply line press Enter: "Line 12 copied" (the number `l` reports), then NVDA reads the message field, focus is there, and Up Arrow reads `_ start of comment on the copied line _`, above it the text on its own line, `Line 12 of 120:` and `_ start of copied line from conversation history _`. Down Arrow back to the empty last line, type a comment, Enter: Claude answers about the quoted line. Alt+2: the conversation caret is still on the line you copied. Enter on the long paragraph from step 9: the whole paragraph is copied as one line.
12. Ctrl+Home, `h` three times, `p` twice: Backspace reads "Back to" and the line before the last `p`; four more Backspace presses walk back to the first line; one more: "Nothing to go back to". Page Down, Backspace: back to the line before the page. Enter on two more lines with text already in the field: each block is separated from the text above by one blank line. Send it: the message appears in full between "# Input n" and "# Output n Reply from Claude", with its blank lines and marker lines, and no "you:" row anywhere.
13. On a reply line press `m`: "Bookmark 1 added"; the caret stays (Up Arrow reads "Bookmark 1", Down Arrow the line again). On a reply line further down, `m`: "Bookmark 2 added". Ctrl+Home, `k`: "Bookmark 1, " followed by the first bookmarked line; `k`: "Bookmark 2, " and the second; `k`: "No next bookmark". Shift+K: "Bookmark 1, …" again; Down Arrow reads the bookmarked line; `m` there: "Bookmark 1 removed", and Up Arrow now reads the line that was above the bookmark. `k`, then `m` on the "Bookmark 2" line itself: "Bookmark 2 removed". On the long paragraph from step 9, `m`, then Up Arrow: "Bookmark 3" sits above the whole paragraph, and Down Arrow reads it as one line still. Ctrl+Tab to the message field, Ctrl+K: the focus moves to the conversation and "Bookmark 4 added" is said for the line the caret was on. Navigation menu: Bookmark this line, Next bookmark and Previous bookmark do the same as `m`, `k` and Shift+K. Ctrl+S: the saved file holds the "Bookmark" lines in place.
14. Alt+3, then Ctrl+Alt+P: the paragraphs of the newest reply, from the "# Output" line to the end, in one piece with a pause between them, long paragraphs whole and a bulleted list entire, not its first item alone; the caret has not moved (Down Arrow reads the blank line under the marker). Ctrl+Alt+H: its headings, each with its level. Alt+1, then Ctrl+Alt+C: the "claude:" lines from the caret's conversation line on, the focus still in the field. Ctrl+Alt+K: each bookmark with the line it marks. Ctrl+End, Ctrl+Alt+P: "No next paragraph". Ctrl+Home, Ctrl+Alt+P, then Control: NVDA stops at once. Ctrl+Alt+O: the "# Output" lines from the caret's line on, "# Output 1 Reply from Claude heading level 1" and so on. Ctrl+Alt+L and Ctrl+Alt+M: nothing.
15. Ctrl+End, then Shift+I: the last "# Input" line; Shift+H: the last heading. Ctrl+Shift+Enter, Ctrl+K and Ctrl+Shift+R still do their own jobs (Send queued messages now, Bookmark this line, Force Claude to restart); Ctrl+Shift+O: nothing; F1: the command palette (bundle AX-10; Ctrl+Shift+P until 2026-11-26).

## 5. Permission mode, prompts and interruption

1. In the message field, Ctrl+P: focus stays, NVDA says the new mode ("manual mode on" or similar), F9 says the same. Ctrl+P until the mode you started with comes back.
2. With Options, Questions, "Answer from a list" off (section 12 covers it on), ask Claude to create a file. If a permission prompt appears: "Claude asks". Alt+2, Ctrl+End, then Up Arrow to the "Permission Required:" line; Down Arrow: the numbered options and "Enter selection".
3. Type `1`, Enter: "Sent", then "Done" when the tool finishes.
4. Ctrl+O once, on an idle prompt and again while Claude works: "Ctrl+O is off. For tool output, start with --verbose" Each time the conversation does not change (`l` gives the same count before and after), the status stays as it was and nothing else is spoken.
5. Ask for something slow, then Escape in the message field while the status says "working": "Ctrl+I interrupts" and the status still says "working". Ctrl+I: the conversation gains Claude's interruption line and the status is "ready".
6. Actions, Send key, Ctrl+C, and the same from the command palette: the same as Ctrl+I.
6a. An interrupt right after a message's Enter (D33, the tenth review of 2026-11-29; scripts 64 and 80 on the stand-in). On an idle prompt type `Reply with the single word hello.`, Enter, and Ctrl+I at once after "Sent": nothing is said of a draft when Claude Code took the message; if its prompt row shows the message, "Claude's prompt row last showed your message when axClaude looked after the interrupt: Enter in the empty field sends it, the Send key menu can empty the row" (or "… before the interrupt: …"), heard whole after the interrupt's own words, and the conversation's line says what the row last showed and when axClaude looked, never what Claude Code did with it (the twelfth review of 2026-11-30). The same with Actions, Send key, Ctrl+C in place of Ctrl+I, at once after "Sent": "Claude's prompt row last showed your message before your Ctrl+C.", before the key goes, with no advice to press Enter, and the line is empty after it (the eleventh review of 2026-11-30, M4; the twelfth, M1). When Claude Code draws nothing after the interrupt, about three seconds later: "Claude's prompt row last showed your message before the interrupt, and axClaude saw nothing drawn after it: …", Alt+F4 asks first, and Enter in the empty field sends the draft (M3, script 81).
7. With the same option off, type `/model`, Enter: "Claude asks" and, in the conversation, the numbered menu ending in a "Select with numbers" line. Actions, Send key, Down, then Up: the "(selected)" mark moves to another entry and back in the redrawn menu. Ctrl+I closes the menu without a change.

## 6. Sending while Claude works

1. Ask Claude to run `sleep 20` with the Bash tool and then reply OK DONE. While the status says "working", type a second message and Enter: "Queued". NVDA+End: "1 message waiting". Ctrl+Tab, Shift+I: only "# Input 1" exists; the second message is not in the conversation yet. Ctrl+Tab back: the field is empty, and Up puts nothing into it.
2. Wait for "Done". In the conversation, Shift+I: "# Input 2". Down Arrow: the second message, a blank line, "# Output 2 Reply from Claude", a blank line, then the part of the reply that answers it. Shift+I again: "# Input 1". No line starts with "you:" or "ctrl+x ctrl+s".
3. Again with a `sleep 20`: send a second message, then Ctrl+Shift+Enter: "Sending now", and within a few seconds "# Input 2" is in the conversation while the status still says "working". Ctrl+Shift+Enter with nothing waiting: "Nothing queued" and nothing else happens.

## 7. Project folder

1. Session menu (Alt+S), Show current folder in, File Explorer, with no key read (Ctrl+W until 2026-11-26); Enter on it: a File Explorer window opens on the folder and NVDA reads its title. Alt+F4 closes it and the focus is back in axClaude. axClaude says nothing for it.
2. Session menu, Open folder opens the standard folder picker; NVDA reads its title and controls; type a path and choose Select Folder.
3. "Folder <name>"; the conversation is emptied: Ctrl+Home reads the "System:" line as the first line, and under it comes only what Claude prints in the new folder, its earlier exchanges under their "from previous session" headings when it has any; the title and the status bar change, and the trust prompt for the new folder appears if needed. Send a message: "# Input 1".
4. Session menu, Open recent folder lists the previous folder as "1. <name> (<path>)", the same shape as the Window menu's items; choosing it switches back, again with an emptied conversation and that folder's replay under the "System:" line.
5. Ctrl+N (Session menu, New session, its first item): NVDA reads "New session read only edit multi line" and the first line "Folder: <path>". Down Arrow: the line about Enter and Escape. Tab: "Choose folder... button"; Enter opens the picker; Escape closes it and the focus is back on the button. Tab: "How Claude starts grouping, Continue the last conversation radio button checked, 2 of 6". Down Arrow moves through the choices and checks each one; on "Custom" Tab lands on "Custom arguments edit multi line". Type `--continue`, Shift+Enter (a new line), `--name demo`, then Enter: the notice closes, "New session in <name>", and the conversation is cleared: Ctrl+Home reads "System: New session in <path> with --continue --name demo" as the first line, NVDA+End says "Claude: starting" until "Ready", and under the system line Claude's replay of the last conversation arrives with its "from previous session" headings (ticks for its lines). Send a message: "# Input 1". Ctrl+N again: Custom is selected and the field holds `--continue --name demo` on one line. Escape: the notice closes, the focus is back in the message field and Claude keeps running. Ctrl+Shift+R: "Restarting" and the same conversation comes back, so Restart kept the arguments.
6. Ctrl+N, Tab to Choose folder, pick another folder: "Folder: <the new path>" is spoken and the first line of the text now reads it. Up Arrow in the group to "New conversation", Enter: Claude starts fresh in the new folder, the title and the status bar show it, the conversation holds only the system line, which says "with no extra arguments", and what the new Claude prints.
7. Session menu, Open folder, pick an empty folder: Claude's trust question, answer `y`; then "Nothing to continue, new conversation", the conversation shows Claude's "No conversation found to continue" line and the system line, and Claude comes up ready. Send a message: "# Input 1".
8. In a folder with two earlier exchanges, start the app: "Ready", then Ctrl+Home and `i`: "# Input 1 from previous session heading level 1"; Down Arrow: the message as a "you:" line, a blank line, "# Output 1 from previous session Reply from Claude", a blank line, the reply. `i` again: "# Input 2 from previous session", not the "you:" line. No "Responding" and no chime at startup, only "Ready" with the high ping. Send a message: "# Input 1". Ctrl+Shift+R: "Restarting", then "Ready", and Ctrl+End shows nothing under the system line (no replay, no ticks); another message: "# Input 2".

## 8. Lifecycle

1. Type `/exit`, Enter: "Claude stopped"; the status says "stopped"; the message field still works. Type a word, Enter: "Claude stopped. Ctrl+Shift+R starts it" and the word is still in the field. Ctrl+I, and Claude, Next permission mode: the same sentence, never silence.
2. Ctrl+Shift+R restarts the stopped Claude at once, without a notice; "Ready" again.
2a. With Claude running, Ctrl+Shift+R: the "Force Claude to restart?" notice, whose text ends "Enter: Restart now. Escape: Keep Claude running." Escape: the focus is back where it was and Claude still runs. Ctrl+Shift+R, Enter: "Restarting", then "Ready". With a background command running (ask Claude to run `sleep 120` in the background), the notice starts "Claude has work running in the background (1 shell)."
3. Alt+F4 while the status says "ready": the app closes within two seconds; Task Manager shows no `claude.exe`.
4. Start the app, ask Claude to run `sleep 20` with the Bash tool, and press Alt+F4 while the status says "working". The window stays. NVDA reads "Close axClaude? read only edit multi line" and the first line "Claude is still working. If you close now, Claude stops in the middle of its work." Down Arrow: the line about carrying on, then "Enter: Close anyway. Escape: Keep working." Tab: "Close anyway button", Tab: "Keep working button". Escape: the notice goes, the focus is back in the message field, NVDA+End still says "working". Send a second message, then Alt+F4 again: the first line now ends "and a message you sent is still waiting for it". Enter: the app closes within two seconds and no `claude.exe` is left. Start it again: the conversation is back.
5. Start the app from a shortcut with no folder argument: it opens the last folder without asking, at the same window size.
6. Sounds, with Options, Sounds, "Chimes: ready, sent, replying, done, question" checked: start the app; a single high ping with "Ready". Then send a message that needs a few tool calls; a short low note plays with "Sent", three rising notes with "Responding", soft single ticks follow while lines arrive, a tiny soft pop each time a tool starts (short, no tail, nothing in the music or in NVDA's speech dips with it), with no chime between the tool calls, and three falling notes come with "Done" once the turn has ended. Ask Claude to do something that needs permission: two equal notes with "Claude asks". Options, Sounds, "Ticks for new lines and tool calls" unchecked: no ticks and no tool pop during the next reply; checked again: ticks. The sound option unchecked: no chimes, ticks still there. Ask for a long answer in many short lines ("Write 80 numbered lines"): the ticks stay even and clean to the end, without stutter, and a tick that falls into a chime sounds right after it.
7. Options, Sounds, "Background music while Claude works" checked: send a message that needs a few tool calls; quiet, slow chords of soft sustained tones, with a faint high ping in each, start as the status turns to working and repeat every 14 seconds with no seam or click heard, well under NVDA's speech and under the ticks and the chimes, which sound as before; it stops as the turn ends, just before the three falling notes. Ask Claude for something that needs permission: the music stops as "Claude asks" comes and starts again once the answer has gone. Uncheck the option during a long turn: the music stops at once; check it again: it starts again. Ctrl+Shift+R during a turn, Enter: the music stops with "Restarting". NVDA's speech stays easy to follow over the music. Ctrl+M (Ctrl+Space until 2026-11-15) in the message field while Claude is idle: "Background music on, nothing is running", no line break in the field, and the Sounds item, which shows Ctrl+M, is checked; Ctrl+M: "Background music off", unchecked. Ctrl+M from the conversation during a turn: the music starts with "Background music on"; again: it stops with "Background music off". Plain Space in the conversation does nothing.
8. Options, When Claude is done, "Louder alert when the window is in the background" checked: send a message and switch to another window (Alt+Tab) before Claude is done; a longer, louder call (three rising notes to a held one, twice) comes in place of the three falling notes, and the taskbar button flashes; NVDA says nothing, since the window is not active. Ask for something that needs permission and switch away: the same call in place of the two equal notes or the trill. Stay in the window for the next turn: the three falling notes as before, no alert. Uncheck "Chimes", keep the alert checked, switch away: the alert still comes.

## 9. Options and diagnostics

1. Ctrl+Plus: "Text size 13" (one more than before); the conversation and the field are larger. Ctrl+Minus goes back. Options, Text, Font opens the Windows font dialog; choose a family and size: "Font <name> <size> point". Options, Text, "Windows text size": "Windows text size". Close and reopen the app: the chosen font is still in use.
2. Options, Speech: "Speak replies: none" (checked), "Speak replies: first lines", "Speak replies: all lines", then "Speak each tool call". Choose all lines: "Speak replies: all lines". Ask for the markdown answer of section 4 step 1: the whole answer is spoken in one piece, with a pause after each heading, without moving the caret, and the ticks still sound. Ask for something that needs a few tool calls: Claude's opening line is spoken, the tool rows only tick, and the closing message is spoken when it arrives. Choose first lines and ask again: only the first line of each of Claude's messages is spoken, the rest ticks. Ctrl+Shift+R: nothing of the replayed conversation is spoken, "Ready", and the next reply is spoken again. Press Control during a long spoken reply: NVDA stops, the ticks continue. An error from Claude is spoken in both modes: in PowerShell, `$env:ANTHROPIC_API_KEY = 'bad'; axclaude <folder>` (answer Yes if Claude asks whether to use the key), choose all lines and send a message: "Sent", "Responding", then "error: API Error: 401 Invalid API key · Please run /login" is spoken, then "Done"; the e key finds the row. Close that axClaude; one started the usual way is signed in as before. Choose none again: "Speak replies: none". Options, Speech, Speak each tool call (a check item), then ask for something that needs a few tool calls: each "tool:" line is spoken as soon as it appears, with Claude's opening line in the same breath when they arrive together, and tool output is not spoken; the same with all lines chosen. Uncheck it again. With all lines chosen, ask a short question ("What is 2+2? Answer in one line."): at the end of the turn "Done" is heard first and the answer after it, in one utterance, within about a second of the music stopping (FR-7.2a, 2026-11-22); after a long reply, "Done" follows whatever NVDA was already reading and comes before the reply's last lines. Options, When Claude is done, Announce "Done", off: the answer alone, with the chime; on again.
2a. Options, Announcements (FR-7.3a, 2026-11-12): five check items, all checked. Uncheck "Sent" and "Queued" and "Responding", send a message: the sent chime and the reply chime sound, no "Sent" and no "Responding"; check them again. Options, Speech, "Words that keep a reply line silent": the notice's field, type `tests; Done`, Enter: "2 words keep a line silent". With all lines spoken, ask "Say the words: the tests pass. Then on its own line: nothing else.": the line with "tests" is shown in the conversation and not spoken, the other line is. Open it again, empty the field, Enter: "Every reply line is spoken". Options, Questions, "Dismiss Claude's feedback surveys unheard" checked: when a survey next comes in ordinary use, nothing is heard and the message field keeps the focus; the survey's rows are in the conversation (step 16a of section 12 with it off).
3. Options, Developer, Record raw stream for a bug report: choose a file; "Recording started" and a "System:" line with the path. Send a message, then Options, Developer, Stop recording: "Recording stopped" and a system line with the size. The `.vt` file and its `.chunks.txt` exist.
4. Help, Diagnostics, Copy diagnostics: "Copied"; paste into Notepad: version, paths and log lines.
5. Help, Keyboard shortcuts (no key; F1 until 2026-11-26, the command palette now): the list takes the place of the conversation, in the same window. NVDA reads "Keyboard shortcuts read only edit multi line" and the first line, which names the text's own keys (h, 1 to 6, Ctrl+F); Down Arrow reads the list; h: "Anywhere, heading level 2", h again: "Message field, heading level 2", Shift+H back, 2: the next heading of level 2; Ctrl+F: the Find notice in its place; type `palette`, Enter: the shortcuts text is back with "palette" selected and NVDA reads the line; F3: the next line with "palette", Shift+F3 back; Ctrl+F, Escape: the shortcuts text is back where it was; Tab reaches the Close button and Tab again returns to the text; NVDA+End still reads the status bar. Escape (or Enter) closes it and the focus returns where it was. Keyboard shortcuts from the conversation, then close: the focus is back in the conversation on the same line. F1: the command palette; Down reads the rules of the keys, then the keys and the commands; Escape: the focus is back where it was.
6. Help, User guide: the same kind of notice, starting with "axClaude user guide"; Escape closes it. Help, About, Version: a notice "axKit <version>" with the version, the apps, the latest release and the folders; Escape closes it. About, Licence and About, Attribution: their notices, Escape closes each. About, axKit guide: the bundle's guide, starting "axKit", h moving by heading (Install, Start, Update, Remove, About); Escape closes it. In the User guide, h and Shift+H move by heading and 1 to 6 by level, each spoken as "…, heading level 2"; "No next heading" at the end, the caret staying.
7. Help, Claude Code resources, Slash commands: the browser opens the commands page at code.claude.com. The other web items open their pages too.
8. Ctrl+S (Session, Export conversation, the item before Exit): the Save dialog with a name like `axclaude-<folder>-20260919-1405.txt`; save it: "Exported". The file holds the conversation as shown, with the "# Input" and "# Output" lines and your messages between them, and no "you:" echo or chrome rows.
9. Options, Text, "Time stamps on Input and Output lines", then send a message: the markers read "# Input 4 (14:05)" and "# Output 4 Reply from Claude (14:05)" (the current time). Earlier markers are unchanged. Turn it off again.
10. Windows set to dark mode (Settings, Personalisation, Colours, "Choose your mode": Dark) and the app started again: a sighted check shows the window, the menus, the notices and the question list dark; NVDA reads every control, the menus and the notices exactly as in the sections above. Back to Light: the next start is light again. A contrast theme (Settings, Accessibility, Contrast themes) overrides both.

## 10. Claude Code missing, and the installer

1. Start the app with `--claude C:\nowhere\claude.exe`. The notice "Claude Code was not found" takes the place of the conversation with the focus in its text: NVDA reads "Claude Code was not found read only edit multi line" and the first line; Down Arrow reads the path tried, the install command and the way back. Tab reaches "Copy install command", "Open install instructions", "Locate claude.exe..." and "Close". Copy install command: NVDA says it was copied and the notice stays; paste it into Notepad to check. Close: the notice goes, the message field has the focus, the status says "stopped" and the conversation has a "System:" line saying Claude Code was not found. Ctrl+Shift+R shows the notice again; Locate claude.exe opens the standard file picker, and Cancel returns to the notice. Locate again with the real `claude.exe` (usually `%USERPROFILE%\.local\bin\claude.exe`): the notice closes, Claude starts, and the settings file names it under `claudePath` (remove that line afterwards).
2. `.\publish.ps1` from the repository (close the installed axClaude first, if any). It prints the zip path and the install summary. Start menu: type axClaude, Enter: the app opens the last folder. File Explorer: a folder's context menu has an "Open with axKit" submenu with axClaude in it, which opens the app on that folder. A new console: `axClaude` starts the app on the current folder.
3. `.\install.ps1 -Uninstall` from `%LOCALAPPDATA%\Programs\AxKit` (or the repository): the Start menu entry, the Explorer entry and the `axClaude` command are gone; the settings file remains.

## 11. Updates

1. On the newest version, Help, Check for updates: after a moment the notice "Check for updates" says you have the newest version and names it; Escape closes it. The Help menu: "Check for updates (axKit <version>)..." names the version you have, and no Update item follows it. Help, About, Version: "axKit <version>" on the first line and "Latest release on GitHub: axKit <version> (this version)" with the releases page.
2. With the network off (flight mode), Help, Check for updates: the notice says GitHub could not be reached, Tab reaches "Open releases page" and "Close"; Escape closes it. Turn the network on again.
3. Install an older build: set `<Version>` in `src/AxKit/AxKit.csproj` below the latest release, `.\publish.ps1`, then set it back. Start axClaude from the Start menu: within a few seconds the notice "Update to axKit <newest>" opens with the focus in its text ("Update to axClaude <newest> read only edit multi line", then the first line); Escape (Later) closes it and the focus returns to the message field; `s` in the conversation finds the "System:" line saying the update is available. Help menu: "Check for updates (axKit <old>)..." with "Update to axKit <newest>..." below it; Help, About, Version says "Latest release on GitHub: axKit <newest> (newer than this one)". Help, Check for updates: GitHub is asked again and the update notice opens again; Escape, and the Help menu is unchanged. Options, "Check for updates at start" off, restart the app: no notice and nothing is said, the Help menu has no Update item, and About, Version says "Latest release on GitHub: not checked yet"; turn it on again.
4. Help, "Update to axKit <newest>...": the notice with the release notes and the buttons I accept all terms, install and restart, I accept all terms, install and close, Open release page and Later; Later closes it and the Help menu's item is still there. Open the notice again, Enter (I accept all terms, install and restart): the notice "Updating to axKit <newest>" with a progress bar, which NVDA reports by its progress bar settings (beeps or percentages), and a Cancel button; "Downloaded. Installing" at about 80 percent, then "Installed. Restarting"; the window closes and, within a few seconds, axClaude opens again on the same folder with the newest version in Help, About, Version. If a message had been sent, the conversation is the same one (`--continue`). `%LOCALAPPDATA%\AxKit\logs\update.log` shows the installer's steps.
5. With the older build installed again, open the update notice and press Escape during the download: "Update cancelled", the installed version stays, and the Help menu still offers the update. Then take I accept all terms, install and close: "Installed. Closing", the window closes and axClaude does not start again; the Start menu entry starts the newest version. Settings, Apps names the newest version.
6. Ask Claude for a long answer, and while it works run step 4's I accept all terms, install and restart: the "Close axClaude?" question says the updated axClaude starts again; Escape (Keep working): "Update installed. It starts with the next axClaude", Claude keeps going. Close after "Done": axClaude does not restart by itself; the Start menu entry is the newest version.

## 12. Claude's questions and screens: the control area (D33)

1. In a folder Claude has not seen, start the app with the focus in the message field: a quick high trill, then "Permission Required: Accessing workspace. <folder>, list, y. Yes, I trust this folder, 1 of 2". The message field is gone from the bottom of the window; the conversation above shows the question. Press y, Enter: "Sent: y, Yes, I trust this folder", the message field comes back, then "Ready".
2. Send `/model`: the list "Select model" takes the message field's place, with the focus on the current model, marked (current). Press 3 (the focus moves to it), Enter: "Sent: 3, Fable", and the message field comes back.
3. Send `/model`, then Ctrl+Tab: the conversation, where Down Arrow reads the question Claude printed. Ctrl+Tab again: the list, and NVDA reads "Select model" before the answer. Tab from the list: the conversation. Escape in the list: "Cancelled", and the message field comes back.
4. Ask Claude for a long reply followed by a question (for example "Write a paragraph about gardens, then use the AskUserQuestion tool to ask me which flower I like"), and stay in the conversation while the reply is read: when the question comes, the trill, the reading stops with "Question" (or nothing, when NVDA's reading of the focus cuts the word off), and NVDA reads "<question>, list, <current answer>" once, with the focus on the list: the question is never heard twice (2026-11-26). Ctrl+Tab: the conversation, where the reply is. Then Options, Questions, "Go to them at once, interrupting speech", off, and the same again: the reading goes on, and about a second after the trill the focus is in the list without a key pressed; NVDA reads "<question>, list, <current answer>" after the reply, nothing cut short (with Options, Speech, Speak replies: none, the reply being read by your own keys; with Speak replies on, step 19a). Ctrl+Tab: the conversation. Turn the option on again.
4a. With the same option off, open the Session menu (Alt+S) and have a question come meanwhile (send `/effort` first, then Alt+S at once): the menu stays open and nothing moves; Escape closes the menu, Tab reaches the question. The focus moves to a question by itself only from the conversation, or when another program's window was in front.
4b. Ask for two sentences and then one question ("Write two sentences about gardens, then use the AskUserQuestion tool once to ask which flower I like"): the list is named by the question alone ("Which flower do you like?"), not by the last sentence of the reply, which 2.1.319's `Question:` header separates from it; `q` in the conversation finds "Question: Which flower do you like?".
5. Start typing a message, and while you type have a question come (send `/effort` and keep typing): the keys typed in the first second after the list appears do nothing; the message field keeps what was typed before.
6. Send `/tasks` with nothing running: a trill and the notice "Background", read only, with "No tasks currently running" (an information screen, FR-2.11, step 22). Enter: "Closed", the screen closes and the message field comes back. Send `/tasks` again; Escape: the same. NVDA+End while it was open says "Claude: showing Background". With a task running (ask Claude to run `ping -n 30 127.0.0.1` in the background), `/tasks` is the list "Background" with the task, then "Select (Up)", "Select (Down)", "View (Enter)", "Close (Escape)", and NVDA+End says "waiting for your answer".
7. Send `/status`: the list "Tabs: Settings, Status, Config, Usage, Stats" with the version, the model and the rest as its lines, which the conversation does not show. Enter on "Switch (Right)" (when offered): the list comes back with the next tab's lines, without the trill.
8. Ask Claude: "Use the AskUserQuestion tool once with two questions: my favourite colour (red, green, blue), and, with multiSelect, which fruits I like (apple, banana, cherry)." The first comes as "Question 1 of 2: Which colour do you prefer?"; press 2, Enter: "Sent: 2, Green. Next question". The second, "Question 2 of 2", has check boxes: Down to Apple, Space ("checked"), Down twice to Cherry, Space, Enter: "Sent: 1, Apple, 3, Cherry", and no review comes: axClaude submits it. Claude's reply names green, apple and cherry. Then Options, "Review answers before they go to Claude", on, and the same again: the second answer says "… Review next", and the review comes as a question; y, Enter. Turn the option off again.
9. Ask Claude: "Use the AskUserQuestion tool to ask me which flower I enjoy thinking about, with three options." Down to Other ("4. Other"; a typed 4 only reads the question again), Enter: "Sent: 4, Other. Your words next" with no sound of sending (it comes once, with the words), never the first answer, then, without the trill, the field "Flower. Which flower …? You chose Other. Your answer, edit". Type tulip, Enter: "Sent: tulip"; Claude's reply names tulips. Ask again, choose Other, then Escape in the field: the list comes back. A long answer of your own (seventy characters) is followed by no "Question closed". While you move through the answers, a question Claude draws again keeps the answer you are on (the maintainer's report of 2026-11-26, where Other became the first answer). Without Claude Code: `tests/nvda-scripts/axClaude-own-words.txt` and `tests/scripts/axClaude/54-own-words.txt`, on the stand-in.
9a. Two questions that read the same (D33, 2026-11-27; `tests/scripts/axClaude/61-screen-same-question.txt` on the stand-in). In `--permission-mode default`, ask Claude: "Create the files alpha.txt and beta.txt with the Write tool, in one reply." The first question: "Permission Required: Create file" with alpha.txt, each answer ending "Create file alpha.txt". Enter on Yes: "Sent: 1, Yes". The second question must be heard as a question of its own: the word "Question", then "Permission Required: Create file" with beta.txt, and each answer ending "Create file beta.txt"; never the first list left standing in silence. In plan mode, at "Ready to code?", End and Enter on "No, keep planning": "Sent: 3, No, keep planning. Your words next" with no sound of sending, then the field for the words, and the sound once, with them. A message interrupted with Ctrl+I within a second of sending it is not sent again (`64-interrupted-message-stays.txt`).
9b. The hold on a question's keys (bundle AX-6.4, D33; the second review of 2026-11-27; scripts 61 and 65 on the stand-in). With the two files of 9a: press Enter twice quickly on "1. Yes" for alpha.txt. One "Sent: 1, Yes" and no more; the second Enter, when it falls on the second question's list, makes the short sound of a refusal (the edge sound) and sends nothing; the second question is read, the focus on "1. Yes, Create file beta.txt", and beta.txt is not created until Enter is pressed again, a second or more after its question began. The same with Enter held down for three seconds at "1. Yes" for alpha.txt: one "Sent: 1, Yes", no sound from the repeats, and beta.txt is not created however long the key stays down; let go, press Enter: sent. Whether the sound of the key that was held back is the right one, or one too many while NVDA reads the question, is the maintainer's to judge. Choose Other at one of Claude's own questions and type at once: every letter is in the field; Enter within a second of the field's appearing makes the sound and does nothing, Enter after that sends. In `/config`, Enter on a setting with several values, then Enter at once on the list of values: the sound and nothing for the list's first second, while the arrows move; Enter after that chooses. In a notice that came by itself (an error after a call): Enter in its first second makes the same sound and does not close it. With Options, Questions, Answer from a list off: when "Claude asks" has not been said yet for a question that has just come, "1" and Enter in the message field say "Not sent: Claude asks something, and its question opens in a moment", and the same Enter sends once "Claude asks" was said. At a file's question, Ctrl+P (the mode key): "Answer Claude first; the permission mode stays as it is while it asks", the question stays, and nothing is allowed. A command's question: each answer ends ", and more" whenever it does not show the whole command as written (more words, a second line, what follows `>` or `|`), and an answer without it is the command, character for character.
9c. The hold counts from when you arrive (bundle AX-6.4 rules 4 and 5, D33; the third review of 2026-11-27; scripts 66, 67 and 68 on the stand-in). With Options, Questions, "Go to them at once" off, as in a new install: move to the conversation (Ctrl+Tab) and have Claude ask about a file. About a second after the trill NVDA starts on the question; press Enter the moment it does: the short sound of a refusal, nothing sent, the file not created; Enter a second later: "Sent: 1, Yes". With the question still open, Ctrl+Tab to the conversation and back: Enter at once makes the sound again, the arrows move at once, Enter a second later answers. Open Help, Keyboard shortcuts and have Claude ask meanwhile; after two or three seconds press Enter twice quickly: the notice closes, the second Enter makes the sound on the question's list and sends nothing. With a question open, Alt+Tab to another program and back, Enter at once: the sound. After an answer, when the message field comes back with the focus: type a word and Enter within a second: the sound, not sent, the word still in the field; Enter again a second later: "Sent". Hold Enter down in the message field with a word in it: one "Sent", never a second. In a notice that came by itself: Shift+Enter and Shift+Escape in its first second make the sound and do nothing; so does a click on its button and its button's letter with Alt; Escape a second later closes it. Send a message of twenty lines or more and have Claude ask about a file while it goes out (hard to time by hand: script 68 plays it): "Sent", then "Not sent: Claude asks something, and its question opens in a moment", the question asked and not answered, and after your answer the message is back in the message field. At a question, Actions, Send key, Up: "Answer Claude first; no key of Claude Code's own is sent while its question is in the list". Whether the sound of a held key on arriving at a question is right, or one too many while NVDA reads the question, is the maintainer's to judge.
10. After these questions, Alt+2 and Ctrl+Home, then q: "Question: Which colour do you prefer?", then "Question: Which fruits do you like?", "Question: Review your answers", then "Question: Flower" for each flower question, in order; Shift+Q goes back; past the last one "No next question".
11. Send `/config`: a trill and the list "Claude's settings" on the first setting ("1. Auto-compact: true"). Press 1 three times: 1, 10, 11; Shift+1: back to 10; Shift+1 twice more: 1, then round to the last setting starting with 1. 0 from the first setting: 2, 3 …, 9, then round to 1; Shift+0 goes back. Page Down from the first: 11; Page Up: 1. End: the last setting; Home: the first; Ctrl+End and Ctrl+Home the same. Press 4 (Show tips), Enter: the list "Show tips" with True and False, the current one focused. Choose the other value, Enter: the settings come back without the trill, on "4. Show tips" with the new value. Enter on it again, then Enter without changing the value: the settings come back and nothing changed. Enter on a setting that is not true or false (Time format): Claude's list of its values; Escape returns to the settings on that setting. Escape: "Saved", and the message field comes back.
12. In any list (`/model`, `/config`): Tab and Shift+Tab go to the conversation and back to the list, never to the hidden message field. Ctrl+P: Claude's mode changes; the focus stays.
13. With a question in the list (send `/model`), Ctrl+I: the menu closes without a change and the message field comes back, as plain Escape does; with a permission prompt in the list while Claude works, Ctrl+I interrupts Claude (its interruption line arrives, the status is "ready").
14. With a question in the list, Ctrl+Tab to the conversation and Enter on a line: "Answer Claude first; the message field is hidden while it asks", the focus stays in the conversation, and after the answer the message field is empty.
15. Ask Claude: "Use the AskUserQuestion tool to ask me two questions of three options each" and leave the first question unanswered for a minute while arrowing through its answers: the list is spoken once, the trill sounds once, and the focus stays on the answer you moved to. Answer both: each question comes once.
16. In a git folder, ask Claude: "Use the SendFeedback tool once to queue a draft of type idea titled Card test, with details: a test of the feedback card. Then reply with the single word done." After "Done", within two seconds: the trill and the review "Feedback drafts" as a list with the draft's fields ("Type: idea", "Title:", "Card test", … "Send feedback"), then "Move (Up)", "Move (Down)", "Send (Enter)", "Discard (d)", "Later (Escape)"; no list of drafts was read on the way, and nothing was said about a message being sent. Ctrl+Tab: the conversation shows none of the card's lines ("Product feedback drafted", "1 to review"), only "Question: Feedback drafts" (q finds it). Ctrl+Tab back; Escape: the message field comes back, with no list of drafts in between; send any message: nothing opens. Send `/feedback` yourself: the list "Feedback drafts" with "1. Card test, idea …" first and the drafts of other sessions after it, no "This session" or "Other sessions" item; Enter on the draft: the same review. Enter on "Move (Up)": the review again, with "❯  Send transcript: ◀ yes ▶" and the actions "Change (Left)", "Change (Right)", "Next (Enter)" among them; Enter on "Move (Up)" again: the field "Feedback drafts. Details, add at the end" with the focus in it, and the message field stays away; F7 reads the review with the details. Type " Added by hand." and Enter: the review comes back as a list with the highlight on the next row and "Change (Left)", "Change (Right)", "Next (Enter)" among the actions, and F7 reads the details ending with your words. Enter on "Move (Up)" twice to the details field again, then Escape in it: the review with "❯  Send feedback" again. Press d on "Type: idea": the list comes back without the draft, since the review's keys work from any item; Escape closes it. Ask for the draft once more; on its review, Enter on the line "Title:" (this sends a test report to Anthropic; Enter anywhere in the review sends, as in the terminal): "Feedback drafts" with "done: Feedback sent (receipt …). Thanks!" and "Continue (Enter)"; Enter: the message field comes back. Ask for the draft again: the review opens again by itself; Enter on "Discard (d)": the message field comes back, no list. With a draft waiting (ask once more, Escape), close the window and start axClaude again in the same folder: after "Ready" nothing opens; `/feedback` finds the draft; discard it. The status bar never says "1 feedback draft in the background", and closing the window with a draft queued asks nothing. Options, Questions, "Answer from a list" off, and ask for a draft: nothing opens, the conversation shows the card's lines without "1 to review · 2 to send · 0 to dismiss"; turn the option on again.
16a. The feedback survey (2026-11-12; claude-screens.md, "The feedback surveys"). Claude shows it now and then by itself; the app drops every CLAUDE variable from Claude's environment, so `CLAUDE_FORCE_DISPLAY_SURVEY`, which forces it in the fixture's recording, does not reach Claude from the app, and this step waits for a survey in ordinary use. When "How is Claude doing this session? (optional)" shows: the trill and the list with that name, "1. Bad", "2. Fine", "3. Good", "0. Dismiss". Escape: "Sent: 0, Dismiss", the message field comes back, and the survey rows are gone from Claude's screen; `q` finds "Question: How is Claude doing this session? (optional)". Another time, Enter on Fine: "Sent: 2, Fine", and nothing reaches Claude as a message (the conversation shows no Input block). With a survey showing, Ctrl+Tab to the message field is not offered; with Answer from a list off, the two rows stay in the conversation and nothing opens.
17. Send `/model`, Down Arrow twice, then F7: "Select model" and the model the focus is on, the focus unchanged (Down Arrow continues from there). Ctrl+Tab to the conversation, F7: the same, the caret unchanged. Send `/feedback`, Enter on a draft, F7: "Feedback drafts", then every line of the review ("Type: idea" … "Send feedback"), then the item the focus is on, in one piece; any key stops it. Escape twice. F7 with the message field back: "Claude is not asking anything".
18. Options, When Claude is done, "Louder alert when the window is in the background", on. Ask Claude: "Wait ten seconds with the Bash tool, then use the AskUserQuestion tool to ask me which season I like" and Alt+Tab to another window: when the question comes, the alert sounds once, not the trill, and the taskbar flashes. Alt+Tab back: the list with the question has the focus. Answer it, and turn the option off again.
19. Ask Claude: "Reply with one sentence about tulips, then use the AskUserQuestion tool to ask me two questions, which colour I prefer and which season": the trill and the first question, nothing before it (the sentence is in the conversation, Ctrl+Tab). Answer it: the second question cuts off whatever NVDA was saying and reads itself; neither the first question nor its answer is read again.
19a. The record of an answered question, and a question after a reply (FR-7.4b, 2026-11-14). Options, Speech, Speak replies: all lines; Options, Questions, "Go to them at once, interrupting speech", off; the focus in the message field. Ask Claude: "Write one sentence saying you will ask me something. Then use the AskUserQuestion tool once to ask which colour I prefer: red, green or blue. After my answer, write four long sentences about that colour, then use the AskUserQuestion tool once more to ask which season I prefer." Answer the first question with 2, Enter: "Sent: 2, Green", and neither "User answered Claude's questions" nor the first question is spoken again, not at once and not seconds later with the reply; Claude's four sentences start to be read. When the second question opens while they are still read: the reading is cut off by "Question" and the second question and its current answer are read, once, by NVDA as the focus arrives on its list, never a second time after it. Ctrl+Tab, then Up Arrow from the end of the conversation: "User answered Claude's questions:" and "Which colour do you prefer? → Green" are there to read under "Question: Colour", and the four sentences after them. The same from the conversation (Alt+2 after sending): the reading goes on for about a second after the trill, then the focus is on the list, the reading stops and the question is read once. With Speak replies: none, the second half is step 4: nothing interrupts. Set both options back.
20. Send `/model` and press Escape as soon as the trill sounds: "Cancelled", the message field comes back, and the question is not spoken after it.
20a. Typing in a question's list, and a permission question's answers (D33, 2026-11-26). Ask Claude: "Use the AskUserQuestion tool to ask me which colour I prefer: red, green or blue." In the list, Down once, then type x: the whole question and the answer the focus is on are read again, as F7 reads them, and the focus stays on Green; type a full stop, a capital Q, 3, r and b: the same each time, and the focus stays on Green (nothing jumps to an answer by typing; the maintainer's word of 2026-11-26). Shift+3 and 0 read it again too; Page Up, Page Down, Home and End still move. In the trust question (step 1), y and n read the question again and move nothing. In `/config`'s list a letter still jumps to a setting that starts with it, unchanged. Then, with Options, Questions, "Answer from a list" on, ask Claude to create the file axclaude-permission-test.txt with the Write tool: each answer ends with the question's tool and target, "1. Yes, Create file axclaude-permission-test.txt" … "3. No, Create file axclaude-permission-test.txt" with the screen, "1. No, Write axclaude-permission-test.txt", "2. No, and tell Claude why, Write axclaude-permission-test.txt", "3. Yes, once, Write axclaude-permission-test.txt" … with the stream (`--source stream`); a Bash call shows its command's first words ("Bash command cat settings.json", "Bash cat settings.json"). Answer No: "Sent: 3, No" (or "1, No"), and nothing of the tool and target went to Claude (its reply says the write was refused).
21. Send `/permissions`, whose panel stays in Claude with the message field in place. Type hello and Enter: "Not sent, Claude asks: <title>. Enter again sends"; Enter again: "Sent"; Ctrl+I closes the panel. Alt+2, Ctrl+End, then Up Arrow a few times: the Input line and "hello", as for any message.
21a. The permissions screen's search (D33, 2026-11-25; `tests/scripts/axClaude/53-permissions-search.txt`). In a folder whose `.claude\settings.json` allows a few rules (`Bash(git status)`, `Bash(npm test)`, `WebSearch`), send `/permissions`: the list "Tabs: Permissions, ...". End, Up Arrow: "Search the rules (/)"; Enter: the field "Search the rules, type and press Enter", the message field not back. Type git, Enter: "Search the rules. Search: git", Down Arrow: "1. Bash(git status)"; F7 reads the search and the rule. Escape: the field again; zz, Enter: "Search: zz", Down Arrow: "No rules match", the last item Clear (Escape) with no Navigate before it. Escape twice: the field, then the message field, with Claude Code asking for a rule by its number; Ctrl+I closes the screen.
22. A side answer (FR-2.11). From the message field send `/btw what is two plus two? answer in one word`: the trill, then a read-only notice in the window, NVDA reading its title "/btw what is two plus two? answer in one word" and "Four"; no list takes the message field's place. Down Arrow: "Enter or Escape: Close." NVDA+End: "Claude: showing a side answer". Tab: Close, Copy (c), Fork (f), then the text again. Escape: "Closed", the message field back, NVDA+End "Claude: ready". Send a second `/btw` question: the notice holds the newest question and its answer; Tab to Browse (Shift+Left), Enter: the text changes to the earlier answer and the focus stays on the button (NVDA says nothing of the text moving; Shift+Tab back to the text reads it). Escape closes. Send another `/btw` question and press Alt+2 at once: the trill when the answer comes, and the notice about a second later, after what NVDA was reading. Options, Questions, "Go to them at once, interrupting speech" off: the notice still opens from the message field, its title read once, without cutting off speech. Send `/goal`: the notice "Goal" with "No goal set", Close alone; Enter closes. Alt+2, Ctrl+Home, then b: "btw: what is two plus two? answer in one word", then the later side questions in order, then "No next btw"; Shift+B goes back; q never stops on a btw line (2026-11-14).

## 12a. A command Claude offers (FR-2.12, docs/axKit/mcp.md MC-9)

Needs the AI tools on and axKit added to Claude Code, in a session started after that. Ask Claude: "Offer me the command echo hello with axkit_offer_command, with details." Steps 1 to 4 and 6 are also `tests/scripts/axClaude/18-offered-command.txt`.

1. After Claude's turn ends: the offer's own chime (an alarm of five short falling swoops, not the trill of a question), then the focus on a list in the message field's place, read as "Command offer: it runs on your computer, outside axKit. Claude offers a command for you to run: echo hello", then "1. Explain this command". No notice covers the window.
2. Alt+2 goes to the conversation, which reads as usual; Alt+1 comes back to the list on the same answer. F7 reads the question again with Claude's reason.
3. Enter on Explain this command: a notice, "Command offer: about this command", the focus in its text; `h` moves by heading: The command, Why Claude offers it, What each part does in Claude's words (when Claude gave details), What your answers do. Enter or Escape in its first second makes the short sound and does nothing (it was opened with Enter, which could answer it; bundle AX-6.4, E3), a second later closes it, and the focus is back on the list, whose Enter waits its second too: the notice held, so the list's hold starts again. Offered with an emoji in it (`echo ❤️`), the command shows the emoji's selector as its code, ‹U+FE0F›, in the list's name and in the explanation.
4. Down to "3. No, do not run it", Enter: "Not run"; the message field is back and nothing was sent. Escape on the list does the same.
5. Offered again, "4. No, copy it to the clipboard instead", Enter: "Copied, not run"; the clipboard holds the command.
6. Offered again, "2. Yes, run it", Enter: "Sent"; the conversation gets an Input line starting with an exclamation mark and the command's output.
7. Offered again, "5. No, and report a concern about it", Enter: a field named with what to type; Escape goes back to the list on that answer. Enter with a few words: "Not run. Claude Code's feedback opens with your concern", and Claude Code's feedback dialog follows as a question of Claude's; check whether the words are in the report it shows, and leave it with Escape unless the report is meant.
## 13. The Window, axKit and Help menus (bundle AX-9.1)

0. A report (docs/axKit/reports.md RP-3, F4 in every window; a form of standard controls, docs/axKit/SPEC.md AX-8.10). From the message field, F4: the focus is in "Your report", an empty text box of several lines, ready to type, and after NVDA has read it the explanation is said once: "A report goes to axKit's maintainer. It is encrypted on your computer and stored in a private repository on GitHub; only the maintainer can read it. Nothing in it names you unless you write it. Type your words; Enter makes a new line. Tab goes on to the kind, the box for more detail and what is sent with your report. Ctrl+Enter or the Send button sends. Escape cancels." Ctrl+Enter at once: the edge earcon and "Type a few words first", the focus still in "Your report", nothing sent. Type two words, Enter: "new line"; the form is still open and nothing is sent; type a word. Tab: "Kind, list, Feedback, 1 of 3" (Down reads Bug and Feature request, the app adds nothing). Tab: the check box "Add detail that may name your files: the window's title, the focused item, what the window said, the log as it is", not checked. Tab: "What is sent with your report", read only, several lines; the arrows read "App and version:" and a line naming axClaude, the version, Windows and its build, NVDA and its version, and no window title; "Last actions:" and one line per command with its age, the F4 not among them, or "none"; "Where the focus was:" and "a text field, line 1 of 1"; "Log lines:" and "none", or errors with paths as "<path>"; typing changes nothing in it. Shift+Tab to the check box, Space: "checked"; Tab: the box now holds the fuller form: the window's title with your own folders as "<user>", "Message to Claude, line 1 of 1 (the text is not included)", the log's last lines; Shift+Tab, Space again: "not checked", and the box is plain again. Tab twice from the check box: the Send button, then Cancel; there is no Title field and there are four stops before the buttons. Shift+Tab from "Your report": the notice's text, with the explanation and no "Enter: Send" line. From any control, Ctrl+Enter: "Saved; not sent yet. It goes with the next report" (in a build with the sending token, the first time: the notice "Before the first report goes", which says that the report is encrypted on your computer and stored in a private repository on GitHub that only axKit's maintainer can read, with its check box; then "Sent, report N"). Alt+H, Y (Your reports): an axTask window opens on the Reports list with the item, titled with the first line you typed, whose Status field reads the same. F4, Escape with nothing typed: "Cancelled". F4, a word, Escape: "Cancelled" again, and no draft is in the list. Alt+H reads "Send a report… F4" and "Your reports" after the command palette.

1. With this axClaude and one axDown window (`notes.md`) open, Alt+W: "Window menu"; Down Arrow reads "Open windows submenu", "Recently closed submenu", "Close all windows", "Say the status F9" (Enter: the status bar is said). Right Arrow: "axKit menu": "Apps submenu", "Access layers submenu", "Claude submenu", "AI tools submenu" (Theme and the bundle's switches are the end of Options since 2026-11-26); Right Arrow on Claude: "Use Claude in axKit" (checked when it is on), "Ask about this window... Shift+F1", "Folders Claude may read...", "Claude's working folder". Right Arrow: "Help menu": "Command palette... F1", "Keyboard shortcuts", "User guide", "Claude Code resources submenu", "Send a report... F4", "Your reports", "Check for updates (axKit <version>)...", "About submenu"; the Update to item stands between the last two only while a newer release is known (section 11). Left Arrow from Window: "Options", "Context", "Navigation", "Actions", "Session". About: "Version", "Licence", "Attribution", "Privacy", "Third-party notices", "axKit guide", "axKit on GitHub"; axKit on GitHub: the browser opens the repository page.
2. Right Arrow on Open windows: "1. notes.md, axDown, <path>, 1 of 1", the full stop a pause after the number; Enter: the axDown window has the focus and NVDA reads its title. There, Alt+W, O, 1: back here, read as on any window switch. Escape closes the menu with nothing changed.
3. Alt+K, A, D: a new axDown window, Untitled; close it. Alt+K, L, C: a second axClaude (the Claude apps are the last group of Access layers, after a separator); close it.
4. Minimize the axDown window (Windows+Down Arrow), then from here Alt+W, O, 1: it is restored and has the focus. With no other axKit window open, Open windows holds one item, "No other open windows", which NVDA reads and which does nothing on Enter; Session, Open recent folder on a fresh install reads "No recent folders".
5. Close the axDown window that has `notes.md` open, then here Alt+W, R: "1. notes.md, axDown, <path>, 1 of 1"; Enter: a new axDown opens on that file. Session, Open folder, another folder: the folder you left is now "1. <folder>, axClaude, <path>" at the top of Recently closed, and closing axClaude puts the current one there; a file closed twice is listed once, at most ten items.
6. With an axDown window holding unsaved changes and Claude working here, Alt+W, C (Close all windows): the axDown window asks "Save changes?" and stays until answered; this window asks "Close axClaude?" (section 8); answer both and every axKit window is gone. With nothing to ask, Close all windows closes every window at once.

## The menu bar and Context (bundle AX-9.1, AX-9.11, 2026-11-11)

1. In the conversation on a line, Shift+F10: Context opens on "Quote this line in the message" and NVDA reads it, not the edit control's own menu; Escape: back on the line. In the message field, the same. Alt, then Right along the bar: Session, Actions, Navigation, Context, Options, Window, axKit, Help.

## 20. A window that hides on closing (FR-9.6, 2026-11-15)

The automated part is `tests/scripts/axClaude/20-hide-on-close.txt`; axHelp's plan, section 6, has the steps by ear,
since axHelp is what starts such a window and brings it up.

1. `axClaude C:\some\folder --title Helper --hide-on-close`: the window as any axClaude window; Session ends with
   Hide this window (Alt+F4) and End Claude and close this window, no Exit.
2. Alt+F4 while Claude works: no "Close axClaude?" question; the window is gone, Claude Code still in Task Manager;
   nothing is spoken and no sound plays while it is hidden. The program in front before has the keyboard.
3. Session, End Claude and close this window while Claude works: "Close axClaude?"; Keep working keeps it, and the
   next Alt+F4 hides again; Close anyway ends it.
4. With such a window hidden, sign out of Windows: no question holds the sign-out up.

## 21. Claude Code's own settings (FR-14, 2026-11-15)

Script: `tests/scripts/axClaude/26-claude-code-settings.txt` (a stand-in for Claude Code, no network; the run's own
settings file, never yours). By ear, with Claude Code signed in; the steps change your real `.claude\settings.json`
and step 5 puts it back:

1. Alt+O, C (Options, Claude Code settings): NVDA reads "Block Claude Code's feedback requests, not checked" first;
   Down through the items: the card choice checked, every other item not checked; Escape.
2. Alt+O, C, B: "Claude Code's feedback requests blocked, applies at once". Alt+O, C again: the item checked.
3. Ask Claude something, a few times over the session: no "How is Claude doing this session?" comes (the survey is
   rare anyway; this step only checks that nothing breaks).
4. Alt+O, C, Q: "Claude-drafted feedback: quiet, counted without a card, applies at once"; Alt+O, C, C: back to the card.
5. Alt+O, C, B again: "... back to Claude Code's own default, applies at once"; the item not checked. Open
   `.claude\settings.json` in axJSON: no `feedbackSurveyRate`, no `feedbackDrafts`, and every key you had is there.
6. Alt+A, O (Actions, Choose the model): "Sent", then Claude Code's model list in place of the message field, the
   current model marked; Escape: the message field back. Alt+A, F (Choose the effort) the same. While Claude
   writes a reply, Alt+A, O: "Not sent: Claude is busy".

## 22. Work in the background (FR-7.10, 2026-11-15)

The automated part is `tests/scripts/axClaude/22-background-work.txt`, with a stand-in for Claude Code that draws the
rows: the number in the status bar, the sounds by name, F8, F9 and the words. These steps need real background
work and the ear: how the three sounds sound in the app, whether they are told apart from the chimes, and whether the
number is heard. The user chose all three by ear from scripts (2026-11-15); the recurring chords replaced the breath the
same day, after the breath was heard in the app and rejected; this is the chords' first hearing in real use.

1. Ask Claude: "Run `ping -n 60 127.0.0.1` with the Bash tool in the background, then reply with the single word
   started." After the reply: three quick bell notes going up with a sparkle, softer than the chimes; nothing is spoken about the
   shell. F9: "Claude: ready", then "1 shell in the background", the mode, the session name, then the folder.
   NVDA+End reads the same or says "blank" (the reason for F9).
2. Wait: a slow soft chord that swells, rings with a long fading tail and a small bell note, about four and a half
   seconds, then 2 seconds of silence, then another chord, never the same twice running: a quiet progression that
   sounds like something going on, not like a notification, heard without effort among the ticks and speech and in
   tune with the background music (Ctrl+M) when both play. It does not cut or delay a chime, a tick or NVDA's speech.
   Ctrl+M: "Background music off", and no new chord comes; Ctrl+M again: "Background music on", and the chords come again.
3. F8: "1 shell in the background". Alt, A: the Actions menu has What runs in the background, F8.
4. When the ping ends (a minute): the same three bell notes going down, quicker and softer than the Done chime's three notes and told apart from them; the
   chord sounding rings out and no new chord comes. F8: "Nothing runs in the background".
5. Ask Claude: "Start two general-purpose agents in the background, each to wait 40 seconds with the Bash tool and
   report, and reply at once with the single word started." One rising sound for the two; the reply is spoken alone,
   no row of an agent with it. F9 says "2 agents in the background" (or "2 in the background" with their kinds).
   The chords now have a note more on top, fuller and no longer. F8: the number, then each agent's type
   and description.
6. As each agent ends: the falling sound, once each; after the first, the next chord has a note fewer (one that sounds is not cut).
7. Options, Background work: Play a sound when background work starts and ends (checked), Play a sound while
   background work runs (checked), Say background work as it starts and ends (not checked), then four choices,
   A pause of 2, 5, 10 and 20 seconds between chords, the one for 2 checked. Choose 5: "A pause of 5 seconds
   between chords" is said, and from the next chord on the pause is 5 seconds. Choose 2 again. Check Say background work as it starts and ends and repeat step 1: after the
   reply has been read, "1 shell started"; at its end, "1 shell finished". Never in the middle of a reply.
8. With background work running and Speak replies on all lines, send a message with a long reply: while the reply
   is read, no new chord starts; the next comes soon after the reading ends.
9. Ctrl+Shift+R with background work running, Restart now: no falling sound, and no new chord afterwards.
10. A dynamic workflow (FR-7.10, §4.4 item 24; the automated part is `tests/scripts/axClaude/27-workflow-progress.txt`):
    with Speak replies on all lines, ask Claude to run a workflow in the background and reply at once. The reply is
    spoken alone: never the workflow's row with its percent, never "Jitterbugging" or the mode line, never "Waiting for
    1 dynamic workflow to finish" after the turn; Ctrl+End in the conversation ends on the reply. One rising sound as
    the workflow starts, F9 says "1 workflow in the background", F8 says "Workflow <name>: <n> percent, <done> of
    <all> done, <time>", and again later with the new numbers. When the workflow ends, the falling sound.
11. Options, Background work, Show Claude Code's live progress rows in the conversation (not checked at first): checked,
    the workflow's row and the waiting row stand at the end of the conversation as Claude Code draws them, the mode line
    above them does not, and nothing of them is spoken as they change; the caret and NVDA's reading stay where you put
    them while the row changes. Unchecked: the rows leave the conversation at once.

## 23. The key test (bundle AX-8.12, 2026-11-15)

Script: `tests/scripts/axClaude/23-key-test.txt` (a stand-in for Claude Code, no network).

1. In the message field, with a few words typed: Alt+H, D, T (Help, Diagnostics, Test a key). NVDA says "Key test.
   Press any key to hear its name and what it does here. Press Escape to end." and nothing else changes.
2. F9: "F9: Say the status", and the status is not said. F4: "F4: Send a report", and no form opens. F8: "F8:
   What runs in the background". Ctrl+I: "Ctrl+I: Interrupt", and Claude is not interrupted. A letter:
   "A: types the letter", and the field is unchanged. Enter: "Enter: sends what the field holds", and nothing is sent.
   F11: "F11: no command of this window".
3. Alt alone, pressed and released: "Alt alone: opens the menu bar", and the menu bar stays closed. Ctrl+I again: only
   the combination is said, never "Ctrl alone". Alt+F4: "Alt+F4: Exit", and the window stays. Each line is heard whole
   when the keys are pressed slowly, and a new key cuts the line before it.
4. A key that Windows or another program takes (the user's case: a function key that was the snipping tool; the
   Windows key with a letter) is not said: that is the answer the test gives. NVDA+1, NVDA's own input help, says
   whether NVDA saw it.
5. Escape: "Key test ended" at once, Escape itself not named; the field holds what it held, the caret where it was.
   F9 says the status again.
6. Alt+2, then the key test again from the menu: h: "H: moves to the next heading"; Shift+H: the previous;
   Ctrl+Alt+H: "reads every heading from the caret's line to the end"; l: "L: says the line number"; the caret does
   not move. Alt+Tab away while the test runs: "Key test ended" is said as the window is left, and on coming back the
   keys act.

## 24. Every line in its place (FR-3.3a, 2026-11-15)

Script: `tests/scripts/axClaude/24-view-keeps-order.txt` (a stand-in for Claude Code, no network): a selection holds
two frames back and both arrive in order; a message sent with the caret left at the top, and one sent from a quoted
line, stand at the end. Every script of this folder also fails on the view's own ERROR line. By ear, in a long real
conversation, since the fault of 2026-11-15 came after hours:

1. While Claude writes a long reply, Alt+2, Ctrl+Home, then NVDA+Down (Say all) for half a minute, then Ctrl+End:
   the last lines are the newest, in the order Claude wrote them, and nothing new stands further up (h and Shift+H
   through the Input and Output headings: the numbers only rise).
2. In the conversation, Shift+Down over a few lines while Claude writes, wait, Escape: "Selection cleared"; Ctrl+End:
   as in step 1.
3. With the caret left in the middle of the conversation, Alt+1, a message, Enter; Alt+2, Ctrl+End, Shift+H: the
   newest Input heading is the message just sent, and the line the caret was left on has nothing new around it.
4. After a long session, Help, Diagnostics, Copy diagnostics (or the log file `axClaude.log`): no line "the view's
   text was not the transcript's". When there is one, send it with F4: it says which edit went wrong.

## 25. Events and grounding (FR-15, docs/axClaude/events-and-grounding.md, 2026-11-15)

How axClaude learns what Claude Code is doing (events-and-grounding.md EG-11.6, which calls this section 23; 23 and 24
were taken). A step is added with each step of that document's build plan. For what the core is not yet in charge
of (reply speech, the background number), every section above is the check that nothing heard has changed;
since 2026-11-17 it is in charge of the state (step 4), and sections 2, 5, 6 and 8 are the check that the status,
"Queued" and the close and restart questions are right with it, and of "Done" (step 5), for which sections 2, 5, 9,
12 and 20 are the check that "Done" comes where it came before and is silent where step 5 says so.

Script: `tests/scripts/axClaude/28-event-sources.txt` (a stand-in for Claude Code that also writes a turn's marks and
the bell, no network).

1. Options, Developer: Events from Claude Code's hooks and Ground the conversation in Claude Code's session file are
   both checked. Say the event sources: "Events. Marks: 0. Hooks: not passed, version. Session file: not found. Core: in
   charge of state and Done.", cutting off other speech (the script's stand-in says it is version 0.0.0, older than the events' table, so
   it gets no hooks; step 2 has one that does). A message, and "Done"; the command again: "Marks: 3". Ground the
   conversation in Claude Code's session file: "Grounding in Claude Code's session file off", and the command says
   "Session file: off"; the item again: "... on", and "Session file: not found". Events from Claude Code's hooks:
   "Events from Claude Code's hooks off, from the next start of Claude", and the command still says "Hooks: not
   passed"; Ctrl+Shift+R, Enter, "Ready": "Marks: 0. Hooks: off."; the item again: "... on, from the next start of
   Claude". By ear, in a real conversation with either switch on or off: nothing sounds different from before, the
   command's Marks number grows by three with each turn, and Help, Diagnostics, Copy diagnostics holds the lines
   that start "Event core:", "Marks:", "Hooks:", "Session file:", "Gate:" and "Grounding:", numbers and fixed words
   only.
2. Claude Code's events through its hooks, without Claude Code (script `30-hooks-stand-in.txt`: the stand-in of
   `tools/AxAutomate` plays Claude Code, reads the file the window passed with `--settings` and starts `AxKit.exe hook`
   for each event; EG-2). "Ready"; a few seconds later Say the event sources: "Hooks: on, 1 received." (the session's
   start). A message, "Done"; then "Hooks: on, 2 received." (the turn's stop, which comes after the turn's
   end). An event that names another session and a start event that names a file outside Claude Code's projects
   folder: "Hooks: on, 3 received.", the first counted apart, the second's path not used. A second window on a
   stand-in that says it is Claude Code 2.1.324: "Hooks: not passed, version.". A third window on a stand-in that
   takes four seconds to say its version: "Ready" comes as always, about two seconds after the window opened, and
   "Hooks: not passed, version."; some seconds later Ctrl+Shift+R, Enter, "Ready": "Hooks: on, 0 received." (that
   stand-in starts no hook). In the first window, Events from
   Claude Code's hooks, Ctrl+Shift+R, Enter, "Ready": "Hooks: off."; the item again, Ctrl+Shift+R, Enter, "Ready":
   "Hooks: on, 1 received.". Nothing else is said in any of this, and nothing sounds different from step 1.
3. Claude Code itself with the hooks (script `31-hooks-live.txt`, a live session; the check for a new Claude Code,
   docs/axKit/automation.md section 4). A fresh folder, the trust answer, "Ready": no question titled "Settings
   Warning" comes, at the start or later. "Reply with the single word ok.", "Done"; a few seconds later Say the event
   sources: "Hooks: on, " and a number, never "passed, none received". By ear, at the window's start: "Ready" comes
   as soon as it did before (the window may wait up to two seconds for Claude Code's version before it starts Claude
   Code; in the runs of 2026-11-15 the answer was there already or came within 78 ms), and a message sent in that
   moment says "Claude is starting" and stays in its field. By ear, Ctrl+Shift+R, Enter and closing the window:
   whether either takes noticeably longer than with Events from Claude Code's hooks off (measured that day on a busy
   computer: 0.8 s without hooks, 0.8 to 1.7 s with them, since Claude Code runs its hook for the session's end
   before it ends).
4. The state from the core (script `34-state-from-events.txt`, the stand-in of `tools/AxAutomate` with hooks and the
   session file; EG-6.1 to EG-6.4, 2026-11-17). A message, "Sent"; Claude takes it up with its start mark and a
   screen that shows neither a spinner nor a mode line: F9 says "Claude: working" all the same. A second message is
   typed. The turn's end marks and the bell come, the reply's rows not yet: F9 says "Claude: ready", and Enter in that
   moment says "Queued", not "Sent". The reply's rows arrive and Claude takes the second message up: in the
   conversation the first reply's last row and the turn's summary row stand before "# Input 2", the message, "# Output
   2 Reply from Claude" and its reply. Say the event sources: "Marks: 6", "Session file: followed" (the file the
   session's start event named) and "Core: in charge of state and Done.". A second window started with the file-only setting
   `eventCore` set to `shadow`: "Core: in shadow."; the same start mark and screen: F9 says "Claude: ready", and a
   message sent then says "Sent", as before the core. By ear, in a real conversation (sections 2, 6 and 8 with
   their live scripts): the status says working from the moment Claude takes a message up until its turn ends, also
   between two tool calls when the spinner is off the screen for a moment; the background music, when on, starts and
   stops with it; a message sent in the half second after a turn's bell says "Queued" and stands after that turn's
   reply; the reply speech and the sounds are as they were ("Done" is step 5's).
5. Done from the core (script `35-done-after-the-reply.txt`, the stand-in of `tools/AxAutomate` with its session
   file, Speak replies all lines; EG-5.6, EG-6.5, 2026-11-17). A message; the turn's end marks and the bell, and the
   reply's rows 80 ms later: the reply's words, then "Done" with the three falling notes, never "Done" first. A
   second message, and Ctrl+I while Claude works: the end marks come with no bell, then what Claude had of
   the reply and its "Interrupted" row, which are spoken; no "Done", no chime, and F9 says "Claude: ready". A third
   message, for which a tool asks permission: the bell rings with no end mark, and the question is asked in the
   message field's place with its own chime; no "Done". Its answer, the tool's output, the end marks and the bell,
   the reply: its words, then "Done". A start mark and the end marks at once with no bell (the note Claude Code
   writes when it hands the prompt back): nothing is said and nothing plays. Say the event sources: "Core: in charge
   of state and Done.". A second window started with the file-only setting `eventCore` set to `shadow`: "Core: in
   shadow.", and the first turn says "Done" 400 ms after its bell, as before the core. By ear, in a real conversation
   (sections 2, 5, 9, 12 and 20 with their live scripts): "Done" comes right after the last reply, sooner than
   before after a short reply and never in front of the reply's words with Speak replies on; Ctrl+I on a
   running reply and Send queued messages now with a message waiting end that reply without "Done", and the queued
   message's own turn ends with one; a question from a tool is asked without "Done", and "Done" comes when the
   answered turn has ended; in a window put away with Alt+F4 while Claude works (section 20), nothing is heard when
   the turn ends, and one "Done" with its chime comes after the window is brought up, also when several turns ended
   meanwhile.
6. A turn Claude Code begins by itself (script `36-a-turn-claude-began.txt`, the stand-in of `tools/AxAutomate` with
   its session file, Speak replies all lines; SPEC.md FR-7.3b, EG-4.6, 2026-11-17). A message, its reply and "Done":
   "Claude goes on by itself" is not said. Then a turn nobody sent, as Claude Code starts one when work in the
   background ends: F9 says "Claude: working", and "Claude goes on by itself" is said once, without cutting off other
   speech; then the reply's words and "Done". Options, Announcements, "Claude goes on by itself" when a turn starts
   that you did not send: "..., not checked"; the next such turn says its reply and "Done" and not the line. By ear,
   in a real conversation: ask Claude to run a command in the background that takes some seconds (`sleep 20`), and
   wait without sending anything; when the command ends, the working music starts, "Claude goes on by itself" is
   said, and Claude's reply and "Done" follow. Whether the words are right and come at the right moment, and
   whether a turn you sent yourself ever says them.
