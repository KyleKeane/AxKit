<#
.SYNOPSIS
  Reads a part of a document without the whole file: one decision of a SPEC, one section of a document or of a
  notes file, chosen lines whole, or the entries of a tracking file that hold some words.

.DESCRIPTION
  Each form prints only what was asked, every line with its file and line number ("docs/axKit/SPEC.md:2573: ..."),
  long lines whole (the Read tool cuts them). Nothing is written. Exit 0 when something was printed, 1 when nothing
  is found, with the words that say what was looked for.

    -Spec <id>                      the one decision of a SPEC with that id (AX-7.2, FR-2.10, TK-5a.1, B-10), from
                                    docs\axKit\SPEC.md or any docs\<app>\SPEC.md: its first line and the lines
                                    that belong to it (the bullet's more indented lines, a heading's section, a table
                                    row alone). An id is found where it is defined, at the start of a bullet, a
                                    heading or a table row, never where another decision names it.
                                    The ids of a prefix in the script's one table (EV-, LH-, MC-, AK-, SR-) are looked
                                    for in the one document that table names (a JSON file by its entry, "id": "SR-1"),
                                    and only there; every other prefix in the SPEC.md files.
    -Prefixes                       the table itself, one line a prefix: the prefix, a tab, the document.
    -Heading <file> <words>         the section of a markdown file whose heading holds the words (without regard to
                                    case), through the line before the next heading of its level or above; every
                                    heading that holds them when there are several.
    -Lines <file> <n>[,<n>...]      those lines whole; a range as 10-20.
    -Entry <json file> <words>      the entries of a tracking file that hold the words: the line that holds them
                                    and, when it is a part of an object spread over lines, that object (cut at 60
                                    lines); the enclosing object being the whole file, the line alone.

  A file is a path from the repository's folder, or a full path. -Repository is the repository's folder, in place of
  this one (the tests). The script stays ASCII.

.EXAMPLE
  .\tools\show.ps1 -Spec AX-7.2
  .\tools\show.ps1 -Heading docs\axKit\working-process.md "What an agent does"
  .\tools\show.ps1 -Lines src\AxTask\CLAUDE.md 12,40-44
  .\tools\show.ps1 -Entry docs\axKit\families.json edge

.ROLE
  Group: find
  For: builder, coordinator, writer
  Example: .\tools\show.ps1 -Spec AX-7.2
#>
[CmdletBinding()]
param(
    [string]$Spec = '',
    [string]$Heading = '',
    [string]$Lines = '',
    [string]$Entry = '',
    [switch]$Prefixes,
    [Parameter(Position = 0, ValueFromRemainingArguments = $true)][string[]]$Words = @(),
    [string]$Repository = ''
)

$ErrorActionPreference = 'Stop'
$base = $Repository
if (-not $base) { $base = Split-Path -Parent $PSScriptRoot }
$wanted = (@($Words) -join ' ').Trim()

function Get-FileLines([string]$Name) {
    $path = $Name
    if (-not [IO.Path]::IsPathRooted($path)) { $path = Join-Path $base $Name }
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        Write-Host "show: there is no file $Name."
        exit 1
    }
    return , [IO.File]::ReadAllLines($path, [Text.Encoding]::UTF8)
}

