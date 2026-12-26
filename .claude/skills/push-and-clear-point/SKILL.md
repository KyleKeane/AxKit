---
name: push-and-clear-point
description: Push axKit's main with tools\push-and-watch.ps1, read GitHub's build of exactly the pushed commit, mend a red build with the next commit, then check whether a clear point is reached and say it as the report's last line. Use when a chain of commits is ready to push, after a body of work ends, or when the maintainer asks whether he can clear the conversation. Coordinator only.
---

# Push and clear point

The push sends one commit and waits for GitHub's build of that commit (`docs/axKit/working-process.md` section 2 step 6, section 9.4). The clear point tells the maintainer when the assistant's conversation can be cleared without losing anything (`docs/axKit/process.json`, step `clear-point`). This skill advises and grants nothing. A release is a different thing, `.\release.ps1 <version>`, only at his word.

## Before the push

1. `.\tools\session-start.ps1`: fetch; `main` must not be behind `origin/main` (`git pull --ff-only` on main). Act on each line that does not end in ok.
2. `git status` shows nothing left of the work; no stash holds a part of it; no builder runs that would commit meanwhile. Nothing is committed while a push runs.
3. Every commit of the push names its item (the push check holds it). Items for the work are written and done (`write-items` skill); a decision or promise of the turn is an item or an ask.
4. A chain's last commit ran `-Test all` (`bring-and-commit` skill). No full test run is owed otherwise; GitHub's build runs every test at every push.

## The push

5. One tracked background task, never a plain `&`, output to a file whose last line is read:
   `.\tools\push-and-watch.ps1 -Minutes 60`
   It reads HEAD's full id once, pushes exactly that commit through the pre-push hook (the privacy scan of every pushed commit, the quick checks, the packages, the item lines; then the sync of the repositories beside this one), and asks GitHub for that id once a minute.
6. The last line is the answer: `Build of <id>: success <title>` (exit 0); `Build of <id>: failure <title>` or a refused push (exit 1); `No build of <id> after <n> minutes` (exit 2). Say in one short line when it starts and when it ends.
7. A refused push names its check; mend it in a new commit. A red build is mended at once, in a commit of its own, then pushed again; a test never depends on git's version, the account's rights or timing. Never `--no-verify`, never force.
8. After a green build, the window scripts of every app the chain touched, once: `.\tools\window-passes.ps1 -Run` (from a snapshot, as a background task; `.\tools\window-passes.ps1` says what is behind). Where the chain changed what is heard, the pass with NVDA is owed at a time he is away (`.\nvda-pass.ps1 <app>`, after asking him to step away; `.\tools\owed.ps1` prints what is owed).
9. A second look by risk (section 2 step 7) for settings, secrets, trust, the network or a program start.
10. Worktrees and branches of the pushed work: gone, or named in the handoff with the reason. Removing them is typed by hand and only once `main` holds their work; print the names first.

## The clear point

11. All of these hold, read from the repository and the tools, never from memory:
    - nothing runs, a builder included, and nothing runs in the background unsaid;
    - everything is on `main`, pushed, and the build was read green;
    - what he last heard or said is on its items and asks (`.\tools\item.ps1 asks`);
    - the working notes say what comes next, in order (`.\tools\item.ps1 plan -Release <release>`; the handoff's newest line);
    - no question to him is open.
12. Before Clear the conversation is asked for, and before any form that offers a rebuild, read `messageWaits` in `axkit_window_state` of the conversation window. If it says anything but "nothing waits", a queued message of his is answered first; text in the field is his until he sends it. Say that a message waits, send nothing, and ask again once nothing waits.
13. Count what the session used, so the cost is known where it is spent: `.\tools\usage.ps1` (`-Since <time>` from the last clear point). Tokens only.
14. When all hold, the report's last line is exactly:
    `Clear point: you can clear the conversation now.`
    and the assistant asks for axChatCloud's Clear the conversation through `axkit_window_run`: the window's own question in its control area is where he says yes or no; no form of the assistant's own is asked. After his yes the clear runs at the end of the turn. In a window without that command he types `/clear`.
15. When one does not hold, the report says which, in a few short lines. The word that a build is ready for him is never a clear point: the next one is when what he heard in that build is written down.

## Never

- Never push from an unpushed state and call it a clear point; never clear with a builder running.
- Never keep open work in memory or in a reply: it is on an item, an ask or an owed entry.
- Never print a key, passphrase or token; the reports key and signing key stay with `..\axkit-keys`, which this skill does not touch.
