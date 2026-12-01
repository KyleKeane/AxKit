# axGIT user guide

**axGIT, access layer for Git.** axGIT only shows what Git does and passes your commands to it; Git, which you install, does the work, and a fetch, pull or push reaches the server your repository's remote names, under its terms. Before axGIT first runs Git, and before the first fetch, pull or push to each server, it shows a short reminder with a check box (the servers are the ones Git itself says it would use: for a push, every address the push goes to, which may be another remote or another address than a fetch uses; axGIT's fetch, pull and push do not go into submodules, whose servers these reminders do not name): you confirm that axGIT is only an access layer and that following those terms is up to you. Help, About, Licence has these reminders and what you agreed to.

axGIT is a git manager for one repository, made for screen reader users. One window shows one repository: a list of its changed files, its log or its branches, a text with the details of what you pick, and a status bar with the branch. Everything it does, it does with the git program you already have, so its messages are git's own.

## Install

axGIT is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry `axKit axGIT`, a console command `axGIT`, and axGIT in the `Open with axKit` submenu when you right-click a folder in File Explorer. You also need git itself, from https://git-scm.com; if it is missing, axGIT says so when it starts.

## Start

- From axClaude: Session, Show current folder in, axGIT (Alt+S, I, G). axGIT opens on the repository that holds the project folder.
- From axDown or axJSON: Session, Show current file in, axGIT (Alt+S, I, G). axGIT opens on the repository that holds the file.
- From the Start menu, `axKit axGIT`, or the console: `axgit C:\my\project`. Without a folder, axGIT opens the last repository you had, or asks for one with Session, Open repository (Ctrl+O).
- To go back: Alt+W, O lists the open axKit windows, most recent first, so Alt+W, O, 1 is the window you came from. From axGIT, Session, Show current repository in, axClaude opens a new axClaude on the repository, axTerminal a shell there, axFile the folder's files, and File Explorer shows the folder.

The window is named after the repository's folder, then axGIT, then the folder's full path: "myproject, axGIT, C:\src\myproject".

A repository can name programs of its own that git runs, hooks for example, and files git reads on another computer. So the first time you open a repository, axGIT runs no git in it and asks you one question, under the repository's folder:

"Run git in this repository? Its settings can point git at files on other computers, and on Windows reaching one can hand that computer your sign-in hash. axGIT never runs this repository's hooks, and opens it only when every setting it holds is one axGIT knows to be harmless; Repository hooks shows any other."

Trust, the first answer, opens the repository; Cancel opens nothing ("Not opened"), and no git has run in it. axGIT remembers your answer for that folder and that repository: another repository put in the same folder, a clone you made again for example, is asked about as a new one. A repository on a drive that gives its folders no lasting identity (a USB stick formatted FAT32 or exFAT, for example) is asked about every time you open it. A repository on another computer, a share or a network drive, is not opened at all and nothing is asked: "axGIT does not open a repository on another computer: its files can change between axGIT's check and git's command. Use it in axTerminal." The same holds when its git folder, or a settings file of its own, lies on another computer. axGIT needs Git 2.44 or later; with an older Git it runs no command and says so, since an older Git fetches what a partial clone left out by itself. A repository you trusted in an earlier version of axGIT is asked about once more.

