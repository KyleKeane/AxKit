<#
.SYNOPSIS
Flags one friction of a contributor's work in one line, beside its unit's report: a step that was awkward, repeated,
brittle, or wanted a tool that is not there (docs/axKit/dev-mcp.md DM-5.12); or notes one relation between the unit
and an item of the plan (kind related).

.DESCRIPTION
The maintainer's word of 2026-12-26: the development constraints reward flagging the awkward, complex commands that
might be reused and are brittle, and favour the tools that exist over a helper made for the occasion; and the
approach is watched and adapted so that the tooling is used and its improvements multiply the work. The development
server's tool flag_friction runs this script: the agent flags in one call and goes on with the work, and never builds
a tool or helper itself; the coordinator reads the flags with the report and decides what becomes a tool.

His word of 2026-12-27: a contributor reads the whole plan, so that it can flag related work that is underway or
planned and add notes about related items that help the coordinator update the plan; and the same day, the API is not
ballooned: what exists is improved first. So the same tool, flag_friction, takes the kind related with its argument
item: -Item names the plan's item by the words of its title, -Words says what the contributor found that bears on it
(work underway, a dependency, a duplicate, a fact the item lacks). The plan itself is never written here: the
coordinator answers each flag and note with tools\intake.ps1.

  .\tools\flag-friction.ps1 -Kind <awkward|repeated|brittle|missing-tool> -Words <one line> [-Steps <one line>]
                            -Unit <name> -Agent <id> -Report <the unit's report file>
  .\tools\flag-friction.ps1 -Kind related -Item <words of an item's title> -Words <one line>
                            -Unit <name> -Agent <id> -Report <the unit's report file>

It appends one JSON line, {"time","unit","agent","kind","words","steps"}, to the frictions file beside the report:
the report's path without its .md, with .frictions.jsonl after it, so that the coordinator reads it with the report.
A line of the kind related has the field item after kind: {"time","unit","agent","kind","item","words","steps"}.
-Item is required for the kind related and refused for every other kind. It writes nothing else: never the
priorities list, the asks or any table. The time is UTC (ISO 8601).

The kinds are those of flagKinds in docs\axKit\scores.json, read at each run; the script keeps no list of its own.

Exit code 0 when the line was written, 1 when it could not be or the kinds could not be read, 2 on a usage error (a
kind off the list, an empty or second line of words, an item missing for related or given for another kind). It takes
no switch named -Check. The script stays ASCII.

.EXAMPLE
  .\tools\flag-friction.ps1 -Kind repeated -Words 'Three calls of show to find one heading' -Unit u1 -Agent agent-x -Report $env:TEMP\axkit-work\reports\u1.md
  .\tools\flag-friction.ps1 -Kind related -Item 'the page of what a change touches' -Words 'Unit u4 changes the same script' -Unit u1 -Agent agent-x -Report $env:TEMP\axkit-work\reports\u1.md

.ROLE
  Group: write
  For: scripts
  Example: .\tools\flag-friction.ps1 -Kind repeated -Words 'Three calls of show to find one heading' -Unit u1 -Agent agent-x -Report $env:TEMP\axkit-work\reports\u1.md
#>
[CmdletBinding()]
param(
    [string]$Kind = '',
    [string]$Words = '',
    [string]$Steps = '',
    [string]$Item = '',
    [string]$Unit = '',
    [string]$Agent = '',
    [string]$Report = ''
)

$ErrorActionPreference = 'Stop'
# The kinds are written once, in the table's flagKinds.
$table = Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\axKit\scores.json'
try { $kinds = @(([IO.File]::ReadAllText($table, [Text.Encoding]::UTF8) | ConvertFrom-Json).flagKinds | Where-Object { $_ }) } catch { $kinds = @() }
if ($kinds.Count -eq 0) {
    Write-Host "flag-friction: the kinds (flagKinds) could not be read from $table."
    exit 1
}

if ($kinds -cnotcontains $Kind) {
    Write-Host "flag-friction: the kind is one of $($kinds -join ', '), not '$Kind'."
    exit 2
}
if (-not $Words.Trim() -or $Words -match '[\r\n]' -or $Steps -match '[\r\n]') {
    Write-Host 'flag-friction: say what was hard in one line of words (and the steps, when given, in one line).'
    exit 2
}
$related = $Kind -ceq 'related'
if ($related -and (-not $Item.Trim() -or $Item -match '[\r\n]')) {
    Write-Host "flag-friction: a note of the kind related names the plan's item in one line: -Item '<words of its title>'."
    exit 2
}
if (-not $related -and $Item.Trim()) {
    Write-Host "flag-friction: -Item goes with the kind related alone, not with $Kind."
    exit 2
}
if (-not $Unit.Trim() -or -not $Agent.Trim() -or -not $Report.Trim()) {
    Write-Host 'flag-friction: give the unit, the agent and the report: -Unit <name> -Agent <id> -Report <file>.'
    exit 2
}

$reportPath = if ([IO.Path]::IsPathRooted($Report)) { [IO.Path]::GetFullPath($Report) } else { [IO.Path]::GetFullPath((Join-Path (Get-Location).Path $Report)) }
$stem = if ($reportPath.EndsWith('.md', [StringComparison]::OrdinalIgnoreCase)) { $reportPath.Substring(0, $reportPath.Length - 3) } else { $reportPath }
$frictions = $stem + '.frictions.jsonl'
$line = [ordered]@{
    time = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ', [Globalization.CultureInfo]::InvariantCulture)
    unit = $Unit
    agent = $Agent
    kind = $Kind
}
if ($related) { $line['item'] = $Item.Trim() }
$line['words'] = $Words.Trim()
$line['steps'] = $Steps.Trim()
try {
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $frictions))
    [IO.File]::AppendAllText($frictions, (ConvertTo-Json -InputObject $line -Compress) + "`n", (New-Object Text.UTF8Encoding($false)))
} catch {
    Write-Host "flag-friction: the line could not be written to $frictions`: $($_.Exception.Message)"
    exit 1
}
if ($related) {
    Write-Host "Noted (related to '$($Item.Trim())') in $frictions. Go on with the work."
} else {
    Write-Host "Flagged ($Kind) in $frictions. Go on with the work."
}
exit 0
