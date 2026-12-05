# axGIT NVDA test plan

The files for this plan are in `manual_tests/axGIT`, made and reset by `.\manual_tests\prepare.ps1 axgit`; its `_main.md` says which folder or file each section uses.

Run with NVDA before a release, on a repository with a remote (the axKit repository itself does), after `scripts to run-individual-apps\run-axGIT.ps1 C:\path\to\repo` (or `.\run.ps1 -App git <repo>`). Make a scratch change first: edit a file, create a new one. Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/axGIT/SPEC.md` (AG-n.m).

## 1. Start (AG-1, AG-2)

1. Start axGIT on the repository for the first time: the question "Run git in this repository?" comes first (every repository is asked once, AG-1.6, section 6). Alt+T (after the second of the hold): "Trusted"; NVDA reads "<folder name> - axGIT window", then "Changes, 2 files list, Modified <file>, unstaged, 1 of 2" (or similar). Nothing else is spoken. The next start on it shows no question.
2. Down Arrow: the next item, nothing else. Tab: "Details, edit, read only", empty. Shift+Tab: the list, the same item as before. F6: the details again; Ctrl+Tab: the list.
3. NVDA+End: the status bar: "main · no upstream · 2 changed, 0 staged" in a repository without a remote (or the branch's state: "up to date", "2 ahead"), then the path.
4. Alt+1 while the Changes list shows: "Changes, 2 files". Alt+2: "Log, 200 commits list, <hash> <date> <author>: <subject>, 1 of 200". Alt+3: "Branches, N list, <branch>, current, …". Alt+1: back to Changes on the item you had. No menu opens and Windows makes no sound for Alt and the number; the menu bar stays closed when Alt is let go.
4a. The menus (bundle AX-9.1, AX-9.11): Alt, then Right along the bar: Session, Actions, Navigation, Context, Options, Window, axKit, Help. In Changes on a file, Shift+F10: Context opens on "Show diff Enter" and NVDA reads it; Escape. Alt+2, Shift+F10: "Show the commit Enter"; Alt+3, Shift+F10: "Switch to branch Enter". The Applications key does the same.
4a. In the Log (Alt+2), Space: the edge sound, since only files are selected; Delete: "A commit is not removed here"; Ctrl+Shift+S: "For the files of Changes: Alt+1"; the list stays.
4b. The levels (AG-2.2, since 2026-11-22): in Changes, Left: "<repository>, 3 lists, Changes, N files"; Left again: the edge sound. Down, Right: "Log, N commits. <commit>". Backspace: "<repository>, 3 lists, Log, N commits". Up, Enter: "Changes, N files. <the file it was left on>". Right on a file: the edge sound.
5. Start axGIT on a folder that is not a repository: "Not a git repository" notice naming the folder; Enter closes it; the title is "axGIT"; Ctrl+O opens the folder picker. With a repository open, Ctrl+O on a folder outside any repository: the same notice, and the repository stays open, its title unchanged.
6. Alt+F4 closes the window without a question.
7. A repository with a hook of its own (`manual_tests/axGIT/scratch-repository-with-a-hook`, made by `prepare.ps1 axgit`): opening it asks the one question, as any repository; Trust: "Trusted", and the Changes list comes; Ctrl+K shows the hook (section 7).

## 2. From and to the other windows (AG-1.4)

1. In axChatCloud on the repository, Alt+S, I: "Show current folder in submenu", Down: "File Explorer" (no key since 2026-11-26), Down: "axTerminal", Down: "axGIT"; Enter: a new axGIT window on the repository, focused.
2. Alt+W, O: the open windows, the axChatCloud window first; Enter goes back to it. Alt+W, O again, the axGIT window first now.
3. In axDown on a file of the repository, Alt+S, I, G: axGIT on the repository that holds the file.
4. In axGIT, Alt+S, I: "File Explorer" and "axChatCloud"; Enter on axChatCloud: a new axChatCloud on the repository.
5. In the Changes list on a `.md` file, Ctrl+E: axDown opens it; on a `.json` file, axJSON.

## 3. Changes (AG-3)

1. On an unstaged file, Ctrl+Shift+S: "Staged <path>"; Up or Down and back: the row reads "…, staged". Ctrl+Shift+S again: "<path> is already staged". Ctrl+Shift+U: "Unstaged <path>"; again: "<path> is not staged". NVDA+End: the staged count changed.
1a. Space on a file: "Selected", the row reads "…, selected"; Shift+Down takes the next; NVDA+End: "2 selected" after the counts. Ctrl+Shift+S: "Staged 2 files", both rows read "…, staged, selected"; again: "Nothing to stage among the 2 selected files". Ctrl+Shift+U: "Unstaged 2 files". Escape: "None selected".
2. Enter on a changed file: "Diff of <path>, N lines" and the focus in the details on its first line ("diff --git …"); Down Arrow reads the lines; a line with a plus is an addition. Ctrl+Tab: the list, the same item.
3. Enter on the untracked file: the details hold "Untracked file, N lines" and the file's text.
4. Actions, Stage all: "Staged all"; every row reads "…, staged". Actions, Unstage all: "Unstaged all".
5. Ctrl+Enter with nothing staged: "Nothing staged. Ctrl+Shift+S stages the selected files", no notice. Ctrl+Shift+S on a file, Ctrl+Enter: the notice "Commit 1 staged file" with the field "Message"; Enter on the empty field: the notice stays and says "Type the commit message"; Ctrl+Shift+S then Ctrl+Enter at once: "Working…" while the stage runs; type "Test commit", Enter: "Committed <hash>"; the Changes list no longer has the file; Alt+2: the commit is first in the log.
6. Edit a tracked file, F5: "Refreshed: Changes, 1 file"; on it, Delete: the notice "Discard the changes to <path>?" with Discard and Cancel; Escape: nothing happens; Delete, Enter: "Discarded <path>", the item is gone. On the untracked file, Delete: "Untracked file: delete it in File Explorer".
6a. Edit the tracked file again, F5, Ctrl+A: "2 selected". Delete: the notice "Discard the changes to 1 file?" with the path and "Left alone: 1 untracked file, which File Explorer deletes."; Enter: nothing is discarded, since Cancel is the default; Delete, Alt+D: "Discarded <path>", and nothing is selected.
7. Ctrl+S anywhere: "Nothing to save here. Ctrl+Shift+S stages, Ctrl+Enter commits".

## 4. Log and branches (AG-4, AG-5)

1. Alt+2, Enter on the first commit: "Commit <hash>, N lines", the focus in the details on "commit <full hash>"; Down Arrow reads the author, the date, the message and the files. Ctrl+Tab: the list.
2. Alt+3: the branches; the current one reads "…, current". Enter on it: "Already on <name>". Enter on another: "Switched to <name>"; NVDA+End: the status bar names it; Alt+1: the Changes of that branch. Switch back.
3. Ctrl+N: the notice "New branch" with the field "Name"; type "scratch-test", Enter: "Switched to scratch-test"; Alt+3 lists it as current. Switch back to the branch you had (Enter on it) and delete the test branch in a terminal (`git branch -d scratch-test`).
4. By ear with a remote on a server (the scripts' remote is a folder, from which axGIT fetches nothing and to which it pushes nothing since the one look at the allow-list, section 9; the script checks those refusals): Ctrl+R: the status bar says "Working: fetch…" (F9), then "Fetched". Ctrl+L: "Pulled" or "Already up to date". Ctrl+P: a commit to push, "Pushed"; nothing to push, "Pushed" too. With the network off, Ctrl+R: the notice "Fetch failed" with git's message.
5. By ear with a remote on a server: press Ctrl+R and at once Ctrl+L: "Working…" for the second; the first finishes on its own.

## 5. Text, notices, the Window, axKit and Help menus (AG-2.4, AG-6)

1. In the details after a diff, Ctrl+F: the Find notice; type a word from the diff, Enter: the match selected in the details and read; F3: the next, and after the last match the first again; a word with no match: "Not found". Ctrl+Home, Page Down: a screen down; Ctrl+Down: the next paragraph.
2. Ctrl+Plus: "Text size 13" (or the next size); Ctrl+Minus back. Options, Text, Windows text size: "Windows text size".
3. Help, Keyboard shortcuts: the notice; Escape closes it. F1: the command palette, Down reads the rules of the keys;
   Escape. Help, User guide: this guide; Escape.
4. Alt+W: the Window menu with Open windows, Recently closed, Close all windows, Say the status (F9: the status bar is said); Alt+H: Help with Command palette, Keyboard shortcuts, User guide, the resources, Send a report, Your reports, Diagnostics (Test a key and Copy diagnostics), Check for updates and About; Alt+K: the axKit menu with Apps, Access layers, Claude and AI tools; Alt+O: Options, ending after a separator with Theme, Open the sounds folder, Edit app keys file, Check for updates at start and Keep a log of events. About, Version: "axKit <version>" and axGIT named among the apps.
5. Help, Diagnostics, Copy diagnostics: "Copied diagnostics"; paste somewhere: the versions, the repository and the log's end.
6. Close the window and start axGIT without a folder: it opens on the same repository (the last one); Session, Open recent repository lists it as "1. <name> (<path>)".

## 6. The question (AG-1.6, AG-1.6a, AG-8.1a)

The runner's scripts are `tests/scripts/axGIT/07-the-question.txt` (1 to 4, 6) and `10-trust-shown.txt` (5, 7). The trust notices of the reviews of 2026-11-27 to 2026-11-30, and their steps here, went with the prune of 2026-11-30 (SPEC AG-1.6).

1. A repository opened for the first time: the notice "Run git in this repository?" comes before anything else, and NVDA reads its text: the folder, then "Its settings can point git at files on other computers, and on Windows reaching one can hand that computer your sign-in hash. axGIT never runs this repository's hooks, and opens it only when every setting it holds is one axGIT knows to be harmless; Repository hooks shows any other." Tab: "Trust"; Tab: "Cancel".
2. Escape (Cancel): "Not opened"; the status bar says "No repository", and no list comes.
3. Opened again, Enter (after the second of the hold), Trust, the answer the list starts on: "Trusted", then the Changes list.
4. Closed and opened again: no question, the Changes list at once.
5. The repository moved aside in a console and a new one made at the same path: the question comes again.
6. The consent file written over by hand (an axGIT line of `%APPDATA%\AxKit\consent.json` taken out): opening that repository asks the question again; no Settings notice comes: the file is plain data and is read as it stands (bundle AX-5.6, AX-11.5a). With `consent.json` read-only, Trust: "Your yes could not be remembered: the consent file could not be written. It counts this once, and you are asked again next time.", the repository opens, and the next opening asks again.
7. A folder whose `.git` has a HEAD that is no reference (`garbage`), inside a repository with a hook: the question comes; Trust: the notice "Repository not opened" with git's words ("not a git repository"); the repository above is not opened and its hook does not run.
8. By ear: a repository on a USB stick formatted FAT32 or exFAT: trusted, it opens; closed and opened again: the question comes again. A repository opened through a share (`\\localhost\C$\...`): no question, the notice "Repository not opened", "axGIT does not open a repository on another computer: its files can change between axGIT's check and git's command. Use it in axTerminal."
9. By ear, after the update: a repository trusted in an earlier version of axGIT is asked once more, with no notice about its settings.

## 7. No hook runs; a setting axGIT does not know stops it; Repository hooks (AG-1.6b to AG-1.6d)

The runner's scripts are `tests/scripts/axGIT/07-the-question.txt` (1) and `09-repository-hooks.txt` (2 to 6).

1. A repository whose `.git/hooks/pre-commit` would stop every commit (`exit 1`): trusted, a file staged and committed with Ctrl+Enter: "Committed <hash>. axGIT did not run the pre-commit hook; Repository hooks shows it."; the next commit says "Committed <hash>" alone.
2. A repository with a setting axGIT does not know (`git config filter.x.clean "sh ./tools/clean.sh"`): trusted, the notice "Repository not opened" reads "axGIT does not open this repository: its settings hold filter.x.clean that axGIT does not know. Repository hooks shows them; you can use the repository in axTerminal."; Enter closes it; the status bar says "Status not read"; F5 says the same words. Ctrl+K: "Repository hooks, N lines", the focus in the details on "Repository hooks of <path>"; Down: "This is the repository's own code and the settings axGIT does not know. axGIT checked none of it and runs none of it."; further down the hooks folder, each hook with its event, path and text, and the setting, "Setting filter.x.clean, which axGIT does not know", with its value and the file it came from; Ctrl+T on its value: "filter.x.clean is a setting: axGIT types no command for it".
3. On the first line, Ctrl+T: "The caret is on no hook or setting: move to one in the details first".
4. Ctrl+F, a word of the hook's text, Enter; Ctrl+T: the notice "Open it in axTerminal?" reads the command, "git hook run pre-commit", that it is the repository's code, not axKit's, that axKit checked nothing of it, and that axTerminal types it and does not send it; Escape closes it and nothing opens.
5. By ear: the same, Enter (Open in axTerminal): "pre-commit is in axTerminal's command field, not sent"; an axTerminal window opens in the repository's folder, its command field named "Command, put here by another program and not sent…" with `git hook run pre-commit` in it; nothing runs until Enter there.
6. Session, Save repository hooks as text: "Saved to <path>"; the file in Documents\axKit\axGIT holds the same text.
7. By ear: a repository with a submodule (`git submodule add`): Stage all says "Staged all" and leaves the submodule out; Space on the submodule's row in Changes, Ctrl+Shift+S: "axGIT stages no submodule: git would run it with its own settings. Stage it in axTerminal."

## 8. The reviews of 2026-11-27 (AG-5.4a)

1. Enter on an untracked file of several megabytes: the details come at once, "Untracked file, the first N lines", and end with "(cut after 200 KB)".
2. With a remote whose push address is on another server (`git remote set-url --push origin <address>`): Push asks "Before axGIT connects to <that server>", not the fetch address's.
3. By ear, with a real remote: Ctrl+R the first time says "Connecting to <server>; if Git asks you to sign in…" and then "Fetched".
4. By ear, with git and Git LFS: a repository with LFS files, trusted, after Enter on another branch: the LFS files are pointer files (Enter on one in Changes after a change shows the three lines of the pointer), and nothing is fetched; Ctrl+P in a repository where `git lfs install` ran: "Push not started: this repository's pre-push hook is Git LFS's".
5. By ear, with a real remote on a port of its own (an ssh address with the port 2222 after its host): the first Ctrl+R says "Connecting to host, port 2222; …".

## 9. What does not start (AG-5.4 to AG-5.4c)

The runner's script is `tests/scripts/axGIT/08-settings-and-servers.txt` (1 to 6).

1. With HEAD on no branch (`git checkout --detach`): Ctrl+P: "Push not started", "HEAD is on no branch (detached), and axGIT pushes a branch."
2. With `git config branch.<branch>.remote https://example.invalid/x.git`: Ctrl+R shows the notice "Fetch not started", which says Git could not say where the remote leads, and ends "Nothing was sent and nothing was fetched."; Enter closes it.
3. A remote whose address is `c:nul` (`git remote add origin c:nul`): Ctrl+R shows "Fetch not started", "The remote origin has an address axGIT does not read: c:nul.", and which forms it reads.
4. A remote that is a folder (`git init --bare ../mirror.git`, the remote set to `../mirror.git`): Ctrl+P shows "Push not started", "This remote is a folder; push to it in a terminal. Nothing was sent."; nothing arrives there. Ctrl+R and Ctrl+L show "Fetch not started" and "Pull not started", "axGIT fetches only from a server: fetch from a folder in axTerminal. Nothing was fetched." (section 4's script, `04-log-branches.txt`).
5. A branch that follows the repository itself (`git config branch.main.remote .`) with no branch to follow: Ctrl+L shows "Pull not started", "This branch follows no branch of a remote, so there is nothing named to pull."
6. A branch that follows a branch of another name (`git config branch.main.merge refs/heads/other` with an upstream): Ctrl+P shows "Push not started", "This branch follows a branch of another name, other".
