<#
.SYNOPSIS
Writes docs\why\benchmark.json and docs\why\benchmark.md, the benchmark: for each task of docs\axKit\computer-tasks.json
how far axKit gets (a level) and, where a path is written, its keys, announcements, words and estimated time; or
checks that both are current (-Check), or prints one task's row (-Task <id>).

.DESCRIPTION
The benchmark is run as a challenge for self-driving cars is run: a fixed course (the tasks), fixed rules of a run (the
keyboard and a screen reader alone), and a result anyone can read. It joins four files and writes nothing by hand:

  docs\axKit\benchmark.json        what a person writes: the three numbers of the estimate, the six levels, the rules of
                                   a run, axKit's path for each task it reaches in whole or in part (goals by workflow
                                   and goal), the times by sight read from the tasks' sentences, the runs of a person
  docs\axKit\computer-tasks.json   the tasks, their categories and how far axKit reaches each
  docs\axKit\goal-counts.json      each goal's keys, announcements and words, counted from its window script by
                                   tools\AxAutomate (tools\graph-check.ps1 writes it)
  docs\axKit\workflow-record.json  each goal's last recorded result

The estimate is the data's formula: seconds = keys x secondsPerKey + announcements x secondsToTakeIn + words x 60 /
wordsPerMinute; the numbers are read from benchmark.json and held nowhere else. The level a script may give: 0 for a
task not reached yet; 1 for a task reached in part (with a path its counts are shown for the part); 2 for a task
reached with no path; 3 for a path whose goals are all counted; 4 when every goal of the path also passed in every tier
of its last recorded run. Level 5 is a person's run and never written by a script.

The page is for a person who reads by speech and for the web: short labelled lines under one heading per task, no
table of columns, relative links. The script also holds the data: a path's task is one of the tasks and is reached in
whole or in part, every goal of a path is in goal-counts.json, the levels are the closed six, the numbers are positive.
tests\AxKit.Tests\BenchmarkTests.cs holds the rest.

-Check writes nothing and exits with 1 when either file is not what the data gives, or when the data does not hold;
then run the script without it and commit both. -Task prints the row of one task and writes nothing. tools\pages.ps1
runs the script with the other pages, after tools\graph-check.ps1. The script stays ASCII.

.EXAMPLE
  .\tools\benchmark.ps1              write the table and the page
  .\tools\benchmark.ps1 -Check       say whether both are current
  .\tools\benchmark.ps1 -Task B.2.1  print one task's row

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\benchmark.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check, [string]$Task)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')

function Read-Json([string]$relative) {
    return [IO.File]::ReadAllText((Join-Path $root $relative), [Text.Encoding]::UTF8) | ConvertFrom-Json
}

$bench = Read-Json 'docs\axKit\benchmark.json'
$tasksData = Read-Json 'docs\axKit\computer-tasks.json'
$counts = Read-Json 'docs\axKit\goal-counts.json'
$record = Read-Json 'docs\axKit\workflow-record.json'
$tablePath = Join-Path $root 'docs\why\benchmark.json'
$pagePath = Join-Path $root 'docs\why\benchmark.md'
$culture = [Globalization.CultureInfo]::InvariantCulture

function New-Ordinal { return New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal) }
function Get-GoalKey([string]$workflow, [string]$goal) { return $workflow + "`n" + $goal }

# The goals as goal-counts.json and the record hold them, by workflow and goal.
$counted = New-Ordinal
foreach ($goal in @($counts.goals)) {
    $key = Get-GoalKey $goal.workflow $goal.goal
    if (-not $counted.ContainsKey($key)) { $counted[$key] = $goal }
}
$recorded = New-Ordinal
foreach ($goal in @($record.goals)) {
    $key = Get-GoalKey $goal.workflow $goal.goal
    if (-not $recorded.ContainsKey($key)) { $recorded[$key] = $goal }
}

$problems = New-Object System.Collections.Generic.List[string]
$byId = New-Ordinal
foreach ($item in @($tasksData.tasks)) { $byId[[string]$item.id] = $item }

