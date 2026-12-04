# NVDA test record

What was checked with NVDA, against which version, and with what result. When each goal last passed is in `docs/axKit/workflow-record.json`, written by the pass itself from 2026-11-16 on; this page keeps what a pass found. The passes before the full pass of 5.10.0 (2026-11-18), from 2026-10-22 on, were taken out on 2026-11-17 and 2026-11-23 and are in the git history of this file; what they left owed is in the Owed sections below. The plans are each app's `docs/<app>/nvda-test-plan.md`; the files they use are made by `manual_tests/prepare.ps1` (`manual_tests/_main.md`).

## How to add a pass

Add a section under this one, above the earlier passes, so that the newest comes first: the date, the version, the commit tested, who ran it and how the result was given, and the environment: the NVDA version, the synthesizer and the Windows build (so that a regression is dated to an NVDA release rather than to some time). Under it, one table per app with a line per section of its plan: the steps run and the result, Passed, Failed (with what was heard) or Not run. A step that fails gets a line of its own with what NVDA said and what it should have said, and the bug's fix names the step. When a plan gains or loses steps, the next pass lists them as the plan has them then.

## 2026-12-02: the full pass, the first since 2026-11-26, and its failures played again; by the assistant with NVDA listening (`main` 23c507ae, then fdb14797)

`.\nvda-pass.ps1`, every app's scripts and the NVDA-only scripts, the maintainer away for eight hours and asked first
("Yes, run it while I am away"), behind the spoken countdown, the same NVDA, voice and Windows as below, the capture
add-on 0.2.0, Claude Code 2.1.334. 15:21 to 17:12, 271 scripts: 247 passed; 1,857 goals passed, 21 failed, 144 not
run, each of those behind a failure. Heard in it for the first time: everything since 2026-11-26, among it the moves
in the editors, the lists and axJSON, the keys that moved, the shared item window, axChatLocal, the forms' keys, and
the day's own changes (the AI tools without pairing, the field's caret).

What it found, by cause (`C:\Temp\axkit-tools\nvda-triage.md` and `nvda-triage-2.md` hold each line):

1. **A real fault, made the same day and never released** (23c507ae): the focus arriving in a conversation sent a
   selection message that the conversation's text took for NVDA's Say all, and held new output four seconds: a
   bookmark announced that k could not find, reply lines late (axClaude 04 and 07, axTerminal 04). Fixed in 23a32e44,
   with a test; heard right in the replay.
2. **Scripts that pressed inside a notice's key hold** (AX-6.4, the hold of 2026-11-27 and 28: a notice holds Enter,
   Escape and Space for a second after it appears, also one the user opened from a menu): axClaude 01, 08, 09, 11, 17,
   18, 19, 21, 60, axHelp 01, axDown 07 and 11, and the NVDA-only axClaude-offered-command and
   axCalc-keys-from-a-menu. They are live or NVDA-only, so the hold had never been played against them. Each waits
   1100 ms before the key now; the options script needed it before every answering key, since which press lands in
   the hold depends on how busy the computer is. Not the app's fault; but it shows the hold from the user's side: a
   notice he opened himself refuses his Escape for a second, with the Refused sound. For him to decide (the item).
3. **The script, not the app**: axClaude 02 wrote the settings file before the first window had closed, and the closing
   window saved over it (the settings change of Q2b removes the cause itself); `expect closed` added.
4. **Not found**: axChatLocal 07: with NVDA listening, letters typed in the first fraction of a second after the rename
   form opened did not reach the field, twice, and Enter then said a wrong name. Nothing in the code takes letters;
   the script waits a second before it types and passes. Owed by hand, below.
5. **The screen source alone**, which Q4 deletes, not fixed: axClaude 05, 12 and the last goal of 18: a message is
   refused with "Claude's prompt row held other text" and given back to the field; nothing is lost.
6. **The runner**: axStart 01 and axTask 22: on the NVDA tier a `burst` is separate presses with a pause, so the window
   rightly says each row and the `refuse said` after it fails. The known flake of the NVDA-only axDown-notices (NVDA
   says only "cancel") came once and passed in the replay.

The replays, the same day on fdb14797 (`-Only`, the last three without a new build, the scripts alone having changed):
25 scripts at 18:18, 15 passed, with the new `83-field-caret-returns` (the caret back where it was after Tab, heard
with NVDA); then six, then two, then the options script twice. At the end every one of the 24 passes but axClaude 05,
12 and 18 (cause 5) and axStart 01 and axTask 22 (cause 6).

What it left owed by hand is in the section "Owed: letters typed the moment a form opens" below.

## 2026-11-26, evening: axClaude after the usage-limit row and Done with its reply; by the assistant with NVDA listening (`main` b0a52d43)

