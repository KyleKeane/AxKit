<#
.SYNOPSIS
  Runs a script or a program and writes everything it prints into a file, as UTF-8 without a byte order mark and
  redacted, with "exit <code>" as the file's last line; in place of *> for a long output kept out of the conversation.

.DESCRIPTION
  The pitfall this script removes (2026-12-22): Windows PowerShell 5.1 writes the output of *> and > as UTF-16, and
  the search tool finds nothing in such a file, so the coordinator read a long output whole, or not at all. Here every
  stream of the command (output, errors, warnings, host lines; a program's error output as plain lines) goes, line by
  line as it comes, through tools\redact.ps1 into the file, as UTF-8 without a mark; the last line is "exit <code>",
  the command's own exit code, as tools\native.ps1 prints it. The console gets one line: the file, its number of
  lines and the exit code. The script ends with the command's exit code.

  The forms: .\tools\to-file.ps1 <file> <script or program> <its arguments>. The file comes first; a relative path is
  taken from the current folder, and its folder is made when it is missing. A script's named options and lists reach
  it as written (-Test axTask, axKit), since this script hands its own arguments on whole. A command that stops with
  an error writes that error and "exit 1". Read the file with the search tool or by its last lines; never print it
  whole. The script stays ASCII.

.EXAMPLE
  .\tools\to-file.ps1 $env:TEMP\axkit-work\pages-check.txt .\tools\pages.ps1 -Check
  .\tools\to-file.ps1 $env:TEMP\axkit-work\commit.txt .\tools\commit.ps1 -Subject 'axTask: a line' -BodyFile $env:TEMP\axkit-work\body.txt -Item 'the words' -All -Pages -Test axTask, axKit

.ROLE
  Group: helper
  For: coordinator
  Example: .\tools\to-file.ps1 $env:TEMP\axkit-work\pages-check.txt .\tools\pages.ps1 -Check
#>
# No param block: $args keeps the names of the options it hands on (-Test, -All), which a parameter of remaining
# arguments would turn into plain words.

$ErrorActionPreference = 'Continue'
if ($args.Count -lt 2) {
    Write-Host 'Give the file first, then the script or program and its arguments: .\tools\to-file.ps1 <file> <command> <arguments>.'
    exit 2
}
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath("$($args[0])")
$command = $args[1]
$rest = @()
if ($args.Count -gt 2) { $rest = $args[2..($args.Count - 1)] }

$folder = Split-Path -Parent $out
if ($folder -and -not (Test-Path -LiteralPath $folder)) { [void](New-Item -ItemType Directory -Path $folder -Force) }
$redact = Join-Path $PSScriptRoot 'redact.ps1'
$writer = New-Object IO.StreamWriter($out, $false, (New-Object Text.UTF8Encoding($false)))
$writer.AutoFlush = $true
$count = 0
$global:LASTEXITCODE = 0
$code = 0
try {
    try {
        & $command @rest *>&1 | ForEach-Object {
            if ($_ -is [System.Management.Automation.ErrorRecord]) { $_.Exception.Message } else { "$_" }
        } | & $redact | ForEach-Object { $writer.WriteLine($_); $count++ }
        $code = $global:LASTEXITCODE
        if ($null -eq $code) { $code = 0 }
    } catch {
        "$($_.Exception.Message)" | & $redact | ForEach-Object { $writer.WriteLine($_); $count++ }
        $code = 1
    }
    $writer.WriteLine("exit $code")
    $count++
} finally {
    $writer.Dispose()
}
Write-Host "$(@("$out" | & $redact)[0]): $count lines, the last one exit $code."
exit $code
