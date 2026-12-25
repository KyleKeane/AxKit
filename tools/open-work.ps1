<#
.SYNOPSIS
Prints the inventory of open work: every place where something unfinished can stand, each with what it holds now, as
one page; with -Chat, also writes the chat logs out as plain dialogue for the reading of dropped asks and promises.

.DESCRIPTION
Open work has one place, the priorities list (root CLAUDE.md rule 9). In practice it also comes to rest elsewhere: a
step put to the maintainer, an outside report, a list someone started beside the priorities, a hearing owed, an idea
in the plan, a sentence of a document that says "not built", a stash, a branch, a worktree, a pull request, a memory
of the assistant's, a promise made in a reply. Before a release each of these is read and brought to the list or
closed (docs\axKit\working-process.md, section 9: inventory, consolidate, resolve, verify, close). This script is the
inventory: it reads every such place and prints what it holds. It changes nothing.

The places, in the order printed:

  The priorities list     ..\axkit-management\priorities: the open items by release; the items without a release
                          or a priority, named; with -Release, the open items of that release, named, and
                          then "Open items a commit names": each open item of that release that a commit of main
                          names on its item line (Item: or Item done:), with how many commits name it and the
                          day and short id of the newest, the item named longest ago first. Such an item was
                          worked and never closed: the release's sweep closes it or notes why it stays. The
                          item lines are read, and the items found, by tools\items.ps1, as the commit-msg hook
                          does; every such item is listed, no number is a limit. Then "The plan's fields" of
                          that release (docs/axTask/SPEC.md section 5a), each where the list has the field: an
                          open item without a Next step or without an Order; a Next step of the maintainer's
                          (Your decision, Your hearing, Your step) with no open ask of the item, and an open ask
                          whose item's Next step is none of those; an item waiting on an open item of a later
                          release (by the order of the Release field's options); the checks of the order of work
                          that tools\item.ps1 plan prints (tools\items.ps1 Get-OrderFaults: no Stage in a release
                          that has stages, a wait on an open item of a later stage, Build while the item waited on
                          is open, one Order twice in a stage); a done item of the release, in
                          the list or its Archive, without an Outcome (the commit hook's Item done: writes Built).
                          These are lines of the page: the exit code stays 0, as the script has no check.
  The asks                ..\axkit-management\asks: the maintainer's own steps still open, named.
  Outside reports         ..\axkit-management\outside-reports: how many entries in each state. Nothing of a report
                          is printed.
  Other lists             every other folder of ..\axkit-management that holds a list.json: its open entries,
                          named. Each is work outside the one list: it moves into the priorities or is closed.
  Owed                    tools\owed.ps1 -Check, its one line.
  The plan                docs\axKit\plan.md: how many entries each section holds.
  Documents               the files under docs and src whose text says something is not built or still to settle,
                          each with its count, for the reading at a release: such a sentence needs its item or its
                          line in the plan.
  Git                     stashes, branches beside main (merged into main or not), worktrees beside this checkout.
  GitHub                  open pull requests and open issues of the repository, through gh; "not read" when gh
                          gives no answer.
  The assistant's files   the memories of this project that speak of open work, by file name (a memory holds how to
                          work and lasting facts, never open work), and the day the handoff file was last written.

-Chat <folder> writes each chat log of this project (Claude Code's session files, read loosely: a line that does not
read is passed over) as plain dialogue into <folder>, one file per log: what the maintainer typed and what the
assistant said in words, each with its time, no tool calls and no results, addresses of people taken out, a long
text cut. -Since <yyyy-MM-dd> takes only the logs written on or after that day. The folder is outside the
repository: the script refuses one inside it. The dialogue is then read for asks and promises that never became an
item; that reading is by hand, in parts.

The script stays ASCII. Exit code 0.

.EXAMPLE
  .\tools\open-work.ps1 -Release 6.0.0
  .\tools\open-work.ps1 -Chat $env:TEMP\axkit-work\chat -Since 2026-12-01

.ROLE
  Group: release
  For: coordinator
  Example: .\tools\open-work.ps1 -Release 6.1.0
#>
[CmdletBinding()]
param([string]$Release, [string]$Chat, [string]$Since)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')
. (Join-Path $root 'tools\siblings.ps1')
. (Join-Path $root 'tools\work-folders.ps1')
. (Join-Path $root 'tools\items.ps1')
$management = Get-BesideFolder 'axkit-management'
$lines = New-Object System.Collections.Generic.List[string]

# The entries of one list folder: every *.json but the list's own configuration, read; one that does not read is named.
function Read-Entries([string]$folder) {
    $found = @()
    foreach ($file in @(Get-ChildItem -LiteralPath $folder -Filter '*.json' -File | Where-Object { $_.Name -ne 'list.json' })) {
        try { $entry = [IO.File]::ReadAllText($file.FullName) | ConvertFrom-Json } catch { $entry = $null }
        $title = if ($entry -and "$($entry.Title)") { "$($entry.Title)" } else { "(does not read) $($file.BaseName)" }
        $found += [pscustomobject]@{ Title = $title; Entry = $entry }
    }
    return @(Sort-Ordinal $found { $_.Title })
}

function Test-Open($entry) { return ($null -ne $entry) -and (-not [bool]$entry.Done) }

$lines.Add('# Open work, every place it can stand')
$lines.Add('')
$lines.Add('Printed by `tools/open-work.ps1`, which changes nothing. What each place is for, and what is done with what')
$lines.Add('it holds, is `docs/axKit/working-process.md`, section 9.')

# The priorities list.
$lines.Add('')
$lines.Add('## The priorities list')
$lines.Add('')
if (-not (Test-Path -LiteralPath (Join-Path $management 'priorities'))) {
    $lines.Add('- Not read: the management repository is not beside this one.')
} else {
    $items = @(@(Read-Entries (Join-Path $management 'priorities')) | Where-Object { Test-Open $_.Entry })
    $byRelease = @{}
    foreach ($item in $items) {
        $key = if ("$($item.Entry.Release)") { "$($item.Entry.Release)" } else { '(no release)' }
        $byRelease[$key] = 1 + [int]$byRelease[$key]
    }
    $counts = @(Sort-Ordinal @($byRelease.Keys) | ForEach-Object { "$_ $($byRelease[$_])" }) -join ', '
    $lines.Add("- $($items.Count) open: $counts.")
    foreach ($item in $items) {
        if (-not "$($item.Entry.Release)") { $lines.Add("- No release: $($item.Title)") }
        if (-not "$($item.Entry.Priority)") { $lines.Add("- No priority: $($item.Title)") }
    }
    if ($Release) {
        $named = @($items | Where-Object { "$($_.Entry.Release)" -eq $Release })
        $lines.Add("- Open for ${Release}: $($named.Count).")
        foreach ($item in $named) { $lines.Add("  - $($item.Entry.Priority): $($item.Title)") }

        # Open items of the release that a commit of main already names (a commit that named an item and never closed
        # it): the item lines are read and the items found by tools\items.ps1, as the commit-msg hook does.
        $lines.Add("- Open items a commit names, for ${Release}:")
        $listItems = @(Get-ListItems (Join-Path $management 'priorities'))
        $mentions = @{}
        $unit = [string][char]0x1f
        $record = [string][char]0x1e
        $log = (& git -C $root log main "--format=%h$unit%cs$unit%B$record" 2>$null) -join "`n"
        # git gives the newest first; the first commit seen for an item is its newest.
        foreach ($entry in @($log -split $record)) {
            $parts = $entry.Split($unit, 3)
            if ($parts.Count -lt 3) { continue }
            $short = $parts[0].Trim()
            $day = $parts[1].Trim()
            $ids = @{}
            foreach ($one in @(Get-CommitItemLines ($parts[2] -split "`r?`n"))) {
                if ($one.Words -match '^none\b') { continue }
                $found = @(Find-ListItems $listItems $one.Words.TrimEnd('.'))
                if ($found.Count -ne 1) { continue }
                $ids[$found[0].File] = $true
            }
            foreach ($file in $ids.Keys) {
                if (-not $mentions.ContainsKey($file)) { $mentions[$file] = [pscustomobject]@{ Count = 0; Day = $day; Short = $short } }
                $mentions[$file].Count++
            }
        }
        $sweep = @()
        foreach ($item in $named) {
            $file = @($listItems | Where-Object { $_.Title -ceq $item.Title } | Select-Object -First 1)
            if ($file.Count -eq 0 -or -not $mentions.ContainsKey($file[0].File)) { continue }
            $sweep += [pscustomobject]@{ Title = $item.Title; Mention = $mentions[$file[0].File] }
        }
        # The item named longest ago first: by the day and then the title of the newest commit, in the characters' own order.
        foreach ($row in @(Sort-Ordinal $sweep { "$($_.Mention.Day) $($_.Title)" })) {
            $lines.Add("  - $($row.Title): named by $($row.Mention.Count) commit(s), the newest $($row.Mention.Day) $($row.Mention.Short)")
        }
        if ($sweep.Count -eq 0) { $lines.Add('  - None.') }
        else { $lines.Add("  - $($sweep.Count) in all: the sweep closes each or notes why it stays (docs/axKit/working-process.md 9.5).") }

        # The plan's fields (docs/axTask/SPEC.md section 5a), each where the list has it: an open item of the release
        # without a Next step or an Order; a step of the maintainer's with no open ask behind it, and an open ask whose
        # item says another step; an item waiting on an open item of a later release; a done item without an Outcome.
        $config = Get-ListConfig (Join-Path $management 'priorities')
        $fieldOf = @{}
        foreach ($wanted in 'Order', 'Next step', 'Waits on', 'Outcome', 'Release') {
            $fieldOf[$wanted] = @(@($config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq $wanted }) | Select-Object -First 1
        }
        $openOfRelease = @(Sort-Ordinal @($listItems | Where-Object { -not [bool](Get-ItemValue $_.Document 'Done') -and "$(Get-ItemValue $_.Document 'Release')" -eq $Release }) { $_.Title })
        $openAsks = @(Get-OpenAsks (Join-Path $management 'priorities'))
        $releases = @(if ($null -ne $fieldOf['Release']) { @($fieldOf['Release'].options) | ForEach-Object { "$_" } })
        $unset = New-Object System.Collections.Generic.List[string]
        function Get-Held($one, [string]$wanted) { return "$(Get-ItemValue $one.Document "$($fieldOf[$wanted].title)")".Trim() }
        if ($null -ne $fieldOf['Next step']) {
            foreach ($one in $openOfRelease) { if (-not (Get-Held $one 'Next step')) { $unset.Add("  - No Next step: $($one.Title)") } }
        }
        if ($null -ne $fieldOf['Order']) {
            foreach ($one in $openOfRelease) { if (-not (Get-Held $one 'Order')) { $unset.Add("  - No Order: $($one.Title)") } }
        }
        if ($null -ne $fieldOf['Next step']) {
            foreach ($one in $openOfRelease) {
                $step = Get-Held $one 'Next step'
                $asked = @($openAsks | Where-Object { "$(Get-ItemValue $_.Document 'Item')".Trim() -ieq $one.Title.Trim() }).Count
                if ((Test-MaintainerStep $step) -and $asked -eq 0) { $unset.Add("  - Next step $step, and no ask of it is open: $($one.Title)") }
                if ($asked -gt 0 -and -not (Test-MaintainerStep $step)) {
                    $said = if ($step) { $step } else { 'empty' }
                    $unset.Add("  - $asked ask(s) of it open, and its Next step is ${said}: $($one.Title)")
                }
            }
        }
        if ($null -ne $fieldOf['Waits on'] -and $releases.Count -gt 0) {
            foreach ($one in $openOfRelease) {
                $target = Resolve-ItemLink $one.File (Get-ItemValue $one.Document "$($fieldOf['Waits on'].title)")
                if (-not $target) { continue }
                $awaited = @($listItems | Where-Object { $_.File -ieq $target }) | Select-Object -First 1
                if ($null -eq $awaited -or [bool](Get-ItemValue $awaited.Document 'Done')) { continue }
                $awaitedRelease = "$(Get-ItemValue $awaited.Document 'Release')".Trim()
                $ownAt = [array]::IndexOf([string[]]$releases, "$(Get-ItemValue $one.Document 'Release')".Trim())
                $awaitedAt = [array]::IndexOf([string[]]$releases, $awaitedRelease)
                if ($ownAt -ge 0 -and $awaitedAt -gt $ownAt) {
                    $unset.Add("  - Waits on an item of the later release ${awaitedRelease}: $($one.Title)")
                }
            }
        }
        # The checks of the order of work, as tools\item.ps1 plan prints them (tools\items.ps1 Get-OrderFaults).
        foreach ($fault in @(Get-OrderFaults $listItems $config $openOfRelease)) { $unset.Add("  - $fault") }
        if ($null -ne $fieldOf['Outcome']) {
            # The done items of the release, in the list and in its Archive, where the next push moves them.
            $closed = @($listItems)
            $archiveOfList = Join-Path (Join-Path $management 'Archive') 'priorities'
            if (Test-Path -LiteralPath $archiveOfList) { $closed += @(Get-ListItems $archiveOfList) }
            $closed = @($closed | Where-Object { [bool](Get-ItemValue $_.Document 'Done') -and "$(Get-ItemValue $_.Document 'Release')" -eq $Release -and -not (Get-Held $_ 'Outcome') })
            foreach ($one in @(Sort-Ordinal $closed { $_.Title })) { $unset.Add("  - Done without an Outcome: $($one.Title)") }
        }
        $lines.Add("- The plan's fields, for ${Release} (docs/axTask/SPEC.md section 5a):")
        foreach ($line in $unset) { $lines.Add($line) }
        if ($unset.Count -eq 0) { $lines.Add('  - None missing.') }
        else { $lines.Add("  - $($unset.Count) in all: each is set with tools\item.ps1 (set, ask, answered, done -Outcome) before the release (docs/axKit/working-process.md section 6).") }
    }

    # The asks.
    $lines.Add('')
    $lines.Add('## The asks, the maintainer''s own steps')
    $lines.Add('')
    $asks = @(@(Read-Entries (Join-Path $management 'asks')) | Where-Object { Test-Open $_.Entry })
    $lines.Add("- $($asks.Count) open.")
    foreach ($ask in $asks) { $lines.Add("  - $($ask.Title)") }

    # Outside reports: numbers alone.
    $lines.Add('')
    $lines.Add('## Outside reports')
    $lines.Add('')
    $states = @{}
    foreach ($report in @(Read-Entries (Join-Path $management 'outside-reports'))) {
        $state = if ($report.Entry -and "$($report.Entry.State)") { "$($report.Entry.State)" } else { '(no state)' }
        $states[$state] = 1 + [int]$states[$state]
    }
    if ($states.Count -eq 0) { $lines.Add('- None.') }
    foreach ($state in @(Sort-Ordinal @($states.Keys))) { $lines.Add("- ${state}: $($states[$state]).") }
    $lines.Add('- An entry that is not Done waits for a step: `tools/outside-report.ps1` and `docs/axKit/outside-reports.md`.')

    # Every other list of the management folder.
    $lines.Add('')
    $lines.Add('## Other lists beside the priorities')
    $lines.Add('')
    $strays = 0
    foreach ($folder in @(Sort-Ordinal @(Get-ChildItem -LiteralPath $management -Directory) { $_.Name })) {
        if ($folder.Name -in 'priorities', 'asks', 'outside-reports', 'Archive') { continue }
        if (-not (Test-Path -LiteralPath (Join-Path $folder.FullName 'list.json'))) { continue }
        $open = @(@(Read-Entries $folder.FullName) | Where-Object { Test-Open $_.Entry })
        foreach ($entry in $open) { $lines.Add("- $($folder.Name): $($entry.Title)"); $strays++ }
    }
    if ($strays -eq 0) { $lines.Add('- None holds an open entry.') }
    else { $lines.Add("- $strays open outside the one list: each moves into the priorities or is closed.") }
}

# Owed.
$lines.Add('')
$lines.Add('## Owed a hearing or a check')
$lines.Add('')
$owed = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\owed.ps1') -Check 6>&1 | ForEach-Object { "$_" })
foreach ($line in $owed) { if ($line.Trim()) { $lines.Add("- $($line.Trim()) The page: ``tools\owed.ps1``.") } }

# The plan: entries by section.
$lines.Add('')
$lines.Add('## The plan, ideas put off on purpose')
$lines.Add('')
$section = ''
$planCounts = [ordered]@{}
foreach ($line in [IO.File]::ReadAllLines((Join-Path $root 'docs\axKit\plan.md'))) {
    if ($line -match '^## (.+?)\s*$') { $section = $Matches[1]; $planCounts[$section] = 0; continue }
    if ($section -and $line -match '^- \*\*') { $planCounts[$section] = 1 + $planCounts[$section] }
}
foreach ($name in $planCounts.Keys) { if ($planCounts[$name] -gt 0) { $lines.Add("- ${name}: $($planCounts[$name]).") } }

# Documents that say something is not built.
$lines.Add('')
$lines.Add('## Documents that say something is not built or still to settle')
$lines.Add('')
$unbuilt = 'not built|not yet built|still to settle|planned and not|to be decided'
$texts = @(Get-ChildItem -LiteralPath (Join-Path $root 'docs') -Filter '*.md' -Recurse -File) +
    @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.md' -Recurse -File | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
$saying = 0
foreach ($file in @(Sort-Ordinal $texts { $_.FullName })) {
    $name = $file.FullName.Substring($root.Length + 1).Replace('\', '/')
    if ($name -eq 'docs/axKit/plan.md') { continue }
    $count = @([IO.File]::ReadAllLines($file.FullName) | Where-Object { $_ -match $unbuilt }).Count
    if ($count -gt 0) { $lines.Add("- ``$name``: $count."); $saying += $count }
}
$lines.Add("- $saying such lines in all; each needs its item or its line in the plan.")

# Git.
$lines.Add('')
$lines.Add('## Git')
$lines.Add('')
$stashes = @(& git -C $root stash list)
$lines.Add("- Stashes: $($stashes.Count).")
$merged = @(& git -C $root for-each-ref --merged main '--format=%(refname:short)' refs/heads refs/remotes)
$branches = @(& git -C $root for-each-ref '--format=%(refname:short)' refs/heads refs/remotes |
    Where-Object { $_ -notin 'main', 'origin/main', 'origin/HEAD', 'origin' })
if ($branches.Count -eq 0) { $lines.Add('- Branches beside main: none.') }
foreach ($branch in @(Sort-Ordinal $branches)) {
    $state = if ($merged -contains $branch) { 'merged into main, can go' } else { 'NOT merged into main' }
    $lines.Add("- Branch ${branch}: $state.")
}
$worktrees = @(& git -C $root worktree list --porcelain | Where-Object { $_ -match '^worktree ' } | ForEach-Object { $_.Substring(9) })
$beside = @($worktrees | Where-Object { [IO.Path]::GetFullPath($_).TrimEnd('\') -ne [IO.Path]::GetFullPath($root).TrimEnd('\') })
$lines.Add("- Worktrees beside this checkout: $($beside.Count).")
foreach ($worktree in $beside) { $lines.Add("  - $(Split-Path -Leaf $worktree)") }

# GitHub.
$lines.Add('')
$lines.Add('## GitHub')
$lines.Add('')
foreach ($kind in 'pr', 'issue') {
    $label = if ($kind -eq 'pr') { 'Open pull requests' } else { 'Open issues' }
    $count = $null
    try {
        $answer = & gh $kind list --state open --limit 200 --json number 2>$null
        if ($LASTEXITCODE -eq 0) { $count = @(("$answer" | ConvertFrom-Json)).Count }
    } catch { $count = $null }
    if ($null -eq $count) { $lines.Add("- ${label}: not read (gh gave no answer).") } else { $lines.Add("- ${label}: $count.") }
}

# The assistant's own files.
$lines.Add('')
$lines.Add('## The assistant''s own files')
$lines.Add('')
$memory = Get-MemoryFolder
$project = Split-Path -Parent $memory
if (Test-Path -LiteralPath $memory) {
    $speaking = 'still owed|is owed|owed:|awaits? his|await him|not yet built|next:|left:|still open|waiting for his word'
    $named = @(Get-ChildItem -LiteralPath $memory -Filter '*.md' -File | Where-Object { $_.Name -ne 'MEMORY.md' -and ([IO.File]::ReadAllText($_.FullName) -match $speaking) })
    $lines.Add("- Memories that speak of open work: $($named.Count). A memory holds how to work and lasting facts; its open work goes to the list.")
    foreach ($file in @(Sort-Ordinal $named { $_.Name })) { $lines.Add("  - $($file.Name)") }
} else {
    $lines.Add('- Memories: no folder found for this checkout.')
}
$handoff = Join-Path (Get-NotesFolder) 'HANDOFF.md'
if (Test-Path -LiteralPath $handoff) { $lines.Add("- The handoff file was last written on $((Get-Item -LiteralPath $handoff).LastWriteTime.ToString('yyyy-MM-dd')).") }

# The chat, as plain dialogue for reading.
if ($Chat) {
    $target = [IO.Path]::GetFullPath($Chat)
    if ($target.StartsWith([IO.Path]::GetFullPath($root), [StringComparison]::OrdinalIgnoreCase)) {
        Write-Host 'The folder for the dialogue must be outside the repository.'
        exit 1
    }
    [void][IO.Directory]::CreateDirectory($target)
    $from = if ($Since) { [datetime]::ParseExact($Since, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) } else { [datetime]::MinValue }
    $reminder = '(?s)<' + 'system-reminder>.*?</' + 'system-reminder>'
    $skipped = '<task-notification>', '[SYSTEM NOTIFICATION', 'This session is being continued', '<local-command', '<command-name>', 'Caveat:', 'Another Claude session sent'
    $lines.Add('')
    $lines.Add('## The chat, written out for reading')
    $lines.Add('')
    foreach ($log in @(Sort-Ordinal @(Get-ChildItem -LiteralPath $project -Filter '*.jsonl' -File | Where-Object { $_.LastWriteTime -ge $from }) { $_.LastWriteTime.ToString('s') })) {
        $said = New-Object System.Collections.Generic.List[string]
        foreach ($row in [IO.File]::ReadLines($log.FullName)) {
            if ($row.Length -gt 600000) { continue }
            $isUser = $row.IndexOf('"type":"user"') -ge 0
            if (-not $isUser -and $row.IndexOf('"type":"assistant"') -lt 0) { continue }
            if ($isUser -and $row.IndexOf('"tool_result"') -ge 0) { continue }
            try { $entry = $row | ConvertFrom-Json } catch { continue }
            if ($entry.isSidechain -or $entry.isMeta) { continue }
            $who = if ($entry.type -eq 'user') { 'MAINTAINER' } elseif ($entry.type -eq 'assistant') { 'ASSISTANT' } else { '' }
            if (-not $who) { continue }
            $content = $entry.message.content
            $parts = if ($content -is [string]) { @($content) } else { @($content | Where-Object { $_.type -eq 'text' } | ForEach-Object { "$($_.text)" }) }
            foreach ($part in $parts) {
                $plain = [regex]::Replace($part, $reminder, '').Trim()
                if ($plain.Length -eq 0) { continue }
                if ($who -eq 'MAINTAINER' -and @($skipped | Where-Object { $plain.StartsWith($_) }).Count -gt 0) { continue }
                $plain = [regex]::Replace($plain, '\s+', ' ')
                $plain = [regex]::Replace($plain, '[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}', '(an address)')
                if ($plain.Length -gt 2500) { $plain = $plain.Substring(0, 2500) + ' [cut]' }
                $said.Add("[$($entry.timestamp)] ${who}: $plain")
            }
        }
        $file = Join-Path $target ("dialogue-" + $log.BaseName.Substring(0, 8) + '.txt')
        [IO.File]::WriteAllLines($file, $said, (New-Object System.Text.UTF8Encoding($false)))
        $lines.Add("- $(Split-Path -Leaf $file): $($said.Count) lines, the log last written $($log.LastWriteTime.ToString('yyyy-MM-dd')).")
    }
    $lines.Add('- Read each in parts for an ask or a promise that has no item and was never done.')
}

Write-Output $lines
exit 0
