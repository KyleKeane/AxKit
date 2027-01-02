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
  - the commit of its pass is not HEAD or a commit before it ("recorded at a commit this branch does not hold": a
    later commit, another branch's, one the checkout left; of such a commit git log <pass>..HEAD names no change of
    the window, so it would count as current for code this branch does not hold), or
  - its newest pass is current and a goal of one of its scripts is behind: the goal's last result on the desktop tier
    or with NVDA is not "passed", or neither tier holds a pass of it with no commit of the window code after it; or
    a script of it has no goal in the record. Each such goal is said in the app's line, script by script (a script
    whose goals are all behind for one reason is said once, with their number). Otherwise one goal passed at the
    newest commit would make the whole app current, whatever its other goals' last results were.

The goals of a live script (one whose "# Needs:" line names Claude Code signed in, the network or GitHub,
tools\window-run.ps1) are said apart in the line, after "Live, run with -Live": a plain run never plays them, so they
are no failure of it, and they are run with tools\run-scripts.ps1 <scripts> -Live -Record. The app stays named until
they are.

A folder of tests\scripts that is no app's (those of axKit Tools' scripts) is judged and played beside the apps, found
by reading the folder. Its window code is src\AxKit, src\AxKit.Forms, src\AxKit.Core and each app its scripts open
(start, launch, mcp start, axkit_open); one whose scripts name no app that can be read so stands on all of src
(tools\window-run.ps1, Get-OtherScriptFolders). -Only takes its name, -Check, -Nvda and -Run include it, and the last
line counts it apart from the apps.

A pass recorded over work not yet committed carries a + after its commit (WF-6.3). The record cannot say what that
work was, so the commit that later holds it counts as a change after the pass: the scripts are run with --record once
more from the committed tree before a release. A record's own commit touches no window code and changes nothing.

release.ps1 and release.ps1 -Rehearse run -Check. test.ps1 does not: during ordinary work the windows are ahead of
their record most of the time, and a check that fails all day is read by nobody. Without -Check the script prints the
same lines and exits with 0. Without -Run it reads the record and asks git; it writes nothing.

What is not there is said in one line, and a release still waits: with no record every app has no recorded pass; an
app with no folder of its own in src has no window to check, and all such apps are named together in one line, counted
with the apps named and left out of -Run, and -Run -Only with one of them is refused with that line; with no list of the apps (tools\apps.ps1) nothing was checked, and the exit
code is 1 (2 with -Run), -Check or not.

-Nvda asks the same of the pass with NVDA listening alone (the maintainer's decision of 2026-12-02: no release
without an NVDA pass on that commit): a pass on the desktop tier does not count, and no script is set apart as live,
since .\nvda-pass.ps1 plays the live scripts too. Every app is named whose window code has a commit after its last
pass with NVDA, or one of whose goals has no current pass with NVDA. release.ps1 runs -Check -Nvda after -Check.
The pass is made by .\nvda-pass.ps1 with nobody at the keyboard, never by -Run, which refuses -Nvda.

-Run does what the lines ask for. It plays HEAD's commit from a snapshot of its own (tools\window-run.ps1,
Get-WindowSnapshot: git archive's tree in %TEMP%\axkit-scratch\snapshot-<short id>, never src\AxKit\bin and never a
git worktree), builds AxKit and the runner once there, runs the scripts folder of each app named above from there on
the hidden desktop with --record into the run's own record (its path said in the first lines), prints one line per app
(passed, or the failing scripts), brings each app's record into docs\axKit\workflow-record.json goal by goal as the
app's scripts end (WF-6.8: a result the checkout recorded at a newer commit meanwhile stays; a run stopped later loses
no app before it) and ends with what is still named. A script whose "# Needs:" line names Claude Code
signed in, the network or GitHub is never run here: an app that has one is run script by script without it, and its
line says how many were left out; an app with live scripts alone (axHelp) stays named until a person runs them.
-Only <app or folder>, ... runs the named ones instead, changed or not. Until 2026-12-22 it refused while src or tests held a
change not committed, since a pass recorded over such work carries the + and counts for nothing, and the checkout
then stood still for the hours a run takes (six, the night of 2026-12-21): the snapshot holds no uncommitted work, so
the record names exactly the commit whose code was played, and the checkout may change meanwhile. A build that fails
in the snapshot plays nothing and leaves the record as it was. The record file it changes is left in the working
tree, to be committed. When the checkout's record does not read or changes while the run's is brought, nothing is
written there: the run's own record is kept in %TEMP%\axkit-work and the last line says so. Exit code 0 when every
script run passed, 1 when one failed, 2 when the run was refused or the build failed, 3 when every script passed and
the record was written beside the checkout's.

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
# What a run builds and plays: the Test build (the runs themselves are window-run.ps1's, which builds through it too).
. (Join-Path $root 'tools\build-kind.ps1')