`.\nvda-pass.ps1 axClaude`, the maintainer away for eight hours at his word ("ok i am away for eight hours, please
work autonomously"), the same NVDA, voice and Windows as below: 64 scripts, 63 passed; 398 goals passed, 1 failed,
1 not run. Heard: Done with the reply line it ends (FR-7.2a), the live scripts 17 and 06 after the fix of Claude
Code's usage-limit row, the AI tools at a start (60), the stream's scripts again. Failed: `30-hooks-stand-in` line 94,
"Events from Claude Code's hooks off, from the next start of Claude" announced and not spoken, as in the full pass
and unlike its rerun: two runs of three; its item, "the words after the hooks switch in the menu are cut off".

## 2026-11-26, afternoon: the stream's scripts after its second round; by the assistant with NVDA listening (`main` 94e87522)

`.\nvda-pass.ps1 axClaude -Only '*-stream-*'`, the maintainer still away at his word, the same NVDA, voice and
Windows as below: 19 scripts, 56 goals, all passed, among them the new 55 to 59 (a command of the screen alone, No
and tell Claude why, what a tool printed, choosing an earlier conversation, plan approval) and the NVDA-only
`axClaude-stream-refused-why`, and the live 48, 49 and 52 with Claude Code 2.1.332.

## 2026-11-26: the full pass after the key moves, the titles and the stream's first round; by the assistant with NVDA listening (`main` 27581744)

`.\nvda-pass.ps1`, every app's scripts and the NVDA-only scripts, the maintainer away for four hours at his word ("i
am away for the next four hours so please work autonomously"), behind the spoken countdown, the same NVDA, voice and
Windows as below. 222 scripts: 217 passed; 1,362 goals passed, 5 failed, 2 not run. Heard in it for the first time:
the key moves of 2026-11-26 in every window (F7, F8, F9, Ctrl+Delete, Ctrl+Enter, F1 and Ctrl+Comma), the windows'
titles of d91881b8, and the stream's first round (scripts 55 and 56).

| What | Result |
|---|---|
| `axClaude/30-hooks-stand-in` | Failed once ("Events from Claude Code's hooks off" not spoken in 15 s); passed in the rerun, 7 goals: timing |
| `axClaude/53-permissions-search` (live, Claude Code 2.1.332) | Failed: Enter on "Search the rules (/)" gives no field; its item, "the permissions search live script fails at its search step" |
| `zz-nvda/axClaude-own-words`, `zz-nvda/axClaude-stream-refused-why` | Failed twice: each checked one sentence with `expect said` and then `expect spoken`, and `expect said` already waits for NVDA's speech (automation.md), so the second found nothing new. The repeated lines removed; both passed |
| `zz-nvda/axDown-notices` | Failed twice at "Command palette": the palette's title is cut by the focus landing in its field, and NVDA reads "Search commands" after the notice's sound, as an opening is heard (a sound, not words). The script now expects the field; it then failed once at its last Escape (NVDA said nothing but a cancel) and passed in the next run |

## 2026-11-25, evening: axTerminal's screen view; by the assistant with NVDA listening (`main` 5a68687d)

- `tests/scripts/axTerminal/14-screen-view.txt` with Windows' edit 1.2.1: 4 goals passed, every expected
  announcement also spoken by NVDA: the view's name and the program's line on the switch, "Reading the screen" and
  "Keys to edit" on Ctrl+Space, "New File, Ctrl+N" for the open menu's entry, the field back after edit ends.
- Not settled by the pass, still owed: whether Up and Down in edit are read in time, whether the marked entry is cut
  by NVDA's line reading, how the box characters sound (the Owed section of the screen view).

## 2026-11-25: the day's changes; by the assistant with NVDA listening (`main` e8de38c8)

`.\nvda-pass.ps1 -Only` ten scripts, the maintainer away for eight hours at his word ("i will go away for eight
hours, please work autonomously to finish everything you can"), behind the spoken countdown, the same NVDA, voice
and Windows as below. 23 goals passed, 1 failed, 5 not run; 8 of 10 scripts passed.

| What | Scripts | Result |
|---|---|---|
| axTask, Ctrl+N typing the title in the list (TK-4.3b) and the title's date and !priority (TK-4.3c): `13`, `26` | 2 | Passed |
| axStart, what was closed lately among the matches (AS-2.5): `05-recently-closed` | 1 | Passed |
| axClaude over the stream, Claude's questions with the answer's record in the conversation: `42-stream-questions` | 1 | Passed |
| axClaude, Ready as the window opens: `25-edit-modes`, `29-stand-in-turn` | 2 | Passed |
| A template in a form's field (TP-5.5): `axTask-template-in-a-form` | 1 | Passed |
| axDown's notices: `axDown-notices` | 1 | Passed |
| axMedia, a first file that cannot play as the window opens: `03b-cannot-play` | 1 | Failed: "Cannot play a-broken.mp3" was raised after the hold and not spoken; NVDA said the window, the list, the row and "Playing b-good.wav" |
| axClaude over the stream, the trust question as the window opens, then Choose the model and the effort: `50-stream-choices` | 1 | Failed at its first step: the notice's title "Start Claude Code in this folder?" not spoken (NVDA read the window, the message field and the notice's text); the four goals after it not run |

Both failures are one cause: NVDA read the newly active window later than the hold of 2026-11-25 waits, and that
reading cancelled the words. Its item: "what a window says as it opens is still cut off by NVDA's late reading".
The template in a form's field, whose menu NVDA had not read in three passes, passed here. Later the same day, with
the hold lengthened (8619dd26), `03b-cannot-play` and `50-stream-choices` passed with NVDA, 6 goals; and the search
of the permissions screen (`53-permissions-search`, live, Claude Code 2.1.332) passed with NVDA, 3 goals.

## 2026-11-24, evening: the day's changes and the afternoon's failures; by the assistant with NVDA listening (`main` 5d86519e and the fix after it)

`.\nvda-pass.ps1 -Only` eleven scripts, the maintainer away for the evening at his word ("i will be away for eight
hours and want you to work autonomously"), behind the spoken countdown, the same NVDA, voice and Windows as below.
50 goals passed, 2 failed, 1 not run; then the one script again after its fix.

| What | Scripts | Result |
|---|---|---|
| axClaude after an interrupt (FR-2.3a, Claude Code 2.1.332), its options with F1's every key, `25-edit-modes`, `29-stand-in-turn`, `axClaude-say-all` | 5 | Passed |
| axTask's Set and Clear fields (`28`) and the history of a list (`29`, TK-4.11) | 2 | Passed |
| axDown's Go to line and Find (`04`, the field under the text), `axDown-notices` | 2 | Passed |
| `axTask-template-in-a-form` (TP-5.5), the templates as Windows' own menu | 1 | Failed, then **passed** after the fix |
| `axMedia\03b-cannot-play` | 1 | Failed, below |

Found:
- `axTask-template-in-a-form.txt` step 24: an unexpected error as Shift+F10 opened the menu: `NativeMenu` declared
  `PostMessage` with exact spelling, and user32 has only `PostMessageW`. It uses `User32.PostMessage` now; heard again
  alone: "Thanks" was spoken in the field's menu, Enter put it in. The forms' templates are heard for the first time.
- `axMedia\03b-cannot-play.txt` step 20, a second time: "Cannot play a-broken.mp3" said as the window opens is cut off
  by NVDA's reading of the window and its list, while "Playing b-good.wav" a moment later is heard. Written on the
  item of announcements NVDA leaves out.

## 2026-11-24: every app and the NVDA-only scripts; by the assistant with NVDA listening (`main` e8536af1)

`.\nvda-pass.ps1`, behind the spoken countdown, after the maintainer's yes through the question tool, the same NVDA,
voice and Windows as the passes below. 204 scripts, 1287 goals passed, 7 failed, 19 not run; 14:19 to 15:41.

| What | Scripts | Result |
|---|---|---|
| The day's changes: Saved alone (axTask, axTemplate), the entering sound at every showing (axStart, axClip, axHelp), Set fields and Clear fields (axTask `28`), the AI tools' Open question (mcp `01`), axFile's new files of each kind, the list guard (axTerminal `02-commands`) | 14 | Passed |
| Every other app's window scripts | 179 | Passed but five, below |
| NVDA-only | 8 | Passed but three, below |

Found:
- `axTerminal\02-commands.txt`, which failed in the pass below on Windows Forms' list error, passed: the guard in
  `AxKitList` holds. Its item is done.
- NVDA did not speak an announcement made as the window opened, while it read the window and the focus:
  `axClaude\25-edit-modes.txt` step 13 and `axClaude\29-stand-in-turn.txt` step 20 ("Ready"),
  `axMedia\03b-cannot-play.txt` step 20 ("Cannot play a-broken.mp3", which passed in the pass below), and
  `axDown-notices.txt` step 15 ("notes.md" after Escape from the palette, passed below). The window said each one;
  the same race as axTerminal's `13-handed-command` on 2026-11-19, which passed three times when run alone. Heard
  again in the next pass.
- `axClaude\05-modes.txt` step 124 and `axClaude\09-options.txt` step 133, live turns of Claude Code: the second
  reply did not begin within 60 seconds, and with "first lines" the reply's first line was heard as "Alpha", the
  first line of the reply before. Run again on the hidden desktop: 05 failed at the same step with Claude Code
  2.1.331 and passed with 2.1.330. A recording showed why: 2.1.331 puts an interrupted message back on its prompt,
  and the next message was typed after it, the two sent as one. The window empties that prompt first now (axClaude
  SPEC.md FR-2.3a); 05 passes with 2.1.331. The "Alpha" of 09 did not come again; 09 then failed at step 200, where
  F1 now ends with every key of the window (AX-7.2a): the script steps back over that part, and 09 passes.
- `axClaude-say-all.txt` step 35: Claude Code still working 10 seconds after its reply was read, as in the pass
  below; a live script, waiting on the network.
- `axTask-template-in-a-form.txt` step 24: the field's menu opened ("Context menu") and held no template, as it
  should while the forms' templates are switched off (TP-5.5); the script waits for them.
- The command inventory lacked four rows of axHelp's axKit menu (Claude's working folder and program, the sounds
  folder, the update switch); written from axHelp's scripts.

## 2026-11-24: the moved hotkeys and a template of several lines; by the maintainer, by ear (`main` a1066a05)

After his rebuild. Passed:
- Ctrl+Shift+Comma brings up axClip, and Ctrl+Shift+Period takes axHelp's screenshot (bundle AX-8.11).
- A template of two lines from the launcher into PowerShell: the launcher asked how to put it in before pasting
  (axTemplate TP-4.8).
- The same template into axTerminal's command field went in with both lines, as TP-4.8 says for a field of several
  lines where Enter sends; Enter then ran both commands, and both echoes were heard.
- Ctrl+F1 with a menu of the window open opens axStart (bundle AX-6.6a), the bug he found on 2026-11-24.

## 2026-11-24: every app but axClaude, and the NVDA-only scripts; by the assistant with NVDA listening (`main` 96a4f3c3)

`.\nvda-pass.ps1 -Skip axClaude`, behind the spoken countdown, after the maintainer's yes through the question tool,
the same NVDA, voice and Windows as the passes below. 155 scripts, 1017 goals passed, 11 failed, 11 not run.

| What | Scripts | Result |
|---|---|---|
| Every app's window scripts but axClaude's: forms, Favorites, the list's own order, axHelp's offer, the drafted report, the titles | 147 | Passed but three, below |
| NVDA-only: `axDown-dialog-focus`, `axDown-notices`, `axFile-letter-backwards`, `axTemplate-put-in`, `axTerminal-handed-command` | 5 | Passed |
| NVDA-only: `axCalc-keys-from-a-menu` (AX-6.6a), `axTask-template-in-a-form` (TP-5.5), `axClaude-say-all` | 3 | Failed, below |

Found:
- `axMedia\04-text-notices.txt` step 48, `mcp\05-run-asks-in-a-list.txt` step 40 (and `axClaude\18-offered-command.txt`
  step 128, not run): the scripts named the update switch under Options, General, where it was until it became the
  bundle's one switch in the axKit menu (77b6345f). The scripts mended; both pass on the hidden desktop.
- `axCalc-keys-from-a-menu.txt` step 12: Alt+S opened Session on its first item, Save history, where the script
  expected Exit. The key under test was never reached; the script mended, heard again in the next pass.
- `axTask-template-in-a-form.txt` step 24: Shift+F10 in a form's field opened nothing. The window now opens the
  field's own menu itself while a notice shows (`AxKitForm.ShowFieldMenu`); the hidden desktop cannot open a menu,
  so it is heard again in the next pass.
- `axTerminal\02-commands.txt` step 148: an unexpected error inside Windows Forms' list code, as a list was destroyed
  while NVDA read it (Collection was modified, `ListBoxAccessibleObject.ResetListItemAccessibleObjects`). The script
  passes on the hidden desktop. Its item: "axTerminal: an unexpected error in Windows Forms' list as a list closes,
  with NVDA listening".
- `axClaude-say-all.txt` step 35: Claude Code was still working 10 seconds after its reply was read; a live script,
  waiting on the network. Not mended.

Two short passes after, the same day, of `axCalc-keys-from-a-menu` and `axTask-template-in-a-form` alone, each after
the maintainer's yes:
- b99ba578: both failed again. The runner's focus does not see a menu's item, while NVDA said it ("Session expanded
  ... Save history"): menu checks read `expect spoken` since (d781e3d8). The form's menu still opened nothing: F10 is
  the menu key, and its release closed a menu shown at once; it waits for the keys to be up since.
- d781e3d8: `axCalc-keys-from-a-menu` **passed**: Ctrl+F5 from an open menu opens axDown, F1 from an open menu shows
  the keys (bundle AX-6.6a). `axTask-template-in-a-form` failed a third time, NVDA heard only cancels after
  Shift+F10; the forms' templates (TP-5.5) are switched off until a pass hears them.

## 2026-11-23: axTemplate's launcher, axClip, axStart; by the assistant with NVDA listening (branch `axfile-navigator` 89d4ac77 to 941301c4)

`.\nvda-pass.ps1 -Only` axTemplate's, axClip's and axStart's scripts and `zz-nvda\axTemplate-put-in.txt`, from the
branch's own folder, behind the spoken countdown, each pass after the maintainer's yes through the question tool,
the same NVDA, voice and Windows as the passes below. Three passes, the third of the paste script alone.

| What | Scripts | Result |
|---|---|---|
| axStart, all four scripts | 4 | Passed (89d4ac77) |
| axClip, all four scripts | 4 | Passed (941301c4) |
| axTemplate's browser and launcher, `01-start` to `03-launcher` | 3 | Passed (941301c4) |
| axTemplate's paste into axDown, `axTemplate-put-in.txt`: Enter puts the template in, the caret at `{caret}`, the clipboard's text of before given back, Ctrl+Enter around a selection | 1 | Passed (941301c4 with the script's waits) |

Found and mended on the way:
- 89d4ac77, `03-launcher.txt` step 68: Shift+Enter said "Copied" as the window hid, and NVDA never spoke it, since
  it reads the window the front goes back to. The maintainer chose "Hide, say nothing" for axTemplate and axClip
  (941301c4; axClip CP-4.2, axTemplate TP-4.4).
- 89d4ac77, `axTemplate-put-in.txt` step 21: the launcher was started with `launch`, which waits for a start that
  hands over and ends; it is the run's second window, so `start`.
- 941301c4, the same script, step 32: the caret landed three characters short. The runner's `use` takes the front
  with Alt held for 50 ms, and it ran while the launcher sent its Left keys, which became Alt+Left. The script waits
  for the paste to end before `use`; the launcher is unchanged.

By ear, and the maintainer's: the paste, the caret and the clipboard in his own programs (Word, a browser, a
terminal), where a program that indents or pastes late can differ (TP-D5, TP-D6).

## 2026-11-23: axTemplate's browser; by the assistant with NVDA listening (branch `axfile-navigator` e8120737)

`.\nvda-pass.ps1 axTemplate`, from the branch's own folder, behind the spoken countdown, the maintainer away at his
word, the same NVDA, voice and Windows as the pass below, the build 5.10.0 of commit e8120737, the tree clean: 2
scripts, 13 goals and checks, all passed at the first run.

| Plan section (`docs/axTemplate/nvda-test-plan.md`) | Scripts | Result |
|---|---|---|
| 1 Start, 2 A new template, 3 The fields, 4 Rename, delete, undo: the empty list's line, F1, Ctrl+N with the name asked and a taken name refused, Text written in the field of several lines, a check set, Ctrl+Enter "Copied", F2 and the Title field "Renamed", Delete after its question, Ctrl+Z for the deletion and for the rename | `01-start.txt` | Passed |
| 5 Several at once, and reading again; 6 A file that is no template: "broken, not a template" and its refusals, a kept value's line, two selected and deleted with one Ctrl+Z, F5 | `02-several-and-not-a-template.txt` | Passed |

Not run, since no script reaches it: 5.3, a change made in axJSON shown on coming back to the window; 1.3, Alt+F4.
By ear, and the maintainer's: how the pane of eleven fields reads (Title, Text, nine checks), and the words of the
delete question.

## 2026-11-23: templates in the editors; by the assistant with NVDA listening (branch `axfile-navigator` 07b23771)

`.\nvda-pass.ps1 -Only` every script of axDown, axJSON and axPreview, from the branch's own folder, behind the spoken
countdown, the maintainer away at his word, NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the
build 5.10.0 of commit 07b23771, the tree clean: 34 scripts, 219 goals and checks, all passed at the first run.

| What | Scripts | Result |
|---|---|---|
| axDown, `18-templates.txt`: Link around a selected word with the address typed between the round brackets, Table with a word typed into its first cell, a template of the user's own from the command palette with the selection carried in, "insert template" in the palette, one undo, the refusal in navigation mode; "Link inserted", "Table inserted", "Meeting inserted" spoken | 1 | Passed |
| axDown's other scripts, axJSON and axPreview on the editor shell with the templates menu and the Templates folder item | 33 | Passed |

By ear, and the maintainer's: whether "inserted" is the right word, and how the caret's place after a template feels.

## 2026-11-23: the navigators after four changes from the maintainer's answers; by the assistant with NVDA listening (branch `axfile-navigator` a99a6c08)

`.\nvda-pass.ps1 -Only` every script of the eight navigators (axFile, axGIT, axProcess, axTask, axPass, axMCP,
axAutomate, axMedia), from the branch's own folder, behind the spoken countdown, the maintainer away at his word
("i am away for awhile so please work autonomously"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro
10.0.26200, the build 5.10.0 of commit a99a6c08, the tree clean: 70 scripts, 539 goals and checks, all passed at
the first run.

| What | Scripts | Result |
|---|---|---|
| The edge sound in a list that holds nothing, and in a list of one item (axTask, `23-edge-in-small-lists.txt`): Up, Down, Home and End | 1 | Passed |
| The command palette with commands only: in axFile the start of a folder's name says "No commands match …", a command's name runs it (`05-text-notices-axkit-menu.txt`) | 1 | Passed |
| Ctrl+N, F2 and Delete in the details pane of axTask and axPass: the knock of a key with no command, nothing opened or changed | 2 | Passed |
| axFile, axGIT and axProcess on the navigator's shared work state (one piece of work at a time, a read whose late answer is dropped): every script | 26 | Passed |
| The other scripts of the eight navigators | 40 | Passed |

## 2026-11-22: the caution of a handed command as axTerminal's field name; by the assistant with NVDA listening (branch `axfile-navigator` 656663e1)

`.\nvda-pass.ps1 -Only` every script of axTerminal, axTask's `19-list-actions.txt` and the new NVDA script
`tests/nvda-scripts/axTerminal-handed-command.txt`, from the branch's own folder, behind the spoken countdown, the
maintainer away at his word, NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of
commit 656663e1: 15 scripts, 83 goals and checks.

| What | Scripts | Result |
|---|---|---|
| axTerminal, every script; in `13-handed-command.txt` the field's name is the caution while the line stands there as it came, "Command" once a letter is typed, the caution again when the letter is taken back, "Command" after the line was sent | 13 | Passed |
| axTask, `19-list-actions.txt`: the action that hands a command to axTerminal; the new window's field under its caution | 1 | Passed |
| The NVDA script: what NVDA itself speaks as the window opens | 1 | Failed at the first run on an expectation of the script's own, corrected, then passed |

What NVDA said as the window opened, from the report: the window's title, then "Command, put here by another program
and not sent. axKit checked nothing of it: read it, and press Enter only if you want to run it edit multi line" and
the command, in one piece of speech: the caution before the command, with nothing that could come between or cut
it off. The script had asked for the command's text as a second piece and found it already spoken with the first;
it asks for the name alone now. With a letter typed and taken back NVDA said the letter twice and no word about
the field's name changing; after Enter, "Sent" and "Done" and no more. The caution is spoken once, not a second
time as an announcement. This closes the failure of the pass at f8f3c2e6 below.

## 2026-11-22: Ctrl+Q on a row with detail lines, and axClaude's keys while Claude is stopped; by the assistant with NVDA listening (branch `axfile-navigator` 60954e9f)

`.\nvda-pass.ps1 -Only` every script of axAutomate, axTask, axPass and axMCP and axClaude's `08-lifecycle.txt`, from
the branch's own folder, behind the spoken countdown, the maintainer away at his word, NVDA 2025.3.3 with the OneCore
voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 60954e9f, the tree clean: 35 scripts, 279 goals and
checks, all passed at the first run.

| What | Scripts | Result |
|---|---|---|
| axAutomate: every script; in `02-run.txt` the new check, Read in full on a step says the step and every line of its details ("2. Expect the focus: Nothing like this, failed" and "Last run: failed. Not within 10 s" in one announcement, spoken) | 5 | Passed |
| axTask, axPass and axMCP on the item window whose Ctrl+Q reads a row with its detail lines | 29 | Passed |
| axClaude, `08-lifecycle.txt`, live with the real Claude Code: with Claude stopped, the interrupt says "Claude stopped. Ctrl+Shift+R starts it", spoken, as a message sent then does | 1 | Passed |

## 2026-11-22: the list under a field in the hotkey windows and the palette, and axDown's format commands; by the assistant with NVDA listening (branch `axfile-navigator` ef8f3671)

`.\nvda-pass.ps1 -Only` every script of axStart, axClip, axHelp, axDown, axJSON and axPreview, from the branch's
own folder, behind the spoken countdown, the maintainer away at his word (NVDA passes without his approval), NVDA
2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit ef8f3671, the tree clean: 43
scripts, 270 goals and checks, all passed at the first run.

| What | Scripts | Result |
|---|---|---|
| axStart and axClip with the list under the field as the bundle's list (framework step 12): typing, the first match said, Down, Up, the page keys, first and last, the edge sound at an end, nothing found | 8 | Passed |
| axHelp, its two scripts, which are live: the window, the hotkey, the conversation started with the real Claude Code | 2 | Passed |
| axDown, every script, the command palette among them (its list is the same list now), and the new `17-format.txt`: a heading by Shift+Alt+Right and Shift+Alt+Left and from the menu, bold on a word by Ctrl+B, italic on a selection, list items on two lines and one undo, the refusal in navigation mode; every sentence spoken by NVDA ("Heading 1", "No heading", "Bold on", "List item on, 2 lines") | 17 | Passed |
| axJSON and axPreview on the editor shell that takes an app's format commands | 16 | Passed |

The pass ended with the note that the command inventory was stale for axHelp: "Entry sounds", an item of Options,
Text since the entry sounds came (step 2), was never written there, since axHelp's scripts are live and are left
out of every run of the folder. Written after the pass by one more run of axHelp's first script, on the hidden
desktop. By ear, and the maintainer's: the three keys of the format commands and the words "on" and "off"
(docs/axDown/SPEC.md AD-12.6).

## 2026-11-22: the console window's shared field, menus and session steps; by the assistant with NVDA listening (branch `axfile-navigator` f8f3c2e6)

`.\nvda-pass.ps1 -Only` every script of axClaude, axTerminal and axCalc, from the branch's own folder, behind the
spoken countdown, the maintainer away at his word (NVDA passes without his approval; the real Claude Code for this
step, with the small model), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of
commit f8f3c2e6, the tree clean: 65 scripts, 377 goals and checks; 64 scripts passed at the first run.

| What | Scripts | Result |
|---|---|---|
| axClaude on the console window's shared field keys, places, Sounds and done menus, closing question, restart and folder switch (framework step 11): the stand-in scripts and the live ones with the real Claude Code | 48 | Passed |
| axTerminal on the same: every script but one | 12 | Passed |
| axTerminal, `13-handed-command.txt`, step 15: the window said the caution of a handed command ("A command is in the command field, not sent. Another program put it there, and axKit checked nothing of it...") and NVDA did not speak it: it read the window's title, the field with the command, the shell's first lines and "Ready" | 1 | Failed once; passed three times in a row when run alone right after |
| axCalc: every script | 4 | Passed |

The failure is a race that is older than this step: what a window says before it is active is raised half a second
after its first activation, and NVDA's own reading of the window can come after that and cut it. It has its own
item in the priorities list, High, with two ways to make that caution certain. Before the pass, six live scripts of
axClaude (start, a message and its reply, reading, the folder, the lifecycle, the options) passed on the hidden
desktop with the real Claude Code, three after the first part of the step and three after the last.

## 2026-11-22: Filter and Sort by in every navigator, and axMedia's Ctrl+Enter and add; by the assistant with NVDA listening (branch `axfile-navigator` c22a5fd4)

`.\nvda-pass.ps1 -Only` every script of the eight apps on the navigator, from the branch's own folder, behind the
spoken countdown, the maintainer away at his word ("you are clear to do whatever gets the work done, including nvda
pass without my approval"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of
commit c22a5fd4, the tree clean: 69 scripts, 537 goals and checks, none failed and none run twice.

| What | Scripts | Result |
|---|---|---|
| axFile: the filter as the navigator's (the list named "N items, filter text, n shown", the line of a filter nothing passes, Escape after the selection, a mark the filter hides dropped), Sort by Name, Date and Size; every other script | 13 | Passed |
| axTask: `22-filter-and-sort.txt`, new (the filter under headings, Escape, Sort by Name and back); every other script | 22 | Passed |
| axMedia: `09-filter-the-queue.txt`, new (the filter, Enter under it plays the file shown, Sort by Name reorders the queue and The order added puts it back); Ctrl+Enter plays with nothing playing, and the add that opened the window said as you arrive (`02-hand-over.txt`); every other script | 9 | Passed |
| axProcess: Sort by with its three orders under its new name; every other script | 6 | Passed |
| axPass, axMCP, axAutomate, axGIT: every script | 19 | Passed |

Not heard by a person: how the list's name under a filter reads, and whether the filter should look at more than
the name. Not covered by a script: the filter in axPass, axMCP, axAutomate and axGIT beyond the command being there
(the code is the navigator's one piece, heard in axFile, axTask and axMedia).

## 2026-11-22: axFile's rename on the navigator's rename box; by the assistant with NVDA listening (branch `axfile-navigator` b80893ce)

`.\nvda-pass.ps1 -Only` every script of axFile, from the branch's own folder, behind the spoken countdown, the
maintainer away at his word, NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of
commit b80893ce, the tree clean: 13 scripts, 116 goals and checks, none failed and none run twice.

| What | Scripts | Result |
|---|---|---|
| axFile: the rename in place through the item window's `RenameSelected` (F2, the name before the extension selected, a refused name with the box kept open, an unchanged name, a new text file's whole name, a file in use); every other script | 13 | Passed |

On the hidden desktop before the pass, one run of `11-two-windows-save.txt` failed once and passed in the four runs
after it: two windows closed 52 ms apart and one setting change was lost. It has an item of its own in the
priorities list; nothing of the rename touches it.

## 2026-11-22: the eight navigator apps, after axFile's selection left its Actions list; by the assistant with NVDA listening (branch `axfile-navigator` 51d76e58)

`.\nvda-pass.ps1 -Only` every script of the eight apps on the navigator, from the branch's own folder beside the
checkout, behind the spoken countdown, the maintainer away at his word (NVDA passes "Yes, for this whole absence"),
NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 51d76e58, the tree
clean: 67 scripts, 529 goals and checks, none failed and none run twice.

| What | Scripts | Result |
|---|---|---|
| axFile (framework step 14): a selection writes no line into the Actions list, the status bar counts the selected, Ctrl+Z in the folder list undoes an operation and never the selection; every other script | 13 | Passed |
| axTask: every script | 21 | Passed |
| axPass: every script | 4 | Passed |
| axMCP: every script | 3 | Passed |
| axAutomate: every script | 5 | Passed |
| axMedia: every script | 8 | Passed |
| axProcess: every script | 6 | Passed |
| axGIT: every script | 7 | Passed |

This pass also hears, for the seven apps beside axFile, the navigator's groundwork of step 13 (commit 231c4a3b)
and the shared selection without its recorded line (commit 51d76e58), which the pass before it left to the hidden
desktop. Not heard by a person, and a line of the item of step 14 for the maintainer's word: that the undo of a
selection is gone with its lines.

## 2026-11-22: axFile as a navigator; by the assistant with NVDA listening (branch `axfile-navigator` c1cc505c)

`.\nvda-pass.ps1 -Only` every script of axFile, from the branch's own folder beside the checkout, behind the spoken
countdown, the maintainer away at his word ("i will revuild while you migrate axfile"; NVDA passes "Yes, for this
whole absence"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit
c1cc505c, the tree clean: 13 scripts, 116 goals and checks, none failed and none run twice.

| What | Scripts | Result |
|---|---|---|
| axFile on `ItemForm` (framework step 13, first part): browsing, the lines that are no entry, the filter and the orders, the operations and their undo, the selection and its lines in the Actions list, the Actions list as the second pane (Tab and the pane keys, Escape back, Enter on a line), the notices, the palette, the hand-overs, the rename box | 13 | Passed |

Not run with NVDA: the seven other navigator apps, for the navigator's groundwork (commit 231c4a3b); their 54
window scripts passed on the hidden desktop with the command inventory checked, and nothing in the inventory
changed for them. Not heard by a person, and lines of the item of step 13 for the maintainer's word: the status
bar's count of the selected, Context on a line that is no entry, Shift+F10 in the Actions list, and Tab from an
open rename box.

## 2026-11-22: axCalc as a conversation window, and the conversation window in two classes; by the assistant with NVDA listening (`main` 3c652252)

`.\nvda-pass.ps1 -Only` every script of axCalc and axTerminal, behind the spoken countdown, the maintainer away at
his word ("i am stepping away so you can run ncda pass and get everythig completed with axcalc"), NVDA 2025.3.3 with
the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 3c652252, the tree clean: 17 scripts, 110
goals and checks, none failed and none run twice.

| What | Scripts | Result |
|---|---|---|
| axCalc on `ConversationForm` (framework step 9): the answer, the field cleared, the history as a text read line by line, Enter on a line taking its expression into the field, Ctrl+I on the line you are on, a and l in the history, find, Clear history, the history kept between runs | 4 | Passed |
| axTerminal, the console window over the split conversation window: every script | 13 | Passed |

Not run with NVDA: axClaude, whose stand-in scripts (24) passed on the hidden desktop at the split's commit; its
live scripts start the real Claude Code and are run only when meant. Not heard by a person, and lines of the item
of step 9 for the maintainer's ear: how the history reads as a text, and whether the field should be one line.

## 2026-11-22: the selection in axPass, axMCP and axAutomate; by the assistant with NVDA listening (`main` cfe68be7)

`.\nvda-pass.ps1 -Only` every script of axAutomate, axMCP and axPass, behind the spoken countdown, the maintainer
away at his word (NVDA passes "Yes, for this whole absence"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro
10.0.26200, the build 5.10.0 of commit cfe68be7, the tree clean: 12 scripts, 128 goals and checks, none failed and
none run twice.

| What | Scripts | Result |
|---|---|---|
| axAutomate: every script; in `05-stop-a-folder-run.txt` Space on two workflows and F5 runs those two alone (AU-4.4a) | 5 | Passed |
| axMCP: every script; in `02-your-servers-errors-prompts.txt` two servers of your own selected, removed after one question, and brought back by one Ctrl+Z (MP-1.5a) | 3 | Passed |
| axPass: every script; in `01-unlock-read-change.txt` two entries selected, moved to the Recycle Bin, and brought back by one Ctrl+Z (PW-6.4a) | 4 | Passed |

Not heard by a person, and a line of the item of step 10 for the maintainer's word: that Delete on several entries
in axPass asks no question, as Delete on one entry asks none.

## 2026-11-22: axGIT as a navigator, and the navigator's text pane; by the assistant with NVDA listening (`main` 0e040525)

`.\nvda-pass.ps1 -Only` every script of axGIT, axTask, axPass, axMCP, axAutomate, axMedia and axProcess, the seven
apps on the navigator, behind the spoken countdown, the maintainer away at his word (NVDA passes "Yes, for this
whole absence"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit
0e040525, the tree clean: 54 scripts, 409 goals and checks, none failed and none run twice.

| What | Scripts | Result |
|---|---|---|
| axGIT on `ItemForm` with the text pane (framework step 8): the start, up to the repository and into another list, the diff and the commit in the details with Tab, Shift+Tab and Escape back, Stage and Unstage on the file you are on and on two selected files, the commit, Discard on one file and on the selected, the consents, a repository's own programs | 7 | Passed |
| axTask, axPass, axMCP, axAutomate: every script, after the text pane came into the item window | 33 | Passed |
| axMedia, axProcess: every script | 14 | Passed |

The run ended with the error code for a stale command inventory, and nothing else: axGIT's inventory had been
written while the repository was still being read, when Context holds "Nothing selected" in place of a file's
commands. The script `01-start.txt` asks for the command list after the list has its files now, and the inventory
was written again; a fault of the script's timing, not of the window.

Not heard by a person, and lines of the item of step 8 for the maintainer's word: the staging keys Ctrl+Shift+S
and Ctrl+Shift+U, and whether Delete on one file should have Cancel as its default as it has for several.

## 2026-11-22: axProcess as a navigator, its three views three lists; by the assistant with NVDA listening (`main` 6524dfc8)

`.\nvda-pass.ps1 -Only` every script of axProcess and axMedia, behind the spoken countdown, the maintainer away at
his word (NVDA passes "Yes, for this whole absence"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro
10.0.26200, the build 5.10.0 of commit 6524dfc8, the tree clean: 14 scripts, 99 goals and checks, none failed and
none run twice.

| What | Scripts | Result |
|---|---|---|
| axProcess on `ItemForm` (framework step 7): the start inside Processes, up to This computer and into another list, the details, the words on a service, Turn off, Turn on and Remove on the stand-in's startup entries | 5 | Passed |
| axProcess: Space selects two processes the script started and two of the stand-in's startup entries; Delete ends or removes them after one question (`06-select-several.txt`, new) | 1 | Passed |
| axMedia, again after the Context menu's change in the item window | 8 | Passed |

Not heard by a person, and lines of the item of step 7 for the maintainer's word: that Tab no longer goes round the
three lists, that Alt+1, 2 and 3 stay as jumps, and the words on Delete on a service.

## 2026-11-22: axMedia as a navigator on the item window, and the item window's hooks for it; by the assistant with NVDA listening (`main` 89362d2c)

`.\nvda-pass.ps1 -Only` every script of axMedia, axTask, axPass, axMCP and axAutomate, behind the spoken countdown,
the maintainer away at his word (NVDA passes "Yes, for this whole absence"), NVDA 2025.3.3 with the OneCore voice,
Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 89362d2c, the tree clean: 41 scripts, 313 goals and checks,
none failed and none run twice.

| What | Scripts | Result |
|---|---|---|
| axMedia on `ItemForm` (framework step 6): the queue, playing, the Context menu with "Queue is empty", the selection with its count in the status bar, Right, Left and Backspace as the edge sound | 8 | Passed |
| axTask: every script | 21 | Passed |
| axPass, axMCP, axAutomate: every script | 12 | Passed |

Not heard by a person: whether the edge sound on Right and Left in the queue is what the maintainer wants there
(they moved the row before); it is a line of the item of step 6 for his ear.

## 2026-11-22: the entry sounds raised by the components, and axMedia's selection; by the assistant with NVDA listening (`main` 4f0f309b)

`.\nvda-pass.ps1 -Only` every script of axMedia, axTask, axFile, axMCP, axCalc and axProcess, and axTerminal's
`08-user-shells`, behind the spoken countdown, the maintainer away at his word (NVDA passes "Yes, for this whole
absence"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 4f0f309b,
the tree clean: 55 scripts, 442 goals and checks.

| What | Scripts | Result |
|---|---|---|
| axMedia: Space selects, Ctrl+Enter pauses, Delete takes the selected files out; the new `07-selection.txt` | 8 | Passed |
| axTask: every script | 21 | Passed |
| axFile: every script | 13 | Passed, `03-operations` at its second run |
| axMCP, axCalc, axProcess: every script | 12 | Passed |
| axTerminal: Add a shell's form | 1 | Passed |

One step failed in the first run and passed in a second run of its script alone, straight after: in axFile's
`03-operations`, the window announced "None selected" after Deselect all, and NVDA did not speak it; it had spoken
the "Selected" of the step before late, after that step had ended, and the next announcement was lost with it.
The script runs two menu commands one right after the other there, faster than a person does. Taken as NVDA
speaking late once: the window's own announcement was right both times, and the same step passed with NVDA in two
earlier passes of the day. If it is seen again it gets an item.

The speech was as before for every app: the entry sounds are sounds, and NVDA's words did not change with them.
His by ear, as written under the pass of 598ab96b: the four sounds in real use, now also at every Tab between
panes and at a window's start.

## 2026-11-22: what opens says its kind, and a form says its title and "form"; by the assistant with NVDA listening (`main` 598ab96b)

`.\nvda-pass.ps1 -Only` every script of axTask and of axMCP, axTerminal's `08-user-shells` and axFile's
`03-operations`, behind the spoken countdown, the maintainer away at his word ("i am away so you can run nvda pass
when you are ready"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit
598ab96b, the tree clean: 26 scripts, 219 goals and checks, all passed with every announcement also spoken by NVDA.

| What | Scripts | Result |
|---|---|---|
| axTask: every script, the new `21-what-opens.txt` and the forms of `18-item-form` and `20-selection` | 21 | Passed |
| axMCP: Add server's form, a choice's list | 3 | Passed |
| axTerminal: Add a shell's form | 1 | Passed |
| axFile: the operations, with the rename box in place | 1 | Passed |

What was heard when a form opens: the first control as NVDA reads it, then the one short line, and nothing of the
explanation: "Choose the list, list. Later. Move 2 items, form"; "Type the title, edit, selected, Fix the tap.
Fields of Fix the tap, form"; "Type the name of the server, edit, blank. Add server, form"; "Add a shell, form".
Ctrl+Q then reads the explanation whole, "The fields of Fix the tap, in the order of its list. Tab moves from one
to the next. …". A text still reads as NVDA reads it, "Keyboard shortcuts, edit, read only, multi line, In this
text: …", and a field "Name contains, edit". The four sounds were raised where expected (the runner hears that a
sound was played, by its name; it does not hear the sound itself), and none with the switch off.

His by ear, not heard here: the four sounds in real use (whether each is told from the others and from the
heading, edge, question and background sounds at speed, and whether the form's, at 0.7 s, sits well under NVDA's
reading of the first control); and whether the title and "form" coming after the first control, not before it,
is the order he wants. It comes after because a line said before the focus moves is cut off by NVDA's reading of
the control.

## 2026-11-22: Space selects, Ctrl+Enter is Done in axTask, on the shared selection; by the assistant with NVDA listening (`main` 7543da40)

`.\nvda-pass.ps1 -Only` every script of axTask and the four of axFile that select (`01-browse`, `03-operations`,
`06-actions-list`, `07-move-to-folder`), behind the spoken countdown, the maintainer away at his word ("i am
stepping away for awhile so you can work autonomously and run everything you need"), NVDA 2025.3.3 with the OneCore
voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 7543da40, the tree clean: 24 scripts, 218 goals and
checks, all passed with every announcement also spoken by NVDA.

| What | Scripts | Goals | Result |
|---|---|---|---|
| axFile: the selection on the shared code (`ListSelection` over `Marks`), unchanged for the ear | 4 | 88 | Passed |
| axTask: every script, Done on Ctrl+Enter, and the new `20-selection.txt` | 20 | 130 | Passed |

What was heard in axTask: Space on an item says "Selected" and NVDA does not read the row a second time after it;
an arrow onto a selected row reads "Buy paint, selected"; Shift+Down says nothing but the row reached, "Oil the
hinge, selected"; "Selected, 2 selected", "Deselected, 1 selected", "Selected, 4 selected" after Shift+Space, "None
selected", "5 selected"; on a heading "A heading: nothing to select", on a list "Items are selected, not lists:
Right goes into this one"; "Done: 2 tasks. 1 was done already.", "Not done: 3 tasks", "Priority high: 3 items",
"Later: 3 items moved to Later", "Archived 2 items", and each "Undone: …". With nothing selected Ctrl+Enter says
"Done: Fix the tap" as Space did before.

The same sitting at 14262c85 (Ctrl+M, Move to a list): `axTask\20-selection.txt` again, 13 goals and checks, all
passed and spoken. Heard: "Choose the list list, Later", then the form's explanation once; "2 items moved to
Later"; in the name's field "Type the new list's name, when you chose A new list, edit, blank", then "Buy paint
moved to Someday"; each "Undone: …". One thing for his ear: in a form's list NVDA sometimes adds its own "not
selected" to a line ("Later not selected"), which is the list box's state and has nothing to do with the items
selected with Space; it is so in every form's list, Move to section too.

Not heard here, his by ear: how Space as select and Ctrl+Enter as Done feel under the fingers in his own lists.
Not run yet at this commit: the window checks of the other apps, which the shared window code changed under; they
are recorded before the next release.

## 2026-11-22: Done before the result, in axClaude and axTerminal; by the assistant with NVDA listening (`main` 37472e06)

`.\nvda-pass.ps1 axTerminal`, then `-Only` six scripts of axClaude that hear the end of a turn (`29`, `35`, `36`
and `37` with the stand-in, `09-options` and `17-what-is-spoken` with the real Claude Code, Haiku), each behind the
spoken countdown, the maintainer away from the VM's keyboard at his word ("Start now"), NVDA 2025.3.3 with the
OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 37472e06, the tree clean: 19 scripts, 109
goals and checks, all passed with every announcement also spoken by NVDA.

| What | Scripts | Goals | Result |
|---|---|---|---|
| axTerminal: "Done" before the output, the switch Announce "Done", a failure said all the same | 13 | 69 | Passed |
| axClaude: "Done" and then the reply as one utterance, with the stand-in and with the real Claude Code | 6 | 40 | Passed |

What was heard: in axTerminal "Done. hello", "Done" and then a whole listing with none of its rows before the word,
with the switch off the chime and "again" alone, "Failed, exit code 3"; in axClaude the done chime and, a third of
a second later, "Done. claude: Alpha. The quick brown fox jumps. Beta. …" as one utterance, "Done. claude: first",
"Done. green apples" with the silent line left out. Before the change the log of the maintainer's own window showed
Done decided 0.2 to 0.3 seconds after the work ended and heard only after NVDA had read the whole reply.

The same sitting, without NVDA: axClaude's sixteen stand-in scripts and three live ones (`09`, `17`, `27`) on the
hidden desktop, all passed; every app's window checks are recorded at the same commit.

The countdown stopped the first start of this pass too, when input reached the VM during its sentence: on the host
the mouse pointer over the VM's window is input to the VM.

Not heard with NVDA here: axClaude's other live scripts, which have no reply speech and expect "Done" alone as
before. Owed to his own ear: whether "Done" and the reply in one breath reads well after a long turn, and whether a
third of a second of hold is felt in axTerminal's output.

## 2026-11-22: the maintainer's decisions on the keys, the caution and the chime; by the assistant with NVDA listening (`main` cb898468)

`.\nvda-pass.ps1 axTask`, then `-Only` axJSON, axPass, axMCP and axAutomate, each behind the pass's new spoken
countdown, the maintainer at the computer and keeping his hands off at his word ("Start it now"), NVDA 2025.3.3 with
the OneCore voice, Windows 11 Pro 10.0.26200, KeePassXC 2.8.0, the build 5.10.0 of commit cb898468, the tree clean:
38 scripts, 291 goals and checks, all passed with every announcement also spoken by NVDA.

| What | Scripts | Goals | Result |
|---|---|---|---|
| axTask: the AI caution in the question before a run and a hand-over, the done chime, the field move gone | 19 | 121 | Passed |
| axJSON: Alt+Right the list, Alt+Down and Alt+Up the value in line, Alt+Left a member | 7 | 170 together | Passed |
| axPass, axMCP, axAutomate: the field move gone from the item window | 12 | with axJSON's | Passed |

What was heard: "Run Find the kind? An AI may have written it: read the explanation before you run it"; the done
chime before "Find what I type: done"; in axJSON "type: link, 8 of 8", the edge sound with "type: link, the last
of 8", "type: choice, 7 of 8", and the list of values on Alt+Right and of members on Alt+Left.

The pass's own warning, new that day (101307d8): the first start was stopped by a key or the mouse during the
spoken sentence, said as "Stopped. No test pass", and nothing was taken; asked again, the maintainer chose to start
it, and both parts ran after the count from ten.

Owed to his own ear: the four Alt keys in use on his own lists; whether stepping in line should say less than the
member's name and the place each time; whether the question's longer name is right to hear on every opening.

## 2026-11-21: axAutomate's Refresh and axPass's field that cannot be emptied; by the assistant with NVDA listening (`main` fb38565f)

`.\nvda-pass.ps1 axAutomate`, then `axPass`, the user away at his word of the same day, NVDA 2025.3.3 with the
OneCore voice, Windows 11 Pro 10.0.26200, KeePassXC 2.8.0, the build 5.10.0 of commit fb38565f, the tree clean: 9
scripts, 76 goals and checks, all passed with every announcement also spoken by NVDA.

| What | Scripts | Goals | Result |
|---|---|---|---|
| axAutomate, `04` choosing Session, Refresh by its name again (ceca8f15) | 5 | 30 | Passed |
| axPass, `04` with a field emptied and an undo into an empty field (fb38565f) | 4 | 46 | Passed |

What was heard: in axAutomate "Refreshed: flows, 3 workflows, 0 folders" from the menu's Refresh, and no run
started; in axPass "URL cannot be emptied here: KeePassXC's tool takes an empty value as no change. Empty it in
KeePassXC's own window" with the URL read as before, and "Not undone: Notes: First line of the notes, and 1 more
line. Notes cannot be emptied here: …", then "Nothing to undo".

Owed to his own ear: whether the sentence of the field that cannot be emptied is the right length, and whether it
should carry the refusal's sound, which it does not, as axPass's other sentences of this kind do not.

The same evening, at 69c52c86: `.\nvda-pass.ps1 axProcess`, 5 scripts, 42 goals and checks, all passed, after
`01-start.txt` was changed to end only a copy of ping under a name of its own (axkitscript01); no such process was
left after the run. Before it took the keyboard the pass found key or mouse input of that moment and waited for its
20 seconds without input, as built; whose input it was is not known, and no further pass was run that sitting.

## 2026-11-21: axTask's actions, axTerminal's handed command, axJSON's options; by the assistant with NVDA listening (`main` 31fe68c1)

`.\nvda-pass.ps1 axJSON`, then `axTerminal` and `axTask`, the user away at his word of the same day, NVDA 2025.3.3
with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 31fe68c1, the tree clean: 39 scripts,
231 goals and checks, all passed with every announcement also spoken by NVDA. The first hearing of steps 4 and 6
of `docs/axTask/forms-framework.md` (3be92544, afbcb2dd, 2fbec3e1).

| What | Scripts | Goals | Result |
|---|---|---|---|
| axTask, with `19-list-actions.txt` new and `04-action-keys.txt` rewritten | 19 | 120 | Passed |
| axTerminal, with `13-handed-command.txt` new | 13 | 66 | Passed |
| axJSON, with `07-options.txt` new | 7 | 45 | Passed |

What was heard. axTask: an action by its key and from Context, Actions of this list ("Mark it a bug: Kind: Bug");
an action that is not understood, by its reason; the question "Run Find the kind?" read as a notice, its focus on
Cancel's side of Enter; "Running Find the kind", "Find the kind: done", "Miss failed, exit code 1" with the notice
sound and its output opened; the form of an action; "Wait stopped"; "Put Look in the terminal into axTerminal?" and
"Look in the terminal is in axTerminal's command field". axTerminal: the command field read with the handed line in
it, and "A command is in the command field, not sent. Another program put it there, and axKit checked nothing of
it: read it, and press Enter only if you want to run it"; "No output yet" before Enter, "Sent" and "Done" after.
axJSON: the list of a member's values by its name ("type: What the field holds"), the value chosen ("type:
choice"), the list of an object's missing members, "Added key: …", an item's choices through its link, and the
sentence of a file without options.

An earlier pass of axTask the same day, at 029af1bb, passed the same 120 goals; it was recorded over files of the
next step that were being written, so its record was set aside and the pass run again here on a clean tree.

Owed to his own ear: whether the question before a program's first run is the right length to listen to, and reads
well from the top with the arguments one on a line; whether "Running" and "done" are enough for a program that
takes a while, or a sound should mark the end; whether Alt+Down and Ctrl+Shift+M are the keys he wants in axJSON,
and whether the lists' names ("type: What the field holds") are right to hear on every opening; and how the handed
command's sentence sits with NVDA's own reading of the window as it opens.

## 2026-11-21: axTask, the item's form; by the assistant with NVDA listening (`main` bbf77601)

`.\nvda-pass.ps1 axTask`, the user away at his word of the same day, NVDA 2025.3.3 with the OneCore voice, Windows 11
Pro 10.0.26200, the build 5.10.0 of commit bbf77601: axTask's 18 scripts, 110 goals and checks, all passed with every
announcement also spoken by NVDA. The first hearing of step 2 of `docs/axTask/forms-framework.md` (f10eeb0f): Enter
on an item opens its form.

| What | Scripts | Result |
|---|---|---|
| `18-item-form.txt`, new | 1 | Passed |
| The seventeen others, `01` and `13` following the form | 17 | Passed |

What was heard: the form opening as every form of the bundle does, NVDA reading its title and explanation ("Fields
of Fix the tap … The fields of Fix the tap, in the order of its list. …") and then the focus in the title's box;
each control by its name, an instruction; "Saved Fix the tap. Done: done. Due: 2 November 2099, Monday. Priority:
Normal. …" once; the refusal of a date with the focus in its box; "Nothing changed"; the form opened on a field
from the detail pane, and the focus back on that field after it.

Owed to his own ear: how the form feels with a list of many fields (the priorities list has ten), and whether the
controls' names, which are instructions with what a date takes, are the right length to hear at every Tab.

## 2026-11-21: axTask, the lists' new files; by the assistant with NVDA listening (`main` c7f61977)

`.\nvda-pass.ps1 axTask`, the user still away at his word of the same day, NVDA 2025.3.3 with the OneCore voice,
Windows 11 Pro 10.0.26200, the build 5.10.0 of commit c7f61977: axTask's 17 scripts, 102 goals and checks, all
passed with every announcement also spoken by NVDA. It is the first hearing of step 1 of
`docs/axTask/forms-framework.md` (b89207a6): an item as its values read through its list's configuration.

| What | Scripts | Result |
|---|---|---|
| The fifteen scripts there were, their lists and items in the new shape | 15 | Passed |
| `16-convert-earlier-format.txt` and `17-list-without-configuration.txt`, new | 2 | Passed |

What was heard for the first time: the field keys' sentence ("The fields are the list's configuration's: Ctrl+J on
the list opens it in axJSON"); a field shown empty and given its first value; "1 more field kept: Room" and the
notice "Fields kept"; a configuration that does not read, in the level's name, the row and the item's last line, and
the refusal of a change; the row "earlier format: Enter converts it", the question "Convert Home?" with its three
answers, "Converted Home: 2 items. A copy is among the Archived lists" and its undo; an item of a folder without a
`list.json` shown as text, and "Written the configuration of Notes".

Not heard by this pass and owed to his own use: the line said on coming back from axJSON ("The list's configuration
changed: 5 fields, 2 actions"), which needs the two windows on the real desktop (test plan 2.5), and the pass of
section 9 of the plan by hand on `manual_tests/axTask`. The other item apps (axPass, axMCP, axAutomate) passed their
window checks on the hidden desktop at b89207a6; the shared window changed by one line for them.

## 2026-11-21: every app, after the audit's repairs; by the assistant with NVDA listening (`main` 7a683b1b)

`.\nvda-pass.ps1`, the user away at his own word ("i am going away for a long time so please just move forward
autonomously"), NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.10.0 of commit 7a683b1b
(the record says `7a683b1b+`: the working folder held new pure code of axTask's lists that no window uses yet): the
170 scripts of `tests/scripts` and the five of `tests/nvda-scripts`, 175 in all. 174 passed with every announcement
also spoken by NVDA; 1115 goals and checks passed, 1 failed and 24 were not run after it. Then
`.\nvda-pass.ps1 -NoBuild -Only 'axClaude\04-headings.txt'`, the one script again on the same build: 25 goals, all
passed. Every goal and check of the record, 1140, has a pass with NVDA as its last result. It is the first pass with
NVDA of what the audit of 2026-11-21 changed: the approval notices of axTask (the confirmation that names itself, the
focus in the entry's text), the stream source's repairs, the new settings of a first start of axClaude, the sound of
sending played once, and the count of commands left running.

| What | Scripts | Result |
|---|---|---|
| Every script but one | 174 | Passed in the whole pass |
| `axClaude/04-headings.txt` | 1 | One step failed in the whole pass, by the live model's words; passed when run again |

What it found:

- The headings script asks Haiku for a reply with the headings Alpha and Beta and then moves through them with `h`.
  In the whole pass `h` went from "claude: Alpha heading level 2" straight to "Input 2 heading level 1": the reply
  held no second heading that time. The script's own header says a step that waits for Claude's words can fail when
  the model words it differently; no code lies between the two runs, and the second reply held both headings. Nothing
  to repair in axClaude.
- This run was started without the question tool, on his word that he was away for a long time and wanted no
  questions; the pass's own guard (20 seconds without a key or the mouse) held both times. The rule of 2026-11-18
  stands for every run while he is at the computer.

## 2026-11-18: every app, before 5.10.0; by the assistant with NVDA listening (`main` 4830f1f0, then e10f28cf for ten scripts)

`.\nvda-pass.ps1` of 2026-11-17 to 18, the user away at his own word ("do the nvda pass"), NVDA
2025.3.3 with the OneCore voice, Windows 11 Pro 10.0.26200, the build 5.9.1 of commit 4830f1f0: the 167 scripts of
`tests/scripts` and the five of `tests/nvda-scripts`, 172 in all, in an hour and a quarter. 164 passed with every
announcement also spoken by NVDA; 1102 goals and checks passed, 6 failed and 25 were not run after them. Then, with
the user away from the keys at the question's answer, two short runs at e10f28cf (no window's code lies
between the two commits): `.\nvda-pass.ps1 -Only '*-stream-*', 'axMedia\03-playing.txt'`, the eight scripts of the
stream and axMedia's, 38 goals, all passed; and `.\nvda-pass.ps1 axHelp -Only '01-start.txt' -Inventory write`, for
the command inventory. Every goal and check of the record, 1133, now has a pass with NVDA as its last result. The
passes wrote each result into `docs/axKit/workflow-record.json` themselves.

| What | Scripts | Result |
|---|---|---|
| Every script but eight | 164 | Passed in the whole pass |
| `axClaude/37` to `43`, the stream scripts that name a recording by its case | 7 | Failed in the whole pass at the stand-in of Claude Code, a fault of the test tool; passed in the second run |
| `axMedia/03-playing.txt` | 1 | One step failed in the whole pass, by NVDA's own timing; passed in the second run |

What it found:

- The seven stream scripts failed before their first step: "Claude Code ended right after it was started over its
  stream (exit code 2)". The stand-in of the stream looked for its recordings only under the repository above its
  own program, and the runner of an NVDA pass is built into `%TEMP%`. `44-stream-same-question.txt`, which gives its
  recording by a path, passed in the same pass, so the window itself was heard. The runner now hands its repository
  on (`AXKIT_STANDIN_REPOSITORY`, 5ad84529), and all eight stream scripts passed with NVDA in the second run: the
  folder's question, Ready, a turn with Done, the keys, the end of Claude Code, a tool's question each way with its
  caution, Claude's own questions, the interrupt, and the second question that reads as the first.
- axMedia's step sends Faster twice with nothing between and expects "Speed 1.5". The window said "Speed 1.25" and
  "Speed 1.5", 58 ms apart; NVDA spoke the first and not the second within 15 s. In the second run the two were 36 ms
  apart and NVDA spoke both. The script and axMedia are as they were when the step passed on 2026-11-16: of two
  announcements some tens of milliseconds apart, NVDA sometimes speaks only the first. No user's two key presses
  come that close; a key held down could, and that is on the priorities list.
- The pass told nobody how long it would take: the user came back into it and waited without a word of its length.
  Windows' voice now says the test's number, how many remain and about how long they take (e10f28cf; section 3 of
  `automation.md`), heard by him in the second run. And the second run was first started without the question, on
  the belief that he was away; it refused by itself when it saw his keys, which is what its guard is for. Every
  NVDA run is asked for through the question tool again.
- `nvda-pass.ps1` gained `-Only`, by which the second run took two and a half minutes where the whole pass takes
  an hour and a quarter.
- The command inventory was stale in one row, as the Owed section of 2026-11-16 said it would be until a pass
  wrote it: axHelp's "Ask about this window" lacked its further key Ctrl+Slash, since only live scripts list
  axHelp's commands and no run on the hidden desktop plays them. `nvda-pass.ps1` gained `-Inventory write` for it;
  the third run (`axHelp/01-start.txt`, 6 goals, passed) replaced that one row and no other.
- Heard for the first time, and taken off `docs/axKit/owed.md`: the refusals of a settings file whose seal does not
  check in axGIT, axMCP, axFile and axClaude (R-53), the settings that cannot be saved in an item window and in a
  console window (R-63), the remembered path on the network (R-64) and a server's error lines in axMCP (R-74). And
  of the Owed sections below, their parts for a pass: the state, Done and a turn Claude Code begins by itself, from
  the event core (`axClaude/34`, `35` and `36`, the plan's section 25, steps 4 to 6); the sentences that name Alt+1
  to 3, Ctrl+Period and Ctrl+Slash (`axGIT/01`, `axClaude/23`, `axTask/09`); a menu's refusal in navigation mode
  (`axDown/16`). What those sections still hold is for the user's ear.
- Still owed a hearing, since no script reaches them: the notice about a changed file in Claude's working folder
  (R-54), the AI tools submenu after a change from outside (R-56), the count of waiting reports (R-57) and the
  command line in axMCP's notice before a server starts (R-61), as on 2026-11-16.

## Owed: Tab into a form's field of one line selects its value

The maintainer's choice, "Select it every time" (`docs/axKit/SPEC.md` AX-8.10 rule 2): in every form, Tab or
Shift+Tab into a field of one line that holds a value selects all of it, as Windows' dialogs do. Held by
`TextBoxTests` and by `tests/scripts/axTask/18-item-form.txt`, played on the hidden desktop; nothing was heard.
Still owed:

1. By ear, in axTask, an item's form with Due and Room filled: Tab and Shift+Tab onto them: NVDA reads each with its
   value selected; a letter typed replaces it, End first keeps it. Tab onto Notes, several lines: nothing selected.
2. By ear, a filled field the focus reaches another way, by the form's check of a value it refuses (Due, "30
   Febuary") or by Ctrl+Down: the caret where it was, no "selected".

## Owed: signing in to Claude Code over its stream, and axHelp's conversation on the stream

axClaude asks Claude Code's `claude auth status` before every start of the stream and offers its `claude auth login`
(`docs/axClaude/stream-mode.md` SM-6.2); axHelp's conversation names no source and so runs on the stream, its working
folder trusted by axHelp (SM-9.5). Played on the hidden desktop with the stand-in by
`tests/scripts/axClaude/56-stream-typed-commands.txt`; nothing was heard, and the real
`claude auth` was never run. Still owed:

1. By ear, axClaude's test plan, the stream mode's step 12: the notice "Sign in to Claude Code" for a typed `/login`,
   the reminder heard first, Escape back to an empty field.
2. Live, with Claude Code signed out (by the maintainer's choice only): "Claude Code is not signed in" at a start,
   Enter opens the browser, "Signing in to Claude Code" waits, Escape stops waiting and says "Not signed in"; signed
   in in the browser, "Signed in" and then "Ready".
3. By ear, axHelp's test plan sections 1 to 3 and 6 on the stream: the conversation opens with no question about the
   folder, hidden or on view, and reads as before.

## Owed: axTask's target dates, the due items said and reviewed (2026-12-03)

A list says as it opens how many of its items are due, today or before ("2 items are due", after the level and its
line in the same announcement; at the start, the window's note); Actions, Review due items (Ctrl+D) asks of each, a
plain list of answers that starts on the first (Raise its priority to High, Move its date, Leave it); Options, Sort
by, Due date (`docs/axTask/SPEC.md` TK-4.12). Played on the hidden desktop by `tests/scripts/axTask/30-review-due-items.txt`;
nothing was heard. Still owed:

1. By ear, in axTask, the test plan's section 13 step 1: the level, its line and "2 items are due" heard as one, once.
2. By ear, step 4: after Move its date, "Oil the hinge, Due: …" is heard whole before NVDA reads the next question's
   first answer, and after the last answer "Review done" comes after the answer's own words, not over them.
3. By ear, step 2: the window started on an item's file says "1 item is due" after the title and the line.

## Owed: the lock-down's round 2, what the user hears and is shown (2026-12-03)

A tool's run of a command that sends something on is asked with what it sends ("It sends: ..." in the list's name,
"# What it sends" in the explanation), and that question is withheld from the tools; a change run for a tool in a
window behind is said in the axKit window in front ("axTerminal, work: Clear transcript, run by Claude") or not done;
axClip's door asks whether to clear its history first; a sensitive window's door closes when Windows locks; Quote this
line and its kin are act (`docs/axKit/mcp.md` MC-7.3a, MC-7.5a, MC-4.6). `tests/scripts/mcp/06-console-text.txt`,
`09-sensitive-door.txt`, `14-said-in-front.txt` (the run's window highest in Z order standing for the one in front)
and `15-axclip-door-history.txt` play them on the hidden desktop; nothing was heard. Still owed:

1. By ear, in axTerminal with axKit Tools able to control it: an AI tool runs Send without recording with
   "Write-Output hello" typed; the question's name is heard with "It sends: Write-Output hello" before the caution, F7
   gives the line whole, Explain shows "# What it sends"; No leaves the field as it was.
2. By ear: the same run while the field is changed before Yes: "Send without recording not run: what it would send
   changed".
3. By ear, two axKit windows: the user in axDown, an AI tool runs Clear transcript in an axTerminal behind; axDown says
   "axTerminal, ...: Clear transcript, run by Claude" without cutting off what it was saying, and the focus stays.
4. By ear: the same with Notepad in front: nothing runs, and the tool is told "Not done: no axKit window is in front,
   so the user would not hear it." (the hidden desktop has no foreground of its own, so this is not scripted).
5. By ear, axClip with a few copies kept: Session, Open this window to axKit Tools; the count heard in the notice, the
   answers starting on "Clear the history, then open for Read"; Enter clears and opens, "Clipboard history cleared"
   heard whole before "axClip, axKit Tools: read"; a copy made while the notice waits brings "The history changed
   while you were asked: ..." (the last not scripted).
6. By ear: axPass or axClip open to the tools, Windows+L, sign in again: the door is closed (the Session menu offers
   Open this window to axKit Tools again) and the log says "The door to axKit Tools closed: Windows locked".
7. By ear, axClaude: Quote this line in the message, run by a tool, is asked first and its question says "nothing yet;
   it puts this line into the field, which your next Enter sends: ...".

## Owed: the repairs of the closing look at d24044ba (2026-12-03)

The door's question of a sensitive window is one list over the window (its name the title with what the window
holds; Read, Read and control, Read the details, Cancel (Escape)); a copy made while it waits asks again, the count as
it was included; a text's payload says its count of lines first; axClip's Paste names the window that takes the
paste and the clip; a line said in the window in front starts "axKit Tools: "; a typed tool's change is said in front
or not done; axClip's match keys act in its field alone (`docs/axKit/mcp.md` MC-4.6, MC-7.3a, MC-7.5a).
`tests/scripts/mcp/09-sensitive-door.txt`, `10-sensitive-door-hides.txt` and `15-axclip-door-history.txt` play the
list and the asking again on the hidden desktop; nothing was heard. Still owed:

1. By ear, axClip with a few copies kept: Session, Open this window to axKit Tools: the list's name heard whole with
   the count, then "Clear the history, then open for Read"; Down reads each answer and its place; a letter typed reads
   the question again; Read the details shows the text, Escape comes back to the same row; Escape on the list opens
   nothing, and the search field has the focus again.
2. By ear, the same in axPass and in axChatLocal: the two plain answers, the details and Cancel.
3. By ear, axClip open to the tools for control, Notepad in front when it came up: a tool runs Paste; the question's
   name says "It sends: the key Ctrl+V into the window ... of notepad, after the clip is put on the clipboard; the
   clip, 1 line: ..." before the caution; Yes after Notepad was closed or the clip changed: "Paste not run: what it
   would send changed".
4. By ear, two axKit windows: the user in axDown, a tool runs Clear transcript in an axTerminal behind; axDown says
   "axKit Tools: axTerminal, ...: Clear transcript, run by Claude".
5. By ear: with axTask open behind and Notepad in front, a tool's axkit_task_add is refused "Not done: no axKit window
   is in front, so the user would not hear it." and nothing is added; with axDown in front, axDown says "axKit Tools:
   axTask, ...: Add an item, run by Claude".
6. By ear, axStart, axHelp and axTemplate's launcher: Down, Up, Page Down, Home and End still move through the matches
   from the field (they act in the field alone now).

## Owed: axTask's time estimates, the timeline and what is late on it (2026-12-03)

In a list whose items have an Estimate, the open items are laid end to end in the order of work; an item expected
after its date is late on the timeline: its line ends so, the list counts it as it opens, F8 (Read with details) says
where an item stands, Sort by, Order of work, and Review due items asks about it too; the list's details show "Hours
of work a day, for the timeline" and "Days worked" (`docs/axTask/SPEC.md` TK-4.13). Played on the hidden desktop by
`tests/scripts/axTask/31-timeline.txt`; nothing was heard. Still owed:

1. By ear, in axTask, the test plan's section 14 step 2: F8's sentence heard whole, the long number of hours and the
   two dates not cut, and NVDA's own reading of the line not over it.
2. By ear, step 4: the question of a late item, F7 reading "Late on the timeline: …" before the item, and the title
   "Late item 2 of 2".
3. By ear, step 5: the refusal of 30 hours heard with its sound, and the focus still on the field after it.

## Owed: axTask's templates of a list and Responsibilities with dates (2026-12-03)

New list (Ctrl+Shift+N) makes the simple list from its name alone; the Template line of a list's details (after
Section) changes it with Right and Left to another template, the first Responsibilities with dates, whose fields,
actions and settings take the list's place in one step, "Template Responsibilities with dates: 6 fields, 3 actions",
with the hours' sentence after it; New list from a template (Ctrl+Shift+T) is one form, the name and "Choose the
template" (`docs/axTask/SPEC.md` TK-4.1, TK-4.1b). Played on the hidden desktop by
`tests/scripts/axTask/32-kinds-of-list.txt`; nothing was heard. Still owed:

1. By ear, in axTask, the test plan's section 15 step 1: "Type the list's name, edit" then "New list", and Enter
   after a typed name making the list as before.
2. By ear, step 2: "Template, choice, Simple list"; Right: the step's words heard whole and the hours' sentence after
   them, not cut off by them nor by NVDA's reading of the line; the focus still on the Template line.
3. By ear, step 5: Ctrl+Shift+T, "New list from a template, form", Tab to "Choose the template" on Responsibilities
   with dates; Ctrl+Enter: "Made Clients: Responsibilities with dates" and the sentence after it.

## Owed: the lock-down of axKit Tools, its questions and refusals (2026-12-03)

A program that comes through axKit Tools does without a question only what views the window and what Ctrl+Z undoes
inside it (`docs/axKit/mcp.md` MC-7.0): a command marked open asks first, as act does; Save, Save as and the exports
are act; a path a tool gives is asked about every time, with the path and the app first; the Options menu is withheld
from the tools; a run the user was not asked about writes no file, starts no program, reaches no network and touches no
clipboard, and says so once ("Not done: ..."). Scripts `tests/scripts/mcp/11-lockdown-shared.txt`,
`12-lockdown-access-layers.txt` and `13-lockdown-standalone.txt` play it on the hidden desktop; nothing was heard.
Still owed:

1. By ear, in axDown: axkit_open of axDown on a file; the notice "Open axDown?" is read with "<who>, an AI model, asks
   to open <path> in axDown." first, the path whole, and the list starts on No.
2. By ear, in axDown: an AI tool's run of a template that holds the clipboard; the refusal "Not done: a run through
   axKit Tools that the user was not asked about never reads the clipboard." is said once, after the run's own words.
3. By ear, in axDown: Save asked of an AI tool, the question naming the file; Yes saves, and nothing else is said.
4. By ear, in any window: the menu bar unchanged for the user himself (Alt, the arrows across Options, Window, axKit,
   Help), and every Options item still runs from the keyboard.

The maintainer's decision of 2026-12-03 ("Remove the kept file", `docs/axClip/SPEC.md` CP-3.4, CP-D5): Options, Keep
history between runs is gone; a settings file that still holds a kept history loses it at the first start, with the
copy beside it, and axClip says once at its first showing "The kept clipboard history was removed: axClip now keeps its
history only while it runs." Held by `ClipHistoryTests` and `tests/scripts/axClip/03-kept-history-removed.txt`, played
on the hidden desktop; nothing was heard. Still owed:

1. By ear, the plan's step 4.2a: the sentence after the field's name at the first showing, once, and nothing at the
   next start (heard by tests/scripts/axClip/03-kept-history-removed.txt).
2. By ear, in axClip: Options no longer offers Keep history between runs; Alt+O and the arrows read Hotkey, Pause
   recording, Text and the rest.
3. By ear, the plan's step 4.2b (the closing look at 52d89d62, L7): started with --hidden, as the installer starts it
   after an update, nothing is said; the hotkey brings it up and the sentence comes after the field's name, once. The
   window scripts cannot play it: a hidden window opens the runner's pipe only when it first shows.

## Owed: the lock-down's first round of repairs (the second look at c48220bd, 2026-12-03)

New and changed sentences: "Not done: axKit Tools never reach <path>: it is <rule>." with six new rules (a file's
alternate data stream; a device path; a share of this computer or a drive's administrative share; a `.claude.json`,
`.gitconfig` or `.gitmodules` file; the rule file of a folder above one Claude Code works in); "Not done: what a
program asks the user is answered by the user, never through axKit Tools."; the settings sentence for a file of
axKit's own folders that axFile would rename, delete, move or copy in any run through the tools. No word is said any
more beside a refused change of settings ("Added to Favorites", "Added <shell>", "Renamed to <server>") or for a
recent list a tool's run leaves alone. The question of a command whose text is a path names the full path. Held by
`ToolPathsTests`, `ToolDoorTests`, `SettingsChangeTests` and axFile's `ToolRunTests`; nothing was heard. Still owed:

1. By ear, in axFile: Go to folder typed by the user with a name of the folder shown ("Music") and with `..`: the
   folder opens as before; with a name that is not there, "Not found: <name>".
2. By ear, in axFile: an AI tool's run of Go to folder with `.git` in a repository's folder: the refusal is said once,
   and the folder stays as it was.
3. By ear, in axTerminal or axMCP: a shell or a server added by the user is said as before ("Added <name>").

## Owed: the lock-down's second round of repairs (the look at 6da8155d, 2026-12-03)

New and changed sentences: "Not done: axKit Tools never reach <path>: it is a network path, which axKit Tools never
open; open it yourself." for every share and mapped network drive in a run through the tools; "... it is inside a
.config\git folder, Git's second place of user settings, which can name programs Git runs."; "... <path>, which leads
to <place>: it is <rule>." for a link or a short name; a write of axFile's in axKit's own folders now says the place's
words in place of the settings sentence; "Not done: what a program asks the user is answered by the user, never
through axKit Tools." now also for a typed message, the interrupt and a key of Claude Code's own while it waits on a
question. Every open of a run through the tools asks the judgement (axFile's Enter, Right, Preview, Open with, Play
folder, the Favorites, Open recent folder; an editor's open; a navigator's list); no settings refusal is said any more
after the user's yes for axTask's top folder (withheld) or axChatLocal's connection (kept silently or not at all). A
command that takes no path runs its text as typed. Held by `ToolPathsTests`, `ToolDoorTests` and axFile's
`ToolRunTests`; nothing was heard. Still owed:

1. By ear, in axFile: the user's own Go to folder on a share (`\\server\share`) and on a mapped drive opens as before.
2. By ear, in axFile: an AI tool's run of Go to folder with a share, after the user's yes: the network sentence is said
   once, and the folder stays as it was.
3. By ear, in axFile: in a `.git` folder the user opened himself, an AI tool's run of Preview on the selected file,
   after the user's yes: the refusal is said once and axPreview does not start.

## Owed: a sensitive window's door in its Session menu, closed as axClip hides (the second look at 15d63a62, 2026-12-03)

The door of axKit Tools in axClip, axPass and axChatLocal moved from the axKit menu's axKit Tools to the window's
Session menu (`docs/axKit/mcp.md` MC-4.6); the axKit Tools submenu of a sensitive app holds one item that says where
it is; axClip's door closes, without a word, as its window hides; the notice gained a sentence. Scripts
`tests/scripts/mcp/09-sensitive-door.txt` and `10-sensitive-door-hides.txt` play it on the hidden desktop. Still owed:

1. By ear, in axChatLocal: Alt+S, then W opens "Open this window to axKit Tools?"; its text is read whole, the
   sentence "With Read and control they can also run this window's commands, each said as it runs." among it, and
   "It lasts until this window closes, hides, or you choose Session, Close this window to axKit Tools.".
2. By ear, in axPass and axClip: Session, Open this window to axKit Tools with the letter T, and after the answer the
   Session menu offers Close this window to axKit Tools in its place.
3. By ear, in any of the three: axKit menu, axKit Tools, This app is sensitive: its door to axKit Tools is in the
   Session menu says those words and nothing opens (its words since the closing look at 54fc94be, L5).
4. By ear, in axClip: with the door open, Escape hides the window with nothing said; the hotkey shows it again, and
   the Session menu offers Open this window to axKit Tools once more.

## Owed: axClip stays up while its door to axKit Tools is open (the closing look at 54fc94be, 2026-12-03)

While axClip's door is open, another program coming to the front no longer hides its window (`HotkeyForm`,
`docs/axClip/SPEC.md` CP-6.4); its notice gained "axClip stays up while it is open to axKit Tools; hiding it closes it
to them."; the axKit Tools submenu of a sensitive app says "This app is sensitive: its door to axKit Tools is in the
Session menu". `SensitiveDoorTests` holds the hide's question to the door; `tests/scripts/mcp/10-sensitive-door-hides.txt`
plays the reads and the Escape on the hidden desktop, where the start of another app does not take the activation
from axClip, so the automatic hide itself is not played there. Still owed:

1. By ear, in axClip: Session, Open this window to axKit Tools; the notice's text ends its paragraph with "axClip
   stays up while it is open to axKit Tools; hiding it closes it to them."
2. By ear, with the door open: Alt+Tab to another program; axClip stays on screen and nothing is said; back with
   Alt+Tab, Escape hides it with nothing said, and the hotkey shows it again with Session offering Open this window
   to axKit Tools.
3. By ear, with the door closed: Alt+Tab to another program hides axClip as before.
4. Alt+Tab away: another program lies over axClip; Alt+Tab back, Enter pastes into the program you came from (the
   closing look at 322f76d5, M1 and L2: kept up with its door open, axClip is no longer on top of every program, and
   the program that came in front is the one it pastes into; `HotkeyWindow`, `SensitiveDoorTests`). Then, with the
   door open and another program in front, the hotkey brings axClip in front with the caret in its field. Whether
   Windows lists axClip under Alt+Tab at all is part of this hearing: its window is not on the taskbar, and such a
   window may not be; the hotkey brings it back either way.

## Owed: letters typed the moment a form opens (the NVDA pass of 2026-12-02)

In the full pass and its first replay, axChatLocal's script 07 typed "Lab model" a sixth of a second after the rename
form appeared, with NVDA listening: the first five letters did not reach the field, and Enter said "Renamed odel".
Nothing in the code takes letters from a form that has just opened (the key hold takes answering keys alone); the
cause was not found, and the script now waits a second before it types. Still owed:

1. By ear, in axChatLocal: Session, Connections, the rename of a connection, and the new name typed the moment the
   form opens: every letter is in the field, and Enter says the name as typed.

## Owed: the defaults of a settings file not read act on nothing, and say how saving comes back (the closing look at 95773473, 2026-12-02)

After a load that gave an error, axChatLocal removes no kept conversation by age and a hotkey app does not write its
Run key (`docs/axKit/SPEC.md` AX-5.3, `docs/axChatLocal/SPEC.md` CH-5.3); a window whose load could not read the file
says "Nothing is saved until the app is started again." at the start and with its first change not written (AX-5.9);
axClaude's yes that the file did not take is not asked again when the start goes on through the choice of a
conversation to resume. Held by `KeptConversationsTests`, `SettingsFileTests` and `SettingsChangeTests`; scripts 84
of axClaude and 10 of axChatLocal pass on the hidden desktop; no script plays a held file at axChatLocal's start, and
nothing was heard. Still owed:

1. By ear, in axChatLocal, with axChatLocal.json holding `"keepConversationsFor": 9` and a kept conversation last
   written two months ago: the start's notice says the file was read except for keepConversationsFor, and nothing is
   said of a removal; the conversation is still in Session, Open a conversation.
2. By ear, in any window started while its settings file is held by another program: the notice ends its first
   sentence with "Nothing is saved until the app is started again.", and the first change says the not-saved sentence
   with the same words after it.
3. By ear, in axClaude over the stream, with consent.json read-only (axClaude.json until batch Q2c), New session,
   Choose a conversation to resume, in a folder not yet trusted: Start Claude Code, then a conversation chosen:
   Claude Code starts with no second question.

## Owed: a settings file that was not read or not written (batch Q2b's fix round, 2026-12-02)

The second look at 6c130610 (`docs/axKit/SPEC.md` AX-5.3; `docs/axClaude/stream-mode.md` SM-7.1): a window whose
load could not read its settings file writes nothing into it while open; axClaude's forget of a folder's trust that
the file did not take is said as not done, and a yes it did not take starts Claude Code that once; axFile writes its
last folder after it says the folder. Held by `SettingsChangeTests`, `ReportSenderTests` and
`tests/scripts/axClaude/84-stream-trust-not-written.txt`, played on the hidden desktop; nothing was heard. Still owed:

1. By ear, in axClaude over the stream, with consent.json read-only (since batch Q2c; axClaude.json before): Session,
   Forget this folder's trust says "Trust of <folder> not forgotten: the consent file could not be written" after
   the system line "Your yes could not be remembered: the consent file could not be written. ...".
2. By ear, in axFile: Enter on a folder says the folder, its count and the entry as before.

## Owed: AI help's notice names the settings files and .mcp.json whatever the cap (the closing look at c1bb8699, 2026-12-03)

The closing look at c1bb8699 and 205cfc35 (`docs/axKit/ai-help.md` AH-7.8; `docs/axHelp/SPEC.md` HE-2.9;
`docs/axClip/SPEC.md` CP-3.6): AI help's notice always names the two settings files and `.mcp.json`, counts a group
with no room left on its heading's line, and says "Since the last yes axKit kept:" with the headings "New among them:",
"Changed:" and "No longer among them:"; the start after a yes the consent file took checks the folder again; a damaged
snapshot is written fresh at the next yes; axClip writes the empty history at the first showing, only with the copy
beside the file. Held by `AiFolderCheckTests`, `HelpTests`, `ClipHistoryTests` and `tests/scripts/axClip/03-history-not-read.txt`,
axClaude's 84 and 85, played on the hidden desktop; nothing was heard. Still owed:

1. By ear, in axHelp: more than twenty new files under `.claude\commands` and a changed hook in `.claude\settings.json`,
   the hotkey: "New among them:", twenty names, "and N more.", then "Changed:" and `.claude\settings.json`, each line
   read plainly with the arrows.

## Owed: AI help's question names what changed; axClip's unread history said for one start (the closing look at 7ac85f6b, 2026-12-03)

The closing look at 7ac85f6b (`docs/axKit/ai-help.md` AH-7.8; `docs/axHelp/SPEC.md` HE-2.9; `docs/axKit/SPEC.md`
AX-11.5a; `docs/axKit/mcp.md` MC-6.5; `docs/axClip/SPEC.md` CP-3.6): AI help's notice names only what is new, changed
and gone since the last yes, from a snapshot beside the agreement that decides nothing; a second start waits while the
yes is written; the state says `noticeWithheld`; axClip writes the empty history at the start that could not open the
kept one. Held by `AiFolderCheckTests`, `HelpTests`, `ClipHistoryTests`, `tests/scripts/mcp/01-read-and-pair.txt`,
`tests/scripts/axClip/03-history-not-read.txt` and axClaude's 84 and 85, played on the hidden desktop; nothing was
heard. Still owed:

1. By ear, in axHelp: a `.mcp.json` in Claude's working folder, the hotkey: the notice says "axKit keeps no yes of yours
   for this folder's files. It is:" before the name; Start anyway; then a second file under `.claude\commands` and the
   hotkey again: "Since the last yes axKit kept:", "New among them:", the one name, "The other file is as you
   accepted it.", each line read plainly with the arrows (the words of the closing look at c1bb8699, L6).
2. By ear, in axHelp: the hotkey pressed twice quickly after Start anyway: one conversation, no second question.

## Owed: AI help's one yes for the working folder, About, Licence kept from the AI tools (Q2c's fix round, 2026-12-02)

The second look at 2032522e (`docs/axKit/SPEC.md` AX-11.5a, AX-11.8; `docs/axKit/ai-help.md` AH-7.8; `docs/axKit/mcp.md`
MC-6.5; `docs/axClaude/stream-mode.md` SM-7.1): AI help's Start anyway is one agreement for the working folder; About,
Licence is withheld from the AI tools and ends with what deleting consent.json forgets; Forget this folder's trust
takes back a yes the file did not take while the list of conversations waits. Held by `AiFolderCheckTests`,
`ConsentTests`, `BundleAboutTests`, `tests/scripts/mcp/01-read-and-pair.txt` and
`tests/scripts/axClaude/85-stream-trust-at-the-resume-choice.txt`, played on the hidden desktop; nothing was heard.
Still owed:

1. By ear, in axHelp: a `.mcp.json` in Claude's working folder, the hotkey: the notice ends "does not ask again until
   one of these files changes or goes, or a new one comes"; Start anyway starts at once (no pause); the next hotkey
   asks nothing.
2. By ear: Help, About, Licence: the last paragraph, "Deleting consent.json in ... forgets every agreement at once: ...",
   read whole and plainly.

## Owed: a yes the user gave lives in the consent file (batch Q2c, 2026-12-02)

`docs/axKit/SPEC.md` AX-11.5a: axClaude's trusted folders, axGIT's answers, axTask's accepted list actions and AI
help's accepted files are agreements in `consent.json`, read fresh at every decision, axClaude's also after the choice
of a conversation to resume; a yes the file did not take says "Your yes could not be remembered: the consent file
could not be written. It counts this once, and you are asked again next time." Held by `ConsentTests`,
`FolderTrustTests`, `GitSettingsTests`, `ActionKeysTests`, `AiFolderCheckTests` and
`tests/scripts/axClaude/84-stream-trust-not-written.txt` and `85-stream-trust-at-the-resume-choice.txt`, played on
the hidden desktop; nothing was heard. Still owed:

1. By ear, in axGIT, with consent.json read-only: Trust on a new repository: the Settings notice with the sentence
   above, then "Trusted" and the repository open; closed and opened again, the question comes again.
2. By ear, in axTask, with consent.json read-only: the second press of a move key, or Run it, and do not ask again:
   the Settings notice with the sentence above, and the action done that once.
3. By ear: Help, About, Licence after a folder trusted, a repository trusted and an action accepted: one line each
   under "What you have agreed to on this computer", read in an order that makes sense.

## Owed: a text field keeps its caret when the focus comes back (2026-12-02)

The maintainer's report of 2026-12-02 (`docs/axKit/SPEC.md` AX-8.9): after the window had set a field's text, the
next Tab into the field selected everything in it. Fixed once in `AxKitTextBox`, held by `TextBoxTests` and by
`tests/scripts/axClaude/83-field-caret-returns.txt`, played on the hidden desktop; nothing was heard. Still owed:

1. By ear, in axClaude: send a message, type a new one, Tab away and Shift+Tab back: NVDA reads the field without
   "selected", and the next letter typed lands where the caret was.
2. A form's field of one line is selected on every Tab into it since: its hearing is the section "Owed: Tab into a
   form's field of one line selects its value" above.

## Owed: pairing gone, the two switches are the permission; every AI-tool call logged by the window (batch Q2a2, 2026-12-02)

The maintainer's decision of 2026-12-02 (`docs/axKit/mcp.md` MC-6.1, MC-6.4, MC-6.6; `docs/axKit/reports.md`
RP-6.9): no AI tool is asked about one by one, the notice "<name> asks to use axKit" and the menu item Forget AI
tools are gone, the notice of Turn on says what the switch allows as it is, and what is said after a report is sent
no longer ends with the sentence about files the form did not write. Held by `McpTests`, `UserPipeTests`,
`ReportSenderTests` and the scripts of `tests/scripts/mcp`, played on the hidden desktop; nothing was heard. Still
owed:

1. With NVDA listening, `.\nvda-pass.ps1 mcp`: axKit menu, AI tools, Let AI tools read and open axKit: the notice
   "Turn on AI tools?" heard whole with its new words ("While this is on, any program that runs under your Windows
   account can read what the axKit windows show ... No tool is asked about one by one: this switch is the
   permission ... Every call is written in the log by the window that answered it, with the program that asked ..."),
   Turn on its default; then a first call of an AI tool answered with no notice and no sound in the window.
2. By ear: the AI tools submenu read through with the arrows: Let AI tools read and open axKit, Let AI tools run
   commands, Add axKit to Claude Code, Read the log, and no Forget AI tools.
3. By ear, once: AI tools, Read the log after a call: a line names the client, the program that asked, the tool and
   the result, read line by line in axPreview.

## Owed: the seals removed, and axChatLocal's address always typed with its scheme (batch Q2a, 2026-12-02)

The maintainer's decision that axKit does not seal its own files or prove itself to itself (`docs/axKit/SPEC.md`
AX-5.6, AX-11.13; `docs/axKit/mcp.md` MC-6.1, MC-6.3): a settings file is plain data, the refusal sentences "...
changed outside axKit and are not used" are gone from every window with their `.changed` copies, and the AI tools'
pipe asks no proof of either end. With it six simplifications of axChatLocal (`docs/axChatLocal/SPEC.md` CH-5.3,
CH-7.2, CH-10.1, CH-10.6). Held by each settings class's test that its file is plain data, `McpTests`,
`AddressRuleTests`, `FirewallRuleTests`, `LauncherTests` and `KeptConversationsTests`; the window scripts are played
on the hidden desktop by the coordinator after the commit. Nothing new is said by the first part: sentences went.
Still owed:

1. With NVDA listening, `.\nvda-pass.ps1 axChatLocal`, or by hand following `docs/axChatLocal/nvda-test-plan.md`
   section 4b: an address typed without `http://` or `https://`, Enter: "Type the address with http:// or https:// in
   front, such as http://127.0.0.1:9931", heard whole, the focus in the address field.
2. By ear, with a server whose name has link-local addresses alone, or `https://[fe80::1]` typed: "A link-local
   address is not taken: use the server's other address", in the form for the number, after "Connecting" as "Not
   connected. ..." for the name.
3. By ear, once: an action of an axTask list accepted before this version asks once more (its first press says what
   it does, or "Run <name>?" comes), and not again after it is accepted.

## Owed: axChatLocal fetches nothing for a certificate, counts only a whole firewall rule, and says what Windows did not let it read (batch P1c, 2026-12-02)

What the second look at 763c7ddf found (`docs/axChatLocal/SPEC.md` CH-7.2, CH-10.1, CH-10.6): for an https server's
certificate Windows fetches nothing from an address the certificate names; a firewall rule narrowed to a part of the
program's traffic is not counted, and F7's words for a rule end "it holds while Windows Firewall is on"; a table of
listeners Windows does not give stops the server at its start and is "not known" on F7; fe80::/10 is no longer taken;
a mistyped scheme is no address; a removed conversation's temporary files go with it. Held by `AxKitHttpTests`,
`FirewallRuleTests`, `ServerProcessTests`, `AddressRuleTests` and `KeptConversationsTests`; played on the hidden
desktop, without NVDA: the ten axChatLocal scripts and axStart's. Still owed:

1. One hearing with a real Tailscale certificate (`tailscale cert` on a computer of the tailnet, a server that shows
   it): axChatLocal connects over `https://` to the Tailscale name with nothing fetched for the certificate, and a server
   that shows its certificate without its issuer's is refused with Windows' words.
2. A trial with a second Windows account, by the maintainer (`docs/axChatLocal/local-system.md` section 6, the open point):
   whether another account can listen on the port of the server axChatLocal started while it runs, that is, whether
   llama-server's socket is exclusive.
3. With NVDA listening: `.\nvda-pass.ps1 axChatLocal` (05): F7's sentence about the rule heard whole with its new end,
   when a rule is there (with step 3 of batch P1's section below).
4. By ear: the app's new name as NVDA says it (the rename from axChat, the maintainer's of 2026-12-02, "the word chat
   is read first and then the qualifier"): in the window's title, in axStart's list and the Apps menu, and in the
   refusals that begin with it.

## Owed: a settings save passed over said once, the real Claude Code refused in a run that is not live, and axDown's and axChatLocal's new words (T1b, 2026-12-02)

What the second look at 3f36a19a found: a failed read in a window's mid-life stops no save, and a save passed over
because the file could not be read at the window's load says so once (`docs/axKit/SPEC.md` AX-5.3); a window's trust
change is written as it made it (AX-5.7, `docs/axClaude/stream-mode.md` SM-7.1); a run that is not live never starts
the real Claude Code (`docs/axKit/automation.md`, "The guard"); axDown's heading commands read a quote's lines
together and name the front matter and a comment (`docs/axDown/SPEC.md` AD-12.2); axChatLocal says a server that gave no
certificate as that (`docs/axChatLocal/SPEC.md` CH-7.2). Held by `SettingsReadTests`, `SettingsFileTests`,
`FolderTrustTests`, `ClaudeCodeProgramTests`, `ClaudeCodeGuardTests`, `StandInStartTests`, `BareSaidTests`,
`MarkdownEditTests`, `SettingsLoadPlacesTests` and `CertificateTests`; played on the hidden desktop, without NVDA:
axClaude's scripts that are not live, axDown's, axChatLocal's, axHelp's and axAutomate's. Still owed:

1. By ear, with a settings file held by another program at a window's start (a script cannot hold it): the notice
   "Settings are not saved: the settings file could not be read when this window opened, ..." heard whole at the
   first change of a setting, once, and as a system line in axClaude's and axTerminal's windows.
2. With NVDA listening: `.\nvda-pass.ps1 axDown` (22, its new last check): "Not on a line of code in a quote: nothing
   changed" and "Not in a comment: nothing changed" heard whole.
3. With a server whose handshake gives no certificate (none is at hand): axChatLocal's "the server gave no certificate"
   heard whole.

## Owed: axClaude's trust remembered per folder, the way back named, and another window's choice kept (G0b, 2026-12-01)

What the second look at 07535342 found, with the maintainer's decision CC-D5 (`docs/axClaude/stream-mode.md` SM-7.1,
SM-5.8): the stream's yes to a folder is remembered in the sealed settings, Session, "Forget this folder's trust",
takes it back; a typed command of the screen alone names the way back, a typed `/login` offers the screen; a window
keeping its session no longer writes its old source over another window's choice. Held by `FolderTrustTests` (new),
`SessionHandoverTests` (M1 and L3, each seen failing on the old code), `StreamModelTests` and `ScriptSourceTests`;
played on the hidden desktop, without NVDA: axClaude's stand-in scripts (56, a check more) and axHelp's. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axClaude` (56): "Not with the stream source: /help. Options, Feed axClaude
   from the screen, has it" heard whole, and the sign-in notice after a typed `/login`.
2. A run of a real Claude Code over its stream: a stream window on a folder trusted once, closed and opened again,
   starts without the question; Session, "Forget this folder's trust", and the next start asks.
3. A live recording, by the coordinator: the words of Claude Code's stream error when it is not signed in (L2), which
   `ClaudeCodeStream.AsksToSignIn` reads by the screen's words alone ("Please run /login"); recorded, the rule is
   checked against them.

## Owed: axDown's heading commands on list items and the ordinary outdent; axChatLocal's plain-http server said so (K3h and C5c, 2026-12-01)

What the second look at 28cff993 found: on a list item's line the heading commands put the number signs after the
marker (`docs/axDown/SPEC.md` AD-12.2); Alt+Left moves the lines after the item under its old parent by the markers'
difference, so the 111 outdents the repository's files refused are made (AD-12.7); a server that speaks plain http at
an https address is said as not answering over https (`docs/axChatLocal/SPEC.md` CH-7.2). Held by `MarkdownEditTests`,
`MarkdownMoveTests` (the generated test now plays every Alt+Left), `MarkdownMoveCheckTests`, `RegexLeftoverTests` and
`CertificateTests`; played on the hidden desktop, without NVDA: the scripts of axDown (22, a check more), axPreview and
axChatLocal. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axDown` (22): "Heading 1" after Shift+Alt+Right on a list item, the line
   read "- # two".
2. By ear, `docs/axDown/nvda-test-plan.md` section 10a: an Alt+Left of a numbered item from under a dash, its siblings
   heard under it at its words.

## Owed: axClaude's stream as the default, and the way back to the screen in Options (the gate G0, 2026-12-01)

The gate G0 of `docs/axChatLocal/claude-code-source.md` (`docs/axClaude/stream-mode.md` SM-9.1 and section 13, the last
part): a new axClaude window is fed by Claude Code's stream; the switch moved from Options, Developer to Options, "Feed
axClaude from the screen (the way back)", unchecked; every window script of axClaude names its source. Held by
`SettingsTests`, `StartupOptionsTests`, `ScriptSourceTests` (new, seen failing before the scripts named their source)
and `CommandMarkTests`; played on the hidden desktop, without NVDA: the stand-in scripts of axClaude (54, script 37's
check of the switch rewritten) and axHelp. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axClaude` (37): "Claude Code's screen, from the next axClaude window. This
   window keeps the stream" heard whole after the check item.
2. By ear, `docs/axClaude/nvda-test-plan.md` section 26, step 18: the item found at once in Options, read as a check
   item, not checked, and a new window on the screen after it; then the whole of section 26 (the gate G1).
3. The maintainer's own use of the stream in his daily work (SM-10.5): what is missing is written as items.

## Owed: axDown's moves refused where they would change the meaning, and the heading commands on underlined headings (batch K3f, 2026-12-01)

What the second look at 848cdd57 found (`docs/axDown/SPEC.md` AD-12.2 and AD-12.7): every move's result is read again
(`AxKit.Core/MarkdownMoveCheck`), and a move that would turn an item into words or an underline, join a line to an
underlined heading, turn a line into code or change a heading is refused, the edge sound and why ("It would read as the
words above it: nothing changed"); the heading commands know an underlined heading's level and write it with number
signs, its underline gone. Held by `MarkdownMoveCheckTests` (new) and `MarkdownEditTests`, each finding's case seen
failing on the old code; played on the hidden desktop, without NVDA: the scripts of axDown (22, two checks and a goal
more) and axPreview. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axDown` (22): the edge sound and "Line 4 would read as a heading: nothing
   moved" heard whole, and "Heading 3" after Shift+Alt+Right on Install.
2. By ear, `docs/axDown/nvda-test-plan.md` section 10a, step 5b: whether the reasons are the right length, and whether
   naming the line by its number is clear enough.

## Owed: axDown's moves read once, blank lines after indented code, and the heading commands read again (batch K3g, 2026-12-01)

What the second look at ec4195b7 found (`docs/axDown/SPEC.md` AD-12.2 and AD-12.7): a move reads its text once (about
13 ms on docs/axKit/SPEC.md, from about 32); the blank lines after indented code are no code, so section 7 of the
tutorial moves every way; the lines after a moved list item keep their items; a line passes an underlined heading
with the blank line above it; the heading commands know an underlined heading in a list item and refuse a result
that would not read as said. Held by `MarkdownMoveCheckTests`, `MarkdownEditTests` and `MarkdownMoveTests`, each
finding's case seen failing on the old code in a probe; played on the hidden desktop, without NVDA: the scripts of
axDown (22, one check more) and axPreview. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axDown` (22): "Moved above line 7" heard whole after Alt+Up on "Run it.".
2. By ear, `docs/axDown/nvda-test-plan.md` section 10a, step 5c: whether "written with number signs it would not" is
   a clear enough remedy, and whether "It would still read as a heading" says enough.

## Owed: axChatLocal pruned: the plain start, the local network alone, Safety's two facts, a kept conversation opened with no question (batch P1, 2026-12-02)

What batch P1 took out and changed (`docs/axChatLocal/SPEC.md` CH-2.4a, CH-5.3, CH-7.2, CH-10.1, CH-10.6; the maintainer's
decisions of 2026-12-02): the server started plainly, with no question about its files and no watchdog; an address
beyond this computer and the local network, and plain http to the network, each refused with its words; no
certificate question; F7 saying where the
server listens and the firewall rule's state; a kept conversation opened on the connection in use. Held by
`ServerProcessTests`, `FirewallRuleTests`, `AddressRuleTests`, `KeptConversationsTests`; played on the hidden desktop,
without NVDA: the ten axChatLocal scripts (09 and 12 are gone with what they played). The hearings owed for what was taken
out (the trust question, the approval question, the watchdog's words, "send it to <host>?", one window per kept file)
are withdrawn with it, here and in the sections of C4b, C5c and T1b. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axChatLocal` (01, 04, 05, 10): the connection form's text; the refusals "axChatLocal
   reaches this computer and your local network alone: ... is not on it" and "axChatLocal speaks plain http to this
   computer alone: ... is on your network, so it needs https" said whole; "The server program is ..." and
   "Starting llama.cpp's server" in their order, neither cut; the notice "Start llama.cpp's server?" at a plain
   start read with its text, on its confirming answer; F7's two sentences said whole, once; "Opened the conversation
   of ...; it goes on with ..." said whole.
2. By ear, `docs/axChatLocal/nvda-test-plan.md` sections 4 step 2, 6 step 1, 10 and 11 steps 7 and 8: whether F7's words
   are short enough to hear at once, and whether the firewall notice reads well with the command last.
3. By the maintainer, as administrator (section 10 step 3): with the rule added, F7 says "has an active rule", and
   the server still answers; the Block rule's form in the registry has not been measured (no Block rule was on the
   development computer).

## Owed: axJSON's moves from anywhere on a value's line, and the caret of a selection (batch K4b, 2026-12-01)

What the second look at c819ad0e found (`docs/axJSON/SPEC.md` AJ-6): the unit is the value on the caret's line where
the caret is in none (after Home or End), the container only on its bracket, blank and comment lines; a value swapped
with an identical one puts the caret at its new place; a value moved into a container whose bracket closes its last
value's line leaves the bracket there; the moves and the jumps of every editor act where the caret is in a selection.
Held by `JsonMoveTests` and `JsonMovePropertyTests` (new, every move of 300 generated documents against a model), each
finding's case seen failing on the old code; played on the hidden desktop, without NVDA: the scripts of axJSON (08,
three checks more), axDown and axPreview. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axJSON` (08): after Home and Alt+Down, "name moved after tools, 2 of 4"
   heard whole, and after Alt+Down on `[1, 1, 2]` the caret's new place read by the next Alt+Down's sentence.

## Owed: axJSON's moves and jumps by value (batch K4, 2026-12-01)

What batch K4 built (`docs/axJSON/SPEC.md` AJ-6): in axJSON the unit is the value the caret is in, its parent the
object or array around it. Alt+Up, Alt+Down, Alt+Page Up and Alt+Page Down move the value among its siblings, Alt+Right
into the value before it and Alt+Left out of its parent, Alt+Shift with each the parent; Ctrl+Up and Ctrl+Down go to
the previous and the next sibling, Ctrl+Shift with them to the parent's, Ctrl+Page Up and Ctrl+Page Down to the first
and the last, in a JSON file (in any other they stay the line and paragraph keys). Each move is one Ctrl+Z and one
sentence; one that cannot be made says why after the edge sound. Held by `JsonMoveTests` (new), `KeyTests` and
`TextBoxTests`; played on the hidden desktop, without NVDA: the scripts of axJSON (08, new), axDown and axPreview
(the editor shell changed). Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axJSON` (08): Ctrl+Down and Ctrl+Up said "name: demo" and the like. They are
   NVDA's own paragraph keys, after which it reads the line the caret lands on by itself (`EditKeys.Move` says nothing
   for them for that reason): heard whether NVDA reads the line as well as the window's words, or cuts them off; if
   so, the window's words go for these two keys, or the keys change (the maintainer's choice).
2. By ear, `docs/axJSON/nvda-test-plan.md` section 3b: whether the sentences of a move ("model moved after
   permissions, 2 of 4", "count moved into permissions, 3 of 3") are the right length, and whether a value of an
   array said by its value ("Bash moved last") is clear enough.

## Owed: underlined headings, rules and wrapped numbers in axDown's reading (batch K3e, 2026-12-01)

What the second look at ee44004a found in the one reading of Markdown (`AxKit.Core/MarkdownBlocks`;
`docs/axDown/SPEC.md` AD-12.7 and section 9): Alt+Right on "10." made "1." now puts a space after it, so its words
stay with the lines under it (H1); "* * *" and "- - -" are rules, no list items (M1); a dash four columns in under an
item's words it does not reach continues them (M2); a title underlined with `===` or `---` is a heading for the
heading keys, the heading sound, Ctrl+Page and the moves, which carry the underline with it (L1); in a paragraph only
a bullet or "1." with words starts an item, and Alt+Left numbers the numbered sibling it takes under it 1 (L2). Held
by `MarkdownBlocksTests`, `MarkdownMoveTests` (the generated lists with numbers of one to three digits) and
`MarkdownSectionsTests`, each finding's test seen failing on the old code; played on the hidden desktop, without
NVDA: the scripts of axDown (22, new, a README with underlined headings) and axPreview. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axDown` (22): the heading sound before NVDA reads "Install" on Down, none
   on its underline, and Ctrl+Shift+Down said "Install, heading level 2".

## Owed: axDown's list moves and outline on one reading of the columns (batch K3d, 2026-12-01)

What the look at 277fd6ba found, fixed by one structure in place of a fifth patch: axDown's list moves and its
navigation keys read list items, fences and indented code through one reading of the text's block structure by
columns (`AxKit.Core/MarkdownBlocks`; `docs/axDown/SPEC.md` AD-12.7 and section 9). A tab after a list marker now
moves with the item (H1); a fence opened on an item's own line no longer makes every item after it vanish for the
keys and the moves (High); five blanks after a marker start code, never a fence (L1); a line of code with blanks
alone moves with the code (L2); in axFile, Ctrl+Page Up from the "Not shown" line goes to the first entry (L3,
`docs/axKit/SPEC.md` AX-8.18). Held by `MarkdownBlocksTests` (new), `MarkdownMoveTests` (the generated lists with a
tab in every place, checked through the reading), `MarkdownElementsTests` and `ListMoveTests`, each finding's test
seen failing on the old code; played on the hidden desktop, without NVDA: the scripts of axDown, axPreview and axFile
(axFile 01 with its new check). Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axFile` (01): Ctrl+Page Up on "Not shown: 1 hidden, 1 starting with a
   period" reads the first entry.

## Owed: the lists' fixes after the second look at 327a7a3c (batch K3c, 2026-12-01)

What the second look at 327a7a3c found, fixed: axDown's deeper and shallower list moves know a fence opened on an
item's own line ("- ```make") and keep its code's tabs, and keep a tab across the code's start after a move of four
columns (`docs/axDown/SPEC.md` AD-12.7); in axTask sorted by name, Ctrl+Page Up and Ctrl+Page Down go to the first
and the last item past a file that does not read as an item (`docs/axTask/SPEC.md` TK-4.6, `docs/axKit/SPEC.md`
AX-8.18). Held by `MarkdownMoveTests` (the generated lists now with fences on item lines) and `ListMoveTests`;
played on the hidden desktop, without NVDA: axTask 10 with its new check (seen failing on the old build), and the
scripts of axTask, axDown, axFile and axMedia. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axTask` (10): sorted by name, Ctrl+Page Down from Broken.json reads the
   last item.

## Owed: the moves of every list, the keys that made way for them, and the last word after a burst of arrows (batch K3, 2026-11-30)

What batch K3 built (`docs/axKit/SPEC.md` AX-8.18, "The moves of every list", AX-7.14; `docs/axKit/framework.md`
FW-4.10b): Alt+Up, Alt+Down, Alt+Page Up and Alt+Page Down move an item, Alt+Shift with them its section, and
Ctrl+Page Up and Ctrl+Page Down go to the section's first and last item, in every list of the item window; axTask's
items, axFile's Favorites and axMedia's queue move, every other list says why. axMedia's speed went to Ctrl+U and
Ctrl+Shift+U, axJSON's choices to Ctrl+P, Ctrl+D, Ctrl+Shift+D and Ctrl+M. After a burst of arrows every list sends
the focus for the row it rests on again, and the hotkey windows' list and the command palette say their row once per
burst. The last look at batch K2 (603be489) is in the same batch: a tab-indented child moves with its item, Alt+Page
keeps a line in its front matter or comment, `<!-->` closes on its line, and a blank line after `---` is no front
matter (`docs/axDown/SPEC.md` AD-12.7, section 9). Held by `tests/AxKit.Tests` (`ListMoveTests`, `ListMoveKeysTests`,
`ListTests`, `KeyTests`, `MarkdownMoveTests`, `MarkdownSectionsTests`), `tests/AxTask.Tests` (`ListOrderTests`),
`tests/AxMedia.Tests` (`PlayQueueTests`) and `tests/AxAutomate.Tests` (`LastWordTests`); played on the hidden desktop,
without NVDA, on 2026-11-30: axTask 27, axFile 06, axMedia 03 and 09, axJSON 07, axClaude 82 (new), axStart 01, and
the scripts of every app whose lists or keys changed. Still owed:

1. With NVDA listening, once the capture add-on of the repository is installed again (`tools/nvda-capture`, version
   0.2.0, which logs every focus NVDA takes): `.\nvda-pass.ps1 axClaude` (script 82), `axTask` (27), `axStart` (01),
   `axFile` (06), `axMedia` (03, 09), `axJSON` (07).
2. By ear, the burst above all (docs/axClaude/nvda-test-plan.md, the stream's step 6, "A fast run of arrows";
   docs/axTask/nvda-test-plan.md step 1a): after a fast run of arrows in a question's answers and in a list of axTask,
   the last answer heard is the one the list rests on, never the one before, and none is read twice; in axStart's
   list under the field, one match said per burst. Then the add-on's log: the last "focus" line is the resting row.
3. By ear: the moves' one announcement and the selection read after it (axTask step 1a, axFile 6.3, axMedia 3a), and
   axJSON's choices on Ctrl+P, Ctrl+D, Ctrl+Shift+D and Ctrl+M (docs/axJSON/nvda-test-plan.md 3a; Ctrl+M types no
   line break).

## Owed: the moves of every list after their second look (batch K3b, 2026-12-01)

What the second look at batch K3 (0ccce427) found, fixed: axDown's deeper and shallower list moves keep every
character of the code under an item of any depth, a Makefile's tab included (`docs/axDown/SPEC.md` AD-12.7); in
axTask a file that does not read as an item takes no part in a move ("This file could not be read; it cannot be
moved" on it, the edge sound past it, Ctrl+Page Down stops before it, nothing written; `docs/axTask/SPEC.md` TK-4.6);
a move that leaves the order as it was writes nothing and sounds the edge, in every list; the command palette and the
hotkey windows say no word after they closed, over the notice of the command they ran (`docs/axKit/SPEC.md` AX-10.4);
`expect last` holds a word to the whole row. Held by `MarkdownMoveTests` (with generated nested lists), `ListMoveTests`
and `LastWordTests`; played on the hidden desktop, without NVDA: axTask 10 and 22 with their new checks, and the
scripts of the apps whose lists changed. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axTask` (10, 22): the refusal on a damaged item's file and the edge after it;
   after F1, "filter", and Up with Enter at once, NVDA reads Filter's field and nothing of the palette after it.
2. By ear, as `expect last` checks only axKit's own resend: the last word after a burst is the row landed on (the
   section of batch K3 above, item 2).

## Owed: axDown's moves and jumps after their second look (batch K2b, 2026-12-01)

What the second look at batch K2 (0cb588b3) found, fixed (`docs/axDown/SPEC.md` AD-2.3b, AD-12.7, section 9): the
heading keys (Ctrl+Shift+Up and Down, Ctrl+Page Up and Down) mean the heading in a Markdown file alone, by paragraph
in a .txt or any other file, in axDown and axPreview; front matter, HTML comments and a # line indented under a list
item are no headings; an ordered item made the first child is numbered 1; a depth change keeps each line's own blanks
and a code block's characters; CommonMark's content column and levels; a line move keeps its selection and never
leaves a code block; Ctrl+Page Down never goes back; a move plays no heading sound; the key families' matches take
the vocabulary's "shift+alt+". Held by `tests/AxKit.Tests` (`MarkdownMoveTests`, `MarkdownSectionsTests`,
`KeyFamiliesTests`); played on the hidden desktop, without NVDA, on 2026-12-01: `tests/scripts/axDown` and
`tests/scripts/axPreview` whole (axDown 21 new, axPreview 01 with a plain text file's paragraph keys). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axDown`, `.\nvda-pass.ps1 axPreview`): scripts axDown 21 and axPreview 01.
2. By ear (docs/axDown/nvda-test-plan.md section 10a, step 5a): what NVDA reads of a selection a line move keeps,
   and that no heading sound follows a move onto a heading.

## Owed: axChatLocal takes no connection while a reply is coming (batch C4d, 2026-11-30)

What the second look at batch C4c (9c4700b6) found, fixed (`docs/axChatLocal/SPEC.md` CH-2.4a, CH-5.2, CH-5.3): a Go or
a server start that answers while a reply is coming is not taken and asks nothing, "A reply is still coming: Ctrl+I
stops it first; still connected as before"; "nothing fits" when the prompt reaches the whole context; an old file
written again on opening keeps its last-write time; the shortening's Send it refused because the connection changed
puts the message back, and its question says "the conversation without the oldest exchange"; Ctrl+N refused while an
opening is read. Held by `tests/AxChatLocal.Tests` (`KeptFourthLookTests`); played on the hidden desktop, without NVDA, on
2026-11-30: `tests/scripts/axChatLocal` whole (03 with the connection refused while a reply comes, the stand-in's model
list five seconds late). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axChatLocal`): script 03's last check; whether the refusal is heard over the
   reply's speech (docs/axChatLocal/nvda-test-plan.md section 4a, step 5).

## Owed: axChatLocal never adds a reply to a conversation opened while it came, and offers what fits the whole context (batch C4c, 2026-11-30)

What the second look at batch C4b (b8e9c3ba) found, fixed (`docs/axChatLocal/SPEC.md` CH-2.4a, CH-5.1 to CH-5.3): an
opening refused while a reply is coming and a message refused while an opening is read, a reply added only to the
conversation it was asked in; every exchange offered, with "little room to reply", when only that fits the whole
context; the window's close waiting two seconds at most for the last keep; the shortening's resend asking CH-2.4a's
question; no plain system prompt of batch C4 read or left in a `.bad` copy; old blobs written again with their
purpose; the server marks' key never replaced on a read that failed. Held by `tests/AxChatLocal.Tests`
(`KeptThirdLookTests`); played on the hidden desktop, without NVDA, on 2026-11-30: `tests/scripts/axChatLocal` whole (03
with the opening refused while a reply comes). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axChatLocal`): script 03; whether "A reply is still coming: Ctrl+I stops it
   first" is heard over the reply's speech.
2. By ear (docs/axChatLocal/nvda-test-plan.md section 11, step 9; section 12, step 6): the close right after a reply's
   Done with keeping on, and the offer with little room against the real llama-server with a small context (no
   recording gives those numbers).

## Owed: axDown's moves and jumps, and the view's step taken from the control (batch K2 and the second look at K1, 2026-11-30)

axDown's and axPreview's heading as the parent of the lines and axDown's moves (`docs/axDown/SPEC.md` AD-2.3b,
AD-12.7): Ctrl+Shift+Up and Down by heading, Ctrl+Page Up and Down to the heading section's first and last line,
Ctrl+P and Ctrl+Shift+P by paragraph; Alt+Up and Down the line, Shift+Alt+Up and Down the heading section,
Alt+Page Up and Down the line to its section's edge, Shift+Alt+Page Up and Down the section first or last, Alt+Right
and Alt+Left a list item's depth. With it the second look at K1 (`docs/axKit/SPEC.md` AX-8.9): the view's step is
the control's own, as Windows measures the font, and the caret is never left outside the view. Held by
`tests/AxKit.Tests` (`MarkdownMoveTests`, `MarkdownSectionsTests`, `NoWrapViewTests`, `KeyTestTests`,
`TextBoxTests`, `KeyTests`, `TextJumpsTests`); played on the hidden desktop, without NVDA, on 2026-11-30:
`axDown/20-moves-and-jumps` (new), `axDown/19` (a left-edge step and a run in Times New Roman added), `axDown/02`,
`17`, `axPreview/01`, `04`, then the folders of axDown, axPreview, axJSON and axTerminal and `axTask/09` recorded.
Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axDown`, then `axPreview`): that each move's sentence is heard whole and
   NVDA reads nothing of the moved text over it (the change goes in through the selection, as Format's does); that
   Ctrl+Shift+Down by heading is heard once, with no "selected" or "unselected"; that Ctrl+P's first line is heard
   once.
2. Probable, from the second look at K1: whether NVDA reads only the first wrapped row after Ctrl+Up or Ctrl+Down
   with word wrap on (it reads "the line" at the caret, which for a wrapped line is its first row). If it does, what
   to do: have `EditKeys.Move` say the logical line itself for Ctrl+Up and Ctrl+Down (`TextUnits.LineWords`, one
   announcement, as the other four keys do) when word wrap is on and the line is longer than its first row, and
   change AX-8.19's "NVDA reads the line itself" with it.
3. By ear (`docs/axDown/nvda-test-plan.md` 3a, 3b and 10a, `docs/axPreview/nvda-test-plan.md` 1.5): the words of the
   moves; the view with word wrap off in Segoe UI and in a second font, typing past the right edge and Left past the
   left edge, the caret never out of sight; whether the Alt keys of the moves sit well under the fingers.

## Owed: every text field's lines, paragraphs and new line keys, and the view without word wrap (batch K1, 2026-11-30)

The maintainer's key work before 6.0.0, built once in the shared text field (`docs/axKit/SPEC.md` AX-8.19, AX-8.9,
AX-8.18's unit and its parent; `AxKit.Forms/EditKeys`, `AxKit.Core/TextUnits`, `AxKit.Core/NoWrapView`): Ctrl+Up and
Ctrl+Down by logical line, Ctrl+Shift+Up and Ctrl+Shift+Down by paragraph (the line reached said), Ctrl+Page Up and
Ctrl+Page Down to the paragraph's start and end, Alt+Enter and Alt+Shift+Enter a new line after the paragraph and at
the end; with word wrap off the view one character at a time; the navigators' section keys on Ctrl+Shift+Up and
Ctrl+Shift+Down, axTask's Move up and Move down on Alt+Up and Alt+Down, Move to the top and bottom on Alt+Page Up and
Alt+Page Down. Held by `tests/AxKit.Tests` (`TextUnitsTests`, `NoWrapViewTests`, `TextModesTests`, `TextBoxTests`,
`KeyTests`, `KeyTestTests`); played on the hidden desktop, without NVDA, on 2026-11-30: `axDown/19-new-line-and-the-view`
(new), `axDown/02`, `15`, `17`, `axPreview/01`, `04`, `axGIT/05`, `axTask/09`, `18`, `27`, then every app's folder
recorded. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axDown`, then `axTask`, `axGIT`, `axPreview`): that NVDA reads the whole line
   after Ctrl+Down with word wrap on, as it read the paragraph before (its own paragraph script); that Ctrl+Shift+Down
   is heard once, axKit's line alone, with no "selected" or "unselected" of NVDA's selection script; that "New line 8"
   after Alt+Enter is heard whole and NVDA does not read the old line over it.
2. By ear (`docs/axDown/nvda-test-plan.md` 3a and 3b, `docs/axClaude/nvda-test-plan.md` 7a of both sections,
   `docs/axTerminal/nvda-test-plan.md` the mode key): the view with word wrap off moving one character at a time while
   typing past the edge and with Left past the left edge, and nothing jumping in axTerminal's screen view, whose rows
   are replaced each frame with word wrap off; axClaude's live scripts 02 and 04, rewritten for the keys and not run
   (they need Claude Code signed in); whether Alt+Up and Alt+Down in axTask's lists, and the section keys on
   Ctrl+Shift, sit well under the fingers.

## Owed: axChatLocal never sends an opened conversation to another server unasked, and keeps the system prompt encrypted (batch C4b, 2026-11-30)

What the second look at axChatLocal's kept conversations (C4, 36991f83) and the last look at C3c (1214d13b) found, fixed
(`docs/axChatLocal/SPEC.md` CH-2.4a, CH-5.1 to CH-5.3, CH-10.6): the server a conversation was held with kept in its file
as a keyed mark, and the question "This conversation was held with another server: send it to ...?" on Keep it here
unsent, at the opening, the first connection after it and each message until Send it; the system prompt encrypted in
the settings; one window per kept file, a name taken in one step, a file gone never made again; the shortening
offered only when it can fit; the server's PATH Windows' own folders alone, System32 first for a library, a missing
library said without a window of Windows'. Held by `tests/AxChatLocal.Tests` (`KeptSecondLookTests`, `ApprovedStartTests`,
`LauncherTests`, `ContextShorteningTests`, `KeptConversationsTests`, `DataFlowTests`) and `tests/AxKit.Tests/UserSecretTests`;
played on the hidden desktop, without NVDA, on 2026-11-30: `tests/scripts/axChatLocal` whole (10 with the question, 07
with the encrypted prompt); b12810's `--help` read by hand through the new start. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axChatLocal`): scripts 07 and 10; whether the question's title, with its host,
   is heard whole before its text, whether "Opened the conversation of ..." at the start of its text is heard, and
   whether the list starting on Keep it here unsent is clear when the question comes from Enter in the field.
2. By ear (docs/axChatLocal/nvda-test-plan.md section 11, steps 7 and 8; section 12, step 5): two axChatLocal windows and one
   kept file (no script starts a second window), a kept file removed in File Explorer while it is shown, and the
   failure that names the system prompt against the real llama-server with a small context.

## Owed: axChatLocal keeps conversations when asked, opens them again, and shortens one only at the user's word (batch C4, 2026-11-30)

axChatLocal's fourth batch (`docs/axChatLocal/SPEC.md` CH-5.1 to CH-5.3; local-system.md D1, D4): Options, Keep conversations
(off at first) and Keep conversations for (a month at first), each conversation one file encrypted for the Windows
account and named by its date, Session, Open a conversation with Enter and Delete, the removal of old files at the
start, the offer to send a conversation too long for the model without its oldest exchanges, and the connection's
system prompt. Held by `tests/AxChatLocal.Tests` (`KeptConversationsTests`, `ContextShorteningTests`, `DataFlowTests`);
played on the hidden desktop, without NVDA, on 2026-11-30: `tests/scripts/axChatLocal` 10 (kept, opened, removed), 11
(the shortening, from the recording `too-long`) and 07 (the system prompt). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axChatLocal`): scripts 07, 10 and 11; whether "Removed" is heard before the list
   shown again takes the focus, whether the notice "Too long for the model: send it without the oldest exchange?" is
   heard whole with its text on demand, and whether the list's name "Open a conversation, Delete removes one" is too
   long to hear at each opening.
2. By ear (docs/axChatLocal/nvda-test-plan.md sections 11 and 12): the removal of old files said once at the start while
   the connection form or the opening is said (it may be cut short; a script cannot age a file), the row of a file
   another account wrote, and the shortening against the real llama-server with a model of a small context.

## Owed: axChatLocal starts llama.cpp's server, manages its models and keeps its connections (batch C2, 2026-11-30)

axChatLocal's second batch (`docs/axChatLocal/SPEC.md` CH-1.3, CH-2.4, CH-2.5, CH-10): Session, Start the server and Stop the
server, the server program and the model folder chosen with the Windows pickers, Session, Models (Load, Unload, Use it
in this conversation), the kept connections (Session, Connect to and Connections, `AxKit.exe chatlocal <name>`, the start
on the connection used last) and Session, Choose the model. Held by `tests/AxChatLocal.Tests` (`LauncherTests`,
`RouterTests`, `ModelPresetTests`, `ConnectionsTests`); played on the hidden desktop, without NVDA, on 2026-11-30:
`tests/scripts/axChatLocal` 05 to 08 against the runner's stand-ins (01, 02 and 04 changed for the list of Session,
Connect to). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axChatLocal`): scripts 05 to 08; whether "Starting llama.cpp's server" is heard
   before the list of models without being cut, whether the rows of Session, Models ("name, not loaded") and the list
   "What to do with ..." are read as lists with their names, and whether "... is loaded" is heard while the user
   types.
2. By ear, against the real llama-server b12810 (docs/axChatLocal/nvda-test-plan.md sections 6 to 9): the Windows file and
   folder pickers at the first start; a load of a large model, its "Loading" and, minutes later, "is loaded"; the
   server's end by itself (ended from Task Manager); no llama-server process left after the window closes; the form
   "Connection" with its button Remove this connection; Choose the model and the reply of the model chosen.

## Owed: axChatLocal's conversation stays in its window, and every reply ends (batch C1b, 2026-11-30)

What the second look at axChatLocal's first batch found, fixed (`docs/axChatLocal/SPEC.md` CH-2.3, CH-2.4a, CH-3.1a, CH-4.6,
CH-6.1, CH-7.3, CH-7.5): axChatLocal is a row of `McpTools.NeverReadApps`, so its window records no announcement for a
report, serves no pipe and refuses AI help; its report form says that nothing of the conversation is in it; another
address asks "Start a new conversation?" first; the caution is written again after a new conversation; a reply
always ends; a message taken back is said wherever it went; a key a reply's 401 refused is forgotten. Held by
`tests/AxChatLocal.Tests/SecondLookTests` and `tests/AxKit.Tests/PrivateWindowsTests`; played on the hidden desktop,
without NVDA, on 2026-11-30: `tests/scripts/axChatLocal` 02 (the report, AI help, another address, the caution) and 04
(the key refused at a reply). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axChatLocal`): scripts 02 and 04; whether the report form's text is heard whole
   with axChatLocal's sentence in it, and whether "AI help is not offered in axChatLocal: ..." is heard after the refusal's
   sound without being cut.
2. By ear, against a real llama.cpp server (docs/axChatLocal/nvda-test-plan.md sections 4 and 4a): the question before
   another address, read as a form with its list on New conversation; a message written out at the end of the
   conversation when the field held other text, and the words that say so; a second Go while one is on its way,
   "Already connecting" (no script can reach that moment: the stand-in answers at once).

## Owed: axChatLocal, a reply from a local model heard and stopped (batch C1, 2026-11-30)

axChatLocal's first build (`docs/axChatLocal/SPEC.md` stages 1 and 2, batch C1): the connection
form and Go, a reply arriving under `ai:` and spoken a sentence at a time, Ctrl+I, the failures in the server's words,
the caution of what the model writes. Held by `tests/AxChatLocal.Tests` from the recordings of llama-server b12810;
played on the hidden desktop, without NVDA, on 2026-11-30: `tests/scripts/axChatLocal` 01 to 04 against the runner's
stand-in of a chat server. No NVDA pass has heard axChatLocal yet. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axChatLocal`): scripts 01 to 04; whether "Connected to llama.cpp server, model
   ..." is heard whole after the form closes, and whether the first sentence of a reply follows the reply's sound
   without being cut.
2. With NVDA listening, against a real llama.cpp server and a model that writes long replies (docs/axChatLocal/nvda-test-plan.md
   sections 2 and 3): whether a sentence a time, in batches of 100 ms, is heard as prose, none cut by the next and
   none twice; whether "Stopped" cuts the speech at once; whether reading the conversation with the arrows while a
   reply arrives keeps the caret and the line read (AX-7, rule 1).
3. By ear, the maintainer's: the label `ai:` heard before every reply's first line, and whether the caution line at
   the first connection is the right length (section 7 of the spec, questions 1 and 5); the sounds of a reply
   arriving and of Done, axClaude's for now (question 6).

## Owed: Enter's advice says what Enter sends when messages come back (the fourteenth review of 2026-11-30)

The fourteenth review of axClaude's message path, repaired on 2026-11-30 (`docs/axClaude/SPEC.md` D33): when several
of the user's messages come back the words count them and say that Enter sends the field as one message ("Not sent
yet: your 2 messages are back in the message field, one after another; Enter sends the field as one message, or edit
it first"); a message behind a line an AI offered is named once ("your message after the line was not typed and is
back in the message field"); a row that held other text, or was not drawn, is said with when axClaude looked ("Not
sent: Claude's prompt row held other text when axClaude looked; …"); with the field holding other text, the user's
own texts are "here" and an AI's line only "Not put into the field". Held by `MessageFlightTests`; played on the
hidden desktop, without NVDA, on 2026-11-30: the changed `tests/scripts/axClaude/71`, `73`, `75` and `80`, with every
other script of axClaude. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): scripts 71, 73, 75 and 80; whether the longer words ("held
   other text when axClaude looked", "one after another; Enter sends the field as one message, or edit it first") are
   heard whole, and whether they read well enough or want shortening.

## Owed: axGIT opens a repository only when it knows every setting of its own (the one look at the prune, 2026-11-30)

The one look at the prune (`docs/axGIT/SPEC.md` AG-1.6b, AG-1.6d): the prune's table of program keys turned around
into a list of the settings known to be harmless (`GitTrust.Known`). A repository with any other setting of its own
is held by the window with no list read, and the notice "Repository not opened" says "axGIT does not open this
repository: its settings hold <names> that axGIT does not know. Repository hooks shows them; you can use the
repository in axTerminal."; every command says the same; the status bar says "Status not read"; Repository hooks
shows the settings with their values, and Open in axTerminal types a hook alone. Held by `GitSessionTests`,
`GitTrustTests` and `GitRepositoryHooksTests` against git; played on the hidden desktop, without NVDA, on 2026-11-30:
every script of `tests/scripts/axGIT`, the changed `08-settings-and-servers` and `09-repository-hooks` among them.
Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axGIT`): script 09; whether the notice is heard whole after "Trusted",
   with a long list of names, and whether the refusal on F5 or an arrow into a list is the right length to hear each
   time.
2. With NVDA listening: in Repository hooks, a setting's part ("Setting include.path, which axGIT does not know",
   its value, its file) and Ctrl+T on it, "<name> is a setting: axGIT types no command for it".
3. By ear, on the maintainer's own repositories: which of them are not opened now, and whether a setting they hold
   belongs on the list (each a decision of his: a new entry needs its reason in `GitTrust.Known`).

## Owed: axGIT fetches only from a server and opens no repository on another computer (the one look at the allow-list, 2026-11-30)

The one look at the allow-list (`docs/axGIT/SPEC.md` AG-1.5, AG-1.5b, AG-1.6b, AG-1.6f, AG-5.4c): `GIT_CONFIG` taken
out of every run; a repository on another computer, or whose git folder, common folder or settings file is there, is
not opened ("axGIT does not open a repository on another computer: its files can change between axGIT's check and
git's command. Use it in axTerminal."), with no question for one on a share; no command with a git older than 2.44;
`core.symlinks` known only as false, the hooks of the settings and `user.name`, `user.email` off the list; a fetch and
a pull from a folder or a share refused ("Fetch not started", "axGIT fetches only from a server: fetch from a folder
in axTerminal. Nothing was fetched."). Held by `GitSessionTests`, `GitTrustTests`, `GitRunnerTests` and
`GitRunnerProcessTests`; played on the hidden desktop, without NVDA, on 2026-11-30: every script of
`tests/scripts/axGIT`, the changed `03-changes`, `04-log-branches` and `08-settings-and-servers` among them. The
script 04 no longer fetches or pulls (its remote is a folder): its checks of "Fetched", "Pulled", a second pull, a
pull asked while a fetch runs and a failed fetch moved to the test plan's 4.4 and 4.5, by ear with a server. Still
owed:

1. With NVDA listening (`.\nvda-pass.ps1 axGIT`): script 04, the two refusals of a fetch and a pull from a folder
   heard whole.
2. By ear with a remote on a server (`docs/axGIT/nvda-test-plan.md` 4.4, 4.5): Fetched, Pulled, Already up to date,
   Working for a pull asked during a fetch, and Fetch failed with the network off.
3. By ear: a repository opened through a share (test plan 6.8): no question, the notice "Repository not opened"
   with the words above.
4. By ear, on the maintainer's own repositories: any that sets `user.name` or `user.email` in its own settings, or a
   hook of the settings, is not opened now; move the name to the global settings (`git config --global`), or say
   whether the list should take them back.

## Owed: the words of a message given back count it, and Ctrl+C's words say only what the row showed (the thirteenth review of 2026-11-30)

The thirteenth review of axClaude's message path, repaired on 2026-11-30 (`docs/axClaude/SPEC.md` D33 and FR-2.3a):
the words of messages given back count what came back ("the 2 after it were not typed either", "your messages are
back in the message field", an offered line never counted in the field); Ctrl+C from the Send key menu says "Claude's
prompt row last showed your message before your Ctrl+C." with nothing of what the key did; the advice after a draft is
"the Send key menu can empty the row"; the line after an interrupt names the Enter first; a message sent into a
question is taken at the interrupt; closing says "may be lost" while an interrupted end waits over a draft. Held by
`MessageFlightTests`; played on the hidden desktop, without NVDA, on 2026-11-30: the changed
`tests/scripts/axClaude/73`, `78`, `80` and `81`, with every other script of axClaude. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): scripts 73, 78, 80 and 81; whether "the Send key menu can empty
   the row" reads as well as the words it replaced, and whether "Claude's prompt row last showed your message before
   your Ctrl+C." is heard whole before the Send key menu's own closing.
2. With Claude Code itself (the coordinating session's live runs): Ctrl+C from the Send key menu while Claude works,
   right after a message's Enter: whether Claude Code puts the message back on its row, and that the next message
   then comes back with "Claude's prompt row held other text when axClaude looked" ("holds other text" until the
   fourteenth review; FR-2.3a, the trade-off kept, L3).

## Owed: axGIT asks git, runs no hook or program of the repository's, and shows them (the prune of 2026-11-30)

The maintainer's decision of 2026-11-30 (`docs/axGIT/SPEC.md` AG-1.6 to AG-1.6e): axGIT no longer reads git's files
itself; it asks one short question before git runs in a repository ("Run git in this repository? …"), and every git
process after it runs no hook and none of the programs the repository's settings name, as git lists them; a changing
command says once what it did not run; Repository hooks (Ctrl+K) shows them, saves them as text, and Open in
axTerminal (Ctrl+T) hands one to axTerminal typed and not sent, after one question. Held by unit tests against git
(`GitSessionTests`, `GitTrustTests`, `GitRepositoryHooksTests`); played on the hidden desktop, without NVDA, on
2026-11-30: every script of `tests/scripts/axGIT`, the new `07-the-question` and `09-repository-hooks` among them. The
owed hearings of the trust notices of the review's fourth to eleventh passes went with those notices. Still owed,
`docs/axGIT/nvda-test-plan.md` sections 1, 6 and 7, and 9:

1. With NVDA listening (`.\nvda-pass.ps1 axGIT`): scripts 01, 07, 09 and 10; whether the question, with the folder
   first, is heard whole and is the right length at each new repository, and whether "Trusted" and the Changes list
   follow it once each and in that order.
2. With NVDA listening: "Committed <hash>. axGIT did not run the pre-commit hook; Repository hooks shows it." heard
   whole, and whether the sentence is the right length after every first changing command of a repository with hooks.
3. With NVDA listening: Repository hooks in the details, a long hook's text read line by line, and the question of
   Open in axTerminal read whole before its buttons.
4. By ear: Open in axTerminal's Open, an axTerminal window whose field says "Command, put here by another program and
   not sent…" with `git hook run pre-commit` (a program's `sh.exe -c …` went with the one look at the prune: a
   setting has no command now).
5. Live, with a git of 2.54 or later (not installed here): that `hook.<event>.enabled=false` turns off every hook of the
   event, a hook of the settings among them.
6. Carried from the fourth pass: "Push not started: This remote is a folder; push to it in a terminal. Nothing was
   sent." and "Pull not started", each read at once on Ctrl+P and Ctrl+L; and a live push to a remote on a server
   (section 4.4), which no script reaches.

## Owed: every word about the row says what axClaude saw and when (the twelfth review of 2026-11-30)

The twelfth review of axClaude's message path, repaired on 2026-11-30 (`docs/axClaude/SPEC.md` D33, point 4, "Every
word about the row says what axClaude saw and when it looked"): the words about a draft on Claude Code's row say what
the row last showed and when axClaude looked ("Claude's prompt row last showed your message when axClaude looked
after your Enter: …", "… before your Ctrl+C, which clears the row."); Ctrl+C from the Send key menu decides at the
key; an interrupt with nothing drawn after it is decided from the last frame three seconds later; an Enter of the
empty field pressed before an interrupted draft was said is dropped and said; the Enter goes again only after a frame
drawn after the Enter. Played on the hidden desktop, without NVDA, on 2026-11-30: the changed
`tests/scripts/axClaude/73` to `76`, `78`, `80` and the new `81`, with every other script of axClaude and of the AI
tools. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): scripts 73, 78, 80 and 81; whether the longer words ("Claude's
   prompt row last showed your message when axClaude looked after your Enter: Enter in the empty field sends it, the
   Send key menu can clear it") read well, and whether "… before your Ctrl+C, which clears the row." is heard whole
   before the Send key menu's own closing.
2. With Claude Code itself (the coordinating session's live runs): Escape at an idle prompt holding a draft (does
   Claude Code draw anything, and does it clear the draft), and whether 2.1.331 or later draws the interrupt and the
   restored message in one frame; what it draws after an Enter it drops, which the Enter sent again now waits for.

## Owed: "taken" and "after" are read only from output (the eleventh review of 2026-11-30)

The eleventh review of axClaude's message path, repaired on 2026-11-30 (`docs/axClaude/SPEC.md` D33, point 4,
""Taken" and "after" are read only from output"): a frame counts as after the Enter or the interrupt only when it
holds output written after it; /exit flies as any message until Claude Code has ended; only a command's own screen
means it was taken; Ctrl+C from the Send key menu ends no frame and says "Claude's prompt row shows your message.
Your Ctrl+C clears it."; a draft of other text is said as a draft; the empty field's Enter waits while an interrupted
message's end is undecided. Played on the hidden desktop, without NVDA, on 2026-11-30: the changed
`tests/scripts/axClaude/64` and `80` (the stand-in's new `answerKeys`), with every other script of axClaude and of the
AI tools. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): scripts 64 and 80; whether "Claude's prompt row shows your
   message. Your Ctrl+C clears it." is heard whole before the Send key menu's own closing.
2. With Claude Code itself (the coordinating session's live runs): what Claude Code draws after an Escape and after
   Ctrl+C on a row that holds a draft, and after an Enter it drops (the stand-in's `answerKeys` stands for it): with
   nothing drawn, an interrupted message's end stays undecided, the empty field's Enter waits three seconds and is said
   as not sent, and the row is not emptied of it before the next message; the screen of /model and /permissions in a
   newer version against `ClaudeCodeTexts.CommandScreens`.

## Owed: the words about a message's flight are true, and all of them are Core's (the tenth review of 2026-11-29)

The tenth review of axClaude's message path, repaired on 2026-11-29 (`docs/axClaude/SPEC.md` D33, point 4, "The
words are true, and every word about a flight comes from Core"; FR-2.3a): an interrupt decides only from a whole frame
drawn after the Enter, else from the first whole frame after the interrupt, and a draft found then is said as
"Claude's prompt row shows your message after the interrupt: …", never as one Claude Code had not taken; Ctrl+C from
the Send key menu during a flight is such an interrupt; /exit, /permissions and /tasks end taken, and Claude Code ending
by itself decides from its final frame; a line written out on a stop survives later stops until something is sent;
the words say whose Enter it was; an Enter of the empty field behind a draft then said is dropped and said. Played on
the hidden desktop, without NVDA, on 2026-11-29: the changed `tests/scripts/axClaude/64` (the interrupt at once) and
`80` (the interrupt's words, Ctrl+C from the Send key menu), with 05, 08, 70, 71 and 73 to 79. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): scripts 64 and 80; whether "Claude's prompt row shows your
   message after the interrupt: Enter in the empty field sends it, the Send key menu can clear it", said a tenth of a
   second after the interrupt, is heard whole after the interrupt's own speech; whether the same words said before
   Ctrl+C from the Send key menu goes are heard before the menu's own closing; whether "Your Enter in the empty field
   was not sent: it was pressed before axClaude said the draft. Enter again sends it" reads clearly after the draft's
   words.
2. With Claude Code itself (the coordinating session's live runs, not recorded here): an interrupt while Claude Code
   holds messages it queued while working; whether Claude Code draws anything after an Escape on an idle row with a
   draft (axClaude now ends a frame itself a tenth of a second after the interrupt).

## Owed: every end of a message's flight says a draft left on the row (the ninth review of 2026-11-29)

The ninth review of axClaude's message path, repaired on 2026-11-29 (`docs/axClaude/SPEC.md` D33, point 4, "Every
way a flight after its Enter can end says a draft left on the row"; FR-2.3a; the table of what is said;
`docs/axKit/mcp.md` MC-9.3): an interrupt or a failed check after a message's Enter decides at once from the last frame,
and a draft there is said and never emptied by the next message; a stop, a restart, New session, a folder change or
Claude Code ending by itself writes the message out in the conversation; a question after the Enter is followed by
a look at the first frame that asks nothing; a draft of a line an AI offered is said as that line, the caution first;
the conversation's line names the message by its first words; a message with a tab is held by the row; an Enter of
the empty field dropped with a message is said; closing asks while a draft Claude Code had not taken is on its row.
Played on the hidden desktop, without NVDA, on 2026-11-29: the new `tests/scripts/axClaude/80`, the changed `64`,
`73` and `78`, and the recorded scripts of axClaude. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): scripts 78 and 80; whether "Claude's prompt row still shows a
   draft after your Enter: …", said at the interrupt, is heard whole and not cut by the interrupt's own speech;
   whether "Not sent: Claude's prompt row holds other text; the message is back in the message field. Your Enter in
   the empty field was not sent" reads as one sentence; whether the conversation's lines with the message's first
   words in quotation marks, and the stop's line with the message written out, read well; whether a draft of an
   offered line, said with the whole caution first, is still heard to its advice.
2. With Claude Code itself (the coordinating session's live runs): whether Claude Code 2.1.33x puts a message back on
   its row after an interrupt that came before the row was seen bare (then axClaude says it as left and leaves it);
   whether Escape on an idle row with a draft clears it; a tab typed into the prompt as Claude Code draws it.

## Owed: a message whose Enter went is never given back, a draft left on the row is said (the eighth review of 2026-11-28)

The eighth review of axClaude's message path, repaired on 2026-11-28 (`docs/axClaude/SPEC.md` D33, point 4, "Once its
Enter went, a message is Claude Code's"; FR-2.1; `docs/axKit/mcp.md` MC-9.3; `docs/axKit/SPEC.md` AX-11.12): once a
message's Enter went it is never given back or sent again; a draft still on Claude Code's prompt row three seconds
after the Enter is said once, with Claude Code's own line about it, and the conversation says Claude Code had not taken
it yet; a question after the Enter is simply shown; a message of two lines gets the second Enter again; the user's own
message is compared without its hidden characters; a row not drawn has its own words; the line of an offered command
written out unsent carries rule 11's caution whole. Played on the hidden desktop, without NVDA, on 2026-11-28: the new
`tests/scripts/axClaude/79`, the changed `73`, `75` and `78`, and the recorded scripts of axClaude and the AI tools.
Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): scripts 73, 75, 78 and 79; whether "Claude's prompt row still
   shows a draft after your Enter: Enter in the empty field sends it, the Send key menu can clear it" is heard whole
   and, said without cutting in, is not lost under other speech; whether the conversation's line "Claude Code had not
   taken this yet when axClaude last looked." reads well under the message's block; whether the longer caution in
   front of an offered line written out is read whole.
2. With Claude Code itself (the coordinating session's live runs): whether a permission dialog over a dropped-Enter
   draft hides the draft; whether Enter accepts an @ or / completion on the row; whether ConPTY and Claude Code keep
   ZWJ, FE0F and ZWSP on the row; the shell mode's `!` row; the 2.1.33x model picker and `/model` on the row; and
   that `/permissions` and `/tasks` open with nothing given back.

## Owed: a message given back only on positive evidence, every check one frame (the seventh review of 2026-11-27)

The seventh review of that day, repaired on 2026-11-28 (`docs/axClaude/SPEC.md` D33, point 4, "Given back only on
positive evidence"; FR-1.7, FR-2.1; `docs/axKit/mcp.md` MC-9.3; `docs/axKit/SPEC.md` AX-11.12): at the three seconds'
limit a message is given back only while Claude Code's prompt row still shows it, a row not drawn or holding other
text counting as taken; a question drawn while the row still showed the message gives it back; every check reads one
frame, and after /clear the prompt row keeps its dollar sign; a text with a hidden character gets no Enter it was not
seen with, and an offered command that holds one is refused; an offered line written out in the conversation stands
under the AI caution's words; closing asks while a message is on its way or back in the field. Played on the hidden
desktop, without NVDA, on 2026-11-28: the new `tests/scripts/axClaude/77` and `78`, the changed `73` and `75`, and
the recorded scripts app by app. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): script 77. Script 78 and the words of a question over a held
   message, and the caution's line, changed with the eighth review (the section above).
2. With Claude Code itself (the coordinating session's live runs, on Haiku in a temporary folder): its prompt row
   during and after /clear and /compact with axKit's hooks (drawn again bare, and a first message after /clear on the
   row that kept its dollar sign); its row during a `!` command; whether a `!` line loses a hidden character; whether
   a draft Claude Code holds stays on its row under a permission question and comes back after it.

## Owed: a message in flight until Claude Code takes it, nothing given back lost, a dialog ends the user's key (the sixth review of 2026-11-27)

The sixth review of that day, repaired on 2026-11-28 (`docs/axClaude/SPEC.md` D33, point 4, "A message is in flight
until Claude Code has taken it"; `docs/axKit/SPEC.md` AX-6.4; `docs/axKit/mcp.md` MC-7.9): a message is typed only
onto a bare prompt row and stays in flight until the row is bare again, the Enter sent once more meanwhile, and comes
back with everything behind it three seconds after its Enter; the row is emptied only of exactly the text given back;
a text given back that does not go into the field is written out in the conversation, a stop included; a Windows
dialog inside a key's command ends "opened by the user"; the prompt row is compared without blanks and hidden
characters, a paste's mark included. Played on the hidden desktop, without NVDA, on 2026-11-28: the new
`tests/scripts/axClaude/73`, `74`, `75` and `76`, the changed `64` and `71`, and the recorded scripts app by app.
Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): scripts 73 to 76; whether "Not sent: Claude's prompt row still
   showed the message; it is back in the message field; the one after it was not typed either" (the words since the
   seventh review) is heard whole, and whether the
   conversation's line naming an offered command's line is read whole.
2. With Claude Code itself (no live script was run; the coordinating session records these before the release): the
   shell mode's `!` draft row and a collapsed paste with a count of lines, neither in a recording; a message typed
   while Claude works, which Claude Code queues: that its row is bare again after the Enter, so that the message is
   taken and not given back three seconds later; a message long enough for Claude Code to take it for a paste, which
   the wrapped-answers recording shows as "[Pasted text #1]".
3. By the maintainer's hands: Save as in axDown on a file whose code page cannot hold a character, Enter in the Save
   dialog pressed twice: "Save as UTF-8?" holds its second; axFile's Add a program the same with the name field.

## Owed: one message in flight, a notice the user's own key opened, no mark on a sign (the fifth review of 2026-11-27)

The fifth review of that day (`docs/axKit/SPEC.md` AX-6.4, point 3 and "Nothing unseen in what is asked";
`docs/axClaude/SPEC.md` D33, point 4; `docs/axKit/mcp.md` MC-7.9, MC-9.3). A notice takes its keys at once only
when a key of the user's that can answer no notice opened it (Ctrl or Alt, a function key), so a confirmation
reached through a menu holds its second; a list left inside its hold holds again on the way back; a message's Enter
waits first in the queue with everything behind it, "Sent" from its check alone, and a message the row never shows
comes back into the field; a combining mark on anything but a letter is written out. Played on the hidden desktop,
without NVDA, on 2026-11-27: the new `tests/scripts/axClaude/70`, `71`, `72` and `axCalc/06`, and the whole of
`tests/scripts` with `-Record`. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude axCalc mcp`): those scripts; above all the short sound of an Enter
   held back at Clear the history? chosen from the menu, and that the question is read to its end first.
2. With Claude Code itself (no live script was run): a message of several lines and one long enough to wrap are
   found on the prompt row in Claude Code's draft form (no recording draws either; if one is not, "Not sent yet"
   comes three seconds after Enter and the message is back in the field); a second message sent at once goes after
   the first with its own "Sent"; an offered command's `!` line on the shell mode's row.