# The three numbers, each positive.
$numbers = @{}
foreach ($name in 'secondsPerKey', 'secondsToTakeIn', 'wordsPerMinute') {
    $value = 0.0
    if ($bench.parameters.PSObject.Properties.Name -cnotcontains $name) { $problems.Add("parameters has no $name.") }
    else { $value = [double]$bench.parameters.$name.value }
    if ($value -le 0) { $problems.Add("parameters.$name is not a positive number.") }
    $numbers[$name] = $value
}

# The six levels, 0 to 5, each with a name and a sentence.
$levels = @($bench.levels)
$levelNumbers = @($levels | ForEach-Object { [int]$_.number }) -join ','
if ($levelNumbers -cne '0,1,2,3,4,5') { $problems.Add("levels are not the closed six, 0 to 5 in order: $levelNumbers.") }
foreach ($level in $levels) {
    if (-not ([string]$level.name).Trim() -or -not ([string]$level.what).Trim()) { $problems.Add("level $($level.number) lacks its name or its sentence.") }
}
$levelName = @{}
foreach ($level in $levels) { $levelName[[int]$level.number] = [string]$level.name }

# The paths: each task once, reached in whole or in part, every goal counted.
$paths = New-Ordinal
foreach ($path in @($bench.paths)) {
    $id = [string]$path.task
    if ($paths.ContainsKey($id)) { $problems.Add("'$id' has two paths."); continue }
    $paths[$id] = $path
    if (-not $byId.ContainsKey($id)) { $problems.Add("the path of '$id' names no task of computer-tasks.json."); continue }
    $reach = [string]$byId[$id].axKit.reach
    if ($reach -ceq 'not yet') { $problems.Add("'$id' has a path and is not reached yet.") }
    if ($reach -ceq 'in part' -and -not ([string]$path.covers).Trim()) { $problems.Add("'$id' is reached in part and its path has no covers sentence.") }
    foreach ($goal in @($path.goals)) {
        if (-not $counted.ContainsKey((Get-GoalKey $goal.workflow $goal.goal))) {
            $problems.Add("the path of '$id' names the goal '$($goal.goal)' of '$($goal.workflow)', which goal-counts.json does not hold.")
        }
    }
}

$bySight = New-Ordinal
foreach ($time in @($bench.bySightSeconds)) {
    $id = [string]$time.task
    if (-not $byId.ContainsKey($id)) { $problems.Add("bySightSeconds names '$id', no task of computer-tasks.json.") }
    if ([double]$time.low -le 0 -or [double]$time.low -gt [double]$time.high) { $problems.Add("bySightSeconds of '$id' is not a low and a high above 0.") }
    $bySight[$id] = $time
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "benchmark: $_" }
    Write-Host "docs/axKit/benchmark.json does not hold: $($problems.Count) line(s) above to correct."
    exit 1
}

function Format-Number([double]$value, [string]$format) { return $value.ToString($format, $culture) }
function Get-Rounded([double]$value, [int]$digits) { return [math]::Round($value, $digits, [MidpointRounding]::AwayFromZero) }

function ConvertTo-JsonText([string]$text) {
    $built = New-Object System.Text.StringBuilder
    [void]$built.Append('"')
    foreach ($character in $text.ToCharArray()) {
        switch ($character) {
            '"' { [void]$built.Append('\"') }
            '\' { [void]$built.Append('\\') }
            default {
                if ([int]$character -lt 32) { [void]$built.Append(('\u{0:x4}' -f [int]$character)) }
                else { [void]$built.Append($character) }
            }
        }
    }
    [void]$built.Append('"')
    return $built.ToString()
}

function Get-App([string]$script) {
    $rest = $script -replace '^tests/scripts/', ''
    $folder = $rest.Split('/')[0]
    if ($folder -ceq 'mcp') { return 'axKit Tools' }
    return $folder
}

# Every tier of the goal's last recorded run passed, and it has one.
function Test-Passed([string]$key) {
    if (-not $recorded.ContainsKey($key)) { return $false }
    $tiers = @($recorded[$key].tiers.PSObject.Properties)
    if ($tiers.Count -eq 0) { return $false }
    foreach ($tier in $tiers) {
        if ([string]$tier.Value.last.result -cne 'passed') { return $false }
    }
    return $true
}

