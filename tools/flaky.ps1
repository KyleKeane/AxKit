<#
.SYNOPSIS
  Which tests are flaky, how often, and why: each test's flaky failures over the runs it was in, with the rate and its
  95 percent Wilson interval, and the cause the table of docs\axKit\flaky.json names for it.

.DESCRIPTION
  A flaky failure is a failure of a test on code that then passed. Two sources count them:
  - GitHub's runs of build.yml on main (gh run list: id, attempt, conclusion, time). For each run whose attempt is above 1
    and that ended in success, gh run view <id> --attempt 1 --log-failed gives the failed log of its first attempt, and
    the test names of its "[FAIL]" lines are each a flaky failure of that test; a theory's name with its parameters,
    "Name(charged: False)", is the test "Name". A run whose log gave no name is printed on a line of its own, "unread:
    run <id>", so that the runs counted and the names read add up.
  - The local record of failed test runs, %TEMP%\axkit-work\hand-back\test-failures.jsonl, which test.ps1 appends to
    (time, worktree, project, classes, failed, and the worktree's state and head as the run started). A failure whose
    same worktree state later passed, in the record of passed runs (tools\hand-back-record.ps1, passed-runs\<worktree>.json,
    a run that covers the project and classes of the failed one), is a flaky failure too. A line without a state is no
    judge of that and is passed over.

  It prints, a line to a test, the flaky failures, the runs it counts them over (GitHub's runs of the window, and the
  local runs that ran that test's class), the rate (failures over runs) and its 95 percent Wilson interval: center
  (p + z^2/2n)/(1 + z^2/n), half width z sqrt(p(1-p)/n + z^2/4n^2)/(1 + z^2/n), z 1.96; the most flaky first. A test the
  table of docs\axKit\flaky.json names is marked with its cause, a flaky test the table does not name with "cause not
  yet named". The tests of the table are on the page even when no flaky failure of them was found.

  -Since <date> counts only what began on or after the date.

  -Repeat <n> -Class <class> runs that test class n times through test.ps1 (-Project names one project, as test.ps1's
  first argument does) and prints its passes, its failures and the Wilson interval of its failure rate; -Load starts a
  second test run of the whole AxKit project beside each repeat, to measure the rate under load. A test run takes its
  checkout's lock, so the load run must be of another checkout to run beside the repeat: -LoadRoot names it (another
  worktree); without it the load run is of this checkout and waits for the repeat's turn.

  -Check holds docs\axKit\flaky.json: its "about"; "causes" the closed list timing, shared-state, ordering, load and
  script-changed-under-test, each with its words and its mend; "tests" each with a test (namespace, class and method), a
  cause of the list, evidence, a mend, and an item or "mended <commit>"; a test not twice. A cause off the list, a test
  without evidence, a mend or an item is refused. Exit code 1 when it refuses.

  -From <folder> reads a folder of recorded answers in place of GitHub and the real records, and never starts gh:
  gh-runs.json (the answer of gh run list: a list of databaseId, attempt, conclusion, createdAt), logs\<databaseId>.txt
  (the failed log of that run's first attempt), test-failures.jsonl and passed-runs\<worktree>.json. -Table names another
  flaky.json, -Root another repository. The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\flaky.ps1                                    the flaky tests, the most flaky first
  .\tools\flaky.ps1 -Since 2026-12-01                  only what began in December
  .\tools\flaky.ps1 -Repeat 20 -Class ProgressTests    one class twenty times: passes, failures, the interval
  .\tools\flaky.ps1 -Repeat 20 -Class ProgressTests -Load -LoadRoot ..\other-worktree
  .\tools\flaky.ps1 -Check                             the table holds

.ROLE
  Group: check
  For: coordinator
  Example: .\tools\flaky.ps1 -Since 2026-12-01
#>
[CmdletBinding()]
param([string]$Since = '', [int]$Repeat = 0, [string]$Class = '', [string]$Project = '', [switch]$Load, [string]$LoadRoot = '',
    [switch]$Check, [string]$From = '', [string]$Table = '', [string]$Root = '')

$ErrorActionPreference = 'Stop'
$invariant = [Globalization.CultureInfo]::InvariantCulture
$repository = if ($Root) { [IO.Path]::GetFullPath($Root) } else { Split-Path -Parent $PSScriptRoot }
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'hand-back-record.ps1')
. (Join-Path $PSScriptRoot 'pilot-records.ps1')

# The causes a flaky test may have: a closed list, held by -Check.
$closedCauses = @('timing', 'shared-state', 'ordering', 'load', 'script-changed-under-test')

function Format-Rate([double]$Value) { return $Value.ToString('0.###', $invariant) }

# The 95 percent Wilson interval of Failures in Runs: center (p + z^2/2n)/(1 + z^2/n), half width
# z sqrt(p(1-p)/n + z^2/4n^2)/(1 + z^2/n), z 1.96; clipped to 0 and 1.
function Get-Wilson([double]$Failures, [double]$Runs) {
    if ($Runs -le 0) { return [pscustomobject]@{ Rate = -1.0; Low = 0.0; High = 1.0 } }
    $z = 1.96
    $p = $Failures / $Runs
    $over = 1 + $z * $z / $Runs
    $center = ($p + $z * $z / (2 * $Runs)) / $over
    $half = $z * [Math]::Sqrt($p * (1 - $p) / $Runs + $z * $z / (4 * $Runs * $Runs)) / $over
    return [pscustomobject]@{ Rate = $p; Low = [Math]::Max(0.0, $center - $half); High = [Math]::Min(1.0, $center + $half) }
}

function Get-List($Value) { if ($null -eq $Value) { return @() } return @($Value) }

# ---- -Check ----

if ($Check) {
    $path = if ($Table) { $Table } else { Join-Path $repository 'docs\axKit\flaky.json' }
    $data = Read-JsonFile $path
    if ($null -eq $data) { Write-Host "flaky: cannot read $path."; exit 1 }
    $problems = New-Object System.Collections.Generic.List[string]
    if (-not (Get-Text (Get-Value $data 'about'))) { $problems.Add('"about" is missing') }
    $ids = @()
    foreach ($cause in (Get-List (Get-Value $data 'causes'))) {
        $id = Get-Text (Get-Value $cause 'id')
        if (-not $id) { $problems.Add('a cause has no id'); continue }
        $ids += $id
        if ($closedCauses -cnotcontains $id) { $problems.Add("the cause '$id' is off the closed list ($($closedCauses -join ', '))") }
        if (-not (Get-Text (Get-Value $cause 'words'))) { $problems.Add("the cause '$id' has no words") }
        if (-not (Get-Text (Get-Value $cause 'mend'))) { $problems.Add("the cause '$id' has no usual mend") }
    }
    foreach ($one in $closedCauses) { if ($ids -cnotcontains $one) { $problems.Add("the cause '$one' of the closed list is missing") } }
    $seen = @{}
    $count = 0
    foreach ($entry in (Get-List (Get-Value $data 'tests'))) {
        $count++
        $name = Get-Text (Get-Value $entry 'test')
        if (-not $name) { $problems.Add("test $count has no name"); continue }
        if ($seen.ContainsKey($name)) { $problems.Add("the test $name is written twice") }
        $seen[$name] = $true
        if ($name -notmatch '^\w+(\.\w+)+$') { $problems.Add("the test $name is no full name (namespace, class and method)") }
        $cause = Get-Text (Get-Value $entry 'cause')
        if ($closedCauses -cnotcontains $cause) { $problems.Add("the test $name has the cause '$cause', which is off the list ($($closedCauses -join ', '))") }
        if (-not (Get-Text (Get-Value $entry 'evidence'))) { $problems.Add("the test $name has no evidence") }
        if (-not (Get-Text (Get-Value $entry 'mend'))) { $problems.Add("the test $name has no mend") }
        $item = Get-Text (Get-Value $entry 'item')
        if (-not $item -or ($item -like 'mended*' -and $item -notmatch '^mended \S+$')) { $problems.Add("the test $name has no item, and is not 'mended <commit>'") }
    }
    if ($problems.Count -gt 0) {
        Write-Host "flaky: $($problems.Count) fault(s) in ${path}:"
        foreach ($one in $problems) { Write-Host "- $one" }
        exit 1
    }
    Write-Host "flaky: $($ids.Count) causes, $count tests: ok"
    exit 0
}

# ---- -Repeat: one class, n times ----

if ($Repeat -gt 0 -or $Class) {
    if ($Repeat -le 0 -or -not $Class) { Write-Host 'flaky: -Repeat <n> and -Class <class> go together.'; exit 2 }
    $testScript = Join-Path $repository 'test.ps1'
    $loadScript = Join-Path $(if ($LoadRoot) { [IO.Path]::GetFullPath($LoadRoot) } else { $repository }) 'test.ps1'
    $passed = 0; $failed = 0
    for ($turn = 1; $turn -le $Repeat; $turn++) {
        $loader = $null
        if ($Load) {
            $loadOut = Join-Path ([IO.Path]::GetTempPath()) ('axkit-flaky-load-' + [Guid]::NewGuid().ToString('N') + '.txt')
            $loader = Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $loadScript, 'axKit') -WindowStyle Hidden -PassThru -RedirectStandardOutput $loadOut
        }
        $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $testScript)
        if ($Project) { $arguments += $Project }
        $arguments += @('-Class', $Class)
        & powershell.exe @arguments | Out-Null
        if ($LASTEXITCODE -eq 0) { $passed++ } else { $failed++ }
        if ($null -ne $loader) {
            $loader.WaitForExit()
            Remove-Item -LiteralPath $loadOut -ErrorAction SilentlyContinue
        }
        Write-Host "flaky: run $turn of ${Repeat}: $passed passed, $failed failed so far."
    }
    $wilson = Get-Wilson $failed $Repeat
    $loadWords = if ($Load) { ', each beside a test run of the whole AxKit project' } else { '' }
    Write-Host "flaky: class $Class, $Repeat runs$loadWords`: $passed passes, $failed failures; failure rate $(Format-Rate $wilson.Rate), 95 percent interval $(Format-Rate $wilson.Low) to $(Format-Rate $wilson.High)."
    exit 0
}

