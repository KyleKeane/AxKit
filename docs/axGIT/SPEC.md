# axGIT — Specification

axGIT is the fourth app of the axKit bundle (`docs/axKit/SPEC.md`): a git manager for one repository, for a blind
developer who uses the NVDA screen reader. Built 2026-10-18 and released in axKit 2.12.0; the whole test plan passed under NVDA on
2026-10-22 (the record: `docs/axKit/nvda-test-record.md`); what each release brought is section 8. The document is kept
in step with the code (a behaviour change updates it in the same commit).
Requirements are numbered `AG-n.m` and decisions `AG-Dn`; the bundle's rules, AX-7 (accessibility), AX-8 (keys) and
AX-9 (the Window, axKit and Help menus), are cited by number and not repeated. In axGIT's code and documents, "SPEC.md" means this file.

## 1. Summary

An **access layer** for Git (bundle AX-11, 2026-10-29): titled "axGIT, access layer for Git"; before Git first runs, the consent notice (AX-11.4); before the first fetch, pull or push to each server (the host of every address git would use for that command, AG-5.4a, `AxGit.Core/GitRemote`), the consent for that server, and the first time a window reaches a server after it, the sign-in line (AX-11.6).

A developer who works in axChatCloud and axDown wants to know the state of the repository under them and to act on it
without a terminal: which files changed, what changed in one of them, stage some, commit with a message, look at the
log, switch a branch, pull and push. axGIT opens one repository in one window, named after it. The window is one list
that shows one of the repository's three lists (Changes, Log, Branches), one read-only text for details (a diff, a
commit), a status bar with the branch, and the bundle's notices for the commit message and every question. It is
a navigator, as axTask's and axProcess's (AG-2.2): the three lists are rows of the repository's level, the window
starts inside Changes, Space selects files, and staging, unstaging and discarding act on the selected files. Everything is the
`git` program the user already has: axGIT runs it and reads its output, and reimplements nothing (AG-D2).

The window is reached from the other windows: axChatCloud's Session → Show current folder in ▸ axGIT and the editors'
File → Show current file in ▸ axGIT open axGIT on the repository that holds the folder or file, and axGIT's Repository
→ Show current repository in ▸ sends the user back to axChatCloud on the repository, to axTerminal, to axFile or to File
Explorer; a changed file
opens in the editor for its type (AG-1.4, AG-D1).

## 2. Goals and non-goals

- **G1 The daily set, streamlined.** Status, diff, stage and unstage, discard, commit, log and a commit's details,
  branches with switch and new, fetch, pull, push. Conflicts are shown as what they are and left to the terminal or to
  Claude (AG-D4).
- **G2 Native controls only.** A list box, a read-only edit control, a status bar, the bundle's notices (AX-7.1). No
  tree, no grid, no colours that carry meaning.
- **G3 Nothing spoken unprompted** (AX-7.3; axChatCloud D26): arrows explore, a key acts, and the result is one
  announcement. The focus moves by itself only to the details text after Enter on a file or a commit, which is the
  user's own command to read it.
- **G4 git as it is.** Every action is one git command with its own messages; axGIT adds no state of its own beyond
  the recent repositories and the window.
- **Non-goals.** Merge and rebase, stashes, tags, remotes management, submodules, interactive hunks, conflict
  resolution, a history graph, credentials (git's own helpers do that; a prompt that git would show in a terminal
  fails here and is reported). Several repositories in one window.

## 3. Scenarios

1. In axChatCloud on a project, Alt+S, I, G: axGIT opens on the repository, the Changes list focused: "Changes, 3 files.
   Modified src/Foo.cs, unstaged, 1 of 3". Ctrl+Shift+S: "Staged src/Foo.cs". Ctrl+Enter, type the message, Enter:
   "Committed 3a1f2c0". Alt+W, O, 1 back to axChatCloud.
2. Enter on a changed file: the diff in the details text, the focus on its first line; Down Arrow reads it line by
   line; Ctrl+Tab back to the list.
3. Alt+2: "Log, 200 commits. 3a1f2c0 2026-10-18 Kyle: Release 2.11.0, 1 of 200". Enter: the commit's files and
   message in the details.
4. Alt+3: "Branches, 2. main, current, origin/main, 1 ahead". Down, Enter on `axkit`: "Switched to axkit". Ctrl+P:
   "Pushed".
5. In axDown on `docs/plan.md`, Alt+F, I, G: axGIT on the repository that holds the file. Alt+1 shows it among the
   changes if it changed.

## 4. Functional requirements

### AG-1 Launch

- AG-1.1 `AxKit.exe git [<folder or file>]`; the console command `axGIT`; the Start menu entry "axKit axGIT"; axGIT under
  "Open with axKit" on folders in File Explorer (AX-2.3). A folder or file given alone to `AxKit.exe` still means axChatCloud or an editor
  (AX-1.2); axGIT is always named by its verb.
- AG-1.2 The repository is the one that holds the path, found by axKit's own code going up from the folder (or the
  file's folder): the first folder that holds a `.git` (AG-1.6a; `git rev-parse --show-toplevel` until the review's fourth pass). Without a path, the last repository opened, or none: the window opens with "No repository" and Open
  repository… (Ctrl+O), the Windows folder picker, which resolves the chosen folder the same way. A folder in no
  repository gives the notice "Not a git repository" naming the folder; a repository already open stays open behind
  the notice (until 2026-10-23 it was dropped first). A recent repository that is not on a drive of this computer is
  not looked at during the start (bundle AX-9.5a): the newest one on this computer opens, or none, and when the last
  repository was on the network the window says "<path> is on the network and was not opened at start; Open recent
  opens it." A path given, and one chosen from Open recent repository, is looked at off the window's thread.
- AG-1.3 `AxGitApp.Run(args)` is the entry point (AX-1.7): `Log.UseApp("axGIT")`, the crash handling, `--help` and
  `--version`, the settings (`axGIT.json`), then `GitForm`.
