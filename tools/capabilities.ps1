<#
.SYNOPSIS
Writes docs\axKit\capabilities.md and the pages of docs\axKit\capabilities, every capability of axKit sorted under the
seven permissions of a window, with the askers who may ask each, from docs\axKit\capabilities.json and the command
inventory; or checks that they are current (-Check).

.DESCRIPTION
A proposal, built into no window (docs\axKit\SPEC.md AX-11.16 to AX-11.29, docs\axKit\plan.md, the framework's layer
a; the maintainer, 2026-12-23: every permission and capability in one data structure that a critic can read whole).
docs\axKit\capabilities.json holds what stands before every row (Ask, the door; the closed list of askers with the
exceptions of the proved ones; the class never; the rules of the security record under the tools' door, each kept,
replaced in part or replaced; and the rule for a command with no row), the decisions with who made each, the seven
permissions with their boxes and scopes, the seven roles, the four confirmations, the grave class, the named
exclusions of the boxes, the closed list of what a capability reaches and of what asks, the rules that sort a command
(first match wins), the exceptions sorted by hand, what is undecided with its question, and three kinds listed by
hand: the tools of axKit Tools, the kinds of step of a workflow, and the settings. This script applies the rules to
every row of docs\axKit\window-commands.json, the command inventory the window runs write, and writes the main page: a
head, what stands before every row, the decisions, the permissions, roles and confirmations, the counts by
permission, by never, by confirmation, by asker and by app, the tools, the kinds of step and the settings (with the
closed list of each app that Read reads), the undecided with their questions, and the rules in order with their
reasons. The commands themselves are too many for one page: under docs\axKit\capabilities stands one page an app (for
each permission what it lets a program do there, then what no program does, one line a command) and every-app.md, the
commands every app has alike, which stand once. Every line of a command says which askers may ask it, under which
permission or confirmation, worked out from its sorting, its app (a protected app, an item window) and the askers'
exceptions; a line no asker but his hands reaches says so. A page of that folder that no app of the inventory has any
more is removed by a write and named by -Check. Headings and short lines, no tables; the words first and the ids
last.

A rule's condition is plain data (the file's member "conditions" says each field): lists of whole words compared with
their capitals, over what the inventory holds on a row. The order of sorting: a row an undecided entry names is not
sorted; then an exception; then the first rule that fits. A key with no menu item whose label a menu row of its app
has takes that row's sorting. A row that is sorted while a question still covers it (the question names its rule, or
a kind of asking the row has) carries the question's id on its line.

Before anything is written the file is held to the inventory and to the security record, and every fault is named,
one line each, exit code 1: a permission, a never, a confirmation, a reach, a kind of asking or a word of a condition
outside its closed list; a sorting with both a permission and a never, or neither; a box, a role or a scope that does
not add up; an asker's exception for an asker that is not proved; a name in a rule, an exception or an undecided entry
that no row of the inventory has; a row no rule sorts; a row two exceptions name; a rule that sorts no row; a kind of
asking no rule asks by; a confirmation nothing meets; a setting whose change disagrees with the rule that names it, or
a setting of trust a program could change; a rule of the security record under the tools' door that the file does not
name, or one it drops or replaces without the maintainer's word; and a name that a rule or an exception sorts into
Read, Edit here or Move my focus without the file's kept list holding it for that app (so a new command, and a name a
second app gains, fail until somebody has looked at them). tests\AxKit.Tests\CapabilitiesTests holds the same, the
file to the code (the settings classes, the engine's kinds of step, the tools) and the pages to its own sorting.

-Check writes nothing and exits with 1 when a page on disk is not what the files give; then run the script without
-Check and commit the pages. tools\pages.ps1 runs it with the other pages. -Rows writes nothing either: it prints
every row of the inventory with its sorting, one a line, tab between the fields (app, name, permission, never or the
undecided entry, reach, asks, what sorted it, the second permission it needs, the open questions that cover it, the
confirmation), for reading the sorting with another tool. -Kept prints the member "kept" as the file should hold it
now (a list for each rule and each exception that gives Read, Edit here or Move my focus), for pasting into the file
after a look at each new name. The script stays ASCII.

.EXAMPLE
  .\tools\capabilities.ps1          write the page
  .\tools\capabilities.ps1 -Check   say whether it is current
  .\tools\capabilities.ps1 -Rows    every row with its sorting, one a line
  .\tools\capabilities.ps1 -Kept    the kept lists as the file should hold them

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\capabilities.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check, [switch]$Rows, [switch]$Kept)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')
$sourcePath = Join-Path $root 'docs\axKit\capabilities.json'
$inventoryPath = Join-Path $root 'docs\axKit\window-commands.json'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json
$inventory = [IO.File]::ReadAllText($inventoryPath, [Text.Encoding]::UTF8) | ConvertFrom-Json

$problems = New-Object System.Collections.Generic.List[string]

# A set of whole words, compared with their capitals.
function New-WordSet($words) {
    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    foreach ($word in @($words)) { [void]$set.Add([string]$word) }
    return , $set
}

# A table by whole words, compared with their capitals: a hashtable of PowerShell's own would take two names that
# differ in a capital for one.
function New-Map { return , (New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)) }

function Get-Member-Or($object, [string]$name, $otherwise) {
    if ($null -eq $object) { return $otherwise }
    $property = $object.PSObject.Properties[$name]
    if ($null -eq $property -or $null -eq $property.Value) { return $otherwise }
    return $property.Value
}

# The seven permissions: the door, Ask, sorts no command; a sorting gives one of the six others.
$scopeWords = @("axKit's default", 'this app', 'this session')
$permissionIds = @($data.permissions | ForEach-Object { [string]$_.id })
$doors = @($data.permissions | Where-Object { (Get-Member-Or $_ 'door' $false) -eq $true })
$doorId = if ($doors.Count -eq 1) { [string]$doors[0].id } else { '' }
$sortingIds = @($permissionIds | Where-Object { $_ -cne $doorId })
$sortingSet = New-WordSet $sortingIds
$permissionById = New-Map
foreach ($permission in @($data.permissions)) { $permissionById[[string]$permission.id] = $permission }
$reachSet = New-WordSet @($data.reach | ForEach-Object { $_.id })
$askSet = New-WordSet @($data.asking | ForEach-Object { $_.id })
$decisionSet = New-WordSet @($data.decisions | ForEach-Object { $_.id })
$decisionBy = New-Map
foreach ($decision in @($data.decisions)) { $decisionBy[[string]$decision.id] = [string](Get-Member-Or $decision 'by' '') }
$never = Get-Member-Or $data 'never' $null
$neverSet = New-WordSet @(Get-Member-Or $never 'entries' @() | ForEach-Object { $_.id })
$confirmationSet = New-WordSet @(Get-Member-Or $data 'confirmations' @() | ForEach-Object { $_.id })
$settingById = New-Map
foreach ($setting in @($data.settings)) { $settingById[[string]$setting.id] = $setting }
$protectedSet = New-WordSet @($data.apps | Where-Object { (Get-Member-Or $_ 'protected' $false) -eq $true } | ForEach-Object { $_.app })
$itemSet = New-WordSet @($data.apps | Where-Object { (Get-Member-Or $_ 'itemWindow' $false) -eq $true } | ForEach-Object { $_.app })
$askerById = New-Map
foreach ($asker in @(Get-Member-Or $data.askers 'list' @())) { $askerById[[string]$asker.id] = $asker }
$exceptionRows = @(Get-Member-Or $data.askerExceptions 'rows' @())

# Every row of the inventory, a missing field read as "none"; the name is the menus, a comma and the label.
$rowList = New-Object System.Collections.Generic.List[object]
$menuLabels = New-Map
$appNames = New-Object System.Collections.Generic.List[string]
foreach ($entry in @($inventory.apps)) {
    $app = [string]$entry.app
    $appNames.Add($app)
    $menuLabels[$app] = New-Map
    foreach ($row in @($entry.commands)) {
        $menu = [string]$row.menu
        $label = [string]$row.label
        $parts = @($menu -split ', ')
        $record = [pscustomobject]@{
            App = $app; Menu = $menu; Label = $label
            Name = $(if ($menu) { "$menu, $label" } else { $label })
            MenuTop = $parts[0]
            MenuEnds = $(($parts[$parts.Count - 1] -split ' ')[-1])
            Mark = [string]$row.mark
            Withheld = [string](Get-Member-Or $row 'withheld' 'none')
            Text = [string](Get-Member-Or $row 'text' 'none')
            KeyKind = [string](Get-Member-Or $row 'keyKind' 'none')
            Moves = $(if ((Get-Member-Or $row 'moves' $false) -eq $true) { 'true' } else { 'none' })
            KeyOnly = [bool]$row.keyOnly
            Sorted = $null
        }
        if ($record.Withheld -eq '') { $record.Withheld = 'none' }
        if ($record.Text -eq '') { $record.Text = 'none' }
        if ($record.KeyKind -eq '') { $record.KeyKind = 'none' }
        if (-not $record.KeyOnly -and -not $menuLabels[$app].ContainsKey($label)) { $menuLabels[$app][$label] = $record }
        $rowList.Add($record)
    }
}
$appCount = $appNames.Count

# The fields a rule's when may ask about, each with the row's value for it, and every word the inventory has for it.
$fields = [ordered]@{
    app = 'App'; menu = 'Menu'; menuTop = 'MenuTop'; menuEnds = 'MenuEnds'; label = 'Label'; name = 'Name'
    mark = 'Mark'; withheld = 'Withheld'; text = 'Text'; keyKind = 'KeyKind'; moves = 'Moves'
}
$wordsOfField = New-Map
foreach ($field in $fields.Keys) {
    $member = $fields[$field]
    $wordsOfField[$field] = New-WordSet @($rowList | ForEach-Object { $_.$member })
}

