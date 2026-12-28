<#
.SYNOPSIS
  The coordinator's one page for taking a unit in, between its report and its bring; the coordinator's answer to each
  flag and note its contributor wrote beside the report; and the reflection backlog, where every friction waits for
  the reflection phase.

.DESCRIPTION
  The maintainer's words of 2026-12-27: contributors read the whole plan so that they can flag related work and add
  notes about related items that help the coordinator update the plan; the coordinator's protocols for taking in
  their work mature, "just some light and tight checks". And the same day: "the friction and wishlist feedback should
  be collated on the iteration phase ... all the feedback gets centralized in one place rather than distracting us.
  only true blockers should be flagged as requiring immediate attention ... we should always try to improve what we
  have first and only add new functionality when it is truly more useful. we want to avoid ballooning our api mcps".
  A contributor flags a friction or notes a relation to an item of the plan (tools\flag-friction.ps1, the development
  server's flag_friction, the kind related with its item) in the frictions file beside its report; this page puts
  them before the coordinator with the rest of what taking the unit in reads, and each is answered once.

  .\tools\intake.ps1 <unit>
      One page, plain lines, in this order: the unit's hand-back verdict and each failing check with its first line
      (the newest record of %TEMP%\axkit-work\hand-back whose unit is <unit>); the report's parts "Decisions the brief
      did not make", "Not verified" and "Looks wrong, not touched"; the files changed outside the unit's files (the
      record's check files); each flag and note numbered, with its answer when it has one; the unit's tool calls from
      the usage log of the development server (%TEMP%\axkit-work\usage-dev-mcp.jsonl, or the file AXDEV_USAGE_LOG
      names): the count by tool, the failures and the longest.
  .\tools\intake.ps1 <unit> -Answer <n> -Reflect '<improves>: <spec in one line>'
      The default answer: flag or note n goes to the reflection backlog, one JSON line {"time","unit","agent","kind",
      "words","spec","improves"} appended to ..\axkit-management\reflection\backlog.jsonl (beside the main checkout,
      found through git's common folder; the folder made when it is missing), the one place every friction waits for
      the reflection phase. <improves> is the name of the existing tool or words the spec improves (a tool of the
      development server, a script, a document), or new; the spec says what it asks. A spec whose improves is new must
      say why no existing tool fits, with the word "because" and the why after it, else it is refused (exit 2).
  .\tools\intake.ps1 <unit> -Answer <n> -Item '<words of the item written or noted>'
      An item was written or noted now, with tools\item.ps1, first: only for a true blocker, a liability of the closed
      list of docs\axKit\frictions.json, or a related note that changes the plan.
  .\tools\intake.ps1 <unit> -Answer <n> -Drop '<why>'
      Dropped, with why.
      Each answer is also one JSON line, {"time","n","item"}, {"time","n","reflect","improves"} or {"time","n","drop"},
      appended to the answers file beside the report (the report's path without .md, then .answers.jsonl). A later
      answer to the same n takes the place of the earlier one on the page (a reflection already written stays in the
      backlog). Nothing else is written, and never the plan.
  .\tools\intake.ps1 <unit> -Answered
      Exit 1 naming each flag and note with no answer; exit 0 when every one has its answer, or there is none.
      tools\bring.ps1 runs it before staging a unit whose report has a frictions file. (It is not named -Check: that
      name is the page checks', tools\rules.ps1 -Check.)
  .\tools\intake.ps1 -Backlog
      The reflection backlog for the reflection phase, grouped by what each spec improves, in the characters' order,
      the new tools last; each open entry one line with its number (its line in the backlog file, from 1), unit, kind,
      words and spec; a settled entry is not printed. The last line is "<n> settled, <m> open".
  .\tools\intake.ps1 -Settle <n> -Commit <sha>
  .\tools\intake.ps1 -Settle <n> -Drop '<why>'
      Entry n of the backlog is settled: by the commit that did it (four to forty hexadecimal characters) or dropped,
      with why. One JSON line, {"time","n","commit"} or {"time","n","drop"}, is appended to backlog-settled.jsonl
      beside the backlog file; a later line for the same n takes the place of an earlier one. Refused (exit 2): an n
      that is no entry of the backlog, neither or both of -Commit and -Drop, a -Commit that is not four to forty
      hexadecimal characters, a -Drop of more than one line.

  .\tools\intake.ps1 <unit> -Reading <n> -High <a> -Normal <b> -Low <c> -ToMain <yes|no>
      What a reading found, kept as data: one JSON line {"time","unit","reading","high","normal","low","toMain"}
      (time UTC ISO 8601; reading from 1; high, normal and low whole numbers from 0, the findings by severity;
      toMain true for yes, false for no) appended to readings.jsonl, in the folder of backlog.jsonl (found as
      -Backlog finds it; the folder made when missing). A later line for the same unit and reading takes the place of
      the earlier one for whoever reads the file; nothing is rewritten. Refused (exit 2, nothing written): a count
      that is not a whole number, a missing one of the five, -ToMain other than yes or no.

  The report is -Report when given, else the report of the unit's hand-back record, else
  %TEMP%\axkit-work\reports\<unit>.md. The frictions file is the report's path without .md, then .frictions.jsonl;
  its lines are numbered from 1 in the file's order, which only grows. <unit> is the unit's name or its unit file.
  -Answer <n> -Item '<words>' is refused (exit 1, naming the words) when no item of the priorities list has a title
  that holds the words: the items are read, and the words found, as tools\item-of-commit.ps1 does it (tools\items.ps1
  Get-ListItems and Find-ListItems), so that an answer is never recorded for an item whose note failed. Where the
  priorities list is not beside the repository, nothing is checked.
  -Reflect's improves is one name with no space, such as bring.ps1: a space in it is refused (exit 2) naming the words
  read.
  -HandBackFolder, -UsageLog, -BacklogFile and -ListsFolder name other places (this script's tests). A path under the temporary
  folder is printed from $env:TEMP, so that no account's path is printed.

  Exit 0, 1 (-Answered: one has no answer; an answer that could not be written) or 2 (a usage error: no unit and no
  report, an answer without its n, an n that is no flag or note, not exactly one of -Item, -Reflect and -Drop, words on
  two lines, a reflection without what it improves, a new tool without its why). The script stays ASCII.

.EXAMPLE
  .\tools\intake.ps1 u31-intake
  .\tools\intake.ps1 u31-intake -Answer 1 -Reflect 'show: one call reads a heading by its words'
  .\tools\intake.ps1 u31-intake -Answer 2 -Item 'the page of what a change touches'
  .\tools\intake.ps1 u31-intake -Answer 3 -Drop 'the tool exists: show -Heading'
  .\tools\intake.ps1 u31-intake -Answered
  .\tools\intake.ps1 -Backlog

.ROLE
  Group: coordinator
  For: coordinator
  Why: it takes a unit in at the coordinator's reading, records the coordinator's answers and keeps the reflection backlog; a builder's flags and notes go beside its report
  Example: .\tools\intake.ps1 u31-intake
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)][string]$Unit = '',
    [string]$Report = '',
    [int]$Answer = 0,
    [string]$Item = '',
    [string]$Reflect = '',
    [string]$Drop = '',
    [switch]$Answered,
    [switch]$Backlog,
    [string]$HandBackFolder = '',
    [string]$UsageLog = '',
    [string]$BacklogFile = '',
    [string]$ListsFolder = '',
    [int]$Settle = 0,
    [string]$Commit = '',
    [string]$Reading = '',
    [string]$High = '',
    [string]$Normal = '',
    [string]$Low = '',
    [string]$ToMain = ''
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ordinal.ps1')
$utf8 = New-Object Text.UTF8Encoding($false)
$temp = [IO.Path]::GetTempPath()

# A path as printed: one under the temporary folder from $env:TEMP, so that no account's path is printed.
function Format-Shown([string]$path) {
    if ($path.StartsWith($temp, [StringComparison]::OrdinalIgnoreCase)) { return '$env:TEMP\' + $path.Substring($temp.Length) }
    return $path
}

# The lines of a file that are not blank; none when it is not there.
function Read-Lines([string]$path) {
    if (-not $path -or -not (Test-Path -LiteralPath $path -PathType Leaf)) { return @() }
    return @([IO.File]::ReadAllLines($path, [Text.Encoding]::UTF8) | Where-Object { $_.Trim() })
}

# Words as a sentence: a full stop after them unless they end in one, a question or an exclamation mark.
function Format-Sentence($words) {
    $text = ([string]$words).Trim()
    if ($text -and $text -notmatch '[.?!]$') { $text += '.' }
    return $text
}

function Read-Json([string]$text) {
    try { return ($text | ConvertFrom-Json -ErrorAction Stop) } catch { return $null }
}

function Get-Time {
    return [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ', [Globalization.CultureInfo]::InvariantCulture)
}

# The reflection backlog: -BacklogFile, else ..\axkit-management\reflection\backlog.jsonl beside the main checkout
# (the folder above git's common folder, so that a run in a worktree finds the same file).
function Get-BacklogPath {
    if ($BacklogFile.Trim()) { return [IO.Path]::GetFullPath($BacklogFile) }
    $checkout = Split-Path -Parent $PSScriptRoot
    $common = ''
    try { $common = ([string](@(& git -C $checkout rev-parse --path-format=absolute --git-common-dir 2>$null) | Select-Object -First 1)).Trim() } catch { $common = '' }
    if ($common) { $checkout = Split-Path -Parent ([IO.Path]::GetFullPath($common)) }
    return (Join-Path (Split-Path -Parent $checkout) 'axkit-management\reflection\backlog.jsonl')
}

# ---- usage ----
$unitName = $Unit.Trim()
if ($unitName.EndsWith('.json', [StringComparison]::OrdinalIgnoreCase)) { $unitName = [IO.Path]::GetFileNameWithoutExtension($unitName) }
$answering = $PSBoundParameters.ContainsKey('Answer')
$given = @(@($Item, $Reflect, $Drop) | Where-Object { $_.Trim() }).Count
$settling = $PSBoundParameters.ContainsKey('Settle')
if ($Backlog -and ($answering -or $Answered -or $given -gt 0 -or $settling -or $Commit.Trim())) {
    Write-Host 'intake: -Backlog prints the reflection backlog alone: give it with nothing else.'
    exit 2
}
if ($settling -and ($answering -or $Answered -or $Item.Trim() -or $Reflect.Trim() -or $Unit.Trim())) {
    Write-Host 'intake: -Settle settles one entry of the backlog: give it with -Commit or -Drop and nothing else.'
    exit 2
}
if ($Commit.Trim() -and -not $settling) {
    Write-Host 'intake: -Commit names the commit that settled an entry: give it with -Settle <n>.'
    exit 2
}

# ---- -Settle: one line appended to backlog-settled.jsonl beside the backlog file ----
if ($settling) {
    $backlogPath = Get-BacklogPath
    $settledPath = Join-Path (Split-Path -Parent $backlogPath) 'backlog-settled.jsonl'
    if ($Settle -lt 1) {
        Write-Host 'intake: -Settle takes the number of an entry of the backlog, from 1, as -Backlog numbers them.'
        exit 2
    }
    $hasCommit = [bool]$Commit.Trim()
    $hasDrop = [bool]$Drop.Trim()
    if ($hasCommit -eq $hasDrop) {
        Write-Host "intake: settle an entry with one of the two: -Commit <sha> (the commit that did it) or -Drop '<why>'."
        exit 2
    }
    if ($hasCommit -and $Commit.Trim() -notmatch '^[0-9a-fA-F]{4,40}$') {
        Write-Host "intake: -Commit is four to forty hexadecimal characters, a commit's sha; read '$($Commit.Trim())'."
        exit 2
    }
    if ($Drop -match '[\r\n]') {
        Write-Host 'intake: the why is one line of words.'
        exit 2
    }
    $isEntry = $false
    if (Test-Path -LiteralPath $backlogPath -PathType Leaf) {
        $physical = [IO.File]::ReadAllLines($backlogPath, [Text.Encoding]::UTF8)
        if ($Settle -le $physical.Count -and $null -ne (Read-Json $physical[$Settle - 1]) -and $physical[$Settle - 1].Trim()) { $isEntry = $true }
    }
    if (-not $isEntry) {
        Write-Host "intake: there is no entry $Settle in the backlog (-Backlog numbers them, ending where the file does)."
        exit 2
    }
    $settledLine = [ordered]@{ time = (Get-Time); n = $Settle }
    if ($hasCommit) { $settledLine['commit'] = $Commit.Trim() } else { $settledLine['drop'] = $Drop.Trim() }
    try {
        [IO.File]::AppendAllText($settledPath, (ConvertTo-Json -InputObject $settledLine -Compress) + "`n", $utf8)
    } catch {
        Write-Host "intake: the settling could not be written: $($_.Exception.Message)"
        exit 1
    }
    $by = if ($hasCommit) { "by the commit $($Commit.Trim())" } else { "dropped, $($Drop.Trim().TrimEnd('.'))" }
    Write-Host "Settled entry ${Settle}: $by. Kept in $(Format-Shown $settledPath)."
    exit 0
}
# ---- a reading's findings: one line appended to readings.jsonl beside the backlog file ----
$recording = $PSBoundParameters.ContainsKey('Reading') -or $PSBoundParameters.ContainsKey('High') -or $PSBoundParameters.ContainsKey('Normal') -or $PSBoundParameters.ContainsKey('Low') -or $PSBoundParameters.ContainsKey('ToMain')
if ($recording) {
    $form = "intake: a reading's findings: .\tools\intake.ps1 <unit> -Reading <n> -High <a> -Normal <b> -Low <c> -ToMain <yes|no>"
    if ($Backlog -or $settling -or $answering -or $Answered -or $given -gt 0 -or $Commit.Trim() -or -not $unitName) {
        Write-Host "$form, with a unit and nothing else."
        exit 2
    }
    if ($unitName -notmatch '^[A-Za-z0-9._-]+$') {
        Write-Host "intake: the unit is a name of letters, digits, dots, dashes and underscores alone: '$unitName'."
        exit 2
    }
    $numbers = [ordered]@{}
    foreach ($pair in @(@('Reading', $Reading), @('High', $High), @('Normal', $Normal), @('Low', $Low))) {
        $text = ([string]$pair[1]).Trim()
        if (-not $text) {
            Write-Host "$form`: -$($pair[0]) is missing."
            exit 2
        }
        if ($text -notmatch '^[0-9]{1,9}$') {
            Write-Host "intake: -$($pair[0]) is a whole number from 0; read '$text'."
            exit 2
        }
        $numbers[$pair[0]] = [int]$text
    }
    if ($numbers['Reading'] -lt 1) {
        Write-Host 'intake: -Reading is the number of the reading, from 1.'
        exit 2
    }
    $toMainText = $ToMain.Trim()
    if ($toMainText -cne 'yes' -and $toMainText -cne 'no') {
        Write-Host "intake: -ToMain is yes or no, whether the reading said the work may come to main; read '$toMainText'."
        exit 2
    }
    $readingsPath = Join-Path (Split-Path -Parent (Get-BacklogPath)) 'readings.jsonl'
    $readingLine = [ordered]@{ time = (Get-Time); unit = $unitName; reading = $numbers['Reading']; high = $numbers['High']; normal = $numbers['Normal']; low = $numbers['Low']; toMain = ($toMainText -ceq 'yes') }
    try {
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $readingsPath))
        [IO.File]::AppendAllText($readingsPath, (ConvertTo-Json -InputObject $readingLine -Compress) + "`n", $utf8)
    } catch {
        Write-Host "intake: the reading could not be written: $($_.Exception.Message)"
        exit 1
    }
    Write-Host "Kept reading $($numbers['Reading']) of ${unitName}: $($numbers['High']) high, $($numbers['Normal']) normal, $($numbers['Low']) low, to main $toMainText. Kept in $(Format-Shown $readingsPath)."
    exit 0
}
if (-not $Backlog -and -not $unitName -and -not $Report.Trim()) {
    Write-Host "intake: name the unit: .\tools\intake.ps1 <unit> [-Answer <n> -Reflect '<improves>: <spec>' | -Item '<words>' | -Drop '<why>' | -Answered], or -Backlog."
    exit 2
}
if ($answering -and $Answered) {
    Write-Host 'intake: -Answer records one answer and -Answered checks them all: give one of the two.'
    exit 2
}
if (-not $answering -and $given -gt 0) {
    Write-Host "intake: -Item, -Reflect and -Drop answer one flag or note: give its number with them, -Answer <n>."
    exit 2
}
$improves = ''
$spec = ''
if ($answering) {
    if ($Answer -lt 1) {
        Write-Host 'intake: -Answer takes the number of a flag or note, from 1, as the page numbers them.'
        exit 2
    }
    if ($given -ne 1) {
        Write-Host "intake: answer with one of the three: -Reflect '<improves>: <spec>' (the default), -Item '<words of the item written or noted>' or -Drop '<why>'."
        exit 2
    }
    if ($Item -match '[\r\n]' -or $Reflect -match '[\r\n]' -or $Drop -match '[\r\n]') {
        Write-Host 'intake: the answer is one line of words.'
        exit 2
    }
    if ($Reflect.Trim()) {
        $form = [regex]::Match($Reflect.Trim(), '^([A-Za-z0-9_.\\/-]+):\s+(\S.*)$')
        if (-not $form.Success) {
            $spaced = [regex]::Match($Reflect.Trim(), '^([^:]*\s[^:]*):\s+\S')
            if ($spaced.Success) {
                Write-Host "intake: improves is one name with no space, such as bring.ps1: read '$($spaced.Groups[1].Value.Trim())' before the colon."
                exit 2
            }
            Write-Host "intake: a reflection names what it improves first: -Reflect '<the existing tool or words>: <spec>', or -Reflect 'new: <spec> because <why no existing tool fits>'."
            exit 2
        }
        $improves = $form.Groups[1].Value
        $spec = $form.Groups[2].Value.Trim()
        if ($improves -ieq 'new') {
            $improves = 'new'
            if ($spec -notmatch '(?i)\bbecause\s+\S') {
                Write-Host "intake: a new tool is the last answer: say why no existing tool fits, -Reflect 'new: <spec> because <why>'; else name the tool or words it improves."
                exit 2
            }
        }
    }
}

# ---- -Backlog: the reflection backlog, grouped by what each spec improves ----
if ($Backlog) {
    $backlogPath = Get-BacklogPath
    # Each entry is numbered by its line in the file, from 1; a later line of backlog-settled.jsonl for an n settles it.
    $all = New-Object System.Collections.ArrayList
    if (Test-Path -LiteralPath $backlogPath -PathType Leaf) {
        $physical = [IO.File]::ReadAllLines($backlogPath, [Text.Encoding]::UTF8)
        for ($i = 0; $i -lt $physical.Count; $i++) {
            if (-not $physical[$i].Trim()) { continue }
            $read = Read-Json $physical[$i]
            if ($null -eq $read) { continue }
            $read | Add-Member -NotePropertyName 'number' -NotePropertyValue ($i + 1) -Force
            [void]$all.Add($read)
        }
    }
    $settledNumbers = @{}
    foreach ($text in (Read-Lines (Join-Path (Split-Path -Parent $backlogPath) 'backlog-settled.jsonl'))) {
        $one = Read-Json $text
        if ($null -eq $one -or $null -eq $one.n) { continue }
        $settledNumbers[[int]$one.n] = $true
    }
    $settledCount = @($all | Where-Object { $settledNumbers.ContainsKey([int]$_.number) }).Count
    $entries = @($all | Where-Object { -not $settledNumbers.ContainsKey([int]$_.number) })
    if ($all.Count -eq 0) {
        Write-Host "The reflection backlog: empty ($(Format-Shown $backlogPath))."
        exit 0
    }
    $groups = @{}
    foreach ($entry in $entries) {
        $key = [string]$entry.improves
        if (-not $key) { $key = 'new' }
        if (-not $groups.ContainsKey($key)) { $groups[$key] = New-Object System.Collections.ArrayList }
        [void]$groups[$key].Add($entry)
    }
    $names = @(Sort-Ordinal @($groups.Keys | Where-Object { $_ -ne 'new' }))
    if ($groups.ContainsKey('new')) { $names += 'new' }
    $newCount = if ($groups.ContainsKey('new')) { $groups['new'].Count } else { 0 }
    Write-Host "The reflection backlog: $($entries.Count) friction(s), $($entries.Count - $newCount) improving $(@($names | Where-Object { $_ -ne 'new' }).Count) existing tool(s), $newCount asking a new one."
    foreach ($name in $names) {
        $heading = if ($name -eq 'new') { 'A new tool' } else { $name }
        Write-Host "${heading} ($($groups[$name].Count)):"
        foreach ($entry in $groups[$name]) {
            Write-Host "  $($entry.number). $([string]$entry.unit), $([string]$entry.kind): $(Format-Sentence $entry.words) Spec: $(Format-Sentence $entry.spec)"
        }
    }
    Write-Host "$settledCount settled, $($entries.Count) open"
    exit 0
}

# ---- the unit's hand-back record: the newest whose unit is the unit's name ----
$recordsFolder = if ($HandBackFolder.Trim()) { [IO.Path]::GetFullPath($HandBackFolder) } else { Join-Path $temp 'axkit-work\hand-back' }
$record = $null
$recordFile = $null
if ($unitName -and (Test-Path -LiteralPath $recordsFolder -PathType Container)) {
    foreach ($file in @(Get-ChildItem -LiteralPath $recordsFolder -Filter '*.json' -File | Sort-Object -Property LastWriteTimeUtc -Descending)) {
        $read = Read-Json ([IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8))
        if ($null -ne $read -and [string]$read.unit -ceq $unitName) { $record = $read; $recordFile = $file.FullName; break }
    }
}

# ---- the report and the files beside it ----
$reportPath = ''
if ($Report.Trim()) { $reportPath = [IO.Path]::GetFullPath($Report) }
elseif ($null -ne $record -and [string]$record.report) { $reportPath = [string]$record.report }
else { $reportPath = Join-Path $temp "axkit-work\reports\$unitName.md" }
$stem = if ($reportPath.EndsWith('.md', [StringComparison]::OrdinalIgnoreCase)) { $reportPath.Substring(0, $reportPath.Length - 3) } else { $reportPath }
$frictionsFile = $stem + '.frictions.jsonl'
$answersFile = $stem + '.answers.jsonl'

# The flags and notes, numbered from 1 in the file's order: each line as read, and its label as one plain line.
$flags = New-Object System.Collections.ArrayList
$flagLines = New-Object System.Collections.ArrayList
foreach ($text in (Read-Lines $frictionsFile)) {
    $one = Read-Json $text
    $number = $flags.Count + 1
    [void]$flagLines.Add($one)
    if ($null -eq $one) { [void]$flags.Add("$number. A line that does not read as JSON."); continue }
    $kind = [string]$one.kind
    $by = if ([string]$one.agent) { " by $([string]$one.agent)" } else { '' }
    if ($kind -ceq 'related') { $label = "$number. Note$by, related to the item '$([string]$one.item)': $(Format-Sentence $one.words)" }
    else { $label = "$number. Flag ($kind)$by`: $(Format-Sentence $one.words)" }
    if ([string]$one.steps) { $label += " Steps: $(Format-Sentence $one.steps)" }
    [void]$flags.Add($label)
}

# The answers: the last line for each number.
$answers = @{}
foreach ($text in (Read-Lines $answersFile)) {
    $one = Read-Json $text
    if ($null -eq $one -or $null -eq $one.n) { continue }
    $answers[[int]$one.n] = $one
}

function Format-Answer($one) {
    if ($null -eq $one) { return 'Answer: none yet.' }
    if ([string]$one.item) { return "Answer: the item '$([string]$one.item)'." }
    if ([string]$one.reflect) {
        if ([string]$one.improves -eq 'new') { return "Answer: to the reflection backlog, a new tool: $(Format-Sentence $one.reflect)" }
        return "Answer: to the reflection backlog, improving $([string]$one.improves): $(Format-Sentence $one.reflect)"
    }
    return "Answer: dropped, $(Format-Sentence $one.drop)"
}

# ---- -Answer: one line appended to the answers file, and for -Reflect one to the backlog; nothing else ----
if ($answering) {
    if ($Answer -gt $flags.Count) {
        Write-Host "intake: there is no flag or note $Answer`: the report has $($flags.Count) ($(Format-Shown $frictionsFile))."
        exit 2
    }
    if ($Item.Trim()) {
        # The item must be on the list: found as tools\item-of-commit.ps1 finds the item of a commit's item line.
        # A copy of this script without its neighbours (BringScriptTests' made-up repository) checks nothing.
        $lists = ''
        if ($ListsFolder.Trim()) { $lists = [IO.Path]::GetFullPath($ListsFolder) }
        elseif (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'siblings.ps1') -PathType Leaf) {
            . (Join-Path $PSScriptRoot 'siblings.ps1')
            $lists = Join-Path (Get-BesideFolder 'axkit-management') 'priorities'
        }
        if ($lists -and (Test-Path -LiteralPath $lists -PathType Container) -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'items.ps1') -PathType Leaf)) {
            . (Join-Path $PSScriptRoot 'items.ps1')
            $wanted = $Item.Trim().TrimEnd('.')
            if (@(Find-ListItems @(Get-ListItems $lists) $wanted).Count -eq 0) {
                Write-Host "intake: no item's title holds '$wanted': write or note the item first (tools\item.ps1), then answer."
                exit 1
            }
        }
    }
    $line = [ordered]@{ time = (Get-Time); n = $Answer }
    if ($Item.Trim()) { $line['item'] = $Item.Trim() }
    elseif ($Reflect.Trim()) { $line['reflect'] = $spec; $line['improves'] = $improves }
    else { $line['drop'] = $Drop.Trim() }
    $flagged = $flagLines[$Answer - 1]
    try {
        if ($Reflect.Trim()) {
            $backlogPath = Get-BacklogPath
            $entryUnit = if ($null -ne $flagged -and [string]$flagged.unit) { [string]$flagged.unit } else { $unitName }
            $entry = [ordered]@{ time = (Get-Time); unit = $entryUnit }
            $entry['agent'] = if ($null -ne $flagged) { [string]$flagged.agent } else { '' }
            $entry['kind'] = if ($null -ne $flagged) { [string]$flagged.kind } else { '' }
            $entry['words'] = if ($null -ne $flagged) { [string]$flagged.words } else { '' }
            $entry['spec'] = $spec
            $entry['improves'] = $improves
            [void][IO.Directory]::CreateDirectory((Split-Path -Parent $backlogPath))
            [IO.File]::AppendAllText($backlogPath, (ConvertTo-Json -InputObject $entry -Compress) + "`n", $utf8)
        }
        [IO.File]::AppendAllText($answersFile, (ConvertTo-Json -InputObject $line -Compress) + "`n", $utf8)
    } catch {
        Write-Host "intake: the answer could not be written: $($_.Exception.Message)"
        exit 1
    }
    $said = if ($Item.Trim()) { "the item '$($Item.Trim())'" } elseif ($Reflect.Trim()) { "to the reflection backlog, improving $improves" } else { "dropped, $(([string]$Drop).Trim().TrimEnd('.'))" }
    Write-Host "Answered $Answer of $($flags.Count): $said. Kept in $(Format-Shown $answersFile)."
    exit 0
}

