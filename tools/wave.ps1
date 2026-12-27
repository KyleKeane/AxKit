<#
.SYNOPSIS
  The wave of builders: holds the start conditions of the briefs given before their builders start, and says the
  state of every unit briefed (-Status), one line a unit, keeping each as an entry of the list "builds" beside the
  checkout.

.DESCRIPTION
  A wave starts several builders from briefs at once (docs/axKit/working-process.md section 2). Until 2026-12-25 its
  conditions were held by care, and the night's builders were a list written by hand in the handoff (the tooling plan
  of 2026-12-25, section 2, "A wave starts", and its unit 10). This script holds them, and reads the state of each
  unit from the records the other tools write, so that no hand-made list of builders is kept.

  .\tools\wave.ps1 <brief> [<brief> ...], from the checkout's root, before the builders start. Each check is run
  whatever the one before it said, so that one run names every thing to mend; one line a check:
    brief     each brief has the lines a builder's brief must have: tools\brief.ps1 is run on it, its unit file
              written to a scratch folder and taken away again (the real one is written when the builder starts).
              brief.ps1's lines "# Not in the repository" are said under it as notes, never refused.
    pushed    the commit in hand is origin/main's, as this clone last saw it: a worktree is made from a pushed one.
    clean     the checkout holds no change not committed (git status --porcelain, untracked files included).
    files     no file is in two briefs given, in a brief and a unit in flight (one briefed, ready, taken, running or
              handed back, below), or in a brief and the changes not committed of any worktree (work not yet brought). A file
              is a unit file's line's first word that names a path of the repository (a pattern with * and ** and a
              folder ending in / are read as tools\hand-back.ps1 reads them); the lists every builder adds one entry
              to (docs\axKit\owed.json, quiet-keys.json, planted-faults.json) are passed over, as the bring joins
              them entry by entry.
    slots     at least one of the computer's test-run slots (tools\test-slot.ps1) is free now; else each holder is
              named, and the wave waits for one.
  Then one line, the builders in flight against the slots: the units running, taken, handed back and briefed (ready
  among them), and with the
  briefs given how many builders share the test slots, whose runs take turns. The last line is "wave: ok, <n>
  brief(s) may start." or "wave: refused, <n> to mend."

  .\tools\wave.ps1 -Status prints one line a unit of the unit files (%TEMP%\axkit-work\units\<unit>.json, written
  by tools\brief.ps1), "<unit>: <state>", with its worktree and its commit where they are known. The state is the
  last of these that holds, in this order:
    briefed       its unit file is there.
    running       its worktree is there and holds no hand-back that holds (none, refused, or of another state).
    handed back   Test-HandBack of tools\hand-back-record.ps1 says ok of its worktree.
    brought       the record of brings (tools\bring-record.ps1) holds its worktree at the commit the worktree stands
                  on now (or at any commit, when the worktree is gone).
    committed     main's log since the unit's base holds the commit of its work: the first commit whose message
                  names the unit (its name as a word), or the first commit after its bring that changes one of the
                  unit's files (a bring stages the work in a clean checkout, so the next commit that changes its
                  files holds it), whichever comes first.
    pushed        origin/main holds that commit.
  A unit's worktree is the one its hand-back record names (the record's unit and base the unit file's); before a
  hand-back, the worktree its builds entry names while it is taken (below); else the worktree that stands on the
  unit's base, is named by no record and by no taken entry, and whose changes not committed touch the most of the
  unit's files. A worktree with no change yet is found by none: its unit stays "briefed" until the builder writes
  its first file.

  The queue (tools\assign.ps1 gives its units to agents, the sprint's step 4 of 2026-12-26) adds three states, read
  from the unit's entry of the list "builds", over the one above:
    refused       the entry's State is refused (tools\assign.ps1 -Refuse): never offered again, whatever else holds.
    taken         the entry names who took it (Taken by) and no hand-back holds yet: from the take until the
                  hand-back, running included; then handed back, brought and the rest as above.
    ready         briefed, and its files meet none of the units taken, running or handed back nor the changes not
                  committed of any worktree (Get-Meetings, the collision check a wave's start makes too); a briefed
                  unit held back says by which file and which unit or worktree.
  A taken unit's line says who took it, when (UTC), its worktree and its Hours (the brief's line "Hours:"): until
  when it is held, or "no Hours: never expires".

  -Status also writes each unit as one entry of the list "builds" (the folder builds beside the checkout, the
  management repository's, or -Lists), through tools\items.ps1 and inside the lists' one lock: its title
  "<unit>: <the first words of its Done when>", its fields from the unit file (Role is its type when that is
  builder or writer; Hours and Strand the brief's optional lines), its State, Worktree, Commit, Since (when its State
  last changed) and Done (pushed); Taken by, Taken at, Why and Order are kept as the entry holds them (tools\assign.ps1
  writes the first three, the coordinator the Order). An entry is found again by its field Unit and written only when
  a value changed, so that a run that finds nothing new changes no file. A folder with no list.json of the lists'
  format is said and left alone: the list is made from the list.json this unit handed over, never by this script.

  tools\assign.ps1 dot-sources this script for the states, the collision check and the entries (shared code moves on
  its second use): dot-sourced, it defines its functions and runs nothing; the caller passes its own -Status,
  -Folder, -UnitsFolder, -RecordFolder and -Lists, which the dot-sourcing sets in the caller's scope.

  Other folders, for the tests: -Folder (the briefs, passed to tools\brief.ps1), -UnitsFolder (the unit files),
  -RecordFolder (the hand-back records), -Lists (the list "builds") and -SlotNames (the test-run slots' lock names,
  one text with commas). Git's optional locks are off for every git this script starts (GIT_OPTIONAL_LOCKS=0): a
  status read in a builder's worktree never takes its index's lock from under the builder.

  Exit code 0 when every check passed (and always for -Status), 1 when one did not, 2 on a usage error. It takes no
  switch named -Check: that name is the page checks' (tools\rules.ps1 -Check). The script stays ASCII.

.EXAMPLE
  .\tools\wave.ps1 u10-wave u14-locks
  .\tools\wave.ps1 -Status

.ROLE
  Group: coordinator
  For: coordinator
  Why: it holds the start of a wave of builders and writes the list of builds beside the checkout; a builder starts none
  Example: .\tools\wave.ps1 -Status
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0, ValueFromRemainingArguments = $true)][string[]]$Briefs = @(),
    [switch]$Status,
    [string]$Folder = '',
    [string]$UnitsFolder = '',
    [string]$RecordFolder = '',
    [string]$Lists = '',
    [string]$SlotNames = ''
)

