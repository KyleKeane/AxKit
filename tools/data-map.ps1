<#
.SYNOPSIS
Writes docs\axKit\data-map.md, the page of every place axKit writes, from docs\axKit\data-map.json; or checks that the
page is current (-Check).

.DESCRIPTION
The source is docs\axKit\data-map.json (docs\axKit\road-to-6.1.md stage 2 point 2): every place axKit writes on the
computer, each with what it holds, where it is, its kind, its class (one of the five of the file's closed list, the
members of Dispatch.DataClass), the apps that write it, whether it can hold personal content, what guards the write and
how long it stays. The page is for reading with a screen reader: the classes with their places, then one table for each
kind, then one table for each app, the places of every app first, so that the question "what does this app leave on my
computer" is answered by one table.

The script also holds the file to itself: one place an id, the kind of each place one of the file's kinds, and the
class of each place one of the file's classes. What
the code must hold to the file (every write in src names a place of it, every place is written somewhere, every field
there) is tests\AxKit.Tests\DataMapTests.cs.

-Check writes nothing and exits with 1 when the page on disk is not what the file gives, or when the file does not
hold; then correct the file, run the script without -Check and commit the page. tools\pages.ps1 runs it with the other
pages. The script stays ASCII.

.EXAMPLE
  .\tools\data-map.ps1          write the page
  .\tools\data-map.ps1 -Check   say whether it is current

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\data-map.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')
$sourcePath = Join-Path $root 'docs\axKit\data-map.json'
$documentPath = Join-Path $root 'docs\axKit\data-map.md'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json

$kindIds = @($data.kinds | ForEach-Object { $_.id })
$classIds = @($data.classes | ForEach-Object { "$($_.id)" })
$problems = New-Object System.Collections.Generic.List[string]
$seen = @{}
foreach ($place in $data.places) {
    if ($seen.ContainsKey($place.id)) { $problems.Add("'$($place.id)' is the id of two places.") }
    $seen[$place.id] = $true
    if ($kindIds -notcontains $place.kind) { $problems.Add("'$($place.id)' is of the kind '$($place.kind)', which is none of the file's kinds.") }
    # -ccontains: the class is written as the list writes it, case and all.
    if ($classIds -cnotcontains "$($place.class)") { $problems.Add("'$($place.id)' is of the class '$($place.class)', which is none of the file's classes.") }
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "data-map: $_" }
    Write-Host "docs/axKit/data-map.json does not hold: $($problems.Count) line(s) above to correct."
    exit 1
}

# A text as one cell of a table: a bar would end the cell.
function Format-Cell([string]$text) {
    return $text.Replace('|', '\|')
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Every place axKit writes')
$lines.Add('')
$lines.Add('Written by `tools/data-map.ps1` from `docs/axKit/data-map.json`; never edit it by hand. `tests/AxKit.Tests/DataMapTests`')
$lines.Add('holds the code to the file: every write in `src` carries a `Data written, <place>:` comment naming a place of the file,')
$lines.Add('every place of the file is written somewhere, and every place has each of its fields. axChatLocal''s own page of where its')
$lines.Add('data flows is `docs/axChatLocal/data-flow.md`.')
$lines.Add('')
$lines.Add((Format-Cell $data.about))
$lines.Add('')
$lines.Add('## The classes')
$lines.Add('')
$lines.Add('A place has the class of the most sensitive thing it can hold; the five are the classes an app''s window has (`Dispatch.DataClass`).')
$lines.Add('')
foreach ($class in $data.classes) {
    $ofClass = @($data.places | Where-Object { "$($_.class)" -ceq "$($class.id)" } | ForEach-Object { $_.id })
    $lines.Add("- $($class.id): $($class.what); $($ofClass.Count) place(s): $($ofClass -join ', ').")
}

$lines.Add('')
$lines.Add('## The kinds')
$lines.Add('')
foreach ($kind in $data.kinds) {
    $count = @($data.places | Where-Object { $_.kind -eq $kind.id }).Count
    $lines.Add("- $($kind.id): $($kind.what); $count place(s).")
}

foreach ($kind in $data.kinds) {
    $lines.Add('')
    $lines.Add("## Kind: $($kind.id)")
    $lines.Add('')
    $ofKind = @($data.places | Where-Object { $_.kind -eq $kind.id })
    if ($ofKind.Count -eq 0) {
        $lines.Add('No place of this kind.')
        continue
    }

    $lines.Add('| Place | Class | What | Where | Apps | Personal | Protection | Kept |')
    $lines.Add('| --- | --- | --- | --- | --- | --- | --- | --- |')
    foreach ($place in $ofKind) {
        $lines.Add("| $($place.id) | $($place.class) | $(Format-Cell $place.what) | $(Format-Cell $place.path) | $(Format-Cell (@($place.apps) -join ', ')) | $(Format-Cell $place.personal) | $(Format-Cell $place.protection) | $(Format-Cell $place.kept) |")
    }
}

# Every app's places: the places of every app first, then each app the file names, in the order of their names.
$named = @{}
foreach ($place in $data.places) {
    foreach ($app in @($place.apps)) {
        if ($app -ne 'every app') { $named[$app] = $true }
    }
}
$apps = @('every app') + @(Sort-Ordinal @($named.Keys))
foreach ($app in $apps) {
    $lines.Add('')
    if ($app -eq 'every app') { $lines.Add('## App: every app') } else { $lines.Add("## App: $app") }
    $lines.Add('')
    $lines.Add('| Place | Kind | Class | Where | Personal |')
    $lines.Add('| --- | --- | --- | --- | --- |')
    foreach ($place in @($data.places | Where-Object { @($_.apps) -contains $app })) {
        $lines.Add("| $($place.id) | $($place.kind) | $($place.class) | $(Format-Cell $place.path) | $(Format-Cell $place.personal) |")
    }
}

$text = ($lines -join "`r`n") + "`r`n"
$summary = "$(@($data.places).Count) places of $(@($data.kinds).Count) kinds and $(@($data.classes).Count) classes"
if ($Check) {
    $current = if (Test-Path $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axKit/data-map.md is not what docs/axKit/data-map.json gives: run tools\data-map.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axKit/data-map.md is current: $summary."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axKit/data-map.md: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
