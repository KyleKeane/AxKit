<#
.SYNOPSIS
  Where the work's own files are kept on any computer: the working notes and the run outputs. One way, for every
  script and every document.

.DESCRIPTION
  Dot-source it after tools\siblings.ps1.

  Get-NotesFolder    the folder ".process" of the management repository beside the code: the handoff (HANDOFF.md),
                     the briefs, the review ledger and the batch log. Its name starts with a full stop so that axTask
                     shows no list for it. tools\sync-repos.ps1 commits and pushes that repository at every push of
                     the code, so the notes are on GitHub, private, and a new computer has them with its clone.
                     Nothing with a secret, and no run output, is put there.
  Get-OutputsFolder  %TEMP%\axkit-work: the outputs of runs, scratch builds and helper scripts. Nothing there is
                     kept; it is made again by tools\new-computer.ps1 and may be emptied at any time.

  Get-TranscriptFolder [<path>]  the folder Claude Code keeps for a folder it was started in (the main checkout by
                     default), under the account's .claude\projects, named after the path: the transcripts of its
                     sessions, and the memory. tools\usage.ps1 reads the transcripts there.
  Get-MemoryFolder   the assistant's memory on this computer: the notes Claude Code keeps for this checkout about how
                     the maintainer wants things done, the folder memory in the checkout's Get-TranscriptFolder.
                     Claude Code reads and writes it there and nowhere else.
  Get-MemoryCopyFolder  the folder ".memory" of the management repository: the copy of that memory (the
                     maintainer's decision, 2026-12-16: copied, "in a simple way", as part of the development
                     flow). Copy-Memory makes the copy the same as the memory, and tools\sync-repos.ps1 calls it
                     at every push of the code, before it commits and pushes the lists; Restore-Memory puts the
                     copy back on a computer that has no memory yet, and tools\new-computer.ps1 calls it. The
                     memory is the original and the copy follows it, removals included (git keeps what was
                     removed); a computer without a memory never empties the copy.

  Until 2026-12-16 the notes and the outputs were one folder with a fixed path on the development computer's drive,
  which no script made and which a new computer did not have. The script stays ASCII.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\work-folders.ps1
#>

function Get-NotesFolder { return (Join-Path (Get-BesideFolder 'axkit-management') '.process') }

function Get-OutputsFolder { return (Join-Path ([IO.Path]::GetTempPath()) 'axkit-work') }

function Get-TranscriptFolder([string]$Path = (Get-CheckoutFolder)) {
    # Claude Code names a project's folder after the path it was started in, every character that is not a letter or
    # a digit written as a hyphen.
    $project = $Path -replace '[^A-Za-z0-9]', '-'
    return (Join-Path (Join-Path $env:USERPROFILE '.claude\projects') $project)
}

function Get-MemoryFolder { return (Join-Path (Get-TranscriptFolder) 'memory') }

function Get-MemoryCopyFolder { return (Join-Path (Get-BesideFolder 'axkit-management') '.memory') }

# Whether two files hold the same text. The line ends are left out of it: the management repository keeps its
# documents with Windows line ends, so a clone's copy differs from the memory in them alone.
function Test-SameText([string]$One, [string]$Other) {
    if (-not (Test-Path -LiteralPath $Other)) { return $false }
    $first = [IO.File]::ReadAllText($One).Replace("`r`n", "`n")
    $second = [IO.File]::ReadAllText($Other).Replace("`r`n", "`n")
    return [string]::Equals($first, $second, [StringComparison]::Ordinal)
}

# Makes the copy the same as the memory and says what it did in one line. A memory is a flat folder of .md files
# with its index MEMORY.md; without that index there is no memory on this computer and the copy is left as it is.
function Copy-Memory([string]$From = (Get-MemoryFolder), [string]$To = (Get-MemoryCopyFolder)) {
    if (-not (Test-Path -LiteralPath (Join-Path $From 'MEMORY.md'))) { return 'memory: none on this computer, the copy is left as it is.' }
    if (-not (Test-Path -LiteralPath (Split-Path -Parent $To))) { return 'memory: the management repository is not beside the code, not copied.' }
    if (-not (Test-Path -LiteralPath $To)) { New-Item -ItemType Directory -Force -Path $To | Out-Null }

    $kept = @(Get-ChildItem -LiteralPath $From -Filter '*.md' -File)
    $copied = 0
    foreach ($file in $kept) {
        $target = Join-Path $To $file.Name
        if (Test-SameText $file.FullName $target) { continue }
        Copy-Item -LiteralPath $file.FullName -Destination $target -Force
        $copied++
    }

    # What the memory no longer holds leaves the copy too, each file by its name.
    $names = @($kept | ForEach-Object { $_.Name })
    $gone = @(Get-ChildItem -LiteralPath $To -Filter '*.md' -File | Where-Object { $names -inotcontains $_.Name })
    foreach ($file in $gone) { Remove-Item -LiteralPath $file.FullName -Force }

    if ($copied -eq 0 -and $gone.Count -eq 0) { return "memory: the copy is current ($($kept.Count) notes)." }
    return "memory: $copied note(s) copied, $($gone.Count) removed; the copy has $($kept.Count)."
}

# Puts the copy back as the memory of a computer that has none, and says what it did in one line. A memory that is
# there is never written over.
function Restore-Memory([string]$From = (Get-MemoryCopyFolder), [string]$To = (Get-MemoryFolder)) {
    if (Test-Path -LiteralPath (Join-Path $To 'MEMORY.md')) { return 'memory: on this computer already, nothing put back.' }
    if (-not (Test-Path -LiteralPath (Join-Path $From 'MEMORY.md'))) { return 'memory: no copy to put back.' }
    if (-not (Test-Path -LiteralPath $To)) { New-Item -ItemType Directory -Force -Path $To | Out-Null }
    $kept = @(Get-ChildItem -LiteralPath $From -Filter '*.md' -File)
    foreach ($file in $kept) { Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $To $file.Name) -Force }
    return "memory: $($kept.Count) note(s) put back."
}