# A line git or a child writes as an error must not end the script; every exit code is read instead.
$ErrorActionPreference = 'Continue'
# No git started here takes an optional lock (git status refreshing a builder's index): GIT_OPTIONAL_LOCKS.
$env:GIT_OPTIONAL_LOCKS = '0'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'siblings.ps1')
. (Join-Path $PSScriptRoot 'tracking-lines.ps1')
. (Join-Path $PSScriptRoot 'bring-record.ps1')
. (Join-Path $PSScriptRoot 'hand-back-record.ps1')
. (Join-Path $PSScriptRoot 'items.ps1')
. (Join-Path $PSScriptRoot 'test-slot.ps1')

# The states of a unit, in their order: a unit's state is the last that holds.
$stateWords = @('briefed', 'running', 'handed back', 'brought', 'committed', 'pushed')
# The lists every builder adds one entry to, which the bring joins entry by entry (tools\hand-back-record.ps1).
$entryLists = Get-EntryListPaths

# git in a folder, its lines; the exit code in $script:gitCode. The setting is this function's own.
function Invoke-GitAt([string]$Where, [string[]]$Words) {
    $ErrorActionPreference = 'Continue'
    $lines = @(& git -C $Where -c core.quotepath=false @Words 2>$null)
    $script:gitCode = $LASTEXITCODE
    return $lines
}

# Whether two commits are one: a short form is the start of the long. An empty one says nothing, and is taken as one.
function Test-SameCommit([string]$One, [string]$Two) {
    $first = $One.Trim()
    $second = $Two.Trim()
    if (-not $first -or -not $second) { return $true }
    return $first.StartsWith($second, [StringComparison]::OrdinalIgnoreCase) -or $second.StartsWith($first, [StringComparison]::OrdinalIgnoreCase)
}

# Whether a path (or pattern) names a file another names: two plain paths the same, a plain path the other's pattern
# matches, or two patterns whose parts before their first * are one the start of the other.
function Test-PathsMeet([string]$One, [string]$Two) {
    $wildOne = $One.Contains('*')
    $wildTwo = $Two.Contains('*')
    if (-not $wildOne -and -not $wildTwo) { return $One -ieq $Two }
    if (-not $wildOne) { return [regex]::IsMatch($One, (ConvertTo-PathRegex $Two), [Text.RegularExpressions.RegexOptions]::IgnoreCase) }
    if (-not $wildTwo) { return [regex]::IsMatch($Two, (ConvertTo-PathRegex $One), [Text.RegularExpressions.RegexOptions]::IgnoreCase) }
    $stemOne = $One.Substring(0, $One.IndexOf('*'))
    $stemTwo = $Two.Substring(0, $Two.IndexOf('*'))
    return $stemOne.StartsWith($stemTwo, [StringComparison]::OrdinalIgnoreCase) -or $stemTwo.StartsWith($stemOne, [StringComparison]::OrdinalIgnoreCase)
}

# The first of the paths given that one of the patterns names, or ''.
function Find-Meeting([string[]]$Paths, [string[]]$Patterns) {
    foreach ($path in @($Paths)) {
        foreach ($pattern in @($Patterns)) { if (Test-PathsMeet $path $pattern) { return $path } }
    }
    return ''
}

# The collision check, one sentence a meeting: the paths of one unit or brief ($Label names it) against the units
# given ($Others, each with Name, State and Data) and the changes not committed of the worktrees given, those named in
# $SkipTrees aside. A wave's start and the queue's readiness (tools\assign.ps1) both ask it.
function Get-Meetings([string[]]$Paths, [string]$Label, $Others, $Trees, [string[]]$SkipTrees = @()) {
    $found = @()
    if (@($Paths).Count -eq 0) { return $found }
    foreach ($other in @($Others)) {
        $met = Find-Meeting $Paths @(Get-UnitPaths $other.Data)
        if ($met) { $found += "$met is in $Label and the unit $($other.Name), $($other.State)" }
    }
    foreach ($tree in @($Trees)) {
        if (@($SkipTrees) -icontains $tree.Name) { continue }
        $changes = @(Get-OpenChanges $tree)
        if ($changes.Count -eq 0) { continue }
        $met = Find-Meeting $changes $Paths
        if ($met) { $found += "$met is in $Label and changed, not brought, in the worktree $($tree.Name)" }
    }
    return $found
}

