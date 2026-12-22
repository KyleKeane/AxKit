<#
.SYNOPSIS
  Runs the app scripts with NVDA listening: the NVDA test plans as the assistant runs them (docs/axKit/automation.md,
  section 3).

.DESCRIPTION
  Builds AxKit.exe and the runner into %TEMP%\axkit-nvda (never the running app's bin), gathers the scripts of
  tests\scripts\<app> and tests\nvda-scripts (all apps, or the one named), and runs them with tools\AxAutomate --nvda:
  the windows come to the front of the user's desktop, the keys go through SendInput, and every announcement and focus
  move a script expects must also be spoken by NVDA, read from the axkitCapture add-on (tools\nvda-capture).

  It takes the keyboard and the mouse. Run it only at the user's word, after asking them to step away: it refuses to
  start (exit code 2) when NVDA is not running in this session (the sign-in screen's NVDA, in another, does not
  count), when the only NVDA of this session is an update's temporary copy (nvda_noUIAccess and the like, which load
  no add-on), while the screen is locked, when the installed capture add-on is not the repository's, and while
  Caps Lock is on (it types on the real keyboard, where every letter of a script would arrive as a capital). It
  speaks before it takes anything (the user's ask of 2026-11-21, after he touched the keyboard not knowing a pass
  was about to start): Windows' voice says at the script's start that a pass is being prepared, and right before
  the runner takes the keyboard it says one short sentence and counts from ten to one aloud; a key or a mouse move after the countdown's
  sentence began stops the pass for good (exit code 2), said in the same voice (tools\spoken-countdown.ps1, shared
  with tools\store-screenshots.ps1). -WarningOnly plays the warning and the countdown alone, and starts nothing.
  -Inventory write and -Inventory rewrite are refused (exit code 2): they would crawl the workflow graph on the
  user's own desktop; the inventory is written on the hidden desktop (tools\run-scripts.ps1 -Live -Inventory write). Windows' voice then repeats the warning through the run, with the number
  of the test that runs, how many remain and about how long they take, and says
  when it is over. The report is %TEMP%\axkit-nvda\report.md; the result
  lines are printed without the account's paths. Exit code 0 when every script passed.

  -Class workflow or -Class refinement plays the scripts of that class alone (docs/axKit/automation.md section 3, "Two
  classes"): a script of tests\nvda-scripts says its class on its "# Class:" line, and every script of tests\scripts
  is a workflow by its folder; another word is refused (exit code 2). -List prints the scripts the pass would play,
  each with its class, and ends: nothing is built, checked or spoken, and nothing takes the keyboard.

.EXAMPLE
  .\nvda-pass.ps1                 # every app's scripts and the NVDA-only scripts
  .\nvda-pass.ps1 axCalc          # tests\scripts\axCalc, and the NVDA-only scripts whose names start with axcalc
  .\nvda-pass.ps1 -NoBuild axDown # the last build again
  .\nvda-pass.ps1 -Skip axChatCloud  # every app but axChatCloud
  .\nvda-pass.ps1 -Only '*-stream-*', 'axMedia\03-playing.txt'   # only these scripts, heard again after a repair
  .\nvda-pass.ps1 axCalc -Inventory off                          # without the comparison with the command inventory
  .\nvda-pass.ps1 -Class refinement                              # the refinements of every app alone
  .\nvda-pass.ps1 axChatCloud -Class workflow -List              # the scripts it would play, and nothing started
#>
[CmdletBinding()]
param(
    # One app, by its folder name under tests\scripts (axCalc, axDown, ...); empty for all.
    [Parameter(Position = 0)]
    [string]$App = '',
    # Apps left out of a run of all, by folder name (axChatCloud: slow, and its replies need the network).
    [string[]]$Skip = @(),
    # Reuse the last build in %TEMP%\axkit-nvda.
    [switch]$NoBuild,
    # Only the scripts that match one of these patterns (wildcards as -like takes them), by the file's name
    # ('*-stream-*') or by its folder and name ('axMedia\03-playing.txt'), the NVDA-only scripts as zz-nvda\<name>:
    # for hearing again what a pass failed, after the repair, without the two hours of the whole pass.
    [string[]]$Only = @(),
    # The runner's --inventory mode for this pass: check or off; without it the runner's own default, check. write
    # and rewrite are refused with words (below): they also crawl the workflow graph, which must never run on the
    # user's own desktop. The rows of an app whose scripts are all live (axHelp) are written on the hidden desktop
    # too: tools\run-scripts.ps1 -Live plays those there.
    [ValidateSet('', 'check', 'write', 'rewrite', 'off')]
    [string]$Inventory = '',
    # The spoken warning and the countdown alone, for hearing them: nothing is built and no pass starts.
    [switch]$WarningOnly,
    # Only the scripts of one class, workflow or refinement (docs/axKit/automation.md section 3, "Two classes"); empty
    # for both. Another word is refused with a line, not by a ValidateSet, so that the refusal names the two.
    [string]$Class = '',
    # The scripts the pass would play, by folder and name with their class, and nothing else: nothing is built, checked
    # or spoken, and the keyboard is not taken (NvdaPassListTests run it so).
    [switch]$List
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$work = Join-Path $env:TEMP 'axkit-nvda'
$exe = Join-Path $work 'axkit\AxKit.exe'
$runner = Join-Path $work 'runner\AxAutomate.exe'

# -Inventory write and rewrite also write the workflow graph: the runner then crawls every place of each app's window
# (tools\AxAutomate, GraphRun), and under --nvda that crawl would run on the user's own desktop, with the keyboard
# taken for as long as it lasts. Refused here with words until the runner itself leaves the crawl out of this tier
# (its own change, in C#); the inventory is written on the hidden desktop, where the live scripts play as well.
if ($Inventory -eq 'write' -or $Inventory -eq 'rewrite') {
    Write-Host "Not started: -Inventory $Inventory also crawls the workflow graph, every place of each app's window, and with NVDA listening that crawl would run on your own desktop with the keyboard taken. Write the inventory on the hidden desktop instead, live scripts included: .\tools\run-scripts.ps1 <scripts or folders> -Live -Inventory $Inventory, then .\tools\workflows.ps1"
    exit 2
}

# The two classes of the scripts heard with NVDA (docs/axKit/automation.md section 3, "Two classes"): this line and
# NvdaClassTests hold the same two words.
$classNames = @('workflow', 'refinement')
if ($Class -ne '' -and $classNames -notcontains $Class) {
    Write-Host "Not started: $Class is no class of the scripts heard with NVDA. The two are workflow and refinement."
    exit 2
}

# The run takes the keyboard and the mouse, so the user must have stepped away (docs/axKit/automation.md section 3),
# and must hear that it is coming before it takes anything: Windows' own voice speaks from the script's start, and
# right before the runner takes the keyboard it says one sentence and counts from ten to one aloud; a key or a mouse
# move after that sentence began stops the pass for good. The voice, the countdown and why they are as they are:
# tools\spoken-countdown.ps1, which tools\store-screenshots.ps1 shares. The runner's own keys come later and are not
# asked about.
. (Join-Path $root 'tools\spoken-countdown.ps1')

# The countdown of this script, in its own words.
function Stop-WhenSomeoneIsThereForThePass {
    Stop-WhenSomeoneIsThere -Coming 'NVDA test pass. Press any key to stop it.' -Stopped 'Stopped. No test pass.' -Nothing 'No test pass.' -Again 'The run takes the keyboard: ask the user to step away, then start it again (-NoBuild runs the build that is there).'
}

if ($WarningOnly) {
    Write-Spoken 'Only the warning: nothing starts.' -Whole
    Write-Spoken 'NVDA test pass being prepared.' -Whole
    Stop-WhenSomeoneIsThereForThePass
    Write-Spoken 'Here the pass would start.' -Whole
    exit 0
}

# Gathering found nothing to play: said in Windows' voice, as every end without a pass, but for -List, which speaks
# nothing.
function Stop-WithoutPass([string]$Reason, [int]$ExitCode) {
    if (-not $List) { Write-Spoken 'No test pass.' -Whole }
    Write-Host $Reason
    exit $ExitCode
}

# A script is a file the runner would play and enter in the record: a .txt file with its "# Workflow:" line, or a
# workflow file. The other files of a folder go with it (message.txt beside axChatCloud's scripts is what one of them
# sends), for the scripts that read them.
function Test-PassScript($Candidate) {
    return ($Candidate.Name -like '*.workflow.json') -or
        ($Candidate.Extension -eq '.txt' -and @(Get-Content -LiteralPath $Candidate.FullName -TotalCount 3 | Where-Object { $_ -like '# Workflow:*' }).Count -gt 0)
}

# A script's class: a script of tests\nvda-scripts says it on its "# Class:" line among the comment lines at its head;
# every script of tests\scripts is a workflow by its folder. Empty when a script of tests\nvda-scripts says none
# (NvdaClassTests fails on such a script before it reaches a pass).
function Get-PassClass($Candidate) {
    if (-not $Candidate.NvdaOnly) { return 'workflow' }
    foreach ($head in @(Get-Content -LiteralPath $Candidate.File.FullName)) {
        if (-not $head.StartsWith('#')) { break }
        if ($head -match '^#\s*Class:\s*(\S+)\s*$') { return $Matches[1].ToLowerInvariant() }
    }
    return ''
}

# The scripts of the pass, gathered before anything is built or written, so that -List shows what a pass would play:
# each file with its place in the pass's folder (each app's folder of tests\scripts as it is, in the runner's order,
# then the scripts of tests\nvda-scripts whose names start with the app's in zz-nvda), and its name for -Only and the
# list, by its folder and name (zz-nvda\<name> for the NVDA-only ones). The folders carry the apps' spoken names
# (axCalc, axDown), matched whatever case is typed.
$apps = @(Get-ChildItem (Join-Path $root 'tests\scripts') -Directory |
    Where-Object { ($App -eq '' -or $_.Name -eq $App) -and $_.Name -notin $Skip })
if ($App -ne '' -and $apps.Count -eq 0) { Stop-WithoutPass "No scripts in tests\scripts\$App." 1 }
$gathered = @()
foreach ($folder in $apps) {
    foreach ($file in @(Get-ChildItem -LiteralPath $folder.FullName -Recurse -File)) {
        $gathered += [pscustomobject]@{ File = $file; NvdaOnly = $false; Place = $folder.Name + $file.FullName.Substring($folder.FullName.Length); Named = "$($file.Directory.Name)\$($file.Name)" }
    }
}
foreach ($file in @(Get-ChildItem (Join-Path $root 'tests\nvda-scripts') -Filter *.txt -File |
        Where-Object { $App -eq '' -or $_.Name.StartsWith($App, [StringComparison]::OrdinalIgnoreCase) })) {
    $gathered += [pscustomobject]@{ File = $file; NvdaOnly = $true; Place = "zz-nvda\$($file.Name)"; Named = "zz-nvda\$($file.Name)" }
}

# -Class and -Only: of what was gathered, the scripts of another class or that match no pattern are left out; the
# other files stay.
$chosen = @()
$playing = @()
foreach ($entry in $gathered) {
    if (-not (Test-PassScript $entry.File)) { $chosen += $entry; continue }
    $wanted = $true
    if ($Class -ne '' -and (Get-PassClass $entry) -ne $Class.ToLowerInvariant()) { $wanted = $false }
    if ($Only.Count -gt 0) {
        $matched = $false
        foreach ($pattern in $Only) {
            if ($entry.File.Name -like $pattern -or $entry.Named -like $pattern) { $matched = $true }
        }
        if (-not $matched) { $wanted = $false }
    }
    if ($wanted) { $chosen += $entry; $playing += $entry }
}
$asked = @()
if ($Class -ne '') { $asked += "of the class $($Class.ToLowerInvariant())" }
if ($Only.Count -gt 0) { $asked += "matching $($Only -join ', ')" }
if ($playing.Count -eq 0) {
    if ($asked.Count -gt 0) { Stop-WithoutPass "No script $($asked -join ' ')." 1 }
    Stop-WithoutPass 'No script to play.' 1
}
if ($List) {
    foreach ($entry in $playing) { Write-Host "$($entry.Named): $(Get-PassClass $entry)" }
    Write-Host "$($playing.Count) script(s) a pass would play; nothing was started."
    exit 0
}
if ($asked.Count -gt 0) { Write-Host "Only $($playing.Count) script(s): the ones $($asked -join ' ')." }

$capture =Join-Path $env:APPDATA 'nvda\addons\axkitCapture\globalPlugins\axkitCapture.py'
if (-not (Test-Path $capture)) {
    Write-Host 'The NVDA capture add-on is not installed: copy tools\nvda-capture to %APPDATA%\nvda\addons\axkitCapture and restart NVDA.'
    exit 2
}
# NVDA is ready for the pass only as the installed nvda of this script's own session, on an unlocked screen: the NVDA
# of the sign-in screen runs in another session, and an update's temporary copy loads no add-on (both seen 2026-12-21).
function Assert-NvdaForThePass {
    $session = (Get-Process -Id $PID).SessionId
    $ours = @(Get-Process -Name 'nvda*' -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $session })
    if (@($ours | Where-Object { $_.ProcessName -eq 'nvda' }).Count -eq 0) {
        if (@($ours | Where-Object { $_.ProcessName -like 'nvda_*' }).Count -gt 0) {
            Write-Host "Not started: an NVDA update's temporary copy is running, which loads no add-on. Restart NVDA so that the installed one runs, then start the pass again."
            exit 2
        }
        Write-Host 'NVDA is not running.'
        exit 2
    }
    # The input desktop is Default while the screen is unlocked; locked, it is Winlogon's, which this session cannot
    # open. A LogonUI process tells nothing: the sign-in screen's session always has one.
    Add-Type -Namespace AxKitNvdaPass -Name InputDesktop -UsingNamespace System.Text -MemberDefinition @'
[DllImport("user32.dll", SetLastError = true)]
private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
[DllImport("user32.dll", SetLastError = true)]
private static extern bool CloseDesktop(IntPtr desktop);
[DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder info, int length, out int needed);
public static string Name() {
    IntPtr desktop = OpenInputDesktop(0, false, 0x0001);
    if (desktop == IntPtr.Zero) { return ""; }
    try {
        StringBuilder name = new StringBuilder(256);
        int needed;
        return GetUserObjectInformation(desktop, 2, name, name.Capacity * 2, out needed) ? name.ToString() : "";
    } finally {
        CloseDesktop(desktop);
    }
}
'@
    if ([AxKitNvdaPass.InputDesktop]::Name() -ne 'Default') {
        Write-Host 'Not started: the screen is locked, and the pass needs your own unlocked desktop. Unlock it, then start the pass again.'
        exit 2
    }
}
Assert-NvdaForThePass
# The pass types with SendInput on the real keyboard, where Caps Lock counts: "keys n" would arrive as N, and a
# program that takes only the small letter fails the script (axTerminal's script 14, 2026-12-16). The hidden desktop's
# channel writes Caps Lock off in the window thread's own keyboard state; this tier has no such copy, and the script
# never changes the user's keyboard, so it refuses with words.
if ([Console]::CapsLock) {
    Write-Host 'Not started: Caps Lock is on, and the pass types on the real keyboard, so every letter of a script would arrive as a capital. Switch Caps Lock off, then start the pass again.'
    exit 2
}
# The installed add-on is the repository's: a pass heard through another version of it proves nothing about this one's
# scripts, so the run stops. Compared line by line, not by hash: the installed copy may differ in its line endings
# alone.
if (Compare-Object @(Get-Content $capture) @(Get-Content (Join-Path $root 'tools\nvda-capture\globalPlugins\axkitCapture.py'))) {
    Write-Host 'Not started: the installed capture add-on differs from tools\nvda-capture. Copy the folder to %APPDATA%\nvda\addons\axkitCapture, restart NVDA and start the pass again.'
    exit 2
}

# Said before anything is built, so that whoever is at the computer knows from the first moment what is coming.
Write-Spoken 'NVDA test pass being prepared.'

# What an earlier pass left running from this pass's own folder is ended first, and named: a background app of the
# scratch build that outlived its script (a hidden axTemplate, 2026-12-13) keeps AxKit.exe from being written, so that
# the build stops, and holds its hotkey against the scripts of this pass. Only a program of the scratch folder: the
# user's own axKit runs from elsewhere and is never touched.
$scratch = Join-Path $work 'axkit\'
foreach ($left in @(Get-Process AxKit -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($scratch, [StringComparison]::OrdinalIgnoreCase) })) {
    Write-Host "Ended what an earlier pass left running: AxKit.exe of the scratch folder, process $($left.Id)."
    Stop-Process -Id $left.Id -Force -Confirm:$false
}

