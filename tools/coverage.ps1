<#
.SYNOPSIS
Prints, by app, which commands of the command inventory the steps of the window scripts reach and which none does;
or checks that the page can be made (-Check).

.DESCRIPTION
The page counts, for every app of docs\axKit\window-commands.json in its order: the app's scripts under tests\scripts,
their goals and checks (the goals counted by the code that counts them for goal-counts.json); the app's commands by
mark (read, open, change, act) and how many are never run for a tool; how many of them a step of a script runs in the
app's window, in a goal, only by a key or a menu text several commands share, only from the scripts of another folder;
and how many none does. Then a line for the folders that are no app (tests\scripts\mcp), the rows every app has (the
same line of the inventory in each: the Window, Help, Options and axKit menus) with how many any app reaches, and the
line for all apps. A step's command is found as the workflow pages find it: a do step by its name, a menu step by its
text, a press with Ctrl, Alt or a function key by the row that holds it, among the rows of the app whose window the
step reaches. A chord two rows hold counts both, and the page says how many rows were reached only so. Typed text, a
plain key, closing a window and a call of axKit Tools reach no row here (docs/axKit/local-help.md LH-3.3).

The counting is C# (AxWorkflow.Core's Coverage), run by the command line of the automated checks, "AxAutomate
--coverage" (tools\AxAutomate\CoverageRun.cs), which plays nothing, needs no window and writes nothing: the page is
printed and kept nowhere. -App <app> prints that app's part alone (its name or its verb, axCalc or calc), and
-Unreached lists each command not reached, one a line as the commands page writes it, under its first menu.

-Check prints no page and exits with 1 when the page cannot be made: an app of the inventory without a script, a do
step whose command the inventory does not find under its window's app (the rule of docs/axKit/user-workflows.md
WF-2.11). It holds no number: nothing here is a baseline. The script stays ASCII.

.EXAMPLE
  .\tools\coverage.ps1                       every app, the counts alone
  .\tools\coverage.ps1 -App axCalc -Unreached  one app, with every command no step reaches
  .\tools\coverage.ps1 -Check                the page can be made

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\coverage.ps1 -App axCalc -Unreached
#>
[CmdletBinding()]
param([string]$App = '', [switch]$Unreached, [switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
if ($Check -and ($App -or $Unreached)) {
    Write-Host 'Give -Check alone: it prints no page.'
    exit 2
}

$runnerProject = Join-Path $root 'tools\AxAutomate\AxAutomate.Runner.csproj'
# The runner's folder is named as tools\workflows.ps1 names its own, by the checkout and this process
# (tools\run-folder.ps1; workflows.ps1 says why the runner is not run in place): two sessions in one checkout do not
# share it. It is removed at the end.
. (Join-Path $root 'tools\run-folder.ps1')
# The runner is built in the Test build, as every window run's (tools\build-kind.ps1).
. (Join-Path $root 'tools\build-kind.ps1')
$runnerFolder = Get-RunFolder $root 'axkit-reference-runner'
$runnerArguments = @('--coverage', '--repository', $root)
if ($App) { $runnerArguments += @('--app', $App) }
if ($Unreached) { $runnerArguments += '--unreached' }
if ($Check) { $runnerArguments += '--check' }

# A line the runner writes to stderr must not end this script under Stop (Windows PowerShell 5.1); the exit code is
# the result.
$ErrorActionPreference = 'Continue'
$exitCode = 2
try {
    & dotnet build $runnerProject -c (Get-BuildKind 'play') -v q -nologo -o $runnerFolder | Out-Null
    if ($LASTEXITCODE -eq 0) {
        & (Join-Path $runnerFolder 'AxAutomate.exe') @runnerArguments
        $exitCode = $LASTEXITCODE
    } else {
        Write-Host "The runner could not be built (dotnet build $runnerProject -c $(Get-BuildKind 'play') -o $runnerFolder)."
    }
} finally {
    # The build servers end with the run instead of idling on several hundred megabytes (Directory.Build.rsp).
    dotnet build-server shutdown | Out-Null
    Remove-Item -LiteralPath $runnerFolder -Recurse -Force -ErrorAction SilentlyContinue
}

exit $exitCode
