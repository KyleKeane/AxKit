<#
.SYNOPSIS
Prints every command withheld from axKit Tools by its reason, with its apps and menus, and by app the keys with no menu
item that act; printed, kept nowhere.

.DESCRIPTION
The catalogue of docs/axKit/mcp.md MC-7.0 (the maintainer, 2026-12-20: what he can do and what axKit Tools can do
kept in parity, and every operation withheld from them chosen with care). It reads two files and changes nothing:
docs\axKit\window-commands.json, the command inventory the window runs write (each row's "withheld", "keyKind" and
"text"), and src\AxKit.Core\WithheldReason.cs, whose members' summaries are the reasons' words.

The page has three parts. First the counts: the rows, those axKit Tools may run, those withheld, and the keys alone by
kind (moves, reads, acts). Then every reason in the order of WithheldReason, its words and under them its commands, one
a line: the menus and the label, the key, and the apps that have the row, "every app" when all of the inventory's apps
have the same row (the Options, Window and axKit menus). The keys alone are withheld by the one reason keyAlone; they
are listed with their kind. Last, by app, the keys alone that act (they change or open), each with its key: what the
user does with a key that no tool can do through a menu command of the window (CommandMarkTests' ActsWithoutCommand
names those with no such command and why).

-Reason <id> prints that reason's part alone ("setting", "keyAlone"), -App <app> that app's rows alone (its name as the
inventory has it, axFile). The inventory is as fresh as the last window run that wrote it (tools\run-scripts.ps1
-Inventory write). The script stays ASCII.

