<#
.SYNOPSIS
  Runs window scripts on the hidden desktop from a runner of its own: several scripts or folders in one call, the
  output redacted, one line per script at the end.

.DESCRIPTION
  The pitfalls this script removes:
  - "dotnet run --project tools\AxAutomate --no-build" runs the runner from its own bin folder, and a check started
    beside it (tools\upstream.ps1 -Verify, which builds that folder) cannot copy its files (MSB3027) and fails: here
    the runner is built into a folder of its own under %TEMP%, by the commit and the state of the runner's sources,
    and run from there, so nothing else's build meets it;
  - the runner takes one script or folder a call, and a loop of calls in a foreach statement cannot be redirected
    (PowerShell refuses *> after a statement): here any number of scripts and folders are given at once;
  - the output carries the account path, to be replaced by hand: here it goes through tools\redact.ps1.
  The runner's own lock (RunLock) still keeps two runs of the hidden desktop apart; a run waits for the one before.
  -Exe names the AxKit.exe to run (by default the scratch build, %TEMP%\axkit-scratch\program\AxKit.exe, and in a
  worktree a folder of its own beside it, program-<the worktree's name>); -Live adds
  the live scripts; -Record writes the passes into docs\axKit\workflow-record.json; -Inventory passes check, write,
  rewrite or off (check by default: with off, a run after a menu change would leave the command inventory
  unchecked; a check only reads it, names each row that changed, and says the command that writes them). -Full prints every line of the runs, not only the failures and the totals.
  A script that failed in a folder's run is played once more, alone, after the folder's last script (the runner's
  loop, AxAutomate.Core PlayedAgain): one line more for each, "Again alone, failed again" (the step and line; a fault
  of the script or the program, to find before the push) or "Again alone, passed" (the run or the computer's load:
  play it again by its file), and a last line with the two counts. The verdict stays the first playing's: the exit
  code, the inventory and the record do not change. Once, never more; -NoReplay turns it off. Each script or folder
  named here is a run of its own, so a script named by its file is a run of one and is never played twice. The
  scratch build is made again here when it is missing or older than the newest file under src (a run would otherwise
  record passes for code it had not played). Exit code 0 when every script passed, 1 otherwise, 2 when the runner or
  the scratch build did not build, 3 when every script passed and the command inventory is stale, 4 when every script
  passed and a write or rewrite dropped rows of the command inventory (each named). The script stays ASCII.

.EXAMPLE
  .\tools\run-scripts.ps1 tests\scripts\axTask\26-the-day-an-item-was-made.txt tests\scripts\axMedia
  .\tools\run-scripts.ps1 tests\scripts\axChatCloud\48-stream-live.txt -Live -Record

.ROLE
  Group: window
  For: builder, coordinator
  Example: .\tools\run-scripts.ps1 tests\scripts\axCalc\01-basics.txt
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0, ValueFromRemainingArguments = $true)][string[]]$Scripts,
    [string]$Exe = '',
    [switch]$Live,
    [switch]$Record,
    [ValidateSet('check', 'write', 'rewrite', 'off')][string]$Inventory = 'check',
    [switch]$Full,
    [switch]$NoReplay
)