3. By the maintainer's ear and hands:
   - a confirmation he opens from a menu (Clear history, Delete, End process) waits its second before Enter takes,
     and the same reached by its own Ctrl or function key takes at once: whether the menu's second is felt too often;
   - an Explain or a help text opened with Enter waits its second before Escape closes it;
   - "Not sent yet" and "Not sent: the message is back in the message field" are heard without a sound: whether the
     kind NotSent wants one;
   - a notice that came by itself over a question he had not answered begins "Replaces:" and the question's title.

## Owed: every notice holds, nothing hidden in a command, a message's Enter on a positive check (the fourth review of 2026-11-27)

The fourth review of that day (`docs/axKit/SPEC.md` AX-6.4, points 3 and 4 and "Nothing unseen in what is asked";
`docs/axClaude/SPEC.md` D33, point 4; `docs/axKit/mcp.md` MC-7.9). Every notice holds its answering keys unless the
user's own command opened it at once (`Notice.ByUser`, the callers in `NoticeHoldTests`), and one an AI tool's run
opened holds whatever its code says; a list the user left for an explanation of their own takes its answer at once
when they come back; the message field holds its Enter after a notice that held; a command shows every joiner and
selector as its code; a message's Enter goes only when Claude Code's prompt row shows the message, and "Sent" comes
then. Played on the hidden desktop, without NVDA, on 2026-11-27: the new `tests/scripts/mcp/08-run-opens-a-question`
(axCalc's Clear history run by an AI tool), the changed `mcp/03`, `mcp/05`, `axClaude/40`, `59`, `68` and the
stream scripts' second after the folder's question, and the scripts of the apps named in the batch. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 mcp axClaude axCalc`): those scripts; above all the short sound of an Enter
   held back at a confirmation an AI tool's run opened, and that the question is read to its end first.
2. With Claude Code itself (no live script was run): that a typed message's "Sent" comes within a moment of Enter,
   that a long message of several screen rows and an offered command's `!` line are found on the prompt row (the
   shell mode's row is not yet in a recording; if it reads otherwise, "Not sent yet" is said three seconds after
   Enter, and Enter in the empty field sends it); that a message Claude Code's question cut off leaves no block in
   the conversation; a permission question about a file whose path wraps over the screen's width ("Edit file
   Button.cs, and more"); the titles "Edit file", "Read file", "Write file", as Claude Code writes them, which no
   recording holds yet.
3. By the maintainer's ear and hands:
   - a notice he opens himself (a help text, a confirmation of his own Delete) takes Enter at once, and one a job or a
     timer opened (an update, an error, AI help's answer, the installer's result) holds its second;
   - Escape at a form or a field he opened takes at once; at the report form an AI tool drafted, Ctrl+Enter waits;
   - after the explanation of an AI's request or an offered command, Enter on the list takes at once;
   - after a notice that held closes into the message field, Enter waits its second: whether that is felt too often
     (the folder's question of the stream, an error, the closing question);
   - an emoji in a command offered by an AI shows its parts as codes, and an emoji in an answer of Claude's stays an
     emoji; a word of Persian with its non-joiner reads as a word.

## Owed: the access layers after the review's third pass of 2026-11-27 (axGIT, axPass, axMCP, axTerminal)

What a read-only review found in the repairs of the second pass, repaired the same day: axGIT connects no
repository that is not trusted, fetches nothing by itself and lets Git LFS reach no server, reads an address only in
a strict form, reads a remote that is a folder before a push into it, pushes a branch by its full name, and checks
again after every command that changes the repository, failed or not; axPass forgets a database in one place and
takes a group for the Recycle Bin only when it alone gained what was removed; axMCP ends what a server started when
the server is removed or started again; axTerminal refuses a handed command whose program PowerShell would read as
its own. Each has its test in code, the class-closing test of axGIT among them (every program name, every command,
untrusted: nothing runs). Played on the hidden desktop, without NVDA, on 2026-11-27:
`tests/scripts/axGIT/08-settings-and-servers` (new: a repository that is not trusted is never connected and is
trusted from that notice, an address in no form axGIT reads, a push into a folder whose repository has a hook),
`axPass/06-delete-says-what-happened` (new at its end: a lock forgets the undo steps) and
`axMCP/05-what-ends-with-a-server` (new: a server removed takes what it had started with it). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axGIT axPass axMCP`): those checks; above all the notice "Fetch not
   started" with Show its settings, and that the trust notice it brings back is read whole.
