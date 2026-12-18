<#
.SYNOPSIS
  Writes every generated page again, in one run; or, with -Check, runs every quick check of the repository at once:
  the pages, the sources of the pages that are printed and never written, the documents' menu paths, the record of
  the outside programs, the scripts' rules and the packages.

.DESCRIPTION
  A change to a script, a command, a key or a document often makes several pages stale at once (the workflow pages,
  the apps page, the families page, a guide's Menus section). Each page's own script writes it; this runs them all, so
  that one command brings every page up to date before a commit. The scripts that print their page and write none
  (owed, components, map, process, rules, toolbox, touches) run with -Check in both modes, and so does doc-menus. Each script prints its own line. Exit
  code 0 when every script ran, 1 when one failed.

  -Check writes nothing. It is the one list of the quick checks: tools\push-check.ps1 runs it at every push and
  build.yml on GitHub, so that every stale page and every broken rule is named in one run of about a minute, before
  anything leaves the computer; by hand it runs at any time. Each failure keeps its own lines, and the last line
  says what to do for each kind: a stale page is written again by this script without -Check; the source of a printed
  page, a menu path a document names, the record of the outside programs and the scripts are corrected as their lines
  say. Exit code 0 when every check passed, 1 otherwise.

  The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\pages.ps1          write every page
  .\tools\pages.ps1 -Check   every quick check, every failure named
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Continue'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

# The page scripts, each of which writes its page (graph-check its baseline, goal-counts.json), or with -Check says
# whether it is current. workflows.ps1 writes the key map and the families page as well, so a write run leaves those
# two to it and writes each once; -Check runs every script of the list, those two among them. data-flows writes a
# page in each app's documents folder, which apps-page lists, so it runs before apps-page.
$pages = 'outside-calls', 'data-flows', 'workflows', 'apps-page', 'cases', 'key-map', 'families', 'sounds-page', 'graph-check', 'guide-menus', 'data-flow', 'data-map', 'security'
$writtenByWorkflows = 'key-map', 'families'

# The scripts that print their page and write none: in both modes they run with -Check, which holds the page's
# sources (the owed entries, components.json, the workflow graph, the development procedure process.json, the rules
# and what holds them, rules.json, the scripts' own headers for the page of the standing tools).
$printed = 'owed', 'components', 'map', 'process', 'rules', 'toolbox', 'touches'

# The two page scripts that start the runner of the automated checks are handed one runner, built here once for the
# whole run (-BuiltRunnerFolder); each builds its own when run alone, and does so here too when this build fails.
$usesRunner = 'workflows', 'graph-check'
. (Join-Path $here 'run-folder.ps1')
$runnerFolder = Get-RunFolder (Split-Path -Parent $here) 'axkit-reference-runner'
& dotnet build (Join-Path $here 'AxAutomate\AxAutomate.Runner.csproj') -c Release -v q -nologo -o $runnerFolder | Out-Null
$runnerBuilt = ($LASTEXITCODE -eq 0) -and (Test-Path -LiteralPath (Join-Path $runnerFolder 'AxAutomate.exe'))
dotnet build-server shutdown | Out-Null
function Stop-Runner { Remove-Item -LiteralPath $runnerFolder -Recurse -Force -ErrorAction SilentlyContinue }
function Get-PageArguments([string]$Page, [bool]$WithCheck) {
    $list = @{}
    if ($WithCheck) { $list['Check'] = $true }
    if ($runnerBuilt -and ($usesRunner -contains $Page)) { $list['BuiltRunnerFolder'] = $runnerFolder }
    return $list
}

if (-not $Check) {
    $failed = $false
    foreach ($page in $pages) {
        if ($writtenByWorkflows -contains $page) { continue }
        $pageArguments = Get-PageArguments $page $false
        & (Join-Path $here "$page.ps1") @pageArguments
        if ($LASTEXITCODE -ne 0) {
            Write-Host "tools\$page.ps1 failed."
            $failed = $true
        }
    }

    foreach ($name in $printed) {
        & (Join-Path $here "$name.ps1") -Check
        if ($LASTEXITCODE -ne 0) {
            Write-Host "tools\$name.ps1 -Check failed."
            $failed = $true
        }
    }

    # doc-menus only checks: the documents' menu paths are written by hand and checked against the windows.
    & (Join-Path $here 'doc-menus.ps1') -Check
    if ($LASTEXITCODE -ne 0) { $failed = $true }

    Stop-Runner
    if ($failed) { exit 1 }
    Write-Host 'Every page is written.'
    exit 0
}

$stalePages = New-Object System.Collections.Generic.List[string]
foreach ($page in $pages) {
    $pageArguments = Get-PageArguments $page $true
    & (Join-Path $here "$page.ps1") @pageArguments
    if ($LASTEXITCODE -ne 0) { $stalePages.Add("tools\$page.ps1") }
}

$other = New-Object System.Collections.Generic.List[string]
foreach ($name in $printed) {
    & (Join-Path $here "$name.ps1") -Check
    if ($LASTEXITCODE -ne 0) { $other.Add("tools\$name.ps1 -Check failed: correct the source its lines name") }
}

# doc-menus: the menu paths the documents name; upstream: the record of the outside programs' verified versions, only
# that it is well formed (the installed versions are compared by tools\upstream.ps1 alone, never here, since CI's
# computer has other versions); script-lint: the scripts' rules; packages: the test projects' lock files against the
# allowed list (the hard blocks, working-process.md section 3).
$fixes = @{
    'doc-menus' = 'correct the menu paths in the documents its lines name'
    'upstream' = 'correct docs\axKit\upstream.json as its lines say'
    'script-lint' = 'correct the scripts as its lines say'
    'packages' = 'put back a lock file nobody meant to change, or take a wanted update in with tools\packages.ps1 -Write'
}
foreach ($name in 'doc-menus', 'upstream', 'script-lint', 'packages') {
    & (Join-Path $here "$name.ps1") -Check
    if ($LASTEXITCODE -ne 0) { $other.Add("tools\$name.ps1 -Check failed: $($fixes[$name])") }
}

Stop-Runner
if ($stalePages.Count -eq 0 -and $other.Count -eq 0) {
    Write-Host 'Every quick check passed: the pages, the sources of the printed pages, the menu paths, the record of the outside programs, the scripts, the packages.'
    exit 0
}

if ($stalePages.Count -gt 0) {
    Write-Host "Stale: $($stalePages -join ', '). Run tools\pages.ps1 (without -Check), which writes every page, and commit what it writes."
}
foreach ($line in $other) { Write-Host $line }
exit 1