- AG-1.4 **To and from the other windows.** axChatCloud's Session → Show current folder in ▸ **axGIT** starts axGIT on
  the project folder (axChatCloud FR-8.2); axDown's and axJSON's File → Show current file in ▸ **axGIT** on the file
  (axDown AD-4.1). Each is a new window, a new process (`WindowMenu.Start`), found again in the Window menu's Open windows
  (AX-9.3). From axGIT, Repository → Show current repository in ▸ **File Explorer** (no key; Ctrl+W until 2026-11-26; "Folder missing" when the repository's folder is gone, bundle AX-9.10), ▸ **axChatCloud**
  (a new axChatCloud on the repository's folder), ▸ **axTerminal** (a shell there, docs/axTerminal/SPEC.md AT-1.5) and
  ▸ **axFile** (the folder listed, docs/axFile/SPEC.md AF-1.3), and Changes → **Open file in editor** (Ctrl+E) opens
  the selected file in axJSON for `.json` and axDown otherwise.
- AG-1.5b **Git 2.44 or later** (the one look at the allow-list, 2026-11-30, H3; `GitRunner.Oldest`,
  `GitRunner.VersionOf`). Before the first command in a window axGIT asks git its version (`git --version`, once,
  kept for the program once it runs; an older one is asked again at the next command, so that an update takes at
  once), and with an older git, or one that names no version, no command runs, the opening first:
  "axGIT needs Git 2.44 or later, and this one says git version 2.43.0: an older git fetches what a partial clone
  left out by itself, without asking. Update Git, or use the repository in axTerminal." (`GitTrust.TooOld`, after
  git's own line), in the notice "Repository not opened". 2.44 is the first git that knows `GIT_NO_LAZY_FETCH`
  (AG-5.4a): an older one fetched a missing object of a partial clone from the remote on a status or a diff.
- AG-1.5a When git is missing (neither on the PATH nor in Program Files, `GitRunner.Program`), its notice offers
  Install Git now (bundle AX-2.9) and, once git is there, opens the repository.
- AG-1.5 Git itself: `git.exe` in Git for Windows' install folder (`Git\cmd` under Program Files or Program Files
  (x86), which only an administrator can write), and only when it is not there in the PATH's full folders that are
  on a drive of this computer, never the current folder and never a share (`GitRunner.Program`,
  `SystemPrograms.Installed`; bundle AX-11.5 and `repairs.md` R-70, 2026-11-16: the agreement is for Git by its
  name, so a `git.exe` put earlier in the PATH must not be what runs; until then the PATH came first; the tests
  point it at a fake `git.cmd` for the output, the timeout and the open pipe),
  run with `-C <repository>`, `--git-dir=<the git folder git opened at the answer>` and `--work-tree=<repository>`
  (the review's fifth pass, P1: git works on the repository it opened and looks for none of its own; AG-1.6b),
  `-c core.quotepath=false`, `-c color.ui=never`, `-c core.fsmonitor=false`,
  `-c protocol.ext.allow=never` (security audit S-1, S-2), diffs and `show` with `--no-ext-diff --no-textconv`,
  `GIT_TERMINAL_PROMPT=0`, `GIT_CEILING_DIRECTORIES` the folder above the repository, none of git's variables that
  name a repository's folders (`GIT_DIR`, `GIT_WORK_TREE`, `GIT_COMMON_DIR`, `GIT_INDEX_FILE`,
  `GIT_OBJECT_DIRECTORY`, `GIT_ALTERNATE_OBJECT_DIRECTORIES`, `GIT_NAMESPACE`) from the environment axKit was started
  with, nor `GIT_CONFIG` (the one look at the allow-list, 2026-11-30, H1: with it git's list of settings, the
  question before each command, held that one file and none of the repository's, while every other command read
  them all; `GIT_CONFIG_GLOBAL` and `GIT_CONFIG_SYSTEM` stay, the user's own files, and a file they name inside the
  repository counts as the repository's, AG-1.6b), and UTF-8 output; one command at a time, on a background task, never on the UI thread
  (AX-7.5), with a timeout (60 seconds, 10 minutes for fetch, pull and push). A command stopped at its timeout
  failed, whatever it had printed until then (the review of 2026-11-27: until then what it had printed was thrown
  away, and a run that git had finished, with a program it started still holding its output open, was a success
  with no output, so that a status read that way showed no changes): the notice has git's own complaint, then "git
  did not finish within 60 seconds and was stopped." A command git finished while a program it started (a signing
  agent, a hook's daemon) held its output open until the timeout is git's own result, with its exit code and what
  it printed; a list (the status, the log, the branches) is not read from such a run, since the other program may
  have written into the same output, and the failure says "git finished, but a program it started kept its output
  open until the time limit." When `git` is not found, the notice
  **Git was not found** says where to get it (git-scm.com) and the window stays with every command disabled.
- AG-1.6 **The question, and git's own answer** (the maintainer's decision of 2026-11-30, which pruned twelve review
  rounds back to this; security audit S-2 of 2026-10-24 first). A repository that arrives with its `.git` folder (an
  archive, a USB stick, a share, a clone) can name programs git runs (a file monitor, diff and filter drivers, hooks,
  an ssh command, a credential helper) and files git reads on another computer. From 2026-11-24 to 2026-11-29 axGIT
  read the repository's settings files, paths and shell syntax itself before it trusted one, and every look of twelve
  rounds found another form git reads that axGIT misread. So axGIT no longer imitates git: it **asks git**, **runs
  none of the repository's hooks**, and **works on a repository only while every setting of its own is one axGIT
  knows to be harmless** (the one look at the prune, 2026-11-30: the prune's table of git's program keys, a list of
  what is forbidden, missed a Git LFS extension, a submodule's diff, a bundle server and an address resolution of the
  repository's, as AG-1.6c of before the prune had said such a list always would; so the list is of what is
  allowed, and anything else stops). It shows the rest, and the user uses it only by their own action, in axTerminal.
  - **The question.** On opening a repository axGIT has not been told to use, axGIT runs no git in it and reads
    nothing but whether the folder holds a `.git` (AG-1.6a). It asks once, a notice with Trust and Cancel, the list
    starting on Trust (the bundle's rule of 2026-11-27: a question starts on its confirming answer), its words from the
    one table (`GitTrust.QuestionTitle`, `GitTrust.QuestionText`), under the repository's folder:
    "Run git in this repository? Its settings can point git at files on other computers, and on Windows reaching one can hand that computer your sign-in hash. axGIT never runs this repository's hooks, and opens it only when every setting it holds is one axGIT knows to be harmless; Repository hooks shows any other."
    Cancel says "Not opened" and runs nothing. Trust opens the repository (AG-1.6b).
  - **What is kept.** The answer is kept by the repository's path and the identity of its `.git` entry
    (`FolderIdentity`: the file system, the volume's serial number and the 128-bit file ID, and whether it lies on
    another computer), as an agreement in the bundle's consent file since 2026-12-02 (`GitTrust.Keep`, AG-8.1a,
    bundle AX-11.5a), and nothing else: asked again when either
    changes (another clone at the same path). A drive whose identities do not last (anything but NTFS and ReFS on
    this computer) keeps no answer: such a repository is asked about at every opening. A repository on another
    computer is not opened at all, and nothing is asked (AG-1.6f). The trusts of a file of before the prune, kept with a mark of what axGIT's own reading found,
    are dropped: each repository is asked once more.
  - **The guarantee**, for the next look: before the question axGIT runs no git in the repository; after it, every
    git process axGIT starts runs no hook, and none starts but git's own questions (its settings, its git folder,
    its hooks folder) while a setting of the repository's own scopes, as git itself reports them, is not on the list
    of settings known to be harmless (AG-1.6b); the user uses the repository otherwise only by their own action in
    axTerminal, after seeing what it holds; and no command runs in a repository whose folder, git folder, common
    folder or settings file of its own lies on another computer (AG-1.6f), nor with a git older than 2.44 (AG-1.5b).
    What it does not promise: what git reaches while it reads the settings and the places they and its index name
    (an include or a work tree on a share) at the opening, before it is refused; that is what the question says,
    and what the user answers.
- AG-1.6a **Before the question** (`GitSession.RootOf`, `GitSession.IdentityOf`). The repository is the first folder
  going up from the path that holds a `.git` entry (a folder, a file or a link, by its own attributes alone); none for a
  path inside a `.git` folder. The identity of that entry is read through `RepositoryFiles.Identity` (a handle opened
  for its attributes alone, never through a link), off the window's thread. Nothing else is opened, and no git runs:
  whether git takes that `.git` for a repository is git's to say, after the question. Every command of the session is
  refused until then with "axGIT runs no git in this repository until you say it may." (`GitSession.NotOpened`).
