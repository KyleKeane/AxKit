<#
.SYNOPSIS
  The readers of the pilot's records that tools\scores.ps1 and tools\frictions.ps1 both use: JSON lines and JSON
  files, a unit's file, its hand-backs, newest record and brings, and the two lists of kinds.

.DESCRIPTION
  Dot-source it after tools\ordinal.ps1 and the other helpers. Functions only: nothing runs when it is read. The script
  stays ASCII. ScoresScriptTests holds that both scripts dot-source it and define none of its functions again.

  Get-Text <value>                    the value as trimmed text, '' for $null.
  Get-Value <dictionary> <name>       a dictionary's value, else $null.
  ConvertTo-Moment <text>             a date as written in a record, or $null.
  Get-Serializer                      the calling script's one JSON reader.
  Read-JsonLines <file>               the dictionaries of a file of JSON lines; a line that does not read is passed over.
  Read-JsonFile <file>                a JSON file's document, $null when it is not there or does not read.
  Get-UnitFile <folder> <unit>        the unit's file of the folder, $null for none or a name that is a path.
  Select-RanHandBacks <calls>         of the calls given, the hand_back calls whose script ran (an exit code): the tries.
  Get-HandBacks <calls>               of one unit's hand_back calls whose script ran (the caller chooses them): Count,
                                      how many, and HeldAt, the place of the first that ended 0, or $null.
  Get-NewestRecord <records> <unit>   the unit's newest hand-back record, or $null.
  Get-UnitBrings <brings> <worktree>  the brings of a worktree; none for a record that names no worktree.
  Test-Mended <brings>                whether one of them was settled by hand.
  Get-UnitRound <unit file> <worktree>  a unit's round: the unit file's round, else the N of contrib-rN-..., else $null.
  Read-Readings <file>                the lines of readings.jsonl, a later line for a unit and reading in place of the earlier.
  Get-Count <dictionary> <name>       a record's count: a whole number, else 0.
  Format-Number <number>              a number as the pilot's lines write it (up to two decimals, invariant).
  Get-UnitRounds <units> <records> <places>  the units by round (ByRound) and those of no round (NoRound).
  Get-RoundMeasures <units> <usage> <records> <places>  the numbers of -Pilot's "By round" as data, one object a round, the
                                      lowest first: Round, Units, FirstTry, Flags, RefusedTries, High, Normal, Low,
                                      NotToMain, Opened, Settled, Start, End (and Names, Readings).
  Get-ScoreKinds                      the kinds of event a unit earns, the closed list: each is a branch of
                                      scores.ps1's Get-UnitEvents, and frictions.ps1 -Check holds the table to it.
  Get-FlagKinds <scores table>        the flags' kinds, as docs\axKit\scores.json names them (flagKinds).

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\pilot-records.ps1
#>

function Get-Text($Value) { if ($null -eq $Value) { return '' } return ([string]$Value).Trim() }

function Get-Value($Dictionary, [string]$Name) {
    if ($Dictionary -is [Collections.IDictionary] -and ([Collections.IDictionary]$Dictionary).Contains($Name)) { return $Dictionary[$Name] }
    return $null
}

function ConvertTo-Moment([string]$Text) {
    if (-not $Text) { return $null }
    $parsed = [DateTimeOffset]::MinValue
    if ([DateTimeOffset]::TryParse($Text, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeLocal, [ref]$parsed)) { return $parsed }
    return $null
}

function Get-Serializer {
    if ($null -eq $script:serializer) {
        Add-Type -AssemblyName System.Web.Extensions
        $script:serializer = New-Object System.Web.Script.Serialization.JavaScriptSerializer
        $script:serializer.MaxJsonLength = [int]::MaxValue
        $script:serializer.RecursionLimit = 1000
    }
    return $script:serializer
}

function Read-JsonLines([string]$Path) {
    $found = New-Object System.Collections.Generic.List[object]
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $found }
    $reader = Get-Serializer
    foreach ($line in [IO.File]::ReadLines($Path)) {
        if (-not $line.Trim()) { continue }
        try { $document = $reader.DeserializeObject($line) } catch { continue }
        if ($document -is [Collections.IDictionary]) { $found.Add($document) }
    }
    return $found
}

function Read-JsonFile([string]$Path) {
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $null }
    $reader = Get-Serializer
    try { return $reader.DeserializeObject([IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8)) } catch { return $null }
}

