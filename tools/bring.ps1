<#
.SYNOPSIS
  A builder's work brought from its worktree to this checkout, staged and not committed, with every file the guard
  keeps for the maintainer or refuses to a subagent left out and named.

.DESCRIPTION
  The coordinator gives work to builders, each in a worktree under .claude\worktrees\<name>. When a builder is done,
  the coordinator commits its work in the worktree and brings it here with git cherry-pick -n, by hand each time.
  The guard (tools\hooks\claude-guard.json) keeps some files for the maintainer (an ask: the hooks, the workflows,
  the commit and push tools, the guard's own test) and refuses some to a subagent (a deny: the changelog, the root
  CLAUDE.md), but its paths are written from {repo}, the main checkout, so a builder's edit of the same file inside
  its worktree was seen by nobody, and the cherry-pick would have carried it here (a builder edited two files under
  .github so, on 2026-12-18). This script makes the step a standing tool and closes that way in. Since that day the
  guard also judges a file under .claude\worktrees as the repository's own; this script stays the second lock, for
  what a command built at run time changed in a worktree, which the guard cannot read.

  <worktree> is the folder's name under .claude\worktrees of this checkout, or a full path; it must be one of the
  worktrees git names, and not this checkout. The checkout must be clean (exit 2 otherwise; -Look does not need it).
  The kept paths are read from the checkout's own tools\hooks\claude-guard.json at each run, never from a list in
  this script: every row that has paths, whose tools hold Edit and whose who is everyone or subagent, with its
  {repo}/ paths and its **/ paths. An ask row, or a deny row for everyone, makes its paths the maintainer's; a deny
  row for a subagent makes them the coordinator's own. If the table cannot be read, nothing is brought (exit 2).

  A commit of the worktree that holds a kept file is not brought at all (exit 1, each file named with its row): the
  coordinator settles that by hand. What the worktree has not committed is committed there, without the kept files
  (the item line is -Item, or none), and then git cherry-pick -n stages every commit since the common base here,
  uncommitted. The kept files the worktree changed stay as they are there and are named, each with its row.
  -Look prints the same page as it would be and changes nothing, in the checkout or in the worktree.

  Exit 0 when the work is brought (or nothing was to be), 1 when a commit holds a kept file or git refused, 2 on a
  usage error.

.EXAMPLE
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Look
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Item 'the page of what a change touches'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)][string]$Worktree,
    [string]$Item = '',
    [switch]$Look
)

# From the first git call on, a line git writes as an error must not end the script (Windows PowerShell 5.1 turns
# it into a terminating error under Stop); every exit code is read instead.
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')

# A path as git and the folder list write it, for comparing: forward slashes, no end slash, case aside.
function Format-FolderPath([string]$text) {
    return ($text -replace '\\', '/').TrimEnd('/').ToLowerInvariant()
}

# One pattern of the guard's table as a regular expression: **/ at the start or after a slash is any number of
# folders (none included), ** elsewhere any characters, * any characters but a slash, every other character itself.
function ConvertTo-PathRegex([string]$pattern) {
    $text = New-Object Text.StringBuilder
    $at = 0
    while ($at -lt $pattern.Length) {
        $rest = $pattern.Substring($at)
        $startsFolder = ($at -eq 0) -or ($pattern[$at - 1] -eq '/')
        if ($startsFolder -and $rest.StartsWith('**/')) { [void]$text.Append('(?:.*/)?'); $at += 3 }
        elseif ($rest.StartsWith('**')) { [void]$text.Append('.*'); $at += 2 }
        elseif ($pattern[$at] -eq '*') { [void]$text.Append('[^/]*'); $at++ }
        else { [void]$text.Append([regex]::Escape([string]$pattern[$at])); $at++ }
    }
    return '^' + $text.ToString() + '$'
}

# The first entry of the list that keeps the path (a path with forward slashes, relative to the repository), or
# $null. Pure: nothing is read from disk.
function Test-KeptPath([string]$path, $entries) {
    foreach ($entry in @($entries)) {
        if ([regex]::IsMatch($path, $entry.Regex, [Text.RegularExpressions.RegexOptions]::IgnoreCase)) { return $entry }
    }
    return $null
}

# The entries of the guard's table: for each, Row (the id), Kind (whose it is), Regex.
function Read-KeptEntries([string]$file) {
    $found = New-Object System.Collections.ArrayList
    $table = [IO.File]::ReadAllText($file, [Text.Encoding]::UTF8) | ConvertFrom-Json
    $withPaths = 0
    foreach ($row in @($table.rows)) {
        if (-not $row.PSObject.Properties['paths']) { continue }
        $withPaths++
        if (@($row.tools) -notcontains 'Edit') { continue }
        if ($row.who -ne 'everyone' -and $row.who -ne 'subagent') { continue }
        $kind = ''
        if ($row.decision -eq 'ask') { $kind = "the maintainer's" }
        elseif ($row.decision -eq 'deny' -and $row.who -eq 'everyone') { $kind = "the maintainer's" }
        elseif ($row.decision -eq 'deny' -and $row.who -eq 'subagent') { $kind = "the coordinator's own" }
        if (-not $kind) { continue }
        foreach ($pattern in @($row.paths)) {
            $relative = ''
            if ($pattern.StartsWith('{repo}/')) { $relative = $pattern.Substring(7) }
            elseif ($pattern.StartsWith('**/')) { $relative = $pattern }
            else { continue }
            [void]$found.Add([pscustomobject]@{ Row = [string]$row.id; Kind = $kind; Regex = (ConvertTo-PathRegex $relative) })
        }
    }
    if ($withPaths -eq 0) { throw 'no row with paths' }
    return $found.ToArray()
}

