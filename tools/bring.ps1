<#
.SYNOPSIS
  A builder's work brought from its worktree to this checkout, staged and not committed, with every file the guard
  keeps for the maintainer or refuses to a subagent left out and named, and a conflict in a page or in a list both
  sides added to settled by itself.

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
  uncommitted, one after the other. The kept files the worktree changed stay as they are there and are named, each
  with its row. -Look prints the same page as it would be and changes nothing, in the checkout or in the worktree.

  Several builders work at once, so every bring after the first met conflicts in the same files, each settled by hand
  (2026-12-20). A conflict of five kinds is settled here, each file named in one line with how:
  - A list every builder adds an entry to (docs\axKit\owed.json, docs\axKit\quiet-keys.json, the Unreleased section
    of CHANGELOG.md): the three versions are compared entry by entry (an entry is a line; a JSON entry without its
    comma). What either side put in is kept, both where both put one in at one place, in the list's own order (at
    the end of a JSON list, the commit's after this checkout's; at the top of the changelog, the commit's first); an
    entry one side took out or changed goes when the other side left it alone; an entry already there is not put in
    twice; a JSON file must still read. When both sides changed or took out one entry differently, or one put an
    entry in among entries the other changed, or both changed the lines around the list, the file is not settled.
  - A generated page, one that tools\pages.ps1 -Written names (the one list of them): this checkout's version is
    taken and staged first, before pages.ps1 is asked anything (2026-12-22: a JSON page holding conflict marks made
    its run fail, and every file was then "not settled"); the pages are written again from the sources below, once
    nothing else is in conflict, or by the commit step's -Pages.
  - A document (a .md file) in conflict inside a paragraph written as one long line (a SPEC.md, a CLAUDE.md): the
    three versions are split into phrases after "; ", ", ", ". " and ": ", merged by git merge-file, and joined again,
    with this checkout's line ends and byte order mark. When the phrase merge conflicts too, the file is left as git
    left it and goes on to the question below ("Not merged phrase by phrase: <path>: <why>."). Never so a statement of
    the repository (PRIVACY.md, SECURITY.md, a LICENSE file), the root CLAUDE.md or a file the guard's table keeps:
    such a conflict is named, "Not settled: <path>: <why>, never merged phrase by phrase", and left as git left it.
  - Any other file: which files a script writes is known by tools\pages.ps1 alone, so it is asked by running it.
    It writes every page again from the sources as they now stand, the conflicts' marks left in place; a file it wrote
    over, without a mark, is a page, staged as written, with every other page the run changed (the staged result
    is then true, and the commit step's -Pages finds nothing to write). A file it did not write is kept by hand: then
    nothing of the run stays, since a page written from a file still in conflict is not true (each conflicted file
    gets its marks back, every other file the run changed is put back as staged). The run takes some minutes and is
    made only when such a conflict comes.
  - A file a run of the windows writes (docs\axKit\window-commands.json, the command inventory, and
    docs\axKit\workflow-graph.json, the graph written with it; tools\run-scripts.ps1 -Inventory write, never by hand
    and never by pages.ps1): this checkout's version is taken whole, before any page is written from it. Joining the
    text of two runs could give a file that reads and still holds rows no run of any code gave; this checkout's is
    what a run gave for the code here, and the rows of the work brought are given again by a run of its windows over
    the code as it now stands. That run is owed, and said at the end with its command: the apps whose part of the
    file the work changed (each element of a list of the file that has an "app", compared as JSON between the
    commit's version and the one before it) and the apps whose window scripts (tests\scripts\<app>) it changed.
  When every conflict of a commit is settled, git's note of the pick is let go (git cherry-pick --quit) and the next
  commit follows; the bring ends with no note of a pick left. A conflict not settled stops the bring as before: the
  files are named, each with why, the checkout is left as git left it (git cherry-pick --abort takes back all that
  was brought), and the later commits not yet brought are named with the command that brings them.

  When commits were brought, a builder's time is kept: one line of kind "builder" in the log of times
  (tools\time-log.ps1, printed by tools\times.ps1), from the making of the worktree (when git made its folder of
  .git\worktrees, the moment the agent was started in it) to the end of the bring, its "what" the -Item words or the
  worktree's name, "passed" when every conflict was settled here. It is written only where tools\time-log.ps1 and its
  two helpers are beside this script, inside a try: nothing of it changes the bring's answer.

  When commits were brought, the bring is also written down: one line in the record of brings, axkit-brought.json in
  git's common folder of this checkout (never a tracked file), with the worktree's name, the commit it stood on, the
  commit brought, the time and the -Item words, "settled" here or by hand (tools\bring-record.ps1, through
  tools\tracking-lines.ps1). git never sees a brought commit on main, since the bring stages it with cherry-pick -n;
  this record is how tools\session-start.ps1 tells the worktrees brought from those not yet brought. Written only where
  the two helpers are beside this script, inside a try: nothing of it changes the bring's answer.

  At the end of a bring that ends well, and of -Look, a section "What the commit will meet" says what to settle before
  tools\commit.ps1, a line for each thing it has to say and nothing when there is none (the night of 2026-12-21: four
  notes files split by hand after the commit's first test run, and two window scripts of one number in one folder):
  - each notes file the work brought changed, against the limit of NotesTests: "Notes over the limit: <path> is <n>
    bytes, at most <limit> (NotesTests): split it ..." or "Notes under the limit: <path> is <n> bytes, <left> left of
    <limit> (NotesTests).". The limit (NotesAtMost) and which files count are read from the test's own source,
    tests\AxKit.Tests\NotesTests.cs, never typed here; the bytes are counted without carriage returns, as the test
    counts them. When the source does not read, and the work changed a .md file, "Notes not measured: <why>".
  - each window script the work added (tests\scripts\<app>\NN-*.txt, an NNb- one by its own number) whose number another
    script of its folder has: "Window scripts with one number in <folder>: <one> (brought) and <other> (here) both have
    <number>; renumber the one brought before the commit.".
  After a bring the files are measured as staged here; for -Look, as they stand in the worktree. Neither changes the
  exit code.

  Exit 0 when the work is brought (or nothing was to be), 1 when a commit holds a kept file, a conflict is not
  settled or git refused, 2 on a usage error.

.EXAMPLE
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Look
  .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Item 'the page of what a change touches'

.ROLE
  Group: coordinator
  For: coordinator
  Why: it brings your work to main's checkout once your report and diff are read
  Example: .\tools\bring.ps1 agent-a4fdc329e77dc7c4f -Look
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

# The lists every builder adds an entry to, settled entry by entry when both sides changed them (the header says how):
# the path, the line that opens the list (a JSON list ends at the first line after it that is only a closing bracket,
# as tools\tracking-lines.ps1 reads it; the changelog's section at the next heading), and where a new entry goes
# (owed.ps1 and quiet-keys.ps1 add at the end, the changelog's newest line is its first).
$entryLists = @(
    [pscustomobject]@{ Path = 'docs/axKit/owed.json'; Open = '^\s*"owed":\s*\[\s*$'; Json = $true; NewestFirst = $false },
    [pscustomobject]@{ Path = 'docs/axKit/quiet-keys.json'; Open = '^\s*"keys":\s*\[\s*$'; Json = $true; NewestFirst = $false },
    [pscustomobject]@{ Path = 'CHANGELOG.md'; Open = '^## Unreleased\s*$'; Json = $false; NewestFirst = $true }
)

# The paths git left unmerged in a folder, each with the object of its stages: 1 the common base, 2 this checkout's,
# 3 the commit being brought ('' for a stage that is not there).
function Get-UnmergedStages([string]$folder) {
    $byPath = [ordered]@{}
    foreach ($line in @(& git -C $folder -c core.quotepath=false ls-files -u)) {
        $text = [string]$line
        $tab = $text.IndexOf("`t")
        if ($tab -lt 0) { continue }
        $fields = $text.Substring(0, $tab) -split ' '
        $path = $text.Substring($tab + 1)
        if (-not $byPath.Contains($path)) { $byPath[$path] = [pscustomobject]@{ Path = $path; Base = ''; Ours = ''; Theirs = '' } }
        if ($fields[2] -eq '1') { $byPath[$path].Base = $fields[1] }
        elseif ($fields[2] -eq '2') { $byPath[$path].Ours = $fields[1] }
        elseif ($fields[2] -eq '3') { $byPath[$path].Theirs = $fields[1] }
    }
    return @($byPath.Values)
}

# The bytes of one object of git, as stored: read from git's output stream as bytes, never as text.
function Get-GitBytes([string]$folder, [string]$object) {
    $start = New-Object Diagnostics.ProcessStartInfo 'git'
    $start.Arguments = '-C "' + $folder + '" cat-file blob ' + $object
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.CreateNoWindow = $true
    $process = [Diagnostics.Process]::Start($start)
    $memory = New-Object IO.MemoryStream
    $process.StandardOutput.BaseStream.CopyTo($memory)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "git cat-file blob $object ended with exit code $($process.ExitCode)" }
    return , $memory.ToArray()
}

# A text's lines (without their ends) and whether it starts with a byte order mark.
function Split-TextLines([byte[]]$bytes) {
    $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $skip = 0
    if ($bom) { $skip = 3 }
    $text = (New-Object Text.UTF8Encoding($false)).GetString($bytes, $skip, $bytes.Length - $skip)
    return [pscustomobject]@{ Bom = $bom; Lines = [string[]]($text -split '\r?\n') }
}

# The lines from one place to the one before another, as an array (never PowerShell's range, which counts down).
function Get-LineSlice([string[]]$lines, [int]$from, [int]$to) {
    $slice = New-Object System.Collections.Generic.List[string]
    for ($n = $from; $n -lt $to; $n++) { $slice.Add($lines[$n]) }
    return , $slice.ToArray()
}

# A version of a list file in three parts: the lines up to the list's opening line, the entries (a JSON entry without
# its comma), the lines from the list's end on; $null when the list is not found.
function Get-ListParts([string[]]$lines, $list) {
    $open = -1
    for ($n = 0; $n -lt $lines.Length; $n++) { if ($lines[$n] -match $list.Open) { $open = $n; break } }
    if ($open -lt 0) { return $null }
    $close = -1
    for ($n = $open + 1; $n -lt $lines.Length; $n++) {
        if ($list.Json -and $lines[$n] -match '^\s*\]\s*,?\s*$') { $close = $n; break }
        if (-not $list.Json -and $lines[$n].StartsWith('## ')) { $close = $n; break }
    }
    if ($close -lt 0) {
        if ($list.Json) { return $null }
        $close = $lines.Length
    }
    $entries = Get-LineSlice $lines ($open + 1) $close
    if ($list.Json) { $entries = [string[]]@($entries | ForEach-Object { $_ -replace ',\s*$', '' }) }
    return [pscustomobject]@{ Head = (Get-LineSlice $lines 0 ($open + 1)); Entries = $entries; Tail = (Get-LineSlice $lines $close $lines.Length) }
}

# Of three versions of the lines outside a list: the one side's that changed them, either when both are alike; $null
# when both changed them, differently.
function Select-OneSide([string[]]$baseLines, [string[]]$ourLines, [string[]]$theirLines) {
    $baseText = $baseLines -join "`n"
    $ourText = $ourLines -join "`n"
    $theirText = $theirLines -join "`n"
    if ($ourText -ceq $theirText -or $theirText -ceq $baseText) { return , $ourLines }
    if ($ourText -ceq $baseText) { return , $theirLines }
    return $null
}

# One side's entries against the base's, by their longest common run (the lines alike at both ends set aside first):
# for each base entry whether the side kept it, and the side's own entries in each gap (gap n is before base entry n,
# the last gap after the last).
function Get-Alignment([string[]]$baseEntries, [string[]]$sideEntries) {
    $count = $baseEntries.Length
    $sideCount = $sideEntries.Length
    $kept = New-Object 'bool[]' $count
    $gaps = New-Object 'System.Collections.Generic.List[string][]' ($count + 1)
    for ($g = 0; $g -le $count; $g++) { $gaps[$g] = New-Object System.Collections.Generic.List[string] }
    $front = 0
    while ($front -lt $count -and $front -lt $sideCount -and $baseEntries[$front] -ceq $sideEntries[$front]) { $kept[$front] = $true; $front++ }
    $back = 0
    while ($back -lt ($count - $front) -and $back -lt ($sideCount - $front) -and $baseEntries[$count - 1 - $back] -ceq $sideEntries[$sideCount - 1 - $back]) {
        $kept[$count - 1 - $back] = $true
        $back++
    }
    $rows = $count - $front - $back
    $columns = $sideCount - $front - $back
    $longest = New-Object 'int[,]' ($rows + 1), ($columns + 1)
    for ($i = $rows - 1; $i -ge 0; $i--) {
        for ($j = $columns - 1; $j -ge 0; $j--) {
            if ($baseEntries[$front + $i] -ceq $sideEntries[$front + $j]) { $longest[$i, $j] = $longest[($i + 1), ($j + 1)] + 1 }
            else {
                $down = $longest[($i + 1), $j]
                $across = $longest[$i, ($j + 1)]
                $longest[$i, $j] = [Math]::Max($down, $across)
            }
        }
    }
    $i = 0
    $j = 0
    while ($i -lt $rows -and $j -lt $columns) {
        if ($baseEntries[$front + $i] -ceq $sideEntries[$front + $j]) { $kept[$front + $i] = $true; $i++; $j++ }
        elseif ($longest[($i + 1), $j] -ge $longest[$i, ($j + 1)]) { $i++ }
        else { $gaps[$front + $i].Add($sideEntries[$front + $j]); $j++ }
    }
    while ($j -lt $columns) { $gaps[$front + $rows].Add($sideEntries[$front + $j]); $j++ }
    return [pscustomobject]@{ Kept = $kept; Gaps = $gaps }
}

# The changes of one side, in order: each the base entries From up to To it took out (none when From equals To) and
# the gaps From to To its own entries are in.
function Get-Changes($alignment, [int]$count) {
    $changes = New-Object System.Collections.ArrayList
    $g = 0
    while ($g -le $count) {
        if ($g -lt $count -and -not $alignment.Kept[$g]) {
            $from = $g
            while ($g -lt $count -and -not $alignment.Kept[$g]) { $g++ }
            $to = $g
        } elseif ($alignment.Gaps[$g].Count -gt 0) {
            $from = $g
            $to = $g
        } else {
            $g++
            continue
        }
        $own = New-Object System.Collections.Generic.List[string]
        for ($n = $from; $n -le $to; $n++) { $own.AddRange($alignment.Gaps[$n]) }
        [void]$changes.Add([pscustomobject]@{ From = $from; To = $to; Text = ($own -join "`n") })
        $g = $to + 1
    }
    return , $changes.ToArray()
}

# The entries of both sides joined: an entry either side put in is kept, in the list's own order where both put one
# in at one place; an entry one side took out or changed goes, when the other left it alone; the same change on both
# sides is made once. Reason is set, and nothing joined, when both sides changed or took out one entry differently,
# or one side put an entry in among entries the other changed. An entry put in by the commit brought that is already
# there is not put in twice.
function Join-Entries([string[]]$baseEntries, [string[]]$ourEntries, [string[]]$theirEntries, [bool]$newestFirst) {
    $count = $baseEntries.Length
    $ours = Get-Alignment $baseEntries $ourEntries
    $theirs = Get-Alignment $baseEntries $theirEntries
    $ourChanges = Get-Changes $ours $count
    $theirChanges = Get-Changes $theirs $count
    $skipTheirs = New-Object 'bool[]' ($count + 1)
    foreach ($mine in $ourChanges) {
        foreach ($other in $theirChanges) {
            $inside = ($other.From -eq $other.To -and $mine.From -lt $other.From -and $other.From -lt $mine.To) -or
                ($mine.From -eq $mine.To -and $other.From -lt $mine.From -and $mine.From -lt $other.To)
            if ($inside) { return [pscustomobject]@{ Reason = 'one side put an entry in among entries the other side changed or took out.'; Entries = $null; Counts = '' } }
            $overlap = $mine.From -lt $other.To -and $other.From -lt $mine.To
            if (-not $overlap) { continue }
            if ($mine.From -eq $other.From -and $mine.To -eq $other.To -and $mine.Text -ceq $other.Text) {
                for ($n = $other.From; $n -le $other.To; $n++) { $skipTheirs[$n] = $true }
                continue
            }
            return [pscustomobject]@{ Reason = 'both sides changed or took out the same entry, differently.'; Entries = $null; Counts = '' }
        }
    }
    $joined = New-Object System.Collections.Generic.List[string]
    $fromTheirs = New-Object System.Collections.Generic.List[bool]
    for ($g = 0; $g -le $count; $g++) {
        $ourGap = @($ours.Gaps[$g] | ForEach-Object { [pscustomobject]@{ Text = $_; Theirs = $false } })
        $theirGap = @()
        if (-not $skipTheirs[$g]) { $theirGap = @($theirs.Gaps[$g] | ForEach-Object { [pscustomobject]@{ Text = $_; Theirs = $true } }) }
        $inOrder = $ourGap + $theirGap
        if ($newestFirst) { $inOrder = $theirGap + $ourGap }
        foreach ($one in $inOrder) { $joined.Add($one.Text); $fromTheirs.Add($one.Theirs) }
        if ($g -lt $count -and $ours.Kept[$g] -and $theirs.Kept[$g]) { $joined.Add($baseEntries[$g]); $fromTheirs.Add($false) }
    }
    # An entry the commit brought that this side holds already stays once.
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    for ($n = 0; $n -lt $joined.Count; $n++) { if (-not $fromTheirs[$n] -and $joined[$n].Trim()) { [void]$seen.Add($joined[$n]) } }
    $result = New-Object System.Collections.Generic.List[string]
    $newHere = @($ourEntries | Where-Object { $_.Trim() -and $baseEntries -cnotcontains $_ }).Count
    $newThere = 0
    for ($n = 0; $n -lt $joined.Count; $n++) {
        if ($fromTheirs[$n] -and $joined[$n].Trim()) {
            if (-not $seen.Add($joined[$n])) { continue }
            $newThere++
        }
        $result.Add($joined[$n])
    }
    $gone = @($baseEntries | Where-Object { $_.Trim() -and $result -cnotcontains $_ }).Count
    $counts = "$newHere new here, $newThere new from the work brought"
    if ($gone -gt 0) { $counts += ", $gone taken out" }
    return [pscustomobject]@{ Reason = ''; Entries = $result.ToArray(); Counts = $counts }
}

# One list file left unmerged, settled: the three versions read from git, joined (Join-Entries), the result written
# with this checkout's line ends and checked (a JSON file must read). Reason is set, and nothing written, when it
# cannot be settled so.
function New-Refusal([string]$why) {
    return [pscustomobject]@{ Reason = $why; Counts = '' }
}

function Merge-EntryFile($file, $list) {
    if (-not $file.Base -or -not $file.Ours -or -not $file.Theirs) { return (New-Refusal 'one side took the file out, or both made it.') }
    try {
        $baseText = Split-TextLines (Get-GitBytes $root $file.Base)
        $ourText = Split-TextLines (Get-GitBytes $root $file.Ours)
        $theirText = Split-TextLines (Get-GitBytes $root $file.Theirs)
    } catch { return (New-Refusal "its versions could not be read ($($_.Exception.Message)).") }
    $baseParts = Get-ListParts $baseText.Lines $list
    $ourParts = Get-ListParts $ourText.Lines $list
    $theirParts = Get-ListParts $theirText.Lines $list
    if ($null -eq $baseParts -or $null -eq $ourParts -or $null -eq $theirParts) { return (New-Refusal 'its list is not where it was in every version.') }
    $head = Select-OneSide $baseParts.Head $ourParts.Head $theirParts.Head
    $tail = Select-OneSide $baseParts.Tail $ourParts.Tail $theirParts.Tail
    if ($null -eq $head -or $null -eq $tail) { return (New-Refusal 'both sides changed the lines around the list, differently.') }
    $joined = Join-Entries $baseParts.Entries $ourParts.Entries $theirParts.Entries $list.NewestFirst
    if ($joined.Reason) { return (New-Refusal $joined.Reason) }
    $entries = @($joined.Entries)
    if ($list.Json) {
        $withCommas = New-Object System.Collections.Generic.List[string]
        for ($n = 0; $n -lt $entries.Count; $n++) {
            if ($n -lt $entries.Count - 1) { $withCommas.Add($entries[$n] + ',') } else { $withCommas.Add($entries[$n]) }
        }
        $entries = $withCommas.ToArray()
    }
    $full = Join-Path $root ($file.Path -replace '/', '\')
    $newline = "`n"
    if ((Test-Path -LiteralPath $full) -and [IO.File]::ReadAllText($full).Contains("`r`n")) { $newline = "`r`n" }
    $text = (@($head) + @($entries) + @($tail)) -join $newline
    if ($list.Json) {
        try { $null = $text | ConvertFrom-Json -ErrorAction Stop } catch { return (New-Refusal 'the joined list does not read as JSON.') }
    }
    $body = (New-Object Text.UTF8Encoding($false)).GetBytes($text)
    if ($ourText.Bom) { $body = [byte[]]@(0xEF, 0xBB, 0xBF) + $body }
    [IO.File]::WriteAllBytes($full, $body)
    return [pscustomobject]@{ Reason = ''; Counts = $joined.Counts }
}

# The files a run of the windows writes, settled by taking this checkout's version (the header says why), and the apps
# whose window runs are owed for them, gathered over every commit brought ('?' when the apps of a file could not be
# told).
$runWritten = @('docs/axKit/window-commands.json', 'docs/axKit/workflow-graph.json')
$owedApps = New-Object 'System.Collections.Generic.SortedSet[string]' ([StringComparer]::Ordinal)
$owedFiles = New-Object System.Collections.Generic.List[string]

# Each app's part of one version of such a file, as text: every element with an "app" of every list at the file's
# top (the inventory's apps; the graph's apps and nodes), as JSON. An empty table for no version; an error when it
# does not read.
function Get-AppParts([string]$object) {
    $parts = @{}
    if (-not $object) { return $parts }
    $text = (Split-TextLines (Get-GitBytes $root $object)).Lines -join "`n"
    $document = $text | ConvertFrom-Json -ErrorAction Stop
    foreach ($property in $document.PSObject.Properties) {
        foreach ($element in @($property.Value)) {
            if ($null -eq $element -or $element -is [string] -or $element -is [ValueType]) { continue }
            if (-not $element.PSObject.Properties['app']) { continue }
            $app = [string]$element.app
            if (-not $app) { continue }
            $part = $property.Name + ': ' + ($element | ConvertTo-Json -Depth 40 -Compress)
            if ($parts.ContainsKey($app)) { $parts[$app] += "`n" + $part } else { $parts[$app] = $part }
        }
    }
    return $parts
}

# One file a run of the windows writes, left unmerged: this checkout's version taken and staged, and the apps whose
# runs are owed added to the list. Reason is set, and nothing changed, when this checkout has no version of it.
function Use-OwnVersion($file, [string]$commit) {
    if (-not $file.Ours) { return (New-Refusal 'this checkout has no version of it, and a run of the windows writes it.') }
    try {
        $before = Get-AppParts $file.Base
        $after = Get-AppParts $file.Theirs
        foreach ($app in @(@($before.Keys) + @($after.Keys) | Select-Object -Unique)) {
            if ([string]$before[$app] -cne [string]$after[$app]) { [void]$owedApps.Add($app) }
        }
    } catch { [void]$owedApps.Add('?') }
    foreach ($path in @(& git -C $root -c core.quotepath=false diff-tree --no-commit-id --name-only -r $commit -- tests/scripts)) {
        $parts = ([string]$path).Trim() -split '/'
        if ($parts.Count -ge 4) { [void]$owedApps.Add($parts[2]) }
    }
    & git -C $root checkout --ours -- $file.Path
    if ($LASTEXITCODE -ne 0) { return (New-Refusal "git could not take this checkout's version (exit code $LASTEXITCODE).") }
    & git -C $root add -- $file.Path
    if (-not $owedFiles.Contains($file.Path)) { $owedFiles.Add($file.Path) }
    return [pscustomobject]@{ Reason = ''; Counts = '' }
}

# The window runs owed for the files settled so, in one line with the command that gives their rows again.
function Write-OwedRuns {
    if ($owedFiles.Count -eq 0) { return }
    $apps = @($owedApps | Where-Object { $_ -ne '?' })
    $folders = @($apps | Where-Object { Test-Path -LiteralPath (Join-Path $root "tests\scripts\$_") -PathType Container } | ForEach-Object { "tests\scripts\$_" })
    $which = if ($apps.Count -gt 0) { 'of ' + ($apps -join ', ') } else { 'of the work brought' }
    if ($owedApps.Contains('?')) { $which += ' (and of apps that could not be told: a version of the file does not read)' }
    $command = '.\tools\run-scripts.ps1 <the scripts of the work brought> -Inventory write'
    if ($folders.Count -gt 0 -and -not $owedApps.Contains('?')) { $command = '.\tools\run-scripts.ps1 ' + ($folders -join ' ') + ' -Inventory write' }
    Write-Host ("Owed: the window runs $which, since this checkout's " + ($owedFiles -join ' and ') + " was kept: $command, then .\tools\workflows.ps1, and commit what they write.")
}

# A builder's time, from the making of its worktree to the end of this bring, as one line of the log of times (the
# header says why). Only where the helpers are beside this script, and nothing here may change the bring's answer.
function Write-BuilderTime([bool]$passed) {
    try {
        $helpers = @('siblings.ps1', 'work-folders.ps1', 'time-log.ps1')
        foreach ($helper in $helpers) { if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $helper))) { return } }
        $gitFolder = [string](@(& git -C $wt rev-parse --absolute-git-dir 2>$null))[0]
        $started = $null
        if ($gitFolder -and (Test-Path -LiteralPath $gitFolder -PathType Container)) { $started = [IO.Directory]::GetCreationTime($gitFolder) }
        elseif (Test-Path -LiteralPath $wt -PathType Container) { $started = [IO.Directory]::GetCreationTime($wt) }
        if ($null -eq $started) { return }
        foreach ($helper in $helpers) { . (Join-Path $PSScriptRoot $helper) }
        $what = $name
        if ($Item.Trim()) { $what = $Item.Trim() }
        Write-TimeLine 'builder' $what $started $passed
    } catch { }
}

