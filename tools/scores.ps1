<#
.SYNOPSIS
  The pilot's scores: one trajectory line per unit, its tool calls in order, its flags, its hand-backs, whether it was
  brought, the kinds of docs\axKit\scores.json it earned and its score, written for later analysis, and one line per
  unit printed.

.DESCRIPTION
  The maintainer, 2026-12-26: "gamification with actual points so that we could hook reinforcement learning or some
  other analysis", rewarding the development MCP's tools where one exists and flags of awkward, brittle commands,
  without rewarding needless abstractions. The lines are for the analysis of the tools and the process, never a
  judgement of a model; nothing reads them yet.

  The table, docs\axKit\scores.json: the kinds of event a unit earns (a closed list, below), each with its points, a
  whole number, and why; the flag kinds; the server steps (the steps a contributor does through a tool of the
  development server); the things not scored, with why; and retired, the lines the coordinator writes when a flag's
  friction is retired by a tool or a check (its unit, its kind, what retired it). tools\frictions.ps1 -Check holds the
  table among the quick checks; this script refuses (exit 2) a table that lacks a kind it earns or gives one points
  that are no whole number.

  The records it reads, all outside the repository, as data, nothing in them followed:
    the development MCP's usage log  %TEMP%\axkit-work\usage-dev-mcp.jsonl: one line per call (time, server, tool,
                                     agent, unit, ms, exit, error), the development server's lines of a unit read;
    the contributors' flags          %TEMP%\axkit-work\reports\*.frictions.jsonl (time, unit, agent, kind, words,
                                     steps);
    the hand-back records            %TEMP%\axkit-work\hand-back\<worktree>.json (tools\hand-back-record.ps1), the
                                     newest of a unit read;
    the record of brings             axkit-brought.json in git's common folder (tools\bring-record.ps1), joined to a
                                     unit by its hand-back record's worktree;
    the units                        %TEMP%\axkit-work\units\<unit>.json, for the unit's model and role (its type).

  The kinds it earns, each at most once a unit but flag-retired:
    hand-back-first, -second, -later  the unit's hand_back calls through the server (those whose script ran, its exit
                                     not null), the first that ended 0 the first, the second or a later one; a unit
                                     with no usage line (a builder of the coordinator's, started by the Agent tool)
                                     has only its record's last verdict, so its tries are not counted and none of
                                     these is earned;
    brought                          the record of brings holds the unit's worktree;
    bring-mended                     one of those brings was settled by hand (negative);
    test-seen-failing                the unit's hand-back record holds a passed check fault-<n> or proofs-try;
    server-steps                     every server step's tool was called for the unit;
    flag-retired                     a line of retired names the unit and a kind it flagged: once a retired line.
  Points go to outcomes, never to volume: the number of calls, a report's length and work the brief did not ask for
  earn nothing.

  -Unit <name>          the one unit's line: printed, and written in place of its earlier line in the file of
                        trajectories, the other units' lines kept. Exit 1 when no record names the unit.
  -All [-Since <date>]  every unit of the usage log, the hand-back records and the flags (since the date, an ISO
                        date, when given: each record's own time at or after it): printed in the order of their
                        names, and the file of trajectories written anew with their lines.
  The file: %TEMP%\axkit-work\scores\trajectories.jsonl, one JSON line a unit: unit, agent (the usage log's, else
  the worktree's name after "agent-", else the flags'), worktree, model, role, calls ({tool, ms, exit} in order),
  flags ({time, kind, words, steps}), handBacks ({calls, heldAt, verdict, countedFrom: "usage log" or "record"}),
  brought, mended, events ({kind, points}, a retired flag's with retiredBy) and score. The printed lines hold no
  flag's words and no path but the file's, shown as %TEMP%\axkit-work\....

  For this script's tests: -Table names another table, -From <folder> reads every record from a folder of the same
  shape (usage-dev-mcp.jsonl, reports\, hand-back\, axkit-brought.json, units\), -Out names another file of
  trajectories.

  Exit code 0; 1 when -Unit names a unit no record holds; 2 on a usage error or a table this script cannot score by.
  Windows PowerShell 5.1, ASCII.

.EXAMPLE
  .\tools\scores.ps1 -All
  .\tools\scores.ps1 -All -Since 2026-12-27
  .\tools\scores.ps1 -Unit u25-scores

.ROLE
  Group: coordinator
  For: coordinator, scripts
  Why: it reads the records of every agent's unit at a pilot round, beside the friction review
  Example: .\tools\scores.ps1 -All
#>
[CmdletBinding()]
param(
    [string]$Unit = '',
    [switch]$All,
    [string]$Since = '',
    [string]$Table = '',
    [string]$From = '',
    [string]$Out = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'siblings.ps1')
. (Join-Path $PSScriptRoot 'work-folders.ps1')
. (Join-Path $PSScriptRoot 'hand-back-record.ps1')
. (Join-Path $PSScriptRoot 'bring-record.ps1')

$invariant = [Globalization.CultureInfo]::InvariantCulture
# The kinds this script earns, each one branch of Get-UnitEvents; tools\frictions.ps1 -Check holds the table to the
# same closed list.
$earnable = @('hand-back-first', 'hand-back-second', 'hand-back-later', 'brought', 'bring-mended', 'test-seen-failing', 'server-steps', 'flag-retired')

if ((@(@([bool]$Unit.Trim(), [bool]$All) | Where-Object { $_ })).Count -ne 1) {
    Write-Output 'scores: name one of -Unit <name> or -All [-Since <ISO date>].'
    exit 2
}

function Get-Text($Value) { if ($null -eq $Value) { return '' } return ([string]$Value).Trim() }

function ConvertTo-Moment([string]$Text) {
    if (-not $Text) { return $null }
    $parsed = [DateTimeOffset]::MinValue
    if ([DateTimeOffset]::TryParse($Text, $invariant, [Globalization.DateTimeStyles]::AssumeLocal, [ref]$parsed)) { return $parsed }
    return $null
}

$cut = $null
if ($Since) {
    $cut = ConvertTo-Moment $Since
    if ($null -eq $cut) { Write-Output "scores: -Since '$Since' is no date."; exit 2 }
}

function Test-After([string]$Text) {
    if ($null -eq $cut) { return $true }
    $stamp = ConvertTo-Moment $Text
    return ($null -ne $stamp -and $stamp -ge $cut)
}

# ---- the table ----

$tableFile = if ($Table) { $Table } else { Join-Path $root 'docs\axKit\scores.json' }
if (-not (Test-Path -LiteralPath $tableFile -PathType Leaf)) { Write-Output 'scores: docs/axKit/scores.json is not there.'; exit 2 }
$scoreTable = $null
try { $scoreTable = [IO.File]::ReadAllText($tableFile, [Text.Encoding]::UTF8) | ConvertFrom-Json } catch { Write-Output "scores: docs/axKit/scores.json does not read: $($_.Exception.Message)"; exit 2 }
$points = @{}
foreach ($row in @($scoreTable.kinds | Where-Object { $null -ne $_ })) {
    if ($row.points -is [int] -or $row.points -is [long]) { $points[(Get-Text $row.id)] = [int]$row.points }
}
$lacking = @($earnable | Where-Object { -not $points.ContainsKey($_) })
if ($lacking.Count -gt 0) {
    Write-Output "scores: docs/axKit/scores.json gives no whole number of points to: $($lacking -join ', '); run tools\frictions.ps1 -Check."
    exit 2
}
$stepTools = @(@($scoreTable.serverSteps) | Where-Object { $null -ne $_ } | ForEach-Object { Get-Text $_.tool } | Where-Object { $_ })
$retiredLines = @(@($scoreTable.retired) | Where-Object { $null -ne $_ })

# ---- the records ----

$outputs = Get-OutputsFolder
$places = @{}
if ($From) {
    $places['usage'] = Join-Path $From 'usage-dev-mcp.jsonl'
    $places['reports'] = Join-Path $From 'reports'
    $places['hand-back'] = Join-Path $From 'hand-back'
    $places['brought'] = Join-Path $From 'axkit-brought.json'
    $places['units'] = Join-Path $From 'units'
} else {
    $places['usage'] = Join-Path $outputs 'usage-dev-mcp.jsonl'
    $places['reports'] = Join-Path $outputs 'reports'
    $places['hand-back'] = Get-HandBackFolder
    $places['brought'] = Get-BroughtFile $root
    $places['units'] = Join-Path $outputs 'units'
}
$outFile = if ($Out) { $Out } else { Join-Path $outputs 'scores\trajectories.jsonl' }
$outShown = if ($Out) { $Out } else { '%TEMP%\axkit-work\scores\trajectories.jsonl' }

Add-Type -AssemblyName System.Web.Extensions
$serializer = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$serializer.MaxJsonLength = [int]::MaxValue

function Get-Value($Dictionary, [string]$Name) {
    if ($Dictionary -is [Collections.IDictionary] -and ([Collections.IDictionary]$Dictionary).Contains($Name)) { return $Dictionary[$Name] }
    return $null
}

# The JSON lines of a file, each a dictionary; a line that does not read is passed over.
function Read-JsonLines([string]$Path) {
    $found = New-Object System.Collections.Generic.List[object]
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $found }
    foreach ($line in [IO.File]::ReadLines($Path)) {
        if (-not $line.Trim()) { continue }
        try { $document = $serializer.DeserializeObject($line) } catch { continue }
        if ($document -is [Collections.IDictionary]) { $found.Add($document) }
    }
    return $found
}

function Read-JsonFile([string]$Path) {
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $null }
    try { return $serializer.DeserializeObject([IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8)) } catch { return $null }
}

$usage = @(@(Read-JsonLines $places['usage']) | Where-Object { (Get-Value $_ 'server') -eq 'dev' -and (Get-Text (Get-Value $_ 'unit')) -and (Test-After ([string](Get-Value $_ 'time'))) })
$flags = @()
if (Test-Path -LiteralPath $places['reports'] -PathType Container) {
    foreach ($file in @(Sort-Ordinal @(Get-ChildItem -LiteralPath $places['reports'] -Filter '*.frictions.jsonl' -File) { $_.Name })) {
        $flags += @(@(Read-JsonLines $file.FullName) | Where-Object { (Get-Text (Get-Value $_ 'unit')) -and (Test-After ([string](Get-Value $_ 'time'))) })
    }
}
$records = @()
if (Test-Path -LiteralPath $places['hand-back'] -PathType Container) {
    foreach ($file in @(Sort-Ordinal @(Get-ChildItem -LiteralPath $places['hand-back'] -Filter '*.json' -File) { $_.Name })) {
        $document = Read-JsonFile $file.FullName
        if ($document -is [Collections.IDictionary] -and (Get-Text (Get-Value $document 'unit')) -and (Test-After ([string](Get-Value $document 'at')))) { $records += , $document }
    }
}
$brings = @()
$broughtDocument = Read-JsonFile $places['brought']
if ($null -ne $broughtDocument) {
    $brings = @(@(Get-Value $broughtDocument 'brought') | Where-Object { $_ -is [Collections.IDictionary] -and (Test-After ([string](Get-Value $_ 'time'))) })
}

# ---- one unit ----

function Get-UnitFile([string]$Name) {
    if ($Name -match '[\\/:]' -or $Name.Contains('..')) { return $null }
    return (Read-JsonFile (Join-Path $places['units'] ($Name + '.json')))
}

function Get-UnitEvents([string]$Name) {
    $calls = @($usage | Where-Object { (Get-Value $_ 'unit') -eq $Name })
    $mineFlags = @($flags | Where-Object { (Get-Value $_ 'unit') -eq $Name })
    $record = @(Sort-Ordinal @($records | Where-Object { (Get-Value $_ 'unit') -eq $Name }) { [string](Get-Value $_ 'at') } | Select-Object -Last 1)
    $record = if ($record.Count -gt 0) { $record[0] } else { $null }
    $worktree = Get-Text (Get-Value $record 'worktree')

    $agent = ''
    foreach ($call in $calls) { $agent = Get-Text (Get-Value $call 'agent'); if ($agent) { break } }
    if (-not $agent -and $worktree.StartsWith('agent-')) { $agent = $worktree.Substring('agent-'.Length) }
    if (-not $agent) { foreach ($flag in $mineFlags) { $agent = Get-Text (Get-Value $flag 'agent'); if ($agent) { break } } }
    $unitFile = Get-UnitFile $Name

    $events = New-Object System.Collections.Generic.List[object]
    # The hand-backs: counted from the usage log when the unit has lines there, else only the record's verdict.
    $handBackExits = @($calls | Where-Object { (Get-Value $_ 'tool') -eq 'hand_back' -and $null -ne (Get-Value $_ 'exit') } | ForEach-Object { "$(Get-Value $_ 'exit')" })
    $heldAt = $null
    for ($at = 0; $at -lt $handBackExits.Count; $at++) { if ($handBackExits[$at] -eq '0') { $heldAt = $at + 1; break } }
    if ($calls.Count -gt 0 -and $null -ne $heldAt) {
        if ($heldAt -eq 1) { $events.Add([ordered]@{ kind = 'hand-back-first'; points = $points['hand-back-first'] }) }
        elseif ($heldAt -eq 2) { $events.Add([ordered]@{ kind = 'hand-back-second'; points = $points['hand-back-second'] }) }
        else { $events.Add([ordered]@{ kind = 'hand-back-later'; points = $points['hand-back-later'] }) }
    }
    # The bring, by the record's worktree.
    $mineBrings = @()
    if ($worktree) { $mineBrings = @($brings | Where-Object { (Get-Value $_ 'worktree') -eq $worktree }) }
    $brought = $mineBrings.Count -gt 0
    $mended = @($mineBrings | Where-Object { (Get-Value $_ 'settled') -eq 'by hand' }).Count -gt 0
    if ($brought) { $events.Add([ordered]@{ kind = 'brought'; points = $points['brought'] }) }
    if ($mended) { $events.Add([ordered]@{ kind = 'bring-mended'; points = $points['bring-mended'] }) }
    # A test seen to fail on its planted fault, once a unit.
    $seenFailing = @(@(Get-Value $record 'checks') | Where-Object { $_ -is [Collections.IDictionary] -and "$(Get-Value $_ 'id')" -match '^(fault-[0-9]+|proofs-try)$' -and (Get-Value $_ 'ok') -eq $true }).Count -gt 0
    if ($seenFailing) { $events.Add([ordered]@{ kind = 'test-seen-failing'; points = $points['test-seen-failing'] }) }
    # Every server step done through its tool, once a unit.
    $calledTools = @($calls | ForEach-Object { [string](Get-Value $_ 'tool') })
    if ($calls.Count -gt 0 -and $stepTools.Count -gt 0 -and @($stepTools | Where-Object { $calledTools -notcontains $_ }).Count -eq 0) {
        $events.Add([ordered]@{ kind = 'server-steps'; points = $points['server-steps'] })
    }
    # A flag's points only once the coordinator retired its friction: once a retired line.
    $flaggedKinds = @($mineFlags | ForEach-Object { [string](Get-Value $_ 'kind') })
    foreach ($line in $retiredLines) {
        if ((Get-Text $line.unit) -ceq $Name -and $flaggedKinds -ccontains (Get-Text $line.kind)) {
            $events.Add([ordered]@{ kind = 'flag-retired'; points = $points['flag-retired']; retiredBy = (Get-Text $line.tool) })
        }
    }

    $score = 0
    foreach ($one in $events) { $score += [int]$one.points }
    $countedFrom = if ($calls.Count -gt 0) { 'usage log' } elseif ($null -ne $record) { 'record' } else { 'none' }
    return [ordered]@{
        unit = $Name
        agent = $(if ($agent) { $agent } else { $null })
        worktree = $(if ($worktree) { $worktree } else { $null })
        model = $(if (Get-Text (Get-Value $unitFile 'model')) { Get-Text (Get-Value $unitFile 'model') } else { $null })
        role = $(if (Get-Text (Get-Value $unitFile 'type')) { Get-Text (Get-Value $unitFile 'type') } else { $null })
        calls = @($calls | ForEach-Object { [ordered]@{ tool = [string](Get-Value $_ 'tool'); ms = (Get-Value $_ 'ms'); exit = (Get-Value $_ 'exit') } })
        flags = @($mineFlags | ForEach-Object { [ordered]@{ time = [string](Get-Value $_ 'time'); kind = [string](Get-Value $_ 'kind'); words = [string](Get-Value $_ 'words'); steps = [string](Get-Value $_ 'steps') } })
        handBacks = [ordered]@{
            calls = $(if ($calls.Count -gt 0) { $handBackExits.Count } else { $null })
            heldAt = $heldAt
            verdict = $(if ($null -ne $record) { [string](Get-Value $record 'verdict') } else { $null })
            countedFrom = $countedFrom
        }
        brought = $brought
        mended = $mended
        events = @($events.ToArray())
        score = $score
    }
}

function Format-Line($Line) {
    $who = @(
        $(if ($Line.agent) { $Line.agent } else { 'no agent' }),
        $(if ($Line.model) { $Line.model } else { 'model unknown' }),
        $(if ($Line.role) { $Line.role } else { 'role unknown' })
    ) -join ', '
    $earned = @($Line.events | ForEach-Object { $sign = if ([int]$_.points -ge 0) { '+' } else { '' }; "$($_.kind) $sign$($_.points)" })
    $what = if ($earned.Count -gt 0) { $earned -join ', ' } else { 'no event earned' }
    return "$($Line.unit) (${who}): score $($Line.score): $what."
}

function ConvertTo-LineText($Line) {
    return (ConvertTo-Json -InputObject $Line -Depth 8 -Compress)
}

# ---- the units, the lines, the file ----

$names = @()
if ($All) {
    $names = @(Sort-Ordinal (@(@($usage | ForEach-Object { Get-Text (Get-Value $_ 'unit') }) + @($records | ForEach-Object { Get-Text (Get-Value $_ 'unit') }) + @($flags | ForEach-Object { Get-Text (Get-Value $_ 'unit') })) | Where-Object { $_ } | Select-Object -Unique))
} else {
    $wanted = $Unit.Trim()
    $held = @($usage | Where-Object { (Get-Value $_ 'unit') -eq $wanted }).Count + @($records | Where-Object { (Get-Value $_ 'unit') -eq $wanted }).Count + @($flags | Where-Object { (Get-Value $_ 'unit') -eq $wanted }).Count
    if ($held -eq 0) { Write-Output "scores: no record names the unit $wanted (the usage log, the hand-back records, the flags)."; exit 1 }
    $names = @($wanted)
}

$lines = @($names | ForEach-Object { Get-UnitEvents $_ })
foreach ($line in $lines) { Write-Output (Format-Line $line) }

$texts = @($lines | ForEach-Object { ConvertTo-LineText $_ })
if (-not $All) {
    # The other units' lines are kept as they were; the unit's own earlier line gives way to the new one.
    $kept = @()
    if (Test-Path -LiteralPath $outFile -PathType Leaf) {
        foreach ($text in [IO.File]::ReadLines($outFile)) {
            if (-not $text.Trim()) { continue }
            $document = $null
            try { $document = $serializer.DeserializeObject($text) } catch { $document = $null }
            if ($document -is [Collections.IDictionary] -and (Get-Value $document 'unit') -ceq $names[0]) { continue }
            $kept += $text
        }
    }
    $texts = @($kept) + @($texts)
}
[void][IO.Directory]::CreateDirectory((Split-Path -Parent $outFile))
[IO.File]::WriteAllText($outFile, $(if ($texts.Count -gt 0) { ($texts -join "`n") + "`n" } else { '' }), (New-Object Text.UTF8Encoding($false)))
if ($All) { Write-Output "scores: $($lines.Count) unit(s) scored by docs/axKit/scores.json; their trajectories written to $outShown." }
else { Write-Output "scores: the unit's trajectory written to $outShown, the other units' lines kept." }
exit 0