# Whether a commit is HEAD or a commit before it, in this repository: a pass anywhere else counts for nothing here.
# --quiet and the exit codes: nothing on the error stream, which Windows PowerShell would turn into an error under Stop.
function Test-InHistory([string]$Commit) {
    git -C $root rev-parse --verify --quiet "$Commit^{commit}" | Out-Null
    if ($LASTEXITCODE -ne 0) { return $false }
    git -C $root merge-base --is-ancestor $Commit HEAD | Out-Null
    return ($LASTEXITCODE -eq 0)
}

if (-not (Get-AxKitAppsFile $root)) {
    Write-Host 'No list of the apps is there (tools\apps.ps1): no window was checked.'
    if ($Run) { exit 2 }
    exit 1
}

# What a release waits on: every app of Dispatch.Apps and every folder of tests\scripts that is no app's, each with its
# Name, Other (no app's) and Code, the folders its window code stands in.
function Get-Checked {
    foreach ($app in @(Get-AxKitApps $root)) {
        [pscustomobject]@{ Name = $app.Name; Other = $false; Code = @("src/$($app.Project)", "src/$($app.Project).Core", 'src/AxKit.Forms', 'src/AxKit.Core') }
    }
    foreach ($folder in @(Get-OtherScriptFolders $root @(Get-AxKitApps $root))) {
        [pscustomobject]@{ Name = $folder.Name; Other = $true; Code = $folder.Code }
    }
}

# The apps and script folders a release waits on: for each its Name, Other, the Line that says why, and Plain, whether a
# plain run (-Run) has something of it to mend (not so when only goals of live scripts are behind).
function Get-ChangedWindows {
    $record = if (Test-Path -LiteralPath $recordFile) { [IO.File]::ReadAllText($recordFile) | ConvertFrom-Json } else { [pscustomobject]@{ goals = @() } }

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

    foreach ($app in @(Get-Checked)) {
        $folder = $app.Name.ToLowerInvariant()
        # What the line calls the thing that changed: an app has a window, a folder of scripts has the code they drive.
        $window = if ($app.Other) { 'code' } else { 'window' }
        # An app whose own folders, the first two of its code, are not in src has no window: its Line is empty, and
        # Write-Named says all such apps in one.
        if (-not $app.Other -and @($app.Code[0, 1] | Where-Object { Test-Path -LiteralPath (Join-Path $root $_) }).Count -eq 0) {
            [pscustomobject]@{ Name = $app.Name; Other = $false; Plain = $false; Line = '' }
            continue
        }
        if (-not $passes.ContainsKey($folder)) {
            [pscustomobject]@{ Name = $app.Name; Other = $app.Other; Plain = $true; Line = "$($app.Name) has no $pass of its window checks: $make" }
            continue
        }

        # The newest of the app's passes: the one with the fewest commits between it and HEAD.
        $newest = $null
        $fewest = -1
        $elsewhere = @()
        foreach ($commit in $passes[$folder].Keys) {
            $sha = $commit.TrimEnd('+')
            # A pass counts only at HEAD or a commit before it: of a later commit, or another branch's, git log
            # <pass>..HEAD names no change of the window, and the pass would count as current for code this branch
            # does not hold (the second reader's finding of 2026-12-22, once a run could play a snapshot of any commit).
            if (-not (Test-InHistory $sha)) { $elsewhere += $commit; continue }
            $after = [int]"$(git -C $root rev-list --count "$sha..HEAD")".Trim()
            if ($fewest -lt 0 -or $after -lt $fewest) { $fewest = $after; $newest = $commit }
        }
        if (-not $newest) {
            [pscustomobject]@{ Name = $app.Name; Other = $app.Other; Plain = $true; Line = "$($app.Name)'s $pass is recorded at a commit this branch does not hold ($(@($passes[$folder].Keys) -join ', ')): $make" }
            continue
        }

        # A notes file (a .md under src: CLAUDE.md, notes\) is built into nothing, so a commit that changes only such
        # files in these folders is no change of the window (the maintainer's decision of 2026-12-04). The user
        # guides and the pages the program embeds are under docs and at the root, never under src.
        $folders = @($app.Code | Where-Object { Test-Path -LiteralPath (Join-Path $root $_) }) + ':(exclude,glob)src/**/*.md'
        $changes = @(git -C $root log --format=%h "$($newest.TrimEnd('+'))..HEAD" -- $folders)
        if ($changes.Count -gt 0) {
            $over = if ($newest.EndsWith('+')) { ', which was recorded over work not yet committed' } else { '' }
            [pscustomobject]@{ Name = $app.Name; Other = $app.Other; Plain = $true; Line = "$($app.Name)'s $window changed after its last $pass ($newest$over; $($changes.Count) commit(s) since, the newest $($changes[0])): $make" }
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
            if ($elsewhere -contains $commit) { continue }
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
                elseif ($tier.passed -and $elsewhere -contains $tier.passed.commit) { $why += "its pass $where recorded at a commit this branch does not hold" }
            }
            if ($passed) { $why = @($why | Where-Object { $_ -notmatch 'this branch does not hold' }) }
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
        [pscustomobject]@{ Name = $app.Name; Other = $app.Other; Plain = ($plain.Count -gt 0); Line = $line }
    }
}

