<#
.SYNOPSIS
  The record of brings: one line for each builder's worktree tools\bring.ps1 brought, kept in git's own folder of the
  checkout, and the one line about the worktrees that tools\session-start.ps1 prints from it.

.DESCRIPTION
  Dot-source it after tools\tracking-lines.ps1 and tools\ordinal.ps1. The script stays ASCII.

  A bring stages a builder's work with git cherry-pick -n, so git never sees the worktree's commits on main, and every
  worktree of a finished builder stood as "work main lacks" at every session's start (84 of them on 2026-12-22, one line
  each). Nobody could tell from the tools which were brought. This record says it.

  The record is axkit-brought.json in git's common folder of the checkout (git rev-parse --git-common-dir: the main
  checkout's .git, from a worktree as well), never a tracked file. A list one entry a line, read and written through
  tools\tracking-lines.ps1:
    {"worktree": "agent-a1b2", "stood": "<the commit the worktree stood on>", "head": "<the worktree's commit brought>",
     "time": "2026-12-22T10:00:00+01:00", "item": "<the -Item words>", "settled": "here"}
  "settled" is "here" when the bring settled every conflict itself, "by hand" when it stopped on one and left the rest
  to the coordinator (the work was staged all the same; an abort that follows is not written down). An entry of a
  bring that passed the hand-back's gate by bring.ps1 -NoHandBack ends with "noHandBack": "<the why given>"; an entry
  of a bring the hand-back's record let through has no such field.

  Write-BroughtLine <root> <worktree> <stood> <head> <item> <settledHere> [<noHandBack>] adds one entry;
  tools\bring.ps1 calls it, inside a try, when commits were brought.

  Get-WorktreesSummary <root> <list file> <shown as> gives the line of tools\session-start.ps1 about the worktrees
  (Line) and whether it asks for something (Asked), and writes the full list of names to the list file. Each worktree
  whose branch holds commits main lacks is one of three:
    brought             the record holds its name with the commit its branch stands on now (the maintainer may
                        remove it, by a named list: the assistant removes none);
    not yet brought     not in the record, and made (git made its folder of .git\worktrees) after the record's first
                        entry; or in it with another commit (its branch went on after the bring): named in the line,
                        and the only ones that make the line ask;
    made before the record of brings began
                        not in the record and older than its first entry (all of them, while the record is empty):
                        one count, not asked for, since nothing can tell those brought by hand from the others.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\bring-record.ps1
#>

# The record's file: axkit-brought.json in git's common folder of the checkout at $Root; '' when git gives none.
function Get-BroughtFile([string]$Root) {
    $ErrorActionPreference = 'Continue'
    $common = [string](@(& git -C $Root rev-parse --path-format=absolute --git-common-dir 2>$null) | Select-Object -First 1)
    if (-not $common.Trim()) { return '' }
    return (Join-Path $common.Trim() 'axkit-brought.json')
}