# One row of the table for each task: its level and, with a path, the path's counts and its estimate.
$rows = New-Object System.Collections.Generic.List[object]
foreach ($item in @($tasksData.tasks)) {
    $id = [string]$item.id
    $reach = [string]$item.axKit.reach
    $row = [ordered]@{ id = $id; category = [string]$item.category; title = [string]$item.title; reach = $reach; level = 0 }
    $goals = @()
    if ($paths.ContainsKey($id)) { $goals = @($paths[$id].goals | Where-Object { $_ }) }
    if ($goals.Count -gt 0) {
        $list = New-Object System.Collections.Generic.List[object]
        $keys = 0; $announcements = 0; $words = 0; $allPassed = $true
        foreach ($goal in $goals) {
            $key = Get-GoalKey $goal.workflow $goal.goal
            $count = $counted[$key]
            $passed = Test-Passed $key
            if (-not $passed) { $allPassed = $false }
            $keys += [int]$count.keys; $announcements += [int]$count.announcements; $words += [int]$count.words
            $list.Add([ordered]@{ app = (Get-App $count.script); workflow = [string]$goal.workflow; goal = [string]$goal.goal; keys = [int]$count.keys; announcements = [int]$count.announcements; words = [int]$count.words; passed = $passed })
        }
        $seconds = $keys * $numbers.secondsPerKey + $announcements * $numbers.secondsToTakeIn + $words * 60 / $numbers.wordsPerMinute
        $row.goals = $list
        $row.keys = $keys; $row.announcements = $announcements; $row.words = $words
        $row.seconds = Get-Rounded $seconds 1
        if (([string]$paths[$id].covers).Trim()) { $row.part = [string]$paths[$id].covers }
        $row.allPassed = $allPassed
    }
    if ($reach -ceq 'in part') { $row.level = 1 }
    elseif ($reach -ceq 'reaches') {
        if ($goals.Count -eq 0) { $row.level = 2 }
        elseif ($row.allPassed) { $row.level = 4 }
        else { $row.level = 3 }
    }
    if ($bySight.ContainsKey($id)) {
        $time = $bySight[$id]
        $row.bySightSeconds = [ordered]@{ low = [double]$time.low; high = [double]$time.high }
        if ($row.Contains('seconds')) {
            $row.ratio = [ordered]@{ low = (Get-Rounded ($row.seconds / [double]$time.high) 2); high = (Get-Rounded ($row.seconds / [double]$time.low) 2) }
        }
    }
    $rows.Add($row)
}

# A row as one line of JSON, its fields in one order.
function ConvertTo-RowLine($row) {
    $parts = New-Object System.Collections.Generic.List[string]
    $parts.Add('"id": ' + (ConvertTo-JsonText $row.id))
    $parts.Add('"category": ' + (ConvertTo-JsonText $row.category))
    $parts.Add('"title": ' + (ConvertTo-JsonText $row.title))
    $parts.Add('"level": ' + $row.level)
    if ($row.Contains('goals')) {
        if ($row.Contains('part')) { $parts.Add('"part": ' + (ConvertTo-JsonText $row.part)) }
        $goalTexts = @($row.goals | ForEach-Object {
            '{"app": ' + (ConvertTo-JsonText $_.app) + ', "workflow": ' + (ConvertTo-JsonText $_.workflow) + ', "goal": ' + (ConvertTo-JsonText $_.goal) +
            ', "keys": ' + $_.keys + ', "announcements": ' + $_.announcements + ', "words": ' + $_.words + ', "passed": ' + ([string]$_.passed).ToLowerInvariant() + '}'
        })
        $parts.Add('"goals": [' + ($goalTexts -join ', ') + ']')
        $parts.Add('"keys": ' + $row.keys)
        $parts.Add('"announcements": ' + $row.announcements)
        $parts.Add('"words": ' + $row.words)
        $parts.Add('"seconds": ' + (Format-Number $row.seconds '0.0'))
    }
    if ($row.Contains('bySightSeconds')) {
        $parts.Add('"bySightSeconds": {"low": ' + (Format-Number $row.bySightSeconds.low '0.##') + ', "high": ' + (Format-Number $row.bySightSeconds.high '0.##') + '}')
        if ($row.Contains('ratio')) {
            $parts.Add('"ratio": {"low": ' + (Format-Number $row.ratio.low '0.00') + ', "high": ' + (Format-Number $row.ratio.high '0.00') + '}')
        }
    }
    return '{' + ($parts -join ', ') + '}'
}

