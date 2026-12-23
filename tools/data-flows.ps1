<#
.SYNOPSIS
Writes docs\axKit\data-flows.md, the page of where every app's data flows, and each app's own page
docs\<app>\data-flow.md, from docs\axKit\data-map.json, docs\axKit\data-flows.json and the targets of
tools\outside-calls.ps1; or checks that the pages are current (-Check).

.DESCRIPTION
The sources (docs\axKit\road-to-6.1.md stage 2 point 3a): what each app writes is the apps of each place of
docs\axKit\data-map.json; what each app reaches outside its own process is the apps of each target of
docs\axKit\data-flows.json, with when, by the keys of the table $targets of tools\outside-calls.ps1, whose own lines
(what the target is, where, how it is reached, what it reaches in turn) are read here off the script by PowerShell's
parser, never copied. "every app" is the shared code every window carries (src\AxKit, src\AxKit.Core,
src\AxKit.Forms). The apps and their order are Dispatch.Apps (tools\apps.ps1).

The bundle's page gives, for each app, what it writes and reaches listed by its name, then each place and
each target with its apps. Each app's page gives its own places and targets in full and names what it has as every
app does; an app with nothing of its own says so. axChatLocal's own page, docs\axChatLocal\data-flow.md, is written
by tools\data-flow.ps1 from its own file and is not written here; the bundle's page points to it. Every page ends
with the same lists as a picture for sighted readers, a Mermaid flowchart as text, which GitHub draws.

Each target names the rules of docs\axKit\security.json that guard it (guards), which the pages give beside it.

The script holds the file to the script's table (the same keys), to the apps (names of Dispatch.Apps or every
app) and to the security record (at least one guard a target, each an id of docs\axKit\security.json). What the code must hold to the files (a write in an app's own folders names a place that lists the app or every
app, an outside call there a target that lists the app by name, and an app is listed only where it writes or reaches
it) is tests\AxKit.Tests\DataFlowsTests.cs.

-Check writes nothing and exits with 1 when a page on disk is not what the files give, or when the file does not
hold; then correct the file, run the script without -Check and commit the pages. tools\pages.ps1 runs it with the
other pages. The script stays ASCII.

.EXAMPLE
  .\tools\data-flows.ps1          write the pages
  .\tools\data-flows.ps1 -Check   say whether they are current

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\data-flows.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\apps.ps1')
$utf8 = New-Object System.Text.UTF8Encoding($false)
$map = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\data-map.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$flows = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\data-flows.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$security = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\security.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$ruleIds = @($security.rules | ForEach-Object { $_.id })
$appList = @(Get-AxKitApps $root)
$everyApp = 'every app'
# The app whose page another script writes (tools\data-flow.ps1), from its own file.
$ownPage = 'axChatLocal'

# The table $targets of tools\outside-calls.ps1, read by the parser: a literal of strings, which SafeGetValue gives
# without running the script.
$scriptPath = Join-Path $root 'tools\outside-calls.ps1'
$tokens = $null
$parseErrors = $null
$scriptAst = [System.Management.Automation.Language.Parser]::ParseFile($scriptPath, [ref]$tokens, [ref]$parseErrors)
$assignment = $scriptAst.Find({
    param($node)
    $node -is [System.Management.Automation.Language.AssignmentStatementAst] -and $node.Left.Extent.Text -eq '$targets'
}, $true)
if ($null -eq $assignment) { throw 'The table $targets was not found in tools\outside-calls.ps1.' }
$scriptTargets = @($assignment.Right.Expression.SafeGetValue())
$scriptByKey = @{}
foreach ($target in $scriptTargets) { $scriptByKey[$target.Key] = $target }

$problems = New-Object System.Collections.Generic.List[string]
$appNames = @($appList | ForEach-Object { $_.Name })
$fileKeys = @($flows.targets | ForEach-Object { $_.key })
foreach ($target in $flows.targets) {
    if (-not $scriptByKey.ContainsKey($target.key)) { $problems.Add("'$($target.key)' is no target of the table `$targets in tools\outside-calls.ps1.") }
    foreach ($app in @($target.apps)) {
        if ($app -ne $everyApp -and $appNames -cnotcontains $app) { $problems.Add("'$($target.key)' names '$app', which is no app of Dispatch.Apps and not 'every app'.") }
    }
    if (@($target.guards).Count -eq 0) { $problems.Add("'$($target.key)' has no guards: name the rules of docs\axKit\security.json that guard it.") }
    foreach ($guard in @($target.guards)) {
        if ($ruleIds -cnotcontains $guard) { $problems.Add("'$($target.key)' is guarded by '$guard', which is no rule of docs\axKit\security.json.") }
    }
}
foreach ($target in $scriptTargets) {
    if ($fileKeys -cnotcontains $target.Key) { $problems.Add("'$($target.Key)' of tools\outside-calls.ps1 is no target of docs\axKit\data-flows.json.") }
}
if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "data-flows: $_" }
    Write-Host "docs/axKit/data-flows.json does not hold: $($problems.Count) line(s) above to correct."
    exit 1
}

