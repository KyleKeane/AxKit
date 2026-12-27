<#
.SYNOPSIS
  Lists the files this worktree changed since its unit's base, one line each with its state and its lines, or gives
  one file's diff against the same base.

.DESCRIPTION
  A contributor without a shell has no git status or git diff; this is its way to see its own changes before it hands
  back. Run from a worktree (or the main checkout, which is not refused: the coordinator may read its own changes).

  .\tools\changes.ps1 [-Unit <unit file>] [-Repository <folder>]
      One line per file changed since the base, committed or not, the untracked ones included, sorted by path:
      "<state> +<added> -<taken> <path>", the state being added, changed, deleted or renamed (a renamed file's path is
      "old -> new"). A file git takes for binary has "+- -" in place of its counts. With no change it says so.
  .\tools\changes.ps1 -Diff <file> [-Unit <unit file>] [-Repository <folder>]
      The diff of that one file (a path from the repository's top) against the same base; an untracked file is shown
      whole as an addition. A file with no change says so.

  The base is the base of the unit file when -Unit names one that reads and its base is a commit here (hand-back.ps1
  reads it the same way), else the common base of HEAD with origin/main, else with main, else HEAD. It reads only: no
  file, no index and no ref changes (git is asked not to take its optional locks). Exit code 0, or 2 on a usage error.
  The script stays ASCII.

.EXAMPLE
  .\tools\changes.ps1
  .\tools\changes.ps1 -Diff docs\axKit\commands.md

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\changes.ps1
#>
[CmdletBinding()]
param(
    [string]$Diff = '',
    [string]$Unit = '',
    [string]$Repository = ''
)

$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot 'ordinal.ps1')
$root = if ($Repository.Trim()) { [IO.Path]::GetFullPath($Repository) } else { Split-Path -Parent $PSScriptRoot }
# A read must not refresh the index, so that nothing of the repository changes under it.
$env:GIT_OPTIONAL_LOCKS = '0'

function Get-GitLines([string[]]$Arguments) {
    # Outside call, program, git: a read of the worktree's changes, writing nothing.
    return @(& git -C $root -c core.quotepath=false @Arguments 2>$null | ForEach-Object { [string]$_ })
}

$head = ([string](@(Get-GitLines @('rev-parse', 'HEAD')) | Select-Object -First 1)).Trim()
if (-not $head) { Write-Host "$root is not a git repository with a commit."; exit 2 }

# The base: the unit file's, when it is a commit here; else the common base with origin/main, else with main.
$base = ''
if ($Unit.Trim() -and (Test-Path -LiteralPath $Unit -PathType Leaf)) {
    $candidate = ''
    try { $candidate = "$(([IO.File]::ReadAllText($Unit, [Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop).base)".Trim() } catch { $candidate = '' }
    if ($candidate) {
        # Outside call, program, git: whether the unit's base is a commit here.
        & git -C $root cat-file -e "$candidate^{commit}" 2>$null
        if ($LASTEXITCODE -eq 0) { $base = $candidate }
    }
}
if (-not $base) { $base = ([string](@(Get-GitLines @('merge-base', 'HEAD', 'origin/main')) | Select-Object -First 1)).Trim() }
if (-not $base) { $base = ([string](@(Get-GitLines @('merge-base', 'HEAD', 'main')) | Select-Object -First 1)).Trim() }
if (-not $base) { $base = $head }

$untracked = @(Get-GitLines @('ls-files', '--others', '--exclude-standard') | ForEach-Object { $_.Trim() } | Where-Object { $_ })

if ($Diff.Trim()) {
    $path = $Diff.Trim().Replace('\', '/')
    if ($path.StartsWith('/') -or $path -match '^[A-Za-z]:' -or ($path -split '/') -contains '..') {
        Write-Host "Give the file as a path from the repository's top, not '$Diff'."
        exit 2
    }
    if ($untracked -contains $path) {
        $file = Join-Path $root ($path -replace '/', '\')
        # Outside call, program, git: an untracked file shown whole as an addition.
        $lines = @(& git -C $root -c core.quotepath=false diff --no-index --no-color -- NUL $file 2>$null | ForEach-Object { [string]$_ })
    } else {
        $lines = @(Get-GitLines @('diff', '--no-color', '--no-ext-diff', $base, '--', $path))
    }
    if ($lines.Count -eq 0) { Write-Host "$path has no change since the base." } else { $lines }
    exit 0
}

# State and lines of each tracked change: name-status and numstat, both with -z and renames found.
$states = @{}
$order = New-Object System.Collections.ArrayList
$status = (@(Get-GitLines @('diff', '--name-status', '-z', '-M', $base)) -join "`n")
$parts = @($status -split "`0")
$i = 0
while ($i -lt $parts.Count) {
    $code = $parts[$i].Trim("`n")
    if (-not $code) { $i++; continue }
    if ($code.StartsWith('R') -or $code.StartsWith('C')) {
        $old = $parts[$i + 1]; $new = $parts[$i + 2]; $i += 3
        $states[$new] = [pscustomobject]@{ State = 'renamed'; Label = "$old -> $new"; Added = '0'; Taken = '0' }
        [void]$order.Add($new)
    } else {
        $name = $parts[$i + 1]; $i += 2
        $word = switch ($code[0]) { 'A' { 'added' } 'D' { 'deleted' } default { 'changed' } }
        $states[$name] = [pscustomobject]@{ State = $word; Label = $name; Added = '0'; Taken = '0' }
        [void]$order.Add($name)
    }
}
$numstat = (@(Get-GitLines @('diff', '--numstat', '-z', '-M', $base)) -join "`n")
$parts = @($numstat -split "`0")
$i = 0
while ($i -lt $parts.Count) {
    $entry = $parts[$i].Trim("`n")
    if (-not $entry) { $i++; continue }
    $fields = $entry -split "`t", 3
    if ($fields.Count -lt 3) { $i++; continue }
    if ($fields[2] -eq '') { $name = $parts[$i + 2]; $i += 3 } else { $name = $fields[2]; $i++ }
    if ($states.ContainsKey($name)) { $states[$name].Added = $fields[0]; $states[$name].Taken = $fields[1] }
}
foreach ($name in $untracked) {
    if ($states.ContainsKey($name)) { continue }
    $file = Join-Path $root ($name -replace '/', '\')
    $added = '0'
    try {
        $bytes = [IO.File]::ReadAllBytes($file)
        if ($bytes -contains 0) { $added = '-' }
        else {
            $text = [Text.Encoding]::UTF8.GetString($bytes)
            $count = ([regex]::Matches($text, "`n")).Count
            if ($text.Length -gt 0 -and -not $text.EndsWith("`n")) { $count++ }
            $added = "$count"
        }
    } catch { $added = '0' }
    $states[$name] = [pscustomobject]@{ State = 'added'; Label = $name; Added = $added; Taken = if ($added -eq '-') { '-' } else { '0' } }
    [void]$order.Add($name)
}

if ($order.Count -eq 0) { Write-Host 'No file is changed since the base.'; exit 0 }
foreach ($name in @(Sort-Ordinal @($order | Select-Object -Unique))) {
    $one = $states[$name]
    Write-Host ("{0} +{1} -{2} {3}" -f $one.State, $one.Added, $one.Taken, $one.Label)
}
exit 0
