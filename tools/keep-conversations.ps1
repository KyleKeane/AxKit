<#
.SYNOPSIS
  Keeps Claude Code's records of axKit's conversations: copies what is new of them, the agents' under them too, into
  a folder Claude Code never clears, and loses nothing that was kept.

.DESCRIPTION
  Claude Code deletes its records after a time. The maintainer, 2027-01-01: "can you also take a copy of the chat
  histories so that claude does not erase them. let us stash those on a regular basis". The copy is
  %LOCALAPPDATA%\axkit-conversation-records.

  PRIVATE: the records are plain text and hold everything that was said. They stay on this computer alone: never into
  a repository, never to the network. The script refuses a copy inside a git repository or on a network drive, sends
  nothing, and prints counts only: never a path of the account, a name of a record or a word of one. The copy is not
  backed up off this computer.

  What is copied: of Claude Code's folder of projects, each folder whose name has a part that begins with axkit, axit
  or axclaude, with everything under it; and history.jsonl, the one file of the messages typed in every folder. Left
  out: the folders of the temporary folder (the window runner's, the probes') and axkit-probe's. No other project's
  folder is opened, named or copied.

  How nothing is lost:
    - nothing in the copy is ever deleted or written over;
    - a record that grew has only its new end added, after its start was compared with what is kept;
    - a record that became shorter, or whose kept part changed, is kept beside the older one as <name>.kept-2<ext>,
      then .kept-3 and on; the newest of them is the one the next run compares with;
    - a record still being written is copied as far as it is, the rest at the next run; a run that is stopped midway
      leaves the start of a record, and the next run adds the rest;
    - a record that vanishes meanwhile is passed over and counted, and one fault never stops the rest;
    - one copy at a time: a second waits for the first (-WaitSeconds, ten minutes), then copies what is new since.
  When the disk has less room than the new records need, nothing is copied and the line says so.

  It prints one line that starts with "conversations: " and ends with ok or with what to do: how many records are kept,
  how many were new, how large the copy is, how much room is left. Exit 0 when all is kept, 1 when something is to do.

    -Check        copies nothing: says whether the copy is behind and when it was last made. Exit 1 when it is behind.
                  tools\session-start.ps1 prints this line.
    -From, -To    Claude Code's folder and the copy's, for the tests.

  The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\keep-conversations.ps1
  .\tools\keep-conversations.ps1 -Check

.ROLE
  Group: session
  For: coordinator, scripts
  Example: .\tools\keep-conversations.ps1 -Check
#>
[CmdletBinding()]
param(
    [switch]$Check,
    [string]$From = '',
    [string]$To = '',
    [int]$WaitSeconds = 600
)

$ErrorActionPreference = 'Stop'
$again = 'run tools\keep-conversations.ps1'

