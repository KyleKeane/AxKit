<#
.SYNOPSIS
  A builder's hand-back: holds every condition of the moment its work is given back, from the worktree's root, and
  writes the hand-back record that the bring and the hook read; its last line is "hand-back: ok" or "hand-back:
  refused, <n> to mend".

.DESCRIPTION
  Until 2026-12-25 a builder's brief said "run them" and nothing held it: a commit failed on a class the builder never
  ran (NotesTests in 18 failed runs of two days), tests that could not fail were found by second readers, a report was
  lost at a clear (the tooling plan of 2026-12-25, sections 1 and 2). This script holds the conditions of the moment
  "hand-back" and writes their verdict; the next moment refuses without it (tools\bring.ps1 through Test-HandBack of
  tools\hand-back-record.ps1, the second lock; the builder's SubagentStop hook, the first).

  .\tools\hand-back.ps1 -Unit <name or unit file> -Report <file>, from the root of the builder's worktree (the worktree is the
  folder this script is in; the main checkout is refused, exit 2), as one background task: it runs the tests and
  plays the changed window scripts, which can take many minutes. The unit is the unit file
  %TEMP%\axkit-work\units\<name>.json (tools\brief.ps1 writes it: unit, item, model, type, class, files, tests,
  scripts, doneWhen, base). The changed files are those the worktree changed since the unit's base (else its common
  base with origin/main), committed or not, and the untracked ones. In order, every check run whatever the one before
  it said, so that one run names every thing to mend:
    unit      the unit file is there and reads, with its files.
    files     every changed file is one of the unit's files (a path, a pattern with * and **, or a folder ending in
              /), a generated page (tools\pages.ps1 -Written) or a list every builder adds one entry to
              (docs\axKit\owed.json, quiet-keys.json, planted-faults.json, test-proofs.json,
              developer-documents.json, which the bring joins entry by entry); and in a contributor's hand-back
              (AXKIT_CONTRIBUTOR set, tools\contributor.ps1) such a list, unless the unit's files name it, is only
              added to: every line it had at the base is still there, unchanged (a closing comma aside), else the
              line's list and start are named, and a base text that does not read refuses too (the maintainer's
              decision of 2026-12-27; Get-EntryListLosses). A builder's own tools change entries (owed.ps1,
              quiet-keys.ps1), so its hand-back is not held to it.
    kept      no changed file is one the guard's table keeps (tools\hooks\claude-guard.json, read as the bring reads
              it: an ask, a deny for everyone, a deny for a subagent).
    pages     tools\pages.ps1 -Check passes.
    touches   tools\touches.ps1 -Changed prints its page; then test-1, test-2, ...: each test line of the page
              (.\test.ps1 <project> [-Class ...], and each project of a .\tools\commit.ps1 ... -Test line) runs and
              passes on this state. A line is not run, and passes, saying "passed at <time> on this state, taken as
              given", when test.ps1 has a record of a run that passed on this very state and head and covers it
              (Find-PassedRun of tools\hand-back-record.ps1: the same project or every project; the same classes or
              more; the whole project covers named classes only with -All); every line no record covers runs. A
              stale record cannot cover: any change of the worktree gives another state. The commit on main runs its
              tests again (tools\commit.ps1), so a line taken as given is run once more before main moves.
              Its window lines are named in the page's file and not played here.
    lint      the changed window scripts lint clean through tools\lint-scripts.ps1, each script given by its path,
              when that script is there (the plan's unit 5); until then this check says it is not there and passes.
    play      each changed window script of tests\scripts plays once, by its file, through tools\run-scripts.ps1;
              a script of tests\nvda-scripts is named and not played (it needs NVDA).
    notes     each changed notes file is within NotesTests' limit (read from the test's source, as the bring reads it).
    numbers   each window script the work added has a number no other script of its folder has, here or on
              origin/main.
    faults    each test class the work gave a [Trait("Holds", ...)] has its entry in docs\axKit\planted-faults.json,
              proved by a run; then fault-1, fault-2, ...: each entry the work added or changed, and for a unit of
              class trust each entry over its files (its holder or its fault in a changed file) always, tried by
              tools\planted-faults.ps1 -Try, which plants it in a copy and must see the holder fail.
    proofs    each test method the work added or changed has its entry in docs\axKit\test-proofs.json
              (tools\test-proofs.ps1 -Changed -Base <base>); the refusal names each method without one.
    counter   each test class the work added or extended pairs its new cases with a counterexample, and no method it
              added or changed asserts nothing or literals alone (tools\test-proofs.ps1 -Counter -Base <base>).
    proofs-try  each entry of test-proofs.json the work added or changed, and each entry that names a test method it
              added or changed, planted in one copy and its tests seen to fail (tools\test-proofs.ps1 -TryNew -Base
              <base>, the one place that chooses them); present only when there is one to try, and refused when the
              table does not read. An entry whose fault lies under tests/ is refused there, before anything is copied.
    report   the report file is there with the headed parts "Decisions the brief did not make", "Not verified",
              "Looks wrong, not touched" and "Changelog".
    state     the worktree's state is the same at the end as at the start: nothing changed under the checks.
  Each check's output is a file in %TEMP%\axkit-work\hand-back\<worktree>\<id>.txt. The record,
  %TEMP%\axkit-work\hand-back\<worktree>.json, holds the unit, the worktree, the base, the head, the state at the start
  (tools\hand-back-record.ps1 says how it is counted), the time, the verdict, the tries (the field "tries": the
  hand-back runs of this worktree for this unit, this run included: 1 on the first, the earlier record's count plus
  one after, 1 again when the unit changes; a record of the old form without the field counts 0), each check (id, ok,
  file), the report and passedRuns (the folder the passed test runs were read from).
  One line a check, then the last line. -UnitFolder and -RecordFolder name other folders for the unit files and the
  records (this script's tests); the passed test runs are always read from passed-runs under the records' folder
  (%TEMP%\axkit-work\hand-back\passed-runs, inside the guard's row G17), never a folder of their own, and the record
  names that folder in "passedRuns", which Test-HandBack holds to the records' own.

  Exit code 0 when every check passed, 1 when one did not, 2 on a usage error. It takes no switch named -Check: that
  name is the page checks' (tools\rules.ps1 -Check). The script stays ASCII.

.EXAMPLE
  .\tools\hand-back.ps1 -Unit unit2 -Report $env:TEMP\axkit-work\tooling\unit2-report.md

.ROLE
  Group: check
  For: builder, coordinator, writer
  Example: .\tools\hand-back.ps1 -Unit unit2 -Report $env:TEMP\axkit-work\tooling\unit2-report.md
#>
[CmdletBinding()]
param(
    [string]$Unit = '',
    [string]$Report = '',
    [string]$UnitFolder = '',
    [string]$RecordFolder = ''
)

# A line git or a child writes as an error must not end the script; every exit code is read instead.
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'hand-back-record.ps1')

if (-not $Unit.Trim() -or -not $Report.Trim()) {
    Write-Host 'Give the unit and the report: .\tools\hand-back.ps1 -Unit <name> -Report <file>.'
    exit 2
}
$gitDir = ([string](@(& git -C $root rev-parse --path-format=absolute --git-dir 2>$null) | Select-Object -First 1)).Trim()
$commonDir = ([string](@(& git -C $root rev-parse --path-format=absolute --git-common-dir 2>$null) | Select-Object -First 1)).Trim()
if (-not $gitDir -or -not $commonDir) { Write-Host "$root is not a git repository."; exit 2 }
if ($gitDir.Replace('\', '/').TrimEnd('/') -ieq $commonDir.Replace('\', '/').TrimEnd('/')) {
    Write-Host "$root is the main checkout: a hand-back runs from a builder's worktree."
    exit 2
}

$shell = [Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
$name = Split-Path -Leaf $root
$recordPath = Get-HandBackPath $root $RecordFolder
$outFolder = Join-Path (Get-HandBackFolder $RecordFolder) $name
[void][IO.Directory]::CreateDirectory($outFolder)
$reportPath = [IO.Path]::GetFullPath($Report)

$checks = New-Object System.Collections.ArrayList

# One check's verdict: its output written to its file, one line said, the check kept for the record.
function Add-Check([string]$Id, [bool]$Ok, [string]$Said, [string[]]$Lines) {
    $file = Join-Path $outFolder ($Id + '.txt')
    $text = (@($Said) + @($Lines | Where-Object { $null -ne $_ })) -join "`r`n"
    [IO.File]::WriteAllText($file, $text + "`r`n", (New-Object Text.UTF8Encoding($false)))
    [void]$checks.Add([ordered]@{ id = $Id; ok = $Ok; file = $file })
    $word = if ($Ok) { 'ok' } else { 'refused' }
    Write-Host "${word}: ${Id}: $Said"
}

# A child Windows PowerShell run to its end: its exit code and every line it wrote, its errors among them.
function Invoke-Child([string[]]$Arguments) {
    $lines = @(& $shell -NoProfile -ExecutionPolicy Bypass @Arguments 2>&1 | ForEach-Object { "$_" })
    return [pscustomobject]@{ Code = $LASTEXITCODE; Lines = $lines }
}

function Get-GitLines([string[]]$Arguments) {
    return @(& git -C $root -c core.quotepath=false @Arguments 2>$null | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
}

$stateBefore = Get-WorktreeState $root
$head = Get-WorktreeHead $root

# ---- unit ----
$unitFolderPath = if ($UnitFolder.Trim()) { [IO.Path]::GetFullPath($UnitFolder) } else { Join-Path ([IO.Path]::GetTempPath()) 'axkit-work\units' }
# -Unit is the unit's name, or the path of its unit file (the form tools\brief.ps1's last line gives).
if ($Unit.EndsWith('.json', [StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::IsPathRooted($Unit)) {
    $unitPath = $Unit
    $Unit = [IO.Path]::GetFileNameWithoutExtension($Unit)
} else {
    $unitPath = Join-Path $unitFolderPath ($Unit + '.json')
}
$unitData = $null
if (-not (Test-Path -LiteralPath $unitPath -PathType Leaf)) {
    Add-Check 'unit' $false "no unit file $unitPath (tools\brief.ps1 writes it at the start): the changed files cannot be held to the unit's." @()
} else {
    try { $unitData = [IO.File]::ReadAllText($unitPath, [Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop } catch { $unitData = $null }
    if ($null -eq $unitData) { Add-Check 'unit' $false "the unit file $unitPath does not read as JSON." @() }
    elseif (@($unitData.files | Where-Object { "$_".Trim() }).Count -eq 0) { Add-Check 'unit' $false "the unit file $unitPath names no files." @(); $unitData = $null }
    else { Add-Check 'unit' $true "the unit file $unitPath, $(@($unitData.files).Count) file line(s), class $(if ($unitData.class) { $unitData.class } else { 'ordinary' })." @() }
}
$trust = ($null -ne $unitData) -and ("$($unitData.class)".Trim() -ieq 'trust')

# The base: the unit's, when it is a commit here; else the common base with origin/main, else with main.
$base = ''
if ($null -ne $unitData -and "$($unitData.base)".Trim()) {
    $candidate = "$($unitData.base)".Trim()
    & git -C $root cat-file -e "$candidate^{commit}" 2>$null
    if ($LASTEXITCODE -eq 0) { $base = $candidate }
}
if (-not $base) { $base = ([string](@(& git -C $root merge-base HEAD origin/main 2>$null) | Select-Object -First 1)).Trim() }
if (-not $base) { $base = ([string](@(& git -C $root merge-base HEAD main 2>$null) | Select-Object -First 1)).Trim() }
if (-not $base) { $base = $head }

# The changed files, with forward slashes: since the base, committed or not, and the untracked ones.
$changed = @(Sort-Ordinal @(@(Get-GitLines @('diff', '--name-only', '--no-renames', $base)) + @(Get-GitLines @('ls-files', '--others', '--exclude-standard')) | Select-Object -Unique))
$added = @(Sort-Ordinal @(@(Get-GitLines @('diff', '--name-only', '--no-renames', '--diff-filter=A', $base)) + @(Get-GitLines @('ls-files', '--others', '--exclude-standard')) | Select-Object -Unique))
$present = @($changed | Where-Object { Test-Path -LiteralPath (Join-Path $root ($_ -replace '/', '\')) -PathType Leaf })

# ---- files ----
$entryLists = Get-EntryListPaths
$pagePatterns = @()
$written = Invoke-Child @('-File', (Join-Path $root 'tools\pages.ps1'), '-Written')
if ($written.Code -eq 0) {
    $pagePatterns = @($written.Lines | ForEach-Object { $_.Trim().Replace('\', '/') } | Where-Object { $_ } | ForEach-Object { '^' + ([regex]::Escape($_) -replace '\\\*', '[^/]*') + '$' })
}
function Test-AnyMatch([string]$Path, [string[]]$Patterns) {
    foreach ($pattern in @($Patterns)) { if ([regex]::IsMatch($Path, $pattern, [Text.RegularExpressions.RegexOptions]::IgnoreCase)) { return $true } }
    return $false
}
if ($null -eq $unitData) {
    Add-Check 'files' $false 'not held: there is no unit file to hold the changed files to.' @($changed)
} else {
    # A unit's file lines as paths (tools\hand-back-record.ps1, the same reading tools\wave.ps1 makes).
    $unitPatterns = @(Get-UnitPaths $unitData | ForEach-Object { ConvertTo-PathRegex $_ })
    $outside = @($changed | Where-Object { -not (Test-AnyMatch $_ $unitPatterns) -and -not (Test-AnyMatch $_ $pagePatterns) -and ($entryLists -inotcontains $_) })
    $notes = @()
    if ($written.Code -ne 0) { $notes += 'tools\pages.ps1 -Written did not answer: no changed file was taken for a generated page.' }
    # A contributor's entry list is only added to: each line it had at the base is still there, unchanged
    # (Get-EntryListLosses). A builder's own tools change entries (owed.ps1, quiet-keys.ps1), and a list the unit's
    # files name is the unit's to change.
    $listLines = @()
    $unitNamed = @(@($unitData.files) | ForEach-Object { ("$_".Trim() -split '\s+')[0].Trim('`', ',', ';').Replace('\', '/') })
    $addOnly = @()
    if ("$env:AXKIT_CONTRIBUTOR".Trim()) { $addOnly = @($changed | Where-Object { $entryLists -icontains $_ -and $unitNamed -inotcontains $_ -and -not (Test-AnyMatch $_ $unitPatterns) }) }
    foreach ($list in $addOnly) {
        $wasBytes = Get-GitOutputBytes $root @('show', "${base}:$list")
        if ($null -eq $wasBytes) {
            & git -C $root cat-file -e "${base}:$list" 2>$null
            if ($LASTEXITCODE -eq 0) { $listLines += "$list`: its text at the base does not read"; continue }
        }
        $was = if ($null -eq $wasBytes) { '' } else { (New-Object Text.UTF8Encoding($false)).GetString($wasBytes) }
        $listFile = Join-Path $root ($list -replace '/', '\')
        $now = if (Test-Path -LiteralPath $listFile -PathType Leaf) { [IO.File]::ReadAllText($listFile, [Text.Encoding]::UTF8) } else { '' }
        foreach ($lostLine in @(Get-EntryListLosses $was $now)) {
            $lineStart = if ($lostLine.Length -gt 60) { $lostLine.Substring(0, 60) + '...' } else { $lostLine }
            $listLines += "$list`: $lineStart"
        }
    }
    $listSaid = ''
    if ($listLines.Count -gt 0) { $listSaid = "$($listLines.Count) line(s) of an entry list changed or removed, where a unit only adds entries: $($listLines -join '; '); put each back as the base has it." }
    if ($outside.Count -gt 0) {
        Add-Check 'files' $false ("$($outside.Count) changed file(s) not the unit's: $($outside -join ', '); take each back, or ask the coordinator to name it in the unit. " + $listSaid).Trim() (@($notes) + @($outside) + @($listLines))
    } elseif ($listLines.Count -gt 0) {
        Add-Check 'files' $false $listSaid (@($notes) + @($listLines))
    } else {
        Add-Check 'files' $true "all $($changed.Count) changed file(s) are the unit's, a generated page or an entry list." (@($notes) + @($changed))
    }
}

# ---- kept ----
$guardFile = Join-Path $root 'tools\hooks\claude-guard.json'
$keptEntries = $null
try { $keptEntries = @(Read-KeptEntries $guardFile) } catch { $keptEntries = $null }
if ($null -eq $keptEntries) {
    Add-Check 'kept' $false "the guard's table $guardFile does not read: no file can be judged." @()
} else {
    $keptLines = @(foreach ($path in $changed) {
        $entry = Test-KeptPath $path $keptEntries
        if ($null -ne $entry) { "$path ($($entry.Kind), row $($entry.Row))" }
    })
    if ($keptLines.Count -gt 0) { Add-Check 'kept' $false "$($keptLines.Count) changed file(s) the guard keeps: $($keptLines -join '; '); take each back and write it as a proposal." $keptLines }
    else { Add-Check 'kept' $true 'no changed file is one the guard keeps.' @() }
}

# ---- pages ----
$pages = Invoke-Child @('-File', (Join-Path $root 'tools\pages.ps1'), '-Check')
if ($pages.Code -eq 0) { Add-Check 'pages' $true 'tools\pages.ps1 -Check passed.' $pages.Lines }
else { Add-Check 'pages' $false "tools\pages.ps1 -Check failed (exit $($pages.Code)): its file says what to write again." $pages.Lines }

# ---- touches and its test lines ----
$touches = Invoke-Child @('-File', (Join-Path $root 'tools\touches.ps1'), '-Changed')
$testRuns = New-Object System.Collections.ArrayList
$windowLines = @()
foreach ($line in $touches.Lines) {
    $text = $line.Trim()
    $one = [regex]::Match($text, '^\.\\test\.ps1\s+(\S+)(?:\s+-Class\s+(.+))?$')
    if ($one.Success) {
        $classes = @()
        if ($one.Groups[2].Success) { $classes = @($one.Groups[2].Value -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
        [void]$testRuns.Add([pscustomobject]@{ Project = $one.Groups[1].Value; Classes = $classes; Line = $text })
        continue
    }
    $several = [regex]::Match($text, '^\.\\tools\\commit\.ps1 .*-Test\s+(.+)$')
    if ($several.Success) {
        foreach ($project in @($several.Groups[1].Value -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })) {
            [void]$testRuns.Add([pscustomobject]@{ Project = $project; Classes = @(); Line = ".\test.ps1 $project" })
        }
        continue
    }
    if ($text -match '^\.\\tools\\(run-scripts|window-passes)\.ps1|^owed a pass with NVDA') { $windowLines += $text }
}
$uniqueRuns = @()
$seenRuns = @{}
foreach ($run in $testRuns) { if (-not $seenRuns.ContainsKey($run.Line)) { $seenRuns[$run.Line] = $true; $uniqueRuns += $run } }
if ($touches.Code -ne 0) {
    Add-Check 'touches' $false "tools\touches.ps1 -Changed failed (exit $($touches.Code)): the tests owed cannot be named." $touches.Lines
} else {
    $windowNote = @()
    if ($windowLines.Count -gt 0) { $windowNote = @('', 'Window lines of the page, not played by the hand-back (the coordinator runs them after the bring):') + @($windowLines | ForEach-Object { "  $_" }) }
    Add-Check 'touches' $true "tools\touches.ps1 -Changed named $($uniqueRuns.Count) test line(s)." (@($touches.Lines) + @($windowNote))
}
$testNumber = 0
foreach ($run in $uniqueRuns) {
    $testNumber++
    # A run of test.ps1 that passed on this very state and covers the line is taken as given (Find-PassedRun); the
    # state is the one this hand-back started on, which the check "state" holds to the end.
    $given = $null
    try { $given = Find-PassedRun $root $stateBefore $head $run.Project $run.Classes $RecordFolder } catch { $given = $null }
    if ($null -ne $given) {
        $ranWhat = "project $(if ("$($given.project)".Trim()) { $given.project } else { 'every project' }), classes $(if (@($given.classes).Count -gt 0) { @($given.classes) -join ', ' } else { 'none (the whole project)' }), -All $(if ($given.all -eq $true) { 'given' } else { 'not given' })"
        Add-Check "test-$testNumber" $true "$($run.Line) passed at $($given.at) on this state, taken as given." @("Not run here: test.ps1 passed on this state and head at $($given.at) ($ranWhat), by its record in $(Get-PassedRunPath $root $RecordFolder). Any change of the worktree makes that record stale.")
        continue
    }
    $command = "& '" + (Join-Path $root 'test.ps1').Replace("'", "''") + "' '" + $run.Project.Replace("'", "''") + "'"
    if ($run.Classes.Count -gt 0) { $command += ' -Class ' + ((@($run.Classes) | ForEach-Object { "'" + $_.Replace("'", "''") + "'" }) -join ',') }
    $command += '; exit $LASTEXITCODE'
    $result = Invoke-Child @('-Command', $command)
    if ($result.Code -eq 0) { Add-Check "test-$testNumber" $true "$($run.Line) passed." $result.Lines }
    else { Add-Check "test-$testNumber" $false "$($run.Line) failed (exit $($result.Code)): its file holds the run." $result.Lines }
}

# ---- lint and play of the changed window scripts ----
$windowScripts = @($present | Where-Object { $_ -match '^tests/(scripts|nvda-scripts)/.+\.txt$' })
$playable = @($windowScripts | Where-Object { $_ -match '^tests/scripts/' })
$heardOnly = @($windowScripts | Where-Object { $_ -match '^tests/nvda-scripts/' })
$lintScript = Join-Path $root 'tools\lint-scripts.ps1'
if ($windowScripts.Count -eq 0) {
    Add-Check 'lint' $true 'no window script changed.' @()
} elseif (-not (Test-Path -LiteralPath $lintScript -PathType Leaf)) {
    Add-Check 'lint' $true "tools\lint-scripts.ps1 is not there yet (the plan's unit 5): $($windowScripts.Count) changed window script(s) not linted." $windowScripts
} else {
    $lint = Invoke-Child (@('-File', $lintScript) + @($windowScripts | ForEach-Object { Join-Path $root ($_ -replace '/', '\') }))
    if ($lint.Code -eq 0) { Add-Check 'lint' $true "tools\lint-scripts.ps1 found no fault in $($windowScripts.Count) changed window script(s)." $lint.Lines }
    else { Add-Check 'lint' $false "tools\lint-scripts.ps1 found faults (exit $($lint.Code)): its file names each with file and line." $lint.Lines }
}
if ($playable.Count -eq 0) {
    $said = 'no window script of tests\scripts changed.'
    if ($heardOnly.Count -gt 0) { $said += " Not played here (NVDA hears them): $($heardOnly -join ', ')." }
    Add-Check 'play' $true $said @()
} else {
    $play = Invoke-Child (@('-File', (Join-Path $root 'tools\run-scripts.ps1')) + @($playable | ForEach-Object { $_ -replace '/', '\' }))
    $heardNote = @()
    if ($heardOnly.Count -gt 0) { $heardNote = @("Not played here (NVDA hears them): $($heardOnly -join ', ').") }
    if ($play.Code -eq 0) { Add-Check 'play' $true "$($playable.Count) changed window script(s) played once and passed." (@($heardNote) + @($play.Lines)) }
    else {
        $why = "the run ended with exit $($play.Code)"
        if ($play.Code -eq 3) { $why = 'every script passed and the command inventory is stale (exit 3): .\tools\run-scripts.ps1 <the scripts> -Inventory write' }
        Add-Check 'play' $false "$($playable.Count) changed window script(s) played once: $why." (@($heardNote) + @($play.Lines))
    }
}

# ---- notes ----
$limit = Read-NotesLimit
$changedMd = @($present | Where-Object { $_ -like '*.md' })
if ($limit.Why) {
    if ($changedMd.Count -gt 0) { Add-Check 'notes' $false "the notes cannot be measured: $($limit.Why)." $changedMd }
    else { Add-Check 'notes' $true 'no notes file changed.' @() }
} else {
    $noteLines = @()
    $over = 0
    foreach ($path in @($present | Where-Object { Test-NotesPath $_ $limit.Rules })) {
        $bytes = [IO.File]::ReadAllBytes((Join-Path $root ($path -replace '/', '\')))
        # Without carriage returns, as NotesTests measures.
        $length = $bytes.LongLength
        foreach ($byte in $bytes) { if ($byte -eq 13) { $length-- } }
        if ($length -gt $limit.AtMost) { $over++; $noteLines += "$path is $length bytes, at most $($limit.AtMost) (NotesTests): split it by kind into a notes folder under a short index." }
        else { $noteLines += "$path is $length bytes, $($limit.AtMost - $length) left of $($limit.AtMost)." }
    }
    if ($over -gt 0) { Add-Check 'notes' $false "$over notes file(s) over NotesTests' limit: $((@($noteLines | Where-Object { $_ -match 'at most' })) -join ' ')" $noteLines }
    elseif ($noteLines.Count -gt 0) { Add-Check 'notes' $true "$($noteLines.Count) changed notes file(s) within NotesTests' limit." $noteLines }
    else { Add-Check 'notes' $true 'no notes file changed.' @() }
}

# ---- numbers ----
$numberLines = @()
foreach ($path in @($added | Where-Object { Get-ScriptNumber $_ })) {
    $number = Get-ScriptNumber $path
    $folder = $path.Substring(0, $path.LastIndexOf('/'))
    $leaf = $path.Substring($path.LastIndexOf('/') + 1)
    $others = @()
    $onDisk = Join-Path $root ($folder -replace '/', '\')
    if (Test-Path -LiteralPath $onDisk -PathType Container) { $others += @(Get-ChildItem -LiteralPath $onDisk -File | ForEach-Object { [pscustomobject]@{ Name = $_.Name; Where = 'here' } }) }
    foreach ($tracked in @(& git -C $root -c core.quotepath=false ls-tree --name-only origin/main -- "$folder/" 2>$null)) {
        $text = ([string]$tracked).Trim()
        if ($text) { $others += [pscustomobject]@{ Name = $text.Substring($text.LastIndexOf('/') + 1); Where = 'on origin/main' } }
    }
    foreach ($other in $others) {
        if ($other.Name -ieq $leaf) { continue }
        if ((Get-ScriptNumber "$folder/$($other.Name)") -ne $number) { continue }
        $numberLines += "$path has the number $number, as $folder/$($other.Name) ($($other.Where)): renumber it."
    }
}
$numberLines = @($numberLines | Select-Object -Unique)
if ($numberLines.Count -gt 0) { Add-Check 'numbers' $false "$($numberLines.Count) window script number(s) taken: $($numberLines -join ' ')" $numberLines }
else { Add-Check 'numbers' $true 'every window script added has a number of its own.' @() }

# ---- faults ----
# The test classes of a source with their Holds rules: "<project>/<class>" to the rules.
function Get-Holders([string]$Text, [string]$Project) {
    $found = @{}
    if (-not $Text) { return $found }
    $pattern = '(?m)((?:^[ \t]*\[[^\]\r\n]*\][ \t]*\r?\n)+)[ \t]*(?:(?:public|internal|private|sealed|static|partial|abstract)[ \t]+)*class (\w+Tests)\b'
    foreach ($match in [regex]::Matches($Text, $pattern)) {
        $rules = @(foreach ($rule in [regex]::Matches($match.Groups[1].Value, 'Trait\(\s*"Holds"\s*,\s*"([^"]+)"\s*\)')) { $rule.Groups[1].Value })
        if ($rules.Count -gt 0) { $found["$Project/$($match.Groups[2].Value)"] = $rules }
    }
    return $found
}
# A file as the base has it, read as UTF-8 bytes; '' when the base has no such file.
function Get-BaseText([string]$Path) {
    $bytes = Get-GitOutputBytes $root @('show', "${base}:$Path")
    if ($null -eq $bytes) { return '' }
    return (New-Object Text.UTF8Encoding($false)).GetString($bytes)
}
# The entries of a version of the record: Reads is false when the text is there and does not read as JSON.
function Read-FaultEntries([string]$Text) {
    if (-not $Text) { return [pscustomobject]@{ Reads = $true; Entries = @() } }
    try { $document = $Text | ConvertFrom-Json -ErrorAction Stop } catch { return [pscustomobject]@{ Reads = $false; Entries = @() } }
    return [pscustomobject]@{ Reads = $true; Entries = @(@($document.entries) | Where-Object { $null -ne $_ }) }
}
$faultLines = @()
$faultBad = 0
$recordFile = Join-Path $root 'docs\axKit\planted-faults.json'
$nowText = ''
if (Test-Path -LiteralPath $recordFile -PathType Leaf) { $nowText = [IO.File]::ReadAllText($recordFile, [Text.Encoding]::UTF8) }
$nowRead = Read-FaultEntries $nowText
$baseRead = Read-FaultEntries (Get-BaseText 'docs/axKit/planted-faults.json')
if (-not $nowRead.Reads) { $faultBad++; $faultLines += 'docs\axKit\planted-faults.json does not read as JSON.' }
$baseByKey = @{}
foreach ($entry in @($baseRead.Entries)) { $baseByKey["$($entry.rule)`t$($entry.holder)"] = (ConvertTo-Json -InputObject $entry -Depth 10 -Compress) }
$nowByKey = @{}
foreach ($entry in @($nowRead.Entries)) { $nowByKey["$($entry.rule)`t$($entry.holder)"] = $entry }

# The new holders: a test class of a changed source under tests whose (rule, class) the base's source lacks.
$changedHolders = @{}
foreach ($path in @($present | Where-Object { $_ -match '^tests/[^/]+/.+\.cs$' })) {
    $project = $path.Split('/')[1]
    $nowHolders = Get-Holders ([IO.File]::ReadAllText((Join-Path $root ($path -replace '/', '\')))) $project
    $wasHolders = Get-Holders (Get-BaseText $path) $project
    foreach ($holder in $nowHolders.Keys) {
        $changedHolders[$holder] = $true
        foreach ($rule in $nowHolders[$holder]) {
            if ($wasHolders.ContainsKey($holder) -and @($wasHolders[$holder]) -contains $rule) { continue }
            $entry = $nowByKey["$rule`t$holder"]
            if ($null -eq $entry) { $faultBad++; $faultLines += "$holder holds $rule and has no entry in docs\axKit\planted-faults.json: write its planted fault." }
            elseif ("$($entry.proof)" -ne 'run') { $faultBad++; $faultLines += "$holder holds $rule and its entry's proof is '$($entry.proof)': a new holder is proved by a run (proof run), so that it is seen to fail." }
        }
    }
}

# What is tried: each entry added or changed, and for a unit of class trust each entry over its files.
$toTry = New-Object System.Collections.ArrayList
$tryKeys = @{}
foreach ($key in @(Sort-Ordinal @($nowByKey.Keys))) {
    $entry = $nowByKey[$key]
    if ("$($entry.proof)" -ne 'run') { continue }
    $isNew = (-not $baseByKey.ContainsKey($key)) -or ($baseByKey[$key] -cne (ConvertTo-Json -InputObject $entry -Depth 10 -Compress))
    $over = $false
    if ($trust) {
        $holder = "$($entry.holder)"
        if ($changed -icontains $holder -or $changedHolders.ContainsKey($holder)) { $over = $true }
        foreach ($change in @($entry.fault)) { if ($null -ne $change -and $changed -icontains ("$($change.file)".Replace('\', '/'))) { $over = $true } }
    }
    if (($isNew -or $over) -and -not $tryKeys.ContainsKey($key)) { $tryKeys[$key] = $true; [void]$toTry.Add($entry) }
}
if ($trust -and $toTry.Count -eq 0) { $faultBad++; $faultLines += 'a unit of class trust tries a planted fault of each check over its files, and no entry of docs\axKit\planted-faults.json is over them: write one.' }
$faultSaid = "$($toTry.Count) planted fault(s) to try."
if ($faultBad -gt 0) { Add-Check 'faults' $false "$faultBad thing(s) to mend: $($faultLines -join ' ')" (@($faultLines) + @($toTry | ForEach-Object { "to try: $($_.rule) / $($_.holder)" })) }
else { Add-Check 'faults' $true $faultSaid @($toTry | ForEach-Object { "to try: $($_.rule) / $($_.holder)" }) }
$faultNumber = 0
foreach ($entry in $toTry) {
    $faultNumber++
    $entryFile = Join-Path $outFolder "fault-$faultNumber.json"
    [IO.File]::WriteAllText($entryFile, (ConvertTo-Json -InputObject $entry -Depth 10), (New-Object Text.UTF8Encoding($false)))
    $tried = Invoke-Child @('-File', (Join-Path $root 'tools\planted-faults.ps1'), '-Try', $entryFile)
    $label = "$($entry.rule) / $($entry.holder)"
    if ($tried.Code -eq 0) { Add-Check "fault-$faultNumber" $true "$label failed on its planted fault, as it must." $tried.Lines }
    else { Add-Check "fault-$faultNumber" $false "$label was not seen to fail on its planted fault (exit $($tried.Code)): its file says how." $tried.Lines }
}

# ---- proofs, counter and proofs-try: every test seen to fail, with its counterexample ----
# tools\test-proofs.ps1 (the rule tests-real): each test method the work added or changed has its entry in
# docs\axKit\test-proofs.json; each class it extended pairs a case that holds with its counterexample; and each entry
# the work added or changed, and each entry that names a test method the work added or changed, is planted in a copy
# and its tests seen to fail (test-proofs.ps1 -TryNew -Base, the one place that chooses them; all in one copy).
$proofScript = Join-Path $root 'tools\test-proofs.ps1'
$proofsRun = Invoke-Child @('-File', $proofScript, '-Changed', '-Base', $base)
$workTests = @($proofsRun.Lines | ForEach-Object { [regex]::Match($_, '^(?:new|changed): (\S+): ') } | Where-Object { $_.Success } | ForEach-Object { $_.Groups[1].Value })
$unproved = @($proofsRun.Lines | ForEach-Object { [regex]::Match($_, '^(?:new|changed): (\S+): no entry') } | Where-Object { $_.Success } | ForEach-Object { $_.Groups[1].Value })
$proofsLast = "$(@($proofsRun.Lines | Where-Object { "$_".Trim() } | Select-Object -Last 1))"
if ($proofsRun.Code -eq 0) { Add-Check 'proofs' $true "$($workTests.Count) test method(s) added or changed, each named by an entry of docs\axKit\test-proofs.json." $proofsRun.Lines }
elseif ($unproved.Count -gt 0) { Add-Check 'proofs' $false "$($unproved.Count) test method(s) added or changed without a proof entry: $($unproved -join ', '); write each one's fault in docs\axKit\test-proofs.json, planted outside tests/." $proofsRun.Lines }
else { Add-Check 'proofs' $false "tools\test-proofs.ps1 -Changed failed (exit $($proofsRun.Code)): $proofsLast" $proofsRun.Lines }

$counterRun = Invoke-Child @('-File', $proofScript, '-Counter', '-Base', $base)
$counterRefused = @($counterRun.Lines | Where-Object { "$_".StartsWith('refused: ') } | ForEach-Object { "$_".Substring(9) })
$counterLast = "$(@($counterRun.Lines | Where-Object { "$_".Trim() } | Select-Object -Last 1))"
if ($counterRun.Code -eq 0) { Add-Check 'counter' $true "every class the work extended pairs its cases with a counterexample, and every test asserts: $counterLast" $counterRun.Lines }
elseif ($counterRefused.Count -gt 0) { Add-Check 'counter' $false "$($counterRefused.Count) thing(s) to mend: $($counterRefused -join ' ')" $counterRun.Lines }
else { Add-Check 'counter' $false "tools\test-proofs.ps1 -Counter failed (exit $($counterRun.Code)): $counterLast" $counterRun.Lines }

# The entries to try are chosen in one place, tools\test-proofs.ps1 -TryNew (each entry the base's table does not hold
# word for word, and each that names a test method the work added or changed), which plants and runs them as -Try
# does; this check reads what it says. Nothing to try gives no check.
$proofsTried = Invoke-Child @('-File', $proofScript, '-TryNew', '-Base', $base)
$proofsCount = @($proofsTried.Lines | Where-Object { "$_".StartsWith('try: ') }).Count
$proofsTryLast = "$(@($proofsTried.Lines | Where-Object { "$_".Trim() } | Select-Object -Last 1))"
if ($proofsTried.Code -eq 0 -and $proofsTryLast.StartsWith('test-proofs: nothing to try')) { }
elseif ($proofsTried.Code -eq 0) { Add-Check 'proofs-try' $true "$proofsCount test proof(s) planted in a copy: every test each names failed on its fault, as it must." $proofsTried.Lines }
elseif ($proofsTried.Code -eq 2) { Add-Check 'proofs-try' $false "tools\test-proofs.ps1 -TryNew did not try: $proofsTryLast" $proofsTried.Lines }
else { Add-Check 'proofs-try' $false "$proofsCount test proof(s) tried, not all proved (exit $($proofsTried.Code)): its file names each, and why." $proofsTried.Lines }

# ---- report ----
$required = @('Decisions the brief did not make', 'Not verified', 'Looks wrong, not touched', 'Changelog')
if (-not (Test-Path -LiteralPath $reportPath -PathType Leaf)) {
    Add-Check 'report' $false "no report file $reportPath`: write it, with its headed parts $($required -join ', ')." @()
} else {
    $headings = @([IO.File]::ReadAllLines($reportPath) | ForEach-Object { $_.Trim().TrimStart('#', '*', ' ').TrimEnd(':', '*', ' ').Trim() })
    $missing = @($required | Where-Object { $headings -inotcontains $_ })
    if ($missing.Count -gt 0) { Add-Check 'report' $false "the report $reportPath lacks the headed part(s): $($missing -join '; ')." @() }
    else { Add-Check 'report' $true "the report $reportPath has its headed parts." @() }
}

# ---- state ----
$stateAfter = Get-WorktreeState $root
if ($stateAfter -eq $stateBefore -and (Get-WorktreeHead $root) -eq $head) { Add-Check 'state' $true 'the worktree did not change under the checks.' @() }
else { Add-Check 'state' $false 'the worktree changed while the checks ran: run the hand-back again on a state that stays.' @() }

$failedCount = @($checks | Where-Object { -not $_.ok }).Count
$verdict = if ($failedCount -eq 0) { 'ok' } else { 'refused' }
# The tries: the hand-back runs of this worktree for this unit, this run included. The record of the last run says how
# many there were (a record of the old form, without the field, counts as 0); another unit starts again at 1.
$tries = 1
if (Test-Path -LiteralPath $recordPath -PathType Leaf) {
    try {
        $earlier = [IO.File]::ReadAllText($recordPath, [Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop
        if ([string]$earlier.unit -ieq $Unit) {
            $before = 0
            if ($null -ne $earlier.PSObject.Properties['tries']) { [void][int]::TryParse([string]$earlier.tries, [ref]$before) }
            $tries = [Math]::Max(0, $before) + 1
        }
    } catch { $tries = 1 }
}
$record = [ordered]@{
    unit = $Unit
    worktree = $name
    base = $base
    head = $head
    state = $stateBefore
    at = (Get-Date).ToString('yyyy-MM-ddTHH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture)
    verdict = $verdict
    tries = $tries
    checks = @($checks.ToArray())
    report = $reportPath
    passedRuns = Get-PassedRunFolder $RecordFolder
}
Write-HandBackRecord $recordPath $record
Write-Host "The record: $recordPath; each check's output in $outFolder."
if ($failedCount -eq 0) {
    Write-Host 'hand-back: ok'
    exit 0
}
# Under each refused check the lines of its file that say why (at most 15 a check, 60 in all), for a reader who
# cannot open the file.
$budget = 60
foreach ($failed in @($checks | Where-Object { -not $_.ok })) {
    if ($budget -le 0) { break }
    $why = @(Get-RefusedLines $failed.file ([Math]::Min(15, $budget)))
    if ($why.Count -eq 0) { continue }
    Write-Host "  $($failed.id):"
    foreach ($line in $why) { Write-Host "    $line" }
    $budget -= $why.Count
}
Write-Host "hand-back: refused, $failedCount to mend"
exit 1
