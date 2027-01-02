<#
.SYNOPSIS
  Runs every test project of axKit in the Test configuration, Release's settings with the window scripts' switches.

.DESCRIPTION
  The configuration is tools\build-kind.ps1's play, the Test build of docs\axKit\test-build.json (docs/axKit/SPEC.md
  AX-11.17): Release's settings plus one compile symbol, under which alone a test run takes the window scripts'
  switches; what ships is Release, built by publish.ps1 alone, and NoTestDoorTests holds the difference to its list.

  The test projects are found under tests\ (every *.Tests.csproj), so a new app's tests are included without an edit
  here. They run in one dotnet test over a solution filter of the test projects alone, written for the run (no test
  project references src\AxKit, so the bin\Debug a running axKit holds open is never touched; one run was 17 per cent
  faster than one project at a time on the development computer, with the same free memory, 2026-11-25); one app's
  tests run alone. Never through the whole solution: it would build src\AxKit into that bin\Debug. Never Debug either:
  only Release and Test treat warnings as errors (Directory.Build.props), so a test that passes in Debug can still stop
  a release; 3.3.0 was lost that way.
  run.ps1 -Test calls this script. Exit code 0 when every project passed, otherwise the first failure's.

  The slow set is left out unless -All is given (docs/axKit/process.json, the maintainer's decision of 2026-12-16):
  the test classes marked [Trait("Speed", "Slow")], which start programs and scripts many times over and test what
  changes rarely (tools\item.ps1, the guard, the approval scripts, the privacy scan, the run of a
  program). Measured on 2026-12-16 they were six of 363 classes and 1,462 of 2,281 summed seconds. GitHub's build
  runs every test at every push; here -All runs them after a change to what they test. The last line of a run says
  what was left out.

  This script runs the tests alone. The quick checks (tools\pages.ps1 -Check: every generated page, the menu paths
  the documents name, the outside programs' record, the scripts' rules) run at the push (tools\push-check.ps1) and
  on GitHub, and by hand at any time. CI does three things this script does not: it runs the slow set, it builds and
  tests the whole solution in one go, src\AxKit and the tools among it, which nothing here compiles (release.ps1
  therefore refuses while the newest build of origin/main on GitHub is not a success), and it builds the Store
  package (publish.ps1 -Msix).

  Before anything is built, the script refuses a clone whose git hooks are not installed, on the computer that has
  the management lists beside the repository: see the comment at the check.

  Two test runs at once on the computer, one in a checkout: a run takes one of the computer's two test-run slots and
  its checkout's own lock (two runs of one checkout build into the same bin and obj), and waits, saying so in one line,
  while both slots are taken or another run of its checkout goes on. A window run on the hidden desktop goes on beside
  the tests; a pass with NVDA takes both slots and plays alone. Measured on 2026-12-20 on 19.5 GB and 8 processors
  (tools\AxAutomate\RunLock.cs, TestRuns): two runs at once and a window run beside them all passed, with 11 GB free;
  a third run only slowed the others, the processors being full, and a window script of held keys failed beside three.

  A run that passes leaves its record, so that tools\hand-back.ps1 does not run again what was just run (backlog
  entries 41 and 46: a hand-back ran again, for 37 and 43 minutes, the classes its builder had run on the same state):
  the worktree's state as tools\hand-back-record.ps1 counts it (git's status, its diff against HEAD and each untracked
  file's bytes) and its head, both taken when the run starts and found the same at its end, the project ('' for every
  project), the classes named (none for the whole project), -All or not, and the time, put first in
  %TEMP%\axkit-work\hand-back\passed-runs\<worktree>.json (inside the guard's row G17, which keeps an agent from
  writing there), which keeps the newest 20. A run that failed, was ended, or whose
  worktree changed under it writes none; any later change of the worktree gives another state, which no record covers.
  The record is written last, after every exit of a run that did not pass; a record that cannot be written never
  changes the run's outcome.

  A run that failed leaves a line too, in %TEMP%\axkit-work\hand-back\test-failures.jsonl (time, worktree, project,
  classes, failed: the names of the "Failed <name>" lines, and the state and head the run started on), which
  tools\flaky.ps1 reads to tell a test that failed and later passed on the same state: a flaky test. It is written in a
  try after the run, so it never changes the outcome, and only when a test name was read.

