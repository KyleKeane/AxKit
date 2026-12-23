<#
.SYNOPSIS
Keeps the measurements the framework's phases are judged by as dated data (docs\axKit\measurements.json): -Write
appends one taken now, with no switch it prints the newest against the one before, -Check holds the file's form.

.DESCRIPTION
The file is a list of measurements, each with its commit, the time and the processors' load, only ever appended
(docs/axKit/plan.md, phase 2, lock 6: "each is measured again after the layer that changes it"; phase 3 judges a layer by
how fast a change is checked and how far two apps of one type differ). A measurement has four sections: shape (lines per
project of src, the window types with their files, lines and members, each app with its type, the depth of its chain and
the members it replaces), newApp (for each window type the members a new app must write and the window lines of the
smallest app on it today), counts (scripts, goals, checks, the commands of the inventory, those the scripts reach, the
planted faults by proof) and starts (for each app the first start cold, the median of the warm starts, and the stage the
first lost most at; null unless -StartTimes was given). Each field's meaning is in the file's "about".

-Write takes the measurement from the tools that already print it, never by hand: tools\components.ps1 -Json (shape and
newApp, read from the sources of src), tools\coverage.ps1 and docs\axKit\planted-faults.json (counts), and with
-StartTimes tools\start-time.ps1 -Json twice (every app five times from a build already read, then three times from a
build of a new folder, so that the first start is the first start of files nobody has read). The starts are slow and are
spoiled by anything that builds beside them: run -StartTimes when nothing else builds. The processors' load is written
beside the numbers and nothing is refused by it. A measurement of a tree with a changed file under src says so (srcChanged).

Without -Write the script prints the newest measurement against the one before it, a line for each number that changed
(a number that is no more is "gone"); with one measurement only, the newest alone. -Check prints no page: it exits with
1 and a line for each thing to correct when the file does not hold its form (the format, the ids one after another, the
times not going back, each section as the about says) or holds no measurement (the first is the baseline; -Write still
takes it into an empty list), and otherwise says the count in one line. -File names another
file (a copy, for the tests). Nothing else is written. The script stays ASCII.

.EXAMPLE
  .\tools\measure.ps1
  .\tools\measure.ps1 -Write
  .\tools\measure.ps1 -Write -StartTimes
  .\tools\measure.ps1 -Check

.ROLE
  Group: measure
  For: coordinator
  Example: .\tools\measure.ps1