# ---- -Answered: each flag and note without an answer ----
$open = @(for ($n = 1; $n -le $flags.Count; $n++) { if (-not $answers.ContainsKey($n)) { $flags[$n - 1] } })
if ($Answered) {
    if ($flags.Count -eq 0) {
        Write-Host 'intake: no flag or note beside the report.'
        exit 0
    }
    if ($open.Count -eq 0) {
        Write-Host "intake: every flag and note has its answer ($($flags.Count))."
        exit 0
    }
    foreach ($text in $open) { Write-Host "Unanswered: $text" }
    $who = if ($unitName) { $unitName } else { '<unit>' }
    Write-Host "intake: $($open.Count) of $($flags.Count) flag(s) and note(s) have no answer: .\tools\intake.ps1 $who -Answer <n> -Reflect '<improves>: <spec>', or -Item '<words of the item written or noted>', or -Drop '<why>'."
    exit 1
}

# ---- the page ----
$title = if ($unitName) { $unitName } else { Format-Shown $reportPath }
Write-Host "Intake of $title."

# 1. The hand-back.
if ($null -eq $record) {
    Write-Host "The hand-back: no record of $title in $(Format-Shown $recordsFolder)."
} else {
    Write-Host "The hand-back: $([string]$record.verdict), of the worktree $([string]$record.worktree) at $([string]$record.at)."
    $checkFolder = Join-Path (Split-Path -Parent $recordFile) ([string]$record.worktree)
    foreach ($check in @($record.checks | Where-Object { $null -ne $_ -and -not $_.ok })) {
        $first = @(Read-Lines ([string]$check.file))
        if ($first.Count -eq 0) { $first = @(Read-Lines (Join-Path $checkFolder ([string]$check.id + '.txt'))) }
        if ($first.Count -gt 0) { Write-Host "  Refused: $([string]$check.id): $($first[0].Trim())" } else { Write-Host "  Refused: $([string]$check.id)." }
    }
}