# ---- the flaky tests ----

# The window's start as a moment (not named $since: PowerShell names are not case-sensitive, and -Since is a string).
$windowStart = $null
if ($Since) {
    $windowStart = ConvertTo-Moment $Since
    if ($null -eq $windowStart) { Write-Host "flaky: -Since '$Since' is no date."; exit 2 }
}
function Test-InWindow($Moment) { return ($null -eq $windowStart -or ($null -ne $Moment -and $Moment -ge $windowStart)) }

$notes = New-Object System.Collections.Generic.List[string]
$ghFlaky = @{}      # test -> flaky failures on GitHub
$ghRuns = 0
$ghLater = 0
$unread = New-Object System.Collections.Generic.List[string]   # runs that passed at a later attempt, no test name read from them

# GitHub's runs of build.yml on main.
$runs = @()
if ($From) {
    $runs = @(Get-List (Read-JsonFile (Join-Path $From 'gh-runs.json')))
} elseif ($null -eq (Get-Command gh -ErrorAction SilentlyContinue)) {
    $notes.Add('GitHub skipped: gh is not on this computer')
} else {
    $options = @('run', 'list', '--workflow', 'build.yml', '--branch', 'main', '--limit', '500', '--json', 'databaseId,attempt,conclusion,createdAt')
    if ($null -ne $windowStart) { $options += @('--created', ('>=' + $windowStart.ToString('yyyy-MM-dd', $invariant))) }
    Push-Location -LiteralPath $repository
    try {
        $ErrorActionPreference = 'Continue'
        # Outside call, program, gh: reads the runs of build.yml on main (id, attempt, conclusion, time) from GitHub, read only.
        $text = (@(& gh @options 2>$null) -join "`n")
        $code = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
    } finally { Pop-Location }
    if ($code -ne 0) { $notes.Add('GitHub skipped: gh did not answer (offline, or not signed in)') }
    else { try { $runs = @(Get-List (Get-Serializer).DeserializeObject($text)) } catch { $notes.Add('GitHub skipped: the runs do not read') } }
}
foreach ($run in $runs) {
    if ($run -isnot [Collections.IDictionary]) { continue }
    if (-not (Get-Text (Get-Value $run 'conclusion'))) { continue }
    if (-not (Test-InWindow (ConvertTo-Moment (Get-Text (Get-Value $run 'createdAt'))))) { continue }
    $ghRuns++
    if ((Get-Count $run 'attempt') -le 1 -or (Get-Text (Get-Value $run 'conclusion')) -ne 'success') { continue }
    $ghLater++
    $id = Get-Text (Get-Value $run 'databaseId')
    $log = ''
    if ($From) {
        $logFile = Join-Path $From "logs\$id.txt"
        if (Test-Path -LiteralPath $logFile -PathType Leaf) { $log = [IO.File]::ReadAllText($logFile) }
    } else {
        $ErrorActionPreference = 'Continue'
        # Outside call, program, gh: reads the failed log of the first attempt of one run from GitHub, read only.
        $log = (@(& gh run view $id --attempt 1 --log-failed 2>$null) -join "`n")
        $ErrorActionPreference = 'Stop'
    }
    $failedHere = @{}
    foreach ($line in ($log -split "`n")) {
        # A theory's failed name carries its parameters, "Name(charged: False) [FAIL]": the test is the name before the
        # first opening parenthesis, and the parameters' own spaces do not hide it.
        $found = [regex]::Match($line, '\]\s+(\S+?)(?:\(.*\))?\s+\[FAIL\]\s*$')
        if (-not $found.Success) { $found = [regex]::Match($line, '(\S+)\s+\[FAIL\]\s*$') }
        if ($found.Success -and $found.Groups[1].Value.Contains('.')) { $failedHere[$found.Groups[1].Value.Split('(')[0]] = $true }
    }
    # A run that passed at a later attempt whose first attempt's log gave no test name is not lost: it is counted here.
    if ($failedHere.Count -eq 0) { $unread.Add("unread: run $id") }
    foreach ($name in $failedHere.Keys) { $ghFlaky[$name] = 1 + [int]$ghFlaky[$name] }
}
if ($runs.Count -gt 0) { $notes.Add("GitHub: $ghRuns runs of the window, $ghLater passed at a later attempt, $($ghLater - $unread.Count) of them with a test name read") }