# A sorting held to the closed lists: a permission or a never, its confirmation, its reach, its kinds of asking and
# what else it may hold. $needsSorting is false for an entry that takes the permission of what it names.
function Test-Sorting($entry, [string]$where, [bool]$needsSorting) {
    $permission = Get-Member-Or $entry 'permission' $null
    $neverId = Get-Member-Or $entry 'never' $null
    if ($null -ne $permission -and $null -ne $neverId) { $problems.Add("$where has a permission and a never: one of the two.") }
    elseif ($null -eq $permission -and $null -eq $neverId) {
        if ($needsSorting) { $problems.Add("$where has neither a permission nor a never.") }
    } elseif ($null -ne $permission -and -not $sortingSet.Contains([string]$permission)) {
        $problems.Add("$where has the permission $permission, which is none of the six that sort a command.")
    } elseif ($null -ne $neverId -and -not $neverSet.Contains([string]$neverId)) {
        $problems.Add("$where has the never $neverId, which is no entry of the class never.")
    }
    $confirmation = Get-Member-Or $entry 'confirmation' $null
    if ($null -ne $confirmation) {
        if (-not $confirmationSet.Contains([string]$confirmation)) { $problems.Add("$where meets $confirmation, which is none of the four confirmations.") }
        if ($null -eq $permission) { $problems.Add("$where meets a confirmation and gives no permission: a never needs none.") }
    }
    foreach ($one in @(Get-Member-Or $entry 'reach' @())) {
        if (-not $reachSet.Contains([string]$one)) { $problems.Add("$where has the reach $one, which is not of the closed list.") }
    }
    foreach ($one in @(Get-Member-Or $entry 'asks' @())) {
        if (-not $askSet.Contains([string]$one)) { $problems.Add("$where asks by $one, which is not of the closed list.") }
    }
    foreach ($one in @(Get-Member-Or $entry 'from' @())) {
        if (-not $decisionSet.Contains([string]$one)) { $problems.Add("$where follows $one, which is no decision of the file.") }
    }
    foreach ($one in @(Get-Member-Or $entry 'also' @())) {
        if (-not $sortingSet.Contains([string]$one) -or [string]$one -ceq [string]$permission) { $problems.Add("$where needs $one as well, which is none of the five other permissions that sort a command.") }
    }
    # The higher: a list, each a permission, a confirmation or a never, with the words that say when.
    # Read straight from the member: a function's return would unroll a list of one.
    $higherMember = $entry.PSObject.Properties['higher']
    if ($null -ne $higherMember -and -not ($higherMember.Value -is [System.Array])) { $problems.Add("$where has higher as one entry: it is a list.") }
    foreach ($one in @(Get-Member-Or $entry 'higher' @())) {
        $kinds = @(@('permission', 'confirmation', 'never') | Where-Object { $null -ne (Get-Member-Or $one $_ $null) })
        $valid = $kinds.Count -eq 1 -and (Get-Member-Or $one 'when' $null)
        if ($valid) {
            $value = [string](Get-Member-Or $one $kinds[0] '')
            $valid = switch ($kinds[0]) { 'permission' { $sortingSet.Contains($value) } 'confirmation' { $confirmationSet.Contains($value) } default { $neverSet.Contains($value) } }
        }
        if (-not $valid) { $problems.Add("$where has a higher that is not one permission, one confirmation or one never of the closed lists, or does not say when.") }
    }
    # The settings its rows change: each one's change is the entry's permission, or its never the entry's never.
    foreach ($one in @(Get-Member-Or $entry 'settings' @())) {
        if (-not $settingById.ContainsKey([string]$one)) { $problems.Add("$where names the setting $one, which the member settings does not have."); continue }
        $setting = $settingById[[string]$one]
        $settingSays = if (Get-Member-Or $setting 'never' $null) { "never $($setting.never)" } else { [string](Get-Member-Or $setting 'change' '') }
        $entrySays = if ($null -ne $neverId) { "never $neverId" } else { [string]$permission }
        if ($settingSays -cne $entrySays) { $problems.Add("$where gives $entrySays and names the setting $one, which says $($settingSays): one of the two is wrong.") }
    }
    if (-not (Get-Member-Or $entry 'reason' $null)) { $problems.Add("$where has no reason.") }
}

# The rules, each when read into sets once. Every word of every field is one the inventory has, but in a rule that
# waits for the inventory.
$rules = New-Object System.Collections.Generic.List[object]
$sorterIds = New-WordSet @()
# A rule or an exception that gives one of these, the permissions that act with no question once on, keeps the names
# it sorts, app by app (the member kept).
$keptPermissions = @('Read', 'Edit here', 'Move my focus')
foreach ($rule in @($data.rules)) {
    $sets = @{}
    $sameLabel = $false
    $waits = [bool](Get-Member-Or $rule 'waits' $null)
    if (-not $sorterIds.Add([string]$rule.id)) { $problems.Add("The id $($rule.id) stands twice.") }
    foreach ($property in $rule.when.PSObject.Properties) {
        if ($property.Name -ceq 'labelOfAMenuRow') { $sameLabel = $true; continue }
        if (-not $fields.Contains($property.Name)) { $problems.Add("$($rule.id) asks about $($property.Name), which is no field of a row."); continue }
        $sets[$property.Name] = New-WordSet $property.Value
        if ($waits) { continue }
        foreach ($word in @($property.Value)) {
            if (-not $wordsOfField[$property.Name].Contains([string]$word)) { $problems.Add("$($rule.id) names '$word', which no row of the inventory has as its $($property.Name).") }
        }
    }
    $asRow = [bool](Get-Member-Or $rule 'as' $null)
    if (-not $asRow) { Test-Sorting $rule $rule.id $true }
    $low = (-not $asRow -and $keptPermissions -ccontains [string](Get-Member-Or $rule 'permission' ''))
    $rules.Add([pscustomobject]@{ Rule = $rule; Sets = $sets; SameLabel = $sameLabel; AsRow = $asRow; Waits = $waits; KeepsNames = $low; Count = 0 })
}

# An entry sorted by hand, or an undecided one: the rows it names, by name and, where it says so, by app.
function Get-Named($entry, [string]$where) {
    $found = New-Object System.Collections.Generic.List[object]
    $apps = @(Get-Member-Or $entry 'apps' @())
    foreach ($name in @($entry.names)) {
        $ofName = @($rowList | Where-Object { $_.Name -ceq [string]$name -and ($apps.Count -eq 0 -or $apps -ccontains $_.App) })
        if ($ofName.Count -eq 0) { $problems.Add("$where names '$name', which no row of the inventory has$(if ($apps.Count -gt 0) { ' in ' + ($apps -join ', ') }).") }
        foreach ($app in $apps) {
            if (@($ofName | Where-Object { $_.App -ceq $app }).Count -eq 0 -and $ofName.Count -gt 0) { $problems.Add("$where names '$name' in $app, which has no such row.") }
        }
        foreach ($row in $ofName) { $found.Add($row) }
    }
    return , $found
}

# The higher in words: each where its words hold, and where it cannot be told, the higher.
function Format-Higher($entry) {
    $higher = @(Get-Member-Or $entry 'higher' @())
    if ($higher.Count -eq 0) { return '' }
    $each = @(foreach ($one in $higher) {
        $what = if (Get-Member-Or $one 'permission' $null) { [string]$one.permission } elseif (Get-Member-Or $one 'confirmation' $null) { "the confirmation $($one.confirmation)" } else { "no program, $($one.never)" }
        "$what where $($one.when)"
    })
    return "In place of its own: $($each -join '; '); where it cannot be told, the higher"
}

function New-Sorted($entry, [string]$by, $ids) {
    return [pscustomobject]@{
        Undecided = $null; Permission = [string](Get-Member-Or $entry 'permission' ''); Never = [string](Get-Member-Or $entry 'never' '')
        Confirmation = [string](Get-Member-Or $entry 'confirmation' '')
        Reach = @(Get-Member-Or $entry 'reach' @()); Asks = @(Get-Member-Or $entry 'asks' @()); Also = @(Get-Member-Or $entry 'also' @())
        Higher = (Format-Higher $entry)
        AlertSays = [string](Get-Member-Or $entry 'alertSays' ''); By = $by; Ids = @($ids); Open = @()
    }
}

foreach ($question in @($data.undecided)) {
    if (-not $question.question) { $problems.Add("$($question.id) has no question.") }
    foreach ($group in @(Get-Member-Or $question 'commands' @())) {
        foreach ($row in (Get-Named $group $question.id)) {
            if ($null -ne $row.Sorted) { $problems.Add("$($row.App), $($row.Name) stands under undecided twice.") ; continue }
            $row.Sorted = [pscustomobject]@{ Undecided = [string]$question.id; Permission = ''; Never = ''; Confirmation = ''; Reach = @(); Asks = @(); Also = @(); Higher = ''; AlertSays = ''; By = [string]$question.id; Ids = @(); Open = @() }
        }
    }
}

foreach ($exception in @($data.exceptions)) {
    $where = [string](Get-Member-Or $exception 'id' '')
    if ($where -cnotmatch '^X-[0-9]+$') { $problems.Add("An exception has the id '$where', which is not X and a number."); $where = 'An exception' }
    elseif (-not $sorterIds.Add($where)) { $problems.Add("The id $where stands twice.") }
    Test-Sorting $exception $where $true
    foreach ($row in (Get-Named $exception $where)) {
        if ($null -ne $row.Sorted) { $problems.Add("$($row.App), $($row.Name) is sorted by $where and stands under $($row.Sorted.By) as well.") ; continue }
        $row.Sorted = New-Sorted $exception $where @($where)
    }
}

# The first rule a row fits.
function Find-Rule($row) {
    foreach ($compiled in $rules) {
        $fits = $true
        foreach ($field in $compiled.Sets.Keys) {
            if (-not $compiled.Sets[$field].Contains([string]$row.($fields[$field]))) { $fits = $false; break }
        }
        if ($fits -and $compiled.SameLabel -and -not ($row.KeyOnly -and $menuLabels[$row.App].ContainsKey($row.Label))) { $fits = $false }
        if ($fits) { return $compiled }
    }
    return $null
}

function Set-Sorted($row) {
    if ($null -ne $row.Sorted) { return }
    $compiled = Find-Rule $row
    if ($null -eq $compiled) { return }
    $compiled.Count++
    if ($compiled.AsRow) {
        $other = $menuLabels[$row.App][$row.Label]
        Set-Sorted $other
        if ($null -ne $other.Sorted) {
            $copy = $other.Sorted.PSObject.Copy()
            $copy.By = "$($compiled.Rule.id), as $($other.Sorted.By)"
            $copy.Ids = @([string]$compiled.Rule.id) + @($other.Sorted.Ids)
            $row.Sorted = $copy
        }
        return
    }
    $row.Sorted = New-Sorted $compiled.Rule ([string]$compiled.Rule.id) @([string]$compiled.Rule.id)
}