# 2. The report's three parts.
$wanted = @('Decisions the brief did not make', 'Not verified', 'Looks wrong, not touched')
if (-not (Test-Path -LiteralPath $reportPath -PathType Leaf)) {
    Write-Host "The report: not there, $(Format-Shown $reportPath)."
} else {
    $parts = @{}
    $current = $null
    foreach ($text in [IO.File]::ReadAllLines($reportPath, [Text.Encoding]::UTF8)) {
        $heading = [regex]::Match($text, '^\s*(?:#{1,6}\s+(.+?)\s*#*|\*\*(.+?)\*\*:?)\s*$')
        if ($heading.Success) {
            $words = if ($heading.Groups[1].Success) { $heading.Groups[1].Value } else { $heading.Groups[2].Value }
            $words = $words.Trim().TrimEnd(':').Trim()
            $current = @($wanted | Where-Object { $_ -ieq $words })[0]
            if ($current -and -not $parts.ContainsKey($current)) { $parts[$current] = New-Object System.Collections.ArrayList }
            continue
        }
        if ($current -and $text.Trim()) { [void]$parts[$current].Add($text.Trim()) }
    }
    foreach ($part in $wanted) {
        Write-Host "${part}:"
        if (-not $parts.ContainsKey($part)) { Write-Host '  (not in the report)' }
        elseif ($parts[$part].Count -eq 0) { Write-Host '  (empty)' }
        else { foreach ($text in $parts[$part]) { Write-Host "  $text" } }
    }
}