if (-not $NoBuild) {
    Write-Host 'Building axKit and the runner into the scratch folder...'
    # Two builds, the program and then the runner, each into its own folder; the build servers (the compiler's, any
    # MSBuild node) end with them whichever way they ended, instead of idling on several hundred megabytes through a
    # pass of two hours (the development computer has 7 GB).
    $built = 0
    $what = 'axKit'
    try {
        dotnet build (Join-Path $root 'src\AxKit\AxKit.csproj') -c Release -o (Join-Path $work 'axkit') --nologo -v q | Out-Null
        $built = $LASTEXITCODE
        if ($built -eq 0) {
            $what = 'The runner'
            dotnet build (Join-Path $root 'tools\AxAutomate\AxAutomate.Runner.csproj') -c Release -o (Join-Path $work 'runner') --nologo -v q | Out-Null
            $built = $LASTEXITCODE
        }
    } finally {
        dotnet build-server shutdown | Out-Null
    }
    if ($built -ne 0) { Write-Spoken 'No test pass.' -Whole; Write-Host "$what did not build."; exit $built }
}

# The scripts of the pass in one folder, each app's in its own subfolder, in the runner's order: what was gathered and
# chosen above.
$scripts = Join-Path $work 'scripts'
if (Test-Path $scripts) { Remove-Item $scripts -Recurse -Force }
New-Item -ItemType Directory -Force $scripts | Out-Null
foreach ($entry in $chosen) {
    $to = Join-Path $scripts $entry.Place
    New-Item -ItemType Directory -Force (Split-Path -Parent $to) | Out-Null
    Copy-Item -LiteralPath $entry.File.FullName -Destination $to
}

