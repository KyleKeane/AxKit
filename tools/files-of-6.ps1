<#
.SYNOPSIS
Prints docs\axKit\files-of-6.json, the list that claims every tracked file as new, kept or going for release 6: the
counts of each part, then a line for each claim; or the old files one app or piece reads as a source (-For); or the
kept files not yet read against the canon (-Unread), records a reading (-Read) and marks step 3 done once all are read
(-Close); or holds the list and the readings to the files (-Check).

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

-Going prints the path of each file that goes and is still there, one a line, for tools\resting-tests.ps1.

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

The readings (the maintainer, 2027-01-01: each file is read line by line as it moves over and compared with the new
specification). A kept file is a candidate, and counts as moved over only when its present content was read against the
canon of release 6 (docs\axKit\documents.md). docs\axKit\files-read.json holds one entry a file read, with git's hash of
the content, so that a file changed after its reading is unread again.

-Unread [<path or part>] prints how many kept files are unread and their lines, then each of them under the line that
claims it: all, those whose path starts with the words given, or those of part axKit or development.

-Read <paths> -Outcome <holds, mended or until> -Unit <who read> -Note <what was found> records a reading of each file
named, as it is on the disk. It takes files alone, never a folder or a pattern, and records none when it refuses one.
until names the lines that stay old: -Old <words of the file> -Until <step> -Why <reason>, as many of each, and the
step is later than the first. The note of a page that a script writes names that script; an old line there is mended
in the script. A file that should go is not read here: its line in files-of-6.json says going.

-Close alone marks the first step done, and refuses while a kept file is unread, a file going in that step is still
there or the list does not hold. It writes beside done the commit the change stands on (closedOn).

-Check says how many kept files are unread, and exits with 1 also when
  - an entry names a file that is not kept or not there, stands twice, or lacks something;
  - an until names a step that is done;
  - the first step is done without -Close, or a kept file has no entry once it is done;
  - the first step is done here and not yet in git's last commit, and a kept file changed since it was read: so the
    change that closes it holds every file as it was read. In later commits a changed file passes.

.EXAMPLE
  .\tools\files-of-6.ps1                 the counts and every line
  .\tools\files-of-6.ps1 -For axEdit     the old files to read when axEdit is written
  .\tools\files-of-6.ps1 -Unread tools/  the kept files of a folder still to be read
  .\tools\files-of-6.ps1 -Read tools/ordinal.ps1 -Outcome holds -Unit u130 -Note 'Names no app and no window.'
  .\tools\files-of-6.ps1 -Read tools/apps.ps1 -Outcome until -Unit u130 -Note 'Reads Dispatch.' -Old 'Dispatch.cs' -Until 5 -Why 'the rows of apps come then'
  .\tools\files-of-6.ps1 -Close          mark step 3 done, once nothing is unread
  .\tools\files-of-6.ps1 -Check          whether every file is claimed, and how many are unread

.ROLE
  Group: check
  For: builder, coordinator
  Example: .\tools\files-of-6.ps1 -For axEdit
#>
[CmdletBinding()]
param([string]$For, [switch]$Check, [switch]$Unread, [Parameter(Position = 0)][string]$Which,
    [string[]]$Read, [string]$Outcome, [string]$Unit, [string]$Note, [string[]]$Old, [int[]]$Until, [string[]]$Why,
    [switch]$Close, [switch]$Going)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
. (Join-Path $here 'ordinal.ps1')
$listName = 'docs/axKit/files-of-6.json'
$recordName = 'docs/axKit/files-read.json'
$reading = $PSBoundParameters.ContainsKey('Read')
if ($Which -and -not $Unread) { "$Which goes with -Unread. To record a reading: -Read <paths> -Outcome, -Unit, -Note."; exit 1 }
if (-not $reading -and ($Outcome -or $Unit -or $Note -or $Old -or $Until -or $Why)) { 'Nothing recorded: name the files with -Read.'; exit 1 }

