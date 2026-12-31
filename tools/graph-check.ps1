<#
.SYNOPSIS
Writes the baseline docs\axKit\goal-counts.json, the bounds of the workflow graph; or checks it (-Check); -Write
takes a goal that grew into the baseline, at the maintainer's word; -Page prints the page of what is over the bounds.

.DESCRIPTION
The bounds are docs\axKit\workflow-graph.md WG-3 (SPEC.md G7): a goal takes four actions at most, ideally three, and
every waypoint of a window is two actions or fewer from any node of it. Every goal of the scripts of tests\scripts is
counted as WG-3.3 says (the app's own key free, the steps that prepare or look not counted, the example's text a goal
types before its first command not counted), and the waypoint bound is found by breadth-first search over
docs\axKit\workflow-graph.json. The page, which -Page prints and nothing writes, lists by app the goals over four with
their count and their steps, those at four, and the nodes over the waypoint bound. The counting is C# (AxWorkflow.Core's
GoalCounts, and GraphBounds in tools\AxAutomate), run by the command line of the automated checks, "AxAutomate --bounds"
(tools\AxAutomate\BoundsRun.cs), which plays nothing and needs no window.

The baseline holds each goal's count: a goal may get shorter, never longer (WG-3.4, the maintainer's decision of
2026-11-26). Without a switch the baseline is written, but a count that grew keeps the baseline's count and a new goal
over four stays out of it, so that -Check goes on naming them; so does a goal whose count went to 0 (it keeps its
count) and a goal no script has any more (it stays): a check put inside a goal splits it, and the baseline would
otherwise keep the 0. -Write takes every count in as it is: run it only for a cut or a rename the maintainer decided,
and the commit shows the change. -Check writes nothing and exits with 1 when the baseline is not
what the scripts give, or a goal is longer than the baseline holds (named, one line each); then run the script and
commit what it writes. Beside each count the baseline holds, never held to it, the goal's keys pressed, its
announcements heard and their words, for the benchmark (tools\benchmark.ps1). -Page writes nothing and is given alone. tools\pages.ps1 runs it with the other pages, and
test.ps1 the check. The script stays ASCII.

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\graph-check.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check, [switch]$Write, [switch]$Page, [string]$BuiltRunnerFolder)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
if ($Check -and $Write) {
    Write-Host 'Give -Check or -Write, not both.'
    exit 2
}

if ($Page -and ($Check -or $Write)) {
    Write-Host 'Give -Page alone.'
    exit 2
}

$runnerProject = Join-Path $root 'tools\AxAutomate\AxAutomate.Runner.csproj'
# The runner's folder is named as tools\workflows.ps1 names its own, by the checkout and this process
# (tools\run-folder.ps1; workflows.ps1 says why the runner is not run in place): two sessions in one checkout do not
# share it. It is removed at the end.
. (Join-Path $root 'tools\run-folder.ps1')
$runnerFolder = Get-RunFolder $root 'axkit-reference-runner'
# -BuiltRunnerFolder: the runner tools\pages.ps1 built for the whole run, used when its AxAutomate.exe is there and left to
# the script that built it; otherwise this script builds its own, as when run alone.
$handed = $BuiltRunnerFolder -and (Test-Path -LiteralPath (Join-Path $BuiltRunnerFolder 'AxAutomate.exe'))
$runnerArguments = @('--bounds', '--repository', $root)
if ($Check) { $runnerArguments += '--check' }
if ($Write) { $runnerArguments += '--write' }
if ($Page) { $runnerArguments += '--page' }

# A line the runner writes to stderr must not end this script under Stop (Windows PowerShell 5.1); the exit code is
# the result.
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
        dotnet build-server shutdown | Out-Null
        Remove-Item -LiteralPath $runnerFolder -Recurse -Force -ErrorAction SilentlyContinue
    }
}

exit $exitCode