# The form Windows reads past 260 characters: an agent's record under a worktree's folder is longer than that.
function Get-LongPath([string]$path) {
    $full = [IO.Path]::GetFullPath($path).TrimEnd('\')
    if ($full.StartsWith('\\')) { return $full }
    return "\\?\$full"
}

# Why a folder may not hold the copy; nothing when it may.
function Get-Refusal([string]$path) {
    $full = [IO.Path]::GetFullPath($path)
    if ($full.StartsWith('\\')) { return 'on the network' }
    if ((New-Object IO.DriveInfo ([IO.Path]::GetPathRoot($full))).DriveType -eq [IO.DriveType]::Network) { return 'on the network' }
    for ($folder = $full; $folder; $folder = [IO.Path]::GetDirectoryName($folder)) {
        if (Test-Path -LiteralPath (Join-Path $folder '.git')) { return 'inside a git repository' }
    }
    return ''
}

function Format-Size([long]$bytes) {
    $culture = [Globalization.CultureInfo]::InvariantCulture
    if ($bytes -ge 1GB) { return ($bytes / 1GB).ToString('0.0', $culture) + ' GB' }
    return ($bytes / 1MB).ToString('0.0', $culture) + ' MB'
}

function Get-Plural([int]$count, [string]$one, [string]$many) {
    if ($count -eq 1) { return "1 $one" }
    return "$count $many"
}

# The records under Claude Code's folder that are axKit's, each with its name from the projects. A folder that cannot be
# listed is counted in $script:unlisted; a link to another folder is not followed.
function Get-Records([string]$source) {
    $found = New-Object 'System.Collections.Generic.List[object]'
    $waiting = New-Object 'System.Collections.Generic.Stack[IO.DirectoryInfo]'
    $projects = New-Object IO.DirectoryInfo "$source\projects"
    if ($projects.Exists) {
        foreach ($word in 'axkit', 'axit', 'axclaude') {
            foreach ($folder in $projects.GetDirectories("*$word*")) {
                # By the first of the three words in the name alone, so that no folder is taken twice.
                if ($folder.Name -notmatch '(?:^|-)(axkit|axit|axclaude)' -or $Matches[1] -ne $word) { continue }
                if ($folder.Name -match '-AppData-Local-Temp(-|$)|^[A-Za-z]--axkit-probe') { continue }
                $waiting.Push($folder)
            }
        }
    }
    while ($waiting.Count -gt 0) {
        $folder = $waiting.Pop()
        if ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
        try {
            $entries = $folder.GetFileSystemInfos()
        } catch {
            if ($_.Exception.GetBaseException() -isnot [IO.DirectoryNotFoundException]) { $script:unlisted++ }
            continue
        }
        foreach ($entry in $entries) {
            if ($entry -is [IO.DirectoryInfo]) { $waiting.Push($entry) }
            else { $found.Add([pscustomobject]@{ Path = $entry.FullName; Name = $entry.FullName.Substring($projects.FullName.Length + 1); Length = $entry.Length; Time = $entry.LastWriteTimeUtc }) }
        }
    }
    $history = New-Object IO.FileInfo "$source\history.jsonl"
    if ($history.Exists) { $found.Add([pscustomobject]@{ Path = $history.FullName; Name = 'history.jsonl'; Length = $history.Length; Time = $history.LastWriteTimeUtc }) }
    return , $found
}

# What is kept: the newest copy of each record by the record's own name, and the count and size of all of them.
function Get-Kept([string]$target) {
    $newest = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::OrdinalIgnoreCase)
    $kept = [pscustomobject]@{ Newest = $newest; Count = 0; Size = [long]0 }
    $folder = New-Object IO.DirectoryInfo $target
    if (-not $folder.Exists) { return $kept }
    foreach ($file in $folder.EnumerateFiles('*', [IO.SearchOption]::AllDirectories)) {
        $name = $file.FullName.Substring($target.Length + 1)
        if ($name -eq 'copy.lock' -or $name -eq 'last-copy.txt') { continue }
        $kept.Count++
        $kept.Size += $file.Length
        $number = 1
        $own = $name
        if ($name -match '^(.*)\.kept-(\d+)(\.[^.\\]*)?$') {
            $number = [int]$Matches[2]
            $own = $Matches[1] + $Matches[3]
        }
        if ($newest.ContainsKey($own) -and $newest[$own].Number -gt $number) { continue }
        $newest[$own] = [pscustomobject]@{ Name = $name; Number = $number; Length = $file.Length; Time = $file.LastWriteTimeUtc }
    }
    return $kept
}

# The hash of the first $length bytes of a stream that stands at its start.
function Get-StartHash([IO.Stream]$stream, [long]$length) {
    $sha = New-Object Security.Cryptography.SHA256CryptoServiceProvider
    try {
        $buffer = New-Object byte[] 1MB
        $left = $length
        while ($left -gt 0) {
            $read = $stream.Read($buffer, 0, [int][Math]::Min($left, $buffer.Length))
            if ($read -le 0) { break }
            [void]$sha.TransformBlock($buffer, 0, $read, $null, 0)
            $left -= $read
        }
        [void]$sha.TransformFinalBlock($buffer, 0, 0)
        return "$left " + [BitConverter]::ToString($sha.Hash)
    } finally {
        $sha.Dispose()
    }
}

