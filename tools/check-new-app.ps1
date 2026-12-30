<#
.SYNOPSIS
  Checks that tools\new-app.ps1 still makes an app that builds and passes the bundle's checks: it adds a throwaway app
  to a clean copy of the last commit, builds and tests that copy, and says which checks a new app still owes by hand.

.DESCRIPTION
  The new-app script writes code against the window framework, which moves under it: the window it writes could call
  methods that are gone, or stand on the bare window base, which the components test forbids, and nobody would see it
  until an app was made with it (from 2026-11-26 to 2026-12-30 its window did not compile, and nothing said so). This
  check makes the mistake visible at once.

  It makes a worktree of HEAD in the temporary folder, copies this checkout's tools\new-app.ps1 over the copy's (so the
  script in hand is the one checked), runs it for the app axZeta (a standalone app of the Tools group that opens
  nothing), builds src\AxKit into a folder of its own, and runs the new app's test project and then every class of
  tests\AxKit.Tests but the slow set, as test.ps1 runs them: no list of classes is kept here, so a new class that
  holds every app to a place is in the check the day it is written. The worktree is removed at the end, whatever
  happened. Nothing in this checkout changes.

  What a scaffolded app owes is of two kinds. What a script can write, tools\new-app.ps1 writes, and its class passes
  here. What only the app's author can do (a decision, a page played from the app's window, a file the repository
  keeps from scripts) is in the table $byHand below: the classes that fail for axZeta until then, each with the step.
  The check passes when exactly those classes fail: a class that fails and is not in the table is a place the script
  no longer writes, or a new place to write or to name; a class of the table that passes has left the list. Every
  class of the table is named in the "Still by hand" text of tools\new-app.ps1 and in docs\axKit\adding-an-app.md, or
  the check fails before it builds anything.

  The whole output of every step is in %TEMP%\axkit-work\check-new-app-<the checkout's folder>.txt, whose last line
  says how the run ended. Exit code 0 when the app builds and the tests pass but for the table's classes, 1 when
  something failed (the step and its output are printed).
  It takes some minutes: run it after a change to the window framework, to the script or to the checks of every
  app's places, and before a release.
  The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\check-new-app.ps1

.ROLE
  Group: check
  For: coordinator
  Example: .\tools\check-new-app.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
# The copy and the build's folder are this run's own, named by the checkout and this process (tools\run-folder.ps1),
# so that two sessions in one checkout do not take each other's away; both are removed at the end. What a run that
# was stopped left behind is removed by the function, and git then forgets the worktree that was there.
. (Join-Path $root 'tools\run-folder.ps1')
# The tests run on a desktop of their own, where no window of theirs can take the front (tools\own-desktop.ps1).
. (Join-Path $root 'tools\own-desktop.ps1')
# The program and the tests are built in the Test build, as test.ps1 builds them (tools\build-kind.ps1).
. (Join-Path $root 'tools\build-kind.ps1')

# ---- what a new app owes by hand ----
# The classes of tests\AxKit.Tests that fail for a scaffolded app until its author has done the step, measured by
# this very run (2026-12-30: every class but the slow set, on the copy with axZeta in it). A class leaves the table
# when tools\new-app.ps1 writes its place; one joins it with its step, and with its name in the script's "Still by
# hand" text and in docs\axKit\adding-an-app.md, sections 5 and 6.
$byHand = [ordered]@{
    'PrivateWindowsTests' = 'the class of what the window holds, decided in its Data and then in the test''s table as it stands'
    'CapabilitiesTests'   = 'the app''s row in "apps" of docs\axKit\capabilities.json'
    'WindowSoundsTests'   = 'the window''s own figure, chosen by the maintainer''s ear, or its name in the test''s PlaysItsTypesVoice'
    'AppLaunchKeysTests'  = 'the app''s key: a group holds four apps, and every group of standalone apps is full'
    'ToolsWithheldTests'  = 'the command inventory, written from the window by the runner''s --inventory write'
    'EmbeddedTextTests'   = 'the guide''s Menus section, written by tools\guide-menus.ps1 from the inventory'
}

$copy = Get-RunFolder $root 'axkit-newapp'
$output = Get-RunFolder $root 'axkit-newapp-build'
& git -C $root worktree prune 2>&1 | Out-Null
$failed = $null

# The whole output of the run, for the lines the screen leaves out.
$logFolder = Join-Path ([IO.Path]::GetTempPath()) 'axkit-work'
New-Item -ItemType Directory -Force $logFolder | Out-Null
$log = Join-Path $logFolder ('check-new-app-' + (Split-Path -Leaf $root) + '.txt')
[IO.File]::WriteAllLines($log, [string[]]@("check-new-app.ps1, $(Get-Date -Format 'yyyy-MM-dd HH:mm'), on $(& git -C $root rev-parse --short HEAD)"))

function Write-Line([string]$text) {
    Write-Host $text
    [IO.File]::AppendAllLines($log, [string[]]@($text))
}

# One step: its lines into the log, and into $script:stepLines for the caller; false when the program failed.
function Invoke-Step([string]$what, [scriptblock]$step, [switch]$Quiet) {
    Write-Line "== $what"
    $script:stepLines = @(& $step 2>&1 | ForEach-Object { "$_" })
    $code = $LASTEXITCODE
    [IO.File]::AppendAllLines($log, [string[]]$script:stepLines)
    if ($code -ne 0) {
        if (-not $Quiet) {
            $script:stepLines | Where-Object { $_ -match 'error|Assert|Expected|Actual|Failed |\[FAIL\]|^\s+at |missing|not ' } | Select-Object -First 60 | ForEach-Object { Write-Host "  $_" }
        }
        return $false
    }
    return $true
}