2. By the maintainer's ear and judgement: whether refusing Fetch, Pull and Push in a repository that is not trusted
   (D1) is right for him, or too strict for a repository with one harmless setting of his own; whether refusing a
   push in a repository set up for Git LFS (D7) should rather send the files after asking about the LFS server; a
   failed command whose sentence now stands first in the trust notice (axGIT test plan section 8).
3. With git and real servers: a repository of his own with Git LFS (a switch leaves pointer files; `git lfs pull` in
   a terminal fetches them; Ctrl+P is refused); an https remote with a user in its address (`user@host`), which is
   read; an address of his own with a token in it, which is read when the token is letters, digits, dot, hyphen,
   underscore or tilde alone; a remote on a port of its own, said in the reminder.
4. axGIT on a folder whose `.git` file or include lies on a share: "Not opened", at once, with no wait on the
   network.
5. axPass, which no script can time or reach: Session, New database from an unlocked window, then Ctrl+Z: "Nothing
   to undo"; Unlock pressed twice while KeePassXC's tool is slow: no "Not unlocked" notice, and the database opens.
6. axTerminal with a command handed over whose program is `sc`, `curl` or `where`: no line, and the reason says to
   write `sc.exe`.

## Owed: the hold from when the focus arrives, and what the third review of 2026-11-27 found in axClaude and the question area

