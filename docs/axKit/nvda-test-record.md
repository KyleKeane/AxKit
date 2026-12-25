# NVDA test record

What was checked with NVDA, against which version, and with what result. When each goal last passed is in `docs/axKit/workflow-record.json`, written by the pass itself; this page keeps what a pass found. It holds the last full pass and the passes after it; the earlier ones are in the git history of this file, and what they left owed is in the Owed sections below. The plans are each app's `docs/<app>/nvda-test-plan.md`; the files they use are made by `manual_tests/prepare.ps1` (`manual_tests/_main.md`).

## How to add a pass

Add a section under this one, above the earlier passes, so that the newest comes first: the date, the version, the commit tested, who ran it and how the result was given, and the environment: the NVDA version, the synthesizer and the Windows build (so that a regression is dated to an NVDA release rather than to some time). Under it, one table per app with a line per section of its plan: the steps run and the result, Passed, Failed (with what was heard) or Not run. A step that fails gets a line of its own with what NVDA said and what it should have said, and the bug's fix names the step. When a plan gains or loses steps, the next pass lists them as the plan has them then.

## 2026-12-24, 17:08 to 20:55: every app in four parts, after the security edit, by the assistant with NVDA listening (`main` 7aeda4c3)

`.\nvda-pass.ps1 -Part 1 -Of 4` to `-Part 4 -Of 4`, each part on the build of the first, behind the spoken countdown
each time, the maintainer away at his word (his message that he is away for eight hours after his rebuild), the
computer, NVDA and voice of the passes before, Windows 11 Pro, the capture add-on of the repository, Magnifier not
running. Nothing was built or tested beside a part; builders worked between the parts. 376 scripts, each played
once: 370 passed and 6 failed. Goals: 437 of 437 in the first part (88 scripts, 46 minutes), 818 passed, 2 failed
and 2 not run in the second (100 scripts, about 40 minutes), 643 passed, 1 failed, 1 not run in the third (95
scripts, 26 minutes), 369 passed, 3 failed, 1 not run in the fourth (93 scripts, 48 minutes). The six were played
again alone.

| What | Result |
|---|---|
| The window scripts of every app with real keys (324 scripts) | 321 passed, among them axChatCloud's question beside the reader (cc5ba9cd) and the two that leave a permission question and come back to it (f7186864). |
| `axClip\90-focus-comes-back.txt` line 16, `axHelp\90-focus-comes-back.txt` line 17, `axStart\90-focus-comes-back.txt` line 19 | Failed, in the part and alone: after the step `away`, the hotkey window stayed visible ("axKit test run, another window", then the window again). A hotkey window hides when another program comes in front (AS-3.5); the step left the window through a window of the app's own process, so on the user's desktop no other program came in front. A fault of the step, not of the windows: with NVDA the step now leaves to a window of the runner's own process (three rounds: a bring-back skipped while hidden did not do it, nor a runner's window after the channel's), and the three pass with NVDA, with axTask's and axCalc's, 12 goals. |
| The 52 NVDA-only scripts | 49 passed, the double Escape and Shift+Escape (bac79b59) among them. |
| `axFile-ai-request-on-several-files.txt` line 55 and `axTask-ai-request-words.txt` line 62 | Failed: they Escaped a question that arrived once and expected the No; since bac79b59 the first Escape says "Escape again leaves: answers No" and the second answers. The scripts were older than the change; mended (a third such step in the second script too), played again alone they pass, 6 goals. |
| `axTemplate-background-words.txt` line 50 | Failed, in the part and alone: after "thank", which two templates' names start with, Replace at once in axDown says nothing; "Several templates match" is never heard. The first two goals of the same run pass. It passed on 9b684fbe (2026-12-23). axTemplate raised the third notification and Windows took it (the launcher's log). Measured: with ten seconds before the third press the script passes; so a balloon raised while the one before, of the same icon, is still on screen is not heard. A first mend (the old balloon cleared first) lost the second as well; a second (the newest waits for the one on screen to go) passed once and then lost the second notice once, given the moment the first left the screen. Neither is on main; the script is left as it is, and the item holds the measurements for the maintainer's word. |

## 2026-12-24, 07:12 to 07:13: "Added to Home" measured, by the assistant with NVDA listening (a build of 3aecbeef with the front given back after the words)

`.\nvda-pass.ps1 -Only '*axTask-add-a-task-*'` on a build of 3aecbeef in which Add a task, once a task is added,
waits `QuickTask.SaidMs` before it gives the front back to the program the key was pressed in, where 3aecbeef gives it
back at once. The maintainer away (he had said that in his own use he does not hear "Added to Home"), Magnifier not
running, nothing else running. 2 scripts, 5 goals: all passed, 66 seconds.

| What | Result |
|---|---|
| `axTask-add-a-task-from-anywhere.txt` and `axTask-add-a-task-with-the-selection.txt` | Passed, 3 and 2 goals: NVDA said "Added to Home" before the other program's window. With the front given back at once they failed four plays of four (the section below). So NVDA drops the words of a window that has just given the front away; the mend gives the front back after the said time (TK-10.3). |

## 2026-12-23, 23:00 to 23:10: the scripts of the hotkey apps after the mend of the take, by the assistant with NVDA listening (`main` 9b684fbe)

`.\nvda-pass.ps1 -Only 'zz-nvda\axTemplate-*', 'zz-nvda\axStart-*', 'zz-nvda\axClip-*', 'zz-nvda\axHelp-*', 'zz-nvda\axTask-add-*'`
on a fresh build of 9b684fbe, then the two of axTask again on that build; the maintainer away, the environment of the
pass before, Magnifier not running, nothing else running. 13 scripts: 11 passed, 2 failed, both plays.

| What | Result |
|---|---|
| `axTemplate-background-words.txt` and `axTemplate-put-in.txt` | Passed, 3 and 7 goals: the launcher's keys take again from the run's own axDown (9b684fbe). They failed in the pass before. |
| The other scripts of axTemplate, axStart, axClip and axHelp (9 scripts) | Passed. |
| `axTask-add-a-task-from-anywhere.txt`, line 33, and `axTask-add-a-task-with-the-selection.txt`, line 26 | Failed, in four plays of four: after Enter in Add a task, NVDA said "notes.md, axDown, ... window" and "notes.md edit multi line A line." and never "Added to Home". Both passed in every pass before. What changed is the run, not the form: until 9b684fbe a test run was given no window to go back to, so the form said its words, waited for them and closed, and Windows brought axDown forward afterwards; since 9b684fbe a run is given its own axDown as the program in front, so the form gives the front back at once, as TK-10.3 says and as it does outside a test run, and the words are raised just before that. The task is added and the front and the caret are where they were. Whether "Added to Home" is heard in the maintainer's own use of the key is his to say; the two scripts are left as they are, since they hold what the specification promises; a mend follows his answer and a measurement (`owed.json`). |

## 2026-12-23, 18:30 to 21:25: every app in four parts, after the audit's batches and the small mends, by the assistant with NVDA listening (`main` fd402081)

`.\nvda-pass.ps1 -Part 1 -Of 4` to `-Part 4 -Of 4`, each part on the build of the first, behind the spoken countdown
each time, the maintainer away at his word (his message that he is away for eight hours, and his yes to this pass
before it), the computer, NVDA and voice of the passes of 2026-12-22, Windows 11 Pro, the capture add-on of the
repository, Magnifier not running. Nothing was built, tested or written beside a part, and no builder ran. 357
scripts, each played once: 352 passed and 5 failed, all five in the fourth part. Goals: 426 of 426 in the first part
(84 scripts, 44 minutes), 807 of 807 in the second (93 scripts, 43 minutes), 633 of 633 in the third (88 scripts, 24
minutes), 355 passed, 5 failed and 11 not run in the fourth (92 scripts, 46 minutes). The five were played again
alone; three pass after a mend of the script, two fail until the program is mended.