if ($Task) {
    $found = @($rows | Where-Object { $_.id -ceq $Task })
    if ($found.Count -eq 0) {
        Write-Host "No task has the id '$Task' in docs/axKit/computer-tasks.json."
        exit 1
    }
    Write-Host (ConvertTo-RowLine $found[0])
    exit 0
}

# The score: how many tasks at each level.
$score = @($levels | ForEach-Object {
    $number = [int]$_.number
    [ordered]@{ number = $number; name = [string]$_.name; what = [string]$_.what; tasks = @($rows | Where-Object { $_.level -eq $number }).Count }
})

# The table.
$json = New-Object System.Collections.Generic.List[string]
$json.Add('{')
$json.Add('  "format": "axkit-benchmark-table 1",')
$json.Add('  "about": "Written by tools/benchmark.ps1 from docs/axKit/benchmark.json, docs/axKit/computer-tasks.json, docs/axKit/goal-counts.json and docs/axKit/workflow-record.json, never by hand. One row a task: its level and, where axKit has a path, the path''s goals, keys, announcements, words (a lower bound) and estimated seconds; where the task''s sentence by sight states a time, that time and the ratio of the estimate to it.",')
$json.Add('  "formula": ' + (ConvertTo-JsonText ([string]$bench.formula)) + ',')
$json.Add('  "parameters": {"secondsPerKey": ' + (Format-Number $numbers.secondsPerKey '0.###') + ', "secondsToTakeIn": ' + (Format-Number $numbers.secondsToTakeIn '0.###') + ', "wordsPerMinute": ' + (Format-Number $numbers.wordsPerMinute '0.###') + '},')
$json.Add('  "parametersConfirmed": ' + ([string][bool]$bench.parametersConfirmed).ToLowerInvariant() + ',')
$json.Add('  "levelsConfirmed": ' + ([string][bool]$bench.levelsConfirmed).ToLowerInvariant() + ',')
$scoreTexts = @($score | ForEach-Object { '{"level": ' + $_.number + ', "name": ' + (ConvertTo-JsonText $_.name) + ', "tasks": ' + $_.tasks + '}' })
$json.Add('  "score": [' + ($scoreTexts -join ', ') + '],')
$json.Add('  "tasks": [')
for ($index = 0; $index -lt $rows.Count; $index++) {
    $end = if ($index -lt $rows.Count - 1) { ',' } else { '' }
    $json.Add('    ' + (ConvertTo-RowLine $rows[$index]) + $end)
}
$json.Add('  ]')
$json.Add('}')
$tableText = ($json -join "`r`n") + "`r`n"

# The page.
function Format-Count([int]$count, [string]$one, [string]$many) {
    if ($count -eq 1) { return "1 $one" }
    return "$count $many"
}

function Format-Seconds([double]$seconds) {
    $whole = Get-Rounded $seconds 0
    if ($whole -lt 1) { return 'under a second' }
    if ($whole -eq 1) { return 'about 1 second' }
    return "about $(Format-Number $whole '0') seconds"
}

function Format-Span($time) {
    if ([double]$time.low -eq [double]$time.high) { return "about $(Format-Number $time.low '0.##') seconds" }
    return "$(Format-Number $time.low '0.##') to $(Format-Number $time.high '0.##') seconds"
}