# The record of what was brought, one line in git's own folder of this checkout (the header says why). Only where
# its helpers are beside this script, and nothing here may change the bring's answer.
function Write-BroughtRecord([bool]$settledHere) {
    try {
        $helpers = @('tracking-lines.ps1', 'bring-record.ps1')
        foreach ($helper in $helpers) { if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $helper))) { return } }
        foreach ($helper in $helpers) { . (Join-Path $PSScriptRoot $helper) }
        Write-BroughtLine $root $name $base $wtHead $Item $settledHere
    } catch { }
}

# The notes' limit as tests\AxKit.Tests\NotesTests.cs has it, read from the test's source and never typed
# again here: AtMost (its constant NotesAtMost), and Rules, the files that count (each a top folder, a folder name
# the file must be in or '', and a name pattern); Why says what could not be read.
function Read-NotesLimit {
    $source = Join-Path $root 'tests\AxKit.Tests\NotesTests.cs'
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { return [pscustomobject]@{ Why = 'tests\AxKit.Tests\NotesTests.cs is not there'; AtMost = 0; Rules = @() } }
    $text = [IO.File]::ReadAllText($source)
    $constant = [regex]::Match($text, 'const\s+int\s+NotesAtMost\s*=\s*([0-9][0-9\s\*]*);')
    if (-not $constant.Success) { return [pscustomobject]@{ Why = 'its constant NotesAtMost does not read in tests\AxKit.Tests\NotesTests.cs'; AtMost = 0; Rules = @() } }
    $atMost = 1
    foreach ($factor in ($constant.Groups[1].Value -split '\*')) { $atMost *= [int]$factor.Trim() }
    $rules = @()
    $method = [regex]::Match($text, '(?s)void\s+The_notes_stay_small_enough_to_hold\(\).*?Assert\.')
    if ($method.Success) {
        $body = $method.Value
        foreach ($found in [regex]::Matches($body, 'Directory\.GetFiles\(Path\.Combine\(root,\s*"([^"]+)"\),\s*"([^"]+)",\s*SearchOption\.AllDirectories\)')) {
            $rules += [pscustomobject]@{ Top = $found.Groups[1].Value; Folder = ''; Pattern = $found.Groups[2].Value }
        }
        foreach ($found in [regex]::Matches($body, 'Directory\.GetDirectories\(Path\.Combine\(root,\s*"([^"]+)"\),\s*"([^"]+)",\s*SearchOption\.AllDirectories\)\.SelectMany\(\w+\s*=>\s*Directory\.GetFiles\(\w+,\s*"([^"]+)"\)\)')) {
            $rules += [pscustomobject]@{ Top = $found.Groups[1].Value; Folder = $found.Groups[2].Value; Pattern = $found.Groups[3].Value }
        }
    }
    if ($rules.Count -eq 0) { return [pscustomobject]@{ Why = 'which files count does not read in tests\AxKit.Tests\NotesTests.cs (The_notes_stay_small_enough_to_hold)'; AtMost = $atMost; Rules = @() } }
    return [pscustomobject]@{ Why = ''; AtMost = $atMost; Rules = $rules }
}

