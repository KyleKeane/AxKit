<#
.SYNOPSIS
Writes docs\why\goals.md, the page of the tasks a person does at a computer as a hierarchy of activities, goals and
tasks, with every way axKit reaches each goal and the help ladder; or checks that docs\axKit\taxonomy.json holds and
the page is current (-Check).

.DESCRIPTION
The source is docs\axKit\taxonomy.json, kept by hand: the activities, the goals under each in a person's words, the
tasks under a goal, each with how far axKit reaches it, the tasks of docs\axKit\computer-tasks.json it holds and the
goals of the window scripts placed under it; the closed lists of the ways, of the rungs of help and of the moments a
person asks for help. What is computed is never in the file: each goal's ways (keyboard navigation alone, a shortcut,
a menu, the command palette, axHelp) and the lowest rung of help that reaches it are read from the goal's steps in
tests\scripts and from the command inventory, docs\axKit\window-commands.json, by the code every other page of the
scripts uses (AxAutomate.Core's Taxonomy beside Coverage), run by the command line of the automated checks,
"AxAutomate --taxonomy" (tools\AxAutomate\TaxonomyRun.cs), which plays nothing and needs no window.

The run holds the file first: every task of computer-tasks.json and every goal of the window scripts placed once, the
ids unique and of their parent, each way, rung and reach from its closed list, a reached task walked by a script, each
rung a row of the inventory. A fault is named, one line each, and nothing is written. Then the page: for a person who
reads by speech and for the web, one heading per activity and per goal, short labelled lines, relative links into
docs\axKit\workflows and to the benchmark's rows (docs\why\benchmark.md), whose numbers it does not repeat.
tests\AxAutomate.Tests\TaxonomyTests.cs holds the code and the file.

The ids are held stable by docs\axKit\taxonomy-baseline.json, a list that only grows. Only -Confirm writes it: it
takes a new id in and confirms the goals' count of each workflow placed whole, after a person has looked that a goal
added to such a workflow belongs to its task. Until then -Check and a plain write both fail, naming the id or the
workflow; tools\pages.ps1 never passes -Confirm. An id is never renamed or reused; one taken out is retired there by
hand with why, and replacedBy names the task that holds it now.

-Check writes nothing and exits with 1 when the file does not hold or the page is not what it gives; then correct the
file, run the script without -Check (with -Confirm where the baseline must take something in) and commit the page and
the baseline. tools\pages.ps1 runs it with the other pages and hands it the
runner it built (-BuiltRunnerFolder). The script stays ASCII.

.EXAMPLE
  .\tools\taxonomy.ps1          write the page
  .\tools\taxonomy.ps1 -Check   say whether the file holds and the page is current
  .\tools\taxonomy.ps1 -Confirm write the page and take new ids and workflows' counts into the baseline

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\taxonomy.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check, [switch]$Confirm, [string]$BuiltRunnerFolder)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$runnerProject = Join-Path $root 'tools\AxAutomate\AxAutomate.Runner.csproj'

# The runner's folder is named as tools\graph-check.ps1 names its own, by the checkout and this process
# (tools\run-folder.ps1): two sessions in one checkout do not share it. It is removed at the end.
. (Join-Path $root 'tools\run-folder.ps1')
$runnerFolder = Get-RunFolder $root 'axkit-reference-runner'
# -BuiltRunnerFolder: the runner tools\pages.ps1 built for the whole run, used when its AxAutomate.exe is there and left
# to the script that built it; otherwise this script builds its own, as when run alone.
$handed = $BuiltRunnerFolder -and (Test-Path -LiteralPath (Join-Path $BuiltRunnerFolder 'AxAutomate.exe'))
$runnerArguments = @('--taxonomy', '--repository', $root)
if ($Check) { $runnerArguments += '--check' }
if ($Confirm) { $runnerArguments += '--confirm' }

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
        # The build servers end with the run instead of idling on several hundred megabytes (Directory.Build.rsp).
        dotnet build-server shutdown | Out-Null
        Remove-Item -LiteralPath $runnerFolder -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit $exitCode
