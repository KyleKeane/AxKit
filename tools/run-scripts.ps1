<#
.SYNOPSIS
  Runs window scripts on the hidden desktop from a runner of its own: several scripts or folders in one call, the
  output redacted, one line per script at the end.

.DESCRIPTION
  The pitfalls this script removes:
  - "dotnet run --project tools\AxAutomate --no-build" runs the runner from its own bin folder, and a check started
    beside it (tools\upstream.ps1 -Verify, which builds that folder) cannot copy its files (MSB3027) and fails: here
    the runner is built into a folder of its own under %TEMP%, by the commit and the state of the runner's sources,
    and run from there, so nothing else's build meets it;
  - the runner takes one script or folder a call, and a loop of calls in a foreach statement cannot be redirected
    (PowerShell refuses *> after a statement): here any number of scripts and folders are given at once;
  - the output carries the account path, to be replaced by hand: here it goes through tools\redact.ps1.
  The runner's own lock (RunLock) still keeps two runs of the hidden desktop apart; a run waits for the one before.
  Each call writes one line of times (kind window; tools\time-log.ps1) with its folder as holder and the number of
  locks held as it began as inFlight, for tools\times.ps1 -Queue; the runner's wait at its own lock is not seen here.
  -Exe names the AxKit.exe to run (by default the scratch build, %TEMP%\axkit-scratch\program\AxKit.exe, and in a
  worktree a folder of its own beside it, program-<the worktree's name>); -Live adds
  the live scripts; -Inventory passes check, write,
  rewrite or off (check by default: with off, a run after a menu change would leave the command inventory
  unchecked; a check only reads it, names each row that changed, and says the command that writes them). -Full prints every line of the runs, not only the failures and the totals.
  A script that failed in a folder's run is played once more, alone, after the folder's last script (the runner's
  loop, AxAutomate.Core PlayedAgain): one line more for each, "Again alone, failed again" (the step and line; a fault
  of the script or the program, to find before the push) or "Again alone, passed" (the run or the computer's load:
  play it again by its file), and a last line with the two counts. The verdict stays the first playing's: the exit
  code, the inventory and the record do not change. Once, never more; -NoReplay turns it off. Each script or folder
  named here is a run of its own, so a script named by its file is a run of one and is never played twice. The
  scratch build is made again here when it is missing or older than the newest file under src (a run would otherwise
  play code older than the files it names).

  -Record writes the passes into docs\axKit\workflow-record.json, from a snapshot of the commit and never from the
  working tree (since 2026-12-22, docs/axKit/plan.md phase 2, 3a): the tree of HEAD (-Commit <id>: of that commit) is
  copied by git archive into %TEMP%\axkit-scratch\snapshot-<short id> (tools\window-run.ps1, Get-WindowSnapshot),
  AxKit and the runner are built there, the scripts named are played from there (a script that is not in the commit
  is refused), and the run's own record names the snapshot's commit, never with a +. At the end it is brought into
  the checkout's record goal by goal (the runner's --bring-record, WF-6.8): what the checkout recorded at a newer
  commit meanwhile stays. -RecordFile <path> brings it into that file instead (the script's tests, a trial run).
  Under -Inventory write or rewrite the command inventory and the workflow graph the snapshot's run wrote come home
  as whole files while the checkout's are still the commit's. What cannot come home plainly (a record that does not
  read or changed meanwhile; an inventory or graph the checkout changed since the commit) is written beside it in
  %TEMP%\axkit-work and said in the last lines, never lost in silence. The checkout is free while the scripts play.
  -Exe is refused with -Record and -Commit. -Commit without -Record plays the snapshot and records nothing; -Commit
  with -Record into the checkout's record is refused for a commit that is not HEAD or a commit before it (a pass of a
  later commit or of another branch would count as current for code this branch does not hold), and allowed into a
  -RecordFile of its own, which takes any commit. Each script or folder's record comes home as it ends, from the
  played file the first lines name, so that a run stopped later loses nothing before it. A commit made before the
  runner could write a record of its own (its tools\AxAutomate\Options.cs has no --record-file) is refused under
  -Record in one line, before any build.

  Exit code 0 when every script passed, 1 otherwise, 2 when the runner or the scratch build did not build (or the
  snapshot could not be made, a script is not in its commit, or the commit's runner has no --record-file), 3 when every script passed and the command inventory
  is stale, 4 when every script passed and a write or rewrite dropped rows of the command inventory (each named), 5
  when every script passed and a file the run wrote was written beside the checkout's. The script stays ASCII.

.EXAMPLE
  .\tools\run-scripts.ps1 tests\scripts\axTask\26-the-day-an-item-was-made.txt tests\scripts\axMedia
  .\tools\run-scripts.ps1 tests\scripts\axChatCloud\48-stream-live.txt -Live -Record
  .\tools\run-scripts.ps1 tests\scripts\axCalc\01-basics.txt -Record -RecordFile $env:TEMP\axkit-work\record-trial.json

.ROLE
  Group: window
  For: builder, coordinator
  Example: .\tools\run-scripts.ps1 tests\scripts\axCalc\01-basics.txt
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0, ValueFromRemainingArguments = $true)][string[]]$Scripts,
    [string]$Exe = '',
    [switch]$Live,
    [switch]$Record,
    [ValidateSet('check', 'write', 'rewrite', 'off')][string]$Inventory = 'check',
    [switch]$Full,
    [switch]$NoReplay,
    [string]$Commit = '',
    [string]$RecordFile = ''
)