# The local record: failed runs, and the passed runs that cover them.
$localFlaky = @{}
$localRuns = New-Object System.Collections.Generic.List[object]   # {Project, Classes, All}, each local run once
$folder = if ($From) { [IO.Path]::GetFullPath($From) } else { Get-HandBackFolder }
$passedByWorktree = @{}
$passedFolder = Join-Path $folder 'passed-runs'
if (Test-Path -LiteralPath $passedFolder -PathType Container) {
    foreach ($file in @(Get-ChildItem -LiteralPath $passedFolder -Filter '*.json' -File)) {
        $mine = @(Read-PassedRuns $file.FullName)
        $passedByWorktree[$file.BaseName] = $mine
        foreach ($one in $mine) { if (Test-InWindow (ConvertTo-Moment "$($one.at)")) { $localRuns.Add($one) } }
    }
}
$failedLines = @(Read-JsonLines (Join-Path $folder 'test-failures.jsonl') | Where-Object { Test-InWindow (ConvertTo-Moment (Get-Text (Get-Value $_ 'time'))) })
foreach ($line in $failedLines) {
    $classes = @(Get-List (Get-Value $line 'classes') | ForEach-Object { "$_" })
    $localRuns.Add([pscustomobject]@{ project = (Get-Text (Get-Value $line 'project')); classes = $classes; all = $false })
    $state = Get-Text (Get-Value $line 'state')
    if (-not $state) { continue }
    $when = ConvertTo-Moment (Get-Text (Get-Value $line 'time'))
    $later = $false
    foreach ($one in @($passedByWorktree[(Get-Text (Get-Value $line 'worktree'))])) {
        if ($null -eq $one) { continue }
        $at = ConvertTo-Moment "$($one.at)"
        if ("$($one.state)" -ceq $state -and $null -ne $at -and $null -ne $when -and $at -gt $when -and (Test-RunCovers $one (Get-Text (Get-Value $line 'project')) $classes)) { $later = $true; break }
    }
    if (-not $later) { continue }
    foreach ($name in @(Get-List (Get-Value $line 'failed') | ForEach-Object { "$_" })) { $localFlaky[$name] = 1 + [int]$localFlaky[$name] }
}
$notes.Add("local: $($failedLines.Count) failed runs, $($localRuns.Count - $failedLines.Count) passed runs")