function Get-UnitFile([string]$Folder, [string]$Name) {
    if ($Name -match '[\\/:]' -or $Name.Contains('..')) { return $null }
    return (Read-JsonFile (Join-Path $Folder ($Name + '.json')))
}

# A hand_back call refused before its script ran (no exit code) is no try.
function Select-RanHandBacks($Calls) {
    return @($Calls | Where-Object { (Get-Value $_ 'tool') -eq 'hand_back' -and $null -ne (Get-Value $_ 'exit') })
}

function Get-HandBacks($Calls) {
    # An empty list a function returned arrives as $null, which a pipe would count as one call.
    $exits = @($Calls | Where-Object { $null -ne $_ } | ForEach-Object { "$(Get-Value $_ 'exit')" })
    $heldAt = $null
    for ($at = 0; $at -lt $exits.Count; $at++) { if ($exits[$at] -eq '0') { $heldAt = $at + 1; break } }
    return [pscustomobject]@{ Count = $exits.Count; HeldAt = $heldAt }
}

function Get-NewestRecord($Records, [string]$Unit) {
    $newest = @(Sort-Ordinal @($Records | Where-Object { (Get-Value $_ 'unit') -eq $Unit }) { [string](Get-Value $_ 'at') } | Select-Object -Last 1)
    if ($newest.Count -gt 0) { return $newest[0] }
    return $null
}

function Get-UnitBrings($Brings, [string]$Worktree) {
    if (-not $Worktree) { return @() }
    return @($Brings | Where-Object { (Get-Value $_ 'worktree') -eq $Worktree })
}

function Test-Mended($Brings) {
    return @($Brings | Where-Object { (Get-Value $_ 'settled') -eq 'by hand' }).Count -gt 0
}

# A unit's round: the unit file's "round" when it is a whole number, else the N of a worktree named contrib-rN-..., else $null.
function Get-UnitRound($UnitFile, [string]$Worktree) {
    $round = Get-Value $UnitFile 'round'
    if (($round -is [int] -or $round -is [long]) -and [int]$round -ge 0) { return [int]$round }
    $found = [regex]::Match($Worktree, '^contrib-r([0-9]+)-')
    if ($found.Success) { return [int]$found.Groups[1].Value }
    return $null
}

# The readings of readings.jsonl: a later line for the same unit and reading in place of the earlier.
function Read-Readings([string]$Path) {
    $byKey = [ordered]@{}
    foreach ($line in @(Read-JsonLines $Path)) {
        $unit = Get-Text (Get-Value $line 'unit')
        if (-not $unit) { continue }
        $byKey["$unit`t$(Get-Text (Get-Value $line 'reading'))"] = $line
    }
    return @($byKey.Values)
}

# A count in a record's field: a whole number, else 0.
function Get-Count($Data, [string]$Name) {
    $value = Get-Value $Data $Name
    if ($value -is [int] -or $value -is [long]) { return [int]$value }
    return 0
}

function Format-Number([double]$Value) { return $Value.ToString('0.##', [Globalization.CultureInfo]::InvariantCulture) }

# The units of each round: ByRound, a table of round to its unit names, and NoRound, the names of units no round is known for.
function Get-UnitRounds($Units, $Records, $Places) {
    $byRound = @{}
    $noRound = New-Object System.Collections.Generic.List[string]
    foreach ($unit in @($Units)) {
        $newest = Get-NewestRecord $Records $unit
        $round = Get-UnitRound (Get-UnitFile $Places['units'] $unit) (Get-Text (Get-Value $newest 'worktree'))
        if ($null -eq $round) { $noRound.Add($unit); continue }
        if (-not $byRound.ContainsKey($round)) { $byRound[$round] = New-Object System.Collections.Generic.List[string] }
        $byRound[$round].Add($unit)
    }
    return [pscustomobject]@{ ByRound = $byRound; NoRound = @($noRound) }
}

