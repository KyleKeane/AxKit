<#
.SYNOPSIS
  A trial of the slots: n stand-in builders start at once, each one small test class run through test.ps1 (and, with
  -Window, one window script beside them), and the queue page of that trial alone is printed.

.DESCRIPTION
  The number of builders at once is raised only by measurement (the ecosystem sprint, step 2). Each test run and each
  window run writes into the log of times (tools\time-log.ps1) its wait at the locks, its length, its holder and how
  many locks others held when it took its own (inFlight); this script makes a known crowd and reads the result.

  -Builders <n> (1 to 10): n separate processes, each one running .\test.ps1 AxKit -Class <class>, started at the
  same moment. -Class names the small test class they run (PathNameTests by default, which takes seconds; the same
  word rules as test.ps1's -Class). -Window <script file> (optional) starts one run of that window script with
  tools\run-scripts.ps1 beside them, on the hidden desktop as always, never on the maintainer's. The script notes its
  start time, waits for every process (at most 60 minutes), says how each ended in one line, and prints
  tools\times.ps1 -Queue -Since <that time>: the runs, the median wait and the median length by inFlight, and the
  throughput. Nothing in the repository is changed; the outputs of the stand-ins are kept in
  %TEMP%\axkit-work\queue-trial-<time>\ and their last lines are the ones said.

  -Roots <folders> (optional): the folders (the checkout and its worktrees) the stand-ins run from, one after the
  other round and round; by default every stand-in runs from this folder. Two test runs of one folder never go on at
  once (they would build into the same bin and obj, and test.ps1 holds that with a lock of that folder), so a trial of
  the slots proper gives the folders of builders' worktrees, one a builder: in one folder the stand-ins take turns at
  that lock, and the queue page then shows a wait that is not the slots'.

  The trials with 4 and 6 builders are for the coordinator, when the computer is quiet: each takes the slots and the
  processors for as long as its runs last. The script stays ASCII.

.EXAMPLE
  .\tools\queue-trial.ps1 -Builders 2
  .\tools\queue-trial.ps1 -Builders 4 -Window tests\scripts\axCalc\01-basics.txt -Roots C:\work\one, C:\work\two

.ROLE
  Group: measure
  For: coordinator
  Example: .\tools\queue-trial.ps1 -Builders 2
#>
[CmdletBinding()]
param(
    [int]$Builders = 0,
    [string]$Class = 'PathNameTests',
    [string]$Window = '',
    [string[]]$Roots = @()
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

if ($Builders -lt 1 -or $Builders -gt 10) {
    Write-Output "Queue trial: -Builders takes 1 to 10: '$Builders' is none."
    exit 1
}
if ($Class -notmatch '^\w+$') {
    Write-Output "Queue trial: -Class takes one word of a test class's name (letters and digits): '$Class' is none."
    exit 1
}
if ($Window) {
    $windowPath = if ([IO.Path]::IsPathRooted($Window)) { $Window } else { Join-Path $root $Window }
    if (-not (Test-Path -LiteralPath $windowPath -PathType Leaf)) {
        Write-Output "Queue trial: -Window names no script file: $Window"
        exit 1
    }
}
$Roots = @($Roots | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
if ($Roots.Count -eq 0) { $Roots = @($root) }
foreach ($folder in $Roots) {
    if (-not (Test-Path -LiteralPath (Join-Path $folder 'test.ps1'))) {
        Write-Output "Queue trial: -Roots names a folder without test.ps1: $(Split-Path -Leaf $folder)"
        exit 1
    }
}

$since = (Get-Date).ToString('yyyy-MM-ddTHH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture)
$stamp = (Get-Date).ToString('yyyyMMdd-HHmmss', [Globalization.CultureInfo]::InvariantCulture)
$out = Join-Path $env:TEMP "axkit-work\queue-trial-$stamp"
[void][IO.Directory]::CreateDirectory($out)

$powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$started = @()
for ($i = 1; $i -le $Builders; $i++) {
    $from = $Roots[($i - 1) % $Roots.Count]
    $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $from 'test.ps1'), 'AxKit', '-Class', $Class)
    # A stand-in builder: a process of its own, as a builder's test run is.
    $process = Start-Process -FilePath $powershell -ArgumentList $arguments -WorkingDirectory $from -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $out "builder-$i.txt") -RedirectStandardError (Join-Path $out "builder-$i.err.txt")
    # Reading the handle keeps the exit code readable after the process ends (a quirk of Start-Process -PassThru).
    $null = $process.Handle
    $started += [pscustomobject]@{ Name = "builder $i (test.ps1 AxKit -Class $Class, from $(Split-Path -Leaf $from))"; Process = $process; Output = (Join-Path $out "builder-$i.txt") }
}
if ($Window) {
    $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $root 'tools\run-scripts.ps1'), $Window)
    # One window run beside them; run-scripts.ps1 plays on the hidden desktop.
    $process = Start-Process -FilePath $powershell -ArgumentList $arguments -WorkingDirectory $root -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $out 'window.txt') -RedirectStandardError (Join-Path $out 'window.err.txt')
    $null = $process.Handle
    $started += [pscustomobject]@{ Name = "window run (run-scripts.ps1 $(Split-Path -Leaf $Window))"; Process = $process; Output = (Join-Path $out 'window.txt') }
}

Write-Output "Queue trial: $Builders stand-in builder(s)$(if ($Window) { ' and one window run' }) started at $since; waiting for all."
$deadline = (Get-Date).AddMinutes(60)
foreach ($one in $started) {
    $left = [int][Math]::Max(1, ($deadline - (Get-Date)).TotalSeconds)
    [void]$one.Process.WaitForExit($left * 1000)
    if (-not $one.Process.HasExited) {
        Write-Output "$($one.Name): not ended within 60 minutes (process $($one.Process.Id) left running)."
        continue
    }
    $lastLine = @(Get-Content -LiteralPath $one.Output -ErrorAction SilentlyContinue | Where-Object { $_ -and $_.Trim() } | Select-Object -Last 1)
    Write-Output "$($one.Name): exit $($one.Process.ExitCode); $(if ($lastLine.Count -gt 0) { $lastLine[0] } else { 'no output' })"
}

& (Join-Path $PSScriptRoot 'times.ps1') -Queue -Since $since
exit 0