#>
[CmdletBinding()]
param([switch]$Write, [switch]$StartTimes, [switch]$Check, [string]$File = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
$path = if ($File) { $File } else { Join-Path $root 'docs\axKit\measurements.json' }
$format = 'axkit-measurements 1'

function Get-Load {
    $loads = @(Get-CimInstance Win32_Processor | ForEach-Object { $_.LoadPercentage })
    return [int](($loads | Measure-Object -Average).Average)
}

# The last line of a script's output that is a JSON object.
function Get-JsonLine($Output) {
    $lines = @($Output | ForEach-Object { "$_" } | Where-Object { $_.StartsWith('{') })
    if ($lines.Count -eq 0) { throw 'The tool printed no line of JSON.' }
    return ($lines[$lines.Count - 1] | ConvertFrom-Json)
}

# ---- the form of the file (-Check, and before an append) ----

# A measurement's time as the file writes it. PowerShell 7 (GitHub's build) reads a text like 2026-12-22T10:00:00Z out
# of JSON as a date, Windows PowerShell 5.1 as the text itself: the date is written back as that text, so that the
# check and the page read the same on both.
function Get-TimeText($value) {
    if ($value -is [datetime]) { return $value.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ', [Globalization.CultureInfo]::InvariantCulture) }
    if ($value -is [DateTimeOffset]) { return $value.UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ssZ', [Globalization.CultureInfo]::InvariantCulture) }
    return "$value"
}

function Get-Problems {
    $problems = New-Object System.Collections.Generic.List[string]
    if (-not (Test-Path -LiteralPath $path)) { $problems.Add("There is no file $path."); return , $problems }
    try { $data = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8) | ConvertFrom-Json }
    catch { $problems.Add("The file is not JSON: $($_.Exception.Message)"); return , $problems }
    if ($data.format -ne $format) { $problems.Add("The format is '$($data.format)', not '$format'.") }
    if (-not $data.about -or "$($data.about)".Length -lt 100) { $problems.Add('The about says what each field means: it is missing or too short.') }
    if ($null -eq $data.measurements) { $problems.Add('The file has no list "measurements".'); return , $problems }
    $number = 0
    $before = ''
    foreach ($one in @($data.measurements)) {
        $number++
        $name = "Measurement $number"
        if ($one.id -ne $number) { $problems.Add("$name has the id $($one.id): the ids go 1, 2, 3 ... in the order written.") }
        $at = Get-TimeText $one.at
        if ($at -notmatch '^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$') { $problems.Add("$name has no time written like 2026-12-22T10:00:00Z.") }
        elseif ($before -and [string]::CompareOrdinal($at, $before) -lt 0) { $problems.Add("$name is dated before the one above it: a measurement is only appended.") }
        else { $before = $at }
        if (-not $one.commit) { $problems.Add("$name names no commit.") }
        if ($one.srcChanged -isnot [bool]) { $problems.Add("$name does not say true or false in srcChanged.") }
        if ($null -eq $one.processorLoadPercent -or $one.processorLoadPercent -lt 0 -or $one.processorLoadPercent -gt 100) { $problems.Add("$name has no processor load from 0 to 100.") }
        if ($null -eq $one.shape -or @($one.shape.projects).Count -eq 0 -or @($one.shape.types).Count -eq 0 -or @($one.shape.apps).Count -eq 0) { $problems.Add("$name has no shape with its projects, types and apps.") }
        if (@($one.newApp).Count -eq 0) { $problems.Add("$name has no newApp.") }
        foreach ($field in 'scripts', 'goals', 'checks', 'commandsInInventory', 'commandsReached', 'commandsReachedInAGoal') {
            if ($null -eq $one.counts -or $null -eq $one.counts.$field -or $one.counts.$field -lt 0) { $problems.Add("$name has no count '$field'.") }
        }
        if ($null -eq $one.counts -or $null -eq $one.counts.plantedFaults -or $null -eq $one.counts.plantedFaults.total) { $problems.Add("$name has no count of planted faults.") }
        if ($null -ne $one.starts) {
            if (@($one.starts.apps).Count -eq 0) { $problems.Add("$name has starts without apps.") }
            foreach ($app in @($one.starts.apps)) {
                if (-not $app.app) { $problems.Add("$name has a start without an app's name.") }
            }
        }
    }
    return , $problems
}

# ---- one measurement taken now (-Write) ----

function Get-Counts {
    $text = @(& (Join-Path $PSScriptRoot 'coverage.ps1') | ForEach-Object { "$_" })
    $all = $text | Where-Object { $_ -match '^All apps: scripts (\d+), goals (\d+), checks (\d+), commands (\d+), reached (\d+), not reached (\d+)' } | Select-Object -First 1
    if (-not $all) { throw 'tools\coverage.ps1 printed no line "All apps: ..."; its page changed, and this reads it.' }
    $matched = [regex]::Match($all, 'scripts (\d+), goals (\d+), checks (\d+), commands (\d+), reached (\d+)')
    $inGoal = 0
    foreach ($line in $text) {
        $one = [regex]::Match($line, '^Reached \d+, \d+ of them rows every app has; in a goal (\d+);')
        if ($one.Success) { $inGoal += [int]$one.Groups[1].Value }
    }
    $faults = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\planted-faults.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
    $entries = @($faults.entries)
    return [ordered]@{
        scripts = [int]$matched.Groups[1].Value
        goals = [int]$matched.Groups[2].Value
        checks = [int]$matched.Groups[3].Value
        commandsInInventory = [int]$matched.Groups[4].Value
        commandsReached = [int]$matched.Groups[5].Value
        commandsReachedInAGoal = $inGoal
        plantedFaults = [ordered]@{
            total = $entries.Count
            proofRun = @($entries | Where-Object { $_.proof -eq 'run' }).Count
            proofByHand = @($entries | Where-Object { $_.proof -eq 'by hand' }).Count
            proofNotYet = @($entries | Where-Object { $_.proof -eq 'not yet' }).Count
        }
    }
}

function Get-StartRun([hashtable]$Arguments) {
    $output = & (Join-Path $PSScriptRoot 'start-time.ps1') @Arguments
    if ($LASTEXITCODE -eq 2) { throw 'tools\start-time.ps1 could not build or start: no starts to write.' }
    return Get-JsonLine $output
}

function Get-Starts {
    $warm = Get-StartRun @{ Json = $true; Times = 5 }
    $cold = Get-StartRun @{ Json = $true; Times = 3; Fresh = $true }
    $apps = New-Object System.Collections.Generic.List[object]
    foreach ($one in @($warm.apps)) {
        $fresh = @($cold.apps | Where-Object { $_.app -eq $one.app }) | Select-Object -First 1
        $apps.Add([ordered]@{
                app = $one.app
                coldFirstMs = $(if ($fresh) { $fresh.first } else { $null })
                warmFirstMs = $one.first
                warmMedianMs = $one.median
                coldLostMostStage = $(if ($fresh) { $fresh.lostMostStage } else { $null })
                coldLostMostMs = $(if ($fresh) { $fresh.lostMostMs } else { $null })
            })
    }
    return [ordered]@{
        warmTimes = $warm.times
        coldTimes = $cold.times
        warmLoadPercentBeforeAfter = @($warm.loadBefore, $warm.loadAfter)
        coldLoadPercentBeforeAfter = @($cold.loadBefore, $cold.loadAfter)
        apps = $apps.ToArray()
    }
}

function New-Measurement([int]$Id) {
    $load = Get-Load
    $commit = (& git -C $root rev-parse --short HEAD) | Select-Object -First 1
    $changed = @(& git -C $root status --porcelain -- src).Count -gt 0
    $shape = Get-JsonLine (& (Join-Path $PSScriptRoot 'components.ps1') -Json)
    $counts = Get-Counts
    $starts = $null
    if ($StartTimes) { $starts = Get-Starts }
    return [ordered]@{
        id = $Id
        at = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
        commit = "$commit"
        srcChanged = $changed
        processorLoadPercent = $load
        shape = [ordered]@{ projects = $shape.projects; types = $shape.types; apps = $shape.apps }
        newApp = $shape.newApp
        starts = $starts
        counts = $counts
    }
}

# The measurement's numbers and names, one value to a path: "shape.apps.axCalc.windowLines".
function ConvertTo-Leaves($Value, [string]$Prefix, $Out) {
    if ($null -eq $Value) { $Out[$Prefix] = 'none'; return }
    if ($Value -is [System.Management.Automation.PSCustomObject]) {
        foreach ($property in $Value.PSObject.Properties) { ConvertTo-Leaves $property.Value "$Prefix.$($property.Name)" $Out }
        return
    }
    if ($Value -is [System.Collections.IEnumerable] -and $Value -isnot [string]) {
        $items = @($Value)
        $index = 0
        foreach ($item in $items) {
            $index++
            if ($item -is [System.Management.Automation.PSCustomObject]) {
                $label = foreach ($key in 'app', 'type', 'id', 'name') { if ($item.PSObject.Properties[$key]) { $item.$key; break } }
                if (-not $label) { $label = "$index" }
                ConvertTo-Leaves $item "$Prefix.$label" $Out
            } else {
                $Out["$Prefix.$index"] = "$item"
            }
        }
        if ($items.Count -eq 0) { $Out[$Prefix] = 'empty' }
        return
    }
    $Out[$Prefix] = "$Value"
}

function Get-Leaves($Measurement) {
    $out = @{}
    foreach ($section in 'shape', 'newApp', 'starts', 'counts') { ConvertTo-Leaves $Measurement.$section $section $out }
    $out['processorLoadPercent'] = "$($Measurement.processorLoadPercent)"
    return $out
}

$problems = Get-Problems

if ($Check) {
    if ($problems.Count -gt 0) {
        $problems | ForEach-Object { Write-Host "measure: $_" }
        Write-Host "$path does not hold: $($problems.Count) line(s) above to correct."
        exit 1
    }
    $held = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8) | ConvertFrom-Json
    $count = @($held.measurements).Count
    # The first measurement is the baseline every layer is judged against (docs/axKit/framework.md FW-7.6): a list
    # without one does not hold. Only -Check refuses it, so that -Write still takes the first.
    if ($count -eq 0) {
        Write-Host 'measure: The list holds no measurement: .\tools\measure.ps1 -Write takes the first, the baseline each layer is judged against.'
        Write-Host "$path does not hold: 1 line(s) above to correct."
        exit 1
    }
    Write-Host "docs/axKit/measurements.json holds: $count measurement(s), the newest is $($count) at commit $(@($held.measurements)[$count - 1].commit)."
    exit 0
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "measure: $_" }
    Write-Host 'The file does not hold its form (-Check says it again): nothing is appended or printed.'
    exit 1
}