# The paths a worktree changed and has not committed, from git status; of a rename both names.
function Get-UncommittedPaths([string]$folder) {
    $paths = New-Object System.Collections.ArrayList
    $lines = @(& git -C $folder -c core.quotepath=false status --porcelain --untracked-files=all)
    foreach ($line in $lines) {
        $text = [string]$line
        if ($text.Length -lt 4) { continue }
        foreach ($name in ($text.Substring(3) -split ' -> ', 2)) {
            $clean = $name.Trim()
            if ($clean.Length -ge 2 -and $clean.StartsWith('"') -and $clean.EndsWith('"')) { $clean = $clean.Substring(1, $clean.Length - 2) }
            if ($clean -and -not $paths.Contains($clean)) { [void]$paths.Add($clean) }
        }
    }
    return $paths.ToArray()
}

function Stop-Bring([string]$sentence, [int]$code) {
    Write-Host $sentence
    exit $code
}

# --- The worktree named must be one of git's, and not this checkout.
$checkoutTop = ''
$line = @(& git -C $root rev-parse --show-toplevel)
if ($LASTEXITCODE -ne 0 -or $line.Count -eq 0) { Stop-Bring 'Nothing brought: this folder is no git repository.' 2 }
$checkoutTop = Format-FolderPath ([string]$line[0])

$candidate = $Worktree
if ($Worktree -notmatch '[\\/]') { $candidate = Join-Path (Join-Path $root '.claude\worktrees') $Worktree }
if (-not (Test-Path -LiteralPath $candidate -PathType Container)) { Stop-Bring "Nothing brought: $Worktree is no worktree of this checkout." 2 }
$line = @(& git -C $candidate rev-parse --show-toplevel)
if ($LASTEXITCODE -ne 0 -or $line.Count -eq 0) { Stop-Bring "Nothing brought: $Worktree is no worktree of this checkout." 2 }
$wt = [string]$line[0]
$listed = @(@(& git -C $root worktree list --porcelain) | Where-Object { ([string]$_).StartsWith('worktree ') } | ForEach-Object { Format-FolderPath (([string]$_).Substring(9)) })
$wtKey = Format-FolderPath $wt
if ($wtKey -eq $checkoutTop -or $listed -notcontains $wtKey) { Stop-Bring "Nothing brought: $Worktree is no worktree of this checkout." 2 }
$name = Split-Path -Leaf $wt

# --- The table of the guard, before anything else: the tool never runs without it.
$entries = @()
try { $entries = @(Read-KeptEntries (Join-Path $root 'tools\hooks\claude-guard.json')) }
catch { Stop-Bring "Nothing brought: the guard's table tools\hooks\claude-guard.json cannot be read or holds no row with paths ($($_.Exception.Message))." 2 }
if ($entries.Count -eq 0) { Stop-Bring "Nothing brought: the guard's table tools\hooks\claude-guard.json names no kept path." 2 }

# --- 1. The checkout is clean.
if (-not $Look) {
    $own = @(& git -C $root status --porcelain)
    if ($own.Count -gt 0) { Stop-Bring "Nothing brought: this checkout holds $($own.Count) change(s) of its own. Commit them first." 2 }
    # A bring that ended in conflicts, settled by hand and committed with commit.ps1, leaves git's note of a
    # cherry-pick in progress behind, and the next cherry-pick refuses (2026-12-20). The checkout is clean here, so
    # the note holds nothing: it is let go, which changes no file.
    $gitFolder = [string](@(& git -C $root rev-parse --absolute-git-dir))[0]
    if ($gitFolder -and ((Test-Path -LiteralPath (Join-Path $gitFolder 'CHERRY_PICK_HEAD')) -or (Test-Path -LiteralPath (Join-Path $gitFolder 'sequencer')))) {
        & git -C $root cherry-pick --quit
        Write-Host 'A cherry-pick settled earlier had left its note in git; let go (the checkout is clean).'
    }
}

# --- 2. The base.
$checkoutHead = [string](@(& git -C $root rev-parse HEAD))[0]
$wtHead = [string](@(& git -C $wt rev-parse HEAD))[0]
$base = [string](@(& git -C $root merge-base $checkoutHead $wtHead))[0]
if ($LASTEXITCODE -ne 0 -or -not $base) { Stop-Bring "Nothing brought: $name has no common base with this checkout." 2 }