# The parser's own message prints the whole file, so only its first words are said.
function Read-Json([string]$name) {
    try { [IO.File]::ReadAllText((Join-Path $root $name), [Text.Encoding]::UTF8) | ConvertFrom-Json } catch {
        throw "$name is not JSON: $($_.Exception.Message.Substring(0, [Math]::Min(80, $_.Exception.Message.Length)))"
    }
}
try { $data = Read-Json $listName; $record = Read-Json $recordName } catch { $_.Exception.Message; exit 1 }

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

# The kept files, each with the line that claims it and the hash git holds of it: that of the index, which is the
# content on the disk unless git names the file as modified (below).
$kept = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)
foreach ($tracked in (Read-Files @('--stage'))) {
    $tab = $tracked.IndexOf("`t")
    $file = $tracked.Substring($tab + 1)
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
    if ($Going -and $first.Entry.Fate -ceq 'going') { $file }
    if ($first.Entry.Fate -ceq 'kept') { $kept[$file] = [pscustomobject]@{ Path = $file; Entry = $first.Entry; Blob = $tracked.Split(' ')[1]; State = '' } }
}
if ($Going) { exit 0 }
$modified = @(Read-Files @('--modified') | Where-Object { $kept.ContainsKey($_) } | Select-Object -Unique)
if ($modified.Count -gt 0) {
    # As words of the command, a hundred at a time: a pipe to git begins with a byte order mark where the caller set the encoding.
    $hashes = @()
    for ($n = 0; $n -lt $modified.Count; $n += 100) {
        $some = @($modified[$n..([Math]::Min($n + 99, $modified.Count - 1))])
        $hashes += @(& git -C $root hash-object -- $some)
        if ($LASTEXITCODE -ne 0) { break }
    }
    if ($LASTEXITCODE -ne 0 -or $hashes.Count -ne $modified.Count) { throw 'git hash-object did not answer, so what was read is not known.' }
    for ($n = 0; $n -lt $modified.Count; $n++) { $kept[$modified[$n]].Blob = $hashes[$n] }
}

foreach ($claim in $claims) {
    if ($claim.Files -eq 0 -and -not $claim.Entry.Gone -and $claim.Entry.Fate -ne 'new') { $problems.Add("$($claim.Path) claims no file: correct the path, take it out, or say the line is gone.") }
}

# The readings: each entry of the record held to its form, its file and the steps.
$outcomes = 'holds', 'mended', 'until'
$readings = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)
foreach ($entry in @($record.files | Where-Object { $null -ne $_ })) {
    $path = "$($entry.path)"
    $name = "The reading of $path in $recordName"
    if (-not $path) { $problems.Add("An entry of $recordName names no path."); continue }
    if ($readings.ContainsKey($path)) { $problems.Add("${name} stands twice: read the file again with -Read, which leaves one.") }
    $readings[$path] = $entry
    if (-not $kept.ContainsKey($path)) { $problems.Add("$name is of a file that is not kept or not there: take the entry out."); continue }
    if ("$($entry.blob)" -cnotmatch '^[0-9a-f]{40}$') { $problems.Add("$name has no hash of git's in 'blob'.") }
    if ($outcomes -cnotcontains "$($entry.outcome)") { $problems.Add("$name has no outcome of the list: $($entry.outcome). An outcome is $($outcomes -join ', ').") }
    foreach ($field in 'unit', 'note') { if ([string]::IsNullOrWhiteSpace("$($entry.$field)")) { $problems.Add("$name says no '$field'.") } }
    $oldLines = @($entry.old | Where-Object { $null -ne $_ })
    if (($entry.outcome -ceq 'until') -ne ($oldLines.Count -gt 0)) { $problems.Add("$name is $($entry.outcome) with $($oldLines.Count) old lines: until names them under 'old', and no other outcome has any.") }
    foreach ($line in $oldLines) {
        foreach ($field in 'words', 'step', 'why') { if ([string]::IsNullOrWhiteSpace("$($line.$field)")) { $problems.Add("$name has an old line that says no '$field'.") } }
        if (-not $stepDone.ContainsKey("$($line.step)") -or [int]$line.step -le $firstStep) { $problems.Add("$name leaves an old line until step $($line.step), which is no step of the list after step $firstStep.") }
        elseif ($stepDone["$($line.step)"]) { $problems.Add("$name leaves '$($line.words)' until step $($line.step), which is done: mend the line and read the file again.") }
    }
}

