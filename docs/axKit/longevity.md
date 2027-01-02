# axKit for the years ahead

The user's aim, set 2026-10-23: a repository and a program that stay a stable resource for decades, as long as .NET
is supported, so that anyone who relies on axKit can go on relying on it. This page is the plan: what already keeps
axKit stable, what is done for the decades and how it is held, what is proposed with its cost, what breaks when, and
the calendar. It is kept with the code like the specs.

## 1. What already keeps axKit stable

- **No dependencies.** The apps use .NET, Windows Forms and Windows' own APIs through P/Invoke, and no package (G4,
  B-10). Nothing can be unpublished, abandoned or changed under the program. The only packages are the test stack
  (xunit, the test SDK), pinned to exact versions and bumped by Dependabot once a month.
- **One self-contained executable.** The .NET runtime ships inside `AxKit.exe`; an installed copy keeps working whatever
  happens to the .NET installed on the machine, and every released zip stays downloadable from GitHub while the
  repository exists.
- **Local first (G6, B-15).** Every app but axChatCloud keeps its full use with the network off; the update check is the
  only call a window makes on its own, and it is a setting. A world without the GitHub API is a world without
  updates, not without axKit.
- **Specifications as the source of truth,** one per app, with every behaviour change in the same commit, numbered
  requirements the code cites, a decision record of why things are as they are, and a test plan per app with the
  record of the NVDA passes (`nvda-test-record.md`). A reader in ten years finds what the program does and why
  without the people who wrote it.
- **Plain code** (B-10): plain classes, static methods, records, no framework, no reflection, no generics beyond the
  obvious, notes next to the code (`CLAUDE.md` in every project) with the gotchas learnt the hard way. A smaller
  model, or a person new to the project, can change one app with its folders in context.
- **Tests that guard the structure, not only the behaviour**: the project references point one way (`LayoutTests`),
  no window key equals a bundle key and every key is named in its F1 text (`KeyTests`), no hand-made menu drop-down
  (`MenuTests`), no personal data in any file (`PrivacyTests`), every app has its places (`InventoryTests`), the
  About text names every app (`BundleAboutTests`); CI runs them on every push to every branch.
- **Releases from `main` only**, every commit building and passing, larger work on a branch until its NVDA checks pass
  (B-11); the release is a tag that GitHub Actions turns into the zip and the notes from `CHANGELOG.md`.

## 2. What is done for the decades, and what holds it

- **The tests run as the program runs.** The executable runs with invariant globalization, and so do the tests, so
  that a defect that shows only there is not hidden (`Accents`). `tests/Directory.Build.props` sets it, and a test
  asserts it.
- **The .NET version is one property** and the SDK band one file, as `docs/axKit/SPEC.md` section 5.1 says; the
  workflows read `global.json` through `setup-dotnet` with `global-json-file`. The move to the next LTS is those two
  files, a run of the tests and a release.
- **The release notes name the SDK** that built the release, so that a rebuild years later knows what to reproduce.
- **`InventoryTests`** fails when an app lacks one of its places.
- **The NVDA record asks for the environment** of a pass (the NVDA version, the synthesizer, the Windows build), so
  that a regression is dated to an NVDA release rather than to some time.
- **The status of an app lives in two places only**: its spec's status section and the NVDA record. The spec headers
  do not say "as of version n" or "not yet built", which rot by construction.
- **`.editorconfig` says CRLF**, which is what the files are on disk; the repository stores LF (`.gitattributes`).
- **The support window is dated**: as of 2026-10-23, .NET 10 (LTS) is supported until November 2028 and the next
  LTS, .NET 12, is due in November 2027; Windows 10 left support on 2025-10-14 (axKit still runs on 1809 and later)
  and Windows 11 is current. The yearly check (section 5) moves these dates.