# 3. The files changed outside the unit's, as the hand-back's check files found them.
$filesCheck = $null
if ($null -ne $record) { $filesCheck = @($record.checks | Where-Object { $null -ne $_ -and [string]$_.id -ceq 'files' })[0] }
if ($null -eq $filesCheck) {
    Write-Host "Files outside the unit's: not judged, no hand-back record with its check files."
} elseif ($filesCheck.ok) {
    Write-Host "Files outside the unit's: none."
} else {
    $lines = @(Read-Lines ([string]$filesCheck.file))
    if ($lines.Count -eq 0) { $lines = @(Read-Lines (Join-Path (Join-Path (Split-Path -Parent $recordFile) ([string]$record.worktree)) 'files.txt')) }
    if ($lines.Count -lt 2) { Write-Host "Files outside the unit's: the check files refused, and its output is not there." }
    else {
        Write-Host "Files outside the unit's: $($lines.Count - 1)."
        foreach ($text in @($lines | Select-Object -Skip 1)) { Write-Host "  $($text.Trim())" }
    }
}

# 4. The flags and notes, each with its answer.
if ($flags.Count -eq 0) {
    Write-Host 'Flags and notes: none.'
} else {
    Write-Host "Flags and notes: $($flags.Count), $($open.Count) without an answer."
    for ($n = 1; $n -le $flags.Count; $n++) { Write-Host "  $($flags[$n - 1]) $(Format-Answer $answers[$n])" }
}

