<#
.SYNOPSIS
  Says which tests judge only the old program, so that they rest until its last point is tagged.

.DESCRIPTION
  The maintainer, 2027-01-02: the tests of what goes at the clean start rest before a commit that does not touch the old
  code, and in GitHub's build. They run once more, all of them, before the tag before-clean-point is made.

  What goes is read from docs\axKit\files-of-6.json, the list that claims every file, through tools\files-of-6.ps1
  -Going: a test project none of whose test files stays rests whole; in the others each test class that stands in a file
  that goes, and in no file that stays, rests.

  Nothing is guessed: where the list cannot be read, or names no test at all that stays, the script fails and nothing
  rests.

    -Projects     prints the test projects that run, one a line, by the name test.ps1 takes.
    -Filter       prints the filter of dotnet test that leaves the resting classes of the named project out; nothing
                  when none rests.
    -Touched      with files of a change: exit 1 when one of them is old code or an old test, so that nothing rests for it.
    Without one of them it prints how many rest and how many run.

  The script goes with the old program.

.EXAMPLE
  .\tools\resting-tests.ps1
  .\tools\resting-tests.ps1 -Filter AxKit

.ROLE
  Group: check
  For: coordinator, scripts
  Example: .\tools\resting-tests.ps1
#>
[CmdletBinding()]
param(
    [switch]$Projects,
    [string]$Filter = '',
    [string[]]$Touched = @()
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')

$going = @{}
foreach ($line in @(& (Join-Path $PSScriptRoot 'files-of-6.ps1') -Going)) { $going["$line"] = $true }
if ($going.Count -eq 0) { Write-Host 'resting-tests: the list names no file that goes, so nothing can rest.'; exit 2 }

if ($Touched.Count -gt 0) {
    foreach ($file in $Touched) {
        $path = $file.Replace('\', '/')
        # A file of src or tests the list does not know as staying may be old: then nothing rests.
        if ($path -match '^(src|tests)/' -and ($going.ContainsKey($path) -or -not (Test-Path -LiteralPath (Join-Path $root $path)))) {
            Write-Host "resting-tests: $path is of the old program, so every test runs."
            exit 1
        }
    }
    exit 0
}

# Each test project's files and the classes they declare.
$stays = @{}
$rests = @{}
$filesThatStay = @{}
foreach ($folder in @(Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Directory | Where-Object { $_.Name -like '*.Tests' })) {
    $name = $folder.Name.Substring(0, $folder.Name.Length - '.Tests'.Length)
    $stays[$name] = New-Object 'System.Collections.Generic.HashSet[string]'
    $rests[$name] = New-Object 'System.Collections.Generic.HashSet[string]'
    $filesThatStay[$name] = 0
    foreach ($file in @(Get-ChildItem -LiteralPath $folder.FullName -Filter *.cs -Recurse -File | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })) {
        $path = $file.FullName.Substring($root.Length + 1).Replace('\', '/')
        $text = [IO.File]::ReadAllText($file.FullName)
        $goes = $going.ContainsKey($path)
        if (-not $goes -and $text -match '\[(Fact|Theory|UiFact|StaFact)') { $filesThatStay[$name]++ }
        foreach ($match in [regex]::Matches($text, '(?m)^\s*(?:public|internal)\s+(?:sealed\s+|static\s+|abstract\s+|partial\s+)*class\s+(\w+)')) {
            if ($goes) { [void]$rests[$name].Add($match.Groups[1].Value) } else { [void]$stays[$name].Add($match.Groups[1].Value) }
        }
    }
    $rests[$name].ExceptWith($stays[$name])
}
$running = @(Sort-Ordinal @($filesThatStay.Keys | Where-Object { $filesThatStay[$_] -gt 0 }))
if ($running.Count -eq 0) { Write-Host 'resting-tests: no test stays, which cannot be: nothing rests.'; exit 2 }

if ($Projects) { $running; exit 0 }
if ($Filter) {
    $name = @($rests.Keys | Where-Object { $_ -ieq $Filter })
    if ($name.Count -ne 1) { Write-Host "resting-tests: no test project is called $Filter."; exit 2 }
    @(Sort-Ordinal @($rests[$name[0]] | Where-Object { $_ -like '*Tests' }) | ForEach-Object { "FullyQualifiedName!~.$_." }) -join '&'
    exit 0
}
foreach ($name in $running) {
    "$name`: $(@($rests[$name] | Where-Object { $_ -like '*Tests' }).Count) classes rest, $(@($stays[$name] | Where-Object { $_ -like '*Tests' }).Count) run"
}
"Whole projects that rest: $(@($filesThatStay.Keys | Where-Object { $filesThatStay[$_] -eq 0 }).Count)"
exit 0