$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$snapshot = $null
$targets = @($Scripts)
$repository = $root

if ($Record -or $Commit) {
    # A snapshot of the commit (tools\window-run.ps1): the program, the runner and the scripts all come from it, so
    # that the record names exactly the code that was played, and the checkout is free meanwhile.
    if ($Exe) { Write-Host 'Not run: -Exe goes with a run of the working tree; -Record and -Commit play the snapshot''s own build, so that the record names the code that was played.'; exit 2 }
    if ($RecordFile -and -not $Record) { Write-Host 'Not run: -RecordFile names the record a recorded run is brought into: it goes with -Record.'; exit 2 }
    . (Join-Path $PSScriptRoot 'window-run.ps1')
    $wanted = if ($Commit) { $Commit } else { 'HEAD' }
    # Into the checkout's record only a commit of this branch, HEAD or before it: tools\window-passes.ps1 would count a
    # pass of a later commit, or another branch's, as current for code the branch does not hold. A record file of its
    # own (-RecordFile) may hold any commit.
    if ($Commit -and $Record -and -not $RecordFile) {
        git -C $root rev-parse --verify --quiet "$Commit^{commit}" | Out-Null
        $known = $LASTEXITCODE -eq 0
        if ($known) { git -C $root merge-base --is-ancestor "$Commit^{commit}" HEAD | Out-Null }
        if (-not $known -or $LASTEXITCODE -ne 0) {
            Write-Host "Not run: $Commit is not HEAD or a commit before it, and its passes would count in docs\axKit\workflow-record.json for code this branch does not hold. Record it into a file of its own with -RecordFile, or check out its branch."
            exit 2
        }
    }
    $snapshot = Get-WindowSnapshot $root $wanted
    if (-not $snapshot.Folder) { Write-Host "Not run: $($snapshot.Line)."; exit 2 }
    # Each script or folder named is found in the snapshot by its place in the repository: one that is not in the
    # commit (a script not yet committed) is refused, never played from the working tree beside the snapshot.
    $targets = @()
    foreach ($one in $Scripts) {
        $whole = if ([IO.Path]::IsPathRooted($one)) { [IO.Path]::GetFullPath($one) } else { [IO.Path]::GetFullPath((Join-Path $root $one)) }
        $place = if ($whole.StartsWith($root + '\', [StringComparison]::OrdinalIgnoreCase)) { $whole.Substring($root.Length + 1) } else { '' }
        $there = if ($place) { Join-Path $snapshot.Folder $place } else { '' }
        if (-not $there -or -not (Test-Path -LiteralPath $there)) {
            Close-WindowSnapshot $snapshot
            Write-Host "Not run: $one is not in the commit $($snapshot.Short). Commit it first, or play the working tree without -Record."
            exit 2
        }
        $targets += $there
    }
    # A commit whose runner cannot write a record of its own would play and bring nothing home: refused before any build.
    $refusal = if ($Record) { Get-SnapshotRunnerRefusal $snapshot } else { '' }
    if ($refusal) {
        Close-WindowSnapshot $snapshot
        Write-Host "Not run: $refusal."
        exit 2
    }
    Write-Host "Playing the commit $($snapshot.Short) from a snapshot of its own; the checkout is free meanwhile."
    $built = Build-SnapshotRun $snapshot
    if (-not $built.Exe) {
        Close-WindowSnapshot $snapshot
        Write-Host 'The snapshot''s AxKit.exe or runner did not build: nothing played, and the record is as it was.'
        exit 2
    }
    $Exe = $built.Exe
    $runner = $built.Runner
    $repository = $snapshot.Folder
    $played = Join-Path $snapshot.Folder ".axkit-run\played-$PID.json"
    Remove-Item -LiteralPath $played -Force -ErrorAction SilentlyContinue
    $into = if ($RecordFile) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($RecordFile) } else { Join-Path $root 'docs\axKit\workflow-record.json' }
    if ($Record) { Write-Host "Each script's record is written into %TEMP%\axkit-scratch\snapshot-$($snapshot.Short)\.axkit-run\played-$PID.json and brought home when the script or folder ends." }
} else {
    # The program and the runner are built in the Test build, the one the window scripts play (tools\build-kind.ps1).
    . (Join-Path $PSScriptRoot 'build-kind.ps1')
    $named = [bool]$Exe
    if (-not $Exe) {
        # A worktree has a scratch build of its own, named after it: with one folder for all (until 2026-12-20) a builder's
        # run played whatever another checkout had built there last, and the older-than-the-code test below could not tell.
        $gitFolder = "$(git -C $root rev-parse --git-dir)".Trim()
        $scratchName = if ($gitFolder -match '[\\/]worktrees[\\/]([^\\/]+)$') { 'program-' + ($Matches[1] -replace '[^A-Za-z0-9-]', '-') } else { 'program' }
        $Exe = Join-Path $env:TEMP "axkit-scratch\$scratchName\AxKit.exe"
    }
    if ($named -and -not (Test-Path -LiteralPath $Exe)) { Write-Host "No AxKit.exe at $Exe."; exit 2 }
    # A build older than the code it would check (otherwise a run would play an older scratch build than the files it
    # names). The scratch build is then built again here, below, once the scripts are known to be there (until
    # 2026-12-16 the run ended with the build's command line, a step done by hand before most runs); an -Exe named on
    # purpose (an older release, a replay) is only said to be older.
    $sourceFiles = @(Get-ChildItem (Join-Path $root 'src') -Recurse -File -Include *.cs, *.csproj, *.json, *.resx | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    $newest = ($sourceFiles | Measure-Object -Property LastWriteTimeUtc -Maximum).Maximum
    $buildFirst = -not $named -and (-not (Test-Path -LiteralPath $Exe) -or ($newest -and (Get-Item -LiteralPath $Exe).LastWriteTimeUtc -lt $newest))
    if ($named -and $newest -and (Get-Item -LiteralPath $Exe).LastWriteTimeUtc -lt $newest) {
        Write-Host 'Note: the AxKit.exe named is older than the code under src.'
    }
    # Every script and folder there before anything runs: a guessed name would make the runner end in a stack trace.
    $absent = @($Scripts | Where-Object { -not (Test-Path -LiteralPath $_) -and -not (Test-Path -LiteralPath (Join-Path $root $_)) })
    if ($absent.Count -gt 0) {
        foreach ($one in $absent) {
            $folder = Split-Path $one -Parent
            $near = if ($folder -and (Test-Path -LiteralPath (Join-Path $root $folder))) { @(Get-ChildItem (Join-Path $root $folder) -Filter ((Split-Path $one -Leaf).Split('-')[0] + '*') | ForEach-Object { $_.Name }) } else { @() }
            Write-Host "No script or folder: $one$(if ($near.Count -gt 0) { ' (beside it: ' + ($near -join ', ') + ')' })"
        }
        exit 2
    }

    # The scratch build, made again when it is missing or older than the code. A scratch program still running holds its
    # files, and the build then fails: said in one line, and nothing is played on the older build.
    if ($buildFirst) {
        Write-Host 'Building AxKit into the scratch folder (it was missing or older than the code under src)...'
        & dotnet build (Join-Path $root 'src\AxKit') -c (Get-BuildKind 'play') -o (Split-Path $Exe -Parent) --nologo -v q 2>&1 | Where-Object { $_ -match ' error ' } | ForEach-Object { "$_" } | & (Join-Path $PSScriptRoot 'redact.ps1')
        $scratchBuilt = $LASTEXITCODE
        & dotnet build-server shutdown | Out-Null
        if ($scratchBuilt -ne 0 -or -not (Test-Path -LiteralPath $Exe)) { Write-Host "The scratch AxKit.exe did not build (a scratch program still running holds its files: end it, then run this again)."; exit 2 }
    }

    # The runner's own folder, named by the commit and by the newest change among its sources, so that a change made
    # since is built and an unchanged runner is not built twice.
    $sources = @(Get-ChildItem (Join-Path $root 'tools\AxAutomate'), (Join-Path $root 'src\AxAutomate.Core'), (Join-Path $root 'src\AxKit.Core') -Recurse -File -Include *.cs, *.csproj | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    $stamp = ($sources | Measure-Object -Property LastWriteTimeUtc -Maximum).Maximum.Ticks
    $head = "$(git -C $root rev-parse --short HEAD)".Trim()
    $runnerFolder = Join-Path $env:TEMP ("axkit-runner\" + $head + '-' + $stamp)
    $runner = Join-Path $runnerFolder 'AxAutomate.exe'
    if (-not (Test-Path -LiteralPath $runner)) {
        Write-Host 'Building the runner into a folder of its own...'
        & dotnet build (Join-Path $root 'tools\AxAutomate') -c (Get-BuildKind 'play') -o $runnerFolder --nologo -v q 2>&1 | Where-Object { $_ -match ' error ' } | ForEach-Object { "$_" }
        $built = $LASTEXITCODE
        & dotnet build-server shutdown | Out-Null
        if ($built -ne 0 -or -not (Test-Path -LiteralPath $runner)) { Write-Host 'The runner did not build.'; exit 2 }
    }
}

$results = New-Object System.Collections.Generic.List[string]
$failed = $false
$stale = $false
$dropped = $false
$beside = @()
# One line of times for the log (tools\time-log.ps1), as a window pass writes: the scripts' names, the seconds, the
# folder it ran from and how many locks were held as it started (the runner takes the window lock inside, so the wait
# there is not seen from here and is written as 0). Inside a try: nothing here changes the run's answer.
$scriptsStarted = Get-Date
$scriptsInFlight = -1
try {
    . (Join-Path $PSScriptRoot 'test-slot.ps1')
    $scriptsInFlight = Get-LocksInFlight
} catch { $scriptsInFlight = -1 }
try {
    for ($i = 0; $i -lt $targets.Count; $i++) {
        $arguments = @($targets[$i], '--exe', $Exe, '--inventory', $Inventory, '--repository', $repository)
        if ($Live) { $arguments += '--live' }
        if ($Record) { $arguments += @('--record', '--record-file', $played) }
        if ($NoReplay) { $arguments += '--no-replay' }
        $lines = @(& $runner @arguments 2>&1 | ForEach-Object { "$_" } | & (Join-Path $PSScriptRoot 'redact.ps1'))
        $code = $LASTEXITCODE
        if ($Full) {
            $lines | ForEach-Object { $_ }
        } else {
            $rows = $false
            foreach ($line in $lines) {
                # The stale rows follow the inventory's first line, indented: each is a row that changed; the dropped rows
                # of a write follow their own heading the same way.
                if ($line -match '^The command inventory (is stale|dropped)') { $rows = $true } elseif ($line -notmatch '^  ') { $rows = $false }
                if ($rows -or $line -match '^(FAIL \d+|  FAILED|FAILED:|Again alone|The command inventory|Rows this run)') {
                    if ($line.Length -gt 600) { $line.Substring(0, 600) + ' ...' } else { $line }
                }
            }
        }
        if ($code -eq 3) { $stale = $true }
        if ($code -eq 4) { $dropped = $true }
        $total = @($lines | Where-Object { $_ -match '^(PASS|FAILED):' } | Select-Object -Last 1)
        $goals = @($lines | Where-Object { $_ -match '^Goals:' } | Select-Object -Last 1)
        $results.Add("$($Scripts[$i]) : $(if ($total) { $total[0] } else { "exit $code" })$(if ($goals) { '; ' + $goals[0] } else { '' })")
        if ($code -ne 0 -and $code -ne 3 -and $code -ne 4) { $failed = $true }
        # Under -Record each script or folder's record comes home as it ends (WF-6.8), so that a run stopped later
        # loses nothing before it.
        if ($snapshot -and $Record) {
            $brought = Send-WindowRecord $runner $root $played $into $snapshot.Short
            $broughtLines = @($brought.Lines | & (Join-Path $PSScriptRoot 'redact.ps1'))
            if ($brought.Code -eq 0) { $broughtLines | ForEach-Object { Write-Host $_ } } else { $beside += $broughtLines }
        }
    }

    # What else the snapshot's run wrote comes home: under -Inventory write or rewrite the command inventory and the
    # workflow graph. What cannot come home plainly is written beside it in %TEMP%\axkit-work, said in the last lines.
    if ($snapshot -and ($Inventory -eq 'write' -or $Inventory -eq 'rewrite')) {
        foreach ($page in @('window-commands.json', 'workflow-graph.json')) {
            $line = Send-SnapshotPage $root $snapshot $page
            if ($line -and $line.StartsWith('Not brought')) { $beside += $line } elseif ($line) { Write-Host $line }
        }
    }
} finally {
    try {
        . (Join-Path $PSScriptRoot 'siblings.ps1')
        . (Join-Path $PSScriptRoot 'work-folders.ps1')
        . (Join-Path $PSScriptRoot 'time-log.ps1')
        $scriptNames = @($Scripts | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension("$_") })
        Write-TimeLine 'window' ($scriptNames -join ', ') $scriptsStarted (-not $failed) -Holder (Split-Path -Leaf $root) -InFlight $scriptsInFlight
    } catch { }
    if ($snapshot) { Close-WindowSnapshot $snapshot }
}

$results | ForEach-Object { $_ }
if ($stale) {
    $again = ($Scripts | ForEach-Object { if ($_ -match '\s') { "'$_'" } else { $_ } }) -join ' '
    Write-Host "The command inventory is stale: the rows above changed. Write them with: .\tools\run-scripts.ps1 $again -Inventory write; then .\tools\workflows.ps1, and commit both with the change."
}
if ($dropped) {
    Write-Host 'The command inventory dropped the rows named above: read each before the file is committed.'
}
# What was written beside the checkout's files is said last: never a silent loss.
$beside | ForEach-Object { Write-Host $_ }
if ($failed) { exit 1 }
if ($beside.Count -gt 0) { exit 5 }
if ($stale) { exit 3 }
if ($dropped) { exit 4 }
exit 0