# Copies one record and says what it was: 'new', 'longer', 'beside' (its kept part differs) or 'same' (only its time
# had changed). The time is read before the length, so that what is written after it is seen by the next run.
function Copy-Record([string]$target, $record, $newest) {
    $path = $record.Path
    $time = [IO.File]::GetLastWriteTimeUtc($path)
    $share = [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete
    $reading = New-Object IO.FileStream $path, ([IO.FileMode]::Open), ([IO.FileAccess]::Read), $share
    $writing = $null
    try {
        $length = $reading.Length
        $name = $record.Name
        $did = 'new'
        $start = [long]0
        if ($null -ne $newest) {
            $name = $newest.Name
            $start = (New-Object IO.FileInfo "$target\$name").Length
            $did = 'beside'
            if ($length -ge $start) {
                $old = New-Object IO.FileStream "$target\$name", ([IO.FileMode]::Open), ([IO.FileAccess]::Read), ([IO.FileShare]::Read)
                try { $keptHash = Get-StartHash $old $start } finally { $old.Dispose() }
                if ((Get-StartHash $reading $start) -eq $keptHash) { $did = if ($length -eq $start) { 'same' } else { 'longer' } }
            }
            if ($did -eq 'beside') {
                $ending = [IO.Path]::GetExtension($record.Name)
                $name = $record.Name.Substring(0, $record.Name.Length - $ending.Length) + ".kept-$($newest.Number + 1)" + $ending
                $start = [long]0
            }
        }
        if ($did -ne 'same') {
            # A copy that is there is only ever added to; a new one is never made over a file.
            $mode = if ($did -eq 'longer') { [IO.FileMode]::Append } else { [IO.FileMode]::CreateNew }
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName("$target\$name"))
            $writing = New-Object IO.FileStream "$target\$name", $mode, ([IO.FileAccess]::Write), ([IO.FileShare]::Read)
            [void]$reading.Seek($start, [IO.SeekOrigin]::Begin)
            $buffer = New-Object byte[] 1MB
            $left = $length - $start
            while ($left -gt 0) {
                $read = $reading.Read($buffer, 0, [int][Math]::Min($left, $buffer.Length))
                if ($read -le 0) { break }
                $writing.Write($buffer, 0, $read)
                $left -= $read
            }
            $writing.Dispose()
        }
        [IO.File]::SetLastWriteTimeUtc("$target\$name", $time)
        return $did
    } finally {
        if ($writing) { $writing.Dispose() }
        $reading.Dispose()
    }
}

# The lock: a file held open, which Windows lets go when its process ends. Nothing when it is held until the wait ends.
function Get-CopyLock([string]$target, [int]$seconds) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    while ($true) {
        try {
            return (New-Object IO.FileStream "$target\copy.lock", ([IO.FileMode]::OpenOrCreate), ([IO.FileAccess]::ReadWrite), ([IO.FileShare]::None))
        } catch {
            if ($_.Exception.GetBaseException() -isnot [IO.IOException]) { throw }
            if ($clock.Elapsed.TotalSeconds -ge $seconds) { return $null }
        }
        Start-Sleep -Milliseconds 250
    }
}

# Whether a copy is being made now; nothing is made or changed to ask.
function Test-Copying([string]$target) {
    if (-not [IO.File]::Exists("$target\copy.lock")) { return $false }
    try {
        (New-Object IO.FileStream "$target\copy.lock", ([IO.FileMode]::Open), ([IO.FileAccess]::Read), ([IO.FileShare]::None)).Dispose()
        return $false
    } catch {
        return $true
    }
}

function Get-LastCopy([string]$target) {
    if (-not [IO.File]::Exists("$target\last-copy.txt")) { return 'no finished copy is recorded' }
    return 'last copied ' + [IO.File]::ReadAllText("$target\last-copy.txt").Trim()
}

# The records that are not kept as they are now.
function Get-Behind($records, $kept) {
    $behind = New-Object 'System.Collections.Generic.List[object]'
    foreach ($record in $records) {
        $newest = if ($kept.Newest.ContainsKey($record.Name)) { $kept.Newest[$record.Name] } else { $null }
        if ($newest -and $newest.Length -eq $record.Length -and $newest.Time -eq $record.Time) { continue }
        $behind.Add([pscustomobject]@{ Record = $record; Newest = $newest })
    }
    return , $behind
}

