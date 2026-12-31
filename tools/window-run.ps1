<#
.SYNOPSIS
  The functions that run an app's automated window checks with the record on: from a snapshot of a commit, so that the
  checkout stays free while they run, for tools\window-passes.ps1 -Run (the apps whose windows changed) and
  tools\run-scripts.ps1 -Record.

.DESCRIPTION
  Dot-source it. The functions, each given the repository's root (the checkout, or a snapshot's folder):

    Get-WindowScripts <root> <app>          the scripts of tests\scripts\<app>: Run, the ones a run plays, and Live,
                                            the ones it leaves out
    Get-WindowSnapshot <root> [<commit>] [<base>]
                                            the tree of a commit (HEAD by default) in a folder of its own,
                                            %TEMP%\axkit-scratch\snapshot-<short id> (or under <base>): Folder, Commit
                                            (the full id), Short, and Line, why there is none when Folder is empty
    Get-SnapshotRunnerRefusal <snapshot>    the line that refuses a commit whose runner has no --record-file (one made
                                            before 2026-12-22), before any build; empty otherwise
    Build-SnapshotRun <snapshot>            AxKit and the runner built inside the snapshot, into its own .axkit-run
                                            folder: Exe and Runner, both empty when a build failed (its lines printed)
    Close-WindowSnapshot <snapshot>         the snapshot no longer in use by this run
    Invoke-WindowScripts <root> <runner> <exe> <app> <played>
                                            runs the app's scripts on the hidden desktop with --record into the file
                                            <played> and returns App, Ran, LeftOut, Failed (the scripts' names) and
                                            Line, the one line to print
    Send-WindowRecord <runner> <checkout> <played> <into>
                                            the record the run wrote brought into <into> goal by goal (the runner's
                                            --bring-record, WF-6.8): Code (0 brought, 5 written beside) and Lines

  Why a snapshot (docs/axKit/plan.md, phase 2, 3a; measured the night of 2026-12-21: the checkout stood still about
  six hours): a run played from the working tree records the commit with a + as soon as a file under src or tests
  changes under it, and such a pass counts for nothing, so nothing could be changed in the checkout while the scripts
  played. The snapshot is git archive's tree of the commit, copied whole, with the commit's id written beside it
  (.axkit-snapshot, after the tree is whole), never a git worktree (made by the coordinator alone): the program and
  the runner are built there and the scripts played from there, so the record names exactly the commit whose code
  was played, and the checkout is free. A snapshot is reused when it is there and whole (its .axkit-snapshot names
  the same commit) and made again otherwise; a snapshot of an older commit (an ancestor) is removed by the run that
  makes a newer one, unless a live run still uses it or it holds a record a stopped run never brought home (named,
  with the command that brings it, at every run of any commit). A junction or link of a snapshot's name is never
  removed with -Recurse, which in Windows PowerShell 5.1 would empty what it points to, and a tree is removed by a walk
  that stops at every junction or link inside it (Remove-ScratchTree). A reused snapshot is judged by its marker and
  its three pages alone, never its src and tools (a limit accepted, user-workflows.md WF-6.8). Its builds are reused only when they are marked built for that
  commit; a build that fails leaves no mark, so an older build is never played. Two runs that want the same snapshot
  take turns through its lock file beside it.

  A live script is one whose "# Needs:" line, among the comment lines at its head, names Claude Code signed in, the
  network or GitHub: it would start the real Claude Code or ask a server, so it is run only by a person or the
  assistant who means to (docs/axKit/automation.md). The scripts whose line says "no Claude Code, no network" play a
  stand-in and are run. An app with a live script is run script by script, the others by their folder in one run.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\window-run.ps1
#>

# What a "# Needs:" line says of a script that is never run unattended.
$script:LiveNeed = 'Claude Code signed in|the network|GitHub'

# The file at the top of a snapshot that names its commit: tools\AxAutomate\RecordRun.cs reads it under the same name
# (SnapshotMarker), and WindowSnapshotScriptTests holds the two to each other.
$script:SnapshotMarker = '.axkit-snapshot'

# The program and the runner of a snapshot are built in the Test build, the one the window scripts play
# (tools\build-kind.ps1).
. (Join-Path $PSScriptRoot 'build-kind.ps1')

function Get-WindowScripts([string]$Root, [string]$AppName) {
    $folder = Join-Path $Root "tests\scripts\$AppName"
    $run = @()
    $live = @()
    if (Test-Path -LiteralPath $folder) {
        foreach ($file in @(Get-ChildItem -LiteralPath $folder -Filter '*.txt' -File | Sort-Object Name)) {
            $isLive = $false
            foreach ($line in [IO.File]::ReadAllLines($file.FullName)) {
                # The head of a script is its comment lines; the first step ends it.
                if ($line -notmatch '^#') { break }
                if ($line -match '^# Needs:' -and $line -match $script:LiveNeed) { $isLive = $true }
            }
            if ($isLive) { $live += $file } else { $run += $file }
        }
    }
    return [pscustomobject]@{ Folder = $folder; Run = $run; Live = $live }
}

# The folders of tests\scripts that are no app's (those of axKit Tools' scripts), found by reading the folder: each
# with Name and Code, the folders of the code its scripts drive. That is src\AxKit, the shared windows and code, and
# each app its scripts open, read from the lines "start <verb>", "launch <verb>", "mcp start" and
# mcp call axkit_open {"app":"<verb>"}; a folder whose scripts name a verb no app has, or none, stands on all of src.
function Get-OtherScriptFolders([string]$Root, $Apps) {
    $scripts = Join-Path $Root 'tests\scripts'
    if (-not (Test-Path -LiteralPath $scripts)) { return }
    $names = @($Apps | ForEach-Object { $_.Name })
    foreach ($folder in @(Get-ChildItem -LiteralPath $scripts -Directory | Sort-Object Name)) {
        if ($names -contains $folder.Name) { continue }
        $files = @(Get-ChildItem -LiteralPath $folder.FullName -Filter '*.txt' -File)
        if ($files.Count -eq 0) { continue }
        $verbs = @{}
        foreach ($file in $files) {
            foreach ($line in [IO.File]::ReadAllLines($file.FullName)) {
                if ($line -cmatch '^(?:start|launch)\s+(\S+)') { $verbs[$Matches[1]] = $true }
                elseif ($line -cmatch '^mcp\s+start\b') { $verbs['mcp'] = $true }
                elseif ($line -cmatch '^mcp\s+call\s+axkit_open\b.*"app"\s*:\s*"([^"]*)"') { $verbs[$Matches[1]] = $true }
            }
        }
        $code = @('src/AxKit', 'src/AxKit.Forms', 'src/AxKit.Core')
        $unread = $verbs.Count -eq 0
        foreach ($verb in $verbs.Keys) {
            $app = @($Apps | Where-Object { $_.Verb -ceq $verb })
            if ($app.Count -eq 0) { $unread = $true; continue }
            $code += "src/$($app[0].Project)", "src/$($app[0].Project).Core"
        }
        if ($unread) { $code = @('src') }
        [pscustomobject]@{ Name = $folder.Name; Code = $code }
    }
}

# An exclusive hold on a lock file, waited for up to an hour (a build of the program takes minutes); with -NoWait none
# is waited for. The open file is the hold, so a process that ends lets it go whatever way it ended.
function Lock-SnapshotFile([string]$Path, [switch]$NoWait) {
    $until = (Get-Date).AddHours(1)
    while ($true) {
        try {
            return [IO.File]::Open($Path, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        } catch {
            if ($NoWait -or (Get-Date) -gt $until) { return $null }
            Start-Sleep -Milliseconds 500
        }
    }
}

# Whether a folder is the whole snapshot of the commit: its .axkit-snapshot, written after the tree was whole, names
# that commit on its first line. A folder of the same name with another commit's id, or none, is not.
function Test-WindowSnapshot([string]$Folder, [string]$Commit) {
    $marker = Join-Path $Folder $script:SnapshotMarker
    if (-not (Test-Path -LiteralPath $marker -PathType Leaf)) { return $false }
    $lines = @([IO.File]::ReadAllLines($marker))
    return ($lines.Count -gt 1 -and $lines[0].Trim() -ceq $Commit)
}

# The pages a run of the snapshot writes inside its tree (the command inventory and the graph under --inventory write,
# and the record of an older runner): a reused snapshot must hold them as the commit has them, since a run stopped
# before tools\run-scripts.ps1 put them back would otherwise leave a tree that reads as whole and is not the commit's.
# Each is compared with the commit's blob by git hash-object, which reads the file as git would add it.
$script:SnapshotPages = @('docs/axKit/window-commands.json', 'docs/axKit/workflow-graph.json', 'docs/axKit/workflow-record.json')

function Test-SnapshotPages([string]$Root, [string]$Folder, [string]$Commit) {
    foreach ($page in $script:SnapshotPages) {
        $file = Join-Path $Folder ($page -replace '/', '\')
        $blob = "$(git -C $Root rev-parse --verify --quiet "${Commit}:$page")".Trim()
        $there = Test-Path -LiteralPath $file -PathType Leaf
        if ($blob -eq '') { if ($there) { return $false } else { continue } }
        if (-not $there) { return $false }
        $ours = "$(git -C $Root hash-object "--path=$page" $file)".Trim()
        if ($ours -cne $blob) { return $false }
    }
    return $true
}

# A path as the lines say it: the temporary folder as %TEMP%, so that no line names the account.
function Get-ShownPath([string]$Path) {
    $temp = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\')
    if ($Path.StartsWith($temp + '\', [StringComparison]::OrdinalIgnoreCase)) { return '%TEMP%' + $Path.Substring($temp.Length) }
    return $Path
}

# Whether an entry is a junction or a link: Windows PowerShell 5.1 removing one with -Recurse would empty the folder it
# points to, so none is ever removed that way.
function Test-ReparsePoint([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue
    return ($null -ne $item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0)
}

# An entry and everything under it removed by a walk that stops at every junction or link: a link, to a folder or a
# file, is removed itself (RemoveDirectory or DeleteFile on the link), never what it points to, and nothing under it is
# walked. Remove-Item -Recurse in Windows PowerShell 5.1 goes through a junction inside the tree and empties its target
# (the second reading of the snapshot, 2026-12-22). What cannot be removed (a file a program holds) is left quietly;
# the callers look whether the folder is gone.
function Remove-TreeStoppingAtLinks([IO.FileSystemInfo]$Entry) {
    $isLink = ($Entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0
    $isFolder = $Entry -is [IO.DirectoryInfo]
    if ($isFolder -and -not $isLink) {
        $children = @()
        try { $children = @($Entry.GetFileSystemInfos()) } catch { $children = @() }
        foreach ($child in $children) { Remove-TreeStoppingAtLinks $child }
    }
    try {
        if ($isFolder) {
            [IO.Directory]::Delete($Entry.FullName, $false)
        } else {
            # A read-only file is made writable first; a link's own attributes are left, since setting them could reach
            # what it points to.
            if (-not $isLink -and ($Entry.Attributes -band [IO.FileAttributes]::ReadOnly) -ne 0) { $Entry.Attributes = [IO.FileAttributes]::Normal }
            [IO.File]::Delete($Entry.FullName)
        }
    } catch { }
}

# A folder of the scratch removed with what it holds; a junction or link of the name is left, named in one line, and
# the answer is $false. Every removal of a tree here goes through it, and its walk stops at every junction or link
# inside the tree (Remove-TreeStoppingAtLinks).
function Remove-ScratchTree([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return $true }
    if (Test-ReparsePoint $Path) {
        Write-Host "Left: $(Get-ShownPath $Path) is a junction or link, never removed with what it points to: remove the link itself by hand (rmdir), never with what it holds."
        return $false
    }
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue
    if ($null -ne $item) { Remove-TreeStoppingAtLinks $item }
    return $true
}

# The records a stopped run never brought home, in a snapshot's .axkit-run: each named in one line with the command
# that brings it, but for the record of a live run of another process, which brings its own. The number of records
# there, live or not.
function Write-UnbroughtRecords([string]$Folder, [string]$After = '') {
    $records = @(Get-ChildItem -LiteralPath (Join-Path $Folder '.axkit-run') -Filter 'played-*.json' -File -ErrorAction SilentlyContinue)
    foreach ($file in $records) {
        if ($file.Name -match '^played-(\d+)\.json$' -and [long]$Matches[1] -ne $PID -and [long]$Matches[1] -le [int]::MaxValue -and
            (Get-Process -Id ([int]$Matches[1]) -ErrorAction SilentlyContinue)) { continue }
        Write-Host "Kept: the snapshot $(Split-Path -Leaf $Folder) holds a record a stopped run never brought home, $(Get-ShownPath $file.FullName): bring it with dotnet run --project tools\AxAutomate -c $(Get-BuildKind 'play') -- --bring-record <that file>, then delete it$After."
    }
    return $records.Count
}

# Whether the runner of a snapshot's commit can write a record of its own (--record-file, since 2026-12-22): a commit
# made before it would play and then bring nothing home. The line that refuses it, or nothing.
function Get-SnapshotRunnerRefusal($Snapshot) {
    $options = Join-Path $Snapshot.Folder 'tools\AxAutomate\Options.cs'
    if ((Test-Path -LiteralPath $options -PathType Leaf) -and [IO.File]::ReadAllText($options).Contains('--record-file')) { return '' }
    return "the commit $($Snapshot.Short) was made before the runner could write a record of its own (its tools\AxAutomate\Options.cs has no --record-file), so its record could not come home: play a later commit, or the working tree without -Record"
}

# Whether a live process of this computer uses the snapshot: an in-use file of its own, named by its process id.
function Test-SnapshotInUse([string]$Folder) {
    $run = Join-Path $Folder '.axkit-run'
    if (-not (Test-Path -LiteralPath $run)) { return $false }
    foreach ($file in @(Get-ChildItem -LiteralPath $run -Filter 'in-use-*' -File)) {
        if ($file.Name -match '^in-use-(\d+)$' -and [int]$Matches[1] -ne $PID -and (Get-Process -Id ([int]$Matches[1]) -ErrorAction SilentlyContinue)) { return $true }
    }
    return $false
}

function Get-WindowSnapshot([string]$Root, [string]$Commit = 'HEAD', [string]$Base = '') {
    if ($Base -eq '') { $Base = Join-Path $env:TEMP 'axkit-scratch' }
    $none = { param($why) [pscustomobject]@{ Folder = ''; Commit = ''; Short = ''; Base = $Base; Line = $why } }
    $before = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $full = "$(git -C $Root rev-parse --verify --quiet "$Commit^{commit}")".Trim()
        if ($LASTEXITCODE -ne 0 -or $full -eq '') { return (& $none "no commit $Commit in this repository") }
        $short = "$(git -C $Root rev-parse --short $full)".Trim()
        New-Item -ItemType Directory -Force -Path $Base | Out-Null
        $folder = Join-Path $Base "snapshot-$short"

        $lock = Lock-SnapshotFile (Join-Path $Base "snapshot-$short.lock")
        if (-not $lock) { return (& $none "another run held the snapshot of $short for an hour") }
        try {
            $whole = Test-WindowSnapshot $folder $full
            if ($whole -and -not (Test-SnapshotPages $Root $folder $full) -and (Test-SnapshotInUse $folder)) {
                return (& $none "the snapshot of $short is in use by another run that writes its pages; run again once it ended")
            }
            if (-not $whole -or -not (Test-SnapshotPages $Root $folder $full)) {
                # Made in a folder of this process's own, then put in place whole: a run that stops halfway leaves only
                # its partial folder, which a later run removes.
                $partial = "$folder.partial-$PID"
                if (-not (Remove-ScratchTree $partial)) { return (& $none "the folder snapshot-$short.partial-$PID under the scratch folder is a junction or link") }
                if (Test-ReparsePoint $folder) { return (& $none "the folder snapshot-$short under the scratch folder is a junction or link, never removed with what it points to: remove the link itself, then run again") }
                New-Item -ItemType Directory -Path $partial | Out-Null
                $tarFile = "$partial.tar"
                git -C $Root archive --format=tar -o $tarFile $full
                if ($LASTEXITCODE -ne 0) { return (& $none "git archive did not write the tree of $short") }
                & (Join-Path $env:SystemRoot 'System32\tar.exe') -x -f $tarFile -C $partial
                $unpacked = $LASTEXITCODE
                Remove-Item -LiteralPath $tarFile -Force
                if ($unpacked -ne 0) { return (& $none "the tree of $short did not unpack") }
                [IO.File]::WriteAllText((Join-Path $partial $script:SnapshotMarker), "$full`n$short`n")
                # A record a stopped run never brought home goes with the snapshot into the new tree, never with the old.
                $records = @(Get-ChildItem -LiteralPath (Join-Path $folder '.axkit-run') -Filter 'played-*.json' -File -ErrorAction SilentlyContinue)
                if ($records.Count -gt 0) {
                    New-Item -ItemType Directory -Force -Path (Join-Path $partial '.axkit-run') | Out-Null
                    foreach ($record in $records) { Copy-Item -LiteralPath $record.FullName -Destination (Join-Path $partial ".axkit-run\$($record.Name)") }
                }
                # A folder of the name that is not whole (a stopped run, another commit's id) goes: it is no snapshot.
                $null = Remove-ScratchTree $folder
                # A leftover that could not go would take the new tree inside it: refused, never played.
                if (Test-Path -LiteralPath $folder) { return (& $none "the folder snapshot-$short under the scratch folder holds files that could not be removed (a program of it still running?): end it or remove the folder, then run again") }
                Move-Item -LiteralPath $partial -Destination $folder
                if (-not (Test-WindowSnapshot $folder $full)) { return (& $none "the snapshot of $short could not be put in place") }
            }
            $run = Join-Path $folder '.axkit-run'
            New-Item -ItemType Directory -Force -Path $run | Out-Null
            [IO.File]::WriteAllText((Join-Path $run "in-use-$PID"), "$full`n")
            # A record a stopped run of this same commit left: named now, as a run of an older commit's would be.
            $null = Write-UnbroughtRecords $folder
        } finally {
            $lock.Dispose()
        }

        Remove-OlderSnapshots $Root $Base $full $folder
        return [pscustomobject]@{ Folder = $folder; Commit = $full; Short = $short; Base = $Base; Line = '' }
    } finally {
        $ErrorActionPreference = $before
    }
}

# The snapshots under the base that are older than this one (their commit an ancestor of it), and the partial folders
# of runs that ended: removed, each under its own lock and only when no live run uses it. A snapshot whose commit is no
# ancestor (another branch, another repository's) is left as it is.
function Remove-OlderSnapshots([string]$Root, [string]$Base, [string]$Commit, [string]$Keep) {
    foreach ($other in @(Get-ChildItem -LiteralPath $Base -Directory -Filter 'snapshot-*')) {
        if ($other.FullName -eq $Keep) { continue }
        # A junction or link of such a name is never removed with -Recurse (it would empty what it points to): named.
        if ($other.Name -match '^snapshot-[0-9a-f]+(\.partial-\d+)?$' -and (Test-ReparsePoint $other.FullName)) {
            $null = Remove-ScratchTree $other.FullName
            continue
        }
        if ($other.Name -match '^snapshot-[0-9a-f]+\.partial-(\d+)$') {
            if (-not (Get-Process -Id ([int]$Matches[1]) -ErrorAction SilentlyContinue)) {
                $null = Remove-ScratchTree $other.FullName
            }
            continue
        }
        if ($other.Name -notmatch '^snapshot-[0-9a-f]+$') { continue }
        $marker = Join-Path $other.FullName $script:SnapshotMarker
        if (Test-Path -LiteralPath $marker -PathType Leaf) {
            $theirs = "$(@([IO.File]::ReadAllLines($marker))[0])".Trim()
            if ($theirs -eq '' -or $theirs -ceq $Commit) { continue }
            git -C $Root rev-parse --verify --quiet "$theirs^{commit}" | Out-Null
            if ($LASTEXITCODE -ne 0) { continue }
            git -C $Root merge-base --is-ancestor $theirs $Commit
            if ($LASTEXITCODE -ne 0) { continue }
        }
        # A folder of the name without its .axkit-snapshot is a removal that stopped halfway: no snapshot, and it goes.
        $lockPath = Join-Path $Base "$($other.Name).lock"
        $lock = Lock-SnapshotFile $lockPath -NoWait
        if (-not $lock) { continue }
        try {
            if (Test-SnapshotInUse $other.FullName) { continue }
            # A record a stopped run never brought home keeps its snapshot, named with the command that brings it.
            if ((Write-UnbroughtRecords $other.FullName ', and the snapshot goes with the next run') -gt 0) { continue }
            # The id first, so that a removal that stops halfway never leaves a folder that reads as whole.
            Remove-Item -LiteralPath $marker -Force -ErrorAction SilentlyContinue
            $null = Remove-ScratchTree $other.FullName
        } finally {
            $lock.Dispose()
        }
        Remove-Item -LiteralPath $lockPath -Force -ErrorAction SilentlyContinue
    }
}

function Close-WindowSnapshot($Snapshot) {
    if (-not $Snapshot -or -not $Snapshot.Folder) { return }
    Remove-Item -LiteralPath (Join-Path $Snapshot.Folder ".axkit-run\in-use-$PID") -Force -ErrorAction SilentlyContinue
}

function Build-SnapshotRun($Snapshot) {
    $run = Join-Path $Snapshot.Folder '.axkit-run'
    $exe = Join-Path $run 'program\AxKit.exe'
    $runner = Join-Path $run 'runner\AxAutomate.exe'
    $built = Join-Path $run 'built'
    $lock = Lock-SnapshotFile (Join-Path $Snapshot.Base "snapshot-$($Snapshot.Short).lock")
    if (-not $lock) {
        Write-Host "Another run held the snapshot of $($Snapshot.Short) for an hour."
        return [pscustomobject]@{ Exe = ''; Runner = '' }
    }
    # A failing build writes to the error stream, which Windows PowerShell would turn into an exception under Stop;
    # the exit code is the check.
    $before = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        # Built for this commit before, both whole: played again. The mark is written only after both builds passed.
        if ((Test-Path -LiteralPath $built) -and "$([IO.File]::ReadAllText($built))".Trim() -ceq $Snapshot.Commit -and
            (Test-Path -LiteralPath $exe) -and (Test-Path -LiteralPath $runner)) {
            return [pscustomobject]@{ Exe = $exe; Runner = $runner }
        }
        Remove-Item -LiteralPath $built -Force -ErrorAction SilentlyContinue
        $output = @(& dotnet build (Join-Path $Snapshot.Folder 'src\AxKit\AxKit.csproj') -c (Get-BuildKind 'play') -o (Join-Path $run 'program') --nologo -v q 2>&1 | ForEach-Object { "$_" })
        $ok = $LASTEXITCODE -eq 0 -and (Test-Path -LiteralPath $exe)
        if ($ok) {
            $output = @(& dotnet build (Join-Path $Snapshot.Folder 'tools\AxAutomate\AxAutomate.Runner.csproj') -c (Get-BuildKind 'play') -o (Join-Path $run 'runner') --nologo -v q 2>&1 | ForEach-Object { "$_" })
            $ok = $LASTEXITCODE -eq 0 -and (Test-Path -LiteralPath $runner)
        }
        # The build servers end with the builds, so that none is left idle behind them.
        & dotnet build-server shutdown | Out-Null
        if (-not $ok) {
            $output | Where-Object { $_ -match ' error |error MSB|error CS' } | Select-Object -First 20 | ForEach-Object { Write-Host $_ }
            return [pscustomobject]@{ Exe = ''; Runner = '' }
        }
        [IO.File]::WriteAllText($built, "$($Snapshot.Commit)`n")
        return [pscustomobject]@{ Exe = $exe; Runner = $runner }
    } finally {
        $ErrorActionPreference = $before
        $lock.Dispose()
    }
}

function Invoke-WindowScripts([string]$Root, [string]$Runner, [string]$Exe, [string]$AppName, [string]$Played) {
    $scripts = Get-WindowScripts $Root $AppName
    $leftOut = @($scripts.Live).Count
    $said = if ($leftOut -gt 0) { " $leftOut live script(s) left out." } else { '' }
    if (@($scripts.Run).Count -eq 0) {
        $why = if ($leftOut -gt 0) { 'every script of it is live' } else { 'it has no scripts' }
        return [pscustomobject]@{ App = $AppName; Ran = 0; LeftOut = $leftOut; Failed = @(); Line = "${AppName}: nothing run, $why.$said" }
    }

    # The folder in one run; with a live script in it, the others one by one, so that no live one is ever started.
    $targets = if ($leftOut -eq 0) { @($scripts.Folder) } else { @($scripts.Run | ForEach-Object { $_.FullName }) }
    $failed = @()
    $inventoryStale = $false
    $before = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        foreach ($target in $targets) {
            $output = @(& $Runner $target --exe $Exe --repository $Root --record --record-file $Played 2>&1 | ForEach-Object { "$_" })
            $code = $LASTEXITCODE
            if ($code -eq 3) { $inventoryStale = $true }
            if ($code -eq 0 -or $code -eq 3) { continue }
            if ((Test-Path -LiteralPath $target -PathType Leaf)) {
                $failed += [IO.Path]::GetFileName($target)
                continue
            }
            # A folder's run names its failing scripts in one line: "FAILED: 2 of 9 script(s): a.txt, b.txt".
            $line = @($output | Where-Object { $_ -match '^FAILED: \d+ of \d+ script\(s\): (.+)$' }) | Select-Object -Last 1
            if ($line -and $line -match '^FAILED: \d+ of \d+ script\(s\): (.+)$') { $failed += @($Matches[1] -split ', ') }
            else { $failed += "the run could not start (exit code $code)" }
        }
    } finally {
        $ErrorActionPreference = $before
    }

    $ran = @($scripts.Run).Count
    $line = if ($failed.Count -eq 0) { "${AppName}: passed, $ran script(s).$said" } else { "${AppName}: FAILED: $($failed -join ', ').$said" }
    if ($inventoryStale) { $line += ' The command inventory is stale: a run with --inventory write, then tools\workflows.ps1.' }
    return [pscustomobject]@{ App = $AppName; Ran = $ran; LeftOut = $leftOut; Failed = $failed; Line = $line }
}

# A page of docs\axKit that a run of the snapshot wrote (under --inventory write or rewrite: window-commands.json, the
# command inventory, and workflow-graph.json, the graph) brought into the checkout as a whole file, while the
# checkout's is still the commit's; when the checkout changed it since the commit, the run's file is written beside it
# in %TEMP%\axkit-work instead. Either way the snapshot's file is put back to the commit's, so that a later run that
# reuses the snapshot plays the commit's tree. The line that says what became of it ("Not brought: ..." when it went
# beside), or nothing when the run left the page as the commit has it.
function Send-SnapshotPage([string]$Root, $Snapshot, [string]$Page) {
    $ours = Join-Path $Snapshot.Folder "docs\axKit\$Page"
    $checkoutPage = Join-Path $Root "docs\axKit\$Page"
    if (-not (Test-Path -LiteralPath $ours)) { return '' }
    # The commit's own copy, out of git as bytes (git archive, as the snapshot was made): a pipe through PowerShell
    # would decode the text in the console's code page.
    $base = Join-Path $Snapshot.Folder ".axkit-run\commit-pages-$PID"
    if (-not (Remove-ScratchTree $base)) { return "Not brought: docs\axKit\$Page, since the run's working folder in the snapshot is a junction or link." }
    New-Item -ItemType Directory -Path $base | Out-Null
    $before = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $tarFile = Join-Path $base 'page.tar'
        $work = Join-Path $env:TEMP 'axkit-work'
        $name = [IO.Path]::GetFileNameWithoutExtension($Page) + "-$($Snapshot.Short)-$(Get-Date -Format 'yyyyMMdd-HHmmss').json"
        git -C $Root archive --format=tar -o $tarFile $Snapshot.Commit -- "docs/axKit/$Page" 2>$null
        if ($LASTEXITCODE -ne 0) {
            # The commit has no such page: the run made it, and it leaves the snapshot for the work folder.
            New-Item -ItemType Directory -Force -Path $work | Out-Null
            Move-Item -LiteralPath $ours -Destination (Join-Path $work $name) -Force
            return "Not brought: docs\axKit\$Page, which the commit $($Snapshot.Short) does not have, so the run's file is written beside it, %TEMP%\axkit-work\${name}."
        }
        & (Join-Path $env:SystemRoot 'System32\tar.exe') -x -f $tarFile -C $base
        $committed = Join-Path $base "docs\axKit\$Page"
        $lf = { param($path) if (Test-Path -LiteralPath $path) { [IO.File]::ReadAllText($path).Replace("`r`n", "`n") } else { $null } }
        $oursText = & $lf $ours
        $commitText = & $lf $committed
        if ($oursText -ceq $commitText) { return '' }
        $checkoutText = & $lf $checkoutPage
        if ($checkoutText -ceq $commitText) {
            [IO.File]::WriteAllBytes($checkoutPage, [IO.File]::ReadAllBytes($ours))
            $said = "docs\axKit\${Page}: the run's file brought into the checkout whole (the checkout's was still the commit's)."
        } else {
            New-Item -ItemType Directory -Force -Path $work | Out-Null
            [IO.File]::WriteAllBytes((Join-Path $work $name), [IO.File]::ReadAllBytes($ours))
            $said = "Not brought: docs\axKit\$Page changed in the checkout since the commit $($Snapshot.Short), so the run's file is written beside it, %TEMP%\axkit-work\${name}: compare the two and write the rows again with a run of the working tree."
        }
        [IO.File]::WriteAllBytes($ours, [IO.File]::ReadAllBytes($committed))
        return $said
    } finally {
        $ErrorActionPreference = $before
        $null = Remove-ScratchTree $base
    }
}

# After the bringing the played file goes, so that the next app or script starts a file of its own: brought (0), or
# copied beside by the runner (5), or, when the runner ended any other way (it crashed, it could not start), copied
# beside here, with the line that names the copy; the code is then 5 as well. Nothing of a run is lost in silence.
function Send-WindowRecord([string]$Runner, [string]$Checkout, [string]$Played, [string]$Into, [string]$Short = 'snapshot') {
    if (-not (Test-Path -LiteralPath $Played)) { return [pscustomobject]@{ Code = 0; Lines = @('Nothing to bring: the run recorded no goal.') } }
    $before = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $lines = @(& $Runner --bring-record $Played --into $Into --repository $Checkout 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
        if ($code -ne 0 -and $code -ne 5) {
            $work = Join-Path $env:TEMP 'axkit-work'
            $name = "workflow-record-$Short-$(Get-Date -Format 'yyyyMMdd-HHmmss-fff').json"
            $copy = Join-Path $work $name
            # A folder or copy that cannot be made throws; what is there afterwards is the check.
            try {
                New-Item -ItemType Directory -Force -Path $work -ErrorAction Stop | Out-Null
                Copy-Item -LiteralPath $Played -Destination $copy -Force -ErrorAction Stop
            } catch { }
            $ended = $code
            $code = 5
            # The played file goes only once its copy is there whole: a copy that failed leaves it where it is, named.
            if (-not (Test-Path -LiteralPath $copy -PathType Leaf) -or (Get-Item -LiteralPath $copy).Length -ne (Get-Item -LiteralPath $Played).Length) {
                $lines += "Not brought: the bringing ended with exit code $ended, and the run's own record could not be copied beside either: it stays at $(Get-ShownPath $Played): bring it with dotnet run --project tools\AxAutomate -c $(Get-BuildKind 'play') -- --bring-record <that file>, then delete it."
                return [pscustomobject]@{ Code = $code; Lines = $lines }
            }
            $lines += "Not brought: the bringing ended with exit code $ended. The run's own record is copied beside, %TEMP%\axkit-work\${name}: bring it with dotnet run --project tools\AxAutomate -c $(Get-BuildKind 'play') -- --bring-record <that file>."
        }
        Remove-Item -LiteralPath $Played -Force -ErrorAction SilentlyContinue
        return [pscustomobject]@{ Code = $code; Lines = $lines }
    } finally {
        $ErrorActionPreference = $before
    }
}
