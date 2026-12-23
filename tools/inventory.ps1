<#
.SYNOPSIS
Prints one app's inventory counts and the table of its window's controls against the components (docs\axKit\inventory.md
rule 2 and question 47a), or every app's (-All); or checks that the page can be made (-Check).

.DESCRIPTION
The page is printed and kept nowhere (inventory.md rule 10). For an app (its name or its verb, axFile or file):

1. The counts of rule 2, each with the tool or the file that holds it: scripts, goals, checks, commands by mark and
   what the scripts reach (tools\coverage.ps1; with -Alone the scripts and goals from tests\scripts and
   docs\axKit\goal-counts.json), keys (docs\axKit\window-commands.json), tests (tests\Ax<App>.Tests: [Fact] and [Theory] attributes, a
   theory counted once), settings (the public members with get and set of the *Settings*.cs files of src\Ax<App>.Core)
   and documents (the files of docs\<app>).

2. Question 47a as a table read from the code. The controls the app's window is given by its window type (the panes of
   the type in docs\axKit\components.json, each with its component's class); then every control the app's own code makes
   (the files of src\Ax<App>): a Windows Forms control constructed, a class derived from one, a control put into the
   window with Controls.Add, found as tests\AxKit.Tests\ComponentsTests finds them, and the shared controls of
   src\AxKit.Forms (a class there that derives from a Windows Forms control) too. Each row says the control's class,
   how many places make it and the first of them, the component it is (components.json) or "no component", what the
   app adds (the class an app derives from it; the reason the "built by hand" list of components.json gives) and the
   places of the window the workflow graph knows (docs\axKit\workflow-graph.json). Then what the app replaces of its
   window type's members (tools\components.ps1 -Overrides, each member with its file and line and "calls base" or
   "replaces base"). The last line counts the controls: on a component, and not.

What it cannot see: a control made by a call to a helper (a method that returns a control), a control made in a
class of another project, a control a base class makes, a property the app sets on a control (so "what the app adds"
is the derived class and the overrides of the window type, and nothing finer), and the way of working an app needs
that no component gives (a row moved, a Markdown view): that is for a reader. The places of the graph are matched to
a pane by name (list, text, field, fields for a form) and the graph holds nine apps. Settings are counted by their
declaration, so a setting held in a list of its own is one. It reads with regular expressions, as components.ps1 does.

-Check prints no page. It makes the page of every app in memory, without coverage.ps1 (a build of the runner: the
counts that come from it are left out) and with one call of components.ps1 -Overrides base, and exits with 1 and a
line for each app whose page cannot be made. tools\pages.ps1 runs it. -Alone and -Repository are for the script's own
tests (InventoryScriptTests): another repository's files, and no other tool run. The script stays ASCII.

.EXAMPLE
  .\tools\inventory.ps1 -App axFile
  .\tools\inventory.ps1 -All

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\inventory.ps1 -App axFile
#>
[CmdletBinding()]
param([string]$App = '', [switch]$All, [switch]$Check, [string]$Repository = '', [switch]$Alone)

$ErrorActionPreference = 'Stop'
$tools = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = if ($Repository) { [IO.Path]::GetFullPath($Repository) } else { Split-Path -Parent $tools }
. (Join-Path $tools 'ordinal.ps1')

if (-not $Check -and -not $All -and -not $App) {
    Write-Host 'Give -App <app>, -All or -Check.'
    exit 2
}

