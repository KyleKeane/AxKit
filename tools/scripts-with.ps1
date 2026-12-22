<#
.SYNOPSIS
  Finds the window scripts (tests\scripts) that hold a sentence, a goal or a key press, each line with its script,
  its line number and the goal or check it stands in.

.DESCRIPTION
  The question a builder asked by a helper made for the occasion (which scripts say this sentence, press this key,
  stand in this goal) in one call. Every line of every script of tests\scripts\<app>\*.txt is read; a line is found
  when it holds the words (without regard to case, a part of a line is enough: a spoken sentence, a goal's title, a
  command name) and, when -Key is given, is a "keys" line that presses that key (a whole key of the line, such as
  ctrl+shift+up, without regard to case). At least one of the words and -Key is needed; given both, a line must
  satisfy both. -App <app> keeps to one app's folder.

  A line is printed as "<app>/<script>:<line>: <text>  [in <Goal or Check: its title>]"; a line above the script's
  first goal has no goal part. The last line says how many lines in how many scripts. Exit 0 when something is found,
  1 when nothing is. Nothing is written. -Repository is the repository's folder, in place of this one (the tests).
  The script stays ASCII.

.EXAMPLE
  .\tools\scripts-with.ps1 "Edge" -App axTask
  .\tools\scripts-with.ps1 -Key ctrl+pagedown
  .\tools\scripts-with.ps1 "Folder changed" -Key enter

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\scripts-with.ps1 'Edge' -App axTask
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0, ValueFromRemainingArguments = $true)][string[]]$Words = @(),
    [string]$Key = '',
    [string]$App = '',
    [string]$Repository = ''
)

$ErrorActionPreference = 'Stop'
$base = $Repository
if (-not $base) { $base = Split-Path -Parent $PSScriptRoot }
$wanted = (@($Words) -join ' ').Trim()
if (-not $wanted -and -not $Key) {
    Write-Host 'scripts-with: give the words to look for, or -Key <key>.'
    exit 1
}

$folder = Join-Path $base 'tests\scripts'
if (-not (Test-Path -LiteralPath $folder)) {
    Write-Host 'scripts-with: there is no tests\scripts folder.'
    exit 1
}
$apps = @(Get-ChildItem -LiteralPath $folder -Directory | Sort-Object Name)
if ($App) { $apps = @($apps | Where-Object { $_.Name -ieq $App }) }
if ($apps.Count -eq 0) {
    Write-Host "scripts-with: no app folder of tests\scripts is named '$App'."
    exit 1
}

$lines = 0
$scripts = 0
foreach ($appFolder in $apps) {
    foreach ($script in @(Get-ChildItem -LiteralPath $appFolder.FullName -Filter *.txt -File | Sort-Object Name)) {
        $text = [IO.File]::ReadAllLines($script.FullName, [Text.Encoding]::UTF8)
        $goal = ''
        $any = $false
        for ($n = 0; $n -lt $text.Count; $n++) {
            $row = $text[$n]
            if ($row -match '^#\s*(Goal|Check):\s*(.+?)\s*$') { $goal = "$($Matches[1]): $($Matches[2])" }
            if ($wanted -and $row.IndexOf($wanted, [StringComparison]::OrdinalIgnoreCase) -lt 0) { continue }
            if ($Key) {
                if ($row -notmatch '^\s*keys\s+(.+?)\s*$') { continue }
                $pressed = @($Matches[1] -split '\s+')
                if (-not ($pressed | Where-Object { $_ -ieq $Key })) { continue }
            }
            $where = ''
            if ($goal) { $where = "  [in $goal]" }
            Write-Output ("{0}/{1}:{2}: {3}{4}" -f $appFolder.Name, $script.Name, ($n + 1), $row.Trim(), $where)
            $lines++
            $any = $true
        }
        if ($any) { $scripts++ }
    }
}

if ($lines -eq 0) {
    Write-Host 'scripts-with: no line of the window scripts holds that.'
    exit 1
}
Write-Output "scripts-with: $lines lines in $scripts scripts."
exit 0