# The numbers behind "## By round" of frictions.ps1 -Pilot, one object a round, the lowest first: Round, Units (a count),
# FirstTry, Flags, RefusedTries (counts of the round), the readers' High, Normal, Low and NotToMain, Opened and Settled
# (the backlog's entries in the round's window), Start (the round's first hand-back record, or $null) and End (the next
# round's start, or $null), and Names (the units) and Readings (how many readings). $Places is the table Get-Places gives.
function Get-RoundMeasures($Units, $Usage, $Records, $Places) {
    $rounds = Get-UnitRounds $Units $Records $Places
    $byRound = $rounds.ByRound
    $held = @{}
    foreach ($names in $byRound.Values) {
        foreach ($unit in $names) {
            $calls = @($Usage | Where-Object { (Get-Value $_ 'server') -eq 'dev' -and (Get-Value $_ 'unit') -eq $unit })
            $heldAt = (Get-HandBacks (Select-RanHandBacks $calls)).HeldAt
            if (@($calls | Where-Object { (Get-Value $_ 'tool') -eq 'hand_back' }).Count -eq 0) {
                $tries = Get-Value (Get-NewestRecord @($Records | Where-Object { (Get-Value $_ 'verdict') -eq 'ok' }) $unit) 'tries'
                $heldAt = $null
                if (($tries -is [int] -or $tries -is [long]) -and [int]$tries -ge 1) { $heldAt = [int]$tries }
            }
            $held[$unit] = $heldAt
        }
    }
    $readings = @(Read-Readings $Places['readings'])
    $opened = @(Read-JsonLines $Places['backlog'] | ForEach-Object { ConvertTo-Moment ([string](Get-Value $_ 'time')) } | Where-Object { $null -ne $_ })
    $settled = @(Read-JsonLines $Places['settled'] | ForEach-Object { ConvertTo-Moment ([string](Get-Value $_ 'time')) } | Where-Object { $null -ne $_ })
    $numbers = @(Sort-Ordinal @($byRound.Keys | ForEach-Object { [int]$_ }) { '{0:D9}' -f [int]$_ })
    $starts = @{}
    foreach ($number in $numbers) {
        $times = @($Records | Where-Object { $byRound[$number] -contains (Get-Value $_ 'unit') } | ForEach-Object { ConvertTo-Moment ([string](Get-Value $_ 'at')) } | Where-Object { $null -ne $_ })
        $times = @(Sort-Ordinal $times { '{0:D20}' -f $_.UtcTicks })
        $starts[$number] = $(if ($times.Count -gt 0) { $times[0] } else { $null })
    }
    $measures = @()
    for ($at = 0; $at -lt $numbers.Count; $at++) {
        $number = $numbers[$at]
        $mine = @($byRound[$number])
        $first = @($mine | Where-Object { $held[$_] -eq 1 }).Count
        $flagCount = 0
        foreach ($unit in $mine) { $flagCount += @(Read-JsonLines (Join-Path $Places['reports'] "$unit.frictions.jsonl")).Count }
        $refused = 0
        foreach ($unit in $mine) { if ($null -ne $held[$unit]) { $refused += $held[$unit] - 1 } }
        $mineReadings = @($readings | Where-Object { $mine -contains (Get-Text (Get-Value $_ 'unit')) })
        $high = 0; $normal = 0; $low = 0; $toMain = 0
        foreach ($one in $mineReadings) { $high += Get-Count $one 'high'; $normal += Get-Count $one 'normal'; $low += Get-Count $one 'low'; $toMain += Get-Count $one 'toMain' }
        $from = $starts[$number]
        $until = $null
        for ($later = $at + 1; $later -lt $numbers.Count; $later++) { if ($null -ne $starts[$numbers[$later]]) { $until = $starts[$numbers[$later]]; break } }
        $openedCount = 0
        $settledCount = 0
        if ($null -ne $from) {
            $openedCount = @($opened | Where-Object { $_ -ge $from -and ($null -eq $until -or $_ -lt $until) }).Count
            $settledCount = @($settled | Where-Object { $_ -ge $from -and ($null -eq $until -or $_ -lt $until) }).Count
        }
        $measures += [pscustomobject]@{
            Round = $number; Units = $mine.Count; FirstTry = $first; Flags = $flagCount; RefusedTries = $refused
            High = $high; Normal = $normal; Low = $low; NotToMain = $toMain; Opened = $openedCount; Settled = $settledCount
            Start = $from; End = $until; Names = $mine; Readings = $mineReadings.Count
        }
    }
    return $measures
}

function Get-ScoreKinds {
    return @('hand-back-first', 'hand-back-second', 'hand-back-later', 'brought', 'bring-mended', 'test-seen-failing', 'server-steps', 'flag-retired')
}

function Get-FlagKinds($ScoresData) {
    return @(@($ScoresData.flagKinds) | Where-Object { $null -ne $_ } | ForEach-Object { Get-Text $_ })
}
