<#
.SYNOPSIS
Prints docs\axKit\files-of-6.json, the list that claims every tracked file as new, kept or going for release 6: the
counts of each part, then a line for each claim; or the old files one app or piece reads as a source (-For); or holds
the list to the files (-Check).

.DESCRIPTION
The maintainer's decision of 2026-12-31, a clean start in this project: every file is claimed as new, kept or going,
and a check fails on one that is not. The list says how it is written in its own "about". It has two parts, axKit (what
is shipped, its specifications and its tests) and development (the procedure, the tools, the checks, the release).

The most exact path claims a file: a path that names the file; then the deeper folder; and in one folder a name with
* before the folder itself. * stands for any words within one folder.

A going line whose files are deleted says "gone": true and stays in the list: -For goes on naming its files, which are
read from the commit "prototype" (git show <commit>:<path>), and a new line may claim the same path.

-For <app or piece> prints the lines that name it as a reader, with their paths, and the lines whose words of what
comes next name it; without a match it prints every reader the list knows.

-Check prints the counts and exits with 1 when
  - a tracked file is claimed by no line;
  - two lines of different fates claim a file and neither is the more exact, or a path stands twice in the list;
  - a path claims no file, unless its line is new or gone;
  - a file of a going line is still there though its step is done, or though the line says gone;
  - a line lacks what its fate needs: kept a why, going a step of the list and a next, open a question;
  - a going line of a later step than the first says no why: what kept tool, check or release step runs on it.
An open line passes, and the check says how many there are. A file git does not track yet and no line claims is named
and does not fail: it fails once it is added. The files are read with one git ls-files, so the check takes about a
second. tools\pages.ps1 runs it with the other quick checks. The script stays ASCII.

.EXAMPLE
  .\tools\files-of-6.ps1                 the counts and every line
  .\tools\files-of-6.ps1 -For axEdit     the old files to read when axEdit is written
  .\tools\files-of-6.ps1 -Check          whether every file is claimed

.ROLE
  Group: check
  For: builder, coordinator
  Example: .\tools\files-of-6.ps1 -For axEdit
#>
[CmdletBinding()]
param([string]$For, [switch]$Check)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
. (Join-Path $here 'ordinal.ps1')
$listName = 'docs/axKit/files-of-6.json'
$text = [IO.File]::ReadAllText((Join-Path $root $listName), [Text.Encoding]::UTF8)
# The parser's own message prints the whole file, so only its first words are said.
try { $data = $text | ConvertFrom-Json } catch {
    "$listName is not JSON: $($_.Exception.Message.Substring(0, [Math]::Min(80, $_.Exception.Message.Length)))"
    exit 1
}

$problems = New-Object System.Collections.Generic.List[string]
$partNames = 'axKit', 'development'
$fateNames = 'new', 'kept', 'going', 'open'
$needs = @{ 'new' = @(); 'kept' = @('why'); 'going' = @('step', 'next'); 'open' = @('question') }

$stepDone = @{}
foreach ($step in @($data.steps)) { $stepDone["$($step.step)"] = [bool]$step.done }
$firstStep = [int](@($data.steps | ForEach-Object { [int]$_.step }) | Measure-Object -Minimum).Minimum