From then on, before each command axGIT asks git for the repository's settings, and runs every git command with none of the repository's hooks. It works on a repository only while every setting of the repository's own is one it knows to be harmless: what git itself writes when you clone, make a branch, add a remote, a submodule or a work tree, or set up Git LFS, the line ends, and the few settings axGIT overrides on every run anyway. Any other setting of the repository's (an include of another settings file, a filter, a diff driver, an ssh command, a credential helper, a proxy, a hook of the settings, a name and address of the repository's own, links checked out as links, anything axGIT does not know) stops it; set your name and address in your own settings, `git config --global`, where they stay yours: the repository's window opens with its lists empty, a notice says "axGIT does not open this repository: its settings hold include.path that axGIT does not know. Repository hooks shows them; you can use the repository in axTerminal.", and every command says the same until that setting is gone. Session, Show current repository in, axTerminal opens a terminal there. Your own settings stay as they are: your credential helper, your ssh command, your pager, Git LFS. When a command that changes the repository would have run a hook, its announcement says so once: "Committed 1a2b3c4. axGIT did not run the pre-commit hook; Repository hooks shows it." git still reads the files and places the repository's settings and its index name, which can be on another computer; that is what the question warns of.

Session, Repository hooks (Ctrl+K) shows in the details what axGIT does not run and does not know: first that this is the repository's own code, which axGIT checked none of; then the hooks folder git names, each hook in it with its event, its path and its whole text (a file that is not text is named with its size), each hook of the settings with its command, and each setting of the repository's that axGIT does not know, with its value and the file it comes from. It says "Nothing" only when there is neither a hook nor such a setting. It works also in a repository axGIT does not open. Session, Save repository hooks as text saves the same text in Documents\axKit\axGIT and says where. To run a hook yourself, put the caret in its part of the details and press Ctrl+T, Open in axTerminal: a question shows the exact command and says it is the repository's code, not checked by axKit; Open in axTerminal opens axTerminal in the repository's folder with the command typed in its field and not sent. Read it there, and press Enter only if you want to run it. A hook is typed as `git hook run <event>`, git's own way to run the hooks of an event. A setting has no command: how git uses one depends on its name.

axGIT does not go into submodules: their own changes are not shown in Changes, a stage leaves them out (stage a submodule's new commit in axTerminal), and a switch, a fetch, a pull and a push stay in the repository you opened. Open a submodule as a repository of its own to work in it. When git itself refuses a repository, one another account owns for example, it is not opened, with git's words: "Repository not opened". axGIT never runs git's automatic tidying of a repository (its maintenance); git in a console does.

Git LFS files are neither fetched nor sent by axGIT: after a switch or a pull they stay small pointer files, so run `git lfs pull` in a terminal to fetch them. A push in a repository set up for Git LFS does not start ("Push not started: this repository's pre-push hook is Git LFS's", which axGIT does not run): push it in axTerminal, where Git LFS sends the files. In a repository cloned without all of its objects (a partial clone), git does not fetch a missing one by itself: a command that needs one says Git's own error, and a fetch or a pull brings what is missing.

## The three lists

A repository has three lists here, and the list at the top of the window shows one of them at a time. The window starts inside Changes. Left, or Backspace, goes up to the repository, where the three lists are three rows, each with its count; Right, or Enter, on one goes into it. Alt+1, Alt+2 and Alt+3 go straight into a list from anywhere. It works like the lists of axTask.

- **Changes** (Alt+1): one item per changed file, "Modified src/Foo.cs, unstaged". The last words say whether the file is staged for the next commit, unstaged, or both; a new file not yet in git reads "Untracked", a file in conflict after a merge reads "Conflict".
- **Log** (Alt+2): the last 200 commits, "3a1f2c0 2026-10-18 Kyle: Release 2.11.0".
- **Branches** (Alt+3): your branches, "main, current, origin/main, 1 ahead".

Up and Down move through the rows and nothing happens until you press a key. Type the start of a row to jump to it; the same letter again goes to the next one, and Shift with a letter goes backwards. Pressing a list's key while that list already shows says its name again, so you always know where you are. F5 reads the list again after you changed something outside axGIT.

Under the list is the details text, which Tab, Ctrl+Tab or F6 reach. It holds the last thing you asked to see: a diff, a commit, or what git answered. Arrow keys read it line by line; Ctrl+F finds text in it; Page Up and Page Down move a screen; Ctrl+Up and Ctrl+Down move by line, and Ctrl+Shift+Up and Ctrl+Shift+Down by paragraph. In the list, Ctrl+F finds a line of the list instead, and F3 and Shift+F3 go to the next and previous one.

## Changes

- **Ctrl+Shift+S** stages the file you are on, and **Ctrl+Shift+U** unstages it; axGIT says "Staged src/Foo.cs". (Until now Space did both. Space selects now, as in axFile and axTask.)
- **Space** selects the file you are on, and deselects it again; a selected file reads ", selected", and the status bar counts them. Shift+Down and Shift+Up select as you move, Shift+Space selects from the nearest selected file to this one, Ctrl+A selects every file, Ctrl+Shift+A or Escape deselects all. With files selected, Ctrl+Shift+S and Ctrl+Shift+U act on all of them, "Staged 3 files", and the selection stays, so Ctrl+Enter can commit them next. Actions, Stage all and Unstage all do every file without selecting.
- **Enter** shows the file's diff in the details and puts you on its first line, so Down Arrow reads it. Lines starting with a plus were added, with a minus removed. Ctrl+Tab goes back to the list. For a new file, the details show the file itself.
- **Ctrl+E** opens the file in axDown, or axJSON for a `.json` file.
- **Delete** discards the changes to a file after a question; they cannot be brought back. A new, untracked file is not deleted from axGIT. With files selected, Delete asks once for all of them and names each; there Cancel is the default, so Enter keeps everything and Alt+D discards.
- **Ctrl+Enter** commits what is staged: a notice asks for the message, Enter commits, and axGIT says "Committed" with the commit's short hash. With nothing staged it says so instead.

## Log

Enter on a commit shows its message and the list of files it changed, in the details.

## Branches

Enter on a branch switches to it. Actions, New branch (Ctrl+N) asks for a name and switches to the new branch. Fetch (Ctrl+R), Pull (Ctrl+L) and Push (Ctrl+P) talk to the remote; axGIT says "Fetched", "Pulled" or "Pushed", and when git refuses, its whole answer comes as a notice you can read. The status bar says "Working" while one of them runs; the window stays usable.

Before the first time one of them reaches a server, axGIT asks you about that server by name, and the command then goes to the remote it asked about and to no other: a fetch and a pull to the remote your branch follows (origin when it follows none), a push to the remote your branch is pushed to. When an address gives a port, axGIT says it, "Connecting to example.com, port 2222". When Git cannot say where a remote leads (a remote Git does not know, an address axGIT does not read, HEAD on no branch for a push), nothing runs, and a notice, "Fetch not started" for example, says why. axGIT reads an address of https, http, ssh or git, the form user@host:path, a share, or a path on your computer; a host written with letters outside ASCII is read only in its punycode form, the one that starts with xn--. A repository whose own settings send the connection through a proxy is not opened at all, since a proxy is not a setting axGIT knows to be harmless.

A fetch brings the remote's branches and nothing else, and a pull the branch yours follows; a branch that follows none is not pulled ("Pull not started"). A push sends the branch you are on to the branch of the same name, and nothing else. A branch that follows a branch of another name is not pushed ("Push not started: this branch follows a branch of another name"); push it in a terminal. axGIT pushes only to a server: a remote that is a folder on your computer, a share, or the repository itself is another repository, whose own programs a push would run there, so the push does not start ("Push not started: this remote is a folder; push to it in a terminal"). A fetch and a pull come from a server alone too: Git reads a folder's repository with its own transport, and what it reads there can lie on another computer, so a fetch or a pull from a folder or a share does not start ("Fetch not started: axGIT fetches only from a server: fetch from a folder in axTerminal"). A branch that follows another branch of the same repository is pulled as before. No fetch, pull or push follows a redirect to another server, also where your own settings for that address say to, and no fetch reaches a bundle server your settings name.

axGIT does not merge, rebase or resolve conflicts. For those, use the terminal or ask Claude in axClaude; axGIT shows you the result.

## Menus

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
- **Session**: Exit (Alt+F4); Open in axTerminal (Ctrl+T); Open repository (Ctrl+O); Refresh (F5); Repository hooks (Ctrl+K); Save repository hooks as text; Show current repository in (axClaude, access layer for Claude Code, axFile, axTerminal, access layer for your shell, File Explorer).
- **Actions**: Commit (Ctrl+Enter); Deselect all (Ctrl+Shift+A); Fetch (Ctrl+R); New branch (Ctrl+N); Pull (Ctrl+L); Push (Ctrl+P); Select all files (Ctrl+A); Stage (Ctrl+Shift+S); Stage all; Unstage (Ctrl+Shift+U); Unstage all.
- **Navigation**: Branches (Alt+3); Changes (Alt+1); Log (Alt+2); Up to the repository (Left).
- **Context**: Discard changes (Delete); Open file in editor (Ctrl+E); Select or deselect (Space); Select to here (Shift+Space); Show diff (Enter); Stage (Ctrl+Shift+S); Unstage (Ctrl+Shift+U).
- **Options**: Check for updates at start; Edit app keys file; Filter; Keep a log of events; Open the sounds folder; Developer (Open settings file); Sort by (Name, The list's own order); Text (Entry sounds, Font, Larger text (Ctrl+Plus), Say new line, Smaller text (Ctrl+Minus), Sound on headings, Windows text size); Theme (Edit theme file, Reload theme, Theme on).
- Keys without a menu item: Ctrl+Delete (Clear the filter); Delete (Delete); Ctrl+F (Find in the list); Ctrl+F (Find in the text); F3 (Find next); F3 (Find next in the text); Shift+F3 (Find previous); Shift+F3 (Find previous in the text); Ctrl+Page Up (First item of the section); Right (Into the list); Ctrl+Page Down (Last item of the section); Alt+Down (Move the item down); Alt+Page Down (Move the item to the bottom of its section); Alt+Page Up (Move the item to the top of its section); Alt+Up (Move the item up); Shift+Alt+Down (Move the section down); Shift+Alt+Page Up (Move the section first); Shift+Alt+Page Down (Move the section last); Shift+Alt+Up (Move the section up); Ctrl+Shift+Down (Next section); Enter (Open); Ctrl+Shift+Up (Previous section); Ctrl+A (Select all); Shift+Home (Select to the first file); Shift+End (Select to the last file); Shift+Down (Select to the next file); Shift+Up (Select to the previous file); Ctrl+Tab (Switch between the list and the text); Shift+F10 (The Context menu); Tab (To the list); Tab (To the text); Left (Up a level).
- **Window**, **axKit** and **Help**: the menus of the bundle, the same in every axKit window; the axKit guide describes them, and F1, the command palette, lists every key and command. Options ends with the settings of all of axKit.
<!-- end of the menus -->

## Settings

Everything you change is kept in `%APPDATA%\AxKit\axGIT.json`: the font and text size, the update check and the recent repositories. Options, Developer, Open settings file opens it in axJSON.

The repositories you told axGIT to run git in (`trusted`) are sealed in that file: they decide whether git runs in a repository without the question, so they count only as axGIT wrote them. If you change them in the file by hand, or another program does, axGIT keeps none, keeps your other settings, and says once: "The repositories you told axGIT to run git in were changed outside axKit and are not used: axGIT asks again before it runs git in any of them." The file as it was found is kept beside it, with `.changed` at the end of its name (`axGIT.json.changed`). The seal's key is kept by Windows for your account; a program running as you could ask Windows for it, so the seal protects against a file changed by another program or by hand, a profile copied or synced from another computer, and an AI tool writing files, and not against a program that sets out to forge it.

## Updates

axGIT checks for a newer axKit when it starts and offers it in a notice; the Help menu has Check for updates at any time. One update brings every app of axKit up to date.

## If something goes wrong

axGIT's log is `%LOCALAPPDATA%\AxKit\logs\axGIT.log`; Help, Diagnostics, Copy diagnostics copies its end with the versions, for a bug report. "Git was not found" means git is neither in Git for Windows' folder under Program Files nor in a folder of your PATH on this computer: install it from https://git-scm.com and start axGIT again. "Not a git repository" means the folder you gave is not inside one; Open repository (Ctrl+O) takes another.

## About axGIT

axGIT is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), GNU AGPL 3 licence. The Help menu's About names the version and the licence.

## Disclaimer

axGIT runs git for you and shows what it answers; a command that changes the repository (discard, commit, switch, push) does what git does, and git's own safeguards apply. Keep a terminal for what axGIT does not offer.