The third review of that day (`docs/axKit/SPEC.md` AX-6.4, rules 4 and 5, "The hold counts again from when the focus
arrives" and "The hold is asked where an answer is taken"; `docs/axClaude/SPEC.md` D33, "What the third review of
2026-11-27 closed"). Played on the hidden desktop, without NVDA, on 2026-11-27: the new
`66-question-while-reading`, `67-question-under-a-notice`, `68-message-kept-when-claude-asks` and
`69-command-changed-under-a-question` and the changed
`61-screen-same-question` and `65-typed-answer-waits-for-the-question`, whose new checks fail on a build of the
commit before, and the scripts of axClaude, the AI tools, axMCP, axTerminal, axDown, axTask, axFile and axGIT that
need no live program. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): those scripts, and what is heard when Enter is pressed as NVDA
   starts on a question that was reached from the conversation: the short sound of the key that was held back, the
   question read to its end, and "Sent" only for the next press.
2. With Claude Code itself, none of it run after this change (the builder runs no live script):
   - every live script that presses Enter on a question it reached from the conversation or after a notice closed, or
     in the message field right after a question closed: each waits a second more now;
   - that the Enter of a typed message or slash command is never dropped: each queued write now asks whether Claude
     Code has begun to ask something since the message was queued, read off the screen; if typing a command ever
     draws something the window reads as a question or a screen before its Enter goes, the command is not sent and
     "Not sent: Claude asks something, and its question opens in a moment" is said. The recordings show none;
   - that a question standing in a real session never changes the rows between its title and its answers by itself:
     it is told from the one that replaced it by those rows now, and would be asked again (`StandingQuestionTests`
     holds it over every recording);
   - a long answer in the user's own words typed to Claude Code's row for them: that no frame while it is typed
     reads as another question or as none for 400 ms, which would stop the typing with "Not sent".
