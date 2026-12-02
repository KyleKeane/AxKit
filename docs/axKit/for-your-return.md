# For your return

The short list of what needs the maintainer: ten entries at most, the ones he meets in daily use first
(`working-process.md` section 11). Rewritten on 2026-12-02 after the audit, which found 121 decisions on this page, more
than anyone reviews; the page before it is in git (`git show fded7faf:docs/axKit/for-your-return.md`). A decision that
does not change what he hears or presses, his privacy or his security is in its commit's message, not here.

## What needs you now

1. **Your decisions of 2026-12-02 are in `road-to-6.md` section 4**: the threat model's sentence; two apps,
   axChatLocal and axChatCloud; axChatLocal pruned; the seals removed; small stages C to E. Nothing more is asked of you
   there.
2. **Use axClaude for your real work.** Since 2026-12-01 every new axClaude window runs Claude Code over its stream;
   Options, "Feed axClaude from the screen (the way back)" brings the screen back for the next window. Tell me what is
   missing or odd: this is the gate before the screen is deleted.
3. **The capture add-on for NVDA** is version 0.2.0 in the repository (`tools/nvda-capture`): copy it into NVDA's add-on
   folder and restart NVDA, so that the full NVDA pass can run while you are away. Nothing has been heard by NVDA since
   2026-11-26.
4. **The firewall rule for the llama.cpp server** is now the control for your local model (the watchdog is gone,
   your decision of 2026-12-02), and it was never tried, since my account here is no administrator: in axChatLocal, Session,
   Block the server's traffic, copy the command, run it once as administrator, and tell me whether the local model still
   answers. F7 then says the rule is there.
   **Your own axChatLocal connections**: one kept with `https://127.0.0.1` must be typed again as `http://127.0.0.1`; one to
   another computer of your network now needs https with a certificate Windows trusts (a Tailscale name has one).
5. **axAutomate and Claude Code**: a workflow of yours now starts the real Claude Code only when its `# Needs:` line
   says "Claude Code signed in". If you start axClaude from your own workflows, say so.

6. **The seals are gone (your decision of 2026-12-02)**, so these now rest on the settings file alone, with no question
   beyond the first agreement where one existed: the program started as Claude Code (the path in axClaude's and AI
   help's settings), axFile's Open with programs, the repositories axGIT trusts, the folders trusted for Claude Code,
   axTask's accepted list actions, the accepted files of Claude's working folder; and a line written into the consent
   file counts as an agreement. That is the plain-data rule you chose; say if any of these should ask again.
   The AI tools' pipe now answers any program of your account; the two switches hold in each window, but the pairing
   question and the log sit in the broker. I am moving the log to the window so that every call is logged whoever asks.

## Owed your ear (each is new since 2026-11-26)

6. **A fast run of arrows** in a list or a question's answers: the item you land on is said last (your report).
7. **The moves**: Alt+Up and Alt+Down in axDown, in lists (axTask, axFile's Favorites, axMedia's queue) and in axJSON;
   in axDown a move that would change what the text means is refused with why.
8. **Keys that moved**: axMedia's speed is Ctrl+U and Ctrl+Shift+U; axJSON's Choose a value is Ctrl+P, next and
   previous value Ctrl+D and Ctrl+Shift+D, Add a member Ctrl+M. In a JSON file Ctrl+Up and Ctrl+Down go by value: NVDA
   may read its own line as well.
9. **Text fields**: Ctrl+Up and Ctrl+Down by whole line, Alt+Enter a new line after the paragraph, Alt+Shift+Enter at
   the document's end, and no jump at the edge when word wrap is off.
10. **axChatLocal**: F7 says whether the server listens on this computer alone and whether Windows Firewall blocks its
    outgoing traffic; a kept conversation opens on the connection you are using, with no question.
