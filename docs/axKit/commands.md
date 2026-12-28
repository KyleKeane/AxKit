# Commands and scripts

Every command and script of the repository, by what it is for. The root `CLAUDE.md` names the few used every day and
points here. Each app's own commands are in its `CLAUDE.md`.

## Build

- `dotnet build AxKit.sln`. `Directory.Build.rsp` makes every build's MSBuild nodes exit with the build, and the
  scripts run `dotnet build-server shutdown` after theirs. After a bare `dotnet build` or `dotnet test`, run it
  yourself: a build otherwise leaves about 1 GB of idle build servers behind for ten to fifteen minutes
  (`development-environment.md` section 5 gives the computer's size).
- To check a change while axKit runs, `dotnet build <project> -o <scratch folder>`. A build of `src/AxKit` over an
  axKit that runs from the output folder stops in one line, before anything is compiled or copied (the target
  `StopOverRunningAxKit` in `src/AxKit/AxKit.csproj`).

## Test

- `test.ps1 [<App>] [-All] [-Class <words>]` (`-Class GuardTests, ItemScript` runs only the test classes whose name
  holds one of the words, slow or not, and nothing else: the tests of the one thing changed, in place of the whole
  slow set; a word no test class holds is refused, since the runner passes when its filter matches nothing) runs every test
  project in one `dotnet test` over a solution filter of the test projects, written for the run, or one app's
  project, in the Test build (`tools/build-kind.ps1`'s play: Release's settings plus the one symbol of
  `docs/axKit/test-build.json`, under which alone a test run takes the window scripts' switches); no test project references `src/AxKit`, so a running axKit's `bin` is never touched. After
  the run it counts the tests' own folders in the temporary folder (the table `$testFolderPrefixes`; every
  `TempFolder` starts with `axkit-test-`) and fails when there are more than before: a test that leaves its folder
  shows at once. It is what `run.ps1 -Test` calls. Two test runs at once on the computer, one in a checkout: a run
  takes one of two test-run slots and its checkout's own lock (two runs of one checkout build into the same `bin` and
  `obj`), and waits, with one line, while both slots are taken or its checkout's other run goes on; a window run on the
  hidden desktop goes on beside the tests, and a pass with NVDA takes both slots and plays alone. The number and its
  measured reason are `RunLock.TestRuns` (`tools/AxAutomate/RunLock.cs`, measured 2026-12-20: two runs and a window run
  beside them passed; a third only slowed the others), held to `tools/test-slot.ps1`, which `test.ps1` and the other scripts that run tests read, by `FrontTests`. Each slot taken, and the window runner's lock, keeps a small holder file while it is held, `%TEMP%\axkit-locks\<the lock's name>.json`: who holds it (the script with its parameters, or the runner and its kind of run), from which worktree or checkout, the process id and since when (UTC). The file is information only: the mutex alone decides, a file a crash left behind blocks no one, and a file whose process has ended is named stale. A run that has to wait says once whom it waits for. `tools\slots.ps1` prints one line a slot and one for the window runner's lock: free, or held by whom, from where, since when, or stale; it changes nothing and always ends with 0. The slow set, the test classes marked `[Trait("Speed", "Slow")]`, which start programs and scripts many times and test what changes rarely, is left out unless `-All` is given, and the run's last line says so. When to run which is `process.json`, the moment "work" (`tools\process.ps1` prints it): the tests of what changed, and no full run before a commit or a push, since GitHub's build runs every test at every push (the maintainer's decision, 2026-12-16). The quick checks are no part of it: `tools/pages.ps1 -Check`. The workflow `build.yml` runs `dotnet test AxKit.sln` in Test and builds the solution in
  Release, and also builds the Store package (`publish.ps1 -Msix`); `release.yml` still tests in Release until it is
  changed the same way; `test.ps1` does neither.
  Never `dotnet test AxKit.sln` while axKit runs: it builds into the running program's `bin`. Debug alone misses
  what Release and Test treat as errors. On the computer that has the management lists beside the
  repository, it first refuses a clone whose hooks are not installed and names the command
  (`git config core.hooksPath tools/hooks`). A run that passes leaves its record in
  `%TEMP%\axkit-work\hand-back\passed-runs\<worktree>.json`, inside the folder the guard's row G17 keeps from an
  agent's writes (`Write-PassedRun` of `tools/hand-back-record.ps1`; the newest 20
  runs, the newest first): the worktree's state as the hand-back counts it and its head, taken when the run starts and
  found the same at its end, the project (none for every project), the classes named (none for the whole project),
  `-All` or not, and the time. A run that failed, was ended, or whose worktree changed under it writes none, and any
  later change of the worktree (a tracked, untracked or staged file) gives a state no record covers;
  `tools/hand-back.ps1` takes a test line such a record covers as given (below).
- `tools/build-kind.ps1` (dot-sourced): `Get-BuildKind 'play'` is the configuration every build for the tests and the window scripts takes (Test), `Get-BuildKind 'ship'` the one `publish.ps1` ships (Release), both read from `docs/axKit/test-build.json`, the closed list of the Test build; `Find-TestBuildMarker <files>` gives the files that hold the list's marker, which `publish.ps1` asks of every published assembly and every assembly its build compiled before it packs anything, refusing a find. The pass with NVDA plays the program `publish.ps1 -NoInstall -NoZip` makes, and leaves out by name the scripts of the list's `testAlone`, which need a switch the published Release does not have. `NoTestDoorTests` holds the list, the projects, the scripts and the scan.
- `tools/script-lint.ps1 -Check`: every `.ps1` is ASCII, parses, and assigns no
  local variable named like one of its parameters, and a script that takes `-Check` (the page scripts) sorts with
  `Sort-Ordinal` of `tools/ordinal.ps1`, never with `Sort-Object`, whose order differs between Windows PowerShell and
  PowerShell 7; and no script starts `dotnet test` itself (below); its header says what each rule cost.
- `tools/own-desktop.ps1` gives the scripts `Invoke-OnOwnDesktop <program> <arguments>`: the program started on a
  desktop of its own, its lines as the output and its exit code in `$LASTEXITCODE`. `test.ps1`,
  `tools/doc-checks.ps1` and `tools/check-new-app.ps1` start `dotnet test` with it, so that no window a test makes can
  take the front from the window the maintainer works in (found 2026-12-16: a test's window in front for a moment,
  and NVDA reading his window again when the front came back). Each run has a desktop of its own,
  `axkit-testrun-<process id>`: two test runs on one desktop took the front from each other's windows, and a test of
  how a window comes to the front failed (2026-12-20). A bare `dotnet test` typed by hand still runs on the
  user's desktop: use `test.ps1`.
- `tools/packages.ps1 -Check | -Write | -Resolved`: the test projects' packages (the only ones axKit takes) against
  `tests/packages-allowed.json`, the list it writes. `-Check`, one of the quick checks, compares every committed
  `packages.lock.json` with the list; `-Resolved`, in the push check, also restores the solution and compares what
  `dotnet list package --include-transitive --format json` reports; `-Write` writes the list from the lock files.
  Exit 0 when they agree, 1 when a package came, went or changed (each named), 2 when a file cannot be read. The lock
  files are held by `RestoreLockedMode` everywhere (`tests/Directory.Build.props`), so a wanted update is two
  commands in one commit: `dotnet restore AxKit.sln --force-evaluate`, which rewrites the lock files (Dependabot runs
  the same restore), then `tools\packages.ps1 -Write`. `nuget.config` names nuget.org alone, for every package and
  for the audit; the root `Directory.Build.targets` fails a project outside `tests` that takes a package or an
  analyzer the SDK did not declare, downloads a package, references an assembly by its file or has a COM reference
  (error AXKIT001), and `StackTests` refuses the restore's settings, a second `nuget.config` and a project reference or
  import outside the repository in any project file.
- The rules of the bundle that the tests hold, read off the sources in `tests/AxKit.Tests`: `LayoutTests` (references
  point one way), `ListTests` (every list is `AxKitList`), `SecondWindowTests` (no message box, dialog or bare form
  outside its list of files), `StackTests` (no package, WPF or web view outside the tests, and no committed `.dll`, `.exe`, `.nupkg`,
  `.snupkg`, `.msi` or `.jar`), `GuardTests` (the guard's rows and examples, `tools/hooks/claude-guard.ps1`), `KeyTests` (no key
  collides, and its tables name exactly the apps of `Dispatch.Apps`), `InventoryTests` (every app in every place),
  `NotesTests` (the notes name what exists and stay small), `PrivacyTests` (no e-mail address, account path, GitHub
  token or private key in any file, `.claude` included), `HookTests` and `ReleaseScriptTests` (the hooks' and the
  release scripts' shape), `ChangelogTests` (every bullet of `## Unreleased` names its apps as the release reads them), `PlainCodeTests` (no interface but Windows' COM ones, no window code in a Core project, UI Automation notifications raised by `Announcer` alone).
- `tools/AxAutomate <script or folder> (--build | --exe <AxKit.exe>)` plays the automated window checks of
  `tests/scripts` on a desktop of their own (`automation.md`). After a change to a window or to a shared piece, the folders of the apps that use it are run
  (`components.json`); the run of every app's folder before a release is given `--record`: `dotnet run --project tools\AxAutomate -c Release -- tests\scripts\<app> --build --record` enters
  each goal's result into `docs/axKit/workflow-record.json`, which is committed. It holds the windows' commands against the command
  inventory, `docs/axKit/window-commands.json`, and says after its summary when a window lists a command the file does
  not hold as it is (exit code 3 when every script passed). `--inventory write` merges what the windows list into the
  file, `rewrite` also drops what a whole app no longer lists, `off` leaves it alone; `--repository <folder>` names
  the repository when the program is not built inside one (`automation.md`, "The command inventory"). Exit codes: 0
  passed, 1 a script failed, 2 the run could not start, 3 the inventory is stale. Its other form,
  `tools/AxAutomate --reference [--check]`, plays nothing: it writes the workflow pages, or checks them, for
  `tools/workflows.ps1` (below). A third form is never typed by hand: `AxAutomate standin --stream <case> <Claude
  Code's arguments>` is the stand-in of Claude Code's stream, which a script's `claude.cmd` calls through
  `AXKIT_STANDIN` to play a recording of `tests/fixtures/streams` with no Claude Code, no network and no model
  (`tools/AxAutomate/StreamStandIn.cs` has its usage; `automation.md` section 2, "The stand-in of Claude Code").
- `tools/window-passes.ps1 -Nvda [-Check]` says the same for the pass with NVDA listening alone, which a release
  also waits on (`release.ps1` runs it; the pass itself is `.\nvda-pass.ps1`).