.EXAMPLE
  .\test.ps1                 # every test project, without the slow set
  .\test.ps1 axFile          # one project: tests\AxFile.Tests
  .\test.ps1 axKit -All      # one project with its slow classes, after a change to a script they test
  .\test.ps1 axKit -Class GuardTests, ItemScript   # the classes whose name holds a word, slow or not, and nothing else

.ROLE
  Group: test
  For: builder, coordinator, writer
  Example: .\test.ps1 AxKit -Class BriefScriptTests
#>
[CmdletBinding()]
param(
    # One app's tests alone, by the folder name without ".Tests" (axFile, axKit, axChatCloud, ...).
    [Parameter(Position = 0)]
    [string]$Only = '',
    # The slow set too: every test, as GitHub's build runs them.
    [switch]$All,
    # Only the test classes whose name holds one of these words (GuardTests; ItemScript, CommitScript), slow or not:
    # the tests of the one thing changed, in place of the whole slow set or a bare dotnet test with a filter.
    [string[]]$Class = @(),
    # Without the classes that judge the old program alone (tools\resting-tests.ps1), for the one project named: what
    # tools\commit.ps1 gives when a commit does not touch the old code.
    [switch]$Rest
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$projects = @(Get-ChildItem -Path (Join-Path $root 'tests') -Filter '*.Tests.csproj' -Recurse -File |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
    Sort-Object Name)
if ($Only -ne '') {
    $projects = @($projects | Where-Object { $_.BaseName -eq "$Only.Tests" })
    if ($projects.Count -eq 0) {
        Write-Host "No test project tests\$Only.Tests."
        exit 1
    }
}

# The hooks are installed (root CLAUDE.md rules 7 and 9): the commit-msg hook marks each commit's item in the priorities
# list and the pre-push hook syncs the repositories beside this one, and both do nothing in a clone where the setting
# was never made. Only on a computer that has the lists (..\axkit-management): a contributor's clone and CI have no
# lists to keep. The setting may hold tools/hooks or the folder's full path, as release.ps1's check allows. In a
# worktree beside the checkout (a branch's own folder) the setting is the checkout's, with the full path of its
# hooks, and those are the hooks that run there: that passes too.
. (Join-Path $root 'tools\siblings.ps1')
if (Test-Path -LiteralPath (Get-BesideFolder 'axkit-management')) {
    if (-not (Test-HooksInstalled $root)) {
        Write-Host 'The git hooks are not installed in this clone, so no commit marks its item and no push syncs the lists. Run once: git config core.hooksPath tools/hooks'
        exit 1
    }
}

# The tests run on a desktop of their own (tools\own-desktop.ps1): a window a test makes can then never take the
# front from the window the user works in, which NVDA would read as that window arriving again.
. (Join-Path $root 'tools\own-desktop.ps1')

# The configuration the tests build: the Test build, asked of tools\build-kind.ps1 on each dotnet line, never one
# typed here or carried in a variable (NoTestDoorTests).
. (Join-Path $root 'tools\build-kind.ps1')

# The slow set is left out by its trait unless -All is given; the runner takes the filter as two arguments.
$speed = if ($All) { @() } else { @('--filter', 'Speed!=Slow') }

if ($Rest) {
    if ($Only -eq '' -or $All -or $Class.Count -gt 0) { Write-Host '-Rest goes with one project, without -All and -Class.'; exit 1 }
    $resting = & (Join-Path $root 'tools\resting-tests.ps1') -Filter $Only
    if ($LASTEXITCODE -ne 0) { Write-Host "Which tests rest could not be read: $resting"; exit 1 }
    if ($resting) { $speed = @('--filter', "Speed!=Slow&$resting") }
}

# The classes named: each word must be in the name of a test class of the projects run, since the runner passes
# when its filter matches nothing, and a word mistyped would read as tests that passed. The words also when they
# came as one text with commas (powershell.exe -File passes a list so).
$Class = @($Class | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
if ($Class.Count -gt 0) {
    foreach ($word in $Class) {
        if ($word -notmatch '^\w+$') { Write-Host "-Class takes words of a test class's name (letters and digits): '$word' is none."; exit 1 }
        $declared = @($projects | ForEach-Object { Get-ChildItem -LiteralPath $_.DirectoryName -Filter *.cs -Recurse -File } |
            Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
            Select-String -Pattern "\bclass\s+\w*$word\w*" -List)
        if ($declared.Count -eq 0) { Write-Host "No test class of the projects run has '$word' in its name."; exit 1 }
    }
    $speed = @('--filter', (($Class | ForEach-Object { "FullyQualifiedName~$_" }) -join '|'))
}

# The tests' own folders in the temporary folder (measured 2026-11-27: 1,027 folders of one test class were left
# there, unnoticed for a week). Every test's TempFolder starts with axkit-test-; the others are the few tests that
# make a folder of their own. Each name has this
# run's mark right after its beginning (AXKIT_TEST_RUN, tests\Shared\TempFolder.cs), and after the run none of this
# run's may be left: a leak shows at once, and another run beside this one (the push check on a clean copy) is never
# counted. TempFolderTests holds this table against the tests' sources.
$testFolderPrefixes = @('axkit-test-', 'axWorkflow-tests-', 'axkit-failedlogs-test-', 'axhelp-tests-', 'axclaude-nowhere-', 'axmcp-tests-', 'axmedia-settings-', 'axkit-startup-', 'axTemplate-tests-', 'axterminal-tests-', 'axjson-tests-')
$testRun = 'r' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$env:AXKIT_TEST_RUN = $testRun
function Get-TestFolderCount {
    $temp = [IO.Path]::GetTempPath()
    @(Get-ChildItem -LiteralPath $temp -Directory -ErrorAction SilentlyContinue | Where-Object {
        $name = $_.Name
        @($testFolderPrefixes | Where-Object { $name.StartsWith($_ + $testRun + '-', [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0
    }).Count
}

# The locks of a test run, each a named system mutex, so that a lock left by a run that was ended (an abandoned mutex)
# is simply the next run's. tools\AxAutomate\RunLock.cs names the same locks and holds the number with its measured
# reason; FrontTests holds the two files together.
# - This checkout's own, named from its root: two test runs in one checkout or worktree build into the same bin and
#   obj.
# - One of the computer's $testRuns test-run slots, waited for together: a counted lock (a semaphore) would keep the
#   count of a run that was ended, so the count is that many mutexes, each of which Windows gives back, abandoned, when
#   its holder dies. The number and the wait (Wait-AnyLock) are tools\test-slot.ps1's, which tools\planted-faults.ps1
#   reads too; the number is RunLock.TestRuns, with its measured reason there.
# - Not the window runs' lock: a window run on the hidden desktop goes on beside the tests (measured 2026-12-20,
#   RunLock.cs); a pass with NVDA takes every slot, so that no test run goes on beside it.
# A run that waits says so in one line.
. (Join-Path $root 'tools\test-slot.ps1')
$checkoutMark = -join ([System.Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($root.ToUpperInvariant())) | Select-Object -First 6 | ForEach-Object { $_.ToString('x2') })
$checkoutLock = New-Object System.Threading.Mutex($false, ('AxKit.TestRun.Checkout.' + $checkoutMark))
$slots = @(1..$testRuns | ForEach-Object { New-Object System.Threading.Mutex($false, ('AxKit.TestRun.' + $_)) })
# The slot taken keeps its holder file while held (who, from which folder, since when; tools\slots.ps1 prints them).
$slotNames = @(1..$testRuns | ForEach-Object { Get-TestSlotName $_ })
$slotHolder = New-LockHolder (Format-HolderCommand 'test.ps1' $PSBoundParameters) $root
$limit = [TimeSpan]::FromMinutes(180)
# The time of the run, for the log of times (tools\time-log.ps1, printed by tools\times.ps1): the wait at the locks is
# counted apart from the run itself.
# Loaded only where the helper is beside the script, inside a try: a missing helper or any error never changes the run.
$timeLogged = $false
try {
    if (Test-Path -LiteralPath (Join-Path $root 'tools\time-log.ps1')) {
        . (Join-Path $root 'tools\work-folders.ps1')
        . (Join-Path $root 'tools\time-log.ps1')
        $timeLogged = $true
    }
} catch { $timeLogged = $false }
# The record of a run that passed (tools\hand-back-record.ps1), loaded the same way: a missing helper or any error
# never changes the run, and only leaves it without its record.
$passedRunKept = $false
try {
    if (Test-Path -LiteralPath (Join-Path $root 'tools\hand-back-record.ps1')) {
        . (Join-Path $root 'tools\ordinal.ps1')
        . (Join-Path $root 'tools\hand-back-record.ps1')
        $passedRunKept = $true
    }
} catch { $passedRunKept = $false }
$waitStarted = Get-Date
if ((Wait-AnyLock @($checkoutLock) ([TimeSpan]::Zero)) -lt 0) {
    Write-Host 'Waiting for another test run in this checkout to end: two would build into the same bin and obj.'
    if ((Wait-AnyLock @($checkoutLock) $limit) -lt 0) {
        Write-Host 'Not run: another test run in this checkout did not end within 180 minutes.'
        exit 1
    }
}
$slot = Wait-AnyLock $slots ([TimeSpan]::Zero) $slotNames $slotHolder
if ($slot -lt 0) {
    Write-Host "Waiting for a test run on this computer to end, or a pass with NVDA: $testRuns test runs go on at once."
    $slot = Wait-AnyLock $slots $limit $slotNames $slotHolder
    if ($slot -lt 0) {
        $checkoutLock.ReleaseMutex()
        Write-Host "Not run: none of the $testRuns test runs on this computer ended within 180 minutes."
        exit 1
    }
}

$runStarted = Get-Date
$waitedSeconds = ($runStarted - $waitStarted).TotalSeconds
# The worktree's state and head as the run starts, once the locks are taken: what the run builds and tests.
$passedState = ''
$passedHead = ''
if ($passedRunKept) {
    try { $passedState = Get-WorktreeState $root; $passedHead = Get-WorktreeHead $root } catch { $passedState = ''; $passedHead = '' }
}
$runPassed = $false
# The names of the tests that failed, read from the run's "Failed <name>" lines as they pass by, for the record of a
# failed run (tools\flaky.ps1 reads it). The lines are passed on unchanged.
$failedNames = New-Object System.Collections.Generic.List[string]
$readFailed = { if ("$_" -match '^\s*Failed\s+(\S+)') { if (-not $failedNames.Contains($Matches[1])) { $failedNames.Add($Matches[1]) } }; $_ }
try {
    # The runner writes a failing test to stderr; when this script's output is redirected (a log, a gate run), Windows
    # PowerShell would turn that line into a terminating error under Stop and end the run at the first failure. The
    # exit code below is the check.
    $ErrorActionPreference = 'Continue'
    if ($Only -eq '') {
        # Every project in one run: a solution filter of the test projects, written to a temporary folder for this run
        # from the projects found, so that a new app's tests need no edit anywhere.
        $filter = Join-Path ([IO.Path]::GetTempPath()) ("axkit-tests-" + [Guid]::NewGuid().ToString('N') + ".slnf")
        $names = @($projects | ForEach-Object { $_.FullName.Substring($root.Length + 1) })
        $json = [ordered]@{ solution = [ordered]@{ path = (Join-Path $root 'AxKit.sln'); projects = $names } } | ConvertTo-Json -Depth 4
        [IO.File]::WriteAllText($filter, $json, (New-Object System.Text.UTF8Encoding($false)))
        Write-Host "Testing $($projects.Count) test projects in one run..."
        try {
            # The runner's console logger at minimal: a failing test with its message and stack trace, no line for a
            # test that passed (at -v q alone the runner would print a failure's name and no word of why).
            Invoke-OnOwnDesktop dotnet test $filter --configuration (Get-BuildKind 'play') --nologo -v q --logger 'console;verbosity=minimal' @speed | ForEach-Object $readFailed
            $code = $LASTEXITCODE
        } finally {
            Remove-Item -LiteralPath $filter -ErrorAction SilentlyContinue
        }
        if ($code -ne 0) {
            Write-Host "A test project failed (the lines above name it)."
            exit $code
        }
    } else {
        foreach ($project in $projects) {
            Write-Host "Testing $($project.BaseName)..."
            Invoke-OnOwnDesktop dotnet test $project.FullName --configuration (Get-BuildKind 'play') --nologo -v q --logger 'console;verbosity=minimal' @speed | ForEach-Object $readFailed
            if ($LASTEXITCODE -ne 0) {
                Write-Host "$($project.BaseName) failed."
                exit $LASTEXITCODE
            }
        }
    }
    $runPassed = $true
} finally {
    # One line of times for the log: names of projects and classes only, never output or a path.
    $timeWhat = if ($Only -eq '') { 'all projects' } else { $Only }
    if ($Class.Count -gt 0) { $timeWhat += "; class $($Class -join ', ')" }
    if ($All) { $timeWhat += '; with the slow set' }
    if ($Rest) { $timeWhat += '; the old program''s tests rest' }
    if ($timeLogged) { try { Write-TimeLine 'test' $timeWhat $runStarted $runPassed $waitedSeconds -Holder (Split-Path -Leaf $root) } catch { } }
    # A run that failed leaves one line in test-failures.jsonl beside the records of passed runs, for tools\flaky.ps1:
    # time, worktree, project, classes, the names of the tests that failed, and the worktree's state and head as the run
    # started (a failure whose same state later passed was flaky). In a try, after the run: it never changes the outcome.
    if (-not $runPassed -and $failedNames.Count -gt 0) {
        try {
            $failedLine = [ordered]@{
                time = (Get-Date).ToString('yyyy-MM-ddTHH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture)
                worktree = (Split-Path -Leaf $root)
                project = $Only
                classes = @($Class)
                failed = @($failedNames)
                state = $passedState
                head = $passedHead
            }
            $failedFolder = Join-Path ([IO.Path]::GetTempPath()) 'axkit-work\hand-back'
            [void][IO.Directory]::CreateDirectory($failedFolder)
            [IO.File]::AppendAllText((Join-Path $failedFolder 'test-failures.jsonl'), ((ConvertTo-Json -InputObject $failedLine -Compress) + "`n"), (New-Object System.Text.UTF8Encoding($false)))
        } catch { }
    }
    # The build servers (the compiler server, any MSBuild node) end with the run instead of idling for minutes on
    # several hundred megabytes, whichever way the run ended (Directory.Build.rsp).
    dotnet build-server shutdown | Out-Null
    Remove-Item Env:AXKIT_TEST_RUN -ErrorAction SilentlyContinue
    Remove-LockHolder $slotNames[$slot]
    $slots[$slot].ReleaseMutex()
    $checkoutLock.ReleaseMutex()
    $slots | ForEach-Object { $_.Dispose() }
    $checkoutLock.Dispose()
}

$foldersLeft = Get-TestFolderCount
if ($foldersLeft -gt 0) {
    Write-Host "The tests passed, but left $foldersLeft folders of their own in $([IO.Path]::GetTempPath()) (names starting with one of $($testFolderPrefixes -join ', ') and then $testRun-): a test does not clean up after itself."
    exit 1
}

# The run passed: its record, after every exit of a run that did not pass, written only when the worktree is still
# the state and head it started on (tools\hand-back-record.ps1); tools\hand-back.ps1 takes a test line it covers as
# given on that state.
if ($passedRunKept -and $passedState -and -not $Rest) {
    try { [void](Write-PassedRun $root $Only $Class ([bool]$All) $passedState $passedHead) } catch { }
}

if ($Class.Count -gt 0) {
    Write-Host "The test classes named ($($Class -join ', ')) passed, in $($projects.Count) test project(s). Nothing else was run."
} elseif ($All) {
    Write-Host "All $($projects.Count) test projects passed, the slow set among them."
} else {
    Write-Host "All $($projects.Count) test projects passed. Left out: the slow set (the classes marked Speed Slow), which GitHub's build runs at every push and .\test.ps1 -All runs here."
}

exit 0