function Read-Json([string]$Relative) {
    return [IO.File]::ReadAllText((Join-Path $root ($Relative -replace '/', '\')), [Text.Encoding]::UTF8) | ConvertFrom-Json
}

$components = Read-Json 'docs/axKit/components.json'
$commandsData = Read-Json 'docs/axKit/window-commands.json'
$goalsData = Read-Json 'docs/axKit/goal-counts.json'
$graph = Read-Json 'docs/axKit/workflow-graph.json'

# The controls of Windows Forms a window could be built of by hand (the list of ComponentsTests.BareControls).
$bare = 'Control|UserControl|ContainerControl|ScrollableControl|TextBox|RichTextBox|MaskedTextBox|ListBox|CheckedListBox|ListView|TreeView|ComboBox|CheckBox|RadioButton|Button|Label|LinkLabel|Panel|GroupBox|TableLayoutPanel|FlowLayoutPanel|SplitContainer|TabControl|NumericUpDown|DateTimePicker|MonthCalendar|TrackBar|ProgressBar|PictureBox|DataGridView|PropertyGrid|WebBrowser'
$bareSet = @{}
foreach ($name in $bare.Split('|')) { $bareSet[$name] = $true }

function Get-SourceFiles([string]$Folder) {
    $path = Join-Path $root $Folder
    if (-not (Test-Path -LiteralPath $path)) { return @() }
    return @(Sort-Ordinal @(Get-ChildItem -LiteralPath $path -Filter '*.cs' -Recurse -File | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }) { $_.FullName })
}

# The shared controls: each class of src\AxKit.Forms whose chain of bases reaches a Windows Forms control.
$sharedBase = @{}
foreach ($file in (Get-SourceFiles 'src\AxKit.Forms')) {
    foreach ($line in [IO.File]::ReadAllLines($file.FullName)) {
        $found = [regex]::Match($line, '^\s*(?:(?:public|internal|private|protected|sealed|abstract|partial|static)\s+)*class\s+(\w+)(?:<[^>]*>)?(?:\([^)]*\))?\s*:\s*([\w.]+)')
        if ($found.Success) { $sharedBase[$found.Groups[1].Value] = $found.Groups[2].Value.Split('.')[-1] }
    }
}
$sharedControls = @{}
foreach ($class in $sharedBase.Keys) {
    $step = $class
    for ($n = 0; $n -lt 10; $n++) {
        if (-not $sharedBase.ContainsKey($step)) { break }
        $step = $sharedBase[$step]
        if ($bareSet.ContainsKey($step)) { $sharedControls[$class] = $sharedBase[$class]; break }
    }
}
$controlNames = @(Sort-Ordinal (@($bareSet.Keys) + @($sharedControls.Keys)))
$any = ($controlNames | ForEach-Object { [regex]::Escape($_) }) -join '|'
$patternNew = '\bnew\s+(?:System\.Windows\.Forms\.)?(' + $any + ')\s*[({]'
$patternTyped = '\b(' + $any + ')\??\s+\w+\s*=\s*new\s*[({]'
$patternDerived = '\b(?:class|record)\s+(\w+)(?:\([^)]*\))?\s*:\s*(?:[\w.<>]+\s*,\s*)*(?:System\.Windows\.Forms\.)?(' + $any + ')\b'
$patternPlaced = '\bControls\.(?:Add|AddRange|Insert)\('

$componentOfClass = @{}
foreach ($one in $components.components) { $componentOfClass[$one.class] = $one }
$typeOf = @{}
foreach ($one in $components.'window types') { $typeOf[$one.id] = $one }

# What tools\components.ps1 -Overrides says of a window type, read once: each replaceable member and the apps that replace it.
$overridesCache = @{}
function Get-Overrides([string]$TypeId) {
    if ($overridesCache.ContainsKey($TypeId)) { return $overridesCache[$TypeId] }
    $page = @(& (Join-Path $tools 'components.ps1') -Overrides $TypeId)
    if ($LASTEXITCODE -ne 0) { throw "components.ps1 -Overrides $TypeId failed." }
    $members = New-Object System.Collections.Generic.List[object]
    $current = $null
    foreach ($line in $page) {
        $text = "$line"
        $head = [regex]::Match($text, '^## `(\w+)` \(([^,)]+)')
        if ($head.Success) {
            $current = [pscustomobject]@{ Name = $head.Groups[1].Value; Kind = $head.Groups[2].Value; Apps = New-Object System.Collections.Generic.List[object] }
            $members.Add($current)
            continue
        }
        $by = [regex]::Match($text, '^- (\w+): (.+?):(\d+)(?:, (calls base|replaces base))?$')
        if ($by.Success -and $current) {
            $current.Apps.Add([pscustomobject]@{ App = $by.Groups[1].Value; Where = $by.Groups[2].Value + ':' + $by.Groups[3].Value; Base = $by.Groups[4].Value })
        }
    }
    $overridesCache[$TypeId] = $members.ToArray()
    return $overridesCache[$TypeId]
}

# tools\coverage.ps1 once, for every app: the lines of each app's part.
$coverageCache = $null
function Get-Coverage {
    if ($null -ne $script:coverageCache) { return $script:coverageCache }
    $text = @(& (Join-Path $tools 'coverage.ps1'))
    if ($LASTEXITCODE -ne 0) { throw 'coverage.ps1 failed.' }
    $parts = @{}
    $name = ''
    foreach ($line in $text) {
        $heading = [regex]::Match("$line", '^## (\w+)$')
        if ($heading.Success) { $name = $heading.Groups[1].Value; $parts[$name] = New-Object System.Collections.Generic.List[string]; continue }
        if ($name -and "$line".Trim()) { $parts[$name].Add("$line".Trim()) }
    }
    $script:coverageCache = $parts
    return $parts
}

function Get-AppPage($Entry) {
    $appName = $Entry.app
    $folder = 'Ax' + $appName.Substring(2)
    $appFolder = 'src\' + $folder
    if (-not (Test-Path -LiteralPath (Join-Path $root $appFolder))) { throw "$appName has no folder $appFolder." }
    $page = New-Object System.Collections.Generic.List[string]
    $typeIds = @($Entry.type)
    $second = $Entry.PSObject.Properties['second type']
    if ($second -and $second.Value) { $typeIds += $second.Value }
    $typeIds = @($typeIds | Where-Object { $_ })
    foreach ($id in $typeIds) { if (-not $typeOf.ContainsKey($id)) { throw "$appName names the window type '$id', which components.json does not define." } }
    $typeText = if ($typeIds.Count -gt 0) { $typeIds -join ' and ' } else { 'a window of its own' }

    $page.Add("# The inventory of $appName")
    $page.Add('')
    $page.Add("Printed by ``tools/inventory.ps1 -App $appName``, kept nowhere (docs/axKit/inventory.md rule 10). Window type: $typeText.")
    $page.Add('Read with regular expressions from the sources and the data named on each line; it cannot see a control made by a')
    $page.Add('helper, a property an app sets on a control, or the way of working no component gives (that is for a reader).')

    # ---- the counts (rule 2) ----
    $page.Add('')
    $page.Add('## The counts (rule 2)')
    $page.Add('')
    $scriptFiles = @()
    $scriptFolder = Join-Path $root ('tests\scripts\' + $appName)
    if (Test-Path -LiteralPath $scriptFolder) { $scriptFiles = @(Get-ChildItem -LiteralPath $scriptFolder -Filter '*.txt' -File) }
    $goalCount = @($goalsData.goals | Where-Object { $_.script -like ('tests/scripts/' + $appName + '/*') }).Count
    if ($Alone) {
        $page.Add("- Scripts $($scriptFiles.Count) (files of tests/scripts/$appName), goals $goalCount (docs/axKit/goal-counts.json).")
        $page.Add('- Checks, what the scripts reach: not read (tools/coverage.ps1 is not run here).')
    }
    else {
        $parts = Get-Coverage
        if ($parts.ContainsKey($appName)) {
            foreach ($line in $parts[$appName]) { $page.Add("- $line (tools/coverage.ps1)") }
        }
        else { $page.Add('- Checks, what the scripts reach: tools/coverage.ps1 holds no part for this app.') }
    }
    $commandEntry = @($commandsData.apps | Where-Object { $_.app -eq $appName })
    $commands = if ($commandEntry.Count -gt 0) { @($commandEntry[0].commands) } else { @() }
    $marks = @('read', 'open', 'change', 'act' | ForEach-Object { $mark = $_; "$mark $(@($commands | Where-Object { $_.mark -eq $mark }).Count)" }) -join ', '
    $withKey = @($commands | Where-Object { $_.key })
    $distinct = @($withKey | ForEach-Object { $_.key } | Select-Object -Unique).Count
    if ($Alone) { $page.Add("- Commands $($commands.Count): $marks (docs/axKit/window-commands.json).") }
    $page.Add("- Keys: $($withKey.Count) commands with a key, $distinct distinct keys (docs/axKit/window-commands.json).")
    $testFolder = 'tests\' + $folder + '.Tests'
    $testFiles = @(Get-SourceFiles $testFolder)
    $testCount = 0
    $classCount = 0
    foreach ($file in $testFiles) {
        $text = [IO.File]::ReadAllText($file.FullName)
        $here = [regex]::Matches($text, '(?m)^\s*\[(?:Fact|Theory)\b').Count
        $testCount += $here
        if ($here -gt 0) { $classCount++ }
    }
    $page.Add("- Tests $testCount in $classCount classes ($testFolder, [Fact] and [Theory] attributes, a theory once).")
    $settings = 0
    $settingsFiles = @(Get-SourceFiles ($appFolder + '.Core') | Where-Object { $_.Name -like '*Settings*.cs' })
    foreach ($file in $settingsFiles) { $settings += [regex]::Matches([IO.File]::ReadAllText($file.FullName), '(?m)^\s*public\s[^()=\r\n]*\{\s*get;\s*(?:set|init);\s*\}').Count }
    $page.Add("- Settings $settings (public members with get and set of $($settingsFiles.Count) *Settings*.cs files of $appFolder.Core).")
    $docFolder = Join-Path $root ('docs\' + $appName)
    $docs = if (Test-Path -LiteralPath $docFolder) { @(Sort-Ordinal @(Get-ChildItem -LiteralPath $docFolder -File) { $_.Name } | ForEach-Object { $_.Name }) } else { @() }
    $page.Add("- Documents $($docs.Count) (docs/$appName): $(if ($docs.Count -gt 0) { $docs -join ', ' } else { 'none' }).")

    # ---- the controls (47a) ----
    $page.Add('')
    $page.Add('## The controls of the window against the components (question 47a)')
    $page.Add('')
    $places = @($graph.nodes | Where-Object { $_.app -eq $appName } | ForEach-Object { $_.place } | Select-Object -Unique)
    $placeNames = @($places | ForEach-Object { ($_ -split '\.', 2)[-1] })
    $placeText = if ($placeNames.Count -gt 0) { $placeNames -join ', ' } else { 'none (the graph holds no node of this app)' }
    $page.Add("Places the workflow graph knows: $placeText (docs/axKit/workflow-graph.json).")
    $page.Add('')
    $page.Add('Given by the window type (its panes, components.json):')
    $onComponent = 0
    $notOn = 0
    $usedPlaces = @{}
    $seenPane = @{}
    foreach ($id in $typeIds) {
        foreach ($pane in @($typeOf[$id].panes)) {
            if ($seenPane.ContainsKey($pane)) { continue }
            $seenPane[$pane] = $true
            $component = @($components.components | Where-Object { $_.id -eq $pane })
            $class = if ($component.Count -gt 0) { $component[0].class } else { $pane }
            $match = @($placeNames | Where-Object { $_ -eq $pane -or $_ -eq ($pane + 's') -or ($pane -eq 'form' -and $_ -eq 'fields') })
            foreach ($one in $match) { $usedPlaces[$one] = $true }
            $placeCell = if ($match.Count -gt 0) { $match -join ', ' } else { 'no place of that name' }
            $page.Add("- $pane = $class, on the component ($id); places: $placeCell.")
            $onComponent++
        }
    }
    if ($seenPane.Count -eq 0) { $page.Add('- none: the app has a window of its own, no type.') }
    $left = @($placeNames | Where-Object { -not $usedPlaces.ContainsKey($_) })
    if ($left.Count -gt 0) { $page.Add("- Places no pane is named for: $($left -join ', ').") }

    $page.Add('')
    $page.Add('Made by the app itself (the files of ' + $appFolder + '):')
    $found = @{}
    foreach ($file in (Get-SourceFiles $appFolder)) {
        $rel = 'src/' + $folder + $file.FullName.Substring((Join-Path $root $appFolder).Length).Replace('\', '/')
        $lines = [IO.File]::ReadAllLines($file.FullName)
        for ($i = 0; $i -lt $lines.Count; $i++) {
            $line = $lines[$i].Trim()
            if ($line.StartsWith('//')) { continue }
            $key = ''
            $adds = ''
            $m = [regex]::Match($line, $patternNew)
            if ($m.Success) { $key = $m.Groups[1].Value }
            else {
                $m = [regex]::Match($line, $patternTyped)
                if ($m.Success) { $key = $m.Groups[1].Value }
                else {
                    $m = [regex]::Match($line, $patternDerived)
                    if ($m.Success) { $key = $m.Groups[2].Value; $adds = 'derives ' + $m.Groups[1].Value }
                    elseif ([regex]::IsMatch($line, $patternPlaced)) { $key = 'Controls.Add'; $adds = 'puts controls into the window by hand' }
                }
            }
            if (-not $key) { continue }
            $row = if ($adds) { $key + "`t" + $adds } else { $key + "`t" }
            if (-not $found.ContainsKey($row)) { $found[$row] = New-Object System.Collections.Generic.List[object] }
            $found[$row].Add([pscustomobject]@{ Where = "$rel`:$($i + 1)"; Text = $line; File = $rel.Substring(4) })
        }
    }
    $handBy = @($components.'built by hand' | Where-Object { $_.file -like ($folder + '/*') })
    if ($found.Count -eq 0) { $page.Add('- none: every control of the window is the window type''s own.') }
    foreach ($row in (Sort-Ordinal @($found.Keys))) {
        $parts = $row.Split("`t")
        $class = $parts[0]
        $adds = $parts[1]
        $count = $found[$row].Count
        $first = $found[$row][0].Where
        if ($class -eq 'Controls.Add') { $componentCell = 'no component (the placing is the window type''s to do)'; $isComponent = $false }
        elseif ($componentOfClass.ContainsKey($class)) { $componentCell = 'component ' + $componentOfClass[$class].id; $isComponent = $true }
        elseif ($sharedControls.ContainsKey($class)) { $componentCell = "no component (a shared class of AxKit.Forms, derives $($sharedControls[$class]))"; $isComponent = $false }
        else { $componentCell = 'no component'; $isComponent = $false }
        $reasons = @()
        foreach ($one in $found[$row]) {
            foreach ($hand in $handBy) { if ($hand.file -eq $one.File -and $hand.line -eq $one.Text) { $reasons += $hand.why } }
        }
        $addText = if ($adds) { $adds } else { 'nothing of its own seen' }
        if ($reasons.Count -gt 0) { $addText += '; in the built-by-hand list: ' + ((($reasons | Select-Object -Unique) -join ' ').TrimEnd('.')) }
        $page.Add("- $class x$count (first $first): $componentCell; the app adds: $addText.")
        if ($isComponent) { $onComponent += $count } else { $notOn += $count }
    }

    # ---- what the app replaces of its window type ----
    $page.Add('')
    $page.Add('## What the app adds to its window type (tools/components.ps1 -Overrides)')
    $page.Add('')
    $overrideTypes = @('base') + $typeIds
    foreach ($id in $overrideTypes) {
        if ($Alone) { $page.Add("- ${id}: not read (components.ps1 is not run here)."); continue }
        $members = @(Get-Overrides $id)
        $mine = @($members | Where-Object { @($_.Apps | Where-Object { $_.App -eq $appName }).Count -gt 0 })
        $page.Add("- ${id}: $($mine.Count) of $($members.Count) replaceable members replaced.")
        foreach ($member in $mine) {
            $by = @($member.Apps | Where-Object { $_.App -eq $appName })
            foreach ($one in $by) {
                $base = if ($one.Base) { ', ' + $one.Base } else { '' }
                $page.Add("  - $($member.Name) ($($member.Kind)): $($one.Where)$base")
            }
        }
    }

    $total = $onComponent + $notOn
    $page.Add('')
    $page.Add("47a, $appName`: $total controls, $onComponent on a component, $notOn not.")
    return [pscustomobject]@{ Lines = $page; Controls = $total; On = $onComponent; Not = $notOn }
}

function Find-Entries([string]$Asked) {
    $name = $Asked.ToLowerInvariant()
    if ($name.StartsWith('ax')) { $name = $name.Substring(2) }
    return @($components.apps | Where-Object { $_.app.Substring(2).ToLowerInvariant() -eq $name })
}

if ($Check) {
    $problems = New-Object System.Collections.Generic.List[string]
    $controls = 0
    $on = 0
    $script:coverageCache = @{}
    foreach ($entry in $components.apps) {
        try {
            $result = Get-AppPage $entry
            $controls += $result.Controls
            $on += $result.On
        }
        catch { $problems.Add("$($entry.app): $($_.Exception.Message)") }
    }
    if (-not $Alone) {
        try { $null = Get-Overrides 'base' }
        catch { $problems.Add("components.ps1 -Overrides base cannot be read: $($_.Exception.Message)") }
    }
    if ($problems.Count -gt 0) {
        $problems | ForEach-Object { Write-Host "inventory: $_" }
        Write-Host "The inventory page cannot be made for $($problems.Count) app(s): the lines above to correct."
        exit 1
    }
    Write-Host "inventory: the page is made for $($components.apps.Count) apps, $controls controls, $on on a component."
    exit 0
}

if ($All) {
    $sumControls = 0
    $sumOn = 0
    foreach ($entry in $components.apps) {
        $result = Get-AppPage $entry
        Write-Output $result.Lines
        Write-Output ''
        $sumControls += $result.Controls
        $sumOn += $result.On
    }
    Write-Output "47a, every app: $sumControls controls, $sumOn on a component, $($sumControls - $sumOn) not."
    exit 0
}

$entries = Find-Entries $App
if ($entries.Count -eq 0) {
    Write-Host "No app '$App'. The apps: $(@($components.apps | ForEach-Object { $_.app }) -join ', ')."
    exit 1
}
$one = Get-AppPage $entries[0]
Write-Output $one.Lines
exit 0
