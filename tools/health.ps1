<#
.SYNOPSIS
  One line of numbers for every commit that is pushed, and what the lines show side by side: the health of the
  repository over time (tests, owed hearings, rules held by nothing, the largest file), so that drift shows itself.

.DESCRIPTION
  Every check says pass or fail at one moment; none shows a direction. This script writes one line of numbers for a
  commit into <parent>\axkit-management\health\health.jsonl (the private management repository beside this one, found as
  tools\item.ps1 finds the lists; nothing of it is ever written into this repository) and prints the last lines.

  The line is one JSON object, keys in a fixed order: commit (short sha), date (the commit's own date, so that a line
  is the same whenever it is written), tests and testClasses (the [Fact] and [Theory] attributes under tests, and the
  files that hold one), windowScripts (tests\scripts *.txt), nvdaScripts (tests\nvda-scripts), goals and goalsOverFour
  (docs\axKit\goal-counts.json, goals of more than four actions), owed (tools\owed.ps1 -Check counts them),
  itemsOpen, itemsHigh and asksOpen (the priorities and asks lists, through tools\items.ps1), rules, rulesHeldByOne and
  rulesHeldByNone (tools\rules.ps1 -Check: held by one check alone, held by care alone), securityRules and
  securityRulesNoTest (docs\axKit\security.json: all, and those whose heldBy is empty), sourceLines, largestFile and
  largestFileLines (*.cs under src), toolLines (*.ps1 under tools) and apps (docs\axKit\components.json). Five numbers
  show drift away from the shared code, each read from what a tool already computes: appsReplaced (the members of
  their window types that the apps replace, all apps together: the "replaces N members" of each app on the page of
  tools\components.ps1 -Shape), appWindowLines and sharedLines (the lines of the apps' window projects together, and of
  AxKit.Core and AxKit.Forms together: the page's "Projects" part), builtByHand (the entries of the member "built by
  hand" of docs\axKit\components.json: the places where an app still builds a control itself, to fall to none) and
  oneUseScripts (the .ps1 files directly in %TEMP%\axkit-work written since the newest tag v* was made: a script
  written for one use is a missing tool; 0 where the folder is not there; -Outputs names another folder) and
  pushSeconds (the seconds of the newest push check that passed, the line of kind push in times.jsonl of the notes
  folder, tools\time-log.ps1: left out until the push check writes one). A number
  whose source is missing or does not read is left out of the line, never 0 and never a guess, and one line on the
  error stream names it. The generated pages are not counted: asking tools\pages.ps1 builds a program.

  Without a switch: the last five lines side by side, the oldest first, one row a line: the number's name, the values
  of the lines separated by commas ("none" where a line lacks it), and after a semicolon the change from the first
  line shown to the last ("+12", "-3", nothing when the same). Plain text, no boxes.

  -Write computes HEAD's line and writes it; a line of the same commit is replaced in place, never doubled; the file
  and its folder are made when missing. It prints "Health: line of <sha> written." and never fails: any error is one
  line on the error stream and the exit code is 0 (a push is never held up). Where the management repository is not
  beside this one it says so in one line and ends with 0.

  -Summary prints one line for tools\session-start.ps1: what rose or fell between the line of the last release (the
  newest line whose commit a version tag v* points at; the oldest line when none) and the newest line: owed,
  rulesHeldByNone and securityRulesNoTest first, then every number that changed by more than a tenth. It ends with
  "ok", unless rulesHeldByNone or securityRulesNoTest rose: then it says so and the exit code is 1. Of the five
  numbers of drift, appsReplaced, builtByHand and oneUseScripts are said when they rose, at any size ("rose": worth a
  word, never a fault, the summary stays ok), and appWindowLines and sharedLines when they changed at all, either way,
  and called nothing of. A line of the file without these numbers still reads (the number is not compared).

  The swarm's own page (indicators, control charts, trends, early warnings) was taken out: the pilot's rounds are read
  as "By round" of tools\frictions.ps1 -Pilot.

  -Root, -Management and -Outputs name the repository, the management folder and the outputs folder (tests plant all
  three); by default the repository
  holding this script and the folder beside it. The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\health.ps1                 the last five lines side by side
  .\tools\health.ps1 -Last 10        the last ten
  .\tools\health.ps1 -Write          write HEAD's line (the push does this)
  .\tools\health.ps1 -Summary        the one line of the session start

.ROLE
  Group: measure
  For: coordinator, scripts
  Example: .\tools\health.ps1 -Last 10
#>
[CmdletBinding()]
param([switch]$Write, [switch]$Summary, [int]$Last = 5, [string]$Root = '', [string]$Management = '', [string]$Outputs = '')

$ErrorActionPreference = 'Stop'

function Write-ErrorLine([string]$Text) { [Console]::Error.WriteLine($Text) }

# The numbers a line may hold, in the line's order after commit and date.
$numberNames = @('tests', 'testClasses', 'windowScripts', 'nvdaScripts', 'goals', 'goalsOverFour', 'owed', 'itemsOpen',
    'itemsHigh', 'asksOpen', 'rules', 'rulesHeldByOne', 'rulesHeldByNone', 'securityRules', 'securityRulesNoTest',
    'sourceLines', 'largestFileLines', 'toolLines', 'apps', 'appsReplaced', 'appWindowLines', 'sharedLines', 'builtByHand',
    'oneUseScripts', 'pushSeconds')
# What shows drift away from the shared code: a rise is worth a word (the summary says so), though no fault.
$riseNames = @('appsReplaced', 'builtByHand', 'oneUseScripts')
# The lines of the apps' window projects and of the shared projects: neither way is a fault; the summary prints them.
$lineNames = @('appWindowLines', 'sharedLines')

# The files of one kind under a folder, without bin and obj; absolute paths.
function Get-SourceFiles([string]$Folder, [string]$Pattern) {
    if (-not (Test-Path -LiteralPath $Folder)) { throw "the folder $Folder is not there" }
    return @([IO.Directory]::EnumerateFiles($Folder, $Pattern, [IO.SearchOption]::AllDirectories) | Where-Object { $_ -notmatch '[\\/](bin|obj)[\\/]' })
}

# The one JSON text of a line: the values are numbers and plain text, written here (the spacing of ConvertTo-Json differs
# between the two PowerShells).
function ConvertTo-LineText($Values) {
    $parts = foreach ($name in $Values.Keys) {
        $value = $Values[$name]
        if ($value -is [string]) { '"' + $name + '":"' + ($value -replace '\\', '\\' -replace '"', '\"') + '"' } else { '"' + $name + '":' + [string]$value }
    }
    return '{' + ($parts -join ',') + '}'
}

function Read-Lines([string]$File) {
    if (-not (Test-Path -LiteralPath $File)) { return @() }
    $lines = @()
    foreach ($text in [IO.File]::ReadAllLines($File, [Text.Encoding]::UTF8)) {
        if (-not $text.Trim()) { continue }
        try { $lines += ,($text | ConvertFrom-Json) } catch { }
    }
    return $lines
}

function Get-Number($Line, [string]$Name) {
    $property = $Line.PSObject.Properties[$Name]
    if ($null -eq $property) { return $null }
    $number = [long]0
    if (-not [long]::TryParse("$($property.Value)", [ref]$number)) { return $null }
    return $number
}

# ---- where things are ----

$repository = if ($Root) { [IO.Path]::GetFullPath($Root) } else { Split-Path -Parent $PSScriptRoot }

if (-not $Management) {
    . (Join-Path $PSScriptRoot 'siblings.ps1')
    $Management = Get-BesideFolder 'axkit-management'
}
$Management = [IO.Path]::GetFullPath($Management)
if (-not $Outputs) {
    . (Join-Path $PSScriptRoot 'siblings.ps1')
    . (Join-Path $PSScriptRoot 'work-folders.ps1')
    $Outputs = Get-OutputsFolder
}
$Outputs = [IO.Path]::GetFullPath($Outputs)
$file = Join-Path $Management 'health\health.jsonl'

if (-not (Test-Path -LiteralPath $Management)) {
    if ($Summary) { Write-Host 'health: the lists are not beside this repository: passed over.'; exit 0 }
    Write-Host 'Health: the management repository is not beside this one: nothing written.'
    exit 0
}

# ---- -Write: HEAD's line ----

if ($Write) {
    try {
        . (Join-Path $PSScriptRoot 'items.ps1')
        $sha = "$(& git -C $repository rev-parse --short=8 HEAD 2>$null)".Trim()
        $date = "$(& git -C $repository log -1 --format=%cI HEAD 2>$null)".Trim()
        if (-not $sha -or -not $date) { throw 'git gave no commit for HEAD' }

        $values = [ordered]@{ commit = $sha; date = $date }
        $left = New-Object System.Collections.Generic.List[string]
        function Add-Number([string]$Name, [scriptblock]$Source) {
            try {
                $found = & $Source
                if ($null -eq $found) { throw 'no number' }
                $values[$Name] = [long]$found
            } catch {
                $left.Add($Name)
            }
        }
        # The count a script of tools prints in its -Check line, "... N word ...": the script runs here, in this
        # process, and its Write-Host lines are read back; it is run from the repository named by -Root.
        function Get-CheckLine([string]$Script) {
            $path = Join-Path $repository "tools\$Script"
            if (-not (Test-Path -LiteralPath $path)) { throw "tools\$Script is missing" }
            return (@(& $path -Check 6>&1 | ForEach-Object { "$_" }) -join ' ')
        }

        $tests = Join-Path $repository 'tests'
        $testFiles = $null
        try {
            $testFiles = @(Get-SourceFiles $tests '*.cs' | ForEach-Object { [PSCustomObject]@{ Count = [regex]::Matches([IO.File]::ReadAllText($_), '(?m)^\s*\[(Fact|Theory)\b').Count } })
        } catch { $left.Add('tests'); $left.Add('testClasses') }
        if ($null -ne $testFiles) {
            $values['tests'] = [long](($testFiles | Measure-Object -Property Count -Sum).Sum)
            $values['testClasses'] = [long]@($testFiles | Where-Object { $_.Count -gt 0 }).Count
        }
        Add-Number 'windowScripts' { @(Get-SourceFiles (Join-Path $tests 'scripts') '*.txt').Count }
        Add-Number 'nvdaScripts' { @(Get-SourceFiles (Join-Path $tests 'nvda-scripts') '*.txt').Count }

        $goalFile = Join-Path $repository 'docs\axKit\goal-counts.json'
        Add-Number 'goals' { [regex]::Matches([IO.File]::ReadAllText($goalFile), '"goal"\s*:').Count }
        Add-Number 'goalsOverFour' { @([regex]::Matches([IO.File]::ReadAllText($goalFile), '"actions"\s*:\s*(\d+)') | Where-Object { [int]$_.Groups[1].Value -gt 4 }).Count }

        Add-Number 'owed' { if ((Get-CheckLine 'owed.ps1') -match '(\d+) owed') { [long]$Matches[1] } }

        $priorities = Join-Path $Management 'priorities'
        $open = $null
        try {
            if (-not (Test-Path -LiteralPath $priorities)) { throw 'no priorities list' }
            $open = @(Get-ListItems $priorities | Where-Object { -not (Get-ItemValue $_.Document 'Done') })
        } catch { }
        if ($null -ne $open) {
            $values['itemsOpen'] = [long]$open.Count
            $values['itemsHigh'] = [long]@($open | Where-Object { "$(Get-ItemValue $_.Document 'Priority')" -eq 'High' }).Count
            $values['asksOpen'] = [long]@(Get-OpenAsks $priorities).Count
        } else { $left.Add('itemsOpen'); $left.Add('itemsHigh'); $left.Add('asksOpen') }

        $ruleLine = ''
        try { $ruleLine = Get-CheckLine 'rules.ps1' } catch { }
        if ($ruleLine -match '(\d+) rules, .*?; (\d+) held by one check alone, (\d+) by care alone') {
            $values['rules'] = [long]$Matches[1]; $values['rulesHeldByOne'] = [long]$Matches[2]; $values['rulesHeldByNone'] = [long]$Matches[3]
        } else { $left.Add('rules'); $left.Add('rulesHeldByOne'); $left.Add('rulesHeldByNone') }

        $security = $null
        try { $security = @([IO.File]::ReadAllText((Join-Path $repository 'docs\axKit\security.json')) | ConvertFrom-Json).rules } catch { }
        if ($security.Count -gt 0) {
            $values['securityRules'] = [long]$security.Count
            $values['securityRulesNoTest'] = [long]@($security | Where-Object { @($_.heldBy).Count -eq 0 }).Count
        } else { $left.Add('securityRules'); $left.Add('securityRulesNoTest') }

        $sources = $null
        try {
            $sources = @(Get-SourceFiles (Join-Path $repository 'src') '*.cs' | ForEach-Object { [PSCustomObject]@{ Path = $_; Lines = [IO.File]::ReadAllLines($_).Length } })
        } catch { $left.Add('sourceLines'); $left.Add('largestFile'); $left.Add('largestFileLines') }
        if ($sources.Count -gt 0) {
            $values['sourceLines'] = [long](($sources | Measure-Object -Property Lines -Sum).Sum)
            $biggest = ($sources | Measure-Object -Property Lines -Maximum | ForEach-Object { $top = $_.Maximum; $sources | Where-Object { $_.Lines -eq $top } | Select-Object -First 1 })
            $values['largestFile'] = $biggest.Path.Substring($repository.TrimEnd('\').Length + 1) -replace '\\', '/'
            $values['largestFileLines'] = [long]$biggest.Lines
        }
        Add-Number 'toolLines' { [long](@(Get-SourceFiles (Join-Path $repository 'tools') '*.ps1' | ForEach-Object { [IO.File]::ReadAllLines($_).Length }) | Measure-Object -Sum).Sum }
        $components = $null
        try { $components = [IO.File]::ReadAllText((Join-Path $repository 'docs\axKit\components.json')) | ConvertFrom-Json } catch { }
        Add-Number 'apps' { if ($null -eq $components) { throw 'components.json does not read' }; $count = @($components.apps).Count; if ($count -gt 0) { $count } }

        # The shape of the code, as tools\components.ps1 -Shape prints it (the one place that computes it): the members
        # the apps replace, and the lines of the projects. The page's lines are read back, never counted a second way.
        $shape = @()
        try {
            $shapePath = Join-Path $repository 'tools\components.ps1'
            if (-not (Test-Path -LiteralPath $shapePath)) { throw 'tools\components.ps1 is missing' }
            $shape = @(& $shapePath -Shape | ForEach-Object { "$_" })
        } catch { }
        Add-Number 'appsReplaced' {
            $found = @()
            foreach ($row in $shape) { if ($row -match '^- \S+: .*; replaces (\d+) members\.$') { $found += [long]$Matches[1] } }
            if ($found.Count -eq 0) { throw 'no apps in the page' }
            [long](($found | Measure-Object -Sum).Sum)
        }
        $projectLines = @{}
        foreach ($row in $shape) { if ($row -match '^- (Ax\w+(?:\.\w+)?): \d+ files, (\d+) lines$') { $projectLines[$Matches[1]] = [long]$Matches[2] } }
        Add-Number 'appWindowLines' {
            if ($null -eq $components -or $projectLines.Count -eq 0) { throw 'no projects in the page' }
            $sum = [long]0
            foreach ($app in @($components.apps)) {
                $name = 'Ax' + "$($app.app)".Substring(2)
                if ($projectLines.ContainsKey($name)) { $sum += $projectLines[$name] }
            }
            $sum
        }
        Add-Number 'sharedLines' {
            if ($projectLines.Count -eq 0) { throw 'no projects in the page' }
            [long]([long]$projectLines['AxKit.Core'] + [long]$projectLines['AxKit.Forms'])
        }
        # The places where an app still builds a control itself: the member "built by hand" of components.json.
        Add-Number 'builtByHand' { if ($null -eq $components -or $null -eq $components.PSObject.Properties['built by hand']) { throw 'no list' }; @($components.'built by hand').Count }
        # The scripts written for one occasion: the .ps1 files directly in the outputs folder written since the newest
        # version tag was made. No folder is none.
        Add-Number 'oneUseScripts' {
            if (-not (Test-Path -LiteralPath $Outputs)) { return 0 }
            $since = [datetime]::MinValue
            $tagMade = "$(& git -C $repository for-each-ref --sort=-creatordate --count=1 '--format=%(creatordate:iso-strict)' 'refs/tags/v*' 2>$null)".Trim()
            if ($tagMade) { $since = [datetimeoffset]::Parse($tagMade, [Globalization.CultureInfo]::InvariantCulture).LocalDateTime }
            @(Get-ChildItem -LiteralPath $Outputs -Filter '*.ps1' -File | Where-Object { $_.LastWriteTime -ge $since }).Count
        }

        # The seconds of the newest push check that passed, from the log of times (tools\time-log.ps1) that the push
        # check writes at its end: the sync runs after it, so the line is there. No log or no push line is left out.
        Add-Number 'pushSeconds' {
            $times = Join-Path $Management '.process\times.jsonl'
            if (-not (Test-Path -LiteralPath $times)) { throw 'no log of times' }
            $found = $null
            foreach ($text in [IO.File]::ReadAllLines($times, [Text.Encoding]::UTF8)) {
                try { $one = $text | ConvertFrom-Json } catch { continue }
                if ("$($one.kind)" -eq 'push' -and $one.passed -eq $true) { $found = $one.seconds }
            }
            $found
        }

        if ($left.Count -gt 0) { Write-ErrorLine "Health: left out of the line, source missing or unreadable: $($left -join ', ')." }

        $text = ConvertTo-LineText $values
        $kept = New-Object System.Collections.Generic.List[string]
        $replaced = $false
        if (Test-Path -LiteralPath $file) {
            foreach ($existing in [IO.File]::ReadAllLines($file, [Text.Encoding]::UTF8)) {
                if (-not $existing.Trim()) { continue }
                if ($existing.StartsWith('{"commit":"' + $sha + '"')) {
                    if (-not $replaced) { $kept.Add($text); $replaced = $true }
                } else { $kept.Add($existing) }
            }
        }
        if (-not $replaced) { $kept.Add($text) }
        [IO.Directory]::CreateDirectory((Split-Path -Parent $file)) | Out-Null
        [IO.File]::WriteAllText($file, (($kept -join "`n") + "`n"), (New-Object System.Text.UTF8Encoding $false))
        Write-Host "Health: line of $sha written."
    } catch {
        Write-ErrorLine "Health: no line written: $($_.Exception.Message)"
    }
    exit 0
}

# ---- the lines, for the table and the summary ----

$lines = @(Read-Lines $file)

if ($Summary) {
    if ($lines.Count -eq 0) { Write-Host 'health: no line yet: ok'; exit 0 }
    $newest = $lines[-1]
    $base = $lines[0]
    $named = 'the oldest line'
    # The commits the version tags point at, in one call of git (a call for each tag took seconds at every session's start).
    $tagged = @(& git -C $repository log --no-walk '--tags=v*' --format=%h --abbrev=8 2>$null | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
    for ($index = $lines.Count - 1; $index -ge 0; $index--) {
        if ($tagged -contains "$($lines[$index].commit)") { $base = $lines[$index]; $named = "release line $($base.commit)"; break }
    }
    $first = @('owed', 'rulesHeldByNone', 'securityRulesNoTest')
    $said = @()
    $risen = @()
    foreach ($name in (@($first) + @($numberNames | Where-Object { $first -notcontains $_ }))) {
        $before = Get-Number $base $name
        $after = Get-Number $newest $name
        if ($null -eq $before -or $null -eq $after) { continue }
        $change = $after - $before
        $big = ($change -ne 0) -and (($before -eq 0) -or ([Math]::Abs($change) * 10 -gt [Math]::Abs($before)))
        # Drift away from the shared code: any rise is worth a word, a fall is not said; the lines of the two kinds of
        # project are said when they changed at all, neither way a fault.
        if ($riseNames -contains $name) { $big = $change -gt 0 }
        if ($lineNames -contains $name) { $big = $change -ne 0 }
        if ($first -notcontains $name -and -not $big) { continue }
        $said += if ($change -eq 0) { "$name $after, unchanged" } elseif ($riseNames -contains $name) { "$name $after ($("{0:+#;-#}" -f $change), rose)" } else { "$name $after ($("{0:+#;-#}" -f $change))" }
        if ($change -gt 0 -and ($name -eq 'rulesHeldByNone' -or $name -eq 'securityRulesNoTest')) { $risen += $name }
    }
    $body = "since ${named}: $($said -join '; ')"
    if ($risen.Count -gt 0) {
        Write-Host "health: ${body}: $($risen -join ' and ') rose: run tools\health.ps1 to see it"
        exit 1
    }
    Write-Host "health: ${body}: ok"
    exit 0
}

# ---- the table ----

if ($lines.Count -eq 0) { Write-Host 'Health: no line yet; tools\health.ps1 -Write makes the first.'; exit 0 }
$shown = @($lines | Select-Object -Last ([Math]::Max(1, $Last)))
Write-Host "Health: the last $($shown.Count) line(s), the oldest first. Each row: the name, the values, and the change from the first to the last."
Write-Host "commit: $((@($shown | ForEach-Object { $_.commit })) -join ', ')"
Write-Host "date: $((@($shown | ForEach-Object { "$($_.date)".Substring(0, [Math]::Min(10, "$($_.date)".Length)) })) -join ', ')"
foreach ($name in ($numberNames + 'largestFile')) {
    $cells = @($shown | ForEach-Object { $property = $_.PSObject.Properties[$name]; if ($null -eq $property) { 'none' } else { "$($property.Value)" } })
    if (@($cells | Where-Object { $_ -ne 'none' }).Count -eq 0) { continue }
    $change = ''
    $before = Get-Number $shown[0] $name
    $after = Get-Number $shown[-1] $name
    if ($name -ne 'largestFile' -and $null -ne $before -and $null -ne $after -and $after -ne $before) { $change = '; ' + ('{0:+#;-#}' -f ($after - $before)) }
    Write-Host "${name}: $($cells -join ', ')$change"
}
exit 0
