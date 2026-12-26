<#
.SYNOPSIS
  Checks that tools\new-app.ps1 still makes an app that builds and passes the bundle's checks: it adds a throwaway app
  to a clean copy of the last commit and builds and tests that copy.

.DESCRIPTION
  The new-app script writes code against the window framework, which moves under it: the window it writes could call
  methods that are gone, or stand on the bare window base, which the components test forbids, and nobody would see it
  until an app was made with it. This check makes the mistake visible at once.

  It makes a worktree of HEAD in the temporary folder, copies this checkout's tools\new-app.ps1 over the copy's (so the
  script in hand is the one checked), runs it for the app axZeta (a standalone app of the Tools group that opens
  nothing), builds src\AxKit into a folder of its own, and runs the new app's test project and the bundle tests that
  hold every app in its places (ComponentsTests, DispatchTests, InventoryTests, KeyTests, LayoutTests, MenuTests,
  CommandMarkTests, HandKeyTests, NotesTests). The worktree is removed at the end, whatever happened. Nothing in this
  checkout changes.

  Exit code 0 when the app builds and the tests pass, 1 when something failed (the step and its output are printed).
  It takes some minutes: run it after a change to the window framework or to the script, and before a release.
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
$copy =Get-RunFolder $root 'axkit-newapp'
$output = Get-RunFolder $root 'axkit-newapp-build'
& git -C $root worktree prune 2>&1 | Out-Null
$failed = $null

function Invoke-Step([string]$what, [scriptblock]$step) {
    Write-Host "== $what"
    $lines = @(& $step 2>&1 | ForEach-Object { "$_" })
    if ($LASTEXITCODE -ne 0) {
        $lines | Where-Object { $_ -match 'error|Assert|Expected|Actual|Failed |\[FAIL\]|^\s+at |missing|not '} | Select-Object -First 60 | ForEach-Object { Write-Host "  $_" }
        return $false
    }
    return $true
}

try {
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
        $filter = 'FullyQualifiedName~ComponentsTests|FullyQualifiedName~DispatchTests|FullyQualifiedName~InventoryTests|FullyQualifiedName~KeyTests|FullyQualifiedName~LayoutTests|FullyQualifiedName~MenuTests|FullyQualifiedName~CommandMarkTests|FullyQualifiedName~HandKeyTests|FullyQualifiedName~NotesTests'
        if (-not (Invoke-Step 'dotnet test tests\AxKit.Tests (the places of every app)' { Invoke-OnOwnDesktop dotnet test (Join-Path $copy 'tests\AxKit.Tests') -c (Get-BuildKind 'play') -nologo --filter $filter })) { $failed = 'the bundle tests' }
    }
} catch {
    $failed = "$_"
} finally {
    & dotnet build-server shutdown 2>&1 | Out-Null
    & git -C $root worktree remove --force $copy 2>&1 | Out-Null
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force -ErrorAction SilentlyContinue }
}

if ($failed) {
    Write-Host "The new-app script makes an app that fails at ${failed}: put the script's templates right (tools\new-app.ps1)."
    exit 1
}

Write-Host 'The new-app script makes an app that builds and passes the bundle''s checks: ok'
exit 0
