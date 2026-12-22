<#
.SYNOPSIS
Says which apps' windows changed after their last recorded pass of the automated window checks, fails for a release
when any did (-Check), or runs the checks of the apps it names, with the record on (-Run).

.DESCRIPTION
The rule it holds: a window that changed is checked by its scripts before it is released (docs/axKit/automation.md).
As an instruction alone, "run them after a change to a window", nothing would hold a release to it.

The record is docs\axKit\workflow-record.json, which a run of the scripts writes when given --record
(docs/axKit/user-workflows.md WF-6): for every goal of every script, on the desktop tier, the commit of its last
pass. For each app of Dispatch.Apps the script takes the newest commit at which a goal of the app's scripts
(tests\scripts\<app>) passed on the desktop tier or with NVDA listening (the nvda tier), and asks git whether the app's window code has a commit after it:
the app's own folders (src\<App>, src\<App>.Core) and the two every window stands on (src\AxKit.Forms,
src\AxKit.Core). A notes file there (a .md under src) is built into nothing and counts as no change. An app is named
when

  - its window code has a commit after its last recorded pass,
  - it has no recorded pass on either tier at all,
  - the commit of its pass is not in this repository, or
  - its newest pass is current and a goal of one of its scripts is behind: the goal's last result on the desktop tier
    or with NVDA is not "passed", or neither tier holds a pass of it with no commit of the window code after it; or
    a script of it has no goal in the record. Each such goal is said in the app's line, script by script (a script
    whose goals are all behind for one reason is said once, with their number). Otherwise one goal passed at the
    newest commit would make the whole app current, whatever its other goals' last results were.

The goals of a live script (one whose "# Needs:" line names Claude Code signed in, the network or GitHub,
tools\window-run.ps1) are said apart in the line, after "Live, run with -Live": a plain run never plays them, so they
are no failure of it, and they are run with tools\run-scripts.ps1 <scripts> -Live -Record. The app stays named until
they are.

A pass recorded over work not yet committed carries a + after its commit (WF-6.3). The record cannot say what that
work was, so the commit that later holds it counts as a change after the pass: the scripts are run with --record once
more from the committed tree before a release. A record's own commit touches no window code and changes nothing.

release.ps1 and release.ps1 -Rehearse run -Check. test.ps1 does not: during ordinary work the windows are ahead of
their record most of the time, and a check that fails all day is read by nobody. Without -Check the script prints the
same lines and exits with 0. Without -Run it reads the record and asks git; it writes nothing.

-Nvda asks the same of the pass with NVDA listening alone (the maintainer's decision of 2026-12-02: no release
without an NVDA pass on that commit): a pass on the desktop tier does not count, and no script is set apart as live,
since .\nvda-pass.ps1 plays the live scripts too. Every app is named whose window code has a commit after its last
pass with NVDA, or one of whose goals has no current pass with NVDA. release.ps1 runs -Check -Nvda after -Check.
The pass is made by .\nvda-pass.ps1 with nobody at the keyboard, never by -Run, which refuses -Nvda.

-Run does what the lines ask for. It builds AxKit once into a scratch folder (never into src\AxKit\bin), runs the
scripts folder of each app named above on the hidden desktop with --record (tools\window-run.ps1), prints one line
per app (passed, or the failing scripts) and ends with what is still named. A script whose "# Needs:" line names
Claude Code signed in, the network or GitHub is never run here: an app that has one is run script by script without
it, and its line says how many were left out; an app with live scripts alone (axHelp) stays named until a person
runs them. -Only <app>, ... runs the named apps instead, changed or not. It refuses while src or tests hold a change
that is not committed: a pass recorded over such work carries the + and counts as changed again with the next
commit, so the run would be for nothing. The record file it changes is left in the working tree, to be committed.
Exit code 0 when every script run passed, 1 when one failed, 2 when the run was refused or the build failed.

.EXAMPLE
  .\tools\window-passes.ps1            # what a release would say, exit code 0
  .\tools\window-passes.ps1 -Check     # the same, exit code 1 when an app is named
  .\tools\window-passes.ps1 -Run       # run the scripts of every app named, with the record on
  .\tools\window-passes.ps1 -Run -Only axCalc
  .\tools\window-passes.ps1 -Nvda      # the same lines for the pass with NVDA listening alone

.ROLE
  Group: coordinator
  For: coordinator
  Why: it plays every app's folders once a chain is pushed, and records their passes
  Example: .\tools\window-passes.ps1