# The text of one of a target's lines in the script (What, Where, How, What it reaches); empty when it has none.
function Get-TargetLine($scriptTarget, [string]$label) {
    foreach ($pair in $scriptTarget.Lines) {
        if ($pair[0] -eq $label) { return [string]$pair[1] }
    }
    return ''
}

# A text as one cell of a table: a bar would end the cell.
function Format-Cell([string]$text) {
    return $text.Replace('|', '\|')
}

# The places or targets that list a name: an app's name, or every app.
function Get-PlacesOf([string]$name) { return @($map.places | Where-Object { @($_.apps) -ccontains $name }) }
function Get-TargetsOf([string]$name) { return @($flows.targets | Where-Object { @($_.apps) -ccontains $name }) }

# A list of names with commas and a last "and".
function Join-Names([string[]]$names) {
    if ($names.Count -le 1) { return ($names -join '') }
    return (($names[0..($names.Count - 2)]) -join ', ') + ' and ' + $names[$names.Count - 1]
}

$everyPlaces = @(Get-PlacesOf $everyApp)
$everyTargets = @(Get-TargetsOf $everyApp)

# A text inside a node of the picture: a double quote would end the node's text.
function Format-Label([string]$text) {
    return $text.Replace('"', "'")
}

# The lists of a page once more as a picture for sighted readers: one Mermaid flowchart, text in the file, which
# GitHub draws; axKit takes no package for it. It stands last on its page, under a heading that says what it is, so
# that a screen reader's user can leave the page there. $edges are the flowchart's own lines, made by the caller.
function Get-Picture([string[]]$edges) {
    $out = New-Object System.Collections.Generic.List[string]
    $out.Add('')
    $out.Add('## The same as a picture')
    $out.Add('')
    $out.Add('For sighted readers: a Mermaid flowchart of the lists above, which GitHub draws. It says nothing the lists do not')
    $out.Add('say. A box with round ends is something reached outside axKit, a drum a place written.')
    $out.Add('')
    $out.Add('```mermaid')
    $out.Add('flowchart LR')
    foreach ($edge in $edges) { $out.Add("    $edge") }
    $out.Add('```')
    return $out
}

