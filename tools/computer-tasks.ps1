<#
.SYNOPSIS
Writes docs\why\tasks.md, the page of the tasks a person does on a computer and how far axKit reaches each, from
docs\axKit\computer-tasks.json; or checks that the page is current (-Check).

.DESCRIPTION
The source is docs\axKit\computer-tasks.json: a list of the computing tasks of academic work, by a blind screen reader
user, 2026, each with how it is done by sight, what a screen reader user must do and where that
breaks, the author's estimate of how many times slower it is (the twenty tasks told in depth), the kinds of help that
would close the gap, whether its content must stay on the user's computer, and how far axKit reaches it (reaches, in
part, not yet). The file is the measure of axKit from outside (docs\axKit\plan.md, "The tasks a person does on a
computer").

The page is for a person who reads by speech and for a reader on the web (GitHub Pages serves docs): a first heading,
a few plain sentences on what the list is and whose estimates the numbers are, the counts, the kinds of help, then
one heading for each category and under it one heading for each task, the tasks told in depth first, each with short
labelled lines and no table (a table of five columns is slow by speech). Its links are relative.

The script also holds the file to itself: every task's id once, its category one of the file's, every kind of help
one of the file's closed list, its reach one of the three, apps and a sentence for a task reached in whole or in part
and none for one not reached yet, the estimate on the tasks told in depth alone. What the file must hold beyond that
(the twenty tasks told in depth, the apps by Dispatch.Apps, the words that never enter it) is
tests\AxKit.Tests\ComputerTasksTests.cs.

-Check writes nothing and exits with 1 when the page on disk is not what the file gives, or when the file does not
hold; then correct the file, run the script without -Check and commit the page. tools\pages.ps1 runs it with the other
pages. The script stays ASCII.

.EXAMPLE
  .\tools\computer-tasks.ps1          write the page
  .\tools\computer-tasks.ps1 -Check   say whether it is current

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\computer-tasks.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$sourcePath = Join-Path $root 'docs\axKit\computer-tasks.json'
$documentPath = Join-Path $root 'docs\why\tasks.md'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json

function Test-Has([object]$entry, [string]$name) { return $entry.PSObject.Properties.Name -contains $name }

$categoryIds = @($data.categories | ForEach-Object { [string]$_.id })
$kindIds = @($data.whatCloses | ForEach-Object { [string]$_.id })
$reachIds = @($data.reach | ForEach-Object { [string]$_.id })
$problems = New-Object System.Collections.Generic.List[string]
$seen = @{}
foreach ($task in @($data.tasks)) {
    $id = [string]$task.id
    if ($seen.ContainsKey($id)) { $problems.Add("'$id' is the id of two tasks.") }
    $seen[$id] = $true
    foreach ($field in 'title', 'depth', 'bySight', 'byScreenReader') {
        if (-not ([string]$task.$field).Trim()) { $problems.Add("'$id' has no $field.") }
    }
    if ($categoryIds -cnotcontains [string]$task.category) { $problems.Add("'$id' is in the category '$($task.category)', which is none of the file's.") }
    if (@('in depth', 'short') -cnotcontains [string]$task.depth) { $problems.Add("'$id' has the depth '$($task.depth)': in depth or short.") }
    if ([string]$task.depth -ceq 'in depth') {
        if (-not (Test-Has $task 'timesSlower')) { $problems.Add("'$id' is told in depth and has no timesSlower.") }
        else {
            $times = $task.timesSlower
            $numbers = (Test-Has $times 'low') -and (Test-Has $times 'high')
            if (-not $numbers -and -not $times.impossible) { $problems.Add("'$id' has neither low and high nor impossible in timesSlower.") }
            if ($numbers -and [int]$times.low -gt [int]$times.high) { $problems.Add("'$id' has a low above its high.") }
        }
    } else {
        if (Test-Has $task 'timesSlower') { $problems.Add("'$id' is short and has a timesSlower, which only the tasks told in depth carry.") }
        if (-not ([string]$task.group).Trim()) { $problems.Add("'$id' is short and has no group.") }
    }
    $kinds = @($task.whatCloses | Where-Object { $_ })
    if ($kinds.Count -eq 0) { $problems.Add("'$id' names no kind of help in whatCloses.") }
    foreach ($kind in $kinds) {
        if ($kindIds -cnotcontains [string]$kind) { $problems.Add("'$id' names the kind of help '$kind', which is none of the file's whatCloses.") }
    }
    if (-not (Test-Has $task 'private')) { $problems.Add("'$id' has no private.") }
    $reach = [string]$task.axKit.reach
    $apps = @($task.axKit.apps | Where-Object { $_ })
    $how = ([string]$task.axKit.how).Trim()
    if ($reachIds -cnotcontains $reach) { $problems.Add("'$id' has the reach '$reach', which is none of the file's.") }
    elseif ($reach -ceq 'not yet') {
        if ($apps.Count -gt 0 -or $how) { $problems.Add("'$id' is not reached yet and names apps or a sentence.") }
    } elseif ($apps.Count -eq 0 -or -not $how) {
        $problems.Add("'$id' is reached ($reach) and lacks its apps or its sentence.")
    }
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "computer-tasks: $_" }
    Write-Host "docs/axKit/computer-tasks.json does not hold: $($problems.Count) line(s) above to correct."
    exit 1
}