3. By the maintainer's ear and hands:
   - whether the second after arriving on a question by his own Ctrl+Tab or F6 is felt (accepted by the coordinating
     session: the arrows move at once, the answering keys wait and are heard);
   - the message field's second after a question has closed: whether an Enter typed quickly after an answer is held
     back too often, and whether the sound says enough;
   - axTerminal and axCalc: holding Enter down in the field sends once (a prompt that wants several Enters takes a
     press for each);
   - Ctrl+P at a question: "Answer Claude first; the permission mode stays as it is while it asks"; the same start
     for Actions, Send key and Send queued messages now;
   - ", and more" no longer stands after a command the label shows whole, and a file in a folder with a space in
     its name is named whole;
   - an emoji in an answer stays an emoji, and a no-break space in a command's label reads as its code;
   - a key held down in a notice, Shift+Enter, Shift+Escape and a button's letter with Alt in a notice's first
     second: by hand, since no script holds a key or presses a notice's key with Shift (played on the panel itself
     with the messages Windows sends, `OverlayPanelHoldTests`);
   - coming back to the window from another program while a notice or a question that arrived by itself waits: its
     keys wait a second from the return (no script leaves the window).

## Owed: the hold on a question's keys, and what the second review of 2026-11-27 found in axClaude

The second review of axClaude's repair of that day (`docs/axKit/SPEC.md` AX-6.4, "A question that arrives by itself
holds its answering keys"; `docs/axClaude/SPEC.md` D33, "Every control the area shows holds its answering keys for a
moment" and "nothing typed answers a question not yet put to the user"). Played on the hidden desktop, without NVDA,
on 2026-11-27: every axClaude script that runs on the stand-in of Claude Code, among them the changed
`61-screen-same-question`, `62-stream-answer-bound` and `64-interrupted-message-stays` and the new
`65-typed-answer-waits-for-the-question`, whose new checks fail on the code before. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): those scripts, and what is heard when Enter is pressed twice at
   the first of two questions: "Sent: 1, Yes" once, then "Question", the short sound of the Enter that was held
   back, and the second question, and nothing sent for it until Enter is pressed again a moment later.
