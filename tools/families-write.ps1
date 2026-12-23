<#
.SYNOPSIS
  Writes one kind of event's entry of docs\axKit\families.json from its fields (add, set), and names the lines the same
  change needs elsewhere. Started by tools\families.ps1 add|set; its own options are here.

.DESCRIPTION
  families.json is written for people and held to the code by EventKindTests and by tools\families.ps1 -Check. An entry of
  "events" is a member of a family with these fields, in this order: id, when, starts (ids of "actions"), sounds (ids of
  "sounds", none for a silent kind), words, apps, note, heardWhen (for each sound, when it is heard; every sound of a
  kind that has two, and none the kind does not have), raised ("not-yet" or "never" for a kind no file under src names,
  docs\axKit\events.md EV-6.4; absent for a kind that is raised). The file is changed as text: every byte outside the
  entry stays.

    add -Kind <id> -Family <family id> -When <text> -Starts <a,b> -Words <text> -Apps <text> [-Sounds <A,B>] [-Note <text>]
        [-HeardWhen "Sound=when;;Sound=when"] [-Raised not-yet|never] [-After <kind id>]
        the new entry goes after -After (a kind of the file; its family is the new kind's), or at the end of -Family.
        The enumeration of the kinds follows the file's order, so -After is the place of the new kind in EventKind too.
    set -Kind <id> [-When ..] [-Starts ..] [-Sounds ..] [-Words ..] [-Apps ..] [-Note ..] [-HeardWhen ..] [-Raised ..]
        each field given replaces that field of the entry; a field left out stays; -Note "", -HeardWhen "" or
        -Raised "" takes the field out. A field the entry lacks is put where its order says.

  Refused, with the file's own words: an id that is not small letters, digits and hyphens, or is already a kind (add), or
  is none (set); a family that is none; an action in -Starts or a sound in -Sounds that the file lacks; a heardWhen that
  does not match the sounds; a -Raised other than not-yet, never or "". What is printed names, never edits, the lines of the code the change needs: EventKind.cs (the
  enumeration name, after which kind) and EventPresenter.cs (the table's row, the sounds), and the pages to write again.
  -Repository is the repository's folder, in place of this one (the tests). The script stays ASCII.

.EXAMPLE
  .\tools\families.ps1 add -Kind sent-late -Family result -After sent -When "It was sent after a wait." -Starts key,menu -Words "Sent." -Apps "Every window."
  .\tools\families.ps1 set -Kind edge -Note "A new note for the kind."

.ROLE
  Group: helper
  For: scripts
  Example: .\tools\families-write.ps1 set -Kind edge -Note 'A new note for the kind.'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)][ValidateSet('add', 'set')][string]$Command,
    [string]$Kind = '',
    [string]$Family = '',
    [string]$After = '',
    [string]$When = '',
    [string[]]$Starts = @(),
    [string[]]$Sounds = @(),
    [string]$Words = '',
    [string]$Apps = '',
    [string]$Note = '',
    [string[]]$HeardWhen = @(),
    [string]$Raised = '',
    [string]$Repository = ''
)