$unreadFiles = New-Object System.Collections.Generic.List[object]
foreach ($file in @(Sort-Ordinal @($kept.Values) { $_.Path })) {
    if (-not $readings.ContainsKey($file.Path)) { $file.State = 'never read' }
    elseif ($readings[$file.Path].blob -cne $file.Blob) { $file.State = 'changed since it was read' }
    if ($file.State) { $unreadFiles.Add($file) }
}
$changedCount = @($unreadFiles | Where-Object { $_.State -ne 'never read' }).Count

# Once the first step is done every kept file has its reading. The change that marks it done, the one git's last commit
# does not hold yet, has each file as it was read; after it a changed file passes.
if ($stepDone["$firstStep"]) {
    $firstLine = @($data.steps | Where-Object { [int]$_.step -eq $firstStep })[0]
    if ("$($firstLine.closedOn)" -cnotmatch '^[0-9a-f]{40}$') { $problems.Add("Step $firstStep is marked done by hand: set done to false and run .\tools\files-of-6.ps1 -Close, which alone marks it.") }
    $before = (@(& git -C $root show "HEAD:$listName") -join "`n")
    $closedBefore = $LASTEXITCODE -eq 0 -and @(($before | ConvertFrom-Json).steps | Where-Object { [int]$_.step -eq $firstStep -and $_.done }).Count -gt 0
    foreach ($file in $unreadFiles) {
        if ($file.State -eq 'never read' -or -not $closedBefore) { $problems.Add("$($file.Path) is kept and $($file.State), and step $firstStep is marked done: read it against the canon and record it with -Read.") }
    }
}

function Get-Number([int]$count, [string]$one) { if ($count -eq 1) { "1 $one" } else { "$count ${one}s" } }

function Get-UnreadText {
    $more = if ($changedCount) { " $changedCount of them changed since being read." }
    "Kept files not read against the canon in their present content: $($unreadFiles.Count) of $($kept.Count).$more"
}

