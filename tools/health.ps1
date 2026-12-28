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

  -Swarm prints the swarm's health by indicators, apart from the lines above, from docs\axKit\health.json: "# The
  swarm's health" and one line an indicator, "- <id>: last <value> (round <n>); center <c>; limits <lcl> to <ucl>;
  rolling <mean of the last window rounds>; trend <rising|falling|none> (Z <z>); alarms: <none or the rules' words>",
  then "Alarms: <n>". The measures are those of tools\pilot-records.ps1 Get-RoundMeasures (what frictions.ps1 -Pilot
  prints as "By round") and of the records the table names. The charts, by the indicator's chart: p (center the sum
  of counts over the sum of units; limits center plus or minus sigma times the root of center times one minus center
  over the round's units, clipped to 0 and 1), u (the same with the root of center over the units, the lower clipped
  at 0), c (center the mean count; limits plus or minus sigma times the root of center, the lower clipped at 0) and
  individuals (center the mean; limits plus or minus sigma times the mean moving range over 1.128). The trend is
  Mann-Kendall: S the sum over i before j of the sign of x_j minus x_i, its variance n(n-1)(2n+5)/18 with NO
  correction for ties, Z (S-1) over the root of the variance for S above 0, (S+1) for S below 0, 0 for 0; a trend when
  the size of Z reaches trendZ, "too few rounds" below minimumRounds. The alarms are on the side good names as bad
  only: the last point beyond a limit; two of the last three beyond two thirds of the way from center to a limit;
  the last seven on one side of center; the last six each worse than the one before. They advise and never block:
  the exit code is 0 whatever they say, 1 when a source cannot be read, 2 on a usage error. Each line says the center
  "as the fixed point" and the limits "as the basin". After the indicators, "## Methods" prints each method of the
  table's "methods" (what it watches, what a value means) and its line an indicator, computed by the functions of
  tools\pilot-records.ps1: cusum (two-sided, z the distance from the center over the chart's sigma, C+ = max(0, C+ + z - k),
  C- = max(0, C- - z - k); an alarm when the bad side passes h, with the change point), kalman (a scalar local level,
  r the mean sigma squared, q r times ratio; the estimate and its band 1.96 root P), return (the return time after a
  point beyond 2 sigma on the bad side, to a point within 1 sigma; tau from the slope of ln of the distance; "slowing"
  when the last two return times rise), ews (over ewsWindow points the variance and lag-1 autocorrelation and the Kendall
  tau of each; a warning when both reach ewsTau with ewsWindow + 3 points) and queue (rho opened over settled a round, "none
  settled" when none; stable below stableBelow; the rolling mean). backlog-open is an absolute level: the backlog entries
  at or before the round's End less the settled ones (each n once). A cusum alarm, a warning and "slowing" join the
  alarms as the rules do. -Alarms alone prints one
  line for the session start: "Health: no alarm" or "Health: <n> alarm(s): <id> <rule>; ...". -From <folder> reads
  the places a folder of the shape of tests\fixtures\health holds (units, hand-back, reports with the coordinator's
  coordinator-1226.frictions.jsonl, reflection, usage-dev-mcp.jsonl and pushes.jsonl), as frictions.ps1 -From does;
  -Table names another health.json. Numbers are written to two decimals, "0.##".

  -Root, -Management and -Outputs name the repository, the management folder and the outputs folder (tests plant all
  three); by default the repository
  holding this script and the folder beside it. The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\health.ps1                 the last five lines side by side
  .\tools\health.ps1 -Last 10        the last ten
  .\tools\health.ps1 -Write          write HEAD's line (the push does this)
  .\tools\health.ps1 -Summary        the one line of the session start
  .\tools\health.ps1 -Swarm          the swarm's health by indicators
  .\tools\health.ps1 -Alarms         the one line of alarms

.ROLE
  Group: measure
  For: coordinator, scripts
  Example: .\tools\health.ps1 -Last 10
#>
[CmdletBinding()]
param([switch]$Write, [switch]$Summary, [int]$Last = 5, [string]$Root = '', [string]$Management = '', [string]$Outputs = '',
    [switch]$Swarm, [switch]$Alarms, [string]$From = '', [string]$Table = '')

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

# ---- the swarm's health: control charts, trends and early warnings by round (-Swarm) ----

function Get-Sign([double]$Number) { if ($Number -gt 0) { return 1 } elseif ($Number -lt 0) { return -1 } else { return 0 } }

# Mann-Kendall: S the sum over i before j of the sign of x_j minus x_i; the variance n(n-1)(2n+5)/18, with no correction
# for ties; Z is (S-1) over the root of the variance for S above 0, (S+1) for S below 0, 0 for 0.
function Get-MannKendall($Values) {
    $list = @($Values | ForEach-Object { [double]$_ })
    $count = $list.Count
    $sum = 0
    for ($before = 0; $before -lt $count - 1; $before++) {
        for ($after = $before + 1; $after -lt $count; $after++) { $sum += Get-Sign ($list[$after] - $list[$before]) }
    }
    $variance = $count * ($count - 1) * (2 * $count + 5) / 18.0
    $z = 0.0
    if ($variance -gt 0 -and $sum -gt 0) { $z = ($sum - 1) / [Math]::Sqrt($variance) }
    elseif ($variance -gt 0 -and $sum -lt 0) { $z = ($sum + 1) / [Math]::Sqrt($variance) }
    return [pscustomobject]@{ S = $sum; Z = $z }
}

# The chart of points {Round, Value, Hits, N}: Center and, a limit for each point, Lcl and Ucl.
function Get-Chart([string]$Kind, $Points, [double]$Sigma) {
    $list = @($Points)
    $center = 0.0
    $low = New-Object System.Collections.Generic.List[double]
    $high = New-Object System.Collections.Generic.List[double]
    $spreads = New-Object System.Collections.Generic.List[double]
    if ($Kind -eq 'p' -or $Kind -eq 'u') {
        $hits = 0.0; $units = 0.0
        foreach ($point in $list) { $hits += [double]$point.Hits; $units += [double]$point.N }
        if ($units -gt 0) { $center = $hits / $units }
        foreach ($point in $list) {
            $spread = 0.0
            if ($point.N -gt 0) {
                if ($Kind -eq 'p') { $spread = [Math]::Sqrt($center * (1 - $center) / $point.N) } else { $spread = [Math]::Sqrt($center / $point.N) }
            }
            $lower = [Math]::Max(0.0, $center - $Sigma * $spread)
            $upper = $center + $Sigma * $spread
            if ($Kind -eq 'p') { $upper = [Math]::Min(1.0, $upper) }
            $low.Add($lower); $high.Add($upper); $spreads.Add($spread)
        }
    } elseif ($Kind -eq 'c') {
        $center = (@($list | ForEach-Object { [double]$_.Value }) | Measure-Object -Average).Average
        foreach ($point in $list) {
            $spread = [Math]::Sqrt($center)
            $low.Add([Math]::Max(0.0, $center - $Sigma * $spread)); $high.Add($center + $Sigma * $spread); $spreads.Add($spread)
        }
    } else {
        $values = @($list | ForEach-Object { [double]$_.Value })
        $center = ($values | Measure-Object -Average).Average
        $moving = @()
        for ($at = 1; $at -lt $values.Count; $at++) { $moving += [Math]::Abs($values[$at] - $values[$at - 1]) }
        $meanRange = 0.0
        if ($moving.Count -gt 0) { $meanRange = ($moving | Measure-Object -Average).Average }
        foreach ($point in $list) { $low.Add($center - $Sigma * $meanRange / 1.128); $high.Add($center + $Sigma * $meanRange / 1.128); $spreads.Add($meanRange / 1.128) }
    }
    # Spread: the chart's sigma at each point, before any clipping of the limits.
    return [pscustomobject]@{ Center = [double]$center; Lcl = $low.ToArray(); Ucl = $high.ToArray(); Spread = $spreads.ToArray() }
}

# The early warnings, each a Western Electric rule, only on the side that good names as bad. Returns the words of each rule that fires.
function Get-RuleAlarms($Points, $Chart, [string]$Good) {
    $found = @()
    $list = @($Points)
    $count = $list.Count
    if ($count -eq 0) { return $found }
    $side = if ($Good -eq 'up') { -1 } else { 1 }
    $worse = @(); $room = @()
    for ($at = 0; $at -lt $count; $at++) {
        $worse += $side * ([double]$list[$at].Value - $Chart.Center)
        if ($side -gt 0) { $room += $Chart.Ucl[$at] - $Chart.Center } else { $room += $Chart.Center - $Chart.Lcl[$at] }
    }
    $tiny = 1e-9
    if ($worse[$count - 1] - $room[$count - 1] -gt $tiny) { $found += 'the last point is beyond a limit' }
    if ($count -ge 3) {
        $near = @(($count - 3)..($count - 1) | Where-Object { $worse[$_] - 2.0 / 3.0 * $room[$_] -gt $tiny }).Count
        if ($near -ge 2) { $found += 'two of the last three are beyond two thirds of the way to a limit' }
    }
    if ($count -ge 7 -and @(($count - 7)..($count - 1) | Where-Object { $worse[$_] -gt $tiny }).Count -eq 7) { $found += 'the last seven are on the bad side of the center' }
    if ($count -ge 6) {
        $steps = @(($count - 5)..($count - 1) | Where-Object { $side * ([double]$list[$_].Value - [double]$list[$_ - 1].Value) -gt $tiny }).Count
        if ($steps -eq 5) { $found += 'the last six are each worse than the one before' }
    }
    return $found
}

function Get-Median([double[]]$Values) {
    $sorted = @($Values | Sort-Object)
    if ($sorted.Count -eq 0) { return $null }
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2 -eq 1) { return [double]$sorted[$middle] }
    return ([double]$sorted[$middle - 1] + [double]$sorted[$middle]) / 2.0
}

