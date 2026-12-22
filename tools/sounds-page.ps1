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

The sound design, read from the same file (docs\axKit\events.md EV-5.7):

  soundDesign           the maintainer's rules of sound, and the closed lists of words a shape is said in: the
                        voices, the directions and the registers.
  sounds, each member   "shape": { "voice", "direction", "ms", "register" }, in those words; a voice of two parts is
                        written "swoop and note". SoundShapeTests holds each shape to the samples.
  events, each class    "design": "ear", what the class is to the ear; "voices"; "longestMs"; "directions", each
                        { "is": [...], "says", "from": [rule ids or "as-built"], "kinds": [...], "sounds": [...]
                        when it holds only some of the kinds' sounds, "longestMs" when longer than the class's }.
                        Every sound of every kind of the class is under exactly one direction. One class may hold a
                        "system" of requests (the attention requests): its rule, its "sound" sentence, and each
                        request with its kind, whether it is built, and whether the word comes before it
                        ("attention": always, some windows, never, or decided: at the moments the maintainer
                        decided, which its "today" says).
  events, each member   "keptByEar": { "<sound>": "<date>: '<his words>'" }, a sound of the kind that goes against
                        its class's design and that the maintainer heard again and kept as it is.

The page gives each class its design first, then its sounds with their shapes; and at its end the sounds whose
direction, voice or length goes against the direction they are under, those he kept apart from those waiting for his
ear, and the requests that do not follow their system yet. Nothing on it is decided by the page. A "keptByEar" on a
sound that follows its class is a line to correct and no page is written, so that a mark cannot outlive its reason;
a sound that strays and has no mark is listed as waiting, so that a new one shows itself.

Every run, with or without -Check, holds the file to the windows: every switch is an item with those words under that
menu in each window it names, or in every window, in the command inventory docs\axKit\window-commands.json; a key the
inventory shows for the item is written after it. A sound without its words, its switches or its shape, a kind with two
sounds without "heardWhen" for each, a class with a sound and no design, a sound under no direction or under two, or a
switch no window has, is a line to correct and no page is written.

tools\pages.ps1 runs it, and its -Check runs -Check; EventKindTests holds the file's words complete as well.

