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
     "report": "<the report file>"}
  The state is the SHA-256 of what git says of the worktree: git status --porcelain (untracked files listed one by
  one), git diff HEAD, and, since git diff leaves them out, each untracked file's path and bytes, in ordinal order.
  Two states are equal when nothing of the worktree changed but what git ignores.

  Get-HandBackFolder [<folder>]       the records' folder: the folder given, else %TEMP%\axkit-work\hand-back.
  Get-HandBackPath <worktree> [<f>]   the record of a worktree (its folder's path).
  Get-WorktreeState <worktree>        the state's SHA-256, as lower-case hexadecimal.
  Get-WorktreeHead <worktree>         the commit the worktree stands on.
  Write-HandBackRecord <path> <rec>   writes a record (an ordered table of the fields above) as JSON.
  Test-HandBack <worktree> [<f>]      Ok, Why, Condition and Record: ok only when the record is there, reads, says ok,
                                      and its head and state are the worktree's now; Why says the first condition that
                                      fails, Condition names it in a few words ('no record', 'does not read',
                                      'refused', 'other head', 'state not read', 'stale state'; '' when ok), which
                                      tools\bring.ps1 says in its refusal.

  It also holds what tools\hand-back.ps1 judges a second time from the repository and tools\bring.ps1 judges too,
  moved here from bring.ps1 unchanged, and bring.ps1 dot-sources this file for them (shared code moves on its second
  use):
  the guard's kept paths (ConvertTo-PathRegex, Test-KeptPath, Read-KeptEntries), the notes' limit as NotesTests has
  it (Read-NotesLimit, Test-NotesPath; they read $root of the script that dot-sources this one) and a window script's
  number (Get-ScriptNumber).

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