- AG-1.6b **Every git process after it** (`GitSession`; `GitTrust`). One place starts git, `GitSession.GitAsync`
  (`RepositoryFilesTests` holds that nothing else in axGIT starts a process of git's).
  - The first, at the answer (`GitSession.OpenAsync`): git, finding the repository from the root alone (so that its
    check of who owns a repository, `safe.directory`, holds), is asked for its settings and then which git folder and
    common folder it opens (`rev-parse --absolute-git-dir --path-format=absolute --git-common-dir`); when it does not
    open the repository, git's own words say why ("Repository
    not opened") and nothing more runs in it. Every later run names that folder and the root as the work tree.
  - Before each command axGIT asks git for its settings, `git config --list --show-scope --show-origin -z`
    (`GitRemote.SettingsArguments`; it runs no program and no hook). When git cannot list them (a settings file it
    cannot parse), the command does not run, and its failure is git's words.
  - **The allow-list** (`GitTrust.Known`, `GitTrust.Unknown`; the one look at the prune, 2026-11-30). Every setting
    of that answer whose scope is not the user's or the command's (`GitTrust.UserScopes`: system, global, command; so
    local, worktree, what their includes bring, and any scope git may name later), and every setting read from a file
    inside the repository's work tree, git folder or common folder whatever its scope (`GitTrust.OfRepository`; the
    one look at the allow-list, H1: a global or system file the user's `GIT_CONFIG_GLOBAL` or `GIT_CONFIG_SYSTEM`
    names there is the repository's, whose content a pull can change), must be on the list of settings
    known to be harmless, each with its reason; otherwise the command does not run, and the window says, the words of
    the one table (`GitTrust.NotOpenedFor`): "axGIT does not open this repository: its settings hold include.path
    that axGIT does not know. Repository hooks shows them; you can use the repository in axTerminal." The same check
    runs right after git opened the repository, so that the opening itself says it: the window holds the repository
    (its title, Repository hooks, Show current repository in axTerminal), reads none of its lists, shows that notice,
    "Repository not opened", and every command is refused with the same words until the setting is gone. On the list,
    58 entries (a star for a middle part): what `git init`, `git clone` (a partial one among them), a branch that
    follows a remote, `git remote add`, `git submodule add`, `git worktree add` and `git lfs install --local` write
    (each tried with git 2.53 and Git LFS 3.7.1), the line ends and the caches, the notes of GitHub's gh and Visual
    Studio Code; `core.symlinks` only as `false`, as `git init` writes it on Windows (a link checked out as a link
    can lead git to another computer); the settings whose effect every run overrides (`core.hooksPath`, since every
    run's hooks folder is empty; `core.worktree`, since every run names the work tree; `core.fsmonitor`,
    `core.unsetenvvars`, `core.quotepath`, `color.ui`, `maintenance.auto`, `gc.auto`, `http.followRedirects`,
    `submodule.recurse`); and Git LFS's own filter, `filter.lfs.clean`, `smudge`, `process` and `required`, only
    with the values Git LFS itself writes (`git-lfs clean -- %f` and the rest): the program the user installed. An
    entry with a value is compared as git compares names, the section and the variable in any case and the middle
    part exactly (`filter.LFS.clean` is another filter's). Nothing else that names a program, no address but a
    remote's own (which the reminder names before it is reached, AG-5.4a), no file outside the repository; never
    `include.path` or `includeIf.*.path`, since what an include brings can change between the question and the
    command. The one look at the allow-list (2026-11-30) took out the repository's own hooks of the settings
    (`hook.*.command`, `hook.*.event`, `hook.*.enabled`: no everyday tool writes them, and their safety rested on a
    git that knows the switch turning them off) and the user's name and address (`user.name`, `user.email`: what a
    commit carries is the user's own setting): a repository that sets them is not opened, and Repository hooks shows
    them. The defence of every run below still turns off a hook of the user's own settings.
  - From that answer every git process carries, through the environment (`GIT_CONFIG_COUNT`, which a name with an
    equals sign cannot defeat), no hook (`GitTrust.NoHooks`): the hooks folder an empty folder of axKit's own
    (`%LOCALAPPDATA%\AxKit\axGIT-no-hooks`, emptied before each run), every event of git's list (`GitTrust.HookNames`,
    the fixture `githooks.txt`) off by `hook.<event>.enabled=false` (the switch of git 2.54 and later; git 2.53 knows
    no hooks of the settings), and each `hook.<name>` git listed off by its own two switches. The user's global and
    system settings are theirs and are never touched: their pager, ssh command, credential helper and Git LFS stay in
    force.
  - **The defence on every run**, for the user's own settings too (`GitRunner.Command`): `diff.submodule=short` (a
    diff of a submodule is its two commits; `diff` started git in the submodule with its own `diff.external`),
    `status.submoduleSummary=false`, and `fetch.bundleURI=` (empty: a fetch reaches no bundle server besides the
    remote).
  - The reads keep `--no-optional-locks` (a status), `--no-ext-diff` and `--no-textconv` (a diff, a commit shown).
  - git goes into no submodule by itself: a submodule's settings are its own, which the question does not list.
    Every run has `submodule.recurse=false`; the status and a diff `--ignore-submodules=dirty` (a submodule's own
    uncommitted changes are not shown; it opens as a repository of its own); a switch and a new branch `--quiet` (a
    switch that reports local changes looks into every submodule, tried with git 2.53); fetch, pull and push
    `--no-recurse-submodules` (AG-5.4); and a stage leaves every submodule out by its path (`GitTexts.WithoutSubmodules`,
    from `git ls-files --stage`: git add looks into every submodule whatever the settings say). A stage of submodules
    alone is not made: "axGIT stages no submodule: git would run it with its own settings. Stage it in axTerminal."
  - Removed with the prune (2026-11-30), so that no later reader looks for them: the scan of the repository's files
    before trust (`GitTrustScan` with its reading, risks and risk kinds, and the notice's lists of them), the marks
    and hashes of what was trusted, the positive list of value forms (`FormOf`), the strict reading of the index
    (`GitIndex`), `RepositoryFiles`' checks of links, short names, device names and the cloud on the way to a path,
    the hooks set aside, the programs of the work tree set aside, the check before and after every command, and the
    identities of the git folders inside. Their tests went with them. With the one look at it (2026-11-30): the
    prune's own reset of the repository's programs (`GitTrust.Resets` with its table of git's program keys,
    `ProgramKeys`, and its fixture `program-keys.txt`), the user's programs and credential helpers given back after
    it, the program settings of Repository hooks with the shell command Open in axTerminal typed for them, and the
    program names of the sentence after a command.
- AG-1.6c **Said at the command.** When a command that changes the repository runs where git listed a hook for one
  of its events (a file of the hooks folder git names, or a `hook.<name>` of the settings), the result says once, in
  one sentence of the one table, that axGIT did not run it, naming it, and that Repository hooks shows it:
  "Committed 1a2b3c4. axGIT did not run the pre-commit hook; Repository hooks shows it." Once: each name is said the first time in a
  window for the repository open (`GitTrust.NotRun`, `GitTrust.Skipped`, `GitResult.Skipped`). A push in a
  repository whose pre-push hook is Git LFS's does not start, "Push not started", since its LFS files would not be
  sent (`GitSession.LfsPushRefusedAsync`, D7).
- AG-1.6d **Repository hooks** (Session → Repository hooks, Ctrl+K; `RepositoryHooks`). One plain text in the
  details, the focus there, read whatever the settings hold (in a repository axGIT does not open too): a first line
  that this is the repository's own code and the settings axGIT does not know, which axGIT checked none of and runs
  none of; the hooks folder as git names it (`git rev-parse --path-format=absolute --git-path hooks`, asked without
  the empty folder; said when it is not there, is a link axGIT does not follow, or is on another computer, a place
  axGIT does not read); then each hook of that folder (a file named as one of git's events, or with `.exe` after it)
  with its event, its path and its whole text up to 64 KB, every unseen character written out (a file that is not
  text, by a zero byte in its first 8,000, is named with its size and never shown; a link is not read through); each
  hook of the settings git listed, with its events, its command and the file git read it from; and each setting of
  the repository's own scopes that axGIT does not know (AG-1.6b), with its value and that file ("Setting
  include.path, which axGIT does not know"). It says "Nothing: ..." (`GitTrust.ReportEmpty`) only when there is
  neither a hook nor such a setting (until the one look at the prune it said so in a repository whose settings named
  a program the prune's table did not know). **Save repository hooks as text** writes
  the same text, read again, as a .txt file of its own in `Documents\axKit\axGIT` (bundle AX-5.11), "<folder>
  repository hooks <date> <time>.txt", and says its path. **Open in axTerminal** (Ctrl+T), with the caret in a hook's
  part of that text, asks once: its title "Open it in axTerminal?", its text the exact command, that it is
  the repository's code, not axKit's, that axKit checked nothing of it, and that axTerminal types it into its field
  and does not send it (`GitTrust.OpenText`), the list starting on Open in axTerminal; on yes a new axTerminal window
  in the repository's folder with the command typed in its field and not sent (axTerminal's AT-1.5a, `--command` with
  each part an argument of its own, which axTerminal quotes for its shell): `git hook run <event>`, git's own way to
  run the hooks of an event, for a hook of the folder and for a hook of the settings (its first event; one with no
  event has no command). A setting has no command: how git uses one depends on its name (until the one look, L1, a
  program setting was typed as `sh.exe -c <value>`, which git does not do for most keys); the key says "<name> is a
  setting: axGIT types no command for it". The user reads the command there and presses Enter. Only in a folder on a
  drive of this computer, as axTask's terminal actions (S-5). Elsewhere in the details, or with the caret on no hook
  or setting, the key says why it does nothing.
- AG-1.6e **Tests** (`GitSessionTests`, `GitTrustTests`, `GitRepositoryHooksTests`, `GitSettingsTests`, `GitTextsTests`,
  `RepositoryFilesTests`; against git itself, each with a control that runs the same as a console does and leaves its
  mark): before the answer every command axGIT has is refused and no git process starts, in a repository with a
  marker in every hook and program and an include naming a file on this computer's own share, and after it the
  repository is not opened, since that file lies on another computer; the class test, a clone with a submodule and a remote
  whose settings are all known, the ones every run overrides set to markers (its hooks folder in its work tree, a hook
  of the settings, a file monitor in the work tree's own settings file, its own `core.unsetenvvars`), and a submodule
  with settings of its own: every command axGIT has runs no marker, and every git process carries the empty hooks
  folder and every event off; the look's probes as one theory (a Git LFS extension, a bundle server, an address
  resolution, an include that changes after the question, a submodule diff of the repository's): each is refused at
  its opening naming the setting, every command is refused, Repository hooks shows it, no marker runs and the proxy
  every connection goes through gets none; the harm cases of the review's rounds eight to twelve as one theory (an
  include through a junction, a symbolic link or a folder whose name differs in case alone, a hooks folder of the
  work tree by its short name, a switch that brings a hook, the forms of a smudge command, a clean of `sh %f`, a
  program in the work tree, a gitlink Stage all makes, a repository's `core.unsetenvvars`, a hook of the settings
  beside a `.exe`): after the answer none runs a marker, and each with a setting axGIT does not know is refused at its
  opening naming it; what git writes in everyday work (an init, a clone, a partial clone, branches, a remote, a
  submodule and the submodule itself, a work tree, `git lfs install --local`) opens; the defence for the user's own
  bundle server and submodule diff; the table's form (each entry a reason, the form of a name, no include, no key of
  git-config's program keys) and each a name `git help --config` or another program reads; the text of Repository
  hooks, its save and what Open in axTerminal hands over. The one look at the allow-list (2026-11-30): `GIT_CONFIG`
  in the environment hides no setting (a repository with one axGIT does not know is refused with it set), a global
  file inside the repository is the repository's; a git folder on this computer's own share, and a repository
  opened through it, are not opened (said as a warning where the share cannot be reached); a git that says 2.43
  (a fake git, so that no test depends on the git installed) runs nothing, and each form of git's version is read;
  `core.symlinks` known only as `false`, no hook of the settings and no name or address known, a value entry's
  middle part compared exactly; a fetch and a pull from every folder form refused, the look's folder whose
  alternates name a share among them, and its control fetching through the share.
- AG-1.6f **A repository on another computer** (the one look at the allow-list, 2026-11-30, H2;
  `GitSession.OnAnotherComputer`, `RepositoryFiles.OnAnotherComputer`, `GitTrust.OnAnotherComputer`). When the
  repository's folder, its `.git` entry, the git folder or the common folder git names, or a file git names as the
  origin of a setting of the repository's own (AG-1.6b) lies on another computer (a share in any spelling, a network
  drive, or by the handle of an entry that is there), the repository is not opened: its files can change between
  git's answer and the command. The window looks at the folder and its `.git` before the question, off its thread,
  and asks nothing for such a repository; the opening looks at the git folder, the common folder and the settings'
  files, and every command again at the settings' files. The notice "Repository not opened" says, from the one
  table: "axGIT does not open a repository on another computer: its files can change between axGIT's check and
  git's command. Use it in axTerminal." Until the look such a repository was asked about at every opening and
  opened.

### AG-2 The window

- AG-2.1 From the top: the menu bar; the list, named with what it shows and its count ("Changes, 3 files", "Log, 200
  commits", "Branches, 2"; "<repository>, 3 lists" at the repository's level); the details text under it, read-only, named "Details" and, after a diff, "Diff of <file>"; the
  status bar. Tab, Shift+Tab, Ctrl+Tab, Ctrl+Shift+Tab and F6 move between the list and the details (AX-8.2); a
  notice takes the place of both while it shows (AX-6.4).
- AG-2.2 **Levels** (a navigator, the bundle's item window, `docs/axKit/framework.md` FW-4.10; since 2026-11-22, three
  views of one list until then, AG-D3). The repository's level, "<repository>, 3 lists", has three rows, Changes,
  Log and Branches, each with its count once it has been read ("Changes, 3 files"). Right or Enter on one goes into
  it; Left or Backspace in a list goes up, onto the list left; Left at the repository's level and Right on a row of
  a list play the edge sound. The window starts inside Changes. Alt+1 Changes, Alt+2 Log and Alt+3 Branches go
  straight into a list from anywhere (Navigation; Ctrl+1, Ctrl+2 and Ctrl+3, the keys until 2026-11-16, stayed as
  further keys until 2026-11-26, bundle AX-8.14). The key
  says the list's name and the row you are on, also when that list already shows (axChatCloud D26); while a command
  runs it says "Working…" and the list stays (2026-10-23: the switch went through with an empty list under the new
  name; since 2026-11-22 the level changes only once the list's read is in). Each list keeps the row it was left on
  while the window is open, by its key (the file's path, the commit's hash, the branch's name); F5 reads the status
  and the list shown again, at the repository's level all three, and says "Refreshed: <the list's name>". A list
  is read on its first visit and again after a commit, a switch or a fetch made it stale.
  Space selects files in Changes (bundle AX-8.16; AG-3.2, AG-3.4a): a selected file reads ", selected", the status
  bar counts them, Shift with an arrow selects as it moves, Shift+Space to here, Ctrl+A all, Ctrl+Shift+A and
  Escape none. A commit and a branch are not selected, since nothing acts on several of them: the edge sound.
- AG-2.3 The title is `<repository folder name>, axGIT, <the repository's full path>` (the maintainer's word of 2026-11-26, bundle AX-9.6; `axGIT, access layer for Git folder <full path>` from 2026-11-23, `<repository folder name> - axGIT` before), and `axGIT` alone without one. The status bar's left
  label: the branch, then the upstream state when there is an upstream ("main · 2 ahead" / "main · 1 behind" / "main
  · up to date" / "main · no upstream"), then the counts ("3 changed, 1 staged"); "Working: pull…" while a command
  runs. The right label: the repository's full path. No AccessibleName, no Spring (axChatCloud §6.2).
- AG-2.4 The details text: the bundle's edit keys (Page Up and Page Down, Ctrl+Up and Ctrl+Down by line, Ctrl+Shift with them by paragraph, AX-8.19),
  Ctrl+A and Ctrl+C, find with Ctrl+F, F3 and Shift+F3 (the match selected, "Not found" when none); with the focus in the
  list, Ctrl+F, F3 and Shift+F3 find in the list's lines instead ("Name contains", the bundle's list find, as every list
  window; since 2026-10-25, the user's choice; they always searched the details before). Nothing moves the
  caret but the user, except that Enter on a file or a commit puts the focus on the first line of what it loaded.
- AG-2.5 **Filter and sort** (2026-11-22; the navigator's, bundle AX-8.17): Options → Filter… shows only the rows of the level whose name contains a text (a changed file's path, a commit's subject, a branch's name); Options → Sort by ▸ puts them by name or back in git's own order; Ctrl+Delete in the list clears the filter. Both act on what the list shows; no git command is run for them.

### AG-3 Changes

- AG-3.1 The Changes view lists `git status --porcelain=v2 --branch` (`GitStatus.Parse`): one item per file, "<kind>
  <path>, <state>": kinds Modified, Added, Deleted, Renamed (with "old → new"), Copied, Type changed, Untracked,
  Conflict; states "staged", "unstaged", "staged and unstaged"; an untracked file and a conflict have no state. Order:
  conflicts, then the rest as git lists them. The list's name is "Changes, N files" ("Changes, no changes" when the
  tree is clean).
- AG-3.2 **Stage** (Actions and Context, Ctrl+Shift+S) and **Unstage** (Ctrl+Shift+U) act on the selected files, or
  on the file you are on when none is selected (2026-11-22; until then Space staged the file you were on or
  unstaged it, and Space selects now). Stage takes each whole file with anything unstaged (`git add -- <paths>`, each submodule left out, AG-1.6b,
  an untracked one too), Unstage each with anything staged (`git restore --staged -- <paths>`), one git call for up
  to fifty paths, every path after `--`. The rows change in place, the selection stays so that Commit can follow,
  and one sentence is said: "Staged <path>" or "Staged 3 files", "Unstaged <path>" or "Unstaged 3 files". With
  nothing to do: "<path> is already staged", "<path> is not staged", "Nothing to stage among the 3 selected files",
  "Nothing staged among the 3 selected files". A conflict is not staged from here ("A conflict: resolve it in the
  editor or the terminal first"). In another list than Changes both say "For the files of Changes: Alt+1".
  Actions → Stage all (`git add -A`, each submodule left out, AG-1.6b) and Unstage all (`git restore --staged .`) say "Staged all" and "Unstaged
  all", whatever is selected; they have no key since 2026-11-22 (Ctrl+Shift+A, Stage all's, is the bundle's
  Deselect all, and Ctrl+Shift+U is Unstage): Ctrl+A, then Ctrl+Shift+S, does the same with keys.
- AG-3.3 Enter on an item shows its diff in the details ("Diff of <path>"): `git diff --cached` for a staged file,
  `git diff` for an unstaged one, `git diff HEAD` for one that is both, the file's own text for an untracked one
  (first 200 KB, and no more of the file is read, since 2026-11-27; "Untracked file, N lines" as the first line,
  or "Untracked file, the first N lines" with "(cut after 200 KB)" as the last when the file goes on), `git diff` for a conflict. The focus goes to the first
  line of the details; "No changes" is announced and the focus stays when the diff is empty.
- AG-3.4 Changes → Discard changes… (Delete) on a tracked file asks "Discard the changes to <path>? They cannot be
  brought back." with Discard and Cancel; Discard runs `git restore --staged --worktree -- <path>` and says
  "Discarded <path>". An untracked file is not deleted from here ("Untracked file: delete it in File Explorer").
  Delete on a commit says "A commit is not removed here", on a branch "A branch is not deleted here", on a list of
  the repository's level "A list: Right goes into it".
- AG-3.4a **Several files** (2026-11-22, AX-8.16). With two or more files selected, Delete asks once, "Discard the
  changes to 3 files?", with "They cannot be brought back." and each path; the untracked files among them are
  counted in a line of their own as left alone, and with only untracked files selected nothing is asked ("Untracked
  files: delete them in File Explorer"). Discard (Alt+D) and Cancel, **Cancel the default**, since several files
  go at once. One sentence, "Discarded 3 files"; the selection is given up and the list read again.
- AG-3.5 Changes → Commit… (Ctrl+Enter): with nothing staged, "Nothing staged. Ctrl+Shift+S stages the selected files" and no notice;
  otherwise the notice "Commit N staged files" with a text field "Message" (required; the first line is the subject)
  and the buttons Commit and Cancel. Commit runs `git commit -m <message>` and says "Committed <short hash>"; the
  Changes view refreshes. A failure (a hook, an identity not set) is the notice **Commit failed** with git's output.

### AG-4 History

- AG-4.1 The Log view lists the last 200 commits of the current branch (`git log -n 200 --date=short
  --format=<hash><tab><date><tab><author><tab><subject>`, `GitLog.Parse`): "<short hash> <date> <author>: <subject>".
  The list's name is "Log, N commits".
- AG-4.2 Enter on a commit shows `git show --stat --format=medium <hash>` in the details ("Commit <short hash>") with
  the focus on its first line.

### AG-5 Branches

- AG-5.1 The Branches view lists the local branches (`git branch --list --format=…`, `GitBranches.Parse`): "<name>,
  current" for the branch checked out, then its upstream and state when it has one ("origin/main, 1 ahead", "up to
  date", "2 behind, 1 ahead"), "no upstream" otherwise. The list's name is "Branches, N". A detached HEAD is no branch: the line git prints
  for it, "(HEAD detached at <hash>)", is left out and no branch reads current (until 2026-10-23 it was listed as
  one); the status bar says "detached" (AG-2.3).
- AG-5.2 Enter on a branch switches to it (`git switch --quiet <name>`, AG-1.6b): "Switched to <name>", the views refresh; Enter on the
  current one says "Already on <name>". git's refusal (changes that would be overwritten) is the notice **Switch
  failed** with its output.
- AG-5.3 Branches → New branch… (Ctrl+N): the notice "New branch" with a field "Name" (required) and the buttons Create
  and Cancel; Create runs `git switch --quiet -c <name>` and says "Switched to <name>".
- AG-5.4 Branches → Fetch (Ctrl+R, `git fetch --prune`), Pull (Ctrl+L, `git pull --ff-only`) and Push
  (Ctrl+P, `git push`; Ctrl+Shift+F, Ctrl+Shift+L and Ctrl+Shift+H until 2026-11-26, the maintainer's choice of Ctrl alone, bundle AX-8.18; with no upstream `git push --set-upstream origin <branch>`), each with the remote of AG-5.4a on its command line. Each says "Fetched",
  "Pulled" ("Already up to date" when git says so) or "Pushed" and refreshes the status bar; a failure is the notice
  **Fetch failed** (and so on) with git's output, so that a password prompt that git could not show, a diverged
  branch or a rejected push is read in full. While one runs the status bar says "Working: <verb>…" and the menu
  items that run git are disabled; nothing else is blocked. No server is reached from a repository the user has not
  said to run git in: nothing runs in one at all (AG-1.6).
  - *A fetch and a pull name what they bring* (the review's fourth pass, T3): `git fetch --prune
    --no-recurse-submodules --no-all --upload-pack=git-upload-pack --refmap= -- <remote>
    +refs/heads/*:refs/remotes/<remote>/*`, and `git pull --ff-only` with the same options and
    `+<branch followed>:refs/remotes/<remote>/<name>`, the branch the current one follows (`branch.<name>.merge`,
    `GitTexts.MergeOf`). No line of the repository's settings or of a legacy `.git/remotes` file applies, not even to
    the remote branches git would update by the way (the empty `--refmap`): a legacy file with "Pull:
    +refs/heads/*:refs/heads/*" made the fetch with `--prune` delete every local branch the remote did not have (M1,
    tried with git 2.53). A branch that follows none is not pulled: **Pull not started**, "This branch follows no
    branch of a remote, so there is nothing named to pull. Nothing was fetched." From the repository itself (the
    remote `.`) a fetch reads its HEAD into FETCH_HEAD alone, and a pull names the branch followed. No fetch, pull
    or push follows an http redirect (`http.followRedirects=false`, L1, and the same for each address it reaches,
    which a repository's setting for that address cannot turn on, L1 of the fifth pass).
  - *The remote's own programs are git's* (the review's third pass, D2): `--upload-pack=git-upload-pack` on the
    command line of a fetch and a pull, `--receive-pack=git-receive-pack` on a push's: the command line comes before every setting, and git takes the first `remote.<name>.uploadpack`
    it reads, the repository's.
  - *A push says exactly what it pushes* (D6): `git push --no-recurse-submodules --receive-pack=git-receive-pack
    [--set-upstream] -- <remote> refs/heads/<branch>:refs/heads/<branch>`, the branch you are on to the branch of
    its own name, whatever `push.default` says. A branch named `+main` is that branch (pushed as "+main" it was
    read as a forced push of main, M4). When the branch follows a branch of another name (`branch.<name>.merge`),
    nothing is pushed: **Push not started**, "This branch follows a branch of another name, <name>, and axGIT
    pushes a branch to the branch of its own name. Push it in a terminal." (git's own default refuses there too).
  - *Git LFS* (D7): a push in a repository whose pre-push hook in the hooks folder git names is Git LFS's (`git lfs
    install` wrote it) does not start: **Push not started**, "This repository's pre-push hook is Git LFS's, and axGIT
    runs no hook, so its LFS files would not be sent. Push in axTerminal, where Git LFS sends them." (Until the prune
    of 2026-11-30 the reason was the server of its own the hook reaches, tried with git 2.53 and Git LFS 3.7.) Every
    run also has `GIT_LFS_SKIP_PUSH=1`.
- AG-5.4a **The server asked about is the server reached** (the review of 2026-11-27 and its second pass; bundle
  AX-11.5 and rule 8; `GitReach`, `GitRemote`). Before a fetch, pull or push, git is asked by commands that reach
  no server and run nothing the repository names, and the command then runs with the remote they gave on its
  command line.
  - *The remote* is read from git's settings (`git config --list --show-scope --show-origin -z`, AG-1.6b) by git's own order: for a
    fetch or pull the branch's `remote`, else the one remote the repository has, else origin; for a push the
    branch's `pushRemote`, else `remote.pushDefault`, else the same; for the push of a branch without an
    upstream, origin, which that push names and ties the branch to. That name is on the command line, after
    `--` so that a name like an option is a name, with the lines of AG-5.4 after it: `git fetch … -- <remote>
    +refs/heads/*:refs/remotes/<remote>/*`, `git pull --ff-only … -- <remote> +<branch>:…`, `git push
    --no-recurse-submodules --receive-pack=git-receive-pack -- <remote> refs/heads/<branch>:refs/heads/<branch>`
    (AG-5.4). Until the second pass git was asked which
    remote it would use (`for-each-ref`) and then run without one, and the two did not always agree: a branch
    with a remote and no branch to follow (origin was asked about, the branch's remote reached), `fetch.all`
    (every remote reached), a push from a detached HEAD with `remote.pushDefault` and `push.default=matching`
    (origin asked about, the default remote reached).
  - *The addresses*: `git remote get-url -- <remote>` for a fetch or pull, the one address a fetch uses, and `git
    remote get-url --push --all -- <remote>` for a push, every address a push goes to (each `pushurl` the remote
    has, else its `url`), each as git rewrites it (`url.<base>.insteadOf`, `pushInsteadOf`). The consent is asked
    for the host of each, one after the other; a share's is the computer it lies on (M1: until the review's third
    pass a share counted as this computer and asked nothing; since the one look at the allow-list no fetch, pull or
    push reaches a share or a folder, AG-5.4c, so this is the second line behind that); an address on this
    computer asks nothing. The
    reminder says the port when the address gives one: "Connecting to host.example, port 2222; …".
  - *An address is read by a strict form, and anything else is not read* (the review's third pass, D4;
    `GitRemote.Read`, tested against a table of hard addresses). Accepted are exactly: `https://host[:port]/path`
    and `http://` (a user, and after it a colon and a password of the characters an address needs no escape for,
    may stand before the host), `ssh://[user@]host[:port]/path`, `git://host[:port]/path`; the scp form
    `[user@]host:path` with no slash before the colon and a host of more than one letter; a path on this computer
    (a drive, its colon and a slash or backslash, then a valid Windows path: no name with `< > : " | ? *`, none
    ending in a dot or a space, none a device's name; `.` and `..` and a path starting `./` or `../`, either
    separator; an absolute path starting with one slash; `file:///` and a drive); and a share (`//host/share`,
    `\\host\share`, `file://host/share`). A user and a host are ASCII letters, digits, dots and hyphens (a user an
    underscore too), never starting with a hyphen or a dot; an IPv6 host stands in brackets, in a form with a
    scheme only; a port is 1 to 65535. A host with letters outside ASCII is read in its punycode form alone
    (`xn--…`), which is what reaches the network anyway. Everything else is **not read**, and nothing runs: the
    notice says "The remote origin has an address axGIT does not read: <address>. axGIT reads an address of https,
    http, ssh or git, the form user@host:path, a share, or a path on this computer." Until then the reader
    followed git's own lenient rules, and each lenience named one host and reached another:
    `[127.0.0.1]:x@[evil.invalid]:repo.git` read as 127.0.0.1 while git ran ssh to evil.invalid; `c:nul`,
    `c:a:b`, `c:repo.` and `d:x<y` read as folders while git, taking them for no valid Windows path, ran ssh to
    the host c or d (tried with git 2.53 and an ssh that printed its arguments). A transport that starts a
    program (`ext::`, any `name::`, any other scheme) is not read, as before.
  - *Nothing runs when git cannot name the server*: a remote git does not know (also a name that is an address,
    where nobody was asked and the command ran), an address no server can be read from, a remote's name that is
    a group of remotes too (`remotes.<name>`: git fetches the group's remotes in place of the one named, found
    while this was tried), and a push while HEAD is on no branch. The notice **Fetch not started** (Pull, Push)
    says why, with git's own line, and "Nothing was sent and nothing was fetched." A branch that follows another
    branch of this repository (the remote `.`) reaches no server, and its pull runs without a question.
  - Each row is tested against git itself, in repositories whose addresses are of the reserved name "invalid":
    the command is run through a proxy on a closed port of this computer, so that nothing leaves it, and the host
    git's own trace names is the one that was asked about (`GitReachTests`).
  - Fetch, Pull and Push are run with `--no-recurse-submodules`: a submodule has remotes of its own, on
    servers this consent does not name, and git would reach them by itself (a fetch on demand, a pull or push
    where the repository's settings say to recurse); a submodule is fetched and pushed in a terminal.
  - A sign-in in an address never reaches the log or a notice (`GitRemote.WithoutSignIn`): git names a remote it
    does not know with its whole address, the user and the password in it, and the first line of a failed
    command is written to the log (AG-8.2). The complaint of every git run, its first line and its whole text
    are without the part between the scheme and the host, by the type that carries them (`GitResult`).
  - A repository cloned without all of its objects (a partial clone) fetched a missing one from its remote when a
    status, a diff or a show needed it, with no consent asked for. Since the review's third pass git never fetches
    by itself (`GIT_NO_LAZY_FETCH`): such a command fails with git's own words, and a fetch or a pull
    brings what is missing.
- AG-5.4b **A proxy the repository names** (the review's second pass of 2026-11-27). A proxy is where the bytes
  go first. Where the settings name a proxy at all, git is asked which one it would use for each http or https address
  (`git config --show-scope --get-urlmatch http.proxy <address>`; the remote's own comes first, as for git);
  when it comes from the repository's own settings its host needs the consent as a server does, and the first
  time the window reaches it the line is "Connecting through the proxy <host>, which this repository's settings
  name". A proxy of the user's own settings, or of the computer's, is the user's and is not named. A proxy whose
  host cannot be read stops the command, as an address does. Since the one look at the prune (2026-11-30) a proxy
  of the repository's own settings (`http.proxy`, `remote.<name>.proxy`) is not one axGIT knows (AG-1.6b), so such
  a repository is not opened before any of this is asked; the rule stays as the second line behind it.
- AG-5.4c **axGIT pushes only to a server** (the review's fourth pass of 2026-11-28, T2; `GitReach.PushRefused`).
  git reaches an address on this computer, a share, or the remote `.` with its own transport for a folder, which
  runs the other repository's receive hooks on a push and clears what axGIT gives through the environment; and
  which repository it enters is git's to decide: with the address `./vendor/mirror`, a plain folder of that name
  beside a bare repository `vendor/mirror.git`, the reads the third pass made before the push (`git -C` there) read
  the repository above, which held nothing, while the push entered `vendor/mirror.git` and ran its receive hook
  (H2, tried with git 2.53); a share can change between such a read and the push (M4). So a push whose remote is
  a folder, a share or the repository itself does not start, before any consent is asked: **Push not started**,
  "This remote is a folder; push to it in a terminal. Nothing was sent." Until the fourth pass (D3) the repository
  of a folder was read before a push and the push refused when anything was found.
  **A fetch and a pull come from a server alone** (the one look at the allow-list, 2026-11-30, M2;
  `GitReach.FetchRefused`). A fetch from a folder runs nothing of the other repository's (tried: its hooks,
  `uploadpack.packObjectsHook`, `core.fsmonitor`, `core.alternateRefsCommand`, with the upload program named on the
  command line), but git reads that repository with its own transport, and what it reads can lie on another
  computer: its `objects/info/alternates` named a share, which git's fetch read and none of the questions before it
  saw. So a fetch or a pull whose remote is a folder or a share does not start, before any consent is asked:
  **Fetch not started** (Pull), "axGIT fetches only from a server: fetch from a folder in axTerminal. Nothing was
  fetched." The repository itself, the remote `.` of a branch that follows another branch of it, is no other
  repository: its fetch and pull run as before. Until the look a fetch and a pull from a folder were allowed, and a
  share's computer was asked about as a server is.

### AG-6 Menus, keys, texts

- AG-6.1 Menus (AX-9.1, the bundle's eight since 2026-11-11): **Session (S):** Open repository… Ctrl+O | Open recent
  repository ▸ (ten, "1. name (path)", AX-9.5; "No recent repositories" when none) | ─ | Refresh F5 | ─ | Repository
  hooks Ctrl+K | Save repository hooks as text | Open in axTerminal… Ctrl+T (AG-1.6d) | ─ | Show current
  repository in ▸ (File Explorer | axChatCloud | axTerminal | axFile) | ─ | Exit Alt+F4. **Actions (A):** Stage
  Ctrl+Shift+S | Unstage Ctrl+Shift+U | Stage all | Unstage all | Commit… Ctrl+Enter | ─ | New branch… Ctrl+N |
  Fetch Ctrl+R | Pull Ctrl+L | Push Ctrl+P | ─ | Select all files Ctrl+A | Deselect all
  Ctrl+Shift+A. **Navigation (N):** Changes Alt+1 | Log Alt+2 | Branches Alt+3 | ─ | Up to the repository Left (the
  View menu's until 2026-11-11). **Context (C)**, what acts on the row you are on, by its kind (AX-9.11; Shift+F10,
  the Applications key and a right click in the list): on a file, Show diff Enter | Stage Ctrl+Shift+S | Unstage
  Ctrl+Shift+U | Open file in editor Ctrl+E | Discard changes… Delete | ─ | Select or deselect Space | Select to
  here Shift+Space; on a commit, Show the commit Enter; on a branch, Switch to branch Enter; on a list of the
  repository's level, Open Enter; "Nothing selected" on an empty list. **Options (O):** Text ▸ (Font… | Larger text Ctrl+Plus | Smaller text Ctrl+Minus |
  Windows text size) | Developer ▸ (Open settings file) | ─ | the settings of all of axKit (AX-9.1, 2026-11-26).
  **Window (W)**, **axKit (K)** (AX-9.1). **Help (H):** Command palette… F1 | Keyboard shortcuts | User
  guide | ─ | Git resources ▸ (git-scm.com | Pro Git book). Every item has a mnemonic (AX-7.4).
- AG-6.2 Keys (AX-8). Bundle-wide: F1 and Ctrl+Comma, the command palette with the keys (Ctrl+Shift+P until
  2026-11-26), the control keys, Ctrl+F, F3, Shift+F3, Ctrl+S (axGIT holds nothing to save:
  "Nothing to save here. Ctrl+Shift+S stages, Ctrl+Enter commits"), Ctrl+Enter (the bundle's main action, AX-8.10: here Commit, AG-3.5, a command on `BundleKeys.MainAction`), Ctrl+Plus, Ctrl+Minus, the edit keys of the details,
  Alt+F4. Window-specific (`AxGitKeys`): Ctrl+O, F5 (Ctrl+W, File Explorer, until 2026-11-26), Alt+1, Alt+2, Alt+3 (AX-8.14), Ctrl+Shift+S, Ctrl+Shift+U, Ctrl+E, Ctrl+N, Ctrl+R, Ctrl+L, Ctrl+P, Ctrl+K (Repository hooks: K for hooks, 2026-11-30), Ctrl+T (Open in axTerminal: T for terminal), Ctrl+Delete (clear the filter), and the navigator's keys
  (`ItemKeys`, `SelectionKeys`), named in the table by what they do here: Right, Left, Backspace, Enter, Delete,
  Tab and Shift+Tab, Space and the other selection keys, Shift+F10 and the Applications key. The navigator's keys
  act only while the list has the focus; in the details they are the control's own, but for Tab, Shift+Tab and
  Escape, which come back to the list. F2, Ctrl+Z, Ctrl+Shift+N and F7, a navigator's rename, undo, new list and
  read in full, are no keys of this window, which has no use for them. The collision test covers the table. Enter
  and Delete act by the kind of row (AG-3.3, AG-3.4, AG-4.2, AG-5.2), so the rule of 2026-10-23, that a command of
  one view asked for in another said which view first ("Changes view first: Alt+1"), is gone with the views; what
  is left of it is Stage and Unstage outside Changes (AG-3.2).
- AG-6.3 The F1 text (`HelpText.Shortcuts`) names them all; `docs/axGIT/user-guide.md` is embedded (Help → User guide);
  About is the bundle's (AX-9.9).

### AG-7 Announcements

One UI Automation notification each, on the list, or on the notice while one shows (AX-7.3): "Staged <path>",
"Unstaged <path>", "Staged 3 files", "Unstaged 3 files" and the four sentences of AG-3.2 for nothing to do, "Staged
all", "Unstaged all", "Nothing staged. Ctrl+Shift+S stages the selected files", "Committed <hash>", "Discarded
<path>", "Discarded 3 files", the selection's words (AX-8.16), "Untracked file: delete it in File Explorer", "No changes", "Diff of <path>, N lines", "Commit <hash>, N
lines", "Switched to <name>", "Already on <name>", "Fetched", "Pulled", "Already up to date", "Pushed", "Refreshed:
<list name>", "Changes, N files" and the other lists' names when a list's key is pressed in the list already shown,
"<repository>, 3 lists, <the list left>" on the way up,
"Working…" when a command is asked for while one runs, after a changing command the sentence of AG-1.6c ("axGIT did
not run the pre-commit hook; Repository hooks shows it."), the refusal of AG-1.6b ("axGIT does not open this
repository: its settings hold <names> that axGIT does not know. Repository hooks shows them; you can use the repository
in axTerminal."), "Repository hooks, N lines", "Saved to <path>", "<name> is
in axTerminal's command field, not sent", "<name> is a setting: axGIT types no command for it", "Not opened" (Cancel at the question of AG-1.6), "Nothing to save here. Ctrl+Shift+S stages, Ctrl+Enter commits",
"Not found" (find), "Text size n", "Windows text size", "Copied diagnostics", "No repository" (a command without
one), "No file selected", "No commit selected", "No branch selected", "For the files of Changes: Alt+1" (Stage or Unstage
in another list, AG-3.2), "A commit is not removed here", "A branch is not deleted here", "A conflict: resolve it in the editor or the terminal first" (a pull or a switch that git refuses for
one). A failure that git explains in one line is announced as "Failed: <line>"; more than one line is a notice.

### AG-8 Settings, status

- AG-8.1 `%APPDATA%\AxKit\axGIT.json` (AX-5.3; `GitSettings`): `fontFamily`, `fontSize`, `fontBold`,
  `checkForUpdates`, `recentRepositories` (ten, newest first), `window`. The defaults are the
  Windows font, the update check on, no repositories.
- AG-8.1a **The answers to the question are agreements in the consent file** (bundle AX-11.5a, 2026-12-02; plain
  data, bundle AX-5.6): each answer is an agreement of axGIT, "Git in the repository <root>", with the identity of
  its `.git` ("NTFS 9CC676A6C6768076 0000…", AG-1.6) as its mark (`GitTrust.Trusts`, `GitTrust.Keep`). An agreement
  the file holds counts for that repository and that `.git`, whoever wrote it; one without the identity counts for
  nothing; the file is read fresh at every opening. An answer the file did not take is said ("Your yes could not be
  remembered: the consent file could not be written. It counts this once, and you are asked again next time.", a
  Settings notice) and the repository opens that once. Help, About, Licence lists each answer. A settings file's
  `trusted` (until 2026-12-02), `trusted` with a mark (`risks`, before 2026-11-30) and `trustedRepositories` (5.9.0
  or earlier) count for nothing and are never written again, and each repository is asked once more. Tested in
  `GitSettingsTests`.
- AG-8.2 The log is `%LOCALAPPDATA%\AxKit\logs\axGIT.log`: every git command by its subcommand ("git commit") with its
  exit code and duration, never its arguments (a commit's message, the paths; until 2026-10-23 the whole argument
  list was logged) nor its output beyond the first line of an error, which is written without the sign-in of any
  address in it (AG-5.4a). A git command that cannot end (a program it
  started keeps its output open) is cut off at the timeout like one that hangs, with what was read so far (AG-1.5).

## 5. Architecture

```
src/AxGit.Core/   class library (net10.0): GitRunner (git.exe as a process: arguments in, exit code and texts out,
                  async, with the repository and the environment), GitStatus (porcelain v2 to ChangedFile records and
                  the branch state), GitLog (the log lines to Commit records), GitBranches (the branch lines to Branch
                  records), GitSettings; references AxKit.Core
src/AxGit/        class library (net10.0-windows): AxGitApp (Run, Usage), GitForm (the window), AxGitKeys, HelpText
                  (F1 text, the embedded user guide); references AxGit.Core, AxKit.Core, AxKit.Forms
tests/AxGit.Tests/ GitStatusTests, GitLogTests, GitBranchesTests, GitRunnerTests (the argument list and the settings):
                  the parsers and the labels, from recorded git output, no git process
docs/axGIT/       this spec, user-guide.md (embedded), nvda-test-plan.md
```

`GitForm` derives from the bundle's window base, `AxKit.Forms/AxKitForm` (bundle AX-6.5), which holds the notice flow,
the fonts, the window's place, find and the update flow; the base was made from the editor shell when axGIT would
have been the third copy of them.

## 6. Design decisions

- **AG-D1 A window per repository, reached from where the user is.** One window holds one thing (bundle B-2), so a
  repository gets a window named after it, and the Window menu finds it again. The worry was a window detached from
  the file or folder under work; the answer is the way in and out: the "Show current … in ▸" submenus the other
  windows already keep for an axKit app beside File Explorer open axGIT on the repository of the folder or file the
  user is in, and axGIT's own submenu sends back. Inside axChatCloud or the editors it would have been a Git menu three
  times over with a second set of lists in windows built around one thing; and in axChatCloud much of it can be asked of
  Claude, so axGIT's worth is the quick, deterministic read of a repository without spending a turn.
- **AG-D2 git.exe, nothing reimplemented.** A library would be a dependency (B-10) and a second git; the program the
  user has is the one source of truth, its messages are the ones the user knows, and reading its porcelain output is
  a parser of a hundred lines, tested.
- **AG-D3 One list with views, the state in the words.** NVDA reads a list box best. The staged state is part of the
  item's text ("…, staged") rather than a check box, so that arrows explore without touching anything and Space is
  the one key that acts; the same list shows the log and the branches with Enter acting on the view's item.
  **Changed on 2026-11-22** (`docs/axKit/framework.md` FW-4.10; the maintainer had not used axGIT and kept nothing
  of its design: "we can potentially simplify it into one of the interface templates"): the three views are three
  lists one goes into (AG-2.2), and Space selects, as everywhere in axKit (bundle AX-8.16), so that staging is a
  command on the selected files (AG-3.2). The staged state stays in the row's words.
- **AG-D4 Streamlined scope.** The daily set only; everything else is a non-goal until it is asked for, since the
  whole of git is endless and a file-manager-sized menu is what the user said to avoid.
- **AG-D5 Announce on demand, focus to the details on Enter.** Nothing speaks on arrows. Enter on a file or a commit
  is the command to read it, so the focus goes to the details, the one place the focus moves by itself, like a notice.
- **AG-D6 Commands on a background task.** git can take seconds (a push) or minutes (a fetch over a slow line); the
  window stays alive, the status bar says what is running, and one command runs at a time so that the lists never
  show two states.

## 7. Open questions

- Whether Enter on a conflict should open the file in the editor rather than show the diff.
- A "next hunk" key in the details text (a `TextJump` pair for lines that start with `@@`).
- Whether the Log should take a file from the Changes view (the file's history).

## 8. Status

- First draft on 2026-10-18, released in 2.12.0 the same day: AG-1 to AG-8 built; heard under NVDA by the user:
  the start from axClaude and axDown, the three views, a diff, staging and unstaging, the notices, Ctrl+E into
  axDown, and the way back through the axKit menu; `docs/axGIT/nvda-test-plan.md` sections 3.5 to 4.5 (commit,
  discard, branches, fetch, pull, push) are still to run. The window moved onto the bundle's window base the same
  day (AX-6.5).
- 2026-10-22: released in 3.3.1 (3.3.0 tagged, not published). The whole NVDA test plan marked passed at the user's word, no step reported failing; the record by step is `docs/axKit/nvda-test-record.md`.
- 2026-11-30: the prune (the maintainer's decision; AG-1.6): axGIT asks git and no longer reads git's files itself;
  one short question before git runs in a repository; no hook and no program of the repository's settings runs
  through axGIT; Repository hooks shows them, saves them, and hands one to axTerminal typed and not sent. Owed:
  a hearing of the question, Repository hooks and Open in axTerminal under NVDA (`docs/axKit/nvda-test-record.md`).
- 2026-11-30: the one look at the prune (AG-1.6b): the table of program keys turned around into a list of the
  settings known to be harmless; a repository with any other setting of its own is not opened (the notice "Repository
  not opened" with the settings' names), and every command says so; Repository hooks shows those settings, and Open
  in axTerminal types a hook alone; every run sets a submodule's diff to its commits and reaches no bundle server.
  Owed: a hearing of the notice and of Repository hooks in such a repository.
