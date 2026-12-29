---
name: hand-back
description: The last step of a builder's (or writer's) work in its worktree: write the report file with its four sections, run the hand-back check from the worktree's root as one background task, mend what it refuses, and stop only when its last line says "hand-back: ok". Use when the work of a brief is built and tested and the agent is about to report. Never used by the coordinator in the checkout.
---

# Hand back

A builder's work is not done when it is built; it is done when the record says ok, so that the coordinator's bring has something to trust. This skill advises and grants nothing. If the worktree's base is older than `tools\hand-back.ps1`, do the same steps by hand and say so in the report ("hand-back.ps1 not there: steps done by hand").

## Before the check

1. Check the base: `git log -1` shows main's commit named in the brief. Do not merge or rebase; if the base is older, say so in the report and go on.
2. Only the files of the brief's `Files:` line are changed. A file the work needs that is not named is not edited: it goes in the report. Never edit the changelog, the root `CLAUDE.md`, `.claude\settings.json`, `tools\hooks\*`, `.claude\agents` or `.claude\skills`; a proposal goes to the folder the brief names under `%TEMP%\axkit-work\proposals`.
3. No personal data in any file (`PrivacyTests`); no key, passphrase or token anywhere. Never commit, push, merge, or run `tools\item.ps1` against the real list.
4. Run the tests of what you changed, by class: `.\test.ps1 <Project> -Class <words>` (never a bare `dotnet test`), then `.\tools\pages.ps1 -Check`, and every test line `.\tools\touches.ps1 -Changed` prints for your changes. Send each output to a file under `%TEMP%\axkit-work\tooling\<unit>-*.txt` and read its last line and failing lines, not the whole file. After a bare `dotnet build`, `dotnet build-server shutdown`.
5. Window scripts you wrote or changed: each played once, by its file, on the hidden desktop (`dotnet run --project tools\AxAutomate -c Release -- <script> --build`), never a folder and never another app's. A probe never takes the maintainer's foreground.
6. A new test class carries `[Trait("Holds", "<rule id>")]` and an entry in `docs\axKit\planted-faults.json`: a check that cannot fail is not a check; the round's end tries its planted fault.

## The report

7. Write the report with the Write tool to the file the brief's last line names (`%TEMP%\axkit-work\reports\<unit>.md`), so that nothing is lost when a conversation is cleared. At most twelve short lines, then these headed parts, each present even when empty ("none"):
   - `Changed files`
   - `Checks run and results`
   - `Decisions the brief did not make`
   - `Not verified`
   - `Looks wrong, not touched`
   - `Changelog` (one suggested line, "For developers: ...", in the user's words)

## The check

8. From the worktree's root, as one background task (it may wait its turn at the test lock; time limit an hour):
   `.\tools\hand-back.ps1 -Unit <name or unit file> -Report <file>`, as the brief's last line gives it.
   In order it holds: the changed files are the unit's; none is a file the guard keeps; `pages.ps1 -Check`; each test line of `touches.ps1 -Changed`; the lint of changed window scripts and one play of each; notes limits and free script numbers; each new holder's entry in `planted-faults.json` with its proof run (the faults themselves are tried at the round's end, `planted-faults.ps1 -Since`); the report's four sections. It writes the record `%TEMP%\axkit-work\hand-back\<worktree>.json`.
9. Read its last line only: `hand-back: ok`, or `hand-back: refused, <n> to mend`. A refusal lists each failing check; mend that one thing and run it again. Do not weaken a check, edit a file out of your unit to pass, or delete a test.
10. Two tries, then change the approach (`working-process.md` section 12, rule 1): a problem tried twice the same way is not tried a third time. Stop, write what is ruled out in the report under "Not verified", and hand back the refusal as it is; the bring is the second lock and the coordinator decides.
11. Any change after an ok makes the record stale (its state is a hash of the worktree). After a late edit, run the check again.

## Stop

12. Report: the file's twelve lines and the six headed parts, as the final message. The coordinator reads the report whole; do not repeat it in a second channel.
13. Never stop on "ok" you have not seen: the last line of the output file is the answer, not a guess.