# 5. The unit's tool calls in the usage log.
$logFile = if ($UsageLog.Trim()) { [IO.Path]::GetFullPath($UsageLog) } elseif ($env:AXDEV_USAGE_LOG) { $env:AXDEV_USAGE_LOG } else { Join-Path $temp 'axkit-work\usage-dev-mcp.jsonl' }
if (-not $unitName) {
    Write-Host 'Tool calls: not read, no unit named.'
} else {
    $calls = @(Read-Lines $logFile | ForEach-Object { Read-Json $_ } | Where-Object { $null -ne $_ -and [string]$_.unit -ceq $unitName })
    if ($calls.Count -eq 0) {
        Write-Host "Tool calls: none of $unitName in the usage log ($(Format-Shown $logFile))."
    } else {
        $byTool = @{}
        $failedBy = @{}
        foreach ($call in $calls) {
            $tool = [string]$call.tool
            $byTool[$tool] = 1 + [int]$byTool[$tool]
            if ($call.error -eq $true) { $failedBy[$tool] = 1 + [int]$failedBy[$tool] }
        }
        $countKey = { '{0:D9}' -f (999999999 - [int]$byTool[$_]) + "`t" + $_ }
        $counted = @(Sort-Ordinal @($byTool.Keys) $countKey | ForEach-Object { "$_ $($byTool[$_])" })
        Write-Host "Tool calls: $($calls.Count): $($counted -join ', ')."
        $failedCount = @($calls | Where-Object { $_.error -eq $true }).Count
        if ($failedCount -eq 0) { Write-Host '  Failed: none.' }
        else { Write-Host "  Failed: $failedCount ($(@(Sort-Ordinal @($failedBy.Keys) | ForEach-Object { "$_ $($failedBy[$_])" }) -join ', '))." }
        $longest = $calls[0]
        foreach ($call in $calls) { if ([double]$call.ms -gt [double]$longest.ms) { $longest = $call } }
        $ms = [double]$longest.ms
        $length = if ($ms -ge 1000) { ($ms / 1000).ToString('0.0', [Globalization.CultureInfo]::InvariantCulture) + ' s' } else { $ms.ToString('0', [Globalization.CultureInfo]::InvariantCulture) + ' ms' }
        Write-Host "  The longest: $([string]$longest.tool), $length."
    }
}
exit 0
