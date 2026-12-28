<#
.SYNOPSIS
  The proposals for files a builder may not change (the guard's settings, the hooks, CLAUDE.md, commit.ps1): each one a
  folder, listed, checked for staleness, and applied at the maintainer's word with one replace.ps1 call a file.

.DESCRIPTION
  Why it exists (the review of 2026-12-24 and 2026-12-25): P1 to P7 were written into a report, where nothing held them,
  and died there. A proposal is now a folder, one folder each, under one of two folders of proposals: the management
  folder ..\axkit-management\.process\proposals and the work folder %TEMP%\axkit-work\proposals (a builder's, which
  apply missed until 2026-12-26). Both are read, each proposal is said with the folder it is in, and one name with a
  proposal in both is refused (exit code 2) until one is moved. -Folder reads that folder alone.

    proposal.json   target (the file or files, in words), why, item (the words of the item that holds it, or the reason
                    it has none), test (the test that holds the change), and one of:
                      "pairs": "pairs.json"   a file of replace.ps1's form: an array of objects with file, old, new
                                              and, when wanted, all; the files are paths in the repository
                      "whole": "name.ext"     a file of the folder that is the whole of a new file, put at "target"
                      "files": [ { "file": "name.ext", "target": "path" } ]
                                              several new files, each put at its own target (no "target" above then)
    pairs.json      (or the whole file) as named above.
    applied.json    written by apply: when it was applied. A proposal with it is no longer open.

  -List prints the open proposals, each with its target, its item, its test and its why. A proposal whose folder lacks
  a field or its file is printed as BROKEN, and the exit code is 1. -Stale names each open proposal whose old text the
  repository no longer has (or has more than once without "all"), or whose new file is already there: it was done by
  hand or main moved, and it is rewritten or deleted; exit code 1 when one is named. apply <name> checks every pair
  first and then makes one replace.ps1 -Pairs call for each file, so that the guard asks the maintainer once a file;
  for a whole file it copies it to the target, refusing a target already there. Nothing is written when a pair is not
  found. -Repository is the repository's folder, in place of this one (the tests, on copies).

  Exit code 0 when the work was done, 1 when something was stale, broken or refused, 2 on a usage error or one name
  in both folders. The script stays ASCII.

.EXAMPLE
  .\tools\proposals.ps1 -List
  .\tools\proposals.ps1 -Stale
  .\tools\proposals.ps1 apply p5-guard-timeout

.ROLE
  Group: write
  For: coordinator
  Example: .\tools\proposals.ps1 -List
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)][ValidateSet('', 'apply')][string]$Verb = '',
    [Parameter(Position = 1)][string]$Name = '',
    [switch]$List,
    [switch]$Stale,
    [string]$Folder = '',
    [string]$Repository = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($Repository) { $root = $Repository }
. (Join-Path $PSScriptRoot 'work-folders.ps1')
$places = if ($Folder) { @($Folder) } else {
    @((Join-Path (Split-Path -Parent $root) 'axkit-management\.process\proposals'), (Join-Path (Get-OutputsFolder) 'proposals'))
}

if (-not $Verb -and -not $List -and -not $Stale) {
    Write-Host 'proposals: give -List, -Stale or apply <name>.'
    exit 2
}
if ($Verb -eq 'apply' -and -not $Name) {
    Write-Host 'proposals: apply needs the name of a proposal (-List names them).'
    exit 2
}

# The folders inside one folder of proposals, by their names in the characters' own order.
function Get-Labels([string]$place) {
    if (-not (Test-Path -LiteralPath $place -PathType Container)) { return }
    $labels = [string[]]@(Get-ChildItem -LiteralPath $place -Directory | ForEach-Object { $_.Name })
    if ($labels.Count -gt 1) { [Array]::Sort($labels, [StringComparer]::OrdinalIgnoreCase) }
    return $labels
}