The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\sounds-page.ps1          # writes the page
  .\tools\sounds-page.ps1 -Check   # exit code 1 when the file does not hold or the page is not what the file gives

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\sounds-page.ps1 -Check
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
        if (Test-Has $member 'keptByEar') {
            foreach ($name in $member.keptByEar.PSObject.Properties.Name) {
                if ($sounds -cnotcontains $name) { $problems.Add("events: '$($member.id)' has 'keptByEar' for '$name', which is not one of its sounds.") }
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

# --- The design: the file's words for a shape, each sound's shape, each class's design, the attention requests.
$voiceIds = @()
$directionIds = @()
$registerIds = @()
$ruleById = @{}
if (Test-Has $file 'soundDesign') {
    $voiceIds = @($file.soundDesign.voices | ForEach-Object { [string]$_.id })
    $directionIds = @($file.soundDesign.directions | ForEach-Object { [string]$_.id })
    $registerIds = @($file.soundDesign.registers | ForEach-Object { [string]$_.id })
    foreach ($rule in @($file.soundDesign.rules)) { $ruleById[[string]$rule.id] = $rule }
} else {
    $problems.Add("soundDesign: the file has none: the maintainer's rules and the words of a sound's shape.")
}

foreach ($family in $file.sounds) {
    foreach ($member in $family.members) {
        if (-not (Test-Has $member 'shape')) { $problems.Add("sounds: '$($member.id)' has no 'shape': its voice, direction, length in ms and register."); continue }
        $shape = $member.shape
        foreach ($voice in @(([string]$shape.voice) -split ' and ')) {
            if ($voice -cne 'varies' -and $voiceIds -cnotcontains $voice) { $problems.Add("sounds: '$($member.id)' has the voice '$voice', which is none of soundDesign's voices.") }
        }
        if ($directionIds -cnotcontains [string]$shape.direction) { $problems.Add("sounds: '$($member.id)' has no direction of soundDesign's directions.") }
        if ($registerIds -cnotcontains [string]$shape.register) { $problems.Add("sounds: '$($member.id)' has no register of soundDesign's registers.") }
        if (-not (Test-Has $shape 'ms') -or [int]$shape.ms -le 0) { $problems.Add("sounds: '$($member.id)' has no length in ms.") }
    }
}

# Each kind's class, by the kind's id.
$classOfKind = @{}
foreach ($family in $file.events) { foreach ($member in $family.members) { $classOfKind[[string]$member.id] = $family } }

# The direction of the design each sound of each kind is under, by "class|kind|sound".
$wayOf = @{}
foreach ($family in $file.events) {
    $kindIds = @($family.members | ForEach-Object { [string]$_.id })
    $withSound = @($family.members | Where-Object { @($_.sounds | Where-Object { $_ }).Count -gt 0 })
    if ($withSound.Count -eq 0) { continue }
    if (-not (Test-Has $family 'design')) { $problems.Add("events: the class '$($family.id)' has kinds with a sound and no 'design'."); continue }
    $design = $family.design
    if (-not ([string]$design.ear).Trim()) { $problems.Add("events: the design of '$($family.id)' has no 'ear', what the class is to the ear.") }
    if ([int]$design.longestMs -le 0) { $problems.Add("events: the design of '$($family.id)' has no 'longestMs'.") }
    foreach ($voice in @($design.voices)) {
        if ($voiceIds -cnotcontains [string]$voice) { $problems.Add("events: the design of '$($family.id)' has the voice '$voice', which is none of soundDesign's voices.") }
    }
    $ways = @($design.directions | Where-Object { $_ })
    foreach ($way in $ways) {
        $named = @($way.kinds | Where-Object { $_ })
        if ($named.Count -eq 0) { $problems.Add("events: a direction of the design of '$($family.id)' names no kind.") }
        foreach ($kind in $named) {
            if ($kindIds -cnotcontains [string]$kind) { $problems.Add("events: a direction of the design of '$($family.id)' names '$kind', which is no kind of the class.") }
        }
        foreach ($is in @($way.is)) {
            if ([string]$is -cne 'any' -and $directionIds -cnotcontains [string]$is) { $problems.Add("events: a direction of the design of '$($family.id)' is '$is', which is no direction of soundDesign.") }
        }
        foreach ($from in @($way.from)) {
            if ([string]$from -cne 'as-built' -and -not $ruleById.ContainsKey([string]$from)) { $problems.Add("events: a direction of the design of '$($family.id)' comes from '$from', which is no rule of soundDesign.") }
        }
        if (-not ([string]$way.says).Trim()) { $problems.Add("events: a direction of the design of '$($family.id)' says nothing.") }
    }
    foreach ($member in $withSound) {
        foreach ($sound in @($member.sounds | Where-Object { $_ })) {
            $under = @($ways | Where-Object { (@($_.kinds) -ccontains [string]$member.id) -and (-not (Test-Has $_ 'sounds') -or (@($_.sounds) -ccontains [string]$sound)) })
            if ($under.Count -ne 1) { $problems.Add("events: the sound $sound of '$($member.id)' is under $($under.Count) directions of the design of '$($family.id)', where it must be under one."); continue }
            $wayOf["$($family.id)|$($member.id)|$sound"] = $under[0]
        }
    }
    if (Test-Has $design 'system') {
        $requested = @{}
        foreach ($request in @($design.system.requests)) {
            if ($request.built -and -not [string]$request.kind) { $problems.Add("events: the request '$($request.name)' is built and names no kind.") }
            if ([string]$request.kind) {
                $requested[[string]$request.kind] = $true
                if (-not $classOfKind.ContainsKey([string]$request.kind)) { $problems.Add("events: the request '$($request.name)' names the kind '$($request.kind)', which is no kind of the file.") }
            }
            if (@('always', 'some windows', 'never', 'decided') -cnotcontains [string]$request.attention) { $problems.Add("events: the request '$($request.name)' has no 'attention' of always, some windows, never or decided.") }
        }
        foreach ($member in $withSound) {
            if (-not $requested.ContainsKey([string]$member.id)) { $problems.Add("events: the class '$($family.id)' is a system of requests, and its kind '$($member.id)' has a sound and is none of its requests.") }
        }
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

# The first sentence of a kind's "when", up to its first colon: the short form of the list at the end.
function Get-ShortWhen([string]$when) {
    $text = Get-When $when
    $cut = $text.Length
    foreach ($mark in @(': ', '. ')) {
        $at = $text.IndexOf($mark)
        if ($at -gt 0 -and $at -lt $cut) { $cut = $at }
    }
    return $text.Substring(0, $cut).TrimEnd('.')
}

# A direction as the page says it.
function Get-DirectionWord([string]$direction) {
    switch -CaseSensitive ($direction) {
        'rises' { return 'rising' }
        'falls' { return 'falling' }
        'none' { return 'no one pitch' }
        'any' { return 'any way' }
        default { return $direction }
    }
}

# A sound's shape in words: voice, direction, length, register.
function Get-ShapeText([object]$shape) {
    if ([string]$shape.voice -ceq 'varies') { return "Shape: its voice, its direction and its register vary by app; at most $($shape.ms) milliseconds." }
    $register = ''
    if (@('none', 'varies') -cnotcontains [string]$shape.register) { $register = ", $($shape.register)" }
    return "Shape: $($shape.voice), $(Get-DirectionWord $shape.direction), $($shape.ms) milliseconds$register."
}

# Where a direction of a design comes from, in words.
function Get-FromText([object]$from) {
    $words = @($from | ForEach-Object { if ([string]$_ -ceq 'as-built') { 'as built' } else { $ruleById[[string]$_].short } })
    return Join-Words $words
}

$lineCount = 0
$kindCount = 0
$p = New-Object System.Collections.Generic.List[string]
$p.Add('# The sounds of axKit')
$p.Add('')
$p.Add('A sound of axKit tells you that a moment of one kind has come. This page names every sound in words, grouped by the kind of moment. Each line says what you hear, its shape, when you hear it, and the switch that turns it off, with its place in the menus.')
$p.Add('')
$p.Add('A moment that has no sound is not on this page. Some sounds are heard in one or two apps only, and their switch names those apps.')
$p.Add('')
$p.Add('Most of these sounds can be replaced by a sound file of your own: Options, Open the sounds folder, in any window. The folder holds a list of the names a file can have.')
$p.Add('')
$p.Add('## How the sounds are designed')
$p.Add('')
$p.Add($file.soundDesign.learn)
$p.Add('')
$p.Add('The rules the maintainer gave:')
$p.Add('')
foreach ($rule in @($file.soundDesign.rules)) { $p.Add("- $($rule.rule) $($rule.given)") }
$p.Add('')
$p.Add('A shape is said in these words. The voices:')
$p.Add('')
foreach ($entry in @($file.soundDesign.voices)) { $p.Add("- $($entry.id): $($entry.what).") }
$p.Add('')
$p.Add('The direction, from the first pitch to the last:')
$p.Add('')
foreach ($entry in @($file.soundDesign.directions)) { $p.Add("- $(Get-DirectionWord $entry.id): $($entry.what).") }
$p.Add('')
$p.Add('The register, by the main pitch, each pitch counted for as long as it sounds:')
$p.Add('')
foreach ($entry in @($file.soundDesign.registers)) { $p.Add("- $($entry.id): $($entry.what).") }
foreach ($family in $file.events) {
    $members = @($family.members | Where-Object { @($_.sounds | Where-Object { $_ }).Count -gt 0 })
    if ($members.Count -eq 0) { continue }
    $design = $family.design
    $p.Add('')
    $p.Add("## $($family.title)")
    $p.Add('')
    $p.Add($design.ear)
    $p.Add('')
    $p.Add('Its design:')
    $p.Add('')
    foreach ($way in @($design.directions)) {
        $line = "- $($way.says) Direction: $((@($way.is) | ForEach-Object { Get-DirectionWord $_ }) -join ' or ')."
        if (Test-Has $way 'longestMs') { $line += " Up to $($way.longestMs) milliseconds." }
        $line += " From: $(Get-FromText $way.from)."
        $p.Add($line)
    }
    $p.Add("- Voices: $(Join-Words @($design.voices)).")
    $p.Add("- At most $($design.longestMs) milliseconds, unless a line above says more.")
    if (Test-Has $design 'system') {
        $system = $design.system
        $p.Add('')
        $p.Add("### $($system.name)")
        $p.Add('')
        $p.Add($system.rule)
        $p.Add('')
        $p.Add("$($system.sound) $($system.door)")
        $p.Add('')
        foreach ($request in @($system.requests)) { $p.Add("- $($request.name): $($request.what) Today: $($request.today)") }
    }
    $p.Add('')
    $p.Add('### Its sounds')
    $p.Add('')
    foreach ($member in $members) {
        $kindCount++
        foreach ($name in @($member.sounds | Where-Object { $_ })) {
            $sound = $soundById[$name]
            $line = "- $($sound.plain) $(Get-ShapeText $sound.shape) When: $(Get-When $member.when)"
            if ((Test-Has $member 'heardWhen') -and (Test-Has $member.heardWhen $name)) { $line += ' ' + $member.heardWhen.$name }
            $line += ' ' + (Get-SwitchText $sound $member)
            $p.Add($line)
            $lineCount++
        }
    }
}

# --- The sounds that do not follow their class: direction, voice or length against the direction they are under.
$offCount = 0
$keptLines = New-Object System.Collections.Generic.List[string]
$waitingLines = New-Object System.Collections.Generic.List[string]
$systemOf = $null
foreach ($family in $file.events) {
    if (-not (Test-Has $family 'design')) { continue }
    $design = $family.design
    if (Test-Has $design 'system') { $systemOf = $family }
    foreach ($member in $family.members) {
        foreach ($name in @($member.sounds | Where-Object { $_ })) {
            $way = $wayOf["$($family.id)|$($member.id)|$name"]
            $sound = $soundById[$name]
            $shape = $sound.shape
            $reasons = New-Object System.Collections.Generic.List[string]
            if ((@($way.is) -cnotcontains 'any') -and (@($way.is) -cnotcontains [string]$shape.direction)) {
                $reasons.Add("It is $(Get-DirectionWord $shape.direction), where its class says: $($way.says)")
            }
            $strange = @(([string]$shape.voice) -split ' and ' | Where-Object { $_ -cne 'varies' -and @($design.voices) -cnotcontains $_ })
            if ($strange.Count -gt 0) { $reasons.Add("Its voice is $($shape.voice), and the voices of its class are $(Join-Words @($design.voices)).") }
            $limit = [int]$design.longestMs
            if (Test-Has $way 'longestMs') { $limit = [int]$way.longestMs }
            if ([int]$shape.ms -gt $limit) { $reasons.Add("It lasts $($shape.ms) milliseconds, longer than the $limit of its class.") }
            $kept = (Test-Has $member 'keptByEar') -and (Test-Has $member.keptByEar $name)
            if ($reasons.Count -eq 0) {
                if ($kept) { $problems.Add("events: '$($member.id)' has 'keptByEar' for '$name', which follows its class: take the mark away.") }
                continue
            }
            $offCount++
            $line = "- $(Get-ShortWhen $member.when), in $($family.title): $($sound.plain) $($reasons -join ' ')"
            if ($kept) { $keptLines.Add("$line Kept as it is by the maintainer's ear, $($member.keptByEar.$name).") } else { $waitingLines.Add($line) }
        }
    }
}
if ($problems.Count -gt 0) {
    foreach ($problem in $problems) { Write-Host $problem }
    Write-Host "docs/axKit/families.json does not hold for the sounds page: $($problems.Count) line(s) above to correct."
    exit 1
}
$p.Add('')
$p.Add('## Sounds that do not follow their class')
$p.Add('')
$p.Add('Each of these goes against the design of its class, in its direction, its voice or its length. The maintainer has heard some of them again and kept them as they are; the others wait for that hearing.')
$p.Add('')
$p.Add('Waiting for the maintainer''s ear:')
$p.Add('')
if ($waitingLines.Count -eq 0) { $p.Add('None today.') } else { foreach ($line in $waitingLines) { $p.Add($line) } }
$p.Add('')
$p.Add('Kept as they are by the maintainer''s ear:')
$p.Add('')
if ($keptLines.Count -eq 0) { $p.Add('None today.') } else { foreach ($line in $keptLines) { $p.Add($line) } }

# --- The attention requests that do not follow their system yet.
if ($systemOf) {
    $system = $systemOf.design.system
    $p.Add('')
    $p.Add("### $($system.name) that do not follow the system yet")
    $p.Add('')
    $p.Add("Each request below is not yet what the rule of $($system.name.ToLowerInvariant()) says: a sound, the word before its name, and its own kind at the door.")
    $p.Add('')
    foreach ($request in @($system.requests)) {
        $reasons = New-Object System.Collections.Generic.List[string]
        if (-not $request.built) {
            $reasons.Add('Not built yet.')
        } else {
            $kindClass = $classOfKind[[string]$request.kind]
            if ([string]$kindClass.id -cne [string]$systemOf.id) { $reasons.Add("Its kind is in another class, $($kindClass.title).") }
            $kindSounds = @(@($kindClass.members | Where-Object { [string]$_.id -ceq [string]$request.kind })[0].sounds | Where-Object { $_ })
            if ($kindSounds.Count -eq 0) { $reasons.Add('It has no sound.') }
            if ([string]$request.attention -ceq 'some windows') { $reasons.Add('The word Attention comes before it in some windows only.') }
            if ([string]$request.attention -ceq 'never') { $reasons.Add('The word Attention does not come before it.') }
        }
        if ($reasons.Count -eq 0) { continue }
        $p.Add("- $($request.name): $($reasons -join ' ')")
    }
}
$text = ($p -join "`r`n") + "`r`n"
$summary = "$lineCount lines for $kindCount kinds of event with a sound; $offCount do not follow their class, $($keptLines.Count) of them kept by the maintainer's ear."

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
