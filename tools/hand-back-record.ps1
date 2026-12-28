<#
.SYNOPSIS
  The hand-back record: where tools\hand-back.ps1 writes a builder's verdict, the state of its worktree it was given
  for, and Test-HandBack, which says whether a worktree's record is there, ok and still its state now.

.DESCRIPTION
  Dot-source it after tools\ordinal.ps1. The script stays ASCII.

  A builder hands its work back with tools\hand-back.ps1, which holds the conditions of the moment "hand-back" (the
  tooling plan of 2026-12-25, section 2) and writes one record. The next moment (the bring, tools\bring.ps1; the hook
  that keeps a builder from stopping) refuses without it. The record is a file outside the worktree and outside git,
  %TEMP%\axkit-work\hand-back\<worktree>.json, <worktree> the name of the worktree's folder:
    {"unit": "<the unit's name>", "worktree": "<the folder's name>", "base": "<the commit the work stood on>",
     "head": "<the worktree's commit>", "state": "<SHA-256 of the worktree's state>", "at": "<the time>",
     "verdict": "ok" or "refused", "tries": <the hand-back runs of this worktree for this unit, this one included>,
     "checks": [{"id": "pages", "ok": true, "file": "<its output>"}, ...],
     "report": "<the report file>", "passedRuns": "<the folder the passed test runs were read from>"}
  The state is the SHA-256 of what git says of the worktree: git status --porcelain (untracked files listed one by
  one), git diff HEAD, and, since git diff leaves them out, each untracked file's path and bytes, in ordinal order.
  Two states are equal when nothing of the worktree changed but what git ignores.

  Get-HandBackFolder [<folder>]       the records' folder: the folder given, else %TEMP%\axkit-work\hand-back.
  Get-HandBackPath <worktree> [<f>]   the record of a worktree (its folder's path).
  Get-WorktreeState <worktree>        the state's SHA-256, as lower-case hexadecimal.
  Get-WorktreeHead <worktree>         the commit the worktree stands on.
  Write-HandBackRecord <path> <rec>   writes a record (an ordered table of the fields above) as JSON.
  Test-HandBack <worktree> [<f>]      Ok, Why, Condition and Record: ok only when the record is there, reads, says ok,
                                      read its passed test runs from the records' own folder (passed-runs under it; a
                                      record without the field, of a hand-back from before, read none), and its head
                                      and state are the worktree's now; Why says the first condition that fails,
                                      Condition names it in a few words ('no record', 'does not read', 'refused',
                                      'other passed runs', 'other head', 'state not read', 'stale state'; '' when ok),
                                      which tools\bring.ps1 says in its refusal.

  It also holds what tools\hand-back.ps1 judges a second time from the repository and tools\bring.ps1 judges too,
  moved here from bring.ps1 unchanged, and bring.ps1 dot-sources this file for them (shared code moves on its second
  use):
  the guard's kept paths (ConvertTo-PathRegex, Test-KeptPath, Read-KeptEntries), the notes' limit as NotesTests has
  it (Read-NotesLimit, Test-NotesPath; they read $root of the script that dot-sources this one) and a window script's
  number (Get-ScriptNumber).

  And the records of test runs that passed, which test.ps1 writes and tools\hand-back.ps1 reads (backlog entries 41
  and 46: a hand-back ran again, for 37 and 43 minutes, the classes its builder had just run on the same state), one
  file a worktree, %TEMP%\axkit-work\hand-back\passed-runs\<worktree>.json, under the hand-back records, so that the
  guard's row G17, which keeps an agent from writing in that folder, keeps these too (reading 1 of 2026-12-28: a
  folder outside it let a builder forge its own passed run). The folder is always passed-runs under the records'
  folder, never one of its own, and the hand-back record names the folder its runs were read from:
    {"worktree": "<the folder's name>", "runs": [{"state": "<the state as Get-WorktreeState gives it>", "head":
     "<the commit>", "project": "<the project, '' for every project>", "classes": ["<a word of -Class>", ...] (none
     for the whole project), "all": true or false (-All), "at": "<the time>"}, ...]}, the newest run first, at most 20.
  A run is written only when the state and the head at its end are those at its start; any change of the worktree (a
  tracked, untracked or staged file) gives another state, and every run of the old one stops covering anything.
    Get-PassedRunFolder [<folder>]     passed-runs under the records' folder (Get-HandBackFolder of the folder given).
    Get-PassedRunPath <worktree> [<f>] the file of a worktree's runs; <f> is always the records' folder.
    Write-PassedRun <worktree> <project> <classes> <all> <state at start> <head at start> [<f>] [<keep>]
                                       the run's record, written when the worktree is still that state and head; True
                                       when written, False when the worktree changed under the run.
    Test-RunCovers <run> <project> <classes>   whether a run covers a test line (pure): the same project, or every
                                       project; named classes cover the same or fewer of them, word for word; a run of
                                       the whole project covers the whole project, and named classes of it only with
                                       -All, since a plain run leaves the slow classes out.
    Find-PassedRun <worktree> <state> <head> <project> <classes> [<f>]   the newest run of that state and head that
                                       covers the line, or $null.

  And what tools\hand-back.ps1 and tools\wave.ps1 both read of a unit (moved here on that second use, 2026-12-26):
  Get-EntryListPaths, the JSON lists every builder adds an entry to (bring.ps1 keeps its own fuller table of them,
  the changelog included, for settling them), and Get-UnitPaths <unit data>, a unit file's lines as paths of the
  repository. Get-EntryListLosses <base text> <text now>: the lines of an entry list at the unit's base that its text
  now lacks, which tools\hand-back.ps1 refuses, since a unit only adds entries (the maintainer's decision of
  2026-12-27: no contributor changes or drops another unit's entry).

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\hand-back-record.ps1
#>

function Get-HandBackFolder([string]$Folder = '') {
    if ($Folder.Trim()) { return [IO.Path]::GetFullPath($Folder) }
    return (Join-Path ([IO.Path]::GetTempPath()) 'axkit-work\hand-back')
}

function Get-HandBackPath([string]$Worktree, [string]$Folder = '') {
    $name = Split-Path -Leaf ([IO.Path]::GetFullPath($Worktree).TrimEnd('\'))
    return (Join-Path (Get-HandBackFolder $Folder) ($name + '.json'))
}

# The bytes git writes on its output for the arguments given, read as bytes and never as text; $null when git fails.
function Get-GitOutputBytes([string]$Folder, [string[]]$Arguments) {
    $start = New-Object Diagnostics.ProcessStartInfo 'git'
    $quoted = @(@('-C', $Folder) + @($Arguments) | ForEach-Object { '"' + ([string]$_ -replace '"', '\"') + '"' })
    $start.Arguments = $quoted -join ' '
    $start.UseShellExecute = $false
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.CreateNoWindow = $true
    $process = [Diagnostics.Process]::Start($start)
    $errors = $process.StandardError.ReadToEndAsync()
    $memory = New-Object IO.MemoryStream
    $process.StandardOutput.BaseStream.CopyTo($memory)
    $process.WaitForExit()
    $null = $errors.Result
    if ($process.ExitCode -ne 0) { return $null }
    return , $memory.ToArray()
}

function Get-WorktreeState([string]$Worktree) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $all = New-Object IO.MemoryStream
        $parts = @(
            @('-c', 'core.quotepath=false', 'status', '--porcelain', '--untracked-files=all'),
            @('-c', 'core.quotepath=false', 'diff', 'HEAD', '--binary')
        )
        foreach ($arguments in $parts) {
            $bytes = Get-GitOutputBytes $Worktree $arguments
            if ($null -eq $bytes) { throw "git $($arguments -join ' ') failed in $Worktree" }
            $all.Write($bytes, 0, $bytes.Length)
            $all.WriteByte(0)
        }
        $listed = Get-GitOutputBytes $Worktree @('-c', 'core.quotepath=false', 'ls-files', '--others', '--exclude-standard', '-z')
        if ($null -eq $listed) { throw "git ls-files failed in $Worktree" }
        $names = @((New-Object Text.UTF8Encoding($false)).GetString($listed).Split([char]0) | Where-Object { $_ })
        $utf8 = New-Object Text.UTF8Encoding($false)
        foreach ($name in @(Sort-Ordinal $names)) {
            $nameBytes = $utf8.GetBytes([string]$name)
            $all.Write($nameBytes, 0, $nameBytes.Length)
            $all.WriteByte(0)
            $full = Join-Path $Worktree ($name -replace '/', '\')
            if (Test-Path -LiteralPath $full -PathType Leaf) {
                $content = [IO.File]::ReadAllBytes($full)
                $all.Write($content, 0, $content.Length)
            }
            $all.WriteByte(0)
        }
        $hash = $sha.ComputeHash($all.ToArray())
        return (($hash | ForEach-Object { $_.ToString('x2') }) -join '')
    } finally { $sha.Dispose() }
}

function Get-WorktreeHead([string]$Worktree) {
    $ErrorActionPreference = 'Continue'
    return ([string](@(& git -C $Worktree rev-parse HEAD 2>$null) | Select-Object -First 1)).Trim()
}

function Write-HandBackRecord([string]$Path, $Record) {
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $Path))
    $text = ConvertTo-Json -InputObject $Record -Depth 6
    [IO.File]::WriteAllText($Path, $text + "`n", (New-Object Text.UTF8Encoding($false)))
}