# A count and its noun: "1 task", "3 tasks".
function Format-Count([int]$count, [string]$one, [string]$many) {
    if ($count -eq 1) { return "1 $one" }
    return "$count $many"
}

# Names joined as a sentence says them: "a", "a and b", "a, b and c".
function Join-Words([object]$words) {
    $list = @($words)
    if ($list.Count -le 1) { return ($list -join '') }
    return (($list | Select-Object -First ($list.Count - 1)) -join ', ') + ' and ' + $list[$list.Count - 1]
}

# The counts of reach among some tasks, as one sentence's end.
function Format-Reach([object]$tasks) {
    $list = @($tasks)
    $reaches = @($list | Where-Object { [string]$_.axKit.reach -ceq 'reaches' }).Count
    $part = @($list | Where-Object { [string]$_.axKit.reach -ceq 'in part' }).Count
    $notYet = @($list | Where-Object { [string]$_.axKit.reach -ceq 'not yet' }).Count
    return "axKit reaches $reaches, reaches $part in part, and does not reach $notYet yet."
}

# How much slower, in words.
function Format-Times([object]$times) {
    $numbers = (Test-Has $times 'low') -and (Test-Has $times 'high')
    $text = ''
    if ($numbers) { $text = "$($times.low) to $($times.high) times" }
    if ($times.impossible) {
        if ($numbers) { $text += ', or impossible' } else { $text = 'impossible' }
    }
    $text += '.'
    if ((Test-Has $times 'note') -and ([string]$times.note).Trim()) { $text += ' ' + $times.note }
    return $text
}