# The classes of the failing tests a run of dotnet test names, each with the count of its failing tests.
function Get-FailingClasses([string[]]$lines) {
    $classes = [ordered]@{}
    $seen = @{}
    foreach ($line in $lines) {
        if ($line -notmatch '^\s*Failed\s+(\S+)\s+\[') { continue }
        $test = $Matches[1] -replace '\(.*$', ''
        if ($seen.ContainsKey($Matches[1])) { continue }
        $seen[$Matches[1]] = $true
        $parts = $test.Split('.')
        if ($parts.Length -lt 2) { continue }
        $class = $parts[$parts.Length - 2]
        $classes[$class] = 1 + $(if ($classes.Contains($class)) { $classes[$class] } else { 0 })
    }
    return $classes
}

try {
    # Each class of the table is named where the author of a new app reads what is left to do.
    $unnamed = @()
    foreach ($class in $byHand.Keys) {
        foreach ($place in 'tools\new-app.ps1', 'docs\axKit\adding-an-app.md') {
            if (-not [IO.File]::ReadAllText((Join-Path $root $place)).Contains($class)) { $unnamed += "$class in $place" }
        }
    }
    if ($unnamed.Count -gt 0) { throw "the table of what a new app owes by hand: not named, $($unnamed -join '; ')" }

    # Outside call, program, git: a worktree of this repository's last commit, in the temporary folder.
    & git -C $root worktree add --detach $copy HEAD 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'No clean copy of the last commit could be made (git worktree add).' }
    Copy-Item -LiteralPath (Join-Path $root 'tools\new-app.ps1') -Destination (Join-Path $copy 'tools\new-app.ps1') -Force

    $engine = (Get-Process -Id $PID).Path
    # Outside call, program, powershell: the new-app script of the copy, which writes only into the copy.
    if (-not (Invoke-Step 'tools\new-app.ps1 axZeta' { & $engine -NoProfile -ExecutionPolicy Bypass -File (Join-Path $copy 'tools\new-app.ps1') axZeta zeta Tools Nothing -Description 'axZeta, a check of the new-app script' })) { $failed = 'the new-app script' }
    # Outside call, program, dotnet: builds the copy with the new app.
    elseif (-not (Invoke-Step 'dotnet build src\AxKit' { & dotnet build (Join-Path $copy 'src\AxKit') -c (Get-BuildKind 'play') -o $output -nologo -v q })) { $failed = 'the build' }
    elseif (-not (Invoke-Step 'dotnet test tests\AxZeta.Tests' { Invoke-OnOwnDesktop dotnet test (Join-Path $copy 'tests\AxZeta.Tests') -c (Get-BuildKind 'play') -nologo })) { $failed = 'the new app''s tests' }
    else {
        # Every class but the slow set, which tests the tools' own scripts by running them and holds no app to a place.
        $passed = Invoke-Step 'dotnet test tests\AxKit.Tests (every class but the slow set)' { Invoke-OnOwnDesktop dotnet test (Join-Path $copy 'tests\AxKit.Tests') -c (Get-BuildKind 'play') -nologo --filter 'Speed!=Slow' } -Quiet
        $classes = Get-FailingClasses $script:stepLines
        $unaccounted = @($classes.Keys | Where-Object { -not $byHand.Contains($_) })
        $left = @($byHand.Keys | Where-Object { -not $classes.Contains($_) })
        Write-Line "Classes that fail for axZeta: $($classes.Count); owed by hand: $($byHand.Count)."
        foreach ($class in $classes.Keys) {
            $why = if ($byHand.Contains($class)) { 'by hand, ' + $byHand[$class] } else { 'NOT ACCOUNTED FOR' }
            Write-Line "  ${class}: $($classes[$class]) failing ($why)"
        }
        if (-not $passed -and $classes.Count -eq 0) {
            $script:stepLines | Where-Object { $_ -match 'error|missing|not ' } | Select-Object -First 60 | ForEach-Object { Write-Host "  $_" }
            $failed = 'the bundle tests, which did not run to a result'
        }
        elseif ($unaccounted.Count -gt 0) {
            $names = "(?:$(($unaccounted | ForEach-Object { [regex]::Escape($_) }) -join '|'))"
            $script:stepLines | Where-Object { $_ -match "^\s*Failed\s+\S*\.$names\." } | Select-Object -First 60 | ForEach-Object { Write-Host "  $($_.Trim())" }
            $failed = "the bundle tests ($($unaccounted -join ', '): write the place in the script, or name the class in the table `$byHand of tools\check-new-app.ps1, in the script's Still by hand text and in docs\axKit\adding-an-app.md; the messages are in $log)"
        }
        elseif ($left.Count -gt 0) {
            $failed = "the table of what a new app owes by hand ($($left -join ', ') passed for axZeta: take it from `$byHand of tools\check-new-app.ps1 and from the texts that name it)"
        }
    }
} catch {
    $failed = "$_"
} finally {
    & dotnet build-server shutdown 2>&1 | Out-Null
    & git -C $root worktree remove --force $copy 2>&1 | Out-Null
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force -ErrorAction SilentlyContinue }
}

if ($failed) {
    Write-Line "The new-app script makes an app that fails at ${failed}: put the script's templates right (tools\new-app.ps1)."
    exit 1
}

Write-Line 'The new-app script makes an app that builds and passes the bundle''s checks: ok'
exit 0