.EXAMPLE
  .\tools\withheld.ps1                   every reason, then the keys that act
  .\tools\withheld.ps1 -Reason setting   the commands withheld as a setting kept for the user
  .\tools\withheld.ps1 -App axFile       axFile's withheld commands and keys that act

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\withheld.ps1 -App axFile
#>
[CmdletBinding()]
param([string]$Reason = '', [string]$App = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')

# The reasons in their order, each with its words: the enum's members and their one-line summaries.
$source = [IO.File]::ReadAllText((Join-Path $root 'src\AxKit.Core\WithheldReason.cs'))
$enum = $source.Substring(0, $source.IndexOf('public static class CommandCatalogue'))
$reasons = New-Object System.Collections.Generic.List[object]
foreach ($match in [regex]::Matches($enum, '///\s*<summary>((?:(?!<summary>).)*?)</summary>\s*\r?\n\s*(\w+),', 'Singleline')) {
    $words = $match.Groups[1].Value -replace '<see cref="(?:[\w.]+\.)?(\w+)(?:\([^)]*\))?"\s*/>', '$1' -replace '</?c>', '' -replace '&amp;', '&'
    $member = $match.Groups[2].Value
    $reasons.Add([pscustomobject]@{ Id = $member.Substring(0, 1).ToLowerInvariant() + $member.Substring(1); Words = $words.Trim() })
}

if ($Reason -and -not ($reasons | Where-Object { $_.Id -eq $Reason })) {
    Write-Output "No reason $Reason. The reasons: $(($reasons | ForEach-Object { $_.Id }) -join ', ')."
    exit 2
}

$inventory = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\window-commands.json')) | ConvertFrom-Json
$apps = @($inventory.apps)
if ($App -and -not ($apps | Where-Object { $_.app -eq $App })) {
    Write-Output "No app $App in the inventory. The apps: $(($apps | ForEach-Object { $_.app }) -join ', ')."
    exit 2
}

# Every row with its app; a missing field reads as empty.
$rows = New-Object System.Collections.Generic.List[object]
foreach ($entry in $apps) {
    foreach ($row in @($entry.commands)) {
        $withheld = if ($row.PSObject.Properties['withheld']) { [string]$row.withheld } else { '' }
        $kind = if ($row.PSObject.Properties['keyKind']) { [string]$row.keyKind } else { '' }
        $text = if ($row.PSObject.Properties['text']) { [string]$row.text } else { '' }
        $rows.Add([pscustomobject]@{
            App = [string]$entry.app; Label = [string]$row.label; Menu = [string]$row.menu; KeyText = [string]$row.keyText
            Ai = [bool]$row.ai; KeyOnly = [bool]$row.keyOnly; Withheld = $withheld; Kind = $kind; Text = $text
        })
    }
}

$allApps = @($apps | ForEach-Object { [string]$_.app })
$shown = @($rows | Where-Object { -not $App -or $_.App -eq $App })

# The counts.
$withheldRows = @($shown | Where-Object { -not $_.Ai })
$keysAlone = @($shown | Where-Object { $_.KeyOnly })
$scope = if ($App) { $App } else { "$($allApps.Count) apps" }
Write-Output "# Withheld from axKit Tools ($scope, from docs/axKit/window-commands.json)"
Write-Output ''
Write-Output "$($shown.Count) rows: $($shown.Count - $withheldRows.Count) a tool may run, $($withheldRows.Count) withheld, of them $($keysAlone.Count) keys with no menu item ($(@($keysAlone | Where-Object { $_.Kind -eq 'moves' }).Count) move, $(@($keysAlone | Where-Object { $_.Kind -eq 'reads' }).Count) read, $(@($keysAlone | Where-Object { $_.Kind -eq 'acts' }).Count) act)."
$unreasoned = @($withheldRows | Where-Object { $_.Withheld -eq '' })
if ($unreasoned.Count -gt 0) {
    Write-Output "$($unreasoned.Count) withheld rows give no reason: the inventory is older than the catalogue; write it anew (tools\run-scripts.ps1 -Inventory write)."
}

# A command's line: its menus and label, its key, its kind for a key alone, the text it takes, and its apps.
function Format-Command($group, $count) {
    $first = $group.Group[0]
    $name = if ($first.Menu) { "$($first.Menu), $($first.Label)" } else { $first.Label }
    $parts = @($name)
    if ($first.KeyText) { $parts += $first.KeyText }
    if ($first.Kind) { $parts += $first.Kind }
    if ($first.Text) { $parts += "takes a $($first.Text) text" }
    $owners = @($group.Group | ForEach-Object { $_.App } | Select-Object -Unique)
    $where = if (-not $App -and $owners.Count -eq $count) { 'every app' } else { (@(Sort-Ordinal $owners) -join ', ') }
    return "- $($parts -join '; ') ($where)"
}

foreach ($one in $reasons) {
    if ($Reason -and $one.Id -ne $Reason) { continue }
    $ofReason = @($withheldRows | Where-Object { $_.Withheld -eq $one.Id })
    if ($ofReason.Count -eq 0) { continue }
    Write-Output ''
    Write-Output "## $($one.Id), $($ofReason.Count) rows: $($one.Words)"
    $groups = @($ofReason | Group-Object { "$($_.Menu)`t$($_.Label)`t$($_.KeyText)`t$($_.Kind)" })
    foreach ($group in @(Sort-Ordinal $groups { $_.Name })) {
        Write-Output (Format-Command $group $allApps.Count)
    }
}

if (-not $Reason -or $Reason -eq 'keyAlone') {
    Write-Output ''
    Write-Output '## The keys alone that act, by app'
    foreach ($name in @(Sort-Ordinal @($shown | ForEach-Object { $_.App } | Select-Object -Unique))) {
        $acting = @($shown | Where-Object { $_.App -eq $name -and $_.KeyOnly -and $_.Kind -eq 'acts' })
        if ($acting.Count -eq 0) { continue }
        Write-Output "### $name, $($acting.Count)"
        foreach ($row in @(Sort-Ordinal $acting { $_.Label })) {
            $key = if ($row.KeyText) { " ($($row.KeyText))" } else { '' }
            Write-Output "- $($row.Label)$key"
        }
    }
}
