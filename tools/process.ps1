<#
.SYNOPSIS
Prints the practices of axKit as a page: the moments of a change and the steps of each in order, each with what sets
it off, what is done, which rules it serves, what checks it, who does it and what it costs; or checks
docs\axKit\process.json against the scripts and the hooks (-Check).

.DESCRIPTION
The source is docs\axKit\process.json (the maintainer, 2026-12-16: "simple consolidated development procedure
diagrams" to analyse and improve the process by, and "simplicity and clear protocols"). Each rule of the procedure is
stated there once, and the documents point to it. The page is for reading, printed to the output stream: each moment
with its rule, its steps numbered in their order, each step one practice with its members, then the moment's time on this computer and elsewhere; at the end, what was removed from the procedure,
with its cost and the reason, so that a step is not put back without its reason being read.

The script also holds the file to the repository, in both ways it runs:
  - every moment has an id, a title, a rule and steps; every step an id no other step of the file has, a trigger
    (event, condition or interval), when, do, serves, check, who and where it runs;
  - every script a step names, in script or in runs, is a file of the repository;
  - every step of the moment "release" has the field "record": "before" (recorded by hand with
    tools\release-steps.ps1 before release.ps1 goes on), "after" (recorded after the tag) or empty (its script holds
    it: a check of the step names release.ps1 or the script release.ps1 refuses by), so that a new step done by hand
    joins the checklist of a release (the maintainer, 2026-12-19); no step of another moment has the field. The page says it in words;
  - every script the pre-push hook starts, and every script the push check starts, is a step of the moment "push"
    or one of its runs: a check added to a push is added to the procedure, with its time, or this check fails.

Whether the rules, the roles and the checks a step names exist is tools\chain.ps1's to say.

Nothing is written to disk. -Check prints no page: it exits with 1 when the file does not hold, a line for each thing
to correct, and otherwise says the counts in one line. tools\pages.ps1 runs -Check, and so the push check and
build.yml. -Moment <id> prints one moment alone. The script stays ASCII.

.EXAMPLE
  .\tools\process.ps1               the whole page
  .\tools\process.ps1 -Moment push  one moment
  .\tools\process.ps1 -Check        the file against the scripts and the hooks

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\process.ps1 -Moment work
#>
[CmdletBinding()]
param([switch]$Check, [string]$Moment = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$sourcePath = Join-Path $root 'docs\axKit\process.json'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json

function Format-Time([double]$Seconds) {
    if ($Seconds -le 0) { return 'not timed' }
    if ($Seconds -lt 90) { return "$([int]$Seconds) seconds" }
    if ($Seconds -lt 5400) { return "$([int][Math]::Round($Seconds / 60)) minutes" }
    return "$([Math]::Round($Seconds / 3600, 1)) hours"
}

function Format-Dated($Timed) {
    $dated = if ("$($Timed.measured)".Trim()) { ", measured $($Timed.measured)" } else { '' }
    return "$(Format-Time ([double]$Timed.seconds))$dated"
}

# What a step's script starts by itself, each with what it holds and its time; none for most steps.
function Get-Runs($Step) { return @($Step.runs | Where-Object { $null -ne $_ }) }

# Whether release.ps1 itself refuses without this step: a check of it names release.ps1 or the passes' record it reads.
function Test-HeldAtRelease($Step) {
    return @($Step.check | Where-Object { "$_" -match '^(release|nvda-pass|tools/window-passes)\.ps1:' }).Count -gt 0
}

# ---- the file held to the repository ----
$problems = New-Object System.Collections.Generic.List[string]
$seen = @{}
$stepCount = 0
foreach ($entry in @($data.moments)) {
    foreach ($field in 'id', 'title', 'rule') {
        if (-not "$($entry.$field)".Trim()) { $problems.Add("A moment has no $field (its id: '$($entry.id)').") }
    }
    if (@($entry.steps).Count -eq 0) { $problems.Add("The moment '$($entry.id)' has no steps.") }
    foreach ($step in @($entry.steps)) {
        $stepCount++
        $name = "$($entry.id)/$($step.id)"
        $key = "$($step.id)"
        if ($seen.ContainsKey($key)) { $problems.Add("The step $name has the id of $($seen[$key]): an id is one step's in the whole file.") }
        $seen[$key] = $name
        foreach ($field in 'id', 'when', 'do', 'serves', 'check', 'who', 'where') {
            if (@($step.$field | Where-Object { "$_".Trim() }).Count -eq 0) { $problems.Add("The step $name has no $field.") }
        }
        if (@('event', 'condition', 'interval') -cnotcontains "$($step.trigger)") {
            $problems.Add("The step $name has the trigger '$($step.trigger)': it is event, condition or interval.")
        }
        foreach ($named in @("$($step.script)") + @(Get-Runs $step | ForEach-Object { "$($_.script)" })) {
            if ($named.Trim() -and -not (Test-Path -LiteralPath (Join-Path $root ($named -replace '/', '\')))) {
                $problems.Add("The step $name names the script $named, which is not in the repository.")
            }
        }
        # The checklist of a release (tools\release-steps.ps1): every step of the moment "release" says whether it is
        # recorded, and one done by hand is, so that a new step done by hand cannot be added without joining it.
        $hasRecord = $null -ne $step.PSObject.Properties['record']
        if ($hasRecord -and @('', 'before', 'after') -notcontains "$($step.record)") {
            $problems.Add("The step $name has the record '$($step.record)': it is ""before"" (recorded before release.ps1 goes on), ""after"" (recorded after the tag) or empty.")
        }
        if ($hasRecord -and $entry.id -ne 'release') {
            $problems.Add("The step $name has a record, which only a step of the moment 'release' has (tools\release-steps.ps1).")
        }
        if ($entry.id -eq 'release' -and -not $hasRecord) {
            $problems.Add("The step $name has no field ""record"": every step of the moment 'release' says whether it is recorded with tools\release-steps.ps1 (""before"", ""after"" or empty).")
        }
        if ($entry.id -eq 'release' -and -not "$($step.record)".Trim() -and -not (Test-HeldAtRelease $step)) {
            $problems.Add("The step $name is done by hand and has no record: give it ""record"": ""before"" or ""after"", so that tools\release-steps.ps1 records it and release.ps1 or session-start holds it.")
        }
    }
}

# What a push starts: the scripts of the pre-push hook, and the scripts the push check starts with the call
# operator (what it only reads in, with a dot, is a library and no step).
$pushSteps = @(@($data.moments) | Where-Object { $_.id -eq 'push' } | ForEach-Object { @($_.steps) } |
        ForEach-Object { "$($_.script)"; Get-Runs $_ | ForEach-Object { "$($_.script)" } })
$started = New-Object System.Collections.Generic.List[string]
foreach ($line in [IO.File]::ReadAllLines((Join-Path $root 'tools\hooks\pre-push'))) {
    if ($line.TrimStart().StartsWith('#')) { continue }
    foreach ($match in [regex]::Matches($line, 'tools/([A-Za-z-]+\.ps1)')) { $started.Add('tools/' + $match.Groups[1].Value) }
}
foreach ($line in [IO.File]::ReadAllLines((Join-Path $root 'tools\push-check.ps1'))) {
    foreach ($match in [regex]::Matches($line, '^\s*&\s*\(Join-Path \$root ''tools\\([A-Za-z-]+\.ps1)''\)')) { $started.Add('tools/' + $match.Groups[1].Value) }
}
foreach ($startedScript in @($started | Select-Object -Unique)) {
    if ($pushSteps -notcontains $startedScript) { $problems.Add("A push starts $startedScript, and no step of the moment 'push' names it: add the step, with its time, to docs\axKit\process.json.") }
}
if ($started.Count -lt 5) { $problems.Add("Only $($started.Count) scripts were found in the pre-push hook and the push check: this check no longer reads them rightly.") }

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host $_ }
    Write-Host "docs\axKit\process.json does not hold: $($problems.Count) thing(s) to correct."
    exit 1
}

if ($Check) {
    Write-Host "docs/axKit/process.json holds: $(@($data.moments).Count) moments, $stepCount steps, $(@($data.removed).Count) steps removed with their reasons."
    exit 0
}

# ---- the page ----
'# The practices of axKit, by the moments of a change'
''
"$($data.about)"
''
"Decided: $($data.decided)"
foreach ($entry in @($data.moments)) {
    if ($Moment -ne '' -and $entry.id -ne $Moment) { continue }
    ''
    "## $($entry.title) ($($entry.id))"
    ''
    "$($entry.rule)"
    ''
    $number = 0
    $here = 0.0
    $elsewhere = 0.0
    foreach ($step in @($entry.steps)) {
        $number++
        $seconds = [double]$step.seconds
        if ("$($step.where)" -eq 'this computer') { $here += $seconds } else { $elsewhere += $seconds }
        $recorded = ''
        if ($null -ne $step.PSObject.Properties['record']) {
            $recorded = switch ("$($step.record)") {
                'before' { 'Recorded: before release.ps1 goes on (tools\release-steps.ps1 -Done).' }
                'after' { 'Recorded: after the tag (tools\release-steps.ps1 -Done).' }
                default { 'Recorded: no, its script holds it.' }
            }
        }
        "$number. $($step.id)"
        "   When ($($step.trigger)): $($step.when)."
        '   Do:'
        @($step.do) | ForEach-Object { "   - $_" }
        $runs = @(Get-Runs $step)
        if ($runs.Count -gt 0) {
            '   It runs:'
            foreach ($one in $runs) {
                $by = if ("$($one.script)".Trim()) { "$($one.script): " } else { '' }
                "   - $by$($one.what). Time: $(Format-Dated $one)."
            }
        }
        "   Serves: $(@($step.serves) -join ', ')."
        '   Check:'
        @($step.check) | ForEach-Object { "   - $_" }
        "   Who: $(@($step.who) -join ', '). Where: $($step.where). Time: $(Format-Dated $step)."
        if ($recorded) { "   $recorded" }
    }
    ''
    "Time on this computer alone: $(Format-Time $here). Elsewhere (GitHub, the hidden desktop, the user's desktop): $(Format-Time $elsewhere)."
}

if ($Moment -eq '') {
    ''
    '## Removed from the procedure, with the reason'
    ''
    foreach ($gone in @($data.removed)) {
        "- $($gone.what). It cost: $($gone.cost). Removed $($gone.when) because $($gone.why)."
    }
}
exit 0
