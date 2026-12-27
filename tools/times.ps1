<#
.SYNOPSIS
  Prints the log of times (what ran, how long, whether it passed) as a page with the median of each kind, for
  estimating work; it keeps nothing.

.DESCRIPTION
  The tools that run long write one line each when they end (tools\time-log.ps1): .\test.ps1 (kind test), the window
  passes of tools\window-passes.ps1 -Run (window), the commit step (commit), the push check (push) and
  tools\bring.ps1 (builder: one line for a builder's time, from the making of its worktree to the end of the bring), into
  times.jsonl in the notes folder of the management repository beside this one, never into this repository. This
  script reads that file and prints, for each kind, how many runs, how many passed, and the median seconds of a run
  and of its wait at the locks; under each kind, the same for each what (the projects, classes or apps named), the
  medians of the runs that passed only. A line that does not read is passed over. Plain text, nothing written.

  -Last <n> keeps only the newest n lines of the file (0, the default, all of them). -File names another file (tests
  plant one). The script stays ASCII.

  -Queue prints the page of the waits instead: the runs that carry inFlight (how many test slots and window locks
  others held when the run took its lock; test.ps1 and the window runs write it), grouped by that number (0, 1, 2,
  ...), and for each number and each kind the runs, the median wait and the median length (every run, passed or not),
  then the throughput: the runs counted, ended per hour over the span from the earliest start of a wait to the latest
  end. A line without inFlight (an older line, the commit step's, the push check's) is left out of the rows and counted
  in one line, "without inFlight: n". -Since <ISO time> keeps only the lines that started at or after that time (with
  -Queue or without), the way tools\queue-trial.ps1 prints the lines of one trial.

.EXAMPLE
  .\tools\times.ps1              the page: a median for each kind and each what
  .\tools\times.ps1 -Last 50     only the newest fifty runs
  .\tools\times.ps1 -Queue       the waits and the length by the runs in flight, and the throughput

.ROLE
  Group: measure
  For: coordinator
  Example: .\tools\times.ps1 -Last 50
#>
[CmdletBinding()]
param([int]$Last = 0, [string]$File = '', [switch]$Queue, [string]$Since = '')

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'siblings.ps1')
. (Join-Path $PSScriptRoot 'work-folders.ps1')
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'time-log.ps1')

if (-not $File) {
    if (-not (Test-Path -LiteralPath (Get-BesideFolder 'axkit-management'))) {
        Write-Output 'Times: the management repository is not beside this one: no log to read.'
        exit 0
    }
    $File = Get-TimesFile
}
if (-not (Test-Path -LiteralPath $File)) {
    Write-Output 'Times: no line yet; test.ps1 and window-passes.ps1 -Run write the first.'
    exit 0
}

$sinceAt = $null
if ($Since) {
    $parsed = [DateTimeOffset]::MinValue
    if (-not [DateTimeOffset]::TryParse($Since, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$parsed)) {
        Write-Output "Times: -Since takes an ISO time (2026-12-26T10:00:00+01:00): '$Since' is none."
        exit 1
    }
    $sinceAt = $parsed
}

$runs = @()
foreach ($text in [IO.File]::ReadAllLines($File, [Text.Encoding]::UTF8)) {
    if (-not $text.Trim()) { continue }
    try {
        $one = $text | ConvertFrom-Json
        if ($null -eq $one.kind -or $null -eq $one.seconds) { continue }
        $startedAt = $null
        if ($null -ne $one.started) {
            $startedAt = if ($one.started -is [datetime]) { [DateTimeOffset]$one.started } else { [DateTimeOffset]::Parse("$($one.started)", [Globalization.CultureInfo]::InvariantCulture) }
        }
        if ($null -ne $sinceAt -and ($null -eq $startedAt -or $startedAt -lt $sinceAt)) { continue }
        $inFlight = if ($null -ne $one.inFlight) { [int]$one.inFlight } else { -1 }
        $runs += [pscustomobject]@{ Kind = "$($one.kind)"; What = "$($one.what)"; Seconds = [double]$one.seconds; Waited = [double]$one.waited; Passed = [bool]$one.passed; InFlight = $inFlight; Started = $startedAt }
    } catch { }
}
if ($Last -gt 0 -and $runs.Count -gt $Last) { $runs = @($runs | Select-Object -Last $Last) }
if ($runs.Count -eq 0) { Write-Output 'Times: no line that reads.'; exit 0 }

