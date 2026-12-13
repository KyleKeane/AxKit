# For your return

The short list of what needs the maintainer: ten entries at most, the ones he meets in daily use first
(`working-process.md` section 11). Rewritten on 2026-12-02 after the audit, which found 121 decisions on this page, more
than anyone reviews; the page before it is in git (`git show fded7faf:docs/axKit/for-your-return.md`). A decision that
does not change what he hears or presses, his privacy or his security is in its commit's message, not here.

## What needs you now

1. **Your decisions of 2026-12-02 are in `road-to-6.md` section 4**: the threat model's sentence; two apps,
   axChatLocal and axChatCloud; axChatLocal pruned; the seals removed; small stages C to E; axKit Tools and the
   sensitive apps; a workflow's consent at its save. Nothing more is asked of you there.
2. **The tests in three layers** (your ask of 2026-12-02): the audit is done and changed nothing. Its numbers and what
   it proposes are on the item "Tests in three layers" and in full in `C:\Temp\axkit-tools\test-inventory.md`. To
   decide: whether the rule for what a change owes may cover the window types and the window base as well as the six
   components, and which of the flagged pieces of the test apparatus may go.
3. **The firewall rule for the llama.cpp server** is now the control for your local model (the watchdog is gone,
   your decision of 2026-12-02), and it was never tried, since my account here is no administrator: in axChatLocal, Session,
   Block the server's traffic, copy the command, run it once as administrator, and tell me whether the local model still
   answers. F7 then says the rule is there.
   **Your own axChatLocal connections**: one kept with `https://127.0.0.1` must be typed again as `http://127.0.0.1`; one to
   another computer of your network now needs https with a certificate Windows trusts (a Tailscale name has one).
4. **axAutomate and Claude Code**: a workflow of yours now starts the real Claude Code only when its `# Needs:` line
   says "Claude Code signed in". If you start axClaude from your own workflows, say so.
   **Claude Code 2.1.334 is on this computer** and was checked on 2026-12-02: over the stream, which is what you use,
   everything passed. Eight checks of the screen mode failed, and since the screen mode goes they are not repaired;
   the record of the checked version stays at 2.1.332 until then (the item "Claude Code 2.1.334").