- `tools/window-passes.ps1 [-Check]` says which apps' window code has a commit newer than the app's last recorded
  pass on the desktop tier or with NVDA listening (`workflow-record.json`), and, where an app's newest pass is
  current, which goals of its scripts are behind all the same: a goal whose last result on either tier is not
  "passed", a goal with no pass since the window's newest change, a script with no goal in the record. Each such
  goal is said in the app's line, script by script; the goals of a live script (its `# Needs:` line names Claude Code
  signed in, the network or GitHub) are said apart, after "Live, run with -Live", since a plain run never plays
  them: they are run with `tools/run-scripts.ps1 <scripts> -Live -Record`. `release.ps1` and its rehearsal run it with `-Check` and refuse
  while it names an app; `test.ps1` does not run it, since during ordinary work the windows are ahead of their
  record. It reads and asks git; it writes nothing. `-Run` does what its lines ask for, from a snapshot of HEAD's
  commit (`git archive`'s tree in `%TEMP%\axkit-scratch\snapshot-<short id>`, `tools/window-run.ps1`): AxKit and the
  runner built once there, then the scripts folder of each app it names run from there on the hidden desktop with
  `--record`, one line per app (passed, or the failing scripts), each app's record brought into the checkout's goal by
  goal as its scripts end (`user-workflows.md` WF-6.8: what the checkout recorded at a newer commit meanwhile stays; a
  pass at a commit that is not HEAD or one before it is never counted, "recorded at a commit this branch does not
  hold"), last what is still
  named; `-Run -Only <app>, ...` runs the named apps, changed or not. A live script is never run by it: such an app is
  run script by script without them and its line says how many were left out, and an app named for its live scripts
  alone is not run at all. The checkout is free while it runs: uncommitted work is not in the snapshot, so it no
  longer refuses it (until 2026-12-22 it did, and the checkout stood still for the hours of a run). The record it
  changes stays in the working tree, to be committed. Exit codes: 0 passed, 1 a script failed, 2 refused or the build
  failed (the record as it was), 3 every script passed and the record was written beside the checkout's in
  `%TEMP%\axkit-work` (its last line names the file). `tools/window-run.ps1` holds its functions.
- `nvda-pass.ps1 [<app>]` runs the same scripts with NVDA listening, plus `tests/nvda-scripts`: the NVDA test plans as
  the assistant runs them. It takes the keyboard, so only after the user has stepped away: it says so in Windows' voice from its
  start, counts from ten to one aloud before it takes the keyboard, and does not start when a key or the mouse is
  used during that countdown (`-WarningOnly` plays the warning alone), when NVDA is not running, when
  the installed capture add-on differs from `tools/nvda-capture`, or while Caps Lock is on (the pass types on the real
  keyboard, where every letter of a script would arrive as a capital). `-Skip <app>, ...` leaves apps out and
  `-NoBuild` runs the last build again. `-Only <pattern>, ...` plays only the scripts whose name, or folder and
  name, match (`-Only '*-stream-*', 'axMedia\03-playing.txt'`): what a pass failed is heard again after its repair
  without the whole pass. `-Part <n> -Of <m>` plays one of m parts of the pass, each within the two hours a
  background task may run: the scripts in the pass's order cut by their count, folders whole where the parts stay
  even, the NVDA-only scripts in one part; `-List -Of <m>` prints every part with its count, part 1 builds and a later
  part plays that build (`-Build` builds again), and `-Part` beside `-Only` is refused. At the end of every pass the
  report is kept through `tools/redact.ps1` in `%TEMP%\axkit-work` as `nvda-report-<yyyyMMdd-HHmm>[-part<n>of<m>].md`
  (`tools/keep-report.ps1`), and the last line printed is `exit <code>`. `-Class workflow` or `-Class refinement` plays one class of the two
  (`docs/axKit/automation.md` section 3, "Two classes"), another word refused; `-List` prints the scripts a pass would
  play, each with its class, and builds, checks, says and takes nothing. `-Inventory check` or `off` gives the runner's `--inventory` mode; `-Inventory write` and
  `rewrite` are refused with words, since they also crawl the workflow graph, which must never run on the user's own
  desktop: the inventory is written on the hidden desktop, live scripts included
  (`tools\run-scripts.ps1 tests\scripts\axHelp -Live -Inventory write`, then `tools\workflows.ps1`). The spoken
  warning and the countdown are `tools/spoken-countdown.ps1`, which `tools/store-screenshots.ps1` shares; the runner
  itself (`tools/AxAutomate --nvda`, typed by hand) has no countdown and takes the keyboard at once, so it is started
  through this script. The build servers end with its two builds, and `tools/owed.ps1 -Check` runs after the pass
  without its trouble changing the pass's exit code.
- `tools/upstream.ps1` is the upstream watch (`automation.md`, "When an outside program changes"): for each outside
  program of `upstream.json` the installed version beside the one the checks last passed
  with, from `upstream.json`, and "changed" where they differ; exit code 1 when one did. Quick, no build: run it at
  the start of a session. `-Verify [<program>]` runs the checks of every changed program (or the one named) and
  writes the new version and the date into `upstream.json` where they pass; exit code 1 when a check failed, 2 when
  the checks could not run (not installed, Claude Code signed out, no network, no build). `-Check` only checks the
  file's shape. `-File <path>` reads and writes another file.
- `manual_tests/prepare.ps1 [<app>]` makes and resets the files of the NVDA test passes in `manual_tests/<app>`, spoken
  WAV files and a scratch git repository among them. Git ignores all but the script and the `_main.md` files, so a
  file a test pass needs is added to the script, never committed.

## Run

- `run.ps1 [-App <verb>] [<path>]` builds `src/AxKit` and starts one app, axChatCloud on a folder by default (`-New`,
  `-NoBuild`, `-Test`); `-App down` with no file opens `docs/axDown/tutorial.md`. The verbs are the apps' commands
  (`apps.md`). It also keeps the three background apps
  running from the same build: axStart, axClip and axHelp are ended before the build, since they hold its folder, and
  each that is not running is started hidden afterwards, whether it ran before or not, so that the hotkeys work and
  run the code just built. Before a build it also ends axHelp's conversation when that runs on hidden, with Claude
  Code and the broker of axKit Tools under it, and a broker left behind by a Claude Code that has ended: each holds the
  build folder unseen. If a window of this folder's axKit is still open then, it names it in one line and
  stops, in place of the compiler's errors about files in use.
- `AxKit.exe <verb> ...`, or a folder or a file alone, picks the app.

## The generated pages

Each is written by its script from its sources and checked with `-Check`. The checks have one list,
`tools/pages.ps1 -Check`, the one command every runner of them calls (`process.json` says which), so that no check
is missing from one of them. Never edit a page by hand: `tools/pages.ps1` writes every one of them in one run (each page's
own script writes it alone, and each ends with an exit code of its own, so that one that fails is the one named),
and the pages it wrote are committed.

- `tools/outside-calls.ps1` writes `outside-calls.md`: everything axKit reaches outside its process, from the
  `Outside call, <kind>, <what is reached>:` comment that every network request, program start and pipe in `src`
  carries. The check fails on a call without one. Run it before a commit that touches such a call (SPEC B-17).
- `tools/workflows.ps1` writes the workflow pages (`user-workflows.md` WF-7) from the scripts of `tests/scripts` and
  `tests/nvda-scripts` and the command inventory `window-commands.json`: `workflows.md`, the index, by app every
  workflow's label and under it its goals; `workflows/<app>.md`, each goal's steps with their keys and what is heard;
  `window-commands.md`, every window's commands. The generator is C#, run as `tools/AxAutomate --reference`; it
  builds the runner and plays nothing. A new script gets its label (axAutomate SPEC AU-5.2a). After a run with
  `--inventory write`, or a change to a script, run it and commit the pages with that change (WF-11.4). Without
  `-Check` it also reconciles `quiet-keys.json` with the workflow graph (`tools/quiet-keys.ps1 reconcile`).
  `-BuiltRunnerFolder <folder>` hands it a runner already built there (`tools/pages.ps1` builds one for its whole run);
  without it, or when the folder holds no `AxAutomate.exe`, it builds its own.
- `tools/apps-page.ps1` writes `apps.md`: the apps from `Dispatch.Apps`, each with its command and its folders.
- `tools/roles-page.ps1 [-Check]` writes `roles.md` from `docs/axKit/roles.json`: each actor of the work (the owner,
  the coordinator, each agent type) with what it does, decides, may run and write and never does, each line with what
  holds it; the interfaces between them; the rules of engagement with their sources and holders. `RolesTests` holds
  the table to the guard's rows, the agent types, the skills, `process.json` and the toolbox's headers.
- `tools/doc-menus.ps1 -Check` reads every menu path the documents name ("Alt+K, Apps", "the Window menu's Open windows") and fails on one the windows do not have, the names from the command inventory and the window base's code.
- `tools/guide-menus.ps1` writes the Menus section of each app's user guide, between its two marker lines, from `window-commands.json`: every menu with its commands and keys, so that no guide lists them by hand.
- `tools/apps.ps1` is the reader of `Dispatch.Apps` the other scripts share.
- `tools/components.ps1 -Json` prints the measured shape (`-Shape`) as one line of JSON for `tools/measure.ps1`, with
  what a new app of each window type must write itself.
- `tools/components.ps1` prints the page of `components.json`: the window types, their components and which app is
  on which; `-Check` holds the file to itself, and every member of a window type that an app can reach to a summary.
  `-Members <type>` (`base`, `conversation`, `editor`, `navigator`, `hotkey`, or one of the type's classes, as
  `ItemForm` for `navigator`) prints what that type gives an app, read
  from its class: what an app must write, may write and may use, each with the first sentence of its summary. Read
  it before building or changing an app on the type, in place of the class's files. `-Overrides <type>[.<member>]` says
  the reverse: for each member an app may or must replace, which apps replace it (file and line, and whether the
  override calls the base), so that a change to a member names the windows it reaches. `-Shape` prints the measured
  shape of the code: lines per project, the largest files, the window types with their replaceable members, and the
  apps with their chain of classes; numbers and names only, no judgement.
- `tools/data-flow.ps1` writes `docs/axChatLocal/data-flow.md` from `docs/axChatLocal/data-flow.json`: where axChatLocal's data
  flows, as tables and paths in words; `DataFlowTests` holds the code to the file.
- `tools/data-map.ps1` writes `docs/axKit/data-map.md` from `docs/axKit/data-map.json`: every place axKit writes, a
  table for each kind and one for each app; `DataMapTests` holds every write in `src` to the file.
- `tools/data-flows.ps1` writes `docs/axKit/data-flows.md` and each app's `docs/<app>/data-flow.md` (axChatLocal's
  aside, written by `tools/data-flow.ps1`) from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the
  targets of `tools/outside-calls.ps1`: what each app writes and reaches outside itself; `-Check` says whether the pages
  are current and the file has the script's targets; `DataFlowsTests` holds the code to the files.
- `tools/security.ps1` writes `docs/axKit/security.md` from `docs/axKit/security.json` and the `// Security rule SR-n:`
  comments in `src`: every security rule, an index by the rules of `rules.json` and each rule in full with the files
  and members that hold it; `SecurityRecordTests` holds the file and the comments to each other.
- `tools/security-concerns.ps1` writes `docs/axKit/security-concerns.md` from `docs/axKit/security-concerns.json` and
  the rules of `docs/axKit/security.json`: what could happen to the user through axKit, grouped by what was decided
  (allowed knowingly, said, a confirmation, refused, outside the threat model, open): first every concern in one
  line, then each with its reason, its cost, what remains, how a lasting yes is taken back and the ids of its rules,
  then the ids by who, then every rule named, once, with its sentence; `SecurityConcernsTests` holds the file to the
  record and to the code.
- `tools/trust.ps1` writes `docs/axKit/trust.md` from `docs/axKit/trust.json`: the table of trust, each list in one
  line first (the protected apps built, those decided and not built, the pending, the not protected, the stored
  data, the proved askers, the secure channel, the acts kept for proved askers, the apps with an inbox, and what is only proposed),
  then every entry under its own heading with where it was decided or said; `-Check` says whether the page is current and the file holds to itself;
  `TrustTests` holds the specification, the plan, the table of capabilities and the code to the file.
- `tools/benchmark.ps1 [-Check] [-Task <id>]` writes `docs/why/benchmark.json` and `docs/why/benchmark.md` from
  `docs/axKit/benchmark.json`, the tasks of `taxonomy.json`, `goal-counts.json` and `workflow-record.json`: for each
  task a level and, where
  axKit has a path, its keys, announcements, words and estimated time; `-Check` says whether both are current and the
  data holds, `-Task` prints one task's row and writes nothing; `BenchmarkTests` holds the rest.
- `tools/taxonomy.ps1 [-Check]` writes `docs/why/goals.md` from `docs/axKit/taxonomy.json`, the window scripts and the
  command inventory, through `AxAutomate --taxonomy`: the tasks a person does at a computer as activities, goals and
  tasks, every way axKit reaches each goal (navigation alone, a shortcut, a menu, the palette, axHelp step by step) and
  the lowest rung of the help ladder that needs no AI, all computed; `-Confirm`, never passed by `tools/pages.ps1`,
  also takes new ids into `docs/axKit/taxonomy-baseline.json` and confirms the goals' count of each workflow placed
  whole, after a person has looked; `-Check` says
  whether the file holds (every goal of the scripts placed once, each reach borne out by the goals, every id of the
  baseline kept) and the page is current; `TaxonomyTests` holds the code
  and the file.
- `tools/map.ps1` prints the map of `workflow-graph.json` (`workflow-graph.md` WG-2.5): by app each waypoint and
  place, how it is reached and what can be done there. `-Check` says whether the map can be made from the graph.
- `tools/graph-check.ps1` writes the baseline `goal-counts.json` (`workflow-graph.md` WG-3.3, WG-3.4) through
  `AxAutomate --bounds`: every goal of `tests/scripts` counted, the waypoint bound over `workflow-graph.json`. Without
  a switch a goal that grew keeps its old count in the baseline; `-Check` fails on a stale baseline and names every
  goal longer than the baseline holds; `-Write` takes those in, for a cut or a rename the maintainer decided; `-Page`
  prints the goals over the bounds; `-BuiltRunnerFolder <folder>` is as for `workflows.ps1`. `tools/pages.ps1` runs its check, and without `-Check` writes its baseline.
- `tools/coverage.ps1 [-App <app>] [-Unreached] [-Check]` prints, by app of `window-commands.json`, which of its
  commands a step of `tests/scripts` runs in its window (`local-help.md` LH-3.3) through `AxAutomate --coverage`: the
  app's scripts, goals and checks, its commands by mark, how many are reached (in a goal, only by a key several
  commands share, only from another folder's scripts) and how many are not; then the rows every app has and the line
  for all apps. A step's command is found as the workflow pages find it. `-App` prints one app (its name or verb),
  `-Unreached` lists the commands no step reaches under their first menu; `-Check` prints no page and fails on an app
  without scripts or a `do` step its window's app does not have. It writes nothing and holds no number.
- `tools/lint-scripts.ps1 [<script or folder> ...] [-All]` reads window scripts for faults and plays none, through
  `AxAutomate --lint` (`AxAutomate.Core` `ScriptLint`): one line a fault, `<script>, line <n>: <kind>: <what to do>`,
  the kinds step (a step the runner does not know or would refuse before a run), number (a number another script of
  the folder has), check in a goal (a goal with no step of its own before a check, or a goal of `goal-counts.json` the
  script now counts at no action or has no more), goal without a step, title (a goal or check title twice), do (a
  command its window's app does not find once in `window-commands.json`), live (a start of axChatCloud without the
  stand-in's `--claude` in a script whose `# Needs:` line is not live) and notice wait (in a live or NVDA script, the
  first key that answers a notice that arrived by itself with less than 1100 ms of wait since it was seen). Each rule
  is one the tests or the runner already hold, called and not written again. With no path it reads the scripts this
  checkout changed under `tests/scripts` and `tests/nvda-scripts` (untracked included, deletions left out); `-All`
  every script. The runner is built into a run folder of its own, removed at the end. The last line is `lint: clean,
  <n> scripts` or the counts; exit 0 clean, 1 a fault, 2 a path that names no script or a runner that does not build.
  `ScriptLintTests` holds the lint; `tools/hand-back.ps1` runs it on a unit's changed scripts, each given by its path.
- `tools/withheld.ps1 [-Reason <id>] [-App <app>]` prints the catalogue of `mcp.md` MC-7.0 from `window-commands.json`
  and `src/AxKit.Core/WithheldReason.cs`: the rows a tool may run and those withheld, every withheld command under its
  reason (the reason's words, the menus, the key and the apps, "every app" for a row all of them have), and by app the
  keys with no menu item that act. `-Reason` prints one reason (`setting`, `keyAlone`), `-App` one app. It writes
  nothing; the inventory is as fresh as the last `-Inventory write`.
- `tools/api-page.ps1 [-Check]` writes `api.md`, every command's contract (`app-kit.md` AK-2.7), from
  `window-commands.json` and `api.json` through `AxAutomate --api`: one heading an app and one line a command, what it
  takes, what it gives back beside its words, its mark, the doors it is reached through and the reason for each it is
  not. While the two files disagree it names each problem and writes nothing; `-Check` fails on a stale page;
  `-BuiltRunnerFolder <folder>` is as for `workflows.ps1`. `tools/pages.ps1` runs it.
- `tools/capabilities.ps1 [-Check] [-Rows] [-Kept]` writes `capabilities.md` and the pages of `capabilities/` from
  `capabilities.json` and `window-commands.json`: a proposal, built into no window, of how every command, tool, kind of
  step and setting is sorted under the seven permissions of a window (SPEC AX-11.16 to AX-11.29), with the askers who
  may ask each. It applies the file's rules to every row of the inventory (first match wins) and, while a row is
  sorted by nothing, a name fits no row, a rule of the security record under the tools' door is not named in the
  file, or a rule or an exception that gives Read, Edit here or Move my focus sorts a name its kept list does not hold
  for that app, names each fault and writes nothing; `-Check` fails
  on a stale page; `-Rows` prints every row with its sorting, one a line; `-Kept` prints the kept lists as the file
  should hold them, for pasting after a look at each new name. `tools/pages.ps1` runs it.
- `tools/cases.ps1` writes `cases.md` from `cases.json`, the table of how each unexpected situation is handled (SPEC
  AX-5.10). A change to how a situation is handled changes its row, then the script is run; the fields are described
  at the top of the script.
- `tools/key-map.ps1` writes `key-map.md` (every key, by key) and `key-groups.md` (the same keys by group and context, the page a user learns the patterns from) from the command inventory `window-commands.json`, `BundleKeys.cs` and
  `key-families.json`: every key, its scope and what it does in each app. Every run holds the families file
  to the inventory: a key named there as not fitting is a command the inventory has. `tools/workflows.ps1` runs it after
  its own pages, so writing the pages after an inventory change writes the key map too; alone it is run after a
  change to `BundleKeys.cs` or the families file.
- `tools/families.ps1` writes `families.md` from `families.json`: the four families (what starts something, the
  functions, the events, the sounds) and the links between them. Every run holds the file to the code: a new sound in
  `Sounds.cs`, a new file that plays one, a new menu in the inventory or a new family of keys fails until the file
  names it. It is run after a change to `families.json`, to `Sounds.cs` or to where a sound is played;
  `tools/workflows.ps1` runs it after an inventory change.
- `tools/sounds-page.ps1` writes `sounds.md` from `families.json`: every sound in a user's words, grouped by the kind
  of moment, with when it is heard and the switch that turns it off. Every run holds each sound's switches to the
  command inventory (`window-commands.json`) and fails on a sound without its words. It is run after a change to a
  sound's or a kind's entry in `families.json` or to a sound's menu item; `tools/pages.ps1` runs it.
- `tools/sound-try.ps1 -File <candidates> [-Play <numbers>] [-NoBuild] [-Say <before>,<with the sound>,<after>]`: candidate sounds for the maintainer's ear; with `-Say`, Windows' voice names each candidate and speaks three texts with the sound before the second, so that it is heard as it will be among spoken rows
  (rule 13: a sound is given to a kind only by his ear). The file holds one candidate on a line, "name; a few
  words; the call", the call one of `WaveTone`'s makers with its numbers (`Notes 0.45 392:30 783.99:55`); a sound
  axKit has already can stand beside the candidates. With the file alone it lists them and plays nothing; `-Play`
  plays the numbered ones on this computer's speakers, only at his word. The player is `tools/SoundTry`, which makes
  each sound with `WaveTone` itself, so the line he picks is built into `Sounds.cs` number for number.
- `tools/spoken-sound.ps1 -Sentence <words> -Path <file.wav>`: records one sentence in Windows' own voice (SAPI's
  default, 11,025 samples a second, 16 bits, mono) into a WAV file that axKit carries as a sound of its own, for a key
  whose work is not built yet (axStart's AS-4.4); the recordings live in `src/AxKit.Core/Audio/Spoken`, read by
  `SpokenSounds` and played through the door. It prints the voice and the size, and holds nothing of the computer.
- `tools/owed.ps1` prints the owed page: everything tested in code and not yet heard or tried for real, by kind (a
  hearing with NVDA, a live check with a real outside program or situation, a window check on the hidden desktop, a
  test in code), from the rows of `cases.json` that carry `owed`, the entries of `owed.json` and the Owed sections of
  `nvda-test-record.md`. An entry leaves when its source changes; `-Check` refuses an entry whose kind cannot be told.
- `tools/open-work.ps1 [-Release <version>] [-Chat <folder> [-Since <yyyy-MM-dd>]]` prints the inventory of open
  work: every place where something unfinished can stand, with what it holds now (the priorities list by release, the
  asks, the outside reports by state, the other lists beside the priorities, what is owed, the plan's entries, the
  documents that say something is not built, stashes, branches and worktrees, GitHub's open pull requests and issues,
  the assistant's memories that speak of open work); with `-Release`, also the open items of that release a commit
  names, and "The plan's fields" of that release: what is missing or disagrees among Next step, Order, Waits on, the
  asks and Outcome (`working-process.md` section 6). It changes nothing and takes no `-Check`. `-Chat` also writes the
  chat logs out as plain dialogue into a folder outside the repository, for the reading of asks and promises that
  never became an item. It is the first step of a release's inventory (`working-process.md` section 9.5). With
  `-Release`, under the priorities list, "Open items a commit names": every open item of that release that a commit of
  `main` names on its item line (`Item:` or `Item done:`, read as `tools/items.ps1` reads them for the commit-msg
  hook), with how many commits name it and the day and short id of the newest, the item named longest ago first; the
  sweep closes each or notes why it stays.
- Each of the page scripts above takes `-Check`, which writes nothing and fails when its page is stale, or for the three that
  print their page, when its source does not hold; the quick checks (`tools/pages.ps1 -Check`) run them all.

## Publish, install, release

- `publish.ps1` makes the self-contained exe, the installer and the guide in `publish\`, zips them and, run without
  a switch, installs: it replaces the axKit installed for this Windows account and stops and starts again its
  background apps. `-NoInstall` only builds, which is what the development computer uses, where no installed copy is
  kept; `-NoZip` and `-ZipOnly` are the release workflow's two halves.
- `publish.ps1 -Msix` makes the MSIX package for the Microsoft Store in `publish\AxKit-<version>.msix` (SPEC AX-13,
  `store-distribution.md`): a folder publish, `tools/make-manifest.ps1` for its manifest from the apps listing,
  `tools/make-icon.ps1 -Png` for its images, the licence and the notices as in the zip, makeappx from Windows Kits or from `tools/get-sdk-tools.ps1`, which
  fetches the Windows SDK's packaging tools into `tools/sdk` once. A local test registers
  `publish\msix\package\AppxManifest.xml` with `Add-AppxPackage -Register`, Developer Mode on.
- `install.ps1` and `install.cmd`: the per-user install (`-Uninstall`, which keeps the settings and says where;
  `-Uninstall -RemoveSettings`, which removes axKit's two AppData folders too, never Documents, SPEC AX-2.1a). Before it changes anything it stops the
  background apps that run from the installed folder (or from an earlier name's), and those alone: a copy that runs
  from another folder, a build from the source, is left alone and named.
- `release.ps1 <version>`, after a `## <version>` section in `CHANGELOG.md`: its checks (below), the outside-calls page
  alone (it runs no tests: GitHub's build ran them on the commit, and runs them again on the release's own commit), the version, the commit, the tag, the push; then it waits for the draft GitHub Actions builds, signs its zip
  with the release key and publishes it (`tools/sign-release.ps1`), and that release is what the apps update from.
  Only at the maintainer's word. It refuses while the newest build of `origin/main` on GitHub is not a success: that
  build compiles the whole solution, `src/AxKit` and the tools among it, which no check on the development computer
  does. When a push inside it is refused (the pre-push hook runs the checks of `process.json`'s moment "push") or fails, the commit and the tag are in
  the clone and nothing is on GitHub: it says so and prints the two ways on as commands to type (push `main`, wait
  for its build, push the tag, `tools\sign-release.ps1 <version>`; or delete the tag, `git reset --soft HEAD~1` and
  put the project file back), and a second run of the same version says them again.
- `release.ps1 -Rehearse [<version>] [-WithTests]`, before a release: the rehearsal. It makes the real run's checks
  (the branch, behind origin, the hooks setting, the release key's file, uncommitted files, the changelog section,
  the windows' recorded passes, the version and the newest build of `origin/main`; of the given version, or of the newest released section;
  with a version also the steps of its checklist, `tools/release-steps.ps1 -Check`) and asks
  GitHub every question the real run and
  `tools/sign-release.ps1` ask, through the same functions and so with the same command lines, about what is already
  there: the build of main's newest commit and the newest published release. It commits, tags, pushes, signs and
  publishes nothing (it only fetches origin), takes a few seconds, and runs `test.ps1` only with `-WithTests`. Exit
  code 0 when every check passed and every question was answered sensibly; uncommitted files are named as what the
  real run would refuse and do not change the exit code; a failing question is shown with its command and output.
  The parts of the script that talk to git and GitHub otherwise run only in a real release; `ReleaseScriptTests` reads both scripts for the shape that keeps the rehearsal harmless.
- `tools/release-steps.ps1 [-Version <version>]`: the checklist of a release, the steps of `process.json`'s moment
  "release" in their order, each with its state: done (the day and what was seen), owed, owed again (a file under
  `src` changed in a commit after its record; notes files and documents do not count), or held by `release.ps1` or
  its script. Without `-Version`, the newest section of `CHANGELOG.md` not yet tagged. `-Version <version> [-Name
  <word>] -Done <step> -How <words>` records a step done by hand (a step whose `record` in `process.json` is `before`
  or `after`) into `docs/axKit/release-record.json`, with the day and the commit of HEAD, in place of an older line of
  the same step; it refuses an unknown step, a step a script holds, an empty `-How` and a change not committed under
  `src`. `-Version <version> -Check` fails, naming each step and the line to run, while a step owed before the release
  is not recorded or is owed again: `release.ps1` and its rehearsal (given a version) run it and refuse.
  `-Summary` is the line of `tools/session-start.ps1`: the steps after the tag (the Store) of the newest release not
  yet recorded. `ReleaseStepsScriptTests` holds it.
- `tools/sign-release.ps1 <version>`: signs a release's draft with the release key and publishes it; `release.ps1`
  calls it last, and it is run alone when a release stopped there (`-Rehearse` asks its questions only). Before
  anything else it refuses a key that is not the apps': the public half of this computer's key must equal the
  constant in `AxKit.Core/Updates/ReleaseSigning` (`install.cmd` holds the same; `ReleaseKeyTests`). It waits for the
  release workflow by asking every 20 seconds, 40 minutes at most, and takes the zip only with GitHub's provenance
  from the workflow `release.yml` itself, not from any workflow of the repository, and only when that provenance
  names the release's tag and the commit this clone holds for the tag.
- `tools/store-submit.ps1 <version> -WhatsNew <file> [-Submit]`, after a published release and only at the
  maintainer's word: the release's `AxKit-<version>.msix` from GitHub, its provenance checked as the zip's is, into a
  new submission in Partner Center through
  `tools/EdgeDrive` (store-setup.md sections 5 and 6): Start update, the package dropped and saved, "What's new" written
  from the file and read back; `-Submit` also sends it for certification, without it the draft is left ready. It stops
  with what it saw at any step that does not hold, and at a sign-in page, which is the maintainer's. It drives only
  the Edge it starts, on the release profile: when the debugging port 9222 already answers, the Edge of an earlier
  run on that profile is used again and said, and any other program stops the script, named. `-Rehearse` reads
  only: the package on GitHub and the overview's state.
- `tools/release-key.ps1 <command>`: the release key (SPEC AX-3.4), kept in `%LOCALAPPDATA%\AxKit-release\release-key.bin`
  for the Windows account. `public` prints its public half, which must equal `AxKit.Core/Updates/ReleaseSigning`'s;
  `sign <zip>` and `verify <zip>` are `tools/sign-release.ps1`'s steps; `new` made the key once and refuses while one
  exists. `export <file>` writes a backup under a passphrase that is piped in (never an argument, never printed),
  refusing an existing file;
  `import <file>` puts the key back from one on a computer that has none, never replacing a key. The backup lives in
  the private repository `KyleKeane/AxKit-keys`, cloned as `..\axkit-keys` (`development-environment.md` section 2):
  `Get-Content ..\axkit-keys\release-key.passphrase.txt | .\tools\release-key.ps1 import ..\axkit-keys\release-key.backup`,
  and the same with `export` and a new file name for a new backup.
- `tools/release-notes.ps1 <version>` prints a version's section of `CHANGELOG.md`: the release notes, for the release
  workflow and `release.ps1`'s check. `tools/reporter-token.ps1` writes the reporter token's file for a release build
  from the workflow's secret and removes it after (`reports.md` RP-6.2); `publish.ps1` calls it.
- `.github/workflows`: `build.yml` tests every push to every branch and every pull request; `release.yml` builds a
  `v*` tag into a draft GitHub release. `.github/dependabot.yml` keeps the actions and the test packages current.

## The Store

- `tools/store-screenshots.ps1` takes the listing's screenshots, with the user away: its windows open in front, so
  Windows' voice says so and counts from ten to one first, and a key or a mouse move during the countdown stops it
  (`tools/spoken-countdown.ps1`, the countdown of `nvda-pass.ps1`).
- `tools/EdgeDrive` drives a Microsoft Edge window over the DevTools protocol, one command per run, for Partner
  Center's website (`store-setup.md` sections 5 and 6); `tools/store-submit.ps1`, above, does a release's
  submission with it. There is no route through Microsoft's API, since the account is an Individual account
  (`store-setup.md` section 2).

## The assistant's tools

Each removes a mistake the assistant made again and again: the mistake is in the script's header. The assistant uses these in place of a command
made up for the occasion.

- `tools/toolbox.ps1 [-About <words>] [-For builder|coordinator|writer] [-Starters] [-Check]`: the page of the standing tools, one line a script (its path, the
  first sentence of its synopsis, its options), read from the scripts' own headers with PowerShell's parser, so it
  is never written by hand and never stale; `-About` prints the whole header of each script whose path or synopsis
  holds the words. Printed for the assistant at the start of a session and after a summary of the context by a
  SessionStart hook of `.claude/settings.json` (startup, resume and compact), before anything is written
  for the occasion (a fix was once proposed that `tools/item.ps1` had had for three weeks). Each script says in its
  header's `.ROLE` its group, its users and one example that runs as written from a worktree's root (`Group: find`,
  `For: builder, coordinator`, `Why:` for a coordinator's tool, `Example: .\tools\touches.ps1 -Changed`); the four
  scripts the guard keeps for the maintainer have theirs in the script's table until their headers carry one.
  `-For builder` prints the builder's page, under 120 lines, in the order of a builder's work (find, test, window,
  check, write), each tool with its sentence and its example, and last the coordinator's tools with why each is
  not a builder's; `tools/brief.ps1` names it in every builder's prompt. `-For writer` prints the same page for a
  writer, the agent that changes documents and tables alone: the builder's groups, holding the scripts whose `For`
  line names `writer` (its `mayRun` in `roles.json`, which `RolesTests` holds to the `For` lines both ways).
  `-For coordinator` prints every group.
  `-Starters` prints, for every script, what starts or names it (hooks, GitHub's build, `process.json`, the rules,
  other scripts, tests, documents), the day of its last change and whether it was written for one occasion: the
  inventory a clean-up of the tools starts from. `-Check`, among the quick checks: every script has its synopsis
  and its role, a known group and users, a coordinator's tool its Why, an example that names the script and parses,
  and the builder's page stays under 120 lines.
- `tools/to-file.ps1 <file> <command> [<options>...]`: a long output kept out of the conversation, in place of `*>`
  (which writes UTF-16 in Windows PowerShell 5.1) or a redirection made up for the occasion: every stream of the
  command, a program's error output included, goes redacted into the file as UTF-8 without a byte order mark, its
  last line `exit N`; the console gets one line (the file, its number of lines, the exit code), and the script ends
  with the command's exit code. The options are handed on by their names as written
  (`.\tools\to-file.ps1 $env:TEMP\axkit-work\pages-check.txt .\tools\pages.ps1 -Check`). `ToFileScriptTests` holds it.
- `tools/usage.ps1 [-Since <time>] [-Transcript <file or folder>]`: what a session of Claude Code used, in tokens, by
  model and by agent (the main conversation and each subagent): calls, fresh input, output, cache written and cache
  read, a line for each, by model, and the sum. With no `-Transcript`, the newest session of this project's
  transcript folder; `-Since` counts from a time on. Numbers and model names only, never a line of a transcript's
  text, and every line goes through `tools/redact.ps1`; a file with no usage line is refused. It prices nothing. The
  page ends with what it can read of the clear point's conditions (the conversation's size, in tokens the newest
  answer read in, and how long ago the newest agent transcript was written) and says which it cannot read.
- `tools/quiet-keys.ps1 add|remove|reconcile [-Node <node> -Action <key> -Why <reason> -Note <sentence>] [-LikeOthers]`:
  `docs/axKit/quiet-keys.json` changed by one call, as text (every byte outside the entries stays), refusing what
  `QuietKeysTests` refuses, in its words. `reconcile` reads `workflow-graph.json` as that test does, takes out the
  entries that are no longer quiet edges, names every quiet edge the file lacks (exit 1) and, with `-LikeOthers`,
  gives it the reason and note of the same key at another app's same place; it never invents a reason.
  `tools/workflows.ps1` runs `reconcile` at every write (after `--inventory write`, and in `tools/pages.ps1`), so an
  entry that is no longer a quiet edge leaves by itself and is named; a missing edge still waits for its reason. Its
  helper is `tools/tracking-lines.ps1`.
- `tools/owed.ps1 add -Type <hearing|live|window> -Words <sentence> | change -Find <words> -Words <sentence> | done
  -Find <words>`: the entries of `docs/axKit/owed.json` written one call each, as text, refusing what `owed.ps1 -Check`
  refuses (a kind off the list, a `(heard by ...)` script that is not there); `-Find` must hold in exactly one
  entry, or the several are listed and nothing is written. Without a command it prints the page, as before.
  `-Line <n>` names an entry by its line in `owed.json` (alone or with `-Find`, for `change` and `done`); when several
  entries hold the words, each is listed with its line number and its first 100 characters. `change ... -Append
  <words>` adds words at an entry's end, before its `(heard by ...)`, in place of `-Words` (a reason written onto a
  long entry). On the page an entry heard by a script leaves only while git says the script has not changed since
  its pass with NVDA (a commit after the pass, or a change not committed, keeps it until a pass at or after it).
- `tools/scripts-with.ps1 <words> [-Key <key>] [-App <app>]`: the window scripts (`tests/scripts`) that hold a
  sentence, a goal or a key press, each line as `<app>/<script>:<line>: <text>  [in Goal: <title>]`; `-Key` finds the
  `keys` lines that press that key whole, without regard to case; given both, a line must satisfy both. In place of a
  helper written for the occasion.
- `tools/families.ps1 add|set -Kind <id> ...`: one kind of event's entry of `docs/axKit/families.json` written from
  its fields (`add -Kind -Family|-After -When -Starts a,b -Words -Apps [-Sounds] [-Note] [-HeardWhen "Sound=when;;..."]`;
  `set -Kind` and the fields to change), as text, refused with the file's own reasons (an action or sound the file
  lacks, two sounds without their `heardWhen`). It names, and never edits, the lines of the code the change needs:
  the value of `EventKind.cs` and its place, the row of `EventPresenter.Given()`, and the pages to write again.
  Without `add` or `set` it writes the page or checks it, as before. Its own options are in `tools/families-write.ps1`.
- `tools/show.ps1 -Spec <id> | -Prefixes | -Heading <file> <words> | -Lines <file> <n>[,<n>|a-b] | -Entry <json file> <words>`:
  reading without whole files, every line with its file and line number and whole however long: the one decision of
  whichever SPEC defines the id (`AX-7.2`, `FR-2.10`, `TK-5a.1`), one section of a document or a notes file, chosen
  lines, or the entries of a tracking file that hold the words (the line, or the object spread over lines). An id is
  found only where it is defined, at the start of a bullet, a heading or a table row, never where another decision
  names it; the ids of a prefix in the script's one table (EV-, LH-, MC-, AK-, SR-) are looked for in the one
  document that table names (a JSON file by its entry, `"id": "SR-1"`), and only there, every other prefix in the
  `SPEC.md` files. `-Prefixes` prints that table, one line a prefix and its document: `tools/trace.ps1` reads it, so
  that the trace asks for no id show.ps1 could not find. An id not found exits 1, with the words that say what was
  looked for.
- `tools/changes.ps1 [-Diff <file>] [-Unit <unit file>] [-Repository <folder>]`: a worktree's own changes, read only,
  for a contributor without a shell (the development server's tool `changes`): one line a file changed since the
  unit's base (the base of the unit file when it names a commit here, else the common base with origin/main, else
  with main), committed or not, untracked files included, each as `<state> +<added> -<taken> <path>` (the state added,
  changed, deleted or renamed, a renamed file's path `old -> new`); with `-Diff`, that one file's diff against the
  same base. It changes no file, no index and no ref. The main checkout is not refused. `ChangesScriptTests` holds it.
- `tools/touches.ps1 <path or app>... | -Changed | -Check`: the page of what a change to a file, a folder or an app
  touches and owes, joined from pages that exist: the apps reached (by window type for a shared file of
  `AxKit.Forms`), the `Security rule`, `Data written` and `Outside call` comments of the files with their records
  (`security.json`, `data-map.json`), the tests to run with the ready `test.ps1` line (for a shared file also the
  test project of each app reached whose tests name the file's type, with the ready `-Test` list of the commit
  step; `TouchesScriptTests`), the classes a plain run of those leaves out, each with its `test.ps1 -Class` line: the
  slow classes that hold a file, another project's classes that name it, and, for a file under `src` or `tests`,
  another project's classes that read every file of that folder (a ratchet over all the code, a check of words, notes
  or tests, such as `HandKeyTests`, `CasesTests` and `TempFolderTests`; for axKit's own tests the line is
  `.\test.ps1 AxKit`, the whole project), the window scripts owed (when six apps or fewer are reached, also each app's scripts
  under `tests\nvda-scripts` as owed a pass with NVDA; an app is reached by its second window type as well, as
  `components.json` names it, so a change to the hotkey window reaches axTemplate), the
  documents and the open items that name the file. Read before a change; `-Changed` takes the files changed against
  `origin/main`. `-Check`, among the quick checks: the page can be printed for every project folder under `src`.
- `tools/replace.ps1 -File <path> -Old <text> -New <text> [-All]`, or `-Pairs <file.json>` (an array of `file`, `old`,
  `new`, `all`): exact replacements, each text found once (or every time, with `all`) or nothing is written; the
  texts take the file's own line ends, and the file keeps its byte order mark and line ends. In place of a hand-made
  `ReadAllText`, `Replace`, `WriteAllText`, which can miss its text and go on. With `-Pairs`, the JSON file is written
  with the Write tool, never through a shell, so that no backslash, dollar sign or quote of the texts is touched on
  the way (a perl one-liner or a heredoc swallows backslashes, reads `$14` as a capture group and writes LF into a
  CRLF file).
- `tools/push-and-watch.ps1 [-Minutes <n>]`: the push of main through `tools/native.ps1` (the pre-push hook runs the
  push check), then a wait for GitHub's build of exactly the commit pushed, by its full id read before the push; one
  line at the end and exit 0 (success), 1 (refused or failed) or 2 (no build in time). Run as one tracked background
  task, committing nothing meanwhile.
- `tools/commit.ps1 -Subject <line> -Body <text> -Item <words> | -ItemDone <words> | -ItemNone <reason> -Paths
  <paths> | -All -By '<model>'`: a commit with the item line of rule 9 and the attribution (`-By`, the model that
  wrote it as the session's attribution names it, is required: a default once signed for another model), the message as UTF-8 without a byte
  order mark, only the paths named staged; the commit-msg hook still runs. The whole step in one call, in place of
  a script written around it: `-BodyFile <file>` reads the body from a text file written with the Write tool (no
  shell touches a quote, a dollar sign or a backslash of it); `-Pages` writes every generated page again first and
  then runs the quick checks; `-Test <names>` runs those test projects after them (`all` for every one), `-Slow`
  with their slow set; `-Class <words>` runs the test classes whose name holds a word, slow or not, each in the
  test project that declares it, as a step of its own after the tests (`-Class GuardTests, CommitScript` after a
  change to the guard or to this script), and a word no test class has ends the script before any test runs. The
  item's words are asked first of all (`tools/item-of-commit.ps1 -Check`), so that words naming no item end the
  script before the pages and the tests, not at the commit after them. A step that fails commits and stages nothing, exits 1 and prints its failing lines with the
  file that holds all of it; after a commit of `-Paths`, one line names what the working tree still holds. What
  the change owes is asked by the script, before anything runs: a commit of documents alone (every path a `.md`
  file or under `docs`) with no `-Test` and no `-Class` runs the tests of axKit; whenever tests run, axKit's run
  first; a test project that `tools/touches.ps1` names for the files of the commit and `-Test` does not is refused
  by name, unless `-TestsLeftOut <why>` says why, which the message keeps as "Tests left out: <projects>: <why>";
  and a change at a line that holds a security rule or an outside call (the comments "Security rule SR-n:" and
  "Outside call, <kind>, <what>:", in the changed lines, the two lines around them, or a new file) is refused
  unless `-SecondReader <who>` names its second reader, or `none, <why>`, kept as "Second reader: <words>"; and a
  change of the apps' code (a file under `src` that is no `.md` file) with no change of `CHANGELOG.md` in the same
  commit is refused unless `-NoChangelog <why>` says why nothing changed for the user, kept as "No changelog line:
  <why>" (the maintainer's yes of 2026-12-22).
- `tools/brief.ps1 <name> [-Reader <worktree or commit> [-Round <n> -Findings <file>]] | -Built <name> [-Worktree <path>]`:
  the prompt an agent is started with from the brief
  `..\axkit-management\.process\brief-<name>.md`, never typed by hand: for a builder, its brief, the pushed commit
  its worktree stands on, the section of the rules (`working-process.md` section 3), the builder's page of tools
  (`tools/toolbox.ps1 -For builder`), that the maintainer may be at the computer and other builders beside it, the
  window scripts the brief names, the plain form of a command and the form of its one report (the length the brief
  gives, and its report section when it has one); with `-Reader`, the prompt of a second reader of the work in that
  worktree or of that commit, read only, with the brief's section "For the second reader" in its own words, ending
  in one plain line; `-Round 2` (and on) with `-Findings <file>` asks a reading of the mends alone, each finding of
  the file closed, not closed or made worse. The first line, starting with `#`, says how to start the agent (its
  model, a worktree or none, and the agent type: the brief's optional `Type: <name>` when `.claude/agents/<name>.md`
  is there, else general-purpose), and under it, for the coordinator, one line `# Not in the repository: ...` for
  each path, test class or commit the brief names that is not there (said, never refused). A builder's brief must
  have each of the lines `Unit:`, `Item:`, `Model:` (Opus or Sonnet), `Class:` (trust or ordinary), `Files:`,
  `Tests:`, `Done when:` and `Not in this round:` at the start of a line, or it is refused (exit 2), each missing line
  named; the unit file, the record the hand-back is judged against, is written to `%TEMP%\axkit-work\units\<unit>.json`
  (unit, item, model, type, class, files, tests, scripts, doneWhen, base; `-UnitsFolder` names another folder), and
  the prompt ends with the hand-back command, which names the unit file and the report file beside it
  (`reports\<unit>.md`). It also refuses a brief that is not there (exit 2) and a commit not pushed (exit 1).
  `-Built <name>` removes a built brief from its folder only when the folder's git holds it as it
  is (else it keeps it and says why, exit 1); with `-Worktree <path>` it also says whether the record of brings
  holds the worktree's commit and nothing is left uncommitted there ("free to go"), and removes neither the
  worktree nor its branch. `BriefScriptTests` holds it.
- `tools/wave.ps1 <brief> [<brief> ...] | -Status`: the start of a wave of builders, from the checkout's root,
  before they start; every check runs whatever the one before said, one line a check: brief (each brief has its
  required lines: `tools/brief.ps1` is run on it, its unit file written to a scratch folder and taken away again; its
  "# Not in the repository" lines said as notes), pushed (the commit in hand is origin/main's), clean (the checkout
  holds no change not committed), files (no file in two briefs given, in a brief and a unit in flight, briefed,
  running or handed back, or in a brief and the changes not committed of any worktree; `owed.json`,
  `quiet-keys.json` and `planted-faults.json` passed over), slots (at least one test-run slot free now, else each
  holder named); then the builders in flight against the test slots; the last line `wave: ok, <n> brief(s) may
  start.` or `wave: refused, <n> to mend.` It does not read the command inventory or GitHub's build: those two
  conditions of a wave's start are steps by hand (`process.json`, the moment "wave"). `-Status`: one line a unit of
  `%TEMP%\axkit-work\units`, `<unit>: <state>` with its worktree and commit, the state the last that holds of
  briefed (its unit file), running (its worktree, with no hand-back that holds), handed back (`Test-HandBack` ok),
  brought (the record of brings holds its worktree at its head), committed (the first commit of main since its base
  whose message names the unit, or that follows its bring and changes one of its files) and pushed (origin/main
  holds that commit); each unit is kept as an entry of the list `builds` beside the checkout
  (`..\axkit-management\builds`), through `tools/items.ps1` inside the lists' one lock, written only when a value
  changed; a folder with no `list.json` of the lists' format is said and left alone. Exit 0 when every check passed
  (always for `-Status`), 1 when one did not, 2 on a usage error. It takes no switch named `-Check`.
  `WaveScriptTests` holds it.
- `tools/contributor.ps1 -Worktree <path> -Model <sonnet|opus> -Agent <id> -Out <file> [-Prompt <file>] [-Role
  builder|writer] [-Print]`: starts a contributor, a local Claude Code (`claude -p`) in a worktree the coordinator
  made, with the development server alone as its MCP and no shell (`docs/axKit/dev-mcp.md` DM-7); it writes the
  contributor's prompt itself (`<id>.prompt.md`: its standing words, the entry lists from `hand-back-record.ps1`, the
  tools checked against `dev-mcp.json`; `-Prompt` only adds a line after them), builds `tools/AxDevMcp` into
  `%TEMP%\axkit-scratch\axdevmcp-<id>`, and refuses the main checkout and a plan without its priorities or builds
  folder. `-Print` writes the prompt and the configuration and prints the command and starts nothing. Coordinator only. `ServerPlaceTests` holds it.
- `tools/flag-friction.ps1 -Kind <kind> -Words <one line> [-Item <words>]`: a contributor's flag of an awkward,
  repeated or brittle step, one line beside its unit's report (`<report>.frictions.jsonl`); the four kinds and the one
  line are held by the script (exit 2). Reached through the development server's tool `flag_friction`. The kind
  `related`, the same tool with its argument `item`, is a note of related work of the plan: `-Item` names the plan's
  item by the words of its title (required for related, refused for the other kinds) and `-Words` says what bears on
  it; its line has the field `item`. The coordinator answers each with `tools/intake.ps1`. `FlagFrictionScriptTests`
  holds it.
- `tools/AxDevMcp`: the development MCP's two servers (`AxDevMcp.exe dev` for a contributor's worktree, `coordinator`
  for the main checkout), each refusing every call in the other's place; the tools and the type of each argument are
  `docs/axKit/dev-mcp.json`; a usage line a call goes to `%TEMP%\axkit-work\usage-dev-mcp.jsonl`, never an argument's
  value. `tests/AxDevMcp.Tests` holds it.
- `tools/frictions.ps1`: the friction review and the named inventories. `-Inventory [-Since <ISO date>] [-Moment
  phase-close|pilot-round]` counts, by kind, the frictions in the coordinator's and the builders' records since the
  last release's tag (`docs/axKit/frictions.json`: the development MCP's usage log, where a call whose exit code is not
  0 is a `tool-failed`, and the contributors' flags among its sources; the tools never called printed apart) and writes
  the page to the notes folder's `frictions` folder; `-Pilot [-Since <ISO date>]` prints the pilot's measures: the
  share of each contributor's steps done through the server's tools (`docs/axKit/scores.json`, `serverSteps`), the
  failures by tool, the flags by kind and those recurring across agents, the tools never called and the hand-backs per
  unit; `-Liability -Kind <id> -Words <one line>` prints the item line of a spot fix, refused for anything not a
  liability of the table; `-Inventories` prints `docs/axKit/inventories.json` by moment; `-Check` holds the three
  tables (`scores.json` too), among the quick checks. Coordinator only; the records are read as data and every excerpt
  is cleaned of paths, names, addresses and tokens. `FrictionsScriptTests` holds it.
- `tools/scores.ps1 -Unit <name>` or `-All [-Since <ISO date>]`: the pilot's scores, by the table
  `docs/axKit/scores.json` (each kind of event with its points and why; a flag's points held back until the
  coordinator writes its retirement in the table's `retired`). Reads the usage log, the contributors' flags, the
  hand-back records, the record of brings and the unit files, and writes one trajectory line per unit to
  `%TEMP%\axkit-work\scores\trajectories.jsonl` (its calls in order, its flags, its hand-backs, brought or not, the
  events it earned and its score; `-Unit` replaces that unit's line alone), printing one line per unit. Points go to
  outcomes, never to the number of calls; the lines are for the analysis of the tools, never a judgement of a model.
  Coordinator only. `ScoresScriptTests` holds it; `tools/frictions.ps1 -Check` holds the table.
- `tools/assign.ps1`: the queue of the builds list, on the states and the collision check of `tools/wave.ps1`
  (dot-sourced). `-Next -Role <builder|writer> -Agent <id> -Worktree <path>` gives the first ready unit to one agent,
  by the entry's Order and then its name, and prints one JSON line (exit 3 when none is ready, with why); the same
  agent asking again from its worktree gets the same unit. `-Status` shows each unit's state. `-Expire` gives back the
  taken units past their Hours (a brief's line `Hours:`; without it a unit never expires). `-Release -Unit <name>`
  gives one back; `-Refuse -Unit <name> -Why <words>` keeps one from the queue. `AssignScriptTests` holds it.
- `tools/hand-back.ps1 -Unit <name> -Report <file>`: a builder's hand-back, from its worktree's root (the main
  checkout is refused, exit 2), as one background task, since it runs the tests and plays the changed window
  scripts. It holds the conditions of the moment hand-back (`process.json`), every check run whatever the one before
  said: unit (the unit file `%TEMP%\axkit-work\units\<name>.json` is there and reads); files (every file changed since
  the unit's base, committed or not, untracked included, is the unit's, a generated page or an entry of `owed.json`,
  `quiet-keys.json`, `planted-faults.json`, `test-proofs.json` or `developer-documents.json`); kept (none is kept by the guard's table); pages (`tools/pages.ps1
  -Check` passes); touches and test-1, test-2, ... (each test line of `tools/touches.ps1 -Changed` runs green, its
  window lines named and not played; a line is not run and passes, saying "passed at <time> on this state, taken as
  given", when `test.ps1`'s record of a run that passed on the same state and head covers it, `Find-PassedRun`: the
  same project or every project, the same classes or more, the whole project covering named classes only with `-All`;
  the runs are read from `passed-runs` under the records' folder alone, inside the guard's row G17; every line no
  record covers runs, and the commit on main runs its tests again); lint (the changed window scripts through `tools/lint-scripts.ps1`, each by its
  path); play (each changed script of `tests/scripts` plays once through `tools/run-scripts.ps1`, one of
  `tests/nvda-scripts` named and not played); notes (within NotesTests' limit); numbers (each added window script's
  number free here and on origin/main); faults and fault-1, fault-2, ... (each test class the work gave a `Holds`
  trait has its entry in `planted-faults.json`, proved by a run, and each entry added or changed, for a unit of class
  trust each over its files, is tried by `tools/planted-faults.ps1 -Try`); proofs (each test method added or changed
  has its entry in `test-proofs.json`, `tools/test-proofs.ps1 -Changed`); counter (each test class added or extended
  has its counterexample, and no test asserts nothing or literals alone, `-Counter`); proofs-try (each entry of
  `test-proofs.json` added or changed, and each that names a test method added or changed, planted in one copy and
  its tests seen to fail, `test-proofs.ps1 -TryNew -Base <the unit's base>`; present only when there is one); report (the report has its four headed
  parts, "Decisions the brief did not make", "Not verified", "Looks wrong, not touched" and "Changelog"); state (the
  worktree did not change under the checks). It writes the record `%TEMP%\axkit-work\hand-back\<worktree>.json`
  (unit, worktree, base, head, state, at, verdict, checks, report, tries: the runs of this worktree for this unit,
  this one included, and passedRuns: the folder the passed test runs were read from) and each check's output beside it, in
  `hand-back\<worktree>\<id>.txt`; its last line is `hand-back: ok` or `hand-back: refused, <n> to mend`. Exit 0, 1
  or 2 (usage). `tools/hand-back-record.ps1`, dot-sourced, holds the record: `Test-HandBack <worktree>` says whether
  it is there, ok and still the worktree's head and state (the SHA-256 of git's status, its diff against HEAD and each
  untracked file's bytes), with its passed test runs read from `passed-runs` under the records' own folder, and names
  the first condition that fails (no record, does not read, refused, other passed runs, other head, state not read,
  stale state); the bring and `wave.ps1 -Status` ask it, and the hook that keeps a builder from
  stopping will. It also holds the guard's kept paths, the notes' limit and a script's number, which the bring judges
  again. `HandBackScriptTests` holds both.
- `tools/intake.ps1 <unit> [-Answer <n> -Reflect <improves: spec> | -Item <words> | -Drop <why>] [-Answered] |
  -Backlog`: the coordinator's intake, the step between a unit's report and its bring. With the unit alone, one page
  in plain lines: the unit's hand-back verdict and each failing check with its first line, the report's parts
  "Decisions the brief did not make", "Not verified" and "Looks wrong, not touched", the files changed outside the
  unit's files, each flag and note beside the report numbered with its answer when it has one, and the unit's tool
  calls in the development server's usage log (the count by tool, the failures, the longest). Each flag and note is
  answered once it is read, by one of three (the maintainer's words of 2026-12-27: all the feedback in one place for
  the reflection phase, only true blockers at once, what exists improved before anything is added): `-Answer <n>
  -Reflect '<improves>: <spec>'`, the default, sends it to the reflection backlog,
  `..\axkit-management\reflection\backlog.jsonl` (time, unit, agent, kind, the flag's words, the spec, improves: the
  existing tool or words it improves, or `new`, which must say `because` and why no existing tool fits, else it is
  refused); `-Item '<words>'` when an item was written or noted now with `tools/item.ps1`, only for a true blocker, a
  liability of `frictions.json`'s closed list or a related note that changes the plan; `-Drop '<why>'`. Each answer
  is also one line of `<report without .md>.answers.jsonl` beside the report, a later one to the same number taking
  its place on the page; nothing else is written, never the plan. `-Answered` exits 1 naming each flag and note
  without an answer, which the bring runs. `-Backlog` prints the backlog for the reflection phase, grouped by what
  each spec improves, the new tools last. Exit 0, 1 or 2 (usage). Coordinator only. `IntakeScriptTests` holds it, on
  `tests/fixtures/intake`.
- `tools/bring.ps1 <worktree> [-Item <words>] [-Look] [-NoHandBack <why>] [-Unanswered <why>]`: a builder's work brought from its worktree
  (`.claude/worktrees/<name>`) to this checkout: what the worktree has not committed is committed there, then
  `git cherry-pick -n` stages every commit since the common base here, one after the other, uncommitted. Before
  anything of the worktree is committed or brought, the hand-back's gate: `Test-HandBack` of
  `tools/hand-back-record.ps1` must find the worktree's record (`%TEMP%\axkit-work\hand-back\<worktree>.json`) there,
  ok, and of its head and state now; else nothing is brought (exit 2), one line naming the condition (no record, does
  not read, refused, other passed runs, other head, state not read, stale state) and one the command that mends it, `.\tools\hand-back.ps1
  -Unit <unit> -Report <report>` run from the worktree's root. `-NoHandBack '<why>'` passes it, the why printed and
  kept in the bring's entry of the record of brings (`"noHandBack"`). The record is trusted for the tests alone: the
  kept files, the notes' limit and the window scripts' numbers are judged by the bring again. A checkout dirty only
  with the passes a run of the windows recorded (`docs/axKit/workflow-record.json`) is told the one commit that frees
  it, `.\tools\commit.ps1 -Subject 'axKit: the window passes recorded' -BodyFile <its body, written> -ItemNone 'the
  window passes a run recorded' -Paths docs/axKit/workflow-record.json`, to which the commit step's required `-By` is added. `-Look` also says whether the
  hand-back holds, each file this checkout changed since the work's base (marked where the work changes it too) and,
  for each other worktree not yet brought, the files it changes that this work changes too. The files
  the guard's table (`tools/hooks/claude-guard.json`, read at each run) keeps for the maintainer (ask rows) or for
  the coordinator (deny rows for a subagent) are left out and named with their row, since the guard sees paths of
  the main checkout only; a commit of the worktree that holds one is not brought (exit 1). These kinds of conflict
  are settled by the script, each file named in one line with how: in `owed.json`, `quiet-keys.json`,
  `planted-faults.json` (so that a builder's new check comes with its planted fault), `test-proofs.json` (and its new
  tests with their proofs), `developer-documents.json` (a new page under `docs/axKit` named as a developer's, read by
  `AiDocumentationTests`) and the changelog's Unreleased
  section the entries both sides put in are kept, in the list's own order, an entry already
  there once (one side's change to an entry the other side left alone is taken too); a page a script writes (one
  `tools/pages.ps1 -Written` names) is taken from this checkout first, then written again by `tools/pages.ps1`, run
  once then (some minutes), and every page that run changed is staged with it; a document (`.md`) both sides
  changed is merged phrase by phrase (split after each `. `, `, `, `; ` and `: `, its line ends and byte order mark
  kept), so that two changes to one long line in different phrases both stand, and left as git left it when both
  changed the same phrase; in `window-commands.json` and `workflow-graph.json`, which a run of
  the windows writes, this checkout's version is taken whole, never a join of their text, and the window runs of the
  apps the work changed there or in `tests/scripts` are said as owed, with the `run-scripts.ps1 ... -Inventory write`
  line that gives their rows again. Any other conflict stops the bring (exit 1) with the files named
  and left as git left it. A refusal after the worktree's files were staged (git add or git commit refused there, as
  the commit-msg hook refuses an item whose words are not found; a conflict not settled) leaves the worktree as the
  bring found it: its index put back and its HEAD back on the commit it stood on, never a file of it, so that its
  hand-back record still holds for the next bring. It ends with no note of a pick left in git. The checkout must be clean (exit 2
  otherwise); `-Look` prints what would be brought and left out and changes nothing. Next: `tools/touches.ps1
  -Changed`, then `tools/commit.ps1`. When commits were brought, one line of kind `builder` goes into the log of
  times (`tools/time-log.ps1`): from the making of the worktree to the bring, named by `-Item` or the worktree; and
  one line in the record of brings, `axkit-brought.json` in git's common folder of the checkout, never tracked (the
  worktree, the commit it stood on, the commit brought, the time, the `-Item` words; `tools/bring-record.ps1`), which
  `tools/session-start.ps1` reads. A bring that ends well, and `-Look`, end with "What the commit will meet": each
  notes file the work changed against `NotesTests`' limit, read from that test's source ("Notes over the limit: ..."
  or "Notes under the limit: <path> is <n> bytes, <left> left of <limit>"), and each window script it added whose
  number another script of its folder has; neither changes the exit code. After the gate and before anything is
  staged, when the report of the worktree's hand-back record has a frictions file beside it, `tools/intake.ps1
  -Answered` must find an answer to each flag and note, else nothing is brought (exit 2), each one without an answer
  named; `-NoHandBack` does not pass this, `-Unanswered '<why>'` does, the why printed and kept in the bring's entry of
  the record of brings (`"unanswered"`), and `-Look` says it and refuses nothing.
  `BringScriptTests` holds it on a repository of its own. A worktree is read with `git -C <worktree> ...` and the
  file tools, never after a `cd` into it: the shell's folder stays there for the calls that follow, and the next
  script then runs against the worktree.
  `tools/bring.ps1 -Clear [-Write]` judges every worktree under `.claude/worktrees` and, with `-Write`, removes the
  removable ones: a clean one whose head the record of brings holds and whose bring is pushed (a commit on
  `origin/main`, not older than the bring, changes every file it carried, generated pages aside), even where `main`
  changed its lines since ("brought: the record holds it at its head, its unit pushed"); any other one only when this
  checkout holds every line it added. A locked worktree, the one the command runs in and one with changes after its
  bring that this checkout lacks are kept.
- `tools/proposals.ps1 -List | -Stale | apply <name> [-Folder <folder>]`: the changes of files a builder may not
  change (the guard's settings, the hooks, the root `CLAUDE.md`, `commit.ps1`) kept until the maintainer applies them,
  each one a folder under `..\axkit-management\.process\proposals` or the work folder's `proposals`
  (`%TEMP%\axkit-work\proposals`), both read when no `-Folder` is given, each proposal said with its folder, one name
  in both refused (exit 2) until one is moved; `-Folder` reads that folder alone: `proposal.json` with its target,
  why, item (or the reason it has none) and test, and either `"pairs": "pairs.json"` (a file of `replace.ps1`'s form),
  `"whole": "<file>"` (a whole new file put at the target) or `"files"` (several new files, each with its target);
  `applied.json` is written by `apply`, and a proposal with it is no longer open. A folder without `proposal.json`
  (the skills, the agents, the hooks, read by the maintainer as files) is named, never judged. `-List` prints the
  open ones with their target, item, test and why, a broken one as BROKEN; `-Stale` names each open one whose old
  text the repository no longer has once (or has several times without `all`), or whose new file is already there;
  `apply <name>` checks every pair first, then makes one `replace.ps1 -Pairs` call a file, so that the guard asks the
  maintainer once a file, and refuses a whole file whose target is there. Nothing is written when a pair is not found.
  Exit 0, 1 (stale, broken or refused) or 2 (usage). `ProposalsScriptTests` holds it.
- `tools/run-scripts.ps1 <scripts or folders>... [-Exe <AxKit.exe>] [-Live] [-Record [-RecordFile <file>]] [-Commit <id>] [-Inventory <mode>] [-Full] [-NoReplay]`:
  with `-Record` (or `-Commit <id>`, another commit than HEAD) the scripts named are played from a snapshot of the
  commit, with AxKit and the runner built inside it, never from the working tree; a script not in the commit is
  refused, `-Exe` too, and the run's record is brought into `docs/axKit/workflow-record.json` goal by goal as each
  script or folder ends (`-RecordFile <file>`: into that file, for a trial; `user-workflows.md` WF-6.8; `-Commit` of a
  commit that is not HEAD or one before it only with `-RecordFile`), so the checkout is free while they
  play; what cannot come home plainly is written beside it in `%TEMP%\axkit-work`, said last, exit code 5. Without
  them, as follows,
  window scripts on the hidden desktop from a runner built into a folder of its own under `%TEMP%`, so that a build
  of `tools/AxAutomate` beside it (`upstream.ps1 -Verify`) meets no lock; several at once, the failures and one line a
  script, redacted. A script that failed in a folder's run is played once more alone after the folder's last script,
  and the run says under its verdict, which does not change, whether it failed again ("Again alone, failed again":
  the step and line, a fault to find before the push) or passed alone ("Again alone, passed": the run or the
  computer's load, played again by its file), then the two counts (`automation.md`, "A failed script played again
  alone"); `-NoReplay` turns it off, and a script named by its file is a run of one, never played twice. The scratch build of axKit that the scripts play (`%TEMP%\axkit-scratch\program`, and for a worktree `program-<its name>` beside it, so that no checkout plays another's build) is made again
  by the script itself when it is missing or older than the code under `src`; no build by hand comes before a run. The command inventory is checked by default (`-Inventory check`, read only): a stale one names each row that changed, gives the
  command that writes them (the same scripts with `-Inventory write`, then `tools\workflows.ps1`), and exits with 3.
  A `do` step gives the inventory the one row it ran; only a `check commands` step gives the window's whole listing,
  so after a new menu item the script to run with `-Inventory write` is one that has `check commands` (every app's
  first script; in axChatCloud's stream window, script 57), or "nothing written" is the answer.
- `tools/start-time.ps1 [<apps>] [-Times <n>] [-Exe <AxKit.exe>] [-Configuration Test|Release|Debug] (Test by default, the build the window scripts play) [-Fresh] [-Stages]
  [-Hidden] [-Limit <s>]`: where the time of a start goes (bundle SPEC AX-1.7b). Starts each app (all of `Dispatch.Apps` by
  default, or those named by verb or name) `-Times` times (5) on a desktop of its own, with a test run's scratch
  settings and logs and no sound, from a build in `%TEMP%\axkit-work\start-time` (`-Fresh`: a new folder, so that
  the first start reads new files) or `-Exe`; reads each start's line of times from its log, closes the window and
  ends what it started by id, and prints per app the first start, the median of the others to the first idle and the
  stage where the first lost most; `-Stages` adds each start's time per stage, the compiler's time and the assemblies
  loaded; `-Hidden` starts the background apps as Windows does. It prints the processors' load before
  and after: a build beside it spoils the numbers. `-Json` leaves the table out and ends with one line of JSON
  (the first start, the median and the stage the first lost most at, per app), which `tools/measure.ps1` reads.
- `tools/measure.ps1 [-Write [-StartTimes]] [-Check]`: the measurements phase 3 is judged by, as dated data in
  `docs/axKit/measurements.json` (`framework.md` FW-7.6). Without a switch it prints the newest measurement against the
  one before, a line for each number that changed; `-Write` appends one taken now, from `components.ps1 -Json`,
  `coverage.ps1` and `planted-faults.json` (shape, newApp, counts), and with `-StartTimes` from `start-time.ps1 -Json`
  twice (warm, then from a new folder), which is slow and wants nothing else building; `-Check` holds the file's form.
  Only appended, never rewritten.
- `tools/first-start.ps1 [<apps>] [-Exe <AxKit.exe>] [-Passes 1|2] [-Quiet <s>] [-Limit <s>]`: every form a first
  start shows by itself, counted (docs/axKit/plan.md, phase 2, 11). Starts each app (all of `Dispatch.Apps` by
  default) on a fresh profile under `%TEMP%\axkit-work\first-start\<verb>` on a desktop of its own, with a test run's
  variables (no sound, no hotkey, no real Claude Code), reads each notice or question through the automation channel
  (title, text, answers in order, the one it starts on, its kind) and answers it with the first answer that agrees to
  nothing, never a yes (`tools/first-start-rows.ps1`, `FirstStartScriptTests`); the second pass starts again on the
  profiles the first left. Prints the forms and the count by app and kind, and writes
  `%TEMP%\axkit-work\first-start-<stamp>.json`; nothing is kept in the repository.
- `tools/native.ps1 <program> <arguments>`: a program's error output as plain lines and its own exit code, last, as
  `exit <code>`; Windows PowerShell 5.1 turns a program's error output under `2>&1` into errors and reports exit 1
  although the program succeeded.
- `tools/redact.ps1`: a filter for any output: the profile folder, the account name, e-mail addresses, GitHub tokens
  and private keys replaced, the last two by the privacy scan's patterns (rule 6).
- `tools/doc-checks.ps1`: the page checks and the tests of notes, documents, keys, menu marks, the changelog and the
  bundle's rules, in about a minute: what the assistant's edits fail most. Before
  a push that changed documents; it stands in for no test, which GitHub's build runs.
- `tools/hooks/claude-powershell-check.ps1`: Claude Code's check before each command of its PowerShell tool
  (`.claude/settings.json`, PreToolUse): a command that does not parse as Windows PowerShell 5.1 is refused with the
  parser's message and how to write it, before any of it runs.
- `tools/hooks/claude-guard.ps1`: Claude Code's guard before every call of the tools Bash, Monitor, PowerShell, Read,
  Edit, NotebookEdit, Write, Grep, Glob and Agent, in the main session and in every subagent: it reads the call as JSON
  on its input and refuses it (exit 2, the reason on its error output) or asks the maintainer (exit 0 with an "ask"
  answer) by the rows of `tools/hooks/claude-guard.json`, G1 to G14, each with its sentence, its reason and examples
  that must be refused and must pass; what it cannot read passes, and a table that does not read lets every call pass
  with one line on the error output. A shell command longer than the table's `longestCommand` (2500 characters, a
  here-string's body not counted) is refused unread: write it to a script file under `%TEMP%\axkit-work` and run the file. `tools\native.ps1 <program>`
  is read as the program it runs. `tools/hooks/claude-guard-settings.json` keeps, as data, the hook entry
  and the deny rules that `.claude/settings.json` carries once the maintainer has copied them in; `GuardTests` holds the
  table, the examples, the commands of this page that must pass, and the entry; `tools/session-start.ps1` says whether
  it is installed and whether its table reads. What it holds, its stated limits and the way back:
  `working-process.md`, "The hard blocks".
- `tools/item.ps1` and the commit-msg hook name the three nearest titles when words name no item.

## Other tools

- `tools/new-app.ps1 <Name> <verb> <group> <opens>`: a new app, its folders, a first window on the navigator, its
  documents and its registration places (`adding-an-app.md`). `tools/check-new-app.ps1` makes the throwaway app axZeta
  with it in a clean copy of the last commit, builds it and runs its tests and the bundle's checks of every app's
  places, so that the script cannot fall behind the framework unseen; run it after a change to either, and before a
  release.
- `tools/push-check.ps1`: what the pre-push hook runs before anything leaves the computer: first, where the
  priorities list is beside the repository, that every commit of the push that is no merge names its item (rule 9,
  with the commit hook's passes; the hook itself runs only where it is installed); then the quick checks
  (`tools/pages.ps1 -Check`, which holds the pages, the menu paths, the outside programs' record, the scripts, the
  lock files and the record of the planted faults), every one, so that all the stale pages are named at once; then
  `tools/packages.ps1 -Resolved`. Before the quick checks it runs `tools/privacy-scan.ps1`. It runs no test (the
  maintainer's decision, 2026-12-16; `process.json`, the moment "push"): GitHub's build runs every test after the
  push, and the run here takes about two minutes where it took about 25. A change not committed, or a file never
  added under `src`, `tests`, `tools` or `docs`, is named, since GitHub will not have it.
- `tools/privacy-scan.ps1 [-Range <commits>]`: reads every commit of a push, its message and each line it adds, for
  an e-mail address, a path into a Windows account, a GitHub token or a private key (rule 6), and names a finding by
  its commit, its file and its kind, never by its text. Its four patterns are read from `Redaction.cs` and
  `PrivacyTests.cs`, so the tests and the scan cannot disagree. An address one commit adds and a later one takes out
  is found, which the tests over the files cannot see. `PrivacyScanTests` holds it.
- `tools/process.ps1 [-Moment <id>] [-Check]`: the development procedure as a page, from `docs/axKit/process.json`:
  the moments of a change (a session's start, a wave of builders, the work, a builder's hand-back, the bring, the push,
  the close of a stage, the release), the steps of each with its script, where it runs, its time and what enforces
  it, and what was removed with its reason. `-Check` (in the quick checks) holds the file to the repository: every script a step
  names exists, and every script a push starts is a step of the moment "push".
- `tools/rules.ps1 [-Value <id>] [-Gaps] [-Kind <kind>] [-Rule <id>] [-Holder <words>] [-Check]`: the rules of axKit
  and what holds each, from `docs/axKit/rules.json` and the test classes' own `[Trait("Holds", "<id>")]` lines, as a
  tree: one line for each value at the top (accessibility, the user in control, stability, privacy, local first,
  security, honesty about AI, modularity, longevity), then each value with each of its rules in five layers, its
  principle, its tables (the data files that encode it), its checks (the test classes), its tooling (the scripts,
  hooks, rows of the guard and files of the build that hold it) and the code it governs; then the rules one check
  alone holds and the rules care alone holds. `-Value <id>` prints one value and its rules; `-Gaps` lists every layer
  written as `none`, with why, and the count of each layer. `-Holder` is the question
  before a check is pruned, merged or moved: what the check holds, and what else holds each of those rules. `-Kind
  security` prints the security rules alone. `-Check` (in the quick checks) holds the map both ways: every holder
  named exists, and every test class that reads the repository, every script that takes `-Check`, every git hook and
  every row of the assistant's guard says which rule it holds; and the tree: every rule names one value, every
  layer is a list of paths that exist or `none: <why>` (`RulesTreeTests` holds the same). `dotnet test --filter
  Holds=<id>` runs the tests of one rule. `-List` prints one line per rule and holder, for `planted-faults.ps1`.
- `tools/planted-faults.ps1 [-Rule <id>] [-Holder <words>] [-Check]`: every check that holds a rule seen to fail. It
  copies the repository into a run folder under `%TEMP%`, plants each fault of `docs/axKit/planted-faults.json` there
  and runs its holder (a test class, a script, a hook, a row of the guard); an entry passes only when the holder fails
  as expected, and fails when it passes, fails without its fault, or the fault cannot be applied. The checkout is
  never written. 43 minutes in its first whole run: a step of the release (`process.json`). `-Check` (in the quick checks) runs nothing: every
  holder of the map has its entry, and every entry names a holder; it runs `tools/test-proofs.ps1 -Check` too. It is
  the one reader and planter of a fault for both tables: the whole run also plants every entry of
  `docs/axKit/test-proofs.json`, one line an entry keyed by its tests and its why; `-Proofs <file>` runs the test
  proofs of a file alone (what `test-proofs.ps1 -Try` uses), and `-Proofs <file> -Check` holds their faults to the
  repository.
- `tools/test-proofs.ps1 -Check | -Changed [-Counter] [-Base <commit>] | -Counter | -Try <file> | -TryNew [-Base
  <commit>] | -Inventory |
  -Random <test> [-Count <n>]`: every test seen to fail, with its counterexample (the rule `tests-real`). The table
  `docs/axKit/test-proofs.json`, an entry list like `planted-faults.json`: for each test method
  (`<Project>.Tests/<Class>.<Method>`, or several in `tests`), `kind` (always `fixed`), the `fault` in
  `planted-faults.json`'s own form, never under `tests/`, `build` where the test runs the code, and `why`. `-Check`:
  every entry in form, its tests real `[Fact]` or `[Theory]` methods, no fault under `tests/`, `"build": true` on a
  fault in a `.cs` or `.csproj` file (the line says what to add), none written twice, every
  find in its file (`planted-faults.ps1 -Proofs -Check`). `-Changed`: the test methods the work added or whose text
  changed since the base, each with whether an entry names it, exit 1 when one has none. `-Counter`: each class added
  or extended with a counterexample among its new cases (a refusing assertion, an exit code other than 0, an
  assertion that a thing is refused) or `// No counterexample: <why>` above it, and no method that asserts nothing or
  literals alone, exit 1 otherwise. `-Try <file>`: the file's entries held to their form, then planted in a copy and
  their tests seen to fail (`planted-faults.ps1 -Proofs`). `-TryNew`: the same for the entries the work added or
  changed against its base (the merge-base with `origin/main` unless `-Base`), and each entry naming a test method it
  added or changed: the one place that chooses them (exit 2 for a base that is no commit or a table that does not
  read). `-Inventory`: the test classes without any proof, by
  project, with their method counts, gating nothing. `-Random`: the placeholder of the random class, n small changes
  (a comparison turned, a number or a string changed, a line removed) planted one at a time in the files of the test's
  fixed entries, the ones not caught printed; it gates nothing and keeps no record. `tools/hand-back.ps1` runs
  `-Changed`, `-Counter` and `-TryNew -Base <the unit's base>`; the development server's `try_proofs` runs `-TryNew`.
  `TestProofsScriptTests` holds it.
- `tools/pages.ps1`: every generated page written again in one run, the same scripts the checks run; run it before a
  commit that changed a script, a command, a key or a document. With `-Check` it is the one list of the quick checks,
  for the push check and `build.yml`. With `-Written` it runs nothing and prints the files the page scripts write,
  the one list of the generated pages, which `touches.ps1` and `doc-menus.ps1` read (`PagesScriptTests` holds it to
  the pages on disk).
- `tools/run-folder.ps1` (dot-sourced): a run's own folder under the temporary folder, named by the checkout and the
  process, for the scripts that build or copy into one (`workflows.ps1`, `graph-check.ps1`, `push-check.ps1`,
  `check-new-app.ps1`, `upstream.ps1`, `planted-faults.ps1`), so that two sessions in one checkout never meet in it; each removes its
  folder at its end. `tools/run-scripts.ps1` keeps its runner between runs on purpose and names it otherwise.
- `tools/make-icon.ps1`: the apps' icons from `Dispatch.Apps`. `tools/make-test-pictures.ps1`: the three test
  pictures of axHelp's screenshots in `tests/fixtures/pictures`, run only to change them.
- `tools/session-start.ps1`: the start of a working session in one run, its checks in order, each by the script that
  owns it: `git fetch origin` and whether `main` (and the branch in hand) lacks commits of `origin/main`, in one line
  the worktrees whose branch holds commits `main` lacks (how many; how many the record of brings says were brought,
  which the maintainer may remove; how many were made before that record began; by name only those made since and
  not brought, the only ones that ask; every name in `%TEMP%\axkit-work\worktrees.txt`), and how GitHub's
  build of `origin/main` ended; whether GitHub's protection of `main` refuses force pushes and its deletion, admins
  included (read with `gh`, said and passed over without it); whether `.claude/settings.json` runs the guard
  `tools/hooks/claude-guard.ps1`; the asks of the maintainer still open (`tools/item.ps1 asks -Summary`, "asks of the
  maintainer: 3 open, the oldest 4 days: ..." or "none open: ok"); the target dates of the open items (`tools/item.ps1
  list -Field Due -Summary`, "target dates: <title> 2027-01-31 (59 days); ..." or "none set: ok", not ok while an
  item is past its date or late on the timeline, "(59 days; late on the timeline by 9 days)"); `tools/sync-repos.ps1 -Status`; `tools/reports-check.ps1`;
  `tools/outside-check.ps1`; `tools/upstream.ps1`; `tools/health.ps1 -Summary`. One line each, starting with what
  was checked and ending with "ok" or with what to do ("code: main is 2 commits behind origin/main: git pull
  --ff-only"; "reports: 1 open report without an entry: read it and write its entry in the outside reports list (tools\outside-report.ps1)"), the owning script's own lines
  indented under a line that asks for something. It commits and pushes nothing, here or beside, and says the same
  when run twice; without the network it says so and compares with what was fetched last; a folder that is not
  beside the repository is said and passed over; no path of the computer is printed. Exit code 0 when nothing is
  asked, 1 otherwise.
- `tools/health.ps1`: one line of numbers for every commit pushed (tests, owed hearings, rules and security rules held by nothing, open items, the largest file, the lines of source), written by `-Write` into `..\axkit-management\health\health.jsonl` (never into this repository; the sync of every push runs it, and it never fails a push), and printed side by side: the last five lines, one row a number, with the change from the first to the last (`-Last <n>`). `-Summary` is the line of `tools/session-start.ps1`: what rose or fell since the last release, owed, rules held by none and security rules without a test first, ok unless one of those two rose. Five numbers show drift away from the shared code, each read from a tool that computes it: `appsReplaced` (the members of their window types the apps replace, all together, from `tools/components.ps1 -Shape`), `appWindowLines` and `sharedLines` (the lines of the apps' window projects, and of `AxKit.Core` and `AxKit.Forms`, from the same page), `builtByHand` (the member "built by hand" of `docs/axKit/components.json`, which `ComponentsTests` holds to the sources) and `oneUseScripts` (the `.ps1` files directly in `%TEMP%\axkit-work` written since the newest tag `v*`: a script made for one use is a missing tool); the summary says a rise of the first, fourth and fifth at any size and a change of the two lines, calling nothing of them a fault. `pushSeconds` is the seconds of the newest push check that passed, from the log of times (`tools/times.ps1`), left out until the push check writes one. A number whose source does not read is left out of the line, never 0.
- `tools/times.ps1 [-Last <n>] [-Queue] [-Since <ISO time>]`: the log of times as a page, for estimating work: for each kind of run (test, window,
  commit, push) how many runs, how many passed, and the median seconds of a run that passed and of its wait at the
  locks, and the same under it for each what (the projects, classes or apps named). The lines are one JSON object each,
  `{"kind","what","started","seconds","waited","holder","inFlight","passed"}`, appended by `Write-TimeLine` of `tools/time-log.ps1` (dot-sourced)
  into `times.jsonl` of `..\axkit-management\.process` when a run ends: `test.ps1` (the projects and classes, the wait
  at the lock apart), `window-passes.ps1 -Run` and `run-scripts.ps1` (the apps or scripts) write theirs; the commit step and the push check are
  protected files and call the same function with their one line each. A what holds names only, never a path or output; a
  failure to write is never seen by the run; the page keeps and writes nothing. `health.ps1` reads the newest push line
  that passed as `pushSeconds`. `holder` is the folder of the worktree or checkout the run came from (its last part
  alone) and `inFlight` how many test slots and window locks others held when the run took its lock
  (`Get-LocksInFlight` of `tools/test-slot.ps1`); a line without them (an older line, the commit step's, the push
  check's) still reads. `-Queue` prints, instead, the runs that carry `inFlight` grouped by it (0, 1, 2, ...): for each
  kind the runs, the median wait and the median length, then the throughput (runs ended per hour over the span of
  those lines) and a line "without inFlight: n"; this is the measurement the number of test slots and of builders at
  once is raised by. `-Since` keeps the lines that started at or after the time.
- `tools/queue-trial.ps1 -Builders <n> [-Class <word>] [-Window <script file>] [-Roots <folders>]`: a trial of the
  slots, for the coordinator when the computer is quiet: n (1 to 10) stand-in builders start at once, each its own
  process running `test.ps1 AxKit -Class <word>` (`PathNameTests` by default, seconds long), with `-Window` one
  window script run beside them by `run-scripts.ps1`; it waits for all (at most 60 minutes), says how each ended and
  prints `times.ps1 -Queue` for that trial's lines alone. It changes nothing in the repository; the stand-ins' outputs
  are in `%TEMP%\axkit-work\queue-trial-<time>\`. Two test runs of one folder never go at once (the checkout's own
  lock), so for the slots proper `-Roots` gives the worktrees the stand-ins run from, one each.
- `tools/sync-repos.ps1`: the two repositories beside this one on the maintainer's computer, `..\axkit-reports` (the
  clone of the reports repository) and `..\axkit-management` (the private axTask lists): fetched, the lists committed
  as one dated commit, pulled fast-forward, pushed, one line each, nothing forced. Before the lists are committed,
  the copy of the assistant's memory in that repository's folder `.memory` is made the same as the memory
  (`tools/work-folders.ps1`, `Copy-Memory`; one line says how many notes were copied and removed), so the copy goes
  to GitHub with them; `tools/new-computer.ps1` puts it back on a computer that has no memory. `-Status` only says where they
  stand. Git runs it on every push of this repository through the pre-push hook `tools/hooks/pre-push`, installed once
  per clone with `git config core.hooksPath tools/hooks`, which `test.ps1` and `release.ps1` check. The fourth folder,
  `..\axkit-keys`, is not synced by it: it is committed and pushed by hand when a backup changes.
- `tools/item-of-commit.ps1 <message file>`: the priorities list's bookkeeping from a commit message (the root
  `CLAUDE.md`, rule 9). The message names its item on a line of its own: `Item: <words of the title>` (the item's
  Started field gets today's date), `Item done: <words>` (its Done is checked too) or `Item: none, <the reason>`. A
  message without such a line, or with words that name no item or several, is refused, and so is `Item done:` while
  an ask of the maintainer's is open for the item (`tools/item.ps1 ask`, `answered`). Git runs it for every commit
  through the hook `tools/hooks/commit-msg`; where the lists are not beside the repository, every commit passes.
  What passes without a line: git's own revert and fixup messages, the release script's "Release 1.2.3", and "Merge
  ..." only while git has a merge to commit (the hook asks for `MERGE_HEAD`). Its guard on the pinned approval key
  asks the index the commit is made from, which the hook hands on, so that `git commit -a` and `git commit --
  <path>` are seen as a staged change is. The same index is asked for the order of work (the tooling plan of
  2026-12-25, unit 11; the order itself is `docs/axTask/SPEC.md` TK-5a.4): code under `src` (every file there but a note, `.md`) is refused while an item the message names waits on
  an open item, or is of a stage later than the earliest stage holding an open item tagged #critical-path and not
  tagged #parallel; anything under `src` is refused while an open item tagged #solo is started, unless the message
  names an item of its unit; documents and data alone are never refused for the order. `Item done:` of an item tagged
  #gate is refused while `tools/trace.ps1 -Gate <its Stage>` fails. A done item's line is followed by one line for
  each item it frees, with its kind tag. Its writes take the lists' one lock.
  `-Check` says what it would mark and writes nothing; `-Lists <folder>` names another list.
- `tools/item.ps1`: an item of the priorities list written, noted and finished, in place of a script made up for the
  occasion. `from -EntriesFile <file.json>` runs several of its forms in one call, from an array of entries written with
  the Write tool (`{"form": "note", "name": "<words>", "text": "..."}`: the form and its options by their names), so
  that a long note needs no script around it; every entry is read before the first is written, every field an entry
  lacks is named at once ("entry 1 (new) lacks "app", "where""), `notes` and `text` stand for each other in a new and a
  note, and the whole file is run first on a copy of the lists, so that a refusal names its entry and nothing of the
  file is written. `find -Words <words> [-App] [-Tag] [-Only open|closed] [-Closed] [-Commits] [-Titles]` reads
  the open items and the closed ones of the Archive beside the list, finds those that hold every word in their title,
  notes, place, app or tags, and prints two lines each (the second the stretch of the notes around the word; with
  `-Titles` the first line alone, for common words), the commits that name the item on an Item line with `-Commits`;
  it lists the open ones alone and counts the closed ones in its last line, unless `-Closed` (or `-Only closed`) lists
  them too; it changes nothing. Every writing form (new, note, done, set, release, archive, ask, answered, from,
  components -Write) takes the lists' one lock first (`tools/items.ps1` Enter-ListLock, a mutex named from the folder
  that holds the lists), so that two writers take turns: the second says "Waiting: another writer of the lists holds
  their lock; ..." and writes when the first ends, refused after 120 seconds; from holds it through its trial and its
  run. `new -Title -App -Priority -Where -Notes -Component [-Release] [-Stage] [-Order] [-Next] [-WaitsOn] [-DoneWhen]` writes a new item with the list's own fields, its file named
  from the title as axTask names it, and refuses a name that exists, a priority the list does not have, and, where the list has the field Component, a missing component or one that is no option (`component` in an entry of `from`);
  an item of a phase of 6 (`-Release 6.1` to `6.5`) also needs `-Stage` and `-Component` where the list has them and
  `-DoneWhen <one line>`, written as the Notes' last line "Done when: ..." (a line "Done when:" already in `-Notes`
  stands for it; both are refused), every missing one named in one refusal; an entry `new` of `from` takes
  `doneWhen` or that line; with a Stage and no `-Order` a new item takes the stage's next free Order (one more than
  the highest of its open items) and says it ("Priorities list, new item, Order 4 of stage 3.a ... (its next free
  one): <title>");
  `components -From <data.json> [-Write]` adds the field Component to the list and the Archive and writes each item's from the data, matched by file name and checked by title (a dry run without `-Write`, with the counts), and `components -Check` names every item without a component or with one off the list, ends with "components: ok" or "components: N missing" (the session start's line) and exits 1 in the second case; `note
  -Name <words of the title> -Text` puts the text, stamped with the day and the time from the clock (`2026-12-19 14:05:`, never typed by hand), in front of the item's Notes; `done -Name <words> [-Outcome <outcome>]`
  checks its Done, with the Outcome where the list has that field (required there, refused elsewhere), prints the
  item's "Done when: ..." line above the line of its outcome, and names in one line each the open items whose Waits
  on pointed at it, with its kind tag and Next step where it has them ("Waited on it, now free (#build, Next step
  Waits): <title>"); `done` of an item tagged #gate is refused while `tools/trace.ps1 -Gate <its Stage>` fails, the
  gate item itself not counted; `set -Name <words> -Field <key> -Value <value>` sets one value by its field's name, with the
  checks and words of axTask's one way of changing an item (`docs/axTask/forms-framework.md` AF-15: a choice one of
  its options, a date 2027-01-31, a check true or false, a number a number; a link the words of another item's title,
  written as the path to it, and for Waits on neither the item itself nor a circle; a level below a field after a full stop,
  `Details.Link`) and prints "Priorities list, Priority High: <title>", and with `-Field Outcome` alone it reaches a done
  item in the Archive too; `release -Name <words> -Release <release>`
  is its short way for Release; `plan -Release <release>` prints the release's open items in work order (Order,
  Priority, title), each with its Next step and the item it waits on, then "Next for the assistant" and "Next for the
  maintainer" (the fields of a list for a project's work, `docs/axTask/SPEC.md` section 5a, and `working-process.md`
  section 6: which form sets each); `plan -Stage <words>` and `plan -Unit <unit tag>` (#unit-3a-7, the # may be left
  out) print one stage's or one unit's open items in the order of work, alone or with `-Release`, a unit's being what
  a builder's brief is written from; `plan -Check` prints the checks of the order of work alone, ending "order of work:
  ok" or the count of its faults (exit 1), and where the list has the field Tags holds every open item of 6.1 to 6.5
  to the closed list of the plan's tags (`tools/items.ps1` Get-TagFaults: one kind, one place, a unit tag of its own
  stage, #carried or #gate, and no tag outside the list); `list -Field <field> -Value <text>` prints the open items whose field holds the text,
  and `list -Field Due`, without a value, on a date field, the open items that have a date, the earliest first, each
  with its date, the days left or past, its Release and its Priority ("2027-01-31 (59 days), Release 6.0.0, Priority
  High: <title>"), and where the list's timeline has its hours a day, the day each is expected ("expected 2027-01-14,
  17 days to spare"), with `-Summary` the target dates line of `tools/session-start.ps1`, not ok while an item is past
  its date or late on the timeline; `timeline` prints the open items in the order of work (Priority, then the list's
  own order), laid end to end from today by their Estimate in hours and the list's `hours a day` and `days worked`
  (its details in list.json; `docs/axTask/SPEC.md` TK-4.13), each with its estimate and its expected day, "due
  2027-01-31, expected 2027-01-14: 17 days to spare" or "9 days late", and a last line with the sum, the count
  without an estimate and the two settings as they stand; `archive` moves every done item into the top folder's `Archive\priorities`, out of the list,
  which the sync of every push does by itself (the maintainer's ask of 2026-11-23). The words must name exactly one item, as a commit message's (`tools/items.ps1` is the matching
  both scripts use). One line says what was written, with the title and nothing else of the item. It never commits
  or pushes; without the lists beside the repository it says so, exit code 1. `-Lists <folder>` names another list.
  The asks of the maintainer, the list `asks` beside the priorities (`working-process.md` sections 4 and 6): `ask
  -Text <the sentence> [-Name <words of an open item's title>] [-Kind Command|Decision|Hearing|Other] [-Command
  <line>]` writes a step only he takes, dated today, with the item's full title ("Asks list, new: <sentence> (for:
  <item>)", and where the list has Next step, the item's step from the kind: Your decision, Your hearing or Your step);
  `asks` lists the open ones, the oldest first, and `asks -Summary` prints `session-start.ps1`'s line
  (exit code 1 while one is open); `answered -Ask <words of the sentence> -How <how it is known to be done> [-Next
  <step>]` checks its Done and writes Confirmed, the date and the -How, which is required, and carries the item's Next
  step on (the oldest ask still open; with the last, `-Next` or empty, said in one line). `done` refuses an item while an ask of it is
  open, naming the asks, with the same words as the commit hook's `Item done:`.
- `tools/trace.ps1 [-Check | -Gate <stage>] [-Lists <folder>]`: the open work of 6 traced to its decisions, for the
  coordinator. Without a switch it prints, stage by stage in the order of the list's Stage options (those without one
  last), each open item of the releases 6.1 to 6.5 in its Order: its Order and title, the spec ids its "Where it is
  written" names, and the words after "Done when:" in its Notes. `-Check` prints one line a fault and a last line
  that counts them by kind, exit 1 when there is one: an item without Release, Stage, Order, Next step or Component;
  one Order twice in a stage, or a wait on an open item of a later stage (`tools/items.ps1` Get-OrderFaults's own
  sentences); a "Where it is written" that names no spec id `tools/show.ps1 -Spec` finds (an id a prefix of
  show.ps1's table puts in another document is not asked; for the component development-tools a path that exists
  does as well); Notes without "Done when:" and words after it; a sentence of a markdown file under `docs` that says
  "decided and not built" or "decided, not built" (the generated pages and code fences passed over) under a spec id
  or heading no open item's "Where it is written" names, by the spec id, or by the file's path followed by the
  heading's words or "section <n>". `-Gate <stage>` (an option of the Stage field, or its first word, `3.a`) says
  whether a stage may close, exit 1 when not: an item of the stage still open; `tools/window-passes.ps1 -Check`
  failing; a commit whose item line names an item of the stage, changed at a line that holds a security rule or an
  outside call, without its line "Second reader:". With no list beside the clone (GitHub's build) it says so and
  passes under each switch; a list that does not read is a fault (exit 1), a usage error exit 2. Nothing is written.
  `tools/item.ps1 done` and the commit's `Item done:` of an item tagged #gate ask `-Gate`. `-Check` is not yet among
  the quick checks: it joins `tools/pages.ps1 -Check` once the alignment pass leaves it clean on the real list
  (`process.json`, the moment "push", the step "trace"). `TraceScriptTests` holds it.
- `tools/reports-check.ps1`: the reports on GitHub (the issues of `KyleKeane/AxKit-reports`) against the items of the
  priorities list (the root `CLAUDE.md`, rule 9). An item points at its reports in Where it is written with
  `KyleKeane/AxKit-reports issue 8` or `issues 8 and 9`, up to the next semicolon. One line per disagreement: "new" (an
  open report with no entry in the outside reports list, `outside-reports.md` OR-7.1), "close it" (an open report whose items are all done), "item open" (a closed report
  with an item not done), "entry open" (a closed report whose entry is not finished), all stated in `outside-reports.md` OR-7.1; or one line saying they agree. It changes nothing. Exit code 0 when they agree, 1 when
  something is named, 2 when GitHub or the lists could not be read. `tools/sync-repos.ps1` runs it with every push,
  without minding its exit code; run it at the start of a session. `-Lists` and `-IssuesFile` name other sources.
  A report with an entry in the outside reports list is judged by that entry, and a new report is
  named by its number alone. It reads numbers, states and titles alone and needs no key; a report's text is read
  with `tools/ReportKey`.
- The outside reports' scripts (`docs/axKit/outside-reports.md`, section 7): `tools/outside-report.ps1` writes a
  report's triage entry (`new`, `review`, `ready`, `done`, `reopen`) and never an approval; `tools/outside-check.ps1`
  holds the work to the maintainer's signed approvals, asks no network, and is run by the pre-push hook, which refuses
  the push when it names anything, and by `tools/session-start.ps1`; `tools/pin-approval-key.ps1 -Trailer <line>` pins
  the approval key the maintainer set or changed in axTask, in a commit of its own; `tools/approvals.ps1` is the
  functions they share and runs nothing.
- `tools/ReportKey` (`dotnet run --project tools\ReportKey -c Release -- <command>`): the maintainer's key for the
  sealed reports, one command per run (`reports-setup.md` section 5, `reports.md` RP-6.1a). `issues` prints every
  open report of `KyleKeane/AxKit-reports`, asked of `gh`, opened with the key: number, labels, state, title, the
  envelope's members in the clear, the plain report ("not sealed" for an issue of 5.8.0 or earlier). `open <file>`
  does so for one issue body or envelope, from a file or standard input. `public` prints the key's public half and
  fingerprint and says whether this build seals for it; `seal <file>` seals a text as a copy of axKit does, for
  trying `open`. `new` made the key once (it refuses while one exists); `export <file>` writes a backup of the
  private half under a passphrase (refusing an existing file), and `import <file>` reads one back (refusing while a
  key exists); both read the passphrase from standard input. The private half is in
  `%LOCALAPPDATA%\AxKit-release\reports-key.bin` on the maintainer's computer and is never printed; its backup is in
  the private repository `KyleKeane/AxKit-keys`, cloned as `..\axkit-keys`:
  `Get-Content ..\axkit-keys\reports-key.passphrase.txt | dotnet run --project tools\ReportKey -c Release -- import ..\axkit-keys\reports-key.backup`.
  Without the key or its backup, no sealed report can be read.
- `tools/PtyCapture`: records a shell as axTerminal starts it, for a fixture of axTerminal's (`--shell`; `--dump`
  reads a recording with personal data replaced; never `--raw`). The `record-fixture` skill has the steps.
- `tools/ChatRecord --out <file.http> --port <port> --method GET|POST --path <path>`: records what a chat server on
  this computer answers to one request, byte for byte with the time of every read, for axChatLocal's fixtures
  (`docs/axChatLocal/SPEC.md` CH-9.1, `tests/fixtures/chat/README.md`). It connects to 127.0.0.1 alone and never
  writes the key it was given into the recording.
- `tools/LlamaStandIn`: the stand-in of llama.cpp's `llama-server` for axChatLocal's window scripts
  (`docs/axChatLocal/SPEC.md` CH-9.2, CH-10), started by axChatLocal in place of the server. It answers from the
  recordings of `tests/fixtures/chat` on 127.0.0.1 alone, so that no script starts the real server.
- `tools/ClaudeProbe stream [--only <case>] [--shape <file>] [--keep <folder>]` (built into a scratch folder:
  `dotnet build tools\ClaudeProbe -c Release -o <folder>`, then `dotnet build-server shutdown`) measures Claude Code's
  non-interactive stream (`docs/axChatCloud/stream-mode.md` rests on it): its cases (its usage text names them) played against the installed Claude Code, each a
  process of its own with the smallest model, no session saved (the one case that takes a session up again saves it
  and deletes its file from Claude Code's store afterwards) and no MCP server but the probe's own stand-in
  permission tool (the same program, `permission-tool`); kinds, names and times are printed, never a text, a path or
  an id; exit code 1 when a case fails. `tools/upstream.ps1 -Verify claude` runs it as Claude Code's probe
  (`"probes": ["stream"]` in `upstream.json`) and writes `docs/axChatCloud/stream-shape.json` again. `stream --record
  tests\fixtures\streams [--only <case>]` records the stream fixtures through its whitelist; its `README.md` has the
  rules, the `record-fixture` skill the steps. It is never shipped and never started by axKit.
- `tools/KeyProbe [--send]` (built into a scratch folder: `dotnet build tools\KeyProbe -c Release -o
  %TEMP%\axkit-scratch\keyprobe`, then `dotnet build-server shutdown`; run `KeyProbe.exe` from there) measures what a
  window's text gets of a held key while NVDA runs: a window, "Key probe", of a single-line text and a multi-line text,
  each named by what to press there (Backspace held, Tab; Enter held, then Enter held with one Escape; Alt+F4 ends it,
  Escape does nothing). It writes `%TEMP%\axkit-work\key-probe-<yyyyMMdd-HHmmss>.txt`: every key message of the texts
  with its lParam split, its time, its extra information, `GetKeyState` and `GetAsyncKeyState`; the async state of
  Backspace, Enter and Escape sampled every 5 ms; every keyboard WM_INPUT (Raw Input, in front or behind); and at the
  end a summary, one line per finding. Then the file's name goes into `%TEMP%\axkit-work\key-probe-last.txt`. A key
  other than the measured ones, the modifiers, F4, Insert and Caps Lock is written as "other", with no code. Started
  by hand it sends nothing; `--send` sends the keys itself once its window is in front (key-downs 33 ms apart for 1.5
  s, then one key-up) and closes, stopping when the window leaves the front: for the coordinator's pass with NVDA,
  when the maintainer is away. It shows its window on the desktop it is started on, so it is started by the
  maintainer or at his word, never by a test or a probe. Its summary is tested by `KeyProbeSummaryTests`.