# Whether a moment lies in a round's window, from its Start up to its End (no End: still open).
function Test-InWindow($Moment, $Measure) {
    if ($null -eq $Moment -or $null -eq $Measure.Start) { return $false }
    return ($Moment -ge $Measure.Start -and ($null -eq $Measure.End -or $Moment -lt $Measure.End))
}

# The points of one indicator, one a round that has a value, the lowest round first.
function Get-IndicatorPoints([string]$Id, $Measures, $Usage, $Pushes, $Coordinator) {
    $points = @()
    foreach ($measure in @($Measures)) {
        $value = $null; $hits = 0; $units = 0
        switch ($Id) {
            'first-try' { $hits = $measure.FirstTry; $units = $measure.Units; $value = $hits / [double]$units }
            'flags-per-unit' { $hits = $measure.Flags; $units = $measure.Units; $value = $hits / [double]$units }
            'refused-tries-per-unit' { $hits = $measure.RefusedTries; $units = $measure.Units; $value = $hits / [double]$units }
            'reader-highs' { $value = [double]$measure.High }
            'backlog-open' {
                # An absolute level: the entries opened at or before the round's End (no End: all) less the settled ones, each n once.
                $opened = @($script:backlogMoments | Where-Object { $null -eq $measure.End -or $_ -le $measure.End }).Count
                $done = @{}
                foreach ($entry in @($script:settledEntries)) {
                    $moment = ConvertTo-Moment ([string](Get-Value $entry 'time'))
                    if ($null -eq $moment -or ($null -ne $measure.End -and $moment -gt $measure.End)) { continue }
                    $done[[string](Get-Value $entry 'n')] = $true
                }
                $value = [double][Math]::Max(0, $opened - $done.Count)
            }
            'red-builds' {
                $mine = @($Pushes | Where-Object { Test-InWindow (ConvertTo-Moment ([string](Get-Value $_ 'time'))) $measure })
                $red = @($mine | Where-Object { (Get-Text (Get-Value $_ 'conclusion')) -ne 'success' -or [double](Get-Count $_ 'attempt') -gt 1 })
                if ($mine.Count -gt 0) { $hits = $red.Count; $units = $mine.Count; $value = $hits / [double]$units }
            }
            'hand-back-minutes' {
                $minutes = @($Usage | Where-Object { (Get-Value $_ 'server') -eq 'dev' -and (Get-Value $_ 'tool') -eq 'hand_back' -and $measure.Names -contains (Get-Value $_ 'unit') -and $null -ne (Get-Value $_ 'ms') } | ForEach-Object { [double](Get-Value $_ 'ms') / 60000.0 })
                if ($minutes.Count -gt 0) { $value = Get-Median $minutes }
            }
            'coordinator-faults' {
                if ($null -ne $measure.Start) { $value = [double]@($Coordinator | Where-Object { Test-InWindow (ConvertTo-Moment ([string](Get-Value $_ 'time'))) $measure }).Count }
            }
        }
        if ($null -eq $value) { continue }
        $points += [pscustomobject]@{ Round = $measure.Round; Value = [double]$value; Hits = $hits; N = $units }
    }
    return $points
}