$ErrorActionPreference = 'Stop'
# A list given on a command line by -File arrives as one text: commas split starts and sounds, ';;' splits heardWhen.
$Starts = @($Starts | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$Sounds = @($Sounds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$HeardWhen = @($HeardWhen | ForEach-Object { $_ -split ';;' } | Where-Object { $_ })
$base = $Repository
if (-not $base) { $base = Split-Path -Parent $PSScriptRoot }
. (Join-Path $PSScriptRoot 'tracking-lines.ps1')

function Stop-With([string]$Text) {
    Write-Host "families: $Text"
    exit 1
}

$path = Join-Path $base 'docs\axKit\families.json'
$file = Read-TrackingFile $path '^  "events":\s*\[\s*$'
if ($null -eq $file) { Stop-With 'docs/axKit/families.json has no "events" list.' }
$all = [System.Collections.Generic.List[string]]$file.Lines
$document = ($file.Lines -join $file.Newline) | ConvertFrom-Json

$actionIds = @($document.actions | ForEach-Object { $_.members } | ForEach-Object { $_.id })
$soundIds = @($document.sounds | ForEach-Object { $_.members } | ForEach-Object { $_.id })
$familyIds = @($document.events | ForEach-Object { $_.id })

# The members of "events" as they stand in the text: id, family, the lines of the block.
$endOfEvents = -1
for ($i = $file.Open + 1; $i -lt $all.Count; $i++) { if ($all[$i] -match '^  \],?\s*$') { $endOfEvents = $i; break } }
$members = @()
$currentFamily = ''
for ($i = $file.Open + 1; $i -lt $endOfEvents; $i++) {
    if ($all[$i] -match '^      "id": "([^"]+)",\s*$') { $currentFamily = $Matches[1] }
    if ($all[$i] -ceq '        {' -and $all[$i + 1] -match '^          "id": "([^"]+)",?\s*$') {
        $id = $Matches[1]
        $end = $i + 1
        while ($all[$end] -notmatch '^        \},?\s*$') { $end++ }
        $members += [pscustomobject]@{ Id = $id; Family = $currentFamily; Start = $i; End = $end }
    }
}

$order = @('id', 'when', 'starts', 'sounds', 'words', 'apps', 'note', 'heardWhen', 'raised')

function Get-Rank([string]$Field) {
    $at = [array]::IndexOf($order, $Field)
    if ($at -lt 0) { return 99 }
    return $at
}

function Get-FieldLines([string]$Field, $Value) {
    $pad = '          '
    if ($Field -eq 'starts' -or $Field -eq 'sounds') {
        return @($pad + '"' + $Field + '": [' + ((@($Value) | ForEach-Object { ConvertTo-JsonText $_ }) -join ', ') + ']')
    }
    if ($Field -eq 'heardWhen') {
        $out = @($pad + '"heardWhen": {')
        $names = @($Value.Keys)
        for ($n = 0; $n -lt $names.Count; $n++) {
            $comma = ','
            if ($n -eq $names.Count - 1) { $comma = '' }
            $out += $pad + '  ' + (ConvertTo-JsonText $names[$n]) + ': ' + (ConvertTo-JsonText $Value[$names[$n]]) + $comma
        }
        $out += $pad + '}'
        return $out
    }
    return @($pad + '"' + $Field + '": ' + (ConvertTo-JsonText "$Value"))
}

# The enumeration name of a kind: its id with a capital at each word, as EventPresenter.Id reads it back.
function Get-KindName([string]$Id) {
    return (($Id -split '-' | ForEach-Object { $_.Substring(0, 1).ToUpperInvariant() + $_.Substring(1) }) -join '')
}

if ($Kind -notmatch '^[a-z][a-z0-9]*(-[a-z0-9]+)*$') { Stop-With "the kind '$Kind' is no id: small letters, digits and hyphens, as EventPresenter.Id writes a kind." }
$existing = @($members | Where-Object { $_.Id -ceq $Kind })

# What the entry says after the change: a field given, else the one it has.
$given = $PSBoundParameters
$old = $null
if ($Command -eq 'set') {
    if ($existing.Count -eq 0) { Stop-With "'$Kind' is no kind of events in the file." }
    $old = @($document.events | ForEach-Object { $_.members } | Where-Object { $_.id -ceq $Kind })[0]
} elseif ($existing.Count -gt 0) {
    Stop-With "'$Kind' is already a kind of the file (family $($existing[0].Family))."
} else {
    foreach ($need in @('When', 'Starts', 'Words', 'Apps')) {
        if (-not $given.ContainsKey($need) -or -not "$($given[$need])".Trim()) { Stop-With "add needs -$need." }
    }
}

function Get-Final([string]$Field, $GivenValue) {
    if ($Command -eq 'set' -and -not $given.ContainsKey($Field)) { return $old.$Field }
    return $GivenValue
}
$finalStarts = @(Get-Final 'Starts' $Starts | Where-Object { $_ })
$finalSounds = @(Get-Final 'Sounds' $Sounds | Where-Object { $_ })
$heard = [ordered]@{}
if ($given.ContainsKey('HeardWhen')) {
    foreach ($pair in @($HeardWhen | Where-Object { $_ })) {
        $at = $pair.IndexOf('=')
        if ($at -lt 1) { Stop-With "-HeardWhen wants Sound=words, and '$pair' is not." }
        $heard[$pair.Substring(0, $at)] = $pair.Substring($at + 1)
    }
} elseif ($Command -eq 'set' -and $null -ne $old.heardWhen) {
    foreach ($property in $old.heardWhen.PSObject.Properties) { $heard[$property.Name] = $property.Value }
}

if ($Raised -and $Raised -cne 'not-yet' -and $Raised -cne 'never') { Stop-With "-Raised is not-yet, never, or '' to take the mark out; '$Raised' is none of them." }
foreach ($start in $finalStarts) { if ($actionIds -cnotcontains $start) { Stop-With "'$Kind' is started by '$start', which is no action of the file." } }
foreach ($sound in $finalSounds) { if ($soundIds -cnotcontains $sound) { Stop-With "'$Kind' has the sound '$sound', which is no sound of the file." } }
foreach ($name in $heard.Keys) { if ($finalSounds -cnotcontains $name) { Stop-With "'$Kind': 'heardWhen' names a sound that is not one of the kind's ($name)." } }
if ($finalSounds.Count -gt 1) {
    foreach ($sound in $finalSounds) { if (-not $heard.Contains($sound)) { Stop-With "'$Kind' has two sounds: 'heardWhen' must say when each is heard ($sound is missing)." } }
}

# The values of each field the entry has now, in the order of the text.
$values = @{
    when = Get-Final 'When' $When; starts = $finalStarts; sounds = $finalSounds
    words = Get-Final 'Words' $Words; apps = Get-Final 'Apps' $Apps; note = Get-Final 'Note' $Note
}

if ($Command -eq 'add') {
    if ($After) {
        $prev = @($members | Where-Object { $_.Id -ceq $After })
        if ($prev.Count -eq 0) { Stop-With "-After '$After' is no kind of the file." }
        $prev = $prev[0]
    } else {
        if ($familyIds -cnotcontains $Family) { Stop-With "add needs -Family or -After; the families are $($familyIds -join ', ')." }
        $inFamily = @($members | Where-Object { $_.Family -ceq $Family })
        if ($inFamily.Count -eq 0) { Stop-With "the family '$Family' holds no kind to put the new one after: use -After." }
        $prev = $inFamily[-1]
    }
    $fields = @(@('id', $Kind), @('when', $values.when), @('starts', $values.starts), @('sounds', $values.sounds), @('words', $values.words), @('apps', $values.apps))
    if ("$($values.note)".Trim()) { $fields += , @('note', $values.note) }
    if ($heard.Count -gt 0) { $fields += , @('heardWhen', $heard) }
    if ($Raised) { $fields += , @('raised', $Raised) }
    $block = @('        {')
    for ($n = 0; $n -lt $fields.Count; $n++) {
        $fieldLines = @(Get-FieldLines $fields[$n][0] $fields[$n][1])
        if ($n -lt $fields.Count - 1) { $fieldLines[-1] = $fieldLines[-1] + ',' }
        $block += $fieldLines
    }
    $closing = '        },'
    if ($all[$prev.End] -notmatch ',\s*$') {
        $all[$prev.End] = '        },'
        $closing = '        }'
    }
    $block += $closing
    $all.InsertRange($prev.End + 1, [string[]]$block)
    Save-TrackingLines $file $all
    $count = $members.Count + 1
    Write-Host "families: added '$Kind' to the family $($prev.Family), after '$($prev.Id)' ($count kinds)."
    $previousName = Get-KindName $prev.Id
} else {
    $member = $existing[0]
    # The fields of the entry as the text has them, each with its lines, in the text's order.
    $model = New-Object System.Collections.Generic.List[object]
    for ($i = $member.Start + 1; $i -lt $member.End; $i++) {
        if ($all[$i] -match '^          "(\w+)":') { $model.Add([pscustomobject]@{ Name = $Matches[1]; Lines = @() }) }
        $model[$model.Count - 1].Lines += ($all[$i] -replace ',\s*$', '')
    }
    $changes = @{}
    if ($given.ContainsKey('When')) { $changes['when'] = $When }
    if ($given.ContainsKey('Starts')) { $changes['starts'] = $finalStarts }
    if ($given.ContainsKey('Sounds')) { $changes['sounds'] = $finalSounds }
    if ($given.ContainsKey('Words')) { $changes['words'] = $Words }
    if ($given.ContainsKey('Apps')) { $changes['apps'] = $Apps }
    if ($given.ContainsKey('Note')) { if ($Note) { $changes['note'] = $Note } else { $changes['note'] = $null } }
    if ($given.ContainsKey('HeardWhen')) { if ($heard.Count -gt 0) { $changes['heardWhen'] = $heard } else { $changes['heardWhen'] = $null } }
    if ($given.ContainsKey('Raised')) { if ($Raised) { $changes['raised'] = $Raised } else { $changes['raised'] = $null } }
    if ($changes.Count -eq 0) { Stop-With 'set needs a field to change: -When, -Starts, -Sounds, -Words, -Apps, -Note, -HeardWhen or -Raised.' }
    foreach ($name in $changes.Keys) {
        $at = -1
        for ($n = 0; $n -lt $model.Count; $n++) { if ($model[$n].Name -ceq $name) { $at = $n } }
        if ($null -eq $changes[$name]) {
            if ($at -ge 0) { $model.RemoveAt($at) }
            continue
        }
        $entry = [pscustomobject]@{ Name = $name; Lines = @(Get-FieldLines $name $changes[$name]) }
        if ($at -ge 0) { $model[$at] = $entry; continue }
        $place = $model.Count
        for ($n = 0; $n -lt $model.Count; $n++) { if ((Get-Rank $model[$n].Name) -gt (Get-Rank $name)) { $place = $n; break } }
        $model.Insert($place, $entry)
    }
    $block = @('        {')
    for ($n = 0; $n -lt $model.Count; $n++) {
        $fieldLines = @($model[$n].Lines)
        if ($n -lt $model.Count - 1) { $fieldLines[-1] = $fieldLines[-1] + ',' }
        $block += $fieldLines
    }
    $closing = ($all[$member.End] -replace '^\s*', '        ')
    $block += $closing
    $all.RemoveRange($member.Start, $member.End - $member.Start + 1)
    $all.InsertRange($member.Start, [string[]]$block)
    Save-TrackingLines $file $all
    Write-Host "families: set $($changes.Keys -join ', ') of '$Kind'."
}

# What the same change needs in the code and the pages; named here, never edited.
$name = Get-KindName $Kind
$sounded = ($finalSounds | ForEach-Object { "EventSound.$_" }) -join ', '
if ($Command -eq 'add') {
    Write-Host "families: still to do: AxKit.Core/Events/EventKind.cs, add the value '$name,' with its summary right after '$previousName,' (the enumeration follows the file's order)."
}
if ($Command -eq 'add' -and $finalSounds.Count -gt 0) {
    Write-Host "families: still to do: AxKit.Core/Events/EventPresenter.cs, in Given(), add the row 'EventKind.$name => [$sounded],'."
} elseif ($Command -eq 'set' -and $changes.ContainsKey('sounds')) {
    Write-Host "families: still to do: AxKit.Core/Events/EventPresenter.cs, in Given(), the row of EventKind.$name must be '[$sounded]'$(if ($finalSounds.Count -eq 0) { ' (a kind with no sound has no row)' })."
}
Write-Host 'families: then run tools\families.ps1 -Check, and tools\families.ps1 and tools\sounds-page.ps1 to write the pages; EventKindTests holds the file and the code to each other.'
exit 0
