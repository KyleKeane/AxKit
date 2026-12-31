<#
.SYNOPSIS
Writes docs\axKit\api.md, every command of axKit as a contract, from the command inventory and docs\axKit\api.json; or
checks it (-Check).

.DESCRIPTION
The API as a contract (docs\axKit\app-kit.md AK-2.7; docs\axKit\plan.md, phase 2, lock 1). For every row of
docs\axKit\window-commands.json, the command inventory the window runs write, the page has one line under its app: its
name and menus, what it takes (none, a path, a name, a free text, a choice), what it gives back as data beside its
words, its mark, the doors it is reached through (the menu, a key, the command palette, axKit Tools, the command line)
and, for each door it is not, the reason from that door's closed list. docs\axKit\api.json holds the closed lists, the
result each mark gives by default and the exceptions to it; everything else is the code's, through the inventory.

The joining is C# (ApiContract, tools\AxAutomate\ApiContract.cs), run by the command line of the automated checks, "AxAutomate --api"
(tools\AxAutomate\ApiRun.cs), which plays nothing and needs no window. When the file and the inventory disagree (a
field outside its closed list, a row withheld from a door with no reason of that door's, an exception that names no
row or equals its default) every problem is named, one line each, the page is not written and the exit code is 1.
-Check writes nothing and exits with 1 when the page is not what the two files give; then run the script and commit
what it writes. tools\pages.ps1 runs it with the other pages. The script stays ASCII.

.EXAMPLE
  .\tools\api-page.ps1          write the page
  .\tools\api-page.ps1 -Check   the page is current

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\api-page.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check, [string]$BuiltRunnerFolder)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent

$runnerProject = Join-Path $root 'tools\AxAutomate\AxAutomate.Runner.csproj'
# The runner's folder is named as tools\workflows.ps1 names its own, by the checkout and this process
# (tools\run-folder.ps1; workflows.ps1 says why the runner is not run in place): two sessions in one checkout do not
# share it. It is removed at the end.
. (Join-Path $root 'tools\run-folder.ps1')
$runnerFolder = Get-RunFolder $root 'axkit-reference-runner'
# -BuiltRunnerFolder: the runner tools\pages.ps1 built for the whole run, used when its AxAutomate.exe is there and left to
# the script that built it; otherwise this script builds its own, as when run alone.
$handed = $BuiltRunnerFolder -and (Test-Path -LiteralPath (Join-Path $BuiltRunnerFolder 'AxAutomate.exe'))
$runnerArguments = @('--api', '--repository', $root)
if ($Check) { $runnerArguments += '--check' }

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