# The lines of a refused check's output file that say why, for the answer of a contributor who cannot read the file:
# those that name the fault (a failing test and its assertion, a proof to correct, a page to correct), else the file's
# last lines; the first line (what the check said) is left out, as the answer has it; at most $Max, each cut to 300
# characters, the profile folder as %USERPROFILE%.
function Get-RefusedLines([string]$File, [int]$Max = 15) {
    if (-not (Test-Path -LiteralPath $File -PathType Leaf)) { return @() }
    $all = @([IO.File]::ReadAllLines($File) | Select-Object -Skip 1 | Where-Object { "$_".Trim() })
    $pattern = '\[FAIL\]|Assert|Expected|Actual|does not hold|to correct|not proved|without|stale|write |failed'
    $chosen = @($all | Where-Object { $_ -imatch $pattern })
    if ($chosen.Count -eq 0) { $chosen = @($all | Select-Object -Last $Max) }
    $profileFolder = [Environment]::GetFolderPath('UserProfile')
    $lines = New-Object System.Collections.ArrayList
    foreach ($line in @($chosen | Select-Object -First $Max)) {
        $text = "$line".TrimEnd()
        if ($profileFolder) {
            $text = $text.Replace($profileFolder, '%USERPROFILE%').Replace($profileFolder.Replace('\', '/'), '%USERPROFILE%')
        }
        if ($text.Length -gt 300) { $text = $text.Substring(0, 300) }
        [void]$lines.Add($text)
    }
    return $lines.ToArray()
}

function Test-HandBack([string]$Worktree, [string]$Folder = '') {
    $path = Get-HandBackPath $Worktree $Folder
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        return [pscustomobject]@{ Ok = $false; Why = "no hand-back record ($path): run .\tools\hand-back.ps1 -Unit <name> -Report <file> from the worktree's root"; Condition = 'no record'; Record = $null }
    }
    $record = $null
    try { $record = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop }
    catch { return [pscustomobject]@{ Ok = $false; Why = "the hand-back record $path does not read: $($_.Exception.Message)"; Condition = 'does not read'; Record = $null } }
    if ([string]$record.verdict -ne 'ok') {
        $failed = @(@($record.checks) | Where-Object { $null -ne $_ -and -not $_.ok } | ForEach-Object { [string]$_.id })
        return [pscustomobject]@{ Ok = $false; Why = "the hand-back was refused ($($failed.Count) to mend: $($failed -join ', ')): mend them and run .\tools\hand-back.ps1 again"; Condition = 'refused'; Record = $record }
    }
    # The passed test runs it took as given were read from passed-runs under the records' own folder, inside the
    # guard's G17; a record without the field is of a hand-back from before, which read none.
    if ($null -ne $record.PSObject.Properties['passedRuns']) {
        $expected = (Get-PassedRunFolder $Folder).TrimEnd('\')
        $readFrom = ''
        try { $readFrom = [IO.Path]::GetFullPath([string]$record.passedRuns).TrimEnd('\') } catch { $readFrom = [string]$record.passedRuns }
        if ($readFrom -ine $expected) {
            return [pscustomobject]@{ Ok = $false; Why = "the hand-back read its passed test runs from $($record.passedRuns), not $expected`: run .\tools\hand-back.ps1 again"; Condition = 'other passed runs'; Record = $record }
        }
    }
    $head = Get-WorktreeHead $Worktree
    if ([string]$record.head -ne $head) {
        return [pscustomobject]@{ Ok = $false; Why = "the worktree stands on $head, the hand-back was of $($record.head): run .\tools\hand-back.ps1 again"; Condition = 'other head'; Record = $record }
    }
    $state = ''
    try { $state = Get-WorktreeState $Worktree } catch { return [pscustomobject]@{ Ok = $false; Why = "the worktree's state cannot be read: $($_.Exception.Message)"; Condition = 'state not read'; Record = $record } }
    if ([string]$record.state -ne $state) {
        return [pscustomobject]@{ Ok = $false; Why = 'the worktree changed since its hand-back: run .\tools\hand-back.ps1 again'; Condition = 'stale state'; Record = $record }
    }
    return [pscustomobject]@{ Ok = $true; Why = ''; Condition = ''; Record = $record }
}

# ---- the records of test runs that passed: written by test.ps1, read by tools\hand-back.ps1 ----

# Always passed-runs under the hand-back records' folder (the one given, else the default), inside the guard's G17.
function Get-PassedRunFolder([string]$Folder = '') {
    return (Join-Path (Get-HandBackFolder $Folder) 'passed-runs')
}

function Get-PassedRunPath([string]$Worktree, [string]$Folder = '') {
    $leaf = Split-Path -Leaf ([IO.Path]::GetFullPath($Worktree).TrimEnd('\'))
    return (Join-Path (Get-PassedRunFolder $Folder) ($leaf + '.json'))
}

# The runs of a worktree's file, the newest first; none when the file is not there or does not read.
function Read-PassedRuns([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return @() }
    try { $document = [IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop } catch { return @() }
    return @(@($document.runs) | Where-Object { $null -ne $_ })
}

# The record of a run that passed, put first in its worktree's file, which keeps the newest $Keep. Nothing is written
# when the worktree's state or head at the run's end is not the one at its start: the run tested something else.
function Write-PassedRun([string]$Worktree, [string]$Project, [string[]]$Classes, [bool]$WithSlow, [string]$StateAtStart, [string]$HeadAtStart, [string]$Folder = '', [int]$Keep = 20) {
    if (-not $StateAtStart -or -not $HeadAtStart) { return $false }
    if ((Get-WorktreeState $Worktree) -cne $StateAtStart) { return $false }
    if ((Get-WorktreeHead $Worktree) -cne $HeadAtStart) { return $false }
    $path = Get-PassedRunPath $Worktree $Folder
    $ran = [pscustomobject][ordered]@{
        state = $StateAtStart
        head = $HeadAtStart
        project = "$Project".Trim()
        classes = @(@($Classes) | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
        all = $WithSlow
        at = (Get-Date).ToString('yyyy-MM-ddTHH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture)
    }
    $kept = @(@($ran) + @(Read-PassedRuns $path) | Select-Object -First $Keep)
    $document = [ordered]@{ worktree = [IO.Path]::GetFileNameWithoutExtension($path); runs = $kept }
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $path))
    $text = ConvertTo-Json -InputObject $document -Depth 6
    [IO.File]::WriteAllText($path, $text + "`n", (New-Object Text.UTF8Encoding($false)))
    return $true
}

# Whether a run that passed covers a test line: the same project (or the run was of every project); named classes
# cover the same or fewer of them, word for word; the whole project covers the whole project, and named classes of it
# only when the run had -All, since a plain run leaves the slow classes out. Pure.
function Test-RunCovers($Run, [string]$Project, [string[]]$Classes) {
    $ranProject = "$($Run.project)".Trim()
    if ($ranProject -and $ranProject -ine "$Project".Trim()) { return $false }
    $wanted = @(@($Classes) | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
    $ranClasses = @(@($Run.classes) | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
    if ($ranClasses.Count -eq 0) {
        if ($wanted.Count -eq 0) { return $true }
        return ($Run.all -eq $true)
    }
    if ($wanted.Count -eq 0) { return $false }
    foreach ($word in $wanted) { if ($ranClasses -cnotcontains $word) { return $false } }
    return $true
}

# The newest run of the worktree's file on that state and head that covers the line, or $null.
function Find-PassedRun([string]$Worktree, [string]$State, [string]$Head, [string]$Project, [string[]]$Classes, [string]$Folder = '') {
    if (-not $State -or -not $Head) { return $null }
    foreach ($one in @(Read-PassedRuns (Get-PassedRunPath $Worktree $Folder))) {
        if ("$($one.state)" -cne $State) { continue }
        if ("$($one.head)" -cne $Head) { continue }
        if (Test-RunCovers $one $Project $Classes) { return $one }
    }
    return $null
}

# ---- shared with tools\bring.ps1, which dot-sources this file: the guard's kept paths ----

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

# ---- shared with tools\hand-back.ps1 and tools\wave.ps1: a unit's paths ----

# The JSON lists every builder adds an entry to: a unit need not name them, and the bring settles them entry by entry.
function Get-EntryListPaths {
    return @('docs/axKit/owed.json', 'docs/axKit/quiet-keys.json', 'docs/axKit/planted-faults.json', 'docs/axKit/test-proofs.json', 'docs/axKit/developer-documents.json')
}

# The lines of an entry list's base text that its text now lacks, in the base's order: each line compared without the
# blanks around it and a closing comma (an entry added after the last one gives that one its comma), exactly, case
# included, and counted, so that a line the base has twice and the text now once is named once. A blank line is
# passed over. Pure: the two texts are given.
function Get-EntryListLosses([string]$Before, [string]$Now) {
    $have = New-Object 'System.Collections.Generic.Dictionary[string,int]' ([StringComparer]::Ordinal)
    foreach ($line in ($Now -split "`r?`n")) {
        $key = $line.Trim().TrimStart([char]0xFEFF).TrimEnd(',').TrimEnd()
        if (-not $key) { continue }
        if ($have.ContainsKey($key)) { $have[$key] = $have[$key] + 1 } else { $have[$key] = 1 }
    }
    $lost = New-Object System.Collections.Generic.List[string]
    foreach ($line in ($Before -split "`r?`n")) {
        $key = $line.Trim().TrimStart([char]0xFEFF).TrimEnd(',').TrimEnd()
        if (-not $key) { continue }
        if ($have.ContainsKey($key) -and $have[$key] -gt 0) { $have[$key] = $have[$key] - 1; continue }
        $lost.Add($key)
    }
    return $lost.ToArray()
}

# A unit file's lines as paths of the repository, with forward slashes: each line's first word, backticks and a closing
# comma aside, when it names a path (it holds a slash or a dot, and no drive); a folder ending in / is all under it.
# The entry lists are passed over.
function Get-UnitPaths($UnitData) {
    $lists = Get-EntryListPaths
    $paths = @()
    foreach ($line in @($UnitData.files)) {
        $word = ("$line".Trim() -split '\s+')[0].Trim('`', ',', ';').Replace('\', '/')
        if (-not $word -or $word.Contains(':') -or $word.StartsWith('/')) { continue }
        if (-not ($word.Contains('/') -or $word.Contains('.'))) { continue }
        if ($lists -icontains $word) { continue }
        if ($word.EndsWith('/')) { $word += '**' }
        $paths += $word
    }
    return $paths
}

# ---- shared with tools\bring.ps1, which dot-sources this file: the notes' limit and a window script's number ----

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
