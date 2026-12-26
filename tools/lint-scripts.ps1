<#
.SYNOPSIS
Reads window scripts for faults and plays none: one line a fault, with its file and line. By default the scripts this
checkout changed; or the scripts and folders named; or every script (-All).

.DESCRIPTION
The lint is C# (AxAutomate.Core's ScriptLint), run by the command line of the automated checks, "AxAutomate --lint"
(tools\AxAutomate\LintRun.cs), which plays nothing, needs no window, takes no lock and writes nothing. Each rule is one
the tests or the runner already hold, called there and never written twice:
  step              a step the runner does not know, or would refuse before a run (an iffound with no try said
                    before it, a number that is not one, a refuse commands line that joins lines)
  number            a number another script of the folder has (NN-, and NNb- as a number of its own; the bring's rule)
  check in a goal   a goal with no step of its own before a check (a # Check: line put inside it), or a goal of
                    docs\axKit\goal-counts.json the script now counts at no action or has no more
  goal without a step  a goal that only looks: it is a # Check:
  title             a goal or check title twice in one script
  do                a do step whose command its window's app does not find once in docs\axKit\window-commands.json
  live              a start of axChatCloud without the stand-in's --claude in a script whose # Needs: line is not live:
                    it would start the real Claude Code
  notice wait       in a live script or a script of tests\nvda-scripts (or one with a step of the NVDA tier), the first
                    key that answers a notice that arrived by itself, with less than 1100 ms of wait since it was seen
Each fault is one line, "<script>, line <n>: <kind>: <what to do>"; the last line is "lint: clean, <n> scripts" or
"lint: <f> faults in <s> of <n> scripts".

With no path the scripts are those git names as changed, added or renamed under tests\scripts and tests\nvda-scripts
in this checkout (deleted ones left out), and with none such it says so and ends with 0. A path is a script or a
folder, every .txt under it read. The runner is built into a folder of its own under the temporary folder
(tools\run-folder.ps1), removed at the end. Exit code 0 when no script has a fault, 1 when one has, 2 when the runner
does not build or a path names no script. The script stays ASCII.

.EXAMPLE
  .\tools\lint-scripts.ps1                                   the window scripts this checkout changed
  .\tools\lint-scripts.ps1 tests\scripts\axCalc tests\nvda-scripts\axCalc-keys-from-a-menu.txt
  .\tools\lint-scripts.ps1 -All                              every script of tests\scripts and tests\nvda-scripts

.ROLE
  Group: window
  For: builder, coordinator, scripts
  Example: .\tools\lint-scripts.ps1 tests\scripts\axCalc
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0, ValueFromRemainingArguments = $true)][string[]]$Path = @(),
    [switch]$All
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$folders = @('tests\scripts', 'tests\nvda-scripts')

$targets = New-Object System.Collections.Generic.List[string]
if ($All) {
    if (@($Path).Count -gt 0) {
        Write-Host 'Give -All alone, or the scripts and folders: not both.'
        exit 2
    }
    foreach ($folder in $folders) {
        $full = Join-Path $root $folder
        if (Test-Path -LiteralPath $full -PathType Container) { $targets.Add($full) }
    }
} elseif (@($Path).Count -gt 0) {
    foreach ($named in $Path) {
        $full = if ([IO.Path]::IsPathRooted($named)) { $named } else { Join-Path (Get-Location).Path $named }
        $targets.Add($full)
    }
} else {
    # The window scripts this checkout changed: git's short status, a rename by its new name, a deletion left out.
    $status = @(& git -C $root status --porcelain=v1 -uall -- 'tests/scripts' 'tests/nvda-scripts')
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'git status did not run in this checkout: name the scripts or folders, or give -All.'
        exit 2
    }
    foreach ($entry in $status) {
        if ($entry.Length -lt 4) { continue }
        $state = $entry.Substring(0, 2)
        if ($state.Contains('D')) { continue }
        $file = $entry.Substring(3)
        $arrow = $file.IndexOf(' -> ')
        if ($arrow -ge 0) { $file = $file.Substring($arrow + 4) }
        $file = $file.Trim('"')
        if (-not $file.EndsWith('.txt', [StringComparison]::OrdinalIgnoreCase)) { continue }
        $targets.Add((Join-Path $root ($file -replace '/', '\')))
    }
    if ($targets.Count -eq 0) {
        Write-Host 'lint: no window script changed in this checkout (tests\scripts, tests\nvda-scripts).'
        exit 0
    }
}

$runnerProject = Join-Path $root 'tools\AxAutomate\AxAutomate.Runner.csproj'
# The runner's folder is named by the checkout and this process (tools\run-folder.ps1), so that two sessions in one
# checkout never build into one folder. It is removed at the end.
. (Join-Path $root 'tools\run-folder.ps1')
$runnerFolder = Get-RunFolder $root 'axkit-lint-runner'
$runnerArguments = @('--lint') + @($targets) + @('--repository', $root)

# A line the runner writes to stderr must not end this script under Stop (Windows PowerShell 5.1); the exit code is
# the result.
$ErrorActionPreference = 'Continue'
$exitCode = 2
try {
    & dotnet build $runnerProject -c Release -v q -nologo -o $runnerFolder | Out-Null
    if ($LASTEXITCODE -eq 0) {
        & (Join-Path $runnerFolder 'AxAutomate.exe') @runnerArguments
        $exitCode = $LASTEXITCODE
    } else {
        Write-Host "The runner could not be built (dotnet build $runnerProject -c Release -o $runnerFolder)."
    }
} finally {
    # The build servers end with the run instead of idling on several hundred megabytes (Directory.Build.rsp).
    dotnet build-server shutdown | Out-Null
    Remove-Item -LiteralPath $runnerFolder -Recurse -Force -ErrorAction SilentlyContinue
}

exit $exitCode