function Get-Missing($row, $item) {
    switch ($row.level) {
        0 { return 'No app of axKit does this task or a part of it yet.' }
        1 { return [string]$item.axKit.how }
        2 { return 'A path written as goals: the specification states the task, and no window script walks it.' }
        3 { return 'A pass of every goal on the path in its last recorded run (level 4), and a timed run by a person (level 5).' }
        default { return 'A timed run by a person (level 5).' }
    }
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# The benchmark: how far a tool gets, and what it costs')
$lines.Add('')
$lines.Add('Written by `tools/benchmark.ps1` from [`docs/axKit/benchmark.json`](../axKit/benchmark.json), [the tasks](../axKit/computer-tasks.json), [the counts of each goal](../axKit/goal-counts.json) and [the record of the window checks](../axKit/workflow-record.json), never by hand. The same rows for a program: [`benchmark.json`](benchmark.json).')
$lines.Add('')
$lines.Add('1. The course is a fixed list of tasks: [a list of the computing tasks of academic work, by a blind screen reader user](tasks.md).')
$lines.Add('2. A run is one tool doing one task with the keyboard and a screen reader alone.')
$lines.Add('3. The result of a run is a level, from 0 (no path) to 5 (done by a person and timed). Where the path is written, its cost is counted: keys pressed, announcements heard, words heard, and a time estimated from those three.')
$lines.Add('4. axKit is the first entrant. It is measured from its own window scripts, the [workflows](../axKit/workflows.md) that are run against its windows.')
$lines.Add("5. Most rows say no path yet: axKit reaches $(@($rows | Where-Object { $_.level -ge 2 }).Count) of the $($rows.Count) tasks and $(@($rows | Where-Object { $_.level -eq 1 }).Count) in part.")
$lines.Add('')
if ($bench.parametersConfirmed -and $bench.levelsConfirmed) {
    $lines.Add('The three numbers of the estimate and the six levels are confirmed by the maintainer.')
} elseif ($bench.parametersConfirmed) {
    $lines.Add('The three numbers of the estimate are confirmed by the maintainer. The six levels are a first proposal, not yet confirmed by him.')
} else {
    $lines.Add('The three numbers of the estimate and the six levels are a first proposal, not yet confirmed by the maintainer.')
}
$lines.Add('')
$lines.Add('## The rules of a run')
$lines.Add('')
$ruleNumber = 0
foreach ($rule in @($bench.rules)) {
    $ruleNumber++
    $lines.Add("$ruleNumber. $rule")
}
$lines.Add('')
$lines.Add('## The estimate of time')
$lines.Add('')
$lines.Add("The formula: $($bench.formula).")
$lines.Add('')
foreach ($name in 'secondsPerKey', 'secondsToTakeIn', 'wordsPerMinute') {
    $parameter = $bench.parameters.$name
    $lines.Add("- $($name): $(Format-Number $numbers[$name] '0.###') $($parameter.unit). $($parameter.source)")
}
$lines.Add('')
$lines.Add('- The keys, the announcements and the words of each goal are counted from its window script by `tools/AxAutomate`, never by hand. A wait, a step that only prepares or checks, and the sample text a goal types before its first command count no key.')
$lines.Add('- The words are a lower bound. The record of the window checks keeps results, not speech, so the words counted are those axKit''s own window is expected to say. A screen reader adds the kind of control, the position in a list, and the rest of a sentence a script expects only the start of.')
$lines.Add('- The cost counted here comes from how current screen readers present a screen: one synthetic voice, one item at a time. See [One voice at a time](one-channel.md).')
$lines.Add('')
$lines.Add('## The score')
$lines.Add('')
foreach ($entry in $score) {
    $lines.Add("- Level $($entry.number), $($entry.name): $(Format-Count $entry.tasks 'task' 'tasks'). $($entry.what)")
}
$personRuns = @($bench.personRuns | Where-Object { $_ }).Count
$lines.Add('')
$lines.Add("Runs by a person: $(if ($personRuns -eq 0) { 'none yet' } else { $personRuns }).")

foreach ($category in @($tasksData.categories)) {
    $ofCategory = @($rows | Where-Object { $_.category -ceq [string]$category.id })
    $withPath = @($ofCategory | Where-Object { $_.Contains('goals') })
    $withoutPath = @($ofCategory | Where-Object { -not $_.Contains('goals') })
    $lines.Add('')
    $lines.Add("## $($category.id). $($category.title)")
    $lines.Add('')
    $lines.Add("$(Format-Count $ofCategory.Count 'task' 'tasks'), $($withPath.Count) with a path.")
    foreach ($row in @($withPath) + @($withoutPath)) {
        $item = $byId[$row.id]
        $lines.Add('')
        $lines.Add("### $($row.id): $($row.title)")
        $lines.Add('')
        $lines.Add("- Level: $($row.level), $($levelName[[int]$row.level]).")
        if ($row.Contains('goals')) {
            $steps = @($row.goals | ForEach-Object { "$($_.goal) ($($_.app))" }) -join '; then '
            if ($row.Contains('part')) {
                $lines.Add("- Path, for the part: $steps. The part: $($row.part)")
            } else {
                $lines.Add("- Path: $steps.")
            }
            $lines.Add("- Keys pressed: $($row.keys).")
            $lines.Add("- Heard: $(Format-Count $row.announcements 'announcement' 'announcements'), $(Format-Count $row.words 'word' 'words') at the least.")
            $lines.Add("- Estimated time: $(Format-Seconds $row.seconds).")
        } elseif ($row.level -eq 0) {
            $lines.Add('- Path: none yet.')
        } else {
            $lines.Add('- Path: not written as goals yet.')
        }
        if ($row.Contains('bySightSeconds')) {
            $sight = "- By sight: $(Format-Span $row.bySightSeconds)."
            if ($row.Contains('ratio')) {
                $span = if ($row.ratio.low -eq $row.ratio.high) { Format-Number $row.ratio.low '0.00' } else { "$(Format-Number $row.ratio.low '0.00') to $(Format-Number $row.ratio.high '0.00')" }
                $of = if ($row.Contains('part')) { 'for the part ' } else { '' }
                $sight += " The estimate ${of}is $span times that."
            }
            $lines.Add($sight)
        }
        $lines.Add("- What is missing: $(Get-Missing $row $item)")
    }
}

# By app, the workflows with no goal on any task's path.
$onPath = @{}
foreach ($row in $rows) {
    if ($row.Contains('goals')) { foreach ($goal in $row.goals) { $onPath[$goal.app + "`n" + $goal.workflow] = $true } }
}
$workflowsByApp = @{}
foreach ($goal in @($counts.goals)) {
    $app = Get-App $goal.script
    if (-not $workflowsByApp.ContainsKey($app)) { $workflowsByApp[$app] = New-Ordinal }
    $workflowsByApp[$app][[string]$goal.workflow] = $true
}
$lines.Add('')
$lines.Add('## What axKit does that the list does not ask for')
$lines.Add('')
$lines.Add('For each app, how many of its workflows have no goal on any task''s path.')
$lines.Add('')
foreach ($app in @(Sort-Ordinal @($workflowsByApp.Keys))) {
    $all = @($workflowsByApp[$app].Keys)
    $off = @($all | Where-Object { -not $onPath.ContainsKey($app + "`n" + $_) }).Count
    $lines.Add("- $($app): $off of $(Format-Count $all.Count 'workflow' 'workflows').")
}
$pageText = ($lines -join "`r`n") + "`r`n"

$summary = "$($rows.Count) tasks, $(@($rows | Where-Object { $_.Contains('goals') }).Count) with a path; " + (@($score | ForEach-Object { "level $($_.number) $($_.tasks)" }) -join ', ')
if ($Check) {
    $stale = New-Object System.Collections.Generic.List[string]
    foreach ($pair in @(@('docs/why/benchmark.json', $tablePath, $tableText), @('docs/why/benchmark.md', $pagePath, $pageText))) {
        $current = if (Test-Path -LiteralPath $pair[1]) { [IO.File]::ReadAllText($pair[1]) } else { '' }
        # Line endings aside: the checkout's are native, LF on CI.
        if (($current -replace "`r`n", "`n") -cne ($pair[2] -replace "`r`n", "`n")) { $stale.Add($pair[0]) }
    }
    if ($stale.Count -gt 0) {
        Write-Host "$($stale -join ' and ') not what the data gives: run tools\benchmark.ps1 and commit what it writes."
        exit 1
    }

    Write-Host "docs/why/benchmark.json and benchmark.md are current: $summary."
    exit 0
}

$encoding = New-Object System.Text.UTF8Encoding($false)
[void][IO.Directory]::CreateDirectory((Split-Path -Parent $pagePath))
[IO.File]::WriteAllText($tablePath, $tableText, $encoding)
[IO.File]::WriteAllText($pagePath, $pageText, $encoding)
Write-Host "Wrote docs/why/benchmark.json and benchmark.md: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
