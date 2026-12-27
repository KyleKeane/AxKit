<#
.SYNOPSIS
Flags one friction of a contributor's work in one line, beside its unit's report: a step that was awkward, repeated,
brittle, or wanted a tool that is not there (docs/axKit/dev-mcp.md DM-5.12).

.DESCRIPTION
The maintainer's word of 2026-12-26: the development constraints reward flagging the awkward, complex commands that
might be reused and are brittle, and favour the tools that exist over a helper made for the occasion; and the
approach is watched and adapted so that the tooling is used and its improvements multiply the work. The development
server's tool flag_friction runs this script: the agent flags in one call and goes on with the work, and never builds
a tool or helper itself; the coordinator reads the flags with the report and decides what becomes a tool.

  .\tools\flag-friction.ps1 -Kind <awkward|repeated|brittle|missing-tool> -Words <one line> [-Steps <one line>]
                            -Unit <name> -Agent <id> -Report <the unit's report file>

It appends one JSON line, {"time","unit","agent","kind","words","steps"}, to the frictions file beside the report:
the report's path without its .md, with .frictions.jsonl after it, so that the coordinator reads it with the report.
It writes nothing else: never the priorities list, the asks or any table. The time is UTC (ISO 8601).

Exit code 0 when the line was written, 1 when it could not be, 2 on a usage error (a kind off the list, an empty or
second line of words). It takes no switch named -Check. The script stays ASCII.

.EXAMPLE
  .\tools\flag-friction.ps1 -Kind repeated -Words 'Three calls of show to find one heading' -Unit u1 -Agent agent-x -Report $env:TEMP\axkit-work\reports\u1.md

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
    [string]$Unit = '',
    [string]$Agent = '',
    [string]$Report = ''
)

$ErrorActionPreference = 'Stop'
$kinds = @('awkward', 'repeated', 'brittle', 'missing-tool')

if ($kinds -cnotcontains $Kind) {
    Write-Host "flag-friction: the kind is one of $($kinds -join ', '), not '$Kind'."
    exit 2
}
if (-not $Words.Trim() -or $Words -match '[\r\n]' -or $Steps -match '[\r\n]') {
    Write-Host 'flag-friction: say what was hard in one line of words (and the steps, when given, in one line).'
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
    words = $Words.Trim()
    steps = $Steps.Trim()
}
try {
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $frictions))
    [IO.File]::AppendAllText($frictions, (ConvertTo-Json -InputObject $line -Compress) + "`n", (New-Object Text.UTF8Encoding($false)))
} catch {
    Write-Host "flag-friction: the line could not be written to $frictions`: $($_.Exception.Message)"
    exit 1
}
Write-Host "Flagged ($Kind) in $frictions. Go on with the work."
exit 0