# Whether a local run ran the class of a test: its project, and its classes (none: every class of the project).
function Test-RanClass($Run, [string]$Test) {
    $parts = $Test.Split('.')
    $className = if ($parts.Count -ge 2) { $parts[$parts.Count - 2] } else { '' }
    $projectName = ($Test -split '\.Tests\.')[0]
    $ranProject = "$($Run.project)".Trim()
    if ($ranProject -and $ranProject -ine $projectName) { return $false }
    $words = @(@($Run.classes) | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
    if ($words.Count -eq 0) { return $true }
    foreach ($word in $words) { if ($className.Contains($word)) { return $true } }
    return $false
}

# The table.
$causeOf = @{}
$tablePath = if ($Table) { $Table } else { Join-Path $repository 'docs\axKit\flaky.json' }
$tableData = Read-JsonFile $tablePath
if ($null -eq $tableData) { $notes.Add("the table $tablePath cannot be read: no cause is named") }
else { foreach ($entry in (Get-List (Get-Value $tableData 'tests'))) { $causeOf[(Get-Text (Get-Value $entry 'test'))] = Get-Text (Get-Value $entry 'cause') } }

$names = @(@($ghFlaky.Keys) + @($localFlaky.Keys) + @($causeOf.Keys) | Where-Object { $_ } | Select-Object -Unique)
$rows = @()
foreach ($name in $names) {
    $failures = [int]$ghFlaky[$name] + [int]$localFlaky[$name]
    $ran = @($localRuns | Where-Object { Test-RanClass $_ $name }).Count
    $runsOf = $ghRuns + $ran
    $wilson = Get-Wilson $failures $runsOf
    $rows += [pscustomobject]@{ Name = $name; Failures = $failures; Runs = $runsOf; Wilson = $wilson; Rate = $wilson.Rate }
}
# The most flaky first: the rate (no rate last), then the failures, both falling, then the name; one text key, ordinal.
$rows = @(Sort-Ordinal $rows { ('{0:D10}' -f [long]((2 - $_.Rate) * 1000000000)) + ('{0:D6}' -f (999999 - [int]$_.Failures)) + $_.Name })

Write-Host '# Flaky tests'
Write-Host ''
$windowWords = if ($null -ne $windowStart) { "since $($windowStart.ToString('yyyy-MM-dd', $invariant))" } else { 'everything in the records' }
Write-Host "Printed by tools/flaky.ps1 for $windowWords; $($notes -join '; '). A flaky failure is a failure of a test on code that then passed; the rate is the flaky failures over the runs counted, with its 95 percent Wilson interval."
foreach ($one in $unread) { Write-Host $one }
if ($rows.Count -eq 0) { Write-Host 'No flaky failure found, and no test in the table.' }
foreach ($row in $rows) {
    $cause = if ($causeOf.ContainsKey($row.Name) -and $causeOf[$row.Name]) { "cause $($causeOf[$row.Name])" } else { 'cause not yet named' }
    if ($row.Runs -le 0) { Write-Host "- $($row.Name): $($row.Failures) flaky failures in 0 runs; no rate; $cause"; continue }
    Write-Host "- $($row.Name): $($row.Failures) flaky failures in $($row.Runs) runs; rate $(Format-Rate $row.Rate); 95 percent interval $(Format-Rate $row.Wilson.Low) to $(Format-Rate $row.Wilson.High); $cause"
}
exit 0