foreach ($row in $rowList) { Set-Sorted $row }
foreach ($row in $rowList) {
    if ($null -eq $row.Sorted) { $problems.Add("No rule sorts $($row.App), $($row.Name) (mark $($row.Mark), withheld $($row.Withheld), text $($row.Text), key kind $($row.KeyKind)): name it in a rule, an exception or an undecided entry of docs/axKit/capabilities.json.") }
}
foreach ($compiled in $rules) {
    if ($compiled.Count -eq 0 -and -not $compiled.Waits) { $problems.Add("$($compiled.Rule.id) sorts no row: a rule before it takes every row it names, or the inventory has none.") }
}
foreach ($kind in @($data.asking)) {
    if (@($data.rules | Where-Object { @(Get-Member-Or $_ 'asks' @()) -ccontains $kind.id }).Count -eq 0) { $problems.Add("No rule asks each time by $($kind.id).") }
}
foreach ($tool in @($data.tools)) { Test-Sorting $tool "The tool $($tool.tool)" (-not (Get-Member-Or $tool 'permissionFrom' $null)) }
foreach ($step in @($data.steps)) {
    Test-Sorting $step "The step $($step.step)" (-not (Get-Member-Or $step 'permissionFrom' $null))
    if ($null -eq $step.PSObject.Properties['stated']) { $problems.Add("The step $($step.step) does not say whether its effect can be stated from the file.") }
    elseif ($step.stated -and (Get-Member-Or $step 'statedWhen' $null)) { $problems.Add("The step $($step.step) is stated from the file and says when as well: one of the two.") }
}

# What a question that is still open covers beside the rows it names: the rows of a rule or an exception, the rows
# that ask each time by a kind, a tool, a kind of step, a setting. Each of those carries the question's id.
$toolNames = New-WordSet @($data.tools | ForEach-Object { $_.tool })
$stepNames = New-WordSet @($data.steps | ForEach-Object { $_.step })
$openOfTool = New-Map
$openOfStep = New-Map
$openOfSetting = New-Map
$undecidedIds = New-WordSet @()
foreach ($question in @($data.undecided)) {
    $id = [string]$question.id
    if (-not $undecidedIds.Add($id)) { $problems.Add("The id $id stands twice.") }
    $covers = 0
    foreach ($member in 'commands', 'rules', 'asks', 'tools', 'steps', 'settings') { $covers += @(Get-Member-Or $question $member @()).Count }
    if ($covers -eq 0) { $problems.Add("$id covers nothing: a question names the commands, the rules, the kinds of asking, the tools, the kinds of step or the settings it is about.") }
    foreach ($one in @(Get-Member-Or $question 'rules' @())) {
        if (-not $sorterIds.Contains([string]$one)) { $problems.Add("$id names $one, which is no rule and no exception.") }
    }
    foreach ($one in @(Get-Member-Or $question 'asks' @())) {
        if (-not $askSet.Contains([string]$one)) { $problems.Add("$id names the kind of asking $one, which is not of the closed list.") }
    }
    foreach ($one in @(Get-Member-Or $question 'tools' @())) {
        if (-not $toolNames.Contains([string]$one)) { $problems.Add("$id names the tool $one, which the member tools does not have.") } else { $openOfTool[[string]$one] = $id }
    }
    foreach ($one in @(Get-Member-Or $question 'steps' @())) {
        if (-not $stepNames.Contains([string]$one)) { $problems.Add("$id names the kind of step $one, which the member steps does not have.") } else { $openOfStep[[string]$one] = $id }
    }
    foreach ($one in @(Get-Member-Or $question 'settings' @())) {
        if (-not $settingById.ContainsKey([string]$one)) { $problems.Add("$id names the setting $one, which the member settings does not have.") }
        elseif ($openOfSetting.ContainsKey([string]$one)) { $problems.Add("The setting $one stands under two questions.") }
        else { $openOfSetting[[string]$one] = $id }
    }
}
foreach ($row in $rowList) {
    if ($null -eq $row.Sorted -or $row.Sorted.Undecided) { continue }
    $open = New-Object System.Collections.Generic.List[string]
    foreach ($question in @($data.undecided)) {
        $ofRules = @(Get-Member-Or $question 'rules' @())
        $ofAsks = @(Get-Member-Or $question 'asks' @())
        $hit = @($row.Sorted.Ids | Where-Object { $ofRules -ccontains $_ }).Count -gt 0 -or @($row.Sorted.Asks | Where-Object { $ofAsks -ccontains $_ }).Count -gt 0
        if ($hit) { $open.Add([string]$question.id) }
    }
    $row.Sorted.Open = @($open)
}

# The settings: each changed under a permission, or kept from every program by a never; a setting of trust is never
# a program's; a confirmation only beside a permission.
$ownerSet = New-WordSet (@($appNames) + @('every app', 'the bundle'))
foreach ($setting in @($data.settings)) {
    $change = Get-Member-Or $setting 'change' $null
    $neverId = Get-Member-Or $setting 'never' $null
    if (($null -eq $change) -eq ($null -eq $neverId)) { $problems.Add("The setting $($setting.id) has both a permission to change it and a never, or neither.") }
    elseif ($null -ne $change -and -not $sortingSet.Contains([string]$change)) { $problems.Add("The setting $($setting.id) is changed under $change, which is none of the six permissions that sort.") }
    elseif ($null -ne $neverId -and -not $neverSet.Contains([string]$neverId)) { $problems.Add("The setting $($setting.id) names the never $neverId, which is no entry of the class never.") }
    if ((Get-Member-Or $setting 'trust' $null) -and $null -eq $neverId) { $problems.Add("The setting $($setting.id) has the mark trust and a program could change it: a setting of trust is never a program's.") }
    $confirmation = Get-Member-Or $setting 'confirmation' $null
    if ($null -ne $confirmation -and (-not $confirmationSet.Contains([string]$confirmation) -or $null -eq $change)) { $problems.Add("The setting $($setting.id) meets $confirmation, which is no confirmation, or it is no program's to change.") }
    $read = [string](Get-Member-Or $setting 'read' '')
    if ($read -cne 'Read' -and $read -cne 'not read' -and $read -cne 'undecided') { $problems.Add("The setting $($setting.id) is neither Read, not read nor undecided.") }
    if (($read -ceq 'not read') -ne [bool](Get-Member-Or $setting 'holds' $null)) { $problems.Add("The setting $($setting.id): a setting that is not read says what it holds, and only such a one.") }
    if (($read -ceq 'undecided') -ne $openOfSetting.ContainsKey([string]$setting.id)) { $problems.Add("The setting $($setting.id): a setting whose reading is undecided stands under a question of the member undecided, and only such a one.") }
    foreach ($owner in @([string]$setting.of -split ', ')) {
        if (-not $ownerSet.Contains($owner)) { $problems.Add("The setting $($setting.id) is of $owner, which is no app of the inventory, nor every app, nor the bundle.") }
    }
}

# The seven permissions: one door, which is first; each with its heard name, its sentence and its scopes; each box
# ends kinds of asking, is placed at a role and has that role's scopes.
$boxById = New-Map
if ($doors.Count -ne 1 -or $permissionIds[0] -cne $doorId) { $problems.Add('The permissions have one door, Ask, and it stands first.') }
foreach ($permission in @($data.permissions)) {
    if (-not (Get-Member-Or $permission 'heard' $null) -or -not (Get-Member-Or $permission 'sentence' $null)) { $problems.Add("The permission $($permission.id) does not say what he hears or its sentence.") }
    $scopes = @(Get-Member-Or $permission 'scopes' @())
    if ($scopes.Count -eq 0 -or @($scopes | Where-Object { $scopeWords -cnotcontains $_ }).Count -gt 0) { $problems.Add("The permission $($permission.id) has scopes that are not of: $($scopeWords -join ', ').") }
    foreach ($box in @(Get-Member-Or $permission 'boxes' @())) {
        if ($boxById.ContainsKey([string]$box.id)) { $problems.Add("The box $($box.id) stands twice."); continue }
        $boxById[[string]$box.id] = [pscustomobject]@{ Box = $box; Permission = $permission }
        foreach ($one in @(Get-Member-Or $box 'ends' @())) {
            if (-not $askSet.Contains([string]$one)) { $problems.Add("The box $($box.id) ends the asking by $one, which is not of the closed list.") }
        }
        foreach ($one in @(Get-Member-Or $box 'scopes' @())) {
            if ($scopes -cnotcontains $one) { $problems.Add("The box $($box.id) is given $one, where its permission is not.") }
        }
    }
}
# The roles: each adds permissions and boxes, each of them added once, the first role the door; a role's scopes are
# where everything it holds may be set.
$added = New-WordSet @()
$held = $null
$roleIds = New-WordSet @()
foreach ($role in @(Get-Member-Or $data 'roles' @())) {
    if (-not $roleIds.Add([string]$role.id)) { $problems.Add("The role $($role.id) stands twice.") }
    foreach ($one in @(Get-Member-Or $role 'adds' @())) {
        if (-not $permissionById.ContainsKey([string]$one) -and -not $boxById.ContainsKey([string]$one)) { $problems.Add("The role $($role.id) adds $one, which is no permission and no box."); continue }
        if (-not $added.Add([string]$one)) { $problems.Add("$one is added by two roles.") }
        $ofOne = if ($permissionById.ContainsKey([string]$one)) { @($permissionById[[string]$one].scopes) } else { @($boxById[[string]$one].Box.scopes) }
        $held = if ($null -eq $held) { @($ofOne) } else { @($held | Where-Object { $ofOne -ccontains $_ }) }
    }
    $roleScopes = @(Get-Member-Or $role 'scopes' @())
    if ($null -eq $held -or (@($roleScopes) -join "`t") -cne (@($scopeWords | Where-Object { $held -ccontains $_ }) -join "`t")) { $problems.Add("The role $($role.id) is given in $($roleScopes -join ', '), not where everything it holds may be set.") }
}
foreach ($id in @($permissionIds) + @($boxById.Keys)) {
    if (-not $added.Contains([string]$id)) { $problems.Add("No role adds $id.") }
}
$firstRole = @(Get-Member-Or $data 'roles' @())
if ($firstRole.Count -eq 0 -or @($firstRole[0].adds) -cnotcontains $doorId) { $problems.Add('The first role adds the door, Ask.') }
foreach ($entry in $boxById.Values) {
    $role = @(Get-Member-Or $data 'roles' @() | Where-Object { $_.id -ceq [string]$entry.Box.role })
    if ($role.Count -ne 1) { $problems.Add("The box $($entry.Box.id) is placed at $($entry.Box.role), which is no role."); continue }
    if (@($role[0].adds) -cnotcontains [string]$entry.Box.id) { $problems.Add("The box $($entry.Box.id) is placed at $($entry.Box.role), which does not add it.") }
    if ((@($entry.Box.scopes) -join "`t") -cne (@($role[0].scopes) -join "`t")) { $problems.Add("The box $($entry.Box.id) is given in $(@($entry.Box.scopes) -join ', '), not in the scopes of its role.") }
}

