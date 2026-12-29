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
  plant one). A line's other keys (holder, and inFlight in an older line or a window pass's) are not read. The script
  stays ASCII.

.EXAMPLE
  .\tools\times.ps1              the page: a median for each kind and each what
  .\tools\times.ps1 -Last 50     only the newest fifty runs

.ROLE
  Group: measure
  For: coordinator
  Example: .\tools\times.ps1 -Last 50
#>
[CmdletBinding()]
param([int]$Last = 0, [string]$File = '')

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

$runs = @()
foreach ($text in [IO.File]::ReadAllLines($File, [Text.Encoding]::UTF8)) {
    if (-not $text.Trim()) { continue }
    try {
        $one = $text | ConvertFrom-Json
        if ($null -eq $one.kind -or $null -eq $one.seconds) { continue }
        $runs += [pscustomobject]@{ Kind = "$($one.kind)"; What = "$($one.what)"; Seconds = [double]$one.seconds; Waited = [double]$one.waited; Passed = [bool]$one.passed }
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