# One entry a line of the list: what it says, whether its files are to be gone, and how many files it claims.
$entries = New-Object System.Collections.Generic.List[object]
foreach ($line in @($data.lines)) {
    $paths = @($line.paths | Where-Object { $_ })
    $entry = [pscustomobject]@{
        Part = "$($line.part)"; Fate = "$($line.fate)"; Step = "$($line.step)"; Paths = $paths; Line = $line; Files = 0
        Gone = [bool]$line.gone -or ("$($line.fate)" -eq 'going' -and $stepDone["$($line.step)"])
    }
    $name = "the line of $($paths | Select-Object -First 1)"
    if ($paths.Count -eq 0) { $problems.Add("A line of $listName names no path.") }
    if ($partNames -cnotcontains $entry.Part) { $problems.Add("$name is of no part: $($entry.Part). A line is of $($partNames -join ' or ').") }
    if ($fateNames -cnotcontains $entry.Fate) { $problems.Add("$name has no fate of the list: $($entry.Fate). A fate is $($fateNames -join ', ').") }
    foreach ($field in @($needs[$entry.Fate])) {
        if ($field -and [string]::IsNullOrWhiteSpace("$($line.$field)")) { $problems.Add("$name is $($entry.Fate) and says no '$field'.") }
    }
    if ($entry.Step -and -not $stepDone.ContainsKey($entry.Step)) { $problems.Add("$name names step $($entry.Step), which is no step of the list.") }
    if ($entry.Fate -ceq 'going' -and -not $entry.Gone -and $stepDone.ContainsKey($entry.Step) -and [int]$entry.Step -gt $firstStep -and [string]::IsNullOrWhiteSpace("$($line.why)")) {
        $problems.Add("$name goes only in step $($entry.Step) and says no 'why': what is going goes in step $firstStep, unless a kept tool, check or release step runs on it.")
    }
    if ($line.gone -and $entry.Fate -ne 'going') { $problems.Add("$name says gone and is $($entry.Fate): only a going line is gone.") }
    $entries.Add($entry)
}

# The claims by the path they are looked up with: a file or a folder by its path, a name with * by its folder. A gone
# line's claims stand apart, asked only when no other line claims the file: a new file may take the place of an old one.
function New-Claims { return @{ Exact = @{}; Folder = @{}; Pattern = @{} } }
$standing = New-Claims
$gone = New-Claims
$claims = New-Object System.Collections.Generic.List[object]
foreach ($entry in $entries) {
    foreach ($path in $entry.Paths) {
        $claim = [pscustomobject]@{ Entry = $entry; Path = "$path"; Name = ''; Files = 0 }
        $table = if ($entry.Gone) { $gone } else { $standing }
        $cut = $claim.Path.LastIndexOf('/')
        if ($claim.Path.EndsWith('/')) { $kind = 'Folder'; $key = $claim.Path }
        elseif ($claim.Path.Contains('*')) {
            $kind = 'Pattern'
            $key = $claim.Path.Substring(0, $cut + 1)
            $claim.Name = '^' + [regex]::Escape($claim.Path.Substring($cut + 1)).Replace('\*', '.*') + '$'
        } else { $kind = 'Exact'; $key = $claim.Path }
        if ($key.Contains('*')) { $problems.Add("$($claim.Path) has a * in a folder's name: * stands only in the last name.") }
        if (-not $table[$kind].ContainsKey($key)) { $table[$kind][$key] = New-Object System.Collections.Generic.List[object] }
        foreach ($other in $table[$kind][$key]) {
            if ($other.Path -ceq $claim.Path) { $problems.Add("$($claim.Path) stands twice in $listName.") }
        }
        $table[$kind][$key].Add($claim)
        $claims.Add($claim)
    }
}

# The most exact claims of a file, none when no line claims it.
function Find-Claims($table, [string]$file) {
    if ($table.Exact.ContainsKey($file)) { return $table.Exact[$file] }
    $folder = $file.Substring(0, $file.LastIndexOf('/') + 1)
    if ($table.Pattern.ContainsKey($folder)) {
        $last = $file.Substring($folder.Length)
        $found = @($table.Pattern[$folder] | Where-Object { $last -match $_.Name })
        if ($found.Count -gt 0) { return $found }
    }
    while ($folder) {
        if ($table.Folder.ContainsKey($folder)) { return $table.Folder[$folder] }
        $folder = $folder.Substring(0, $folder.TrimEnd('/').LastIndexOf('/') + 1)
    }
}

function Read-Files([string[]]$which) {
    $names = @(& git -C $root -c core.quotepath=off ls-files $which)
    if ($LASTEXITCODE -ne 0) { throw 'git ls-files did not answer, so the files are not known.' }
    return $names
}

