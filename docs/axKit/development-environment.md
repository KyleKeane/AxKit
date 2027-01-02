# The development environment

What the maintainer's development computer has, what each tool does in this repository, how it is installed, signed in
and checked, and the order to set a new computer up in. Written so that a new computer, or a new assistant, reproduces
it without the maintainer's memory. The versions are the ones in use on 2026-11-06, unless a line says otherwise;
what matters is the band each belongs to, and the one place a version is pinned is `global.json` for the .NET SDK
(`docs/axKit/longevity.md`). The process of this computer stays lean (the maintainer, 2026-12-16).
Nothing here holds a credential or an id: those live where section 2 says, never in the repository (`PrivacyTests`
fails on an e-mail address or an account path).

## 1. The tools

Every install is winget's, from the `winget` source, unless the table says otherwise; `winget install --id <id>
--source winget --accept-source-agreements --accept-package-agreements`. A shell opened before an install does not see
the new program until it is opened again (the PATH is read at start).

| Tool | What it does here | Install | Check |
|---|---|---|---|
| Windows 11, 64-bit | The platform. axKit runs on Windows 10 1809 and later; the development computer is Windows 11 | - | `winver` |
| winget (App Installer) | Installs the rest, and upgrades it (`winget upgrade`) | Comes with Windows | `winget --version` (1.29) |
| Windows PowerShell 5.1 | Every script of the repository: `run.ps1`, `test.ps1`, `publish.ps1`, `install.ps1`, `release.ps1`, `nvda-pass.ps1`, `manual_tests/prepare.ps1`, `tools/*.ps1`. Its pitfalls with a script's text (a character outside ASCII, a local named like a parameter) are held by `tools/script-lint.ps1`, one of the quick checks. PowerShell 7 is not needed; the workflows use it on GitHub's runners only | Comes with Windows | `$PSVersionTable.PSVersion` reads 5.1 |
| .NET SDK 10 | Build, test and publish; the only build dependency (`GOVERNANCE.md`): no NuGet package in the apps, the test packages alone | `Microsoft.DotNet.SDK.10` | `dotnet --version` is `global.json`'s version or a later patch of its feature band (10.0.300 today, `rollForward: latestPatch`; a newer feature band is refused until `global.json` moves) |
| Git, with Git Bash and Git Credential Manager | The repository; Git Bash is one of axTerminal's shells and the source of the `shell-*` fixtures | `Git.Git` | `git --version` (2.53); `git config user.email` is GitHub's no-reply address for the account, never a personal one; `git config credential.helper` reads `manager` |
| GitHub CLI, `gh` | `release.ps1` (asks how the newest build of `origin/main` ended before it starts, waits for the build of the `main` it pushed, pushes the tag), `tools/sign-release.ps1` (waits for the release workflow, downloads the draft, checks the attestation, uploads the signature, publishes), `tools/session-start.ps1` (the build of `origin/main`), `tools/store-submit.ps1` (the Store package and its attestation), each naming the repository with `--repo`, and the repository's environment, secrets and variables (`docs/axKit/store-setup.md`) | `GitHub.cli` | `gh --version` (2.96); `gh auth status` is signed in as the repository's owner, whose GitHub account has two-factor sign-in |
| NVDA, with the add-on `axkitCapture` | Every manual check; `nvda-pass.ps1` and `tools/AxAutomate --nvda` read what NVDA speaks through the add-on (`docs/axKit/automation.md` section 3). NVDA refuses to be started from the assistant's process, so the user starts it | `NVAccess.NVDA` (2025.3); the add-on is the folder `tools/nvda-capture` copied to `%APPDATA%\nvda\addons\axkitCapture`, then NVDA restarted | NVDA is running; `nvda-pass.ps1` stops with a message when the add-on is missing or differs from `tools/nvda-capture` |
| Claude Code, `claude` | axChatCloud's program (its non-interactive stream, over pipes), and the assistant that works in this repository from `CLAUDE.md`; the live scripts of `tools/AxAutomate` and `tools/ClaudeProbe stream` drive it, always with `--model haiku`. axKit's MCP server is registered in it as `axkit` from any window's axKit menu, axKit Tools | Anthropic's installer, `irm https://claude.ai/install.ps1 \| iex`, into `%USERPROFILE%\.local\bin` (the folder axKit's console commands use too) | `claude --version` (2.1); `claude mcp list` names `axkit` once axKit Tools are on |
| KeePassXC, with `keepassxc-cli` | axPass's program, and its NVDA pass (`manual_tests/prepare.ps1 axPass` makes the test database) | `KeePassXCTeam.KeePassXC` (2.8) | `keepassxc-cli --version` |
| Windows Terminal | The maintainer's console; nothing in the repository needs it | `Microsoft.WindowsTerminal` | - |
| Windows SDK packaging tools, `makeappx.exe` | `publish.ps1 -Msix` packs the MSIX package for the Microsoft Store (`docs/axKit/store-distribution.md`). The GitHub runners have the Windows SDK; this computer has none, so `tools/get-sdk-tools.ps1` fetches Microsoft's package `Microsoft.Windows.SDK.BuildTools` (a pinned version) from nuget.org once into `tools/sdk`, checking Microsoft's signature on every program and library; git ignores the folder, and deleting it removes the tools | `publish.ps1 -Msix` runs the fetch itself when Windows Kits has no makeappx; or `.\tools\get-sdk-tools.ps1` | `tools\sdk\<version>\x64\makeappx.exe` exists; the script prints its path |

- **NVDA stays on the version the capture add-on was tested with.** An update of NVDA is prepared in the add-on first
  and done together with the maintainer. The add-on logs only during a test (the maintainer, 2026-12-22).
- **A local chat server and a small model to record against** may be downloaded by the assistant into a tools folder
  outside the repository. Only the recordings enter the repository (the maintainer, 2026-11-27). Any other outside
  tool comes in through its evaluation alone (`roles.json`, E22).

## 2. Sign-ins, keys and where they live

Nothing of this is in the repository, and nothing of it is written into a session's output or a document.

- **GitHub**: `gh auth login` (HTTPS, through the browser) as the repository's owner; `gh` keeps its token in Windows'
  credential store, and git pushes through Git Credential Manager with the same account. The repository
  `KyleKeane/AxKit` has the environment `release`, which only the branch `main` and tags `v*` may use, with the
  secret `AXKIT_REPORTER_TOKEN` (`docs/axKit/reports-setup.md`). `gh secret list --env release` shows the names.
  (The three `AZURE_*` secrets of the retired signing were deleted, the code signing record of 2026-11, in the git history
  section 7.)
- **Partner Center**: the maintainer's personal Microsoft account, in a browser only (the name reservation and every
  submission; `docs/axKit/store-setup.md` sections 3 and 5). `tools/EdgeDrive` drives that signed-in browser, an Edge
  window on a profile of its own, `%LOCALAPPDATA%\AxKit-release\edge-profile`, and holds no credential (section 6
  there). No program of the repository signs in to Partner Center: the route through Microsoft's submission API,
  with a Microsoft Entra application's three values as secrets, was built, never switched on, and removed,
  since the account is an Individual account (section 2 there).
- **The release key**: `%LOCALAPPDATA%\AxKit-release\release-key.bin`, an ECDSA P-256 key encrypted for the Windows
  account that made it (`tools/release-key.ps1`; SPEC AX-3.4). `release.ps1` signs every release's zip with it; the
  public half is built into `AxKit.Core/Updates/ReleaseSigning` and `install.cmd`. A copy of the file alone is
  useless under another account: a new computer gets the key by importing its backup (below). Losing the key and
  its backup means one release installed by hand with a new key's public half in it.
- **The reports key**: `%LOCALAPPDATA%\AxKit-release\reports-key.bin`, the private half of the key the reports are
  sealed for, protected the same way (`tools/ReportKey`; `docs/axKit/reports-setup.md` section 5).
- **The keys repository, `..\axkit-keys`** (the maintainer's decision, 2026-11-15): the private repository
  `KyleKeane/AxKit-keys`, cloned beside the others, holds the backups of what no other copy holds:
  `reports-key.backup` with `reports-key.passphrase.txt`, and `release-key.backup` with
  `release-key.passphrase.txt`, each backup encrypted with its passphrase. The maintainer chose this knowingly: the
  files are protected by his GitHub sign-in alone, so a stolen GitHub account could open the sealed reports and sign
  an update (the security audit of 2026-10-24 had kept the release key off GitHub until then). The
  reporter token shipped with axKit reaches `AxKit-reports` alone, so no token shipped with axKit can read
  `AxKit-keys`. Restore, from the code's folder, on a computer without the keys (import never replaces an existing
  key):
  `Get-Content ..\axkit-keys\reports-key.passphrase.txt | dotnet run --project tools\ReportKey -c Release -- import ..\axkit-keys\reports-key.backup`
  and
  `Get-Content ..\axkit-keys\release-key.passphrase.txt | .\tools\release-key.ps1 import ..\axkit-keys\release-key.backup`.
  The passphrase is piped in, as these lines do, never typed as an argument and never printed.
  Each prints the public half, which must equal the code's (`ReportSeal.PublicKey`; `ReleaseSigning` and
  `install.cmd`, held equal by `ReleaseKeyTests`; `tools/sign-release.ps1` refuses a release key whose public half
  is not `ReleaseSigning`'s). A new backup is the same with `export` and a new file name (export never overwrites a file); the
  folder is then committed and pushed by hand. Neither `tools/sync-repos.ps1` nor the pre-push hook touches
  `axkit-keys`: it changes only when a backup changes, and is never pushed by accident with the code.
- **A fork, or this project used as a template**, makes its own keys (`tools/release-key.ps1 new`, `tools/ReportKey
  new`, their public halves into the code) and its own private keys repository, and never reuses these.
- **Claude Code**: its own sign-in, the maintainer's Anthropic account.
- **Windows**: the development computer's account is the maintainer's; a second computer, with Smart App Control on,
  is where the Store's copy and its updates are checked for real (`docs/axKit/store-distribution.md`).

## 3. What runs where

| Task | Command | Tools it uses |
|---|---|---|
| Build and start one app | `run.ps1 -App <app> [<path>]` | .NET SDK, PowerShell. A running app locks its `bin`, and a build of `src/AxKit` over it stops in one line (the build guard in `AxKit.csproj`): a change is checked from a build elsewhere (`dotnet build <project> -o <scratch dir>`), and the development axOpen runs from `src\AxKit\bin\Debug` on this computer, where no axKit is installed and none starts at sign-in, by the maintainer's word of 2026-12-20: `run.ps1` starts the background apps when he is ready to test or use them |
| Tests | `test.ps1 [<App>] [-All]` | .NET SDK: every test project in Release in one run, without the slow set unless `-All`, or one app's alone; the workflows are the full run, and also build the whole solution in one go, `src/AxKit` and the tools among it, and the Store package. The tests of what changed, before its commit (`docs/axKit/process.json`) |
| The outside-calls page | `tools/outside-calls.ps1` (`-Check`) | PowerShell; the sources' `Outside call` comments (SPEC B-17) |
| The repositories beside this one | `tools/sync-repos.ps1` (`-Status`); git runs it on every push through `tools/hooks/pre-push` | git. `..\axkit-reports` (the clone of the reports repository, private: the issue forms, the workflow, the blocklist) and `..\axkit-management` (the private repository of axList's lists: the issues read from GitHub and the maintainer's priorities, `CLAUDE.md` rule 9) are fetched, the lists committed as one dated commit, pulled fast-forward and pushed; one line each, nothing forced, a sibling's trouble never stops the push. A clone without the two folders beside it skips them. `..\axkit-keys` is not among them: it is committed and pushed by hand when a backup changes (section 2) |
| NVDA passes | `manual_tests/prepare.ps1 [<app>]`, then `nvda-pass.ps1 [<app>]` after the user has stepped away | NVDA with the add-on, `tools/AxAutomate`; takes the keyboard |
| Automated checks and Claude sessions | `tools/AxAutomate <script>`, `tools/ClaudeProbe stream` | .NET SDK, Claude Code with `--model haiku` |
| Publish and install locally | `publish.ps1 [-NoInstall]`, `install.ps1 [-Uninstall]` | .NET SDK; not on the development computer, which keeps no installed copy |
| The MSIX package for the Store | `publish.ps1 -Msix` | .NET SDK, `tools/make-manifest.ps1`, `tools/make-icon.ps1 -Png`, makeappx (Windows Kits, or `tools/sdk` through `tools/get-sdk-tools.ps1`). A local test registers the published folder as the package, `Add-AppxPackage -Register publish\msix\package\AppxManifest.xml`, which needs Developer Mode (Settings, System, For developers); `Remove-AppxPackage` removes it |
| The Store submission | `tools/store-submit.ps1 <version> -WhatsNew <file> [-Submit]` after `release.ps1`: the release's `AxKit-<version>.msix` uploaded in Partner Center's website through `tools/EdgeDrive`, driving the maintainer's signed-in Edge window | A browser, `tools/EdgeDrive` (`docs/axKit/store-setup.md` sections 5 and 6) |
| Release | `release.ps1 <version>` after a `## <version>` section in `CHANGELOG.md`. Rehearse before a release: `release.ps1 -Rehearse` makes the checks and asks git and GitHub the real run's questions without releasing (`docs/axKit/commands.md`). It refuses while the newest build of `origin/main` on GitHub is not a success; when a push inside it is refused, it prints where the release stands and the commands for the two ways on | git, gh, `test.ps1`, `tools/outside-calls.ps1`, the .NET SDK; then GitHub Actions (`release.yml`: build, package, draft) and `tools/sign-release.ps1` with gh and the release key |
| The Windows signature | None on the GitHub release's `AxKit.exe`; the Store signs its package after certification (`docs/axKit/store-distribution.md`). The Azure signing is retired (the code signing record of 2026-11, in the git history) | Partner Center |

## 4. A new computer, in order

Three steps, for a first computer and for a second one besides it. The second step is one script, and the same
script with `-Check` says at any time, and at every session's start (`tools/session-start.ps1`), what of the setup
is missing, one line for each thing. This section is the one list of what a computer needs; the script is its
check.

1. **The maintainer's own steps: the programs and the sign-in.** Windows 11 with winget; two-factor sign-in on for
   the GitHub account. `winget install --id <id> --source winget` for `Git.Git`, `GitHub.cli`,
   `Microsoft.DotNet.SDK.10`, `NVAccess.NVDA` and `KeePassXCTeam.KeePassXC`; Claude Code with Anthropic's installer
   (section 1). A new shell, then `gh auth login` as the owner. Start NVDA once, so that its settings folder exists.
   Git alone is enough to begin with: the script of step 2 names the programs that are missing and puts the one
   winget line for them on the clipboard.
2. **The clone and the script.** `git clone https://github.com/KyleKeane/AxKit axkit` into a folder of the
   maintainer's choosing, then `powershell -ExecutionPolicy Bypass -File .\axkit\tools\new-computer.ps1`. Written
   so because a new Windows refuses every script until a policy is set; the script sets it, and after that first
   run `.\tools\new-computer.ps1` and every other script start plainly. It installs no program and signs in
   nowhere; it names what step 1 left out, and does the rest:
   - sets Windows PowerShell's script policy for this user to RemoteSigned when scripts are refused (a script of
     this computer runs, a downloaded one only when signed; a policy the computer's administrator set is left as it
     is and named);
   - clones the three repositories beside the code: `axkit-management` (private: the lists, rule 9, and the
     assistant's working notes in its folder `.process`), `axkit-reports` (the reports clone) and `axkit-keys`
     (private: the key backups, section 2, which the script never reads);
   - sets git's identity in the code's clone to the account's name and GitHub's no-reply address, and
     `core.hooksPath` to `tools/hooks`, so that every commit names its item and every push runs the push check and
     syncs the two repositories beside the code (`test.ps1` and `release.ps1` refuse to run without the hooks);
   - copies NVDA's capture add-on, `tools/nvda-capture`, to `%APPDATA%\nvda\addons\axkitCapture` (restart NVDA);
   - makes the folder of the run outputs, `%TEMP%\axkit-work` (`tools/work-folders.ps1` names it and the notes'
     folder for every script; nothing is kept at a fixed path of one computer);
   - puts the assistant's memory back from its copy, the management repository's folder `.memory`, when this
     computer has none (a memory that is there is never written over).
   Then `.\test.ps1` (every test passes) and `.\manual_tests\prepare.ps1` (the files of the passes with NVDA).
3. **What only the maintainer does afterwards.** To release from this computer, or to read the reports: the two keys
   put back from `..\axkit-keys` with the two lines of section 2 (`tools/release-key.ps1 public` prints the release
   key's public half, which must equal the one in `AxKit.Core/Updates/ReleaseSigning`; `release.ps1` and its
   rehearsal look for the key's file before anything is tagged and name the import when it is missing, and
   `tools/sign-release.ps1` asks whether the key opens for this Windows account and is the one the apps hold before
   it waits for the release workflow). Claude Code's sign-in; opened in the repository's folder it reads
   `CLAUDE.md`. axKit Tools turned on from any window's axKit menu, when wanted, which registers the `axkit` MCP
   server in this computer's Claude Code (`docs/axKit/mcp.md` MC-6.1, MC-6.4). The hotkey apps (axOpen, axClipboard,
   axHelp) started and set up. Partner Center's browser profile, `%LOCALAPPDATA%\AxKit-release\edge-profile`,
   signed in again in the browser (`docs/axKit/store-setup.md` section 6), if the Store's uploads are made from
   this computer.

The same three steps make a second computer to work and release from besides the first. Only the four repositories
and the keys' backups travel.

What does not move by itself: each app's settings (`%APPDATA%\AxKit`: each app's file, the theme, AI help's and the
MCP clients' settings), the logs (`%LOCALAPPDATA%\AxKit`) and the user's own content (`Documents\axKit`) stay on the
computer they are on. So does what the maintainer allowed the assistant in Claude Code on one computer
(`.claude\settings.local.json`, never committed, and read by no tool call and no script: the guard's row G4): on a
new computer the assistant asks again, or the maintainer copies that one file himself after reading it. The
assistant's memory, its notes about how the maintainer wants things done, is
kept by Claude Code under the user's profile, in a folder named from the clone's path; its copy is the management
repository's folder `.memory` (the maintainer's decision, 2026-12-16), made the same as the memory by
`tools/sync-repos.ps1` at every push of the code, removals included, and committed and pushed with the lists. The
memory is the original and the copy follows it: a computer without a memory never empties the copy, and two
computers worked on in turn are not merged (the one that pushes last is the copy).

Nor do the conversations move. Claude Code deletes its records after a time, so `tools/keep-conversations.ps1` keeps
a copy of those of axKit, the agents' among them, in `%LOCALAPPDATA%\axkit-conversation-records` (the practice
`conversations-kept` of `docs/axKit/process.json`). They are private and plain text, so they go into no repository and
onto no network, and the copy is not backed up off this computer: should its disk be lost, they are lost with it. A
second computer keeps its own, and only the maintainer carries a copy from one to the other, by hand.

## 5. Gotchas of this computer, and keeping it current

- The computer is a Hyper-V virtual machine, since 2026-12-20 with 19.5 GB of memory and 8 logical processors (the
  measurements below were made on 2026-11-08 and after, with 7 GB and seven processors, and are dated so), and no graphics adapter
  (Hyper-V Video and the Remote Display Adapter of the enhanced session), so the Desktop Window Manager composes every
  frame on the CPU, at the enhanced session's 2880 by 1800 pixels. Measured on 2026-11-08 from the process's own
  clock (the `\Process(dwm)` performance counter named the wrong one of the two dwm processes and read zero): with the
  Windows Magnifier running in full-screen mode at 100 percent with colours inverted, dwm used 70 to 90 percent of one
  core all the time, the screen static or not, and had used 68 hours of CPU in seven days; the Magnifier's own process
  used nothing, since full-screen magnification is done inside dwm. Closing the Magnifier (Win+Esc) brought dwm to
  about a quarter of a core at once; what is left is the enhanced session's own display pipeline and NVDA's focus
  highlight (a full-screen layered window, Vision settings), not yet told apart. Stopping the caret from blinking
  changed nothing. What keeps it light, in order of effect: no full-screen Magnifier unless it is wanted (Win+Plus
  brings it back), a smaller display in the Connect dialog of Hyper-V Manager (the Display configuration slider,
  "Save my settings"; 1280 by 800 is a quarter of the pixels), NVDA's Vision settings without the focus highlight
  unless it is wanted, and the user's visual effects off (transparency, animations, fades and shadows, a solid-colour
  background; set through `SystemParametersInfo` and the user's registry, "Adjust for best performance"
  with font smoothing kept). GPU partitioning on the host (`Add-VMGpuPartitionAdapter`) would make dwm
  hardware-accelerated and is the structural fix.
- Memory on the same computer: a build leaves six MSBuild nodes and the Roslyn compiler server idle for ten to fifteen
  minutes, about 1 GB together; `Directory.Build.rsp` ends the nodes with the build and the scripts run
  `dotnet build-server shutdown` after theirs (run it after a bare `dotnet build`). Edge's startup boost kept seven
  Edge processes resident with no window (460 MB), and the Start menu's web search kept six WebView2 processes under
  SearchHost (450 MB): the first is off in Edge's own files and its sign-in entry, both are off for good through the
  Edge and Explorer policies, which an administrator sets (the user-level Policies keys are protected from the user).
  With 7 GB (measured then) Windows runs every service in a process of its own (89 service hosts, 1.2 GB); raising
  `SvcHostSplitThresholdInKB` above the installed memory groups them again after a restart. Defender exclusions for
  the build processes and the `bin` and `obj` folders take Defender out of every build. SysMain and DiagTrack can go.
- Windows Magnifier, when it runs, takes Ctrl+Alt+H, K, L and M, which axChatCloud's reading keys use; check for
  `Magnify.exe` before an NVDA run of axChatCloud.
- NVDA's speech pausing on this computer (looked into 2026-11-08, no fault found in axKit's code): two separate
  causes, both outside axKit's control. First, NVDA 2025.3.3 is a 32-bit process (`nvda.exe` is not
  large-address-aware, so a 2 GB address-space ceiling) and sat around 840 MB of private bytes; its OneCore speech
  driver threw `Exception in OcSpeech::speak: bad allocation` (`build\x86\localWin10\oneCoreSpeech.cpp`, in `%TEMP%\nvda.log`)
  more than once, which drops the utterance being spoken and reads as a pause. With the VM's then 7 GB of memory and about
  1.8 GB free, paging under load (`\Memory\Pages/sec` spiked to ~570) makes it worse; the memory levers in this
  section (no full-screen Magnifier, a smaller display, Edge and SearchHost off) leave NVDA more room. Second, without the
  hold described below, NVDA's continuous reading (Say all) over axClaude's live transcript aborts with `RuntimeError: Could not clone range` and
  `[WinError 1775] A null context handle` (UIA, `speech\sayAll.pyc` `updateCaret`) when Claude's output arrives and
  moves the caret while NVDA is reading it: NVDA moves the caret to follow its reading, the incoming output moves it
  too, and the two collide and cut the utterance. Measured against axClaude: the transcript control answers NVDA in
  under 8 ms (`WM_GETTEXTLENGTH` round trips, median 0.4 ms), and it raises about four accessibility events a second
  while Claude streams (value-change and text-selection-change, the caret kept on the reader's line), so the window is
  not slow; the collision is inherent to reading a document that is being written. The transcript view
  (`TranscriptView`), while it has the focus, holds output for 250 ms after a key press and while a selection stands;
  a Say all has no key
  press to hang the hold on, so the view also holds output for 4 s after a caret move that neither a key nor the view
  made (the EM_SETSEL message NVDA sends as its Say all reads on; axChatCloud FR-3.3): output waits while the reading
  goes on and comes once it has stopped. The NVDA tier hears it (`tests/nvda-scripts/axChatCloud-say-all.txt`); how
  it feels over a long reading is the user's to say. What helps besides: close and reopen NVDA when speech starts dropping (it
  clears the synth's memory), and New session or a fresh window keeps the transcript from growing toward its
  20 000-line cap, which NVDA re-reads. The structural fix is more memory for the VM or a 64-bit screen reader.
- The detailed recordings once used for finding faults are not kept: they were deleted for good, to free the disk. The
  conversation records of the agent program are another thing and are kept in a safe copy (the maintainer,
  2026-12-16), which `tools/keep-conversations.ps1` makes (section 4).
- A PowerShell string with `$name:` in it is a parse error; write `${name}:`.
- The Bash tool of the assistant mangles backslashes in heredocs and backticks in one-liners; PowerShell goes through
  the PowerShell tool, source files through the Write tool (`CLAUDE.md`, Environment gotchas).
- `winget upgrade` keeps the tools current; a new .NET SDK feature band is a change to `global.json` alone
  (the workflows read it), in a commit of its own (`docs/axKit/longevity.md`, whose calendar, section 5, checks the .NET support window every
  October and moves `global.json` with every LTS of .NET). A tool's version in this page is updated when it changes the band.

## 6. The kept copy of axChatCloud

- **What it is**: the whole axKit as it stood at the commit 70c3665c, built once as `AxKitKept.exe`, for the
  maintainer's daily work in axChatCloud, and for axList over the development list, while axKit is rebuilt. Every
  window's title says "kept". It is never updated, installs nothing and needs nothing of this repository to run.
- **What is its own**: `%APPDATA%\AxKit-kept`, `%LOCALAPPDATA%\AxKit-kept` and `%TEMP%\AxKit-kept`, the pipes
  `AxKit-kept-mcp-`, its mutexes, its sign-in values and its taskbar ids, all from one constant, `AppPaths.Kept`. It
  shares Claude Code's own files, `Documents\axKit` and the lists opened by path. A global key is one for the whole of
  Windows: whichever axOpen, axClipboard, axHelp or axTemplate launcher starts first has it.
- **Where it stands**: in `..\axkit-kept`, beside this repository, with the source's differences as `AxKit-kept.patch`
  in the same folder. The differences never come to `main`.
- **How it is made again**: in a worktree of 70c3665c, `git apply <AxKit-kept.patch>`, then
  `dotnet publish src\AxKit\AxKit.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o <folder>`,
  and `LICENSE`, `NOTICE.md`, `PRIVACY.md` and `THIRD-PARTY-NOTICES.md` copied into the folder; never `publish.ps1`,
  whose installer is for `AxKit.exe`.
- **When it goes**: when axAI, the last app of release 6, stands and the maintainer says so; then the program, its
  three folders, the patch and this section are deleted.
