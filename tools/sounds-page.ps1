<#
.SYNOPSIS
Writes docs\axKit\sounds.md, the page of axKit's sounds in a user's words; or checks that the page is current
(-Check).

.DESCRIPTION
The page is for the person who hears axKit: for every sound, what is heard, in words; when it is heard; and the switch
that turns it off, with its place in the menus, or that it has none. It is grouped by the kind of moment (the classes
of "events" in docs\axKit\families.json), one line for each sound of each kind of event; a kind with no sound is not
on it. It is written from docs\axKit\families.json and never by hand, so that it follows when a sound changes;
docs\axKit\families.md, written from the same file by tools\families.ps1, is the developers' page.

What it reads from the file, beside what families.ps1 reads:

  sounds, each member   "plain": what is heard, in words a listener recognises, never a note name, a frequency or
                        a file name alone. "switches": the switches that turn the sound off, each
                        { "apps": [...], "menu": "Options, Sounds", "item": "<the item's words>" }, an empty list
                        for a sound that always plays; without "apps" the switch is in every window. "elsewhere":
                        a sentence for the windows the switches do not name. "atFirst": a sentence when a switch is
                        off until the user turns it on.
  events, each member   "heardWhen": for a kind whose sound plays only at some of its moments, or a kind with two
                        sounds, a sentence for each sound of when it is heard (required for a kind with two).
                        "switches": for a kind whose sound has other switches than the sound has elsewhere, the
                        kind's own (an empty list: no switch).

Every run, with or without -Check, holds the file to the windows: every switch is an item with those words under that
menu in each window it names, or in every window, in the command inventory docs\axKit\window-commands.json; a key the
inventory shows for the item is written after it. A sound without its words or its switches, a kind with two sounds
without "heardWhen" for each, or a switch no window has, is a line to correct and no page is written.

tools\pages.ps1 runs it, and its -Check runs -Check; EventKindTests holds the file's words complete as well.

The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\sounds-page.ps1          # writes the page
  .\tools\sounds-page.ps1 -Check   # exit code 1 when the file does not hold or the page is not what the file gives
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$filePath = Join-Path $root 'docs\axKit\families.json'
$inventoryPath = Join-Path $root 'docs\axKit\window-commands.json'
$documentPath = Join-Path $root 'docs\axKit\sounds.md'

$file = [IO.File]::ReadAllText($filePath) | ConvertFrom-Json
$inventory = [IO.File]::ReadAllText($inventoryPath) | ConvertFrom-Json
$problems = New-Object System.Collections.Generic.List[string]

function Test-Has([object]$entry, [string]$name) { return $entry.PSObject.Properties.Name -contains $name }

# Every command of the inventory by app, menu and words; the value is the key the window shows for it, or ''.
$appNames = New-Object System.Collections.Generic.List[string]
$commandKey = @{}
foreach ($app in $inventory.apps) {
    $appNames.Add($app.app)
    foreach ($command in $app.commands) {
        $commandKey["$($app.app)|$($command.menu)|$($command.label)"] = [string]$command.keyText
    }
}

# The bundle's item that the page's opening names: in every window's Options.
foreach ($app in $appNames) {
    if (-not $commandKey.ContainsKey("$app|Options|Open the sounds folder")) { $problems.Add("inventory: $app has no item 'Open the sounds folder' under Options, which the page names in every window.") }
}

# A list of switches held to the inventory; $where says whose list it is, for the line to correct.
function Test-Switches([object]$switches, [string]$where) {
    foreach ($switch in @($switches)) {
        if (-not $switch) { continue }
        if (-not $switch.menu -or -not $switch.item) { $problems.Add("${where}: a switch without its menu or its item."); continue }
        $apps = @($appNames)
        if (Test-Has $switch 'apps') { $apps = @($switch.apps) }
        foreach ($app in $apps) {
            if (-not $commandKey.ContainsKey("$app|$($switch.menu)|$($switch.item)")) {
                $problems.Add("${where}: the switch '$($switch.menu), $($switch.item)' is not in $app's menus (docs/axKit/window-commands.json).")
            }
        }
    }
}

# --- The sounds: each with its words and its switches.
$soundById = @{}
foreach ($family in $file.sounds) {
    foreach ($member in $family.members) {
        $soundById[$member.id] = $member
        if (-not (Test-Has $member 'plain') -or -not ([string]$member.plain).Trim()) { $problems.Add("sounds: '$($member.id)' has no 'plain', its sound in a listener's words.") }
        if (-not (Test-Has $member 'switches')) { $problems.Add("sounds: '$($member.id)' has no 'switches' (an empty list for a sound that always plays)."); continue }
        Test-Switches $member.switches "sounds: '$($member.id)'"
    }
}