function Invoke-Swarm {
    $tablePath = if ($Table) { $Table } else { Join-Path $repository 'docs\axKit\health.json' }
    $data = Read-JsonFile $tablePath
    if ($null -eq $data) { Write-Host "Health: cannot read the table $tablePath."; exit 1 }
    $outs = if ($Outputs) { $Outputs } else { Get-OutputsFolder }
    $places = @{}
    if ($From) {
        $places['units'] = Join-Path $From 'units'; $places['hand-back'] = Join-Path $From 'hand-back'
        $places['reports'] = Join-Path $From 'reports'; $places['usage-log'] = Join-Path $From 'usage-dev-mcp.jsonl'
        $places['readings'] = Join-Path $From 'reflection\readings.jsonl'; $places['backlog'] = Join-Path $From 'reflection\backlog.jsonl'
        $places['settled'] = Join-Path $From 'reflection\backlog-settled.jsonl'; $places['pushes'] = Join-Path $From 'pushes.jsonl'
    } else {
        $reflection = Join-Path (Get-BesideFolder 'axkit-management') 'reflection'
        $places['units'] = Join-Path $outs 'units'; $places['hand-back'] = Get-HandBackFolder
        $places['reports'] = Join-Path $outs 'reports'; $places['usage-log'] = Join-Path $outs 'usage-dev-mcp.jsonl'
        $places['readings'] = Join-Path $reflection 'readings.jsonl'; $places['backlog'] = Join-Path $reflection 'backlog.jsonl'
        $places['settled'] = Join-Path $reflection 'backlog-settled.jsonl'; $places['pushes'] = Join-Path $outs 'pushes.jsonl'
    }
    $places['coordinator-faults'] = Join-Path $places['reports'] 'coordinator-1226.frictions.jsonl'

    $indicators = @(@(Get-Value $data 'indicators') | Where-Object { $null -ne $_ })
    $sigma = [double](Get-Value $data 'sigma'); $window = [int](Get-Value $data 'window')
    $trendZ = [double](Get-Value $data 'trendZ'); $minimum = [int](Get-Value $data 'minimumRounds')
    if ($indicators.Count -eq 0 -or $sigma -le 0 -or $window -le 0 -or $trendZ -le 0 -or $minimum -le 0) { Write-Host "Health: the table $tablePath holds no indicators or no numbers."; exit 1 }

    # The sources each indicator reads must be there; a source that is not is named and the exit code is 1.
    $needed = @{ 'rounds' = @('hand-back', 'usage-log'); 'pushes' = @('pushes'); 'usage-log' = @('usage-log'); 'coordinator-faults' = @('coordinator-faults') }
    $missing = @()
    foreach ($source in @($indicators | ForEach-Object { Get-Text (Get-Value $_ 'source') } | Select-Object -Unique)) {
        foreach ($place in @($needed[$source] | Where-Object { $_ })) {
            $kind = if ($place -eq 'hand-back') { 'Container' } else { 'Leaf' }
            if (-not (Test-Path -LiteralPath $places[$place] -PathType $kind) -and $missing -notcontains $places[$place]) { $missing += $places[$place] }
        }
    }
    if ($missing.Count -gt 0) { foreach ($one in $missing) { Write-Host "Health: cannot read the source $one."  }; exit 1 }

    $usage = @(Read-JsonLines $places['usage-log'])
    $records = @()
    foreach ($one in @(Get-ChildItem -LiteralPath $places['hand-back'] -Filter '*.json' -File)) { $records += , (Read-JsonFile $one.FullName) }
    $records = @($records | Where-Object { $_ -is [Collections.IDictionary] })
    $units = @(Sort-Ordinal (@(@($usage | Where-Object { (Get-Value $_ 'server') -eq 'dev' } | ForEach-Object { [string](Get-Value $_ 'unit') }) + @($records | ForEach-Object { [string](Get-Value $_ 'unit') })) | Where-Object { $_ } | Select-Object -Unique))
    $measures = @(Get-RoundMeasures $units $usage $records $places)
    $pushes = @(Read-JsonLines $places['pushes'])
    $coordinator = @(Read-JsonLines $places['coordinator-faults'])
    $script:backlogMoments = @(Read-JsonLines $places['backlog'] | ForEach-Object { ConvertTo-Moment ([string](Get-Value $_ 'time')) } | Where-Object { $null -ne $_ })
    $script:settledEntries = @(Read-JsonLines $places['settled'])

    $lines = New-Object System.Collections.Generic.List[string]
    $alarmWords = New-Object System.Collections.Generic.List[string]
    $charted = @()
    foreach ($indicator in $indicators) {
        $id = Get-Text (Get-Value $indicator 'id')
        $points = @(Get-IndicatorPoints $id $measures $usage $pushes $coordinator)
        if ($points.Count -eq 0) { $lines.Add("- ${id}: no round has a value yet; trend none (too few rounds); alarms: none"); continue }
        $chart = Get-Chart (Get-Text (Get-Value $indicator 'chart')) $points $sigma
        $charted += [pscustomobject]@{ Id = $id; Points = $points; Chart = $chart; Good = (Get-Text (Get-Value $indicator 'good')) }
        $last = $points[$points.Count - 1]
        $recent = @($points | Select-Object -Last $window | ForEach-Object { $_.Value })
        $rolling = ($recent | Measure-Object -Average).Average
        $trend = 'trend none (too few rounds)'
        if ($points.Count -ge $minimum) {
            $kendall = Get-MannKendall @($points | ForEach-Object { $_.Value })
            $word = if ([Math]::Abs($kendall.Z) -ge $trendZ) { if ($kendall.Z -gt 0) { 'rising' } else { 'falling' } } else { 'none' }
            $trend = "trend $word (Z $(Format-Number $kendall.Z))"
        }
        $fired = @(Get-RuleAlarms $points $chart (Get-Text (Get-Value $indicator 'good')))
        foreach ($rule in $fired) { $alarmWords.Add("$id $rule") }
        $said = if ($fired.Count -eq 0) { 'none' } else { $fired -join ', ' }
        $lines.Add("- ${id}: last $(Format-Number $last.Value) (round $($last.Round)); center $(Format-Number $chart.Center) as the fixed point; limits $(Format-Number $chart.Lcl[$points.Count - 1]) to $(Format-Number $chart.Ucl[$points.Count - 1]) as the basin; rolling $(Format-Number $rolling); $trend; alarms: $said")
    }

    # ---- the methods, after the indicators: each says what it watches and what a value means, then one line an indicator ----
    $methodLines = New-Object System.Collections.Generic.List[string]
    foreach ($method in @(@(Get-Value $data 'methods') | Where-Object { $null -ne $_ })) {
        $methodId = Get-Text (Get-Value $method 'id')
        $parameters = Get-Value $method 'parameters'
        function Get-Parameter([string]$Name, [double]$Default) {
            $found = Get-Value $parameters $Name
            if ($null -eq $found) { return $Default }
            return [double]$found
        }
        $methodLines.Add("### $methodId")
        $methodLines.Add("Watches: $(Get-Text (Get-Value $method 'watches'))")
        $methodLines.Add("Reading: $(Get-Text (Get-Value $method 'reading'))")
        if ($methodId -eq 'queue') {
            $stableBelow = Get-Parameter 'stableBelow' 1
            $rhos = @()
            $said = @()
            foreach ($measure in $measures) {
                if ($measure.Settled -gt 0) { $rho = $measure.Opened / [double]$measure.Settled; $rhos += $rho; $said += "round $($measure.Round) $(Format-Number $rho)" }
                else { $rhos += $null; $said += "round $($measure.Round) none settled" }
            }
            if ($measures.Count -eq 0) { $methodLines.Add('  no round yet'); continue }
            $methodLines.Add("  rho by round: $($said -join ', ')")
            $lastRho = $rhos[$rhos.Count - 1]
            $recentRho = @($rhos | Select-Object -Last $window | Where-Object { $null -ne $_ })
            $lastSaid = if ($null -eq $lastRho) { 'none settled' } else { "$(Format-Number $lastRho) ($(if ($lastRho -lt $stableBelow) { 'stable' } else { 'not stable' }))" }
            $rollingSaid = if ($recentRho.Count -eq 0) { 'none' } else { Format-Number (($recentRho | Measure-Object -Average).Average) }
            $backlog = @($charted | Where-Object { $_.Id -eq 'backlog-open' })
            $openSaid = if ($backlog.Count -gt 0) { "; open at the last round's end $(Format-Number $backlog[0].Points[-1].Value)" } else { '' }
            $methodLines.Add("  last rho $lastSaid; rolling $rollingSaid over the last $window rounds$openSaid")
            continue
        }
        foreach ($one in $charted) {
            $values = @($one.Points | ForEach-Object { $_.Value })
            $rounds = @($one.Points | ForEach-Object { $_.Round })
            $spreads = @($one.Chart.Spread)
            $center = $one.Chart.Center
            $badSide = if ($one.Good -eq 'up') { -1 } else { 1 }
            switch ($methodId) {
                'cusum' {
                    $z = @(for ($at = 0; $at -lt $values.Count; $at++) { if ($spreads[$at] -gt 0) { ($values[$at] - $center) / $spreads[$at] } else { 0.0 } })
                    $cusum = Get-Cusum $z (Get-Parameter 'k' 0.5) (Get-Parameter 'h' 4) $badSide
                    $word = 'none'
                    if ($cusum.Alarm) {
                        $word = "the sum of the bad side is past h, the change point is round $($rounds[$cusum.Change])"
                        $alarmWords.Add("$($one.Id) cusum: a shift on the bad side since round $($rounds[$cusum.Change])")
                    }
                    $methodLines.Add("  $($one.Id): C+ $(Format-Number $cusum.Plus[-1]), C- $(Format-Number $cusum.Minus[-1]); alarm: $word")
                }
                'kalman' {
                    $kalman = Get-Kalman $values @($spreads | ForEach-Object { $_ * $_ }) (Get-Parameter 'ratio' 0.1)
                    $methodLines.Add("  $($one.Id): estimate $(Format-Number $kalman.X), band $(Format-Number ($kalman.X - $kalman.Half)) to $(Format-Number ($kalman.X + $kalman.Half)); center $(Format-Number $center)")
                }
                'return' {
                    $back = Get-ReturnTimes $rounds $values $center $spreads $badSide (Get-Parameter 'disturbanceSigma' 2) (Get-Parameter 'returnSigma' 1)
                    $times = @($back.Times)
                    if ($times.Count -eq 0) { $methodLines.Add("  $($one.Id): no disturbance has returned"); continue }
                    $slowing = $times.Count -ge 2 -and $times[-1] -gt $times[-2]
                    $tail = if ($slowing) { '; slowing' } else { '' }
                    if ($slowing) { $alarmWords.Add("$($one.Id) return time slowing: the last two return times rise") }
                    $methodLines.Add("  $($one.Id): $($times.Count) disturbance(s) returned; mean return time $(Format-Number (($times | Measure-Object -Average).Average)) rounds; last tau $(Format-Number $back.Taus[-1])$tail")
                }
                'ews' {
                    $windowSize = [int](Get-Parameter 'ewsWindow' 4)
                    $ews = Get-Ews $values $windowSize (Get-Parameter 'ewsTau' 0.5)
                    if ($values.Count -lt $windowSize + 3) { $methodLines.Add("  $($one.Id): too few points ($($values.Count), at least $($windowSize + 3)); no warning"); continue }
                    $word = 'no warning'
                    if ($ews.Warning) {
                        $word = 'warning of a shift'
                        $alarmWords.Add("$($one.Id) early warning of a shift: variance and lag-1 autocorrelation both rise")
                    }
                    $methodLines.Add("  $($one.Id): variance tau $(Format-Number $ews.VarianceTau), lag-1 autocorrelation tau $(Format-Number $ews.AutocorrelationTau); $word")
                }
            }
        }
    }

    if ($Alarms) {
        if ($alarmWords.Count -eq 0) { Write-Host 'Health: no alarm' }
        else { Write-Host "Health: $($alarmWords.Count) alarm(s): $($alarmWords -join '; ')" }
        exit 0
    }
    Write-Host "# The swarm's health"
    Write-Host ''
    Write-Host "Printed by tools/health.ps1 -Swarm from docs/axKit/health.json: one line an indicator, charted by round (sigma $(Format-Number $sigma), rolling over $window rounds, a trend by Mann-Kendall with no correction for ties, none below $minimum rounds). An alarm advises and never blocks."
    foreach ($line in $lines) { Write-Host $line }
    if ($methodLines.Count -gt 0) {
        Write-Host ''
        Write-Host '## Methods'
        Write-Host ''
        Write-Host 'Each indicator'"'"'s center is its fixed point and its limits are its basin; the methods read how it moves about them. A cusum alarm, an early warning and slowing advise and never block.'
        foreach ($line in $methodLines) { Write-Host $line }
        Write-Host ''
    }
    Write-Host "Alarms: $($alarmWords.Count)"
    exit 0
}

# ---- where things are ----

$repository = if ($Root) { [IO.Path]::GetFullPath($Root) } else { Split-Path -Parent $PSScriptRoot }

if ($Swarm -or $Alarms -or $From -or $Table) {
    if ($Write -or $Summary) { Write-Host 'Health: -Swarm, -Alarms, -From and -Table do not go with -Write or -Summary.'; exit 2 }
    . (Join-Path $PSScriptRoot 'ordinal.ps1')
    . (Join-Path $PSScriptRoot 'siblings.ps1')
    . (Join-Path $PSScriptRoot 'work-folders.ps1')
    . (Join-Path $PSScriptRoot 'hand-back-record.ps1')
    . (Join-Path $PSScriptRoot 'pilot-records.ps1')
    Invoke-Swarm
}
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