$report = Join-Path $work 'report.md'
$more = @()
if ($Inventory -ne '') { $more = @('--inventory', $Inventory) }
Stop-WhenSomeoneIsThereForThePass
# The runner's error output is not redirected: under $ErrorActionPreference = 'Stop', Windows PowerShell 5.1 would turn
# its first line into a terminating error and end this script before the summary (the root CLAUDE.md's 2>&1 gotcha).
# --live: the pass means every script it gathered, the live ones among them (a run of a folder leaves those out by
# itself, tools\AxAutomate\Options.cs); -Only is how a pass is kept to some.
& $runner $scripts --exe $exe --nvda --record --repository $root --report $report --live @more |
    ForEach-Object { "$_" } |
    # What the run says of the command inventory is shown whole, the rows it names among it ("  axHelp: ... has also
    # ctrl+slash; the inventory has none"): were its first line alone shown, the row would have to be looked for in
    # the report.
    Where-Object { $_ -match '^(==|FAIL|PASS|FAILED|STOPPED|NVDA tier|The NVDA tier|NVDA did not|Goals:|The command inventory|--inventory|Whole in this run|Recorded|\(Windows'' voice|\(The scripts'' times)' -or $_ -match '^\s*(FAIL|failed)' -or $_ -match '^\s+\S+: .*the inventory' } |
    ForEach-Object { $_ -replace '[A-Za-z]:(\\\\|\\)Users(\\\\|\\)[^\\"\s]+', '%USERPROFILE%' }
$code = $LASTEXITCODE
Write-Host 'Report: %TEMP%\axkit-nvda\report.md'
# The pass has written what it heard into the workflow record: a hearing that names its script leaves what
# tools\owed.ps1 prints with the pass and not by anyone reading the report; its -Check says how many are still owed.
# The pass's exit code stands whatever becomes of the check: an error there is said, and never takes the code's place.
try {
    & (Join-Path $root 'tools\owed.ps1') -Check
    if ($LASTEXITCODE -ne 0) { Write-Host 'tools\owed.ps1 -Check failed (its lines above): run it by itself. The result of the pass stands.' }
} catch {
    Write-Host "tools\owed.ps1 -Check stopped ($($_.Exception.Message)). Run it by itself. The result of the pass stands."
}
exit $code