$tasks = @($data.tasks)
$inDepth = @($tasks | Where-Object { [string]$_.depth -ceq 'in depth' })

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# The tasks: a working life as the measure')
$lines.Add('')
$lines.Add('Written by `tools/computer-tasks.ps1` from [`docs/axKit/computer-tasks.json`](../axKit/computer-tasks.json), never by hand.')
$lines.Add('')
$lines.Add('This is a list of the computing tasks of academic work, by a blind screen reader user, 2026: for each, how it is done by sight, what a screen reader user must do and where that breaks, and the kinds of help that would close the gap.')
$lines.Add('')
$lines.Add('The times are that author''s estimates of how many times longer a task takes by screen reader than by sight, drawn from controlled studies, surveys of screen reader users, the cognitive science of seeing and hearing, accessibility audits and the experience of blind professionals; they are not measurements of axKit. Only the tasks told in depth carry one, and they come first in each category.')
$lines.Add('')
$lines.Add('Each task ends with how far axKit reaches it today: reaches, when an app does the whole task as its specification states; in part, when an app does a named part; or not yet. Most are not yet: the list measures axKit from outside, and what it does not reach is the work still to do.')
$lines.Add('')
if ($data.placementsConfirmed) {
    $lines.Add("The places in axKit were confirmed by the maintainer on $($data.placementsRead).")
} else {
    $lines.Add("The places in axKit are a first reading of $($data.placementsRead), not yet confirmed by the maintainer.")
}
$lines.Add('')
$lines.Add('## The counts')
$lines.Add('')
$lines.Add("- $(Format-Count $tasks.Count 'task' 'tasks') in $(Format-Count @($data.categories).Count 'category' 'categories'): $($inDepth.Count) told in depth and $($tasks.Count - $inDepth.Count) in short.")
$lines.Add("- $(Format-Reach $tasks)")
$privateCount = @($tasks | Where-Object { $_.private }).Count
$lines.Add("- $(Format-Count $privateCount 'task' 'tasks') hold content that must stay on the user's own computer.")
$lines.Add('')
$lines.Add('## The kinds of help')
$lines.Add('')
$lines.Add('Each task names the kinds of help that would close its gap:')
$lines.Add('')
foreach ($kind in @($data.whatCloses)) {
    $name = [string]$kind.id
    $lines.Add("- $($name.Substring(0, 1).ToUpperInvariant() + $name.Substring(1)): $($kind.what)")
}

foreach ($category in @($data.categories)) {
    $ofCategory = @($tasks | Where-Object { [string]$_.category -ceq [string]$category.id })
    $deep = @($ofCategory | Where-Object { [string]$_.depth -ceq 'in depth' })
    $short = @($ofCategory | Where-Object { [string]$_.depth -cne 'in depth' })
    $lines.Add('')
    $lines.Add("## $($category.id). $($category.title)")
    $lines.Add('')
    $lines.Add("$(Format-Count $ofCategory.Count 'task' 'tasks'), $($deep.Count) told in depth. $(Format-Reach $ofCategory)")
    foreach ($task in @($deep) + @($short)) {
        $lines.Add('')
        $lines.Add("### $($task.id): $($task.title)")
        $lines.Add('')
        if ([string]$task.depth -ceq 'in depth') { $lines.Add('- Told in depth.') } else { $lines.Add("- In short, under $($task.group).") }
        $lines.Add("- By sight: $($task.bySight)")
        $lines.Add("- With a screen reader: $($task.byScreenReader)")
        if ([string]$task.depth -ceq 'in depth') { $lines.Add("- How much slower: $(Format-Times $task.timesSlower)") }
        $closes = "- What closes it: $(Join-Words @($task.whatCloses))"
        if ($task.private) { $closes += ', on the user''s own computer only, since its content is private' }
        $lines.Add("$closes.")
        $reach = [string]$task.axKit.reach
        if ($reach -ceq 'not yet') {
            $lines.Add('- In axKit: not yet.')
        } else {
            $lines.Add("- In axKit: $reach, with $(Join-Words @($task.axKit.apps)). $($task.axKit.how)")
        }
    }
}

$text = ($lines -join "`r`n") + "`r`n"
$reached = @($tasks | Where-Object { [string]$_.axKit.reach -cne 'not yet' }).Count
$summary = "$($tasks.Count) tasks, $($inDepth.Count) in depth; $reached reached in whole or in part"
if ($Check) {
    $current = if (Test-Path -LiteralPath $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/why/tasks.md is not what docs/axKit/computer-tasks.json gives: run tools\computer-tasks.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/why/tasks.md is current: $summary."
    exit 0
}

[void][IO.Directory]::CreateDirectory((Split-Path -Parent $documentPath))
[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/why/tasks.md: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