2. With Claude Code itself, none of it run after this change (the builder runs no live script): `12-questions`
   (Escape from the words for Other and back), `18-offered-command` (the concern's field and back) and
   `53-permissions-search` (each step of the search), which got a wait of a second by reading alone where a script
   pressed Enter or Escape at once on a list or a field that had just come after its own key; and every other live
   script, which the hold may meet in the same way, or where it answers a notice it opened within a second of a
   notice that came by itself (a notice still takes over what is left of the hold before it;
   `tests/scripts/axMCP/02-your-servers-errors-prompts.txt` met that and got a wait).
3. By the maintainer's ear and hands:
   - **the sound of a held key**: a fresh Enter, Escape, Space or typed answer that a question's list or field, or a
     notice that came by itself, holds back now makes the sound of a refusal (`EventKind.Refused`, the edge sound,
     no words), at each press; the kind and its sound are the ones there were, but this moment was given them
     without his ear: whether it stays, and whether it is one sound too many while NVDA reads the question;
   - a key held down: Enter kept down at the first of two questions answers the first and nothing after it, however
     long it stays down, and makes no sound; by hand, since no script can hold a key (the rule is tested on the
     control, `ControlAreaHoldTests`; a notice's part of it, `OverlayPanel.ProcessCmdKey`, is read off the source
     alone and was never played);
   - whether a second after a list appears is felt in Claude Code's own screens (`/config`, `/permissions`), where
     until this change the next list took Enter at once; the arrows move at once;
   - whether ", and more" on nearly every command's question of the screen (any row beside the command's and the
     closing question's sets it, and Claude Code prints its description there) still tells anything;
   - whether "Not sent: Claude asks something, and its question opens in a moment" is clear when it comes from the
     message field, and whether it is cut off by the question's own "Question" 400 ms later.
4. With a second window and an AI tool: `axkit_open` of an app while the window that is asked is busy for more than
   ten seconds (a long read): the app opens once, or the tool is told that it is not known; no script reaches a busy
   window.

## Owed: the access layers after the review's second pass of 2026-11-27 (axGIT, axPass, axMCP)

What a read-only review found in the repairs of the section below, repaired the same day: axGIT passes over only
the settings it knows to be harmless and makes its check again after every command, and its fetch, pull and push
name their remote; axPass waits for KeePassXC's tool in one way and knows the Recycle Bin by what it saw alone;
axMCP ends only a server that did not end by itself with what it started. Each repair has its test in code, the
experiments of the review among them as tests against git itself. Played on the hidden desktop, without NVDA, on
2026-11-27: `tests/scripts/axGIT/08-settings-and-servers` (new: a setting axGIT does not know, the same setting
asked about once, a hook that appears while the window is open, a push without a branch and a fetch from an
address in place of a remote not started, an everyday clone without the notice) with `07-own-programs` (the
sentence of a trust that no longer holds), `axPass/06-delete-says-what-happened` (new at its end: after a lock and
a new unlock Delete in a group asks again) and `axMCP/05-what-ends-with-a-server` (new: a program a server
started outlives a server that ended by itself). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axGIT axPass axMCP`): those checks; above all the notice "This repository
   has settings axGIT does not know" with its text, which is long, the notices "Fetch not started" and "Push not
   started", and that the trust notice which comes at an F5 is read whole (the "Refreshed" after it is left out
   for that).
2. By the maintainer's ear and judgement: whether the trust notice is too long to listen to now (it says what is
   off meanwhile: hooks, credential helpers, and with a setting that is not known the filters); whether the first
   Delete in a group after every unlock of axPass should ask (it does: axPass no longer takes the group called
   Recycle Bin for the bin by its name); how axGIT feels with the check made again after every command (four
   more git runs, at once, before the lists are read, and more in a repository with repositories inside;
   "Working: checking…" on the status bar).
3. With git and a real server: in a repository that is not trusted, a fetch from a server that needs a sign-in
   fails in git's own words, since no credential helper runs, and works once the repository is trusted; a fetch
   and a push in an ordinary repository of the maintainer's own go to the same server as before (the remote is on
   the command line now); a repository that uses Git LFS and is not trusted, with a setting axGIT does not know,
   shows its LFS files as changed, as the notice says; a repository of his own with a setting outside the table
   is asked about once (which setting it was is worth a line to the assistant: it may belong in the table).
4. axGIT with a proxy the repository itself names (`git config http.proxy …` in a trusted repository): the
   reminder asks about the proxy's server, and the line is "Connecting through the proxy …".
5. axPass, which no script can time: the master password of one database typed, then Ctrl+O and another database
   chosen while "Unlocking" is still being answered: the second database's unlock notice stays, and the first
   database is not opened; Windows+L pressed right after Enter on the master password: on return the database is
   locked, with "Not unlocked: the window was locked while KeePassXC's tool was answering" in the unlock notice.
6. axMCP with a real server that opens a browser for a sign-in (or any server that starts a program and ends when
   told): Stop leaves the browser open; closing the axMCP window ends what the server left.
7. axTerminal with a command handed over that holds a double quote, or a folder's path with a space and a
   backslash at its end: no line is put into the field, and the reason is said; with PowerShell 7 installed, the
   test `PowerShell_7_hands_each_element_of_the_line_to_the_program_whole` runs (it is skipped, and said so, on a
   computer without pwsh.exe, as on the development computer).

## Owed: the access layers after the review of 2026-11-27 (axGIT, axPass, axProcess, axMCP, axTerminal)

The review of the access layers before the release: what a program under an access layer is told and what is taken
from it. Each repair has its test in code. Played on the hidden desktop, without NVDA, on 2026-11-27: the new
checks of `tests/scripts/axGIT/07-own-programs` (a program in the work tree's own settings file, and one in a
repository inside), `axPass/06-delete-says-what-happened` (the question while the Recycle Bin is not known, one
selected entry, an entry beside another of its name, Ctrl+Z that moves nothing back by a name two have) with the
first deletes of `01` and `04`, `axProcess/06-select-several` and `axMCP/02-your-servers-errors-prompts` (Delete
with one row selected and the arrow keys moved on), `axTerminal/14-screen-view` (Recent commands, Send without
recording and Copy this line while a program holds the screen) and `axTerminal/15-handed-command-other-shell` (a
handed command written again when the shell is switched). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axGIT axPass axProcess axMCP axTerminal`): those checks, and above all the
   new question of axPass, "Delete <name>?", with its text, and the sentence "Written again for Command Prompt. A
   command is in the command field, not sent. …" after a switch of the shell, which follows the shell's own
   announcement.