function Write-BroughtLine([string]$Root, [string]$Worktree, [string]$Stood, [string]$Head, [string]$Item, [bool]$SettledHere, [string]$NoHandBack = '') {
    $file = Get-BroughtFile $Root
    if (-not $file) { return }
    $open = '^\s*"brought":\s*\[\s*$'
    if (-not (Test-Path -LiteralPath $file)) {
        $start = "{`n  `"about`": `"The brings of builders' worktrees into this checkout, one a line: tools\\bring.ps1 writes them, tools\\session-start.ps1 reads them.`",`n  `"brought`": [`n  ]`n}`n"
        [IO.File]::WriteAllText($file, $start, (New-Object System.Text.UTF8Encoding $false))
    }
    $record = Read-TrackingFile $file $open
    if ($null -eq $record) { return }
    $settled = 'by hand'
    if ($SettledHere) { $settled = 'here' }
    $time = (Get-Date).ToString('yyyy-MM-ddTHH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture)
    $words = ($Item -replace '[\x00-\x1F]', ' ').Trim()
    $entry = '    {"worktree": ' + (ConvertTo-JsonText ($Worktree -replace '[\x00-\x1F]', '')) + ', "stood": ' + (ConvertTo-JsonText $Stood) +
        ', "head": ' + (ConvertTo-JsonText $Head) + ', "time": "' + $time + '", "item": ' + (ConvertTo-JsonText $words) +
        ', "settled": "' + $settled + '"'
    $passedOver = ($NoHandBack -replace '[\x00-\x1F]', ' ').Trim()
    if ($passedOver) { $entry += ', "noHandBack": ' + (ConvertTo-JsonText $passedOver) }
    $entry += '}'
    $entries = @(Get-TrackingEntries $record | Where-Object { $_.Trim() }) + @($entry)
    Save-TrackingFile $record ([string[]]$entries)
}

# Whether a bring of the record is on origin/main: a commit there, past the commit the worktree stood on and not older
# than the bring, changes every one of the files the bring carried. The record keeps no commit of main (the bring only
# stages), and a patch-id would not match a bring mended before its commit, so the files are what is compared.
function Test-BroughtPushed([string]$Root, [string]$Stood, [DateTimeOffset]$Time, [string[]]$Files) {
    $ErrorActionPreference = 'Continue'
    if (-not $Stood -or @($Files).Count -eq 0) { return $false }
    foreach ($line in @(& git -C $Root log --format='%H %cI' "$Stood..refs/remotes/origin/main" 2>$null)) {
        $commit, $when = ([string]$line) -split ' ', 2
        if ([DateTimeOffset]::Parse($when, [Globalization.CultureInfo]::InvariantCulture) -lt $Time) { continue }
        $changed = @(& git -C $Root -c core.quotepath=false diff --no-renames --name-only "$commit^" $commit 2>$null | ForEach-Object { ([string]$_).Trim() })
        if (@($Files | Where-Object { $changed -cnotcontains $_ }).Count -eq 0) { return $true }
    }
    return $false
}

# The record's entries, each with Worktree, Stood, Head, Item and Time (a DateTimeOffset); Readable is false when the
# file is there and does not read.
function Read-BroughtEntries([string]$Root) {
    $file = Get-BroughtFile $Root
    $found = New-Object System.Collections.ArrayList
    if (-not $file -or -not (Test-Path -LiteralPath $file)) { return [pscustomobject]@{ Readable = $true; Entries = @() } }
    try {
        $document = [IO.File]::ReadAllText($file) | ConvertFrom-Json -ErrorAction Stop
        foreach ($one in @($document.brought)) {
            if ($null -eq $one) { continue }
            $when = [DateTimeOffset]::Parse([string]$one.time, [Globalization.CultureInfo]::InvariantCulture)
            [void]$found.Add([pscustomobject]@{ Worktree = [string]$one.worktree; Stood = [string]$one.stood; Head = [string]$one.head; Item = [string]$one.item; Time = $when })
        }
    } catch {
        return [pscustomobject]@{ Readable = $false; Entries = @() }
    }
    return [pscustomobject]@{ Readable = $true; Entries = $found.ToArray() }
}

# When git made each worktree's folder of .git\worktrees, by the worktree's own folder (a path with forward slashes,
# lower case): each such folder's file gitdir names the worktree's .git file.
function Get-WorktreeBirths([string]$Root) {
    $births = @{}
    $file = Get-BroughtFile $Root
    if (-not $file) { return $births }
    $admin = Join-Path (Split-Path -Parent $file) 'worktrees'
    if (-not (Test-Path -LiteralPath $admin -PathType Container)) { return $births }
    foreach ($folder in @(Get-ChildItem -LiteralPath $admin -Directory)) {
        $pointer = Join-Path $folder.FullName 'gitdir'
        if (-not (Test-Path -LiteralPath $pointer)) { continue }
        $dotGit = ([IO.File]::ReadAllText($pointer)).Trim()
        $key = (Split-Path -Parent $dotGit) -replace '\\', '/'
        $births[$key.TrimEnd('/').ToLowerInvariant()] = $folder.CreationTime
    }
    return $births
}

function Get-WorktreesSummary([string]$Root, [string]$ListFile, [string]$ShownAs) {
    $ErrorActionPreference = 'Continue'
    # Every worktree on a branch other than main, with its folder, its branch and the commit it stands on.
    $worktrees = New-Object System.Collections.ArrayList
    $current = $null
    foreach ($text in @(& git -C $Root worktree list --porcelain 2>$null)) {
        $line = [string]$text
        if ($line.StartsWith('worktree ')) {
            $current = [pscustomobject]@{ Path = $line.Substring(9); Head = ''; Branch = '' }
            [void]$worktrees.Add($current)
        } elseif ($null -ne $current -and $line.StartsWith('HEAD ')) {
            $current.Head = $line.Substring(5).Trim()
        } elseif ($null -ne $current -and $line.StartsWith('branch refs/heads/')) {
            $current.Branch = $line.Substring('branch refs/heads/'.Length)
        }
    }
    $beside = @($worktrees | Where-Object { $_.Branch -and $_.Branch -ne 'main' })

    $record = Read-BroughtEntries $Root
    $since = $null
    foreach ($entry in @($record.Entries)) { if ($null -eq $since -or $entry.Time -lt $since) { $since = $entry.Time } }
    $births = $null

    $rows = New-Object System.Collections.ArrayList
    foreach ($one in $beside) {
        $ahead = [int]"$(& git -C $Root rev-list --count "main..$($one.Branch)" 2>$null)".Trim()
        if ($ahead -le 0) { continue }
        $name = Split-Path -Leaf $one.Path
        $state = 'not yet brought'
        $held = @($record.Entries | Where-Object { $_.Worktree -ieq $name })
        if (@($held | Where-Object { $_.Head -ieq $one.Head }).Count -gt 0) {
            $state = 'brought'
        } elseif ($held.Count -gt 0) {
            # Brought once, and its branch went on since: the work after the bring is not yet brought.
            $state = 'not yet brought'
        } elseif ($null -eq $since) {
            $state = 'made before the record of brings began'
        } else {
            if ($null -eq $births) { $births = Get-WorktreeBirths $Root }
            $key = ($one.Path -replace '\\', '/').TrimEnd('/').ToLowerInvariant()
            $made = $null
            if ($births.ContainsKey($key)) { $made = $births[$key] }
            elseif (Test-Path -LiteralPath $one.Path -PathType Container) { $made = [IO.Directory]::GetCreationTime($one.Path) }
            if ($null -ne $made -and ([DateTimeOffset]$made) -lt $since) { $state = 'made before the record of brings began' }
        }
        [void]$rows.Add([pscustomobject]@{ Name = $name; Branch = $one.Branch; Ahead = $ahead; State = $state })
    }

    if ($rows.Count -eq 0) {
        $count = "$($beside.Count) branches beside main"
        if ($beside.Count -eq 1) { $count = '1 branch beside main' }
        $line = "worktrees: $count, nothing unmerged: ok"
        if (-not $record.Readable) { return [pscustomobject]@{ Line = "worktrees: $count, nothing unmerged; the record of brings in git's folder does not read"; Asked = $true } }
        return [pscustomobject]@{ Line = $line; Asked = $false }
    }

    $notYet = @(Sort-Ordinal @($rows | Where-Object { $_.State -eq 'not yet brought' }) { $_.Name })
    $brought = @($rows | Where-Object { $_.State -eq 'brought' })
    $older = @($rows | Where-Object { $_.State -eq 'made before the record of brings began' })

    $written = $false
    try {
        $listed = @(Sort-Ordinal $rows { $_.State + "`t" + $_.Name } | ForEach-Object { "$($_.State): $($_.Name) ($($_.Branch), $($_.Ahead) commit(s) main lacks)" })
        [IO.Directory]::CreateDirectory((Split-Path -Parent $ListFile)) | Out-Null
        [IO.File]::WriteAllText($ListFile, (($listed -join "`n") + "`n"), (New-Object System.Text.UTF8Encoding $false))
        $written = $true
    } catch { $written = $false }

    $parts = @()
    if ($notYet.Count -gt 0) { $parts += "$($notYet.Count) not yet brought ($((@($notYet | ForEach-Object { $_.Name })) -join ', ')): bring each with tools\bring.ps1 once its checks pass" }
    if ($brought.Count -gt 0) { $parts += "$($brought.Count) brought, by the record of tools\bring.ps1 (the maintainer may remove them)" }
    if ($older.Count -gt 0) { $parts += "$($older.Count) made before the record of brings began" }
    if (-not $record.Readable) { $parts += "the record of brings in git's folder does not read" }
    $line = "worktrees: $($rows.Count) with work main lacks: " + ($parts -join '; ')
    if ($written) { $line += "; every name in $ShownAs" }
    $asked = ($notYet.Count -gt 0) -or (-not $record.Readable)
    if (-not $asked) { $line += ': ok' }
    return [pscustomobject]@{ Line = $line; Asked = $asked }
}
