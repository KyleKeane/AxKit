<#
.SYNOPSIS
Writes docs\axKit\roles.md, the roles of axKit's work, the interfaces between them and the rules of engagement, from
docs\axKit\roles.json; or checks that the page is current (-Check).

.DESCRIPTION
The table docs\axKit\roles.json is the one source (docs\axKit\working-process.md section 14; the maintainer's
direction of 2026-12-26: our protocols locked in like the key table, barebones, so that they are not tweaked again and
again). RolesTests holds the table to the guard's rows, the agent types, the skills, the steps of process.json and the
toolbox's headers; this script only lays it out for reading: each actor with what it does, what it decides, what it
may run and write and what it never does, each line with what holds it; then the interfaces, one line each; then the
rules of engagement, each with its source and its holders. The page keeps the table's order and sorts nothing.

-Check writes nothing and exits with 1 when the page on disk is not what the table gives; then run the script without
-Check and commit the page. tools\pages.ps1 runs it among the page scripts. The script stays ASCII.

.EXAMPLE
  .\tools\roles-page.ps1          write the page
  .\tools\roles-page.ps1 -Check   the page against the table

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\roles-page.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$tablePath = Join-Path $root 'docs\axKit\roles.json'
$documentPath = Join-Path $root 'docs\axKit\roles.md'
$table = [IO.File]::ReadAllText($tablePath, [Text.Encoding]::UTF8) | ConvertFrom-Json

function Format-Code([string]$Word) { '`' + $Word + '`' }
function Format-Holders($Holders) { (@($Holders) | ForEach-Object { Format-Code $_ }) -join ', ' }

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# The roles and the rules of engagement')
$lines.Add('')
$lines.Add('Written by `tools/roles-page.ps1` from `docs/axKit/roles.json`; never edit it by hand. The table is the one place')
$lines.Add('where a role, an interface between two roles or a rule of engagement changes (`working-process.md` section 14);')
$lines.Add('`RolesTests` holds it to the guard''s rows, the agent types, the skills, the steps of `process.json` and the')
$lines.Add('toolbox''s headers. A holder is a row of the guard, a test class, a script or file, or "unheld" with the open item')
$lines.Add('that builds it: care is never a holder.')

$actors = @($table.actors)
$lines.Add('')
$lines.Add('## The actors')
foreach ($actor in $actors) {
    $lines.Add('')
    $lines.Add("### $($actor.id)")
    $lines.Add('')
    $lines.Add($actor.what)
    if ($actor.agentType) { $lines.Add(''); $lines.Add("Agent type: $(Format-Code $actor.agentType).") }
    $lines.Add('')
    $lines.Add('Does:')
    $lines.Add('')
    foreach ($line in @($actor.does)) { $lines.Add("- $line") }
    $lines.Add('')
    $lines.Add('Decides:')
    $lines.Add('')
    foreach ($line in @($actor.decides)) { $lines.Add("- $line") }
    $lines.Add('')
    $lines.Add('May run: ' + $(if (@($actor.mayRun).Count) { (@($actor.mayRun) | ForEach-Object { Format-Code $_ }) -join ', ' } else { 'nothing' }) + '.')
    $lines.Add('')
    $lines.Add('May write: ' + $(if (@($actor.mayWrite).Count) { (@($actor.mayWrite) | ForEach-Object { Format-Code $_ }) -join ', ' } else { 'nothing' }) + '.')
    if (@($actor.never).Count) {
        $lines.Add('')
        $lines.Add('Never:')
        $lines.Add('')
        foreach ($line in @($actor.never)) { $lines.Add("- $($line.what) Held by $(Format-Holders $line.heldBy).") }
    }
}

$lines.Add('')
$lines.Add('## The interfaces')
$lines.Add('')
foreach ($entry in @($table.interfaces)) {
    $lines.Add("- $($entry.id), $($entry.from) to $($entry.to), by $(Format-Code $entry.tool): $($entry.carries) $($entry.form)")
}

$lines.Add('')
$lines.Add('## The rules of engagement')
$lines.Add('')
foreach ($entry in @($table.engagement)) {
    $lines.Add("- $($entry.id): $($entry.rule) Source: $($entry.source). Held by $(Format-Holders $entry.heldBy).")
}

$text = ($lines -join "`r`n") + "`r`n"
$counts = "$($actors.Count) actors, $(@($table.interfaces).Count) interfaces, $(@($table.engagement).Count) rules of engagement"
if ($Check) {
    $current = if (Test-Path -LiteralPath $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axKit/roles.md is not what docs/axKit/roles.json gives: run tools\roles-page.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axKit/roles.md is current: $counts."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axKit/roles.md: $counts."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