# The lines of what is named; before them one line for a record that is not there and one for the apps without a window.
$recordFile = Join-Path $root 'docs\axKit\workflow-record.json'
function Write-NoWindow([string[]]$Names) {
    if ($Names.Count -gt 0) { Write-Host "No folder in src, so no window to check, and a release waits for it: $($Names -join ', ')." }
}
function Write-Named($Named) {
    if (-not (Test-Path -LiteralPath $recordFile)) { Write-Host 'docs\axKit\workflow-record.json is not there: no pass is recorded.' }
    Write-NoWindow @($Named | Where-Object { -not $_.Line } | ForEach-Object { $_.Name })
    $Named | Where-Object { $_.Line } | ForEach-Object { Write-Host $_.Line }
}

# The counts of a last line: the apps, then the script folders that are no app's, apart.
function Get-CountsLine($Checked, $Named, [string]$What) {
    $apps = @($Checked | Where-Object { -not $_.Other }).Count
    $appsNamed = @($Named | Where-Object { -not $_.Other }).Count
    $others = @($Checked | Where-Object { $_.Other }).Count
    $othersNamed = @($Named | Where-Object { $_.Other }).Count
    $line = "$($apps - $appsNamed) app(s) current, $appsNamed $What"
    if ($others -gt 0) { $line += "; script folders that are no app's: $($others - $othersNamed) current, $othersNamed changed or with a goal behind" }
    return "$line."
}

if ($Run -and $Nvda) {
    Write-Host 'Not run: the pass with NVDA is made by .\nvda-pass.ps1, which takes the keyboard and starts only with nobody at it. -Nvda here only says which apps wait for it.'
    exit 2
}

$checked = @(Get-Checked)
$named = @(Get-ChangedWindows)

if ($Nvda) {
    Write-Named $named
    Write-Host "The pass with NVDA against docs/axKit/workflow-record.json: $(Get-CountsLine $checked $named 'changed since their last pass with NVDA or with a goal behind')"
    if ($Check -and $named.Count -gt 0) { exit 1 }
    exit 0
}