$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$named = [bool]$Exe
if (-not $Exe) {
    # A worktree has a scratch build of its own, named after it: with one folder for all (until 2026-12-20) a builder's
    # run played whatever another checkout had built there last, and the older-than-the-code test below could not tell.
    $gitFolder = "$(git -C $root rev-parse --git-dir)".Trim()
    $scratchName = if ($gitFolder -match '[\\/]worktrees[\\/]([^\\/]+)$') { 'program-' + ($Matches[1] -replace '[^A-Za-z0-9-]', '-') } else { 'program' }
    $Exe = Join-Path $env:TEMP "axkit-scratch\$scratchName\AxKit.exe"
}
if ($named -and -not (Test-Path -LiteralPath $Exe)) { Write-Host "No AxKit.exe at $Exe."; exit 2 }
# A build older than the code it would check (otherwise a live run with -Record would play an older scratch build,
# and the record would name a commit it had not tested). The scratch build is then built again here, below, once the
# scripts are known to be there (until 2026-12-16 the run ended with the build's command line, a step done by hand
# before most runs); an -Exe named on purpose (an older release, a replay) is only said to be older.
$sourceFiles = @(Get-ChildItem (Join-Path $root 'src') -Recurse -File -Include *.cs, *.csproj, *.json, *.resx | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
$newest = ($sourceFiles | Measure-Object -Property LastWriteTimeUtc -Maximum).Maximum
$buildFirst = -not $named -and (-not (Test-Path -LiteralPath $Exe) -or ($newest -and (Get-Item -LiteralPath $Exe).LastWriteTimeUtc -lt $newest))
if ($named -and $newest -and (Get-Item -LiteralPath $Exe).LastWriteTimeUtc -lt $newest) {
    Write-Host 'Note: the AxKit.exe named is older than the code under src.'
}
# Every script and folder there before anything runs: a guessed name would make the runner end in a stack trace.
$absent = @($Scripts | Where-Object { -not (Test-Path -LiteralPath $_) -and -not (Test-Path -LiteralPath (Join-Path $root $_)) })
if ($absent.Count -gt 0) {
    foreach ($one in $absent) {
        $folder = Split-Path $one -Parent
        $near = if ($folder -and (Test-Path -LiteralPath (Join-Path $root $folder))) { @(Get-ChildItem (Join-Path $root $folder) -Filter ((Split-Path $one -Leaf).Split('-')[0] + '*') | ForEach-Object { $_.Name }) } else { @() }
        Write-Host "No script or folder: $one$(if ($near.Count -gt 0) { ' (beside it: ' + ($near -join ', ') + ')' })"
    }
    exit 2
}

# The scratch build, made again when it is missing or older than the code. A scratch program still running holds its
# files, and the build then fails: said in one line, and nothing is played on the older build.
if ($buildFirst) {
    Write-Host 'Building AxKit into the scratch folder (it was missing or older than the code under src)...'
    & dotnet build (Join-Path $root 'src\AxKit') -c Release -o (Split-Path $Exe -Parent) --nologo -v q 2>&1 | Where-Object { $_ -match ' error ' } | ForEach-Object { "$_" } | & (Join-Path $PSScriptRoot 'redact.ps1')
    $scratchBuilt = $LASTEXITCODE
    & dotnet build-server shutdown | Out-Null
    if ($scratchBuilt -ne 0 -or -not (Test-Path -LiteralPath $Exe)) { Write-Host "The scratch AxKit.exe did not build (a scratch program still running holds its files: end it, then run this again)."; exit 2 }
}

# The runner's own folder, named by the commit and by the newest change among its sources, so that a change made
# since is built and an unchanged runner is not built twice.
$sources = @(Get-ChildItem (Join-Path $root 'tools\AxAutomate'), (Join-Path $root 'src\AxAutomate.Core'), (Join-Path $root 'src\AxKit.Core') -Recurse -File -Include *.cs, *.csproj | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
$stamp = ($sources | Measure-Object -Property LastWriteTimeUtc -Maximum).Maximum.Ticks
$head = "$(git -C $root rev-parse --short HEAD)".Trim()
$runnerFolder = Join-Path $env:TEMP ("axkit-runner\" + $head + '-' + $stamp)
$runner = Join-Path $runnerFolder 'AxAutomate.exe'
if (-not (Test-Path -LiteralPath $runner)) {
    Write-Host 'Building the runner into a folder of its own...'
    & dotnet build (Join-Path $root 'tools\AxAutomate') -c Release -o $runnerFolder --nologo -v q 2>&1 | Where-Object { $_ -match ' error ' } | ForEach-Object { "$_" }
    $built = $LASTEXITCODE
    & dotnet build-server shutdown | Out-Null
    if ($built -ne 0 -or -not (Test-Path -LiteralPath $runner)) { Write-Host 'The runner did not build.'; exit 2 }
}

$results = New-Object System.Collections.Generic.List[string]
$failed = $false
$stale = $false
$dropped = $false
foreach ($script in $Scripts) {
    $arguments = @($script, '--exe', $Exe, '--inventory', $Inventory, '--repository', $root)
    if ($Live) { $arguments += '--live' }
    if ($Record) { $arguments += '--record' }
    if ($NoReplay) { $arguments += '--no-replay' }
    $lines = @(& $runner @arguments 2>&1 | ForEach-Object { "$_" } | & (Join-Path $PSScriptRoot 'redact.ps1'))
    $code = $LASTEXITCODE
    if ($Full) {
        $lines | ForEach-Object { $_ }
    } else {
        $rows = $false
        foreach ($line in $lines) {
            # The stale rows follow the inventory's first line, indented: each is a row that changed; the dropped rows
            # of a write follow their own heading the same way.
            if ($line -match '^The command inventory (is stale|dropped)') { $rows = $true } elseif ($line -notmatch '^  ') { $rows = $false }
            if ($rows -or $line -match '^(FAIL \d+|  FAILED|FAILED:|Again alone|The command inventory|Rows this run)') {
                if ($line.Length -gt 600) { $line.Substring(0, 600) + ' ...' } else { $line }
            }
        }
    }
    if ($code -eq 3) { $stale = $true }
    if ($code -eq 4) { $dropped = $true }
    $total = @($lines | Where-Object { $_ -match '^(PASS|FAILED):' } | Select-Object -Last 1)
    $goals = @($lines | Where-Object { $_ -match '^Goals:' } | Select-Object -Last 1)
    $results.Add("$script : $(if ($total) { $total[0] } else { "exit $code" })$(if ($goals) { '; ' + $goals[0] } else { '' })")
    if ($code -ne 0 -and $code -ne 3 -and $code -ne 4) { $failed = $true }
}

$results | ForEach-Object { $_ }
if ($stale) {
    $again = ($Scripts | ForEach-Object { if ($_ -match '\s') { "'$_'" } else { $_ } }) -join ' '
    Write-Host "The command inventory is stale: the rows above changed. Write them with: .\tools\run-scripts.ps1 $again -Inventory write; then .\tools\workflows.ps1, and commit both with the change."
}
if ($dropped) {
    Write-Host 'The command inventory dropped the rows named above: read each before the file is committed.'
}
if ($failed) { exit 1 }
if ($stale) { exit 3 }
if ($dropped) { exit 4 }
exit 0