# Whether a path (forward slashes, from the repository's top) is a notes file by the rules NotesTests reads.
function Test-NotesPath([string]$path, $rules) {
    $parts = $path -split '/'
    if ($parts.Count -lt 2) { return $false }
    foreach ($rule in @($rules)) {
        if ($parts[0] -ine $rule.Top) { continue }
        if ($parts[-1] -notlike $rule.Pattern) { continue }
        if (-not $rule.Folder) { return $true }
        if ($parts.Count -ge 3 -and $parts[-2] -like $rule.Folder) { return $true }
    }
    return $false
}

# A window script's number as its folder has it, '' for another file: 19 of 19-name.txt, 3b of 03b-name.txt.
function Get-ScriptNumber([string]$path) {
    $found = [regex]::Match($path, '^tests/scripts/[^/]+/0*(\d+)([a-z]?)-[^/]*\.txt$', [Text.RegularExpressions.RegexOptions]::IgnoreCase)
    if (-not $found.Success) { return '' }
    return ($found.Groups[1].Value + $found.Groups[2].Value.ToLowerInvariant())
}

# What the commit step will meet, said before it: the notes files the work brought changed, each against the limit of
# NotesTests, and each window script it added whose number another script of its folder has. $changed and $added are
# the paths the work changed and added, $readFrom the folder whose files are measured (this checkout after a bring,
# the worktree for -Look). Nothing here changes the exit code; nothing is said when there is nothing to say.
function Write-CommitMeets([string[]]$changed, [string[]]$added, [string]$readFrom) {
    $lines = New-Object System.Collections.Generic.List[string]
    try {
        $limit = Read-NotesLimit
        if ($limit.Why) {
            if (@($changed | Where-Object { $_ -like '*.md' }).Count -gt 0) { $lines.Add("Notes not measured: $($limit.Why); the limit is NotesTests' own.") }
        } else {
            foreach ($path in @(Sort-Ordinal @($changed | Where-Object { Test-NotesPath $_ $limit.Rules }))) {
                $full = Join-Path $readFrom ($path -replace '/', '\')
                if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { continue }
                $bytes = [IO.File]::ReadAllBytes($full)
                # Without carriage returns, as NotesTests measures: the same on a checkout with either line end.
                $length = $bytes.LongLength
                foreach ($byte in $bytes) { if ($byte -eq 13) { $length-- } }
                if ($length -gt $limit.AtMost) { $lines.Add("Notes over the limit: $path is $length bytes, at most $($limit.AtMost) (NotesTests): split it by kind into a notes folder under a short index before the commit.") }
                else { $lines.Add("Notes under the limit: $path is $length bytes, $($limit.AtMost - $length) left of $($limit.AtMost) (NotesTests).") }
            }
        }
    } catch { $lines.Add("Notes not measured: $($_.Exception.Message)") }
    try {
        $said = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
        foreach ($path in @(Sort-Ordinal @($added | Where-Object { Get-ScriptNumber $_ }))) {
            $number = Get-ScriptNumber $path
            $folder = $path.Substring(0, $path.LastIndexOf('/'))
            $leaf = $path.Substring($path.LastIndexOf('/') + 1)
            $names = @()
            $onDisk = Join-Path $root ($folder -replace '/', '\')
            if (Test-Path -LiteralPath $onDisk -PathType Container) { $names += @(Get-ChildItem -LiteralPath $onDisk -File | ForEach-Object { $_.Name }) }
            $names += @($added | Where-Object { $_.StartsWith($folder + '/', [StringComparison]::OrdinalIgnoreCase) -and $_.IndexOf('/', $folder.Length + 1) -lt 0 } | ForEach-Object { $_.Substring($folder.Length + 1) })
            foreach ($other in @(Sort-Ordinal @($names | Select-Object -Unique))) {
                if ($other -ieq $leaf -or (Get-ScriptNumber "$folder/$other") -ne $number) { continue }
                $pair = @(Sort-Ordinal @($leaf, $other))
                if (-not $said.Add($folder + '/' + ($pair -join '|'))) { continue }
                $whose = @($pair | ForEach-Object { if (@($added) -icontains "$folder/$_") { "$_ (brought)" } else { "$_ (here)" } })
                $lines.Add("Window scripts with one number in ${folder}: $($whose -join ' and ') both have $number; renumber the one brought before the commit.")
            }
        }
    } catch { $lines.Add("Window scripts not compared: $($_.Exception.Message)") }
    if ($lines.Count -eq 0) { return }
    Write-Host 'What the commit will meet:'
    foreach ($text in $lines) { Write-Host "  $text" }
}

# The paths a worktree added and has not committed, from git status: untracked, or staged as added.
function Get-UncommittedAdded([string]$folder) {
    $paths = New-Object System.Collections.ArrayList
    foreach ($line in @(& git -C $folder -c core.quotepath=false status --porcelain --untracked-files=all)) {
        $text = [string]$line
        if ($text.Length -lt 4) { continue }
        if (-not ($text.StartsWith('??') -or $text[0] -eq 'A')) { continue }
        $clean = $text.Substring(3).Trim()
        if ($clean.Length -ge 2 -and $clean.StartsWith('"') -and $clean.EndsWith('"')) { $clean = $clean.Substring(1, $clean.Length - 2) }
        if ($clean) { [void]$paths.Add($clean) }
    }
    return $paths.ToArray()
}

# The paths of this checkout that differ from what is staged, and those git does not track.
function Get-WorkingChanges {
    $changed = @(& git -C $root -c core.quotepath=false diff --name-only | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    $new = @(& git -C $root -c core.quotepath=false ls-files --others --exclude-standard | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    return [pscustomobject]@{ Changed = $changed; New = $new }
}

# The files left unmerged that are not lists, judged and settled by the one script that knows which files are
# written by a script, tools\pages.ps1: it writes every page again from the sources as they now stand, the
# conflicts' marks left in place. A file it wrote over, without a mark left, is a page, and is staged as written;
# a file it did not write is a file kept by hand, and then nothing it wrote stays: each conflicted file gets its
# marks back and every other file it changed is put back as staged. Ran says whether the script ran; NotSettled the
# lines that name what is not settled.
function Write-PagesOver($pendingFiles) {
    $pendingFiles = @($pendingFiles)
    $lines = @()
    $pagesScript = Join-Path $root 'tools\pages.ps1'
    if (-not (Test-Path -LiteralPath $pagesScript)) {
        foreach ($file in $pendingFiles) { $lines += "Not settled: $($file.Path): there is no tools\pages.ps1 to say whether a script writes it." }
        return [pscustomobject]@{ Ran = $false; NotSettled = $lines }
    }
    $markedBytes = @{}
    foreach ($file in $pendingFiles) {
        $full = Join-Path $root ($file.Path -replace '/', '\')
        if (-not $file.Base -or -not $file.Ours -or -not $file.Theirs) { $lines += "Not settled: $($file.Path): one side took the file out, or both made it." }
        elseif (Test-Path -LiteralPath $full -PathType Leaf) { $markedBytes[$file.Path] = [IO.File]::ReadAllBytes($full) }
        else { $lines += "Not settled: $($file.Path): left as git left it." }
    }
    if ($lines.Count -gt 0) {
        foreach ($file in $pendingFiles) { if (-not (@($lines) -match [regex]::Escape(": $($file.Path):"))) { $lines += "Not settled: $($file.Path): left as git left it." } }
        return [pscustomobject]@{ Ran = $false; NotSettled = $lines }
    }
    $pendingPaths = @($pendingFiles | ForEach-Object { $_.Path })
    $before = Get-WorkingChanges
    if ($pendingFiles.Count -gt 0) { Write-Host "Conflicts in $($pendingFiles.Count) file(s) that are no list: tools\pages.ps1 writes every page again now, which takes some minutes." }
    $shell = [Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
    $said = @(& $shell -NoProfile -ExecutionPolicy Bypass -File $pagesScript 2>&1 | ForEach-Object { "$_" })
    $pagesCode = $LASTEXITCODE
    $after = Get-WorkingChanges
    $changedNow = @($after.Changed | Where-Object { $before.Changed -notcontains $_ -and $pendingPaths -notcontains $_ })
    $newNow = @($after.New | Where-Object { $before.New -notcontains $_ })
    foreach ($file in $pendingFiles) {
        $full = Join-Path $root ($file.Path -replace '/', '\')
        $written = $false
        if ($pagesCode -eq 0 -and (Test-Path -LiteralPath $full -PathType Leaf)) {
            $bytes = [IO.File]::ReadAllBytes($full)
            $text = (New-Object Text.UTF8Encoding($false)).GetString($bytes)
            $same = [Convert]::ToBase64String($bytes) -ceq [Convert]::ToBase64String($markedBytes[$file.Path])
            $written = (-not $same) -and ($text -notmatch '(?m)^(<<<<<<<|>>>>>>>) ')
        }
        if (-not $written) {
            if ($pagesCode -ne 0) { $lines += "Not settled: $($file.Path): tools\pages.ps1 failed, so it cannot say whether a script writes it." }
            else { $lines += "Not settled: $($file.Path): tools\pages.ps1 does not write it." }
        }
    }
    if ($pagesCode -ne 0 -and $pendingFiles.Count -eq 0) { $lines += 'The pages were not written again: tools\pages.ps1 failed.' }
    if ($lines.Count -gt 0) {
        # A page written from a file still in conflict is not true: every conflicted file gets its marks back, and
        # what else the script changed is put back as staged.
        foreach ($file in $pendingFiles) {
            $full = Join-Path $root ($file.Path -replace '/', '\')
            if (-not (@($lines) -match [regex]::Escape(": $($file.Path):"))) { $lines += "Not settled: $($file.Path): a page, but written from a file not settled; take either side, and the commit step's -Pages writes it again." }
            [IO.File]::WriteAllBytes($full, $markedBytes[$file.Path])
        }
        if ($changedNow.Count -gt 0) { & git -C $root checkout-index -f -q -- @changedNow }
        foreach ($path in $newNow) { Remove-Item -LiteralPath (Join-Path $root ($path -replace '/', '\')) -Force -ErrorAction SilentlyContinue }
        if ($pagesCode -ne 0) {
            Write-Host 'tools\pages.ps1 failed; its last lines:'
            foreach ($said_line in ($said | Select-Object -Last 6)) { Write-Host "  $said_line" }
        }
        return [pscustomobject]@{ Ran = $true; NotSettled = $lines }
    }
    $toStage = @($pendingPaths) + @($changedNow) + @($newNow)
    if ($toStage.Count -gt 0) { & git -C $root add -A -- @toStage }
    foreach ($path in $pendingPaths) { Write-Host "Settled: $path, written again by tools\pages.ps1 from what both sides give." }
    foreach ($path in @(Sort-Ordinal (@($changedNow) + @($newNow)))) { Write-Host "Written again by tools\pages.ps1 as well: $path." }
    return [pscustomobject]@{ Ran = $true; NotSettled = @() }
}

# The generated pages, as tools\pages.ps1 -Written names them (the one list of them), each a regular expression of a
# path from the repository's top: "*" any name within one folder. Asked once, when a conflict needs it; none when the
# script is not there or does not answer.
$pagePatterns = $null
function Get-PagePatterns {
    if ($null -ne $script:pagePatterns) { return $script:pagePatterns }
    $script:pagePatterns = @()
    $pagesScript = Join-Path $root 'tools\pages.ps1'
    if (-not (Test-Path -LiteralPath $pagesScript)) { return $script:pagePatterns }
    $shell = [Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
    $said = @(& $shell -NoProfile -ExecutionPolicy Bypass -File $pagesScript -Written 2>$null | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    if ($LASTEXITCODE -ne 0) { return $script:pagePatterns }
    $script:pagePatterns = @($said | ForEach-Object { '^' + ([regex]::Escape($_) -replace '\\\*', '[^/]*') + '$' })
    return $script:pagePatterns
}

function Test-GeneratedPage([string]$path) {
    foreach ($pattern in @(Get-PagePatterns)) {
        if ([regex]::IsMatch($path, $pattern, [Text.RegularExpressions.RegexOptions]::IgnoreCase)) { return $true }
    }
    return $false
}

# A generated page in conflict: this checkout's version taken and staged, before anything is asked of pages.ps1 (a page
# with conflict marks, a JSON page above all, made pages.ps1 fail and every file "not settled", 2026-12-22). The pages
# are written again from the sources once every other conflict is settled, here or by the commit step's -Pages.
function Use-OwnPage($file) {
    if (-not $file.Ours) { return $false }
    & git -C $root checkout --ours -- $file.Path 2>$null | Out-Null
    if ($LASTEXITCODE -ne 0) { return $false }
    & git -C $root add -- $file.Path 2>$null | Out-Null
    return ($LASTEXITCODE -eq 0)
}

# Why a document is never merged phrase by phrase, or '' (the phase's reading of 2026-12-22): a statement of the
# repository to the world (PRIVACY.md, SECURITY.md, a LICENSE file, by name in any folder), the root CLAUDE.md, and
# any file the guard's table keeps (Test-KeptPath): a join of phrases no person read must never stand there.
function Get-StatementWhy([string]$path, $entries) {
    $leaf = ($path -split '/')[-1]
    if ($leaf -ieq 'PRIVACY.md' -or $leaf -ieq 'SECURITY.md' -or $leaf -ilike 'LICENSE*') { return 'a statement of the repository' }
    if ($path -ieq 'CLAUDE.md') { return 'the root CLAUDE.md' }
    $hit = Test-KeptPath $path $entries
    if ($hit) { return "a file the guard keeps, $($hit.Kind) ($($hit.Row))" }
    return ''
}

# A document in conflict inside a paragraph written as one long line (a SPEC.md, a CLAUDE.md): the three versions split
# into phrases after "; ", ", ", ". " and ": ", merged by git merge-file, joined again, with this checkout's line ends
# and byte order mark (2026-12-22: settled so by hand, phrase by phrase). True when the merge met no conflict and the
# file is written and staged: '' then; otherwise why not, with the file left as git left it.
function Merge-Phrases($file) {
    if (-not $file.Base -or -not $file.Ours -or -not $file.Theirs) { return 'one side took the file out, or both made it' }
    $mark = [string][char]1
    try {
        $versions = @($file.Ours, $file.Base, $file.Theirs | ForEach-Object { Split-TextLines (Get-GitBytes $root $_) })
    } catch { return 'its versions could not be read' }
    $texts = @($versions | ForEach-Object { $_.Lines -join "`n" })
    if (@($texts | Where-Object { $_.Contains($mark) }).Count -gt 0) { return 'it holds the character the split marks with' }
    $folder = Join-Path ([IO.Path]::GetTempPath()) ('axkit-bring-phrases-' + [Guid]::NewGuid().ToString('N').Substring(0, 12))
    [void][IO.Directory]::CreateDirectory($folder)
    try {
        $names = @('ours.md', 'base.md', 'theirs.md')
        $utf8 = New-Object Text.UTF8Encoding($false)
        for ($n = 0; $n -lt 3; $n++) {
            $split = [regex]::Replace($texts[$n], '([;,.:] )', ('$1' + $mark + "`n"))
            [IO.File]::WriteAllText((Join-Path $folder $names[$n]), $split, $utf8)
        }
        & git merge-file -q (Join-Path $folder 'ours.md') (Join-Path $folder 'base.md') (Join-Path $folder 'theirs.md') 2>$null | Out-Null
        if ($LASTEXITCODE -ne 0) { return 'both sides changed the same phrase' }
        $merged = [IO.File]::ReadAllText((Join-Path $folder 'ours.md'), $utf8).Replace($mark + "`n", '')
        if ($merged.Contains($mark)) { return 'the phrases did not join again' }
        $full = Join-Path $root ($file.Path -replace '/', '\')
        $own = [IO.File]::ReadAllBytes($full)
        if ((New-Object Text.UTF8Encoding($false)).GetString($own).Contains("`r`n")) { $merged = $merged.Replace("`n", "`r`n") }
        $body = $utf8.GetBytes($merged)
        if ($versions[0].Bom) { $body = [byte[]]@(0xEF, 0xBB, 0xBF) + $body }
        [IO.File]::WriteAllBytes($full, $body)
        & git -C $root add -- $file.Path | Out-Null
        if ($LASTEXITCODE -ne 0) { return "git add ended with exit code $LASTEXITCODE" }
        return ''
    } finally {
        Remove-Item -LiteralPath $folder -Recurse -Force -ErrorAction SilentlyContinue
    }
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
    $addedThere = @(@(& git -C $wt -c core.quotepath=false diff --name-only --diff-filter=A $base HEAD | ForEach-Object { ([string]$_).Trim() }) + @(Get-UncommittedAdded $wt) |
        Where-Object { $_ -and -not (Test-KeptPath $_ $entries) } | Select-Object -Unique)
    Write-CommitMeets $all $addedThere $wt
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

# --- 8. The commits since the base, one after the other, staged here and not committed; a conflict settled where
# the header says it may be.
$brought = 0
$commits = @(@(& git -C $wt rev-list --reverse "$base..$wtHead") | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
$pagesRunAt = -1
for ($at = 0; $at -lt $commits.Count; $at++) {
    $commit = $commits[$at]
    # A range of one commit, not the commit alone: git keeps its note of the pick only for a range, and that note is
    # what git cherry-pick --abort takes back when the bring stops.
    $said = @(& git -C $root cherry-pick -n "$commit~1..$commit" 2>&1 | ForEach-Object { "$_" })
    $code = $LASTEXITCODE
    if ($code -eq 0) { continue }
    $unmerged = @(Get-UnmergedStages $root)
    if ($unmerged.Count -eq 0) {
        foreach ($said_line in ($said | Select-Object -Last 8)) { Write-Host $said_line }
        Write-Host 'The checkout is left as git left it: settle the conflicts and commit with commit.ps1, or `git cherry-pick --abort`.'
        exit 1
    }
    $notSettled = @()
    $pending = @()
    foreach ($file in $unmerged) {
        if ($runWritten -icontains $file.Path) {
            $own = Use-OwnVersion $file $commit
            if ($own.Reason) { $notSettled += "Not settled: $($file.Path): $($own.Reason)"; continue }
            Write-Host "Settled: $($file.Path), this checkout's taken whole: a run of the windows writes it, never a join of its text."
            continue
        }
        $list = @($entryLists | Where-Object { $_.Path -ieq $file.Path })
        if ($list.Count -eq 0) { $pending += $file; continue }
        $merged = Merge-EntryFile $file $list[0]
        if ($merged.Reason) { $notSettled += "Not settled: $($file.Path): $($merged.Reason)"; continue }
        & git -C $root add -- $file.Path
        Write-Host "Settled: $($file.Path), the entries of both sides kept ($($merged.Counts))."
    }
    # The generated pages first, this checkout's taken; then a document merged phrase by phrase; what is left is asked
    # of tools\pages.ps1, which also writes the pages taken again once nothing else is in conflict.
    $pagesTaken = 0
    $left = @()
    foreach ($file in $pending) {
        if ((Test-GeneratedPage $file.Path) -and (Use-OwnPage $file)) {
            Write-Host "Settled: $($file.Path), a generated page: this checkout's taken, and the pages are written again from the sources (here, or by the commit step's -Pages)."
            $pagesTaken++
            continue
        }
        $statement = Get-StatementWhy $file.Path $entries
        if ($file.Path -like '*.md' -and $statement) {
            # No script writes such a file, so no run of the pages is asked: it is not settled, as git left it.
            $notSettled += "Not settled: $($file.Path): $statement, never merged phrase by phrase: left as git left it, for a person."
            continue
        } elseif ($file.Path -like '*.md') {
            $why = Merge-Phrases $file
            if (-not $why) {
                Write-Host "Settled: $($file.Path), merged phrase by phrase (the three versions split after '; ', ', ', '. ' and ': '): both sides changed one long line."
                continue
            }
            Write-Host "Not merged phrase by phrase: $($file.Path): $why."
        }
        $left += $file
    }
    $pending = $left
    if ($notSettled.Count -eq 0 -and $pending.Count -gt 0) {
        $written = Write-PagesOver $pending
        $notSettled += @($written.NotSettled)
        if ($written.Ran) { $pagesRunAt = $at }
    } elseif ($notSettled.Count -eq 0 -and $pagesTaken -gt 0) {
        # Only pages were in conflict, each settled: written again now, and a failure here stops nothing.
        $written = Write-PagesOver @()
        foreach ($text in @($written.NotSettled)) { Write-Host $text }
        if (@($written.NotSettled).Count -gt 0) { Write-Host 'The commit step''s -Pages writes the pages again and names what fails.' }
        if ($written.Ran) { $pagesRunAt = $at }
    } else {
        foreach ($file in $pending) { $notSettled += "Not settled: $($file.Path): left as git left it." }
    }
    if ($notSettled.Count -gt 0) {
        foreach ($text in $notSettled) { Write-Host $text }
        $later = $commits.Count - $at - 1
        if ($later -gt 0) {
            Write-Host "Not brought yet: the $later later commit(s) of $name. Once these are settled: git cherry-pick --quit, then git cherry-pick -n $commit..$wtHead."
        }
        Write-Host 'The rest is left as git left it: settle the files named and commit with commit.ps1, or `git cherry-pick --abort`, which takes back all that was brought.'
        Write-OwedRuns
        Write-BuilderTime $false
        Write-BroughtRecord $false
        exit 1
    }
    # Every conflict of this commit is settled: git's note of the pick goes, and the next commit follows.
    & git -C $root cherry-pick --quit
}

# The pages were written while a commit came after: they are written again from what all of them give.
if ($pagesRunAt -ge 0 -and $pagesRunAt -lt $commits.Count - 1) {
    $again = Write-PagesOver @()
    foreach ($text in @($again.NotSettled)) { Write-Host $text }
    if (@($again.NotSettled).Count -gt 0) { Write-Host 'The commit step''s -Pages writes the pages again and names what fails.' }
}
if ($commits.Count -gt 0) { $brought = @(& git -C $root diff --cached --name-only).Count }

# No note of a pick is left behind.
$gitFolder = [string](@(& git -C $root rev-parse --absolute-git-dir))[0]
if ($gitFolder -and ((Test-Path -LiteralPath (Join-Path $gitFolder 'CHERRY_PICK_HEAD')) -or (Test-Path -LiteralPath (Join-Path $gitFolder 'sequencer')))) {
    & git -C $root cherry-pick --quit
}

# --- 9. The page.
if ($brought -gt 0) { Write-Host "Brought from ${name}: $brought path(s), staged and not committed here." }
else { Write-Host "Nothing to bring from $name." }
Write-OwedRuns
if ($commits.Count -gt 0) {
    $changedThere = @(& git -C $wt -c core.quotepath=false diff --name-only $base $wtHead | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    $addedThere = @(& git -C $wt -c core.quotepath=false diff --name-only --diff-filter=A $base $wtHead | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
    Write-CommitMeets $changedThere $addedThere $root
}
Write-LeftOut $wt
if ($commits.Count -gt 0) {
    Write-BuilderTime $true
    Write-BroughtRecord $true
}
exit 0