if ($Run) {
    # An app named for its live scripts alone has nothing a run here plays: its line was said, and it stays named.
    $names = @($named | Where-Object { $_.Plain } | ForEach-Object { $_.Name })
    if ($Only) {
        $names = @()
        foreach ($one in $Only) {
            $known = @($checked | Where-Object { $_.Name -ieq $one })
            if ($known.Count -eq 0) {
                Write-Host "No app or script folder is named $one. They are: $(@($checked | ForEach-Object { $_.Name }) -join ', ')."
                exit 2
            }
            $names += $known[0].Name
        }
        # An app named with no line has no window (Get-ChangedWindows): there is nothing of it to play.
        $noWindow = @($named | Where-Object { -not $_.Line -and $names -contains $_.Name } | ForEach-Object { $_.Name })
        if ($noWindow.Count -gt 0) { Write-NoWindow $noWindow; exit 2 }
    }
    if ($names.Count -eq 0) {
        Write-Named $named
        if (@($named | Where-Object { $_.Line }).Count -gt 0) { Write-Host 'Only goals of live scripts are behind: nothing a run here plays. They are run with tools\run-scripts.ps1 <scripts> -Live -Record.' }
        elseif ($named.Count -eq 0) { Write-Host 'No window changed after its last recorded pass: nothing to run.' }
        exit 0
    }

    # The commit is played from a snapshot of its own (tools\window-run.ps1): the checkout may change while it plays,
    # and the record names the snapshot's commit, never one with a +.
    $snapshot = Get-WindowSnapshot $root
    if (-not $snapshot.Folder) {
        Write-Host "Not run: $($snapshot.Line)."
        exit 2
    }

    $failures = 0
    $beside = $false
    $broughtLines = @()
    $passStarted = Get-Date
    $passEnded = $false
    # How many locks are held as the pass starts (the runner takes its window lock later, inside; tools\test-slot.ps1),
    # for the queue page of tools\times.ps1; -1 where it cannot be counted.
    $passInFlight = -1
    try {
        . (Join-Path $root 'tools\test-slot.ps1')
        $passInFlight = Get-LocksInFlight
    } catch { $passInFlight = -1 }
    try {
        # A commit whose runner cannot write a record of its own would play and bring nothing home: refused before any build.
        $refusal = Get-SnapshotRunnerRefusal $snapshot
        if ($refusal) {
            Write-Host "Not run: $refusal."
            exit 2
        }
        Write-Host "Playing the commit $($snapshot.Short) from a snapshot of its own, so the checkout is free meanwhile: built once there, then $($names.Count) folder(s) of scripts: $($names -join ', ')."
        $built = Build-SnapshotRun $snapshot
        if (-not $built.Exe) {
            Write-Host 'Not run: the build failed. The record is as it was.'
            exit 2
        }
        $played = Join-Path $snapshot.Folder ".axkit-run\played-$PID.json"
        Remove-Item -LiteralPath $played -Force -ErrorAction SilentlyContinue
        # Said first: a run stopped before an app's record came home leaves it there, and the next run names it.
        Write-Host "Each app's record is written into %TEMP%\axkit-scratch\snapshot-$($snapshot.Short)\.axkit-run\played-$PID.json and brought into docs\axKit\workflow-record.json when the app's scripts end."
        foreach ($name in $names) {
            $result = Invoke-WindowScripts $snapshot.Folder $built.Runner $built.Exe $name $played
            Write-Host $result.Line
            $failures += @($result.Failed).Count
            # The app's record, brought into the checkout's goal by goal (WF-6.8) as soon as its scripts end, so that a
            # run stopped later loses no app before it: what the checkout recorded at a newer commit meanwhile stays.
            $brought = Send-WindowRecord $built.Runner $root $played (Join-Path $root 'docs\axKit\workflow-record.json') $snapshot.Short
            $lines = @($brought.Lines | & (Join-Path $root 'tools\redact.ps1'))
            if ($brought.Code -eq 0) { $lines | ForEach-Object { Write-Host $_ } }
            else { $beside = $true; $broughtLines += $lines }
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
                Write-TimeLine 'window' ($names -join ', ') $passStarted ($passEnded -and $failures -eq 0) -Holder (Split-Path -Leaf $root) -InFlight $passInFlight
            }
        } catch { }
        Close-WindowSnapshot $snapshot
    }

    $named = @(Get-ChangedWindows)
    if ($named.Count -eq 0) { Write-Host 'Still changed since the last recorded pass: none.' }
    else {
        Write-Named $named
        Write-Host "Still changed since the last recorded pass, or with a goal behind: $(@($named | ForEach-Object { $_.Name }) -join ', ')."
    }
    # The bringing's line is the last: a record written beside the checkout's is never a silent loss.
    if ($beside) {
        $broughtLines | ForEach-Object { Write-Host $_ }
        if ($failures -gt 0) { exit 1 }
        exit 3
    }
    Write-Host 'The passes are in docs/axKit/workflow-record.json, in the working tree: commit it.'
    if ($failures -gt 0) { exit 1 }
    exit 0
}

Write-Named $named
if (@($named | Where-Object { $_.Line }).Count -gt 0) { Write-Host ('To run them all with --record: tools\window-passes.ps1 -Run. One app''s: dotnet run --project tools\AxAutomate -c ' + (Get-BuildKind 'play') + ' -- tests\scripts\<app> --build --record. The live scripts, never run by either: tools\run-scripts.ps1 <scripts> -Live -Record') }
Write-Host "Window checks against docs/axKit/workflow-record.json: $(Get-CountsLine $checked $named 'changed since the last recorded pass or with a goal behind')"
if ($Check -and $named.Count -gt 0) { exit 1 }
exit 0