5. **The seals are gone (your decision of 2026-12-02)**, so these now rest on the settings file alone, with no question
   beyond the first agreement where one existed: the program started as Claude Code (the path in axClaude's and AI
   help's settings), AI help's own settings, the switches of axKit Tools (`mcp.json`), axFile's Open with programs; and
   a line written into the consent file counts as an agreement. That is the plain-data rule you chose; say if any of
   these should ask again.
   **Every yes you give inside an app is now in that one consent file** (your decision of 2026-12-02): the folders
   trusted for Claude Code, the repositories axGIT trusts, axTask's accepted list actions, the accepted files of
   Claude's working folder. Each is asked once more after the update, and Help, About, Licence lists them; that
   list, which now holds paths, is never offered through axKit Tools nor read through them. What you could turn back: AI help keeps
   one yes for the whole working folder; after a change its question says which files are new among them, changed or no
   longer among them since the last yes axKit kept, the two settings files and `.mcp.json` always by name (from a
   plain list beside the agreement, `ai-folder-files.json`, which decides nothing and is believed only
   while it matches the agreement; otherwise the question says it cannot tell and names them all); the file keeps its newest 1,000 agreements of the kinds that can grow, and never drops a first
   connection or an update's terms; a yes that could not be written is said every time, not once. Still missing, on
   an item: a list in a window where each yes can be taken back (today only axClaude's folder has that).
   **How settings are saved changed with it (2026-12-02)**: each change writes its one setting into the file at once,
   and closing a window writes only where the window was; the machinery that merged two windows' settings is gone
   (about 1,000 lines). What you could turn back: the notice "Settings could not be saved" no longer says the system's
   reason (it is in the log). **axClip keeps no history file any more** (your decision of 2026-12-03, "Remove the
   kept file"): Options, Keep history between runs is gone, and a history kept by 5.10.0 is deleted at axClip's
   first start, said once the first time you bring it up: "The kept clipboard history was removed: axClip now keeps
   its history only while it runs." An axClip that starts hidden and is quit before you ever bring it up has removed
   the history without that sentence being heard; and a settings file that axClip cannot read at all is left as it
   is, so a history in such a file stays until you delete `axClip.json` and `axClip.json.bad` yourself (the guide
   and `PRIVACY.md` say both). A test now fails when code is added to axClip that writes a file or logs anything
   but fixed words. Still to discuss for 6.1, on its item: protecting the history while
   it is held in memory. The second look at this found one serious fault, mended the same evening before any release: a window that
   could not read its settings file as it opened could later write its empty lists over the file's. Such a window now
   writes nothing into the file, not even its place, and says "Nothing is saved until the app is started again."; and
   at such a start axChatLocal removes no kept conversation by its age, and a hotkey app leaves Start with Windows as
   it is. And in axClaude, while the settings file cannot be written, a
   forget of a folder's trust says "not forgotten", and a yes starts Claude Code that once.
6. **AI tools are axKit Tools now, a door per app** (your decision of 2026-12-02; all three steps are built).
   **After the update every app starts closed**: axKit menu, axKit Tools, Read on for all apps, once, and Control
   on for all apps if you want that; or app by app. axClip, axPass and axChatLocal open only by Session, Open this window to
   axKit Tools, in their own window, until it closes or hides (your decision of 2026-12-03: the Session menu, since
   Options are kept for all sessions). What you could turn back: Read on for all apps turns control
   off where it was on; a tool can no longer open an axPass or axClip window at all; the sensitive notice starts on
   Read; hiding axClip closes its door without a word; a tool drafts no report in a sensitive app (the draft opens
   in your newest window that is not one of theirs); **axClip stays up while its door is open**, also when
   you go to another program, since a hidden axClip is a closed one and the tool could never read it otherwise (the
   assistant's decision of 2026-12-03, said in the door's notice; you hide it with Escape as always, and that
   closes the door). Kept up it is an ordinary window that the other program covers, never on top of it, so that
   AI help's picture of another program cannot hold your clipboard list (the second look found that it could);
   its hotkey brings it back. Not yet known, and owed a hearing: whether Alt+Tab also reaches it. Built since: every window's title ends in the state of its door ("(axKit Tools: none)", "(axKit Tools: read)" or "(axKit Tools: read and control)"), and every menu, notice and guide says axKit Tools.
   **The lock-down, round 1 of 2 (your direction of 2026-12-03: an AI on the computer is a possibly dangerous
   actor)**: a program through axKit Tools does without a question only what reads a window and what Ctrl+Z undoes
   in it; opening, saving, exporting, starting a program, the clipboard, the network and text sent to a program are
   asked of you or refused; settings, the Options menu, axKit's own folders, `.claude`, `.git`, `.mcp.json` and
   Claude's rule files are never for a tool. What a tool loses, which you could ask back: every Options item (419
   rows of the command list), the commands that open things without a question (now asked), Copy and Cut in a run
   you were not asked about. Its second look found three middling faults, mended the same day (2026-12-03): a path
   spelled another way (a stream, `\\?\`, a share of this computer) slipped past the refusal; axFile's shell operations
   could write a settings file; a refused setting stayed in the window's memory and your next change saved it. What a
   tool lost with the repair: any write into axKit's settings, also in a run you allowed; changing axTask's folders,
   axMCP's servers, axChatLocal's connections and axTerminal's shells; axFile's Favorites and axChatLocal's two Choose
   items; answering a question Claude Code waits on. The closing look then found one serious fault, mended before any
   release: a path written with the prefix `\??\` passed the check, so that one Yes could rename a settings file. Now
   every place a tool opens or writes is judged where Windows really puts it, and any path that is not a plain drive
   path is refused. What a tool lost with it, which you could ask back: every network path, even with your Yes; axTask's
   Top folder commands. One change for you: axFile's Go to folder and Move to folder read
   a relative path in the folder shown. Owed your ear: the points in `nvda-test-record.md`. **Round 2 is built
   (2026-12-03)**: a tool's question says exactly what will be sent, and the tool cannot read that question; a change
   run for a tool in a window behind is said in the axKit window you are in, and **when no axKit window is in front it
   is not done** (so an assistant working while you are in another program, or away, changes nothing in axKit; it
   still reads); axClip's door asks whether to clear the history first; a sensitive window's door closes when Windows
   locks; axPass's copies, axClip's Remove and Clear, axChatLocal's Forget the kept key and Stop the server are never
   for a tool; axPass's entry changes are asked; a tool never reaches a CLAUDE.md in any folder, a file with a second
   name (a hard link) or a link to a network share. What you could turn back: each of these; and the shutting of
   sensitive windows out of screen captures was not built, since Windows Magnifier's lens most likely shows such a
   window black.
   **The second look found that a tool with control could run any menu item through the command palette** (in the
   code since 2026-11-26, never released). Closed on 2026-12-03, and the class with it: the palette, the axKit menu
   and the Window menu are withheld from tools whole. What a tool loses by it, each of which you can ask back: Say
   the status (F9), Ask about this window (Shift+F1), Claude's working folder, the Open windows and Recently closed
   lists, Close all windows, and opening another app from the axKit menu (a tool still opens an app by asking for
   it, which asks that app's door).
   **AI tools are no longer asked about one by one** (your decision of 2026-12-02: the switches are the
   permission). What went with the pairing question, each of which you can ask back: the menu item Forget AI tools
   (nothing is left to forget); the limit on how many calls a tool may make in a minute; the check box in the Turn on
   notice, whose reminder is now a sentence of the notice. Every call is in the log, written by the window that answered
   it, with the program that asked, by its own word and by the name Windows gives; neither is checked. Also gone, by
   the threat model's sentence: the secret between axClaude and Claude Code's helpers, so that any program of your
   Windows account can put a question to an axClaude window or post an event to it (another account cannot, nor a
   sandboxed program of your own account: a window and the helpers talk only to a pipe your own account made at
   ordinary rights; the second look found the sandboxed case open for some hours on 2026-12-02 and it was closed the
   same day, before any release); and the list of reports "written by the form", so that whatever waits in the reports
   folder is sent with the next send you make. Two things the look left for you: the log of axKit Tools has no size limit
   now, and one report that GitHub refuses holds every later report back.

## Owed your ear

7. **The last full NVDA pass ran on 2026-12-04, and both chat apps passed again on 2026-12-06**
   (`nvda-test-record.md`); the next full pass comes before 6.0.0. In the pass of 2026-12-02, 247 of 271
   scripts passed at once, and of the 24 that failed, 19 pass after their repair. It found one real fault, made the
   same day by the fix of the Tab that selected everything and never released: a conversation held its new lines four
   seconds after the focus moved into it; fixed and heard right. Left: three scripts of the screen mode, which goes,
   and two of the test runner's. **One thing it showed, which you decided on 2026-12-02**: a notice holds Enter, Escape
   and Space for a second after it appears, also a notice you opened yourself from a menu (Help, Keyboard shortcuts;
   About; Turn on AI tools). Your decision: a notice you opened yourself takes its keys as soon as the key that
   opened it is let go, with no timed wait; a notice that appears on its own keeps the hold. Not built yet: it is in release 6.1 by
   your sorting of 2026-12-05 (the item "Notices: one the user opened himself").
8. **A fast run of arrows** in a list or a question's answers: the item you land on is said last (your report).
   **The moves and the keys that moved**: Alt+Up and Alt+Down in axDown, in lists (axTask, axFile's Favorites, axMedia's
   queue) and in axJSON; in axDown a move that would change what the text means is refused with why. axMedia's speed is
   Ctrl+U and Ctrl+Shift+U; axJSON's Choose a value is Ctrl+P, next and previous value Ctrl+D and Ctrl+Shift+D, Add a
   member Ctrl+M. axTask's new Review due items is Ctrl+D (your target dates of 2026-12-02; owed your ear: the level
   and "2 items are due" heard as one). In a JSON file Ctrl+Up and Ctrl+Down go by value: NVDA may read its own line as well.
9. **Text fields**: Ctrl+Up and Ctrl+Down by whole line, Alt+Enter a new line after the paragraph, Alt+Shift+Enter at
   the document's end, and no jump at the edge when word wrap is off. **Your report of the Tab that selected
   everything is fixed** in the one shared field: Tab out and back, and the cursor is where you left it. One thing to
   decide by ear: in a form, a field that holds a value is no longer selected when you Tab into it (it was, the first
   time); a form opened on a field, a field reached by its key and a notice's field still select their value on
   purpose. Say if those should stop too, or if Tab into a form's field should select again.
10. **axChatLocal**: F7 says whether the server listens on this computer alone and whether Windows Firewall blocks its
    outgoing traffic; a kept conversation opens on the connection you are using, with no question. And once by hand:
    Session, Connections, rename a connection and type the new name the moment the form opens: in the NVDA pass the
    first letters typed in that first fraction of a second did not arrive, twice, and the cause was not found.