# --- The kinds: a sound named exists; heardWhen names only the kind's sounds, and every one of a kind with two.
foreach ($family in $file.events) {
    foreach ($member in $family.members) {
        $sounds = @($member.sounds | Where-Object { $_ })
        foreach ($sound in $sounds) {
            if (-not $soundById.ContainsKey($sound)) { $problems.Add("events: '$($member.id)' has the sound '$sound', which is no sound of the file.") }
        }
        if (Test-Has $member 'heardWhen') {
            foreach ($name in $member.heardWhen.PSObject.Properties.Name) {
                if ($sounds -cnotcontains $name) { $problems.Add("events: '$($member.id)' has 'heardWhen' for '$name', which is not one of its sounds.") }
            }
        }
        if ($sounds.Count -gt 1) {
            foreach ($sound in $sounds) {
                if (-not (Test-Has $member 'heardWhen') -or -not (Test-Has $member.heardWhen $sound)) { $problems.Add("events: '$($member.id)' has two sounds and no 'heardWhen' for '$sound'.") }
            }
        }
        if (Test-Has $member 'switches') { Test-Switches $member.switches "events: '$($member.id)'" }
    }
}

if ($problems.Count -gt 0) {
    foreach ($problem in $problems) { Write-Host $problem }
    Write-Host "docs/axKit/families.json does not hold for the sounds page: $($problems.Count) line(s) above to correct."
    exit 1
}

# --- The page.

# Names joined as a sentence says them: "a", "a and b", "a, b and c".
function Join-Words([object]$words) {
    $list = @($words)
    if ($list.Count -le 1) { return ($list -join '') }
    return (($list | Select-Object -First ($list.Count - 1)) -join ', ') + ' and ' + $list[$list.Count - 1]
}

# The switch sentence of a sound at one kind's moment.
function Get-SwitchText([object]$sound, [object]$kind) {
    $switches = @($sound.switches)
    $elsewhere = ''
    $atFirst = ''
    if (Test-Has $sound 'elsewhere') { $elsewhere = $sound.elsewhere }
    if (Test-Has $sound 'atFirst') { $atFirst = $sound.atFirst }
    if (Test-Has $kind 'switches') {
        $switches = @($kind.switches)
        $elsewhere = ''
        $atFirst = ''
    }
    $switches = @($switches | Where-Object { $_ })
    if ($switches.Count -eq 0) { return 'Switch: none, it always plays.' }

    $parts = New-Object System.Collections.Generic.List[string]
    foreach ($switch in $switches) {
        $apps = @($appNames)
        $place = 'in every window'
        if (Test-Has $switch 'apps') {
            $apps = @($switch.apps)
            $place = 'in ' + (Join-Words $apps)
        }
        $text = "$place, $($switch.menu), $($switch.item)"
        $key = $commandKey["$($apps[0])|$($switch.menu)|$($switch.item)"]
        if ($key) { $text += ", or $key" }
        $parts.Add($text)
    }
    $line = 'Switch: ' + ($parts -join '; ') + '.'
    if ($elsewhere) { $line += ' ' + $elsewhere }
    if ($atFirst) { $line += ' ' + $atFirst }
    return $line
}

# A kind's "when" for a listener: the specification's numbers left out.
function Get-When([string]$when) {
    return ([regex]::Replace($when, '\s*\(SPEC [^)]*\)', '')).Trim()
}

$lineCount = 0
$kindCount = 0
$p = New-Object System.Collections.Generic.List[string]
$p.Add('# The sounds of axKit')
$p.Add('')
$p.Add('A sound of axKit tells you that a moment of one kind has come. This page names every sound in words, grouped by the kind of moment. Each line says what you hear, when you hear it, and the switch that turns it off, with its place in the menus.')
$p.Add('')
$p.Add('A moment that has no sound is not on this page. Some sounds are heard in one or two apps only, and their switch names those apps.')
$p.Add('')
$p.Add('Most of these sounds can be replaced by a sound file of your own: Options, Open the sounds folder, in any window. The folder holds a list of the names a file can have.')
foreach ($family in $file.events) {
    $members = @($family.members | Where-Object { @($_.sounds | Where-Object { $_ }).Count -gt 0 })
    if ($members.Count -eq 0) { continue }
    $p.Add('')
    $p.Add("## $($family.title)")
    $p.Add('')
    foreach ($member in $members) {
        $kindCount++
        foreach ($name in @($member.sounds | Where-Object { $_ })) {
            $sound = $soundById[$name]
            $line = "- $($sound.plain) When: $(Get-When $member.when)"
            if ((Test-Has $member 'heardWhen') -and (Test-Has $member.heardWhen $name)) { $line += ' ' + $member.heardWhen.$name }
            $line += ' ' + (Get-SwitchText $sound $member)
            $p.Add($line)
            $lineCount++
        }
    }
}
$text = ($p -join "`r`n") + "`r`n"
$summary = "$lineCount lines for $kindCount kinds of event with a sound."

if ($Check) {
    $current = if (Test-Path $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axKit/sounds.md is not what families.json and the command inventory give: run tools\sounds-page.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axKit/sounds.md is current: $summary"
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axKit/sounds.md: $summary"
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
