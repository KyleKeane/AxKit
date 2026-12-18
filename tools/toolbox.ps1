<#
.SYNOPSIS
Prints the standing tools of the repository, one line a script with its options, from each script's own header; or
checks that every script has the header the page is made of (-Check).

.DESCRIPTION
The page is for the assistant at the start of a session and after its context was summarized: what can be done with
a tool that exists, before anything is written for the occasion (the review of the sessions up to 2026-12-17: 44
scripts written for one occasion in a day and a half, and a fix proposed that tools\item.ps1 had had for three
weeks, because the list of the tools was not in view). Nothing of it is written by hand, so it cannot go stale: a
line is the script's path, the first sentence of its .SYNOPSIS, and the names of its parameters, read with
PowerShell's own parser. The scripts are those of the repository's top folder and of tools\; the hooks are not
tools to call and are left out.

-About <words> prints, for each script whose path or synopsis holds the words, its whole header: what it is for,
its forms and its examples. That is the page to read before using a tool for the first time in a session.

-Check prints no page. It fails, with a line for each, when a script has no .SYNOPSIS: a tool without one would be
a line with no meaning. tools\pages.ps1 runs it among the quick checks. Nothing is written to disk. The script
stays ASCII.

.EXAMPLE
  .\tools\toolbox.ps1                 every tool, one line each
  .\tools\toolbox.ps1 -About commit   the whole header of each script that has to do with a commit
  .\tools\toolbox.ps1 -Check          every script has its synopsis
#>
[CmdletBinding()]
param([switch]$Check, [string]$About = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')

$files = @(Get-ChildItem -LiteralPath $root -Filter *.ps1 -File) + @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter *.ps1 -File)
$files = @(Sort-Ordinal $files { $_.FullName.Substring($root.Length + 1) })

# One script as the page shows it: its path from the repository's top, its synopsis as one line, its parameters'
# names, and its whole header for -About.
function Get-Tool($file) {
    $tokens = $null
    $errors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($file.FullName, [ref]$tokens, [ref]$errors)
    $options = @()
    if ($null -ne $ast.ParamBlock) { $options = @($ast.ParamBlock.Parameters | ForEach-Object { '-' + $_.Name.VariablePath.UserPath }) }
    # The header is the file's first block comment, and the synopsis is read from its text: PowerShell's own reading
    # (GetHelpContent) gives none for a script that is dot-sourced and starts with a function, since the comment
    # then counts as that function's.
    $header = ''
    $comment = $tokens | Where-Object { $_.Kind -eq 'Comment' -and $_.Text.StartsWith('<#') } | Select-Object -First 1
    if ($null -ne $comment) { $header = $comment.Text }
    $synopsis = ''
    $found = [regex]::Match($header, '(?s)\.SYNOPSIS[ \t]*\r?\n(.*?)(\r?\n[ \t]*\r?\n|\r?\n[ \t]*\.[A-Z]+\b|#>)')
    if ($found.Success) { $synopsis = (($found.Groups[1].Value -split '\s+') -join ' ').Trim() }
    return [pscustomobject]@{ Path = $file.FullName.Substring($root.Length + 1); Synopsis = $synopsis; Options = $options; Header = $header }
}

$tools = @($files | ForEach-Object { Get-Tool $_ })

if ($Check) {
    $without = @($tools | Where-Object { -not $_.Synopsis })
    foreach ($tool in $without) { Write-Host "$($tool.Path): no .SYNOPSIS in its header, so the page of the tools has no line for it (tools\toolbox.ps1)." }
    if ($without.Count -gt 0) { exit 1 }
    Write-Host "The page of the tools can be printed: $($tools.Count) scripts, each with its synopsis."
    exit 0
}

if ($About) {
    $found = @($tools | Where-Object { $_.Path.IndexOf($About, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or $_.Synopsis.IndexOf($About, [StringComparison]::OrdinalIgnoreCase) -ge 0 })
    if ($found.Count -eq 0) { Write-Output "No script's path or synopsis holds '$About'. Every tool: .\tools\toolbox.ps1"; exit 1 }
    foreach ($tool in $found) {
        Write-Output "# $($tool.Path)"
        Write-Output $tool.Header
        Write-Output ''
    }
    exit 0
}

Write-Output "# The standing tools: $($tools.Count) scripts. The whole header of one: .\tools\toolbox.ps1 -About <words>"
foreach ($tool in $tools) {
    # The first sentence: up to the first full stop that ends one, or the whole synopsis.
    $sentence = $tool.Synopsis
    $end = [regex]::Match($sentence, '[.;:](\s|$)')
    if ($end.Success -and $end.Index -ge 20) { $sentence = $sentence.Substring(0, $end.Index) }
    $with = ''
    if ($tool.Options.Count -gt 0) { $with = ' [' + ($tool.Options -join ' ') + ']' }
    Write-Output "$($tool.Path)$with`: $sentence."
}
exit 0
