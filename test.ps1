<#
.SYNOPSIS
  Runs every test project of axKit in the Release configuration, the configuration GitHub Actions builds.

.DESCRIPTION
  The test projects are found under tests\ (every *.Tests.csproj), so a new app's tests are included without an edit
  here. They run in one dotnet test over a solution filter of the test projects alone, written for the run (no test
  project references src\AxKit, so the bin\Debug a running axKit holds open is never touched; one run was 17 per cent
  faster than one project at a time on the development computer, with the same free memory, 2026-11-25); one app's
  tests run alone. Never through the whole solution: it would build src\AxKit into that bin\Debug. Release is what the workflows build, and only Release treats warnings as errors
  (Directory.Build.props), so a test that passes in Debug can still stop a release; 3.3.0 was lost that way.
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

  One run at a time on the computer: the tests run under the lock the window runner takes around its scripts
  (tools\AxAutomate\RunLock.cs), so a test run waits while a window run or another test run goes on, in whichever
  checkout or worktree that one was started, and says so in one line; a window run waits for the tests the same way.

.EXAMPLE
  .\test.ps1                 # every test project, without the slow set
  .\test.ps1 axFile          # one project: tests\AxFile.Tests
  .\test.ps1 axKit -All      # one project with its slow classes, after a change to a script they test
  .\test.ps1 axKit -Class GuardTests, ItemScript   # the classes whose name holds a word, slow or not, and nothing else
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
    [string[]]$Class = @()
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

# The slow set is left out by its trait unless -All is given; the runner takes the filter as two arguments.
$speed = if ($All) { @() } else { @('--filter', 'Speed!=Slow') }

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
$testFolderPrefixes = @('axkit-test-', 'axAutomate-tests-', 'axkit-failedlogs-test-', 'axhelp-tests-', 'axclaude-nowhere-', 'axmcp-tests-', 'axmedia-settings-', 'axkit-startup-', 'axTemplate-tests-', 'axterminal-tests-')
$testRun = 'r' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$env:AXKIT_TEST_RUN = $testRun
function Get-TestFolderCount {
    $temp = [IO.Path]::GetTempPath()
    @(Get-ChildItem -LiteralPath $temp -Directory -ErrorAction SilentlyContinue | Where-Object {
        $name = $_.Name
        @($testFolderPrefixes | Where-Object { $name.StartsWith($_ + $testRun + '-', [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0
    }).Count
}

# One run at a time on the computer, tests and window runs alike: the window runner's own lock, a named system mutex
# (tools\AxAutomate\RunLock.cs, whose name this is; FrontTests holds the two together), is taken here around the
# tests. A test run beside a window pass failed a timing check (2026-12-16), and so did the test runs of two builders
# beside each other on this computer's 7 GB: until now they took turns by care alone. A lock left by a run that was
# ended (an abandoned mutex) is this run's.
function Wait-RunLock([System.Threading.Mutex]$lock, [TimeSpan]$limit) {
    try { return $lock.WaitOne($limit) }
    catch {
        if ($_.Exception -is [System.Threading.AbandonedMutexException] -or $_.Exception.InnerException -is [System.Threading.AbandonedMutexException]) { return $true }
        throw
    }
}
$runLock = New-Object System.Threading.Mutex($false, 'AxKit.AxAutomate.WindowRun')
$runLockHeld = Wait-RunLock $runLock ([TimeSpan]::Zero)
if (-not $runLockHeld) {
    Write-Host 'Waiting for a window run or another test run to end: one runs at a time on this computer.'
    $runLockHeld = Wait-RunLock $runLock ([TimeSpan]::FromMinutes(180))
    if (-not $runLockHeld) {
        Write-Host 'Not run: a window run or another test run did not end within 180 minutes.'
        exit 1
    }
}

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
            Invoke-OnOwnDesktop dotnet test $filter --configuration Release --nologo -v q --logger 'console;verbosity=minimal' @speed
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
            Invoke-OnOwnDesktop dotnet test $project.FullName --configuration Release --nologo -v q --logger 'console;verbosity=minimal' @speed
            if ($LASTEXITCODE -ne 0) {
                Write-Host "$($project.BaseName) failed."
                exit $LASTEXITCODE
            }
        }
    }
} finally {
    # The build servers (the compiler server, any MSBuild node) end with the run instead of idling for minutes on
    # several hundred megabytes, whichever way the run ended (Directory.Build.rsp).
    dotnet build-server shutdown | Out-Null
    Remove-Item Env:AXKIT_TEST_RUN -ErrorAction SilentlyContinue
    $runLock.ReleaseMutex()
    $runLock.Dispose()
}

$foldersLeft = Get-TestFolderCount
if ($foldersLeft -gt 0) {
    Write-Host "The tests passed, but left $foldersLeft folders of their own in $([IO.Path]::GetTempPath()) (names starting with one of $($testFolderPrefixes -join ', ') and then $testRun-): a test does not clean up after itself."
    exit 1
}

if ($Class.Count -gt 0) {
    Write-Host "The test classes named ($($Class -join ', ')) passed, in $($projects.Count) test project(s). Nothing else was run."
} elseif ($All) {
    Write-Host "All $($projects.Count) test projects passed, the slow set among them."
} else {
    Write-Host "All $($projects.Count) test projects passed. Left out: the slow set (the classes marked Speed Slow), which GitHub's build runs at every push and .\test.ps1 -All runs here."
}

exit 0
