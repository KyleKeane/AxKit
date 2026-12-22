<#
.SYNOPSIS
Writes the workflow pages from the scripts of the automated checks and the command inventory, or checks that they are
current (-Check).

.DESCRIPTION
The pages for people (docs/axKit/user-workflows.md WF-7): docs\axKit\workflows.md, the index, by app each workflow's
label and under it its goals; docs\axKit\workflows\<app>.md, one page per group, each goal's steps with their keys
and what is heard; docs\axKit\window-commands.md, every command of every window. They come from two inputs and
nothing else: the scripts of tests\scripts and tests\nvda-scripts, and the command inventory
docs\axKit\window-commands.json. The generator is C# (AxAutomate.Core's Reference), run by the command line of the
automated checks, "AxAutomate --reference" (tools\AxAutomate\ReferenceRun.cs), which plays nothing and needs no
window. Every script starts with its label, "# Workflow: <a task in the user's words>" (docs/axAutomate/SPEC.md
AU-5.2a): the generator refuses a script without one and names it.

-Check writes nothing and exits with 1 when a page on disk is not what the inputs give (line ends aside), or is
missing, or is left over; then run the script without -Check and commit the pages with the change that made them
differ (WF-11.4). test.ps1 and build.yml run the check.

Without -Check it also brings docs\axKit\quiet-keys.json to the workflow graph (tools\quiet-keys.ps1 reconcile): an
entry that is no longer a quiet edge is taken out and named, a quiet edge the list lacks is named for a person to give
its reason. Its answer is not this script's exit code (QuietKeysTests holds the list).

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\workflows.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check, [string]$BuiltRunnerFolder)

$ErrorActionPreference = 'Stop'
# The repository from this script's own path: test.ps1 starts it by its full path from whatever folder it was in.
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$runnerProject = Join-Path $root 'tools\AxAutomate\AxAutomate.Runner.csproj'
# The runner is built into a folder of its own and started from there. Built and run in place (dotnet run), it could
# not be built while a window run started the same way was alive in this checkout: that run's AxAutomate.exe holds
# tools\AxAutomate\bin, and the build would fail with MSB3027 after ten tries. The folder is under the temporary
# folder, by the checkout's name and this process (tools\run-folder.ps1), so that neither two checkouts nor two
# sessions in one checkout share it; tools\graph-check.ps1 names its own the same way. It is removed at the end; the
# compiler's own files stay in the project's obj folder, so the next build only copies.
. (Join-Path $root 'tools\run-folder.ps1')
$runnerFolder = Get-RunFolder $root 'axkit-reference-runner'
# -BuiltRunnerFolder is the folder of a runner that tools\pages.ps1 built for the whole run: used when its AxAutomate.exe is
# there, and left to the script that built it. Otherwise this script builds its own, as when run alone.
$handed = $BuiltRunnerFolder -and (Test-Path -LiteralPath (Join-Path $BuiltRunnerFolder 'AxAutomate.exe'))
$runnerArguments = @('--reference', '--repository', $root)
if ($Check) { $runnerArguments += '--check' }

# A line the runner writes to stderr must not end this script under Stop when its output is redirected (Windows
# PowerShell 5.1); the exit code is the result.
$ErrorActionPreference = 'Continue'
$exitCode = 2
try {
    if ($handed) {
        & (Join-Path $BuiltRunnerFolder 'AxAutomate.exe') @runnerArguments
        $exitCode = $LASTEXITCODE
    } else {
        & dotnet build $runnerProject -c Release -v q -nologo -o $runnerFolder | Out-Null
        if ($LASTEXITCODE -eq 0) {
            & (Join-Path $runnerFolder 'AxAutomate.exe') @runnerArguments
            $exitCode = $LASTEXITCODE
        } else {
            Write-Host "The runner could not be built (dotnet build $runnerProject -c Release -o $runnerFolder)."
        }
    }
} finally {
    if (-not $handed) {
        # The build servers end with the run instead of idling on several hundred megabytes (Directory.Build.rsp).
        dotnet build-server shutdown | Out-Null
        Remove-Item -LiteralPath $runnerFolder -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# The key map is written from the same inventory, so it is written with these pages: whoever runs this script after
# an inventory change (the runner's own message says to) leaves no page behind; otherwise new rows would leave the
# key map stale until test.ps1 named it. A check (-Check) writes nothing; test.ps1 checks the key map itself.
if (-not $Check -and $exitCode -eq 0) {
    & (Join-Path $root 'tools\key-map.ps1')
    if ($LASTEXITCODE -ne 0) { $exitCode = $LASTEXITCODE }
    # The families page counts the inventory's commands by menu, so it follows too.
    & (Join-Path $root 'tools\families.ps1')
    if ($LASTEXITCODE -ne 0) { $exitCode = $LASTEXITCODE }
}

# The list of quiet keys follows the workflow graph: this script is run after every write of the inventory, which
# writes the graph with it (the runner's own message says to run it then), and by tools\pages.ps1. An entry that is no
# longer a quiet edge of the graph is taken out by tools\quiet-keys.ps1 and named, and a quiet edge the list lacks is
# named with the command that gives its reason, which only a person gives (2026-12-21: three entries taken out by hand
# after QuietKeysTests failed, and earlier commit steps failed after minutes of tests). Its answer is not this
# script's: an edge still to be given a reason is QuietKeysTests' to hold, and the pages are written all the same.
if (-not $Check) {
    $quietKeys = Join-Path $root 'tools\quiet-keys.ps1'
    $graphFile = Join-Path $root 'docs\axKit\workflow-graph.json'
    if ((Test-Path -LiteralPath $quietKeys) -and (Test-Path -LiteralPath $graphFile)) {
        try { & $quietKeys reconcile }
        catch { Write-Host "quiet-keys: the list was not reconciled with the graph: $($_.Exception.Message)" }
    }
}

exit $exitCode