foreach ($file in (Read-Files @('--cached'))) {
    # A file deleted in the working tree and not yet in git's index is gone.
    if (-not [IO.File]::Exists((Join-Path $root $file))) { continue }
    $found = @(Find-Claims $standing $file)
    if ($found.Count -eq 0) { $found = @(Find-Claims $gone $file) }
    if ($found.Count -eq 0) { $problems.Add("$file is claimed by no line: say in $listName whether it is new, kept or going."); continue }
    $first = $found[0]
    foreach ($other in $found) {
        if ($other.Entry.Part -cne $first.Entry.Part -or $other.Entry.Fate -cne $first.Entry.Fate -or $other.Entry.Step -cne $first.Entry.Step) {
            $problems.Add("$file is claimed by $($first.Path) and by $($other.Path), of different fates, and neither is the more exact: give the file a path of its own.")
        }
        $other.Files++
    }
    $first.Entry.Files++
    if ($first.Entry.Gone) { $problems.Add("$file is still there, though its line is gone or its step $($first.Entry.Step) is done.") }
}

foreach ($claim in $claims) {
    if ($claim.Files -eq 0 -and -not $claim.Entry.Gone -and $claim.Entry.Fate -ne 'new') { $problems.Add("$($claim.Path) claims no file: correct the path, take it out, or say the line is gone.") }
}

function Get-Counts {
    foreach ($part in $partNames) {
        $words = foreach ($fate in $fateNames) {
            $mine = @($entries | Where-Object { $_.Part -ceq $part -and $_.Fate -ceq $fate })
            $files = ($mine | Measure-Object -Property Files -Sum).Sum
            $text = "$fate $([int]$files)"
            if ($fate -eq 'going' -and $files) {
                $steps = foreach ($step in @($data.steps)) {
                    $inStep = [int](($mine | Where-Object { $_.Step -eq "$($step.step)" } | Measure-Object -Property Files -Sum).Sum)
                    if ($inStep) { "step $($step.step): $inStep" }
                }
                $text += " ($($steps -join ', '))"
            }
            $text
        }
        "${part}, files: $($words -join '; ')."
    }
}

function Get-EntryText($entry) {
    $line = $entry.Line
    $files = if ($entry.Files -eq 1) { '1 file' } else { "$($entry.Files) files" }
    $head = switch -CaseSensitive ($entry.Fate) {
        'going' { "Going, step $($entry.Step), $files" + $(if ($entry.Gone) { ', gone' }) + ". Next: $($line.next)." + $(if ($line.why) { " Stays until then: $($line.why)." }) + $(if ($line.source) { " Read by: $(@($line.source) -join ', ')." }) }
        'kept' { "Kept, $files. Why: $($line.why)." }
        'open' { "Open, $files. $($line.question)" }
        default { "New, $files." }
    }
    if ($line.then) { $head += " Then, $($line.then)." }
    "$head Paths: $($entry.Paths -join ', ')"
}

if ($For) {
    $read = @($entries | Where-Object { @($_.Line.source) -contains $For })
    if ($read.Count -eq 0) {
        "No line names $For as a reader. The readers: $(@(Sort-Ordinal @($entries | ForEach-Object { $_.Line.source } | Where-Object { $_ } | Select-Object -Unique)) -join ', ')."
        exit 1
    }
    "What $For reads as a source, in $($read.Count) lines. Once a file is deleted: git show $($data.prototype):<path>"
    foreach ($entry in $read) { ''; Get-EntryText $entry }
    exit 0
}

if (-not $Check) {
    "Release 6, every file claimed. The whole prototype is in commit $($data.prototype)."
    Get-Counts
    foreach ($part in $partNames) {
        ''
        "Part $part"
        foreach ($entry in $entries) { if ($entry.Part -ceq $part) { ''; Get-EntryText $entry } }
    }
    if ($problems.Count -gt 0) { ''; "The list does not hold: $($problems.Count) problem(s), named by .\tools\files-of-6.ps1 -Check." }
    exit 0
}

foreach ($file in (Read-Files @('--others', '--exclude-standard'))) {
    if (@(Find-Claims $standing $file).Count -eq 0) { "Not tracked yet and claimed by no line of ${listName}: $file" }
}
Get-Counts
$openLines = @($entries | Where-Object { $_.Fate -ceq 'open' }).Count
if ($problems.Count -gt 0) {
    $problems
    "files-of-6: $($problems.Count) problem(s); correct $listName, or delete what is still there."
    exit 1
}
"files-of-6: every tracked file is claimed; $openLines open line(s)."
exit 0
