<#
.SYNOPSIS
Writes docs\axChatLocal\data-flow.md, the page of where axChatLocal's data flows, from docs\axChatLocal\data-flow.json; or checks that
the page is current (-Check).

.DESCRIPTION
The source is docs\axChatLocal\data-flow.json (docs\axChatLocal\local-system.md section 3; the maintainer, 2026-11-30: "very
clear boundaries about where data is flowing and which components touch any data", "a network flow diagram"). The
page is for reading with a screen reader, so the flow is never an image: a table of the components (what each reads,
the places it writes, what it may reach, what it never does), a table of the places written, the destinations axChatLocal's
code reaches, and each piece of data with its path in words, one step after another.

The script also holds the file to itself: every place a component writes is a place of the file. What the code must
hold to the file (every Outside call names a destination of it, every place written is one of its places) is
tests\AxChatLocal.Tests\DataFlowTests.cs.

-Check writes nothing and exits with 1 when the page on disk is not what the file gives, or when the file does not
hold; then correct the file, run the script without -Check and commit the page. tools\pages.ps1 runs it with the other
pages, and test.ps1 runs the check. The script stays ASCII.

.EXAMPLE
  .\tools\data-flow.ps1          write the page
  .\tools\data-flow.ps1 -Check   say whether it is current

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\data-flow.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$sourcePath = Join-Path $root 'docs\axChatLocal\data-flow.json'
$documentPath = Join-Path $root 'docs\axChatLocal\data-flow.md'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json

$problems = New-Object System.Collections.Generic.List[string]
$placeKeys = @($data.places | ForEach-Object { $_.key })
foreach ($component in $data.components) {
    foreach ($written in @($component.writes)) {
        if ($placeKeys -notcontains $written) { $problems.Add("'$($component.id)' writes '$written', which is no place of the file.") }
    }
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "data-flow: $_" }
    Write-Host "docs/axChatLocal/data-flow.json does not hold: $($problems.Count) line(s) above to correct."
    exit 1
}

# A list of the file as one cell: its entries joined, or a word for none.
function Join-Cell($items, [string]$none) {
    $list = @($items | Where-Object { $_ })
    if ($list.Count -eq 0) { return $none }
    return ($list -join '; ')
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Where axChatLocal''s data flows')
$lines.Add('')
$lines.Add('Written by `tools/data-flow.ps1` from `docs/axChatLocal/data-flow.json`; never edit it by hand. The design is')
$lines.Add('`local-system.md` section 3. `tests/AxChatLocal.Tests/DataFlowTests` holds the code to the file: a network request, a')
$lines.Add('program started or a file written by axChatLocal that the file does not declare fails the test. The chain as built')
$lines.Add('today; the collections, the intake check and the custody record join with their build.')
$lines.Add('')
$lines.Add('## The components')
$lines.Add('')
$lines.Add('| Component | Reads | Writes | May reach | Never |')
$lines.Add('| --- | --- | --- | --- | --- |')
foreach ($component in $data.components) {
    $lines.Add("| $($component.name) | $(Join-Cell $component.reads 'nothing') | $(Join-Cell $component.writes 'nothing') | $(Join-Cell $component.reaches 'nothing') | $(Join-Cell $component.never 'nothing named') |")
}

$lines.Add('')
$lines.Add('## The places written')
$lines.Add('')
$lines.Add('| Place | Where | Holds | Protection | Kept | Written by |')
$lines.Add('| --- | --- | --- | --- | --- | --- |')
foreach ($place in $data.places) {
    $lines.Add("| $($place.key) | $($place.where) | $($place.holds) | $($place.protection) | $($place.kept) | $($place.by) |")
}

$lines.Add('')
$lines.Add('## What axChatLocal''s code reaches')
$lines.Add('')
$lines.Add('Each is the target of the `Outside call` comments in `src/AxChatLocal` and `src/AxChatLocal.Core`; the bundle''s page of every outside call is `docs/axKit/outside-calls.md`.')
$lines.Add('')
foreach ($destination in $data.destinations) {
    $lines.Add("- $($destination.key) ($($destination.kind)): $($destination.what).")
}

$lines.Add('')
$lines.Add('## Each piece of data, its path in words')
foreach ($path in $data.paths) {
    $lines.Add('')
    $lines.Add("### $($path.data)")
    $lines.Add('')
    $step = 0
    foreach ($place in $path.path) {
        $step++
        $lines.Add("$step. $place.")
    }
}

$text = ($lines -join "`r`n") + "`r`n"
$summary = "$(@($data.components).Count) components, $(@($data.places).Count) places, $(@($data.destinations).Count) destinations, $(@($data.paths).Count) paths"
if ($Check) {
    $current = if (Test-Path $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axChatLocal/data-flow.md is not what docs/axChatLocal/data-flow.json gives: run tools\data-flow.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axChatLocal/data-flow.md is current: $summary."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axChatLocal/data-flow.md: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