# The page of one app, as its lines. What every app has is named at the end, but for what the page gives in full
# already because the app is listed by name beside every app.
function Get-AppPage($app) {
    $name = $app.Name
    $everyPlaceNames = Join-Names @($everyPlaces | Where-Object { @($_.apps) -cnotcontains $name } | ForEach-Object { $_.id })
    $everyTargetNames = Join-Names @($everyTargets | Where-Object { @($_.apps) -cnotcontains $name } | ForEach-Object { "$($_.key) ($($scriptByKey[$_.key].Kind))" })
    $out = New-Object System.Collections.Generic.List[string]
    $out.Add("# Where $name's data flows")
    $out.Add('')
    $out.Add('Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json`, `docs/axKit/data-flows.json` and the targets of')
    $out.Add('`tools/outside-calls.ps1`; never edit it by hand. `tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a')
    $out.Add("write in $name's own folders names a place that lists $name or every app, and an outside call there a target that")
    $out.Add("lists $name by name. Every app is the shared code every window carries. The whole bundle: ``docs/axKit/data-flows.md``;")
    $out.Add('every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`.')
    $out.Add('')
    $out.Add("## What $name writes")
    $out.Add('')
    $places = @(Get-PlacesOf $name)
    if ($places.Count -eq 0) {
        $out.Add("$name writes nothing of its own: only what every app writes, $everyPlaceNames.")
    } else {
        foreach ($place in $places) {
            $kind = @($map.kinds | Where-Object { $_.id -eq $place.kind })[0]
            $out.Add("### $($place.id)")
            $out.Add('')
            $out.Add("- What: $($place.what)")
            $out.Add("- Where: $($place.path)")
            $out.Add("- Kind: $($place.kind), $($kind.what).")
            $out.Add("- Personal: $($place.personal).")
            $out.Add("- Protection: $($place.protection).")
            $out.Add("- Kept: $($place.kept).")
            $others = @(@($place.apps) | Where-Object { $_ -cne $name })
            if ($others.Count -gt 0) { $out.Add("- Also written by: $(Join-Names $others).") }
            $out.Add('')
        }
        $out.Add("Besides, $name writes what every app writes: $everyPlaceNames.")
    }

    $out.Add('')
    $out.Add("## What $name reaches outside itself")
    $out.Add('')
    $targets = @(Get-TargetsOf $name)
    if ($targets.Count -eq 0) {
        $out.Add("$name reaches nothing outside itself of its own: no network request, program or pipe but what every app reaches, $everyTargetNames.")
    } else {
        foreach ($target in $targets) {
            $line = $scriptByKey[$target.key]
            $out.Add("### $($target.key)")
            $out.Add('')
            $out.Add("- Kind: $($line.Kind).")
            foreach ($label in 'What', 'Where', 'How', 'What it reaches') {
                $text = Get-TargetLine $line $label
                if ($text) { $out.Add("- ${label}: $text") }
            }
            $out.Add("- When: $($target.when)")
            $out.Add("- Guarded by: $(Join-Names @($target.guards)) (docs/axKit/security.md).")
            $others = @(@($target.apps) | Where-Object { $_ -cne $name })
            if ($others.Count -gt 0) { $out.Add("- Also reached by: $(Join-Names $others).") }
            $out.Add('')
        }
        $out.Add("Besides, $name reaches what every app reaches: $everyTargetNames.")
    }

    $edges = New-Object System.Collections.Generic.List[string]
    $edges.Add("app[""$(Format-Label $name)""]")
    $number = 0
    foreach ($place in $places) {
        $number++
        $edges.Add("app -->|writes| p$number[(""$(Format-Label $place.id)"")]")
    }
    $number = 0
    foreach ($target in $targets) {
        $number++
        $edges.Add("app -->|reaches| t$number([""$(Format-Label "$($target.key), $($scriptByKey[$target.key].Kind)")""])")
    }
    $edges.Add("app -->|writes| pe[(""what every app writes: $($everyPlaces.Count) places"")]")
    $edges.Add("app -->|reaches| te([""what every app reaches: $($everyTargets.Count) targets""])")
    foreach ($line in (Get-Picture $edges)) { $out.Add($line) }

    return $out
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Where every app''s data flows')
$lines.Add('')
$lines.Add('Written by `tools/data-flows.ps1` from `docs/axKit/data-map.json` (what each app writes), `docs/axKit/data-flows.json`')
$lines.Add('(what each app reaches outside itself, and when) and the targets of `tools/outside-calls.ps1`; never edit it by hand.')
$lines.Add('`tests/AxKit.Tests/DataFlowsTests` holds the code to the files: a write in an app''s own folders names a place that lists')
$lines.Add('that app or every app, an outside call there a target that lists that app by name, and an app is listed only where its')
$lines.Add('folders or the shared folders write or reach it. Every app is the shared code every window carries (`src/AxKit`,')
$lines.Add('`src/AxKit.Core`, `src/AxKit.Forms`).')
$lines.Add('Every place in full: `docs/axKit/data-map.md`; every call in full: `docs/axKit/outside-calls.md`. A fault of privacy or')
$lines.Add('security is looked for here first: what an app writes or reaches that its purpose does not explain.')
$lines.Add('')
$lines.Add("Today: $(@($map.places).Count) places written and $(@($flows.targets).Count) targets reached, by $($appList.Count) apps.")
$lines.Add('')
$lines.Add('## What every app writes and reaches')
$lines.Add('')
$lines.Add('Writes:')
$lines.Add('')
foreach ($place in $everyPlaces) {
    $lines.Add("- $($place.id), $($place.kind); personal: $($place.personal).")
}
$lines.Add('')
$lines.Add('Reaches:')
$lines.Add('')
foreach ($target in $everyTargets) {
    $lines.Add("- $($target.key), $($scriptByKey[$target.key].Kind): $($target.when)")
}

foreach ($app in $appList) {
    $name = $app.Name
    $lines.Add('')
    $lines.Add("## $name")
    $lines.Add('')
    if ($name -eq $ownPage) {
        $lines.Add("Its own page: ``docs/$name/data-flow.md``, written by ``tools/data-flow.ps1`` from ``docs/$name/data-flow.json``.")
    } else {
        $lines.Add("Its own page: ``docs/$name/data-flow.md``.")
    }
    $lines.Add('')
    $places = @(Get-PlacesOf $name)
    if ($places.Count -eq 0) {
        $lines.Add('Writes nothing listed by its name: only what every app writes.')
    } else {
        $lines.Add('Writes, listed by its name (and what every app writes):')
        $lines.Add('')
        foreach ($place in $places) { $lines.Add("- $($place.id), $($place.kind); personal: $($place.personal).") }
    }
    $lines.Add('')
    $targets = @(Get-TargetsOf $name)
    if ($targets.Count -eq 0) {
        $lines.Add('Reaches nothing listed by its name: only what every app reaches.')
    } else {
        $lines.Add('Reaches, listed by its name (and what every app reaches):')
        $lines.Add('')
        foreach ($target in $targets) { $lines.Add("- $($target.key), $($scriptByKey[$target.key].Kind): $($target.when)") }
    }
}

$lines.Add('')
$lines.Add('## Each place and its apps')
$lines.Add('')
$lines.Add('| Place | Kind | Apps | Personal |')
$lines.Add('| --- | --- | --- | --- |')
foreach ($place in $map.places) {
    $lines.Add("| $($place.id) | $($place.kind) | $(Format-Cell (@($place.apps) -join ', ')) | $(Format-Cell $place.personal) |")
}
$lines.Add('')
$lines.Add('## Each target and its apps')
$lines.Add('')
$lines.Add('The rules that guard each flow are those of `docs/axKit/security.json`, each with its reason in `docs/axKit/security.md`.')
$lines.Add('')
$lines.Add('| Target | Kind | Apps | When | Guarded by |')
$lines.Add('| --- | --- | --- | --- | --- |')
foreach ($target in $flows.targets) {
    $lines.Add("| $($target.key) | $($scriptByKey[$target.key].Kind) | $(Format-Cell (@($target.apps) -join ', ')) | $(Format-Cell $target.when) | $(Format-Cell (@($target.guards) -join ', ')) |")
}

# The bundle's picture: every app as one box, each app that is listed by its name as a box of its own, and an arrow
# to each place and target that lists it.
$boxes = @{ $everyApp = 'all' }
$edges = New-Object System.Collections.Generic.List[string]
$edges.Add("all[""every app""]")
$number = 0
foreach ($app in $appList) {
    $number++
    $boxes[$app.Name] = "a$number"
    if (@(Get-PlacesOf $app.Name).Count + @(Get-TargetsOf $app.Name).Count -gt 0) { $edges.Add("a$number[""$(Format-Label $app.Name)""]") }
}
$number = 0
foreach ($place in $map.places) {
    $number++
    $edges.Add("p$number[(""$(Format-Label $place.id)"")]")
    foreach ($app in @($place.apps)) { $edges.Add("$($boxes[$app]) -->|writes| p$number") }
}
$number = 0
foreach ($target in $flows.targets) {
    $number++
    $edges.Add("t$number([""$(Format-Label "$($target.key), $($scriptByKey[$target.key].Kind)")""])")
    foreach ($app in @($target.apps)) { $edges.Add("$($boxes[$app]) -->|reaches| t$number") }
}
foreach ($line in (Get-Picture $edges)) { $lines.Add($line) }

# Every page: its path from the root and its text.
$pages = New-Object System.Collections.Generic.List[object]
$pages.Add([pscustomobject]@{ Path = 'docs/axKit/data-flows.md'; Text = (($lines -join "`r`n") + "`r`n") })
foreach ($app in $appList) {
    if ($app.Name -eq $ownPage) { continue }
    $pages.Add([pscustomobject]@{ Path = "docs/$($app.Name)/data-flow.md"; Text = (((Get-AppPage $app) -join "`r`n") + "`r`n") })
}

$summary = "$($pages.Count) pages, $(@($map.places).Count) places and $(@($flows.targets).Count) targets"
if ($Check) {
    $stale = New-Object System.Collections.Generic.List[string]
    foreach ($page in $pages) {
        $full = Join-Path $root ($page.Path -replace '/', '\')
        $current = if (Test-Path -LiteralPath $full) { [IO.File]::ReadAllText($full) } else { '' }
        # Line endings aside: the checkout's are native, LF on CI.
        if (($current -replace "`r`n", "`n") -cne ($page.Text -replace "`r`n", "`n")) { $stale.Add($page.Path) }
    }
    if ($stale.Count -gt 0) {
        Write-Host "Not what docs/axKit/data-map.json and docs/axKit/data-flows.json give: $($stale -join ', '). Run tools\data-flows.ps1 and commit the pages."
        exit 1
    }

    Write-Host "docs/axKit/data-flows.md and each app's data-flow.md are current: $summary."
    exit 0
}

foreach ($page in $pages) {
    [IO.File]::WriteAllText((Join-Path $root ($page.Path -replace '/', '\')), $page.Text, $utf8)
}
Write-Host "Wrote docs/axKit/data-flows.md and each app's data-flow.md: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