2. By the maintainer's ear: whether axPass's question while the Recycle Bin is not known, and the sentence for an
   entry that arrives beside another of its name ("… Ctrl+Z cannot bring it back: another entry there is called
   …"), are the right length to listen to; and whether the first delete in a new database should ask at all (it
   asks once in a database's life, since the tool does not say which group the bin will be).
3. With KeePassXC itself, in its own window: a database whose Recycle Bin is turned off (Delete asks, then says
   "Deleted <name> for good: it went to no Recycle Bin"), and one made by a KeePassXC in another language, whose
   bin has another name (the first delete asks; then "Moved <name> to the Recycle Bin, the group <its name>").
   KeePassXC's tool can make neither, so no script reaches them.
4. axPass and the clipboard, which the hidden desktop shares with the user and so does not check: Ctrl+C on an
   entry and Ctrl+L at once after it leave nothing on the clipboard; Generate pressed and the window locked at
   once leaves the unlock field empty.
5. With git and a real server: a push to a remote whose push address is on another server than its fetch address
   asks for that server (the tests ask git itself, with addresses that reach nothing); a fetch and a pull in a
   repository with a submodule do not reach the submodule's server; a commit signed through an agent that keeps
   git's output open ends as "Committed" at the timeout, and a status read that way is said as a failure.
6. axMCP with a real server (`npx` of a server that ignores its closed input, or one that is slow to answer): Stop
   says "Stopped" at once and the window takes keys during the two seconds; closing the window leaves no process
   of the server behind (Task Manager, or axProcess); Enter on a resource while a tool's call runs says "A call is
   running; it is given 60 seconds" (the scripts' stand-in answers at once, so no script reaches it); a server of a
   project's `.mcp.json` whose command is `.\server.cmd` starts the file of the project's folder.
7. axProcess, by hand, since a script never selects anything it did not start: Context, End process tree on the
   program that started axProcess (the terminal it was started from) says "<name> started this window, …" and
   ends nothing; two files of one name in the Startup folder (`sync.lnk`, `sync.bat`) read with their extensions.
8. axTerminal, in reading the screen of a program that redraws by itself (a clock, `top` in a shell that has it):
   a selection made with Shift and the arrow keys is still there after the redraw, and Shift with an arrow goes on
   from its end.

## Owed: the apps' data paths after the review of 2026-11-27 (axFile, the editors, axTask, axTemplate)

The review of the apps' data paths before the release: what is deleted, written over or lost without a word. Each
repair has its test in code; played on the hidden desktop, without NVDA, on 2026-11-27: the new checks of
`tests/scripts/axDown/03-files` (a file made by another program since the path was opened; "Save as UTF-8?"),
`axFile/03-operations` (a zip changed since is not removed by Undo), `axFile/07-move-to-folder` ("Already in this
folder"), `axTask/05-projects` (a project folder's detail line), `axTask/17-list-without-configuration` (an item
titled "list", a title that starts with a full stop) and `axTemplate/02-several-and-not-a-template` (a file that is
no text). Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axDown`, `axFile`, `axTask`, `axTemplate`): those checks, and that the
   two new questions read whole: "Save as UTF-8?" with the character and its line, and "Delete notes for good?".
2. On a drive without a Recycle Bin, which no script has (a USB stick; a mapped network drive; a share): Delete
   asks "Delete <name> for good? This drive has no Recycle Bin: …" with Cancel first, says "Deleted <name> for
   good", and Ctrl+Z then says "Nothing to undo" or takes the operation before; a paste there and Ctrl+Z asks
   "Delete <name> for good?" before removing the copy. With a mapped drive whose server is away: axFile starts at
   once, Navigation, Drives opens at once and lists it as "Network Drive (Z:)".
3. With the folder of lists on a share or a mapped drive (Documents kept on a server): axTask's items read through
   their list's configuration and can be changed.
4. axTemplate's launcher, which pastes into another window (`tests/nvda-scripts/axTemplate-put-in.txt`, the NVDA
   pass): a template with `{caret}` put into a text that holds the words `{caret}` already leaves those words
   alone; a one-line template whose `{selection}` holds several lines goes into a terminal on one line; an emoji
   after the caret's place in a terminal leaves the caret where the mark was.
5. axTask's actions for an AI tool: a move or an open action run twice through `axkit_window_run` acts at the
   second run and is asked about again at the user's own next press (nothing accepted).
6. An editor's offered list (axJSON's offers, AJ-5) when the text changed under it says "The text changed: nothing
   put in": no script changes the text while the list is open.

## Owed: axClaude after the review of 2026-11-27, a question never answered unheard

The review of axClaude's two sources before the release (`docs/axClaude/SPEC.md` D33, "A question answered, and the
next that reads the same"; `docs/axClaude/stream-mode.md` SM-7.3, SM-7.4). Played on the hidden desktop, without
NVDA, on 2026-11-27: the stand-in scripts `61-screen-same-question`, `62-stream-answer-bound`, `63-ai-request-waits`
and `64-interrupted-message-stays`, each of which fails on the code before the repair. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): those four scripts, and that the second of two questions that
   read the same is heard as "Question" and then the question with the second file, nothing of the first left.
2. With Claude Code itself: two files written in one reply in `--permission-mode default`, to see that Claude Code
   draws the second question as the stand-in does (a frame between the two, or the second file's lines in place of
   the first's); the live scripts were not run after the repair, among them `53-permissions-search` (a search typed
   out is no longer shown again half typed), `12-questions`, `05-modes`, `08-lifecycle`, `18` and `19` (offers), `52`.
3. By the maintainer's ear: whether ", and more" after a command's first words is the right length on every answer,
   and whether "Not sent: Claude asks something, and its question opens in a moment" is clear when it comes from a list.

## Owed: axClaude over the stream, what a tool printed, choosing a conversation, plan approval (2026-11-26)

Round 2 of the stream's must-build list (`docs/axClaude/stream-mode.md` SM-4.11, SM-8.5, SM-7.7).
Heard with NVDA on 2026-11-26 (94e87522): `57-stream-tool-output`, `58-stream-resume-choice` and `59-stream-plan`
passed with every expected announcement spoken, among the 19 stream scripts (56 goals). Still owed:

1. By the maintainer's ear: whether a long plan is too long to hear as the list's name.
2. With Claude Code itself: a plan approved with auto mode in a real conversation (the stand-in plays the manual
   approval only), and the list of conversations in a folder with many long sessions.

## Owed: Other in Claude's question, the answer you are on kept, your own words (2026-11-26)

The maintainer's report of 2026-11-26: he chose Other in a question of two answers and heard the first answer named,
and Claude received it. Repaired the same day (`docs/axClaude/SPEC.md` D33, Answers): a question the window shows
anew while the user has not answered keeps the answer he is on, and an answer typed out a keystroke at a time counts
as his doing until its last key has gone (no "Question closed" after his own words). Passing the stand-in window
script `tests/scripts/axClaude/54-own-words.txt` on the runner's desktop, which failed on the morning's build at the
list put back on the first answer. Heard with NVDA on 2026-11-26 (c0b2f2c2): `tests/nvda-scripts/axClaude-own-words.txt`
passed, "Other" spoken at the arrows and after the redraw, "Sent: 3, Other. Your words next", the field by its name,
the words as sent, the first answer never named; the live script 12 passed on a fresh build. Still owed: whether
Claude Code 2.1.332 really draws a question anew while it waits (the redraw the stand-in plays is the one window path
found from Other to the first answer, not yet seen in a recording).

## Owed: axClaude's questions said once, typing in a question's list, a permission question's core (2026-11-26)

Built on the maintainer's asks of 2026-11-26 (`docs/axClaude/SPEC.md` FR-7.4b and D33, Answers) and passing the unit
tests and the stand-in window scripts 35, 40 to 44 and 50 on the runner's desktop. Heard with NVDA on 2026-11-26 in
the full pass (27581744) and the stream pass (94e87522): the scripts of section 12 and of the stream passed with NVDA
speaking "Question" and the focus's reading; the live scripts 12, 48 and 49 passed on a fresh build, the key alone
sent. Still owed, by the maintainer's ear: whether the core makes a permission question's answers too long to move
through, whether the screen's kind ("Create file", "Bash command") reads well beside the stream's tool name, and
whether a reply still being read is cut off by "Question" as before. The live script `two-questions` passed the same
day on the hidden desktop.

## Owed: axTerminal's screen view of a full-screen program, by ear (built 2026-11-25)

Built on the maintainer's decisions of 2026-11-25 (docs/axTerminal/SPEC.md AT-9.9) and passing its unit tests and
the window script `tests/scripts/axTerminal/14-screen-view.txt` on the runner's desktop, where nothing is spoken;
owed a pass with NVDA listening, `docs/axTerminal/nvda-test-plan.md` section 5, with Windows' `edit`:

1. The opening: the text's sound and "Screen of edit" with NVDA's words for a read-only text and the cursor's line, after "Sent", and nothing
   of the menu bar or the scroll bar by itself; how NVDA reads the box characters ("vertical line") on each line,
   kept as drawn by the maintainer's decision, and whether that is bearable in a line read often.
2. Down and Up in keys to edit: NVDA reads the line edit's cursor lands on, not the one it left. The caret follows
   the cursor at the frame's end (the cursor shown again, or 100 ms of quiet); whether NVDA's wait after a caret key
   is long enough for that is heard only with NVDA.
3. A menu's entry and a dialog's button: "New File, Ctrl+N" and "[Save]" heard once, after NVDA's own reading of the
   caret's line and not cut by it, or cutting it (they are not interrupting); whether "[Save]" reads well with its
   brackets.
4. Ctrl+Space: "Reading the screen" and "Keys to edit" heard each time, and F8 saying the same; the menu bar on Alt
   alone, F1's section, and the way back to the field with "Done" after edit ends.
5. What the first build left (AT-9.10, the same evening): in reading the screen, Alt+1 heard as "Screen of edit. The
   terminal and the command field come back when edit leaves the whole screen" and not cut by NVDA; Ctrl+F's notice
   and its match on the page heard as NVDA reads a selection, and the view's reading after the notice closes; edit's
   first key taken at once now that its colour questions are answered, and edit's colours from those answers
   (black, light text) leaving its menu's entry and its dialog's button said as before; a program that ends on the
   whole screen (`[Console]::Write([char]27 + '[?1049h')` in PowerShell): the view opens for the switch and the
   field comes back at the prompt with "Done"; whether that flicker of focus is heard, and how.

## Owed: what the closed items of 2026-11-25 left for the ear (the backlog cleared at the maintainer's word)

Each was built and passed its scripts; its item was closed so that the priorities list holds only work to finish,
and what it still waits on is here, by ear with NVDA:

1. A window that says something as it opens (axMedia with a file it cannot play as its first; axClaude's Ready):
   the words are heard after NVDA's reading of the window and its focus, not cut off (AX-7.1, the hold of
   2026-11-25; item "of two announcements some tens of milliseconds apart").
2. axHelp asked what a sound means, how to do a task in two apps, and what an app can do: the answer comes from the
   pages it carries (items "every document that says what axKit does" and "workflows as one source").
3. axClaude in daily use: a long streaming reply read with NVDA+A from the top; a feedback survey of Claude Code's as
   a question; in an offered command the copy answer, the concern to its end and the breakdown section; a real
   /login, its last screen as a list; whether the reading place ever jumps (the time and the line count); speech
   order at a turn's end and on the way back from being put away (items "the things only the user's ear can check"
   and "speech order breaks").
4. The forms (the item "the new forms by ear"): the field first, then the explanation, as a form opens; whether the
   explanation at every opening is too much for axTask's Action keys and axTerminal's Add a shell; Enter in a
   one-line field with later fields empty; Action keys refilling the fields as the key list moves; whether axPass's
   new entry password should be a form.
5. At a sign-in: axStart, started hidden, leaves the focus where Windows put it, and the first key reaches that
   window (AS-3.4; the item "axStart: whether it takes the focus").
6. A live check of the blocked report (RP-6.4): the maintainer's own install id (Help, Your reports, or the notice's
   Copy install id) put on `KyleKeane/AxKit-blocklist`'s list, a day after the last read or with the reports
   settings' read time cleared, F4 and send: "Report not sent", the install id, Copy install id and Open the block
   list page heard; then the id taken off the list. The sender's side is held by `ReportSenderTests`; no window
   script can reach it, since a build made for the scripts carries no sending token (item "a private repository
   and reports encrypted").
8. Every app's F1 text after its trim (2026-11-25, WF-D-25 built): F1 in each window, the text read through, what a
   key does in context still there, the line "How to do a task" under F1's, the generated "Every key of this window"
   after it; nothing a user needs gone.
7. axTemplate in the maintainer's own use: a template put in from the launcher in Word, a browser and a terminal,
   where the caret was (docs/axTemplate/SPEC.md; the item "axTemplate: templates as an app of their own", closed
   2026-11-25 when the template in a form's field passed with NVDA).

## Owed: the maintainer's choices of 2026-11-24, by ear

Built and passing on the runner's desktop, which plays no sound:

1. axStart's hotkey three times, Escape between: the entering sound with every showing, not only the first; the
   same in axClip and axHelp.
2. axTask, an item's form, a field changed, Ctrl+Enter: "Saved", then the item where the focus lands, read once
   with what changed.

## Owed: the Store's copy after its install and after its update (2026-11-24, bundle AX-13.4a, AX-13.4c and AX-3.1; `KyleKeane/AxKit-reports issues 11, 13 and 15`)

Built from the reports and by reasoning; the Store's install cannot be made on the runner's desktop. On a computer
where axKit was never installed, after installing it from the Store, by ear with NVDA:

1. Open axStart from the Start menu: NVDA reads its list at once, the first time.
2. Ctrl+Shift+Comma brings up axClip and Ctrl+Shift+Slash axHelp, with no other app opened first.
3. After the Store installs the next release: Check for updates says the version and does not say GitHub could not
   be reached; axStart's hotkey works without opening another app first.

## Owed: the state from the event core, 2026-11-17 (`docs/axClaude/events-and-grounding.md` EG-6.1 to EG-6.4, WP-A16)

Built and passing: every test, the stand-in script 34, and all 36 scripts of axClaude against Claude Code 2.1.326 on
the runner's desktop. Whether Claude works now comes from the marks Claude Code writes at a turn's start and end,
no longer from the spinner on the screen. None of it is heard in the user's own use yet.

By the user's ear, in axClaude over a day of ordinary use:

1. F8, or the status bar, while Claude works through several tool calls: it says working for the whole turn, and no
   longer goes ready and back in the middle (the old state did so 167 times in 59 turns of 2026-11-16).
2. The working music, when it is on: it plays for the whole turn without stopping between tool calls.
3. A message sent while Claude works: "Queued", as before. A message sent in the first moment after an interrupt
   (Shift+Escape), within about half a second: also "Queued" now, and it goes after the interrupted reply's last rows.
   Whether that word is right there, or "Sent" would serve better.
4. Options, Developer, Say the event sources: "Core: in charge of state and Done".

Done from the event core, the same day (EG-5.6, EG-6.5, WP-A17), built and passing the same checks, script 35 and
the 37 scripts of axClaude against Claude Code 2.1.326. By the user's ear, in the same day of use:

5. "Done" and its chime come after the last words of the reply, never before them or in the middle of a reply
   (the old rule said Done early in 23 of 59 turns of 2026-11-16).
6. After an interrupt (Shift+Escape) there is no "Done".
7. A question of Claude's at a bell is heard as the question, and "Done" comes when the answer has ended the turn.
8. A feedback survey at a turn's end: "Done" used to come before it by rule; now it comes at the core's moment,
   usually before. Whether the order is still right when one shows.
9. axHelp's conversation put away and brought back after a turn ended meanwhile: one "Done" on the way back.

A turn Claude Code begins by itself, the same day (`docs/axClaude/SPEC.md` FR-7.3b, EG-4.6), built and passing every
test and, on the runner's desktop, the stand-in script 36 with scripts 34 and 35 beside it, each alone; axClaude's
whole folder of scripts was not run for it. By the user's ear, in the same use:

10. The line "Claude goes on by itself" when work in the background wakes Claude (a shell or an agent ends and
    Claude Code starts a turn nobody sent): whether the words are right, whether it comes at the right moment (after
    the music starts, before the reply) and never in a turn he sent himself, and whether its switch under Options,
    Announcements is where he would look for it.

With NVDA, in a pass: `nvda-test-plan.md` section 25, steps 4, 5 and 6. Heard in the pass of 2026-11-18
(`axClaude/34`, `35` and `36`, `main` 4830f1f0); what is left above is for the user's ear.

## Owed: the keys and sounds of 2026-11-16 (Alt+1 to 3, Ctrl+Period, Ctrl+Slash, navigation mode's three sounds; `docs/axKit/SPEC.md` AX-8.13 to AX-8.15)

Built and passing on the runner's desktop, which posts a key's message and plays no sound, so none of this is heard
or pressed for real yet.

On the real keyboard, by the user:

1. Alt+1, Alt+2 and Alt+3 in axClaude, axTerminal, axGIT and axProcess: the place or view changes, no menu opens,
   nothing beeps, and the menu bar stays closed when Alt is let go. Ctrl+1 to 3 still do the same.
2. Ctrl+Period in a list (axFile, axTask), in an editor's text (axDown) and in a notice's field: the Context menu
   opens once both keys are up, as with Shift+F10.
3. Ctrl+Slash in any window: the question of "Ask about this window" opens, as with Shift+F1.

By the user's ear, in axDown's navigation mode:

4. A letter that jumps (H with a next heading): the high glassy tick, then the move and the words. Chosen by ear on
   2026-11-16 from a script; owed in the app itself: that it is over before NVDA speaks, and that landing on a
   heading the heading sound follows at once and cuts it.
5. A letter with nothing of its kind (H on the last heading): the low buzz, then "No next heading". Chosen by ear
   the same day; owed in the app.
6. A plain key with no command (a letter that is no jump, Space, a digit): the wooden bonk. Chosen by ear the same
   day; owed in the app. Enter, Backspace and Delete keep the edge sound.
7. In axClaude, with Options, When Claude is done, Louder alert when the window is in the background switched on:
   go to another program and have Claude offer a command (ask it to offer one through axKit). The alarm of five
   falling swoops plays and the taskbar button flashes; before 2026-11-16 nothing was heard. The rule is tested in
   code (`AreaChimeTests`); a window behind another cannot be made on the runner's desktop.
With NVDA, in a pass:

7. The sentences that name the new keys: "Changes view first: Alt+1" and its siblings in axGIT and axProcess; the
   key test's "Alt+2: Conversation", "Ctrl+Period: The Context menu, as Shift+F10" and "Ctrl+Slash: Ask Claude about
   this window, as Shift+F1"; the menus' shortcut read as "Alt+1."; the F1 texts' new lines. Heard in the pass of
   2026-11-18 as far as the scripts expect them: "Changes view first: Alt+1" (`axGIT/01`) and the three sentences
   of the key test (`axClaude/23`, `axTask/09`). A menu's shortcut as NVDA reads it and the F1 texts' new lines are
   in no script, and stay for the ear.
8. axHelp's row "Ask about this window" in the command inventory lacks its further key Ctrl+Slash until a pass
   writes it: its only scripts start the real Claude Code. Written on 2026-11-18 by
   `.\nvda-pass.ps1 axHelp -Only '01-start.txt' -Inventory write`, the way for it from now on.

## Owed: a menu's refusal in navigation mode and the last full stop of joined words (2026-11-16, `docs/axKit/SPEC.md` AX-8.13 and AX-7.3)

Two changes that are heard, made with the repair of what axDown answered an AI tool differently than a key; the
scripts of axDown, axJSON, axPreview, axTerminal, axTask and the AI tools pass on the runner's desktop. With NVDA:

1. In axDown, in navigation mode, choose Edit, Undo from the menu: the edge sound, then "Navigation mode: press
   Ctrl+Space to edit". Before, the words came without the sound. The words were heard in the pass of 2026-11-18
   (`axDown/16`); the script does not ask for the sound, which stays for the ear.
2. Any announcement that joins several pieces, such as the words after an AI tool ran a command: the last piece keeps
   its full stop, so the sentence ends as it does when said alone. Listen for a changed pause at the end.

## Owed: the AI tools run a window's command (the branch `push2/mcp-run`, 2026-11-11, `docs/axKit/mcp.md` MC-7)

New steps, none heard yet; `tests/scripts/mcp/02-run-commands.txt` and `03-run-asks-first.txt` drive them on the
runner's desktop and pass. With NVDA, in axDown and axFile:

1. axKit menu (Alt+A), AI tools (I): "Let AI tools run commands" (U) read with its checked state; Enter on it says "AI
   tools may run commands: each is said as it runs, and one that acts outside its window asks you first", and again
   "AI tools may no longer run commands".
2. With it off, a run is refused and the window says nothing.
3. A run of Word wrap in axDown: "axAutomate ran Word wrap. Word wrap off" as one announcement, nothing cut off; a run
   of Heading in Navigate, Next: "axAutomate ran Heading. Second heading, heading level 2".
4. A run of Find...: the Find notice opens with the focus in "Text to find", then "axAutomate ran Find"; a run while it
   shows is refused, and the window says nothing more.
5. In axFile, a run of New folder (marked act): the notice "axAutomate asks to run New folder" with its chime, the text
   read, Enter at once does nothing for a moment; Tab to Run, Enter: "axAutomate ran New folder" with the folder's
   name field focused; asked again, Escape says "New folder not run", and a third run within the minute asks nothing.
6. A real Claude Code session, paired, asked to run a command of an axDown window: "Claude ran ..." heard (the user's,
   by ear: the runner cannot be Claude Code).
7. (After the review of 2026-11-11.) In axFile with a file selected, a run of Open asks first ("axAutomate asks to run
   Open"); Escape says "Open not run" and nothing opens. With the window in front, typing in it and a run within 3
   seconds: refused, nothing moves. A run in an axDown window behind another: the notice chime and the taskbar flash,
   no speech. Turning AI tools off says "... and Let AI tools run commands is off too", and on again the switch reads
   not checked; Forget AI tools says the switch is off.
8. (After the second review of 2026-11-11.) In axFile on notes.md, a run of Open: the question's text reads "axAutomate
   asks to run Open (Operations) on notes.md in files in this window"; with two files selected it names both. In axProcess,
   a run of Copy line asks first. Turning AI tools on with Let AI tools run commands already on: the notice says it is
   on; with it off, that it is off. Three runs within 5 seconds in an axDown window behind another: one chime and
   one flash, not three.

## Owed: the twelve decided changes (the branch `improvements`, 2026-11-09; the inventory of that day is in the git history)

The branch's twelve commits each change something heard, and none has been heard yet. Once, with NVDA: axFile's New
folder with `a?b` as the name (the notice stays, the reason spoken; `tests/scripts/axFile/03-operations.txt` 3.1 has
it); Show current folder in on a folder deleted meanwhile ("Folder missing", nothing starts) and an editor's Show
current file in on a file gone ("File missing"); F1 in axCalc, axClip, axProcess, axTask and axPass (the Notices
section at the end, two lines) and in axClaude (after Claude Code itself); Ctrl+O then Escape in axDown and Ctrl+O in
axGIT (the focus back where it was); axTask and axPass Ctrl+Tab, Ctrl+Shift+Tab and F6 between the panes
(`tests/scripts/axTask/01-navigate-and-fields.txt` 1.5 presses them); axTerminal's Command Prompt (`.\name` for a
program in the current folder); axTerminal's closing question after an update (Keep running: "Update installed. It
starts with the next axTerminal"); axTask Ctrl+N in a GitHub list (the item starts as unlabelled and open); axPreview
on a zip of more than 1,000 entries ("and N more" as the last line, "Shown: the first 1,000 entries" in the details).
The one search for Claude Code and cmd's source change nothing heard.

## Owed: the reports, what the scripts leave (2026-11-08, `docs/axKit/reports.md`)

The pass of 2026-11-08 below covered the two scripts. Still to hear: a report sent from a standalone app (axDown's F4),
"Your reports" opening axTask on the list, the cannot-send notice of a build without the token with its Copy report and
Open GitHub's form, and the GitHub actions of axTask with the user's own token (Make it a bug, Close, Comment, Block).

## Owed: axClaude, `/clear` empties the window (2026-11-07, `docs/axClaude/SPEC.md` FR-8.8)

Section 2 step 9 of `docs/axClaude/nvda-test-plan.md`, new with the change: "Sent" then "Conversation cleared" spoken, the
one System line left, the session name gone from the status bar, the next block "# Input 1" with no blank line above
it. Built against the `clear` fixture (Claude Code 2.1.319); to be run through `nvda-pass.ps1 axclaude` once a script
for it exists, and heard by the user in a real session. The same day, section 12 step 4b: one question under
2.1.319's `Question: Colour` header, named by the question alone and not by the reply's last line (the `one-question`
fixture); the user heard the fault in a real session, the fix is to be heard the same way.

## Owed: access layers and consent (the branch `licence`, 2026-10-29, `docs/axKit/SPEC.md` AX-11)

Scripted since 2026-10-31 and heard through `nvda-pass.ps1` (`docs/axKit/automation.md` section 3; passed 2026-11-01,
the entry below): the access layers'
names in every list (the axKit menu and Show in steps of the apps' scripts); the reminders of axClaude
(`axclaude/15-consent.txt`), axTerminal (`axterminal/07-consent.txt`: the first shell's, then Command Prompt's from a
new session, each shell its own consent), axGIT (`axgit/06-consent.txt`, with About,
Licence ending in what was agreed to) and axPass (`axpass/02-consent.txt`), each with the title, Tab to the box, Enter
before checking saying "Check the box first", Space checking, Enter connecting, and the second start asking nothing;
and the AI tools' pairing notice with its box (`mcp/01-read-and-pair.txt`).

Still by ear, before the branch merges:

- Install it now in each app: "Before <app> installs <program>" with Install, then the installer (needs a computer without the program).
- The update notice: the terms sentence first, and the buttons "I accept all terms, install and restart" and "… install and close" (axClaude plan steps 138 to 140, axDown's update steps; needs a release newer than the build).
- axClaude: /login says "Sent. You are signing in to Anthropic …"; axGIT: the first fetch to github.com asks the server's reminder, and a later window says "Connecting to github.com; …" with the result still heard (needs a remote on the network).