# The four confirmations: each met by a rule, a higher, a setting or an asker's exception.
foreach ($one in @(Get-Member-Or $data 'confirmations' @())) {
    $id = [string]$one.id
    $met = @(@($data.rules) + @($data.exceptions) + @($data.tools) + @($data.steps) | Where-Object { [string](Get-Member-Or $_ 'confirmation' '') -ceq $id -or @(Get-Member-Or $_ 'higher' @() | Where-Object { [string](Get-Member-Or $_ 'confirmation' '') -ceq $id }).Count -gt 0 }).Count
    $met += @($data.settings | Where-Object { [string](Get-Member-Or $_ 'confirmation' '') -ceq $id }).Count
    $met += @($exceptionRows | Where-Object { @(Get-Member-Or $_ 'covers' @()) -ccontains $id }).Count
    if ($met -eq 0) { $problems.Add("Nothing meets the confirmation $id.") }
    if (-not (Get-Member-Or $one 'what' $null)) { $problems.Add("The confirmation $id does not say what it is.") }
}
if (@(Get-Member-Or $data 'confirmations' @()).Count -ne 4) { $problems.Add('The confirmations are a closed list of four.') }
if (@(Get-Member-Or $data.grave 'list' @()).Count -eq 0) { $problems.Add('The grave class is not described (the member grave).') }
foreach ($one in @(Get-Member-Or $data.exclusions 'entries' @())) {
    if (-not $boxById.ContainsKey([string](Get-Member-Or $one 'box' '')) -or -not (Get-Member-Or $one 'what' $null)) { $problems.Add("The exclusion $($one.id) names no box, or does not say what it keeps out.") }
}

# The askers: a closed list, two of them proved; an exception is a proved asker's, and covers an entry of never, a
# confirmation or the inbox.
$proved = @($askerById.Values | Where-Object { $_.proved -eq $true })
if ($askerById.Count -ne 4 -or $proved.Count -ne 2) { $problems.Add('The askers are a closed list of four: his hands, a program and the two proved askers.') }
$exceptionIds = New-WordSet @()
foreach ($one in $exceptionRows) {
    if (-not $exceptionIds.Add([string]$one.id)) { $problems.Add("The id $($one.id) stands twice.") }
    if (-not $askerById.ContainsKey([string]$one.asker) -or $askerById[[string]$one.asker].proved -ne $true) { $problems.Add("$($one.id) is an exception of $($one.asker), which is no proved asker.") }
    foreach ($cover in @(Get-Member-Or $one 'covers' @())) {
        if ($cover -cne 'inbox' -and -not $neverSet.Contains([string]$cover) -and -not $confirmationSet.Contains([string]$cover)) { $problems.Add("$($one.id) covers $cover, which is no entry of never, no confirmation and not the inbox.") }
    }
    if (-not (Get-Member-Or $one 'says' $null)) { $problems.Add("$($one.id) does not say what it allows.") }
    foreach ($source in @(Get-Member-Or $one 'from' @())) {
        if (-not $decisionSet.Contains([string]$source)) { $problems.Add("$($one.id) follows $source, which is no decision of the file.") }
    }
}

# The apps: those of the inventory, each saying whether it is protected and whether it is an item window.
foreach ($app in $appNames) {
    if (@($data.apps | Where-Object { $_.app -ceq $app }).Count -ne 1) { $problems.Add("The app $app of the inventory stands in the member apps $(@($data.apps | Where-Object { $_.app -ceq $app }).Count) times, not once.") }
}
foreach ($entry in @($data.apps)) {
    foreach ($member in 'sensitive', 'protected', 'itemWindow', 'overAProgram') {
        if (-not ((Get-Member-Or $entry $member $null) -is [bool])) { $problems.Add("$($entry.app) does not say $member, true or false.") }
    }
    if ($entry.protected -eq $true -and $entry.itemWindow -eq $true) { $problems.Add("$($entry.app) is protected and an item window: a protected app answers no program.") }
}
if (-not (Get-Member-Or $data 'ask' $null) -or -not $data.ask.about) { $problems.Add('Ask, the door, is not described (the member ask).') }
else {
    if ([string](Get-Member-Or $data.ask 'atStart' '') -cne 'off') { $problems.Add('Ask does not start off where he has set nothing (atStart).') }
    $ofHands = @(Get-Member-Or $data.ask 'byHisHandsOnly' @())
    if ($ofHands.Count -eq 0) { $problems.Add('Ask has no command of his hands only.') }
    foreach ($command in $ofHands) {
        # A key is named nowhere before the bundle's key table holds it.
        if ($command.status -cne 'decided, not built' -and $command.status -cne 'built') { $problems.Add("'$($command.name)' is neither decided, not built nor built.") }
        if (Get-Member-Or $command 'key' $null) { $problems.Add("'$($command.name)' names a key: a key is read from the bundle's key table, never written here.") }
    }
}

# Who made each decision: the maintainer, or the assistant's reading, which is his to refuse.
$bySet = New-WordSet @(Get-Member-Or $data 'bys' @())
foreach ($decision in @($data.decisions)) {
    if (-not $bySet.Contains([string](Get-Member-Or $decision 'by' ''))) { $problems.Add("$($decision.id) does not say by whom it is: $(@($data.bys) -join ', or ').") }
}

# A command with no row: by his hands only, and no alert names one.
$noRow = Get-Member-Or $data 'noRow' $null
if ($null -eq $noRow -or -not (Get-Member-Or $noRow 'says' $null) -or (Get-Member-Or $noRow 'alert' $true) -ne $false) {
    $problems.Add('The member noRow does not say that a command with no row is by his hands only and that no alert names one.')
} else {
    foreach ($one in @(Get-Member-Or $noRow 'from' @())) {
        if (-not $decisionSet.Contains([string]$one)) { $problems.Add("The member noRow follows $one, which is no decision of the file.") }
    }
}

