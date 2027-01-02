<#
.SYNOPSIS
  Starts the checker of the core for tools\pages.ps1: writes docs\axKit\core-graph.md, docs\axKit\suite.md and the rows of
  the apps in map.json, or with -Check holds the core.

.DESCRIPTION
  The checker is the program beside this script (docs\axKit\core-graph.md), and everything it knows stands there; this
  builds it and hands its answer on. Without -Check it writes the two pages and
  those rows from the tables. With -Check it runs every law over
  the whole core: exit code 0 when the core holds but for what waits by name, 1 when a law refuses something or a page
  or a row of an app is not what the tables say, 3 when the core could not be judged. The script stays ASCII.

.EXAMPLE
  .\tools\Core\core-graph.ps1          write the pages and the rows of the apps in the map
  .\tools\Core\core-graph.ps1 -Check   every law over the whole core

.ROLE
  Group: check
  For: builder, coordinator, writer
  Example: .\tools\Core\core-graph.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
# Outside call, program, dotnet: builds the checker, which references nothing, and asks for no package.
$said = @(& dotnet build (Join-Path $PSScriptRoot 'Core.csproj') -c Release -v q --nologo --disable-build-servers)
if ($LASTEXITCODE -ne 0) {
    foreach ($line in $said) { Write-Host $line }
    Write-Host 'The core was not judged: its checker does not build.'
    exit 3
}
[string[]]$words = if ($Check) { @('check') } else { @('inventory', '--page') }
# Outside call, program, the checker of the core: reads the files of this repository, and starts git alone.
& (Join-Path $PSScriptRoot 'bin\Release\net10.0\Core.exe') @words --root $root | ForEach-Object { Write-Host $_ }
exit $LASTEXITCODE