- **The installer is off the GitHub API**: `install.cmd` on its own follows the redirect of `releases/latest` to the
  tag and downloads the zip by its name, with whatever TLS Windows offers; and `install.ps1` puts
  `%USERPROFILE%\.local\bin` on the user's PATH when it is not there, so the console commands work without Claude
  Code.
- **The actions are pinned by commit** and the runner is `windows-2025`; Dependabot moves the pins.
- **Every project tells the compiler it is Windows code** (one `AssemblyAttribute` item in `Directory.Build.props`);
  CA1416 is not silenced.
- **The Windows APIs are a table**, one row each with its file and what stands in for it: "The Windows interfaces
  axKit calls", at the end of section 3.
- **Claude Code's version is logged** as its stream names it and named by Copy diagnostics; a fixture is recorded
  when a Claude Code release touches its non-interactive stream (the `record-fixture` skill says so).
- **`release.ps1` checks the notes** (every bullet names its app or is for developers, the section is not empty),
  pushes `main`, watches its build with `gh`, then pushes the tag (`ChangelogTests` holds the changelog's rule, 3.11).
- **The test projects have lock files** (`packages.lock.json`, committed), so that a restore years from now gives
  the packages of today.
- **The shipped guide names the Windows requirement** (Windows 10 1809 or later, Windows 11), and the manual release
  path is in `README.md`.

## 3. The proposals, with the cost of each and where each stands

In the order of what they do for the decades goal. What needs no account and no decision is done and held as
section 2 says; the rest waits for the maintainer.

1. **A dated support window in this page and a yearly check** (section 5). Cost: ten minutes a year. Done: the
   window is dated in section 2.
2. **The repository under a GitHub organization with a second owner**, so that it outlives one account; the
   repository name is in `UpdateCheck.cs` and sixteen other files, and a transfer redirects (B-7). Cost: free; one
   afternoon to move; a settings key for the update repository (twenty lines) if a successor fork is ever to be
   adopted without a rebuild. Later, by the maintainer's decision of 2026-11-25: once he has a second owner in
   mind; the move is his, from his account.
3. **The manual release path written down** in `README.md` (`publish.ps1 -NoInstall`, then `gh release create
   --draft`, upload, publish), so that a release is possible when GitHub Actions is not. Cost: five lines. Done
   (`README.md`, Release).
4. **The installer off the rate-limited API**: `api.github.com` allows sixty unauthenticated requests an hour per
   address (a classroom behind one NAT gets 403), so `install.cmd` follows the redirect of
   `github.com/<repo>/releases/latest` and downloads the asset by name, with whatever TLS Windows offers. The apps'
   own check has the same limit, with a notice, which is acceptable. Cost: ten lines of PowerShell, tested on a real
   download. Done (`install.cmd`; the redirect, the tag and the zip's address tried against the 3.4.0 release on
   2026-10-23).
5. **Actions pinned by commit** (`actions/checkout@<sha> # v7`), which Dependabot keeps current, and the runner
   named by its version (`windows-2025`, not `windows-latest`) so that a runner change is a deliberate edit. Cost: one
   PR a month to merge. Done (`build.yml`, `release.yml`).
6. **A table of the Windows APIs depended on**, one row each with the file and the documented fallback. Cost: one page
   once. When Windows removes one, the table says which file. Done: "The Windows interfaces axKit calls", at the end
   of this section.
7. **`[SupportedOSPlatform("windows")]` on the Core projects**, not CA1416 silenced in `.editorconfig`, so that the
   compiler knows they are Windows code. Cost: one attribute per project, a build. Done: one `AssemblyAttribute` item
   in `Directory.Build.props` marks every project, and `.editorconfig` does not silence CA1416.
8. **The installer adds `%USERPROFILE%\.local\bin` to the user's PATH itself** rather than relying on Claude Code's
   installer having done it, so that the console commands work for a user without Claude Code (G6). Cost: a dozen
   lines, no administrator rights. Done (`install.ps1`: the registry value is kept expandable, the removal leaves the
   PATH).
9. **The Windows requirement and the Windows 11 menu fact in the shipped guide** (`docs/axKit/README.md`): Windows 10
   1809 or later; on Windows 11 the Open with axKit submenu is in the full menu (Shift+F10), since the modern menu
   needs a packaged app. Cost: two sentences. Done.
10. **Claude Code's version in the log and in Copy diagnostics**, the version Claude Code's stream names (axChatCloud
    SPEC FR-13.2; `claude --version` is not run), and a fixture recorded whenever a Claude Code release note touches
    its non-interactive stream (the `record-fixture` skill), since axChatCloud is the one app coupled to a service
    that changes. Cost: a fixture an hour. Done: the log line `Claude Code version:` and the diagnostics line; the
    rule for the fixture is in the `record-fixture` skill.
11. **The cheap text rules enforced in `release.ps1`**: every bullet of the version's changelog section starts with an
    allowed prefix, the section is not empty (`tools/release-notes.ps1` run before the tag), and `main` is pushed
    before the tag so that a CI failure leaves no dangling tag. Cost: twenty lines. Done (`release.ps1`: the prefixes
    from the names of `docs/`, the notes from `tools/release-notes.ps1`, `main` pushed and its build watched with `gh`
    before the tag).
12. **A NuGet lock file for the test projects** (`RestorePackagesWithLockFile`), so that a test run in ten years
    restores exactly what runs today. Cost: one file per project. Done (`tests/Directory.Build.props`; the lock files
    are committed and move with Dependabot's bumps).
13. **The `archive/pre-public-history` branch out of the repository**: rewritten pre-public history that
    `PrivacyTests` never scans; pushed by mistake, whatever was scrubbed would be public. Done: the maintainer
    deleted the branch (2026-11-07).
14. **A yearly full NVDA pass on the current NVDA** (section 5), recorded with its environment, so that a change in
    NVDA is found in a year rather than in a user's report. Open: due October 2027, or sooner on the current NVDA.

15. **The program compiled ahead of time (ReadyToRun)**, for a quicker start of each app. Measured when the starting
    of apps is rebuilt, and decided then, once; the gain and the file's size are told to the maintainer first (the
    maintainer, 2026-12-24).
16. **A bridge release before a name changes.** An installed copy's updater decides which later release it can take.
    So before the program file, the zip or the repository changes its name, a release goes out that teaches the
    installed updater to take it. Where none can serve, the new version is installed over by hand, as 5.0.0 was. A
    practice; nothing to build.

Not proposed: trimming (WinForms does not trim), a `win-arm64` build (Windows on ARM
runs the x64 build; a second artifact doubles the release and the updater's rules), the publish flags in the project
file (a `RuntimeIdentifier` in `AxKit.csproj` changes every build's output path and the test projects' references;
the flags stay in `publish.ps1`, the one way to build a release).

### The Windows interfaces axKit calls

Every call into Windows outside Windows Forms is behind one file. The table is checked against Windows' deprecation
notices once a year (section 5). The files are those of the code before release 6; a row moves to its new file as its
piece is written. Of the column "Since", Windows 10 1809, 1709 and 2004 stood in the specification; the other versions
were not checked with Microsoft.

| Interface | What for | Since | Stable | What stands in for it | File |
|---|---|---|---|---|---|
| ConPTY (`CreatePseudoConsole` and its calls) | The console every program under an access layer runs in | Windows 10 1809 | Yes | Nothing, so this is the lowest Windows axKit runs on | `src/AxKit.Core/Pty/PtyHost.cs` |
| `GetACP` | The system code page, for a text file that is neither UTF-8 nor UTF-16. The trap: .NET's `Encoding.Default` is UTF-8 and cannot stand in | As old as Windows | Yes | Nothing | `src/AxKit.Core/TextDocument.cs` |
| `StrCmpLogicalW` | Explorer's order of names, numbers compared as numbers, for axFile's rows | Windows XP | Yes | A comparer of axKit's own under the same tests | `src/AxKit.Core/NaturalOrder.cs` |
| The window calls of `user32` (`SendMessage`, `PostMessage`, `SetForegroundWindow` and others) | Windows and the focus, declared once | As old as Windows | Yes | None needed | `src/AxKit.Forms/User32.cs` |
| The edit control's messages | Lines, the caret, scrolling. Windows Forms' text box is the same control | As old as Windows | Yes | None needed | `src/AxKit.Forms/EditKeys.cs`, `TranscriptView.cs` |
| `FlashWindowEx` | The taskbar's flash when a conversation wants attention in the background | Windows 2000 | Yes | The sounds remain | `src/AxKit.Forms/ConversationForm.Signals.cs` |
| `SetWindowDisplayAffinity`, `GetWindowDisplayAffinity` | A protected window left out of pictures of the screen. Windows before version 2004 takes `WDA_EXCLUDEFROMCAPTURE` as `WDA_MONITOR`; `WDA_MONITOR` is asked again only where the first is refused | Windows 7; the exclusion, Windows 10 2004 | Yes | Where Windows refuses both, the window opens in the pictures and says so once | `src/AxKit.Forms/AxKitForm.cs` |
| The list of windows (`EnumWindows`, `GetWindowText`, `ShowWindow`) | The list of axKit's open windows, and the switch to one | As old as Windows | Yes | None needed | `src/AxKit.Forms/BundleWindows.cs`, `WindowMenu.cs` |
| `WM_COPYDATA` | The hand-over from a second start to the open window of an app that keeps one | As old as Windows | Yes | None needed | `src/AxKit.Forms/AppMessage.cs` |
| `RegisterHotKey` | The system-wide keys, registered on a message-only window before the window is made | As old as Windows | Yes | None needed | `src/AxKit.Forms/HotkeyForm.cs` |
| `waveOut` (`winmm`) | The sounds, each queued behind the one playing | As old as Windows | Legacy, kept for compatibility: `PlaySound` and .NET's `SoundPlayer` rest on it | WASAPI through COM, in the same file | `src/AxKit.Forms/Sounds.cs` |
| `SHFileOperationW` | Copy, move, rename and delete to the Recycle Bin, with the shell's own progress, conflicts and undo | As old as Windows | Superseded by `IFileOperation`, still shipped | `IFileOperation` through COM, in the same file | `src/AxFile.Core/FileOperations.cs` |
| The shell's folders and menus (`IShellFolder`, `IContextMenu`) | An entry's Windows menu, Open with, Properties, Eject | As old as Explorer, which is built on them | Yes | None needed | `src/AxFile/Shell.cs` |
| `shell:AppsFolder` | The Start menu's programs, for axOpen | Windows 8 | The folder's parsing name is not promised by Microsoft | The Start menu's shortcut folders, which lose the Store apps | `src/AxOpen/AppsFolder.cs` |
| `SetCurrentProcessExplicitAppUserModelID` | One group on the taskbar for each app, though all are one program file | Windows 7 | Yes | None needed | `src/AxKit/Program.cs` |
| `Shell_NotifyIconW`, with the calls that read which desktop is in front | The words of a hotkey window that is not in front, as a notification; nothing from a desktop that is not in front. It needs no package identity, which a toast would | As old as Windows; the balloon a notification since Windows 10 | Yes | The sound alone | `src/AxKit.Forms/BackgroundNotice.cs` |
| MFPlay (`MFPCreateMediaPlayer`) | The player | Windows 7 | Its documentation carries a deprecation notice; still shipped, in Windows 11 too | The Media Session, behind the same seam | `src/AxMedia.Core/MediaPlayer.cs` |
| UI Automation notifications (`UiaRaiseNotificationEvent`) | Everything the apps say. NVDA has read them since 2018 | Windows 10 1709 | Yes | None known | `src/AxKit.Forms/Announcer.cs` |
| The package identity (`GetCurrentPackageFullName`, `GetCurrentApplicationUserModelId`, `GetCommandLineW`) | Whether this is the Store's copy, which of its entries started it, and the console command used. The trap: .NET replaces the command line's first word by the program file's path, so it is read from Windows | Windows 8 | Yes | Behave as the zip's copy | `src/AxKit.Core/PackageIdentity.cs` |

## 4. What breaks when, and what prevents it

| What | When | Prevented by |
| --- | --- | --- |
| .NET 10 leaves support | November 2028 | The yearly check (section 5); the move is `AxKitDotNet`, `global.json`, the tests, a release. An installed copy keeps working regardless. |
| A GitHub Actions runner image or action changes under the workflow | any month | Pinned actions (3.5); the manual release path (3.3); the workflows are two files of twenty lines. |
| The GitHub API changes or rate-limits the installer | any day, for a classroom today | The redirect-based installer (3.4); the apps' check fails into a notice and nothing else. |
| The repository moves or its owner's account ends | years | The organization with a second owner (3.2); the redirect; the settings key. |
| Windows removes an API | years; MFPlay is the one with a notice | The API table with its fallbacks (3.6); every API is behind one file. |
| NVDA changes how it reads a control | each NVDA release | The yearly pass (3.14) with the environment recorded; the gotchas in `src/AxChatCloud/CLAUDE.md` say what is relied on. |
| Claude Code changes its non-interactive stream | any release of Claude Code | The stream recordings, the probe and the recorded version (3.10); axChatCloud is a thin layer and the stream's words are one class (`ClaudeCodeStream`). |
| Windows PowerShell 5.1, which the local scripts are written for, is retired | not announced; it is a Windows component | The scripts run under pwsh 7 in CI already; a pwsh-only Windows is a known edit to `Updater` (`powershell.exe`) and `prepare.ps1` (`System.Speech`). |
| The one maintainer is away | any time | Everything a stranger needs is written down: `README.md` (build, test, release), `CONTRIBUTING.md`, the specs, the notes, this page; the NVDA pass is the one thing a stranger cannot do alone, and the record says what "passed" meant. |
| The documents rot | every week of fast work | The tests that read the files (`InventoryTests`, `KeyTests`, `MenuTests`, `PrivacyTests`); the status in two places only; the review of 2026-10-23 as the baseline. |

## 5. The calendar

- **Every release**: `test.ps1` in Release; the NVDA plan steps the change touches, recorded with the environment; the
  changelog section with its date; the version named before the release.
- **Every month**: merge Dependabot's test-package and action bumps when CI is green (the pins of the actions and
  the lock files of the tests move with them).
- **Every year, in October** (the project's anniversary of becoming a bundle): the whole NVDA plan of every app on the
  current NVDA and Windows, recorded; this page reread; the .NET support window checked (`AxKitDotNet` against
  the .NET support policy); the API table checked against Windows' deprecation notices; the GitHub addresses tried.
- **Every LTS of .NET** (November of even years): `AxKitDotNet` and `global.json` moved, the tests run, the publish
  checked on a clean machine, a release; a line here saying when and what.
- **When a release is the last for a while**: the zip and `install.cmd` also kept outside GitHub (any cloud drive),
  since the installed program never needs the repository, but a new machine does.

## 6. What a stranger needs

Windows 10 or 11, the .NET SDK that `global.json` names (any 10.0.3xx), Windows PowerShell 5.1 (a Windows component),
git, and `gh` for a release. Then: clone, `dotnet build AxKit.sln`, `.\test.ps1`, `.\run.ps1 -App down` to see a window,
`publish.ps1 -NoInstall` for the zip, `release.ps1 <version>` for a release (or the manual path, 3.3). NVDA for any
change to a window, following `docs/<app>/nvda-test-plan.md` on the files `manual_tests/prepare.ps1` makes. The
rules are `CLAUDE.md` and `CONTRIBUTING.md`; the specs are the truth; the notes are the traps already found.