if ($reading) {
    $refused = New-Object System.Collections.Generic.List[string]
    $paths = @($Read | ForEach-Object { "$_".Replace('\', '/') -creplace '^\./', '' } | Select-Object -Unique)
    if (@($paths | Where-Object { $_ }).Count -eq 0) { $refused.Add('-Read names no file.') }
    if ($outcomes -cnotcontains $Outcome) { $refused.Add("-Outcome is $($outcomes -join ', ')$(if ($Outcome) { ", not $Outcome" }).") }
    if ([string]::IsNullOrWhiteSpace($Unit)) { $refused.Add('-Unit says who read it, and is empty.') }
    if ([string]::IsNullOrWhiteSpace($Note)) { $refused.Add('-Note says what was found, and is empty.') }
    $counts = @(@($Old).Count, @($Until).Count, @($Why).Count)
    if ($Outcome -ceq 'until') {
        if (-not $Old -or -not $Until -or -not $Why -or $counts[0] -ne $counts[1] -or $counts[0] -ne $counts[2]) { $refused.Add('until needs -Old, -Until and -Why, as many of each: the words that stay, the step they go in, and why.') }
        if (@(@($Old) + @($Why) | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -gt 0) { $refused.Add('-Old and -Why each say something for every line.') }
        foreach ($number in @($Until | Where-Object { $null -ne $_ })) {
            if (-not $stepDone.ContainsKey("$number") -or $number -le $firstStep -or $stepDone["$number"]) { $refused.Add("Step $number is no step after step $firstStep that is still to come.") }
        }
    } elseif ($Old -or $Until -or $Why) { $refused.Add('-Old, -Until and -Why go with the outcome until alone.') }

    $pagesScript = Join-Path $here 'pages.ps1'
    $pagePatterns = if ([IO.File]::Exists($pagesScript)) { @(& $pagesScript -Written | ForEach-Object { '^' + [regex]::Escape($_).Replace('\*', '[^/]*') + '$' }) }
    foreach ($path in @($paths | Where-Object { $_ })) {
        if ($path.Contains('*') -or $path.Contains('?') -or [IO.Directory]::Exists((Join-Path $root $path))) { $refused.Add("$path is a folder or a pattern: name each file that was read."); continue }
        if (-not $kept.ContainsKey($path)) { $refused.Add("$path is no kept file that git tracks: nothing to read, or its path is written otherwise."); continue }
        if (@($pagePatterns | Where-Object { $_ -and $path -cmatch $_ }).Count -gt 0 -and $Note -notmatch '[\w-]+\.ps1') { $refused.Add("$path is written by a script: the note names it, as in tools/apps-page.ps1.") }
        if ($Outcome -ceq 'until') {
            $content = [IO.File]::ReadAllText((Join-Path $root $path))
            foreach ($words in @($Old | Where-Object { $_ })) { if (-not $content.Contains($words)) { $refused.Add("$path does not hold the words '$words': -Old gives them as they stand in one line of the file.") } }
        }
    }
    if ($refused.Count -gt 0) { "Nothing recorded, $(Get-Number $refused.Count 'reason'):"; $refused; exit 1 }

    foreach ($path in $paths) {
        $entry = [ordered]@{ path = $path; blob = $kept[$path].Blob; outcome = $Outcome; unit = $Unit.Trim(); note = $Note.Trim() }
        if ($Outcome -ceq 'until') { $entry.old = @(for ($n = 0; $n -lt $Old.Count; $n++) { [ordered]@{ words = $Old[$n]; step = $Until[$n]; why = $Why[$n].Trim() } }) }
        $readings[$path] = [pscustomobject]$entry
        if ($kept[$path].State) { [void]$unreadFiles.Remove($kept[$path]); if ($kept[$path].State -ne 'never read') { $changedCount-- } }
    }
    # One entry a line. ConvertTo-Json of Windows PowerShell writes ' < > & as escapes; they are put back as they are read.
    $lines = @(Sort-Ordinal @($readings.Values) { $_.path } | ForEach-Object {
            '    ' + [regex]::Replace((ConvertTo-Json -InputObject $_ -Depth 5 -Compress), '\\\\|\\u(0027|003c|003e|0026)', {
                    param($found) if ($found.Groups[1].Success) { [string][char][Convert]::ToInt32($found.Groups[1].Value, 16) } else { $found.Value } })
        })
    $recordPath = Join-Path $root $recordName
    $end = if ([IO.File]::ReadAllText($recordPath).Contains("`r`n")) { "`r`n" } else { "`n" }
    $about = [regex]::Replace((ConvertTo-Json -InputObject "$($record.about)"), '\\u0027', "'")
    $newText = "{$end  ""about"": $about,$end  ""files"": [$end" + ($lines -join ",$end") + "$end  ]$end}$end"
    [IO.File]::WriteAllText($recordPath, $newText, (New-Object System.Text.UTF8Encoding($false)))
    "Recorded: $(Get-Number $paths.Count 'file'), $Outcome."
    Get-UnreadText
    exit 0
}

if ($Unread) {
    $wanted = $Which.Replace('\', '/') -creplace '^\./', ''
    $chosen = @($unreadFiles | Where-Object { -not $wanted -or $_.Entry.Part -ceq $wanted -or $_.Path.StartsWith($wanted, [StringComparison]::OrdinalIgnoreCase) })
    if ($wanted -and @($kept.Values | Where-Object { $_.Entry.Part -ceq $wanted -or $_.Path.StartsWith($wanted, [StringComparison]::OrdinalIgnoreCase) }).Count -eq 0) {
        "No kept file's path starts with $Which, and it is no part: $($partNames -join ', ')."
        exit 1
    }
    # git counts the lines of every file in one call and leaves out what it holds to be no text.
    $lineCounts = New-Object 'System.Collections.Generic.Dictionary[string,int]' ([StringComparer]::Ordinal)
    foreach ($counted in @(& git -C $root -c core.quotepath=off -c grep.lineNumber=false grep --no-color -c -I -e '^')) {
        $cut = $counted.LastIndexOf(':')
        $lineCounts[$counted.Substring(0, $cut)] = [int]$counted.Substring($cut + 1)
    }
    function Get-LineSum($files) { $sum = 0; foreach ($one in $files) { if ($lineCounts.ContainsKey($one.Path)) { $sum += $lineCounts[$one.Path] } }; $sum }
    Get-UnreadText
    "$(if ($wanted) { "Of ${wanted}" } else { 'In all' }): $(Get-Number $chosen.Count 'file'), $(Get-Number (Get-LineSum $chosen) 'line')."
    foreach ($entry in $entries) {
        $mine = @($chosen | Where-Object { [object]::ReferenceEquals($_.Entry, $entry) })
        if ($mine.Count -eq 0) { continue }
        ''
        "$(Get-Number $mine.Count 'file'), $(Get-Number (Get-LineSum $mine) 'line'), kept by the line of $($entry.Paths[0]), part $($entry.Part). Why: $($entry.Line.why).$(if ($entry.Line.then) { " Then, $($entry.Line.then)." })"
        foreach ($file in $mine) {
            $size = if ($lineCounts.ContainsKey($file.Path)) { Get-Number $lineCounts[$file.Path] 'line' } else { 'no lines' }
            "  $($file.Path), $size$(if ($file.State -ne 'never read') { ", $($file.State)" })"
        }
    }
    exit 0
}

if ($Close) {
    if ($stepDone["$firstStep"]) { "Step $firstStep is marked done already; .\tools\files-of-6.ps1 -Check holds it."; exit 1 }
    $left = [int](($entries | Where-Object { $_.Fate -ceq 'going' -and $_.Step -eq "$firstStep" } | Measure-Object -Property Files -Sum).Sum)
    if ($unreadFiles.Count -gt 0) { $problems.Add((Get-UnreadText) + ' .\tools\files-of-6.ps1 -Unread names them.') }
    if ($left -gt 0) { $problems.Add("Still there and going in step ${firstStep}: $(Get-Number $left 'file').") }
    $commit = "$(& git -C $root rev-parse HEAD)"
    if ($LASTEXITCODE -ne 0) { $problems.Add('git names no commit that the change stands on.') }
    $listPath = Join-Path $root $listName
    $listText = [IO.File]::ReadAllText($listPath, [Text.Encoding]::UTF8)
    $mark = [regex]('("step":\s*' + $firstStep + '\s*,\s*"words":[^{}]*"done":\s*)false')
    if ($mark.Matches($listText).Count -ne 1) { $problems.Add("$listName does not say step $firstStep once as step, words and done.") }
    if ($problems.Count -gt 0) { "Step $firstStep is not done, $(Get-Number $problems.Count 'reason'):"; $problems; exit 1 }
    [IO.File]::WriteAllText($listPath, $mark.Replace($listText, "`${1}true, ""closedOn"": ""$commit"""), (New-Object System.Text.UTF8Encoding($false)))
    "Step $firstStep is marked done: $(Get-Number $kept.Count 'kept file'), each read in its present content. Commit this before any kept file changes."
    exit 0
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
    $sources = @($entries | Where-Object { @($_.Line.source) -contains $For })
    if ($sources.Count -eq 0) {
        "No line names $For as a reader. The readers: $(@(Sort-Ordinal @($entries | ForEach-Object { $_.Line.source } | Where-Object { $_ } | Select-Object -Unique)) -join ', ')."
        exit 1
    }
    "What $For reads as a source, in $($sources.Count) lines. Once a file is deleted: git show $($data.prototype):<path>"
    foreach ($entry in $sources) { ''; Get-EntryText $entry }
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
    "files-of-6: $($problems.Count) problem(s); correct $listName or $recordName, or delete what is still there."
    exit 1
}
if ($stepDone["$firstStep"]) { "Kept files: $($kept.Count), each read against the canon before step $firstStep was done." }
else { "$(Get-UnreadText) Step $firstStep is not done while one is unread." }
"files-of-6: every tracked file is claimed; $openLines open line(s)."
exit 0