| What | Result |
|---|---|
| The window scripts of every app with real keys (305 scripts) | 304 passed, the scripts of the day's mends among them. |
| `axTerminal\08-user-shells.txt`, line 67 | Failed: the reminder for Test cmd came again. No fault of the window: the script gave its agreement in the form of before 768c5ef3, without the mark of the exact command line, and such an agreement asks once more, as that commit says. The script now gives the mark; played again alone it passes, 8 goals. |
| The 52 NVDA-only scripts | 48 passed. |
| `axHelp-selection-in-the-message.txt`, line 33 | Failed, as at every play since it was written (5af60b33): it expected "Message to Claude edit selected" and NVDA says "Message to Claude edit multi line selected what does this error mean". The expectation is mended; played again it passes, 3 goals. |
| `axDown-ai-questions-take-no-letter.txt`, lines 22 to 23 and 48 to 49 | Failed, in the part and alone. In a window just started, NVDA read the field that took the focus before the words the window said: "Your report edit multi line ..." before "Report to axKit, form. ...", and in two of four plays "Open axDown? ..." before "Attention". The window says them in the same order as on 2026-12-22 (the form's words, then the focus, 3 ms apart); on that day the form opened in a window that had spoken before, and NVDA said the form's words first. Nothing is lost of what is said, the caution included. The script no longer holds the order of the two, which is not its subject, and passes, 2 goals. Whether the order matters by ear is owed a hearing (`owed.json`). |
| `axTemplate-background-words.txt`, line 39, and `axTemplate-put-in.txt`, line 74 | Fail, in the part and alone, since 5af60b33: the launcher's keys take nothing of the program in front in a test run, so Replace at once says "No text taken" for a word at the caret and the search comes up empty with a selection. Outside a test run the take is as it was. A mend of the take, which lets a test run take from a window of its own program and holds the take to the window it judged, is being built; the two scripts are its proof and are left as they are. |
| The command inventory | Said stale by every part: a setting's row has `choice` true where the file has false, in every app, and the two rows named on 2026-12-22 are still not in the file. Written again on the hidden desktop after this pass. |

## 2026-12-22, 18:04 to 20:38: every app in four parts, the pass that closes phase 1, by the assistant with NVDA listening (`main` 60963c6f)

`.\nvda-pass.ps1 -Only 'axTask\35-held-enter-opens-a-form.txt'` first, then `-Part 1 -Of 4` to `-Part 4 -Of 4`, each
part on the build of the first, behind the spoken countdown each time, the maintainer away at his word (his answer in
a form and his message that he is away for eight hours), the computer, NVDA and voice of the passes of this day,
Windows 11 Pro, the capture add-on of the repository. Nothing built, tested or was written beside a part, and no
builder ran. 344 scripts, each played once: 343 passed, one failed and passed when played again alone. Goals: 418 of
418 in the first part (83 scripts, 42 minutes), 787 of 787 in the second (88 scripts, 41 minutes), 623 of 623 in the
third (86 scripts, 24 minutes), 354 of 356 in the fourth (87 scripts, 43 minutes).

| What | Result |
|---|---|
| `axTask\35-held-enter-opens-a-form.txt`, failed in the two passes before | Passed, 5 goals, alone and again in the third part: with NVDA a key pressed while Enter is still held closes nothing, and once Enter is up Escape closes the form at once. The mend is c3480e8e (a key's release that NVDA may have sent again is waited for, never longer than a timed hold lasts). |
| The window scripts of every app with real keys (297 scripts) | Passed, every one, the scripts of the day's work among them: `axCalc\09` and `axChatCloud\124` (Left and Right move through no items of a list, the ends of a question's answers sound), `axFile\22` (no bell as the window opens on a bookmark), `axChatCloud\121` (the question beside the reader). |
| The 47 NVDA-only scripts | 46 passed. `axTemplate-background-words.txt` failed at line 39 and passed, 3 goals, when played again alone two minutes later on the same build. |
| `axTemplate-background-words.txt`, line 39: the second notification of Windows, "No matching template" | Not spoken within 15 s in the fourth part; the first notification of the same script, "No text taken", was spoken 3.4 seconds before the second key. In the play that passed the keys fell at the same times to within 40 ms and the notification was spoken about 5 seconds after its key. The window that would say whether axTemplate raised the notification is no window of the run (it is started hidden), so the record does not hold it: the cause is not known. On the list as a measurement to add (the hidden launcher's own record read by the script), nothing mended by guess. |
| The command inventory | Said stale by the first and the fourth part: `Options, General, Go to a question as it arrives while I read the conversation` (axChatCloud) and the same of axTerminal are not in `window-commands.json`. No fault of the windows: the item came with the question beside the reader (009c67fc, 7f909894), and the inventory is written again on the hidden desktop with the next window run of every app. |

## 2026-12-22, 11:48: twelve scripts over the day's work, the lists that draw their own rows first (`main` c2c8d147)

`.\nvda-pass.ps1 -Only` with twelve scripts, by the assistant with NVDA listening (the computer, NVDA and voice of
the passes of this day), behind the spoken countdown, the maintainer away at his word in a form. Eleven passed,
one failed: 175 goals passed, 1 failed, 1 not run.

| Script | Why it was played | Result |
| --- | --- | --- |
| `axTask\01-navigate-and-fields.txt`, `axTask\43-query-a-list.txt`, `axFile\01-browse.txt` | every list draws its own rows since 8ef26704 (the outline of a list without the keyboard): does NVDA read the rows, their positions and the focus as before | passed, 26, 9 and 87 goals: NVDA says what it said of the native list |
| `axFile\21-start-in-the-address-field.txt` | Options, Start in, owed a hearing | passed, 8 goals |
| `axChatCloud\121-stream-question-beside-the-reader.txt`, `zz-nvda\axChatCloud-question-beside-the-reader.txt` | the question that shows beside the reader (009c67fc, 7f909894), its words heard for the first time | passed, 11 goals and 1 |
| `axChatCloud\120-stream-edge-sound-at-the-ends-of-a-text.txt`, `axDown\02-reading-and-writing.txt` | the edge sound at the ends of a text (8e30fe0f) | passed, 3 and 20 goals |
| `axDown\25-down-from-a-wrapped-rows-start.txt`, `axDown\26-down-from-a-wrapped-rows-start-after-the-focus-comes-back.txt` | the caret on its row after a page and after the focus comes back (c2c8d147) | passed, 1 goal each |
| `axDown\16-navigation-mode.txt` | failed in the night's pass: a held Backspace said its sentence at every repeat | passed, 7 goals: mended by bc7e8da0 (a held key told by time) |
| `axTask\35-held-enter-opens-a-form.txt` | failed in the night's pass | FAILED at line 36, the check "Escape pressed while Enter is still down closes nothing": Enter held opened the form once (the first check passed), then Enter down three times 100 ms apart, Escape at 300 ms, Enter let go at 400 ms: the form opened and closed 291 ms later. The product's, under NVDA alone (the hidden desktop passes it); on the item of the held key |

## 2026-12-22, 03:30: the five scripts mended after the night's pass, heard again (`main` 1ad57d8b with the mend of axHelp's log line)

`.\nvda-pass.ps1 -Only` with five scripts, by the assistant with NVDA listening (NVDA 2025.3.3, the computer and
voice of the night's pass), behind the spoken countdown, the maintainer away at his word in a form. All five passed,
13 goals:

| Script | What had failed on 2026-12-22 at 01:40 | Now |
| --- | --- | --- |
| `axChatCloud\103-plain-lines-while-output-arrives.txt` | one Up of 40 judged not moved: the walk read the caret before the window had the key | passed, 3 goals: the read waits for the window's count of keys taken (df5599cb) |
| `zz-nvda\axFile-a-font-size-written-by-hand.txt` | Ctrl+Down read the path alone, the first wrapped line of the paragraph | passed, 3 goals: one Down more reads the line with the words (ad7209d0) |
| `zz-nvda\axMCP-agreement-reads-the-command-line.txt` | the sentence was cut at the wrapped line's end | passed, 1 goal: one expectation a wrapped line; the reckoned line ends were right (ad7209d0) |
| `zz-nvda\axTask-your-reports-window.txt` | a refusal met the run's folder in a title read earlier | passed, 2 goals (ad7209d0; refusals now judge without the run's own paths, 6a3da7a8) |
| `zz-nvda\axTask-ai-request-words.txt` | passed before; one comment added for the check of one utterance | passed, 4 goals |

Still failing with NVDA, not played here, both the product's and on their item ("under NVDA, in a text, a held
Backspace says its sentence at every repeat, and a key pressed while Enter is held gets past a notice's hold"):
`axDown\16-navigation-mode.txt` and `axTask\35-held-enter-opens-a-form.txt`. A measurement with the keyboard's own
state comes first.

The pass's own new parts were met for the first time: the report kept by itself in the work folder and the last
line "exit 0".

## 2026-12-21, night: every app in three parts, by the assistant with NVDA listening (`main` 6939f5a6, then 814afa7f)

`.\nvda-pass.ps1 -Only` in three parts, so that the NVDA-only scripts play once: the 46 NVDA-only scripts; the window
scripts of axAutomate, axCalc, axChatCloud, axChatLocal, axClip and axDown (125, with `-NoBuild`); then, on the build
of 814afa7f, the window scripts of the thirteen other folders with the scripts that had failed in the first two parts
(171). Behind the spoken countdown each time, the maintainer away at his word (the first two parts in his eight hours,
the third by his answer in a form), NVDA 2025.3.3 by his word of the day, Windows 11 Pro, the capture add-on of the
repository. Nothing else built or ran beside a part. Goals: 86 of 96 in the first part, 779 of 781 in the second, 1253
of 1259 in the third.

| What | Result |
|---|---|
| The window scripts of every app with real keys (285 scripts) | Passed but three: `axChatCloud/103`, `axDown/16`, `axTask/35`, below. |
| The 46 NVDA-only scripts, 20 of them written that evening from hearings owed to the maintainer's ear and never played with NVDA before | 37 passed. Nine failed at this first hearing; eight by the script's own mistake, most often two expectations for words NVDA says as one utterance (a control's name, its role and its first line). Mended in 814afa7f and heard again in the third part: six passed, three failed once more, below. |
| axMCP, the agreement before a server starts (`axMCP-agreement-reads-the-command-line.txt`) | A fault of the item window, found by the first part: the level behind the agreement was announced 35 ms after the agreement took the focus, and NVDA cut the agreement for it. Mended in 814afa7f (`ItemForm.OpenList` says the level only when no notice is open). In the third part the script's refusal of the level's words held: the agreement was not cut. The script failed further on, at "Its command line is", which NVDA did not say as one line of its own within 15 s: the script's next mistake, not yet mended. |
| `axDown/16`, line 83: a key held down in navigation mode says why at its press alone | Failed in both hearings. With NVDA a held Backspace says "Navigation mode: press Ctrl+Space to edit" again at its repeats: NVDA sends the held key on as fresh presses, as it does a held Enter, so the repeats carry no mark. Not mended; on the item of the NVDA classes. |
| `axTask/35`, line 36: Escape pressed while Enter is still down closes nothing | Failed in the third part: the form "Fields of Apples" was not open after the held Enter. Not yet read against its timeline; of the same family as the line above. |
| `axChatCloud/103`, the walk of Up while reply lines arrive | Failed in both hearings by one press of 40: the caret was on its line at the read right after the press and on the next line 47 ms after the press, the text unchanged. No line was said twice and the caret was never on a wrong line; the key moved late, or the walk reads too soon for a key that goes through NVDA. On the item "Down in the conversation reads the same line again". |
| `axFile-a-font-size-written-by-hand.txt` | Failed twice by the script: the first hearing at the notice's title, the second at the sentence naming the setting, which NVDA did not say within 15 s after "Attention". Not yet mended. Seen beside it: "Attention" comes after NVDA has read a notice shown at a window's start, not before. |
| `axTask-your-reports-window.txt` | Failed twice by the script: its refusals match the run's own folder names (first "reports", then "Home" in the window's title). Not yet mended. |
| `axChatLocal-close-while-a-reply-comes.txt` | Passed after the mend. NVDA reads the first wrapped line of the question, which ends before it says what is not kept; the script presses Down for the rest. The wording is the maintainer's to weigh. |
| The two AI requests (`axFile-ai-request-on-several-files.txt`, `axTask-ai-request-words.txt`) | Passed after the mend. The whole question was heard with its caution in both hearings. |

## 2026-12-20, night: the apps of the evening's changes, by the assistant with NVDA listening (`main` f2d0c45b)

`.\nvda-pass.ps1 -NoBuild -Only` over axTemplate, axStart, axClip, axHelp, axTask's script 33, the scripts of
axChatCloud's questions and its clear command (40, 44, 50, 55, 59, 100, 107, 108), axKit Tools' scripts 03 and 05 and
the four NVDA-only scripts of these apps: 36 scripts, behind the spoken countdown, the maintainer away at his word
(eight hours, with his yes to passes in a form), NVDA as installed (its version was not read), Windows 11 Pro, the
capture add-on of the repository. Nothing else ran beside it.

| What | Result |
|---|---|
| The 32 window scripts with real keys | Passed, every goal. No log of a window holds "Shown without an activation". |
| The word before a list that arrives by itself (the evening's change) | "Attention" was heard before the lists that arrive by themselves in axChatCloud (the permission questions of 40 and 44, the refused command of 55, the plan of 59, the clear command's question of 107 and 108; NVDA's own words in `axChatCloud-stream-question-by-focus.txt`: "Responding", "Attention") and before the question of an AI assistant's command in another window (`mcp/03`, `mcp/05`, the list named "Automation request"); the scripts' `refuse said Attention` held after a list he opened himself, his own words' field and a question brought up again with its key. |
| `axTemplate-put-in.txt` (the three keys of the evening, in axDown's text) | Passed, 7 goals. |
| `axStart-first-showing.txt`, `axChatCloud-stream-question-by-focus.txt` | Passed. |
| `axTask-add-a-task-from-anywhere.txt`, new: axStart's key pressed in axDown, the form Add a task, Enter, Alt+D with Escape in the second form, Escape in the first | Failed in the pass by the script's own two faults, mended and heard again alone, twice: the key was pressed before the hidden axStart had its keys (a wait of 3 s, as `axStart/06` has), and the script typed without adopting the form's window, so the runner brought axDown to the front and the title went into its text. Then passed, 3 goals. NVDA said "Quick add, axTask (axKit Tools: none) window", "Type the title edit blank", "Add a task, form"; after Enter "Added to Home" and then axDown's window with its file, and the character typed next landed at the caret in axDown; after Alt+D "Added to Work", then "Fields of Send the report" with its explanation; Escape there said "Added to Work" again and gave the front back; Escape in the first form said no "Added to". Between "Added to" and axDown's window NVDA also says "Add a task list" (the form's list losing its words as the window goes): for the maintainer's ear, in the hearing of the item "axTask: a task added from anywhere with one key". |

## 2026-12-20, afternoon: axFile after the address field's round and the walk of the conversation, by the assistant with NVDA listening (`main` 90a58ac5)

`.\nvda-pass.ps1 -Only 'axFile\*', 'zz-nvda\axFile-*', 'axChatCloud\10*-while-output-arrives.txt'` behind the spoken
countdown, the maintainer away at his word (eight hours, with his yes to passes in a form), NVDA as installed (its
version was not read), Windows 11 Pro, the capture add-on of the repository. Nothing else ran beside it.

| What | Result |
|---|---|
| axFile, its 17 window scripts with real keys | Passed, 224 goals. |
| `axFile-letter-backwards.txt` | Passed. |
| `axFile-path-levels.txt` (Alt and the arrows in the address field, Alt let go) | Failed once in the run: Alt+Down right after the path was typed said nothing for 60 s, no completion and no edge. Played again alone five minutes later: passed, 6 goals. On the item "axFile: now and then a key in a path field or a notice does nothing", with the two like it seen on the other desktop the same day. |
| axChatCloud, scripts 103 to 106 (Up, Down, the page keys and the quick keys while reply lines arrive, a tool's line replaced, rows put in above, the oldest lines let go) | Passed with real keys: every press moved the caret as it should, and the window said no line twice. |
| `axChatCloud-walk-while-output-arrives.txt`, new: NVDA's own words after each of 60 presses of Down and Up while two reply lines arrive every 600 ms | NVDA read the line the caret landed on once at every press. What is heard twice is two sources of one line: the window says each reply line as it arrives, also while the conversation is being read with the arrows, so at the end of the conversation the line under the caret is said by NVDA for the caret and by the window for its arrival. Whether arriving lines are spoken while he reads there is the maintainer's decision, on the item "axChatCloud: Down in the conversation reads the same line again". The script's last check failed in this run (it looked for the reply's end 14 s early); a wait was added, not heard again. |

## 2026-12-19, evening to midnight: every app on the day's last build, by the assistant with NVDA listening (`main` f5710500)

`.\nvda-pass.ps1` in two halves (a background command is stopped after two hours), each behind the spoken
countdown, the maintainer away at his word ("i am away for the next ten hours"), NVDA as installed (its version was
not read), Windows 11 Pro, the capture add-on of the repository. Nothing else ran beside a half. Five runs, since
each fault a run found was mended and heard again before the next:

| Run | Build | Result |
| --- | --- | --- |
| The hotkey's first press, alone, 18:15 to 18:43 | the mend that became 82f6a895 | silent in two runs of three before it; spoken eight runs of eight after |
| First half (axAutomate to axJSON and axKit Tools, 173 scripts), 19:20 to 20:48 | de5ae775 | 170 passed; three failures, below |
| axFile and axAutomate whole, and the fast arrows, 20:58 to 21:48 | f21cf79f, then f5710500 | 26 of 26 after the mend of Space; script 82 and axFile 14 five runs of five after the mend of the last word |
| Second half (axMCP to axTerminal, 116 scripts), 22:05 to 22:47 | f5710500 | 115 passed, 778 goals and checks; one failure, below |
| First half again, 22:49 to 00:14 | f5710500 | 173 passed, 1168 goals and checks, no failure |

So every script of every app has run on f5710500: 288 of 289 passed.

What the runs found, read from the reports:

- **The first press of a hotkey after a hidden start** (the NVDA-only script `axStart-first-showing`): NVDA said
  nothing at the first press, as the maintainer had reported. NVDA takes the focus of the search field only while
  its window is in front or on top of every program, and drops it for good when not. The window is now put on top
  and shown without an activation, then made the one in front (AS-4.1): "Search" and the field's words at the first
  press, eight runs of eight.
- **Space on a row played three sounds** (axFile 01 and 16, in the first half on de5ae775): the click of arriving on
  a selected row before Space's own two clicks, and on a favorite's row the bell too. The list box takes a rewritten
  item out and puts it back, which the item window took for an arrival. Mended in f21cf79f; the two scripts now
  refuse the click and the bell right after Space, where the refusal can fail (it stood after the expected sound
  before, and saw nothing).
- **The last word after quick arrows in a busy window** (axChatCloud 82): failed twice, in two different checks,
  with two causes in `RestingRow`, both mended in f5710500 (the words of a hold ended the run; a pause that ran out
  while the window's thread stood still was taken for the keys having stopped). Five runs of five after, and in the
  whole first half.
- **The NVDA-only script `axFile-path-levels`** held Alt+Right's words of the day before; made true.
- **Seen once and not again: Enter in a notice's field refused** (axFile 01, line 718, in the first half on
  de5ae775): Filter opened by the script's menu step, text typed, Enter 815 ms after the notice opened: the edge
  sound and no filter. It passed in every run after. An item of its own, Low.
- **Not steady: Tab from the navigator to the detail pane did nothing** (axMCP 01, line 133, the check "What a
  server wrote to its standard error is in its details"): after Ctrl+Shift+S had stopped the server and two Lefts
  had brought the list back to the top level, Tab left the focus in "Servers, 2 servers"; the window raised no
  event at all in the ten seconds after the key, and NVDA said nothing. Failed in the half, and alone once of two
  runs, each time at this Tab and at none of the script's four Tabs before it. See the section after this one.

## Owed: a Tab key that never reached axMCP's window (2026-12-20, after midnight)

The one failure of the pass above, chased with a diagnostic build that was never committed (a log line for every
key message the window's loop took, for the Tab command and for the list's window procedure, and the count
`SendInput` gave back for every key the runner sent). Six more runs of axMCP's script 01: four passed, two failed
at the same Tab. In the failing runs:

- Windows took the Tab from the runner: key down and key up, one of one each.
- The window's message loop took no message of that Tab, down or up, and the list's own window procedure got none
  either. Every key before it reached the window within 2 ms of being sent.
- The window stayed active, the focus in the list. The times of the runner's keys were the same as in the passing
  runs (Ctrl+Shift+S to Tab about 680 ms).

So the key was taken on its way to the window, by NVDA's keyboard hook or by Windows; the item window's handling of
Tab is not at fault, and no change of 2026-12-19 is. A probe script with the same keys after a stop from the Tools
level passed four runs of four, and 32 Tabs after one or two Lefts without a stop passed.

Not known: which of the two took it; whether the server's process ending at that moment matters, the one thing this
Tab has and the script's other Tabs lack; whether a person's own key can be lost so. The item "with NVDA, a Tab key
sent after a server's stop never reached axMCP's window" holds the next steps: the runner's key step is to hold that
a key it sent reached the window and say so when it did not; NVDA's own log at the level that writes input is the
maintainer's setting, so at his word; and his own trial by ear, in axMCP: stop a server, Left to the top, Tab, a
few times.

## 2026-12-19, morning: axFile and axChatCloud after the day's changes, by the assistant with NVDA listening (`main` 2ca05c9a)

`.\nvda-pass.ps1 axFile`, then `.\nvda-pass.ps1 axChatCloud`, the maintainer away at his word ("i will be away for
a couple of hours and you should try to progress autonomously"), each behind the spoken countdown, from 08:20 to
09:00, NVDA as installed (its version was not read), Windows 11 Pro, the capture add-on of the repository. Two
builders ran their own tests on desktops of their own beside it, so the computer was loaded. The two apps whose
windows changed since the pass of 2026-12-18: axFile's Favorites list on the left, the three sounds of the
favorites and the one Context menu; axChatCloud's question that waits behind a message being typed. Not a pass of
every app.

| Scripts | Result |
| --- | --- |
| axFile 01 to 17 and its two NVDA-only scripts | 19 passed, 208 goals and checks, no failure, in 9 minutes |
| axChatCloud, 53 scripts with its NVDA-only ones | 52 passed; one check of script 82 failed, below |

What NVDA said, read from the reports:

- **The favorite's bell** (axFile 16): played as Down came onto "notes.txt, favorite", before NVDA read the row;
  none for Space on that row (the fault mended that morning, 4b2a362d), none for the folder shown anew, none for Up
  onto a folder that is no favorite. "Added to Favorites" and "Removed from Favorites" each after its two bells.
- **A question that waits** (axChatCloud 100): with "Typed words" in the message field, NVDA said the typed
  letters, then the mode's line, then "Permission request waiting", cutting nothing off; the field kept its text and
  the focus, and more typing went into it. Enter opened the question on "1. No", read whole with its caution;
  after the answer the field held "Typed words, and more" again, and Enter then sent it. F7 opened a second one
  the same way with "Kept words" kept, and Enter in an emptied field a third. Nothing was sent to the stand-in
  while a question waited (its log, read by the script).
- **A fault that is not steady: NVDA's last word after quick taps while the window is busy** (axChatCloud 82, the
  check "Quick taps while the window is busy rest on the answer landed on": the window's thread held for 300 ms
  from the first key, four arrows 120 ms apart, down, down, up, up). The list rested on "2. Yes, and do not ask
  again ..." and sent that row at rest, as the window's own record shows; NVDA's last word was "3. No, keep the
  old file ...", 177 ms after the last key, and nothing after it. It failed in the pass and again alone. Played
  from the commit of the pass of 2026-12-18 (39df92f3, where it passed that morning) in a scratch worktree, the
  same check passed once and failed once, under the same load. So it is no change of this day's; it is the fault
  of the item "in a question's list the arrow keys outrun what is read", still there when NVDA lags behind the
  window: the row said at rest is sent, and NVDA does not always say it. The other ten sections of script 82
  passed each time, the three held runs among them.

## 2026-12-18, evening: axFile, axPass and axStart after the day's changes, by the assistant with NVDA listening (`main` d14522d3)

`.\nvda-pass.ps1 -Only 'axFile\*', 'axStart\*', 'axPass\*', 'zz-nvda\axFile-*'`, the maintainer away at his word
("you can do an nvda pass as you wish during the next eight hours"), behind the spoken countdown, from 20:19 to
20:32, NVDA as installed (its version was not read), Windows 11 Pro, the capture add-on of the repository; nothing
else ran beside it. The three apps whose windows changed on this day: axFile's watch of the folder shown, the path
field's levels, Ctrl+D on the entry in focus and the word in a favorite's row; axStart's apps of axKit; axPass's two
groups of one name. Not a pass of every app: the others were heard in the morning and did not change.

| Scripts | Result |
| --- | --- |
| axFile 01 to 16, axPass 01 to 06, axStart 01 to 05, and the NVDA-only scripts of axFile (the letter backwards, the path field's levels with a real Alt) | 29 passed, 297 goals and checks, no failure, in 13 minutes |

What NVDA said, read from the report:

- **A fault, heard: the row you are on is read a second time when the watch shows a change above it** (axFile 15).
  On c.txt, another program writes b.txt: NVDA says "c.txt", then "Folder changed, 1 new"; a.txt removed: "c.txt",
  then "Folder changed, 1 removed". The line itself is said once and cuts nothing off. The cause is the item
  window's `Refill`, which fills the list anew and sets the selection again when a row came or went; axTask's "List
  changed" goes the same way. The script passed, since it asks for the line and the selected row and has no step
  that refuses a second reading. Mended the same evening and heard again, below.
- **Ctrl+D on the entry in focus** (axFile 16, 01, 06): "Added to Favorites" and "Removed from Favorites" alone; the
  row rewritten with its word is not read again. Space on a favorite: "Selected", "Deselected" alone. Enter on a
  file's line in the Favorites list: "3 items list", "notes.txt, favorite", then "fav, 3 items, notes.txt,
  favorite", the form every folder shown from that list has.
- **The path field's levels with a real Alt** (the NVDA-only script): Alt+Down, Alt+Right, Alt+Left and Alt+Up each
  did their step and the menu bar did not open after Alt was let go (no menu's name was spoken). After Alt+Down and
  Alt+Up NVDA reads the field's whole new text before the line ("inner-folder, folder, 1 of 1"), as it does after
  plain Down and Up; after Alt+Right and Alt+Left it says the line alone. Move to folder's field opens holding the
  folder shown, and Alt+Left there is its parent at once.
- **axStart's apps of axKit** (05): "axCalc, 1 of 1", "axCalc, an app of axKit", "Not for an app of axKit" and "No
  file location for axCalc", each once, the last two with the low note.
- **axPass**: its six scripts passed, so nothing that was heard before changed. No script reaches two groups of one
  name: their row and their refusals are held by the unit tests alone and were not heard.

**After the mend of that fault** (`main` 64b34aef, the item window's `Refill` putting rows in and taking them out
around the selected row), the same evening, from 22:19 to 22:39 and twice more for a few scripts:

| Scripts | Result |
| --- | --- |
| axFile 15 alone, on the mend before its commit | Passed: "c.txt" once, at the user's own Down, then "Folder changed, 1 new"; at the removal "Folder changed, 1 removed" alone |
| axTask 01 to 32, axMedia 01 to 09, axFile 01 to 16, and the NVDA-only scripts of axTask and axFile, at 64b34aef | 61 scripts, 60 passed, 520 goals and checks; the NVDA-only script of axTask's list changed by another program failed at one step, a fault of the mend, below |
| That script, axFile 15 and the new axFile 17, on the repair before its commit | Passed, 11 goals and checks |

- **A fault of the mend, found and repaired: Up skipped a row after rows came in above yours** (axTask, the NVDA-only
  script). On "Water plants", two items written by another program: the row stayed selected and was not read again,
  and "List changed, 2 new" was said; Up then went to "Fix the tap" and not to "Oil the hinge". The native list
  box's own caret had stayed behind the selection. Repaired in `AxKitList.Patch` (`CaretToSelection`); axFile's new
  script 17 holds the arrows after a row came in above, below, or went, and fails without the repair.
- In axFile 17 a row is said twice after two arrows pressed close together ("c.txt", "c.txt", then "Folder changed,
  1 new"): the second is the list's own word for the row it rests on after a quick run of keys (AX-7.14), said
  before the change, not a second reading caused by it.

Not heard by anyone: a drive made a favorite at This PC, Navigation's Favorites submenu with a file, the watch on a
share, and the feel of all of it, which is the maintainer's (`tools\owed.ps1`).

## 2026-12-18, morning: every app, by the assistant with NVDA listening (`main` 39df92f3)

`.\nvda-pass.ps1` in two halves, the maintainer away at his word ("for the next 12 hours while i am away", said
about 00:30), behind the spoken countdown, NVDA as installed (2025.3.3 at the pass of 2026-12-16; its version was
not read this time), Windows 11 Pro, the capture add-on of the repository, the
stand-ins of Claude Code's stream and of a chat server; nothing else ran beside it. The first whole pass since
6.0.0, after the quick run of keys in a list (AX-7.14), Copy and Cut's words, the permission questions of
axChatCloud, axPass's two entries of one name, the quiet keys, and the file of agreements off the window's thread.

| Half | Commit | Scripts | Result |
| --- | --- | --- | --- |
| axAutomate, axCalc, axChatCloud, axChatLocal, axClip, axDown, axFile, axHelp, axJSON, axKit Tools, and the NVDA-only scripts | 0f0a780b | 164 | 162 passed; axFile 01 failed at one check, a fault, below; the new NVDA-only script of axTask failed at a wrong expectation of its own; 1071 goals and checks passed, 2 failed, 6 not run, in 75 minutes |
| axMCP, axMedia, axPass, axPreview, axProcess, axStart, axTask, axTemplate, axTerminal, and the NVDA-only scripts again | 39df92f3 | 110 | Passed, 749 goals and checks, no failure, in 35 minutes |
| The first half again, on the mended program | 39df92f3 | 164 | 162 passed; axChatLocal 04 and axKit Tools 08 each failed at one check of timing, below, and both passed when played again by themselves; 1068 goals and checks passed, 2 failed, 9 not run, in 75 minutes |

**Failed, and mended in 39df92f3: axFile 01, "Select a run of entries in a row".** After each Shift+Down the list
said its row in axKit's own words ("select-02.txt, selected"), after NVDA had said it: heard twice. A list counted
every key message as a key of a quick run, the press of Shift among them; with real keys Shift is pressed a few
milliseconds before Down and repeats while it is held, so every Shift+Down was a run of two. A modifier is no key
of a run now (`KeyRun.IsModifier`). The hidden desktop's keys carry no press of the modifier, so only a pass with
NVDA shows this. In the first half again, on the mended program: passed, 66 goals and checks.

**The script's own fault: `axTask-changed-by-another-program`, played for the first time.** The words passed with
NVDA: "List changed, 2 new", nothing said when nothing changed, nothing said for axTask's own write, "List changed,
1 changed, 1 removed", and nothing read again while the rename box is open. The script then expected the row
without ", done" after it had marked the item done; mended, and passed in the second half.

**Two checks that depend on the pace of the run, each passed in the first half and when played alone:**

| Script | What was seen | Why |
| --- | --- | --- |
| axChatLocal 04, "Hear that the key was not accepted" | The notice's sound at 229 ms and all the words as one notification at 1291 ms, "Opening No key. Connecting. Not connected, form. ...", where the script waits for the sound after "Opening No key" | The stand-in server refused before the opening's words had been said, so the words were joined behind the sound. Nothing is missing for the ear; the script holds only one order |
| axKit Tools 08, "The question a command run through axKit Tools asks holds its keys for a moment" | The second Enter was refused with the sound, where the script expects it taken in silence | The script's two Enters came more than a second apart at NVDA's pace, so the second was no repeat of a held key and met the question's own hold, which is the rule working (AX-6.4) |

Both scripts are to hold at any pace: an item.

## 2026-12-16, night: every app after the row at an end of a list, by the assistant with NVDA listening (`main` c61e087e)

`.\nvda-pass.ps1` in the same two halves as the evening's pass below, the maintainer away at his word ("i am away
for the next eight hours", said about 15:22), behind the spoken countdown, NVDA 2025.3.3, Windows 11 Pro, the
capture add-on of the repository, the stand-in of Claude Code's stream; nothing else ran beside it. After two
changes: a key at an end of a list says the row after the edge sound (AX-8.6, d4f313ac), and axGIT says a git that
does not start as that and not as missing (AG-1.5c, c61e087e).

| Half | Scripts | Result |
| --- | --- | --- |
| axAutomate, axCalc, axClip, axGIT, axHelp, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axStart, axTemplate, axTerminal, axKit Tools, and the NVDA-only scripts | 132 | Passed, 885 goals and checks, no failure, in 49 minutes |
| axChatCloud, axChatLocal, axDown, axFile, axTask, and the NVDA-only scripts again | 146 | 145 passed; axChatCloud 82 failed at one check, below; 985 goals and checks passed, 1 failed, 5 not run, in 58 minutes |

The row at an end of a list, axFile 01 (run once more by itself with the check made strict, `expect said !`, the
list's own interrupting words): Up and Home at the first entry and Down and End at the last each play the edge
sound, the list says the entry, and NVDA speaks it. Passed.

**Failed: axChatCloud 82, "A quick run there and back rests on the answer it came back to", `quick 30 down down
up` with no hold.** The window took every key at once and sent the focus event of the resting answer; NVDA's last
word was not that answer. Run five times in all (the pass and four runs by itself): four failed, one passed, where
the same check passed in every run earlier in the day. Two forms, read from the timelines:

| Runs | What NVDA did | Heard last |
| --- | --- | --- |
| Three | Took the focus of the third answer 56 to 59 ms after the first key, before the third key arrived; said it with "not selected"; cut it at the third key; never took the fourth answer between; dropped the focus event of the third answer as the row it already held | "selected", alone |
| One | Took the focus of the resting answer 7 ms after the last key, began to say it 13 ms later and cut it itself 4 ms after that | Nothing after the cut |

So the fault of AX-7.14 needs no held-up window: keys that go away from a row and come back inside NVDA's own
reaction time are enough, and the repair of the afternoon (a key that waited for the window) does not see them,
since no key waited. Whether it shows depends on how fast NVDA is at that moment: 26 to 41 ms from a key to its
focus in the afternoon's runs, 56 to 59 ms tonight.

**A candidate repair, measured and not taken.** On the branch `edge-row` (not on `main`): a list that comes back
to a row it left earlier in the same run of keys says that row itself at rest (`AxKit.Core/RowRun`). Four runs of
axChatCloud 82 and axTask 27 with NVDA: axChatCloud 82 passed four times of four. axTask 27 failed once, in a
worse way than the fault: at `hold 45 300`, `quick 30 up down up`, NVDA's last word was "Bread" while the list
rested on "Apples". The list had said "Bread" itself at the rest after the second key, 14 ms before the window was
held still; NVDA, held up while it handled that notification, spoke it after the later "Apples". A notification in
flight when the window is held up can be overtaken, so every word the list says itself at a rest is a chance of a
wrong last word, and a rule that says more rows raises it. The same can happen, far less often, to the two rows a
list says itself on `main` (after a key that waited, and at an end).

## Owed: the last word after quick keys that come back to a row (2026-12-16, night)

The fault above is open (the priorities list's High item on what NVDA reads and where the focus is). To decide with
the maintainer, by his ear, before more is built:

1. Whether a list says its row itself once quick keys have stopped for a moment (one notification at the end of a
   run, not one at every rest), which is heard as the row begun by NVDA and said again from the start; or whether
   "selected" alone, or silence, after keys closer together than NVDA's reaction is left as it is.
2. By ear: the row said after the edge sound at the first and the last row of a list, in axFile and axTask; a Down held at the last row (the sound repeats, the row once at the press and once when the key is
   let go: checked by no script yet, the item of a held-key step).
3. axGIT's words "Git did not start. Windows said: Access is denied.", which no window check can reach.

## 2026-12-16, evening: every app, by the assistant with NVDA listening (`main` 5064f63a)

`.\nvda-pass.ps1` in two halves, the maintainer away at his word ("i am away for the next eight hours"), behind the
spoken countdown, NVDA 2025.3.3, Windows 11 Pro, the capture add-on of the repository, the stand-in of Claude Code's
stream; nothing else ran on the computer beside it. The first half `-Skip axChatCloud, axChatLocal, axDown, axFile,
axTask`, the second `-NoBuild` with the other apps skipped; the NVDA-only scripts ran in both. It is the first pass
of every app after 6.0.0, and after the day's changes: a permission question on Claude Code's own channel, the six
commands that ask first for axKit Tools, the commands judged for axKit Tools, and the row a list says itself after a
key that waited for the window (the section below).

| Half | Scripts | Result |
| --- | --- | --- |
| axAutomate, axCalc, axClip, axGIT, axHelp, axJSON, axMCP, axMedia, axPass, axPreview, axProcess, axStart, axTemplate, axTerminal, axKit Tools, and the NVDA-only scripts | 132 | Passed, 885 goals and checks, no failure, in 50 minutes |
| axChatCloud, axChatLocal, axDown, axFile, axTask, and the NVDA-only scripts again | 146 | Passed, 991 goals and checks, no failure, in 59 minutes |

Among them the scripts of the permission question (axChatCloud 40, 45, 46, 47), of `/clear` (63, 86) and the
fast-arrow checks with and without a held window. `tools\window-passes.ps1 -Nvda` says every app is current. What a pass cannot hear
stays owed to the maintainer's ear, as `tools\owed.ps1` prints it.

## 2026-12-16, afternoon: fast arrows in a window held still, by the assistant with NVDA listening (`main` 3254beb7, then the repair on it)

`.\nvda-pass.ps1 -Only 'axChatCloud\82-fast-arrows-in-a-question.txt', 'axTask\27-list-order.txt'`, twice, the
maintainer away at his word ("i am away for the next eight hours"), behind the spoken countdown, NVDA 2025.3.3,
Windows 11 Pro, the capture add-on of the repository, the stand-in of Claude Code's stream. The scripts press real
arrow keys 30 and 120 ms apart and hold the window's own thread still for 300 or 600 ms around them (the step
`hold`); `expect last` reads NVDA's own log. Asked for by the maintainer's report that in a question's list the
arrows outrun what is read and the row landed on is not the row heard.

| Run | Script | Result |
| --- | --- | --- |
| `main` 3254beb7 | axChatCloud 82 | Failed at `hold 45 300`, down down up: NVDA said the resting answer 299 ms after the last key, cut it 4 ms later and said nothing more. Every step without a hold, and `hold 0 300`, passed |
| `main` 3254beb7 | axTask 27 | Failed at `hold 45 300`, up down up: NVDA said "Apples not selected", cut it 2 ms later and said only "selected". Every step without a hold, and `hold 0 300`, passed |
| With the repair (AX-7.14, a key that waited for the window) | axChatCloud 82 | Passed, 11 goals: after each held run NVDA's last word is the resting answer, said by the list itself after NVDA's own late word; `hold 20 600` over seven keys too |
| With the repair | axTask 27 | Passed, 15 goals: "Apples", cut, then "Apples" from the list itself, the last word |

What NVDA does, read from the timelines: held up in its question to the window about a row, it says that row when
the window answers; its own queued key presses then cut the speech; and the focus event of the resting row is
dropped when that row is the one NVDA already holds. Without a hold a row other than the resting one is said for 25
to 57 ms after the last key and cut by the resting row, in about one run of three.

## Owed: the row a list says itself after a key that waited for the window (2026-12-16)

What the repair built (`docs/axKit/SPEC.md` AX-7.14; `AxKit.Core/KeyWait`, `AxKit.Forms/RestingRow`): a list key
handled more than 50 ms after it was pressed marks its burst, and at rest the list says its row in axKit's own words
after the focus event, interrupting. Held by `KeyWaitTests` and `ListTests`; met with NVDA listening in the pass
above. Still owed:

1. By ear, in his own long conversation: after quick arrows in a question's answers the last thing heard is the
   answer the list rests on; how the row said twice sounds when NVDA had read it rightly already (NVDA's reading
   begun, then the row from the start); and whether the row's own words are enough where NVDA adds "3 of 4".
2. His log after a day of use: how often the line "A list key waited for the window; the list said its resting row
   itself" is written, which says how often his window is held up.

## 2026-12-16: axChatCloud's two checks of /clear, by the assistant with NVDA listening (`main` 7fb1c48b)

`.\nvda-pass.ps1 axChatCloud -Only '63-*', '86-*'`, the maintainer away at his word ("Now, I am stepping away", the
question form), behind the spoken countdown, NVDA 2025.3.3, Windows 11 Pro, the capture add-on of the repository,
the stand-in of Claude Code's stream. Asked for after the maintainer heard, at a `/clear` in a long conversation
taken up from before, the whole conversation read, the clear confirmed late and the cleared line said again.

| Script | Result |
| --- | --- |
| 63, clear a conversation taken up from before | Passed, 3 goals: NVDA says "Conversation cleared" once, at once, and nothing of the earlier conversation; the next turn does not say it again |
| 86, clear and go on | Passed, 4 goals |

What this does not settle: the fault as he heard it is not reproduced by a short conversation, with the stand-in or
with Claude Code 2.1.334. Still open on the item: a conversation of thousands of lines, and his start hook, which
runs again after `/clear`.

## 2026-12-15, evening: the full pass before 6.0.0, after the maintainer's hand test of that day; by the assistant with NVDA listening (`main` 175aef97)

`.\nvda-pass.ps1` in two halves on one build, every app's scripts and the NVDA-only scripts, the maintainer away at
his word ("please finish everything and go ahead and run all tests as i will be away until you are done"), behind
the spoken countdown, NVDA 2025.3.3 with the OneCore voice, Windows 11 Pro, the capture add-on of the repository,
the live scripts against Claude Code 2.1.334. The first half, 18:13 to 19:10: axAutomate, axCalc, axChatCloud,
axChatLocal, axClip, axDown, axFile and axGIT, 137 scripts with the NVDA-only ones, 135 passed, 908 goals. The
second half, `-NoBuild`, 19:14 to 20:04: the eleven other apps and the scripts of axKit Tools (`mcp`), 137 scripts,
all passed, 935 goals and checks. The nineteen NVDA-only scripts played in both halves. Two scripts failed in the
first half, each by the script, and passed when played again (below). With it every goal of every app has passed
with NVDA since its window last changed (`tools\window-passes.ps1 -Nvda`: 19 apps current; the same without
`-Nvda`). The window scripts had passed on the hidden desktop the same evening, on 7f10244f, with the inventory
written from them.

Heard in it for the first time: the user's word before a question, said alone and without interrupting where
nothing is read (7f10244f; axChatCloud 40 and 59 and the NVDA-only `axChatCloud-stream-question-by-focus`: NVDA
said "Responding", "Action" and then the question, named "Permission request: ..." or "Approval: ..."), and
interrupting with Go to them at once on (axChatCloud 44: "Action", then the question); an Enter held in a text
taken once, with what it cut off said again (a4fb6503; axChatCloud 81, axCalc 07); Enter pressed twice on the item
Clear history of axCalc's Actions menu itself, which clears nothing (the new NVDA-only
`axCalc-clear-history-enter-twice`).

What it found, by cause:

1. **Nothing that is an app's fault.**
2. **A script's own pace** (axChatCloud 81, the first half): the script presses Enter six times for a key held, and
   with NVDA listening each key waits for NVDA's speech, up to 400 ms, so the quarter second that counts as "let
   go" passed between two of them and "Nothing to send" was said again after each (the timeline: 5673, 6255, 6818
   and 7222 ms), where the script refused a third saying. A key truly held repeats thirty times a second, and the
   maintainer heard that case right the same day. The script no longer refuses it (dce63976; once for a run is
   held by `HeldEnterTests`), and passed when played again at 20:05, four goals.
3. **A script's own mistake** (the NVDA-only `axCalc-clear-history-enter-twice`, new that day, the first half): End
   in axCalc's Actions menu is Insert template, not Clear history; the script goes one up (dce63976) and passed in
   the second half, two goals.
4. **Before the pass, on the hidden desktop**: axTask 19 and `mcp` 08 had not been played since the held Enter's
   mend and failed by the same rule, an Enter in a notice's text within a second of the Enter before it taken in
   silence; both were fitted (175aef97) and pass on both tiers.

Not heard by a pass, because only his ear can: what `tools\owed.ps1` prints (155 entries at the pass's end).
The pass before it, of 2026-12-14 on 86ea9155, is in this file's history.

## Owed: the NVDA pass of every app on the Store's copy, and the Store items (2026-12-06, `docs/axKit/store-distribution.md` phase 6 step 3 and section 7)

The Store's copy is certified and live (`winget show --id 9PK01L2K5000 -s msstore` finds it); its pass is owed. The
Store's install cannot be made on the runner's desktop, so no script plays any of this. On this
computer the Store's copy is installed next to the development copy, and one copy is tested at a time
(store-distribution.md section 6). Still owed:

1. Live: `winget install 9PK01L2K5000 -s msstore` next to the development copy.
2. By ear, every app's `docs/<app>/nvda-test-plan.md` on the Store's copy, recorded as a pass in this file.
3. By ear, the Store items: the Start menu entries, Windows search, the aliases (`axKit.exe`, `axDown.exe` and the
   rest), the file verbs, Check for updates, and where the settings landed.
4. Whether Windows lists the startup tasks under Settings, Apps, Startup and runs them, with their parameters
   (`<verb> --hidden`), at sign-in once the app has run.
5. Whether the file type verbs with `%1` appear in the classic menu (Shift+F10, Show more options) and in Windows 11's
   menu.
6. Whether settings across the development copy and the Store's copy behave as store-distribution.md 3.4 says.

In items 3 to 5 the Start menu, Windows search, the Settings page and Explorer's menus are the maintainer's ear
(root `CLAUDE.md`, Manual verification). What the
Store's next update owes is under "Owed: the Store's copy after its install and after its update" below.

## Owed: every window's title ends in the state of its door of axKit Tools

The maintainer's decision of 2026-12-02 (`docs/axKit/SPEC.md` AX-9.6, `mcp.md` MC-6.1): the title Windows shows ends
in one space and "(axKit Tools: none)", "(axKit Tools: read)" or "(axKit Tools: read and control)", and changing it
says nothing. Held by `WindowTitleTests` and by `tests/scripts/mcp/16-title-says-the-door.txt`, played on the hidden
desktop, where the automation channel reads `windowTitle`, a hidden window shown again with a new state among its
checks. Heard by the maintainer on 2026-12-15, switching between windows: the title's end is good to hear at every
switch and stays ("i think it is important to always include the tools indication"); it is a little slow to be
announced, and Notepad's title was only a little faster, so that is the virtual machine and NVDA. Still owed:

1. By ear, NVDA's title key (NVDA+T) in axCalc with the door closed, then after axKit, axKit Tools, axKit Tools can
   read this app, and after Off for all apps in another window and a switch back: the new state read each time; and
   whether NVDA says anything by itself when the title changes in the window in front (nothing should come from
   axKit). In Alt+Tab's list, a window not in front says the new state at once after a switch turned in another
   window; after a change of mcp.json by another program (axJSON on it, saved), it says the state it last showed
   until it is come back to or called. At that coming back itself, the state NVDA says with the window's name, old or
   new.
2. By ear, axStart's hotkey: "axStart (axKit Tools: none) window, Search programs and recently closed, edit"
   (`docs/axStart/nvda-test-plan.md` step 1), and axClip with its door open, hidden by Escape and brought back by its
   hotkey: "(axKit Tools: none)" again.
3. At the hearing, every document sentence that quotes a window's title as NVDA says it is held against what NVDA
   said, and set to it where they differ (the parentheses and the colon said, paused on or left out). The sentences
   are the lines this search finds: `Grep "\(axKit Tools: (none|read)" docs --glob "*/{SPEC,user-guide,nvda-test-plan}.md"`.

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
beside the file. Held by `AiFolderCheckTests`, `HelpTests`, `ClipHistoryTests` and `tests/scripts/axClip/03-kept-history-removed.txt`,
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
`tests/scripts/axClip/03-kept-history-removed.txt` and axClaude's 84 and 85, played on the hidden desktop; nothing was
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

## Owed: axClaude's trust remembered per folder (G0b, 2026-12-01)

What the second look at 07535342 found, with the maintainer's decision CC-D5 (`docs/axClaude/stream-mode.md` SM-7.1,
SM-5.8): the stream's yes to a folder is remembered in the sealed settings, Session, "Forget this folder's trust",
takes it back; a typed `/login` shows the sign-in notice. Held by `FolderTrustTests` (new),
`SessionHandoverTests` (M1 and L3, each seen failing on the old code) and `StreamModelTests`;
played on the hidden desktop, without NVDA: axClaude's stand-in scripts (56, a check more) and axHelp's. Still owed:

1. With NVDA listening: `.\nvda-pass.ps1 axClaude` (56): the sign-in notice after a typed `/login`.
2. A run of a real Claude Code over its stream: a stream window on a folder trusted once, closed and opened again,
   starts without the question; Session, "Forget this folder's trust", and the next start asks.
3. A live recording, by the coordinator: the words of Claude Code's stream error when it is not signed in (L2), which
   `ClaudeCodeStream.AsksToSignIn` reads by its words alone ("Please run /login"); recorded, the rule is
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

1. Met on 2026-12-13, with NVDA listening and the capture add-on 0.2.0 (the full pass above): axChatCloud 82,
   axTask 27, axStart 01, axFile 06, axMedia 03 and 09 and axJSON 07 passed, the bursts posted as real bursts.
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

1. Met on 2026-12-13, with NVDA listening (the full pass above): axTask 10 and 22 passed: the refusal on a damaged
   item's file and the edge after it; after F1, "filter", and Up with Enter at once, NVDA read Filter's field and
   nothing of the palette after it.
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

## 2026-11-30, batch C4d, heard since by a script: axChatLocal takes no connection while a reply is coming (`tests/scripts/axChatLocal/03-stop.txt` passed with NVDA at `main` 8d9f3d1d)

What the second look at batch C4c (9c4700b6) found, fixed (`docs/axChatLocal/SPEC.md` CH-2.4a, CH-5.2, CH-5.3): a Go or
a server start that answers while a reply is coming is not taken and asks nothing, "A reply is still coming: Ctrl+I
stops it first; still connected as before"; "nothing fits" when the prompt reaches the whole context; an old file
written again on opening keeps its last-write time; the shortening's Send it refused because the connection changed
puts the message back, and its question says "the conversation without the oldest exchange"; Ctrl+N refused while an
opening is read. Held by `tests/AxChatLocal.Tests` (`KeptFourthLookTests`); played on the hidden desktop, without NVDA, on
2026-11-30: `tests/scripts/axChatLocal` whole (03 with the connection refused while a reply comes, the stand-in's model
list five seconds late). Owed until 2026-12-22:

1. With NVDA listening (`.\nvda-pass.ps1 axChatLocal`): script 03's last check; whether the refusal is heard over the
   reply's speech (docs/axChatLocal/nvda-test-plan.md section 4a, step 5). Heard by a script: 03 passed with NVDA at
   8d9f3d1d, every expected sentence spoken by NVDA (`docs/axKit/workflow-record.json`).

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

## Owed: a dialog ends the user's key (the sixth review of 2026-11-27)

The sixth review of that day, repaired on 2026-11-28 (`docs/axKit/SPEC.md` AX-6.4; `docs/axKit/mcp.md` MC-7.9): a
Windows dialog inside a key's command ends "opened by the user". Still owed:

1. By the maintainer's hands: Save as in axDown on a file whose code page cannot hold a character, Enter in the Save
   dialog pressed twice: "Save as UTF-8?" holds its second; axFile's Add a program the same with the name field.

## Owed: a notice the user's own key opened, no mark on a sign (the fifth review of 2026-11-27)

The fifth review of that day (`docs/axKit/SPEC.md` AX-6.4, point 3 and "Nothing unseen in what is asked";
`docs/axKit/mcp.md` MC-7.9). A notice takes its keys at once only when a key of the user's that can answer no notice
opened it (Ctrl or Alt, a function key), so a confirmation reached through a menu holds its second; a list left
inside its hold holds again on the way back; a combining mark on anything but a letter is written out. Played on the
hidden desktop, without NVDA, on 2026-11-27: the new `tests/scripts/axCalc/06`, and the whole of `tests/scripts`
with `-Record`. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axCalc mcp`): those scripts; above all the short sound of an Enter held back
   at Clear the history? chosen from the menu, and that the question is read to its end first.
2. By the maintainer's ear and hands:
   - a confirmation he opens from a menu (Clear history, Delete, End process) waits its second before Enter takes,
     and the same reached by its own Ctrl or function key takes at once: whether the menu's second is felt too often;
   - an Explain or a help text opened with Enter waits its second before Escape closes it;
   - a notice that came by itself over a question he had not answered begins "Replaces:" and the question's title.

## Owed: every notice holds, nothing hidden in a command (the fourth review of 2026-11-27)

The fourth review of that day (`docs/axKit/SPEC.md` AX-6.4, points 3 and 4 and "Nothing unseen in what is asked";
`docs/axKit/mcp.md` MC-7.9). Every notice holds its answering keys unless the user's own command opened it at once
(`Notice.ByUser`, the callers in `NoticeHoldTests`), and one an AI tool's run opened holds whatever its code says; a
list the user left for an explanation of their own takes its answer at once when they come back; the message field
holds its Enter after a notice that held; a command shows every joiner and selector as its code. Played on the hidden
desktop, without NVDA, on 2026-11-27: the new `tests/scripts/mcp/08-run-opens-a-question`
(axCalc's Clear history run by an AI tool), the changed `mcp/03`, `mcp/05`, `axClaude/40`, `59` and the
stream scripts' second after the folder's question, and the scripts of the apps named in the batch. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 mcp axClaude axCalc`): those scripts; above all the short sound of an Enter
   held back at a confirmation an AI tool's run opened, and that the question is read to its end first.
2. By the maintainer's ear and hands:
   - a notice he opens himself (a help text, a confirmation of his own Delete) takes Enter at once, and one a job or a
     timer opened (an update, an error, AI help's answer, the installer's result) holds its second;
   - Escape at a form or a field he opened takes at once; at the report form an AI tool drafted, Ctrl+Enter waits;
   - after the explanation of an AI's request, Enter on the list takes at once;
   - after a notice that held closes into the message field, Enter waits its second: whether that is felt too often
     (the folder's question of the stream, an error, the closing question);
   - an emoji in a command an AI tool asks to run shows its parts as codes, and an emoji in an answer of Claude's
     stays an emoji; a word of Persian with its non-joiner reads as a word.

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
2. to 4. axGIT's, taken out: axGIT left the bundle on 2026-12-18, and git keeps them.
5. axPass, which no script can time or reach: Session, New database from an unlocked window, then Ctrl+Z: "Nothing
   to undo"; Unlock pressed twice while KeePassXC's tool is slow: no "Not unlocked" notice, and the database opens.
6. axTerminal with a command handed over whose program is `sc`, `curl` or `where`: no line, and the reason says to
   write `sc.exe`.

## Owed: the hold from when the focus arrives, and what the third review of 2026-11-27 found in axClaude and the question area

The third review of that day (`docs/axKit/SPEC.md` AX-6.4, rules 4 and 5, "The hold counts again from when the focus
arrives" and "The hold is asked where an answer is taken"; `docs/axClaude/SPEC.md` D33, "What the third review of
2026-11-27 closed"). Played on the hidden desktop, without NVDA, on 2026-11-27: the scripts of axClaude, the AI
tools, axMCP, axTerminal, axDown, axTask, axFile and axGIT that need no live program. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): those scripts, and what is heard when Enter is pressed as NVDA
   starts on a question that was reached from the conversation: the short sound of the key that was held back, the
   question read to its end, and "Sent" only for the next press.
2. By the maintainer's ear and hands:
   - whether the second after arriving on a question by his own Ctrl+Tab or F6 is felt (accepted by the coordinating
     session: the arrows move at once, the answering keys wait and are heard);
   - the message field's second after a question has closed: whether an Enter typed quickly after an answer is held
     back too often, and whether the sound says enough;
   - axTerminal and axCalc: holding Enter down in the field sends once (a prompt that wants several Enters takes a
     press for each);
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
`62-stream-answer-bound`, whose new checks fail on the code before. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): those scripts, and what is heard when Enter is pressed twice at
   the first of two questions: "Sent: 1, Yes" once, then "Question", the short sound of the Enter that was held
   back, and the second question, and nothing sent for it until Enter is pressed again a moment later.
2. By the maintainer's ear and hands:
   - **the sound of a held key**: a fresh Enter, Escape, Space or typed answer that a question's list or field, or a
     notice that came by itself, holds back now makes the sound of a refusal (`EventKind.Refused`, the edge sound,
     no words), at each press; the kind and its sound are the ones there were, but this moment was given them
     without his ear: whether it stays, and whether it is one sound too many while NVDA reads the question;
   - a key held down: Enter kept down at the first of two questions answers the first and nothing after it, however
     long it stays down, and makes no sound; by hand, since no script can hold a key (the rule is tested on the
     control, `ControlAreaHoldTests`; a notice's part of it, `OverlayPanel.ProcessCmdKey`, is read off the source
     alone and was never played);
   - whether "Not sent: Claude asks something, and its question opens in a moment" is clear when it comes from the
     message field, and whether it is cut off by the question's own "Question" 400 ms later.
3. With a second window and an AI tool: `axkit_open` of an app while the window that is asked is busy for more than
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
3. and 4. axGIT's, taken out: axGIT left the bundle on 2026-12-18, and git keeps them.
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
5. axGIT's, taken out: axGIT left the bundle on 2026-12-18, and git keeps it.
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

The review of axClaude before the release (`docs/axClaude/SPEC.md` D33, "A question answered, and the next that
reads the same"; `docs/axClaude/stream-mode.md` SM-7.3, SM-7.4). Played on the hidden desktop, without NVDA, on
2026-11-27: the stand-in script `62-stream-answer-bound`, which fails on the code before the repair. Still owed:

1. With NVDA listening (`.\nvda-pass.ps1 axClaude`): that script, and that the second of two questions that read the
   same is heard as "Question" and then the question with the second file, nothing of the first left.
2. By the maintainer's ear: whether ", and more" after a command's first words is the right length on every answer,
   and whether "Not sent: Claude asks something, and its question opens in a moment" is clear when it comes from a list.

## Owed: Claude goes on by itself, and Done, over the stream

A turn Claude Code begins by itself says "Claude goes on by itself" (`docs/axClaude/SPEC.md` FR-7.3b, the
maintainer's decision of 2026-11-17), and "Done" comes after the reply (FR-7.2). Heard with NVDA on 2026-11-18 over
Claude Code's screen; over the stream they are held by `StreamModelTests` (the fixtures `background` and `worker`)
and no window script plays them. Still owed, by the maintainer's ear, in a day of ordinary use
(`docs/axClaude/nvda-test-plan.md` section 26, step 19):

1. The line "Claude goes on by itself" when work in the background wakes Claude (a shell or an agent ends and Claude
   Code starts a turn nobody sent): whether the words are right, whether it comes at the right moment (after the
   music starts, before the reply) and never in a turn he sent himself, and whether its switch under Options,
   Announcements is where he would look for it.
2. "Done" and its chime after the last words of a reply, never before them or in the middle of a reply.
3. After an interrupt (Ctrl+I) there is no "Done".
4. axClaude's or axHelp's conversation put away and brought back after a turn ended meanwhile: one "Done" on the way
   back.

## Owed: axClaude over the stream, what a tool printed, choosing a conversation, plan approval (2026-11-26)

Round 2 of the stream's must-build list (`docs/axClaude/stream-mode.md` SM-4.11, SM-8.5, SM-7.7).
Heard with NVDA on 2026-11-26 (94e87522): `57-stream-tool-output`, `58-stream-resume-choice` and `59-stream-plan`
passed with every expected announcement spoken, among the 19 stream scripts (56 goals). Still owed:

1. By the maintainer's ear: whether a long plan is too long to hear as the list's name.
2. With Claude Code itself: a plan approved with auto mode in a real conversation (the stand-in plays the manual
   approval only), and the list of conversations in a folder with many long sessions.

## Owed: axClaude's questions said once, typing in a question's list, a permission question's core (2026-11-26)

Built on the maintainer's asks of 2026-11-26 (`docs/axClaude/SPEC.md` FR-7.4b and D33, Answers) and passing the unit
tests and the stand-in window scripts 35, 40 to 44 and 50 on the runner's desktop. Heard with NVDA on 2026-11-26 in
the full pass (27581744) and the stream pass (94e87522): the scripts of section 12 and of the stream passed with NVDA
speaking "Question" and the focus's reading; the live scripts 12, 48 and 49 passed on a fresh build, the key alone
sent. Still owed, by the maintainer's ear: whether the core makes a permission question's answers too long to move
through, and whether a reply still being read is cut off by "Question" as before. The live script `two-questions` passed the same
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
3. axClaude in daily use: a long streaming reply read with NVDA+A from the top; whether the reading place ever jumps (the time and the line count); speech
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
   go to another program and have Claude ask to run a window's command that acts outside that window (ask it to
   run one through axKit, with AI tools allowed to run commands). The alarm of five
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
for it exists, and heard by the user in a real session.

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
