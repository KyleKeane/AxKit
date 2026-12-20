# For your return

The short list of what needs the maintainer: ten entries at most, the ones he meets in daily use first
(`working-process.md` section 11). Rewritten on 2026-12-20, after midnight, for his rebuild: what is new to hear
comes first. The page before it is in git (`git show f5710500:docs/axKit/for-your-return.md`). A decision that does
not change what he hears or presses, his privacy or his security is in its commit's message, not here.

## New to hear after the rebuild

1. **The first press of a hotkey after a hidden start is spoken** (axStart, axClip, axHelp, axTemplate). The mend
   of the morning was half of it: the pass with NVDA still heard nothing at the first press, as you had said. NVDA
   takes the focus of the search field only while its window is in front or on top of every program, and drops it
   for good when not. The window is now put on top and shown first, and made the one in front after: silent
   before, spoken eight runs of eight now. For your ear: the first press after a real sign-in. Whether this was
   also why your keys once went to axTerminal is not known; that item stays open.
2. **The last word after quick arrows is the row you landed on**, your report from a question's answers. Two
   causes were found in the lists' shared code with the window held busy, and both are mended: the list's own
   words for a held-up key ended the run of keys too early, and a pause was counted while the window stood still.
   The script that failed twice passes five runs of five. For your ear: a long conversation, where it happened to
   you. If a wrong last word is still heard, say so: the next step is known.
3. **Selecting is heard**, in the eight list apps (axFile, axTask, axPass, axMCP, axAutomate, axMedia, axProcess,
   axTemplate), with the three sounds you chose by ear: two small clicks going up as a row is selected, the same
   two going down as it is deselected, one small click as you arrive on a row that is selected. The first build
   played the arriving click and the favorite's bell before Space's own two clicks; the pass with NVDA found it
   and it was mended before you heard it. First drafts in your daily use: say when one is too much or too little.
4. **axFile: Ctrl+Space makes a favorite**, of the entry you are on or of the selected entries; Ctrl+D is no longer
   a key of axFile. **Alt+D opens Go to folder**, beside F12: the field holds the full path of the folder you are
   in, selected, and NVDA reads it as it opens. The bell also plays when a folder is shown and the row you land on
   is a favorite, and in Go to folder a favorite says "favorite" after its name. Alt+Right in the path field says
   "Music, folder", without its place among the matches.
5. **axChatCloud, a question that arrives while you type**, as you asked. It waits: its sound and "Question
   waiting", "Permission request waiting" or "Approval waiting". Enter opens it and sends nothing yet; your message
   is sent by itself once you have answered. If the question ends another way you hear "Message not sent, still
   in the field". F7 or Ctrl+Q opens it too, and then your text stays for your own Enter. The switch is Claude
   Code, Questions, Questions wait while I type, on at first. A question's own lines are rows above its answers,
   so the arrows read it line by line. And **axTemplate's New template from the text** (Ctrl+Shift+Right bracket)
   opens as its form alone, titled "Template from your text".

## What the pass with NVDA found

6. **Every script of every app ran with NVDA on the last build of the day** (`main` f5710500, in two halves while
   you were away): 288 of 289 passed, 1946 goals and checks. The one failure is not steady, about four runs of
   ten: in axMCP, a Tab sent after a server's stop did nothing. I chased it with a diagnostic build: the key never
   reached axMCP's window, so NVDA or Windows took it on the way, and no code of the window is at fault; which of
   the two is not known. For your ear, when you are in axMCP: stop a server (Ctrl+Shift+S), Left to the top, Tab,
   a few times, and say if Tab ever does nothing. One more thing was seen once and never again: Enter in axFile's
   Filter refused within a second of the notice opening. Both are items; the record is `nvda-test-record.md`.

## Decided by me while you were away, yours to turn back

7. **A second key of a command that takes a path** is named in the closed list of axKit Tools (`ToolDoorTests`):
   Alt+D, the same command as F12; a command reached by a key alone has no menu entry, so axKit Tools cannot run
   it. And **axPass forgets one more thing at a lock**: the key of the row the selection was on, which is an
   entry's group and title. No path showed it; axPass's guard of every field of the window found it.

## The foundation, as you asked on leaving

8. **What is now held by code, not by care**: no app builds a control of its own (six places named, each to go
   with the component library); a builder's prompt is printed by a tool; a release is a recorded checklist that
   `release.ps1` enforces; `touches.ps1` names the tests of every app whose tests name a changed shared type;
   `open-work.ps1 -Release` lists the open items commits already name (35 of the 60 open items of 6.1: the sweep
   is mine, before 6.1); `health.ps1` counts the drift of app code from the shared code at every push; a note's
   time comes from the clock. **Four checks wait for your yes**, since each is an edit of a protected file: the
   commit step refusing a list of tests that misses a project the change owes, and running the classes that read
   the repository first; a commit to settings, secrets, trust or the network naming its second reader; a commit
   that changes code without a changelog line saying why.
9. **The component library** is planned in `plan.md` ("The component library", release 6.5): a closed list of
   components, each with a contract, a bench where it is proved alone and heard once by you, every app a
   composition written in `components.json`, and every workflow step checked against its component without a
   window. The workflow library stays whole, for help and for automation. Nothing of it is built before 6.5; its
   first step, the count of every control against the candidates, is in the inventory of 6.2.

## Still yours

10. **Decisions, one sitting each when you want them**: the names after Ember (Spark, Kindling, Flame, Blaze,
    Rise); `road-to-6.md` cut to its sections 4 and 5; whether `inventory.md` misses a group of questions; whether
    axFile's menus are wanted as a trial at the end of 6.1; the six decisions of the local axHelp
    (`local-help.md` section 8). **At your word**: the rehearsal of the release checklist
    (`.\release.ps1 -Rehearse 6.1.0`, not run); full permission and the yes for a session, switched on nowhere and
    never by me; `docs/axKit/event-record.md` to read and send, or to say it is not wanted; the signed scope of
    the outside report; the finished builder worktrees and the old branches, removed by a named list; in
    axChatLocal Install llama.cpp now, Download the model and Block the server's traffic. Everything only your
    ear can settle is one list, `tools\owed.ps1`.