# The rules of the security record under the tools' door: each named once, kept unless a decision of the
# maintainer's replaces it, and none dropped without his word.
$security = Get-Member-Or $data 'securityRules' $null
$securityStatus = New-Map
$knownStatuses = @('kept', 'replaced in part', 'replaced', 'dropped')
if ($null -eq $security -or -not (Get-Member-Or $security 'about' $null)) { $problems.Add('The rules of the security record are not named (the member securityRules).') }
else {
    $record = [IO.File]::ReadAllText((Join-Path $root ([string]$security.record -replace '/', '\')), [Text.Encoding]::UTF8) | ConvertFrom-Json
    $ofDoor = New-WordSet @($record.rules | Where-Object { [string]$_.under -ceq [string]$security.under } | ForEach-Object { $_.id })
    $statuses = New-WordSet @($security.statuses)
    # The statuses are a closed list of the script's own: what a status means is written here, not in the file.
    if (($statuses.Count -ne $knownStatuses.Count) -or @($knownStatuses | Where-Object { -not $statuses.Contains($_) }).Count -gt 0) { $problems.Add("The statuses of the member securityRules are not $($knownStatuses -join ', ').") }
    foreach ($one in @($security.rules)) {
        $id = [string]$one.id
        if ($securityStatus.ContainsKey($id)) { $problems.Add("The member securityRules names $id twice."); continue }
        $securityStatus[$id] = [string]$one.status
        if (-not $ofDoor.Contains($id)) { $problems.Add("The member securityRules names $id, which is no rule of $($security.record) under $($security.under).") }
        if (-not $statuses.Contains([string]$one.status)) { $problems.Add("$id is $($one.status), which is neither kept, replaced in part, replaced nor dropped.") }
        if (([string]$one.status -ceq 'replaced in part') -ne [bool](Get-Member-Or $one 'keeps' $null)) { $problems.Add("$($id): a rule replaced in part says what of it still holds (keeps), and only such a one.") }
        if (-not (Get-Member-Or $one 'about' $null)) { $problems.Add("$id does not say what it is about.") }
        $by = @(Get-Member-Or $one 'by' @())
        foreach ($decision in $by) {
            if (-not $decisionSet.Contains([string]$decision)) { $problems.Add("$id names $decision, which is no decision of the file.") }
            elseif ([string]$one.status -cne 'kept' -and $decisionBy[[string]$decision] -cne 'the maintainer') { $problems.Add("$id is $($one.status) by $decision, which is not the maintainer's: only a decision of his replaces or drops a rule of the security record.") }
        }
        if (([string]$one.status -ceq 'replaced' -or [string]$one.status -ceq 'replaced in part') -and $by.Count -eq 0) { $problems.Add("$id is $($one.status) and does not say by which decision.") }
        if ([string]$one.status -ceq 'dropped' -and -not (Get-Member-Or $one 'word' $null)) { $problems.Add("$id is dropped without the maintainer's word: nothing of the security record is dropped without it.") }
    }
    foreach ($id in @(Sort-Ordinal @($ofDoor))) {
        if (-not $securityStatus.ContainsKey($id)) { $problems.Add("$id of $($security.record) stands under $($security.under) and the member securityRules does not name it: say whether it is kept or replaced.") }
    }
}

# The class never: each entry follows a kept rule of the security record, or a decision.
if ($null -eq $never -or -not (Get-Member-Or $never 'about' $null) -or @(Get-Member-Or $never 'entries' @()).Count -eq 0) { $problems.Add('The class never is not described (the member never).') }
else {
    $neverIds = New-WordSet @()
    foreach ($one in @($never.entries)) {
        if (-not $neverIds.Add([string]$one.id)) { $problems.Add("The id $($one.id) stands twice.") }
        if (-not (Get-Member-Or $one 'what' $null)) { $problems.Add("$($one.id) does not say what no program does.") }
        $from = @(Get-Member-Or $one 'from' @())
        if ($from.Count -eq 0) { $problems.Add("$($one.id) follows nothing: a never follows a rule of the security record or a decision.") }
        foreach ($source in $from) {
            if ($securityStatus.ContainsKey([string]$source)) {
                if ($securityStatus[[string]$source] -cne 'kept') { $problems.Add("$($one.id) follows $source, which is not kept.") }
            } elseif (-not $decisionSet.Contains([string]$source)) { $problems.Add("$($one.id) follows $source, which is neither a rule the member securityRules names nor a decision.") }
        }
    }
}

# The kept lists: what each rule and each exception sorts into Read, Edit here or Move my focus, name by name and
# app by app, whether it names its commands or not, so that a new command of any mark, and a name a second app gains,
# fail here until somebody has looked at them. In the order of the file: the rules, then the exceptions.
$keepers = New-Object System.Collections.Generic.List[string]
foreach ($compiled in $rules) { if ($compiled.KeepsNames) { $keepers.Add([string]$compiled.Rule.id) } }
foreach ($exception in @($data.exceptions)) { if ($keptPermissions -ccontains [string](Get-Member-Or $exception 'permission' '')) { $keepers.Add([string]$exception.id) } }
$sortedByRule = New-Map
foreach ($id in $keepers) { $sortedByRule[$id] = New-Map }
foreach ($row in $rowList) {
    if ($null -eq $row.Sorted -or -not $sortedByRule.ContainsKey([string]$row.Sorted.By)) { continue }
    $ofRule = $sortedByRule[[string]$row.Sorted.By]
    if (-not $ofRule.ContainsKey($row.Name)) { $ofRule[$row.Name] = New-WordSet @() }
    [void]$ofRule[$row.Name].Add($row.App)
}

function Format-Json([string]$text) { return '"' + $text.Replace('\', '\\').Replace('"', '\"') + '"' }

if ($Kept) {
    if ($problems.Count -gt 0) {
        foreach ($problem in $problems) { Write-Host $problem }
        Write-Host "docs/axKit/capabilities.json does not hold: $($problems.Count) fault(s), named above. Mend them before the kept lists."
        exit 1
    }
    $out = New-Object System.Collections.Generic.List[string]
    $out.Add('  "kept": [')
    $entries = New-Object System.Collections.Generic.List[string]
    foreach ($keeper in $keepers) {
        $ofRule = $sortedByRule[$keeper]
        # The names by the apps that have them: one group for each set of apps.
        $groups = New-Map
        foreach ($name in $ofRule.Keys) {
            $apps = @(Sort-Ordinal @($ofRule[$name]))
            $key = if ($apps.Count -eq $appCount) { '' } else { $apps -join "`t" }
            if (-not $groups.ContainsKey($key)) { $groups[$key] = New-Object System.Collections.Generic.List[string] }
            $groups[$key].Add($name)
        }
        $sorts = New-Object System.Collections.Generic.List[string]
        foreach ($key in @(Sort-Ordinal @($groups.Keys))) {
            $names = @(Sort-Ordinal @($groups[$key]) | ForEach-Object { Format-Json $_ }) -join ', '
            if ($key -ceq '') { $sorts.Add("      { ""names"": [$names] }") }
            else { $sorts.Add("      { ""apps"": [$(@($key -split "`t" | ForEach-Object { Format-Json $_ }) -join ', ')], ""names"": [$names] }") }
        }
        if ($sorts.Count -eq 0) { $entries.Add("    { ""rule"": $(Format-Json $keeper), ""sorts"": [] }") }
        else { $entries.Add("    { ""rule"": $(Format-Json $keeper), ""sorts"": [`r`n$($sorts -join ",`r`n")`r`n    ] }") }
    }
    $out.Add($entries -join ",`r`n")
    $out.Add('  ],')
    foreach ($line in $out) { Write-Output $line }
    exit 0
}

$keptRules = New-WordSet @()
foreach ($entry in @(Get-Member-Or $data 'kept' @())) {
    $id = [string]$entry.rule
    if (-not $keptRules.Add($id)) { $problems.Add("The member kept names $id twice."); continue }
    if (-not $sortedByRule.ContainsKey($id)) { $problems.Add("The member kept names $id, which is no rule and no exception that sorts into Read, Edit here or Move my focus."); continue }
    $ofRule = $sortedByRule[$id]
    $heldNames = New-WordSet @()
    foreach ($group in @(Get-Member-Or $entry 'sorts' @())) {
        $apps = @(Get-Member-Or $group 'apps' @())
        if ($apps.Count -eq 0) { $apps = @($appNames) }
        foreach ($name in @($group.names)) {
            foreach ($app in $apps) {
                [void]$heldNames.Add("$app`t$name")
                if (-not $ofRule.ContainsKey([string]$name) -or -not $ofRule[[string]$name].Contains([string]$app)) { $problems.Add("The member kept says $id sorts $app, $name, and it does not: take the name out of the kept list.") }
            }
        }
    }
    foreach ($name in @(Sort-Ordinal @($ofRule.Keys))) {
        foreach ($app in @(Sort-Ordinal @($ofRule[$name]))) {
            if (-not $heldNames.Contains("$app`t$name")) { $problems.Add("$id sorts $app, $name, which its kept list does not hold: a new command, or a name another app already had. Look at what it does, then name it in a rule or an exception, or add it to the member kept (tools\capabilities.ps1 -Kept prints the lists).") }
        }
    }
}
foreach ($id in @(Sort-Ordinal @($sortedByRule.Keys))) {
    if (-not $keptRules.Contains($id)) { $problems.Add("$id sorts into Read, Edit here or Move my focus, and the member kept has no list for it (tools\capabilities.ps1 -Kept prints the lists).") }
}

if ($problems.Count -gt 0) {
    foreach ($problem in $problems) { Write-Host $problem }
    Write-Host "docs/axKit/capabilities.json does not hold: $($problems.Count) fault(s), named above."
    exit 1
}

function Format-Line([string]$text) { return ($text -replace '\s*\r?\n\s*', ' ') }

# The askers' exceptions that cover an entry of never, a confirmation or the inbox, in their own words.
function Get-ExceptionWords([string]$cover) {
    return , @($exceptionRows | Where-Object { @(Get-Member-Or $_ 'covers' @()) -ccontains $cover } | ForEach-Object { [string]$_.says })
}

$protectedWords = 'his hands alone; a protected app answers no program (N-12)'

# Which askers may ask a sorted row, and under which permission or confirmation (AX-11.17). $alsoProtected and
# $alsoItem name the protected apps and the item windows a line stands for together with others (every-app.md).
function Format-Askers($sorted, [bool]$protected, [bool]$itemWindow, [string]$alsoProtected, [string]$alsoItem) {
    if ($protected) { return "Askers: $protectedWords." }
    if ($sorted.Never) {
        $words = Get-ExceptionWords $sorted.Never
        if ($words.Count -eq 0) { return "Askers: his hands alone ($($sorted.Never))." }
        return "Askers: no program; $($words -join '; ').$(if ($alsoProtected) { " In $($alsoProtected): $protectedWords." })"
    }
    $text = "Askers: a program, a proved axHelp and a locked workflow's run, under $($sorted.Permission)"
    if (@($sorted.Also).Count -gt 0) { $text += " and $(@($sorted.Also) -join ' and ')" }
    if ($sorted.Confirmation) {
        $text += ", with the confirmation $($sorted.Confirmation) as a grave alert"
        $words = Get-ExceptionWords $sorted.Confirmation
        if ($words.Count -gt 0) { $text += "; $($words -join '; ')" }
    }
    $inbox = "a program's change goes to the inbox, and $((Get-ExceptionWords 'inbox') -join ' and ')"
    if ($itemWindow -and $sorted.Permission -ceq 'Edit here') { $text += "; $inbox" }
    $text += '.'
    if ($alsoItem -and $sorted.Permission -ceq 'Edit here') { $text += " In $($alsoItem): $inbox." }
    if ($alsoProtected) { $text += " In $($alsoProtected): $protectedWords." }
    return $text
}

# What stands after a sorting's words: its reach, where it asks each time, what else it needs, its confirmation, the
# higher, what its alert says, who may ask it and the open questions that cover it.
function Format-Sorting($sorted, [bool]$protected, [bool]$itemWindow, [string]$alsoProtected, [string]$alsoItem) {
    $parts = New-Object System.Collections.Generic.List[string]
    if (@($sorted.Reach).Count -gt 0) { $parts.Add("Reach: $(@($sorted.Reach) -join ', ').") }
    if (@($sorted.Asks).Count -gt 0) { $parts.Add("Asks each time: $(@($sorted.Asks) -join ', ').") }
    if (@($sorted.Also).Count -gt 0) { $parts.Add("Needs as well: $(@($sorted.Also) -join ', ').") }
    if ($sorted.Confirmation) { $parts.Add("Confirms: $($sorted.Confirmation), whatever is on.") }
    if ($sorted.Higher) { $parts.Add("$($sorted.Higher).") }
    if ($sorted.AlertSays) { $parts.Add("Its alert says as well: $(Format-Line $sorted.AlertSays)") }
    $parts.Add((Format-Askers $sorted $protected $itemWindow $alsoProtected $alsoItem))
    if (@($sorted.Open).Count -gt 0) { $parts.Add("Open question: $(@($sorted.Open) -join ', ').") }
    return ($parts -join ' ')
}

# The same for an entry of the file: a rule, an exception, a tool or a kind of step, with no askers.
function Format-Entry($entry, [string]$open) {
    $sorted = New-Sorted $entry '' @()
    $parts = New-Object System.Collections.Generic.List[string]
    if (@($sorted.Reach).Count -gt 0) { $parts.Add("Reach: $(@($sorted.Reach) -join ', ').") }
    if (@($sorted.Asks).Count -gt 0) { $parts.Add("Asks each time: $(@($sorted.Asks) -join ', ').") }
    if (@($sorted.Also).Count -gt 0) { $parts.Add("Needs as well: $(@($sorted.Also) -join ', ').") }
    if ($sorted.Confirmation) { $parts.Add("Confirms: $($sorted.Confirmation), whatever is on.") }
    if ($sorted.Higher) { $parts.Add("$($sorted.Higher).") }
    if ($sorted.AlertSays) { $parts.Add("Its alert says as well: $(Format-Line $sorted.AlertSays)") }
    if ($open) { $parts.Add("Open question: $open.") }
    return ($parts -join ' ')
}

# What an entry gives, in words: its permission, or the entry of never that keeps it from every program.
function Format-Gives($entry) {
    $neverId = Get-Member-Or $entry 'never' $null
    if ($neverId) { return "no program, $neverId" }
    $permission = Get-Member-Or $entry 'permission' $null
    if ($permission) { return [string]$permission }
    return "the permission of $(Get-Member-Or $entry 'permissionFrom' '')"
}

# The words an alert names a command by, which start its line (the file's member alertName).
function Format-Alert($row) {
    if ($row.Menu) { return "$($row.Label), in the $($row.Menu) menu" }
    return "$($row.Label), a key with no menu item"
}

if ($Rows) {
    foreach ($row in $rowList) {
        $what = if ($row.Sorted.Undecided) { "undecided $($row.Sorted.Undecided)" } elseif ($row.Sorted.Never) { "never $($row.Sorted.Never)" } else { $row.Sorted.Permission }
        Write-Output (@($row.App, $row.Name, $what, (@($row.Sorted.Reach) -join ', '), (@($row.Sorted.Asks) -join ', '), $row.Sorted.By, (@($row.Sorted.Also) -join ', '), (@($row.Sorted.Open) -join ', '), $row.Sorted.Confirmation) -join "`t")
    }
    exit 0
}

$sortedRows = @($rowList | Where-Object { -not $_.Sorted.Undecided })
$undecidedRows = @($rowList | Where-Object { $_.Sorted.Undecided })
$flaggedRows = @($sortedRows | Where-Object { @($_.Sorted.Open).Count -gt 0 })
$protectedNames = @(Sort-Ordinal @($protectedSet)) -join ', '
$itemNames = @(Sort-Ordinal @($itemSet)) -join ', '

# Who may ask a sorted row, as one word for the counts: every asker, a proved asker alone, or his hands alone.
function Get-AskerKind($row) {
    if ($protectedSet.Contains($row.App)) { return 'hands' }
    if ($row.Sorted.Never) { if ((Get-ExceptionWords $row.Sorted.Never).Count -gt 0) { return 'proved' } else { return 'hands' } }
    return 'every'
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# The capabilities of axKit, sorted under the seven permissions')
$lines.Add('')
$lines.Add('A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,')
$lines.Add('and it changes nothing an app does today.')
$lines.Add('')
$lines.Add('Written by `tools/capabilities.ps1` from `docs/axKit/capabilities.json` and the command inventory,')
$lines.Add('`docs/axKit/window-commands.json`; never edit it by hand. `tests/AxKit.Tests/CapabilitiesTests` holds the file to the')
$lines.Add('inventory, the security record, the settings classes, the engine''s kinds of step and the tools of axKit Tools.')
$lines.Add('')
$lines.Add((Format-Line $data.about))
$lines.Add('')
$lines.Add('The commands stand on pages of their own under `docs/axKit/capabilities/`, one an app. Each command''s line starts')
$lines.Add('with the words an alert would name it by: its label and its menus as the inventory gives them. Then what it')
$lines.Add('reaches, whether it asks each time, the confirmation it meets, which askers may ask it and under what, an open')
$lines.Add('question that covers it, and last the rule or the exception that sorted it.')
$lines.Add('')
$lines.Add("## First: $($data.ask.name), the door")
$lines.Add('')
$lines.Add((Format-Line $data.ask.about))
$lines.Add('')
$lines.Add('By his hands only:')
$lines.Add('')
foreach ($command in @($data.ask.byHisHandsOnly)) {
    $lines.Add("- $($command.name) ($($command.status)). $(Format-Line $command.what) $(Format-Line $command.program) $(@($command.from) -join ', ').")
}
$lines.Add('')
$lines.Add("## The askers, a closed list of $($askerById.Count)")
$lines.Add('')
$lines.Add((Format-Line $data.askers.about))
$lines.Add('')
foreach ($asker in @($data.askers.list)) { $lines.Add("- $($asker.name)$(if ($asker.proved) { ', a proved asker' }): $(Format-Line $asker.says) $(@($asker.from) -join ', ').") }
$lines.Add('')
$lines.Add("### The exceptions of the proved askers, $($exceptionRows.Count)")
$lines.Add('')
$lines.Add((Format-Line $data.askerExceptions.about))
$lines.Add('')
foreach ($one in $exceptionRows) { $lines.Add("- Past $(@($one.covers) -join ', '): $(Format-Line $one.says). $(@($one.from) -join ', ').") }
$lines.Add('')
$lines.Add("## Never: what no asker but his hands does, whatever is on, $(@($never.entries).Count) entries")
$lines.Add('')
$lines.Add((Format-Line $never.about))
$lines.Add('')
foreach ($one in @($never.entries)) { $lines.Add("- $(Format-Line $one.what) $($one.id), from $(@($one.from) -join ', ').") }
$lines.Add('')
$lines.Add('## A command with no row')
$lines.Add('')
$lines.Add("$(Format-Line $noRow.says) $(@($noRow.from) -join ', ').")
$lines.Add('')
$lines.Add("## The rules of the security record under the tools' door, $(@($security.rules).Count)")
$lines.Add('')
$lines.Add((Format-Line $security.about))
$lines.Add('')
$lines.Add("- Kept: $(@($security.rules | Where-Object { $_.status -ceq 'kept' }).Count). Replaced in part: $(@($security.rules | Where-Object { $_.status -ceq 'replaced in part' }).Count). Replaced: $(@($security.rules | Where-Object { $_.status -ceq 'replaced' }).Count). Dropped: $(@($security.rules | Where-Object { $_.status -ceq 'dropped' }).Count).")
foreach ($one in @($security.rules)) {
    $by = @(Get-Member-Or $one 'by' @())
    $note = Get-Member-Or $one 'note' $null
    $status = switch ([string]$one.status) {
        'kept' { if ($by.Count -gt 0) { "Kept, with $($by -join ', ')." } else { 'Kept.' } }
        'replaced in part' { "Replaced in part by $($by -join ', '); kept of it: $(Format-Line $one.keeps)" }
        'replaced' { "Replaced by $($by -join ', ')." }
        default { "Dropped by $($by -join ', '): $(Format-Line (Get-Member-Or $one 'word' ''))" }
    }
    $lines.Add("- $(Format-Line $one.about) $status$(if ($note) { ' ' + (Format-Line $note) }) $($one.id).")
}
$lines.Add('')
$lines.Add('## The decisions the table follows')
$lines.Add('')
$lines.Add('Each says by whom it is: the maintainer, or the assistant''s reading, which is his to refuse.')
$lines.Add('')
foreach ($decision in @($data.decisions)) {
    $who = if ($decision.by -ceq 'the maintainer') { 'By the maintainer.' } else { 'The assistant''s reading.' }
    $lines.Add("- $(Format-Line $decision.decision) $who $($decision.id).")
}
$lines.Add('')
$lines.Add("## The seven permissions")
$lines.Add('')
foreach ($permission in @($data.permissions)) {
    $boxes = @(Get-Member-Or $permission 'boxes' @())
    $boxWords = if ($boxes.Count -eq 0) { 'No boxes.' } else { "Boxes: $(@($boxes | ForEach-Object { "$($_.name), at the role $($_.role), for $(@($_.scopes) -join ' or '), ending the asking by $(@($_.ends) -join ', ')" }) -join '; ')." }
    $lines.Add("- ""$($permission.heard)"", in short $($permission.id)$(if ($permission.door) { ', the door' }). $(Format-Line $permission.sentence) Set for: $(@($permission.scopes) -join ', or '). $boxWords")
}
$lines.Add('')
$lines.Add("## The roles, each holding the one before")
$lines.Add('')
foreach ($role in @($data.roles)) { $lines.Add("- $($role.id): adds $(@($role.adds) -join ', '). Given for: $(@($role.scopes) -join ', or ').") }
$lines.Add('')
$lines.Add("## The four confirmations, whatever is on")
$lines.Add('')
foreach ($one in @($data.confirmations)) {
    $ofRows = @($sortedRows | Where-Object { $_.Sorted.Confirmation -ceq [string]$one.id }).Count
    $lines.Add("- $(Format-Line $one.what) Commands that meet it always: $ofRows. $($one.id), from $(@($one.from) -join ', ').")
}
$lines.Add('')
$lines.Add('## The grave alert, a closed class')
$lines.Add('')
$lines.Add((Format-Line $data.grave.about))
$lines.Add('')
foreach ($one in @($data.grave.list)) { $lines.Add("- $(Format-Line $one)") }
$lines.Add('')
$lines.Add('## The named exclusions of the boxes')
$lines.Add('')
$lines.Add((Format-Line $data.exclusions.about))
$lines.Add('')
if (@($data.exclusions.entries).Count -eq 0) { $lines.Add('None yet.') }
foreach ($one in @($data.exclusions.entries)) { $lines.Add("- Kept out of $($one.box): $(Format-Line $one.what) $($one.id).") }
$lines.Add('')
$lines.Add('## The two roads to a permission')
$lines.Add('')
foreach ($road in @($data.roads)) {
    $lines.Add("- By $($road.who): $($road.gives), for $(@($road.for) -join ', or '). $(Format-Line $road.meaning)")
}
$lines.Add("- $(Format-Line $data.alertName)")
$lines.Add('')
$lines.Add('## What a capability reaches')
$lines.Add('')
foreach ($one in @($data.reach)) { $lines.Add("- $($one.id): $(Format-Line $one.meaning)") }
$lines.Add('')
$lines.Add('## What asks')
$lines.Add('')
foreach ($one in @($data.asking)) {
    $ending = @($boxById.Values | Where-Object { @($_.Box.ends) -ccontains [string]$one.id } | ForEach-Object { [string]$_.Box.name })
    $lines.Add("- $($one.id): $(Format-Line $one.meaning)$(if ($ending.Count -gt 0) { " Ended by the box: $(@(Sort-Ordinal $ending) -join ', ')." } else { ' No box ends it.' })")
}
$lines.Add('')
$lines.Add('## Counts')
$lines.Add('')
$lines.Add("- Commands: $($rowList.Count) rows of the inventory in $appCount apps. Sorted: $($sortedRows.Count), of them $($flaggedRows.Count) with an open question on their line. Not sorted, undecided: $($undecidedRows.Count).")
foreach ($id in $sortingIds) {
    $of = @($sortedRows | Where-Object { $_.Sorted.Permission -ceq $id })
    $asking = @($of | Where-Object { @($_.Sorted.Asks).Count -gt 0 }).Count
    $confirming = @($of | Where-Object { $_.Sorted.Confirmation }).Count
    $lines.Add("- $($id): $($of.Count) commands$(if ($asking -gt 0) { ", $asking of them asking each time" })$(if ($confirming -gt 0) { ", $confirming of them meeting a confirmation" }).")
}
$ofNever = @($sortedRows | Where-Object { $_.Sorted.Never })
$neverCounts = @(foreach ($one in @($never.entries)) { $count = @($ofNever | Where-Object { $_.Sorted.Never -ceq [string]$one.id }).Count; if ($count -gt 0) { "$($one.id) $count" } })
$lines.Add("- What no program does: $($ofNever.Count) commands$(if ($neverCounts.Count -gt 0) { ': ' + ($neverCounts -join ', ') }).")
$lines.Add("- By asker: $(@($sortedRows | Where-Object { (Get-AskerKind $_) -ceq 'every' }).Count) commands that a program, a proved axHelp and a locked workflow's run may ask under their permission; $(@($sortedRows | Where-Object { (Get-AskerKind $_) -ceq 'proved' }).Count) that a proved asker alone may ask, by its exception; $(@($sortedRows | Where-Object { (Get-AskerKind $_) -ceq 'hands' }).Count) that no asker but his hands reaches, of them $(@($sortedRows | Where-Object { $protectedSet.Contains($_.App) }).Count) in a protected app.")
$lines.Add("- Needing a second permission as well: $(@($sortedRows | Where-Object { @($_.Sorted.Also).Count -gt 0 }).Count) commands.")
$lines.Add("- Tools of axKit Tools: $(@($data.tools).Count). Kinds of step of a workflow: $(@($data.steps).Count), of them $(@($data.steps | Where-Object { -not $_.stated }).Count) that axKit cannot state from the file or states only for some commands. Settings: $(@($data.settings).Count), of them $(@($data.settings | Where-Object { Get-Member-Or $_ 'change' $null }).Count) a program may ask to change, $(@($data.settings | Where-Object { Get-Member-Or $_ 'never' $null }).Count) no program changes, $(@($data.settings | Where-Object { Get-Member-Or $_ 'trust' $null }).Count) with the mark trust, $(@($data.settings | Where-Object { $_.read -ceq 'Read' }).Count) on an app's closed list to read, $(@($data.settings | Where-Object { $_.read -ceq 'not read' }).Count) not read, $(@($data.settings | Where-Object { $_.read -ceq 'undecided' }).Count) whose reading is undecided.")
$lines.Add("- Undecided: $(@($data.undecided).Count) questions. Rules: $(@($data.rules).Count). Exceptions: $(@($data.exceptions).Count). Never: $(@($never.entries).Count). Askers' exceptions: $($exceptionRows.Count). Rules of the security record: $(@($security.rules).Count).")
$lines.Add('')
$lines.Add('### By app')
$lines.Add('')
foreach ($app in @(Sort-Ordinal $appNames)) {
    $ofApp = @($rowList | Where-Object { $_.App -ceq $app })
    $counts = @(foreach ($id in $sortingIds) { "$id $(@($ofApp | Where-Object { $_.Sorted.Permission -ceq $id }).Count)" })
    $nevers = @($ofApp | Where-Object { $_.Sorted.Never }).Count
    $open = @($ofApp | Where-Object { $_.Sorted.Undecided }).Count
    $kind = if ($protectedSet.Contains($app)) { ', a protected app' } elseif ($itemSet.Contains($app)) { ', an item window' } else { '' }
    $start = if ($protectedSet.Contains($app)) { 'Its window answers no program: no asker but his hands reaches any of it (D8).' } else { 'Its windows start with Ask off where he has set nothing (D11).' }
    $lines.Add("- $app$($kind): $($ofApp.Count) commands. $($counts -join ', '), no program $nevers, undecided $open. $start")
}

# A row's line, and the key that tells two rows of one line apart: rows that every app has alike stand once.
function Get-LineKey($row) { return "$($row.Name)`t$($row.Mark)`t$($row.Text)`t$($row.KeyKind)`t$($row.Sorted.By)" }
$appsOfLine = New-Map
foreach ($row in $rowList) {
    $key = Get-LineKey $row
    if (-not $appsOfLine.ContainsKey($key)) { $appsOfLine[$key] = New-WordSet @() }
    [void]$appsOfLine[$key].Add($row.App)
}

function Test-EveryApp($row) { return $appsOfLine[(Get-LineKey $row)].Count -eq $appCount }

# One page of commands under docs\axKit\capabilities: under each permission but the door what it lets a program do of
# the rows given, then what no program does, one line a command, and last the rows that are undecided.
# $alsoProtected and $alsoItem name the protected apps and the item windows a page's lines stand for together with
# others (every-app.md).
function Get-CommandPage([string]$title, [string]$intro, $ofRows, [bool]$protected, [bool]$itemWindow, [string]$alsoProtected, [string]$alsoItem) {
    $list = New-Object System.Collections.Generic.List[string]
    $list.Add("# $title")
    $list.Add('')
    $list.Add('A proposal: how the commands will be sorted when the gate of phase 3 is built. Nothing here is built into a window,')
    $list.Add('and it changes nothing an app does today.')
    $list.Add('')
    $list.Add('Written by `tools/capabilities.ps1`, never by hand: a part of [the capabilities of axKit](../capabilities.md),')
    $list.Add('which holds what stands before every row (Ask, the askers, the class never, the rules of the security record),')
    $list.Add('the decisions, what each word here means, the rules by their ids and the undecided questions.')
    $list.Add('')
    $list.Add($intro)
    foreach ($id in $sortingIds) {
        $permission = $permissionById[$id]
        $of = @($ofRows | Where-Object { $_.Sorted.Permission -ceq $id })
        $plural = if ($of.Count -ne 1) { 's' } else { '' }
        $list.Add('')
        $list.Add("## $($id): what ""$($permission.heard)"" lets a program do, $($of.Count) command$plural")
        $list.Add('')
        if ($of.Count -eq 0) { $list.Add('None.') }
        foreach ($row in @(Sort-Ordinal $of { "$($_.Menu)`t$($_.Label)`t$($_.Mark)`t$($_.Sorted.By)" })) {
            $list.Add("- $(Format-Alert $row). $(Format-Sorting $row.Sorted $protected $itemWindow $alsoProtected $alsoItem) $($row.Sorted.By).".Replace('  ', ' '))
        }
    }
    $nevers = @($ofRows | Where-Object { $_.Sorted.Never })
    $list.Add('')
    $list.Add("## What no program does, $($nevers.Count) command$(if ($nevers.Count -ne 1) { 's' })")
    $list.Add('')
    $list.Add('No program runs these and no alert names them, whatever is on; each names its entry of the class never, and where a proved asker''s exception covers that entry, its line says so.')
    $list.Add('')
    if ($nevers.Count -eq 0) { $list.Add('None.') }
    foreach ($row in @(Sort-Ordinal $nevers { "$($_.Menu)`t$($_.Label)`t$($_.Mark)`t$($_.Sorted.By)" })) {
        $list.Add("- $(Format-Alert $row). No program: $($row.Sorted.Never). $(Format-Sorting $row.Sorted $protected $itemWindow $alsoProtected $alsoItem) $($row.Sorted.By).".Replace('  ', ' '))
    }
    $open = @($ofRows | Where-Object { $_.Sorted.Undecided })
    if ($open.Count -gt 0) {
        $list.Add('')
        $list.Add("## Undecided, $($open.Count) command$(if ($open.Count -ne 1) { 's' })")
        $list.Add('')
        foreach ($row in @(Sort-Ordinal $open { "$($_.Menu)`t$($_.Label)`t$($_.Mark)" })) { $list.Add("- $(Format-Alert $row). $($row.Sorted.Undecided).") }
    }
    return (($list -join "`r`n") + "`r`n")
}

# The pages of the commands, each by its path from docs\axKit: one for what every app has alike, one an app.
$commandPages = [ordered]@{}
$firstApp = @(Sort-Ordinal $appNames)[0]
$everyApp = @($rowList | Where-Object { $_.App -ceq $firstApp -and (Test-EveryApp $_) })
$commandPages['capabilities/every-app.md'] = Get-CommandPage 'The commands every app has, under the seven permissions' "Every app of axKit has these $($everyApp.Count) commands alike, so they stand here once and on no app's page. In a protected app ($protectedNames) none of them answers a program, and in an item window ($itemNames) a program's change goes to the inbox: each line says so where it holds." $everyApp $false $false $protectedNames $itemNames
foreach ($app in @(Sort-Ordinal $appNames)) {
    $ofApp = @($rowList | Where-Object { $_.App -ceq $app })
    $own = @($ofApp | Where-Object { -not (Test-EveryApp $_) })
    $intro = "$app has $($ofApp.Count) commands in the inventory: the $($own.Count) of its own below, and $($ofApp.Count - $own.Count) that every app has alike, which stand once in [the commands every app has](every-app.md)."
    if ($protectedSet.Contains($app)) { $intro += ' A protected app: its window answers no program, by no form and no key; Ask cannot be turned on there, and no step of a workflow reaches it (D8). Each command is sorted below as its act would be, so that the table is whole, and each line says that no asker but his hands reaches it.' }
    elseif ($itemSet.Contains($app)) { $intro += ' An item window: a program''s change waits in the inbox for his approval (D20). Its windows start with Ask off where he has set nothing (D11).' }
    else { $intro += ' Its windows start with Ask off where he has set nothing: while Ask is off a program''s request is refused with no alert (D11).' }
    $commandPages["capabilities/$app.md"] = Get-CommandPage "$($app): its commands under the seven permissions" $intro $own $protectedSet.Contains($app) $itemSet.Contains($app) '' ''
}

$lines.Add('')
$lines.Add('## The commands, a page an app')
$lines.Add('')
$lines.Add('Under each permission what it lets a program do, then what no program does; one line a command, with its askers.')
$lines.Add('')
$lines.Add("- [The commands every app has](capabilities/every-app.md): $($everyApp.Count) in each of the $appCount apps.")
foreach ($app in @(Sort-Ordinal $appNames)) {
    $own = @($rowList | Where-Object { $_.App -ceq $app -and -not (Test-EveryApp $_) })
    $lines.Add("- [$app](capabilities/$app.md): $($own.Count) of its own.")
}

$lines.Add('')
$lines.Add('## The tools of axKit Tools')
$lines.Add('')
$lines.Add('A tool is a program''s request at that door, whoever calls it.')
$lines.Add('')
foreach ($tool in @($data.tools)) {
    $kind = @($(if (-not $tool.namesWindow) { 'names no window' }), $(if ($tool.typed) { 'a typed tool' })) | Where-Object { $_ }
    $open = if ($openOfTool.ContainsKey([string]$tool.tool)) { $openOfTool[[string]$tool.tool] } else { '' }
    $lines.Add("- $($tool.tool)$(if ($kind) { ' (' + ($kind -join ', ') + ')' }): $(Format-Line $tool.what) Gives: $(Format-Gives $tool). $(Format-Entry $tool $open) $(Format-Line $tool.reason) $(@($tool.from) -join ', ').".Replace('  ', ' '))
}

$lines.Add('')
$lines.Add('## The kinds of step of a workflow')
$lines.Add('')
$lines.Add('A step axKit cannot state from the file puts the workflow behind the first consent''s warning and checkbox (D7). Keys, typed characters and templates reach only the windows the run started on its own desktop.')
$lines.Add('')
foreach ($step in @($data.steps)) {
    $when = Get-Member-Or $step 'statedWhen' $null
    $stated = if ($step.stated) { 'Stated from the file.' } elseif ($when) { "Stated from the file only when $(Format-Line $when)." } else { 'Cannot be stated from the file.' }
    $open = if ($openOfStep.ContainsKey([string]$step.step)) { $openOfStep[[string]$step.step] } else { '' }
    $lines.Add("- $($step.step): $(Format-Line $step.what) Gives: $(Format-Gives $step). $stated $(Format-Entry $step $open) $(Format-Line $step.reason) $(@($step.from) -join ', ').".Replace('  ', ' '))
}

$lines.Add('')
$lines.Add('## The settings')
$lines.Add('')
$lines.Add((Format-Line $data.settingsAbout))
$lines.Add('')
$lines.Add('### The closed list of each app: what a program with Read reads of the settings')
$lines.Add('')
$lines.Add('A proposal. Every setting not named here is not read, or its reading is undecided. A protected app answers no program, so nothing of its list is read until that changes.')
$lines.Add('')
$readable = @($data.settings | Where-Object { $_.read -ceq 'Read' })
foreach ($app in @(Sort-Ordinal $appNames)) {
    $ofApp = @($readable | Where-Object { $_.of -ceq 'every app' -or @([string]$_.of -split ', ') -ccontains $app } | ForEach-Object { [string]$_.id })
    $lines.Add("- $app, $($ofApp.Count): $(@(Sort-Ordinal $ofApp) -join ', ').")
}
$ofBundle = @($readable | Where-Object { $_.of -ceq 'the bundle' } | ForEach-Object { [string]$_.id })
$lines.Add("- The bundle's own, read through any window, $($ofBundle.Count): $(@(Sort-Ordinal $ofBundle) -join ', ').")
$owners = New-Object System.Collections.Generic.List[string]
foreach ($setting in @($data.settings)) { if (-not $owners.Contains([string]$setting.of)) { $owners.Add([string]$setting.of) } }
foreach ($owner in @(Sort-Ordinal $owners)) {
    $ofOwner = @($data.settings | Where-Object { [string]$_.of -ceq $owner })
    $ownerProtected = @([string]$owner -split ', ' | Where-Object { -not $protectedSet.Contains($_) }).Count -eq 0
    # A group of every app, of the bundle (changed through any window) or of several apps that holds a protected app
    # among others names those protected apps in each line a program may ask to change.
    $ownerAlso = if ($ownerProtected) { '' } elseif ($owner -ceq 'every app' -or $owner -ceq 'the bundle') { $protectedNames } else { @(Sort-Ordinal @([string]$owner -split ', ' | Where-Object { $protectedSet.Contains($_) })) -join ', ' }
    $lines.Add('')
    $lines.Add("### Settings of $owner, $($ofOwner.Count)")
    $lines.Add('')
    foreach ($setting in @(Sort-Ordinal $ofOwner { $_.id })) {
        $parts = New-Object System.Collections.Generic.List[string]
        $parts.Add((Format-Line $setting.what))
        if ($setting.read -ceq 'Read') { $parts.Add('To read: Read.') }
        elseif ($setting.read -ceq 'undecided') { $parts.Add("To read: undecided, the open question $($openOfSetting[[string]$setting.id]).") }
        else { $parts.Add("Not read: it holds $($setting.holds).") }
        $neverId = Get-Member-Or $setting 'never' $null
        if ($neverId) { $parts.Add("To change: no program, $neverId.") }
        else {
            $parts.Add("To change: $($setting.change), asked each time.")
            $confirmation = Get-Member-Or $setting 'confirmation' $null
            if ($confirmation) { $parts.Add("Confirms: $confirmation.") }
            if ($ownerProtected) { $parts.Add("In a protected app: $protectedWords.") }
            elseif ($ownerAlso) { $parts.Add("In $($ownerAlso): $protectedWords.") }
        }
        $trust = Get-Member-Or $setting 'trust' $null
        if ($trust) { $parts.Add("Trust: it decides $trust.") }
        if (Get-Member-Or $setting 'gathered' $null) { $parts.Add('Gathered by hand.') }
        $lines.Add("- $($parts -join ' ') $($setting.id).")
    }
}

$lines.Add('')
$lines.Add('## Undecided')
$lines.Add('')
$lines.Add('Each is a question for the maintainer; nothing here is guessed. A question names the commands it leaves unsorted, and what else it covers: those rows, tools, kinds of step and settings carry its id on their lines.')
foreach ($question in @($data.undecided)) {
    $ofQuestion = @($undecidedRows | Where-Object { $_.Sorted.Undecided -ceq [string]$question.id })
    $covered = @($sortedRows | Where-Object { @($_.Sorted.Open) -ccontains [string]$question.id })
    $lines.Add('')
    $lines.Add("### $($question.id)$(if ($ofQuestion.Count -gt 0) { ", $($ofQuestion.Count) commands not sorted" })$(if ($covered.Count -gt 0) { ", $($covered.Count) sorted commands under it" })")
    $lines.Add('')
    $lines.Add((Format-Line $question.question))
    $questionNote = Get-Member-Or $question 'note' $null
    if ($questionNote) { $lines.Add(''); $lines.Add("Note: $(Format-Line $questionNote)") }
    $also = New-Object System.Collections.Generic.List[string]
    $ofRules = @(Get-Member-Or $question 'rules' @())
    if ($ofRules.Count -gt 0) { $also.Add("- It covers the commands of: $($ofRules -join ', ').") }
    $ofAsks = @(Get-Member-Or $question 'asks' @())
    if ($ofAsks.Count -gt 0) { $also.Add("- It covers every command that asks each time by: $($ofAsks -join ', ').") }
    foreach ($member in 'tools', 'steps', 'settings') {
        $of = @(Get-Member-Or $question $member @())
        if ($of.Count -gt 0) { $also.Add("- It covers the $($member): $($of -join ', ').") }
    }
    if ($also.Count -gt 0) { $lines.Add(''); foreach ($one in $also) { $lines.Add($one) } }
    if ($ofQuestion.Count -gt 0) {
        $lines.Add('')
        $once = New-WordSet @()
        foreach ($row in @(Sort-Ordinal $ofQuestion { "$($_.Menu)`t$($_.Label)`t$($_.App)" })) {
            $key = Get-LineKey $row
            if (-not $once.Add($key)) { continue }
            $where = if ($appsOfLine[$key].Count -eq $appCount) { 'every app' } else { @(Sort-Ordinal @($appsOfLine[$key])) -join ', ' }
            $lines.Add("- Not sorted: $(Format-Alert $row) ($where).")
        }
    }
}

$lines.Add('')
$lines.Add('## The rules in order, first match wins')
$lines.Add('')
$lines.Add((Format-Line $data.conditions))
foreach ($compiled in $rules) {
    $rule = $compiled.Rule
    $lines.Add('')
    $lines.Add("### $($rule.says), $($compiled.Count) command$(if ($compiled.Count -ne 1) { 's' }), $($rule.id)")
    $lines.Add('')
    $when = @(foreach ($property in $rule.when.PSObject.Properties) { "$($property.Name): $(@($property.Value) -join ' | ')" })
    $lines.Add("- When: $($when -join '; ').")
    if ($compiled.AsRow) { $lines.Add("- Gives: the sorting of $($rule.as).") }
    else { $lines.Add("- Gives: $(Format-Gives $rule). $(Format-Entry $rule '')".TrimEnd()) }
    $ofSettings = @(Get-Member-Or $rule 'settings' @())
    if ($ofSettings.Count -gt 0) { $lines.Add("- Settings its commands change: $($ofSettings -join ', ').") }
    if ($compiled.KeepsNames) { $lines.Add('- The names it sorts are kept in the file (the member kept), app by app.') }
    if ($compiled.Waits) { $lines.Add("- It waits: $(Format-Line $rule.waits)") }
    $lines.Add("- Why: $(Format-Line $rule.reason) $(@($rule.from) -join ', ').")
}

$lines.Add('')
$lines.Add('## The exceptions, sorted by hand')
foreach ($exception in @($data.exceptions)) {
    $apps = @(Get-Member-Or $exception 'apps' @())
    $lines.Add('')
    $lines.Add("### $(@($exception.names) -join '; ') ($(if ($apps.Count -gt 0) { $apps -join ', ' } else { 'every app that has it' })), $($exception.id)")
    $lines.Add('')
    $lines.Add("- Gives: $(Format-Gives $exception). $(Format-Entry $exception '')".TrimEnd())
    if ($sortedByRule.ContainsKey([string]$exception.id)) { $lines.Add('- The names it sorts are kept in the file (the member kept), app by app.') }
    $lines.Add("- Why: $(Format-Line $exception.reason) $(@($exception.from) -join ', ').")
}

$written = [ordered]@{ 'capabilities.md' = (($lines -join "`r`n") + "`r`n") }
foreach ($path in $commandPages.Keys) { $written[$path] = $commandPages[$path] }
$docsFolder = Join-Path $root 'docs\axKit'
$pagesFolder = Join-Path $docsFolder 'capabilities'
# A page of the folder that no app of the inventory has any more.
$left = @()
if (Test-Path $pagesFolder) {
    $left = @(Get-ChildItem -LiteralPath $pagesFolder -Filter '*.md' -File | Where-Object { -not $written.Contains("capabilities/$($_.Name)") })
}
$summary = "$($rowList.Count) commands ($($sortedRows.Count) sorted, $($flaggedRows.Count) of them under an open question, $($undecidedRows.Count) undecided) on $($commandPages.Count) pages, $(@($data.tools).Count) tools, $(@($data.steps).Count) kinds of step, $(@($data.settings).Count) settings, $(@($security.rules).Count) rules of the security record"
if ($Check) {
    $stale = New-Object System.Collections.Generic.List[string]
    foreach ($path in $written.Keys) {
        $full = Join-Path $docsFolder ($path -replace '/', '\')
        $current = if (Test-Path -LiteralPath $full) { [IO.File]::ReadAllText($full) } else { '' }
        # Line endings aside: the checkout's are native, LF on CI.
        if (($current -replace "`r`n", "`n") -cne ($written[$path] -replace "`r`n", "`n")) { $stale.Add("docs/axKit/$path is not what docs/axKit/capabilities.json and the command inventory give.") }
    }
    foreach ($file in $left) { $stale.Add("docs/axKit/capabilities/$($file.Name) is the page of no app of the inventory.") }
    if ($stale.Count -gt 0) {
        foreach ($one in $stale) { Write-Host $one }
        Write-Host 'Run tools\capabilities.ps1 and commit the pages.'
        exit 1
    }

    Write-Host "docs/axKit/capabilities.md and docs/axKit/capabilities are current: $summary."
    exit 0
}

if (-not (Test-Path $pagesFolder)) { [void](New-Item -ItemType Directory -Path $pagesFolder) }
foreach ($path in $written.Keys) {
    [IO.File]::WriteAllText((Join-Path $docsFolder ($path -replace '/', '\')), $written[$path], (New-Object System.Text.UTF8Encoding($false)))
}
foreach ($file in $left) {
    Remove-Item -LiteralPath $file.FullName -Confirm:$false
    Write-Host "Removed docs/axKit/capabilities/$($file.Name), the page of no app of the inventory."
}
Write-Host "Wrote docs/axKit/capabilities.md and docs/axKit/capabilities: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