if ($Write) {
    $text = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
    $existing = @(($text | ConvertFrom-Json).measurements)
    $entry = ConvertTo-Json -InputObject (New-Measurement ($existing.Count + 1)) -Depth 8 -Compress
    # Appended as text before the list's closing bracket: what stands above it is left byte for byte as it was.
    $close = $text.LastIndexOf("`n  ]")
    if ($close -lt 0) { Write-Host 'The list of measurements does not close with its own line "  ]": nothing appended.'; exit 1 }
    $head = $text.Substring(0, $close).TrimEnd()
    $comma = if ($head.EndsWith('[')) { '' } else { ',' }
    [IO.File]::WriteAllText($path, $head + $comma + "`n    " + $entry + $text.Substring($close), (New-Object Text.UTF8Encoding($false)))
    Write-Host "Measurement $($existing.Count + 1) appended to $path."
    exit 0
}

# The newest against the one before.
$list = @(([IO.File]::ReadAllText($path, [Text.Encoding]::UTF8) | ConvertFrom-Json).measurements)
if ($list.Count -eq 0) { Write-Host 'No measurement yet: .\tools\measure.ps1 -Write takes the first.'; exit 0 }
$newest = $list[$list.Count - 1]
$newLeaves = Get-Leaves $newest
Write-Host "Measurement $($newest.id), $(Get-TimeText $newest.at), commit $($newest.commit), processor load $($newest.processorLoadPercent)%."
if ($list.Count -eq 1) {
    Write-Host 'The first: nothing to compare with.'
    foreach ($key in (Sort-Ordinal @($newLeaves.Keys))) { if ($key -like 'counts.*') { Write-Host "  $key = $($newLeaves[$key])" } }
    exit 0
}
$before = $list[$list.Count - 2]
$oldLeaves = Get-Leaves $before
Write-Host "Against measurement $($before.id), $(Get-TimeText $before.at), commit $($before.commit), processor load $($before.processorLoadPercent)%."
$changes = 0
foreach ($key in (Sort-Ordinal @(@($newLeaves.Keys) + @($oldLeaves.Keys) | Select-Object -Unique))) {
    $was = if ($oldLeaves.ContainsKey($key)) { $oldLeaves[$key] } else { 'new' }
    $now = if ($newLeaves.ContainsKey($key)) { $newLeaves[$key] } else { 'gone' }
    if ($was -ne $now) { Write-Host "  ${key}: $was -> $now"; $changes++ }
}
if ($changes -eq 0) { Write-Host '  Nothing changed.' }
exit 0