#>
[CmdletBinding()]
param([switch]$Check, [switch]$Run, [string[]]$Only, [switch]$Nvda)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\apps.ps1')
. (Join-Path $root 'tools\ordinal.ps1')
. (Join-Path $root 'tools\window-run.ps1')

# The apps a release waits on: for each its Name, the Line that says why, and Plain, whether a plain run (-Run) has
# something of it to mend (not so when only goals of live scripts are behind).
function Get-ChangedWindows {
    $record = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\workflow-record.json')) | ConvertFrom-Json

    # The tiers that count, and how a line names the pass and says what makes one. With -Nvda the pass with NVDA
    # listening alone counts.
    $tierNames = if ($Nvda) { @('nvda') } else { @('desktop', 'nvda') }
    $pass = if ($Nvda) { 'pass with NVDA' } else { 'recorded pass' }
    $make = if ($Nvda) { 'run .\nvda-pass.ps1, with nobody at the keyboard.' } else { 'run its scripts with --record.' }

    # The goals of each app's scripts, and the commits at which they passed, by the app's folder under tests/scripts.
    $goals = @{}
    $passes = @{}
    foreach ($goal in $record.goals) {
        if ($goal.script -notmatch '^tests/scripts/([^/]+)/') { continue }
        $folder = $Matches[1].ToLowerInvariant()
        if (-not $goals.ContainsKey($folder)) { $goals[$folder] = New-Object System.Collections.ArrayList }
        [void]$goals[$folder].Add($goal)
        # A pass with NVDA listening plays the same script on the real desktop and counts as well: it is the only
        # tier at which a script that talks to the real Claude Code is run (axHelp's two).
        foreach ($tierName in $tierNames) {
            $tier = $goal.tiers.$tierName
            if (-not $tier -or -not $tier.passed -or -not $tier.passed.commit) { continue }
            if (-not $passes.ContainsKey($folder)) { $passes[$folder] = @{} }
            $passes[$folder][$tier.passed.commit] = $true
        }
    }

    foreach ($app in @(Get-AxKitApps $root)) {
        $folder = $app.Name.ToLowerInvariant()
        if (-not $passes.ContainsKey($folder)) {
            [pscustomobject]@{ Name = $app.Name; Plain = $true; Line = "$($app.Name) has no $pass of its window checks: $make" }
            continue
        }

        # The newest of the app's passes: the one with the fewest commits between it and HEAD.
        $newest = $null
        $fewest = -1
        foreach ($commit in $passes[$folder].Keys) {
            $sha = $commit.TrimEnd('+')
            # --quiet: nothing on the error stream, which Windows PowerShell would turn into an error under Stop.
            git -C $root rev-parse --verify --quiet "$sha^{commit}" | Out-Null
            if ($LASTEXITCODE -ne 0) { continue }
            $after = [int]"$(git -C $root rev-list --count "$sha..HEAD")".Trim()
            if ($fewest -lt 0 -or $after -lt $fewest) { $fewest = $after; $newest = $commit }
        }
        if (-not $newest) {
            [pscustomobject]@{ Name = $app.Name; Plain = $true; Line = "$($app.Name)'s $pass is at a commit this repository does not have ($(@($passes[$folder].Keys) -join ', ')): $make" }
            continue
        }

        # A notes file (a .md under src: CLAUDE.md, notes\) is built into nothing, so a commit that changes only such
        # files in these folders is no change of the window (the maintainer's decision of 2026-12-04). The user
        # guides and the pages the program embeds are under docs and at the root, never under src.
        $folders = @(@("src/$($app.Project)", "src/$($app.Project).Core", 'src/AxKit.Forms', 'src/AxKit.Core') |
            Where-Object { Test-Path -LiteralPath (Join-Path $root $_) }) + ':(exclude,glob)src/**/*.md'
        $changes = @(git -C $root log --format=%h "$($newest.TrimEnd('+'))..HEAD" -- $folders)
        if ($changes.Count -gt 0) {
            $over = if ($newest.EndsWith('+')) { ', which was recorded over work not yet committed' } else { '' }
            [pscustomobject]@{ Name = $app.Name; Plain = $true; Line = "$($app.Name)'s window changed after its last $pass ($newest$over; $($changes.Count) commit(s) since, the newest $($changes[0])): $make" }
            continue
        }

        # The app's newest pass is current. That says nothing of its other goals (otherwise one goal passed at the
        # newest commit would make the whole app current, a failing goal beside it included): each goal of each script
        # still there is asked on its own. A goal is behind when its last result on the desktop tier or with NVDA is
        # not "passed", or when neither tier holds a pass with no commit of the window code after it.
        $scripts = Get-WindowScripts $root $app.Name
        $there = @($scripts.Run | ForEach-Object { $_.Name }) + @($scripts.Live | ForEach-Object { $_.Name })
        # With NVDA no script is set apart: .\nvda-pass.ps1 plays the live ones as well.
        $live = if ($Nvda) { @() } else { @($scripts.Live | ForEach-Object { $_.Name }) }
        $current = @{}
        foreach ($commit in $passes[$folder].Keys) {
            $sha = $commit.TrimEnd('+')
            git -C $root rev-parse --verify --quiet "$sha^{commit}" | Out-Null
            if ($LASTEXITCODE -ne 0) { continue }
            $current[$commit] = (@(git -C $root log --format=%h "$sha..HEAD" -- $folders).Count -eq 0)
        }

        $stale = 'no pass since the window''s newest change'
        $behind = @{}     # a script's name: the goals of it that are behind, each with why
        $recorded = @{}   # a script's name: how many goals of it the record holds
        foreach ($goal in $goals[$folder]) {
            $file = [IO.Path]::GetFileName($goal.script)
            if ($there -notcontains $file) { continue }
            $recorded[$file] = 1 + [int]$recorded[$file]
            $why = @()
            $passed = $false
            foreach ($tierName in $tierNames) {
                $tier = $goal.tiers.$tierName
                if (-not $tier) { continue }
                $where = if ($tierName -eq 'nvda') { 'with NVDA' } else { 'on the desktop tier' }
                if ($tier.last -and $tier.last.result -ne 'passed') { $why += "$($tier.last.result) $where" }
                if ($tier.passed -and $tier.passed.commit -and $current[$tier.passed.commit]) { $passed = $true }
            }
            if ($why.Count -eq 0 -and -not $passed) { $why += $stale }
            if ($why.Count -eq 0) { continue }
            if (-not $behind.ContainsKey($file)) { $behind[$file] = @() }
            $behind[$file] += [pscustomobject]@{ Goal = $goal.goal; Why = ($why -join ', ') }
        }
        # A script the record does not know was never run with --record.
        foreach ($file in $there) {
            if (-not $recorded.ContainsKey($file)) { $behind[$file] = @([pscustomobject]@{ Goal = ''; Why = 'no goal of it is recorded' }) }
        }
        if ($behind.Count -eq 0) { continue }

        # Each such goal is said, script by script; a script whose goals are all behind for the same reason is said
        # once with their number. The live scripts' goals are said apart: a plain run never plays them.
        $plain = @()
        $apart = @()
        foreach ($file in @(Sort-Ordinal @($behind.Keys))) {
            $ofScript = @($behind[$file])
            $reasons = @($ofScript | ForEach-Object { $_.Why } | Select-Object -Unique)
            $said = if ($ofScript[0].Goal -eq '') { "${file}: $($ofScript[0].Why)" }
                elseif ($ofScript.Count -gt 1 -and $ofScript.Count -eq $recorded[$file] -and $reasons.Count -eq 1) { "${file}: every goal of it, $($ofScript.Count) ($($reasons[0]))" }
                else { "${file}: " + (@($ofScript | ForEach-Object { "`"$($_.Goal)`" ($($_.Why))" }) -join ', ') }
            if ($live -contains $file) { $apart += $said } else { $plain += $said }
        }
        $line = "$($app.Name) has goals without a current pass"
        if ($Nvda) { $line += ' with NVDA' }
        if ($plain.Count -gt 0) { $line += ": $($plain -join '; '): $make" } else { $line += ' in its live scripts alone.' }
        if ($apart.Count -gt 0) { $line += " Live, run with -Live (tools\run-scripts.ps1 tests\scripts\$($app.Name) -Live -Record): $($apart -join '; ')." }
        [pscustomobject]@{ Name = $app.Name; Plain = ($plain.Count -gt 0); Line = $line }
    }
}

if ($Run -and $Nvda) {
    Write-Host 'Not run: the pass with NVDA is made by .\nvda-pass.ps1, which takes the keyboard and starts only with nobody at it. -Nvda here only says which apps wait for it.'
    exit 2
}

$apps = @(Get-AxKitApps $root)
$named = @(Get-ChangedWindows)

if ($Nvda) {
    $named | ForEach-Object { Write-Host $_.Line }
    Write-Host "The pass with NVDA against docs/axKit/workflow-record.json: $($apps.Count - $named.Count) app(s) current, $($named.Count) changed since their last pass with NVDA or with a goal behind."
    if ($Check -and $named.Count -gt 0) { exit 1 }
    exit 0
}

if ($Run) {
    # An app named for its live scripts alone has nothing a run here plays: its line was said, and it stays named.
    $names = @($named | Where-Object { $_.Plain } | ForEach-Object { $_.Name })
    if ($Only) {
        $names = @()
        foreach ($one in $Only) {
            $known = @($apps | Where-Object { $_.Name -ieq $one })
            if ($known.Count -eq 0) {
                Write-Host "No app is named $one. The apps: $(@($apps | ForEach-Object { $_.Name }) -join ', ')."
                exit 2
            }
            $names += $known[0].Name
        }
    }
    if ($names.Count -eq 0) {
        $named | ForEach-Object { Write-Host $_.Line }
        if ($named.Count -gt 0) { Write-Host 'Only goals of live scripts are behind: nothing a run here plays. They are run with tools\run-scripts.ps1 <scripts> -Live -Record.' }
        else { Write-Host 'No window changed after its last recorded pass: nothing to run.' }
        exit 0
    }

    $uncommitted = @(git -C $root status --porcelain -- src tests)
    if ($uncommitted.Count -gt 0) {
        Write-Host "Not run: src or tests hold $($uncommitted.Count) change(s) that are not committed. A pass recorded over work not yet committed counts as changed again with the commit that holds the work, so the run would be for nothing. Commit first, then run this again."
        exit 2
    }

    $scratch = Join-Path ([IO.Path]::GetTempPath()) "axkit-window-run\$PID"
    Write-Host "Building axKit once into a scratch folder, then $($names.Count) app(s): $($names -join ', ')."
    $exe = Build-WindowRun $root $scratch
    if (-not $exe) {
        Write-Host 'Not run: the build failed.'
        exit 2
    }

    $failures = 0
    $passStarted = Get-Date
    $passEnded = $false
    try {
        foreach ($name in $names) {
            $result = Invoke-WindowScripts $root $exe $name
            Write-Host $result.Line
            $failures += @($result.Failed).Count
        }
        $passEnded = $true
    } finally {
        # One line of times for the log (tools\time-log.ps1): the apps' names and the seconds, nothing else.
        # Loaded only where the helper is beside the script, inside a try: nothing here changes the run's answer.
        # The pass takes no lock of its own, so its wait is 0.
        try {
            if (Test-Path -LiteralPath (Join-Path $root 'tools\time-log.ps1')) {
                . (Join-Path $root 'tools\siblings.ps1')
                . (Join-Path $root 'tools\work-folders.ps1')
                . (Join-Path $root 'tools\time-log.ps1')
                Write-TimeLine 'window' ($names -join ', ') $passStarted ($passEnded -and $failures -eq 0)
            }
        } catch { }
        Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
    }

    $named = @(Get-ChangedWindows)
    if ($named.Count -eq 0) { Write-Host 'Still changed since the last recorded pass: none.' }
    else {
        $named | ForEach-Object { Write-Host $_.Line }
        Write-Host "Still changed since the last recorded pass, or with a goal behind: $(@($named | ForEach-Object { $_.Name }) -join ', ')."
    }
    Write-Host 'The passes are in docs/axKit/workflow-record.json, in the working tree: commit it.'
    if ($failures -gt 0) { exit 1 }
    exit 0
}

$named | ForEach-Object { Write-Host $_.Line }
if ($named.Count -gt 0) { Write-Host 'To run them all with --record: tools\window-passes.ps1 -Run. One app''s: dotnet run --project tools\AxAutomate -c Release -- tests\scripts\<app> --build --record. The live scripts, never run by either: tools\run-scripts.ps1 <scripts> -Live -Record' }
Write-Host "Window checks against docs/axKit/workflow-record.json: $($apps.Count - $named.Count) app(s) current, $($named.Count) changed since the last recorded pass or with a goal behind."
if ($Check -and $named.Count -gt 0) { exit 1 }
exit 0