$script:unlisted = 0
$lock = $null
try {
    if (-not $From) { $From = if ($env:CLAUDE_CONFIG_DIR) { $env:CLAUDE_CONFIG_DIR } else { Join-Path $env:USERPROFILE '.claude' } }
    if (-not $To) { $To = Join-Path $env:LOCALAPPDATA 'axkit-conversation-records' }
    $refusal = Get-Refusal $To
    if ($refusal) {
        Write-Host "conversations: the copy's folder is $refusal, where the records never go, nothing copied: give another with -To"
        exit 1
    }
    $source = Get-LongPath $From
    $target = Get-LongPath $To

    if ($Check) {
        if (Test-Copying $target) {
            Write-Host "conversations: a copy is being made now, $(Get-LastCopy $target): ok"
            exit 0
        }
        $records = Get-Records $source
        $behind = Get-Behind $records (Get-Kept $target)
        if ($script:unlisted -gt 0) {
            Write-Host "conversations: $(Get-Plural $script:unlisted 'folder' 'folders') of records could not be read, $(Get-LastCopy $target): $again"
            exit 1
        }
        if ($behind.Count -gt 0) {
            Write-Host "conversations: $(Get-Plural $behind.Count 'record is' 'records are') new or changed since the copy, $(Get-LastCopy $target): $again"
            exit 1
        }
        $said = if ($records.Count -eq 0) { 'Claude Code has no record of axKit here' } else { 'every record is kept' }
        Write-Host "conversations: $said, $(Get-LastCopy $target): ok"
        exit 0
    }

    [void][IO.Directory]::CreateDirectory($target)
    $lock = Get-CopyLock $target $WaitSeconds
    if (-not $lock) {
        Write-Host "conversations: another copy is still being made, nothing copied by this one: when it has ended, $again"
        exit 1
    }

    $behind = Get-Behind (Get-Records $source) (Get-Kept $target)
    $drive = New-Object IO.DriveInfo ([IO.Path]::GetPathRoot([IO.Path]::GetFullPath($To)))
    $needed = [long]0
    foreach ($one in $behind) {
        $has = if ($one.Newest -and $one.Newest.Length -le $one.Record.Length) { $one.Newest.Length } else { 0 }
        $needed += $one.Record.Length - $has
    }
    if ($needed -gt $drive.AvailableFreeSpace) {
        Write-Host "conversations: the new records need $(Format-Size $needed) and $(Format-Size $drive.AvailableFreeSpace) is left, nothing copied: make room, then $again"
        exit 1
    }

    $did = @{ new = 0; longer = 0; beside = 0; same = 0 }
    $gone = 0
    $failed = $script:unlisted
    foreach ($one in $behind) {
        try {
            $did[(Copy-Record $target $one.Record $one.Newest)]++
        } catch {
            if ([IO.File]::Exists($one.Record.Path)) { $failed++ } else { $gone++ }
        }
    }

    if ($failed -eq 0) {
        [IO.File]::WriteAllText("$target\last-copy.txt", [DateTime]::Now.ToString('yyyy-MM-dd HH:mm', [Globalization.CultureInfo]::InvariantCulture))
    }
    $kept = Get-Kept $target
    $line = "conversations: $(Get-Plural $kept.Count 'record' 'records') kept, $($did.new) new, $($did.longer) longer"
    if ($did.beside -gt 0) { $line += ", $($did.beside) changed and kept beside the older" }
    if ($gone -gt 0) { $line += ", $gone gone before the copy" }
    $line += ", $(Format-Size $kept.Size) in all, $(Format-Size $drive.AvailableFreeSpace) of room left"
    if ($failed -gt 0) {
        Write-Host "$line, $failed could not be read or written: $again again"
        exit 1
    }
    Write-Host "${line}: ok"
    exit 0
} catch {
    # The fault's kind alone: its message can hold a path of the account.
    Write-Host "conversations: the copy could not be made ($($_.Exception.GetBaseException().GetType().Name)): $again again"
    exit 1
} finally {
    if ($lock) { $lock.Dispose() }
}