# One proposal read: its fields, the problems with it, and the pairs or the whole file it holds.
function Read-Proposal([string]$place, [string]$label) {
    $dir = Join-Path $place $label
    $found = [pscustomobject]@{ Name = $label; Place = $place; Dir = $dir; Open = $true; Target = ''; Why = ''; Item = ''; Test = ''; Pairs = @(); Files = @(); Problems = @() }
    if (Test-Path -LiteralPath (Join-Path $dir 'applied.json')) { $found.Open = $false }
    $meta = Join-Path $dir 'proposal.json'
    if (-not (Test-Path -LiteralPath $meta)) { $found.Problems += 'no proposal.json'; return $found }
    try { $data = Get-Content -LiteralPath $meta -Raw -Encoding UTF8 | ConvertFrom-Json } catch { $found.Problems += 'proposal.json is not JSON'; return $found }
    $hasPairs = [bool]$data.PSObject.Properties['pairs']
    $hasWhole = [bool]$data.PSObject.Properties['whole']
    $hasFiles = [bool]$data.PSObject.Properties['files']
    # A proposal of several new files names each one's target in "files", and has no target of its own.
    $fields = if ($hasFiles) { @('why', 'item', 'test') } else { @('target', 'why', 'item', 'test') }
    foreach ($field in $fields) {
        if (-not $data.PSObject.Properties[$field] -or -not "$($data.$field)".Trim()) { $found.Problems += "no $field" }
    }
    $found.Target = "$($data.target)"; $found.Why = "$($data.why)"; $found.Item = "$($data.item)"; $found.Test = "$($data.test)"
    if ((@($hasPairs, $hasWhole, $hasFiles) | Where-Object { $_ }).Count -ne 1) { $found.Problems += 'it holds one of "pairs", "whole" or "files"'; return $found }
    if ($hasFiles) {
        foreach ($entry in @($data.files)) {
            $target = "$($entry.target)"
            if (-not $target -or [IO.Path]::IsPathRooted($target) -or $target -match '(^|[\\/])\.\.([\\/]|$)') { $found.Problems += "a file names the target '$target': a path inside the repository is needed"; continue }
            $source = Join-Path $dir "$($entry.file)"
            if (-not (Test-Path -LiteralPath $source)) { $found.Problems += "the file $($entry.file) is not there"; continue }
            $found.Files += [pscustomobject]@{ Source = $source; Target = $target }
        }
        if (-not $found.Target) { $found.Target = (@($found.Files | ForEach-Object { $_.Target }) -join ', ') }
    } elseif ($hasPairs) {
        $path = Join-Path $dir "$($data.pairs)"
        if (-not (Test-Path -LiteralPath $path)) { $found.Problems += "the pairs file $($data.pairs) is not there"; return $found }
        # Assigned first: Windows PowerShell 5.1 gives a JSON array to the pipe as one object.
        $parsed = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
        foreach ($pair in @($parsed)) {
            $file = "$($pair.file)"
            if (-not $file -or [IO.Path]::IsPathRooted($file) -or $file -match '(^|[\\/])\.\.([\\/]|$)') { $found.Problems += "a pair names '$file': a path inside the repository is needed"; continue }
            $found.Pairs += [pscustomobject]@{ file = $file; old = "$($pair.old)"; new = "$($pair.new)"; all = [bool]$pair.all }
        }
        if ($found.Pairs.Count -eq 0) { $found.Problems += 'the pairs file holds no pair' }
    } else {
        $source = Join-Path $dir "$($data.whole)"
        if (-not (Test-Path -LiteralPath $source)) { $found.Problems += "the file $($data.whole) is not there" }
        if ([IO.Path]::IsPathRooted($found.Target) -or $found.Target -match '(^|[\\/])\.\.([\\/]|$)') { $found.Problems += 'the target of a whole file is one path inside the repository' }
        $found.Files += [pscustomobject]@{ Source = $source; Target = $found.Target }
    }
    return $found
}

# What no longer holds of a proposal: one line for each pair whose old text is not found once, or for a target there.
function Get-Stale($one) {
    $lines = @()
    if ($one.Files.Count -gt 0) {
        foreach ($entry in $one.Files) {
            if (Test-Path -LiteralPath (Join-Path $root $entry.Target)) { $lines += "$($entry.Target) is there already" }
        }
        return $lines
    }
    $texts = @{}
    foreach ($pair in $one.Pairs) {
        $full = Join-Path $root $pair.file
        if (-not (Test-Path -LiteralPath $full)) { $lines += "$($pair.file) is not there"; continue }
        if (-not $texts.ContainsKey($full)) { $texts[$full] = [IO.File]::ReadAllText($full) }
        $text = $texts[$full]
        $nl = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
        $oldText = ($pair.old -replace "`r?`n", "`n") -replace "`n", $nl
        $count = 0; $at = 0
        while ($oldText.Length -gt 0 -and ($at = $text.IndexOf($oldText, $at, [StringComparison]::Ordinal)) -ge 0) { $count++; $at += $oldText.Length }
        $short = $pair.old.Split("`n")[0]
        if ($short.Length -gt 60) { $short = $short.Substring(0, 60) + '...' }
        if ($count -eq 0) { $lines += "$($pair.file): old text not found: $short" }
        elseif ($count -gt 1 -and -not $pair.all) { $lines += "$($pair.file): old text found $count times: $short" }
    }
    return $lines
}

# A folder without proposal.json is not a proposal of this form (the skills, the agents and the hooks are put in
# folders of their own kinds, to be read by the maintainer as files): it is named, never judged.
$others = @()
$all = @()
foreach ($place in $places) {
    $plain = @()
    foreach ($label in @(Get-Labels $place)) {
        if (Test-Path -LiteralPath (Join-Path (Join-Path $place $label) 'proposal.json')) { $all += Read-Proposal $place $label }
        else { $plain += $label }
    }
    if ($plain.Count -gt 0) { $others += [pscustomobject]@{ Place = $place; Labels = $plain } }
}

