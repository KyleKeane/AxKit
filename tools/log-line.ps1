<#
.SYNOPSIS
  Puts one line of the coordinator's log at its head, stamped with the clock: a line in the newest section of the
  handoff notes, or a new section at the head.

.DESCRIPTION
  The pitfall this script removes (the inventory of the errors of 2026-12-23): times written into the notes from
  memory, ahead of the clock, and the log's entry written by a one-off command four times in one night. The handoff
  notes (..\axkit-management\.process\HANDOFF.md, or -File) are a page whose sections are headed
  "## <date>, after <hh:mm> (clock): <title>", the newest first under the page's own lines, each section a list of
  lines "- <hh:mm> (clock): <words>", the newest last. The time is read from this computer's clock as the line is
  written, never typed.

    -Words <text>                 the line is put at the end of the newest section (the first "## " heading of the
                                  page): "- <hh:mm> (clock): <text>"; when that section's heading is of another day,
                                  the line says the date too, "- <yyyy-MM-dd hh:mm> (clock): <text>".
    -Words <text> -Section <title>
                                  a new section is put at the head, before the first "## " heading, headed
                                  "## <yyyy-MM-dd>, after <hh:mm> (clock): <title>", with the line under it.
    -WordsFile <file>             the words read from a file (one paragraph; its line ends become spaces), in place of
                                  -Words, for a long text: the guard refuses a command over 2500 characters.

  The page keeps its byte order mark (or none) and its line ends; nothing else of it changes. A page with no "## "
  heading takes a new section at its end. Exit 0 when the line is written, 2 when the words are missing, hold a line
  end after the file's were joined, or the page is not there. The script stays ASCII.

.EXAMPLE
  .\tools\log-line.ps1 -Words 'PUSHED through 1a2b3c4d; GitHub''s build in progress.'
  .\tools\log-line.ps1 -Section 'HE IS AWAY FOR TEN HOURS' -WordsFile $env:TEMP\axkit-work\log-words.txt

.ROLE
  Group: coordinator
  For: coordinator
  Why: the handoff notes beside the repository are the coordinator's own
  Example: .\tools\log-line.ps1 -Words 'PUSHED through 1a2b3c4d; the build is read next.'
#>
[CmdletBinding()]
param(
    [string]$Words = '',
    [string]$WordsFile = '',
    [string]$Section = '',
    [string]$File = ''
)

$ErrorActionPreference = 'Stop'

if (-not $File) {
    . (Join-Path $PSScriptRoot 'siblings.ps1')
    $File = Join-Path (Get-BesideFolder 'axkit-management') '.process\HANDOFF.md'
}
if ($WordsFile) {
    if (-not (Test-Path -LiteralPath $WordsFile -PathType Leaf)) { Write-Host "No file $WordsFile to read the words from."; exit 2 }
    $Words = (([IO.File]::ReadAllText($WordsFile, [Text.Encoding]::UTF8)) -split '\r?\n' | ForEach-Object { $_.Trim() } | Where-Object { $_ }) -join ' '
}
$Words = $Words.Trim()
if (-not $Words) { Write-Host 'Give the words: -Words <text> or -WordsFile <file>.'; exit 2 }
if ($Words -match '[\r\n]') { Write-Host 'A line of the log is one line: no line end in its words.'; exit 2 }
if (-not (Test-Path -LiteralPath $File -PathType Leaf)) { Write-Host "No page $File to write the line into."; exit 2 }

# The page as text, with its byte order mark and its line ends.
$bytes = [IO.File]::ReadAllBytes($File)
$bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
$skip = 0
if ($bom) { $skip = 3 }
$text = (New-Object Text.UTF8Encoding($false)).GetString($bytes, $skip, $bytes.Length - $skip)
$newline = "`n"
if ($text.Contains("`r`n")) { $newline = "`r`n" }
$lines = New-Object System.Collections.Generic.List[string]
foreach ($one in $text.Split([string[]]@($newline), [StringSplitOptions]::None)) { $lines.Add($one) }

$now = Get-Date
$culture = [Globalization.CultureInfo]::InvariantCulture
$today = $now.ToString('yyyy-MM-dd', $culture)
$clock = $now.ToString('HH:mm', $culture)

# The first section heading of the page, and the end of that section (the line before the next heading, blank lines
# at its end left after the new line).
$first = -1
for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i].StartsWith('## ')) { $first = $i; break } }

if ($Section) {
    $heading = "## $today, after $clock (clock): $($Section.Trim())"
    $block = @($heading, "- $clock (clock): $Words", '')
    if ($first -lt 0) {
        # No section yet: the new one at the page's end, after one blank line.
        while ($lines.Count -gt 0 -and $lines[$lines.Count - 1] -eq '') { $lines.RemoveAt($lines.Count - 1) }
        $lines.Add('')
        foreach ($one in $block) { $lines.Add($one) }
    } else {
        $lines.InsertRange($first, [string[]]$block)
    }
    $said = "A new section at the head of $File, $today $clock by the clock."
} else {
    if ($first -lt 0) { Write-Host "The page $File has no section yet: give -Section <title> to start one."; exit 2 }
    $stamp = "$clock (clock)"
    if (-not $lines[$first].StartsWith("## $today", [StringComparison]::Ordinal)) { $stamp = "$today $clock (clock)" }
    $end = $lines.Count
    for ($i = $first + 1; $i -lt $lines.Count; $i++) { if ($lines[$i].StartsWith('## ')) { $end = $i; break } }
    $at = $end
    while ($at -gt $first + 1 -and $lines[$at - 1].Trim() -eq '') { $at-- }
    $lines.Insert($at, "- ${stamp}: $Words")
    $said = "A line at the end of the newest section of $File, $stamp."
}

$body = (New-Object Text.UTF8Encoding($false)).GetBytes(($lines -join $newline))
$all = $body
if ($bom) { $all = [byte[]]@(0xEF, 0xBB, 0xBF) + $body }
[IO.File]::WriteAllBytes($File, $all)
Write-Host $said
exit 0
