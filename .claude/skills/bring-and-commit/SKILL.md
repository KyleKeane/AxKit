---
name: bring-and-commit
description: Bring a builder's finished work from its worktree into the checkout with tools\bring.ps1 and commit it with tools\commit.ps1, in axKit's order (report read, bring, notes and numbers settled, changelog line, item line, tests of what changed). Use when a builder's report has arrived and its work is to come to main, or a chain of several brings is to be committed. Coordinator only.
---

# Bring and commit

Nothing of a builder's comes to `main` another way (`docs/axKit/working-process.md` section 2, steps 4 and 5). This skill advises and grants nothing. The checkout is the coordinator's; the guard asks the maintainer about the files it keeps, and a Claude Code refusal of a commit is said to him plainly.

## Before the bring

1. Read the builder's report whole, then the diff of the risky files (`git -C <worktree> diff <base>`). Each line under "Looks wrong, not touched" and each thing left out becomes an item or is dropped with its reason (`write-items` skill).
2. The record. The builder has run `hand-back.ps1`; its record is `%TEMP%\axkit-work\hand-back\<worktree>.json`, ok only when its state is the worktree's now (`Test-HandBack <worktree>` in `tools\hand-back-record.ps1` says so). Once `bring.ps1` holds the gate it refuses a worktree whose record is not ok, and `-NoHandBack <why>` passes it with the why kept in the bring's record; until then, look at the record yourself and say a missing one in the report.
3. The checkout is clean (`git status`; the bring exits 2 on a dirty checkout). A checkout dirty only with run records (the window record) is committed first by its own commit.
4. Decide the order of a chain before the first bring: each with its body file ready; two pieces that share a file stand next to each other.

## The bring

5. Look first, which changes nothing: `.\tools\bring.ps1 <worktree> -Look`. It names the files the guard keeps and what the commit will meet.
6. Bring: `.\tools\bring.ps1 <worktree> -Item <words of the item's title>`. The work is staged on `main`, not committed. Every file the guard keeps is left out and named with its row: one the maintainer's waits for him as an ask (`item.ps1 ask`); one the coordinator's own (`CHANGELOG.md`, the root `CLAUDE.md`) is made again by hand after its change is read. Conflicts in the pages and in lists both sides added to are settled by the script and named with how; any other stops it, the files named. `git cherry-pick --abort` takes back all that was brought; `.\tools\bring.ps1 <worktree> -TakeBack` takes the last bring out before it is committed.
7. Read the end: "What the commit will meet" names each notes file over NotesTests' limit (split it before the commit) and each window script whose number another script of its folder has (renumber). A line "owed" names the window run the commit owes.

## The documents the builder may not touch

8. The CHANGELOG line, in the user's words, from the report's "Changelog" part: edit `CHANGELOG.md` with the Edit tool (CR LF in that file). The return page's entry for every decision the maintainer could turn back. The items (`write-items` skill). A behaviour change updates the spec in the same commit.

## The commit

9. Write the body to a file with the Write tool (UTF-8, under `%TEMP%\axkit-work\body-<name>.txt`), naming what was found and fixed.
10. One call, as a background task with a time limit of an hour, its output to a file whose last line is read:
    `.\tools\commit.ps1 -Subject '<app>: <what, imperative>' -BodyFile <file> -Item '<words of the item>' -All -Pages -Test <apps> -By '<this session's model, as its attribution names it>'`
    - Exactly one of `-Item`, `-ItemDone '<words>'` (the commit that finishes the item) or `-ItemNone '<reason>'`.
    - `-Pages` writes the generated pages again and runs the quick checks before the tests.
    - `-Class <words>` adds the test classes of the one script changed, `-Slow` the slow set.
    - A test project `touches.ps1` names for the files and `-Test` lacks is refused unless `-TestsLeftOut '<why>'` (one of a chain: its last commit runs every test project).
    - A change at a `Security rule SR-n` or `Outside call` line needs `-SecondReader '<who>'` or `'none, <why>'`.
    - A change of an app's code with no CHANGELOG.md change needs `-NoChangelog '<why>'`.
    - A commit of documents alone runs the tests of axKit by itself.
11. A chain: each commit runs the projects of its own code and names the rest with `-TestsLeftOut`; the last commit of the chain is `-Test all`; then one push (`push-and-clear-point` skill), then once the window scripts of every app the chain touched (`.\tools\window-passes.ps1 -Run`, from a snapshot, so the checkout may move on beside it).
12. After the commit: `git status` shows nothing left of the work and no stash holds a part of it. Keep a bring's worktree until `main` holds its work, then say the removal as a list of names; removing worktrees and branches is typed by hand.

## If it fails

- A failing step ends the script with exit 1 and its failing lines (cut to 220 characters) and nothing is staged or committed. Mend and run again; do not use `--no-verify` or bypass signing.
- Two tries, then change the approach (section 12 rule 1): write what is ruled out on the item and make the failure name its own cause.
- A side finding is an item at once and is not fixed in this round.
- Never print, paste or commit a key, passphrase, token, e-mail address or account path.