function Get-Median([double[]]$Values) {
    if ($Values.Count -eq 0) { return 0 }
    $sorted = [double[]]$Values.Clone()
    [Array]::Sort($sorted)
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2 -eq 1) { return $sorted[$middle] }
    return ($sorted[$middle - 1] + $sorted[$middle]) / 2
}

if ($Queue) {
    $counted = @($runs | Where-Object { $_.InFlight -ge 0 })
    $without = $runs.Count - $counted.Count
    Write-Output "# The queue: $($counted.Count) run(s) by the locks others held when each took its own. Medians of every run, passed or not."
    $levels = [int[]]@($counted | ForEach-Object { $_.InFlight } | Select-Object -Unique)
    [Array]::Sort($levels)
    foreach ($level in $levels) {
        $atLevel = @($counted | Where-Object { $_.InFlight -eq $level })
        Write-Output "inFlight ${level}: $($atLevel.Count) run(s)"
        foreach ($kind in @(Sort-Ordinal @($atLevel | ForEach-Object { $_.Kind } | Select-Object -Unique))) {
            $ofKind = @($atLevel | Where-Object { $_.Kind -eq $kind })
            $wait = [long][Math]::Round((Get-Median ([double[]]@($ofKind | ForEach-Object { $_.Waited }))))
            $length = [long][Math]::Round((Get-Median ([double[]]@($ofKind | ForEach-Object { $_.Seconds }))))
            Write-Output "  ${kind}: $($ofKind.Count) run(s), median wait $wait s, median length $length s"
        }
    }
    Write-Output "without inFlight: $without"
    $dated = @($counted | Where-Object { $null -ne $_.Started })
    if ($dated.Count -eq 0) {
        Write-Output 'Throughput: no run to count.'
    } else {
        $first = ($dated | ForEach-Object { $_.Started.AddSeconds(-$_.Waited).UtcTicks } | Measure-Object -Minimum).Minimum
        $end = ($dated | ForEach-Object { $_.Started.AddSeconds($_.Seconds).UtcTicks } | Measure-Object -Maximum).Maximum
        $span = [Math]::Round(($end - $first) / [double][TimeSpan]::TicksPerSecond)
        if ($span -lt 1) {
            Write-Output "Throughput: $($dated.Count) run(s) ended within a second."
        } else {
            $perHour = [Math]::Round($dated.Count * 3600 / $span, 1).ToString('0.0', [Globalization.CultureInfo]::InvariantCulture)
            Write-Output "Throughput: $($dated.Count) run(s) ended in $span s, $perHour per hour."
        }
    }
    exit 0
}

function Get-Row([object[]]$Group) {
    $passed = @($Group | Where-Object { $_.Passed })
    $basis = if ($passed.Count -gt 0) { $passed } else { $Group }
    $seconds = [long][Math]::Round((Get-Median ([double[]]@($basis | ForEach-Object { $_.Seconds }))))
    $waited = [long][Math]::Round((Get-Median ([double[]]@($basis | ForEach-Object { $_.Waited }))))
    return "$($Group.Count) run(s), $($passed.Count) passed, median $seconds s, waited median $waited s"
}

Write-Output "# The log of times: $($runs.Count) run(s). The medians are of the runs that passed."
foreach ($kind in @(Sort-Ordinal @($runs | ForEach-Object { $_.Kind } | Select-Object -Unique))) {
    $ofKind = @($runs | Where-Object { $_.Kind -eq $kind })
    Write-Output "${kind}: $(Get-Row $ofKind)"
    foreach ($what in @(Sort-Ordinal @($ofKind | ForEach-Object { $_.What } | Where-Object { $_ } | Select-Object -Unique))) {
        Write-Output "  ${what}: $(Get-Row @($ofKind | Where-Object { $_.What -eq $what }))"
    }
}
exit 0