# One name in both folders: which one is meant cannot be told, so nothing is listed or applied.
$twice = @($all | Group-Object -Property Name | Where-Object { $_.Count -gt 1 })
if ($twice.Count -gt 0) {
    foreach ($group in $twice) {
        Write-Host "proposals: refused, two proposals are named $($group.Name): in $(@($group.Group | ForEach-Object { $_.Place }) -join ' and in '). Move or rename one."
    }
    exit 2
}
$open = @($all | Where-Object { $_.Open })

if ($List) {
    Write-Host "proposals: $($open.Count) open in $($places -join ' and ')."
    foreach ($other in $others) { Write-Host "  Also waiting, not in this form (no proposal.json): $($other.Labels -join ', ') (in $($other.Place))." }
    $broken = 0
    foreach ($one in $open) {
        if ($one.Problems.Count -gt 0) {
            $broken++
            Write-Host "  $($one.Name)  BROKEN: $($one.Problems -join '; ')"
            Write-Host "      in $($one.Place)"
            continue
        }
        Write-Host "  $($one.Name)  target: $($one.Target)  item: $($one.Item)  test: $($one.Test)"
        Write-Host "      in $($one.Place)"
        Write-Host "      $($one.Why)"
    }
    if ($broken -gt 0) { exit 1 }
    exit 0
}

if ($Stale) {
    $staleCount = 0
    foreach ($one in $open) {
        if ($one.Problems.Count -gt 0) { Write-Host "  $($one.Name)  BROKEN: $($one.Problems -join '; ')"; Write-Host "      in $($one.Place)"; $staleCount++; continue }
        $lines = @(Get-Stale $one)
        if ($lines.Count -gt 0) {
            $staleCount++
            Write-Host "  $($one.Name)  stale:"
            Write-Host "      in $($one.Place)"
            foreach ($line in $lines) { Write-Host "      $line" }
        }
    }
    Write-Host "proposals: $staleCount of $($open.Count) open stale or broken."
    if ($staleCount -gt 0) { exit 1 }
    exit 0
}

# apply <name>
$one = @($all | Where-Object { $_.Name -eq $Name })
if ($one.Count -eq 0) { Write-Host "proposals: no proposal named '$Name' in $($places -join ' or ')."; exit 1 }
$one = $one[0]
Write-Host "proposals: $($one.Name) is in $($one.Place)."
if (-not $one.Open) { Write-Host "proposals: $Name was applied already."; exit 1 }
if ($one.Problems.Count -gt 0) { Write-Host "proposals: $Name is broken: $($one.Problems -join '; ')"; exit 1 }
$lines = @(Get-Stale $one)
if ($lines.Count -gt 0) {
    Write-Host "proposals: $Name is stale, nothing written:"
    foreach ($line in $lines) { Write-Host "  $line" }
    exit 1
}

if ($one.Files.Count -gt 0) {
    foreach ($entry in $one.Files) {
        $full = Join-Path $root $entry.Target
        $parent = Split-Path -Parent $full
        if (-not (Test-Path -LiteralPath $parent)) { New-Item -ItemType Directory -Path $parent | Out-Null }
        Copy-Item -LiteralPath $entry.Source -Destination $full
        Write-Host "proposals: $Name put the new file $($entry.Target)."
    }
} else {
    $replace = Join-Path $root 'tools\replace.ps1'
    if (-not (Test-Path -LiteralPath $replace)) { Write-Host "proposals: no tools\replace.ps1 in $root."; exit 1 }
    # One replace.ps1 call for each file, in the order the pairs first name them.
    $files = @($one.Pairs | ForEach-Object { $_.file } | Select-Object -Unique)
    foreach ($file in $files) {
        $mine = @($one.Pairs | Where-Object { $_.file -eq $file } | ForEach-Object { [ordered]@{ file = $_.file; old = $_.old; new = $_.new; all = $_.all } })
        $scratch = Join-Path ([IO.Path]::GetTempPath()) ("proposals-pairs-" + [Guid]::NewGuid().ToString('N') + '.json')
        [IO.File]::WriteAllText($scratch, (ConvertTo-Json -InputObject $mine -Depth 4), (New-Object Text.UTF8Encoding($false)))
        try {
            $said = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $replace -Pairs $scratch
            $code = $LASTEXITCODE
        } finally { Remove-Item -LiteralPath $scratch -ErrorAction SilentlyContinue }
        foreach ($line in @($said)) { Write-Host "  $line" }
        if ($code -ne 0) { Write-Host "proposals: replace.ps1 refused $file, the proposal $Name is not marked applied."; exit 1 }
    }
    Write-Host "proposals: $Name applied to $($files.Count) file(s)."
}
$mark = [ordered]@{ applied = (Get-Date -Format 'yyyy-MM-dd'); name = $Name }
[IO.File]::WriteAllText((Join-Path $one.Dir 'applied.json'), (ConvertTo-Json -InputObject $mark), (New-Object Text.UTF8Encoding($false)))
exit 0