# A worktree's folder name from its name or its full path.
function Get-TreeName([string]$Text) {
    $plain = $Text.Trim().TrimEnd('\', '/')
    if (-not $plain) { return '' }
    return (Split-Path -Leaf $plain)
}

# The role a unit is offered to: its type when that is builder or writer, else '' (offered to none).
function Get-UnitRole($Data) {
    $type = "$($Data.type)".Trim().ToLowerInvariant()
    if ($type -eq 'builder' -or $type -eq 'writer') { return $type }
    return ''
}

# A unit's time limit in hours (the brief's line "Hours:"), or $null for none: no default is ever picked.
function Get-UnitHours($Data) {
    if ($null -eq $Data -or $null -eq $Data.PSObject.Properties['hours']) { return $null }
    $number = [double]0
    if (-not [double]::TryParse((Get-PlainValue $Data.hours).Trim(), [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$number)) { return $null }
    if ($number -le 0) { return $null }
    return $number
}

# The moment a unit was taken, from its entry's Taken at (ISO, UTC), or $null when it does not read.
function Get-TakenTime($Held) {
    if ($Held -is [DateTime]) { return [DateTimeOffset]$Held.ToUniversalTime() }
    $when = [DateTimeOffset]::MinValue
    $styles = [Globalization.DateTimeStyles]::AssumeUniversal -bor [Globalization.DateTimeStyles]::AdjustToUniversal
    if ([DateTimeOffset]::TryParse("$Held".Trim(), [Globalization.CultureInfo]::InvariantCulture, $styles, [ref]$when)) { return $when }
    return $null
}

# A moment as the queue writes it: ISO, UTC, to the second.
function Format-QueueTime([DateTimeOffset]$When) {
    return $When.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", [Globalization.CultureInfo]::InvariantCulture)
}

# The unit files of a folder, each with its Name, Data and File, by name.
function Read-UnitFiles([string]$Where) {
    $found = @()
    if (-not (Test-Path -LiteralPath $Where -PathType Container)) { return $found }
    foreach ($file in @(Get-ChildItem -LiteralPath $Where -Filter *.json -File)) {
        $data = $null
        try { $data = [IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop } catch { $data = $null }
        if ($null -eq $data -or -not "$($data.unit)".Trim()) { continue }
        $found += [pscustomobject]@{ Name = "$($data.unit)".Trim(); Data = $data; File = $file.FullName }
    }
    return @(Sort-Ordinal $found { $_.Name })
}

# Every worktree of the checkout but the main one (git names it first): its Path, Name, Head and Branch.
function Get-Worktrees {
    $all = New-Object System.Collections.ArrayList
    $current = $null
    foreach ($text in @(Invoke-GitAt $root @('worktree', 'list', '--porcelain'))) {
        $line = [string]$text
        if ($line.StartsWith('worktree ')) {
            $path = ($line.Substring(9) -replace '/', '\').TrimEnd('\')
            $current = [pscustomobject]@{ Path = $path; Name = (Split-Path -Leaf $path); Head = ''; Branch = '' }
            [void]$all.Add($current)
        } elseif ($null -ne $current -and $line.StartsWith('HEAD ')) {
            $current.Head = $line.Substring(5).Trim()
        } elseif ($null -ne $current -and $line.StartsWith('branch refs/heads/')) {
            $current.Branch = $line.Substring('branch refs/heads/'.Length)
        }
    }
    return @($all | Select-Object -Skip 1)
}

# The files a worktree changed and did not commit, with forward slashes, untracked files one by one; read once each.
$openChanges = @{}
function Get-OpenChanges($Tree) {
    if ($openChanges.ContainsKey($Tree.Path)) { return $openChanges[$Tree.Path] }
    $paths = @()
    foreach ($text in @(Invoke-GitAt $Tree.Path @('status', '--porcelain', '--untracked-files=all'))) {
        $line = [string]$text
        if ($line.Length -lt 4) { continue }
        $path = $line.Substring(3)
        $arrow = $path.IndexOf(' -> ')
        if ($arrow -ge 0) { $path = $path.Substring($arrow + 4) }
        $path = $path.Trim().Trim('"')
        if ($entryLists -inotcontains $path) { $paths += $path }
    }
    $openChanges[$Tree.Path] = $paths
    return $paths
}

# The hand-back records: Unit, Worktree, Base, At (a DateTimeOffset, or the least one when it does not read), Verdict.
function Read-HandBackRecords([string]$Where) {
    $found = @()
    if (-not (Test-Path -LiteralPath $Where -PathType Container)) { return $found }
    foreach ($file in @(Get-ChildItem -LiteralPath $Where -Filter *.json -File)) {
        $data = $null
        try { $data = [IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop } catch { $data = $null }
        if ($null -eq $data -or -not "$($data.unit)".Trim() -or -not "$($data.worktree)".Trim()) { continue }
        $when = [DateTimeOffset]::MinValue
        if ($data.at -is [DateTime]) { $when = [DateTimeOffset]$data.at }
        else { [void][DateTimeOffset]::TryParse("$($data.at)", [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$when) }
        $found += [pscustomobject]@{ Unit = "$($data.unit)".Trim(); Worktree = "$($data.worktree)".Trim(); Base = "$($data.base)".Trim(); At = $when; Verdict = "$($data.verdict)" }
    }
    return $found
}

# Main's commits since a commit (all of main's, without one), the oldest first, along its first parents: Hash, Time
# (seconds since 1970), Message and Files. Read once for each base.
$mainLogs = @{}
function Get-MainLog([string]$From) {
    if ($mainLogs.ContainsKey($From)) { return $mainLogs[$From] }
    $range = 'main'
    if ($From) {
        [void](Invoke-GitAt $root @('cat-file', '-e', "$From^{commit}"))
        if ($script:gitCode -eq 0) { $range = "$From..main" }
    }
    $text = (@(Invoke-GitAt $root @('log', '--first-parent', '--reverse', '--no-renames', '--name-only', '--format=%x1e%H%x1f%ct%x1f%B%x1f', $range)) -join "`n")
    $commits = @()
    foreach ($chunk in $text.Split([char]0x1e)) {
        if (-not $chunk.Trim()) { continue }
        $parts = $chunk.Split([char]0x1f)
        if ($parts.Count -lt 4) { continue }
        $seconds = [long]0
        [void][long]::TryParse($parts[1].Trim(), [ref]$seconds)
        $changed = @($parts[3] -split "`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
        $commits += [pscustomobject]@{ Hash = $parts[0].Trim(); Time = $seconds; Message = $parts[2]; Files = $changed }
    }
    $mainLogs[$From] = $commits
    return $commits
}

# The entries of the list "builds" by their unit, in lower case.
function Get-EntriesByUnit($Entries) {
    $entryOf = @{}
    foreach ($item in @($Entries)) {
        $key = "$(Get-ItemValue $item.Document 'Unit')".Trim().ToLowerInvariant()
        if ($key -and -not $entryOf.ContainsKey($key)) { $entryOf[$key] = $item }
    }
    return $entryOf
}

# The worktree a taken entry names (its field Worktree while Taken by holds a name), or ''.
function Get-TakenTree($Entry) {
    if ($null -eq $Entry -or -not "$(Get-ItemValue $Entry.Document 'Taken by')".Trim()) { return '' }
    return "$(Get-ItemValue $Entry.Document 'Worktree')".Trim()
}

# The state of each unit of the unit files, with the entries of the list "builds" ($Entries, as Get-ListItems gives
# them; none for a list not read): Name, State, Rank (the place of the state the records give, in $stateWords),
# Worktree (a name, or ''), WorktreePath (the full path a taken entry names, or ''), Commit (a hash, or ''), Data,
# TakenBy, TakenAt, Refused, Why, Order (a number, or $null) and HeldBack (the meetings that keep a briefed unit from
# ready). Two steps: what the records say (git, slow), then the queue's states from the entries (Set-QueueStates,
# quick), which tools\assign.ps1 -Next makes again inside the lists' lock on the entries read there.
function Get-UnitStates($Units, $Entries = @()) {
    $trees = @(Get-Worktrees)
    $results = @(Get-RecordStates $Units $Entries $trees)
    Set-QueueStates $results $Entries $trees
    return $results
}

# The first step: each unit's state as the records give it (briefed to pushed), its worktree and its commit.
function Get-RecordStates($Units, $Entries, $Trees) {
    $trees = @($Trees)
    $records = @(Read-HandBackRecords (Get-HandBackFolder $RecordFolder))
    $brings = Read-BroughtEntries $root
    $named = @{}
    foreach ($record in $records) { $named[$record.Worktree.ToLowerInvariant()] = $true }

    # The worktrees the taken entries name: no other unit is found in those.
    $entryOf = Get-EntriesByUnit $Entries
    $claimed = @{}
    foreach ($item in @($entryOf.Values)) {
        $leaf = Get-TreeName (Get-TakenTree $item)
        if ($leaf) { $claimed[$leaf.ToLowerInvariant()] = $true }
    }

    $results = @()
    foreach ($unit in @($Units)) {
        $base = "$($unit.Data.base)".Trim()
        $patterns = @(Get-UnitPaths $unit.Data)
        $storedTree = Get-TakenTree $entryOf[$unit.Name.ToLowerInvariant()]

        # Its worktree: the one its latest hand-back record names; else the one its taken entry names; else the best
        # match by the files not committed.
        $record = @($records | Where-Object { $_.Unit -ieq $unit.Name -and (Test-SameCommit $_.Base $base) } | Sort-Object -Property At -Descending) | Select-Object -First 1
        $treeName = ''
        if ($null -ne $record) {
            $treeName = $record.Worktree
        } elseif ($storedTree) {
            $treeName = Get-TreeName $storedTree
        } elseif ($patterns.Count -gt 0 -and $base) {
            $best = 0
            foreach ($tree in $trees) {
                if ($named.ContainsKey($tree.Name.ToLowerInvariant()) -or $claimed.ContainsKey($tree.Name.ToLowerInvariant()) -or -not (Test-SameCommit $tree.Head $base)) { continue }
                $count = @(@(Get-OpenChanges $tree) | Where-Object { (Find-Meeting @($_) $patterns) -ne '' }).Count
                if ($count -gt $best) { $best = $count; $treeName = $tree.Name }
            }
        }
        $tree = $null
        if ($treeName) { $tree = @($trees | Where-Object { $_.Name -ieq $treeName }) | Select-Object -First 1 }

        $handedBack = $false
        if ($null -ne $tree -and $null -ne $record) { $handedBack = (Test-HandBack $tree.Path $RecordFolder).Ok }
        $running = ($null -ne $tree) -and -not $handedBack

        $bringTime = $null
        if ($treeName) {
            foreach ($entry in @($brings.Entries)) {
                if ($entry.Worktree -ine $treeName) { continue }
                if ($null -ne $tree -and $entry.Head -ine $tree.Head) { continue }
                if ($null -eq $bringTime -or $entry.Time -gt $bringTime) { $bringTime = $entry.Time }
            }
        }
        $brought = $null -ne $bringTime

        # Its commit: the first of main's since its base whose message names it, or that follows its bring and
        # changes one of its files.
        $commit = ''
        $wordPattern = '(?<![A-Za-z0-9_-])' + [regex]::Escape($unit.Name) + '(?![A-Za-z0-9_-])'
        $after = [long]0
        if ($brought) { $after = $bringTime.ToUnixTimeSeconds() }
        foreach ($one in @(Get-MainLog $base)) {
            $byName = [regex]::IsMatch($one.Message, $wordPattern, [Text.RegularExpressions.RegexOptions]::IgnoreCase)
            $byBring = $brought -and $one.Time -ge $after -and $patterns.Count -gt 0 -and (Find-Meeting $one.Files $patterns) -ne ''
            if ($byName -or $byBring) { $commit = $one.Hash; break }
        }
        $committed = $commit -ne ''
        $pushed = $false
        if ($committed) {
            [void](Invoke-GitAt $root @('merge-base', '--is-ancestor', $commit, 'origin/main'))
            $pushed = $script:gitCode -eq 0
        }

        $holds = @($true, $running, $handedBack, $brought, $committed, $pushed)
        $at = 0
        for ($i = 0; $i -lt $holds.Count; $i++) { if ($holds[$i]) { $at = $i } }
        $results += [pscustomobject]@{
            Name = $unit.Name; State = $stateWords[$at]; Rank = $at; Found = $treeName; Worktree = $treeName; WorktreePath = ''
            Commit = $commit; Data = $unit.Data; TakenBy = ''; TakenAt = ''; Refused = $false; Why = ''; Order = $null; HeldBack = @()
        }
    }
    return $results
}

# The second step, on the states of the first (changed in place): each unit's fields from its entry as $Entries hold
# it now, then refused (it stays refused), taken (from the take until a hand-back holds), and ready (briefed, its files
# meeting none of the units taken, running or handed back, nor any worktree's work not brought).
function Set-QueueStates($States, $Entries, $Trees) {
    $entryOf = Get-EntriesByUnit $Entries
    foreach ($one in @($States)) {
        $entry = $entryOf[$one.Name.ToLowerInvariant()]
        $one.State = $stateWords[$one.Rank]
        $one.Worktree = $one.Found
        $one.WorktreePath = ''
        $one.TakenBy = ''
        $one.TakenAt = ''
        $one.Refused = $false
        $one.Why = ''
        $one.Order = $null
        $one.HeldBack = @()
        if ($null -eq $entry) { continue }
        $one.TakenBy = "$(Get-ItemValue $entry.Document 'Taken by')".Trim()
        $one.TakenAt = Get-PlainValue (Get-ItemValue $entry.Document 'Taken at')
        $one.Refused = "$(Get-ItemValue $entry.Document 'State')".Trim() -ieq 'refused'
        $one.Why = "$(Get-ItemValue $entry.Document 'Why')".Trim()
        $number = [decimal]0
        if ([decimal]::TryParse((Get-PlainValue (Get-ItemValue $entry.Document 'Order')).Trim(), [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$number)) { $one.Order = $number }
        $storedTree = Get-TakenTree $entry
        if ($storedTree -and $one.Rank -lt 2) { $one.Worktree = Get-TreeName $storedTree }
        if ($storedTree -and [IO.Path]::IsPathRooted($storedTree) -and (Get-TreeName $storedTree) -ieq $one.Worktree) { $one.WorktreePath = $storedTree }
        if ($one.Refused) { $one.State = 'refused' }
        elseif ($one.TakenBy -and $one.Rank -lt 2) { $one.State = 'taken' }
    }
    $busy = @(@($States) | Where-Object { @('taken', 'running', 'handed back') -contains $_.State })
    foreach ($one in @(@($States) | Where-Object { $_.State -eq 'briefed' })) {
        $met = @(Get-Meetings @(Get-UnitPaths $one.Data) "the unit $($one.Name)" $busy $Trees)
        if ($met.Count -eq 0) { $one.State = 'ready' } else { $one.HeldBack = $met }
    }
}

# One unit's line: "<unit>: <state>", and after it what is known: who took it, when and for how long, its worktree
# and commit, why it was refused, what holds it back.
function Format-UnitLine($One) {
    $parts = @()
    if ($One.State -eq 'taken') {
        $parts += "by $($One.TakenBy)"
        $when = Get-TakenTime $One.TakenAt
        if ($null -ne $when) { $parts += "at $(Format-QueueTime $when)" }
    }
    if ($One.Worktree) { $parts += "worktree $($One.Worktree)" }
    if ($One.Commit) { $parts += "commit $($One.Commit.Substring(0, [Math]::Min(8, $One.Commit.Length)))" }
    if ($One.State -eq 'taken') {
        $hours = Get-UnitHours $One.Data
        $when = Get-TakenTime $One.TakenAt
        if ($null -eq $hours) { $parts += 'no Hours: never expires' }
        elseif ($null -eq $when) { $parts += "$($hours.ToString([Globalization.CultureInfo]::InvariantCulture)) hours, from a time that does not read" }
        else {
            $until = $when.AddHours($hours)
            $words = "$($hours.ToString([Globalization.CultureInfo]::InvariantCulture)) hours, until $(Format-QueueTime $until)"
            if ([DateTimeOffset]::UtcNow -gt $until) { $words += ', past: -Expire gives it back' }
            $parts += $words
        }
    }
    if ($One.State -eq 'refused' -and $One.Why) { $parts += $One.Why }
    if (@($One.HeldBack).Count -gt 0) {
        $words = "held back: $(@($One.HeldBack)[0])"
        if (@($One.HeldBack).Count -gt 1) { $words += " (and $(@($One.HeldBack).Count - 1) more)" }
        $parts += $words
    }
    $line = "$($One.Name): $($One.State)"
    if ($parts.Count -gt 0) { $line += ' (' + ($parts -join ', ') + ')' }
    return $line
}

# The title of a unit's entry: "<unit>: <the first eight words of its Done when>", ending before a bracket.
function Get-EntryTitle($One) {
    $words = @()
    foreach ($word in @("$($One.Data.doneWhen)".Trim() -split '\s+' | Where-Object { $_ })) {
        if ($words.Count -ge 8 -or $word.StartsWith('(')) { break }
        $words += $word
    }
    if ($words.Count -eq 0) { return $One.Name }
    return "$($One.Name): " + ($words -join ' ').TrimEnd(',', ';', ':', '.')
}

# One unit as its entry of the list "builds" ($Items, read inside the lists' one lock the caller holds), found by its
# Unit or made; written only when a value changed. $true when it was written.
function Set-BuildsEntry($Items, $One, $Config, [string]$Where) {
    $existing = @($Items | Where-Object { "$(Get-ItemValue $_.Document 'Unit')".Trim() -ieq $One.Name }) | Select-Object -First 1
    if ($null -ne $existing) {
        $document = $existing.Document
        $file = $existing.File
        $before = ConvertTo-ListJson $document
    } else {
        $title = Get-EntryTitle $One
        $document = New-ListItem $title $Config
        $stem = Get-FileStem $title
        $file = Join-Path $Where ($stem + '.json')
        $n = 2
        while (Test-Path -LiteralPath $file) { $file = Join-Path $Where ("$stem $n.json"); $n++ }
        $before = ''
    }
    $data = $One.Data
    if ("$(Get-ItemValue $document 'State')" -cne $One.State -or -not "$(Get-ItemValue $document 'Since')".Trim()) {
        $now = (Get-Date).ToString("yyyy-MM-dd'T'HH:mm", [Globalization.CultureInfo]::InvariantCulture)
        $document = Set-ItemValue $document 'Since' $now $Config
    }
    $treeValue = $One.Worktree
    if ($One.WorktreePath) { $treeValue = $One.WorktreePath }
    $hours = Get-UnitHours $data
    if ($null -eq $hours) { $hours = '' }
    $values = [ordered]@{
        'Unit'      = $One.Name
        'State'     = $One.State
        'Worktree'  = $treeValue
        'Commit'    = $One.Commit
        'Role'      = (Get-UnitRole $data)
        'Strand'    = "$($data.strand)".Trim()
        'Hours'     = $hours
        'Taken by'  = $One.TakenBy
        'Taken at'  = $One.TakenAt
        'Why'       = $One.Why
        'Item'      = "$($data.item)"
        'Model'     = "$($data.model)"
        'Type'      = "$($data.type)"
        'Class'     = "$($data.class)"
        'Files'     = (@($data.files) | ForEach-Object { "$_" }) -join "`n"
        'Tests'     = (@($data.tests) | ForEach-Object { "$_" }) -join ', '
        'Scripts'   = (@($data.scripts) | ForEach-Object { "$_" }) -join ', '
        'Done when' = "$($data.doneWhen)"
        'Base'      = "$($data.base)"
        'Done'      = ($One.State -eq 'pushed')
    }
    foreach ($key in $values.Keys) { $document = Set-ItemValue $document $key $values[$key] $Config }
    if ((ConvertTo-ListJson $document) -ceq $before) { return $false }
    Save-ListItem $file $document
    return $true
}

# The list "builds" of the call: -Lists, else the folder builds of the management repository beside the checkout.
function Get-BuildsFolder {
    if ($Lists.Trim()) { return [IO.Path]::GetFullPath($Lists) }
    return (Join-Path (Get-BesideFolder 'axkit-management') 'builds')
}

# -Status, of wave.ps1 and tools\assign.ps1 alike: inside the lists' one lock, each unit's state from the records and
# its entry, one line a unit, then each unit written as its entry; one line says what was written.
function Invoke-StatusRun($Units, [string]$Where) {
    $config = Get-ListConfig $Where
    $lock = $null
    if ($null -ne $config) { $lock = Enter-ListLock $Where }
    try {
        $items = @()
        if ($null -ne $config) { $items = @(Get-ListItems $Where) }
        $states = @(Get-UnitStates $Units $items)
        foreach ($one in $states) { Write-Host (Format-UnitLine $one) }
        if ($null -eq $config) {
            Write-Host "builds list: $Where has no list.json of the lists' format (axkit-list 2), so nothing is written; the coordinator makes the list from the list.json of the wave tool's unit."
            return
        }
        if ($null -eq $lock) { Write-Host 'builds list: another writer kept the lists'' lock, so nothing is written this run.'; return }
        $written = 0
        $unchanged = 0
        foreach ($one in $states) {
            if (Set-BuildsEntry $items $one $config $Where) { $written++ } else { $unchanged++ }
        }
        Write-Host "builds list: $written entr$(if ($written -eq 1) { 'y' } else { 'ies' }) written, $unchanged unchanged, in $Where."
    } finally {
        Exit-ListLock $lock
    }
}

# Dot-sourced (tools\assign.ps1): the functions above are the caller's, and nothing below runs.
if ($MyInvocation.InvocationName -eq '.') { return }

# ---- the call ----
$names = @(@($Briefs) | ForEach-Object { "$_" -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
if ($Status -and $names.Count -gt 0) {
    Write-Host 'Give briefs or -Status, not both: .\tools\wave.ps1 <brief> [<brief> ...], or .\tools\wave.ps1 -Status.'
    exit 2
}
if (-not $Status -and $names.Count -eq 0) {
    Write-Host 'Give the briefs of the wave, or -Status: .\tools\wave.ps1 <brief> [<brief> ...], or .\tools\wave.ps1 -Status.'
    exit 2
}
$unitsAt = if ($UnitsFolder.Trim()) { [IO.Path]::GetFullPath($UnitsFolder) } else { Join-Path ([IO.Path]::GetTempPath()) 'axkit-work\units' }
$units = @(Read-UnitFiles $unitsAt)

if ($Status) {
    if ($units.Count -eq 0) {
        Write-Host "No unit file in $unitsAt`: no unit is briefed."
        exit 0
    }
    Invoke-StatusRun $units (Get-BuildsFolder)
    exit 0
}

# ---- a wave's start ----
$refusals = 0
function Write-Check([bool]$Ok, [string]$Id, [string]$Said, [string[]]$Lines = @()) {
    $word = if ($Ok) { 'ok' } else { 'refused' }
    if (-not $Ok) { $script:refusals++ }
    Write-Host "${word}: ${Id}: $Said"
    foreach ($line in @($Lines)) { Write-Host "    $line" }
}

# brief: each through tools\brief.ps1, its unit file in a scratch folder of its own.
$shell = [Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('axkit-work\wave-check\' + [Guid]::NewGuid().ToString('N'))
$given = @()
$briefFaults = @()
$briefNotes = @()
$index = 0
try {
    foreach ($name in $names) {
        $index++
        $own = Join-Path $scratch ([string]$index)
        $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $PSScriptRoot 'brief.ps1'), $name, '-UnitsFolder', $own)
        if ($Folder.Trim()) { $arguments += @('-Folder', $Folder) }
        $said = @(& $shell @arguments 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
        if ($code -eq 2) {
            $briefFaults += "${name}: " + ((@($said | Where-Object { -not $_.StartsWith('#') } | ForEach-Object { $_.Trim() } | Where-Object { $_ })) -join ' ')
            continue
        }
        $notes = @($said | Where-Object { $_.StartsWith('# Not in the repository: ') } | ForEach-Object { "${name}: " + $_.Substring(2) })
        $briefNotes += $notes
        if ($code -eq 1) {
            $briefNotes += "${name}: its files are not read, since tools\brief.ps1 stops at the commit not pushed (the line pushed)."
            continue
        }
        $file = @(Get-ChildItem -LiteralPath $own -Filter *.json -File -ErrorAction SilentlyContinue) | Select-Object -First 1
        $data = $null
        if ($null -ne $file) { try { $data = [IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8) | ConvertFrom-Json -ErrorAction Stop } catch { $data = $null } }
        if ($null -eq $data) { $briefFaults += "${name}: tools\brief.ps1 ended with exit code $code and wrote no unit file that reads."; continue }
        $given += [pscustomobject]@{ Brief = $name; Name = "$($data.unit)".Trim(); Data = $data; Paths = @(Get-UnitPaths $data) }
    }
} finally {
    if (Test-Path -LiteralPath $scratch) { Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue }
}
if ($briefFaults.Count -gt 0) {
    Write-Check $false 'brief' "$($briefFaults.Count) of $($names.Count) brief(s) lack what a builder's brief must have (tools\brief.ps1 says which):" (@($briefFaults) + @($briefNotes))
} else {
    Write-Check $true 'brief' "each of the $($names.Count) brief(s) has its required lines." $briefNotes
}

# pushed: the commit in hand is origin/main's.
$head = "$(@(Invoke-GitAt $root @('rev-parse', 'HEAD')) | Select-Object -First 1)".Trim()
$remote = "$(@(Invoke-GitAt $root @('rev-parse', '--verify', '--quiet', 'origin/main')) | Select-Object -First 1)".Trim()
$short = if ($head.Length -ge 8) { $head.Substring(0, 8) } else { $head }
if ($head -and $head -eq $remote) {
    Write-Check $true 'pushed' "the commit in hand, $short, is origin/main's."
} else {
    Write-Check $false 'pushed' "the commit in hand, $short, is not origin/main's: push first, a builder's worktree is made from a pushed commit."
}

# clean: the checkout holds no change not committed.
$dirty = @(Invoke-GitAt $root @('status', '--porcelain', '--untracked-files=all') | Where-Object { "$_".Trim() })
if ($dirty.Count -eq 0) {
    Write-Check $true 'clean' 'the checkout holds no change not committed.'
} else {
    Write-Check $false 'clean' "the checkout holds $($dirty.Count) change(s) not committed: commit or take them away first." @($dirty | Select-Object -First 10 | ForEach-Object { "$_".Trim() })
}

# files: no file in two briefs, in a brief and a unit in flight, or in a brief and a worktree's work not brought.
# A brief given again after its builder started is not held against its own unit file or its own worktree.
$ownNames = @($given | ForEach-Object { $_.Name })
# The list "builds" is read for the units taken and refused (the queue's states), not written: -Status writes it.
$buildsAt = Get-BuildsFolder
$entries = @()
if ($null -ne (Get-ListConfig $buildsAt)) { $entries = @(Get-ListItems $buildsAt) }
$everyState = @(Get-UnitStates $units $entries)
$states = @($everyState | Where-Object { $ownNames -inotcontains $_.Name })
$ownTrees = @($everyState | Where-Object { $ownNames -icontains $_.Name -and $_.Worktree } | ForEach-Object { $_.Worktree })
$inFlight = @($states | Where-Object { @('briefed', 'ready', 'taken', 'running', 'handed back') -contains $_.State })
$allTrees = @(Get-Worktrees)
$meetings = @()
for ($i = 0; $i -lt $given.Count; $i++) {
    for ($j = $i + 1; $j -lt $given.Count; $j++) {
        $met = Find-Meeting $given[$i].Paths $given[$j].Paths
        if ($met) { $meetings += "$met is in the brief $($given[$i].Brief) (unit $($given[$i].Name)) and the brief $($given[$j].Brief) (unit $($given[$j].Name))" }
    }
    $meetings += @(Get-Meetings $given[$i].Paths "the brief $($given[$i].Brief) (unit $($given[$i].Name))" $inFlight $allTrees $ownTrees)
}
if ($meetings.Count -eq 0) {
    Write-Check $true 'files' "no file is in two briefs, in a unit in flight ($($inFlight.Count)) or in a worktree's work not brought."
} else {
    Write-Check $false 'files' "$($meetings.Count) file(s) in two units at once: a brief waits until the other is brought, or its files are parted." $meetings
}

# slots: at least one test-run slot is free now.
$slotList = @()
if ($SlotNames.Trim()) { $slotList = @($SlotNames -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
else { $slotList = @(1..$testRuns | ForEach-Object { Get-TestSlotName $_ }) }
$freeSlots = @($slotList | Where-Object { Test-LockFree $_ })
if ($freeSlots.Count -gt 0) {
    Write-Check $true 'slots' "$($freeSlots.Count) of the $($slotList.Count) test slot(s) free now."
} else {
    Write-Check $false 'slots' "none of the $($slotList.Count) test slot(s) is free now: wait for one (tools\slots.ps1 says who holds each)." @($slotList | ForEach-Object { "${_}: $(Get-HeldLockWords $_)" })
}

# The builders in flight against the slots.
$running = @($states | Where-Object { $_.State -eq 'running' } | ForEach-Object { $_.Name })
$taken = @($states | Where-Object { $_.State -eq 'taken' } | ForEach-Object { $_.Name })
$handed = @($states | Where-Object { $_.State -eq 'handed back' } | ForEach-Object { $_.Name })
$waiting = @($states | Where-Object { $_.State -eq 'briefed' -or $_.State -eq 'ready' } | ForEach-Object { $_.Name })
$flightWords = "builders in flight: $($running.Count) running"
if ($running.Count -gt 0) { $flightWords += " ($($running -join ', '))" }
$flightWords += ", $($taken.Count) taken"
if ($taken.Count -gt 0) { $flightWords += " ($($taken -join ', '))" }
$flightWords += ", $($handed.Count) handed back"
if ($handed.Count -gt 0) { $flightWords += " ($($handed -join ', '))" }
$flightWords += ", $($waiting.Count) briefed and not found running"
if ($waiting.Count -gt 0) { $flightWords += " ($($waiting -join ', '))" }
$together = $running.Count + $taken.Count + $names.Count
$flightWords += "; with the $($names.Count) brief(s) given, $together builder(s) against $($slotList.Count) test slot(s)"
if ($together -gt $slotList.Count) { $flightWords += ', whose test runs take turns' }
Write-Host ($flightWords + '.')

if ($refusals -eq 0) {
    Write-Host "wave: ok, $($names.Count) brief(s) may start."
    exit 0
}
Write-Host "wave: refused, $refusals to mend."
exit 1