# --- 3. What the worktree changed: committed, and not committed.
$committed = @(& git -C $wt -c core.quotepath=false diff --name-only $base HEAD | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
$uncommitted = @(Get-UncommittedPaths $wt)

# --- 5. A commit of the worktree that holds a kept file brings nothing.
$heldInCommit = @()
foreach ($path in $committed) {
    $hit = Test-KeptPath $path $entries
    if ($hit) { $heldInCommit += "A commit of the worktree holds a kept file: $path ($($hit.Row))" }
}
if ($heldInCommit.Count -gt 0) {
    foreach ($text in @(Sort-Ordinal $heldInCommit)) { Write-Host $text }
    Write-Host 'Nothing brought.'
    exit 1
}

$keptChanged = @()
$others = @()
foreach ($path in @(Sort-Ordinal $uncommitted)) {
    $hit = Test-KeptPath $path $entries
    if ($hit) { $keptChanged += [pscustomobject]@{ Path = $path; Row = $hit.Row; Kind = $hit.Kind } }
    else { $others += $path }
}

# The page of the end, in two forms: what was done, and what would be.
function Write-LeftOut([string]$folder) {
    foreach ($kept in $keptChanged) { Write-Host ("Left out, $($kept.Kind) ($($kept.Row)): $($kept.Path)") }
    if ($keptChanged.Count -gt 0) {
        Write-Host ("Read each with: git -C $folder diff -- <path>. The maintainer's wait for his yes (an ask on the item); the coordinator's own are made again by hand here.")
    }
    Write-Host 'Next: .\tools\touches.ps1 -Changed, then .\tools\commit.ps1 -All -Pages -Test <apps>.'
}

# --- 6. -Look: the page as it would be, nothing written.
if ($Look) {
    $all = @(@($committed | Where-Object { -not (Test-KeptPath $_ $entries) }) + $others | Select-Object -Unique)
    if ($all.Count -gt 0) { Write-Host "From $name, $($all.Count) path(s) would be brought, staged and not committed here." }
    else { Write-Host "Nothing would be brought from $name." }
    Write-LeftOut $wt
    exit 0
}

# --- 7. What is not committed in the worktree, kept files aside, is committed there.
if ($others.Count -gt 0) {
    $itemLine = "Item: none, a builder's work on its way to the checkout"
    if ($Item.Trim()) { $itemLine = 'Item: ' + $Item.Trim() }
    $text = "axKit: a builder's work as it stood ($name)`n`n$itemLine`n"
    $file = Join-Path ([IO.Path]::GetTempPath()) ('axkit-bring-' + [Guid]::NewGuid().ToString('N') + '.txt')
    [IO.File]::WriteAllText($file, $text, (New-Object Text.UTF8Encoding($false)))
    try {
        $addArguments = @('.')
        $keepOut = @()
        foreach ($kept in $keptChanged) {
            $addArguments += ":(exclude,literal)$($kept.Path)"
            $keepOut += ":(literal)$($kept.Path)"
        }
        & git -C $wt -c core.safecrlf=false add -- @addArguments
        if ($LASTEXITCODE -ne 0) { Stop-Bring "Nothing brought: git add in $name ended with exit code $LASTEXITCODE." 1 }
        # A kept file the builder had staged itself must not go in with the rest.
        if ($keepOut.Count -gt 0) { & git -C $wt reset -q HEAD -- @keepOut }
        & git -C $wt diff --cached --quiet
        if ($LASTEXITCODE -ne 0) {
            $said = @(& git -C $wt -c core.safecrlf=false commit -q -F $file 2>&1 | ForEach-Object { "$_" })
            $code = $LASTEXITCODE
            if ($code -ne 0) {
                foreach ($said_line in $said) { Write-Host $said_line }
                Stop-Bring "Nothing brought: git commit in $name ended with exit code $code." 1
            }
        }
    }
    finally {
        Remove-Item -LiteralPath $file -ErrorAction SilentlyContinue
    }
    $wtHead = [string](@(& git -C $wt rev-parse HEAD))[0]
}

# --- 8. The commits since the base, staged here and not committed.
$count = 0
$brought = 0
$range = @(& git -C $wt rev-list --count "$base..$wtHead")
if ($range.Count -gt 0) { $count = [int]$range[0] }
if ($count -gt 0) {
    $said = @(& git -C $root cherry-pick -n "$base..$wtHead" 2>&1 | ForEach-Object { "$_" })
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        foreach ($said_line in ($said | Select-Object -Last 8)) { Write-Host $said_line }
        Write-Host 'The checkout is left as git left it: settle the conflicts and commit with commit.ps1, or `git cherry-pick --abort`.'
        exit 1
    }
    $brought = @(& git -C $root diff --cached --name-only).Count
}

# --- 9. The page.
if ($brought -gt 0) { Write-Host "Brought from ${name}: $brought path(s), staged and not committed here." }
else { Write-Host "Nothing to bring from $name." }
Write-LeftOut $wt
exit 0
