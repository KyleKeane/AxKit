<#
.SYNOPSIS
  The assignment queue: gives each ready unit of the list "builds" to exactly one agent that asks (-Next), gives a
  taken unit back when its Hours have passed (-Expire) or at the coordinator's word (-Release), refuses one for good
  (-Refuse), and says every unit's state (-Status).

.DESCRIPTION
  The ecosystem sprint's step 4 (the maintainer's yes of 2026-12-26): the builds list becomes the queue. A unit is
  briefed when tools\brief.ps1 wrote its unit file; ready when its files meet none of the units taken, running or
  handed back nor any worktree's work not brought; taken by one agent, with the moment it was taken; then handed
  back, brought, committed and pushed as tools\wave.ps1 reads them from the records; or refused. The states, the
  collision check and the entries are tools\wave.ps1's own, which this script dot-sources (one function each, never
  copied); its header says each state.

  The forms, each alone:
    -Next -Role <builder|writer> -Agent <id> -Worktree <full path>
        Under the lists' one lock (tools\items.ps1, the lock tools\item.ps1 and wave.ps1 take), takes the first ready
        unit whose unit file's type is the role, by its entry's Order (a number the coordinator writes; a unit without
        one after those with one) then its name, and writes Taken by (the agent), Taken at (UTC) and the worktree on
        its entry. The collision check passes over the changes of the worktree that asks (-Worktree), committed or
        not: they never hold a unit back from it; the same files changed in another worktree still do. Its brief is brief-<unit>.md in the folder of the briefs, else the brief there whose line "Unit:"
        names it; a unit whose brief is in neither is passed over and said. It prints ONE JSON line and nothing else on
        standard output, in ASCII (any other character as \uXXXX):
          {"unit":"<name>","brief":"<full path>","unitFile":"<full path>","report":"<full path>","takenAt":"<ISO UTC>"}
        with exit 0; the report is the file the hand-back reads, reports\<unit>.md beside the units folder, as
        tools\brief.ps1 names it. When none is ready: {"unit":null,"why":"<one sentence: none ready, or each held back
        by which collision>"}, exit 3. An agent that asks again from the worktree where it holds a taken unit is given
        that unit again (the same line, its first takenAt), and nothing is written; another agent's ask from that
        worktree is refused. A unit whose unit file says "contributor": false (tools\brief.ps1 writes it for a unit
        that loses run_tests or hand_back on the development server, DM-10.5) is passed over to the next ready unit;
        when no other is ready the answer names it: "<unit> is for a builder of the coordinator's, never a
        contributor (DM-10.5)". A unit file without the field is given as ever; -Status shows such a unit as
        "ready, for a builder". Any other failure: exit 1, the reason on standard error.
    -Status
        One line a unit, as tools\wave.ps1 -Status (the same function), with ready, taken and refused among the
        states, and each unit written as its entry.
    -Expire
        Every taken unit whose Hours (the brief's line "Hours:") have passed since it was taken without a hand-back
        is given back: its Taken by, Taken at and worktree are emptied, one line each with the state it is in now. A
        unit without Hours never expires; the last line counts both.
    -Release -Unit <name>
        The coordinator gives a taken unit back, as -Expire does; a unit not taken is refused (exit 1).
    -Refuse -Unit <name> -Why <words>
        The unit's State is refused, with the words in its field Why: never offered again. A unit brought, committed
        or pushed is not refused (exit 1).

  -Folder (the briefs, else ..\axkit-management\.process), -UnitsFolder (the unit files, else
  %TEMP%\axkit-work\units), -RecordFolder (the hand-back records) and -Lists (the list "builds", else
  ..\axkit-management\builds) name other folders, for the tests and the coordinator's trials. A list folder without
  a list.json of the lists' format is refused (exit 1): the list is made from the list.json the coordinator copies.
  Exit 2 when no form or more than one is given. It takes no switch named -Check: that name is the page checks'. The
  script stays ASCII.

.EXAMPLE
  .\tools\assign.ps1 -Status
  .\tools\assign.ps1 -Next -Role builder -Agent agent-a1 -Worktree C:\work\axkit\.claude\worktrees\agent-a1
  .\tools\assign.ps1 -Expire
  .\tools\assign.ps1 -Refuse -Unit u22-assign -Why 'its files are parted into two units'

.ROLE
  Group: coordinator
  For: coordinator, scripts
  Why: it gives the units of the builds list to agents and writes that list beside the checkout; a builder is given its unit and takes none
  Example: .\tools\assign.ps1 -Status
#>
[CmdletBinding()]
param(
    [switch]$Next,
    [string]$Role = '',
    [string]$Agent = '',
    [string]$Worktree = '',
    [switch]$Status,
    [switch]$Expire,
    [switch]$Release,
    [switch]$Refuse,
    [string]$Unit = '',
    [string]$Why = '',
    [string]$Folder = '',
    [string]$UnitsFolder = '',
    [string]$RecordFolder = '',
    [string]$Lists = ''
)

# A line git or a child writes as an error must not end the script; every exit code is read instead.
$ErrorActionPreference = 'Continue'
# The states, the collision check and the entries: tools\wave.ps1's, dot-sourced with this call's own folders, which
# the dot-sourcing sets in this scope.
. (Join-Path $PSScriptRoot 'wave.ps1') -Status:$Status -Folder $Folder -UnitsFolder $UnitsFolder -RecordFolder $RecordFolder -Lists $Lists

# A failure: its reason on standard error, and the exit code.
function Stop-WithReason([string]$Reason, [int]$Code = 1) {
    [Console]::Error.WriteLine($Reason)
    exit $Code
}

# One JSON line in ASCII on standard output, every other character written as \uXXXX.
function Write-JsonLine($Value) {
    $json = ConvertTo-Json -InputObject $Value -Compress -Depth 4
    $ascii = [regex]::Replace($json, '[^\x00-\x7F]', { param($found) '\u{0:x4}' -f [int][char]$found.Value })
    [Console]::Out.WriteLine($ascii)
}

# The brief of a unit: brief-<unit>.md in the folder of the briefs, else the brief there whose line "Unit:" names the
# unit; '' when neither is there.
function Find-BriefPath([string]$Where, [string]$Name) {
    $own = Join-Path $Where "brief-$Name.md"
    if (Test-Path -LiteralPath $own -PathType Leaf) { return $own }
    if (-not (Test-Path -LiteralPath $Where -PathType Container)) { return '' }
    $line = '(?im)^[ \t]*Unit:[ \t]*' + [regex]::Escape($Name) + '[ \t]*$'
    foreach ($file in @(Sort-Ordinal @(Get-ChildItem -LiteralPath $Where -Filter 'brief-*.md' -File) { $_.Name })) {
        if ([regex]::IsMatch([IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8), $line)) { return $file.FullName }
    }
    return ''
}

# $true when the unit file says "contributor": false (tools\brief.ps1 writes it, DM-10.5); no field, or any other value, is no.
function Test-NotForContributor($Data) {
    if ($null -eq $Data -or $null -eq $Data.PSObject.Properties['contributor']) { return $false }
    return ($Data.contributor -is [bool] -and -not $Data.contributor)
}

# -Status says such a unit, once ready, as ready, for a builder: wave.ps1's line, its state word extended.
$script:WaveUnitLine = ${function:Format-UnitLine}
function Format-UnitLine($One) {
    $line = & $script:WaveUnitLine $One
    if ($One.State -eq 'ready' -and (Test-NotForContributor $One.Data)) {
        $line = $line.Insert($One.Name.Length + 2 + 'ready'.Length, ', for a builder')
    }
    return $line
}

# The units in the order they are offered: by Order (none after every number), then by name.
function Get-OfferOrder($Candidates) {
    $all = @($Candidates)
    $numbers = [decimal[]]@($all | Where-Object { $null -ne $_.Order } | ForEach-Object { [decimal]$_.Order } | Select-Object -Unique)
    [Array]::Sort($numbers)
    return @(Sort-Ordinal $all {
            if ($null -eq $_.Order) { return "1`t" + $_.Name }
            return ("0`t{0:D6}`t{1}" -f [Array]::IndexOf($numbers, [decimal]$_.Order), $_.Name)
        })
}

# A unit's state now, as its line says it, without its name in front.
function Get-StateWords($States, [string]$Name) {
    $one = $States[$Name.ToLowerInvariant()]
    if ($null -eq $one) { return 'not found' }
    return (Format-UnitLine $one).Substring($one.Name.Length + 2)
}

# Gives a taken unit back: its Taken by, Taken at and worktree emptied on its entry.
function Clear-Taken($Items, $One, $Config, [string]$Where) {
    $One.TakenBy = ''
    $One.TakenAt = ''
    $One.WorktreePath = ''
    $One.Worktree = ''
    $One.State = 'briefed'
    [void](Set-BuildsEntry $Items $One $Config $Where)
}

# The states of every unit again, after a write, each written as its entry; the new states by name.
function Update-AllEntries($Units, $Config, [string]$Where) {
    $items = @(Get-ListItems $Where)
    $now = @{}
    foreach ($one in @(Get-UnitStates $Units $items)) {
        [void](Set-BuildsEntry $items $one $Config $Where)
        $now[$one.Name.ToLowerInvariant()] = $one
    }
    return $now
}

# ---- the call ----
$forms = @(@($Next, $Status, $Expire, $Release, $Refuse) | Where-Object { $_ }).Count
if ($forms -ne 1) {
    Stop-WithReason 'Give one form: .\tools\assign.ps1 -Next -Role <builder|writer> -Agent <id> -Worktree <full path>, -Status, -Expire, -Release -Unit <name>, or -Refuse -Unit <name> -Why <words>.' 2
}
$unitsAt = if ($UnitsFolder.Trim()) { [IO.Path]::GetFullPath($UnitsFolder) } else { Join-Path ([IO.Path]::GetTempPath()) 'axkit-work\units' }
$briefsAt = if ($Folder.Trim()) { [IO.Path]::GetFullPath($Folder) } else { Join-Path (Get-BesideFolder 'axkit-management') '.process' }
$listAt = Get-BuildsFolder
$units = @(Read-UnitFiles $unitsAt)

if ($Status) {
    if ($units.Count -eq 0) {
        Write-Host "No unit file in $unitsAt`: no unit is briefed."
        exit 0
    }
    Invoke-StatusRun $units $listAt
    exit 0
}

if ($Next) {
    $asked = $Role.Trim().ToLowerInvariant()
    if ($asked -ne 'builder' -and $asked -ne 'writer') { Stop-WithReason "-Role is builder or writer, and '$Role' is neither." }
    $who = $Agent.Trim()
    if (-not $who) { Stop-WithReason '-Agent names the agent that asks (its id).' }
    if (-not $Worktree.Trim() -or -not [IO.Path]::IsPathRooted($Worktree.Trim())) { Stop-WithReason "-Worktree is the full path of the agent's worktree, and '$Worktree' is not a full path." }
    $treePath = [IO.Path]::GetFullPath($Worktree.Trim()).TrimEnd('\')
    $config = Get-ListConfig $listAt
    if ($null -eq $config) { Stop-WithReason "The builds list $listAt has no list.json of the lists' format (axkit-list 2): the coordinator makes it from the queue's list.json first." }
    # What the records say (git, the slow part) is read before the lock; the entries, the queue's states and the take
    # inside it, so that two asks take turns over the list alone. A take another ask made meanwhile is in the entries
    # read inside the lock, and the collision check is made again on them.
    # The worktree that asks is left out of the worktrees read: its own changes, committed or not, never hold a unit
    # back from it (work carried into a fresh worktree must not collide with itself); another worktree's still do.
    $trees = @(Get-Worktrees | Where-Object { $_.Path.TrimEnd('\') -ine $treePath })
    $states = @(Get-RecordStates $units @(Get-ListItems $listAt) $trees 6>$null)
    foreach ($tree in $trees) { [void](Get-OpenChanges $tree) }
    # The lock's own line (another writer holds it) is not written: standard output holds the one JSON line alone.
    $lock = Enter-ListLock $listAt 6>$null
    if ($null -eq $lock) { Stop-WithReason "Another writer kept the lists' lock for two minutes: nothing was taken; ask again." }
    $given = $null
    $whyNone = ''
    try {
        $items = @(Get-ListItems $listAt)
        Set-QueueStates $states $items $trees

        # The worktree already holds a taken unit: the same agent is given it again, another is refused.
        $held = @($states | Where-Object { $_.State -eq 'taken' -and $_.WorktreePath -and $_.WorktreePath.TrimEnd('\') -ieq $treePath }) | Select-Object -First 1
        if ($null -ne $held) {
            if ($held.TakenBy -cne $who) { Stop-WithReason "The worktree $treePath holds the unit $($held.Name), taken by $($held.TakenBy): one unit a worktree." }
            $given = $held
        } else {
            $passed = @()
            $candidates = @(Get-OfferOrder @($states | Where-Object { $_.State -eq 'ready' -and (Get-UnitRole $_.Data) -eq $asked }))
            foreach ($one in $candidates) {
                if (-not (Find-BriefPath $briefsAt $one.Name)) { $passed += "$($one.Name) has no brief in $briefsAt"; continue }
                # DM-10.5: a unit that loses run_tests or hand_back on the development server is for a builder of the
                # coordinator's, never a contributor: passed over; a unit file without the field is given as ever.
                if (Test-NotForContributor $one.Data) { $passed += "$($one.Name) is for a builder of the coordinator's, never a contributor (DM-10.5)"; continue }
                $one.TakenBy = $who
                $one.TakenAt = Format-QueueTime ([DateTimeOffset]::UtcNow)
                $one.WorktreePath = $treePath
                $one.Worktree = Get-TreeName $treePath
                $one.State = 'taken'
                [void](Set-BuildsEntry $items $one $config $listAt)
                $given = $one
                break
            }
            if ($null -eq $given) {
                $held = @($states | Where-Object { $_.State -eq 'briefed' -and (Get-UnitRole $_.Data) -eq $asked } | ForEach-Object { "$($_.Name) is held back, $(@($_.HeldBack) -join '; ')" })
                $reasons = @($held) + @($passed)
                if ($reasons.Count -eq 0) { $whyNone = "None ready: no unit of the role $asked waits to be taken." }
                else { $whyNone = "None ready for the role ${asked}: " + ($reasons -join '; ') + '.' }
            }
        }
    } catch {
        Stop-WithReason "The queue could not be read: $($_.Exception.Message)"
    } finally {
        Exit-ListLock $lock
    }
    if ($null -eq $given) {
        Write-JsonLine ([ordered]@{ unit = $null; why = $whyNone })
        exit 3
    }
    $unitFile = @($units | Where-Object { $_.Name -ieq $given.Name } | ForEach-Object { $_.File }) | Select-Object -First 1
    $report = Join-Path (Join-Path (Split-Path -Parent $unitsAt) 'reports') "$($given.Name).md"
    $takenWhen = Get-TakenTime $given.TakenAt
    $takenText = if ($null -ne $takenWhen) { Format-QueueTime $takenWhen } else { "$($given.TakenAt)" }
    Write-JsonLine ([ordered]@{ unit = $given.Name; brief = (Find-BriefPath $briefsAt $given.Name); unitFile = "$unitFile"; report = $report; takenAt = $takenText })
    exit 0
}

# -Expire, -Release and -Refuse write the list: its list.json first, then the lock.
$config = Get-ListConfig $listAt
if ($null -eq $config) { Stop-WithReason "The builds list $listAt has no list.json of the lists' format (axkit-list 2): the coordinator makes it from the queue's list.json first." }
$lock = Enter-ListLock $listAt
if ($null -eq $lock) { Stop-WithReason "Another writer kept the lists' lock for two minutes: nothing was written." }
try {
    $items = @(Get-ListItems $listAt)
    $states = @(Get-UnitStates $units $items)

    if ($Expire) {
        $moment = [DateTimeOffset]::UtcNow
        $expired = @()
        $within = 0
        $never = 0
        foreach ($one in @($states | Where-Object { $_.State -eq 'taken' })) {
            $hours = Get-UnitHours $one.Data
            if ($null -eq $hours) { $never++; continue }
            $when = Get-TakenTime $one.TakenAt
            if ($null -ne $when -and $moment -le $when.AddHours($hours)) { $within++; continue }
            $expired += [pscustomobject]@{ Name = $one.Name; Words = "taken by $($one.TakenBy) at $($one.TakenAt), its $($hours.ToString([Globalization.CultureInfo]::InvariantCulture)) hours passed without a hand-back" }
            Clear-Taken $items $one $config $listAt
        }
        $now = @{}
        if ($expired.Count -gt 0) { $now = Update-AllEntries $units $config $listAt }
        foreach ($one in $expired) { Write-Host "$($one.Name): $($one.Words): given back, now $(Get-StateWords $now $one.Name)" }
        Write-Host "expire: $($expired.Count) given back, $within taken within their Hours, $never taken without Hours (never expire)."
        exit 0
    }

    $name = $Unit.Trim()
    if (-not $name) { Stop-WithReason 'Name the unit: -Unit <name>.' }
    $one = @($states | Where-Object { $_.Name -ieq $name }) | Select-Object -First 1
    if ($null -eq $one) { Stop-WithReason "No unit file of the name $name in $unitsAt." }

    if ($Release) {
        if ($one.State -ne 'taken') { Stop-WithReason "$($one.Name) is $($one.State), not taken: nothing to give back." }
        $words = "taken by $($one.TakenBy) at $($one.TakenAt)"
        Clear-Taken $items $one $config $listAt
        $now = Update-AllEntries $units $config $listAt
        Write-Host "$($one.Name): $words`: given back by the coordinator, now $(Get-StateWords $now $one.Name)"
        exit 0
    }

    # -Refuse
    $reason = $Why.Trim()
    if (-not $reason) { Stop-WithReason 'Say why the unit is refused: -Why <words>.' }
    if ($one.State -eq 'refused') { Stop-WithReason "$($one.Name) is refused already ($($one.Why))." }
    if (@('brought', 'committed', 'pushed') -contains $one.State) { Stop-WithReason "$($one.Name) is $($one.State): its work came to main, so it is not refused." }
    $one.State = 'refused'
    $one.Refused = $true
    $one.Why = $reason
    [void](Set-BuildsEntry $items $one $config $listAt)
    Write-Host "$($one.Name): refused, never offered again: $reason"
    exit 0
} finally {
    Exit-ListLock $lock
}