function Get-ShortName([string]$Name) {
    $full = $Name
    if (-not [IO.Path]::IsPathRooted($full)) { $full = Join-Path $base $Name }
    $full = [IO.Path]::GetFullPath($full)
    $root = [IO.Path]::GetFullPath($base).TrimEnd('\') + '\'
    if ($full.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { $full = $full.Substring($root.Length) }
    return $full.Replace('\', '/')
}

function Write-Span([string]$Name, $Text, [int]$From, [int]$To) {
    for ($n = $From; $n -le $To; $n++) { Write-Output ("{0}:{1}: {2}" -f $Name, ($n + 1), $Text[$n]) }
}

function Get-Indent([string]$Line) { return $Line.Length - $Line.TrimStart().Length }

# The first and last line index of the section that starts at a heading: through the line before the next heading of
# its level or above (a heading inside a code fence is none).
function Get-SectionEnd($Text, [int]$Start, [int]$Level) {
    $fence = $false
    for ($n = $Start + 1; $n -lt $Text.Count; $n++) {
        if ($Text[$n] -match '^\s*```') { $fence = -not $fence; continue }
        if (-not $fence -and $Text[$n] -match '^(#{1,6})\s' -and $Matches[1].Length -le $Level) { return $n - 1 }
    }
    return $Text.Count - 1
}

function Remove-TrailingBlank($Text, [int]$From, [int]$To) {
    while ($To -gt $From -and -not $Text[$To].Trim()) { $To-- }
    return $To
}

# The entries (objects) of a JSON file's lines that a line matches the regex: the line, or the object spread over
# lines that holds it (cut at 60 lines); returns how many were printed.
function Write-Entries([string]$Name, $Text, [string]$Pattern) {
    $count = 0
    # How many objects a line opens (positive) or closes (negative), outside its strings.
    $delta = @()
    foreach ($line in $Text) {
        $depth = 0
        $inside = $false
        for ($k = 0; $k -lt $line.Length; $k++) {
            $c = $line[$k]
            if ($inside) {
                if ($c -eq '\') { $k++ } elseif ($c -eq '"') { $inside = $false }
            } elseif ($c -eq '"') { $inside = $true } elseif ($c -eq '{') { $depth++ } elseif ($c -eq '}') { $depth-- }
        }
        $delta += $depth
    }
    $shown = @{}
    for ($n = 0; $n -lt $Text.Count; $n++) {
        if ($Text[$n] -notmatch $Pattern) { continue }
        $first = $n
        $sum = 0
        if ($delta[$n] -gt 0 -or $Text[$n].TrimStart().StartsWith('{')) { $first = $n } else {
            # Up to the line where the enclosing object opens.
            $sum = $delta[$n]
            $first = -1
            for ($m = $n - 1; $m -ge 0; $m--) {
                if ($sum + $delta[$m] -gt 0 -and $sum -le 0) { $first = $m; break }
                $sum += $delta[$m]
            }
            if ($first -le 0) { $first = $n }
        }
        $last = $n
        if ($first -ne $n -or $delta[$n] -gt 0) {
            # The object's own lines, through the line that closes it.
            $sum = 0
            for ($m = $first; $m -lt $Text.Count; $m++) { $sum += $delta[$m]; $last = $m; if ($sum -le 0) { break } }
        }
        if ($shown.ContainsKey($first)) { continue }
        $shown[$first] = $true
        $cut = $false
        if ($last - $first -ge 60) { $last = $first + 59; $cut = $true }
        Write-Span $Name $Text $first $last
        if ($cut) { Write-Output "$Name`: (cut at 60 lines)" }
        $count++
    }
    # The lines are the function's output; the count goes by the script's own variable.
    $script:entriesPrinted = $count
}

# The one table of prefix to document: where the ids that begin with a prefix are defined, when it is not a SPEC.md
# (an app's or the bundle's SPEC.md holds every prefix not in this table). A JSON file defines an id by its entry,
# `"id": "<id>"`; a markdown file by a bullet, heading or table row that starts with the id. A generated page is never
# a defining document. tools\trace.ps1 reads this table through -Prefixes, never a copy.
$prefixDocuments = [ordered]@{
    'EV' = 'docs/axKit/events.md'
    'LH' = 'docs/axKit/local-help.md'
    'MC' = 'docs/axKit/mcp.md'
    'DM' = 'docs/axKit/dev-mcp.md'
    'AK' = 'docs/axKit/app-kit.md'
    'SR' = 'docs/axKit/security.json'
}

$found = 0

if ($Prefixes) {
    foreach ($key in $prefixDocuments.Keys) { Write-Output ("{0}`t{1}" -f $key, $prefixDocuments[$key]) }
    exit 0
}

if ($Spec) {
    $prefix = ($Spec -split '-')[0]
    if ($prefixDocuments.Contains($prefix)) {
        $folders = @(Join-Path $base $prefixDocuments[$prefix].Replace('/', '\'))
    } else {
        $folders = @(Join-Path $base 'docs\axKit\SPEC.md') + @(Get-ChildItem -LiteralPath (Join-Path $base 'docs') -Directory | Where-Object { $_.Name -ne 'axKit' } | ForEach-Object { Join-Path $_.FullName 'SPEC.md' })
    }
    $definition = '^(\s*)(?:([-*]\s+)|(#{1,6})\s+|(\|\s*))\**' + [regex]::Escape($Spec) + '(?![A-Za-z0-9]|\.[0-9])'
    foreach ($file in $folders) {
        if (-not (Test-Path -LiteralPath $file)) { continue }
        $text = [IO.File]::ReadAllLines($file, [Text.Encoding]::UTF8)
        $name = Get-ShortName $file
        if ($file -like '*.json') {
            Write-Entries $name $text ('"id"\s*:\s*"' + [regex]::Escape($Spec) + '"')
            $found += $script:entriesPrinted
            continue
        }
        for ($n = 0; $n -lt $text.Count; $n++) {
            if ($text[$n] -notmatch $definition) { continue }
            $indent = $Matches[1].Length
            $last = $n
            if ($Matches[3]) {
                $last = Remove-TrailingBlank $text $n (Get-SectionEnd $text $n $Matches[3].Length)
            } elseif ($Matches[2]) {
                for ($m = $n + 1; $m -lt $text.Count; $m++) {
                    if (-not $text[$m].Trim()) { continue }
                    if ((Get-Indent $text[$m]) -gt $indent) { $last = $m } else { break }
                }
            }
            Write-Span $name $text $n $last
            $found++
        }
    }
    if ($found -eq 0) { Write-Host "show: no SPEC defines $Spec (a bullet, heading or table row that starts with it, or a JSON entry with that id)."; exit 1 }
    exit 0
}

if ($Heading) {
    if (-not $wanted) { Write-Host 'show: -Heading <file> needs the words of the heading.'; exit 1 }
    $text = Get-FileLines $Heading
    $name = Get-ShortName $Heading
    $fence = $false
    for ($n = 0; $n -lt $text.Count; $n++) {
        if ($text[$n] -match '^\s*```') { $fence = -not $fence; continue }
        if ($fence -or $text[$n] -notmatch '^(#{1,6})\s+(.*)$') { continue }
        if ($Matches[2].IndexOf($wanted, [StringComparison]::OrdinalIgnoreCase) -lt 0) { continue }
        $last = Remove-TrailingBlank $text $n (Get-SectionEnd $text $n $Matches[1].Length)
        Write-Span $name $text $n $last
        $found++
    }
    if ($found -eq 0) { Write-Host "show: no heading of $name holds '$wanted'."; exit 1 }
    exit 0
}

if ($Lines) {
    if (-not $wanted) { Write-Host 'show: -Lines <file> needs line numbers, such as 12,40 or 10-20.'; exit 1 }
    $text = Get-FileLines $Lines
    $name = Get-ShortName $Lines
    foreach ($part in ($wanted -split '[,\s]+' | Where-Object { $_ })) {
        if ($part -notmatch '^(\d+)(?:-(\d+))?$') { Write-Host "show: '$part' is no line number or range."; exit 1 }
        $from = [int]$Matches[1]
        $to = $from
        if ($Matches[2]) { $to = [int]$Matches[2] }
        if ($from -lt 1 -or $to -lt $from -or $to -gt $text.Count) { Write-Host "show: $part is outside $name, which has $($text.Count) lines."; exit 1 }
        Write-Span $name $text ($from - 1) ($to - 1)
        $found++
    }
    exit 0
}

if ($Entry) {
    if (-not $wanted) { Write-Host 'show: -Entry <json file> needs the words to look for.'; exit 1 }
    $text = Get-FileLines $Entry
    $name = Get-ShortName $Entry
    Write-Entries $name $text ('(?i)' + [regex]::Escape($wanted))
    $found = $script:entriesPrinted
    if ($found -eq 0) { Write-Host "show: no entry of $name holds '$wanted'."; exit 1 }
    exit 0
}

Write-Host 'show: say what to read: -Spec <id>, -Heading <file> <words>, -Lines <file> <n>[,<n>], -Entry <json file> <words>, or -Prefixes.'
exit 1
